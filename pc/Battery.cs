using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace A5Monitor;

/// <summary>Akkustand eines kabellosen Geräts in Prozent.</summary>
record Accu(string k, string n, int v);

/// <summary>Liest den Akkustand von Bluetooth-Geräten so, wie ihn Windows selbst in den Einstellungen zeigt.</summary>
static class Battery
{
    public static Accu[] Read()
    {
        var l = new Dictionary<string, Accu>();
        foreach (string bus in new[] { "BTHENUM", "BTHLE", "BTHLEDEVICE", "BTHHFENUM" })
            foreach (string id in Ids(bus))
            {
                if (CM_Locate_DevNodeW(out uint node, id, 0) != 0 || Get(node, Level) is not { Length: >= 1 } b || b[0] > 100) continue;
                // Windows merkt sich den letzten Stand auch von Geräten, die gerade aus sind.
                if (Get(node, Connected) is { Length: >= 1 } c && c[0] == 0) continue;
                string name = Clean(Text(Get(node, Friendly)) ?? Text(Get(node, Name)) ?? T("Bluetooth-Gerät")); l[name] = new Accu(AppInfo.KeyOf(name), name, b[0]);
            }
        return [.. l.Values.OrderBy(x => x.n)];
    }

    /// <summary>Kopfhörer tauchen als „Name Hands-Free AG“ auf.</summary>
    public static string Clean(string s) { s = Regex.Replace(s, @"\s*(\(?Hands[- ]?Free.*|Avrcp.*|Freisprech.*|Stereo)$", "", RegexOptions.IgnoreCase).Trim(); return s == "" ? T("Bluetooth-Gerät") : s.Length > 40 ? s[..40] : s; }

    static string[] Ids(string bus)
    {
        if (CM_Get_Device_ID_List_SizeW(out uint n, bus, 0x101) != 0 || n < 2) return [];
        var c = new char[n]; return CM_Get_Device_ID_ListW(bus, c, n, 0x101) == 0 ? new string(c).Split('\0', StringSplitOptions.RemoveEmptyEntries) : [];
    }
    static string? Text(byte[]? b) => b == null ? null : Encoding.Unicode.GetString(b).TrimEnd('\0') is { Length: > 0 } s ? s : null;
    static byte[]? Get(uint node, KEY key)
    {
        uint size = 0; CM_Get_DevNode_PropertyW(node, ref key, out _, null, ref size, 0); if (size is 0 or > 4096) return null;
        var b = new byte[size]; return CM_Get_DevNode_PropertyW(node, ref key, out _, b, ref size, 0) == 0 ? b : null;
    }

    static readonly KEY Level = new() { id = new("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 }, Connected = new() { id = new("83DA6326-97A6-4088-9453-A1923F573B29"), pid = 15 },
        Friendly = new() { id = new("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 }, Name = new() { id = new("B725F130-47EF-101A-A5F1-02608C9EEBAC"), pid = 10 };
    [StructLayout(LayoutKind.Sequential)] struct KEY { public Guid id; public uint pid; }
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out uint len, string filter, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint len, uint flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [DllImport("cfgmgr32")] static extern int CM_Get_DevNode_PropertyW(uint node, ref KEY key, out uint type, byte[]? buffer, ref uint size, uint flags);
}
