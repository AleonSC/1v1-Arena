using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Moon
{
    /// <summary>What a night in the village can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum MoonNoise
    {
        Koto, Taiko, // the music
        Night, Stream, Fuse, // loops
        Earth1, Earth2, Earth3, Wood1, Wood2, Wood3, Tile1, Tile2, Tile3, Stone1, Stone2, Straw1, Straw2, Wade1, Wade2,
        Leap, Land, Splash, Dash, Slide, Cloth, Grab, Kick,
        Blade1, Blade2, Blade3, BladeBig, Staff1, Staff2, StaffSpin, Cut1, Cut2, CutBig, Thud1, Thud2, Steel1, Steel2, Knock1, Knock2, Parry, Broken, Catch, Draw,
        Throw, Stuck, Puff, Jingle, Scatter, Bang1, Bang2, Hook, Poof, Tick,
        Blink, BlinkIn, Smoke, ShadowIn, ShadowOut, LampOn, LampOff, Door, Rip, Burst, Kill, Gasp, Grunt1, Grunt2,
        Clap, Drum, Bell, Gong, Card, Heart,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class MoonSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)MoonNoise.Count];
        static readonly Queue<KeyValuePair<MoonNoise, Samples>> made = new Queue<KeyValuePair<MoonNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(MoonNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)MoonNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Moonshadow sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)MoonNoise.Count) return;
                Samples samples = null;
                try { samples = MoonSynth.Make((MoonNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<MoonNoise, Samples>((MoonNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<MoonNoise, Samples> one;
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
    public static class MoonSynth
    {
        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>A foot: how low its thump is and how much of it there is, then what it lands on.</summary>
        static Samples Step(Hiss hiss, float thump, float body, float hz, float q, float decay, float grit, float gritDecay, float loud = 0.7f)
        {
            Filter a = new Filter(hz, q), b = new Filter(3600, 0.8f);
            return HeistSynth.One(0.24f, loud, t =>
            {
                float w = hiss.Next();
                a.Run(w); b.Run(w * (hiss.Next() > 0.2f ? 1f : 0.2f));
                return Sin(thump * t) * Exp(-t * 38) * body + a.Band * Exp(-t * decay) * 1.6f * Clamp01(t * 600) + b.Band * Exp(-t * gritDecay) * grit * Clamp01(t * 220);
            });
        }

        /// <summary>Something cut through the air: noise that rises and falls again.</summary>
        static Samples Air(Hiss hiss, float seconds, float from, float to, float q, float sharp, float loud)
        {
            Filter a = new Filter(from, q), b = new Filter(from * 2.2f, q * 1.4f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float k = t / seconds, e = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(k, 0.62)), sharp);
                if (((int)(t * Synth.Rate) & 15) == 0) { float hz = from + (to - from) * (float)Math.Sin(Math.PI * Math.Pow(k, 0.7)); a.Tune(hz, q); b.Tune(Math.Min(hz * 2.3f, 15000), q * 1.4f); }
                float w = hiss.Next();
                a.Run(w); b.Run(w);
                return (a.Band + 0.45f * b.Band) * e;
            });
        }

        /// <summary>Struck steel: tones that don't belong together, the high ones dying first.</summary>
        static float Ring(float t, float hz, float decay)
        {
            float v = 0;
            v += Sin(hz * t) * Exp(-t * decay);
            v += 0.8f * Sin(hz * 1.483f * t + 0.1f) * Exp(-t * decay * 1.35f);
            v += 0.65f * Sin(hz * 2.117f * t + 0.3f) * Exp(-t * decay * 1.8f);
            v += 0.5f * Sin(hz * 2.94f * t) * Exp(-t * decay * 2.6f);
            v += 0.35f * Sin(hz * 4.07f * t + 0.2f) * Exp(-t * decay * 3.6f);
            return v;
        }

        static Samples Steel(Hiss hiss, float seconds, float hz, float decay, float bite, float loud)
        {
            var a = new Filter(5200, 0.9f);
            return HeistSynth.One(seconds, loud, t => { a.Run(hiss.Next()); return Drive((Ring(t, hz, decay) + 0.6f * Ring(t, hz * 1.037f, decay * 1.2f)) * 0.5f + a.Band * Exp(-t * 90) * bite) * Clamp01(t * 3000); });
        }

        static Samples Cut(Hiss hiss, float hz, float seconds, float loud)
        {
            Filter a = new Filter(hz, 1.4f), b = new Filter(2600, 1.1f);
            return HeistSynth.One(seconds, loud, t =>
            {
                float w = hiss.Next();
                a.Run(w); b.Run(w);
                return Drive(Sin(88 * t - 60 * t * t) * Exp(-t * 26) * 1.6f + a.Band * Exp(-t * 24) * 2f + b.Band * (Exp(-t * 60) + 0.5f * Exp(-Math.Abs(t - 0.05f) * 60)) * 1.3f);
            });
        }

        /// <summary>A voice, short: a rough tone through two hollows.</summary>
        static Samples Voice(Hiss hiss, float hz, float fall, float seconds, float one, float two, float breath, float loud)
        {
            Filter a = new Filter(one, 4f), b = new Filter(two, 5f);
            float p = 0;
            return HeistSynth.One(seconds, loud, t =>
            {
                p += hz * (1 + 0.25f * Exp(-t * 16) - fall * t) / Synth.Rate;
                float v = Drive(HeistSynth.Saw(p) * 1.2f) * Exp(-t * 9) + hiss.Next() * breath * Clamp01(t * 10) * Exp(-t * 7);
                a.Run(v); b.Run(v);
                return (a.Band * 1.3f + b.Band * 0.6f) * Clamp01(t * 60);
            });
        }

        public static Samples Make(MoonNoise noise)
        {
            var hiss = new Hiss(431 + (int)noise * 37);
            Filter a, b, c;
            float p = 0;
            int n = (int)noise;
            switch (noise)
            {
                case MoonNoise.Koto: case MoonNoise.Taiko: return new MoonMusic(noise == MoonNoise.Taiko).Made;

                // ---- What goes on all night
                case MoonNoise.Night: // crickets near and far, a frog, and wind in the bamboo
                    a = new Filter(520, 0.8f); b = new Filter(3300, 0.8f);
                    return HeistSynth.Round(8f, 0.5f, t =>
                    {
                        float w = hiss.Next(), gust = 0.45f + 0.35f * Sin(t / 8f) + 0.2f * Sin(t / 2.667f + 0.3f);
                        a.Run(w); b.Run(w);
                        float v = a.Low * 0.55f * gust + b.Band * 0.12f * gust * gust;
                        for (int i = 0; i < 4; i++)
                        {
                            // Four of them, each with its own pitch and its own beat
                            float every = i == 0 ? 0.8f : i == 1 ? 1f : i == 2 ? 0.5714f : 1.3333f, k = (t + i * 0.23f) % every, hz = 3900 + 370 * i;
                            float chirp = k < 0.26f ? (float)Math.Pow(Math.Max(0, Sin((i == 2 ? 26 : 34) * k)), 2) * (float)Math.Sin(Math.PI * k / 0.26f) : 0;
                            v += Sin(hz * t + 0.3f * Sin(60 * t)) * chirp * (0.10f - 0.018f * i);
                        }
                        float frog = (t + 2.2f) % 4f;
                        if (frog < 0.5f) v += Sin(310 * frog + 1.6f * Sin(52 * frog)) * (float)Math.Sin(Math.PI * frog / 0.5f) * 0.05f;
                        return v;
                    });
                case MoonNoise.Stream:
                    a = new Filter(700, 1.2f); b = new Filter(2100, 1.4f); c = new Filter(1100, 9f);
                    return HeistSynth.Round(4f, 0.5f, t =>
                    {
                        float w = hiss.Next(), g = 0.6f + 0.2f * Sin(2.75f * t) + 0.2f * Sin(4.25f * t + 0.4f) + 0.12f * Sin(7.5f * t);
                        if (((int)(t * Synth.Rate) & 63) == 0) { a.Tune(560 + 320 * g, 1.8f); c.Tune(800 + 700 * (0.5f + 0.5f * Sin(5.5f * t + 0.8f * Sin(3.25f * t))), 12f); }
                        a.Run(w); b.Run(w); c.Run(w);
                        return a.Band * (0.4f + 0.7f * g) + b.Band * 0.3f + c.Band * 0.35f * g;
                    });
                case MoonNoise.Fuse:
                    a = new Filter(6200, 1.2f);
                    return HeistSynth.Round(1f, 0.5f, t => { a.Run(hiss.Next() * (hiss.Next() > 0.55f ? 1.6f : 0.35f)); return a.Band; });

                // ---- Feet
                case MoonNoise.Earth1: case MoonNoise.Earth2: case MoonNoise.Earth3: return Step(hiss, 74 + 6 * (n % 3), 0.8f, 340 + 60 * (n % 3), 1.1f, 46, 0.5f, 42);
                case MoonNoise.Wood1: case MoonNoise.Wood2: case MoonNoise.Wood3: return Step(hiss, 118 + 14 * (n % 3), 1.3f, 420 + 90 * (n % 3), 3.2f, 30, 0.12f, 90);
                case MoonNoise.Tile1: case MoonNoise.Tile2: case MoonNoise.Tile3: return Step(hiss, 210 + 40 * (n % 3), 0.5f, 1500 + 330 * (n % 3), 9f, 34, 0.35f, 60);
                case MoonNoise.Stone1: case MoonNoise.Stone2: return Step(hiss, 96, 0.5f, 900 + 260 * (n % 2), 1.6f, 70, 0.45f, 55);
                case MoonNoise.Straw1: case MoonNoise.Straw2: return Step(hiss, 66, 0.6f, 620, 0.8f, 40, 0.8f, 24, 0.6f);
                case MoonNoise.Wade1: case MoonNoise.Wade2:
                    a = new Filter(noise == MoonNoise.Wade1 ? 640 : 820, 1.6f); b = new Filter(2300, 0.9f);
                    return HeistSynth.One(0.5f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band * 1.3f + b.Band * 0.5f) * Clamp01(t * 22) * Exp(-t * 8) * (0.75f + 0.25f * Sin(23 * t)); });

                // ---- Getting about
                case MoonNoise.Leap: return Air(hiss, 0.26f, 500, 1100, 1.1f, 1.4f, 0.45f);
                case MoonNoise.Land: return Step(hiss, 58, 1.6f, 260, 1.1f, 24, 0.5f, 22, 0.85f);
                case MoonNoise.Splash:
                    a = new Filter(700, 0.8f); b = new Filter(2800, 0.8f);
                    return HeistSynth.One(1.2f, 0.85f, t =>
                    {
                        float w = hiss.Next(), rise = Clamp01(t * 30);
                        a.Run(w); b.Run(w);
                        return a.Low * Exp(-t * 9) * 1.4f * rise + b.Band * (Exp(-t * 5) * 0.6f + 0.3f * Exp(-Math.Abs(t - 0.4f) * 8)) * rise;
                    });
                case MoonNoise.Dash: return Air(hiss, 0.42f, 320, 1500, 0.8f, 1.1f, 0.6f);
                case MoonNoise.Slide:
                    a = new Filter(1300, 0.7f); b = new Filter(300, 0.9f);
                    return HeistSynth.One(0.7f, 0.6f, t => { float w = hiss.Next() * (hiss.Next() > -0.3f ? 1 : 0.3f); a.Run(w); b.Run(w); return (a.Band + b.Band) * Clamp01(t * 30) * (float)Math.Pow(1 - t / 0.7f, 1.4); });
                case MoonNoise.Cloth: return Air(hiss, 0.34f, 900, 2600, 0.7f, 0.9f, 0.4f);
                case MoonNoise.Grab: return Step(hiss, 140, 0.8f, 760, 2.2f, 55, 0.4f, 40, 0.6f);
                case MoonNoise.Kick: return Step(hiss, 92, 1.5f, 520, 1.6f, 34, 0.2f, 60, 0.75f);

                // ---- Blades, sticks and what they meet
                case MoonNoise.Blade1: return Air(hiss, 0.24f, 1300, 4300, 2.4f, 2.2f, 0.6f);
                case MoonNoise.Blade2: return Air(hiss, 0.22f, 1500, 4900, 2.4f, 2.2f, 0.6f);
                case MoonNoise.Blade3: return Air(hiss, 0.28f, 1100, 3700, 2.2f, 2.2f, 0.65f);
                case MoonNoise.BladeBig: return Air(hiss, 0.42f, 700, 4600, 1.9f, 1.9f, 0.8f);
                case MoonNoise.Staff1: return Air(hiss, 0.32f, 360, 980, 2.2f, 2f, 0.7f);
                case MoonNoise.Staff2: return Air(hiss, 0.3f, 420, 1200, 2.2f, 2f, 0.7f);
                case MoonNoise.StaffSpin:
                    a = new Filter(600, 2.4f);
                    return HeistSynth.One(0.75f, 0.85f, t => { float g = 0.5f + 0.5f * Sin(5.6f * t - 0.25f); if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(320 + 900 * g, 2.4f); a.Run(hiss.Next()); return a.Band * (0.15f + g * g) * Clamp01(t * 12) * Clamp01((0.75f - t) * 6); });
                case MoonNoise.Cut1: return Cut(hiss, 820, 0.3f, 0.8f);
                case MoonNoise.Cut2: return Cut(hiss, 1080, 0.28f, 0.8f);
                case MoonNoise.CutBig: return Cut(hiss, 560, 0.5f, 1f);
                case MoonNoise.Thud1: case MoonNoise.Thud2:
                    a = new Filter(noise == MoonNoise.Thud1 ? 340 : 430, 1.2f);
                    return HeistSynth.One(0.34f, 0.95f, t => { a.Run(hiss.Next()); return Drive(Sin((noise == MoonNoise.Thud1 ? 96 : 112) * t - 90 * t * t) * Exp(-t * 20) * 2.2f + a.Band * Exp(-t * 34) * 2f); });
                case MoonNoise.Steel1: return Steel(hiss, 0.7f, 1720, 9, 1.4f, 0.75f);
                case MoonNoise.Steel2: return Steel(hiss, 0.6f, 2060, 10, 1.4f, 0.75f);
                case MoonNoise.Knock1: case MoonNoise.Knock2:
                    a = new Filter(noise == MoonNoise.Knock1 ? 640 : 780, 6f); b = new Filter(1900, 3f);
                    return HeistSynth.One(0.22f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Band * Exp(-t * 36) * 2.6f + b.Band * Exp(-t * 80) * 1.4f + Sin((noise == MoonNoise.Knock1 ? 320 : 390) * t) * Exp(-t * 42) * 1.3f); });
                case MoonNoise.Parry: // one clear note, and a bloom under it
                    return HeistSynth.One(1.9f, 0.95f, t => Drive((Ring(t, 2350, 2.6f) + 0.7f * Ring(t, 2362, 2.9f)) * 0.5f * Clamp01(t * 3000)) + Sin(110 * t - 30 * t * t) * Exp(-t * 9) * 0.8f + Sin(587.3f * t) * Exp(-t * 3) * 0.16f * Clamp01(t * 12));
                case MoonNoise.Broken:
                    a = new Filter(1300, 1.1f); b = new Filter(260, 1f);
                    return HeistSynth.One(1f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(Ring(t, 940, 7) * 0.7f + a.Band * Exp(-t * 22) * 2f + b.Band * Exp(-t * 14) * 2.4f + Sin(70 * t) * Exp(-t * 10) * 1.6f); });
                case MoonNoise.Catch: // steel sliding down steel until it's stopped
                    a = new Filter(4200, 5f);
                    return HeistSynth.One(0.8f, 0.85f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(3000 + 4200 * Clamp01(t * 6), 6f); a.Run(hiss.Next()); return a.Band * 1.4f * (t < 0.16f ? Clamp01(t * 60) : Exp(-(t - 0.16f) * 50)) + (t > 0.15f ? Ring(t - 0.15f, 1500, 8) * 0.8f : 0); });
                case MoonNoise.Draw:
                    a = new Filter(3400, 4f);
                    return HeistSynth.One(0.24f, 0.4f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(2600 + 9000 * t, 5f); a.Run(hiss.Next()); return a.Band * (float)Math.Sin(Math.PI * Clamp01(t / 0.24f)) + Sin(3900 * t) * 0.05f * Exp(-t * 12); });

                // ---- Tools
                case MoonNoise.Throw: return Air(hiss, 0.3f, 1700, 5200, 2.8f, 1.7f, 0.55f);
                case MoonNoise.Stuck:
                    a = new Filter(700, 3f);
                    return HeistSynth.One(0.5f, 0.8f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 60) * 2.4f + Sin(150 * t) * Exp(-t * 34) * 1.4f) + Sin(420 * t + 0.6f * Sin(31 * t)) * Exp(-t * 11) * 0.22f; });
                case MoonNoise.Puff: // through a pipe
                    a = new Filter(1500, 1.4f);
                    return HeistSynth.One(0.2f, 0.55f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 26) * Clamp01(t * 160) + Sin(240 * t) * Exp(-t * 40) * 0.5f; });
                case MoonNoise.Jingle: case MoonNoise.Scatter:
                {
                    bool falls = noise == MoonNoise.Scatter;
                    return HeistSynth.One(falls ? 0.8f : 0.4f, 0.55f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 9; i++)
                        {
                            float at = falls ? 0.045f * i + 0.021f * (i * 7 % 5) : 0.028f * i;
                            if (t > at) v += Ring(t - at, 3100 + 410 * (i * 5 % 9), 34) * (1 - i * 0.07f);
                        }
                        return v;
                    });
                }
                case MoonNoise.Bang1: case MoonNoise.Bang2:
                    a = new Filter(2600, 0.8f); b = new Filter(420, 0.9f);
                    return HeistSynth.One(0.55f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Low * Exp(-t * (noise == MoonNoise.Bang1 ? 48 : 60)) * 4 + b.Low * Exp(-t * 13) * 1.5f + Sin(130 * t - 90 * t * t) * Exp(-t * 24) * 1.4f); });
                case MoonNoise.Hook: // a line running out, and iron at the end of it
                    a = new Filter(1900, 2f);
                    return HeistSynth.One(0.7f, 0.75f, t => { p += (46 - 40 * t) / Synth.Rate; a.Run(hiss.Next()); return t < 0.16f ? a.Band * (0.4f + 0.6f * (p % 1f)) * Clamp01(t * 60) : Ring(t - 0.16f, 1240, 15) * 0.9f + a.Band * Exp(-(t - 0.16f) * 60); });
                case MoonNoise.Poof:
                    a = new Filter(480, 0.7f); b = new Filter(1900, 0.8f);
                    return HeistSynth.One(0.9f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Low * Exp(-t * 8) * 3 * Clamp01(t * 90) + b.Band * Exp(-t * 12) * 0.7f + Sin(90 * t) * Exp(-t * 16)); });
                case MoonNoise.Tick: return HeistSynth.One(0.07f, 0.4f, t => Sin(900 * t) * Exp(-t * 80));

                // ---- What isn't quite of this world
                case MoonNoise.Blink:
                    a = new Filter(900, 2.4f);
                    return HeistSynth.One(0.6f, 0.75f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(500 + 6500 * t * t * 3, 3f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 8) * Exp(-t * 6) * 1.6f + Sin(260 * t + 900 * t * t) * Exp(-t * 7) * 0.5f; });
                case MoonNoise.BlinkIn:
                    a = new Filter(2600, 2f);
                    return HeistSynth.One(0.5f, 0.7f, t => { if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(4200 * Exp(-t * 7) + 300, 2.4f); a.Run(hiss.Next()); return a.Band * Exp(-t * 9) * 1.6f + Sin(196 * t) * Exp(-t * 12) + Sin(784 * t) * Exp(-t * 10) * 0.2f; });
                case MoonNoise.Smoke:
                    a = new Filter(420, 0.7f); b = new Filter(2400, 0.7f);
                    return HeistSynth.One(1.9f, 0.9f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive(a.Low * Exp(-t * 9) * 3.4f + Sin(74 * t) * Exp(-t * 14) * 1.5f) + b.Band * Clamp01(t * 14) * Exp(-t * 2.6f) * 0.7f; });
                case MoonNoise.ShadowIn: case MoonNoise.ShadowOut:
                {
                    bool into = noise == MoonNoise.ShadowIn;
                    a = new Filter(500, 2f);
                    return HeistSynth.One(0.9f, 0.75f, t =>
                    {
                        float k = into ? 1 - t / 0.9f : t / 0.9f, e = (float)Math.Sin(Math.PI * Clamp01(t / 0.9f));
                        if (((int)(t * Synth.Rate) & 15) == 0) a.Tune(180 + 1500 * k * k, 3f);
                        a.Run(hiss.Next());
                        p += (62 + 170 * k * k) / Synth.Rate;
                        return a.Band * e + (Sin(p) + 0.6f * Sin(p * 1.498f)) * e * 0.5f;
                    });
                }

                // ---- The village
                case MoonNoise.LampOn: // a flint, then a small flame that takes
                    a = new Filter(3800, 1.2f); b = new Filter(600, 1f);
                    return HeistSynth.One(0.6f, 0.55f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * Exp(-t * 70) * 1.8f + b.Band * (t > 0.06f ? Clamp01((t - 0.06f) * 14) * Exp(-(t - 0.06f) * 6) : 0) * (0.8f + 0.2f * Sin(17 * t)); });
                case MoonNoise.LampOff: // a breath
                    a = new Filter(1100, 0.9f);
                    return HeistSynth.One(0.34f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Clamp01(t * 24) * Exp(-t * 11); });
                case MoonNoise.Door: // wood in a groove, and the stop at its end
                    a = new Filter(480, 1.6f); b = new Filter(1700, 2f);
                    return HeistSynth.One(0.5f, 0.75f, t =>
                    {
                        float w = hiss.Next(), k = Clamp01(t * 24) * Clamp01((0.27f - t) * 30);
                        a.Run(w); b.Run(w);
                        p += (34 + 60 * t) / Synth.Rate;
                        float end = t > 0.26f ? Exp(-(t - 0.26f) * 34) : 0;
                        return (a.Band * 1.2f + b.Band * 0.35f) * k * (0.55f + 0.45f * Sin(p)) + (Sin(168 * t) * 1.2f + a.Band) * end;
                    });
                case MoonNoise.Rip:
                    a = new Filter(2700, 1.1f);
                    return HeistSynth.One(0.34f, 0.6f, t => { p += (120 + 240 * t) / Synth.Rate; a.Tune(2100 + 4200 * t, 1.1f); a.Run(hiss.Next()); return a.Band * (0.3f + 0.7f * (p % 1f)) * Clamp01(t * 90) * Clamp01((0.34f - t) * 9); });
                case MoonNoise.Burst: // laths snapping, paper going
                    a = new Filter(1250, 3f); b = new Filter(3300, 1f); c = new Filter(300, 1f);
                    return HeistSynth.One(0.9f, 1f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w); c.Run(w);
                        foreach (float at in new[] { 0f, 0.018f, 0.045f, 0.08f, 0.115f, 0.17f, 0.25f, 0.34f }) if (t > at) v += (a.Band * 2f + b.Band * 0.8f) * Exp(-(t - at) * 75) * (1 - at * 1.6f);
                        return Drive(v + c.Band * Exp(-t * 16) * 2.2f) + b.Band * Exp(-t * 7) * 0.35f;
                    });
                case MoonNoise.Kill:
                    a = new Filter(900, 1.3f); b = new Filter(4000, 3f);
                    return HeistSynth.One(1.5f, 1f, t =>
                    {
                        float w = hiss.Next(), s = t - 0.3f;
                        a.Run(w); b.Run(w);
                        float v = b.Band * Exp(-Math.Abs(t - 0.24f) * 22) * 0.7f;
                        return s < 0 ? v : Drive(v + a.Band * Exp(-s * 20) * 2.2f + Sin(58 * s) * Exp(-s * 5) * 2f + Ring(s, 1310, 5) * 0.16f);
                    });
                case MoonNoise.Gasp: return Voice(hiss, 128, 0.5f, 0.8f, 620, 1180, 0.8f, 0.8f);
                case MoonNoise.Grunt1: return Voice(hiss, 146, 0.9f, 0.3f, 560, 1240, 0.35f, 0.6f);
                case MoonNoise.Grunt2: return Voice(hiss, 158, 1.1f, 0.26f, 640, 1380, 0.35f, 0.6f);

                // ---- What tells the round
                case MoonNoise.Clap: // two blocks of oak
                    a = new Filter(1850, 9f);
                    return HeistSynth.One(0.4f, 0.8f, t => { a.Run(hiss.Next()); return Drive(a.Band * Exp(-t * 45) * 2 + Sin(1480 * t) * Exp(-t * 34) + 0.5f * Sin(2230 * t) * Exp(-t * 46)); });
                case MoonNoise.Drum:
                    a = new Filter(420, 0.9f);
                    return HeistSynth.One(1.6f, 1f, t => { a.Run(hiss.Next()); return Drive(Sin(64 * t + 1.5f * (1 - Exp(-t * 26))) * Exp(-t * 3.6f) * 2 + a.Band * Exp(-t * 48) * 1.6f); });
                case MoonNoise.Bell: // the temple's, far away
                    return HeistSynth.One(5f, 0.8f, t => (Sin(147 * t) * Exp(-t * 0.7f) + 0.6f * Sin(148.1f * t) * Exp(-t * 0.8f) + 0.5f * Sin(311 * t) * Exp(-t * 1.4f) + 0.35f * Sin(458 * t) * Exp(-t * 2.2f) + 0.2f * Sin(702 * t) * Exp(-t * 4)) * Clamp01(t * 140));
                case MoonNoise.Gong:
                    a = new Filter(900, 0.8f);
                    return HeistSynth.One(4f, 0.85f, t =>
                    {
                        float rise = Clamp01(t * 3);
                        a.Run(hiss.Next());
                        return (Sin(98 * t) + 0.7f * Sin(147.7f * t + Sin(2.1f * t)) + 0.5f * rise * Sin(233 * t + 0.7f * Sin(3.3f * t)) + 0.35f * rise * Sin(389 * t + Sin(4.7f * t))) * Exp(-t * 1.1f) * Clamp01(t * 200) + a.Band * Exp(-t * 5) * 0.4f;
                    });
                case MoonNoise.Card: // paper on a mat
                    a = new Filter(1600, 0.9f);
                    return HeistSynth.One(0.16f, 0.5f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 40) * Clamp01(t * 200) + Sin(190 * t) * Exp(-t * 60) * 0.6f; });
                case MoonNoise.Heart:
                    return HeistSynth.One(0.6f, 0.9f, t => Sin(52 * t) * Exp(-t * 18) * Clamp01(t * 90) + (t > 0.2f ? 0.7f * Sin(46 * (t - 0.2f)) * Exp(-(t - 0.2f) * 18) * Clamp01((t - 0.2f) * 90) : 0));
            }
            return HeistSynth.One(0.05f, 0.01f, t => 0);
        }
    }

    /// <summary>
    /// The music, sixteen slow bars in the scale of D, E flat, G, A and B flat. Koto: a few plucked strings and a bamboo flute.
    /// Taiko: drums, a shamisen and a low string, for when they have found each other.
    /// </summary>
    sealed class MoonMusic
    {
        const int Rate = 32000, Step = 3400, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        static readonly int[] Scale = { 0, 1, 5, 7, 8 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(1609);
        public readonly Samples Made;

        public MoonMusic(bool fight)
        {
            for (int bar = 0; bar < Bars; bar++) if (fight) Fight(bar * Bar, bar); else Calm(bar * Bar, bar);
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        static float Exp(float v) => (float)Math.Exp(v);
        /// <summary>A step of the scale to a note; 0 is the D above middle C.</summary>
        static int Note(int degree) { int o = (int)Math.Floor(degree / 5f); return 62 + o * 12 + Scale[degree - o * 5]; }

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        /// <summary>A string, plucked: noise going round a short loop until it's dull. bend: pressed down after the pluck, half tones.</summary>
        void String(int at, float note, float loud, float pan, float seconds, float bright, float bend = 0f, float wet = 0.5f)
        {
            double hz = 440.0 * Math.Pow(2, (note - 69) / 12.0);
            int round = Math.Max(2, (int)(Rate / hz));
            var loop = new float[round];
            float middle = 0;
            for (int i = 0; i < round; i++) middle += (loop[i] = noise.Next()) / round;
            for (int i = 0; i < round; i++) loop[i] -= middle;
            for (int k = 0; k < 3; k++) for (int i = 0; i < round; i++) loop[i] = loop[i] * bright + (loop[(i + 1) % round]) * (1 - bright);
            int n = (int)(Rate * seconds);
            // Its pitch slides by reading the loop faster than it's played.
            var line = new float[n + 2];
            for (int i = 0; i < n + 2; i++) { int k = i % round; line[i] = loop[k]; loop[k] = (loop[k] + loop[(k + 1) % round]) * 0.4985f; }
            double at2 = 0;
            for (int i = 0; i < n && at2 < n; i++)
            {
                int k = (int)at2;
                float f = (float)(at2 - k), v = line[k] * (1 - f) + line[k + 1] * f, t = (float)i / Rate;
                Put(at + i, v * loud * Math.Min(1, (n - i) / 2500f), pan, wet);
                float slide = bend * Math.Max(0, Math.Min(1, (t - 0.12f) * 7)) * Exp(-Math.Max(0, t - 0.5f) * 2.5f);
                at2 += Math.Pow(2, slide / 12.0);
            }
        }

        /// <summary>A bamboo flute: more breath than tone at first, and a shake towards the end.</summary>
        void Flute(int at, int note, float seconds, float loud, float pan, float from = -1f)
        {
            float hz = HeistSynth.Hz(note), p = 0;
            Filter a = new Filter(hz, 7f, Rate), b = new Filter(hz * 2.6f, 1.2f, Rate);
            int n = (int)(Rate * seconds);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, k = t / seconds, e = Math.Min(1, t * 5) * Math.Min(1, (seconds - t) * 2.2f);
                float shake = 0.012f * Math.Max(0, k - 0.35f) * Synth.Sin(4.6f * t);
                p += hz * (float)Math.Pow(2, from * Exp(-t * 9) / 12f) * (1 + shake) / Rate;
                float w = noise.Next();
                a.Run(w); b.Run(w);
                float v = Synth.Sin(p) + 0.32f * Synth.Sin(p * 2) + 0.1f * Synth.Sin(p * 3) + a.Band * 0.55f + b.Band * (0.1f + 0.5f * Exp(-t * 14));
                Put(at + i, v * e * loud * (0.8f + 0.2f * (float)Math.Sin(Math.PI * k)), pan, 0.7f);
            }
        }

        void Drum(int at, float hz, float loud, float pan, float decay = 7f)
        {
            var f = new Filter(hz * 6f, 0.9f, Rate);
            for (int i = 0; i < Rate * 0.9f; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (Synth.Drive(Synth.Sin(hz * t + 1.6f * (1 - Exp(-t * 28))) * 1.9f) * Exp(-t * decay) + f.Band * Exp(-t * 60) * 0.9f) * loud, pan, 0.4f); }
        }

        void Rim(int at, float loud, float pan)
        {
            var f = new Filter(1700, 6f, Rate);
            for (int i = 0; i < Rate / 8; i++) { f.Run(noise.Next()); Put(at + i, f.Band * loud * Exp(-(float)i / Rate * 55), pan, 0.35f); }
        }

        void Low(int at, int note, int length, float loud)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(300, 1.1f, Rate);
            for (int i = 0; i < length; i++) { float t = (float)i / Rate; f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.007f * t)); Put(at + i, f.Low * Math.Min(1, i / 6000f) * Math.Min(1, (length - i) / 9000f) * loud, 0.5f, 0.4f); }
        }

        // The koto: bar, sixteenth, step of the scale, bend.
        static readonly int[,] Plucks =
        {
            { 0, 0, -5, 0 }, { 0, 6, 0, 0 }, { 0, 8, 2, 0 }, { 0, 10, 3, 1 }, { 1, 8, 4, 0 }, { 1, 12, 3, 0 }, { 2, 0, -3, 0 }, { 2, 6, 2, 0 }, { 2, 12, 1, 0 }, { 3, 4, 0, 1 },
            { 4, 0, -5, 0 }, { 4, 4, 3, 0 }, { 4, 6, 4, 0 }, { 4, 8, 5, 0 }, { 5, 2, 4, 0 }, { 5, 6, 3, 1 }, { 6, 0, -4, 0 }, { 6, 8, 1, 0 }, { 6, 10, 2, 0 }, { 7, 4, 1, 0 }, { 7, 8, 0, 0 },
            { 8, 0, -2, 0 }, { 8, 6, 5, 0 }, { 8, 10, 7, 1 }, { 9, 4, 6, 0 }, { 9, 8, 5, 0 }, { 10, 0, -5, 0 }, { 10, 8, 3, 0 }, { 10, 9, 4, 0 }, { 10, 10, 5, 0 }, { 11, 6, 3, 1 },
            { 12, 0, -3, 0 }, { 12, 4, 2, 0 }, { 12, 8, 3, 0 }, { 13, 0, 1, 0 }, { 13, 8, 2, 0 }, { 14, 0, -5, 0 }, { 14, 4, 0, 0 }, { 14, 5, 1, 0 }, { 14, 6, 2, 0 }, { 14, 7, 3, 0 }, { 14, 8, 5, 0 }, { 15, 8, 0, 1 },
        };

        void Calm(int at, int bar)
        {
            for (int i = 0; i < Plucks.GetLength(0); i++)
            {
                if (Plucks[i, 0] != bar) continue;
                int d = Plucks[i, 2];
                String(at + Plucks[i, 1] * Step + i * 53 % 400, Note(d), d < 0 ? 0.62f : 0.42f, 0.3f + 0.04f * (d + 5), d < 0 ? 4f : 3f, 0.72f, Plucks[i, 3], 0.6f);
            }
            if (bar == 1) Flute(at + 14 * Step, Note(5), 3.4f, 0.11f, 0.68f);
            if (bar == 5) { Flute(at + 10 * Step, Note(7), 1.5f, 0.1f, 0.68f); Flute(at + 25 * Step, Note(6), 2.8f, 0.1f, 0.68f, 1f); }
            if (bar == 9) { Flute(at + 12 * Step, Note(8), 2.2f, 0.11f, 0.68f, -2f); Flute(at + 34 * Step, Note(7), 0.8f, 0.09f, 0.68f); Flute(at + 42 * Step, Note(5), 3.2f, 0.1f, 0.68f, 1f); }
            if (bar == 13) Flute(at + 12 * Step, Note(3), 3f, 0.1f, 0.68f);
            if (bar % 8 == 0) Drum(at, 44, 0.34f, 0.5f, 2.6f);
            if (bar % 4 == 0) Low(at, Note(bar % 8 == 0 ? -15 : -12), Bar * 4, 0.05f);
        }

        static readonly string[] Beats = { "O..o..o.O.o.o.oo", "O..o..o.O.oxo.xx", "O.oo..o.O..o.ooo", "O..o..ooO.O.OoOo" };
        static readonly int[] Riff = { 0, -9, 0, 1, 0, -9, 3, -9, 2, -9, 1, 0, -9, -1, 0, -9, 3, -9, 3, 4, 3, -9, 2, 1, 2, -9, 1, -9, 0, -1, 0, -9 };

        void Fight(int at, int bar)
        {
            string beats = Beats[bar % 4];
            for (int s = 0; s < 16; s++)
            {
                char c = beats[s];
                if (c == 'O') Drum(at + s * Step, 54, 1f, 0.5f, 5f);
                else if (c == 'o') Drum(at + s * Step, s % 4 == 3 ? 96 : 82, s % 4 == 0 ? 0.6f : 0.42f, s % 8 < 4 ? 0.35f : 0.65f, 11f);
                else if (c == 'x') Rim(at + s * Step, 0.6f, 0.7f);
                if (s % 2 == 0 && bar >= 8) Rim(at + s * Step, 0.18f, 0.3f);
                int d = Riff[(bar % 2 * 16 + s) % 32];
                if (d > -9 && bar % 8 > 1) String(at + s * Step, Note(d + (bar % 8 > 5 ? 2 : 0)), 0.5f, 0.42f, 0.5f, 0.95f, 0f, 0.25f);
            }
            Low(at, Note(bar % 8 < 4 ? -15 : bar % 8 < 6 ? -12 : -14), Bar, 0.16f);
            if (bar == 7 || bar == 15) Flute(at + 4 * Step, Note(8), 1.2f, 0.12f, 0.6f, -3f);
        }

        /// <summary>A valley: a few echoes that go round and get duller.</summary>
        void Echo()
        {
            int[] late = { 1693, 2281, 3067, 4001 };
            foreach (int d in late)
                for (int c = 0; c < 2; c++)
                {
                    var line = new float[d];
                    float dull = 0;
                    // Twice round, so that the end is still heard at the start.
                    for (int i = 0; i < Length * 2; i++)
                    {
                        int k = i % Length * 2 + c, j = i % d;
                        float v = line[j];
                        dull += (v - dull) * 0.42f;
                        line[j] = room[k] + dull * 0.8f;
                        if (i >= Length) mix[k] += v * 0.2f;
                    }
                }
        }
    }
}
