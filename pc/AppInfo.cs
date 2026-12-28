using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace A5Monitor;

/// <summary>Lesbarer Name und Symbol zu einem Prozessnamen. Beides wird nur einmal geholt.</summary>
sealed record AppInfo(string Key, string Title, string Icon)
{
    static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase) {
        ["ApplicationFrameHost"] = "Windows-App", ["dwm"] = "Windows-Oberfläche", ["explorer"] = "Windows-Explorer", ["svchost"] = "Windows-Dienste", ["MsMpEng"] = "Virenschutz", ["A5Monitor"] = "PC-Anzeige", ["PresentMon"] = "PC-Anzeige, FPS",
        ["steamwebhelper"] = "Steam", ["steam"] = "Steam", ["chrome"] = "Chrome", ["msedge"] = "Edge", ["firefox"] = "Firefox", ["Spotify"] = "Spotify", ["Discord"] = "Discord", ["claude"] = "Claude",
        ["SearchHost"] = "Windows-Suche", ["StartMenuExperienceHost"] = "Startmenü", ["ShellExperienceHost"] = "Windows-Leiste", ["audiodg"] = "Windows-Ton", ["Taskmgr"] = "Task-Manager", ["csrss"] = "Windows-Kern",
        ["lsass"] = "Windows-Anmeldung", ["WmiPrvSE"] = "Windows-Verwaltung", ["TiWorker"] = "Windows-Update", ["Memory Compression"] = "Speicher-Komprimierung", ["#system"] = "Systemtöne" };
    static readonly Dictionary<string, AppInfo> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static string KeyOf(string process) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(process.ToLowerInvariant())))[..8];

    public static AppInfo Get(string process, int pid)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(process, out var hit)) return hit;
            string? file = null, title = Names.GetValueOrDefault(process) is { } n ? T(n) : null;
            try { if (pid > 0) { using var p = Process.GetProcessById(pid); file = p.MainModule?.FileName; } }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
            string icon = "";
            if (file != null)
                try { title ??= Short(FileVersionInfo.GetVersionInfo(file).FileDescription); icon = IconOf(file); }
                catch (Exception e) when (e is IOException or ExternalException or ArgumentException) { }
            return Cache[process] = new AppInfo(KeyOf(process), title ?? process, icon);
        }
    }

    /// <summary>Prozessname zum Kürzel, falls das Programm schon einmal vorkam.</summary>
    public static (string process, string title)? Find(string key) { lock (Cache) { var x = Cache.FirstOrDefault(c => c.Value.Key == key); return x.Key == null ? null : (x.Key, x.Value.Title); } }

    /// <summary>Nach einem Wechsel der Sprache heißen manche Programme anders.</summary>
    public static void Forget() { lock (Cache) Cache.Clear(); }

    /// <summary>Alle Symbole, die bisher gebraucht wurden.</summary>
    public static (string key, string png)[] Icons() { lock (Cache) return Cache.Values.Select(i => (i.Key, i.Icon)).ToArray(); }

    static string? Short(string? s) => s?.Trim() is { Length: > 1 and <= 28 } t ? t : null;

    static string IconOf(string file)
    {
        if (SHDefExtractIcon(file, 0, 0, out nint h, 0, 96) != 0 || h == 0) return "";
        try
        {
            using var i = System.Drawing.Icon.FromHandle(h); using var b = i.ToBitmap(); using var ms = new MemoryStream();
            b.Save(ms, ImageFormat.Png);
            return ms.Length < 60_000 ? Convert.ToBase64String(ms.ToArray()) : "";
        }
        finally { DestroyIcon(h); }
    }

    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHDefExtractIcon(string file, int index, uint flags, out nint large, nint small, uint size);
    [DllImport("user32")] static extern bool DestroyIcon(nint h);
}
