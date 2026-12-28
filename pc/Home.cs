using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace A5Monitor;

/// <summary>v: Helligkeit in Prozent, t: Farbtemperatur in Kelvin, c: Farbe als RRGGBB, plug: Steckdose statt Lampe, gone: nicht erreichbar.</summary>
record Lamp(string k, string n, bool on, int? v, bool dim, int? t, int tmin, int tmax, string? c, bool col, bool plug, bool gone);
/// <summary>set: Adresse und Schlüssel sind da, err: Satz fürs Handy, sonst leer.</summary>
record LampReply(bool set, string err, Lamp[] l);

/// <summary>Lampen über Home Assistant. Adresse und Schlüssel gibt man nur am PC ein, der Schlüssel liegt mit dem Windows-Konto verschlüsselt auf der Platte.</summary>
sealed partial class Home(string file, HttpMessageHandler? handler = null)
{
    sealed class State { public string url { get; set; } = ""; public string token { get; set; } = ""; }
    // Ohne Weiterleitungen: Der Schlüssel soll nirgends anders landen als an der eingegebenen Adresse.
    readonly HttpClient _http = new(handler ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(6) };
    readonly SemaphoreSlim _one = new(1); readonly Dictionary<string, string> _ids = [];
    State? _s;
    // Austauschbar für die Tests, die auch ohne Windows laufen.
    internal static Func<byte[], byte[]> Lock = b => ProtectedData.Protect(b, null, DataProtectionScope.CurrentUser), Unlock = b => ProtectedData.Unprotect(b, null, DataProtectionScope.CurrentUser);

    State Load()
    {
        if (_s != null) return _s;
        try { if (File.Exists(file)) return _s = JsonSerializer.Deserialize<State>(File.ReadAllText(file)) ?? new State(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Lampen: " + e.Message); }
        return _s = new State();
    }
    public string Url => Load().url;
    public bool Ready => Load() is { url: not "", token: not "" };
    string Token() { try { return Encoding.UTF8.GetString(Unlock(Convert.FromBase64String(Load().token))); } catch (Exception e) when (e is CryptographicException or FormatException) { return ""; } }

    /// <returns>Adresse ohne Pfad, oder null, wenn sie keine ist.</returns>
    public static string? Clean(string s)
    {
        s = s.Trim(); if (s == "") return null;
        if (!s.Contains("://")) s = "http://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https") || u.Host == "" || u.UserInfo != "") return null;
        bool port = s[(s.IndexOf("://") + 3)..].Split('/')[0] is var h && h.LastIndexOf(':') > h.LastIndexOf(']');
        // Ohne Angabe läuft Home Assistant zu Hause auf 8123, über https im Netz auf dem normalen Anschluss.
        return u.Scheme + "://" + u.Host + (port ? ":" + u.Port : u.Scheme == "http" ? ":8123" : "");
    }

