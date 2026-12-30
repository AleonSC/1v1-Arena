using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// The music, made from nothing like all sounds here: eight bars above A at 104 beats a minute, in three layers that run together. A low
    /// line and glass bells are there from the start, big drums come in with the fight, and quicker ones over a pulse once somebody is close
    /// to losing. It sinks as time slows down.
    /// </summary>
    public sealed class DressMusic
    {
        // Four to a beat
        const int Rate = 32000, Step = 4615, Steps = 128, Length = Step * Steps, Layers = 3;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up, tape = 1f;
        bool on;

        public DressMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) { work = new Task<float[]>[Layers]; for (int i = 0; i < Layers; i++) { int k = i; work[i] = Task.Run(() => Layer(k)); } }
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
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Dress Code music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.9f : 0.25f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * 1.6f);
            tape = Mathf.MoveTowards(tape, Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(speed)), dt * 3.6f);
            float v = 0.36f * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.8f, 1f, up);
            layers[1].volume = v * up;
            layers[2].volume = v * up * heat * 0.8f;
            foreach (var l in layers) l.pitch = tape; // all of them together, or they drift apart
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        static readonly int[] when = { 0, 3, 8, 11, 16, 19, 24, 30 };
        /// <summary>The low line, in half tones above A, two bars at a time.</summary>
        static readonly int[][] line = { new[] { 0, 0, 3, 0, 5, 0, -2, 1 }, new[] { 0, 0, 3, 0, 5, 7, 3, 1 }, new[] { -4, -4, 0, -4, 3, -4, -2, -2 }, new[] { -2, -2, 1, -2, 5, 3, 1, -1 } };
        /// <summary>The bells: step, and how high.</summary>
        static readonly (int At, int Note)[] bells = { (0, 24), (6, 27), (12, 31), (22, 29), (32, 24), (38, 27), (44, 34), (54, 31), (64, 32), (70, 27), (76, 31), (86, 27), (96, 29), (102, 34), (108, 31), (118, 25) };

        public static float[] Layer(int which)
        {
            var o = new float[Length];
            for (int i = 0; i < Steps; i++)
            {
                int s = i % 32;
                if (which == 0)
                {
                    int k = Array.IndexOf(when, s);
                    if (k >= 0) Low(o, i * Step, line[i / 32][k], s == 0 || s == 16 ? 3.2f : 2f);
                    foreach (var b in bells) if (b.At == i) { Bell(o, i * Step, b.Note, 0.2f); Bell(o, (i + 3) * Step, b.Note, 0.07f); }
                }
                else if (which == 1)
                {
                    if (Array.IndexOf(new[] { 0, 6, 10, 16, 22, 26, 28 }, s) >= 0) Drum(o, i * Step, s % 16 == 0 ? 0.95f : 0.62f, s % 16 == 0 ? 52 : 74, i);
                    if (s % 8 == 4) Clap(o, i * Step, 0.42f, i);
                    if (i % 2 == 0) Hat(o, i * Step, s % 4 == 2 ? 0.14f : 0.07f, i);
                }
                else
                {
                    if (Array.IndexOf(new[] { 3, 13, 14, 19, 29, 31 }, s) >= 0) Drum(o, i * Step, 0.6f, 118 + 18 * (s % 3), i + 900);
                    if (i % 2 == 1) Hat(o, i * Step, 0.13f, i + 300);
                    Pulse(o, i * Step, line[i / 32][s / 4] + (i % 4 == 2 ? 24 : 12), i % 4 == 0 ? 0.3f : 0.18f);
                }
            }
            return NeonSounds.Level(o, 0.9f);
        }

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;
        static double Hz(int note) => 55.0 * Math.Pow(2, note / 12.0);

        static void Low(float[] o, int at, int note, float steps)
        {
            double p = 0, hz = Hz(note); float dull = 0f; int n = (int)(steps * Step);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                p += hz / Rate;
                float v = (float)Math.Tanh(NeonSounds.Saw(p) * 1.4f + NeonSounds.Sin(p) * 1.2f);
                dull += (v - dull) * (0.03f + 0.22f * NeonSounds.Exp(-t * 11));
                Add(o, at + i, (dull * 0.55f + NeonSounds.Sin(p) * 0.4f) * Math.Min(1f, i / 90f) * Math.Min(1f, (n - i) / 900f));
            }
        }

        static void Bell(float[] o, int at, int note, float loud)
        {
            double hz = Hz(note); int n = (int)(Rate * 2.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                Add(o, at + i, NeonSounds.Sin(hz * t + 0.32 * NeonSounds.Sin(hz * 3.5 * t) * NeonSounds.Exp(-t * 7)) * NeonSounds.Exp(-t * 2.6) * loud * Math.Min(1f, i / 50f) * Math.Min(1f, (n - i) / 2000f));
            }
        }

        static void Drum(float[] o, int at, float loud, float hz, int seed)
        {
            var dice = new System.Random(seed); var ring = new NeonSounds.Ringing(Rate);
            double p = 0; int n = (int)(Rate * 0.75f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                p += (hz + hz * 1.3 * NeonSounds.Exp(-t * 30)) / Rate;
                Add(o, at + i, ((float)Math.Tanh(NeonSounds.Sin(p) * 1.9f) * NeonSounds.Exp(-t * 8.5) + ring.Run((float)dice.NextDouble() * 2f - 1f, 900, 0.9f) * NeonSounds.Exp(-t * 46) * 0.5f) * loud * Math.Min(1f, (n - i) / 900f));
            }
        }

        static void Clap(float[] o, int at, float loud, int seed)
        {
            var dice = new System.Random(seed); var ring = new NeonSounds.Ringing(Rate);
            for (int i = 0; i < 5000; i++)
            {
                float t = i / (float)Rate, open = t < 0.022f ? NeonSounds.Exp(-(t % 0.011f) * 320) : NeonSounds.Exp(-(t - 0.022f) * 26);
                Add(o, at + i, ring.Run((float)dice.NextDouble() * 2f - 1f, 1500, 1f) * open * loud * Math.Min(1f, (5000 - i) / 300f));
            }
        }

        static void Hat(float[] o, int at, float loud, int seed)
        {
            var dice = new System.Random(seed); float low = 0f;
            for (int i = 0; i < 1600; i++) { float v = (float)dice.NextDouble() * 2f - 1f; low += (v - low) * 0.5f; Add(o, at + i, (v - low) * NeonSounds.Exp(-i * 95.0 / Rate) * loud); }
        }

        static void Pulse(float[] o, int at, int note, float loud)
        {
            double p = 0, hz = Hz(note); float dull = 0f; const int n = Step * 9 / 10;
            for (int i = 0; i < n; i++)
            {
                p += hz / Rate;
                dull += (NeonSounds.Saw(p) - dull) * (0.06f + 0.3f * NeonSounds.Exp(-i * 22.0 / Rate));
                Add(o, at + i, dull * loud * Math.Min(1f, i / 60f) * Math.Min(1f, (n - i) / 500f));
            }
        }
    }
}
