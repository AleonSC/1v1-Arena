using System;

/// <summary>
/// What UntilSunriseFilm sounds like, made from nothing: weather, a horror score, and what's heard of the two of them, all ringing round
/// the yard. The trap's snap, the howl, the growl and the heart are made as Sfx makes the game's own. In two halves, music and sounds,
/// so that each can be turned down. No Unity in it beyond its sums: it can be made away from the main thread.
/// </summary>
public sealed class UntilSunriseFilmSound
{
    public const int Rate = 44100;
    /// <summary>Left and right, turn about. The two are played together.</summary>
    public readonly float[] Music, Sounds;

    const float Strike = UntilSunriseFilm.Strike, Build = UntilSunriseFilm.Build, Face = UntilSunriseFilm.Face, Hunt = UntilSunriseFilm.Hunt, Trap = UntilSunriseFilm.Trap,
        Snap = UntilSunriseFilm.Snap, Far = UntilSunriseFilm.Far, Lunge = UntilSunriseFilm.Lunge, Pounce = UntilSunriseFilm.Pounce, Bite = UntilSunriseFilm.Bite, Pull = UntilSunriseFilm.Pull, Title = UntilSunriseFilm.Title, Seconds = UntilSunriseFilm.Seconds;
    static readonly int Length = (int)(Seconds * Rate);

    /// <summary>One half of it: what's near, and what rings out over the yard.</summary>
    sealed class Half { public readonly float[] Dry = new float[Length * 2], Wet = new float[Length * 2]; }

    readonly Half score = new Half(), world = new Half();
    readonly Random luck = new Random(7);

    public static UntilSunriseFilmSound Make() => new UntilSunriseFilmSound();

    UntilSunriseFilmSound()
    {
        Wind();
        foreach (var bolt in UntilSunriseFilm.Bolts) Thunder(bolt.At + 0.02f, bolt.Power);
        Climb();
        Boom(Face, 0.8f);
        Stab(Face, new[] { 50, 56, 62, 63 }, 0.9f, 0.09f);
        Chase();
        Boom(Hunt, 0.45f);
        Add(world, Hunt + 0.05f, Growl(1.1f), 0.55f, 0f, 0.15f);
        Add(world, Hunt + 2.35f, Growl(0.8f), 0.4f, -0.2f, 0.15f);
        Footfalls();
        Pant(Face + 0.1f, Hunt, 0.34f, 0.2f);
        Pant(Hunt, Trap, 0.5f, 0.15f); // the monster's, lower and slower
        for (float at = Hunt + 0.2f; at < Trap; at += 0.42f) Add(world, at, Heart(), 0.4f);
        Add(world, UntilSunriseFilm.Swipe - 0.02f, Fade(Times(Band(Noise(0.3f), 300f, 3000f), t => Pow(Sin(t / 0.6f), 2f))), 0.4f, -0.3f, 0.2f);
        Jaws();
        Pant(Far + 0.05f, Far + 1.2f, 0.36f, 0.18f);
        Distant();
        for (int i = 0; Far + 1.7f + i * 0.72f < Pull + 1.2f; i++)
        {
            float at = Far + 1.7f + i * 0.72f;
            if (at < Lunge || at >= Pull) Add(world, at, Heart(), 0.55f * (1f - i * 0.09f));
        }
        Pant(Far + 2.2f, Lunge + 0.3f, 0.5f, 0.09f, 0.1f);
        Leaps();
        Pant(Pull, Pull + 0.9f, 0.62f, 0.09f, 0.1f);
        Ending();

        Music = Room(score);
        Sounds = Room(world);
        Finish();
    }

    // ---------------------------------------------------------------- the little things it's all made with

