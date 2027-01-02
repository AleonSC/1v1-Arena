using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// The music, made from nothing like all sounds here: a march in F at 144 beats a minute, eight bars in two layers that run
    /// together. Snare, low strings and a flute always play; brass and big drums come up when the two are close or it is nearly
    /// decided. It is worked out on another thread, and starts when it is ready.
    /// </summary>
    public sealed class AcesMusic
    {
        // Three to a beat: it swings
        const int Rate = 32000, Step = 4444, Bar = Step * 12, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 41, 41, 46, 48, 38, 46, 43, 48 };
        /// <summary>Which bars are minor.</summary>
        static readonly bool[] Dark = { false, false, false, false, true, false, true, false };
        static Task<float[][]> work;
        static readonly AudioClip[] clips = new AudioClip[2];

        readonly AudioSource[] layers = new AudioSource[2];
        float heat, up;
        bool on;

        public AcesMusic(GameObject host)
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
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Ace High " + i, Length, 1, Rate, false); clips[i].SetData(work.Result[i], 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.9f : 0.3f));
            up = Mathf.MoveTowards(up, quiet ? 0.3f : 1f, dt * 0.9f);
            float v = 0.30f * up * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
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
            var rng = new System.Random(8);
            float Noise() => (float)rng.NextDouble() * 2f - 1f;

            void Drum(float[] to, int at, float hz, float loud, float decay)
            {
                for (int i = 0; i < Rate; i++) { float t = i / (float)Rate; to[(at + i) % Length] += (Sin(hz * t + 1.2f * (1f - Exp(-t * 24f))) * Exp(-t * decay) + Noise() * Exp(-t * 110f) * 0.25f) * loud; }
            }
            void Snare(float[] to, int at, float loud, float decay)
            {
                float was = 0f;
                for (int i = 0; i < Rate / 4; i++) { float t = i / (float)Rate, n = Noise(); to[(at + i) % Length] += ((n - was * 0.55f) * Exp(-t * decay) * 0.55f + Sin(196 * t) * Exp(-t * 42f) * 0.4f) * loud; was = n; }
            }
            void Cymbal(float[] to, int at, float loud)
            {
                float was = 0f;
                for (int i = 0; i < Rate * 2; i++) { float t = i / (float)Rate, n = Noise(); to[(at + i) % Length] += (n - was) * Exp(-t * 2.6f) * loud * Math.Min(1f, t * 200f); was = n; }
            }
            void Strings(float[] to, int at, int note, float loud, float steps, float open) // short bows
            {
                float hz = Hz(note), a = 0f, b = 0f; int n = (int)(Step * steps);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, edge = Math.Min(1f, i / 180f) * Math.Min(1f, (n - i) / 700f), k = open * (0.5f + 0.5f * Exp(-t * 9f));
                    a += (Saw(hz * t) + 0.8f * Saw(hz * 1.007 * t + 0.3) + 0.6f * Saw(hz * 0.995 * t + 0.6) - a) * k; b += (a - b) * k;
                    to[(at + i) % Length] += b * loud * edge * (0.45f + 0.55f * Exp(-t * 5f));
                }
            }
            void Brass(float[] to, int at, int note, float loud, float steps)
            {
                float hz = Hz(note), a = 0f, b = 0f; int n = (int)(Step * steps);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, open = Math.Min(1f, i / 1000f), k = 0.045f + 0.17f * open * (0.35f + 0.65f * Exp(-t * 3f));
                    double wave = hz * t + 0.0006 * hz * Math.Sin(t * 35) * Math.Min(1f, t * 2.5f);
                    a += (Saw(wave) + 0.8f * Saw(wave * 1.0035 + 0.3) - a) * k; b += (a - b) * k;
                    float v = b * loud * open * Math.Min(1f, (n - i) / 1300f);
                    to[(at + i) % Length] += v; to[(at + i + Step * 2) % Length] += v * 0.22f; to[(at + i + Step * 5) % Length] += v * 0.10f;
                }
            }
            void Flute(float[] to, int at, int note, float loud, float steps)
            {
                float hz = Hz(note), breath = 0f; int n = (int)(Step * steps);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate, edge = Math.Min(1f, i / 900f) * Math.Min(1f, (n - i) / 1200f);
                    double wave = hz * t + 0.0012 * hz * Math.Sin(t * 33) * Math.Min(1f, t * 3f);
                    breath += (Noise() - breath) * 0.2f;
                    float v = (Sin(wave) + 0.32f * Sin(wave * 2) + 0.10f * Sin(wave * 3) + breath * 0.18f) * edge * loud;
                    to[(at + i) % Length] += v; to[(at + i + Step * 3) % Length] += v * 0.25f; to[(at + i + Step * 6) % Length] += v * 0.12f;
                }
            }

            // The tune: bar, step (twelve to a bar), note, how many steps. The flute has it first, the brass an octave down with more push.
            int[,] tune =
            {
                { 0, 0, 72, 3 }, { 0, 3, 77, 3 }, { 0, 6, 81, 5 }, { 0, 11, 79, 1 }, { 1, 0, 77, 3 }, { 1, 3, 79, 2 }, { 1, 5, 77, 1 }, { 1, 6, 72, 6 },
                { 2, 0, 74, 3 }, { 2, 3, 77, 3 }, { 2, 6, 82, 5 }, { 2, 11, 81, 1 }, { 3, 0, 79, 9 }, { 3, 9, 76, 1 }, { 3, 10, 77, 1 }, { 3, 11, 79, 1 },
                { 4, 0, 81, 3 }, { 4, 3, 77, 3 }, { 4, 6, 74, 3 }, { 4, 9, 77, 3 }, { 5, 0, 82, 5 }, { 5, 5, 81, 1 }, { 5, 6, 77, 6 },
                { 6, 0, 79, 3 }, { 6, 3, 82, 3 }, { 6, 6, 86, 5 }, { 6, 11, 84, 1 }, { 7, 0, 84, 6 }, { 7, 6, 79, 3 }, { 7, 9, 76, 3 },
            };
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar, root = Roots[bar], third = Dark[bar] ? 3 : 4;
                int[] chord = { 0, 7, 12, 12 + third, 12, 7 };
                for (int s = 0; s < 12; s++)
                {
                    bool beat = s % 3 == 0;
                    if (s % 3 != 1) Strings(low, at + s * Step, root + (s % 6 == 5 ? 7 : 0), beat ? 0.34f : 0.2f, beat ? 1.7f : 0.9f, 0.16f);
                    Strings(low, at + s * Step, root + 12 + chord[s % 6], beat ? 0.13f : 0.09f, 0.95f, 0.30f);
                    Snare(low, at + s * Step, s % 6 == 3 ? 0.42f : beat ? 0.17f : s % 3 == 2 ? 0.13f : 0.05f, s % 6 == 3 ? 20f : 34f);
                }
                Drum(low, at, 52f, 0.6f, 7f); Drum(low, at + 6 * Step, 52f, 0.45f, 8f);

                // The heavy layer
                foreach (int s in new[] { 0, 3, 6, 9 }) Drum(high, at + s * Step, s % 6 == 0 ? 46f : 58f, s % 6 == 0 ? 0.75f : 0.5f, 6f);
                Drum(high, at + 11 * Step, 70f, 0.4f, 9f);
                if (bar % 4 == 3) for (int s = 6; s < 12; s++) Snare(high, at + s * Step, 0.16f + (s - 6) * 0.05f, 24f);
                if (bar % 4 == 0) Cymbal(high, at, 0.30f);
                foreach (int s in new[] { 0, 5, 6 }) { Brass(high, at + s * Step, root + 12, 0.13f, s == 6 ? 4 : 1.2f); Brass(high, at + s * Step, root + 19, 0.09f, s == 6 ? 4 : 1.2f); Brass(high, at + s * Step, root + 24 + third, 0.075f, s == 6 ? 4 : 1.2f); }
                for (int s = 0; s < 12; s++) Strings(high, at + s * Step, root + 24 + new[] { 0, third, 7, 12, 7, third }[s % 6], 0.075f, 0.9f, 0.4f);
            }
            for (int k = 0; k < tune.GetLength(0); k++)
            {
                int at = tune[k, 0] * Bar + tune[k, 1] * Step;
                Flute(low, at, tune[k, 2], 0.075f, tune[k, 3]);
                Brass(high, at, tune[k, 2] - 12, 0.20f, tune[k, 3]);
                Brass(high, at, tune[k, 2] - 24, 0.10f, tune[k, 3]);
            }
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
