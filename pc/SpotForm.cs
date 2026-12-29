using System.Diagnostics;

namespace A5Monitor;

/// <summary>Kleines Fenster am PC für die Anmeldung bei Spotify.</summary>
sealed class SpotForm : Form
{
    public SpotForm(Spotify spot)
    {
        Text = T("PC-Anzeige") + ": Spotify"; Icon = AppIcon.Create(); BackColor = Color.White; Font = new Font("Segoe UI", 11); AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(640, 560); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(24) };
        Label L(string t, bool bold = false) => new() { Text = t, AutoSize = true, MaximumSize = new Size(580, 0), Margin = new Padding(3, 10, 3, 3), Font = bold ? new Font("Segoe UI", 15, FontStyle.Bold) : Font };
        static void Web(string url) => Process.Start("explorer.exe", $"\"{url}\"")?.Dispose();
        var open = new LinkLabel { Text = T("Seite von Spotify öffnen"), AutoSize = true, Margin = new Padding(3, 4, 3, 3) };
        var back = new TextBox { Width = 440, Text = Spotify.Back, ReadOnly = true }; var copy = new Button { Text = T("Kopieren"), AutoSize = true };
        var line = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) }; line.Controls.AddRange([back, copy]);
        var id = new TextBox { Width = 440, Text = spot.Id, MaxLength = 64 };
        var say = L(""); var ok = new Button { Text = T("Anmelden"), AutoSize = true, Padding = new Padding(12, 4, 12, 4) }; var off = new Button { Text = T("Abmelden"), AutoSize = true, Padding = new Padding(12, 4, 12, 4), Enabled = spot.Ready };
        var row = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 0) }; row.Controls.AddRange([ok, off]);
        p.Controls.AddRange([L(T("Spotify anmelden"), true), L(T("Das machst du nur einmal, mit Spotify Premium.")), L(T("1. Melde dich auf dieser Seite an und drück auf „Create app“. Name und Beschreibung sind egal, zum Beispiel PC-Anzeige. Wähl „Web API“ aus.")), open,
            L(T("2. Trag dort bei „Redirect URIs“ genau das ein und speichere:")), line, L(T("3. Kopiere von dort die „Client ID“ hierher. Das „Client secret“ brauchst du nicht.")), id, row, say]);
        Controls.Add(p); AcceptButton = ok; var stop = new CancellationTokenSource(); FormClosed += (_, _) => stop.Cancel();
        open.LinkClicked += (_, _) => Web("https://developer.spotify.com/dashboard");
        copy.Click += (_, _) => { try { Clipboard.SetText(Spotify.Back); } catch (System.Runtime.InteropServices.ExternalException) { back.SelectAll(); back.Focus(); } };
        ok.Click += async (_, _) =>
        {
            ok.Enabled = false; say.ForeColor = Color.Black; say.Text = T("Stimm im Browser zu, dann geht es hier von selbst weiter …"); string? bad;
            try { bad = await spot.Login(id.Text, Web, stop.Token); if (bad == null) await spot.List(); } catch (Exception e) { Log.Write("Spotify: " + e.GetType().Name + " " + e.Message); bad = T("Das hat nicht geklappt. Näheres steht im Protokoll."); }
            if (IsDisposed) return;
            ok.Enabled = true; off.Enabled = spot.Ready; say.Text = bad ?? T("Angemeldet. Am Handy wechselst du das Gerät in der Tonzentrale."); say.ForeColor = bad == null ? Color.FromArgb(0, 120, 60) : Color.FromArgb(180, 30, 30);
        };
        off.Click += (_, _) => { spot.Forget(); off.Enabled = false; say.ForeColor = Color.Black; say.Text = T("Abgemeldet, der Schlüssel ist gelöscht."); };
    }
}
