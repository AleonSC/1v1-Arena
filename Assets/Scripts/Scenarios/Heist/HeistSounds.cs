using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Robbery
{
    /// <summary>What the robbery can sound like. The three of the music run side by side and are faded into each other.</summary>
    public enum HeistNoise
    {
        Sneak, Chase, Siren, // the music
        Hum, Bell, Cutting, Cranking, Hissing, Rising, Static,
        Heart, Step1, Step2, Step3, Boot1, Boot2, Boot3, Slide, GlassOut, Prize, Spotted, Zap, GrilleFall, GrilleSlam, GrilleUp,
        SmokePop, PowerDown, PowerUp, Dart, DartHit, DartWall, Lunge, Thud, Bang, Ringing, Cuffs, Clatter, Pick, Lockdown, DoorBurst, Blip, No, TickTock,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class HeistSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)HeistNoise.Count];
        static readonly Queue<KeyValuePair<HeistNoise, Samples>> made = new Queue<KeyValuePair<HeistNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(HeistNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)HeistNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Heist sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)HeistNoise.Count) return;
                Samples samples = null;
                try { samples = HeistSynth.Make((HeistNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<HeistNoise, Samples>((HeistNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<HeistNoise, Samples> one;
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
    public static class HeistSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>One sound of so many seconds: t in, a sample out. Made as loud as asked.</summary>
        public static Samples One(float seconds, float loud, Func<float, float> at)
        {
            var o = new float[(int)(Rate * seconds)];
            float peak = 1e-4f;
            for (int i = 0; i < o.Length; i++) { o[i] = at((float)i / Rate); peak = Math.Max(peak, Math.Abs(o[i])); }
            int fade = Math.Min(o.Length, Rate / 50);
            for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
            return new Samples(o);
        }

        /// <summary>The same, but its end runs into its start.</summary>
        public static Samples Round(float seconds, float loud, Func<float, float> at)
        {
            int n = (int)(Rate * seconds), fade = Rate / 4;
            var raw = new float[n + fade];
            float peak = 1e-4f;
            for (int i = 0; i < raw.Length; i++) { raw[i] = at((float)i / Rate); peak = Math.Max(peak, Math.Abs(raw[i])); }
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float v = raw[i];
                if (i < fade) { float k = (float)i / fade; v = v * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1 - k); }
                o[i] = v * loud / peak;
            }
            return new Samples(o);
        }

        public static Samples Make(HeistNoise noise)
        {
            var hiss = new Hiss(101 + (int)noise * 17);
            Filter a, b, c;
            float p = 0, q = 0, r = 0;
            switch (noise)
            {
                case HeistNoise.Sneak: case HeistNoise.Chase: case HeistNoise.Siren: return new HeistMusic(noise).Made;

                // ---- Loops
                case HeistNoise.Hum: // air conditioning and a transformer
                    a = new Filter(180, 0.7f); b = new Filter(900, 0.7f);
                    return Round(4f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.4f + b.Low * 0.16f + (Sin(100 * t) + Sin(50 * t) * 0.7f + Sin(300 * t) * 0.14f) * 0.09f; });
                case HeistNoise.Bell: // an electric bell and a two-tone horn, once a second
                    return Round(2f, 0.9f, t =>
                    {
                        float k = t % 0.055f, ring = Exp(-k * 34) * (Sin(2350 * t) + 0.6f * Sin(3130 * t) + 0.45f * Sin(4710 * t) + 0.3f * Sin(6240 * t));
                        float hz = t % 1f < 0.5f ? 622f : 466f, on = Clamp01(t % 0.5f * 60) * Clamp01((0.5f - t % 0.5f) * 40);
                        return ring * 0.34f + Drive((Sin(hz * t) + 0.5f * Sin(hz * 2.003f * t) + 0.35f * Sin(hz * 3.01f * t)) * 1.7f) * on * 0.5f;
                    });
                case HeistNoise.Cutting: // a hard wheel on glass
                    a = new Filter(3900, 14); b = new Filter(5600, 9); c = new Filter(1300, 3);
                    return Round(1.2f, 0.6f, t => { float w = hiss.Next() * (0.75f + 0.25f * Sin(5 * t)); a.Run(w); b.Run(w); c.Run(w); return a.Band * 1.7f + b.Band * 1.2f + c.Band * 0.35f + Sin(3920 * t + Sin(7.5f * t) * 1.5f) * 0.12f; });
                case HeistNoise.Cranking: // a crowbar and a door that doesn't want to
                    a = new Filter(420, 5); b = new Filter(1500, 7);
                    return Round(1.2f, 0.85f, t =>
                    {
                        float k = t % 0.3f, w = hiss.Next();
                        a.Run(w * (0.25f + Exp(-k * 22) * 1.6f)); b.Run(w * Exp(-k * 14));
                        return Drive(a.Band * 2.4f + b.Band * 1.4f + Sin(74 * t) * Exp(-k * 16) * 1.1f + Sin(610 * t + Sin(9 * t) * 3) * Exp(-k * 7) * 0.3f);
                    });
                case HeistNoise.Hissing:
                    a = new Filter(2600, 0.7f);
                    return Round(1.5f, 0.6f, t => { a.Run(hiss.Next()); return a.High * 0.5f + a.Band * 0.6f; });
                case HeistNoise.Rising: // a camera making up its mind; the pitch is turned up as it does
                    return Round(1f, 0.5f, t => (Sin(660 * t) + 0.5f * Sin(1320 * t) + 0.25f * Sin(1980 * t)) * (0.55f + 0.45f * Sin(12 * t)));
                case HeistNoise.Static:
                    a = new Filter(3000, 0.6f);
                    return Round(1.6f, 0.4f, t => { float w = hiss.Next(); a.Run(w); return a.Band * (0.4f + 0.6f * Clamp01(Sin(1.25f * t) * 3)) + Sin(120 * t) * 0.18f + Sin(15600 * t) * 0.02f; });

                // ---- The two of them
                case HeistNoise.Heart:
                    return One(0.5f, 0.95f, t => Beat(t, 58) + (t > 0.17f ? Beat(t - 0.17f, 47) * 0.72f : 0));
                case HeistNoise.Step1: case HeistNoise.Step2: case HeistNoise.Step3: // soft soles on marble
                    a = new Filter(520 + 90 * (noise - HeistNoise.Step1), 1.4f); b = new Filter(2600, 0.9f);
                    return One(0.16f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * Exp(-t * 46) * 1.3f + b.Band * Exp(-t * 90) * 0.5f + Sin(120 * t) * Exp(-t * 60) * 0.5f; });
                case HeistNoise.Boot1: case HeistNoise.Boot2: case HeistNoise.Boot3: // heels, keys and a big hall
                    a = new Filter(300 + 40 * (noise - HeistNoise.Boot1), 1.6f); b = new Filter(1900, 1.4f); c = new Filter(6200, 8f);
                    return One(0.5f, 0.9f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w); c.Run(w);
                        float room = Exp(-t * 9) * 0.10f;
                        return (Sin(88 * t) * Exp(-t * 40) * 1.2f + a.Band * Exp(-t * 34) * 1.4f + b.Band * Exp(-t * 75) * 0.8f) + (a.Band + b.Band * 0.5f) * room + c.Band * Exp(-Math.Abs(t - 0.07f) * 60) * 0.14f;
                    });
                case HeistNoise.Slide:
                    a = new Filter(1100, 0.9f);
                    return One(0.75f, 0.7f, t => { a.Tune(1700 - 1500 * t, 0.9f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30) * Exp(-t * 3.2f) + Sin(95 * t) * Exp(-t * 22) * 0.6f; });
                case HeistNoise.Lunge:
                    a = new Filter(700, 1.2f);
                    return One(0.5f, 0.85f, t => { a.Tune(400 + 2600 * t, 1.2f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 25) * Exp(-t * 6) + Sin((120 - 60 * t) * t) * Exp(-t * 14) * 0.7f; });
                case HeistNoise.Thud:
                    a = new Filter(260, 1.1f);
                    return One(0.4f, 0.85f, t => { a.Run(hiss.Next()); return Drive(Sin(70 * t - 30 * t * t) * Exp(-t * 15) * 1.5f + a.Band * Exp(-t * 24) * 1.4f); });

                // ---- Loot
                case HeistNoise.GlassOut: // a tap, a crack, and a round of glass coming away
                    a = new Filter(5200, 4);
                    return One(0.9f, 0.75f, t =>
                    {
                        a.Run(hiss.Next());
                        float k = Math.Max(0, t - 0.09f);
                        return Exp(-t * 90) * Sin(2100 * t) * 0.8f + (t > 0.09f ? (Sin(3140 * k) * Exp(-k * 9) + Sin(4530 * k) * Exp(-k * 12) * 0.7f + Sin(6970 * k) * Exp(-k * 18) * 0.5f + a.Band * Exp(-k * 28) * 1.2f) * 0.6f : 0);
                    });
                case HeistNoise.Prize: // something worth a million going into the bag
                    return One(1.3f, 0.7f, t => Note(t, 74, 0) + Note(t, 78, 0.08f) + Note(t, 81, 0.16f) + Note(t, 86, 0.24f) * 1.2f);
                case HeistNoise.Pick:
                    return One(0.6f, 0.6f, t => Note(t, 74, 0) + Note(t, 81, 0.07f));
                case HeistNoise.Clatter:
                    a = new Filter(2300, 5); b = new Filter(4100, 6);
                    return One(0.8f, 0.8f, t =>
                    {
                        float v = 0, w = hiss.Next();
                        a.Run(w); b.Run(w);
                        float[] hits = { 0, 0.13f, 0.23f, 0.30f, 0.35f, 0.385f };
                        for (int i = 0; i < hits.Length; i++) if (t > hits[i]) { float k = t - hits[i]; v += (Sin(1270 * k * (1 + i * 0.03f)) * 0.5f + Sin(2890 * k) * 0.35f + (a.Band + b.Band) * 0.6f) * Exp(-k * 38) * (1 - i * 0.14f); }
                        return v;
                    });

                // ---- The building
                case HeistNoise.Spotted: // strings all at once, sharp
                    return One(1.5f, 0.85f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 587.3f, 622.3f, 880f, 932.3f, 1244.5f }) v += Sin(hz * t + Sin(6.3f * t) * 0.35f) + 0.5f * Sin(hz * 2 * t) + 0.33f * Sin(hz * 3 * t);
                        return Drive(v * 0.42f) * Clamp01(t * 120) * (Exp(-t * 2.6f) + 0.6f * Exp(-t * 14)) + Sin(62 * t) * Exp(-t * 7) * 0.8f;
                    });
                case HeistNoise.Zap:
                    a = new Filter(2400, 1);
                    return One(0.5f, 0.7f, t => { a.Run(hiss.Next()); q += (1900 - 1500 * Clamp01(t * 3)) / Rate; return Drive(Sin(q + Sin(120 * t) * 0.6f) * 2) * Exp(-t * 8) * 0.7f + a.Band * Exp(-t * 20) * 0.6f; });
                case HeistNoise.GrilleFall: // chain running off a drum
                    a = new Filter(900, 3); b = new Filter(3100, 3);
                    return One(0.95f, 0.8f, t => { float w = hiss.Next(), k = t % 0.031f; a.Run(w * Exp(-k * 130)); b.Run(w * Exp(-k * 170)); return Drive(a.Band * 2.6f + b.Band * 1.9f + Sin(1480 * t) * Exp(-k * 160) * 0.3f) * Clamp01(t * 30) * (0.6f + 0.4f * t); });
                case HeistNoise.GrilleSlam:
                    a = new Filter(700, 2.4f); b = new Filter(2600, 3);
                    return One(1.5f, 1f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        return Drive((Sin(52 * t) * Exp(-t * 9) * 1.5f + a.Band * Exp(-t * 17) * 1.9f + b.Band * Exp(-t * 30) * 1.1f) * 1.4f)
                            + (Sin(417 * t) * 0.4f + Sin(683 * t) * 0.34f + Sin(1131 * t) * 0.25f + Sin(1873 * t) * 0.2f) * Exp(-t * 4.2f) * 0.55f;
                    });
                case HeistNoise.GrilleUp:
                    a = new Filter(1300, 4);
                    return One(1.1f, 0.5f, t => { float k = t % 0.06f; a.Run(hiss.Next() * Exp(-k * 80)); q += (78 + 34 * Clamp01(t * 3)) / Rate; return (Drive(Sin(q) * 2.4f) * 0.5f + a.Band) * Clamp01(t * 18) * Clamp01((1.1f - t) * 7); });
                case HeistNoise.SmokePop:
                    a = new Filter(500, 0.8f); b = new Filter(3400, 0.7f);
                    return One(1.8f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (Sin(80 * t) + a.Band * 1.6f) * Exp(-t * 26) + b.High * 0.5f * Clamp01(t * 20) * Exp(-t * 2.1f); });
                case HeistNoise.PowerDown: // every motor in the building running out
                    a = new Filter(700, 0.8f);
                    return One(1.9f, 0.95f, t =>
                    {
                        float hz = 230 * Exp(-t * 2.3f) + 16;
                        p += hz / Rate; q += hz * 1.51f / Rate;
                        a.Run(hiss.Next());
                        return Drive((Sin(p) + 0.7f * Sin(q) + 0.4f * Sin(p * 3)) * 1.3f) * Exp(-t * 1.5f) + (Sin(46 * t) * 1.4f + a.Band * 1.5f) * Exp(-t * 16);
                    });
                case HeistNoise.PowerUp:
                    a = new Filter(4200, 2);
                    return One(1.1f, 0.6f, t =>
                    {
                        p += (40 + 190 * Clamp01(t * 1.6f)) / Rate;
                        a.Run(hiss.Next());
                        float buzz = 0; // tubes catching
                        foreach (float at in new[] { 0.10f, 0.21f, 0.27f, 0.46f, 0.55f }) if (t > at) buzz += Exp(-(t - at) * 60);
                        return Drive(Sin(p) * 1.8f) * 0.5f * Clamp01(t * 3) * Clamp01((1.1f - t) * 4) + (a.Band * 0.8f + Sin(2900 * t) * 0.3f) * buzz * 0.7f;
                    });
                case HeistNoise.Lockdown: // the hall-sized one
                    a = new Filter(180, 1.1f);
                    return One(3.6f, 1f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 36.7f, 55f, 73.4f, 110f, 116.5f }) v += Saw(hz * (1 + 0.004f * Sin(4.7f * t)) * t) * 0.5f + Saw(hz * 1.006f * t) * 0.5f;
                        a.Tune(160 + 1500 * Exp(-t * 1.7f), 1.1f);
                        a.Run(Drive(v * 0.7f));
                        return Drive(a.Low * 1.9f) * Clamp01(t * 60) * Exp(-t * 0.75f) + Sin(41 * t) * Exp(-t * 3.4f) * 1.1f + (Sin(415 * t) + 0.6f * Sin(691 * t)) * Exp(-t * 5) * 0.22f;
                    });
                case HeistNoise.DoorBurst:
                    a = new Filter(340, 1.2f); b = new Filter(1800, 1.2f);
                    return One(1.4f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin(58 * t) * Exp(-t * 11) * 1.4f + a.Band * Exp(-t * 9) * 2.2f + b.Band * Exp(-t * 26) * 1.6f) * 1.3f) + Sin(523 * t) * Exp(-t * 7) * 0.2f; });

                // ---- The guard's things
                case HeistNoise.Dart:
                    a = new Filter(1500, 0.9f);
                    return One(0.32f, 0.8f, t => { a.Tune(3600 * Exp(-t * 14) + 300, 0.9f); a.Run(hiss.Next()); return a.Band * Exp(-t * 17) * 1.6f + Sin(190 * t) * Exp(-t * 45) * 0.8f; });
                case HeistNoise.DartHit: // and the current
                    a = new Filter(3200, 0.8f);
                    return One(1f, 0.9f, t => { float k = t % 0.018f; a.Run(hiss.Next()); return Drive((Saw(56 * t) * 0.9f + a.Band * 1.7f) * Exp(-k * 120) * 2) * Exp(-t * 2.6f) + Sin(140 * t) * Exp(-t * 32); });
                case HeistNoise.DartWall:
                    a = new Filter(2900, 4);
                    return One(0.3f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 60) * 1.6f + Sin(1850 * t) * Exp(-t * 34) * 0.4f; });
                case HeistNoise.Bang: // a flashbang in a stone room
                    a = new Filter(900, 0.7f); b = new Filter(240, 0.8f);
                    return One(2.2f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((w * Exp(-t * 60) * 1.4f + a.Low * Exp(-t * 10) * 3 + b.Low * Exp(-t * 3.2f) * 3.4f + Sin(48 * t) * Exp(-t * 9)) * 1.6f); });
                case HeistNoise.Ringing:
                    return One(3f, 0.5f, t => (Sin(4150 * t) + 0.4f * Sin(6320 * t)) * Clamp01(t * 12) * Exp(-t * 1.25f));
                case HeistNoise.Cuffs: // click click click, and a door
                    a = new Filter(3300, 5); b = new Filter(420, 1.4f);
                    return One(1.4f, 0.95f, t =>
                    {
                        float w = hiss.Next(), v = 0;
                        a.Run(w); b.Run(w);
                        for (int i = 0; i < 7; i++) { float at = 0.02f + i * 0.036f + (i > 3 ? 0.16f : 0); if (t > at) v += (a.Band * 1.3f + Sin(2450 * (t - at)) * 0.5f) * Exp(-(t - at) * 110); }
                        if (t > 0.62f) { float k = t - 0.62f; v += Drive((Sin(56 * k) * Exp(-k * 9) * 1.3f + b.Band * Exp(-k * 14) * 1.7f) * 1.4f); }
                        return v;
                    });
                case HeistNoise.Blip:
                    return One(0.12f, 0.45f, t => Drive(Sin((t < 0.04f ? 1180 : 1570) * t) * 1.6f) * Exp(-t * 22));
                case HeistNoise.No:
                    return One(0.26f, 0.5f, t => Drive(Sin(172 * t) * 3) * (t % 0.13f < 0.085f ? 1 : 0) * Clamp01((0.26f - t) * 30));
                case HeistNoise.TickTock:
                    return One(0.09f, 0.55f, t => (Sin(1900 * t) * 0.8f + Sin(3300 * t) * 0.4f) * Exp(-t * 75));
            }
            r += p + q;
            return One(0.05f, 0.01f, t => r);

            float Beat(float t, float hz) => Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 34)) * 0.4f) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
            float Note(float t, int n, float at) => t < at ? 0 : (Sin(Hz(n) * (t - at)) + 0.5f * Sin(Hz(n) * 2.004f * (t - at)) * Exp(-(t - at) * 5) + 0.22f * Sin(Hz(n) * 5.02f * (t - at)) * Exp(-(t - at) * 16)) * Exp(-(t - at) * 4.4f);
        }

        public static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;
    }

    /// <summary>
    /// The music: sixteen bars in D minor at 133 beats a minute, in three layers that fit on top of each other. Sneak is
    /// plucked bass, a ticking clock and held breath; Chase puts drums and a driving line under it; Siren is for the lockdown.
    /// </summary>
    sealed class HeistMusic
    {
        const int Rate = 32000, Step = 3600, Bar = Step * 16, Bars = 16, Length = Bar * Bars;
        static readonly int[] Roots = { 38, 38, 34, 33, 38, 41, 43, 45, 38, 38, 34, 33, 43, 41, 40, 45 };
        static readonly int[] Thirds = { 3, 3, 4, 4, 3, 4, 3, 4, 3, 3, 4, 4, 3, 4, 3, 4 }; // minor or major

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        Hiss noise = new Hiss(77);
        public readonly Samples Made;

        public HeistMusic(HeistNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                int at = bar * Bar, root = Roots[bar], third = Thirds[bar];
                if (layer == HeistNoise.Sneak) SneakBar(at, bar, root, third);
                else if (layer == HeistNoise.Chase) ChaseBar(at, bar, root, third);
                else SirenBar(at, bar, root, third);
            }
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

        // ---------------------------------------------------------------- players

        void Bass(int at, int note, float loud, int steps)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(400, 1.2f, Rate);
            for (int i = 0; i < Step * steps; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(260 + 1500 * Exp(-t * 16), 1.3f, Rate);
                f.Run(HeistSynth.Saw(hz * t) * 0.6f + Synth.Sin(hz * t) * 0.8f + noise.Next() * Exp(-t * 150) * 0.7f);
                Put(at + i, f.Low * loud * Exp(-t * 4.2f) * Math.Min(1, (Step * steps - i) / 300f), 0.5f, 0.12f);
            }
        }

        void Pluck(int at, int note, float loud, float pan)
        {
            float hz = HeistSynth.Hz(note);
            for (int i = 0; i < Rate / 2; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t) + 0.45f * Synth.Sin(hz * 2 * t) * Exp(-t * 14) + 0.3f * Synth.Sin(hz * 3.01f * t) * Exp(-t * 26)) * Exp(-t * 11) * loud * Math.Min(1, i / 40f), pan, 0.55f);
            }
        }

        void Hat(int at, float loud, float decay, float pan)
        {
            var f = new Filter(7200, 0.8f, Rate);
            for (int i = 0; i < Rate / 8; i++) { f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-(float)i / Rate * decay), pan, 0.08f); }
        }

        void Tick(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 20; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t) + 0.5f * Synth.Sin(hz * 1.71f * t)) * Exp(-t * 120) * loud, pan, 0.5f); }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(47 * t + 2.2f * (1 - Exp(-t * 42))) * 1.8f) * Exp(-t * 11) * loud, 0.5f, 0.05f); }
        }

        void Snare(int at, float loud)
        {
            var f = new Filter(2100, 0.7f, Rate);
            for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, ((f.Band + f.High * 0.5f) * Exp(-t * 17) + Synth.Sin(186 * t) * Exp(-t * 26) * 0.8f) * loud, 0.5f, 0.35f); }
        }

        void Tom(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 2; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(hz * t + 1.1f * (1 - Exp(-t * 20))) * 1.4f) * Exp(-t * 9) * loud, pan, 0.4f); }
        }

        /// <summary>A section of strings. shiver: how much they saw back and forth in sixteenths.</summary>
        void Strings(int at, int length, int note, float loud, float shiver, float bright, float pan)
        {
            float hz = HeistSynth.Hz(note);
            var f = new Filter(bright, 0.8f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, edge = Math.Min(1, i / 1800f) * Math.Min(1, (length - i) / 1500f), beat = (float)(i % Step) / Step;
                f.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.0045f * t + 0.3f) + HeistSynth.Saw(hz * 0.9957f * t + 0.6f));
                Put(at + i, f.Low * 0.33f * loud * edge * (1 - shiver * beat * 0.8f), pan, 0.5f);
            }
        }

        // ---------------------------------------------------------------- the three layers

        void SneakBar(int at, int bar, int root, int third)
        {
            // A line that creeps up to the fifth and stops short, every other bar answered.
            int[] when = bar % 2 == 0 ? new[] { 0, 3, 6, 8, 11, 12 } : new[] { 0, 3, 6, 10 };
            int[] steps = bar % 2 == 0 ? new[] { 0, 0, third, 5, 6, 7 } : new[] { 0, 12, 7, third };
            for (int i = 0; i < when.Length; i++) Bass(at + when[i] * Step, root + steps[i] - (root > 40 ? 12 : 0) + 0, i == 0 ? 0.95f : 0.7f, 3);
            for (int s = 0; s < 16; s += 2) Tick(at + s * Step, s % 4 == 0 ? 1900 : 1500, s % 4 == 0 ? 0.13f : 0.08f, s % 4 == 0 ? 0.35f : 0.65f);
            for (int s = 2; s < 16; s += 4) Hat(at + s * Step, 0.07f, 70, 0.6f);
            if (bar % 4 == 1) { Pluck(at + 4 * Step, root + 36, 0.16f, 0.3f); Pluck(at + 7 * Step, root + 36 + third, 0.14f, 0.4f); Pluck(at + 10 * Step, root + 35, 0.16f, 0.6f); }
            if (bar % 4 == 3) { Pluck(at + 6 * Step, root + 31, 0.14f, 0.7f); Pluck(at + 9 * Step, root + 36, 0.16f, 0.6f); Pluck(at + 12 * Step, root + 37, 0.15f, 0.35f); }
            Strings(at, Bar, root + 24, 0.10f, 0.15f, 900, 0.3f);
            Strings(at, Bar, root + 24 + third, 0.08f, 0.15f, 900, 0.7f);
        }

        void ChaseBar(int at, int bar, int root, int third)
        {
            int[] kicks = bar % 2 == 0 ? new[] { 0, 6, 8, 14 } : new[] { 0, 3, 8, 10 };
            foreach (int s in kicks) Kick(at + s * Step, 0.95f);
            Snare(at + 4 * Step, 0.55f); Snare(at + 12 * Step, 0.6f);
            for (int s = 0; s < 16; s++)
            {
                Hat(at + s * Step, s % 4 == 2 ? 0.17f : 0.09f, s % 4 == 2 ? 30 : 75, 0.62f);
                // Low strings sawing away at it.
                int n = s % 8 == 3 ? 12 : s % 8 == 6 ? third : s % 16 == 13 ? 1 : 0;
                Strings(at + s * Step, Step, root + 12 + n, s % 4 == 0 ? 0.62f : 0.42f, 0.6f, 1500, 0.4f + 0.2f * (s % 2));
                if (s % 2 == 0) Bass(at + s * Step, root - (root > 40 ? 12 : 0), 0.6f, 2);
            }
            if (bar % 4 == 3) for (int s = 8; s < 16; s++) Tom(at + s * Step, 150 - 9 * (s - 8), 0.22f + 0.03f * (s - 8), 0.25f + 0.07f * (s - 8));
        }

        void SirenBar(int at, int bar, int root, int third)
        {
            // High strings running round the chord, brass on the ones, and a kick on every beat.
            int[] run = { 0, third, 7, 12, 7, third, 0, third, 7, 12, 12 + third, 12, 7, third, 7, third };
            for (int s = 0; s < 16; s++) Strings(at + s * Step, Step, root + 36 + run[s], 0.26f, 0.7f, 3600, s % 2 == 0 ? 0.25f : 0.75f);
            for (int s = 0; s < 16; s += 4) Kick(at + s * Step, 0.7f);
            int hold = bar % 4 == 3 ? 6 : 10;
            foreach (int n in new[] { 0, 7, 12, 12 + third }) Strings(at, hold * Step, root + 12 + n, 0.34f, 0, 1300, 0.35f + 0.03f * n);
            if (bar % 4 == 3) foreach (int n in new[] { 1, 8, 13 }) Strings(at + 8 * Step, 7 * Step, root + 12 + n, 0.36f, 0, 1700, 0.5f);
            for (int s = 2; s < 16; s += 4) Hat(at + s * Step, 0.2f, 22, 0.4f);
        }

        /// <summary>A stone hall.</summary>
        void Echo()
        {
            int[] taps = { 1187, 1601, 2053, 2467, 3301, 3907 };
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
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.8f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.2f;
                    }
        }
    }
}
