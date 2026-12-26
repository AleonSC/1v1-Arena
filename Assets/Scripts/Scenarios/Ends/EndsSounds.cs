using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Ends
{
    /// <summary>What a space station can sound like.</summary>
    public enum EndsNoise
    {
        Music, Hum, Engine, Horn, Ratchet, Air, // these go on and on
        Take, Place, Plug, Buckle, Good, Rip, Deny, Throw, Thump, Kick, Grab, Oof, Knock1, Knock2, Knock3, Alarm, Ignite, TimeUp, Radio, Stamp, Right, Wrong, Won, Lost, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class EndsSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)EndsNoise.Count];
        static readonly Queue<KeyValuePair<EndsNoise, Samples>> made = new Queue<KeyValuePair<EndsNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(EndsNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)EndsNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Station sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)EndsNoise.Count) return;
                Samples samples = null;
                try { samples = EndsSynth.Make((EndsNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<EndsNoise, Samples>((EndsNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<EndsNoise, Samples> one;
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
    public static class EndsSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Bump(float k) => (float)Math.Sin(Math.PI * Clamp01(k));

        /// <summary>A click: plastic at this pitch, d seconds in.</summary>
        static float Click(float d, float hz, float dry) => d <= 0f || d > 0.3f ? 0f : (Sin(hz * d) + 0.5f * Sin(hz * 1.71f * d) + 0.3f * Sin(hz * 2.63f * d)) * Exp(-d * dry);

        /// <summary>A few notes, one after another, on something like a small bell.</summary>
        static Samples Tune(int[] notes, float gap, float ring, float seconds, float loud, float bright)
        {
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < notes.Length; i++)
                {
                    float d = t - i * gap, hz = HeistSynth.Hz(notes[i]);
                    if (d > 0) v += (Sin(hz * d) + Sin(hz * 2 * d) * 0.3f * bright + Sin(hz * 3.01f * d) * 0.2f * bright * Exp(-d * 9)) * Exp(-d * ring) * Clamp01(d * 400);
                }
                return Drive(v * 0.7f);
            });
        }

        public static Samples Make(EndsNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(7013 + n * 29);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case EndsNoise.Music: return new EndsMusic().Made;

                // ---- Loops
                case EndsNoise.Hum: // fans, always
                    a = new Filter(260, 0.8f); b = new Filter(1700, 1.2f);
                    return HeistSynth.Round(5f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.2f + b.Band * 0.12f + (Sin(88 * t) * 0.5f + Sin(176.4f * t) * 0.35f + Sin(354 * t) * 0.10f) * (0.09f + 0.012f * Sin(0.6f * t)); });
                case EndsNoise.Engine: // the whole hull shakes
                    a = new Filter(95, 1.1f); b = new Filter(420, 0.8f); c = new Filter(2400, 0.7f);
                    return HeistSynth.Round(3f, 0.80f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); c.Run(w); q += (hiss.Next() - q) * 0.004f; return Drive(a.Low * 5f + b.Low * (0.9f + q * 6f) + c.Band * 0.12f + Sin(41 * t) * 0.5f + Sin(62 * t + 0.3f) * 0.3f); });
                case EndsNoise.Horn: // look for something to hold on to
                    return HeistSynth.Round(1f, 0.8f, t =>
                    {
                        float k = t % 1f, on = Clamp01(k * 40) * Clamp01((0.46f - k) * 24);
                        p += (440 + 190 * Clamp01(k * 2.4f)) / Synth.Rate;
                        return Drive((HeistSynth.Saw(p) * 0.5f + Sin(p) + Sin(p * 2.005f) * 0.5f) * 1.2f) * on;
                    });
                case EndsNoise.Ratchet: // pull, and pull, and pull
                    a = new Filter(2600, 3f); b = new Filter(1000, 1.4f);
                    return HeistSynth.Round(1.1538f, 0.7f, t =>
                    {
                        float k = t % 0.38462f, w = hiss.Next(), v = 0;
                        a.Run(w * (k < 0.15f ? 1f : 0.12f)); b.Run(w * (k < 0.15f ? Bump(k / 0.15f) : 0.1f));
                        for (int i = 0; i < 5; i++) v += Click(k - 0.012f - i * 0.026f, 1450 + 90 * i, 160) * 0.9f;
                        return Drive(v + b.Band * 0.7f + a.Band * 0.25f);
                    });
                case EndsNoise.Air: a = new Filter(480, 0.9f); b = new Filter(1800, 1f); return HeistSynth.Round(3f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * (1 + 0.3f * Sin(1.7f * t)) + b.Band * 0.3f; });

                // ---- Hands
                case EndsNoise.Take: a = new Filter(1500, 1.3f); return HeistSynth.One(0.18f, 0.6f, t => { a.Run(hiss.Next()); p += (300 + 1300 * t) / Synth.Rate; return Sin(p) * Exp(-t * 28) * 0.7f + a.Band * Bump(t / 0.14f) * 0.6f; });
                case EndsNoise.Place: // velcro, pressed on
                    a = new Filter(2300, 1f); b = new Filter(320, 1f);
                    return HeistSynth.One(0.30f, 0.75f, t => { float w = hiss.Next(); if (hiss.Next() > 0.93f) q = 1; q *= 0.96f; a.Run(w * q); b.Run(w); return Drive(Sin(128 * t) * Exp(-t * 36) * 1.3f + b.Low * Exp(-t * 28) * 1.2f + a.Band * Exp(-t * 15) * 1.6f); });
                case EndsNoise.Plug: // pins, then the collar
                    a = new Filter(3000, 1.4f);
                    return HeistSynth.One(0.34f, 0.8f, t => { a.Run(hiss.Next()); return Drive(Click(t, 820, 60) + Click(t - 0.09f, 1240, 70) * 1.1f + Sin(170 * t) * Exp(-t * 34) + a.Band * (Exp(-t * 60) + (t > 0.09f ? Exp(-(t - 0.09f) * 80) : 0)) * 0.6f); });
                case EndsNoise.Buckle:
                    a = new Filter(3600, 1.6f);
                    return HeistSynth.One(0.42f, 0.85f, t => { a.Run(hiss.Next()); float d = t - 0.055f; return Drive(Click(t, 640, 55) * 0.8f + Click(d, 980, 48) * 1.3f + (d > 0 ? Sin(150 * d) * Exp(-d * 30) * 1.2f + a.Band * Exp(-d * 55) * 0.9f + Sin(2900 * d) * Exp(-d * 18) * 0.16f : 0)); });
                case EndsNoise.Good: return Tune(new[] { 79, 86 }, 0.07f, 9, 0.6f, 0.6f, 0.7f);
                case EndsNoise.Rip: // velcro, torn off
                    a = new Filter(2600, 0.9f); b = new Filter(5200, 1.1f);
                    return HeistSynth.One(0.42f, 0.8f, t => { if (((int)(t * Synth.Rate) & 31) == 0) a.Tune(1700 + 3600 * Clamp01(t * 3), 0.9f); if (hiss.Next() > 0.82f) q = 1; q *= 0.93f; float w = hiss.Next() * q; a.Run(w); b.Run(w); return Drive((a.Band * 1.6f + b.Band) * Bump(t / 0.40f) * 1.6f); });
                case EndsNoise.Deny: return HeistSynth.One(0.26f, 0.6f, t => { float k = Clamp01(t * 300) * Clamp01((0.09f - t) * 300) + Clamp01((t - 0.12f) * 300) * Clamp01((0.23f - t) * 300); return Drive((Sin(208 * t) + 0.6f * Sin(311 * t)) * 1.5f) * k; });
                case EndsNoise.Throw: a = new Filter(900, 1.4f); return HeistSynth.One(0.38f, 0.7f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(2300 - 1800 * Clamp01(t * 3), 1.4f); a.Run(hiss.Next()); return a.Band * Bump(t / 0.36f); });
                case EndsNoise.Thump: a = new Filter(520, 0.9f); return HeistSynth.One(0.4f, 0.9f, t => { a.Run(hiss.Next()); return Drive(Sin(86 * t + 0.5f * (1 - Exp(-t * 40))) * Exp(-t * 17) * 1.8f + a.Low * Exp(-t * 26) * 1.6f); });
                case EndsNoise.Kick: // two soles on a padded wall
                    a = new Filter(700, 1f); b = new Filter(1500, 1.3f);
                    return HeistSynth.One(0.45f, 0.75f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(110 * t) * Exp(-t * 24) * 1.4f + a.Low * Exp(-t * 22) + b.Band * Bump((t - 0.03f) / 0.4f) * 0.5f); });
                case EndsNoise.Grab: return HeistSynth.One(0.3f, 0.6f, t => Click(t, 1180, 26) * 0.7f + Click(t, 590, 34) + Sin(140 * t) * Exp(-t * 40));
                case EndsNoise.Oof:
                    a = new Filter(560, 5); b = new Filter(1150, 6);
                    return HeistSynth.One(0.34f, 0.7f, t => { float k = t / 0.34f; p += (330 - 130 * k) / Synth.Rate; float v = HeistSynth.Saw(p) * 0.6f + hiss.Next() * 0.4f; a.Run(v); b.Run(v); return (a.Band + b.Band * 0.6f) * Clamp01(k * 14) * Clamp01((1 - k) * 2.4f); });
                case EndsNoise.Knock1: case EndsNoise.Knock2: case EndsNoise.Knock3: // plastic on a panel
                {
                    float up = 1 + 0.17f * (n - (int)EndsNoise.Knock1);
                    a = new Filter(1300 * up, 1.2f);
                    return HeistSynth.One(0.26f, 0.7f, t => { a.Run(hiss.Next()); return Drive(Click(t, 430 * up, 34) * 0.9f + Sin(150 * up * t) * Exp(-t * 28) * 1.1f + a.Band * Exp(-t * 70)); });
                }

                // ---- The station has something to say
                case EndsNoise.Alarm: // somebody is at your straps
                    return HeistSynth.One(0.75f, 0.7f, t => { float v = 0; for (int i = 0; i < 3; i++) { float d = t - i * 0.2f; if (d > 0) v += (Sin((i % 2 == 0 ? 988 : 784) * d) + 0.4f * Sin((i % 2 == 0 ? 1976 : 1568) * d)) * Clamp01(d * 300) * Clamp01((0.15f - d) * 80); } return Drive(v * 1.2f); });
                case EndsNoise.Ignite:
                    a = new Filter(300, 0.8f); b = new Filter(1500, 0.8f);
                    return HeistSynth.One(1.8f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(46 * t + 1.6f * (1 - Exp(-t * 14))) * Exp(-t * 3.4f) * 2f + a.Low * Exp(-t * 3) * 2.4f + b.Band * Exp(-t * 7) * 0.9f) * Clamp01((1.8f - t) * 4); });
                case EndsNoise.TimeUp: return HeistSynth.One(1.7f, 0.75f, t => { float v = 0; for (int i = 0; i < 3; i++) { float d = t - i * 0.34f, end = i == 2 ? 0.9f : 0.24f; if (d > 0 && d < end) v += (Sin(523 * d) + HeistSynth.Saw(523 * d) * 0.35f + Sin(659 * d) * 0.6f) * Clamp01(d * 200) * Clamp01((end - d) * 30); } return Drive(v); });
                case EndsNoise.Radio: // the beep before Mission Control speaks, and somebody who says something
                    a = new Filter(1300, 1.6f); b = new Filter(2300, 3f);
                    return HeistSynth.One(1.05f, 0.6f, t =>
                    {
                        float w = hiss.Next(), v = Sin(2525 * t) * Clamp01(t * 200) * Clamp01((0.25f - t) * 200) * 0.6f, d = t - 0.32f;
                        if (d > 0)
                        {
                            float talk = Clamp01(Bump(d * 5.3f % 1f) * 1.6f) * Clamp01((0.66f - d) * 14);
                            p += (118 + 26 * Sin(2.1f * d) - 20 * d) / Synth.Rate;
                            float voice = HeistSynth.Saw(p) * talk + w * 0.10f * Clamp01((0.7f - d) * 14);
                            if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(620 + 420 * Sin(3.7f * d + 0.2f), 4f); b.Tune(1900 + 500 * Sin(4.9f * d), 5f); }
                            a.Run(voice); b.Run(voice);
                            v += (a.Band + b.Band * 0.8f) * 1.1f;
                        }
                        return Drive(v);
                    });
                case EndsNoise.Stamp: a = new Filter(1900, 1f); return HeistSynth.One(0.24f, 0.9f, t => { a.Run(hiss.Next()); return Drive(Sin(96 * t) * Exp(-t * 26) * 1.8f + Click(t, 330, 40) + a.Band * Exp(-t * 60) * 0.8f); });
                case EndsNoise.Right: return Tune(new[] { 76, 83 }, 0.05f, 7, 0.7f, 0.65f, 1f);
                case EndsNoise.Wrong: return HeistSynth.One(0.45f, 0.65f, t => { float hz = t < 0.14f ? 175 : 139; p += hz / Synth.Rate; return Drive((HeistSynth.Saw(p) * 0.7f + Sin(p * 0.5f)) * 1.3f) * Clamp01(t * 200) * Clamp01((0.4f - t) * 12); });
                case EndsNoise.Won: return Tune(new[] { 62, 66, 69, 74, 78, 81, 86 }, 0.10f, 2.6f, 2.8f, 0.8f, 1f);
                case EndsNoise.Lost: return Tune(new[] { 69, 68, 65, 62, 57 }, 0.22f, 3.2f, 2.4f, 0.75f, 0.5f);
                default: a = new Filter(2100, 4); return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(1250 * t) * 0.7f + a.Band) * Exp(-t * 80); });
            }
        }
    }

    /// <summary>What the crew listens to: sixteen bars that float about like everything else in there. A soft arpeggio over a slow bass, and a drum for company from the fifth bar on.</summary>
    sealed class EndsMusic
    {
        const int Rate = 32000, Step = 4445, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // 108 to the minute
        static readonly int[] Roots = { 38, 38, 43, 43, 35, 35, 40, 45, 38, 38, 43, 43, 42, 35, 43, 45 };
        static readonly int[][] Chords =
        {
            new[] { 62, 66, 69, 73 }, new[] { 62, 66, 69, 76 }, new[] { 59, 62, 66, 71 }, new[] { 59, 62, 69, 74 }, new[] { 59, 62, 66, 69 }, new[] { 57, 62, 66, 71 }, new[] { 59, 64, 67, 74 }, new[] { 57, 62, 64, 71 },
            new[] { 62, 66, 69, 73 }, new[] { 62, 66, 69, 76 }, new[] { 59, 62, 66, 71 }, new[] { 59, 62, 69, 74 }, new[] { 57, 61, 64, 71 }, new[] { 59, 62, 66, 69 }, new[] { 59, 62, 66, 74 }, new[] { 57, 61, 64, 67 },
        };
        /// <summary>The tune: for every bar the step, the note, and for how many steps.</summary>
        static readonly int[][] Tune =
        {
            new int[0], new int[0], new int[0], new[] { 8, 78, 4, 12, 76, 4 },
            new[] { 0, 74, 10, 12, 73, 4 }, new[] { 0, 69, 12 }, new[] { 0, 71, 6, 6, 74, 6, 12, 76, 4 }, new[] { 0, 76, 8, 8, 73, 8 },
            new[] { 0, 78, 10, 10, 76, 2, 12, 74, 4 }, new[] { 0, 76, 8, 8, 69, 8 }, new[] { 0, 74, 6, 6, 71, 2, 8, 74, 8 }, new[] { 0, 78, 12, 12, 79, 4 },
            new[] { 0, 81, 6, 6, 80, 2, 8, 76, 8 }, new[] { 0, 78, 10, 12, 74, 4 }, new[] { 0, 71, 4, 4, 74, 4, 8, 78, 8 }, new[] { 0, 76, 14 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(53);
        public readonly Samples Made;

        public EndsMusic()
        {
            for (int bar = 0; bar < Bars; bar++) Play(bar * Bar, bar);
            // A long echo in time with it, from side to side, and a small room
            for (int turn = 0; turn < 2; turn++)
                foreach (var one in new[] { (Step * 3, 0.42f), (Step * 6, 0.26f), (Step * 9, 0.15f), (3301, 0.22f), (5077, 0.18f), (7919, 0.14f) })
                    for (int i = 0; i < Length; i++)
                    {
                        int to = (i + one.Item1 * (turn + 1)) % Length * 2;
                        float k = one.Item2 * (turn == 0 ? 0.6f : 0.2f);
                        mix[to] += room[i * 2 + 1] * k; mix[to + 1] += room[i * 2] * k;
                    }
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

        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 5, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(hz * (2 + 4 * Exp(-t * 6)), 0.9f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.6f + Synth.Sin(hz * t));
                Put(at + i, f.Low * Math.Min(1, i / 120f) * Exp(-t * 1.5f) * Math.Min(1, (length - i) / 1500f) * loud, 0.5f, 0.03f);
            }
        }

        /// <summary>A pad that swells and goes, a little out of tune with itself.</summary>
        void Pad(int at, int[] notes, float loud)
        {
            foreach (int note in notes)
            {
                float hz = HeistSynth.Hz(note - 12);
                var f = new Filter(900, 0.7f, Rate);
                int length = Bar + Bar / 4;
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate, k = (float)i / length;
                    if ((i & 127) == 0) f.Tune(500 + 900 * (float)Math.Sin(Math.PI * k), 0.7f, Rate);
                    f.Run(HeistSynth.Saw(hz * 0.997f * t) + HeistSynth.Saw(hz * 1.004f * t + 0.3f));
                    Put(at + i, f.Low * (float)Math.Pow(Math.Sin(Math.PI * k), 0.7) * loud, 0.35f + 0.3f * (note % 2), 0.35f);
                }
            }
        }

        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t + 0.35f * Synth.Sin(hz * 2 * t) * Exp(-t * 16)) + 0.18f * Synth.Sin(hz * 4 * t) * Exp(-t * 22)) * Exp(-t * 7.5f) * Math.Min(1, i / 40f) * Math.Min(1, (Rate / 2 - i) / 900f) * loud, pan, 0.6f);
            }
        }

        /// <summary>Something between a theremin and a whistle.</summary>
        void Lead(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, bend = 1 - 0.03f * Exp(-t * 18);
                p += hz * bend * (1 + 0.008f * Synth.Sin(5.6f * t) * Math.Min(1, t * 2.4f)) / Rate;
                Put(at + i, (Synth.Sin(p) + 0.25f * Synth.Sin(2 * p) + 0.10f * Synth.Sin(3 * p)) * Math.Min(1, i / 1300f) * Math.Min(1, (length - i) / 2200f) * loud, 0.55f, 0.6f);
            }
        }

        void Kick(int at, float loud) { for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, Synth.Sin(48 * t + 0.9f * (1 - Exp(-t * 32))) * Exp(-t * 14) * loud, 0.5f, 0.02f); } }
        void Snap(int at, float loud) { var f = new Filter(1700, 1.1f, Rate); for (int i = 0; i < Rate / 7; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band + 0.4f * Synth.Sin(210 * t)) * Exp(-t * 32) * loud, 0.52f, 0.4f); } }
        void Hat(int at, float loud) { var f = new Filter(7600, 1f, Rate); for (int i = 0; i < Rate / 22; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * Exp(-t * 110) * loud, 0.62f, 0.12f); } }

        void Play(int at, int bar)
        {
            int root = Roots[bar];
            var chord = Chords[bar];
            Pad(at, chord, 0.030f);
            Bass(at, root, Step * 7, 0.55f); Bass(at + 8 * Step, root, Step * 3, 0.42f); Bass(at + 11 * Step, root + 12, Step * 2, 0.30f); Bass(at + 14 * Step, bar % 2 == 0 ? root + 7 : root, Step * 2, 0.36f);
            int[] order = { 0, 2, 1, 3, 2, 0, 3, 1 };
            for (int s = 0; s < 16; s++) Pluck(at + s * Step, chord[order[(s + bar) % 8]] + (s % 8 >= 6 ? 12 : 0), s % 4 == 0 ? 0.17f : 0.11f, 0.5f + 0.32f * (s % 2 == 0 ? -1 : 1));
            if (bar >= 4)
            {
                Kick(at, 0.6f); Kick(at + 8 * Step, 0.55f); Kick(at + 11 * Step, 0.28f);
                Snap(at + 4 * Step, 0.42f); Snap(at + 12 * Step, 0.45f);
                for (int s = 0; s < 16; s++) Hat(at + s * Step, s % 4 == 2 ? 0.16f : 0.07f);
            }
            var tune = Tune[bar];
            for (int i = 0; i < tune.Length; i += 3) Lead(at + tune[i] * Step, tune[i + 1], tune[i + 2] * Step - 300, 0.15f);
        }
    }
}
