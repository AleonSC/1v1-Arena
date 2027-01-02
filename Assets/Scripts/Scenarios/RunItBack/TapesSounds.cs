using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Tapes
{
    /// <summary>What Run It Back can sound like. The first ones go on and on.</summary>
    public enum Snd { Music, Hiss, Step, Jump, Land, Slide, Roll, Rail, WallRun, WallKick, Vault, Climb, Flip, Bail, Beep, Go, Perfect, Good, Sloppy, Missed, Clunk, Rewind, Tick, Clean, Letter, Win, Lose, Count }

    /// <summary>All its sounds, worked out from nothing on another thread: shoes on concrete, a tape deck, and a beat off a worn cassette. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class TapesSounds
    {
        public const int Rate = 32000;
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
            clips[k] = AudioClip.Create("Tapes " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Exp(double v) => NeonSounds.Exp(v);
        static float Hz(double note) => NeonSounds.Hz(note);
        static float Triangle(double p) => 4f * (float)Math.Abs(p - Math.Floor(p) - 0.5) - 1f;
        static float Square(double p) => p - Math.Floor(p) < 0.5 ? 1f : -1f;

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/TapesPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 91 + 7);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate), c = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            // Noise through a throat that slides from one pitch to another
            float[] Rush(float lasts, float from, float to, float narrow, float fade, float loud) => NeonSounds.Of(lasts, t => a.Run(Hiss(), from * (float)Math.Pow(to / from, t / lasts), narrow) * Math.Min(1f, t * 60f) * Exp(-t * fade) * Math.Min(1f, (lasts - t) * 30f), 0f, 0f, loud, 0.8f);
            float[] Tune(float every, float lasts, float loud, params int[] notes) => NeonSounds.Of(every * notes.Length + lasts, t =>
            {
                float s = 0f;
                for (int k = 0; k < notes.Length; k++) { float u = t - k * every; if (u >= 0f && u < lasts) s += Triangle(u * Hz(notes[k])) * Math.Min(1f, u * 500f) * Exp(-u * 6f / lasts); }
                return s;
            }, 0.18f, 0.5f, loud, 0.7f);
            switch (what)
            {
                case Snd.Hiss:
                    {
                        const int n = Rate * 2; var o = new float[n];
                        for (int i = 0; i < n; i++) o[i] = b.Run(Hiss(), 6500f, 0.8f);
                        for (int i = 0; i < 2000; i++) { float k = i / 2000f; o[i] = o[i] * k + o[n - 2000 + i] * (1f - k); } // no seam
                        Array.Resize(ref o, n - 2000);
                        return NeonSounds.Level(o, 0.5f);
                    }
                case Snd.Step: return NeonSounds.Of(0.10f, t => a.Run(Hiss(), 900f, 1f) * Exp(-t * 60f) + 0.8f * b.Run(Hiss(), 220f, 1.2f, true) * Exp(-t * 45f), 0f, 0f, 0.7f, 0.7f);
                case Snd.Jump: return NeonSounds.Of(0.2f, t => a.Run(Hiss(), 420f + 3600f * t, 1f) * Math.Min(1f, t * 90f) * Exp(-t * 18f), 0f, 0f, 0.6f, 0.8f);
                case Snd.Land: return NeonSounds.Of(0.2f, t => { p += (105 - 230 * t) * dt; return NeonSounds.Sin(p) * Exp(-t * 20f) + 0.8f * a.Run(Hiss(), 420f, 0.9f) * Exp(-t * 30f); }, 0f, 0f, 0.85f, 0.7f);
                case Snd.Slide: return Rush(0.65f, 2600f, 900f, 0.8f, 4.5f, 0.7f);
                case Snd.Roll: return NeonSounds.Of(0.42f, t => a.Run(Hiss(), 520f, 0.9f) * (0.55f + 0.45f * (float)Math.Sin(t * 44)) * Exp(-t * 6f), 0f, 0f, 0.75f, 0.6f);
                case Snd.Rail: return NeonSounds.Of(0.8f, t => (a.Run(Hiss(), 3500f - 600f * t, 7f) + 0.35f * b.Run(Hiss(), 5200f, 9f) + 0.10f * Triangle(t * 880)) * Math.Min(1f, t * 80f) * Exp(-t * 3.2f), 0.1f, 0.3f, 0.65f);
                case Snd.WallRun: return NeonSounds.Of(0.42f, t => { float u = t % 0.095f; return a.Run(Hiss(), 950f, 1.2f) * Exp(-u * 60f) * (1f - t); }, 0f, 0f, 0.8f, 0.8f);
                case Snd.WallKick: return NeonSounds.Of(0.34f, t => a.Run(Hiss(), 700f, 0.8f) * Exp(-t * 38f) + (t > 0.03f ? 0.6f * b.Run(Hiss(), 600f + 4200f * (t - 0.03f), 1.2f) * Exp(-(t - 0.03f) * 11f) : 0f), 0f, 0f, 0.85f, 0.8f);
                case Snd.Vault: return NeonSounds.Of(0.36f, t => a.Run(Hiss(), 1000f, 0.8f) * Exp(-t * 60f) + (t > 0.05f ? 0.55f * b.Run(Hiss(), 800f + 2800f * (t - 0.05f), 1.2f) * Exp(-(t - 0.05f) * 11f) : 0f), 0f, 0f, 0.75f, 0.8f);
                case Snd.Climb: return NeonSounds.Of(0.38f, t => a.Run(Hiss(), 800f, 0.8f) * Exp(-t * 48f) + (t > 0.13f ? 0.7f * b.Run(Hiss(), 1250f, 1f) * Exp(-(t - 0.13f) * 16f) : 0f), 0f, 0f, 0.7f, 0.7f);
                case Snd.Flip: return NeonSounds.Of(0.46f, t => a.Run(Hiss(), 420f + 1500f * (float)Math.Sin(Math.Min(1f, t / 0.4f) * Math.PI), 1.6f) * (float)Math.Sin(Math.Min(1f, t / 0.46f) * Math.PI), 0f, 0f, 0.7f, 0.8f);
                case Snd.Bail: return NeonSounds.Of(0.6f, t => { p += Math.Max(38, 115 - 260 * t) * dt; float u = t - 0.19f; return NeonSounds.Sin(p) * Exp(-t * 13f) + a.Run(Hiss(), 480f, 0.8f, true) * Exp(-t * 17f) + (u > 0f ? 0.7f * b.Run(Hiss(), 700f, 0.8f) * Exp(-u * 15f) : 0f); }, 0.1f, 0.3f, 0.95f, 0.7f);
                case Snd.Beep: return NeonSounds.Of(0.12f, t => Square(t * 1175) * Math.Min(1f, (0.12f - t) * 90f), 0f, 0f, 0.35f, 0.5f);
                case Snd.Go: return NeonSounds.Of(0.34f, t => Square(t * 1760) * Math.Min(1f, (0.34f - t) * 40f), 0f, 0f, 0.38f, 0.5f);
                case Snd.Perfect: return Tune(0.05f, 0.3f, 0.7f, 81, 88, 93);
                case Snd.Good: return Tune(0.05f, 0.24f, 0.6f, 76, 83);
                case Snd.Sloppy: return Tune(0.05f, 0.2f, 0.5f, 67);
                case Snd.Missed: return NeonSounds.Of(0.3f, t => { p += 190 * Math.Pow(0.5, t / 0.28) * dt; return NeonSounds.Saw(p) * Exp(-t * 8f); }, 0f, 0f, 0.5f, 0.4f);
                case Snd.Clunk: return NeonSounds.Of(0.26f, t => { p += (145 - 300 * t) * dt; float u = t - 0.13f; return a.Run(Hiss(), 1500f, 0.7f, true) * Exp(-t * 75f) + 0.5f * Square(p) * Exp(-t * 40f) + (u > 0f ? 0.8f * b.Run(Hiss(), 2300f, 1.4f) * Exp(-u * 80f) : 0f); }, 0f, 0f, 0.8f, 0.7f);
                case Snd.Rewind: return NeonSounds.Of(0.62f, t => { p += (420 + 3300 * t) * dt; return (0.35f * NeonSounds.Saw(p) * (0.6f + 0.4f * (float)Math.Sin(t * 160)) + 0.7f * a.Run(Hiss(), 3000f + 3000f * t, 1.4f)) * Math.Min(1f, t * 30f) * Math.Min(1f, (0.62f - t) * 14f); }, 0f, 0f, 0.5f, 0.7f);
                case Snd.Tick: return NeonSounds.Of(0.7f, t => { float u = t % 0.05f; return Square(u * (900 + 900 * t)) * Exp(-u * 160f); }, 0f, 0f, 0.35f, 0.5f);
                case Snd.Clean: return Tune(0.08f, 0.34f, 0.65f, 72, 76, 79, 84);
                case Snd.Letter: return NeonSounds.Of(0.5f, t => { p += Math.Max(48, 135 - 330 * t) * dt; return 0.6f * Square(p) * Exp(-t * 9f) + a.Run(Hiss(), 900f, 0.7f, true) * Exp(-t * 24f); }, 0.15f, 0.4f, 0.95f, 0.6f);
                case Snd.Win: return Tune(0.10f, 0.45f, 0.75f, 72, 76, 79, 84, 88, 91);
                case Snd.Lose: return Tune(0.17f, 0.45f, 0.65f, 72, 70, 67, 62);
                default: // four bars off a boombox: a lazy drummer, a round bass, and an electric piano that wobbles like the tape does
                    {
                        const int Bars = 8, Sixteenth = Rate * 60 / 92 / 4, Whole = Sixteenth * 16 * Bars;
                        var o = new float[Whole];
                        int[] roots = { 38, 38, 43, 41 };
                        int[][] chords = { new[] { 62, 65, 69, 72 }, new[] { 62, 65, 69, 72 }, new[] { 62, 65, 67, 70 }, new[] { 60, 65, 69, 72 } };
                        int[] steps = { 0, 3, 6, 7, 10, 13 }, notes = { 0, 0, 12, 10, 0, 7 };
                        int[] tune = { 0, 0, 0, 0, 81, 0, 79, 0, 0, 77, 0, 0, 74, 0, 0, 0, 0, 0, 0, 0, 72, 0, 74, 0, 0, 77, 0, 0, 0, 0, 0, 0 };
                        double q = 0;
                        void Add(int from, float lasts, Func<float, float> f) { int n = (int)(lasts * Rate); for (int i = 0; i < n; i++) o[(from + i) % Whole] += f(i * dt) * Math.Min(1f, (n - i) / 200f); }
                        for (int bar = 0; bar < Bars; bar++)
                            for (int s = 0; s < 16; s++)
                            {
                                int at = (bar * 16 + s) * Sixteenth + ((s & 1) == 1 ? Sixteenth / 6 : 0), h = bar % 4, k = Array.IndexOf(steps, s); // every other one a little late
                                if (s == 0 || s == 7 || s == 10 || h == 3 && s == 14) Add(at, 0.3f, t => NeonSounds.Sin((44 * t + 78.0 / 26 * (1 - Exp(-t * 26)))) * Exp(-t * 11f) * 0.95f);
                                if (s == 4 || s == 12) { var r = new NeonSounds.Ringing(Rate); Add(at, 0.24f, t => r.Run(Hiss(), 1900f, 0.7f) * Exp(-t * 19f) * 0.8f + Triangle(t * 190) * Exp(-t * 34f) * 0.3f); }
                                if ((s & 1) == 0) { var r = new NeonSounds.Ringing(Rate); float loud = s % 4 == 2 ? 0.26f : 0.15f; Add(at, 0.06f, t => r.Run(Hiss(), 8200f, 1f) * Exp(-t * 80f) * loud); }
                                if (k >= 0) { float hz = Hz(roots[h] + notes[k]); Add(at, 0.36f, t => (NeonSounds.Sin(hz * t) + 0.3f * Triangle(t * hz)) * Math.Min(1f, t * 200f) * Exp(-t * 5f) * 0.42f); }
                                if (s == 0 || s == 6) foreach (int n in chords[h]) { float hz = Hz(n); Add(at, 1.0f, t => { float wob = 0.004f * NeonSounds.Sin(t * 3); return (NeonSounds.Sin(hz * (t + wob * 0.05f)) + 0.28f * Exp(-t * 9f) * NeonSounds.Sin(hz * 4 * t)) * Math.Min(1f, t * 160f) * Exp(-t * (s == 0 ? 2.6f : 4.5f)) * 0.085f; }); }
                                int lead = bar >= 4 ? tune[(bar % 2) * 16 + s] : 0;
                                if (lead > 0) { float hz = Hz(lead); Add(at, 0.5f, t => Triangle(t * hz * (1 + 0.004 * Math.Sin(t * 34))) * Math.Min(1f, t * 120f) * Exp(-t * 6f) * 0.10f); }
                            }
                        for (int i = 0; i < Whole; i++) { q += dt; o[i] = c.Run(o[i], 3600f, 0.6f, true) + 0.004f * Hiss(); }
                        return NeonSounds.Level(o, 0.8f);
                    }
            }
        }
    }
}
