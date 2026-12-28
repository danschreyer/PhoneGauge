using System.Globalization;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Eine Messung fürs Tagebuch. Datenmengen in Byte seit der letzten Messung.</summary>
record Sample(double? cl, double? ct, double? gl, double? gt, double watt, long down, long up, bool active, Fps? fps, App? front = null);
record DayNow(double on, double act, double wh, double dn, double up);
/// <summary>Bericht zum letzten Spiel, mins in Minuten.</summary>
record GameReport(string id, string k, string n, double mins, double avg, double low, double? gt, double? ct, int stut);

/// <summary>Merkt sich Tage, Spielzeiten und Rekorde. Die Zeit kommt von außen, damit es testbar bleibt.</summary>
sealed class Diary(string file)
{
    public sealed class Day
    {
        public double on { get; set; } public double act { get; set; } public double wh { get; set; } public double dn { get; set; } public double up { get; set; }
        /// <summary>Je Stunde: Messungen, dann Schnitt von CPU, CPU-Grad, GPU, GPU-Grad, danach die höchsten Grad von CPU und GPU, Wattstunden und höchste Watt. Vor 3.4 fehlen die letzten zwei.</summary>
        public Dictionary<int, double[]> h { get; set; } = [];
        /// <summary>Sekunden je Spiel, und je Programm, das vorne war.</summary>
        public Dictionary<string, double> g { get; set; } = [];
        public Dictionary<string, double> p { get; set; } = [];
    }
    public sealed record Rec(double v, string t, string d);
    public sealed class Data
    {
        public SortedDictionary<string, Day> days { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> names { get; set; } = [];
        public Dictionary<string, string> apps { get; set; } = [];
        public Dictionary<string, Rec> rec { get; set; } = [];
        public GameReport? rep { get; set; }
    }

    const int KeepDays = 400, SendDays = 31;
    static readonly TimeSpan GameGone = TimeSpan.FromSeconds(45), ReportFrom = TimeSpan.FromMinutes(2);
    readonly object _gate = new();
    Data _d = Load(file);
    DateTime _saved;

    sealed class Game { public string Key = "", Name = ""; public DateTime Start, Last, StutAt; public double Sum, Low = double.MaxValue; public int N, Stut; public double? Gt, Ct; }
    Game? _game;

    static Data Load(string file)
    {
        foreach (string f in new[] { file, file + ".alt" })
            try { if (File.Exists(f) && JsonSerializer.Deserialize<Data>(File.ReadAllText(f)) is { } d) return d; }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Tagebuch: " + e.Message); }
        return new Data();
    }

    static string Key(DateTime t) => t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static double? Max(double? a, double? b) => a is { } x && b is { } y ? Math.Max(x, y) : a ?? b;

    /// <param name="secs">Sekunden seit der letzten Messung. Lange Lücken (PC schlief) zählen nicht.</param>
    public void Add(DateTime now, double secs, Sample s)
    {
        lock (_gate)
        {
            if (secs is <= 0 or > 10) secs = 0;
            if (!_d.days.TryGetValue(Key(now), out var day)) { _d.days[Key(now)] = day = new Day(); while (_d.days.Count > KeepDays) _d.days.Remove(_d.days.Keys.First()); }
            day.on += secs; if (s.active || s.fps != null) day.act += secs;
            day.wh += s.watt * secs / 3600; day.dn += Math.Max(0, s.down); day.up += Math.Max(0, s.up);
            if (!day.h.TryGetValue(now.Hour, out var h) || h.Length < 7) day.h[now.Hour] = h = new double[9]; else if (h.Length < 9) { Array.Resize(ref h, 9); day.h[now.Hour] = h; }
            h[0]++;
            var v = new[] { s.cl, s.ct, s.gl, s.gt };
            for (int i = 0; i < 4; i++) if (v[i] is { } x) h[i + 1] += (x - h[i + 1]) / h[0];
            h[5] = Math.Max(h[5], s.ct ?? 0); h[6] = Math.Max(h[6], s.gt ?? 0); h[7] += s.watt * secs / 3600; h[8] = Math.Max(h[8], s.watt);
            if (s.gt is { } g) Record("gt", g, s.fps?.game ?? "", now);
            if (s.ct is { } c) Record("ct", c, s.fps?.game ?? "", now);
            if (_game != null && (s.fps == null ? now - _game.Last > GameGone : s.fps.k != _game.Key)) EndGame();
            if (s.fps is { } f)
            {
                _game ??= new Game { Key = f.k, Name = f.game, Start = now, StutAt = now };
                _d.names[f.k] = f.game; day.g[f.k] = day.g.GetValueOrDefault(f.k) + secs;
                _game.Last = now; _game.Sum += f.v; _game.N++; _game.Gt = Max(_game.Gt, s.gt); _game.Ct = Max(_game.Ct, s.ct);
                // Ladebildschirme am Anfang verfälschen den schlechtesten Wert. Die Ruckler kommen als Summe der letzten Minute.
                if (now - _game.Start > TimeSpan.FromMinutes(1)) _game.Low = Math.Min(_game.Low, f.low);
                if (now - _game.StutAt >= TimeSpan.FromMinutes(1)) { _game.StutAt = now; _game.Stut += f.stut; }
            }
            // Das laufende Spiel steht schon in g. Alles andere zählt nur, solange jemand da ist.
            if (s.active && s.front is { } a && a.k != s.fps?.k) { _d.apps[a.k] = a.n; day.p[a.k] = day.p.GetValueOrDefault(a.k) + secs; }
            if (now - _saved > TimeSpan.FromMinutes(1) || now < _saved) { _saved = now; Write(); }
        }
    }

