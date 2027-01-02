using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Rabbit
{
    /// <summary>What the fall sounds like. The first two are the music, one on top of the other.</summary>
    public enum RabbitNoise { Box, Band, Wind, Tick, Tock, Pass, Crash, Bump, Slide, Chime, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class RabbitSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)RabbitNoise.Count];
        static readonly Queue<KeyValuePair<RabbitNoise, Samples>> made = new Queue<KeyValuePair<RabbitNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(RabbitNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)RabbitNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Rabbit Hole sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)RabbitNoise.Count) return;
                Samples samples = null;
                try { samples = RabbitSynth.Make((RabbitNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<RabbitNoise, Samples>((RabbitNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<RabbitNoise, Samples> one;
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
    public static class RabbitSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // ---------------------------------------------------------------- the music: a waltz that isn't quite right

        /// <summary>An eighth, in samples; six to a bar.</summary>
        const int Eighth = 7700, Bars = 16, Whole = Eighth * 6 * Bars;

        // The tune, a bar of six eighths at a time: a note's number, or 0 to let the last one ring.
        static readonly int[,] tune =
        {
            { 76, 0, 75, 0, 76, 0 }, { 81, 0, 0, 0, 76, 0 }, { 79, 0, 78, 0, 77, 0 }, { 74, 0, 0, 0, 0, 0 },
            { 74, 0, 73, 0, 74, 0 }, { 80, 0, 0, 0, 77, 0 }, { 76, 77, 76, 75, 76, 0 }, { 72, 0, 0, 0, 0, 0 },
            { 84, 0, 83, 0, 82, 0 }, { 81, 0, 0, 0, 77, 0 }, { 82, 0, 81, 0, 80, 0 }, { 79, 0, 0, 0, 76, 0 },
            { 77, 81, 86, 0, 84, 0 }, { 83, 80, 76, 0, 74, 0 }, { 72, 0, 71, 0, 68, 0 }, { 69, 0, 0, 0, 0, 0 },
        };
        // The bass, and the two notes that answer it on two and three.
        static readonly int[,] chords =
        {
            { 45, 60, 64 }, { 45, 60, 64 }, { 43, 58, 64 }, { 38, 57, 65 }, { 38, 57, 62 }, { 40, 56, 62 }, { 45, 60, 64 }, { 45, 60, 64 },
            { 41, 57, 60 }, { 41, 57, 63 }, { 46, 58, 62 }, { 43, 58, 64 }, { 38, 57, 62 }, { 40, 56, 62 }, { 40, 56, 62 }, { 45, 57, 60 },
        };

        /// <summary>Adds one sound to a piece that goes round: what hangs over its end comes in at its start.</summary>
        static void Put(float[] o, int at, float seconds, Func<float, float> v)
        {
            int n = (int)(seconds * Rate), fade = Rate / 60;
            for (int i = 0; i < n; i++) o[(at + i) % o.Length] += v((float)i / Rate) * Math.Min(1f, (n - i) / (float)fade);
        }

        static Samples Done(float[] o, float loud)
        {
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] = Synth.Drive(o[i] / peak * 1.4f) * loud;
            return new Samples(o);
        }

        /// <summary>A music box somebody has dropped as well: every note a hair off.</summary>
        static Samples Box()
        {
            var o = new float[Whole]; var random = new Hiss(9);
            void Note(int at, int note, float loud)
            {
                float hz = HeistSynth.Hz(note) * (1f + 0.0022f * random.Next());
                Put(o, at, 1.9f, t => loud * Clamp01(t * 900) * (Sin(hz * t) * Exp(-t * 2.7f) + 0.4f * Sin(hz * 3.02f * t) * Exp(-t * 7f) + 0.22f * Sin(hz * 5.41f * t) * Exp(-t * 13f)));
            }
            for (int b = 0; b < Bars; b++)
            {
                for (int e = 0; e < 6; e++) if (tune[b, e] != 0) Note((b * 6 + e) * Eighth, tune[b, e] + 12, e == 0 ? 0.6f : 0.44f);
                Note((b * 6 + 2) * Eighth, chords[b, 1] + 12, 0.15f); Note((b * 6 + 4) * Eighth, chords[b, 2] + 12, 0.15f);
            }
            return Done(o, 0.62f);
        }

        /// <summary>The rest of the players: a plucked bass, a harpsichord on two and three, and brushes.</summary>
        static Samples Band()
        {
            var o = new float[Whole];
            void Pluck(int at, int note, float loud, float dull, float ring)
            {
                float hz = HeistSynth.Hz(note);
                Put(o, at, ring, t => { float v = 0; for (int h = 1; h < 12; h++) v += Sin(hz * h * t) / h * (0.4f + 0.6f * Math.Abs(Sin(h * 0.13f))) * Exp(-t * (1.8f + dull * h)); return v * loud * Clamp01(t * 700); });
            }
            for (int b = 0; b < Bars; b++)
            {
                int at = b * 6 * Eighth;
                Pluck(at, chords[b, 0], 0.9f, 1.5f, 1.1f);
                for (int beat = 1; beat < 3; beat++)
                {
                    for (int n = 1; n < 3; n++) Pluck(at + beat * 2 * Eighth + (n - 1) * 380, chords[b, n], 0.30f, 0.45f, 0.7f);
                    var hiss = new Hiss(b * 3 + beat); var a = new Filter(5200, 0.8f);
                    Put(o, at + beat * 2 * Eighth, 0.16f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 32) * 0.34f; });
                }
                if (b % 4 == 3) for (int e = 2; e < 6; e++) Pluck(at + e * Eighth, chords[b, 0] + new[] { 0, 0, 3, 5, 7, 8 }[e], 0.42f, 1.5f, 0.5f);
            }
            return Done(o, 0.62f);
        }

        // ---------------------------------------------------------------- the rest

        public static Samples Make(RabbitNoise noise)
        {
            var hiss = new Hiss(20 + (int)noise);
            Filter a, b; float p = 0f;
            switch (noise)
            {
                case RabbitNoise.Box: return Box();
                case RabbitNoise.Band: return Band();
                case RabbitNoise.Wind: // down a long pipe: it hums a little
                    a = new Filter(460, 0.8f); b = new Filter(1500, 2.5f);
                    return HeistSynth.Round(4f, 0.6f, t => { float w = hiss.Next(); a.Tune(460 + 110 * Sin(t / 4f), 0.8f); b.Tune(1450 + 300 * Sin(t * 3 / 4f + 0.2f), 2.5f); a.Run(w); b.Run(w); return a.Band + b.Band * 0.35f + Sin(73 * t) * 0.06f; });
                case RabbitNoise.Tick: case RabbitNoise.Tock: // his watch
                {
                    float low = noise == RabbitNoise.Tick ? 1f : 0.8f;
                    a = new Filter(4300 * low, 4f); b = new Filter(1500 * low, 3f);
                    return HeistSynth.One(0.16f, 0.6f, t => { float w = hiss.Next(), k = t - 0.016f, hit = Exp(-t * 330) + (k > 0 ? Exp(-k * 260) * 0.6f : 0f); a.Run(w * hit); b.Run(w * hit); return a.Band + b.Band * 1.4f + Sin(2900 * low * t) * Exp(-t * 60) * 0.16f; });
                }
                case RabbitNoise.Pass: // something large goes by
                    a = new Filter(300, 1.1f); b = new Filter(1400, 1.4f);
                    return HeistSynth.One(0.62f, 0.8f, t => { float k = t / 0.62f, w = hiss.Next(), swell = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.55)), 2); a.Tune(620 - 420 * k, 1.1f); b.Tune(2600 - 2000 * k, 1.4f); a.Run(w); b.Run(w); return (a.Band * 1.4f + b.Band * 0.6f) * swell; });
                case RabbitNoise.Crash: // through paper and lath
                    a = new Filter(2300, 0.9f); b = new Filter(360, 1.2f);
                    return HeistSynth.One(0.85f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0; a.Run(w); b.Run(w);
                        for (int i = 0; i < 6; i++) { float k = t - 0.03f - 0.061f * i - 0.007f * i * i; if (k > 0) v += (Sin((520 + 170 * (i * 3 % 5)) * k) * 0.7f + w * 0.5f) * Exp(-k * 58) * 0.42f; }
                        return Synth.Drive((Sin(96 * t + 1.6f * Exp(-t * 26)) * Exp(-t * 15) + b.Band * Exp(-t * 16) * 1.6f) * 1.5f) + a.Band * Exp(-t * 11) * (0.55f + 0.45f * Sin(37 * t + 3 * Sin(11 * t))) + v;
                    });
                case RabbitNoise.Bump: // somebody soft
                    a = new Filter(520, 1.1f);
                    return HeistSynth.One(0.34f, 0.85f, t => { a.Run(hiss.Next()); p += (150 + 150 * Exp(-t * 22)) / Rate; return Sin(p) * Exp(-t * 17) + a.Band * Exp(-t * 26) * 0.9f; });
                case RabbitNoise.Slide: // down the penny whistle
                    a = new Filter(2400, 1.2f);
                    return HeistSynth.One(1.5f, 0.42f, t => { float k = t / 1.5f, hz = 1500 * Exp(-k * 1.9f) * (1 + 0.012f * Sin(t * 6.5f)); p += hz / Rate; a.Run(hiss.Next()); return (Sin(p) + 0.16f * Sin(2 * p) + a.Band * 0.06f) * Clamp01(t * 30) * Clamp01((1.5f - t) * 4); });
                default: // Chime: a clock strikes, once for each heart they've left
                    return HeistSynth.One(2.6f, 0.6f, t =>
                    {
                        float v = 0; int[] notes = { 69, 73, 76, 81 };
                        for (int i = 0; i < 4; i++) { float k = t - i * 0.15f, hz = HeistSynth.Hz(notes[i]); if (k > 0) v += (Sin(hz * k) + 0.6f * Sin(hz * 2.01f * k) * Exp(-k * 3) + 0.35f * Sin(hz * 2.98f * k) * Exp(-k * 5) + 0.2f * Sin(hz * 5.4f * k) * Exp(-k * 9)) * Exp(-k * 2.1f) * Clamp01(k * 600) * 0.5f; }
                        return v;
                    });
            }
        }
    }
}
