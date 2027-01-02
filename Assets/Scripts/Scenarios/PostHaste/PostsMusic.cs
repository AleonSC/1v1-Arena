using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Posts
{
    /// <summary>
    /// The music, made from nothing like all sounds here: eight bars on five notes above D, at 96 beats a minute, in three layers that
    /// run together. A flute, a zither and a low hum always play; the drums come in when it starts, and a quick lute and more drums
    /// when somebody has little left. When time slows down, so does the tape.
    /// </summary>
    public sealed class PostsMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 5000, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up, tape = 1f, there = 1f;
        bool on, drop;

        public PostsMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) { work = new Task<float[]>[Layers]; for (int i = 0; i < Layers; i++) { int k = i; work[i] = Task.Run(() => Layer(k)); } }
        }

        /// <summary>how: 0 calm to 1 fierce. quiet: it is over, or hasn't begun. film: only what belongs to the film is heard. speed: how fast time goes.</summary>
        public void Draw(float how, bool quiet, bool film, float speed, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Post Haste music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.8f : 0.25f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.6f : 1.1f));
            there = film && !drop ? Mathf.MoveTowards(there, 0f, dt * 1.6f) : 1f;
            if (film && drop) up = 1f; // nothing is heard of it yet, but when it is, it is all there
            tape = Mathf.MoveTowards(tape, Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed)), dt * 3.4f);
            float v = there * 0.36f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(1f, 0.75f, up);
            layers[1].volume = v * up;
            layers[2].volume = v * up * heat;
            foreach (var l in layers) l.pitch = tape; // all of them together, or they drift apart
        }

        /// <summary>From the beginning again in so many seconds, drums and all: that is the cut from the film to the fight. False: it isn't ready.</summary>
        public bool Drop(float wait)
        {
            if (!on) return false;
            double when = AudioSettings.dspTime + Math.Max(0.03, wait);
            foreach (var l in layers) { l.Stop(); l.timeSamples = 0; l.PlayScheduled(when); }
            drop = true;
            return true;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        public static float[] Layer(int which) => which == 0 ? Still() : which == 1 ? Drums() : Fierce();

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % o.Length] += v;

        /// <summary>A big drum with a slack skin. tight: how high. rim: only the stick on the wood.</summary>
        internal static void Taiko(float[] o, int at, float loud, float tight, int seed, bool rim)
        {
            var dice = new System.Random(seed);
            var skin = new NeonSounds.Ringing(Rate);
            double p = 0;
            int n = (int)(Rate * (rim ? 0.12f : 0.85f));
            for (int i = 0; i < n && (o.Length == Length || at + i < o.Length); i++)
            {
                float t = i / (float)Rate, v = (float)dice.NextDouble() * 2f - 1f, end = Math.Min(1f, (n - i) / 400f);
                if (rim) { Add(o, at + i, ((NeonSounds.Sin(880 * tight * t) + 0.7f * NeonSounds.Sin(1430 * tight * t)) * NeonSounds.Exp(-t * 70) + skin.Run(v, 2600, 1.5f) * NeonSounds.Exp(-t * 110)) * 0.45f * loud * end); continue; }
                p += (68 * tight + 62 * tight * NeonSounds.Exp(-t * 26)) / Rate;
                Add(o, at + i, ((float)Math.Tanh(NeonSounds.Sin(p) * 1.7f) * NeonSounds.Exp(-t * 6.5) + NeonSounds.Sin(p * 1.59) * NeonSounds.Exp(-t * 15) * 0.4f + skin.Run(v, 950 * tight, 0.9f) * NeonSounds.Exp(-t * 60) * 0.9f) * loud * end);
            }
        }

        /// <summary>A plucked string: a burst that goes round and round, duller each time. bends: it starts so many half tones too high, or too low.</summary>
        internal static void String(float[] o, int at, int note, float loud, float lasts, float bright, int seed, float bends = 0f)
        {
            var dice = new System.Random(seed);
            float hz = NeonSounds.Hz(note);
            int size = 1024, n = (int)(Rate * lasts);
            var line = new float[size];
            float dull = 0f, last = 0f, keep = (float)Math.Pow(0.004, 1.0 / (hz * lasts));
            double read = 0;
            int burst = (int)(Rate / hz);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, late = Rate / (hz * (float)Math.Pow(2, bends * NeonSounds.Exp(-t * 22) / 12)) - 0.5f;
                float v = 0f;
                if (i < burst) { float w = (float)dice.NextDouble() * 2f - 1f; last += (w - last) * bright; v = last; }
                read = i - late;
                if (read >= 0) { int k = (int)read; float f = (float)(read - k), s = line[k % size] * (1 - f) + line[(k + 1) % size] * f; dull += (s - dull) * 0.62f; v += (s * 0.5f + dull * 0.5f) * keep; }
                line[i % size] = v;
                Add(o, at + i, v * loud * Math.Min(1f, (n - i) / 800f));
            }
        }

        /// <summary>A bamboo flute: more breath than tone at first, a bend up into the note, and a shake that comes late.</summary>
        static void Flute(float[] o, int at, int note, float steps, float loud, int seed)
        {
            var dice = new System.Random(seed);
            NeonSounds.Ringing one = new NeonSounds.Ringing(Rate), two = new NeonSounds.Ringing(Rate);
            float hz = NeonSounds.Hz(note);
            int n = (int)(steps * Step + Rate * 0.25f);
            double p = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = i / (float)n, v = (float)dice.NextDouble() * 2f - 1f;
                float shake = Math.Min(1f, Math.Max(0f, t - 0.45f) * 2f) * 0.011f, f = hz * (1f - 0.05f * NeonSounds.Exp(-t * 11) + shake * NeonSounds.Sin(5.1 * t));
                p += f / Rate;
                float env = Math.Min(1f, t * 9f) * Math.Min(1f, (n - i) / (Rate * 0.25f)) * (0.8f + 0.2f * NeonSounds.Sin(u * 0.5));
                float tone = NeonSounds.Sin(p) + 0.32f * NeonSounds.Sin(p * 2) + 0.10f * NeonSounds.Sin(p * 3);
                float air = one.Run(v, f, 9f) * 0.45f + two.Run(v, f * 2.4f, 2f) * (0.10f + 0.5f * NeonSounds.Exp(-t * 16));
                Add(o, at + i, (tone * 0.5f + air) * env * loud);
            }
        }

        static float[] Still()
        {
            var o = new float[Length];
            // A hum, and its fifth, that come and go with every two bars
            for (int i = 0; i < Length; i++)
            {
                float t = i / (float)Rate, u = i % (Bar * 2) / (float)(Bar * 2), swell = 0.55f - 0.45f * (float)Math.Cos(u * 2 * Math.PI);
                // Whole numbers of turns in the piece, so that it closes
                double at = i / (double)Length;
                o[i] += (NeonSounds.Sin(at * 1468) + 0.5f * NeonSounds.Sin(at * 1472) + 0.35f * NeonSounds.Sin(at * 2200) + 0.18f * NeonSounds.Sin(at * 2936)) * 0.10f * swell;
            }
            int[,] flute = { { 0, 4, 74, 10 }, { 1, 0, 77, 3 }, { 1, 3, 76, 5 }, { 1, 8, 74, 7 }, { 3, 0, 69, 6 }, { 3, 6, 70, 2 }, { 3, 8, 74, 7 }, { 4, 4, 81, 9 }, { 5, 0, 82, 2 }, { 5, 2, 81, 4 }, { 5, 6, 77, 9 }, { 6, 8, 76, 4 }, { 6, 12, 77, 4 }, { 7, 0, 76, 3 }, { 7, 3, 74, 11 } };
            for (int k = 0; k < flute.GetLength(0); k++) Flute(o, flute[k, 0] * Bar + flute[k, 1] * Step, flute[k, 2], flute[k, 3], 0.34f, 50 + k);
            int[,] zither = { { 0, 0, 50 }, { 0, 2, 57 }, { 0, 3, 62 }, { 1, 14, 65 }, { 2, 0, 58 }, { 2, 2, 62 }, { 2, 3, 65 }, { 2, 6, 69 }, { 2, 8, 70 }, { 2, 9, 69 }, { 2, 10, 65 }, { 2, 12, 64 }, { 3, 0, 57 }, { 3, 2, 64 }, { 3, 14, 69 }, { 4, 0, 50 }, { 4, 1, 57 }, { 4, 2, 62 }, { 4, 3, 65 }, { 5, 14, 70 }, { 6, 0, 53 }, { 6, 2, 60 }, { 6, 3, 65 }, { 6, 5, 69 }, { 6, 6, 72 }, { 7, 0, 57 }, { 7, 2, 64 }, { 7, 3, 69 }, { 7, 8, 74 }, { 7, 9, 70 }, { 7, 10, 69 }, { 7, 12, 65 }, { 7, 14, 64 } };
            for (int k = 0; k < zither.GetLength(0); k++) String(o, zither[k, 0] * Bar + zither[k, 1] * Step, zither[k, 2], 0.75f, 2.2f, 0.42f, 90 + k, k % 5 == 3 ? 1f : 0f);
            return NeonSounds.Level(Room(o, 0.45f, 2.4f), 0.75f);
        }

        static float[] Drums()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
            {
                bool turn = b % 4 == 3;
                foreach (int k in turn ? new[] { 0, 3, 6, 8 } : new[] { 0, 6, 10 }) Taiko(o, b * Bar + k * Step, k == 0 ? 1.05f : 0.72f, k == 0 ? 0.86f : 1f, b * 20 + k, false);
                if (turn) for (int k = 10; k < 16; k++) Taiko(o, b * Bar + k * Step, 0.34f + 0.09f * (k - 10), 1.5f, b * 20 + k, false);
                foreach (int k in new[] { 4, 12 }) Taiko(o, b * Bar + k * Step, 0.8f, 1.7f, b * 20 + k + 300, false);
                for (int k = 2; k < 16; k += 4) Taiko(o, b * Bar + k * Step, k % 8 == 2 ? 0.5f : 0.75f, 1f, b * 20 + k + 600, true);
                String(o, b * Bar, new[] { 38, 38, 34, 33, 38, 38, 41, 33 }[b], 1.0f, 1.8f, 0.25f, 500 + b);
                String(o, b * Bar + 6 * Step, new[] { 38, 45, 34, 33, 38, 45, 41, 40 }[b], 0.8f, 1.0f, 0.25f, 520 + b);
            }
            return NeonSounds.Level(Room(o, 0.25f, 1.1f), 0.9f);
        }

        static float[] Fierce()
        {
            var o = new float[Length];
            int[][] runs = { new[] { 62, 62, 69, 62, 70, 69, 65, 64 }, new[] { 62, 62, 65, 64, 62, 58, 57, 58 }, new[] { 58, 58, 65, 58, 69, 65, 64, 62 }, new[] { 57, 57, 64, 57, 65, 64, 62, 64 } };
            for (int b = 0; b < Bars; b++)
            {
                var run = runs[b % 4];
                for (int k = 0; k < 16; k++)
                {
                    int note = run[k % 8] + (b >= 4 && k >= 8 ? 12 : 0);
                    String(o, b * Bar + k * Step, note, k % 4 == 0 ? 0.95f : 0.6f, 0.34f, 0.85f, b * 30 + k, k % 8 == 2 ? -1f : 0f);
                    if (k % 2 == 1) Taiko(o, b * Bar + k * Step, 0.24f + (k % 4 == 3 ? 0.12f : 0f), 2.1f, b * 30 + k + 900, false);
                }
            }
            return NeonSounds.Level(Room(o, 0.18f, 0.8f), 0.7f);
        }

        /// <summary>An echo that goes round as well: it starts three seconds early, and those are thrown away. What is too low to hear goes, too.</summary>
        static float[] Room(float[] o, float much, float lasts)
        {
            var two = new float[o.Length + Rate * 3];
            float low = 0f, lower = 0f;
            for (int i = 0; i < two.Length; i++) { float v = o[(i + o.Length - Rate * 3) % o.Length]; low += (v - low) * 0.007f; v -= low; lower += (v - lower) * 0.007f; two[i] = v - lower; }
            var wet = NeonSounds.Echoed(two, much, lasts);
            for (int i = 0; i < o.Length; i++) o[i] = wet[i + Rate * 3];
            return o;
        }
    }
}
