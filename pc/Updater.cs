using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace A5Monitor;

/// <summary>Was das Handy über neue Versionen weiß. st: none, new, load, go, err, ok.</summary>
sealed record UpState(string st, string v, string now, int p, int auto, string? t = null, bool ask = false);

/// <summary>
/// Schaut auf GitHub nach einer neuen Version und lädt sie. Eingerichtet wird nur eine Datei, deren Unterschrift zu diesem Projekt passt.
/// Der geheime Schlüssel dafür liegt nicht im öffentlichen Quellcode, auch nicht auf GitHub.
/// </summary>
static partial class Updater
{
    public static string Feed = "https://api.github.com/repos/danschreyer/PhoneGauge/releases/latest";
    /// <summary>Von hier darf die Datei kommen.</summary>
    public static string From = "https://github.com/danschreyer/PhoneGauge/releases/download/";
    const string PublicKey = "MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAvEQ4xfqis2L7LR4l3ALGie0jv5bgQMMgZsBqZpoRoe8sDou/wTK1ECfpklWRuXcJ0p2BFoYE53CjoH2E4EcqC00FEaB2ct1h+MuNgz68IbEjpKk4Zvq+y37gQNXoyj0C6F05jTmEza4v3judkYi7tRf1LAWgYp54v4XGRQFPv3j9oTXsidwhzTj42zrI876Ls7eF1tHGNjSmD315WXwhEluT8IRZtrCIhkUj34PV7abFEN51UUw3hi2LgdRnPdnO1IhK3RQXHKGZUpEYhJLcqEO+t8D34k4NLggVES8PLQfn3qI5iRDL7VxAvcdSQQZ/j+oJmB6SulVzORfdxIB1By1BJTf3zybUFRU725DagZXMp4AzHPIzf/NIyRODe6HoAhhSUQ3LgraNkF6zJYHPzEO4mRAjtcWvqDZddUizVg9F7nn8J1l+XBG4NIselHOC4s1jGrojkRh8bVsJPtyffppCiQ7BzkrjjHOo0bBEapIpY/UPiABPYog/s+k52fz3AgMBAAE=";
    static readonly byte[] Mark = "PGSIGN01"u8.ToArray();
    const long MaxBytes = 300L << 20;

    public sealed record Found(Version Version, string Name, string Url, long Size);

