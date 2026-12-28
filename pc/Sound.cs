using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;
using NAudio.CoreAudioApi;
using NAudio.Dsp;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace A5Monitor;

/// <summary>Rechnet Ton in Balken um: 16 Tonhöhen von tief bis hoch, je 0 bis 100.</summary>
sealed class Bars
{
    public const int Count = 16; const int M = 10, N = 1 << M;
    readonly float[] _ring = new float[N]; int _pos; double _loud = .02;
    readonly object _gate = new();
    public void Add(float mono) { lock (_gate) { _ring[_pos] = mono; _pos = (_pos + 1) % N; } }
    public void Clear() { lock (_gate) Array.Clear(_ring); }
    public int[] Read(int rate)
    {
        var c = new Complex[N];
        lock (_gate) for (int i = 0; i < N; i++) c[i].X = _ring[(_pos + i) % N] * (float)FastFourierTransform.HannWindow(i, N);
        FastFourierTransform.FFT(true, M, c);
        var v = new double[Count]; double top = 0;
        for (int b = 0; b < Count; b++)
        {
            // Jeder Balken umfasst ein gleich großes Stück Tonleiter zwischen 45 Hz und 12 kHz.
            double lo = 45 * Math.Pow(12000 / 45d, b / (double)Count), hi = 45 * Math.Pow(12000 / 45d, (b + 1) / (double)Count);
            int i0 = Math.Max(1, (int)(lo * N / rate)), i1 = Math.Max(i0, Math.Min(N / 2 - 1, (int)(hi * N / rate)));
            for (int i = i0; i <= i1; i++) v[b] = Math.Max(v[b], Math.Sqrt(c[i].X * c[i].X + c[i].Y * c[i].Y));
            v[b] *= 1 + b * .22; top = Math.Max(top, v[b]);
        }
        // Leise Musik soll genauso tanzen wie laute, Stille bleibt still.
        _loud = Math.Max(top, Math.Max(.0008, _loud * .985));
        return v.Select(x => (int)Math.Round(100 * Math.Clamp(1 + Math.Log10(Math.Max(1e-9, x / _loud)) / 1.6, 0, 1))).ToArray();
    }
}

/// <summary>Balken und Pegel fürs Handy. Läuft nur, solange das Handy alle paar Sekunden danach fragt.</summary>
sealed class LiveSound(Action<char, string> reply)
{
    long _until; volatile int _mode; Thread? _t; readonly object _gate = new();

    /// <param name="mode">0: aus, 1: Balken, 2: Balken und Pegel je Anwendung.</param>
    public void Want(int mode)
    {
        lock (_gate)
        {
            _mode = mode; _until = Environment.TickCount64 + 30_000;
            if (mode > 0 && _t == null) { _t = new Thread(Loop) { IsBackground = true, Name = "balken", Priority = ThreadPriority.BelowNormal }; _t.Start(); }
        }
    }

    bool Done() { lock (_gate) { if (_mode > 0 && Environment.TickCount64 < _until) return false; _t = null; return true; } }

    /// <summary>Am Handy ist die Tonzentrale offen.</summary>
    public bool Open => _mode == 2 && Environment.TickCount64 < Interlocked.Read(ref _until);

    void Loop()
    {
        Cost.Thread("balken");
        while (!Done())
            try { Run(); }
            catch (Exception e) { Log.Write("Balken: " + e.Message); Thread.Sleep(3000); }
    }

    void Run()
    {
        using var en = new MMDeviceEnumerator();
        using var dev = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        using var cap = new WasapiLoopbackCapture(dev);
        var bars = new Bars(); long heard = 0; int ch = cap.WaveFormat.Channels, rate = cap.WaveFormat.SampleRate;
        cap.DataAvailable += (_, e) =>
        {
            var f = MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
            for (int i = 0; i + ch <= f.Length; i += ch) bars.Add(ch > 1 ? (f[i] + f[i + 1]) / 2 : f[i]);
            if (f.Length > 0) Interlocked.Exchange(ref heard, Environment.TickCount64);
        };
        cap.StartRecording();
        var meters = new List<(string key, AudioSessionControl s)>(); long nextList = 0, nextDevice = Environment.TickCount64 + 2000; bool still = false; int n = 0;
        try
        {
            while (_mode > 0 && Environment.TickCount64 < Interlocked.Read(ref _until))
            {
                long now = Environment.TickCount64;
                if (now > nextDevice) { nextDevice = now + 2000; using var d = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); if (d.ID != dev.ID) return; }
                // Spielt nichts, schickt Windows gar keinen Ton. Dann einmal Null melden und schweigen.
                bool quiet = now - Interlocked.Read(ref heard) > 300;
                if (quiet) bars.Clear();
                if (!quiet || !still) reply('S', JsonSerializer.Serialize(quiet ? new int[Bars.Count] : bars.Read(rate)));
                still = quiet;
                if (_mode == 2 && n++ % 2 == 0)
                {
                    if (now > nextList) { nextList = now + 2500; List(en, meters); }
                    var l = new Dictionary<string, int>();
                    foreach (var (k, s) in meters) try { l[k] = Math.Max(l.GetValueOrDefault(k), (int)Math.Round(100 * Math.Sqrt(s.AudioMeterInformation.MasterPeakValue))); } catch (COMException) { }
                    reply('L', JsonSerializer.Serialize(l));
                }
                Thread.Sleep(quiet && _mode == 1 ? 250 : 70);
            }
        }
        finally { foreach (var m in meters) m.s.Dispose(); try { cap.StopRecording(); } catch (COMException) { } }
    }

    static void List(MMDeviceEnumerator en, List<(string, AudioSessionControl s)> into)
    {
        foreach (var m in into) m.s.Dispose();
        into.Clear();
        foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            using (d)
            {
                var all = d.AudioSessionManager.Sessions;
                for (int i = 0; i < all.Count; i++)
                    try
                    {
                        var s = all[i];
                        if (s.State != NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive) { s.Dispose(); continue; }
                        string name = "#system"; if (!s.IsSystemSoundsSession) { using var p = Process.GetProcessById((int)s.GetProcessID); name = p.ProcessName; }
                        into.Add((AppInfo.KeyOf(name), s));
                    }
                    catch (Exception e) when (e is ArgumentException or InvalidOperationException or COMException) { }
            }
    }
}

