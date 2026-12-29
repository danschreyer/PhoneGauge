using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Ein Gerät, auf dem Spotify spielen kann. here: dieser PC, on: spielt dort gerade, off: lässt sich nur von Spotify selbst steuern, v: Lautstärke.</summary>
record SpotDevice(string k, string n, string t, bool here, bool on, bool off, int? v);
/// <summary>set: angemeldet, err: Satz fürs Handy, sonst leer.</summary>
record SpotReply(bool set, string err, SpotDevice[] l);

/// <summary>Wo Spotify spielt. Die Anmeldung läuft über den Browser am PC, dafür legt man bei Spotify einmal eine eigene App an. Gespeichert wird nur der Schlüssel, mit dem Windows-Konto verschlüsselt.</summary>
sealed class Spotify(string file, HttpMessageHandler? handler = null)
{
    sealed class State { public string id { get; set; } = ""; public string token { get; set; } = ""; }
    public const int Port = 47811; public static readonly string Back = $"http://127.0.0.1:{Port}/callback";
    const string Scope = "user-read-playback-state user-modify-playback-state", Api = "https://api.spotify.com/v1/me/player", Accounts = "https://accounts.spotify.com";
    readonly HttpClient _http = new(handler ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(8) };
    readonly SemaphoreSlim _one = new(1), _wake = new(0); readonly Dictionary<string, string> _ids = [];
    State? _s; string _access = ""; long _until, _quiet; string _last = "", _artUrl = ""; volatile Media? _away; long _seen;
    internal string[] Pc = [Environment.MachineName, Dns.GetHostName()];

    /// <summary>Neue Liste fürs Handy.</summary>
    public Action<string> OnList = _ => { };
    /// <summary>Albumbild vom Lied, das woanders läuft. Leer, wenn es keins gibt.</summary>
    public Action<string, string> OnArt = (_, _) => { };
    public Func<bool> Listening = () => true;
    /// <summary>Was auf einem anderen Gerät läuft, sonst null.</summary>
    public Media? Away => _away is { } m ? m with { pos = m.pos is { } p ? Math.Round(Math.Min(m.dur ?? p, p + (m.playing ? (Environment.TickCount64 - _seen) / 1000d : 0)), 1) : null } : null;

