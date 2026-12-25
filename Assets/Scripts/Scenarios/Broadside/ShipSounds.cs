using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Ships
{
    /// <summary>What a sea fight can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum ShipNoise
    {
        Shanty, Battle, // the music
        Waves, Wind, Rain, Pour, // loops
        Cannon1, Cannon2, Hit1, Hit2, Stone, Splash, Rip, Whistle, Crunch, Scoop, Throw, Step1, Step2, Step3, Wade1, Wade2, Hold, LetGo, Haul, Loaded,
        Creak1, Creak2, Creak3, Spoke, Thunder, Bell, Gull1, Gull2, Gasp, Groan, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class ShipSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ShipNoise.Count];
        static readonly Queue<KeyValuePair<ShipNoise, Samples>> made = new Queue<KeyValuePair<ShipNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ShipNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)ShipNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Broadside sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)ShipNoise.Count) return;
                Samples samples = null;
                try { samples = ShipSynth.Make((ShipNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ShipNoise, Samples>((ShipNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ShipNoise, Samples> one;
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
    public static class ShipSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Wood under strain: a stick that slips and catches, faster and slower.</summary>
        static Samples Creak(int seed, float seconds, float hz, float loud)
        {
            var hiss = new Hiss(seed);
            Filter a = new Filter(hz, 9), b = new Filter(hz * 2.31f, 7), c = new Filter(hz * 4.1f, 5);
            float p = 0, rate = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds, e = (float)Math.Pow(Math.Sin(Math.PI * k), 0.7);
                rate += (hiss.Next() - rate) * 0.002f;
                p += (16 + 34 * (float)Math.Sin(Math.PI * (k * 0.9f + 0.05f)) + rate * 260) / Synth.Rate;
                float click = Exp(-(p - (float)Math.Floor(p)) * 22) * (1 + 0.4f * hiss.Next());
                a.Run(click); b.Run(click); c.Run(click);
                return (a.Band + b.Band * 0.7f + c.Band * 0.4f) * e;
            });
        }

        public static Samples Make(ShipNoise noise)
        {
            var hiss = new Hiss(907 + (int)noise * 31);
            Filter a, b, c;
            float p = 0;
            int n = (int)noise;
            switch (noise)
            {
                case ShipNoise.Shanty: case ShipNoise.Battle: return new ShipMusic(noise == ShipNoise.Battle).Made;

                // ---- Loops
                case ShipNoise.Waves: // a slow wash against the side, and small slaps
                    a = new Filter(380, 0.7f); b = new Filter(1500, 0.8f);
                    return HeistSynth.Round(8f, 0.6f, t =>
                    {
                        float w = hiss.Next(), one = (float)Math.Pow(0.5 + 0.5 * Sin(t / 4f), 2), two = (float)Math.Pow(0.5 + 0.5 * Sin(t / 2.667f + 0.3f), 4);
                        a.Run(w); b.Run(w);
                        return a.Low * (0.5f + 0.9f * one) + b.Band * (0.08f + 0.35f * two);
                    });
                case ShipNoise.Wind: // in the rigging
                    a = new Filter(500, 3f); b = new Filter(1150, 7f);
                    return HeistSynth.Round(6f, 0.5f, t =>
                    {
                        float w = hiss.Next(), g = 0.5f + 0.3f * Sin(t / 6f) + 0.2f * Sin(t / 2f + 0.2f);
                        if (((int)(t * Synth.Rate) & 31) == 0) { a.Tune(380 + 260 * g, 2.4f); b.Tune(900 + 420 * g, 8f); }
                        a.Run(w); b.Run(w);
                        return a.Band * (0.4f + g) + b.Band * g * g * 0.5f;
                    });
                case ShipNoise.Rain:
                    a = new Filter(2600, 0.7f); b = new Filter(6200, 0.8f);
                    return HeistSynth.Round(3f, 0.5f, t => { float w = hiss.Next(), drop = hiss.Next(); a.Run(w + (drop > 0.996f ? 14f : 0f)); b.Run(w); return a.Band * 0.7f + b.High * 0.35f; });
                case ShipNoise.Pour: // the sea coming in
                    a = new Filter(620, 1.6f); b = new Filter(1900, 1.1f);
                    return HeistSynth.Round(3f, 0.6f, t =>
                    {
                        float w = hiss.Next(), g = 0.6f + 0.25f * Sin(3.67f * t) + 0.2f * Sin(5.33f * t + 0.4f) + 0.15f * Sin(9f * t);
                        if (((int)(t * Synth.Rate) & 31) == 0) a.Tune(480 + 260 * g, 2.2f);
                        a.Run(w); b.Run(w);
                        return a.Band * (0.5f + g) + b.Band * 0.4f;
                    });

                // ---- Guns
                case ShipNoise.Cannon1: case ShipNoise.Cannon2:
                {
                    a = new Filter(1400, 0.7f); b = new Filter(260, 0.8f); c = new Filter(90, 1.1f);
                    float low = noise == ShipNoise.Cannon1 ? 46 : 40;
                    return HeistSynth.One(2.8f, 1f, t =>
                    {
                        float w = hiss.Next();
                        if (((int)(t * Synth.Rate) & 63) == 0) a.Tune(300 + 5200 * Exp(-t * 16), 0.7f);
                        a.Run(w); b.Run(w); c.Run(w);
                        float body = Sin(low * t + 1.9f * (1 - Exp(-t * 20))) * Exp(-t * 5.5f) * 2.1f;
                        return Drive(a.Low * Exp(-t * 11) * 3.2f + body + b.Low * Exp(-t * 4.2f) * 1.5f) + c.Low * Exp(-t * 1.5f) * 1.3f * Clamp01(t * 6);
                    });
                }
                case ShipNoise.Whistle: // a ball going by
                    a = new Filter(1500, 9);
                    return HeistSynth.One(0.75f, 0.7f, t => { float k = t / 0.75f; a.Tune(1900 - 1250 * k, 7f); a.Run(hiss.Next()); return a.Band * (float)Math.Pow(Math.Sin(Math.PI * k), 3); });
                case ShipNoise.Haul: // small wheels over planks, and a dry block
                    a = new Filter(190, 1.2f); b = new Filter(1500, 7f);
                    return HeistSynth.One(0.72f, 0.7f, t =>
                    {
                        float w = hiss.Next(), k = Clamp01(t * 7) * Clamp01((0.7f - t) * 6);
                        a.Run(w); b.Run(w);
                        p += (300 + 140 * t + 30 * Sin(9 * t)) / Synth.Rate;
                        return (a.Low * 1.3f * (0.65f + 0.35f * Sin(19 * t)) + b.Band * 0.25f * Math.Max(0, Sin(13 * t)) + 0.05f * HeistSynth.Saw(p) * Clamp01(Sin(6.5f * t) * 2)) * k;
                    });
                case ShipNoise.Loaded: // the gun comes up against the ship's side
                    b = new Filter(900, 1.5f); c = new Filter(300, 1.2f);
                    return HeistSynth.One(0.4f, 0.85f, t => { float w = hiss.Next(); b.Run(w); c.Run(w); return Drive(Sin(84 * t) * Exp(-t * 20) * 2 + b.Band * Exp(-t * 45) * 1.5f + c.Band * Exp(-t * 18)); });

                // ---- What shots do
                case ShipNoise.Hit1: case ShipNoise.Hit2: // oak giving way
                    a = new Filter(noise == ShipNoise.Hit1 ? 1100 : 860, 2f); b = new Filter(240, 1.1f); c = new Filter(2900, 1.2f);
                    return HeistSynth.One(1.5f, 1f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w); c.Run(w);
                        foreach (float at in noise == ShipNoise.Hit1 ? new[] { 0f, 0.035f, 0.07f, 0.13f, 0.21f, 0.34f, 0.52f } : new[] { 0f, 0.02f, 0.085f, 0.15f, 0.27f, 0.41f })
                            if (t > at) v += (a.Band * 1.7f + c.Band) * Exp(-(t - at) * (70 - at * 40)) * (1 - at);
                        return Drive(v + b.Band * Exp(-t * 13) * 2.6f + Sin(62 * t - 16 * t * t) * Exp(-t * 9) * 1.9f);
                    });
                case ShipNoise.Stone:
                    a = new Filter(1700, 1.5f); b = new Filter(300, 1f);
                    return HeistSynth.One(1.2f, 0.9f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w * (hiss.Next() > 0.4f + t * 0.5f ? 1 : 0.1f)); b.Run(w);
                        return Drive(a.Band * (Exp(-t * 40) * 2.4f + Exp(-t * 4) * 0.5f) + b.Band * Exp(-t * 18) * 2.2f);
                    });
                case ShipNoise.Splash:
                    a = new Filter(700, 0.8f); b = new Filter(2800, 0.8f);
                    return HeistSynth.One(1.7f, 0.9f, t =>
                    {
                        float w = hiss.Next(), rise = Clamp01(t * 25);
                        a.Run(w); b.Run(w);
                        return a.Low * Exp(-t * 7) * 1.5f * rise + b.Band * (Exp(-t * 4) * 0.6f + 0.35f * Exp(-Math.Abs(t - 0.6f) * 6)) * rise + Sin(70 * t) * Exp(-t * 18);
                    });
                case ShipNoise.Rip:
                    a = new Filter(2300, 1.1f);
                    return HeistSynth.One(0.6f, 0.75f, t => { p += (70 + 130 * t) / Synth.Rate; a.Tune(1500 + 3400 * t, 1.1f); a.Run(hiss.Next()); return a.Band * (0.35f + 0.65f * (p % 1f)) * Clamp01(t * 60) * Clamp01((0.6f - t) * 6); });
                case ShipNoise.Crunch: // hull on something hard
                    a = new Filter(330, 1.4f); b = new Filter(1200, 3f);
                    return HeistSynth.One(2f, 1f, t =>
                    {
                        float w = hiss.Next();
                        p += (9 + 22 * Exp(-t * 2)) / Synth.Rate;
                        float grind = 0.35f + 0.65f * Exp(-(p % 1f) * 6);
                        a.Run(w); b.Run(w * grind);
                        return Drive(Sin(52 * t) * Exp(-t * 6) * 2 + a.Band * Exp(-t * 3) * 2 * grind + b.Band * Exp(-t * 2.4f) * 1.3f);
                    });

                // ---- The sailor
                case ShipNoise.Scoop:
                    a = new Filter(600, 2.6f); b = new Filter(1900, 1f);
                    return HeistSynth.One(0.5f, 0.75f, t => { a.Tune(380 + 900 * t, 3f); float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band * 1.5f + b.Band * 0.4f) * (float)Math.Sin(Math.PI * Clamp01(t * 2)) * (0.7f + 0.3f * Sin(19 * t)); });
                case ShipNoise.Throw:
                    a = new Filter(1300, 0.9f); b = new Filter(3600, 0.8f);
                    return HeistSynth.One(0.95f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); float k = Math.Max(0, t - 0.32f); return a.Band * Exp(-Math.Abs(t - 0.1f) * 14) * 0.8f + (t > 0.32f ? (a.Low * 0.7f + b.Band * 0.8f) * Exp(-k * 7) * Clamp01(k * 30) : 0); });
                case ShipNoise.Step1: case ShipNoise.Step2: case ShipNoise.Step3: // boots on planks
                    a = new Filter(260 + 55 * (n - (int)ShipNoise.Step1), 2.2f); b = new Filter(1400, 1.1f);
                    return HeistSynth.One(0.26f, 0.75f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((104 + 9 * (n - (int)ShipNoise.Step1)) * t) * Exp(-t * 32) * 1.2f + a.Band * Exp(-t * 30) * 1.5f + b.Band * Exp(-t * 95) * 0.6f; });
                case ShipNoise.Wade1: case ShipNoise.Wade2:
                    a = new Filter(noise == ShipNoise.Wade1 ? 640 : 820, 1.6f); b = new Filter(2300, 0.9f);
                    return HeistSynth.One(0.5f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band * 1.3f + b.Band * 0.5f) * Clamp01(t * 22) * Exp(-t * 8) * (0.75f + 0.25f * Sin(23 * t)); });
                case ShipNoise.Hold:
                    a = new Filter(520, 1.8f);
                    return HeistSynth.One(0.2f, 0.55f, t => { a.Run(hiss.Next()); return Sin(170 * t) * Exp(-t * 42) + a.Band * Exp(-t * 45); });
                case ShipNoise.LetGo:
                    a = new Filter(800, 1.4f);
                    return HeistSynth.One(0.16f, 0.4f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 40) + Sin(120 * t) * Exp(-t * 50) * 0.6f; });
                case ShipNoise.Gasp: // the wind knocked out of somebody
                    a = new Filter(620, 4f); b = new Filter(1250, 5f);
                    return HeistSynth.One(0.6f, 0.75f, t =>
                    {
                        p += 118 * (1 + 0.3f * Exp(-t * 12) - 0.5f * t) / Synth.Rate;
                        float v = Drive(HeistSynth.Saw(p) * 1.1f) * Exp(-t * 7) + hiss.Next() * 0.7f * Clamp01(t * 9) * Exp(-t * 5);
                        a.Run(v); b.Run(v);
                        return (a.Band * 1.3f + b.Band * 0.6f) * Clamp01(t * 50);
                    });

                // ---- The ship and the weather
                case ShipNoise.Creak1: return Creak(3, 1.6f, 310, 0.6f);
                case ShipNoise.Creak2: return Creak(11, 1.1f, 430, 0.55f);
                case ShipNoise.Creak3: return Creak(19, 2.2f, 240, 0.65f);
                case ShipNoise.Groan: return Creak(29, 4.5f, 132, 0.95f);
                case ShipNoise.Spoke:
                    a = new Filter(900, 5f);
                    return HeistSynth.One(0.09f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 70) + Sin(240 * t) * Exp(-t * 80); });
                case ShipNoise.Thunder:
                    a = new Filter(120, 0.8f); b = new Filter(600, 0.7f);
                    return HeistSynth.One(5.5f, 1f, t =>
                    {
                        float w = hiss.Next(), roll = 0.55f + 0.25f * Sin(1.7f * t + 0.6f * Sin(0.9f * t)) + 0.2f * Sin(4.3f * t);
                        a.Run(w); b.Run(w);
                        return Drive(a.Low * 5 * roll * Clamp01(t * 5) * Exp(-t * 0.75f) + b.Low * 2.4f * (Exp(-t * 9) + 0.5f * Exp(-Math.Abs(t - 0.35f) * 12)));
                    });
                case ShipNoise.Bell:
                    return HeistSynth.One(2.6f, 0.7f, t => (Sin(1046 * t) + 0.7f * Sin(2093 * t + 0.1f) + 0.5f * Sin(2512 * t) + 0.35f * Sin(3140 * t) + 0.5f * Sin(523 * t)) * Exp(-t * 2.1f) * Clamp01(t * 900));
                case ShipNoise.Gull1: case ShipNoise.Gull2:
                {
                    float hz = noise == ShipNoise.Gull1 ? 1150 : 1320, every = noise == ShipNoise.Gull1 ? 0.34f : 0.27f;
                    a = new Filter(2400, 2f);
                    return HeistSynth.One(1.4f, 0.5f, t =>
                    {
                        float k = t % every / every, e = (float)Math.Pow(Math.Sin(Math.PI * Clamp01(k * 1.15f)), 0.8);
                        p += hz * (0.82f + 0.5f * (float)Math.Sin(Math.PI * Math.Pow(k, 0.6))) / Synth.Rate;
                        a.Run(Drive(HeistSynth.Saw(p) * 1.4f));
                        return (a.Band + 0.3f * a.Low) * e * (1 - t / 1.7f);
                    });
                }
                case ShipNoise.Tick: return HeistSynth.One(0.1f, 0.5f, t => Sin(1244 * t) * Exp(-t * 55));
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music: eight bars of six-eight in D minor. Shanty is a squeezebox drone with a plucked tune over it; Battle puts drums,
    /// a stamping bass and a fiddle on top.
    /// </summary>
    sealed class ShipMusic
    {
        const int Rate = 32000, Step = 5760, Bar = Step * 6, Bars = 16, Length = Bar * Bars; // an eighth note is 0.18 s
        static readonly int[] Roots = { 38, 38, 36, 38, 38, 41, 33, 38 };
        static readonly bool[] Major = { false, false, true, false, false, true, true, false };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(77);
        public readonly Samples Made;

        public ShipMusic(bool battle)
        {
            for (int bar = 0; bar < Bars; bar++) if (battle) Fight(bar * Bar, bar, Roots[bar % 8]); else Calm(bar * Bar, bar, Roots[bar % 8], Major[bar % 8]);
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

        /// <summary>Two reeds a hair apart, as in a squeezebox.</summary>
        void Reed(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(hz * 5f, 0.8f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, e = Math.Min(1, i / 2600f) * Math.Min(1, (length - i) / 3200f);
                f.Run(Pulse(hz * t) + Pulse(hz * 1.006f * t + 0.3f));
                Put(at + i, f.Low * e * loud * (0.85f + 0.15f * Synth.Sin(0.9f * t)), pan, 0.4f);
            }
        }
        static float Pulse(float p) { p -= (float)Math.Floor(p); return p < 0.32f ? 0.68f : -0.32f; }

        /// <summary>A string, plucked: noise going round a short loop until it's dull.</summary>
        void String(int at, int note, float loud, float pan, float seconds = 1.1f)
        {
            int round = Math.Max(2, (int)(Rate / HeistSynth.Hz(note)));
            var loop = new float[round];
            float middle = 0;
            for (int i = 0; i < round; i++) middle += (loop[i] = noise.Next()) / round;
            for (int i = 0; i < round; i++) loop[i] -= middle; // or it hums at no pitch at all long after the note is gone
            for (int k = 0; k < 2; k++) for (int i = 0; i < round; i++) loop[i] = (loop[i] + loop[(i + 1) % round]) * 0.5f;
            int n = (int)(Rate * seconds);
            for (int i = 0; i < n; i++)
            {
                int k = i % round;
                float v = loop[k];
                loop[k] = (loop[k] + loop[(k + 1) % round]) * 0.4975f;
                Put(at + i, v * loud * Math.Min(1, (n - i) / 1500f), pan, 0.35f);
            }
        }

        void Fiddle(int at, int note, int length, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            Filter a = new Filter(1100, 1.6f, Rate), b = new Filter(2700, 2f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, e = Math.Min(1, i / 700f) * Math.Min(1, (length - i) / 900f);
                p += hz * (1 + 0.006f * Synth.Sin(5.6f * t) * Math.Min(1, t * 6)) / Rate;
                float v = HeistSynth.Saw(p) + noise.Next() * 0.12f;
                a.Run(v); b.Run(v);
                Put(at + i, (a.Low * 0.5f + a.Band * 0.6f + b.Band * 0.5f) * e * loud, pan, 0.45f);
            }
        }

        void Drum(int at, float hz, float loud, float pan)
        {
            var f = new Filter(hz * 7f, 0.9f, Rate);
            for (int i = 0; i < Rate / 2; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (Synth.Drive(Synth.Sin(hz * t + 1.4f * (1 - Exp(-t * 30))) * 1.8f) * Exp(-t * 9) + f.Band * Exp(-t * 60) * 0.8f) * loud, pan, 0.25f); }
        }

        void Stick(int at, float loud, float pan)
        {
            var f = new Filter(2300, 1.3f, Rate);
            for (int i = 0; i < Rate / 12; i++) { f.Run(noise.Next()); Put(at + i, f.Band * loud * Exp(-(float)i / Rate * 70), pan, 0.2f); }
        }

        void Bass(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(420, 1.2f, Rate);
            for (int i = 0; i < length; i++) { float t = (float)i / Rate; f.Run(HeistSynth.Saw(hz * t) * 0.7f + Synth.Sin(hz * t)); Put(at + i, f.Low * Math.Min(1, i / 200f) * Exp(-t * 5) * Math.Min(1, (length - i) / 500f) * loud, 0.5f, 0.1f); }
        }

        // The tune: a note (above D) for every eighth, -1 where the last one goes on.
        static readonly int[] Tune =
        {
            0, -1, 3, 7, -1, 5,  3, -1, 5, 3, 2, 0,  -2, -1, 2, 5, -1, 3,  2, -1, 0, 0, -1, -1,
            7, -1, 7, 10, -1, 8,  7, -1, 5, 3, -1, 5,  7, 5, 3, 2, -1, -1,  0, -1, -1, 0, -1, -1,
        };

        void Calm(int at, int bar, int root, bool major)
        {
            int third = major ? 4 : 3;
            Reed(at, root + 12, Bar, 0.13f, 0.38f);
            Reed(at, root + 19, Bar, 0.09f, 0.62f);
            Reed(at + 3 * Step, root + 12 + third, Bar - 3 * Step, 0.05f, 0.5f);
            String(at, root, 0.5f, 0.45f, 1.6f);
            String(at + 3 * Step, root + 7, 0.34f, 0.55f);
            if (bar >= 8) for (int s = 0; s < 6; s++) { int n = Tune[(bar - 8) * 6 + s]; if (n >= 0) String(at + s * Step, 62 + n, 0.42f, 0.35f + 0.05f * s, 1.3f); }
            else foreach (int s in new[] { 1, 2, 4, 5 }) String(at + s * Step, root + 12 + (s % 3 == 1 ? 7 : 12 + third), 0.2f, s < 3 ? 0.3f : 0.7f, 0.8f);
        }

        void Fight(int at, int bar, int root)
        {
            Drum(at, 58, 0.95f, 0.5f); Drum(at + 3 * Step, 74, 0.7f, 0.45f); Drum(at + 5 * Step, 74, 0.5f, 0.55f);
            if (bar % 2 == 1) Drum(at + 2 * Step, 92, 0.45f, 0.65f);
            if (bar % 4 == 3) { Drum(at + 4 * Step, 110, 0.5f, 0.35f); Drum(at + 4 * Step + Step / 2, 110, 0.4f, 0.6f); }
            for (int s = 0; s < 6; s++) Stick(at + s * Step, s % 3 == 0 ? 0.3f : 0.16f, 0.7f);
            foreach (int s in new[] { 0, 2, 3, 5 }) Bass(at + s * Step, root - 12 + (s == 5 ? 7 : 0), (int)(Step * 0.95f), s % 3 == 0 ? 0.6f : 0.4f);
            for (int s = 0; s < 6; s++)
            {
                int n = Tune[bar % 8 * 6 + s];
                if (n < 0) continue;
                int long_ = 1;
                while (s + long_ < 6 && Tune[bar % 8 * 6 + s + long_] < 0) long_++;
                Fiddle(at + s * Step, 62 + n + (bar >= 8 ? 12 : 0), (int)(Step * (long_ - 0.08f)), bar >= 8 ? 0.2f : 0.24f, 0.36f);
                if (bar >= 8) Fiddle(at + s * Step, 62 + n, (int)(Step * (long_ - 0.08f)), 0.14f, 0.64f);
            }
        }

        /// <summary>A wooden room: a few echoes that go round and get duller.</summary>
        void Echo()
        {
            int[] late = { 1423, 1877, 2351, 2903 };
            foreach (int d in late)
                for (int c = 0; c < 2; c++)
                {
                    var line = new float[d];
                    float dull = 0;
                    // Twice round, so that the end of the loop is heard in its start.
                    for (int turn = 0, k = 0; turn < 2; turn++)
                        for (int i = 0; i < Length; i++, k = (k + 1) % d)
                        {
                            float v = line[k];
                            dull += (v - dull) * 0.45f;
                            line[k] = room[i * 2 + c] + dull * 0.62f;
                            if (turn == 1) mix[i * 2 + (d % 2 == 0 ? c : 1 - c)] += v * 0.16f;
                        }
                }
        }
    }
}
