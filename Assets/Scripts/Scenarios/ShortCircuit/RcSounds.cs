using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Rc
{
    /// <summary>What Short Circuit can sound like. The first four go on and on.</summary>
    public enum Snd { Motor, Skid, Gravel, Rush, Look, Ready, Light, Go, Battery, Boost, Jump, Land, Bump, Crunch, Thud, Cat, Kick, Splash, Lost, Lap, Last, Win, Lose, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class RcSounds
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
            clips[k] = AudioClip.Create("Rc " + n, v.Length, 1, Rate, false);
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

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/RcPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            // Little bells one after the other
            float Run(float t, float apart, float fast, params int[] notes) { float s = 0f; for (int k = 0; k < notes.Length; k++) s += 0.6f * Tones(t, k * apart, NeonSounds.Hz(notes[k]), fast, 1f, 2f, 5.4f); return s; }
            // Something hollow made of plastic
            float Clack(float t, float at, float hz) => Tones(t, at, hz, 55f, 1f, 1.83f, 2.9f) + 0.7f * Hiss() * Hit(t, at, 120f);
            float[] Loop(float seconds, float loud, Func<float, float> at) => NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(seconds + 0.25f, at, 0f, 0f, 1f, 1f), (int)(Rate * seconds)), loud);
            switch (what)
            {
                case Snd.Motor: // a small electric motor and its gears: a whine with teeth. All its tones fit in a second
                    return Loop(1f, 0.5f, t => 0.50f * NeonSounds.Saw(t * 160) * (0.8f + 0.2f * Sin(t * 20)) + 0.35f * Sin(t * 640 + 0.4 * Sin(t * 40)) + 0.22f * Sin(t * 1120 + 0.5 * Sin(t * 80)) + 0.10f * Sin(t * 2080) + 0.10f * a.Run(Hiss(), 2400f, 1.4f));
                case Snd.Skid: return Loop(1.2f, 0.5f, t => a.Run(Hiss(), 1900f + 300f * Sin(t * 5), 5f) + 0.5f * b.Run(Hiss(), 3100f, 3f));
                case Snd.Gravel: return Loop(1.4f, 0.5f, t => 0.7f * a.Run(Hiss(), 700f, 0.9f) + (rng.NextDouble() < 0.004 ? 5f * Hiss() : 0f) + 0.3f * b.Run(Hiss(), 2600f, 1f));
                case Snd.Rush: return Loop(1.2f, 0.5f, t => a.Run(Hiss(), 900f + 120f * Sin(t * 10), 1.6f) + 0.35f * Sin(t * 880 + 0.8 * Sin(t * 30)));
                case Snd.Look: return NeonSounds.Of(0.10f, t => Clack(t, 0f, 760f), 0f, 0f, 0.45f, 0.9f);
                case Snd.Ready: return NeonSounds.Of(0.50f, t => Clack(t, 0f, 520f) * 0.6f + Run(t - 0.04f, 0.08f, 11f, 79, 86), 0.12f, 0.3f, 0.6f, 0.9f);
                case Snd.Light: return NeonSounds.Of(0.34f, t => (Sin(t * 523) + 0.35f * Sin(t * 1046) + 0.2f * Sin(t * 1569)) * Clamp(t * 200f) * Clamp((0.26f - t) * 30f), 0.1f, 0.2f, 0.5f, 0.8f);
                case Snd.Go: return NeonSounds.Of(0.80f, t => (Sin(t * 1046) + 0.35f * Sin(t * 2093) + 0.25f * Sin(t * 3139)) * Clamp(t * 200f) * Exp(-t * 3.5f), 0.15f, 0.4f, 0.65f, 0.9f);
                case Snd.Battery: // it charges
                    return NeonSounds.Of(0.42f, t => { p += (420 + 2600 * t) * dt; return (Sin(p) + 0.4f * Sin(p * 2)) * Clamp(t * 60f) * Exp(-t * 7f) + 0.5f * Tones(t, 0.13f, 1568f, 11f, 1f, 2f); }, 0.1f, 0.25f, 0.6f, 0.9f);
                case Snd.Boost: return NeonSounds.Of(0.55f, t => { p += (180 + 900 * t) * dt; return a.Run(Hiss(), 600f + 5200f * t, 1.4f) * Exp(-t * 5f) * 1.3f + 0.4f * NeonSounds.Saw(p) * Exp(-t * 6f); }, 0.1f, 0.2f, 0.7f, 0.85f);
                case Snd.Jump: return NeonSounds.Of(0.34f, t => { p += (300 + 700 * t) * dt; return 0.5f * Sin(p) * Sin(t / 0.68) + a.Run(Hiss(), 1500f + 1500f * t, 1.3f) * Sin(t / 0.68) * 0.6f; }, 0f, 0f, 0.4f, 0.8f);
                case Snd.Land: return NeonSounds.Of(0.26f, t => Sin(t * (150 - 200 * t)) * Hit(t, 0f, 22f) + 0.6f * Clack(t, 0.004f, 340f) + 0.35f * Clack(t, 0.055f, 480f), 0f, 0f, 0.65f, 0.8f);
                case Snd.Bump: return NeonSounds.Of(0.20f, t => Clack(t, 0f, 410f) + 0.4f * Clack(t, 0.03f, 610f), 0.05f, 0.1f, 0.65f, 0.9f);
                case Snd.Crunch: return NeonSounds.Of(0.42f, t => { float s = 0.9f * Sin(t * (130 - 120 * t)) * Hit(t, 0f, 18f); for (int k = 0; k < 6; k++) s += Clack(t, k * 0.026f, 300f + (k * 271) % 500) * (1f - k * 0.13f); return s; }, 0.1f, 0.25f, 0.9f, 0.9f);
                case Snd.Thud: return NeonSounds.Of(0.26f, t => Sin(t * (118 - 130 * t)) * Hit(t, 0f, 20f) + 0.5f * Clack(t, 0f, 280f), 0.05f, 0.1f, 0.75f, 0.7f);
                case Snd.Cat: // it isn't pleased
                    return NeonSounds.Of(0.70f, t => { float u = t / 0.70f; p += (520 + 620 * Sin(u * 0.5) - 260 * u) * (1 + 0.012 * Sin(t * 31)) * dt; float open = 700f + 1500f * Sin(u * 0.5); return (a.Run(NeonSounds.Saw(p) + 0.15f * Hiss(), open, 2.6f) + 0.5f * b.Run(NeonSounds.Saw(p), open * 2.3f, 3.5f)) * Clamp(t * 24f) * Clamp((0.70f - t) * 7f); }, 0.12f, 0.3f, 0.85f, 0.9f);
                case Snd.Kick: return NeonSounds.Of(0.36f, t => { p += (190 + 90 * Exp(-t * 30f)) * dt; return Sin(p) * Hit(t, 0f, 13f) + 0.4f * Tones(t, 0f, 560f, 30f, 1f, 1.5f); }, 0.05f, 0.15f, 0.7f, 0.8f);
                case Snd.Splash: return NeonSounds.Of(0.60f, t => { float s = a.Run(Hiss(), 1500f - 1500f * t, 0.8f, true) * Clamp(t * 60f) * Exp(-t * 8f) * 1.3f; for (int k = 0; k < 6; k++) { float at = 0.05f + 0.05f * k; if (t >= at) s += 0.45f * Sin((t - at) * (210 + (k * 173) % 320) * (1 + (t - at) * 5)) * Hit(t, at, 26f); } return s; }, 0f, 0f, 0.8f, 0.6f);
                case Snd.Lost: return NeonSounds.Of(0.62f, t => { p += (620 - 720 * t) * (1 + 0.03 * Sin(t * 14)) * dt; return (Sin(p) + 0.3f * Sin(p * 3)) * Clamp(t * 40f) * Clamp((0.62f - t) * 5f); }, 0.1f, 0.25f, 0.55f, 0.8f);
                case Snd.Lap: return NeonSounds.Of(0.55f, t => Run(t, 0.07f, 9f, 76, 83), 0.15f, 0.35f, 0.55f, 0.9f);
                case Snd.Last: return NeonSounds.Of(0.95f, t => Run(t, 0.10f, 7f, 79, 79, 79, 84), 0.2f, 0.5f, 0.7f, 0.9f);
                case Snd.Win: return NeonSounds.Of(2.2f, t => { float s = Run(t, 0.12f, 6f, 72, 76, 79, 84, 79, 84); foreach (int n in new[] { 48, 60, 64, 67, 72, 76 }) s += 0.4f * Tones(t, 0.80f, NeonSounds.Hz(n), 2.4f, 1f, 2f, 3f); return s; }, 0.25f, 0.9f, 0.9f, 0.85f);
                case Snd.Lose: return NeonSounds.Of(1.6f, t => { float s = Run(t, 0.18f, 5f, 72, 71, 67, 64); foreach (int n in new[] { 45, 57, 60, 64 }) s += 0.4f * Tones(t, 0.80f, NeonSounds.Hz(n), 2.6f, 1f, 2f, 3f); return s; }, 0.25f, 0.8f, 0.75f, 0.75f);
            }
            return new float[Rate / 10];
        }
    }
}
