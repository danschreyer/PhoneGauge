using System.Text.Json;

namespace A5Monitor;

/// <summary>Das Ausgabegerät. Db ist die echte Verstärkung, Scalar der Wert, den Windows als Prozent anzeigt.</summary>
interface IOutput { string Id { get; } float MaxDb { get; } float Db { get; set; } float Scalar { get; set; } }

/// <summary>Ein Programm, das Ton ausgibt. Main: Es spielt auf dem Standardgerät.</summary>
interface ISound { string Key { get; } string Instance { get; } bool Main { get; } float Vol { get; set; } }

/// <summary>
/// Lautstärke je Programm von 0 bis 200 %. Windows lässt pro Programm höchstens 100 % zu. Für mehr wird das Gerät um denselben Faktor
/// lauter und jedes andere Programm leiser gestellt, so bleibt der Rest gleich laut. Alles, was dabei verstellt wird, steht in einer Datei
/// und lässt sich auch nach einem Absturz wieder zurückstellen.
/// </summary>
sealed class Mixer
{
    internal sealed class Boosted
    {
        public string Dev { get; set; } = "";
        public double BaseDb { get; set; }
        public double BaseScalar { get; set; }
        public double SetDb { get; set; }
        public double K { get; set; } = 1;
        public Dictionary<string, double> Apps { get; set; } = [];
    }
    internal sealed class Store
    {
        public Boosted? Boost { get; set; }
        /// <summary>Gewünschte Werte über 100 %, damit das Programm sie nach einem Neustart wieder bekommt.</summary>
        public Dictionary<string, double> Want { get; set; } = [];
        /// <summary>Programme und Geräte, die beim Zurückstellen gerade nicht da waren.</summary>
        public Dictionary<string, double> OwedApps { get; set; } = [];
        public Dictionary<string, double> OwedDevices { get; set; } = [];
    }

    const double Max = 2;
    readonly string _file;
    readonly Func<string, IOutput?> _find;
    readonly Dictionary<string, float> _set = [];
    readonly Store _s;

    public Mixer(string file, Func<string, IOutput?> find)
    {
        _file = file; _find = find;
        try { _s = File.Exists(file) ? JsonSerializer.Deserialize<Store>(File.ReadAllText(file)) ?? new() : new(); }
        catch (Exception e) when (e is JsonException or IOException) { _s = new(); }
    }

    void Save()
    {
        if (_s.Boost == null && _s.Want.Count + _s.OwedApps.Count + _s.OwedDevices.Count == 0) { File.Delete(_file); return; }
        File.WriteAllText(_file + ".neu", JsonSerializer.Serialize(_s)); File.Move(_file + ".neu", _file, true);
    }

    static double Gain(double k) => 20 * Math.Log10(k);
    static double Room(double maxDb, double db) => Math.Clamp(Math.Pow(10, (maxDb - db) / 20), 1, Max);

    public double Master(IOutput o) => _s.Boost?.Dev == o.Id ? _s.Boost.BaseScalar : o.Scalar;
    /// <summary>Wie weit ein Programm gerade gehen kann, 1 bis 2. Ist der PC selbst schon laut, bleibt weniger Luft.</summary>
    public double Limit(IOutput o) => Room(o.MaxDb, _s.Boost?.Dev == o.Id ? _s.Boost.BaseDb : o.Db);
    public double Shown(ISound s) => s.Main && _s.Boost is { } b && b.Apps.TryGetValue(s.Key, out double p) ? Math.Min(p, b.K) : s.Vol;

    /// <summary>Regelmäßig aufrufen: bemerkt neue Programme, Gerätewechsel und Änderungen, die jemand direkt in Windows macht.</summary>
    public void Sync(IOutput? o, IReadOnlyList<ISound> all)
    {
        if (o == null) return;
        if (_s.OwedDevices.Remove(o.Id, out double db)) { o.Db = (float)db; Save(); }
        if (_s.Boost is { } old && old.Dev != o.Id) Release(_find(old.Dev), all);
        if (_s.Boost == null)
        {
            foreach (var s in all) if (_s.OwedApps.ContainsKey(s.Key)) s.Vol = (float)_s.OwedApps[s.Key];
            if (all.Count(s => _s.OwedApps.Remove(s.Key)) > 0) Save();
            if (!all.Any(s => s.Main && _s.Want.ContainsKey(s.Key))) return;
            Begin(o, all); Apply(o, all); return;
        }
        var b = _s.Boost; bool changed = false;
        if (Math.Abs(o.Db - b.SetDb) > .2) { Rebase(o, o.Db - Gain(b.K)); changed = true; }
        foreach (var s in all.Where(s => s.Main))
        {
            if (!_set.TryGetValue(s.Instance, out float was)) { if (!b.Apps.ContainsKey(s.Key)) b.Apps[s.Key] = _s.Want.GetValueOrDefault(s.Key, s.Vol); changed = true; }
            else if (Math.Abs(s.Vol - was) > .012) { b.Apps[s.Key] = Math.Min(Max, s.Vol * b.K); if (b.Apps[s.Key] <= 1) _s.Want.Remove(s.Key); changed = true; }
        }
        if (changed || !all.Any(s => s.Main && b.Apps.GetValueOrDefault(s.Key) > 1)) Apply(o, all);
    }

