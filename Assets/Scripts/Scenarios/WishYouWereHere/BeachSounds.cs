using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Beach
{
    /// <summary>What Wish You Were Here can sound like. The first three go on and on.</summary>
    public enum Snd { Surf, Fill, Pour, Step, Wade, Take, Put, Full, Done, Splash, Whack, Whiff, Squawk, Suspect, Snore, No, Brim, Hurry, Tick, Home, Gull, Pop, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class BeachSounds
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
            clips[k] = AudioClip.Create("Beach " + n, v.Length, 1, Rate, false);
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

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/BeachPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            // A bubble: a tone that rises as it shrinks
            float Blub(float t, float at, float hz, float fast) => t < at ? 0f : Sin((t - at) * hz * (1f + (t - at) * 5f)) * Hit(t, at, fast);
            // Water that runs into something: bubbles all the time, at random, and some hiss
            float[] Runs(float seconds, float low, float high, int often, float hiss)
            {
                int n = (int)(Rate * seconds); var o = new float[n]; var dice = new System.Random(often);
                for (int k = 0; k < seconds * often; k++)
                {
                    int at = dice.Next(n); float hz = low + (float)Math.Pow(dice.NextDouble(), 1.6) * (high - low), loud = 0.3f + 0.7f * (float)dice.NextDouble();
                    for (int i = 0; i < Rate * 0.07f; i++) { float t = i * dt; o[(at + i) % n] += Blub(t, 0f, hz, 46f) * loud; }
                }
                for (int i = 0; i < n; i++) o[i] += hiss * a.Run(Hiss(), 2600f, 0.8f);
                return NeonSounds.Level(o, 0.6f);
            }
            switch (what)
            {
                case Snd.Surf: // one wave after the other
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(13f, t =>
                    {
                        float s = a.Run(Hiss(), 320f, 0.7f, true) * 0.16f;
                        for (int k = 0; k < 2; k++) { float u = (t / 6f + k * 0.5f) % 1f, swell = u < 0.35f ? u / 0.35f : Exp(-(u - 0.35f) * 5.5f); s += (k == 0 ? b : c).Run(Hiss(), 500f + 1700f * swell, 0.7f, true) * swell * swell * 0.5f; }
                        return s;
                    }, 0f, 0f, 1f, 1f), Rate * 12), 0.5f);
                case Snd.Fill: return Runs(1.6f, 240f, 900f, 34, 0.05f);
                case Snd.Pour: return Runs(1.4f, 420f, 1900f, 95, 0.32f);
                case Snd.Step: return NeonSounds.Of(0.11f, t => a.Run(Hiss(), 700f - 2500f * t, 1.2f) * Hit(t, 0f, 42f), 0f, 0f, 0.5f, 0.6f);
                case Snd.Wade: return NeonSounds.Of(0.30f, t => (a.Run(Hiss(), 1500f - 2600f * t, 1.1f) * Clamp(t * 40f) + 0.8f * Blub(t, 0.05f, 330f, 26f) + 0.5f * Blub(t, 0.12f, 470f, 30f)) * Exp(-t * 13f), 0f, 0f, 0.5f, 0.8f);
                case Snd.Take: return NeonSounds.Of(0.26f, t => 0.7f * Tones(t, 0.01f, 620f, 24f, 1f, 2.32f, 3.9f) + a.Run(Hiss(), 1600f, 3f) * Hit(t, 0f, 50f), 0.1f, 0.2f, 0.6f, 0.9f);
                case Snd.Put: return NeonSounds.Of(0.24f, t => Sin(t * (170 - 260 * t)) * Hit(t, 0f, 26f) + 0.5f * a.Run(Hiss(), 800f, 1.3f) * Hit(t, 0f, 34f), 0f, 0f, 0.6f, 0.7f);
                case Snd.Full: return NeonSounds.Of(0.40f, t => Blub(t, 0f, 520f, 14f) + 0.7f * Tones(t, 0.09f, 1318f, 12f, 1f, 2f), 0.1f, 0.3f, 0.55f, 0.9f);
                case Snd.Done: // two notes on a marimba
                    return NeonSounds.Of(0.75f, t => Tones(t, 0f, 784f, 9f, 1f, 3.9f) + Tones(t, 0.11f, 1175f, 7f, 1f, 3.9f), 0.15f, 0.4f, 0.65f, 0.9f);
                case Snd.Splash: return NeonSounds.Of(0.85f, t => { float s = a.Run(Hiss(), 2300f - 1900f * t, 0.8f, true) * Clamp(t * 60f) * Exp(-t * 6f) * 1.2f; for (int k = 0; k < 9; k++) s += 0.5f * Blub(t, 0.08f + 0.06f * k, 300f + (k * 397) % 800, 24f); return s; }, 0.1f, 0.3f, 0.95f, 0.8f);
                case Snd.Whack: // wood on something that didn't expect it
                    return NeonSounds.Of(0.34f, t => Tones(t, 0f, 410f, 28f, 1f, 2.6f, 4.8f) + 0.9f * Hiss() * Hit(t, 0f, 90f) + 0.8f * Sin(t * (150 - 160 * t)) * Hit(t, 0f, 24f), 0.1f, 0.3f, 0.95f, 0.9f);
                case Snd.Whiff: return NeonSounds.Of(0.24f, t => a.Run(Hiss(), 1300f - 3200f * t, 2f) * Sin(t / 0.48), 0f, 0f, 0.4f, 0.7f);
                case Snd.Squawk: // the lifeguard, twice
                    return NeonSounds.Of(0.80f, t => { float u = t < 0.36f ? t / 0.30f : (t - 0.36f) / 0.40f; if (u > 1f || u < 0f) u = 1f; p += (620 + 260 * Sin(u * 0.5) - 180 * u) * (1 + 0.05 * Sin(t * 74)) * dt; return (a.Run(NeonSounds.Saw(p) + 0.25f * Hiss(), 1300f, 2.2f) + 0.6f * b.Run(NeonSounds.Saw(p), 2700f, 4f)) * Sin(u * 0.5); }, 0.2f, 0.5f, 0.85f, 0.9f);
                case Snd.Suspect: return NeonSounds.Of(0.22f, t => { p += (480 + 900 * t) * dt; return a.Run(NeonSounds.Saw(p), 1200f, 2.5f) * Sin(t / 0.44); }, 0.1f, 0.2f, 0.5f, 0.9f);
                case Snd.Snore: return NeonSounds.Of(1.9f, t => t < 0.85f ? a.Run(NeonSounds.Saw(t * (74 + 16 * t)) * (0.4f + 0.6f * Math.Abs(Sin(t * 12))), 520f + 200f * t, 3f) * Sin(t / 1.7) : 0.4f * b.Run(Hiss(), 1900f - 500f * (t - 0.85f), 4f) * Sin((t - 0.85) / 2.1), 0f, 0f, 0.4f, 0.6f);
                case Snd.No: return NeonSounds.Of(0.14f, t => Tones(t, 0f, 220f, 30f, 1f, 2.7f), 0f, 0f, 0.4f, 0.7f);
                case Snd.Brim: // up the scale, and a splash
                    return NeonSounds.Of(1.5f, t => { float s = 0f; int[] run = { 67, 71, 74, 79, 83, 86 }; for (int k = 0; k < run.Length; k++) s += 0.6f * Tones(t, k * 0.09f, NeonSounds.Hz(run[k]), 6f, 1f, 3.9f); return s + 0.5f * a.Run(Hiss(), 1900f, 0.8f, true) * Clamp((t - 0.5f) * 20f) * Exp(-Math.Max(0f, t - 0.5f) * 5f); }, 0.25f, 0.8f, 0.85f, 0.85f);
                case Snd.Hurry: // a ship's horn, far out
                    return NeonSounds.Of(1.5f, t => { bool on = t < 0.45f || t > 0.62f; return a.Run(NeonSounds.Saw(t * 185) + NeonSounds.Saw(t * 233) * 0.8f + NeonSounds.Saw(t * 277) * 0.5f, 760f, 1.1f, true) * (on ? 1f : 0f) * Clamp(t * 14f) * Clamp((1.5f - t) * 5f); }, 0.4f, 1.2f, 0.6f, 0.6f);
                case Snd.Tick: return NeonSounds.Of(0.12f, t => Tones(t, 0f, 990f, 44f, 1f, 3.9f), 0f, 0f, 0.5f, 0.9f);
                case Snd.Home: // the band's last word
                    return NeonSounds.Of(2.4f, t => { float s = 0f; int[] run = { 67, 69, 71, 74, 71, 74, 79 }; for (int k = 0; k < run.Length; k++) s += 0.55f * Tones(t, k * 0.13f, NeonSounds.Hz(run[k]), 7f, 1f, 3.9f); foreach (int note in new[] { 43, 55, 59, 62, 67, 71 }) s += 0.35f * Tones(t, 1.02f + (note - 43) * 0.0018f, NeonSounds.Hz(note), 2.6f, 1f, 2f, 3f); return s; }, 0.25f, 0.9f, 0.9f, 0.8f);
                case Snd.Gull: return NeonSounds.Of(1.3f, t => { float s = 0f; for (int k = 0; k < 3; k++) { float u = (t - k * 0.42f) / 0.34f; if (u < 0f || u > 1f) continue; p += (1500 + 500 * Sin(u * 0.4) - 520 * u) * dt; s += (Sin(p) + 0.4f * Sin(p * 2) + 0.12f * Hiss()) * Sin(u * 0.5); } return s; }, 0.4f, 1.3f, 0.35f, 0.7f);
                case Snd.Pop: // through the tin, and what's in it finds the way out
                    return NeonSounds.Of(0.55f, t => 0.8f * Tones(t, 0f, 870f, 26f, 1f, 2.76f, 5.4f) + Hiss() * Hit(t, 0f, 110f) + 0.45f * a.Run(Hiss(), 3400f - 2600f * t, 2.4f) * Clamp(t * 30f) * Exp(-t * 7f) + 0.5f * Blub(t, 0.16f, 620f, 30f) + 0.4f * Blub(t, 0.27f, 780f, 34f), 0.1f, 0.25f, 0.8f, 0.9f);
            }
            return new float[Rate / 10];
        }
    }
}
