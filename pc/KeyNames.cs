namespace A5Monitor;

/// <summary>Tastenkürzel wie „ctrl+shift+s“ in Tastencodes von Windows umwandeln.</summary>
static class KeyNames
{
    static readonly Dictionary<string, ushort> Map = Build();
    static Dictionary<string, ushort> Build()
    {
        var m = new Dictionary<string, ushort> { ["ctrl"] = 0xA2, ["shift"] = 0xA0, ["alt"] = 0xA4, ["win"] = 0x5B, ["enter"] = 0x0D, ["esc"] = 0x1B, ["tab"] = 0x09, ["space"] = 0x20, ["back"] = 0x08, ["del"] = 0x2E, ["ins"] = 0x2D,
            ["home"] = 0x24, ["end"] = 0x23, ["pgup"] = 0x21, ["pgdn"] = 0x22, ["left"] = 0x25, ["up"] = 0x26, ["right"] = 0x27, ["down"] = 0x28, ["print"] = 0x2C, ["pause"] = 0x13, ["plus"] = 0xBB, ["minus"] = 0xBD, ["comma"] = 0xBC, ["dot"] = 0xBE };
        for (char c = 'a'; c <= 'z'; c++) m[c.ToString()] = (ushort)char.ToUpperInvariant(c);
        for (char c = '0'; c <= '9'; c++) m[c.ToString()] = c;
        for (int i = 1; i <= 24; i++) m["f" + i] = (ushort)(0x6F + i);
        return m;
    }
    static readonly HashSet<ushort> Ext = [0x5B, 0x2E, 0x2D, 0x24, 0x23, 0x21, 0x22, 0x25, 0x26, 0x27, 0x28, 0x2C];
    public static bool Extended(ushort vk) => Ext.Contains(vk);
    /// <returns>null, wenn ein Name unbekannt ist.</returns>
    public static ushort[]? Parse(string s)
    {
        var p = s.Split('+'); if (p.Length > 5) return null;
        var r = new ushort[p.Length];
        for (int i = 0; i < p.Length; i++) if (!Map.TryGetValue(p[i], out r[i])) return null;
        return r;
    }
}
