using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Push
{
    /// <summary>
    /// The music, made from nothing like all sounds here: a machine that wants your money, and has been to the jungle. Sixteen bars
    /// in F at 132 beats a minute, in three layers that run together: bass, marimba and shaker always, the tune once it starts, and
    /// claps and bells when the table gets slippery. Then it all goes faster, too.
    /// </summary>
    public sealed class PushMusic
    {
        // Four to a beat
        const int Rate = PushSounds.Rate, Step = 3636, Beat_ = Step * 4, Bar = Step * 16, Bars = 16, Length = Bar * Bars, Layers = 3;
        static readonly int[] Roots = { 41, 41, 46, 48, 41, 38, 43, 48, 46, 46, 41, 41, 43, 43, 48, 48 };
        static readonly int[][] Chords = { F, F, B, C, F, D, G, C, B, B, F, F, G7, G7, C, C7 };
        static int[] F => new[] { 60, 65, 69 };
        static int[] B => new[] { 62, 65, 70 };
        static int[] C => new[] { 60, 64, 67 };
        static int[] D => new[] { 62, 65, 69 };
        static int[] G => new[] { 62, 67, 70 };
        static int[] G7 => new[] { 59, 65, 67 };
        static int[] C7 => new[] { 60, 64, 70 };
        // Step, note, how many steps; a row for each bar
        static readonly int[][] Tune =
        {
            new[] { 0, 69, 3, 3, 72, 3, 6, 77, 2, 8, 76, 3, 11, 74, 3, 14, 72, 2 }, new[] { 0, 69, 3, 3, 65, 3, 6, 67, 2, 8, 69, 6 },
            new[] { 0, 70, 3, 3, 74, 3, 6, 77, 2, 8, 79, 3, 11, 77, 3, 14, 74, 2 }, new[] { 0, 76, 3, 3, 74, 3, 6, 72, 2, 8, 67, 6 },
            new[] { 0, 69, 3, 3, 72, 3, 6, 77, 2, 8, 76, 3, 11, 77, 3, 14, 79, 2 }, new[] { 0, 81, 3, 3, 77, 3, 6, 74, 2, 8, 69, 6 },
            new[] { 0, 70, 2, 2, 69, 2, 4, 70, 2, 6, 74, 4, 10, 72, 2, 12, 70, 4 }, new[] { 0, 72, 2, 2, 74, 2, 4, 76, 4, 8, 79, 6 },
            new[] { 0, 82, 6, 6, 81, 2, 8, 79, 4, 12, 77, 4 }, new[] { 0, 74, 3, 3, 77, 3, 6, 74, 2, 8, 70, 6 },
            new[] { 0, 81, 6, 6, 79, 2, 8, 77, 4, 12, 76, 4 }, new[] { 0, 72, 3, 3, 77, 3, 6, 72, 2, 8, 69, 6 },
            new[] { 0, 71, 2, 2, 74, 2, 4, 77, 2, 6, 79, 4, 10, 77, 2, 12, 74, 4 }, new[] { 0, 71, 2, 2, 74, 2, 4, 77, 2, 6, 79, 8 },
            new[] { 0, 76, 3, 3, 79, 3, 6, 84, 2, 8, 82, 3, 11, 79, 3, 14, 76, 2 }, new[] { 0, 72, 2, 4, 72, 2, 8, 72, 1, 10, 74, 1, 12, 76, 4 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float up, rush, pitch = 1f;
        bool on;

        /// <summary>1 right on a beat, and down to 0 until the next one.</summary>
        public float Beat { get; private set; }

        public PushMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Ground), Task.Run(Song), Task.Run(Bells) };
        }

        /// <summary>quiet: it is over, or hasn't begun. speed: how fast time goes.</summary>
        public void Draw(bool rushed, bool quiet, float speed, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Pushover music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * 1.4f);
            rush = Mathf.MoveTowards(rush, rushed && !quiet ? 1f : 0f, dt * 0.8f);
            pitch = Mathf.MoveTowards(pitch, Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(speed)) * (1f + 0.09f * rush), dt * 3f);
            float v = 0.30f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.55f, 1f, up);
            layers[1].volume = v * up * 0.9f;
            layers[2].volume = v * rush * 0.8f;
            foreach (var l in layers) l.pitch = pitch; // all of them together, or they drift apart
            float at = layers[0].timeSamples % Beat_ / (float)Beat_;
            Beat = (1f - at) * (1f - at);
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;

        /// <summary>A bar of wood over a pipe.</summary>
        static void Marimba(float[] o, int at, int note, float loud, float fades)
        {
            float hz = PushSounds.Hz(note);
            int n = (int)(Rate * Math.Min(1.2f, 5f / fades));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                Add(o, at + i, (PushSounds.Sin(hz * t) * PushSounds.Exp(-t * fades) + 0.45f * PushSounds.Sin(hz * 3.93 * t) * PushSounds.Exp(-t * fades * 3) + 0.15f * PushSounds.Sin(hz * 9.2 * t) * PushSounds.Exp(-t * fades * 7)) * loud * Math.Min(1f, t * 700f) * Math.Min(1f, (n - i) / 300f));
            }
        }

        /// <summary>Something blown, with a wobble that comes in late.</summary>
        static void Pipe(float[] o, int at, int note, int steps, float loud)
        {
            double p = 0; float hz = PushSounds.Hz(note);
            int n = (int)(steps * Step * 0.92f) + Rate / 20;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, env = Math.Min(1f, t * 60f) * Math.Min(1f, (n - i) / (Rate * 0.05f)) * (0.75f + 0.25f * PushSounds.Exp(-t * 9));
                p += hz * (1 + 0.006 * Math.Min(1f, t * 3f) * Math.Sin(t * 36)) / Rate;
                Add(o, at + i, (PushSounds.Sin(p) + 0.32f * PushSounds.Sin(p * 2) + 0.22f * PushSounds.Sin(p * 3) + 0.08f * PushSounds.Sin(p * 5)) * env * loud);
            }
        }

        static void Bass(float[] o, int at, int note, int steps, float loud)
        {
            double p = 0; float hz = PushSounds.Hz(note);
            int n = (int)(steps * Step * 0.9f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; p += hz / Rate;
                Add(o, at + i, (float)Math.Tanh((PushSounds.Sin(p) + 0.5f * PushSounds.Sin(p * 2) * PushSounds.Exp(-t * 6) + 0.25f * PushSounds.Sin(p * 3) * PushSounds.Exp(-t * 10)) * 1.4f) * PushSounds.Exp(-t * 3.2) * Math.Min(1f, t * 300f) * Math.Min(1f, (n - i) / 400f) * loud);
            }
        }

        static void Drum(float[] o, int at, float from, float to, float fades, float loud)
        {
            double p = 0;
            for (int i = 0; i < Rate * 0.3f; i++) { float t = i / (float)Rate; p += (to + (from - to) * PushSounds.Exp(-t * 40)) / Rate; Add(o, at + i, PushSounds.Sin(p) * PushSounds.Exp(-t * fades) * loud * Math.Min(1f, (Rate * 0.3f - i) / 300f)); }
        }

        static void Rattle(float[] o, int at, float loud, float hz, float fades, int seed)
        {
            var rng = new System.Random(seed); PushSounds.Ringing r = default;
            for (int i = 0; i < Rate * 0.16f; i++) { float t = i / (float)Rate; Add(o, at + i, r.Run((float)rng.NextDouble() * 2f - 1f, hz, 1.2f) * loud * PushSounds.Exp(-t * fades) * Math.Min(1f, t * 250f)); }
        }

        /// <summary>Bass, chords and what keeps time.</summary>
        internal static float[] Ground()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                int at = b * Bar, root = Roots[b], fifth = root + 7 > 50 ? root - 5 : root + 7;
                Bass(o, at, root, 3, 0.85f); Bass(o, at + 6 * Step, root, 2, 0.6f); Bass(o, at + 8 * Step, fifth, 3, 0.8f); Bass(o, at + 14 * Step, root + (b % 2 == 0 ? 0 : 2), 2, 0.55f);
                foreach (int k in new[] { 2, 6, 10, 12, 14 }) foreach (int note in Chords[b]) Marimba(o, at + k * Step, note, k == 12 ? 0.10f : 0.17f, 9f);
                for (int k = 0; k < 16; k++) Rattle(o, at + k * Step, k % 4 == 2 ? 0.30f : k % 2 == 0 ? 0.16f : 0.09f, 6500f, 45f, b * 16 + k);
                foreach (int k in new[] { 0, 8 }) Drum(o, at + k * Step, 170f, 52f, 11f, 0.9f);
                foreach (int k in new[] { 3, 6, 11, 14 }) Drum(o, at + k * Step, 420f, k % 2 == 1 ? 310f : 215f, 24f, 0.26f);
            }
            return Level(o, 0.9f);
        }

        /// <summary>The tune: on the marimba first, blown the second time round.</summary>
        internal static float[] Song()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < Tune[b].Length; k += 3)
                {
                    int at = b * Bar + Tune[b][k] * Step, note = Tune[b][k + 1];
                    Marimba(o, at, note + 12, b < 8 ? 0.42f : 0.20f, 6f);
                    Pipe(o, at, note, Tune[b][k + 2], b < 8 ? 0.13f : 0.30f);
                    if (b >= 8 && Tune[b][k + 2] >= 3) Pipe(o, at, Under(note, Chords[b]), Tune[b][k + 2], 0.13f);
                }
            var dry = (float[])o.Clone();
            for (int i = 0; i < Length; i++) o[i] += 0.28f * dry[(i - Step * 3 + Length) % Length] + 0.12f * dry[(i - Step * 6 + Length) % Length];
            return Level(o, 0.8f);
        }

        /// <summary>The next note of the chord below that one.</summary>
        static int Under(int note, int[] chord) { for (int n = note - 3; n > note - 12; n--) foreach (int c in chord) if ((n - c) % 12 == 0) return n; return note - 12; }

        /// <summary>Claps, and bells up and down the chord.</summary>
        internal static float[] Bells()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                for (int k = 0; k < 16; k++)
                {
                    int turn = new[] { 0, 1, 2, 3, 2, 1, 2, 3, 4, 3, 2, 1, 2, 3, 4, 5 }[k];
                    Marimba(o, b * Bar + k * Step, Chords[b][turn % 3] + 24 + 12 * (turn / 3), 0.15f, 14f);
                    if (k % 4 == 2) Rattle(o, b * Bar + k * Step, 0.5f, 7800f, 26f, 900 + b * 16 + k);
                }
                foreach (int k in new[] { 4, 12 }) for (int c = 0; c < 3; c++) Rattle(o, b * Bar + k * Step + c * 300, 0.75f, 1500f, c == 2 ? 26f : 120f, 500 + b * 9 + k + c);
                foreach (int k in new[] { 0, 4, 8, 12 }) Drum(o, b * Bar + k * Step, 190f, 50f, 10f, 0.55f);
            }
            return Level(o, 0.8f);
        }

        static float[] Level(float[] v, float to)
        {
            float sum = 0f, peak = 1e-4f;
            foreach (float x in v) sum += x * x;
            float mean = (float)Math.Sqrt(sum / v.Length) + 1e-6f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i] / mean * 0.38f); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }
    }
}
