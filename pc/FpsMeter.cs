using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace A5Monitor;

/// <summary>Wertet die Frame-Zeilen von PresentMon aus. Zeiten in Sekunden kommen von außen, damit es testbar bleibt.</summary>
sealed class FrameStats
{
    // Programme, die auch viele Bilder zeichnen, aber keine Spiele sind.
    static readonly HashSet<string> NoGame = new(StringComparer.OrdinalIgnoreCase) {
        "dwm", "explorer", "chrome", "msedge", "firefox", "opera", "opera_gx", "brave", "vivaldi", "claude", "spotify", "discord", "steam", "steamwebhelper",
        "epicgameslauncher", "searchhost", "searchapp", "startmenuexperiencehost", "shellexperiencehost", "textinputhost", "lockapp", "applicationframehost", "systemsettings", "taskmgr",
        "code", "devenv", "winword", "excel", "powerpnt", "outlook", "olk", "teams", "ms-teams", "whatsapp", "telegram", "msedgewebview2", "vlc", "obs64", "nvidia app", "nvcontainer",
        "nvidia overlay", "radeonsoftware", "gamebar", "gamebarftserver", "windowsterminal", "notepad", "photos", "phoneexperiencehost", "widgets", "snippingtool", "zoom", "a5monitor", "logonui" };

    sealed class Chain { public string App = ""; public int Pid; public double Usual; public readonly Queue<(double at, double ms, double stamp, bool jerk)> Frames = new(); }
    readonly Dictionary<(int pid, string chain), Chain> _chains = new();
    int _iApp = -1, _iPid, _iChain, _iMs, _iTime, _iMode, _iSource, _iUntil;
    // Wann an welchem Monitor ein neues Bild erschienen ist, egal welches Programm es gezeichnet hat.
    readonly Dictionary<int, List<double>> _screens = [];
    bool _qpc; double _late, _bucket = double.NegativeInfinity; double _bucketAt;
    int _lastGame;
    double _unit = 1;
    double _offset = double.NegativeInfinity; bool _desktopSeen; long _rows; string _header = "";

    public void Line(string line, double now)
    {
        var c = line.Split(',');
        if (_iApp < 0 || c[0] == "Application")
        {
            _iApp = Array.IndexOf(c, "Application"); _iPid = Array.IndexOf(c, "ProcessID"); _iChain = Array.IndexOf(c, "SwapChainAddress");
            _iMs = Array.FindIndex(c, x => x.Equals("MsBetweenPresents", StringComparison.OrdinalIgnoreCase));
            _iTime = Array.FindIndex(c, x => x is "TimeInSeconds" or "TimeInMs" or "TimeInQPC"); _qpc = _iTime >= 0 && c[_iTime] == "TimeInQPC";
            _unit = _qpc ? 1d / Stopwatch.Frequency : _iTime >= 0 && c[_iTime] == "TimeInMs" ? .001 : 1;
            _iMode = Array.IndexOf(c, "PresentMode"); _iSource = Array.IndexOf(c, "VidPnSourceId"); _iUntil = Array.IndexOf(c, "MsUntilDisplayed");
            Reset();
            _header = line;
            if (_iPid < 0 || _iChain < 0 || _iMs < 0) _iApp = -1;
            return;
        }
        if (c.Length <= Math.Max(_iMs, Math.Max(_iPid, _iChain))) return;
        if (!int.TryParse(c[_iPid], out int pid) || !double.TryParse(c[_iMs], NumberStyles.Float, CultureInfo.InvariantCulture, out double ms) || ms <= 0) return;
        double stamp = _iTime >= 0 && _iTime < c.Length && double.TryParse(c[_iTime], NumberStyles.Float, CultureInfo.InvariantCulture, out double ts) ? ts * _unit : now;
        lock (_chains)
        {
            // Der Versatz gilt für die letzten 30 bis 60 Sekunden, sonst laufen die beiden Uhren über Stunden auseinander.
            if (now - _bucketAt > 30) { _offset = _bucket; _bucket = double.NegativeInfinity; _bucketAt = now; }
            _bucket = Math.Max(_bucket, stamp - now); _offset = Math.Max(_offset, _bucket);
            if (!_chains.TryGetValue((pid, c[_iChain]), out var ch)) _chains[(pid, c[_iChain])] = ch = new Chain { Pid = pid, App = Path.GetFileNameWithoutExtension(c[_iApp]) };
            // Ein Ruckler: deutlich länger als die Bilder davor und lang genug, um ihn zu sehen.
            bool jerk = ch.Usual > 0 && ms > 25 && ms > 2.5 * ch.Usual;
            ch.Usual = ch.Usual == 0 ? ms : ch.Usual + (Math.Min(ms, 3 * ch.Usual) - ch.Usual) * .05;
            ch.Frames.Enqueue((now, ms, stamp, jerk));
            _rows++;
            if (IsDesktop(ch.App, pid)) _desktopSeen = true;
            if (_iSource < 0 || _iUntil < 0 || c.Length <= Math.Max(_iSource, _iUntil) || !int.TryParse(c[_iSource], out int source)
                || !double.TryParse(c[_iUntil], NumberStyles.Float, CultureInfo.InvariantCulture, out double until) || until <= 0) return;
            // Was Windows erst zusammensetzt, steckt schon in den Bildern von dwm.exe.
            if (_desktopSeen && _iMode >= 0 && c[_iMode].StartsWith("Composed", StringComparison.Ordinal)) return;
            if (!_screens.TryGetValue(source, out var list)) _screens[source] = list = [];
            double shownAt = stamp + until / 1000; list.Add(shownAt);
            _late = Math.Max(_late, now + Offset - shownAt);
            if (list.Count > 4000) list.RemoveRange(0, 2000);
        }
    }

