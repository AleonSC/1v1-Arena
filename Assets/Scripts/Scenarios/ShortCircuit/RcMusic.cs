using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Rc
{
    /// <summary>
    /// A toy-box surf band, made from nothing like all sounds here. Eight bars in A minor at 150 beats a minute, in three layers that run together: a
    /// bass and a shuffle on the drums; a twangy guitar and a toy piano that take turns; and, for the last lap, a tambourine and handclaps.
    /// </summary>
    public sealed class RcMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 3200, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        static readonly int[] Roots = { 45, 45, 41, 43, 45, 45, 38, 40 };
        static readonly int[][] Chords = { new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 62, 65 }, new[] { 56, 59, 64 } };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 0, 69, 3 }, { 0, 3, 69, 3 }, { 0, 6, 72, 2 }, { 0, 8, 76, 4 }, { 0, 12, 74, 2 }, { 0, 14, 72, 2 }, { 1, 0, 69, 3 }, { 1, 3, 72, 3 }, { 1, 6, 69, 6 }, { 1, 14, 67, 2 }, { 2, 0, 69, 3 }, { 2, 3, 72, 3 }, { 2, 6, 77, 4 }, { 2, 10, 76, 2 }, { 2, 12, 72, 4 }, { 3, 0, 74, 3 }, { 3, 3, 71, 3 }, { 3, 6, 67, 8 },
            { 4, 0, 81, 2 }, { 4, 2, 76, 2 }, { 4, 4, 81, 2 }, { 4, 6, 84, 4 }, { 4, 12, 83, 2 }, { 4, 14, 81, 2 }, { 5, 0, 84, 2 }, { 5, 2, 81, 2 }, { 5, 4, 76, 2 }, { 5, 6, 81, 6 }, { 6, 0, 77, 2 }, { 6, 2, 74, 2 }, { 6, 4, 77, 2 }, { 6, 6, 81, 4 }, { 6, 12, 79, 2 }, { 6, 14, 77, 2 }, { 7, 0, 76, 3 }, { 7, 3, 80, 3 }, { 7, 6, 83, 4 }, { 7, 12, 76, 4 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public RcMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Rhythm), Task.Run(Tunes), Task.Run(Claps) };
        }

        /// <summary>how: 1 in the last lap. quiet: it is over, or hasn't begun.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Rc music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.9f);
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 2.5f));
            float v = 0.30f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.55f, 1f, up);
            layers[1].volume = v * up * 0.85f;
            layers[2].volume = v * up * heat;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static void Add(float[] o, int at, float v) => o[(at % Length + Length) % Length] += v;

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/RcPress).</summary>
        public static float[][] All() => new[] { Rhythm(), Tunes(), Claps() };

        /// <summary>A string: the brighter, the more it twangs.</summary>
        static void Pluck(float[] o, int at, int note, float loud, float seconds, float bright, float wobble)
        {
            float hz = NeonSounds.Hz(note); int n = (int)(Rate * seconds); double p = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                p += hz * (1 + wobble * Sin(t * 5.6) * Math.Min(1f, t * 4f)) / Rate;
                for (int k = 1; k <= 7; k++) s += Sin(p * k) * Exp(-t * (2.0 + k * bright)) / k;
                Add(o, at + i, s * Math.Min(1f, t * 700f) * Math.Min(1f, (n - i) / 900f) * loud);
            }
        }

        static float[] Rhythm()
        {
            var o = new float[Length]; var rng = new System.Random(5);
            int[] line = { 0, 0, 7, 0, 12, 0, 7, 10 };
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 8; k++) Pluck(o, (b * 16 + k * 2) * Step, Roots[b] + line[k], k % 2 == 0 ? 0.62f : 0.42f, 0.22f, 5f, 0f);
            for (int k = 0; k < Bars * 16; k++)
            {
                int s = k % 16;
                if (s == 0 || s == 8 || s == 10) { double p = 0; for (int i = 0; i < Rate * 0.16f; i++) { float t = i / (float)Rate; p += (52 + 110 * Exp(-t * 42)) / Rate; Add(o, k * Step + i, Sin(p) * Exp(-t * 17) * Math.Min(1f, t * 900f) * 0.95f); } }
                if (s == 4 || s == 12 || k % 128 >= 124) { var skin = new NeonSounds.Ringing(Rate); for (int i = 0; i < Rate * 0.14f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, (skin.Run((float)rng.NextDouble() * 2f - 1f, 2100f, 0.9f) * Exp(-t * 26) + 0.4f * Sin(t * 210) * Exp(-t * 34)) * Math.Min(1f, t * 1500f) * 0.62f); } }
                if (s % 2 == 0) { var tin = new NeonSounds.Ringing(Rate); for (int i = 0; i < Rate * 0.05f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, tin.Run((float)rng.NextDouble() * 2f - 1f, 5000f, 1.2f) * Exp(-t * 80) * (s % 4 == 0 ? 0.22f : 0.13f)); } }
            }
            return NeonSounds.Level(o, 0.8f);
        }

        static float[] Tunes()
        {
            var o = new float[Length];
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int at = (Tune[k, 0] * 16 + Tune[k, 1]) * Step, note = Tune[k, 2]; float seconds = Tune[k, 3] * Step / (float)Rate;
                if (Tune[k, 0] < 4) Pluck(o, at, note, 0.5f, seconds + 0.12f, 1.1f, 0.006f); // the guitar
                else // the toy piano
                {
                    float hz = NeonSounds.Hz(note);
                    for (int i = 0; i < Rate / 2; i++) { float t = i / (float)Rate; Add(o, at + i, (Sin(t * hz) * Exp(-t * 7) + 0.4f * Sin(t * hz * 2.76) * Exp(-t * 14) + 0.2f * Sin(t * hz * 5.4) * Exp(-t * 30)) * Math.Min(1f, t * 1200f) * Math.Min(1f, (Rate / 2 - i) / 900f) * 0.5f); }
                }
            }
            // Chords off the beat
            for (int b = 0; b < Bars; b++) for (int k = 0; k < 4; k++) foreach (int note in Chords[b]) Pluck(o, (b * 16 + k * 4 + 2) * Step, note, 0.13f, 0.09f, 6f, 0f);
            return NeonSounds.Level(o, 0.75f);
        }

        static float[] Claps()
        {
            var o = new float[Length]; var rng = new System.Random(9);
            for (int k = 0; k < Bars * 16; k++)
            {
                var bells = new NeonSounds.Ringing(Rate); float loud = k % 4 == 2 ? 0.36f : 0.17f;
                for (int i = 0; i < Rate * 0.07f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, (bells.Run((float)rng.NextDouble() * 2f - 1f, 4900f, 1.4f) + 0.3f * Sin(t * 4610)) * Math.Min(1f, t * 400f) * Exp(-t * 42) * loud); }
                if (k % 8 != 4 && k % 16 != 14) continue;
                var hands = new NeonSounds.Ringing(Rate);
                for (int i = 0; i < Rate * 0.13f; i++) { float t = i / (float)Rate, s = t < 0.012f ? 0.7f * Exp(-t * 300) : t < 0.024f ? 0.7f * Exp(-(t - 0.012) * 300) : Exp(-(t - 0.024) * 36); Add(o, k * Step + i, hands.Run((float)rng.NextDouble() * 2f - 1f, 1350f, 1.5f) * s * 0.75f); }
            }
            return NeonSounds.Level(o, 0.7f);
        }
    }
}
