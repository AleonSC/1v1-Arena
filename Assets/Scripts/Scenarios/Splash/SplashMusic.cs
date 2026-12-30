using System;
using System.Threading.Tasks;
using Neon;
using UnityEngine;

namespace Splash
{
    /// <summary>
    /// The music, made from nothing like all sounds here: sixteen bars above D at 160 beats a minute, in three layers that run together.
    /// A lute picks at it from the start, drums and a growling bass come in with the fight, and a lead over quicker drums once somebody has
    /// little left. It stops dead for the panels, and in slow motion it sinks.
    /// </summary>
    public sealed class SplashMusic
    {
        // Four to a beat
        public const int Rate = 32000;
        const int Step = 3000, Bar = Step * 16, Bars = 16, Length = Bar * Bars, Layers = 3;
        static Task<float[]>[] work;
        static readonly AudioClip[] clips = new AudioClip[Layers];

        readonly AudioSource[] layers = new AudioSource[Layers];
        float heat, up, tape = 1f, hush = 1f;
        bool on;

        public SplashMusic(GameObject host)
        {
            for (int i = 0; i < Layers; i++) { layers[i] = host.AddComponent<AudioSource>(); layers[i].loop = true; layers[i].playOnAwake = false; layers[i].spatialBlend = 0f; layers[i].volume = 0f; }
            if (work == null) { work = new Task<float[]>[Layers]; for (int i = 0; i < Layers; i++) { int k = i; work[i] = Task.Run(() => Layer(k)); } }
        }

