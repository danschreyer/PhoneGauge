using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace A5Monitor;

/// <summary>Misst, welcher Teil vom Programm wie viel Rechenzeit braucht. Steht in den Messwerten unter „Aufteilung“.</summary>
static class Cost
{
    static readonly ConcurrentDictionary<string, ulong> Parts = new();
    static readonly ConcurrentDictionary<int, (string name, nint handle)> Threads = new();

    public static T Of<T>(string name, Func<T> f)
    {
        QueryThreadCycleTime(GetCurrentThread(), out ulong a);
        try { return f(); }
        finally { if (QueryThreadCycleTime(GetCurrentThread(), out ulong b)) Parts.AddOrUpdate(name, b - a, (_, v) => v + b - a); }
    }

    /// <summary>Zählt den laufenden Faden ab jetzt unter diesem Namen. Mehrfach aufrufen schadet nicht.</summary>
    public static void Thread(string name)
    {
        int id = GetCurrentThreadId();
        if (Threads.TryGetValue(id, out var old) && old.name == name) return;
        // Nur zum Ablesen der Rechenzeit. Der Griff bleibt offen, damit auch ein beendeter Faden mitzählt.
        nint h = OpenThread(0x0800, false, id); if (h == 0) return;
        if (!Threads.TryAdd(id, (name, h))) { if (Threads.TryRemove(id, out var gone)) { Keep(gone); } Threads[id] = (name, h); }
    }
    static void Keep((string name, nint handle) t) { if (QueryThreadCycleTime(t.handle, out ulong c)) Parts.AddOrUpdate("Faden " + t.name, c, (_, v) => v + c); CloseHandle(t.handle); }

    public static string Describe()
    {
        if (!QueryProcessCycleTime(GetCurrentProcess(), out ulong all) || all == 0) return "";
        var sum = Parts.ToDictionary(x => x.Key, x => x.Value);
        foreach (var t in Threads.Values) if (QueryThreadCycleTime(t.handle, out ulong c)) sum["Faden " + t.name] = sum.GetValueOrDefault("Faden " + t.name) + c;
        ulong known = sum.Where(x => x.Key.StartsWith("Faden", StringComparison.Ordinal)).Aggregate(0ul, (a, x) => a + x.Value);
        return "Aufteilung (Anteil am eigenen Verbrauch): " + string.Join(", ", sum.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value * 100d / all:0.0} %")) + $", andere Fäden {(all > known ? (all - known) * 100d / all : 0):0.0} %";
    }

    [DllImport("kernel32")] static extern bool QueryThreadCycleTime(nint thread, out ulong cycles);
    [DllImport("kernel32")] static extern bool QueryProcessCycleTime(nint process, out ulong cycles);
    [DllImport("kernel32")] static extern nint GetCurrentThread();
    [DllImport("kernel32")] static extern nint GetCurrentProcess();
    [DllImport("kernel32")] static extern int GetCurrentThreadId();
    [DllImport("kernel32")] static extern nint OpenThread(uint access, bool inherit, int id);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
}

/// <summary>Alle laufenden Prozesse mit einer einzigen Abfrage. Process.GetProcesses öffnet dafür jeden Prozess einzeln.</summary>
static class Tasks
{
    public record struct Entry(int Pid, string Name, long Cpu, long Memory, long Private);
    static byte[] _buf = new byte[512 * 1024];

    public static List<Entry> All()
    {
        int r;
        while ((r = NtQuerySystemInformation(5, _buf, _buf.Length, out int need)) == unchecked((int)0xC0000004)) _buf = new byte[Math.Max(need, _buf.Length) + 128 * 1024];
        var list = new List<Entry>(300);
        if (r != 0) return list;
        unsafe
        {
            fixed (byte* start = _buf)
                for (byte* p = start; ;)
                {
                    // Aufbau von SYSTEM_PROCESS_INFORMATION unter 64 Bit
                    int len = *(ushort*)(p + 56); char* s = *(char**)(p + 64);
                    string name = s == null ? "" : new string(s, 0, len / 2);
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
                    list.Add(new Entry((int)*(long*)(p + 80), name, *(long*)(p + 40) + *(long*)(p + 48), *(long*)(p + 200), *(long*)(p + 8)));
                    uint next = *(uint*)p; if (next == 0) break; p += next;
                }
        }
        return list;
    }
    [DllImport("ntdll")] static extern int NtQuerySystemInformation(int kind, [Out] byte[] buffer, int size, out int need);
}
