using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Dibs
{
    /// <summary>
    /// Two pieces, made from nothing like all sounds here. In the shop, what comes out of the ceiling of every supermarket: a slow bossa nova on
    /// an electric organ. Once Mom has paid, the film's own music, in D minor at 140 beats a minute: strings that saw away, and then drums and
    /// brass, the nearer somebody is to the car.
    /// </summary>
    public sealed class DibsMusic
    {
        const int Rate = 32000, Bars = 8, Layers = 3;
        // Four to a beat
        const int Slow = 4615, Fast = 3428, ShopLength = Slow * 16 * Bars, Length = Fast * 16 * Bars;
        static readonly int[][] Aisles = { new[] { 60, 64, 67, 71 }, new[] { 60, 64, 67, 71 }, new[] { 57, 60, 64, 67 }, new[] { 57, 60, 64, 67 }, new[] { 62, 65, 69, 72 }, new[] { 62, 65, 69, 72 }, new[] { 59, 62, 65, 69 }, new[] { 59, 62, 65, 69 } };
        static readonly int[] Low = { 36, 36, 33, 33, 38, 38, 43, 43 }, Roots = { 38, 34, 41, 36, 38, 34, 31, 33 };
        static readonly int[][] Run = { new[] { 62, 65, 69 }, new[] { 62, 65, 70 }, new[] { 60, 65, 69 }, new[] { 60, 64, 67 }, new[] { 62, 65, 69 }, new[] { 62, 65, 70 }, new[] { 62, 67, 70 }, new[] { 61, 64, 69 } };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 0, 79, 6 }, { 0, 6, 76, 4 }, { 0, 12, 74, 4 }, { 1, 0, 76, 10 }, { 2, 0, 72, 6 }, { 2, 6, 76, 4 }, { 2, 12, 79, 4 }, { 3, 0, 81, 10 }, { 4, 0, 77, 6 }, { 4, 6, 74, 4 }, { 4, 12, 72, 4 }, { 5, 0, 74, 8 }, { 5, 10, 77, 4 },
            { 6, 0, 76, 6 }, { 6, 6, 74, 4 }, { 6, 12, 71, 4 }, { 7, 0, 74, 6 }, { 7, 8, 71, 6 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, shop, chase;
        bool on;

        public DibsMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Ceiling), Task.Run(Strings), Task.Run(Drums) };
        }

        /// <summary>The next round begins in the shop again.</summary>
        public void Reset() { chase = heat = 0f; }

        /// <summary>how: 0 the car is far away, to 1: somebody is all but there. quiet: it is over.</summary>
        public void Draw(bool shopping, float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                double when = AudioSettings.dspTime + 0.1;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { var v = work[i].Result; clips[i] = AudioClip.Create("Dibs music " + i, v.Length, 1, Rate, false); clips[i].SetData(v, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i]; layers[i].PlayScheduled(when);
                }
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.5f);
            shop = Mathf.MoveTowards(shop, shopping && !quiet ? 1f : 0f, dt * (shopping ? 1f : 4f));
            float was = chase; chase = Mathf.MoveTowards(chase, !shopping && !quiet ? 1f : 0f, dt * (quiet ? 0.8f : 3f));
            if (was <= 0f && chase > 0f) { layers[1].timeSamples = 0; layers[2].timeSamples = 0; } // it starts with the doors, on the first beat
            float all = Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = 0.24f * all * shop;
            layers[1].volume = 0.34f * all * chase;
            layers[2].volume = 0.38f * all * chase * (0.45f + 0.55f * heat);
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static void Add(float[] o, int at, float v) => o[(at % o.Length + o.Length) % o.Length] += v;

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/DibsPress).</summary>
        public static float[][] All() => new[] { Ceiling(), Strings(), Drums() };

        static float[] Ceiling()
        {
            var o = new float[ShopLength]; var rng = new System.Random(5);
            int[] comp = { 0, 3, 6, 10, 13 };
            for (int b = 0; b < Bars; b++)
            {
                foreach (int k in comp) // soft chords
                    foreach (int note in Aisles[b])
                    {
                        float hz = NeonSounds.Hz(note);
                        for (int i = 0; i < Rate * 0.26f; i++) { float t = i / (float)Rate; Add(o, (b * 16 + k) * Slow + i, (Sin(t * hz) + 0.3f * Sin(t * hz * 2)) * Math.Min(1f, t * 200f) * Exp(-t * 9f) * 0.13f); }
                    }
                foreach (int k in new[] { 0, 6, 8, 14 }) // the bass
                {
                    float hz = NeonSounds.Hz(Low[b] + (k == 6 || k == 8 ? 7 : 0));
                    for (int i = 0; i < Rate * 0.4f; i++) { float t = i / (float)Rate; Add(o, (b * 16 + k) * Slow + i, (Sin(t * hz) + 0.4f * Sin(t * hz * 2) * Exp(-t * 8f)) * Math.Min(1f, t * 150f) * Exp(-t * 5f) * 0.42f); }
                }
                for (int k = 0; k < 16; k += 2) // a shaker
                {
                    var bead = new NeonSounds.Ringing(Rate);
                    for (int i = 0; i < Rate * 0.05f; i++) { float t = i / (float)Rate; Add(o, (b * 16 + k) * Slow + i, bead.Run((float)rng.NextDouble() * 2f - 1f, 6500f, 1f) * Math.Min(1f, t * 120f) * Exp(-t * 60f) * (k % 4 == 2 ? 0.20f : 0.11f)); }
                }
            }
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int at = (Tune[k, 0] * 16 + Tune[k, 1]) * Slow, n = Tune[k, 3] * Slow; float hz = NeonSounds.Hz(Tune[k, 2]);
                for (int i = 0; i < n; i++) { float t = i / (float)Rate, left = (n - i) / (float)Rate; double w = t * hz * (1 + 0.0015 * Sin(t * 5.8)); Add(o, at + i, (Sin(w) + 0.35f * Sin(w * 2) + 0.2f * Sin(w * 3)) * Math.Min(1f, t * 60f) * Math.Min(1f, left * 25f) * 0.20f); }
            }
            // It comes from a small loudspeaker
            var box = new NeonSounds.Ringing(Rate);
            for (int i = 0; i < o.Length; i++) o[i] = 0.55f * o[i] + 0.8f * box.Run(o[i], 1100f, 0.7f);
            return NeonSounds.Level(o, 0.75f);
        }

        static float[] Strings()
        {
            var o = new float[Length];
            int[] way = { 0, 0, 1, 0, 2, 0, 1, 0, 0, 0, 1, 0, 2, 1, 2, 1 };
            for (int k = 0; k < Bars * 16; k++)
            {
                int b = k / 16; bool loud = k % 16 == 0 || k % 16 == 6 || k % 16 == 12;
                foreach (int up in new[] { 0, -12 })
                {
                    float hz = NeonSounds.Hz(Run[b][way[k % 16]] + up); var bow = new NeonSounds.Ringing(Rate);
                    for (int i = 0; i < Fast * 1.1f; i++) { float t = i / (float)Rate; Add(o, k * Fast + i, bow.Run(NeonSounds.Saw(t * hz) + NeonSounds.Saw(t * hz * 1.006) + NeonSounds.Saw(t * hz * 0.995), 900f + 2200f * Exp(-t * 22f), 0.8f, true) * Math.Min(1f, t * 260f) * Exp(-t * (loud ? 13f : 22f)) * (loud ? 0.30f : 0.18f)); }
                }
            }
            for (int b = 0; b < Bars; b++) // basses hold the floor
            {
                float hz = NeonSounds.Hz(Roots[b]); var low = new NeonSounds.Ringing(Rate); int n = Fast * 16;
                for (int i = 0; i < n; i++) { float t = i / (float)Rate; Add(o, b * n + i, low.Run(NeonSounds.Saw(t * hz) + NeonSounds.Saw(t * hz * 1.004), 420f, 0.8f, true) * Math.Min(1f, t * 30f) * Math.Min(1f, (n - i) / 900f) * 0.26f); }
            }
            return NeonSounds.Level(o, 0.8f);
        }

        static float[] Drums()
        {
            var o = new float[Length]; var rng = new System.Random(9);
            int[] big = { 1, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1, 0, 0, 1, 1 };
            for (int k = 0; k < Bars * 16; k++)
            {
                int s = k % 16;
                if (big[s] > 0) // large drums
                    for (int i = 0; i < Rate * 0.30f; i++) { float t = i / (float)Rate; Add(o, k * Fast + i, (Sin(t * (s % 8 == 0 ? 74 : 104) * (0.6 + 0.5 * Exp(-t * 22))) * Exp(-t * 11f) + 0.3f * ((float)rng.NextDouble() * 2f - 1f) * Exp(-t * 90f)) * (s == 0 || s == 8 ? 0.95f : 0.62f)); }
                if (s == 4 || s == 12) { var skin = new NeonSounds.Ringing(Rate); for (int i = 0; i < Rate * 0.18f; i++) { float t = i / (float)Rate; Add(o, k * Fast + i, skin.Run((float)rng.NextDouble() * 2f - 1f, 2100f, 0.8f) * Exp(-t * 24f) * 0.75f); } }
                var bead = new NeonSounds.Ringing(Rate);
                for (int i = 0; i < Rate * 0.04f; i++) { float t = i / (float)Rate; Add(o, k * Fast + i, bead.Run((float)rng.NextDouble() * 2f - 1f, 7500f, 1f) * Exp(-t * 95f) * (s % 4 == 0 ? 0.22f : 0.12f)); }
            }
            // Brass: two short ones and a long one
            for (int b = 0; b < Bars; b += 2)
                foreach (var (at, last) in new[] { (0, 2), (3, 2), (6, 10) })
                    foreach (int note in new[] { Roots[b] + 12, Run[b][0], Run[b][1], Run[b][2] })
                    {
                        float hz = NeonSounds.Hz(note); var horn = new NeonSounds.Ringing(Rate); int n = last * Fast;
                        for (int i = 0; i < n; i++) { float t = i / (float)Rate; Add(o, (b * 16 + at) * Fast + i, horn.Run(NeonSounds.Saw(t * hz), 500f + 1900f * Math.Min(1f, t * 14f) * Exp(-t * 1.6f), 0.9f, true) * Math.Min(1f, t * 60f) * Math.Min(1f, (n - i) / 1500f) * 0.17f); }
                    }
            return NeonSounds.Level(o, 0.85f);
        }
    }
}
