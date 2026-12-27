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

    void Loop()
    {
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
                Thread.Sleep(70);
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
record DevReply(Dev[] @out, Dev[] mic, bool cable, bool board, int boardvol);
record Clip(string k, string n);

/// <summary>Ausgabegeräte, Mikrofone und das Soundboard.</summary>
sealed class SoundDesk : IDisposable
{
    sealed class State { public bool board { get; set; } public string mic { get; set; } = ""; public string output { get; set; } = ""; public int vol { get; set; } = 80; }
    readonly string _file = Path.Combine(Program.DataDir, "soundboard.json");
    readonly State _s; readonly object _gate = new();
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PC-Anzeige Geräusche");

    public SoundDesk()
    {
        State? s = null;
        try { if (File.Exists(_file)) s = JsonSerializer.Deserialize<State>(File.ReadAllText(_file)); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Soundboard: " + e.Message); }
        _s = s ?? new State();
    }
    void Save() { try { File.WriteAllText(_file, JsonSerializer.Serialize(_s)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("Soundboard: " + e.Message); } }

    // „CABLE Input“ ist der Lautsprecher vom Treiber, „CABLE Output“ das Mikrofon, das Discord hört.
    static bool Cable(MMDevice d) => d.FriendlyName.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase);
    static string Name(MMDevice d) { if (Cable(d)) return "Mikrofon mit Soundboard"; string n = d.FriendlyName; int i = n.LastIndexOf(" (", StringComparison.Ordinal); return i > 3 ? n[..i] + ", " + n[(i + 2)..].TrimEnd(')') : n; }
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
                string? src = Route && mics.Any(Cable) ? Source(en, mics)?.ID : m;
                return new DevReply(outs.Where(d => !Cable(d)).Select(d => new Dev(AppInfo.KeyOf(d.ID), Name(d), d.ID == o, 0)).ToArray(),
                    mics.Where(d => !Cable(d)).Select(d => new Dev(AppInfo.KeyOf(d.ID), Name(d), d.ID == src, (int)Math.Round(d.AudioEndpointVolume.MasterVolumeLevelScalar * 100))).ToArray(), mics.Any(Cable), _s.board, _s.vol);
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
                if (l.Count < 2) return "Es gibt nur ein Ausgabegerät.";
                var next = l[(l.FindIndex(d => d.ID == now) + 1) % l.Count]; SetDefault(next.ID); _s.output = next.ID; Save(); return "Ton kommt jetzt aus: " + Name(next);
            }
            finally { foreach (var d in all) d.Dispose(); }
        }
    }
    public void UseMic(string key) => Pick(DataFlow.Capture, key, d => { _s.mic = d.ID; Save(); if (Route) Restart(); else SetDefault(d.ID); });
    public void MicVolume(string key, int v) => Pick(DataFlow.Capture, key, d => d.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(v, 0, 100) / 100f);
    void Pick(DataFlow f, string key, Action<MMDevice> act)
    {
        lock (_gate) { using var en = new MMDeviceEnumerator(); var all = All(en, f); try { if (all.FirstOrDefault(d => AppInfo.KeyOf(d.ID) == key) is { } hit) act(hit); } finally { foreach (var d in all) d.Dispose(); } }
    }

    MMDevice? Source(MMDeviceEnumerator en, List<MMDevice> mics)
    {
        string? def = Default(en, DataFlow.Capture); var real = mics.Where(d => !Cable(d)).ToList();
        return real.FirstOrDefault(d => d.ID == _s.mic) ?? real.FirstOrDefault(d => d.ID == def) ?? real.FirstOrDefault();
    }

    /* Durchleitung: echtes Mikrofon -> Treiber. Discord hört dann Stimme und Geräusche aus einem Gerät. */
    // Der Verzerrer ist nach jedem Start aus. Sonst redet man irgendwann als Monster mit der Oma.
    volatile Voice? _voice; int _kind, _rate = 48000; volatile bool _heard; bool _float = true;
    bool Route => _s.board || _kind > 0;
    public int VoiceKind => _kind;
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
                if (!cable) return "Dafür braucht der PC den Treiber VB-CABLE. Du findest ihn beim Soundboard unter den Einstellungen.";
                if (!_float) return "Dieses Mikrofon liefert ein Format, das der Verzerrer nicht kann.";
            }
            _kind = kind; _voice = kind > 0 ? new Voice(kind, _rate) : null; _nextTry = 0;
        }
        Watch(); return null;
    }

    float[]? _rec; int _recN; readonly SemaphoreSlim _probing = new(1);
    /// <summary>Nimmt vier Sekunden auf, was beim Treiber ankommt, und spielt es über den Lautsprecher vor.</summary>
    public async Task<string?> Probe(Action<string> say)
    {
        if (_kind == 0) return "Such dir zuerst eine Stimme aus.";
        if (!await _probing.WaitAsync(0)) return null;
        try
        {
            for (int i = 0; i < 30 && _cap == null; i++) await Task.Delay(100);
            if (_cap == null) return "Das Mikrofon läuft gerade nicht.";
            int rate = _rate; var rec = new float[rate * 4]; _recN = 0; _rec = rec; say("Sprich jetzt vier Sekunden lang …");
            for (int i = 0; i < 60 && _recN < rec.Length; i++) await Task.Delay(100);
            _rec = null; int n = Math.Min(_recN, rec.Length);
            if (n < rate || rec.Take(n).Max(Math.Abs) < .004f) return "Ich habe nichts gehört. Ist dein Mikrofon stumm?";
            say("So klingst du gerade.");
            var bytes = MemoryMarshal.AsBytes(rec.AsSpan(0, n)).ToArray();
            using var en = new MMDeviceEnumerator(); using var o = new WasapiOut(en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia), AudioClientShareMode.Shared, true, 80);
            var end = new TaskCompletionSource(); o.PlaybackStopped += (_, _) => end.TrySetResult();
            o.Init(new RawSourceWaveStream(new MemoryStream(bytes), WaveFormat.CreateIeeeFloatWaveFormat(rate, 1)).ToSampleProvider().ToStereo()); o.Play();
            await Task.WhenAny(end.Task, Task.Delay(6000)); return null;
        }
        catch (Exception e) { Log.Write("Probehören: " + e.Message); return "Das Probehören hat nicht geklappt."; }
        finally { _rec = null; _probing.Release(); }
    }

    WasapiCapture? _cap; WasapiOut? _through; string _capId = "", _why = "kein Treiber"; long _nextTry, _listenUntil; float _peak;

    /// <summary>Nimmt gerade ein Programm vom Treiber auf? Nur dann muss die Stimme dort ankommen, sonst bleibt das Mikrofon frei.</summary>
    static bool Listened(MMDevice cable)
    {
        var all = cable.AudioSessionManager.Sessions; bool hit = false;
        for (int i = 0; i < all.Count; i++) using (var s = all[i]) hit |= s.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive && s.GetProcessID != Environment.ProcessId;
        return hit;
    }

    /// <summary>Für die Messwerte: Läuft die Stimme durch, und war etwas zu hören?</summary>
    public string Describe() { string s = $"{_why}, Stimme {Voice.Names[_kind]}, Soundboard {(_s.board ? "an" : "aus")}, lautester Pegel {_peak * 100:0} %"; _peak = 0; return s; }

    // Klappt das Umstellen nicht, soll die Stimme trotzdem durchlaufen.
    string _lastBad = "";
    void TryDefault(string id) { try { SetDefault(id); } catch (Exception e) when (e is COMException or InvalidCastException) { if (e.Message != _lastBad) Log.Write("Standardgerät: " + e.Message); _lastBad = e.Message; } }

    /// <summary>Etwa jede Sekunde aufrufen: hält die Durchleitung am Laufen und die Standardgeräte richtig.</summary>
    public void Watch()
    {
        lock (_gate)
        {
            if (Environment.TickCount64 < _nextTry) return;
            _nextTry = Environment.TickCount64 + 1500;
            using var en = new MMDeviceEnumerator(); var outs = All(en, DataFlow.Render); var mics = All(en, DataFlow.Capture);
            try
            {
                var cable = outs.FirstOrDefault(Cable); var cmic = mics.FirstOrDefault(Cable);
                if (cable == null || cmic == null) { Stop(); _why = "kein Treiber"; return; }
                // Die Installation vom Treiber macht ihn gern zum Lautsprecher. Dann wäre der PC plötzlich still.
                if (Default(en, DataFlow.Render) == cable.ID && (outs.FirstOrDefault(d => d.ID == _s.output) ?? outs.FirstOrDefault(d => !Cable(d))) is { } speaker) TryDefault(speaker.ID);
                var src = Source(en, mics); string? def = Default(en, DataFlow.Capture);
                if (src == null) { Stop(); _why = "kein Mikrofon"; return; }
                if (def != (Route ? cmic.ID : src.ID)) { if (Route || def == cmic.ID) TryDefault(Route ? cmic.ID : src.ID); }
                // Wer den Treiber fest als Mikrofon gewählt hat, soll auch ohne Soundboard zu hören sein.
                bool heard; try { heard = Listened(cmic); } catch (Exception e) when (e is COMException or NotImplementedException or InvalidCastException) { heard = true; }
                _heard = heard; if (heard) _listenUntil = Environment.TickCount64 + 10_000;
                if (!Route && Environment.TickCount64 > _listenUntil) { Stop(); _why = "niemand hört über den Treiber zu"; return; }
                _why = "Stimme läuft durch";
                if (_cap != null && _capId == src.ID && _through?.PlaybackState == PlaybackState.Playing) return;
                Stop(); StartThrough(src.ID, cable.ID);
            }
            catch (Exception e) { Log.Write("Soundboard: " + e.Message); Stop(); _nextTry = Environment.TickCount64 + 15_000; }
            finally { foreach (var d in outs.Concat(mics)) d.Dispose(); }
        }
    }

    void StartThrough(string mic, string cable)
    {
        var en = new MMDeviceEnumerator();
        _cap = new WasapiCapture(en.GetDevice(mic), true, 20); _capId = mic;
        var buf = new BufferedWaveProvider(_cap.WaveFormat) { BufferDuration = TimeSpan.FromMilliseconds(600), DiscardOnBufferOverflow = true };
        // Zwei Geräte haben nie ganz genau dieselbe Uhr. Staut sich Ton an, lieber kurz verwerfen als immer später werden.
        bool isFloat = _cap.WaveFormat.BitsPerSample == 32; int ch = _cap.WaveFormat.Channels; _float = isFloat; _rate = _cap.WaveFormat.SampleRate;
        _voice = isFloat && _kind > 0 ? new Voice(_kind, _rate) : null;
        _cap.DataAvailable += (_, e) =>
        {
            if (isFloat)
            {
                var s = MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
                foreach (float v in s) _peak = Math.Max(_peak, Math.Abs(v));
                _voice?.Process(s, ch);
                if (_rec is { } r) for (int i = 0; i + ch <= s.Length && _recN < r.Length; i += ch) r[_recN++] = s[i];
            }
            if (buf.BufferedDuration.TotalMilliseconds > 180) buf.ClearBuffer(); buf.AddSamples(e.Buffer, 0, e.BytesRecorded);
        };
        _through = new WasapiOut(en.GetDevice(cable), AudioClientShareMode.Shared, true, 30);
        _through.Init(buf); _cap.StartRecording(); _through.Play();
        Log.Write($"Soundboard: Mikrofon wird durchgeleitet, {_cap.WaveFormat}");
    }

    void Stop()
    {
        if (_cap == null && _through == null) return;
        try { _cap?.StopRecording(); _cap?.Dispose(); _through?.Dispose(); } catch (Exception e) { Log.Write("Soundboard beenden: " + e.Message); }
        _cap = null; _through = null;
    }
    void Restart() { Stop(); _nextTry = 0; }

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
        if (f == null) return "Die Datei gibt es nicht mehr.";
        try
        {
            using var en = new MMDeviceEnumerator(); var ids = new List<string>();
            if (Default(en, DataFlow.Render) is { } speaker) ids.Add(speaker);
            bool board; lock (_gate) board = _s.board;
            if (board) { var outs = All(en, DataFlow.Render); if (outs.FirstOrDefault(Cable)?.ID is { } c && !ids.Contains(c)) ids.Add(c); foreach (var d in outs) d.Dispose(); }
            foreach (string id in ids) Start(f, new MMDeviceEnumerator().GetDevice(id));
            return null;
        }
        catch (Exception e) { Log.Write("Geräusch " + Path.GetFileName(f) + ": " + e.Message); return "Das Geräusch lässt sich nicht abspielen."; }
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
    public async Task<string> InstallCable()
    {
        lock (_gate) { using var en = new MMDeviceEnumerator(); var l = All(en, DataFlow.Capture); bool has = l.Any(Cable); foreach (var d in l) d.Dispose(); if (has) return "Der Treiber ist schon da."; if (Default(en, DataFlow.Render) is { } o) { _s.output = o; Save(); } if (_s.mic == "" && Default(en, DataFlow.Capture) is { } m) { _s.mic = m; Save(); } }
        try
        {
            // Unter „Programme“ darf niemand ohne Administratorrechte die Dateien vor dem Start austauschen.
            string dir = Path.Combine(Program.InstallDir, "vbcable"); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) }) { using var zip = new ZipArchive(new MemoryStream(await http.GetByteArrayAsync(CableUrl))); zip.ExtractToDirectory(dir); }
            string exe = Directory.GetFiles(dir, "VBCABLE_Setup_x64.exe", SearchOption.AllDirectories).First();
            if (!Signature.Valid(exe)) { Log.Write("VB-CABLE: Signatur ungültig"); return "Die Datei vom Hersteller ist nicht gültig unterschrieben. Ich starte sie lieber nicht."; }
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe)! })?.Dispose();
            return "Klick am PC auf „Install Driver“ und starte ihn danach neu.";
        }
        catch (Exception e) { Log.Write("VB-CABLE: " + e); return "Der Treiber ließ sich nicht laden."; }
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
