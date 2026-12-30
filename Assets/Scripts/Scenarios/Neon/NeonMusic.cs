using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// The music, made from nothing like all sounds here: machines, at night. Eight bars in A minor at 111 beats a minute, in three
    /// layers that run together. Wide chords and a slow pulse always play; bass and drums come in when it starts, and a run of high
    /// notes when it gets tight. When time slows down, so does the tape.
    /// </summary>
    public sealed class NeonMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 4320, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        static readonly int[] Roots = { 33, 33, 29, 29, 36, 31, 26, 28 };
        static readonly int[][] Chords = { new[] { 57, 60, 64, 71 }, new[] { 57, 60, 64, 67 }, new[] { 53, 57, 60, 64 }, new[] { 53, 57, 60, 67 }, new[] { 55, 60, 64, 67 }, new[] { 55, 59, 62, 69 }, new[] { 57, 62, 65, 69 }, new[] { 56, 59, 64, 68 } };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up, tape = 1f;
        bool on;

        public NeonMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Wide), Task.Run(Drive), Task.Run(High) };
        }

        /// <summary>how: 0 calm to 1 fierce. quiet: it is over, or hasn't begun. speed: how fast time goes.</summary>
        public void Draw(float how, bool quiet, float speed, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Ricochet music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.8f : 0.25f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 1.1f));
            tape = Mathf.MoveTowards(tape, Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed)), dt * 3.4f);
            float v = 0.34f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.6f, 1f, up);
            layers[1].volume = v * up;
            layers[2].volume = v * up * heat;
            foreach (var l in layers) l.pitch = tape; // all of them together, or they drift apart
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Hz(int note) => NeonSounds.Hz(note);

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;

        /// <summary>How far the rest makes room for the drum on every beat.</summary>
        static float Duck(int i) { float t = i % (Step * 4) / (float)(Step * 4); return 0.35f + 0.65f * Math.Min(1f, t * 1.7f); }

        /// <summary>A synthesizer: saws a hair apart, through a filter that opens and shuts.</summary>
        static void Play(float[] o, int at, int note, int steps, float loud, float from, float to, float shuts, float sharp, int voices, float apart, float soft = 0.004f, float release = 0.08f)
        {
            int n = (int)(steps * Step + Rate * release);
            var phase = new double[voices];
            for (int v = 0; v < voices; v++) phase[v] = v * 0.37 + note * 0.11;
            var filter = new NeonSounds.Ringing(Rate);
            float hz = Hz(note);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int v = 0; v < voices; v++) { phase[v] += hz * (1 + (v - (voices - 1) * 0.5f) * apart) / Rate; s += NeonSounds.Saw(phase[v]); }
                float env = Math.Min(1f, t / soft) * Math.Min(1f, (n - i) / (Rate * release));
                Add(o, at + i, filter.Run(s / voices, to + (from - to) * NeonSounds.Exp(-t * shuts), sharp, true) * env * loud);
            }
        }

        static void Kick(float[] o, int at, float loud)
        {
            double p = 0;
            for (int i = 0; i < Rate * 0.32f; i++) { float t = i / (float)Rate; p += (46 + 210 * NeonSounds.Exp(-t * 42)) / Rate; Add(o, at + i, ((float)Math.Tanh(NeonSounds.Sin(p) * 1.8f) * NeonSounds.Exp(-t * 9) + (i < 90 ? 0.4f * (1 - i / 90f) : 0f)) * loud); }
        }

        /// <summary>Struck in a big room, and shut off.</summary>
        static void Snare(float[] o, int at, float loud, int seed)
        {
            var rng = new System.Random(seed);
            NeonSounds.Ringing a = new NeonSounds.Ringing(Rate), b = new NeonSounds.Ringing(Rate);
            for (int i = 0; i < Rate * 0.30f; i++)
            {
                float t = i / (float)Rate, v = (float)rng.NextDouble() * 2f - 1f, gate = t < 0.20f ? 1f : NeonSounds.Exp(-(t - 0.20f) * 60);
                Add(o, at + i, ((a.Run(v, 1900, 0.8f) * 0.9f + b.Run(v, 4600, 1f) * 0.5f) * (0.30f + 0.7f * NeonSounds.Exp(-t * 22)) + NeonSounds.Sin(190 * t + 0.9 * NeonSounds.Exp(-t * 30)) * NeonSounds.Exp(-t * 22) * 0.8f) * gate * loud);
            }
        }

        static void Hat(float[] o, int at, float loud, float shuts, int seed)
        {
            var rng = new System.Random(seed);
            float last = 0f, more = 0f;
            for (int i = 0; i < Rate * 0.16f; i++) { float v = (float)rng.NextDouble() * 2f - 1f, high = v - last; last = v; float two = high - more; more = high; Add(o, at + i, two * loud * NeonSounds.Exp(-i / (float)Rate * shuts)); }
        }

        /// <summary>The chords, and one low note under each that breathes.</summary>
        internal static float[] Wide()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                foreach (int note in Chords[b]) Play(o, b * Bar, note, 16, 0.16f, 500 + 120 * (b % 4), 1500, 0.7f, 1.1f, 5, 0.0045f, 0.35f, 0.7f);
                Play(o, b * Bar, Roots[b] + 12, 15, 0.30f, 260, 160, 1.5f, 1.2f, 3, 0.003f, 0.05f, 0.3f);
                // A pulse, every other sixteenth, that wanders through the chord
                for (int k = 0; k < 8; k++) Play(o, b * Bar + k * 2 * Step, Chords[b][new[] { 0, 2, 1, 3, 2, 0, 3, 1 }[k]] + 12, 1, 0.09f, 1800, 500, 16f, 2.2f, 2, 0.004f, 0.003f, 0.12f);
            }
            Echo(o, Step * 3, 0.42f);
            return Level(o, 0.8f, 0.6f);
        }

        /// <summary>Bass and drums.</summary>
        internal static float[] Drive()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 16; k++)
                {
                    int octave = new[] { 0, 0, 12, 0, 0, 12, 0, 0, 0, 0, 12, 0, 0, 12, 0, 7 }[k];
                    Play(o, b * Bar + k * Step, Roots[b] + 12 + (k == 15 && b % 2 == 1 ? 10 : octave), 1, 0.55f, 1500, 240, 20f, 2.0f, 3, 0.005f, 0.002f, 0.02f);
                }
            for (int i = 0; i < Length; i++) o[i] *= Duck(i);
            for (int b = 0; b < Bars; b++)
            {
                for (int q = 0; q < 4; q++) { Kick(o, b * Bar + q * 4 * Step, 0.95f); if (q % 2 == 1) Snare(o, b * Bar + q * 4 * Step, 0.62f, b * 4 + q); Hat(o, b * Bar + (q * 4 + 2) * Step, 0.11f, 22f, b * 40 + q); }
                for (int k = 0; k < 16; k++) if (k % 4 != 2) Hat(o, b * Bar + k * Step, 0.045f, 75f, b * 100 + k);
                if (b % 4 == 3) for (int k = 0; k < 4; k++) Snare(o, b * Bar + (12 + k) * Step, 0.26f + 0.12f * k, 300 + b + k);
            }
            return Level(o, 0.9f, 0.9f);
        }

        /// <summary>A run of sixteenths up and down the chord, and a tune over it.</summary>
        internal static float[] High()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 16; k++)
                {
                    int turn = new[] { 0, 1, 2, 3, 4, 3, 2, 1, 0, 1, 2, 3, 5, 3, 2, 1 }[k], note = Chords[b][turn % 4] + 12 + 12 * (turn / 4);
                    Play(o, b * Bar + k * Step, note, 1, 0.20f, 5200, 900, 18f, 1.8f, 2, 0.006f, 0.002f, 0.05f);
                }
            int[,] tune = { { 0, 0, 76, 6 }, { 0, 6, 74, 2 }, { 0, 8, 72, 4 }, { 0, 12, 71, 4 }, { 1, 0, 72, 10 }, { 1, 12, 69, 4 }, { 2, 0, 72, 6 }, { 2, 6, 71, 2 }, { 2, 8, 69, 4 }, { 2, 12, 67, 4 }, { 3, 0, 69, 12 }, { 4, 0, 76, 6 }, { 4, 6, 79, 2 }, { 4, 8, 76, 4 }, { 4, 12, 74, 4 }, { 5, 0, 74, 10 }, { 5, 12, 71, 4 }, { 6, 0, 69, 4 }, { 6, 4, 74, 4 }, { 6, 8, 77, 8 }, { 7, 0, 76, 8 }, { 7, 8, 80, 8 } };
            for (int k = 0; k < tune.GetLength(0); k++) Play(o, tune[k, 0] * Bar + tune[k, 1] * Step, tune[k, 2], tune[k, 3], 0.26f, 3600, 1700, 3f, 1.2f, 4, 0.006f, 0.02f, 0.15f);
            for (int i = 0; i < Length; i++) o[i] *= 0.4f + 0.6f * Duck(i);
            Echo(o, Step * 3, 0.36f);
            return Level(o, 0.75f, 0.7f);
        }

        static void Echo(float[] v, int late, float much)
        {
            var was = (float[])v.Clone();
            for (int k = 1; k <= 4; k++) { float m = (float)Math.Pow(much, k); for (int i = 0; i < v.Length; i++) v[i] += was[(i - late * k + Length * 2) % Length] * m; }
        }

        static float[] Level(float[] v, float to, float drive)
        {
            float sum = 0f, peak = 1e-4f;
            foreach (float x in v) sum += x * x;
            float mean = (float)Math.Sqrt(sum / v.Length) + 1e-6f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i] / mean * 0.45f * drive); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }
    }
}
