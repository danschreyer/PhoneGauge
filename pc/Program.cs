using System.Diagnostics;
using System.Security.Principal;

namespace A5Monitor;

static class Program
{
    public const string TaskName = "A5Monitor";
    public static readonly string InstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "A5Monitor");
    public static readonly string InstalledExe = Path.Combine(InstallDir, "A5Monitor.exe");
    public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "A5Monitor");

    /// <summary>2.1 oder 2.0.1, die Null am Ende fällt weg.</summary>
    public static readonly string Version = typeof(Program).Assembly.GetName().Version is { } v ? v.ToString(v.Build > 0 ? 3 : 2) : "";

    public static bool IsAdmin => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--toast", var job]) return ToastOpen.Child(job);
        Directory.CreateDirectory(DataDir);
        Lang.Use(Config.Now.lang);
        string mode = args.FirstOrDefault() ?? (Same(Environment.ProcessPath, InstalledExe) ? "--run" : "--setup");

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Write("Oberfläche: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Absturz: " + e.ExceptionObject);

        if (!IsAdmin && !args.Contains("--no-admin"))
        {
            // Temperaturen und FPS gibt Windows nur mit Administratorrechten her.
            try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!, string.Join(' ', args)) { UseShellExecute = true, Verb = "runas" }); }
            catch (System.ComponentModel.Win32Exception) { return 1; }
            return 0;
        }

        if (mode == "--update") return Parts.Update() ? 0 : 1;
        if (mode is "--setup" or "--uninstall") { Application.Run(new SetupForm(mode == "--uninstall")); return 0; }

        using var single = new Mutex(true, @"Local\A5Monitor", out bool first);
        if (!first) return 0;
        Application.Run(new TrayContext());
        return 0;
    }

    static bool Same(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

static class Log
{
    static readonly object Gate = new();
    public static string File => Path.Combine(Program.DataDir, "protokoll.txt");
    public static void Write(string s)
    {
        lock (Gate)
            try
            {
                if (new FileInfo(File) is { Exists: true, Length: > 1_000_000 }) System.IO.File.Move(File, File + ".alt", true);
                System.IO.File.AppendAllText(File, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {s}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
    }
}
