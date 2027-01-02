using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Giants
{
    /// <summary>
    /// What the stand has brought along, made from nothing like all sounds here: big drums and claps, a brass band, and everybody who sings along.
    /// Sixteen bars in E minor at 124 beats a minute, in three layers that run together. The later it is in a turn, the more of them join in.
    /// </summary>
    public sealed class GiantsMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 3871, Bar = Step * 16, Bars = 16, Length = Bar * Bars, Layers = 3;
        static readonly int[] Roots = { 40, 40, 36, 38, 40, 40, 36, 38, 45, 45, 40, 40, 36, 38, 40, 40 };
        static readonly int[][] Chords = { new[] { 64, 67, 71 }, new[] { 64, 67, 71 }, new[] { 64, 67, 72 }, new[] { 62, 66, 69 }, new[] { 64, 67, 71 }, new[] { 64, 67, 71 }, new[] { 64, 67, 72 }, new[] { 62, 66, 69 }, new[] { 64, 69, 72 }, new[] { 64, 69, 72 }, new[] { 64, 67, 71 }, new[] { 64, 67, 71 }, new[] { 64, 67, 72 }, new[] { 62, 66, 69 }, new[] { 64, 67, 71 }, new[] { 64, 67, 71 } };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 0, 64, 6 }, { 0, 6, 67, 2 }, { 0, 8, 71, 6 }, { 0, 14, 69, 2 }, { 1, 0, 67, 4 }, { 1, 4, 66, 4 }, { 1, 8, 64, 8 }, { 2, 0, 60, 6 }, { 2, 6, 64, 2 }, { 2, 8, 67, 8 }, { 3, 0, 66, 6 }, { 3, 6, 69, 2 }, { 3, 8, 66, 4 }, { 3, 12, 62, 4 },
            { 4, 0, 64, 6 }, { 4, 6, 67, 2 }, { 4, 8, 71, 6 }, { 4, 14, 74, 2 }, { 5, 0, 76, 8 }, { 5, 8, 71, 8 }, { 6, 0, 72, 6 }, { 6, 6, 71, 2 }, { 6, 8, 67, 8 }, { 7, 0, 69, 8 }, { 7, 8, 66, 8 },
            { 8, 0, 72, 6 }, { 8, 6, 71, 2 }, { 8, 8, 69, 8 }, { 9, 0, 72, 4 }, { 9, 4, 71, 4 }, { 9, 8, 69, 8 }, { 10, 0, 71, 6 }, { 10, 6, 69, 2 }, { 10, 8, 67, 8 }, { 11, 0, 71, 4 }, { 11, 4, 69, 4 }, { 11, 8, 67, 8 },
            { 12, 0, 67, 6 }, { 12, 6, 69, 2 }, { 12, 8, 72, 8 }, { 13, 0, 74, 6 }, { 13, 6, 72, 2 }, { 13, 8, 69, 8 }, { 14, 0, 71, 4 }, { 14, 4, 67, 4 }, { 14, 8, 64, 8 }, { 15, 0, 64, 12 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public GiantsMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Drums), Task.Run(Brass), Task.Run(Song) };
        }

        /// <summary>how: 0 a turn has just begun, to 1: it's nearly over. quiet: nobody plays.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Giants music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.6f);
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.4f : 1.2f));
            float v = 0.36f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.55f, 1f, up);
            layers[1].volume = v * up * Mathf.Clamp01(0.45f + heat * 1.4f);
            layers[2].volume = v * up * Mathf.Clamp01(heat * 1.8f - 0.55f);
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static void Add(float[] o, int at, float v) => o[(at % Length + Length) % Length] += v;

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/GiantsPress).</summary>
        public static float[][] All() => new[] { Drums(), Brass(), Song() };

        static float[] Drums()
        {
            var o = new float[Length]; var rng = new System.Random(6);
            float Hiss() => (float)rng.NextDouble() * 2f - 1f;
            void Big(int at, float loud, float hz) { for (int i = 0; i < Rate * 0.55f; i++) { float t = i / (float)Rate; Add(o, at + i, (Sin(t * hz * (1f + 0.5f * Exp(-t * 26f))) * Exp(-t * 7.5f) + 0.25f * Hiss() * Exp(-t * 90f)) * Math.Min(1f, t * 700f) * loud); } }
            void Clap(int at, float loud)
            {
                // Forty pairs of hands that nearly manage it together
                for (int k = 0; k < 14; k++) { int off = (int)(Rate * 0.028f * rng.NextDouble()); var h = new NeonSounds.Ringing(Rate); float hz = 1100f + 1300f * (float)rng.NextDouble(); for (int i = 0; i < Rate * 0.09f; i++) { float t = i / (float)Rate; Add(o, at + off + i, h.Run(Hiss(), hz, 1.6f) * Exp(-t * 55f) * Math.Min(1f, t * 2500f) * loud * 0.22f); } }
            }
            void Rattle(int at, float loud) { var s = new NeonSounds.Ringing(Rate); for (int i = 0; i < Rate * 0.10f; i++) { float t = i / (float)Rate; Add(o, at + i, (s.Run(Hiss(), 2600f, 1f) + 0.6f * Sin(t * 215f) * Exp(-t * 30f)) * Exp(-t * 34f) * Math.Min(1f, t * 1500f) * loud); } }
            for (int b = 0; b < Bars; b++)
            {
                int at = b * Bar;
                foreach (int s in new[] { 0, 6, 8 }) Big(at + s * Step, s == 6 ? 0.55f : 0.95f, s == 8 ? 66f : 58f);
                if (b % 4 == 3) foreach (int s in new[] { 10, 12, 13, 14 }) Big(at + s * Step, 0.6f, 84f + s * 3f);
                foreach (int s in b % 4 == 3 ? new[] { 4 } : new[] { 4, 12, 14 }) Clap(at + s * Step, s == 14 ? 0.7f : 1f);
                for (int s = 0; s < 16; s++) Rattle(at + s * Step, s % 4 == 2 ? 0.20f : s % 2 == 0 ? 0.12f : 0.07f);
            }
            return NeonSounds.Level(o, 0.85f);
        }

        /// <summary>Lips on metal: it opens when it's blown.</summary>
        static void Blow(float[] o, int at, float hz, float lasts, float loud, float bright)
        {
            var tube = new NeonSounds.Ringing(Rate); double p = 0; int n = (int)(Rate * lasts);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, open = Math.Min(1f, t * 30f) * (0.55f + 0.45f * Exp(-t * 7f)), gone = Math.Min(1f, (n - i) / 1400f);
                p += hz * (1f - 0.03f * Exp(-t * 60f) + 0.004f * Sin(t * 5.2f) * Math.Min(1f, t * 3f)) / Rate;
                Add(o, at + i, tube.Run(NeonSounds.Saw(p) + 0.6f * NeonSounds.Saw(p * 1.004 + 0.3), hz * (1.6f + bright * open), 1.1f, true) * Math.Min(1f, t * 60f) * gone * loud);
            }
        }

        static float[] Brass()
        {
            var o = new float[Length]; float six = Step / (float)Rate;
            for (int b = 0; b < Bars; b++)
            {
                int at = b * Bar;
                foreach (int s in new[] { 0, 3, 6, 8, 11, 14 }) Blow(o, at + s * Step, NeonSounds.Hz(Roots[b] + (s == 14 ? 7 : s == 11 ? 12 : 0)), six * (s == 0 || s == 8 ? 2.6f : 1.6f), 0.55f, 3.5f);
                foreach (int s in b % 2 == 0 ? new[] { 4, 7, 12 } : new[] { 4, 7, 10, 12, 14 }) foreach (int note in Chords[b]) Blow(o, at + s * Step, NeonSounds.Hz(note), six * (s == 12 ? 2.2f : 1.3f), 0.20f, 4.5f);
            }
            return NeonSounds.Level(o, 0.75f);
        }

        /// <summary>A whole stand, without words.</summary>
        static float[] Song()
        {
            var o = new float[Length]; const int many = 16;
            var dice = new System.Random(3); var off = new float[many]; var late = new int[many]; var at = new double[many];
            for (int i = 0; i < many; i++) { off[i] = (float)Math.Pow(2, (dice.NextDouble() - 0.5) * 0.045) * (i % 3 == 0 ? 1f : i % 3 == 1 ? 0.5f : 0.5f); late[i] = (int)(Rate * 0.045 * dice.NextDouble()); }
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int from = Tune[k, 0] * Bar + Tune[k, 1] * Step, n = Tune[k, 3] * Step; float hz = NeonSounds.Hz(Tune[k, 2]);
                for (int i = 0; i < n + 1500; i++)
                {
                    float t = i / (float)Rate, s = 0f;
                    for (int v = 0; v < many; v++) { if (i < late[v] || i > n - 300 + late[v]) continue; at[v] += hz * off[v] * (1f - 0.05f * Exp(-t * 14f) + 0.006f * Sin(t * 5f + v * 0.3)) / Rate; s += NeonSounds.Saw(at[v]) * Math.Min(1f, (i - late[v]) / 900f) * Math.Min(1f, (n - 300 + late[v] - i) / 900f + 0.001f); }
                    s = s / many + 0.05f * ((float)dice.NextDouble() * 2f - 1f);
                    Add(o, from + i, a.Run(s, 620f, 2.6f) + 0.55f * b.Run(s, 1080f, 3f));
                }
            }
            return NeonSounds.Level(o, 0.7f);
        }
    }
}
