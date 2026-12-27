namespace A5Monitor;

/// <summary>
/// Verstellt die Stimme, Block für Block und ohne Vorausschau. Die Verzögerung kommt fast nur von der Tonhöhe und bleibt unter 50 ms.
/// Rechnet einkanalig, weil ein Mikrofon ohnehin nur eine Stimme hat.
/// </summary>
sealed class Voice
{
    /// <summary>Kürzel 1 bis 10, 0 ist die echte Stimme. Die Reihenfolge kennt auch das Handy (VOICES in stimme.js).</summary>
    public static readonly string[] Names = ["Echte Stimme", "Roboter", "Monster", "Eichhörnchen", "Funkgerät", "Außerirdischer", "Geist", "Höhle", "Megafon", "Unter Wasser", "Betrunken"];

    readonly int _rate; readonly int _kind;
    readonly Func<float, float> _fx;
    double _t; float _in; readonly Random _rnd = new(1);

    public Voice(int kind, int rate)
    {
        _rate = rate; _kind = kind;
        _fx = kind switch { 1 => Robot(), 2 => Monster(), 3 => Squirrel(), 4 => Radio(), 5 => Alien(), 6 => Ghost(), 7 => Cave(), 8 => Megaphone(), 9 => Water(), 10 => Drunk(), _ => x => x };
    }

    /// <summary>Verstellt den Ton an Ort und Stelle. Alle Kanäle bekommen dieselbe Stimme.</summary>
    public void Process(Span<float> s, int channels)
    {
        if (_kind == 0) return;
        for (int i = 0; i + channels <= s.Length; i += channels)
        {
            float x = 0; for (int c = 0; c < channels; c++) x += s[i + c];
            x /= channels; if (!float.IsFinite(x)) x = 0;
            _t += 1d / _rate; _in = Math.Min(1, _in + 50f / _rate);
            float y = Soft(_fx(x)) * _in; if (!float.IsFinite(y)) y = 0;
            for (int c = 0; c < channels; c++) s[i + c] = y;
        }
    }

    // Bis 0,7 unverändert, darüber weich begrenzt: Es übersteuert nie.
    static float Soft(float x) { float a = Math.Abs(x); return a <= .7f ? x : Math.Sign(x) * (.7f + .28f * MathF.Tanh((a - .7f) / .28f)); }
    float Sin(double hz) => (float)Math.Sin(2 * Math.PI * hz * _t);
    float Noise() => (float)(_rnd.NextDouble() * 2 - 1);

    /* ---------- Die Stimmen ---------- */

    Func<float, float> Robot()
    {
        // Vocoder: Ein gleichbleibender Summton bekommt den Mund vom Sprecher. Dadurch hat die Stimme keine Melodie mehr.
        const int n = 18; var a = new Filter[n]; var a2 = new Filter[n]; var b = new Filter[n]; var b2 = new Filter[n]; var env = new Follow[n]; var hi = Filter.High(_rate, 5000, .7);
        for (int i = 0; i < n; i++) { double f = 130 * Math.Pow(6500 / 130d, i / (n - 1d)); a[i] = Filter.Band(_rate, f, 4.2); a2[i] = Filter.Band(_rate, f, 4.2); b[i] = Filter.Band(_rate, f, 4.2); b2[i] = Filter.Band(_rate, f, 4.2); env[i] = new Follow(_rate, .003, .022); }
        double p1 = 0, p2 = 0;
        return x =>
        {
            p1 = (p1 + 98d / _rate) % 1; p2 = (p2 + 98.7 / _rate) % 1;
            float saw = (float)(p1 + p2 - 1) + .12f * Noise(), y = 0;
            for (int i = 0; i < n; i++) y += env[i].Next(a2[i].Next(a[i].Next(x))) * b2[i].Next(b[i].Next(saw)) * (1 + i * .16f);
            return y * 13 + hi.Next(x) * .45f;
        };
    }

    Func<float, float> Monster()
    {
        var p = new Pitch(_rate); var q = new Pitch(_rate); var low = Filter.Low(_rate, 3800, .7); var room = new Room(_rate, .55f, 3000);
        return x => { float y = p.Next(x, .62f) + .55f * q.Next(x, .5f); y *= 1 + .22f * Sin(31); y = MathF.Tanh(y * 2.2f) * .8f; return low.Next(y) * .72f + room.Next(y) * .12f; };
    }

    Func<float, float> Squirrel() { var p = new Pitch(_rate); var h = Filter.High(_rate, 220, .7); return x => h.Next(p.Next(x, 1.8f)) * 1.45f; }

    Func<float, float> Radio()
    {
        var h = Filter.High(_rate, 480, .9); var h2 = Filter.High(_rate, 480, .7); var l = Filter.Low(_rate, 2700, .9); var l2 = Filter.Low(_rate, 2700, .7); var env = new Follow(_rate, .004, .18);
        // Das Rauschen kommt nur mit der Stimme, sonst würde es in jeder Pause nerven.
        return x => { float e = env.Next(x), y = h2.Next(h.Next(x)); y = MathF.Tanh(y * 9) * .42f + Noise() * Math.Min(.05f, e * .5f); return l2.Next(l.Next(y)) * Math.Min(1, e * 45) * .6f; };
    }

