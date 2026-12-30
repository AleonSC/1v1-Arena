using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// The music, made from nothing like all sounds here: eight bars in D at 138 beats a minute, in two layers that run together.
    /// Drums and bass always play; the second, a horn line and faster drums, comes up as the forms climb. It is worked out on
    /// another thread, and starts when it is ready.
    /// </summary>
    public sealed class SunderMusic
    {
        const int Rate = 32000, Step = 3478, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 38, 38, 34, 36, 38, 38, 41, 39 };
        static Task<float[][]> work;
        static readonly AudioClip[] clips = new AudioClip[2];

        readonly AudioSource[] layers = new AudioSource[2];
        float heat, up;
        bool on;

        public SunderMusic(GameObject host)
        {
            for (int i = 0; i < 2; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = Task.Run(Make);
        }

        /// <summary>how: 0 calm to 1 fierce. quiet: the fight is over, or hasn't begun.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                if (work == null || !work.IsCompleted || work.IsFaulted) return;
                for (int i = 0; i < 2; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Skysunder " + i, Length, 1, Rate, false); clips[i].SetData(work.Result[i], 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.5f);
            up = Mathf.MoveTowards(up, quiet ? 0.25f : 1f, dt * 0.9f);
            float v = 0.34f * up * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v;
            layers[1].volume = v * heat;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        static float Sin(double turns) => (float)Math.Sin(turns * 2 * Math.PI);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Saw(double p) => (float)(2 * (p - Math.Floor(p)) - 1);

        internal static float[][] Make()
        {
            var low = new float[Length]; var high = new float[Length];
            var rng = new System.Random(5);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;

            void Drum(float[] to, int at, float hz, float loud, float decay) // a big skin, struck
            {
                for (int i = 0; i < Rate; i++) { float t = i / (float)Rate; to[(at + i) % Length] += (Sin(hz * t + 1.6f * (1f - Exp(-t * 26f))) * Exp(-t * decay) + Noise() * Exp(-t * 90f) * 0.35f) * loud; }
            }
            void Hat(float[] to, int at, float loud, float decay)
            {
                float was = 0f;
                for (int i = 0; i < Rate / 6; i++) { float n = Noise(); to[(at + i) % Length] += (n - was) * 0.6f * Exp(-i / (float)Rate * decay) * loud; was = n; }
            }
            void Clap(float[] to, int at, float loud)
            {
                float lp = 0f, hp = 0f;
                for (int i = 0; i < Rate / 3; i++) { float t = i / (float)Rate; lp += (Noise() - lp) * 0.45f; hp += (lp - hp) * 0.12f; to[(at + i) % Length] += (lp - hp) * Exp(-t * 16f) * loud * 1.6f; }
            }
            void Bass(float[] to, int at, int note, float loud, int steps)
            {
                float hz = Hz(note), a = 0f, b = 0f; int n = Step * steps;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, k = 0.03f + 0.22f * Exp(-t * 14f);
                    a += (Saw(hz * t) + 0.6f * Saw(hz * 1.006 * t) - a) * k; b += (a - b) * k;
                    to[(at + i) % Length] += (b * 0.9f + Sin(hz * t) * 0.6f) * loud * Math.Min(1f, (n - i) / 500f) * Exp(-t * 2f);
                }
            }
            void Horn(float[] to, int at, int note, float loud, int steps)
            {
                float hz = Hz(note), a = 0f, b = 0f; int n = Step * steps;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, open = Math.Min(1f, i / 1400f), k = 0.05f + 0.13f * open * Exp(-t * 1.6f);
                    double wave = hz * t + 0.0035 * hz * Math.Sin(t * 34) * Math.Min(1f, t * 2f) / 5.4;
                    a += (Saw(wave) + Saw(wave * 1.004 + 0.3) + 0.7f * Saw(wave * 0.5) - a) * k; b += (a - b) * k;
                    float v = b * loud * open * Math.Min(1f, (n - i) / 1600f);
                    to[(at + i) % Length] += v; to[(at + i + Step * 3) % Length] += v * 0.28f; to[(at + i + Step * 6) % Length] += v * 0.12f;
                }
            }
            void Pad(float[] to, int at, int note, float loud)
            {
                float hz = Hz(note), a = 0f;
                for (int i = 0; i < Bar + 3000; i++) { float t = i / (float)Rate, edge = Math.Min(1f, i / 3000f) * Math.Min(1f, (Bar + 3000 - i) / 3000f); a += (Saw(hz * t) + Saw(hz * 1.005 * t + 0.4) + Saw(hz * 0.996 * t + 0.7) - a) * 0.045f; to[(at + i) % Length] += a * edge * loud; }
            }

            int[] gallop = { 0, 2, 3, 4, 6, 8, 10, 11, 12, 14 };
            // The line of the horns: bar, step, note, how many steps.
            int[,] line =
            {
                { 0, 0, 62, 6 }, { 0, 6, 65, 2 }, { 0, 8, 69, 8 }, { 1, 0, 67, 4 }, { 1, 4, 65, 4 }, { 1, 8, 64, 8 }, { 2, 0, 65, 6 }, { 2, 6, 62, 2 }, { 2, 8, 58, 8 }, { 3, 0, 60, 4 }, { 3, 4, 64, 4 }, { 3, 8, 67, 8 },
                { 4, 0, 74, 6 }, { 4, 6, 72, 2 }, { 4, 8, 69, 8 }, { 5, 0, 70, 4 }, { 5, 4, 69, 4 }, { 5, 8, 65, 8 }, { 6, 0, 69, 6 }, { 6, 6, 72, 2 }, { 6, 8, 77, 8 }, { 7, 0, 75, 8 }, { 7, 8, 70, 4 }, { 7, 12, 67, 4 },
            };
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar, root = Roots[bar];
                foreach (int s in gallop) Bass(low, at + s * Step, root + (s == 14 ? 12 : 0), s % 4 == 0 ? 0.42f : 0.30f, s % 4 == 0 ? 2 : 1);
                Drum(low, at, 44f, 0.75f, 6f); Drum(low, at + 6 * Step, 58f, 0.5f, 8f); Drum(low, at + 8 * Step, 44f, 0.65f, 6f); Drum(low, at + 11 * Step, 66f, 0.42f, 9f); Drum(low, at + 14 * Step, 58f, 0.45f, 9f);
                if (bar % 4 == 3) for (int s = 12; s < 16; s++) Drum(low, at + s * Step, 62f + (s - 12) * 9f, 0.5f, 10f);
                for (int s = 0; s < 16; s += 2) Hat(low, at + s * Step, s % 4 == 2 ? 0.16f : 0.09f, s % 4 == 2 ? 34f : 70f);
                Pad(low, at, root + 24, 0.05f); Pad(low, at, root + 31, 0.045f);

                Clap(high, at + 4 * Step, 0.75f); Clap(high, at + 12 * Step, 0.8f);
                Drum(high, at, 50f, 0.5f, 9f); Drum(high, at + 4 * Step, 50f, 0.4f, 9f); Drum(high, at + 8 * Step, 50f, 0.5f, 9f); Drum(high, at + 12 * Step, 50f, 0.4f, 9f);
                for (int s = 0; s < 16; s++) Hat(high, at + s * Step, s % 4 == 0 ? 0.16f : 0.10f, 60f);
                for (int s = 0; s < 16; s++) Bass(high, at + s * Step, root + 24 + new[] { 0, 7, 12, 7, 3, 7, 12, 15 }[s % 8] - (root == 34 || root == 36 || root == 41 || root == 39 ? s % 8 == 4 ? -1 : s % 8 == 7 ? -1 : 0 : 0), 0.11f, 1);
            }
            for (int k = 0; k < line.GetLength(0); k++) { int at = line[k, 0] * Bar + line[k, 1] * Step; Horn(high, at, line[k, 2], 0.17f, line[k, 3]); Horn(high, at, line[k, 2] - 12, 0.10f, line[k, 3]); }
            foreach (var mix in new[] { low, high })
            {
                float peak = 1e-4f;
                for (int i = 0; i < Length; i++) { mix[i] = (float)Math.Tanh(mix[i] * 1.1f); peak = Math.Max(peak, Math.Abs(mix[i])); }
                for (int i = 0; i < Length; i++) mix[i] *= 0.88f / peak;
            }
            return new[] { low, high };
        }
    }
}
