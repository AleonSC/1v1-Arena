using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Pointed
{
    /// <summary>What Pointed Out can sound like. The first four go on and on: the crowd, a merry tune for the seeker, and what the one who hides hears instead of it.</summary>
    public enum Snd { Crowd, Tune, Dread, Heart, Swing, Land, Miss, Tick, Ready, Ticket, Lost, Copy, Wear, Off, Again, No, Click, Hurry, Step, Found, Caught, Away, Late, Count }

    /// <summary>All its sounds, worked out from nothing on another thread. The tools are Ricochet's (Ricochet/NeonSounds.cs).</summary>
    public static class PointSounds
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
            clips[k] = AudioClip.Create("Pointed " + n, v.Length, 1, Rate, false);
            clips[k].SetData(v, 0);
            clips[k].hideFlags = HideFlags.DontUnloadUnusedAsset;
            return clips[k];
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Exp(double v) => NeonSounds.Exp(v);
        static float Hz(double note) => NeonSounds.Hz(note);
        static float Sin(double v) => NeonSounds.Sin(v);
        const double Round = 2 * Math.PI;
        static float Triangle(double p) => 4f * (float)Math.Abs(p - Math.Floor(p) - 0.5) - 1f;
        static float Smooth(float a, float b, float v) { v = Math.Max(0f, Math.Min(1f, (v - a) / (b - a))); return v * v * (3f - 2f * v); }

        /// <summary>One of the sounds, for whoever wants to hear them without the game (Tools/PointPress).</summary>
        public static float[] Make(Snd what)
        {
            var rng = new System.Random((int)what * 77 + 5);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            double p = 0;
            const float dt = 1f / Rate;
            // Bars of wood, struck one after the other
            float[] Bars(float every, float lasts, float loud, params int[] notes) => NeonSounds.Of(every * notes.Length + lasts, t =>
            {
                float s = 0f;
                for (int k = 0; k < notes.Length; k++) { float w = t - k * every; if (w >= 0f && w < lasts) s += (Sin(w * Round * Hz(notes[k])) + 0.35f * Sin(w * Round * Hz(notes[k]) * 3.93) * Exp(-w * 26f)) * Math.Min(1f, w * 700f) * Exp(-w * 8f / lasts * 0.7f); }
                return s;
            }, 0.25f, 0.6f, loud, 0.7f);
            switch (what)
            {
                case Snd.Crowd: // a great many voices, none of them to be understood
                    {
                        const int whole = Rate * 9, over = Rate;
                        var o = new float[whole + over];
                        for (int v = 0; v < 46; v++)
                        {
                            // One voice: a throat that hums, a mouth that opens and shuts, and pauses in between
                            NeonSounds.Ringing low = new NeonSounds.Ringing(Rate), high = new NeonSounds.Ringing(Rate);
                            float note = 95f + 150f * (float)rng.NextDouble(), pace = 3.2f + 2.6f * (float)rng.NextDouble(), shift = 9f * (float)rng.NextDouble(), loud = 0.25f + 0.75f * (float)rng.NextDouble(), talks = 0.10f + 0.12f * (float)rng.NextDouble();
                            double ph = rng.NextDouble();
                            for (int i = 0; i < o.Length; i++)
                            {
                                float t = i * dt + shift, mouth = Smooth(-0.2f, 0.7f, Sin(t * pace * Round) + 0.5f * Sin(t * pace * 2.7)), says = Smooth(-0.25f, 0.2f, Sin(t * talks * Round + v));
                                ph += note * (1f + 0.09f * Sin(t * 1.9 + v) + 0.05f * Sin(t * 5.3)) * dt;
                                if (says <= 0f || mouth <= 0f) continue;
                                float throat = NeonSounds.Saw(ph) + 0.15f * Hiss();
                                o[i] += (low.Run(throat, 420f + 280f * Sin(t * pace * 2.1 + v), 4f) + 0.45f * high.Run(throat, 1350f + 500f * Sin(t * pace * 1.3), 5f)) * mouth * says * loud * 0.09f;
                            }
                        }
                        NeonSounds.Dull(o, 0.5f);
                        return NeonSounds.Level(NeonSounds.Closed(o, whole), 0.6f);
                    }
                case Snd.Tune: // eight bars on a marimba with a plucked bass and brushes: nothing to worry about
                    {
                        const int bars = 8, beat = Rate * 60 / 108, whole = beat * 4 * bars;
                        var o = new float[whole];
                        int[] roots = { 48, 45, 50, 43, 48, 45, 50, 43 };
                        int[][] tune =
                        {
                            new[] { 72, 0, 76, 0, 79, 76, 0, 74 }, new[] { 72, 0, 69, 0, 72, 0, 0, 0 }, new[] { 74, 0, 77, 0, 81, 77, 0, 76 }, new[] { 74, 0, 71, 0, 67, 0, 0, 0 },
                            new[] { 72, 76, 79, 0, 84, 0, 83, 0 }, new[] { 81, 0, 76, 0, 72, 0, 0, 76 }, new[] { 77, 0, 74, 0, 81, 0, 79, 77 }, new[] { 79, 0, 74, 0, 71, 74, 0, 0 },
                        };
                        void Add(int at, float lasts, Func<float, float> f) { for (int i = 0; i < lasts * Rate; i++) o[(at + i) % whole] += f(i * dt); }
                        for (int bar = 0; bar < bars; bar++)
                            for (int e = 0; e < 8; e++)
                            {
                                int at = bar * beat * 4 + e * beat / 2 + (e % 2 == 1 ? beat / 9 : 0), note = tune[bar][e]; // it swings a little
                                if (note > 0) { float hz = Hz(note); Add(at, 0.7f, w => (Sin(w * Round * hz) + 0.3f * Sin(w * Round * hz * 3.93) * Exp(-w * 30f)) * Math.Min(1f, w * 800f) * Exp(-w * 8f) * 0.34f); }
                                if (e % 4 == 0 || e == 3) { float hz = Hz(roots[bar] - 12 + (e == 4 ? 7 : e == 3 ? 12 : 0)); Add(at, 0.5f, w => (Triangle(w * hz) + 0.3f * Sin(w * Round * hz * 2)) * Math.Min(1f, w * 500f) * Exp(-w * 7f) * 0.36f); }
                                if (e % 2 == 1) foreach (int c in new[] { 12, 16, 19 }) { bool minor = bar % 4 == 1 || bar % 4 == 2; float hz = Hz(roots[bar] + c - (minor && c == 16 ? 1 : 0)); Add(at, 0.18f, w => Triangle(w * hz) * Math.Min(1f, w * 500f) * Exp(-w * 22f) * 0.09f); }
                                var brush = new NeonSounds.Ringing(Rate);
                                float loud = e % 4 == 2 ? 0.16f : 0.06f;
                                Add(at, 0.12f, w => brush.Run(Hiss(), 5200f, 0.8f) * Exp(-w * 34f) * loud);
                            }
                        return NeonSounds.Level(o, 0.75f);
                    }
                case Snd.Dread: // something very big hums over the roof, not quite in tune with itself
                    {
                        const int whole = Rate * 10, over = Rate * 2;
                        var o = new float[whole + over];
                        for (int i = 0; i < o.Length; i++)
                        {
                            float t = i * dt, slow = 0.5f + 0.5f * Sin(t * Round / 10);
                            float hum = NeonSounds.Saw(t * 36.7) + NeonSounds.Saw(t * 36.95 + 0.4) + 0.8f * NeonSounds.Saw(t * 55.6) + 0.5f * NeonSounds.Saw(t * 77.8);
                            float glass = (Sin(t * Round * 466.2) + Sin(t * Round * 493.9) + 0.7f * Sin(t * Round * 698.5)) * 0.05f * (0.4f + 0.6f * slow);
                            o[i] = a.Run(hum * 0.3f, 140f + 200f * slow, 1.6f, true) + glass + b.Run(Hiss(), 900f - 400f * slow, 3f) * 0.05f;
                        }
                        return NeonSounds.Level(NeonSounds.Closed(o, whole), 0.8f);
                    }
                case Snd.Heart:
                    {
                        var o = new float[Rate];
                        for (int i = 0; i < o.Length; i++) { float t = i * dt; for (int k = 0; k < 2; k++) { float w = t - k * 0.27f; if (w >= 0f) o[i] += Sin(w * Round * (58 - 40 * Math.Min(0.4f, w))) * Exp(-w * (k == 0 ? 15f : 19f)) * Math.Min(1f, w * 200f) * (k == 0 ? 1f : 0.7f); } }
                        return NeonSounds.Level(o, 0.9f);
                    }
                case Snd.Swing: return NeonSounds.Of(0.46f, t => a.Run(Hiss(), 180f + 2200f * t * t / 0.2f, 1.4f) * Smooth(0f, 0.36f, t) * Smooth(0.46f, 0.4f, t), 0.1f, 0.4f, 0.8f, 0.8f);
                case Snd.Land: // the size of a house
                    return NeonSounds.Of(1.3f, t => { p += (150 * Exp(-t * 9f) + 34) * dt; return Sin(p * Round) * Exp(-t * 3.6f) * 1.3f + a.Run(Hiss(), 1400f * Exp(-t * 6f) + 90f, 1f, true) * Exp(-t * 7f); }, 0.4f, 1.2f, 1f, 0.6f);
                case Snd.Miss: return NeonSounds.Of(0.36f, t => Triangle(t * (t < 0.14f ? 233 : 185)) * Exp(-(t < 0.14f ? t : t - 0.14f) * 9f) * Math.Min(1f, (0.36f - t) * 25f), 0.12f, 0.4f, 0.6f, 0.5f);
                case Snd.Tick: return NeonSounds.Of(0.05f, t => a.Run(Hiss(), 2300f, 5f) * Exp(-t * 90f), 0.05f, 0.2f, 0.5f);
                case Snd.Ready: return Bars(0.07f, 0.22f, 0.5f, 79, 84);
                case Snd.Ticket: return Bars(0.07f, 0.45f, 0.75f, 76, 81, 85, 88);
                case Snd.Lost: return Bars(0.16f, 0.4f, 0.6f, 74, 68);
                case Snd.Copy: // a camera's shutter
                    return NeonSounds.Of(0.2f, t => { float w = t < 0.09f ? t : t - 0.09f; return a.Run(Hiss(), t < 0.09f ? 3400f : 2100f, 2f) * Exp(-w * 60f); }, 0.08f, 0.3f, 0.7f);
                case Snd.Wear: return NeonSounds.Of(0.5f, t => { p += 260 * Math.Pow(4, Math.Min(1f, t / 0.4f)) * dt; return (Triangle(p) * 0.6f + 0.6f * a.Run(Hiss(), 800f + 5000f * t, 2f)) * Smooth(0f, 0.05f, t) * Smooth(0.5f, 0.2f, t); }, 0.25f, 0.6f, 0.65f, 0.7f);
                case Snd.Off: return NeonSounds.Of(0.5f, t => { p += 900 * Math.Pow(0.2, Math.Min(1f, t / 0.45f)) * dt; return (Triangle(p) * 0.6f + 0.5f * a.Run(Hiss(), 3000f - 5000f * t, 2f)) * Smooth(0f, 0.03f, t) * Smooth(0.5f, 0.2f, t); }, 0.25f, 0.6f, 0.65f, 0.7f);
                case Snd.Again: return Bars(0.08f, 0.25f, 0.45f, 72, 79);
                case Snd.No: return NeonSounds.Of(0.12f, t => Triangle(t * 140) * Exp(-t * 18f), 0f, 0f, 0.5f, 0.4f);
                case Snd.Click: return NeonSounds.Of(0.05f, t => (t < 0.004f ? Hiss() : 0.5f * a.Run(Hiss(), 3000f, 3f)) * Exp(-t * 120f), 0f, 0f, 0.5f);
                case Snd.Hurry: return NeonSounds.Of(0.09f, t => a.Run(Hiss(), 1500f, 9f) * Exp(-t * 45f) + 0.4f * Sin(t * Round * 1500) * Exp(-t * 50f), 0.1f, 0.3f, 0.6f);
                case Snd.Step: return NeonSounds.Of(0.1f, t => a.Run(Hiss(), 240f, 0.9f) * Exp(-t * 42f), 0f, 0f, 0.6f, 0.6f);
                case Snd.Found: return Bars(0.11f, 0.7f, 0.75f, 72, 76, 79, 84, 88, 91);
                case Snd.Caught: // a crowd of strings, all at once and all wrong
                    return NeonSounds.Of(1.9f, t => { float s = 0f; for (int k = 0; k < 7; k++) s += NeonSounds.Saw(t * Hz(67 + k * 1.31) * (1 + 0.004 * Sin(t * 37 + k))); return a.Run(s * 0.2f, 2600f * Exp(-t * 1.4f) + 200f, 1.2f, true) * Math.Min(1f, t * 60f) * Exp(-t * 1.7f); }, 0.4f, 1.3f, 0.95f, 0.8f);
                case Snd.Away: return Bars(0.12f, 0.8f, 0.75f, 67, 72, 76, 79, 76, 84);
                default: return Bars(0.17f, 0.6f, 0.65f, 72, 71, 67, 63);
            }
        }
    }
}
