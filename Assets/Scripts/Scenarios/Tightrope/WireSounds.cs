using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Wire
{
    /// <summary>What the gorge can sound like. The two of the music run side by side; Drums is faded in when it gets close.</summary>
    public enum WireNoise
    {
        Strings, Drums, // the music
        Air, Gale, Creaking,
        Step1, Step2, Step3, Swing1, Swing2, Hit1, Hit2, Clash1, Clash2, Grunt1, Grunt2, Yell, Splash, Gong, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class WireSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)WireNoise.Count];
        static readonly Queue<KeyValuePair<WireNoise, Samples>> made = new Queue<KeyValuePair<WireNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(WireNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)WireNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Tightrope sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)WireNoise.Count) return;
                Samples samples = null;
                try { samples = WireSynth.Make((WireNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<WireNoise, Samples>((WireNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<WireNoise, Samples> one;
            lock (made)
            {
                if (made.Count == 0) return;
                one = made.Dequeue();
            }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create(one.Key.ToString(), s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }
    }

    /// <summary>The sounds themselves, made from nothing but sines and noise.</summary>
    public static class WireSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Struck bamboo: a hollow note and two short, high ones.</summary>
        static float Bamboo(float t, float hz, float decay) =>
            Sin(hz * t) * Exp(-t * decay) + 0.55f * Sin(hz * 2.76f * t + 0.2f) * Exp(-t * decay * 2.1f) + 0.35f * Sin(hz * 5.4f * t + 0.4f) * Exp(-t * decay * 3.6f);

        public static Samples Make(WireNoise noise)
        {
            var hiss = new Hiss(701 + (int)noise * 29);
            Filter a, b, c;
            float p = 0;
            int n = (int)noise;
            switch (noise)
            {
                case WireNoise.Strings: case WireNoise.Drums: return new WireMusic(noise == WireNoise.Drums).Made;

                // ---- Loops
                case WireNoise.Air: // a wide valley, and a river a long way down
                    a = new Filter(420, 0.7f); b = new Filter(2600, 0.6f);
                    return HeistSynth.Round(6f, 0.5f, t => { float w = hiss.Next(); a.Tune(340 + 160 * Sin(t / 6f) + 70 * Sin(t / 2f), 0.8f); a.Run(w); b.Run(w); return a.Low * (1 + 0.35f * Sin(t / 3f)) + b.Low * 0.10f; });
                case WireNoise.Gale: // the same wind, and it means it
                    a = new Filter(600, 3); b = new Filter(1100, 5);
                    return HeistSynth.Round(5f, 0.7f, t => { float w = hiss.Next(); a.Tune(520 + 260 * Sin(t / 5f) + 120 * Sin(t * 0.6f), 2.6f); b.Tune(980 + 330 * Sin(t * 0.4f + 0.3f), 7); a.Run(w); b.Run(w); return a.Band * 1.2f + b.Band * 0.55f * (0.6f + 0.4f * Sin(t * 0.8f)); });
                case WireNoise.Creaking: // hemp under load
                    a = new Filter(520, 7); b = new Filter(930, 9);
                    return HeistSynth.Round(3f, 0.6f, t =>
                    {
                        float slip = Sin(t / 3f * 2) * 0.5f + Sin(t / 3f * 5) * 0.3f, k = (t * (38 + 0) + slip * 3) % 1f;
                        float w = hiss.Next() * 0.25f + (Exp(-k * 9) * 2 - 0.4f);
                        a.Run(w); b.Run(w);
                        return (a.Band + b.Band * 0.6f) * (0.35f + 0.65f * Clamp01(slip * 2));
                    });

                // ---- Feet
                case WireNoise.Step1: case WireNoise.Step2: case WireNoise.Step3: // soft shoes; the rope answers
                    a = new Filter(430 + 90 * (n - (int)WireNoise.Step1), 6); b = new Filter(900, 1);
                    return HeistSynth.One(0.34f, 0.7f, t =>
                    {
                        float w = hiss.Next(), k = (t * (52 + 9 * (n - (int)WireNoise.Step1)) + t * t * 40) % 1f;
                        a.Run((Exp(-k * 8) * 2 - 0.5f) + w * 0.2f); b.Run(w);
                        return b.Band * Exp(-t * 60) * 1.2f + Sin(88 * t) * Exp(-t * 40) + a.Band * Clamp01(t * 20) * Exp(-t * 11) * 0.7f;
                    });

                // ---- Sticks
                case WireNoise.Swing1: case WireNoise.Swing2: // three metres of bamboo through the air
                    a = new Filter(600, 2);
                    return HeistSynth.One(0.42f, 0.8f, t =>
                    {
                        float k = t / 0.42f, fast = (float)Math.Sin(Math.PI * Math.Pow(k, 1.6));
                        a.Tune(260 + 1250 * fast + (noise == WireNoise.Swing2 ? 160 : 0), 2.4f);
                        a.Run(hiss.Next());
                        return a.Band * fast * fast + Sin((95 + 90 * fast) * t) * fast * 0.15f;
                    });
                case WireNoise.Hit1: case WireNoise.Hit2: // on a shoulder: cloth, and somebody under it
                    a = new Filter(520, 1.3f); b = new Filter(2300, 1);
                    return HeistSynth.One(0.45f, 1f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        return Drive(Sin((noise == WireNoise.Hit1 ? 104 : 92) * t - 60 * t * t) * Exp(-t * 19) * 1.6f + a.Band * Exp(-t * 32) * 2 + b.Band * Exp(-t * 95) * 1.1f + Bamboo(t, noise == WireNoise.Hit1 ? 392 : 349, 30) * 0.75f);
                    });
                case WireNoise.Clash1: case WireNoise.Clash2: // bamboo on bamboo
                    a = new Filter(3100, 1.2f);
                    return HeistSynth.One(0.6f, 0.95f, t =>
                    {
                        float hz = noise == WireNoise.Clash1 ? 587 : 523, k = Math.Max(0, t - 0.055f);
                        a.Run(hiss.Next());
                        return Drive(Bamboo(t, hz, 17) * 1.5f + Bamboo(t, hz * 1.34f, 23) + a.Band * Exp(-t * 130) * 2.2f + (t > 0.055f ? Bamboo(k, hz * 1.12f, 34) * 0.55f : 0));
                    });

                // ---- The two of them
                case WireNoise.Grunt1: case WireNoise.Grunt2:
                    a = new Filter(noise == WireNoise.Grunt1 ? 700 : 620, 5); b = new Filter(1250, 6); c = new Filter(3000, 0.8f);
                    return HeistSynth.One(0.34f, 0.75f, t =>
                    {
                        p += (noise == WireNoise.Grunt1 ? 158 : 141) * (1 + 0.3f * Exp(-t * 16) - 0.7f * t) / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 1.2f) + hiss.Next() * 0.35f;
                        a.Run(v); b.Run(v);
                        c.Run((a.Band * 1.4f + b.Band * 0.7f) * Clamp01(t * 50) * Exp(-t * 11));
                        return c.Low;
                    });
                case WireNoise.Yell: // all the way down
                    a = new Filter(850, 4); b = new Filter(1350, 5); c = new Filter(2700, 5);
                    return HeistSynth.One(1.9f, 0.8f, t =>
                    {
                        float hz = 330 * (1 + 0.35f * Clamp01(t * 5)) * (1 - 0.34f * Clamp01((t - 0.3f) / 1.6f)) * (1 + 0.022f * Sin(6.2f * t) * Clamp01(t * 2));
                        p += hz / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 0.9f + 0.4f * Sin(p)) + hiss.Next() * 0.1f;
                        a.Run(v); b.Run(v); c.Run(v);
                        return (a.Band * 1.3f + b.Band + c.Band * 0.35f) * Clamp01(t * 22) * (float)Math.Pow(1 - t / 1.9f, 1.4);
                    });
                case WireNoise.Splash: // far below, and the walls give it back
                    a = new Filter(900, 0.8f); b = new Filter(300, 0.9f);
                    return HeistSynth.One(2.4f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Tune(1900 * Exp(-t * 2.2f) + 420, 0.8f); a.Run(w); b.Run(w);
                        for (int i = 0; i < 3; i++) { float k = t - i * 0.31f; if (k > 0) v += (a.Band * Exp(-k * 4.6f) + b.Low * Exp(-k * 9) * 2.4f) * (float)Math.Pow(0.36f, i); }
                        return v;
                    });
                case WireNoise.Gong:
                    return HeistSynth.One(3.2f, 0.9f, t =>
                    {
                        float v = 0, swell = 1 - 0.7f * Exp(-t * 7);
                        float[] at = { 1f, 1.49f, 2.03f, 2.67f, 3.31f, 4.12f }, loud = { 1f, 0.6f, 0.7f, 0.45f, 0.4f, 0.3f };
                        for (int i = 0; i < at.Length; i++) v += Sin(98 * at[i] * (1 + 0.012f * Exp(-t * 3)) * t + i * 0.17f) * loud[i] * Exp(-t * (0.9f + i * 0.5f)) * (i == 0 ? 1 : swell);
                        return v;
                    });
                case WireNoise.Tick: return HeistSynth.One(0.16f, 0.6f, t => Bamboo(t, 880, 46));
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars at 84 beats a minute, on five notes. Strings is a zither and a flute over the valley; Drums is
    /// what stands at the end of the rope.
    /// </summary>
    sealed class WireMusic
    {
        const int Rate = 32000, Step = 5714, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        /// <summary>D, the way old tunes have it: D E G A B. Counted in steps of that scale from the D under middle C.</summary>
        static readonly int[] Scale = { 0, 2, 5, 7, 9 };
        static int Note(int step) { int o = (int)Math.Floor(step / 5f); return 50 + 12 * o + Scale[step - o * 5]; }

        // One figure to a bar: which sixteenth, and which step of the scale.
        static readonly int[][] Plucks =
        {
            new[] { 0, 0, 2, 5, 4, 7, 6, 8, 10, 7, 12, 5 }, new[] { 0, 3, 4, 7, 6, 8, 8, 10, 12, 8 }, new[] { 0, 1, 2, 4, 4, 6, 8, 9, 10, 8, 14, 6 }, new[] { 0, 0, 3, 5, 6, 7, 12, 5 },
            new[] { 0, 0, 2, 5, 4, 7, 6, 10, 10, 8, 12, 7, 14, 8 }, new[] { 0, 3, 4, 10, 8, 11, 12, 10 }, new[] { 0, 2, 2, 6, 4, 9, 6, 7, 8, 6, 12, 4 }, new[] { 0, 0, 4, 5, 8, 0 },
        };
        // Start in sixteenths from the beginning, how long, and which step.
        static readonly int[] Flute = { 64, 12, 10, 76, 4, 11, 80, 14, 12, 96, 8, 10, 104, 6, 8, 112, 14, 7, 192, 10, 12, 202, 6, 13, 208, 12, 15, 222, 2, 13, 224, 12, 12, 238, 2, 10, 240, 14, 10 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public WireMusic(bool drums)
        {
            for (int bar = 0; bar < Bars; bar++) if (drums) Beat(bar * Bar, bar); else Zither(bar * Bar, bar);
            if (!drums) for (int i = 0; i < Flute.Length; i += 3) Blow(Flute[i] * Step, Flute[i + 1] * Step, HeistSynth.Hz(Note(Flute[i + 2])));
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * (drums ? 1f : 1.5f)); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>A plucked string: a bit of noise going round and round, a little duller every time.</summary>
        void Pluck(int at, float hz, float loud, float pan, float seconds)
        {
            int size = Math.Max(2, (int)(Rate / hz - 0.5f));
            var line = new float[size];
            float smooth = 0;
            float middle = 0, most = 1e-4f;
            for (int i = 0; i < size; i++) { smooth += (noise.Next() - smooth) * 0.3f; line[i] = smooth; middle += smooth / size; }
            for (int i = 0; i < size; i++) most = Math.Max(most, Math.Abs(line[i] -= middle));
            for (int i = 0; i < size; i++) line[i] /= most;
            int n = (int)(Rate * seconds), made = 0;
            float last = 0, now = 0, before = 0, keep = (float)Math.Pow(0.001, 1 / (hz * seconds * 1.15));
            // The line is a whole number of samples long, so it's a little off: play it that much faster or slower.
            float speed = hz * (size + 0.5f) / Rate, pos = 0;
            for (int i = 0; i < n; i++, pos += speed)
            {
                for (; made < pos + 1; made++)
                {
                    int j = made % size;
                    float v = line[j];
                    line[j] = (v + last) * 0.5f * keep;
                    last = v;
                    before = now; now = v;
                }
                float t = (float)i / Rate, tone = 0.55f * (before + (now - before) * (pos + 2 - made)) + 0.6f * Synth.Sin(hz * t) * Exp(-t * 2.6f); // the string, and the box under it
                Put(at + i, tone * loud * 0.6f * Math.Min(1, i / 24f) * Math.Min(1, (n - i) / 900f), pan, 0.4f);
            }
        }

        void Zither(int at, int bar)
        {
            var figure = Plucks[bar % Plucks.Length];
            for (int i = 0; i < figure.Length; i += 2)
            {
                int step = figure[i + 1];
                float loud = i == 0 ? 0.85f : 0.55f + 0.12f * (i % 3);
                Pluck(at + figure[i] * Step + (int)(noise.Range(0, 160)), HeistSynth.Hz(Note(step)), loud, 0.32f + 0.04f * step, 1.7f);
                if (i == 0) Pluck(at + figure[i] * Step, HeistSynth.Hz(Note(step) - 12), 0.6f, 0.45f, 2.6f);
            }
            if (bar % 4 == 3) for (int k = 0; k < 7; k++) Pluck(at + 9 * Step + k * Step / 2, HeistSynth.Hz(Note(5 + k)), 0.28f + 0.04f * k, 0.3f + 0.06f * k, 1.1f); // a run up the strings
        }

        /// <summary>A bamboo flute: more breath at the start of a note, and a slow shake at the end of it.</summary>
        void Blow(int at, int length, float hz)
        {
            var air = new Filter(hz * 2, 3, Rate);
            float p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length, e = Math.Min(1, i / 2600f) * Math.Min(1, (length - i) / 4200f);
                p += hz * (1 - 0.035f * Exp(-t * 14) + 0.008f * Synth.Sin(5.1f * t) * k) / Rate;
                air.Run(noise.Next());
                Put(at + i, (Synth.Sin(p) + 0.22f * Synth.Sin(2 * p) + 0.09f * Synth.Sin(3 * p) + air.Band * (0.12f + 0.5f * Exp(-t * 18))) * e * 0.13f, 0.6f, 0.75f);
            }
        }

        /// <summary>A big drum, or its rim.</summary>
        void Drum(int at, float hz, float loud, float pan)
        {
            var skin = new Filter(hz * 5, 1.2f, Rate);
            for (int i = 0; i < Rate * 6 / 10; i++) { float t = (float)i / Rate; skin.Run(noise.Next()); Put(at + i, Synth.Drive(Synth.Sin(hz * t + 1.1f * (1 - Exp(-t * 30))) * 1.8f * Exp(-t * 7.5f) + skin.Band * Exp(-t * 48) * 1.5f) * loud, pan, 0.4f); }
        }
        void Rim(int at, float loud, float pan)
        {
            for (int i = 0; i < Rate / 12; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(1130 * t) * Exp(-t * 85) + noise.Next() * Exp(-t * 320) * 0.7f) * loud, pan, 0.35f); }
        }

        void Beat(int at, int bar)
        {
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 8 } : new[] { 0, 3, 8, 11 }) Drum(at + s * Step, 58, s == 0 ? 0.95f : 0.7f, 0.5f);
            foreach (int s in bar % 4 == 3 ? new[] { 4, 10, 12, 13, 14, 15 } : new[] { 4, 12, 14 }) Drum(at + s * Step, 96, 0.42f + 0.04f * (s % 4), s % 8 < 4 ? 0.3f : 0.7f);
            for (int s = 2; s < 16; s += 4) { Rim(at + s * Step, 0.3f, 0.65f); if (bar % 2 == 1) Rim(at + s * Step + Step / 2, 0.16f, 0.35f); }
        }

        /// <summary>Walls of rock on both sides.</summary>
        void Echo()
        {
            int[] taps = { 2311, 3083, 3989, 5147, 6829, 8513 };
            var lines = new float[taps.Length][];
            var damp = new float[taps.Length];
            for (int i = 0; i < taps.Length; i++) lines[i] = new float[taps[i]];
            // Twice round, so that the end of the loop rings on over its start.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Length; i++)
                    for (int k = 0; k < taps.Length; k++)
                    {
                        int j = i % taps[k], side = k % 2;
                        float back = lines[k][j];
                        damp[k] += (back - damp[k]) * 0.42f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.76f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.2f;
                    }
        }
    }
}