record Dev(string k, string n, bool on, int v);
/// <summary>micmax: So weit geht der Regler vom Mikrofon. Über 100 % geht es nur mit dem Treiber.</summary>
record DevReply(Dev[] @out, Dev[] mic, bool cable, bool board, int boardvol, int micmax = 100);
record Clip(string k, string n);

/// <summary>Ausgabegeräte, Mikrofone und das Soundboard.</summary>
sealed class SoundDesk : IDisposable
{
    sealed class State { /* Mikrofone, die lauter als 100 % oder am Handy sind, in Prozent */ public Dictionary<string, int> gain { get; set; } = []; public bool? self { get; set; } public bool named { get; set; } /* das letzte Mikrofon am PC, falls das A5 weg ist */ public string pc { get; set; } = ""; public bool board { get; set; } public string mic { get; set; } = ""; public string output { get; set; } = ""; public int vol { get; set; } = 80; }
    readonly string _file = Path.Combine(Program.DataDir, "soundboard.json");
    readonly State _s; readonly object _gate = new();
    /// <summary>Ein Ordner, den es schon gibt, bleibt auch nach einem Wechsel der Sprache der richtige.</summary>
    public static string Folder
    {
        get
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), de = Path.Combine(docs, "PC-Anzeige Geräusche"), en = Path.Combine(docs, "PC Display Sounds");
            return Directory.Exists(de) ? de : Directory.Exists(en) ? en : Lang.Code == "de" ? de : en;
        }
    }

    public SoundDesk(PhoneMic phone)
    {
        _phone = phone;
        State? s = null;
        try { if (File.Exists(_file)) s = JsonSerializer.Deserialize<State>(File.ReadAllText(_file)); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Soundboard: " + e.Message); }
        _s = s ?? new State(); _s.gain ??= [];
    }
    void Save() { try { File.WriteAllText(_file, JsonSerializer.Serialize(_s)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("Soundboard: " + e.Message); } }

    // „CABLE Input“ ist der Lautsprecher vom Treiber, „CABLE Output“ das Mikrofon, das Discord hört.
    // Den Namen zu lesen heißt, jedes Mal alle Eigenschaften vom Gerät durchzugehen. Er ändert sich fast nie.
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Names = new();
    static string Full(MMDevice d) => Names.GetOrAdd(d.ID, _ => d.FriendlyName);
    static bool Cable(MMDevice d) => Full(d).Contains("VB-Audio", StringComparison.OrdinalIgnoreCase);
    static string Name(MMDevice d) { if (Cable(d)) return T("Mikrofon mit Soundboard"); string n = Full(d); int i = n.LastIndexOf(" (", StringComparison.Ordinal); return i > 3 ? n[..i] + ", " + n[(i + 2)..].TrimEnd(')') : n; }
    static List<MMDevice> All(MMDeviceEnumerator en, DataFlow f) => [.. en.EnumerateAudioEndPoints(f, DeviceState.Active)];
    static string? Default(MMDeviceEnumerator en, DataFlow f) { if (!en.HasDefaultAudioEndpoint(f, Role.Multimedia)) return null; using var d = en.GetDefaultAudioEndpoint(f, Role.Multimedia); return d.ID; }
    static void SetDefault(string id) { var c = (IPolicyConfig)new PolicyConfigClient(); try { for (int role = 0; role < 3; role++) Marshal.ThrowExceptionForHR(c.SetDefaultEndpoint(id, role)); } finally { Marshal.ReleaseComObject(c); } }

    public DevReply Devices()
    {
        lock (_gate)
        {
            using var en = new MMDeviceEnumerator(); string? o = Default(en, DataFlow.Render), m = Default(en, DataFlow.Capture);
            var outs = All(en, DataFlow.Render); var mics = All(en, DataFlow.Capture);
            try
            {
                bool cable = mics.Any(Cable), phone = UsePhone; string? src = phone ? null : cable && (Route || m == mics.First(Cable).ID) ? Source(en, mics)?.ID : m;
                var list = mics.Where(d => !Cable(d)).Select(d => new Dev(AppInfo.KeyOf(d.ID), Name(d), d.ID == src, Percent(d))).ToList();
                if (_phone.Connected()) list.Add(new Dev(PhoneMic.Key, T("Mikrofon vom Handy"), phone, _s.gain.GetValueOrDefault(PhoneMic.Id, 100)));
                return new DevReply(outs.Where(d => !Cable(d)).Select(d => new Dev(AppInfo.KeyOf(d.ID), Name(d), d.ID == o, 0)).ToArray(),
                    list.ToArray(), cable, _s.board, _s.vol, cable ? 200 : 100);
            }
            finally { foreach (var d in outs.Concat(mics)) d.Dispose(); }
        }
    }

    public void UseOutput(string key) => Pick(DataFlow.Render, key, d => { SetDefault(d.ID); _s.output = d.ID; Save(); });
    /// <summary>Der Reihe nach das nächste Gerät, für eine einzelne Umschalttaste.</summary>
    public string NextOutput()
    {
        lock (_gate)
        {
            using var en = new MMDeviceEnumerator(); string? now = Default(en, DataFlow.Render); var all = All(en, DataFlow.Render);
            try
            {
                var l = all.Where(d => !Cable(d)).OrderBy(d => d.ID, StringComparer.Ordinal).ToList();
                if (l.Count < 2) return T("Es gibt nur ein Ausgabegerät.");
                var next = l[(l.FindIndex(d => d.ID == now) + 1) % l.Count]; SetDefault(next.ID); _s.output = next.ID; Save(); return T("Ton kommt jetzt aus: ") + Name(next);
            }
            finally { foreach (var d in all) d.Dispose(); }
        }
    }
    readonly PhoneMic _phone;
    /// <summary>Das A5 ist ausgesucht und da. Ist es weg, übernimmt das nächste Mikrofon am PC.</summary>
    bool UsePhone => _s.mic == PhoneMic.Id && _phone.Connected();

    /// <summary>Wählt das Mikrofon. Liefert einen Satz, wenn es nicht geht.</summary>
    public string? UseMic(string key)
    {
        if (key == PhoneMic.Key)
            lock (_gate)
            {
                using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); bool cable = l.Any(Cable); foreach (var d in l) d.Dispose();
                if (!cable) return T("Dafür braucht der PC den Treiber VB-CABLE. Du findest ihn beim Soundboard unter den Einstellungen.");
                if (_s.mic != PhoneMic.Id) _s.pc = _s.mic != "" ? _s.mic : Default(en, DataFlow.Capture) ?? ""; _s.mic = PhoneMic.Id; Save(); Restart();
            }
        else Pick(DataFlow.Capture, key, d => { bool was = _s.mic == PhoneMic.Id; _s.mic = d.ID; Save(); if (Route || was) Restart(); if (!Route) SetDefault(d.ID); });
        Watch(); return null;
    }

    int Percent(MMDevice d) { int v = (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevelScalar * 100); return v >= 99 && _s.gain.TryGetValue(d.ID, out int g) ? g : v; }
    /// <summary>Bis 100 % macht es Windows. Darüber verstärkt die Durchleitung zum Treiber.</summary>
    public void MicVolume(string key, int v)
    {
        v = Math.Clamp(v, 0, 200);
        if (key == PhoneMic.Key) lock (_gate) { _s.gain[PhoneMic.Id] = v; Save(); _boost = v / 100f; return; }
        bool was = false, now = false;
        Pick(DataFlow.Capture, key, d =>
        {
            d.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Min(v, 100) / 100f; was = Route;
            if (v > 100) _s.gain[d.ID] = v; else _s.gain.Remove(d.ID);
            if (_s.mic == "") _s.mic = d.ID;
            if (_s.mic == d.ID) _boost = Math.Max(v, 100) / 100f;
            Save(); now = Route; if (was != now) _nextTry = 0;
        });
        if (was != now) Watch();
    }
    volatile float _boost = 1;
    float BoostOf(string id) => id == PhoneMic.Id ? _s.gain.GetValueOrDefault(id, 100) / 100f : Math.Max(100, _s.gain.GetValueOrDefault(id, 100)) / 100f;

    /// <summary>Für das Menü am PC: alle Mikrofone, das benutzte ist angehakt.</summary>
    public Dev[] Mics() => Devices().mic;
    void Pick(DataFlow f, string key, Action<MMDevice> act)
    {
        lock (_gate) { using var en = new MMDeviceEnumerator(); var all = All(en, f); try { if (all.FirstOrDefault(d => AppInfo.KeyOf(d.ID) == key) is { } hit) act(hit); } finally { foreach (var d in all) d.Dispose(); } }
    }

    MMDevice? Source(MMDeviceEnumerator en, List<MMDevice> mics)
    {
        string? def = Default(en, DataFlow.Capture); var real = mics.Where(d => !Cable(d)).OrderBy(d => Full(d).Contains("Steam Streaming", StringComparison.OrdinalIgnoreCase)).ToList();
        string mine = _s.mic == PhoneMic.Id ? _s.pc : _s.mic; return real.FirstOrDefault(d => d.ID == mine) ?? real.FirstOrDefault(d => d.ID == def) ?? real.FirstOrDefault();
    }

    /* Durchleitung: echtes Mikrofon -> Treiber. Discord hört dann Stimme und Geräusche aus einem Gerät. */
    // Der Verzerrer ist nach jedem Start aus. Sonst redet man irgendwann als Monster mit der Oma.
    volatile Voice? _voice; int _kind, _rate = 48000; volatile bool _heard; bool _float = true;
    bool Route => _s.board || _kind > 0 || UsePhone || _s.gain.GetValueOrDefault(_s.mic) > 100 && _s.mic != PhoneMic.Id;
    public int VoiceKind => _kind;
    public bool PhoneRunning => _phoneOn;
    /// <summary>Nimmt gerade ein Programm die durchgeleitete Stimme auf?</summary>
    public bool Heard => _heard;

    /// <summary>Schaltet eine Stimme ein, 0 ist die echte. Liefert einen Satz, wenn es nicht geht.</summary>
    public string? UseVoice(int kind)
    {
        kind = Math.Clamp(kind, 0, Voice.Names.Length - 1);
        lock (_gate)
        {
            if (kind > 0)
            {
                using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); bool cable = l.Any(Cable); if (_s.mic == "" && Source(en, l) is { } m) { _s.mic = m.ID; Save(); } foreach (var d in l) d.Dispose();
                if (!cable) return T("Dafür braucht der PC den Treiber VB-CABLE. Du findest ihn beim Soundboard unter den Einstellungen.");
                if (!_float) return T("Dieses Mikrofon liefert ein Format, das der Verzerrer nicht kann.");
            }
            if (_kind != kind) Log.Write("Stimme: " + Voice.Names[kind]);
            _kind = kind; _voice = kind > 0 ? new Voice(kind, _rate) : null; _nextTry = 0;
        }
        Watch(); return null;
    }

    readonly SemaphoreSlim _probing = new(1);
    /// <summary>
    /// Nimmt vier Sekunden am Ausgang vom Treiber auf, also genau das, was Discord bekommt, und spielt es über den Lautsprecher vor.
    /// Ist die Probe leer, stimmt auf dem Weg davor etwas nicht.
    /// </summary>
    public async Task<string?> Probe(Action<string> say)
    {
        if (!await _probing.WaitAsync(0)) return null;
        try
        {
            // Hört gerade niemand zu, ruht die Durchleitung vielleicht. Für die Probe muss sie laufen.
            _listenUntil = Environment.TickCount64 + 14_000; _nextTry = 0; await Task.Run(Watch);
            for (int i = 0; i < 30 && !Running; i++) await Task.Delay(100);
            if (!Running) return _why == "kein Treiber" ? T("Dafür braucht der PC den Treiber VB-CABLE. Du findest ihn beim Soundboard unter den Einstellungen.") : T("Das Mikrofon läuft gerade nicht.");
            using var en = new MMDeviceEnumerator(); string? from; lock (_gate) from = _cmic?.ID;
            if (from == null) return T("Der Treiber VB-CABLE ist gerade nicht da.");
            await Task.Delay(400);
            using var cap = new WasapiCapture(en.GetDevice(from), true, 50); var got = new MemoryStream(); long need = cap.WaveFormat.AverageBytesPerSecond * 4L; var full = new TaskCompletionSource();
            cap.DataAvailable += (_, e) => { lock (got) { if (got.Length < need) got.Write(e.Buffer, 0, e.BytesRecorded); if (got.Length >= need) full.TrySetResult(); } };
            say(T("Sprich jetzt vier Sekunden lang …")); cap.StartRecording(); await Task.WhenAny(full.Task, Task.Delay(6500)); cap.StopRecording();
            byte[] bytes; lock (got) bytes = got.ToArray();
            float top = 0; if (cap.WaveFormat.BitsPerSample == 32) foreach (float v in MemoryMarshal.Cast<byte, float>(bytes.AsSpan(0, bytes.Length & ~3))) top = Math.Max(top, Math.Abs(v)); else top = bytes.Length > 0 ? 1 : 0;
            Log.Write($"Probe am Ausgang vom Treiber: {bytes.Length / (double)Math.Max(1, cap.WaveFormat.AverageBytesPerSecond):0.0} s, lautester Pegel {top * 100:0} %, {Voice.Names[_kind]}");
            if (top < .004f) return T("Ich habe nichts gehört. Ist dein Mikrofon stumm?");
            say(T("So hören dich die anderen.")); _quiet = true;
            using var o = new WasapiOut(en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia), AudioClientShareMode.Shared, true, 80);
            var end = new TaskCompletionSource(); o.PlaybackStopped += (_, _) => end.TrySetResult();
            o.Init(new RawSourceWaveStream(new MemoryStream(bytes), cap.WaveFormat)); o.Play();
            await Task.WhenAny(end.Task, Task.Delay(6000)); return null;
        }
        catch (Exception e) { Log.Write("Probehören: " + e.Message); return T("Das Probehören hat nicht geklappt."); }
        finally { _quiet = false; _probing.Release(); }
    }

    /* Sich selbst hören: Die verstellte Stimme geht zusätzlich auf den eigenen Kopfhörer, nie in den Treiber. Deshalb gibt es für die Freunde kein Echo. */
    WasapiOut? _self; BufferedWaveProvider? _selfBuf; string _selfId = ""; volatile bool _quiet;
    public bool Self { get; private set; }
    public void HearSelf(bool on) { lock (_gate) { _s.self = on; Save(); _nextTry = 0; } Watch(); }

    /// <summary>Ohne eigene Wahl ist es bei Kopfhörern an. Über Lautsprecher würde das Mikrofon die Stimme gleich wieder aufnehmen und pfeifen.</summary>
    static bool Phones(MMDevice d)
    {
        try { return Convert.ToInt32(d.Properties[PropertyKeys.PKEY_AudioEndpoint_FormFactor].Value) is 3 or 5; }
        catch (Exception e) when (e is COMException or InvalidCastException or NullReferenceException or FormatException or OverflowException or ArgumentException) { return false; }
    }

    void SyncSelf(MMDeviceEnumerator en)
    {
        string? id = null;
        try
        {
            if (en.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
            {
                using var d = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                Self = _s.self ?? Phones(d);
                if (Self && _kind > 0 && Running && !Cable(d)) id = d.ID;
            }
            if (id != null && _self?.PlaybackState == PlaybackState.Playing && _selfId == id) return;
            StopSelf(); if (id == null || _format == null) return;
            var buf = new BufferedWaveProvider(_format) { BufferDuration = TimeSpan.FromMilliseconds(400), DiscardOnBufferOverflow = true };
            _self = new WasapiOut(en.GetDevice(id), AudioClientShareMode.Shared, true, 30); _self.Init(buf); _self.Play(); _selfId = id; _selfBuf = buf;
        }
        catch (Exception e) { Log.Write("Mich hören: " + e.Message); StopSelf(); }
    }
    void StopSelf() { _selfBuf = null; try { _self?.Dispose(); } catch (Exception e) { Log.Write("Mich hören beenden: " + e.Message); } _self = null; }

    WasapiCapture? _cap; bool _phoneOn; WasapiOut? _through; WaveFormat? _format; long _quick, _lastData; bool Running => _cap != null || _phoneOn;
    void Drop() { _cmic?.Dispose(); _cmic = null; }
    string _capId = "", _why = "kein Treiber"; long _nextTry, _listenUntil; float _peak;

    /// <summary>Nimmt gerade ein Programm vom Treiber auf? Nur dann muss die Stimme dort ankommen, sonst bleibt das Mikrofon frei.</summary>
    static int _lastListener; static string _listener = "niemand"; float _outPeak;
    static bool Listened(MMDevice cable)
    {
        cable.AudioSessionManager.RefreshSessions(); var all = cable.AudioSessionManager.Sessions; bool hit = false;
        for (int i = 0; i < all.Count; i++) using (var s = all[i]) hit |= s.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive && s.GetProcessID != Environment.ProcessId && Note((int)s.GetProcessID);
        return hit;
        bool Note(int pid) { if (pid != _lastListener) { _lastListener = pid; try { using var p = Process.GetProcessById(pid); _listener = p.ProcessName; } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { _listener = "Prozess " + pid; } } return true; }
    }

    /// <summary>Für die Messwerte: Läuft die Stimme durch, und war etwas zu hören?</summary>
    public string Describe() { string s = $"{_why}, Stimme {Voice.Names[_kind]}, Soundboard {(_s.board ? "an" : "aus")}, lautester Pegel {_peak * 100:0} %, am Ausgang vom Treiber {_outPeak * 100:0} %, zuletzt zugehört: {_listener}, hört gerade zu: {(_heard ? "ja" : "nein")}, mich hören: {(_self != null ? "an" : "aus")}"; _peak = _outPeak = 0; return s; }

    // Klappt das Umstellen nicht, soll die Stimme trotzdem durchlaufen.
    string _lastBad = "";
    void TryDefault(string id) { try { SetDefault(id); } catch (Exception e) when (e is COMException or InvalidCastException) { if (e.Message != _lastBad) Log.Write("Standardgerät: " + e.Message); _lastBad = e.Message; } }

    MMDevice? _cmic;
    /// <summary>Hört gerade jemand zu? Die billige Frage zwischen zwei gründlichen Runden.</summary>
    bool Changed()
    {
        if (_s.mic == PhoneMic.Id && _phoneOn != UsePhone && Running) return true; // Handy ab- oder wieder angesteckt
        if (_cmic == null) return false;
        try { bool h = Listened(_cmic); if (h == _heard) { if (h) _listenUntil = Environment.TickCount64 + 10_000; return false; } return true; }
        catch (Exception e) when (e is COMException or NotImplementedException or InvalidCastException) { return false; }
    }

    /// <summary>
    /// Der Treiber heißt unter Windows „CABLE Output“. Darunter findet niemand sein Mikrofon, deshalb bekommt er einmal einen verständlichen Namen,
    /// genau wie über „Umbenennen“ in den Toneinstellungen. Wer ihn danach selbst umbenennt, behält seinen Namen.
    /// </summary>
    static readonly string[] MicNames = ["PC-Anzeige Mikrofon", "PC Display Microphone"];
    void Rename(MMDevice d)
    {
        if (_s.named) return;
        _s.named = true; Save(); SetName(d, "CABLE Output", MicNames[Lang.Code == "de" ? 0 : 1]);
    }
    static void SetName(MMDevice d, string from, string to)
    {
        nint text = 0;
        try
        {
            if (!d.FriendlyName.StartsWith(from, StringComparison.OrdinalIgnoreCase)) return;
            text = Marshal.StringToCoTaskMemUni(to); using var en = new MMDeviceEnumerator(); using var w = en.GetDevice(d.ID);
            w.GetPropertyInformation(NAudio.CoreAudioApi.Interfaces.StorageAccessMode.ReadWrite);
            w.Properties.SetValue(new PropertyKey(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 2), new NAudio.CoreAudioApi.Interfaces.PropVariant { vt = (short)VarEnum.VT_LPWSTR, pointerValue = text });
            w.Properties.Commit(); Names.TryRemove(d.ID, out _); Log.Write($"Mikrofon heißt jetzt „{to}“");
        }
        catch (Exception e) { Log.Write("Mikrofon umbenennen: " + e.Message); }
        finally { Marshal.FreeCoTaskMem(text); }
    }
    /// <summary>Beim Entfernen bekommt der Treiber seinen alten Namen zurück.</summary>
    public static void OldName()
    {
        using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture);
        try { if (l.FirstOrDefault(Cable) is { } d) foreach (var n in MicNames) SetName(d, n, "CABLE Output"); } finally { foreach (var d in l) d.Dispose(); }
    }

    /// <summary>Etwa jede Sekunde aufrufen: hält die Durchleitung am Laufen und die Standardgeräte richtig.</summary>
    public void Watch()
    {
        lock (_gate)
        {
            _phone.Watch(); long now = Environment.TickCount64;
            try { if (_cmic != null) _outPeak = Math.Max(_outPeak, _cmic.AudioMeterInformation.MasterPeakValue); } catch (Exception e) when (e is COMException or NotImplementedException or InvalidCastException) { }
            if (now < _nextTry && !(now >= _quick && Changed())) return;
            _quick = 0; _nextTry = now + 4000;
            using var en = new MMDeviceEnumerator(); var outs = All(en, DataFlow.Render); var mics = All(en, DataFlow.Capture);
            try
            {
                var cable = outs.FirstOrDefault(Cable); var cmic = mics.FirstOrDefault(Cable);
                if (cable == null || cmic == null) { Drop(); Stop(); _why = "kein Treiber"; return; }
                // Die Installation vom Treiber macht ihn gern zum Lautsprecher. Dann wäre der PC plötzlich still.
                if (Default(en, DataFlow.Render) == cable.ID && (outs.FirstOrDefault(d => d.ID == _s.output) ?? outs.FirstOrDefault(d => !Cable(d))) is { } speaker) TryDefault(speaker.ID);
                if (_cmic?.ID != cmic.ID) { Drop(); _cmic = en.GetDevice(cmic.ID); Rename(cmic); }
                var src = Source(en, mics); bool phone = UsePhone; string id = phone ? PhoneMic.Id : src?.ID ?? ""; string? def = Default(en, DataFlow.Capture);
                if (id == "") { Stop(); _why = "kein Mikrofon"; return; }
                string want = Route ? cmic.ID : src!.ID; if (def != want && (Route || def == cmic.ID)) TryDefault(want);
                // Wer den Treiber fest als Mikrofon gewählt hat, soll auch ohne Soundboard zu hören sein.
                bool heard; try { heard = Listened(cmic); } catch (Exception e) when (e is COMException or NotImplementedException or InvalidCastException) { heard = true; }
                _heard = heard; if (heard) _listenUntil = Environment.TickCount64 + 10_000;
                if (Environment.TickCount64 > _listenUntil && (phone || !Route)) { Stop(); _why = "niemand hört über den Treiber zu"; return; }
                _why = "Stimme läuft durch";
                // Nach Ruhezustand oder kurzem Abstecken läuft die Aufnahme manchmal scheinbar weiter, liefert aber nichts mehr.
                bool dead = !phone && Environment.TickCount64 - Interlocked.Read(ref _lastData) > 3000;
                if (Running && _capId == id && _through?.PlaybackState == PlaybackState.Playing && !dead) { SyncSelf(en); return; }
                if (Running && dead) Log.Write("Soundboard: Vom Mikrofon kommt nichts mehr, neuer Anlauf");
                Stop(); StartThrough(id, cable.ID); SyncSelf(en);
            }
            catch (Exception e) { Log.Write("Soundboard: " + e.Message); Stop(); _nextTry = Environment.TickCount64 + 15_000; _quick = _nextTry; }
            finally { foreach (var d in outs.Concat(mics)) d.Dispose(); }
        }
    }

    void StartThrough(string mic, string cable)
    {
        var en = new MMDeviceEnumerator(); _capId = mic; _boost = BoostOf(mic); bool phone = mic == PhoneMic.Id;
        WasapiCapture? cap = phone ? null : new WasapiCapture(en.GetDevice(mic), true, 20); _cap = cap;
        var format = cap?.WaveFormat ?? WaveFormat.CreateIeeeFloatWaveFormat(PhoneMic.Rate, 1);
        var buf = new BufferedWaveProvider(format) { BufferDuration = TimeSpan.FromMilliseconds(600), DiscardOnBufferOverflow = true };
        _format = format; Interlocked.Exchange(ref _lastData, Environment.TickCount64); bool isFloat = format.BitsPerSample == 32; int ch = format.Channels; _float = isFloat; _rate = format.SampleRate;
        _voice = isFloat && _kind > 0 ? new Voice(_kind, _rate) : null;
        // Vom Handy kommt der Ton in kleinen Schüben über das Kabel. Ein wenig Vorrat fängt sie ab.
        void Lead() { if (phone) buf.AddSamples(new byte[PhoneMic.Rate / 1000 * 30 * 4], 0, PhoneMic.Rate / 1000 * 30 * 4); }
        void Through(byte[] raw, int n)
        {
            if (isFloat)
            {
                var s = MemoryMarshal.Cast<byte, float>(raw.AsSpan(0, n));
                Gain.Apply(s, _boost);
                float top = _peak; foreach (float v in s) top = Math.Max(top, Math.Abs(v)); _peak = top;
                _voice?.Process(s, ch);
                if (_voice != null && !_quiet && _selfBuf is { } own) { if (own.BufferedDuration.TotalMilliseconds > 140) own.ClearBuffer(); own.AddSamples(raw, 0, n); }
            }
            Interlocked.Exchange(ref _lastData, Environment.TickCount64);
            // Zwei Geräte haben nie ganz genau dieselbe Uhr. Staut sich Ton an, lieber kurz verwerfen als immer später werden.
            if (buf.BufferedDuration.TotalMilliseconds > 180) buf.ClearBuffer();
            if (buf.BufferedBytes == 0) Lead();
            buf.AddSamples(raw, 0, n);
        }
        if (cap != null) cap.DataAvailable += (_, e) => { Cost.Thread("mikrofon"); Through(e.Buffer, e.BytesRecorded); };
        _through = new WasapiOut(en.GetDevice(cable), AudioClientShareMode.Shared, true, 30);
        _through.Init(buf);
        if (cap != null) cap.StartRecording();
        else { byte[] raw = []; _phoneOn = true; _phone.Start((f, n) => { if (raw.Length < n * 4) raw = new byte[n * 4]; Buffer.BlockCopy(f, 0, raw, 0, n * 4); Through(raw, n * 4); }); }
        _through.Play();
        Log.Write($"Soundboard: Mikrofon wird durchgeleitet, {(phone ? "Handy, " : "")}{format}");
    }

    void Stop()
    {
        StopSelf();
        if (!Running && _through == null) return;
        if (_phoneOn) { _phoneOn = false; _phone.Stop(); }
        try { _cap?.StopRecording(); _cap?.Dispose(); _through?.Dispose(); } catch (Exception e) { Log.Write("Soundboard beenden: " + e.Message); }
        _cap = null; _through = null;
    }
    void Restart() { Stop(); _nextTry = 0; _listenUntil = Math.Max(_listenUntil, Environment.TickCount64 + 1500); }

    public void Board(bool on)
    {
        lock (_gate)
        {
            if (on && _s.mic == "") { using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); _s.mic = Source(en, l)?.ID ?? ""; foreach (var d in l) d.Dispose(); }
            _s.board = on; Save(); _nextTry = 0;
        }
        Watch();
    }
    public void BoardVolume(int v) { lock (_gate) { _s.vol = Math.Clamp(v, 0, 100); Save(); lock (_playing) foreach (var p in _playing) p.vol.Volume = _s.vol / 100f; } }

    /* Geräusche */
    static readonly HashSet<string> Types = new(StringComparer.OrdinalIgnoreCase) { ".mp3", ".wav", ".m4a", ".aac", ".wma", ".flac" };
    readonly List<(WasapiOut o, IDisposable r, VolumeSampleProvider vol)> _playing = [];
    static IEnumerable<string> Files() { Directory.CreateDirectory(Folder); return Directory.EnumerateFiles(Folder).Where(f => Types.Contains(Path.GetExtension(f))).OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).Take(60); }
    public static Clip[] Clips() => Files().Select(f => new Clip(AppInfo.KeyOf(Path.GetFileName(f)), Path.GetFileNameWithoutExtension(f))).ToArray();
    public static void OpenFolder() { Directory.CreateDirectory(Folder); Process.Start("explorer.exe", $"\"{Folder}\"")?.Dispose(); }

    public string? Play(string key)
    {
        string? f = Files().FirstOrDefault(x => AppInfo.KeyOf(Path.GetFileName(x)) == key);
        if (f == null) return T("Die Datei gibt es nicht mehr.");
        try
        {
            using var en = new MMDeviceEnumerator(); var ids = new List<string>();
            if (Default(en, DataFlow.Render) is { } speaker) ids.Add(speaker);
            bool board; lock (_gate) board = _s.board;
            if (board) { var outs = All(en, DataFlow.Render); if (outs.FirstOrDefault(Cable)?.ID is { } c && !ids.Contains(c)) ids.Add(c); foreach (var d in outs) d.Dispose(); }
            foreach (string id in ids) Start(f, new MMDeviceEnumerator().GetDevice(id));
            return null;
        }
        catch (Exception e) { Log.Write("Geräusch " + Path.GetFileName(f) + ": " + e.Message); return T("Das Geräusch lässt sich nicht abspielen."); }
    }

    void Start(string file, MMDevice d)
    {
        var r = new MediaFoundationReader(file); var vol = new VolumeSampleProvider(r.ToSampleProvider()) { Volume = _s.vol / 100f };
        var o = new WasapiOut(d, AudioClientShareMode.Shared, true, 80); var me = (o, (IDisposable)r, vol);
        o.PlaybackStopped += (_, _) => { bool mine; lock (_playing) mine = _playing.Remove(me); if (mine) { o.Dispose(); r.Dispose(); } };
        try { o.Init(vol); lock (_playing) _playing.Add(me); o.Play(); } catch { lock (_playing) _playing.Remove(me); o.Dispose(); r.Dispose(); throw; }
    }
    public void Silence() { (WasapiOut o, IDisposable, VolumeSampleProvider)[] all; lock (_playing) all = [.. _playing]; foreach (var p in all) p.o.Stop(); }

    /* Treiber VB-CABLE: direkt vom Hersteller, Donationware, https://vb-audio.com/Cable/ */
    const string CableUrl = "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip";
    /// <summary>Gibt es den Treiber schon?</summary>
    public static bool HasCable() { try { using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); bool has = l.Any(Cable); foreach (var d in l) d.Dispose(); return has; } catch (Exception e) { Log.Write("VB-CABLE: " + e.Message); return false; } }
    public async Task<string> InstallCable()
    {
        lock (_gate) { using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); bool has = l.Any(Cable); foreach (var d in l) d.Dispose(); if (has) return T("Der Treiber ist schon da."); if (Default(en, DataFlow.Render) is { } o) { _s.output = o; Save(); } if (_s.mic == "" && Default(en, DataFlow.Capture) is { } m) { _s.mic = m; Save(); } }
        try
        {
            // Unter „Programme“ darf niemand ohne Administratorrechte die Dateien vor dem Start austauschen.
            string dir = Path.Combine(Program.InstallDir, "vbcable"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) }) { using var zip = new ZipArchive(new MemoryStream(await http.GetByteArrayAsync(CableUrl))); zip.ExtractToDirectory(dir); }
            string exe = Directory.GetFiles(dir, "VBCABLE_Setup_x64.exe", SearchOption.AllDirectories).First();
            if (!Signature.Valid(exe)) { Log.Write("VB-CABLE: Signatur ungültig"); return T("Die Datei vom Hersteller ist nicht gültig unterschrieben. Ich starte sie lieber nicht."); }
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe)! })?.Dispose();
            return T("Klick am PC auf „Install Driver“ und starte ihn danach neu.");
        }
        catch (Exception e) { Log.Write("VB-CABLE: " + e); return T("Der Treiber ließ sich nicht laden."); }
    }

    /// <summary>Ohne dieses Programm ist das Mikrofon vom Treiber stumm, deshalb gilt danach wieder das echte.</summary>
    public void Dispose()
    {
        Silence();
        lock (_gate)
        {
            Stop();
            try { using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); if (l.Any(d => Cable(d) && d.ID == Default(en, DataFlow.Capture)) && Source(en, l) is { } src) SetDefault(src.ID); foreach (var d in l) d.Dispose(); }
            catch (Exception e) { Log.Write("Soundboard beenden: " + e.Message); }
        }
    }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfigClient { }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig
    {
        // Nur SetDefaultEndpoint wird benutzt. Die zehn Plätze davor müssen in der Tabelle stehen bleiben.
        void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void A10();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }
}

/// <summary>Prüft die Unterschrift einer Programmdatei so wie Windows selbst.</summary>
static class Signature
{
    public static bool Valid(string file)
    {
        nint path = Marshal.StringToHGlobalUni(file), info = Marshal.AllocHGlobal(Marshal.SizeOf<FILEINFO>());
        try
        {
            Marshal.StructureToPtr(new FILEINFO { size = (uint)Marshal.SizeOf<FILEINFO>(), path = path }, info, false);
            var d = new DATA { size = (uint)Marshal.SizeOf<DATA>(), ui = 2, choice = 1, info = info }; var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            return WinVerifyTrust(-1, ref action, ref d) == 0;
        }
        finally { Marshal.FreeHGlobal(info); Marshal.FreeHGlobal(path); }
    }
    [StructLayout(LayoutKind.Sequential)] struct FILEINFO { public uint size; public nint path, file, subject; }
    [StructLayout(LayoutKind.Sequential)] struct DATA { public uint size; public nint policy, sip; public uint ui, revocation, choice; public nint info; public uint state; public nint stateData, url; public uint flags, context; public nint settings; }
    [DllImport("wintrust")] static extern int WinVerifyTrust(nint hwnd, ref Guid action, ref DATA data);
}
