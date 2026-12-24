using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Hockey
{
    /// <summary>What the arcade can sound like. The three of the music run side by side and are faded into each other.</summary>
    public enum HockeyNoise
    {
        Cool, Hot, Gold, // the music
        Air, Glide, Burn, Swirl,
        Hit1, Hit2, Hit3, Rail1, Rail2, Post, Bumper, PortalIn, PortalOut, HoleIn, HoleOut, Mill, Clunk, Goal, Won, Lost, Drop,
        TokenOut, TokenGone, Taken, UseFire, UseGhost, UseShield, UseGiant, UseFreeze, UseSplit, Blocked, FireShot, FireStop, Thawed,
        Blow, Warn, TwistOn, TwistOff, Golden, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class HockeySounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)HockeyNoise.Count];
        static readonly Queue<KeyValuePair<HockeyNoise, Samples>> made = new Queue<KeyValuePair<HockeyNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(HockeyNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)HockeyNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Hockey sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)HockeyNoise.Count) return;
                Samples samples = null;
                try { samples = HockeySynth.Make((HockeyNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<HockeyNoise, Samples>((HockeyNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<HockeyNoise, Samples> one;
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
    public static class HockeySynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Saw(float p) => HeistSynth.Saw(p);
        /// <summary>The bright, hollow wave of old arcade machines.</summary>
        static float Pulse(float p, float wide = 0.25f) => p - (float)Math.Floor(p) < wide ? 1f : -1f;
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>Notes one after the other, the way a machine says something nice.</summary>
        static float Tune(float t, float step, float ring, params int[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float k = t - i * step;
                if (k < 0) break;
                float hz = HeistSynth.Hz(notes[i]);
                v += (Pulse(hz * k) * 0.35f + Sin(hz * k) * 0.6f + Sin(hz * 2.003f * k) * 0.3f * Exp(-k * 9)) * Exp(-k * ring) * Clamp01(k * 500);
            }
            return v;
        }

        public static Samples Make(HockeyNoise noise)
        {
            var hiss = new Hiss(301 + (int)noise * 13);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case HockeyNoise.Cool: case HockeyNoise.Hot: case HockeyNoise.Gold: return new HockeyMusic(noise).Made;

                // ---- Loops
                case HockeyNoise.Air: // the blower under the table, and a room full of machines far off
                    a = new Filter(260, 0.8f); b = new Filter(3400, 0.6f);
                    return Round(4f, 0.4f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.5f + b.Band * 0.18f + (Sin(120 * t) + Sin(60 * t) * 0.8f) * 0.07f; });
                case HockeyNoise.Glide: // plastic on air: the pitch is turned up with its speed
                    a = new Filter(1500, 1.6f); b = new Filter(5200, 0.8f);
                    return Round(1.6f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band + b.Band * 0.5f; });
                case HockeyNoise.Burn:
                    a = new Filter(420, 0.8f); b = new Filter(1700, 1.1f);
                    return Round(1.5f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w * (0.5f + 0.5f * Sin(23 * t + Sin(3 * t)))); return Drive(a.Low * 2.6f + b.Band * 0.9f + (hiss.Next() > 0.9992f ? 2f : 0f)); });
                case HockeyNoise.Swirl: // space, going down the drain
                    a = new Filter(300, 3f);
                    return Round(2f, 0.7f, t => { a.Tune(240 + 130 * Sin(1.5f * t), 3f); a.Run(hiss.Next()); return a.Band * 1.4f + (Sin(55 * t + Sin(2 * t) * 0.6f) + Sin(82.5f * t) * 0.6f) * 0.5f * (0.7f + 0.3f * Sin(3 * t)); });

                // ---- The puck
                case HockeyNoise.Hit1: case HockeyNoise.Hit2: case HockeyNoise.Hit3: // hard plastic, and the hollow table under it
                    float up = 1f + 0.09f * (noise - HockeyNoise.Hit1);
                    a = new Filter(2700 * up, 2.2f); b = new Filter(240 * up, 2.4f);
                    return One(0.28f, 0.95f, t => { float w = hiss.Next(); a.Run(w * Exp(-t * 260)); b.Run(w * Exp(-t * 90)); return Drive(a.Band * 3.2f + (Sin(1460 * up * t) * 0.6f + Sin(2380 * up * t) * 0.4f) * Exp(-t * 95) + b.Band * 2.2f + Sin(168 * up * t) * Exp(-t * 30) * 0.8f); });
                case HockeyNoise.Rail1: case HockeyNoise.Rail2: // the same, off metal
                    float at = noise == HockeyNoise.Rail1 ? 1f : 1.13f;
                    a = new Filter(3300 * at, 3f);
                    return One(0.24f, 0.8f, t => { a.Run(hiss.Next() * Exp(-t * 220)); return a.Band * 2.4f + (Sin(990 * at * t) * 0.7f + Sin(2710 * at * t) * 0.35f + Sin(4180 * at * t) * 0.2f) * Exp(-t * 48) + Sin(205 * at * t) * Exp(-t * 42) * 0.6f; });
                case HockeyNoise.Post:
                    return One(0.9f, 0.9f, t => (Sin(1240 * t) + 0.7f * Sin(1975 * t) + 0.5f * Sin(3320 * t) + 0.3f * Sin(5210 * t)) * Exp(-t * 7) * (0.6f + 0.4f * Exp(-t * 60)) + Sin(190 * t) * Exp(-t * 40));
                case HockeyNoise.Bumper: // a pinball table's: a coil fires, a bell answers
                    a = new Filter(900, 1.5f);
                    return One(0.5f, 0.95f, t => { a.Run(hiss.Next()); return Drive(Sin((260 - 330 * t) * t) * Exp(-t * 24) * 1.6f + a.Band * Exp(-t * 70) * 1.8f) + (Pulse(784 * t) * 0.18f + Sin(1568 * t) * 0.45f + Sin(2352 * t) * 0.25f) * Exp(-t * 11); });
                case HockeyNoise.PortalIn:
                    return One(0.42f, 0.75f, t => { p += (240 + 2100 * t * t * 5) / Rate; q += (480 + 1500 * t) / Rate; return (Sin(p + Sin(q) * 0.4f) + 0.4f * Saw(p * 0.5f)) * Clamp01(t * 60) * Clamp01((0.42f - t) * 9); });
                case HockeyNoise.PortalOut:
                    a = new Filter(1800, 1f);
                    return One(0.5f, 0.75f, t => { p += (1500 * Exp(-t * 9) + 190) / Rate; a.Run(hiss.Next()); return Drive((Sin(p) + 0.4f * Saw(p)) * 1.5f) * Exp(-t * 7) + a.Band * Exp(-t * 18) * 0.6f; });
                case HockeyNoise.HoleIn:
                    a = new Filter(500, 1.6f);
                    return One(0.8f, 0.85f, t => { a.Tune(1800 * Exp(-t * 5) + 80, 1.8f); a.Run(hiss.Next()); p += (420 * Exp(-t * 5) + 32) / Rate; return a.Band * 1.4f * Clamp01(t * 14) * Clamp01((0.8f - t) * 6) + Sin(p) * Clamp01((0.8f - t) * 4); });
                case HockeyNoise.HoleOut:
                    a = new Filter(700, 0.8f);
                    return One(0.9f, 1f, t => { a.Tune(300 + 3000 * Exp(-t * 7), 0.9f); a.Run(hiss.Next()); return Drive(Sin((78 - 26 * t) * t) * Exp(-t * 6) * 1.7f + a.Band * Exp(-t * 7) * 1.8f + Saw(150 * Exp(-t * 2) * t) * Exp(-t * 9) * 0.5f); });
                case HockeyNoise.Mill:
                    a = new Filter(620, 2f);
                    return One(0.3f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin(320 * t) * Exp(-t * 34) * 1.1f + a.Band * Exp(-t * 50) * 2f + Sin(128 * t) * Exp(-t * 22) * 0.9f); });
                case HockeyNoise.Clunk: // down the slot and along the chute
                    a = new Filter(380, 1.8f); b = new Filter(1300, 2f);
                    return One(0.9f, 0.9f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        float[] knocks = { 0f, 0.11f, 0.20f, 0.27f };
                        for (int i = 0; i < knocks.Length; i++) if (t > knocks[i]) { float k = t - knocks[i]; v += (Sin(142 * (1 + i * 0.12f) * k) * 1.2f + a.Band * 1.6f + b.Band * 0.7f) * Exp(-k * 30) * (1 - i * 0.2f); }
                        return Drive(v) + a.Band * 0.25f * Clamp01((0.8f - t) * 4) * Clamp01(t * 6);
                    });
                case HockeyNoise.Drop: // it lands
                    a = new Filter(1500, 2f);
                    return One(0.35f, 0.7f, t => { a.Run(hiss.Next()); float k = t % 0.085f, soft = Exp(-(t - k) * 9); return ((Sin(1180 * k) * 0.7f + a.Band) * Exp(-k * 80) + Sin(210 * k) * Exp(-k * 50) * 0.5f) * soft; });

                // ---- Goals
                case HockeyNoise.Goal: // a horn, and lights going off all over the machine
                    a = new Filter(1600, 0.8f);
                    return One(2.1f, 1f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 220f, 277.2f, 329.6f, 440f }) v += Saw(hz * t) * 0.3f + Saw(hz * 1.006f * t) * 0.3f;
                        a.Run(Drive(v));
                        float horn = a.Low * (t < 0.16f ? 1f : t < 0.22f ? 0.15f : 1f) * Exp(-Math.Max(0, t - 0.75f) * 5);
                        return horn * 0.9f * Clamp01(t * 90) + Sin(55 * t) * Exp(-t * 6) * 1.1f + (t > 0.3f ? Tune(t - 0.3f, 0.06f, 7f, 81, 85, 88, 93, 97, 100, 105) * 0.38f : 0);
                    });
                case HockeyNoise.Won:
                    return One(3.2f, 0.95f, t => Tune(t, 0.115f, 4f, 69, 73, 76, 81, 76, 81, 85) + (t > 0.86f ? (Tune(t - 0.86f, 0f, 1.5f, 57, 69, 73, 76, 81, 88) + Sin(55 * (t - 0.86f)) * Exp(-(t - 0.86f) * 3)) * 0.6f : 0));
                case HockeyNoise.Lost:
                    return One(1.9f, 0.8f, t => Tune(t, 0.21f, 3.4f, 64, 63, 62) + (t > 0.63f ? Drive(Saw((116.5f - 9f * (t - 0.63f)) * (t - 0.63f)) * 1.4f) * Exp(-(t - 0.63f) * 2.6f) * 0.5f : 0));

                // ---- Power-ups
                case HockeyNoise.TokenOut: return One(0.9f, 0.6f, t => Tune(t, 0.05f, 7f, 76, 81, 83, 88));
                case HockeyNoise.TokenGone: return One(0.4f, 0.4f, t => Tune(t, 0.07f, 12f, 76, 69));
                case HockeyNoise.Taken: return One(1f, 0.75f, t => Tune(t, 0.055f, 6f, 81, 85, 88, 93, 97));
                case HockeyNoise.UseFire:
                    a = new Filter(600, 0.8f);
                    return One(1.1f, 0.95f, t => { a.Tune(300 + 2400 * Clamp01(t * 3) * Exp(-t * 2), 0.8f); a.Run(hiss.Next()); return Drive(a.Low * 3f * Clamp01(t * 9) * Exp(-t * 2.6f) + Sin((60 + 60 * t) * t) * Exp(-t * 3)); });
                case HockeyNoise.UseGhost:
                    return One(1.5f, 0.75f, t => (Sin(620 * t + Sin(5.5f * t) * 1.6f) + 0.6f * Sin(930 * t + Sin(5.1f * t) * 2f) + 0.35f * Sin(1240 * t - Sin(4.7f * t))) * Clamp01(t * 7) * Exp(-t * 2.2f));
                case HockeyNoise.UseShield:
                    return One(1f, 0.8f, t => { p += (180 + 520 * Clamp01(t * 3.5f)) / Rate; return (Saw(p) * 0.3f + Sin(p) + Sin(p * 1.5f) * 0.5f) * Clamp01(t * 30) * Exp(-t * 3.2f) + Sin(100 * t) * Exp(-t * 5) * 0.6f; });
                case HockeyNoise.UseGiant:
                    return One(0.95f, 0.9f, t => { float step = (float)Math.Floor(t / 0.09f); p += (92 + 34 * Math.Min(step, 7)) / Rate; return Drive((Pulse(p, 0.35f) * 0.6f + Sin(p * 0.5f)) * 1.4f) * Clamp01(t * 60) * Exp(-Math.Max(0, t - 0.55f) * 8); });
                case HockeyNoise.UseFreeze:
                    a = new Filter(5200, 3f);
                    return One(1.4f, 0.9f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = 0;
                        for (int i = 0; i < 9; i++) { float k = t - i * 0.034f; if (k > 0) v += Sin((2100 + 410 * (i * 5 % 9)) * k) * Exp(-k * 13); }
                        return v * 0.3f + a.Band * Exp(-t * 7) * 1.2f + Sin((900 - 520 * Clamp01(t * 5)) * t) * Exp(-t * 9) * 0.6f;
                    });
                case HockeyNoise.UseSplit: return One(0.7f, 0.85f, t => { float v = 0; for (int i = 0; i < 3; i++) { float k = t - i * 0.085f; if (k > 0) v += (Sin((460 + 190 * i + 900 * k) * k) + 0.3f * Pulse((460 + 190 * i) * k)) * Exp(-k * 13); } return v; });
                case HockeyNoise.Blocked:
                    a = new Filter(4300, 3f);
                    return One(1.3f, 1f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = Drive(Sin(140 * t) * Exp(-t * 18) * 1.6f);
                        for (int i = 0; i < 10; i++) { float k = t - 0.012f * i * i * 0.35f; if (k > 0) v += Sin((1700 + 530 * (i * 7 % 10)) * k) * Exp(-k * (9 + i)) * 0.24f; }
                        return v + a.Band * Exp(-t * 12) * 1.1f;
                    });
                case HockeyNoise.FireShot:
                    a = new Filter(900, 0.8f); b = new Filter(200, 1f);
                    return One(1.2f, 1f, t => { float w = hiss.Next(); a.Tune(500 + 3500 * Exp(-t * 6), 0.8f); a.Run(w); b.Run(w); return Drive((Sin((95 - 40 * t) * t) * Exp(-t * 8) * 1.6f + a.Band * Exp(-t * 4) * 2f + b.Low * Exp(-t * 5) * 2f + w * Exp(-t * 90)) * 1.3f); });
                case HockeyNoise.FireStop:
                    a = new Filter(700, 0.7f); b = new Filter(150, 0.9f);
                    return One(1.7f, 1f, t => { float w = hiss.Next(); a.Tune(2600 * Exp(-t * 6) + 200, 0.7f); a.Run(w); b.Run(w); return Drive((a.Low * Exp(-t * 5) * 2.6f + b.Low * Exp(-t * 3) * 3.2f + Sin(46 * t) * Exp(-t * 6) * 1.2f) * 1.6f); });
                case HockeyNoise.Thawed:
                    a = new Filter(4800, 4f);
                    return One(0.6f, 0.75f, t => { a.Run(hiss.Next()); float v = a.Band * Exp(-t * 26) * 1.6f; for (int i = 0; i < 6; i++) { float k = t - i * 0.022f; if (k > 0) v += Sin((2600 + 620 * (i * 5 % 6)) * k) * Exp(-k * 26) * 0.35f; } return v; });

                // ---- The table
                case HockeyNoise.Blow:
                    a = new Filter(1200, 0.9f);
                    return One(0.8f, 0.8f, t => { a.Tune(700 + 2400 * Clamp01(t * 4) * Exp(-t * 2), 1f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 14) * Exp(-t * 3.6f); });
                case HockeyNoise.Warn: // three rising whoops
                    return One(2.3f, 0.75f, t => { float k = t % 0.72f; p += (330 + 620 * k) / Rate; return t > 2.16f ? 0 : Drive((Saw(p) * 0.5f + Pulse(p * 0.5f, 0.5f) * 0.3f + Sin(p)) * 1.3f) * Clamp01(k * 40) * Clamp01((0.6f - k) * 14); });
                case HockeyNoise.TwistOn: // machinery comes up
                    a = new Filter(500, 1f);
                    return One(1.4f, 1f, t => { a.Run(hiss.Next()); p += (60 + 170 * Clamp01(t * 2.4f)) / Rate; float k = t - 0.42f; return Drive((Saw(p) * 0.5f + a.Band) * Clamp01(t * 14) * Clamp01((0.44f - t) * 20) + (k > 0 ? (Sin((74 - 20 * k) * k) * 1.7f + a.Band * 1.4f * Exp(-k * 20)) * Exp(-k * 6) : 0)); });
                case HockeyNoise.TwistOff:
                    return One(0.9f, 0.7f, t => { p += (230 * Exp(-t * 3) + 40) / Rate; return Drive(Saw(p) * 0.6f + Sin(p)) * Exp(-t * 3) * Clamp01(t * 40); });
                case HockeyNoise.Golden:
                    c = new Filter(2600, 0.8f);
                    return One(2.6f, 1f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 146.8f, 220f, 293.7f, 370f, 440f }) v += Saw(hz * t) * 0.4f + Saw(hz * 1.005f * t) * 0.4f;
                        c.Run(Drive(v * 0.6f));
                        return c.Low * Clamp01(t * 50) * Exp(-t * 1.3f) + Sin(49 * t) * Exp(-t * 4) * 1.2f + Tune(t, 0.09f, 5f, 74, 78, 81, 86, 90, 93, 98) * 0.4f;
                    });
                case HockeyNoise.Tick: return One(0.12f, 0.7f, t => (Pulse(988 * t) * 0.3f + Sin(1976 * t)) * Exp(-t * 42));
            }
            return One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars in A minor at 128 beats a minute, in three layers that fit on top of each other. Cool is bass and a
    /// running arpeggio; Hot puts drums and a tune on it; Gold is for the last seconds and the golden goal.
    /// </summary>
    sealed class HockeyMusic
    {
        public const float BeatsPerSecond = 128f / 60f;
        const int Rate = 32000, Step = 3750, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        static readonly int[] Roots = { 45, 45, 41, 41, 48, 48, 43, 43, 45, 45, 41, 41, 38, 38, 40, 40 };
        static readonly int[] Thirds = { 3, 3, 4, 4, 4, 4, 4, 4, 3, 3, 4, 4, 3, 3, 4, 4 }; // minor or major
        /// <summary>The tune: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Lead =
        {
            new[] { 0, 76, 3, 76, 6, 81, 10, 79, 12, 76, 16, 72, 19, 74, 22, 76, 28, 74 },
            new[] { 0, 72, 3, 72, 6, 77, 10, 76, 12, 72, 16, 69, 22, 72, 26, 74 },
            new[] { 0, 76, 3, 76, 6, 79, 10, 84, 12, 83, 16, 79, 19, 76, 22, 79, 28, 76 },
            new[] { 0, 74, 6, 74, 10, 71, 12, 74, 16, 79, 22, 78, 26, 74, 30, 75 },
            new[] { 0, 81, 3, 81, 6, 88, 10, 86, 12, 84, 16, 81, 19, 83, 22, 84, 28, 83 },
            new[] { 0, 81, 3, 77, 6, 81, 10, 84, 12, 81, 16, 77, 22, 76, 26, 77 },
            new[] { 0, 74, 3, 77, 6, 81, 10, 86, 14, 84, 16, 81, 22, 77, 28, 74 },
            new[] { 0, 76, 4, 80, 8, 83, 12, 88, 16, 86, 20, 83, 24, 80, 28, 76 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        Hiss noise = new Hiss(177);
        public readonly Samples Made;

        public HockeyMusic(HockeyNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                if (layer == HockeyNoise.Cool) Cool(bar * Bar, bar, Roots[bar], Thirds[bar]);
                else if (layer == HockeyNoise.Hot) Hot(bar * Bar, bar);
                else Gold(bar * Bar, bar, Roots[bar], Thirds[bar]);
            }
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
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

        /// <summary>Dotted eighths, from ear to ear.</summary>
        void Echo()
        {
            const int back = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++) // twice round, so that the end is heard in the start
                for (int i = 0; i < room.Length; i++)
                {
                    int from = (i - back + room.Length) % room.Length ^ 1;
                    float v = room[from] * 0.42f;
                    if (turn == 1) mix[i] += v;
                    else room[i] += v;
                }
        }

        void Saws(int at, int length, int note, float loud, float bright, float decay, float pan, float wet)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(bright, 1.1f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(bright * (0.25f + 0.75f * Exp(-t * decay * 1.6f)), 1.3f, Rate);
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.006f * t + 0.4f) + HeistSynth.Saw(hz * 0.994f * t + 0.7f));
                Put(at + i, f.Low * 0.33f * loud * Exp(-t * decay) * Math.Min(1, i / 60f) * Math.Min(1, (length - i) / 400f), pan, wet);
            }
        }

        void Bass(int at, int note, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(600, 1.2f, Rate);
            for (int i = 0; i < Step * 2; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(180 + 1300 * Exp(-t * 18), 1.4f, Rate);
                f.Run(HeistSynth.Saw(hz * t) + (hz * t % 1f < 0.5f ? 0.5f : -0.5f));
                Put(at + i, (f.Low * 0.8f + Synth.Sin(hz * t) * 0.7f) * loud * Exp(-t * 5) * Math.Min(1, (Step * 2 - i) / 300f), 0.5f, 0f);
            }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(50 * t + 2.4f * (1 - Exp(-t * 45))) * 2f) * Exp(-t * 10) * loud, 0.5f, 0f); }
        }

        void Clap(int at, float loud)
        {
            var f = new Filter(1500, 0.9f, Rate);
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate, k = t < 0.03f ? t % 0.01f : t - 0.03f; f.Run(noise.Next()); Put(at + i, (f.Band + f.High * 0.35f) * Exp(-k * (t < 0.03f ? 160 : 19)) * loud, 0.5f, 0.3f); }
        }

        void Hat(int at, float loud, float decay, float pan)
        {
            var f = new Filter(8000, 0.8f, Rate);
            for (int i = 0; i < Rate / 6; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * decay), pan, 0.05f); }
        }

        void Cool(int at, int bar, int root, int third)
        {
            // Off the beat, so that there's room for the kick.
            for (int s = 0; s < 16; s += 2) Bass(at + s * Step, root - 12 + (s % 4 == 2 ? 12 : 0), s % 4 == 0 ? 0.42f : 0.62f);
            int[] run = { 0, 7, 12, 12 + third, 19, 12 + third, 12, 7 };
            for (int s = 0; s < 16; s++) Saws(at + s * Step, Step * 2, root + 12 + run[(s + (bar % 2) * 2) % 8], s % 4 == 0 ? 0.24f : 0.17f, 2600 + 900 * Synth.Sin(bar / 16f + s / 256f), 9f, s % 2 == 0 ? 0.3f : 0.7f, 0.5f);
            foreach (int n in new[] { 0, third, 7 }) Saws(at, Bar, root + 12 + n, 0.13f, 900, 0.5f, 0.5f, 0.2f);
            for (int s = 2; s < 16; s += 4) Hat(at + s * Step, 0.09f, 60, 0.6f);
        }

        void Hot(int at, int bar)
        {
            for (int s = 0; s < 16; s += 4) Kick(at + s * Step, 0.95f);
            Clap(at + 4 * Step, 0.6f); Clap(at + 12 * Step, 0.6f);
            for (int s = 0; s < 16; s++) Hat(at + s * Step, s % 4 == 2 ? 0.26f : 0.10f, s % 4 == 2 ? 22 : 75, 0.55f);
            if (bar % 4 == 3) { Clap(at + 14 * Step, 0.4f); Clap(at + 15 * Step, 0.5f); }
            if (bar % 2 != 0) return;
            var tune = Lead[bar / 2];
            for (int i = 0; i < tune.Length; i += 2)
            {
                int until = i + 2 < tune.Length ? tune[i + 2] : 32;
                Saws(at + tune[i] * Step, Math.Min(6, until - tune[i]) * Step, tune[i + 1], 0.42f, 3800, 3.2f, 0.45f, 0.6f);
            }
        }

        void Gold(int at, int bar, int root, int third)
        {
            // Faster hands: sixteenths that climb, a siren of a pad, and a snare that never lets up.
            for (int s = 0; s < 16; s++)
            {
                Saws(at + s * Step, Step, root + 24 + new[] { 0, third, 7, 12 }[s % 4], 0.30f, 5200, 14f, s % 2 == 0 ? 0.2f : 0.8f, 0.4f);
                if (s % 2 == 1) Clap(at + s * Step, s % 4 == 3 ? 0.28f : 0.16f);
            }
            Saws(at, Bar, root + 24 + 7, 0.26f, 2400, 0.4f, 0.3f, 0.5f);
            Saws(at, Bar, root + 24 + 12, 0.22f, 2400, 0.4f, 0.7f, 0.5f);
            for (int s = 0; s < 16; s += 8) Kick(at + (s + 6) * Step, 0.6f);
        }
    }
}