        /// <summary>how: 0 calm to 1 fierce. quiet: it is over, or hasn't begun. still: not a sound, for the panels. speed: how fast time goes.</summary>
        public void Draw(float how, bool quiet, bool still, float speed, float dt)
        {
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            if (!on)
            {
                foreach (var w in work) if (!w.IsCompleted || w.IsFaulted) return;
                for (int i = 0; i < Layers; i++)
                {
                    if (clips[i] == null) { clips[i] = AudioClip.Create("Splash Page music " + i, Length, 1, Rate, false); clips[i].SetData(work[i].Result, 0); clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset; }
                    layers[i].clip = clips[i];
                }
                double when = AudioSettings.dspTime + 0.1;
                foreach (var l in layers) l.PlayScheduled(when);
                on = true;
            }
            heat = Mathf.MoveTowards(heat, how, dt * (how > heat ? 0.9f : 0.25f));
            up = Mathf.MoveTowards(up, quiet ? 0f : 1f, dt * (quiet ? 1.8f : 1.6f));
            hush = Mathf.MoveTowards(hush, still ? 0f : 1f, dt * (still ? 14f : 3f));
            tape = Mathf.MoveTowards(tape, Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(speed)), dt * 3.6f);
            float v = 0.34f * hush * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : 0.4f);
            layers[0].volume = v * Mathf.Lerp(0.95f, 1.15f, up);
            layers[1].volume = v * up * 0.72f;
            layers[2].volume = v * up * heat * 0.85f;
            foreach (var l in layers) l.pitch = tape; // all of them together, or they drift apart
        }

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>The bass of every bar, in half tones above D: four bars that come four times, the last time another way.</summary>
        static readonly int[] roots = { 0, 0, -4, -2, 0, 0, 3, 1, 0, 0, -4, -2, -7, -4, -2, 1 };
        /// <summary>What the lute picks, step by step, two bars long. -1: nothing.</summary>
        static readonly int[] riff = { 12, -1, 12, 15, -1, 12, -1, 10, 12, -1, 7, -1, 10, -1, 12, -1, 12, -1, 12, 15, -1, 17, -1, 15, 13, -1, 12, -1, 10, -1, 7, -1 };
        /// <summary>The lead: step, how long, and how high.</summary>
        static readonly (int At, int Long, int Note)[] lead =
        {
            (0, 12, 24), (12, 4, 27), (16, 10, 26), (26, 6, 22), (32, 12, 20), (44, 4, 22), (48, 8, 24), (56, 8, 25),
            (64, 12, 27), (76, 4, 29), (80, 10, 27), (90, 6, 24), (96, 12, 27), (108, 4, 25), (112, 16, 24),
        };

        public static float[] Layer(int which)
        {
            var o = new float[Length];
            if (which == 0) Lute(o); else if (which == 1) Fight(o); else Fierce(o);
            return NeonSounds.Level(o, 0.9f);
        }

        /// <summary>Everything goes round: what is still ringing at the end is heard at the beginning.</summary>
        static void Add(float[] o, int at, float v) => o[at % Length] += v;

        /// <summary>A plucked string that buzzes against the neck.</summary>
        static void Pluck(float[] o, int at, int note, float loud, float lasts, int seed)
        {
            var dice = new System.Random(seed);
            float late = Rate / NeonSounds.Hz(note) - 0.5f, last = 0f, dull = 0f, keep = (float)Math.Pow(0.004, 1.0 / (NeonSounds.Hz(note) * lasts));
            int n = (int)(Rate * lasts), burst = (int)late;
            var line = new float[1024];
            for (int i = 0; i < n; i++)
            {
                float v = 0f;
                if (i < burst) { last += ((float)dice.NextDouble() * 2f - 1f - last) * 0.75f; v = last; }
                float read = i - late;
                if (read >= 0f) { int k = (int)read; float f = read - k, s = line[k % 1024] * (1 - f) + line[(k + 1) % 1024] * f; dull += (s - dull) * 0.7f; v += dull * keep; }
                line[i % 1024] = v;
                float buzz = v + 0.35f * Math.Max(0f, v - 0.18f) * 3f;
                Add(o, at + i, buzz * loud * Math.Min(1f, (n - i) / 600f));
            }
            // the plectrum on the skin
            for (int i = 0; i < 500; i++) Add(o, at + i, ((float)dice.NextDouble() * 2f - 1f) * NeonSounds.Exp(-i / 70.0) * loud * 0.35f);
        }

        static void Drum(float[] o, int at, float loud, float hz, float falls, float skin, int seed)
        {
            var dice = new System.Random(seed); var ring = new NeonSounds.Ringing(Rate);
            double p = 0; int n = (int)(Rate * Math.Min(0.9f, 5f / falls));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                p += (hz + hz * 1.6 * NeonSounds.Exp(-t * 32)) / Rate;
                Add(o, at + i, ((float)Math.Tanh(NeonSounds.Sin(p) * 2f) * NeonSounds.Exp(-t * falls) + ring.Run((float)dice.NextDouble() * 2f - 1f, 1100, 0.9f) * NeonSounds.Exp(-t * 48) * skin) * loud * Math.Min(1f, (n - i) / 400f));
            }
        }

        static void Snare(float[] o, int at, float loud, int seed)
        {
            var dice = new System.Random(seed); var ring = new NeonSounds.Ringing(Rate);
            for (int i = 0; i < 6400; i++)
            {
                float t = i / (float)Rate, v = (float)dice.NextDouble() * 2f - 1f;
                Add(o, at + i, (ring.Run(v, 2100, 0.7f) * NeonSounds.Exp(-t * 19) * 1.1f + NeonSounds.Sin(205 * t) * NeonSounds.Exp(-t * 30) * 0.8f + v * NeonSounds.Exp(-t * 90) * 0.5f) * loud * Math.Min(1f, (6400 - i) / 600f));
            }
        }

        static void Hat(float[] o, int at, float loud, float falls, int seed)
        {
            var dice = new System.Random(seed); float low = 0f; int n = (int)(Rate * Math.Min(0.25f, 5f / falls));
            for (int i = 0; i < n; i++) { float v = (float)dice.NextDouble() * 2f - 1f; low += (v - low) * 0.55f; Add(o, at + i, (v - low) * NeonSounds.Exp(-i * falls / Rate) * loud * Math.Min(1f, (n - i) / 100f)); }
        }

        /// <summary>A string through a small amplifier that is turned up all the way: a note and its fifth.</summary>
        static void Growl(float[] o, int at, int note, int steps, float loud, bool fifth)
        {
            float hz = NeonSounds.Hz(note), dull = 0f, dull2 = 0f; double a = 0, b = 0.3, c = 0.6;
            int n = steps * Step - 300;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                a += hz / Rate; b += hz * 1.006 / Rate; c += hz * 1.4983 / Rate;
                float v = NeonSounds.Saw(a) + NeonSounds.Saw(b) + (fifth ? NeonSounds.Saw(c) : 0f), open = 0.12f + 0.22f * NeonSounds.Exp(-t * 7);
                v = (float)Math.Tanh(v * 1.8f);
                dull += (v - dull) * open; dull2 += (dull - dull2) * open;
                Add(o, at + i, dull2 * loud * Math.Min(1f, i / 60f) * Math.Min(1f, (n - i) / 500f) * (0.55f + 0.45f * NeonSounds.Exp(-t * 5)));
            }
        }

        static void Lute(float[] o)
        {
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 16; k++)
                {
                    int note = riff[b % 2 * 16 + k];
                    if (note < 0 || b >= 12 && k % 4 == 3) continue;
                    int shift = b >= 12 ? roots[b] + (roots[b] < -3 ? 7 : 0) : 0;
                    Pluck(o, (b * 16 + k) * Step, 50 + note + shift, k % 8 == 0 ? 0.75f : 0.5f, 0.55f, b * 16 + k + 1);
                }
        }

        static void Fight(float[] o)
        {
            for (int b = 0; b < Bars; b++)
            {
                int at = b * Bar, root = 38 + roots[b];
                bool fill = b % 4 == 3;
                foreach (int k in b % 2 == 0 ? new[] { 0, 6, 8, 11 } : new[] { 0, 3, 8, 14 }) Drum(o, at + k * Step, k == 0 ? 1f : 0.8f, 47, 9, 0.5f, at + k);
                Snare(o, at + 4 * Step, 0.6f, at + 41); if (!fill) Snare(o, at + 12 * Step, 0.6f, at + 42);
                if (fill) for (int k = 10; k < 16; k++) Drum(o, at + k * Step, 0.45f + 0.09f * (k - 10), 118 - 9 * (k - 10), 11, 0.7f, at + 80 + k);
                for (int k = 0; k < 16; k += 2) Hat(o, at + k * Step, k % 4 == 2 ? 0.30f : 0.17f, k % 4 == 2 ? 26 : 60, at + k + 200);
                foreach (var (k, l) in new[] { (0, 3), (3, 3), (6, 2), (8, 3), (11, 3), (14, 2) }) Growl(o, at + k * Step, root + (k == 14 ? 12 : 0), l, 0.62f, k == 0 || k == 8);
            }
        }

        static void Fierce(float[] o)
        {
            for (int turn = 0; turn < 2; turn++)
                foreach (var (at, l, note) in lead)
                {
                    int from = (turn * 128 + at) * Step, n = l * Step; float hz = NeonSounds.Hz(50 + note), dull = 0f; double p = 0, q = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)Rate, shake = Math.Min(1f, t * 3f) * 0.006f * NeonSounds.Sin(6.1 * t);
                        p += hz * (1 + shake - 0.03f * NeonSounds.Exp(-t * 40)) / Rate; q += hz * 1.004 * (1 + shake) / Rate;
                        dull += ((float)Math.Tanh((NeonSounds.Saw(p) + NeonSounds.Saw(q)) * 1.2f) - dull) * 0.24f;
                        Add(o, from + i, dull * 0.36f * Math.Min(1f, i / 200f) * Math.Min(1f, (n - i) / 900f));
                    }
                }
            for (int b = 0; b < Bars; b++)
                for (int k = 0; k < 16; k++)
                {
                    int at = (b * 16 + k) * Step;
                    if (k % 2 == 1) Hat(o, at, 0.16f, 70, at + 5);
                    if ((k * 5 + b * 3) % 8 < 3) Drum(o, at, 0.36f, k % 4 < 2 ? 132 : 98, 14, 0.8f, at + 9);
                }
        }
    }
}