    void Record(string k, double v, string t, DateTime now) { if (!_d.rec.TryGetValue(k, out var r) || v > r.v) _d.rec[k] = new Rec(Math.Round(v, 1), t, Key(now)); }

    void EndGame()
    {
        var g = _game!; _game = null; var len = g.Last - g.Start;
        if (len < ReportFrom) return;
        double avg = g.Sum / g.N;
        Record("fps", avg, g.Name, g.Last); Record("long", len.TotalMinutes, g.Name, g.Last);
        _d.rep = new GameReport(g.Start.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture), g.Key, g.Name, Math.Round(len.TotalMinutes, 1), Math.Round(avg, 1), g.Low == double.MaxValue ? Math.Round(avg, 1) : g.Low, g.Gt, g.Ct, g.Stut);
        Write();
    }

    public DayNow Today(DateTime now)
    {
        lock (_gate) { var d = _d.days.GetValueOrDefault(Key(now)) ?? new Day(); return new DayNow(Math.Round(d.on), Math.Round(d.act), Math.Round(d.wh, 1), Math.Round(d.dn), Math.Round(d.up)); }
    }
    /// <summary>Geschätzter Verbrauch vom PC, gleich aufgebaut wie der aus Home Assistant.</summary>
    public PowReply Power(string q, char r, int back, DateTime now)
    {
        var slots = PowTime.Slots(r, back, now); var sum = new PowSum(slots); DateTime hour = now.Date.AddHours(now.Hour);
        lock (_gate)
            foreach (var (k, d) in _d.days)
            {
                if (!DateTime.TryParseExact(k, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) || t.AddDays(1) <= slots[0] || t >= slots[^1]) continue;
                double left = d.wh;
                foreach (var (h, v) in d.h) { if (v.Length < 9 || v[7] <= 0) continue; left -= v[7]; sum.Add(PowTime.Ms(t.AddHours(h)), v[0] / 3600, v[7], v[7] / Math.Max(1, v[0]) * 3600, v[8], null); }
                // Ältere Tage kennt das Tagebuch nur als Summe. Im Tagesbild gibt es dafür keine Stunde.
                if (r != 'd' && left > .5) sum.Add(PowTime.Ms(t), Math.Max(0, d.on / 3600 - d.h.Values.Where(v => v.Length >= 9).Sum(v => v[0] / 3600)), left, null, null, null);
            }
        return sum.Reply(q, null, "", false);
    }
    public GameReport? Report { get { lock (_gate) return _d.rep; } }

    /// <summary>Alles fürs Handy: der letzte Monat, Rekorde und Namen der Spiele.</summary>
    public string Json(DateTime now)
    {
        string from = Key(now.AddDays(1 - SendDays));
        lock (_gate) return JsonSerializer.Serialize(new { today = Key(now), days = _d.days.Where(x => string.CompareOrdinal(x.Key, from) >= 0).ToDictionary(x => x.Key, x => new { on = Math.Round(x.Value.on), act = Math.Round(x.Value.act), wh = Math.Round(x.Value.wh, 1), dn = Math.Round(x.Value.dn), up = Math.Round(x.Value.up),
            h = x.Value.h.ToDictionary(y => y.Key, y => y.Value.Select(z => Math.Round(z, 1))), g = x.Value.g.ToDictionary(y => y.Key, y => Math.Round(y.Value)),
            p = x.Value.p.Where(y => y.Value >= 30).ToDictionary(y => y.Key, y => Math.Round(y.Value)) }), _d.names, _d.apps, _d.rec, _d.rep, play = Math.Round(_d.days.Values.Sum(x => x.g.Values.Sum()) / 3600, 1) });
    }

    /// <summary>Beim Beenden: ein laufendes Spiel abschließen und speichern.</summary>
    public void Close() { lock (_gate) { if (_game != null) EndGame(); Write(); } }

    void Write()
    {
        try
        {
            File.WriteAllText(file + ".neu", JsonSerializer.Serialize(_d));
            if (File.Exists(file)) File.Replace(file + ".neu", file, file + ".alt"); else File.Move(file + ".neu", file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("Tagebuch: " + e.Message); }
    }
}
