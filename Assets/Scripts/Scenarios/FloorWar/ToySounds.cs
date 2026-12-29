using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Toys
{
    /// <summary>What the place can sound like, whichever it is. The two of the music run side by side, and the second is faded in.</summary>
    public enum ToyNoise
    {
        March, Charge,        // the music
        Night, Heart, Hoover, Buzz, // loops: the room at night, a heart while Mom looks, the vacuum cleaner, and the lamp
        Pop1, Pop2, Pop3, Snipe, Tick1, Tick2, Rocket, Throw, Boom1, Boom2, Fall1, Fall2, Fall3, Tumble,
        Pick, Go1, Go2, Refuse, Freeze, Thaw, Taken, Lost, Back,
        Step1, Step2, DoorOpen, DoorShut, Sting, Swoop, Scoop,
        Bark1, Bark2, Growl, Paw1, Paw2, Whirr, Unwhirr, Thoop,
        Click, Sizzle, Arm, Found, Won, Beaten, Drawn,
        Crickets, Chuff, Spray,  // loops: the garden at night, the toy train, and the sprinkler
        Whistle, Brake, Gurgle, Splash, Crumble,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class ToySounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ToyNoise.Count];
        static readonly Queue<KeyValuePair<ToyNoise, Samples>> made = new Queue<KeyValuePair<ToyNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ToyNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)ToyNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Floor War sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        // Shots are heard before the music is.
        static ToyNoise Turn(int n) => (ToyNoise)((n + (int)ToyNoise.Pop1) % (int)ToyNoise.Count);

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)ToyNoise.Count) return;
                var noise = Turn(n);
                Samples samples = null;
                try { samples = ToySynth.Make(noise); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ToyNoise, Samples>(noise, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ToyNoise, Samples> one;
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
    public static class ToySynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Hz(int note) => HeistSynth.Hz(note);
        static Samples One(float seconds, float loud, Func<float, float> at) => HeistSynth.One(seconds, loud, at);
        static Samples Round(float seconds, float loud, Func<float, float> at) => HeistSynth.Round(seconds, loud, at);

        /// <summary>A small hollow thing of hard plastic, hit once.</summary>
        static float Plastic(float t, float hz) =>
            t < 0 ? 0 : Sin(hz * t) * Exp(-t * 85) + 0.6f * Sin(hz * 1.73f * t) * Exp(-t * 120) + 0.4f * Sin(hz * 2.91f * t) * Exp(-t * 170);

        /// <summary>A block of wood.</summary>
        static float Wood(float t, float hz) =>
            t < 0 ? 0 : Sin(hz * t) * Exp(-t * 30) + 0.5f * Sin(hz * 2.17f * t) * Exp(-t * 48) + 0.3f * Sin(hz * 3.4f * t) * Exp(-t * 75);

        /// <summary>A toy bugle, one note.</summary>
        static float Bugle(float t, float hz, float hold)
        {
            if (t < 0) return 0;
            float on = Clamp01(t * 60) * Exp(-Math.Max(0, t - hold) * 16), bright = 0.35f + 0.65f * Clamp01(t * 22);
            float v = hz * t + 0.004f * Sin(5.5f * t) * Clamp01(t * 4);
            return (Sin(v) + 0.7f * bright * Sin(2 * v) + 0.55f * bright * Sin(3 * v) + 0.3f * bright * Sin(4 * v) + 0.18f * bright * Sin(5 * v)) * on * 0.45f;
        }

        /// <summary>One after the other: note, length in steps.</summary>
        static float Call(float t, float step, params int[] notes)
        {
            float v = 0, at = 0;
            for (int i = 0; i < notes.Length; i += 2) { v += Bugle(t - at, Hz(notes[i]), notes[i + 1] * step * 0.72f); at += notes[i + 1] * step; }
            return v;
        }

        /// <summary>Lots of little things, each at its own moment and pitch.</summary>
        static float Many(float t, int seed, int count, float from, float until, float low, float high, bool wood)
        {
            var dice = new System.Random(seed);
            float v = 0;
            for (int i = 0; i < count; i++)
            {
                float at = from + (until - from) * (float)Math.Pow(dice.NextDouble(), 1.4), hz = low + (high - low) * (float)dice.NextDouble(), loud = 0.35f + 0.65f * (float)dice.NextDouble();
                float k = t - at;
                if (k >= 0 && k < 0.15f) v += (wood ? Wood(k, hz) : Plastic(k, hz)) * loud;
            }
            return v;
        }

        public static Samples Make(ToyNoise noise)
        {
            var hiss = new Hiss(911 + (int)noise * 67);
            Filter a, b, c;
            float p = 0;
            int nth;
            switch (noise)
            {
                case ToyNoise.March: return new ToyMusic(false).Made;
                case ToyNoise.Charge: return new ToyMusic(true).Made;

                // ---- What's always there
                case ToyNoise.Night: // the fridge next door, and a clock
                    a = new Filter(260, 0.7f);
                    return Round(6f, 0.45f, t => { a.Run(hiss.Next()); return a.Low * 0.30f + (Sin(50 * t) + 0.5f * Sin(100 * t)) * 0.05f + Wood(t % 1f, (int)t % 2 == 0 ? 1450 : 1180) * 0.10f; });
                case ToyNoise.Heart:
                    return Round(1.8f, 0.8f, t => { float k = t % 0.9f, j = k - 0.24f; return Sin(48 * k + 0.9f * (1 - Exp(-k * 30))) * Exp(-k * 14) + (j > 0 ? 0.7f * Sin(44 * j + 0.8f * (1 - Exp(-j * 30))) * Exp(-j * 15) : 0); });
                case ToyNoise.Hoover:
                    a = new Filter(900, 1.2f); b = new Filter(2600, 2.5f); c = new Filter(180, 1.5f);
                    return Round(3f, 0.8f, t =>
                    {
                        float w = hiss.Next(), wow = 1 + 0.012f * Sin(2f / 3f * t);
                        a.Run(w); b.Run(w); c.Run(w);
                        p += 176 * wow / Synth.Rate;
                        return Drive(a.Band * 0.8f + b.Band * 0.5f + c.Low * 0.9f + (HeistSynth.Saw(p) * 0.35f + Sin(2 * p) * 0.3f + Sin(6.01f * p) * 0.16f) * (0.8f + 0.2f * Sin(8 * t)));
                    });
                case ToyNoise.Buzz: // an old bulb
                    a = new Filter(2400, 3f);
                    return Round(2f, 0.5f, t => { a.Run(HeistSynth.Saw(100 * t) + 0.3f * hiss.Next()); return a.Band * (0.75f + 0.25f * Sin(3 * t)) * 0.7f + Sin(100 * t) * 0.35f + Sin(300 * t) * 0.12f; });

                case ToyNoise.Crickets: // three of them, and the wind
                    a = new Filter(420, 0.7f);
                    return Round(6f, 0.40f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = a.Low * 0.16f * (0.8f + 0.2f * Sin(t / 3f));
                        for (int i = 0; i < 3; i++)
                        {
                            // Each chirps three or four times, and then has a rest.
                            float every = i == 0 ? 1f : i == 1 ? 1.5f : 1.2f, k = (t + 0.37f * i) % every, beat = k % 0.055f;
                            if (k < 0.055f * (3 + i % 2)) v += Sin((4100 + 370 * i) * k) * (float)Math.Sin(Math.PI * beat / 0.055f) * (0.16f - 0.04f * i);
                        }
                        return v;
                    });
                case ToyNoise.Chuff: // four puffs to a turn of its wheels, and wood on wood
                    a = new Filter(1150, 0.9f); b = new Filter(320, 1.2f);
                    return Round(1.92f, 0.75f, t =>
                    {
                        float k = t % 0.12f, w = hiss.Next(), loud = (int)(t / 0.12f + 0.001f) % 4 == 0 ? 1f : 0.62f, j = t % 0.24f - 0.05f;
                        a.Run(w); b.Run(w);
                        return a.Band * Clamp01(k * 160) * Exp(-k * 34) * loud * 1.3f + b.Low * 0.35f + Wood(j, 520) * 0.22f + Wood(j - 0.04f, 610) * 0.16f;
                    });
                case ToyNoise.Spray: // drops on sand
                    a = new Filter(3400, 0.7f); b = new Filter(1100, 0.8f);
                    return Round(3f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * (0.75f + 0.15f * Sin(2 * t) + 0.10f * Sin(19 * t)) * 0.8f + b.Band * (0.5f + 0.5f * Sin(7f / 3f * t)) * 0.35f + a.High * 0.12f; });

                // ---- The war
                case ToyNoise.Pop1: case ToyNoise.Pop2: case ToyNoise.Pop3: // a cap gun
                    nth = noise - ToyNoise.Pop1;
                    a = new Filter(1900 + 420 * nth, 1.1f); b = new Filter(5200, 0.8f);
                    return One(0.20f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * Exp(-t * 75) * 1.8f + b.High * Exp(-t * 170) * 0.8f + Sin(340 * t + 0.8f * (1 - Exp(-t * 60))) * Exp(-t * 50) * 0.7f + Plastic(t - 0.045f, 2100 + 160 * nth) * 0.22f; });
                case ToyNoise.Snipe: // one that you should notice
                    a = new Filter(1300, 1f); b = new Filter(3600, 1.6f);
                    return One(0.6f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Band * Exp(-t * 34) * 2.6f + b.Band * Exp(-t * 16) * 0.7f + Sin(170 * t + 1.1f * (1 - Exp(-t * 40))) * Exp(-t * 26) * 1.4f) + a.Band * Exp(-Math.Abs(t - 0.17f) * 40) * 0.25f; });
                case ToyNoise.Tick1: case ToyNoise.Tick2: // a pellet on plastic
                    nth = noise - ToyNoise.Tick1;
                    return One(0.11f, 0.6f, t => Plastic(t, 1700 + 500 * nth) + Plastic(t - 0.018f, 2600 + 300 * nth) * 0.4f);
                case ToyNoise.Rocket: // a bottle rocket
                    a = new Filter(900, 1.4f); b = new Filter(3800, 1f);
                    return One(0.95f, 0.8f, t => { a.Tune(700 + 2200 * t, 1.5f); float w = hiss.Next(); a.Run(w); b.Run(w); p += (900 + 1500 * t) / Synth.Rate; return (a.Band * 1.3f + b.High * 0.25f + Sin(p) * 0.12f) * Clamp01(t * 80) * Exp(-t * 3.6f) + Sin(120 * t) * Exp(-t * 28) * 0.8f; });
                case ToyNoise.Throw:
                    a = new Filter(1200, 2f);
                    return One(0.30f, 0.5f, t => { a.Tune(700 + 5200 * t, 2f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30) * Clamp01((0.28f - t) * 9) + Plastic(t, 1900) * 0.35f; });
                case ToyNoise.Boom1: case ToyNoise.Boom2: // small, but you'd duck
                    nth = noise - ToyNoise.Boom1;
                    a = new Filter(520 - 130 * nth, 0.9f); b = new Filter(2300, 0.8f);
                    return One(0.95f + 0.35f * nth, 1f, t =>
                    {
                        float w = hiss.Next(); a.Run(w); b.Run(w);
                        return Drive((Sin((72 - 14 * nth) * t + 1.9f * (1 - Exp(-t * 24))) * Exp(-t * (8.5f - 2 * nth)) * 1.7f + a.Low * Exp(-t * (11 - 3 * nth)) * 2.2f + b.Band * Exp(-t * 38) * 1.7f + Many(t, 5 + nth, 14, 0.08f, 0.7f, 1300, 3200, false) * 0.16f) * 1.2f);
                    });
                case ToyNoise.Fall1: case ToyNoise.Fall2: case ToyNoise.Fall3: // a soldier tips over
                    nth = noise - ToyNoise.Fall1;
                    return One(0.40f, 0.6f, t => Plastic(t - 0.10f, 1250 + 190 * nth) + Plastic(t - 0.16f - 0.02f * nth, 1600) * 0.5f + Plastic(t - 0.215f - 0.02f * nth, 1450 + 100 * nth) * 0.3f + Plastic(t - 0.255f - 0.02f * nth, 1800) * 0.16f);
                case ToyNoise.Tumble: return One(1.1f, 0.85f, t => Many(t, 12, 22, 0f, 0.85f, 420, 1050, true) + Many(t, 14, 8, 0f, 0.4f, 240, 420, true) * 0.7f);

                // ---- Orders
                case ToyNoise.Pick: return One(0.10f, 0.45f, t => Plastic(t, 1500) + Plastic(t - 0.03f, 2100) * 0.7f);
                case ToyNoise.Go1: case ToyNoise.Go2: // two beats on a tiny snare
                    nth = noise - ToyNoise.Go1;
                    a = new Filter(3100, 0.9f);
                    return One(0.24f, 0.55f, t => { a.Run(hiss.Next()); float k = t - 0.075f; return (a.Band + a.High * 0.3f) * (Exp(-t * 60) * 0.7f + (k > 0 ? Exp(-k * 40) : 0)) + Sin((230 + 30 * nth) * t) * Exp(-t * 40) * 0.5f + (k > 0 ? Sin((260 + 30 * nth) * k) * Exp(-k * 36) * 0.6f : 0); });
                case ToyNoise.Refuse: return One(0.16f, 0.5f, t => (Sin(196 * t) + 0.4f * Sin(392 * t)) * Clamp01(t * 200) * Exp(-t * 22));
                case ToyNoise.Freeze: // glass, going up
                    return One(0.6f, 0.55f, t => { float v = 0; for (int i = 0; i < 5; i++) { float k = t - i * 0.028f; if (k > 0) v += Sin((1700 + 480 * i) * k) * Exp(-k * (9 + 2 * i)) * 0.4f; } return v; });
                case ToyNoise.Thaw: return One(0.4f, 0.5f, t => { float v = 0; for (int i = 0; i < 4; i++) { float k = t - i * 0.03f; if (k > 0) v += Sin((2600 - 480 * i) * k) * Exp(-k * 18) * 0.4f; } return v + Plastic(t - 0.1f, 1200) * 0.4f; });
                case ToyNoise.Taken: return One(0.95f, 0.7f, t => Call(t, 0.095f, 70, 1, 70, 1, 74, 1, 77, 4));
                case ToyNoise.Lost: return One(0.8f, 0.6f, t => Call(t, 0.13f, 70, 1, 68, 1, 65, 3));
                case ToyNoise.Back: // boots on cardboard
                    a = new Filter(600, 1f);
                    return One(0.75f, 0.5f, t => { a.Run(hiss.Next()); float k = t % 0.15f; return (a.Low * Exp(-k * 40) * 1.2f + Sin(110 * k) * Exp(-k * 40)) * Clamp01((0.74f - t) * 6); });

                // ---- Mom
                case ToyNoise.Step1: case ToyNoise.Step2: // slippers, on the other side of the door
                    nth = noise - ToyNoise.Step1;
                    a = new Filter(300 - 50 * nth, 0.9f); b = new Filter(850, 0.8f);
                    return One(0.42f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin((58 + 6 * nth) * t + 0.8f * (1 - Exp(-t * 30))) * Exp(-t * 15) * 1.8f + a.Low * Exp(-t * 20) * 1.5f + b.Band * Exp(-Math.Abs(t - 0.12f) * 34) * 0.25f) * 1.1f); });
                case ToyNoise.DoorOpen: // the handle, and a hinge that nobody oils
                    a = new Filter(1500, 1.4f);
                    return One(0.95f, 0.7f, t =>
                    {
                        a.Run(hiss.Next());
                        float k = t - 0.14f, creak = 0;
                        if (k > 0) { p += (330 + 190 * k + 40 * Sin(3.1f * k)) / Synth.Rate; creak = HeistSynth.Saw(p) * Clamp01(k * 9) * Clamp01((0.78f - k) * 5) * (0.55f + 0.45f * Sin(27 * k)) * 0.20f; }
                        return Wood(t, 620) * 0.7f + a.Band * Exp(-t * 90) * 0.8f + Wood(t - 0.09f, 420) * 0.6f + creak;
                    });
                case ToyNoise.DoorShut:
                    a = new Filter(500, 0.9f);
                    return One(0.6f, 0.8f, t => { a.Run(hiss.Next()); return Drive((Sin(74 * t + 0.9f * (1 - Exp(-t * 40))) * Exp(-t * 15) * 1.6f + a.Low * Exp(-t * 22) * 1.8f + Wood(t - 0.05f, 700) * 0.5f) * 1.1f); });
                case ToyNoise.Sting: // caught in the light
                    return One(1.5f, 0.85f, t => { float v = 0; foreach (int n in new[] { 50, 56, 62, 63, 69 }) v += HeistSynth.Saw(Hz(n) * t * (1 + 0.002f * n % 3)) * 0.18f; return Drive(v * Clamp01(t * 70) * (Exp(-t * 3.2f) + 0.25f * Exp(-Math.Abs(t - 0.5f) * 4)) + Sin(52 * t) * Exp(-t * 6)); });
                case ToyNoise.Swoop: // a hand comes down
                    a = new Filter(400, 1.4f);
                    return One(0.62f, 0.8f, t => { a.Tune(1500 - 1900 * t, 1.4f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 6) * Clamp01((0.6f - t) * 7) * 1.4f; });
                case ToyNoise.Scoop: return One(0.75f, 0.75f, t => Many(t, 51, 18, 0f, 0.42f, 900, 2100, false) + Sin(95 * t) * Exp(-t * 18) * 0.6f);

                // ---- The dog
                case ToyNoise.Bark1: case ToyNoise.Bark2:
                    nth = noise - ToyNoise.Bark1;
                    a = new Filter(900, 2.2f); b = new Filter(1900, 2.5f);
                    return One(0.34f, 0.95f, t =>
                    {
                        float k = t < 0.05f ? t / 0.05f : 1 - (t - 0.05f) * 1.9f;
                        p += (250 + 60 * nth + 330 * Math.Max(0, k)) / Synth.Rate;
                        float w = HeistSynth.Saw(p) + 0.7f * hiss.Next();
                        a.Run(w); b.Run(w);
                        return Drive((a.Band * 1.4f + b.Band * 0.9f + 0.3f * w) * Clamp01(t * 110) * Exp(-Math.Max(0, t - 0.07f) * 21) * 1.6f);
                    });
                case ToyNoise.Growl:
                    a = new Filter(420, 1.5f);
                    return One(1.0f, 0.7f, t => { p += (78 + 10 * Sin(2.2f * t)) / Synth.Rate; a.Run(HeistSynth.Saw(p) + 0.6f * hiss.Next()); return a.Band * (0.6f + 0.4f * Sin(26 * t)) * Clamp01(t * 8) * Clamp01((1f - t) * 5); });
                case ToyNoise.Paw1: case ToyNoise.Paw2:
                    nth = noise - ToyNoise.Paw1;
                    a = new Filter(420, 0.9f);
                    return One(0.14f, 0.6f, t => { a.Run(hiss.Next()); return a.Low * Exp(-t * 50) * 1.4f + Plastic(t - 0.008f, 2700 + 300 * nth) * 0.18f + Sin(130 * t) * Exp(-t * 45) * 0.5f; });

                // ---- The vacuum cleaner
                case ToyNoise.Whirr: case ToyNoise.Unwhirr: // it winds up, or down
                    bool up = noise == ToyNoise.Whirr;
                    a = new Filter(700, 1.2f);
                    return One(1.5f, 0.8f, t =>
                    {
                        float k = up ? 1 - Exp(-t * 2.6f) : Exp(-t * 2.4f), end = up ? Clamp01((1.5f - t) * 4) : Clamp01((1.45f - t) * 3);
                        p += (30 + 146 * k) / Synth.Rate;
                        a.Tune(200 + 800 * k, 1.2f); a.Run(hiss.Next());
                        return Drive((a.Band * k + HeistSynth.Saw(p) * 0.4f * k + Sin(2 * p) * 0.3f * k) * end * Clamp01(t * 30)) + (up ? Wood(t, 900) * 0.4f : 0);
                    });
                case ToyNoise.Thoop: // somebody goes up the pipe
                    return One(0.55f, 0.85f, t => { p += (180 + 1500 * t * t * 6) / Synth.Rate; return Sin(p) * Clamp01(t * 60) * Clamp01((0.24f - t) * 14) + Many(t, 77, 10, 0.20f, 0.5f, 900, 1700, false) * 0.5f; });

                // ---- The train
                case ToyNoise.Whistle: // two pipes, twice
                    a = new Filter(2600, 1.5f);
                    return One(1.15f, 0.65f, t =>
                    {
                        a.Run(hiss.Next());
                        float k = t < 0.32f ? t : t - 0.38f, on = t < 0.32f ? Clamp01(k * 40) * Clamp01((0.30f - k) * 25) : k < 0 ? 0 : Clamp01(k * 40) * Clamp01((0.72f - k) * 6), v = 1 + 0.004f * Sin(7 * t);
                        return ((Sin(1180 * v * t) + Sin(1480 * v * t) * 0.8f + Sin(2360 * v * t) * 0.2f) * 0.4f + a.Band * 0.18f) * on;
                    });
                case ToyNoise.Brake: // steam, and wheels that stop
                    a = new Filter(3600, 0.9f);
                    return One(1.1f, 0.55f, t => { a.Run(hiss.Next()); return (a.Band + 0.4f * a.High) * Clamp01(t * 14) * Exp(-t * 3.4f) + Wood(t, 480) * 0.6f + Wood(t - 0.13f, 560) * 0.4f + Sin((1900 - 500 * t) * t) * Exp(-t * 9) * 0.10f; });

                // ---- The garden
                case ToyNoise.Gurgle: // the tap is on, and the hose fills
                    a = new Filter(700, 1.6f);
                    return One(1.7f, 0.7f, t =>
                    {
                        a.Tune(420 + 1500 * t, 1.6f); a.Run(hiss.Next());
                        float k = t % 0.13f, n = (int)(t / 0.13f), up = 260 + 47 * (n * 5 % 7) + 1500 * k;
                        return a.Band * Clamp01(t * 3) * Clamp01((1.7f - t) * 4) * 0.7f + Sin(up * k) * Clamp01(k * 200) * Exp(-k * 26) * Clamp01((1.5f - t) * 4) * 0.7f + Plastic(t, 700) * 0.5f;
                    });
                case ToyNoise.Splash:
                    a = new Filter(1500, 0.8f); b = new Filter(4200, 0.8f);
                    return One(0.6f, 0.7f, t => { float w = hiss.Next(), k = t - 0.10f; a.Run(w); b.Run(w); return Drive(a.Band * Clamp01(t * 120) * Exp(-t * 13) * 1.6f + b.Band * Exp(-t * 7) * Clamp01(t * 20) * 0.5f + (k > 0 ? Sin((300 + 900 * k) * k) * Exp(-k * 24) * 0.5f : 0)); });
                case ToyNoise.Crumble: // a wall of wet sand
                    a = new Filter(480, 0.9f); b = new Filter(2100, 0.7f);
                    return One(1.0f, 0.85f, t =>
                    {
                        float w = hiss.Next(), grain = 0.55f + 0.45f * Sin(31 * t + 2 * Sin(13 * t)); a.Run(w); b.Run(w);
                        return Drive(a.Low * Exp(-t * 9) * 2.4f + Sin(70 * t + 0.8f * (1 - Exp(-t * 30))) * Exp(-t * 14) * 1.1f + b.Band * grain * Clamp01(t * 25) * Exp(-t * 5) * 0.7f);
                    });

                // ---- The rest
                case ToyNoise.Click: return One(0.16f, 0.75f, t => Plastic(t, 1100) + Plastic(t - 0.035f, 800) * 0.9f);
                case ToyNoise.Sizzle:
                    a = new Filter(5200, 1f);
                    return One(1.2f, 0.6f, t => { a.Run(hiss.Next()); return (a.Band + 0.5f * a.High) * Clamp01(t * 12) * Exp(-t * 2.6f) * (0.55f + 0.45f * Sin(23 * t + 3 * Sin(7 * t))); });
                case ToyNoise.Arm: return One(0.5f, 0.45f, t => Plastic(t, 900) + (t > 0.2f ? Sin(1900 * t) * Clamp01((t - 0.2f) * 300) * Exp(-(t - 0.2f) * 22) * 0.7f : 0));
                case ToyNoise.Found: return One(0.5f, 0.5f, t => { float k = t % 0.11f; return t < 0.42f ? Sin(1650 * t) * Clamp01(k * 300) * Exp(-k * 28) : 0; });

                case ToyNoise.Won: return One(2.7f, 0.95f, t => Call(t, 0.12f, 65, 1, 65, 1, 70, 2, 74, 1, 70, 1, 74, 2, 77, 8) + Call(t - 0.72f, 0.12f, 62, 2, 65, 8) * 0.5f);
                case ToyNoise.Beaten: return One(2.4f, 0.8f, t => Call(t, 0.24f, 65, 1, 62, 1, 58, 1, 57, 1, 53, 4)); // taps, more or less
                default: return One(1.4f, 0.7f, t => Call(t, 0.16f, 65, 1, 65, 1, 65, 4)); // Drawn
            }
        }
    }

    /// <summary>
    /// The music: a march in B flat for very small feet, in two layers of the same length. March is the drums, a tuba and plucked
    /// strings; Charge puts a piccolo, brass and a harder beat over it.
    /// </summary>
    sealed class ToyMusic
    {
        const int Rate = 32000, Step = 4180, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // a step is a sixteenth: 115 beats a minute
        static readonly int[] Roots = { 46, 46, 41, 41, 41, 41, 46, 46, 43, 43, 48, 48, 51, 46, 41, 46 };
        static readonly int[] Thirds = { 4, 4, 4, 4, 4, 4, 4, 4, 3, 3, 4, 4, 4, 4, 4, 4 }; // minor or major
        /// <summary>The tune: for each pair of bars, which sixteenth and which note.</summary>
        static readonly int[][] Lead =
        {
            new[] { 0, 82, 3, 82, 4, 86, 8, 89, 12, 86, 16, 87, 19, 86, 20, 84, 24, 82, 28, 86 },
            new[] { 0, 84, 3, 84, 4, 81, 8, 84, 12, 87, 16, 86, 19, 84, 20, 82, 24, 81, 28, 77 },
            new[] { 0, 81, 3, 81, 4, 84, 8, 87, 12, 84, 16, 86, 19, 87, 20, 89, 24, 87, 28, 84 },
            new[] { 0, 86, 4, 82, 8, 89, 12, 86, 16, 82, 20, 82, 22, 84, 24, 82 },
            new[] { 0, 82, 3, 82, 4, 79, 8, 82, 12, 86, 16, 87, 19, 86, 20, 82, 24, 79 },
            new[] { 0, 84, 3, 84, 4, 88, 8, 91, 12, 88, 16, 89, 19, 88, 20, 84, 24, 82, 28, 79 },
            new[] { 0, 87, 3, 87, 4, 91, 8, 94, 12, 91, 16, 89, 19, 89, 20, 86, 24, 82, 28, 86 },
            new[] { 0, 84, 4, 87, 8, 81, 12, 84, 16, 82, 18, 82, 20, 82, 24, 82 },
        };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        Hiss noise = new Hiss(733);
        public readonly Samples Made;

        public ToyMusic(bool charge)
        {
            for (int bar = 0; bar < Bars; bar++)
                if (charge) Charge(bar * Bar, bar, Roots[bar], Thirds[bar]);
                else March(bar * Bar, bar, Roots[bar], Thirds[bar]);
            // A small room.
            foreach (int back in new[] { 1490 * 2, 2311 * 2 })
                for (int i = 0; i < room.Length; i++) mix[i] += room[(i - back + room.Length) % room.Length ^ 1] * 0.20f;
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

        void Snare(int at, float loud, float ring = 26)
        {
            var f = new Filter(2900, 0.8f, Rate);
            for (int i = 0; i < Rate / 5; i++)
            {
                float t = (float)i / Rate;
                f.Run(noise.Next());
                Put(at + i, ((f.Band + f.High * 0.35f) * Exp(-t * ring) + Synth.Sin(215 * t) * Exp(-t * 34) * 0.55f) * loud, 0.58f, 0.5f);
            }
        }

        /// <summary>Quick beats that run into each other.</summary>
        void Roll(int at, int steps, float loud) { for (int i = 0; i < steps * 3; i++) Snare(at + i * Step / 3, loud * (0.35f + 0.65f * i / (steps * 3f)), 40); }

        void Drum(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(58 * t + 1.2f * (1 - Exp(-t * 34))) * Exp(-t * 10) * 1.6f) * loud, 0.45f, 0.2f); }
        }

        void Cymbal(int at, float loud)
        {
            var f = new Filter(6800, 0.8f, Rate);
            for (int i = 0; i < Rate; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * 5), 0.38f, 0.4f); }
        }

        void Tuba(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(420, 1f, Rate);
            for (int i = 0; i < length; i++)
            {
                f.Run(HeistSynth.Saw(hz * i / Rate));
                Put(at + i, (f.Low * 0.9f + Synth.Sin(hz * i / Rate) * 0.6f) * loud * Math.Min(1, i / 500f) * Math.Min(1, (length - i) / 900f), 0.42f, 0.3f);
            }
        }

        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.5f * Synth.Sin(2 * hz * t) * Exp(-t * 14) + 0.25f * Synth.Sin(3 * hz * t) * Exp(-t * 25)) * Exp(-t * 17) * loud * Math.Min(1, i / 50f), pan, 0.4f);
            }
        }

        void Piccolo(int at, int note, float loud, int length)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 2, 2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, v = hz * t + 0.006f * Synth.Sin(5.8f * t) * Math.Min(1, t * 5);
                f.Run(noise.Next());
                Put(at + i, (Synth.Sin(v) + 0.22f * Synth.Sin(2 * v) + 0.06f * Synth.Sin(3 * v) + f.Band * 0.12f) * loud * Math.Min(1, i / 300f) * Math.Min(1, (length - i) / 700f), 0.60f, 0.8f);
            }
        }

        void Brass(int at, int note, float loud, int length, float pan)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(1400, 1f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(700 + 1700 * Math.Min(1, t * 24) * Exp(-t * 5), 1.1f, Rate);
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.004f * t));
                Put(at + i, f.Low * 0.5f * loud * Math.Min(1, i / 250f) * Math.Min(1, (length - i) / 800f), pan, 0.5f);
            }
        }

        void March(int at, int bar, int root, int third)
        {
            // Left, right, left, right.
            Drum(at, 0.75f); Drum(at + 8 * Step, 0.65f);
            foreach (int s in new[] { 0, 4, 6, 7, 8, 12, 14 }) Snare(at + s * Step, s % 8 == 4 ? 0.42f : 0.20f);
            if (bar % 4 == 3) Roll(at + 12 * Step, 4, 0.34f);
            Tuba(at, root, 0.50f, Step * 3); Tuba(at + 8 * Step, root - 5, 0.46f, Step * 3);
            foreach (int s in new[] { 4, 12 }) foreach (int n in new[] { 0, third, 7 }) Pluck(at + s * Step, root + 12 + n, 0.20f, 0.30f + 0.04f * n);
            if (bar % 4 == 2) foreach (int s in new[] { 6, 14 }) foreach (int n in new[] { third, 7 }) Pluck(at + s * Step, root + 24 + n, 0.12f, 0.7f);
        }

        void Charge(int at, int bar, int root, int third)
        {
            foreach (int s in new[] { 0, 4, 8, 12 }) Drum(at + s * Step, 0.55f);
            for (int s = 2; s < 16; s += 4) { Snare(at + s * Step, 0.22f, 50); Snare(at + (s + 1) * Step, 0.14f, 60); }
            if (bar % 4 == 0) Cymbal(at, 0.20f);
            foreach (int s in new[] { 0, 3, 6, 10, 12 }) foreach (int n in new[] { 0, third, 7 }) Brass(at + s * Step, root + 12 + n, s == 0 ? 0.17f : 0.12f, Step * (s == 0 || s == 6 ? 2 : 1), 0.32f + 0.02f * n);
            if (bar % 2 != 0) return;
            var tune = Lead[bar / 2];
            for (int i = 0; i < tune.Length; i += 2)
            {
                int until = i + 2 < tune.Length ? tune[i + 2] : 32;
                Piccolo(at + tune[i] * Step, tune[i + 1], 0.24f, (int)(Math.Min(until - tune[i], 6) * Step * 0.82f));
            }
        }
    }
}
