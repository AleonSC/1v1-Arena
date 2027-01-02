using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Giants
{
    /// <summary>What Loose Ball can sound like. The first two go on and on.</summary>
    public enum Snd { Crowd, Rain, Kick, Yelp, Roar, Ooh, Heave, Swing, Slam, Stomp, Land, Dash, Ready, Bounce, Whistle, Time, Tick, Cheer, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class GiantsSounds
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
            clips[k] = AudioClip.Create("Giants " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));
        /// <summary>Struck at some moment, and gone again that fast.</summary>
        static float Hit(float t, float at, float fast) => t < at ? 0f : Math.Min(1f, (t - at) * 900f) * Exp(-(t - at) * fast);

        /// <summary>A lot of people at once: each with a voice of their own. pitch: what they do with it, from 1. a, b: the vowel.</summary>
        static Func<float, float> People(int seed, int many, Func<float, float> pitch, float a, float b, float breath)
        {
            var dice = new System.Random(seed);
            var hz = new float[many]; var p = new double[many]; var late = new float[many]; var wobble = new float[many];
            for (int i = 0; i < many; i++) { hz[i] = (dice.NextDouble() < 0.7 ? 118f : 205f) * (float)Math.Pow(2, (dice.NextDouble() - 0.5) * 0.9); late[i] = 0.10f * (float)dice.NextDouble(); wobble[i] = 3.5f + 3f * (float)dice.NextDouble(); }
            NeonSounds.Ringing one = new NeonSounds.Ringing(Rate), two = new NeonSounds.Ringing(Rate), three = new NeonSounds.Ringing(Rate);
            return t =>
            {
                float s = 0f;
                for (int i = 0; i < many; i++)
                {
                    float u = Math.Max(0f, t - late[i]);
                    p[i] += hz[i] * pitch(u) * (1f + 0.018f * Sin(u * wobble[i] + i * 0.37)) / Rate;
                    s += NeonSounds.Saw(p[i]) * Clamp((t - late[i]) * 14f);
                }
                s = s / many * 2.4f + ((float)dice.NextDouble() * 2f - 1f) * breath;
                return one.Run(s, a, 3.2f) + 0.6f * two.Run(s, b, 4f) + 0.14f * three.Run(s, 2700f, 3f);
            };
        }

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/GiantsPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 71 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            // Something big comes down on wet ground
            float Thump(float t, float at, float hz, float fast)
            {
                if (t < at) return 0f;
                double p = (t - at) * hz * (1f + 0.9f * Exp(-(t - at) * 32f));
                return (Sin(p) + 0.55f * Sin(p * 2) + 0.25f * Sin(p * 3)) * 0.7f * Hit(t, at, fast); // small speakers only hear the upper two
            }
            switch (what)
            {
                case Snd.Crowd: // far off, never quite the same
                {
                    var low = People(1, 26, u => 1f + 0.05f * Sin(u * 0.31), 560f, 1050f, 0.55f); var high = People(2, 14, u => 1.1f + 0.10f * Sin(u * 0.23 + 0.4), 700f, 1250f, 0.4f);
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(7.5f, t => low(t) * (0.8f + 0.2f * Sin(t * 0.43)) + high(t) * (0.45f + 0.35f * Sin(t * 0.29 + 0.2)) + 0.5f * a.Run(Hiss(), 480f, 0.7f, true), 0f, 0f, 1f, 0.35f), Rate * 7), 0.6f);
                }
                case Snd.Rain:
                {
                    float drop = 0f, tone = 0f;
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(5.5f, t => { if (rng.NextDouble() < 0.0016) { drop = 0.25f + 0.75f * (float)rng.NextDouble(); tone = 2200f + 2600f * (float)rng.NextDouble(); } drop *= 0.9925f; return 0.55f * a.Run(Hiss(), 3800f, 0.6f) + 0.22f * b.Run(Hiss(), 900f, 0.7f) + c.Run(Hiss() * drop, tone, 5f) * 1.6f; }, 0f, 0f, 1f, 0.9f), Rate * 5), 0.5f);
                }
                case Snd.Kick: // leather, and then the air in it
                    return NeonSounds.Of(0.9f, t => 1.2f * Thump(t, 0f, 74f, 11f) + 1.1f * a.Run(Hiss(), 1500f, 0.9f) * Hit(t, 0f, 70f) + 0.7f * Sin(t * (210f + 70f * Exp(-t * 18f)) + 0.5f * Sin(t * 31f)) * Hit(t, 0.008f, 9f) + 0.35f * Sin(t * 437f + 0.8f * Sin(t * 27f)) * Hit(t, 0.01f, 12f), 0.12f, 0.5f, 0.98f, 0.8f);
                case Snd.Yelp: // whoever is inside
                {
                    double p = 0;
                    return NeonSounds.Of(0.55f, t => { p += (430f + 620f * Sin(Clamp(t / 0.42f) * 0.5) + 26f * Sin(t * 19f)) / Rate; float s = NeonSounds.Saw(p); return (a.Run(s, 900f + 500f * Clamp(t * 6f), 4f) + 0.5f * b.Run(s, 2500f, 4f)) * Clamp(t * 40f) * Clamp((0.50f - t) * 7f); }, 0.12f, 0.4f, 0.55f, 0.85f);
                }
                case Snd.Roar:
                {
                    var all = People(3, 40, u => 0.95f + 0.75f * Clamp(u * 3.2f) - 0.35f * Clamp((u - 0.7f) * 0.7f), 760f, 1250f, 0.9f);
                    return NeonSounds.Of(2.8f, t => all(t) * Clamp(t * 7f) * Exp(-Math.Max(0f, t - 0.5f) * 1.5f), 0.18f, 0.8f, 0.85f, 0.6f);
                }
                case Snd.Ooh:
                {
                    var all = People(4, 34, u => 1.45f - 0.62f * Clamp(u * 1.1f), 380f, 780f, 0.35f);
                    return NeonSounds.Of(1.7f, t => all(t) * Clamp(t * 6f) * Clamp((1.7f - t) * 1.3f), 0.16f, 0.7f, 0.75f, 0.45f);
                }
                case Snd.Heave: // he breathes in, and the ground gives
                    return NeonSounds.Of(0.6f, t => a.Run(Hiss(), 420f + 900f * t, 1.8f) * Clamp(t * 4f) * Clamp((0.6f - t) * 6f) + 0.5f * b.Run(Hiss(), 2300f, 1.4f) * t * Clamp((0.6f - t) * 6f) + 0.6f * Thump(t, 0f, 62f, 14f), 0.06f, 0.3f, 0.6f, 0.6f);
                case Snd.Swing: // a leg as long as a bus
                    return NeonSounds.Of(0.5f, t => { float u = t / 0.34f, k = Exp(-(u - 0.7f) * (u - 0.7f) * 11f); return (a.Run(Hiss(), 260f + 950f * k, 2.1f) + 0.4f * b.Run(Hiss(), 1500f + 1700f * k, 1.6f)) * k + 0.4f * Sin(t * (60f + 45f * k)) * k; }, 0.05f, 0.25f, 0.8f, 0.7f);
                case Snd.Slam: // down he goes, and slides
                    return NeonSounds.Of(1.0f, t => 1.2f * Thump(t, 0f, 58f, 9f) + 0.5f * Thump(t, 0.09f, 82f, 14f) + a.Run(Hiss(), 900f - 500f * t, 0.9f) * Hit(t, 0.03f, 5f) * 0.9f + 0.4f * b.Run(Hiss(), 2700f, 1f) * Hit(t, 0.05f, 9f), 0.1f, 0.4f, 0.95f, 0.65f);
                case Snd.Stomp: return NeonSounds.Of(0.4f, t => Thump(t, 0f, 56f, 15f) + 0.35f * a.Run(Hiss(), 700f, 1f) * Hit(t, 0f, 24f) + 0.18f * b.Run(Hiss(), 2400f, 2f) * Hit(t, 0.02f, 22f), 0.05f, 0.25f, 0.75f, 0.5f);
                case Snd.Land: return NeonSounds.Of(1.1f, t => 1.3f * Thump(t, 0f, 46f, 6.5f) + 0.6f * Thump(t, 0.03f, 88f, 12f) + 0.7f * a.Run(Hiss(), 600f, 0.8f) * Hit(t, 0f, 10f), 0.14f, 0.6f, 0.95f, 0.55f);
                case Snd.Dash: // it squeezes itself together, and off it is
                { double p = 0; return NeonSounds.Of(0.42f, t => { p += (240f + 1500f * t) / Rate; return 0.7f * Sin(p) * Clamp(t * 80f) * Exp(-t * 11f) + a.Run(Hiss(), 900f + 3800f * t, 1.6f) * Clamp(t * 40f) * Exp(-t * 9f) + 0.5f * Thump(t, 0f, 120f, 26f); }, 0.05f, 0.2f, 0.6f, 0.85f); }
                case Snd.Ready: return NeonSounds.Of(0.22f, t => Sin(t * 1180f) * Hit(t, 0f, 26f) + 0.7f * Sin(t * 1770f) * Hit(t, 0.05f, 24f), 0.05f, 0.2f, 0.3f, 0.9f);
                case Snd.Bounce: return NeonSounds.Of(0.4f, t => Sin(t * (170f + 120f * Exp(-t * 26f))) * Hit(t, 0f, 15f) + 0.6f * a.Run(Hiss(), 1100f, 1f) * Hit(t, 0f, 45f) + 0.3f * Sin(t * 233f * 1.51f) * Hit(t, 0f, 18f), 0.08f, 0.3f, 0.65f, 0.8f);
                case Snd.Whistle: case Snd.Time: // with a pea in it
                {
                    bool end = what == Snd.Time; double p = 0; float[] from = end ? new[] { 0f, 0.34f, 0.68f } : new[] { 0f }, to = end ? new[] { 0.24f, 0.58f, 1.5f } : new[] { 0.42f };
                    return NeonSounds.Of(end ? 1.6f : 0.5f, t =>
                    {
                        float on = 0f; for (int i = 0; i < from.Length; i++) on += Clamp((t - from[i]) * 70f) * Clamp((to[i] - t) * 45f);
                        float pea = Sin(t * 34f); p += (2250f + 95f * pea) / Rate;
                        return (Sin(p) + 0.35f * Sin(p * 2.01) + 0.22f * a.Run(Hiss(), 2700f, 3f)) * on * (0.72f + 0.28f * pea);
                    }, 0.14f, 0.7f, 0.5f, 0.95f);
                }
                case Snd.Tick: return NeonSounds.Of(0.2f, t => Thump(t, 0f, 150f, 30f) + 0.35f * Sin(t * 920f) * Hit(t, 0f, 45f), 0.06f, 0.2f, 0.6f, 0.8f);
                case Snd.Cheer:
                {
                    var all = People(5, 46, u => 1.5f + 0.18f * Sin(u * 0.9), 820f, 1350f, 1.0f); float clap = 0f;
                    return NeonSounds.Of(4.6f, t => { if (rng.NextDouble() < 0.0035) clap = 1f; clap *= 0.985f; return all(t) * Clamp(t * 4f) * Clamp((4.6f - t) * 0.45f) + 0.9f * a.Run(Hiss() * clap, 1700f, 1.2f) * Clamp(t * 2f) * Clamp((4.6f - t) * 0.6f); }, 0.18f, 0.9f, 0.85f, 0.65f);
                }
            }
            return new float[Rate / 10];
        }
    }
}
