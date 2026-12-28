using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace A5Monitor;

/// <summary>Die Tastenseite: Programme aus dem Startmenü und Tastenkürzel.</summary>
static class Deck
{
    static Dictionary<string, (string id, string name)>? _apps; static readonly object Gate = new();
    static readonly string[] Junk = ["uninstall", "deinstall", "readme", "release notes", "hilfe", "help", "website", "documentation", "dokumentation"];

    internal static T Sta<T>(Func<T> f)
    {
        T r = default!; Exception? x = null; var t = new Thread(() => { try { r = f(); } catch (Exception e) { x = e; } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
        return x == null ? r : throw new InvalidOperationException(x.Message, x);
    }

    static Dictionary<string, (string id, string name)> Load() => Sta(() =>
    {
        var d = new Dictionary<string, (string, string)>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!;
        // „AppsFolder“ ist genau die Liste, die auch das Startmenü zeigt, samt Apps aus dem Store.
        foreach (dynamic i in shell.NameSpace("shell:AppsFolder").Items())
        {
            string name = i.Name, id = i.Path;
            if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase) || Junk.Any(j => name.Contains(j, StringComparison.OrdinalIgnoreCase))) continue;
            d[AppInfo.KeyOf(id)] = (id, name.Length > 40 ? name[..40] : name);
        }
        return d;
    });

    public static App[] Apps() { lock (Gate) { _apps = Load(); return _apps.Select(x => new App(x.Key, x.Value.name)).OrderBy(x => x.n, StringComparer.CurrentCultureIgnoreCase).ToArray(); } }
    static (string id, string name)? Find(string key) { lock (Gate) { if (_apps == null || !_apps.ContainsKey(key)) _apps = Load(); return _apps.TryGetValue(key, out var a) ? a : null; } }

    // Über den Explorer gestartet läuft das Programm ohne Administratorrechte.
    public static string? Run(string key) { if (Find(key) is not { } a) return T("Das Programm ist nicht mehr installiert."); Process.Start("explorer.exe", "shell:AppsFolder\\" + a.id)?.Dispose(); return null; }

    public static string Icon(string key)
    {
        if (Find(key) is not { } a) return "";
        try { return Sta(() => Draw("shell:AppsFolder\\" + a.id)); }
        catch (InvalidOperationException e) { Log.Write($"Symbol {a.name}: {e.Message}"); return ""; }
    }

    static string Draw(string item)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(item, 0, ref iid, out var f));
        Marshal.ThrowExceptionForHR(f.GetImage(new SIZE { cx = 96, cy = 96 }, 4, out nint h));
        try
        {
            var s = new DIBSECTION();
            if (GetObject(h, Marshal.SizeOf<DIBSECTION>(), ref s) == 0 || s.bits == 0 || s.bpp != 32) return "";
            using var b = new Bitmap(s.w, s.h, PixelFormat.Format32bppPArgb);
            var l = b.LockBits(new Rectangle(0, 0, s.w, s.h), ImageLockMode.WriteOnly, b.PixelFormat); var row = new byte[s.w * 4];
            // Positive Höhe heißt: Die unterste Zeile steht zuerst im Speicher.
            for (int y = 0; y < s.h; y++) { Marshal.Copy(s.bits + (s.biHeight > 0 ? s.h - 1 - y : y) * s.stride, row, 0, row.Length); Marshal.Copy(row, 0, l.Scan0 + y * l.Stride, row.Length); }
            b.UnlockBits(l);
            using var ms = new MemoryStream(); b.Save(ms, ImageFormat.Png); return ms.Length < 60_000 ? Convert.ToBase64String(ms.ToArray()) : "";
        }
        finally { DeleteObject(h); }
    }

    public static bool Press(string combo)
    {
        if (KeyNames.Parse(combo) is not { } k) return false;
        var l = new List<INPUT>();
        void Add(ushort vk, bool up) => l.Add(new INPUT { type = 1, vk = vk, scan = (ushort)MapVirtualKey(vk, 0), flags = (KeyNames.Extended(vk) ? 1u : 0) | (up ? 2u : 0) });
        foreach (var v in k) Add(v, false);
        SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf<INPUT>()); l.Clear();
        // Spiele und die NVIDIA-Aufnahme fragen nur alle paar Millisekunden nach, ob eine Taste unten ist.
        Thread.Sleep(45);
        foreach (var v in k.Reverse()) Add(v, true);
        SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf<INPUT>());
        return true;
    }

    /// <summary>Das Programm, das gerade vorne ist. Der Desktop zählt nicht.</summary>
    static int _frontPid; static App? _front;
    public static App? Front()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        if (pid == 0) return null;
        if (pid == _frontPid) return _front;
        try { using var p = Process.GetProcessById(pid); if (p.ProcessName is "explorer" or "Idle" or "LockApp" or "SearchHost" or "StartMenuExperienceHost") _front = null; else { var a = AppInfo.Get(p.ProcessName, pid); _front = new App(a.Key, a.Title); } _frontPid = pid; return _front; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return null; }
    }

    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out nint bitmap); }
    [StructLayout(LayoutKind.Sequential)] struct DIBSECTION { public int type, w, h, stride; public ushort planes, bpp; public nint bits; public int biSize, biWidth, biHeight; public ushort biPlanes, biBitCount; public int comp, image, xp, yp, used, important; public uint m0, m1, m2; public nint section; public uint offset; }
    // Unter 64 Bit ist INPUT 40 Byte groß, die Tastatur belegt davon nur den Anfang.
    [StructLayout(LayoutKind.Explicit, Size = 40)] struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public ushort vk; [FieldOffset(10)] public ushort scan; [FieldOffset(12)] public uint flags; [FieldOffset(16)] public uint time; [FieldOffset(24)] public nint extra; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path, nint bc, ref Guid iid, out IShellItemImageFactory item);
    [DllImport("gdi32", EntryPoint = "GetObjectW")] static extern int GetObject(nint h, int size, ref DIBSECTION s);
    [DllImport("gdi32")] static extern bool DeleteObject(nint h);
    [DllImport("user32", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] i, int size);
    [DllImport("user32")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern int GetWindowThreadProcessId(nint h, out int pid);
}
