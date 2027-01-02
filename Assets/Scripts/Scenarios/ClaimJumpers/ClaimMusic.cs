using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// The music, made from nothing like all sounds here: a gold rush, but far out. Eight bars in E minor at 100 beats a minute, in
    /// two layers that run together. Slow strings and a twanging guitar always play; bass, drums and a gallop come up when it gets
    /// tight. It is worked out on another thread, and starts when it is ready.
    /// </summary>
    public sealed class ClaimMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 4800, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 40, 40, 36, 38, 40, 43, 45, 47 };
        static readonly int[][] Chords = { new[] { 52, 55, 59, 64 }, new[] { 52, 55, 59, 66 }, new[] { 48, 55, 60, 64 }, new[] { 50, 57, 62, 66 }, new[] { 52, 55, 59, 64 }, new[] { 55, 59, 62, 67 }, new[] { 57, 60, 64, 69 }, new[] { 54, 59, 63, 69 } };
        static Task<float[][]> work;
        static readonly AudioClip[] clips = new AudioClip[2];

        readonly AudioSource[] layers = new AudioSource[2];
        float heat, up;
        bool on;

        public ClaimMusic(GameObject host)
        {
            for (int i = 0; i < 2; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = Task.Run(Make);
        }

        /// <summary>how: 0 calm to 1 fierce. quiet: it is over, or hasn't begun.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                if (work == null || !work.IsCompleted || work.IsFaulted) return;
                for (int i = 0; i < 2; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Claim Jumpers " + i, Length, 1, Rate, false); clips[i].SetData(work.Result[i], 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.7f : 0.25f));
            up = Mathf.MoveTowards(up, quiet ? 0.35f : 1f, dt * 0.9f);
            float v = 0.32f * up * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v;
            layers[1].volume = v * heat;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        static float Exp(float v) => (float)Math.Exp(v);

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;

        /// <summary>A plucked string: a burst of noise that goes round and round, and loses its edge.</summary>
        static void Pluck(float[] o, int at, int note, float loud, float ring, float bright, int seed, float bend = 0f)
        {
            float hz = Hz(note);
            int n = (int)(Rate * ring), size = (int)(Rate / hz);
            float part = Rate / hz - size;
            var rng = new System.Random(seed * 131 + note);
            var s = new float[size + 1];
            float last = 0f;
            for (int i = 0; i < s.Length; i++) { last += (((float)rng.NextDouble() * 2f - 1f) - last) * bright; s[i] = last; }
            // Struck near the bridge
            var t = (float[])s.Clone();
            int off = size / 7;
            for (int i = 0; i < s.Length; i++) s[i] = t[i] - 0.7f * t[(i + off) % s.Length];
            int p = 0; float keep = (float)Math.Pow(0.001, 1.0 / (hz * ring)), all = 0f;
            for (int i = 0; i < n; i++)
            {
                int q = (p + 1) % s.Length;
                float v = s[p] * (1f - part) + s[q] * part;
                s[p] = (s[p] * 0.62f + s[q] * 0.38f) * keep;
                p = q;
                // An amplifier with its tremolo on
                float wob = 0.72f + 0.28f * (float)Math.Sin(i * 2 * Math.PI * 5.5 / Rate), end = Math.Min(1f, (n - i) / 900f);
                all += (v - all) * 0.55f;
                Add(o, at + i, all * loud * wob * end);
            }
        }

        static void Drum(float[] o, int at, float from, float to, float fall, float noise, float loud, int seed)
        {
            var rng = new System.Random(seed);
            double phase = 0; float low = 0f;
            for (int i = 0; i < Rate * 0.5f; i++)
            {
                float t = i / (float)Rate;
                phase += (to + (from - to) * Exp(-t * 32f)) / Rate;
                low += (((float)rng.NextDouble() * 2f - 1f) - low) * 0.45f;
                Add(o, at + i, ((float)Math.Sin(phase * 2 * Math.PI) * Exp(-t * fall) + low * noise * Exp(-t * fall * 1.7f)) * loud * Math.Min(1f, i / 30f));
            }
        }

        internal static float[][] Make()
        {
            float[] calm = new float[Length], fierce = new float[Length];
            // Strings: every note three times, a hair apart
            for (int b = 0; b < Bars; b++)
                foreach (int note in Chords[b])
                    for (int v = -1; v <= 1; v++)
                    {
                        double phase = v * 0.31 + note * 0.17; float low = 0f, two = 0f;
                        int n = Bar + Step * 5;
                        float hz = Hz(note) * (1f + v * 0.0028f);
                        for (int i = 0; i < n; i++)
                        {
                            phase += hz / Rate;
                            float env = Math.Min(1f, i / (Step * 4f)) * Math.Min(1f, (n - i) / (Step * 5f)), cut = 0.035f + 0.03f * (float)Math.Sin(i * 2 * Math.PI / Bar - 1.2);
                            low += (ClaimAudio.Saw(phase) - low) * cut; two += (low - two) * cut * 2f;
                            Add(calm, b * Bar + i, two * env * 0.13f);
                        }
                    }
            // The guitar: note, step of sixteen, bar
            int[,] tune =
            {
                { 0, 0, 52 }, { 0, 6, 55 }, { 0, 8, 59 }, { 0, 12, 57 }, { 0, 14, 55 }, { 1, 0, 52 }, { 1, 8, 50 }, { 1, 11, 52 },
                { 2, 0, 48 }, { 2, 6, 52 }, { 2, 8, 55 }, { 2, 12, 60 }, { 3, 0, 59 }, { 3, 4, 57 }, { 3, 8, 54 }, { 3, 14, 50 },
                { 4, 0, 52 }, { 4, 6, 59 }, { 4, 8, 64 }, { 4, 12, 62 }, { 4, 14, 59 }, { 5, 0, 62 }, { 5, 8, 59 }, { 5, 11, 55 },
                { 6, 0, 57 }, { 6, 4, 60 }, { 6, 8, 64 }, { 6, 12, 60 }, { 7, 0, 59 }, { 7, 6, 57 }, { 7, 8, 54 }, { 7, 12, 51 },
            };
            for (int k = 0; k < tune.GetLength(0); k++) Pluck(calm, tune[k, 0] * Bar + tune[k, 1] * Step, tune[k, 2], 1.0f, tune[k, 1] == 0 ? 2.2f : 1.3f, 0.75f, k);
            for (int b = 0; b < Bars; b++) { Pluck(calm, b * Bar, Roots[b], 0.8f, 2.4f, 0.45f, 90 + b); Drum(calm, b * Bar, 95f, 44f, 9f, 0.05f, 0.5f, b); }

            // The gallop: one, and-a two, and-a three...
            for (int b = 0; b < Bars; b++)
                for (int q = 0; q < 4; q++)
                {
                    int at = b * Bar + q * 4 * Step;
                    Pluck(fierce, at, Roots[b], 1.2f, 0.42f, 0.4f, q);
                    Pluck(fierce, at + 2 * Step, Roots[b] + (q == 3 ? 7 : 0), 0.8f, 0.3f, 0.4f, q + 9);
                    Pluck(fierce, at + 3 * Step, Roots[b] + (q == 3 ? 10 : 12), 0.8f, 0.3f, 0.5f, q + 17);
                    if (q % 2 == 0) Drum(fierce, at, 150f, 48f, 13f, 0.12f, 1.15f, b * 8 + q);
                    else Drum(fierce, at, 240f, 170f, 20f, 1.4f, 0.62f, b * 8 + q);
                    if (q == 3 && b % 2 == 1) for (int k = 0; k < 3; k++) Drum(fierce, at + (k + 1) * Step, 210f - k * 45f, 120f - k * 25f, 14f, 0.25f, 0.7f, 200 + b + k);
                    for (int k = 0; k < 4; k++) if (k != 1) Shaker(fierce, at + k * Step, k == 0 ? 0.32f : 0.2f, b * 100 + q * 10 + k);
                }
            // And an answer from high up
            int[,] high = { { 0, 4, 76 }, { 0, 7, 79 }, { 1, 4, 78 }, { 2, 4, 76 }, { 2, 7, 72 }, { 3, 4, 74 }, { 4, 4, 76 }, { 4, 7, 83 }, { 5, 4, 79 }, { 6, 4, 81 }, { 6, 7, 84 }, { 7, 4, 83 }, { 7, 10, 78 } };
            for (int k = 0; k < high.GetLength(0); k++) Pluck(fierce, high[k, 0] * Bar + high[k, 1] * Step, high[k, 2], 0.7f, 1.1f, 0.9f, 60 + k);

            // Both by the same measure, so that they fit together
            Echo(calm, Step * 3, 0.32f); Echo(fierce, Step * 3, 0.14f);
            return new[] { ClaimAudio.Level(calm, 0.8f, 0.62f), ClaimAudio.Level(fierce, 0.85f, 0.75f) };
        }

        static void Shaker(float[] o, int at, float loud, int seed)
        {
            var rng = new System.Random(seed);
            float last = 0f;
            for (int i = 0; i < Rate * 0.07f; i++) { float v = (float)rng.NextDouble() * 2f - 1f, high = v - last; last = v; float t = i / (float)Rate; Add(o, at + i, high * loud * Math.Min(1f, i / 160f) * Exp(-t * 60f)); }
        }

        static void Echo(float[] v, int late, float much)
        {
            var was = (float[])v.Clone();
            for (int k = 1; k <= 3; k++) { float m = (float)Math.Pow(much, k); for (int i = 0; i < v.Length; i++) v[i] += was[(i - late * k + Length * 2) % Length] * m; }
        }
    }
}
