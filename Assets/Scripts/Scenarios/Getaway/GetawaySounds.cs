using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Pursuit
{
    /// <summary>What a chase sounds like, apart from what Apex Rush already has (see Racing.SoundBank). The two of the music run side by side and are faded into each other.</summary>
    public enum CityNoise
    {
        Cruise, Chase, // the music
        Siren, Yelp, Chopper, Rain, Alarm, // these go on and on
        Pop, Rattle, Clang, Glass, Wood, Squirt, Gas, Poof, Cash, Splash, Horn1, Horn2, Radio, Open, Denied, Ready, Arrest, Cuffs, Boom, Over, Tick, Ram,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class GetawaySounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CityNoise.Count];
        static readonly Queue<KeyValuePair<CityNoise, Samples>> made = new Queue<KeyValuePair<CityNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CityNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CityNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Getaway sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CityNoise.Count) return;
                Samples samples = null;
                try { samples = CitySynth.Make((CityNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CityNoise, Samples>((CityNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CityNoise, Samples> one;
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
    public static class CitySynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        public static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Saw(float p) => 2 * (p - (float)Math.Floor(p)) - 1;
        static float Square(float p) => p - (float)Math.Floor(p) < 0.5f ? 1 : -1;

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

        /// <summary>The same, but its end runs into its start. sharp: it already comes round by itself.</summary>
        static Samples Round(float seconds, float loud, Func<float, float> at, bool sharp = false)
        {
            int n = (int)(Rate * seconds), fade = sharp ? 0 : Rate / 4;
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

        /// <summary>A siren that sweeps between two notes, `turns` times in `seconds`, out of a horn on a roof.</summary>
        static Samples Sweep(float seconds, int turns, float low, float high, float rise)
        {
            double p = 0;
            Filter horn = new Filter(1150, 1.3f), box = new Filter(2300, 1.6f);
            int n = (int)(Rate * seconds);
            // As many whole waves as fit, so that it comes round without a click.
            double sum = 0;
            float At(int i) { float k = (float)i / n * turns % 1, up = k < rise ? k / rise : 1 - (k - rise) / (1 - rise); return Mix(low, high, up * up * (3 - 2 * up)); }
            for (int i = 0; i < n; i++) sum += At(i) / Rate;
            double fix = Math.Round(sum) / sum;
            for (int i = 0; i < Rate / 10; i++) { p += At(n - Rate / 10 + i) * fix / Rate; float w = Drive(Square((float)(p % 1)) * 0.6f + Saw((float)(p * 2 % 1)) * 0.4f); horn.Run(w); box.Run(w); } // warms the filters up
            p = 0;
            return Round(seconds, 0.8f, t =>
            {
                int i = (int)(t * Rate + 0.5f);
                p += At(i % n) * fix / Rate;
                float w = Drive(Square((float)(p % 1)) * 0.6f + Saw((float)(p * 2 % 1)) * 0.4f);
                horn.Run(w); box.Run(w);
                return Drive(horn.Band * 0.9f + box.Band * 0.55f + horn.Low * 0.25f);
            }, true);
        }

        public static Samples Make(CityNoise noise)
        {
            var hiss = new Hiss(977 + (int)noise * 31);
            Filter a, b, c;
            float p = 0;
            switch (noise)
            {
                case CityNoise.Cruise: case CityNoise.Chase: return new CityMusic(noise == CityNoise.Chase).Made;

                // ---- Loops
                case CityNoise.Siren: return Sweep(4.4f, 1, 620, 1420, 0.42f);
                case CityNoise.Yelp: return Sweep(1.8f, 6, 660, 1480, 0.35f);
                case CityNoise.Chopper:
                    a = new Filter(110, 1.4f); b = new Filter(900, 0.8f);
                    return Round(2f, 0.9f, t =>
                    {
                        float blade = t * 11 % 1, w = hiss.Next(), slap = Exp(-blade * 9);
                        a.Run(w * (0.2f + slap)); b.Run(w * (0.15f + slap * 0.8f));
                        return Drive(a.Low * 1.5f + Sin(55 * t) * slap * 0.7f) + b.Band * 0.35f + Saw(620 * t) * 0.02f;
                    });
                case CityNoise.Rain:
                    a = new Filter(3200, 0.6f); b = new Filter(420, 0.6f); c = new Filter(5200, 5f);
                    return Round(5f, 0.5f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w); c.Run(hiss.Next() > 0.9985f ? 24f * hiss.Next() : 0);
                        return a.High * 0.10f + a.Band * 0.16f + b.Low * 0.20f + c.Band * 0.35f;
                    });
                case CityNoise.Alarm: // a bell on the wall of a bank
                    return Round(1f, 0.6f, t =>
                    {
                        float k = t * 16 % 1, v = 0;
                        for (int i = 0; i < 5; i++) v += Sin((1480 + i * 611.3f + i * i * 87f) * (float)Math.Round(1f) * t) * Exp(-k * (2 + i * 1.5f)) / (1 + i * 0.6f);
                        return v;
                    });

                // ---- Once
                case CityNoise.Pop: // a tyre, and what was in it
                    a = new Filter(2600, 0.8f); b = new Filter(240, 1.2f);
                    return One(1.1f, 0.95f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((b.Low * 3f + a.Band * 1.5f) * Exp(-t * 34) * 2f) + a.High * 0.35f * Exp(-t * 4) * Clamp01(t * 40) * (0.7f + 0.3f * Sin(t * 23)); });
                case CityNoise.Rattle: // a strip of spikes rolling out
                    a = new Filter(4200, 3f);
                    return One(0.75f, 0.7f, t => { float k = t * 26 % 1; a.Run(hiss.Next() * Exp(-k * 14) * Exp(-t * 3)); return a.Band * 1.6f + (Sin(3130 * t) + Sin(4710 * t)) * 0.2f * Exp(-k * 20) * Exp(-t * 4); });
                case CityNoise.Clang: // a lamp post
                    a = new Filter(1800, 0.9f);
                    return One(1.4f, 0.85f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = a.Band * 1.4f * Exp(-t * 38);
                        float[] ring = { 196, 431, 787, 1213, 1790, 2510 };
                        for (int i = 0; i < ring.Length; i++) v += Sin(ring[i] * t * (1 + 0.002f * Sin(t * 5))) * Exp(-t * (3.2f + i * 2.1f)) / (1 + i * 0.4f) * 0.5f;
                        return v;
                    });
                case CityNoise.Glass:
                    a = new Filter(5200, 0.9f);
                    return One(1.0f, 0.75f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = a.High * 0.9f * Exp(-t * 26);
                        for (int i = 0; i < 14; i++) { float at = 0.02f + i * 0.043f + 0.02f * Sin(i * 7.7f), d = t - at; if (d > 0) v += Sin((2300 + 390 * (i * 5 % 11)) * d) * Exp(-d * 34) * 0.32f * Exp(-at * 2.2f); }
                        return v;
                    });
                case CityNoise.Wood:
                    a = new Filter(520, 1.6f); b = new Filter(1700, 1.2f);
                    return One(0.6f, 0.85f, t => { float w = hiss.Next(), k = Exp(-t * 24) + 0.6f * (t > 0.07f ? Exp(-(t - 0.07f) * 30) : 0) + 0.4f * (t > 0.16f ? Exp(-(t - 0.16f) * 26) : 0); a.Run(w * k); b.Run(w * k); return Drive(a.Band * 2f + b.Band * 0.9f); });
                case CityNoise.Squirt:
                    a = new Filter(700, 3f);
                    return One(0.75f, 0.75f, t => { if ((int)(t * Rate) % 64 == 0) a.Tune(500 + 900 * (0.5f + 0.5f * Sin(t * 13)) * (1 - t), 3.5f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 30) * Exp(-t * 4.5f) * (0.6f + 0.4f * Sin(t * 31)); });
                case CityNoise.Gas:
                    a = new Filter(1900, 0.7f);
                    return One(2.6f, 0.7f, t => { if ((int)(t * Rate) % 64 == 0) a.Tune(2600 - 1500 * Clamp01(t / 2.2f), 0.8f); a.Run(hiss.Next()); return (a.Band + a.High * 0.35f) * Clamp01(t * 9) * Clamp01((2.6f - t) * 1.4f) * (0.85f + 0.15f * Sin(t * 17)); });
                case CityNoise.Poof:
                    a = new Filter(600, 0.8f);
                    return One(0.7f, 0.8f, t => { if ((int)(t * Rate) % 64 == 0) a.Tune(300 + 2600 * t, 0.9f); a.Run(hiss.Next()); return a.Low * Clamp01(t * 40) * Exp(-t * 8) + (Sin((660 + 700 * t) * t) + Sin((990 + 1000 * t) * t)) * 0.12f * Clamp01(t * 12) * Exp(-t * 6); });
                case CityNoise.Cash: // the drawer, and the bell on it
                    a = new Filter(2100, 1.2f);
                    return One(1.5f, 0.8f, t =>
                    {
                        a.Run(hiss.Next());
                        float d = t - 0.16f, v = a.Band * (Exp(-t * 60) + (t > 0.09f ? Exp(-(t - 0.09f) * 60) : 0));
                        if (d > 0) v += (Sin(2093 * d) + 0.6f * Sin(3136 * d) + 0.4f * Sin(4186 * d) + 0.25f * Sin(5920 * d)) * 0.55f * Exp(-d * 4.5f);
                        return v;
                    });
                case CityNoise.Splash:
                    a = new Filter(500, 0.8f); b = new Filter(2400, 0.7f);
                    return One(1.9f, 0.9f, t =>
                    {
                        float w = hiss.Next();
                        a.Run(w); b.Run(w);
                        float v = a.Low * 1.6f * Exp(-t * 7) + b.Band * 0.8f * Clamp01(t * 14) * Exp(-t * 3.2f);
                        for (int i = 0; i < 6; i++) { float d = t - 0.5f - i * 0.19f; if (d > 0 && d < 0.12f) v += Sin((260 + 60 * (i * 3 % 5) + 1700 * d) * d) * (1 - d / 0.12f) * 0.25f; }
                        return v;
                    });
                case CityNoise.Horn1: return One(0.55f, 0.6f, t => Drive((Saw(415 * t) + Saw(523 * t)) * 0.8f) * Clamp01(t * 60) * Clamp01((0.55f - t) * 30));
                case CityNoise.Horn2: return One(0.8f, 0.6f, t => { float on = t < 0.16f || t > 0.24f ? 1 : 0; return Drive((Saw(349 * t) + Saw(440 * t) + 0.5f * Square(349 * t)) * 0.7f) * on * Clamp01((0.8f - t) * 30); });
                case CityNoise.Radio: // two words nobody can make out
                    a = new Filter(1500, 2.2f); b = new Filter(900, 4f);
                    return One(0.95f, 0.5f, t =>
                    {
                        float word = t > 0.09f && t < 0.36f || t > 0.42f && t < 0.80f ? 1 : 0;
                        if ((int)(t * Rate) % 256 == 0) b.Tune(600 + 900 * (0.5f + 0.5f * Sin(t * 5.3f + 1.7f * Sin(t * 2.9f))), 4f);
                        b.Run(Saw((118 + 22 * Sin(t * 3.1f)) * t) * word * (0.6f + 0.4f * Sin(t * 7)));
                        a.Run(Drive(b.Band * 2.2f) + hiss.Next() * 0.22f);
                        return a.Band + (t < 0.05f || t > 0.88f ? Sin(1240 * t) * 0.3f : 0);
                    });
                case CityNoise.Open: // the way is free
                    return One(1.9f, 0.7f, t =>
                    {
                        int[] tune = { 62, 66, 69, 74, 78, 81 };
                        float v = 0;
                        for (int i = 0; i < tune.Length; i++) { float d = t - i * 0.085f; if (d > 0) v += (Saw(Hz(tune[i]) * d) * 0.35f + Sin(Hz(tune[i]) * d)) * Exp(-d * 2.6f) * Clamp01(d * 120); }
                        return Drive(v * 0.5f);
                    });
                case CityNoise.Denied: return One(0.18f, 0.5f, t => Drive((Square(130 * t) + Square(98 * t)) * 0.6f) * Clamp01((0.18f - t) * 24));
                case CityNoise.Ready: return One(0.34f, 0.45f, t => (Sin(1174 * t) * Exp(-t * 16) + (t > 0.07f ? Sin(1760 * (t - 0.07f)) * Exp(-(t - 0.07f) * 13) : 0)));
                case CityNoise.Arrest: return One(0.26f, 0.6f, t => { p += (700 + 500 * t * 4) / Rate; return Drive(Saw(p) * 1.2f) * Clamp01(t * 60) * Clamp01((0.26f - t) * 20); });
                case CityNoise.Cuffs:
                    a = new Filter(3900, 3f);
                    return One(0.9f, 0.8f, t => { float v = 0; for (int i = 0; i < 9; i++) { float d = t - i * 0.045f - (i > 4 ? 0.16f : 0); if (d > 0) v += Exp(-d * 90); } a.Run(hiss.Next() * v); return a.Band * 1.4f + Sin(3370 * t) * v * 0.12f; });
                case CityNoise.Boom:
                    a = new Filter(150, 0.9f); b = new Filter(900, 0.7f);
                    return One(2.8f, 0.98f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return Drive((a.Low * 4.5f * Exp(-t * 2.1f) + b.Low * 1.4f * Exp(-t * 7) + Sin((58 - 14 * Clamp01(t)) * t) * 1.3f * Exp(-t * 3)) * 1.6f) + b.Band * 0.15f * Exp(-t * 1.4f) * (0.5f + 0.5f * Noisy(t)); });
                case CityNoise.Over: // brass, and that was that
                    return One(2.6f, 0.75f, t =>
                    {
                        (float at, int[] notes)[] hits = { (0f, new[] { 45, 57, 60, 64 }), (0.28f, new[] { 45, 57, 60, 64 }), (0.56f, new[] { 41, 57, 60, 65, 69 }) };
                        float v = 0;
                        foreach (var (at, notes) in hits)
                        {
                            float d = t - at;
                            if (d <= 0 || at < 0.5f && d > 0.17f) continue;
                            foreach (int n in notes) v += Saw(Hz(n) * d) * Clamp01(d * 90) * Exp(-d * 1.7f) * 0.3f;
                        }
                        return Drive(v);
                    });
                case CityNoise.Tick: return One(0.09f, 0.6f, t => (Sin(1900 * t) + 0.5f * Sin(2900 * t)) * Exp(-t * 60));
                default: // Ram: two cars that didn't want to meet
                    a = new Filter(330, 1.2f); b = new Filter(2300, 0.9f);
                    return One(1.1f, 0.95f, t =>
                    {
                        float w = hiss.Next(), k = Exp(-t * 16) + 0.5f * (t > 0.06f ? Exp(-(t - 0.06f) * 20) : 0);
                        a.Run(w * k); b.Run(w * k);
                        return Drive(a.Low * 3.4f + b.Band * 1.1f + Sin((92 - 40 * Clamp01(t * 5)) * t) * Exp(-t * 14) * 1.4f) + (Sin(1310 * t) + Sin(2190 * t)) * 0.06f * Exp(-t * 9);
                    });
            }
        }

        static float Noisy(float t) => Sin(t * 3.1f + Sin(t * 7.3f)) * Sin(t * 5.7f);
    }

    /// <summary>
    /// The music of a police film from the seventies: bass, wah guitar, congas and brass over eight bars. The quiet layer always
    /// plays; the loud one comes in when it gets hot.
    /// </summary>
    sealed class CityMusic
    {
        const int Rate = 32000, Step = 4000, Bar = Step * 16, Bars = 8, Length = Bar * Bars; // sixteenths: 120 beats a minute
        static readonly int[] Roots = { 40, 40, 40, 40, 45, 45, 43, 47 };

        readonly float[] mix = new float[Length * 2], room = new float[Length * 2];
        readonly Hiss noise = new Hiss(4711);
        public readonly Samples Made;

        public CityMusic(bool hot)
        {
            for (int bar = 0; bar < Bars; bar++) if (hot) Hot(bar * Bar, bar); else Cool(bar * Bar, bar);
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

        void Echo()
        {
            int late = Step * 3 * 2;
            for (int turn = 0; turn < 2; turn++)
                for (int i = 0; i < room.Length; i++) { float v = room[(i - late + room.Length) % room.Length] * 0.38f; room[i] = room[i] * (turn == 0 ? 1f : 0f) + v; mix[i ^ 1] += v; }
        }

        void Bass(int at, int note, int length, float loud)
        {
            float hz = CitySynth.Hz(note - 12);
            var f = new Filter(300, 1.5f, Rate);
            int n = length * Step;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if (i % 32 == 0) f.Tune(190 + 1300 * Exp(-t * 16), 1.8f, Rate);
                f.Run(CitySynth.Saw(hz * t) * 0.7f + Synth.Sin(hz * t) * 0.9f);
                Put(at + i, f.Low * loud * Exp(-t * 3) * Math.Min(1, i / 50f) * Math.Min(1, (n - i) / 300f), 0.5f, 0f);
            }
        }

        /// <summary>A muted chord through a pedal that opens and shuts.</summary>
        void Wah(int at, int[] notes, float open, float loud, int length)
        {
            var f = new Filter(700, 4f, Rate);
            int n = length;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, v = 0;
                foreach (int note in notes) v += CitySynth.Saw(CitySynth.Hz(note) * t);
                if (i % 32 == 0) f.Tune(500 + open * (0.35f + 0.65f * (float)Math.Sin(Math.Min(1, (float)i / n) * Math.PI)), 3.6f, Rate);
                f.Run(v * 0.25f + noise.Next() * 0.10f * Exp(-t * 60));
                Put(at + i, f.Band * loud * Exp(-t * 9) * Math.Min(1, i / 40f) * Math.Min(1, (n - i) / 200f), 0.28f, 0.25f);
            }
        }

        void Kick(int at, float loud) { for (int i = 0; i < Rate / 3; i++) { float t = (float)i / Rate; Put(at + i, Synth.Drive(Synth.Sin(48 * t + 2.0f * (1 - Exp(-t * 40)) / 6.28f * 3f) * 1.6f) * loud * Exp(-t * 11), 0.5f, 0f); } }

        void Snare(int at, float loud)
        {
            var f = new Filter(2100, 0.8f, Rate);
            for (int i = 0; i < Rate / 4; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, (f.Band * Exp(-t * 17) + Synth.Sin(192 * t) * Exp(-t * 26) * 0.6f) * loud, 0.52f, 0.12f); }
        }

        void Hat(int at, float loud, float ring)
        {
            var f = new Filter(8200, 0.9f, Rate);
            int n = (int)(Rate * 0.05f * ring);
            for (int i = 0; i < n; i++) { float t = (float)i / Rate; f.Run(noise.Next()); Put(at + i, f.High * loud * Exp(-t * 60 / ring) * Math.Min(1, (n - i) / 100f), 0.64f, 0f); }
        }

        void Conga(int at, float hz, float loud, float pan)
        {
            for (int i = 0; i < Rate / 5; i++) { float t = (float)i / Rate; Put(at + i, (Synth.Sin(hz * t + 0.35f * (1 - Exp(-t * 60))) * Exp(-t * 17) + noise.Next() * 0.25f * Exp(-t * 140)) * loud, pan, 0.15f); }
        }

        void Brass(int at, int length, int[] notes, float loud)
        {
            foreach (int note in notes)
            {
                float hz = CitySynth.Hz(note);
                var f = new Filter(600, 1, Rate);
                for (int i = 0; i < length; i++)
                {
                    float t = (float)i / Rate, on = Math.Min(1, i / 300f) * Math.Min(1, (length - i) / 900f);
                    if (i % 32 == 0) f.Tune(600 + 2900 * Exp(-t * 6), 1.1f, Rate);
                    f.Run(CitySynth.Saw(hz * t * (1 - 0.03f * Exp(-t * 60))) + CitySynth.Saw(hz * 1.005f * t));
                    Put(at + i, f.Low * loud * on * (0.45f + 0.55f * Exp(-t * 4)), 0.40f + 0.05f * (note % 5), 0.35f);
                }
            }
        }

        // One in a sixteenth: which step of the bar, how far above the root, how long.
        static readonly (int step, int up, int length)[] line = { (0, 0, 2), (3, 0, 1), (4, 12, 1), (6, 10, 2), (8, 0, 1), (10, 7, 2), (12, 10, 1), (13, 12, 1), (14, 7, 2) };

        void Cool(int at, int bar)
        {
            int root = Roots[bar];
            foreach (var (step, up, length) in line) if (bar % 4 != 3 || step < 12) Bass(at + step * Step, root + up, length, 0.62f);
            if (bar % 4 == 3) for (int i = 0; i < 4; i++) Bass(at + (12 + i) * Step, root + new[] { 10, 7, 5, 3 }[i], 1, 0.62f);
            for (int i = 0; i < 16; i++) Hat(at + i * Step, i % 4 == 2 ? 0.20f : i % 2 == 0 ? 0.13f : 0.07f, i % 8 == 6 ? 2.4f : 1f);
            Kick(at, 0.75f); Kick(at + 7 * Step, 0.5f); Kick(at + 10 * Step, 0.65f);
            Snare(at + 4 * Step, 0.42f); Snare(at + 12 * Step, 0.46f);
            int[] chord = { root + 24, root + 27, root + 31, root + 34 };
            foreach (int step in new[] { 2, 5, 7, 11, 14 }) Wah(at + step * Step, chord, 1300 + 900 * ((step * 7 + bar) % 3), 0.34f, Step * (step % 2 == 0 ? 1 : 2) * 3 / 4);
        }

        void Hot(int at, int bar)
        {
            int root = Roots[bar];
            // Congas that never stop, a second snare, and horns that shout every other bar.
            for (int i = 0; i < 16; i++)
            {
                if (new[] { 0, 3, 6, 8, 11, 14 }[i % 6] == i || i % 3 == 0) Conga(at + i * Step, i % 4 == 0 ? 210 : i % 5 == 0 ? 330 : 262, 0.34f + 0.12f * (i % 4 == 0 ? 1 : 0), i % 2 == 0 ? 0.25f : 0.75f);
                Hat(at + i * Step, 0.17f, 1f);
            }
            for (int i = 0; i < 4; i++) Kick(at + i * 4 * Step, 0.72f);
            Snare(at + 4 * Step, 0.5f); Snare(at + 12 * Step, 0.55f); Snare(at + 15 * Step, 0.22f);
            for (int i = 0; i < 8; i++) Bass(at + i * 2 * Step, root + (i % 2 == 0 ? 0 : 12), 1, 0.34f);
            int[] high = { root + 24, root + 27, root + 31, root + 36 };
            if (bar % 2 == 0) { Brass(at, Step * 3 / 2, high, 0.20f); Brass(at + 3 * Step, Step, high, 0.18f); Brass(at + 6 * Step, Step * 5, new[] { root + 22, root + 27, root + 31, root + 34 }, 0.18f); }
            else { Brass(at + 10 * Step, Step, high, 0.18f); Brass(at + 12 * Step, Step, high, 0.19f); Brass(at + 14 * Step, Step * 2, new[] { root + 25, root + 28, root + 32, root + 37 }, 0.21f); }
        }
    }
}
