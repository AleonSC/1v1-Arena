using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Hushed
{
    /// <summary>What a station at rush hour can sound like. The three of the music run side by side and are faded into each other.</summary>
    public enum HushNoise
    {
        Prowl, Nerves, Blades, // the music
        Murmur, Vent, Roar, Rails, Heart, Grind, // loops
        Pfft1, Pfft2, Shell, Dry, MagOut, MagIn, Flesh1, Flesh2, Lining, Tile1, Tile2, LampOut, WindowOut, Gasp1, Gasp2, Scream, Step1, Step2, Step3,
        Chime, Doors, Brakes, Whistle, Stare, Relief, Cloth,
        Draw, Swish1, Swish2, Thrust, Cut1, Cut2, Stab, Clang1, Clang2, Parry, Grunt1, Grunt2, Fall, PowerDown, PowerUp, Won, Lost, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class HushSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)HushNoise.Count];
        static readonly Queue<KeyValuePair<HushNoise, Samples>> made = new Queue<KeyValuePair<HushNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(HushNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)HushNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Hush sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)HushNoise.Count) return;
                Samples samples = null;
                try { samples = HushSynth.Make((HushNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<HushNoise, Samples>((HushNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<HushNoise, Samples> one;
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
    public static class HushSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        /// <summary>Steel struck: a few tones that don't belong together, dying away at their own pace.</summary>
        static Samples Steel(float seconds, float loud, float hz, float ring, float bite, int seed)
        {
            var hiss = new Hiss(seed);
            var a = new Filter(Math.Min(9000, hz * 3.1f), 1.2f);
            float[] over = { 1f, 1.41f, 2.09f, 2.76f, 3.62f, 5.11f, 6.4f }, much = { 0.8f, 1f, 0.8f, 0.6f, 0.5f, 0.3f, 0.2f };
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < over.Length; i++) v += Sin(hz * over[i] * t + i * 0.37f) * much[i] * Exp(-t * ring * (1 + i * 0.3f));
                a.Run(hiss.Next());
                return Drive(v * 0.45f + a.Band * Exp(-t * 90) * bite);
            });
        }

        /// <summary>A body blow: a thud under cloth.</summary>
        static Samples Thud(float seconds, float loud, float hz, float slap, float slapHz, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(slapHz, 1f), b = new Filter(hz * 3f, 0.8f);
            return HeistSynth.One(seconds, loud, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(hz * t + 0.9f * (1 - Exp(-t * 35))) * Exp(-t * 17) * 1.6f + b.Low * Exp(-t * 22) + a.Band * Exp(-t * 48) * slap); });
        }

        /// <summary>A voice without words.</summary>
        static Samples Voice(float seconds, float loud, float from, float to, float vowel, float breath, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(vowel, 5), b = new Filter(vowel * 1.9f, 6), c = new Filter(2700, 3);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += (from + (to - from) * k) * (1 + 0.012f * Sin(5.3f * t)) / Synth.Rate;
                float v = HeistSynth.Saw(p) * (1 - breath) + hiss.Next() * breath;
                a.Run(v); b.Run(v); c.Run(v);
                return (a.Band * 1.2f + b.Band * 0.7f + c.Band * 0.35f) * Clamp01(t * 24) * (float)Math.Pow(1 - k, 1.1);
            });
        }

        /// <summary>Something thin through the air.</summary>
        static Samples Air(float seconds, float loud, float low, float high, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(low, 2.2f), b = new Filter(5200, 1f);
            return HeistSynth.One(seconds, loud, t => { float k = t / seconds; if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(low + (high - low) * Bump(k), 2.2f); float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band + b.High * 0.10f) * (float)Math.Pow(Bump(k), 1.7); });
        }

        /// <summary>A silenced pistol: the slide, and a cough.</summary>
        static Samples Pfft(float loud, float deep, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(900, 0.8f), b = new Filter(3400, 1.4f), c = new Filter(deep, 0.9f);
            return HeistSynth.One(0.42f, loud, t =>
            {
                float w = hiss.Next(), back = t - 0.055f, home = t - 0.088f;
                a.Run(w); b.Run(w); c.Run(w);
                float v = a.Low * Exp(-t * 34) * 1.5f + c.Low * Exp(-t * 20) * 2.2f + Sin(deep * 0.7f * t) * Exp(-t * 30) * 0.7f;
                if (back > 0) v += (b.Band * 0.8f + Sin(2650 * back) * 0.3f) * Exp(-back * 150);
                if (home > 0) v += (b.Band * 0.6f + Sin(1980 * home) * 0.35f) * Exp(-home * 110);
                return Drive(v);
            });
        }

        public static Samples Make(HushNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(2203 + n * 37);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case HushNoise.Prowl: case HushNoise.Nerves: case HushNoise.Blades: return new HushMusic(n).Made;

                // ---- Loops
                case HushNoise.Murmur: // fifty people talking, none of them to be understood
                {
                    const int voices = 9;
                    var luck = new System.Random(5);
                    var pitch = new float[voices]; var phase = new float[voices]; var left = new float[voices]; var loud = new float[voices]; var want = new float[voices];
                    var f1 = new Filter[voices]; var f2 = new Filter[voices];
                    for (int i = 0; i < voices; i++) { pitch[i] = i % 2 == 0 ? 95 + 9 * i : 175 + 8 * i; f1[i] = new Filter(500, 5); f2[i] = new Filter(1500, 6); }
                    float[] vowels = { 320, 480, 620, 700, 420 }, over = { 2100, 1700, 1200, 1100, 900 };
                    a = new Filter(1500, 0.7f); b = new Filter(260, 0.8f);
                    var room = new float[Synth.Rate / 5]; int at = 0;
                    return HeistSynth.Round(11f, 0.55f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < voices; i++)
                        {
                            if ((left[i] -= 1f / Synth.Rate) <= 0)
                            {
                                left[i] = 0.09f + 0.16f * (float)luck.NextDouble();
                                want[i] = luck.NextDouble() < 0.3 ? 0 : 0.4f + 0.6f * (float)luck.NextDouble();
                                int w = luck.Next(5);
                                f1[i].Tune(vowels[w], 5); f2[i].Tune(over[w], 6);
                            }
                            loud[i] += (want[i] - loud[i]) * 0.0009f;
                            phase[i] += pitch[i] * (1 + 0.05f * Sin(t * (0.7f + 0.13f * i))) / Synth.Rate;
                            float s = HeistSynth.Saw(phase[i]) + hiss.Next() * 0.25f;
                            f1[i].Run(s); f2[i].Run(s);
                            v += (f1[i].Band + f2[i].Band * 0.5f) * loud[i];
                        }
                        a.Run(v); b.Run(hiss.Next());
                        // A long tiled hall gives all of it back.
                        float back = room[at], far = room[(at + room.Length / 3) % room.Length];
                        room[at] = a.Low + back * 0.55f + far * 0.12f; at = (at + 1) % room.Length;
                        return a.Low * 0.5f + back * 0.8f + far * 0.5f + b.Low * 0.25f;
                    });
                }
                case HushNoise.Vent:
                    a = new Filter(180, 0.8f); b = new Filter(700, 1.2f);
                    return HeistSynth.Round(6f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.6f + b.Band * 0.10f + Sin(50 * t) * 0.10f + Sin(100 * t + 0.2f) * 0.06f + Sin(150 * t) * 0.02f; });
                case HushNoise.Roar: // a train going through without stopping
                    a = new Filter(150, 0.8f); b = new Filter(900, 0.8f); c = new Filter(3300, 1.6f);
                    return HeistSynth.Round(2.4f, 0.85f, t =>
                    {
                        float w = hiss.Next(), beat = t % 0.3f, two = (t + 0.09f) % 0.3f;
                        a.Run(w); b.Run(w); c.Run(w);
                        return Drive(a.Low * 3.4f + b.Low * 0.9f + c.Band * (0.14f + 0.05f * Sin(6 * t)) + (Sin(74 * beat) * 1.5f + b.Band * 1.2f) * Exp(-beat * 32) + (Sin(66 * two) * 1.1f + b.Band * 0.8f) * Exp(-two * 36));
                    });
                case HushNoise.Rails: // the same from inside: two bogies over a joint every so often
                    a = new Filter(110, 0.8f); b = new Filter(420, 0.9f); c = new Filter(1900, 2.5f);
                    return HeistSynth.Round(4.8f, 0.75f, t =>
                    {
                        float w = hiss.Next(), k = t % 1.2f, v = 0;
                        a.Run(w); b.Run(w); c.Run(w);
                        foreach (float s in new[] { 0f, 0.13f, 0.52f, 0.65f }) { float d = k - s; if (d > 0) v += (Sin(82 * d) * 1.3f + b.Band * 1.4f) * Exp(-d * 30); }
                        return Drive(a.Low * 2.4f + b.Low * 0.34f + c.Band * 0.05f * (1 + Sin(0.625f * t)) + v * 0.8f + Sin(98 * t + 0.02f * Sin(5 * t)) * 0.09f);
                    });
                case HushNoise.Heart: return HeistSynth.Round(0.9f, 0.9f, t => { float k = (t - 0.27f + 0.9f) % 0.9f, m = (t - 0.52f + 0.9f) % 0.9f; return Drive(Sin(46 * k + 0.5f * (1 - Exp(-k * 30))) * Exp(-k * 16) * 1.8f + Sin(52 * m) * Exp(-m * 20) * 1.1f); });
                case HushNoise.Grind: // edge on edge
                    a = new Filter(3600, 5); b = new Filter(5900, 6);
                    return HeistSynth.Round(1.5f, 0.6f, t => { p += (hiss.Next() - p) * 0.004f; float w = hiss.Next() * (0.4f + 14 * Math.Abs(p)); a.Run(w); b.Run(w); return a.Band + b.Band * 0.7f; });

                // ---- The pistol
                case HushNoise.Pfft1: return Pfft(0.9f, 150, 11);
                case HushNoise.Pfft2: return Pfft(0.9f, 172, 12);
                case HushNoise.Shell: // the case, dancing on tiles
                    return HeistSynth.One(0.7f, 0.5f, t => { float v = 0, s = 0; for (int i = 0; i < 5; i++) { float d = t - s; if (d > 0) v += (Sin(5200 * d) + Sin(7450 * d) * 0.6f + Sin(3900 * d) * 0.4f) * Exp(-d * 60) * (1 - i * 0.19f); s += 0.19f - i * 0.035f; } return v; });
                case HushNoise.Dry: a = new Filter(3000, 1.5f); return HeistSynth.One(0.10f, 0.6f, t => { a.Run(hiss.Next()); return (a.Band + Sin(1700 * t) * 0.4f) * Exp(-t * 110); });
                case HushNoise.MagOut: a = new Filter(1900, 1.4f); return HeistSynth.One(0.26f, 0.7f, t => { a.Run(hiss.Next()); float d = Math.Max(0, t - 0.09f); return a.Band * (Exp(-t * 90) + (t > 0.09f ? Exp(-d * 26) * 0.4f : 0)) + Sin(820 * t) * Exp(-t * 60) * 0.4f; });
                case HushNoise.MagIn: a = new Filter(1500, 1.3f); return HeistSynth.One(0.42f, 0.8f, t => { a.Run(hiss.Next()); float d = t - 0.20f, e = t - 0.27f; return Sin(260 * t) * Exp(-t * 50) + a.Band * Exp(-t * 70) * 1.4f + (d > 0 ? (a.Band + Sin(2100 * d) * 0.4f) * Exp(-d * 120) : 0) + (e > 0 ? (a.Band * 1.2f + Sin(1700 * e) * 0.5f) * Exp(-e * 90) : 0); });
                case HushNoise.Flesh1: return Thud(0.32f, 0.95f, 92, 1.5f, 1300, 21);
                case HushNoise.Flesh2: return Thud(0.32f, 0.95f, 80, 1.8f, 1700, 22);
                case HushNoise.Lining: a = new Filter(1100, 2); return HeistSynth.One(0.36f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin(130 * t) * Exp(-t * 26) * 1.2f + a.Band * Exp(-t * 60) * 1.3f + (Sin(1240 * t) + Sin(1910 * t) * 0.6f) * Exp(-t * 22) * 0.22f); });
                case HushNoise.Tile1: case HushNoise.Tile2: // a bullet in a wall of tiles
                {
                    float up = noise == HushNoise.Tile1 ? 1 : 1.18f; float e = 0;
                    a = new Filter(3900 * up, 1.6f); b = new Filter(1300 * up, 1.2f);
                    return HeistSynth.One(0.55f, 0.8f, t => { float w = hiss.Next(); if (t > 0.05f && hiss.Next() > 0.9975f) e = Exp(-t * 5); e *= 0.985f; a.Run(w); b.Run(w); return b.Band * Exp(-t * 55) * 2 + a.Band * (Exp(-t * 40) + e * 0.6f) + Sin(2300 * up * t) * Exp(-t * 60) * 0.5f; });
                }
                case HushNoise.LampOut: case HushNoise.WindowOut:
                {
                    bool lamp = noise == HushNoise.LampOut; float e = 0, z = 0; var luck = new System.Random(n);
                    float[] hz = new float[14], when = new float[14];
                    for (int i = 0; i < 14; i++) { hz[i] = 2300 + 5200 * (float)luck.NextDouble(); when[i] = 0.02f + 0.75f * (float)Math.Pow(luck.NextDouble(), 1.7); }
                    a = new Filter(5200, 0.9f); b = new Filter(lamp ? 900 : 420, 0.9f); c = new Filter(2600, 3);
                    return HeistSynth.One(1.3f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        for (int i = 0; i < 14; i++) { float d = t - when[i]; if (d > 0 && d < 0.3f) v += Sin(hz[i] * d) * Exp(-d * 34) * 0.4f; }
                        if (lamp && hiss.Next() > 0.9992f && t < 0.8f) e = 1;
                        e *= 0.9988f; z += 100f / Synth.Rate; c.Run(w * e * (HeistSynth.Saw(z) > 0 ? 1 : 0.2f));
                        return a.High * Exp(-t * 13) * 1.1f + b.Low * Exp(-t * 26) * 2 + v + c.Band * 0.8f;
                    });
                }

                // ---- People
                case HushNoise.Gasp1: return Voice(0.55f, 0.5f, 300, 360, 640, 0.75f, 31);
                case HushNoise.Gasp2: return Voice(0.5f, 0.5f, 190, 170, 560, 0.7f, 32);
                case HushNoise.Scream: return Voice(1.15f, 0.7f, 760, 560, 1050, 0.2f, 33);
                case HushNoise.Step1: case HushNoise.Step2: case HushNoise.Step3: // a leather sole on tiles
                {
                    float up = 1 + 0.12f * (n - (int)HushNoise.Step1);
                    a = new Filter(1500 * up, 1.4f); b = new Filter(3800, 1.2f);
                    return HeistSynth.One(0.2f, 0.6f, t => { float w = hiss.Next(), late = t - 0.045f; a.Run(w); b.Run(w); return Sin(150 * up * t) * Exp(-t * 60) * 0.8f + a.Band * Exp(-t * 85) * 1.3f + (late > 0 ? (a.Band * 0.5f + b.Band * 0.4f) * Exp(-late * 80) : 0); });
                }
                case HushNoise.Whistle: a = new Filter(3000, 4); return HeistSynth.One(0.95f, 0.6f, t => { float w = t % 0.5f, on = (t < 0.22f || t > 0.32f) ? 1 : 0; p += (2850 + 130 * (Sin(34 * t) > 0 ? 1 : -1)) / Synth.Rate; a.Run(hiss.Next()); return (Sin(p) * 0.8f + a.Band * 0.3f) * on * Clamp01(w * 60) * Clamp01((0.95f - t) * 14); });
                case HushNoise.Grunt1: return Voice(0.26f, 0.7f, 168, 110, 520, 0.4f, 34);
                case HushNoise.Grunt2: return Voice(0.32f, 0.7f, 142, 92, 600, 0.4f, 35);
                case HushNoise.Fall: a = new Filter(700, 0.9f); return HeistSynth.One(1.0f, 0.95f, t => { a.Run(hiss.Next()); float d = t - 0.42f; return Drive(Sin(84 * t) * Exp(-t * 20) * 1.1f + a.Low * Exp(-t * 18) + (d > 0 ? Sin(62 * d) * Exp(-d * 13) * 1.9f + a.Low * Exp(-d * 15) * 1.6f : 0)); });
                case HushNoise.Cloth: a = new Filter(1700, 0.9f); return HeistSynth.One(0.34f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Bump(t / 0.34f), 1.4) * (0.7f + 0.3f * Sin(23 * t)); });

                // ---- The station
                case HushNoise.Chime: // before every announcement
                    return HeistSynth.One(2.6f, 0.6f, t => { float v = 0; int[] tune = { 76, 72, 67 }; for (int i = 0; i < 3; i++) { float d = t - i * 0.42f, hz = HeistSynth.Hz(tune[i]); if (d > 0) v += (Sin(hz * d) + Sin(hz * 2.01f * d) * 0.3f * Exp(-d * 5) + Sin(hz * 3.98f * d) * 0.12f * Exp(-d * 12)) * Exp(-d * 2.4f) * Clamp01(d * 300); } return Drive(v * 0.6f); });
                case HushNoise.Doors: // three pips, and then they slide
                    a = new Filter(620, 0.9f); b = new Filter(2100, 1.4f);
                    return HeistSynth.One(1.7f, 0.75f, t => { float w = hiss.Next(), v = 0; a.Run(w); b.Run(w); if (t < 0.6f && t % 0.2f < 0.12f) v = Sin(1180 * t) * 0.5f; float d = t - 0.62f; if (d > 0) v += (a.Band * 0.9f + b.Band * 0.25f) * Clamp01(d * 9) * Clamp01((0.85f - d) * 9); float e = t - 1.44f; if (e > 0) v += Drive(Sin(90 * e) * 2 + a.Band * 2) * Exp(-e * 22); return v; });
                case HushNoise.Brakes: // a long, thin complaint
                    a = new Filter(2500, 9); b = new Filter(300, 0.9f);
                    return HeistSynth.One(4.2f, 0.7f, t => { float k = t / 4.2f, w = hiss.Next(); p += (2750 - 500 * k + 22 * Sin(9 * t)) / Synth.Rate; q += (1830 - 420 * k) / Synth.Rate; a.Run(w); b.Run(w); return (Sin(p) * 0.35f + Sin(q) * 0.22f + a.Band * 0.8f) * (float)Math.Pow(Bump(k), 0.8) + b.Low * 1.5f * (1 - k) + (t > 3.7f ? b.Band * Exp(-(t - 3.7f) * 8) * 1.4f : 0); });
                case HushNoise.Stare: // heads turn: the violins notice it too
                    a = new Filter(2600, 1.2f);
                    return HeistSynth.One(1.0f, 0.6f, t => { float v = 0; foreach (int m in new[] { 83, 84, 89, 90 }) v += HeistSynth.Saw(HeistSynth.Hz(m) * t * (1 + 0.004f * Sin(6.5f * t + m))); a.Run(v); return a.Low * 0.3f * Clamp01(t * 50) * Exp(-t * 3.4f) * (0.7f + 0.3f * Sin(13 * t)); });
                case HushNoise.Relief: return HeistSynth.One(1.1f, 0.5f, t => { float v = 0; int[] tune = { 67, 74 }; for (int i = 0; i < 2; i++) { float d = t - i * 0.12f, hz = HeistSynth.Hz(tune[i]); if (d > 0) v += Sin(hz * d) * Exp(-d * 5) * Clamp01(d * 90); } return v; });

                // ---- Knives
                case HushNoise.Draw: a = new Filter(5200, 4); return HeistSynth.One(0.6f, 0.7f, t => { if (((int)(t * Synth.Rate) & 31) == 0) a.Tune(3200 + 5200 * Clamp01(t * 3.4f), 4); a.Run(hiss.Next()); float d = Math.Max(0, t - 0.25f); return a.Band * Clamp01(t * 14) * (t < 0.27f ? 1 : Exp(-d * 24)) + (t > 0.25f ? (Sin(4100 * d) + Sin(6350 * d) * 0.6f) * Exp(-d * 9) * 0.3f : 0); });
                case HushNoise.Swish1: return Air(0.22f, 0.7f, 900, 3600, 41);
                case HushNoise.Swish2: return Air(0.24f, 0.7f, 800, 3000, 42);
                case HushNoise.Thrust: return Air(0.30f, 0.75f, 500, 2100, 43);
                case HushNoise.Cut1: case HushNoise.Cut2: { float up = noise == HushNoise.Cut1 ? 1 : 0.86f; a = new Filter(2400 * up, 1.2f); b = new Filter(500 * up, 1); return HeistSynth.One(0.30f, 0.85f, t => { float w = hiss.Next(); if (((int)(t * Synth.Rate) & 31) == 0) a.Tune((2900 - 4200 * t) * up + 400, 1.2f); a.Run(w); b.Run(w); return a.Band * Exp(-t * 17) * Clamp01(t * 200) * 1.2f + b.Band * Exp(-t * 26) + Sin(120 * t) * Exp(-t * 32) * 0.7f; }); }
                case HushNoise.Stab: a = new Filter(1500, 1); b = new Filter(330, 0.9f); return HeistSynth.One(0.42f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(76 * t + 0.7f * (1 - Exp(-t * 30))) * Exp(-t * 15) * 1.8f + b.Low * Exp(-t * 20) * 1.6f + a.Band * Exp(-t * 30) * 1.2f); });
                case HushNoise.Clang1: return Steel(0.55f, 0.75f, 1480, 15, 1.4f, 51);
                case HushNoise.Clang2: return Steel(0.55f, 0.75f, 1730, 17, 1.4f, 52);
                case HushNoise.Parry: return Steel(1.3f, 0.85f, 2090, 5, 1.8f, 53);
                case HushNoise.PowerDown: a = new Filter(1900, 1); return HeistSynth.One(0.8f, 0.7f, t => { p += (110 * Exp(-t * 3.6f) + 8) / Synth.Rate; a.Run(HeistSynth.Saw(p) + hiss.Next() * 0.2f); return a.Low * Exp(-t * 3) + (t < 0.03f ? hiss.Next() * 0.8f : 0); });
                case HushNoise.PowerUp: a = new Filter(2300, 2); return HeistSynth.One(0.6f, 0.45f, t => { a.Run(hiss.Next()); float k = t % 0.11f; return (a.Band * Exp(-k * 90) + Sin(100 * t) * 0.3f) * Exp(-t * 4); });

                // ---- And after
                case HushNoise.Won: case HushNoise.Lost:
                {
                    bool won = noise == HushNoise.Won;
                    int[] tune = won ? new[] { 45, 57, 64, 68, 71, 76 } : new[] { 41, 53, 56, 60, 59 };
                    a = new Filter(2600, 0.8f);
                    return HeistSynth.One(3.4f, 0.75f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float d = t - i * (won ? 0.07f : 0.11f), hz = HeistSynth.Hz(tune[i]); if (d > 0) v += (Sin(hz * d + 0.45f * Sin(hz * 1.003f * d) * Exp(-d * 3)) + Sin(hz * 2 * d) * 0.2f * Exp(-d * 4)) * Exp(-d * 1.4f) * Clamp01(d * 200) * (i == 0 ? 1.5f : 0.8f); }
                        a.Run(v);
                        return Drive(a.Low * 0.6f);
                    });
                }
                default: a = new Filter(2100, 4); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(1250 * t) * 0.7f + a.Band) * Exp(-t * 80); });
            }
        }
    }

    /// <summary>
    /// Three layers of one slow piece in A minor, 92 to the minute: a walking bass with brushes for strolling through a crowd,
    /// strings and a clock on top of it when it gets hot, and drums with the bass in a hurry for the knives.
    /// </summary>
    sealed class HushMusic
    {
        const int Rate = 32000, Step = 5217, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 33, 33, 29, 29, 26, 26, 28, 28 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public HushMusic(int layer)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar, root = Roots[bar];
                if (layer == 0) Prowl(at, bar, root); else if (layer == 1) Nerves(at, bar, root); else Blades(at, bar, root);
            }
            foreach (var one in new[] { (2711, 0.44f), (4001, 0.38f), (6299, 0.31f), (9137, 0.24f), (13001, 0.17f), (17393, 0.11f) })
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
        static int Late(int s) => s * Step + (s % 2 == 1 ? Step / 4 : 0);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>A double bass, plucked.</summary>
        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 6, 1.1f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, p = hz * t * (1 + 0.006f * Exp(-t * 14));
                if ((i & 31) == 0) f.Tune(hz * (2.4f + 7 * Exp(-t * 9)), 1.1f, Rate);
                f.Run(HeistSynth.Saw(p) * 0.6f + Synth.Sin(p) + noise.Next() * Exp(-t * 130) * 0.8f);
                Put(at + i, f.Low * Math.Min(1, i / 60f) * Exp(-t * 2.2f) * Math.Min(1, (length - i) / 900f) * loud, 0.5f, 0.06f);
            }
        }

        void Brush(int at, float loud, float pan, float seconds)
        {
            var f = new Filter(5200, 0.8f, Rate); int n = (int)(Rate * seconds);
            for (int i = 0; i < n; i++) { float k = (float)i / n; f.Run(noise.Next()); Put(at + i, (f.High * 0.7f + f.Band * 0.3f) * (float)Math.Pow(Math.Sin(Math.PI * Math.Sqrt(k)), 2) * loud, pan, 0.25f); }
        }

        void Kick(int at, float loud) { for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(47 * t + 1.6f * (1 - Exp(-t * 30))) * 2.2f) * Exp(-t * 11) * loud, 0.5f, 0.05f); } }

        void Snap(int at, float loud, float pan)
        {
            var f = new Filter(2300, 1.2f, Rate);
            for (int i = 0; i < Rate / 6; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * 1.4f * Exp(-t * 34) + Synth.Sin(196 * t) * Exp(-t * 40) * 0.6f) * loud, pan, 0.4f); }
        }

        /// <summary>An electric piano a long way off.</summary>
        void Piano(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate * 2; i++) { float t = (float)i / Rate; Put(at + i, Synth.Sin(hz * t + 0.32f * Synth.Sin(hz * 14 * t) * Exp(-t * 22) * 0.2f + 0.12f * Synth.Sin(hz * t) * Exp(-t * 3)) * Exp(-t * 2.1f) * Math.Min(1, i / 80f) * Math.Min(1, (Rate * 2 - i) / 4000f) * loud * (1 + 0.2f * Synth.Sin(4.6f * t)), pan, 0.7f); }
        }

        void Strings(int at, int note, int length, float loud, float pan, float shiver)
        {
            float hz = HeistSynth.Hz(note), p = 0, q = 0;
            var f = new Filter(2600, 0.8f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length;
                p += hz * (1 + 0.004f * Synth.Sin(5.7f * t)) / Rate; q += hz * 1.006f / Rate;
                f.Run(HeistSynth.Saw(p) + HeistSynth.Saw(q));
                float e = Math.Min(1, i / (Rate * 0.25f)) * Math.Min(1, (length - i) / (Rate * 0.2f));
                Put(at + i, f.Low * e * (0.6f + 0.4f * k) * (1 - shiver * 0.5f * (1 + Synth.Sin(t * Rate / (Step * 1f)))) * loud, pan, 0.6f);
            }
        }

        void Prowl(int at, int bar, int root)
        {
            // Two notes and a long wait: somebody who isn't in a hurry, or would like it to look that way.
            Bass(at, root, Step * 5, 0.75f); Bass(at + Late(6), root + 7, Step * 2, 0.5f); Bass(at + Late(10), root + 12, Step * 3, 0.55f);
            if (bar % 2 == 1) { Bass(at + Late(13), root + 10, Step, 0.4f); Bass(at + Late(14), root + 11, Step * 2, 0.45f); }
            for (int s = 0; s < 16; s += 2) Brush(at + s * Step, s % 8 == 4 ? 0.26f : 0.10f, 0.62f, s % 8 == 4 ? 0.22f : 0.12f);
            Snap(at + 4 * Step, 0.10f, 0.4f); Snap(at + 12 * Step, 0.12f, 0.4f);
            if (bar % 2 == 0) { Piano(at + Late(3), root + 39, 0.11f, 0.3f); Piano(at + Late(3), root + 43, 0.09f, 0.36f); Piano(at + Late(9), root + 46, 0.08f, 0.7f); }
            else if (bar % 4 == 3) { Piano(at + Late(2), root + 48, 0.09f, 0.7f); Piano(at + Late(5), root + 46, 0.08f, 0.62f); Piano(at + Late(8), root + 43, 0.08f, 0.5f); }
        }

        void Nerves(int at, int bar, int root)
        {
            int third = root == 29 || root == 28 ? 4 : 3;
            Strings(at, root + 36, Bar, 0.10f, 0.3f, 1f); Strings(at, root + 36 + third, Bar, 0.09f, 0.7f, 1f); Strings(at, root + 47, Bar, 0.05f, 0.5f, 1f);
            for (int s = 0; s < 16; s++)
            {
                var f = new Filter(s % 4 == 0 ? 3000 : 4200, 5f, Rate);
                for (int i = 0; i < Rate / 20; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + s * Step + i, f.Band * Exp(-t * 130) * (s % 4 == 0 ? 0.6f : 0.3f), s % 2 == 0 ? 0.35f : 0.65f, 0.3f); }
            }
            Kick(at, 0.55f); Kick(at + 3 * Step, 0.35f); Kick(at + 8 * Step, 0.5f); Kick(at + 11 * Step, 0.35f);
        }

        void Blades(int at, int bar, int root)
        {
            // Twice as many notes to the bar.
            for (int s = 0; s < 16; s++) Bass(at + s * Step, root + (s % 4 == 3 ? 12 : s % 8 == 6 ? 10 : 0), Step, s % 4 == 0 ? 0.6f : 0.42f);
            foreach (int s in new[] { 0, 5, 8, 10 }) Kick(at + s * Step, 0.85f);
            foreach (int s in new[] { 2, 6, 10, 14 }) Snap(at + s * Step, 0.42f, 0.46f);
            if (bar % 4 == 3) for (int s = 12; s < 16; s++) Snap(at + s * Step + Step / 2, 0.2f + 0.06f * (s - 12), 0.6f);
            for (int s = 0; s < 32; s++) { var f = new Filter(8200, 0.9f, Rate); for (int i = 0; i < Rate / 26; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + s * Step / 2 + i, f.High * Exp(-t * 110) * (s % 4 == 2 ? 0.22f : 0.10f), 0.6f, 0.1f); } }
            int third = root == 29 || root == 28 ? 4 : 3;
            foreach (int s in new[] { 0, 3, 6 }) { Strings(at + s * Step, root + 36, Step * 2, 0.10f, 0.3f, 0f); Strings(at + s * Step, root + 36 + third, Step * 2, 0.09f, 0.7f, 0f); }
            if (bar % 2 == 1) { Strings(at + 8 * Step, root + 46, Step * 8, 0.09f, 0.4f, 0f); Strings(at + 8 * Step, root + 47, Step * 8, 0.08f, 0.6f, 0f); }
        }
    }
}
