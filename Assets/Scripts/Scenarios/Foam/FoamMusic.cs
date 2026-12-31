using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// The music, made from nothing like all sounds here: what a commercial for a loud toy had to have in 1994. Eight bars in E at 152
    /// beats a minute, in three layers that run together. Bass and hand claps always play; the band comes in while darts are flying,
    /// and a guitar that shows off when it gets tight. When time slows down, so does the tape.
    /// </summary>
    public sealed class FoamMusic
    {
        // Four to a beat
        const int Rate = FoamSounds.Rate, Step = 3158, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        // E, G, A, C and round again: the second time it ends on B, which wants to go home
        static readonly int[] Roots = { 40, 40, 43, 45, 40, 40, 48, 47 };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, full, up, tape = 1f;
        bool on;

        public FoamMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Groove), Task.Run(Band), Task.Run(Solo) };
        }

        public void Silence() { foreach (var l in layers) l.volume = 0f; }

        /// <summary>how: 0 calm to 1 fierce. playing: darts are flying. quiet: it is over, or hasn't begun. speed: how fast time goes.</summary>
        public void Draw(float how, bool playing, bool quiet, float speed, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Sold Separately music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.6f);
            full = Mathf.MoveTowards(full, playing ? 1f : 0f, dt * (playing ? 5f : 1.5f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 2f));
            tape = Mathf.MoveTowards(tape, Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(speed)), dt * 3.4f);
            float v = 0.30f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.55f, 1f, up);
            layers[1].volume = v * up * full;
            layers[2].volume = v * up * full * Mathf.Clamp01(heat * 1.6f - 0.6f);
            foreach (var l in layers) l.pitch = tape; // all of them together, or they drift apart
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;

        /// <summary>A string that is struck, or held down for a chug. bend: it slides up to its note from so many half tones below.</summary>
        static void String(float[] o, int at, double note, float steps, float loud, float fades, float bright, bool muted, float bend = 0f, float shakes = 0f)
        {
            int n = (int)(steps * Step);
            double phase = 0, two = 0.3;
            var filter = new FoamSounds.Ringing(Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                double hz = FoamSounds.Hz(note - bend * Math.Max(0, 1 - t / 0.11) + (t > 0.14f ? shakes * FoamSounds.Sin(6.2 * t) : 0f));
                phase += hz / Rate; two += hz * 1.003 / Rate;
                float env = Math.Min(1f, i / 40f) * Math.Min(1f, (n - i) / 180f) * FoamSounds.Exp(-t * (muted ? 17 : fades));
                Add(o, at + i, filter.Run(FoamSounds.Saw(phase) + 0.7f * FoamSounds.Saw(two), muted ? 1100 : bright, 1.1f, true) * env * loud);
            }
        }

        static void Kick(float[] o, int at, float loud)
        {
            double p = 0;
            for (int i = 0; i < Rate * 0.22f; i++) { float t = i / (float)Rate; p += (52 + 170 * FoamSounds.Exp(-t * 48)) / Rate; Add(o, at + i, ((float)Math.Tanh(FoamSounds.Sin(p) * 1.8f) * FoamSounds.Exp(-t * 15) + (i < 70 ? 0.5f * (1 - i / 70f) : 0f)) * loud); }
        }

        static void Snare(float[] o, int at, float loud, int seed)
        {
            var rng = new System.Random(seed);
            FoamSounds.Ringing a = new FoamSounds.Ringing(Rate), b = new FoamSounds.Ringing(Rate);
            for (int i = 0; i < Rate * 0.24f; i++)
            {
                float t = i / (float)Rate, v = (float)rng.NextDouble() * 2f - 1f;
                Add(o, at + i, ((a.Run(v, 2100, 0.8f) + b.Run(v, 4900, 1f) * 0.6f) * FoamSounds.Exp(-t * 17) + FoamSounds.Sin(205 * t + 0.8 * FoamSounds.Exp(-t * 35)) * FoamSounds.Exp(-t * 28)) * loud);
            }
        }

        /// <summary>A few people in a yard, not quite together.</summary>
        static void Clap(float[] o, int at, float loud, int seed)
        {
            var rng = new System.Random(seed);
            for (int k = 0; k < 4; k++)
            {
                var a = new FoamSounds.Ringing(Rate);
                int late = rng.Next(Rate / 70); float hz = 1100 + 700 * (float)rng.NextDouble();
                for (int i = 0; i < Rate * 0.09f; i++) Add(o, at + late + i, a.Run((float)rng.NextDouble() * 2f - 1f, hz, 1.6f) * FoamSounds.Exp(-i / (float)Rate * 60) * loud);
            }
        }

        static void Cymbal(float[] o, int at, float loud, float shuts, float lasts, int seed)
        {
            var rng = new System.Random(seed);
            float last = 0f, more = 0f;
            for (int i = 0; i < Rate * lasts; i++) { float v = (float)rng.NextDouble() * 2f - 1f, high = v - last; last = v; float two = high - more; more = high; Add(o, at + i, two * loud * FoamSounds.Exp(-i / (float)Rate * shuts)); }
        }

        /// <summary>A fat bass with its thumb, claps and a shaker.</summary>
        internal static float[] Groove()
        {
            var o = new float[Length];
            int[] when = { 0, 3, 6, 8, 10, 11, 14 }, octave = { 0, 0, 12, 0, 0, 12, 10 };
            for (int b = 0; b < Bars; b++)
            {
                for (int k = 0; k < when.Length; k++) String(o, b * Bar + when[k] * Step, Roots[b] - 12 + octave[k], octave[k] == 12 ? 1 : 1.7f, 0.95f, 5f, octave[k] == 12 ? 2400 : 900, false);
                for (int k = 0; k < 16; k++) Cymbal(o, b * Bar + k * Step, k % 4 == 2 ? 0.06f : 0.028f, 70f, 0.05f, b * 100 + k);
                for (int q = 1; q < 4; q += 2) Clap(o, b * Bar + q * 4 * Step, 0.75f, b * 9 + q);
                if (b % 2 == 1) Clap(o, b * Bar + 15 * Step, 0.5f, 500 + b);
            }
            return Level(o, 0.8f, 0.8f);
        }

        /// <summary>Drums, and two guitars that chug and then let it ring.</summary>
        internal static float[] Band()
        {
            var guitar = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                int root = Roots[b];
                //            1 e & a 2 e & a 3 e & a 4 e & a      x: hit and ring, m: with the hand on it
                string riff = b % 4 == 3 ? "x..x..x...x.x.x." : "x..mmmx..mmmx.m.";
                for (int k = 0; k < 16; k++)
                {
                    if (riff[k] == '.') continue;
                    int until = k + 1;
                    while (until < 16 && riff[until] == '.') until++;
                    bool muted = riff[k] == 'm';
                    int note = riff[k] == 'x' && k == 12 && b % 4 != 3 ? root + 3 : root;
                    foreach (int up in new[] { 0, 7, 12 }) String(guitar, b * Bar + k * Step, note + up, muted ? 1 : until - k, up == 0 ? 0.9f : 0.75f, 2f, 3000, muted);
                }
            }
            // The amplifier has only one setting
            var box = new FoamSounds.Ringing(Rate); var top = new FoamSounds.Ringing(Rate);
            for (int i = 0; i < Length; i++) guitar[i] = box.Run((float)Math.Tanh(guitar[i] * 3.2f), 3400, 0.75f, true) * 0.55f;
            for (int i = 0; i < Length; i++) guitar[i] -= top.Run(guitar[i], 95, 0.7f, true) * 0.9f; // room for the bass
            for (int b = 0; b < Bars; b++)
            {
                foreach (int k in b % 2 == 0 ? new[] { 0, 3, 8, 10 } : new[] { 0, 3, 7, 8, 10 }) Kick(guitar, b * Bar + k * Step, 0.95f);
                for (int q = 1; q < 4; q += 2) Snare(guitar, b * Bar + q * 4 * Step, 0.62f, b * 4 + q);
                for (int k = 0; k < 16; k += 2) Cymbal(guitar, b * Bar + k * Step, 0.075f, 30f, 0.12f, b * 40 + k);
                if (b % 4 == 0) Cymbal(guitar, b * Bar, 0.16f, 3.2f, 1.1f, 900 + b);
                if (b % 4 == 3) for (int k = 0; k < 4; k++) Snare(guitar, b * Bar + (12 + k) * Step, 0.30f + 0.10f * k, 300 + b + k);
            }
            return Level(guitar, 0.9f, 0.9f);
        }

        /// <summary>The guitar that shows off. Bar, step, note, how many steps, how far it's bent up to it.</summary>
        internal static float[] Solo()
        {
            var o = new float[Length];
            int[,] tune =
            {
                { 0, 0, 76, 5, 2 }, { 0, 6, 74, 2, 0 }, { 0, 8, 71, 2, 0 }, { 0, 10, 69, 2, 0 }, { 0, 12, 71, 4, 2 },
                { 1, 0, 64, 1, 0 }, { 1, 1, 67, 1, 0 }, { 1, 2, 69, 1, 0 }, { 1, 3, 71, 1, 0 }, { 1, 4, 74, 1, 0 }, { 1, 5, 71, 1, 0 }, { 1, 6, 74, 1, 0 }, { 1, 7, 76, 1, 0 }, { 1, 8, 79, 8, 2 },
                { 2, 0, 79, 3, 0 }, { 2, 3, 78, 3, 0 }, { 2, 6, 74, 2, 0 }, { 2, 8, 71, 4, 1 }, { 2, 12, 74, 4, 0 },
                { 3, 0, 76, 3, 2 }, { 3, 3, 73, 3, 0 }, { 3, 6, 69, 4, 0 }, { 3, 10, 73, 2, 0 }, { 3, 12, 76, 4, 2 },
                { 4, 0, 83, 6, 2 }, { 4, 6, 81, 2, 0 }, { 4, 8, 79, 2, 0 }, { 4, 10, 76, 6, 2 },
                { 5, 0, 76, 1, 0 }, { 5, 1, 79, 1, 0 }, { 5, 2, 76, 1, 0 }, { 5, 3, 79, 1, 0 }, { 5, 4, 76, 1, 0 }, { 5, 5, 79, 1, 0 }, { 5, 6, 76, 1, 0 }, { 5, 7, 79, 1, 0 }, { 5, 8, 83, 8, 3 },
                { 6, 0, 84, 5, 2 }, { 6, 6, 83, 2, 0 }, { 6, 8, 79, 4, 0 }, { 6, 12, 76, 4, 1 },
                { 7, 0, 75, 6, 2 }, { 7, 6, 78, 2, 0 }, { 7, 8, 83, 8, 2 },
            };
            for (int k = 0; k < tune.GetLength(0); k++) String(o, tune[k, 0] * Bar + tune[k, 1] * Step, tune[k, 2], tune[k, 3] * 0.98f, 0.9f, 0.7f, 5200, false, tune[k, 4], tune[k, 3] >= 4 ? 0.28f : 0f);
            var box = new FoamSounds.Ringing(Rate);
            for (int i = 0; i < Length; i++) o[i] = box.Run((float)Math.Tanh(o[i] * 2.6f), 3600, 0.8f, true);
            // Off the fence, twice
            var was = (float[])o.Clone();
            for (int k = 1; k <= 2; k++) for (int i = 0; i < Length; i++) o[i] += was[(i - Step * 3 * k + Length * 2) % Length] * (k == 1 ? 0.30f : 0.12f);
            return Level(o, 0.7f, 0.7f);
        }

        static float[] Level(float[] v, float to, float drive)
        {
            float sum = 0f, peak = 1e-4f;
            foreach (float x in v) sum += x * x;
            float mean = (float)Math.Sqrt(sum / v.Length) + 1e-6f;
            for (int i = 0; i < v.Length; i++) { v[i] = (float)Math.Tanh(v[i] / mean * 0.42f * drive); peak = Math.Max(peak, Math.Abs(v[i])); }
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }
    }
}
