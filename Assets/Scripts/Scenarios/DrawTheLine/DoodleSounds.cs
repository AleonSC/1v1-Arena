using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Doodle
{
    /// <summary>What Draw the Line can sound like. The first three go round and round.</summary>
    public enum DoodleNoise { Music, Scratch, Rub, Step, Wall, Hole, Mud, Snap, Fall, Flip, Bell, Tick, Over, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class DoodleSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)DoodleNoise.Count];
        static readonly Queue<KeyValuePair<DoodleNoise, Samples>> made = new Queue<KeyValuePair<DoodleNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(DoodleNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)DoodleNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            for (int i = 0; i < 2; i++) new Thread(Work) { IsBackground = true, Name = "Draw the Line sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)DoodleNoise.Count) return;
                Samples samples = null;
                try { samples = DoodleSynth.Make((DoodleNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<DoodleNoise, Samples>((DoodleNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<DoodleNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create("Draw the Line " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class DoodleSynth
    {
        const int Rate = Synth.Rate;
        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Adds one sound to a piece that goes round: what hangs over its end comes in at its start.</summary>
        static void Put(float[] o, int at, float seconds, Func<float, float> v)
        {
            int n = (int)(seconds * Rate), fade = Rate / 90;
            for (int i = 0; i < n; i++) o[(at + i) % o.Length] += v((float)i / Rate) * Math.Min(1f, (n - i) / (float)fade);
        }

        /// <summary>Plucked strings, a ruler twanged on the edge of the desk, and somebody who drums on it with two pencils. 116 to the minute, eight bars.</summary>
        static Samples Music()
        {
            const int eighth = (int)(Rate * 60f / 116f / 2f), bars = 8;
            var o = new float[eighth * 8 * bars];
            var hiss = new Hiss(77);
            int[] roots = { 48, 45, 53, 55, 48, 45, 50, 55 }; // C, A minor, F, G, C, A minor, D minor, G
            bool[] minor = { false, true, false, false, false, true, true, false };
            int[] tune = { 76, 0, 79, 0, 76, 74, 72, 0,  72, 0, 76, 0, 72, 71, 69, 0,  69, 0, 72, 77, 0, 76, 74, 0,  74, 0, 71, 0, 67, 0, 0, 0,
                           76, 0, 79, 0, 84, 83, 79, 0,  81, 0, 76, 0, 72, 0, 69, 0,  74, 77, 0, 81, 0, 79, 77, 0,  74, 0, 79, 0, 0, 0, 0, 0 };
            for (int b = 0; b < bars; b++)
                for (int e = 0; e < 8; e++)
                {
                    int at = (b * 8 + e) * eighth, late = e % 2 == 1 ? eighth / 7 : 0; // it swings a little
                    if (e == 0 || e == 4 || e == 7 && b % 2 == 1)
                    {
                        float f = HeistSynth.Hz(roots[b] - 12 + (e == 4 ? 7 : 0));
                        Put(o, at + late, 0.6f, t => (Sin(f * t) + 0.5f * Sin(2 * f * t) * Exp(-t * 9) + 0.2f * Sin(3 * f * t) * Exp(-t * 16)) * Exp(-t * 5.5f) * Math.Min(1f, t * 300) * 0.55f);
                    }
                    if (e == 2 || e == 6)
                        for (int k = 0; k < 3; k++)
                        {
                            float f = HeistSynth.Hz(roots[b] + 12 + (k == 0 ? 0 : k == 1 ? minor[b] ? 3 : 4 : 7));
                            Put(o, at + k * Rate / 130, 0.35f, t => (Sin(f * t) + 0.35f * Sin(2 * f * t) * Exp(-t * 20)) * Exp(-t * 13) * Math.Min(1f, t * 500) * 0.13f);
                        }
                    int n = tune[b * 8 + e];
                    if (n > 0)
                    {
                        float f = HeistSynth.Hz(n);
                        Put(o, at + late, 0.55f, t => (Sin(f * t + 0.12f * Sin(2 * f * t)) + 0.4f * Sin(3 * f * t) * Exp(-t * 24) + 0.2f * Sin(5.4f * f * t) * Exp(-t * 50)) * Exp(-t * 8) * Math.Min(1f, t * 700) * 0.24f);
                    }
                    var tap = new Filter(e % 4 == 2 ? 1900 : 3400, 3f);
                    float loud = e % 4 == 2 ? 0.34f : e % 2 == 0 ? 0.13f : 0.09f;
                    Put(o, at + late, 0.09f, t => { tap.Run(hiss.Next()); return tap.Band * Exp(-t * 75) * loud * 2f; });
                }
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] *= 0.75f / peak;
            return new Samples(o);
        }

        public static Samples Make(DoodleNoise noise)
        {
            var hiss = new Hiss(613 + (int)noise * 37);
            Filter a, b;
            float p = 0;
            switch (noise)
            {
                case DoodleNoise.Music: return Music();
                case DoodleNoise.Scratch: // graphite on paper
                    a = new Filter(2600, 0.9f); b = new Filter(5200, 1.2f);
                    return HeistSynth.Round(1.6f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.6f) * (0.7f + 0.3f * Sin(11 * t)) * (0.85f + 0.15f * Sin(83 * t)); });
                case DoodleNoise.Rub: // a rubber going to and fro
                    a = new Filter(700, 1.1f); b = new Filter(1700, 3f);
                    return HeistSynth.Round(1f, 0.6f, t => { float w = hiss.Next(), s = Math.Abs(Sin(4 * t)); a.Tune(560 + 420 * s, 1.1f); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.35f) * (0.15f + 0.85f * s); });
                case DoodleNoise.Step:
                    a = new Filter(1500, 1.2f);
                    return HeistSynth.One(0.08f, 0.4f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 90) + Sin(210 * t) * Exp(-t * 80) * 0.5f; });
                case DoodleNoise.Wall: // the pencil comes off the paper
                    a = new Filter(2300, 2f);
                    return HeistSynth.One(0.14f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 60) + Sin(520 * t) * Exp(-t * 45) * 0.8f; });
                case DoodleNoise.Hole: // something opens underneath
                    return HeistSynth.One(0.5f, 0.7f, t => { p += (170 + 260 * Exp(-t * 9)) / Rate; return Sin(p) * Math.Min(1f, t * 90) * Exp(-t * 8); });
                case DoodleNoise.Mud:
                    a = new Filter(1900, 1f);
                    return HeistSynth.One(0.4f, 0.55f, t => { a.Run(hiss.Next()); return a.Band * Math.Abs(Sin(9 * t)) * Exp(-t * 5); });
                case DoodleNoise.Snap: // the lead goes, and a bit of it hits the desk
                    a = new Filter(3600, 1f);
                    return HeistSynth.One(0.45f, 0.95f, t => { float k = t - 0.17f, m = t - 0.25f; a.Run(hiss.Next()); return a.Band * Exp(-t * 70) * 1.6f + Sin(980 * t) * Exp(-t * 60) + (k > 0 ? Sin(2700 * k) * Exp(-k * 90) * 0.35f : 0f) + (m > 0 ? Sin(3000 * m) * Exp(-m * 110) * 0.2f : 0f); });
                case DoodleNoise.Fall: // a slide whistle, on the way down
                    return HeistSynth.One(0.95f, 0.6f, t => { p += (1250 - 900 * t + 26 * Sin(7 * t)) / Rate; return (Sin(p) + 0.12f * Sin(2 * p)) * Math.Min(1f, t * 60) * Clamp01((0.92f - t) * 5); });
                case DoodleNoise.Flip: // a sheet is torn off the pile, and two notes for whoever did it
                    a = new Filter(1800, 0.8f);
                    return HeistSynth.One(0.95f, 0.8f, t =>
                    {
                        a.Tune(1100 + 4200 * Clamp01(t * 2.4f), 0.8f); a.Run(hiss.Next());
                        float v = a.Band * (float)Math.Pow(Math.Sin(Math.PI * Clamp01(t / 0.42f)), 1.5);
                        for (int i = 0; i < 2; i++) { float k = t - 0.12f - i * 0.11f; if (k > 0) v += Sin(HeistSynth.Hz(79 + 5 * i) * k) * Exp(-k * 7) * 0.4f; }
                        return v;
                    });
                case DoodleNoise.Bell: // break is over
                    return HeistSynth.One(1.3f, 0.6f, t => { float k = t % 0.045f; return (Sin(1890 * t) + 0.7f * Sin(2510 * t) + 0.4f * Sin(4120 * t)) * (0.35f + 0.65f * Exp(-k * 45)) * Clamp01((0.85f - t) * 40 + 0.35f) * Exp(-Math.Max(0, t - 0.85f) * 9); });
                case DoodleNoise.Tick:
                    return HeistSynth.One(0.07f, 0.5f, t => Sin(1700 * t) * Exp(-t * 95));
                default: // Over: a fanfare on the same strings
                    return HeistSynth.One(1.8f, 0.8f, t =>
                    {
                        int[] n = { 72, 76, 79, 84 }; float v = 0;
                        for (int i = 0; i < n.Length; i++) { float k = t - i * 0.12f; if (k > 0) { float f = HeistSynth.Hz(n[i]); v += (Sin(f * k) + 0.4f * Sin(2 * f * k) * Exp(-k * 9)) * Exp(-k * 3.2f) * Math.Min(1f, k * 400); } }
                        return v;
                    });
            }
        }
    }
}
