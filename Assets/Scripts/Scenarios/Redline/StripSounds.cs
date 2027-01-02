using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Strip
{
    /// <summary>What a run sounds like. The engine is Apex Rush's, recorded at several revs with the driver on it and off it: see EngineSound.</summary>
    public enum StripNoise
    {
        Pull0, Pull1, Pull2, Pull3, Pull4, Coast0, Coast1,
        Squeal, Wind, Crowd,
        Clunk, Valve, Bang1, Bang2, Grind, Amber, Green, Foul, Chute, Cheer, Boom, Perfect,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class StripSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)StripNoise.Count];
        static readonly Queue<KeyValuePair<StripNoise, Samples>> made = new Queue<KeyValuePair<StripNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(StripNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)StripNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Redline sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)StripNoise.Count) return;
                Samples samples = null;
                try { samples = StripSynth.Make((StripNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<StripNoise, Samples>((StripNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<StripNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create("Strip " + one.Key, s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class StripSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>One sound, from its first to its last moment, as loud as peak at its loudest.</summary>
        static Samples Once(float seconds, float peak, Func<float, float> at)
        {
            var o = new float[(int)(Synth.Rate * seconds)];
            float most = 1e-6f;
            for (int i = 0; i < o.Length; i++) { o[i] = at((float)i / Synth.Rate); most = Math.Max(most, Math.Abs(o[i])); }
            int fade = Math.Min(o.Length / 4, Synth.Rate / 100);
            for (int i = 0; i < o.Length; i++) o[i] *= peak / most * Math.Min(1f, (o.Length - i) / (float)fade);
            return new Samples(o);
        }

        public static Samples Make(StripNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 17);
            float p = 0, q = 0;
            switch (noise)
            {
                case StripNoise.Pull0: case StripNoise.Pull1: case StripNoise.Pull2: case StripNoise.Pull3: case StripNoise.Pull4: return EngineSound.Pull(EngineSound.Revs[noise - StripNoise.Pull0]);
                case StripNoise.Coast0: case StripNoise.Coast1: return EngineSound.Coast(EngineSound.Coasting[noise - StripNoise.Coast0]);
                case StripNoise.Squeal: return Synth.Squeal();
                case StripNoise.Wind: return Synth.Wind();
                case StripNoise.Crowd: return Synth.Crowd();
                case StripNoise.Clunk:
                {
                    // A steel lever going home: two knocks, and the linkage after them.
                    var a = new Filter(1450, 5f); var b = new Filter(380, 2.2f);
                    return Once(0.26f, 0.8f, t =>
                    {
                        float hit = Exp(-t * 240) + 0.8f * (t > 0.034f ? Exp(-(t - 0.034f) * 210) : 0), n = hiss.Next() * hit;
                        a.Run(n); b.Run(n);
                        return a.Band * 1.1f + b.Band * 1.6f + 0.55f * Sin(96 * t) * Exp(-t * 34) + 0.12f * Sin(2310 * t) * Exp(-t * 46);
                    });
                }
                case StripNoise.Valve:
                {
                    // What the turbo has left goes out in one breath.
                    var a = new Filter(3200, 1.3f);
                    return Once(0.42f, 0.55f, t => { a.Tune(5200 - 7600 * t + 420 * Sin(31 * t), 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 160) * Exp(-t * 9f) * (0.75f + 0.25f * Sin(44 * t)); });
                }
                case StripNoise.Bang1: case StripNoise.Bang2:
                {
                    float hz = noise == StripNoise.Bang1 ? 118 : 146;
                    var a = new Filter(900, 1.2f); var b = new Filter(2600, 1.4f);
                    return Once(0.24f, 0.9f, t =>
                    {
                        p += hz * (1 + 2.2f * Exp(-t * 60)) / Synth.Rate;
                        float n = hiss.Next(); a.Run(n); b.Run(n);
                        return Synth.Drive(2.4f * (Sin(p) * Exp(-t * 24) + a.Band * 1.4f * Exp(-t * 32) + b.Band * Exp(-t * 60)));
                    });
                }
                case StripNoise.Grind:
                {
                    // Teeth on teeth, then a bang.
                    var a = new Filter(1250, 3.5f); var b = new Filter(420, 1.6f);
                    return Once(0.95f, 0.95f, t =>
                    {
                        p += (188 - 70 * t) / Synth.Rate; q += (71 - 20 * t) / Synth.Rate;
                        float tooth = p % 1f < 0.34f ? 1 : -0.35f, n = hiss.Next();
                        a.Run(tooth * 0.8f + n * 0.6f); b.Run(n + tooth * 0.4f);
                        float rough = 0.6f + 0.4f * Sin(q);
                        return Synth.Drive(1.9f * (a.Band * rough * Exp(-t * 4.4f) + b.Band * 0.9f * Exp(-t * 7) + 1.3f * Sin(62 * t) * Exp(-t * 15)));
                    });
                }
                case StripNoise.Amber: return Once(0.16f, 0.5f, t => (Sin(784 * t) + 0.35f * Sin(1568 * t) + 0.12f * Sin(3136 * t)) * Clamp01(t * 400) * Exp(-t * 17));
                case StripNoise.Green: return Once(0.62f, 0.62f, t => (Sin(1175 * t) + 0.4f * Sin(1760 * t) + 0.3f * Sin(2350 * t)) * Clamp01(t * 400) * Exp(-t * 5.5f));
                case StripNoise.Foul: return Once(0.85f, 0.6f, t => { p += 155f / Synth.Rate; q += 164f / Synth.Rate; return Synth.Drive(2.2f * (p % 1f - 0.5f + q % 1f - 0.5f)) * Clamp01(t * 90) * (t < 0.34f || t > 0.42f ? 1 : 0) * Clamp01((0.8f - t) * 16); });
                case StripNoise.Chute:
                {
                    // Cloth: a rustle, and the wind that fills it all at once.
                    var a = new Filter(700, 1.1f); var b = new Filter(120, 1.4f);
                    return Once(1.0f, 0.8f, t => { float n = hiss.Next(); a.Tune(500 + 1700 * Exp(-t * 7), 1.1f); a.Run(n); b.Run(n); float full = t > 0.16f ? Exp(-(t - 0.16f) * 6) : 0; return a.Band * (0.35f * Exp(-t * 14) + 0.8f * full * (0.7f + 0.3f * Sin(13 * t))) + b.Band * 2.6f * full + 0.8f * Sin(54 * t) * full * full; });
                }
                case StripNoise.Cheer:
                {
                    var a = new Filter(1050, 1.1f); var b = new Filter(2300, 1.6f);
                    return Once(3.4f, 0.6f, t =>
                    {
                        float n = hiss.Next(), k = Clamp01(t * 3.2f) * Clamp01((3.4f - t) / 2.1f);
                        a.Tune(920 + 260 * Sin(0.31f * t) + 130 * Sin(1.7f * t), 1.2f); a.Run(n); b.Run(n);
                        p += (2050 + 260 * Sin(5.1f * t)) / Synth.Rate;
                        float whistle = t > 0.6f && t < 1.25f ? Sin(p) * 0.09f * Clamp01((t - 0.6f) * 12) * Clamp01((1.25f - t) * 9) : 0;
                        return k * (a.Band * (0.8f + 0.2f * Sin(9.7f * t) * Sin(3.1f * t)) + b.Band * 0.45f * (0.7f + 0.3f * Sin(6.3f * t))) + whistle;
                    });
                }
                case StripNoise.Boom:
                {
                    // Fireworks, half a kilometre off.
                    var a = new Filter(240, 0.8f); var b = new Filter(3100, 1.2f);
                    return Once(1.9f, 0.8f, t => { float n = hiss.Next(); a.Run(n); b.Run(n); float crack = t > 0.32f ? Exp(-(t - 0.32f) * 3.2f) * (hiss.Next() > 0.965f ? 1 : 0.05f) : 0; return a.Low * 2.2f * Exp(-t * 4.2f) + 0.9f * Sin(47 * t) * Exp(-t * 6) + b.Band * 1.5f * crack; });
                }
                default: // Perfect
                    return Once(0.5f, 0.4f, t => { float v = 0; for (int i = 0; i < 3; i++) { float s = t - i * 0.055f; if (s > 0) v += Sin(new[] { 1319f, 1760f, 2637f }[i] * s) * Exp(-s * 11); } return v; });
            }
        }
    }
}
