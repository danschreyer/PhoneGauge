using System.Text.Json;
using System.Text.Json.Serialization;

namespace A5Monitor;

// Die Kurznamen sind die Felder, die die Handy-Seite erwartet.
record Fps(double v, double avg, double low, int stut, string game);
record Shown(long n, int[] v);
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
record Snapshot(string clock, string date, long up, int? hz, Shown? shown, Fps? fps, Cpu? cpu, Gpu? gpu, Ram? ram, Fan[] fans, Disk[] disks, Top[] top, Top[] topm,
    int? vol, bool mute, bool? mic, Mix? mix, Media? media, string ver)
{
    static readonly JsonSerializerOptions Opt = new() { NumberHandling = JsonNumberHandling.Strict };
    public string Json() => JsonSerializer.Serialize(this, Opt);
}