    void Rebase(IOutput o, double db)
    {
        o.Db = (float)Math.Min(o.MaxDb, db);
        _s.Boost!.BaseDb = o.Db; _s.Boost.BaseScalar = o.Scalar;
    }

    void Begin(IOutput o, IReadOnlyList<ISound> all)
    {
        var b = _s.Boost = new Boosted { Dev = o.Id, BaseDb = o.Db, BaseScalar = o.Scalar, SetDb = o.Db };
        foreach (var s in all.Where(s => s.Main)) b.Apps.TryAdd(s.Key, _s.Want.GetValueOrDefault(s.Key, s.Vol));
        Save();
    }

    void Apply(IOutput o, IReadOnlyList<ISound> all)
    {
        var b = _s.Boost!; var main = all.Where(s => s.Main).ToList();
        double top = main.Select(s => b.Apps.GetValueOrDefault(s.Key, 1)).DefaultIfEmpty(1).Max();
        if (top <= 1) { Release(o, all); return; }
        double k = Math.Min(top, Room(o.MaxDb, b.BaseDb));
        // Erst speichern, dann verstellen: So weiß auch ein Neustart nach einem Absturz, was zurückzustellen ist.
        bool louder = k > b.K; b.K = k; b.SetDb = Math.Min(o.MaxDb, b.BaseDb + Gain(k)); Save();
        // Die Reihenfolge verhindert, dass alles für einen Moment zu laut ist.
        if (louder) { Sessions(); Device(); } else { Device(); Sessions(); }
        Save();
        void Device() { o.Db = (float)(b.BaseDb + Gain(k)); b.SetDb = o.Db; }
        void Sessions()
        {
            _set.Clear();
            foreach (var s in main) { float v = (float)Math.Min(1, b.Apps.GetValueOrDefault(s.Key, 1) / k); if (Math.Abs(s.Vol - v) > .001) s.Vol = v; _set[s.Instance] = s.Vol; }
        }
    }

    /// <summary>Stellt alles so ein, wie es Windows allein kann. Die Wünsche über 100 % bleiben gemerkt.</summary>
    public void Release(IOutput? o, IReadOnlyList<ISound> all)
    {
        if (_s.Boost is not { } b) return;
        if (o != null) o.Db = (float)b.BaseDb; else _s.OwedDevices[b.Dev] = b.BaseDb;
        foreach (var s in all) if (b.Apps.TryGetValue(s.Key, out double p)) s.Vol = (float)Math.Min(1, p);
        foreach (var (key, p) in b.Apps) if (!all.Any(s => s.Key == key)) _s.OwedApps[key] = Math.Min(1, p);
        _s.Boost = null; _set.Clear(); Save();
    }

    public void SetApp(IOutput? o, IReadOnlyList<ISound> all, string key, double p)
    {
        Sync(o, all);
        p = Math.Clamp(p, 0, Max);
        foreach (var s in all) if (s.Key == key && !s.Main) s.Vol = (float)Math.Min(1, p);
        var mine = all.Where(s => s.Key == key && s.Main).ToList();
        if (mine.Count == 0 || o == null) return;
        if (p > 1) _s.Want[key] = p; else _s.Want.Remove(key);
        if (_s.Boost == null)
        {
            if (p <= 1) { foreach (var s in mine) s.Vol = (float)p; Save(); return; }
            Begin(o, all);
        }
        _s.Boost!.Apps[key] = p;
        Apply(o, all);
    }

    public void SetMaster(IOutput o, IReadOnlyList<ISound> all, double scalar)
    {
        Sync(o, all);
        o.Scalar = (float)Math.Clamp(scalar, 0, 1);
        if (_s.Boost is not { } b) return;
        b.BaseDb = o.Db; b.BaseScalar = o.Scalar;
        Apply(o, all);
    }
}
