using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Crunch
{
    /// <summary>What Big Crunch can sound like. The first three go on and on.</summary>
    public enum Snd { Hole, Gather, Danger, Throw, Hit, Take, Bounce, Good, Bad, White, Quake, Merge, Crunch, Rogue, Win, Lose, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class CrunchSounds
    {
        const int Rate = 32000;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Snd.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Snd.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Snd)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Snd n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Big Crunch " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/CrunchPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            // A choir of three that sways a little, with a slow beginning
            float Voice(float t, float at, double note, float slow, float fast) { if (t < at) return 0f; float u = t - at, hz = NeonSounds.Hz(note); return (Sin(u * hz + 0.02 * Sin(u * 5)) + Sin(u * hz * 1.004) + 0.5f * Sin(u * hz * 0.997 + 0.3) + 0.35f * Sin(u * hz * 2.002)) * 0.35f * Clamp(u / slow) * Exp(-u * fast); }
            float Bell(float t, float at, double note, float fast) { if (t < at) return 0f; float u = t - at, hz = NeonSounds.Hz(note); return (Sin(u * hz) + 0.3f * Sin(u * hz * 2.76) * Exp(-u * fast * 2f) + 0.12f * Sin(u * hz * 5.4) * Exp(-u * fast * 4f)) * Math.Min(1f, u * 300f) * Exp(-u * fast); }
            float[] Loop(float seconds, float loud, Func<float, float> at) => NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(seconds + 0.25f, at, 0f, 0f, 1f, 1f), (int)(Rate * seconds)), loud);
            switch (what)
            {
                case Snd.Hole: // deep, with its own beat. All its tones fit in two seconds
                    return Loop(2f, 0.5f, t => 0.8f * Sin(t * 41 + 0.3 * Sin(t * 1.5)) + 0.45f * Sin(t * 61.5) + 0.22f * Sin(t * 82 + 0.8 * Sin(t * 0.5)) + 0.35f * a.Run(Hiss(), 160f + 60f * Sin(t * 0.5), 1.4f));
                case Snd.Gather: return Loop(1f, 0.4f, t => 0.35f * Sin(t * 220 + 0.8 * Sin(t * 7)) + 0.25f * Sin(t * 331 + 0.5 * Sin(t * 5)) + 0.8f * a.Run(Hiss(), 1300f + 300f * Sin(t * 9), 2.4f));
                case Snd.Danger: return Loop(1f, 0.45f, t => (0.6f * Sin(t * 98) + 0.4f * Sin(t * 104) + 0.25f * NeonSounds.Saw(t * 49)) * (0.55f + 0.45f * Sin(t * 2)));
                case Snd.Throw: return NeonSounds.Of(0.75f, t => { p += (90 + 260 * t) * dt; return 0.7f * Sin(p) * Clamp(t * 60f) * Exp(-t * 7f) + 1.4f * a.Run(Hiss(), 420f + 3600f * t, 1.3f) * Clamp(t * 22f) * Exp(-t * 4.6f); }, 0.25f, 0.6f, 0.75f, 0.9f);
                case Snd.Hit: // a stone that goes down a very deep well
                    return NeonSounds.Of(0.34f, t => { p += (70 + 320 * Exp(-t * 18f)) * dt; return Sin(p) * Clamp(t * 300f) * Exp(-t * 9f) + 0.25f * a.Run(Hiss(), 700f * Exp(-t * 8f) + 120f, 1.2f) * Exp(-t * 14f); }, 0.2f, 0.5f, 0.6f, 0.9f);
                case Snd.Take: return NeonSounds.Of(0.42f, t => 0.5f * (Bell(t, 0f, 88 + rng.NextDouble() * 0.01, 14f) + 0.7f * Bell(t, 0.05f, 95, 15f)), 0.3f, 0.7f, 0.35f, 0.9f);
                case Snd.Bounce: return NeonSounds.Of(0.5f, t => 0.7f * Bell(t, 0f, 79, 9f) + 0.4f * b.Run(Hiss(), 3200f, 3f) * Exp(-t * 20f), 0.2f, 0.5f, 0.5f, 0.9f);
                case Snd.Good: return NeonSounds.Of(1.6f, t => Voice(t, 0f, 62, 0.05f, 2.2f) + Voice(t, 0.05f, 66, 0.05f, 2.1f) + Voice(t, 0.10f, 69, 0.05f, 2f) + Voice(t, 0.15f, 74, 0.05f, 1.8f) + 0.3f * Bell(t, 0.15f, 86, 3f), 0.45f, 1.6f, 0.65f, 0.9f);
                case Snd.Bad: return NeonSounds.Of(1.6f, t => Voice(t, 0f, 57, 0.04f, 2.2f) + Voice(t, 0.05f, 54, 0.04f, 2.1f) + Voice(t, 0.10f, 51, 0.04f, 2f) + Voice(t, 0.15f, 45, 0.04f, 1.8f) + 0.18f * NeonSounds.Saw(t * 55) * Exp(-t * 3f), 0.45f, 1.6f, 0.65f, 0.7f);
                case Snd.White: return NeonSounds.Of(1.5f, t => { p += (120 + 900 * Clamp(t * 2.4f)) * dt; return 0.5f * Sin(p) * Clamp(t * 8f) * Exp(-t * 3.4f) + 1.2f * a.Run(Hiss(), 600f + 5000f * t, 0.9f) * Clamp(t * 6f) * Exp(-t * 3f) + 0.7f * Voice(t, 0.1f, 81, 0.1f, 2f); }, 0.5f, 1.6f, 0.7f, 0.9f);
                case Snd.Quake: return NeonSounds.Of(1.5f, t => { p += (36 + 30 * Exp(-t * 4f)) * dt; q += (7 + 6 * t) * dt; return (1.3f * Sin(p) + 0.9f * a.Run(Hiss(), 240f, 0.8f)) * (0.6f + 0.4f * Sin(q)) * Clamp(t * 40f) * Exp(-t * 2.4f); }, 0.3f, 1f, 0.9f, 0.8f);
                case Snd.Merge: return NeonSounds.Of(1.8f, t => { p += (26 + 120 * Exp(-t * 3.4f)) * dt; return 1.5f * Sin(p) * Clamp(t * 90f) * Exp(-t * 2.2f) + 0.9f * a.Run(Hiss(), 80f + 1100f * Exp(-t * 4f), 0.8f) * Exp(-t * 3f); }, 0.5f, 1.6f, 0.95f, 0.8f);
                case Snd.Crunch: // everything there is, falling
                    return NeonSounds.Of(5f, t => { float u = t / 5f; p += 190 * Math.Pow(0.09, u) * dt; q += 285 * Math.Pow(0.08, u) * dt; return (Sin(p) + 0.6f * Sin(q) + 0.35f * NeonSounds.Saw(p * 0.5)) * Clamp(t * 6f) * (1f - u) + (1.2f * a.Run(Hiss(), 2400f * Exp(-t * 0.9f) + 60f, 0.8f) + 0.6f * b.Run(Hiss(), 90f, 1f)) * Clamp(t * 2f) * (1f - u * u); }, 0.6f, 2.4f, 0.95f, 0.8f);
                case Snd.Rogue: return NeonSounds.Of(2.6f, t => Voice(t, 0f, 50 - 2 * t, 0.3f, 1f) + 0.6f * Voice(t, 0.2f, 57 - 3 * t, 0.3f, 1.2f) + 0.4f * a.Run(Hiss(), 500f - 150f * t, 1.6f) * Clamp(t * 2f) * Exp(-t * 1.3f), 0.6f, 2.2f, 0.7f, 0.7f);
                case Snd.Win: return NeonSounds.Of(2.8f, t => 0.8f * (Voice(t, 0f, 50, 0.1f, 1.1f) + Voice(t, 0f, 57, 0.1f, 1.1f) + Voice(t, 0.18f, 62, 0.08f, 1.1f) + Voice(t, 0.36f, 66, 0.08f, 1f) + Voice(t, 0.54f, 69, 0.08f, 1f)) + 0.35f * Bell(t, 0.54f, 86, 1.8f), 0.55f, 2.2f, 0.8f, 0.9f);
                default: return NeonSounds.Of(2.4f, t => 0.8f * (Voice(t, 0f, 57, 0.1f, 1.2f) + Voice(t, 0.25f, 53, 0.1f, 1.2f) + Voice(t, 0.5f, 50, 0.1f, 1f) + Voice(t, 0.5f, 38, 0.1f, 1f)), 0.55f, 2.2f, 0.7f, 0.7f);
            }
        }
    }
}
