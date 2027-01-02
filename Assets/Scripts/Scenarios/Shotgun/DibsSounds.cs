using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Dibs
{
    /// <summary>What Shotgun can sound like. The first four go on and on.</summary>
    public enum Snd
    {
        Rain, Wind, Rotor, Fire,
        Step, Wade, Take, Put, No, Beep, Hurry, Paid, Jump, Land, Shove, Whiff, Throw, Splat, Milk, Drink, Umbrella, Block, Balloons, Lock, Aerial, Honk,
        Warn, Bolt, Thunder, Falls, Boom, Rattle, Climb, Tick, Home, Count
    }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class DibsSounds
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
            clips[k] = AudioClip.Create("Dibs " + n, v.Length, 1, Rate, false);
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

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/DibsPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 57 + 11);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            float Blub(float t, float at, float hz, float fast) => t < at ? 0f : Sin((t - at) * hz * (1f + (t - at) * 5f)) * Hit(t, at, fast);
            float Thump(float t, float at, float hz, float fast) => t < at ? 0f : Sin((t - at) * hz * (0.45f + 0.55f * Exp(-(t - at) * 18f))) * Hit(t, at, fast);
            switch (what)
            {
                case Snd.Rain: // much of it, and single drops on car roofs
                {
                    int n = Rate * 6; var o = NeonSounds.Closed(NeonSounds.Of(7f, t => a.Run(Hiss(), 2600f, 0.6f, true) * 0.30f + b.Run(Hiss(), 700f, 0.7f, true) * 0.35f, 0f, 0f, 1f, 1f), n);
                    for (int k = 0; k < 420; k++) { int at = rng.Next(n); float hz = 500f + 1900f * (float)rng.NextDouble(), loud = 0.05f + 0.20f * (float)(rng.NextDouble() * rng.NextDouble()); for (int i = 0; i < Rate * 0.04f; i++) o[(at + i) % n] += Sin(i * dt * hz) * Exp(-i * dt * 120f) * loud; }
                    return NeonSounds.Level(o, 0.55f);
                }
                case Snd.Wind: // it howls round the lamps
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(9f, t => { float g = 0.5f + 0.5f * Sin(t / 4.0), h = 0.5f + 0.5f * Sin(t / 2.0 + 0.3); return a.Run(Hiss(), 260f + 240f * g, 2.2f) * (0.35f + 0.65f * g) + 0.55f * b.Run(Hiss(), 620f + 300f * h, 9f) * h * h; }, 0f, 0f, 1f, 1f), Rate * 8), 0.55f);
                case Snd.Rotor:
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(3f, t => { float u = t * 11f % 1f; return a.Run(Hiss(), 240f + 500f * Exp(-u * 9f), 1f, true) * (0.2f + Exp(-u * 7f)) + 0.6f * Sin(t * 66) * Exp(-u * 5f); }, 0f, 0f, 1f, 1f), Rate * 2), 0.6f);
                case Snd.Fire:
                {
                    int n = Rate * 4; var o = NeonSounds.Closed(NeonSounds.Of(5f, t => a.Run(Hiss(), 330f + 80f * Sin(t * 1.5), 0.8f, true) * (0.7f + 0.3f * Sin(t * 2.5)), 0f, 0f, 1f, 1f), n);
                    for (int k = 0; k < 90; k++) { int at = rng.Next(n); float loud = (float)Math.Pow(rng.NextDouble(), 3) * 0.7f; for (int i = 0; i < Rate * 0.02f; i++) o[(at + i) % n] += Hiss() * Exp(-i * dt * 330f) * loud; }
                    return NeonSounds.Level(o, 0.6f);
                }
                case Snd.Step: return NeonSounds.Of(0.10f, t => a.Run(Hiss(), 1100f - 5000f * t, 1.3f) * Hit(t, 0f, 55f) + 0.5f * Thump(t, 0f, 190f, 50f), 0.05f, 0.1f, 0.5f, 0.8f);
                case Snd.Wade: return NeonSounds.Of(0.26f, t => a.Run(Hiss(), 2300f - 4500f * t, 1f) * Clamp(t * 70f) * Exp(-t * 17f) + 0.5f * Thump(t, 0f, 160f, 40f) + 0.35f * Blub(t, 0.06f, 520f, 34f), 0f, 0f, 0.55f, 0.85f);
                case Snd.Take: return NeonSounds.Of(0.30f, t => a.Run(Hiss(), 2600f, 1.5f) * Hit(t, 0f, 45f) * 0.7f + Tones(t, 0.03f, 880f, 22f, 1f, 2f) + Tones(t, 0.09f, 1318f, 18f, 1f, 2f), 0.1f, 0.2f, 0.6f, 0.9f);
                case Snd.Put: return NeonSounds.Of(0.22f, t => Thump(t, 0f, 260f, 26f) + 0.4f * a.Run(Hiss(), 1200f, 1.4f) * Hit(t, 0f, 40f), 0f, 0f, 0.55f, 0.8f);
                case Snd.No: return NeonSounds.Of(0.20f, t => { p += (t < 0.09f ? 233f : 196f) * dt; return a.Run(NeonSounds.Saw(p), 900f, 1.2f, true) * Clamp((0.2f - t) * 40f); }, 0f, 0f, 0.4f, 0.8f);
                case Snd.Beep: return NeonSounds.Of(0.13f, t => (Sin(t * 1975) + 0.25f * Sin(t * 3950)) * Clamp((0.09f - t) * 200f), 0.08f, 0.15f, 0.35f, 0.95f);
                case Snd.Hurry: // the loudspeaker on the ceiling: ding, dong
                    return NeonSounds.Of(1.5f, t => Tones(t, 0f, 784f, 4f, 1f, 2f, 3f) + Tones(t, 0.38f, 622f, 3.4f, 1f, 2f, 3f), 0.3f, 0.7f, 0.6f, 0.8f);
                case Snd.Paid: // the drawer jumps open
                    return NeonSounds.Of(1.0f, t => 0.8f * Hiss() * Hit(t, 0f, 70f) + a.Run(Hiss(), 3200f, 4f) * Hit(t, 0.07f, 40f) + Tones(t, 0.13f, 2093f, 6f, 1f, 2.76f, 5.4f) + 0.8f * Tones(t, 0.17f, 2637f, 5f, 1f, 2.76f), 0.2f, 0.4f, 0.8f, 1f);
                case Snd.Jump: return NeonSounds.Of(0.18f, t => a.Run(Hiss(), 700f + 5200f * t, 1.5f) * Sin(t / 0.36), 0f, 0f, 0.35f, 0.8f);
                case Snd.Land: return NeonSounds.Of(0.22f, t => Thump(t, 0f, 210f, 24f) + 0.6f * a.Run(Hiss(), 1700f - 4000f * t, 1f) * Hit(t, 0f, 24f), 0f, 0f, 0.6f, 0.8f);
                case Snd.Shove: return NeonSounds.Of(0.30f, t => Thump(t, 0f, 240f, 18f) + 0.8f * a.Run(Hiss(), 900f, 1f) * Hit(t, 0f, 36f), 0.1f, 0.2f, 0.9f, 0.8f);
                case Snd.Whiff: return NeonSounds.Of(0.22f, t => a.Run(Hiss(), 1400f - 3600f * t, 2f) * Sin(t / 0.44), 0f, 0f, 0.4f, 0.7f);
                case Snd.Throw: return NeonSounds.Of(0.34f, t => a.Run(Hiss(), 500f + 3800f * t, 2.4f) * Sin(t / 0.68), 0f, 0f, 0.5f, 0.8f);
                case Snd.Splat: return NeonSounds.Of(0.55f, t => { float s = Thump(t, 0f, 230f, 16f) + a.Run(Hiss(), 1900f - 2400f * t, 0.9f, true) * Hit(t, 0f, 13f) * 1.1f; for (int k = 0; k < 7; k++) s += 0.35f * Blub(t, 0.03f + 0.045f * k, 260f + k * 331 % 500, 30f); return s; }, 0.1f, 0.2f, 0.9f, 0.85f);
                case Snd.Milk: return NeonSounds.Of(0.90f, t => { float s = a.Run(Hiss(), 1500f, 0.8f, true) * Clamp(t * 20f) * Exp(-t * 5f) * 0.5f; for (int k = 0; k < 7; k++) s += 0.8f * Blub(t, 0.04f + 0.105f * k, 210f + 22f * k, 17f); return s; }, 0f, 0f, 0.7f, 0.8f);
                case Snd.Drink: // a can, and off they go
                    return NeonSounds.Of(0.85f, t => a.Run(Hiss(), 5200f, 1.2f) * Hit(t, 0f, 20f) + 0.8f * Tones(t, 0f, 1500f, 60f, 1f, 2.4f) + (t > 0.22f ? 0.7f * b.Run(NeonSounds.Saw(t * (90 + 330 * (t - 0.22f))), 1300f, 1.5f, true) * Clamp((t - 0.22f) * 9f) * Clamp((0.85f - t) * 5f) : 0f), 0.1f, 0.2f, 0.75f, 0.95f);
                case Snd.Umbrella: return NeonSounds.Of(0.32f, t => a.Run(Hiss(), 420f + 900f * t, 1f, true) * Clamp(t * 30f) * Exp(-Math.Max(0f, t - 0.08f) * 26f) + 0.6f * Tones(t, 0.10f, 1750f, 50f, 1f, 2.7f), 0f, 0f, 0.8f, 0.9f);
                case Snd.Block: return NeonSounds.Of(0.55f, t => { double w = 1 + 0.12 * Sin(t * 16) * Exp(-t * 7); return Sin(t * 196 * w) * Hit(t, 0f, 8f) + 0.5f * Hiss() * Hit(t, 0f, 80f); }, 0.1f, 0.2f, 0.8f, 0.85f);
                case Snd.Balloons: return NeonSounds.Of(0.75f, t => { float u = t * 3f % 1f; p += (900 + 700 * u + 160 * Sin(t * 41)) * dt; return a.Run(NeonSounds.Saw(p), 2100f, 3f) * Sin(u * 0.5) * 0.7f; }, 0.1f, 0.2f, 0.45f, 0.9f);
                case Snd.Lock: // chirp chirp, clunk
                    return NeonSounds.Of(0.55f, t => (Sin(t * 2350) * (Clamp((0.05f - t) * 400f) + (t > 0.10f ? Clamp((0.15f - t) * 400f) : 0f))) * 0.6f + 1.2f * Thump(t, 0.20f, 150f, 20f) + 0.7f * a.Run(Hiss(), 1300f, 2.5f) * Hit(t, 0.20f, 50f), 0.1f, 0.3f, 0.8f, 0.9f);
                case Snd.Aerial: return NeonSounds.Of(0.70f, t => { p += (120 + 1400 * t * t) * dt; return a.Run(NeonSounds.Saw(p) * (0.6f + 0.4f * (float)rng.NextDouble()), 1900f, 1.4f) * Clamp(t * 6f) * Clamp((0.7f - t) * 14f); }, 0.1f, 0.3f, 0.6f, 0.95f);
                case Snd.Honk: // a goose
                    return NeonSounds.Of(0.34f, t => { float u = t / 0.30f; if (u > 1f) return 0f; p += (u < 0.4f ? 330 + 420 * u : 498 - 210 * (u - 0.4f)) * dt; float v = NeonSounds.Saw(p); return (a.Run(v, 1150f, 5f) + 0.7f * b.Run(v, 2300f, 5f)) * Clamp(u * 14f) * Clamp((1f - u) * 7f); }, 0.1f, 0.2f, 0.7f, 0.95f);
                case Snd.Warn: // the air crackles
                    return NeonSounds.Of(0.95f, t => { bool on = rng.NextDouble() < 0.004 + 0.02 * t; if (on) p = 1; p *= 0.985; return a.Run((float)p * Hiss(), 3600f, 1.2f) * 2f + 0.25f * b.Run(NeonSounds.Saw(t * 100), 700f + 1400f * t, 3f) * Clamp(t * 2f) * Clamp((0.95f - t) * 12f); }, 0f, 0f, 0.55f, 1f);
                case Snd.Bolt: // right there
                    return NeonSounds.Of(2.4f, t => 1.5f * Hiss() * Hit(t, 0f, 34f) + 1.1f * a.Run(Hiss(), 2400f * Exp(-t * 5f) + 140f, 0.8f, true) * Hit(t, 0.01f, 3.4f) + 1.2f * Thump(t, 0f, 110f, 5f) + 0.9f * b.Run(Hiss(), 170f, 0.9f, true) * Clamp((t - 0.15f) * 6f) * Exp(-t * 1.7f), 0.2f, 0.8f, 1f, 1f);
                case Snd.Thunder: // far away: it rolls
                    return NeonSounds.Of(4.2f, t => { float roll = 0f; for (int k = 0; k < 6; k++) { float u = t - 0.15f - 0.52f * k; if (u > 0f) roll += Math.Min(1f, u * 7f) * Exp(-u * 3.2f) * (1f - 0.12f * k); } return a.Run(Hiss(), 150f + 90f * Exp(-t), 0.8f, true) * roll; }, 0.2f, 0.8f, 0.9f, 0.7f);
                case Snd.Falls: // a car, from very high up
                    return NeonSounds.Of(1.6f, t => { p += (1150 - 520 * t) * (1 + 0.012 * Sin(t * 9)) * dt; return (Sin(p) * 0.5f + 0.4f * a.Run(Hiss(), 1500f - 600f * t, 5f)) * Clamp(t * 4f) * Clamp((1.6f - t) * 20f); }, 0.1f, 0.3f, 0.6f, 0.9f);
                case Snd.Boom:
                    return NeonSounds.Of(2.8f, t => { float s = 1.7f * Thump(t, 0f, 92f, 3.6f) + 1.2f * a.Run(Hiss(), 2600f * Exp(-t * 6f) + 120f, 0.7f, true) * Hit(t, 0f, 2.6f) + 0.7f * Hiss() * Hit(t, 0f, 40f); for (int k = 0; k < 9; k++) s += 0.10f * Tones(t, 0.35f + 0.13f * k + 0.05f * (k * 7 % 3), 700f + 430f * (k * 5 % 7), 26f, 1f, 2.7f, 4.1f); return s; }, 0.2f, 0.9f, 1f, 0.95f);
                case Snd.Rattle: return NeonSounds.Of(0.26f, t => Tones(t, 0f, 330f, 48f, 1f, 2.7f, 5.1f) + Tones(t, 0.10f, 300f, 48f, 1f, 2.7f, 5.1f) + 0.6f * a.Run(Hiss(), 1500f, 2f) * (Hit(t, 0f, 60f) + Hit(t, 0.10f, 60f)), 0f, 0f, 0.6f, 0.9f);
                case Snd.Climb: return NeonSounds.Of(0.32f, t => a.Run(Hiss(), 750f, 1f) * Clamp(t * 20f) * Exp(-t * 11f) + 0.6f * Thump(t, 0.06f, 130f, 22f) + 0.25f * Sin(t * (520 + 300 * t)) * Exp(-t * 16f), 0f, 0f, 0.5f, 0.75f);
                case Snd.Tick: return NeonSounds.Of(0.12f, t => Tones(t, 0f, 1050f, 44f, 1f, 2.7f), 0f, 0f, 0.5f, 0.9f);
                case Snd.Home: // the door slams, and brass
                    return NeonSounds.Of(3.0f, t =>
                    {
                        float s = 1.3f * Thump(t, 0f, 120f, 14f) + 0.9f * a.Run(Hiss(), 1000f, 1f) * Hit(t, 0f, 30f);
                        int[] when = { 0, 2, 3, 4 }; int[][] chord = { new[] { 50, 57, 62, 65 }, new[] { 50, 57, 62, 65 }, new[] { 52, 57, 60, 64 }, new[] { 50, 57, 62, 66, 69, 74 } };
                        float brass = 0f;
                        for (int k = 0; k < 4; k++) { float u = t - 0.28f - when[k] * 0.16f, on = k == 3 ? 1.7f : 0.14f; if (u < 0f || u > on) continue; foreach (int note in chord[k]) brass += NeonSounds.Saw(u * NeonSounds.Hz(note) * (1 + 0.003 * Sin(u * 5.5))) * 0.22f * Clamp(u * 40f) * Clamp((on - u) * (k == 3 ? 1.4f : 30f)); }
                        return s + b.Run(brass, 2300f, 0.9f, true) + 0.8f * Thump(t, 0.92f, 82f, 5f) + 0.5f * c.Run(Hiss(), 6000f, 0.8f) * Hit(t, 0.92f, 3f);
                    }, 0.25f, 0.8f, 0.9f, 0.95f);
            }
            return new float[Rate / 10];
        }
    }
}
