using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Buzz
{
    /// <summary>Works all of them out in the background the first time they are needed, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class BuzzSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)BuzzNoise.Count];
        static readonly Queue<KeyValuePair<BuzzNoise, Samples>> made = new Queue<KeyValuePair<BuzzNoise, Samples>>();
        static readonly Queue<BuzzNoise> wanted = new Queue<BuzzNoise>();
        static readonly bool[] asked = new bool[(int)BuzzNoise.Count];
        static int left;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(BuzzNoise noise) => clips[(int)noise];

        /// <summary>Only what can be heard in that map: a tune takes a while to work out.</summary>
        public static void Prepare(BuzzSetting setting)
        {
            lock (wanted)
            {
                void Want(BuzzNoise n) { if (asked[(int)n]) return; asked[(int)n] = true; wanted.Enqueue(n); left++; }
                for (int i = 0; i < 3; i++) Want(setting.Tune + i);
                for (var n = BuzzNoise.Rotor; n <= BuzzNoise.Finish; n++) Want(n);
                Want(setting.Call); Want(setting.Hit);
                foreach (var h in setting.Hums) Want(h.Noise);
                if (wanted.Count == 0) return;
            }
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Buzz Off sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                BuzzNoise n;
                lock (wanted) { if (wanted.Count == 0) return; n = wanted.Dequeue(); }
                Samples samples = null;
                try { samples = BuzzSynth.Make(n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<BuzzNoise, Samples>(n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<BuzzNoise, Samples> one;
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
    public static partial class BuzzSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // ---------------------------------------------------------------- the music

        /// <summary>An eighth, in samples; six to a bar.</summary>
        const int Eighth = 6900, Bars = 32, Whole = Eighth * 6 * Bars;

        // Leontovych's old carol of the bells is what it starts from. A bar is six eighths: a note's number, or 0 to let the last one ring.
        static readonly int[][] tune =
        {
            new[] { 82, 0, 81, 82, 79, 0 },                                                                                                     // the bells: four notes that go round and round
            new[] { 86, 0, 86, 84, 82, 0 }, new[] { 84, 0, 84, 82, 81, 0 }, new[] { 82, 0, 82, 81, 79, 0 }, new[] { 81, 0, 81, 79, 78, 0 },     // down by steps
            new[] { 91, 0, 91, 89, 87, 0 }, new[] { 89, 0, 89, 87, 86, 0 }, new[] { 87, 0, 87, 86, 84, 0 }, new[] { 86, 0, 84, 82, 81, 0 },     // the same, higher
            new[] { 79, 81, 82, 84, 86, 84 }, new[] { 86, 84, 82, 81, 79, 81 }, new[] { 82, 84, 86, 87, 89, 87 }, new[] { 86, 84, 82, 81, 78, 81 }, // running
        };
        static readonly int[] song = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 9, 10, 0, 0 };
        // The bass, and the two notes on top of it, for every bar.
        static readonly int[,] chords =
        {
            { 43, 58, 62 }, { 43, 58, 62 }, { 43, 58, 62 }, { 43, 58, 62 }, { 43, 58, 62 }, { 41, 57, 60 }, { 39, 55, 58 }, { 38, 54, 57 },
            { 43, 58, 62 }, { 41, 57, 60 }, { 39, 55, 58 }, { 38, 54, 57 }, { 36, 55, 60 }, { 39, 55, 58 }, { 38, 54, 57 }, { 38, 54, 60 },
            { 43, 58, 62 }, { 41, 57, 60 }, { 39, 55, 58 }, { 38, 54, 57 }, { 36, 55, 63 }, { 41, 57, 60 }, { 36, 55, 60 }, { 38, 54, 57 },
            { 43, 58, 62 }, { 43, 58, 62 }, { 46, 58, 62 }, { 38, 54, 60 }, { 43, 58, 62 }, { 39, 55, 58 }, { 43, 58, 62 }, { 38, 54, 57 },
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
            for (int i = 0; i < o.Length; i++) o[i] = Drive(o[i] / peak * 1.5f) * loud;
            return new Samples(o);
        }

        /// <summary>A music box and small bells.</summary>
        static Samples Bells()
        {
            var o = new float[Whole];
            void Note(int at, int note, float loud, float ring)
            {
                float hz = HeistSynth.Hz(note);
                Put(o, at, ring, t => loud * Clamp01(t * 900) * (Sin(hz * t) * Exp(-t * 3.4f) + 0.42f * Sin(hz * 3.01f * t) * Exp(-t * 8f) + 0.20f * Sin(hz * 5.43f * t) * Exp(-t * 14f) + 0.12f * Sin(hz * 0.5f * t) * Exp(-t * 3f)));
            }
            for (int b = 0; b < Bars; b++)
            {
                var bar = tune[song[b]];
                for (int e = 0; e < 6; e++)
                {
                    if (bar[e] == 0) continue;
                    int at = (b * 6 + e) * Eighth;
                    Note(at, bar[e], e == 0 ? 0.62f : 0.46f, 1.4f);
                    if (b >= 8 && b < 16) Note(at, bar[e] - 12, 0.22f, 1.1f);
                }
                if (b >= 4 && b % 2 == 0) Note(b * 6 * Eighth, chords[b, 2] + 24, 0.3f, 2.2f);
            }
            return Done(o, 0.72f);
        }

        /// <summary>Plucked bass, and short bowed strings that never stop.</summary>
        static Samples Strings()
        {
            var o = new float[Whole];
            for (int b = 0; b < Bars; b++)
                for (int e = 0; e < 6; e++)
                {
                    int at = (b * 6 + e) * Eighth;
                    if (e == 0 || e == 3 || e == 5 && b % 4 == 3)
                    {
                        float hz = HeistSynth.Hz(chords[b, 0] + (e == 5 ? 12 : 0)); var low = new Filter(700, 1f);
                        Put(o, at, 0.55f, t => { low.Tune(140 + 1000 * Exp(-t * 11), 1.1f); low.Run(HeistSynth.Saw(hz * t) * 0.6f + Sin(hz * t)); return low.Low * Exp(-t * 4.6f) * Clamp01(t * 400) * 0.95f; });
                    }
                    for (int k = 1; k < 3; k++)
                    {
                        float hz = HeistSynth.Hz(chords[b, k]), loud = e == 0 ? 0.34f : e % 2 == 0 ? 0.24f : 0.17f; var low = new Filter(1500, 0.8f);
                        Put(o, at, 0.17f, t => { low.Run(HeistSynth.Saw(hz * 0.997f * t) + HeistSynth.Saw(hz * 1.004f * t + 0.3f)); return low.Low * loud * Clamp01(t * 90) * Clamp01((0.17f - t) * 22); });
                    }
                }
            return Done(o, 0.75f);
        }

        /// <summary>Drums, and sleigh bells on every eighth.</summary>
        static Samples Drums()
        {
            var o = new float[Whole]; var hiss = new Hiss(77);
            for (int b = 0; b < Bars; b++)
                for (int e = 0; e < 6; e++)
                {
                    int at = (b * 6 + e) * Eighth;
                    if (e == 0 || e == 4 && b % 2 == 1) { float p = 0; Put(o, at, 0.3f, t => { p += (50 + 130 * Exp(-t * 44)) / Rate; return Drive(Sin(p) * 1.7f) * Exp(-t * 11); }); }
                    if (e == 3 || b % 8 == 7 && e >= 3) { var f = new Filter(2100, 0.8f); float loud = e == 3 ? 0.75f : 0.5f; Put(o, at, 0.2f, t => { f.Run(hiss.Next()); return (f.Band * 0.9f * Exp(-t * 21) + Sin(188 * t) * 0.5f * Exp(-t * 32)) * loud; }); }
                    var high = new Filter(8600, 1.1f); float shake = e % 3 == 0 ? 0.24f : 0.13f;
                    Put(o, at, 0.14f, t => { high.Run(hiss.Next()); return (high.Band * Exp(-t * 34) + (Sin(4130 * t) + Sin(5470 * t) * 0.8f + Sin(6890 * t) * 0.6f) * 0.22f * Exp(-t * 26)) * shake * Clamp01(t * 260); });
                }
            return Done(o, 0.8f);
        }

        // ---------------------------------------------------------------- the rest

        public static Samples Make(BuzzNoise noise)
        {
            var hiss = new Hiss(1301 + (int)noise * 37);
            var there = There(noise, hiss);
            if (there != null) return there;
            Filter a, b;
            float p = 0;
            switch (noise)
            {
                case BuzzNoise.Bells: return Bells();
                case BuzzNoise.Strings: return Strings();
                case BuzzNoise.Drums: return Drums();

                // ---- All the time
                case BuzzNoise.Rotor: // four small motors that nearly agree
                    a = new Filter(1900, 0.8f); b = new Filter(5200, 1.2f);
                    return HeistSynth.Round(2f, 0.55f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 4; i++) { float hz = 214 + 2.5f * i + (i % 2) * 1.5f; v += HeistSynth.Saw(hz * t + i * 0.27f) * 0.5f + Sin(hz * 2 * t + i * 0.1f) * 0.7f + Sin(hz * 6 * t) * 0.16f; }
                        a.Run(v * 0.5f); b.Run(hiss.Next());
                        return a.Low + b.Band * 0.16f;
                    });
                case BuzzNoise.Rush: // the boost
                    a = new Filter(1300, 1.3f); b = new Filter(3900, 1f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(); a.Tune(1300 + 260 * Sin(t * 1.5f), 1.3f); a.Run(w); b.Run(w); return a.Band + b.Band * 0.6f + HeistSynth.Saw(322 * t) * 0.10f; });
                case BuzzNoise.Wind:
                    a = new Filter(520, 0.8f); b = new Filter(1700, 0.7f);
                    return HeistSynth.Round(4f, 0.6f, t => { float w = hiss.Next(); a.Tune(520 + 120 * Sin(t / 4f) + 60 * Sin(t * 3 / 4f), 0.8f); a.Run(w); b.Run(w); return a.Band + b.Band * 0.25f; });
                case BuzzNoise.Train: // puffs, wheels on the joints, and a small motor
                    a = new Filter(900, 0.9f); b = new Filter(2800, 2f);
                    return HeistSynth.Round(1.92f, 0.6f, t =>
                    {
                        float w = hiss.Next(), k = t % 0.24f, j = (t + 0.05f) % 0.48f, l = (t + 0.13f) % 0.48f; int n = (int)(t / 0.24f) % 4;
                        a.Run(w); b.Run(w);
                        return a.Band * Exp(-k * 15) * Clamp01(k * 90) * (n == 0 ? 1.1f : 0.75f) + b.Band * (Exp(-j * 80) + 0.7f * Exp(-l * 80)) * 0.8f + Sin(96 * t) * 0.10f;
                    });
                case BuzzNoise.Fire:
                {
                    a = new Filter(300, 0.8f); b = new Filter(2300, 1.4f);
                    var when = new float[46]; var loud = new float[46]; var dice = new System.Random(5);
                    for (int i = 0; i < when.Length; i++) { when[i] = (float)dice.NextDouble() * 5.8f; loud[i] = (float)Math.Pow(dice.NextDouble(), 3); }
                    return HeistSynth.Round(6f, 0.6f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w);
                        for (int i = 0; i < when.Length; i++) { float k = t - when[i]; if (k > 0 && k < 0.05f) v += Exp(-k * (130 + 900 * loud[i])) * (0.25f + loud[i]); }
                        b.Run(w * v);
                        return a.Band * 0.5f * (1 + 0.3f * Sin(t * 2 / 6f)) + b.Band * 1.6f + w * v * 0.2f;
                    });
                }
                case BuzzNoise.Fan:
                    a = new Filter(420, 0.8f); b = new Filter(1500, 0.8f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.4f) * (0.8f + 0.35f * Sin(2 * t)) + (Sin(100 * t) + 0.5f * Sin(200 * t) + 0.25f * Sin(300 * t)) * 0.22f; });
                case BuzzNoise.Purr:
                    a = new Filter(160, 1.2f); b = new Filter(620, 1.2f);
                    return HeistSynth.Round(2.4f, 0.75f, t =>
                    {
                        float w = hiss.Next(), breath = t % 1.2f < 0.6f ? 1f : 0.72f, beat = (float)Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * 25 * t), 3);
                        a.Run(w); b.Run(w);
                        return (a.Band * 1.5f + b.Band * 0.4f) * beat * breath;
                    });

                // ---- Things that happen
                case BuzzNoise.Hoop: // charge: up it goes
                    return HeistSynth.One(0.9f, 0.6f, t =>
                    {
                        float v = 0; int[] notes = { 79, 86, 91, 98 };
                        for (int i = 0; i < 4; i++) { float k = t - i * 0.045f, hz = HeistSynth.Hz(notes[i]); if (k > 0) v += (Sin(hz * k + 0.7f * Exp(-k * 9) * Sin(hz * 2 * k)) + 0.3f * Sin(hz * 3 * k) * Exp(-k * 9)) * Exp(-k * 5.5f) * Clamp01(k * 500) * 0.5f; }
                        return v;
                    });
                case BuzzNoise.Crash: // plastic and small screws
                    a = new Filter(1700, 1.4f); b = new Filter(5200, 1f);
                    return HeistSynth.One(0.8f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0; a.Run(w); b.Run(w);
                        for (int i = 0; i < 7; i++) { float k = t - 0.06f - 0.071f * i - 0.008f * i * i; if (k > 0) v += (Sin((2100 + 690 * (i * 3 % 7)) * k) + 0.6f * Sin((3300 + 410 * (i * 5 % 7)) * k)) * Exp(-k * 65) * 0.34f; }
                        return Drive((Sin(150 * t + 1.5f * Exp(-t * 30)) * Exp(-t * 24) + a.Band * Exp(-t * 26) * 1.4f + b.Band * Exp(-t * 40) * 0.7f) * 1.6f) + v;
                    });
                case BuzzNoise.Scrape:
                    a = new Filter(2700, 3f); b = new Filter(900, 1.4f);
                    return HeistSynth.One(0.28f, 0.7f, t => { float w = hiss.Next(); a.Tune(3000 - 3200 * t, 3f); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.8f) * Clamp01(t * 120) * Exp(-t * 13) * (0.7f + 0.3f * Sin(74 * t)); });
                case BuzzNoise.Bump:
                    a = new Filter(1300, 1.2f);
                    return HeistSynth.One(0.3f, 0.85f, t => { a.Run(hiss.Next()); return Sin(210 * t) * Exp(-t * 26) + Sin(1240 * t) * Exp(-t * 46) * 0.5f + a.Band * Exp(-t * 30); });
                case BuzzNoise.Shave: // something goes by, very close
                    a = new Filter(1800, 2f);
                    return HeistSynth.One(0.34f, 0.6f, t => { float k = t / 0.34f; a.Tune(3400 - 2500 * k, 2f); a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.7)), 2); });
                case BuzzNoise.Tow:
                    return HeistSynth.One(0.6f, 0.4f, t => { p += (380 + 900 * t) / Rate; return (Sin(p) + 0.5f * Sin(p * 2.01f)) * Clamp01(t * 12) * Clamp01((0.6f - t) * 5) * (0.6f + 0.4f * Sin(23 * t)); });
                case BuzzNoise.Drip:
                    a = new Filter(700, 1f);
                    return HeistSynth.One(0.6f, 0.8f, t => { p += (300 + 900 * Clamp01(t * 5) + 300 * t) / Rate; a.Run(hiss.Next()); return Sin(p) * Exp(-t * 13) + a.Band * Exp(-t * 18) * 0.8f + (t > 0.15f ? HeistSynth.Saw(60 * t) * (Hash((int)(t * 90)) > 0.55f ? 0.3f : 0f) * Exp(-(t - 0.15f) * 5) : 0f); });
                case BuzzNoise.Meow: // short, and not amused
                    a = new Filter(1100, 3f); b = new Filter(2600, 3f);
                    return HeistSynth.One(0.62f, 0.75f, t =>
                    {
                        float k = t / 0.62f, hz = 430 + 330 * (float)Math.Sin(Math.PI * Math.Min(1, k * 1.25)) - 130 * k;
                        p += hz / Rate;
                        float v = HeistSynth.Saw(p) * 0.6f + Sin(p) + hiss.Next() * 0.06f;
                        a.Tune(700 + 1100 * (float)Math.Sin(Math.PI * Math.Min(1, k * 1.15)), 3f); a.Run(v); b.Run(v);
                        return (a.Band + b.Band * 0.35f) * Clamp01(t * 16) * Clamp01((0.62f - t) * 8);
                    });
                case BuzzNoise.Swat:
                    a = new Filter(420, 1f); b = new Filter(1500, 1.2f);
                    return HeistSynth.One(0.4f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(92 * t) * Exp(-t * 20) + a.Band * Exp(-t * 17) * 1.5f + b.Band * Exp(-t * 40); });
                case BuzzNoise.Back: // switched on again
                    return HeistSynth.One(0.34f, 0.4f, t => { float hz = t < 0.09f ? 660 : t < 0.18f ? 880 : 1320; p += hz / Rate; return Drive(Sin(p) * 2.2f) * 0.6f * Clamp01((0.34f - t) * 14); });
                case BuzzNoise.Lap: // a hotel's bell
                    return HeistSynth.One(1.8f, 0.6f, t => { float v = 0; for (int i = 0; i < 2; i++) { float k = t - 0.19f * i; if (k > 0) v += (Sin(1568 * k) + 0.6f * Sin(3140 * k) * Exp(-k * 4) + 0.4f * Sin(4230 * k) * Exp(-k * 9)) * Exp(-k * 3.2f) * Clamp01(k * 900); } return v; });
                case BuzzNoise.Finish:
                    a = new Filter(2600, 0.8f);
                    return HeistSynth.One(2.4f, 0.75f, t =>
                    {
                        float v = 0; int[] notes = { 67, 70, 74, 79, 82 }; float[] at = { 0f, 0.13f, 0.26f, 0.39f, 0.65f };
                        for (int i = 0; i < 5; i++) { float k = t - at[i], hz = HeistSynth.Hz(notes[i]), long_ = i < 3 ? 0.2f : 1.7f; if (k > 0 && k < long_) for (int h = 1; h < 7; h++) v += Sin(hz * h * k) / h * Clamp01(k * 60) * Clamp01((long_ - k) * 9) * 0.32f; }
                        a.Run(v);
                        return a.Low + (Sin(2093 * t) + Sin(2637 * t) * 0.7f) * 0.06f * Exp(-t * 2) * (0.5f + 0.5f * Sin(11 * t));
                    });
                case BuzzNoise.Tick: case BuzzNoise.Tock: // the big clock, from inside
                {
                    float low = noise == BuzzNoise.Tick ? 1f : 0.82f;
                    a = new Filter(1900 * low, 3f); b = new Filter(420 * low, 2.5f);
                    return HeistSynth.One(0.5f, 0.9f, t => { float w = hiss.Next(), k = t - 0.028f; float hit = Exp(-t * 170) + (k > 0 ? Exp(-k * 120) * 0.8f : 0f); a.Run(w * hit); b.Run(w * hit); return a.Band * 1.2f + b.Band * 1.8f + Sin(118 * low * t) * Exp(-t * 15) * 0.35f + Sin(2310 * low * t) * Exp(-t * 26) * 0.07f; });
                }
                case BuzzNoise.Pop: // the toaster
                    a = new Filter(2400, 1.4f);
                    return HeistSynth.One(0.8f, 0.8f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 60) * 1.2f + Sin(170 * t) * Exp(-t * 30) + (Sin(612 * t) + 0.7f * Sin(937 * t) + 0.5f * Sin(1493 * t)) * Exp(-t * 7) * 0.22f * (1 + 0.5f * Sin(31 * t)); });
                default: // Toot
                    a = new Filter(3000, 1f);
                    return HeistSynth.One(0.9f, 0.5f, t => { a.Run(hiss.Next()); float on = Clamp01(t * 25) * Clamp01((0.9f - t) * 12) * (t > 0.24f && t < 0.33f ? 0.15f : 1f); return (Sin(1174 * t) + Sin(1480 * t) * 0.8f + Sin(1760 * t) * 0.6f + a.Band * 0.3f) * on; });
            }
        }

        static float Hash(int n) { n = (n << 13) ^ n; return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f; }
    }
}
