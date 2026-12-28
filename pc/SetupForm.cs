using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace A5Monitor;

/// <summary>Das Einrichtungsprogramm: Sprache, Treiber, Handy vorbereiten, Handy auswählen, fertig.</summary>
sealed class SetupForm : Form
{
    static readonly Color Back = Color.FromArgb(16, 16, 19), Side = Color.FromArgb(24, 24, 28), Box = Color.FromArgb(34, 34, 39), Ink = Color.FromArgb(241, 241, 242), Dim = Color.FromArgb(169, 169, 176), Blue = Color.FromArgb(51, 140, 237), Green = Color.FromArgb(0, 190, 140), Red = Color.FromArgb(240, 100, 100);
    const string AdbTerms = "https://developer.android.com/studio/releases/platform-tools", PawnHome = "https://pawnio.eu", CableHome = "https://vb-audio.com/Cable/", UsbHelp = "https://developer.android.com/studio/run/oem-usb";

    readonly bool _uninstall; bool _busy, _done; int _step;
    readonly Panel _side = new() { BackColor = Side }, _foot = new() { BackColor = Back }; readonly FlowLayoutPanel _page = new() { BackColor = Back, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
    readonly Flat _next = new(true), _prev = new(false);
    readonly System.Windows.Forms.Timer _clock = new() { Interval = 900 };
    int S(double x) => (int)Math.Round(x * DeviceDpi / 96);

    public SetupForm(bool uninstall)
    {
        _uninstall = uninstall; Icon = AppIcon.Create(); BackColor = Back; ForeColor = Ink; Font = new Font("Segoe UI", 10.5f);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true;
        ClientSize = new Size(S(960), S(640));
        Controls.AddRange([_page, _foot, _side]); _foot.Controls.AddRange([_prev, _next]);
        _side.SetBounds(0, 0, S(236), ClientSize.Height); _foot.SetBounds(S(236), ClientSize.Height - S(76), ClientSize.Width - S(236), S(76)); _page.SetBounds(S(236), 0, ClientSize.Width - S(236), ClientSize.Height - S(76)); _page.Padding = new Padding(S(38), S(30), S(20), S(6));
        _side.Paint += (_, e) => PaintSide(e.Graphics);
        _next.Click += async (_, _) => await Next(); _prev.Click += (_, _) => { if (!_busy) Go(_step - 1); };
        _clock.Tick += async (_, _) => await Tick();
        FormClosing += (_, e) => { if (_busy && e.CloseReason == CloseReason.UserClosing) e.Cancel = MessageBox.Show(this, T("Die Einrichtung ist noch nicht fertig. Trotzdem abbrechen?"), Text, MessageBoxButtons.YesNo) == DialogResult.No; };
        Go(0);
    }

    /* ---------- Bausteine ---------- */
    sealed class Flat : Button
    {
        readonly bool _main;
        public Flat(bool main) { _main = main; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; BackColor = main ? Blue : Box; ForeColor = Color.White; Font = new Font("Segoe UI Semibold", 10.5f); Cursor = Cursors.Hand; AutoSize = false; }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); BackColor = _main ? Enabled ? Blue : Color.FromArgb(38, 62, 92) : Box; }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent!.BackColor); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var p = Round(new RectangleF(0, 0, Width - 1, Height - 1), Height * .24f); using var b = new SolidBrush(Enabled && ClientRectangle.Contains(PointToClient(MousePosition)) ? ControlPaint.Light(BackColor, .15f) : BackColor); e.Graphics.FillPath(b, p);
            if (Focused && ShowFocusCues) { using var pen = new Pen(Color.White, 1.5f); e.Graphics.DrawPath(pen, p); }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? Color.White : Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
    static GraphicsPath Round(RectangleF r, float k) { var p = new GraphicsPath(); k *= 2; p.AddArc(r.X, r.Y, k, k, 180, 90); p.AddArc(r.Right - k, r.Y, k, k, 270, 90); p.AddArc(r.Right - k, r.Bottom - k, k, k, 0, 90); p.AddArc(r.X, r.Bottom - k, k, k, 90, 90); p.CloseFigure(); return p; }
    /// <summary>Fläche mit runden Ecken, auf Wunsch anklickbar und mit Rand, wenn sie gewählt ist.</summary>
    sealed class Card : Panel
    {
        public bool On; public Card() { DoubleBuffered = true; BackColor = Box; }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Parent!.BackColor); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using var p = Round(new RectangleF(1, 1, Width - 3, Height - 3), 12); using var b = new SolidBrush(BackColor); e.Graphics.FillPath(b, p); if (On) { using var pen = new Pen(Blue, 2.4f); e.Graphics.DrawPath(pen, p); } }
        public void Tap(Action a) { void Hook(Control c) { if (c is LinkLabel or CheckBox) return; c.Cursor = Cursors.Hand; c.Click += (_, _) => a(); foreach (Control x in c.Controls) Hook(x); } Hook(this); }
    }
    int W => _page.ClientSize.Width - _page.Padding.Horizontal - S(6);
    Label Txt(string t, float size = 10.5f, Color? c = null, bool bold = false, int width = 0, int top = 0) => new() { Text = t, AutoSize = true, MaximumSize = new Size(width > 0 ? width : W, 0), Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size), ForeColor = c ?? Ink, BackColor = Color.Transparent, Margin = new Padding(-S(3), S(top), 0, 0), UseMnemonic = false };
    LinkLabel Link(string t, Action a, int top = 0) { var l = new LinkLabel { Text = t, AutoSize = true, LinkColor = Color.FromArgb(120, 180, 250), ActiveLinkColor = Color.White, BackColor = Color.Transparent, LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(-S(3), S(top), 0, 0) }; l.LinkClicked += (_, _) => a(); return l; }
    static void Web(string url) { try { Process.Start("explorer.exe", $"\"{url}\"")?.Dispose(); } catch (System.ComponentModel.Win32Exception e) { Log.Write("Browser: " + e.Message); } }
    void Put(params Control[] c) => _page.Controls.AddRange(c);
    void Head(string title, string text) => Put(Txt(title, 20, bold: true), Txt(text, c: Dim, top: 8));

    string[] Steps => _uninstall ? [T("Entfernen")] : [T("Willkommen"), T("Bausteine"), T("Handy vorbereiten"), T("Handy auswählen"), T("Fertig")];
    void PaintSide(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        // Drei Bögen wie auf der Startseite vom Handy
        float x = S(28), y = S(30), d = S(46); using (var a = new Pen(Color.FromArgb(60, 60, 66), S(5)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(a, x, y, d, d, 135, 270); using (var a = new Pen(Blue, S(5)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(a, x, y, d, d, 135, 190);
        using var head = new Font("Segoe UI Semibold", 13); using var small = new Font("Segoe UI", 9); using var norm = new Font("Segoe UI", 10.5f); using var bold = new Font("Segoe UI Semibold", 10.5f);
        TextRenderer.DrawText(g, T("PC-Anzeige"), head, new Point(S(84), S(32)), Ink); TextRenderer.DrawText(g, "Version " + Program.Version, small, new Point(S(85), S(56)), Dim);
        var steps = Steps; for (int i = 0; i < steps.Length; i++)
        {
            int cy = S(128 + i * 52); bool past = i < _step || _done, now = i == _step && !_done; var r = new RectangleF(S(28), cy, S(28), S(28));
            if (i < steps.Length - 1) using (var l = new Pen(past ? Green : Color.FromArgb(58, 58, 64), S(2))) g.DrawLine(l, S(42), cy + S(32), S(42), cy + S(48));
            using (var b = new SolidBrush(past ? Green : now ? Blue : Color.FromArgb(48, 48, 54))) g.FillEllipse(b, r);
            if (past) { using var w = new Pen(Color.White, S(2.4)) { StartCap = LineCap.Round, EndCap = LineCap.Round }; g.DrawLines(w, [new PointF(S(36), cy + S(14)), new PointF(S(40.5), cy + S(18.5)), new PointF(S(48.5), cy + S(10))]); }
            else TextRenderer.DrawText(g, (i + 1).ToString(), bold, Rectangle.Round(r), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, steps[i], now ? bold : norm, new Point(S(68), cy + S(4)), now || past ? Ink : Dim);
        }
    }

    void Buttons(string? next, string? prev = null, bool on = true)
    {
        _next.Visible = next != null; _prev.Visible = prev != null; _next.Enabled = on; _next.Text = next ?? ""; _prev.Text = prev ?? "";
        int w = Math.Max(S(150), TextRenderer.MeasureText(_next.Text, _next.Font).Width + S(44)); _next.SetBounds(_foot.Width - w - S(32), S(14), w, S(44));
        int q = Math.Max(S(120), TextRenderer.MeasureText(_prev.Text, _prev.Font).Width + S(36)); _prev.SetBounds(S(38), S(14), q, S(44));
    }

    void Go(int step)
    {
        _step = step; _clock.Stop(); Text = _uninstall ? T("PC-Anzeige entfernen") : T("PC-Anzeige einrichten");
        _page.SuspendLayout(); foreach (var c in _page.Controls.Cast<Control>().ToArray()) c.Dispose(); _page.Controls.Clear(); _page.AutoScrollPosition = Point.Empty; _rows.Clear(); _state = null; _cards = null;
        if (_uninstall) PageRemove(); else switch (step) { case 0: PageHello(); break; case 1: PageParts(); break; case 2: PageGuide(); break; case 3: PagePhone(); break; case 4: PageEnd(); break; }
        _page.ResumeLayout(); _side.Invalidate();
    }

    async Task Next()
    {
        if (_busy) return;
        try
        {
            if (_uninstall) { if (_done) Close(); else await Remove(); return; }
            switch (_step)
            {
                case 0: Go(1); break;
                case 1: if (_ready) Go(2); else await InstallParts(); break;
                case 2: Go(3); break;
                case 3: await InstallPhone(); break;
                case 4: Close(); break;
            }
        }
        catch (Exception e) { Log.Write("Einrichtung: " + e); Trouble(e.Message); }
    }

    void Trouble(string why)
    {
        _busy = false; _next.Enabled = true; _prev.Enabled = true; _next.Text = T("Noch einmal");
        MessageBox.Show(this, why + "\n\n" + T("Du kannst es gleich noch einmal versuchen. Die Einzelheiten stehen in {0}", Log.File), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /* ---------- 1. Willkommen und Sprache ---------- */
    void PageHello()
    {
        Head(T("Dein altes Handy wird zur PC-Anzeige"), T("Es hängt per Kabel am PC und zeigt live, was dort los ist. Dazu gibt es Tasten für Musik, Lautstärke und Programme. Es geht mit dem PC an und wieder aus."));
        var row = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, S(22), 0, 0), BackColor = Back }; 
        foreach (var (code, name) in Lang.All)
        {
            var c = new Card { Size = new Size(S(170), S(58)), Margin = new Padding(0, 0, S(12), 0), On = code == Code }; c.Controls.Add(new Label { Text = name, Font = new Font("Segoe UI Semibold", 12), ForeColor = Ink, BackColor = Color.Transparent, AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(S(4), S(4), S(162), S(50)) });
            c.Tap(() => { if (code == Code) return; Config.Now.lang = code; Config.Now.Save(); Lang.Use(code); Go(0); }); row.Controls.Add(c);
        }
        Put(Txt("Sprache / Language", bold: true, top: 26), row); row.Margin = new Padding(0, S(8), 0, 0);
        var box = new TextBox { Text = Config.Now.name, Width = S(352), MaxLength = 24, BackColor = Box, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 12), Margin = new Padding(0, S(8), 0, 0) };
        box.TextChanged += (_, _) => Config.Now.name = box.Text.Trim(); box.Leave += (_, _) => Config.Now.Save();
        Put(Txt(T("Mit welchem Namen soll dich das Handy begrüßen? Das Feld darf leer bleiben."), bold: true, top: 24), box, Txt(T("Das brauchst du"), bold: true, top: 24),
            Txt(T("Ein Android-Handy ab Android 5 und ein USB-Kabel, das auch Daten überträgt. Manche Ladekabel können nur laden. Internet braucht der PC jetzt für die Downloads."), c: Dim, top: 6));
        Buttons(T("Weiter"));
    }

    /* ---------- 2. Programme und Treiber ---------- */
    sealed record Row(CheckBox? tick, Label state); readonly Dictionary<string, Row> _rows = []; bool _ready; bool _wantPawn = true, _wantCable;
    void Part(string id, string name, string text, string state, bool? tick, string? link, string? url)
    {
        var c = new Card { Width = W, Margin = new Padding(0, S(10), 0, 0) }; int x = S(18), right = S(140);
        CheckBox? box = null; if (tick is { } t) { box = new CheckBox { Checked = t, AutoSize = true, BackColor = Color.Transparent, Location = new Point(S(18), S(16)), AccessibleName = name }; c.Controls.Add(box); }
        x += S(26); var n = Txt(name, 11, bold: true, width: W - x - right); n.Location = new Point(x, S(11)); var d = Txt(text, 9.5f, Dim, width: W - x - S(18)); d.Location = new Point(x, S(35)); c.Controls.AddRange([n, d]);
        int h = d.Location.Y + d.GetPreferredSize(new Size(W - x - S(18), 0)).Height + S(11);
        if (link != null) { var l = Link(link, () => Web(url!)); l.Font = new Font("Segoe UI", 9.5f); l.Location = new Point(x - S(3), h - S(5)); c.Controls.Add(l); h += S(20); }
        var s = new Label { Text = state, AutoSize = false, TextAlign = ContentAlignment.TopRight, Bounds = new Rectangle(W - right - S(16), S(13), right, S(20)), ForeColor = Green, BackColor = Color.Transparent, Font = new Font("Segoe UI Semibold", 9) }; c.Controls.Add(s); c.Height = h;
        _rows[id] = new Row(box, s); Put(c);
    }
    void State(string id, string text, Color c) { if (_rows.TryGetValue(id, out var r)) { r.state.Text = text; r.state.ForeColor = c; } }

    void PageParts()
    {
        bool pawn = Parts.HasPawn, cable = SoundDesk.HasCable(); _ready = false; string there = T("ist schon da");
        Head(T("Das wird eingerichtet"), T("Die Treiber kommen direkt von den Herstellern. Was keinen Haken hat, ist immer dabei."));
        Part("app", T("PC-Anzeige"), T("Das Programm selbst, mit PresentMon von Intel für die FPS. Es startet mit Windows."), File.Exists(Program.InstalledExe) ? T("wird erneuert") : "", null, null, null);
        Part("adb", T("USB-Werkzeuge von Google"), T("Damit wecken PC und Handy einander über das Kabel. Es gelten die Bedingungen von Google."), File.Exists(Parts.Adb) ? there : "", null, T("Seite von Google"), AdbTerms);
        Part("pawn", T("Treiber PawnIO"), T("Ohne ihn gibt es keine CPU-Temperatur. Er ist frei und quelloffen (GPL)."), pawn ? there : "", pawn ? null : _wantPawn, "pawnio.eu", PawnHome);
        Part("cable", T("Treiber VB-CABLE"), T("Nur nötig für Stimmverzerrer, Soundboard im Mikrofon und das Handy als Mikrofon. Er ist Donationware von VB-Audio (www.vb-cable.com): privat kostenlos, Spenden sind willkommen. Du kannst ihn auch später am Handy einrichten."), cable ? there : "", cable ? null : _wantCable, "vb-audio.com/Cable", CableHome);
        Put(Link(T("Lizenzen aller fremden Teile ansehen"), Parts.ShowLicences, 12)); Buttons(T("Einrichten"), T("Zurück"));
    }

    async Task InstallParts()
    {
        _busy = true; _next.Enabled = _prev.Enabled = false; foreach (var r in _rows.Values) if (r.tick != null) r.tick.Enabled = false;
        _wantPawn = _rows["pawn"].tick?.Checked ?? true; _wantCable = _rows["cable"].tick?.Checked ?? false; string ok = T("fertig");
        Action<int> Show(string id) => p => { if (!IsDisposed) BeginInvoke(() => State(id, T("wird geladen, {0} %", p), Blue)); };
        try
        {
            State("app", T("wird kopiert …"), Blue); await Task.Run(Parts.CopyProgram); State("app", ok, Green);
            State("adb", T("wird geladen …"), Blue); await Parts.GetAdb(Show("adb")); await Task.Yield(); State("adb", ok, Green);
            if (_wantPawn && !Parts.HasPawn) { State("pawn", T("wird geladen …"), Blue); bool good = await Parts.GetPawn(Show("pawn")); await Task.Yield(); State("pawn", good ? ok : T("ging nicht"), good ? Green : Red); }
            if (_wantCable) { State("cable", T("wird geladen …"), Blue); using var desk = new SoundDesk(new PhoneMic()); string said = await desk.InstallCable(); State("cable", SoundDesk.HasCable() ? ok : T("siehe Fenster"), Green); MessageBox.Show(this, said, Text); }
            _ready = true; Buttons(T("Weiter"));
        }
        finally { _busy = false; _next.Enabled = _prev.Enabled = true; }
    }

    /* ---------- 3. Anleitung für das Handy ---------- */
    int _brand, _shown; long _turned; PhoneArt? _art; Label? _state; readonly List<Card> _how = [];
    sealed record How(string text, string title, string[] items, int hit, bool toggle = false, bool ask = false);
    static readonly string[] Brands = ["Samsung", "Google Pixel", "Xiaomi, Redmi, POCO", ""];
    How[] Guide()
    {
        string set = T("Einstellungen"), about = T("Telefoninfo"), build = T("Buildnummer"), dev = T("Entwickleroptionen"), usb = "USB-Debugging"; if (Code == "en") usb = "USB debugging";
        How open = _brand switch
        {
            0 => new(T("Öffne am Handy die Einstellungen, dann ganz unten „Telefoninfo“ und dort „Softwareinformationen“."), about, [T("Status"), T("Rechtliche Informationen"), T("Softwareinformationen"), T("Akkuinformationen")], 2),
            2 => new(T("Öffne am Handy die Einstellungen und ganz oben „Über das Telefon“."), set, [T("Über das Telefon"), T("WLAN"), "Bluetooth", T("Anzeige")], 0),
            _ => new(T("Öffne am Handy die Einstellungen und ganz unten „Über das Telefon“."), set, [T("Anzeige"), T("Sicherheit"), T("System"), T("Über das Telefon")], 3),
        };
        string what = _brand == 2 ? T("OS-Version") : build;
        How seven = new(T("Tippe siebenmal schnell auf „{0}“. Danach steht dort, dass du jetzt Entwickler bist.", what), _brand == 0 ? T("Softwareinformationen") : T("Über das Telefon"), [T("Android-Version"), T("Sicherheitsstand"), what, T("Kernel-Version")], 2);
        How menu = _brand switch
        {
            0 => new(T("Geh zurück in die Einstellungen. Ganz unten gibt es jetzt „Entwickleroptionen“. Öffne sie."), set, [T("Allgemeine Verwaltung"), "Software-Update", about, dev], 3),
            2 => new(T("Geh zurück in die Einstellungen, dann „Zusätzliche Einstellungen“ und dort „Entwickleroptionen“."), T("Zusätzliche Einstellungen"), [T("Datum und Uhrzeit"), T("Sprachen"), T("Bedienungshilfen"), dev], 3),
            _ => new(T("Geh zurück in die Einstellungen, dann „System“ und dort „Entwickleroptionen“. Bei manchen Handys steht es direkt in der Liste."), T("System"), [T("Sprachen"), T("Datum und Uhrzeit"), T("Sicherung"), dev], 3),
        };
        How on = _brand == 2 ? new(T("Schalte „USB-Debugging“, „Über USB installieren“ und „USB-Debugging (Sicherheitseinstellungen)“ ein. Xiaomi verlangt dafür ein Mi-Konto."), dev, [usb, T("Über USB installieren"), usb + " (" + T("Sicherheit") + ")"], 0, true)
            : new(T("Schalte dort „USB-Debugging“ ein und bestätige mit OK."), dev, [T("Wach bleiben"), T("Automatische Updates"), usb, T("Fehlerbericht")], 2, true);
        How ask = new(T("Steck das Handy jetzt am PC an. Es fragt, ob es diesem Computer vertrauen soll. Setz den Haken bei „Immer von diesem Computer zulassen“ und tippe auf OK."), T("USB-Debugging zulassen?"), [T("Immer von diesem Computer zulassen")], 0, false, true);
        return [open, seven, menu, on, ask];
    }

    void PageGuide()
    {
        Head(T("Einmal am Handy freischalten"), T("Das „USB-Debugging“ erlaubt dem PC, die App zu installieren und das Handy zu wecken. Es muss nur dieses eine Mal sein."));
        var tabs = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, S(14), 0, 0), BackColor = Back };
        for (int i = 0; i < Brands.Length; i++)
        {
            int me = i; var f = new Font("Segoe UI", 10); string n = Brands[i] == "" ? T("Anderes Handy") : Brands[i]; int w = TextRenderer.MeasureText(n, f).Width + S(26);
            var c = new Card { Size = new Size(w, S(36)), Margin = new Padding(0, 0, S(8), 0), On = i == _brand }; c.Controls.Add(new Label { Text = n, Font = f, ForeColor = Ink, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(S(3), S(3), w - S(6), S(30)) }); c.Tap(() => { _brand = me; _shown = 0; Go(2); }); tabs.Controls.Add(c);
        }
        var body = new Panel { Size = new Size(W, S(362)), Margin = new Padding(0, S(14), 0, 0), BackColor = Back }; var g = Guide(); _how.Clear(); int left = S(196), y = 0, tw = W - left - S(58);
        _art = new PhoneArt { Bounds = new Rectangle(0, 0, S(176), S(352)) }; body.Controls.Add(_art);
        for (int i = 0; i < g.Length; i++)
        {
            int me = i; var t = Txt(g[i].text, 10, width: tw); int h = Math.Max(S(40), t.GetPreferredSize(new Size(tw, 0)).Height + S(20)); var c = new Card { Bounds = new Rectangle(left, y, W - left, h) };
            t.Location = new Point(S(46), S(10)); c.Controls.Add(new Label { Text = (i + 1).ToString(), Font = new Font("Segoe UI Semibold", 12), ForeColor = Blue, BackColor = Color.Transparent, Bounds = new Rectangle(S(14), S(8), S(26), S(26)) }); c.Controls.Add(t); c.Tap(() => { Show(me); _turned = Environment.TickCount64 + 9000; }); body.Controls.Add(c); _how.Add(c); y += h + S(7);
        }
        _state = Txt("", bold: true, top: 6, c: Blue); Put(tabs, body, _state); Show(_shown); _turned = Environment.TickCount64; Buttons(T("Weiter"), T("Zurück"), false); _since = Environment.TickCount64; _clock.Start(); _ = Tick();
    }
    void Show(int i) { _shown = i; for (int k = 0; k < _how.Count; k++) { _how[k].On = k == i; _how[k].Invalidate(true); } var h = Guide()[i]; _art?.Set(h.title, h.items, h.hit, h.toggle, h.ask, i == 1); }

    /* ---------- Handys suchen, bei Schritt 3 und 4 ---------- */
    long _since; bool _looking; List<Plugged> _found = []; string _pick = ""; bool _only = Config.Now.only; FlowLayoutPanel? _cards; string _drawn = "";
    async Task Tick()
    {
        if (_step == 2 && Environment.TickCount64 - _turned > 4500) { _turned = Environment.TickCount64; Show((_shown + 1) % _how.Count); }
        if (_looking || _busy || _step is not (2 or 3)) return;
        _looking = true;
        try
        {
            var l = await Task.Run(() => new Phone(Parts.Adb).List()); if (IsDisposed || _busy) return; _found = l;
            if (_step == 2 && _state != null)
            {
                bool ready = l.Any(x => x.state == PhoneState.Ready), ask = l.Any(x => x.state == PhoneState.NeedsPermission); _next.Enabled = ready;
                _state.ForeColor = ready ? Green : Blue; _state.Text = ready ? T("Gefunden: {0}", l.First(x => x.state == PhoneState.Ready).title) : ask ? T("Handy gefunden. Jetzt fehlt nur noch dein OK am Handy.") : l.Count > 0 ? T("Handy antwortet noch nicht") + " …" : T("Handy wird gesucht …");
                if (ask && _shown != 4) { Show(4); _turned = Environment.TickCount64 + 60_000; }
                if (l.Count == 0 && Environment.TickCount64 - _since > 40_000 && !_page.Controls.OfType<LinkLabel>().Any())
                    Put(Link(T("Es wird nichts gefunden? Probier ein anderes Kabel. Sonst fehlt der USB-Treiber vom Hersteller, hier ist die Liste von Google."), () => Web(UsbHelp), 4));
            }
            if (_step == 3) DrawPhones();
        }
        catch (Exception e) { Log.Write("Handysuche: " + e.Message); }
        finally { _looking = false; }
    }

    /* ---------- 4. Handy auswählen ---------- */
    void PagePhone()
    {
        Head(T("Welches Handy soll es sein?"), T("Nur dieses Handy wird angefasst. Andere, die am PC hängen, bleiben in Ruhe."));
        _cards = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, S(14), 0, 0), BackColor = Back }; _drawn = "-";
        var only = new CheckBox { Text = T("Das Handy ist nur noch für die Anzeige da"), Checked = _only, AutoSize = true, Font = new Font("Segoe UI Semibold", 10.5f), Margin = new Padding(S(3), S(22), 0, 0), BackColor = Back }; only.CheckedChanged += (_, _) => _only = only.Checked;
        _state = Txt("", bold: true, top: 12, c: Blue); _eco = Config.Now.eco == 1;
        Put(_cards, only, Txt(T("Mit Haken geht der Bildschirm ohne PC nach 15 Sekunden aus und die Wischsperre ist bis zum Entfernen weg. Ohne Haken bleibt es dein normales Handy: Es läutet wie immer, und wenn du die Anzeige verlässt, kommt sie erst beim nächsten Anstecken oder PC-Start wieder."), 9.5f, Dim, top: 4),
            Txt(T("Wie viel soll das Handy arbeiten?"), bold: true, top: 16), EcoCards(),
            Txt(T("Gezeichnet wird immer am Handy, der PC misst nur. Dafür braucht das Programm dort rund 0,4 % vom Prozessor und 60 MB Speicher, gemessen an einem PC mit sechs Kernen. Dazu kommt PresentMon für die FPS. Was es zusammen bei dir braucht, siehst du am Handy unter „Effekte“."), 9.5f, Dim, top: 8), _state);
        if (_pick == "") _pick = Config.Now.serial; Buttons(T("Auf diesem Handy einrichten"), T("Zurück"), false); DrawPhones(); _clock.Start();
    }
    bool _eco;
    Control EcoCards()
    {
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, S(8), 0, 0), BackColor = Back }; var all = new List<Card>(); int w = (W - S(10)) / 2;
        foreach (var (eco, name, text) in new[] { (false, T("Volle Anzeige"), T("Alles bewegt sich weich, mit lebendigem Hintergrund, Musikbalken und Feuer.")), (true, T("Handy schonen"), T("Viel weniger Bewegung. Gut für sehr alte Handys und wenn der Akku wichtig ist.")) })
        {
            var c = new Card { Size = new Size(w, S(86)), Margin = new Padding(0, 0, eco ? 0 : S(10), 0), On = eco == _eco }; var a = Txt(name, 11, bold: true); a.Location = new Point(S(16), S(9)); var b = Txt(text, 9.5f, Dim, width: w - S(30)); b.Location = new Point(S(16), S(33)); c.Controls.AddRange([a, b]);
            c.Tap(() => { _eco = eco; foreach (var x in all) { x.On = x == c; x.Invalidate(); } }); all.Add(c); row.Controls.Add(c);
        }
        return row;
    }
    void DrawPhones()
    {
        if (_cards == null) return; var l = _found.Where(x => x.state == PhoneState.Ready).ToList(); if (!l.Any(x => x.serial == _pick && x.sdk >= 21)) _pick = l.FirstOrDefault(x => x.sdk >= 21)?.serial ?? "";
        string now = _pick + "|" + string.Join(',', l.Select(x => x.serial)); _next.Enabled = _pick != "" && !_busy; if (now == _drawn) return; _drawn = now; foreach (var c in _cards.Controls.Cast<Control>().ToArray()) c.Dispose(); _cards.Controls.Clear();
        if (l.Count == 0) _cards.Controls.Add(Txt(T("Gerade ist kein freigeschaltetes Handy angesteckt."), c: Dim));
        foreach (var p in l)
        {
            var c = new Card { Size = new Size(W, S(66)), Margin = new Padding(0, 0, 0, S(8)), On = p.serial == _pick }; var a = Txt(p.title, 12, bold: true); a.Location = new Point(S(18), S(10)); var b = Txt("Android " + p.android + (p.sdk < 21 ? ", " + T("leider zu alt, es braucht Android 5") : p.serial == Config.Now.serial ? ", " + T("ist schon deine Anzeige") : ""), 9.5f, Dim); b.Location = new Point(S(18), S(36)); c.Controls.AddRange([a, b]);
            c.Tap(() => { if (p.sdk < 21) return; _pick = p.serial; DrawPhones(); }); _cards.Controls.Add(c);
        }
    }

    async Task InstallPhone()
    {
        var p = _found.First(x => x.serial == _pick); _busy = true; _next.Enabled = _prev.Enabled = false; _state!.Text = T("App wird installiert …");
        try
        {
            var phone = new Phone(Parts.Adb); phone.Choose(p.serial); if (Config.Now.serial != p.serial) Config.Now.before.Clear(); Config.Now.serial = p.serial; Config.Now.model = p.title; Config.Now.only = _only; Config.Now.eco = _eco ? 1 : 0; Config.Now.ecot = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); Config.Now.Save();
            var (ok, text) = await Task.Run(() => phone.Install(Path.Combine(Program.InstallDir, "A5Monitor.apk")));
            if (!ok) { Log.Write("App: " + text); throw new InvalidOperationException(Why(text)); }
            Config.Now.app = Program.Version; Config.Now.Save();
            _state.Text = T("Handy wird eingestellt …"); await Task.Run(() => phone.Prepare(_only)); await Task.Run(Parts.Start);
        }
        finally { _busy = false; _next.Enabled = _prev.Enabled = true; }
        Go(4);
    }
    internal static string Why(string text) =>
        text.Contains("USER_RESTRICTED") ? T("Das Handy hat die Installation abgelehnt. Schalte in den Entwickleroptionen „Über USB installieren“ ein und bestätige die Frage am Handy.") :
        text.Contains("DOWNGRADE") ? T("Am Handy ist schon eine neuere Version der App. Lösch sie dort zuerst.") :
        text.Contains("INSUFFICIENT_STORAGE") ? T("Am Handy ist zu wenig Speicher frei.") :
        T("Die App ließ sich nicht installieren: {0}", text.Length > 200 ? text[..200] : text);

    /* ---------- 5. Fertig ---------- */
    void PageEnd()
    {
        _done = true; Head(T("Fertig"), T("Gleich geht am Handy die Anzeige an. Ab jetzt startet sie jedes Mal mit Windows."));
        void Tip(string h, string t) => Put(Txt(h, 11, bold: true, top: 18), Txt(t, c: Dim, top: 4));
        Tip(T("So bedienst du sie"), T("Tippen zeigt Einzelheiten, Halten öffnet Einstellungen. Wischen blättert um. Alles Weitere findest du am Handy über das Zahnrad oben rechts."));
        Tip(T("Am PC"), T("Unten rechts neben der Uhr ist das Symbol der PC-Anzeige. Dort kannst du sie pausieren, die Sprache wechseln oder alles wieder entfernen."));
        if (_only) Tip(T("Damit der Akku lange hält"), T("Schalte am Handy den Flugmodus ein. Die Anzeige braucht kein Netz, nur das Kabel."));
        if (!_only) Tip(T("Handy normal benutzen"), T("Verlass die Anzeige wie jede andere App. Zurück kommst du über das App-Symbol am Handy oder am PC über „Am Handy zeigen“."));
        if (!Parts.HasPawn) Tip(T("Ohne CPU-Temperatur"), T("Der Treiber PawnIO ist nicht installiert. Alles andere geht trotzdem. Du kannst ihn mit dieser Einrichtung nachholen."));
        if (_wantCable) Tip(T("PC neu starten"), T("VB-CABLE geht erst nach einem Neustart vom PC."));
        Buttons(T("Schließen"));
    }

    /* ---------- Entfernen ---------- */
    void PageRemove()
    {
        Head(T("Alles wieder entfernen?"), T("Das Programm, der automatische Start, deine Aufzeichnungen und die App am Handy werden gelöscht. Steck das Handy dafür an, sonst bleibt die App dort."));
        Put(Txt(T("Die Treiber PawnIO und VB-CABLE bleiben, weil andere Programme sie brauchen können. Du kannst sie in Windows unter Einstellungen, Apps löschen."), c: Dim, top: 14)); Buttons(T("Entfernen"));
    }
    async Task Remove()
    {
        _busy = true; _next.Enabled = false; _next.Text = T("Einen Moment …");
        try { await Task.Run(Parts.Uninstall); } finally { _busy = false; _next.Enabled = true; }
        FormClosed += (_, _) => Parts.DeleteSelf(); _done = true; Go(0); foreach (var c in _page.Controls.Cast<Control>().ToArray()) c.Dispose(); _page.Controls.Clear();
        Head(T("Entfernt"), T("Die PC-Anzeige ist weg. Am Handy kannst du das USB-Debugging jetzt wieder ausschalten.")); Buttons(T("Schließen")); _side.Invalidate();
    }

    public static string Describe(PhoneState s) => s switch
    {
        PhoneState.None => T("Kein Handy gefunden"),
        PhoneState.NeedsPermission => T("Handy gefunden, wartet auf deine Erlaubnis"),
        PhoneState.Offline => T("Handy antwortet noch nicht"),
        PhoneState.OtherPhone => T("Ein anderes Handy ist angesteckt"),
        _ => T("Handy gefunden")
    };
}

