using System;
using System.Threading.Tasks;
using Fair;
using UnityEngine;

namespace Tin
{
    /// <summary>What Kick the Can can sound like. The first two go on and on.</summary>
    public enum Noise { Evening, Tune, Poke, Boot, Whiff, Clank, Oof, Twang, Bump, Thumb, Rewind, Beep, On, Off, Sudden, Step, Count }

    /// <summary>
    /// All its sounds, worked out from nothing on another thread the first time it is played (with the tools of Fair/FairSounds.cs), and all of them as the little
    /// microphone of a camcorder would have heard them.
    /// </summary>
    public static class TinSounds
    {
        const int Rate = 32000;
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
            clips[k] = AudioClip.Create("Kick the Can " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => FairSounds.Sin(p);
        static float Exp(double p) => FairSounds.Exp(p);
        static float Hz(double n) => FairSounds.Hz(n);

        static float[] Of(float seconds, Func<float, float> at, float loud, float low = 140f, float high = 7600f, float drive = 1.3f)
        {
            var v = new float[(int)(Rate * seconds)];
            for (int i = 0; i < v.Length; i++) v[i] = at(i / (float)Rate) * Math.Min(1f, (v.Length - i) / 400f);
            FairSounds.Horn(v, Rate, low, high, drive);
            // The houses across the street say it again
            foreach (var (late, much) in new[] { (1900, 0.10f), (3300, 0.06f) }) for (int i = v.Length - 1; i >= late; i--) v[i] += v[i - late] * much;
            for (int i = 0; i < Math.Min(600, v.Length); i++) v[v.Length - 1 - i] *= i / 600f;
            return FairSounds.Level(v, loud);
        }

        /// <summary>An empty tin that is struck: parts that don't fit together, each of which rings for a while.</summary>
        static float Tinny(float t, double hz, float dies)
        {
            if (t < 0f) return 0f;
            float v = 0f;
            double[] parts = { 1, 1.0, 1.47, 0.7, 2.09, 0.8, 2.56, 0.5, 3.39, 0.5, 4.08, 0.35, 5.21, 0.25, 6.7, 0.15 };
            for (int i = 0; i < parts.Length; i += 2) v += (float)parts[i + 1] * Sin(hz * parts[i] * t + 0.13 * i) * Exp(-t * dies * (0.7 + 0.3 * parts[i]));
            return v * Math.Min(1f, t * 3000f);
        }

        static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            FairSounds.Ringing a = new FairSounds.Ringing(Rate), b = new FairSounds.Ringing(Rate), c = new FairSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            switch (what)
            {
                case Noise.Evening: // crickets, a street far away, and the motor of the camcorder right by the microphone
                    {
                        const int n = Rate * 6;
                        var v = new float[n];
                        for (int i = 0; i < n; i++)
                        {
                            float t = i * dt, x = 0f;
                            for (int k = 0; k < 3; k++) { float u = (t * (k == 1 ? 1.5f : 1f) + k * 0.31f) % 1f, chirp = u < 0.34f ? Math.Max(0f, Sin(u * (24 + 2 * k)) - 0.1f) : 0f; x += Sin((4100 + 370 * k) * (double)t) * chirp * (0.10f - 0.025f * k); }
                            x += a.Run(Hiss(), 300 + 60 * Sin(t / 6), 0.8f) * 0.10f * (1f + 0.4f * Sin(t / 3)) + (Sin(120 * (double)t) * 0.02f + Sin(1730 * (double)t) * 0.006f + b.Run(Hiss(), 2500, 1f) * 0.018f);
                            v[i] = x;
                        }
                        // It goes round: its last tenth fades into what comes before the first
                        int over = Rate / 10;
                        for (int i = 0; i < over; i++) { float u = i / (float)over; v[n - over + i] = v[n - over + i] * (1f - u); v[i] *= u; }
                        return FairSounds.Level(v, 0.5f);
                    }
                case Noise.Tune: return Tune();
                case Noise.Poke: return Of(0.5f, t => Tinny(t, 610, 13f) * 0.6f + a.Run(Hiss(), 2300, 1.2f) * Exp(-t * 120) + Sin(170 * t) * Exp(-t * 60) * 0.7f, 0.75f);
                case Noise.Boot:
                    return Of(1.1f, t => { p += (70 + 260 * Exp(-t * 32)) * dt; return Tinny(t, 455, 6.5f) * 0.8f + Tinny(t - 0.012f, 733, 9f) * 0.4f + Sin(p) * Exp(-t * 17) * 1.6f + a.Run(Hiss(), 1500, 0.9f) * Exp(-t * 55) * 1.6f; }, 1f, 80f, 8000f, 1.8f);
                case Noise.Whiff: return Of(0.34f, t => { float u = t / 0.34f, bow = (float)Math.Sin(Math.PI * Math.Pow(u, 0.7)); return a.Run(Hiss(), 500 + 1700 * bow, 1.6f) * bow * bow; }, 0.55f);
                case Noise.Clank: return Of(0.42f, t => Tinny(t, 690, 17f) * 0.8f + Tinny(t - 0.05f, 810, 24f) * 0.3f + a.Run(Hiss(), 3600, 1.4f) * Exp(-t * 170), 0.6f);
                case Noise.Oof: // a can against a head, the air out of somebody, and then the ground
                    return Of(0.9f, t =>
                    {
                        float v = Tinny(t, 540, 11f) * 0.7f, u = t - 0.05f, w = t - 0.34f;
                        if (u > 0f && u < 0.30f) { p += (230 - 330 * u) * dt; float s = FairSounds.Saw(p) * Math.Min(1f, u * 50) * Math.Min(1f, (0.30f - u) * 12); v += a.Run(s, 480, 5f) * 0.7f + b.Run(s, 950, 6f) * 0.35f; }
                        if (w > 0f) v += Sin((95 - 60 * w) * w) * Exp(-w * 19) * 1.7f + c.Run(Hiss(), 420, 1f) * Exp(-w * 26) * 1.2f;
                        return v;
                    }, 0.9f, 80f);
                case Noise.Twang: // a string that is suddenly tight, and a slide up
                    return Of(0.7f, t => { p += Hz(52 + 16 * Math.Min(1f, t * 4.5f) + 0.8 * Math.Sin(t * 95) * Math.Exp(-t * 6)) * dt; return (Sin(p) + 0.6f * Sin(p * 2) + 0.4f * Sin(p * 3) + 0.25f * Sin(p * 5)) * Exp(-t * 5.5) * Math.Min(1f, t * 500) + a.Run(Hiss(), 1900, 2f) * Exp(-t * 14) * 0.5f; }, 0.8f);
                case Noise.Bump: // somebody runs into the microphone
                    return Of(0.95f, t =>
                    {
                        p += (48 + 130 * Exp(-t * 24)) * dt;
                        float v = Sin(p) * Exp(-t * 10) * 1.8f + a.Run(Hiss(), 700, 0.7f) * Exp(-t * 20) * 1.4f, rub = 0f;
                        for (int i = 0; i < 4; i++) { float u = t - 0.16f - i * 0.13f; if (u > 0f) rub += Exp(-u * 34); }
                        return v + b.Run(Hiss(), 1200, 0.8f) * rub * 0.75f;
                    }, 1f, 50f, 6000f, 2.2f);
                case Noise.Thumb: // skin on glass
                    return Of(0.42f, t => { p += (620 + 520 * Math.Sin(t * 13) + 90 * Math.Sin(t * 210)) * dt; float bow = (float)Math.Sin(Math.PI * Math.Min(1, t / 0.4)); return a.Run(FairSounds.Saw(p), 1500, 2.5f) * bow * 0.7f + b.Run(Hiss(), 900, 0.8f) * Exp(-t * 28) * 0.9f; }, 0.6f);
                case Noise.Rewind: // a tape on its way back, voices and all
                    return Of(0.95f, t =>
                    {
                        float up = Math.Min(1f, t * 7f) * Math.Min(1f, Math.Max(0f, 0.80f - t) * 9f); p += (380 + 1500 * up + 60 * Math.Sin(t * 170)) * dt;
                        float gab = 0.55f + 0.45f * Sin(23 * t + 0.6f * Sin(9 * t));
                        return (a.Run(FairSounds.Saw(p), 1700 + 900 * Sin(17 * t), 3f) * gab * 0.7f + b.Run(Hiss(), 3300, 1f) * 0.45f) * up + (t < 0.03f || t > 0.80f && t < 0.83f ? c.Run(Hiss(), 1300, 1f) * 1.6f : 0f);
                    }, 0.7f);
                case Noise.Beep: return Of(0.11f, t => (Sin(2093 * t) + 0.3f * Sin(4186 * t)) * Math.Min(1f, t * 400) * Math.Min(1f, (0.10f - t) * 200 > 0 ? (0.10f - t) * 200 : 0f), 0.35f);
                case Noise.On: return Of(0.5f, t => { float u = t % 0.17f; return (t < 0.34f ? (Sin(1568 * t) + 0.3f * Sin(3136 * t)) * (u < 0.10f ? Math.Min(1f, u * 400) * Math.Min(1f, (0.10f - u) * 300) : 0f) : 0f) + a.Run(Hiss(), 1700, 1.5f) * Exp(-t * 80) * 1.5f; }, 0.5f);
                case Noise.Off: return Of(0.9f, t => { p += (1568 - 700 * Math.Min(1, Math.Max(0, t - 0.1) * 3)) * dt; return Sin(p) * Math.Min(1f, t * 200) * Exp(-t * 4) * 0.7f + a.Run(Hiss(), 1500, 1.4f) * (Exp(-t * 70) + (t > 0.42f ? Exp(-(t - 0.42) * 60) : 0f)) * 1.8f + b.Run(Hiss(), 500, 2f) * (t < 0.42f ? 0.25f : 0f); }, 0.7f);
                case Noise.Sudden: return Of(1.0f, t => { float u = t % 0.25f; return (Sin(1760 * t) + 0.4f * Sin(3520 * t)) * (u < 0.13f ? Math.Min(1f, u * 400) * Math.Min(1f, (0.13f - u) * 300) : 0f); }, 0.5f);
                default: return Of(0.09f, t => a.Run(Hiss(), 900, 1.1f) * Exp(-t * 85) + Sin(140 * t) * Exp(-t * 90) * 0.6f, 0.4f); // Step
            }
        }

