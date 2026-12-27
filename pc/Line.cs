using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace A5Monitor;

/// <summary>Verstärkt auf bis zu 200 %. Laute Stellen werden weich gebremst, statt zu krachen.</summary>
static class Gain
{
    const float Knee = .7f;
    public static void Apply(Span<float> s, float k)
    {
        if (k == 1) return;
        for (int i = 0; i < s.Length; i++) { float v = s[i] * k, a = Math.Abs(v); s[i] = a <= Knee ? v : MathF.CopySign(Knee + (1 - Knee) * MathF.Tanh((a - Knee) / (1 - Knee)), v); }
    }
}

/// <summary>Das Mikrofon vom A5. Es nimmt nur auf, solange am PC ein Programm zuhört.</summary>
sealed class PhoneMic
{
    public const string Id = "#a5"; public const int Rate = 48000;
    public static readonly string Key = AppInfo.KeyOf(Id);
    /// <summary>Ist das Handy verbunden?</summary>
    public Func<bool> Connected = () => false;
    /// <summary>Bittet das Handy, mit der Aufnahme anzufangen oder aufzuhören.</summary>
    public Action<bool> Ask = _ => { };
    /// <summary>Android hat der App das Mikrofon nicht erlaubt.</summary>
    public Action Forbidden = () => { };
    volatile Action<float[], int>? _to; long _last, _asked; float[] _f = new float[960];

    public void Start(Action<float[], int> to) { _to = to; _last = Environment.TickCount64; _asked = _last; Ask(true); }
    public void Stop() { if (_to == null) return; _to = null; Ask(false); }
    /// <summary>Kommt nichts an, noch einmal bitten: Das Handy war vielleicht kurz weg.</summary>
    public void Watch()
    {
        long now = Environment.TickCount64;
        if (_to != null && now - Interlocked.Read(ref _last) > 2500 && now - _asked > 4000 && Connected()) { _asked = now; Ask(true); }
    }
    /// <summary>Ton vom Handy: 16 Bit, ein Kanal, 48 kHz.</summary>
    public void Feed(ReadOnlySpan<byte> pcm)
    {
        Interlocked.Exchange(ref _last, Environment.TickCount64);
        var to = _to; if (to == null) return;
        var s = MemoryMarshal.Cast<byte, short>(pcm); if (_f.Length < s.Length) _f = new float[s.Length];
        for (int i = 0; i < s.Length; i++) _f[i] = s[i] / 32768f;
        to(_f, s.Length);
    }
}
