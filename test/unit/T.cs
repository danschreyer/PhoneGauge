using System.Diagnostics; using System.Net.Sockets; using System.Text; using System.Text.Json;
namespace A5Monitor;
static partial class Program { public static string InstallDir = "x"; public static string DataDir = Directory.CreateTempSubdirectory().FullName;
 static int bad; static void Ok(bool b, string n) { Console.WriteLine((b ? "ok   " : "FEHLER ") + n); if (!b) bad++; }
 static void KeyTest() {
  Ok(KeyNames.Parse("ctrl+shift+s") is [0xA2, 0xA0, 0x53] && KeyNames.Parse("win+print") is [0x5B, 0x2C] && KeyNames.Parse("alt+f10") is [0xA4, 0x79] && KeyNames.Parse("win+alt+g") is [0x5B, 0xA4, 0x47], "Tastenkürzel");
  Ok(KeyNames.Parse("ctrl+quatsch") == null && KeyNames.Parse("") == null && KeyNames.Parse("a+b+c+d+e+f") == null, "unbekannte Tasten abgelehnt");
  var ui = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../android/ui/musik.js")); var c = System.Text.RegularExpressions.Regex.Matches(ui, "'(?:keys )?((?:ctrl|alt|win)\\+[a-z0-9+]+|f11)'").Select(x => x.Groups[1].Value).ToArray(); Ok(c.Length >= 15 && c.All(x => KeyNames.Parse(x) != null), "alle Kürzel vom Handy gehen am PC " + c.Length); }
 static async Task LampTest() {
  Ok(Home.Clean("homeassistant.local") == "http://homeassistant.local:8123" && Home.Clean("http://10.0.0.5:8124/lovelace") == "http://10.0.0.5:8124" && Home.Clean("https://x.ui.nabu.casa/") == "https://x.ui.nabu.casa" && Home.Clean("ftp://x") == null && Home.Clean("http://a:b@x") == null && Home.Clean(" ") == null, "Adressen");
  Home.Lock = b => b.Reverse().ToArray(); Home.Unlock = Home.Lock; string f = Path.Combine(Path.GetTempPath(), "ha-" + Guid.NewGuid()); var w = new FakeHome(); var h = new Home(f, w);
  Ok(!h.Ready && (await h.List()) is { set: false }, "noch nicht eingerichtet"); Ok((await h.Connect("ha", "falsch"))!.Contains("Schlüssel") && !File.Exists(f), "falscher Schlüssel wird nicht gemerkt"); w.Down = true; Ok((await h.Connect("ha", "geheim"))!.Contains("erreichbar"), "nicht erreichbar"); w.Down = false;
  Ok(await h.Connect("ha", "geheim") == null && h.Ready && !File.ReadAllText(f).Contains("geheim"), "verbunden, Schlüssel nicht lesbar abgelegt"); h = new Home(f, w); var l = (await h.List()).l;
  Ok(l.Length == 4 && l[0] is { n: "Decke", on: true, v: 50, dim: true, t: 2700, tmin: 2202, tmax: 6535, col: false } && l[1] is { n: "Flur", on: false, v: null, dim: false, gone: true } && l[2] is { n: "Strip", c: "0A84FF", col: true } && l[3] is { n: "kaffee", plug: true }, "Lampen gelesen " + JsonSerializer.Serialize(l));
  async Task Is(string cmd, string want) { w.Posts.Clear(); var r = await h.Do(cmd.Split(' ')); Ok(r == null && w.Posts.SequenceEqual([want]), cmd + " -> " + string.Join(" | ", w.Posts)); }
  await Is($"lamp {l[0].k} 0", "light/turn_off {\"entity_id\":\"light.decke\"}"); await Is($"lamp {l[3].k} 2", "switch/toggle {\"entity_id\":\"switch.kaffee\"}"); await Is($"lampdim {l[0].k} 0", "light/turn_on {\"entity_id\":\"light.decke\",\"brightness_pct\":1}");
  await Is($"lampct {l[0].k} 4000", "light/turn_on {\"entity_id\":\"light.decke\",\"color_temp_kelvin\":4000}"); await Is($"lampcol {l[2].k} FF3B30", "light/turn_on {\"entity_id\":\"light.strip\",\"rgb_color\":[255,59,48]}"); await Is("lampsoff", "light/turn_off {\"entity_id\":\"all\"}");
  Ok((await h.Do(["lamp", "00000000", "1"]))!.Contains("nicht mehr"), "unbekannte Lampe"); h.Forget(); Ok(!h.Ready && !File.Exists(f), "getrennt");
  Ok(Battery.Clean("WH-1000XM4 Hands-Free AG") == "WH-1000XM4" && Battery.Clean("MX Master 3") == "MX Master 3" && Battery.Clean("Buds Stereo") == "Buds", "Gerätenamen"); }
 static async Task LyricsTest() {
  var l = Lyrics.Parse("[ar:X]\n[00:12.50]Eins\n[01:02.5][00:20.00] Zwei\nohne Zeit\n[02:00]"); Ok(l.Length == 4 && l[0] is { t: 12.5, s: "Eins" } && l[1] is { t: 20, s: "Zwei" } && l[2].t == 62.5 && l[3].s == "", "Songtext mit Zeiten");
  Ok(Lyrics.Clean("Lied (feat. Wer) - Remastered 2011") == "Lied" && Lyrics.Clean("Rock - Paper") == "Rock - Paper", "Titel säubern");
  var h = new Fake(); var y = new Lyrics(h); var r = await y.Get("Lied & Co - 2011 Remaster", "Ä", "Alb", 200.4);
  Ok(r is { state: "ok", sync: true } && r.lines[0].s == "passt" && h.Urls[0].Contains("track_name=Lied%20%26%20Co") && h.Urls[0].EndsWith("&duration=200") && h.Urls[1].EndsWith("track_name=Lied%20%26%20Co&artist_name=%C3%84"), "Suche nimmt die passende Länge " + string.Join(" ", h.Urls));
  await y.Get("Lied & Co - 2011 Remaster", "Ä", "Alb", 200.4); Ok(h.Urls.Count == 2, "gemerkt"); h.Down = true; Ok((await y.Get("a", "b", "", null)).state == "offline", "ohne Netz"); h.Down = false; h.Empty = true; Ok((await y.Get("a", "b", "", null)).state == "none", "kein Text");
  var p = new AutoPause(); string s = ""; foreach (var (m, v) in new[] { (true, false), (true, true), (true, true), (false, true), (false, true), (false, false), (false, false), (true, false), (true, false) }) s += p.Tick(m, v) switch { true => "+", false => "-", _ => "." }; Ok(s == ".-....+..", "Pause beim Video und danach weiter " + s);
  p = new AutoPause(); s = ""; foreach (var (m, v) in new[] { (true, false), (true, true), (false, true), (true, true), (true, true), (true, false), (true, false), (false, false), (false, false), (false, false) }) s += p.Tick(m, v) switch { true => "+", false => "-", _ => "." }; Ok(s == ".-........", "selbst gestartete Musik bleibt an " + s);
  p = new AutoPause(); Ok(p.Tick(false, true) == null && p.Tick(false, false) == null && p.Tick(false, false) == null, "startet nie von allein"); }
static void DiaryTest() {
  string f = Path.Combine(Path.GetTempPath(), "tagebuch-" + Guid.NewGuid() + ".json"); var d = new Diary(f); var t = new DateTime(2026, 12, 26, 23, 50, 0); var fps = new Fps(60, 58, 40, 2, "Spiel", 1, "AAAA0001");
  for (int i = 0; i < 1200; i++) { d.Add(t, 1, new Sample(50, 60, 90, 70 + (i == 700 ? 9 : 0), 120, 1000, 10, i % 2 == 0, i is >= 300 and < 1000 ? fps : null, i < 200 ? new App("BBBB0001", "Browser") : new App("AAAA0001", "Spiel"))); t = t.AddSeconds(1); }
  var a = d.Today(new DateTime(2026, 12, 26)); var b = d.Today(new DateTime(2026, 12, 27)); Ok(a.on == 600 && b.on == 600, "Tage trennen sich um Mitternacht"); Ok(a.wh == 20 && a.dn == 600000, "Strom und Daten je Tag"); Ok(a.act == 450, "im Spiel zählt man immer als da " + a.act);
  var r = d.Report; Ok(r is { n: "Spiel", avg: 60, low: 40, gt: 79 } && Math.Abs(r.mins - 11.7) < .1 && r.stut == 22, "Bericht nach dem Spiel " + r);
  d.Add(t, 7200, new Sample(1, 1, 1, 1, 100, 0, 0, true, null)); Ok(d.Today(t).on == 600, "Schlaf zählt nicht"); d.Close();
  var j = JsonDocument.Parse(new Diary(f).Json(t)).RootElement; Ok(j.GetProperty("rec").GetProperty("gt").GetProperty("v").GetDouble() == 79 && j.GetProperty("days").GetProperty("2026-12-27").GetProperty("g").GetProperty("AAAA0001").GetDouble() == 400, "übersteht einen Neustart");
  var p26 = j.GetProperty("days").GetProperty("2026-12-26").GetProperty("p"); Ok(p26.GetProperty("BBBB0001").GetDouble() == 100 && p26.GetProperty("AAAA0001").GetDouble() == 50 && j.GetProperty("apps").GetProperty("BBBB0001").GetString() == "Browser" && !j.GetProperty("names").TryGetProperty("BBBB0001", out _), "Zeit je Programm, nur solange jemand da ist, das laufende Spiel nicht doppelt " + p26);
  File.WriteAllText(f, "kaputt"); Ok(new Diary(f).Today(t).on is > 530 and <= 600, "kaputte Datei: die vorige gilt, höchstens eine Minute fehlt"); }
 static void MixerTest() {
  string f = Path.Combine(DataDir, "mix.json"); var o = new Out("kopfhörer", -12); var o2 = new Out("boxen", -6); IOutput? Find(string id) => id == o.Id ? o : id == o2.Id ? o2 : null;
  var dis = new Snd("DIS", 1f); var spo = new Snd("SPO", .5f); var game = new Snd("GAM", 1f); List<ISound> all = [dis, spo, game];
  bool N(double a, double b, double e = .02) => Math.Abs(a - b) < e;
  // Was am Ohr ankommt: Gerät mal Programm
  double Ear(Snd s) => Math.Pow(10, o.Db / 20) * s.Vol; double d0 = Ear(dis), s0 = Ear(spo), g0 = Ear(game);
  var m = new Mixer(f, Find); m.SetApp(o, all, "SPO", .25); Ok(N(spo.Vol, .25) && N(o.Db, -12) && !File.Exists(f), "Mischer: bis 100 % nur das Programm"); m.SetApp(o, all, "SPO", .5);
  m.SetApp(o, all, "DIS", 2); Ok(N(Ear(dis) / d0, 2) && N(Ear(spo) / s0, 1) && N(Ear(game) / g0, 1), $"200 %: doppelt so stark, Rest gleich ({o.Db:0.0} dB)"); Ok(N(m.Shown(dis), 2) && N(m.Shown(spo), .5) && N(m.Master(o), o.At(-12)), "angezeigt wird, was gemeint ist");
  Ok(all.All(s => ((Snd)s).Loudest <= 1f) && o.LoudestEar(all) <= Math.Pow(10, -12 / 20d) * 2.05, "nie kurz zu laut");
  var neu = new Snd("NEU", 1f); all.Add(neu); m.Sync(o, all); Ok(N(neu.Vol, .5), "neues Programm wird angepasst"); neu.Vol = .25f; m.Sync(o, all); Ok(N(m.Shown(neu), .5), "Änderung im Windows-Mischer zählt");
  m.SetMaster(o, all, o.At(-20)); Ok(N(o.Db, -14, .1) && N(m.Shown(dis), 2) && N(m.Master(o), o.At(-20)), "Gesamt leiser bei 200 %"); o.Db -= 4; m.Sync(o, all); Ok(N(m.Master(o), o.At(-24)), "Lautstärketaste am PC");
  m.SetMaster(o, all, o.At(-3)); Ok(N(o.Db, 0, .1) && N(m.Limit(o), 1.41) && N(m.Shown(dis), 1.41) && N(m.Shown(game), 1), "wenig Luft: Grenze stimmt");
  // Absturz: neues Programm findet den Stand in der Datei
  m.SetMaster(o, all, o.At(-12)); m = new Mixer(f, Find); m.Sync(o, all); Ok(N(m.Shown(dis), 2) && N(m.Master(o), o.At(-12)) && N(o.Db, -6, .1), "nach Absturz weiter richtig");
  all.Remove(spo); m.Release(o, all); Ok(N(o.Db, -12, .1) && N(game.Vol, 1) && N(dis.Vol, 1), "Beenden stellt alles zurück"); spo.Vol = .25f;
  m = new Mixer(f, Find); all.Add(spo); m.Sync(o, all); Ok(N(m.Shown(spo), .5) && N(m.Shown(dis), 2) && N(Ear(dis) / d0, 2), "nächster Start: Wunsch wieder da, fehlendes Programm nachgeholt");
  foreach (var s in all) ((Snd)s).Out = o2.Id; m.Sync(o2, all); Ok(N(o.Db, -12, .1) && N(o2.Db, 0, .1) && N(m.Shown(dis), 2), "Gerätewechsel: altes zurückgestellt");
  m.SetApp(o2, all, "DIS", 1); Ok(N(o2.Db, -6, .1) && N(dis.Vol, 1) && N(game.Vol, 1) && !File.Exists(f), "zurück auf 100 %: alles wie vorher"); dis.Main = false; m.SetApp(o2, all, "DIS", 2); Ok(N(dis.Vol, 1) && N(o2.Db, -6, .1), "anderes Ausgabegerät: höchstens 100 %"); }
 static async Task<int> Main(string[] a) {
  if (a is ["ha"]) { using var haus = new Ha(8123); await Task.Delay(100_000); return 0; }
  // FPS: 100 FPS mit einem langen Bild
  var s = new FrameStats(); s.Line("Application,ProcessID,SwapChainAddress,PresentRuntime,CPUStartTime,MsBetweenPresents", 0);
  double t = 0; for (int i = 0; i < 1000; i++) { double ms = i == 500 ? 90 : 10; t += ms / 1000; s.Line($"fgfs.exe,42,0x1,Other,1,{ms.ToString(System.Globalization.CultureInfo.InvariantCulture)}", t); s.Line("chrome.exe,7,0x2,DXGI,1,16.6", t); }
  var f = s.Read(42, t); Ok(f is { v: 100, stut: 1, game: "fgfs" } && f.avg is > 98 and < 100 && f.low is > 50 and < 60, "FPS " + f);
  Ok(s.Read(7, t)?.game == "fgfs", "Browser zählt nicht, Spiel im Hintergrund bleibt"); Ok(s.Read(42, t + 5) == null, "Spiel beendet"); Ok(new FrameStats().Read(1, 0) == null, "ohne Daten");
  s.Line("kaputt", t); s.Line("fgfs.exe,42,0x1,Other,1,NA", t); Ok(true, "kaputte Zeilen");
  // Monitor: Zeilen kommen alle 0,5 s im Schub, der Desktop zeigt 40 Bilder, danach steht er still
  var w = new FrameStats(); w.Line("Application,ProcessID,SwapChainAddress,TimeInSeconds,MsBetweenPresents", 0);
  void Feed(string app, int pid, int rate, double from, double to) { for (double x = from; x < to; x += 1d / rate) w.Line(FormattableString.Invariant($"{app},{pid},0x1,{x},{1000d / rate}"), 100 + Math.Ceiling(x * 2) / 2); }
  Ok(w.ReadShown(9, 60, 100) == null, "Monitor ohne Daten"); Feed("dwm.exe", 5, 40, 0.01, 10);
  var sh = w.ReadShown(9, 60, 110.6)!; Ok(sh.v.Length == 10 && sh.v.All(x => x is >= 39 and <= 41), "Monitor Desktop " + string.Join(" ", sh.v));
  Feed("spiel.exe", 9, 200, 5, 10); Ok(w.ReadShown(9, 60, 110.6)!.v.All(x => x is >= 199 and <= 201), "Vollbildspiel zählt mit allen Bildern"); Ok(w.ReadShown(1, 60, 110.6)!.v.All(x => x < 42), "anderes Programm im Vordergrund");
  var ws = new FrameStats(); ws.Line("Application,ProcessID,SwapChainAddress,TimeInMs,MsBetweenPresents", 0); for (double x = 0.01; x < 10; x += 1 / 30d) ws.Line(FormattableString.Invariant($"dwm.exe,5,0x1,{x * 1000},33"), 100 + Math.Ceiling(x)); Ok(ws.ReadShown(9, 60, 111)!.v.All(x => x is >= 29 and <= 31), "Zeiten in Millisekunden, Zeilen im Sekundenschub");
  var sz = w.ReadShown(9, 60, 116)!; Ok(sz.v.All(x => x == 0) && sz.n - sh.n is >= 21 and <= 22, "Stillstand ist 0"); w.Reset(); Ok(w.ReadShown(9, 60, 116) == null, "PresentMon neu gestartet");
  // Kein dwm in den Zeilen: Browser zählt trotzdem. Unlesbarer Name, aber bekannte Nummer: zählt als Desktop
  w.Line("Application,ProcessID,SwapChainAddress,PresentRuntime,SyncInterval,PresentFlags,AllowsTearing,PresentMode,TimeInSeconds,MsBetweenPresents", 0); Ok(w.ReadShown(9, 60, 100) == null, "neue Spalten");
  void Feed2(string app, int pid, int rate) { for (double x = 0.01; x < 10; x += 1d / rate) w.Line(FormattableString.Invariant($"{app},{pid},0x0,Other,-1,0,0,Hardware: Independent Flip,{x},{1000d / rate}"), 100 + Math.Ceiling(x * 2) / 2); }
  Feed2("chrome.exe", 3, 30); Ok(w.ReadShown(9, 60, 110.6)!.v.All(x => x is >= 29 and <= 31), "ohne dwm zählt das Programm mit den meisten Bildern");
  w.DesktopPids = [5]; Feed2("<unknown>", 5, 20); Ok(w.ReadShown(9, 60, 110.6)!.v.All(x => x is >= 19 and <= 21), "dwm über die Nummer erkannt");
  Feed2("PEAK.exe", 9, 55); Ok(w.ReadShown(9, 60, 110.6)!.v.All(x => x is >= 54 and <= 56) && w.Read(9, 110) is { game: "PEAK" }, "Vulkan-Spiel"); Console.WriteLine(w.Describe(110));
  // Ausgang der Grafikkarte: Anzeigezeiten je Monitor, Uhr von Windows, Zeilen bis 1 s verspätet
  var g = new FrameStats(); g.Line("Application,ProcessID,SwapChainAddress,VidPnSourceId,LayerIndex,PresentMode,TimeInQPC,MsBetweenPresents,MsUntilDisplayed", 0); double q0 = 5000, F = System.Diagnostics.Stopwatch.Frequency;
  void Out(string app, int pid, int src, string mode, double rate, double from, double to, string until = "10") { for (double x = from; x < to; x += 1 / rate) g.Line(FormattableString.Invariant($"{app},{pid},0x{src},{src},0,{mode},{(long)((q0 + x) * F)},{1000 / rate},{until}"), q0 + Math.Ceiling(x)); }
  string V(Shown? x) => x == null ? "null" : string.Join(" ", x.v) + (x.g ? " Spiel" : "");
  Out("dwm.exe", 5, 0, "Hardware: Legacy Flip", 2, 0, 10); var r = g.ReadShown(9, 60, q0 + 10.5); Ok(r!.v.All(x => x == 0) && !r.g, "blinkender Cursor: Bild steht " + V(r));
  Out("chrome.exe", 77, 0, "Hardware Composed: Independent Flip", 30, 0, 10); r = g.ReadShown(3, 60, q0 + 10.5); Ok(r!.v.All(x => x is >= 29 and <= 31), "Video vom Unterprozess am Fenster vorbei " + V(r));
  Out("dwm.exe", 5, 1, "Hardware: Legacy Flip", 60, 8, 8.4); r = g.ReadShown(3, 60, q0 + 10.5); Ok(r!.v[^1] is >= 58 and <= 60 && r.v[0] is >= 29 and <= 31, "kurz gescrollt am zweiten Monitor " + V(r));
  Out("bg.exe", 8, 0, "Composed: Flip", 200, 0, 10); Out("alt.exe", 11, 0, "Hardware: Independent Flip", 50, 0, 10, "NA"); r = g.ReadShown(3, 60, q0 + 9.5); Ok(r!.v.All(x => x <= 60) && r.v[0] is >= 29 and <= 31, "Verdecktes und nie Gezeigtes zählt nicht " + V(r));
  Out("spiel.exe", 9, 0, "Hardware: Independent Flip", 144, 0, 10); r = g.ReadShown(9, 60, q0 + 10.5); Ok(r!.g && r.v.All(x => x is >= 143 and <= 145), "Spiel " + V(r));
  r = g.ReadShown(9, 60, q0 + 20); Ok(!r!.g && r.v.All(x => x == 0), "danach Stillstand"); Console.WriteLine(g.Describe(q0 + 10.5));
  // zwei Uhren, die auseinanderlaufen
  var dr = new FrameStats(); dr.Line("Application,ProcessID,SwapChainAddress,VidPnSourceId,LayerIndex,PresentMode,TimeInMs,MsBetweenPresents,MsUntilDisplayed", 0);
  for (int i = 0; i < 60 * 600; i++) { double x = i / 60d; dr.Line(FormattableString.Invariant($"dwm.exe,5,0x0,0,0,Hardware: Legacy Flip,{x * 995},16.7,10"), 100 + Math.Ceiling(x)); } r = dr.ReadShown(3, 60, 700); Ok(r!.v.All(x => x is >= 58 and <= 60), "Uhren laufen auseinander " + V(r));
  // adb
  var d = Phone.ParseDevices("* daemon started successfully\r\nList of devices attached\r\n52003abc\tdevice\r\nxyz\tunauthorized\r\n\r\n"); Ok(d.Count == 2 && d[0] == ("52003abc", "device") && d[1].state == "unauthorized", "Geräteliste");
  // Nur das gewählte Handy wird angesprochen, das A5 aus älteren Versionen wird übernommen
  string adbsh = Path.Combine(Program.DataDir, "adb.adbsh"), devs = Path.Combine(Program.DataDir, "devs"), seen = Path.Combine(Program.DataDir, "seen");
  File.WriteAllText(adbsh, $"#!/bin/bash\necho \"$*\" >> {seen}\nif [ \"$1\" = devices ]; then cat {devs}; exit; fi\ncase \"$2-$4\" in PIX*manufacturer*) printf 'Google\\nPixel 7a\\n35\\n15\\n';; A5*manufacturer*) printf 'samsung\\nSM-A520F\\n26\\n8.0.0\\n';; PIX*model*) echo 'Pixel 7a';; A5*model*) echo SM-A520F;; *timeout*) echo 15000;; *stay_on*) echo 3;; *get-disabled*) echo false;; esac\n"); File.SetUnixFileMode(adbsh, (UnixFileMode)0b111_101_101);
  var ph = new Phone(adbsh); File.WriteAllText(devs, "PIX\tdevice\n"); Ok(ph.Find() == PhoneState.OtherPhone && ph.Serial == null && Config.Now.serial == "", "fremdes Handy bleibt unberührt");
  File.WriteAllText(devs, "PIX\tdevice\nA5\tdevice\nX\tunauthorized\n"); Ok(ph.Find() == PhoneState.Ready && ph.Serial == "A5" && Config.Now.serial == "A5" && Config.Now.model == "Samsung SM-A520F", "A5 aus älterer Version übernommen");
  var li = ph.List(); Ok(li.Count == 3 && li[0] is { title: "Google Pixel 7a", sdk: 35, android: "15" } && li[2].state == PhoneState.NeedsPermission, "Auswahl der Handys");
  Config.Now.serial = "PIX"; File.WriteAllText(devs, "A5\tdevice\n"); Ok(new Phone(adbsh).Find() == PhoneState.OtherPhone, "A5 zählt nicht, wenn ein anderes gewählt ist");
  File.WriteAllText(devs, "PIX\tdevice\n"); ph = new Phone(adbsh); ph.Find(); ph.Prepare(true); Ok(Config.Now.before.Count == 2 && Config.Now.before["stay_on_while_plugged_in"] == "3" && Config.Now.before["lock"] == "false", "alte Handy-Einstellungen gemerkt");
  File.Delete(seen); ph.Uninstall(); var log = File.ReadAllText(seen); Ok(log.Contains("stay_on_while_plugged_in 3") && log.Contains("screen_off_timeout 30000") && log.Contains("set-disabled false"), "und beim Entfernen zurückgestellt");
  // Vom reinen Anzeige-Handy zum normalen Handy
  Config.Now.only = true; ph.Prepare(true); File.Delete(seen); ph.Prepare(false); log = File.ReadAllText(seen); Ok(log.Contains("stay_on_while_plugged_in 3") && log.Contains("set-disabled false") && !log.Contains("set-disabled true") && Config.Now.before.Count == 0, "normales Handy bekommt seine Einstellungen zurück");
  File.Delete(seen); Config.Now.only = false; ph.Uninstall(); Ok(!File.ReadAllText(seen).Contains("settings put"), "und beim Entfernen bleibt es unberührt"); Config.Now.only = true;
  var ru = new WakeRule(); Ok(ru.Now(false, 100_000) && !ru.Now(false, 103_000) && ru.Now(false, 109_000), "PC-Start holt die Anzeige"); ru.Connected(); Ok(!ru.Now(false, 200_000) && ru.Resting(false), "wer die Anzeige verlässt, wird in Ruhe gelassen"); Ok(ru.Now(true, 300_000) && ru.Now(true, 309_000), "ein reines Anzeige-Handy kommt immer wieder");
  ru.Connected(); ru.Gone(); Ok(!ru.Now(false, 400_000), "ein Aussetzer zählt nicht als Abstecken"); ru.Gone(); ru.Gone(); Ok(ru.Now(false, 500_000), "neu angesteckt"); ru.Later(); Ok(ru.Now(false, 510_000) && ru.Now(false, 520_000) && ru.Now(false, 530_000) && !ru.Now(false, 540_000), "höchstens drei Versuche"); ru.Fresh(); Ok(ru.Now(false, 541_000), "am PC gewünscht");
  File.Delete(seen); File.WriteAllText(devs, ""); // Sprache
  var day = new DateTime(2026, 12, 26); Lang.Use("de"); Ok(T("Handy verbunden") == "Handy verbunden" && Lang.Date(day).StartsWith("Sa"), "Deutsch " + Lang.Date(day)); Lang.Use("en"); Ok(T("Handy verbunden") == "Phone connected" && T("wird geladen, {0} %", 5) == "loading, 5 %" && Lang.Date(day) == "Sat, Dec 26", "Englisch " + Lang.Date(day)); Lang.Use("xx"); Ok(Lang.Code == "en", "unbekannte Sprache wird Englisch"); Lang.Use("de");
  // Claude: nur die eigene Statuszeile verschwindet
  var w1 = Claude.Without("{\"model\":\"ü\", /*x*/ \"statusLine\":{\"type\":\"command\",\"command\":\"powershell -File C:/x/claude-statusline.ps1\"},}"); Ok(w1 != null && w1.Contains("\"ü\"") && !w1.Contains("statusLine"), "Claude-Statuszeile weg");
  Ok(Claude.Without("{\"statusLine\":{\"type\":\"command\",\"command\":\"meins\"}}") == null && Claude.Without("{}") == null, "eigene Statuszeile bleibt");
  await UpdateTest(); ToastTest();
  MixerTest();
  // Stumm
  string mf = Path.Combine(DataDir, "m.txt"); var m1 = new FakeMic("a"); var m2 = new FakeMic("b") { Muted = true }; List<IMic> mics = [m1, m2];
  var ml = new MuteLogic(mf); ml.Watch(mics); Ok(ml.Toggle(false, mics) && m1.Muted && m2.Muted, "Stumm: Ton und Mikrofone aus");
  var m3 = new FakeMic("c"); mics.Add(m3); ml.Watch(mics); Ok(m3.Muted, "neu angestecktes Mikrofon geht auch aus");
  ml = new MuteLogic(mf); Ok(!ml.Toggle(true, mics) && !m1.Muted && m2.Muted && !m3.Muted && !File.Exists(mf), "nach Neustart wieder an, vorher stummes bleibt stumm");
  m1.Muted = m3.Muted = true; Ok(!ml.Toggle(true, mics) && !m2.Muted, "von anderer Stelle stumm: Taste macht alles an"); Ok(ml.Toggle(true, mics) && m1.Muted, "Ton aus, Mikro offen: Taste schließt Mikro"); Ok(MuteLogic.Open([]) == null && new MuteLogic(mf + "x").Toggle(false, []), "ohne Mikrofon");
  // Server
  var got = new List<string>(); var srv = new PhoneServer("GEHEIM", c => { lock (got) got.Add(c); }); srv.Start();
  using (var x = new TcpClient("127.0.0.1", PhoneServer.Port)) { x.GetStream().Write("GET / HTTP/1.1\n\nC mute\n"u8); await Task.Delay(300); Ok(!srv.HasClient && got.Count == 0 && x.GetStream().Read(new byte[9]) == 0, "falscher Schlüssel fliegt raus"); }
  using (var x = new TcpClient("127.0.0.1", PhoneServer.Port)) { x.GetStream().Write("A5 GEH"u8); await Task.Delay(100); x.GetStream().Write("EIM\nC mute\nC format\nC app 12AB34CD 150\nC app x 1\nC step -5\n"u8); await Task.Delay(300);
   Ok(srv.HasClient && string.Join(",", got) == "mute,app 12AB34CD 150,step -5", "nur erlaubte Befehle"); srv.Send("{}", "BILD", 1); srv.Send("{}", "BILD", 1); await Task.Delay(100); var b = new byte[99]; int n = x.GetStream().Read(b); Ok(Encoding.ASCII.GetString(b, 0, n) == "D {}\nI BILD\nD {}\n", "Bild nur einmal"); }
  await Task.Delay(200); Ok(!srv.HasClient, "Trennung erkannt");
  var snap = new Snapshot("18:25", "Sa, 26. Dez.", 5, 144, new Shown(3, [1]), f, new Cpu("C", 1, null, null, null, [1, 2]), null, null, [], [], [], [], null, false, true, new Mix(200, [new AppVol("12AB34CD", "Discord", 150, false, true, 200)]), new Media("Ä\u2028'\"</script>", "", true), "2.0").Json();
  Ok(!snap.Contains('\u2028') && !snap.Contains('\'') && JsonDocument.Parse(snap).RootElement.GetProperty("cpu").GetProperty("cores").GetArrayLength() == 2, "JSON sicher"); File.WriteAllText("/tmp/snap.json", snap);
  DiaryTest(); KeyTest(); await LyricsTest(); await LampTest(); await HausTest(); await SpotTest.Run((c, n) => Ok(c, n));
  Console.WriteLine(bad == 0 ? "ALLES OK" : bad + " Fehler"); return bad; } }
static class AppInfo { public static string KeyOf(string s) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(s.ToLowerInvariant())))[..8]; }
static class Log { public static void Write(string s) => Console.WriteLine("log: " + s); }

