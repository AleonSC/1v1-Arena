using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Cosplay
{
    public enum CosplayNoise { Crowd, Music, Shutter, Found, Taken, Wrong, Chime, Focus, Tick, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class CosplaySounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CosplayNoise.Count];
        static readonly Queue<KeyValuePair<CosplayNoise, Samples>> made = new Queue<KeyValuePair<CosplayNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CosplayNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CosplayNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            for (int i = 0; i < 2; i++) new Thread(Work) { IsBackground = true, Name = "Say Cheese's sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CosplayNoise.Count) return;
                Samples samples = null;
                try { samples = CosplaySynth.Make((CosplayNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CosplayNoise, Samples>((CosplayNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CosplayNoise, Samples> one;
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

    /// <summary>The sounds themselves, made from nothing but sines and noise: a full hall, a phone, and the loudspeakers.</summary>
    public static class CosplaySynth
    {
        const int Rate = 32000;
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        /// <summary>A few notes one after another, soft as a phone's.</summary>
        static Samples Bells(int[] notes, float gap, float ring, float seconds, float loud, float bright = 0.25f)
        {
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < notes.Length; i++)
                {
                    float d = t - i * gap, hz = HeistSynth.Hz(notes[i]);
                    if (d > 0) v += (Sin(hz * d) + Sin(hz * 2 * d) * bright * Exp(-d * 9) + Sin(hz * 4.02f * d) * bright * 0.6f * Exp(-d * 22)) * Exp(-d * ring) * Clamp01(d * 400);
                }
                return Drive(v * 0.65f) * Clamp01((seconds - t) * 30);
            });
        }

        public static Samples Make(CosplayNoise noise)
        {
            var hiss = new Hiss(5113 + (int)noise * 37);
            Filter a, b;
            switch (noise)
            {
                case CosplayNoise.Crowd: return Crowd();
                case CosplayNoise.Music: return new CosplayMusic().Made;
                case CosplayNoise.Shutter: // two leaves of a shutter that no phone has
                    a = new Filter(3400, 1.1f); b = new Filter(900, 1.4f);
                    return HeistSynth.One(0.20f, 0.85f, t =>
                    {
                        float w = hiss.Next(), d = t - 0.075f; a.Run(w); b.Run(w);
                        float k = Exp(-t * 130) + (d > 0 ? 0.8f * Exp(-d * 95) : 0);
                        return Drive((a.Band * 1.7f + b.Band * 1.1f) * k + Sin(1650 * t) * 0.25f * Exp(-t * 190));
                    });
                case CosplayNoise.Found: return Bells(new[] { 76, 81, 85, 88 }, 0.07f, 5.5f, 1.1f, 0.7f);
                case CosplayNoise.Taken: return Bells(new[] { 69, 64 }, 0.13f, 6.5f, 0.8f, 0.6f, 0.4f);
                case CosplayNoise.Wrong: return HeistSynth.One(0.34f, 0.7f, t => { float d = t < 0.15f ? t : t - 0.15f; return Drive((Sin(147 * t) + 0.5f * Sin(294.7f * t) + 0.35f * Sin(441 * t)) * Clamp01(d * 200) * Clamp01((0.12f - d) * 60) * 1.3f); });
                case CosplayNoise.Chime: // before somebody speaks in a department store
                    return Bells(new[] { 79, 76, 72, 67 }, 0.34f, 2.6f, 2.6f, 0.6f, 0.15f);
                case CosplayNoise.Focus: return HeistSynth.One(0.13f, 0.5f, t => { float d = t < 0.065f ? t : t - 0.065f; return Sin(2093 * t) * Clamp01(d * 500) * Clamp01((0.045f - d) * 200); });
                default: return HeistSynth.One(0.03f, 0.5f, t => Sin(1900 * t) * Exp(-t * 260)); // Tick
            }
        }

        /// <summary>Thousands of people from above: many voices nobody could make out, feet, and now and then a cheer. It goes round.</summary>
        static Samples Crowd()
        {
            const int seconds = 12, length = Rate * seconds, over = Rate; // the end is faded into the start
            var mix = new float[length * 2];
            var raw = new float[(length + over) * 2];
            var dice = new System.Random(40);
            float Roll() => (float)dice.NextDouble();
            for (int side = 0; side < 2; side++)
            {
                var hiss = new Hiss(811 + side * 53);
                Filter low = new Filter(230, 0.8f, Rate), mid = new Filter(520, 0.9f, Rate), high = new Filter(1500, 0.7f, Rate);
                float slow = Roll() * 9f;
                for (int i = 0; i < length + over; i++)
                {
                    float t = (float)i / Rate, w = hiss.Next();
                    low.Run(w); mid.Run(w); high.Run(w);
                    float swell = 0.85f + 0.15f * Sin(0.21f * t + slow) + 0.08f * Sin(0.47f * t + slow * 2);
                    raw[i * 2 + side] = (low.Band * 0.55f + mid.Band * 0.75f + high.Band * 0.20f) * swell * 0.5f;
                }
            }
            // Voices: a hum with two of a mouth's hollows, in short words. Each is somewhere from left to right.
            for (int n = 0; n < 150; n++)
            {
                float hz = Roll() < 0.5f ? 95 + 60 * Roll() : 170 + 110 * Roll(), pan = Roll(), loud = 0.030f + 0.075f * Roll() * Roll(), p = 0;
                int at = (int)(Roll() * (length - 1));
                Filter one = new Filter(420 + 380 * Roll(), 5f, Rate), two = new Filter(1000 + 1100 * Roll(), 6f, Rate);
                int words = 2 + dice.Next(6);
                for (int k = 0; k < words; k++)
                {
                    int long_ = (int)(Rate * (0.09f + 0.16f * Roll()));
                    float bend = 0.92f + 0.2f * Roll(), to = 0.92f + 0.2f * Roll();
                    one.Tune(350 + 480 * Roll(), 5f); two.Tune(900 + 1300 * Roll(), 6f);
                    for (int i = 0; i < long_; i++)
                    {
                        float q = (float)i / long_;
                        p += hz * (bend + (to - bend) * q) / Rate; p -= (int)p;
                        float buzz = (1 - 2 * p) * (float)Math.Sin(Math.PI * q);
                        one.Run(buzz); two.Run(buzz);
                        int j = (at + i) % length * 2;
                        float v = (one.Band + two.Band * 0.6f) * loud;
                        raw[j] += v * (1 - pan); raw[j + 1] += v * pan;
                    }
                    at += long_ + (int)(Rate * 0.06f * Roll());
                }
            }
            for (int i = 0; i < length * 2; i++) mix[i] = raw[i];
            for (int i = 0; i < over * 2; i++) { float k = (float)i / (over * 2); mix[i] = raw[i] * (float)Math.Sqrt(k) + raw[length * 2 + i] * (float)Math.Sqrt(1 - k); }
            float peak = 1e-4f;
            foreach (float v in mix) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.8f / peak;
            return new Samples(mix, 2, Rate);
        }
    }

    /// <summary>What plays in the hall: sixteen bars of bright, bouncing electronic pop, 124 beats to the minute, from loudspeakers far too high up.</summary>
    sealed class CosplayMusic
    {
        const int Rate = 32000, Step = 3871, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        static readonly int[][] Chords = { new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 55, 59, 62, 64 }, new[] { 52, 55, 59, 62 }, new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 67 }, new[] { 48, 55, 60, 64 }, new[] { 55, 59, 62, 67 } };
        static readonly int[] Roots = { 33, 29, 31, 28, 33, 29, 36, 31 };
        /// <summary>The tune: for every bar the step, the note, and for how many steps.</summary>
        static readonly int[][] Tune =
        {
            new[] { 0, 76, 3, 3, 79, 3, 6, 81, 4, 12, 79, 2, 14, 76, 2 }, new[] { 0, 72, 3, 3, 76, 3, 6, 77, 6, 14, 76, 2 }, new[] { 0, 74, 3, 3, 79, 3, 6, 83, 4, 12, 81, 2, 14, 79, 2 }, new[] { 0, 76, 6, 8, 74, 2, 10, 71, 4 },
            new[] { 0, 76, 3, 3, 79, 3, 6, 81, 4, 12, 84, 2, 14, 83, 2 }, new[] { 0, 81, 3, 3, 79, 3, 6, 77, 6, 14, 79, 2 }, new[] { 0, 84, 3, 3, 79, 3, 6, 76, 4, 12, 79, 2, 14, 84, 2 }, new[] { 0, 83, 4, 6, 81, 2, 8, 79, 6 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(23);
        public readonly Samples Made;

        public CosplayMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            // A very big room
            foreach (var one in new[] { (2311, 0.32f), (4703, 0.30f), (7919, 0.24f), (12007, 0.18f), (17911, 0.12f), (25601, 0.08f) })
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

        void Kick(int at) { float p = 0; for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; p += (48 + 130 * Exp(-t * 42)) / Rate; Put(at + i, Synth.Sin(p) * Exp(-t * 13) * 0.85f, 0.5f, 0.05f); } }

        void Clap(int at)
        {
            var f = new Filter(1700, 1.1f, Rate);
            for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.Band * (Exp(-t * 26) + (t > 0.012f ? Exp(-(t - 0.012f) * 120) : 0)) * 0.55f, 0.52f, 0.7f); }
        }

        void Hat(int at, float loud) { var f = new Filter(8200, 0.8f, Rate); for (int i = 0; i < Rate / 16; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.Band * Exp(-t * 75) * loud, 0.6f, 0.2f); } }

        void Bass(int at, int note, int length)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            var f = new Filter(500, 1.2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz / Rate; p -= (int)p;
                f.Run(2 * p - 1);
                Put(at + i, (f.Low * 0.55f + 0.5f * Synth.Sin(hz * t)) * Math.Min(1, i / 60f) * Math.Min(1, (length - i) / 500f) * 0.42f, 0.5f, 0.04f);
            }
        }

        /// <summary>A plucked chord, a bit out of tune with itself.</summary>
        void Stab(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note), p = 0, q = 0.4f;
            var f = new Filter(2600, 0.9f, Rate);
            for (int i = 0; i < Rate / 3; i++)
            {
                float t = (float)i / Rate;
                p += hz * 1.004f / Rate; p -= (int)p; q += hz * 0.996f / Rate; q -= (int)q;
                f.Run(p + q - 1);
                Put(at + i, f.Low * Exp(-t * 11) * Math.Min(1, i / 40f) * Math.Min(1, (Rate / 3 - i) / 600f) * loud, pan, 0.6f);
            }
        }

        void Lead(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz * (1 + 0.004f * Synth.Sin(5.6f * t) * Math.Min(1, t * 4)) / Rate; p -= (int)p;
                Put(at + i, ((p < 0.5f ? 1 : -1) * 0.45f + Synth.Sin(p) * 0.6f) * Exp(-t * 2.2f) * Math.Min(1, i / 120f) * Math.Min(1, (length - i) / 700f) * loud, 0.46f, 0.7f);
            }
        }

        void Play(int at, int bar)
        {
            int c = bar % 8;
            for (int b = 0; b < 4; b++)
            {
                Kick(at + b * 4 * Step);
                if (b % 2 == 1) Clap(at + b * 4 * Step);
                Hat(at + (b * 4 + 2) * Step, 0.24f); Hat(at + (b * 4 + 3) * Step, 0.09f);
                Bass(at + (b * 4 + 2) * Step, Roots[c] + (b == 3 ? 12 : 0), Step * 2 - 200);
            }
            foreach (int when in new[] { 0, 3, 6, 10, 13 })
                for (int i = 0; i < 4; i++) Stab(at + when * Step, Chords[c][i], 0.075f, 0.25f + 0.16f * i);
            if (bar < 4) return; // the tune comes in later
            var tune = Tune[c];
            for (int i = 0; i < tune.Length; i += 3) Lead(at + tune[i] * Step, tune[i + 1], tune[i + 2] * Step - 300, 0.10f);
        }
    }
}
