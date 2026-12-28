using System.Diagnostics; using System.Security.Cryptography; using System.Text.Json;
namespace A5Monitor;
/// <summary>Neue Version holen und Nachrichten öffnen.</summary>
static partial class Program {
 static async Task UpdateTest() {
  string J(string tag, string name, string? url = null, bool pre = false) => JsonSerializer.Serialize(new { tag_name = tag, draft = false, prerelease = pre, assets = new[] { new { name = "LIZENZEN.txt", size = 5, browser_download_url = Updater.From + tag + "/LIZENZEN.txt" }, new { name, size = 12, browser_download_url = url ?? Updater.From + tag + "/" + name } } });
  var now = new Version(3, 3, 0); string good = "PC-Anzeige-3.4-Setup.exe"; Updater.Found? R(string tag, string? url = null, bool pre = false, string? name = null) => Updater.Read(J(tag, name ?? $"PC-Anzeige-{tag[1..]}-Setup.exe", url, pre), now);
  Ok(R("v3.4") is { Name: "3.4", Size: 12 } && R("v3.3") == null && R("v3.2") == null && R("v3.3.1") != null && R("v3.10") != null, "nur Neueres zählt");
  Ok(R("v3.4", pre: true) == null && R("archiv", name: good) == null && R("v3.4", name: "PC-Anzeige-3.5-Setup.exe") == null && R("v3.4", "https://example.com/x.exe") == null, "Vorabversion, falscher Name und fremde Adresse zählen nicht");
  // Unterschrift mit dem echten Werkzeug
  string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../..")), f = Path.Combine(DataDir, "x.exe"); var body = new byte[50_000]; new Random(1).NextBytes(body); File.WriteAllBytes(f, body); Ok(!Updater.Genuine(body), "ohne Unterschrift abgelehnt");
  Process.Start("bash", [Path.Combine(root, "signieren.sh"), f]).WaitForExit(); var s = File.ReadAllBytes(f); Ok(Updater.Genuine(s), "echte Unterschrift gilt"); s[100] ^= 1; Ok(!Updater.Genuine(s), "ein verändertes Byte fällt auf"); s[100] ^= 1;
  bool g; s[^20] ^= 1; try { g = Updater.Genuine(s); } catch (CryptographicException) { g = false; } Ok(!g, "kaputte Unterschrift fällt auf");
  using (var k = RSA.Create(3072)) { var sig = k.SignData(body, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); byte[] x = [.. body, .. sig, (byte)sig.Length, (byte)(sig.Length >> 8), .. "PGSIGN01"u8]; Ok(!Updater.Genuine(x) && Updater.Genuine(x, Convert.ToBase64String(k.ExportSubjectPublicKeyInfo())), "fremder Schlüssel abgelehnt"); }
  // Laden, auch mit Abbruch
  using var l = new System.Net.HttpListener(); l.Prefixes.Add("http://127.0.0.1:47811/"); l.Start(); _ = Task.Run(async () => { try { while (true) { var c = await l.GetContextAsync(); c.Response.SendChunked = true; await c.Response.OutputStream.WriteAsync(c.Request.Url!.AbsolutePath == "/kurz" ? body.AsMemory(0, 9000) : body); c.Response.Close(); } } catch (Exception) { } });
  int last = -1; var got = await Updater.Load(new(now, "3.4", "http://127.0.0.1:47811/ganz", body.Length), p => last = p); Ok(got.SequenceEqual(body) && last == 100, "ganz geladen"); bool cut = false; try { await Updater.Load(new(now, "3.4", "http://127.0.0.1:47811/kurz", body.Length), _ => { }); } catch (IOException) { cut = true; } Ok(cut, "abgebrochener Download fällt auf");
  // Einrichten und Zurücknehmen
  string dir = Path.Combine(DataDir, "prog"); Directory.CreateDirectory(dir); string F(string n) => Path.Combine(dir, n); void Put(string w) { File.WriteAllText(F("a.exe"), w); File.WriteAllText(F("b.apk"), w); } bool Is(string w) => File.ReadAllText(F("a.exe")) == w && File.ReadAllText(F("b.apk")) == w; int starts = 0; string[] both = ["a.exe", "b.apk"];
  Put("alt"); Ok(Updater.Swap(dir, both, () => { }, () => Put("neu"), () => starts++, () => true, 1000) && Is("neu") && starts == 1 && !Directory.Exists(F("vorher")), "neue Version eingerichtet");
  Put("alt"); starts = 0; Ok(!Updater.Swap(dir, both, () => { }, () => Put("neu"), () => starts++, () => false, 600) && Is("alt") && starts == 2, "meldet sie sich nicht, läuft die alte wieder");
  Put("alt"); starts = 0; Ok(!Updater.Swap(dir, both, () => { }, () => { File.WriteAllText(F("a.exe"), "halb"); throw new IOException("Platte voll"); }, () => starts++, () => true, 600) && Is("alt") && starts == 1, "bricht das Einrichten ab, bleibt die alte"); }
 static void ToastTest() {
  System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(typeof(Program).Assembly, (n, a, p) => n == "winsqlite3" ? System.Runtime.InteropServices.NativeLibrary.Load("libsqlite3.so.0") : 0);
  string py = Path.Combine(DataDir, "db.py"); ToastDb.File = Path.Combine(DataDir, "wpn ä.db"); File.WriteAllText(py, """
import sqlite3,sys,time
d=sqlite3.connect(sys.argv[1]);d.execute("pragma journal_mode=wal");d.execute("CREATE TABLE NotificationHandler(RecordId INTEGER PRIMARY KEY,PrimaryId TEXT NOT NULL COLLATE NOCASE)");d.execute("CREATE TABLE Notification([Order] INTEGER PRIMARY KEY,Id INTEGER,HandlerId INTEGER,Type TEXT,Payload BLOB,ArrivalTime INT64)")
d.executemany("INSERT INTO NotificationHandler VALUES(?,?)",[(1,"com.squirrel.Discord.Discord"),(2,"Chrome")])
x=lambda l,t,a="":('<toast launch="%s"%s><visual><binding template="ToastGeneric"><text>%s</text><text>Hallo</text></binding></visual></toast>'%(l,a,t)).encode()
d.executemany("INSERT INTO Notification VALUES(?,?,?,?,?,?)",[(1,70,1,"toast",x("kanal=1&amp;x=ä","Alex"),5),(2,71,1,"toast",x("kanal=2","Kim"),6),(3,72,2,"toast",x("https://example.com/a",'Neu',' activationType="protocol"'),7),(4,73,1,"badge",b"<badge/>",9)]);d.commit()
print("da",flush=True);time.sleep(3)
""");
  using var pr = Process.Start(new ProcessStartInfo("python3", [py, ToastDb.File]) { RedirectStandardOutput = true })!; pr.StandardOutput.ReadLine(); const string D = "com.squirrel.Discord.Discord";
  Ok(ToastDb.Find(70, D.ToLower(), ["Alex", "Hallo"]) == new ToastDb.Launch("foreground", "kanal=1&x=ä"), "Ziel der Nachricht gefunden"); Ok(ToastDb.Find(999, D, ["Kim"])?.launch == "kanal=2", "auch über den Text"); Ok(ToastDb.Find(70, D, ["Robin"]) == null && ToastDb.Find(70, "Fremd", ["Alex"]) == null, "falsche Nachricht wird nicht geöffnet"); Ok(ToastDb.Find(72, "Chrome", ["Neu"]) == new ToastDb.Launch("protocol", "https://example.com/a"), "Link gefunden");
  Ok(ToastDb.Read("<kaputt", []) == null, "kaputter Eintrag stört nicht"); ToastDb.File = "/gibt/es/nicht"; Ok(ToastDb.Find(1, "a", ["b"]) == null, "ohne Liste geht es weiter"); pr.WaitForExit(); }
}
