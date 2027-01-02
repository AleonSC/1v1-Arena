using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Gods
{
    /// <summary>What can be heard in the hallway.</summary>
    public enum GodsNoise
    {
        Music, Hall, Bulb, Rain, Breath, Whisper, Babble, Falling, Engine, Phone, // these go on and on
        Throw, Catch, Boom, Splash, Ice, Shards, Good, Bad, Settle, Gone, Bell, Fall, Ready, Launch, Deny, TimeUp, Honk, Flicker, Cheer, Scream, Tick, Look, Won, Lost,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class GodsSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)GodsNoise.Count];
        static readonly Queue<KeyValuePair<GodsNoise, Samples>> made = new Queue<KeyValuePair<GodsNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(GodsNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)GodsNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Gods sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)GodsNoise.Count) return;
                Samples samples = null;
                try { samples = GodsSynth.Make((GodsNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<GodsNoise, Samples>((GodsNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<GodsNoise, Samples> one;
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

    /// <summary>The sounds themselves, made from nothing but sines and noise, and then spoiled: a console from 1998 had no room for good ones.</summary>
    public static class GodsSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        /// <summary>Every fourth sample is all there is, and few steps from quiet to loud.</summary>
        static Samples Old(Samples s, int hold = 4, float steps = 80f)
        {
            var d = s.data;
            for (int i = 0; i < d.Length; i++) d[i] = i / s.channels % hold == 0 ? (float)Math.Round(d[i] * steps) / steps : d[i - s.channels];
            return s;
        }

        /// <summary>A little steel tongue that is plucked, not quite in tune.</summary>
        static float Tine(float d, float hz, float ring) => d <= 0f ? 0f : (Sin(hz * d) + 0.45f * Sin(hz * 2.76f * d) * Exp(-d * 9) + 0.25f * Sin(hz * 5.4f * d) * Exp(-d * 22)) * Exp(-d * ring) * Clamp01(d * 500);

        static Samples Tune(int[] notes, float gap, float ring, float seconds, float loud, float bend = 0f) => HeistSynth.One(seconds, loud, t =>
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++) { float d = t - i * gap; v += Tine(d, HeistSynth.Hz(notes[i]) * (1 + bend * d), ring); }
            return Drive(v * 0.7f);
        });

        /// <summary>Lots of tiny people at once. pitch: how high they are; mood: 0 they chat, 1 they shout.</summary>
        static Samples Crowd(int seed, float seconds, float loud, int voices, float pitch, float mood, Func<float, float> swell, bool round)
        {
            var luck = new System.Random(seed);
            var o = new float[voices][];
            for (int k = 0; k < voices; k++) { o[k] = new float[6]; for (int i = 0; i < 6; i++) o[k][i] = (float)luck.NextDouble(); }
            var phase = new float[voices]; var a = new Filter[voices]; var b = new Filter[voices];
            for (int k = 0; k < voices; k++) { a[k] = new Filter(700, 4); b[k] = new Filter(1800, 5); }
            Func<float, float> at = t =>
            {
                float v = 0; bool tune = ((int)(t * Synth.Rate) & 127) == 0;
                for (int k = 0; k < voices; k++)
                {
                    var r = o[k];
                    float pace = 3.2f + 3f * r[0], syllable = (t * pace + r[1]) % 1f, word = Sin(t * (0.37f + 0.3f * r[2]) + r[3]) + 0.4f * Sin(t * 0.9f + r[4]);
                    float on = mood > 0.5f ? 1f : Clamp01(word * 3f) * Bump(syllable * 1.35f);
                    if (on < 0.01f) continue;
                    float hz = pitch * (0.75f + 0.6f * r[5]) * (1 + 0.12f * Sin(t * pace * 0.5f + r[2]) + mood * (0.25f * Bump(t * 1.2f) + 0.02f * Sin(7f * t + r[0])));
                    phase[k] += hz / Synth.Rate;
                    if (tune) { a[k].Tune(700 + 500 * Sin(t * pace * 0.31f + r[3]) + 300 * mood, 4f); b[k].Tune(1900 + 700 * Sin(t * pace * 0.23f + r[4]), 5f); }
                    float s = HeistSynth.Saw(phase[k]);
                    a[k].Run(s); b[k].Run(s);
                    v += (a[k].Band + 0.7f * b[k].Band) * on * (0.5f + 0.5f * r[1]);
                }
                return Drive(v * 0.5f) * swell(t);
            };
            return Old(round ? HeistSynth.Round(seconds, loud, at) : HeistSynth.One(seconds, loud, at));
        }

        public static Samples Make(GodsNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(9091 + n * 37);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case GodsNoise.Music: return new GodsMusic().Made;

                // ---- Loops
                case GodsNoise.Hall: // a draught, old wiring, and the tape itself
                    a = new Filter(240, 1.2f); b = new Filter(5200, 0.8f); c = new Filter(2600, 2f);
                    return Old(HeistSynth.Round(8f, 0.5f, t =>
                    {
                        float w = hiss.Next(); a.Run(w * (0.6f + 0.4f * Sin(t * 0.125f) + 0.2f * Sin(t * 0.375f))); b.Run(w);
                        if (hiss.Next() > 0.99975f) q = 1f; q *= 0.90f; c.Run(q * w);
                        return a.Low * 0.9f + b.High * 0.035f + c.Band * 1.4f + (Sin(60 * t) + 0.5f * Sin(120 * t) + 0.2f * Sin(300 * t)) * 0.045f;
                    }), 4, 128f);
                case GodsNoise.Bulb: a = new Filter(3000, 2f); return Old(HeistSynth.Round(2f, 0.5f, t => { a.Run(hiss.Next()); return Drive(HeistSynth.Saw(100 * t) * 0.5f + Sin(200 * t) * 0.6f + Sin(1200 * t) * 0.10f * (1 + Sin(3 * t))) * (0.8f + 0.2f * Sin(7 * t)) + a.Band * 0.10f; }));
                case GodsNoise.Rain: a = new Filter(3400, 0.7f); b = new Filter(1300, 1.4f); return Old(HeistSynth.Round(3f, 0.55f, t => { float w = hiss.Next(); if (hiss.Next() > 0.997f) q = 1f; q *= 0.985f; a.Run(w); b.Run(w * q); return a.Low * 0.35f + b.Band * 1.6f; }), 3);
                case GodsNoise.Breath: a = new Filter(1100, 1.4f); b = new Filter(2700, 2.2f); return Old(HeistSynth.Round(2f, 0.7f, t => { float w = hiss.Next(); if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(1000 + 260 * Sin(1.5f * t), 1.6f); a.Run(w); b.Run(w); return a.Band + b.Band * 0.35f; }), 3);
                case GodsNoise.Whisper: // no words in it. One can play it backwards too
                    a = new Filter(1500, 4f); b = new Filter(3300, 5f);
                    return Old(HeistSynth.Round(2f, 0.7f, t =>
                    {
                        float k = t * 5f % 1f, w = hiss.Next() * Bump(k * 1.3f);
                        if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(1300 + 700 * Sin(2.5f * t) + 300 * Sin(6.5f * t), 4f); b.Tune(3000 + 900 * Sin(3.5f * t + 0.4f), 5f); }
                        a.Run(w); b.Run(w);
                        return a.Band + b.Band * 0.9f;
                    }), 3);
                case GodsNoise.Babble: return Crowd(5, 7f, 0.6f, 9, 330f, 0f, t => 1f, true);
                case GodsNoise.Falling: a = new Filter(700, 1.6f); return Old(HeistSynth.Round(2f, 0.7f, t => { a.Run(hiss.Next()); return Drive(a.Band * 1.2f + (Sin(310 * t + 0.3f * Sin(11 * t)) + Sin(317 * t)) * 0.22f); }));
                case GodsNoise.Engine: a = new Filter(150, 1.1f); b = new Filter(900, 0.8f); return Old(HeistSynth.Round(3f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); q += (hiss.Next() - q) * 0.004f; return Drive(a.Low * 5f + b.Low * (0.8f + q * 6f) + Sin(52 * t) * 0.4f); }), 4, 48f);
                case GodsNoise.Phone: // it's for you
                    return Old(HeistSynth.Round(3f, 0.7f, t =>
                    {
                        float on = t < 0.9f || t > 1.2f && t < 2.1f ? 1f : 0f; q += (on - q) * 0.0006f; float k = t * 22f % 1f;
                        return Drive((Tine(k / 22f + 0.0005f, k < 0.5f ? 1290 : 1610, 12) + 0.5f * Sin(1290 * t) + 0.5f * Sin(1613 * t)) * 0.8f) * q;
                    }), 4);

                // ---- What gods do
                case GodsNoise.Throw: a = new Filter(900, 1.4f); return Old(HeistSynth.One(0.55f, 0.8f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(500 + 2600 * Clamp01(t * 2.4f), 1.6f); a.Run(hiss.Next()); return a.Band * Bump(t / 0.52f) + Sin(1800 * t) * Exp(-t * 60) * 0.5f; }));
                case GodsNoise.Catch: a = new Filter(1500, 1f); return Old(HeistSynth.One(0.5f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin(140 * t + 0.4f * (1 - Exp(-t * 30))) * Exp(-t * 18) * 1.6f + a.Band * Exp(-t * 30) * 1.2f + Tine(t - 0.05f, 880, 9) * 0.5f + Tine(t - 0.10f, 1320, 9) * 0.5f); }));
                case GodsNoise.Boom:
                    a = new Filter(420, 0.8f); b = new Filter(2200, 0.8f);
                    return Old(HeistSynth.One(1.7f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(58 * t + 1.4f * (1 - Exp(-t * 16))) * Exp(-t * 4.2f) * 2.2f + a.Low * Exp(-t * 3.4f) * 2.4f + b.Band * Exp(-t * 9) * 1.1f); }), 5, 40f);
                case GodsNoise.Splash: a = new Filter(1500, 0.9f); b = new Filter(420, 1.2f); return Old(HeistSynth.One(1.1f, 0.8f, t => { float w = hiss.Next(); if (((int)(t * Synth.Rate) & 31) == 0) a.Tune(2600 - 1900 * Clamp01(t * 1.6f), 1f); a.Run(w); b.Run(w); return Drive(a.Band * Bump(t / 1.05f) * 1.3f + b.Low * Exp(-t * 9) * 2f + Sin((260 + 500 * t) * t) * Exp(-t * 12) * 0.5f); }));
                case GodsNoise.Ice:
                    a = new Filter(4200, 5f);
                    return Old(HeistSynth.One(1.5f, 0.75f, t => { if (hiss.Next() > 0.9975f - 0.0015f * Exp(-t * 2)) q = 1f; q *= 0.95f; a.Run(hiss.Next() * q); float v = 0; for (int i = 0; i < 5; i++) v += Tine(t - i * 0.07f, 1870 + i * 431, 4.5f) * 0.2f; return Drive(a.Band * 3f + v); }), 3);
                case GodsNoise.Shards: a = new Filter(5200, 3f); return Old(HeistSynth.One(0.8f, 0.7f, t => { a.Run(hiss.Next()); float v = a.Band * Exp(-t * 26); for (int i = 0; i < 7; i++) v += Tine(t - i * 0.045f - 0.01f * (i % 3), 2100 + (i * 977 % 1900), 16) * 0.35f; return Drive(v); }), 3);
                case GodsNoise.Good: return Old(Tune(new[] { 72, 76, 79, 84, 88 }, 0.075f, 4f, 1.6f, 0.65f));
                case GodsNoise.Bad: return Old(HeistSynth.One(1.5f, 0.7f, t => { float v = 0; int[] k = { 70, 69, 65, 64, 58 }; for (int i = 0; i < 5; i++) v += Tine(t - i * 0.12f, HeistSynth.Hz(k[i]) * (1 + 0.03f * Sin(5 * t)), 3f); return Drive(v * 0.8f); }), 5, 40f);

                // ---- What becomes of them
                case GodsNoise.Settle: return Old(Tune(new[] { 84, 91 }, 0.09f, 11f, 0.5f, 0.45f));
                case GodsNoise.Gone: return Old(HeistSynth.One(1.3f, 0.5f, t => { p += (620 - 260 * t + 14 * Sin(6 * t)) / Synth.Rate; return (Sin(p) + 0.2f * Sin(2 * p)) * Bump(t / 1.25f); }));
                case GodsNoise.Bell: return Old(HeistSynth.One(2.8f, 0.8f, t => { float v = 0; for (int i = 0; i < 2; i++) { float d = t - i * 0.42f; if (d > 0) v += (Sin(392 * d) + 0.6f * Sin(392 * 2.41f * d) * Exp(-d * 2) + 0.4f * Sin(392 * 3.9f * d) * Exp(-d * 5) + 0.5f * Sin(196 * d)) * Exp(-d * 1.7f) * Clamp01(d * 400); } return Drive(v * 0.7f); }));
                case GodsNoise.Fall: // the big pipe
                    a = new Filter(520, 3f);
                    return Old(HeistSynth.One(1.6f, 0.85f, t => { float v = 0; float[] at = { 0f, 0.22f, 0.38f, 0.49f, 0.56f }; for (int i = 0; i < 5; i++) { float d = t - at[i]; if (d > 0) v += (Sin(233 * d) + 0.7f * Sin(371 * d) + 0.5f * Sin(622 * d)) * Exp(-d * 6) * (1f - i * 0.16f); } a.Run(hiss.Next()); return Drive(v + a.Band * Exp(-t * 8)); }));
                case GodsNoise.Ready: return Old(HeistSynth.One(1.8f, 0.8f, t => { float d = t % 0.6f; p += (440 + 330 * Clamp01(d * 2.2f)) / Synth.Rate; return Drive((HeistSynth.Saw(p) * 0.5f + Sin(p)) * 1.3f) * Clamp01(d * 60) * Clamp01((0.52f - d) * 30); }));
                case GodsNoise.Launch:
                    a = new Filter(260, 0.8f); b = new Filter(1300, 0.7f);
                    return Old(HeistSynth.One(4.5f, 0.95f, t => { float w = hiss.Next(), k = Clamp01(t * 2) * Exp(-Math.Max(0, t - 1.2f) * 0.85f); a.Run(w); b.Run(w); return Drive(a.Low * 4f + b.Low * 1.1f + Sin((44 + 9 * t) * t) * 0.8f) * k; }), 5, 40f);
                case GodsNoise.Deny: return Old(HeistSynth.One(0.3f, 0.55f, t => Drive((Sin(196 * t) + 0.6f * Sin(277 * t)) * 1.5f) * (Clamp01(t * 300) * Clamp01((0.10f - t) * 300) + Clamp01((t - 0.14f) * 300) * Clamp01((0.26f - t) * 300))));
                case GodsNoise.TimeUp: return Old(HeistSynth.One(3.4f, 0.8f, t => { float v = 0; for (int i = 0; i < 4; i++) { float d = t - i * 0.7f; if (d > 0) v += (Sin(147 * d) + 0.6f * Sin(147 * 2.76f * d) * Exp(-d * 3) + 0.4f * Sin(147 * 5.4f * d) * Exp(-d * 7)) * Exp(-d * 1.9f); } return Drive(v * 0.8f); }));

                // ---- The hallway has something to say
                case GodsNoise.Honk: a = new Filter(900, 5f); b = new Filter(1900, 5f); return Old(HeistSynth.One(0.5f, 0.75f, t => { float k = t < 0.2f ? t / 0.2f : t < 0.26f ? 0 : (t - 0.26f) / 0.22f; p += (330 + 90 * Bump(k)) / Synth.Rate; float s = HeistSynth.Saw(p); a.Run(s); b.Run(s); return Drive((a.Band + b.Band) * 1.4f) * Bump(k); }));
                case GodsNoise.Flicker: a = new Filter(3800, 1.6f); return Old(HeistSynth.One(0.9f, 0.6f, t => { if (hiss.Next() > 0.9985f) q = 1f; q *= 0.996f; a.Run(hiss.Next()); return Drive((HeistSynth.Saw(100 * t) * 0.7f + a.Band * 0.8f) * q + Sin(70 * t) * Exp(-t * 9)); }));
                case GodsNoise.Cheer: return Crowd(11, 1.7f, 0.6f, 9, 470f, 1f, t => Clamp01(t * 9) * Clamp01((1.7f - t) * 1.2f), false);
                case GodsNoise.Scream: return Crowd(23, 1.5f, 0.6f, 9, 680f, 1f, t => Clamp01(t * 20) * Exp(-t * 1.4f), false);
                case GodsNoise.Tick: a = new Filter(1700, 4); return Old(HeistSynth.One(0.12f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(820 * t) * 0.8f + a.Band) * Exp(-t * 60); }));
                case GodsNoise.Look: // something very large comes close
                    a = new Filter(190, 1.6f); b = new Filter(75, 2f);
                    return Old(HeistSynth.One(3.2f, 0.95f, t => { float w = hiss.Next(), k = Bump(t / 3.1f); a.Run(w * k); b.Run(w); return Drive(a.Low * 2.2f + b.Band * 3f * k + (Sin(37 * t) + 0.6f * Sin(39.2f * t) + 0.3f * Sin(55.5f * t)) * k * 1.4f); }), 6, 48f);
                case GodsNoise.Won: return Old(Tune(new[] { 60, 64, 67, 72, 76, 79, 84 }, 0.13f, 2.2f, 3.2f, 0.7f, 0.004f));
                default: return Old(Tune(new[] { 72, 71, 67, 63, 60 }, 0.26f, 2.4f, 3.0f, 0.65f, -0.012f));
            }
        }
    }

    /// <summary>
    /// A waltz from a music box that somebody has recorded once too often: sixteen bars, the tape runs unevenly, and there's an
    /// organ in another room.
    /// </summary>
    sealed class GodsMusic
    {
        const int Rate = 22050, Step = 8820, Bars = 16, Bar = Step * 6 / 2, Length = Bar * Bars; // six steps of an eighth to the bar, 75 to the minute
        static readonly int[][] Chords =
        {
            new[] { 45, 60, 64 }, new[] { 44, 59, 64 }, new[] { 43, 60, 64 }, new[] { 42, 57, 62 }, new[] { 41, 57, 60 }, new[] { 40, 56, 62 }, new[] { 45, 60, 64 }, new[] { 40, 56, 62 },
            new[] { 45, 60, 64 }, new[] { 44, 59, 64 }, new[] { 43, 58, 64 }, new[] { 41, 57, 60 }, new[] { 38, 57, 65 }, new[] { 40, 56, 62 }, new[] { 45, 57, 61 }, new[] { 45, 57, 60 },
        };
        /// <summary>For every bar the eighth it starts on, and the note.</summary>
        static readonly int[][] Tune =
        {
            new[] { 0, 76, 2, 81, 4, 83 }, new[] { 0, 84, 4, 83 }, new[] { 0, 81, 2, 79, 4, 76 }, new[] { 0, 78 }, new[] { 0, 77, 2, 81, 4, 84 }, new[] { 0, 83, 4, 80 }, new[] { 0, 81 }, new[] { 2, 76, 3, 77, 4, 76, 5, 75 },
            new[] { 0, 76, 2, 81, 4, 83 }, new[] { 0, 86, 4, 84 }, new[] { 0, 82, 2, 81, 4, 79 }, new[] { 0, 81, 3, 77 }, new[] { 0, 74, 2, 77, 4, 81 }, new[] { 0, 80, 2, 83, 4, 76 }, new[] { 0, 81, 5, 85 }, new[] { 0, 81 },
        };

        readonly float[] box = new float[Length], far = new float[Length];
        public readonly Samples Made;

        static float Exp(float v) => (float)Math.Exp(v);

        void Pluck(int at, int note, float loud, float ring)
        {
            float hz = HeistSynth.Hz(note) * (1 + 0.0035f * ((note * 7 + at / 1000) % 5 - 2));
            for (int i = 0; i < Rate * 2; i++)
            {
                float d = (float)i / Rate, v = Synth.Sin(hz * d) + 0.5f * Synth.Sin(hz * 2.76f * d) * Exp(-d * 10) + 0.22f * Synth.Sin(hz * 5.4f * d) * Exp(-d * 26);
                box[(at + i) % Length] += v * Exp(-d * ring) * Math.Min(1, i / 20f) * Math.Min(1, (Rate * 2 - i) / 4000f) * loud;
            }
        }

        void Organ(int at, int note, float loud)
        {
            float hz = HeistSynth.Hz(note); int length = Bar + Bar / 3;
            for (int i = 0; i < length; i++)
            {
                float d = (float)i / Rate, k = (float)i / length;
                far[(at + i) % Length] += (Synth.Sin(hz * d) + 0.4f * Synth.Sin(hz * 2.004f * d) + 0.25f * Synth.Sin(hz * 2.996f * d)) * (float)Math.Sin(Math.PI * k) * loud * (1 + 0.2f * Synth.Sin(5.1f * d));
            }
        }

        public GodsMusic()
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar; var c = Chords[bar];
                Pluck(at, c[0] + 12, 0.42f, 2.2f);
                for (int beat = 1; beat < 3; beat++) { Pluck(at + beat * Bar / 3, c[1], 0.20f, 3.4f); Pluck(at + beat * Bar / 3 + 190, c[2], 0.20f, 3.4f); }
                var t = Tune[bar];
                for (int i = 0; i < t.Length; i += 2) Pluck(at + t[i] * Bar / 6 + (t[i] % 2) * 300, t[i + 1], 0.50f, 2.4f);
                foreach (int note in c) Organ(at, note, 0.055f);
            }
            var hiss = new Hiss(77);
            var low = new Filter(3000, 0.7f, Rate); var tone = new Filter(700, 0.7f, Rate); var thud = new Filter(1900, 1.5f, Rate);
            var mix = new float[Length * 2];
            float peak = 1e-4f, spark = 0, l = 0, r = 0;
            for (int round = 0; round < 2; round++) // once for the filters to settle
                for (int i = 0; i < Length; i++)
                {
                    float k = (float)i / Length; // everything uneven comes round with the loop
                    float at = i + 300f * Synth.Sin(k * 23f) + 70f * Synth.Sin(k * 97f) + 9f * Synth.Sin(k * 611f);
                    int a = (int)Math.Floor(at); float f = at - a; a = ((a % Length) + Length) % Length; int b = (a + 1) % Length, e = (a - 5512 + Length) % Length, e2 = (a - 8101 + Length) % Length;
                    low.Run(box[a] * (1 - f) + box[b] * f + 0.30f * box[e]); tone.Run(far[a] + 0.25f * box[e2]);
                    float w = hiss.Next(); if (hiss.Next() > 0.9994f) spark = 1f; spark *= 0.88f; thud.Run(spark * w);
                    l = Synth.Drive(low.Low * 0.9f + tone.Low * 1.1f) + w * 0.010f + thud.Band * 0.25f;
                    r = Synth.Drive(low.Low * 0.8f + tone.Low * 1.2f + 0.10f * box[e2]) + w * 0.010f + thud.Band * 0.25f;
                    mix[i * 2] = l; mix[i * 2 + 1] = r;
                }
            foreach (float v in mix) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < Length; i++) for (int s = 0; s < 2; s++) mix[i * 2 + s] = i % 2 == 0 ? (float)Math.Round(mix[i * 2 + s] * 0.85f / peak * 110f) / 110f : mix[i * 2 - 2 + s];
            Made = new Samples(mix, 2, Rate);
        }
    }
}
