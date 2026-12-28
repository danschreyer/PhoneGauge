using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Ein Gerät oder Messwert aus Home Assistant. v: Zustand, u: Einheit, c: Art (power, energy, temperature …), d: Bereich (sensor, switch …), a: was man zum Bedienen braucht.</summary>
record Thing(string k, string n, string d, string v, string u, string c, Dictionary<string, object?>? a);
record ThingReply(bool set, string err, Thing[] l);

/// <summary>Alles aus Home Assistant, was keine Lampe ist: Liste, laufende Werte und Bedienen.</summary>
sealed partial class Home
{
    static readonly HashSet<string> Readable = ["sensor", "binary_sensor", "switch", "light", "input_boolean", "input_number", "number", "input_select", "select", "input_text", "input_button", "button", "scene", "script", "automation", "climate", "cover", "valve", "lock", "fan", "media_player", "weather", "person", "device_tracker", "vacuum", "humidifier", "siren", "counter", "timer", "water_heater"];
    // Diese stecken bei Wetter und Heizung als Zusatz im Gerät und sind für die Anzeige oft das Wichtigste.
    static readonly (string domain, string attr, Func<string> name, string unit, string cls)[] Parts = [("weather", "temperature", () => T("Temperatur"), "temperature_unit", "temperature"), ("weather", "humidity", () => T("Luftfeuchte"), "%", "humidity"), ("weather", "wind_speed", () => T("Wind"), "wind_speed_unit", "wind_speed"), ("climate", "current_temperature", () => T("gemessen"), "°", "temperature"), ("climate", "temperature", () => T("Ziel"), "°", "temperature")];
    readonly Dictionary<string, string> _all = [];
    readonly Dictionary<string, Thing> _seen = [];

    static string? Str(JsonElement a, string name) => a.ValueKind == JsonValueKind.Object && a.TryGetProperty(name, out var v) ? v.ValueKind switch { JsonValueKind.String => v.GetString(), JsonValueKind.Number => v.GetRawText(), JsonValueKind.True => "on", JsonValueKind.False => "off", _ => null } : null;
    static double? Dbl(JsonElement a, string name) => Num(Str(a, name));
    static double? Num(string? s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && double.IsFinite(d) ? d : null;
    static string[]? Strings(JsonElement a, string name) => a.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.ToString()).Take(40).ToArray() : null;

    /// <summary>Ein Gerät samt seinen Zusätzen. Der Schlüssel fürs Handy entsteht aus dem Namen in Home Assistant.</summary>
    internal static IEnumerable<(string id, Thing t)> Things(string id, string state, JsonElement a)
    {
        int dot = id.IndexOf('.'); string d = dot > 0 ? id[..dot] : ""; if (!Readable.Contains(d) || a.ValueKind != JsonValueKind.Object) yield break;
        string name = Str(a, "friendly_name") is { Length: > 0 } s ? s : id[(dot + 1)..].Replace('_', ' ');
        Dictionary<string, object?>? x = d switch
        {
            "climate" => new() { ["t"] = Dbl(a, "temperature"), ["cur"] = Dbl(a, "current_temperature"), ["min"] = Dbl(a, "min_temp") ?? 7, ["max"] = Dbl(a, "max_temp") ?? 35, ["step"] = Dbl(a, "target_temp_step") ?? .5, ["modes"] = Strings(a, "hvac_modes") },
            "cover" or "valve" => new() { ["pos"] = Dbl(a, "current_position") },
            "media_player" => new() { ["title"] = Str(a, "media_title"), ["vol"] = Dbl(a, "volume_level") is { } vol ? Math.Round(vol * 100) : null },
            "number" or "input_number" => new() { ["min"] = Dbl(a, "min") ?? 0, ["max"] = Dbl(a, "max") ?? 100, ["step"] = Dbl(a, "step") ?? 1 },
            "select" or "input_select" => new() { ["opts"] = Strings(a, "options") },
            _ => null
        };
        yield return (id, new Thing(AppInfo.KeyOf(id), name, d, state.Length > 80 ? state[..80] : state, Str(a, "unit_of_measurement") ?? "", Str(a, "device_class") ?? "", x));
        foreach (var p in Parts)
            if (p.domain == d && Str(a, p.attr) is { } v)
                yield return (id + "#" + p.attr, new Thing(AppInfo.KeyOf(id + "#" + p.attr), name + ", " + p.name(), "sensor", v, p.unit.Contains('_') ? Str(a, p.unit) ?? "" : p.unit == "°" ? "°C" : p.unit, p.cls, null));
    }

