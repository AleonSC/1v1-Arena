using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Showroom
{
    /// <summary>What the store sounds like at night. The first two are the music, one on top of the other.</summary>
    public enum ShowNoise { Tiptoe, Vibes, Room, Knock, Boot, Creak, Throw, Thump, Click, Charge, Wrong, Seen, Lights, Won, Lost, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class ShowSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ShowNoise.Count];
        static readonly Queue<KeyValuePair<ShowNoise, Samples>> made = new Queue<KeyValuePair<ShowNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ShowNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)ShowNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Floor Model sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)ShowNoise.Count) return;
                Samples samples = null;
                try { samples = ShowSynth.Make((ShowNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ShowNoise, Samples>((ShowNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ShowNoise, Samples> one;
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
    public static class ShowSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // ---------------------------------------------------------------- the music: on tiptoe

        /// <summary>A beat, in samples; four to a bar.</summary>
        const int Beat = 26000, Bars = 8, Whole = Beat * 4 * Bars;

        /// <summary>Plucked low: beat (in halves), note. In C minor, with a lot of nothing in between.</summary>
        static readonly int[,] pluck =
        {
            { 0, 36 }, { 2, 43 }, { 4, 39 }, { 6, 42 }, { 7, 43 }, { 8, 36 }, { 10, 43 }, { 12, 46 }, { 14, 45 }, { 15, 44 },
            { 16, 41 }, { 18, 48 }, { 20, 44 }, { 22, 47 }, { 23, 48 }, { 24, 43 }, { 26, 42 }, { 28, 41 }, { 30, 38 },
            { 32, 36 }, { 34, 43 }, { 36, 39 }, { 38, 42 }, { 39, 43 }, { 40, 36 }, { 42, 43 }, { 44, 46 }, { 46, 45 }, { 47, 44 },
            { 48, 44 }, { 50, 51 }, { 52, 43 }, { 54, 50 }, { 56, 36 }, { 59, 42 }, { 60, 43 },
        };

        /// <summary>A vibraphone over it, now and then.</summary>
        static readonly int[,] ring = { { 5, 75 }, { 6, 74 }, { 13, 72 }, { 14, 70 }, { 21, 77 }, { 22, 75 }, { 25, 74 }, { 27, 71 }, { 37, 75 }, { 38, 79 }, { 45, 78 }, { 46, 77 }, { 49, 75 }, { 51, 72 }, { 53, 74 }, { 55, 71 }, { 57, 72 } };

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
            for (int i = 0; i < o.Length; i++) o[i] = o[i] / peak * loud;
            return new Samples(o);
        }

        static Samples Tiptoe()
        {
            var o = new float[Whole];
            for (int i = 0; i < pluck.GetLength(0); i++)
            {
                float hz = HeistSynth.Hz(pluck[i, 1]);
                Put(o, pluck[i, 0] * Beat / 2, 0.7f, t => Clamp01(t * 300f) * (Sin(hz * t + 0.2f * Sin(hz * 2f * t) * Exp(-t * 12f)) * Exp(-t * 6f) + 0.4f * Sin(hz * 2f * t) * Exp(-t * 9f) + 0.2f * Sin(hz * 4.02f * t) * Exp(-t * 18f)));
            }
            for (int b = 0; b < Bars * 4; b++) // a block of wood, as quiet as can be
            {
                float hz = b % 2 == 0 ? 910f : 1220f, loud = b % 4 == 3 ? 0.16f : 0.09f;
                Put(o, b * Beat + Beat / 2, 0.09f, t => loud * Sin(hz * t) * Exp(-t * 60f));
            }
            return Done(o, 0.75f);
        }

        static Samples Vibes()
        {
            var o = new float[Whole];
            for (int i = 0; i < ring.GetLength(0); i++)
            {
                float hz = HeistSynth.Hz(ring[i, 1]);
                Put(o, ring[i, 0] * Beat / 2, 2.4f, t => Clamp01(t * 400f) * (0.8f + 0.2f * Sin(4.6f * t)) * (Sin(hz * t) * Exp(-t * 2f) + 0.24f * Sin(hz * 4f * t) * Exp(-t * 7f)));
            }
            return Done(o, 0.6f);
        }

        // ---------------------------------------------------------------- everything else

        /// <summary>Something wooden that is knocked: a few tones that don't fit each other, and a click.</summary>
        static float Wood(float t, float hz, float dull) => Exp(-t * dull) * Sin(hz * t) + 0.6f * Exp(-t * dull * 1.5f) * Sin(hz * 2.31f * t) + 0.35f * Exp(-t * dull * 2.2f) * Sin(hz * 3.87f * t);

        public static Samples Make(ShowNoise noise)
        {
            var hiss = new Hiss(301 + (int)noise * 13);
            Filter a, b;
            float phase = 0f;
            switch (noise)
            {
                case ShowNoise.Tiptoe: return Tiptoe();
                case ShowNoise.Vibes: return Vibes();
                case ShowNoise.Room: // a cooling system far away
                    a = new Filter(160f, 0.8f);
                    return HeistSynth.Round(4f, 0.35f, t => { a.Run(hiss.Next()); return a.Low + 0.15f * Sin(50f * t) + 0.06f * Sin(100f * t); });
                case ShowNoise.Knock: // a foot on parquet, and what it carries clatters
                    a = new Filter(2400f, 1f);
                    return HeistSynth.One(0.16f, 0.8f, t => { a.Run(hiss.Next()); return Wood(t, 190f, 34f) + 0.35f * a.Band * Exp(-t * 90f); });
                case ShowNoise.Boot:
                    a = new Filter(900f, 0.8f);
                    return HeistSynth.One(0.2f, 0.8f, t => { a.Run(hiss.Next()); return Sin((120f - 180f * t) * t) * Exp(-t * 30f) + a.Band * 0.7f * Exp(-t * 45f); });
                case ShowNoise.Creak: // a hinge that nobody has oiled
                    a = new Filter(1100f, 3f);
                    return HeistSynth.One(0.9f, 0.75f, t =>
                    {
                        float slip = 38f + 26f * Sin(1.3f * t) + 9f * Sin(3.1f * t);
                        phase += slip / Rate;
                        float saw = phase - (float)Math.Floor(phase);
                        a.Tune(820f + 420f * Sin(0.9f * t + 0.1f), 5f); a.Run(Exp(-saw * 9f) - 0.11f);
                        return a.Band * Clamp01(t * 14f) * Clamp01((0.9f - t) * 6f);
                    });
                case ShowNoise.Throw:
                    a = new Filter(800f, 1.3f);
                    return HeistSynth.One(0.4f, 0.5f, t => { a.Tune(500f + 1500f * Clamp01(t * 5f) - 1500f * t, 1.3f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 20f) * Exp(-t * 8f); });
                case ShowNoise.Thump: // a cushion lands, and something next to it falls over
                    a = new Filter(420f, 0.7f);
                    return HeistSynth.One(0.9f, 0.9f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = Sin((80f - 50f * t) * t) * Exp(-t * 16f) + a.Low * 1.4f * Exp(-t * 18f);
                        foreach (float s in new[] { 0.16f, 0.30f, 0.39f, 0.45f }) if (t > s) v += (0.75f - s) * Wood(t - s, 330f + 260f * s, 26f);
                        return v;
                    });
                case ShowNoise.Click:
                    return HeistSynth.One(0.07f, 0.6f, t => Sin(2300f * t) * Exp(-t * 160f) + (t > 0.018f ? 0.8f * Sin(1500f * (t - 0.018f)) * Exp(-(t - 0.018f) * 130f) : 0f) + 0.3f * hiss.Next() * Exp(-t * 300f));
                case ShowNoise.Charge:
                    return HeistSynth.One(0.6f, 0.5f, t => { float hz = t < 0.14f ? 440f : t < 0.28f ? 554f : 659f; phase += hz / Rate; return (Sin(phase) + 0.2f * Sin(phase * 2f)) * Clamp01(t * 60f) * Exp(-Math.Max(0f, t - 0.28f) * 9f); });
                case ShowNoise.Wrong: // two horns that think little of it
                    a = new Filter(900f, 1.4f);
                    return HeistSynth.One(0.9f, 0.7f, t =>
                    {
                        float hz = t < 0.3f ? 185f : 139f - 22f * Clamp01((t - 0.3f) * 1.4f), v = 0f;
                        phase += hz / Rate;
                        for (int k = 1; k < 8; k++) v += Sin(phase * k) / k;
                        a.Run(v);
                        return a.Low * Clamp01(t * 50f) * (t > 0.24f && t < 0.3f ? 0.15f : 1f) * Clamp01((0.9f - t) * 7f);
                    });
                case ShowNoise.Seen: // the light falls on you
                    return HeistSynth.One(0.8f, 0.55f, t => { float v = 0f; foreach (float hz in new[] { 1046f, 1108f, 1480f }) v += Sin(hz * t * (1f + 0.002f * Sin(6f * t))); return v * Clamp01(t * 90f) * Exp(-t * 6f); });
                case ShowNoise.Lights: // a big switch, and the hum dies
                    a = new Filter(700f, 0.8f);
                    return HeistSynth.One(1.4f, 0.9f, t => { a.Run(hiss.Next()); phase += 100f * Exp(-t * 1.6f) / Rate; return Wood(t, 95f, 16f) + a.Band * Exp(-t * 50f) + 0.35f * (Sin(phase) + 0.5f * Sin(phase * 3f)) * Exp(-t * 3f); });
                default:
                    bool won = noise == ShowNoise.Won;
                    float[] notes = won ? new[] { 60f, 64f, 67f, 72f, 76f } : new[] { 60f, 59f, 58f, 57f, 51f };
                    b = new Filter(2000f, 0.8f);
                    return HeistSynth.One(2.4f, 0.75f, t =>
                    {
                        float v = 0f, step = won ? 0.13f : 0.24f;
                        for (int i = 0; i < notes.Length; i++)
                        {
                            float at = t - i * step;
                            if (at <= 0f) continue;
                            float hz = HeistSynth.Hz((int)notes[i]);
                            v += Clamp01(at * 300f) * (Sin(hz * at) + 0.4f * Sin(hz * 2f * at) * Exp(-at * 6f) + 0.2f * Sin(hz * 4f * at) * Exp(-at * 12f)) * Exp(-at * (won ? 2f : i == 4 ? 1.8f : 7f));
                        }
                        b.Run(v);
                        return b.Low;
                    });
            }
        }
    }
}
