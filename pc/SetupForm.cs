using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security;
using System.Security.Principal;

namespace A5Monitor;

sealed class SetupForm : Form
{
    const string AdbZip = "https://dl.google.com/android/repository/platform-tools-latest-windows.zip";
    static readonly string[] AdbFiles = ["adb.exe", "AdbWinApi.dll", "AdbWinUsbApi.dll", "NOTICE.txt"];

    readonly Label _head = new() { Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true, MaximumSize = new Size(560, 0) };
    readonly Label _text = new() { Font = new Font("Segoe UI", 11), AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(3, 12, 3, 12) };
    readonly Label _state = new() { Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = true, MaximumSize = new Size(560, 0), ForeColor = Color.FromArgb(0, 90, 180) };
    readonly Button _go = new() { Font = new Font("Segoe UI", 11), AutoSize = true, Padding = new Padding(14, 6, 14, 6), Margin = new Padding(3, 18, 3, 3) };
    readonly bool _uninstall;
    bool _busy;

    public SetupForm(bool uninstall)
    {
        _uninstall = uninstall;
        Text = "PC-Anzeige für das Galaxy A5"; Icon = AppIcon.Create(); BackColor = Color.White;
        ClientSize = new Size(620, 470); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(26) };
        p.Controls.AddRange([_head, _text, _state, _go]);
        Controls.Add(p);
        _go.Click += async (_, _) => await Run();
        FormClosing += (_, e) => { if (_busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = MessageBox.Show(this, "Die Einrichtung ist noch nicht fertig. Trotzdem abbrechen?", Text, MessageBoxButtons.YesNo) == DialogResult.No; };
        if (uninstall) Show("Alles wieder entfernen?", "Das Programm, der automatische Start und die App am Handy werden gelöscht.\n\nDer Treiber PawnIO bleibt, weil ihn auch andere Programme brauchen können. Du kannst ihn in Windows unter Einstellungen, Apps löschen.", "", "Entfernen");
        else Show("PC-Anzeige " + Program.Version + " einrichten",
            "Das hier wird eingerichtet:\n\n•  das Programm, das mit Windows startet\n•  der Treiber PawnIO, ohne den es keine CPU-Temperatur gibt\n•  die USB-Werkzeuge von Google, damit der PC das Handy wecken kann (Download, dafür gelten Googles Bedingungen)\n•  die App auf dem Handy\n\nSteck das A5 schon einmal mit einem Kabel an, das auch Daten überträgt.", "", "Einrichten");
    }

    void Show(string head, string text, string state, string? button)
    {
        _head.Text = head; _text.Text = text; _state.Text = state; _go.Visible = button != null; if (button != null) _go.Text = button;
    }

    public static string Describe(PhoneState s) => s switch
    {
        PhoneState.None => "Kein Handy gefunden",
        PhoneState.NeedsPermission => "Handy gefunden, wartet auf deine Erlaubnis",
        PhoneState.Offline => "Handy antwortet noch nicht",
        PhoneState.OtherPhone => "Das angesteckte Handy ist kein Galaxy A5 (2017)",
        _ => "Handy gefunden"
    };

