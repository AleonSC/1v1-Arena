using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Splash
{
    /// <summary>What Splash Page can sound like.</summary>
    public enum Noise { Swish, Sweep, Dash, Jump, Step, Fall, Jab, Blow, Slam, Huge, Block, Sharp, Crash, Gone, There, Gather, Panels, Beam, Short, Out, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played, with the tools of Ricochet (NeonSounds.cs): big and dry in front, with a boom behind.</summary>
    public static class SplashSounds
    {
        const int Rate = 32000; // as in NeonSounds
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];

        public static void Prepare()
        {
            if (work != null) return;
            work = new Task<float[]>[(int)Noise.Count];
            for (int k = 0; k < work.Length; k++) { var n = (Noise)k; work[k] = Task.Run(() => Make(n)); }
        }

        /// <summary>The clip, or null as long as it isn't ready.</summary>
        public static AudioClip Get(Noise n)
        {
            int k = (int)n;
            if (clips[k] != null) return clips[k];
            if (work == null || !work[k].IsCompleted || work[k].IsFaulted) return null;
            var v = work[k].Result;
            clips[k] = AudioClip.Create("Splash Page " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Bow(float u) => u <= 0f || u >= 1f ? 0f : (float)Math.Sin(Math.PI * u);
        static float Hard(float v) => (float)Math.Tanh(v);

        /// <summary>Something quicker than the air. at: when it is loudest.</summary>
        static float[] Air(System.Random dice, float seconds, float at, float low, float high, float body, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f, u = t < at ? t / at : Exp(-(t - at) * 3.2 / (seconds - at));
                return (a.Run(v, low + (high - low) * u, 1.8f) + b.Run(v, (low + (high - low) * u) * 0.42f, 1.3f) * body) * u * u;
            }, 0.15f, 0.35f, loud, 0.75f);
        }

        /// <summary>A blow as it is drawn: a crack that is over at once, a fist, and a drum under it that sinks.</summary>
        static float[] Blow(System.Random dice, float seconds, float deep, float falls, float crack, float hz, float gravel, float room, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0;
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f;
                p += (deep + deep * 4.2 * Exp(-t * 42)) / Rate;
                float skin = Hard(a.Run(v, hz, 0.8f) * 3f) * Exp(-t * 58) * crack + b.Run(v, 4300, 1f) * Exp(-t * 130) * crack;
                return Hard(Sin(p) * 2.6f) * Exp(-t * falls) + skin + c.Run(v, 340, 0.9f, true) * Exp(-t * falls * 0.8) * gravel * (0.6f + 0.4f * Sin(23 * t));
            }, room, 0.5f + seconds * 0.6f, loud, 0.85f);
        }

        public static float[] Make(Noise what)
        {
            var dice = new System.Random((int)what * 53 + 21);
            float Hiss() => (float)dice.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            switch (what)
            {
                case Noise.Swish: return Air(dice, 0.20f, 0.05f, 700, 3200, 0.3f, 0.5f);
                case Noise.Sweep: return Air(dice, 0.46f, 0.13f, 260, 1900, 0.9f, 0.85f);
                case Noise.Dash: return Air(dice, 0.34f, 0.06f, 420, 2500, 0.7f, 0.65f);
                case Noise.Jump: return Air(dice, 0.30f, 0.09f, 300, 1100, 0.6f, 0.4f);
                case Noise.Step: return Blow(dice, 0.22f, 85, 30, 0.35f, 700, 0.5f, 0.1f, 0.5f);
                case Noise.Fall: return Blow(dice, 0.55f, 58, 12, 0.5f, 520, 1.5f, 0.2f, 0.85f);
                case Noise.Jab: return Blow(dice, 0.20f, 128, 34, 1.7f, 1700, 0.4f, 0.12f, 0.75f);
                case Noise.Blow: return Blow(dice, 0.50f, 72, 12, 2.1f, 1250, 1.1f, 0.25f, 0.95f);
                case Noise.Slam: return Blow(dice, 0.85f, 52, 7.5f, 2.2f, 900, 2.0f, 0.35f, 1f);
                case Noise.Huge: // it goes through them, and on for miles
                    return NeonSounds.Of(2.2f, t =>
                    {
                        float v = Hiss();
                        p += (36 + 230 * Exp(-t * 17)) * dt;
                        return Hard(Sin(p) * 3.4f) * Exp(-t * 2.6) * 1.2f + Hard(a.Run(v, 1500 * Exp(-t * 4) + 180, 0.8f) * 4f) * Exp(-t * 4.4) * 0.9f + b.Run(v, 5200, 1f) * Exp(-t * 60) * 1.6f + c.Run(v, 150, 0.8f, true) * Exp(-t * 1.9) * 1.6f * (0.7f + 0.3f * Sin(9 * t));
                    }, 0.4f, 1.8f, 1f);
                case Noise.Block: // forearms
                    return NeonSounds.Of(0.24f, t =>
                    {
                        p += (165 + 210 * Exp(-t * 60)) * dt;
                        return Hard(Sin(p) * 1.8f) * Exp(-t * 26) + (Sin(530 * t) + 0.6f * Sin(887 * t)) * Exp(-t * 55) * 0.5f + a.Run(Hiss(), 1300, 1.1f) * Exp(-t * 70);
                    }, 0.15f, 0.3f, 0.7f);
                case Noise.Sharp: // steel on steel: just in time
                    return NeonSounds.Of(1.5f, t =>
                    {
                        float ring = Sin(2093 * t) * Exp(-t * 4) + 0.8f * Sin(3322 * t + 0.1) * Exp(-t * 5.5) + 0.6f * Sin(4699 * t) * Exp(-t * 8) + 0.4f * Sin(7040 * t) * Exp(-t * 13) + 0.5f * Sin(2101 * t) * Exp(-t * 4);
                        p += (90 + 260 * Exp(-t * 40)) * dt;
                        return ring * 0.4f * Math.Min(1f, 3f * (1.5f - t)) + Sin(p) * Exp(-t * 16) * 0.8f + a.Run(Hiss(), 6000, 1.1f) * Exp(-t * 90);
                    }, 0.35f, 1.1f, 0.85f, 0.95f);
                case Noise.Crash: // a guard in pieces
                    return NeonSounds.Of(1.0f, t =>
                    {
                        float v = Hiss(), bits = 0f;
                        for (int i = 0; i < 18; i++) { float u = t - 0.5f * ((i * 41) % 53) / 53f * ((i * 41) % 53) / 53f; if (u > 0 && u < 0.12f) bits += Sin((1700 + (i * 389) % 4100) * u) * Exp(-u * 42); }
                        p += (60 + 200 * Exp(-t * 30)) * dt;
                        return Hard(Sin(p) * 2.4f) * Exp(-t * 9) + bits * 0.32f + a.Run(v, 2600, 0.9f) * Exp(-t * 16) * 1.2f;
                    }, 0.3f, 0.8f, 0.95f, 0.95f);
                case Noise.Gone: // sucked out of the picture
                    return NeonSounds.Of(0.32f, t =>
                    {
                        float u = t / 0.32f; p += (300 + 2600 * u * u) * dt;
                        return (a.Run(Hiss(), 500 + 5200 * u * u, 2.4f) + 0.35f * Sin(p)) * u * u * Math.Min(1f, (0.32f - t) * 80);
                    }, 0.2f, 0.4f, 0.6f, 0.95f);
                case Noise.There:
                    return NeonSounds.Of(0.26f, t => { p += (240 + 1500 * Exp(-t * 24)) * dt; return Sin(p) * Exp(-t * 20) * 0.6f + a.Run(Hiss(), 3800 * Exp(-t * 12) + 400, 1.6f) * Exp(-t * 18); }, 0.2f, 0.4f, 0.65f);
                case Noise.Gather: // ゴゴゴ
                    return NeonSounds.Of(1.1f, t =>
                    {
                        float u = t / 1.1f, up = Math.Min(1f, t * 6) * Math.Min(1f, (1.1f - t) * 5);
                        p += (38 + 26 * u) * dt; q += (11 + 5 * u) * dt;
                        return (Hard(Sin(p) * 3f) * (0.55f + 0.45f * Sin(q)) + a.Run(Hiss(), 180 + 420 * u, 1.4f, true) * (0.6f + 0.4f * Sin(q)) * 0.9f + b.Run(Hiss(), 900 + 3600 * u * u, 3f) * u * u * 0.5f) * up;
                    }, 0.25f, 0.6f, 0.8f);
                case Noise.Panels: // three panels slapped down, and then a breath: 66 steps, as long as they stand there
                    return NeonSounds.Of(1.08f, t =>
                    {
                        float v = Hiss(), o = 0f;
                        for (int i = 0; i < 3; i++)
                        {
                            float u = t - i * 0.225f; if (u < 0f) continue;
                            float f = 118 - 22 * i;
                            o += Hard(Sin(f * u + f * 3.1 / 34 * (1 - Exp(-u * 34))) * 2.6f) * Exp(-u * 11) * (0.8f + 0.2f * i) + v * Exp(-u * 95) * 0.8f;
                        }
                        float late = Math.Max(0f, (t - 0.62f) / 0.46f);
                        return o + a.Run(v, 300 + 5200 * late * late, 2f) * late * late * 1.1f * Math.Min(1f, (1.08f - t) * 60);
                    }, 0.15f, 0.25f, 0.9f, 0.9f);
                case Noise.Beam:
                    return NeonSounds.Of(1.5f, t =>
                    {
                        float v = Hiss();
                        p += (52 + 420 * Exp(-t * 8)) * dt; q += (780 * Exp(-t * 3.2) + 70) * dt;
                        return Hard(Sin(p) * 3f) * Exp(-t * 3.4) + Hard(a.Run(v, 3000 * Exp(-t * 2.4) + 260, 1f) * 3f) * Math.Min(1f, t * 200) * Exp(-t * 3) + NeonSounds.Saw(q) * Exp(-t * 5) * 0.35f;
                    }, 0.3f, 1.2f, 0.95f);
                case Noise.Short: return NeonSounds.Of(0.16f, t => (Math.Sign(Sin(196 * t)) * 0.5f + Sin(98 * t)) * Exp(-t * 26), 0.05f, 0.1f, 0.4f, 0.4f);
                default: // Out: the last one. A gong, and everything holds its breath
                    return NeonSounds.Of(3.0f, t =>
                    {
                        p += (40 + 150 * Exp(-t * 13)) * dt;
                        float ring = 0f; double[] parts = { 1, 1.005, 2.02, 2.76, 3.9, 5.43 };
                        for (int i = 0; i < parts.Length; i++) ring += Sin(146.8 * parts[i] * t) * Exp(-t * (0.9 + 0.8 * i)) / (1 + 0.5f * i);
                        return Hard(Sin(p) * 2.6f) * Exp(-t * 3.2) + ring * 0.42f * (1 - Exp(-t * 9)) * Math.Min(1f, 3f - t) + a.Run(Hiss(), 2400, 0.8f) * Exp(-t * 11) * 0.9f;
                    }, 0.4f, 1.8f, 1f);
            }
        }
    }
}
