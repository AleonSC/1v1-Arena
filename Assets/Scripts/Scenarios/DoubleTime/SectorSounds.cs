using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Sector
{
    public enum SectorNoise { Rain, Buzz, Shot, Fire, Burst, Pull, Cell, Drop, Shut, Dry, Zap, Stun, Tick, Win, Count }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class SectorSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)SectorNoise.Count];
        static readonly Queue<KeyValuePair<SectorNoise, Samples>> made = new Queue<KeyValuePair<SectorNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(SectorNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)SectorNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 2);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Double Time sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)SectorNoise.Count) return;
                Samples samples = null;
                try { samples = SectorSynth.Make((SectorNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<SectorNoise, Samples>((SectorNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<SectorNoise, Samples> one;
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
    public static class SectorSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Saw(float p) => 2f * (p - (float)Math.Floor(p)) - 1f;
        static float Square(float p) => p - (float)Math.Floor(p) < 0.5f ? 1f : -1f;
        /// <summary>From one pitch down to another in so many seconds, and on from there.</summary>
        static float Fall(float from, float to, float seconds, float t) => from * (float)Math.Pow(to / from, Math.Min(1f, t / seconds));

        public static Samples Make(SectorNoise noise)
        {
            var hiss = new Hiss(301 + (int)noise * 13);
            Filter a = new Filter(1000f, 1f), b = new Filter(1000f, 1f);
            float p = 0f, q = 0f, r = 0f, crack = 0f;
            float Spit(float often) { if (hiss.Range(0f, 1f) < often) crack = hiss.Range(0.35f, 1f); crack *= 0.985f; return crack * hiss.Next(); }
            switch (noise)
            {
                case SectorNoise.Rain:
                    a = new Filter(5600f, 0.6f); b = new Filter(800f, 0.6f);
                    return HeistSynth.Round(5f, 0.5f, t => { float n = hiss.Next(); a.Run(n); b.Run(n); p += 55f / Rate; return a.High * 0.3f + b.Band * 0.3f + 0.05f * (Sin(p) + 0.6f * Sin(p * 2f)); });
                case SectorNoise.Buzz: // one that got away, waiting
                    a = new Filter(2400f, 1.6f);
                    return HeistSynth.Round(1f, 0.6f, t => { p += 100f / Rate; q += 151f / Rate; a.Run(Saw(p) * 0.6f + Square(q) * 0.3f + Spit(0.0016f) * 3f); return Synth.Drive((a.Band + a.Low * 0.35f) * (0.65f + 0.35f * Sin(13f * t))); });
                case SectorNoise.Shot: case SectorNoise.Fire: // a rail that lets go
                    bool big = noise == SectorNoise.Fire; float slow = big ? 1.9f : 1f;
                    a = new Filter(big ? 1500f : 2600f, 0.8f);
                    return HeistSynth.One(big ? 1.3f : 0.42f, big ? 1f : 0.8f, t =>
                    {
                        a.Run(hiss.Next()); p += Fall(2100f, 110f, 0.09f * slow, t) / Rate; q += Fall(1050f, 70f, 0.12f * slow, t) / Rate; r += Fall(big ? 130f : 170f, big ? 34f : 42f, 0.13f * slow, t) / Rate;
                        return Synth.Drive(1.5f * (a.High * 0.75f * Exp(-t * 60f / slow) + a.Band * (big ? 0.5f * Exp(-t * 4.5f) : 0f) + (Saw(p) * 0.4f + Square(q) * 0.22f) * Exp(-t * 17f / slow) + Sin(r) * 0.95f * Exp(-t * 15f / slow)));
                    });
                case SectorNoise.Burst: // glass and sparks
                    a = new Filter(4200f, 1.1f);
                    return HeistSynth.One(0.5f, 0.6f, t => { a.Run(hiss.Next()); p += 1870f / Rate; q += 2790f / Rate; return a.High * Exp(-t * 26f) + Spit(0.004f) * 1.2f * Exp(-t * 7f) + (Sin(p) + 0.7f * Sin(q)) * 0.2f * Exp(-t * 16f); });
                case SectorNoise.Pull:
                    return HeistSynth.One(0.13f, 0.5f, t => { p += Fall(900f, 1500f, 0.03f, t) / Rate; return Square(p) * 0.4f * Exp(-t * 50f) + hiss.Next() * 0.6f * Exp(-t * 180f); });
                case SectorNoise.Cell: // slides in, clicks, hums for a moment
                    a = new Filter(1900f, 3f);
                    return HeistSynth.One(0.4f, 0.8f, t => { float u = t - 0.035f; a.Run(hiss.Next()); p += Fall(300f, 620f, 0.12f, t) / Rate; return a.Band * 0.5f * Clamp01(t * 60f) * Exp(-t * 60f) + (u > 0f ? a.High * 0.9f * Exp(-u * 170f) + Sin(1240f * u) * 0.5f * Exp(-u * 55f) + Sin(140f * u) * 0.9f * Exp(-u * 45f) + (Sin(p) + 0.4f * Sin(p * 2f)) * 0.3f * Exp(-u * 11f) : 0f); });
                case SectorNoise.Drop: // it dies and falls on the street
                    a = new Filter(2600f, 6f);
                    return HeistSynth.One(0.7f, 0.55f, t => { p += Fall(500f, 60f, 0.25f, t) / Rate; a.Run(hiss.Next()); float v = Saw(p) * 0.3f * Exp(-t * 14f); foreach (float s in drops) if (t > s) v += (a.Band * 0.8f + Sin(2130f * (t - s)) * 0.5f) * Exp(-(t - s) * 42f) * (1f - s); return v; });
                case SectorNoise.Shut: // the drum spins up and locks
                    a = new Filter(1200f, 2f);
                    return HeistSynth.One(0.75f, 0.85f, t => { float u = t - 0.4f; a.Run(hiss.Next()); p += (18f + 60f * t) / Rate; q += Fall(120f, 780f, 0.4f, t) / Rate; return (u < 0f ? a.Band * 0.55f * (0.5f + 0.5f * Square(p)) + Sin(q) * 0.25f * Clamp01(t * 5f) : a.High * Exp(-u * 90f) + Sin(95f * u) * 1.1f * Exp(-u * 22f) + Sin(1650f * u) * 0.35f * Exp(-u * 40f)); });
                case SectorNoise.Dry:
                    return HeistSynth.One(0.16f, 0.5f, t => { p += Fall(420f, 180f, 0.05f, t) / Rate; return Square(p) * 0.4f * Exp(-t * 45f) + hiss.Next() * 0.5f * Exp(-t * 150f); });
                case SectorNoise.Zap: // an arc jumps over
                    a = new Filter(3000f, 1.2f);
                    return HeistSynth.One(0.55f, 0.95f, t => { a.Run(hiss.Next()); p += (120f + 30f * Sin(31f * t)) / Rate; float jumps = 0.35f + 0.65f * Clamp01(3f * Sin(47f * t + 0.3f * Sin(83f * t))); return Synth.Drive(2.2f * (a.High * 0.8f * Exp(-t * 28f) + (Saw(p) * 0.5f + a.Band * 0.7f) * jumps * Exp(-t * 8f) + Spit(0.006f) * Exp(-t * 5f) + Sin(Fall(160f, 50f, 0.1f, t) * t) * Exp(-t * 20f))); });
                case SectorNoise.Stun: // all of it at once, and everything goes off
                    a = new Filter(2200f, 1f);
                    return HeistSynth.One(1.7f, 1f, t =>
                    {
                        a.Tune(400f + 3000f * Exp(-t * 2.2f), 1f); a.Run(hiss.Next()); p += Fall(880f, 28f, 1.1f, t) / Rate; q += (100f - 40f * Clamp01(t)) / Rate; r += Fall(150f, 30f, 0.25f, t) / Rate;
                        return Synth.Drive(2f * (a.High * 0.7f * Exp(-t * 20f) + Saw(p) * 0.4f * Exp(-t * 2.6f) + (Saw(q) * 0.4f + a.Band * 0.6f) * (0.4f + 0.6f * Clamp01(3f * Sin(23f * t))) * Exp(-t * 2.8f) + Spit(0.005f) * Exp(-t * 1.6f) + Sin(r) * 1.1f * Exp(-t * 7f)));
                    });
                case SectorNoise.Tick:
                    return HeistSynth.One(0.14f, 0.7f, t => { p += 1500f / Rate; return Square(p) * 0.3f * Exp(-t * 48f) + Sin(p * 0.5f) * 0.6f * Exp(-t * 32f) + hiss.Next() * 0.5f * Exp(-t * 220f); });
                default: // a chord that opens up
                    a = new Filter(1300f, 1.4f);
                    float[] notes = { HeistSynth.Hz(41), HeistSynth.Hz(53), HeistSynth.Hz(60), HeistSynth.Hz(63), HeistSynth.Hz(68), HeistSynth.Hz(72) };
                    return HeistSynth.One(3f, 0.75f, t => { float v = 0f; foreach (float hz in notes) v += Saw(hz * t) + Saw(hz * 1.006f * t); a.Tune(300f + 4200f * Clamp01(t * 1.6f) * Exp(-t * 0.8f), 1.4f); a.Run(v); return a.Low * Clamp01(t * 40f) * Exp(-t * 1.2f); });
            }
        }
        static readonly float[] drops = { 0.12f, 0.26f, 0.36f };
    }
}
