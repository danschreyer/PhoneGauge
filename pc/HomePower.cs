using System.Globalization;
using System.Net.WebSockets;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Eine wählbare Stromquelle. e: Zähler in kWh, p: Leistung in Watt, eins davon darf fehlen. g: netz, solar, haus, geraet oder andere.</summary>
record PowSource(string n, string? e, string? p, string g);
record PowPrice(string k, string n, string v);
/// <summary>dash: Im Energie-Dashboard steht ein Preis.</summary>
record PowSources(bool set, string err, PowSource[] l, PowPrice[] pr, bool dash);
/// <summary>t: Beginn in Millisekunden, wh: Verbrauch, w: Schnitt in Watt, m: höchste Watt, c: Kosten. Fehlt etwas, ist es null.</summary>
record PowSlot(long t, double? wh, double? w, double? m, double? c);
/// <summary>q: die Frage vom Handy, damit späte Antworten nicht im falschen Bild landen. top: Watt und wann. first: Es gibt nichts Älteres.</summary>
record PowReply(string q, string err, long a, long b, PowSlot[] s, double? wh, double? c, string cur, double? now, double? top, long topAt, bool rough);

/// <summary>Zeiträume, für PC und Home Assistant gleich: h sechs Stunden, d Tag, w Woche, m Monat, y Jahr, a alles.</summary>
static class PowTime
{
    public static DateTime[] Slots(char r, int back, DateTime now)
    {
        var d = now.Date; var l = new List<DateTime>();
        void Fill(DateTime a, DateTime b, Func<DateTime, DateTime> next) { for (; a < b; a = next(a)) l.Add(a); l.Add(b); }
        switch (r)
        {
            case 'h': var e = d.AddHours(now.Hour + 1 - 6 * back); Fill(e.AddHours(-6), e, x => x.AddMinutes(5)); break;
            case 'w': var mo = d.AddDays(-((int)d.DayOfWeek + 6) % 7 - 7 * back); Fill(mo, mo.AddDays(7), x => x.AddDays(1)); break;
            case 'm': var m1 = new DateTime(d.Year, d.Month, 1).AddMonths(-back); Fill(m1, m1.AddMonths(1), x => x.AddDays(1)); break;
            case 'y': var y1 = new DateTime(d.Year - back, 1, 1); Fill(y1, y1.AddYears(1), x => x.AddMonths(1)); break;
            case 'a': Fill(new DateTime(d.Year - 9, 1, 1), new DateTime(d.Year + 1, 1, 1), x => x.AddYears(1)); break;
            default: Fill(d.AddDays(-back), d.AddDays(1 - back), x => x.AddHours(1)); break;
        }
        return [.. l];
    }
    public static long Ms(DateTime t) => new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Local)).ToUnixTimeMilliseconds();
}

/// <summary>Sammelt Messungen in die Balken.</summary>
sealed class PowSum(DateTime[] slots)
{
    readonly double[] _wh = new double[slots.Length - 1], _w = new double[slots.Length - 1], _h = new double[slots.Length - 1], _hw = new double[slots.Length - 1], _m = new double[slots.Length - 1], _c = new double[slots.Length - 1];
    readonly bool[] _on = new bool[slots.Length - 1], _cost = new bool[slots.Length - 1]; double? _top; DateTime _topAt;
    readonly long[] _t = [.. slots.Select(PowTime.Ms)];
    public bool Empty => !_on.Any(x => x);

    /// <param name="hours">Länge der Messung, daraus wird bei reiner Leistung der Verbrauch.</param>
    public void Add(long ms, double hours, double? wh, double? mean, double? max, double? cost)
    {
        int i = Array.BinarySearch(_t, ms); if (i < 0) i = ~i - 1; if (i < 0 || i >= _wh.Length || wh == null && mean == null && cost == null) return;
        _on[i] = true; _wh[i] += wh ?? mean * hours ?? 0; _h[i] += hours; if (mean is { } w) { _w[i] += w * hours; _hw[i] += hours; }
        if ((max ?? mean) is { } m) { _m[i] = Math.Max(_m[i], m); if (_top == null || m > _top) { _top = m; _topAt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime; } }
        if (cost is { } c) { _c[i] += c; _cost[i] = true; }
    }
    public PowReply Reply(string q, double? now, string cur, bool rough) => new(q, "", _t[0], _t[^1], [.. _wh.Select((x, i) => !_on[i] ? new PowSlot(_t[i], null, null, null, null) : new PowSlot(_t[i], Math.Round(x, 1), _hw[i] > 0 ? Math.Round(_w[i] / _hw[i], 1) : _h[i] > 0 ? Math.Round(x / _h[i], 1) : null, _m[i] > 0 ? Math.Round(_m[i], 1) : null, _cost[i] ? Math.Round(_c[i], 4) : null))],
        Empty ? null : Math.Round(_wh.Sum(), 1), _cost.Any(x => x) ? Math.Round(_c.Sum(), 4) : null, cur, now, _top is { } t ? Math.Round(t, 1) : null, _top == null ? 0 : PowTime.Ms(_topAt), rough);
    public static PowReply Bad(string q, string err) => new(q, err, 0, 0, [], null, null, "", null, null, 0, false);
}

