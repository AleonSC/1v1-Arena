using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Lunar
{
    /// <summary>What Moon Race can sound like. The first goes on and on.</summary>
    public enum Snd { Engine, Land, Crunch, Tape, Step, Hop, Thud, Dig, Dug, Full, Drop, Flag, Bump, No, Lift, Dry, Home, Point, Hurry, Tick, End, Climb, Fuel, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class LunarSounds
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
            clips[k] = AudioClip.Create("Lunar " + n, v.Length, 1, Rate, false);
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

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/LunarPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            const float dt = 1f / Rate;
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            // Something hollow made of cardboard that is hit
            float Box(float t, float at, float hz, float fast) => t < at ? 0f : (Sin((t - at) * hz * (1f + 0.25f * Exp(-(t - at) * 60f))) + 0.45f * Sin((t - at) * hz * 1.73f) * Exp(-(t - at) * 20f)) * Hit(t, at, fast);
            switch (what)
            {
                case Snd.Engine: // two children who blow: pshhh, with loose lips
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(4.4f, t =>
                    {
                        float lips = 0.62f + 0.38f * Sin(t * 27f + 0.3f * Sin(t * 2f)), hiss = Hiss();
                        return a.Run(hiss, 620f + 90f * Sin(t * 1.5f), 0.9f, true) * lips + 0.35f * b.Run(hiss, 2600f + 300f * Sin(t * 1f), 0.8f) * (0.7f + 0.3f * lips) + 0.35f * c.Run(Hiss(), 95f, 1.2f, true);
                    }, 0f, 0f, 1f, 0.5f), Rate * 4), 0.6f);
                case Snd.Land: return NeonSounds.Of(0.6f, t => Box(t, 0f, 92f, 13f) + 0.6f * Box(t, 0.05f, 128f, 18f) + 0.7f * a.Run(Hiss(), 520f, 0.9f, true) * Hit(t, 0f, 16f) + 0.25f * b.Run(Hiss(), 2400f, 1f) * Hit(t, 0.02f, 24f), 0.05f, 0.2f, 0.9f, 0.7f);
                case Snd.Crunch: // a box that gives way, piece after piece
                {
                    var when = new float[14]; var loud = new float[14];
                    for (int i = 0; i < 14; i++) { when[i] = i * 0.045f + 0.03f * (float)rng.NextDouble(); loud[i] = (0.4f + 0.6f * (float)rng.NextDouble()) * (1f - i * 0.05f); }
                    return NeonSounds.Of(1.2f, t => { float s = Box(t, 0f, 74f, 9f), h = 0f; for (int i = 0; i < 14; i++) { h += Hit(t, when[i], 55f) * loud[i]; s += 0.4f * Box(t, when[i], 150f + 37f * (i * 5 % 7), 34f) * loud[i]; } return s + a.Run(Hiss(), 1500f, 0.8f) * h * 1.5f; }, 0.1f, 0.3f, 0.95f, 0.85f);
                }
                case Snd.Tape: // off the roll: it goes up as the end comes loose
                    return NeonSounds.Of(0.75f, t => { float u = Clamp(t / 0.55f), z = (t * (150f + 260f * u)) % 1f; return a.Run(Hiss(), 1500f + 2600f * u, 1.4f) * (0.35f + 0.65f * (1f - z)) * Clamp(t * 30f) * (t < 0.55f ? 0.5f + 0.5f * u : Exp(-(t - 0.55f) * 60f)) + 0.8f * Box(t, 0.60f, 420f, 44f); }, 0f, 0.1f, 0.6f, 0.9f);
                case Snd.Step: return NeonSounds.Of(0.13f, t => a.Run(Hiss(), 900f - 2600f * t, 1f) * Hit(t, 0f, 34f) + 0.5f * Sin(t * 110f) * Hit(t, 0f, 40f), 0f, 0f, 0.45f, 0.6f);
                case Snd.Hop: { double p = 0; return NeonSounds.Of(0.34f, t => { p += (190 + 900 * t) / Rate; return Sin(p) * Exp(-t * 8f) * Clamp(t * 60f) + 0.4f * a.Run(Hiss(), 900f + 2200f * t, 1.6f) * Sin(t / 0.68); }, 0.05f, 0.15f, 0.45f, 0.8f); }
                case Snd.Thud: return NeonSounds.Of(0.28f, t => Sin(t * (118f - 90f * t)) * Hit(t, 0f, 20f) + 0.6f * a.Run(Hiss(), 620f, 1f) * Hit(t, 0f, 22f), 0f, 0f, 0.55f, 0.6f);
                case Snd.Dig: // one go with the scoop
                    return NeonSounds.Of(0.30f, t => a.Run(Hiss(), 1100f + 1900f * t, 1.5f) * Sin(Clamp(t / 0.26f) * 0.5f) * (0.75f + 0.25f * Sin(t * 60f)) + 0.3f * Tones(t, 0f, 1450f, 60f, 1f, 2.7f), 0f, 0f, 0.4f, 0.8f);
                case Snd.Dug: // plop, and into the bucket
                    return NeonSounds.Of(0.55f, t => (t < 0.09f ? Sin(t * (300f + 3400f * t)) * Clamp(t * 200f) * Clamp((0.09f - t) * 60f) : 0f) + 0.7f * Box(t, 0.12f, 240f, 24f) + 0.55f * Tones(t, 0.13f, 1047f, 12f, 1f, 2.76f) + 0.55f * Tones(t, 0.21f, 1568f, 10f, 1f, 2.76f), 0.1f, 0.3f, 0.65f, 0.9f);
                case Snd.Full: return NeonSounds.Of(0.34f, t => Box(t, 0f, 190f, 26f) + Box(t, 0.12f, 150f, 22f), 0f, 0f, 0.55f, 0.8f);
                case Snd.Drop: return NeonSounds.Of(0.26f, t => (t < 0.12f ? Sin(t * (620f - 2600f * t)) * Clamp((0.12f - t) * 40f) * 0.6f : 0f) + Box(t, 0.12f, 170f, 26f), 0f, 0f, 0.5f, 0.8f);
                case Snd.Flag: // in it goes, and it flaps
                    return NeonSounds.Of(1.3f, t => 0.9f * Box(t, 0f, 165f, 20f) + a.Run(Hiss(), 1000f, 1f) * Clamp((t - 0.08f) * 20f) * Exp(-t * 4f) * Math.Max(0f, Sin(t * 13f)) * 0.7f + 0.6f * Tones(t, 0.10f, 784f, 7f, 1f, 2.76f) + 0.6f * Tones(t, 0.22f, 988f, 7f, 1f, 2.76f) + 0.7f * Tones(t, 0.34f, 1175f, 5f, 1f, 2.76f), 0.15f, 0.5f, 0.75f, 0.9f);
                case Snd.Bump: // two boxes, head on
                    return NeonSounds.Of(0.5f, t => Box(t, 0f, 210f, 17f) + 0.8f * Box(t, 0.015f, 262f, 19f) + 0.8f * Hiss() * Hit(t, 0f, 80f) + 0.35f * Sin(t * (520f - 500f * t)) * Hit(t, 0.05f, 9f), 0.05f, 0.2f, 0.85f, 0.9f);
                case Snd.No: return NeonSounds.Of(0.16f, t => Box(t, 0f, 205f, 32f), 0f, 0f, 0.45f, 0.7f);
                case Snd.Lift: // the tape goes, and off it is
                    return NeonSounds.Of(1.5f, t => 0.9f * Box(t, 0f, 84f, 8f) + a.Run(Hiss(), 2500f, 1.2f) * Hit(t, 0f, 14f) * 0.8f + b.Run(Hiss(), 300f + 1500f * t, 0.9f, true) * Clamp(t * 5f) * Clamp((1.5f - t) * 1.2f) * (0.7f + 0.3f * Sin(t * 26f)), 0.05f, 0.3f, 0.8f, 0.8f);
                case Snd.Dry: // out of breath
                    return NeonSounds.Of(0.95f, t => { float k = t * (17f - 9f * t) % 1f; return a.Run(Hiss(), 700f, 1f, true) * (k < 0.45f ? 1f : 0.05f) * Clamp((0.8f - t) * 2f) + 0.4f * b.Run(Hiss(), 1700f, 2f) * Clamp((t - 0.55f) * 8f) * Clamp((0.95f - t) * 5f); }, 0f, 0.1f, 0.6f, 0.7f);
                case Snd.Home: // a kazoo, very proud
                {
                    int[] run = { 67, 72, 76, 79, 76, 79 }; float[] at = { 0f, 0.13f, 0.26f, 0.39f, 0.65f, 0.78f, 1.45f }; double p = 0;
                    return NeonSounds.Of(1.6f, t => { int k = 0; while (k < 5 && t >= at[k + 1]) k++; float u = t - at[k], hz = NeonSounds.Hz(run[k]); if (t > at[6]) u = 0f; p += hz * (1f - 0.05f * Exp(-u * 40f) + 0.012f * Sin(t * 6f)) / Rate; float s = NeonSounds.Saw(p); return (a.Run(s + 0.2f * Hiss(), 1250f, 2f) + 0.5f * b.Run(s, 2900f, 2.5f)) * Clamp(u * 50f) * Clamp((at[k + 1] - t) * 40f) * 0.7f + 0.3f * Tones(t, at[k], hz * 2f, 8f, 1f, 2.76f); }, 0.2f, 0.6f, 0.8f, 0.9f);
                }
                case Snd.Point: return NeonSounds.Of(0.25f, t => Tones(t, 0f, 1319f, 18f, 1f, 2.76f, 5.4f), 0.05f, 0.2f, 0.45f, 0.9f);
                case Snd.Hurry: // somebody beats on a saucepan
                    return NeonSounds.Of(1.1f, t => { float s = 0f; for (int k = 0; k < 6; k++) s += (k % 2 == 0 ? 1f : 0.75f) * Tones(t, k * 0.12f, 640f, 11f, 1f, 1.51f, 2.63f, 3.9f); return s; }, 0.1f, 0.4f, 0.6f, 0.9f);
                case Snd.Tick: return NeonSounds.Of(0.12f, t => Box(t, 0f, 520f, 46f) + 0.5f * Tones(t, 0f, 1040f, 50f, 1f, 2.7f), 0f, 0f, 0.5f, 0.9f);
                case Snd.End: // the toy piano's last word
                    return NeonSounds.Of(2.6f, t => { float s = 0f; int[] run = { 72, 76, 79, 84, 79, 84, 88 }; for (int k = 0; k < run.Length; k++) s += 0.5f * Tones(t, k * 0.13f, NeonSounds.Hz(run[k]), 6f, 1f, 2.76f, 5.4f); foreach (int note in new[] { 48, 60, 64, 67, 72, 76 }) s += 0.35f * Tones(t, 1.05f + (note - 48) * 0.0022f, NeonSounds.Hz(note), 2.8f, 1f, 2.76f, 5.4f); return s; }, 0.25f, 0.9f, 0.85f, 0.85f);
                case Snd.Fuel: // glug, glug, glug, and higher as it fills up
                    return NeonSounds.Of(1.1f, t => { float s = 0f; for (int k = 0; k < 6; k++) { float u = t - k * 0.16f; if (u >= 0f && u < 0.14f) s += Sin(u * (210f + 45f * k + 1500f * u)) * Clamp(u * 120f) * Clamp((0.14f - u) * 30f); } return s + 0.18f * a.Run(Hiss(), 800f + 700f * t, 1.6f) * Clamp(t * 20f) * Clamp((1f - t) * 6f); }, 0.03f, 0.15f, 0.6f, 0.8f);
                case Snd.Climb: return NeonSounds.Of(0.55f, t => Box(t, 0f, 230f, 28f) + 0.9f * Box(t, 0.16f, 260f, 28f) + 0.9f * Box(t, 0.32f, 292f, 28f), 0f, 0.1f, 0.5f, 0.8f);
            }
            return new float[Rate / 10];
        }
    }
}
