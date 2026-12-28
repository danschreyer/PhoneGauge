using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;

namespace A5Monitor;

/// <summary>Liest Hardwarewerte. Nur aus einem einzigen Thread benutzen.</summary>
sealed class Sensors : IDisposable
{
    readonly Computer _pc = new();
    readonly Dictionary<Identifier, long> _nextUpdate = new();
    readonly HashSet<string> _failed = new();
    Dictionary<int, long> _lastCpu = new();
    long _lastTop;
    Nvml? _nv;
    Top[] _top = [];
    /// <summary>Prozesse aller Browser. Jeder offene Tab hat ungefähr einen eigenen.</summary>
    public int BrowserParts { get; private set; }
    static readonly HashSet<string> Browsers = new(StringComparer.OrdinalIgnoreCase) { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi" };
    public Top[] TopMemory { get; private set; } = [];
    /// <summary>Eigener Verbrauch, über rund eine Minute geglättet.</summary>
    public Own? Own { get; private set; }
    double _own = -1;

    public void Open()
    {
        _pc.Open();
        _nv = Nvml.Open();
        // Einzeln einschalten: Macht ein Bauteil Ärger, laufen die anderen trotzdem.
        foreach (var (name, on) in new (string, Action)[] { ("CPU", () => _pc.IsCpuEnabled = true), ("GPU", () => _pc.IsGpuEnabled = true),
            ("Mainboard", () => _pc.IsMotherboardEnabled = true), ("RAM", () => _pc.IsMemoryEnabled = true), ("Festplatten", () => _pc.IsStorageEnabled = true) })
            try { on(); } catch (Exception e) { Log.Write($"Sensoren {name}: {e.Message}"); }
    }

    public void Dispose() { _nv?.Dispose(); try { _pc.Close(); } catch (Exception e) { Log.Write("Sensoren schließen: " + e.Message); } }

    // Festplatten selten fragen, damit sie nicht dauernd aufwachen.
    // Grafikkarte und Mainboard sind teuer abzufragen. Bei NVIDIA kommen die schnellen Werte ohnehin über NVML.
    int Interval(HardwareType t) => t switch { HardwareType.Storage => 60_000, HardwareType.Memory => 5_000, HardwareType.Motherboard => 1_900, HardwareType.GpuNvidia when _nv != null => 2_900, HardwareType.GpuIntel or HardwareType.GpuAmd when _nv != null => int.MaxValue, _ => 0 };

    void Update(IHardware h)
    {
        long now = Environment.TickCount64;
        if (_nextUpdate.TryGetValue(h.Identifier, out long next) && now < next) return;
        _nextUpdate[h.Identifier] = now + Interval(h.HardwareType);
        try { h.Update(); foreach (var s in h.SubHardware) s.Update(); }
        catch (Exception e) { if (_failed.Add(h.Name)) Log.Write($"Sensor {h.Name}: {e.Message}"); }
    }

    static IEnumerable<ISensor> All(IHardware h) => h.Sensors.Concat(h.SubHardware.SelectMany(All));

    internal static double? Num(float? v) => v is { } f && float.IsFinite(f) ? Math.Round(f, 2) : null;

    static double? Pick(IEnumerable<ISensor> s, SensorType t, params string[] names)
    {
        var list = s.Where(x => x.SensorType == t).ToList();
        foreach (string n in names)
            if (list.FirstOrDefault(x => x.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase) && Num(x.Value) != null) is { } hit) return Num(hit.Value);
        return null;
    }

    // 0 Grad heißt bei Temperaturen: Fühler antwortet nicht.
    static double? Temp(double? t) => t is > 0 and < 150 ? t : null;

    long _memoryUntil = Environment.TickCount64 + 40_000;
    public void Refresh()
    {
        foreach (var h in _pc.Hardware.ToArray()) Update(h);
        // Die meisten Riegel haben keinen Fühler. Danach zu suchen kostet jedes Mal Zeit am Bus vom Mainboard.
        if (_memoryUntil == 0 || Environment.TickCount64 < _memoryUntil) return;
        _memoryUntil = 0;
        if (!_pc.Hardware.Where(x => x.HardwareType == HardwareType.Memory).SelectMany(All).Any(x => x.SensorType == SensorType.Temperature && Temp(Num(x.Value)) != null)) _pc.IsMemoryEnabled = false;
    }

