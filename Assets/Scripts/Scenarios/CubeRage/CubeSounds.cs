using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Cubes
{
    /// <summary>What the classroom can sound like. The two of the music run side by side, and the second is faded in.</summary>
    public enum CubeNoise
    {
        Think, Rush, // the music
        Class,       // a loop: a clock on the wall, and birds outside
        Click1, Click2, Click3, Whoosh, Smash, Splinters, Land1, Land2, Land3,
        Take, Put, Snap, Clack, Spin, Turn, Refuse,
        Fist, Brace, Thump, Rattle, Shaken, Held, Charged, Close, Won, Lost, Time,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class CubeSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CubeNoise.Count];
        static readonly Queue<KeyValuePair<CubeNoise, Samples>> made = new Queue<KeyValuePair<CubeNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CubeNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CubeNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Cube Rage sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        // The cube is heard before the music is.
        static CubeNoise Turn(int n) => (CubeNoise)((n + (int)CubeNoise.Click1) % (int)CubeNoise.Count);

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CubeNoise.Count) return;
                var noise = Turn(n);
                Samples samples = null;
                try { samples = CubeSynth.Make(noise); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CubeNoise, Samples>(noise, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CubeNoise, Samples> one;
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
    public static class CubeSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Hz(int note) => HeistSynth.Hz(note);
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>A small hollow box of hard plastic, hit once.</summary>
        static float Plastic(float t, float hz) =>
            t < 0 ? 0 : Sin(hz * t) * Exp(-t * 85) + 0.6f * Sin(hz * 1.73f * t) * Exp(-t * 120) + 0.4f * Sin(hz * 2.91f * t) * Exp(-t * 170);

        /// <summary>A table top of wood, hit once.</summary>
        static float Wood(float t, float hz) =>
            t < 0 ? 0 : Sin(hz * t) * Exp(-t * 24) + 0.5f * Sin(hz * 2.17f * t) * Exp(-t * 38) + 0.3f * Sin(hz * 3.4f * t) * Exp(-t * 60);

        /// <summary>A bar of a glockenspiel.</summary>
        static float Bell(float t, float hz) =>
            t < 0 ? 0 : (Sin(hz * t) * Exp(-t * 5) + 0.45f * Sin(hz * 2.76f * t) * Exp(-t * 11) + 0.2f * Sin(hz * 5.4f * t) * Exp(-t * 24)) * Clamp01(t * 900);

        /// <summary>Bells one after the other.</summary>
        static float Tune(float t, float step, params int[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++) v += Bell(t - i * step, Hz(notes[i]));
            return v;
        }

        /// <summary>The same with a little brass under it.</summary>
        static float Fanfare(float t, float step, float hold, params int[] notes)
        {
            float v = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float k = t - i * step;
                if (k < 0) break;
                float hz = Hz(notes[i]), on = Clamp01(k * 40) * Exp(-Math.Max(0, k - hold) * 5);
                v += (HeistSynth.Saw(hz * k) + HeistSynth.Saw(hz * 1.005f * k)) * 0.22f * on + Bell(k, hz * 2) * 0.5f;
            }
            return v;
        }

        /// <summary>Lots of little things, each at its own moment and pitch.</summary>
        static float Many(float t, int seed, int count, float from, float until, float low, float high)
        {
            var dice = new System.Random(seed);
            float v = 0;
            for (int i = 0; i < count; i++)
            {
                float at = from + (until - from) * (float)Math.Pow(dice.NextDouble(), 1.4), hz = low + (high - low) * (float)dice.NextDouble(), loud = 0.35f + 0.65f * (float)dice.NextDouble();
                float k = t - at;
                if (k >= 0 && k < 0.12f) v += Plastic(k, hz) * loud;
            }
            return v;
        }

        public static Samples Make(CubeNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 71);
            Filter a, b, c;
            float p = 0;
            int nth;
            switch (noise)
            {
                case CubeNoise.Think: return new CubeMusic(false).Made;
                case CubeNoise.Rush: return new CubeMusic(true).Made;

                case CubeNoise.Class:
                    a = new Filter(340, 0.7f);
                    return Round(8f, 0.5f, t =>
                    {
                        a.Run(hiss.Next());
                        float second = t % 1f, tick = Plastic(second, (int)t % 2 == 0 ? 2100 : 1750) * 0.55f;
                        // A bird: four quick calls, twice.
                        float bird = 0, k = t % 4f - (t < 4f ? 1.35f : 2.1f);
                        if (k > 0 && k < 0.56f) { float call = k % 0.14f; bird = Sin(3300 * call - 2600 * call * call + (t < 4f ? 0f : 500 * call)) * Clamp01(call * 90) * Exp(-call * 30) * 0.20f; }
                        return a.Low * 0.22f + tick + bird;
                    });

                // ---- The cube
                case CubeNoise.Click1: case CubeNoise.Click2: case CubeNoise.Click3: // a layer turns: it rubs, and then it's there
                    nth = noise - CubeNoise.Click1;
                    a = new Filter(2700 + 350 * nth, 1.8f);
                    return One(0.24f, 0.75f, t =>
                    {
                        a.Run(hiss.Next());
                        float rub = Clamp01(t * 60) * Clamp01((0.13f - t) * 40) * (0.6f + 0.4f * Sin(85 * t));
                        return a.Band * rub * 0.5f + Plastic(t - 0.13f, 980 + 130 * nth) * 0.9f + Plastic(t - 0.012f, 1500) * 0.3f;
                    });
                case CubeNoise.Whoosh: // both arms go up
                    a = new Filter(500, 1.5f);
                    return One(0.7f, 0.7f, t => { a.Tune(320 + 1500 * t, 1.6f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 5) * Clamp01((0.7f - t) * 5); });
                case CubeNoise.Smash:
                    a = new Filter(1700, 0.8f); b = new Filter(180, 1f); c = new Filter(5200, 0.9f);
                    return One(1.5f, 1f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w); c.Run(w);
                        float bang = Sin(62 * t + 1.4f * (1 - Exp(-t * 30))) * Exp(-t * 9) * 1.5f + b.Low * Exp(-t * 14) * 1.4f;
                        float crack = a.Band * Exp(-t * 26) * 2.4f + c.High * Exp(-t * 48) * 0.9f + a.Band * Exp(-Math.Abs(t - 0.045f) * 90) * 1.2f;
                        return Drive((bang + crack + Wood(t, 145) * 0.8f + Many(t, 7, 26, 0.01f, 0.55f, 900, 2400) * 0.45f) * 1.15f);
                    });
                case CubeNoise.Splinters: return One(1.1f, 0.55f, t => Many(t, 19, 40, 0f, 0.95f, 1500, 4200));
                case CubeNoise.Land1: case CubeNoise.Land2: case CubeNoise.Land3:
                    nth = noise - CubeNoise.Land1;
                    return One(0.42f, 0.6f, t => Plastic(t, 1050 + 210 * nth) + Wood(t, 330 + 40 * nth) * 0.4f + Plastic(t - 0.09f - 0.02f * nth, 1250 + 170 * nth) * 0.5f + Plastic(t - 0.16f - 0.02f * nth, 1400) * 0.22f);
                case CubeNoise.Take: return One(0.12f, 0.6f, t => Plastic(t, 1650) * 0.7f + Sin((700 + 2600 * t) * t) * Exp(-t * 45) * 0.5f);
                case CubeNoise.Put: return One(0.2f, 0.55f, t => Plastic(t, 1150) + Wood(t, 300) * 0.5f);
                case CubeNoise.Snap: // in, and it stays: a good hard click, and a bell
                    a = new Filter(3300, 2f);
                    return One(0.75f, 0.85f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 170) * 1.3f + Plastic(t, 820) + Plastic(t - 0.028f, 1250) * 0.8f + Bell(t - 0.02f, Hz(79)) * 0.42f + Bell(t - 0.02f, Hz(86)) * 0.2f; });
                case CubeNoise.Clack: // it doesn't fit
                    return One(0.4f, 0.7f, t => Plastic(t, 520) + Plastic(t - 0.05f, 610) * 0.7f + Plastic(t - 0.11f, 480) * 0.55f + Sin(150 * t) * Exp(-t * 18) * 0.35f);
                case CubeNoise.Spin: return One(0.1f, 0.5f, t => Plastic(t, 1900) * 0.7f + Plastic(t - 0.025f, 2400) * 0.4f);
                case CubeNoise.Turn:
                    a = new Filter(900, 1.3f);
                    return One(0.2f, 0.55f, t => { a.Tune(700 + 3000 * t, 1.3f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 40) * Clamp01((0.2f - t) * 10) + Plastic(t - 0.09f, 700) * 0.3f; });
                case CubeNoise.Refuse: return One(0.16f, 0.5f, t => (Sin(196 * t) + 0.4f * Sin(392 * t)) * Clamp01(t * 200) * Exp(-t * 22));

                // ---- The thump
                case CubeNoise.Fist: // rises, and so does the danger
                    a = new Filter(600, 2f);
                    return One(0.85f, 0.8f, t =>
                    {
                        a.Tune(380 + 1700 * t * t, 2.2f); a.Run(hiss.Next());
                        p += (180 + 330 * t) / Synth.Rate;
                        return a.Band * Clamp01(t * 6) * 0.7f + (Sin(p) + 0.5f * Sin(2 * p)) * (0.55f + 0.45f * Sin(13 * t)) * Clamp01(t * 8) * 0.4f;
                    });
                case CubeNoise.Brace: // two hands clap round it
                    a = new Filter(1300, 1.1f);
                    return One(0.22f, 0.7f, t => { a.Run(hiss.Next()); return a.Band * (Exp(-t * 60) + 0.7f * Exp(-Math.Abs(t - 0.03f) * 120)) * 1.5f + Plastic(t, 640) * 0.5f; });
                case CubeNoise.Thump:
                    a = new Filter(420, 1f);
                    return One(1f, 1f, t => { a.Run(hiss.Next()); return Drive((Sin(56 * t + 1.7f * (1 - Exp(-t * 26))) * Exp(-t * 7) * 1.7f + a.Low * Exp(-t * 20) * 1.6f + Wood(t, 118) * 1.1f + Many(t, 31, 18, 0.05f, 0.4f, 800, 1900) * 0.3f) * 1.2f); });
                case CubeNoise.Rattle: return One(0.6f, 0.65f, t => Many(t, 43, 26, 0f, 0.45f, 650, 1700));
                case CubeNoise.Shaken: // a slide whistle, all the way down
                    return One(0.6f, 0.6f, t => { p += (880 - 1050 * t + 26 * Sin(9 * t)) / Synth.Rate; return (Sin(p) + 0.25f * Sin(2 * p)) * Clamp01(t * 60) * Clamp01((0.6f - t) * 9); });
                case CubeNoise.Held: return One(0.7f, 0.65f, t => Tune(t, 0.07f, 74, 79));
                case CubeNoise.Charged: return One(0.9f, 0.6f, t => Tune(t, 0.055f, 67, 71, 74, 79));
                case CubeNoise.Close: return One(0.9f, 0.7f, t => Fanfare(t, 0.12f, 0.08f, 67, 67, 74));

                case CubeNoise.Won: return One(2.6f, 0.9f, t => Fanfare(t, 0.13f, 0.12f, 67, 71, 74, 79) + (t > 0.62f ? Fanfare(t - 0.62f, 0f, 0.8f, 67, 74, 79, 83) * 0.7f : 0));
                case CubeNoise.Lost: return One(1.7f, 0.7f, t => Fanfare(t, 0.26f, 0.16f, 62, 61, 60, 59));
                default: // Time: the school bell
                    return One(1.8f, 0.7f, t => { float hammer = t * 22 % 1f; return (Sin(1480 * t) + 0.6f * Sin(2235 * t) + 0.4f * Sin(3710 * t)) * (0.35f + 0.65f * Exp(-hammer * 4)) * Clamp01(t * 200) * (t < 1.1f ? 1f : Exp(-(t - 1.1f) * 7)); });
            }
        }
    }

    /// <summary>The music, in two layers of the same length: something to think to, and a beat for when it gets close.</summary>
    sealed class CubeMusic
    {
        const int Rate = 32000, Step = 3810, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // a step is a sixteenth
        static readonly int[] Roots = { 43, 43, 48, 50, 43, 43, 48, 50, 40, 40, 48, 48, 45, 45, 50, 50 };
        static readonly int[] Thirds = { 4, 4, 4, 4, 4, 4, 4, 4, 3, 3, 4, 4, 3, 3, 4, 4 }; // minor or major
        /// <summary>The tune: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Lead =
        {
            new[] { 0, 79, 3, 83, 6, 86, 10, 83, 12, 79, 16, 81, 19, 79, 22, 76, 26, 79 },
            new[] { 0, 76, 3, 79, 6, 84, 10, 83, 12, 81, 16, 78, 20, 81, 24, 86 },
            new[] { 0, 79, 3, 83, 6, 86, 10, 91, 12, 90, 16, 86, 19, 83, 22, 81, 26, 83 },
            new[] { 0, 84, 3, 83, 6, 81, 10, 79, 12, 76, 16, 78, 18, 81, 20, 84, 24, 86 },
            new[] { 0, 83, 4, 79, 8, 76, 14, 79, 16, 83, 20, 88, 28, 86 },
            new[] { 0, 84, 4, 79, 8, 76, 14, 79, 16, 84, 20, 88, 28, 86 },
            new[] { 0, 81, 4, 76, 8, 72, 14, 76, 16, 81, 20, 84, 28, 83 },
            new[] { 0, 81, 2, 78, 4, 74, 8, 78, 12, 81, 16, 86, 20, 84, 24, 81, 28, 78 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(557);
        public readonly Samples Made;

        public CubeMusic(bool rush)
        {
            for (int bar = 0; bar < Bars; bar++)
                if (rush) Rush(bar * Bar, bar, Roots[bar], Thirds[bar]);
                else Think(bar * Bar, bar, Roots[bar], Thirds[bar]);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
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

        /// <summary>Dotted eighths, from ear to ear.</summary>
        void Echo()
        {
            const int back = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++) // twice round, so that the end is heard in the start
                for (int i = 0; i < room.Length; i++)
                {
                    float v = room[(i - back + room.Length) % room.Length ^ 1] * 0.30f;
                    if (turn == 1) mix[i] += v;
                    else room[i] += v;
                }
        }

        /// <summary>A marimba.</summary>
        void Marimba(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) * Exp(-t * 9) + 0.4f * Synth.Sin(hz * 3.93f * t) * Exp(-t * 34) + 0.18f * Synth.Sin(hz * 9.2f * t) * Exp(-t * 80)) * loud * Math.Min(1, i / 30f), pan, 0.5f);
            }
        }

        /// <summary>A string plucked with a finger.</summary>
        void Pizz(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 3; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.55f * Synth.Sin(2 * hz * t) * Exp(-t * 10) + 0.3f * Synth.Sin(3 * hz * t) * Exp(-t * 20)) * Exp(-t * 13) * loud * Math.Min(1, i / 60f), pan, 0.25f);
            }
        }

        void Bass(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(500, 1.2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(160 + 900 * Exp(-t * 18), 1.3f, Rate);
                f.Run(HeistSynth.Saw(hz * t));
                Put(at + i, (f.Low * 0.7f + Synth.Sin(hz * t) * 0.8f) * loud * Exp(-t * 5) * Math.Min(1, i / 40f) * Math.Min(1, (length - i) / 300f), 0.5f, 0f);
            }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(50 * t + 1.6f * (1 - Exp(-t * 42))) * Exp(-t * 11) * 1.7f) * loud, 0.5f, 0f); }
        }

        void Clap(int at, float loud)
        {
            var f = new Filter(1500, 1f, Rate);
            for (int i = 0; i < Rate / 5; i++)
            {
                float t = (float)i / Rate, on = Exp(-t * 26) + (t < 0.03f ? 0.9f * Exp(-(t % 0.011f) * 260) : 0f);
                f.Run(noise.Next());
                Put(at + i, (f.Band * 1.1f + f.High * 0.25f) * on * loud, 0.5f, 0.25f);
            }
        }

        void Tick(int at, float loud, float decay, float pan)
        {
            var f = new Filter(7600, 0.8f, Rate);
            for (int i = 0; i < Rate / 7; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * decay), pan, 0.05f); }
        }

        /// <summary>A block of wood, as a clock would be.</summary>
        void Block(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 12; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t) + 0.5f * Synth.Sin(hz * 1.51f * t)) * Exp(-t * 75) * loud, pan, 0.3f); }
        }

        void Think(int at, int bar, int root, int third)
        {
            for (int s = 0; s < 16; s += 4) Block(at + s * Step, s % 8 == 0 ? 1050 : 820, 0.26f, s % 8 == 0 ? 0.36f : 0.64f);
            foreach (int s in new[] { 0, 6, 8, 14 }) Pizz(at + s * Step, root + (s == 6 ? 7 : s == 14 ? 12 : 0), s == 0 ? 0.62f : 0.46f, 0.5f);
            foreach (int s in new[] { 2, 4, 10, 12 }) foreach (int n in new[] { third, 7, 12 }) Pizz(at + s * Step, root + 12 + n, 0.13f, 0.3f + 0.03f * n);
            if (bar % 2 != 0) return;
            var tune = Lead[bar / 2];
            for (int i = 0; i < tune.Length; i += 2) Marimba(at + tune[i] * Step, tune[i + 1] - 12, 0.42f, 0.42f + 0.02f * (i % 9));
        }

        void Rush(int at, int bar, int root, int third)
        {
            foreach (int s in new[] { 0, 4, 8, 12 }) Kick(at + s * Step, 0.95f);
            if (bar % 2 == 1) Kick(at + 14 * Step, 0.6f);
            Clap(at + 4 * Step, 0.6f); Clap(at + 12 * Step, 0.65f);
            for (int s = 0; s < 16; s++) Tick(at + s * Step, s % 4 == 2 ? 0.24f : 0.09f, s % 4 == 2 ? 24 : 80, 0.57f);
            for (int s = 0; s < 16; s += 2) Bass(at + s * Step, root - 12 + (s % 4 == 2 ? 12 : 0), 0.44f, Step * 2);
            foreach (int s in new[] { 3, 6, 11, 14 }) foreach (int n in new[] { 0, third, 7 }) Marimba(at + s * Step, root + 24 + n, 0.16f, 0.72f - 0.05f * n);
            if (bar % 4 == 3) for (int s = 12; s < 16; s++) Clap(at + s * Step, 0.25f + 0.1f * (s - 12));
        }
    }
}
