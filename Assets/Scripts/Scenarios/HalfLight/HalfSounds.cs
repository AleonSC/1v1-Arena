using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>What Half Light can sound like. The first three go on and on.</summary>
    public enum Snd { Engine, Wind, Hum, Pad, Smash, Touch, Boom, Top, Pass, Gate, Win, Lose, Dash, Knock, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class HalfSounds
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
            clips[k] = AudioClip.Create("Half Light " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/HalfPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            // A note with a clear edge, like glass
            float Bell(float t, float at, double note, float fast) { if (t < at) return 0f; float u = t - at, hz = NeonSounds.Hz(note); return (Sin(u * hz) + 0.4f * Sin(u * hz * 2) * Exp(-u * fast) + 0.18f * Sin(u * hz * 5.4) * Exp(-u * fast * 3)) * Math.Min(1f, u * 500f) * Exp(-u * fast); }
            float[] Loop(float seconds, float loud, Func<float, float> at) => NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(seconds + 0.25f, at, 0f, 0f, 1f, 1f), (int)(Rate * seconds)), loud);
            switch (what)
            {
                case Snd.Engine: // an electric one: a low tooth, and a whine high above it. All its tones fit in a second
                    return Loop(1f, 0.5f, t => 0.34f * NeonSounds.Saw(t * 82) + 0.22f * NeonSounds.Saw(t * 123) + 0.30f * Sin(t * 164 + 0.6 * Sin(t * 41)) + 0.16f * Sin(t * 656 + 0.5 * Sin(t * 82)) + 0.10f * Sin(t * 1312 + 0.4 * Sin(t * 6)));
                case Snd.Wind: return Loop(2f, 0.5f, t => 0.9f * a.Run(Hiss(), 620f + 120f * Sin(t * 1), 0.8f) + 0.45f * b.Run(Hiss(), 1900f + 300f * Sin(t * 1.5), 1.1f));
                case Snd.Hum: return Loop(1f, 0.4f, t => 0.5f * Sin(t * 220 + 1.2 * Sin(t * 55)) + 0.3f * Sin(t * 330) + 0.2f * Sin(t * 880 + 0.8 * Sin(t * 11)));
                case Snd.Pad: return NeonSounds.Of(0.45f, t => { p += (330 + 1700 * t) * dt; return (0.6f * Sin(p) + 0.25f * Sin(p * 2)) * Clamp(t * 90f) * Exp(-t * 6f) + 0.8f * a.Run(Hiss(), 900f + 5200f * t, 1.5f) * Clamp(t * 30f) * Exp(-t * 6f); }, 0.15f, 0.35f, 0.6f, 0.9f);
                case Snd.Smash: // a pane as large as a house
                    return NeonSounds.Of(1.1f, t => { p += (54 + 170 * Exp(-t * 26)) * dt; float s = 1.1f * Sin(p) * Exp(-t * 7f) + 0.9f * a.Run(Hiss(), 2400f * Exp(-t * 3) + 500f, 0.9f) * Exp(-t * 6f); if (rng.NextDouble() < 0.0022 * Exp(-t * 2.2)) q = 2.2; q *= 0.996; return s + 0.7f * b.Run((float)q * Hiss(), 4300f, 9f) + 0.4f * c.Run((float)q * Hiss(), 6100f, 12f); }, 0.35f, 0.9f, 0.9f, 0.95f);
                case Snd.Touch: return NeonSounds.Of(0.5f, t => { p += (140 - 90 * t) * dt; return (0.5f * NeonSounds.Saw(p) * (Sin(t * 47) > 0f ? 1f : 0.3f) + a.Run(Hiss(), 3000f - 3400f * t, 1.6f)) * Exp(-t * 6f); }, 0.1f, 0.25f, 0.75f, 0.9f);
                case Snd.Boom: // first a crack, then the air behind it
                    return NeonSounds.Of(1.9f, t => { p += (34 + 90 * Exp(-t * 9)) * dt; return 1.6f * Sin(p) * Clamp(t * 200f) * Exp(-t * 2.6f) + 1.2f * a.Run(Hiss(), 180f + 2600f * Exp(-t * 14f), 0.7f) * Exp(-t * 3f) + 0.8f * Hiss() * Exp(-t * 60f); }, 0.6f, 1.8f, 0.95f, 0.8f);
                case Snd.Top: return NeonSounds.Of(1.4f, t => 0.5f * (Bell(t, 0f, 69, 3f) + Bell(t, 0.09f, 76, 3f) + Bell(t, 0.18f, 81, 2.6f) + Bell(t, 0.27f, 88, 2.4f)), 0.4f, 1.2f, 0.6f, 0.9f);
                case Snd.Pass: return NeonSounds.Of(0.35f, t => 0.6f * (Bell(t, 0f, 76, 12f) + Bell(t, 0.07f, 83, 11f)), 0.15f, 0.4f, 0.4f, 0.9f);
                case Snd.Gate: // something large goes by very close
                    return NeonSounds.Of(0.30f, t => { float u = t / 0.30f; return a.Run(Hiss(), 1500f - 1100f * u, 1.1f) * Sin(u * 0.5); }, 0f, 0f, 0.5f, 0.8f);
                case Snd.Win: return NeonSounds.Of(1.9f, t => 0.4f * (Bell(t, 0f, 69, 3f) + Bell(t, 0.12f, 73, 3f) + Bell(t, 0.24f, 76, 3f) + Bell(t, 0.40f, 81, 1.6f) + Bell(t, 0.40f, 85, 1.6f) + Bell(t, 0.40f, 57, 1.8f)), 0.45f, 1.4f, 0.75f, 0.9f);
                case Snd.Dash: // the air tears, and the engine with it
                    return NeonSounds.Of(0.6f, t => { p += (110 + 620 * Exp(-t * 5)) * dt; return 0.45f * NeonSounds.Saw(p) * Clamp(t * 60f) * Exp(-t * 7f) + 1.1f * a.Run(Hiss(), 700f + 4200f * Exp(-t * 5f), 1.2f) * Clamp(t * 50f) * Exp(-t * 5f); }, 0.15f, 0.4f, 0.75f, 0.9f);
                case Snd.Knock: // metal on metal
                    return NeonSounds.Of(0.6f, t => { p += (60 + 200 * Exp(-t * 30)) * dt; return 1.2f * Sin(p) * Exp(-t * 11f) + 0.9f * Hiss() * Exp(-t * 55f) + 0.5f * b.Run(Hiss() * Exp(-t * 9f), 1900f, 11f) + 0.4f * c.Run(Hiss() * Exp(-t * 7f), 3100f, 14f); }, 0.2f, 0.5f, 0.9f, 0.9f);
                default: return NeonSounds.Of(1.5f, t => 0.45f * (Bell(t, 0f, 69, 3f) + Bell(t, 0.18f, 68, 3f) + Bell(t, 0.36f, 64, 1.8f) + Bell(t, 0.36f, 52, 2f)), 0.4f, 1.2f, 0.6f, 0.8f);
            }
        }
    }
}
