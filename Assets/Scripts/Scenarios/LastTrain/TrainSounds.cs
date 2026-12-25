using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Train
{
    /// <summary>What a train at full speed can sound like. The two of the music run side by side; Drums is faded in when a turn plays out.</summary>
    public enum TrainNoise
    {
        Guitar, Drums, // the music
        Rails, Wind, Roar,
        Shot1, Shot2, Click, Ping, Zip, Load, Knee, Step1, Step2, Slide, Boot1, Boot2, Clash, Crack, Grunt1, Grunt2, Yell, Clank, Whistle, Tick, Card, Lock, No, Sting,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class TrainSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)TrainNoise.Count];
        static readonly Queue<KeyValuePair<TrainNoise, Samples>> made = new Queue<KeyValuePair<TrainNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(TrainNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)TrainNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Last Train sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)TrainNoise.Count) return;
                Samples samples = null;
                try { samples = TrainSynth.Make((TrainNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<TrainNoise, Samples>((TrainNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<TrainNoise, Samples> one;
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
    public static class TrainSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Struck iron: notes that don't belong together.</summary>
        static float Iron(float t, float hz, float decay) =>
            Sin(hz * t) * Exp(-t * decay) + 0.7f * Sin(hz * 1.59f * t + 0.2f) * Exp(-t * decay * 1.3f) + 0.55f * Sin(hz * 2.83f * t + 0.5f) * Exp(-t * decay * 1.9f) + 0.4f * Sin(hz * 4.27f * t) * Exp(-t * decay * 2.8f);

        /// <summary>A knock on boards with nothing under them.</summary>
        static float Board(float t, float hz, float decay) => Sin(hz * t) * Exp(-t * decay) + 0.5f * Sin(hz * 1.83f * t + 0.3f) * Exp(-t * decay * 1.7f) + 0.25f * Sin(hz * 3.4f * t) * Exp(-t * decay * 3f);

        public static Samples Make(TrainNoise noise)
        {
            var hiss = new Hiss(911 + (int)noise * 31);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case TrainNoise.Guitar: case TrainNoise.Drums: return new TrainMusic(noise == TrainNoise.Drums).Made;

                // ---- Loops
                case TrainNoise.Rails: // two axles over every joint, the engine at work, and everything that's loose
                {
                    a = new Filter(110, 0.8f); b = new Filter(780, 1.2f); c = new Filter(2600, 1.5f);
                    const float joint = 0.46f;
                    return HeistSynth.Round(joint * 8, 0.75f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w); c.Run(w);
                        float k = t % joint;
                        for (int i = 0; i < 4; i++)
                        {
                            float at = k - (i * 0.075f + (i > 1 ? 0.085f : 0));
                            if (at > 0) v += (Board(at, i % 2 == 0 ? 92 : 104, 34) * 0.8f + Iron(at, 610, 90) * 0.10f + c.Band * Exp(-at * 90) * 0.5f) * (i % 2 == 0 ? 1 : 0.8f);
                        }
                        int beat = (int)(t / (joint * 0.5f));
                        float chuff = t % (joint * 0.5f);
                        return a.Low * 2.6f + v * 0.55f + b.Band * Exp(-chuff * 15) * Clamp01(chuff * 90) * (beat % 4 == 0 ? 1.1f : 0.7f) + c.Band * 0.05f * (1 + Sin(t / joint * 3));
                    });
                }
                case TrainNoise.Wind:
                    a = new Filter(600, 1.4f); b = new Filter(1500, 3);
                    return HeistSynth.Round(5f, 0.5f, t => { float w = hiss.Next(); a.Tune(560 + 210 * Sin(t / 5f * 2) + 90 * Sin(t / 5f * 7), 1.3f); b.Tune(1350 + 380 * Sin(t / 5f * 3 + 0.2f), 4); a.Run(w); b.Run(w); return a.Band * (1 + 0.3f * Sin(t / 5f * 4)) + b.Band * 0.35f; });
                case TrainNoise.Roar: // the same train with a mountain round it
                    a = new Filter(210, 1.1f); b = new Filter(920, 0.9f);
                    return HeistSynth.Round(2.3f, 0.65f, t => { float w = hiss.Next(), k = t % 0.115f; a.Run(w + Exp(-k * 40) * 1.4f); b.Run(w); return Drive(a.Low * 2.4f + a.Band * 1.5f + b.Band * (0.5f + 0.8f * Exp(-k * 26))); });

                // ---- The guns
                case TrainNoise.Shot1: case TrainNoise.Shot2: // and the desert gives it back
                {
                    a = new Filter(1400, 0.8f); b = new Filter(320, 0.8f); c = new Filter(3600, 0.7f);
                    float hz = noise == TrainNoise.Shot1 ? 118 : 104;
                    return HeistSynth.One(1.7f, 1f, t =>
                    {
                        float w = hiss.Next();
                        a.Tune(420 + 3600 * Exp(-t * 26), 0.8f); a.Run(w); b.Run(w); c.Run(w);
                        float v = Drive((a.Low * 2.6f * Exp(-t * 17) + c.Band * Exp(-t * 60) * 2 + Sin(hz * t - 70 * t * t) * Exp(-t * 15) * 1.5f) * 2.2f);
                        float far = Math.Max(0, t - 0.11f), more = Math.Max(0, t - 0.34f);
                        return v + b.Low * 1.5f * (Clamp01(far * 30) * Exp(-far * 5) * 0.55f + Clamp01(more * 20) * Exp(-more * 4) * 0.34f);
                    });
                }
                case TrainNoise.Click: // nothing in it
                    a = new Filter(3300, 2);
                    return HeistSynth.One(0.16f, 0.7f, t => { a.Run(hiss.Next()); return Iron(t, 1900, 75) * 0.7f + a.Band * Exp(-t * 210) + (t > 0.035f ? Iron(t - 0.035f, 1240, 95) * 0.6f : 0); });
                case TrainNoise.Ping: // lead on lead
                    return HeistSynth.One(1.3f, 0.95f, t => Iron(t, 1720 - 240 * t, 6.5f) + 0.5f * Sin((2900 - 900 * t) * t) * Exp(-t * 4) + hiss.Next() * Exp(-t * 120));
                case TrainNoise.Zip: // that was close
                    a = new Filter(2400, 5);
                    return HeistSynth.One(0.55f, 0.6f, t => { a.Tune(3600 - 4600 * t + 300, 6); a.Run(hiss.Next()); p += (1500 - 1700 * t) / Synth.Rate; return (a.Band + Sin(p) * 0.25f) * Exp(-t * 8) * Clamp01(t * 70); });
                case TrainNoise.Load: // a bullet goes in, and the cylinder spins
                    a = new Filter(2700, 2.5f);
                    return HeistSynth.One(0.75f, 0.75f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = Iron(t, 940, 60) * 0.7f + a.Band * Exp(-t * 130), spin = t - 0.12f;
                        if (spin > 0 && spin < 0.42f) { float turn = 34 * spin - 26 * spin * spin, k = turn - (float)Math.Floor(turn); v += Iron(k * 0.045f, 2300, 95) * 0.42f; }
                        float shut = t - 0.55f;
                        return shut > 0 ? v + Iron(shut, 720, 48) * 0.8f + a.Band * Exp(-shut * 150) : v;
                    });

                // ---- Boots on a roof
                case TrainNoise.Knee: a = new Filter(700, 1); return HeistSynth.One(0.3f, 0.7f, t => { a.Run(hiss.Next()); return Board(t, 112, 21) + a.Band * Exp(-t * 45) * 0.8f; });
                case TrainNoise.Step1: case TrainNoise.Step2: a = new Filter(1100, 1); return HeistSynth.One(0.24f, 0.65f, t => { a.Run(hiss.Next()); return Board(t, noise == TrainNoise.Step1 ? 138 : 156, 30) + a.Band * Exp(-t * 85); });
                case TrainNoise.Slide: // leather on planks
                    a = new Filter(1500, 1.4f); b = new Filter(420, 2);
                    return HeistSynth.One(0.55f, 0.7f, t => { float w = hiss.Next(), k = t * 46 % 1f; a.Tune(1900 - 1700 * t, 1.4f); a.Run(w); b.Run(w); return (a.Band * (0.7f + 0.5f * Exp(-k * 5)) + b.Band * Exp(-k * 9)) * Clamp01(t * 30) * Clamp01((0.55f - t) * 6); });
                case TrainNoise.Boot1: case TrainNoise.Boot2: // in somebody's ribs
                    a = new Filter(480, 1.2f); b = new Filter(2100, 1);
                    return HeistSynth.One(0.45f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin((noise == TrainNoise.Boot1 ? 96 : 84) * t - 60 * t * t) * Exp(-t * 17) * 1.9f + a.Band * Exp(-t * 30) * 2 + b.Band * Exp(-t * 90) * 1.2f); });
                case TrainNoise.Clash: a = new Filter(900, 1); return HeistSynth.One(0.5f, 0.95f, t => { a.Run(hiss.Next()); float k = Math.Max(0, t - 0.03f); return Drive(Board(t, 150, 18) * 1.4f + Board(k, 214, 24) + a.Band * Exp(-t * 60) * 2); });
                case TrainNoise.Crack: // a beam, and it won
                    a = new Filter(1300, 1.1f); b = new Filter(3000, 1);
                    return HeistSynth.One(0.8f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); float k = t * 60 % 1f; return Drive(Board(t, 88, 11) * 1.8f + a.Band * Exp(-t * 26) * 2.4f + b.Band * Exp(-k * 14) * Exp(-t * 11) * 1.4f); });

                // ---- The two of them
                case TrainNoise.Grunt1: case TrainNoise.Grunt2:
                    a = new Filter(noise == TrainNoise.Grunt1 ? 650 : 590, 5); b = new Filter(1150, 6); c = new Filter(2800, 0.8f);
                    return HeistSynth.One(0.38f, 0.75f, t =>
                    {
                        p += (noise == TrainNoise.Grunt1 ? 138 : 124) * (1 + 0.35f * Exp(-t * 15) - 0.7f * t) / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 1.3f) + hiss.Next() * 0.35f;
                        a.Run(v); b.Run(v);
                        c.Run((a.Band * 1.4f + b.Band * 0.7f) * Clamp01(t * 50) * Exp(-t * 10));
                        return c.Low;
                    });
                case TrainNoise.Yell: // and gone
                    a = new Filter(780, 4); b = new Filter(1250, 5); c = new Filter(2600, 5);
                    return HeistSynth.One(1.7f, 0.8f, t =>
                    {
                        float hz = 290 * (1 + 0.4f * Clamp01(t * 5)) * (1 - 0.42f * Clamp01((t - 0.25f) / 1.4f)) * (1 + 0.025f * Sin(6.4f * t) * Clamp01(t * 2));
                        p += hz / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 0.9f + 0.4f * Sin(p)) + hiss.Next() * 0.1f;
                        a.Run(v); b.Run(v); c.Run(v);
                        return (a.Band * 1.3f + b.Band + c.Band * 0.3f) * Clamp01(t * 22) * (float)Math.Pow(1 - t / 1.7f, 1.9);
                    });

                // ---- The train
                case TrainNoise.Clank: // a coupling lets go
                    a = new Filter(1700, 1);
                    return HeistSynth.One(1.6f, 1f, t => { a.Run(hiss.Next()); float k = Math.Max(0, t - 0.13f); return Drive(Iron(t, 236, 5) * 1.3f + a.Band * Exp(-t * 40) * 1.6f + (t > 0.13f ? Iron(k, 171, 4.2f) + a.Band * Exp(-k * 30) : 0)); });
                case TrainNoise.Whistle: // three pipes and a lot of steam
                    a = new Filter(3400, 0.8f);
                    return HeistSynth.One(2.0f, 0.75f, t =>
                    {
                        float on = Clamp01(t * 9) * Clamp01((2.0f - t) * 4.5f) * (t > 0.42f && t < 0.52f ? 0.12f : 1), bend = 1 - 0.07f * Exp(-t * 8) - (t > 1.5f ? 0.10f * (t - 1.5f) : 0);
                        a.Run(hiss.Next());
                        p += bend / Synth.Rate;
                        float v = 0;
                        foreach (float hz in new[] { 523f, 622f, 740f }) v += Sin(hz * p + 0.05f * Sin(5.5f * t)) + 0.35f * Sin(hz * 2 * p) + 0.12f * Sin(hz * 3 * p);
                        return (Drive(v * 0.5f) + a.Band * 0.22f) * on;
                    });

                // ---- Picking
                case TrainNoise.Tick: return HeistSynth.One(0.09f, 0.55f, t => Iron(t, 2100, 100) + Board(t, 820, 90) * 0.6f);
                case TrainNoise.Card: a = new Filter(2600, 1.2f); return HeistSynth.One(0.16f, 0.6f, t => { a.Tune(1500 + 9000 * t, 1.4f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 80) * Exp(-t * 30) + Board(Math.Max(0, t - 0.05f), 330, 70) * 0.5f * Clamp01((t - 0.05f) * 400); });
                case TrainNoise.Lock: return HeistSynth.One(0.4f, 0.75f, t => Board(t, 190, 22) + Iron(t, 780, 26) * 0.35f + (t > 0.07f ? Iron(t - 0.07f, 1170, 20) * 0.30f : 0));
                case TrainNoise.No: return HeistSynth.One(0.22f, 0.55f, t => Drive(Sin(150 * t) * 1.6f + Sin(159 * t)) * Exp(-t * 14));
                case TrainNoise.Sting: // here we go: a low string and a bell
                    return HeistSynth.One(1.6f, 0.8f, t => { q += 110 * (1 + 0.012f * Exp(-t * 20)) / Synth.Rate; return Drive((HeistSynth.Saw(q) * 0.5f + Sin(q) + 0.5f * Sin(q * 0.5f)) * Exp(-t * 3.6f) * 1.5f) + Iron(t, 880, 3.2f) * 0.22f; });
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: sixteen bars in A minor at 112 beats a minute, as quick as the rails. Guitar is a guitar that trots along, a low
    /// one that answers, and somebody who whistles; Drums is brushes, a tom and horns, for when a turn plays out.
    /// </summary>
    sealed class TrainMusic
    {
        const int Rate = 32000, Step = 4286, Bar = Step * 16, Bars = 16, Length = Bar * Bars;

        /// <summary>One chord to a bar: its bass, and three notes to strum.</summary>
        static readonly int[] A = { 45, 57, 60, 64 }, G = { 43, 55, 59, 62 }, F = { 41, 57, 60, 65 }, E = { 40, 56, 59, 64 }, C = { 48, 55, 60, 64 };
        static readonly int[][] Chords = { A, A, G, A, A, G, F, E, A, A, C, G, A, G, F, A };
        // Start in sixteenths from the beginning, how long, and which note.
        static readonly int[] Tune =
        {
            64, 3, 76, 67, 3, 81, 70, 2, 83, 72, 8, 84, 80, 3, 83, 83, 3, 81, 86, 2, 79, 88, 8, 83, 96, 3, 81, 99, 3, 79, 102, 2, 77, 104, 8, 81, 112, 13, 80,
            192, 6, 84, 198, 2, 83, 200, 4, 84, 204, 4, 88, 208, 6, 86, 214, 2, 84, 216, 7, 83, 224, 4, 84, 228, 4, 83, 232, 4, 81, 236, 4, 80, 240, 14, 81,
        };
        // Start, and which note: the low guitar, while nobody whistles.
        static readonly int[] Riff =
        {
            0, 57, 6, 60, 8, 64, 14, 62, 16, 57, 40, 55, 44, 52, 48, 57,
            128, 57, 130, 60, 131, 62, 132, 64, 136, 62, 138, 60, 140, 57, 144, 55, 146, 57, 152, 52, 156, 55, 160, 60, 162, 64, 164, 67, 168, 64, 172, 60, 176, 59, 180, 62, 184, 55, 188, 59, 190, 56,
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(57);
        public readonly Samples Made;

        public TrainMusic(bool drums)
        {
            for (int bar = 0; bar < Bars; bar++) if (drums) Beat(bar * Bar, bar); else Trot(bar * Bar, bar);
            if (!drums)
            {
                for (int i = 0; i < Tune.Length; i += 3) Whistle(Tune[i] * Step, Tune[i + 1] * Step, HeistSynth.Hz(Tune[i + 2]));
                for (int i = 0; i < Riff.Length; i += 2) Pluck(Riff[i] * Step, HeistSynth.Hz(Riff[i + 1]), 0.95f, 0.66f, 1.9f, 0.62f, 0.012f);
            }
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i] * (drums ? 1f : 1.4f)); peak = Math.Max(peak, Math.Abs(mix[i])); }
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

        /// <summary>A plucked string: a bit of noise going round and round, a little duller every time. bright: how hard it's struck. shake: how much the note wavers.</summary>
        void Pluck(int at, float hz, float loud, float pan, float seconds, float bright = 0.4f, float shake = 0f)
        {
            int size = Math.Max(2, (int)(Rate / hz - 0.5f));
            var line = new float[size];
            float smooth = 0, middle = 0, most = 1e-4f;
            for (int i = 0; i < size; i++) { smooth += (noise.Next() - smooth) * bright; line[i] = smooth; middle += smooth / size; }
            for (int i = 0; i < size; i++) most = Math.Max(most, Math.Abs(line[i] -= middle));
            for (int i = 0; i < size; i++) line[i] /= most;
            int n = (int)(Rate * seconds), made = 0;
            float last = 0, now = 0, before = 0, keep = (float)Math.Pow(0.001, 1 / (hz * seconds * 1.15));
            // The line is a whole number of samples long, so it's a little off: play it that much faster or slower.
            float speed = hz * (size + 0.5f) / Rate;
            double pos = 0;
            for (int i = 0; i < n; i++)
            {
                for (; made < pos + 1; made++)
                {
                    int j = made % size;
                    float v = line[j];
                    line[j] = (v + last) * 0.5f * keep;
                    last = v;
                    before = now; now = v;
                }
                float t = (float)i / Rate, tone = before + (now - before) * (float)(pos + 2 - made);
                Put(at + i, tone * loud * 0.42f * Math.Min(1, i / 20f) * Math.Min(1, (n - i) / 900f), pan, 0.35f);
                pos += speed * (1 + shake * Synth.Sin(5.8f * t) * Math.Min(1, t * 3));
            }
        }

        /// <summary>Bass and strum, bass and strum, as horses go.</summary>
        void Trot(int at, int bar)
        {
            var chord = Chords[bar];
            Pluck(at, HeistSynth.Hz(chord[0]), 1.0f, 0.42f, 1.0f, 0.22f);
            Pluck(at + 8 * Step, HeistSynth.Hz(chord[0] + (chord == E || chord == A || chord == F ? 7 : -5)), 0.9f, 0.42f, 0.9f, 0.22f);
            foreach (int s in bar % 4 == 3 ? new[] { 4, 6, 7, 12, 14, 15 } : new[] { 4, 6, 7, 12, 14 })
            {
                float loud = s % 8 == 4 ? 0.42f : 0.26f;
                bool up = s % 2 == 1;
                for (int k = 0; k < 3; k++) Pluck(at + s * Step + (up ? 2 - k : k) * 210 + (int)noise.Range(0, 60), HeistSynth.Hz(chord[1 + k]), loud, 0.30f + 0.04f * k, s % 8 == 4 ? 0.34f : 0.22f, 0.55f);
            }
        }

        /// <summary>Somebody with their hands in their pockets.</summary>
        void Whistle(int at, int length, float hz)
        {
            var air = new Filter(hz, 7, Rate);
            float p = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length, e = Math.Min(1, i / 1500f) * Math.Min(1, (length - i) / 2600f);
                p += hz * (1 - 0.05f * Exp(-t * 24) + 0.011f * Synth.Sin(5.4f * t) * Math.Min(1, t * 2.5f)) / Rate;
                air.Run(noise.Next());
                Put(at + i, (Synth.Sin(p) + 0.05f * Synth.Sin(2 * p) + air.Band * 0.10f) * e * 0.20f * (1 - 0.25f * k), 0.52f, 0.9f);
            }
        }

        void Tom(int at, float hz, float loud, float pan)
        {
            var skin = new Filter(hz * 5, 1.2f, Rate);
            for (int i = 0; i < Rate / 2; i++) { float t = (float)i / Rate; skin.Run(noise.Next()); Put(at + i, Synth.Drive(Synth.Sin(hz * t + 1.2f * (1 - Exp(-t * 30))) * 1.8f * Exp(-t * 8.5f) + skin.Band * Exp(-t * 48) * 1.4f) * loud, pan, 0.3f); }
        }

        void Brush(int at, float loud, float pan)
        {
            var wire = new Filter(4200, 0.8f, Rate);
            for (int i = 0; i < Rate / 11; i++) { float t = (float)i / Rate; wire.Run(noise.Next()); Put(at + i, (wire.Band * Math.Min(1, t * 260) * Exp(-t * 42) + Synth.Sin(196 * t) * Exp(-t * 60) * 0.35f) * loud, pan, 0.18f); }
        }

        /// <summary>Two horns, a long way off.</summary>
        void Horn(int at, int length, float hz, float loud)
        {
            var bell = new Filter(1100, 0.8f, Rate);
            float p = 0, q = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, e = Math.Min(1, i / 1100f) * Math.Min(1, (length - i) / 2600f);
                p += hz * (1 + 0.006f * Synth.Sin(5.2f * t)) / Rate; q += hz * 1.004f / Rate;
                bell.Tune(700 + 1500 * e * Exp(-t * 1.6f), 0.8f);
                bell.Run(HeistSynth.Saw(p) + HeistSynth.Saw(q));
                Put(at + i, bell.Low * e * loud, 0.6f, 0.8f);
            }
        }

        void Beat(int at, int bar)
        {
            // The oldest beat there is for a train.
            for (int s = 0; s < 16; s++) Brush(at + s * Step, s % 4 == 2 ? 0.62f : s % 2 == 0 ? 0.26f : 0.17f, 0.56f);
            Tom(at, 62, 0.85f, 0.5f); Tom(at + 8 * Step, 62, 0.75f, 0.5f);
            if (bar % 2 == 1) { Tom(at + 11 * Step, 92, 0.42f, 0.38f); Tom(at + 14 * Step, 78, 0.5f, 0.62f); }
            if (bar % 4 == 3) for (int s = 12; s < 16; s++) Tom(at + s * Step, 110 - 9 * (s - 12), 0.42f + 0.05f * (s - 12), 0.35f + 0.1f * (s - 12));
            var chord = Chords[bar];
            Horn(at, 3 * Step, HeistSynth.Hz(chord[2]), 0.10f); Horn(at, 3 * Step, HeistSynth.Hz(chord[3]), 0.09f);
            if (bar % 2 == 1) { Horn(at + 6 * Step, 2 * Step, HeistSynth.Hz(chord[2]), 0.08f); Horn(at + 8 * Step, 6 * Step, HeistSynth.Hz(chord[3]), 0.09f); Horn(at + 8 * Step, 6 * Step, HeistSynth.Hz(chord[1]), 0.08f); }
            for (int s = 0; s < 16; s += 2) Pluck(at + s * Step, HeistSynth.Hz(chord[0]), s % 8 == 0 ? 0.7f : 0.42f, 0.5f, 0.28f, 0.2f);
        }

        /// <summary>A canyon on both sides.</summary>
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
