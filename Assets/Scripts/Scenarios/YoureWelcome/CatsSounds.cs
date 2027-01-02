using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Cats
{
    /// <summary>What a garden sounds like with two cats in it. The two of the music run side by side and are faded into each other.</summary>
    public enum CatNoise
    {
        Stroll, Hunt, // the music
        Birds, Purr, Water, Wings, Scrub, // these go on and on
        Paw1, Paw2, Paw3, Rustle1, Rustle2, Wood1, Wood2, Jump, Land, Leap, Miss, Grab, Swish, Slap, Tackle, Hiss, Yowl, Meow1, Meow2, Meow3,
        Squeak1, Squeak2, Chirp1, Chirp2, Flap, Flutter, RatSqueal, RatBite, Splash1, Splash2, Plop, Shake, Drop, Scurry, Bell, Given, Point, Aww, Eek, Hm, Rush, Over, Win, Tick,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class CatsSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CatNoise.Count];
        static readonly Queue<KeyValuePair<CatNoise, Samples>> made = new Queue<KeyValuePair<CatNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CatNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CatNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Cats sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CatNoise.Count) return;
                Samples samples = null;
                try { samples = CatSynth.Make((CatNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CatNoise, Samples>((CatNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CatNoise, Samples> one;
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
    public static class CatSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static float Smooth(float t) { t = Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;

        /// <summary>One sound of so many seconds: t in, a sample out. Made as loud as asked.</summary>
        static Samples One(float seconds, float loud, Func<float, float> at)
        {
            var o = new float[(int)(Rate * seconds)];
            float peak = 1e-4f;
            for (int i = 0; i < o.Length; i++) { o[i] = at((float)i / Rate); peak = Math.Max(peak, Math.Abs(o[i])); }
            int fade = Math.Min(o.Length, Rate / 50);
            for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
            return new Samples(o);
        }

        /// <summary>The same, but its end runs into its start.</summary>
        static Samples Round(float seconds, float loud, Func<float, float> at)
        {
            int n = (int)(Rate * seconds), fade = Rate / 4;
            var raw = new float[n + fade];
            for (int i = 0; i < raw.Length; i++) raw[i] = at((float)i / Rate);
            var o = new float[n];
            float peak = 1e-4f; // once it's put together: where the two meet they can add up
            for (int i = 0; i < n; i++)
            {
                float v = raw[i];
                if (i < fade) { float k = (float)i / fade; v = v * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1 - k); }
                o[i] = v;
                peak = Math.Max(peak, Math.Abs(v));
            }
            for (int i = 0; i < n; i++) o[i] *= loud / peak;
            return new Samples(o);
        }

        /// <summary>
        /// A cat's or a person's voice: a buzz that slides from pitch to pitch, through a mouth that opens and shuts. hz: the pitches it
        /// goes through; mouth: how far open at each, 0 to 1; person: with a longer throat and a waver.
        /// </summary>
        static Samples Voice(float seconds, float loud, float[] hz, float[] mouth, bool person = false, float rough = 0.10f, int seed = 1)
        {
            var hiss = new Hiss(seed);
            var low = new Filter(700, 5); var mid = new Filter(1700, 7); var high = new Filter(3300, 6);
            float p = 0;
            float Along(float[] of, float k) { k = Clamp01(k) * (of.Length - 1); int i = Math.Min((int)k, of.Length - 2); return Mix(of[i], of[i + 1], Smooth(k - i)); }
            return One(seconds, loud, t =>
            {
                float k = t / seconds, open = Along(mouth, k), w = hiss.Next();
                p += Along(hz, k) * (1 + (person ? 0.016f : 0.010f) * Sin((person ? 5.6f : 7.5f) * t) * Clamp01(t * 4)) / Rate;
                if ((int)(t * Rate) % 32 == 0)
                {
                    // "mi-a-ow": the second bump in the spectrum falls as the mouth opens.
                    low.Tune(person ? Mix(330, 820, open) : Mix(520, 1250, open), 5); mid.Tune(person ? Mix(2100, 1250, open) : Mix(2700, 1900, open), 6); high.Tune(person ? 2800 : 4300, 5);
                }
                float cords = Saw(p) * (1 - rough) + w * rough;
                low.Run(cords); mid.Run(cords); high.Run(cords);
                return (low.Band * 1.0f + mid.Band * 0.55f + high.Band * 0.22f + Sin(p) * 0.30f) * Clamp01(t * 22) * Smooth((1 - k) * 5) * (0.35f + 0.65f * open);
            });
        }

        public static Samples Make(CatNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 7);
            Filter a, b, c;
            float p = 0, q = 0;
            switch (noise)
            {
                case CatNoise.Stroll: case CatNoise.Hunt: return new CatsMusic(noise).Made;

                // ---- Loops
                case CatNoise.Birds: // a blackbird that never says the same thing twice in one breath, a tit, some bees, and the leaves
                    a = new Filter(900, 0.6f); b = new Filter(4200, 0.7f);
                    return Round(9f, 0.5f, t =>
                    {
                        float w = hiss.Next(), v = 0, gust = 0.5f + 0.5f * Sin(t / 9f);
                        a.Run(w); b.Run(w);
                        void Note(float at, float length, float from, float to, float loud) { float k = (t - at) / length; if (k <= 0 || k >= 1) return; float d = t - at; v += Sin((from + (to - from) * k * 0.5f) * d) * Sin(k * 0.5f) * loud; }
                        Note(0.4f, 0.22f, 1900, 2300, 0.16f); Note(0.66f, 0.16f, 2500, 2250, 0.15f); Note(0.86f, 0.30f, 1750, 2000, 0.17f); Note(1.2f, 0.12f, 3100, 3900, 0.08f); Note(1.33f, 0.10f, 3900, 3000, 0.07f);
                        Note(4.9f, 0.20f, 2200, 1800, 0.15f); Note(5.15f, 0.26f, 1800, 2450, 0.16f); Note(5.45f, 0.14f, 2700, 2700, 0.12f); Note(5.62f, 0.14f, 2300, 2300, 0.12f); Note(5.82f, 0.10f, 3700, 4400, 0.07f);
                        for (int i = 0; i < 4; i++) { Note(2.6f + i * 0.30f, 0.11f, 4700, 4650, 0.05f); Note(2.74f + i * 0.30f, 0.12f, 3700, 3650, 0.05f); }
                        for (int i = 0; i < 6; i++) Note(7.3f + i * 0.085f, 0.055f, 5200, 4100, 0.035f);
                        float bee = Sin(t / 4.5f + 0.2f); bee = bee > 0 ? bee * bee : 0;
                        return v + a.Low * (0.07f + 0.09f * gust * gust) + b.Band * 0.035f * gust + Drive(Saw((182 + 9 * Sin(0.9f * t)) * t) * 1.5f) * 0.012f * bee;
                    });
                case CatNoise.Purr: // in and out, at about twenty-five a second
                    a = new Filter(170, 1.6f); b = new Filter(520, 1.2f);
                    return Round(2.6f, 0.8f, t =>
                    {
                        float k = t / 1.3f % 1, breath = Smooth(k * 6) * Smooth((1 - k) * 6), hz = t % 2.6f < 1.3f ? 25f : 23f, beat = hz * t % 1;
                        float hit = Exp(-beat * 7) * (1.2f + 0.4f * hiss.Next());
                        a.Run(hit * 2 - 0.4f); b.Run(hit * hiss.Next());
                        return (a.Band * 1.2f + a.Low * 0.6f + b.Band * 0.55f) * (0.18f + 0.82f * breath);
                    });
                case CatNoise.Water: // out of the can's rose
                    a = new Filter(2600, 0.8f); b = new Filter(5200, 0.8f);
                    return Round(2f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * (0.6f + 0.2f * Sin(3 * t)) + b.Band * 0.5f + (hiss.Next() > 0.9985f ? Sin(900 * t) * 1.5f : 0); });
                case CatNoise.Wings:
                    a = new Filter(1100, 0.9f);
                    return Round(1f, 0.6f, t => { a.Run(hiss.Next()); float k = 14 * t % 1; return (a.Band + a.Low * 0.5f) * Exp(-k * 5) * Clamp01(k * 20); });
                case CatNoise.Scrub: // digging, pegging out, whatever it is
                    a = new Filter(1500, 0.9f); b = new Filter(500, 1);
                    return Round(2.4f, 0.6f, t => { float w = hiss.Next(), k = t / 0.6f % 1; a.Run(w); b.Run(w); return a.Band * Smooth(k * 5) * Smooth((0.55f - k) * 6) * (0.6f + 0.4f * w) + b.Band * Exp(-Math.Abs(k - 0.6f) * 30) * 0.8f; });

                // ---- Paws
                case CatNoise.Paw1: case CatNoise.Paw2: case CatNoise.Paw3: // hardly there
                {
                    int n = noise - CatNoise.Paw1;
                    a = new Filter(380 + 70 * n, 1.1f); b = new Filter(2600 - 250 * n, 0.8f);
                    return One(0.13f, 0.55f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Low * Exp(-t * 55) + b.Band * 0.35f * Exp(-Math.Abs(t - 0.02f) * 70)) * Clamp01(t * 260) + Sin((92 + 8 * n) * t) * Exp(-t * 60) * 0.5f; });
                }
                case CatNoise.Wood1: case CatNoise.Wood2:
                {
                    float hz = noise == CatNoise.Wood1 ? 196 : 224;
                    a = new Filter(900, 1.4f);
                    return One(0.18f, 0.5f, t => { a.Run(hiss.Next()); return (Sin(hz * t) + 0.5f * Sin(hz * 2.3f * t) * Exp(-t * 40)) * Exp(-t * 38) * Clamp01(t * 400) + a.Band * Exp(-t * 90) * 0.5f; });
                }
                case CatNoise.Rustle1: case CatNoise.Rustle2:
                {
                    float at = noise == CatNoise.Rustle1 ? 3400 : 4100;
                    a = new Filter(at, 0.9f); b = new Filter(at * 1.7f, 0.8f);
                    return One(0.32f, 0.5f, t => { float w = hiss.Next(), k = t / 0.32f; a.Run(w); b.Run(w); float grain = 0.45f + 0.55f * Clamp01(Sin(61 * t) + Sin(43 * t)); return (a.Band + b.Band * 0.6f) * grain * Smooth(k * 5) * (1 - k) * (1 - k); });
                }
                case CatNoise.Jump:
                    a = new Filter(700, 1);
                    return One(0.22f, 0.5f, t => { a.Tune(500 + 2600 * t, 1); a.Run(hiss.Next()); return a.Band * Clamp01(t * 40) * Exp(-t * 16) + Sin((95 + 220 * t) * t) * Exp(-t * 26) * 0.5f; });
                case CatNoise.Land:
                    a = new Filter(300, 0.8f); b = new Filter(2200, 0.8f);
                    return One(0.26f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((74 - 60 * t) * t) * Exp(-t * 24) + a.Low * Exp(-t * 28) * 0.9f + b.Band * Exp(-t * 34) * 0.3f; });
                case CatNoise.Leap: // the air behind it
                    a = new Filter(900, 1.3f);
                    return One(0.42f, 0.7f, t => { float k = t / 0.42f; a.Tune(500 + 2300 * Sin(k * 0.5f), 1.2f); a.Run(hiss.Next()); return a.Band * Sin(k * 0.5f) * (1 - k * 0.5f) + Sin((85 + 160 * t) * t) * Exp(-t * 20) * 0.6f; });
                case CatNoise.Miss: // chin first
                    a = new Filter(650, 0.8f); b = new Filter(3000, 0.8f);
                    return One(0.5f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((82 - 45 * t) * t) * Exp(-t * 15) + a.Low * Exp(-t * 11) * 0.8f + b.Band * Exp(-t * 7) * 0.35f * (0.6f + 0.4f * Sin(37 * t)); });
                case CatNoise.Grab: // teeth
                    a = new Filter(1700, 1.5f);
                    return One(0.24f, 0.85f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 45) + (Sin(330 * t) + 0.6f * Sin(660 * t)) * Exp(-t * 30) * Clamp01(t * 300) * 0.7f + (t > 0.05f ? a.Band * Exp(-(t - 0.05f) * 60) : 0) * 0.8f; });
                case CatNoise.Swish:
                    a = new Filter(2400, 1.6f);
                    return One(0.2f, 0.5f, t => { float k = t / 0.2f; a.Tune(1500 + 3400 * k, 1.6f); a.Run(hiss.Next()); return a.Band * Sin(k * 0.5f) * (1 - k); });
                case CatNoise.Slap:
                    a = new Filter(1300, 1.1f); b = new Filter(3600, 0.9f);
                    return One(0.22f, 0.9f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((a.Band * 1.4f + b.Band * 0.8f) * Exp(-t * 48) * 2 + Sin((190 - 260 * t) * t) * Exp(-t * 30) * 1.2f); });
                case CatNoise.Tackle: // two cats, one ball
                    a = new Filter(420, 0.9f); b = new Filter(2100, 0.8f);
                    return One(0.7f, 0.95f, t => { float w = hiss.Next(), v = 0; a.Run(w); b.Run(w); for (int i = 0; i < 4; i++) { float k = t - i * 0.12f; if (k > 0) v += (Sin((78 - 40 * k) * k) + a.Low * 0.9f + b.Band * 0.4f) * Exp(-k * 24) * (1 - i * 0.2f); } return Drive(v * 1.3f); });

                // ---- Cats' voices
                case CatNoise.Hiss:
                    a = new Filter(3800, 1.3f); b = new Filter(6800, 1);
                    return One(0.75f, 0.7f, t => { float w = hiss.Next(), k = t / 0.75f; a.Run(w); b.Run(w); return (a.Band + b.Band * 0.7f) * Smooth(k * 12) * Smooth((1 - k) * 2.2f) + (k < 0.12f ? Drive(w * 2) * Exp(-t * 60) : 0); });
                case CatNoise.Yowl: return Voice(0.75f, 0.9f, new[] { 520f, 980f, 1050f, 760f, 480f }, new[] { 0.3f, 1f, 1f, 0.7f, 0.2f }, false, 0.24f, 5);
                case CatNoise.Meow1: return Voice(0.82f, 0.85f, new[] { 560f, 760f, 740f, 620f, 470f }, new[] { 0f, 0.5f, 1f, 0.7f, 0.05f }, false, 0.06f, 2);
                case CatNoise.Meow2: return Voice(0.66f, 0.85f, new[] { 640f, 840f, 860f, 700f }, new[] { 0f, 0.8f, 0.9f, 0f }, false, 0.06f, 3);
                case CatNoise.Meow3: return Voice(1.10f, 0.85f, new[] { 500f, 690f, 720f, 700f, 640f, 420f }, new[] { 0f, 0.3f, 0.9f, 1f, 0.7f, 0f }, false, 0.08f, 4);

                // ---- What they are after
                case CatNoise.Squeak1: case CatNoise.Squeak2:
                {
                    float hz = noise == CatNoise.Squeak1 ? 3300 : 3800;
                    return One(0.17f, 0.45f, t => { float k = t / 0.17f; p += (hz + 1100 * Sin(k * 0.5f) + 260 * Sin(38 * t)) / Rate; return (Sin(p) + 0.35f * Sin(p * 2)) * Sin(k * 0.5f); });
                }
                case CatNoise.Chirp1: case CatNoise.Chirp2:
                {
                    int times = noise == CatNoise.Chirp1 ? 2 : 3;
                    return One(0.36f, 0.4f, t => { float k = t / 0.115f, i = (int)k; k -= i; if (i >= times) return 0; p += (4700 - 1500 * k + 300 * i) / Rate; return (Sin(p) + 0.3f * Sin(p * 2)) * Clamp01(k * 14) * Smooth((0.72f - k) * 4); });
                }
                case CatNoise.Flap: // and away
                    a = new Filter(950, 1);
                    return One(0.7f, 0.75f, t => { a.Run(hiss.Next()); float k = (17 - 4 * t) * t % 1; return (a.Band + a.Low * 0.8f) * Exp(-k * 5) * Clamp01(k * 18) * Exp(-t * 3.2f); });
                case CatNoise.Flutter:
                    a = new Filter(3000, 1.2f);
                    return One(0.5f, 0.3f, t => { a.Run(hiss.Next()); return a.Band * (0.5f + 0.5f * Sin(24 * t)) * Sin(t); });
                case CatNoise.RatSqueal:
                    return One(0.42f, 0.6f, t => { float k = t / 0.42f; p += (1750 + 900 * Sin(k * 0.5f) + 330 * Sin(29 * t)) / Rate; return Drive((Sin(p) + 0.6f * Saw(p) + 0.25f * hiss.Next()) * 1.4f) * Clamp01(t * 40) * Smooth((1 - k) * 4); });
                case CatNoise.RatBite:
                    a = new Filter(2300, 1.4f);
                    return One(0.4f, 0.9f, t => { a.Run(hiss.Next()); p += (2100 - 1400 * t) / Rate; return a.Band * (Exp(-t * 60) + (t > 0.07f ? Exp(-(t - 0.07f) * 60) : 0)) * 1.6f + Drive(Saw(p) * 1.5f) * Exp(-t * 9) * 0.5f * Clamp01(t * 60); });
                case CatNoise.Splash1: case CatNoise.Splash2:
                {
                    float deep = noise == CatNoise.Splash1 ? 1 : 0.75f;
                    a = new Filter(1300 * deep, 0.8f); b = new Filter(3800 * deep, 0.8f);
                    return One(0.6f, 0.75f, t => { float w = hiss.Next(), drops = 0; a.Run(w); b.Run(w); for (int i = 0; i < 5; i++) { float k = t - 0.10f - 0.075f * i; if (k > 0) drops += Sin((620 + 190 * (i * 3 % 5) + 1800 * k) * k) * Exp(-k * 45) * 0.3f; } return (a.Band * Exp(-t * 9) + b.Band * Exp(-t * 6) * 0.6f) * Clamp01(t * 80) + drops; });
                }
                case CatNoise.Plop:
                    return One(0.22f, 0.5f, t => { p += (330 + 1500 * t) / Rate; return Sin(p) * Exp(-t * 24) * Clamp01(t * 200); });
                case CatNoise.Shake: // a wet cat, a cross cat
                    a = new Filter(1900, 0.8f); b = new Filter(420, 1);
                    return One(0.75f, 0.75f, t => { float w = hiss.Next(), k = 13 * t % 1; a.Run(w); b.Run(w); return (a.Band + b.Low * 1.3f) * Sin(k * 0.5f) * Smooth(t * 8) * Smooth((0.75f - t) * 5); });
                case CatNoise.Drop:
                    a = new Filter(500, 0.9f);
                    return One(0.2f, 0.6f, t => { a.Run(hiss.Next()); return (Sin(120 * t) + a.Low) * Exp(-t * 34) * Clamp01(t * 300); });
                case CatNoise.Scurry: // a lot of very small feet
                    a = new Filter(3100, 1.3f);
                    return One(0.45f, 0.35f, t => { a.Run(hiss.Next()); float k = 26 * t % 1; return a.Band * Exp(-k * 8) * Smooth((0.45f - t) * 5); });

                // ---- The bell on the collar, and the owner
                case CatNoise.Bell:
                    return One(0.35f, 0.4f, t => (Sin(3950 * t) + 0.6f * Sin(5320 * t) + 0.35f * Sin(7710 * t)) * Exp(-t * 17) * Clamp01(t * 900) * (0.7f + 0.3f * Sin(31 * t)));
                case CatNoise.Given: // ta-daa, on a glockenspiel
                {
                    int[] tune = { 79, 83, 86, 91 };
                    return One(1.3f, 0.75f, t => { float v = 0; for (int i = 0; i < tune.Length; i++) { float k = t - i * 0.075f; if (k > 0) v += Chime(Hz(tune[i]), k) * (i == 3 ? 1.2f : 0.8f); } return v; });
                }
                case CatNoise.Point: return One(0.35f, 0.5f, t => Chime(Hz(91), t));
                case CatNoise.Aww: return Voice(0.95f, 0.6f, new[] { 330f, 430f, 400f, 300f, 262f }, new[] { 0.5f, 1f, 0.9f, 0.7f, 0.4f }, true, 0.10f, 6);
                case CatNoise.Eek: return Voice(0.62f, 0.7f, new[] { 640f, 990f, 1060f, 940f }, new[] { 0.1f, 0.2f, 0.4f, 0.2f }, true, 0.10f, 7);
                case CatNoise.Hm: return Voice(0.55f, 0.45f, new[] { 255f, 240f, 330f }, new[] { 0f, 0.12f, 0.05f }, true, 0.05f, 8);

                // ---- The round
                case CatNoise.Rush: // everybody out
                {
                    int[] tune = { 67, 71, 74, 79, 78, 79 };
                    return One(1.2f, 0.6f, t => { float v = 0; for (int i = 0; i < tune.Length; i++) { float k = t - i * 0.09f; if (k > 0) v += Pluck(Hz(tune[i]), k); } return v; });
                }
                case CatNoise.Over:
                {
                    int[] tune = { 86, 83, 79, 74, 71, 67 };
                    return One(1.8f, 0.6f, t => { float v = 0; for (int i = 0; i < tune.Length; i++) { float k = t - i * 0.12f; if (k > 0) v += Pluck(Hz(tune[i]), k) + 0.4f * Chime(Hz(tune[i]), k); } return v; });
                }
                case CatNoise.Win:
                {
                    int[] tune = { 67, 71, 74, 79, 74, 79, 83, 86 }, when = { 0, 1, 2, 3, 5, 6, 7, 9 };
                    return One(3f, 0.75f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float k = t - when[i] * 0.125f; if (k > 0) v += Pluck(Hz(tune[i]), k) + 0.5f * Chime(Hz(tune[i] + 12), k); }
                        float end = t - 9 * 0.125f;
                        if (end > 0) foreach (int n in new[] { 43, 55, 62, 71 }) v += Pluck(Hz(n), end) * 0.8f;
                        return v;
                    });
                }
                case CatNoise.Tick: return One(0.08f, 0.45f, t => (Sin(1320 * t) + 0.4f * Sin(2640 * t)) * Exp(-t * 80));
            }
            c = new Filter(500, 1);
            return One(0.05f, 0.01f, t => { c.Run(q); return c.Low; });

            float Chime(float hz, float k) => (Sin(hz * k) + 0.45f * Sin(hz * 2.76f * k) * Exp(-k * 9) + 0.2f * Sin(hz * 5.4f * k) * Exp(-k * 20)) * Exp(-k * 4.5f) * Clamp01(k * 900);
            float Pluck(float hz, float k) => (Sin(hz * k) + 0.6f * Sin(hz * 2.002f * k) * Exp(-k * 8) + 0.35f * Sin(hz * 3.01f * k) * Exp(-k * 14)) * Exp(-k * 7) * Clamp01(k * 700);
        }
    }

    /// <summary>
    /// The music: eight bars in G at 104 beats a minute, in two layers that fit on top of each other. Stroll is a double bass on tiptoe, some
    /// plucked strings and a clarinet that thinks well of itself; Hunt puts shakers, a snare drum with brushes and a xylophone under it.
    /// </summary>
    sealed class CatsMusic
    {
        const int Rate = 32000, Step = 4615, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // a step is a sixteenth
        static readonly int[][] Chords = { new[] { 43, 59, 62, 67 }, new[] { 40, 59, 64, 67 }, new[] { 45, 60, 64, 69 }, new[] { 38, 60, 62, 66 }, new[] { 43, 59, 62, 67 }, new[] { 47, 59, 63, 66 }, new[] { 48, 60, 64, 67 }, new[] { 38, 57, 60, 66 } };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public CatsMusic(CatNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == CatNoise.Stroll) Stroll(bar * Bar, bar); else Hunt(bar * Bar, bar);
            if (layer == CatNoise.Stroll) Clarinet();
            Echo();
            float peak = 1e-4f;
            for (int i = 0; i < mix.Length; i++) { mix[i] = Synth.Drive(mix[i]); peak = Math.Max(peak, Math.Abs(mix[i])); }
            for (int i = 0; i < mix.Length; i++) mix[i] *= 0.85f / peak;
            Made = new Samples(mix, 2, Rate);
        }

        void Put(int at, float v, float pan, float wet)
        {
            int i = at % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[i] += l; mix[i + 1] += r;
            room[i] += l * wet; room[i + 1] += r * wet;
        }

        static float Exp(float v) => (float)Math.Exp(v);

        /// <summary>A sixteenth between two others comes a little late: it swings.</summary>
        static int When(int step) => step * Step + (step % 2 == 1 ? Step / 5 : 0);

        void Bass(int at, int note, float loud)
        {
            float hz = CatSynth.Hz(note);
            for (int i = 0; i < Rate * 2 / 3; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.55f * Synth.Sin(hz * 2 * t) * Exp(-t * 9) + 0.25f * Synth.Sin(hz * 3.02f * t) * Exp(-t * 16)) * Exp(-t * 5.5f) * loud * Math.Min(1, i / 90f) * Math.Min(1, (Rate * 2 / 3 - i) / 900f), 0.48f, 0.10f);
            }
        }

        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = CatSynth.Hz(note);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.6f * Synth.Sin(hz * 2.002f * t) * Exp(-t * 9) + 0.4f * Synth.Sin(hz * 3.01f * t) * Exp(-t * 15) + 0.2f * Synth.Sin(hz * 4.02f * t) * Exp(-t * 24)) * Exp(-t * 11) * loud * Math.Min(1, i / 40f) * Math.Min(1, (Rate / 2 - i) / 1500f), pan, 0.45f);
            }
        }

        void Wood(int at, int note, float loud, float pan)
        {
            float hz = CatSynth.Hz(note);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t) * Exp(-t * 18) + 0.5f * Synth.Sin(hz * 3.93f * t) * Exp(-t * 42) + 0.2f * noise.Next() * Exp(-t * 300)) * loud * Math.Min(1, i / 20f), pan, 0.35f); }
        }

        void Shaker(int at, float loud) { var f = new Filter(6800, 0.9f, Rate); for (int i = 0; i < Rate / 10; i++) { f.Run(noise.Next()); float t = (float)i / Rate; Put(at + i, f.Band * loud * Math.Min(1, i / 500f) * Exp(-t * 40), 0.66f, 0.1f); } }
        void Brush(int at, float loud) { var f = new Filter(2700, 0.7f, Rate); for (int i = 0; i < Rate / 4; i++) { f.Run(noise.Next()); float t = (float)i / Rate; Put(at + i, f.Band * loud * Math.Min(1, i / 160f) * Exp(-t * 17), 0.42f, 0.3f); } }

        void Stroll(int at, int bar)
        {
            var c = Chords[bar];
            Bass(at + When(0), c[0], 0.60f); Bass(at + When(8), c[0] + (bar % 2 == 0 ? 7 : -5), 0.46f);
            if (bar % 2 == 1) { Bass(at + When(12), c[0] + 4, 0.34f); Bass(at + When(14), c[0] + 2, 0.34f); }
            foreach (int s in bar % 4 == 3 ? new[] { 4, 7, 12 } : new[] { 4, 12 }) for (int i = 1; i < 4; i++) Pluck(at + When(s) + i * 60, c[i], 0.13f, 0.28f + 0.07f * i);
        }

        /// <summary>One voice at a time, with a breath between the lines. Notes, 0 for a rest, and how many sixteenths each lasts.</summary>
        void Clarinet()
        {
            (int Note, int Long)[] tune =
            {
                (74, 3), (71, 1), (74, 2), (79, 4), (78, 2), (76, 2), (74, 2), (71, 6), (0, 4), (67, 2), (69, 2), (71, 2),
                (72, 3), (71, 1), (72, 2), (76, 4), (74, 2), (72, 2), (69, 2), (66, 6), (0, 6), (62, 2), (66, 2),
                (74, 3), (71, 1), (74, 2), (83, 4), (81, 2), (79, 2), (78, 2), (75, 6), (0, 4), (71, 2), (75, 2), (78, 2),
                (79, 3), (76, 1), (72, 2), (76, 4), (74, 2), (72, 2), (71, 2), (69, 4), (66, 2), (67, 6), (0, 4),
            };
            float phase = 0, at = 0, loud = 0;
            int step = 0;
            foreach (var (note, wide) in tune)
            {
                int from = When(step), till = When(step + wide);
                if (at == 0) at = note;
                for (int i = from; i < till; i++)
                {
                    float t = (float)i / Rate, k = (i - from) / (float)Rate, end = (till - i) / (float)Rate;
                    if (note > 0) at += (note - at) * 0.0016f;
                    loud += ((note == 0 ? 0f : end < 0.03f ? 0.25f : 1f) - loud) * 0.0022f;
                    phase += CatSynth.Hz(at + 0.14f * Math.Min(1, k * 4) * Synth.Sin(5.1f * t)) / Rate;
                    // Every other overtone missing: that's what makes it a clarinet.
                    Put(i, (Synth.Sin(phase) + 0.36f * Synth.Sin(phase * 3) + 0.15f * Synth.Sin(phase * 5) + 0.06f * Synth.Sin(phase * 7) + 0.02f * noise.Next()) * 0.135f * loud, 0.58f, 0.6f);
                }
                step += wide;
            }
        }

        void Hunt(int at, int bar)
        {
            var c = Chords[bar];
            for (int s = 0; s < 16; s++) Shaker(at + When(s), s % 4 == 2 ? 0.22f : s % 2 == 0 ? 0.12f : 0.08f);
            foreach (int s in bar % 4 == 3 ? new[] { 4, 10, 12, 14, 15 } : new[] { 4, 12 }) Brush(at + When(s), s == 4 || s == 12 ? 0.42f : 0.24f);
            foreach (int s in new[] { 0, 3, 6, 8, 11, 14 }) Bass(at + When(s), c[0] + (s == 3 || s == 11 ? 12 : s == 6 || s == 14 ? 7 : 0), s % 8 == 0 ? 0.50f : 0.32f);
            int[] run = { 1, 2, 3, 2, 1, 3, 2, 1, 2, 3, 1, 2, 3, 2, 3, 1 };
            for (int s = 0; s < 16; s++) if (s % 4 != 3 || bar % 2 == 1) Wood(at + When(s), c[run[s]] + 12 + (s >= 12 && bar % 2 == 1 ? 12 : 0), s % 4 == 0 ? 0.20f : 0.13f, 0.70f);
        }

        /// <summary>A small, friendly room.</summary>
        void Echo()
        {
            int[] taps = { 1117, 1361, 1723, 2039, 2503, 2957 };
            var lines = new float[taps.Length][];
            var damp = new float[taps.Length];
            for (int i = 0; i < taps.Length; i++) lines[i] = new float[taps[i]];
            // Twice round, so that the end of the loop rings on over its start.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Length; i++)
                    for (int k = 0; k < taps.Length; k++)
                    {
                        int j = (pass * Length + i) % taps[k], side = k % 2;
                        float back = lines[k][j];
                        damp[k] += (back - damp[k]) * 0.45f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.70f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.18f;
                    }
        }
    }
}
