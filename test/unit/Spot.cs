using System.Net; using System.Text; using System.Text.Json;
namespace A5Monitor;
/// <summary>Spotify zum Testen: Anmeldung, Geräteliste, Wechseln. Namen und Schlüssel sind erfunden.</summary>
sealed class SpotFake : HttpMessageHandler {
 public string Active = "pc", Song = "Lied eins"; public List<string> Log = []; public int Tokens; public bool Reject, Busy; public string Challenge = "";
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage q, CancellationToken c) {
  string u = q.RequestUri!.PathAndQuery, b = q.Content == null ? "" : await q.Content.ReadAsStringAsync(c); lock (Log) Log.Add(q.Method + " " + u + " " + b);
  HttpResponseMessage R(int s, string t = "") => new((HttpStatusCode)s) { Content = new StringContent(t) };
  if (u == "/api/token") { if (Reject) return R(400, "{\"error\":\"invalid_grant\"}"); Tokens++; if (b.Contains("code_verifier")) { var v = b.Split('&').First(x => x.StartsWith("code_verifier=")).Split('=')[1]; var h = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(v))).TrimEnd('=').Replace('+', '-').Replace('/', '_'); if (h != Challenge || !b.Contains("code=gut")) return R(400); } return R(200, $$"""{"access_token":"zugang{{Tokens}}","expires_in":3600,"refresh_token":"frisch{{Tokens}}"}"""); }
  if (q.Headers.Authorization?.Parameter != "zugang" + Tokens) return R(401); if (Busy) { var r = R(429); r.Headers.RetryAfter = new(TimeSpan.FromSeconds(2)); return r; }
  if (u == "/v1/me/player/devices") return R(200, $$"""{"devices":[{"id":"e1","is_active":{{(Active == "e1" ? "true" : "false")}},"is_restricted":false,"name":"Echo Dot G09","type":"Speaker","volume_percent":35,"supports_volume":true},{"id":"pc","is_active":{{(Active == "pc" ? "true" : "false")}},"is_restricted":false,"name":"MEIN-PC","type":"Computer","volume_percent":60,"supports_volume":true},{"id":null,"is_active":false,"is_restricted":true,"name":"Fernseher","type":"TV","volume_percent":null,"supports_volume":false}]}""");
  if (u == "/v1/me/player" && q.Method == HttpMethod.Put) { Active = JsonDocument.Parse(b).RootElement.GetProperty("device_ids")[0].GetString()!; return R(204); }
  if (u == "/v1/me/player") return Active == "" ? R(204) : R(200, $$$"""{"device":{"id":"{{{Active}}}","name":"{{{(Active == "pc" ? "mein-pc" : "Echo Dot G09")}}}","type":"{{{(Active == "pc" ? "Computer" : "Speaker")}}}"},"is_playing":true,"progress_ms":61000,"item":{"name":"{{{Song}}}","duration_ms":200000,"artists":[{"name":"Anna"},{"name":"Ben"}],"album":{"name":"Album","images":[{"url":"https://boese.example/x.jpg","width":640}]}} }""");
  return R(204); }
}
static class SpotTest {
 static async Task<string> Hit(string path) { using var h = new HttpClient(); var r = await h.GetAsync($"http://127.0.0.1:{Spotify.Port}{path}"); return (int)r.StatusCode + " " + await r.Content.ReadAsStringAsync(); }
 public static async Task Run(Action<bool, string> ok) {
  Home.Lock = b => [.. b.Reverse()]; Home.Unlock = b => [.. b.Reverse()]; string f = Path.GetTempFileName(); File.Delete(f); var w = new SpotFake(); var said = new List<string>(); var s = new Spotify(f, w) { Pc = ["MEIN-PC"], OnList = said.Add };
  ok(!(await s.List()).set && w.Log.Count == 0, "ohne Anmeldung keine Anfrage an Spotify"); ok(await s.Do(["spotgo", "AAAAAAAA"]) != null, "Wechseln ohne Anmeldung sagt es"); ok(await s.Login("kurz", _ => { }, default) != null, "falsche Client ID");
  string id = new('a', 32), url = ""; Dictionary<string, string> Q() => url[(url.IndexOf('?') + 1)..].Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => Uri.UnescapeDataString(x[1]));
  var t = s.Login(id, u => url = u, default); await Task.Delay(100); var q = Q(); w.Challenge = q["code_challenge"]; ok(url.StartsWith("https://accounts.spotify.com/authorize?") && q["redirect_uri"] == Spotify.Back && q["code_challenge_method"] == "S256" && q["scope"] == "user-read-playback-state user-modify-playback-state", "Adresse für die Anmeldung");
  ok((await Hit("/callback?code=gut&state=falsch")).StartsWith("404") && !t.IsCompleted, "fremde Antwort zählt nicht"); ok((await Hit("/favicon.ico")).StartsWith("404") && !t.IsCompleted, "andere Seiten zählen nicht");
  ok((await Hit("/callback?code=gut&state=" + q["state"])).StartsWith("200"), "Antwort im Browser"); ok(await t == null && s.Ready, "angemeldet"); string file = File.ReadAllText(f); ok(!file.Contains("frisch") && !file.Contains("zugang"), "Schlüssel liegt nicht offen da");
  t = s.Login(id, u => url = u, default); await Task.Delay(100); await Hit("/callback?error=access_denied&state=" + Q()["state"]); ok(await t != null && s.Ready, "abgelehnt, alte Anmeldung bleibt");
  var l = await s.List(); ok(l.set && l.err == "" && l.l.Length == 3 && l.l[0] is { here: true, on: true, n: "MEIN-PC" } && l.l.Single(x => x.n == "Fernseher").off && l.l.Single(x => x.t == "speaker").v == 35, "Geräte " + string.Join(", ", l.l.Select(x => x.n)));
  await s.Look(); ok(s.Away == null && !await s.Key("play"), "am PC steuert Windows"); string echo = l.l.Single(x => x.t == "speaker").k;
  ok(await s.Do(["spotgo", echo]) == null && w.Active == "e1", "wechselt zur Alexa"); ok(await s.Do(["spotgo", l.l.Single(x => x.off).k]) != null && w.Active == "e1", "gesperrtes Gerät"); await s.Look(); var m = s.Away; ok(m is { title: "Lied eins", artist: "Anna, Ben", playing: true, dur: 200, seek: true } && m.pos is >= 61 and < 64, "Lied von dort " + m);
  ok(!w.Log.Any(x => x.Contains("/x.jpg")), "Bilder nur von Spotify"); w.Log.Clear(); ok(await s.Key("play") && w.Log[0].StartsWith("PUT /v1/me/player/pause"), "Pause " + w.Log[0]); w.Log.Clear(); await s.Key("next"); await s.Key("prev"); await s.Key("jump -10"); await s.Key("seek 30");
  ok(w.Log.Any(x => x.StartsWith("POST /v1/me/player/next")) && w.Log.Any(x => x.StartsWith("POST /v1/me/player/previous")) && w.Log.Any(x => x.Contains("position_ms=5")) && w.Log.Any(x => x.Contains("position_ms=30000")), "Tasten gehen dorthin"); ok(!await s.Key("vol 20"), "Lautstärke vom PC bleibt am PC");
  await s.Do(["spotvol", echo, "40"]); ok(w.Log.Any(x => x.Contains("volume_percent=40&device_id=e1")), "Lautstärke dort");
  w.Busy = true; ok((await s.List()).err != "", "Pause von Spotify"); int n = w.Log.Count; await s.List(); ok(w.Log.Count == n, "in der Pause keine Anfragen"); w.Busy = false; await Task.Delay(2100); ok((await s.List()).err == "", "danach geht es weiter");
  ok(await s.Do(["spotgo", l.l[0].k]) == null, "zurück zum PC"); await s.Look(); ok(s.Away == null, "Windows ist wieder dran");
  var s2 = new Spotify(f, w) { Pc = ["MEIN-PC"] }; ok(s2.Ready && (await s2.List()).l.Length == 3, "nach dem Neustart noch angemeldet"); w.Reject = true; var s3 = new Spotify(f, w); ok(!(await s3.List()).set && s3.Id == id, "abgelaufen: neu anmelden, Client ID bleibt"); s3.Forget(); ok(!File.Exists(f), "abgemeldet"); }
}