    /// <summary>Alles, was sich anzeigen oder bedienen lässt.</summary>
    public async Task<ThingReply> Everything()
    {
        if (!Ready) return new ThingReply(false, "", []);
        var (json, err) = await Call(HttpMethod.Get, Url, Token(), "/api/states", null);
        if (json == null) return new ThingReply(true, err, []);
        try
        {
            using var j = JsonDocument.Parse(json); var l = new List<(string id, Thing t)>();
            foreach (var e in j.RootElement.EnumerateArray()) l.AddRange(Things(e.GetProperty("entity_id").GetString() ?? "", Str(e, "state") ?? "", e.GetProperty("attributes")));
            lock (_all) { foreach (var (id, t) in l) { _all[t.k] = id; _seen[id] = t; } }
            return new ThingReply(true, "", [.. l.Select(x => x.t).OrderBy(t => t.n, StringComparer.CurrentCultureIgnoreCase).Take(2000)]);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException) { Log.Write("Home Assistant: " + e.Message); return new ThingReply(true, T("Die Antwort von Home Assistant ist nicht lesbar."), []); }
    }

    async Task<string?> IdOf(string key)
    {
        lock (_all) if (_all.TryGetValue(key, out var id)) return id;
        await Everything(); lock (_all) return _all.GetValueOrDefault(key);
    }
    Thing? Seen(string id) { lock (_all) return _seen.GetValueOrDefault(id); }
    string[]? Options(string id) => Seen(id) is { a: { } a } && a.TryGetValue("opts", out var o) ? o as string[] : null;

    /// <summary>Befehl vom Handy: hado KEY WAS [WERT]. Was ein Gerät nicht kann, kommt gar nicht erst zu Home Assistant.</summary>
    /// <returns>Satz fürs Handy, wenn es nicht ging.</returns>
    public async Task<string?> Act(string[] c)
    {
        if (!Ready) return T("Home Assistant ist am PC noch nicht verbunden.");
        await _one.WaitAsync();
        try
        {
            if (await IdOf(c[1]) is not { } id || id.Contains('#')) return T("Das gibt es in Home Assistant nicht mehr.");
            string dom = id[..id.IndexOf('.')], v = c.Length > 3 ? c[3] : ""; double x = Num(v) ?? 0; var d = new Dictionary<string, object> { ["entity_id"] = id }; string? s = null;
            switch (c[2])
            {
                case "toggle" when dom is "switch" or "light" or "input_boolean" or "fan" or "automation" or "media_player" or "siren" or "humidifier" or "cover" or "valve": s = "toggle"; break;
                case "toggle" or "run" when dom is "scene" or "script": s = "turn_on"; break;
                case "toggle" or "run" when dom is "button" or "input_button": s = "press"; break;
                case "on" or "off" when dom is "switch" or "light" or "input_boolean" or "fan" or "automation" or "media_player" or "siren" or "humidifier" or "climate" or "water_heater": s = "turn_" + c[2]; break;
                case "open" or "close" or "stop" when dom is "cover" or "valve": s = c[2] + "_" + dom; break;
                case "pos" when dom is "cover" or "valve": s = $"set_{dom}_position"; d["position"] = (int)Math.Clamp(x, 0, 100); break;
                case "lock" or "unlock" when dom == "lock": s = c[2]; break;
                case "temp" when dom is "climate" or "water_heater": s = "set_temperature"; d["temperature"] = x; break;
                case "mode" when dom == "climate": s = "set_hvac_mode"; d["hvac_mode"] = v; break;
                case "play" when dom == "media_player": s = "media_play_pause"; break;
                case "next" when dom == "media_player": s = "media_next_track"; break;
                case "prev" when dom == "media_player": s = "media_previous_track"; break;
                case "vol" when dom == "media_player": s = "volume_set"; d["volume_level"] = Math.Clamp(x, 0, 100) / 100; break;
                case "num" when dom is "number" or "input_number": s = "set_value"; d["value"] = x; break;
                case "opt" when dom is "select" or "input_select" && Options(id) is { } o && x >= 0 && x < o.Length: s = "select_option"; d["option"] = o[(int)x]; break;
                case "start" when dom == "vacuum": s = "start"; break;
                case "home" when dom == "vacuum": s = "return_to_base"; break;
            }
            return s == null ? T("Das kann dieses Gerät nicht.") : await Service(dom, s, d);
        }
        finally { _one.Release(); }
    }

