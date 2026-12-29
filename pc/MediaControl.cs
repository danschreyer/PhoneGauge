using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using NAudio.CoreAudioApi;
using Windows.Media.Control;

namespace A5Monitor;

/// <summary>Musik über die Mediensteuerung von Windows, Lautstärke über das aktuelle Standard-Ausgabegerät.</summary>
sealed class MediaControl
{
    GlobalSystemMediaTransportControlsSessionManager? _mgr;
    string _artKey = "";
    bool _failed;
    public string Art { get; private set; } = "";
    public int ArtVersion { get; private set; }

    static readonly string PauseFile = Path.Combine(Program.DataDir, "pause-bei-videos.txt");
    bool _pause = File.Exists(PauseFile);
    readonly AutoPause _auto = new();
    public bool PauseForVideos
    {
        get => _pause;
        set { if (_pause == value) return; _pause = value; try { if (value) File.WriteAllText(PauseFile, "an"); else File.Delete(PauseFile); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Write("Pause bei Videos: " + e.Message); } }
    }

    async Task WatchVideos()
    {
        if (!_pause || _mgr == null || Elsewhere) return;
        static bool On(GlobalSystemMediaTransportControlsSession s) => s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var all = _mgr.GetSessions(); var music = all.FirstOrDefault(IsSpotify);
        if (music == null) return;
        if (_auto.Tick(On(music), all.Any(s => !IsSpotify(s) && On(s))) is { } play) { if (play) await music.TryPlayAsync(); else await music.TryPauseAsync(); }
    }
    static bool IsSpotify(GlobalSystemMediaTransportControlsSession s) => s.SourceAppUserModelId.Contains("spotify", StringComparison.OrdinalIgnoreCase);

    async Task<GlobalSystemMediaTransportControlsSession?> Session()
    {
        _mgr ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        return _mgr.GetSessions().FirstOrDefault(s => s.SourceAppUserModelId.Contains("spotify", StringComparison.OrdinalIgnoreCase)) ?? _mgr.GetCurrentSession();
    }

    public async Task<Media?> Read()
    {
        try
        {
            var s = await Session(); await WatchVideos();
            if (s == null) { SetArt("", ""); return null; }
            var p = await s.TryGetMediaPropertiesAsync();
            if (string.IsNullOrEmpty(p?.Title)) { SetArt("", ""); return null; }
            string key = p.Title + "\n" + p.Artist + "\n" + p.AlbumTitle;
            if (!Elsewhere && (key != _artKey || Art == "" && p.Thumbnail != null)) SetArt(key, p.Thumbnail == null ? "" : await Thumb(p.Thumbnail));
            var info = s.GetPlaybackInfo(); var at = Position(s);
            return new Media(p.Title, p.Artist ?? "", info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                p.AlbumTitle ?? "", at?.pos, at?.dur, at != null && info.Controls.IsPlaybackPositionEnabled);
        }
        catch (Exception e)
        {
            // Spotify kann jederzeit mitten in der Abfrage verschwinden.
            if (!_failed) { _failed = true; Log.Write("Musik: " + e.Message); }
            _mgr = null;
            return null;
        }
    }

    /// <summary>Spotify spielt auf einem anderen Gerät. Dann kommen Lied und Bild von dort.</summary>
    public volatile bool Elsewhere;
    public void ArtFromAway(string key, string art) { Elsewhere = true; Put("away " + key, art); }
    void SetArt(string key, string art) { if (!Elsewhere) Put(key, art); }
    void Put(string key, string art) { _artKey = key; if (art != Art) { Art = art; ArtVersion++; } }

    static async Task<string> Thumb(Windows.Storage.Streams.IRandomAccessStreamReference r)
    {
        try
        {
            using var ras = await r.OpenReadAsync();
            using var img = Image.FromStream(ras.AsStreamForRead());
            using var small = new Bitmap(480, 480);
            using (var g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int e = Math.Min(img.Width, img.Height);
                g.DrawImage(img, new Rectangle(0, 0, 480, 480), new Rectangle((img.Width - e) / 2, (img.Height - e) / 2, e, e), GraphicsUnit.Pixel);
            }
            using var ms = new MemoryStream();
            small.Save(ms, ImageFormat.Jpeg);
            return Convert.ToBase64String(ms.ToArray());
        }
        catch (Exception e) { Log.Write("Albumbild: " + e.Message); return ""; }
    }

    sealed class Output(MMDevice d) : IOutput
    {
        readonly AudioEndpointVolume _v = d.AudioEndpointVolume;
        public string Id => d.ID;
        public float MaxDb => _v.VolumeRange.MaxDecibels;
        public float Db { get => _v.MasterVolumeLevel; set => _v.MasterVolumeLevel = Math.Clamp(value, _v.VolumeRange.MinDecibels, _v.VolumeRange.MaxDecibels); }
        public float Scalar { get => _v.MasterVolumeLevelScalar; set => _v.MasterVolumeLevelScalar = value; }
        public bool Mute { get => _v.Mute; set => _v.Mute = value; }
    }