    // Zählt PresentMon mit derselben Uhr wie wir, gibt es keinen Versatz zu schätzen.
    double Offset => _qpc && _offset is > -5 and < .1 ? 0 : _offset;

    /// <summary>Prozessnummern von dwm.exe, falls PresentMon den Namen nicht lesen darf.</summary>
    public HashSet<int> DesktopPids = [];
    bool IsDesktop(string app, int pid) => app.Equals("dwm", StringComparison.OrdinalIgnoreCase) || DesktopPids.Contains(pid);

    /// <summary>Für die Messwerte-Datei: wer in den letzten fünf Sekunden wie viele Bilder gemeldet hat.</summary>
    public string Describe(double now)
    {
        lock (_chains)
        {
            double late = _late; _late = 0;
            return $"Bilder: {_rows} Zeilen, Versatz {_offset:0.00}, höchstens {late:0.00} s verspätet, Spalten {_header}{Environment.NewLine}"
                + string.Concat(_screens.OrderBy(x => x.Key).Select(x => $"  Monitor {x.Key}: {x.Value.Count(t => t > now + Offset - 7 && t <= now + Offset - 2) / 5d:0.0} neue Bilder je Sekunde{Environment.NewLine}"))
                + string.Join(Environment.NewLine, _chains.Select(x => $"  {x.Value.App} ({x.Key.pid}, {x.Key.chain}): {x.Value.Frames.Count(f => f.at > now - 5) / 5d:0.0} je Sekunde"));
        }
    }

    public bool Empty { get { lock (_chains) return _rows == 0; } }

    /// <summary>PresentMon startet neu: Seine Uhr beginnt wieder bei null.</summary>
    public void Reset() { lock (_chains) { _chains.Clear(); _screens.Clear(); _offset = _bucket = double.NegativeInfinity; _bucketAt = 0; _late = 0; _desktopSeen = false; _rows = 0; } }

    // Ab dieser Lücke zwischen zwei Bildern bewegt sich nichts mehr flüssig: blinkender Cursor, Uhr, einzelne Buchstaben.
    const double Pause = .06;

    /// <summary>
    /// Wie schnell in der Sekunde vor end neue Bilder am Monitor erschienen sind, gemessen nur solange sich etwas bewegt hat.
    /// Stand das Bild praktisch still, ist es 0. times ist sortiert.
    /// </summary>
    public static int Motion(List<double> times, double end, int hz)
    {
        double prev = double.NegativeInfinity, active = 0; int n = 0;
        foreach (double t in times)
        {
            if (t <= end - 1 - Pause) continue;
            if (t > end) break;
            double gap = t - prev;
            if (gap < .5 / hz) continue; // zweite Ebene im selben Bild
            if (gap <= Pause) { active += gap; n++; }
            prev = t;
        }
        return active < .2 ? 0 : Math.Min(hz, (int)Math.Round(n / active));
    }