/// <summary>Gezeichnetes Handy für die Anleitung. Ein Finger zeigt, wo man tippt.</summary>
sealed class PhoneArt : Control
{
    string _title = ""; string[] _items = []; int _hit; bool _toggle, _ask, _seven; float _t; readonly System.Windows.Forms.Timer _timer = new() { Interval = 40 };
    public PhoneArt() { DoubleBuffered = true; BackColor = Color.FromArgb(16, 16, 19); _timer.Tick += (_, _) => { _t += .04f; Invalidate(); }; _timer.Start(); }
    protected override void Dispose(bool d) { if (d) _timer.Dispose(); base.Dispose(d); }
    public void Set(string title, string[] items, int hit, bool toggle, bool ask, bool seven) { _title = title; _items = items; _hit = hit; _toggle = toggle; _ask = ask; _seven = seven; _t = 0; Invalidate(); }

    static GraphicsPath R(float x, float y, float w, float h, float k) { var p = new GraphicsPath(); k = Math.Min(k * 2, Math.Min(w, h)); p.AddArc(x, y, k, k, 180, 90); p.AddArc(x + w - k, y, k, k, 270, 90); p.AddArc(x + w - k, y + h - k, k, k, 0, 90); p.AddArc(x, y + h - k, k, k, 90, 90); p.CloseFigure(); return p; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; float u = Width / 176f; Color blue = Color.FromArgb(51, 140, 237);
        void Fill(Color c, float x, float y, float w, float h, float k) { using var b = new SolidBrush(c); using var p = R(x * u, y * u, w * u, h * u, k * u); g.FillPath(b, p); }
        void Say(string s, float size, FontStyle st, float x, float y, float w, float h, Color c) { using var f = new Font("Segoe UI", size, st); TextRenderer.DrawText(g, s, f, Rectangle.Round(new RectangleF(x * u, y * u, w * u, h * u)), c, TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix); }
        Fill(Color.FromArgb(70, 70, 78), 0, 0, 175, 350, 24); Fill(Color.FromArgb(9, 9, 11), 3, 3, 169, 344, 21); Fill(Color.FromArgb(245, 246, 248), 8, 22, 159, 304, 8); Fill(Color.FromArgb(60, 60, 66), 72, 11, 32, 4, 2);
        // Der Finger tippt einmal je Runde, beim zweiten Schritt siebenmal schnell.
        float cyc = _seven ? .32f : 1.9f; int n = (int)(_t / cyc); float f0 = _t % cyc / cyc; if (_seven) { float all = _t % 3.6f; n = (int)(all / .32f); f0 = n < 7 ? all % .32f / .32f : 1; }
        float hx, hy; bool on = _toggle && _t % 3.8f > 1.0f;
        if (_ask)
        {
            Fill(Color.FromArgb(120, 0, 0, 0), 8, 22, 159, 304, 8); Fill(Color.White, 14, 96, 147, 150, 10); Say(_title, 9, FontStyle.Bold, 21, 104, 134, 40, Color.Black);
            bool tick = _t % 3.8f > .9f; Fill(tick ? blue : Color.FromArgb(200, 200, 206), 22, 158, 14, 14, 3); if (tick) { using var w = new Pen(Color.White, 2 * u); g.DrawLines(w, [new PointF(25 * u, 165 * u), new PointF(28 * u, 168.5f * u), new PointF(33.5f * u, 161.5f * u)]); }
            Say(_items[0], 8, FontStyle.Regular, 41, 147, 116, 38, Color.FromArgb(50, 50, 56)); Say("OK", 10, FontStyle.Bold, 124, 212, 32, 24, blue); hx = tick ? 137 : 29; hy = tick ? 224 : 165; f0 = _t % 1.9f / 1.9f;
        }
        else
        {
            Say(_title, 10.5f, FontStyle.Bold, 18, 34, 142, 40, Color.Black); hx = 60; hy = 0;
            for (int i = 0; i < _items.Length; i++)
            {
                float y = 82 + i * 56; bool hit = i == _hit; Fill(hit ? Color.FromArgb(222, 236, 253) : Color.White, 13, y, 149, 48, 8); bool sw = _toggle && (hit || _items.Length == 3); Say(_items[i], 8f, hit ? FontStyle.Bold : FontStyle.Regular, 21, y + 2, sw ? 98 : 134, 44, Color.FromArgb(28, 28, 32));
                if (sw) { Fill(on ? blue : Color.FromArgb(190, 190, 198), 125, y + 15, 30, 17, 8.5f); Fill(Color.White, on ? 139.5f : 126.5f, y + 16.5f, 14, 14, 7); }
                if (hit) { hy = y + 24; hx = sw ? 140 : 118; }
            }
        }
        float ring = 7 + 13 * f0; using (var b = new SolidBrush(Color.FromArgb((int)(130 * (1 - f0)), blue))) g.FillEllipse(b, (hx - ring) * u, (hy - ring) * u, 2 * ring * u, 2 * ring * u); using (var b = new SolidBrush(Color.FromArgb(200, blue))) g.FillEllipse(b, (hx - 6) * u, (hy - 6) * u, 12 * u, 12 * u);
        if (_seven && n < 7) { Fill(Color.FromArgb(28, 28, 32), 66, 286, 44, 28, 14); Say((n + 1) + " / 7", 9, FontStyle.Bold, 73, 286, 40, 28, Color.White); }
    }
}
