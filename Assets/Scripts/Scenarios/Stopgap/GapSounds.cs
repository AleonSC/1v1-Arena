using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Gap
{
    /// <summary>What a canyon full of junk can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum GapNoise
    {
        Amble, Hurry, // the music
        Wind, Engine, // loops
        Sand1, Sand2, Sand3, Board1, Board2, Board3, Grab, Throw, Whiff, Shove, Hit1, Hit2, Oof1, Oof2, Scream, Splat, Boing, Hop,
        Wood1, Wood2, Metal, Clang, Glass, Rubber, Soft, Squeak, Heavy,
        Creak1, Creak2, Snap, Tape, Rip, Nope, Chute, Splash,
        Reached, Win, Lose, Slam, Latch, Flush, Bell, Tick, Caw1, Caw2,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class GapSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)GapNoise.Count];
        static readonly Queue<KeyValuePair<GapNoise, Samples>> made = new Queue<KeyValuePair<GapNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(GapNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)GapNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Stopgap sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)GapNoise.Count) return;
                Samples samples = null;
                try { samples = GapSynth.Make((GapNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<GapNoise, Samples>((GapNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<GapNoise, Samples> one;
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
    public static class GapSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Pow(double a, double b) => (float)Math.Pow(a, b);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Metal struck: a few tones that don't belong together, dying away at their own pace.</summary>
        static Samples Struck(float seconds, float loud, float hz, float ring, float bite, int seed)
        {
            var hiss = new Hiss(seed);
            var a = new Filter(hz * 5.3f, 1.2f);
            float[] over = { 1f, 1.48f, 2.13f, 2.96f, 3.87f, 5.21f }, much = { 1f, 0.8f, 0.7f, 0.5f, 0.36f, 0.24f };
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < over.Length; i++) v += Sin(hz * over[i] * t + i * 0.37f) * much[i] * Exp(-t * ring * (1 + i * 0.35f));
                a.Run(hiss.Next());
                return Drive(v * 0.5f + a.Band * Exp(-t * 70) * bite);
            });
        }

        /// <summary>Something flat landing: a thud with a slap on top.</summary>
        static Samples Thud(float seconds, float loud, float hz, float slap, float slapHz, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(slapHz, 1f), b = new Filter(hz * 3f, 0.8f);
            return HeistSynth.One(seconds, loud, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(hz * t + 0.9f * (1 - Exp(-t * 35))) * Exp(-t * 17) * 1.6f + b.Low * Exp(-t * 22) + a.Band * Exp(-t * 48) * slap); });
        }

        /// <summary>A plank knocked on: short, with the hollow of whatever is under it.</summary>
        static Samples Knock(float seconds, float loud, float hz, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(hz * 2.7f, 3.5f), b = new Filter(hz * 6.1f, 3f);
            return HeistSynth.One(seconds, loud, t => { float w = hiss.Next() * Exp(-t * 160); a.Run(w); b.Run(w); return Drive(Sin(hz * t) * Exp(-t * 24) * 1.1f + Sin(hz * 2.71f * t) * Exp(-t * 42) * 0.5f + a.Band * 2.6f + b.Band * 1.4f); });
        }

        /// <summary>Wood under strain: it sticks and slips, in ever quicker little cracks.</summary>
        static Samples Creak(float seconds, float loud, float from, float to, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(620, 6), b = new Filter(1350, 7), c = new Filter(2700, 5);
            float p = 0, e = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += (from + (to - from) * k + 9 * Sin(t * 7)) / Synth.Rate;
                if (p >= 1) { p -= 1; e = 0.6f + 0.4f * hiss.Next(); }
                e *= 0.985f;
                float v = e * (0.5f + 0.5f * hiss.Next());
                a.Run(v); b.Run(v); c.Run(v);
                return (a.Band + b.Band * 0.8f + c.Band * 0.4f) * Pow(Math.Sin(Math.PI * Pow(k, 0.7)), 0.7);
            });
        }

        /// <summary>A human throat: from one pitch to another.</summary>
        static Samples Voice(float seconds, float loud, Func<float, float> pitch, float vowel, float breath, Func<float, float> swell, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(vowel, 5), b = new Filter(vowel * 1.9f, 6), c = new Filter(2700, 3);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += pitch(k) * (1 + 0.012f * Sin(5.6f * t)) / Synth.Rate;
                float v = HeistSynth.Saw(p) * 0.8f + hiss.Next() * breath;
                a.Run(v); b.Run(v); c.Run(v);
                return (a.Band * 1.2f + b.Band * 0.7f + c.Band * 0.25f) * swell(k);
            });
        }

        public static Samples Make(GapNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(2203 + n * 37);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case GapNoise.Amble: case GapNoise.Hurry: return new GapMusic(noise == GapNoise.Hurry).Made;

                // ---- Loops
                case GapNoise.Wind: // up the canyon, with a whistle in it now and then
                    a = new Filter(260, 0.8f); b = new Filter(820, 5f); c = new Filter(1300, 9f);
                    return HeistSynth.Round(9f, 0.6f, t =>
                    {
                        float w = hiss.Next(), g = 0.55f + 0.3f * Sin(t / 9f) + 0.2f * Sin(t / 3f + 0.2f);
                        if (((int)(t * Synth.Rate) & 63) == 0) b.Tune(620 + 420 * g, 5f);
                        a.Run(w); b.Run(w); c.Run(w);
                        return a.Low * g * 1.2f + b.Band * 0.20f * g * g + c.Band * 0.05f * Math.Max(0, g - 0.6f);
                    });
                case GapNoise.Engine: // an old radial, coughing along
                    a = new Filter(420, 1.2f); b = new Filter(1500, 1.2f);
                    return HeistSynth.Round(3f, 0.55f, t =>
                    {
                        const float hz = 74; // whole turns fit into three seconds
                        p = hz * t;
                        float beat = p - (float)Math.Floor(p), cough = 0.8f + 0.2f * Sin(t * 14 / 3f);
                        a.Run((Exp(-beat * 7) * 2 - 0.285f) * cough + hiss.Next() * 0.25f * Exp(-beat * 9)); b.Run(hiss.Next() * (0.3f + 0.7f * Exp(-beat * 5)));
                        return Drive(a.Low * 1.5f + b.Band * 0.25f + 0.25f * Sin(hz * 2 * t));
                    });

                // ---- Feet and hands
                case GapNoise.Sand1: case GapNoise.Sand2: case GapNoise.Sand3:
                {
                    int i = n - (int)GapNoise.Sand1;
                    a = new Filter(1900 + 350 * i, 0.9f); b = new Filter(420, 0.9f);
                    return HeistSynth.One(0.24f, 0.55f, t => { float w = hiss.Next(), late = Math.Max(0, t - 0.03f); a.Run(w * (hiss.Next() > 0.3f ? 1 : 0.3f)); b.Run(w); return Sin((66 + 7 * i) * t) * Exp(-t * 40) * 0.7f + b.Band * Exp(-t * 30) + a.Band * Clamp01(t * 60) * Exp(-late * 26) * 0.8f; });
                }
                case GapNoise.Board1: return Knock(0.26f, 0.7f, 128, 21);
                case GapNoise.Board2: return Knock(0.26f, 0.7f, 141, 22);
                case GapNoise.Board3: return Knock(0.26f, 0.7f, 116, 23);
                case GapNoise.Grab: a = new Filter(1500, 1.1f); b = new Filter(3300, 1.3f); return HeistSynth.One(0.22f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(150 * t) * Exp(-t * 46) + a.Band * Exp(-t * 24) + b.Band * Exp(-Math.Max(0, t - 0.05f) * 34) * 0.5f * Clamp01(t * 30); });
                case GapNoise.Throw: case GapNoise.Whiff:
                {
                    float big = noise == GapNoise.Throw ? 1f : 0.62f;
                    a = new Filter(600, 1.6f);
                    return HeistSynth.One(0.36f * big, 0.7f, t => { float k = t / (0.36f * big); a.Tune(380 + 1400 * (float)Math.Sin(Math.PI * k) / big, 1.6f); a.Run(hiss.Next()); return a.Band * Pow(Math.Sin(Math.PI * k), 1.6); });
                }
                case GapNoise.Shove: return Thud(0.26f, 0.9f, 98, 2.0f, 1300, 5);
                case GapNoise.Hit1: return Thud(0.4f, 1f, 70, 2.2f, 1100, 7);
                case GapNoise.Hit2: return Thud(0.4f, 1f, 82, 2.6f, 1500, 8);
                case GapNoise.Oof1: return Voice(0.30f, 0.7f, k => 176 - 72 * k, 560, 0.5f, k => Clamp01(k * 12) * Pow(1 - k, 1.3), 9);
                case GapNoise.Oof2: return Voice(0.36f, 0.7f, k => 148 - 60 * k, 640, 0.5f, k => Clamp01(k * 14) * Pow(1 - k, 1.3), 10);
                case GapNoise.Scream: // all the way down
                    return Voice(1.7f, 0.8f, k => k < 0.12f ? 300 + 1500 * k : 480 * Exp(-(k - 0.12f) * 1.15f), 900, 0.22f, k => Clamp01(k * 14) * Pow(1 - k, 1.6), 12);
                case GapNoise.Splat: a = new Filter(300, 0.8f); return HeistSynth.One(0.7f, 0.7f, t => { a.Run(hiss.Next()); return Drive(Sin(48 * t) * Exp(-t * 14) * 1.5f + a.Low * Exp(-t * 9) * 1.4f); });
                case GapNoise.Boing: return HeistSynth.One(0.62f, 0.75f, t => { p += (120 + 90 * Sin(9.5f * t) * Exp(-t * 3) + 60 * t) / Synth.Rate; return Drive((Sin(p) + 0.45f * Sin(p * 3.02f) + 0.25f * Sin(p * 5.1f)) * 1.3f) * Exp(-t * 6) * Clamp01(t * 200); });
                case GapNoise.Hop: a = new Filter(1200, 1.1f); return HeistSynth.One(0.2f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 26) * Clamp01(t * 60) + Sin((90 + 160 * t) * t) * Exp(-t * 26) * 0.6f; });

                // ---- Junk coming down
                case GapNoise.Wood1: return Knock(0.42f, 0.95f, 168, 31);
                case GapNoise.Wood2: return Knock(0.48f, 0.95f, 121, 32);
                case GapNoise.Metal: return Struck(0.7f, 0.85f, 318, 9, 1.4f, 11);
                case GapNoise.Clang: return Struck(1.1f, 0.95f, 176, 5.5f, 1.8f, 13);
                case GapNoise.Glass: return Struck(0.40f, 0.7f, 1260, 16, 0.7f, 14);
                case GapNoise.Rubber: return HeistSynth.One(0.34f, 0.8f, t => Drive(Sin(108 * t + 1.1f * (1 - Exp(-t * 18))) * Exp(-t * 13) * 1.8f));
                case GapNoise.Soft: a = new Filter(900, 0.9f); return HeistSynth.One(0.40f, 0.8f, t => { a.Run(hiss.Next()); return Sin(58 * t) * Exp(-t * 20) * 1.3f + a.Low * Exp(-t * 15) * 0.9f; });
                case GapNoise.Squeak: // four little wheels
                    a = new Filter(2900, 5);
                    return HeistSynth.One(0.5f, 0.45f, t => { p += (900 + 240 * Sin(6 * t)) / Synth.Rate; a.Run(HeistSynth.Saw(p) * (0.5f + 0.5f * Sin(6 * t + 0.2f)) + hiss.Next() * 0.2f); return a.Band * Clamp01(t * 40) * Clamp01((0.5f - t) * 6); });
                case GapNoise.Heavy: a = new Filter(190, 0.9f); return HeistSynth.One(0.8f, 1f, t => { a.Run(hiss.Next()); return Drive(Sin(44 * t + 0.8f * (1 - Exp(-t * 26))) * Exp(-t * 9) * 2f + a.Low * Exp(-t * 11) * 2f); });

                // ---- What becomes of a bridge
                case GapNoise.Creak1: return Creak(0.55f, 0.75f, 38, 95, 41);
                case GapNoise.Creak2: return Creak(0.75f, 0.85f, 30, 130, 42);
                case GapNoise.Snap:
                {
                    a = new Filter(1700, 1.4f); b = new Filter(4200, 1.2f); c = new Filter(480, 1f);
                    float e = 0;
                    return HeistSynth.One(0.9f, 1f, t =>
                    {
                        float w = hiss.Next();
                        if (hiss.Next() > 1 - 0.012f * Exp(-t * 7)) e = 1;
                        e *= 0.993f;
                        a.Run(w * (Exp(-t * 55) * 2.4f + e)); b.Run(w * (Exp(-t * 80) * 2 + e * 0.7f)); c.Run(w * Exp(-t * 20));
                        return Drive(a.Band * 1.4f + b.Band + c.Band * 2f + Sin(96 * t) * Exp(-t * 22) * 1.6f);
                    });
                }
                case GapNoise.Tape: // off the roll in one go, and bitten off
                    a = new Filter(3000, 1.3f); b = new Filter(5600, 1.6f);
                    return HeistSynth.One(0.62f, 0.75f, t =>
                    {
                        bool pull = t < 0.42f;
                        p += (150 + 260 * t) / Synth.Rate;
                        float w = hiss.Next() * (pull ? 0.45f + 0.55f * (p % 1f) : 0), snap = t > 0.46f ? Exp(-(t - 0.46f) * 90) : 0;
                        a.Run(w * 1.0f + hiss.Next() * snap * 1.4f); b.Run(w);
                        return (a.Band + b.Band * 0.8f) * Clamp01(t * 60);
                    });
                case GapNoise.Rip: a = new Filter(2000, 1.2f); return HeistSynth.One(0.40f, 0.8f, t => { p += (70 + 420 * t) / Synth.Rate; a.Tune(1300 + 5200 * t, 1.2f); a.Run(hiss.Next()); return a.Band * (0.3f + 0.7f * (p % 1f)) * Clamp01(t * 60) * Clamp01((0.40f - t) * 9); });
                case GapNoise.Nope: return HeistSynth.One(0.28f, 0.45f, t => { float hz = t < 0.12f ? 196 : 147; return Drive(Sin(hz * t) + 0.4f * Sin(hz * 2 * t)) * Clamp01(t * 200) * Clamp01((0.28f - t) * 20) * (t > 0.10f && t < 0.13f ? 0.1f : 1); });
                case GapNoise.Chute: // cloth filling with air
                    a = new Filter(500, 0.9f); b = new Filter(1600, 1.1f);
                    return HeistSynth.One(0.9f, 0.8f, t => { float w = hiss.Next(), pop = Exp(-Math.Max(0, t - 0.16f) * 16) * Clamp01((t - 0.14f) * 70); a.Run(w); b.Run(w); return Drive(a.Low * pop * 2.6f + Sin(72 * t) * pop + b.Band * (Clamp01(t * 8) * Exp(-t * 5) * 0.5f + pop * 0.6f)); });
                case GapNoise.Splash: // far below
                    a = new Filter(700, 0.8f); b = new Filter(1800, 0.8f);
                    return HeistSynth.One(1.4f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * Exp(-t * 5) + b.Band * Clamp01(t * 14) * Exp(-t * 4) * 0.6f; });

                // ---- Good news and bad
                case GapNoise.Reached: case GapNoise.Win: case GapNoise.Lose:
                {
                    int[] tune = noise == GapNoise.Reached ? new[] { 67, 71, 74 } : noise == GapNoise.Win ? new[] { 55, 59, 62, 67, 62, 67, 71, 74, 79 } : new[] { 62, 58, 55, 50 };
                    float gap = noise == GapNoise.Reached ? 0.085f : noise == GapNoise.Win ? 0.12f : 0.26f, seconds = tune.Length * gap + 1.1f;
                    a = new Filter(3600, 0.8f);
                    return HeistSynth.One(seconds, 0.8f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++)
                        {
                            float k = t - i * gap, hz = HeistSynth.Hz(tune[i]);
                            if (k <= 0) continue;
                            // A saloon piano, two strings of which have given up agreeing.
                            float die = Exp(-k * (i == tune.Length - 1 ? 2.4f : 4.5f));
                            v += (Sin(hz * k) + Sin(hz * 1.007f * k) * 0.8f + Sin(hz * 2.003f * k) * 0.5f * Exp(-k * 4) + Sin(hz * 3.01f * k) * 0.3f * Exp(-k * 8) + Sin(hz * 5.03f * k) * 0.12f * Exp(-k * 18)) * die * Clamp01(k * 600);
                        }
                        a.Run(v);
                        return Drive(a.Low * 0.55f) * Clamp01((seconds - t) * 4);
                    });
                }
                case GapNoise.Slam:
                    a = new Filter(850, 1.2f); b = new Filter(170, 0.9f);
                    return HeistSynth.One(0.9f, 1f, t => { float w = hiss.Next(), again = t > 0.11f ? Exp(-(t - 0.11f) * 34) * 0.4f : 0, e = Exp(-t * 24) + again; a.Run(w * e); b.Run(w * e); return Drive(Sin(78 * t) * Exp(-t * 15) * 2f + a.Band * 2.4f + b.Low * 2.4f + Sin(233 * t) * Exp(-t * 26) * 0.6f); });
                case GapNoise.Latch: a = new Filter(2300, 2.4f); return HeistSynth.One(0.24f, 0.6f, t => { float k = Math.Max(0, t - 0.10f); a.Run(hiss.Next()); return a.Band * (Exp(-t * 110) + (t > 0.10f ? Exp(-k * 80) * 1.3f : 0)) * 1.6f + (t > 0.10f ? Sin(640 * k) * Exp(-k * 50) * 0.5f : 0); });
                case GapNoise.Flush: // nobody knows where the water comes from
                    a = new Filter(600, 1.2f); b = new Filter(1500, 1f); c = new Filter(260, 2.5f);
                    return HeistSynth.One(3.4f, 0.8f, t =>
                    {
                        float w = hiss.Next(), rush = Clamp01(t * 5) * Exp(-Math.Max(0, t - 1.3f) * 2.4f), gulp = Clamp01((t - 1.5f) * 2) * Clamp01((3.3f - t) * 2);
                        if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(500 + 700 * rush, 1.2f); c.Tune(210 + 130 * Sin(5.5f * t + 2 * t * t * 0.2f), 6f); }
                        a.Run(w); b.Run(w); c.Run(w);
                        return a.Low * rush + b.Band * rush * 0.7f + c.Band * gulp * (0.6f + 0.4f * Sin(7 * t)) * 1.6f;
                    });
                case GapNoise.Bell: return Struck(1.8f, 0.7f, 392, 2.4f, 0.4f, 18);
                case GapNoise.Tick: a = new Filter(2100, 4); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(1250 * t) * 0.7f + a.Band) * Exp(-t * 80); });
                default: // the vulture has an opinion
                {
                    float low = noise == GapNoise.Caw1 ? 1f : 0.82f;
                    a = new Filter(1150 * low, 3f); b = new Filter(2500 * low, 3f);
                    return HeistSynth.One(0.85f, 0.6f, t =>
                    {
                        float k = t / 0.85f, e = Pow(Math.Sin(Math.PI * Pow(k, 0.5)), 0.8);
                        p += (430 - 190 * k + 26 * hiss.Next()) * low / Synth.Rate; q += 62f / Synth.Rate;
                        float v = HeistSynth.Saw(p) * (0.55f + 0.45f * Sin(q)) + hiss.Next() * 0.4f;
                        a.Run(v); b.Run(v);
                        return (a.Band + b.Band * 0.7f) * e;
                    });
                }
            }
        }
    }

    /// <summary>
    /// A stroll across the desert that never gets anywhere: a twanging guitar, a bass, somebody whistling and somebody else on a
    /// mouth organ. The second layer has a horse and a banjo in it, and is in a hurry.
    /// </summary>
    sealed class GapMusic
    {
        const int Rate = 32000, Step = 4286, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // sixteenths at 112 a minute
        // E minor, G, D, A... and round again. As roots, and whether the third is a big one.
        static readonly int[] Roots = { 40, 40, 43, 38, 40, 36, 38, 47 };
        static readonly bool[] Major = { false, false, true, true, false, true, true, true };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public GapMusic(bool hurry)
        {
            for (int bar = 0; bar < Bars; bar++) if (hurry) Fast(bar * Bar, bar); else Easy(bar * Bar, bar);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);

        void Put(int at, float v, float pan, float wet)
        {
            int i = (at % Length + Length) % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>The other wall of the canyon answers.</summary>
        void Echo()
        {
            foreach (var one in new[] { (Step * 3, 0.34f), (Step * 6 + 411, 0.20f), (Step * 9 + 877, 0.11f), (2711, 0.26f), (4733, 0.2f), (7411, 0.15f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2 * 0.7f; mix[to + 1] += room[i * 2] * one.Item2 * 0.7f;
                }
        }

        /// <summary>A string, plucked: a burst of noise that goes round and round and gets duller. shake: how much the hand on it trembles.</summary>
        void Pluck(int at, int note, float seconds, float loud, float pan, float bright, float wet, float shake = 0f)
        {
            float soft = 0.42f + 0.4f * bright, size = Rate / HeistSynth.Hz(note) - (1 - soft) / soft; // what dulls it holds it up a little, too
            int n = (int)size + 8, burst = (int)size, count = (int)(seconds * Rate);
            var ring = new float[n];
            float was = 0, even = 0, dull = 0;
            for (int i = 0; i < burst; i++) { was += (noise.Next() - was) * bright; ring[i] = was; even += was / burst; }
            for (int i = 0; i < burst; i++) ring[i] -= even;
            var body = new Filter(220, 1.2f, Rate);
            for (int i = 0; i < count; i++)
            {
                float v = ring[i % n];
                if (i >= burst)
                {
                    float back = i - size * (1 + shake * Synth.Sin(6.2f * i / Rate));
                    int k = Math.Max(0, (int)back);
                    float f = Math.Max(0, back - k);
                    v = ring[k % n] * (1 - f) + ring[(k + 1) % n] * f;
                    dull += (v - dull) * soft;
                    v = ring[i % n] = dull * 0.9965f;
                }
                body.Run(v);
                Put(at + i, (v + body.Band * 0.4f) * Math.Min(1, i / 20f) * Math.Min(1, (count - i) / 800f) * loud, pan, wet);
            }
        }

        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.35f * Synth.Sin(hz * 2 * t) * Exp(-t * 7) + 0.12f * noise.Next() * Exp(-t * 120)) * Math.Min(1, i / 70f) * Exp(-t * 3.2f) * Math.Min(1, (length - i) / 500f) * loud, 0.5f, 0.05f);
            }
        }

        void Whistle(int at, int from, int note, int length, float loud, float pan)
        {
            float p = 0;
            var f = new Filter(HeistSynth.Hz(note), 9, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, slide = Math.Min(1, i / 2200f), hz = HeistSynth.Hz(from) + (HeistSynth.Hz(note) - HeistSynth.Hz(from)) * slide * slide * (3 - 2 * slide);
                p += hz * (1 + 0.007f * Synth.Sin(5.4f * t) * Math.Min(1, t * 3)) / Rate;
                f.Run(noise.Next());
                Put(at + i, (Synth.Sin(p) + 0.08f * Synth.Sin(p * 2) + f.Band * 0.16f) * Math.Min(1, i / 1300f) * Math.Min(1, (length - i) / 2400f) * loud, pan, 0.8f);
            }
        }

        void Reed(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            Filter a = new Filter(1500, 1.6f, Rate), b = new Filter(2900, 2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz * (1 - 0.03f * Exp(-t * 14)) / Rate;
                float w = p - (float)Math.Floor(p), v = (w < 0.36f ? 1 : -0.56f) + 0.1f * noise.Next();
                a.Run(v); b.Run(v);
                Put(at + i, (a.Low * 0.5f + b.Band * 0.4f) * (0.8f + 0.2f * Synth.Sin(5.8f * t)) * Math.Min(1, i / 1700f) * Math.Min(1, (length - i) / 2000f) * loud, pan, 0.5f);
            }
        }

        void Brush(int at, float loud, float pan)
        {
            var f = new Filter(5200, 0.9f, Rate);
            for (int i = 0; i < Rate / 9; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.Band * Math.Min(1, i / 250f) * Exp(-t * 34) * loud, pan, 0.15f); }
        }

        /// <summary>Half a coconut.</summary>
        void Hoof(int at, float hz, float loud, float pan)
        {
            var f = new Filter(hz * 2.3f, 4, Rate);
            for (int i = 0; i < Rate / 9; i++) { float t = (float)i / Rate; f.Run(noise.Next() * Exp(-t * 190)); Put(at + i, (Synth.Sin(hz * t) * Exp(-t * 44) + f.Band * 2.2f) * loud, pan, 0.25f); }
        }

        void Drum(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(58 * t + 1.1f * (1 - Exp(-t * 30))) * 1.8f) * Exp(-t * 12) * loud, 0.5f, 0.2f); }
        }

        // The whistled tune: where in two bars, how long (sixteenths), and which note above E.
        static readonly (int at, int len, int note)[][] tunes =
        {
            new[] { (0, 6, 12), (6, 2, 15), (8, 8, 19), (18, 2, 17), (20, 2, 15), (22, 2, 14), (24, 7, 12) },
            new[] { (0, 4, 15), (4, 4, 19), (8, 6, 22), (14, 2, 21), (16, 6, 17), (22, 2, 14), (24, 8, 10) },
            new[] { (0, 6, 12), (6, 2, 15), (8, 8, 19), (16, 4, 24), (20, 4, 22), (24, 4, 19), (28, 4, 20) },
            new[] { (0, 4, 17), (4, 4, 14), (8, 8, 22), (16, 4, 21), (20, 4, 18), (24, 7, 23) },
        };

        void Easy(int at, int bar)
        {
            int root = Roots[bar], third = Major[bar] ? 4 : 3;
            Bass(at, root, Step * 7, 0.55f); Bass(at + 8 * Step, root + 7, Step * 5, 0.42f); Bass(at + 14 * Step, root + (bar % 2 == 0 ? 0 : 10), Step * 2, 0.34f);
            Brush(at + 4 * Step, 0.30f, 0.56f); Brush(at + 12 * Step, 0.34f, 0.44f);
            for (int s = 2; s < 16; s += 4) Brush(at + s * Step, 0.10f, 0.66f);
            // Low strings: one, five, eight, and the third late.
            int[] up = { 12, 19, 24, 24 + third - 12 };
            foreach (var (s, k, much) in new[] { (0, 0, 1f), (3, 1, 0.7f), (6, 2, 0.8f), (8, 1, 0.7f), (11, 3, 0.75f), (14, 2, 0.55f) }) Pluck(at + s * Step, root + up[k], 1.3f, 0.80f * much, 0.32f, 0.55f, 0.35f, 0.0025f);
            if (bar % 2 == 1) Pluck(at + 12 * Step, root + 24 + third, 1.6f, 0.62f, 0.66f, 0.8f, 0.6f, 0.004f);
            if (bar % 2 == 0)
            {
                var tune = tunes[bar / 2];
                for (int i = 0; i < tune.Length; i++) Whistle(at + tune[i].at * Step, 64 + (i == 0 ? tune[i].note - 2 : tune[i - 1].note), 64 + tune[i].note, tune[i].len * Step - Step / 3, 0.14f, 0.58f);
            }
            if (bar == 3 || bar == 7) { Reed(at + 6 * Step, root + 24, Step * 9, 0.09f, 0.30f); Reed(at + 6 * Step, root + 24 + third, Step * 9, 0.08f, 0.36f); Reed(at + 8 * Step, root + 31, Step * 7, 0.08f, 0.42f); }
        }

        void Fast(int at, int bar)
        {
            int root = Roots[bar], third = Major[bar] ? 4 : 3;
            for (int s = 0; s < 16; s += 4)
            {
                // Da-da-dum.
                Hoof(at + s * Step, 520, 0.42f, 0.42f); Hoof(at + (s + 2) * Step, 640, 0.24f, 0.58f); Hoof(at + (s + 3) * Step, 700, 0.30f, 0.52f);
                Drum(at + s * Step, s % 8 == 0 ? 0.55f : 0.34f);
                Brush(at + (s + 2) * Step, 0.26f, 0.5f);
            }
            int[] roll = { 24, 24 + third, 31, 36, 24 + third, 31, 36, 31 };
            for (int s = 0; s < 16; s++) Pluck(at + s * Step, root + roll[s % 8] + (s == 15 ? 2 : 0), 0.35f, s % 4 == 0 ? 0.62f : 0.42f, 0.70f, 0.95f, 0.2f);
            foreach (int s in new[] { 0, 6, 8, 14 }) Bass(at + s * Step, root + (s == 8 ? 7 : 0), Step * 2, 0.40f);
            if (bar % 4 == 3) for (int s = 8; s < 16; s++) Drum(at + s * Step, 0.14f + 0.05f * (s - 8));
            if (bar >= 4) { Reed(at, root + 24, Step * 3, 0.11f, 0.35f); Reed(at, root + 31, Step * 3, 0.09f, 0.45f); Reed(at + 6 * Step, root + 24 + third, Step * 2, 0.10f, 0.4f); Reed(at + 8 * Step, root + 31, Step * 5, 0.10f, 0.4f); }
        }
    }
}