class FakeMic(string id) : IMic { public string Id => id; public bool Muted { get; set; } }

class Out(string id, float db) : IOutput {
 float _db = db; public string Id => id; public float MaxDb => 0; public List<float> Seen = [db];
 // Wie Windows: Prozent und Dezibel hängen krumm zusammen, das Gerät rundet auf Viertelschritte.
 public float Db { get => _db; set { _db = MathF.Round(Math.Clamp(value, -65, 0) * 16) / 16; Seen.Add(_db); } }
 public float At(double d) => (float)Math.Pow(10, d / 33.2); public float Scalar { get => At(_db); set => Db = (float)(33.2 * Math.Log10(Math.Max(value, .011))); }
 public double LoudestEar(List<ISound> all) => Math.Pow(10, _db / 20) * all.Max(s => s.Vol); }
class Snd(string key, float v) : ISound {
 float _v = v; public string Out = "a"; public float Loudest = v; public bool Main { get; set; } = true; public string Key => key; public string Instance => key + "1"; public float Vol { get => _v; set { _v = value; Loudest = Math.Max(Loudest, value); } } }

class Fake : HttpMessageHandler { public List<string> Urls = []; public bool Down, Empty; protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage q, CancellationToken c) { if (Down) throw new HttpRequestException("weg"); Urls.Add(q.RequestUri!.AbsoluteUri);
 bool get = q.RequestUri.AbsolutePath == "/api/get"; return Task.FromResult(new HttpResponseMessage(get ? System.Net.HttpStatusCode.NotFound : System.Net.HttpStatusCode.OK) { Content = new StringContent(get || Empty ? "[]" : """[{"duration":240,"syncedLyrics":"[00:01.00]falsch"},{"duration":201.0,"instrumental":false,"plainLyrics":"x","syncedLyrics":"[00:01.00]passt"}]""") }); } }

