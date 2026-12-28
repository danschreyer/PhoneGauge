using System.Diagnostics;

namespace A5Monitor;

/// <summary>Kleines Fenster am PC für Adresse und Schlüssel von Home Assistant.</summary>
sealed class LampForm : Form
{
    public LampForm(Home home)
    {
        Text = T("PC-Anzeige") + ": Home Assistant"; Icon = AppIcon.Create(); BackColor = Color.White; Font = new Font("Segoe UI", 11); AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(600, 440); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(24) };
        Label L(string t, bool bold = false) => new() { Text = t, AutoSize = true, MaximumSize = new Size(540, 0), Margin = new Padding(3, 10, 3, 3), Font = bold ? new Font("Segoe UI", 15, FontStyle.Bold) : Font };
        var url = new TextBox { Width = 540, Text = home.Url == "" ? "http://homeassistant.local:8123" : home.Url };
        var key = new TextBox { Width = 540, UseSystemPasswordChar = true, PlaceholderText = home.Ready ? T("gespeichert, leer lassen zum Behalten") : "" };
        var open = new LinkLabel { Text = T("Seite für den Schlüssel im Browser öffnen"), AutoSize = true, Margin = new Padding(3, 6, 3, 3) };
        var say = L(""); var ok = new Button { Text = T("Verbinden"), AutoSize = true, Padding = new Padding(12, 4, 12, 4) }; var off = new Button { Text = T("Trennen"), AutoSize = true, Padding = new Padding(12, 4, 12, 4), Enabled = home.Ready };
        var row = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 12, 0, 0) }; row.Controls.AddRange([ok, off]);
        p.Controls.AddRange([L(T("Home Assistant verbinden"), true), L(T("Adresse von Home Assistant")), url, L(T("Zugangsschlüssel. Du legst ihn in Home Assistant in deinem Profil unter „Sicherheit“ ganz unten an, er heißt dort „Langlebiger Zugangstoken“.")), key, open, row, say]);
        Controls.Add(p); AcceptButton = ok;
        open.LinkClicked += (_, _) => { if (Home.Clean(url.Text) is { } u) Process.Start("explorer.exe", $"\"{u}/profile/security\"")?.Dispose(); else say.Text = T("Trag zuerst die Adresse ein."); };
        ok.Click += async (_, _) =>
        {
            ok.Enabled = false; say.Text = T("Wird geprüft …"); string? bad;
            try { bad = await home.Connect(url.Text, key.Text); } catch (Exception e) { Log.Write("Lampen: " + e); bad = T("Das hat nicht geklappt. Näheres steht im Protokoll."); }
            if (IsDisposed) return;
            ok.Enabled = true; key.Text = ""; off.Enabled = home.Ready; say.Text = bad ?? T("Verbunden. Am Handy findest du alles unter „Werkzeuge“, den Strom unter „Internet und Strom“."); say.ForeColor = bad == null ? Color.FromArgb(0, 120, 60) : Color.FromArgb(180, 30, 30);
        };
        off.Click += (_, _) => { home.Forget(); off.Enabled = false; key.PlaceholderText = ""; say.ForeColor = Color.Black; say.Text = T("Getrennt, der Schlüssel ist gelöscht."); };
    }
}