sealed partial class Home
{
    static bool IsEnergy(Thing t) => t.d == "sensor" && t.u is "Wh" or "kWh" or "MWh" && t.c is "energy" or "";
    static bool IsPower(Thing t) => t.d == "sensor" && t.u is "W" or "kW" or "mW" or "MW" && t.c is "power" or "";
    static bool IsPrice(Thing t) => t.d is "sensor" or "input_number" or "number" && t.u.EndsWith("Wh", StringComparison.OrdinalIgnoreCase) && t.u.Contains('/');
    string? _cur; Dashboard _dash = new([], null, null, null, null, null); DateTime _dashAt;
    record Dashboard(List<(string g, string? e, string? p, string? n)> l, string? gridE, string? costStat, string? priceId, double? price, HashSet<string>? used);

    static IEnumerable<JsonElement> Arr(JsonElement e, params string[] names) { foreach (string n in names) if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var a) && a.ValueKind == JsonValueKind.Array) foreach (var x in a.EnumerateArray()) yield return x; }

    /// <summary>Was im Energie-Dashboard eingetragen ist. Der Aufbau hat sich über die Jahre geändert, beide Formen gelten.</summary>
    static Dashboard ReadDash(JsonElement? prefs)
    {
        var l = new List<(string, string?, string?, string?)>(); string? gridE = null, cost = null, priceId = null; double? price = null;
        if (prefs is { } p)
        {
            foreach (var s in Arr(p, "energy_sources", "sources"))
            {
                string type = Str(s, "type") ?? "", res = Str(s, "resource") ?? "electricity"; if (res != "electricity") continue;
                if (type is "grid" or "meter")
                {
                    string? rate = Str(s, "stat_rate") ?? Arr(s, "power").Select(x => Str(x, "stat_rate")).FirstOrDefault();
                    foreach (var f in Arr(s, "flow_from").DefaultIfEmpty(s))
                    {
                        if (Str(f, "stat_energy_from") is not { } e) continue;
                        l.Add(("netz", e, rate, Str(s, "name"))); if (gridE == null) { gridE = e; cost = Str(f, "stat_cost"); priceId = Str(f, "entity_energy_price"); price = Dbl(f, "number_energy_price"); }
                    }
                    foreach (var f in Arr(s, "flow_to").DefaultIfEmpty(s)) if (Str(f, "stat_energy_to") is { } to) l.Add(("solar", to, null, null));
                }
                else if (type is "solar" or "production" && Str(s, "stat_energy_from") is { } sun) l.Add(("solar", sun, Str(s, "stat_rate"), Str(s, "name")));
                else if (type == "home" && Str(s, "stat_energy_to") is { } home) l.Add(("haus", home, Str(s, "stat_rate"), Str(s, "name")));
            }
            foreach (var x in Arr(p, "device_consumption", "devices")) if ((Str(x, "resource") ?? "electricity") == "electricity" && Str(x, "stat_consumption") is { } e) l.Add(("geraet", e, Str(x, "stat_rate"), Str(x, "name")));
        }
        return new(l, gridE, cost, priceId, price, null);
    }
    string KeyIn(string id) { string k = AppInfo.KeyOf(id); lock (_all) _all.TryAdd(k, id); return k; }

    /// <summary>Alle Zähler und Leistungsmesser, passende zusammengelegt. Zuerst kommt, was im Energie-Dashboard steht.</summary>
    public async Task<PowSources> Sources()
    {
        var all = await Everything(); if (!all.set || all.err != "") return new(all.set, all.err, [], [], false);
        Dictionary<string, string> dev = [];
        try
        {
            var r = await Ask(new() { ["type"] = "energy/get_prefs" }, new() { ["type"] = "config/entity_registry/list" }); _dash = ReadDash(r[0]); _dashAt = DateTime.UtcNow;
            if (r[1] is { ValueKind: JsonValueKind.Array } reg) foreach (var e in reg.EnumerateArray()) if (Str(e, "entity_id") is { } id && Str(e, "device_id") is { } d) dev[id] = d;
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or HttpRequestException or JsonException) { Log.Write("Home Assistant: " + e.GetType().Name + " " + e.Message); }
        List<(string id, Thing t)> En, Po; lock (_all) { En = [.. _seen.Where(x => IsEnergy(x.Value)).Select(x => (x.Key, x.Value))]; Po = [.. _seen.Where(x => IsPower(x.Value)).Select(x => (x.Key, x.Value))]; }
        var used = new HashSet<string>(); var l = new List<PowSource>();
        // Zähler und Leistung gehören zusammen, wenn sie am selben Gerät hängen oder fast gleich heißen.
        string? Mate(string e) { var c = Po.Where(p => !used.Contains(p.id)); if (dev.TryGetValue(e, out var d)) { var s = c.Where(p => dev.GetValueOrDefault(p.id) == d).ToList(); if (s.Count > 0) return s.OrderByDescending(p => Same(p.id, e)).First().id; } return c.Where(p => !dev.ContainsKey(p.id) || !dev.ContainsKey(e)).Select(p => (p.id, n: Root(p.id) == Root(e) && Root(e) != "" ? 99 : Same(p.id, e))).Where(x => x.n >= 9 && x.n >= e.Length * .55).OrderByDescending(x => x.n).FirstOrDefault().id; }
        string Name(string id, string? given) => given ?? Seen(id)?.n ?? id[(id.IndexOfAny(['.', ':']) + 1)..].Replace('_', ' ');
        foreach (var (g, e, p, n) in _dash.l) { if (e == null || !used.Add(e)) continue; string? w = p ?? Mate(e); if (w != null) used.Add(w); l.Add(new(Name(e, n), KeyIn(e), w == null ? null : KeyIn(w), g)); }
        foreach (var (id, t) in En.OrderBy(x => x.t.n, StringComparer.CurrentCultureIgnoreCase)) { if (!used.Add(id)) continue; string? w = Mate(id); if (w != null) used.Add(w); l.Add(new(t.n, t.k, w == null ? null : KeyIn(w), "andere")); }
        foreach (var (id, t) in Po.OrderBy(x => x.t.n, StringComparer.CurrentCultureIgnoreCase)) if (used.Add(id)) l.Add(new(t.n, null, t.k, "andere"));
        return new(true, "", [.. l.Take(300)], [.. all.l.Where(IsPrice).Select(t => new PowPrice(t.k, t.n, t.v + " " + t.u)).Take(40)], _dash.priceId != null || _dash.price != null || _dash.costStat != null);
    }
    /// <summary>Der Name ohne die Wörter für das, was gemessen wird: haus_energie und haus_leistung werden beide zu haus.</summary>
    static string Root(string id) => string.Join('_', id[(id.IndexOf('.') + 1)..].Split('_').Where(w => !Measure.Contains(w)));
    static readonly HashSet<string> Measure = ["energy", "energie", "power", "leistung", "verbrauch", "consumption", "total", "gesamt", "kwh", "wh", "w", "watt", "kw", "active", "aktuell", "current", "summation", "delivered", "today", "heute", "daily", "zaehler", "meter", "import", "instantaneous"];
    static int Same(string a, string b) { a = a[(a.IndexOf('.') + 1)..]; b = b[(b.IndexOf('.') + 1)..]; int i = 0; while (i < a.Length && i < b.Length && a[i] == b[i]) i++; return i; }

    /// <summary>Macht aus Cent je kWh oder Euro je MWh einen Preis je kWh.</summary>
    internal static double PerKwh(double v, string unit) { string u = unit.ToLowerInvariant(); if (u.StartsWith("ct") || u.StartsWith("cent") || u.StartsWith('¢') || u.StartsWith("rp") || u.StartsWith("p/")) v /= 100; return u.EndsWith("mwh") ? v / 1000 : u.EndsWith("/wh") ? v * 1000 : v; }
    static double ToWatt(double v, string u) => u switch { "kW" => v * 1000, "MW" => v * 1e6, "mW" => v / 1000, _ => v };
    static double ToWh(double v, string u) => u switch { "kWh" => v * 1000, "MWh" => v * 1e6, _ => v };

    /// <summary>Verbrauch einer Quelle: pow ZÄHLER|- LEISTUNG|- PREIS|*|- ZEITRAUM ZURÜCK. Der Stern nimmt den Preis vom Energie-Dashboard.</summary>
    public async Task<PowReply> Power(string[] c, DateTime now)
    {
        string q = string.Join(' ', c[1..]); if (!Ready) return PowSum.Bad(q, T("Home Assistant ist am PC noch nicht verbunden."));
        char r = c[4][0]; var slots = PowTime.Slots(r, int.Parse(c[5]), now); var sum = new PowSum(slots);
        try
        {
            string? e = c[1] == "-" ? null : await IdOf(c[1]), p = c[2] == "-" ? null : await IdOf(c[2]), priceId = null, costId = null; double? price = null;
            if (e == null && p == null) return PowSum.Bad(q, T("Diese Stromquelle gibt es in Home Assistant nicht mehr."));
            if (c[3] == "*")
            {
                if (DateTime.UtcNow - _dashAt > TimeSpan.FromMinutes(30)) { _dash = ReadDash((await Ask(new Dictionary<string, object> { ["type"] = "energy/get_prefs" }))[0]); _dashAt = DateTime.UtcNow; }
                if (e != null && e == _dash.gridE && _dash.costStat != null) costId = _dash.costStat; else { priceId = _dash.priceId; price = _dash.price; }
            }
            else if (c[3] != "-") priceId = await IdOf(c[3]);
            if (priceId != null && await Fresh(priceId) is { } pt && Num(pt.v) is { } pv) price = PerKwh(pv, pt.u);
            string pu = priceId == null ? "" : Seen(priceId)?.u ?? "";
            if (_cur == null && c[3] != "-") _cur = (await Call(HttpMethod.Get, Url, Token(), "/api/config", null)).json is { } cfg ? JsonDocument.Parse(cfg).RootElement is var root ? Str(root, "currency") ?? "" : "" : null;
            string period = r switch { 'h' => "5minute", 'a' => priceId == null ? "month" : "day", 'y' when e != null && priceId == null => "day", _ => "hour" };
            string[] ids = [.. new[] { e, p, priceId, costId }.OfType<string>().Distinct()];
            Dictionary<string, object> Stat(DateTime from, DateTime to, string per) => new() { ["type"] = "recorder/statistics_during_period", ["start_time"] = Iso(from), ["end_time"] = Iso(to), ["statistic_ids"] = ids, ["period"] = per, ["types"] = new[] { "change", "mean", "max" }, ["units"] = new Dictionary<string, string> { ["energy"] = "Wh", ["power"] = "W" } };
            var hour = now.Date.AddHours(now.Hour); bool live = slots[0] <= now && now < slots[^1]; var asks = new List<Dictionary<string, object>> { Stat(slots[0], slots[^1], period) };
            // Stundenwerte schreibt Home Assistant erst, wenn die Stunde um ist. Der Rest bis jetzt kommt aus den Fünf-Minuten-Werten.
            if (live && r != 'h') { asks.Add(Stat(hour, now.AddMinutes(5), "5minute")); asks.Add(Stat(now.AddMinutes(-20), now.AddMinutes(5), "5minute")); }
            var a = await Ask([.. asks]);
            double? last = null; long lastAt = 0;
            void Take(JsonElement? x, bool count, long from)
            {
                if (x is not { ValueKind: JsonValueKind.Object } o) return;
                Dictionary<long, JsonElement> Rows(string? id) { var d = new Dictionary<long, JsonElement>(); if (id != null && o.TryGetProperty(id, out var l) && l.ValueKind == JsonValueKind.Array) foreach (var y in l.EnumerateArray()) if (Dbl(y, "start") is { } s) d[(long)s] = y; return d; }
                var re = Rows(e); var rp = Rows(p); var rc = Rows(priceId); var rk = Rows(costId);
                foreach (long t in re.Keys.Union(rp.Keys).Union(rk.Keys).Order())
                {
                    if (t < from) continue; double? wh = re.TryGetValue(t, out var y) ? Dbl(y, "change") : null, mean = null, max = null; double hours = Hours(re, t) ?? Hours(rp, t) ?? 1;
                    if (rp.TryGetValue(t, out y)) { mean = Dbl(y, "mean"); max = Dbl(y, "max"); }
                    if (e == null && mean is { } mw) wh = mw * hours;
                    if (!count) { if ((mean ?? wh / hours) is { } w && t >= lastAt) { last = w; lastAt = t; } continue; }
                    double? pr = priceId != null && rc.TryGetValue(t, out y) && Dbl(y, "mean") is { } m ? PerKwh(m, pu) : price;
                    sum.Add(t, hours, wh, mean, max, costId != null ? rk.TryGetValue(t, out y) ? Dbl(y, "change") : null : wh / 1000 * pr);
                }
            }
            static double? Hours(Dictionary<long, JsonElement> d, long t) => d.TryGetValue(t, out var y) && Dbl(y, "end") is { } b ? (b - t) / 3_600_000 : null;
            Take(a[0], true, 0); if (live && r != 'h') Take(a[1], true, PowTime.Ms(hour)); if (live) Take(a[^1], false, 0);
            bool rough = false;
            // Ohne Langzeitwerte bleibt der normale Verlauf, den Home Assistant meist zehn Tage lang behält.
            if (sum.Empty && r is 'h' or 'd' or 'w' or 'm') { rough = true; await FromHistory(sum, e, p, price, slots[0], slots[^1] < now ? slots[^1] : now); }
            if (p != null && await Fresh(p) is { } pw && Num(pw.v) is { } watt) last = ToWatt(watt, pw.u);
            return sum.Reply(q, last is { } n ? Math.Round(n, 1) : null, _cur ?? "", rough);
        }
        catch (Exception x) when (x is WebSocketException or OperationCanceledException or HttpRequestException or JsonException or InvalidOperationException) { Log.Write("Strom: " + x.GetType().Name + " " + x.Message); return PowSum.Bad(q, T("Home Assistant ist gerade nicht erreichbar.")); }
    }
    static string Iso(DateTime t) => t.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    async Task<Thing?> Fresh(string id)
    {
        if (id.Contains(':')) return null; string pure = id.Split('#')[0]; var (json, _) = await Call(HttpMethod.Get, Url, Token(), "/api/states/" + Uri.EscapeDataString(pure), null); if (json == null) return Seen(id);
        using var j = JsonDocument.Parse(json); if (!j.RootElement.TryGetProperty("attributes", out var a)) return Seen(id);
        foreach (var (i, t) in Things(pure, Str(j.RootElement, "state") ?? "", a)) { lock (_all) _seen[i] = t; if (i == id) return t; }
        return Seen(id);
    }

    async Task FromHistory(PowSum sum, string? e, string? p, double? price, DateTime from, DateTime to)
    {
        string id = e ?? p!; if (id.Contains(':') || await Fresh(id) is not { } me) return;
        var (json, _) = await Call(HttpMethod.Get, Url, Token(), $"/api/history/period/{Iso(from)}?filter_entity_id={Uri.EscapeDataString(id)}&end_time={Uri.EscapeDataString(Iso(to))}&minimal_response&no_attributes", null); if (json == null) return;
        using var j = JsonDocument.Parse(json); if (j.RootElement.ValueKind != JsonValueKind.Array || j.RootElement.GetArrayLength() == 0) return;
        long end = PowTime.Ms(to), at = 0; double? v = null; const long Step = 300_000;
        // Ein Wert gilt, bis der nächste kommt. Lange Abschnitte werden in Stücke von fünf Minuten zerlegt, damit sie im richtigen Balken landen.
        void Until(long t) { if (v is not { } w || e != null) return; for (long x = at; x < t;) { long n = Math.Min(t, (x / Step + 1) * Step); double h = (n - x) / 3.6e6; sum.Add(x, h, w * h, w, w, w * h / 1000 * price); x = n; } }
        foreach (var x in j.RootElement[0].EnumerateArray())
        {
            if (!DateTimeOffset.TryParse(Str(x, "last_changed") ?? Str(x, "last_updated"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var when)) continue;
            long t = Math.Max(when.ToUnixTimeMilliseconds(), PowTime.Ms(from)); double? n = Num(Str(x, "state"));
            if (e == null) { Until(t); v = n is { } w ? ToWatt(w, me.u) : null; at = t; }
            else if (n is { } z)
            {
                z = ToWh(z, me.u);
                // Springt ein Zähler zurück, hat er neu begonnen.
                if (v is { } old) { double d = z >= old ? z - old : z; sum.Add(t, Math.Max(0, t - at) / 3.6e6, d, null, null, d / 1000 * price); }
                v = z; at = t;
            }
        }
        Until(end);
    }
}
