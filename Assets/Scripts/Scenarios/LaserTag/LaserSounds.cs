using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Laser
{
    /// <summary>What Laser Tag can sound like. The first one is the music.</summary>
    public enum Snd { Music, Zap, Tagged, Out, Blocked, Chip, Chipped, Down, Lost, Empty, Fill, Full, Back, Up, Hurry, Last, Foot, Jump, Land, Win, Lose, Count }

    /// <summary>All its sounds, worked out from nothing on another thread: the chips of an arcade cabinet. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class LaserSounds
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
            clips[k] = AudioClip.Create("Laser " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Exp(double v) => NeonSounds.Exp(v);
        static float Hz(double note) => NeonSounds.Hz(note);
        static float Square(double p) => p - Math.Floor(p) < 0.5 ? 1f : -1f;
        static float Triangle(double p) => 4f * (float)Math.Abs(p - Math.Floor(p) - 0.5) - 1f;

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/LaserPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0, q = 0;
            const float dt = 1f / Rate;
            // Notes one after the other, each of them struck
            float[] Tune(float every, float lasts, float loud, bool soft, params int[] notes) => NeonSounds.Of(every * notes.Length + lasts, t =>
            {
                float s = 0f;
                for (int k = 0; k < notes.Length; k++) { float u = t - k * every; if (u >= 0f && u < lasts) s += (soft ? Triangle(u * Hz(notes[k])) : Square(u * Hz(notes[k])) * 0.7f) * Math.Min(1f, u * 600f) * Exp(-u * 7f / lasts); }
                return s;
            }, 0.22f, 0.5f, loud, 0.6f);
            switch (what)
            {
                case Snd.Zap: // from very high to very low in no time
                    return NeonSounds.Of(0.26f, t => { p += 1900 * Math.Pow(170.0 / 1900, Math.Min(1f, t / 0.2f)) * dt; q += 950 * Math.Pow(80.0 / 950, Math.Min(1f, t / 0.24f)) * dt; return (Square(p) * 0.7f + NeonSounds.Saw(q) * 0.35f) * Exp(-t * 17f); }, 0.18f, 0.5f, 0.75f, 0.55f);
                case Snd.Tagged: return Tune(0.06f, 0.14f, 0.7f, false, 81, 86, 93);
                case Snd.Out: // powering down
                    return NeonSounds.Of(0.75f, t => { p += 420 * Math.Pow(45.0 / 420, t / 0.75f) * dt; return NeonSounds.Saw(p) * Exp(-t * 4f) + 0.8f * a.Run(Hiss(), 900f, 1.2f) * Exp(-t * 11f); }, 0.2f, 0.6f, 0.9f, 0.5f);
                case Snd.Blocked: return NeonSounds.Of(0.14f, t => Square(t * (t < 0.06f ? 220 : 165)) * Exp(-t * 14f), 0f, 0f, 0.4f, 0.4f);
                case Snd.Chip: return NeonSounds.Of(0.2f, t => { p += (620 + 900 * t) * dt; return (Triangle(p) + 0.5f * Triangle(p * 2.41)) * Exp(-t * 18f); }, 0.3f, 0.6f, 0.7f);
                case Snd.Chipped: return NeonSounds.Of(0.34f, t => Square(t * (t % 0.17f < 0.085f ? 392 : 294)) * Math.Min(1f, (0.34f - t) * 20f), 0.15f, 0.4f, 0.5f, 0.35f);
                case Snd.Down: case Snd.Lost: // it falls to pieces, and somebody is glad, or not
                    {
                        bool glad = what == Snd.Down;
                        int[] notes = glad ? new[] { 72, 76, 79, 84 } : new[] { 67, 64, 59, 55 };
                        return NeonSounds.Of(1.2f, t =>
                        {
                            float s = 1.3f * a.Run(Hiss(), 700f * Exp(-t * 2.5f) + 90f, 1f, true) * Exp(-t * 3.6f);
                            int k = (int)(t / 0.09f);
                            for (int n = Math.Max(0, k - 4); n <= Math.Min(3, k); n++) { float u = t - n * 0.09f; s += Square(u * Hz(notes[n])) * 0.4f * Exp(-u * 9f); }
                            return s;
                        }, 0.35f, 1.1f, 0.95f, 0.55f);
                    }
                case Snd.Empty: return NeonSounds.Of(0.1f, t => Square(t * (130 - 200 * t)) * Exp(-t * 24f), 0f, 0f, 0.5f, 0.35f);
                case Snd.Fill: return NeonSounds.Of(0.09f, t => { p += (620 + 1500 * t) * dt; return Triangle(p) * Exp(-t * 26f); }, 0f, 0f, 0.5f);
                case Snd.Full: return NeonSounds.Of(0.26f, t => Triangle(t * 1320) * Exp(-t * 12f), 0.2f, 0.5f, 0.55f);
                case Snd.Back: return NeonSounds.Of(0.32f, t => { p += 300 * Math.Pow(4, Math.Min(1f, t / 0.25f)) * dt; return (Triangle(p) + 0.3f * Square(p)) * Math.Min(1f, (0.32f - t) * 14f); }, 0.2f, 0.5f, 0.6f, 0.7f);
                case Snd.Up: return Tune(0.08f, 0.2f, 0.45f, true, 64, 71, 76);
                case Snd.Hurry: return NeonSounds.Of(0.07f, t => Square(t * 1000) * Exp(-t * 34f), 0f, 0f, 0.45f, 0.5f);
                case Snd.Last: return Tune(0.13f, 0.2f, 0.6f, false, 76, 76, 76, 83);
                case Snd.Foot: return NeonSounds.Of(0.09f, t => a.Run(Hiss(), 280f, 0.9f) * Exp(-t * 46f), 0f, 0f, 0.6f, 0.6f);
                case Snd.Jump: return NeonSounds.Of(0.16f, t => { p += (180 + 900 * t) * dt; return Triangle(p) * 0.6f * Exp(-t * 18f) + a.Run(Hiss(), 500f, 1f) * Exp(-t * 30f); }, 0f, 0f, 0.4f, 0.6f);
                case Snd.Land: return NeonSounds.Of(0.16f, t => NeonSounds.Sin(t * (120 - 220 * t)) * Exp(-t * 22f) + 0.6f * a.Run(Hiss(), 160f, 1f) * Exp(-t * 28f), 0f, 0f, 0.7f, 0.6f);
                case Snd.Win: return Tune(0.13f, 0.34f, 0.7f, false, 72, 76, 79, 84, 88);
                case Snd.Lose: return Tune(0.15f, 0.36f, 0.6f, false, 72, 70, 67, 63);
                default: // eight bars: a bass that never stops, a chord that opens and closes, and a drum machine
                    {
                        const int Bars = 8, Beat = Rate * 60 / 132, Whole = Beat * 4 * Bars;
                        var o = new float[Whole];
                        int[] roots = { 33, 33, 36, 31, 33, 33, 29, 31 };
                        int[] line = { 0, 0, 12, 0, 7, 0, 12, 10 };
                        int[][] chords = { new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 57, 60, 67 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } };
                        int[] tune = { 76, 0, 0, 79, 0, 0, 81, 0, 0, 0, 79, 0, 76, 0, 74, 0 };
                        for (int i = 0; i < Whole; i++)
                        {
                            int bar = i / (Beat * 4), eighth = i / (Beat / 2) % 8, sixteenth = i / (Beat / 4) % 16;
                            float inEighth = (i % (Beat / 2)) / (float)Rate, inSixteenth = (i % (Beat / 4)) / (float)Rate, inBeat = (i % Beat) / (float)Rate, t = i / (float)Rate;
                            int beat = i / Beat % 4;
                            p += Hz(roots[bar] + line[eighth]) * dt;
                            float bass = a.Run(NeonSounds.Saw(p) + 0.6f * Square(p * 0.5), 180f + 1500f * Exp(-inEighth * 13f), 2.4f, true) * Math.Min(1f, inEighth * 300f) * 0.42f;
                            float pad = 0f;
                            foreach (int n in chords[bar]) pad += NeonSounds.Saw(t * Hz(n)) + NeonSounds.Saw(t * Hz(n) * 1.004 + 0.3);
                            pad = b.Run(pad * 0.06f, 500f + 500f * NeonSounds.Sin(t * 132 / 60.0 / 16), 1.2f, true) * (0.4f + 0.6f * Math.Min(1f, inBeat * 5f)); // it ducks under the drum
                            float kick = NeonSounds.Sin(48 * inBeat - 3.2 * Exp(-inBeat * 32)) * Exp(-inBeat * 11f) * 0.75f, snare = (beat & 1) == 1 ? Hiss() * Exp(-inBeat * 17f) * 0.24f : 0f, hat = Hiss() * Exp(-inSixteenth * 95f) * (sixteenth % 4 == 2 ? 0.10f : 0.045f);
                            float lead = bar >= 4 && tune[sixteenth] > 0 ? Square(inSixteenth * Hz(tune[sixteenth])) * Exp(-inSixteenth * 16f) * 0.10f : 0f;
                            o[i] = (bass + pad + kick + snare + hat + lead) * Math.Min(1f, Math.Min(i, Whole - i) / 60f);
                        }
                        NeonSounds.Dull(o, 0.72f);
                        return NeonSounds.Level(o, 0.8f);
                    }
            }
        }
    }
}
