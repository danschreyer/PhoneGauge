using System.Text.Json;
using System.Text.Json.Serialization;

namespace A5Monitor;

// Die Kurznamen sind die Felder, die die Handy-Seite erwartet.
record Fps(double v, double avg, double low, int stut, string game, int pid = 0, string k = "");
/// <summary>v: Bilder je Sekunde, s: Ruckler im Spiel, beides je Viertelsekunde.</summary>
record Shown(long n, int[] v, int[]? s = null, bool g = false);
record Cpu(string name, double? load, double? temp, double? clock, double? power, double[] cores);
record Gpu(string name, double? load, double? temp, double? hot, double? clock, double? power, double? vu, double? vt);
record Ram(double used, double total, double? temp);
/// <summary>v: Umdrehungen, p: Prozent. Eines davon kann fehlen.</summary>
record Fan(string k, string n, double? v, double? p);
record Disk(string n, double free, double total, double? temp);
record Top(string k, string n, double cpu, double mem);
record Media(string title, string artist, bool playing, string album = "", double? pos = null, double? dur = null, bool seek = false);
/// <summary>v: Prozent bis 200, on: spielt gerade Ton.</summary>
record AppVol(string k, string n, int v, bool m, bool on, int max);
record Mix(int max, AppVol[] apps);
/// <summary>Programm, dessen Fenster nicht mehr reagiert.</summary>
record Hung(string k, string n);
/// <summary>idle: Sekunden ohne Eingabe, dn und up: Mbit/s, w: geschätzte Watt, tabs: Prozesse der Browser.</summary>
record Extra(int idle, double? dn, double? up, int? ping, double w, DayNow day, Hung[] hung, int tabs, GameReport? rep, App? fg = null, Accu[]? bat = null, int voice = 0, bool heard = false, bool self = false, Own? me = null);
/// <summary>Was die PC-Anzeige selbst braucht, mit PresentMon und adb: Prozent vom ganzen Prozessor und MB.</summary>
record Own(double cpu, int mb);
record Snapshot(string clock, string date, long up, int? hz, Shown? shown, Fps? fps, Cpu? cpu, Gpu? gpu, Ram? ram, Fan[] fans, Disk[] disks, Top[] top, Top[] topm,
    int? vol, bool mute, bool? mic, Mix? mix, Media? media, string ver, Extra? x = null)
{
    static readonly JsonSerializerOptions Opt = new() { NumberHandling = JsonNumberHandling.Strict };
    public string Json() => JsonSerializer.Serialize(this, Opt);
}
/// <summary>Programm mit Kürzel und Namen.</summary>
record App(string k, string n);
