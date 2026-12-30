using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Skate
{
    /// <summary>What a race sounds like. Plucks, bass and drums are the music: every push plays the next bit of it.</summary>
    public enum SkateNoise
    {
        Chord1, Chord2, Chord3, Chord4, // D minor, B flat, F, C: what the notes are played over
        Wind, Glide, Crowd,
        Pluck, Bell, Bass, Kick, Snare, Hat,
        Carve1, Carve2, Carve3, Scrape, Crack, Splash, Bump, Snow, Cheer, Horn, Rattle, Burst,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class SkateSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)SkateNoise.Count];
        static readonly Queue<KeyValuePair<SkateNoise, Samples>> made = new Queue<KeyValuePair<SkateNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(SkateNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)SkateNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Thin Ice sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)SkateNoise.Count) return;
                Samples samples = null;
                try { samples = SkateSynth.Make((SkateNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<SkateNoise, Samples>((SkateNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<SkateNoise, Samples> one;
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
    public static class SkateSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Hz(float fromA4) => 440f * (float)Math.Pow(2, fromA4 / 12);

        /// <summary>Struck metal: partials that don't belong together, the high ones gone first.</summary>
        static float Ring(float t, float hz, float decay, float bright)
        {
            float v = 0;
            float[] at = { 1f, 1.483f, 2.217f, 2.931f, 4.07f, 5.63f }, loud = { 0.7f, 1f, 0.75f, 0.6f, 0.5f, 0.35f };
            for (int i = 0; i < at.Length; i++) v += Sin(hz * at[i] * t + i * 0.21f) * loud[i] * Exp(-t * decay * (1 + i * bright));
            return v * 0.42f;
        }

        /// <summary>A soft chord that goes round: every note twice, a hair apart, like a small string section far away.</summary>
        static Samples Chord(float[] notes)
        {
            var low = new Filter(1500, 0.7f);
            return HeistSynth.Round(6f, 0.55f, t =>
            {
                float v = 0;
                for (int n = 0; n < notes.Length; n++)
                {
                    float hz = Hz(notes[n]), swell = 0.75f + 0.25f * Sin(t / 6f * (1 + n % 3) + n * 0.31f);
                    for (int h = 1; h <= 5; h++)
                    {
                        float k = 1f / (h * (0.7f + 0.3f * h));
                        v += (Sin(hz * h * 0.9985f * t + n * 0.13f) + Sin(hz * h * 1.0017f * t + n * 0.37f + h * 0.11f)) * k * swell * (n == 0 ? 0.9f : 0.6f);
                    }
                }
                low.Run(v);
                return low.Low;
            });
        }

        public static Samples Make(SkateNoise noise)
        {
            var hiss = new Hiss(907 + (int)noise * 31);
            Filter a, b, c;
            float p = 0;
            switch (noise)
            {
                // ---- Music. Notes are told in semitones from the A above middle C.
                case SkateNoise.Chord1: return Chord(new[] { -31f, -19f, -12f, -7f, -4f });
                case SkateNoise.Chord2: return Chord(new[] { -35f, -23f, -16f, -7f, -4f });
                case SkateNoise.Chord3: return Chord(new[] { -28f, -16f, -9f, -4f, 0f });
                case SkateNoise.Chord4: return Chord(new[] { -33f, -21f, -14f, -9f, -5f });
                case SkateNoise.Pluck: // a dulcimer, on the A
                    a = new Filter(3200, 0.9f);
                    return HeistSynth.One(1.5f, 0.75f, t =>
                    {
                        float v = 0;
                        for (int h = 1; h <= 7; h++) v += Sin(440f * h * (1 + 0.0004f * h * h) * t + h * 0.2f) * Exp(-t * (2.6f + 1.9f * h)) / (float)Math.Pow(h, 0.8);
                        a.Run(hiss.Next());
                        return v * Clamp01(t * 900) + a.Band * Exp(-t * 160) * 0.7f;
                    });
                case SkateNoise.Bell: // glass, an octave up
                    return HeistSynth.One(1.8f, 0.6f, t => (Sin(880 * t + 0.9f * Exp(-t * 7) * Sin(880 * 3.5f * t)) * Exp(-t * 3.2f) + 0.35f * Sin(1760 * t) * Exp(-t * 5) + 0.18f * Sin(2637 * t) * Exp(-t * 8)) * Clamp01(t * 600));
                case SkateNoise.Bass: // the A two octaves and more below
                    a = new Filter(420, 1.1f);
                    return HeistSynth.One(0.9f, 0.9f, t => { a.Tune(160 + 620 * Exp(-t * 9), 1.1f); a.Run(Drive((Sin(55 * t) + 0.5f * Sin(110 * t) + 0.33f * Sin(165 * t) + 0.22f * Sin(220 * t)) * 1.3f)); return a.Low * Exp(-t * 3.4f) * Clamp01(t * 300); });
                case SkateNoise.Kick:
                    return HeistSynth.One(0.32f, 0.95f, t => { p += (48 + 120 * Exp(-t * 42)) / Synth.Rate; return Drive(Sin(p) * 1.6f) * Exp(-t * 12) + hiss.Next() * Exp(-t * 320) * 0.35f; });
                case SkateNoise.Snare: // more a brush than a stick
                    a = new Filter(1900, 0.8f); b = new Filter(5200, 0.8f);
                    return HeistSynth.One(0.26f, 0.75f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(196 * t) * Exp(-t * 34) * 0.5f + (a.Band * 0.8f + b.Band * 0.7f) * Exp(-t * 19); });
                case SkateNoise.Hat: // a sleigh bell
                    a = new Filter(8200, 1.2f);
                    return HeistSynth.One(0.22f, 0.5f, t => { a.Run(hiss.Next()); return (Ring(t, 3480, 16, 0.2f) * 0.8f + Ring(t, 4120, 20, 0.2f) * 0.6f + a.Band * 0.7f * Exp(-t * 30)) * Clamp01(t * 500); });

                // ---- All the time
                case SkateNoise.Wind:
                    a = new Filter(480, 0.9f); b = new Filter(1500, 0.8f);
                    return HeistSynth.Round(5f, 0.6f, t => { float w = hiss.Next(); a.Tune(480 + 170 * Sin(t / 5f) + 70 * Sin(t * 3 / 5f), 0.9f); a.Run(w); b.Run(w); return a.Band * (1 + 0.25f * Sin(t * 2 / 5f)) + b.Band * 0.18f; });
                case SkateNoise.Glide: // a blade that runs
                    a = new Filter(3600, 1.4f); b = new Filter(6800, 1.1f); c = new Filter(900, 1.2f);
                    return HeistSynth.Round(2f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(w); return (a.Band + 0.6f * b.Band + 0.35f * c.Band) * (0.85f + 0.1f * Sin(11 * t) + 0.08f * Sin(17 * t)); });
                case SkateNoise.Crowd: return Crowd();
                case SkateNoise.Cheer:
                    a = new Filter(900, 1.0f); b = new Filter(1700, 1.4f); c = new Filter(2900, 1.4f);
                    return HeistSynth.One(3.4f, 0.8f, t =>
                    {
                        float w = hiss.Next(), up = Clamp01(t * 3.2f) * Clamp01((3.4f - t) / 2.1f), v = 0;
                        a.Tune(760 + 260 * Clamp01(t * 1.5f), 1.0f); a.Run(w); b.Run(w); c.Run(w);
                        for (int i = 0; i < 9; i++) // some of them can be made out
                        {
                            float at = t - 0.09f * i - 0.05f, hz = 390 + 61 * (i * 5 % 9), on = Clamp01(at * 6) * Clamp01((1.1f + 0.13f * i - at) * 2.4f);
                            if (at > 0) v += Drive(Sin(hz * (1 + 0.25f * (float)Math.Sin(Math.Min(at * 2.2f, 2.6f))) * at + 0.4f * Sin(5.5f * at)) * 1.5f) * on * 0.05f;
                        }
                        return (a.Band + b.Band * 0.6f + c.Band * 0.3f) * up * (0.85f + 0.15f * Sin(9 * t)) + v;
                    });
                case SkateNoise.Horn: // over the line
                    a = new Filter(1700, 0.8f);
                    return HeistSynth.One(1.5f, 0.6f, t => { a.Run(Drive((Sin(294 * t) + Sin(370 * t) + 0.7f * Sin(440 * t) + 0.5f * Sin(588.5f * t) + 0.4f * Sin(741 * t)) * 1.5f)); return a.Low * Clamp01(t * 40) * Clamp01((1.5f - t) * 4); });
                case SkateNoise.Rattle: // a wooden ratchet, the way football grounds used to have them
                    a = new Filter(1300, 3); b = new Filter(2600, 3);
                    return HeistSynth.One(0.9f, 0.5f, t => { float k = t % 0.043f; float w = hiss.Next() * Exp(-k * 190); a.Run(w); b.Run(w); return (a.Band + b.Band) * Clamp01(t * 12) * Clamp01((0.9f - t) * 6); });

                // ---- Blades, ice, snow
                case SkateNoise.Carve1: case SkateNoise.Carve2: case SkateNoise.Carve3: // steel pushing away: a rasp that opens up
                {
                    int n = noise - SkateNoise.Carve1;
                    a = new Filter(2400, 1.6f); b = new Filter(5200, 1.2f); c = new Filter(620, 1.6f);
                    return HeistSynth.One(0.36f + 0.04f * n, 0.8f, t =>
                    {
                        float k = t / (0.36f + 0.04f * n), w = hiss.Next(), e = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(Clamp01(k), 0.62)), 1.4);
                        a.Tune(1700 + 260 * n + 2600 * k, 1.7f); a.Run(w); b.Run(w); c.Run(w);
                        return (a.Band + b.Band * 0.55f * k + c.Band * 0.7f * (1 - k)) * e * (0.8f + 0.2f * Sin((46 + 9 * n) * t));
                    });
                }
                case SkateNoise.Scrape: // the wrong foot
                    a = new Filter(3100, 5); b = new Filter(1250, 3); c = new Filter(260, 1.4f);
                    return HeistSynth.One(0.55f, 0.85f, t => { float w = hiss.Next(); a.Tune(3300 - 2900 * t, 5); a.Run(w); b.Run(w); c.Run(w); float e = Clamp01(t * 60) * Exp(-t * 6); return (a.Band * 1.4f + b.Band) * e * (0.7f + 0.3f * Sin(63 * t)) + c.Band * Exp(-t * 14) * 1.5f; });
                case SkateNoise.Crack: // lake ice: a crack that runs away and sings
                    a = new Filter(2100, 1.2f);
                    return HeistSynth.One(1.1f, 1f, t =>
                    {
                        a.Run(hiss.Next());
                        float snap = a.Band * (Exp(-t * 55) + 0.7f * Exp(-Math.Abs(t - 0.05f) * 160) + 0.5f * Exp(-Math.Abs(t - 0.11f) * 190) + 0.35f * Exp(-Math.Abs(t - 0.19f) * 200)) * 1.8f;
                        p += (190 + 1900 * Exp(-t * 11)) / Synth.Rate; // the ping: high sounds run through ice faster than low ones
                        return snap + Sin(p) * Exp(-t * 6) * 0.55f + Sin(74 * t) * Exp(-t * 13) * 0.8f;
                    });
                case SkateNoise.Splash:
                    a = new Filter(1100, 0.9f); b = new Filter(3600, 0.9f);
                    return HeistSynth.One(0.9f, 0.8f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Tune(1500 - 900 * Clamp01(t * 2), 0.9f); a.Run(w); b.Run(w);
                        for (int i = 0; i < 7; i++) { float k = t - 0.12f - i * 0.083f; if (k > 0) v += Sin((420 + 130 * (i * 3 % 7)) * k + 900 * k * k) * Exp(-k * 38) * 0.16f; } // drops
                        return (a.Band * 1.1f + b.Band * 0.5f) * Clamp01(t * 40) * Exp(-t * 6) + v;
                    });
                case SkateNoise.Burst: // both blades dig in, and the air opens up
                    a = new Filter(500, 1.3f); b = new Filter(4200, 1.0f); c = new Filter(180, 1.2f);
                    return HeistSynth.One(1.2f, 0.85f, t =>
                    {
                        float w = hiss.Next(), up = 1 - Exp(-t * 6);
                        a.Tune(380 + 2300 * up, 1.4f); a.Run(w); b.Run(w); c.Run(w);
                        return a.Band * Clamp01(t * 22) * Exp(-t * 3.1f) * 1.2f + b.Band * Exp(-t * 26) * 0.9f + (Sin(62 * t) * Exp(-t * 11) + c.Band * Exp(-t * 9)) * 0.9f;
                    });
                case SkateNoise.Bump:
                    a = new Filter(300, 1.2f); b = new Filter(1500, 1);
                    return HeistSynth.One(0.3f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(88 * t) * Exp(-t * 26) + a.Band * Exp(-t * 20) * 1.3f + b.Band * Exp(-t * 34) * 0.4f; });
                default: // Snow: into the bank
                    a = new Filter(700, 0.8f); b = new Filter(2600, 0.8f);
                    return HeistSynth.One(0.6f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band * 1.2f + b.Band * 0.5f) * Clamp01(t * 26) * Exp(-t * 6.5f) + Sin(66 * t) * Exp(-t * 20) * 0.5f; });
            }
        }

        /// <summary>A few hundred people talking at once, and now and then a cowbell or somebody whistling.</summary>
        static Samples Crowd()
        {
            var hiss = new Hiss(4711);
            Filter a = new Filter(420, 1.2f), b = new Filter(980, 1.4f), c = new Filter(2300, 1.2f);
            var dice = new Sim.Dice(12);
            const float long_ = 8f;
            var talk = new float[24];
            for (int i = 0; i < talk.Length; i++) talk[i] = dice.Range(0f, 1f);
            var bells = new (float at, float hz, float loud)[16];
            for (int i = 0; i < bells.Length; i++) { float t = dice.Range(0.3f, long_ - 0.9f); bells[i] = (t, i % 3 == 0 ? 610 : i % 3 == 1 ? 745 : 512, dice.Range(0.05f, 0.16f)); }
            return HeistSynth.Round(long_, 0.6f, t =>
            {
                float w = hiss.Next(), v = 0, m1 = 0, m2 = 0;
                a.Run(w); b.Run(w); c.Run(w);
                for (int i = 0; i < 6; i++)
                {
                    m1 += Sin((2 + i) * 3 / long_ * t + talk[i]) * 0.17f; m2 += Sin((5 + i * 2) * 2 / long_ * t + talk[i + 6]) * 0.17f;
                }
                foreach (var (at, hz, loud) in bells)
                    for (int k = 0; k < 3; k++) { float q = t - at - k * 0.21f; if (q > 0 && q < 0.6f) v += Ring(q, hz, 9, 0.35f) * loud; }
                float s = t - 5.1f; // the whistle
                if (s > 0 && s < 0.55f) v += Sin((1900 + 700 * (float)Math.Sin(s * 5.7f)) * s) * 0.05f * Clamp01(s * 30) * Clamp01((0.55f - s) * 12);
                return a.Band * (1 + m1) + b.Band * 0.7f * (1 + m2) + c.Band * 0.22f * (1 + m1 * m2) + v;
            });
        }
    }
}
