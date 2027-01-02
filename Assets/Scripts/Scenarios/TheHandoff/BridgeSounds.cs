using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Bridge
{
    /// <summary>What the bridge can sound like.</summary>
    public enum BridgeNoise
    {
        Music,
        Night, // a loop: the river, and a buoy somewhere out there
        Horn, Step1, Step2, Step3, Pick, Promise, Doubt, Ready, Tick, Trade, Roll, Open, Gold, Sold, Laugh, Nothing, Moth,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class BridgeSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)BridgeNoise.Count];
        static readonly Queue<KeyValuePair<BridgeNoise, Samples>> made = new Queue<KeyValuePair<BridgeNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(BridgeNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)BridgeNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Handoff sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        // What happens on the bridge is heard before the music is.
        static BridgeNoise Turn(int n) => (BridgeNoise)((n + (int)BridgeNoise.Night) % (int)BridgeNoise.Count);

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)BridgeNoise.Count) return;
                var noise = Turn(n);
                Samples samples = null;
                try { samples = BridgeSynth.Make(noise); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<BridgeNoise, Samples>(noise, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<BridgeNoise, Samples> one;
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
    public static class BridgeSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12);
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>A bar of a vibraphone.</summary>
        static float Bell(float t, float hz, float rings = 4f) =>
            t < 0 ? 0 : (Sin(hz * t) * Exp(-t * rings) + 0.4f * Sin(hz * 3.98f * t) * Exp(-t * rings * 3) + 0.12f * Sin(hz * 9.6f * t) * Exp(-t * rings * 8)) * Clamp01(t * 700);

        /// <summary>A brass latch springs open.</summary>
        static float Latch(float t, float hz) =>
            t < 0 ? 0 : (Sin(hz * t) + 0.6f * Sin(hz * 1.51f * t) + 0.4f * Sin(hz * 2.63f * t)) * Exp(-t * 55) + 0.25f * Sin(hz * 0.5f * t) * Exp(-t * 30);

        /// <summary>A muted trombone: its notes slide, and a hand goes over the bell.</summary>
        static float Mute(float t, float from, float to, float lasts, float shake, ref float phase, Filter mouth, float wah)
        {
            if (t < 0 || t > lasts) return 0;
            float k = t / lasts, hz = from + (to - from) * k * k + shake * k * Sin(5.6f * t);
            phase += hz / Synth.Rate;
            mouth.Tune(420 + 1500 * wah, 2.6f);
            mouth.Run(HeistSynth.Saw(phase) + 0.4f * HeistSynth.Saw(phase * 2));
            return (mouth.Low * 0.5f + mouth.Band * 0.9f) * Clamp01(t * 30) * Clamp01((lasts - t) * 14);
        }

        /// <summary>Somebody says something in a language of their own. bends: where their voice goes with each syllable.</summary>
        static Samples Talk(float seconds, float low, float[] bends, float[] vowels)
        {
            float phase = 0, each = seconds / bends.Length;
            var one = new Filter(700, 5f); var two = new Filter(1500, 6f);
            return One(seconds, 0.7f, t =>
            {
                int n = Math.Min(bends.Length - 1, (int)(t / each));
                float k = t / each - n, bend = bends[n] + (n + 1 < bends.Length ? (bends[n + 1] - bends[n]) * k * k * 0.5f : 0);
                phase += low * (float)Math.Pow(2, bend / 12) * (1 + 0.012f * Sin(6 * t)) / Synth.Rate;
                one.Tune(vowels[n], 5f); two.Tune(vowels[n] * 2.3f, 6f);
                float v = HeistSynth.Saw(phase); one.Run(v); two.Run(v);
                return (one.Band + 0.6f * two.Band + 0.15f * Sin(phase)) * Clamp01(k * 9) * Clamp01((1 - k) * 5);
            });
        }

        public static Samples Make(BridgeNoise noise)
        {
            var hiss = new Hiss(523 + (int)noise * 41);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case BridgeNoise.Music: return new BridgeMusic().Made;
                case BridgeNoise.Night:
                    a = new Filter(260, 0.7f); b = new Filter(900, 0.8f);
                    return Round(12f, 0.55f, t =>
                    {
                        float w = hiss.Next(), lap = 0.5f + 0.5f * Sin(t / 4f), lap2 = 0.5f + 0.5f * Sin(t / 3f + 0.3f);
                        a.Run(w); b.Run(w);
                        float buoy = Bell(t - 2.1f, 392, 1.3f) + 0.7f * Bell(t - 2.9f, 392, 1.3f) + 0.8f * Bell(t - 8.4f, 392, 1.3f);
                        return a.Low * (0.5f + 0.6f * lap * lap) + b.Band * 0.16f * lap2 * lap2 * lap2 + buoy * 0.030f;
                    });
                case BridgeNoise.Horn: // a ship, a long way off
                    a = new Filter(300, 0.9f);
                    return One(3.4f, 0.8f, t =>
                    {
                        float hz = 87.3f * (1 - 0.02f * Exp(-t * 3)); p += hz / Synth.Rate; q += hz * 1.189f / Synth.Rate;
                        a.Run(HeistSynth.Saw(p) + 0.7f * HeistSynth.Saw(q) + 0.25f * hiss.Next());
                        return Drive(a.Low * 1.6f) * Clamp01(t * 4) * (t < 2f ? 1 : Exp(-(t - 2f) * 3.2f));
                    });
                case BridgeNoise.Step1: case BridgeNoise.Step2: case BridgeNoise.Step3: // heels on wet stone
                {
                    int nth = noise - BridgeNoise.Step1;
                    a = new Filter(1900 + 260 * nth, 1.4f); b = new Filter(240, 1f);
                    return One(0.24f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); float toe = t - 0.085f; return a.Band * (Exp(-t * 95) + (toe > 0 ? 0.35f * Exp(-toe * 60) : 0)) + b.Low * Exp(-t * 45) * 1.4f + Sin((150 + 18 * nth) * t) * Exp(-t * 48) * 0.6f; });
                }
                case BridgeNoise.Pick: return One(0.30f, 0.65f, t => Latch(t, 1750) + 0.8f * Latch(t - 0.075f, 1420) + 0.5f * Sin(190 * t) * Exp(-t * 40));
                case BridgeNoise.Promise: return Talk(0.62f, 185, new float[] { 0, 3, 5, 9 }, new float[] { 620, 480, 700, 560 });
                case BridgeNoise.Doubt: return Talk(0.66f, 175, new float[] { 5, 2, 0, -4 }, new float[] { 430, 520, 400, 330 });
                case BridgeNoise.Ready: return One(0.7f, 0.6f, t => Bell(t, Hz(76), 6) + Bell(t - 0.09f, Hz(83), 6));
                case BridgeNoise.Tick: return One(0.55f, 0.85f, t => (Sin(58 * t + 1.1f * (1 - Exp(-t * 30))) * Exp(-t * 11) * 1.3f) + Bell(t, Hz(71), 12) * 0.55f);
                case BridgeNoise.Trade: // leather, two handles, and a chain
                    a = new Filter(700, 1.6f);
                    return One(0.7f, 0.75f, t => { a.Tune(520 + 900 * t, 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 14) * Clamp01((0.42f - t) * 5) * 0.8f + Latch(t - 0.10f, 900) + 0.7f * Latch(t - 0.21f, 1080) + 0.5f * Sin(120 * t) * Exp(-t * 16); });
                case BridgeNoise.Roll: // a drum, and it gets louder
                {
                    a = new Filter(1700, 0.9f); b = new Filter(210, 2.2f);
                    return One(1.38f, 0.75f, t =>
                    {
                        float beat = t * 27f % 1f / 27f, w = hiss.Next() * Exp(-beat * 70); a.Run(w); b.Run(w);
                        return (a.High * 0.55f + b.Band * 1.6f) * (0.25f + 0.75f * t * t / 1.9f) * Clamp01(t * 8);
                    });
                }
                case BridgeNoise.Open: // both lids at once
                    a = new Filter(900, 1.1f);
                    return One(0.6f, 0.9f, t => { a.Tune(500 + 2600 * Clamp01(t * 5), 1.2f); a.Run(hiss.Next()); return Latch(t, 1500) + Latch(t - 0.018f, 1810) + a.Band * Clamp01(t * 30) * Exp(-t * 13) * 1.1f + Sin(96 * t) * Exp(-t * 20); });
                case BridgeNoise.Gold: // it all glitters, and a chord goes up
                {
                    int[] up = { 64, 68, 71, 76, 80, 83, 88 };
                    return One(3f, 0.85f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < up.Length; i++)
                        {
                            float k = t - 0.05f - i * 0.075f; if (k < 0) break;
                            v += Bell(k, Hz(up[i]), 2.2f) * 0.55f + (HeistSynth.Saw(Hz(up[i] - 12) * k) + HeistSynth.Saw(Hz(up[i] - 12) * 1.004f * k)) * 0.045f * Clamp01(k * 6) * Exp(-Math.Max(0, k - 0.9f) * 2.6f);
                        }
                        for (int i = 0; i < 14; i++) v += Bell(t - 0.55f - i * 0.115f, Hz(88 + i * 7 % 17), 9) * 0.10f;
                        return v;
                    });
                }
                case BridgeNoise.Sold: // three notes down, and the last one gives up
                    a = new Filter(700, 2f);
                    return One(2.5f, 0.85f, t =>
                    {
                        float wah(float k) => 0.5f - 0.5f * (float)Math.Cos(Math.Min(1, k * 2.4f) * Math.PI);
                        if (t < 0.38f) return Mute(t - 0.04f, Hz(58), Hz(57.8f), 0.32f, 0, ref p, a, wah(t));
                        if (t < 0.76f) return Mute(t - 0.40f, Hz(57), Hz(56.8f), 0.33f, 0, ref p, a, wah(t - 0.38f));
                        if (t < 1.14f) return Mute(t - 0.78f, Hz(56), Hz(55.8f), 0.33f, 0, ref p, a, wah(t - 0.76f));
                        return Mute(t - 1.16f, Hz(55), Hz(50), 1.3f, 5, ref p, a, 0.55f + 0.45f * Sin(4.2f * t));
                    });
                case BridgeNoise.Laugh: // whoever got away with it: a sly little run on the vibraphone, over a plucked bass
                {
                    float[] at = { 0, 0.14f, 0.28f, 0.42f, 0.70f, 0.84f, 1.12f }; int[] notes = { 76, 79, 81, 82, 81, 79, 88 };
                    return One(2.4f, 0.85f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < at.Length; i++) v += Bell(t - at[i], Hz(notes[i]), 5) * 0.7f;
                        foreach (var (when, note) in new[] { (0f, 40), (0.42f, 47), (0.84f, 46), (1.12f, 40) }) { float k = t - when; if (k > 0) v += (Sin(Hz(note) * k) + 0.5f * Sin(2 * Hz(note) * k) * Exp(-k * 8)) * Exp(-k * 5) * 0.9f * Clamp01(k * 200); }
                        return v;
                    });
                }
                case BridgeNoise.Nothing: // two of them, and neither has anything to show for it
                    a = new Filter(700, 2f); b = new Filter(4200, 1.2f);
                    return One(1.9f, 0.8f, t => { b.Run(hiss.Next()); float drum = Exp(-t * 30) + (t > 0.2f ? Exp(-(t - 0.2f) * 30) : 0), hat = t > 0.55f ? Exp(-(t - 0.55f) * 6) : 0; return Sin(130 * t + 0.6f * (1 - Exp(-t * 20))) * drum + b.High * hat * 0.35f + 0.8f * Mute(t - 0.55f, Hz(52), Hz(45), 1.2f, 3, ref p, a, 0.3f); });
                default: // Moth: it flutters off
                    c = new Filter(2600, 1.5f);
                    return One(1.8f, 0.45f, t => { c.Run(hiss.Next()); float flap = Math.Abs(Sin(17 * t + 0.6f * Sin(1.3f * t))); return c.Band * flap * flap * flap * Clamp01(t * 6) * Clamp01((1.8f - t) * 0.9f); });
            }
        }
    }

    /// <summary>The music: two spies, one bass and a guitar with too much tremolo. It repeats every eight bars.</summary>
    sealed class BridgeMusic
    {
        const int Rate = 32000, Step = 5000, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // a step is a sixteenth, at 96 beats a minute
        /// <summary>What the bass walks on in each bar, and whether it's minor.</summary>
        static readonly int[] Roots = { 40, 40, 45, 40, 36, 36, 35, 35 };
        static readonly int[][] Chords = { new[] { 59, 64, 67 }, new[] { 59, 64, 66 }, new[] { 60, 64, 69 }, new[] { 59, 64, 67 }, new[] { 60, 64, 67 }, new[] { 60, 64, 69 }, new[] { 57, 63, 66 }, new[] { 57, 63, 69 } };
        /// <summary>The guitar: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Lead =
        {
            new[] { 0, 64, 3, 66, 4, 67, 10, 71, 14, 70, 16, 71, 24, 67 },
            new[] { 0, 72, 3, 71, 4, 69, 10, 64, 14, 66, 16, 67, 24, 64 },
            new[] { 0, 64, 3, 67, 4, 72, 10, 76, 14, 75, 16, 76, 24, 72 },
            new[] { 0, 75, 3, 74, 4, 71, 10, 69, 14, 66, 16, 63, 22, 66, 26, 63 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(919);
        public readonly Samples Made;

        public BridgeMusic()
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar, root = Roots[bar];
                // Down in the cellar: root, fifth, and a creep back up.
                foreach (var (step, note, loud) in new[] { (0, root, 1f), (3, root, 0.55f), (6, root + 7, 0.8f), (8, root + 12, 0.75f), (11, root + 10, 0.6f), (14, root + 11, 0.7f) }) Bass(at + step * Step, note, loud * 0.62f, Step * 3);
                // The vibraphone only comes in off the beat.
                foreach (int step in new[] { 4, 12 }) for (int i = 0; i < 3; i++) Vibes(at + step * Step + i * 90, Chords[bar][i], 0.13f, 0.35f + 0.15f * i);
                for (int i = 0; i < 16; i += 2) Brush(at + i * Step + (i % 4 == 2 ? 260 : 0), i % 8 == 4 ? 0.26f : i % 4 == 0 ? 0.10f : 0.07f, i % 8 == 4);
                if (bar % 2 == 1) continue;
                var lead = Lead[bar / 2];
                for (int i = 0; i < lead.Length; i += 2) Guitar(at + lead[i] * Step, lead[i + 1], 0.36f, (i + 2 < lead.Length ? lead[i + 2] - lead[i] : 8) * Step);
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

        /// <summary>The fog: three taps, each to the other ear, and round again so that the end is heard in the start.</summary>
        void Echo()
        {
            const int back = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++)
                for (int i = 0; i < room.Length; i++)
                {
                    float v = room[(i - back + room.Length) % room.Length ^ 1] * 0.42f;
                    if (turn == 1) mix[i] += v;
                    else room[i] += v;
                }
        }

        void Bass(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.45f * Synth.Sin(2 * hz * t) * Exp(-t * 9) + 0.22f * Synth.Sin(3 * hz * t) * Exp(-t * 16)) * loud * Exp(-t * 3.4f) * Math.Min(1, i / 60f) * Math.Min(1, (length - i) / 600f), 0.5f, 0.05f);
            }
        }

        void Vibes(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.3f * Synth.Sin(3.98f * hz * t) * Exp(-t * 18)) * (1 + 0.3f * Synth.Sin(5.2f * t)) * loud * Exp(-t * 4.5f) * Math.Min(1, i / 40f), pan, 0.7f);
            }
        }

        void Guitar(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(1800, 1f, Rate);
            length += Step;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, bend = 1 + 0.004f * Synth.Sin(4.8f * t) * Math.Min(1, t * 3);
                if (i % 32 == 0) f.Tune(700 + 2400 * Exp(-t * 6), 1.1f, Rate);
                f.Run(HeistSynth.Saw(hz * bend * t) + 0.3f * HeistSynth.Saw(hz * 2 * t));
                Put(at + i, f.Low * loud * (0.72f + 0.28f * Synth.Sin(7.5f * t)) * Exp(-t * 2.2f) * Math.Min(1, i / 50f) * Math.Min(1, (length - i) / 1500f), 0.42f, 0.6f);
            }
        }

        void Brush(int at, float loud, bool slap)
        {
            var f = new Filter(slap ? 2300 : 6500, 0.9f, Rate);
            for (int i = 0; i < Rate / 6; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (slap ? f.Band : f.High) * loud * Exp(-t * (slap ? 26 : 48)) * Math.Min(1, i / 80f), slap ? 0.55f : 0.62f, 0.15f); }
        }
    }
}
