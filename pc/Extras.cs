using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace A5Monitor;

/// <summary>Alles rund um Netz, Pausen am PC und hängende Programme.</summary>
sealed class Extras
{
    long _in = -1, _out, _at, _pingAt; volatile int _ping = -2;
    double? _dn, _up; NetworkInterface[] _nets = []; long _nextNets;

    /// <summary>Byte seit dem letzten Aufruf. Danach stehen in Down und Up die Mbit je Sekunde.</summary>
    public (long down, long up) Net()
    {
        long i = 0, o = 0, now = Stopwatch.GetTimestamp();
        NetworkInterface[] all = _nets;
        // Ohne Auskunft vom Netz bleiben die Felder leer, der Rest läuft weiter.
        try
        {
            // Nur Anschlüsse mit Weg ins Netz, sonst zählen virtuelle Karten doppelt. Welche das sind, ändert sich selten.
            if (Environment.TickCount64 >= _nextNets)
            {
                _nextNets = Environment.TickCount64 + 15_000;
                all = _nets = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) && n.GetIPProperties().GatewayAddresses.Count > 0).ToArray();
            }
        }
        catch (NetworkInformationException) { _dn = _up = null; _in = -1; _nextNets = 0; return (0, 0); }
        foreach (var n in all)
            try
            {
                var s = n.GetIPStatistics(); i += s.BytesReceived; o += s.BytesSent;
            }
            catch (NetworkInformationException) { _nextNets = 0; }
        double secs = _in < 0 ? 0 : Stopwatch.GetElapsedTime(_at, now).TotalSeconds;
        // Wechselt der Anschluss, springen die Zähler. So ein Sprung ist kein Verkehr.
        var d = secs > 0 && i >= _in && o >= _out && (i - _in) / secs < 1.25e9 ? (i - _in, o - _out) : (0L, 0L);
        _dn = secs > 0 ? Math.Round(d.Item1 * 8 / secs / 1e6, 2) : null; _up = secs > 0 ? Math.Round(d.Item2 * 8 / secs / 1e6, 2) : null;
        _in = i; _out = o; _at = now;
        if (Environment.TickCount64 - _pingAt > 5000) { _pingAt = Environment.TickCount64; _ = PingOnce(); }
        return d;
    }
    public double? Down => _dn;
    public double? Up => _up;
    /// <summary>Millisekunden, -1: keine Antwort, null: noch nicht gemessen.</summary>
    public int? Ping => _ping == -2 ? null : _ping;

    async Task PingOnce()
    {
        try { using var p = new Ping(); var r = await p.SendPingAsync("1.1.1.1", 1500); _ping = r.Status == IPStatus.Success ? (int)r.RoundtripTime : -1; }
        catch (Exception e) when (e is PingException or InvalidOperationException) { _ping = -1; }
    }

    /// <summary>Sekunden seit der letzten Eingabe mit Maus oder Tastatur.</summary>
    public static int Idle()
    {
        var i = new LASTINPUTINFO { cbSize = 8 };
        return GetLastInputInfo(ref i) ? (int)((uint)Environment.TickCount - i.dwTime) / 1000 : 0;
    }

    /// <summary>Programme, deren Fenster nicht mehr reagieren.</summary>
    public static Hung[] HungApps()
    {
        var pids = new HashSet<int>();
        EnumWindows((h, _) => { if (IsWindowVisible(h) && IsHungAppWindow(h)) { GetWindowThreadProcessId(h, out int pid); pids.Add(pid); } return true; }, 0);
        var list = new List<Hung>();
        foreach (int pid in pids)
            try { using var p = Process.GetProcessById(pid); if (Allowed(p)) { var a = AppInfo.Get(p.ProcessName, pid); list.Add(new Hung(a.Key, a.Title)); } }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException) { }
        return list.DistinctBy(x => x.k).ToArray();
    }

    // Ohne diese Programme läuft Windows oder diese Anzeige nicht weiter.
    static readonly HashSet<string> Keep = new(StringComparer.OrdinalIgnoreCase) { "explorer", "dwm", "csrss", "wininit", "winlogon", "services", "lsass", "smss", "svchost", "fontdrvhost", "sihost", "audiodg", "MsMpEng", "System", "Registry", "Memory Compression", "A5Monitor", "PresentMon", "adb" };
    static bool Allowed(Process p) => !Keep.Contains(p.ProcessName) && p.SessionId != 0 && p.Id != Environment.ProcessId;

    /// <summary>Beendet alle Prozesse eines Programms und liefert einen Satz fürs Handy.</summary>
    public static string End(string key, bool force)
    {
        if (AppInfo.Find(key) is not { } a) return T("Das Programm läuft nicht mehr.");
        int hit = 0; bool blocked = false;
        foreach (var p in Process.GetProcessesByName(a.process))
            using (p)
                try
                {
                    if (!Allowed(p) || !IsProcessCritical(p.Handle, out bool critical) || critical) { blocked = true; continue; }
                    if (force) { p.Kill(); hit++; } else if (p.CloseMainWindow()) hit++;
                }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { Log.Write($"Beenden {a.process}: {e.Message}"); }
        Log.Write($"Vom Handy beendet: {a.process}, {hit} Prozesse, sofort: {force}");
        return hit > 0 ? a.title + (force ? T(" ist beendet.") : T(" wird geschlossen.")) : blocked ? a.title + T(" gehört zu Windows oder zur Anzeige und bleibt an.") : force ? a.title + T(" läuft nicht mehr.") : a.title + T(" hat kein Fenster zum Schließen.");
    }

    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
    delegate bool EnumProc(nint h, nint l);
    [DllImport("user32")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc f, nint l);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern bool IsHungAppWindow(nint h);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(nint h, out int pid);
    [DllImport("kernel32", SetLastError = true)] static extern bool IsProcessCritical(nint h, out bool critical);
}
