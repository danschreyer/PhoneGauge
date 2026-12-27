using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace A5Monitor;

record Line(double t, string s);
/// <summary>state: ok, none (kein Text), instrumental, offline. sync: mit Zeiten.</summary>
record LyricsReply(string title, string artist, string state, bool sync, Line[] lines);

/// <summary>Songtexte von der freien Sammlung lrclib.net. Hingeschickt werden nur Titel, Interpret, Album und Länge.</summary>
sealed class Lyrics(HttpMessageHandler? handler = null)
{
    readonly HttpClient _http = Client(handler);
    readonly Dictionary<string, LyricsReply> _cache = [];

    static HttpClient Client(HttpMessageHandler? h)
    {
        var c = h == null ? new HttpClient() : new HttpClient(h); c.Timeout = TimeSpan.FromSeconds(12); c.BaseAddress = new Uri("https://lrclib.net/");
        c.DefaultRequestHeaders.UserAgent.ParseAdd("PC-Anzeige/2"); return c;
    }

    public async Task<LyricsReply> Get(string title, string artist, string album, double? dur)
    {
        string key = title + "\n" + artist;
        if (_cache.TryGetValue(key, out var hit)) return hit;
        LyricsReply r;
        try { r = await Fetch(title, artist, album, dur); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { Log.Write("Songtext: " + e.Message); return new LyricsReply(title, artist, "offline", false, []); }
        if (_cache.Count > 30) _cache.Clear();
        return _cache[key] = r;
    }

    async Task<LyricsReply> Fetch(string title, string artist, string album, double? dur)
    {
        string q = $"api/get?track_name={Uri.EscapeDataString(title)}&artist_name={Uri.EscapeDataString(artist)}";
        if (album != "") q += "&album_name=" + Uri.EscapeDataString(album);
        if (dur is >= 1 and <= 3600) q += "&duration=" + dur.Value.ToString("0", CultureInfo.InvariantCulture);
        using (var a = await _http.GetAsync(q))
        {
            if (a.IsSuccessStatusCode && Read(title, artist, JsonDocument.Parse(await a.Content.ReadAsStringAsync()).RootElement) is { } r) return r;
            if (!a.IsSuccessStatusCode && a.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.BadRequest)) throw new HttpRequestException("lrclib " + (int)a.StatusCode);
        }
        using var b = await _http.GetAsync($"api/search?track_name={Uri.EscapeDataString(Clean(title))}&artist_name={Uri.EscapeDataString(artist)}");
        b.EnsureSuccessStatusCode();
        LyricsReply? plain = null;
        foreach (var e in JsonDocument.Parse(await b.Content.ReadAsStringAsync()).RootElement.EnumerateArray())
        {
            // Eine andere Aufnahme mit anderer Länge läuft neben der Musik her.
            bool fits = dur == null || e.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number && Math.Abs(d.GetDouble() - dur.Value) < 4;
            if (Read(title, artist, e) is not { } r) continue;
            if (fits && r.sync) return r;
            if (plain == null && r.lines.Length > 0) plain = r with { sync = false };
        }
        return plain ?? new LyricsReply(title, artist, "none", false, []);
    }

    static LyricsReply? Read(string title, string artist, JsonElement e)
    {
        string? S(string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        if (Parse(S("syncedLyrics")) is { Length: > 0 } sync) return new LyricsReply(title, artist, "ok", true, sync);
        if (S("plainLyrics") is { Length: > 0 } p) return new LyricsReply(title, artist, "ok", false, p.Split('\n').Take(200).Select(x => new Line(0, x.Trim())).ToArray());
        return e.TryGetProperty("instrumental", out var i) && i.ValueKind == JsonValueKind.True ? new LyricsReply(title, artist, "instrumental", false, []) : null;
    }

    /// <summary>„Lied - Remastered 2011“ und „Lied (feat. X)“ finden sonst nichts.</summary>
    public static string Clean(string t) => Regex.Replace(Regex.Replace(t, @"\s*[\(\[](feat|ft|with|remaster|live|from|deluxe|bonus)[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase), @"\s+-\s+.*(remaster|version|edit|mix|live|mono|stereo).*$", "", RegexOptions.IgnoreCase).Trim();

    /// <summary>Zeilen der Form [01:23.45]Text, auch mit mehreren Zeiten vor einem Text.</summary>
    public static Line[] Parse(string? lrc)
    {
        var l = new List<Line>();
        foreach (string row in (lrc ?? "").Split('\n'))
        {
            var m = Regex.Matches(row, @"\G\s*\[(\d{1,3}):(\d{1,2}(?:[.:]\d{1,3})?)\]");
            if (m.Count == 0) continue;
            string text = row[(m[^1].Index + m[^1].Length)..].Trim();
            foreach (Match x in m) l.Add(new Line(Math.Round(int.Parse(x.Groups[1].Value) * 60 + double.Parse(x.Groups[2].Value.Replace(':', '.'), CultureInfo.InvariantCulture), 2), text));
        }
        return l.OrderBy(x => x.t).Take(400).ToArray();
    }
}

/// <summary>Hält Spotify an, solange woanders ein Video läuft. Wer zwischendurch selbst auf Start drückt, behält recht.</summary>
sealed class AutoPause
{
    bool _ours, _wasVideo; int _quiet;
    /// <returns>true: weiterspielen, false: anhalten, null: nichts tun.</returns>
    public bool? Tick(bool music, bool video)
    {
        bool? r = null;
        if (video) { _quiet = 0; if (!_wasVideo && music) { _ours = true; r = false; } else if (_ours && music && _wasVideo && _settled) _ours = false; }
        else if (_ours && !music && ++_quiet >= 2) { _ours = false; r = true; }
        else if (_ours && music) _ours = false;
        // Nach dem Anhalten meldet Spotify noch kurz „läuft“.
        _settled = r == null && (_settled || !music); if (r == false) _settled = false;
        _wasVideo = video;
        return r;
    }
    bool _settled;
}
