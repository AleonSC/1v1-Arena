using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Robbers
{
    /// <summary>What Robbers and Robbers can sound like. The first four go on and on.</summary>
    public enum Snd { Night, Bell, Telephone, Dial, Tiptoe, Run, Boot, Take, Bank, Drop, Full, Toss, Crash, Shove, Whiff, Clang, Pinch, Click, Open, Chime, Pick, Switch, Whistle, No, Hm, Hey, Sigh, Caught, Thud, Yawn, Snore, Horn, Home, Tick, Count }

    /// <summary>All its sounds, worked out from nothing on another thread: a cartoon's, close by and rather dry. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class RobbersSounds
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
            clips[k] = AudioClip.Create("Robbers " + n, v.Length, 1, Rate, false);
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

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/RobbersPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            // A bell or a glass: tones that have little to do with each other
            float Tones(float t, float at, float hz, float fast, params float[] of) { if (t < at) return 0f; float s = 0f; for (int i = 0; i < of.Length; i++) s += Sin((t - at) * hz * of[i]) * Hit(t, at, fast * (1f + i * 0.6f)) / (1f + i * 0.5f); return s; }
            // Somebody who says something: a buzz, and a mouth of two tones
            float Voice(float hz, float low, float high) { p += hz * dt; float s = NeonSounds.Saw(p) * 0.6f + 0.05f * Hiss(); return a.Run(s, low, 6f) + 0.7f * b.Run(s, high, 8f); }
            switch (what)
            {
                case Snd.Night: // crickets, and some wind
                    return NeonSounds.Level(NeonSounds.Closed(NeonSounds.Of(9f, t =>
                    {
                        float s = a.Run(Hiss(), 260f + 120f * Sin(t * 0.21), 1.2f, true) * 0.10f;
                        for (int k = 0; k < 3; k++) { float u = (t * (0.9f + k * 0.17f) + k * 0.37f) % 1f; if (u < 0.34f) s += Sin(t * (4100 + k * 330)) * (float)Math.Pow(Math.Abs(Sin(u * 13.5)), 3) * 0.05f * Sin(u / 0.68); }
                        return s;
                    }, 0f, 0f, 1f, 1f), Rate * 8), 0.5f);
                case Snd.Bell: // the alarm: a clapper that can't stop
                    return NeonSounds.Closed(NeonSounds.Of(1.2f, t => { float u = t % 0.05f; return Tones(u, 0f, 1180f, 34f, 1f, 1.48f, 2.09f, 2.9f) + 0.25f * Sin(t * 1180) + 0.12f * Sin(t * 1746); }, 0f, 0f, 0.7f, 0.9f), Rate);
                case Snd.Telephone: // brr-brr
                    return NeonSounds.Of(1.1f, t => { bool on = t < 0.36f || t > 0.5f && t < 0.86f; float u = t % 0.042f; return (on ? 1f : 0f) * (Tones(u, 0f, 1480f, 40f, 1f, 1.27f, 2.4f)) + 0.35f * (on ? Sin(t * 1480) + Sin(t * 1880) : 0f) * 0.5f; }, 0.25f, 0.5f, 0.7f, 0.9f);
                case Snd.Dial: // a safe's, tooth by tooth
                    return NeonSounds.Of(0.96f, t => { float s = 0f; for (int k = 0; k < 8; k++) s += Hit(t, k * 0.12f, 260f) * a.Run(Hiss(), k % 4 == 3 ? 1700f : 2600f, 5f) * (k % 4 == 3 ? 1.5f : 0.8f); return s; }, 0f, 0f, 0.6f, 1f);
                case Snd.Tiptoe: return NeonSounds.Of(0.10f, t => a.Run(Hiss(), 420f, 1.6f) * Hit(t, 0f, 55f), 0f, 0f, 0.45f, 0.6f);
                case Snd.Run: return NeonSounds.Of(0.14f, t => Sin(t * (150 - 420 * t)) * Hit(t, 0f, 38f) + 0.5f * a.Run(Hiss(), 900f, 1.5f) * Hit(t, 0f, 60f), 0f, 0f, 0.7f, 0.7f);
                case Snd.Boot: return NeonSounds.Of(0.20f, t => Sin(t * (105 - 180 * t)) * Hit(t, 0f, 26f) + 0.35f * a.Run(Hiss(), 1500f, 2f) * Hit(t, 0f, 70f), 0.2f, 0.4f, 0.7f, 0.7f);
                case Snd.Take: // fwip, and into the sack
                    return NeonSounds.Of(0.30f, t => a.Run(Hiss(), 900f + 5200f * t, 2.5f) * Sin(Clamp(t / 0.13f) * 0.5f) * 0.9f + 0.7f * Tones(t, 0.12f, 1320f, 24f, 1f, 2.76f) + 0.5f * Sin(t * 190) * Hit(t, 0.13f, 30f), 0f, 0f, 0.6f, 0.9f);
                case Snd.Bank: // ka-ching
                    return NeonSounds.Of(0.95f, t => 0.8f * a.Run(Hiss(), 2100f, 3f) * (Hit(t, 0f, 70f) + Hit(t, 0.07f, 60f)) + Sin(t * 130) * Hit(t, 0.07f, 30f) + 0.6f * Tones(t, 0.15f, 2093f, 6f, 1f, 1.5f, 2.01f, 3.3f) + 0.3f * Tones(t, 0.21f, 2637f, 7f, 1f, 2.1f), 0.2f, 0.6f, 0.8f, 1f);
                case Snd.Drop: // tin things, on a floor
                    return NeonSounds.Of(0.75f, t => { float s = 0f; for (int k = 0; k < 7; k++) { float at = 0.02f + 0.085f * k * (1f - k * 0.04f); s += Tones(t, at, 900f + (k * 577) % 1300, 26f + k * 3f, 1f, 1.7f, 2.6f) * (1f - k * 0.11f); } return s + 0.8f * Sin(t * 140) * Hit(t, 0f, 22f); }, 0.15f, 0.4f, 0.7f, 0.9f);
                case Snd.Full: return NeonSounds.Of(0.34f, t => { p += (t < 0.14f ? 233 : 175) * dt; return a.Run(NeonSounds.Saw(p), 700f, 2f, true) * (Hit(t, 0f, 12f) * (t < 0.14f ? 1f : 0f) + Hit(t, 0.15f, 10f)); }, 0f, 0f, 0.5f, 0.6f);
                case Snd.Toss: return NeonSounds.Of(0.42f, t => a.Run(Hiss(), 500f + 1700f * Sin(t / 0.84f), 3f) * Sin(Math.Min(0.5, t / 0.84)), 0f, 0f, 0.55f, 0.8f);
                case Snd.Crash: // somebody's best vase
                    return NeonSounds.Of(0.95f, t => { float s = Hiss() * Hit(t, 0f, 45f) * 1.1f + Sin(t * 170) * Hit(t, 0f, 30f); for (int k = 0; k < 13; k++) s += 0.42f * Tones(t, 0.006f + 0.045f * k * (0.6f + 0.05f * k), 1900f + (k * 877) % 3100, 26f, 1f, 1.62f, 2.41f); return s; }, 0.3f, 0.7f, 0.95f, 1f);
                case Snd.Shove: // a slap and a slide whistle
                    return NeonSounds.Of(0.62f, t => { q += (t < 0.08f ? 0 : 560 + 900 * Sin(Math.Min(0.5, (t - 0.08f) * 0.9))) * dt; return Hiss() * Hit(t, 0f, 70f) * 0.8f + Sin(t * (190 - 160 * t)) * Hit(t, 0f, 18f) + (t < 0.08f ? 0f : 0.5f * Sin(q + 0.01 * Sin(t * 7)) * Clamp((0.6f - t) * 6f) * Clamp((t - 0.08f) * 30f)); }, 0.12f, 0.3f, 0.85f, 0.9f);
                case Snd.Whiff: return NeonSounds.Of(0.22f, t => a.Run(Hiss(), 1500f - 4000f * t, 2f) * Sin(t / 0.44), 0f, 0f, 0.4f, 0.7f);
                case Snd.Clang: // a whole suit of armour
                    return NeonSounds.Of(2.1f, t => { float s = 0f; for (int k = 0; k < 14; k++) { float at = 0.075f * k * (1f + 0.045f * k); s += Tones(t, at, 210f + (k * 317) % 640, 6f + k * 0.9f, 1f, 1.83f, 2.74f, 4.1f, 5.43f) * (1f - k * 0.05f); s += 0.3f * Hiss() * Hit(t, at, 90f); } return s + 0.5f * Tones(t, 1.45f, 640f, 5f, 1f, 1.51f, 2.7f); }, 0.35f, 1f, 1f, 0.9f);
                case Snd.Pinch: return NeonSounds.Of(0.34f, t => { p += (820 + 1500 * t * (t < 0.15f ? 1 : -0.3)) * dt; return Sin(p) * Hit(t, 0f, 12f) * 0.8f + a.Run(Hiss(), 3000f, 2f) * Hit(t, 0f, 26f) * 0.4f; }, 0f, 0f, 0.5f, 0.9f);
                case Snd.Click: return NeonSounds.Of(0.16f, t => a.Run(Hiss(), 1900f, 6f) * (Hit(t, 0f, 130f) + 1.4f * Hit(t, 0.05f, 90f)) + 0.8f * Sin(t * 310) * Hit(t, 0.05f, 60f), 0.1f, 0.3f, 0.7f, 0.9f);
                case Snd.Open: // bolts, a groan, and money
                    return NeonSounds.Of(2.0f, t => { p += (62 + 16 * Sin(t * 1.3) + 22 * t) * dt; float s = 1.2f * Sin(t * 88) * Hit(t, 0f, 9f) + 0.6f * a.Run(Hiss(), 700f, 3f) * (Hit(t, 0f, 30f) + Hit(t, 0.12f, 34f) + Hit(t, 0.22f, 30f)); s += b.Run(NeonSounds.Saw(p), 640f + 260f * t, 7f) * 0.5f * Clamp((t - 0.3f) * 5f) * Clamp((1.25f - t) * 5f); for (int k = 0; k < 5; k++) s += 0.35f * Tones(t, 1.1f + k * 0.09f, 1046f * (float)Math.Pow(2, new[] { 0, 3, 7, 10, 14 }[k] / 12.0), 5f, 1f, 2.01f, 3f); return s; }, 0.35f, 1.2f, 0.9f, 0.9f);
                case Snd.Chime: // the hall's clock: bong
                    return NeonSounds.Of(2.2f, t => Tones(t, 0f, 196f, 1.7f, 1f, 2.0f, 2.42f, 3.01f, 4.52f) + 0.25f * Hiss() * Hit(t, 0f, 80f), 0.3f, 1.2f, 0.85f, 0.8f);
                case Snd.Pick: return NeonSounds.Of(0.20f, t => a.Run(Hiss(), 1300f, 4f) * (Hit(t, 0f, 80f) + 0.7f * Hit(t, 0.09f, 70f)), 0f, 0f, 0.5f, 0.8f);
                case Snd.Switch: return NeonSounds.Of(0.24f, t => a.Run(Hiss(), 2400f, 4f) * (Hit(t, 0f, 160f) + Hit(t, 0.03f, 130f)) + 0.5f * Sin(t * 420) * Hit(t, 0.03f, 70f) + 0.10f * Sin(t * 100) * Hit(t, 0.05f, 9f), 0.1f, 0.3f, 0.6f, 1f);
                case Snd.Whistle: // a guard's, with a pea in it
                    return NeonSounds.Of(0.85f, t => { p += (2350 + 160 * Sin(t * 31)) * dt; return (Sin(p) + 0.12f * Hiss()) * Clamp(t * 40f) * Clamp((0.85f - t) * 9f) * (0.6f + 0.4f * Sin(t * 31)) * (t > 0.26f && t < 0.33f ? 0.1f : 1f); }, 0.3f, 0.8f, 0.5f, 1f);
                case Snd.No: return NeonSounds.Of(0.16f, t => { p += 196 * dt; return a.Run(NeonSounds.Saw(p), 600f, 2f, true) * Hit(t, 0f, 20f); }, 0f, 0f, 0.35f, 0.6f);
                case Snd.Hm: // hm?
                    return NeonSounds.Of(0.36f, t => Voice(108 + 260 * t * t * 2.4f, 280f, 900f) * Clamp(t * 22f) * Clamp((0.36f - t) * 12f), 0.15f, 0.3f, 0.65f, 0.6f);
                case Snd.Hey: // hey! And a sting from the band
                    return NeonSounds.Of(0.75f, t => { float s = 1.5f * Voice(215 - 170 * t, 520f + 200f * Clamp(1f - t * 6f), 1900f - 500f * t) * Clamp(t * 40f) * Clamp((0.34f - t) * 9f); foreach (int note in new[] { 60, 63, 66, 71 }) { float hz = NeonSounds.Hz(note); s += 0.20f * NeonSounds.Saw(t * hz) * Hit(t, 0.02f, 5.5f) * (0.6f + 0.4f * Sin(t * 6)); } return s; }, 0.2f, 0.5f, 0.9f, 0.75f);
                case Snd.Sigh: return NeonSounds.Of(0.62f, t => (Voice(128 - 58 * t, 380f - 160f * t, 1000f) * 0.8f + 0.5f * c.Run(Hiss(), 700f - 500f * t, 1.5f)) * Clamp(t * 14f) * Clamp((0.62f - t) * 3f), 0f, 0f, 0.4f, 0.6f);
                case Snd.Caught: // wah, wah, waaah
                    return NeonSounds.Of(1.25f, t => { int k = t < 0.24f ? 0 : t < 0.48f ? 1 : 2; float u = t - k * 0.24f, hz = NeonSounds.Hz(k == 0 ? 58 : k == 1 ? 56 : 53) * (k == 2 ? 1f + 0.018f * Sin(t * 5.5) - 0.05f * u : 1f); p += hz * dt; float open = k < 2 ? Sin(u / 0.48) : 0.55f + 0.45f * Sin(t * 5.5); return a.Run(NeonSounds.Saw(p), 380f + 1300f * open, 2.4f, true) * Clamp(u * 30f) * (k < 2 ? Clamp((0.24f - u) * 20f) : Clamp((1.25f - t) * 3f)); }, 0.2f, 0.5f, 0.8f, 0.7f);
                case Snd.Thud: return NeonSounds.Of(0.34f, t => Sin(t * (95 - 110 * t)) * Hit(t, 0f, 13f) + 0.4f * a.Run(Hiss(), 500f, 1.4f) * Hit(t, 0f, 30f), 0.1f, 0.3f, 0.85f, 0.6f);
                case Snd.Yawn: return NeonSounds.Of(0.5f, t => Voice(150 + 120 * Sin(t), 480f, 1300f) * Clamp(t * 20f) * Clamp((0.5f - t) * 8f), 0.1f, 0.3f, 0.5f, 0.6f);
                case Snd.Snore: // honk, and shoo
                    return NeonSounds.Of(2.2f, t => t < 0.95f ? a.Run(NeonSounds.Saw(t * (58 + 14 * t)) * (0.4f + 0.6f * Math.Abs(Sin(t * 13))), 330f + 200f * t, 3f) * Sin(t / 1.9) : t < 1.15f ? 0f : 0.35f * b.Run(Hiss(), 1500f - 600f * (t - 1.15f), 3f) * Sin((t - 1.15) / 2.1), 0f, 0f, 0.45f, 0.6f);
                case Snd.Horn: // the owner is at the gate
                    return NeonSounds.Of(0.95f, t => { bool on = t < 0.22f || t > 0.34f; return a.Run(NeonSounds.Saw(t * 349) + NeonSounds.Saw(t * 440) + NeonSounds.Saw(t * 523) * 0.5f, 1500f, 1.2f, true) * (on ? 1f : 0f) * Clamp((0.95f - t) * 10f); }, 0.35f, 1f, 0.6f, 0.8f);
                case Snd.Home: // the front door, and the band's last word
                    return NeonSounds.Of(2.3f, t => { float s = 1.1f * Sin(t * (90 - 40 * t)) * Hit(t, 0f, 10f) + 0.6f * Hiss() * Hit(t, 0f, 60f); int[] run = { 60, 63, 65, 66, 67 }; for (int k = 0; k < 5; k++) s += 0.5f * Tones(t, 0.35f + 0.13f * k, NeonSounds.Hz(run[k]), 9f, 1f, 2f, 3f); if (t > 1.15f) foreach (int note in new[] { 48, 60, 63, 67, 69, 74 }) s += 0.22f * NeonSounds.Saw(t * NeonSounds.Hz(note)) * Hit(t, 1.15f, 3.2f); return s; }, 0.25f, 0.9f, 0.9f, 0.65f);
                case Snd.Tick: return NeonSounds.Of(0.09f, t => a.Run(Hiss(), 2300f, 7f) * Hit(t, 0f, 90f) + 0.5f * Sin(t * 1500) * Hit(t, 0f, 110f), 0f, 0f, 0.5f, 1f);
            }
            return new float[Rate / 10];
        }
    }
}
