using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace A5Monitor;

/// <summary>
/// Macht, was ein Klick auf eine Windows-Nachricht macht: Das Programm geht an der passenden Stelle auf.
/// Den Klick selbst kann man in Windows nicht auslösen. Darum bekommt das Programm dieselbe Mitteilung, die es von Windows bekäme.
/// </summary>
static partial class ToastOpen
{
    /// <summary>Auftrag für den kleinen Helfer ohne Administratorrechte. Sonst ginge das Programm mit erhöhten Rechten auf.</summary>
    public sealed record Job(string app, string? args, string? link, string? clsid);

    /// <returns>true, wenn das Programm vorne ist oder gestartet wurde.</returns>
    public static bool Open(uint id, string app, string name, string[] texts)
    {
        var l = ToastDb.Find(id, app, texts); bool sent = false;
        // Ein Programm darf sich nur nach vorne holen, wenn der zuletzt Bedienende es erlaubt. Das ist jetzt die Anzeige.
        Poke(); AllowSetForegroundWindow(-1);
        try
        {
            if (l is { type: "protocol" }) { if (SafeLink(l.launch)) sent = Help(new Job(app, null, l.launch, null)); }
            else if (l != null && Activator(app) is { } c) sent = Help(new Job(app, l.launch, null, c));
            if (!sent && app.Contains('!')) sent = Help(new Job(app, l?.launch, null, null));
        }
        catch (Exception e) { Log.Write("Nachricht öffnen: " + e.GetType().Name + " " + e.HResult.ToString("X8")); }
        if (!sent && InStartMenu(app)) { Process.Start("explorer.exe", "shell:AppsFolder\\" + app)?.Dispose(); sent = true; }
        // Manche Programme bekommen die Mitteilung, bleiben aber hinten oder in der Taskleiste.
        for (int i = 0; i < 6; i++) { Thread.Sleep(300); var w = Windows(app, name); if (w.Contains(GetForegroundWindow())) return true; if (i >= 3 && w.Count > 0) { Front(w[0]); return true; } }
        return sent;
    }

    [GeneratedRegex(@"^[a-z][a-z0-9+.\-]{1,40}:", RegexOptions.IgnoreCase)] private static partial Regex Scheme();
    /// <summary>Links dürfen Programme und Webseiten öffnen, aber keine Dateien ausführen.</summary>
    public static bool SafeLink(string? s) => s is { Length: < 4000 } && Scheme().Match(s) is { Success: true } m && m.Value.ToLowerInvariant() is not ("file:" or "javascript:" or "vbscript:" or "data:" or "shell:" or "search-ms:" or "ms-msdt:");

