using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;

namespace A5Monitor;

sealed class TrayContext : ApplicationContext
{
    readonly NotifyIcon _icon;
    readonly ToolStripMenuItem _status = new(T("Startet …")) { Enabled = false }, _pause = new() { CheckOnClick = true };
    readonly SynchronizationContext _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    readonly MediaControl _media = new();
    readonly FpsMeter _fps = new();
    readonly Diary _diary = new(Path.Combine(Program.DataDir, "tagebuch.json"));
    readonly PhoneServer _server;
    readonly LiveSound _live;
    readonly PhoneMic _phoneMic = new();
    readonly SoundDesk _desk;
    readonly Lyrics _lyrics = new();
    readonly Toasts _toasts;
    readonly Home _home = new(Path.Combine(Program.DataDir, "homeassistant.json"));
    volatile LampForm? _lampForm;
    readonly Spotify _spot = new(Path.Combine(Program.DataDir, "spotify.json"));
    volatile SpotForm? _spotForm;
    static readonly HashSet<string> Slow = ["lyrics", "apps", "appicon", "cable", "sound", "sounds", "toasts", "toastclose", "lamps", "lampsoff", "lamp", "lampdim", "lampct", "lampcol", "ha", "hawatch", "hado", "pow", "powsrc", "spot", "spotgo", "spotvol"];
    readonly Phone _phone = new(Path.Combine(Program.InstallDir, "adb.exe"));
    readonly string _token = LoadToken(); readonly WakeRule _rule = new();
    volatile bool _asleep, _paused, _quit, _wantReport;
    readonly AutoResetEvent _tick = new(false);

    public TrayContext()
    {
        _server = new PhoneServer(_token, cmd => _ = Command(cmd));
        _phoneMic.Connected = () => _server.HasClient; _phoneMic.Ask = on => _server.Reply('U', on ? "1" : "0"); _server.OnAudio = _phoneMic.Feed;
        _desk = new SoundDesk(_phoneMic);
        _live = new LiveSound((k, j) => _server.Reply(k, j));
        _home.Listening = () => _server.HasClient; _home.OnValues = j => _server.Reply('W', j);
        _spot.Listening = () => _server.HasClient; _spot.OnList = j => _server.Reply('Q', j); _spot.OnArt = _media.ArtFromAway;
        _toasts = new Toasts((k, j) => _server.Reply(k, j)); _server.OnPhone = () => { _rule.Connected(); _server.Reply('Z', Config.Now.Hello()); _toasts.NewPhone(); _server.Reply('Q', _spot.Last); Greet(); };
        _pause.CheckedChanged += (_, _) => { _paused = _pause.Checked; if (_paused) ScreenOff(); else _rule.Fresh(); };
        _icon = new NotifyIcon { Icon = AppIcon.Create(), Text = T("PC-Anzeige"), ContextMenuStrip = new ContextMenuStrip(), Visible = true };
        Menu();
        SystemEvents.PowerModeChanged += OnPower;
        SystemEvents.SessionEnding += OnEnding;
        Log.Write("Gestartet, Version " + Version);
        _server.Start();
        _fps.Start(Path.Combine(Program.InstallDir, "PresentMon.exe"));
        new Thread(MeasureLoop) { IsBackground = true, Name = "werte" }.Start();
        _ = UpdateLoop(); _ = Task.Run(_spot.Loop);
        new Thread(PhoneLoop) { IsBackground = true, Name = "handy" }.Start();
    }

