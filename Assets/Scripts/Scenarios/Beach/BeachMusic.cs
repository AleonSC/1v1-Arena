using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Beach
{
    /// <summary>
    /// The hotel's band, made from nothing like all sounds here: a postcard's calypso. Eight bars in G at 112 beats a minute, in three layers
    /// that run together: a ukulele and a double bass; a marimba and a steel guitar that take turns; and, once it gets late, congas and a
    /// shaker.
    /// </summary>
    public sealed class BeachMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 4286, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        static readonly int[][] Chords = { new[] { 67, 71, 74, 79 }, new[] { 67, 71, 76, 79 }, new[] { 69, 72, 76, 79 }, new[] { 66, 69, 72, 74 }, new[] { 67, 71, 74, 79 }, new[] { 67, 72, 76, 79 }, new[] { 66, 69, 72, 74 }, new[] { 67, 71, 74, 79 } };
        static readonly int[] Roots = { 43, 40, 45, 38, 43, 36, 38, 43 };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 0, 74, 3 }, { 0, 3, 76, 3 }, { 0, 6, 74, 2 }, { 0, 10, 71, 2 }, { 0, 12, 74, 3 }, { 1, 0, 76, 3 }, { 1, 3, 74, 3 }, { 1, 6, 71, 5 }, { 1, 14, 72, 2 }, { 2, 0, 72, 3 }, { 2, 3, 76, 3 }, { 2, 6, 79, 2 }, { 2, 10, 76, 2 }, { 2, 12, 72, 3 }, { 3, 0, 69, 3 }, { 3, 3, 72, 3 }, { 3, 6, 74, 8 },
            { 4, 0, 79, 6 }, { 4, 6, 78, 2 }, { 4, 8, 79, 4 }, { 4, 12, 83, 4 }, { 5, 0, 84, 6 }, { 5, 6, 83, 2 }, { 5, 8, 79, 8 }, { 6, 0, 78, 6 }, { 6, 6, 76, 2 }, { 6, 8, 74, 4 }, { 6, 12, 72, 4 }, { 7, 0, 71, 6 }, { 7, 6, 74, 2 }, { 7, 8, 67, 6 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public BeachMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Strums), Task.Run(Tunes), Task.Run(Drums) };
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
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Beach music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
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

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/BeachPress).</summary>
        public static float[][] All() => new[] { Strums(), Tunes(), Drums() };

        static void Pluck(float[] o, int at, int note, float loud, float seconds, float bright)
        {
            float hz = NeonSounds.Hz(note); int n = (int)(Rate * seconds);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int k = 1; k <= 5; k++) s += Sin(t * hz * k * (1 + 0.0003 * k * k)) * Exp(-t * (2.2 + k * bright)) / k;
                Add(o, at + i, s * Math.Min(1f, t * 500f) * Math.Min(1f, (n - i) / 700f) * loud);
            }
        }

        static float[] Strums()
        {
            var o = new float[Length]; var rng = new System.Random(3);
            // Down, down, up, up, down, up
            int[] when = { 0, 4, 6, 10, 12, 14 }; bool[] down = { true, true, false, false, true, false };
            for (int b = 0; b < Bars; b++)
            {
                for (int k = 0; k < when.Length; k++)
                    for (int s = 0; s < 4; s++)
                        Pluck(o, b * Bar + when[k] * Step + (down[k] ? s : 3 - s) * 210 + rng.Next(60), Chords[b][s], (k == 1 || k == 4 ? 0.30f : 0.20f) * (down[k] ? 1f : 0.8f), 0.32f, 7f);
                int r = Roots[b];
                Pluck(o, b * Bar, r, 0.95f, 0.6f, 4f); Pluck(o, b * Bar + 6 * Step, r + 7, 0.6f, 0.3f, 4f); Pluck(o, b * Bar + 8 * Step, r + 7, 0.85f, 0.5f, 4f); Pluck(o, b * Bar + 12 * Step, r + 12, 0.6f, 0.4f, 4f);
            }
            return NeonSounds.Level(o, 0.8f);
        }

        static float[] Tunes()
        {
            var o = new float[Length];
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int at = Tune[k, 0] * Bar + Tune[k, 1] * Step, n = Tune[k, 3] * Step;
                float hz = NeonSounds.Hz(Tune[k, 2]);
                if (Tune[k, 0] < 4) // a marimba, in thirds
                    foreach (float down in new[] { 1f, 0.5f })
                        for (int i = 0; i < Rate / 2; i++) { float t = i / (float)Rate; Add(o, at + i, (Sin(t * hz * down) * Exp(-t * 8) + 0.30f * Sin(t * hz * down * 3.9) * Exp(-t * 26) + 0.10f * Sin(t * hz * down * 9.2) * Exp(-t * 60)) * Math.Min(1f, t * 900f) * Math.Min(1f, (Rate / 2 - i) / 900f) * (down < 1f ? 0.30f : 0.6f)); }
                else // a steel guitar: it slides up to every note
                {
                    double p = 0;
                    for (int i = 0; i < n + 3000; i++) { float t = i / (float)Rate; p += hz * (1 - 0.09 * Exp(-t * 16) + 0.007 * Sin(t * 5.2) * Math.Min(1f, t * 3f)) / Rate; Add(o, at + i, (Sin(p) + 0.45f * Sin(p * 2) * Exp(-t * 2) + 0.22f * Sin(p * 3) * Exp(-t * 3)) * Math.Min(1f, t * 60f) * (i > n ? 1f - (i - n) / 3000f : 1f) * Exp(-t * 0.9) * 0.42f); }
                }
            }
            return NeonSounds.Level(o, 0.75f);
        }

        static float[] Drums()
        {
            var o = new float[Length]; var rng = new System.Random(8);
            // Congas: 1 low, 2 high, 3 a slap
            int[] skins = { 1, 0, 2, 3, 0, 0, 2, 2, 1, 0, 2, 3, 0, 1, 2, 2 };
            for (int k = 0; k < Bars * 16; k++)
            {
                int kind = skins[k % 16];
                if (kind > 0)
                {
                    float hz = kind == 1 ? 196f : 294f; var skin = new NeonSounds.Ringing(Rate);
                    for (int i = 0; i < Rate * 0.18f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, (Sin(t * hz * (1 + 0.10 * Exp(-t * 70))) * Exp(-t * (kind == 3 ? 44 : 19)) + (kind == 3 ? 0.9f * skin.Run((float)rng.NextDouble() * 2f - 1f, 1700f, 1.6f) * Exp(-t * 40) : 0f)) * Math.Min(1f, t * 1500f) * (k % 4 == 0 ? 0.6f : 0.42f)); }
                }
                var beads = new NeonSounds.Ringing(Rate); float loud = k % 4 == 2 ? 0.30f : 0.15f;
                for (int i = 0; i < Rate * 0.07f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, beads.Run((float)rng.NextDouble() * 2f - 1f, 5800f, 1.1f) * Math.Min(1f, t * 90f) * Exp(-t * 46) * loud); }
            }
            return NeonSounds.Level(o, 0.75f);
        }
    }
}