    /// <summary>Die Stelle im Programm, die auf Nachrichten hört. Sie steht in der Registry, an der Verknüpfung im Startmenü oder im Paket.</summary>
    static string? Activator(string app)
    {
        foreach (var root in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
            using (var k = root.OpenSubKey(@"Software\Classes\AppUserModelId\" + app)) if (Guid.TryParse(k?.GetValue("CustomActivator") as string, out var g)) return g.ToString("B");
        return Deck.Sta(() =>
        {
            dynamic? i = Item(app); if (i == null) return null; object? v = i.ExtendedProperty("{9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3} 26");
            return Guid.TryParse(v?.ToString(), out var g) && g != Guid.Empty ? g.ToString("B") : null;
        });
    }
    static dynamic? Item(string app) { dynamic shell = System.Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", true)!)!; return shell.NameSpace("shell:AppsFolder").ParseName(app); }
    static bool InStartMenu(string app) { try { return Deck.Sta(() => Item(app) != null); } catch (InvalidOperationException) { return false; } }

    /* ---------- Fenster ---------- */
    static List<nint> Windows(string app, string name)
    {
        var l = new List<nint>();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h) || GetWindowTextLength(h) == 0 || GetWindow(h, 4) != 0) return true;
            GetWindowThreadProcessId(h, out int pid); if (pid == Environment.ProcessId) return true;
            if (string.Equals(AppOf(h), app, StringComparison.OrdinalIgnoreCase)) l.Insert(0, h);
            else try { using var p = Process.GetProcessById(pid); if (string.Equals(p.ProcessName, name, StringComparison.OrdinalIgnoreCase) || string.Equals(AppInfo.Get(p.ProcessName, pid).Title, name, StringComparison.OrdinalIgnoreCase)) l.Add(h); }
                catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
            return true;
        }, 0);
        return l;
    }
    static string AppOf(nint h)
    {
        var iid = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreForWindow(h, ref iid, out var s) != 0) return "";
        var key = new PROPERTYKEY { fmt = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 }; var v = new PROPVARIANT();
        try { return s.GetValue(ref key, ref v) == 0 && v.vt == 31 ? Marshal.PtrToStringUni(v.p) ?? "" : ""; } finally { PropVariantClear(ref v); Marshal.ReleaseComObject(s); }
    }
    static void Front(nint h) { if (IsIconic(h)) ShowWindow(h, 9); Poke(); SetForegroundWindow(h); }
    /// <summary>Eine Taste ohne Bedeutung. Danach gilt dieses Programm für Windows als das zuletzt bediente.</summary>
    static void Poke() { keybd_event(0xE8, 0, 0, 0); keybd_event(0xE8, 0, 2, 0); }

    /* ---------- Helfer ohne Administratorrechte ---------- */
    static bool Help(Job j)
    {
        string arg = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(j)); if (arg.Length > 24_000) return false;
        GetWindowThreadProcessId(GetShellWindow(), out int pid); if (pid == 0) return false;
        nint p = OpenProcess(0x1000, false, pid), t = 0, u = 0;
        try
        {
            if (p == 0 || !OpenProcessToken(p, 2, out t) || !DuplicateTokenEx(t, 0x18B, 0, 2, 1, out u)) return false;
            var si = new STARTUPINFO { cb = Marshal.SizeOf<STARTUPINFO>() }; var cmd = new StringBuilder($"\"{Environment.ProcessPath}\" --toast {arg}");
            if (!CreateProcessWithTokenW(u, 0, null, cmd, 0x08000000, 0, null, ref si, out var pi)) { Log.Write("Nachricht öffnen: Helfer " + Marshal.GetLastWin32Error()); return false; }
            AllowSetForegroundWindow(-1);
            try { return WaitForSingleObject(pi.process, 10_000) == 0 && GetExitCodeProcess(pi.process, out int code) && code == 0; } finally { CloseHandle(pi.process); CloseHandle(pi.thread); }
        }
        finally { if (u != 0) CloseHandle(u); if (t != 0) CloseHandle(t); if (p != 0) CloseHandle(p); }
    }

    /// <summary>Läuft im Helfer.</summary>
    public static int Child(string arg)
    {
        try
        {
            var j = JsonSerializer.Deserialize<Job>(Convert.FromBase64String(arg))!; AllowSetForegroundWindow(-1);
            if (j.link != null) { if (!SafeLink(j.link)) return 3; Process.Start(new ProcessStartInfo(j.link) { UseShellExecute = true })?.Dispose(); return 0; }
            if (j.clsid != null)
            {
                var c = Guid.Parse(j.clsid); var iid = typeof(INotificationActivationCallback).GUID;
                Marshal.ThrowExceptionForHR(CoCreateInstance(ref c, 0, 4, ref iid, out var o));
                Marshal.ThrowExceptionForHR(((INotificationActivationCallback)o).Activate(j.app, j.args ?? "", 0, 0)); return 0;
            }
            var m = (IApplicationActivationManager)new ApplicationActivationManager(); return m.ActivateApplication(j.app, j.args, 0, out _) == 0 ? 0 : 4;
        }
        catch (Exception e) { return e.HResult == 0 ? 5 : e.HResult; }
    }

    [ComImport, Guid("53E31837-6600-4A81-9395-75CFFE746F94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface INotificationActivationCallback { [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string args, nint data, uint count); }
    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IApplicationActivationManager { [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string? args, int options, out int pid); }
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class ApplicationActivationManager { }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, ref PROPVARIANT v); }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PROPERTYKEY { public Guid fmt; public uint pid; }
    [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort vt, r1, r2, r3; public nint p, q; }
    [StructLayout(LayoutKind.Sequential)] struct STARTUPINFO { public int cb; public nint r, desktop, title; public int x, y, cx, cy, xc, yc, fill, flags; public short show, r2; public nint r3, i, o, e; }
    [StructLayout(LayoutKind.Sequential)] struct PROCESS_INFORMATION { public nint process, thread; public int pid, tid; }
    delegate bool EnumProc(nint h, nint l);
    [DllImport("ole32")] static extern int CoCreateInstance(ref Guid clsid, nint outer, int ctx, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [DllImport("ole32")] static extern int PropVariantClear(ref PROPVARIANT v);
    [DllImport("shell32")] static extern int SHGetPropertyStoreForWindow(nint h, ref Guid iid, out IPropertyStore s);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc f, nint l);
    [DllImport("user32")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32")] static extern bool IsIconic(nint h);
    [DllImport("user32")] static extern int GetWindowTextLength(nint h);
    [DllImport("user32")] static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern nint GetShellWindow();
    [DllImport("user32")] static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] static extern bool ShowWindow(nint h, int cmd);
    [DllImport("user32")] static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(nint h, out int pid);
    [DllImport("user32")] static extern void keybd_event(byte vk, byte scan, uint flags, nint extra);
    [DllImport("kernel32")] static extern nint OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(nint h, uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(nint h, out int code);
    [DllImport("advapi32")] static extern bool OpenProcessToken(nint p, uint access, out nint t);
    [DllImport("advapi32")] static extern bool DuplicateTokenEx(nint t, uint access, nint attr, int level, int type, out nint u);
    [DllImport("advapi32", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CreateProcessWithTokenW(nint t, int logon, string? app, StringBuilder cmd, int flags, nint env, string? dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
}
