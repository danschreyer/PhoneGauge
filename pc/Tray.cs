using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;

namespace A5Monitor;

sealed class TrayContext : ApplicationContext
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-AT");
    readonly NotifyIcon _icon;
    readonly ToolStripMenuItem _status = new("Startet …") { Enabled = false }, _pause = new("Anzeige pausieren") { CheckOnClick = true };
    readonly SynchronizationContext _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    readonly MediaControl _media = new();
    readonly FpsMeter _fps = new();
    readonly PhoneServer _server;
    readonly Phone _phone = new(Path.Combine(Program.InstallDir, "adb.exe"));
    readonly string _token = LoadToken();
    volatile bool _asleep, _paused, _quit, _wantReport;
    readonly AutoResetEvent _tick = new(false);

    public TrayContext()
    {
        _server = new PhoneServer(_token, cmd => _ = Command(cmd));
        var menu = new ContextMenuStrip();
        _pause.CheckedChanged += (_, _) => { _paused = _pause.Checked; if (_paused) ScreenOff(); };
        menu.Items.AddRange([_status, new ToolStripSeparator(), _pause,
            new ToolStripMenuItem("Messwerte als Datei speichern", null, (_, _) => _wantReport = true),
            new ToolStripMenuItem("Protokoll öffnen", null, (_, _) => Process.Start("explorer.exe", Log.File)),
            new ToolStripMenuItem("Entfernen …", null, (_, _) => { Process.Start(Environment.ProcessPath!, "--uninstall"); }),
            new ToolStripMenuItem("Beenden", null, (_, _) => Quit())]);
        _icon = new NotifyIcon { Icon = AppIcon.Create(), Text = "PC-Anzeige", ContextMenuStrip = menu, Visible = true };
        SystemEvents.PowerModeChanged += OnPower;
        SystemEvents.SessionEnding += OnEnding;
        Log.Write("Gestartet, Version " + Version);
        _server.Start();
        _fps.Start(Path.Combine(Program.InstallDir, "PresentMon.exe"));
        new Thread(MeasureLoop) { IsBackground = true, Name = "werte" }.Start();
        new Thread(PhoneLoop) { IsBackground = true, Name = "handy" }.Start();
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
        await _one.WaitAsync();
        try { await Task.Run(() => _media.Do(cmd)); }
        catch (Exception e) { Log.Write($"Befehl {cmd}: {e}"); }
        finally { _one.Release(); _tick.Set(); }
    }

    void MeasureLoop()
    {
        using var s = new Sensors();
        try { s.Open(); } catch (Exception e) { Log.Write("Sensoren: " + e); }
        Cpu? cpu = null; Gpu? gpu = null; Ram? ram = null; Fan[] fans = []; Disk[] disks = []; Top[] top = [], topm = [];
        long nextSensors = 0, nextDisks = 0, started = Environment.TickCount64; long nextReport = started + 15_000; string lastError = "";
        while (!_quit)
        {
            try
            {
                long now = Environment.TickCount64;
                if (_server.HasClient || _wantReport)
                {
                    // Tastendrücke lösen sofort eine neue Anzeige aus, die Sensoren bleiben beim Sekundentakt.
                    if (now >= nextSensors) { s.Refresh(); cpu = s.ReadCpu(); gpu = s.ReadGpu(); ram = s.ReadRam(); fans = s.ReadFans(); top = s.ReadTop(); topm = s.TopMemory; nextSensors = now + 900; }
                    if (now >= nextDisks) { disks = s.ReadDisks(); nextDisks = now + 30_000; }
                    var (vol, mute, mix) = _media.ReadSound(); var mic = _media.ReadMics();
                    var media = _media.Read().WaitAsync(TimeSpan.FromSeconds(2)).GetAwaiter().GetResult();
                    var t = DateTime.Now;
                    int? hz = FpsMeter.MonitorHz();
                    string json = new Snapshot(t.ToString("HH:mm"), t.ToString("ddd, d. MMM", De), now / 1000, hz, _fps.ReadShown(hz), _fps.Read(), cpu, gpu, ram, fans, disks, top, topm, vol, mute, mic, mix, media, Version).Json();
                    _server.Send(json, _media.Art, _media.ArtVersion, AppInfo.Icons());
                    if (_wantReport) { _wantReport = false; SaveReport(Report()); }
                    // Jede Minute ablegen, damit sich fehlende Werte ohne Nachfragen klären lassen.
                    if (now > nextReport) { nextReport = now + 60_000; File.WriteAllText(Path.Combine(Program.DataDir, "messwerte.txt"), Report()); }
                    string Report() => s.Report() + Environment.NewLine + _fps.Describe() + Environment.NewLine + json;
                }
            }
            catch (Exception e) { if (e.Message != lastError) Log.Write("Messung: " + e); lastError = e.Message; }
            _tick.WaitOne(1000);
        }
    }

    static void SaveReport(string text)
    {
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "PC-Anzeige Messwerte.txt");
        File.WriteAllText(f, text);
        Process.Start("explorer.exe", $"/select,\"{f}\"")?.Dispose();
    }

    void PhoneLoop()
    {
        string last = "";
        long lostSince = 0;
        while (!_quit)
        {
            string text;
            if (_asleep || _paused) text = _paused ? "Pausiert" : "PC schläft";
            else if (_server.HasClient) { text = "Handy verbunden"; lostSince = 0; }
            else
            {
                var state = _phone.Find();
                text = SetupForm.Describe(state);
                if (state == PhoneState.Ready && !_asleep && !_paused)
                {
                    // Nach einem Weckversuch braucht die App ein paar Sekunden, bis sie sich meldet.
                    if (Environment.TickCount64 - lostSince > 8000) { lostSince = Environment.TickCount64; _phone.Wake(_token); }
                    text = "Handy wird geweckt";
                }
            }
            if (text != last) { last = text; Log.Write(text); _ui.Post(_ => { _status.Text = text; _icon.Text = "PC-Anzeige: " + text; }, null); }
            Thread.Sleep(2000);
        }
    }

    void ScreenOff() { _server.DropAll(); _phone.Sleep(); }

    void OnPower(object _, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) { _asleep = true; ScreenOff(); }
        else if (e.Mode == PowerModes.Resume) _asleep = false;
    }

    void OnEnding(object _, SessionEndingEventArgs e) { _asleep = true; ScreenOff(); Quit(); }

    void Quit()
    {
        if (_quit) return;
        _quit = true;
        if (!_asleep) { _asleep = true; ScreenOff(); }
        SystemEvents.PowerModeChanged -= OnPower; SystemEvents.SessionEnding -= OnEnding;
        _media.ReleaseSound();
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
