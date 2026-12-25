using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Abduction
{
    /// <summary>What a farm can sound like, and what doesn't belong there. The two of the music run side by side and are faded into each other.</summary>
    public enum FarmNoise
    {
        Night, Chase, // the music
        Crickets, Engine, Beam, Radio, Tractor, Tv, Breath, // these go on and on
        Step1, Step2, Step3, Rustle1, Rustle2, Claw1, Claw2, Moo1, Moo2, Bawl, Rip, Gulp, Tag, Weak, Descend, Landed,
        Hide, Pump, Shot, Click, Knob, Zap, Tug, Free, Tumble, Leap, Ray, RayHit, Fizz, Pulse, Search, Empty, Grab, Shriek, Fall, Call, Ear, No, Heart, Tick,
        Aboard, Away, Rooster,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class TakenSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)FarmNoise.Count];
        static readonly Queue<KeyValuePair<FarmNoise, Samples>> made = new Queue<KeyValuePair<FarmNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(FarmNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)FarmNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Taken sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)FarmNoise.Count) return;
                Samples samples = null;
                try { samples = FarmSynth.Make((FarmNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<FarmNoise, Samples>((FarmNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<FarmNoise, Samples> one;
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
    public static class FarmSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        public static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;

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

        public static Samples Make(FarmNoise noise)
        {
            var hiss = new Hiss(131 + (int)noise * 23);
            Filter a, b, c;
            float p = 0, q = 0, r = 0;
            switch (noise)
            {
                case FarmNoise.Night: case FarmNoise.Chase: return new FarmMusic(noise).Made;

                // ---- Loops
                case FarmNoise.Crickets: // three of them that can't agree, and the wind in the corn
                    a = new Filter(620, 0.6f); b = new Filter(5200, 0.7f);
                    return Round(7f, 0.5f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        float Chirp(float every, float late, float hz, int times)
                        {
                            float k = (t + late) % every, on = 0;
                            for (int i = 0; i < times; i++) { float d = k - i * 0.034f; if (d > 0 && d < 0.026f) on = Sin(d / 0.052f); }
                            return on * (Sin(hz * t) + 0.3f * Sin(hz * 2.01f * t));
                        }
                        float wind = 0.5f + 0.5f * Sin(t / 7f);
                        return Chirp(0.875f, 0.1f, 4310, 4) * 0.20f + Chirp(0.7f, 0.43f, 4720, 3) * 0.13f + Chirp(1.4f, 0.8f, 3890, 6) * 0.10f + a.Low * (0.16f + 0.20f * wind * wind) + b.Band * 0.05f * wind;
                    });
                case FarmNoise.Engine: // it turns, whatever it is
                    a = new Filter(420, 1.4f);
                    return Round(4f, 0.8f, t =>
                    {
                        float turn = 6.5f * t, wob = 0.5f + 0.5f * Sin(turn);
                        if ((int)(t * Rate) % 64 == 0) a.Tune(300 + 520 * wob, 2.2f);
                        a.Run(Saw(55 * t) + Saw(55.5f * t + 0.3f) + 0.6f * Saw(110.25f * t));
                        return a.Low * 0.45f * (0.65f + 0.35f * wob) + Sin(41.25f * t) * 0.40f + (Sin(440 * t + 2.2f * Sin(turn)) + Sin(660.5f * t + 1.7f * Sin(turn + 0.3f))) * 0.09f * (0.4f + 0.6f * wob);
                    });
                case FarmNoise.Beam: // the air standing on end
                    a = new Filter(1800, 3); b = new Filter(260, 1.1f);
                    return Round(2f, 0.85f, t =>
                    {
                        float up = t * 3 % 1;
                        float w = hiss.Next();
                        if ((int)(t * Rate) % 64 == 0) a.Tune(700 + 2300 * up, 3.4f);
                        a.Run(w); b.Run(Saw(73.5f * t) + Saw(74 * t));
                        float ring = 0;
                        for (int i = 0; i < 4; i++) { float k = (t * 1.5f + i * 0.25f) % 1; ring += Sin(220 * (float)Math.Pow(2, 2 * k) * t * 0.5f) * Sin(k * 0.5f) * 0.12f; }
                        return a.Band * 0.45f + b.Low * 0.35f + ring + (Sin(587.5f * t) + Sin(591 * t)) * 0.10f;
                    });
                case FarmNoise.Radio: // half a tune on a banjo, through a very small loudspeaker
                {
                    int[] tune = { 67, 71, 74, 79, 74, 71, 67, 71, 74, 79, 83, 79, 74, 71, 69, 72, 76, 81, 76, 72, 69, 72, 74, 78, 81, 78, 74, 71, 67, 74, 67, 62 };
                    a = new Filter(1500, 1.1f); b = new Filter(3000, 0.7f); c = new Filter(520, 0.8f);
                    return Round(tune.Length * 0.14f, 0.85f, t =>
                    {
                        float v = 0;
                        for (int back = 0; back < 3; back++)
                        {
                            int i = (int)(t / 0.14f) - back;
                            float k = t - i * 0.14f;
                            if (i < 0) i += tune.Length;
                            float hz = Hz(tune[i % tune.Length]);
                            v += (Sin(hz * k) + 0.7f * Sin(hz * 2.003f * k) * Exp(-k * 7) + 0.6f * Sin(hz * 3.01f * k) * Exp(-k * 12) + 0.4f * Sin(hz * 5.03f * k) * Exp(-k * 20)) * Exp(-k * 6.5f) * Clamp01(k * 900);
                        }
                        float beat = t % 0.56f, thump = Sin(98 * beat) * Exp(-beat * 9) * 1.1f;
                        a.Run(Drive((v + thump) * 1.3f)); b.Run(a.Band * 1.4f + a.Low * 0.25f + hiss.Next() * 0.05f); c.Run(b.Low);
                        return c.High;
                    });
                }
                case FarmNoise.Tractor: // two cylinders, more or less in turn
                    a = new Filter(180, 1.6f); b = new Filter(900, 0.9f);
                    return Round(2f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 2; i++)
                        {
                            float k = (t * 6 + (i == 0 ? 0 : 0.42f)) % 1 / 6f;
                            v += (Sin((52 + 9 * i) * k) * 1.5f + w * 0.7f * Exp(-k * 60)) * Exp(-k * 26) * (i == 0 ? 1 : 0.72f);
                        }
                        a.Run(v + w * 0.10f); b.Run(v * 0.8f + w * 0.12f);
                        return Drive(a.Low * 1.6f + b.Low * 0.8f) + (Sin(174 * t) * 0.05f + b.Band * 0.12f);
                    });
                case FarmNoise.Tv: // snow, and somebody still reading the news in it
                    a = new Filter(3400, 0.6f); b = new Filter(640, 5); c = new Filter(1350, 6);
                    return Round(3.2f, 0.7f, t =>
                    {
                        float w = hiss.Next(), syl = t * 5 % 1, which = (float)Math.Floor(t * 5), on = Clamp01(syl * 9) * Clamp01((0.8f - syl) * 7) * (which % 8 == 7 || which % 8 == 3 ? 0 : 1);
                        if ((int)(t * Rate) % 128 == 0) { b.Tune(420 + 260 * Clamp01(Sin(which * 0.37f) + 0.5f), 5); c.Tune(1050 + 700 * Clamp01(Sin(which * 0.23f) + 0.4f), 6); }
                        p += (112 + 16 * Sin(which * 0.31f) - 14 * syl) / Rate;
                        float voice = Saw(p) * on;
                        a.Run(w); b.Run(voice); c.Run(voice);
                        return a.Band * 0.42f + (b.Band * 1.3f + c.Band * 0.8f) * 0.75f + Sin(120 * t) * 0.05f;
                    });
                case FarmNoise.Breath: // running for it
                    a = new Filter(1500, 1.3f); b = new Filter(760, 1.3f);
                    return Round(2.4f, 0.6f, t =>
                    {
                        float k = t % 0.6f, w = hiss.Next(), into = Clamp01(k * 12) * Clamp01((0.24f - k) * 12), out_ = Clamp01((k - 0.28f) * 14) * Clamp01((0.57f - k) * 7);
                        a.Run(w); b.Run(w);
                        return a.Band * into * 0.8f + (b.Band * 1.2f + a.Band * 0.3f) * out_;
                    });

                // ---- Feet
                case FarmNoise.Step1: case FarmNoise.Step2: case FarmNoise.Step3: // boots on dry dirt
                {
                    int n = noise - FarmNoise.Step1;
                    a = new Filter(300 + 50 * n, 1.2f); b = new Filter(1900 + 420 * n, 1);
                    return One(0.34f, 0.8f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((82 - 5 * n) * t) * Exp(-t * 42) * 1.1f + a.Band * Exp(-t * 32) * 1.5f + b.Band * (Exp(-t * 46) * 0.5f + (t > 0.07f ? Exp(-(t - 0.07f) * 36) * 0.32f : 0)); });
                }
                case FarmNoise.Rustle1: case FarmNoise.Rustle2: // dry leaves
                {
                    int n = noise - FarmNoise.Rustle1;
                    a = new Filter(3600 + 700 * n, 0.9f); b = new Filter(1500, 1.2f);
                    return One(0.6f, 0.7f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        for (int i = 0; i < 5; i++) { float k = t - i * (0.055f + 0.016f * n) - 0.02f * ((i * 7 + n) % 3); if (k > 0) v += Clamp01(k * 160) * Exp(-k * (26 + 5 * i)) * (1 - i * 0.13f); }
                        a.Run(w * v); b.Run(w * v);
                        return a.Band * 1.1f + a.High * 0.35f + b.Band * 0.5f;
                    });
                }
                case FarmNoise.Claw1: case FarmNoise.Claw2: // soft, and with too many joints
                {
                    int n = noise - FarmNoise.Claw1;
                    a = new Filter(520 + 90 * n, 3); b = new Filter(2700 - 300 * n, 9);
                    return One(0.4f, 0.75f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        for (int i = 0; i < 3; i++) { float k = t - i * 0.045f - 0.03f; if (k > 0) v += b.Band * Exp(-k * 120) * (0.9f - 0.2f * i); }
                        return Sin((64 + 7 * n) * t) * Exp(-t * 24) * 1.2f + a.Band * Exp(-t * 24) + v * 1.2f;
                    });
                }

                // ---- Cows
                case FarmNoise.Moo1: case FarmNoise.Moo2: case FarmNoise.Bawl:
                {
                    int n = noise - FarmNoise.Moo1;
                    float seconds = n == 2 ? 1.5f : 1.7f + 0.3f * n;
                    a = new Filter(300, 3); b = new Filter(800, 4); c = new Filter(2300, 3);
                    return One(seconds, 0.9f, t =>
                    {
                        float k = t / seconds, open = Clamp01((k - 0.12f) * 5) * Clamp01((1.05f - k) * 2.2f);
                        // The one that goes up in the beam has never been so surprised.
                        float hz = n == 2 ? 150 + 330 * k * k + 14 * Sin(6 * t) : (n == 0 ? 118 : 96) * (0.86f + 0.26f * Clamp01(k * 4) - 0.20f * k * k) + 2.5f * Sin(5.2f * t);
                        p += hz / Rate;
                        if ((int)(t * Rate) % 64 == 0) { a.Tune(Mix(230, n == 2 ? 620 : 430, open), 3); b.Tune(Mix(620, n == 2 ? 1350 : 980, open), 4); }
                        float voice = Drive((Saw(p) + 0.5f * Sin(p) + 0.12f * hiss.Next()) * 1.3f);
                        a.Run(voice); b.Run(voice * open); c.Run(voice * open);
                        return (a.Band * 1.2f + a.Low * 0.25f + b.Band * 0.8f + c.Band * 0.12f) * Clamp01(t * 9) * Clamp01((seconds - t) * 4);
                    });
                }

                // ---- From above
                case FarmNoise.Rip: // a roof lets go: nails, then boards
                    a = new Filter(700, 1.2f); b = new Filter(2400, 3); c = new Filter(150, 0.9f);
                    return One(2.3f, 1f, t =>
                    {
                        float w = hiss.Next(), crack = 0;
                        for (int i = 0; i < 11; i++) { float k = t - 0.05f * i - 0.018f * (i * 5 % 4) - (i > 7 ? 0.35f : 0); if (k > 0) crack += Exp(-k * 48) * (0.6f + 0.13f * (i * 3 % 5)); }
                        a.Run(w * (crack + 0.3f * Exp(-t * 2.2f))); b.Run(w * crack); c.Run(w);
                        q += (95 + 60 * Sin(2.7f * t) + 160 * Clamp01(t * 1.3f)) / Rate;
                        return Drive((a.Band * 2 + b.Band * 1.4f + c.Low * 2.6f * Exp(-t * 3) + Sin(52 * t) * Exp(-t * 10) * 1.4f) * 1.3f) + Drive(Saw(q) * 1.2f) * 0.24f * Clamp01((0.7f - t) * 5) * Clamp01(t * 20);
                    });
                case FarmNoise.Gulp: // and up it goes
                    a = new Filter(500, 4);
                    return One(0.9f, 0.85f, t => { a.Tune(260 + 2600 * t * t * 1.4f, 4.5f); a.Run(hiss.Next()); p += (90 + 720 * t * t) / Rate; float on = Clamp01(t * 5) * Clamp01((0.72f - t) * 14); return (a.Band * 1.3f + Sin(p) * 0.6f) * on + (t > 0.7f ? Sin(140 * (t - 0.7f)) * Exp(-(t - 0.7f) * 26) * 1.5f : 0); });
                case FarmNoise.Tag:
                    a = new Filter(2600, 2);
                    return One(0.7f, 0.75f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 60) * 1.6f + Sin(130 * t) * Exp(-t * 30) + (t > 0.14f ? Sin(1318 * t) * Exp(-(t - 0.14f) * 22) * 0.7f : 0) + (t > 0.3f ? Sin(1760 * t) * Exp(-(t - 0.3f) * 14) * 0.7f : 0); });
                case FarmNoise.Weak:
                    return One(1.1f, 0.55f, t => { float k = t % 0.36f; return (Sin(622 * t) + 0.4f * Sin(1244 * t)) * Clamp01(k * 90) * Clamp01((0.2f - k) * 40) * (t < 1.0f ? 1 : 0); });
                case FarmNoise.Descend: // down through every note there is
                    a = new Filter(900, 0.8f);
                    return One(3f, 0.9f, t =>
                    {
                        float k = t / 3f, wob = Sin((9 - 6 * k) * t);
                        p += (620 * Exp(-k * 2.6f) + 46 + 24 * wob * (1 - k)) / Rate; q += (930 * Exp(-k * 2.6f) + 69 + 30 * wob * (1 - k)) / Rate;
                        a.Run(hiss.Next());
                        return (Drive((Sin(p) + 0.6f * Sin(q) + 0.3f * Saw(p * 0.5f)) * 1.3f) * 0.7f + a.Low * (0.2f + 0.9f * k * k)) * Clamp01(t * 6) * Clamp01((3f - t) * 5);
                    });
                case FarmNoise.Landed:
                    a = new Filter(220, 0.9f); b = new Filter(3300, 0.8f);
                    return One(2.2f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin((58 - 14 * t) * t) * Exp(-t * 6) * 1.9f + a.Low * Exp(-t * 5) * 2.8f) * 1.4f) + b.Band * Clamp01((t - 0.25f) * 6) * Exp(-(t - 0.25f) * 2.6f) * 0.42f; });

                // ---- The farmer
                case FarmNoise.Hide: // straw, a lid, cloth: whatever is there
                    a = new Filter(2200, 0.8f); b = new Filter(420, 1.6f);
                    return One(0.75f, 0.7f, t => { float w = hiss.Next(); a.Tune(2700 - 1500 * t, 0.8f); a.Run(w); b.Run(w); return a.Band * Clamp01(t * 22) * Exp(-t * 6) * (0.7f + 0.3f * Sin(17 * t)) + (t > 0.36f ? (b.Band * 1.6f + Sin(104 * t)) * Exp(-(t - 0.36f) * 28) : 0); });
                case FarmNoise.Pump: // broken open and snapped shut
                    a = new Filter(2100, 3); b = new Filter(5000, 2);
                    return One(0.7f, 0.85f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        foreach (float at in new[] { 0f, 0.11f, 0.38f }) if (t > at) { float k = t - at; v += (a.Band * 1.8f + b.Band * 0.6f) * Exp(-k * 62) + (Sin(610 * k) * 0.4f + Sin(1490 * k) * 0.25f + Sin(170 * k) * 0.9f) * Exp(-k * 38); }
                        return v;
                    });
                case FarmNoise.Shot: // both the bang and what the fields make of it
                    a = new Filter(1300, 0.7f); b = new Filter(190, 0.8f); c = new Filter(620, 0.7f);
                    return One(3f, 1f, t =>
                    {
                        float w = hiss.Next(), far = 0;
                        foreach (float at in new[] { 0.21f, 0.39f, 0.63f, 0.98f }) if (t > at) far += Clamp01((t - at) * 60) * Exp(-(t - at) * 6) * (1.05f - at);
                        a.Run(w); b.Run(w); c.Run(w * far);
                        return Drive((w * Exp(-t * 90) * 1.6f + a.Low * Exp(-t * 17) * 3.2f + b.Low * Exp(-t * 6) * 5 + Sin((66 - 20 * t) * t) * Exp(-t * 12) * 1.8f) * 1.8f) + c.Low * 0.55f;
                    });
                case FarmNoise.Click:
                    a = new Filter(2800, 5);
                    return One(0.12f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 150) * 1.7f + Sin(1250 * t) * Exp(-t * 90) * 0.4f; });
                case FarmNoise.Knob:
                    a = new Filter(1500, 4);
                    return One(0.3f, 0.7f, t => { a.Run(hiss.Next()); float v = a.Band * Exp(-t * 120) + Sin(240 * t) * Exp(-t * 60); if (t > 0.1f) v += (a.Band * 1.4f + Sin(420 * t) * 0.4f) * Exp(-(t - 0.1f) * 90); return v; });
                case FarmNoise.Zap: // the wrong wire
                    a = new Filter(3000, 0.8f);
                    return One(0.55f, 0.85f, t => { float w = hiss.Next(), on = (w > 0.1f ? 1 : 0.35f) * (Sin(47 * t) + 0.5f * Sin(113 * t) > -0.2f ? 1 : 0.1f); a.Run(w * on); return (a.Band * 0.8f + a.High * 0.4f + Drive(Saw(100 * t) * 3) * 0.45f * on) * Clamp01(t * 300) * Exp(-t * 6); });
                case FarmNoise.Tug: // cloth, and somebody meaning it
                    a = new Filter(1300, 1.1f); b = new Filter(560, 4);
                    return One(0.3f, 0.7f, t => { float w = hiss.Next(); a.Run(w); p += (175 - 160 * t) / Rate; b.Run(Saw(p) * Clamp01(t * 40) * Exp(-t * 15)); return a.Band * Clamp01(t * 50) * Exp(-t * 17) + b.Band * 0.9f; });
                case FarmNoise.Free:
                    a = new Filter(480, 1.3f); b = new Filter(2600, 1);
                    return One(0.7f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin((120 - 80 * t) * t) * Exp(-t * 15) * 1.6f + a.Band * Exp(-t * 18) * 2) * 1.3f) + b.Band * Clamp01((t - 0.06f) * 20) * Exp(-(t - 0.06f) * 9) * 0.6f; });
                case FarmNoise.Tumble:
                    a = new Filter(330, 1.2f); b = new Filter(1700, 1);
                    return One(0.6f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin(72 * t) * Exp(-t * 18) * 1.4f + a.Band * Exp(-t * 18) * 1.5f + (t > 0.13f ? (a.Band + b.Band * 0.4f) * Exp(-(t - 0.13f) * 22) : 0); });

                // ---- The other one
                case FarmNoise.Leap: // a breath through the wrong kind of throat
                    a = new Filter(1300, 6); b = new Filter(2500, 7);
                    return One(0.7f, 0.85f, t =>
                    {
                        float w = hiss.Next(), rattle = 0.4f + 0.6f * Clamp01(Sin(38 * t) * 2);
                        if ((int)(t * Rate) % 32 == 0) { a.Tune(900 + 1500 * Clamp01(t * 5) - 900 * t, 6); b.Tune(2100 + 1200 * Clamp01(t * 5) - 700 * t, 7); }
                        p += (310 + 260 * Clamp01(t * 6) - 220 * t) / Rate;
                        float throat = w * 0.8f + Saw(p) * 0.7f;
                        a.Run(throat); b.Run(throat);
                        return (a.Band * 1.2f + b.Band) * rattle * Clamp01(t * 30) * Clamp01((0.7f - t) * 4);
                    });
                case FarmNoise.Ray:
                    a = new Filter(1900, 1);
                    return One(0.6f, 0.85f, t => { a.Run(hiss.Next()); p += (1700 * Exp(-t * 11) + 160 + 70 * Sin(31 * t)) / Rate; q += (2540 * Exp(-t * 11) + 242) / Rate; return (Drive(Sin(p) * 1.8f) + 0.5f * Sin(q)) * Exp(-t * 5) * Clamp01(t * 200) + a.Band * Exp(-t * 40) * 0.8f; });
                case FarmNoise.RayHit:
                    a = new Filter(2600, 0.8f);
                    return One(1f, 0.95f, t => { float w = hiss.Next(); a.Run(w); p += (170 + 90 * Sin(23 * t) + 60 * Sin(61 * t)) / Rate; return Drive((Saw(p) + 0.6f * Saw(p * 2.02f)) * 1.8f) * 0.6f * Exp(-t * 3.2f) + a.Band * (0.4f + 0.6f * Clamp01(Sin(29 * t) * 3)) * Exp(-t * 4) + Sin(84 * t) * Exp(-t * 18) * 1.3f; });
                case FarmNoise.Fizz:
                    a = new Filter(3800, 1.2f);
                    return One(0.4f, 0.6f, t => { a.Run(hiss.Next()); p += (900 * Exp(-t * 9) + 90) / Rate; return a.Band * Exp(-t * 13) + Sin(p) * Exp(-t * 14) * 0.7f; });
                case FarmNoise.Pulse: // it goes out, and you can hear it come back
                    return One(1.8f, 0.85f, t =>
                    {
                        p += (48 + 210 * Exp(-t * 6)) / Rate;
                        float ring = 0;
                        for (int i = 0; i < 4; i++) { float k = t - 0.12f - i * 0.3f; if (k > 0) ring += (Sin(1046 * k) + 0.6f * Sin(1396 * k)) * Exp(-k * 9) * (0.34f - 0.07f * i) * Clamp01(k * 80); }
                        return Drive(Sin(p) * 2) * Exp(-t * 3.4f) + ring;
                    });
                case FarmNoise.Search:
                    a = new Filter(1700, 1); b = new Filter(480, 2);
                    return One(0.85f, 0.75f, t => { float w = hiss.Next(), v = 0; for (int i = 0; i < 5; i++) { float k = t - i * 0.16f; if (k > 0) v += Clamp01(k * 70) * Exp(-k * 17); } a.Run(w * v); b.Run(w * v); return a.Band * 1.1f + b.Band * 0.9f + Sin(96 * t) * v * 0.25f; });
                case FarmNoise.Empty:
                    a = new Filter(420, 1.6f);
                    return One(0.6f, 0.7f, t => { a.Run(hiss.Next()); p += (190 - 110 * Clamp01(t * 3)) / Rate; return a.Band * Exp(-t * 24) * 1.6f + Drive(Sin(p) * 1.6f) * Clamp01(t * 30) * Exp(-t * 7) * 0.6f; });
                case FarmNoise.Grab: // strings all at once, and the ground
                    a = new Filter(300, 1.1f);
                    return One(2f, 1f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 466.2f, 493.9f, 698.5f, 739.99f, 987.8f, 1046.5f }) v += Sin(hz * t + Sin(6.7f * t) * 0.3f) + 0.5f * Sin(hz * 2 * t) + 0.33f * Sin(hz * 3 * t);
                        a.Run(hiss.Next());
                        return Drive(v * 0.36f) * Clamp01(t * 150) * (Exp(-t * 2.4f) + 0.7f * Exp(-t * 15)) + Drive((Sin(56 * t) * Exp(-t * 9) + a.Band * Exp(-t * 16)) * 2);
                    });
                case FarmNoise.Shriek: case FarmNoise.Fall: // light in those eyes, or lead in that chest
                {
                    bool fall = noise == FarmNoise.Fall;
                    a = new Filter(1500, 5); b = new Filter(3100, 6);
                    return One(fall ? 1.4f : 0.9f, 0.95f, t =>
                    {
                        float w = hiss.Next(), k = fall ? t / 1.4f : t / 0.9f, shake = Sin((fall ? 13 : 27) * t);
                        if ((int)(t * Rate) % 32 == 0) { a.Tune(1500 - 700 * k + 260 * shake, 5); b.Tune(3000 - 1300 * k + 420 * shake, 6); }
                        p += ((fall ? 780 : 940) * (1 - 0.62f * k) + 120 * shake) / Rate; q += ((fall ? 1130 : 1390) * (1 - 0.6f * k) - 90 * shake) / Rate;
                        float throat = Saw(p) + 0.8f * Saw(q) + 0.5f * w;
                        a.Run(throat); b.Run(throat);
                        return Drive((a.Band * 1.2f + b.Band) * 1.2f) * Clamp01(t * 60) * Clamp01((1 - k) * 2.4f) + (fall && t > 0.3f ? Sin(66 * t) * Exp(-(t - 0.3f) * 14) * 1.4f : 0);
                    });
                }
                case FarmNoise.Call: // the tracker
                    return One(0.9f, 0.6f, t => (Sin(1480 * t) + 0.35f * Sin(2960 * t)) * Exp(-t * 9) + (t > 0.16f ? Sin(1975 * t) * Exp(-(t - 0.16f) * 7) * 0.9f : 0));
                case FarmNoise.Ear: // it has heard something
                    a = new Filter(1900, 9);
                    return One(0.4f, 0.5f, t => { a.Tune(1500 + 1700 * t, 9); a.Run(hiss.Next()); return (a.Band + Sin((820 + 900 * t) * t) * 0.35f) * Clamp01(t * 25) * Exp(-t * 11) * (0.5f + 0.5f * Clamp01(Sin(33 * t) * 3)); });
                case FarmNoise.No:
                    return One(0.26f, 0.45f, t => Drive(Sin(147 * t) * 3) * (t % 0.13f < 0.085f ? 1 : 0) * Clamp01((0.26f - t) * 30));
                case FarmNoise.Heart:
                    return One(0.5f, 0.95f, t => Beat(t, 58) + (t > 0.17f ? Beat(t - 0.17f, 47) * 0.72f : 0));
                case FarmNoise.Tick:
                    return One(0.09f, 0.5f, t => (Sin(1750 * t) * 0.8f + Sin(3100 * t) * 0.4f) * Exp(-t * 75));

                // ---- The end
                case FarmNoise.Aboard: // up, up, and shut
                    a = new Filter(1200, 2);
                    return One(3.2f, 0.95f, t =>
                    {
                        float k = Clamp01(t / 2.1f), v = 0;
                        for (int i = 0; i < 5; i++) { float up = (k * 2 + i * 0.2f) % 1; v += Sin(Hz(50 + 36 * up) * t) * Sin(up * 0.5f) * 0.3f; }
                        a.Tune(400 + 2600 * k, 2); a.Run(hiss.Next());
                        return (v + a.Band * 0.4f * k) * Clamp01((2.2f - t) * 8) * Clamp01(t * 4) + (t > 2.15f ? Drive(Sin(48 * (t - 2.15f)) * 2) * Exp(-(t - 2.15f) * 6) + (Sin(311 * t) + Sin(370 * t) + Sin(466 * t) + Sin(622 * t)) * 0.13f * Exp(-(t - 2.15f) * 2.6f) : 0);
                    });
                case FarmNoise.Away: // the wrong hands on the stick, and a banjo
                {
                    int[] tune = { 62, 67, 71, 74, 79, 78, 79, 83, 86 };
                    a = new Filter(700, 0.8f);
                    return One(3.2f, 0.9f, t =>
                    {
                        p += (70 + 240 * Clamp01(t * 0.5f) + 60 * Sin(2.6f * t) + 26 * Sin(7.1f * t)) / Rate;
                        a.Run(hiss.Next());
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float k = t - 0.35f - i * 0.13f; if (k > 0) v += Pluck(Hz(tune[i]), k); }
                        return Drive((Sin(p) + 0.5f * Saw(p * 0.5f)) * 1.2f) * 0.42f * Clamp01(t * 5) * Clamp01((3.2f - t) * 2) + a.Low * 0.35f * Exp(-t) + v * 0.55f;
                    });
                }
                case FarmNoise.Rooster: // never so welcome
                    a = new Filter(1400, 3); b = new Filter(2700, 4);
                    return One(2.6f, 0.85f, t =>
                    {
                        float hz = 0, on = 0;
                        void Crow(float from, float till, float h0, float h1, float h2) { if (t < from || t > till) return; float k = (t - from) / (till - from); hz = k < 0.5f ? Mix(h0, h1, k * 2) : Mix(h1, h2, k * 2 - 1); on = Clamp01(k * 12) * Clamp01((1 - k) * 5); }
                        Crow(0.05f, 0.24f, 430, 560, 520); Crow(0.30f, 0.46f, 560, 640, 600); Crow(0.52f, 0.78f, 640, 830, 760); Crow(0.84f, 2.1f, 760, 900, 480);
                        p += (hz + 14 * Sin(11 * t)) / Rate;
                        float voice = Drive((Saw(p) + 0.5f * Saw(p * 1.5f) + 0.25f * hiss.Next()) * 1.4f) * on;
                        a.Run(voice); b.Run(voice);
                        float birds = 0;
                        for (int i = 0; i < 6; i++) { float k = t - 1.1f - i * 0.21f; if (k > 0 && k < 0.13f) birds += Sin((3100 + 420 * (i % 3) + 900 * k * 7 * (i % 2 == 0 ? 1 : -1)) * k) * Sin(k / 0.26f) * 0.14f; }
                        return a.Band * 1.1f + b.Band * 0.8f + birds;
                    });
            }
            return One(0.05f, 0.01f, t => r);

            float Beat(float t, float hz) => Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 34)) * 0.4f) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
            float Pluck(float hz, float k) => (Sin(hz * k) + 0.7f * Sin(hz * 2.003f * k) * Exp(-k * 7) + 0.6f * Sin(hz * 3.01f * k) * Exp(-k * 12) + 0.35f * Sin(hz * 5.03f * k) * Exp(-k * 20)) * Exp(-k * 5) * Clamp01(k * 900);
        }
    }

    /// <summary>
    /// The music: eight bars in D minor at 100 beats a minute, in two layers that fit on top of each other. Night is a drone, a
    /// theremin and a banjo that has lost its nerve; Chase puts a bass, drums and stabbing brass under it.
    /// </summary>
    sealed class FarmMusic
    {
        const int Rate = 32000, Step = 4800, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 38, 38, 34, 34, 43, 43, 45, 37 }, Thirds = { 3, 3, 4, 4, 3, 3, 4, 3 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(77);
        public readonly Samples Made;

        public FarmMusic(FarmNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == FarmNoise.Night) Night(bar * Bar, bar); else Chase(bar * Bar, bar);
            if (layer == FarmNoise.Night) Theremin();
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

        /// <summary>Two saws a little apart through a filter that opens and shuts slowly.</summary>
        void Pad(int at, int length, int note, float loud, float dark, float bright, float pan)
        {
            float hz = FarmSynth.Hz(note);
            var f = new Filter(dark, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length, edge = Math.Min(1, i / 9000f) * Math.Min(1, (length - i) / 9000f);
                if (i % 64 == 0) f.Tune(dark + (bright - dark) * (float)Math.Sin(k * Math.PI), 0.9f, Rate);
                f.Run(FarmSynth.Saw(hz * t) + FarmSynth.Saw(hz * 1.0047f * t + 0.4f) + 0.5f * FarmSynth.Saw(hz * 0.5f * t));
                Put(at + i, f.Low * 0.3f * loud * edge, pan, 0.4f);
            }
        }

        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = FarmSynth.Hz(note);
            for (int i = 0; i < Rate; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.75f * Synth.Sin(hz * 2.003f * t) * Exp(-t * 7) + 0.6f * Synth.Sin(hz * 3.01f * t) * Exp(-t * 12) + 0.3f * Synth.Sin(hz * 5.03f * t) * Exp(-t * 20)) * Exp(-t * 5) * loud * Math.Min(1, i / 30f) * Math.Min(1, (Rate - i) / 2000f), pan, 0.55f);
            }
        }

        void Bass(int at, int note, float loud, float bright)
        {
            float hz = FarmSynth.Hz(note);
            var f = new Filter(300, 1.6f, Rate);
            int n = Step * 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(170 + bright * Exp(-t * 13), 1.7f, Rate);
                f.Run(FarmSynth.Saw(hz * t) * 0.7f + Synth.Sin(hz * t) * 0.8f);
                Put(at + i, f.Low * loud * Exp(-t * 5) * Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 400f), 0.5f, 0.08f);
            }
        }

        void Drum(int at, float loud) { for (int i = 0; i < Rate / 2; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(45 * t + 2.2f * (1 - Exp(-t * 36))) * 1.9f) * Exp(-t * 8) * loud, 0.5f, 0.1f); } }

        void Snare(int at, float loud)
        {
            var f = new Filter(1900, 0.8f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 20) + Synth.Sin(186 * t) * Exp(-t * 26) * 0.8f) * loud, 0.55f, 0.35f); }
        }

        /// <summary>Three horns that don't like what they see.</summary>
        void Brass(int at, int length, int note, int third, float loud)
        {
            foreach (int up in new[] { 0, third, 6 })
            {
                float hz = FarmSynth.Hz(note + up);
                var f = new Filter(500, 1, Rate);
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate, on = Math.Min(1, i / 500f) * Math.Min(1, (length - i) / 2500f);
                    if (i % 32 == 0) f.Tune(420 + 2300 * Exp(-t * 7), 1.1f, Rate);
                    f.Run(FarmSynth.Saw(hz * t) + FarmSynth.Saw(hz * 1.006f * t));
                    Put(at + i, f.Low * loud * on * (0.4f + 0.6f * Exp(-t * 5)), 0.3f + 0.07f * up, 0.5f);
                }
            }
        }

        void Night(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            Pad(at, Bar + 6000, root, 0.80f, 140, 460, 0.5f);
            Pad(at, Bar + 6000, root + 7, 0.30f, 170, 620, 0.3f);
            if (bar % 2 == 1) Pad(at, Bar + 6000, root + 12 + third, 0.20f, 220, 800, 0.7f);
            // A phrase every other bar, and then it thinks better of it.
            if (bar % 2 == 0)
            {
                int[] notes = { 24, 24 + third, 31, 36, 31 }, when = { 0, 3, 4, 6, 10 };
                for (int k = 0; k < (bar % 4 == 0 ? 5 : 3); k++) Pluck(at + when[k] * Step, root + notes[k], 0.17f, 0.62f);
            }
            else if (bar % 4 == 3) Pluck(at + 12 * Step, root + 12, 0.13f, 0.35f);
        }

        /// <summary>One long voice that slides from note to note, because it has no other way of getting there.</summary>
        void Theremin()
        {
            float[] note = { 74, 77, 76, 74, 70, 69, 70, 74, 79, 77, 82, 81, 76, 73, 73, 69 }; // two to a bar
            float at = note[note.Length - 1], phase = 0, loud = 0;
            int half = Bar / 2;
            for (int i = 0; i < Length; i++)
            {
                int n = i / half;
                float k = (i % half) / (float)half, t = (float)i / Rate, want = n % 8 >= 6 ? 0.25f : 1f; // it draws breath at the end of the line
                at += (note[n] - at) * 0.00022f;
                loud += (want - loud) * 0.00008f;
                phase += FarmSynth.Hz(at + 0.35f * Math.Min(1, k * 3) * Synth.Sin(5.6f * t)) / Rate;
                Put(i, (Synth.Sin(phase) + 0.22f * Synth.Sin(phase * 2) + 0.07f * Synth.Sin(phase * 3)) * 0.105f * loud * Math.Min(1f, (Length - i) / 3200f), 0.42f, 0.9f);
            }
        }

        void Chase(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            for (int s = 0; s < 16; s += 2) Bass(at + s * Step, root + (s % 8 == 6 ? 7 : s % 4 == 2 ? 12 : 0) - (root > 42 ? 12 : 0), s % 4 == 0 ? 0.80f : 0.55f, 900 + 60 * s);
            foreach (int s in bar % 2 == 0 ? new[] { 0, 6, 8 } : new[] { 0, 6, 8, 11 }) Drum(at + s * Step, 0.9f);
            Snare(at + 4 * Step, 0.42f); Snare(at + 12 * Step, 0.46f);
            if (bar % 4 == 3) for (int s = 13; s < 16; s++) Snare(at + s * Step, 0.20f + 0.08f * (s - 13));
            var f = new Filter(7200, 0.8f, Rate);
            for (int s = 0; s < 16; s++)
                for (int i = 0; i < Rate / 12; i++) { f.Run(noise.Next()); Put(at + s * Step + i, f.High * (s % 4 == 2 ? 0.14f : 0.06f) * Exp(-(float)i / Rate * 62), 0.6f, 0.1f); }
            Brass(at, Step * 3, root + 12, third, 0.20f);
            if (bar % 2 == 1) { Brass(at + 10 * Step, Step * 2, root + 12, third, 0.17f); Brass(at + 13 * Step, Step * 3, root + 13, third, 0.21f); }
            // And here the banjo runs for its life.
            int[] roll = { 0, 7, 12, 12 + third, 7, 12, 12 + third, 19 };
            for (int s = 0; s < 16; s++) Pluck(at + s * Step, root + 24 + roll[s % 8], s % 4 == 0 ? 0.15f : 0.10f, 0.62f);
        }

        /// <summary>A valley at night.</summary>
        void Echo()
        {
            int[] taps = { 1693, 2311, 2957, 3769, 4591, 5701 };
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
                        damp[k] += (back - damp[k]) * 0.33f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.82f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.24f;
                    }
        }
    }
}