    State Load()
    {
        if (_s != null) return _s;
        try { if (File.Exists(file)) return _s = JsonSerializer.Deserialize<State>(File.ReadAllText(file)) ?? new State(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Spotify: " + e.Message); }
        return _s = new State();
    }
    public string Id => Load().id;
    public bool Ready => Load() is { id: not "", token: not "" };
    void Keep(string id, string refresh) { _s = new State { id = id, token = refresh == "" ? "" : Convert.ToBase64String(Home.Lock(Encoding.UTF8.GetBytes(refresh))) }; File.WriteAllText(file, JsonSerializer.Serialize(_s)); }
    public void Forget() { _s = new State(); _access = ""; _away = null; File.Delete(file); Tell(new SpotReply(false, "", [])); }
    void Tell(SpotReply r) { string j = JsonSerializer.Serialize(r); _last = j; OnList(j); }
    /// <summary>Was das Handy zuletzt bekommen hat, für ein frisch verbundenes.</summary>
    public string Last => _last != "" ? _last : JsonSerializer.Serialize(new SpotReply(Ready, "", []));

    /* ---------- Anmelden ---------- */
    static string Url64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static bool GoodId(string id) => id.Length == 32 && id.All(char.IsAsciiHexDigit);

    /// <summary>Der Browser öffnet nur diese kurze Adresse und wird von hier zu Spotify geschickt. So kann unterwegs nichts an der langen Adresse kaputtgehen.</summary>
    public static readonly string Begin = $"http://127.0.0.1:{Port}/anmelden";
    /// <summary>Angefangene Anmeldungen. Wer noch einen alten Tab offen hat und dort zustimmt, kommt damit auch hinein.</summary>
    readonly Dictionary<string, (string id, string proof)> _tries = [];

    /// <summary>Öffnet die Anmeldung im Browser und wartet, bis sie zurückkommt.</summary>
    /// <returns>null, wenn alles passt, sonst ein Satz zum Anzeigen.</returns>
    public async Task<string?> Login(string id, Action<string> open, CancellationToken stop)
    {
        id = id.Trim(); if (!GoodId(id)) return T("Die Client ID hat 32 Zeichen, nur Ziffern und a bis f.");
        string proof = Url64(RandomNumberGenerator.GetBytes(48)), state = Url64(RandomNumberGenerator.GetBytes(16));
        string start = $"{Accounts}/authorize?client_id={id}&response_type=code&redirect_uri={Uri.EscapeDataString(Back)}&code_challenge_method=S256&code_challenge={Url64(SHA256.HashData(Encoding.ASCII.GetBytes(proof)))}&state={state}&scope={Uri.EscapeDataString(Scope)}";
        var l = new TcpListener(IPAddress.Loopback, Port); bool again = false;
        try { l.Start(); } catch (SocketException) { return T("Der Anschluss {0} am PC ist gerade belegt. Versuch es gleich noch einmal.", Port); }
        try
        {
            if (_tries.Count > 20) _tries.Clear(); _tries[state] = (id, proof);
            Log.Write("Spotify: Anmeldung geöffnet"); open(Begin);
            using var t = CancellationTokenSource.CreateLinkedTokenSource(stop); t.CancelAfter(TimeSpan.FromMinutes(15));
            while (true)
            {
                using var c = await l.AcceptTcpClientAsync(t.Token); string? bad = null; bool done = false;
                try
                {
                    var s = c.GetStream(); using var r = new StreamReader(s, Encoding.ASCII, false, 1024, true); using var quick = CancellationTokenSource.CreateLinkedTokenSource(t.Token); quick.CancelAfter(3000);
                    string[] first = (await r.ReadLineAsync(quick.Token) ?? "").Split(' ');
                    // Alles auslesen, sonst bricht Windows die Verbindung ab, bevor der Browser die Antwort hat.
                    for (int i = 0; i < 100 && await r.ReadLineAsync(quick.Token) is { Length: > 0 }; i++) { }
                    string text = T("Hier gibt es nichts zu sehen."), go = "";
                    // Manche Schutzprogramme schreiben die ganze Adresse in die Anfrage, darum über Uri.
                    if (first is ["GET", var path, ..] && Uri.TryCreate(new Uri(Back), path, out var u))
                    {
                        var q = u.Query.TrimStart('?').Split('&').Select(x => x.Split('=', 2)).Where(x => x.Length == 2).GroupBy(x => x[0]).ToDictionary(x => x.Key, x => Uri.UnescapeDataString(x.First()[1]));
                        string code = q.GetValueOrDefault("code") ?? "", error = q.GetValueOrDefault("error") ?? "", from = q.GetValueOrDefault("state") ?? ""; bool known = _tries.TryGetValue(from, out var mine);
                        bool back = u.AbsolutePath.TrimEnd('/') == "/callback";
                        if (u.AbsolutePath == "/anmelden") { go = start; text = T("Einen Moment, es geht weiter zu Spotify …"); }
                        // Zählt auch, wenn der Weg anders aussieht als erwartet. Hauptsache, die Antwort ist da.
                        else if (back || code != "" || error != "")
                        {
                        Log.Write($"Spotify: Antwort vom Browser{(back ? "" : ", anderer Weg /" + Word(u.AbsolutePath))}, Code {(code != "" ? "da" : "fehlt")}, Kennung {(from == state ? "passt" : known ? "von einem früheren Versuch" : from == "" ? "fehlt" : "unbekannt")}{(error != "" ? ", Fehler " + Word(error) : "")}");
                        if (error != "") bad = error == "access_denied" ? T("Du hast bei Spotify nicht zugestimmt.") : T("Spotify meldet einen Fehler ({0}).", Word(error));
                        // Fremde Antwort: einmal frisch zu Spotify schicken. Wer schon zugestimmt hat, kommt von dort gleich mit der richtigen Kennung zurück.
                        else if (code != "" && !known && !again) { again = true; go = start; text = T("Einen Moment, die Anmeldung läuft noch einmal …"); }
                        else if (code != "")
                        {
                            // Auch ohne passende Kennung ist das sicher: Spotify nimmt den Code nur mit dem Beweis an, den nur dieses Programm hat.
                            if (!known) mine = (id, proof);
                            var (ok, err) = await Token(mine.id, new() { ["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = Back, ["client_id"] = mine.id, ["code_verifier"] = mine.proof });
                            if (ok) done = true; else bad = err != "" ? err : T("Spotify hat die Anmeldung nicht angenommen. Drück noch einmal auf „Anmelden“.");
                        }
                        else text = T("Diese Seite gehört zu einem früheren Versuch. Schließ sie und drück am PC noch einmal auf „Anmelden“.");
                        }
                        if (done) text = T("Fertig. Du kannst dieses Fenster schließen."); else if (bad != null) text = bad;
                    }
                    string body = $"<!DOCTYPE html><meta charset=utf-8><body style=\"font:22px sans-serif;background:#111;color:#eee;text-align:center;padding-top:20vh\">{WebUtility.HtmlEncode(text)}";
                    using var send = new CancellationTokenSource(3000);
                    await s.WriteAsync(Encoding.UTF8.GetBytes($"HTTP/1.1 {(go != "" ? "302 Found\r\nLocation: " + go : done || bad != null ? "200 OK" : "404 Not Found")}\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}"), send.Token);
                }
                catch (Exception e) when (e is IOException or UriFormatException || e is OperationCanceledException && !t.IsCancellationRequested) { }
                if (done) { _tries.Clear(); Log.Write("Spotify: angemeldet"); _wake.Release(); return null; }
                if (bad != null) return bad;
            }
        }
        catch (OperationCanceledException) { return T("Die Anmeldung hat zu lange gedauert. Versuch es noch einmal."); }
        finally { l.Stop(); }
    }
    /// <summary>Kurzer Fehlername von Spotify, ohne alles, was dort nicht hingehört.</summary>
    static string Word(string s) => new([.. s.Where(x => char.IsAsciiLetter(x) || x == '_').Take(40)]);

    async Task<(bool ok, string err)> Token(string id, Dictionary<string, string> form)
    {
        try
        {
            using var a = await _http.PostAsync(Accounts + "/api/token", new FormUrlEncodedContent(form)); string text = await a.Content.ReadAsStringAsync();
            if (!a.IsSuccessStatusCode)
            {
                string why = ""; try { using var d = JsonDocument.Parse(text); why = Word(Str(d.RootElement, "error") ?? ""); } catch (JsonException) { }
                Log.Write($"Spotify: Schlüssel nicht bekommen, {(int)a.StatusCode} {why}");
                // Nur wenn Spotify den Schlüssel wirklich ablehnt, muss man sich neu anmelden.
                if ((int)a.StatusCode is 400 or 401 && form["grant_type"] == "refresh_token") { Keep(id, ""); _access = ""; _away = null; }
                return (false, (int)a.StatusCode is 400 or 401 ? "" : T("Spotify ist gerade nicht erreichbar."));
            }
            using var j = JsonDocument.Parse(text); var e = j.RootElement; _access = e.GetProperty("access_token").GetString()!; _until = Environment.TickCount64 + (e.GetProperty("expires_in").GetInt32() - 60) * 1000L;
            if (e.TryGetProperty("refresh_token", out var r) && r.GetString() is { Length: > 0 } fresh) Keep(id, fresh);
            return (Ready, "");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException) { return (false, T("Spotify ist gerade nicht erreichbar.")); }
    }

    async Task<(int code, JsonElement? json, string err)> Call(HttpMethod m, string url, object? body = null)
    {
        await _one.WaitAsync();
        try
        {
            if (Environment.TickCount64 < _quiet) return (429, null, T("Spotify braucht eine kurze Pause. Versuch es gleich noch einmal."));
            for (int i = 0; ; i++)
            {
                if (_access == "" || Environment.TickCount64 > _until)
                {
                    string old; try { old = Encoding.UTF8.GetString(Home.Unlock(Convert.FromBase64String(Load().token))); } catch (Exception e) when (e is CryptographicException or FormatException) { old = ""; }
                    if (old == "") { Keep(Id, ""); return (401, null, ""); }
                    var (ok, bad) = await Token(Id, new() { ["grant_type"] = "refresh_token", ["refresh_token"] = old, ["client_id"] = Id }); if (!ok) return (401, null, bad);
                }
                using var q = new HttpRequestMessage(m, Api + url); q.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _access);
                if (m != HttpMethod.Get) q.Content = new StringContent(body == null ? "" : JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                using var a = await _http.SendAsync(q); int code = (int)a.StatusCode;
                if (code == 401 && i == 0) { _access = ""; continue; }
                if (code == 429) { _quiet = Environment.TickCount64 + (long)(a.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5)).TotalMilliseconds; return (code, null, T("Spotify braucht eine kurze Pause. Versuch es gleich noch einmal.")); }
                if (code == 403) return (code, null, T("Das lässt Spotify auf diesem Gerät nicht zu."));
                if (code == 404) return (code, null, T("Dieses Gerät ist gerade nicht bei Spotify angemeldet."));
                if (!a.IsSuccessStatusCode) return (code, null, T("Spotify meldet einen Fehler ({0}).", code));
                string text = code == 204 || m != HttpMethod.Get ? "" : await a.Content.ReadAsStringAsync();
                if (text == "") return (code, null, ""); using var j = JsonDocument.Parse(text); return (code, j.RootElement.Clone(), "");
            }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return (0, null, T("Spotify ist gerade nicht erreichbar.")); }
        finally { _one.Release(); }
    }

    /* ---------- Geräte ---------- */
    static string? Str(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Yes(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
    static double? Dbl(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
    bool Here(JsonElement d) => string.Equals(Str(d, "type"), "computer", StringComparison.OrdinalIgnoreCase) && Pc.Contains(Str(d, "name"), StringComparer.OrdinalIgnoreCase);

    /// <summary>Alle Geräte, die Spotify gerade kennt. Der Schlüssel fürs Handy entsteht aus Name und Art, denn die Kennung von Spotify kann sich ändern.</summary>
    public async Task<SpotReply> List()
    {
        if (!Ready) { var none = new SpotReply(false, "", []); Tell(none); return none; }
        var (_, j, err) = await Call(HttpMethod.Get, "/devices"); var l = new List<SpotDevice>();
        if (err == "" && j is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty("devices", out var a) && a.ValueKind == JsonValueKind.Array)
            lock (_ids)
            {
                _ids.Clear();
                foreach (var d in a.EnumerateArray().Take(40))
                {
                    string name = Str(d, "name") ?? "", type = (Str(d, "type") ?? "").ToLowerInvariant(), id = Str(d, "id") ?? ""; string k = AppInfo.KeyOf("spotify " + type + " " + name); for (int i = 2; _ids.ContainsKey(k); i++) k = AppInfo.KeyOf("spotify " + type + " " + name + " " + i);
                    _ids[k] = id; l.Add(new(k, name == "" ? T("Ohne Namen") : name, type, Here(d), Yes(d, "is_active"), id == "" || Yes(d, "is_restricted"), Yes(d, "supports_volume") && Dbl(d, "volume_percent") is { } v ? (int)v : null));
                }
            }
        var r = new SpotReply(Ready, err, [.. l.OrderByDescending(x => x.here).ThenBy(x => x.n, StringComparer.CurrentCultureIgnoreCase)]); Tell(r); return r;
    }

    /// <summary>Befehl vom Handy: spot (Liste), spotgo KEY (dort weiterspielen), spotvol KEY %.</summary>
    /// <returns>Satz fürs Handy, wenn es nicht ging.</returns>
    public async Task<string?> Do(string[] c)
    {
        if (c[0] == "spot") { await List(); return null; }
        if (!Ready) return T("Spotify ist am PC noch nicht angemeldet.");
        string? id; lock (_ids) id = _ids.GetValueOrDefault(c[1]);
        if (id == null) { await List(); lock (_ids) id = _ids.GetValueOrDefault(c[1]); }
        if (string.IsNullOrEmpty(id)) return T("Dieses Gerät ist gerade nicht bei Spotify angemeldet.");
        if (c[0] == "spotvol") return (await Call(HttpMethod.Put, $"/volume?volume_percent={Math.Clamp(int.Parse(c[2]), 0, 100)}&device_id={Uri.EscapeDataString(id)}")).err is { Length: > 0 } no ? no : null;
        var (_, _, err) = await Call(HttpMethod.Put, "", new { device_ids = new[] { id }, play = true });
        // Spotify braucht einen Moment, bis das neue Gerät als aktiv gilt.
        await Task.Delay(900); await List(); _wake.Release(); return err == "" ? null : err;
    }

    /// <summary>Musiktasten, solange Spotify woanders spielt.</summary>
    /// <returns>false, wenn der PC selbst zuständig ist.</returns>
    public async Task<bool> Key(string line)
    {
        if (Away is not { } m) return false; var c = line.Split(' '); int n = c.Length > 1 && int.TryParse(c[1], out int x) ? x : 0; HttpMethod how = HttpMethod.Put; string url;
        switch (c[0])
        {
            case "play": url = m.playing ? "/pause" : "/play"; break;
            case "next": how = HttpMethod.Post; url = "/next"; break;
            case "prev": how = HttpMethod.Post; url = "/previous"; break;
            case "seek": url = "/seek?position_ms=" + Math.Max(0, n) * 1000L; break;
            case "jump" when m.pos is { } p: url = "/seek?position_ms=" + (long)(Math.Clamp(p + n, 0, m.dur ?? 0) * 1000); break;
            default: return false;
        }
        var (_, _, err) = await Call(how, url); if (err != "") throw new Sorry(err);
        await Task.Delay(300); await Look(); return true;
    }
    /// <summary>Ein Satz, der so am Handy stehen soll.</summary>
    public sealed class Sorry(string text) : Exception(text);

    /// <summary>Schaut nach, was wo läuft.</summary>
    internal async Task Look()
    {
        var (code, j, err) = await Call(HttpMethod.Get, ""); if (code is 0 or 429 || code >= 500) return;
        if (err != "" || j is not { } p || !p.TryGetProperty("device", out var d) || Here(d) || !p.TryGetProperty("item", out var it) || it.ValueKind != JsonValueKind.Object)
        { if (_away != null || !Ready) { _away = null; await List(); } return; }
        string who = it.TryGetProperty("artists", out var ar) && ar.ValueKind == JsonValueKind.Array ? string.Join(", ", ar.EnumerateArray().Select(x => Str(x, "name")).Where(x => !string.IsNullOrEmpty(x))) : it.TryGetProperty("show", out var show) ? Str(show, "name") ?? "" : "";
        var album = it.TryGetProperty("album", out var al) ? al : it.TryGetProperty("show", out var sh) ? sh : default; bool was = _away != null; _seen = Environment.TickCount64;
        _away = new Media(Str(it, "name") ?? "", who, Yes(p, "is_playing"), Str(album, "name") ?? "", Dbl(p, "progress_ms") / 1000, Dbl(it, "duration_ms") / 1000, true);
        if (!was) await List();
        string pic = album.ValueKind == JsonValueKind.Object && album.TryGetProperty("images", out var im) && im.ValueKind == JsonValueKind.Array ? im.EnumerateArray().Where(x => Dbl(x, "width") is null or >= 250).Select(x => Str(x, "url")).LastOrDefault() ?? "" : "";
        if (pic == _artUrl && was) return; _artUrl = pic; string b = "";
        try { if (Uri.TryCreate(pic, UriKind.Absolute, out var u) && u.Scheme == "https" && u.Host.EndsWith(".scdn.co", StringComparison.Ordinal)) { var raw = await _http.GetByteArrayAsync(u); if (raw.Length < 600_000) b = Convert.ToBase64String(raw); } } catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { }
        OnArt(pic, b);
    }

    /// <summary>Spielt Spotify woanders, wird alle 3 Sekunden nachgesehen, sonst alle 30.</summary>
    public async Task Loop()
    {
        while (true)
        {
            try { if (Ready && Listening()) await Look(); } catch (Exception e) { Log.Write("Spotify: " + e.Message); }
            await _wake.WaitAsync(TimeSpan.FromSeconds(_away != null ? 3 : 30));
        }
    }
}