        // ---------------------------------------------------------------- somebody's radio, two gardens on

        /// <summary>Sixteen bars for a guitar, a bass and three drums in somebody's garage. Everything goes round: what still rings at the end is heard at the beginning.</summary>
        static float[] Tune()
        {
            const int step = 3530, bars = 16, length = step * 16 * bars; // sixteenths, at 136 beats a minute
            var o = new float[length];
            var rng = new System.Random(3);
            void Add(int at, float v) => o[at % length] += v;
            // A string: a burst of noise that goes round and loses its edge
            void Pluck(int at, double note, float lasts, float loud, float bright)
            {
                double size = Rate / (double)Hz(note);
                int n = (int)size; float frac = (float)(size - n), last = 0f;
                var ring = new float[n + 1];
                for (int i = 0; i <= n; i++) { float h = (float)rng.NextDouble() * 2f - 1f; last += (h - last) * bright; ring[i] = last; }
                int all = (int)(Rate * lasts); float prev = 0f;
                for (int i = 0; i < all; i++)
                {
                    int k = i % (n + 1); float x = ring[k], y = ring[(k + 1) % (n + 1)], s = x + (y - x) * (1f - frac);
                    float mix = (s + prev) * 0.5f; prev = s; ring[k] = mix * 0.996f;
                    Add(at + i, s * loud * Math.Min(1f, (all - i) / 900f));
                }
            }
            void Drum(int at, int kind, float loud)
            {
                var f = new FairSounds.Ringing(Rate); double p = 0; int n = (int)(Rate * (kind == 0 ? 0.22f : kind == 1 ? 0.20f : 0.05f));
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, h = (float)rng.NextDouble() * 2f - 1f;
                    p += (52 + 130 * Exp(-t * 38)) / Rate;
                    Add(at + i, loud * (kind == 0 ? Sin(p) * Exp(-t * 17) * 1.2f : kind == 1 ? f.Run(h, 1900, 0.8f) * Exp(-t * 21) * 0.8f + Sin(190 * t) * Exp(-t * 32) * 0.5f : f.Run(h, 6500, 1.2f) * Exp(-t * 85) * 0.5f) * Math.Min(1f, (n - i) / 200f));
                }
            }
            // G  C  G  D, and then up a bit
            int[] roots = { 43, 43, 48, 48, 43, 43, 50, 50, 40, 40, 48, 48, 43, 50, 43, 50 };
            bool[] minor = { false, false, false, false, false, false, false, false, true, true, false, false, false, false, false, false };
            int[][] tune =
            {
                new[] { 0, 74, 3, 74, 6, 71, 8, 74, 12, 76 }, new[] { 0, 74, 4, 71, 8, 67 }, new[] { 0, 76, 3, 76, 6, 72, 8, 76, 12, 79 }, new[] { 0, 76, 4, 72, 8, 72, 12, 74 },
                new[] { 0, 74, 3, 74, 6, 71, 8, 74, 12, 76 }, new[] { 0, 79, 4, 76, 8, 74, 12, 71 }, new[] { 0, 69, 3, 69, 6, 71, 8, 72, 12, 69 }, new[] { 0, 74, 8, 74, 10, 76, 12, 78 },
                new[] { 0, 79, 4, 78, 6, 76, 8, 71 }, new[] { 0, 79, 4, 78, 6, 76, 8, 83 }, new[] { 0, 79, 4, 76, 6, 74, 8, 72 }, new[] { 0, 79, 4, 76, 8, 79, 12, 81 },
                new[] { 0, 83, 3, 81, 6, 79, 8, 74 }, new[] { 0, 81, 3, 79, 6, 78, 8, 74 }, new[] { 0, 79, 3, 74, 6, 71, 8, 67, 12, 71 }, new[] { 0, 69, 4, 71, 8, 72, 12, 74 },
            };
            for (int bar = 0; bar < bars; bar++)
            {
                int at = bar * 16 * step, r = roots[bar];
                for (int k = 0; k < 16; k += 2) Pluck(at + k * step, r - (k % 8 == 6 ? 5 : 0), 0.22f, 0.62f, 0.35f);
                foreach (int k in new[] { 2, 6, 7, 10, 14, 15 }) { int[] chord = { r + 12, r + (minor[bar] ? 15 : 16), r + 19, r + 24 }; for (int i = 0; i < 4; i++) Pluck(at + k * step + i * 130, chord[i], 0.14f, 0.13f, 0.75f); }
                for (int i = 0; i < tune[bar].Length; i += 2) { Pluck(at + tune[bar][i] * step, tune[bar][i + 1], 0.55f, 0.42f, 0.6f); Pluck(at + tune[bar][i] * step + 60, tune[bar][i + 1] + 0.07, 0.5f, 0.22f, 0.9f); }
                foreach (int k in new[] { 0, 6, 8 }) Drum(at + k * step, 0, 0.75f);
                foreach (int k in bar % 4 == 3 ? new[] { 4, 12, 14, 15 } : new[] { 4, 12 }) Drum(at + k * step, 1, 0.6f);
                for (int k = 0; k < 16; k += 2) Drum(at + k * step, 2, k % 4 == 0 ? 0.5f : 0.32f);
            }
            FairSounds.Horn(o, Rate, 110f, 5200f, 0.9f);
            return FairSounds.Level(o, 0.8f);
        }
    }
}
