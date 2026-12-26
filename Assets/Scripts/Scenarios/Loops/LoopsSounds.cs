using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Loops
{
    /// <summary>What can be heard aboard.</summary>
    public enum LoopsNoise
    {
        Clock, Brushes, Vibes, Whistle, Strings, Brass, // the tune: one more of them in every other loop, all of them 20 seconds long
        Hum, Fire, Tank, Crank, Float, Scribble, // these go on and on
        Step, Tap, Grab, Release, Door, Shut, Bridge, Lift, Drop, Free, Shove, Hit, Erase, Huh, Whee, Fall, Climb, Flare, Burn, Bonk, Off, On, Back, Start, Tick, Escape, Won, Lost, TimeUp,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class LoopsSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)LoopsNoise.Count];
        static readonly Queue<KeyValuePair<LoopsNoise, Samples>> made = new Queue<KeyValuePair<LoopsNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(LoopsNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)LoopsNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Loops sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)LoopsNoise.Count) return;
                Samples samples = null;
                try { samples = LoopsSynth.Make((LoopsNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<LoopsNoise, Samples>((LoopsNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<LoopsNoise, Samples> one;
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

    /// <summary>The noises themselves: a cartoon's, so whistles, squeaks and tin rather than explosions.</summary>
    public static class LoopsSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));
        static bool Now(float t, int every) => ((int)(t * Synth.Rate) & every - 1) == 0;

        /// <summary>Something made of tin that is hit.</summary>
        static float Tin(float d, float hz, float ring) => d <= 0f ? 0f : (Sin(hz * d) + 0.6f * Sin(hz * 2.41f * d) * Exp(-d * 14) + 0.45f * Sin(hz * 3.87f * d) * Exp(-d * 24) + 0.3f * Sin(hz * 6.13f * d) * Exp(-d * 40)) * Exp(-d * ring) * Clamp01(d * 900);

        /// <summary>One after the other: seconds and notes by turns.</summary>
        static Samples Tune(float seconds, float loud, float ring, params float[] what) => HeistSynth.One(seconds, loud, t =>
        {
            float v = 0;
            for (int i = 0; i < what.Length; i += 2) { float d = t - what[i], hz = HeistSynth.Hz((int)what[i + 1]); if (d > 0) v += (Sin(hz * d) + 0.35f * Sin(hz * 4 * d) * Exp(-d * 9) + 0.15f * Sin(hz * 2 * d)) * Exp(-d * ring) * Clamp01(d * 400); }
            return Drive(v * 0.6f);
        });

        public static Samples Make(LoopsNoise noise)
        {
            int n = (int)noise;
            if (noise <= LoopsNoise.Brass) return LoopsMusic.Part(n);
            var hiss = new Hiss(5077 + n * 41);
            Filter a, b, c;
            float p = 0, q = 0, r = 0;
            switch (noise)
            {
                // ---- Loops
                case LoopsNoise.Hum:
                    a = new Filter(150, 0.8f); b = new Filter(700, 0.7f);
                    return HeistSynth.Round(8f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * (1.3f + 0.3f * Sin(t * 0.25f)) + b.Low * 0.10f + (Sin(55 * t) + 0.5f * Sin(82.5f * t) + 0.25f * Sin(110.125f * t)) * 0.10f * (1 + 0.3f * Sin(0.5f * t)); });
                case LoopsNoise.Fire:
                    a = new Filter(420, 0.8f); b = new Filter(2400, 1.2f);
                    return HeistSynth.Round(3f, 0.8f, t => { float w = hiss.Next(); if (hiss.Next() > 0.9985f) q = 1f; q *= 0.985f; r += (hiss.Next() - r) * 0.003f; a.Run(w); b.Run(w * q); return Drive(a.Low * (1.8f + 14f * r) + b.Band * 1.6f); });
                case LoopsNoise.Tank:
                    a = new Filter(190, 1.4f); b = new Filter(840, 3f);
                    return HeistSynth.Round(2f, 0.8f, t => { float w = hiss.Next(), k = t * 6f % 1f; a.Run(w); b.Run(w * Exp(-k * 9)); return Drive(a.Low * 2.6f * (0.7f + 0.3f * Sin(6 * t)) + b.Band * 0.6f + Sin(128 * t) * 0.18f * (0.6f + 0.4f * Sin(3 * t))); });
                case LoopsNoise.Crank: // a ratchet, and it wants oil
                    a = new Filter(1900, 3f); b = new Filter(620, 2f);
                    return HeistSynth.Round(2f, 0.8f, t => { float k = t * 9f % 1f, w = hiss.Next() * Exp(-k * 14); a.Run(w); b.Run(w); return Drive(a.Band * 1.2f + b.Band * 1.4f + Tin(k / 9f, 740, 60) * 0.5f + Sin(1150 * t + 1.2f * Sin(4.5f * t)) * 0.05f * Bump(t * 1.5f % 1f)); });
                case LoopsNoise.Float: // nothing pulls at anything
                    return HeistSynth.Round(4f, 0.6f, t => { float v = 0; for (int i = 0; i < 6; i++) v += Sin(HeistSynth.Hz(50 + new[] { 0, 7, 12, 16, 19, 23 }[i]) * t + 0.5f * Sin(t * (0.25f + 0.25f * i))) * (0.6f + 0.4f * Sin(t * 0.25f * (1 + i % 3) + i * 0.17f)); return v * 0.2f; });
                case LoopsNoise.Scribble:
                    a = new Filter(3400, 1.6f); b = new Filter(6200, 1f);
                    return HeistSynth.Round(2f, 0.6f, t => { float k = t * 7f % 1f, w = hiss.Next(); if (Now(t, 32)) a.Tune(2600 + 1500 * Bump(k), 1.8f); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.4f) * (0.15f + Bump(k * 1.2f)) * (0.6f + 0.4f * Sin(t * 1.5f)); });

                // ---- Feet and hands
                case LoopsNoise.Step: a = new Filter(520, 1.6f); return HeistSynth.One(0.16f, 0.8f, t => { a.Run(hiss.Next()); return Drive(a.Low * Exp(-t * 55) * 2.4f + Sin(118 * t - 260 * t * t) * Exp(-t * 32) * 1.1f + Tin(t, 910, 70) * 0.20f); });
                case LoopsNoise.Tap: a = new Filter(2300, 1.6f); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 90) * 1.6f + Sin(640 * t) * Exp(-t * 110) * 0.7f; }); // the older ones are lighter: a pencil on a table
                case LoopsNoise.Grab: a = new Filter(1300, 1.5f); return HeistSynth.One(0.45f, 0.85f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 60) * 1.4f + Tin(t, 330, 11) + Tin(t - 0.07f, 392, 13) * 0.9f + Sin(95 * t) * Exp(-t * 26)); });
                case LoopsNoise.Release: return HeistSynth.One(0.35f, 0.7f, t => Drive(Tin(t, 294, 16) + Sin((210 + 260 * Bump(t * 7f)) * t) * Exp(-t * 15) * 0.6f));
                case LoopsNoise.Shove: a = new Filter(900, 1.4f); return HeistSynth.One(0.34f, 0.8f, t => { if (Now(t, 16)) a.Tune(420 + 2600 * Bump(t * 3.2f), 1.5f); a.Run(hiss.Next()); return a.Band * Bump(t / 0.32f) * 1.5f; });
                case LoopsNoise.Hit: a = new Filter(1500, 0.9f); return HeistSynth.One(0.55f, 0.95f, t => { a.Run(hiss.Next()); return Drive((Sin(150 * t + 0.6f * (1 - Exp(-t * 38))) * Exp(-t * 15) * 2f + a.Band * Exp(-t * 48) * 2.2f + Tin(t - 0.02f, 1240, 12) * 0.35f) * 1.2f); });
                case LoopsNoise.Erase: // a rubber, three times across, and pop
                    a = new Filter(1700, 2.4f);
                    return HeistSynth.One(0.75f, 0.85f, t => { float k = t / 0.16f, on = t < 0.48f ? Bump(k % 1f) : 0f; if (Now(t, 16)) a.Tune(1100 + 900 * Bump(k % 1f) + 300 * (int)k, 2.6f); a.Run(hiss.Next()); p += (700 + 420 * Bump(k % 1f) + 160 * (int)k) / Synth.Rate; float d = t - 0.52f; return Drive(a.Band * on * 1.1f + Sin(p) * on * 0.38f + (d > 0 ? Sin((520 + 1900 * d) * d) * Exp(-d * 26) * 1.3f : 0f)); });

                // ---- The ship
                case LoopsNoise.Door: a = new Filter(1900, 1.2f); return HeistSynth.One(0.62f, 0.75f, t => { a.Run(hiss.Next()); float k = Clamp01(t / 0.40f); return Drive(a.Band * Bump(t / 0.42f) * 0.9f + (Sin(190 * t + 60 * t * t) + 0.4f * Sin(382 * t + 120 * t * t)) * Bump(k) * 0.5f + Tin(t - 0.40f, 262, 13) * 0.8f); });
                case LoopsNoise.Shut: a = new Filter(500, 1f); return HeistSynth.One(0.75f, 0.9f, t => { a.Run(hiss.Next()); float d = t - 0.30f; return Drive((Sin(250 * t - 90 * t * t) * Bump(t / 0.32f) * 0.45f) + (d > 0 ? (Sin(74 * d) * Exp(-d * 13) * 1.8f + a.Low * Exp(-d * 22) * 3f + Tin(d, 208, 10) * 0.7f) : 0f)); });
                case LoopsNoise.Bridge: a = new Filter(1300, 1.5f); return HeistSynth.One(0.95f, 0.85f, t => { a.Run(hiss.Next()); float v = 0; for (int i = 0; i < 5; i++) { float d = t - i * 0.145f; if (d > 0) v += Tin(d, 247 + 37 * i, 15) + Sin(88 * d) * Exp(-d * 28); } float k = t * 6.9f % 1f; return Drive(v * 0.7f + a.Band * Exp(-k * 10) * (t < 0.75f ? 0.7f : 0f)); });
                case LoopsNoise.Lift: a = new Filter(950, 2f); return HeistSynth.One(0.85f, 0.8f, t => { float k = t * 17f % 1f; a.Run(hiss.Next() * Exp(-k * 8)); return Drive((a.Band * 1.6f + Tin(k / 17f, 420 + 260 * t, 50) * 0.7f) * (t < 0.7f ? 1f : 0f) + Sin(66 * t + 26 * t * t) * Bump(t / 0.8f) * 0.7f); });
                case LoopsNoise.Drop: a = new Filter(320, 0.9f); return HeistSynth.One(1.1f, 0.95f, t => { a.Run(hiss.Next()); float d = t - 0.17f; return Drive(d < 0 ? a.Low * t * 6f : (Sin(58 * d + 0.8f * (1 - Exp(-d * 24))) * Exp(-d * 8) * 2.2f + a.Low * Exp(-d * 10) * 3f + Tin(d, 155, 5) * 0.8f + Tin(d - 0.12f, 163, 8) * 0.4f)); });
                case LoopsNoise.Free: a = new Filter(2600, 0.8f); return HeistSynth.One(1.9f, 0.9f, t => { a.Run(hiss.Next()); float v = 0; int[] notes = { 74, 78, 81, 86 }; for (int i = 0; i < 4; i++) v += Tin(t - 0.10f * i, HeistSynth.Hz(notes[i]), 3.2f); return Drive(v * 0.55f + a.Band * Exp(-t * 4) * Clamp01(t * 30) * 0.8f + Sin(70 * t) * Exp(-t * 12) * 1.4f); });
                case LoopsNoise.Flare: a = new Filter(500, 0.9f); return HeistSynth.One(0.9f, 0.9f, t => { if (Now(t, 16)) a.Tune(300 + 1500 * Bump(t * 1.6f), 0.9f); a.Run(hiss.Next()); return Drive(a.Low * 2.2f * Clamp01(t * 14) * Exp(-t * 4.2f) + Sin(62 * t) * Exp(-t * 9)); });
                case LoopsNoise.Off: return HeistSynth.One(1.3f, 0.8f, t => { p += (420 * Exp(-t * 3.2f) + 30) / Synth.Rate; return Drive((Sin(p) + 0.5f * HeistSynth.Saw(p * 0.5f) + 0.3f * Sin(p * 3)) * (1 - Clamp01(t / 1.25f))) ; });
                case LoopsNoise.On: a = new Filter(280, 1f); return HeistSynth.One(1.1f, 0.95f, t => { a.Run(hiss.Next()); p += (60 + 330 * Clamp01(t * 3f)) / Synth.Rate; float v = (Sin(p) + 0.4f * HeistSynth.Saw(p * 0.5f)) * Bump(t / 0.5f) * 0.5f; for (int i = 0; i < 4; i++) { float d = t - 0.10f - i * 0.085f; if (d > 0) v += (Sin((80 + 14 * i) * d) * Exp(-d * 22) + a.Low * Exp(-d * 30) * 1.5f + Tin(d, 300 + 90 * i, 20) * 0.3f) * (1 - i * 0.18f); } return Drive(v * 1.3f); });

                // ---- What becomes of them
                case LoopsNoise.Huh: return HeistSynth.One(0.62f, 0.7f, t => { float k = t < 0.26f ? t / 0.24f : (t - 0.30f) / 0.30f, hz = t < 0.28f ? 235 + 20 * k : 205 + 170 * k * k; p += hz / Synth.Rate; return Drive((Sin(p) + 0.55f * Sin(2 * p) + 0.3f * Sin(3 * p)) * Bump(k) * 0.9f); }); // hm-hm?
                case LoopsNoise.Whee: return HeistSynth.One(1.05f, 0.75f, t => { float k = Clamp01((t - 0.12f) / 0.8f); p += (1500 - 1150 * k + 22 * Sin(7 * t)) / Synth.Rate; return (Sin(p) + 0.12f * Sin(2 * p) + 0.10f * hiss.Next()) * Clamp01(t * 12) * (1 - k * k); }); // a slide whistle
                case LoopsNoise.Fall: a = new Filter(700, 1f); return HeistSynth.One(1.35f, 0.85f, t => { float k = Clamp01(t / 0.85f), d = t - 0.92f; a.Run(hiss.Next()); p += (1250 - 900 * k) / Synth.Rate; return Drive((Sin(p) + 0.10f * hiss.Next()) * Clamp01(t * 16) * (t < 0.85f ? 1 - 0.6f * k : 0f) * 0.7f + (d > 0 ? Sin(86 * d) * Exp(-d * 15) * 1.7f + a.Low * Exp(-d * 26) * 2f + Tin(d - 0.03f, 520, 12) * 0.4f : 0f)); });
                case LoopsNoise.Climb: a = new Filter(1200, 1.2f); return HeistSynth.One(0.7f, 0.6f, t => { a.Run(hiss.Next()); float k = t < 0.35f ? t / 0.3f : (t - 0.38f) / 0.3f; p += (150 + 60 * Bump(k)) / Synth.Rate; return Drive((Sin(p) + 0.6f * Sin(2 * p) + a.Band * 0.6f) * Bump(k)); });
                case LoopsNoise.Burn: a = new Filter(1500, 0.8f); return HeistSynth.One(0.85f, 0.9f, t => { a.Run(hiss.Next()); p += (500 + 700 * Bump(t * 2.2f)) / Synth.Rate; return Drive(a.Band * Exp(-t * 7) * 1.8f + (Sin(p) + 0.4f * Sin(2 * p)) * Bump(t / 0.45f) * 0.7f + Sin(90 * t) * Exp(-t * 16)); });
                case LoopsNoise.Bonk: return HeistSynth.One(0.8f, 0.9f, t => Drive((Tin(t, 176, 7) + Tin(t, 263, 9) * 0.7f + Sin(70 * t) * Exp(-t * 18) * 1.4f) * 1.1f));

                // ---- Time
                case LoopsNoise.Back: return LoopsMusic.Backwards();
                case LoopsNoise.Start: return HeistSynth.One(1.4f, 0.8f, t => Drive((Tin(t, 1174, 4.5f) + Tin(t, 1760, 6f) * 0.6f + Tin(t - 0.13f, 1174, 4.5f) * 0.9f + Sin(98 * t) * Exp(-t * 14) * 1.2f) * 0.8f)); // an alarm clock, once
                case LoopsNoise.Tick: a = new Filter(2600, 2f); return HeistSynth.One(0.14f, 0.8f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 120) * 1.4f + Tin(t, 1480, 45); });
                case LoopsNoise.Escape:
                    a = new Filter(260, 0.8f); b = new Filter(1800, 0.7f);
                    return HeistSynth.One(4.2f, 0.95f, t => { float w = hiss.Next(), d = t - 0.5f; a.Run(w); b.Run(w); q += (hiss.Next() - q) * 0.003f; float on = d < 0 ? 0f : Clamp01(d * 12) * Exp(-d * 0.9f); return Drive((Sin(1100 * t - 700 * t * t) * Bump(t / 0.3f) * 0.3f + Sin(64 * t) * Exp(-t * 12)) + (a.Low * (3.4f + 20f * q) + b.Low * 0.5f + Sin(46 * t) * 0.5f) * on); });
                case LoopsNoise.Won: return Tune(2.6f, 0.75f, 2.2f, 0, 62, 0, 69, 0.16f, 74, 0.32f, 78, 0.48f, 81, 0.80f, 78, 0.96f, 86, 0.96f, 74, 0.96f, 66);
                case LoopsNoise.Lost: // well, here we are
                    return HeistSynth.One(2.7f, 0.75f, t =>
                    {
                        float[] at = { 0f, 0.42f, 0.84f, 1.26f }; int[] notes = { 65, 64, 63, 62 }; int i = t < at[1] ? 0 : t < at[2] ? 1 : t < at[3] ? 2 : 3;
                        float d = t - at[i], length = i < 3 ? 0.38f : 1.35f, wah = i < 3 ? Bump(d / length) : 0.5f + 0.5f * Sin(5.2f * d), v = 0; p += HeistSynth.Hz(notes[i]) * (1 + (i == 3 ? 0.012f * Sin(5.2f * d) : 0)) / Synth.Rate;
                        for (int k = 1; k < 9; k++) v += Sin(p * k) / k * Exp(-(k - 1) * (0.95f - 0.75f * wah));
                        return Drive(v * 0.8f) * Clamp01(d * 40) * Clamp01((length - d) * 9);
                    });
                case LoopsNoise.TimeUp: return HeistSynth.One(2.4f, 0.85f, t => { float v = 0; for (int i = 0; i < 9; i++) v += Tin(t - i * 0.075f, i % 2 == 0 ? 1318 : 1108, 8) * 0.8f; return Drive(v + Tin(t - 0.75f, 220, 2.4f) * 1.4f); });
            }
            return null;
        }
    }

    /// <summary>
    /// The tune. Eight bars at 96 to the minute are 20 seconds, exactly one loop. It is in layers, like everything else here: a clock and
    /// a bass to begin with, and the more of them there are aboard, the more play along.
    /// </summary>
    sealed class LoopsMusic
    {
        const int Rate = 22050, Length = Rate * 20;
        const float Beat = 0.625f;

        static readonly int[][] Walk =
        {
            new[] { 38, 41, 45, 48 }, new[] { 48, 45, 41, 40 }, new[] { 34, 38, 41, 43 }, new[] { 33, 37, 40, 43 },
            new[] { 38, 45, 41, 38 }, new[] { 41, 45, 48, 45 }, new[] { 43, 46, 50, 46 }, new[] { 45, 43, 40, 37 },
        };
        static readonly int[][] Chords =
        {
            new[] { 65, 69, 72, 76 }, new[] { 64, 65, 69, 74 }, new[] { 62, 65, 69, 74 }, new[] { 61, 64, 67, 70 },
            new[] { 65, 69, 72, 76 }, new[] { 64, 67, 69, 72 }, new[] { 62, 65, 70, 74 }, new[] { 61, 64, 67, 70 },
        };
        /// <summary>Whoever is alone out there whistles: beat, note, and how many beats of it.</summary>
        static readonly float[] Air =
        {
            0, 69, 0.8f, 1, 74, 0.6f, 1.67f, 76, 0.3f, 2, 77, 1.8f,        4, 76, 0.6f, 4.67f, 74, 0.3f, 5, 72, 0.9f, 6, 69, 1.7f,
            8, 70, 0.6f, 8.67f, 74, 0.3f, 9, 77, 0.9f, 10, 79, 0.9f, 11, 77, 0.8f,   12, 76, 2.3f, 14.67f, 73, 0.3f, 15, 76, 0.8f,
            16, 69, 0.8f, 17, 74, 0.6f, 17.67f, 76, 0.3f, 18, 77, 1.8f,    20, 81, 0.9f, 21, 79, 0.6f, 21.67f, 77, 0.3f, 22, 76, 0.9f, 23, 72, 0.8f,
            24, 74, 0.6f, 24.67f, 70, 0.3f, 25, 67, 0.9f, 26, 70, 0.6f, 26.67f, 74, 0.3f, 27, 79, 0.9f,   28, 77, 0.6f, 28.67f, 76, 0.3f, 29, 73, 0.9f, 30, 69, 1.4f,
        };

        readonly float[] mix = new float[Length];
        Hiss hiss;
        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);

        /// <summary>Adds one note, and what of it reaches over the end begins the loop.</summary>
        void Put(float beat, float seconds, Func<float, float> at)
        {
            int from = (int)(beat * Beat * Rate), n = (int)(seconds * Rate);
            for (int i = 0; i < n; i++) mix[(from + i) % Length] += at((float)i / Rate) * Math.Min(1f, i / 30f) * Math.Min(1f, (n - i) / 500f);
        }

        static float Swing(int eighth) => eighth / 2 + (eighth % 2 == 0 ? 0f : 0.66f);

        void Clock()
        {
            for (int beat = 0; beat < 32; beat++)
            {
                float hz = beat % 2 == 0 ? 1850 : 1390;
                Put(beat, 0.10f, d => (Sin(hz * d) + 0.5f * Sin(hz * 2.7f * d)) * Exp(-d * 75) * 0.34f);
                Put(beat + 0.5f, 0.06f, d => Sin(hz * 1.2f * d) * Exp(-d * 120) * 0.10f);
                int note = Walk[beat / 4][beat % 4]; float low = HeistSynth.Hz(note);
                Put(beat, 0.75f, d => (Sin(low * d) + 0.55f * Sin(low * 2 * d) * Exp(-d * 5) + 0.30f * Sin(low * 3 * d) * Exp(-d * 9) + 0.12f * Sin(low * 5 * d) * Exp(-d * 20)) * Exp(-d * 2.6f) * 0.62f);
                if (beat % 4 == 3) { float up = HeistSynth.Hz(note + 12); Put(beat + 0.66f, 0.3f, d => (Sin(up * d) + 0.4f * Sin(up * 2 * d) * Exp(-d * 9)) * Exp(-d * 9) * 0.28f); }
                if (beat % 4 == 0 || beat % 8 == 6) Put(beat, 0.3f, d => Sin(52 * d + 0.55f * (1 - Exp(-d * 34))) * Exp(-d * 12) * 0.75f);
            }
        }

        void Brushes()
        {
            for (int i = 0; i < 64; i++)
            {
                float at = Swing(i), loud = i % 4 == 2 ? 0.40f : i % 2 == 0 ? 0.22f : 0.15f, length = i % 4 == 2 ? 14f : 30f;
                var f = new Filter(5200, 0.8f, Rate);
                Put(at, 0.28f, d => { f.Run(hiss.Next()); return f.High * Exp(-d * length) * loud; });
                if (i % 4 != 2) continue;
                // Fingers
                var g = new Filter(1900, 2.6f, Rate); float hz = i % 8 == 2 ? 1 : 1.07f;
                Put(at, 0.16f, d => { g.Run(hiss.Next()); return (g.Band * 2.4f + Sin(1750 * hz * d) * 0.6f) * (Exp(-d * 70) + (d > 0.012f ? Exp(-(d - 0.012f) * 80) : 0f)) * 0.42f; });
            }
        }

        void Vibes()
        {
            for (int bar = 0; bar < 8; bar++)
                foreach (float beat in new[] { 0.66f, 2.66f, bar % 2 == 0 ? 3.66f : 1.66f })
                    foreach (int note in Chords[bar])
                    {
                        float hz = HeistSynth.Hz(note + (beat > 3f ? 12 : 0));
                        Put(bar * 4 + beat, 1.5f, d => (Sin(hz * d) + 0.30f * Sin(hz * 4 * d) * Exp(-d * 7) + 0.08f * Sin(hz * 9.9f * d) * Exp(-d * 20)) * Exp(-d * 2.7f) * (1 + 0.28f * Sin(5.6f * d)) * 0.13f);
                    }
        }

        void Whistle()
        {
            float last = HeistSynth.Hz((int)Air[1]);
            for (int i = 0; i < Air.Length; i += 3)
            {
                float hz = HeistSynth.Hz((int)Air[i + 1] + 12), from = last, length = Air[i + 2] * Beat, p = 0;
                last = hz;
                var f = new Filter(hz, 5f, Rate);
                Put(Air[i], length + 0.12f, d =>
                {
                    float now = hz + (from - hz) * Exp(-d * 34); now *= 1 + 0.011f * Sin(5.4f * d) * Math.Min(1f, Math.Max(0f, d - 0.18f) * 5f);
                    p += now / Rate; f.Run(hiss.Next());
                    return (Sin(p) + 0.07f * Sin(2 * p) + f.Band * 0.10f) * Math.Min(1f, d * 26f) * Math.Min(1f, (length + 0.12f - d) * 11f) * 0.46f;
                });
            }
        }

        void Strings()
        {
            for (int i = 0; i < 128; i++)
            {
                if (i % 16 == 15 || i % 16 == 7) continue;
                int bar = i / 16; var c = Chords[bar]; int k = i % 8, note = c[k < 4 ? k : 7 - k] - 12 + (i % 16 >= 8 ? 12 : 0); float hz = HeistSynth.Hz(note), loud = i % 4 == 0 ? 0.32f : 0.20f;
                Put(i / 4 + new[] { 0f, 0.28f, 0.52f, 0.78f }[i % 4], 0.35f, d => { float v = 0; for (int h = 1; h < 7; h++) v += Sin(hz * h * d) / h * Exp(-d * (8 + 5 * h)); return v * loud; });
            }
        }

        void Brass()
        {
            void Blow(float beat, int note, float beats, float loud)
            {
                float hz = HeistSynth.Hz(note), length = beats * Beat, p = 0;
                Put(beat, length + 0.05f, d => { p += hz * (1 - 0.03f * Exp(-d * 30)) / Rate; float v = 0, open = 0.35f + 0.65f * Math.Min(1f, d * 14f) * Exp(-d * 1.6f); for (int h = 1; h < 10; h++) v += Sin(p * h) / h * Exp(-(h - 1) * (1.05f - 0.85f * open)); return v * Math.Min(1f, d * 45f) * Math.Min(1f, (length + 0.05f - d) * 18f) * loud; });
            }
            for (int bar = 0; bar < 8; bar++)
            {
                var c = Chords[bar];
                float[] when = bar % 4 == 3 ? new[] { 0f, 0.66f, 1.66f, 3f } : bar % 2 == 0 ? new[] { 1.66f, 3.66f } : new[] { 0.66f, 2f };
                foreach (float beat in when) for (int k = 1; k < 4; k++) Blow(bar * 4 + beat, c[k], beat == 3f || beat == 2f ? 0.7f : 0.28f, 0.13f);
            }
            // And drums from far off
            for (int beat = 0; beat < 32; beat += 2) foreach (float off in new[] { 0f, 0.66f }) { float hz = beat % 8 == 6 ? 55 : 73.4f; Put(beat + off, 0.6f, d => Sin(hz * d + 0.4f * (1 - Exp(-d * 20))) * Exp(-d * 7) * (off == 0f ? 0.42f : 0.24f)); }
        }

        /// <summary>How loud each is made against the others.</summary>
        static readonly float[] Loud = { 0.85f, 0.50f, 0.55f, 0.55f, 0.50f, 0.70f };

        static float[] Play(int part)
        {
            var m = new LoopsMusic { hiss = new Hiss(611 + part) };
            switch (part) { case 0: m.Clock(); break; case 1: m.Brushes(); break; case 2: m.Vibes(); break; case 3: m.Whistle(); break; case 4: m.Strings(); break; default: m.Brass(); break; }
            // An old record: a little warm, a little dull
            var low = new Filter(6200, 0.7f, Rate);
            for (int round = 0; round < 2; round++) for (int i = round == 0 ? Length - 4000 : 0; i < Length; i++) { low.Run(m.mix[i]); if (round == 1) m.mix[i] = Synth.Drive(low.Low * 1.15f); }
            float peak = 1e-4f;
            foreach (float v in m.mix) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < Length; i++) m.mix[i] *= Loud[part] / peak;
            return m.mix;
        }

        public static Samples Part(int part) => new Samples(Play(part), 1, Rate);

        /// <summary>The last seconds of it, the wrong way round and in a hurry. As long as Rules.Rewind.</summary>
        public static Samples Backwards()
        {
            var all = Play(0);
            for (int k = 1; k < 4; k++) { var more = Play(k); for (int i = 0; i < Length; i++) all[i] += more[i]; }
            float far = 0;
            var hiss = new Hiss(99); var f = new Filter(1800, 1.2f);
            const float seconds = Sim.Rules.Rewind;
            return HeistSynth.One(seconds, 0.85f, t =>
            {
                float k = t / (seconds - 0.12f), fast = k >= 1f ? 0f : (float)Math.Sin(Math.PI * k); fast = 0.5f + 5.5f * fast * fast;
                far += fast / Synth.Rate;
                float at = (20f - far) * Rate; int i = (int)at; float part = at - i; i = (i % Length + Length) % Length;
                if (((int)(t * Synth.Rate) & 31) == 0) f.Tune(500 + 900 * fast, 1.3f);
                f.Run(hiss.Next());
                float flutter = 0.85f + 0.15f * Synth.Sin(t * 19f);
                return Synth.Drive((all[i] * (1 - part) + all[(i + 1) % Length] * part) * 1.1f) * flutter + f.Band * 0.16f * fast / 6f;
            });
        }
    }
}