    static float Sin(double turns) => (float)Math.Sin(turns * 2 * Math.PI);
    static float Pow(float a, float b) => (float)Math.Pow(Math.Max(0f, a), b);
    static float Env(float t, float fall) => (float)Math.Exp(-t * fall);
    static float Clip(float v, float a = 0f, float b = 1f) => v < a ? a : v > b ? b : v;
    static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69f) / 12f);
    float Between(float a, float b) => a + (b - a) * (float)luck.NextDouble();

    /// <summary>Straight lines between (time, loudness).</summary>
    static float Line(float t, params float[] keys)
    {
        if (t <= keys[0]) return keys[1];
        for (int i = 2; i < keys.Length; i += 2)
            if (t <= keys[i]) return keys[i - 1] + (keys[i + 1] - keys[i - 1]) * (t - keys[i - 2]) / (keys[i] - keys[i - 2]);
        return keys[keys.Length - 1];
    }

    static float[] Wave(float seconds, Func<float, float> of)
    {
        var x = new float[(int)(seconds * Rate)];
        for (int i = 0; i < x.Length; i++) x[i] = of((float)i / Rate);
        return x;
    }

    static float[] Times(float[] x, Func<float, float> by)
    {
        for (int i = 0; i < x.Length; i++) x[i] *= by((float)i / Rate);
        return x;
    }

    static float[] Plus(float[] x, float[] more, float much = 1f)
    {
        for (int i = 0; i < x.Length && i < more.Length; i++) x[i] += more[i] * much;
        return x;
    }

    static float[] Fade(float[] x, float inn = 0.01f, float tail = 0.05f)
    {
        int a = Math.Max(1, (int)(inn * Rate)), b = Math.Max(1, (int)(tail * Rate));
        for (int i = 0; i < a && i < x.Length; i++) x[i] *= (float)i / a;
        for (int i = 0; i < b && i < x.Length; i++) x[x.Length - 1 - i] *= (float)i / b;
        return x;
    }

    /// <summary>A tone whose pitch may move.</summary>
    static float[] Tone(float seconds, Func<float, float> hz)
    {
        double at = 0;
        return Wave(seconds, t => { at += hz(t) / Rate; return Sin(at); });
    }

    static float[] Saw(float seconds, Func<float, float> hz)
    {
        double at = 0;
        return Wave(seconds, t => { at += hz(t) / Rate; return (float)(2 * (at - Math.Floor(at)) - 1); });
    }

    float[] Noise(float seconds)
    {
        var x = new float[(int)(seconds * Rate)];
        for (int i = 0; i < x.Length; i += 2) // two at a time, bell-shaped
        {
            double r = Math.Sqrt(-2 * Math.Log(1 - luck.NextDouble())), a = 2 * Math.PI * luck.NextDouble();
            x[i] = (float)(r * Math.Cos(a));
            if (i + 1 < x.Length) x[i + 1] = (float)(r * Math.Sin(a));
        }
        return x;
    }

    /// <summary>One second-order filter.</summary>
    static void Pass(float[] x, float hz, float q, bool high)
    {
        double w = 2 * Math.PI * Math.Min(hz, Rate * 0.45f) / Rate, alpha = Math.Sin(w) / (2 * q), cos = Math.Cos(w), a0 = 1 + alpha;
        double b1 = (high ? -(1 + cos) : 1 - cos) / a0, b0 = Math.Abs(b1) / 2, a1 = -2 * cos / a0, a2 = (1 - alpha) / a0;
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double v = x[i], y = b0 * v + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = v; y2 = y1; y1 = y;
            x[i] = (float)y;
        }
    }

    /// <summary>Keeps low..high Hz (0: no limit), and brings what's left up to full. Changes x.</summary>
    static float[] Band(float[] x, float low, float high)
    {
        if (low > 0f) { Pass(x, low, 0.5412f, true); Pass(x, low, 1.3066f, true); }
        if (high > 0f) { Pass(x, high, 0.5412f, false); Pass(x, high, 1.3066f, false); }
        float peak = 1e-9f;
        foreach (float v in x) peak = Math.Max(peak, Math.Abs(v));
        for (int i = 0; i < x.Length; i++) x[i] /= peak;
        return x;
    }

    /// <summary>pan: -1 left, 1 right. room: how much of it rings out over the yard.</summary>
    static void Add(Half to, float at, float[] sound, float gain, float pan = 0f, float room = 0f)
    {
        int from = (int)(at * Rate);
        float left = gain * (float)Math.Sqrt((1f - pan) / 2f) * 1.414f, right = gain * (float)Math.Sqrt((1f + pan) / 2f) * 1.414f, near = 1f - room * 0.6f;
        for (int i = 0; i < sound.Length && from + i < Length; i++)
        {
            int k = (from + i) * 2;
            float l = sound[i] * left, r = sound[i] * right;
            to.Dry[k] += l * near; to.Dry[k + 1] += r * near;
            to.Wet[k] += l * room; to.Wet[k + 1] += r * room;
        }
    }

    /// <summary>Bowed strings, several a little apart. bend: semitones it climbs on the way.</summary>
    static float[] Strings(int note, float seconds, float bright, float wobble = 5.5f, int voices = 5, float bend = 0f)
    {
        var y = new float[(int)(seconds * Rate)];
        double climb = Math.Pow(2, bend / 12.0 / Math.Max(1, y.Length));
        for (int k = 0; k < voices; k++)
        {
            double at = 0, hz = Hz(note);
            for (int i = 0; i < y.Length; i++)
            {
                float t = (float)i / Rate;
                double drift = 1 + 0.004 * (k - voices / 2) + 0.003 * Math.Sin(2 * Math.PI * (wobble + k * 0.31) * t + k * 2.1);
                at += hz * drift / Rate;
                hz *= climb;
                y[i] += (float)(2 * (at - Math.Floor(at)) - 1);
            }
        }
        return Band(y, 60f, bright);
    }

    // ---------------------------------------------------------------- weather

    void Wind()
    {
        for (int side = 0; side < 2; side++)
        {
            float[] low = Band(Noise(Seconds), 80f, 420f), high = Band(Noise(Seconds), 450f, 1100f);
            for (int i = 0; i < Length && i < low.Length; i++)
            {
                float t = (float)i / Rate, gust = Pow(Clip((float)Math.Sin(2 * Math.PI * 0.17 * t + 1 + side)), 2f);
                float level = Line(t, 0f, 0f, 0.6f, 0.1f, Strike, 0.09f, Face - 0.05f, 0.09f, Face, 0.03f, Trap - 0.02f, 0.03f, Trap, 0.015f, Snap + 0.3f, 0.02f, Far, 0.07f, Pull, 0.1f, Title, 0.06f, Seconds - 0.2f, 0f);
                world.Dry[i * 2 + side] += (low[i] * (0.6f + 0.4f * (float)Math.Sin(2 * Math.PI * 0.11 * t + side * 2)) + 0.45f * high[i] * gust) * level;
            }
        }
    }

    void Thunder(float at, float power)
    {
        var crack = Times(Band(Noise(3.4f), 900f, 9000f), t => Env(t, 16f) + (t > 0.09f ? 0.5f * Env(t - 0.09f, 30f) : 0f));
        var tear = Times(Band(Noise(3.4f), 200f, 2500f), t => Env(t, 7f) * (0.5f + 0.5f * Math.Abs((float)(Math.Sin(t * 61) * Math.Sin(t * 23)))));
        var roll = Times(Band(Noise(3.4f), 25f, 170f), t => Env(t, 1.3f) * (0.55f + 0.45f * (float)Math.Sin(t * 11 + 3 * Math.Sin(t * 4.3))) * Math.Min(1f, t * 12f));
        var all = Plus(Plus(Times(crack, t => 0.55f), tear, 0.4f), roll, 0.85f);
        Add(world, at, Fade(all, 0.001f, 0.8f), power * 0.8f, Between(-0.3f, 0.3f), 0.35f);
    }

    // ---------------------------------------------------------------- the game's own

    float[] Jaws()
    {
        const float s = Snap;
        var snap = Plus(Times(Band(Noise(0.5f), 0f, 12000f), t => Env(t, 55f)), Wave(0.5f, t => (Sin(1240 * t) + Sin(1870 * t) * 0.7f + Sin(2930 * t) * 0.4f) * Env(t, 13f) * 0.28f + Sin(120 * t) * Env(t, 25f) * 0.6f));
        Add(world, s, Fade(snap, 0.0005f, 0.02f), 1.25f, 0f, 0.3f);
        Add(world, s, Fade(Times(Band(Noise(0.12f), 2000f, 12000f), t => Env(t, 40f)), 0.0005f, 0.02f), 0.6f);
        var ring = Wave(1.8f, t => (Sin(623 * t) + 0.6f * Sin(1547 * t) + 0.45f * Sin(2381 * t) + 0.3f * Sin(3917 * t)) * Env(t, 3.2f));
        Add(world, s + 0.01f, Fade(ring, 0.002f, 0.2f), 0.16f, 0.1f, 0.5f);
        for (int k = 0; k < 34; k++) // the chain
        {
            float at = s + 0.06f + 2.2f * Pow((float)luck.NextDouble(), 1.4f), pitch = Between(1800f, 5200f);
            var link = Times(Plus(Wave(0.09f, t => Sin(pitch * t)), Band(Noise(0.09f), 3000f, 9000f), 0.6f), t => Env(t, 55f));
            Add(world, at, link, Between(0.03f, 0.1f), Between(-0.3f, 0.5f), 0.25f);
        }
        Boom(s, 0.5f, 0.3f);
        Stab(s + 0.02f, new[] { 61, 62, 68, 73, 74 }, 1.3f, 0.085f);
        Screech(s + 0.12f);
        var howl = Howl(0.82f);
        for (int i = 0; i < howl.Length; i++) howl[i] = (float)Math.Tanh(howl[i] * 2.6f) * 0.7f;
        var rough = Band(Noise(howl.Length / (float)Rate), 100f, 600f);
        for (int i = 0; i < howl.Length && i < rough.Length; i++) howl[i] += rough[i] * Math.Abs(howl[i]) * 0.5f;
        Add(world, s + 0.6f, Fade(howl, 0.02f, 0.3f), 0.62f, 0f, 0.3f);
        Add(world, s + 0.35f, Growl(0.7f), 0.5f, Between(-0.2f, 0.2f), 0.2f);
        Add(world, s + 1.9f, Growl(0.7f), 0.4f, Between(-0.2f, 0.2f), 0.2f);
        Add(world, s + 2.45f, Growl(0.7f), 0.3f, Between(-0.2f, 0.2f), 0.2f);
        return howl;
    }

    float[] Howl(float pitch)
    {
        double turns = 0;
        var y = Wave(2.6f / pitch, t =>
        {
            float u = t * pitch;
            float hz = (u < 0.7f ? 210f + 220f * u / 0.7f : 430f - 180f * Clip((u - 0.7f) / 1.9f)) * pitch * (1f + 0.012f * (float)Math.Sin(2 * Math.PI * 6.2 * t) * Clip((u - 0.5f) * 2f));
            turns += hz / Rate;
            return Sin(turns) + 0.35f * Sin(turns * 2) + 0.16f * Sin(turns * 3);
        });
        Plus(y, Band(Noise(2.6f / pitch), 0f, 1800f), 0.12f);
        return Times(y, t => Pow((float)Math.Sin(Math.PI * Pow(Clip(t * pitch / 2.6f), 0.7f)), 1f) * 0.6f);
    }

    float[] Growl(float seconds)
    {
        var y = Plus(Times(Saw(seconds, t => 88f - 42f * t / seconds), t => 0.5f), Band(Noise(seconds), 0f, 900f), 0.7f);
        return Times(y, t => (0.55f + 0.45f * Sin(27 * t)) * Pow((float)Math.Sin(Math.PI * Pow(t / seconds, 0.6f)), 1f) * 0.8f);
    }

    static float[] Heart()
    {
        var first = Times(Tone(0.42f, t => 68f - 57f * t), t => Env(t, 20f));
        var second = Times(Tone(0.42f, t => Clip(60f - 90f * (t - 0.2f), 40f, 60f)), t => t > 0.2f ? Env(t - 0.2f, 22f) * 0.8f : 0f);
        return Plus(first, second);
    }

    // ---------------------------------------------------------------- the two of them

    float[] Step(bool heavy)
    {
        var y = Times(Band(Noise(0.22f), 40f, heavy ? 260f : 700f), t => Env(t, heavy ? 26f : 40f));
        Plus(y, Times(Tone(0.22f, t => (heavy ? 70f : 120f) - 100f * t), t => Env(t, 22f) * (heavy ? 1f : 0.4f)));
        return Plus(y, Times(Band(Noise(0.22f), 1500f, 6000f), t => Env(t, 60f) * 0.18f)); // grass and grit
    }

    void Pant(float begin, float end, float every, float gain, float pan = 0f)
    {
        bool breathes = true; // out, then in
        for (float at = begin; at < end - every * 0.5f; at += every, breathes = !breathes)
        {
            float length = every * 0.82f;
            var breath = Times(Band(Noise(length), 350f, breathes ? 2400f : 1680f), t => Pow((float)Math.Sin(Math.PI * t / length), breathes ? 1.3f : 2f));
            Add(world, at + Between(-0.02f, 0.02f), breath, gain * (breathes ? 1f : 0.7f), pan, 0.08f);
        }
    }

    void Footfalls()
    {
        foreach (var (at, monster) in UntilSunriseFilm.Footfalls())
        {
            if (!monster)
            {
                if (at >= Face && at < Hunt) Add(world, at, Step(false), 0.34f, Between(-0.25f, 0.25f), 0.1f);
                else if (at >= Hunt && at < Trap) Add(world, at, Step(false), 0.16f, Between(-0.15f, 0.15f), 0.2f);
                else if (at >= Far && at < Far + 2.3f) Add(world, at, Step(false), 0.3f, Between(-0.2f, 0.2f), 0.15f);
            }
            else if (at >= Hunt && at < Trap) Add(world, at, Step(true), 0.6f, Between(-0.3f, 0.3f), 0.1f);
            else if (at >= Trap && at < Snap - 0.04f) Add(world, at, Step(true), 0.2f + 0.5f * (at - Trap) / (Snap - Trap), 0.35f, 0.15f);
        }
    }

    // ---------------------------------------------------------------- the score

    void Boom(float at, float gain, float room = 0.45f)
    {
        var low = Times(Tone(2.6f, t => 30f + 62f * Env(t, 6f)), t => Env(t, 1.7f));
        Plus(low, Times(Band(Noise(2.6f), 30f, 900f), t => Env(t, 13f)), 0.7f);
        Add(score, at, Fade(low, 0.002f, 0.5f), gain, 0f, room);
    }

    void Stab(float at, int[] notes, float seconds, float gain)
    {
        for (int k = 0; k < notes.Length; k++)
            Add(score, at, Fade(Times(Strings(notes[k], seconds, 3200f, 6.5f), t => Env(t, 2.6f)), 0.004f, 0.2f), gain, ((float)k / Math.Max(1, notes.Length - 1) - 0.5f) * 1.2f, 0.4f);
    }

    /// <summary>From the first bolt to the cut: a floor of cellos, then strings that shake and climb, a heart that hurries, and air rushing in.</summary>
    void Climb()
    {
        float seconds = Face - Strike;
        var floor = Plus(Plus(Strings(26, seconds, 240f, 0.7f), Strings(33, seconds, 320f, 0.9f), 0.5f), Wave(seconds, t => Sin(Hz(26) * t)), 0.8f);
        Add(score, Strike, Fade(Times(floor, t => Line(t, 0f, 0f, 1.5f, 0.35f, Build - Strike, 0.55f, seconds, 1f)), 0.5f, 0.01f), 0.2f, 0f, 0.2f);

        seconds = Face - Build;
        double turns = 0;
        var tremble = Wave(seconds, t => { turns += (9f + 7f * t / seconds) / Rate; return 0.62f + 0.38f * Math.Sign(Math.Sin(2 * Math.PI * turns)); });
        var smooth = new float[tremble.Length]; // the edges taken off
        float sum = 0f;
        for (int i = 0; i < tremble.Length + 150; i++)
        {
            if (i < tremble.Length) sum += tremble[i];
            if (i >= 300) sum -= tremble[i - 300];
            if (i >= 150) smooth[i - 150] = sum / 300f;
        }
        int[] cluster = { 50, 51, 57, 63, 68, 74 };
        for (int k = 0; k < cluster.Length; k++)
        {
            var y = Strings(cluster[k], seconds, 1400f + 500f * k, 5f + k * 0.4f, 4, 7f + k * 0.6f);
            float comes = k * 0.42f;
            for (int i = 0; i < y.Length; i++)
            {
                float t = (float)i / Rate;
                y[i] *= (Pow(t / seconds, 2f) * 0.92f + 0.08f) * smooth[i] * Clip(t - comes);
            }
            Add(score, Build, Fade(y, 0.05f, 0.012f), 0.1f, (k / 5f - 0.5f) * 1.4f, 0.3f);
        }
        var rush = new float[(int)(seconds * Rate)];
        (float, float)[] bands = { (200f, 600f), (500f, 1500f), (1200f, 3600f), (3000f, 9000f) };
        for (int i = 0; i < bands.Length; i++)
        {
            var air = Band(Noise(seconds), bands[i].Item1, bands[i].Item2);
            int which = i;
            Plus(rush, Times(air, t => Env((float)Math.Pow(t / seconds * 3.2f - which, 2), 1.4f) * Pow(t / seconds, 2.5f)));
        }
        Add(score, Build, Fade(rush, 0.05f, 0.008f), 0.34f, 0f, 0.2f);
        for (float at = Build, gap = 0.92f; at < Face - 0.12f; at += gap, gap = Math.Max(0.27f, gap * 0.82f))
            Add(world, at, Heart(), 0.35f + 0.45f * (at - Build) / seconds, 0f, 0.05f);
    }

    /// <summary>The run: low strings sawing and a drum under them, thicker once it's the monster looking.</summary>
    void Chase()
    {
        const float beat = 60f / 152f;
        int[] line = { 38, 38, 39, 38, 38, 38, 41, 39 };
        float at = Face;
        for (int i = 0; at < Trap - 0.02f; i++, at += beat * 0.5f)
        {
            int note = line[i % 8];
            float hard = i % 2 == 0 ? 1f : 0.7f;
            Add(score, at, Fade(Times(Strings(note, beat * 0.48f, 1100f, 6f, 6), t => Env(t, 7f)), 0.006f, 0.03f), 0.24f * hard, -0.3f, 0.2f);
            Add(score, at, Fade(Times(Strings(note - 12, beat * 0.48f, 600f, 6f, 4), t => Env(t, 6f)), 0.006f, 0.03f), 0.2f * hard, 0.3f, 0.15f);
            if (i % 2 == 0) Boom(at, at < Hunt ? 0.17f : 0.26f, 0.2f);
            else if (at >= Hunt) Add(score, at + beat * 0.25f, Fade(Strings(note + 24, beat * 0.2f, 3500f, 7f, 4), 0.004f, 0.04f), 0.07f, 0.5f, 0.3f);
        }
        float seconds = Trap - Hunt;
        int[] high = { 62, 63, 69 };
        for (int k = 0; k < high.Length; k++)
            Add(score, Hunt, Fade(Times(Strings(high[k], seconds, 2600f, 6f, 4, 2f), t => 0.2f + 0.8f * Pow(t / seconds, 2f)), 0.3f, 0.008f), 0.085f, (k - 1) * 0.6f, 0.3f);
    }

    void Screech(float at)
    {
        Func<float, float> hz = t => 520f + 900f * Math.Min(t * 6f, 1f) - 500f * t + 70f * (float)Math.Sin(2 * Math.PI * 31 * t);
        var y = Plus(Plus(Times(Saw(0.75f, hz), t => 0.6f), Saw(0.75f, t => hz(t) * 1.053f), 0.5f), Band(Noise(0.75f), 1200f, 6000f), 0.8f);
        Band(y, 300f, 5000f);
        for (int i = 0; i < y.Length; i++) y[i] = (float)Math.Tanh(y[i] * 3f) * Env((float)i / Rate, 3.2f);
        Add(world, at, Fade(y, 0.006f, 0.1f), 0.3f, 0.05f, 0.35f);
    }

    /// <summary>The howl, from the other side of the chapel: mostly what comes back off the walls.</summary>
    void Distant()
    {
        var cry = Band(Howl(0.86f), 100f, 1100f);
        var echo = Band((float[])cry.Clone(), 100f, 700f);
        Add(world, Far + 1.1f, Fade(cry, 0.15f, 0.3f), 0.15f, -0.55f, 0.95f);
        Add(world, Far + 1.55f, Fade(echo, 0.2f, 0.3f), 0.06f, 0.5f, 1f);
    }

    /// <summary>Out of the chapel: a breath caught, everything at once, and then nothing.</summary>
    void Leaps()
    {
        Add(world, Lunge + 0.05f, Growl(0.5f), 0.22f, 0.15f, 0.4f); // from in the dark
        Add(world, Pounce - 0.2f, Fade(Times(Band(Noise(0.2f), 600f, 3500f), t => t / 0.2f), 0.02f, 0.01f), 0.25f); // a gasp
        Boom(Pounce, 0.9f, 0.35f);
        Stab(Pounce, new[] { 61, 62, 68, 73, 74, 80 }, 0.8f, 0.1f);
        Screech(Pounce);
        var roar = Growl(Bite - Pounce + 0.1f);
        for (int i = 0; i < roar.Length; i++) roar[i] = (float)Math.Tanh(roar[i] * 3f);
        Add(world, Pounce, roar, 0.55f, 0.1f, 0.2f);
        float length = Bite - Pounce;
        Add(world, Pounce, Fade(Times(Band(Noise(length), 250f, 2500f), t => Pow(t / length, 2f)), 0.02f, 0.01f), 0.45f, 0f, 0.15f); // the air it moves
        Add(world, Bite, Fade(Times(Band(Noise(0.4f), 0f, 9000f), t => Env(t, 28f)), 0.0005f, 0.02f), 1.1f, 0f, 0.1f);
        Boom(Bite, 0.55f, 0.2f);
    }

    void Ending()
    {
        float seconds = Title - Pull + 0.2f;
        int[] pad = { 38, 45, 50, 53, 57 };
        for (int k = 0; k < pad.Length; k++)
            Add(score, Pull - 0.2f, Fade(Times(Strings(pad[k], seconds, 1500f, 4.6f, 6), t => 0.45f + 0.55f * Pow(t / seconds, 1.6f)), 1f, 0.012f), 0.12f, (k / 4f - 0.5f) * 1.2f, 0.4f);
        Add(score, Far + 2f, Fade(Strings(86, Title - Far - 2f, 4000f, 5f, 3), 1.6f, 0.4f), 0.035f, 0.2f, 0.5f); // one thin high note
        Boom(Title, 0.85f, 0.5f);
        seconds = Seconds - Title;
        int[] chord = { 26, 38, 45, 50, 51, 62, 65 };
        for (int k = 0; k < chord.Length; k++)
            Add(score, Title, Fade(Times(Strings(chord[k], seconds, chord[k] < 60 ? 1700f : 2600f, 5f, 6), t => 0.3f + 0.7f * Env(t, 1f)), 0.008f, 1.4f), 0.085f, (k / 6f - 0.5f) * 1.3f, 0.45f);
        // A bell.
        var bell = Wave(3f, t => 0f);
        foreach (var (ratio, much, fall) in new[] { (0.5f, 0.6f, 0.7f), (1f, 1f, 1f), (1.19f, 0.7f, 1.3f), (1.5f, 0.5f, 1.6f), (2f, 0.45f, 2f), (2.74f, 0.3f, 2.6f), (4.07f, 0.18f, 3.5f) })
            Plus(bell, Wave(3f, t => Sin(146.8f * ratio * t) * Env(t, fall)), much);
        Fade(bell, 0.003f, 0.5f);
        Add(score, Title, bell, 0.3f, 0f, 0.6f);
        Add(score, Title + 2f, bell, 0.17f, 0f, 0.6f);
    }

    // ---------------------------------------------------------------- the room, and the reel

    /// <summary>The yard rings: a bank of echoes on each side, dying away over three seconds or so.</summary>
    static float[] Ring(float[] x, int side)
    {
        var y = new float[x.Length];
        foreach (int length in new[] { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 })
        {
            var line = new float[length + side * 23];
            float back = (float)Math.Exp(-2.4 * line.Length / Rate);
            for (int i = 0, k = 0; i < x.Length; i++, k = (k + 1) % line.Length)
            {
                float v = line[k];
                y[i] += v;
                line[k] = x[i] + v * back;
            }
        }
        foreach (int length in new[] { 556, 441, 341, 225 }) // and smeared, so no echo is heard by itself
        {
            var line = new float[length + side * 23];
            for (int i = 0, k = 0; i < y.Length; i++, k = (k + 1) % line.Length)
            {
                float old = line[k], v = y[i] + old * 0.5f;
                line[k] = v;
                y[i] = old - v * 0.5f;
            }
        }
        return y;
    }

    static float[] Room(Half half)
    {
        var all = new float[Length * 2];
        for (int side = 0; side < 2; side++)
        {
            var wet = new float[Length];
            for (int i = 0; i < Length; i++) wet[i] = half.Wet[i * 2 + side];
            Pass(wet, 90f, 0.707f, true);
            Pass(wet, 4200f, 0.707f, false);
            // As loud as what goes in: measured with a single click.
            var click = new float[Rate * 4];
            click[0] = 1f;
            Pass(click, 90f, 0.707f, true);
            Pass(click, 4200f, 0.707f, false);
            double energy = 0;
            foreach (float v in Ring(click, side)) energy += (double)v * v;
            float level = (float)(0.62 / Math.Sqrt(energy));
            var rung = Ring(wet, side);
            for (int i = 0; i < Length; i++)
            {
                int k = i * 2 + side;
                all[k] = half.Dry[k] + half.Wet[k] * 0.45f + rung[i] * level;
            }
        }
        return all;
    }

    void Finish()
    {
        float peak = 1e-4f;
        for (int i = 0; i < Length; i++)
        {
            float t = (float)i / Rate;
            // The one moment of nearly nothing, just before the jaws shut: the ring of what went before is cut off with it.
            float level = Line(t, 0f, 1f, Trap - 0.01f, 1f, Trap + 0.02f, 0.45f, Snap - 0.01f, 0.6f, Snap, 1f,
                               Lunge - 0.01f, 1f, Lunge + 0.02f, 0.45f, Pounce - 0.01f, 0.45f, Pounce, 1f, Bite + 0.12f, 1f, Bite + 0.18f, 0.08f, Pull - 0.05f, 0.08f, Pull + 0.2f, 1f,
                               Seconds, 1f) * Clip((Seconds - t) / 0.7f);
            for (int k = i * 2; k < i * 2 + 2; k++)
            {
                float sum = (Music[k] + Sounds[k]) * level, round = (float)Math.Tanh(sum * 1.15f), by = Math.Abs(sum) > 1e-6f ? round / sum * level : 1.15f * level;
                Music[k] *= by; Sounds[k] *= by;
                peak = Math.Max(peak, Math.Abs(round));
            }
        }
        for (int i = 0; i < Music.Length; i++) { Music[i] *= 0.93f / peak; Sounds[i] *= 0.93f / peak; }
    }
}
