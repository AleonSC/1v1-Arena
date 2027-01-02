using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Bull
{
    /// <summary>
    /// The piano under the screen, made from nothing like all sounds here: a rag, eight bars in C, in three layers that run together. The left
    /// hand, up and down; the right hand; and, once the bull is wild, somebody with a drum and wood blocks. The angrier the bull, the faster they all play.
    /// </summary>
    public sealed class BullMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 3750, Bar = Step * 16, Bars = 8, Length = Bar * Bars, Layers = 3;
        static readonly int[][] Chords = { new[] { 60, 64, 67 }, new[] { 61, 64, 67 }, new[] { 62, 65, 69 }, new[] { 59, 65, 67 }, new[] { 60, 64, 67 }, new[] { 60, 64, 70 }, new[] { 60, 65, 69 }, new[] { 59, 65, 67 } };
        static readonly int[] Roots = { 48, 45, 50, 43, 48, 48, 41, 43 }, Fifths = { 43, 52, 45, 50, 43, 52, 42, 47 };
        /// <summary>The right hand: sixteen steps a bar. 0: it goes on, -1: nothing.</summary>
        static readonly int[][] Tune =
        {
            new[] { 76, 79, 0, 76, 79, 0, 84, 0, 83, 84, 0, 79, 76, 0, 72, 0 }, new[] { 73, 76, 0, 79, 82, 0, 81, 0, 79, 76, 0, 73, 76, 0, -1, 0 },
            new[] { 77, 81, 0, 77, 81, 0, 86, 0, 84, 81, 0, 77, 74, 0, 77, 0 }, new[] { 74, 77, 0, 79, 83, 0, 86, 0, 83, 79, 0, 77, 74, 0, 71, 0 },
            new[] { 76, 79, 0, 76, 84, 0, 88, 0, 87, 88, 0, 84, 79, 0, 76, 0 }, new[] { 82, 79, 0, 76, 82, 0, 84, 0, 82, 79, 0, 76, 72, 0, 70, 0 },
            new[] { 69, 72, 0, 77, 81, 0, 84, 0, 78, 81, 0, 84, 87, 0, 84, 0 }, new[] { 83, 79, 0, 77, 74, 0, 71, 0, 72, 0, 67, 0, 71, 72, 74, 0 },
        };
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up;
        bool on;

        public BullMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) work = new[] { Task.Run(Left), Task.Run(Right), Task.Run(Drums) };
        }

        /// <summary>how: 0 nobody rides, 0.25 it trots, to 1: it is furious. quiet: nobody plays.</summary>
        public void Draw(float how, bool quiet, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Bull music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * 0.8f);
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 2.2f : 1.3f));
            float v = 0.36f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f), fast = 0.90f + 0.34f * heat;
            layers[0].volume = v * up * Mathf.Lerp(0.6f, 1f, heat * 3f);
            layers[1].volume = v * up * Mathf.Clamp01(heat * 5f);
            layers[2].volume = v * up * Mathf.Clamp01((heat - 0.35f) * 2.2f) * 0.8f;
            foreach (var l in layers) l.pitch = fast;
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static float Sin(double p) => NeonSounds.Sin(p);
        static float Exp(double v) => NeonSounds.Exp(v);

        /// <summary>The layers one after the other, for whoever wants to hear them without the game (Tools/BullPress).</summary>
        public static float[][] All() => new[] { Left(), Right(), Drums() };

        /// <summary>One string of an old piano that should have been tuned long ago: two of them, not quite the same.</summary>
        static void Piano(float[] o, int at, int note, float loud, float seconds)
        {
            float hz = NeonSounds.Hz(note), dull = 1.6f + 60f / hz; int n = (int)(Rate * seconds);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, s = 0f;
                for (int k = 1; k <= 6; k++) { double q = t * hz * k * (1 + 0.0004 * k * k); s += (Sin(q) + 0.8f * Sin(q * 1.0065)) * Exp(-t * (2.0 + k * dull * 1.4)) / (k * 0.8f + 0.4f); }
                s += 0.25f * Sin(t * 1870) * Exp(-t * 130); // the hammer
                int j = (at + i) % Length;
                o[j] += s * Math.Min(1f, t * 900f) * Math.Min(1f, (n - i) / 900f) * loud;
            }
        }

        static float[] Left()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
                for (int beat = 0; beat < 4; beat++)
                {
                    int at = b * Bar + beat * 4 * Step;
                    if (beat % 2 == 0) { int root = beat == 0 ? Roots[b] : Fifths[b]; Piano(o, at, root, 0.62f, 0.42f); Piano(o, at, root - 12, 0.55f, 0.42f); }
                    else foreach (int note in Chords[b]) Piano(o, at, note, 0.24f, 0.24f);
                }
            return NeonSounds.Level(o, 0.8f);
        }

        static float[] Right()
        {
            var o = new float[Length];
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 16; k++)
                {
                    int note = Tune[b][k];
                    if (note <= 0) continue;
                    int more = 1;
                    while (k + more < 16 && Tune[b][k + more] == 0) more++;
                    float loud = k % 4 == 0 ? 0.52f : more > 1 ? 0.48f : 0.36f, seconds = 0.10f + more * 0.13f;
                    Piano(o, b * Bar + k * Step, note, loud, seconds);
                    if (more > 1) Piano(o, b * Bar + k * Step, note - 12, loud * 0.55f, seconds);
                }
            return NeonSounds.Level(o, 0.8f);
        }

        static float[] Drums()
        {
            var o = new float[Length]; var rng = new System.Random(5);
            // Snare 1 light, 2 hard; wood blocks high and low
            int[] snare = { 0, 0, 1, 1, 2, 0, 1, 0, 0, 1, 1, 0, 2, 0, 1, 1 }, wood = { 1, 0, 2, 0, 1, 1, 0, 2, 0, 1, 0, 2, 1, 0, 2, 2 };
            for (int k = 0; k < Bars * 16; k++)
            {
                int hit = snare[k % 16];
                if (k / 16 % 8 == 7 && k % 16 > 7) hit = 1 + k % 2;
                if (hit > 0)
                {
                    var skin = new NeonSounds.Ringing(Rate);
                    for (int i = 0; i < Rate * 0.12f; i++) { float t = i / (float)Rate; o[(k * Step + i) % Length] += (skin.Run((float)rng.NextDouble() * 2f - 1f, 2300f, 0.6f) * Exp(-t * 34) + 0.35f * Sin(t * 205) * Exp(-t * 42)) * Math.Min(1f, t * 1200f) * (hit == 2 ? 0.9f : 0.32f); }
                }
                if (wood[k % 16] > 0) { float hz = wood[k % 16] == 1 ? 1240f : 930f; for (int i = 0; i < Rate * 0.06f; i++) { float t = i / (float)Rate; o[(k * Step + i) % Length] += (Sin(t * hz) + 0.4f * Sin(t * hz * 2.7)) * Exp(-t * 95) * Math.Min(1f, t * 2000f) * 0.42f; } }
                if (k % 8 == 0) for (int i = 0; i < Rate * 0.2f; i++) { float t = i / (float)Rate; o[(k * Step + i) % Length] += Sin(t * (58 + 40 * Exp(-t * 40))) * Exp(-t * 19) * Math.Min(1f, t * 500f) * 0.9f; }
            }
            return NeonSounds.Level(o, 0.75f);
        }
    }
}
