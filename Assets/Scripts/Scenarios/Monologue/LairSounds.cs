using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Lair
{
    /// <summary>What the lair can sound like. The three of the music run side by side: Action comes in when it gets busy, Organ while the villain talks.</summary>
    public enum LairNoise
    {
        Sneak, Action, Organ, // the music
        Hum, Klaxon, Burning, Lift,
        Step1, Step2, Step3, Jump, Land, Slide, Swing, Punch1, Punch2, Thud, Pop, Tube, Yell, Ouch,
        Drop, Trapdoor, Warming, Beam, Lid, Splash, Chomp, Door, Shot1, Shot2, Bash,
        Click, Lever, Scratch, Sting, Meow, Button, Explosion1, Explosion2, Fire, Triumph,
        Say1, Say2, Say3, Say4, Say5, Say6, Say7, Say8, Ha1, Ha2,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class LairSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)LairNoise.Count];
        static readonly Queue<KeyValuePair<LairNoise, Samples>> made = new Queue<KeyValuePair<LairNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(LairNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)LairNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Monologue sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)LairNoise.Count) return;
                Samples samples = null;
                try { samples = LairSynth.Make((LairNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<LairNoise, Samples>((LairNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<LairNoise, Samples> one;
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
    public static class LairSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>The three resonances that make a vowel: ah, oh, ee, eh, oo, uh.</summary>
        static readonly float[][] Vowels = { new[] { 760f, 1180f, 2600f }, new[] { 480f, 860f, 2500f }, new[] { 300f, 2250f, 2950f }, new[] { 560f, 1800f, 2550f }, new[] { 330f, 820f, 2300f }, new[] { 640f, 1240f, 2500f } };

        /// <summary>
        /// Somebody saying a syllable of nothing in particular: a buzz through a mouth that goes from one vowel to another,
        /// after a consonant (0 none, 1 a hiss, 2 a pop, 3 a hum).
        /// </summary>
        static Samples Syllable(int seed, int from, int to, int start, float hz, float seconds, float bend, float breath)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(700, 7), b = new Filter(1200, 9), c = new Filter(2600, 10), s = new Filter(4800, 1.4f);
            float p = 0;
            return HeistSynth.One(seconds, 0.85f, t =>
            {
                float k = t / seconds, open = start == 0 ? Clamp01(t * 60) : Clamp01((t - (start == 2 ? 0.012f : 0.045f)) * 45), glide = Clamp01((k - 0.15f) * 1.6f);
                float on = open * Clamp01((seconds - t) * 24);
                p += hz * (1 + bend * (0.5f - k) + 0.012f * Sin(5.6f * t)) / Synth.Rate;
                float[] v = Vowels[from], w = Vowels[to];
                a.Tune(v[0] + (w[0] - v[0]) * glide, 7); b.Tune(v[1] + (w[1] - v[1]) * glide, 9); c.Tune(v[2] + (w[2] - v[2]) * glide, 10);
                float n = hiss.Next(), buzz = Drive(HeistSynth.Saw(p) * 1.1f + 0.35f * Sin(p)) + n * breath;
                a.Run(buzz); b.Run(buzz); c.Run(buzz); s.Run(n);
                float voice = (a.Band * 1.25f + b.Band * 0.85f + c.Band * 0.5f) * on;
                float before = start == 1 ? s.Band * Exp(-t * 42) * 1.1f : start == 2 ? s.Band * Exp(-t * 190) * 1.8f + Sin(130 * t) * Exp(-t * 55) * 0.7f : start == 3 ? Sin(p) * Clamp01(t * 60) * Clamp01((0.075f - t) * 40) * 0.5f : 0;
                return voice + before;
            });
        }

        /// <summary>A trumpet or three: bright while it's loud.</summary>
        static float Brass(ref float p, ref Filter f, float hz, float loud)
        {
            p += hz / Synth.Rate;
            f.Tune(400 + 4200 * loud, 0.9f);
            f.Run(HeistSynth.Saw(p) + 0.7f * HeistSynth.Saw(p * 1.004f) + 0.7f * HeistSynth.Saw(p * 0.997f));
            return f.Low * loud;
        }

        /// <summary>A few of them at once, each of them a note.</summary>
        static Samples Chord(float seconds, float loud, int[] notes, Func<float, float> shape, float fall = 0f)
        {
            var p = new float[notes.Length];
            var f = new Filter[notes.Length];
            for (int i = 0; i < f.Length; i++) { f[i] = new Filter(1200, 0.9f); p[i] = i * 0.31f; }
            return HeistSynth.One(seconds, loud, t => { float v = 0, e = shape(t); for (int i = 0; i < notes.Length; i++) v += Brass(ref p[i], ref f[i], HeistSynth.Hz(notes[i]) * (1 - fall * t), e); return Drive(v * 0.5f); });
        }

        public static Samples Make(LairNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(1301 + n * 31);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case LairNoise.Sneak: case LairNoise.Action: case LairNoise.Organ: return new LairMusic(noise).Made;
                case LairNoise.Lift: return LairMusic.Muzak();

                // ---- Loops
                case LairNoise.Hum: // a volcano with air conditioning
                    a = new Filter(120, 0.8f); b = new Filter(700, 0.7f);
                    return HeistSynth.Round(5f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * (1.6f + 0.6f * Sin(t / 5f)) + b.Low * 0.12f + (Sin(60 * t) + 0.4f * Sin(120 * t)) * 0.06f; });
                case LairNoise.Klaxon: // awooga, more or less
                    return HeistSynth.Round(1.1f, 0.6f, t =>
                    {
                        float k = t % 1.1f, hz = 340 + 150 * Clamp01(k * 5), on = Clamp01(k * 40) * Clamp01((0.62f - k) * 30);
                        p += hz / Synth.Rate;
                        return Drive(HeistSynth.Saw(p) * 1.3f + 0.6f * Sin(p * 2.01f)) * on;
                    });
                case LairNoise.Burning:
                    a = new Filter(900, 0.8f); b = new Filter(3600, 1.2f);
                    return HeistSynth.Round(1.5f, 0.7f, t => { float w = hiss.Next(); if (hiss.Next() > 0.996f) q = 1; q *= 0.994f; a.Run(w); b.Run(w); return a.Low * (0.6f + 0.25f * Sin(7 * t)) + b.Band * q * 2.2f; });

                // ---- The hero
                case LairNoise.Step1: case LairNoise.Step2: case LairNoise.Step3: // good shoes on concrete
                    a = new Filter(700 + 130 * (n - (int)LairNoise.Step1), 1.8f); b = new Filter(3200, 1.2f);
                    return HeistSynth.One(0.18f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * Exp(-t * 52) * 1.2f + b.Band * Exp(-t * 120) * 0.8f + Sin(140 * t) * Exp(-t * 60) * 0.7f; });
                case LairNoise.Jump:
                    a = new Filter(900, 1.2f);
                    return HeistSynth.One(0.32f, 0.6f, t => { a.Tune(600 + 3800 * t, 1.3f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 40) * Exp(-t * 10) + Sin((150 + 260 * t) * t) * Exp(-t * 16) * 0.5f; });
                case LairNoise.Land:
                    a = new Filter(420, 1.1f);
                    return HeistSynth.One(0.25f, 0.7f, t => { a.Run(hiss.Next()); return Sin(92 * t) * Exp(-t * 32) * 1.2f + a.Band * Exp(-t * 40) * 1.3f; });
                case LairNoise.Slide:
                    a = new Filter(1500, 0.9f);
                    return HeistSynth.One(0.62f, 0.7f, t => { a.Tune(2300 - 2400 * t, 1f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30) * Exp(-t * 3.6f) * (0.8f + 0.2f * Sin(31 * t)); });
                case LairNoise.Swing:
                    a = new Filter(900, 1.8f);
                    return HeistSynth.One(0.24f, 0.6f, t => { float k = t / 0.24f, e = (float)Math.Sin(Math.PI * Math.Pow(k, 0.7)); a.Tune(500 + 1900 * e, 1.8f); a.Run(hiss.Next()); return a.Band * e * e; });
                case LairNoise.Punch1: case LairNoise.Punch2: // louder than any real one
                    a = new Filter(noise == LairNoise.Punch1 ? 1300 : 1050, 1.1f); b = new Filter(3600, 1);
                    return HeistSynth.One(0.4f, 1f, t =>
                    {
                        float w = hiss.Next(), k = Math.Max(0, t - 0.018f);
                        a.Run(w); b.Run(w);
                        return Drive(b.Band * Exp(-t * 140) * 2.4f + a.Band * Exp(-k * 26) * 2.6f + Sin((noise == LairNoise.Punch1 ? 118 : 104) * t - 90 * t * t) * Exp(-t * 17) * 1.7f);
                    });
                case LairNoise.Thud:
                    a = new Filter(300, 1);
                    return HeistSynth.One(0.6f, 1f, t => { a.Run(hiss.Next()); return Drive(Sin(64 * t - 24 * t * t) * Exp(-t * 11) * 2 + a.Band * Exp(-t * 18) * 1.8f + (t > 0.13f ? a.Band * Exp(-(t - 0.13f) * 26) : 0)); });
                case LairNoise.Pop: // round again, like a cork
                    return HeistSynth.One(0.42f, 0.8f, t => { p += (180 + 900 * Clamp01(t * 14) * Exp(-t * 7) + 60 * Sin(17 * t)) / Synth.Rate; return Sin(p) * Clamp01(t * 200) * Exp(-t * 9); });
                case LairNoise.Tube: // in with a slurp, and off he goes
                    a = new Filter(700, 2); b = new Filter(2400, 1);
                    return HeistSynth.One(2.0f, 0.8f, t =>
                    {
                        float w = hiss.Next(), k = t / 2f, e = Clamp01(t * 12) * Clamp01((2f - t) * 5);
                        a.Tune(300 + 1500 * k + 500 * Exp(-t * 9), 3); b.Tune(1600 + 1500 * k, 1.4f); a.Run(w); b.Run(w);
                        return (a.Band * 1.3f + b.Band * 0.35f) * e + Sin((90 + 60 * k) * t) * e * 0.25f + (t < 0.2f ? Sin((900 - 3200 * t) * t) * Exp(-t * 24) * 0.8f : 0);
                    });
                case LairNoise.Yell: // aaaaaah
                    a = new Filter(780, 4); b = new Filter(1240, 5); c = new Filter(2600, 5);
                    return HeistSynth.One(1.2f, 0.8f, t =>
                    {
                        p += 270 * (1 + 0.35f * Clamp01(t * 5)) * (1 - 0.3f * t) * (1 + 0.03f * Sin(7 * t)) / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) + 0.4f * Sin(p)) + hiss.Next() * 0.12f;
                        a.Run(v); b.Run(v); c.Run(v);
                        return (a.Band * 1.3f + b.Band + c.Band * 0.35f) * Clamp01(t * 24) * Clamp01((1.2f - t) * 4);
                    });
                case LairNoise.Ouch: return Syllable(77, 0, 4, 0, 205, 0.34f, 0.7f, 0.25f);

                // ---- Traps
                case LairNoise.Drop: // four tons of press
                    a = new Filter(240, 0.9f); b = new Filter(2600, 1.2f); c = new Filter(900, 6);
                    return HeistSynth.One(1.3f, 1f, t =>
                    {
                        float w = hiss.Next(), ring = Sin(311 * t) * 0.5f + Sin(487 * t) * 0.4f + Sin(873 * t) * 0.3f + Sin(1390 * t) * 0.2f;
                        a.Run(w); b.Run(w); c.Run(w);
                        return Drive(Sin(48 * t - 10 * t * t) * Exp(-t * 6) * 2.4f + a.Low * Exp(-t * 7) * 3 + b.Band * Exp(-t * 45) * 2 + ring * Exp(-t * 6.5f) * 0.9f) + (t > 0.75f ? c.High * 0.22f * Clamp01((t - 0.75f) * 14) * Clamp01((1.3f - t) * 3) : 0);
                    });
                case LairNoise.Trapdoor: // two bangs and a creak
                    a = new Filter(900, 1.4f); b = new Filter(430, 8);
                    return HeistSynth.One(0.7f, 0.9f, t =>
                    {
                        float w = hiss.Next(), k = Math.Max(0, t - 0.09f);
                        a.Run(w); b.Run(w * 0.4f + (Exp(-(t * 46 % 1f) * 8) - 0.2f));
                        return Drive(a.Band * Exp(-t * 40) * 2.6f + Sin(110 * t) * Exp(-t * 20) * 1.4f + (t > 0.09f ? a.Band * Exp(-k * 30) * 2 + Sin(82 * k) * Exp(-k * 15) * 1.3f : 0)) + b.Band * Clamp01((t - 0.1f) * 9) * Exp(-(t - 0.1f) * 5) * 0.7f;
                    });
                case LairNoise.Warming: // it tells you, which is only fair
                    return HeistSynth.One(0.6f, 0.6f, t => { p += (500 + 2600 * t * t / 0.36f) / Synth.Rate; return (Sin(p) + 0.4f * Sin(p * 2.01f) + 0.25f * HeistSynth.Saw(p * 0.5f)) * (0.25f + 0.75f * t / 0.6f) * (0.75f + 0.25f * Sin(32 * t)); });
                case LairNoise.Beam:
                    a = new Filter(2600, 1.5f);
                    return HeistSynth.One(0.6f, 0.95f, t =>
                    {
                        p += (1500 * Exp(-t * 7) + 170) / Synth.Rate; a.Run(hiss.Next());
                        return Drive((HeistSynth.Saw(p) * 1.2f + Sin(p * 0.5f)) * Exp(-t * 4.5f) * Clamp01(t * 300) + a.Band * Exp(-t * 14) * 0.9f);
                    });
                case LairNoise.Lid:
                    a = new Filter(300, 4); b = new Filter(1800, 1);
                    return HeistSynth.One(0.9f, 0.7f, t => { float w = hiss.Next(); a.Tune(200 + 170 * t, 5); a.Run(w); b.Run(w); return (a.Band * 2 + b.Band * 0.35f + Sin((74 + 30 * t) * t) * 0.5f) * Clamp01(t * 14) * Clamp01((0.9f - t) * 6) * (0.75f + 0.25f * Sin(24 * t)); });
                case LairNoise.Splash:
                    a = new Filter(1200, 0.8f); b = new Filter(320, 0.9f);
                    return HeistSynth.One(1.3f, 0.95f, t => { float w = hiss.Next(); a.Tune(2600 * Exp(-t * 3) + 450, 0.8f); a.Run(w); b.Run(w); return a.Band * Exp(-t * 4) * Clamp01(t * 60) + b.Low * Exp(-t * 11) * 2.6f + Sin((240 + 900 * t) * t) * Exp(-t * 13) * 0.4f; });
                case LairNoise.Chomp:
                    a = new Filter(1700, 2);
                    return HeistSynth.One(0.4f, 1f, t => { float v = 0; a.Run(hiss.Next()); for (int i = 0; i < 2; i++) { float k = t - 0.07f - i * 0.15f; if (k > 0) v += a.Band * Exp(-k * 55) * 2.4f + Sin(150 * k) * Exp(-k * 32) * 1.5f; } return Drive(v); });
                case LairNoise.Door: // swish
                    a = new Filter(1500, 1.2f);
                    return HeistSynth.One(0.5f, 0.65f, t => { a.Tune(2400 - 3000 * t, 1.3f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30) * Exp(-t * 7) + (t > 0.3f ? Sin(120 * t) * Exp(-(t - 0.3f) * 40) * 0.7f : 0); });
                case LairNoise.Shot1: case LairNoise.Shot2:
                    a = new Filter(1900, 0.8f); b = new Filter(420, 0.9f);
                    return HeistSynth.One(0.5f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Low * Exp(-t * 42) * 3 + b.Low * Exp(-t * 13) * 2.2f + Sin((noise == LairNoise.Shot1 ? 170 : 150) * t - 260 * t * t) * Exp(-t * 26) * 1.2f + (t > 0.05f ? Sin((3200 - 3000 * t) * t) * Exp(-(t - 0.05f) * 11) * 0.22f : 0)); });
                case LairNoise.Bash:
                    a = new Filter(800, 1.4f);
                    return HeistSynth.One(0.4f, 0.95f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 34) * 2.6f + Sin(190 * t) * Exp(-t * 22) + (Sin(740 * t) + Sin(1130 * t) * 0.6f) * Exp(-t * 13) * 0.45f); });

                // ---- The villain and his desk
                case LairNoise.Click: a = new Filter(3000, 2); return HeistSynth.One(0.07f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 130) + Sin(1300 * t) * Exp(-t * 110) * 0.6f; });
                case LairNoise.Lever:
                    a = new Filter(1500, 3); b = new Filter(500, 2);
                    return HeistSynth.One(0.35f, 0.8f, t => { float w = hiss.Next(), k = Math.Max(0, t - 0.1f); a.Run(w); b.Run(w); return a.Band * Exp(-t * 60) * 1.4f + (t > 0.1f ? b.Band * Exp(-k * 28) * 2.4f + Sin(170 * k) * Exp(-k * 26) : 0); });
                case LairNoise.Scratch: // a record that didn't see it coming
                    a = new Filter(1400, 2.2f);
                    return HeistSynth.One(0.62f, 0.9f, t =>
                    {
                        float k = t < 0.2f ? t / 0.2f : 1 - (t - 0.2f) / 0.42f, fast = Math.Abs((float)Math.Sin(t * 13.5f));
                        a.Tune(500 + 3100 * k, 2.4f); a.Run(hiss.Next() * 0.9f + HeistSynth.Saw(p += (160 + 900 * k) / Synth.Rate) * 0.5f);
                        return Drive(a.Band * (0.25f + fast) * 1.6f) * Clamp01(t * 80) * Clamp01((0.62f - t) * 9);
                    });
                case LairNoise.Sting: // ...and the band agrees
                    return Chord(1.5f, 0.95f, new[] { 50, 57, 62, 65, 69, 73, 76 }, t => t < 0.11f ? Clamp01(t * 90) * Exp(-t * 9) : t < 0.19f ? 0.02f : Clamp01((t - 0.19f) * 90) * (0.55f + 0.45f * Exp(-(t - 0.19f) * 5)) * Clamp01((1.45f - t) * 1.6f));
                case LairNoise.Meow:
                    a = new Filter(900, 5); b = new Filter(1900, 6);
                    return HeistSynth.One(0.75f, 0.6f, t =>
                    {
                        float k = t / 0.75f, arch = (float)Math.Sin(Math.PI * Math.Min(1, k * 1.15f));
                        p += (520 + 240 * arch - 120 * k) / Synth.Rate;
                        a.Tune(700 + 800 * arch, 5); b.Tune(1500 + 1100 * arch, 6);
                        float v = HeistSynth.Saw(p) + hiss.Next() * 0.08f; a.Run(v); b.Run(v);
                        return (a.Band + b.Band * 0.8f) * Clamp01(t * 18) * Clamp01((0.75f - t) * 5);
                    });

                // ---- How it ends
                case LairNoise.Button: // a very big one, and then everything winding down
                    a = new Filter(700, 1.2f);
                    return HeistSynth.One(2.2f, 0.95f, t =>
                    {
                        a.Run(hiss.Next()); p += 420 * Exp(-Math.Max(0, t - 0.15f) * 1.7f) / Synth.Rate;
                        return Drive(a.Band * Exp(-t * 40) * 2.4f + Sin(105 * t) * Exp(-t * 18) * 1.7f) + (t > 0.15f ? (HeistSynth.Saw(p) * 0.4f + Sin(p * 0.5f) * 0.6f) * Clamp01((t - 0.15f) * 20) * Clamp01((2.2f - t) * 0.9f) * 0.7f : 0);
                    });
                case LairNoise.Explosion1: case LairNoise.Explosion2:
                    a = new Filter(900, 0.7f); b = new Filter(90, 0.9f); c = new Filter(2600, 0.8f);
                    return HeistSynth.One(1.8f, 1f, t =>
                    {
                        float w = hiss.Next(); a.Tune(2200 * Exp(-t * 5) + 160, 0.7f); a.Run(w); b.Run(w); c.Run(w);
                        return Drive(a.Low * Exp(-t * 3.2f) * 3 + b.Low * Exp(-t * 2.4f) * 6 + Sin((noise == LairNoise.Explosion1 ? 58 : 50) * t - 9 * t * t) * Exp(-t * 4) * 1.8f + c.Band * Exp(-t * 9) * (hiss.Next() > 0.6f ? 1.4f : 0.2f));
                    });
                case LairNoise.Fire: // the Doom Ray
                    a = new Filter(3000, 1); b = new Filter(200, 0.8f);
                    return HeistSynth.One(3.4f, 1f, t =>
                    {
                        float w = hiss.Next(), up = Clamp01(t / 0.35f); a.Run(w); b.Run(w);
                        p += (90 + 40 * Exp(-t * 2)) / Synth.Rate; q += (60 + 1700 * up * up) / Synth.Rate;
                        float on = t < 0.35f ? 0 : Clamp01((t - 0.35f) * 60) * Clamp01((3.4f - t) * 1.4f);
                        return Sin(q) * (t < 0.35f ? up * 0.5f : 0) + Drive((HeistSynth.Saw(p) * 1.4f + HeistSynth.Saw(p * 1.503f) + HeistSynth.Saw(p * 4.01f) * 0.5f + a.Band * 0.8f + b.Low * 2.2f) * (0.8f + 0.2f * Sin(27 * t))) * on;
                    });
                case LairNoise.Triumph: // for whoever strolls out
                    return Chord(2.6f, 0.9f, new[] { 50, 62, 66, 69, 74 }, t =>
                    {
                        float v = 0; float[] at = { 0, 0.18f, 0.36f, 0.72f }, len = { 0.12f, 0.12f, 0.26f, 1.7f };
                        for (int i = 0; i < 4; i++) if (t > at[i] && t < at[i] + len[i]) v = Clamp01((t - at[i]) * 80) * (0.6f + 0.4f * Exp(-(t - at[i]) * 6)) * Clamp01((at[i] + len[i] - t) * (i == 3 ? 1.4f : 30));
                        return Math.Max(v, 0.004f);
                    });

                // ---- Voices
                case LairNoise.Say1: return Syllable(31, 0, 5, 2, 168, 0.20f, 0.12f, 0.06f);
                case LairNoise.Say2: return Syllable(32, 1, 4, 1, 176, 0.22f, 0.2f, 0.06f);
                case LairNoise.Say3: return Syllable(33, 3, 2, 3, 182, 0.19f, -0.1f, 0.05f);
                case LairNoise.Say4: return Syllable(34, 5, 0, 2, 160, 0.18f, 0.05f, 0.06f);
                case LairNoise.Say5: return Syllable(35, 2, 3, 1, 190, 0.20f, 0.16f, 0.05f);
                case LairNoise.Say6: return Syllable(36, 4, 1, 3, 164, 0.23f, 0.1f, 0.06f);
                case LairNoise.Say7: return Syllable(37, 0, 2, 0, 186, 0.24f, 0.24f, 0.07f);
                case LairNoise.Say8: return Syllable(38, 1, 3, 2, 172, 0.19f, -0.06f, 0.05f);
                case LairNoise.Ha1: return Syllable(39, 0, 5, 1, 236, 0.17f, 0.35f, 0.4f);
                case LairNoise.Ha2: return Syllable(40, 0, 0, 1, 212, 0.19f, 0.4f, 0.4f);
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars in D minor at 132 beats a minute. Sneak is a bass, snapping fingers and a vibraphone; Action is
    /// the drums, the brass and a guitar with too much echo; Organ is the villain's own.
    /// </summary>
    sealed class LairMusic
    {
        const int Rate = 32000, Step = 3636, Bar = Step * 16, Bars = 16;
        // The chord of each bar, as steps above D: 0 is D minor, 5 is G minor, 8 is B flat, 7 is A.
        static readonly int[] Roots = { 0, 0, 0, 0, 5, 5, 0, 0, 8, 7, 0, 0, 5, 7, 0, 7 };
        static int[] Notes(int root) => root == 8 ? new[] { 0, 4, 7, 9 } : root == 7 ? new[] { 0, 4, 7, 10 } : new[] { 0, 3, 7, 9 };

        readonly int length;
        readonly float[] mix, room;
        readonly Hiss noise = new Hiss(57);
        public readonly Samples Made;

        LairMusic(int samples) { length = samples; mix = new float[length * 2]; room = new float[length * 2]; }

        public LairMusic(LairNoise part) : this(Bar * Bars)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                if (part == LairNoise.Sneak) Creep(bar * Bar, bar);
                else if (part == LairNoise.Action) Rush(bar * Bar, bar);
                else Church(bar * Bar, bar);
            }
            Made = Finish(part == LairNoise.Organ ? 0.55f : 0.3f, part == LairNoise.Organ ? 0.8f : 0.66f);
        }

        static float Exp(float v) => (float)Math.Exp(v);
        static float Sin(float v) => Synth.Sin(v);
        static float Hz(int note) => HeistSynth.Hz(note);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        // ---------------------------------------------------------------- who is in the band

        void Bass(int at, int note, float steps, float loud)
        {
            float hz = Hz(note), p = 0; int n = (int)(steps * Step * 0.92f); var f = new Filter(600, 1.2f, Rate);
            for (int i = 0; i < n; i++) { float t = (float)i / Rate; p += hz / Rate; f.Tune(260 + 1300 * Exp(-t * 16), 1.3f); f.Run(HeistSynth.Saw(p) * 0.7f + Sin(p)); Put(at + i, (f.Low + noise.Next() * Exp(-t * 170) * 0.2f) * loud * Exp(-t * 2.4f) * Math.Min(1, (n - i) / 500f), 0.5f, 0.06f); }
        }
        void Snap(int at, float loud, float pan) { var f = new Filter(2100, 5, Rate); for (int i = 0; i < Rate / 8; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.Band * (Exp(-t * 75) + 0.5f * Exp(-Math.Abs(t - 0.011f) * 300)) * loud * 2.4f, pan, 0.6f); } }
        void Hat(int at, float loud, float pan, float decay = 70f) { var f = new Filter(8200, 0.9f, Rate); for (int i = 0; i < Rate / 6; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * Exp(-t * decay) * loud, pan, 0.12f); } }
        void Kick(int at, float loud) { for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Sin(52 * t + 2.3f * (1 - Exp(-t * 34))) * 1.7f * Exp(-t * 13)) * loud, 0.5f, 0.05f); } }
        void Snare(int at, float loud) { var f = new Filter(2300, 0.8f, Rate); for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 22) * 1.3f + Sin(196 * t) * Exp(-t * 32) * 0.8f) * loud, 0.52f, 0.3f); } }
        void Vibe(int at, int note, float loud, float pan)
        {
            float hz = Hz(note);
            for (int i = 0; i < Rate * 2; i++) { float t = (float)i / Rate; Put(at + i, (Sin(hz * t) * Exp(-t * 2) + 0.3f * Sin(hz * 4 * t) * Exp(-t * 6) + 0.14f * Sin(hz * 9.9f * t) * Exp(-t * 16)) * (0.8f + 0.2f * Sin(5.4f * t)) * loud * Math.Min(1, i / 40f) * Math.Min(1, (Rate * 2 - i) / 3000f), pan, 0.5f); }
        }
        /// <summary>A guitar with springs in its amplifier, and the arm on it leaned on.</summary>
        void Twang(int at, int note, float steps, float loud)
        {
            float hz = Hz(note), p = 0; int n = (int)(steps * Step);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, v = 0; p += hz * (1 + 0.007f * Sin(5.8f * t) * Math.Min(1, t * 4)) / Rate;
                for (int k = 1; k <= 9; k++) v += Sin(p * k + 0.03f * k * k) / k * Math.Abs(Sin(k * 0.115f)) * Exp(-t * (1.3f + k * 0.8f));
                Put(at + i, Synth.Drive(v * 2.1f) * (0.75f + 0.25f * Sin(8.8f * t)) * loud * Math.Min(1, i / 30f) * Math.Min(1, (n - i) / 1200f), 0.36f, 0.75f);
            }
        }
        void Horns(int at, int root, int[] chord, float steps, float loud)
        {
            int n = (int)(steps * Step);
            foreach (int c in chord)
            {
                var f = new Filter(1500, 0.9f, Rate); float hz = Hz(root + c), p = noise.Range(0, 1);
                for (int i = 0; i < n; i++) { float t = (float)i / Rate, e = Math.Min(1, i / 260f) * (0.5f + 0.5f * Exp(-t * 7)) * Math.Min(1, (n - i) / 1400f); p += hz * (1 - 0.02f * Exp(-t * 40)) / Rate; f.Tune(500 + 4300 * e, 1); f.Run(HeistSynth.Saw(p) + 0.7f * HeistSynth.Saw(p * 1.005f)); Put(at + i, f.Low * e * loud * 0.32f, 0.62f, 0.35f); }
            }
        }
        void Pipe(int at, int note, float steps, float loud, float pan)
        {
            float hz = Hz(note); int n = (int)(steps * Step);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, v = Sin(hz * t) + 0.7f * Sin(hz * 2.002f * t) + 0.45f * Sin(hz * 3.003f * t) + 0.4f * Sin(hz * 4.005f * t) + 0.22f * Sin(hz * 6.01f * t) + 0.18f * Sin(hz * 8.02f * t) + 0.5f * Sin(hz * 1.004f * t);
                Put(at + i, v * loud * (0.88f + 0.12f * Sin(6.3f * t)) * Math.Min(1, i / 500f) * Math.Min(1, (n - i) / 1500f), pan, 0.8f);
            }
        }

        // ---------------------------------------------------------------- what they play

        static readonly int[] Creeping = { 0, 0, 3, 0, 6, 3, 8, 5, 11, 6, 12, 5, 14, 3 }; // sixteenth, steps above the root
        void Creep(int at, int bar)
        {
            int root = Roots[bar];
            for (int i = 0; i < Creeping.Length; i += 2)
            {
                int up = Creeping[i + 1]; if (root == 8 && up == 3) up = 4; if (root == 7) up = up == 6 ? 7 : up == 3 ? 4 : up;
                Bass(at + Creeping[i] * Step, 38 + root - (root > 5 ? 12 : 0) + up, i + 2 < Creeping.Length ? Creeping[i + 2] - Creeping[i] : 2, i == 0 ? 0.95f : 0.7f);
            }
            Snap(at + 4 * Step, 0.5f, 0.35f); Snap(at + 12 * Step, 0.55f, 0.65f);
            for (int s = 0; s < 16; s += 2) Hat(at + s * Step + (s % 4 == 2 ? Step / 4 : 0), s % 4 == 2 ? 0.13f : 0.07f, 0.6f, 90f);
            var c = Notes(root);
            if (bar % 4 == 1) { Vibe(at + 2 * Step, 62 + root + c[2], 0.24f, 0.7f); Vibe(at + 5 * Step, 62 + root + c[1], 0.22f, 0.65f); Vibe(at + 8 * Step, 61 + root, 0.26f, 0.72f); }
            else if (bar % 4 == 3) { for (int k = 0; k < 4; k++) Vibe(at + (6 + k * 2) * Step, 62 + root + c[k], 0.18f + 0.03f * k, 0.6f + 0.05f * k); }
            else if (bar % 4 == 2) { Vibe(at + 10 * Step, 74 + root % 7, 0.16f, 0.3f); }
        }

        // Start in sixteenths from the first bar, how long, and the note.
        static readonly int[] Tune =
        {
            0, 6, 62, 6, 2, 65, 8, 8, 69, 16, 6, 68, 22, 2, 67, 24, 8, 65, 32, 6, 62, 38, 2, 65, 40, 6, 69, 46, 2, 72, 48, 14, 73,
            64, 6, 67, 70, 2, 70, 72, 8, 74, 80, 6, 72, 86, 2, 70, 88, 8, 67, 96, 12, 69, 108, 4, 65, 112, 14, 62,
            128, 6, 70, 134, 2, 69, 136, 8, 65, 144, 6, 67, 150, 2, 69, 152, 8, 73, 160, 24, 74, 192, 6, 70, 198, 2, 74, 200, 8, 79, 208, 6, 76, 214, 2, 73, 216, 8, 69, 224, 28, 74,
        };
        void Rush(int at, int bar)
        {
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 10 } : new[] { 0, 3, 10, 14 }) Kick(at + s * Step, 0.85f);
            Snare(at + 4 * Step, 0.6f); Snare(at + 12 * Step, 0.65f);
            if (bar % 8 == 7) for (int s = 8; s < 16; s++) Snare(at + s * Step, 0.2f + 0.05f * (s - 8));
            for (int s = 0; s < 16; s++) Hat(at + s * Step, s % 4 == 2 ? 0.26f : 0.12f, 0.35f, s % 8 == 6 ? 18f : 80f);
            int root = Roots[bar];
            var c = Notes(root);
            if (bar % 2 == 1) { Horns(at + 6 * Step, 62 + root - (root > 5 ? 12 : 0), c, 1.4f, 0.7f); Horns(at + 10 * Step, 62 + root - (root > 5 ? 12 : 0), c, bar % 4 == 3 ? 5f : 1.6f, 0.8f); }
            if (bar == 0) for (int i = 0; i < Tune.Length; i += 3) Twang(Tune[i] * Step, Tune[i + 2] - 12, Tune[i + 1], 0.42f);
        }

        void Church(int at, int bar)
        {
            int root = Roots[bar], low = 38 + root - (root > 5 ? 12 : 0);
            var c = Notes(root);
            Pipe(at, low, 15.4f, 0.20f, 0.5f); Pipe(at, low - 12, 15.4f, 0.16f, 0.5f);
            for (int k = 0; k < 3; k++) Pipe(at, 62 + root + c[k] - (root > 5 ? 12 : 0), bar % 2 == 0 ? 11f : 15.4f, 0.09f, 0.35f + 0.15f * k);
            // Up and down the keys, the way they do.
            int[] run = { 0, 1, 2, 3, 2, 1 };
            for (int s = 0; s < 16; s += 2) { int k = run[(s / 2) % 6]; Pipe(at + s * Step, 74 + root + c[k] - (root > 5 ? 12 : 0), 1.7f, 0.065f, 0.7f - 0.05f * k); }
        }

        /// <summary>What plays in the tubes: two seconds of the most harmless tune in the world.</summary>
        public static Samples Muzak()
        {
            const int beat = 6400; // a fifth of a second
            var m = new LairMusic(beat * 11);
            int[] tune = { 76, 79, 77, 76, 74, 77, 76, 74, 72 };
            for (int i = 0; i < tune.Length; i++) m.Vibe(i * beat + (i % 2) * beat / 6, tune[i], 0.42f, 0.6f);
            foreach (int note in new[] { 60, 64, 67, 71 }) m.Pipe(0, note, beat * 4.6f / Step, 0.05f, 0.4f);
            foreach (int note in new[] { 62, 65, 69, 72 }) m.Pipe(beat * 5, note, beat * 4.6f / Step, 0.05f, 0.4f);
            for (int i = 0; i < 9; i++) { m.Hat(i * beat, i % 2 == 0 ? 0.12f : 0.2f, 0.5f, 60f); if (i % 3 == 0) m.Bass(i * beat, i < 5 ? 48 : 43, beat * 2f / Step, 0.5f); }
            return m.Finish(0.25f, 0.6f);
        }

        /// <summary>Puts them all in one room, and makes it as loud as it can be.</summary>
        Samples Finish(float wet, float keep)
        {
            int[] taps = { 1621, 2089, 2711, 3307, 4391, 5557 };
            var lines = new float[taps.Length][];
            var damp = new float[taps.Length];
            for (int i = 0; i < taps.Length; i++) lines[i] = new float[taps[i]];
            // Twice round, so that the end of the loop rings on over its start.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < length; i++)
                    for (int k = 0; k < taps.Length; k++)
                    {
                        int j = i % taps[k], side = k % 2;
                        float back = lines[k][j];
                        damp[k] += (back - damp[k]) * 0.45f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * keep;
                        if (pass == 1) mix[i * 2 + side] += back * wet;
                    }
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * 1.1f); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            return new Samples(mix, 2, Rate);
        }
    }
}
