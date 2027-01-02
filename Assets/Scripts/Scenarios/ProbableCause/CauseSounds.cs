using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>What can be heard on a bridge at night. The two of the music run side by side and are faded into each other.</summary>
    public enum StopNoise
    {
        Cool, Sweat, // the music
        Crickets, River, Idle, Siren, Chatter, Passing, Truck, Rummage, // these go on and on
        Step1, Step2, Step3, Latch, Cloth, Lid, Paper, Thud, Creak, Chosen, No, Tick,
        Whoop, Honk, Horn, Whoosh, Gust, Static, Squelch, Zap, Beep, Windows, Slap, Pen, Bark, Toss, Splash,
        Cop1, Cop2, Me1, Me2, Er, Hm, Gasp, Heart, Sting, Found, Busted, Away,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class CauseSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)StopNoise.Count];
        static readonly Queue<KeyValuePair<StopNoise, Samples>> made = new Queue<KeyValuePair<StopNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(StopNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)StopNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Probable Cause sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)StopNoise.Count) return;
                Samples samples = null;
                try { samples = StopSynth.Make((StopNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<StopNoise, Samples>((StopNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<StopNoise, Samples> one;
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
    public static class StopSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Mix(float a, float b, float t) => a + (b - a) * t;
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

        /// <summary>Somebody talking next door: how high every syllable is, against how high they talk. No words, only the tune of them.</summary>
        static Samples Mumble(float loud, float hz, float rough, float each, int seed, params float[] tune)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(500, 5), b = new Filter(1200, 6), c = new Filter(2600, 4);
            float p = 0, seconds = tune.Length * each + 0.12f;
            return One(seconds, loud, t =>
            {
                int n = Math.Min(tune.Length - 1, (int)(t / each));
                float k = t / each - n, vowel = 0.5f + 0.5f * Sin(n * 0.377f + seed * 0.13f), high = tune[n];
                if (high <= 0) return 0;
                float on = Clamp01(k * 7) * Clamp01((1.02f - k) * 5);
                if ((int)(t * Rate) % 64 == 0) { a.Tune(Mix(330, 720, vowel) * (hz > 140 ? 1.12f : 1f), 5); b.Tune(Mix(1900, 1050, vowel), 6); }
                p += hz * high * (1.04f - 0.09f * k) * (1 + 0.012f * Sin(5.5f * t)) / Rate;
                float voice = Drive((Saw(p) + 0.4f * Saw(p * 0.5f) * rough) * 1.2f) * on + hiss.Next() * (0.05f + 0.5f * Clamp01((0.12f - k) * 12)) * on;
                a.Run(voice); b.Run(voice); c.Run(voice);
                return a.Band * 1.3f + b.Band * 0.75f + c.Band * 0.2f;
            });
        }

        public static Samples Make(StopNoise noise)
        {
            var hiss = new Hiss(211 + (int)noise * 29);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case StopNoise.Cool: case StopNoise.Sweat: return new StopMusic(noise).Made;

                // ---- Loops
                case StopNoise.Crickets: // two of them and a ditch
                    a = new Filter(480, 0.6f);
                    return Round(6f, 0.45f, t =>
                    {
                        float Chirp(float every, float late, float hz, int times)
                        {
                            float k = (t + late) % every, on = 0;
                            for (int i = 0; i < times; i++) { float d = k - i * 0.031f; if (d > 0 && d < 0.024f) on = Sin(d / 0.048f); }
                            return on * (Sin(hz * t) + 0.3f * Sin(hz * 2.01f * t));
                        }
                        a.Run(hiss.Next());
                        return Chirp(0.75f, 0.1f, 4450, 4) * 0.18f + Chirp(1.2f, 0.5f, 4020, 5) * 0.11f + a.Low * 0.22f;
                    });
                case StopNoise.River: // a long way down, round the piers
                    a = new Filter(420, 0.7f); b = new Filter(1500, 1.1f); c = new Filter(90, 0.8f);
                    return Round(7f, 0.4f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(w); return a.Low * (0.75f + 0.25f * Sin(t / 3.5f)) + b.Band * 0.22f * (0.6f + 0.4f * Sin(t * 5 / 7f)) + c.Low * 0.8f; });
                case StopNoise.Idle: // it was a good engine once
                    a = new Filter(210, 1.5f); b = new Filter(1400, 1.1f);
                    return Round(2f, 0.85f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 4; i++) { float k = (t * 6.5f + i * 0.25f + (i == 2 ? 0.035f : 0)) % 1 / 6.5f; v += (Sin((58 + 4 * i) * k) * 1.3f + w * 0.5f * Exp(-k * 70)) * Exp(-k * 30) * (i == 2 ? 0.6f : 1); }
                        a.Run(v + w * 0.05f); b.Run(w * (0.4f + 0.6f * Clamp01(Sin(26 * t))));
                        return Drive(a.Low * 1.7f) + b.Band * 0.09f + Sin(97 * t) * 0.04f;
                    });
                case StopNoise.Siren: // stuck on the most annoying one
                    return Round(2f, 0.7f, t => { float k = 0.5f - 0.5f * (float)Math.Cos(t * Math.PI * 2 * 1.5); p += (640 + 820 * k) / Rate; return Drive((Saw(p) + 0.7f * Sin(p * 2)) * 1.1f) * 0.6f; });
                case StopNoise.Chatter: // the station has a lot to say, all of it numbers
                    a = new Filter(1500, 1.6f); b = new Filter(650, 5); c = new Filter(2300, 1);
                    return Round(3f, 0.75f, t =>
                    {
                        float syl = t * 6 % 1, which = (float)Math.Floor(t * 6), on = Clamp01(syl * 9) * Clamp01((0.85f - syl) * 7) * ((int)which % 9 == 8 || (int)which % 9 == 4 ? 0 : 1);
                        if ((int)(t * Rate) % 128 == 0) b.Tune(420 + 520 * Clamp01(Sin(which * 0.29f) * 0.5f + 0.5f), 5);
                        p += (128 + 22 * Sin(which * 0.41f) - 12 * syl) / Rate;
                        b.Run(Saw(p) * on); c.Run(hiss.Next());
                        a.Run(Drive(b.Band * 3 + c.Band * (0.25f + 0.35f * on)));
                        return a.Band * 1.4f;
                    });
                case StopNoise.Passing: // tyres
                    a = new Filter(620, 0.8f); b = new Filter(2400, 0.7f); c = new Filter(110, 1.2f);
                    return Round(2f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(Saw(72 * t) + Saw(108.5f * t)); return a.Band * 0.9f + b.Band * 0.35f + c.Low * 0.3f; });
                case StopNoise.Truck: // eighteen of them
                    a = new Filter(300, 0.8f); b = new Filter(1500, 0.7f); c = new Filter(150, 1.6f);
                    return Round(2f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(Saw(43 * t) + 0.8f * Saw(64.5f * t) + 0.5f * Saw(86.5f * t)); return Drive(c.Low * 0.9f + a.Low * 0.9f) + b.Band * 0.32f * (0.75f + 0.25f * Sin(9 * t)); });
                case StopNoise.Rummage: // fingers where they don't belong
                    a = new Filter(1700, 1); b = new Filter(520, 2); c = new Filter(3900, 1.5f);
                    return Round(1.6f, 0.7f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 9; i++) { float k = (t - i * 0.178f - 0.05f * (i * 5 % 3) + 1.6f) % 1.6f; v += Clamp01(k * 60) * Exp(-k * (15 + 3 * (i % 4))) * (0.6f + 0.1f * (i * 7 % 5)); }
                        a.Run(w * v); b.Run(w * v); c.Run(w * v);
                        return a.Band + b.Band * 0.8f + c.Band * 0.4f;
                    });

                // ---- Small things
                case StopNoise.Step1: case StopNoise.Step2: case StopNoise.Step3: // boots on gravel
                {
                    int n = noise - StopNoise.Step1;
                    a = new Filter(1700 + 260 * n, 1.1f); b = new Filter(3900, 1.2f); c = new Filter(320, 1.2f);
                    return One(0.4f, 0.8f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 6; i++) { float k = t - i * (0.021f + 0.004f * n) - 0.008f * (i * 5 % 3); if (k > 0) v += Exp(-k * (50 + 9 * i)) * (1 - 0.12f * i); }
                        a.Run(w * v); b.Run(w * v); c.Run(w);
                        return a.Band * 1.1f + b.Band * 0.5f + c.Band * Exp(-t * 34) * 1.3f + Sin(76 * t) * Exp(-t * 40) * 0.7f;
                    });
                }
                case StopNoise.Latch: // plastic lets go of plastic
                    a = new Filter(2300, 4); b = new Filter(800, 2.5f);
                    return One(0.4f, 0.75f, t => { float w = hiss.Next(), v = 0; a.Run(w); b.Run(w); foreach (float at in new[] { 0f, 0.06f, 0.17f }) if (t > at) { float k = t - at; v += (a.Band * 1.5f + b.Band) * Exp(-k * 85) + (Sin(420 * k) * 0.5f + Sin(1130 * k) * 0.3f) * Exp(-k * 55); } return v; });
                case StopNoise.Cloth:
                    a = new Filter(2100, 0.9f); b = new Filter(600, 1.2f);
                    return One(0.55f, 0.6f, t => { float w = hiss.Next(); a.Tune(2600 - 1900 * t, 0.9f); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.6f) * Clamp01(t * 14) * Exp(-t * 7) * (0.7f + 0.3f * Sin(21 * t)); });
                case StopNoise.Lid: // cardboard
                    a = new Filter(1100, 2.2f); b = new Filter(3300, 1.2f);
                    return One(0.35f, 0.65f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band * 1.4f + Sin(260 * t) * 0.6f) * Exp(-t * 40) + (t > 0.09f ? (b.Band * 0.8f + a.Band * 0.6f) * Exp(-(t - 0.09f) * 26) : 0); });
                case StopNoise.Paper:
                    a = new Filter(4200, 0.9f); b = new Filter(1900, 1.4f);
                    return One(0.55f, 0.65f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 8; i++) { float k = t - i * 0.043f - 0.017f * (i * 3 % 4); if (k > 0) v += Exp(-k * 75) * (0.5f + 0.17f * (i * 5 % 4)); }
                        a.Run(w * v); b.Run(w * v);
                        return a.Band + a.High * 0.4f + b.Band * 0.7f;
                    });
                case StopNoise.Thud: // and shut
                    a = new Filter(420, 1.5f); b = new Filter(2000, 3);
                    return One(0.35f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((118 - 60 * t) * t) * Exp(-t * 26) * 1.3f + a.Band * Exp(-t * 32) * 1.4f + b.Band * Exp(-t * 90); });
                case StopNoise.Creak: // of all the moments
                    a = new Filter(900, 6); b = new Filter(2100, 5);
                    return One(0.8f, 0.85f, t => { p += (62 + 95 * t + 22 * Sin(3.1f * t)) / Rate; float pulse = (p % 1) < 0.12f ? 1 : -0.1f; if ((int)(t * Rate) % 64 == 0) { a.Tune(760 + 700 * t, 7); b.Tune(1900 + 900 * t, 6); } a.Run(pulse); b.Run(pulse); return (a.Band + b.Band * 0.7f) * Clamp01(t * 16) * Clamp01((0.8f - t) * 6); });
                case StopNoise.Chosen:
                    return One(0.35f, 0.5f, t => (Sin(880 * t) + 0.3f * Sin(1760 * t)) * Exp(-t * 22) + (t > 0.06f ? Sin(1320 * t) * Exp(-(t - 0.06f) * 17) * 0.8f : 0));
                case StopNoise.No:
                    return One(0.28f, 0.45f, t => Drive(Sin(139 * t) * 3) * (t % 0.14f < 0.09f ? 1 : 0) * Clamp01((0.28f - t) * 30));
                case StopNoise.Tick:
                    return One(0.09f, 0.5f, t => (Sin(1750 * t) * 0.8f + Sin(3100 * t) * 0.4f) * Exp(-t * 75));

                // ---- Big things
                case StopNoise.Whoop: // whoop, whoop
                    return One(1.5f, 0.8f, t => { float k = t % 0.62f / 0.62f; if (t > 1.24f) return 0; p += (520 + 1150 * k * k) / Rate; return Drive((Saw(p) + 0.6f * Sin(p * 2)) * 1.2f) * Clamp01(k * 25) * Clamp01((1 - k) * 12); });
                case StopNoise.Honk: // an apologetic little horn, but a horn
                    a = new Filter(1700, 1.1f);
                    return One(0.5f, 0.9f, t => { a.Run(Drive((Saw(392 * t) + Saw(494 * t) + 0.4f * Saw(196 * t)) * 1.4f)); return (a.Low + a.Band * 0.4f) * Clamp01(t * 60) * Clamp01((0.36f - t) * 24); });
                case StopNoise.Horn: // five notes that mean get out of the way
                    a = new Filter(1300, 0.9f); b = new Filter(500, 0.7f);
                    return One(2.2f, 0.95f, t =>
                    {
                        float near = Clamp01(0.35f + t * 0.4f), v = 0;
                        foreach (float hz in new[] { 277.2f, 329.6f, 370f, 440f, 554.4f }) v += Saw(hz * (1.03f - 0.01f * t) * t);
                        a.Run(Drive(v * 0.5f));
                        b.Run(hiss.Next());
                        return (a.Low + a.Band * 0.5f) * near * Clamp01(t * 20) * (t < 0.55f ? 1 : t < 0.68f ? 0 : Clamp01((2.1f - t) * 4)) + b.Low * 0.2f * near;
                    });
                case StopNoise.Whoosh: // it goes by, and so does your balance
                    a = new Filter(700, 0.7f); b = new Filter(200, 0.8f); c = new Filter(900, 1.3f);
                    return One(3f, 1f, t =>
                    {
                        float w = hiss.Next(), by = t < 0.25f ? Clamp01(t * 4) : Exp(-(t - 0.25f) * 2.1f), bend = t < 0.3f ? 1.05f : 0.86f, horn = 0;
                        p += 277.2f * bend / Rate; q += 370f * bend / Rate;
                        if (t < 1.1f) horn = Drive((Saw(p) + Saw(q)) * 1.2f) * by;
                        a.Run(w); b.Run(w); c.Run(horn);
                        return Drive(a.Low * by * 1.4f + b.Low * by * 3) + c.Low * 0.35f;
                    });
                case StopNoise.Gust:
                    a = new Filter(900, 2.2f);
                    return One(1.1f, 0.8f, t => { if ((int)(t * Rate) % 64 == 0) a.Tune(450 + 1500 * Clamp01(Sin(t * 0.45f)) + 160 * Sin(6 * t), 2.4f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 6) * Clamp01((1.1f - t) * 2.2f); });
                case StopNoise.Static: // somebody is about to say something
                    a = new Filter(2400, 0.9f); b = new Filter(900, 3);
                    return One(1.25f, 0.8f, t => { float w = hiss.Next(), on = Sin(23 * t) + Sin(37 * t + 0.3f) + 0.8f * Sin(61 * t) > -0.2f + 0.5f * (1 - t) ? 1 : 0.12f; a.Run(w); b.Run(w * on); return (a.Band * 1.1f * on + b.Band * 0.5f + Drive(Saw(217 * t) * 2) * 0.10f * on) * Clamp01(t * 60) * Mix(0.45f, 1, t / 1.25f); });
                case StopNoise.Toss: // out it goes
                    a = new Filter(1300, 1.8f); b = new Filter(2600, 1);
                    return One(0.4f, 0.6f, t => { float w = hiss.Next(); if ((int)(t * Rate) % 64 == 0) a.Tune(700 + 2300 * Clamp01(t * 5) - 1500 * Clamp01(t * 4 - 0.9f), 1.8f); a.Run(w); b.Run(w); return a.Band * Clamp01(t * 14) * Exp(-Math.Max(0, t - 0.10f) * 13) + b.Band * Exp(-t * 60) * 0.7f; });
                case StopNoise.Splash: // evidence, dissolving
                    a = new Filter(900, 0.9f); b = new Filter(3000, 1.2f); c = new Filter(260, 2);
                    return One(1.3f, 0.85f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        if ((int)(t * Rate) % 64 == 0) a.Tune(1500 - 900 * Clamp01(t * 3), 0.9f);
                        a.Run(w); b.Run(w); c.Run(w);
                        for (int i = 0; i < 6; i++) { float k = t - 0.24f - i * 0.12f - 0.05f * (i * 3 % 4); if (k > 0) v += Sin((520 + 130 * (i * 5 % 4)) * k * (1 + 2.2f * k)) * Exp(-k * 38) * 0.28f; }
                        return a.Band * 1.5f * Clamp01(t * 90) * Exp(-t * 5.5f) + b.Band * 0.6f * Clamp01(t * 12) * Exp(-t * 4) + c.Band * Exp(-t * 12) * 1.4f + v;
                    });
                case StopNoise.Squelch:
                    a = new Filter(1900, 1.5f);
                    return One(0.55f, 0.75f, t => { a.Run(hiss.Next()); return a.Band * (t < 0.24f ? 1.3f : 0) * Clamp01(t * 90) + (t > 0.27f ? Drive(Sin(1320 * t) * 1.6f) * (t < 0.36f || t > 0.42f && t < 0.52f ? 0.6f : 0) : 0); });
                case StopNoise.Zap:
                    a = new Filter(3000, 0.8f);
                    return One(0.5f, 0.85f, t => { float w = hiss.Next(), on = (w > 0.1f ? 1 : 0.35f) * (Sin(47 * t) + 0.5f * Sin(113 * t) > -0.2f ? 1 : 0.1f); a.Run(w * on); return (a.Band * 0.8f + a.High * 0.4f + Drive(Saw(100 * t) * 3) * 0.45f * on) * Clamp01(t * 300) * Exp(-t * 6); });
                case StopNoise.Beep:
                    return One(0.6f, 0.5f, t => (t < 0.11f ? Sin(1046 * t) : t > 0.15f && t < 0.26f ? Sin(1318 * t) : t > 0.30f ? Sin(1568 * t) * Exp(-(t - 0.30f) * 12) : 0) * 0.8f);
                case StopNoise.Windows: // the little motors, and rubber
                    a = new Filter(1200, 3); b = new Filter(2600, 1);
                    return One(1.5f, 0.6f, t => { p += (118 + 42 * Clamp01(t * 5) - 14 * t) / Rate; a.Run(Saw(p) + 0.6f * Saw(p * 2.02f)); b.Run(hiss.Next()); return (a.Band * 0.8f + a.Low * 0.25f + b.Band * 0.14f) * Clamp01(t * 18) * Clamp01((1.36f - t) * 30) + (t > 1.36f ? Sin(130 * t) * Exp(-(t - 1.36f) * 50) : 0); });
                case StopNoise.Slap: // a flat hand on a tin roof
                    a = new Filter(1500, 0.9f); b = new Filter(260, 3);
                    return One(1f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((a.Band * Exp(-t * 48) * 2.4f + Sin(148 * t) * Exp(-t * 11) + Sin(231 * t) * Exp(-t * 14) * 0.7f + Sin(357 * t) * Exp(-t * 18) * 0.5f + b.Band * Exp(-t * 14)) * 1.6f); });
                case StopNoise.Pen:
                    a = new Filter(3600, 2.2f);
                    return One(0.6f, 0.45f, t => { a.Run(hiss.Next()); return a.Band * Clamp01(Sin(7.5f * t) * 2) * Clamp01((0.55f - t) * 12) + (t > 0.5f ? Sin(700 * t) * Exp(-(t - 0.5f) * 120) : 0); });
                case StopNoise.Bark: // two, to be sure
                    a = new Filter(700, 3); b = new Filter(1500, 4);
                    return One(0.95f, 1f, t =>
                    {
                        float k = t < 0.45f ? t : t - 0.45f;
                        p += (210 + 290 * Clamp01(k * 24) * Exp(-k * 13)) / Rate;
                        float voice = Drive((Saw(p) + hiss.Next() * 0.7f) * 1.6f) * Clamp01(k * 80) * Exp(-k * 13);
                        a.Run(voice); b.Run(voice);
                        return Drive((a.Band * 1.4f + a.Low * 0.5f + b.Band * 0.9f) * 1.6f);
                    });

                // ---- Voices
                case StopNoise.Cop1: return Mumble(0.8f, 98, 1f, 0.14f, 41, 1f, 1.05f, 0.95f, 0f, 1.1f, 0.98f, 0.9f, 1.28f);
                case StopNoise.Cop2: return Mumble(0.8f, 98, 1f, 0.13f, 57, 0.95f, 1.1f, 1f, 1.04f, 0.9f, 1.18f, 1.34f);
                case StopNoise.Me1: return Mumble(0.75f, 172, 0.2f, 0.12f, 73, 1.1f, 1.25f, 1.05f, 0.95f, 0.88f);
                case StopNoise.Me2: return Mumble(0.75f, 172, 0.2f, 0.13f, 91, 1f, 1.18f, 1.3f, 0.92f);
                case StopNoise.Er: return Mumble(0.7f, 158, 0.3f, 0.30f, 19, 0.95f, 0.9f, 1.35f);
                case StopNoise.Hm: return Mumble(0.6f, 92, 1f, 0.26f, 23, 1f, 1.16f);
                case StopNoise.Gasp:
                    a = new Filter(1300, 2.4f); b = new Filter(2600, 2);
                    return One(0.65f, 0.85f, t => { float w = hiss.Next(), in_ = Clamp01(t * 20) * Clamp01((0.24f - t) * 12); p += (420 + 260 * Clamp01((t - 0.24f) * 9) - 300 * Clamp01(t - 0.3f)) / Rate; float cry = Saw(p) * Clamp01((t - 0.24f) * 30) * Clamp01((0.6f - t) * 6); if ((int)(t * Rate) % 64 == 0) a.Tune(900 + 1400 * Clamp01(t * 4), 2.4f); a.Run(w * in_ + cry); b.Run(w * in_ + cry); return a.Band * 1.2f + b.Band * 0.7f; });
                case StopNoise.Heart:
                    return One(0.5f, 0.95f, t => Beat(t, 58) + (t > 0.17f ? Beat(t - 0.17f, 47) * 0.72f : 0));

                // ---- What it all comes to
                case StopNoise.Sting: // strings, all of them nervous
                    return One(1.1f, 0.75f, t => { float v = 0; foreach (float hz in new[] { 622.3f, 659.3f, 932.3f, 987.8f }) v += Saw(hz * t + Sin(6.7f * t) * 0.03f) * 0.5f + Sin(hz * 2 * t) * 0.4f; return Drive(v * 0.5f) * Clamp01(t * 120) * Exp(-t * 4.5f); });
                case StopNoise.Found: // there it is
                    a = new Filter(300, 1.1f);
                    return One(1.8f, 1f, t => { float v = 0; foreach (float hz in new[] { 466.2f, 493.9f, 698.5f, 740f, 987.8f }) v += Sin(hz * t + Sin(6.1f * t) * 0.2f) + 0.5f * Sin(hz * 2 * t) + 0.3f * Sin(hz * 3 * t); a.Run(hiss.Next()); return Drive(v * 0.36f) * Clamp01(t * 150) * (Exp(-t * 2.8f) + 0.6f * Exp(-t * 15)) + Drive((Sin(56 * t) * Exp(-t * 9) + a.Band * Exp(-t * 16)) * 2); });
                case StopNoise.Busted: // dun, dun, DUN: and handcuffs
                    a = new Filter(1500, 0.9f); b = new Filter(4200, 5);
                    return One(3f, 0.95f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 3; i++)
                        {
                            float k = t - new[] { 0f, 0.32f, 0.64f }[i], root = Hz(new[] { 50, 50, 46 }[i]);
                            if (k < 0 || i < 2 && k > 0.30f) continue;
                            float on = Clamp01(k * 90) * Exp(-k * (i < 2 ? 6 : 1.7f));
                            foreach (float up in new[] { 1f, 1.5f, 2f, i < 2 ? 2.378f : 2.52f, 3f }) v += Saw(root * up * k) * on * 0.42f;
                        }
                        a.Run(Drive(v)); b.Run(hiss.Next());
                        float cuffs = 0;
                        for (int i = 0; i < 7; i++) { float k = t - 1.55f - i * 0.042f - (i > 3 ? 0.35f : 0); if (k > 0) cuffs += (b.Band * 1.3f + Sin(3100 * k) * 0.4f) * Exp(-k * 110); }
                        return a.Low * 1.1f + a.Band * 0.4f + cuffs * 0.5f;
                    });
                case StopNoise.Away: // a guitar that got away with it
                {
                    int[] tune = { 52, 56, 59, 62, 61, 59, 64, 68, 71, 76 };
                    a = new Filter(2100, 1.1f);
                    return One(3f, 0.9f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float k = t - i * 0.15f, hz = Hz(tune[i]) * (1 + (i == tune.Length - 1 ? 0.006f * Sin(5.5f * t) : 0)); if (k > 0) v += (Saw(hz * k) + 0.6f * Sin(hz * k) + 0.3f * Saw(hz * 1.004f * k)) * Exp(-k * (i == tune.Length - 1 ? 1.6f : 6)) * Clamp01(k * 400); }
                        a.Run(Drive(v * 0.8f));
                        return a.Low * 0.9f + a.Band * 0.3f;
                    });
                }
            }
            return One(0.05f, 0.01f, t => 0f);

            float Beat(float t, float hz) => Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 34)) * 0.4f) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
        }
    }

    /// <summary>
    /// The music: eight bars in E minor at 96 beats a minute, in two layers that fit on top of each other. Cool is a bass that has
    /// nothing to hide, brushes and an electric piano; Sweat puts a clavinet, congas and a held string over it.
    /// </summary>
    sealed class StopMusic
    {
        const int Rate = 32000, Step = 5000, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 40, 40, 45, 45, 40, 40, 48, 47 };
        static readonly int[][] Chords = { new[] { 0, 3, 7, 10, 14 }, new[] { 0, 3, 7, 10, 14 }, new[] { 0, 4, 7, 10, 14 }, new[] { 0, 4, 7, 10, 14 }, new[] { 0, 3, 7, 10, 14 }, new[] { 0, 3, 7, 10, 17 }, new[] { 0, 4, 7, 11, 14 }, new[] { 0, 4, 8, 10, 15 } };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(77);
        public readonly Samples Made;

        public StopMusic(StopNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == StopNoise.Cool) Cool(bar * Bar, bar); else Sweat(bar * Bar, bar);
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

        /// <summary>A finger on a fat string. slide: how many notes below it starts.</summary>
        void Bass(int at, int length, int note, float loud, float slide = 0)
        {
            var f = new Filter(420, 1.2f, Rate);
            float p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, hz = StopSynth.Hz(note - slide * Exp(-t * 26));
                p += hz / Rate;
                if (i % 32 == 0) f.Tune(240 + 780 * Exp(-t * 15), 1.3f, Rate);
                f.Run(StopSynth.Saw(p) * 0.6f + Synth.Sin(p) * 0.9f);
                Put(at + i, f.Low * loud * Exp(-t * 2.6f) * Math.Min(1, i / 70f) * Math.Min(1, (length - i) / 500f), 0.5f, 0.05f);
            }
        }

        /// <summary>An electric piano: a bell on top of a sine, and it wobbles.</summary>
        void Key(int at, int length, int note, float loud, float pan)
        {
            float hz = StopSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, wob = 0.5f + 0.35f * Synth.Sin(4.8f * t);
                Put(at + i, (Synth.Sin(hz * t + 0.32f * Exp(-t * 4) * Synth.Sin(hz * t)) + 0.16f * Synth.Sin(hz * 7.02f * t) * Exp(-t * 16)) * loud * Exp(-t * 1.9f) * Math.Min(1, i / 60f) * Math.Min(1, (length - i) / 1500f), pan * 0.5f + wob * 0.5f, 0.4f);
            }
        }

        /// <summary>A clavinet through a pedal that opens and shuts: what every bad idea in the seventies sounded like.</summary>
        void Clav(int at, int length, int note, float loud, float open)
        {
            float hz = StopSynth.Hz(note);
            var f = new Filter(700, 4, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(500 + open * 1900 * (float)Math.Sin(Math.Min(1, t * 7) * Math.PI) + 200 * Exp(-t * 30), 4, Rate);
                float w = hz * t % 1 < 0.22f ? 1 : -0.28f;
                f.Run(w);
                Put(at + i, (f.Band * 0.9f + f.Low * 0.25f) * loud * Exp(-t * 9) * Math.Min(1, i / 25f) * Math.Min(1, (length - i) / 300f), 0.36f, 0.22f);
            }
        }

        void Drum(int at, float loud) { for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(48 * t + 1.7f * (1 - Exp(-t * 40))) * 1.6f) * Exp(-t * 11) * loud, 0.5f, 0.05f); } }

        void Snap(int at, float loud, float hz, float pan)
        {
            var f = new Filter(hz, 1.3f, Rate);
            for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 30) + Synth.Sin(205 * t) * Exp(-t * 40) * 0.5f) * loud, pan, 0.45f); }
        }

        void Conga(int at, float hz, float loud, float pan) { for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t + 0.5f * (1 - Exp(-t * 60))) * Exp(-t * 17) + noise.Next() * Exp(-t * 190) * 0.4f) * loud, pan, 0.25f); } }

        void Hat(int at, float loud, float rate)
        {
            var f = new Filter(7400, 0.8f, Rate);
            for (int i = 0; i < Rate / 8; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * rate), 0.62f, 0.1f); }
        }

        void String(int at, int length, float from, float to, float loud, float pan)
        {
            var f = new Filter(2300, 0.8f, Rate);
            float p = 0, q = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length, hz = StopSynth.Hz(from + (to - from) * k + 0.12f * Synth.Sin(6.1f * t));
                p += hz / Rate; q += hz * 1.005f / Rate;
                f.Run(StopSynth.Saw(p) + StopSynth.Saw(q));
                Put(at + i, f.Low * loud * (0.75f + 0.25f * Synth.Sin(12.8f * t)) * Math.Min(1, i / 5000f) * Math.Min(1, (length - i) / 5000f), pan, 0.6f);
            }
        }

        void Cool(int at, int bar)
        {
            int root = Roots[bar] - 12;
            // It walks round the same corner every time, with its hands in its pockets.
            int[] when = { 0, 3, 6, 8, 11, 14 }, note = bar % 4 == 3 ? new[] { 0, 0, 10, 12, 7, 6 } : bar % 2 == 0 ? new[] { 0, 0, 10, 12, 10, 7 } : new[] { 0, 0, 3, 5, 6, 7 };
            for (int k = 0; k < when.Length; k++) Bass(at + when[k] * Step, Step * (k == 0 ? 3 : 2), root + note[k] + (root + note[k] < 28 ? 12 : 0), k == 0 ? 0.95f : 0.72f, k == 3 ? 2 : 0);
            Drum(at, 0.75f); Drum(at + 7 * Step, 0.4f); Drum(at + 10 * Step, 0.6f);
            Snap(at + 4 * Step, 0.42f, 2100, 0.44f); Snap(at + 12 * Step, 0.46f, 2100, 0.44f);
            for (int s = 0; s < 16; s++) { int late = s % 2 == 1 ? 420 : 0; Hat(at + s * Step + late, s % 4 == 2 ? 0.13f : s % 2 == 0 ? 0.08f : 0.045f, s % 8 == 6 ? 24 : 70); }
            var chord = Chords[bar];
            foreach (int s in bar % 2 == 0 ? new[] { 2, 9 } : new[] { 2, 6, 13 })
                for (int k = 1; k < chord.Length; k++) Key(at + s * Step + k * 130, Step * (s == 2 ? 4 : 3), Roots[bar] + 12 + chord[k], 0.075f, 0.35f + 0.08f * k);
            if (bar % 4 == 1) foreach (var n in new[] { (10, 22), (11, 24), (13, 19), (15, 17) }) Key(at + n.Item1 * Step, Step * 3, Roots[bar] + 12 + n.Item2, 0.10f, 0.7f);
        }

        void Sweat(int at, int bar)
        {
            int root = Roots[bar];
            int[] lick = { 0, -1, 12, 0, -1, 10, 12, -1, 0, 3, -1, 12, -1, 10, 7, 6 };
            for (int s = 0; s < 16; s++) if (lick[s] >= 0) Clav(at + s * Step, Step * (s % 4 == 2 ? 2 : 1), root + lick[s], s % 4 == 0 ? 0.34f : 0.25f, 0.35f + 0.65f * (s % 8 / 7f));
            foreach (var hit in new[] { (0, 190f, 0.26f), (3, 260f, 0.30f), (6, 260f, 0.24f), (7, 190f, 0.18f), (8, 190f, 0.26f), (10, 260f, 0.34f), (11, 260f, 0.22f), (13, 190f, 0.2f), (14, 320f, 0.32f) }) Conga(at + hit.Item1 * Step, hit.Item2, hit.Item3, 0.66f);
            for (int s = 0; s < 16; s++) Hat(at + s * Step, 0.05f + 0.03f * (s % 2), 95);
            // One long note that won't sit still, a little higher every bar.
            float[] high = { 76, 76, 77, 77, 78, 78, 79, 80 };
            String(at, Bar + 4000, high[bar], bar % 2 == 1 ? high[(bar + 1) % 8] : high[bar], 0.050f, 0.30f);
            String(at, Bar + 4000, high[bar] - 6, high[bar] - 6, 0.034f, 0.72f);
        }

        /// <summary>A small room round it.</summary>
        void Echo()
        {
            int[] taps = { 1693, 2311, 2957, 3769, 4591, 5701 };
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
                        damp[k] += (back - damp[k]) * 0.33f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.82f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.24f;
                    }
        }
    }
}
