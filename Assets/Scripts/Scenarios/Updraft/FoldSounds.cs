using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Fold
{
    /// <summary>What the balcony and the air over the town can sound like. The two of the music run side by side.</summary>
    public enum FoldNoise
    {
        Evening, Soaring, // the music
        Wind, Rush, Flutter, Town, // loops
        Move, Fold1, Fold2, Fold3, Done, Undone, Open, Draw, Throw, Bump, Land, Splash, Gulls, Trick, Shave, Count, Total, Mark, Won, Lost, Gust, Empty,
        Length
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class FoldSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)FoldNoise.Length];
        static readonly Queue<KeyValuePair<FoldNoise, Samples>> made = new Queue<KeyValuePair<FoldNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(FoldNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)FoldNoise.Length;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Updraft sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)FoldNoise.Length) return;
                Samples samples = null;
                try { samples = FoldSynth.Make((FoldNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<FoldNoise, Samples>((FoldNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<FoldNoise, Samples> one;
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
    public static class FoldSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Hz(int note) => HeistSynth.Hz(note);
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>A small wooden bar, struck.</summary>
        static float Wood(float t, float hz) => t < 0 ? 0 : (Sin(hz * t) * Exp(-t * 7) + 0.35f * Sin(hz * 3.93f * t) * Exp(-t * 22) + 0.12f * Sin(hz * 9.2f * t) * Exp(-t * 48)) * Clamp01(t * 900);

        /// <summary>A handful of notes, one after the other.</summary>
        static float Run(float t, float step, params int[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++) v += Wood(t - i * step, Hz(notes[i]));
            return v;
        }

        /// <summary>Paper that is bent: a crowd of tiny cracks. on: how many there are at this moment, 0 to 1.</summary>
        static float Crackle(ref Hiss hiss, ref Filter low, ref Filter high, ref float held, float on)
        {
            float w = hiss.Next();
            if (Math.Abs(hiss.Next()) > 1 - 0.02f * on) held = w * 5;
            held *= 0.90f;
            low.Run(held + w * 0.18f * on); high.Run(held);
            return low.Band * 1.2f + high.High * 0.5f;
        }

        public static Samples Make(FoldNoise noise)
        {
            var hiss = new Hiss(1301 + (int)noise * 23);
            Filter a, b;
            float p = 0;
            switch (noise)
            {
                case FoldNoise.Evening: case FoldNoise.Soaring: return new FoldMusic(noise).Made;

                // ---- Loops
                case FoldNoise.Wind: // high up, round the corner of the tower
                    a = new Filter(420, 1.6f); b = new Filter(1300, 1.2f);
                    return Round(8f, 0.6f, t =>
                    {
                        float swell = 0.62f + 0.22f * Sin(t / 4f) + 0.16f * Sin(t * 0.375f + 0.3f), w = hiss.Next();
                        a.Tune(330 + 260 * swell, 1.7f);
                        a.Run(w); b.Run(w);
                        return (a.Band * 1.5f + a.Low * 0.5f + b.Band * 0.18f) * swell;
                    });
                case FoldNoise.Rush: // the air along the paper: louder and higher the faster it goes
                    a = new Filter(900, 0.8f); b = new Filter(3200, 0.7f);
                    return Round(3f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * 1.2f * (0.9f + 0.1f * Sin(t * 2f / 3f)) + b.Band * 0.55f; });
                case FoldNoise.Flutter: // a wing that shakes
                    a = new Filter(1500, 1.4f); b = new Filter(2600, 1f);
                    return Round(1f, 0.7f, t => { float beat = Exp(-((t * 26f) % 1f) * 5f), w = hiss.Next(); a.Run(w * beat); b.Run(w * beat); return Drive(a.Band * 1.8f + b.Band * 0.8f) + Sin(52 * t) * 0.12f * beat; });
                case FoldNoise.Town: // cars, a long way down, and a horn now and then
                    a = new Filter(190, 0.9f); b = new Filter(620, 1f);
                    return Round(9f, 0.5f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        float horn = 0;
                        foreach (var (at, hz) in new[] { (2.1f, 392f), (2.42f, 392f), (6.7f, 311f) }) { float k = t - at; if (k > 0 && k < 0.5f) horn += (Sin(hz * k) + Sin(hz * 1.26f * k)) * Clamp01(k * 40) * Clamp01((0.24f - k) * 30); }
                        return a.Low * 1.6f * (0.8f + 0.2f * Sin(t * 2f / 9f)) + b.Band * 0.25f + horn * 0.018f;
                    });

                // ---- Folding
                case FoldNoise.Move: return One(0.10f, 0.5f, t => Wood(t, 880) * Exp(-t * 24));
                case FoldNoise.Fold1: case FoldNoise.Fold2: case FoldNoise.Fold3: // a crease, and the thumb along it
                    float which = noise - FoldNoise.Fold1;
                    a = new Filter(2100 + 500 * which, 1.1f); b = new Filter(5200, 0.8f);
                    return One(0.34f + 0.05f * which, 0.8f, t =>
                    {
                        float bend = Exp(-(float)Math.Pow((t - 0.05f) * 26, 2)), slide = Clamp01((t - 0.10f) * 18) * Clamp01((0.30f + 0.05f * which - t) * 12);
                        return Crackle(ref hiss, ref a, ref b, ref p, bend * 1.5f + slide * 0.7f) * (bend + slide * 0.7f);
                    });
                case FoldNoise.Done: return One(1.1f, 0.7f, t => Run(t, 0.085f, 74, 78, 81, 86));
                case FoldNoise.Undone: return One(0.6f, 0.55f, t => Run(t, 0.09f, 78, 71));
                case FoldNoise.Open: // the wind is coming up
                    a = new Filter(600, 1f);
                    return One(1.8f, 0.8f, t => { a.Tune(380 + 1700 * Sin(Clamp01(t / 1.3f) * 0.5f), 1.1f); a.Run(hiss.Next()); return a.Band * 0.9f * Clamp01(t * 3) * Clamp01((1.6f - t) * 1.6f) + Run(t - 0.1f, 0.11f, 62, 69, 74, 78, 81) * 0.7f; });

                // ---- Throwing and flying
                case FoldNoise.Draw: // the arm goes back
                    a = new Filter(700, 1.4f);
                    return One(1.1f, 0.5f, t => { a.Tune(420 + 700 * Clamp01(t), 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 5) * Clamp01((1.05f - t) * 3); });
                case FoldNoise.Throw:
                    a = new Filter(1000, 1f); b = new Filter(4200, 0.8f);
                    return One(0.8f, 0.95f, t =>
                    {
                        float on = Clamp01(t * 26) * Exp(-Math.Max(0, t - 0.07f) * 7), w = hiss.Next();
                        a.Tune(700 + 2600 * Exp(-(float)Math.Pow((t - 0.08f) * 9, 2)), 1.1f); a.Run(w); b.Run(w);
                        return (a.Band * 1.5f + b.Band * 0.5f * Exp(-t * 10)) * on;
                    });
                case FoldNoise.Gust: // cheeks full of air, all at once
                    a = new Filter(700, 1f); b = new Filter(2400, 0.8f);
                    return One(0.95f, 0.9f, t =>
                    {
                        float on = Clamp01(t * 14) * Clamp01((0.9f - t) * 2.2f), w = hiss.Next();
                        a.Tune(420 + 1300 * Exp(-(float)Math.Pow((t - 0.24f) * 4.5f, 2)), 1.5f); a.Run(w); b.Run(w);
                        return (a.Band * 1.5f + a.Low * 0.25f + b.Band * 0.22f * Exp(-t * 4)) * on * on;
                    });
                case FoldNoise.Empty: // and none left
                    a = new Filter(1500, 1.6f);
                    return One(0.24f, 0.5f, t => { a.Tune(1700 - 3200 * t, 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 60) * Exp(-t * 16); });
                case FoldNoise.Bump: // nose first
                    a = new Filter(1700, 1f); b = new Filter(4800, 0.8f);
                    return One(0.5f, 0.95f, t => Crackle(ref hiss, ref a, ref b, ref p, 2.4f * Exp(-t * 11)) * Exp(-t * 7) * 1.4f + Sin((230 - 260 * t) * t) * Exp(-t * 34) * 0.9f);
                case FoldNoise.Land: // it slides to a halt
                    a = new Filter(2600, 0.8f); b = new Filter(5000, 0.8f);
                    return One(0.7f, 0.7f, t => { float w = hiss.Next(); a.Run(w); return a.Band * 0.7f * Clamp01(t * 60) * Exp(-t * 6) * (0.7f + 0.3f * Sin(31 * t)) + Sin(170 * t) * Exp(-t * 40) * 0.6f; });
                case FoldNoise.Splash:
                    a = new Filter(1300, 1f); b = new Filter(500, 2f);
                    return One(1f, 0.75f, t => { float w = hiss.Next(); a.Tune(1800 * Exp(-t * 3) + 400, 1f); a.Run(w); p += (380 + 700 * t) / Rate; return a.Band * Clamp01(t * 50) * Exp(-t * 5) + Sin(p) * Exp(-(float)Math.Pow((t - 0.22f) * 13, 2)) * 0.35f; });
                case FoldNoise.Gulls: // two of them, below
                    return One(2.6f, 0.4f, t =>
                    {
                        float v = 0;
                        foreach (var (at, up) in new[] { (0f, 1f), (0.34f, 1.05f), (0.66f, 0.98f), (1.5f, 1.22f), (1.8f, 1.18f) })
                        {
                            float k = t - at;
                            if (k <= 0 || k > 0.3f) continue;
                            float f = up * (1250 + 520 * Sin(k / 0.6f));
                            v += (Sin(f * k) + 0.6f * Sin(f * 2 * k) + 0.35f * Sin(f * 3 * k)) * Clamp01(k * 30) * Clamp01((0.28f - k) * 14);
                        }
                        return v * 0.3f;
                    });
                case FoldNoise.Trick: return One(1f, 0.7f, t => Run(t, 0.055f, 81, 86, 90, 93));
                case FoldNoise.Shave: // the wall goes by
                    a = new Filter(800, 1.6f);
                    return One(0.7f, 0.8f, t => { float near = Exp(-(float)Math.Pow((t - 0.2f) * 9, 2)); a.Tune(500 + 1500 * near, 1.4f); a.Run(hiss.Next()); return a.Band * near * 1.5f + Run(t - 0.24f, 0.06f, 78, 85) * 0.5f; });

                // ---- The scores
                case FoldNoise.Count: return One(0.5f, 0.65f, t => Wood(t, Hz(74)) + 0.5f * Wood(t, Hz(81)));
                case FoldNoise.Total: a = new Filter(300, 1f); return One(1.2f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin((88 - 30 * t) * t) * Exp(-t * 6) * 1.2f + a.Low * Exp(-t * 14)) + Run(t, 0f, 62, 69, 74) * 0.5f; });
                case FoldNoise.Mark: return One(1.6f, 0.8f, t => Run(t, 0.07f, 74, 78, 81, 86, 90) + (t > 0.35f ? (Sin(Hz(86) * t) + Sin(Hz(90) * t)) * 0.18f * Exp(-(t - 0.35f) * 3) : 0));
                case FoldNoise.Won:
                    return One(3f, 0.9f, t =>
                    {
                        float v = Run(t, 0.10f, 69, 74, 78, 81, 86) * 0.8f, k = t - 0.55f;
                        if (k > 0) foreach (int n in new[] { 50, 62, 66, 69, 74, 78 }) v += (Sin(Hz(n) * k) + 0.4f * Sin(Hz(n) * 2 * k) + 0.2f * Sin(Hz(n) * 3 * k)) * 0.28f * Clamp01(k * 25) * Exp(-k * 1.4f);
                        return Drive(v);
                    });
                case FoldNoise.Lost: return One(1.8f, 0.7f, t => Run(t, 0.2f, 74, 71, 69, 64) + Sin(Hz(52) * t) * 0.3f * Clamp01((t - 0.6f) * 8) * Exp(-Math.Max(0, t - 0.7f) * 3));
            }
            return One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars in D at 92 beats a minute, in two layers that fit on top of each other. Evening is a wooden harp over
    /// long chords, for folding. Soaring puts a running figure, a soft beat and a tune on it while the planes are up.
    /// </summary>
    sealed class FoldMusic
    {
        const int Rate = 32000, Step = 5217, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // sixteenths
        /// <summary>For each bar: the bass, and four notes over it.</summary>
        static readonly int[][] Chords =
        {
            new[] { 38, 62, 66, 69, 73 }, new[] { 38, 62, 66, 69, 76 }, new[] { 43, 62, 66, 67, 71 }, new[] { 43, 62, 67, 71, 74 },
            new[] { 47, 62, 66, 69, 74 }, new[] { 45, 61, 64, 69, 73 }, new[] { 43, 59, 62, 66, 71 }, new[] { 45, 62, 64, 69, 71 },
            new[] { 38, 62, 66, 69, 73 }, new[] { 42, 61, 64, 69, 73 }, new[] { 43, 62, 66, 71, 74 }, new[] { 43, 62, 67, 71, 76 },
            new[] { 40, 62, 64, 67, 71 }, new[] { 42, 61, 66, 69, 73 }, new[] { 43, 59, 62, 67, 74 }, new[] { 45, 61, 64, 67, 69 },
        };
        /// <summary>The tune: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Tune =
        {
            new[] { 0, 78, 6, 81, 10, 85, 16, 83, 22, 81, 26, 78 }, new[] { 0, 79, 6, 78, 10, 74, 16, 76, 28, 78 },
            new[] { 0, 78, 6, 74, 10, 81, 16, 80, 22, 76, 26, 73 }, new[] { 0, 74, 10, 78, 16, 76, 24, 74 },
            new[] { 0, 81, 6, 85, 10, 86, 16, 85, 22, 81, 26, 88 }, new[] { 0, 86, 6, 83, 10, 79, 16, 81, 28, 83 },
            new[] { 0, 83, 6, 79, 10, 76, 16, 78, 22, 81, 26, 85 }, new[] { 0, 86, 10, 83, 16, 81, 26, 76 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        Hiss noise = new Hiss(613); // not readonly: every use changes it
        public readonly Samples Made;

        public FoldMusic(FoldNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == FoldNoise.Evening) Evening(bar * Bar, bar); else Soaring(bar * Bar, bar);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * 0.8f); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.8f / peak;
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

        /// <summary>Dotted eighths, from ear to ear.</summary>
        void Echo()
        {
            const int back = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++) // twice round, so that the end is heard in the start
                for (int i = 0; i < room.Length; i++)
                {
                    float v = room[(i - back + room.Length) % room.Length ^ 1] * 0.42f;
                    if (turn == 1) mix[i] += v;
                    else room[i] += v;
                }
        }

        /// <summary>A bar of wood on a box.</summary>
        void Harp(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate; i++)
            {
                float t = (float)i / Rate;
                float v = Synth.Sin(hz * t) * Exp(-t * 4.2f) + 0.30f * Synth.Sin(hz * 2.76f * t) * Exp(-t * 15) + 0.14f * Synth.Sin(hz * 5.4f * t) * Exp(-t * 34);
                Put(at + i, v * loud * Math.Min(1, i / 20f), pan, 0.55f);
            }
        }

        /// <summary>A chord that swells and goes, warm and without an edge.</summary>
        void Pad(int at, int length, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, on = Math.Min(1, i / 14000f) * Math.Min(1, (length - i) / 14000f);
                float v = Synth.Sin(hz * t + 0.12f * Synth.Sin(0.31f * t)) + 0.8f * Synth.Sin(hz * 1.0035f * t) + 0.34f * Synth.Sin(hz * 2.002f * t) + 0.12f * Synth.Sin(hz * 3f * t);
                Put(at + i, v * loud * on, pan, 0.25f);
            }
        }

        void Bass(int at, int length, int note, float loud)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.35f * Synth.Sin(hz * 2 * t) * Exp(-t * 5)) * loud * Exp(-t * 1.6f) * Math.Min(1, i / 120f) * Math.Min(1, (length - i) / 900f), 0.5f, 0f);
            }
        }

        /// <summary>Breath over the edge of a pipe.</summary>
        void Pipe(int at, int length, int note, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 2, 3f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, on = Math.Min(1, i / 1500f) * Math.Min(1, (length - i) / 3000f), shake = 0.05f * Synth.Sin(5.2f * t) * Math.Min(1, t * 2);
                f.Run(noise.Next());
                Put(at + i, (Synth.Sin(hz * t + shake) + 0.22f * Synth.Sin(hz * 2 * t + shake * 2) + 0.08f * Synth.Sin(hz * 3 * t) + f.Band * 0.10f) * loud * on, 0.46f, 0.6f);
            }
        }

        void Brush(int at, float loud, float decay, float pan)
        {
            var f = new Filter(5200, 0.7f, Rate);
            for (int i = 0; i < Rate / 5; i++) { f.Run(noise.Next()); Put(at + i, (f.Band + f.High * 0.4f) * loud * Exp(-(float)i / Rate * decay) * Math.Min(1, i / 90f), pan, 0.1f); }
        }

        void Thump(int at, float loud)
        {
            for (int i = 0; i < Rate * 2 / 5; i++) { float t = (float)i / Rate; Put(at + i, Synth.Sin(52 * t + 1.0f * (1 - Exp(-t * 30))) * Exp(-t * 9) * loud * Math.Min(1, i / 30f), 0.5f, 0f); }
        }

        void Evening(int at, int bar)
        {
            var c = Chords[bar];
            for (int k = 1; k < 5; k++) Pad(at, Bar + 9000, c[k], 0.055f, 0.30f + 0.13f * k);
            Bass(at, Step * 10, c[0], 0.34f); Bass(at + 10 * Step, Step * 6, c[0] + 7, 0.20f);
            int[] steps = { 0, 3, 6, 10, 12, 14 }, which = { 1, 3, 4, 2, 4, 3 };
            for (int i = 0; i < steps.Length; i++) if (i < 4 || bar % 2 == 1) Harp(at + steps[i] * Step, c[which[(i + bar) % 6]] + 12, i == 0 ? 0.22f : 0.15f, i % 2 == 0 ? 0.32f : 0.68f);
        }

        void Soaring(int at, int bar)
        {
            var c = Chords[bar];
            for (int s = 0; s < 16; s++) Harp(at + s * Step, c[1 + (s * 3 + bar) % 4] + (s % 4 == 3 ? 24 : 12), s % 4 == 0 ? 0.11f : 0.07f, 0.25f + 0.5f * (s % 5) / 4f);
            Thump(at, 0.5f); Thump(at + 7 * Step, 0.3f); Thump(at + 10 * Step, 0.42f);
            for (int s = 0; s < 16; s += 2) Brush(at + s * Step, s % 8 == 4 ? 0.20f : 0.06f, s % 8 == 4 ? 18 : 45, s % 4 == 0 ? 0.42f : 0.60f);
            foreach (int k in new[] { 2, 4 }) Pad(at, Bar + 6000, c[k] + 12, 0.030f, k == 2 ? 0.2f : 0.8f);
            if (bar % 2 != 0) return;
            var tune = Tune[bar / 2];
            for (int i = 0; i < tune.Length; i += 2) Pipe(at + tune[i] * Step, ((i + 2 < tune.Length ? tune[i + 2] : 32) - tune[i]) * Step + 1500, tune[i + 1], 0.17f);
        }
    }
}