    public Cpu? ReadCpu()
    {
        var h = _pc.Hardware.FirstOrDefault(x => x.HardwareType == HardwareType.Cpu);
        if (h == null) return null;
        var s = All(h).ToList();
        var cores = s.Where(x => x.SensorType == SensorType.Load).Select(x => (x, m: Regex.Match(x.Name, @"Core #(\d+)"))).Where(x => x.m.Success)
            .GroupBy(x => int.Parse(x.m.Groups[1].Value)).OrderBy(g => g.Key).Select(g => Math.Round(g.Average(x => Num(x.x.Value) ?? 0), 1)).ToArray();
        var clocks = s.Where(x => x.SensorType == SensorType.Clock && x.Name.Contains("Core") && !x.Name.Contains("Effective")).Select(x => Num(x.Value)).Where(x => x > 0).ToList();
        double? temp = Temp(Pick(s, SensorType.Temperature, "CPU Package", "Core (Tctl/Tdie)", "Core (Tctl)", "Core (Tdie)", "Core Max", "Core Average", "CPU", "Core"));
        return new Cpu(h.Name, Pick(s, SensorType.Load, "CPU Total"), temp, clocks.Max(), Positive(Pick(s, SensorType.Power, "CPU Package", "Package")), cores);
    }

    static double? Positive(double? v) => v > 0 ? v : null;

    public Gpu? ReadGpu() => _nv != null ? _nv.Read(FromSensors(HardwareType.GpuNvidia)) : FromSensors(HardwareType.GpuNvidia, HardwareType.GpuAmd, HardwareType.GpuIntel);

