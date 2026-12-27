using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Foam
{
    /// <summary>What Sold Separately can sound like. The first two go on and on.</summary>
    public enum Noise { Yard, Whine, Pop, Thwack, Ding, Whiz, Fence, Grass, Splash, Click, Load, Whirl, Grab, Plant, Dodge, Slow, Go, Buzz, Tape, Win, Boing, Prize, Clang, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played: springs, plastic and foam, outside, with hardly any room round them.</summary>
    public static class FoamSounds
    {
        internal const int Rate = 32000;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Noise.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Noise)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Noise n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Sold Separately " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        const double Round = 2 * Math.PI;
        internal static float Sin(double phase) => (float)Math.Sin(phase * Round);
        internal static float Saw(double p) => (float)(2 * (p - Math.Floor(p)) - 1);
        internal static float Exp(double v) => (float)Math.Exp(v);
        internal static float Hz(double note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

        /// <summary>A band of sound that rings.</summary>
        internal struct Ringing
        {
            float low, band; readonly int rate;
            public Ringing(int rate) { low = band = 0f; this.rate = rate; }
            public float Run(float v, float hz, float sharp, bool lows = false)
            {
                float f = 2f * (float)Math.Sin(Math.PI * Math.Min(hz, rate * 0.16f) / rate);
                low += f * band; float high = v - low - band / sharp; band += f * high;
                return lows ? low : band;
            }
        }

        /// <summary>So many seconds, from a sum that knows the time. slap: how much of it comes back off the fence, a moment later.</summary>
        static float[] Of(float seconds, Func<float, float> at, float slap, float loud)
        {
            int n = (int)(Rate * seconds), late = (int)(Rate * 0.043f), tail = slap > 0f ? late * 3 : 0;
            var v = new float[n + tail];
            for (int i = 0; i < n; i++) v[i] = at(i / (float)Rate) * Math.Min(1f, (n - i) / 200f);
            if (slap > 0f)
            {
                float dull = 0f;
                for (int i = late; i < v.Length; i++) { dull += (v[i - late] - dull) * 0.35f; v[i] += dull * slap; }
                for (int i = 0; i < 400; i++) v[v.Length - 1 - i] *= i / 400f;
            }
            return Level(v, loud);
        }

        static float[] Level(float[] v, float to)
        {
            float peak = 1e-4f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i]); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        static float[] Closed(float[] raw, int n)
        {
            int over = raw.Length - n;
            var o = new float[n];
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return o;
        }

        internal static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            Ringing a = new Ringing(Rate), b = new Ringing(Rate), c = new Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            switch (what)
            {
                case Noise.Yard: return Yard(rng);
                case Noise.Whine: // a spring that is wound as far as it goes
                {
                    var o = new float[Rate];
                    for (int i = 0; i < Rate; i++) { double t = i * (double)dt; o[i] = (Sin(1320 * t) + 0.5f * Sin(1980 * t + 0.1) + 0.3f * Sin(2643 * t)) * (0.75f + 0.25f * Sin(17 * t)); }
                    return Level(o, 0.6f);
                }
                case Noise.Pop: // the piston, the air behind the dart, and the spring that goes on for a moment
                    return Of(0.26f, t =>
                    {
                        p += (90 + 620 * Exp(-t * 60)) * dt; q += (640 - 380 * Exp(-t * 30)) * dt;
                        return Sin(p) * Exp(-t * 32) * 1.5f + a.Run(Hiss(), 1500 + 2600 * Exp(-t * 60), 1.4f) * Exp(-t * 42) * 1.3f
                            + b.Run(Hiss(), 3600, 5f) * Exp(-t * 85) * 0.8f + (Sin(q) + 0.5f * Sin(q * 2.76)) * Exp(-t * 26) * 0.16f * (0.6f + 0.4f * Sin(48 * t));
                    }, 0.30f, 0.95f);
                case Noise.Thwack: // foam on a T-shirt
                    return Of(0.24f, t =>
                    {
                        p += (110 + 420 * Exp(-t * 48)) * dt;
                        return Sin(p) * Exp(-t * 26) * 1.7f + a.Run(Hiss(), 1100, 1.1f) * Exp(-t * 60) * 1.7f + b.Run(Hiss(), 3000, 1.5f) * Exp(-t * 120) * 0.9f;
                    }, 0.18f, 0.95f);
                case Noise.Ding:
                    return Of(0.55f, t => (Sin(1046.5 * t) + 0.45f * Sin(2093 * t) + 0.25f * Sin(3140 * t + 0.2)) * Exp(-t * 9) * Math.Min(1f, t * 400), 0.12f, 0.6f);
                case Noise.Whiz:
                    return Of(0.50f, t =>
                    {
                        float u = (t - 0.15f) * 11f, by = 1f / (1f + u * u), f = 1f - 0.5f * (float)(Math.Atan(u) / Math.PI + 0.5);
                        p += 760 * f * dt;
                        return by * (a.Run(Hiss(), 2700 * f, 2.6f) * 1.4f + Sin(p + 0.02 * Sin(90 * t)) * 0.30f);
                    }, 0f, 0.85f);
                case Noise.Fence: // it bounces off a board
                    return Of(0.22f, t => { p += (190 + 160 * Exp(-t * 60)) * dt; return Sin(p) * Exp(-t * 34) + 0.5f * Sin(612 * t) * Exp(-t * 46) + a.Run(Hiss(), 1600, 1.2f) * Exp(-t * 95) * 0.8f; }, 0.2f, 0.7f);
                case Noise.Grass:
                    return Of(0.20f, t => a.Run(Hiss(), 2600 - 1200 * Math.Min(1f, t * 6), 0.9f) * (Exp(-t * 34) + 0.35f * Exp(-Math.Abs(t - 0.07f) * 70)) + Sin(130 * t) * Exp(-t * 60) * 0.7f, 0f, 0.45f);
                case Noise.Splash:
                {
                    var when = new float[26]; var note = new float[26];
                    for (int i = 0; i < 26; i++) { when[i] = (float)rng.NextDouble() * 0.4f; note[i] = 500 + 1500 * (float)rng.NextDouble(); }
                    return Of(0.7f, t =>
                    {
                        float v = a.Run(Hiss(), 1500 + 1200 * Exp(-t * 9), 1f) * Exp(-t * 12) * 0.9f;
                        for (int i = 0; i < 26; i++) { float u = t - when[i]; if (u > 0f && u < 0.08f) v += Sin((note[i] + 4000 * u) * u) * Exp(-u * 70) * 0.4f; }
                        return v;
                    }, 0.1f, 0.7f);
                }
                case Noise.Click:
                    return Of(0.09f, t => (a.Run(Hiss(), 2900, 4f) * Exp(-t * 180) + Sin(410 * t) * Exp(-t * 90) * 0.6f) * (t < 0.03f ? 1f : 0.7f) + (t > 0.045f ? b.Run(Hiss(), 2100, 5f) * Exp(-(t - 0.045f) * 200) * 0.7f : 0f), 0f, 0.7f);
                case Noise.Load: // in it goes, and the drum clicks on
                    return Of(0.13f, t => a.Run(Hiss(), 900 + 2400 * t / 0.05f * (t < 0.05f ? 1f : 0f), 2f) * (t < 0.05f ? t * 14f : 0f) + (t > 0.05f ? b.Run(Hiss(), 2500, 6f) * Exp(-(t - 0.05f) * 110) * 1.4f + Sin(760 * t) * Exp(-(t - 0.05f) * 60) * 0.5f : 0f), 0.12f, 0.75f);
                case Noise.Whirl:
                    return Of(0.80f, t => { float turn = 0.5f + 0.5f * Sin(t * 3.4 - 0.25), bow = Math.Min(1f, t * 10) * Math.Min(1f, (0.80f - t) * 5); return a.Run(Hiss(), 420 + 1300 * turn, 1.9f) * (0.25f + 0.75f * turn) * bow; }, 0f, 0.55f);
                case Noise.Grab: // a lot of plastic in two hands
                    return Of(0.28f, t => { p += (95 + 160 * Exp(-t * 40)) * dt; float u = t - 0.05f; return Sin(p) * Exp(-t * 26) * 1.2f + a.Run(Hiss(), 1700, 2.4f) * Exp(-t * 60) * 1.2f + (u > 0f ? b.Run(Hiss(), 2700, 5f) * Exp(-u * 75) + Sin(520 * u) * Exp(-u * 40) * 0.4f : 0f); }, 0.2f, 0.85f);
                case Noise.Plant: // sneakers
                    return Of(0.20f, t => { p += (820 + 700 * t / 0.2f) * dt; return a.Run(Hiss(), 700, 1f) * Exp(-t * 36) + (Saw(p) * 0.16f + a.Run(Hiss(), 2300, 6f) * 0.5f) * (float)Math.Sin(Math.PI * Math.Min(1f, t / 0.11f)) * (t < 0.11f ? 1f : 0f); }, 0f, 0.5f);
                case Noise.Dodge:
                    return Of(0.40f, t => { float u = Math.Min(1f, t / 0.40f), bow = (float)Math.Sin(Math.PI * Math.Pow(u, 0.6)); return a.Run(Hiss(), 380 + 1900 * bow, 2f) * bow + (t > 0.24f ? Sin(85 * (t - 0.24f)) * Exp(-(t - 0.24f) * 30) * 0.9f : 0f); }, 0f, 0.6f);
                case Noise.Slow: // the tape is held back with a finger
                    return Of(0.85f, t => { p += (40 + 300 * Exp(-t * 5)) * dt; float bow = Math.Min(1f, t * 25) * Exp(-t * 3.6); return Sin(p) * bow * 1.3f + Saw(p * 1.5) * bow * 0.15f + a.Run(Hiss(), 200 + 2600 * Exp(-t * 7), 2.4f) * bow * 0.7f; }, 0f, 0.8f);
                case Noise.Go: // a coach's whistle, with a pea in it
                    return Of(0.42f, t => { float bow = Math.Min(1f, t * 90) * Math.Min(1f, (0.42f - t) * 14); p += (2350 + 130 * Sin(34 * t)) * dt; return (Sin(p) + 0.35f * Sin(p * 1.17) + a.Run(Hiss(), 2500, 2.5f) * 0.5f) * bow * (0.70f + 0.30f * Sin(34 * t + 0.3)); }, 0.25f, 0.5f);
                case Noise.Buzz:
                    return Of(0.75f, t => { float bow = Math.Min(1f, t * 60) * Math.Min(1f, (0.75f - t) * 14); return b.Run(Saw(146 * t) + Saw(147.5 * t) + 0.7f * Saw(110 * t), 1300, 1.2f, true) * bow * 0.6f; }, 0.1f, 0.6f);
                case Noise.Tape: // the heads let go of it and take hold again
                    return Of(0.55f, t =>
                    {
                        p += (70 + 900 * Exp(-Math.Abs(t - 0.22f) * 16)) * dt;
                        float knock = Exp(-t * 80) + (t > 0.42f ? Exp(-(t - 0.42f) * 90) * 0.9f : 0f);
                        return a.Run(Hiss(), 900, 1.6f) * knock * 1.6f + Sin(120 * t) * knock + (Saw(p) * 0.12f + b.Run(Hiss(), 5200, 1f) * 0.40f) * Math.Min(1f, t * 20) * Math.Min(1f, Math.Max(0f, 0.45f - t) * 12);
                    }, 0f, 0.7f);
                case Noise.Win: // what every toy commercial ends on
                {
                    double[] when = { 0, 0.12, 0.24, 0.42 };
                    double[][] chord = { new double[] { 60, 64, 67 }, new double[] { 60, 64, 67 }, new double[] { 65, 69, 72 }, new double[] { 67, 71, 74, 79 } };
                    return Of(2.0f, t =>
                    {
                        float v = 0f;
                        for (int k = 0; k < 4; k++)
                        {
                            float u = t - (float)when[k];
                            if (u < 0f || k < 3 && u > 0.105f) continue;
                            float bow = Math.Min(1f, u * 90) * Exp(-u * (k == 3 ? 2.0 : 5));
                            foreach (double n in chord[k]) v += (Saw(Hz(n) * t) + Saw(Hz(n) * 1.004 * t) + 0.5f * Saw(Hz(n - 12) * t)) * bow;
                        }
                        float s = t - 0.42f;
                        p += (45 + 200 * Exp(-Math.Max(0f, s) * 30)) * dt;
                        return b.Run(v * 0.13f, 3600, 1f, true) + (s > 0f ? a.Run(Hiss(), 6500, 0.8f) * Exp(-s * 3.6) * 0.45f + Sin(p) * Exp(-s * 7) : 0f);
                    }, 0.2f, 0.9f);
                }
                case Noise.Boing: // a spring that lets go
                    return Of(0.55f, t => { p += (170 + 260 * Math.Min(1f, t * 3) + 60 * Exp(-t * 5) * Sin(15 * t)) * dt; return (Sin(p) + 0.4f * Sin(p * 2.02)) * Exp(-t * 6) * Math.Min(1f, t * 200) + a.Run(Hiss(), 2200, 1.5f) * Exp(-t * 70) * 0.6f; }, 0.15f, 0.65f);
                case Noise.Prize: // four notes up, as on every game show
                {
                    double[] notes = { 72, 76, 79, 84 };
                    return Of(0.75f, t =>
                    {
                        float v = 0f;
                        for (int k = 0; k < 4; k++) { float u = t - k * 0.065f; if (u > 0f) v += (Sin(Hz(notes[k]) * u) + 0.35f * Sin(2 * Hz(notes[k]) * u) + 0.12f * Saw(Hz(notes[k]) * u)) * Exp(-u * (k == 3 ? 6 : 13)) * Math.Min(1f, u * 500); }
                        return v * 0.6f;
                    }, 0.15f, 0.7f);
                }
                case Noise.Clang: // thin tin, and it goes on for a while
                    return Of(0.9f, t => { float v = a.Run(Hiss(), 2400, 1.4f) * Exp(-t * 90) * 1.4f; double[] at = { 312, 497, 811, 1213, 1790, 2650 }; for (int k = 0; k < 6; k++) v += Sin(at[k] * t + 0.03 * Sin(7 * t)) * Exp(-t * (5 + 2.2 * k)) * 0.5f; return v; }, 0.2f, 0.85f);
                default: return new float[Rate / 10];
            }
        }

        /// <summary>A summer afternoon, twelve seconds of it: a breeze, the sprinkler, some birds, a mower three gardens away.</summary>
        static float[] Yard(System.Random rng)
        {
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            int n = Rate * 12, over = Rate;
            var raw = new float[n + over];
            Ringing wind = new Ringing(Rate), leaves = new Ringing(Rate), water = new Ringing(Rate), mower = new Ringing(Rate);
            double p = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate, v = Hiss(), gust = 0.6f + 0.4f * Sin(t / 7.3 + 0.2) * Sin(t / 3.1);
                p += (54 + 2.5 * Sin(t / 5.0)) / Rate;
                float tick = t * 7.5f % 1f; // the arm that knocks the jet aside
                raw[i] = wind.Run(v, 260 + 120 * gust, 0.8f) * 0.35f * gust + leaves.Run(v, 3300, 0.8f) * 0.07f * gust
                    + water.Run(v, 4700, 1.2f) * (0.035f + 0.16f * Exp(-tick * 14)) + mower.Run(Saw(p) + 0.4f * v, 420, 1.2f, true) * 0.05f;
            }
            // Three kinds of birds, each with a song of its own
            for (int k = 0; k < 17; k++)
            {
                int kind = rng.Next(3), notes = kind == 0 ? 3 : kind == 1 ? 7 : 2;
                double from = rng.NextDouble() * 11.6, loud = 0.05 + 0.10 * rng.NextDouble(), high = 1 + 0.12 * rng.NextDouble();
                for (int m = 0; m < notes; m++)
                {
                    double at = from + m * (kind == 0 ? 0.17 : kind == 1 ? 0.075 : 0.30), lasts = kind == 0 ? 0.11 : kind == 1 ? 0.05 : 0.22, phase = 0;
                    int i0 = (int)(at * Rate), count = (int)(lasts * Rate);
                    for (int i = 0; i < count; i++)
                    {
                        double u = i / (double)count, hz = high * (kind == 0 ? 3900 - 1100 * u + 300 * m : kind == 1 ? 4600 + 900 * Math.Sin(u * 6.28) : (m == 0 ? 3300 : 2650) + 120 * u);
                        phase += hz / Rate;
                        raw[(i0 + i) % raw.Length] += Sin(phase) * (float)(Math.Sin(Math.PI * u) * loud);
                    }
                }
            }
            return Level(Closed(raw, n), 0.7f);
        }
    }
}
