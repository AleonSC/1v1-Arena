using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Fall
{
    /// <summary>What the pit can sound like. The two of the music run side by side; the second comes in as it gets faster.</summary>
    public enum FallNoise
    {
        Drive, Panic, // the music
        Shaft, Rumble, Groan, // loops
        Step1, Step2, Step3, Land, Jump, Climb, Kick, Dash, Shove, Whiff, Oof1, Oof2,
        Thud1, Thud2, Thud3, Clack, Clunk, Filled, Burst, Level, Crack1, Crack2, Break, Cave,
        Chime, Take, Squash, Siren, Whoosh, Close, Crush, Win, Ready,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class FallSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)FallNoise.Count];
        static readonly Queue<KeyValuePair<FallNoise, Samples>> made = new Queue<KeyValuePair<FallNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(FallNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)FallNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Blockfall sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)FallNoise.Count) return;
                Samples samples = null;
                try { samples = FallSynth.Make((FallNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<FallNoise, Samples>((FallNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<FallNoise, Samples> one;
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
    public static class FallSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>A few tonnes of steel and concrete arriving: a deep drop, a slap, and the frame ringing on.</summary>
        static Samples Thud(float seconds, float hz, float ring, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(1500, 0.9f), b = new Filter(190, 0.8f), c = new Filter(4200, 1.2f);
            float[] over = { 1f, 1.59f, 2.14f, 2.93f, 4.11f };
            float e = 0;
            return HeistSynth.One(seconds, 1f, t =>
            {
                float w = hiss.Next(), v = 0;
                for (int i = 0; i < over.Length; i++) v += Sin(ring * over[i] * t + i * 0.31f) * Exp(-t * (5 + i * 3)) / (1 + i * 0.6f);
                if (hiss.Next() > 1 - 0.012f * Exp(-t * 4)) e = 1;
                e *= 0.995f;
                a.Run(w); b.Run(w); c.Run(w * e);
                return Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 22))) * Exp(-t * 6.5f) * 1.9f + a.Band * Exp(-t * 30) * 1.7f + b.Low * Exp(-t * 7) * 1.8f + v * 0.20f + c.Band * 0.35f) * Clamp01((seconds - t) * 6);
            });
        }

        /// <summary>Concrete giving: a snap, then grit.</summary>
        static Samples Snap(float seconds, float loud, float hz, float grit, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(2400, 1f), b = new Filter(hz * 3, 0.9f), c = new Filter(5200, 1.3f);
            float e = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float w = hiss.Next();
                if (hiss.Next() > 1 - 0.010f * grit * (1 - t / seconds)) e = 0.4f + 0.6f * Math.Abs(hiss.Next());
                e *= 0.990f;
                a.Run(w); b.Run(w); c.Run(w * e);
                return Drive(a.Band * Exp(-t * 60) * 2.2f + Sin(hz * t) * Exp(-t * 28) * 1.1f + b.Low * Exp(-t * 16) * 1.4f + c.Band * 0.8f * grit) * Clamp01((seconds - t) * 8);
            });
        }

        /// <summary>Somebody who has the wind knocked out of them.</summary>
        static Samples Voice(float seconds, float loud, float from, float to, float vowel, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(vowel, 5), b = new Filter(vowel * 1.9f, 6), c = new Filter(2600, 3);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds;
                p += (from + (to - from) * k) / Synth.Rate;
                float v = HeistSynth.Saw(p) * 0.8f + hiss.Next() * (0.35f + 0.5f * k);
                a.Run(v); b.Run(v); c.Run(v);
                return (a.Band * 1.2f + b.Band * 0.7f + c.Band * 0.2f) * Clamp01(t * 40) * (float)Math.Pow(1 - k, 1.3);
            });
        }

        /// <summary>Air moved aside: `from` to `to` is how high it hisses.</summary>
        static Samples Swish(float seconds, float loud, float from, float to, float low, int seed)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(from, 1.3f), b = new Filter(130, 0.9f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds, e = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.6)), 1.5), w = hiss.Next();
                a.Tune(from + (to - from) * k, 1.3f);
                a.Run(w); b.Run(w);
                return (a.Band + b.Low * low) * e;
            });
        }

        /// <summary>Struck glass or bells, one note after the other.</summary>
        static Samples Notes(int[] tune, float gap, float tail, float loud, float edge)
        {
            float seconds = tune.Length * gap + tail;
            var a = new Filter(4200, 0.8f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float v = 0;
                for (int i = 0; i < tune.Length; i++)
                {
                    float k = t - i * gap, hz = HeistSynth.Hz(tune[i]);
                    if (k <= 0) continue;
                    v += (Sin(hz * k + edge * Sin(hz * 3.01f * k) * Exp(-k * 8)) * Exp(-k * (i == tune.Length - 1 ? 3f : 6.5f)) + Sin(hz * 2f * k) * Exp(-k * 9) * 0.3f) * Clamp01(k * 500);
                }
                a.Run(v);
                return Drive(a.Low * 0.6f) * Clamp01((seconds - t) * 4);
            });
        }

        public static Samples Make(FallNoise noise)
        {
            int n = (int)noise;
            var hiss = new Hiss(2203 + n * 37);
            Filter a, b;
            float p = 0, q = 0;
            switch (noise)
            {
                case FallNoise.Drive: case FallNoise.Panic: return new FallMusic(noise == FallNoise.Panic).Made;

                // ---- Loops
                case FallNoise.Shaft: // wind over the mouth of it, and a transformer somewhere
                    a = new Filter(170, 1.4f); b = new Filter(620, 2.4f);
                    return HeistSynth.Round(8f, 0.5f, t => { float w = hiss.Next(), g = 0.6f + 0.3f * Sin(t / 8f) + 0.2f * Sin(t * 0.375f + 0.3f); a.Run(w); b.Run(w); return a.Band * g + b.Band * 0.10f * g * g + (Sin(50 * t) + Sin(100 * t) * 0.5f + Sin(150 * t) * 0.25f) * 0.035f; });
                case FallNoise.Rumble: // pieces that no longer stop on their way down
                    a = new Filter(90, 0.9f); b = new Filter(480, 1.2f);
                    return HeistSynth.Round(3f, 0.8f, t =>
                    {
                        float w = hiss.Next();
                        p += (hiss.Next() - p) * 0.004f;
                        a.Run(w); b.Run(w);
                        return Drive(a.Low * 2.2f + b.Band * (0.35f + p * 4) + Sin(37 * t) * 0.25f + Sin(41 * t) * 0.2f);
                    });
                case FallNoise.Groan: // a roof that has had enough
                    a = new Filter(420, 4); b = new Filter(1100, 5);
                    return HeistSynth.Round(4f, 0.7f, t =>
                    {
                        p += (46 + 9 * Sin(t * 0.75f) + 5 * Sin(t * 2.25f + 0.2f)) / Synth.Rate;
                        if (hiss.Next() > 0.9992f) q = 1;
                        q *= 0.994f;
                        float v = HeistSynth.Saw(p) * (0.6f + 0.4f * Sin(t * 5.25f)) + hiss.Next() * q;
                        a.Run(v); b.Run(v);
                        return a.Band + b.Band * 0.5f;
                    });

                // ---- The runners
                case FallNoise.Step1: case FallNoise.Step2: case FallNoise.Step3:
                {
                    float up = 1 + 0.11f * (n - (int)FallNoise.Step1);
                    a = new Filter(2100 * up, 1.2f); b = new Filter(380 * up, 1f);
                    return HeistSynth.One(0.16f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(118 * up * t) * Exp(-t * 48) + b.Band * Exp(-t * 40) * 1.1f + a.Band * Exp(-t * 75) * 0.6f; });
                }
                case FallNoise.Land: a = new Filter(900, 0.9f); return HeistSynth.One(0.34f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin(72 * t + 0.6f * (1 - Exp(-t * 40))) * Exp(-t * 18) * 1.5f + a.Low * Exp(-t * 26) * 1.2f); });
                case FallNoise.Jump: return Swish(0.20f, 0.5f, 700, 1700, 0.2f, 21);
                case FallNoise.Climb: // hands on an edge, cloth, a boot
                    a = new Filter(1600, 1f); b = new Filter(3400, 1.2f);
                    return HeistSynth.One(0.36f, 0.7f, t => { float w = hiss.Next(), late = t - 0.17f; a.Run(w); b.Run(w); return Sin(150 * t) * Exp(-t * 45) + a.Band * Exp(-t * 34) + b.Band * 0.5f * (float)Math.Sin(Math.PI * t / 0.36f) * (0.5f + 0.5f * Sin(23 * t)) + (late > 0 ? (Sin(105 * late) + a.Band) * Exp(-late * 40) * 0.8f : 0); });
                case FallNoise.Kick: a = new Filter(1300, 1f); return HeistSynth.One(0.24f, 0.8f, t => { a.Run(hiss.Next()); return Drive(Sin(96 * t) * Exp(-t * 28) * 1.5f + a.Band * Exp(-t * 45) * 1.8f); });
                case FallNoise.Dash: return Swish(0.42f, 0.8f, 2600, 500, 1.4f, 22);
                case FallNoise.Shove: a = new Filter(1100, 0.9f); b = new Filter(2600, 1.3f); return HeistSynth.One(0.34f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(88 * t + 0.8f * (1 - Exp(-t * 34))) * Exp(-t * 17) * 1.8f + a.Band * Exp(-t * 34) * 1.6f + b.Band * Exp(-Math.Abs(t - 0.05f) * 40) * 0.8f); });
                case FallNoise.Whiff: return Swish(0.22f, 0.6f, 600, 1500, 0.2f, 23);
                case FallNoise.Oof1: return Voice(0.30f, 0.7f, 182, 108, 560, 24);
                case FallNoise.Oof2: return Voice(0.34f, 0.7f, 156, 92, 640, 25);

                // ---- The blocks
                case FallNoise.Thud1: return Thud(1.3f, 44, 148, 31);
                case FallNoise.Thud2: return Thud(1.2f, 50, 171, 32);
                case FallNoise.Thud3: return Thud(1.4f, 40, 133, 33);
                case FallNoise.Clack: return Thud(0.6f, 66, 236, 34);
                case FallNoise.Clunk: // everything goes down one: a ratchet the size of a house
                    a = new Filter(780, 1.5f); b = new Filter(2300, 2f);
                    return HeistSynth.One(0.5f, 0.8f, t =>
                    {
                        float w = hiss.Next(), k = t - 0.07f;
                        a.Run(w); b.Run(w);
                        return Drive(b.Band * Exp(-t * 90) * 0.9f + (k > 0 ? Sin(58 * k) * Exp(-k * 15) * 1.3f + a.Band * Exp(-k * 32) * 1.1f + (Sin(214 * k) + Sin(339 * k) * 0.6f) * Exp(-k * 14) * 0.22f : 0));
                    });
                case FallNoise.Filled: // a row lights up
                    return HeistSynth.One(0.8f, 0.6f, t => { p += (220 + 660 * t * t) / Synth.Rate; return Drive((HeistSynth.Saw(p) * 0.4f + Sin(p * 2) * 0.5f + Sin(p * 3) * 0.3f) * (0.55f + 0.45f * Sin(26 * t))) * Clamp01(t * 20) * Clamp01((0.8f - t) * 16); });
                case FallNoise.Burst: // and goes
                    a = new Filter(2400, 0.8f); b = new Filter(120, 0.8f);
                    return HeistSynth.One(1.5f, 1f, t => { float w = hiss.Next(); if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(300 + 4200 * Exp(-t * 5), 0.8f); a.Run(w); b.Run(w); return Drive(a.Low * Exp(-t * 4.5f) * 1.8f + b.Low * Exp(-t * 4) * 2.6f + Sin(62 * t + 2.2f * (1 - Exp(-t * 12))) * Exp(-t * 5) * 1.5f + (Sin(880 * t) + Sin(1320 * t) * 0.7f + Sin(1760 * t) * 0.5f) * Exp(-t * 6) * 0.16f); });
                case FallNoise.Level: // a horn, up the shaft
                    a = new Filter(700, 1.2f);
                    return HeistSynth.One(1.5f, 0.8f, t =>
                    {
                        float e = Clamp01(t * 14) * Clamp01((1.5f - t) * 2.2f), hz = t < 0.42f ? 146.8f : 220f;
                        p += hz / Synth.Rate; q += hz * 1.006f / Synth.Rate;
                        a.Tune(500 + 1500 * e, 1.2f);
                        a.Run(HeistSynth.Saw(p) + HeistSynth.Saw(q) + HeistSynth.Saw(p * 0.5f) * 0.8f);
                        return Drive(a.Low * 0.6f) * e * (t > 0.38f && t < 0.45f ? 0.3f : 1f);
                    });
                case FallNoise.Crack1: return Snap(0.45f, 0.9f, 124, 0.8f, 41);
                case FallNoise.Crack2: return Snap(0.5f, 0.95f, 108, 1f, 42);
                case FallNoise.Break: return Snap(1.3f, 1f, 62, 2.2f, 43);
                case FallNoise.Cave: return Snap(1.1f, 1f, 52, 1.8f, 44);

                // ---- The gold block, and what it does
                case FallNoise.Chime: return Notes(new[] { 81, 88, 93 }, 0.09f, 1.1f, 0.7f, 0.8f);
                case FallNoise.Take: return Notes(new[] { 74, 78, 81, 86, 90 }, 0.055f, 0.9f, 0.8f, 0.6f);
                case FallNoise.Squash: return Notes(new[] { 81, 75, 69 }, 0.10f, 0.6f, 0.6f, 1.8f);
                case FallNoise.Ready: return Notes(new[] { 86 }, 0.05f, 0.35f, 0.5f, 0.4f);
                case FallNoise.Siren:
                    a = new Filter(1900, 1.4f);
                    return HeistSynth.One(0.9f, 0.7f, t => { p += (t % 0.3f < 0.15f ? 932f : 698f) / Synth.Rate; a.Run(HeistSynth.Saw(p) + (Sin(p) > 0 ? 0.6f : -0.6f)); return a.Low * 0.6f * Clamp01(t * 60) * Clamp01((0.9f - t) * 8); });
                case FallNoise.Whoosh: // something big, coming fast
                    a = new Filter(300, 1f); b = new Filter(90, 0.9f);
                    return HeistSynth.One(1.0f, 1f, t => { float w = hiss.Next(), e = (float)Math.Pow(t, 1.6) * Clamp01((1.0f - t) * 12); if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(1700 - 1200 * t, 1f); a.Run(w); b.Run(w); return Drive(a.Band * e * 1.8f + b.Low * e * 3f + Sin(150 * t - 40 * t * t) * e * 0.5f); });
                case FallNoise.Close: // it went right past an ear
                    a = new Filter(900, 1.2f); b = new Filter(70, 0.8f);
                    return HeistSynth.One(0.7f, 0.95f, t => { float w = hiss.Next(), e = Exp(-(t - 0.08f) * (t - 0.08f) * 160); a.Run(w); b.Run(w); return Drive(a.Band * e * 2f + b.Low * Exp(-t * 5) * 3f + Sin(3100 * t) * 0.05f * Exp(-t * 4)); });
                case FallNoise.Crush:
                    a = new Filter(260, 0.8f); b = new Filter(1800, 1f);
                    return HeistSynth.One(1.9f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Sin(34 * t + 2.4f * (1 - Exp(-t * 14))) * Exp(-t * 3.2f) * 2.2f + a.Low * Exp(-t * 5) * 2.4f + b.Band * Exp(-t * 26) * 2f) * Clamp01((1.9f - t) * 3); });
                default: return Notes(new[] { 62, 69, 74, 77, 81, 86 }, 0.10f, 1.4f, 0.9f, 1.1f); // Win
            }
        }
    }

    /// <summary>
    /// A machine that won't stop, in D minor: a pulsing bass, plucked arpeggios and a kick on every beat. The second layer puts a
    /// tune, a snare and a bell ostinato on top. FallAudio plays both faster as the level goes up.
    /// </summary>
    sealed class FallMusic
    {
        const int Rate = 32000, Step = 3692, Bar = Step * 16, Bars = 16, Length = Bar * Bars; // sixteenths at 130 a minute
        // Two rounds of eight bars; the second goes somewhere else and comes home on the dominant.
        static readonly int[] Roots = { 38, 38, 34, 36, 38, 38, 43, 45, 34, 34, 41, 36, 43, 43, 45, 45 };
        static readonly int[] Thirds = { 3, 3, 4, 4, 3, 3, 3, 4, 4, 4, 4, 4, 3, 3, 4, 4 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public FallMusic(bool panic)
        {
            for (int bar = 0; bar < Bars; bar++) if (panic) Top(bar * Bar, bar); else Bottom(bar * Bar, bar);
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

        /// <summary>The shaft answers, a dotted eighth later and again, from the other side.</summary>
        void Echo()
        {
            foreach (var one in new[] { (Step * 3, 0.42f), (Step * 6, 0.22f), (Step * 9, 0.11f), (2711, 0.24f), (4507, 0.18f) })
                for (int i = 0; i < Length; i++)
                {
                    int to = (i + one.Item1) % Length * 2;
                    mix[to] += room[i * 2 + 1] * one.Item2; mix[to + 1] += room[i * 2] * one.Item2;
                }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Drive(Synth.Sin(47 * t + 1.5f * (1 - Exp(-t * 40))) * 2.2f) * Exp(-t * 13) + noise.Next() * Exp(-t * 400) * 0.4f) * loud, 0.5f, 0.02f); }
        }

        void Snare(int at, float loud)
        {
            var f = new Filter(1900, 0.8f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 20) * 1.5f + f.High * Exp(-t * 32) * 0.5f + Synth.Sin(186 * t) * Exp(-t * 30) * 0.8f) * loud, 0.5f, 0.25f); }
        }

        void Hat(int at, float loud, float pan, float open = 90)
        {
            var f = new Filter(8200, 1f, Rate);
            for (int i = 0; i < Rate / 10; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * Exp(-t * open) * loud, pan, 0.05f); }
        }

        /// <summary>A bass that opens a little on every beat.</summary>
        void Bass(int at, int note, float loud, float bright)
        {
            float hz = HeistSynth.Hz(note);
            int n = Step * 9 / 10;
            var f = new Filter(hz * 4, 1.8f, Rate);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(hz * (2f + bright * Exp(-t * 14)), 1.8f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.7f + HeistSynth.Saw(hz * 1.005f * t + 0.3f) * 0.5f + Synth.Sin(hz * t) * 0.8f);
                Put(at + i, Synth.Drive(f.Low) * Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 260f) * loud, 0.5f, 0.02f);
            }
        }

        void Pluck(int at, int note, float loud, float pan, float ring = 9)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 5, 1.4f, Rate);
            int n = (int)(Rate * 4.5f / ring);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if ((i & 31) == 0) f.Tune(Math.Min(9000, hz * (1.4f + 6 * Exp(-t * 20))), 1.4f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.6f + (Synth.Sin(hz * t) > 0 ? 0.35f : -0.35f));
                Put(at + i, f.Low * Exp(-t * ring) * Math.Min(1, i / 40f) * Math.Min(1, (n - i) / 200f) * loud, pan, 0.4f);
            }
        }

        /// <summary>Three slow voices far back in the shaft.</summary>
        void Pad(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(900, 0.8f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length;
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.007f * t + 0.4f) + HeistSynth.Saw(hz * 0.994f * t + 0.7f));
                Put(at + i, f.Low * Math.Min(1, k * 5) * Math.Min(1, (1 - k) * 8) * loud, pan, 0.4f);
            }
        }

        /// <summary>The tune: two saws an octave apart, sliding a little into every note.</summary>
        void Lead(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            var f = new Filter(2200, 1.1f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate;
                p += hz * (1 - 0.06f * Exp(-t * 45) + 0.006f * Synth.Sin(5.6f * t) * Math.Min(1, t * 4)) / Rate;
                f.Run(HeistSynth.Saw(p) * 0.6f + HeistSynth.Saw(p * 1.004f + 0.2f) * 0.5f + HeistSynth.Saw(p * 0.5f) * 0.35f);
                Put(at + i, f.Low * Math.Min(1, i / 200f) * Math.Min(1, (length - i) / 900f) * loud, 0.52f, 0.45f);
            }
        }

        void Bell(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t + 0.7f * Synth.Sin(hz * 3.5f * t) * Exp(-t * 14)) * Exp(-t * 12)) * Math.Min(1, i / 30f) * loud, pan, 0.4f); }
        }

        void Bottom(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            for (int s = 0; s < 16; s += 4) Kick(at + s * Step, s == 0 ? 0.95f : 0.8f);
            for (int s = 0; s < 16; s++)
            {
                if (s % 4 != 0) Bass(at + s * Step, root + (s % 4 == 3 ? 12 : 0), s % 4 == 2 ? 0.42f : 0.32f, s % 4 == 2 ? 9 : 5);
                if (s % 4 == 2) Hat(at + s * Step, 0.22f, 0.6f, 60); else if (s % 2 == 1) Hat(at + s * Step, 0.07f, 0.4f);
            }
            // Broken chords in threes against the fours.
            int[] chord = { 0, 7, 12, 12 + third, 7, 12 };
            for (int s = 0; s < 16; s++) if (s % 3 != 1 || bar % 4 == 3) Pluck(at + s * Step, root + 24 + chord[(bar * 16 + s) % 6], 0.15f, 0.28f + 0.44f * (s % 2));
            if (bar % 2 == 0) { int two = Roots[bar + 1] == root ? 2 : 1; for (int i = 0; i < 3; i++) Pad(at, root + 24 + new[] { 0, third, 7 }[i], Bar * two, 0.045f, 0.3f + 0.2f * i); }
            else if (Roots[bar - 1] != root) for (int i = 0; i < 3; i++) Pad(at, root + 24 + new[] { 0, third, 7 }[i], Bar, 0.045f, 0.3f + 0.2f * i);
        }

        // Where it starts (in sixteenths), how long, how far above D. One line for every two bars.
        static readonly int[][] Tune =
        {
            new[] { 0, 6, 12, 6, 2, 10, 8, 4, 12, 12, 6, 15, 20, 8, 14, 28, 4, 12 }, new[] { 0, 10, 10, 10, 2, 8, 12, 4, 7, 16, 10, 12, 28, 4, 10 },
            new[] { 0, 6, 12, 6, 2, 10, 8, 4, 12, 12, 6, 19, 20, 8, 17, 28, 4, 15 }, new[] { 0, 10, 14, 10, 6, 10, 16, 12, 13, 28, 4, 9 },
            new[] { 0, 8, 8, 8, 4, 10, 12, 4, 12, 16, 12, 15, 28, 4, 14 }, new[] { 0, 8, 12, 8, 4, 10, 12, 4, 8, 16, 14, 10, 30, 2, 12 },
            new[] { 0, 6, 17, 6, 6, 15, 12, 4, 14, 16, 8, 17, 24, 8, 14 }, new[] { 0, 12, 19, 12, 4, 18, 16, 8, 19, 24, 8, 21 },
        };

        void Top(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            Snare(at + 4 * Step, 0.55f); Snare(at + 12 * Step, 0.6f);
            if (bar % 4 == 3) { Snare(at + 14 * Step, 0.35f); Snare(at + 15 * Step, 0.45f); }
            for (int s = 0; s < 16; s++) Hat(at + s * Step, s % 4 == 0 ? 0.13f : 0.07f, 0.7f - 0.3f * (s % 2));
            int[] peal = { 12, 7, third + 12, 7, 19, 7, third + 12, 12 };
            for (int s = 0; s < 16; s += 2) Bell(at + s * Step, root + 36 + peal[s / 2], 0.10f, 0.25f + 0.5f * (s / 2 % 2));
            if (bar % 2 == 0) { var line = Tune[bar / 2]; for (int i = 0; i < line.Length; i += 3) Lead(at + line[i] * Step, 62 + line[i + 2], line[i + 1] * Step - Step / 4, 0.20f); }
            if (bar == 15) // a run up, back to the start
                for (int s = 8; s < 16; s++) Pluck(at + s * Step, 69 + new[] { 0, 1, 4, 5, 7, 8, 10, 12 }[s - 8], 0.16f, 0.5f, 12);
        }
    }
}
