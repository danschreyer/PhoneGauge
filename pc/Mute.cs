namespace A5Monitor;

interface IMic { string Id { get; } bool Muted { get; set; } }

/// <summary>
/// Entscheidet, was die Stumm-Taste tut: Ton und alle Mikrofone aus, beim nächsten Druck wieder an.
/// Mikrofone, die schon vorher stumm waren, bleiben es. Die Liste überlebt einen Neustart.
/// </summary>
sealed class MuteLogic(string file)
{
    readonly HashSet<string> _ours = File.Exists(file) ? [.. File.ReadAllLines(file).Where(l => l != "")] : [];
    HashSet<string>? _known;

    void Save() { if (_ours.Count == 0) File.Delete(file); else File.WriteAllLines(file, _ours); }

    /// <summary>true: ein Mikrofon ist offen, false: alle stumm, null: keins da.</summary>
    public static bool? Open(IReadOnlyList<IMic> mics) => mics.Count == 0 ? null : mics.Any(m => !m.Muted);

    /// <summary>Drückt die Taste und liefert, ob der Ton danach stumm ist.</summary>
    public bool Toggle(bool outMuted, IReadOnlyList<IMic> mics)
    {
        if (outMuted && Open(mics) != true)
        {
            foreach (var m in mics) if (_ours.Count == 0 || _ours.Contains(m.Id)) m.Muted = false;
            _ours.Clear(); Save();
            return false;
        }
        foreach (var m in mics) Off(m);
        Save();
        return true;
    }

    /// <summary>Nur die Mikrofone, der Ton bleibt, wie er ist.</summary>
    public void ToggleMics(IReadOnlyList<IMic> mics)
    {
        if (Open(mics) == true) foreach (var m in mics) Off(m);
        else { foreach (var m in mics) if (_ours.Count == 0 || _ours.Contains(m.Id)) m.Muted = false; _ours.Clear(); }
        Save();
    }

    void Off(IMic m) { if (!m.Muted) { m.Muted = true; _ours.Add(m.Id); } }

    /// <summary>Wird ein neues Mikrofon angesteckt, während alles aus ist, geht es auch gleich aus.</summary>
    public void Watch(IReadOnlyList<IMic> mics)
    {
        if (_known != null && _ours.Count > 0)
        {
            int n = _ours.Count;
            foreach (var m in mics) if (!_known.Contains(m.Id)) Off(m);
            if (_ours.Count != n) Save();
        }
        _known = [.. mics.Select(m => m.Id)];
    }
}
