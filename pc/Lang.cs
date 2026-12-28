using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Sprache der Texte am PC. Der deutsche Text ist zugleich der Schlüssel, die anderen Sprachen stehen in texte/xx.json. Ob dort etwas fehlt, prüft test/unit.</summary>
static class Lang
{
    public static readonly (string code, string name)[] All = [("de", "Deutsch"), ("en", "English")];
    static Dictionary<string, string> _t = [];
    public static string Code { get; private set; } = "de";
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("de-DE");
    /// <summary>Datum für die obere Leiste, so geschrieben wie in der Sprache üblich.</summary>
    public static string Date(DateTime t) => t.ToString(Code == "de" ? "ddd, d. MMM" : "ddd, MMM d", Culture);

    public static void Use(string code)
    {
        if (!All.Any(l => l.code == code)) code = "en";
        var own = CultureInfo.InstalledUICulture;
        Culture = own.TwoLetterISOLanguageName == code ? own : CultureInfo.GetCultureInfo(code == "de" ? "de-DE" : "en-US");
        if (code == "de") _t = [];
        else { using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(code + ".json")!; _t = JsonSerializer.Deserialize<Dictionary<string, string>>(s)!; }
        Code = code;
    }

    public static string T(string german) => _t.GetValueOrDefault(german, german);
    public static string T(string german, params object?[] a) => string.Format(Culture, T(german), a);
}

/// <summary>Was in der Einrichtung gewählt wurde. Liegt in einstellungen.json neben dem Protokoll.</summary>
sealed class Config
{
    public string lang { get; set; } = "";
    public string name { get; set; } = "";
    /// <summary>Nur dieses Handy wird angesprochen. Leer: noch nicht gewählt.</summary>
    public string serial { get; set; } = "";
    public string model { get; set; } = "";
    /// <summary>Das Handy ist nur für die Anzeige da. Sonst ist es ein normales Handy, dem sich die Anzeige nicht aufdrängen darf.</summary>
    public bool only { get; set; } = true;
    /// <summary>1: Handy schonen, 0: volle Anzeige. Der Zeitpunkt der Wahl sagt dem Handy, ob sie neu ist, denn dort lässt sie sich auch ändern.</summary>
    public int eco { get; set; }
    public long ecot { get; set; }
    /// <summary>Diese Version der App ist am Handy.</summary>
    public string app { get; set; } = "";
    /// <summary>1: von selbst nach neuen Versionen schauen.</summary>
    public int upd { get; set; } = 1;
    /// <summary>So war das Handy vorher eingestellt, für das Entfernen.</summary>
    public Dictionary<string, string> before { get; set; } = [];

    static string File => Path.Combine(Program.DataDir, "einstellungen.json");
    static Config? _now;
    public static Config Now => _now ??= Load();

    static Config Load()
    {
        Config? c = null;
        try { if (System.IO.File.Exists(File)) c = JsonSerializer.Deserialize<Config>(System.IO.File.ReadAllText(File)); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Einstellungen: " + e.Message); }
        c ??= new Config(); c.before ??= [];
        if (c.lang == "") c.lang = CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en";
        return c;
    }

    public void Save()
    {
        try { System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("Einstellungen: " + e.Message); }
    }

    /// <summary>Kommt beim Verbinden ans Handy.</summary>
    public string Hello() => JsonSerializer.Serialize(new { lang, name, eco, ecot, daily = !only });
}