    /// <summary>Baut das Menü auf, nach einem Wechsel der Sprache noch einmal.</summary>
    void Menu()
    {
        var items = _icon.ContextMenuStrip!.Items; items.Clear(); _pause.Text = T("Anzeige pausieren");
        var mics = new ToolStripMenuItem(T("Mikrofon")); mics.DropDownItems.Add("…");
        // Die Liste entsteht erst beim Aufklappen, dann stimmt sie immer.
        mics.DropDownOpening += (_, _) => FillMics(mics);
        var langs = new ToolStripMenuItem(Code == "en" ? "Language" : T("Sprache") + " (Language)");
        foreach (var (code, name) in Lang.All) langs.DropDownItems.Add(new ToolStripMenuItem(name, null, (_, _) => Speak(code)) { Checked = code == Code });
        items.AddRange([_status, new ToolStripSeparator(), new ToolStripMenuItem(T("Am Handy zeigen"), null, (_, _) => { _pause.Checked = false; _rule.Fresh(); }), _pause, mics, langs,
            new ToolStripMenuItem(T("Home Assistant verbinden …"), null, (_, _) => Lamps()),
            new ToolStripMenuItem(T("Spotify anmelden …"), null, (_, _) => SpotLogin()),
            new ToolStripMenuItem(T("Einrichtung öffnen …"), null, (_, _) => Process.Start(Environment.ProcessPath!, "--setup")),
            new ToolStripSeparator(),
            new ToolStripMenuItem(T("Messwerte als Datei speichern"), null, (_, _) => _wantReport = true),
            new ToolStripMenuItem(T("Protokoll öffnen"), null, (_, _) => Process.Start("explorer.exe", Log.File)),
            new ToolStripMenuItem(T("Entfernen …"), null, (_, _) => { Process.Start(Environment.ProcessPath!, "--uninstall"); }),
            new ToolStripMenuItem(T("Beenden"), null, (_, _) => Quit())]);
    }

    /// <summary>Andere Sprache, am PC und am Handy.</summary>
    void Speak(string code)
    {
        if (code == Code) return;
        Config.Now.lang = code; Config.Now.Save(); Lang.Use(code); AppInfo.Forget();
        _ui.Post(_ => Menu(), null); _server.Reply('Z', Config.Now.Hello());
    }

