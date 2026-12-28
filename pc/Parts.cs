using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security;
using System.Security.Cryptography;
using System.Security.Principal;
using Microsoft.Win32;

namespace A5Monitor;

/// <summary>Alles, was die Einrichtung am PC tut: Dateien, Treiber, automatischer Start, Entfernen. Die Fenster dazu stehen in SetupForm.cs.</summary>
static class Parts
{
    const string AdbZip = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip";
    static readonly string[] AdbFiles = ["adb.exe", "AdbWinApi.dll", "AdbWinUsbApi.dll", "NOTICE.txt"];
    // Fest auf eine Version gelegt, damit nie etwas Ungeprüftes mit Administratorrechten startet.
    const string PawnUrl = "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe";
    const string PawnHash = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\A5Monitor";

    public static string Adb => Path.Combine(Program.InstallDir, "adb.exe");
    public static bool HasPawn => LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;
    public static bool Installed => File.Exists(Program.InstalledExe) && File.Exists(Adb);

    static void Extract(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
        using var f = File.Create(Path.Combine(Program.InstallDir, name));
        s.CopyTo(f);
    }

    static int Exec(string exe, int timeoutMs, params string[] args)
    {
        var i = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i)!;
        if (!p.WaitForExit(timeoutMs)) throw new TimeoutException(T("{0} braucht zu lange.", Path.GetFileName(exe)));
        return p.ExitCode;
    }

    static string System32(string exe) => Path.Combine(Environment.SystemDirectory, exe);

    static void StopRunning()
    {
        if (File.Exists(Adb)) try { Exec(Adb, 5000, "kill-server"); } catch (TimeoutException) { }
        foreach (string n in new[] { "A5Monitor", "PresentMon", "adb" })
            foreach (var p in Process.GetProcessesByName(n))
                using (p)
                    try { if (p.Id != Environment.ProcessId && p.MainModule?.FileName.StartsWith(Program.InstallDir + "\\", StringComparison.OrdinalIgnoreCase) == true) { p.Kill(); p.WaitForExit(5000); } }
                    catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    public static void CopyProgram()
    {
        StopRunning();
        Directory.CreateDirectory(Program.InstallDir);
        if (!string.Equals(Environment.ProcessPath, Program.InstalledExe, StringComparison.OrdinalIgnoreCase)) Updater.Replace(Environment.ProcessPath!, Program.InstalledExe);
        foreach (var f in new[] { "PresentMon.exe", "A5Monitor.apk", "LIZENZEN.txt" }) Extract(f);
        Claude.Disconnect(); CreateTask(); Register();
    }

    static string UpdateNote => Path.Combine(Program.DataDir, "update.txt");
    /// <summary>Die Version, deren Einrichtung nicht geklappt hat. Wird nur einmal gemeldet.</summary>
    public static string? FailedUpdate()
    {
        try { if (!File.Exists(UpdateNote)) return null; string v = File.ReadAllText(UpdateNote).Trim(); if (v == Program.Version) return null; File.Delete(UpdateNote); return v; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Richtet die neue Version ein, aus der dieses Programm gerade läuft. Einstellungen bleiben, das Handy versorgt danach die neue Version selbst.</summary>
    public static bool Update()
    {
        Log.Write("Update auf " + Program.Version);
        for (int i = 0; i < 24 && Process.GetProcessesByName("A5Monitor").Length > 0; i++) Thread.Sleep(500);
        bool good = Updater.Swap(Program.InstallDir, ["A5Monitor.exe", "PresentMon.exe", "A5Monitor.apk", "LIZENZEN.txt"], StopRunning,
            () => { File.Delete(Updater.Alive); File.WriteAllText(UpdateNote, Program.Version); CopyProgram(); }, StartSurely,
            () => { try { return File.Exists(Updater.Alive) && File.ReadAllText(Updater.Alive) == Program.Version; } catch (IOException) { return false; } }, 90_000);
        if (good) File.Delete(UpdateNote);
        Log.Write(good ? "Update fertig" : "Update zurückgenommen"); return good;
    }

    /// <summary>Lädt eine Datei und meldet den Stand in Prozent.</summary>
    static async Task<byte[]> Download(string url, Action<int> percent)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        using var a = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead); a.EnsureSuccessStatusCode();
        long all = a.Content.Headers.ContentLength ?? 0; using var s = await a.Content.ReadAsStreamAsync(); using var ms = new MemoryStream(); var buf = new byte[81920]; int n, last = -1;
        while ((n = await s.ReadAsync(buf)) > 0) { ms.Write(buf, 0, n); int p = all > 0 ? (int)(ms.Length * 100 / all) : 0; if (p != last) percent(last = p); }
        return ms.ToArray();
    }

    public static async Task GetAdb(Action<int> percent)
    {
        if (File.Exists(Adb)) return;
        byte[] data;
        try { data = await Download(AdbZip, percent); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException) { throw new InvalidOperationException(T("Der Download von Google ging nicht. Ist der PC im Internet?"), e); }
        using var zip = new ZipArchive(new MemoryStream(data));
        // adb.exe zuletzt: Bricht hier etwas ab, gilt der Teil noch nicht als eingerichtet.
        foreach (var f in AdbFiles.Reverse())
            (zip.GetEntry("platform-tools/" + f) ?? throw new InvalidDataException(T("Im Download von Google fehlt {0}.", f))).ExtractToFile(Path.Combine(Program.InstallDir, f), true);
    }

    /// <summary>Treiber für die CPU-Temperatur, direkt von der offiziellen Seite. Liefert false, wenn es nicht ging.</summary>
    public static async Task<bool> GetPawn(Action<int> percent)
    {
        if (HasPawn) return true;
        string exe = Path.Combine(Program.InstallDir, "PawnIO_setup.exe");
        try
        {
            var data = await Download(PawnUrl, percent);
            if (Convert.ToHexString(SHA256.HashData(data)) != PawnHash) { Log.Write("PawnIO: Datei ist nicht die erwartete"); return false; }
            File.WriteAllBytes(exe, data);
            int code = await Task.Run(() => Exec(exe, 180_000, "-install", "-silent")); Log.Write("PawnIO: " + code);
            return code is 0 or 3010 or 183; // 183: ist schon installiert
        }
        catch (Exception e) { Log.Write("PawnIO: " + e.Message); return false; }
        finally { try { File.Delete(exe); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    internal static string TaskXml(string user, string exe) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{SecurityElement.Escape(user)}</UserId></LogonTrigger></Triggers>
          <Principals><Principal id="Author"><UserId>{SecurityElement.Escape(user)}</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>
          <Settings>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority><RestartOnFailure><Interval>PT1M</Interval><Count>10</Count></RestartOnFailure>
          </Settings>
          <Actions Context="Author"><Exec><Command>{SecurityElement.Escape(exe)}</Command><Arguments>--run</Arguments></Exec></Actions>
        </Task>
        """;

    static void CreateTask()
    {
        string xml = Path.Combine(Program.InstallDir, "start.xml");
        File.WriteAllText(xml, TaskXml(WindowsIdentity.GetCurrent().Name, Program.InstalledExe), System.Text.Encoding.Unicode);
        int code = Exec(System32("schtasks.exe"), 15_000, "/Create", "/F", "/TN", Program.TaskName, "/XML", xml);
        File.Delete(xml);
        if (code != 0) throw new InvalidOperationException(T("Der automatische Start ließ sich nicht einrichten (Code {0}).", code));
    }

    public static void Start() => Exec(System32("schtasks.exe"), 15_000, "/Run", "/TN", Program.TaskName);

    /// <summary>Nach einem Update muss es laufen. Weigert sich die Aufgabenplanung, startet das Programm direkt.</summary>
    static void StartSurely()
    {
        try { Start(); } catch (Exception e) when (e is TimeoutException or System.ComponentModel.Win32Exception) { Log.Write("Start: " + e.Message); }
        for (int i = 0; i < 16; i++) { if (Process.GetProcessesByName("A5Monitor").Length > 0) return; Thread.Sleep(500); }
        Log.Write("Start über die Aufgabenplanung ging nicht, starte direkt"); Process.Start(new ProcessStartInfo(Program.InstalledExe, "--run") { UseShellExecute = false, WorkingDirectory = Program.InstallDir })?.Dispose();
    }

    static string Shortcut(string name) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), name + ".lnk");
    static readonly string[] ShortcutNames = ["PC-Anzeige", "PC Display"];

    /// <summary>Eintrag unter „Installierte Apps“ und im Startmenü. Geht das schief, läuft trotzdem alles.</summary>
    static void Register()
    {
        try
        {
            using var k = Registry.LocalMachine.CreateSubKey(UninstallKey);
            k.SetValue("DisplayName", T("PC-Anzeige")); k.SetValue("DisplayVersion", Program.Version); k.SetValue("DisplayIcon", Program.InstalledExe);
            k.SetValue("UninstallString", $"\"{Program.InstalledExe}\" --uninstall"); k.SetValue("ModifyPath", $"\"{Program.InstalledExe}\" --setup"); k.SetValue("InstallLocation", Program.InstallDir);
            k.SetValue("EstimatedSize", (int)(new FileInfo(Program.InstalledExe).Length / 1024), RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            foreach (var n in ShortcutNames) File.Delete(Shortcut(n));
            if (Type.GetTypeFromProgID("WScript.Shell") is { } t) { dynamic sh = Activator.CreateInstance(t)!; dynamic l = sh.CreateShortcut(Shortcut(T("PC-Anzeige"))); l.TargetPath = Program.InstalledExe; l.Save(); }
        }
        catch (Exception e) { Log.Write("Startmenü: " + e.Message); }
    }

    public static void Uninstall()
    {
        Exec(System32("schtasks.exe"), 15_000, "/Delete", "/F", "/TN", Program.TaskName);
        Claude.Disconnect();
        if (File.Exists(Adb)) { var ph = new Phone(Adb); if (ph.Find() == PhoneState.Ready) ph.Uninstall(); }
        StopRunning(); if (Directory.Exists(Updater.Dir)) Directory.Delete(Updater.Dir, true);
        foreach (var f in AdbFiles.Concat(["PresentMon.exe", "A5Monitor.apk", "LIZENZEN.txt"])) File.Delete(Path.Combine(Program.InstallDir, f));
        try { Registry.LocalMachine.DeleteSubKeyTree(UninstallKey, false); foreach (var n in ShortcutNames) File.Delete(Shortcut(n)); } catch (Exception e) { Log.Write("Startmenü: " + e.Message); }
        new MediaControl().ReleaseSound();
        try { SoundDesk.OldName(); } catch (Exception e) { Log.Write("Mikrofon umbenennen: " + e.Message); }
        Directory.Delete(Program.DataDir, true);
    }

    /// <summary>Dieses Programm liegt selbst im Ordner und kann sich erst nach dem Schließen löschen.</summary>
    public static void DeleteSelf() => Process.Start(new ProcessStartInfo(System32("cmd.exe"), $"/c ping -n 3 127.0.0.1 >nul & del \"{Program.InstalledExe}\" & rmdir /s /q \"{Path.Combine(Program.InstallDir, "vbcable")}\" & rmdir \"{Program.InstallDir}\"") { CreateNoWindow = true, UseShellExecute = false });

    public static void ShowLicences()
    {
        string f = Path.Combine(Path.GetTempPath(), "PC-Anzeige LIZENZEN.txt");
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("LIZENZEN.txt")!) using (var o = File.Create(f)) s.CopyTo(o);
        Process.Start("notepad.exe", $"\"{f}\"")?.Dispose();
    }
}
