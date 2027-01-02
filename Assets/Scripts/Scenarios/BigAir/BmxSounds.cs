using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Bmx
{
    /// <summary>What Big Air can sound like. The first six go round and round.</summary>
    public enum BmxNoise { Music, Roll, Grind, Wind, Crowd, Cheer, Ooh, Hop, Land, Whoosh, Tick, Clang, Crash, Point, Bank, Gold, Horn, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class BmxSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)BmxNoise.Count];
        static readonly Queue<KeyValuePair<BmxNoise, Samples>> made = new Queue<KeyValuePair<BmxNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(BmxNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)BmxNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Big Air sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)BmxNoise.Count) return;
                Samples samples = null;
                try { samples = BmxSynth.Make((BmxNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<BmxNoise, Samples>((BmxNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<BmxNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create("Big Air " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class BmxSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Adds one sound to a piece that goes round: what hangs over its end comes in at its start.</summary>
        static void Put(float[] o, int at, float seconds, Func<float, float> v)
        {
            int n = (int)(seconds * Rate), fade = Rate / 90;
            for (int i = 0; i < n; i++) o[(at + i) % o.Length] += v((float)i / Rate) * Math.Min(1f, (n - i) / (float)fade);
        }

        /// <summary>Three chords and the truth: sixteen bars of skate punk, 168 to the minute.</summary>
        static Samples Music()
        {
            const int eighth = (int)(Rate * 60f / 168f / 2f), bars = 16;
            var o = new float[eighth * 8 * bars];
            var hiss = new Hiss(4711);
            int[] roots = { 40, 40, 47, 47, 49, 49, 45, 45, 40, 40, 47, 47, 45, 45, 47, 47 }; // E, B, C sharp, A
            int[] lead = { 76, 0, 75, 71, 0, 71, 73, 0, 75, 0, 71, 0, 68, 71, 0, 0, 76, 0, 75, 71, 0, 71, 73, 75, 76, 0, 80, 0, 78, 0, 75, 0 };
            for (int b = 0; b < bars; b++)
                for (int e = 0; e < 8; e++)
                {
                    int at = (b * 8 + e) * eighth;
                    int root = roots[b]; bool loud = b >= 8, stop = b % 8 == 7 && e > 5;
                    // Guitars: a fifth and an octave through too much amplifier
                    if (!stop)
                    {
                        float hz = HeistSynth.Hz(root), mute = loud || e % 4 == 0 ? 1f : 0.55f; var low = new Filter(2600, 0.8f); var body = new Filter(320, 0.7f);
                        Put(o, at, eighth / (float)Rate * 1.02f, t =>
                        {
                            float v = HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.4983f * t + 0.2f) + 0.8f * HeistSynth.Saw(hz * 2.004f * t + 0.5f);
                            v = Drive(v * 2.6f * (mute < 1f ? Exp(-t * 16) : Exp(-t * 2)));
                            low.Tune(mute < 1f ? 1300 : 2900, 0.8f); low.Run(v); body.Run(low.Low);
                            return (low.Low - body.Low * 0.4f) * 0.34f * mute * Clamp01(t * 500);
                        });
                        float deep = HeistSynth.Hz(root - 12); var round = new Filter(620, 0.9f);
                        Put(o, at, eighth / (float)Rate, t => { round.Run(HeistSynth.Saw(deep * t) * 0.7f + Sin(deep * t)); return round.Low * 0.42f * Exp(-t * 3) * Clamp01(t * 300); });
                    }
                    // Drums: boom, crack, and cymbals
                    if (e == 0 || e == 3 || e == 5 && b % 2 == 1) { float p = 0; Put(o, at, 0.22f, t => { p += (52 + 150 * Exp(-t * 48)) / Rate; return Drive(Sin(p) * 1.8f) * Exp(-t * 13) * 0.85f; }); }
                    if (e == 2 || e == 6 || b % 8 == 7 && e >= 5) { var f = new Filter(2300, 0.7f); Put(o, at, 0.2f, t => { f.Run(hiss.Next()); return (f.Band * 1.1f * Exp(-t * 19) + Sin(196 * t) * 0.5f * Exp(-t * 30)) * 0.72f; }); }
                    { var h = new Filter(8200, 0.9f); float open = loud && e % 2 == 0 ? 14f : 46f; Put(o, at, 0.16f, t => { h.Run(hiss.Next()); return h.Band * Exp(-t * open) * (e % 2 == 0 ? 0.32f : 0.2f); }); }
                    if (e == 0 && b % 8 == 0) { var c = new Filter(5200, 0.5f); Put(o, at, 1.5f, t => { c.Run(hiss.Next()); return c.Band * Exp(-t * 2.8f) * 0.42f; }); }
                    // The tune, the second time round
                    int note = lead[(b % 4 * 8 + e) % 32];
                    if (loud && note > 0)
                    {
                        float hz = HeistSynth.Hz(note); var f = new Filter(3000, 0.9f);
                        Put(o, at, 0.34f, t => { float w = hz * (1 + 0.004f * Sin(5.5f * t)) * t; f.Run(Drive((HeistSynth.Saw(w) + HeistSynth.Saw(w * 1.006f)) * 1.8f)); return f.Low * 0.21f * Clamp01(t * 200) * Clamp01((0.34f - t) * 14); });
                    }
                }
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] = Drive(o[i] / peak * 1.7f) * 0.72f;
            return new Samples(o);
        }

        /// <summary>Many throats at once: noise through the shape of an open mouth.</summary>
        static Func<float, float> Voices(int seed, float low, float high)
        {
            var hiss = new Hiss(seed); Filter a = new Filter(low, 2.2f), b = new Filter(high, 2.4f), c = new Filter(2700, 1.6f);
            return t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(w); return a.Band + 0.8f * b.Band + 0.3f * c.Band; };
        }

        public static Samples Make(BmxNoise noise)
        {
            var hiss = new Hiss(907 + (int)noise * 41);
            Filter a, b;
            float p = 0;
            switch (noise)
            {
                case BmxNoise.Music: return Music();
                case BmxNoise.Roll: // tyres on plywood, a freewheel clicking
                    a = new Filter(260, 0.9f); b = new Filter(1500, 0.8f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(), k = t % 0.04f; a.Run(w); b.Run(w); return a.Band * (0.85f + 0.15f * Sin(9 * t)) + b.Band * 0.22f + Sin(3900 * k) * Exp(-k * 900) * 0.16f; });
                case BmxNoise.Grind: // steel on steel
                    a = new Filter(1900, 6f); b = new Filter(4300, 4f);
                    return HeistSynth.Round(1.5f, 0.55f, t => { float w = hiss.Next(); a.Tune(1900 + 160 * Sin(4 * t), 6f); a.Run(w); b.Run(w); return a.Band + b.Band * 0.6f + w * 0.05f; });
                case BmxNoise.Wind:
                    a = new Filter(620, 0.9f);
                    return HeistSynth.Round(3f, 0.6f, t => { a.Tune(620 + 180 * Sin(t / 3f * 2f), 0.9f); a.Run(hiss.Next()); return a.Band; });
                case BmxNoise.Crowd:
                {
                    var v = Voices(33, 520, 1050); var far = Voices(71, 380, 900);
                    return HeistSynth.Round(5f, 0.6f, t => v(t) * (0.6f + 0.3f * Sin(t * 0.6f) + 0.1f * Sin(t * 3.2f)) + far(t) * (0.6f - 0.3f * Sin(t * 0.4f)));
                }
                case BmxNoise.Cheer: // up it goes, with whistles
                {
                    var v = Voices(55, 700, 1300);
                    return HeistSynth.One(2.6f, 0.8f, t =>
                    {
                        float e = Clamp01(t * 5) * (float)Math.Pow(Clamp01((2.6f - t) / 2.2f), 1.5), k = t - 0.5f;
                        p += (1900 + 900 * Clamp01(k * 3) - 700 * Clamp01(k * 3 - 1.2f)) / Rate;
                        return v(t) * e + (k > 0 && k < 0.7f ? Sin(p) * 0.16f * Clamp01(k * 20) * Clamp01((0.7f - k) * 9) : 0f);
                    });
                }
                case BmxNoise.Ooh:
                {
                    a = new Filter(480, 3f); b = new Filter(850, 3f);
                    return HeistSynth.One(1.3f, 0.7f, t =>
                    {
                        float v = hiss.Next() * 0.7f, bend = 1.1f - 0.28f * t;
                        for (int i = 0; i < 6; i++) v += HeistSynth.Saw((132 + 23 * i) * bend * t + i * 0.37f) * 0.22f;
                        a.Run(v); b.Run(v);
                        return (a.Band + b.Band * 0.5f) * Clamp01(t * 11) * Clamp01((1.3f - t) * 1.6f);
                    });
                }
                case BmxNoise.Hop:
                    a = new Filter(900, 1f);
                    return HeistSynth.One(0.2f, 0.8f, t => { p += (120 + 240 * t * 5) / Rate; a.Run(hiss.Next()); return Sin(p) * Exp(-t * 18) + a.Band * Exp(-t * 40); });
                case BmxNoise.Land: // two tyres, one after the other, on a hollow ramp
                    a = new Filter(420, 1f); b = new Filter(1800, 0.9f);
                    return HeistSynth.One(0.5f, 0.95f, t => { float w = hiss.Next(), k = t - 0.045f, hit = Exp(-t * 34) + (k > 0 ? 0.8f * Exp(-k * 30) : 0f); a.Run(w); b.Run(w); return Drive((Sin(86 * t) * Exp(-t * 15) * 1.2f + a.Band * hit * 1.3f + b.Band * hit * 0.4f) * 1.5f); });
                case BmxNoise.Whoosh:
                    a = new Filter(1200, 1.6f);
                    return HeistSynth.One(0.42f, 0.6f, t => { float k = t / 0.42f; a.Tune(700 + 2300 * (float)Math.Sin(Math.PI * k), 1.6f); a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Math.Sin(Math.PI * k), 2); });
                case BmxNoise.Tick:
                    return HeistSynth.One(0.34f, 0.5f, t => { float v = 0; for (int i = 0; i < 7; i++) { float k = t - i * 0.042f; if (k > 0) v += Sin(3100 * k) * Exp(-k * 260); } return v; });
                case BmxNoise.Clang:
                    a = new Filter(3000, 1f);
                    return HeistSynth.One(0.7f, 0.8f, t => { a.Run(hiss.Next()); return (Sin(620 * t) + 0.8f * Sin(1487 * t) * Exp(-t * 5) + 0.6f * Sin(2390 * t) * Exp(-t * 8) + 0.4f * Sin(3710 * t) * Exp(-t * 12)) * Exp(-t * 8) + a.Band * Exp(-t * 50); });
                case BmxNoise.Crash:
                    a = new Filter(500, 0.9f); b = new Filter(2600, 1f);
                    return HeistSynth.One(1.2f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0; a.Run(w); b.Run(w);
                        for (int i = 0; i < 6; i++) { float k = t - 0.05f - 0.14f * i; if (k > 0) v += (Sin((760 + 390 * (i * 3 % 5)) * k) + 0.7f * Sin((1720 + 530 * (i * 2 % 5)) * k)) * Exp(-k * 20) * 0.34f * (1f - i * 0.13f); }
                        return Drive((Sin(74 * t) * Exp(-t * 12) + a.Band * Exp(-t * 13) * 1.4f) * 1.6f) + v + b.Band * 0.4f * Exp(-t * 4) * (0.5f + 0.5f * Sin(9 * t));
                    });
                case BmxNoise.Point:
                    return HeistSynth.One(0.22f, 0.5f, t => (Sin(880 * t) + 0.4f * Sin(1760 * t)) * Exp(-t * 17) * Clamp01(t * 600));
                case BmxNoise.Bank:
                    return HeistSynth.One(0.8f, 0.6f, t => { float v = 0; int[] n = { 76, 80, 83, 88 }; for (int i = 0; i < 4; i++) { float k = t - i * 0.06f, hz = HeistSynth.Hz(n[i]); if (k > 0) v += (Sin(hz * k) + 0.4f * Sin(hz * 2 * k) * Exp(-k * 9)) * Exp(-k * 7) * Clamp01(k * 500); } return v; });
                case BmxNoise.Gold:
                    return HeistSynth.One(1.4f, 0.55f, t => { float v = 0; int[] n = { 88, 92, 95, 100, 104 }; for (int i = 0; i < 5; i++) { float k = t - i * 0.07f, hz = HeistSynth.Hz(n[i]); if (k > 0) v += (Sin(hz * k) + 0.25f * Sin(hz * 3.01f * k)) * Exp(-k * 4) * Clamp01(k * 500) * 0.5f; } return v; });
                default: // the horn
                    a = new Filter(1900, 0.8f);
                    return HeistSynth.One(1.3f, 0.75f, t => { a.Run(Drive((HeistSynth.Saw(311 * t) + HeistSynth.Saw(370 * t) + HeistSynth.Saw(466 * t)) * 1.3f)); return a.Low * Clamp01(t * 60) * Clamp01((1.3f - t) * 7); });
            }
        }
    }
}
