using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Crash
{
    /// <summary>What the lab can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum CrashNoise
    {
        Pulse, Heat, // the music
        Hum, Breath, Rail,
        Step1, Step2, Step3, Drag, Swing1, Swing2, Stab1, Stab2, Block1, Block2, Clash, Beat, Thunk, Crack, Swap, Clatter, Raise, Broken, Gasp, Bump, Grunt1, Grunt2, Fall, Heart, Buzzer, Tick,
        Parry, Alarm, Rocket, Slam, Rammed,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class CrashSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CrashNoise.Count];
        static readonly Queue<KeyValuePair<CrashNoise, Samples>> made = new Queue<KeyValuePair<CrashNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CrashNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CrashNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Crash Test sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CrashNoise.Count) return;
                Samples samples = null;
                try { samples = CrashSynth.Make((CrashNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CrashNoise, Samples>((CrashNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CrashNoise, Samples> one;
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
    public static class CrashSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Struck metal: partials that don't belong together, the high ones gone first.</summary>
        static float Ring(float t, float hz, float decay, float bright)
        {
            float v = 0;
            float[] at = { 1f, 1.483f, 2.217f, 2.931f, 4.07f, 5.63f, 7.21f }, loud = { 0.7f, 1f, 0.75f, 0.8f, 0.55f, 0.42f, 0.3f };
            for (int i = 0; i < at.Length; i++) v += Sin(hz * at[i] * t + i * 0.21f) * loud[i] * Exp(-t * decay * (1 + i * bright));
            return v * 0.42f;
        }

        public static Samples Make(CrashNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 23);
            Filter a, b, c;
            float p = 0;
            int n = (int)noise;
            switch (noise)
            {
                case CrashNoise.Pulse: case CrashNoise.Heat: return new CrashMusic(noise == CrashNoise.Heat).Made;

                // ---- Loops
                case CrashNoise.Hum: // big lamps, a fan, a machine that is waiting
                    a = new Filter(220, 0.7f); b = new Filter(2400, 0.7f);
                    return HeistSynth.Round(4f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.3f + b.Low * 0.12f + (Sin(120 * t) * 0.8f + Sin(60 * t) + Sin(240 * t) * 0.35f + Sin(480 * t) * 0.1f) * 0.08f; });
                case CrashNoise.Breath: // out and in, behind a visor
                    a = new Filter(900, 1.4f); b = new Filter(2100, 1.1f);
                    return HeistSynth.Round(2f, 0.6f, t =>
                    {
                        float w = hiss.Next(), k = t % 1f;
                        bool out_ = k < 0.5f;
                        float e = (float)Math.Pow(Math.Sin(Math.PI * (out_ ? k * 2 : k * 2 - 1)), 1.6);
                        a.Run(w); b.Run(w);
                        return (out_ ? a.Band * 1.4f + b.Band * 0.35f : a.Band * 0.35f + b.Band * 0.9f) * e;
                    });
                case CrashNoise.Rail: // a sled's motor
                    a = new Filter(640, 2.2f);
                    return HeistSynth.Round(2f, 0.5f, t => { a.Run(hiss.Next()); return Drive(Sin(92 * t) + 0.6f * Sin(184 * t) + 0.35f * Sin(368 * t)) * 0.5f + a.Band * (0.3f + 0.2f * Sin(23 * t)); });

                // ---- Feet
                case CrashNoise.Step1: case CrashNoise.Step2: case CrashNoise.Step3: // rubber soles on a sealed floor
                    a = new Filter(330 + 60 * (n - (int)CrashNoise.Step1), 1.5f); b = new Filter(1900, 1.1f); c = new Filter(3600, 9);
                    return HeistSynth.One(0.24f, 0.75f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w); c.Run(w);
                        return Sin(92 * t) * Exp(-t * 44) + a.Band * Exp(-t * 38) * 1.4f + b.Band * Exp(-t * 80) * 0.6f + (noise == CrashNoise.Step2 ? c.Band * Clamp01((t - 0.05f) * 80) * Exp(-Math.Max(0, t - 0.05f) * 40) * 0.12f : 0);
                    });
                case CrashNoise.Drag:
                    a = new Filter(760, 1.2f); b = new Filter(2700, 6);
                    return HeistSynth.One(0.5f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.35f * (0.6f + 0.4f * Sin(37 * t))) * Clamp01(t * 14) * Clamp01((0.5f - t) * 5) + Sin(78 * t) * Exp(-t * 30) * 0.7f; });

                // ---- Knives and shields
                case CrashNoise.Swing1: case CrashNoise.Swing2:
                    a = new Filter(900, 1.6f);
                    return HeistSynth.One(0.3f, 0.7f, t => { float k = t / 0.3f; a.Tune(700 + 3600 * (float)Math.Sin(Math.PI * Clamp01(k * 1.15f)) + (noise == CrashNoise.Swing2 ? 500 : 0), 1.8f); a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Math.Sin(Math.PI * k), 2); });
                case CrashNoise.Stab1: case CrashNoise.Stab2: // through thick cloth, and in
                    a = new Filter(1500, 1.2f); b = new Filter(420, 1.6f); c = new Filter(5200, 1);
                    return HeistSynth.One(0.42f, 0.95f, t =>
                    {
                        float w = hiss.Next(), wet = Clamp01((t - 0.03f) * 60) * Exp(-Math.Max(0, t - 0.03f) * 19);
                        a.Tune(noise == CrashNoise.Stab1 ? 1500 - 1500 * Clamp01(t * 3) + 300 : 1100 + 900 * Clamp01(t * 4), 2.4f);
                        a.Run(w * (0.6f + 0.4f * Sin(71 * t + 3 * Sin(19 * t)))); b.Run(w); c.Run(w);
                        return Drive(Sin(74 * t) * Exp(-t * 27) * 1.3f + b.Band * Exp(-t * 26) * 1.7f + a.Band * wet * 1.5f + c.High * Exp(-t * 120) * 0.7f);
                    });
                case CrashNoise.Block1: case CrashNoise.Block2: // steel dome, a hand's breadth across
                    a = new Filter(2600, 1.4f);
                    return HeistSynth.One(0.9f, 0.95f, t =>
                    {
                        a.Run(hiss.Next());
                        return Drive(Ring(t, noise == CrashNoise.Block1 ? 497 : 553, 8.5f, 0.5f) * 1.6f + Sin(118 * t) * Exp(-t * 34) * 1.2f + a.Band * Exp(-t * 75) * 1.4f);
                    });
                case CrashNoise.Clash: // blade on blade, and sliding off
                    a = new Filter(5400, 3);
                    return HeistSynth.One(1.3f, 0.95f, t =>
                    {
                        a.Run(hiss.Next());
                        return Ring(t, 1730, 5, 0.35f) * 1.2f + Ring(t, 2210, 6.5f, 0.3f) * 0.7f + a.Band * (Exp(-t * 70) * 1.8f + Clamp01((t - 0.05f) * 30) * Exp(-Math.Max(0, t - 0.05f) * 13) * 0.55f) + Sin(210 * t) * Exp(-t * 60) * 0.5f;
                    });
                case CrashNoise.Beat:
                    a = new Filter(4300, 2);
                    return HeistSynth.One(0.8f, 0.85f, t => { a.Run(hiss.Next()); return Ring(t, 1390, 8, 0.45f) * 1.2f + a.Band * Exp(-t * 60) * 1.5f + Sin(165 * t) * Exp(-t * 45) * 0.8f; });
                case CrashNoise.Thunk: // hard vinyl, foam behind it, and the post it hangs on
                    a = new Filter(620, 2.2f); b = new Filter(2900, 1.2f);
                    return HeistSynth.One(0.7f, 0.9f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(148 * t - 90 * t * t) * Exp(-t * 26) * 1.4f + a.Band * Exp(-t * 30) * 1.8f + b.Band * Exp(-t * 85)) + Ring(t, 233, 7, 0.8f) * 0.22f; });
                case CrashNoise.Raise:
                    a = new Filter(1300, 1.1f);
                    return HeistSynth.One(0.22f, 0.5f, t => { a.Tune(700 + 5200 * t, 1.1f); a.Run(hiss.Next()); return a.Band * (float)Math.Sin(Math.PI * t / 0.22f) + Ring(t, 880, 60, 0.6f) * 0.2f; });
                case CrashNoise.Broken: // the whole arm knocked out of the way
                    a = new Filter(900, 0.9f);
                    return HeistSynth.One(1.4f, 1f, t => { a.Run(hiss.Next()); float k = Math.Max(0, t - 0.09f); return Drive(Ring(t, 331, 5, 0.45f) * 1.9f + Sin(64 * t) * Exp(-t * 14) * 1.5f + a.Band * Exp(-t * 24) * 1.6f + (t > 0.09f ? Ring(k, 611, 11, 0.5f) * 0.8f : 0)); });
                case CrashNoise.Clatter: // a shield finding its rest on the floor
                    a = new Filter(2100, 2);
                    return HeistSynth.One(1.6f, 0.85f, t =>
                    {
                        float v = 0, at = 0.33f, gap = 0.24f;
                        a.Run(hiss.Next());
                        for (int i = 0; i < 11 && t > at; i++) { float k = t - at; v += (Ring(k, 520 + 23 * (i % 3), 15, 0.5f) + a.Band * Exp(-k * 90)) * (1 - i * 0.075f); at += gap; gap *= 0.78f; }
                        return Drive(v);
                    });
                case CrashNoise.Swap:
                    a = new Filter(1700, 1);
                    return HeistSynth.One(0.6f, 0.6f, t => { a.Run(hiss.Next()); float k = Math.Max(0, t - 0.4f); return a.Band * (Exp(-Math.Abs(t - 0.12f) * 22) * 0.6f + Exp(-Math.Abs(t - 0.38f) * 40)) + (t > 0.4f ? Sin(190 * k) * Exp(-k * 40) : 0); });

                // ---- The two of them
                case CrashNoise.Crack: // something that isn't coming back
                    a = new Filter(1900, 2.6f); b = new Filter(300, 1.2f);
                    return HeistSynth.One(1.1f, 1f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        foreach (float at in new[] { 0f, 0.028f, 0.05f, 0.083f }) if (t > at) v += a.Band * Exp(-(t - at) * 120) * 2.2f;
                        return Drive(v + b.Band * Exp(-t * 16) * 2 + Sin(58 * t - 14 * t * t) * Exp(-t * 6) * 1.4f);
                    });
                case CrashNoise.Gasp:
                    a = new Filter(1500, 1.6f);
                    return HeistSynth.One(0.9f, 0.6f, t => { a.Tune(t < 0.4f ? 1300 + 1500 * t : 900 - 300 * (t - 0.4f), 1.7f); a.Run(hiss.Next()); return a.Band * (t < 0.4f ? (float)Math.Sin(Math.PI * t / 0.4f) : 0.8f * (float)Math.Sin(Math.PI * Clamp01((t - 0.4f) / 0.5f))); });
                case CrashNoise.Grunt1: case CrashNoise.Grunt2: // through a helmet
                    a = new Filter(noise == CrashNoise.Grunt1 ? 620 : 520, 5); b = new Filter(1150, 6); c = new Filter(1900, 0.8f);
                    return HeistSynth.One(0.42f, 0.8f, t =>
                    {
                        float hz = (noise == CrashNoise.Grunt1 ? 128 : 112) * (1 + 0.25f * Exp(-t * 14) - 0.5f * t);
                        p += hz / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 1.2f) + hiss.Next() * 0.4f, e = Clamp01(t * 45) * Exp(-t * 9);
                        a.Run(v); b.Run(v);
                        c.Run((a.Band * 1.4f + b.Band * 0.6f) * e);
                        return c.Low;
                    });
                case CrashNoise.Bump:
                    a = new Filter(340, 1.3f); b = new Filter(1500, 5);
                    return HeistSynth.One(0.6f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w * (0.5f + 0.5f * Sin(13 * t))); return Sin(96 * t) * Exp(-t * 24) + a.Band * Exp(-t * 22) * 1.3f + b.Band * Clamp01((t - 0.08f) * 10) * Exp(-t * 7) * 0.4f; });
                case CrashNoise.Fall: // knees, then everything else
                    a = new Filter(240, 1.1f); b = new Filter(1300, 0.9f);
                    return HeistSynth.One(1.5f, 1f, t =>
                    {
                        float w = hiss.Next(), k = Math.Max(0, t - 0.42f);
                        a.Run(w); b.Run(w);
                        float one = Drive(Sin(82 * t) * Exp(-t * 20) + a.Band * Exp(-t * 22) * 1.3f) * 0.6f;
                        return one + (t > 0.42f ? Drive(Sin(56 * k) * Exp(-k * 12) * 1.6f + a.Band * Exp(-k * 13) * 2 + b.Band * Exp(-k * 28) * 0.8f) : 0);
                    });
                case CrashNoise.Heart:
                    return HeistSynth.One(0.5f, 0.95f, t => Thump(t, 56) + (t > 0.17f ? Thump(t - 0.17f, 45) * 0.72f : 0));

                // ---- The lab
                case CrashNoise.Buzzer: // the test begins, or is over
                    return HeistSynth.One(0.95f, 0.7f, t => Drive((HeistSynth.Saw(233 * t) + HeistSynth.Saw(311 * t) + HeistSynth.Saw(235.5f * t)) * 0.9f) * Clamp01(t * 90) * Clamp01((0.95f - t) * 14));
                case CrashNoise.Alarm: // two tones, up and down, from horns in the corners
                    a = new Filter(1500, 1.1f);
                    return HeistSynth.One(2.4f, 0.8f, t =>
                    {
                        float k = t % 0.6f, hz = k < 0.3f ? 620 : 465, e = Clamp01(k % 0.3f * 90) * Clamp01((0.3f - k % 0.3f) * 60);
                        p += hz / Synth.Rate;
                        a.Run(Drive((HeistSynth.Saw(p) + 0.6f * HeistSynth.Saw(p * 1.006f)) * 1.1f));
                        return (a.Band * 1.2f + a.Low * 0.5f) * e * Clamp01((2.4f - t) * 10);
                    });
                case CrashNoise.Rocket: // what pushes the sled, and its runners on the rails
                    a = new Filter(420, 0.8f); b = new Filter(3100, 2.4f);
                    return HeistSynth.Round(1.5f, 0.4f, t => { float w = hiss.Next(); a.Run(w); b.Run(w * (0.6f + 0.4f * Sin(47 * t))); return Drive(a.Low * 2.4f + Sin(58 * t) * 0.5f + Sin(87 * t) * 0.3f) * 0.8f + b.Band * 0.55f; });
                case CrashNoise.Slam: // a ton of it against the stops
                    a = new Filter(260, 1); b = new Filter(2300, 1.2f);
                    return HeistSynth.One(1.6f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(47 * t - 9 * t * t) * Exp(-t * 8) * 1.9f + a.Band * Exp(-t * 14) * 2.4f + b.Band * Exp(-t * 40) * 1.2f) + Ring(t, 187, 4.2f, 0.4f) * 0.7f; });
                case CrashNoise.Rammed: // somebody was still standing there
                    a = new Filter(420, 1.4f); b = new Filter(1700, 1.1f);
                    return HeistSynth.One(1.1f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(61 * t - 20 * t * t) * Exp(-t * 11) * 2.1f + a.Band * Exp(-t * 17) * 2.4f + b.Band * Exp(-t * 48) * 1.3f) + Ring(t, 263, 12, 0.7f) * 0.4f; });
                case CrashNoise.Parry: // a clean one, and the blade singing off to the side
                    a = new Filter(4700, 2.2f);
                    return HeistSynth.One(1.5f, 0.95f, t => { a.Tune(4700 - 2100 * Clamp01(t * 4), 2.2f); a.Run(hiss.Next()); return Ring(t, 2090, 3.6f, 0.28f) * 1.3f + Ring(t, 1395, 6, 0.4f) * 0.8f + a.Band * (Exp(-t * 60) * 2 + Clamp01((t - 0.03f) * 40) * Exp(-Math.Max(0, t - 0.03f) * 15) * 0.8f) + Sin(180 * t) * Exp(-t * 42) * 0.9f; });
                case CrashNoise.Tick:
                    return HeistSynth.One(0.1f, 0.5f, t => Sin(1560 * t) * Exp(-t * 60));
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);

            float Thump(float t, float hz) => Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 34)) * 0.4f) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
        }
    }

    /// <summary>
    /// The music: eight bars at 104 beats a minute made of what stands about in a lab. Pulse is a low machine and a relay
    /// ticking; Heat puts drums, struck steel and a warning tone on top.
    /// </summary>
    sealed class CrashMusic
    {
        const int Rate = 32000, Step = 4616, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 33, 33, 36, 33, 33, 33, 31, 32 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(55);
        public readonly Samples Made;

        public CrashMusic(bool hot)
        {
            for (int bar = 0; bar < Bars; bar++) if (hot) Hot(bar * Bar, bar, Roots[bar]); else Cold(bar * Bar, bar, Roots[bar]);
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

        /// <summary>A gritty low note whose top opens and shuts.</summary>
        void Machine(int at, int note, float loud, int steps, float open)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(300, 2.2f, Rate);
            int n = Step * steps;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(130 + open * Exp(-t * 9), 2.2f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.6f + HeistSynth.Saw(hz * 1.007f * t + 0.4f) * 0.6f + Synth.Sin(hz * 0.5f * t) * 0.7f);
                Put(at + i, Synth.Drive(f.Low * 1.6f) * loud * Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 400f), 0.5f, 0.1f);
            }
        }

        void Relay(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 25; i++) { float t = (float)i / Rate; Put(at + i, (noise.Next() * Exp(-t * 700) + Synth.Sin(hz * t) * Exp(-t * 170) * 0.6f) * loud, pan, 0.45f); }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(45 * t + 2.6f * (1 - Exp(-t * 38))) * 2f) * Exp(-t * 10) * loud, 0.5f, 0.08f); }
        }

        /// <summary>A hammer on a girder.</summary>
        void Steel(int at, float hz, float loud, float pan)
        {
            float[] part = { 1f, 1.51f, 2.36f, 3.19f, 4.43f };
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate, v = noise.Next() * Exp(-t * 130) * 0.8f;
                for (int k = 0; k < part.Length; k++) v += Synth.Sin(hz * part[k] * t) * Exp(-t * (9 + 5 * k)) * 0.34f;
                Put(at + i, v * loud, pan, 0.5f);
            }
        }

        void Clap(int at, float loud)
        {
            var f = new Filter(1700, 0.9f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band + f.High * 0.4f) * (Exp(-t * 21) + 0.7f * Exp(-(t % 0.011f) * 260) * (t < 0.033f ? 1 : 0)) * loud, 0.5f, 0.35f); }
        }

        void Hat(int at, float loud, float decay, float pan)
        {
            var f = new Filter(7600, 0.8f, Rate);
            for (int i = 0; i < Rate / 10; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * decay), pan, 0.06f); }
        }

        void Tone(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, e = Math.Min(1, i / 900f) * Math.Min(1, (length - i) / 2500f);
                Put(at + i, (Synth.Sin(hz * t + 0.6f * Synth.Sin(hz * 2.01f * t)) + 0.4f * Synth.Sin(hz * 1.5f * t)) * e * loud * (0.75f + 0.25f * Synth.Sin(6.9f * t)), pan, 0.6f);
            }
        }

        void Cold(int at, int bar, int root)
        {
            foreach (int s in bar % 2 == 0 ? new[] { 0, 3, 6, 10, 12 } : new[] { 0, 3, 6, 8, 11, 14 }) Machine(at + s * Step, root + (s == 10 || s == 14 ? 1 : 0), 0.62f, s % 4 == 0 ? 3 : 2, 620);
            for (int s = 0; s < 16; s++) if (s % 4 == 2 || s == 7 || s == 15 && bar % 2 == 1) Relay(at + s * Step, s % 8 == 2 ? 2700 : 2100, 0.2f, s % 8 < 4 ? 0.3f : 0.7f);
            if (bar % 4 == 1) Tone(at + 8 * Step, root + 36, Step * 7, 0.07f, 0.35f);
            if (bar % 4 == 3) { Tone(at, root + 37, Step * 6, 0.07f, 0.65f); Steel(at + 12 * Step, 311, 0.12f, 0.6f); }
        }

        void Hot(int at, int bar, int root)
        {
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 8, 11 } : new[] { 0, 3, 8, 14 }) Kick(at + s * Step, 0.95f);
            Clap(at + 4 * Step, 0.5f); Clap(at + 12 * Step, 0.55f);
            for (int s = 0; s < 16; s++) Hat(at + s * Step, s % 4 == 2 ? 0.2f : 0.09f, s % 4 == 2 ? 32 : 85, 0.4f + 0.2f * (s % 2));
            for (int s = 0; s < 16; s += 2) Machine(at + s * Step, root + 12 + (s == 14 ? 1 : 0), 0.3f, 1, 1900);
            foreach (int s in bar % 4 == 3 ? new[] { 2, 7, 10, 13, 14, 15 } : new[] { 2, 7, 10 }) Steel(at + s * Step, s == 7 ? 349 : 415, 0.17f, s < 8 ? 0.25f : 0.75f);
            if (bar % 2 == 1) Tone(at + 8 * Step, root + 48, Step * 3, 0.1f, 0.5f);
        }

        /// <summary>Bare walls.</summary>
        void Echo()
        {
            int[] taps = { 1031, 1399, 1753, 2137, 2689, 3181 };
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
                        damp[k] += (back - damp[k]) * 0.5f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.74f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.18f;
                    }
        }
    }
}
