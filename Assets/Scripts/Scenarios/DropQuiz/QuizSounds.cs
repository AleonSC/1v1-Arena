using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Quiz
{
    /// <summary>What the show can sound like.</summary>
    public enum QuizNoise
    {
        Music, Think, Goo, Crowd, // loops
        Card, Pop, Buzz, Buzz2, Dare, Pick, Dial, Tick, Roll, Right, Wrong, Huh,
        Bolt, Screw, Bell, Creak, Latch, Whistle, Splash, Plip,
        Clap, Cheer, Ooh, Gasp, Laugh, Win,
        Ba, Bo, Bi, Bu, Be, Bop, // how the host talks
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class QuizSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)QuizNoise.Count];
        static readonly Queue<KeyValuePair<QuizNoise, Samples>> made = new Queue<KeyValuePair<QuizNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(QuizNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)QuizNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Drop Quiz sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)QuizNoise.Count) return;
                Samples samples = null;
                try { samples = QuizSynth.Make((QuizNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<QuizNoise, Samples>((QuizNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<QuizNoise, Samples> one;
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
    public static class QuizSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Bells and brass, one note after the other.</summary>
        static Samples Notes(int[] tune, float gap, float tail, float loud, float brass)
        {
            float seconds = tune.Length * gap + tail;
            var a = new Filter(3200, 0.9f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < tune.Length; i++)
                {
                    float k = t - i * gap, hz = HeistSynth.Hz(tune[i]);
                    if (k <= 0) continue;
                    float e = Exp(-k * (i == tune.Length - 1 ? 2.4f : 6f)) * Clamp01(k * 300);
                    v += (HeistSynth.Saw(hz * k) * 0.5f * brass + Sin(hz * k) * 0.6f + (Sin(hz * 2 * k) * 0.3f + Sin(hz * 4.01f * k) * 0.25f * (1 - brass)) * Exp(-k * 7)) * e;
                }
                a.Run(v);
                return Drive(a.Low * 0.75f) * Clamp01((seconds - t) * 4);
            });
        }

        /// <summary>One syllable of television: a buzz through two vowels, small and cheerful.</summary>
        static Samples Say(float seconds, float from, float to, float one, float two, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(one, 4), b = new Filter(two, 5), thin = new Filter(1500, 0.8f);
            float p = 0;
            return HeistSynth.One(seconds, 0.7f, t =>
            {
                float k = t / seconds;
                p += (from + (to - from) * k) / Synth.Rate;
                float v = (HeistSynth.Saw(p) + (Sin(p) > 0.2f ? 0.6f : -0.4f)) + hiss.Next() * 0.08f + hiss.Next() * Exp(-t * 90) * 1.5f;
                a.Run(v); b.Run(v);
                thin.Run(a.Band * 1.4f + b.Band * 1.1f); // out of a small loudspeaker
                return Drive((thin.Band * 1.5f + thin.High * 0.5f) * 1.4f) * Clamp01(t * 70) * Clamp01((seconds - t) * 18);
            });
        }

        /// <summary>A room full of people, all with a different voice. hz, one and two: how high, and which vowel, from 0 to 1.</summary>
        static Samples People(float seconds, float loud, int many, Func<float, float> hz, Func<float, float> one, Func<float, float> two, Func<float, float> how, float breath, int seed)
        {
            var hiss = new Hiss(seed);
            var dice = new System.Random(seed);
            var own = new float[many]; var phase = new float[many]; var late = new float[many];
            for (int i = 0; i < many; i++) { own[i] = (dice.Next(3) == 0 ? 1.75f : 1f) * (0.80f + 0.45f * (float)dice.NextDouble()); phase[i] = (float)dice.NextDouble(); late[i] = 0.10f * (float)dice.NextDouble(); }
            Filter a = new Filter(600, 2.2f), b = new Filter(1100, 2.6f), c = new Filter(2600, 1.2f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < many; i++)
                {
                    float k = Clamp01((t - late[i]) / (seconds - 0.1f));
                    phase[i] += hz(k) * own[i] * (1 + 0.012f * Sin(t * (4 + i * 0.37f) + i)) / Synth.Rate;
                    v += HeistSynth.Saw(phase[i]) * how(k) * Clamp01((t - late[i]) * 20);
                }
                float at = t / seconds;
                if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(one(at), 2.2f); b.Tune(two(at), 2.6f); }
                v = v / (float)Math.Sqrt(many) + hiss.Next() * breath * how(at);
                a.Run(v); b.Run(v); c.Run(v);
                return Drive(a.Band * 1.2f + b.Band * 0.8f + c.Band * 0.22f) * Clamp01((seconds - t) * 5);
            });
        }

        /// <summary>Hands. how: how many of them, from 0 to 1.</summary>
        static Samples Hands(float seconds, float loud, Func<float, float> how, int seed)
        {
            var hiss = new Hiss(seed);
            var dice = new System.Random(seed);
            var ring = new float[8]; var tone = new Filter[8];
            for (int i = 0; i < 8; i++) tone[i] = new Filter(850 + 230 * i, 1.8f);
            int n = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                if (dice.NextDouble() < 130 * how(t / seconds) / Synth.Rate) ring[n++ % 8] = 0.6f + 0.4f * (float)dice.NextDouble();
                float v = 0, w = hiss.Next();
                for (int i = 0; i < 8; i++) { ring[i] *= 0.9965f; tone[i].Run(w * ring[i]); v += tone[i].Band; }
                return Drive(v * 1.5f) * Clamp01((seconds - t) * 3);
            });
        }

        public static Samples Make(QuizNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(7013 + n * 53);
            Filter a, b;
            float p = 0, q = 0, r = 0;
            switch (noise)
            {
                case QuizNoise.Music: return new QuizMusic().Made;
                case QuizNoise.Think: // a clock, and somebody at a bass who isn't sure either
                    a = new Filter(2600, 2.5f); b = new Filter(260, 1.4f);
                    return HeistSynth.Round(8f, 0.55f, t =>
                    {
                        float k = t % 0.5f, beat = t % 1f, half = t % 2f;
                        int bar = (int)(t / 2f) % 4;
                        float hz = HeistSynth.Hz(new[] { 33, 33, 36, 32 }[bar] + (half > 1.5f ? 7 : 0)), w = hiss.Next();
                        a.Run(w * Exp(-k * 190)); b.Run(HeistSynth.Saw(hz * half) * Exp(-(half > 1.5f ? half - 1.5f : half) * 3.2f));
                        float tick = a.Band * 1.7f + Sin((beat < 0.5f ? 1650 : 1240) * k) * Exp(-k * 130) * 0.5f;
                        float high = Sin(HeistSynth.Hz(new[] { 69, 72, 71, 68 }[bar]) * t) * 0.035f * (0.6f + 0.4f * Sin(5.5f * t));
                        return Drive(tick * 0.8f + b.Low * 1.5f + high * 2f);
                    });
                case QuizNoise.Goo: // bubbles, big and lazy
                {
                    var dice = new System.Random(3);
                    a = new Filter(220, 0.9f);
                    float hz = 200, age = 9, deep = 1;
                    return HeistSynth.Round(7f, 0.5f, t =>
                    {
                        age += 1f / Synth.Rate;
                        if (age > 0.22f && dice.NextDouble() < 5.0 / Synth.Rate) { age = 0; hz = 130 + 300 * (float)dice.NextDouble(); deep = 0.4f + 0.6f * (float)dice.NextDouble(); p = 0; }
                        p += hz * (1 + age * 6f) / Synth.Rate;
                        a.Run(hiss.Next());
                        return Sin(p) * Exp(-age * 24) * Clamp01(age * 300) * deep + a.Low * 0.18f;
                    });
                }
                case QuizNoise.Crowd: // a studio full of people who are nearly quiet
                    a = new Filter(480, 1.2f); b = new Filter(1300, 1.4f);
                    return HeistSynth.Round(7f, 0.35f, t => { float w = hiss.Next(), g = 0.7f + 0.2f * Sin(t / 7f * 9) + 0.15f * Sin(t / 7f * 23 + 0.4f); a.Run(w); b.Run(w); return a.Band * g + b.Band * 0.35f * g * (0.5f + 0.5f * Sin(t / 7f * 31)); });

                case QuizNoise.Card: // a big card flies in, and a harp
                    a = new Filter(1200, 1.1f);
                    return HeistSynth.One(1.2f, 0.7f, t =>
                    {
                        if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(700 + 5200 * t, 1.1f);
                        a.Run(hiss.Next());
                        float v = a.Band * Exp(-(t - 0.16f) * (t - 0.16f) * 130) * 0.9f;
                        for (int i = 0; i < 9; i++) { float k = t - 0.16f - i * 0.032f; if (k > 0) { float hz = HeistSynth.Hz(new[] { 60, 64, 67, 69, 72, 76, 79, 81, 84 }[i]); v += (Sin(hz * k) + 0.3f * Sin(hz * 2 * k)) * Exp(-k * 5) * 0.16f; } }
                        return Drive(v) * Clamp01((1.2f - t) * 4);
                    });
                case QuizNoise.Pop: return HeistSynth.One(0.16f, 0.6f, t => { p += (420 + 2600 * t) / Synth.Rate; return Sin(p) * Exp(-t * 26) * Clamp01(t * 400); });
                case QuizNoise.Buzz: case QuizNoise.Buzz2: // each their own, so that you know without looking
                {
                    bool two = noise == QuizNoise.Buzz2;
                    a = new Filter(two ? 2100 : 1300, 1.2f);
                    return HeistSynth.One(0.55f, 0.85f, t =>
                    {
                        float hz = two ? (t < 0.14f ? 392 : 523) : 196, v = two ? (Sin(hz * t) > 0 ? 0.6f : -0.6f) + (Sin(hz * 1.5f * t) > 0 ? 0.3f : -0.3f) : HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.26f * t);
                        a.Run(v);
                        return Drive(a.Low * 1.2f + Sin(90 * t) * Exp(-t * 30)) * Clamp01(t * 300) * Clamp01((0.55f - t) * 6);
                    });
                }
                case QuizNoise.Dare: // dun, dun... DUN
                    a = new Filter(1500, 0.9f); b = new Filter(300, 0.8f);
                    return HeistSynth.One(1.9f, 1f, t =>
                    {
                        float v = 0; b.Run(hiss.Next());
                        for (int i = 0; i < 3; i++)
                        {
                            float k = t - i * 0.21f; if (k <= 0) continue;
                            float e = Exp(-k * (i < 2 ? 12f : 2.1f)) * Clamp01(k * 200);
                            foreach (int up in new[] { 0, 7, 12, i == 2 ? 15 : 12, i == 2 ? 18 : 19 }) { float hz = HeistSynth.Hz((i == 2 ? 42 : 45) + up); v += (HeistSynth.Saw(hz * k) + HeistSynth.Saw(hz * 1.007f * k)) * 0.16f * e; }
                            v += Sin(58 * k + 0.8f * (1 - Exp(-k * 30))) * Exp(-k * 9) * 1.1f + b.Low * Exp(-k * 14) * 0.9f;
                        }
                        a.Run(v);
                        return Drive(a.Low * 1.3f) * Clamp01((1.9f - t) * 3);
                    });
                case QuizNoise.Pick: a = new Filter(3000, 1.4f); return HeistSynth.One(0.30f, 0.75f, t => { a.Run(hiss.Next()); float k = t - 0.07f; return Drive(a.Band * Exp(-t * 160) * 2f + Sin(660 * t) * Exp(-t * 26) * 0.6f + (k > 0 ? Sin(990 * k) * Exp(-k * 18) * 0.7f : 0)); });
                case QuizNoise.Dial: a = new Filter(2900, 2.2f); return HeistSynth.One(0.05f, 0.55f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 260) * 2f + Sin(1500 * t) * Exp(-t * 210) * 0.5f; });
                case QuizNoise.Tick: return HeistSynth.One(0.12f, 0.7f, t => (Sin(980 * t) + 0.4f * Sin(1960 * t)) * Exp(-t * 34) * Clamp01(t * 500));
                case QuizNoise.Roll: // a drum roll, and it swells
                    a = new Filter(1900, 0.8f); b = new Filter(190, 1.5f);
                    return HeistSynth.One(1.05f, 0.85f, t =>
                    {
                        float k = t * 27 + 0.02f * Sin(t * 13), hit = k - (float)Math.Floor(k);
                        float w = hiss.Next() * Exp(-hit * 5); a.Run(w); b.Run(w);
                        return Drive((a.Band * 1.2f + b.Band * 1.4f + Sin(185 * t) * Exp(-hit * 6) * 0.35f) * (0.35f + 0.65f * t)) * Clamp01((1.05f - t) * 30);
                    });
                case QuizNoise.Right: // a cymbal, and four bells
                {
                    a = new Filter(7200, 0.8f);
                    int[] bells = { 79, 84, 88, 91 };
                    return HeistSynth.One(1.5f, 0.85f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = a.High * Exp(-t * 4.5f) * 0.35f;
                        for (int i = 0; i < 4; i++) { float k = t - i * 0.075f, hz = HeistSynth.Hz(bells[i]); if (k > 0) v += (Sin(hz * k) + 0.45f * Sin(hz * 2.76f * k) * Exp(-k * 9)) * Exp(-k * 4f) * Clamp01(k * 500) * 0.34f; }
                        return Drive(v) * Clamp01((1.5f - t) * 4);
                    });
                }
                case QuizNoise.Wrong: // two horns that couldn't care less
                    a = new Filter(900, 1.6f);
                    return HeistSynth.One(1.05f, 0.9f, t =>
                    {
                        float hz = t < 0.30f ? 155 : 116 - 9 * (t - 0.30f), gate = t < 0.26f ? 1 : t < 0.32f ? 0 : 1;
                        p += hz / Synth.Rate; q += hz * 1.06f / Synth.Rate; r += (gate - r) * 0.004f;
                        a.Run(HeistSynth.Saw(p) + HeistSynth.Saw(q));
                        return Drive(a.Low * 1.5f) * r * Clamp01(t * 120) * Clamp01((1.05f - t) * 6);
                    });
                case QuizNoise.Huh: return HeistSynth.One(0.75f, 0.8f, t => { float hz = t < 0.2f ? 330 : 440 + 260 * (t - 0.2f) * (t - 0.2f) * 6; p += hz * (1 + 0.012f * Sin(6 * t)) / Synth.Rate; return Drive((Sin(p) + 0.4f * Sin(2 * p) + 0.2f * Sin(3 * p)) * Clamp01(Math.Abs(t - 0.2f) * 60)) * Clamp01(t * 60) * Clamp01((0.75f - t) * 7); });

                case QuizNoise.Bolt: // it rattles, it lets go, and it rings
                    a = new Filter(3400, 1.4f);
                    return HeistSynth.One(1.1f, 0.95f, t =>
                    {
                        a.Run(hiss.Next());
                        float k = t - 0.16f, rattle = t < 0.16f ? a.Band * Exp(-(t * 40 % 1) * 6) * 1.2f : 0;
                        return Drive(rattle + (k > 0 ? a.Band * Exp(-k * 70) * 2.2f + (Sin(1720 * k) + 0.7f * Sin(2890 * k) + 0.5f * Sin(4310 * k)) * Exp(-k * 7) * 0.42f + Sin(160 * k) * Exp(-k * 26) * 1.3f : 0)) * Clamp01((1.1f - t) * 5);
                    });
                case QuizNoise.Screw: a = new Filter(3000, 2f); return HeistSynth.One(0.72f, 0.7f, t => { float k = t * (30 - 12 * t) % 1; a.Run(hiss.Next()); return Drive(a.Band * Exp(-k * 9) * 1.7f + Sin(700 * t + 260 * t * t) * Exp(-k * 7) * 0.4f) * Clamp01((0.72f - t) * 14); });
                case QuizNoise.Bell: return HeistSynth.One(2.0f, 0.8f, t => Drive((Sin(1046 * t) + 0.6f * Sin(2093 * t) + 0.4f * Sin(3150 * t) * Exp(-t * 6) + 0.3f * Sin(5400 * t) * Exp(-t * 14)) * Exp(-t * 2.6f) * 0.7f) * Clamp01(t * 600) * Clamp01((2f - t) * 4));
                case QuizNoise.Creak: // steel that has had enough
                    a = new Filter(700, 5); b = new Filter(1650, 6);
                    return HeistSynth.One(0.95f, 0.85f, t =>
                    {
                        p += (46 + 70 * t + 18 * Sin(t * 3.1f)) / Synth.Rate;
                        float k = p - (float)Math.Floor(p), w = Exp(-k * 16) * (1 + 0.5f * hiss.Next());
                        if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(620 + 420 * t + 90 * Sin(t * 2.3f), 5); b.Tune(1500 + 900 * t, 6); }
                        a.Run(w); b.Run(w);
                        return Drive((a.Band + b.Band * 0.8f) * 2.6f) * Clamp01(t * 14) * Clamp01((0.95f - t) * 9);
                    });
                case QuizNoise.Latch: // and it opens
                    a = new Filter(1400, 0.9f); b = new Filter(3000, 1.4f);
                    return HeistSynth.One(1.0f, 1f, t =>
                    {
                        float w = hiss.Next(), k = t - 0.17f; a.Run(w); b.Run(w);
                        return Drive(b.Band * Exp(-t * 100) * 2f + Sin(140 * t) * Exp(-t * 30) + (k > 0 ? Sin(66 * k + 0.9f * (1 - Exp(-k * 26))) * Exp(-k * 8) * 1.9f + a.Band * Exp(-k * 20) * 1.8f + (Sin(290 * k) + 0.6f * Sin(468 * k)) * Exp(-k * 6) * 0.45f : 0)) * Clamp01((1f - t) * 5);
                    });
                case QuizNoise.Whistle: // the way down, as everybody knows it
                    a = new Filter(3000, 1.2f);
                    return HeistSynth.One(0.62f, 0.6f, t => { p += (1750 - 1900 * t + 40 * Sin(t * 8)) / Synth.Rate; a.Run(hiss.Next()); return (Sin(p) + 0.12f * Sin(2 * p) + a.Band * 0.10f) * Clamp01(t * 30) * Clamp01((0.62f - t) * 16); });
                case QuizNoise.Splash: // thick
                    a = new Filter(1300, 0.8f); b = new Filter(170, 0.9f);
                    return HeistSynth.One(1.9f, 1f, t =>
                    {
                        float w = hiss.Next(), glug = 0;
                        if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(500 + 2600 * Exp(-t * 6), 0.8f);
                        a.Run(w); b.Run(w);
                        for (int i = 0; i < 6; i++) { float k = t - 0.30f - i * (0.17f + 0.012f * i); if (k > 0 && k < 0.2f) glug += Sin((150 + 30 * (i * 7 % 5)) * k * (1 + k * 5)) * Exp(-k * 20) * Clamp01(k * 200); }
                        return Drive(b.Low * Exp(-t * 6) * 3.6f + Sin(54 * t + 1.3f * (1 - Exp(-t * 16))) * Exp(-t * 7) * 1.9f + a.Low * Exp(-t * 4.5f) * 1.6f + glug * 0.9f) * Clamp01((1.9f - t) * 3);
                    });
                case QuizNoise.Plip: return HeistSynth.One(0.32f, 0.7f, t => { p += (260 + 1500 * t) / Synth.Rate; return Drive(Sin(p) * Exp(-t * 17) * 1.3f) * Clamp01(t * 300); });

                case QuizNoise.Clap: return Hands(2.2f, 0.7f, k => k < 0.12f ? k / 0.12f : Clamp01((1 - k) * 1.3f), 71);
                case QuizNoise.Cheer: // everybody on their feet
                {
                    var roar = People(3.2f, 0.7f, 11, k => 260 + 130 * Clamp01(k * 5) - 60 * k, _ => 760, _ => 1350, k => Clamp01(k * 9) * (1 - 0.7f * k), 0.9f, 72);
                    var hands = Hands(3.2f, 0.7f, k => Clamp01(k * 8) * Clamp01((1 - k) * 2), 73);
                    int m = Math.Min(roar.data.Length, hands.data.Length);
                    for (int i = 0; i < m; i++) roar.data[i] = (roar.data[i] + hands.data[i]) * 0.66f;
                    return roar;
                }
                case QuizNoise.Ooh: return People(1.3f, 0.6f, 10, k => 190 + 90 * (float)Math.Sin(Math.PI * Math.Pow(k, 0.7)), _ => 380, _ => 820, k => Clamp01(k * 6), 0.25f, 74);
                case QuizNoise.Gasp: return People(0.75f, 0.6f, 9, k => 240 + 210 * k, _ => 700, _ => 1500, k => Clamp01(k * 8) * 0.6f, 2.4f, 75);
                case QuizNoise.Laugh: return People(2.3f, 0.65f, 11, k => 270 - 80 * k, _ => 720, _ => 1300, k => (float)Math.Pow(Clamp01(0.5f + 0.62f * Sin(k * 13f)), 1.6) * (1 - 0.75f * k), 0.5f, 76);
                case QuizNoise.Win: return Notes(new[] { 72, 72, 76, 79, 76, 79, 84, 88 }, 0.11f, 1.5f, 0.85f, 0.8f);

                case QuizNoise.Ba: return Say(0.10f, 300, 270, 800, 1300, 81);
                case QuizNoise.Bo: return Say(0.11f, 270, 245, 480, 900, 82);
                case QuizNoise.Bi: return Say(0.09f, 340, 360, 330, 2300, 83);
                case QuizNoise.Bu: return Say(0.10f, 255, 260, 350, 760, 84);
                case QuizNoise.Be: return Say(0.10f, 310, 320, 560, 1900, 85);
                default: return Say(0.13f, 285, 220, 620, 1050, 86);
            }
        }
    }

    /// <summary>
    /// The house band, in C and in swing: a walking bass, brushes, a vibraphone with the tune and brass that answers it. Sixteen bars,
    /// 132 to the minute.
    /// </summary>
    sealed class QuizMusic
    {
        const int Rate = 32000, Step = 4848, Bar = Step * 12, Bars = 16, Length = Bar * Bars; // three steps to a beat
        // The chords, by their lowest note, and their kind: 0 major, 1 minor, 2 seventh.
        static readonly int[] Roots = { 48, 45, 50, 43, 48, 45, 43, 48, 53, 54, 52, 45, 50, 43, 48, 43 }, Kinds = { 0, 2, 1, 2, 0, 2, 2, 0, 0, 1, 1, 2, 2, 2, 0, 2 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(78);
        public readonly Samples Made;

        public QuizMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            foreach (var one in new[] { (Step * 2, 0.20f), (1511, 0.24f), (2903, 0.17f), (4591, 0.11f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2; mix[to + 1] += room[i * 2] * one.Item2;
                }
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * 1.1f); peak = Math.Max(peak, Math.Abs(mix[i])); }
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

        void Kick(int at, float loud) { for (int i = 0; i < Rate / 6; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(50 * t + 0.9f * (1 - Exp(-t * 40))) * 1.7f) * Exp(-t * 18) * loud, 0.5f, 0.02f); } }

        void Snap(int at, float loud) // a rim, or two fingers
        {
            var f = new Filter(1900, 1.6f, Rate);
            for (int i = 0; i < Rate / 8; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 60) * 2f + Synth.Sin(1180 * t) * Exp(-t * 85) * 0.5f) * loud, 0.44f, 0.5f); }
        }

        void Ride(int at, float loud)
        {
            var f = new Filter(7600, 1.1f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.High * Exp(-t * 30) + f.Band * Exp(-t * 11) * 0.35f + Synth.Sin(5230 * t) * Exp(-t * 16) * 0.10f) * loud, 0.64f, 0.05f); }
        }

        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 4, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(hz * (1.8f + 6 * Exp(-t * 14)), 0.9f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.6f + Synth.Sin(hz * t) + noise.Next() * Exp(-t * 260) * 0.6f);
                Put(at + i, Synth.Drive(f.Low * 1.2f) * (0.35f + 0.65f * Exp(-t * 3.5f)) * Math.Min(1, i / 60f) * Math.Min(1, (length - i) / 400f) * loud, 0.48f, 0.03f);
            }
        }

        /// <summary>A bar of metal, a pipe under it, and a fan that turns in the pipe.</summary>
        void Vibes(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            int n = length + Rate / 3;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.30f * Synth.Sin(hz * 4 * t) * Exp(-t * 11) + 0.12f * Synth.Sin(hz * 10 * t) * Exp(-t * 40)) * Exp(-t * 2.7f) * (0.84f + 0.16f * Synth.Sin(5.6f * t)) * Math.Min(1, i / 40f) * Math.Min(1, (n - i) / 3000f) * loud, pan, 0.5f);
            }
        }

        void Brass(int at, int root, int kind, int length, float loud)
        {
            foreach (int up in new[] { 12 + (kind == 1 ? 3 : 4), 19, kind == 0 ? 21 : 22, 26 })
            {
                float hz = HeistSynth.Hz(root + up);
                var f = new Filter(1200, 1f, Rate);
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate, e = Math.Min(1, i / 260f) * Math.Min(1, (length - i) / 900f);
                    if ((i & 31) == 0) f.Tune(600 + 2500 * e * Exp(-t * 6), 1f, Rate);
                    f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.005f * t + 0.3f));
                    Put(at + i, f.Low * e * loud, 0.30f + 0.012f * up, 0.3f);
                }
            }
        }

        // When (in thirds of a beat), how long, which note. One line for every two bars.
        static readonly int[][] Tune =
        {
            new[] { 0, 2, 67, 2, 1, 72, 3, 2, 76, 5, 1, 79, 6, 5, 81, 12, 2, 79, 14, 1, 76, 15, 2, 73, 17, 1, 76, 18, 5, 69 },
            new[] { 0, 2, 69, 2, 1, 74, 3, 2, 77, 5, 1, 81, 6, 5, 84, 12, 2, 83, 14, 1, 79, 15, 2, 77, 17, 1, 74, 18, 5, 71 },
            new[] { 0, 2, 72, 2, 1, 76, 3, 2, 79, 5, 1, 84, 6, 5, 88, 12, 3, 85, 15, 3, 81, 18, 3, 79, 21, 2, 76 },
            new[] { 0, 2, 77, 2, 1, 74, 3, 2, 71, 5, 1, 74, 6, 2, 79, 8, 1, 77, 9, 2, 76, 11, 1, 74, 12, 8, 72 },
            new[] { 0, 3, 81, 3, 3, 77, 6, 3, 72, 9, 3, 77, 12, 3, 81, 15, 3, 78, 18, 3, 75, 21, 3, 78 },
            new[] { 0, 5, 79, 6, 3, 76, 9, 3, 71, 12, 5, 73, 18, 3, 76, 21, 3, 79 },
            new[] { 0, 2, 81, 2, 1, 78, 3, 2, 74, 5, 1, 78, 6, 5, 81, 12, 2, 83, 14, 1, 79, 15, 2, 77, 17, 1, 74, 18, 5, 77 },
            new[] { 0, 2, 84, 2, 1, 79, 3, 2, 76, 5, 1, 79, 6, 5, 84, 12, 3, 83, 15, 3, 86, 18, 5, 79 },
        };

        void Play(int at, int bar)
        {
            int root = Roots[bar], kind = Kinds[bar], next = Roots[(bar + 1) % Bars];
            Kick(at, 0.55f); Kick(at + 6 * Step, 0.45f); if (bar % 4 == 3) Kick(at + 11 * Step, 0.5f);
            Snap(at + 3 * Step, 0.30f); Snap(at + 9 * Step, 0.32f); if (bar % 4 == 3) Snap(at + 11 * Step, 0.2f);
            foreach (int s in new[] { 0, 3, 5, 6, 9, 11 }) Ride(at + s * Step, s % 6 == 3 ? 0.24f : s % 3 == 2 ? 0.12f : 0.17f);
            // It walks: the root, a third, a fifth, and then a step away from where the next bar begins.
            int low = root - 12;
            foreach (var (s, note) in new[] { (0, low), (3, low + (kind == 1 ? 3 : 4)), (6, low + 7), (9, next - 12 + (next > root ? -1 : 1)) }) Bass(at + s * Step, note, Step * 14 / 5, 0.52f);
            // The answer, after the tune has said something.
            if (bar % 2 == 1) { Brass(at + 8 * Step, root, kind, Step * 4 / 5, 0.055f); Brass(at + 11 * Step, root, kind, Step * 3 / 5, 0.060f); }
            else if (bar >= 8) Brass(at + 5 * Step, root, kind, Step * 4 / 5, 0.045f);
            if (bar % 2 != 0) return;
            var line = Tune[bar / 2];
            for (int i = 0; i < line.Length; i += 3) Vibes(at + line[i] * Step, line[i + 2], line[i + 1] * Step, 0.20f, 0.36f + 0.004f * (line[i + 2] - 60));
        }
    }
}
