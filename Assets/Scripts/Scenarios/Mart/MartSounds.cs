using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Mart
{
    /// <summary>What a supermarket can sound like.</summary>
    public enum MartNoise
    {
        Muzak, Hum, Wheels, Rush, // these go on and on
        Take, In1, In2, Drop1, Drop2, Bump, Crash, Topple, Tin1, Tin2, Tin3, Hop, Short, Ready, Beep, Paid, Oof, Step1, Step2, Step3, Chime, Won, Lost, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class MartSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)MartNoise.Count];
        static readonly Queue<KeyValuePair<MartNoise, Samples>> made = new Queue<KeyValuePair<MartNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(MartNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)MartNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Mart sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)MartNoise.Count) return;
                Samples samples = null;
                try { samples = MartSynth.Make((MartNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<MartNoise, Samples>((MartNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<MartNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create(one.Key.ToString(), s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class MartSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        static readonly float[] over = { 1f, 1.52f, 2.27f, 2.93f, 4.12f, 5.43f };

        /// <summary>Thin steel, struck once: the first bit of it, at d seconds.</summary>
        static float Clank(float d, float hz, float ring)
        {
            if (d <= 0f || d > 1f) return 0f;
            float v = 0;
            for (int i = 0; i < over.Length; i++) v += Sin(hz * over[i] * d + i * 0.31f) * Exp(-d * ring * (1 + i * 0.35f)) / (1 + i * 0.4f);
            return v;
        }

        /// <summary>Something let fall into a wire basket.</summary>
        static Samples Basket(int seed, float up)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(2600 * up, 1.2f), b = new Filter(420, 1f);
            return HeistSynth.One(0.42f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Clank(t, 690 * up, 19) * 0.5f + Clank(t - 0.045f, 830 * up, 24) * 0.3f + Clank(t - 0.085f, 760 * up, 28) * 0.16f + a.Band * Exp(-t * 60) + b.Low * Exp(-t * 30) * 1.6f + Sin(150 * t) * Exp(-t * 32)); });
        }

        static Samples Tin(int seed, float hz) { var hiss = new Hiss(seed); var a = new Filter(3100, 1.4f); return HeistSynth.One(0.26f, 0.6f, t => { a.Run(hiss.Next()); return Clank(t, hz, 24) * 0.6f + Sin(hz * 0.5f * t) * Exp(-t * 34) + a.Band * Exp(-t * 90); }); }

        public static Samples Make(MartNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(4409 + n * 31);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case MartNoise.Muzak: return new MartMusic().Made;

                // ---- Loops
                case MartNoise.Hum: // the fridges
                    a = new Filter(210, 0.8f); b = new Filter(1300, 1.5f);
                    return HeistSynth.Round(5f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low + b.Band * 0.05f + (Sin(50 * t) * 0.4f + Sin(100 * t + 0.1f) * 0.7f + Sin(200 * t) * 0.18f + Sin(300 * t) * 0.08f) * (0.45f + 0.03f * Sin(0.4f * t)); });
                case MartNoise.Wheels: // four of them, one of which wobbles, and all that wire
                    a = new Filter(2900, 2.2f); b = new Filter(850, 1.2f); c = new Filter(190, 0.9f);
                    return HeistSynth.Round(1.6f, 0.75f, t =>
                    {
                        float w = hiss.Next();
                        if (hiss.Next() > 0.9985f) p = 1;
                        p *= 0.9982f; q += (hiss.Next() - q) * 0.01f;
                        a.Run(w * (0.25f + p)); b.Run(w); c.Run(w);
                        float beat = t % 0.1f;
                        return a.Band * 1.1f + b.Band * 0.35f + c.Low * 1.5f + (Sin(2150 * t) + Sin(3170 * t) * 0.6f) * p * 0.13f + Sin(120 * beat) * Exp(-beat * 60) * 0.5f + q * Sin(1430 * t) * 0.9f;
                    });
                case MartNoise.Rush: a = new Filter(620, 0.8f); b = new Filter(2100, 1.1f); return HeistSynth.Round(3f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * (1 + 0.25f * Sin(1.3f * t)) + b.Band * 0.3f * (1 + 0.4f * Sin(2.1f * t)); });

                // ---- Shopping
                case MartNoise.Take: a = new Filter(1800, 1.2f); return HeistSynth.One(0.2f, 0.6f, t => { a.Run(hiss.Next()); p += (360 + 1500 * t) / Synth.Rate; return Sin(p) * Exp(-t * 26) * 0.8f + a.Band * Bump(t / 0.16f) * 0.5f; });
                case MartNoise.In1: return Basket(61, 1f);
                case MartNoise.In2: return Basket(62, 1.13f);
                case MartNoise.Drop1: case MartNoise.Drop2: { float up = noise == MartNoise.Drop1 ? 1 : 1.2f; a = new Filter(900 * up, 0.9f); return HeistSynth.One(0.24f, 0.7f, t => { a.Run(hiss.Next()); float d = t - 0.09f; return Drive(Sin(170 * up * t) * Exp(-t * 34) * 1.3f + a.Band * Exp(-t * 52) + (d > 0 ? Sin(210 * up * d) * Exp(-d * 50) * 0.4f : 0)); }); }
                case MartNoise.Bump: a = new Filter(700, 0.9f); return HeistSynth.One(0.35f, 0.75f, t => { a.Run(hiss.Next()); return Drive(Sin(112 * t) * Exp(-t * 26) * 1.5f + a.Low * Exp(-t * 30) + Clank(t, 540, 22) * 0.35f); });
                case MartNoise.Crash: // steel into steel, and everything in it jumps
                    a = new Filter(3300, 0.9f); b = new Filter(500, 0.9f);
                    return HeistSynth.One(1.1f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = Sin(74 * t + 0.8f * (1 - Exp(-t * 28))) * Exp(-t * 15) * 1.6f; a.Run(w); b.Run(w);
                        v += b.Low * Exp(-t * 17) * 2.2f + a.High * Exp(-t * 24) * 0.8f;
                        v += Clank(t, 430, 9) * 0.6f + Clank(t - 0.03f, 610, 12) * 0.45f;
                        for (int i = 0; i < 7; i++) v += Clank(t - 0.10f - 0.075f * i - 0.012f * (i * 5 % 3), 700 + 90 * (i * 3 % 5), 26) * 0.22f * (1 - i * 0.1f);
                        return Drive(v);
                    });
                case MartNoise.Topple: // eighty tins at once
                {
                    var luck = new System.Random(8);
                    float[] when = new float[46], hz = new float[46], much = new float[46];
                    for (int i = 0; i < when.Length; i++) { float k = (float)luck.NextDouble(); when[i] = 0.05f + 1.7f * k * k; hz[i] = 900 + 900 * (float)luck.NextDouble(); much[i] = (0.35f + 0.65f * (float)luck.NextDouble()) * (1 - 0.6f * k); }
                    a = new Filter(2800, 0.8f); b = new Filter(260, 0.9f);
                    return HeistSynth.One(2.4f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0; a.Run(w); b.Run(w);
                        for (int i = 0; i < when.Length; i++) { float d = t - when[i]; if (d > 0 && d < 0.22f) v += (Clank(d, hz[i], 26) * 0.4f + Sin(hz[i] * 0.31f * d) * Exp(-d * 40) * 0.5f) * much[i]; }
                        return Drive(v * 0.8f + a.Band * Exp(-t * 4.5f) * 0.35f + b.Low * Exp(-t * 6) * 1.8f);
                    });
                }
                case MartNoise.Tin1: return Tin(71, 1040);
                case MartNoise.Tin2: return Tin(72, 1270);
                case MartNoise.Tin3: return Tin(73, 1490);
                case MartNoise.Hop: // feet off the floor
                    a = new Filter(900, 1.6f);
                    return HeistSynth.One(0.5f, 0.7f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(500 + 2600 * Clamp01(t * 3), 1.6f); a.Run(hiss.Next()); p += (260 + 520 * t) / Synth.Rate; return a.Band * Bump(t / 0.5f) + Clank(t, 620, 20) * 0.35f + Sin(p) * Bump(t / 0.3f) * 0.25f; });
                case MartNoise.Short: return HeistSynth.One(0.55f, 0.6f, t => { float k = Clamp01(t * 300) * Clamp01((0.2f - t) * 300) + Clamp01((t - 0.27f) * 300) * Clamp01((0.5f - t) * 300); float hz = t < 0.23f ? 196 : 155; return Drive((HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.01f * t)) * 0.7f) * k * 0.7f; });
                case MartNoise.Ready: return HeistSynth.One(1.3f, 0.6f, t => { float v = 0; int[] tune = { 72, 76, 79, 84 }; for (int i = 0; i < 4; i++) { float d = t - i * 0.085f, hz = HeistSynth.Hz(tune[i]); if (d > 0) v += (Sin(hz * d) + Sin(hz * 4 * d) * 0.2f * Exp(-d * 16)) * Exp(-d * 5) * Clamp01(d * 300); } return v; });
                case MartNoise.Beep: return HeistSynth.One(0.12f, 0.6f, t => (Sin(1975 * t) + 0.35f * Sin(3950 * t) + 0.15f * Sin(5925 * t)) * Clamp01(t * 500) * Clamp01((0.09f - t) * 300));
                case MartNoise.Paid: // the drawer flies open
                    a = new Filter(4200, 1f); b = new Filter(700, 1f);
                    return HeistSynth.One(1.9f, 0.85f, t =>
                    {
                        float w = hiss.Next(), d = t - 0.13f, v = 0; a.Run(w); b.Run(w);
                        v += (a.Band + Clank(t, 900, 34) * 0.7f) * Exp(-t * 34) * 0.9f;
                        if (d > 0) v += (Sin(2093 * d) + Sin(2093 * 2.76f * d) * 0.45f * Exp(-d * 5) + Sin(2637 * d) * 0.7f) * Exp(-d * 3.2f) * 0.8f + b.Band * Exp(-d * 13) * 0.9f;
                        for (int i = 0; i < 6; i++) { float e = t - 0.32f - i * 0.055f; if (e > 0) v += Sin((3400 + 370 * (i * 4 % 5)) * e) * Exp(-e * 38) * 0.2f; }
                        return v;
                    });
                case MartNoise.Oof:
                    a = new Filter(560, 5); b = new Filter(1150, 6);
                    return HeistSynth.One(0.34f, 0.7f, t => { float k = t / 0.34f; p += (330 - 130 * k) / Synth.Rate; float v = HeistSynth.Saw(p) * 0.6f + hiss.Next() * 0.4f; a.Run(v); b.Run(v); return (a.Band + b.Band * 0.6f) * Clamp01(t * 40) * (1 - k); });
                case MartNoise.Step1: case MartNoise.Step2: case MartNoise.Step3: // rubber on vinyl
                {
                    float up = 1 + 0.13f * (n - (int)MartNoise.Step1);
                    a = new Filter(1150 * up, 1.6f); b = new Filter(3000 * up, 3);
                    return HeistSynth.One(0.16f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(125 * up * t) * Exp(-t * 55) + a.Band * Exp(-t * 80) * 0.9f + b.Band * Exp(-t * 46) * 0.16f; });
                }

                // ---- The shop has something to say
                case MartNoise.Chime: return HeistSynth.One(2.2f, 0.6f, t => { float v = 0; int[] tune = { 79, 76, 72, 79 }; for (int i = 0; i < 4; i++) { float d = t - i * 0.27f, hz = HeistSynth.Hz(tune[i]); if (d > 0) v += (Sin(hz * d) + Sin(hz * 2.01f * d) * 0.3f * Exp(-d * 5) + Sin(hz * 3.01f * d) * 0.12f * Exp(-d * 9)) * Exp(-d * 3.4f) * Clamp01(d * 260); } return v; });
                case MartNoise.Won: case MartNoise.Lost:
                {
                    bool won = noise == MartNoise.Won;
                    int[] tune = won ? new[] { 65, 69, 72, 77, 81, 84 } : new[] { 69, 68, 67, 60 };
                    float gap = won ? 0.10f : 0.24f;
                    return HeistSynth.One(won ? 2.2f : 1.9f, 0.75f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float d = t - i * gap, hz = HeistSynth.Hz(tune[i]) * (won ? 1 : 1 + 0.008f * Sin(6 * t)); if (d > 0) v += (won ? Sin(hz * d) + Sin(hz * 4 * d) * 0.25f * Exp(-d * 12) : Drive(HeistSynth.Saw(hz * d) * 0.8f) * 0.5f) * Exp(-d * (won ? 3 : 4.5f)) * Clamp01(d * 200); }
                        return Drive(v * 0.7f);
                    });
                }
                default: a = new Filter(2100, 4); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(1250 * t) * 0.7f + a.Band) * Exp(-t * 80); });
            }
        }
    }

    /// <summary>What comes out of the ceiling: sixteen bars of a bossa nova in F that nobody asked for. Vibes play it first, then a flute.</summary>
    sealed class MartMusic
    {
        const int Rate = 32000, Step = 3810, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // 126 to the minute
        static readonly int[] Roots = { 41, 41, 43, 36, 41, 38, 43, 36, 46, 46, 45, 38, 43, 36, 41, 36 };
        static readonly int[][] Chords =
        {
            new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 58, 62, 65 }, new[] { 58, 62, 64 }, new[] { 57, 60, 64 }, new[] { 54, 60, 64 }, new[] { 58, 62, 65 }, new[] { 58, 62, 64 },
            new[] { 57, 62, 65 }, new[] { 55, 61, 65 }, new[] { 55, 60, 64 }, new[] { 54, 60, 64 }, new[] { 58, 62, 65 }, new[] { 58, 62, 64 }, new[] { 57, 60, 64 }, new[] { 58, 62, 64 },
        };
        /// <summary>The tune: for every bar the step, the note, and for how many steps.</summary>
        static readonly int[][] Tune =
        {
            new[] { 0, 72, 6, 6, 69, 2, 8, 72, 4, 12, 74, 4 }, new[] { 0, 72, 10 }, new[] { 0, 70, 6, 6, 67, 2, 8, 70, 4, 12, 72, 4 }, new[] { 0, 70, 10, 12, 67, 4 },
            new[] { 0, 69, 6, 6, 72, 2, 8, 76, 4, 12, 77, 4 }, new[] { 0, 78, 6, 6, 74, 2, 8, 69, 8 }, new[] { 0, 70, 4, 4, 74, 4, 8, 77, 4, 12, 74, 4 }, new[] { 0, 76, 6, 6, 72, 10 },
            new[] { 0, 74, 6, 6, 77, 2, 8, 81, 8 }, new[] { 0, 79, 6, 6, 77, 2, 8, 73, 8 }, new[] { 0, 72, 6, 6, 76, 2, 8, 79, 8 }, new[] { 0, 78, 6, 6, 81, 2, 8, 78, 4, 12, 74, 4 },
            new[] { 0, 77, 6, 6, 74, 2, 8, 70, 8 }, new[] { 0, 76, 4, 4, 74, 4, 8, 72, 4, 12, 70, 4 }, new[] { 0, 69, 12, 12, 72, 4 }, new[] { 0, 70, 4, 4, 67, 4, 8, 64, 8 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(37);
        public readonly Samples Made;

        public MartMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            foreach (var one in new[] { (2711, 0.40f), (4001, 0.34f), (6299, 0.27f), (9137, 0.20f), (13001, 0.13f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2 * 0.6f; mix[to + 1] += room[i * 2] * one.Item2 * 0.6f;
                }
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 6, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(hz * (2 + 5 * Exp(-t * 11)), 0.9f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.5f + Synth.Sin(hz * t));
                Put(at + i, f.Low * Math.Min(1, i / 90f) * Exp(-t * 2.4f) * Math.Min(1, (length - i) / 1200f) * loud, 0.5f, 0.04f);
            }
        }

        /// <summary>A nylon guitar, all strings at once, or nearly.</summary>
        void Strum(int at, int[] notes, float loud)
        {
            for (int s = 0; s < notes.Length; s++)
            {
                float hz = HeistSynth.Hz(notes[s]);
                int late = at + s * 190;
                for (int i = 0; i < Rate / 3; i++)
                {
                    float t = (float)i / Rate, v = 0;
                    for (int h = 1; h < 6; h++) v += Synth.Sin(hz * h * t) * Exp(-t * (5 + 5 * h)) / h;
                    Put(late + i, v * Math.Min(1, i / 40f) * Math.Min(1, (Rate / 3 - i) / 900f) * loud, 0.36f, 0.25f);
                }
            }
        }

        void Shaker(int at, float loud) { var f = new Filter(6400, 1f, Rate); for (int i = 0; i < Rate / 18; i++) { float k = i * 18f / Rate; f.Run(noise.Next()); Put(at + i, f.High * (float)Math.Sin(Math.PI * Math.Sqrt(k)) * loud, 0.7f, 0.1f); } }
        void Rim(int at, float loud) { var f = new Filter(1900, 3f, Rate); for (int i = 0; i < Rate / 16; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (Synth.Sin(1720 * t) * 0.6f + f.Band) * Exp(-t * 95) * loud, 0.42f, 0.35f); } }
        void Kick(int at, float loud) { for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; Put(at + i, Synth.Sin(52 * t + 0.7f * (1 - Exp(-t * 34))) * Exp(-t * 17) * loud, 0.5f, 0.03f); } }

        void Vibes(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            int n = length + Rate / 2;
            for (int i = 0; i < n; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t) + Synth.Sin(hz * 4 * t) * 0.28f * Exp(-t * 14)) * Exp(-t * 2.3f) * (1 + 0.28f * Synth.Sin(5.2f * t)) * Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 9000f) * loud, 0.6f, 0.5f); }
        }

        void Flute(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            var f = new Filter(hz * 2, 2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz * (1 + 0.006f * Synth.Sin(5.4f * t) * Math.Min(1, t * 3)) / Rate;
                f.Run(noise.Next());
                Put(at + i, (Synth.Sin(p) + 0.22f * Synth.Sin(2 * p) + 0.07f * Synth.Sin(3 * p) + f.Band * 0.10f) * Math.Min(1, i / 1100f) * Math.Min(1, (length - i) / 1500f) * loud, 0.55f, 0.55f);
            }
        }

        void Play(int at, int bar)
        {
            int root = Roots[bar], fifth = root > 41 ? root - 5 : root + 7;
            Bass(at, root, Step * 6, 0.62f); Bass(at + 6 * Step, fifth, Step * 2, 0.45f); Bass(at + 8 * Step, fifth, Step * 6, 0.55f); Bass(at + 14 * Step, root, Step * 2, 0.45f);
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 10 } : new[] { 2, 6, 12 }) Strum(at + s * Step, Chords[bar], s == 0 ? 0.15f : 0.12f);
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 12 } : new[] { 4, 10 }) Rim(at + s * Step, 0.30f);
            for (int s = 0; s < 16; s++) Shaker(at + s * Step, s % 4 == 0 ? 0.13f : s % 2 == 0 ? 0.09f : 0.05f);
            Kick(at, 0.5f); Kick(at + 8 * Step, 0.42f); Kick(at + 6 * Step, 0.22f); Kick(at + 14 * Step, 0.22f);
            var tune = Tune[bar];
            for (int i = 0; i < tune.Length; i += 3)
                if (bar < 8) Vibes(at + tune[i] * Step, tune[i + 1], tune[i + 2] * Step, 0.24f); else Flute(at + tune[i] * Step, tune[i + 1], tune[i + 2] * Step - 400, 0.17f);
        }
    }
}