    sealed class Sound(AudioSessionControl s, AppInfo app, bool main) : ISound
    {
        public AppInfo App => app;
        public string Key => app.Key;
        public string Instance { get; } = s.GetSessionInstanceIdentifier;
        public bool Main => main;
        public bool On => s.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateActive;
        public float Vol { get => s.SimpleAudioVolume.Volume; set => s.SimpleAudioVolume.Volume = value; }
        public bool Mute { get => s.SimpleAudioVolume.Mute; set => s.SimpleAudioVolume.Mute = value; }
    }

    readonly Mixer _mixer = new(Path.Combine(Program.DataDir, "lautstaerke.json"), FindOutput);
    bool _soundFailed;

    // Nur beim Zurückstellen nach einem Gerätewechsel gebraucht; das Gerät lebt bis zum Aufräumen durch .NET.
    static IOutput? FindOutput(string id)
    {
        try { using var en = new MMDeviceEnumerator(); var d = en.GetDevice(id); return d.State == DeviceState.Active ? new Output(d) : null; }
        catch (Exception) { return null; }
    }

    // Die Kennung der Sitzung enthält die Prozessnummer und ändert sich nie.
    readonly Dictionary<string, string> _names = [];
    string ProcessOf(string session, int pid)
    {
        if (_names.TryGetValue(session, out var hit)) return hit;
        if (_names.Count > 300) _names.Clear();
        using var p = Process.GetProcessById(pid); return _names[session] = p.ProcessName;
    }

