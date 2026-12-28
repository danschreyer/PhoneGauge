using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace A5Monitor;

/// <summary>
/// Windows verrät beim Auslesen einer Nachricht nicht, wohin ein Klick führt. Es steht nur in der Liste, die Windows selbst führt.
/// Sie wird ausschließlich gelesen, mit der SQLite-Bibliothek, die Windows mitbringt.
/// </summary>
static class ToastDb
{
    public sealed record Launch(string type, string? launch);
    public static string File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications\wpndatabase.db");
    const string Sql = "SELECT n.Payload FROM Notification n JOIN NotificationHandler h ON n.HandlerId=h.RecordId WHERE h.PrimaryId=?1 COLLATE NOCASE AND n.Type='toast' ORDER BY n.Id=?2 DESC, n.ArrivalTime DESC LIMIT 30";

    public static Launch? Find(uint id, string app, string[] texts)
    {
        try { foreach (var x in Payloads(id, app)) if (Read(x, texts) is { } l) return l; }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or IOException) { Log.Write("Nachricht nachschlagen: " + e.Message); }
        return null;
    }

    /// <summary>Nur wenn auch der Text stimmt, ist es wirklich diese Nachricht.</summary>
    public static Launch? Read(string xml, string[] texts)
    {
        try
        {
            var t = XDocument.Parse(xml.TrimStart('\uFEFF').TrimEnd('\0')).Root; if (t == null || t.Name.LocalName != "toast") return null;
            var all = t.Descendants().Where(e => e.Name.LocalName == "text").Select(e => e.Value.Trim()).ToHashSet();
            if (texts.Length > 0 && !all.Contains(texts[0])) return null;
            return new Launch(((string?)t.Attribute("activationType") ?? "foreground").ToLowerInvariant(), (string?)t.Attribute("launch"));
        }
        catch (XmlException) { return null; }
    }

    static List<string> Payloads(uint id, string app)
    {
        var l = new List<string>(); if (!System.IO.File.Exists(File)) return l;
        if (sqlite3_open_v2(Utf8(File), out nint db, 1, 0) != 0) { int code = sqlite3_errcode(db); sqlite3_close(db); throw new IOException("Code " + code); }
        try
        {
            sqlite3_busy_timeout(db, 800); if (sqlite3_prepare_v2(db, Utf8(Sql), -1, out nint s, 0) != 0) throw new IOException("Code " + sqlite3_errcode(db));
            try
            {
                var a = Encoding.UTF8.GetBytes(app); sqlite3_bind_text(s, 1, a, a.Length, -1); sqlite3_bind_int64(s, 2, id);
                while (sqlite3_step(s) == 100) { nint p = sqlite3_column_blob(s, 0); int n = sqlite3_column_bytes(s, 0); if (p != 0 && n is > 0 and < 100_000) { var b = new byte[n]; Marshal.Copy(p, b, 0, n); l.Add(Encoding.UTF8.GetString(b)); } }
            }
            finally { sqlite3_finalize(s); }
        }
        finally { sqlite3_close(db); }
        return l;
    }
    static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s + "\0");

    const string Lib = "winsqlite3";
    [DllImport(Lib)] static extern int sqlite3_open_v2(byte[] file, out nint db, int flags, nint vfs);
    [DllImport(Lib)] static extern int sqlite3_close(nint db);
    [DllImport(Lib)] static extern int sqlite3_errcode(nint db);
    [DllImport(Lib)] static extern int sqlite3_busy_timeout(nint db, int ms);
    [DllImport(Lib)] static extern int sqlite3_prepare_v2(nint db, byte[] sql, int n, out nint s, nint tail);
    [DllImport(Lib)] static extern int sqlite3_bind_text(nint s, int i, byte[] text, int n, nint free);
    [DllImport(Lib)] static extern int sqlite3_bind_int64(nint s, int i, long v);
    [DllImport(Lib)] static extern int sqlite3_step(nint s);
    [DllImport(Lib)] static extern nint sqlite3_column_blob(nint s, int i);
    [DllImport(Lib)] static extern int sqlite3_column_bytes(nint s, int i);
    [DllImport(Lib)] static extern int sqlite3_finalize(nint s);
}
