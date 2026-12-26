using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Fair
{
    /// <summary>What Pop 'Em can sound like. The first two go on and on.</summary>
    public enum Noise { Panic, Water, Shot, Click, Reload, Loaded, Pop, Harp, Whistle, Clang, Squirt, Burst, Strike, Swish, Tick, Hop, Thud, Boing, Bonk, Slap, Splash, Crash, Grab, Fall, Flat, Up, Ding, Cheer, Scream, Card, Hurry, End, Count }

    /// <summary>
    /// All its sounds, worked out from nothing on another thread the first time it is played: a man with a table full of whistles,
    /// pans and springs, recorded through a horn.
    /// </summary>
    public static class FairSounds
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
            clips[k] = AudioClip.Create("Pop 'Em " + n, v.Length, 1, Rate, false);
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

        /// <summary>The horn it all goes through: nothing very low, nothing very high, a bump in between, and it gives up when it's loud.</summary>
        internal static void Horn(float[] v, int rate, float low, float high, float drive)
        {
            float a = 1f - Exp(-Round * low / rate), b = 1f - Exp(-Round * high / rate), lp = 0f, lp2 = 0f, h1 = 0f, h2 = 0f;
            var bump = new Ringing(rate);
            for (int i = 0; i < v.Length; i++)
            {
                float x = v[i];
                lp += (x - lp) * a; x -= lp; lp2 += (x - lp2) * a; x -= lp2 * 0.6f;
                x += bump.Run(x, 1500f, 1.1f) * 0.45f;
                h1 += (x - h1) * b; h2 += (h1 - h2) * b;
                v[i] = (float)Math.Tanh(h2 * drive);
            }
        }

        internal static float[] Level(float[] v, float to)
        {
            float peak = 1e-4f;
            foreach (float x in v) peak = Math.Max(peak, Math.Abs(x));
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>So many seconds, from a sum that knows the time. loud: its peak; low: where the horn begins to hear.</summary>
        static float[] Of(float seconds, Func<float, float> at, float loud, float low = 170f, float drive = 1.3f)
        {
            var v = new float[(int)(Rate * seconds)];
            for (int i = 0; i < v.Length; i++) v[i] = at(i / (float)Rate) * Math.Min(1f, (v.Length - i) / 300f);
            Horn(v, Rate, low, 5200f, drive);
            // A little of the room it was done in
            foreach (int late in new[] { 1031, 1543, 2207 }) for (int i = v.Length - 1; i >= late; i--) v[i] += v[i - late] * 0.10f;
            for (int i = 0; i < Math.Min(500, v.Length); i++) v[v.Length - 1 - i] *= i / 500f;
            return Level(v, loud);
        }

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        static float[] Closed(float[] raw, int n)
        {
            int over = raw.Length - n;
            var o = new float[n];
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return o;
        }

        /// <summary>Somebody who screams: a throat, and the mouth in front of it.</summary>
        struct Voice
        {
            public float From, Lasts, Note, Bend, Loud; double p; Ringing a, b;
            public Voice(System.Random rng, float from, float lasts, bool high)
            {
                From = from; Lasts = lasts; Note = (high ? 74 : 62) + (float)rng.NextDouble() * 9f; Bend = (float)rng.NextDouble() * 5f - 1f; Loud = 0.5f + 0.5f * (float)rng.NextDouble();
                p = rng.NextDouble(); a = new Ringing(Rate); b = new Ringing(Rate);
            }
            public float At(float t)
            {
                float u = (t - From) / Lasts;
                if (u <= 0f || u >= 1f) return 0f;
                p += Hz(Note + Bend * Math.Sin(u * Math.PI) + 0.35 * Math.Sin(t * 38)) / Rate;
                float v = Saw(p) * Math.Min(1f, u * 12f) * Math.Min(1f, (1f - u) * 5f);
                return (a.Run(v, 1000, 5f) * 0.6f + b.Run(v, 1750, 6f) * 0.4f) * Loud;
            }
        }

        /// <summary>A crowd that has seen the guns. over: how much longer than that it goes on, for a loop.</summary>
        static float[] Panicked(float seconds, float over, int throats, int seed)
        {
            var rng = new System.Random(seed);
            var v = new float[(int)(Rate * (seconds + over))];
            for (int k = 0; k < throats; k++)
            {
                float lasts = 0.35f + 0.75f * (float)rng.NextDouble(), from = (float)rng.NextDouble() * (seconds + over - lasts);
                var who = new Voice(rng, from, lasts, rng.Next(3) > 0);
                for (int i = (int)(from * Rate); i < Math.Min(v.Length, (from + lasts) * Rate); i++) v[i] += who.At(i / (float)Rate);
            }
            // And their feet
            var step = new Ringing(Rate); var murmur = new Ringing(Rate);
            float run = 0f;
            for (int i = 0; i < v.Length; i++)
            {
                if (rng.Next(Rate / 26) == 0) run = 1f;
                run *= 0.9985f;
                float hiss = (float)rng.NextDouble() * 2f - 1f;
                v[i] = v[i] * 0.30f + step.Run(hiss, 330, 1.6f) * run * 0.55f + murmur.Run(hiss, 620, 1.4f) * 0.10f;
            }
            Horn(v, Rate, 170f, 4200f, 1.1f);
            return v;
        }

        static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            Ringing a = new Ringing(Rate), b = new Ringing(Rate), c = new Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            // A slide whistle: a little air, and a note that shakes
            float Slide(double note, float t, float wobble = 0.5f) { p += Hz(note + wobble * Math.Sin(t * 40)) * dt; return Sin(p) + 0.18f * Sin(p * 2) + 0.08f * Sin(p * 3) + a.Run(Hiss(), Hz(note), 6f) * 0.25f; }
            // Something of metal or wood that is struck: how high, and how long each part of it rings
            float Struck(float t, double hz, float dies, params double[] parts) { float v = 0f; for (int i = 0; i < parts.Length; i += 2) v += (float)parts[i + 1] * Sin(hz * parts[i] * t) * Exp(-t * dies * (0.6 + 0.4 * parts[i])); return v; }
            switch (what)
            {
                case Noise.Panic: { var v = Closed(Panicked(7f, 1f, 74, 11), Rate * 7); return Level(v, 0.75f); }
                case Noise.Water:
                    {
                        var v = new float[Rate * 5];
                        float t0 = 0f;
                        for (int i = 0; i < v.Length; i++)
                        {
                            float t = i * dt;
                            if (rng.Next(Rate / 9) == 0) t0 = t;
                            float u = t - t0;
                            v[i] = a.Run(Hiss(), 520 + 160 * Sin(t * 0.5), 0.9f) * (0.55f + 0.25f * Sin(t * 0.75)) + (u < 0.09f ? Sin((420 + 5200 * u) * u) * Exp(-u * 40) * 0.5f : 0f);
                        }
                        Horn(v, Rate, 170f, 4200f, 1.1f);
                        return Level(Closed(v, Rate * 4), 0.6f);
                    }
                case Noise.Shot: // as large as a cartoon's gun has to be
                    return Of(0.55f, t =>
                    {
                        p += (75 + 330 * Exp(-t * 34)) * dt;
                        return Sin(p) * Exp(-t * 13) * 1.5f + a.Run(Hiss(), 900 + 3200 * Exp(-t * 26), 0.9f) * Exp(-t * 15) * 1.7f + (t < 0.004f ? Hiss() * 1.6f : 0f) + b.Run(Hiss(), 420, 1.2f) * Exp(-t * 7) * 0.35f;
                    }, 0.95f, 90f, 1.8f);
                case Noise.Click: return Of(0.09f, t => a.Run(Hiss(), 2600, 5f) * Exp(-t * 95) + (t > 0.03f ? b.Run(Hiss(), 1700, 5f) * Exp(-(t - 0.03) * 110) : 0f), 0.5f);
                case Noise.Reload: // six of them, out and in
                    return Of(0.62f, t =>
                    {
                        float v = 0f;
                        for (int i = 0; i < 6; i++) { float u = t - 0.04f - i * 0.085f; if (u > 0f) v += (Sin(2300 * (1 + 0.09 * i) * u) * 0.35f + Sin(3710 * (1 + 0.07 * i) * u) * 0.25f) * Exp(-u * 60); if (u > 0f && u < 0.03f) v += a.Run(Hiss(), 3000, 3f) * 0.3f; }
                        return v;
                    }, 0.42f);
                case Noise.Loaded: return Of(0.16f, t => a.Run(Hiss(), 1500, 4f) * Exp(-t * 55) + (t > 0.05f ? b.Run(Hiss(), 2400, 4f) * Exp(-(t - 0.05) * 70) * 1.3f : 0f), 0.55f);
                case Noise.Pop: // a finger in a cheek, and then the balloon
                    return Of(0.22f, t => { p += (380 + 1500 * Math.Min(1, t * 28)) * dt; return Sin(p) * Exp(-t * 38) + a.Run(Hiss(), 2700, 1f) * Exp(-t * 60) * 1.3f + (t < 0.003f ? Hiss() : 0f); }, 0.85f);
                case Noise.Harp: // on its way up
                    return Of(0.9f, t => { float v = 0f; int[] n = { 72, 76, 79, 84, 88, 91, 96 }; for (int i = 0; i < n.Length; i++) { float u = t - i * 0.045f; if (u > 0f) v += (Sin(Hz(n[i]) * u) + 0.3f * Sin(Hz(n[i]) * 2 * u) * Exp(-u * 9)) * Exp(-u * 6.5) * Math.Min(1f, u * 400); } return v * 0.4f; }, 0.55f);
                case Noise.Whistle: return Of(0.62f, t => Slide(t < 0.34f ? 74 + 60 * t : 94.4 - 16 * (t - 0.34f), t) * Math.Min(1f, t * 40) * Math.Min(1f, (0.62f - t) * 12) * 0.7f, 0.6f);
                case Noise.Clang: // tins, all over the floor
                    {
                        var when = new float[7]; var high = new double[7];
                        for (int i = 0; i < 7; i++) { when[i] = i == 0 ? 0f : 0.05f + 0.55f * (float)Math.Pow(rng.NextDouble(), 1.4); high[i] = 620 + 900 * rng.NextDouble(); }
                        return Of(0.95f, t =>
                        {
                            float v = 0f;
                            for (int i = 0; i < 7; i++) { float u = t - when[i]; if (u > 0f) v += Struck(u, high[i], 17f, 1, 0.6, 1.52, 0.5, 2.31, 0.45, 3.4, 0.3, 4.6, 0.2) * (i == 0 ? 1.3f : 0.6f) * Math.Min(1f, u * 1500); if (u > 0f && u < 0.02f) v += a.Run(Hiss(), 3200, 1.5f) * 0.8f; }
                            return v * 0.55f;
                        }, 0.8f);
                    }
                case Noise.Squirt: return Of(0.3f, t => { float bow = (float)Math.Sin(Math.PI * Math.Min(1, t / 0.3)); p += (300 + 900 * t / 0.3) * dt; return a.Run(Hiss(), 1500 + 1500 * t / 0.3f, 2.4f) * bow + Sin(p) * bow * 0.35f; }, 0.6f);
                case Noise.Burst:
                    return Of(0.8f, t => { p += (60 + 460 * Exp(-t * 22)) * dt; return Sin(p) * Exp(-t * 9) * 1.4f + a.Run(Hiss(), 700 + 3000 * Exp(-t * 14), 0.8f) * Exp(-t * 9) * 1.5f + (t > 0.12f ? b.Run(Hiss(), 2400, 9f) * Exp(-(t - 0.12) * 5) * 0.5f * (0.5f + 0.5f * Sin(23 * t)) : 0f); }, 1f, 100f, 1.7f);
                case Noise.Strike: // it's in the hole: the bell on the machine
                    return Of(1.0f, t => { float u = t - 0.09f; return (u > 0f ? Struck(u, 1318, 6f, 1, 1, 2.0, 0.5, 2.76, 0.45, 5.4, 0.2) : 0f) + (t > 0.19f ? Struck(t - 0.19f, 1318, 6f, 1, 1, 2.0, 0.5, 2.76, 0.45, 5.4, 0.2) : 0f) + Sin((220 - 300 * t) * t) * Exp(-t * 30) * 1.2f; }, 0.7f);
                case Noise.Swish: return Of(0.42f, t => { float u = t / 0.42f, bow = (float)Math.Sin(Math.PI * Math.Pow(u, 0.5)); return a.Run(Hiss(), 3400 - 2300 * u, 1.5f) * bow * bow + (t > 0.2f ? b.Run(Hiss(), 5200, 2f) * Exp(-(t - 0.2) * 30) * 0.8f : 0f); }, 0.7f);
                case Noise.Tick: return Of(0.10f, t => Struck(t, 1150, 42f, 1, 1, 2.7, 0.5, 4.1, 0.2), 0.5f);
                case Noise.Hop: return Of(0.24f, t => { p += (300 + 2300 * t) * dt; return Sin(p) * Math.Min(1f, t * 80) * Exp(-t * 9); }, 0.45f);
                case Noise.Thud: return Of(0.26f, t => { p += (90 + 170 * Exp(-t * 40)) * dt; return Sin(p) * Exp(-t * 20) * 1.2f + a.Run(Hiss(), 500, 1f) * Exp(-t * 34); }, 0.6f, 90f);
                case Noise.Boing: // a ruler over the edge of a desk
                    return Of(0.8f, t => { double f = 105 + 160 * t + 70 * Math.Sin(t * 58) * Math.Exp(-t * 3); p += f * dt; float v = Saw(p) * 0.5f + Sin(p * 2) * 0.5f; return b.Run(v, 700 + 900 * (0.5f + 0.5f * Sin(9.2 * t)), 3.5f) * Exp(-t * 4.6) * Math.Min(1f, t * 300) + Sin(p) * Exp(-t * 5) * 0.4f; }, 0.8f);
                case Noise.Bonk: // a coconut
                    return Of(0.34f, t => Struck(t, 540, 26f, 1, 1.2, 1.63, 0.6, 2.9, 0.25) + a.Run(Hiss(), 1500, 2f) * Exp(-t * 120) * 0.8f, 0.8f);
                case Noise.Slap: return Of(0.3f, t => { float u = t - 0.07f; return u < 0f ? a.Run(Hiss(), 700 + 14000 * t, 2f) * t / 0.07f * 0.6f : b.Run(Hiss(), 1350, 1f) * Exp(-u * 42) * 1.8f + Sin(190 * u) * Exp(-u * 34); }, 0.8f);
                case Noise.Splash: return Of(0.85f, t => { p += (180 + 240 * Exp(-t * 20)) * dt; return a.Run(Hiss(), 700 + 1900 * Exp(-t * 4), 0.8f) * Math.Min(1f, t * 70) * Exp(-t * 5.5) * 1.4f + Sin(p) * Exp(-t * 16) * 0.8f + (t > 0.3f ? Sin((520 + 900 * (t % 0.13f) / 0.13f) * (t % 0.13f)) * Exp(-(t - 0.3) * 7) * Exp(-(t % 0.13f) * 22) * 0.5f : 0f); }, 0.75f);
                case Noise.Crash: // planks, and a cymbal that rolls away
                    return Of(1.2f, t =>
                    {
                        float v = Sin(120 * t + 30 * Exp(-t * 20)) * Exp(-t * 14) * 1.3f + a.Run(Hiss(), 900, 0.8f) * Exp(-t * 13) * 1.4f + b.Run(Hiss(), 4300, 1.2f) * Exp(-t * 3.6) * 0.55f;
                        for (int i = 0; i < 5; i++) { float u = t - 0.1f - i * 0.075f; if (u > 0f) v += Struck(u, 310 + 140 * (i * 7 % 5), 30f, 1, 0.5, 2.2, 0.3); }
                        return v;
                    }, 0.9f, 110f);
                case Noise.Grab: return Of(0.2f, t => { float g = t % 0.05f; return a.Run(Hiss(), 900, 2.4f) * Exp(-g * 60) * Exp(-t * 9); }, 0.4f);
                case Noise.Fall: return Of(1.35f, t => Slide(97 - 27 * Math.Pow(t / 1.35, 1.25), t, 0.35f) * Math.Min(1f, t * 25) * Math.Min(1f, (1.35f - t) * 16) * 0.7f, 0.62f);
                case Noise.Flat: return Of(0.7f, t => { p += (55 + 260 * Exp(-t * 26)) * dt; return Sin(p) * Exp(-t * 11) * 1.4f + a.Run(Hiss(), 380 + 1100 * Exp(-t * 30), 0.9f) * Exp(-t * 16) * 1.6f + (t > 0.18f ? b.Run(Hiss(), 700 + 500 * Sin(11 * t), 5f) * Exp(-(t - 0.18) * 9) * 0.6f : 0f); }, 0.95f, 90f, 1.6f);
                case Noise.Up: return Of(0.46f, t => Slide(64 + 38 * Math.Pow(t / 0.46, 0.8), t, 0.2f) * Math.Min(1f, t * 60) * Math.Min(1f, (0.46f - t) * 40), 0.7f);
                case Noise.Ding: // the largest bell there is, and it never comes back
                    return Of(3.2f, t => { p += 0; float v = Struck(t, 587, 1.1f, 0.5, 0.5, 1, 1, 1.19, 0.6, 1.5, 0.45, 2.0, 0.6, 2.74, 0.4, 3.76, 0.25, 5.2, 0.15); return v * (0.85f + 0.15f * Sin(5.5 * t)) + a.Run(Hiss(), 3600, 1f) * Exp(-t * 70) * 1.4f; }, 1f, 150f);
                case Noise.Cheer:
                    {
                        var v = Panicked(2.6f, 0.4f, 60, 23);
                        for (int i = 0; i < v.Length; i++) { float t = i * dt; v[i] = (v[i] * 0.8f + a.Run(Hiss(), 1700, 1f) * (rng.Next(5) == 0 ? 1f : 0.35f) * 0.35f) * Math.Min(1f, t * 6) * Math.Min(1f, (3f - t) * 0.8f); }
                        return Level(v, 0.85f);
                    }
                case Noise.Scream: { var v = Panicked(1.7f, 0.1f, 42, 31); for (int i = 0; i < v.Length; i++) v[i] *= Math.Min(1f, i * dt * 9) * Math.Min(1f, (v.Length - i) / (Rate * 0.7f)); return Level(v, 0.85f); }
                case Noise.Card: // ta-daa
                    return Of(0.95f, t => Brass(t, 0.13f, new[] { 60, 64, 67 }, new[] { 65, 69, 72, 77 }, ref b), 0.6f);
                case Noise.Hurry: // a bell somebody can't stop ringing
                    return Of(1.1f, t => Struck(t % 0.072f, t % 0.144f < 0.072f ? 1568 : 1319, 9f, 1, 1, 2.4, 0.5, 4.2, 0.3) * Math.Min(1f, (1.1f - t) * 5), 0.6f);
                default: // End: it's over, and the band knows
                    return Of(2.3f, t =>
                    {
                        float v = 0f;
                        (float at, float lasts, int[] n)[] all = { (0f, 0.16f, new[] { 60, 64, 67, 72 }), (0.24f, 0.10f, new[] { 55, 67 }), (0.40f, 0.10f, new[] { 57, 69 }), (0.56f, 0.16f, new[] { 59, 62, 65, 71 }), (0.88f, 1.3f, new[] { 48, 60, 64, 67, 72, 76 }) };
                        foreach (var (at, lasts, notes) in all) { float u = t - at; if (u < 0f || u > lasts + 0.1f) continue; float bow = Math.Min(1f, u * 90) * Math.Min(1f, Math.Max(0f, lasts + 0.1f - u) * 12) * (0.55f + 0.45f * Exp(-u * 3)); foreach (int n in notes) v += (Saw(Hz(n) * u) + Saw(Hz(n) * 1.005 * u + 0.3)) * bow * 0.12f; }
                        return b.Run(v, 1900, 0.8f, true) + (t > 0.88f ? a.Run(Hiss(), 4600, 1f) * Exp(-(t - 0.88) * 3.5) * 0.3f : 0f);
                    }, 0.8f);
            }
        }

        static float Brass(float t, float first, int[] one, int[] two, ref Ringing filter)
        {
            float v = 0f, u = t < first ? t : t - first, lasts = t < first ? first : 0.8f;
            float bow = Math.Min(1f, u * 80) * Math.Min(1f, Math.Max(0f, lasts - u) * 22);
            foreach (int n in t < first ? one : two) v += (Saw(Hz(n) * t) + Saw(Hz(n) * 1.006 * t + 0.4)) * 0.16f;
            return filter.Run(v, 700 + 1900 * bow, 1.0f, true) * bow;
        }
    }
}
