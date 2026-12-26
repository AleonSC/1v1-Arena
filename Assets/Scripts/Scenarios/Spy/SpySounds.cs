using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Spy
{
    public enum SpyNoise { Music, Tap, Stamp, Found, Taken, Blot, Card, Ring, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class SpySounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)SpyNoise.Count];
        static readonly Queue<KeyValuePair<SpyNoise, Samples>> made = new Queue<KeyValuePair<SpyNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(SpyNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)SpyNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            for (int i = 0; i < 2; i++) new Thread(Work) { IsBackground = true, Name = "Eye Spy's sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)SpyNoise.Count) return;
                Samples samples = null;
                try { samples = SpySynth.Make((SpyNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<SpyNoise, Samples>((SpyNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<SpyNoise, Samples> one;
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

    /// <summary>The sounds themselves: paper, ink and a toy piano, made from nothing but sines and noise.</summary>
    public static class SpySynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        /// <summary>A few notes, one after another, on a toy piano.</summary>
        static Samples Tune(int[] notes, float gap, float ring, float seconds, float loud)
        {
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < notes.Length; i++)
                {
                    float d = t - i * gap, hz = HeistSynth.Hz(notes[i]);
                    if (d > 0) v += (Sin(hz * d) + Sin(hz * 2.76f * d) * 0.35f * Exp(-d * 14) + Sin(hz * 5.4f * d) * 0.18f * Exp(-d * 30)) * Exp(-d * ring) * Clamp01(d * 600);
                }
                return Drive(v * 0.7f);
            });
        }

        public static Samples Make(SpyNoise noise)
        {
            var hiss = new Hiss(9127 + (int)noise * 31);
            Filter a, b;
            float p = 0, q = 0;
            switch (noise)
            {
                case SpyNoise.Music: return new SpyMusic().Made;
                case SpyNoise.Tap: a = new Filter(2100, 1.6f); return HeistSynth.One(0.08f, 0.5f, t => { a.Run(hiss.Next()); return Drive((Sin(620 * t) * 0.8f + a.Band) * Exp(-t * 90)); });
                case SpyNoise.Stamp: // rubber on paper on a table
                    a = new Filter(1500, 0.9f); b = new Filter(240, 1f);
                    return HeistSynth.One(0.30f, 0.9f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(92 * t + 0.4f * (1 - Exp(-t * 50))) * Exp(-t * 24) * 1.8f + b.Low * Exp(-t * 30) * 1.4f + a.Band * (Exp(-t * 75) + 0.25f * Bump((t - 0.10f) / 0.12f)) * 0.8f); });
                case SpyNoise.Found: return Tune(new[] { 72, 76, 79, 84 }, 0.062f, 6.5f, 0.95f, 0.7f);
                case SpyNoise.Taken: return Tune(new[] { 67, 63 }, 0.12f, 7f, 0.7f, 0.6f);
                case SpyNoise.Blot: // a drop too many
                    a = new Filter(700, 2.2f);
                    return HeistSynth.One(0.42f, 0.85f, t =>
                    {
                        if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(380 + 1500 * Bump(t / 0.16f), 2.2f);
                        a.Run(hiss.Next());
                        p += (260 - 170 * Clamp01(t * 6)) / Synth.Rate;
                        q = Bump((t - 0.17f) / 0.09f) * Sin((430 + 900 * (t - 0.17f)) * t) * 0.5f;
                        return Drive(Sin(p) * Exp(-t * 16) * 1.3f + a.Band * Exp(-t * 13) * 1.5f + q);
                    });
                case SpyNoise.Card: a = new Filter(3200, 0.9f); return HeistSynth.One(0.13f, 0.6f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(1500 + 3600 * Clamp01(t * 12), 0.9f); a.Run(hiss.Next()); return a.Band * Bump(t / 0.075f) + Sin(310 * t) * Exp(-Math.Abs(t - 0.07f) * 160) * 0.7f; });
                default: return Tune(new[] { 79, 74, 79 }, 0.16f, 4.5f, 1.3f, 0.55f); // Ring
            }
        }
    }

    /// <summary>
    /// Sixteen bars for looking behind things on tiptoe: a walking bass, brushes, a vibraphone off the beat and a clarinet that
    /// thinks it knows where everything is.
    /// </summary>
    sealed class SpyMusic
    {
        const int Rate = 32000, Step = 5080, Bar = Step * 12, Bars = 16, Length = Bar * Bars; // three steps to a beat, 126 beats to the minute
        static readonly int[][] Walk =
        {
            new[] { 45, 48, 52, 48 }, new[] { 45, 43, 41, 40 }, new[] { 38, 41, 45, 41 }, new[] { 40, 44, 47, 44 }, new[] { 45, 48, 52, 51 }, new[] { 41, 45, 48, 45 }, new[] { 47, 51, 42, 45 }, new[] { 40, 47, 44, 40 },
            new[] { 48, 52, 43, 52 }, new[] { 49, 52, 46, 43 }, new[] { 50, 45, 41, 38 }, new[] { 43, 47, 50, 47 }, new[] { 48, 43, 40, 43 }, new[] { 45, 49, 52, 49 }, new[] { 38, 41, 40, 44 }, new[] { 45, 40, 45, 40 },
        };
        static readonly int[][] Chords =
        {
            new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 59, 62, 65 }, new[] { 56, 62, 64 }, new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 57, 63, 66 }, new[] { 56, 62, 64 },
            new[] { 55, 60, 64 }, new[] { 58, 61, 64 }, new[] { 57, 62, 65 }, new[] { 59, 62, 65 }, new[] { 55, 60, 64 }, new[] { 55, 61, 64 }, new[] { 57, 62, 65 }, new[] { 57, 60, 64 },
        };
        /// <summary>The tune: for every bar the step, the note, and for how many steps.</summary>
        static readonly int[][] Tune =
        {
            new int[0], new[] { 9, 76, 2, 11, 75, 1 }, new[] { 0, 77, 3, 3, 74, 2, 6, 69, 4 }, new[] { 0, 76, 3, 3, 71, 2, 6, 68, 4 },
            new[] { 0, 72, 2, 2, 71, 1, 3, 69, 3, 9, 76, 3 }, new[] { 0, 77, 2, 3, 76, 2, 5, 74, 1, 6, 72, 5 }, new[] { 0, 75, 3, 3, 78, 2, 5, 75, 1, 6, 71, 5 }, new[] { 0, 76, 5, 8, 77, 1, 9, 76, 2 },
            new[] { 0, 79, 3, 3, 76, 2, 5, 79, 1, 6, 84, 5 }, new[] { 0, 82, 3, 3, 79, 2, 6, 76, 5 }, new[] { 0, 81, 3, 3, 77, 2, 5, 74, 1, 6, 81, 3 }, new[] { 0, 79, 2, 3, 77, 2, 5, 74, 1, 6, 71, 5 },
            new[] { 0, 76, 3, 3, 72, 2, 6, 67, 4, 11, 72, 1 }, new[] { 0, 73, 3, 3, 76, 2, 6, 81, 5 }, new[] { 0, 77, 2, 3, 74, 2, 6, 76, 2, 9, 68, 2 }, new[] { 0, 69, 6 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(71);
        public readonly Samples Made;

        public SpyMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            // A small room
            foreach (var one in new[] { (1709, 0.30f), (2903, 0.24f), (4421, 0.18f), (6473, 0.12f), (9001, 0.08f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2; mix[to + 1] += room[i * 2] * one.Item2;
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

        /// <summary>A double bass, plucked.</summary>
        void Bass(int at, int note, float loud)
        {
            float hz = HeistSynth.Hz(note);
            int length = Step * 3;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, bend = t + 0.0009f * Exp(-t * 40);
                float v = Synth.Sin(hz * bend) + 0.45f * Synth.Sin(hz * 2 * bend) * Exp(-t * 9) + 0.22f * Synth.Sin(hz * 3 * bend) * Exp(-t * 14) + noise.Next() * 0.25f * Exp(-t * 220);
                Put(at + i, v * Exp(-t * 4.2f) * Math.Min(1, i / 90f) * Math.Min(1, (length - i) / 900f) * loud, 0.48f, 0.12f);
            }
        }

        /// <summary>A vibraphone.</summary>
        void Vibes(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.22f * Synth.Sin(hz * 4 * t) * Exp(-t * 16)) * Exp(-t * 4.5f) * (1 + 0.18f * Synth.Sin(5.2f * t)) * Math.Min(1, i / 50f) * Math.Min(1, (Rate - i) / 2000f) * loud, pan, 0.6f);
            }
        }

        /// <summary>A clarinet: only every other overtone.</summary>
        void Reed(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note - 12), p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, open = Math.Min(1, i / 700f) * Math.Min(1, (length - i) / 1100f);
                p += hz * (1 - 0.02f * Exp(-t * 45)) * (1 + 0.005f * Synth.Sin(5.1f * t) * Math.Min(1, t * 3)) / Rate;
                Put(at + i, (Synth.Sin(p) + 0.50f * open * Synth.Sin(3 * p) + 0.26f * open * Synth.Sin(5 * p) + 0.10f * open * Synth.Sin(7 * p) + noise.Next() * 0.02f) * open * loud, 0.58f, 0.45f);
            }
        }

        /// <summary>Brushes: swept, or tapped.</summary>
        void Brush(int at, int length, float loud, bool tap)
        {
            var f = new Filter(tap ? 3000 : 5200, 0.8f, Rate);
            for (int i = 0; i < length; i++) { float t = (float)i / Rate, k = (float)i / length; f.Run(noise.Next()); Put(at + i, f.Band * (tap ? Exp(-t * 26) : (float)Math.Sin(Math.PI * k)) * loud, 0.40f, 0.2f); }
        }

        void Play(int at, int bar)
        {
            for (int b = 0; b < 4; b++)
            {
                Bass(at + b * 3 * Step, Walk[bar][b], b % 2 == 0 ? 0.46f : 0.38f);
                Brush(at + b * 3 * Step, Step * 3, 0.05f, false);
                if (b % 2 == 1) Brush(at + b * 3 * Step, Rate / 5, 0.26f, true);
                Brush(at + (b * 3 + 2) * Step, Rate / 8, 0.09f, true);
            }
            foreach (int when in bar % 2 == 0 ? new[] { 5, 9 } : new[] { 3, 8 })
                for (int i = 0; i < 3; i++) Vibes(at + when * Step, Chords[bar][i], 0.085f, 0.28f + 0.12f * i);
            var tune = Tune[bar];
            for (int i = 0; i < tune.Length; i += 3) Reed(at + tune[i] * Step, tune[i + 1], tune[i + 2] * Step - 500, 0.13f);
        }
    }
}
