using System.Runtime.InteropServices;
using System.Text;

namespace A5Monitor;

/// <summary>Werte einer NVIDIA-Karte über NVML, die offizielle Schnittstelle, die jeder NVIDIA-Treiber mitbringt.</summary>
sealed class Nvml : IDisposable
{
    readonly nint _dev;
    readonly string _name;

    Nvml(nint dev, string name) { _dev = dev; _name = name; }

    public static Nvml? Open()
    {
        try
        {
            int r = nvmlInit_v2();
            if (r != 0) { Log.Write("NVIDIA: Start " + r); return null; }
            // Bei mehreren Karten die mit dem meisten Speicher.
            Nvml? best = null; ulong most = 0;
            if (nvmlDeviceGetCount_v2(out uint n) != 0) n = 0;
            for (uint i = 0; i < n; i++)
            {
                if (nvmlDeviceGetHandleByIndex_v2(i, out nint d) != 0) continue;
                ulong total = nvmlDeviceGetMemoryInfo(d, out var m) == 0 ? m.total : 0;
                if (best != null && total <= most) continue;
                var b = new byte[96];
                string name = nvmlDeviceGetName(d, b, (uint)b.Length) == 0 ? Encoding.UTF8.GetString(b).TrimEnd('\0') : "NVIDIA";
                best = new Nvml(d, name); most = total;
            }
            if (best == null) nvmlShutdown();
            Log.Write("NVIDIA: " + (best?._name ?? "keine Karte gefunden"));
            return best;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return null; } // Keine NVIDIA-Karte im PC
    }

    /// <summary>Nimmt jeden Wert vom Treiber, den es gibt, und füllt Lücken aus <paramref name="other"/>.</summary>
    public Gpu Read(Gpu? other)
    {
        const double g = 1024d * 1024 * 1024;
        bool util = nvmlDeviceGetUtilizationRates(_dev, out var u) == 0, mem = nvmlDeviceGetMemoryInfo(_dev, out var m) == 0;
        return new Gpu(_name,
            util ? u.gpu : other?.load,
            nvmlDeviceGetTemperature(_dev, 0, out uint t) == 0 && t > 0 ? t : other?.temp,
            other?.hot,
            nvmlDeviceGetClockInfo(_dev, 0, out uint c) == 0 && c > 0 ? c : other?.clock,
            nvmlDeviceGetPowerUsage(_dev, out uint mw) == 0 && mw > 0 ? Math.Round(mw / 1000d, 1) : other?.power,
            mem ? Math.Round(m.used / g, 2) : other?.vu,
            mem ? Math.Round(m.total / g, 2) : other?.vt);
    }

    /// <summary>Lüfter der Karte in Prozent, null ohne eigenen Lüfter.</summary>
    public double? FanPercent() => nvmlDeviceGetFanSpeed(_dev, out uint p) == 0 ? p : null;

    public void Dispose() => nvmlShutdown();

    [StructLayout(LayoutKind.Sequential)] struct Util { public uint gpu, memory; }
    [StructLayout(LayoutKind.Sequential)] struct Mem { public ulong total, free, used; }
    const string Dll = "nvml.dll";
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlInit_v2();
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlShutdown();
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetCount_v2(out uint n);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out nint dev);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetName(nint dev, byte[] name, uint len);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetUtilizationRates(nint dev, out Util u);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetTemperature(nint dev, int sensor, out uint t);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetClockInfo(nint dev, int type, out uint mhz);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetFanSpeed(nint dev, out uint percent);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetPowerUsage(nint dev, out uint mw);
    [DllImport(Dll), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetMemoryInfo(nint dev, out Mem m);
}
