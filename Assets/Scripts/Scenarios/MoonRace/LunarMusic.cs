using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Lunar
{
    /// <summary>
    /// What the two of them have for an orchestra, made from nothing like all sounds here: a slow waltz for the moon. Sixteen bars in C at 116
    /// beats a minute, in three layers that run together: a music box over a bass on one string; a toy piano, and a melodica that takes over
    /// from it; and, once it gets late, boxes and saucepans.
    /// </summary>
    public sealed class LunarMusic
    {
        // Two to a beat, three beats to a bar
        const int Rate = 32000, Step = 8276, Bar = Step * 6, Bars = 16, Length = Bar * Bars, Layers = 3;
        static readonly int[][] Chords = { new[] { 60, 64, 67, 71 }, new[] { 60, 64, 67, 71 }, new[] { 59, 62, 66, 69 }, new[] { 59, 62, 66, 69 }, new[] { 57, 60, 65, 69 }, new[] { 56, 60, 65, 68 }, new[] { 60, 64, 67, 72 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 71 }, new[] { 60, 64, 67, 71 }, new[] { 59, 62, 66, 69 }, new[] { 59, 62, 66, 69 }, new[] { 57, 60, 65, 69 }, new[] { 56, 60, 65, 68 }, new[] { 59, 62, 65, 67 }, new[] { 60, 64, 67, 72 } };
        static readonly int[] Roots = { 48, 43, 50, 45, 41, 41, 48, 43, 48, 45, 50, 45, 41, 41, 43, 48 };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 0, 79, 4 }, { 0, 4, 76, 2 }, { 1, 0, 83, 4 }, { 1, 4, 79, 2 }, { 2, 0, 81, 6 }, { 3, 0, 78, 2 }, { 3, 2, 79, 2 }, { 3, 4, 81, 2 }, { 4, 0, 84, 4 }, { 4, 4, 81, 2 }, { 5, 0, 80, 4 }, { 5, 4, 77, 2 }, { 6, 0, 79, 6 }, { 7, 0, 74, 2 }, { 7, 2, 76, 2 }, { 7, 4, 77, 2 },
            { 8, 0, 79, 4 }, { 8, 4, 76, 2 }, { 9, 0, 83, 4 }, { 9, 4, 84, 2 }, { 10, 0, 86, 6 }, { 11, 0, 81, 2 }, { 11, 2, 83, 2 }, { 11, 4, 84, 2 }, { 12, 0, 88, 4 }, { 12, 4, 84, 2 }, { 13, 0, 80, 4 }, { 13, 4, 84, 2 }, { 14, 0, 83, 2 }, { 14, 2, 79, 2 }, { 14, 4, 74, 2 }, { 15, 0, 72, 6 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public LunarMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Box), Task.Run(Tunes), Task.Run(Drums) };
        }

        /// <summary>how: 0 there is all the time in the world, to 1: it's nearly over. quiet: it is over, or hasn't begun.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Lunar music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.7f);
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 1.1f));
            float v = 0.34f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.7f, 1f, up);
            layers[1].volume = v * up * 0.9f;
            layers[2].volume = v * up * heat;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static void Add(float[] o, int at, float v) => o[(at % Length + Length) % Length] += v;

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/LunarPress).</summary>
        public static float[][] All() => new[] { Box(), Tunes(), Drums() };

        /// <summary>Little metal bars.</summary>
        static void Ting(float[] o, int at, int note, float loud, float fast)
        {
            float hz = NeonSounds.Hz(note); int n = (int)(Rate * Math.Min(1.6f, 5f / fast));
            for (int i = 0; i < n; i++) { float t = i / (float)Rate; Add(o, at + i, (Sin(t * hz) * Exp(-t * fast) + 0.35f * Sin(t * hz * 2.76) * Exp(-t * fast * 2.4) + 0.14f * Sin(t * hz * 5.4) * Exp(-t * fast * 5)) * Math.Min(1f, t * 1200f) * Math.Min(1f, (n - i) / 900f) * loud); }
        }

        static float[] Box()
        {
            var o = new float[Length]; int[] turn = { 0, 2, 3, 1, 3, 2 };
            for (int b = 0; b < Bars; b++)
            {
                for (int k = 0; k < 6; k++) Ting(o, b * Bar + k * Step, Chords[b][turn[k]] + 12, k == 0 ? 0.42f : 0.27f, 3.4f);
                // A rubber band over a shoe box
                foreach (int k in new[] { 0, 4 })
                {
                    float hz = NeonSounds.Hz(Roots[b] + (k == 0 ? 0 : 7) - 0);
                    for (int i = 0; i < Rate * 0.6f; i++) { float t = i / (float)Rate; Add(o, b * Bar + k * Step + i, (Sin(t * hz * (1 + 0.02 * Exp(-t * 30))) + 0.5f * Sin(t * hz * 2) * Exp(-t * 6) + 0.25f * Sin(t * hz * 3) * Exp(-t * 12)) * Exp(-t * 5) * Math.Min(1f, t * 400f) * (k == 0 ? 0.75f : 0.45f)); }
                }
            }
            return NeonSounds.Level(o, 0.75f);
        }

        static float[] Tunes()
        {
            var o = new float[Length];
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int at = Tune[k, 0] * Bar + Tune[k, 1] * Step, n = Tune[k, 3] * Step;
                if (Tune[k, 0] < 8) { Ting(o, at, Tune[k, 2], 0.75f, 5.5f); continue; }
                // Somebody blows into it: reeds, and never quite the same breath
                float hz = NeonSounds.Hz(Tune[k, 2] - 12); double p = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate; p += hz * (1 + 0.004 * Sin(t * 5) * Math.Min(1f, t * 2f)) / Rate; float s = 0f;
                    for (int h = 1; h <= 7; h++) s += Sin(p * h) / (h % 2 == 1 ? h : h * 1.7f);
                    Add(o, at + i, s * Math.Min(1f, t * 22f) * Math.Min(1f, (n - i) / 1800f) * (0.85f + 0.15f * Sin(t * 4.6)) * 0.36f);
                }
            }
            return NeonSounds.Level(o, 0.7f);
        }

        static float[] Drums()
        {
            var o = new float[Length]; var rng = new System.Random(8);
            for (int k = 0; k < Bars * 6; k++)
            {
                int s = k % 6;
                if (s == 0) for (int i = 0; i < Rate * 0.3f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, Sin(t * (78 + 30 * Exp(-t * 40))) * Exp(-t * 12) * Math.Min(1f, t * 900f) * 0.9f); }
                if (s == 2 || s == 4 || k % 12 == 11) { var lid = new NeonSounds.Ringing(Rate); for (int i = 0; i < Rate * 0.14f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, (0.6f * Sin(t * 236) * Exp(-t * 30) + lid.Run((float)rng.NextDouble() * 2f - 1f, 1300f, 1f) * Exp(-t * 36)) * Math.Min(1f, t * 1500f) * 0.5f); } }
                if (k % 24 == 23) Ting(o, k * Step, 79, 0.25f, 14f);
                var peas = new NeonSounds.Ringing(Rate); float loud = s % 2 == 0 ? 0.22f : 0.12f;
                for (int i = 0; i < Rate * 0.07f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, peas.Run((float)rng.NextDouble() * 2f - 1f, 5200f, 1.2f) * Math.Min(1f, t * 90f) * Exp(-t * 46) * loud); }
            }
            return NeonSounds.Level(o, 0.75f);
        }
    }
}
