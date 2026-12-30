using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Scrap
{
    /// <summary>What Spare Parts can sound like.</summary>
    public enum ScrapNoise
    {
        Music, Crowd,
        // Loops: how fast they play goes with how fast the thing is turning.
        Motor, Spin, Grind, Flame, Hover,
        Hit1, Hit2, Hit3, Huge, Tick1, Tick2, Thud, Bend, Tear, Clang, Boom,
        Flip, Swing, Bite, Servo, Zap, Whoosh, Extinguish,
        Move, Change, Ratchet, No, Set, Buzzer, Alarm, Saws, Pit, Count, Cheer, Gasp,
        Count_
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class ScrapSounds
    {
        const int All = (int)ScrapNoise.Count_;
        static readonly AudioClip[] clips = new AudioClip[All];
        static readonly Queue<KeyValuePair<ScrapNoise, Samples>> made = new Queue<KeyValuePair<ScrapNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ScrapNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = All;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Spare Parts sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        // The workshop is heard first, the crowd and the music take the longest.
        static ScrapNoise Turn(int n) => (ScrapNoise)(All - 1 - n);

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= All) return;
                var noise = Turn(n);
                Samples samples = null;
                try { samples = ScrapSynth.Make(noise); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ScrapNoise, Samples>(noise, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ScrapNoise, Samples> one;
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
    public static class ScrapSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>A plate of steel that is struck: many tones that have nothing to do with each other, the high ones gone first.</summary>
        static float Plate(float t, float hz, float rings, float[] tones)
        {
            if (t < 0) return 0;
            float v = 0;
            for (int i = 0; i < tones.Length; i++) v += Sin(hz * tones[i] * t + i * 0.37f) * Exp(-t * rings * (1 + i * 0.55f)) / (1 + i * 0.35f);
            return v;
        }
        static readonly float[] heavy = { 1f, 1.58f, 2.24f, 2.92f, 4.16f, 5.43f, 6.79f, 8.21f }, thin = { 1f, 2.76f, 5.40f, 8.93f, 11.34f };

        /// <summary>Steel on steel: a crack, the plate, and what the hall makes of it.</summary>
        static Samples Hit(ScrapNoise n, float hz, float seconds, float low)
        {
            var hiss = new Hiss(311 + (int)n * 53);
            var crack = new Filter(3200, 0.8f); var body = new Filter(520, 0.9f);
            return One(seconds, 0.95f, t =>
            {
                float w = hiss.Next(); crack.Run(w); body.Run(w);
                float v = crack.Band * Exp(-t * 60) * 2.2f + body.Band * Exp(-t * 18) * 1.4f + Plate(t, hz, 6.5f, heavy) * 0.42f + low * Sin((46 + 60 * Exp(-t * 22)) * t) * Exp(-t * 9);
                return Drive(v * 1.7f);
            });
        }

        public static Samples Make(ScrapNoise noise)
        {
            var hiss = new Hiss(877 + (int)noise * 41);
            Filter a, b;
            float p = 0, q = 0;
            switch (noise)
            {
                case ScrapNoise.Music: return new ScrapMusic().Made;
                case ScrapNoise.Crowd: return Synth.Crowd();
                case ScrapNoise.Motor: // brushes and gears of a drive motor, at 1 = flat out
                    a = new Filter(1500, 1.6f);
                    return Round(1f, 0.6f, t => { a.Run(HeistSynth.Saw(172 * t) * 0.6f + HeistSynth.Saw(344.5f * t) * 0.35f + hiss.Next() * 0.12f * (0.6f + 0.4f * Sin(43 * t))); return a.Band + 0.3f * a.Low + 0.2f * Sin(688 * t); });
                case ScrapNoise.Spin: // a heavy blade in the air
                    a = new Filter(700, 1.2f); b = new Filter(2100, 3f);
                    return Round(1f, 0.7f, t => { float w = hiss.Next(), chop = 0.5f + 0.5f * Sin(52 * t); a.Run(w); b.Run(w); return a.Band * (0.3f + chop * chop * 1.2f) + b.Band * 0.25f * chop + 0.42f * Sin(104 * t) + 0.28f * Sin(208 * t + 0.1f * Sin(9 * t)) + 0.12f * HeistSynth.Saw(416 * t); });
                case ScrapNoise.Grind: // teeth in a plate
                    a = new Filter(2600, 2.2f); b = new Filter(5200, 2.5f);
                    return Round(1f, 0.65f, t => { float w = hiss.Next() * (0.55f + 0.45f * Sin(61 * t)); a.Run(w); b.Run(w); return Drive((a.Band * 1.5f + b.Band + 0.35f * Sin(1370 * t + 0.8f * Sin(61 * t)) + 0.22f * Sin(2230 * t + 0.9f * Sin(47 * t))) * 1.8f); });
                case ScrapNoise.Flame:
                    a = new Filter(420, 0.8f); b = new Filter(130, 0.9f);
                    return Round(1.4f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * (0.8f + 0.3f * Sin(7 * t) * Sin(11 * t)) + b.Low * 1.6f; });
                case ScrapNoise.Hover:
                    a = new Filter(900, 1.1f);
                    return Round(1f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * 0.9f + 0.3f * Sin(118 * t) + 0.2f * Sin(354 * t) * (0.7f + 0.3f * Sin(8 * t)); });
                case ScrapNoise.Hit1: return Hit(noise, 410, 0.7f, 0.5f);
                case ScrapNoise.Hit2: return Hit(noise, 325, 0.8f, 0.6f);
                case ScrapNoise.Hit3: return Hit(noise, 268, 0.9f, 0.7f);
                case ScrapNoise.Huge: return Hit(noise, 176, 1.7f, 1.9f);
                case ScrapNoise.Tick1: case ScrapNoise.Tick2:
                    float hz = noise == ScrapNoise.Tick1 ? 1240 : 1610;
                    return One(0.22f, 0.7f, t => Plate(t, hz, 26, thin) + hiss.Next() * Exp(-t * 160) * 0.6f);
                case ScrapNoise.Thud:
                    a = new Filter(260, 0.9f);
                    return One(0.4f, 0.8f, t => { a.Run(hiss.Next()); return a.Low * Exp(-t * 26) * 2.4f + Sin((58 + 50 * Exp(-t * 30)) * t) * Exp(-t * 14) + 0.14f * Plate(t, 210, 12, heavy); });
                case ScrapNoise.Bend: // jaws squeeze a plate until it groans
                    a = new Filter(900, 5f);
                    return One(0.7f, 0.75f, t => { p += (190 - 90 * t + 30 * Sin(7 * t)) / Synth.Rate; a.Tune(700 + 500 * Sin(3.1f * t), 4f); a.Run(HeistSynth.Saw(p) + hiss.Next() * 0.3f); return Drive(a.Band * 2f) * Clamp01(t * 20) * Exp(-t * 3.2f); });
                case ScrapNoise.Tear:
                    a = new Filter(2400, 1.6f);
                    return One(0.55f, 0.85f, t => { p += (90 + 260 * t) / Synth.Rate; float rip = (float)Math.Pow(Math.Abs(Sin(p)), 6); a.Tune(1800 + 3600 * t, 1.6f); a.Run(hiss.Next()); return a.Band * (0.25f + rip) * Exp(-t * 5) + 0.35f * Plate(t, 520, 9, thin); });
                case ScrapNoise.Clang: // something big falls on the steel floor, and again, and again
                    return One(1.5f, 0.8f, t => { float v = 0; float at = 0, gap = 0.34f, loud = 1; for (int i = 0; i < 6; i++) { v += Plate(t - at, 236 + i * 7, 11, heavy) * loud; at += gap; gap *= 0.62f; loud *= 0.62f; } return v; });
                case ScrapNoise.Boom:
                    a = new Filter(300, 0.7f); b = new Filter(2400, 0.8f);
                    return One(1.9f, 0.98f, t => { float w = hiss.Next(); a.Tune(120 + 900 * Exp(-t * 7), 0.7f); a.Run(w); b.Run(w); return Drive((a.Low * 3.4f * Exp(-t * 2.6f) + b.Band * Exp(-t * 26) + 1.6f * Sin((34 + 70 * Exp(-t * 12)) * t) * Exp(-t * 4)) * 1.6f); });
                case ScrapNoise.Flip: // a valve, a ram, and gas out of the side
                    a = new Filter(3400, 0.8f);
                    return One(0.75f, 0.9f, t => { a.Tune(4200 - 2600 * Clamp01(t * 1.6f), 0.8f); a.Run(hiss.Next()); return a.Band * (Exp(-t * 6) * 0.9f) + 1.3f * Sin((70 + 120 * Exp(-t * 40)) * t) * Exp(-t * 22) + 0.35f * Plate(t - 0.03f, 300, 20, heavy); });
                case ScrapNoise.Swing:
                    a = new Filter(800, 1.4f);
                    return One(0.32f, 0.6f, t => { float k = t / 0.32f; a.Tune(500 + 1900 * k * k, 1.4f); a.Run(hiss.Next()); return a.Band * Sin(k * 0.5f) + 0.25f * HeistSynth.Saw((120 + 200 * k) * t) * (1 - k); });
                case ScrapNoise.Bite:
                    a = new Filter(1300, 1.4f);
                    return One(0.5f, 0.85f, t => { a.Run(hiss.Next()); return Plate(t, 290, 15, heavy) * 0.8f + a.Band * Exp(-t * 30) * 1.4f + 0.7f * Sin(74 * t) * Exp(-t * 16); });
                case ScrapNoise.Servo:
                    return One(0.6f, 0.5f, t => { p += (260 + 420 * Clamp01(t * 3) - 200 * Clamp01((t - 0.4f) * 5)) / Synth.Rate; return Drive(HeistSynth.Saw(p) * 0.7f + 0.4f * Sin(p * 3)) * Clamp01(t * 30) * Clamp01((0.6f - t) * 12); });
                case ScrapNoise.Zap:
                    a = new Filter(3000, 1.5f);
                    return One(0.6f, 0.8f, t => { p += 100f / Synth.Rate; bool on = Sin(t * 13) + Sin(t * 31) > -0.3f; a.Run(hiss.Next()); return on ? Drive((HeistSynth.Saw(p) + a.Band * 1.2f) * 2) * Exp(-t * 4) : 0; });
                case ScrapNoise.Whoosh:
                    a = new Filter(400, 0.8f);
                    return One(0.8f, 0.8f, t => { a.Tune(260 + 1400 * Exp(-t * 5), 0.8f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 26) * Exp(-t * 4) + 0.4f * a.Low * Exp(-t * 3); });
                case ScrapNoise.Extinguish:
                    a = new Filter(5200, 0.7f);
                    return One(0.9f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Clamp01(t * 20) * Exp(-t * 4); });
                case ScrapNoise.Move: return One(0.05f, 0.5f, t => Sin(1500 * t) * Exp(-t * 130) + hiss.Next() * Exp(-t * 500) * 0.4f);
                case ScrapNoise.Change: // a part snaps in
                    return One(0.16f, 0.7f, t => Plate(t, 820, 46, thin) * 0.8f + Plate(t - 0.045f, 610, 40, thin) + hiss.Next() * (Exp(-t * 300) + (t > 0.045f ? Exp(-(t - 0.045f) * 300) : 0)) * 0.7f);
                case ScrapNoise.Ratchet: // an impact driver puts the last bolt in
                    a = new Filter(2200, 1.2f);
                    return One(0.75f, 0.75f, t => { p += (26 + 10 * t) / Synth.Rate; q = p % 1f / 30f; a.Run(hiss.Next()); float on = t < 0.55f ? 1 : Exp(-(t - 0.55f) * 30); return (a.Band * Exp(-q * 160) * 1.3f + 0.6f * Plate(q, 700, 60, thin) + 0.18f * HeistSynth.Saw(230 * t)) * on; });
                case ScrapNoise.No: return One(0.28f, 0.6f, t => Drive((HeistSynth.Saw(138 * t) + HeistSynth.Saw(146 * t)) * 1.3f) * (t % 0.14f < 0.10f ? 1 : 0) * Clamp01((0.28f - t) * 40));
                case ScrapNoise.Set: // the lights come on over the box
                    a = new Filter(180, 0.8f);
                    return One(1.4f, 0.8f, t => { a.Run(hiss.Next()); float v = 0; for (int i = 0; i < 3; i++) { float u = t - i * 0.24f; if (u > 0) v += Plate(u, 150 + 20 * i, 9, heavy) * 0.5f + Sin(60 * u) * Exp(-u * 8); } return v + a.Low * Exp(-t * 3) + 0.10f * HeistSynth.Saw(100 * t) * Clamp01(t * 2) * Exp(-t * 2); });
                case ScrapNoise.Buzzer: return One(0.95f, 0.75f, t => Drive((HeistSynth.Saw(233 * t) + HeistSynth.Saw(311 * t) * 0.8f + HeistSynth.Saw(466.5f * t) * 0.4f) * 1.4f) * Clamp01(t * 70) * Clamp01((0.95f - t) * 9));
                case ScrapNoise.Alarm: return One(1.5f, 0.6f, t => { p += (520 + 260 * (float)Math.Abs(2 * (t * 1.35f % 1f) - 1)) / Synth.Rate; return Drive(HeistSynth.Saw(p) + 0.5f * Sin(p * 2)) * Clamp01(t * 30) * Clamp01((1.5f - t) * 6); });
                case ScrapNoise.Saws: // both come up through their slots
                    a = new Filter(3800, 2f);
                    return One(2.4f, 0.6f, t => { p += (300 + 900 * Clamp01(t * 3) - 500 * Clamp01((t - 1.9f) * 2)) / Synth.Rate; a.Run(hiss.Next()); return (Drive(HeistSynth.Saw(p) * 0.9f + 0.6f * Sin(p * 2.01f)) * 0.7f + a.Band * 0.5f) * Clamp01(t * 8) * Clamp01((2.4f - t) * 2.5f); });
                case ScrapNoise.Pit: // tons of floor go down
                    a = new Filter(90, 0.8f); b = new Filter(1100, 4f);
                    return One(2.6f, 0.9f, t => { float w = hiss.Next(); a.Run(w); p += (62 + 14 * Sin(3 * t)) / Synth.Rate; b.Run(HeistSynth.Saw(p)); float end = t - 2f; return (a.Low * 2.6f + b.Band * 0.6f + 0.3f * Sin(p)) * Clamp01(t * 6) * Clamp01((2.1f - t) * 12) + (end > 0 ? Plate(end, 118, 8, heavy) * 0.9f + Sin(48 * end) * Exp(-end * 9) * 1.4f : 0); });
                case ScrapNoise.Count: return One(0.34f, 0.7f, t => (Sin(880 * t) + 0.4f * Sin(1760 * t) + 0.25f * HeistSynth.Saw(440 * t)) * Clamp01(t * 300) * Exp(-t * 9));
                case ScrapNoise.Cheer: return Shout(2.6f, 1f);
                default: return Shout(1.2f, -1f); // Gasp
            }
        }

        /// <summary>Everybody at once: up when they like it, down when that must have hurt.</summary>
        static Samples Shout(float seconds, float way)
        {
            int n = (int)(Synth.Rate * seconds);
            var o = new float[n];
            var luck = new Hiss(way > 0 ? 71 : 73);
            for (int voice = 0; voice < 70; voice++)
            {
                float hz = luck.Range(140, 430), late = luck.Range(0f, 0.22f), loud = luck.Range(0.4f, 1f), lasts = seconds * luck.Range(0.55f, 0.95f) - late, phase = luck.Range(0, 1);
                Filter one = new Filter(luck.Range(560, 900) * (way > 0 ? 1.1f : 0.8f), 4f), two = new Filter(luck.Range(1000, 1600), 5f);
                for (int i = (int)(late * Synth.Rate); i < n; i++)
                {
                    float t = (float)i / Synth.Rate - late, k = t / lasts;
                    if (k >= 1) break;
                    phase += hz * (1 + way * 0.32f * Sin(k * 0.42f) + 0.012f * Sin(5.5f * t)) / Synth.Rate;
                    float v = HeistSynth.Saw(phase) + luck.Next() * 0.35f;
                    one.Run(v); two.Run(v);
                    o[i] += (one.Band + 0.6f * two.Band) * loud * Clamp01(t * 12) * (1 - k) * (1 - k * 0.4f);
                }
            }
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) o[i] *= 0.85f / peak;
            return new Samples(o);
        }
    }

    /// <summary>A band made of what lies about in a workshop: a kick, an anvil, hats of filings, and a bass through a broken amplifier. 126 beats a minute.</summary>
    sealed class ScrapMusic
    {
        const int Rate = 32000, Step = 3810, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // a step is a sixteenth
        static readonly int[] roots = { 28, 28, 31, 28, 28, 28, 26, 27 };
        /// <summary>The bass: how far over the root on each sixteenth, or -1 to be quiet.</summary>
        static readonly int[] riff = { 0, -1, 0, 0, -1, 12, 0, -1, 0, -1, 3, 0, -1, 10, 7, 5 };

        readonly float[] mix = new float[Length * 2];
        readonly Hiss noise = new Hiss(1973);
        public readonly Samples Made;

        public ScrapMusic()
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar;
                bool full = bar % 4 == 3;
                for (int s = 0; s < 16; s++)
                {
                    int now = at + s * Step;
                    if (s % 4 == 0 || s == 14 && bar % 2 == 1) Kick(now);
                    if (s % 8 == 4) Anvil(now, 0.42f, 0.42f);
                    if (full && s >= 12) Anvil(now, 0.16f + 0.05f * (s - 12), 0.2f + 0.2f * (s - 12));
                    Hat(now, s % 4 == 2 ? 0.16f : 0.07f, s % 4 == 2 ? 26f : 70f, 0.62f);
                    if (riff[s] >= 0) Bass(now, roots[bar] + riff[s], riff[s] == 0 ? 0.42f : 0.34f);
                }
                if (bar >= 4) foreach (int s in new[] { 0, 3, 6, 10 }) Stab(at + s * Step, roots[bar] + 36, 0.11f);
            }
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * 1.2f); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.82f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);
        void Put(int at, float v, float pan) { int i = at % Length * 2; mix[i] += v * (1 - pan) * 1.4f; mix[i + 1] += v * pan * 1.4f; }

        void Kick(int at)
        {
            float phase = 0;
            for (int i = 0; i < Rate / 3; i++)
            {
                float t = (float)i / Rate;
                phase += (44 + 150 * Exp(-t * 38)) / Rate;
                Put(at + i, Synth.Drive(Synth.Sin(phase) * 1.8f) * Exp(-t * 9) * 0.72f * Math.Min(1, i / 20f), 0.5f);
            }
        }
        void Anvil(int at, float loud, float pan)
        {
            var body = new Filter(1900, 0.9f, Rate);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate;
                body.Run(noise.Next());
                float v = Synth.Sin(612 * t) * Exp(-t * 11) + 0.8f * Synth.Sin(967 * t) * Exp(-t * 14) + 0.5f * Synth.Sin(1711 * t) * Exp(-t * 22) + body.Band * Exp(-t * 24) * 1.5f;
                Put(at + i, v * loud * 0.6f, pan);
            }
        }
        void Hat(int at, float loud, float dies, float pan)
        {
            var high = new Filter(7600, 0.8f, Rate);
            for (int i = 0; i < Step; i++) { high.Run(noise.Next()); Put(at + i, high.High * Exp(-(float)i / Rate * dies) * loud, pan); }
        }
        void Bass(int at, int note, float loud)
        {
            float hz = 440f * (float)Math.Pow(2, (note - 69) / 12f), a = 0, b = 0;
            var amp = new Filter(700, 1.6f, Rate);
            int length = Step + Step / 4;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, end = Math.Min(1, (length - i) / 500f);
                a += hz / Rate; b += hz * 1.006f / Rate;
                amp.Tune(260 + 1500 * Exp(-t * 16), 1.6f, Rate);
                amp.Run(Synth.Drive((HeistSynth.Saw(a) + HeistSynth.Saw(b)) * 2.2f));
                Put(at + i, (amp.Low + 0.4f * amp.Band + 0.5f * Synth.Sin(a)) * loud * end * Math.Min(1, i / 60f), 0.48f);
            }
        }
        void Stab(int at, int note, float loud)
        {
            for (int voice = 0; voice < 3; voice++)
            {
                float hz = 440f * (float)Math.Pow(2, (note + new[] { 0, 7, 10 }[voice] - 69) / 12f);
                for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(HeistSynth.Saw(hz * t) * 1.5f) * Exp(-t * 13) * loud * Math.Min(1, i / 60f), 0.25f + 0.25f * voice); }
            }
        }
    }
}