    /* ---------- Direkte Leitung: laufende Werte, Verbrauch über Monate ---------- */
    /// <summary>Verbunden und angemeldet. Der Schlüssel geht nur an die eingetragene Adresse.</summary>
    async Task<ClientWebSocket> Line(CancellationToken stop)
    {
        var w = new ClientWebSocket(); w.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
        try
        {
            await w.ConnectAsync(new Uri("ws" + Url[4..] + "/api/websocket"), stop); await Hear(w, stop);
            await Tell(w, new { type = "auth", access_token = Token() }, stop); using var a = await Hear(w, stop);
            if (Str(a.RootElement, "type") != "auth_ok") throw new WebSocketException("Schlüssel abgelehnt");
            return w;
        }
        catch { w.Dispose(); throw; }
    }
    static Task Tell(ClientWebSocket w, object o, CancellationToken stop) => w.SendAsync(JsonSerializer.SerializeToUtf8Bytes(o), WebSocketMessageType.Text, true, stop);
    static async Task<JsonDocument> Hear(ClientWebSocket w, CancellationToken stop)
    {
        var buf = new byte[32_768]; using var m = new MemoryStream();
        while (true)
        {
            var r = await w.ReceiveAsync(buf, stop); if (r.MessageType == WebSocketMessageType.Close) throw new WebSocketException("Home Assistant hat aufgelegt");
            m.Write(buf, 0, r.Count); if (m.Length > 64_000_000) throw new WebSocketException("Antwort zu lang");
            if (r.EndOfMessage) { m.Position = 0; return await JsonDocument.ParseAsync(m, default, stop); }
        }
    }