    /// <summary>Gibt das Standardgerät und alle Programme mit Ton weiter, auch die auf anderen Geräten.</summary>
    T? Sounds<T>(Func<Output?, List<Sound>, T> f)
    {
        lock (_mixer)
        {
            var devices = new List<MMDevice>(); var sessions = new List<AudioSessionControl>(); var list = new List<Sound>();
            try
            {
                using var en = new MMDeviceEnumerator();
                Output? o = null;
                if (en.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) { var d = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); devices.Add(d); o = new Output(d); }
                foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                {
                    devices.Add(d);
                    var all = d.AudioSessionManager.Sessions;
                    for (int i = 0; i < all.Count; i++)
                        try
                        {
                            var s = all[i]; sessions.Add(s);
                            if (s.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateExpired) continue;
                            string name = "#system"; int pid = (int)s.GetProcessID;
                            if (!s.IsSystemSoundsSession) { if (pid == 0) continue; name = ProcessOf(s.GetSessionInstanceIdentifier, pid); }
                            list.Add(new Sound(s, AppInfo.Get(name, name == "#system" ? 0 : pid), d.ID == o?.Id));
                        }
                        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException) { } // gerade beendet
                }
                return f(o, list);
            }
            catch (Exception e) { if (!_soundFailed) { _soundFailed = true; Log.Write("Ton: " + e); } return default; }
            finally { foreach (var s in sessions) s.Dispose(); foreach (var d in devices) d.Dispose(); }
        }
    }

    // Alle Programme mit Ton durchzugehen ist teuer. Zwischendurch reicht die Gesamtlautstärke.
    Mix? _mix; string _mixDev = ""; long _nextMix, _nextMics; bool? _mics;
    /// <summary>Beim nächsten Lesen alles neu holen, weil gerade etwas verstellt wurde.</summary>
    public void Changed() { _nextMix = 0; _nextMics = 0; }

    /// <param name="busy">Die Tonzentrale ist offen, also jedes Mal alles lesen.</param>
    public (int? vol, bool mute, Mix? mix) ReadSound(bool busy)
    {
        if (!busy && _mix != null && Environment.TickCount64 < Volatile.Read(ref _nextMix))
            lock (_mixer)
                try
                {
                    using var en = new MMDeviceEnumerator();
                    if (en.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
                    {
                        using var d = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                        if (d.ID == _mixDev) { var o = new Output(d); return ((int)Math.Round(_mixer.Master(o) * 100), o.Mute, _mix); }
                    }
                }
                catch (System.Runtime.InteropServices.COMException) { }
        Volatile.Write(ref _nextMix, Environment.TickCount64 + 2_900);
        var all = ReadAll(); _mix = all.mix; return all;
    }

    (int? vol, bool mute, Mix? mix) ReadAll() => Sounds<(int?, bool, Mix?)>((o, all) =>
    {
        _mixDev = o?.Id ?? "";
        _mixer.Sync(o, all);
        int max = o == null ? 100 : (int)Math.Floor(_mixer.Limit(o) * 100 + .5);
        var apps = all.GroupBy(s => s.Key).Select(g =>
        {
            var a = g.OrderByDescending(s => s.Main).ThenByDescending(s => s.On).First();
            return new AppVol(a.Key, a.App.Title, (int)Math.Round(_mixer.Shown(a) * 100), g.All(s => s.Mute), g.Any(s => s.On), a.Main ? max : 100);
        }).OrderBy(a => a.k == AppInfo.KeyOf("#system")).ThenBy(a => a.n, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return (o == null ? null : (int)Math.Round(_mixer.Master(o) * 100), o?.Mute ?? false, new Mix(max, apps));
    });

    /// <summary>Beim Beenden alles auf das zurückstellen, was Windows allein kann.</summary>
    public void ReleaseSound() => Sounds((o, all) => { _mixer.Sync(o, all); _mixer.Release(o, all); return 0; });

    sealed class Mic(MMDevice d) : IMic { public string Id => d.ID; public bool Muted { get => d.AudioEndpointVolume.Mute; set => d.AudioEndpointVolume.Mute = value; } }
    readonly MuteLogic _mute = new(Path.Combine(Program.DataDir, "stumme-mikrofone.txt"));

    /// <summary>Alle angeschlossenen Mikrofone, denn Discord und Spiele nehmen nicht immer das Standardgerät.</summary>
    T? Mics<T>(Func<List<IMic>, T> f)
    {
        lock (_mute)
        {
            var devices = new List<MMDevice>();
            try
            {
                using var en = new MMDeviceEnumerator();
                devices.AddRange(en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active));
                return f(devices.Select(d => (IMic)new Mic(d)).ToList());
            }
            catch (Exception e) { if (!_micFailed) { _micFailed = true; Log.Write("Mikrofon: " + e.Message); } return default; }
            finally { foreach (var d in devices) d.Dispose(); }
        }
    }
    bool _micFailed;

    public bool? ReadMics()
    {
        if (Environment.TickCount64 < Volatile.Read(ref _nextMics)) return _mics;
        Volatile.Write(ref _nextMics, Environment.TickCount64 + 2_900);
        return _mics = Mics(m => { _mute.Watch(m); return MuteLogic.Open(m); });
    }

    void ToggleMute() => Mics(m =>
    {
        bool off = _mute.Toggle(Sounds((o, _) => o?.Mute ?? false), m);
        Sounds((o, _) => { if (o != null) o.Mute = off; return 0; });
        return 0;
    });

    void Volume(Func<double, double> to) => Sounds((o, all) => { if (o != null) { _mixer.SetMaster(o, all, to(_mixer.Master(o))); } return 0; });

    public async Task Do(string line)
    {
        var c = line.Split(' '); string cmd = c[0]; int n = c.Length > 1 && int.TryParse(c[^1], out int x) ? x : 0;
        switch (cmd)
        {
            case "mute": ToggleMute(); return;
            case "mic": Mics(m => { _mute.ToggleMics(m); return 0; }); return;
            case "out": Sounds((o, _) => { if (o != null) o.Mute = !o.Mute; return 0; }); return;
            case "vol": Volume(_ => n / 100d); return;
            case "step": Volume(v => (Math.Round(v * 100) + n) / 100); return;
            case "app": Sounds((o, all) => { _mixer.SetApp(o, all, c[1], n / 100d); return 0; }); return;
            case "appmute": Sounds((_, all) => { var mine = all.Where(s => s.Key == c[1]).ToList(); bool off = !mine.All(s => s.Mute); foreach (var s in mine) s.Mute = off; return 0; }); return;
            case "spotify": Open("spotify:"); return;
            case "discord": Open("discord:"); return;
        }
        try
        {
            var s = await Session();
            if (s == null) { if (cmd == "play") Open("spotify:"); return; }
            if (cmd == "play") await s.TryTogglePlayPauseAsync();
            else if (cmd == "next") await s.TrySkipNextAsync();
            else if (cmd == "prev") await s.TrySkipPreviousAsync();
            else if (cmd == "seek") await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(n).Ticks);
            else if (cmd == "jump" && Position(s) is { } p) await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(Math.Clamp(p.pos + n, 0, p.dur)).Ticks);
        }
        catch (Exception e) { Log.Write("Musiktaste: " + e.Message); _mgr = null; }
    }

    // Über den Explorer gestartet läuft das Programm ohne Administratorrechte.
    static void Open(string link) { try { Process.Start("explorer.exe", link)?.Dispose(); } catch (Exception e) { Log.Write(link + " " + e.Message); } }

    /// <summary>Das Programm meldet die Stelle im Lied nur ab und zu, dazwischen läuft die Uhr weiter.</summary>
    static (double pos, double dur)? Position(GlobalSystemMediaTransportControlsSession s)
    {
        var t = s.GetTimelineProperties();
        double dur = (t.EndTime - t.StartTime).TotalSeconds;
        if (dur is < 1 or > 86_400) return null;
        double pos = (t.Position - t.StartTime).TotalSeconds;
        if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing && t.LastUpdatedTime.Year > 2000) pos += (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds;
        return (Math.Round(Math.Clamp(pos, 0, dur), 1), Math.Round(dur, 1));
    }
}
