using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text.Json;

namespace A5Monitor;

/// <summary>Ein eigenes Bild als Hintergrund am Handy. Es wird am PC ausgesucht, verkleinert und nur an das Handy geschickt.</summary>
static class Wallpaper
{
    static string File => Path.Combine(Program.DataDir, "hintergrund.jpg");
    static int _open;

    /// <summary>pick sagt dem Handy, dass das Bild gerade neu gewählt wurde.</summary>
    public static string Json(bool pick) => JsonSerializer.Serialize(new { b = System.IO.File.Exists(File) ? Convert.ToBase64String(System.IO.File.ReadAllBytes(File)) : "", pick });

    public static void Pick(Action done, Action<string> say)
    {
        if (Interlocked.Exchange(ref _open, 1) == 1) return;
        var t = new Thread(() =>
        {
            try
            {
                using var top = new Form { TopMost = true, ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, Size = new Size(1, 1), StartPosition = FormStartPosition.CenterScreen, Opacity = 0 }; top.Show(); top.Activate();
                using var f = new OpenFileDialog { Title = T("Bild für den Hintergrund am Handy"), Filter = T("Bilder") + "|*.jpg;*.jpeg;*.png;*.bmp;*.gif", InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) };
                if (f.ShowDialog(top) != DialogResult.OK) return;
                Shrink(f.FileName, File); done();
            }
            catch (Exception e) { Log.Write("Hintergrundbild: " + e.GetType().Name + " " + e.Message); say(T("Dieses Bild lässt sich nicht öffnen.")); }
            finally { _open = 0; }
        }) { IsBackground = true, Name = "bild" };
        t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static void Shrink(string from, string to)
    {
        using var i = Image.FromFile(from);
        // Handys legen Fotos oft liegend ab und merken sich nur die Drehung.
        if (i.PropertyIdList.Contains(0x112) && i.GetPropertyItem(0x112)?.Value is { Length: > 0 } o) i.RotateFlip(o[0] switch { 3 => RotateFlipType.Rotate180FlipNone, 6 => RotateFlipType.Rotate90FlipNone, 8 => RotateFlipType.Rotate270FlipNone, _ => RotateFlipType.RotateNoneFlipNone });
        double s = Math.Min(1, Math.Max(1280d / i.Width, 720d / i.Height)); int w = Math.Max(1, (int)(i.Width * s)), h = Math.Max(1, (int)(i.Height * s));
        // Was über die Ränder vom Handy hinausragt, braucht niemand zu übertragen.
        int cw = Math.Min(w, 1600), ch = Math.Min(h, 900); using var b = new Bitmap(cw, ch, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, (cw - w) / 2, (ch - h) / 2, w, h); }
        using var q = new EncoderParameters(1); q.Param[0] = new EncoderParameter(Encoder.Quality, 82L); b.Save(to, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), q);
    }
}
