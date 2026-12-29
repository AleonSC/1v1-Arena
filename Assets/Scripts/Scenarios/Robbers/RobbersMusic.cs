using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Robbers
{
    /// <summary>
    /// The band, made from nothing like all sounds here: a caper from the sixties. Eight bars in C minor that swing at 126 beats a minute, in
    /// three layers that run together. A bass that tiptoes, and fingers that snap; a vibraphone and a muted trumpet that are up to
    /// something; and once somebody is after you, bongos and brass.
    /// </summary>
    public sealed class RobbersMusic
    {
        // Three to a beat: that's what swings
        const int Rate = 32000, Step = 5080, Bar = Step * 12, Bars = 8, Length = Bar * Bars, Layers = 3;
        static readonly int[] Walk = { 36, 39, 41, 42, 43, 42, 41, 39, 44, 48, 46, 44, 43, 47, 50, 41, 36, 39, 41, 42, 43, 46, 48, 42, 44, 43, 42, 41, 43, 38, 35, 31 };
        static readonly int[][] Chords = { new[] { 60, 63, 69, 74 }, new[] { 60, 63, 69, 74 }, new[] { 60, 66, 68, 72 }, new[] { 59, 65, 68, 74 }, new[] { 60, 63, 69, 74 }, new[] { 60, 63, 69, 75 }, new[] { 60, 66, 68, 72 }, new[] { 59, 65, 68, 71 } };
        /// <summary>Bar, step, note, how many steps.</summary>
        static readonly int[,] Tune =
        {
            { 0, 5, 67, 1 }, { 0, 6, 66, 2 }, { 0, 8, 67, 4 }, { 1, 0, 72, 2 }, { 1, 2, 70, 1 }, { 1, 3, 67, 5 }, { 2, 5, 68, 1 }, { 2, 6, 67, 2 }, { 2, 8, 68, 4 }, { 3, 0, 71, 2 }, { 3, 2, 74, 1 }, { 3, 3, 67, 6 },
            { 4, 5, 67, 1 }, { 4, 6, 66, 2 }, { 4, 8, 67, 3 }, { 4, 11, 72, 1 }, { 5, 0, 75, 2 }, { 5, 2, 74, 1 }, { 5, 3, 72, 4 }, { 5, 8, 70, 1 }, { 5, 9, 67, 3 }, { 6, 0, 68, 2 }, { 6, 2, 66, 1 }, { 6, 3, 65, 4 }, { 6, 8, 63, 1 }, { 6, 9, 62, 3 }, { 7, 0, 60, 6 }, { 7, 9, 59, 2 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public RobbersMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Sneaks), Task.Run(Schemes), Task.Run(Chases) };
        }

        /// <summary>how: 0 nobody suspects a thing, to 1: run. quiet: it is over, or hasn't begun.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Robbers music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 2.2f : 0.35f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 1.1f));
            float v = 0.36f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.75f, 1f, up);
            layers[1].volume = v * up * Mathf.Lerp(0.85f, 0.55f, heat);
            layers[2].volume = v * up * heat;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);
        static void Add(float[] o, int at, float v) => o[(at % Length + Length) % Length] += v;
        static float[] Level(float[] o, float to) => NeonSounds.Level(o, to);

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/RobbersPress).</summary>
        public static float[][] All() => new[] { Sneaks(), Schemes(), Chases() };

        static void Pluck(float[] o, int at, int note, float loud)
        {
            float hz = NeonSounds.Hz(note);
            int n = (int)(Rate * 0.55f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int k = 1; k <= 5; k++) s += Sin(t * hz * k * (1 + 0.0004 * k * k)) * Exp(-t * (3.2 + k * 3.4)) / k;
                Add(o, at + i, s * Math.Min(1f, t * 260f) * Math.Min(1f, (n - i) / 900f) * loud + (i < 200 ? 0.10f * loud * Sin(t * 900) * (1 - i / 200f) : 0f));
            }
        }

        static void Brush(float[] o, int at, float seconds, float loud, float hz, float sharp, System.Random rng)
        {
            var band = new NeonSounds.Ringing(Rate);
            for (int i = 0; i < Rate * seconds; i++) { float t = i / (float)Rate; Add(o, at + i, band.Run((float)rng.NextDouble() * 2f - 1f, hz, sharp) * Exp(-t * 5f / seconds) * Math.Min(1f, t * 500f) * loud); }
        }

        static float[] Sneaks()
        {
            var o = new float[Length]; var rng = new System.Random(5);
            for (int k = 0; k < Walk.Length; k++) { Pluck(o, k * Step * 3, Walk[k], 0.9f); if (k % 8 == 7) Pluck(o, k * Step * 3 + Step * 2, Walk[(k + 1) % Walk.Length] - 1, 0.45f); }
            for (int b = 0; b < Bars * 4; b++)
            {
                int at = b * Step * 3;
                if (b % 2 == 1) { Brush(o, at - 260, 0.030f, 0.5f, 2300f, 4f, rng); Brush(o, at, 0.09f, 1.1f, 1750f, 4.5f, rng); } // fingers
                Brush(o, at, 0.10f, 0.10f, 5000f, 1f, rng);
                if (b % 2 == 1) Brush(o, at + Step * 2, 0.07f, 0.08f, 5000f, 1f, rng);
            }
            return Level(o, 0.85f);
        }

        static float[] Schemes()
        {
            var o = new float[Length];
            for (int k = 0; k < Tune.GetLength(0); k++)
            {
                int at = Tune[k, 0] * Bar + Tune[k, 1] * Step, n = (int)(Tune[k, 3] * Step * 0.92f);
                float hz = NeonSounds.Hz(Tune[k, 2]);
                if (Tune[k, 0] < 4) // vibraphone
                    for (int i = 0; i < n + Rate / 2; i++) { float t = i / (float)Rate; Add(o, at + i, (Sin(t * hz) * Exp(-t * 3) + 0.28f * Sin(t * hz * 4) * Exp(-t * 9) + 0.08f * Sin(t * hz * 9.9) * Exp(-t * 26)) * (0.8f + 0.2f * Sin(t * 5.6)) * Math.Min(1f, t * 700f) * (i > n ? Exp(-(i - n) / (Rate * 0.07)) : 1f) * 0.8f); }
                else // a trumpet with a hat over it
                {
                    var hat = new NeonSounds.Ringing(Rate); var tin = new NeonSounds.Ringing(Rate); double p = 0;
                    for (int i = 0; i < n + 1600; i++) { float t = i / (float)Rate; p += hz * (1 + 0.006 * Sin(t * 5.4) * Math.Min(1f, t * 4f)) / Rate; float s = NeonSounds.Saw(p); Add(o, at + i, (hat.Run(s, 1350f, 3.2f) + 0.6f * tin.Run(s, 2600f, 4f)) * Math.Min(1f, t * 45f) * (i > n ? 1f - (i - n) / 1600f : 1f) * 0.55f); }
                }
            }
            // An organ far back, off the beat
            for (int b = 0; b < Bars; b++)
                foreach (int note in Chords[b])
                    foreach (int s in new[] { 5, 11 })
                    {
                        float hz = NeonSounds.Hz(note);
                        for (int i = 0; i < Step; i++) { float t = i / (float)Rate; Add(o, b * Bar + s * Step + i, (Sin(t * hz) + 0.4f * Sin(t * hz * 2) + 0.2f * Sin(t * hz * 3)) * Math.Min(1f, t * 200f) * Math.Min(1f, (Step - i) / 700f) * 0.055f); }
                    }
            return Level(o, 0.8f);
        }

        static float[] Chases()
        {
            var o = new float[Length]; var rng = new System.Random(9);
            // Bongos, high (1) and low (2), by step
            int[] skins = { 2, 0, 1, 1, 0, 1, 2, 1, 1, 1, 0, 2 };
            for (int k = 0; k < Bars * 12; k++)
            {
                int kind = k % 48 > 41 ? 1 + k % 2 : skins[k % 12];
                if (kind == 0) continue;
                float hz = kind == 1 ? 415f : 268f;
                for (int i = 0; i < Rate * 0.16f; i++) { float t = i / (float)Rate; Add(o, k * Step + i, Sin(t * hz * (1 + 0.12 * Exp(-t * 60))) * Exp(-t * 26) * Math.Min(1f, t * 1500f) * (k % 3 == 0 ? 0.55f : 0.36f)); }
                if (k % 3 != 1) Brush(o, k * Step, 0.09f, 0.16f, 6200f, 1f, rng);
            }
            // The brass
            int[][] stabs = { new[] { 0, 2 }, new[] { 5, 1 }, new[] { 8, 3 } }, more = { new[] { 2, 1 }, new[] { 5, 1 }, new[] { 6, 5 } };
            for (int b = 0; b < Bars; b++)
                foreach (var s in b % 2 == 0 ? stabs : more)
                    foreach (int note in Chords[b])
                    {
                        float hz = NeonSounds.Hz(note); int n = s[1] * Step; var mouth = new NeonSounds.Ringing(Rate); double p = note * 0.13;
                        for (int i = 0; i < n; i++) { float t = i / (float)Rate; p += hz * (1 - 0.03 * Exp(-t * 40)) / Rate; Add(o, b * Bar + s[0] * Step + i, mouth.Run(NeonSounds.Saw(p), 700f + 2600f * Exp(-t * 7), 1.1f, true) * Math.Min(1f, t * 120f) * Math.Min(1f, (n - i) / 900f) * 0.16f); }
                    }
            // A baritone sax under the bass
            for (int k = 0; k < Walk.Length; k++)
            {
                float hz = NeonSounds.Hz(Walk[k]); var reed = new NeonSounds.Ringing(Rate); double p = 0; int n = (int)(Step * (k % 4 == 3 ? 2.6f : 1.5f));
                for (int i = 0; i < n; i++) { float t = i / (float)Rate; p += hz / Rate; Add(o, k * Step * 3 + i, reed.Run(NeonSounds.Saw(p) + 0.6f * NeonSounds.Saw(p * 2.004), 620f, 1.8f, true) * Math.Min(1f, t * 90f) * Math.Min(1f, (n - i) / 900f) * 0.20f); }
            }
            return Level(o, 0.85f);
        }
    }
}