    Func<float, float> Alien()
    {
        var p = new Pitch(_rate); var q = new Pitch(_rate); var d = new Delay(_rate, .03);
        return x => { float y = .7f * p.Next(x, 1.38f) + .5f * q.Next(x, .82f); y *= .45f + .75f * Sin(58 + 14 * Math.Sin(_t * 2.6)); d.Put(y); return (y + .7f * d.Get(.004 + .003 * Math.Sin(_t * 5.5))) * 1.7f; };
    }

    Func<float, float> Ghost()
    {
        var p = new Pitch(_rate); var q = new Pitch(_rate); var h = Filter.High(_rate, 350, .7); var room = new Room(_rate, .86f, 5200); var d = new Delay(_rate, .05);
        return x => { float y = h.Next(.6f * p.Next(x, (float)(1.12 + .05 * Math.Sin(_t * 3.4))) + .5f * q.Next(x, .93f)) + .05f * Noise() * Math.Abs(x) * 6; d.Put(y); y = d.Get(.02 + .006 * Math.Sin(_t * 1.7)); return y * 1.45f + room.Next(y) * .8f; };
    }

    Func<float, float> Cave()
    {
        var d = new Delay(_rate, .5); var l = Filter.Low(_rate, 2300, .7); var room = new Room(_rate, .84f, 3400); float back = 0;
        return x => { d.Put(x + back); float e = l.Next(d.Get(.29)); back = e * .52f; return x * .8f + e * .62f + room.Next(x) * .42f; };
    }

    Func<float, float> Megaphone()
    {
        var h = Filter.High(_rate, 650, .9); var m = Filter.Band(_rate, 1700, 1.4); var l = Filter.Low(_rate, 4200, .8); var d = new Delay(_rate, .2); var env = new Follow(_rate, .004, .18);
        return x => { float g = Math.Min(1, env.Next(x) * 45), y = h.Next(x); y = Math.Clamp(y * 6 + m.Next(x) * 8, -1, 1) * .24f * g; y = l.Next(y); d.Put(y); return y + .28f * d.Get(.085) + .14f * d.Get(.17); };
    }

    Func<float, float> Water()
    {
        var a = Filter.Low(_rate, 700, 2.2); var b = Filter.Low(_rate, 1100, .8); var d = new Delay(_rate, .05); var env = new Follow(_rate, .01, .25); double ph = 0; float bub = 0, soft = 0; double f = 500;
        return x =>
        {
            float e = env.Next(x); d.Put(x); float y = d.Get(.012 + .0055 * Math.Sin(_t * 9.5) + .003 * Math.Sin(_t * 23));
            // Blasen: kurze Töne, die nach oben ziehen, nur solange jemand spricht.
            if (bub < .01f && _rnd.NextDouble() < 9d / _rate && e > .01f) { bub = 1; soft = 0; ph = 0; f = 350 + 500 * _rnd.NextDouble(); }
            bub *= 1 - 22f / _rate; soft = Math.Min(1, soft + 200f / _rate); f *= 1 + 7d / _rate; ph += f / _rate;
            return b.Next(a.Next(y)) * (.95f + .3f * Sin(4.3)) + (float)Math.Sin(2 * Math.PI * ph) * bub * soft * Math.Min(.13f, e * .8f);
        };
    }

    Func<float, float> Drunk()
    {
        var p = new Pitch(_rate); var l = Filter.Low(_rate, 3600, .7); var d = new Delay(_rate, .3);
        return x => { float y = p.Next(x, (float)(.87 + .1 * Math.Sin(_t * 2.1) + .05 * Math.Sin(_t * 5.3))); y = l.Next(y) * (1 + .2f * Sin(.7)); d.Put(y); return y * 1.25f + .22f * d.Get(.13 + .01 * Math.Sin(_t)); };
    }

    /* ---------- Bausteine ---------- */