    /// <summary>Das Fenster läuft in einem eigenen Faden, damit es nie auf die Anzeige wartet und umgekehrt.</summary>
    void SpotLogin()
    {
        if (_spotForm is { IsDisposed: false, IsHandleCreated: true } open) { open.BeginInvoke(() => { open.WindowState = FormWindowState.Normal; open.Activate(); }); return; }
        var t = new Thread(() => { using var f = new SpotForm(_spot); _spotForm = f; Application.Run(f); }) { IsBackground = true, Name = "spotify" };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    void Lamps()
    {
        if (_lampForm is { IsDisposed: false, IsHandleCreated: true } open) { open.BeginInvoke(() => { open.WindowState = FormWindowState.Normal; open.Activate(); }); return; }
        var t = new Thread(() => { using var f = new LampForm(_home); _lampForm = f; Application.Run(f); }) { IsBackground = true, Name = "lampen" };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    void FillMics(ToolStripMenuItem menu)
    {
        menu.DropDownItems.Clear(); Dev[] all;
        try { all = _desk.Mics(); } catch (Exception e) { Log.Write("Mikrofone: " + e.Message); all = []; }
        foreach (var d in all)
            menu.DropDownItems.Add(new ToolStripMenuItem(d.n, null, (_, _) => Task.Run(() =>
            {
                try { if (_desk.UseMic(d.k) is { } no) _icon.ShowBalloonTip(5000, T("PC-Anzeige"), no, ToolTipIcon.Info); SendDevices(); }
                catch (Exception e) { Log.Write("Mikrofon wählen: " + e.Message); }
            })) { Checked = d.on });
        if (all.Length == 0) menu.DropDownItems.Add(new ToolStripMenuItem(T("Keins gefunden")) { Enabled = false });
        if (!all.Any(d => d.k == PhoneMic.Key)) menu.DropDownItems.Add(new ToolStripMenuItem(T("Handy (nicht verbunden)")) { Enabled = false });
    }

    long _granted;
    /// <summary>Android fragt sonst am Handy nach. Über das Kabel lässt sich das Mikrofon ohne Tippen erlauben.</summary>
    void AllowPhoneMic()
    {
        if (Environment.TickCount64 - _granted < 10_000 && _granted != 0) return;
        _granted = Environment.TickCount64;
        if (_phone.Serial == null && _phone.Find() != PhoneState.Ready) return;
        var (code, text) = _phone.Shell(Phone.AllowMic); Log.Write($"Handy: Mikrofon erlauben -> {code} {text}");
        if (code != 0) Say(T("Das Handy lässt sein Mikrofon nicht freigeben.")); else if (_desk.PhoneRunning) _phoneMic.Ask(true);
    }

    static string LoadToken()
    {
        string f = Path.Combine(Program.DataDir, "schluessel.txt");
        if (File.Exists(f) && File.ReadAllText(f).Trim() is { Length: 32 } t && t.All(char.IsAsciiHexDigit)) return t;
        t = PhoneServer.NewToken(); File.WriteAllText(f, t); return t;
    }

    static readonly string Version = Program.Version;
    readonly SemaphoreSlim _one = new(1);

    // Der Reihe nach, sonst überholen sich die Befehle beim schnellen Schieben eines Reglers.
    async Task Command(string cmd)
    {
        // Was ins Internet geht oder lange dauert, soll keine Lautstärke aufhalten.
        if (Slow.Contains(cmd.Split(' ')[0])) { try { await Task.Run(() => More(cmd)); } catch (Exception e) { Failed(cmd, e); } return; }
        await _one.WaitAsync();
        try { if (!await Task.Run(() => Own(cmd)) && !await Task.Run(() => More(cmd)) && !await _spot.Key(cmd)) await Task.Run(() => _media.Do(cmd)); }
        catch (Spotify.Sorry e) { Say(e.Message); }
        catch (Exception e) { Failed(cmd, e); }
        finally { _one.Release(); if (!cmd.StartsWith("viz", StringComparison.Ordinal)) { _media.Changed(); _tick.Set(); } }
    }

    /// <summary>Ein Fehlschlag soll am Handy zu sehen sein, sonst wartet dort eine leere Liste ewig.</summary>
    void Failed(string cmd, Exception e)
    {
        Log.Write($"Befehl {cmd}: {e}");
        switch (cmd.Split(' ')[0])
        {
            case "viz" or "autopause" or "appicon" or "lyrics" or "notify": return;
            case "apps": _server.Reply('A', "[]"); break;
            case "sounds": _server.Reply('G', "[]"); break;
        }
        Say(T("Das hat nicht geklappt."));
    }

    static string Backup => Path.Combine(Program.DataDir, "handy-einstellungen.json");

    bool Own(string line)
    {
        var c = line.Split(' ');
        switch (c[0])
        {
            case "hist": _server.Reply('H', _diary.Json(DateTime.Now)); return true;
            case "kill" or "close": Say(Extras.End(c[1], c[0] == "kill")); return true;
            case "backup":
                try { using var j = JsonDocument.Parse(Convert.FromBase64String(c[1])); File.WriteAllText(Backup, JsonSerializer.Serialize(j.RootElement)); Say(T("Einstellungen sind am PC gesichert.")); }
                catch (Exception e) when (e is FormatException or JsonException or IOException or UnauthorizedAccessException) { Log.Write("Sicherung: " + e.Message); Say(T("Das Sichern hat nicht geklappt.")); }
                return true;
            case "restore":
                try { if (File.Exists(Backup)) { using var j = JsonDocument.Parse(File.ReadAllText(Backup)); _server.Reply('R', JsonSerializer.Serialize(j.RootElement)); } else Say(T("Am PC liegt noch keine Sicherung.")); }
                catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Log.Write("Sicherung: " + e.Message); Say(T("Die Sicherung ist nicht lesbar.")); }
                return true;
        }
        return false;
    }

    /// <summary>Geräte, Soundboard, Songtext und die Tastenseite.</summary>
    async Task<bool> More(string line)
    {
        var c = line.Split(' '); string a = c.Length > 1 ? c[1] : ""; int n = int.TryParse(c[^1], out int x) ? x : 0;
        switch (c[0])
        {
            case "viz": _live.Want(n); return true;
            case "autopause": _media.PauseForVideos = n == 1; return true;
            case "lang": Speak(a); return true;
            case "devices": SendDevices(); return true;
            case "outdev": _desk.UseOutput(a); SendDevices(); return true;
            case "outnext": Say(_desk.NextOutput()); SendDevices(); return true;
            case "micdev": if (_desk.UseMic(a) is { } nope) Say(nope); SendDevices(); return true;
            case "selfhear": _desk.HearSelf(n == 1); _tick.Set(); return true;
            case "micfail": AllowPhoneMic(); return true;
            case "micvol": _desk.MicVolume(a, n); return true;
            case "board": _desk.Board(n == 1); SendDevices(); return true;
            case "voice": if (_desk.UseVoice(n) is { } no) Say(no); _tick.Set(); return true;
            case "voiceflip": if (_desk.UseVoice(_desk.VoiceKind == n ? 0 : n) is { } not) Say(not); _tick.Set(); return true;
            case "voicetest": _ = Task.Run(async () => { if (await _desk.Probe(Say) is { } why) Say(why); }); return true;
            case "soundvol": _desk.BoardVolume(n); return true;
            case "sounds": _server.Reply('G', JsonSerializer.Serialize(SoundDesk.Clips())); return true;
            case "sound": if (_desk.Play(a) is { } bad) Say(bad); return true;
            case "soundstop": _desk.Silence(); return true;
            case "soundfolder": SoundDesk.OpenFolder(); return true;
            case "cable": Say(T("Der Treiber wird geladen …")); Say(await _desk.InstallCable()); return true;
            case "notify": _toasts.Want(n == 1); return true;
            case "toasts": await _toasts.SendAll(); return true;
            case "toastclose": await _toasts.Remove(uint.TryParse(a, out uint id) ? id : 0); await _toasts.SendAll(); return true;
            case "toastopen": if (!await _toasts.Open(uint.TryParse(a, out uint which) ? which : 0)) Say(T("Zu dieser Nachricht lässt sich kein Programm öffnen.")); return true;
            case "bgpick": Wallpaper.Pick(() => _server.Reply('J', Wallpaper.Json(true)), Say); return true;
            case "bgpic": _server.Reply('J', Wallpaper.Json(false)); return true;
            case "updask": _ = LookForUpdate(true); return true;
            case "updauto": Config.Now.upd = n; Config.Now.Save(); Up(_up with { auto = n }); if (n == 1) _ = LookForUpdate(false); return true;
            case "update": _ = Task.Run(GetUpdate); return true;
            case "lampsetup": Lamps(); Say(T("Am PC ist jetzt ein Fenster dafür offen.")); return true;
            case "spotset": SpotLogin(); Say(T("Am PC ist jetzt ein Fenster dafür offen.")); return true;
            case "spot" or "spotgo" or "spotvol": if (await _spot.Do(c) is { } where) Say(where); return true;
            case "lamps": _server.Reply('K', JsonSerializer.Serialize(await _home.List())); return true;
            case "lamp" or "lampdim" or "lampct" or "lampcol" or "lampsoff": if (await _home.Do(c) is { } dark) Say(dark); return true;
            case "ha": _server.Reply('E', JsonSerializer.Serialize(await _home.Everything())); return true;
            case "hawatch": _home.Watch(c[1..]); return true;
            case "hado": if (await _home.Act(c) is { } cant) Say(cant); return true;
            case "powsrc": _server.Reply('F', JsonSerializer.Serialize(await _home.Sources())); return true;
            case "pow": _server.Reply('C', JsonSerializer.Serialize(a == "pc" ? _diary.Power(line[4..], c[4][0], n, DateTime.Now) : await _home.Power(c, DateTime.Now))); return true;
            case "lyrics": if (_lastMedia is { } m) _server.Reply('Y', JsonSerializer.Serialize(await _lyrics.Get(m.title, m.artist, m.album, m.dur))); return true;
            case "apps": _server.Reply('A', JsonSerializer.Serialize(Deck.Apps())); return true;
            case "appicon": if (Deck.Icon(a) is { Length: > 0 } png) _server.Reply('P', a + " " + png); return true;
            case "run": if (Deck.Run(a) is { } gone) Say(gone); return true;
            case "keys": if (!Deck.Press(a)) Say(T("Dieses Tastenkürzel kenne ich nicht.")); return true;
        }
        return false;
    }
    /* ---------- Neue Version ---------- */
    UpState _up = new("none", "", Version, 0, Config.Now.upd); Updater.Found? _found; int _updating; string? _failed = Parts.FailedUpdate();
    readonly bool _wasUpdated = Config.Now.app != "" && Config.Now.app != Version; bool _toldUpdate;
    void Up(UpState s) { _up = s with { ask = false, t = null }; _server.Reply('V', JsonSerializer.Serialize(s)); }

    /// <summary>Was ein frisch verbundenes Handy über Versionen wissen soll.</summary>
    void Greet()
    {
        if (_failed is { } f) { _failed = null; Up(_up with { st = "err", t = T("Version {0} lief hier nicht. Die alte läuft weiter.", f) }); _up = _up with { st = _found == null ? "none" : "new" }; }
        // Erst wenn auch die App am Handy neu ist, ist alles fertig.
        else if (_wasUpdated && !_toldUpdate && Config.Now.app == Version) { _toldUpdate = true; var s = _up; Up(_up with { st = "ok" }); _up = s; if (s.st == "new") _server.Reply('V', JsonSerializer.Serialize(s)); }
        else _server.Reply('V', JsonSerializer.Serialize(_up));
    }

    async Task UpdateLoop()
    {
        await Task.Delay(TimeSpan.FromSeconds(90));
        // Der Vorgang, der diese Version eingerichtet hat, ist jetzt sicher zu Ende.
        try { if (Directory.Exists(Updater.Dir)) Directory.Delete(Updater.Dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        while (!_quit) { if (Config.Now.upd == 1 && !_asleep) await LookForUpdate(false); await Task.Delay(TimeSpan.FromHours(12)); }
    }

    async Task LookForUpdate(bool ask)
    {
        if (_updating == 1) return;
        try { _found = await Updater.Look(System.Version.Parse(Version)); if (_updating == 0) Up(_up with { st = _found == null ? "none" : "new", v = _found?.Name ?? "", ask = ask }); }
        catch (Exception e) { Log.Write("Neue Version: " + e.GetType().Name + " " + e.Message); if (ask) Say(T("GitHub ist gerade nicht erreichbar.")); }
    }

    async Task GetUpdate()
    {
        if (_found is not { } f || Interlocked.Exchange(ref _updating, 1) == 1) return;
        string? why = null;
        try
        {
            Up(_up with { st = "load", p = 0 }); var data = await Updater.Load(f, p => Up(_up with { st = "load", p = p }));
            if (!Updater.Genuine(data)) why = T("Die geladene Datei ist nicht echt und wurde verworfen.");
            else
            {
                Directory.CreateDirectory(Updater.Dir); File.WriteAllBytes(Updater.File, data);
                if (!System.Version.TryParse(FileVersionInfo.GetVersionInfo(Updater.File).FileVersion, out var v) || Updater.Norm(v) != f.Version) why = T("In der Datei steckt eine andere Version, als dransteht.");
            }
            if (why == null)
            {
                Log.Write("Update: " + f.Name + " geladen und geprüft"); Up(_up with { st = "go" }); await Task.Delay(700);
                using var p = Process.Start(new ProcessStartInfo(Updater.File, "--update") { UseShellExecute = false, WorkingDirectory = Program.InstallDir }); _ui.Post(_ => Quit(), null); return;
            }
        }
        catch (Exception e) { Log.Write("Update: " + e); why = T("Die neue Version ließ sich nicht laden. Die alte läuft weiter."); }
        try { File.Delete(Updater.File); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        Log.Write("Update: " + why); Up(_up with { st = "err", p = 0, t = why }); _up = _up with { st = "new" }; _updating = 0; _server.Reply('V', JsonSerializer.Serialize(_up));
    }

    int _appTries; long _appNext;
    /// <summary>Nach einem Update hat das Handy noch die alte App. Die neue kommt über das Kabel darauf, ohne dass dort jemand tippen muss.</summary>
    void RenewApp()
    {
        if (Config.Now.app == Version || _appTries >= 3 || Environment.TickCount64 < _appNext || _phone.Find() != PhoneState.Ready || _phone.InCall()) return;
        bool shown = _server.HasClient; _appNext = Environment.TickCount64 + 60_000; _appTries++;
        var (ok, text) = _phone.Install(Path.Combine(Program.InstallDir, "A5Monitor.apk")); Log.Write("Handy: neue App " + (ok ? "ist drauf" : text));
        if (ok) { Config.Now.app = Version; Config.Now.Save(); if (shown) _rule.Fresh(); } else Say(SetupForm.Why(text));
    }

    void SendDevices() => _server.Reply('O', JsonSerializer.Serialize(_desk.Devices()));
    volatile Media? _lastMedia;

    void Say(string text) => _server.Reply('T', JsonSerializer.Serialize(text));

    // Prozessor und Grafikkarte sind gemessen. Dazu kommen rund 30 W für den Rest und der Verlust im Netzteil.
    static double Watt(Cpu? c, Gpu? g) => Math.Round(((c?.power ?? 0) + (g?.power ?? 0) + 30) / .85);

    void MeasureLoop()
    {
        Cost.Thread("werte"); using var s = new Sensors();
        try { s.Open(); } catch (Exception e) { Log.Write("Sensoren: " + e); }
        Cpu? cpu = null; Gpu? gpu = null; Ram? ram = null; Fan[] fans = []; Disk[] disks = []; Hung[] hung = []; Accu[] bat = []; Extra? extra = null; var net = new Extras(); DateTime lastAdd = default; Top[] top = [], topm = [];
        Fps? fps = null; long nextSensors = 0, nextDisks = 0, nextHung = 0, started = Environment.TickCount64; long nextReport = started + 15_000; string lastError = "", lastExtra = "", lastDesk = "", lastBat = "";
        void Note()
        {
            fps = _fps.Read();
            if (fps != null) { var a = AppInfo.Get(fps.game, fps.pid); fps = fps with { game = a.Title, k = a.Key }; }
            // Die Extras dürfen ausfallen, ohne die Anzeige aufzuhalten.
            try
            {
                var t = DateTime.Now; var front = Deck.Front(); var (dn, up) = net.Net(); int idle = Extras.Idle(); double w = Watt(cpu, gpu);
                if (Environment.TickCount64 >= nextHung) { nextHung = Environment.TickCount64 + 3000; hung = Extras.HungApps(); }
                _diary.Add(t, lastAdd == default ? 0 : (t - lastAdd).TotalSeconds, new Sample(cpu?.load, cpu?.temp, gpu?.load, gpu?.temp, w, dn, up, idle < 300, fps, front)); lastAdd = t;
                extra = new Extra(idle, net.Down, net.Up, net.Ping, w, _diary.Today(t), hung, s.BrowserParts, _diary.Report, front, bat, _desk.VoiceKind, _desk.Heard, _desk.Self, s.Own);
            }
            catch (Exception e) { if (e.Message != lastExtra) Log.Write("Extras: " + e); lastExtra = e.Message; }
        }
        bool alive = false;
        while (!_quit)
        {
            try
            {
                long now = Environment.TickCount64;
                if (_server.HasClient || _wantReport)
                {
                    // Tastendrücke lösen sofort eine neue Anzeige aus, die Sensoren bleiben beim Sekundentakt.
                    if (now >= nextSensors) { Cost.Of("Sensoren", () => { s.Refresh(); cpu = s.ReadCpu(); gpu = s.ReadGpu(); ram = s.ReadRam(); fans = s.ReadFans(); return 0; }); top = Cost.Of("Prozessliste", s.ReadTop); topm = s.TopMemory; nextSensors = now + 900; Cost.Of("Netz und Tagebuch", () => { Note(); return 0; }); }
                    if (now >= nextDisks) { disks = s.ReadDisks(); nextDisks = now + 30_000; try { bat = Battery.Read(); } catch (Exception e) { if (e.Message != lastBat) Log.Write("Akkus: " + e.Message); lastBat = e.Message; } }
                    var (vol, mute, mix) = Cost.Of("Lautstärken", () => _media.ReadSound(_live.Open)); var mic = Cost.Of("Mikrofone", _media.ReadMics);
                    var media = Cost.Of("Musik", () => _media.Read().WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult());
                    // Spielt Spotify auf einem anderen Gerät, zählt, was dort läuft.
                    if (_spot.Away is { } there) media = there; _media.Elsewhere = _spot.Away != null; _lastMedia = media;
                    var t = DateTime.Now;
                    var (hz, shown) = Cost.Of("Bilder", () => (FpsMeter.MonitorHz(), _fps.ReadShown()));
                    string json = new Snapshot(t.ToString("HH:mm"), Lang.Date(t), now / 1000, hz, shown, fps, cpu, gpu, ram, fans, disks, top, topm, vol, mute, mic, mix, media, Version, extra).Json();
                    _server.Send(json, _media.Art, _media.ArtVersion, AppInfo.Icons());
                    if (_wantReport) { _wantReport = false; SaveReport(Report()); }
                    // Jede Minute ablegen, damit sich fehlende Werte ohne Nachfragen klären lassen.
                    if (now > nextReport) { nextReport = now + 60_000; File.WriteAllText(Path.Combine(Program.DataDir, "messwerte.txt"), Report()); }
                    string Report() => $"Eigener Verbrauch: {Environment.WorkingSet / 1048576} MB, {Environment.CpuUsage.TotalTime.TotalSeconds / Math.Max(1, (now - started) / 1000d) / Environment.ProcessorCount * 100:0.00} % CPU" + Environment.NewLine + Cost.Describe() + Environment.NewLine + "Benachrichtigungen: " + _toasts.State + Environment.NewLine + "Mikrofon: " + _desk.Describe() + Environment.NewLine + s.Report() + Environment.NewLine + _fps.Describe() + Environment.NewLine + json;
                }
            }
            catch (Exception e) { if (e.Message != lastError) Log.Write("Messung: " + e); lastError = e.Message; }
            try { Cost.Of("Tongeräte", () => { _desk.Watch(); return 0; }); } catch (Exception e) { if (e.Message != lastDesk) Log.Write("Tongeräte: " + e.Message); lastDesk = e.Message; }
            _toasts.Watch();
            // Daran sieht ein Update, dass diese Version wirklich läuft.
            if (!alive && Environment.TickCount64 - started > 5000) { alive = true; try { File.WriteAllText(Updater.Alive, Version); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            _tick.WaitOne(1000);
        }
    }

    static void SaveReport(string text)
    {
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), T("PC-Anzeige Messwerte") + ".txt");
        File.WriteAllText(f, text);
        Process.Start("explorer.exe", $"/select,\"{f}\"")?.Dispose();
    }

    void PhoneLoop()
    {
        string last = "";
        long linked = 0;
        while (!_quit)
        {
            string text;
            if (!_asleep && !_paused) RenewApp();
            if (_asleep || _paused) text = _paused ? T("Pausiert") : T("PC schläft");
            else if (_server.HasClient) { text = T("Handy verbunden"); linked = Environment.TickCount64; }
            else
            {
                var state = _phone.Find();
                text = SetupForm.Describe(state);
                if (state == PhoneState.Ready && !_asleep && !_paused)
                {
                    bool only = Config.Now.only; long now = Environment.TickCount64; text = T("Handy wird geweckt");
                    if (_rule.Resting(only)) { text = T("Am Handy ist die Anzeige gerade zu"); if (now - linked > 30_000) { linked = now; _phone.Link(); } }
                    else if (_rule.Now(only, now)) { if (_phone.InCall()) { _rule.Later(); text = T("Am Handy wird telefoniert"); } else _phone.Wake(_token); }
                }
                else if (state != PhoneState.Ready) _rule.Gone();
            }
            if (text != last) { last = text; Log.Write(text); _ui.Post(_ => { _status.Text = text; _icon.Text = T("PC-Anzeige") + ": " + text; }, null); }
            Thread.Sleep(2000);
        }
    }

    /// <summary>
    /// Trennt nur die Verbindung. Das Handy spielt dann seinen Abschied ab und macht danach von selbst dunkel.
    /// Erst wenn der sicher vorbei ist, schaltet der PC den Bildschirm ganz aus, falls er noch wach ist.
    /// </summary>
    void ScreenOff() { _server.DropAll(); _ = Task.Delay(8000).ContinueWith(_ => { if (_paused && !_quit && Config.Now.only) _phone.Sleep(); }); }

    void OnPower(object _, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) { _asleep = true; ScreenOff(); }
        else if (e.Mode == PowerModes.Resume) { _rule.Fresh(); _asleep = false; }
    }

    void OnEnding(object _, SessionEndingEventArgs e)
    {
        // Den Abschied spielt das Handy allein ab, hier muss nur noch die Nachricht hinaus.
        if (_server.HasClient) { _server.Reply('B', "{}"); Thread.Sleep(200); }
        _asleep = true; ScreenOff(); Quit();
    }

    void Quit()
    {
        if (_quit) return;
        _quit = true;
        if (!_asleep) { _asleep = true; ScreenOff(); }
        SystemEvents.PowerModeChanged -= OnPower; SystemEvents.SessionEnding -= OnEnding;
        _desk.Dispose(); _media.ReleaseSound(); _diary.Close();
        _fps.Dispose(); _server.Dispose(); _icon.Visible = false;
        Log.Write("Beendet");
        ExitThread();
    }
}

static class AppIcon
{
    public static Icon Create()
    {
        using var b = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Brushes.Black, 0, 0, 31, 31);
            using var grey = new Pen(Color.FromArgb(70, 70, 70), 4); using var blue = new Pen(Color.FromArgb(51, 140, 237), 4);
            g.DrawArc(grey, 6, 6, 19, 19, 135, 270); g.DrawArc(blue, 6, 6, 19, 19, 135, 190);
            g.FillEllipse(Brushes.White, 13, 13, 6, 6);
        }
        return Icon.FromHandle(b.GetHicon());
    }
}