    /// <summary>Stellt mehrere Fragen über eine Leitung. Was Home Assistant nicht beantworten mag, ist null.</summary>
    async Task<JsonElement?[]> Ask(params Dictionary<string, object>[] q)
    {
        using var t = new CancellationTokenSource(TimeSpan.FromSeconds(25)); using var w = await Line(t.Token); var r = new JsonElement?[q.Length];
        for (int i = 0; i < q.Length; i++) { q[i]["id"] = i + 1; await Tell(w, q[i], t.Token); }
        for (int left = q.Length; left > 0;)
        {
            using var a = await Hear(w, t.Token); var e = a.RootElement;
            if (Str(e, "type") != "result" || Dbl(e, "id") is not { } id || id < 1 || id > q.Length) continue;
            left--; if (e.TryGetProperty("success", out var ok) && ok.ValueKind == JsonValueKind.True && e.TryGetProperty("result", out var x)) r[(int)id - 1] = x.Clone();
        }
        try { await w.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, t.Token); } catch (Exception e) when (e is WebSocketException or OperationCanceledException) { }
        return r;
    }

    string[] _want = []; int _turn, _running; readonly SemaphoreSlim _wake = new(0);
    /// <summary>Ob gerade ein Handy zuhört. Ohne Handy bleibt die Leitung zu.</summary>
    public Func<bool> Listening = () => true;
    /// <summary>Neue Werte fürs Handy, als JSON je Schlüssel. Leer heißt: Home Assistant ist weg.</summary>
    public Action<string> OnValues = _ => { };

    /// <summary>Diese Werte braucht das Handy gerade. Home Assistant meldet dann jede Änderung von selbst, nachgefragt wird nicht.</summary>
    public void Watch(string[] keys)
    {
        lock (_wake) { _want = [.. keys.Distinct()]; _turn++; }
        _wake.Release(); if (keys.Length > 0 && Interlocked.Exchange(ref _running, 1) == 0) _ = Task.Run(Live);
    }

    async Task Live()
    {
        int wait = 2; bool told = false;
        while (true)
        {
            int turn; string[] want; lock (_wake) { turn = _turn; want = _want; }
            if (want.Length == 0 || !Ready || !Listening()) { await _wake.WaitAsync(TimeSpan.FromSeconds(want.Length == 0 ? 60 : 5)); continue; }
            using var stop = new CancellationTokenSource(); Task? guard = null;
            try
            {
                var ids = new List<string>(); bool asked = false;
                foreach (string k in want)
                {
                    string? id; lock (_all) id = _all.GetValueOrDefault(k);
                    if (id == null && !asked) { asked = true; id = await IdOf(k); }
                    if (id != null && !id.Contains(':')) ids.Add(id);
                }
                if (ids.Count == 0) { await _wake.WaitAsync(TimeSpan.FromSeconds(60)); continue; }
                var keep = ids.ToHashSet(); using var w = await Line(stop.Token); wait = 2; told = false;
                await Tell(w, new { id = 1, type = "subscribe_entities", entity_ids = ids.Select(x => x.Split('#')[0]).Distinct().ToArray() }, stop.Token);
                // Ändert sich der Wunsch oder ist das Handy weg, geht die Leitung zu.
                guard = Task.Run(async () => { while (!stop.IsCancellationRequested) { await Task.WhenAny(Task.Delay(1000, stop.Token)); lock (_wake) if (_turn != turn) { stop.Cancel(); return; } if (!Listening()) { stop.Cancel(); return; } } });
                var raw = new Dictionary<string, (string s, Dictionary<string, JsonElement> a)>(); var fresh = new Dictionary<string, Thing>(); long sent = 0; Task<JsonDocument>? next = null;
                while (true)
                {
                    next ??= Hear(w, stop.Token);
                    // Höchstens eine Meldung je Sekunde ans Handy, egal wie viel in Home Assistant los ist.
                    if (fresh.Count > 0) { long left = sent + 1000 - Environment.TickCount64; if (left <= 0 || await Task.WhenAny(next, Task.Delay((int)left, stop.Token)) != next) { stop.Token.ThrowIfCancellationRequested(); OnValues(JsonSerializer.Serialize(fresh)); fresh.Clear(); sent = Environment.TickCount64; continue; } }
                    using var m = await next; next = null; if (!m.RootElement.TryGetProperty("event", out var ev)) continue;
                    foreach (string id in Merge(raw, ev))
                        foreach (var (tid, t) in raw.TryGetValue(id, out var r) ? Things(id, r.s, JsonSerializer.SerializeToElement(r.a)) : [(id, new Thing(AppInfo.KeyOf(id), "", "", "unavailable", "", "", null))])
                        { lock (_all) _seen[tid] = t; if (keep.Contains(tid)) fresh[t.k] = t; }
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { continue; }
            catch (Exception e)
            {
                if (!told) { told = true; Log.Write("Home Assistant: " + e.GetType().Name + " " + e.Message); OnValues("{}"); }
                await _wake.WaitAsync(TimeSpan.FromSeconds(wait)); wait = Math.Min(60, wait * 2);
            }
            finally { stop.Cancel(); if (guard != null) try { await guard; } catch (OperationCanceledException) { } }
        }
    }

    /// <summary>Home Assistant schickt zuerst alles und danach nur noch, was sich geändert hat.</summary>
    /// <returns>Die Geräte, an denen sich etwas getan hat.</returns>
    internal static List<string> Merge(Dictionary<string, (string s, Dictionary<string, JsonElement> a)> raw, JsonElement ev)
    {
        var l = new List<string>(); if (ev.ValueKind != JsonValueKind.Object) return l;
        if (ev.TryGetProperty("a", out var add)) foreach (var e in add.EnumerateObject()) { raw[e.Name] = (Str(e.Value, "s") ?? "", e.Value.TryGetProperty("a", out var a) ? a.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone()) : []); l.Add(e.Name); }
        if (ev.TryGetProperty("c", out var ch))
            foreach (var e in ch.EnumerateObject())
            {
                if (!raw.TryGetValue(e.Name, out var o)) continue;
                if (e.Value.TryGetProperty("+", out var p)) { if (p.TryGetProperty("a", out var a)) foreach (var x in a.EnumerateObject()) o.a[x.Name] = x.Value.Clone(); o.s = Str(p, "s") ?? o.s; }
                if (e.Value.TryGetProperty("-", out var m) && m.TryGetProperty("a", out var gone) && gone.ValueKind == JsonValueKind.Array) foreach (var x in gone.EnumerateArray()) o.a.Remove(x.GetString() ?? "");
                raw[e.Name] = o; l.Add(e.Name);
            }
        if (ev.TryGetProperty("r", out var rem) && rem.ValueKind == JsonValueKind.Array) foreach (var x in rem.EnumerateArray()) { raw.Remove(x.GetString() ?? ""); l.Add(x.GetString() ?? ""); }
        return l;
    }
}