    /// <summary>Filter zweiter Ordnung nach dem „Audio EQ Cookbook“ von Robert Bristow-Johnson.</summary>
    sealed class Filter
    {
        float _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;
        static Filter Make(double b0, double b1, double b2, double a0, double a1, double a2) => new() { _b0 = (float)(b0 / a0), _b1 = (float)(b1 / a0), _b2 = (float)(b2 / a0), _a1 = (float)(a1 / a0), _a2 = (float)(a2 / a0) };
        static (double cos, double alpha) W(int rate, double f, double q) { double w = 2 * Math.PI * Math.Min(f, rate * .45) / rate; return (Math.Cos(w), Math.Sin(w) / (2 * q)); }
        public static Filter Low(int rate, double f, double q) { var (c, a) = W(rate, f, q); return Make((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Filter High(int rate, double f, double q) { var (c, a) = W(rate, f, q); return Make((1 + c) / 2, -1 - c, (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
        public static Filter Band(int rate, double f, double q) { var (c, a) = W(rate, f, q); return Make(a, 0, -a, 1 + a, -2 * c, 1 - a); }
        public float Next(float x)
        {
            float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            if (Math.Abs(y) < 1e-15f) y = 0; // winzige Restwerte machen den Prozessor langsam
            _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y; return y;
        }
    }

    /// <summary>Folgt der Lautstärke: schnell hoch, langsam runter.</summary>
    sealed class Follow(int rate, double up, double down)
    {
        readonly float _u = (float)(1 - Math.Exp(-1 / (up * rate))), _d = (float)(1 - Math.Exp(-1 / (down * rate))); float _v;
        public float Next(float x) { float a = Math.Abs(x); _v += (a - _v) * (a > _v ? _u : _d); if (_v < 1e-12f) _v = 0; return _v; }
    }

    sealed class Delay
    {
        readonly float[] _b; readonly int _rate; int _p;
        public Delay(int rate, double seconds) { _rate = rate; _b = new float[(int)(seconds * rate) + 4]; }
        public void Put(float x) { _p = (_p + 1) % _b.Length; _b[_p] = x; }
        public float Get(double seconds) { double d = Math.Clamp(seconds * _rate, 0, _b.Length - 3); int i = (int)d; float f = (float)(d - i); return _b[(_p - i + 2 * _b.Length) % _b.Length] * (1 - f) + _b[(_p - i - 1 + 2 * _b.Length) % _b.Length] * f; }
    }

    /// <summary>Kleiner Hall aus vier Kämmen und zwei Allpässen nach Schroeder.</summary>
    sealed class Room
    {
        readonly float[][] _c, _a; readonly int[] _ci = new int[4], _ai = new int[2]; readonly float[] _l = new float[4]; readonly float _keep, _damp;
        public Room(int rate, float keep, double bright)
        {
            _keep = keep; _damp = (float)(1 - Math.Exp(-2 * Math.PI * bright / rate));
            _c = [.. new[] { .0297, .0371, .0411, .0437 }.Select(t => new float[(int)(t * rate)])]; _a = [.. new[] { .005, .0017 }.Select(t => new float[(int)(t * rate)])];
        }
        public float Next(float x)
        {
            float y = 0;
            for (int i = 0; i < 4; i++) { var b = _c[i]; float o = b[_ci[i]]; _l[i] += (o - _l[i]) * _damp; b[_ci[i]] = x + _l[i] * _keep + 1e-18f; _ci[i] = (_ci[i] + 1) % b.Length; y += o; }
            y *= .3f;
            for (int i = 0; i < 2; i++) { var b = _a[i]; float o = b[_ai[i]], z = y + o * .6f; b[_ai[i]] = z; _ai[i] = (_ai[i] + 1) % b.Length; y = o - z * .6f; }
            return y;
        }
    }

    /// <summary>
    /// Ändert die Tonhöhe, ohne die Sprache schneller oder langsamer zu machen. Der Lesezeiger läuft schneller oder langsamer als der Ton
    /// und springt an einer Stelle zurück oder vor, an der die Schwingung gleich aussieht. Der Sprung wird überblendet.
    /// </summary>
    sealed class Pitch
    {
        readonly float[] _b; readonly int _mask, _min, _max, _fade, _near, _far; int _w; double _d, _d2; int _left;
        public Pitch(int rate)
        {
            int n = 1; while (n < rate * .12) n *= 2; _b = new float[n]; _mask = n - 1;
            _fade = (int)(rate * .003); _min = (int)(rate * .001); _near = (int)(rate * .0035); _far = (int)(rate * .018); _max = _min + 2 * _fade + _far + _near; _d = _min + _fade + _far / 2d;
        }
        float At(double d) { int i = (int)d; float f = (float)(d - i); return _b[(_w - i) & _mask] * (1 - f) + _b[(_w - i - 1) & _mask] * f; }
        public float Next(float x, float ratio)
        {
            _w = (_w + 1) & _mask; _b[_w] = x; double step = 1 - ratio; _d += step;
            if (_left > 0)
            {
                _d2 += step; float k = _left-- / (float)_fade, y = At(Math.Max(0, _d2)) * k + At(_d) * (1 - k); return y;
            }
            double need = _fade * Math.Abs(step);
            if (step < 0 && _d < _min + need) Jump(1); else if (step > 0 && _d > _max - need) Jump(-1);
            return At(Math.Max(0, _left > 0 ? _d2 : _d));
        }
        void Jump(int dir)
        {
            int at = (int)_d, len = _fade * 3, best = _near; double top = double.NegativeInfinity;
            for (int lag = _near; lag <= _far; lag += 2)
            {
                int o = at + dir * lag; if (o < _min) break;
                double s = 0, e = 1e-9; for (int i = -Math.Min(Math.Min(at, o), len); i < len; i += 3) { float p = _b[(_w - at - i) & _mask], q = _b[(_w - o - i) & _mask]; s += p * q; e += q * q; }
                s /= Math.Sqrt(e); if (s > top) { top = s; best = lag; }
            }
            _d2 = _d; _d += dir * best; _left = _fade;
        }
    }
}
