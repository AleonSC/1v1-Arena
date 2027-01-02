using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Wheels
{
    /// <summary>What Small Wheels can sound like. The first three go round and round.</summary>
    public enum WheelsNoise { Music, Roll, Grind, Push, Pop, Land, Flip, Shove, Spin, Clack, Spray, Bank, Crash, Knock, Fall, Home, Time, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class WheelsSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)WheelsNoise.Count];
        static readonly Queue<KeyValuePair<WheelsNoise, Samples>> made = new Queue<KeyValuePair<WheelsNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(WheelsNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)WheelsNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Small Wheels sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)WheelsNoise.Count) return;
                Samples samples = null;
                try { samples = WheelsSynth.Make((WheelsNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<WheelsNoise, Samples>((WheelsNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<WheelsNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create("Small Wheels " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise: small wood, plastic wheels, a spray can, and a beat from a cheap radio.</summary>
    public static class WheelsSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Adds one sound to a piece that goes round: what hangs over its end comes in at its start.</summary>
        static void Put(float[] o, int at, float seconds, Func<float, float> v)
        {
            int n = (int)(seconds * Rate), fade = Rate / 90;
            for (int i = 0; i < n; i++) o[(at + i) % o.Length] += v((float)i / Rate) * Math.Min(1f, (n - i) / (float)fade);
        }

        /// <summary>Eight lazy bars, 92 to the minute: drums, a round bass, and an electric piano.</summary>
        static Samples Music()
        {
            const int bars = 8;
            int step = (int)(Rate * 60f / 92f / 4f), late = step / 5; // sixteenths, and every other one a little late
            var o = new float[step * 16 * bars];
            var hiss = new Hiss(977);
            int[][] chords = { new[] { 57, 60, 64, 67, 71 }, new[] { 50, 60, 65, 69, 76 }, new[] { 55, 59, 65, 69, 74 }, new[] { 48, 59, 64, 67, 74 } }; // Am9, Dm9, G9, Cmaj9
            int[] boom = { 0, 7, 10 }, bass = { 0, 3, 7, 10, 14 };
            for (int b = 0; b < bars; b++)
            {
                int bar = b * 16 * step;
                var chord = chords[b % 4];
                foreach (int k in boom) { float p = 0f; Put(o, bar + k * step + k % 2 * late, 0.26f, t => { p += (46f + 120f * Exp(-t * 42f)) / Rate; return Drive(Sin(p) * 1.6f) * Exp(-t * 11f) * 0.8f; }); }
                for (int k = 4; k < 16; k += 8) { var f = new Filter(1900f, 0.7f); Put(o, bar + k * step, 0.22f, t => { f.Run(hiss.Next()); return (f.Band * Exp(-t * 17f) + 0.5f * Sin(182f * t) * Exp(-t * 26f)) * 0.62f; }); }
                for (int k = 0; k < 16; k++) { if (k % 2 == 1 && (k * 5 + b) % 3 != 0) continue; var f = new Filter(7600f, 0.9f); float loud = k % 4 == 2 ? 0.22f : 0.12f; Put(o, bar + k * step + k % 2 * late, 0.09f, t => { f.Run(hiss.Next()); return f.Band * Exp(-t * 55f) * loud; }); }
                foreach (int k in bass)
                {
                    float hz = HeistSynth.Hz(chord[0] - 24 + (k == 7 ? 7 : k == 14 ? 10 : 0));
                    Put(o, bar + k * step + k % 2 * late, 0.3f, t => (Sin(hz * t) + 0.35f * Sin(hz * 2f * t) * Exp(-t * 9f)) * 0.42f * Clamp01(t * 200f) * Exp(-t * 3.5f));
                }
                foreach (int k in new[] { 0, 6, 11 })
                    for (int i = 1; i < 5; i++)
                    {
                        float hz = HeistSynth.Hz(chord[i]), wait = i * 0.008f;
                        Put(o, bar + k * step + (int)(wait * Rate), k == 0 ? 1.1f : 0.55f, t => Sin(hz * t + 0.32f * Exp(-t * 5f) * Sin(hz * 2.003f * t)) * 0.085f * (1f + 0.25f * Sin(4.6f * t)) * Clamp01(t * 260f) * Exp(-t * 2.6f));
                    }
            }
            float most = 1e-4f;
            foreach (float v in o) most = Math.Max(most, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] = Drive(o[i] / most * 1.5f) * 0.7f;
            return new Samples(o);
        }

        /// <summary>One note after the other, as from a toy with a speaker the size of a coin.</summary>
        static Samples Notes(float each, float rings, params int[] notes) => HeistSynth.One(each * (notes.Length - 1) + rings, 0.7f, t =>
        {
            float v = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float s = t - i * each, hz = HeistSynth.Hz(notes[i]);
                if (s > 0f && s < rings) v += (Sin(hz * s) + 0.35f * Sin(hz * 3f * s) + 0.15f * Sin(hz * 5f * s)) * Clamp01(s * 300f) * Exp(-s * 5f / rings) * Clamp01((rings - s) * 60f);
            }
            return v;
        });

        public static Samples Make(WheelsNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 17);
            Filter a, b;
            float p = 0f;
            switch (noise)
            {
                case WheelsNoise.Music: return Music();
                case WheelsNoise.Roll: // hard little wheels on wood, that catch on every grain
                    a = new Filter(420f, 1.1f); b = new Filter(1500f, 1.6f);
                    float grain = 0f;
                    return HeistSynth.Round(3f, 0.6f, t => { float n = hiss.Next(); if (hiss.Range(0f, 1f) < 0.0016f) grain = hiss.Range(0.3f, 1f); grain *= 0.996f; a.Run(n); b.Run(n * (0.3f + grain)); return a.Band * 0.9f + b.Band * 0.8f; });
                case WheelsNoise.Grind:
                    a = new Filter(3000f, 4f); b = new Filter(1250f, 3f);
                    return HeistSynth.Round(2f, 0.5f, t => { float n = hiss.Next(); a.Tune(3000f + 500f * Sin(t * 3f), 4f); a.Run(n); b.Run(n); return a.Band + b.Band * 0.6f; });
                case WheelsNoise.Push: // a fingertip over a board
                    a = new Filter(420f, 1.2f);
                    return HeistSynth.One(0.3f, 0.5f, t => { a.Tune(420f + 1700f * t, 1.2f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30f) * Exp(-t * 11f); });
                case WheelsNoise.Pop: // the tail on wood
                    a = new Filter(2600f, 2f);
                    return HeistSynth.One(0.16f, 0.9f, t => { a.Tune(1200f + 1400f * Exp(-t * 40f), 2f); a.Run(hiss.Next()); p += (150f + 320f * Exp(-t * 45f)) / Rate; return Drive(1.6f * (a.Band * Exp(-t * 60f) + 0.8f * Sin(p) * Exp(-t * 34f))); });
                case WheelsNoise.Land: // four wheels, nearly at once
                    a = new Filter(1900f, 1.4f); b = new Filter(360f, 0.9f);
                    return HeistSynth.One(0.3f, 0.9f, t => { float n = hiss.Next(), k = Exp(-t * 70f) + (t > 0.018f ? 0.8f * Exp(-(t - 0.018f) * 70f) : 0f) + (t > 0.043f ? 0.4f * Exp(-(t - 0.043f) * 80f) : 0f); a.Run(n); b.Run(n); p += (95f + 120f * Exp(-t * 40f)) / Rate; return Drive(1.5f * (a.Band * k + b.Band * 0.7f * Exp(-t * 17f) + 0.7f * Sin(p) * Exp(-t * 22f))); });
                case WheelsNoise.Flip: case WheelsNoise.Shove: case WheelsNoise.Spin:
                    bool down = noise == WheelsNoise.Shove, slow = noise == WheelsNoise.Spin;
                    a = new Filter(900f, 2.6f);
                    return HeistSynth.One(slow ? 0.42f : 0.32f, 0.45f, t => { a.Tune(down ? 2300f - 4500f * t : slow ? 500f + 1500f * t : 900f + 5200f * t, 2.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 22f) * Exp(-t * 7f) * (0.75f + 0.25f * Sin(t * (slow ? 9f : 19f))); });
                case WheelsNoise.Clack: // metal onto a rail
                    a = new Filter(3300f, 5f);
                    return HeistSynth.One(0.22f, 0.8f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 40f) + 0.4f * Sin(1240f * t) * Exp(-t * 30f) + 0.3f * Sin(1965f * t) * Exp(-t * 36f); });
                case WheelsNoise.Spray: // shaken once, then sprayed
                    a = new Filter(5400f, 0.8f); b = new Filter(2400f, 5f);
                    return HeistSynth.One(0.75f, 0.55f, t => { float n = hiss.Next(); a.Tune(5200f + 2400f * t, 0.8f); a.Run(n); b.Run(n); float s = t - 0.1f; return b.Band * (Exp(-t * 60f) + (t > 0.05f ? Exp(-(t - 0.05f) * 60f) : 0f)) + (s > 0f ? (a.Band + 0.5f * a.High) * Clamp01(s * 40f) * Clamp01((0.6f - s) * 9f) : 0f); });
                case WheelsNoise.Bank: return Notes(0.06f, 0.3f, 72, 76, 79);
                case WheelsNoise.Home: return Notes(0.09f, 0.55f, 72, 76, 79, 84, 88);
                case WheelsNoise.Time: return Notes(0.16f, 0.6f, 69, 64, 57);
                case WheelsNoise.Knock:
                    a = new Filter(800f, 0.8f);
                    return HeistSynth.One(0.35f, 0.95f, t => { a.Run(hiss.Next()); p += (52f + 90f * Exp(-t * 26f)) / Rate; return Drive(1.9f * (Sin(p) * Exp(-t * 10f) + a.Band * Exp(-t * 34f))); });
                case WheelsNoise.Fall: // whistling down
                    return HeistSynth.One(0.75f, 0.4f, t => { p += (720f * Exp(-t * 2.6f) + 12f * Sin(6f * t)) / Rate; return Sin(p) * Clamp01(t * 40f) * Clamp01((0.75f - t) * 5f); });
                default: // a crash: the board bounces, less and less
                    a = new Filter(1500f, 1.6f);
                    float[] at = { 0f, 0.13f, 0.29f, 0.42f, 0.51f, 0.57f };
                    return HeistSynth.One(0.85f, 0.95f, t =>
                    {
                        float k = 0f, wood = 0f;
                        for (int i = 0; i < at.Length; i++) if (t > at[i]) { float s = t - at[i]; k += Exp(-s * 48f) / (1f + i * 0.6f); wood += Sin((190f + 47f * i) * s) * Exp(-s * 36f) / (1f + i * 0.6f); }
                        a.Run(hiss.Next()); p += (55f + 90f * Exp(-t * 20f)) / Rate;
                        return Drive(1.7f * (a.Band * k + 0.7f * wood + 0.8f * Sin(p) * Exp(-t * 9f)));
                    });
            }
        }
    }
}
