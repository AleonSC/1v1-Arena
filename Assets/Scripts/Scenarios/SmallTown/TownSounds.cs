using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Tiny
{
    /// <summary>What a town on a table sounds like. The two of the music run side by side and are faded into each other.</summary>
    public enum Noise
    {
        Sneak, Chase, // the music
        Room, Train, Ticking, Pull, // these go on and on
        Step1, Step2, Step3, Drop, Climb, Dive, Gem, Seen, Bonk, Aboard, Off, Wind, Rattle,
        Raise, Slap, Poke, Thump, Knock, Ow, Crunch, Clang, Lift, Close, Floor1, Floor2,
        Whistle, Crash, Heart, Tick,
        Squash, Rich, Bell,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class TownSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];
        static readonly Queue<KeyValuePair<Noise, Samples>> made = new Queue<KeyValuePair<Noise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(Noise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)Noise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Town sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)Noise.Count) return;
                Samples samples = null;
                try { samples = TownSynth.Make((Noise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<Noise, Samples>((Noise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<Noise, Samples> one;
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
    public static class TownSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;

        /// <summary>One sound of so many seconds: t in, a sample out. Made as loud as asked.</summary>
        static Samples One(float seconds, float loud, Func<float, float> at)
        {
            var o = new float[(int)(Rate * seconds)];
            float peak = 1e-4f;
            for (int i = 0; i < o.Length; i++) { o[i] = at((float)i / Rate); peak = Math.Max(peak, Math.Abs(o[i])); }
            int fade = Math.Min(o.Length, Rate / 50);
            for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
            return new Samples(o);
        }

        /// <summary>The same, but its end runs into its start.</summary>
        static Samples Round(float seconds, float loud, Func<float, float> at)
        {
            int n = (int)(Rate * seconds), fade = Rate / 4;
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = at((float)i / Rate);
            var o = new float[n];
            float peak = 1e-4f; // once it's put together: where the two meet they can add up
            for (int i = 0; i < n; i++)
            {
                float v = raw[i];
                if (i < fade) { float k = (float)i / fade; v = v * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1 - k); }
                o[i] = v;
                peak = Math.Max(peak, Math.Abs(v));
            }
            for (int i = 0; i < n; i++) o[i] *= loud / peak;
            return new Samples(o);
        }

        public static Samples Make(Noise noise)
        {
            var hiss = new Hiss(211 + (int)noise * 29);
            Filter a, b, c;
            float p = 0;
            switch (noise)
            {
                case Noise.Sneak: case Noise.Chase: return new TownMusic(noise).Made;

                // ---- Loops
                case Noise.Room: // a quiet house: a clock on the wall, and birds outside
                    a = new Filter(260, 0.6f); b = new Filter(2300, 8);
                    return Round(8f, 0.5f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w);
                        float k = t % 1f;
                        b.Run((k < 0.004f || k > 0.5f && k < 0.504f ? 1f : 0f) * w * 6f);
                        float Bird(float at, float hz, int times)
                        {
                            float v = 0;
                            for (int i = 0; i < times; i++) { float d = t - at - i * 0.15f; if (d > 0 && d < 0.10f) v += Sin((hz + 5200 * d * (i % 2 == 0 ? 1 : -0.6f)) * d) * Sin(d * 5f); }
                            return v;
                        }
                        return a.Low * 0.35f + b.Band * 0.16f + Bird(0.9f, 3300, 4) * 0.05f + Bird(3.6f, 2700, 3) * 0.04f + Bird(5.9f, 3650, 5) * 0.035f;
                    });
                case Noise.Train: // little wheels on little joints, and a motor
                    a = new Filter(1700, 2.2f); b = new Filter(420, 1.2f);
                    return Round(2.4f, 0.7f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 2; i++) { float k = (t + i * 0.09f) % 0.4f; v += Exp(-k * 75) * (i == 0 ? 1f : 0.7f); }
                        float w = hiss.Next();
                        a.Run(w * v); b.Run(w);
                        float chuff = (t % 0.2f) / 0.2f;
                        return a.Band * 1.1f + Sin(620 * t) * v * 0.14f + b.Band * 0.30f * Exp(-chuff * 5) + Drive(Saw(95 * t) * 0.6f) * 0.10f + Sin(190 * t) * 0.08f;
                    });
                case Noise.Ticking: // a clockwork mouse of a man
                    a = new Filter(3400, 5); b = new Filter(1500, 4);
                    return Round(1f, 0.6f, t =>
                    {
                        float k = t % 0.1f, w = hiss.Next();
                        a.Run(k < 0.003f ? w * 5 : 0); b.Run(t % 0.2f < 0.004f ? w * 5 : 0);
                        return a.Band + b.Band * 0.9f + (Saw(23 * t) * w) * 0.05f;
                    });
                case Noise.Pull: // something that's stuck
                    a = new Filter(900, 7);
                    return Round(1.2f, 0.6f, t =>
                    {
                        float k = t % 0.3f;
                        p += (150 + 90 * k + 40 * Sin(7 * t)) / Rate;
                        a.Tune(700 + 900 * k, 6); a.Run(Saw(p) * 0.5f + hiss.Next() * 0.4f);
                        return a.Band * (0.3f + 0.7f * Exp(-k * 7));
                    });

                // ---- The tiny one
                case Noise.Step1: case Noise.Step2: case Noise.Step3:
                {
                    float hz = 1250 + 260 * ((int)noise - (int)Noise.Step1);
                    a = new Filter(hz, 1.6f); b = new Filter(260, 1.4f);
                    return One(0.11f, 0.5f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 70)); b.Run(w * Exp(-t * 46)); return a.Band * 0.8f + b.Band * 1.3f; });
                }
                case Noise.Drop: // down a hole
                    a = new Filter(1300, 1.5f);
                    return One(0.42f, 0.7f, t => { p += (760 * Exp(-t * 6) + 160) / Rate; a.Run(hiss.Next()); return Sin(p) * 0.6f * Exp(-t * 9) * Clamp01(t * 80) + a.Band * 0.35f * Exp(-t * 16) + Beat(t - 0.2f, 110) * 0.8f; });
                case Noise.Climb:
                    a = new Filter(1500, 1.8f);
                    return One(0.36f, 0.6f, t => { p += (240 + 900 * t * 1.6f) / Rate; a.Run(hiss.Next()); return Sin(p) * 0.5f * Exp(-t * 9) * Clamp01(t * 60) + a.Band * 0.5f * (Exp(-t * 24) + (t > 0.13f ? Exp(-(t - 0.13f) * 26) : 0)); });
                case Noise.Dive:
                    a = new Filter(900, 1.2f);
                    return One(0.55f, 0.7f, t => { float k = Clamp01(t / 0.32f); a.Tune(600 + 1900 * Sin(k * 0.5f), 1.4f); a.Run(hiss.Next()); return a.Band * Sin(k * 0.5f) + Beat(t - 0.30f, 88) * 0.9f + a.Low * (t > 0.3f ? Exp(-(t - 0.3f) * 13) * 0.7f : 0); });
                case Noise.Gem: // four little bells, one on top of the other
                {
                    int[] notes = { 84, 88, 91, 96 };
                    return One(1.5f, 0.8f, t => { float v = 0; for (int i = 0; i < notes.Length; i++) v += Bell(t - i * 0.065f, Hz(notes[i])) * (0.7f + 0.1f * i); return v; });
                }
                case Noise.Seen: // strings that saw it happen
                    a = new Filter(2600, 1.2f);
                    return One(0.9f, 0.8f, t =>
                    {
                        float v = 0, shake = 1 + 0.006f * Sin(13 * t);
                        foreach (float n in new[] { 74f, 75f, 80f, 86f }) v += Saw(Hz(n) * shake * t);
                        a.Run(v * (0.55f + 0.45f * Sin(17 * t)));
                        return a.Low * Clamp01(t * 90) * Exp(-t * 4.5f) + Beat(t, 70) * 0.8f;
                    });
                case Noise.Bonk:
                    return One(0.4f, 0.8f, t => { p += (430 * Exp(-t * 14) + 170) / Rate; return Drive(Sin(p) * 1.6f) * Exp(-t * 13) + Sin(940 * t) * Exp(-t * 28) * 0.5f; });
                case Noise.Aboard:
                    a = new Filter(1900, 4);
                    return One(0.5f, 0.6f, t => { a.Run(hiss.Next() * (Exp(-t * 60) + (t > 0.12f ? Exp(-(t - 0.12f) * 50) : 0))); return a.Band * 1.3f + Beat(t, 150) * 0.6f + Beat(t - 0.12f, 190) * 0.7f; });
                case Noise.Off:
                    a = new Filter(1100, 1.2f);
                    return One(0.4f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * 0.5f * Sin(Clamp01(t / 0.2f) * 0.5f) + Beat(t - 0.18f, 120); });
                case Noise.Wind: // three turns of a key
                    a = new Filter(2700, 5);
                    return One(0.95f, 0.65f, t =>
                    {
                        float turn = t % 0.3f, on = t < 0.88f && turn < 0.22f ? 1 : 0, k = t % 0.022f;
                        a.Run(on * (k < 0.003f ? hiss.Next() * 6 : 0));
                        return a.Band + on * Sin((620 + 700 * turn) * t) * 0.10f;
                    });
                case Noise.Rattle: // it all fell down round them: a pin, a button, a squeak
                    a = new Filter(3100, 7); b = new Filter(4700, 9);
                    return One(1.0f, 0.7f, t =>
                    {
                        float v = 0, w = 0, at = 0;
                        for (int i = 0; i < 9; i++) { at += 0.17f * (float)Math.Pow(0.80, i); float d = t - at + 0.17f; if (d > 0) v += Exp(-d * 95) * (i % 2 == 0 ? 1 : 0.6f); }
                        for (int i = 0; i < 6; i++) { float d = t - 0.05f - i * 0.11f; if (d > 0) w += Exp(-d * 120); }
                        a.Run(hiss.Next() * v); b.Run(hiss.Next() * w);
                        float s = t - 0.28f;
                        return a.Band + b.Band * 0.8f + (s > 0 && s < 0.18f ? Sin((1500 + 1400 * s * 4) * s) * Sin(s / 0.36f) * 0.35f : 0);
                    });

                // ---- The giant
                case Noise.Raise: // a sleeve goes up, slowly, a long way overhead
                    a = new Filter(300, 0.9f);
                    return One(0.8f, 0.8f, t => { float k = Clamp01(t / 0.8f); a.Tune(180 + 900 * k * k, 1.1f); a.Run(hiss.Next()); return a.Band * Sin(k * 0.5f) * (0.7f + 0.3f * Sin(9 * t)) + Sin((52 + 50 * k) * t) * 0.4f * Sin(k * 0.5f); });
                case Noise.Slap: // on a wooden table
                    a = new Filter(1300, 0.7f); b = new Filter(240, 2.4f); c = new Filter(3600, 0.8f);
                    return One(1.1f, 1f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 42)); b.Run(w * Exp(-t * 11)); c.Run(w * Exp(-t * 95)); return Drive(a.Band * 1.5f + c.Band * 1.1f + b.Band * 0.8f + Beat(t, 62) * 1.7f) + Rubble(t, 0.09f) * 0.10f * w; });
                case Noise.Poke:
                    a = new Filter(700, 1.6f); b = new Filter(310, 3f);
                    return One(0.6f, 0.9f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 60)); b.Run(w * Exp(-t * 20)); return Drive(a.Band + b.Band * 0.7f + Beat(t, 92) * 1.5f); });
                case Noise.Thump: // the whole table, and all the crockery that was ever on it
                    a = new Filter(150, 1.8f); b = new Filter(2900, 6); c = new Filter(4100, 8);
                    return One(2.1f, 1f, t =>
                    {
                        float w = hiss.Next(), all = 0;
                        a.Run(w * Exp(-t * 6));
                        for (int i = 0; i < 12; i++) { float d = t - 0.05f - i * 0.07f - 0.02f * (i % 3); if (d > 0) all += Exp(-d * 60) * (1 - i / 14f); }
                        b.Run(w * all); c.Run(hiss.Next() * all);
                        return Drive(Beat(t, 41) * 2.4f + a.Band * 1.3f) + (b.Band + c.Band * 0.7f) * 0.34f;
                    });
                case Noise.Knock: // knuckles on a cardboard roof
                    a = new Filter(520, 3.5f); b = new Filter(1150, 5);
                    return One(0.8f, 0.95f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 26)); b.Run(w * Exp(-t * 34)); return Drive(a.Band * 1.7f + b.Band + Beat(t, 120) * 1.2f) + Rubble(t - 0.08f, 0.07f) * w * 0.16f; });
                case Noise.Ow: // very large, very sorry for itself
                    a = new Filter(560, 5); b = new Filter(1000, 6); c = new Filter(2500, 5);
                    return One(1.25f, 0.95f, t =>
                    {
                        float k = Clamp01(t / 0.95f), on = Clamp01(t * 26) * Clamp01((1.1f - t) * 5);
                        p += (150 + 95 * Sin(Clamp01(k * 1.6f) * 0.5f) - 45 * k + 5 * Sin(6.5f * t)) / Rate;
                        a.Tune(760 - 400 * k, 5); b.Tune(1240 - 520 * k, 6);
                        float v = Drive((Saw(p) + 0.18f * hiss.Next()) * 1.4f) * on;
                        a.Run(v); b.Run(v); c.Run(v);
                        return a.Band * 1.3f + b.Band * 0.8f + c.Band * 0.25f;
                    });
                case Noise.Crunch: // balsa wood
                    a = new Filter(1500, 2.2f); b = new Filter(620, 2.2f);
                    return One(0.6f, 0.9f, t => { float w = hiss.Next(), k = Rubble(t, 0.035f); a.Run(w * k); b.Run(w * k); return Drive((a.Band + b.Band * 1.2f) * 1.6f); });
                case Noise.Clang: // tin
                    return One(1.1f, 0.8f, t => Drive((Sin(523 * t) + 0.8f * Sin(829 * t + 0.6f * Sin(60 * t)) + 0.6f * Sin(1373 * t) + 0.5f * Sin(2210 * t) * Exp(-t * 9)) * Exp(-t * 7)) * 0.7f + hiss.Next() * Exp(-t * 40) * 0.8f + Rubble(t - 0.1f, 0.05f) * hiss.Next() * 0.16f);
                case Noise.Lift: // cardboard off cardboard
                    a = new Filter(800, 2.5f); b = new Filter(260, 2);
                    return One(1.0f, 0.8f, t =>
                    {
                        float k = Clamp01(t / 0.9f), w = hiss.Next(), stick = 0.5f + 0.5f * Sin(31 * t + 2 * Sin(5 * t));
                        a.Tune(500 + 1300 * k, 2.5f); a.Run(w); b.Run(w);
                        return a.Band * stick * Exp(-t * 3.2f) * Clamp01(t * 30) + b.Band * 0.8f * Sin(k * 0.5f) + Beat(t, 105) * 0.8f;
                    });
                case Noise.Close:
                    a = new Filter(600, 2);
                    return One(0.6f, 0.9f, t => { a.Run(hiss.Next() * (Exp(-t * 40) + (t > 0.09f ? 0.6f * Exp(-(t - 0.09f) * 45) : 0))); return Drive(a.Band * 1.6f + Beat(t, 98) * 1.2f + Beat(t - 0.09f, 125) * 0.7f); });
                case Noise.Floor1: case Noise.Floor2: // socks on boards, seen from a table: something like the weather
                {
                    float hz = noise == Noise.Floor1 ? 38 : 34;
                    a = new Filter(190, 2.4f); b = new Filter(880, 9);
                    return One(0.9f, 0.85f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 9)); b.Run(w * (noise == Noise.Floor2 ? Sin(Clamp01((t - 0.2f) * 2.6f) * 0.5f) * (0.5f + 0.5f * Sin(27 * t)) : 0)); return Drive(Beat(t, hz) * 1.8f + a.Band * 0.6f) + b.Band * 0.16f; });
                }

                // ---- The train
                case Noise.Whistle:
                    a = new Filter(2400, 1);
                    return One(1.1f, 0.7f, t =>
                    {
                        float on = Clamp01(t * 30) * (t < 0.26f ? Clamp01((0.26f - t) * 40) : t > 0.34f ? Clamp01((t - 0.34f) * 30) * Clamp01((1.05f - t) * 7) : 0);
                        a.Run(hiss.Next());
                        return (Sin(1174 * t + 0.03f * Sin(9 * t)) + 0.8f * Sin(1397 * t) + 0.6f * Sin(1760 * t) + a.Band * 0.35f) * on;
                    });
                case Noise.Crash:
                    a = new Filter(1900, 3); b = new Filter(700, 2.4f);
                    return One(1.9f, 1f, t =>
                    {
                        float w = hiss.Next(), v = Rubble(t, 0.06f) + (t > 0.4f ? Rubble(t - 0.4f, 0.08f) * 0.7f : 0) + (t > 0.8f ? Rubble(t - 0.8f, 0.1f) * 0.5f : 0);
                        a.Run(w * v); b.Run(w * v);
                        return Drive((a.Band + b.Band) * 1.5f + Beat(t, 85) + Beat(t - 0.4f, 105) * 0.8f + Beat(t - 0.8f, 95) * 0.6f) + (Sin(987 * t) + Sin(1483 * t)) * Exp(-t * 6) * 0.15f + Sin(740 * t) * (t > 0.8f ? Exp(-(t - 0.8f) * 7) * 0.12f : 0);
                    });

                case Noise.Heart: // they have a very small one, and it's quick
                    return One(0.42f, 0.95f, t => Beat(t, 66) + Beat(t - 0.13f, 54) * 0.72f);
                case Noise.Tick:
                    return One(0.09f, 0.5f, t => (Sin(1750 * t) * 0.8f + Sin(3100 * t) * 0.4f) * Exp(-t * 75));

                // ---- The end
                case Noise.Squash: // quite a small sound, after all that
                    a = new Filter(900, 3); b = new Filter(1300, 0.7f);
                    return One(2.6f, 1f, t =>
                    {
                        float w = hiss.Next(), k = Clamp01(t / 0.25f);
                        a.Tune(1500 - 1100 * k, 4); a.Run(w * Exp(-t * 12)); b.Run(w * Exp(-t * 42));
                        p += (420 * Exp(-t * 9) + 60) / Rate;
                        float v = Drive(b.Band * 1.4f + a.Band * 1.5f + Beat(t, 55) * 1.8f + Sin(p) * Exp(-t * 11) * 0.7f);
                        // And a trombone that is sorry to hear it.
                        float[] notes = { 58, 57, 56, 55 };
                        for (int i = 0; i < 4; i++)
                        {
                            float d = t - 0.75f - i * 0.3f, long_ = i == 3 ? 0.9f : 0.27f;
                            if (d < 0 || d > long_) continue;
                            float hz = Hz(notes[i]) * (1 + (i == 3 ? 0.018f * Sin(6 * d) * Clamp01(d * 4) - 0.03f * d : 0));
                            v += (Saw(hz * d) * 0.5f + Sin(hz * d) + 0.5f * Sin(hz * 2 * d)) * 0.24f * Clamp01(d * 30) * Clamp01((long_ - d) * 14);
                        }
                        return v;
                    });
                case Noise.Rich: // a very small fanfare
                {
                    int[] notes = { 79, 84, 88, 91, 88, 91, 96 };
                    float[] when = { 0, 0.14f, 0.28f, 0.42f, 0.70f, 0.84f, 0.98f };
                    a = new Filter(3000, 1);
                    return One(3.0f, 0.85f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < notes.Length; i++)
                        {
                            float d = t - when[i], long_ = i == 6 ? 1.5f : i == 3 ? 0.26f : 0.13f;
                            if (d < 0) continue;
                            if (d < long_) foreach (int up in new[] { 0, -5, -12 }) { float hz = Hz(notes[i] + up) * (1 + (i == 6 ? 0.004f * Sin(6 * d) : 0)); v += Saw(hz * d) * 0.13f * Clamp01(d * 60) * Clamp01((long_ - d) * 10); }
                            v += Bell(d, Hz(notes[i] + 12)) * 0.20f;
                        }
                        a.Run(v);
                        return a.Low;
                    });
                }
                case Noise.Bell: // an alarm clock: bedtime
                    return One(2.0f, 0.8f, t =>
                    {
                        float k = t % 0.05f, on = t < 1.35f ? 1 : Exp(-(t - 1.35f) * 6);
                        return (Sin(2093 * t) + 0.7f * Sin(3140 * t) + 0.5f * Sin(4410 * t)) * (0.35f + 0.65f * Exp(-k * 60)) * on * 0.5f + hiss.Next() * Exp(-k * 300) * on * 0.3f;
                    });
            }
            return One(0.05f, 0.01f, t => 0f);

            float Beat(float t, float hz) => t < 0 ? 0 : Drive(Sin(hz * t + 0.64f * (1 - Exp(-t * 34))) * 1.6f) * Exp(-t * 15) * Clamp01(t * 260);
            float Bell(float t, float hz) => t < 0 ? 0 : (Sin(hz * t) + 0.5f * Sin(hz * 2.76f * t) * Exp(-t * 9) + 0.25f * Sin(hz * 5.4f * t) * Exp(-t * 22)) * Exp(-t * 4.2f) * Clamp01(t * 700);
            // A lot of little knocks that come further and further apart. every: how far to begin with.
            float Rubble(float t, float every)
            {
                if (t < 0) return 0;
                float v = 0, at = 0;
                for (int i = 0; i < 14; i++) { float d = t - at; if (d < 0) break; v += Exp(-d * 85) * Exp(-i * 0.24f); at += every * (0.55f + 0.09f * i + 0.3f * (i * 7 % 3)); }
                return v;
            }
        }
    }

    /// <summary>
    /// The music: eight bars in G minor at 120 beats a minute, in two layers that fit on top of each other. Sneak goes on tiptoe: plucked
    /// strings, a bassoon and a music box. Chase has the same tune run for its life, with a tuba, a snare drum and somebody at a xylophone.
    /// </summary>
    sealed class TownMusic
    {
        const int Rate = 32000, Step = 4000, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 43, 43, 48, 43, 39, 41, 38, 38 }, Thirds = { 3, 3, 3, 3, 4, 4, 4, 4 };
        /// <summary>The tune, a note for every half beat of two bars and then its answer; 0 is a rest.</summary>
        static readonly int[] Tune =
        {
            67, 0, 70, 0, 74, 0, 73, 74, 0, 70, 0, 67, 0, 0, 66, 0, 72, 0, 75, 0, 79, 0, 78, 79, 0, 75, 0, 70, 67, 0, 0, 0,
            63, 0, 67, 0, 70, 0, 69, 70, 0, 72, 0, 69, 65, 0, 0, 0, 74, 73, 74, 0, 69, 0, 66, 0, 62, 0, 66, 69, 72, 0, 66, 0,
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public TownMusic(Noise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == Noise.Sneak) Sneak(bar * Bar, bar); else Chase(bar * Bar, bar);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        static float Exp(float v) => (float)Math.Exp(v);
        static float Sin(float p) => Synth.Sin(p);

        /// <summary>A finger on a string, and the wood under it.</summary>
        void Pizz(int at, int note, float loud, float pan)
        {
            float hz = TownSynth.Hz(note), die = 6f + note * 0.09f;
            int n = Rate / 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, bent = hz * t + 0.012f * hz * (1 - Exp(-t * 60)) / 60f;
                Put(at + i, (Sin(bent) + 0.6f * Sin(2 * bent) * Exp(-t * 9) + 0.42f * Sin(3 * bent) * Exp(-t * 16) + 0.2f * Sin(5 * bent) * Exp(-t * 34) + 0.35f * Sin(180 * t) * Exp(-t * 60)) * Exp(-t * die) * loud * Math.Min(1, i / 40f) * Math.Min(1, (n - i) / 1500f), pan, 0.45f);
            }
        }

        /// <summary>The bassoon: a reed, two formants, and an air of knowing better.</summary>
        void Reed(int at, int length, int note, float loud, float pan)
        {
            float hz = TownSynth.Hz(note);
            Filter a = new Filter(470, 3, Rate), b = new Filter(1150, 3, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, on = Math.Min(1, i / 700f) * Math.Min(1, (length - i) / 1500f), p = hz * t + 0.0016f * hz / 5f * Sin(5.2f * t);
                float v = TownSynth.Saw(p) - TownSynth.Saw(p + 0.22f);
                a.Run(v); b.Run(v);
                Put(at + i, (a.Band * 0.8f + b.Band * 0.35f + Sin(p) * 0.35f) * on * loud * (0.75f + 0.25f * Exp(-t * 9)), pan, 0.4f);
            }
        }

        void Box(int at, int note, float loud, float pan)
        {
            float hz = TownSynth.Hz(note);
            int n = Rate;
            for (int i = 0; i < n; i++) { float t = (float)i / Rate; Put(at + i, (Sin(hz * t) + 0.4f * Sin(hz * 3.93f * t) * Exp(-t * 16) + 0.2f * Sin(hz * 9.2f * t) * Exp(-t * 60)) * Exp(-t * 5.5f) * loud * Math.Min(1, i / 20f) * Math.Min(1, (n - i) / 1500f), pan, 0.7f); }
        }

        void Wood(int at, int note, float loud, float pan)
        {
            float hz = TownSynth.Hz(note);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, (Sin(hz * t) + 0.55f * Sin(hz * 3f * t) * Exp(-t * 30) + noise.Next() * 0.4f * Exp(-t * 260)) * Exp(-t * 19) * loud, pan, 0.35f); }
        }

        void Tuba(int at, int length, int note, float loud)
        {
            float hz = TownSynth.Hz(note);
            var f = new Filter(300, 1, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, on = Math.Min(1, i / 300f) * Math.Min(1, (length - i) / 1200f);
                if (i % 32 == 0) f.Tune(210 + 620 * Exp(-t * 11), 1.1f, Rate);
                f.Run(TownSynth.Saw(hz * t) * 0.6f + Sin(hz * t));
                Put(at + i, f.Low * on * loud, 0.5f, 0.12f);
            }
        }

        void Snare(int at, float loud)
        {
            var f = new Filter(2300, 0.8f, Rate);
            for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 27) + Sin(205 * t) * Exp(-t * 34) * 0.7f) * loud, 0.56f, 0.25f); }
        }

        void Drum(int at, float loud) { for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Sin(52 * t + 1.4f * (1 - Exp(-t * 40))) * 1.7f) * Exp(-t * 11) * loud, 0.5f, 0.1f); } }

        /// <summary>A whole section of strings, short and cross.</summary>
        void Strings(int at, int length, int note, float loud, float pan)
        {
            float hz = TownSynth.Hz(note);
            var f = new Filter(2600, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, on = Math.Min(1, i / 260f) * Math.Min(1, (length - i) / 900f);
                f.Run(TownSynth.Saw(hz * t) + TownSynth.Saw(hz * 1.0051f * t + 0.3f) + TownSynth.Saw(hz * 0.9956f * t + 0.6f));
                Put(at + i, f.Low * on * loud * (0.45f + 0.55f * Exp(-t * 10)), pan, 0.4f);
            }
        }

        void Sneak(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            // Tip, toe; tip, toe.
            Pizz(at, root, 0.44f, 0.42f);
            Pizz(at + 8 * Step, root - 5 < 36 ? root + 7 : root - 5, 0.36f, 0.42f);
            if (bar % 2 == 1) { Pizz(at + 14 * Step, root + 1, 0.22f, 0.42f); }
            foreach (int s in new[] { 4, 12 }) { Pizz(at + s * Step, root + 12 + third, 0.17f, 0.62f); Pizz(at + s * Step, root + 19, 0.15f, 0.66f); }
            // The bassoon has the tune an octave or two down, and a music box remembers some of it.
            for (int s = 0; s < 8; s++)
            {
                int note = Tune[bar * 8 + s];
                if (note == 0) continue;
                int long_ = 1;
                while (s + long_ < 8 && Tune[bar * 8 + s + long_] == 0 && long_ < 2) long_++;
                Reed(at + s * 2 * Step, (int)(Step * 2 * (long_ - 0.45f)), note - 12, 0.21f, 0.36f);
                if (bar >= 4 && s % 2 == 0) Box(at + s * 2 * Step, note + 24, 0.075f, 0.70f);
            }
            if (bar == 3) { int[] up = { 67, 70, 74, 79, 82 }; for (int k = 0; k < up.Length; k++) Box(at + (10 + k) * Step, up[k] + 12, 0.08f, 0.66f); }
            for (int s = 2; s < 16; s += 4) Wood(at + s * Step, 91, bar % 2 == 0 ? 0.030f : 0.042f, 0.74f);
        }

        void Chase(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            int[] chord = { 0, third, 7 };
            for (int s = 0; s < 16; s += 4)
            {
                Tuba(at + s * Step, Step * 2, s % 8 == 0 ? root - 12 : root - 5, 0.62f);
                Drum(at + s * Step, s % 8 == 0 ? 0.75f : 0.5f);
                foreach (int up in chord) Strings(at + (s + 2) * Step, Step + 1200, root + 12 + up, 0.12f, 0.36f + 0.03f * up);
                Snare(at + (s + 2) * Step, 0.27f);
                if (s % 8 == 4) Snare(at + (s + 3) * Step, 0.15f);
            }
            if (bar % 4 == 3) for (int s = 8; s < 16; s++) Snare(at + s * Step, 0.10f + 0.03f * (s - 8));
            for (int s = 0; s < 8; s++)
            {
                int note = Tune[bar * 8 + s];
                if (note != 0) { Strings(at + s * 2 * Step, Step * 2 - 500, note + 12, 0.105f, 0.60f); Wood(at + s * 2 * Step, note + 24, 0.17f, 0.68f); }
                // In between, the xylophone runs up and down the stairs.
                int[] stairs = { 0, third, 7, 12, 12 + third, 12, 7, third };
                Wood(at + (s * 2 + 1) * Step, root + 36 + stairs[(s + bar * 3) % 8], 0.105f, 0.72f);
            }
        }

        /// <summary>A living room.</summary>
        void Echo()
        {
            int[] taps = { 1153, 1499, 1867, 2213, 2659, 3121 };
            var lines = new float[taps.Length][];
            var damp = new float[taps.Length];
            for (int i = 0; i < taps.Length; i++) lines[i] = new float[taps[i]];
            // Twice round, so that the end of the loop rings on over its start.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Length; i++)
                    for (int k = 0; k < taps.Length; k++)
                    {
                        int j = (pass * Length + i) % taps[k], side = k % 2;
                        float back = lines[k][j];
                        damp[k] += (back - damp[k]) * 0.40f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.72f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.22f;
                    }
        }
    }
}
