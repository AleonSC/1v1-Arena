using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Robed
{
    /// <summary>What Dress Code can sound like.</summary>
    public enum Noise { Swish, Sweep, Duck, Last, Dash, Jab, Blow, Final, Block, Parry, Crash, Fall, Rise, Wave, Focus, Edge, Pick, Form, Won, Count }

    /// <summary>All its sounds, worked out from nothing on another thread the first time it is played, with the tools of Ricochet (NeonSounds.cs): fists in a digital room. A dodge is soft, and one at the last moment rings.</summary>
    public static class DressSounds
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
            clips[k] = AudioClip.Create("Dress Code " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static float Hard(float v) => (float)Math.Tanh(v);

        /// <summary>Something quicker than the air. at: when it is loudest.</summary>
        static float[] Air(System.Random dice, float seconds, float at, float low, float high, float body, float room, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f, u = t < at ? t / at : Exp(-(t - at) * 3.6 / (seconds - at));
                return (a.Run(v, low + (high - low) * u, 1.5f) + b.Run(v, (low + (high - low) * u) * 0.45f, 1.3f) * body) * u * u * Math.Min(1f, (seconds - t) * 40);
            }, room, 0.4f, loud, 0.8f);
        }

        /// <summary>A fist: skin that is over at once, and a weight under it that sinks.</summary>
        static float[] Blow(System.Random dice, float seconds, float deep, float falls, float crack, float hz, float room, float loud)
        {
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            return NeonSounds.Of(seconds, t =>
            {
                float v = (float)dice.NextDouble() * 2f - 1f;
                p += (deep + deep * 3.6 * Exp(-t * 34)) / Rate; q += (220 + 660 * Exp(-t * 60)) / Rate;
                return Hard(Sin(p) * 2.2f) * Exp(-t * falls) + Hard(a.Run(v, hz, 0.8f, true) * 2.6f) * Exp(-t * 44) * crack + b.Run(v, 3600, 1f) * Exp(-t * 120) * crack * 0.8f + Sin(q) * Exp(-t * 70) * 0.25f;
            }, room, 0.4f + seconds * 0.6f, loud, 0.85f);
        }

        public static float[] Make(Noise what)
        {
            var dice = new System.Random((int)what * 61 + 7);
            float Hiss() => (float)dice.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const double dt = 1.0 / Rate;
            switch (what)
            {
                case Noise.Swish: return Air(dice, 0.18f, 0.045f, 800, 2600, 0.3f, 0.12f, 0.45f);
                case Noise.Sweep: return Air(dice, 0.36f, 0.1f, 420, 1700, 0.8f, 0.18f, 0.7f);
                case Noise.Duck: return Air(dice, 0.4f, 0.05f, 480, 2700, 0.6f, 0.25f, 0.6f);
                case Noise.Dash: return Air(dice, 0.26f, 0.05f, 600, 1800, 0.8f, 0.18f, 0.55f);
                case Noise.Last: // the air rings
                    return NeonSounds.Of(0.95f, t =>
                    {
                        p += (620 + 620 * Math.Min(1.0, t * 5)) * dt; q += (930 + 930 * Math.Min(1.0, t * 3)) * dt;
                        return (Sin(p) * Exp(-t * 7) * 0.6f + Sin(q) * Exp(-t * 5) * 0.4f) * Math.Min(1f, t * 90) + a.Run(Hiss(), 2600 * Exp(-t * 6) + 400, 2f) * Exp(-t * 9) * 0.5f;
                    }, 0.45f, 1f, 0.6f);
                case Noise.Jab: return Blow(dice, 0.2f, 92, 26, 1.5f, 2600, 0.14f, 0.75f);
                case Noise.Blow: return Blow(dice, 0.42f, 62, 13, 1.9f, 2000, 0.24f, 0.95f);
                case Noise.Final: return Blow(dice, 1.1f, 42, 4.6f, 2.1f, 1500, 0.4f, 1f);
                case Noise.Block: // forearms
                    return NeonSounds.Of(0.22f, t =>
                    {
                        p += (130 + 200 * Exp(-t * 50)) * dt;
                        return Hard(Sin(p) * 1.7f) * Exp(-t * 28) + (Sin(610 * t) + 0.5f * Sin(1013 * t)) * Exp(-t * 60) * 0.4f + a.Run(Hiss(), 1500, 1.4f) * Exp(-t * 60);
                    }, 0.15f, 0.3f, 0.65f);
                case Noise.Parry: // glass on glass
                    return NeonSounds.Of(1.3f, t =>
                    {
                        float ring = 0f;
                        for (int i = 0; i < 5; i++) ring += Sin((1320 + new[] { 0, 660, 1650, 2380, 3080 }[i]) * t + i * 0.13) * Exp(-t * (4.2 + 1.7 * i)) * new[] { 0.5f, 0.4f, 0.3f, 0.2f, 0.16f }[i];
                        p += (70 + 190 * Exp(-t * 38)) * dt;
                        return ring * Math.Min(1f, (1.3f - t) * 4) + Sin(p) * Exp(-t * 18) * 0.8f + a.Run(Hiss(), 6000, 1f) * Exp(-t * 80) * 0.8f;
                    }, 0.4f, 1.1f, 0.8f, 0.95f);
                case Noise.Crash: // a posture in pieces
                    return NeonSounds.Of(1.1f, t =>
                    {
                        float bits = 0f;
                        for (int i = 0; i < 16; i++) { double u = t - 0.42 * ((i * 41) % 53) / 53; if (u > 0 && u < 0.2) bits += Sin((1400 + (i * 397) % 3300) * u) * Exp(-u * 26); }
                        p += (36 + 95 * Exp(-t * 9)) * dt;
                        return Hard(Sin(p) * 2.2f) * Exp(-t * 5) + bits * 0.3f + a.Run(Hiss(), 2600 + 3600 * t, 1f) * Exp(-t * 8) * 0.7f;
                    }, 0.35f, 0.9f, 0.95f, 0.95f);
                case Noise.Fall: // coming apart into cubes
                    return NeonSounds.Of(1.3f, t =>
                    {
                        float o = 0f;
                        for (int i = 0; i < 18; i++) { double u = t - i * 0.055; if (u > 0 && u < 0.06) o += (Sin((1250 - i * 55 + (i * 71) % 190) * u) > 0f ? 1f : -1f) * Exp(-u * 60); }
                        p += (55 + 60 * Exp(-t * 14)) * dt;
                        return o * 0.22f * Exp(-t * 1.2) + Hard(Sin(p) * 2f) * Exp(-t * 9) + a.Run(Hiss(), 900, 0.9f, true) * Exp(-t * 16) * 0.8f;
                    }, 0.35f, 0.9f, 0.8f, 0.75f);
                case Noise.Rise:
                    return NeonSounds.Of(1.25f, t =>
                    {
                        float u = t / 1.25f;
                        p += (55 + 175 * u * u) * dt; q += (82.4 + 262 * u * u) * dt;
                        return (NeonSounds.Saw(p) * 0.5f + NeonSounds.Saw(q) * 0.35f + a.Run(Hiss(), 400 + 4200 * u * u, 3f) * 1.2f) * u * Math.Min(1f, (1.25f - t) * 14);
                    }, 0.3f, 0.7f, 0.55f, 0.35f);
                case Noise.Wave:
                    return NeonSounds.Of(1.5f, t =>
                    {
                        p += (34 + 126 * Exp(-t * 6)) * dt;
                        return Hard(Sin(p) * 2.6f) * Exp(-t * 3.4) + a.Run(Hiss(), 180 + 2800 * Exp(-t * 5), 0.8f, true) * Exp(-t * 5) * 1.4f;
                    }, 0.4f, 1.3f, 0.95f);
                case Noise.Focus: // time thickens
                    return NeonSounds.Of(1.1f, t =>
                    {
                        p += (66 + 340 * Exp(-t * 4.5)) * dt; q += (67.2 + 343 * Exp(-t * 4.5)) * dt;
                        return (Sin(p) + 0.7f * Sin(q)) * Exp(-t * 3.4) * Math.Min(1f, t * 60) * Math.Min(1f, (1.1f - t) * 8) + a.Run(Hiss(), 5200 * Exp(-t * 6) + 200, 2.4f) * Exp(-t * 6) * 0.4f;
                    }, 0.4f, 1f, 0.7f);
                case Noise.Edge: return Blow(dice, 0.5f, 88, 10, 1.2f, 1200, 0.3f, 0.8f);
                case Noise.Pick: return NeonSounds.Of(0.12f, t => { p += (880 + 440 * (t > 0.03f ? 1 : 0)) * dt; return Sin(p) * Exp(-t * 34) * Math.Min(1f, t * 400); }, 0.2f, 0.4f, 0.4f);
                case Noise.Form: // put together out of light
                    return NeonSounds.Of(1.5f, t =>
                    {
                        float o = 0f, u = t / 1.5f;
                        for (int i = 0; i < 20; i++) { double v = t - 0.06 * i; if (v > 0 && v < 0.09) o += Sin((520 + i * 88 + (i * 57) % 130) * v) * Exp(-v * 40); }
                        p += (82.4 + 82.4 * u) * dt;
                        return o * 0.3f + (Sin(p) * 0.5f + a.Run(Hiss(), 500 + 2600 * u, 2.6f) * 0.5f) * u * Math.Min(1f, (1.5f - t) * 5);
                    }, 0.4f, 1f, 0.6f);
                default: // it is over
                    return NeonSounds.Of(2.6f, t =>
                    {
                        float o = 0f;
                        for (int i = 0; i < 4; i++) { double u = t - i * 0.09; if (u > 0) { float hz = new[] { 220f, 329.6f, 440f, 659.3f }[i]; o += (Sin(hz * u) + 0.4f * Sin(hz * 2.003 * u)) * Exp(-u * 1.9) * (float)Math.Min(1.0, u * 200); } }
                        p += (55 + 80 * Exp(-t * 12)) * dt;
                        return o * 0.3f * Math.Min(1f, (2.6f - t) * 2) + Hard(Sin(p) * 1.8f) * Exp(-t * 3) * 0.8f;
                    }, 0.45f, 1.6f, 0.8f, 0.8f);
            }
        }
    }
}
