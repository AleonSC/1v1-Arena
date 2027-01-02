using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Hang
{
    /// <summary>What the night sounds like. The first two are the music, one on top of the other.</summary>
    public enum HangNoise { Bass, Horn, Rain, Wind, Throw, Snap, Swish, Whip, Kick, Tug, Wall, Slow, Crash, Sting, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class HangSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)HangNoise.Count];
        static readonly Queue<KeyValuePair<HangNoise, Samples>> made = new Queue<KeyValuePair<HangNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(HangNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)HangNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Hang Time sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)HangNoise.Count) return;
                Samples samples = null;
                try { samples = HangSynth.Make((HangNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<HangNoise, Samples>((HangNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<HangNoise, Samples> one;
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
    public static class HangSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // ---------------------------------------------------------------- the music: a trio in a cellar, in a hurry

        /// <summary>A beat, in samples; four to a bar. The short note comes two thirds of the way through it.</summary>
        const int Beat = 14400, Bars = 12, Whole = Beat * 4 * Bars;

        /// <summary>The bass walks: a minor blues in D, a note to a beat.</summary>
        static readonly int[,] walk =
        {
            { 38, 41, 45, 44 }, { 43, 46, 45, 40 }, { 38, 40, 41, 45 }, { 50, 48, 45, 44 },
            { 43, 46, 50, 48 }, { 46, 45, 43, 40 }, { 38, 45, 41, 45 }, { 38, 41, 45, 47 },
            { 46, 50, 53, 50 }, { 45, 49, 52, 46 }, { 38, 41, 43, 44 }, { 45, 43, 40, 37 },
        };

        /// <summary>What the horn plays over it: beat (in thirds), note, thirds that it lasts.</summary>
        static readonly int[,] tune =
        {
            { 5, 69, 1 }, { 6, 74, 5 }, { 11, 72, 1 }, { 12, 70, 2 }, { 14, 69, 1 }, { 15, 67, 2 }, { 17, 65, 1 }, { 18, 69, 6 },
            { 41, 69, 1 }, { 42, 74, 2 }, { 44, 77, 1 }, { 45, 76, 5 }, { 50, 74, 1 }, { 51, 74, 2 }, { 53, 72, 1 }, { 54, 70, 2 }, { 56, 67, 1 }, { 57, 70, 8 },
            { 77, 65, 1 }, { 78, 69, 5 }, { 83, 68, 1 }, { 84, 69, 2 }, { 86, 65, 1 }, { 87, 62, 6 },
            { 98, 77, 1 }, { 99, 81, 5 }, { 104, 79, 1 }, { 105, 77, 2 }, { 107, 74, 1 }, { 108, 73, 2 }, { 110, 76, 1 }, { 111, 79, 2 }, { 113, 73, 1 }, { 114, 74, 9 },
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

        /// <summary>A double bass, brushes on a snare, a cymbal, and a hi-hat on two and four.</summary>
        static Samples Bass()
        {
            var o = new float[Whole]; var random = new Hiss(5);
            for (int b = 0; b < Bars * 4; b++)
            {
                int at = b * Beat + (int)(random.Next() * 90f);
                float hz = HeistSynth.Hz(walk[b / 4, b % 4]), loud = b % 4 == 0 ? 1f : 0.86f;
                Put(o, Math.Max(0, at), 0.55f, t => loud * Clamp01(t * 260) * (Sin(hz * t + 0.10f * Sin(hz * 2f * t) * Exp(-t * 9f)) * Exp(-t * 3.4f) + 0.35f * Sin(hz * 2f * t) * Exp(-t * 6f) + 0.12f * Sin(hz * 3.01f * t) * Exp(-t * 12f)));
                void Cymbal(int when, float v)
                {
                    var f = new Filter(7600f, 0.7f); var hiss = new Hiss(b * 3 + when);
                    Put(o, when, 0.32f, t => { f.Run(hiss.Next()); return v * f.High * Exp(-t * 13f); });
                }
                Cymbal(b * Beat, b % 2 == 1 ? 0.20f : 0.13f);
                if (b % 2 == 1) Cymbal(b * Beat + Beat * 2 / 3, 0.12f);
                var brush = new Filter(2600f, 0.8f); var sweep = new Hiss(b + 900);
                bool back = b % 2 == 1;
                Put(o, b * Beat, 0.30f, t => { brush.Run(sweep.Next()); return brush.Band * (back ? 0.26f * Exp(-t * 11f) : 0.09f * Sin(Clamp01(t / 0.3f) * 0.5f)); });
            }
            return Done(o, 0.8f);
        }

        /// <summary>A trumpet with a mute in it.</summary>
        static Samples Horn()
        {
            var o = new float[Whole];
            for (int i = 0; i < tune.GetLength(0); i++)
            {
                float hz = HeistSynth.Hz(tune[i, 1]), lasts = tune[i, 2] * Beat / 3f / Rate;
                var tone = new Filter(1900f, 3.2f);
                float phase = 0f;
                Put(o, tune[i, 0] * Beat / 3, lasts + 0.12f, t =>
                {
                    float shake = Clamp01((t - 0.18f) * 3f) * 0.006f * Sin(5.4f * t), slide = -0.03f * Exp(-t * 40f);
                    phase += hz * (1f + shake + slide) / Rate;
                    float v = 0f;
                    for (int k = 1; k < 9; k++) v += Sin(phase * k) / (k < 3 ? 2.2f : k);
                    tone.Run(v);
                    float a = Clamp01(t * 45f) * (t < lasts ? 1f : Exp(-(t - lasts) * 40f)) * (0.75f + 0.25f * Exp(-t * 5f));
                    return a * (tone.Band * 0.8f + v * 0.12f);
                });
            }
            // A room round it
            int late = (int)(0.19f * Rate);
            for (int turn = 0; turn < 2; turn++) for (int i = 0; i < o.Length; i++) o[i] += 0.27f * o[(i - late + o.Length) % o.Length] * (turn == 0 ? 1f : 0.3f);
            return Done(o, 0.7f);
        }

        // ---------------------------------------------------------------- everything else

        public static Samples Make(HangNoise noise)
        {
            var hiss = new Hiss(201 + (int)noise * 13);
            Filter a, b;
            float phase = 0f;
            switch (noise)
            {
                case HangNoise.Bass: return Bass();
                case HangNoise.Horn: return Horn();
                case HangNoise.Rain:
                    a = new Filter(5200f, 0.6f); b = new Filter(900f, 0.6f);
                    float drop = 0f, ring = 0f;
                    return HeistSynth.Round(5f, 0.5f, t =>
                    {
                        float n = hiss.Next();
                        a.Run(n); b.Run(n);
                        if (hiss.Range(0f, 1f) < 0.0009f) { drop = hiss.Range(0.2f, 1f); ring = hiss.Range(1400f, 3600f); }
                        drop *= 0.9965f; phase += ring / Rate;
                        return a.High * 0.35f + b.Band * 0.35f + 0.30f * drop * Sin(phase);
                    });
                case HangNoise.Wind:
                    a = new Filter(420f, 1.1f);
                    return HeistSynth.Round(4f, 0.6f, t => { a.Tune(420f + 170f * Sin(t * 0.5f) + 70f * Sin(t * 1.25f), 1.1f); a.Run(hiss.Next()); return a.Band; });
                case HangNoise.Throw: // a reel that runs out, and a knock where it holds
                    a = new Filter(2500f, 1.4f);
                    return HeistSynth.One(0.34f, 0.7f, t => { a.Tune(1500f + 9000f * t, 1.4f); a.Run(hiss.Next()); phase += (240f + 1500f * t) / Rate; return a.Band * Exp(-t * 11f) * Clamp01(t * 200f) + 0.18f * Sin(phase) * Exp(-t * 18f) + (t > 0.1f ? 0.7f * Sin(180f * (t - 0.1f)) * Exp(-(t - 0.1f) * 60f) : 0f); });
                case HangNoise.Snap: // a string that breaks
                    a = new Filter(3200f, 1.2f);
                    return HeistSynth.One(0.6f, 0.85f, t => { a.Run(hiss.Next()); phase += (980f * Exp(-t * 5f) + 130f) / Rate; return a.High * Exp(-t * 90f) + 0.7f * Sin(phase + 0.3f * Sin(phase * 2f)) * Exp(-t * 7f); });
                case HangNoise.Swish: case HangNoise.Whip:
                    bool whip = noise == HangNoise.Whip;
                    a = new Filter(900f, 1.6f);
                    return HeistSynth.One(whip ? 0.32f : 0.42f, 0.6f, t => { a.Tune(whip ? 900f + 9000f * t : 500f + 3200f * Clamp01(t * 5f) - 3000f * t, 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 25f) * Exp(-t * (whip ? 10f : 8f)); });
                case HangNoise.Kick: // the fist of a B picture
                    a = new Filter(1500f, 0.8f);
                    return HeistSynth.One(0.5f, 0.95f, t => { a.Run(hiss.Next()); phase += (58f + 190f * Exp(-t * 34f)) / Rate; return Synth.Drive(2.2f * (Sin(phase) * Exp(-t * 11f) + a.Band * 1.3f * Exp(-t * 42f) + a.High * 0.5f * Exp(-t * 110f))); });
                case HangNoise.Tug:
                    a = new Filter(1900f, 2f);
                    return HeistSynth.One(0.45f, 0.8f, t => { a.Run(hiss.Next()); phase += (140f + 260f * t) / Rate; return Synth.Drive(1.6f * (Sin(phase + 0.25f * Sin(phase * 3f)) * Exp(-t * 9f) + a.Band * Exp(-t * 26f))); });
                case HangNoise.Wall:
                    a = new Filter(1100f, 0.9f);
                    return HeistSynth.One(0.25f, 0.6f, t => { a.Run(hiss.Next()); return Sin((90f - 90f * t) * t) * Exp(-t * 24f) + a.Band * 0.7f * Exp(-t * 32f); });
                case HangNoise.Slow: // everything holds its breath
                    a = new Filter(700f, 1.5f);
                    return HeistSynth.One(1.1f, 0.6f, t => { a.Tune(2600f - 2100f * Clamp01(t * 1.6f), 1.5f); a.Run(hiss.Next()); phase += (330f - 210f * Clamp01(t * 1.4f)) / Rate; return (a.Band * 0.5f + 0.7f * Sin(phase) + 0.3f * Sin(phase * 1.5f)) * Clamp01(t * 14f) * Exp(-t * 3f); });
                case HangNoise.Crash: // into the street
                    a = new Filter(700f, 0.7f); b = new Filter(3600f, 0.7f);
                    float bits = 0f;
                    return HeistSynth.One(1.8f, 1f, t =>
                    {
                        float n = hiss.Next();
                        a.Run(n); b.Run(n);
                        if (hiss.Range(0f, 1f) < 0.0022f) bits = hiss.Range(0.3f, 1f);
                        bits *= 0.997f; phase += (42f + 120f * Exp(-t * 16f)) / Rate;
                        return Synth.Drive(2f * (Sin(phase) * Exp(-t * 4.5f) + a.Band * 1.2f * Exp(-t * 5f) + b.Band * 0.7f * (Exp(-t * 14f) + bits * Exp(-t * 2.6f))));
                    });
                default: // the end of the reel: a low chord from the horns
                    a = new Filter(1300f, 1.2f);
                    float[] notes = { HeistSynth.Hz(38), HeistSynth.Hz(45), HeistSynth.Hz(53), HeistSynth.Hz(56), HeistSynth.Hz(61) };
                    return HeistSynth.One(3f, 0.8f, t =>
                    {
                        float v = 0f;
                        foreach (float hz in notes) for (int k = 1; k < 6; k++) v += Sin(hz * k * t * (1f + 0.0007f * k)) / k;
                        a.Tune(500f + 1500f * Clamp01(t * 6f) * Exp(-t * 1.1f), 1.2f); a.Run(v);
                        return a.Low * Clamp01(t * 30f) * Exp(-t * 1.3f);
                    });
            }
        }
    }
}