    /// <summary>
    /// Die FPS am Ausgang der Grafikkarte, als letzte Messpunkte im Abstand von 0,25 s. Im Spiel sind es die Bilder vom Spiel (g ist wahr),
    /// sonst die neuen Bilder am Monitor mit der meisten Bewegung. hz ist der schnellste Monitor.
    /// </summary>
    public Shown? ReadShown(int foregroundPid, int? hz, double now)
    {
        lock (_chains)
        {
            if (_rows == 0) return null;
            if (_screens.Count == 0) return ReadChains(foregroundPid, hz, now);
            double t = now + Offset;
            long last = (long)Math.Floor((t - 2) * 4);
            var v = new int[10]; var jerks = new int[10];
            var game = Of(foregroundPid, now) == null ? null : _chains.Values.Where(x => x.Pid == foregroundPid).MaxBy(x => x.Frames.Count(f => f.at > now - 1.5));
            if (game != null)
            {
                foreach (var f in game.Frames)
                    for (int i = 0; i < v.Length; i++) { double end = (last - v.Length + 1 + i) / 4d; if (f.stamp > end - 1 && f.stamp <= end) v[i]++; if (f.jerk && f.stamp > end - .25 && f.stamp <= end) jerks[i]++; }
                return new Shown(last, v, jerks, true);
            }
            foreach (var list in _screens.Values)
            {
                list.RemoveAll(x => x < t - 8); list.Sort();
                for (int i = 0; i < v.Length; i++) v[i] = Math.Max(v[i], Motion(list, (last - v.Length + 1 + i) / 4d, hz ?? 60));
            }
            return new Shown(last, v, jerks);
        }
    }

    /// <summary>
    /// Rückfall, solange PresentMon keine Anzeigezeiten liefert: im Spiel die Bilder vom Spiel, sonst die neuen Bilder am Monitor, als letzte Messpunkte im Abstand von 0,25 s.
    /// Fenster und Desktop setzt Windows selbst zusammen (dwm.exe). Ein Vollbildspiel geht daran vorbei, deshalb zählt der größere der beiden Werte.
    /// Meldet sich dwm.exe gar nicht, zählt das Programm mit den meisten Bildern.
    /// Die Zeilen kommen schubweise an, darum gelten ihre eigenen Zeitstempel und anderthalb Sekunden Abstand zur Gegenwart.
    /// </summary>
    Shown? ReadChains(int foregroundPid, int? hz, double now)
    {
        lock (_chains)
        {
            if (_rows == 0) return null;
            long last = (long)Math.Floor((now + _offset - 1.5) * 4);
            var v = new int[10]; var jerks = new int[10];
            foreach (var ch in _chains.Where(x => !_desktopSeen || x.Key.pid == foregroundPid || IsDesktop(x.Value.App, x.Key.pid)).Select(x => x.Value))
            {
                bool game = !IsDesktop(ch.App, 0) && !NoGame.Contains(ch.App) && ch.Pid == foregroundPid;
                int cap = game ? int.MaxValue : hz ?? int.MaxValue;
                var n = new int[v.Length];
                foreach (var f in ch.Frames)
                    for (int i = 0; i < n.Length; i++) { double end = (last - n.Length + 1 + i) / 4d; if (f.stamp > end - 1 && f.stamp <= end) n[i]++; if (game && f.jerk && f.stamp > end - .25 && f.stamp <= end) jerks[i]++; }
                for (int i = 0; i < n.Length; i++) v[i] = Math.Max(v[i], Math.Min(n[i], cap));
            }
            return new Shown(last, v, jerks);
        }
    }

    public Fps? Read(int foregroundPid, double now)
    {
        lock (_chains)
        {
            foreach (var k in _chains.Keys.ToArray())
            {
                var f = _chains[k].Frames;
                while (f.Count > 0 && f.Peek().at < now - 60) f.Dequeue();
                if (f.Count == 0) _chains.Remove(k);
            }
            var r = Of(foregroundPid, now);
            if (r != null) { _lastGame = foregroundPid; return r; }
            // Kurz auf den Desktop gewechselt: das Spiel im Hintergrund weiter zeigen.
            return _lastGame != 0 ? Of(_lastGame, now) : null;
        }
    }

