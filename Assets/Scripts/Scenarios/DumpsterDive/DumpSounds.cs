using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Dump
{
    /// <summary>What a rubbish tip can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum DumpNoise
    {
        Stroll, Scramble, // the music
        Rustle, Fire, Flies, Town, // loops
        Step1, Step2, Step3, Grab1, Grab2, Throw, Whiff, Punch1, Punch2, Hit1, Hit2, Oof1, Oof2, Crash, Splash, Slip, Hold, Loose,
        Soft, Tin1, Tin2, Glass, Card, Wood, Bounce, Clang, Squeak, Crackle,
        Button, Buzzer, Whoosh, Score, Win, Found, Bell, Tick, Gull1, Gull2, Horn,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class DumpSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)DumpNoise.Count];
        static readonly Queue<KeyValuePair<DumpNoise, Samples>> made = new Queue<KeyValuePair<DumpNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(DumpNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)DumpNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Dumpster Dive sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)DumpNoise.Count) return;
                Samples samples = null;
                try { samples = DumpSynth.Make((DumpNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<DumpNoise, Samples>((DumpNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<DumpNoise, Samples> one;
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
    public static class DumpSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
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

        /// <summary>Rubbish being moved: plastic and paper, crackling at random.</summary>
        static Samples Shuffle(float seconds, float loud, int seed, float busy)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(2600, 1.1f), b = new Filter(5200, 1.4f), c = new Filter(700, 0.9f);
            float e = 0, f = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float w = hiss.Next(), k = t / seconds, whole = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.6)), 0.8);
                if (hiss.Next() > 1 - 0.0016f * busy) e = 1;
                if (hiss.Next() > 1 - 0.0010f * busy) f = 1;
                e *= 0.9965f; f *= 0.9988f;
                a.Run(w * (0.15f + e)); b.Run(w * e); c.Run(w * (0.3f + f));
                return (a.Band + b.Band * 0.8f + c.Band * 0.9f) * whole;
            });
        }

        /// <summary>Somebody who has the wind knocked out of them.</summary>
        static Samples Voice(float seconds, float loud, float from, float to, float vowel, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(vowel, 5), b = new Filter(vowel * 1.9f, 6), c = new Filter(2600, 3);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += (from + (to - from) * k) / Synth.Rate;
                float v = HeistSynth.Saw(p) * 0.8f + hiss.Next() * (0.35f + 0.5f * k);
                a.Run(v); b.Run(v); c.Run(v);
                return (a.Band * 1.2f + b.Band * 0.7f + c.Band * 0.2f) * Clamp01(t * 40) * (float)Math.Pow(1 - k, 1.3);
            });
        }

        public static Samples Make(DumpNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(1301 + n * 31);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case DumpNoise.Stroll: case DumpNoise.Scramble: return new DumpMusic(noise == DumpNoise.Scramble).Made;

                // ---- Loops
                case DumpNoise.Rustle: // legs in deep rubbish
                {
                    a = new Filter(2400, 1f); b = new Filter(5000, 1.3f); c = new Filter(520, 0.9f);
                    float e = 0, f = 0;
                    return HeistSynth.Round(5f, 0.6f, t =>
                    {
                        float w = hiss.Next();
                        if (hiss.Next() > 0.9962f) e = 0.5f + 0.5f * hiss.Next();
                        if (hiss.Next() > 0.9990f) f = 1;
                        e *= 0.9958f; f *= 0.9990f;
                        a.Run(w * (0.12f + e)); b.Run(w * e); c.Run(w * (0.25f + f));
                        return a.Band + b.Band * 0.8f + c.Band;
                    });
                }
                case DumpNoise.Fire: // the draught of the furnace
                    a = new Filter(130, 0.8f); b = new Filter(420, 1f); c = new Filter(3000, 1.2f);
                    return HeistSynth.Round(4f, 0.8f, t =>
                    {
                        float w = hiss.Next();
                        if (hiss.Next() > 0.9994f) q = 1;
                        q *= 0.995f;
                        p += (hiss.Next() - p) * 0.0015f;
                        a.Run(w); b.Run(w); c.Run(w);
                        return Drive(a.Low * (2.4f + p * 18) + b.Band * (0.5f + p * 9)) + c.Band * q * 0.9f;
                    });
                case DumpNoise.Flies: // three of them, never quite together
                {
                    var at = new float[3];
                    a = new Filter(1500, 0.8f);
                    return HeistSynth.Round(6f, 0.5f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 3; i++)
                        {
                            float near = 0.5f + 0.5f * Sin(t * (i + 1) / 3f + i * 0.31f);
                            at[i] += (176 + i * 21 + 26 * Sin(t * (2 + i) / 3f + i * 0.4f) + 9 * Sin(t * 4f + i)) / Synth.Rate;
                            v += (HeistSynth.Saw(at[i]) * 0.6f + Sin(at[i] * 2) * 0.4f) * near * near;
                        }
                        a.Run(v);
                        return a.Low * 0.5f + a.Band * 0.4f;
                    });
                }
                case DumpNoise.Town: // wind over the edge and a road far away
                    a = new Filter(240, 0.8f); b = new Filter(900, 1.6f);
                    return HeistSynth.Round(8f, 0.5f, t => { float w = hiss.Next(), g = 0.6f + 0.3f * Sin(t / 8f) + 0.2f * Sin(t / 2.667f + 0.2f); a.Run(w); b.Run(w); return a.Low * g + b.Band * 0.12f * g * g; });

                // ---- Legs and hands
                case DumpNoise.Step1: case DumpNoise.Step2: case DumpNoise.Step3: // a boot in packed muck
                {
                    float hz = 74 + 9 * (n - (int)DumpNoise.Step1);
                    a = new Filter(1700 + 400 * (n - (int)DumpNoise.Step1), 1.1f); b = new Filter(420, 0.9f);
                    return HeistSynth.One(0.26f, 0.6f, t => { float w = hiss.Next(), late = Math.Max(0, t - 0.05f); a.Run(w * (hiss.Next() > 0.2f ? 1 : 0.2f)); b.Run(w); return Sin(hz * t) * Exp(-t * 34) + b.Band * Exp(-t * 26) * 1.2f + a.Band * Exp(-late * 28) * 0.45f; });
                }
                case DumpNoise.Grab1: case DumpNoise.Grab2: return Shuffle(0.42f, 0.7f, 31 + n, 2.6f);
                case DumpNoise.Throw: case DumpNoise.Whiff:
                {
                    float big = noise == DumpNoise.Throw ? 1f : 0.62f;
                    a = new Filter(600, 1.6f);
                    return HeistSynth.One(0.34f * big, 0.7f, t => { float k = t / (0.34f * big); a.Tune(420 + 1500 * (float)Math.Sin(Math.PI * k) / big, 1.6f); a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Math.Sin(Math.PI * k), 1.6); });
                }
                case DumpNoise.Punch1: return Thud(0.24f, 0.95f, 105, 2.4f, 1500, 5);
                case DumpNoise.Punch2: return Thud(0.24f, 0.95f, 92, 2.0f, 2100, 6);
                case DumpNoise.Hit1: return Thud(0.4f, 1f, 70, 2.2f, 1100, 7);
                case DumpNoise.Hit2: return Thud(0.4f, 1f, 82, 2.6f, 1500, 8);
                case DumpNoise.Oof1: return Voice(0.30f, 0.7f, 176, 104, 560, 9);
                case DumpNoise.Oof2: return Voice(0.36f, 0.7f, 148, 88, 640, 10);
                case DumpNoise.Slip: // up, and then a long way down
                    a = new Filter(3000, 0.8f);
                    return HeistSynth.One(0.75f, 0.6f, t => { float k = t / 0.75f; p += (k < 0.22f ? 520 + 3400 * k : 1270 - 1150 * (k - 0.22f) / 0.78f) / Synth.Rate; a.Run(hiss.Next()); return (Sin(p + 0.006f * Sin(6 * t)) * 0.8f + a.Band * 0.05f) * Clamp01(t * 60) * Clamp01((1 - k) * 6); });
                case DumpNoise.Hold: // a fistful of somebody's overalls
                    a = new Filter(900, 1.1f); b = new Filter(2400, 1.4f);
                    return HeistSynth.One(0.28f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w * (0.6f + 0.4f * Sin(95 * t))); return Sin(120 * t) * Exp(-t * 30) + a.Band * Exp(-t * 14) + b.Band * Exp(-t * 18) * 0.8f; });
                case DumpNoise.Loose: // and it tears out of it
                    a = new Filter(2000, 1.2f);
                    return HeistSynth.One(0.34f, 0.75f, t => { p += (80 + 260 * t) / Synth.Rate; a.Tune(1500 + 5200 * t, 1.2f); a.Run(hiss.Next()); return a.Band * (0.35f + 0.65f * (p % 1f)) * Clamp01(t * 60) * Clamp01((0.34f - t) * 9); });

                // ---- Rubbish landing
                case DumpNoise.Crash: case DumpNoise.Splash: // a whole person coming down in it
                {
                    bool deep = noise == DumpNoise.Splash;
                    float seconds = deep ? 1.7f : 1.0f, e = 0;
                    a = new Filter(1900, 0.9f); b = new Filter(260, 0.8f); c = new Filter(4600, 1.3f);
                    return HeistSynth.One(seconds, 1f, t =>
                    {
                        float w = hiss.Next();
                        if (hiss.Next() > 1 - 0.02f * Exp(-t * 3)) e = 1;
                        e *= 0.996f;
                        a.Run(w * (Exp(-t * 12) * 1.6f + e * 0.8f)); b.Run(w); c.Run(w * e);
                        float tins = Sin(610 * t) * Exp(-Math.Max(0, t - 0.12f) * 24) * (t > 0.12f ? 0.24f : 0) + Sin(940 * t) * Exp(-Math.Max(0, t - 0.31f) * 20) * (t > 0.31f ? 0.2f : 0) + (deep && t > 0.62f ? Sin(1330 * t) * Exp(-(t - 0.62f) * 16) * 0.16f : 0);
                        return Drive(a.Band + b.Low * Exp(-t * 8) * 2.4f + Sin(56 * t) * Exp(-t * 9) * 1.4f + c.Band * 0.7f + tins) * Clamp01((seconds - t) * 5);
                    });
                }
                case DumpNoise.Soft: a = new Filter(2300, 1f); return HeistSynth.One(0.34f, 0.8f, t => { float w = hiss.Next(); a.Run(w * (hiss.Next() > 0.3f ? 1 : 0)); return Sin(62 * t) * Exp(-t * 26) * 1.2f + a.Band * Exp(-t * 15) * 0.8f; });
                case DumpNoise.Tin1: return Struck(0.40f, 0.7f, 640, 16, 1.2f, 11);
                case DumpNoise.Tin2: return Struck(0.34f, 0.7f, 890, 20, 1.4f, 12);
                case DumpNoise.Clang: return Struck(0.9f, 0.9f, 212, 7, 1.8f, 13); // tellies, toasters and pans
                case DumpNoise.Glass: return Struck(0.32f, 0.6f, 1900, 22, 0.6f, 14);
                case DumpNoise.Card: return Thud(0.28f, 0.8f, 150, 1.6f, 900, 15);
                case DumpNoise.Wood: return Thud(0.30f, 0.85f, 240, 1.8f, 1700, 16);
                case DumpNoise.Bounce: return HeistSynth.One(0.34f, 0.8f, t => Drive(Sin(118 * t + 1.1f * (1 - Exp(-t * 18))) * Exp(-t * 13) * 1.8f));
                case DumpNoise.Squeak: // the duck
                    a = new Filter(2600, 3);
                    return HeistSynth.One(0.30f, 0.6f, t => { float k = t / 0.30f; p += (k < 0.45f ? 760 + 900 * k : 1165 - 700 * (k - 0.45f)) / Synth.Rate; a.Run(HeistSynth.Saw(p) + hiss.Next() * 0.3f); return a.Band * Clamp01(t * 50) * Clamp01((1 - k) * 5); });
                case DumpNoise.Crackle: return Shuffle(0.55f, 0.5f, 17, 1.6f);

                // ---- The incinerator
                case DumpNoise.Button: a = new Filter(1300, 1.6f); return HeistSynth.One(0.30f, 0.9f, t => { a.Run(hiss.Next()); float k = Math.Max(0, t - 0.09f); return Sin(150 * t) * Exp(-t * 40) + a.Band * (Exp(-t * 90) + (t > 0.09f ? Exp(-k * 70) * 0.8f : 0)) * 1.5f + (t > 0.09f ? Sin(98 * k) * Exp(-k * 26) : 0); });
                case DumpNoise.Buzzer: a = new Filter(900, 0.8f); return HeistSynth.One(0.42f, 0.6f, t => { a.Run(HeistSynth.Saw(118 * t) + HeistSynth.Saw(124.5f * t)); return a.Low * 0.7f * Clamp01(t * 80) * Clamp01((0.42f - t) * 30) * (t > 0.17f && t < 0.22f ? 0.1f : 1); });
                case DumpNoise.Whoosh: // the fire takes it
                    a = new Filter(300, 0.8f); b = new Filter(80, 0.9f);
                    return HeistSynth.One(1.6f, 1f, t => { float w = hiss.Next(), e = Clamp01(t * 7) * Exp(-Math.Max(0, t - 0.25f) * 2.8f); if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(200 + 1700 * e, 0.8f); a.Run(w); b.Run(w); return Drive(a.Low * e * 2.2f + b.Low * e * 3.5f); });
                case DumpNoise.Score: case DumpNoise.Win: case DumpNoise.Found:
                {
                    int[] tune = noise == DumpNoise.Score ? new[] { 67, 72, 76, 79 } : noise == DumpNoise.Win ? new[] { 60, 64, 67, 72, 67, 72, 76, 79, 84 } : new[] { 79, 84, 88 };
                    float gap = noise == DumpNoise.Win ? 0.115f : 0.075f, seconds = tune.Length * gap + 1f;
                    a = new Filter(3800, 0.8f);
                    return HeistSynth.One(seconds, 0.8f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++)
                        {
                            float k = t - i * gap, hz = HeistSynth.Hz(tune[i]);
                            if (k <= 0) continue;
                            // Bottles, struck.
                            v += (Sin(hz * k + 0.5f * Sin(hz * 2.01f * k) * Exp(-k * 9)) * Exp(-k * (i == tune.Length - 1 ? 3.2f : 7)) + Sin(hz * 2.76f * k) * Exp(-k * 20) * 0.35f) * Clamp01(k * 400);
                        }
                        a.Run(v);
                        return Drive(a.Low * 0.7f) * Clamp01((seconds - t) * 4);
                    });
                }
                case DumpNoise.Bell: return Struck(1.8f, 0.7f, 392, 2.4f, 0.4f, 18);
                case DumpNoise.Tick: a = new Filter(2100, 4); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(1250 * t) * 0.7f + a.Band) * Exp(-t * 80); });
                case DumpNoise.Gull1: case DumpNoise.Gull2:
                {
                    float up = noise == DumpNoise.Gull1 ? 1f : 0.86f;
                    a = new Filter(2300 * up, 2.2f);
                    return HeistSynth.One(1.5f, 0.5f, t =>
                    {
                        float k = t % 0.37f / 0.37f, e = t < 1.48f ? (float)Math.Pow(Math.Sin(Math.PI * k), 0.6) * (1 - t * 0.5f) : 0;
                        p += (900 + 520 * (float)Math.Sin(Math.PI * Math.Min(1, k * 1.5f)) - 260 * k) * up / Synth.Rate;
                        a.Run(HeistSynth.Saw(p) + hiss.Next() * 0.25f);
                        return a.Band * e;
                    });
                }
                default: // the dustcart backing up
                    return HeistSynth.One(0.42f, 0.5f, t => Drive(Sin(1020 * t) * 1.6f) * 0.6f * Clamp01(t * 200) * Clamp01((0.40f - t) * 100));
            }
        }
    }

    /// <summary>
    /// A loafing tune played on what lies about: an oil drum, tin lids, bottles and a rubber-band bass, with a wheezy horn. The second
    /// layer is the same thing in a hurry.
    /// </summary>
    sealed class DumpMusic
    {
        const int Rate = 32000, Step = 4364, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // sixteenths at 110 a minute
        static readonly int[] Roots = { 36, 36, 41, 36, 36, 34, 41, 43 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(78);
        public readonly Samples Made;

        public DumpMusic(bool hurry)
        {
            for (int bar = 0; bar < Bars; bar++) if (hurry) Fast(bar * Bar, bar, Roots[bar]); else Easy(bar * Bar, bar, Roots[bar]);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);
        /// <summary>The second sixteenth of every pair drags a little.</summary>
        static int Late(int s) => s * Step + (s % 2 == 1 ? Step / 5 : 0);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>A corrugated yard behind it all.</summary>
        void Echo()
        {
            foreach (var one in new[] { (2310, 0.42f), (3701, 0.34f), (5227, 0.28f), (7919, 0.2f), (11003, 0.13f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2 * 0.6f; mix[to + 1] += room[i * 2] * one.Item2 * 0.6f;
                }
        }

        void Barrel(int at, float loud)
        {
            var f = new Filter(420, 1.4f, Rate);
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (Synth.Drive(Synth.Sin(52 * t + 1.3f * (1 - Exp(-t * 32))) * 2f) * Exp(-t * 11) + f.Band * Exp(-t * 34) * 0.7f + Synth.Sin(171 * t) * Exp(-t * 16) * 0.22f) * loud, 0.5f, 0.12f); }
        }

        void Lid(int at, float loud, float pan)
        {
            var f = new Filter(3100, 1.1f, Rate);
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = (float)i / Rate;
                f.Run(noise.Next());
                Put(at + i, (f.Band * Exp(-t * 22) * 1.3f + (Synth.Sin(417 * t) + Synth.Sin(693 * t + 0.2f) * 0.8f + Synth.Sin(1181 * t) * 0.5f) * Exp(-t * 19) * 0.45f) * loud, pan, 0.35f);
            }
        }

        void Can(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 7; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t) + Synth.Sin(hz * 1.62f * t) * 0.6f + noise.Next() * Exp(-t * 200)) * Exp(-t * 42) * loud, pan, 0.3f); }
        }

        void Shaker(int at, float loud, float pan)
        {
            var f = new Filter(6900, 1f, Rate);
            for (int i = 0; i < Rate / 14; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * Exp(-t * 60) * Math.Min(1, i / 60f) * loud, pan, 0.1f); }
        }

        /// <summary>A rubber band over a box.</summary>
        void Band(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 8, 2.2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, bend = 1 + 0.05f * Exp(-t * 30);
                if ((i & 31) == 0) f.Tune(hz * (2.2f + 9 * Exp(-t * 11)), 2f, Rate);
                f.Run(HeistSynth.Saw(hz * bend * t) * 0.8f + Synth.Sin(hz * t));
                Put(at + i, f.Low * Math.Min(1, i / 90f) * Exp(-t * 3.4f) * Math.Min(1, (length - i) / 400f) * loud, 0.5f, 0.05f);
            }
        }

        /// <summary>A bottle, blown or struck.</summary>
        void Bottle(int at, int note, float loud, float pan, bool blown = false)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz, 14, Rate);
            int n = blown ? Step * 3 : Rate / 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                f.Run(noise.Next());
                Put(at + i, (blown ? (Synth.Sin(hz * t) * 0.7f + f.Band * 1.6f) * Math.Min(1, i / 900f) * Math.Min(1, (n - i) / 1200f) : (Synth.Sin(hz * t) + Synth.Sin(hz * 2.76f * t) * 0.3f * Exp(-t * 24)) * Exp(-t * 9)) * loud, pan, 0.45f);
            }
        }

        /// <summary>A horn with a dent in it.</summary>
        void Horn(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            Filter a = new Filter(900, 1.8f, Rate), b = new Filter(1900, 2.4f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, e = Math.Min(1, i / 500f) * Math.Min(1, (length - i) / 700f);
                p += hz * (1 - 0.05f * Exp(-t * 26) + 0.005f * Synth.Sin(5.5f * t) * Math.Min(1, t * 5)) / Rate;
                float v = HeistSynth.Saw(p) + 0.12f * noise.Next();
                if ((i & 63) == 0) a.Tune(500 + 1100 * e, 1.8f, Rate);
                a.Run(v); b.Run(v);
                Put(at + i, Synth.Drive(a.Low * 0.9f + b.Band * 0.6f) * e * loud, pan, 0.35f);
            }
        }

        // The tune, over two bars: a note above C for every eighth, -1 for none.
        static readonly int[] Tune = { 7, -1, 10, 7, -1, 5, 3, -1, 0, -1, 3, 5, -1, 3, -1, -1 }, Answer = { 7, -1, 10, 12, -1, 10, 7, -1, 5, 6, 7, -1, 3, -1, 0, -1 };

        void Easy(int at, int bar, int root)
        {
            Barrel(at, 0.9f); Barrel(at + Late(7), 0.55f); Barrel(at + Late(10), 0.8f);
            Lid(at + 4 * Step, 0.42f, 0.56f); Lid(at + 12 * Step, 0.46f, 0.44f);
            for (int s = 0; s < 16; s++) Shaker(at + Late(s), s % 4 == 2 ? 0.20f : 0.09f, 0.68f);
            foreach (int s in new[] { 3, 6, 11, 14 }) Can(at + Late(s), s % 2 == 0 ? 940 : 1260, 0.11f, 0.26f);
            foreach (var (s, up, much) in new[] { (0, 0, 1f), (3, 0, 0.6f), (6, 7, 0.75f), (8, 10, 0.7f), (10, 12, 0.85f), (13, 7, 0.6f), (14, 10, 0.7f) }) Band(at + Late(s), root + up, Step * 2, 0.5f * much);
            var line = bar / 2 % 2 == 0 ? Tune : Answer;
            for (int e = 0; e < 8; e++) { int n = line[bar % 2 * 8 + e]; if (n >= 0) Bottle(at + Late(e * 2), 72 + n, 0.20f, 0.34f + 0.04f * e); }
            if (bar % 4 == 3) { Bottle(at + 8 * Step, root + 24, 0.16f, 0.7f, true); Bottle(at + 12 * Step, root + 31, 0.16f, 0.6f, true); }
        }

        void Fast(int at, int bar, int root)
        {
            for (int s = 0; s < 16; s += 4) Barrel(at + s * Step, 0.7f);
            for (int s = 2; s < 16; s += 4) Lid(at + s * Step, 0.24f, 0.62f);
            for (int s = 0; s < 16; s++) Can(at + Late(s), s % 3 == 0 ? 1480 : 1120, s % 4 == 0 ? 0.13f : 0.07f, 0.3f + 0.4f * (s % 2));
            if (bar % 2 == 1) for (int s = 12; s < 16; s++) Barrel(at + Late(s), 0.3f + 0.1f * (s - 12));
            int third = root == 41 || root == 43 || root == 34 ? 4 : 3;
            foreach (int s in new[] { 0, 3, 6, 10 }) { Horn(at + Late(s), root + 24, Step + Step / 2, 0.17f, 0.36f); Horn(at + Late(s), root + 24 + third, Step + Step / 2, 0.13f, 0.5f); Horn(at + Late(s), root + 31, Step + Step / 2, 0.13f, 0.64f); }
            if (bar % 4 == 3) for (int s = 12; s < 16; s++) Horn(at + s * Step, root + 24 + (s - 12) * 2, Step, 0.18f, 0.5f);
        }
    }
}
