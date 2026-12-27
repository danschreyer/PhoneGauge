// Schickt eine Aufnahme (48 kHz, einkanalig, 32-Bit-Kommazahlen) in Blöcken von 10 ms durch jede Stimme. Aufruf: stimme <ein.raw> <Ordner>
using System.Diagnostics; using System.Runtime.InteropServices; using A5Monitor;
var src = MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(args[0])).ToArray();
for (int k = 0; k < Voice.Names.Length; k++)
{
    var v = new Voice(k, 48000); var st = new float[src.Length * 2]; for (int i = 0; i < src.Length; i++) st[2 * i] = st[2 * i + 1] = src[i];
    var w = Stopwatch.StartNew(); double worst = 0;
    for (int i = 0; i < st.Length; i += 960) { var q = Stopwatch.GetTimestamp(); v.Process(st.AsSpan(i, Math.Min(960, st.Length - i)), 2); if (i > 96000) worst = Math.Max(worst, Stopwatch.GetElapsedTime(q).TotalMilliseconds); }
    double cpu = w.Elapsed.TotalSeconds / (src.Length / 48000d) * 100;
    var o = new float[src.Length]; for (int i = 0; i < o.Length; i++) o[i] = st[2 * i];
    File.WriteAllBytes(Path.Combine(args[1], k + ".raw"), MemoryMarshal.AsBytes<float>(o).ToArray()); Console.WriteLine($"{k} {Voice.Names[k]}: {cpu:0.00} % eines Kerns, längster Block {worst:0.00} ms");
}