    Fps? Of(int pid, double now)
    {
        var best = _chains.Where(x => x.Key.pid == pid && !NoGame.Contains(x.Value.App)).Select(x => (x.Value, n: x.Value.Frames.Count(f => f.at > now - 1.5)))
            .OrderByDescending(x => x.n).FirstOrDefault();
        if (best.Value == null) return null;
        var recent = best.Value.Frames.Where(f => f.at > now - 1.5).Select(f => f.ms).ToList();
        if (recent.Count < 5) return null;
        var all = best.Value.Frames.Select(f => f.ms).ToArray();
        var slow = all.OrderDescending().Take(Math.Max(1, all.Length / 100)).Average();
        double median = all.Order().ElementAt(all.Length / 2);
        return new Fps(Math.Round(1000 / recent.Average(), 1), Math.Round(1000 / all.Average(), 1), Math.Round(1000 / slow, 1), all.Count(x => x > 25 && x > 2.5 * median), best.Value.App, pid);
    }
}

sealed class FpsMeter : IDisposable
{
    readonly FrameStats _stats = new();
    readonly CancellationTokenSource _stop = new();
    Process? _p;
    static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    public void Start(string exe) => new Thread(() => Loop(exe)) { IsBackground = true, Name = "fps" }.Start();

    void Loop(string exe)
    {
        int wait = 5; bool plain = false;
        while (!_stop.IsCancellationRequested)
        {
            var t = Stopwatch.StartNew();
            var dwm = Process.GetProcessesByName("dwm"); _stats.DesktopPids = dwm.Select(x => x.Id).ToHashSet(); foreach (var x in dwm) x.Dispose();
            try
            {
                // Ohne die Anzeige-Verfolgung fehlen Vulkan-Spiele und auf neueren Windows-Versionen auch der Desktop: Beide melden sich nur beim Grafikkern.
                using var p = _p = Process.Start(new ProcessStartInfo(exe, "--output_stdout --no_console_stats --session_name A5Monitor --stop_existing_session --no_track_gpu --no_track_input" + (plain ? "" : " --qpc_time --write_display_metadata"))
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })!;
                p.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Log.Write("FPS-Messung: " + e.Data); };
                p.BeginErrorReadLine();
                Cost.Thread("fps");
                while (p.StandardOutput.ReadLine() is { } line) _stats.Line(line, Now);
                p.WaitForExit(2000);
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { Log.Write("FPS-Messung: " + e.Message); }
            // Kam mit den Anzeigezeiten keine einzige Zeile, geht es ohne weiter.
            if (_stats.Empty && !_stop.IsCancellationRequested) { plain = !plain; Log.Write("FPS-Messung: endete ohne Werte"); }
            _stats.Reset();
            wait = t.Elapsed.TotalMinutes > 5 ? 5 : Math.Min(wait * 2, 300);
            _stop.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(wait));
        }
    }

    public Fps? Read()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        return _stats.Read(pid, Now);
    }

    public string Describe() => _stats.Describe(Now);

    public Shown? ReadShown()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        return _stats.ReadShown(pid, FastestHz(), Now);
    }

    // Die Einstellungen der Monitore ändern sich fast nie, die Abfrage geht aber bis zum Grafiktreiber.
    static int? _fastest, _here; static long _nextFastest, _nextHere;
    static int? FastestHz()
    {
        if (Environment.TickCount64 < _nextFastest) return _fastest;
        _nextFastest = Environment.TickCount64 + 10_000;
        int best = 0;
        for (int i = 1; i <= 8; i++) { var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() }; if (EnumDisplaySettings($@"\\.\DISPLAY{i}", -1, ref dm)) best = Math.Max(best, dm.dmDisplayFrequency); }
        return _fastest = best > 1 ? best : null;
    }

    public static int? MonitorHz()
    {
        if (Environment.TickCount64 < _nextHere) return _here;
        _nextHere = Environment.TickCount64 + 4_000; return _here = ReadHz();
    }

    static int? ReadHz()
    {
        var mi = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
        if (!GetMonitorInfo(MonitorFromWindow(GetForegroundWindow(), 1), ref mi)) return null;
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        return EnumDisplaySettings(mi.szDevice, -1, ref dm) && dm.dmDisplayFrequency > 1 ? dm.dmDisplayFrequency : null;
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _p?.Kill(); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern int GetWindowThreadProcessId(nint h, out int pid);
    [DllImport("user32")] static extern nint MonitorFromWindow(nint h, int flags);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(nint m, ref MONITORINFOEX i);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEX { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra; public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency, dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }
}