    async Task Run()
    {
        if (_busy) return;
        _busy = true; _go.Enabled = false;
        try { if (_uninstall) await Uninstall(); else await Install(); }
        catch (Exception e)
        {
            Log.Write("Einrichtung: " + e);
            Show("Das hat nicht geklappt", e.Message + "\n\nDu kannst es gleich noch einmal versuchen. Die Einzelheiten stehen in\n" + Log.File, "", "Noch einmal");
        }
        finally { _busy = false; _go.Enabled = true; }
    }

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
        if (!p.WaitForExit(timeoutMs)) throw new TimeoutException(Path.GetFileName(exe) + " braucht zu lange.");
        return p.ExitCode;
    }

    static string System32(string exe) => Path.Combine(Environment.SystemDirectory, exe);

    static void StopRunning()
    {
        if (File.Exists(Path.Combine(Program.InstallDir, "adb.exe"))) try { Exec(Path.Combine(Program.InstallDir, "adb.exe"), 5000, "kill-server"); } catch (TimeoutException) { }
        foreach (string n in new[] { "A5Monitor", "PresentMon", "adb" })
            foreach (var p in Process.GetProcessesByName(n))
                using (p)
                    try { if (p.Id != Environment.ProcessId && p.MainModule?.FileName.StartsWith(Program.InstallDir + "\\", StringComparison.OrdinalIgnoreCase) == true) { p.Kill(); p.WaitForExit(5000); } }
                    catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    async Task Install()
    {
        Show("Programm wird eingerichtet", "Das dauert etwa eine Minute.", "Dateien werden kopiert …", null);
        await Task.Run(() =>
        {
            StopRunning();
            Directory.CreateDirectory(Program.InstallDir);
            if (!string.Equals(Environment.ProcessPath, Program.InstalledExe, StringComparison.OrdinalIgnoreCase)) File.Copy(Environment.ProcessPath!, Program.InstalledExe, true);
            foreach (var f in new[] { "PresentMon.exe", "A5Monitor.apk" }) Extract(f);
            Claude.Disconnect();
        });

        bool driver = LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;
        if (!driver)
        {
            _state.Text = "Treiber für die CPU-Temperatur wird installiert …";
            driver = await Task.Run(() =>
            {
                Extract("PawnIO_setup.exe");
                string exe = Path.Combine(Program.InstallDir, "PawnIO_setup.exe");
                int code = Exec(exe, 180_000, "-install", "-silent");
                Log.Write("PawnIO: " + code);
                File.Delete(exe);
                return code is 0 or 3010 or 183; // 183: ist schon installiert
            });
        }

        _state.Text = "USB-Werkzeuge werden geladen …";
        string adb = Path.Combine(Program.InstallDir, "adb.exe");
        if (!File.Exists(adb)) await DownloadAdb();
        await Task.Run(CreateTask);

        var phone = new Phone(adb);
        await WaitForPhone(phone);

        Show("Handy wird eingerichtet", "Lass das Kabel stecken.", "App wird installiert …", null);
        var (ok, text) = await Task.Run(() => phone.Install(Path.Combine(Program.InstallDir, "A5Monitor.apk")));
        if (!ok) throw new InvalidOperationException("Die App ließ sich nicht installieren: " + text);
        await Task.Run(phone.Prepare);
        await Task.Run(() => Exec(System32("schtasks.exe"), 15_000, "/Run", "/TN", Program.TaskName));

        Show("Fertig", "Gleich geht am Handy die Anzeige an. Ab jetzt startet sie jedes Mal mit Windows.\n\n" +
            "Damit der Akku lange hält, während der PC aus ist, schalte am Handy noch den Flugmodus ein.\n\n" +
            "Unten rechts neben der Uhr findest du das Symbol der PC-Anzeige. Dort kannst du sie pausieren oder wieder entfernen." +
            (driver ? "" : "\n\nDer Treiber für die CPU-Temperatur ließ sich nicht installieren. Alles andere geht trotzdem."), "", null);
    }

    static async Task DownloadAdb()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        byte[] data;
        try { data = await http.GetByteArrayAsync(AdbZip); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { throw new InvalidOperationException("Der Download von Google ging nicht. Ist der PC im Internet?", e); }
        using var zip = new ZipArchive(new MemoryStream(data));
        foreach (var f in AdbFiles)
            (zip.GetEntry("platform-tools/" + f) ?? throw new InvalidDataException("Im Download von Google fehlt " + f)).ExtractToFile(Path.Combine(Program.InstallDir, f), true);
    }

    async Task WaitForPhone(Phone phone)
    {
        const string how = "Am Handy, nur dieses eine Mal:\n\n" +
            "1.  Einstellungen öffnen, dann Telefoninfo, dann Softwareinformationen.\n" +
            "2.  Siebenmal schnell auf \"Buildnummer\" tippen.\n" +
            "3.  Zurück zu den Einstellungen, ganz unten auf \"Entwickleroptionen\".\n" +
            "4.  \"USB-Debugging\" einschalten.\n" +
            "5.  Bei der Frage am Handy den Haken bei \"Immer von diesem Computer zulassen\" setzen und OK tippen.\n\n" +
            "Danach geht es hier von selbst weiter.";
        Show("Jetzt ist das Handy dran", how, "Handy wird gesucht …", null);
        var t = Stopwatch.StartNew();
        while (!IsDisposed)
        {
            var s = await Task.Run(phone.Find);
            if (s == PhoneState.Ready) return;
            _state.Text = Describe(s) + " …" + (s == PhoneState.None && t.Elapsed.TotalMinutes > 2
                ? "\nFalls USB-Debugging schon an ist: anderes Kabel probieren oder den Samsung-USB-Treiber installieren (auf samsung.com nach \"Android USB Driver for Windows\" suchen)." : "");
            await Task.Delay(1500);
        }
        throw new OperationCanceledException();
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
        if (code != 0) throw new InvalidOperationException("Der automatische Start ließ sich nicht einrichten (Code " + code + ").");
    }

    async Task Uninstall()
    {
        Show("Wird entfernt", "Einen Moment.", "", null);
        await Task.Run(() =>
        {
            Exec(System32("schtasks.exe"), 15_000, "/Delete", "/F", "/TN", Program.TaskName);
            Claude.Disconnect();
            string adb = Path.Combine(Program.InstallDir, "adb.exe");
            if (File.Exists(adb)) { var ph = new Phone(adb); if (ph.Find() == PhoneState.Ready) ph.Uninstall(); }
            StopRunning();
            foreach (var f in AdbFiles.Concat(["PresentMon.exe", "A5Monitor.apk"])) File.Delete(Path.Combine(Program.InstallDir, f));
            new MediaControl().ReleaseSound();
            try { SoundDesk.OldName(); } catch (Exception e) { Log.Write("Mikrofon umbenennen: " + e.Message); }
            Directory.Delete(Program.DataDir, true);
        });
        // Dieses Programm liegt selbst im Ordner und kann sich erst nach dem Schließen löschen.
        FormClosed += (_, _) => Process.Start(new ProcessStartInfo(System32("cmd.exe"), $"/c ping -n 3 127.0.0.1 >nul & del \"{Program.InstalledExe}\" & rmdir \"{Program.InstallDir}\"") { CreateNoWindow = true, UseShellExecute = false });
        Show("Entfernt", "Die PC-Anzeige ist weg. Du kannst dieses Fenster schließen und am Handy das USB-Debugging wieder ausschalten.", "", null);
    }
}