    /// <summary>Probiert die Angaben und merkt sie sich nur, wenn sie stimmen.</summary>
    /// <returns>null, wenn alles passt, sonst ein Satz zum Anzeigen.</returns>
    public async Task<string?> Connect(string url, string token)
    {
        if (Clean(url) is not { } u) return T("Die Adresse passt so nicht. Sie sieht etwa so aus: http://homeassistant.local:8123");
        token = token.Trim(); if (token == "" && u == Url && Ready) token = Token();
        if (token == "" || token.Any(c => c is < '!' or > '~')) return T("Der Schlüssel fehlt oder enthält Leerzeichen.");
        var (json, err) = await Call(HttpMethod.Get, u, token, "/api/states", null);
        if (json == null) return err;
        try { Parse(json); } catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException) { return T("Unter dieser Adresse antwortet etwas anderes als Home Assistant."); }
        _s = new State { url = u, token = Convert.ToBase64String(Lock(Encoding.UTF8.GetBytes(token))) };
        File.WriteAllText(file, JsonSerializer.Serialize(_s)); Log.Write("Lampen: verbunden");
        return null;
    }
    public void Forget() { _s = new State(); File.Delete(file); lock (_ids) _ids.Clear(); }

    async Task<(string? json, string err)> Call(HttpMethod m, string url, string token, string path, string? body)
    {
        try
        {
            using var r = new HttpRequestMessage(m, url + path); r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null) r.Content = new StringContent(body, Encoding.UTF8, "application/json");
            using var a = await _http.SendAsync(r);
            if (a.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) return (null, T("Home Assistant nimmt den Schlüssel nicht an."));
            if (!a.IsSuccessStatusCode) return (null, T("Home Assistant meldet einen Fehler ({0}).", (int)a.StatusCode));
            return (await a.Content.ReadAsStringAsync(), "");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return (null, T("Home Assistant ist gerade nicht erreichbar.")); }
    }

    static int? Int(JsonElement a, string name) => a.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? (int)Math.Round(v.GetDouble()) : null;

    /// <summary>Sucht aus allen Geräten die Lampen und Steckdosen heraus.</summary>
    public static List<(string id, Lamp lamp)> Parse(string json)
    {
        using var j = JsonDocument.Parse(json); var l = new List<(string, Lamp)>();
        foreach (var e in j.RootElement.EnumerateArray())
        {
            string id = e.GetProperty("entity_id").GetString() ?? ""; bool plug = id.StartsWith("switch.", StringComparison.Ordinal);
            if (!plug && !id.StartsWith("light.", StringComparison.Ordinal)) continue;
            string state = e.GetProperty("state").GetString() ?? ""; var a = e.GetProperty("attributes");
            string[] modes = a.TryGetProperty("supported_color_modes", out var m) && m.ValueKind == JsonValueKind.Array ? m.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : [];
            bool dim = !plug && modes.Any(x => x is not ("onoff" or "unknown" or "")), ct = modes.Contains("color_temp"), col = modes.Any(x => x is "hs" or "xy" or "rgb" or "rgbw" or "rgbww");
            string? rgb = a.TryGetProperty("rgb_color", out var c) && c.ValueKind == JsonValueKind.Array && c.GetArrayLength() == 3 ? string.Concat(c.EnumerateArray().Select(x => Math.Clamp((int)x.GetDouble(), 0, 255).ToString("X2"))) : null;
            string name = a.TryGetProperty("friendly_name", out var f) && f.GetString() is { Length: > 0 } s ? s : id[(id.IndexOf('.') + 1)..];
            l.Add((id, new Lamp(AppInfo.KeyOf(id), name, state == "on", Int(a, "brightness") is { } b ? Math.Max(1, (int)Math.Round(b / 2.55)) : null, dim, ct ? Int(a, "color_temp_kelvin") : null, ct ? Int(a, "min_color_temp_kelvin") ?? 2200 : 0, ct ? Int(a, "max_color_temp_kelvin") ?? 6500 : 0, rgb, col, plug, state is "unavailable" or "unknown")));
        }
        return [.. l.OrderBy(x => x.Item2.plug).ThenBy(x => x.Item2.n, StringComparer.CurrentCultureIgnoreCase).Take(80)];
    }

    public async Task<LampReply> List()
    {
        if (!Ready) return new LampReply(false, "", []);
        var (json, err) = await Call(HttpMethod.Get, Url, Token(), "/api/states", null);
        if (json == null) return new LampReply(true, err, []);
        try { var l = Parse(json); lock (_ids) { _ids.Clear(); foreach (var (id, x) in l) _ids[x.k] = id; } return new LampReply(true, "", l.Select(x => x.lamp).ToArray()); }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException) { Log.Write("Lampen: " + e.Message); return new LampReply(true, T("Die Antwort von Home Assistant ist nicht lesbar."), []); }
    }

    /// <summary>Befehle vom Handy: lamp KEY 0|1|2 (2 schaltet um), lampdim KEY %, lampct KEY Kelvin, lampcol KEY RRGGBB, lampsoff.</summary>
    /// <returns>Satz fürs Handy, wenn es nicht ging.</returns>
    public async Task<string?> Do(string[] c)
    {
        if (!Ready) return T("Die Lampen sind am PC noch nicht eingerichtet.");
        // Der Reihe nach, sonst überholt beim Dimmen ein alter Wert den neuen.
        await _one.WaitAsync();
        try
        {
            if (c[0] == "lampsoff") return await Service("light", "turn_off", new() { ["entity_id"] = "all" });
            string? id; lock (_ids) id = _ids.GetValueOrDefault(c[1]);
            if (id == null) { await List(); lock (_ids) id = _ids.GetValueOrDefault(c[1]); }
            if (id == null) return T("Diese Lampe gibt es in Home Assistant nicht mehr.");
            string domain = id[..id.IndexOf('.')]; var d = new Dictionary<string, object> { ["entity_id"] = id };
            if (c[0] == "lamp") return await Service(domain, c[2] switch { "0" => "turn_off", "1" => "turn_on", _ => "toggle" }, d);
            if (domain != "light") return null;
            if (c[0] == "lampdim") d["brightness_pct"] = Math.Clamp(int.Parse(c[2]), 1, 100);
            else if (c[0] == "lampct") d["color_temp_kelvin"] = Math.Clamp(int.Parse(c[2]), 1000, 12000);
            else d["rgb_color"] = Convert.FromHexString(c[2]).Select(b => (int)b).ToArray();
            return await Service(domain, "turn_on", d);
        }
        finally { _one.Release(); }
    }
    async Task<string?> Service(string domain, string service, Dictionary<string, object> data) => (await Call(HttpMethod.Post, Url, Token(), $"/api/services/{domain}/{service}", JsonSerializer.Serialize(data))) is { json: null } x ? x.err : null;
}