class FakeHome : HttpMessageHandler { public List<string> Posts = []; public bool Down; protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage q, CancellationToken c) { if (Down) throw new HttpRequestException("weg"); if (q.Headers.Authorization?.ToString() != "Bearer geheim") return new(System.Net.HttpStatusCode.Unauthorized);
 string p = q.RequestUri!.AbsolutePath; if (q.Method == HttpMethod.Post) { Posts.Add(p["/api/services/".Length..] + " " + await q.Content!.ReadAsStringAsync(c)); return new(System.Net.HttpStatusCode.OK) { Content = new StringContent("[]") }; }
 return new(System.Net.HttpStatusCode.OK) { Content = new StringContent("""[{"entity_id":"sun.sun","state":"above","attributes":{}},{"entity_id":"light.strip","state":"on","attributes":{"friendly_name":"Strip","supported_color_modes":["hs"],"brightness":255,"rgb_color":[10,132,255]}},{"entity_id":"light.decke","state":"on","attributes":{"friendly_name":"Decke","supported_color_modes":["color_temp"],"brightness":128,"color_temp_kelvin":2700,"min_color_temp_kelvin":2202,"max_color_temp_kelvin":6535}},{"entity_id":"switch.kaffee","state":"off","attributes":{}},{"entity_id":"light.flur","state":"unavailable","attributes":{"friendly_name":"Flur","supported_color_modes":["onoff"],"brightness":null}}]""") }; } }
