using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Bull
{
    /// <summary>What Tin Bull can sound like. The first two go on and on.</summary>
    public enum Snd { Works, Steam, Wind, Go, Call, Good, Perfect, Miss, Slip, Press, Arrow, Dont, Clank, Pace, Fury, Thrown, Hay, Cheer, Gasp, Lead, Tamed, Home, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class BullSounds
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
            clips[k] = AudioClip.Create("Bull " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        /// <summary>Struck at some moment, and gone again that fast.</summary>
        static float Hit(float t, float at, float fast) => t < at ? 0f : Math.Min(1f, (t - at) * 900f) * Exp(-(t - at) * fast);
        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/BullPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            // A bell or a tin can: tones that don't fit together
            float Tin(float t, float at, float hz, float fast) => Tones(t, at, hz, fast, 1f, 1.47f, 2.09f, 2.56f, 3.41f);
            // Many people, each with a voice of their own that goes from one height to another
            Func<float, float> Voices(int many, float low, float high, Func<float, float> way, float late)
            {
                var hz = new float[many]; var when = new float[many]; var at = new double[many]; var throat = new NeonSounds.Ringing[many];
                for (int i = 0; i < many; i++) { hz[i] = low + (float)rng.NextDouble() * (high - low); when[i] = (float)rng.NextDouble() * late; throat[i] = new NeonSounds.Ringing(Rate); }
                return t =>
                {
                    float s = 0f;
                    for (int i = 0; i < many; i++) { float u = t - when[i]; if (u < 0f) continue; at[i] += hz[i] * way(u) * (1 + 0.02 * Sin(t * (4.5f + i * 0.31f))) * dt; s += throat[i].Run(NeonSounds.Saw(at[i]) + 0.3f * Hiss(), 650f + 90f * (i % 5), 2.4f) * Math.Min(1f, u * 14f); }
                    return s / (float)Math.Sqrt(many);
                };
            }
            switch (what)
            {
                case Snd.Works: // clockwork: eight ticks, and a wheel that hums
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(1.25f, t => { float s = 0.10f * a.Run(NeonSounds.Saw(t * 64), 300f, 1.4f, true); for (int k = 0; k < 10; k++) s += (k % 2 == 0 ? 0.6f : 0.42f) * Tin(t, k * 0.125f, k % 2 == 0 ? 1650f : 2100f, 130f); return s; }, 0f, 0f, 1f, 1f), Rate), 0.5f);
                case Snd.Steam: return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(2.2f, t => a.Run(Hiss(), 3600f, 0.6f) * (0.7f + 0.3f * Sin(t * 3)) + 0.3f * b.Run(Hiss(), 900f, 1.5f), 0f, 0f, 1f, 1f), Rate * 2), 0.45f);
                case Snd.Wind: // somebody turns the key
                    return NeonSounds.Of(1.9f, t => { float s = 0f; for (int k = 0; k < 14; k++) s += Tin(t, k * 0.125f + 0.02f * (k % 3), 900f + 34f * k, 70f) * 0.6f; return s + 0.25f * a.Run(NeonSounds.Saw(t * (50 + 26 * t)), 500f + 260f * t, 3f) * Clamp((1.8f - t) * 6f); }, 0.1f, 0.3f, 0.5f, 0.8f);
                case Snd.Go: // the bell, twice
                    return NeonSounds.Of(1.4f, t => Tones(t, 0f, 1180f, 5f, 1f, 2.02f, 2.74f, 4.1f) + Tones(t, 0.16f, 1180f, 3.6f, 1f, 2.02f, 2.74f, 4.1f), 0.2f, 0.6f, 0.75f, 0.9f);
                case Snd.Call: return NeonSounds.Of(0.13f, t => { p += (520 + 2600 * t) * dt; return Sin(p) * Hit(t, 0f, 26f) + 0.3f * Tones(t, 0f, 1568f, 40f, 1f, 2f); }, 0f, 0f, 0.45f, 0.9f);
                case Snd.Good: return NeonSounds.Of(0.40f, t => Tones(t, 0f, 784f, 13f, 1f, 3.9f) + Tones(t, 0.06f, 1047f, 12f, 1f, 3.9f), 0.1f, 0.25f, 0.5f, 0.9f);
                case Snd.Perfect: return NeonSounds.Of(0.75f, t => Tones(t, 0f, 784f, 11f, 1f, 3.9f) + Tones(t, 0.06f, 1047f, 10f, 1f, 3.9f) + Tones(t, 0.12f, 1319f, 8f, 1f, 2f, 3.9f) + 0.5f * Tones(t, 0.18f, 2093f, 6f, 1f, 2.76f), 0.15f, 0.4f, 0.6f, 0.9f);
                case Snd.Miss: // a tin tray falls down
                    return NeonSounds.Of(0.7f, t => 0.8f * Tin(t, 0f, 310f, 13f) + 0.5f * Tin(t, 0.05f, 437f, 18f) + 0.7f * Hiss() * Hit(t, 0f, 60f) + 0.9f * Sin(t * (120 - 90 * t)) * Hit(t, 0f, 12f), 0.12f, 0.3f, 0.85f, 0.9f);
                case Snd.Slip: return NeonSounds.Of(0.16f, t => Tones(t, 0f, 196f, 26f, 1f, 2.7f) + 0.3f * a.Run(NeonSounds.Saw(t * 98), 500f, 2f) * Hit(t, 0f, 22f), 0f, 0f, 0.5f, 0.8f);
                case Snd.Press: return NeonSounds.Of(0.07f, t => Tones(t, 0f, 340f, 80f, 1f, 2.6f, 5.1f) + 0.4f * Hiss() * Hit(t, 0f, 220f), 0f, 0f, 0.4f, 0.8f);
                case Snd.Arrow: return NeonSounds.Of(0.14f, t => Tones(t, 0f, 880f, 34f, 1f, 3.9f), 0f, 0f, 0.42f, 0.9f);
                case Snd.Dont: // a horn that says no
                    return NeonSounds.Of(0.42f, t => a.Run(NeonSounds.Saw(t * 233) + NeonSounds.Saw(t * 247), 900f, 1.3f, true) * (t < 0.15f || t > 0.2f ? 1f : 0f) * Clamp(t * 90f) * Clamp((0.42f - t) * 25f), 0.05f, 0.2f, 0.4f, 0.8f);
                case Snd.Clank: return NeonSounds.Of(0.32f, t => 0.8f * Tin(t, 0f, 205f, 22f) + 0.5f * Tin(t, 0.03f, 690f, 40f) + Sin(t * (95 - 80 * t)) * Hit(t, 0f, 20f), 0.05f, 0.2f, 0.7f, 0.8f);
                case Snd.Pace: // a roll on the drum, and a cymbal
                    return NeonSounds.Of(1.3f, t => { float s = 0f; for (int k = 0; k < 13; k++) s += (0.25f + 0.05f * k) * Hit(t, k * 0.036f, 40f) * (k % 2 == 0 ? 1f : 0.8f); s *= a.Run(Hiss(), 1500f, 0.7f) * 1.6f; return s + 0.9f * b.Run(Hiss(), 4200f, 0.6f) * Hit(t, 0.48f, 5f) + Sin(t * 62) * Hit(t, 0.48f, 9f); }, 0.15f, 0.4f, 0.75f, 0.9f);
                case Snd.Fury: // it roars, through its bellows
                    return NeonSounds.Of(1.5f, t => { float u = t / 1.5f; p += (92 + 60 * Sin(u * 0.5) - 30 * u) * (1 + 0.03 * Sin(t * 31)) * dt; return (a.Run(NeonSounds.Saw(p) + 0.5f * NeonSounds.Saw(p * 1.51) + 0.4f * Hiss(), 420f + 500f * Sin(u * 0.5), 1.6f) + 0.5f * b.Run(NeonSounds.Saw(p), 1500f, 3f)) * Clamp(t * 16f) * Sin(0.12 + u * 0.38); }, 0.25f, 0.7f, 0.9f, 0.8f);
                case Snd.Thrown: // a slide whistle, up and down again, for as long as they fly
                    return NeonSounds.Of(0.98f, t => { float u = t / 0.95f; p += (620 + 1150 * Math.Sin(Math.PI * Math.Min(1f, u * 0.92f + 0.02f))) * (1 + 0.012 * Sin(t * 13)) * dt; return (Sin(p) + 0.18f * Sin(p * 3) + 0.05f * a.Run(Hiss(), 2400f, 1f)) * Clamp(t * 30f) * Clamp((0.97f - t) * 22f); }, 0.1f, 0.3f, 0.6f, 0.9f);
                case Snd.Hay: return NeonSounds.Of(0.8f, t => { float s = Sin(t * (88 - 60 * t)) * Hit(t, 0f, 10f) * 1.2f + a.Run(Hiss(), 2600f - 1800f * t, 0.7f) * Hit(t, 0f, 9f); for (int k = 0; k < 14; k++) s += 0.25f * Hiss() * Hit(t, 0.05f + 0.04f * k, 130f); return s; }, 0.08f, 0.3f, 0.95f, 0.7f);
                case Snd.Cheer: { var crowd = Voices(26, 190f, 470f, u => 1f + 0.35f * Math.Min(1f, u * 2.2f) - 0.12f * u, 0.45f); return NeonSounds.Of(2.6f, t => crowd(t) * Exp(-Math.Max(0f, t - 0.7f) * 1.7f) + 0.35f * Hiss() * (rng.NextDouble() < 0.02 ? 1f : 0f) + 0.10f * a.Run(Hiss(), 1700f, 0.6f) * Exp(-t), 0.2f, 0.6f, 0.8f, 0.7f); }
                case Snd.Gasp: { var crowd = Voices(18, 170f, 330f, u => 1.25f - 0.32f * Math.Min(1f, u * 1.5f), 0.12f); return NeonSounds.Of(1.3f, t => crowd(t) * Sin(Math.Min(0.5f, t * 1.2f)) * Exp(-Math.Max(0f, t - 0.35f) * 4f), 0.2f, 0.5f, 0.6f, 0.6f); }
                case Snd.Lead: return NeonSounds.Of(0.9f, t => { float s = 0f; int[] run = { 67, 72, 76, 79 }; for (int k = 0; k < run.Length; k++) s += Horn(t, k * 0.09f, run[k], k == 3 ? 4f : 11f); return s; }, 0.2f, 0.5f, 0.6f, 0.8f);
                case Snd.Tamed: // the spring has run down
                    return NeonSounds.Of(2.6f, t => { float s = 0f; for (int k = 0; k < 9; k++) s += 0.5f * Tin(t, 0.10f * k + 0.018f * k * k, 1300f - 90f * k, 60f); int[] run = { 60, 64, 67, 72, 76, 79, 84 }; for (int k = 0; k < run.Length; k++) s += 0.8f * Horn(t, 1.1f + k * 0.08f, run[k], k == 6 ? 2.4f : 9f); return s; }, 0.25f, 0.8f, 0.8f, 0.85f);
                case Snd.Home: // shave and a haircut, and what comes after that
                    return NeonSounds.Of(3.4f, t => { float s = 0f; float[] when = { 0f, 0.28f, 0.42f, 0.56f, 0.84f, 1.40f, 1.68f }; int[] run = { 72, 67, 67, 69, 67, 71, 72 }; for (int k = 0; k < run.Length; k++) { foreach (int down in new[] { 0, -12, -24 }) s += 0.55f * Tones(t, when[k], NeonSounds.Hz(run[k] + down), k == 6 ? 2.2f : 7f, 1f, 2f, 3f); } foreach (int note in new[] { 48, 52, 55, 64, 76 }) s += 0.4f * Tones(t, 1.68f, NeonSounds.Hz(note), 2.2f, 1f, 2f, 3f); return s; }, 0.25f, 0.9f, 0.9f, 0.85f);
            }
            return new float[Rate / 10];

            // A small trumpet
            float Horn(float t, float at, int note, float fast) { if (t < at) return 0f; float u = t - at, hz = NeonSounds.Hz(note), s = 0f; for (int k = 1; k < 7; k++) s += Sin(u * hz * k) * Exp(-u * fast * (0.6f + 0.15f * k)) * Math.Min(1f, u * (90f - 9f * k)) / k; return 0.6f * s; }
        }
    }
}