    Gpu? FromSensors(params HardwareType[] types)
    {
        var gpus = _pc.Hardware.Where(x => types.Contains(x.HardwareType)).ToList();
        // Nur eigener Speicher zählt. Die Grafik im Prozessor leiht sich RAM und sähe sonst oft größer aus als die echte Karte.
        var h = gpus.OrderByDescending(g => Pick(All(g), SensorType.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total") ?? 0).ThenBy(g => g.HardwareType == HardwareType.GpuIntel).FirstOrDefault();
        if (h == null) return null;
        var s = All(h).ToList();
        double? used = Pick(s, SensorType.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used", "D3D Shared Memory Used");
        return new Gpu(h.Name, Pick(s, SensorType.Load, "GPU Core", "D3D 3D"), Temp(Pick(s, SensorType.Temperature, "GPU Core", "GPU")), Temp(Pick(s, SensorType.Temperature, "GPU Hot Spot")),
            Pick(s, SensorType.Clock, "GPU Core"), Positive(Pick(s, SensorType.Power, "GPU Package", "GPU Total", "GPU")), Gb(used), Gb(GpuTotal(s)));
    }

    static double? GpuTotal(List<ISensor> s) => Pick(s, SensorType.SmallData, "GPU Memory Total", "D3D Dedicated Memory Total", "D3D Shared Memory Total");
    static double? Gb(double? mb) => mb is { } v ? Math.Round(v / 1024, 2) : null;

    public Ram? ReadRam()
    {
        var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref m)) return null;
        const double g = 1024d * 1024 * 1024;
        var temps = _pc.Hardware.Where(x => x.HardwareType == HardwareType.Memory).SelectMany(All)
            .Where(x => x.SensorType == SensorType.Temperature && !x.Name.Contains("Limit") && !x.Name.Contains("Resolution")).Select(x => Temp(Num(x.Value))).Where(x => x != null);
        return new Ram(Math.Round((m.ullTotalPhys - m.ullAvailPhys) / g, 1), Math.Round(m.ullTotalPhys / g, 1), temps.Max());
    }

    // Ein Lüfter, der gerade steht, ist trotzdem da. Ohne Umdrehungen seit dem Start bleibt sonst nur der Prozentwert.
    readonly HashSet<string> _spun = [];
    readonly Dictionary<string, (double v, long at, int good, int all)> _fanSeen = [];
    public Fan[] ReadFans()
    {
        var list = new List<Fan>();
        var board = _pc.Hardware.Where(x => x.HardwareType == HardwareType.Motherboard).SelectMany(All).Where(x => x.SensorType == SensorType.Fan && Num(x.Value) != null).ToList();
        foreach (var x in board)
        {
            string k = "b" + x.Index; double v = Num(x.Value)!.Value;
            var seen = _fanSeen.GetValueOrDefault(k); long now = Environment.TickCount64;
            _fanSeen[k] = v > 0 ? (v, now, seen.good + 1, seen.all + 1) : (seen.v, seen.at, seen.good, seen.all + 1);
            if (v > 0) _spun.Add(k);
            // Anschlüsse ohne Lüfter melden immer 0. Bei großen Platinen gibt es davon viele.
            if (board.Count > 3 && !_spun.Contains(k)) continue;
            list.Add(new Fan(k, x.Index == 0 ? T("CPU-Lüfter") : board.Count == 2 ? T("Gehäuselüfter") : T("Lüfter ") + (x.Index + 1),
                // 0 heißt beim Mainboard nur: kein Drehzahlsignal. Der Lüfter kann sich trotzdem drehen. Kurze Aussetzer überbrückt der letzte Wert.
                v > 0 ? Math.Round(v) : seen.good > 0 && now - seen.at < 30_000 ? Math.Round(seen.v) : null, null));
        }
        var gpu = _pc.Hardware.Where(x => x.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd).SelectMany(All).ToList();
        double? rpm = Pick(gpu, SensorType.Fan, "GPU"), pct = _nv?.FanPercent() ?? Pick(gpu, SensorType.Control, "GPU Fan");
        if (rpm > 0) _spun.Add("g");
        if (rpm != null || pct != null) list.Add(new Fan("g", T("Grafikkarten-Lüfter"), _spun.Contains("g") ? Math.Round(rpm ?? 0) : null, pct));
        return list.ToArray();
    }

    public Disk[] ReadDisks()
    {
        const double g = 1024d * 1024 * 1024;
        var list = new List<Disk>();
        foreach (var d in DriveInfo.GetDrives())
            try
            {
                if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                int? nr = DriveNumber(d.Name[0]);
                double? temp = null;
                if (nr != null)
                    temp = _pc.Hardware.Where(x => x.HardwareType == HardwareType.Storage && x.Identifier.ToString().EndsWith("/" + nr))
                        .SelectMany(All).Where(x => x.SensorType == SensorType.Temperature && !x.Name.Contains("Warning") && !x.Name.Contains("Critical")).Select(x => Temp(Num(x.Value))).FirstOrDefault(x => x != null);
                list.Add(new Disk((d.Name[..2] + " " + d.VolumeLabel).Trim(), Math.Round(d.AvailableFreeSpace / g), Math.Round(d.TotalSize / g), temp));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        return list.ToArray();
    }

    public Top[] ReadTop()
    {
        long now = Stopwatch.GetTimestamp();
        double secs = _lastTop == 0 ? 0 : Stopwatch.GetElapsedTime(_lastTop, now).TotalSeconds;
        if (secs is > 0 and < 3) return _top;
        var cur = new Dictionary<int, long>();
        var sums = new Dictionary<string, (double cpu, double mem, int pid)>();
        int tabs = 0; long mine = 0; double load = 0;
        foreach (var p in Tasks.All())
        {
            if (p.Pid is 0 or 4) continue;
            if (Browsers.Contains(p.Name)) tabs++;
            cur[p.Pid] = p.Cpu;
            double cpu = secs > 0 && _lastCpu.TryGetValue(p.Pid, out long old) && p.Cpu > old ? (p.Cpu - old) / 1e7 / secs / Environment.ProcessorCount * 100 : 0;
            // Derselbe Speicherwert wie im Task-Manager
            if (p.Name is "A5Monitor" or "PresentMon" or "adb") { mine += p.Private; load += cpu; }
            var s = sums.GetValueOrDefault(p.Name);
            sums[p.Name] = (s.cpu + cpu, s.mem + p.Memory / 1073741824d, p.Pid);
        }
        BrowserParts = tabs;
        if (secs > 0)
        {
            _own = _own < 0 ? load : _own + (load - _own) * Math.Min(1, secs / 60); Own = new Own(Math.Round(_own, 2), (int)(mine / 1048576));
        }
        _lastCpu = cur; _lastTop = now;
        // Erst nach CPU, bei Gleichstand (fast nichts los) nach Speicher.
        TopMemory = Name(sums.OrderByDescending(x => x.Value.mem));
        return _top = Name(sums.OrderByDescending(x => Math.Round(x.Value.cpu, 1)).ThenByDescending(x => x.Value.mem));
        static Top[] Name(IEnumerable<KeyValuePair<string, (double cpu, double mem, int pid)>> l) =>
            l.Take(7).Select(x => { var i = AppInfo.Get(x.Key, x.Value.pid); return new Top(i.Key, i.Title, Math.Round(x.Value.cpu, 1), Math.Round(x.Value.mem, 1)); }).ToArray();
    }

    public string Report()
    {
        var b = new StringBuilder();
        void Dump(IHardware h, string pad)
        {
            b.AppendLine($"{pad}{h.HardwareType}: {h.Name}  [{h.Identifier}]");
            foreach (var s in h.Sensors.OrderBy(x => x.SensorType)) b.AppendLine($"{pad}   {s.SensorType,-12} {s.Name,-34} {s.Value}");
            foreach (var x in h.SubHardware) Dump(x, pad + "  ");
        }
        foreach (var h in _pc.Hardware) Dump(h, "");
        foreach (var (k, f) in _fanSeen) b.AppendLine($"Lüfter {k}: {f.good} von {f.all} Messungen über 0, zuletzt {f.v:0}");
        return b.ToString();
    }

    static int? DriveNumber(char letter)
    {
        using var f = CreateFile($@"\\.\{letter}:", 0, 3, 0, 3, 0, 0);
        if (f.IsInvalid) return null;
        var o = new int[3];
        return DeviceIoControl(f, 0x2D1080, 0, 0, o, 12, out _, 0) ? o[1] : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
    [DllImport("kernel32", SetLastError = true)] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string n, uint access, uint share, nint sec, uint disp, uint flags, nint tmpl);
    [DllImport("kernel32", SetLastError = true)]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, nint i, int il, [Out] int[] o, int ol, out int ret, nint ov);
}
