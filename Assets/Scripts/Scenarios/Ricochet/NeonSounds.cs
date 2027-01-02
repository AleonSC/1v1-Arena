using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Neon
{
    /// <summary>What Ricochet can sound like. The first two go on and on.</summary>
    public enum Noise { Crowd, Burn, Throw, Glass1, Glass2, Glass3, Fizz, Pick, Catch, Bat, Hit, Out, Dodge, Plant, Close, Drop, Lost, Rush, Come, Slow, Roar, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played: hollow, electric, with a lot of room round them. Post Haste borrows the tools (PostsSounds.cs).</summary>
    public static class NeonSounds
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
            clips[k] = AudioClip.Create("Ricochet " + n, v.Length, 1, Rate, false);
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

        /// <summary>So many seconds, from a sum that knows the time. room: how much echo, long: for how long.</summary>
        internal static float[] Of(float seconds, Func<float, float> at, float room, float lasts, float loud, float bright = 0.8f)
        {
            int n = (int)(Rate * seconds), tail = room > 0f ? (int)(Rate * lasts) : 0;
            var dry = new float[n + tail];
            for (int i = 0; i < n; i++) dry[i] = at(i / (float)Rate) * Math.Min(1f, (n - i) / 200f);
            Dull(dry, bright);
            return Level(room > 0f ? Echoed(dry, room, lasts) : dry, loud);
        }

        /// <summary>A big empty hall: a few echoes that feed on themselves, smeared.</summary>
        internal static float[] Echoed(float[] dry, float much, float lasts)
        {
            int[] combs = { 1187, 1289, 1423, 1571, 1693 }, smears = { 353, 113 };
            var wet = new float[dry.Length];
            foreach (int late in combs)
            {
                var line = new float[late]; float dull = 0f; int p = 0;
                float keep = (float)Math.Pow(0.001, late / (lasts * Rate));
                for (int i = 0; i < dry.Length; i++) { float v = line[p]; dull += (v - dull) * 0.45f; line[p] = dry[i] + dull * keep; if (++p == late) p = 0; wet[i] += v * 0.3f; }
            }
            foreach (int late in smears)
            {
                var line = new float[late]; int p = 0;
                for (int i = 0; i < wet.Length; i++) { float v = line[p], x = wet[i]; line[p] = x + v * 0.6f; wet[i] = v - x * 0.6f; if (++p == late) p = 0; }
            }
            for (int i = 0; i < wet.Length; i++) wet[i] = dry[i] + wet[i] * much;
            return wet;
        }

        /// <summary>Takes the edge off, twice. bright: 1 leaves it alone.</summary>
        internal static void Dull(float[] v, float bright)
        {
            float a = 0f, b = 0f;
            for (int i = 0; i < v.Length; i++) { a += (v[i] - a) * bright; b += (a - b) * bright; v[i] = b; }
        }

        internal static float[] Level(float[] v, float to)
        {
            float peak = 1e-4f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i]); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>Makes a loop of it: the piece past the end fades into the beginning.</summary>
        internal static float[] Closed(float[] raw, int n)
        {
            int over = raw.Length - n;
            var o = new float[n];
            for (int i = 0; i < n; i++) { float u = Math.Min(1f, i / (float)over); o[i] = i < over ? raw[i] * (float)Math.Sqrt(u) + raw[n + i] * (float)Math.Sqrt(1f - u) : raw[i]; }
            return o;
        }

        static float[] Make(Noise what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            Ringing a = new Ringing(Rate), b = new Ringing(Rate), c = new Ringing(Rate);
            double p = 0, q = 0, r = 0;
            const float dt = 1f / Rate;
            switch (what)
            {
                case Noise.Throw: // a string let go, and what it drives through the air
                    return Of(0.55f, t =>
                    {
                        p += (90 + 900 * Exp(-t * 16)) * dt; q += (180 + 2300 * Exp(-t * 22)) * dt;
                        return Saw(p) * Exp(-t * 9) * 0.5f + Sin(q) * Exp(-t * 14) * 0.7f + a.Run(Hiss(), 700 + 3800 * Exp(-t * 9), 2.2f) * Exp(-t * 7) * Math.Min(1f, t * 90) * 0.9f;
                    }, 0.35f, 0.9f, 0.85f);
                case Noise.Glass1: case Noise.Glass2: case Noise.Glass3:
                    // A thick pane that is struck: it rings high and thumps low
                    double k = what == Noise.Glass1 ? 1 : what == Noise.Glass2 ? 1.122 : 1.26;
                    return Of(0.8f, t =>
                    {
                        p += (62 + 190 * Exp(-t * 34)) * dt;
                        float ring = Sin(1046 * k * t) * Exp(-t * 7) + 0.7f * Sin(1571 * k * t + 0.2) * Exp(-t * 9) + 0.55f * Sin(2489 * k * t) * Exp(-t * 13) + 0.4f * Sin(3951 * k * t) * Exp(-t * 19) + 0.3f * Sin(5588 * k * t) * Exp(-t * 28);
                        return Sin(p) * Exp(-t * 15) * 0.9f + ring * 0.24f * (1 + 0.5f * Sin(31 * t)) + a.Run(Hiss(), 5200, 1.2f) * Exp(-t * 70) * 0.7f;
                    }, 0.5f, 1.3f, 0.8f);
                case Noise.Fizz: // its light goes out
                    return Of(0.5f, t =>
                    {
                        p += (520 * Exp(-t * 6) + 40) * dt;
                        return (Saw(p) * 0.4f + Sin(p * 2) * 0.4f) * Exp(-t * 6) * (0.6f + 0.4f * Math.Sign(Sin(38 * t * (1 - t)))) + a.Run(Hiss(), 2600 * Exp(-t * 5) + 200, 3f) * Exp(-t * 9) * 0.5f;
                    }, 0.3f, 0.7f, 0.6f);
                case Noise.Pick:
                    return Of(0.22f, t => { double f = t < 0.06 ? 659 : 988; return (Sin(f * t) + 0.3f * Sin(f * 2 * t)) * Exp(-(t < 0.06 ? t : t - 0.06) * 20) * 0.7f; }, 0.35f, 0.6f, 0.55f);
                case Noise.Catch:
                    // Sucked in, stopped dead, and a chord on top of it
                    return Of(1.5f, t =>
                    {
                        float v = 0f, u = t - 0.07f;
                        if (u < 0f) return a.Run(Hiss(), 500 + 9000 * t / 0.07f * 0.4f, 2f) * t / 0.07f;
                        p += (48 + 240 * Exp(-u * 40)) * dt;
                        foreach (int n in new[] { 57, 64, 69, 73, 76 }) v += Saw(Hz(n) * u + n * 0.13) + Saw(Hz(n) * 1.006 * u);
                        return Sin(p) * Exp(-u * 7) * 1.5f + b.Run(v * 0.12f, 300 + 4200 * Exp(-u * 5), 1.6f, true) * Exp(-u * 3.2) + c.Run(Hiss(), 6500, 1f) * Exp(-u * 45) * 0.6f;
                    }, 0.45f, 1.6f, 0.95f);
                case Noise.Bat:
                    return Of(0.7f, t =>
                    {
                        p += (70 + 500 * Exp(-t * 45)) * dt;
                        float ring = Sin(740 * t) * Exp(-t * 6) + 0.8f * Sin(1187 * t) * Exp(-t * 8) + 0.6f * Sin(1975 * t) * Exp(-t * 11) + 0.5f * Sin(3322 * t) * Exp(-t * 16);
                        return Sin(p) * Exp(-t * 14) * 1.1f + ring * 0.35f + a.Run(Hiss(), 4200, 1f) * Exp(-t * 55) * 0.9f;
                    }, 0.45f, 1.2f, 0.9f);
                case Noise.Hit:
                    // The bottom drops out, and everything that was running stutters
                    return Of(1.2f, t =>
                    {
                        p += (34 + 170 * Exp(-t * 9)) * dt; q += (880 * Exp(-t * 7) + 60) * dt;
                        float stutter = ((int)(t * 34) * 7919 % 5) < 3 ? 1f : 0.1f;
                        return (float)Math.Tanh(Sin(p) * 2.6f) * Exp(-t * 3.6) + Saw(q) * Exp(-t * 7) * 0.5f * stutter + a.Run(Hiss(), 1500 + 3500 * Exp(-t * 10), 1.1f) * Exp(-t * 11) * 1.1f + c.Run(Hiss(), 7000, 2f) * Exp(-t * 5) * 0.35f * stutter;
                    }, 0.35f, 1.3f, 1f);
                case Noise.Out:
                    // Comes apart: a blow, then thousands of little pieces that fall
                    {
                        const int bits = 170;
                        var when = new float[bits]; var note = new float[bits]; var much = new float[bits];
                        for (int i = 0; i < bits; i++) { double u = rng.NextDouble(); when[i] = (float)(0.03 + 2.1 * u * u); note[i] = Hz(76 + new[] { 0, 3, 5, 7, 10, 12, 15, 19, 22 }[rng.Next(9)] + (rng.Next(3) == 0 ? 12 : 0)); much[i] = (float)rng.NextDouble() * Exp(-when[i] * 0.9); }
                        return Of(3.0f, t =>
                        {
                            p += (30 + 220 * Exp(-t * 6)) * dt; q += (1400 * Exp(-t * 1.8) + 50) * dt;
                            float v = 0f;
                            for (int i = 0; i < bits; i++) { float u = t - when[i]; if (u > 0f && u < 0.22f) v += Sin(note[i] * u) * Exp(-u * 32) * much[i]; }
                            return (float)Math.Tanh(Sin(p) * 3f) * Exp(-t * 2.2) * 1.1f + v * 0.5f + Saw(q) * Exp(-t * 3) * 0.22f * (((int)(t * 41) * 31 % 3) > 0 ? 1f : 0f) + a.Run(Hiss(), 900 + 6000 * Exp(-t * 4), 1f) * Exp(-t * 5) * 1.0f;
                        }, 0.5f, 2.2f, 1f);
                    }
                case Noise.Dodge:
                    return Of(0.42f, t => { float u = Math.Min(1f, t / 0.42f), bow = (float)Math.Sin(Math.PI * Math.Pow(u, 0.6)); return a.Run(Hiss(), 350 + 2100 * bow, 2.4f) * bow + Sin((110 + 60 * bow) * t) * bow * 0.25f; }, 0.2f, 0.5f, 0.6f);
                case Noise.Plant: // two magnets
                    return Of(0.3f, t =>
                    {
                        p += (70 + 260 * Exp(-t * 50)) * dt;
                        float u = t - 0.055f;
                        return Sin(p) * Exp(-t * 20) + a.Run(Hiss(), 2400, 4f) * Exp(-t * 60) * 0.8f + (u > 0 ? a.Run(Hiss(), 3100, 5f) * Exp(-u * 70) * 0.7f + Sin(196 * u) * Exp(-u * 26) * 0.5f : 0f);
                    }, 0.25f, 0.5f, 0.6f);
                case Noise.Close: // something fast goes by, and its pitch falls as it does
                    return Of(0.75f, t =>
                    {
                        float u = (t - 0.24f) * 7f, by = 1f / (1f + u * u), f = 1f - 0.42f * (float)(Math.Atan(u) / Math.PI + 0.5);
                        p += 330 * f * dt; q += 495 * f * dt;
                        return by * ((Saw(p) + Saw(q)) * 0.32f + a.Run(Hiss(), 1900 * f, 1.6f) * 1.1f);
                    }, 0.25f, 0.8f, 0.85f);
                case Noise.Drop:
                    return Of(0.9f, t => { p += (1200 - 900 * Math.Min(1, t * 1.6)) * dt; return (Sin(p) * 0.5f + Sin(p * 1.5) * 0.3f) * Exp(-t * 4) * (0.7f + 0.3f * Sin(24 * t)); }, 0.5f, 1f, 0.5f);
                case Noise.Lost:
                    return Of(0.6f, t => { double f = t < 0.14 ? 392 : 277; return (Saw(f * t) * 0.3f + Sin(f * t)) * Exp(-(t < 0.14 ? t : t - 0.14) * 9) * 0.7f; }, 0.3f, 0.6f, 0.55f);
                case Noise.Rush: // a horn, twice, with something winding up under it
                    return Of(2.2f, t =>
                    {
                        float v = 0f, u = t % 0.62f, on = t < 1.24f ? Math.Min(1f, u * 30) * Math.Min(1f, Math.Max(0f, 0.52f - u) * 30) : 0f;
                        foreach (double n in new[] { 45, 52, 57, 57.1, 60 }) v += Saw(Hz(n) * t);
                        p += (60 + 500 * Math.Pow(t / 2.2, 2)) * dt;
                        return b.Run(v * 0.2f, 900 + 1200 * on, 1.4f, true) * on * 1.3f + Saw(p) * 0.18f * t / 2.2f * Math.Min(1f, (2.2f - t) * 10);
                    }, 0.45f, 1.8f, 0.85f);
                case Noise.Come: // the two of them come together out of nothing
                    return Of(2.0f, t =>
                    {
                        float u = t / 2f, v = 0f;
                        foreach (int n in new[] { 45, 52, 57, 64 }) v += Saw(Hz(n) * t) + Saw(Hz(n) * 1.004 * t + 0.4);
                        float gate = 0.35f + 0.65f * (((int)(t * (10 + 30 * u)) & 1) == 0 ? 1f : 0f);
                        return b.Run(v * 0.12f, 150 + 3800 * u * u, 2.2f, true) * u * gate + a.Run(Hiss(), 1200 + 5000 * u, 3f) * u * u * 0.35f * gate;
                    }, 0.4f, 1.2f, 0.7f);
                case Noise.Slow: // time leaves the room
                    return Of(0.9f, t => { p += (30 + 90 * Exp(-t * 5)) * dt; float bow = Math.Min(1f, t * 25) * Exp(-t * 3.4); return Sin(p) * bow * 1.4f + a.Run(Hiss(), 180 + 2400 * Exp(-t * 7), 3f) * bow * 0.6f; }, 0.4f, 1f, 0.8f);
                case Noise.Roar: // all of the stands at once
                    return Of(2.6f, t => People(ref a, ref b, ref c, Hiss, t) * Math.Min(1f, t * 7) * Exp(-Math.Max(0, t - 0.5f) * 1.5), 0.3f, 1.4f, 0.8f, 0.36f);
                case Noise.Crowd:
                    {
                        int n = Rate * 6, over = Rate;
                        var raw = new float[n + over];
                        for (int i = 0; i < raw.Length; i++) { float t = i * dt; raw[i] = People(ref a, ref b, ref c, Hiss, t) * (0.8f + 0.2f * Sin(t / 3.1)); }
                        Dull(raw, 0.36f);
                        return Level(Closed(raw, n), 0.7f);
                    }
                default: // Burn: a lit ball. It buzzes, and beats against itself
                    {
                        int n = Rate; // every note fits in it a whole number of times
                        var o = new float[n];
                        for (int i = 0; i < n; i++) { double t = i * (double)dt; o[i] = (Saw(110 * t) + Saw(111 * t) + 0.6f * Saw(165 * t) + 0.5f * Saw(221 * t)) * 0.22f * (0.75f + 0.25f * Sin(27 * t)) + Sin(660 * t) * 0.08f; }
                        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++) { float v = b.Run(o[i], 1500, 0.9f, true); if (pass == 1) o[i] = v; }
                        return Level(o, 0.7f);
                    }
            }
        }

        /// <summary>Thousands of throats a long way off.</summary>
        static float People(ref Ringing a, ref Ringing b, ref Ringing c, Func<float> hiss, float t)
        {
            float v = hiss();
            return a.Run(v, 520 + 60 * Sin(t * 0.7), 1.6f) * 0.9f + b.Run(v, 1150 + 120 * Sin(t * 0.43 + 0.3), 2.2f) * 0.5f + c.Run(v, 260, 1.2f) * 0.6f;
        }
    }
}