    static HttpClient Http(TimeSpan timeout)
    {
        var h = new HttpClient { Timeout = timeout, MaxResponseContentBufferSize = 4 << 20 };
        // GitHub verlangt einen Namen. Mehr als den verrät das Programm nicht, auch nicht, welche Version hier läuft.
        h.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("PhoneGauge", null)); return h;
    }

    [GeneratedRegex(@"^v(\d{1,3}\.\d{1,3}(\.\d{1,3})?)$")] private static partial Regex Tag();

    /// <summary>3.4 und 3.4.0 sind dieselbe Version.</summary>
    public static Version Norm(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    /// <summary>Liest die Antwort von GitHub. null, wenn dort nichts Neueres oder nichts Passendes steht.</summary>
    public static Found? Read(string json, Version now)
    {
        using var d = JsonDocument.Parse(json); var r = d.RootElement;
        if (r.GetProperty("draft").GetBoolean() || r.GetProperty("prerelease").GetBoolean()) return null;
        var m = Tag().Match(r.GetProperty("tag_name").GetString() ?? ""); if (!m.Success) return null;
        string name = m.Groups[1].Value; var v = Norm(Version.Parse(name)); if (v <= Norm(now)) return null;
        foreach (var a in r.GetProperty("assets").EnumerateArray())
        {
            string url = a.GetProperty("browser_download_url").GetString() ?? ""; long size = a.GetProperty("size").GetInt64();
            if (a.GetProperty("name").GetString() == $"PC-Anzeige-{name}-Setup.exe" && url.StartsWith(From, StringComparison.Ordinal) && size is > 0 and < MaxBytes) return new Found(v, name, url, size);
        }
        return null;
    }

    public static async Task<Found?> Look(Version now) { using var h = Http(TimeSpan.FromSeconds(20)); return Read(await h.GetStringAsync(Feed), now); }

    public static async Task<byte[]> Load(Found f, Action<int> percent)
    {
        using var h = Http(TimeSpan.FromMinutes(20)); using var a = await h.GetAsync(f.Url, HttpCompletionOption.ResponseHeadersRead); a.EnsureSuccessStatusCode();
        using var s = await a.Content.ReadAsStreamAsync(); var b = new byte[f.Size]; int at = 0, last = -1;
        while (at < b.Length)
        {
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            int n = await s.ReadAsync(b.AsMemory(at, Math.Min(81920, b.Length - at)), stop.Token); if (n == 0) throw new IOException("Download endet zu früh");
            at += n; int p = (int)(100L * at / b.Length); if (p != last) percent(last = p);
        }
        return b;
    }

    /// <summary>Aufbau am Ende der Datei: Unterschrift, ihre Länge in zwei Byte, Kennung. Unterschrieben ist alles davor.</summary>
    public static bool Genuine(ReadOnlySpan<byte> file, string? key = null)
    {
        int tail = Mark.Length + 2; if (file.Length < tail + 256 || !file[^Mark.Length..].SequenceEqual(Mark)) return false;
        int n = file[^tail] | file[^(tail - 1)] << 8; if (n is < 256 or > 1024 || file.Length <= n + tail) return false;
        using var k = RSA.Create(); k.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key ?? PublicKey), out _);
        return k.VerifyHash(SHA256.HashData(file[..^(n + tail)]), file[^(n + tail)..^tail], HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    /* ---------- Einrichten: läuft als eigener Vorgang aus der neuen Datei heraus ---------- */
    public static string Dir => Path.Combine(Program.InstallDir, "update");
    public static string File => Path.Combine(Dir, "A5Monitor-neu.exe");
    /// <summary>Die neue Version schreibt hier hinein, sobald sie wirklich läuft.</summary>
    public static string Alive => Path.Combine(Program.DataDir, "laeuft.txt");

    /// <summary>Sichert die alten Dateien, richtet die neuen ein und wartet, ob sie laufen. Klappt etwas nicht, kommt alles Alte zurück.</summary>
    /// <returns>true, wenn die neue Version läuft.</returns>
    public static bool Swap(string dir, string[] files, Action stop, Action install, Action start, Func<bool> alive, int waitMs)
    {
        string old = Path.Combine(dir, "vorher"); if (Directory.Exists(old)) Directory.Delete(old, true); Directory.CreateDirectory(old);
        stop(); foreach (var f in files) if (System.IO.File.Exists(Path.Combine(dir, f))) System.IO.File.Copy(Path.Combine(dir, f), Path.Combine(old, f));
        bool good = false;
        try
        {
            install(); start();
            for (var w = Stopwatch.StartNew(); !(good = alive()) && w.ElapsedMilliseconds < waitMs;) Thread.Sleep(500);
            if (!good) Log.Write("Update: Die neue Version meldet sich nicht");
        }
        catch (Exception e) { Log.Write("Update: " + e); }
        if (!good) { stop(); foreach (var f in Directory.GetFiles(old)) Replace(f, Path.Combine(dir, Path.GetFileName(f))); start(); }
        try { Directory.Delete(old, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return good;
    }

    /// <summary>Erst daneben schreiben, dann umbenennen: Fällt der Strom aus, ist die Datei entweder ganz alt oder ganz neu.</summary>
    public static void Replace(string from, string to)
    {
        string part = to + ".neu"; System.IO.File.Copy(from, part, true);
        using (var f = new FileStream(part, FileMode.Open, FileAccess.ReadWrite)) f.Flush(true);
        System.IO.File.Move(part, to, true);
    }
}
