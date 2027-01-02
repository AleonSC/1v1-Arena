using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Chute
{
    /// <summary>What the drop can sound like.</summary>
    public enum ChuteNoise
    {
        Music, Plane, Wind, Flap, Field, // loops
        Grab, Got, Lost, Buckle, Undone, Lunge, Roll, Oof, Thump, Tug, Rip, Whoosh, Beep,
        Honk, Moo, Piano, Sofa, Bath, Boing,
        Open, Splat, Win,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class ChuteSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ChuteNoise.Count];
        static readonly Queue<KeyValuePair<ChuteNoise, Samples>> made = new Queue<KeyValuePair<ChuteNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ChuteNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)ChuteNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Golden Parachute sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)ChuteNoise.Count) return;
                Samples samples = null;
                try { samples = ChuteSynth.Make((ChuteNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ChuteNoise, Samples>((ChuteNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ChuteNoise, Samples> one;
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
    public static class ChuteSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Air moved aside: `from` to `to` is how high it hisses.</summary>
        static Samples Swish(float seconds, float loud, float from, float to, float low, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(from, 1.3f), b = new Filter(130, 0.9f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds, e = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.6)), 1.5), w = hiss.Next();
                a.Tune(from + (to - from) * k, 1.3f);
                a.Run(w); b.Run(w);
                return (a.Band + b.Low * low) * e;
            });
        }

        /// <summary>Plucked brass, one note after the other: cheerful, whatever happens.</summary>
        static Samples Notes(int[] tune, float gap, float tail, float loud)
        {
            float seconds = tune.Length * gap + tail;
            var a = new Filter(3000, 0.9f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < tune.Length; i++)
                {
                    float k = t - i * gap, hz = HeistSynth.Hz(tune[i]);
                    if (k <= 0) continue;
                    float e = Exp(-k * (i == tune.Length - 1 ? 2.6f : 7f)) * Clamp01(k * 300);
                    v += (HeistSynth.Saw(hz * k) * 0.45f + Sin(hz * k) * 0.6f + Sin(hz * 2 * k) * 0.25f * Exp(-k * 8)) * e;
                }
                a.Run(v);
                return Drive(a.Low * 0.7f) * Clamp01((seconds - t) * 4);
            });
        }

        /// <summary>A throat: a buzz from `from` to `to`, through two vowels.</summary>
        static Samples Throat(float seconds, float loud, Func<float, float> hz, float one, float two, float breath, float rough, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(one, 4), b = new Filter(two, 5), c = new Filter(2700, 3);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += hz(k) * (1 + rough * 0.12f * Sin(t * 71) + rough * 0.05f * hiss.Next()) / Synth.Rate;
                float v = HeistSynth.Saw(p) + hiss.Next() * breath;
                a.Run(v); b.Run(v); c.Run(v);
                return Drive(a.Band * 1.4f + b.Band * 0.9f + c.Band * 0.3f) * Clamp01(t * 45) * Clamp01((seconds - t) * 12);
            });
        }

        public static Samples Make(ChuteNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(4021 + n * 53);
            Filter a, b;
            float p = 0, q = 0;
            switch (noise)
            {
                case ChuteNoise.Music: return new ChuteMusic().Made;
                case ChuteNoise.Plane: // four propellers, not quite in step, and everything rattles
                    a = new Filter(240, 0.9f); b = new Filter(1500, 1.5f);
                    return HeistSynth.Round(4f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(68 * t) * 0.6f + Sin(68.5f * t) * 0.5f + Sin(136 * t + 0.2f) * 0.35f + Sin(205 * t) * 0.18f + a.Low * 1.1f + b.Band * 0.10f * (0.6f + 0.4f * Sin(17 * t))); });
                case ChuteNoise.Wind:
                    a = new Filter(520, 0.8f); b = new Filter(1900, 1.4f);
                    return HeistSynth.Round(6f, 0.7f, t => { float w = hiss.Next(), g = 0.75f + 0.17f * Sin(t / 6f * 7) + 0.10f * Sin(t / 6f * 19 + 0.3f); a.Run(w); b.Run(w); return a.Low * 1.1f * g + b.Band * 0.35f * g * g; });
                case ChuteNoise.Flap: // cloth and straps
                    a = new Filter(1300, 1f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(), e = (float)Math.Pow(0.5f + 0.5f * Sin(t * 13 + 0.35f * Sin(t * 3)), 5); a.Run(w); return a.Band * (0.2f + 1.6f * e) + Sin(88 * t) * e * 0.25f; });
                case ChuteNoise.Field: // a summer's day: larks, crickets, hardly any wind
                    a = new Filter(420, 0.8f);
                    return HeistSynth.Round(8f, 0.4f, t =>
                    {
                        a.Run(hiss.Next());
                        float lark = 0, bar = t % 2.0f;
                        if (bar < 1.1f) lark = Sin((3100 + 700 * Sin(bar * 9) + 260 * Sin(bar * 31)) * bar) * Clamp01(bar * 20) * Clamp01((1.1f - bar) * 20) * (0.5f + 0.5f * Sin(bar * 22)) * (t < 4 ? 0.10f : 0.05f);
                        float cricket = Sin(4400 * t) * Clamp01(Sin(t * 26) * 3) * Clamp01(Sin(t * 1.25f) * 4) * 0.035f;
                        return a.Low * 0.35f + lark + cricket;
                    });

                case ChuteNoise.Grab: a = new Filter(2100, 0.9f); return HeistSynth.One(0.26f, 0.8f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 24) * 1.8f + Sin(120 * t) * Exp(-t * 30) + (t > 0.07f ? a.Band * Exp(-(t - 0.07f) * 34) : 0)); });
                case ChuteNoise.Got: return Notes(new[] { 67, 72, 76, 79 }, 0.065f, 0.5f, 0.7f);
                case ChuteNoise.Lost: return Notes(new[] { 72, 68, 63, 58 }, 0.09f, 0.45f, 0.65f);
                case ChuteNoise.Buckle: // click, clack, and a bell for the good news
                    b = new Filter(3600, 1.6f);
                    return HeistSynth.One(0.6f, 0.9f, t => { b.Run(hiss.Next()); float k = t - 0.075f; return Drive(b.Band * Exp(-t * 150) * 2f + Sin(1900 * t) * Exp(-t * 90) * 0.5f + (k > 0 ? b.Band * Exp(-k * 110) * 2.4f + Sin(1240 * k) * Exp(-k * 60) + (Sin(1568 * k) + Sin(2349 * k) * 0.4f) * Exp(-k * 8) * 0.30f : 0)); });
                case ChuteNoise.Undone: b = new Filter(3000, 1.6f); return HeistSynth.One(0.4f, 0.8f, t => { b.Run(hiss.Next()); p += (900 - 1300 * t) / Synth.Rate; return Drive(b.Band * Exp(-t * 90) * 2f + Sin(p) * Exp(-t * 11) * 0.6f); });
                case ChuteNoise.Lunge: return Swish(0.40f, 0.8f, 2500, 600, 1.2f, 61);
                case ChuteNoise.Roll: return Swish(0.55f, 0.75f, 700, 2300, 0.8f, 62);
                case ChuteNoise.Oof: return Throat(0.28f, 0.7f, k => 190 - 80 * k, 620, 1100, 0.5f, 0.2f, 63);
                case ChuteNoise.Thump: a = new Filter(900, 0.9f); return HeistSynth.One(0.34f, 0.95f, t => { a.Run(hiss.Next()); return Drive(Sin(84 * t + 0.8f * (1 - Exp(-t * 34))) * Exp(-t * 16) * 1.8f + a.Band * Exp(-t * 34) * 1.6f); });
                case ChuteNoise.Tug: return Throat(0.13f, 0.6f, k => 170 + 60 * k, 480, 900, 0.7f, 0.3f, 64);
                case ChuteNoise.Rip: a = new Filter(2600, 1f); return HeistSynth.One(0.42f, 0.9f, t => { if (hiss.Next() > 1 - 0.09f * (0.4f + t)) q = 1; q *= 0.985f; a.Run(hiss.Next() * (0.35f + q)); return Drive(a.Band * 2.2f) * Clamp01(t * 30) * Clamp01((0.42f - t) * 14); });
                case ChuteNoise.Whoosh: a = new Filter(900, 1.1f); b = new Filter(110, 0.9f); return HeistSynth.One(0.6f, 0.9f, t => { float w = hiss.Next(), e = Exp(-(t - 0.2f) * (t - 0.2f) * 60); if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(1800 - 2200 * t, 1.1f); a.Run(w); b.Run(w); return (a.Band * 1.4f + b.Low * 2f) * e; });
                case ChuteNoise.Beep: return HeistSynth.One(0.10f, 0.6f, t => (Sin(1180 * t) + Sin(2360 * t) * 0.3f) * Clamp01(t * 300) * Clamp01((0.10f - t) * 60));

                case ChuteNoise.Honk: // twice, and offended
                    a = new Filter(980, 5); b = new Filter(2300, 5);
                    return HeistSynth.One(0.62f, 0.9f, t =>
                    {
                        float k = t < 0.27f ? t / 0.22f : (t - 0.30f) / 0.30f;
                        if (k < 0 || k > 1) k = -1;
                        float e = k < 0 ? 0 : Clamp01(k * 12) * Clamp01((1 - k) * 7), hz = t < 0.27f ? 360 + 80 * Clamp01(k * 5) : 440 - 110 * Clamp01(k);
                        p += hz * (1 + 0.03f * hiss.Next() + 0.05f * Sin(t * 58)) / Synth.Rate;
                        float v = HeistSynth.Saw(p) + (Sin(p * 0.5f) > 0 ? 0.5f : -0.5f);
                        a.Run(v); b.Run(v);
                        return Drive((a.Band * 1.7f + b.Band * 0.9f) * e);
                    });
                case ChuteNoise.Moo: return Throat(1.15f, 0.95f, k => k < 0.2f ? 120 + 200 * k : k < 0.7f ? 160 : 160 - 170 * (k - 0.7f), 330, 760, 0.12f, 0.35f, 65);
                case ChuteNoise.Piano: // all of it at once
                {
                    int[] keys = { 33, 40, 47, 54, 59, 60, 61, 66, 71, 73, 78, 85 };
                    a = new Filter(1700, 0.8f);
                    return HeistSynth.One(1.9f, 1f, t =>
                    {
                        float v = 0;
                        a.Run(hiss.Next());
                        for (int i = 0; i < keys.Length; i++) { float k = t - i * 0.011f, hz = HeistSynth.Hz(keys[i]); if (k > 0) v += (Sin(hz * k) + 0.5f * Sin(hz * 2.003f * k) + 0.28f * Sin(hz * 3.01f * k)) * Exp(-k * (1.6f + i * 0.35f)) * Clamp01(k * 400); }
                        return Drive(v * 0.22f + a.Low * Exp(-t * 26) * 1.5f + Sin(70 * t) * Exp(-t * 14)) * Clamp01((1.9f - t) * 4);
                    });
                }
                case ChuteNoise.Sofa: a = new Filter(420, 0.8f); b = new Filter(1200, 4f); return HeistSynth.One(0.6f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(66 * t + 0.5f * (1 - Exp(-t * 30))) * Exp(-t * 11) * 1.7f + a.Low * Exp(-t * 13) * 1.6f + b.Band * Exp(-t * 6) * 0.30f + Sin(330 * t + 2.4f * Sin(9 * t)) * Exp(-t * 7) * 0.22f); });
                case ChuteNoise.Bath: // cast iron, and what was in it
                    a = new Filter(1500, 0.9f); b = new Filter(700, 2f);
                    return HeistSynth.One(1.7f, 0.95f, t => { float w = hiss.Next(), wet = t > 0.12f ? Exp(-(t - 0.12f) * 4) : 0; a.Run(w); b.Run(w); return Drive((Sin(318 * t) + 0.7f * Sin(507 * t) + 0.5f * Sin(823 * t) + 0.35f * Sin(1291 * t)) * Exp(-t * 3.2f) * 0.42f + a.Band * Exp(-t * 60) * 1.4f + b.Band * wet * 0.6f * (0.6f + 0.4f * Sin(31 * t)) + a.Band * wet * 0.3f) * Clamp01((1.7f - t) * 4); });
                case ChuteNoise.Boing: return HeistSynth.One(0.75f, 0.9f, t => { p += (150 + 190 * t + 95 * Exp(-t * 3) * Sin(t * 19)) / Synth.Rate; return Drive((Sin(p) + 0.45f * Sin(p * 2) + 0.2f * Sin(p * 5)) * Exp(-t * 4.2f) * 1.3f) * Clamp01(t * 200); });

                case ChuteNoise.Open: // the cloth cracks open, and then it's quiet
                    a = new Filter(1500, 0.8f); b = new Filter(180, 0.9f);
                    return HeistSynth.One(2.0f, 1f, t =>
                    {
                        float w = hiss.Next(), k = t - 0.28f, before = t < 0.28f ? t / 0.28f : 0;
                        if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(t < 0.28f ? 900 + 6000 * t : 500 + 3000 * Exp(-k * 9), 0.8f);
                        a.Run(w); b.Run(w);
                        float v = a.Band * before * before * 1.4f;
                        if (k > 0) v += a.Low * Exp(-k * 6) * 2f + b.Low * Exp(-k * 5) * 3f + Sin(58 * k + 1.2f * (1 - Exp(-k * 20))) * Exp(-k * 7) * 1.8f + a.Band * 0.25f * Exp(-k * 1.6f) * (0.5f + 0.5f * Sin(8 * k));
                        return Drive(v) * Clamp01((2.0f - t) * 2.5f);
                    });
                case ChuteNoise.Splat: // into the hay
                    a = new Filter(2400, 0.8f); b = new Filter(150, 0.9f);
                    return HeistSynth.One(1.3f, 1f, t => { float w = hiss.Next(); if (hiss.Next() > 1 - 0.03f * Exp(-t * 3)) q = 1; q *= 0.985f; a.Run(w * (0.5f + q)); b.Run(w); return Drive(b.Low * Exp(-t * 9) * 3.4f + Sin(52 * t + 1.4f * (1 - Exp(-t * 18))) * Exp(-t * 8) * 1.8f + a.Band * Exp(-t * 5) * 1.5f) * Clamp01((1.3f - t) * 3); });
                default: return Notes(new[] { 67, 67, 72, 76, 72, 76, 79, 84 }, 0.115f, 1.3f, 0.9f); // Win
            }
        }
    }

    /// <summary>
    /// A surf band at altitude, in G: a galloping bass, a twangy guitar in echo, brass stabs and a snare that never rests. Sixteen bars,
    /// 160 to the minute.
    /// </summary>
    sealed class ChuteMusic
    {
        const int Rate = 32000, Step = 3000, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        // The chords, by their lowest note, and whether they are minor.
        static readonly int[] Roots = { 43, 43, 48, 43, 43, 43, 50, 50, 40, 40, 48, 48, 45, 45, 50, 50 };
        static readonly bool[] Minor = { false, false, false, false, false, false, false, false, true, true, false, false, true, true, false, false };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(77);
        public readonly Samples Made;

        public ChuteMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            foreach (var one in new[] { (Step * 3, 0.40f), (Step * 6, 0.18f), (1807, 0.22f), (3301, 0.15f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2; mix[to + 1] += room[i * 2] * one.Item2;
                }
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * 1.1f); peak = Math.Max(peak, Math.Abs(mix[i])); }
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

        void Kick(int at, float loud) { for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Drive(Synth.Sin(52 * t + 1.3f * (1 - Exp(-t * 45))) * 2f) * Exp(-t * 16) + noise.Next() * Exp(-t * 500) * 0.3f) * loud, 0.5f, 0.02f); } }

        void Snare(int at, float loud)
        {
            var f = new Filter(2200, 0.8f, Rate);
            for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 24) * 1.4f + f.High * Exp(-t * 34) * 0.5f + Synth.Sin(205 * t) * Exp(-t * 32) * 0.7f) * loud, 0.52f, 0.12f); }
        }

        void Hat(int at, float loud, float open)
        {
            var f = new Filter(8400, 1f, Rate);
            for (int i = 0; i < Rate / 8; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * Exp(-t * open) * loud, 0.62f, 0.03f); }
        }

        void Bass(int at, int note, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 5, 1.1f, Rate);
            int n = Step * 17 / 10;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(hz * (2.4f + 6 * Exp(-t * 22)), 1.1f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.7f + Synth.Sin(hz * t) * 0.9f);
                Put(at + i, Synth.Drive(f.Low * 1.2f) * Math.Min(1, i / 50f) * Math.Min(1, (n - i) / 300f) * loud, 0.47f, 0.02f);
            }
        }

        /// <summary>A string picked hard, with the arm of the guitar never quite at rest.</summary>
        void Twang(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            var f = new Filter(hz * 6, 1.6f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz * (1 + 0.006f * Synth.Sin(6.2f * t) * Math.Min(1, t * 5) - 0.012f * Exp(-t * 60)) / Rate;
                if ((i & 31) == 0) f.Tune(Math.Min(9000, hz * (2.2f + 9 * Exp(-t * 11))), 1.6f, Rate);
                f.Run(HeistSynth.Saw(p) * 0.7f + (Synth.Sin(p) > 0.4f ? 0.5f : -0.3f));
                Put(at + i, f.Low * (0.25f + 0.75f * Exp(-t * 4)) * (0.8f + 0.2f * Synth.Sin(9.3f * t)) * Math.Min(1, i / 25f) * Math.Min(1, (length - i) / 500f) * loud, pan, 0.55f);
            }
        }

        void Brass(int at, int root, bool minor, int length, float loud)
        {
            foreach (int up in new[] { 12, minor ? 15 : 16, 19, 24 })
            {
                float hz = HeistSynth.Hz(root + up);
                var f = new Filter(1200, 1f, Rate);
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate, e = Math.Min(1, i / 300f) * Math.Min(1, (length - i) / 700f);
                    if ((i & 31) == 0) f.Tune(700 + 2300 * e * Exp(-t * 5), 1f, Rate);
                    f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.006f * t + 0.3f));
                    Put(at + i, f.Low * e * loud, 0.32f + 0.012f * up, 0.25f);
                }
            }
        }

        // When (in sixteenths), how long, which note. One line for every two bars.
        static readonly int[][] Tune =
        {
            new[] { 0, 3, 67, 3, 3, 71, 6, 2, 74, 8, 3, 79, 11, 3, 78, 14, 2, 74, 16, 3, 76, 19, 3, 74, 22, 2, 71, 24, 8, 74 },
            new[] { 0, 3, 76, 3, 3, 79, 6, 2, 76, 8, 6, 72, 16, 3, 74, 19, 3, 71, 22, 2, 67, 24, 8, 71 },
            new[] { 0, 3, 67, 3, 3, 71, 6, 2, 74, 8, 3, 79, 11, 3, 81, 14, 2, 83, 16, 6, 86, 22, 2, 83, 24, 8, 79 },
            new[] { 0, 3, 78, 3, 3, 81, 6, 2, 78, 8, 3, 74, 11, 3, 78, 14, 2, 81, 16, 14, 86 },
            new[] { 0, 6, 83, 6, 2, 79, 8, 6, 76, 14, 2, 79, 16, 6, 83, 22, 2, 86, 24, 8, 83 },
            new[] { 0, 6, 84, 6, 2, 79, 8, 6, 76, 14, 2, 79, 16, 6, 84, 22, 2, 88, 24, 8, 84 },
            new[] { 0, 3, 81, 3, 3, 84, 6, 2, 81, 8, 3, 76, 11, 3, 81, 14, 2, 84, 16, 6, 88, 22, 2, 84, 24, 8, 81 },
            new[] { 0, 2, 74, 2, 2, 78, 4, 2, 81, 6, 2, 86, 8, 2, 81, 10, 2, 78, 12, 2, 74, 14, 2, 78, 16, 4, 81, 20, 4, 86, 24, 8, 90 },
        };

        void Play(int at, int bar)
        {
            int root = Roots[bar];
            bool minor = Minor[bar];
            Kick(at, 0.95f); Kick(at + 6 * Step, 0.6f); Kick(at + 8 * Step, 0.9f); Kick(at + 14 * Step, 0.5f);
            Snare(at + 4 * Step, 0.6f); Snare(at + 10 * Step, 0.28f); Snare(at + 12 * Step, 0.62f);
            if (bar % 8 == 7) for (int s = 8; s < 16; s++) Snare(at + s * Step, 0.18f + 0.05f * (s - 8));
            for (int s = 0; s < 16; s += 2) Hat(at + s * Step, s % 4 == 2 ? 0.20f : 0.11f, s % 4 == 2 ? 26 : 80);
            // The gallop: long, short, short.
            for (int beat = 0; beat < 4; beat++)
            {
                int note = root + (beat == 3 ? 7 : beat == 1 ? 12 : 0) - 12;
                Bass(at + beat * 4 * Step, note, 0.46f); Bass(at + (beat * 4 + 2) * Step, note, 0.30f); Bass(at + (beat * 4 + 3) * Step, note, 0.34f);
            }
            if (bar % 4 == 3 || bar >= 8) { Brass(at + 4 * Step, root, minor, Step * 2, 0.055f); Brass(at + 10 * Step, root, minor, Step * 3, 0.055f); }
            // Off the beat, on the thin strings.
            foreach (int s in new[] { 2, 6, 10, 14 }) foreach (int up in new[] { 24, minor ? 27 : 28, 31 }) Twang(at + s * Step, root + up, Step, 0.045f, 0.70f);
            if (bar % 2 != 0) return;
            var line = Tune[bar / 2];
            for (int i = 0; i < line.Length; i += 3) Twang(at + line[i] * Step, line[i + 2] - 12, line[i + 1] * Step + Step / 3, 0.24f, 0.40f);
        }
    }
}
