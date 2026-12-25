using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Derelict
{
    /// <summary>What the ship can sound like. The two of the music run side by side and are faded into each other.</summary>
    public enum ShipNoise
    {
        Drift, Hunt, // the music
        Hum, Tube, Klaxon, Wind, Steam, Breath, Static,
        Heart, Step1, Step2, Step3, Boot1, Boot2, Crawl, DoorSlide, DoorSlam, Crushed, Pry, Forced, Blown, Sealed, Ping, Key, No, LightsOff, LightsOn,
        PowerDown, PowerUp, Crank, HatchOpen, Found, Patch, Beacon, Cough, Spaced, Thud, Tick, Won,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class DeadAirSounds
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
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Dead Air sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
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
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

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

        public static Samples Make(ShipNoise noise)
        {
            var hiss = new Hiss(211 + (int)noise * 19);
            Filter a, b;
            float p = 0, q = 0, r = 0;
            // A long steel tube answers everything that happens in it.
            float Ring(float t, float quick) => (Sin(131 * t) * 0.5f + Sin(217.3f * t) * 0.42f + Sin(388.7f * t) * 0.3f + Sin(611.9f * t) * 0.2f + Sin(947.1f * t) * 0.12f) * Exp(-t * quick);
            switch (noise)
            {
                case ShipNoise.Drift: case ShipNoise.Hunt: return new ShipMusic(noise).Made;

                // ---- Loops
                case ShipNoise.Hum: // the reactor, felt more than heard, and air in the ducts
                    a = new Filter(240, 0.7f); b = new Filter(1100, 0.7f);
                    return Round(6f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Low * 1.2f + b.Low * 0.12f + (Sin(41 * t) + Sin(61.5f * t) * 0.6f + Sin(82 * t) * 0.35f * (0.7f + 0.3f * Sin(t / 3))) * 0.13f; });
                case ShipNoise.Tube: // a transformer, a fan, and a whistle only the young can hear
                    a = new Filter(620, 0.8f);
                    return Round(3f, 0.4f, t => { a.Run(hiss.Next()); return a.Low * 0.5f + (Sin(120 * t) + Sin(240 * t) * 0.5f + Sin(360 * t) * 0.3f) * 0.12f + Sin(9300 * t) * 0.012f; });
                case ShipNoise.Klaxon: // aah-OO-gah, more or less
                    a = new Filter(900, 1.6f);
                    return Round(1.3f, 0.95f, t =>
                    {
                        float k = t % 0.65f, on = Clamp01(k * 40) * Clamp01((0.52f - k) * 22);
                        p += (290 + 150 * Clamp01(k * 7)) / Rate;
                        a.Run(Drive((Saw(p) + 0.6f * Saw(p * 1.006f)) * 2.2f));
                        return (a.Band * 1.2f + a.Low * 0.5f) * on;
                    });
                case ShipNoise.Wind: // a room emptying itself
                    a = new Filter(420, 2.2f); b = new Filter(1700, 1.1f);
                    return Round(4f, 0.95f, t => { float w = hiss.Next(); if ((int)(t * Rate) % 64 == 0) a.Tune(420 + 190 * Sin(0.75f * t) + 110 * Sin(1.75f * t), 2.4f); a.Run(w); b.Run(w); return Drive(a.Band * 1.7f + b.Band * 0.75f + a.Low * 0.5f); });
                case ShipNoise.Steam:
                    a = new Filter(3100, 0.7f);
                    return Round(2f, 0.7f, t => { a.Run(hiss.Next()); return (a.High * 0.6f + a.Band * 0.6f) * (0.88f + 0.12f * Sin(9 * t)); });
                case ShipNoise.Breath: // your own, inside a helmet
                    a = new Filter(1150, 1.5f); b = new Filter(520, 1.2f);
                    return Round(3.2f, 0.6f, t =>
                    {
                        float k = t % 1.6f, w = hiss.Next(), into = Clamp01(k * 4) * Clamp01((0.6f - k) * 5), outOf = Clamp01((k - 0.75f) * 6) * Clamp01((1.45f - k) * 2.4f);
                        a.Run(w); b.Run(w);
                        return a.Band * into * 0.8f + (b.Band * 1.2f + a.Band * 0.25f) * outOf;
                    });
                case ShipNoise.Static:
                    a = new Filter(2600, 0.6f);
                    return Round(1.6f, 0.45f, t => { a.Run(hiss.Next()); return a.Band * (0.35f + 0.65f * Clamp01(Sin(1.25f * t) * 3 + Sin(8.75f * t))) + Saw(60 * t) * 0.1f * Clamp01(Sin(2.5f * t) * 2); });

                // ---- The intruder
                case ShipNoise.Heart:
                    return One(0.5f, 0.95f, t => Beat(t, 58) + (t > 0.17f ? Beat(t - 0.17f, 47) * 0.72f : 0));
                case ShipNoise.Step1: case ShipNoise.Step2: case ShipNoise.Step3: // rubber on a grating
                {
                    int n = noise - ShipNoise.Step1;
                    a = new Filter(360 + 60 * n, 1.6f); b = new Filter(2300 + 300 * n, 2.2f);
                    return One(0.42f, 0.85f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Sin((92 + 6 * n) * t) * Exp(-t * 38) * 1.1f + a.Band * Exp(-t * 30) * 1.3f + b.Band * Exp(-t * 80) * 0.7f + (Sin((421 + 37 * n) * t) * 0.5f + Sin((768 + 41 * n) * t) * 0.35f) * Exp(-t * 15) * 0.24f; });
                }
                case ShipNoise.Boot1: case ShipNoise.Boot2: // a magnet taking hold
                {
                    int n = noise - ShipNoise.Boot1;
                    a = new Filter(1900, 3);
                    return One(0.6f, 0.95f, t => { a.Run(hiss.Next()); return Drive(Sin((64 + 8 * n) * t) * Exp(-t * 22) * 1.8f + a.Band * Exp(-t * 60) * 1.2f) + Ring(t, 11) * 0.5f + Sin(50 * t) * Clamp01(t * 30) * Exp(-t * 7) * 0.25f; });
                }
                case ShipNoise.Crawl:
                    a = new Filter(700, 1.1f);
                    return One(0.4f, 0.6f, t => { a.Tune(900 - 900 * t, 1.1f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 18) * Exp(-t * 9) + Sin(110 * t) * Exp(-t * 30) * 0.5f; });
                case ShipNoise.Cough:
                    a = new Filter(820, 2.4f); b = new Filter(1900, 2);
                    return One(0.75f, 0.75f, t => { float w = hiss.Next(), k = t < 0.3f ? t : t - 0.3f, on = Clamp01(k * 50) * Exp(-k * 13); a.Run(w * on); b.Run(w * on); return a.Band * 1.6f + b.Band * 0.8f + Drive(Saw((150 - 90 * k) * k) * 1.2f) * on * 0.4f; });
                case ShipNoise.Patch: // a strap, a hiss and a click
                    a = new Filter(3600, 1);
                    return One(0.9f, 0.7f, t => { a.Run(hiss.Next()); return a.Band * (Clamp01(t * 12) * Exp(-t * 5) + (t > 0.55f ? Exp(-(t - 0.55f) * 90) * 2 : 0)) + Note(t, 76, 0.55f) * 0.35f + Note(t, 83, 0.63f) * 0.35f; });
                case ShipNoise.Beacon:
                    return One(0.3f, 0.5f, t => Sin(1480 * t) * Exp(-t * 20) + Sin(2220 * t) * Exp(-t * 28) * 0.4f);

                // ---- The ship
                case ShipNoise.DoorSlide: // air, then rails
                    a = new Filter(2600, 0.8f); b = new Filter(520, 3);
                    return One(0.55f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); q += (150 + 210 * Clamp01(t * 4)) / Rate; return a.Band * Exp(-t * 11) * 0.9f + b.Band * Clamp01(t * 20) * Clamp01((0.45f - t) * 10) * 0.8f + Drive(Sin(q) * 1.6f) * 0.25f * Clamp01(t * 20) * Clamp01((0.45f - t) * 9); });
                case ShipNoise.DoorSlam:
                    a = new Filter(480, 1.8f);
                    return One(1.5f, 1f, t => { a.Run(hiss.Next()); return Drive((Sin(54 * t) * Exp(-t * 13) * 1.7f + a.Band * Exp(-t * 20) * 1.8f) * 1.3f) + Ring(t, 4.5f) * 0.55f; });
                case ShipNoise.Crushed:
                    a = new Filter(380, 1.4f); b = new Filter(2400, 2);
                    return One(0.8f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((Sin((86 - 40 * t) * t) * Exp(-t * 12) * 1.8f + a.Band * Exp(-t * 16) * 2 + b.Band * Exp(-t * 34)) * 1.5f) + Ring(t, 8) * 0.35f; });
                case ShipNoise.Pry: // steel giving a little
                    a = new Filter(900, 8);
                    return One(0.6f, 0.8f, t => { a.Tune(700 + 500 * Clamp01(t * 3), 9); a.Run(hiss.Next() * Exp(-t * 6)); q += (240 + 130 * Clamp01(t * 3.4f) + 22 * Sin(23 * t)) / Rate; return a.Band * 1.1f + Drive(Saw(q) * 1.1f) * 0.35f * Clamp01(t * 14) * Exp(-t * 6) + Sin(70 * t) * Exp(-t * 26); });
                case ShipNoise.Forced:
                    a = new Filter(700, 2);
                    return One(1.1f, 0.95f, t => { a.Run(hiss.Next()); q += (420 * Exp(-t * 5) + 90) / Rate; return Drive((Saw(q) * Exp(-t * 9) + a.Band * Exp(-t * 14) * 2 + Sin(60 * t) * Exp(-t * 12) * 1.5f) * 1.3f) + Ring(t, 6) * 0.5f; });
                case ShipNoise.Blown: // the bolts, and then everything else
                    a = new Filter(700, 0.7f); b = new Filter(150, 0.8f);
                    return One(3f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((w * Exp(-t * 50) * 1.3f + a.Low * Exp(-t * 4) * 2.6f + b.Low * Exp(-t * 1.7f) * 4 + Sin(38 * t) * Exp(-t * 4) * 1.2f) * 1.6f); });
                case ShipNoise.Sealed:
                    a = new Filter(260, 1.2f);
                    return One(1.8f, 1f, t => { a.Run(hiss.Next()); return Drive((Sin(43 * t) * Exp(-t * 8) * 1.8f + a.Band * Exp(-t * 12) * 2.2f) * 1.4f) + Ring(t, 2.8f) * 0.5f; });
                case ShipNoise.LightsOff: // a breaker
                    a = new Filter(1500, 1.5f);
                    return One(0.9f, 0.9f, t => { a.Run(hiss.Next()); q += (210 * Exp(-t * 5) + 20) / Rate; return Drive((Sin(74 * t) * Exp(-t * 26) * 1.6f + a.Band * Exp(-t * 44) * 1.7f) * 1.3f) + Sin(q) * 0.4f * Exp(-t * 4); });
                case ShipNoise.LightsOn:
                    a = new Filter(4200, 2);
                    return One(0.9f, 0.5f, t =>
                    {
                        a.Run(hiss.Next());
                        float buzz = 0; // tubes catching
                        foreach (float at in new[] { 0.02f, 0.13f, 0.19f, 0.38f, 0.47f }) if (t > at) buzz += Exp(-(t - at) * 60);
                        return (a.Band * 0.8f + Sin(2900 * t) * 0.3f) * buzz + Sin(120 * t) * 0.2f * Clamp01(t * 3) * Clamp01((0.9f - t) * 4);
                    });
                case ShipNoise.PowerDown: // every motor on the ship running out
                    a = new Filter(700, 0.8f);
                    return One(2.2f, 1f, t =>
                    {
                        float hz = 210 * Exp(-t * 2) + 14;
                        p += hz / Rate; q += hz * 1.51f / Rate;
                        a.Run(hiss.Next());
                        return Drive((Sin(p) + 0.7f * Sin(q) + 0.4f * Sin(p * 3)) * 1.3f) * Exp(-t * 1.3f) + (Sin(46 * t) * 1.4f + a.Band * 1.5f) * Exp(-t * 16);
                    });
                case ShipNoise.PowerUp:
                    return One(1.4f, 0.65f, t => { p += (36 + 170 * Clamp01(t * 1.2f)) / Rate; return Drive((Sin(p) + 0.4f * Sin(p * 2.01f)) * 1.8f) * 0.6f * Clamp01(t * 3) * Clamp01((1.4f - t) * 3) + (Sin(1046 * t) + Sin(1568 * t) * 0.5f) * (t > 0.9f ? Exp(-(t - 0.9f) * 12) : 0) * 0.35f; });

                // ---- The hatch
                case ShipNoise.Crank: // a ratchet, three teeth to a turn
                    a = new Filter(1300, 5); b = new Filter(420, 3);
                    return One(0.55f, 0.85f, t =>
                    {
                        float v = 0, w = hiss.Next();
                        a.Run(w); b.Run(w);
                        for (int i = 0; i < 3; i++) { float k = t - i * 0.12f; if (k > 0) v += (a.Band * 1.4f + b.Band * 1.1f + Sin((640 + 60 * i) * k) * 0.5f) * Exp(-k * 48); }
                        return v + Sin(84 * t) * Exp(-t * 10) * 0.6f;
                    });
                case ShipNoise.HatchOpen:
                    a = new Filter(520, 1.3f); b = new Filter(3200, 0.8f);
                    return One(1.9f, 1f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); q += (120 + 60 * Sin(1.4f * t) + 260 * Clamp01(t - 0.2f)) / Rate; return Drive((Sin(50 * t) * Exp(-t * 9) * 1.7f + a.Band * Exp(-t * 11) * 1.9f) * 1.3f) + b.High * Exp(-t * 6) * 0.35f + Drive(Saw(q) * 0.9f) * 0.22f * Clamp01((t - 0.15f) * 6) * Clamp01((1.3f - t) * 3) + Ring(t, 3.4f) * 0.3f; });

                // ---- The desk
                case ShipNoise.Ping: // the beam finds something
                    return One(1.1f, 0.6f, t => (Sin(932.3f * t) + 0.35f * Sin(1864.7f * t) + 0.12f * Sin(2797 * t)) * Clamp01(t * 300) * (Exp(-t * 5) + 0.3f * Exp(-t * 1.8f)));
                case ShipNoise.Key: // a switch with a spring in it
                    a = new Filter(3300, 4);
                    return One(0.14f, 0.7f, t => { a.Run(hiss.Next()); float v = a.Band * Exp(-t * 190) * 1.6f + Sin(210 * t) * Exp(-t * 70) * 0.7f; if (t > 0.055f) v += (a.Band * 1.1f + Sin(1900 * t) * 0.3f) * Exp(-(t - 0.055f) * 200); return v; });
                case ShipNoise.No:
                    return One(0.26f, 0.5f, t => Drive(Sin(165 * t) * 3) * (t % 0.13f < 0.085f ? 1 : 0) * Clamp01((0.26f - t) * 30));
                case ShipNoise.Tick:
                    return One(0.09f, 0.55f, t => (Sin(1750 * t) * 0.8f + Sin(3100 * t) * 0.4f) * Exp(-t * 75));

                // ---- The end
                case ShipNoise.Found: // strings all at once, and a floor falling away
                    return One(2.6f, 1f, t =>
                    {
                        float v = 0;
                        foreach (float hz in new[] { 554.4f, 587.3f, 830.6f, 880f, 1174.7f }) v += Sin(hz * t + Sin(6.1f * t) * 0.35f) + 0.5f * Sin(hz * 2 * t) + 0.33f * Sin(hz * 3 * t);
                        return Drive(v * 0.42f) * Clamp01(t * 120) * (Exp(-t * 1.7f) + 0.6f * Exp(-t * 14)) + Drive(Sin(39 * t) * 1.6f) * Exp(-t * 1.8f);
                    });
                case ShipNoise.Spaced: // all the sound there was, going out after them
                    a = new Filter(900, 1);
                    return One(3.2f, 0.95f, t => { a.Tune(120 + 2600 * Exp(-t * 2.4f), 1.2f); a.Run(hiss.Next()); p += (330 * Exp(-t * 1.1f)) / Rate; return Drive(a.Band * 2) * Exp(-t * 1.6f) + Sin(p) * 0.3f * Exp(-t * 1.2f); });
                case ShipNoise.Thud:
                    a = new Filter(260, 1.1f);
                    return One(0.6f, 0.9f, t => { a.Run(hiss.Next()); return Drive(Sin(68 * t - 28 * t * t) * Exp(-t * 13) * 1.5f + a.Band * Exp(-t * 22) * 1.4f) + (t > 0.2f ? Sin(80 * t) * Exp(-(t - 0.2f) * 26) * 0.5f : 0); });
                case ShipNoise.Won: // docking clamps, and somebody at last answering the radio
                    return One(2.4f, 0.7f, t => Note(t, 62, 0) + Note(t, 69, 0.14f) + Note(t, 74, 0.28f) + Note(t, 78, 0.42f) * 1.1f);
            }
            r += p + q;
            return One(0.05f, 0.01f, t => r);

            float Beat(float t, float hz) => Drive(Sin(hz * t + 1.6f * (1 - Exp(-t * 34)) * 0.4f) * 1.6f) * Exp(-t * 17) * Clamp01(t * 260);
            float Note(float t, int n, float at) => t < at ? 0 : (Sin(Hz(n) * (t - at)) + 0.5f * Sin(Hz(n) * 2.004f * (t - at)) * Exp(-(t - at) * 5) + 0.22f * Sin(Hz(n) * 5.02f * (t - at)) * Exp(-(t - at) * 16)) * Exp(-(t - at) * 3f);
        }

        public static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;
    }

    /// <summary>
    /// The music: eight slow bars in C sharp minor at 80 beats a minute, in two layers that fit on top of each other. Drift is
    /// a drone, a far-off bell and an old synthesizer turning over; Hunt puts a pulse, drums and a rising line under it.
    /// </summary>
    sealed class ShipMusic
    {
        const int Rate = 32000, Step = 6000, Bar = Step * 16, Bars = 8, Length = Bar * Bars;
        static readonly int[] Roots = { 37, 37, 33, 33, 40, 40, 38, 32 }, Thirds = { 3, 3, 4, 4, 4, 4, 4, 4 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(91);
        public readonly Samples Made;

        public ShipMusic(ShipNoise layer)
        {
            for (int bar = 0; bar < Bars; bar++) if (layer == ShipNoise.Drift) Drift(bar * Bar, bar); else Hunt(bar * Bar, bar);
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
            float hz = ShipSynth.Hz(note);
            var f = new Filter(dark, 0.9f, Rate);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / Rate, k = (float)i / length, edge = Math.Min(1, i / 9000f) * Math.Min(1, (length - i) / 9000f);
                if (i % 64 == 0) f.Tune(dark + (bright - dark) * (float)Math.Sin(k * Math.PI), 0.9f, Rate);
                f.Run(ShipSynth.Saw(hz * t) + ShipSynth.Saw(hz * 1.0052f * t + 0.4f) + 0.5f * ShipSynth.Saw(hz * 0.5f * t));
                Put(at + i, f.Low * 0.3f * loud * edge, pan, 0.4f);
            }
        }

        void Bell(int at, int note, float loud, float pan)
        {
            float hz = ShipSynth.Hz(note);
            for (int i = 0; i < Rate * 2; i++)
            {
                float t = (float)i / Rate;
                Put(at + i, (Synth.Sin(hz * t + 0.35f * Synth.Sin(hz * 3.51f * t) * Exp(-t * 5)) + 0.3f * Synth.Sin(hz * 2.76f * t) * Exp(-t * 6)) * Exp(-t * 2.2f) * loud * Math.Min(1, i / 60f) * Math.Min(1, (Rate * 2 - i) / 4000f), pan, 0.9f);
            }
        }

        void Pulse(int at, int note, float loud, float bright)
        {
            float hz = ShipSynth.Hz(note);
            var f = new Filter(300, 1.6f, Rate);
            int n = Step;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(180 + bright * Exp(-t * 15), 1.8f, Rate);
                f.Run(ShipSynth.Saw(hz * t) * 0.7f + Synth.Sin(hz * t) * 0.7f);
                Put(at + i, f.Low * loud * Exp(-t * 6) * Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 400f), 0.5f, 0.12f);
            }
        }

        void Kick(int at, float loud)
        {
            for (int i = 0; i < Rate / 2; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(43 * t + 2.1f * (1 - Exp(-t * 36))) * 1.9f) * Exp(-t * 8) * loud, 0.5f, 0.12f); }
        }

        /// <summary>Something heavy hit with something long: the hull, more or less.</summary>
        void Clang(int at, float hz, float loud, float pan)
        {
            var f = new Filter(1400, 1.4f, Rate);
            for (int i = 0; i < Rate; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, ((Synth.Sin(hz * t) + 0.7f * Synth.Sin(hz * 1.73f * t) + 0.45f * Synth.Sin(hz * 2.91f * t)) * Exp(-t * 5) * 0.4f + f.Band * Exp(-t * 26)) * loud, pan, 0.7f); }
        }

        void Drift(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            Pad(at, Bar + 6000, root, 0.85f, 150, 520, 0.5f);
            Pad(at, Bar + 6000, root + 7, 0.34f, 180, 700, 0.3f);
            Pad(at, Bar + 6000, root + 12 + third, 0.24f, 220, 900, 0.7f);
            // Five notes going round against four beats, so that it never quite repeats.
            int[] ring = { 0, 7, 12, 14, 7 };
            for (int s = 0; s < 16; s += 2) Pulse(at + s * Step, root + 24 + ring[(bar * 8 + s / 2) % 5], 0.16f, 700);
            if (bar % 2 == 0) { Bell(at + 4 * Step, root + 48, 0.13f, 0.25f); Bell(at + 11 * Step, root + 48 + (bar % 4 == 0 ? 1 : 7), 0.10f, 0.75f); }
            if (bar % 4 == 3) Clang(at + 14 * Step, 97, 0.22f, 0.3f);
        }

        void Hunt(int at, int bar)
        {
            int root = Roots[bar], third = Thirds[bar];
            for (int s = 0; s < 16; s++) Pulse(at + s * Step, root + (s % 8 == 7 ? 13 : s % 4 == 2 ? 12 : 0), s % 4 == 0 ? 0.75f : 0.5f, 900 + 90 * s);
            foreach (int s in bar % 2 == 0 ? new[] { 0, 3, 8, 11 } : new[] { 0, 3, 8, 10, 13 }) Kick(at + s * Step, 0.95f);
            Clang(at + 4 * Step, 183, 0.42f, 0.35f); Clang(at + 12 * Step, 171, 0.46f, 0.65f);
            var f = new Filter(7000, 0.8f, Rate);
            for (int s = 0; s < 16; s++)
                for (int i = 0; i < Rate / 10; i++) { f.Run(noise.Next()); Put(at + s * Step + i, f.High * (s % 4 == 2 ? 0.15f : 0.07f) * Exp(-(float)i / Rate * 60), 0.6f, 0.1f); }
            int[] up = { 0, third, 7, 12 };
            for (int k = 0; k < 4; k++) Pad(at + k * 4 * Step, 4 * Step + 2000, root + 24 + up[k] + (bar == 7 ? 1 : 0), 0.34f, 500, 1900, 0.3f + 0.13f * k);
        }

        /// <summary>A long steel corridor.</summary>
        void Echo()
        {
            int[] taps = { 1373, 1907, 2539, 3121, 4177, 5303 };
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
                        damp[k] += (back - damp[k]) * 0.36f;
                        lines[k][j] = room[i * 2 + side] * 0.5f + damp[k] * 0.84f;
                        if (pass == 1) mix[i * 2 + side] += back * 0.24f;
                    }
        }
    }
}
