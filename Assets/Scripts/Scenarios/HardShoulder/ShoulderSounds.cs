using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using Robbery;
using UnityEngine;

namespace Shoulder
{
    /// <summary>What it all sounds like. The first four are the music: for the sun and for the rain, and to each what comes on top when it gets close.</summary>
    public enum ShoulderNoise
    {
        Sun, SunClose, Rain, RainClose, Engine, Wind, Drops, Blaze,
        Shotgun, Pistol, Silenced, Dry, Load, Shell, Swing, Thud, Blade, Clang, Ring, Glass, Crash, Cones, Scrape, Boom, Emp, Beep, Gas, Tear, Step, Brake, Door, Whoosh, Sting, Count
    }

    /// <summary>Works them all out in the background the first time the game is played, and keeps them. The tools are Heist's: see HeistSynth.</summary>
    public static class ShoulderSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)ShoulderNoise.Count];
        static readonly Queue<KeyValuePair<ShoulderNoise, Samples>> made = new Queue<KeyValuePair<ShoulderNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(ShoulderNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)ShoulderNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Hard Shoulder sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)ShoulderNoise.Count) return;
                Samples samples = null;
                try { samples = ShoulderSynth.Make((ShoulderNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<ShoulderNoise, Samples>((ShoulderNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<ShoulderNoise, Samples> one;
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

    /// <summary>The sounds themselves, made from nothing but sines, saws and noise.</summary>
    public static class ShoulderSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        // ---------------------------------------------------------------- the music

        /// <summary>Eight bars that go round. A step is a sixteenth.</summary>
        const int Bars = 8;

        /// <summary>Adds one sound to a piece that goes round: what hangs over its end comes in at its start.</summary>
        static void Put(float[] o, int at, float seconds, Func<float, float> v)
        {
            int n = (int)(seconds * Rate), fade = Rate / 80;
            for (int i = 0; i < n; i++) o[(at + i) % o.Length] += v((float)i / Rate) * Math.Min(1f, (n - i) / (float)fade);
        }

        static Samples Done(float[] o, float loud)
        {
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < o.Length; i++) o[i] = Synth.Drive(o[i] / peak * 1.6f) * loud;
            return new Samples(o);
        }

        static void Room(float[] o, float late, float back)
        {
            int n = (int)(late * Rate);
            for (int turn = 0; turn < 2; turn++) for (int i = 0; i < o.Length; i++) o[i] += back * (turn == 0 ? 1f : 0.35f) * o[(i - n + o.Length) % o.Length];
        }

        static void Drum(float[] o, int at, float from, float to, float fall, float loud, int seed, float skin)
        {
            var hiss = new Hiss(seed); var f = new Filter(900f, 0.8f); float phase = 0f;
            Put(o, at, 0.7f, t => { f.Run(hiss.Next()); phase += (to + (from - to) * Exp(-t * 30f)) / Rate; return loud * (Sin(phase) * Exp(-t * fall) + skin * f.Band * Exp(-t * 30f)); });
        }

        /// <summary>D, B flat, F, C: the root of each bar.</summary>
        static readonly int[] roots = { 38, 38, 34, 34, 41, 41, 36, 37 };

        /// <summary>A big orchestra in a hurry: low strings that saw away, and drums as large as barrels. 126 to the minute.</summary>
        static Samples Sun()
        {
            int step = (int)(Rate * 60f / 126f / 4f);
            var o = new float[step * 16 * Bars];
            int[] saw = { 0, 0, 12, 0, 0, 7, 0, 0, 12, 0, 0, 7, 0, 3, 5, 7 };
            for (int b = 0; b < Bars; b++)
                for (int s = 0; s < 16; s++)
                {
                    float hz = HeistSynth.Hz(roots[b] + saw[s]), hard = s % 4 == 0 ? 1f : 0.62f;
                    var f = new Filter(700f, 1.1f); float p1 = 0f, p2 = 0.3f;
                    Put(o, (b * 16 + s) * step, 0.16f, t =>
                    {
                        p1 += hz / Rate; p2 += hz * 1.007f / Rate;
                        f.Tune(520f + 1500f * Exp(-t * 26f) * hard, 1.1f); f.Run(HeistSynth.Saw(p1) + HeistSynth.Saw(p2));
                        return 0.34f * hard * f.Low * Clamp01(t * 300f) * Exp(-t * 11f);
                    });
                }
            int[] beats = { 0, 6, 8, 14 };
            for (int b = 0; b < Bars; b++) foreach (int s in beats) Drum(o, (b * 16 + s) * step, 130f, s == 0 ? 46f : 62f, 7f, s == 0 ? 0.95f : 0.6f, b * 16 + s, 0.8f);
            Room(o, 0.13f, 0.22f);
            return Done(o, 0.75f);
        }

        /// <summary>What comes on top: horns, and a snare that doesn't stop.</summary>
        static Samples SunClose()
        {
            int step = (int)(Rate * 60f / 126f / 4f);
            var o = new float[step * 16 * Bars];
            int[,] horns = { { 0, 62, 10 }, { 12, 65, 4 }, { 16, 69, 14 }, { 32, 70, 10 }, { 44, 69, 4 }, { 48, 65, 14 }, { 64, 72, 10 }, { 76, 69, 4 }, { 80, 65, 14 }, { 96, 67, 12 }, { 112, 69, 6 }, { 120, 73, 7 } };
            for (int i = 0; i < horns.GetLength(0); i++)
                foreach (int under in new[] { 0, -12, -5 })
                {
                    float hz = HeistSynth.Hz(horns[i, 1] + under), lasts = horns[i, 2] * step / (float)Rate, p = 0f; var f = new Filter(900f, 1f);
                    Put(o, horns[i, 0] * step, lasts + 0.2f, t =>
                    {
                        p += hz * (1f + 0.004f * Sin(5f * t) * Clamp01(t * 2f - 0.5f)) / Rate;
                        float a = Clamp01(t * 14f) * (t < lasts ? 1f : Exp(-(t - lasts) * 18f));
                        f.Tune(500f + 1900f * a * (0.6f + 0.4f * Clamp01(t * 3f)), 1f); f.Run(HeistSynth.Saw(p));
                        return (under == 0 ? 0.36f : 0.24f) * a * f.Low;
                    });
                }
            for (int s = 0; s < 16 * Bars; s++)
            {
                float loud = s % 8 == 4 ? 0.5f : s % 2 == 0 ? 0.16f : 0.09f; var hiss = new Hiss(s + 40); var f = new Filter(2300f, 0.8f);
                Put(o, s * step, 0.14f, t => { f.Run(hiss.Next()); return loud * (f.Band + 0.4f * f.High + 0.5f * Sin(190f * t) * Exp(-t * 30f)) * Exp(-t * 26f); });
            }
            Room(o, 0.16f, 0.26f);
            return Done(o, 0.62f);
        }

        /// <summary>The same way home in the rain: a synthesizer's bass, a pad, a drum machine. 104 to the minute.</summary>
        static Samples Rain()
        {
            int step = (int)(Rate * 60f / 104f / 4f);
            var o = new float[step * 16 * Bars];
            for (int b = 0; b < Bars; b++)
            {
                for (int s = 0; s < 16; s += 2)
                {
                    float hz = HeistSynth.Hz(roots[b] + (s == 6 || s == 14 ? 12 : 0)), p1 = 0f, p2 = 0f; var f = new Filter(400f, 2.2f);
                    Put(o, (b * 16 + s) * step, 0.25f, t => { p1 += hz / Rate; p2 += hz * 1.01f / Rate; f.Tune(260f + 1400f * Exp(-t * 14f), 2.2f); f.Run(HeistSynth.Saw(p1) + 0.7f * HeistSynth.Saw(p2)); return 0.42f * f.Low * Clamp01(t * 300f) * Exp(-t * 6f); });
                }
                foreach (int n in new[] { 12, 19, 24, 27 })
                {
                    float hz = HeistSynth.Hz(roots[b] + (n == 27 ? b % 8 < 2 || b == 7 ? 27 : 28 : n)), lasts = 16f * step / Rate, p1 = 0f, p2 = 0.4f; var f = new Filter(900f, 0.8f);
                    Put(o, b * 16 * step, lasts + 0.5f, t => { p1 += hz * 0.997f / Rate; p2 += hz * 1.004f / Rate; f.Tune(700f + 500f * Sin(t * 0.23f), 0.8f); f.Run(HeistSynth.Saw(p1) + HeistSynth.Saw(p2)); return 0.075f * f.Low * Clamp01(t * 2.5f) * Clamp01((lasts + 0.5f - t) * 2f); });
                }
                foreach (int s in new[] { 0, 7, 8 }) Drum(o, (b * 16 + s) * step, 150f, 48f, 9f, s == 7 ? 0.5f : 0.85f, b + s, 0.3f);
                foreach (int s in new[] { 4, 12 })
                {
                    var hiss = new Hiss(b * 9 + s); var f = new Filter(1700f, 0.6f);
                    Put(o, (b * 16 + s) * step, 0.3f, t => { f.Run(hiss.Next()); return 0.5f * (f.Band + 0.5f * f.High) * (t < 0.17f ? 0.75f + 0.25f * Exp(-t * 30f) : Exp(-(t - 0.17f) * 60f)); }); // cut off, as they did then
                }
            }
            Room(o, 60f / 104f * 0.75f, 0.18f);
            return Done(o, 0.72f);
        }

        /// <summary>On top of it: a lead that runs up and down, and a hi-hat.</summary>
        static Samples RainClose()
        {
            int step = (int)(Rate * 60f / 104f / 4f);
            var o = new float[step * 16 * Bars];
            int[] run = { 24, 31, 36, 31, 27, 31, 36, 39, 24, 31, 36, 31, 41, 39, 36, 31 };
            for (int s = 0; s < 16 * Bars; s++)
            {
                int b = s / 16, n = roots[b] + run[s % 16];
                if (roots[b] == 34 || roots[b] == 41 || roots[b] == 36) n += run[s % 16] == 27 || run[s % 16] == 39 ? 1 : 0; // these are major
                float hz = HeistSynth.Hz(n), p = 0f; var f = new Filter(1800f, 1.8f);
                Put(o, s * step, 0.22f, t => { p += hz / Rate; f.Tune(900f + 2600f * Exp(-t * 16f), 1.8f); f.Run((p - (float)Math.Floor(p) < 0.4f ? 1f : -1f) + 0.4f * HeistSynth.Saw(p * 2f)); return 0.22f * f.Low * Clamp01(t * 400f) * Exp(-t * 12f); });
                var hiss = new Hiss(s + 7); var h = new Filter(8200f, 0.8f); bool open = s % 4 == 2;
                Put(o, s * step, open ? 0.2f : 0.06f, t => { h.Run(hiss.Next()); return (open ? 0.12f : 0.07f) * h.High * Exp(-t * (open ? 14f : 60f)); });
            }
            Room(o, 60f / 104f * 0.75f, 0.32f);
            return Done(o, 0.55f);
        }

        // ---------------------------------------------------------------- everything else

        static Samples Gun(float seconds, float loud, float low, float fall, float bright, float tail, int seed)
        {
            var hiss = new Hiss(seed); Filter a = new Filter(low, 0.7f), b = new Filter(bright, 0.7f), c = new Filter(500f, 0.6f); float phase = 0f;
            return HeistSynth.One(seconds, loud, t =>
            {
                float n = hiss.Next(); a.Run(n); b.Run(n); c.Run(n);
                phase += (48f + 160f * Exp(-t * 40f)) / Rate;
                return Synth.Drive(2.6f * (Sin(phase) * Exp(-t * fall) + 1.3f * a.Band * Exp(-t * fall * 1.4f) + b.High * Exp(-t * 60f) + tail * c.Low * Exp(-t * 4.5f)));
            });
        }

        public static Samples Make(ShoulderNoise noise)
        {
            var hiss = new Hiss(311 + (int)noise * 17);
            Filter a, b;
            float phase = 0f, bits = 0f;
            switch (noise)
            {
                case ShoulderNoise.Sun: return Sun();
                case ShoulderNoise.SunClose: return SunClose();
                case ShoulderNoise.Rain: return Rain();
                case ShoulderNoise.RainClose: return RainClose();
                case ShoulderNoise.Engine: // a big diesel: six knocks to a turn, 21 turns a second, so that it goes round in whole turns
                    a = new Filter(240f, 0.9f); b = new Filter(1300f, 1f);
                    return HeistSynth.Round(2f, 0.8f, t =>
                    {
                        float knock = t * 63f; knock -= (float)Math.Floor(knock); float each = 0.8f + 0.2f * Sin(t * 10.5f);
                        a.Run(HeistSynth.Saw(t * 31.5f) * 0.6f + HeistSynth.Saw(t * 63f) * 0.5f + hiss.Next() * 0.4f); b.Run(hiss.Next());
                        return Synth.Drive(1.5f * (a.Low + 0.45f * Sin(63f * t) + 0.25f * b.Band * Exp(-knock * 7f) * each));
                    });
                case ShoulderNoise.Wind:
                    a = new Filter(520f, 0.9f);
                    return HeistSynth.Round(4f, 0.6f, t => { a.Tune(520f + 190f * Sin(t * 0.5f) + 90f * Sin(t * 1.75f), 0.9f); a.Run(hiss.Next()); return a.Band; });
                case ShoulderNoise.Drops:
                    a = new Filter(4600f, 0.6f); b = new Filter(1100f, 0.7f); float drop = 0f, ring = 0f;
                    return HeistSynth.Round(5f, 0.5f, t =>
                    {
                        float n = hiss.Next(); a.Run(n); b.Run(n);
                        if (hiss.Range(0f, 1f) < 0.0014f) { drop = hiss.Range(0.2f, 1f); ring = hiss.Range(700f, 2100f); }
                        drop *= 0.995f; phase += ring / Rate;
                        return a.High * 0.35f + b.Band * 0.3f + 0.34f * drop * Sin(phase); // on a tin roof
                    });
                case ShoulderNoise.Blaze:
                    a = new Filter(300f, 0.7f); b = new Filter(2600f, 0.9f);
                    return HeistSynth.Round(4f, 0.6f, t => { float n = hiss.Next(); a.Run(n); b.Run(n); if (hiss.Range(0f, 1f) < 0.0007f) bits = 1f; bits *= 0.992f; return a.Low * (0.8f + 0.2f * Sin(t * 2.75f)) + b.Band * bits * 0.9f; });
                case ShoulderNoise.Shotgun: return Gun(1.1f, 1f, 700f, 9f, 3000f, 0.9f, 71);
                case ShoulderNoise.Pistol: return Gun(0.65f, 0.95f, 1300f, 16f, 3600f, 0.55f, 72);
                case ShoulderNoise.Silenced:
                    a = new Filter(1500f, 1.1f);
                    return HeistSynth.One(0.22f, 0.7f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 34f) + 0.6f * Sin((190f - 300f * t) * t) * Exp(-t * 40f) + (t > 0.06f ? 0.25f * a.High * Exp(-(t - 0.06f) * 130f) : 0f); });
                case ShoulderNoise.Dry:
                    a = new Filter(3000f, 2f);
                    return HeistSynth.One(0.09f, 0.6f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 90f) + 0.4f * Sin(1700f * t) * Exp(-t * 120f); });
                case ShoulderNoise.Load: // a magazine goes in, the slide goes home
                case ShoulderNoise.Shell:
                    bool shell = noise == ShoulderNoise.Shell;
                    a = new Filter(2200f, 1.6f);
                    float Clack(float t, float at, float hz) => t < at ? 0f : (a.Band * 1.2f + 0.5f * Sin(hz * (t - at))) * Exp(-(t - at) * 48f);
                    return HeistSynth.One(shell ? 0.4f : 1.1f, 0.7f, t => { a.Run(hiss.Next()); return shell ? Clack(t, 0.02f, 420f) + Clack(t, 0.20f, 640f) : Clack(t, 0.05f, 500f) + 1.2f * Clack(t, 0.62f, 330f) + Clack(t, 0.86f, 900f); });
                case ShoulderNoise.Swing: case ShoulderNoise.Whoosh:
                    bool wide = noise == ShoulderNoise.Whoosh;
                    a = new Filter(600f, 1.5f);
                    return HeistSynth.One(wide ? 0.8f : 0.34f, 0.7f, t => { float u = wide ? t / 0.8f : t / 0.34f; a.Tune((wide ? 260f : 420f) + 1500f * Sin(u * 0.5f), 1.5f); a.Run(hiss.Next()); return a.Band * Sin(u * 0.5f); });
                case ShoulderNoise.Thud:
                    a = new Filter(1300f, 0.8f);
                    return HeistSynth.One(0.42f, 0.95f, t => { a.Run(hiss.Next()); phase += (55f + 170f * Exp(-t * 36f)) / Rate; return Synth.Drive(2.2f * (Sin(phase) * Exp(-t * 12f) + a.Band * 1.3f * Exp(-t * 44f))); });
                case ShoulderNoise.Blade:
                    a = new Filter(4200f, 2f);
                    return HeistSynth.One(0.4f, 0.75f, t => { a.Run(hiss.Next()); return a.Band * Exp(-t * 20f) * Clamp01(t * 120f) + 0.35f * Sin(150f * t) * Exp(-t * 26f); });
                case ShoulderNoise.Clang: case ShoulderNoise.Ring: // a steel clipboard; and the pole of a sign
                    float deep = noise == ShoulderNoise.Clang ? 1f : 0.55f; a = new Filter(3000f, 1f);
                    return HeistSynth.One(0.7f, 0.85f, t => { a.Run(hiss.Next()); return 0.5f * Sin(610f * deep * t) * Exp(-t * 9f) + 0.4f * Sin(1490f * deep * t) * Exp(-t * 13f) + 0.3f * Sin(2733f * deep * t) * Exp(-t * 18f) + a.High * Exp(-t * 80f); });
                case ShoulderNoise.Glass:
                    a = new Filter(5200f, 1f); float tink = 0f, hz = 3000f;
                    return HeistSynth.One(1.1f, 0.8f, t =>
                    {
                        a.Run(hiss.Next());
                        if (hiss.Range(0f, 1f) < 0.0016f * Exp(-t * 2f)) { tink = hiss.Range(0.3f, 1f); hz = hiss.Range(2300f, 6800f); }
                        tink *= 0.9972f; phase += hz / Rate;
                        return a.High * (Exp(-t * 22f) + 0.25f * Exp(-t * 5f)) + 0.6f * tink * Sin(phase) * Exp(-t * 1.6f);
                    });
                case ShoulderNoise.Crash:
                    a = new Filter(620f, 0.7f); b = new Filter(3400f, 0.8f);
                    return HeistSynth.One(1.5f, 1f, t =>
                    {
                        float n = hiss.Next(); a.Run(n); b.Run(n);
                        if (hiss.Range(0f, 1f) < 0.0024f) bits = hiss.Range(0.3f, 1f);
                        bits *= 0.997f; phase += (44f + 130f * Exp(-t * 18f)) / Rate;
                        return Synth.Drive(2.4f * (Sin(phase) * Exp(-t * 6f) + a.Band * 1.3f * Exp(-t * 6f) + 0.25f * Sin(388f * t) * Exp(-t * 8f) + b.Band * 0.8f * (Exp(-t * 14f) + bits * Exp(-t * 3f))));
                    });
                case ShoulderNoise.Cones: // plastic and planks
                    a = new Filter(850f, 1.6f);
                    return HeistSynth.One(0.5f, 0.8f, t => { a.Run(hiss.Next()); float u = t % 0.11f; return a.Band * Exp(-u * 60f) * Exp(-t * 6f) + 0.5f * Sin(210f * t) * Exp(-u * 45f) * Exp(-t * 8f); });
                case ShoulderNoise.Scrape:
                    a = new Filter(2400f, 1.8f); b = new Filter(480f, 1f);
                    return HeistSynth.One(0.4f, 0.75f, t => { float n = hiss.Next(); a.Tune(2400f + 500f * Sin(t * 13f), 1.8f); a.Run(n); b.Run(n); return (a.Band + b.Band * 0.8f + 0.2f * Sin(1240f * t + 0.5f * Sin(77f * t))) * Sin(Clamp01(t / 0.4f) * 0.5f); });
                case ShoulderNoise.Boom:
                    a = new Filter(260f, 0.7f); b = new Filter(2200f, 0.7f);
                    return HeistSynth.One(2.6f, 1f, t =>
                    {
                        float n = hiss.Next(); a.Run(n); b.Run(n);
                        if (hiss.Range(0f, 1f) < 0.0014f) bits = hiss.Range(0.2f, 0.8f);
                        bits *= 0.997f; phase += (30f + 90f * Exp(-t * 9f)) / Rate;
                        return Synth.Drive(3.2f * (Sin(phase) * Exp(-t * 2.6f) + 1.5f * a.Low * Exp(-t * 1.9f) + b.Band * (0.9f * Exp(-t * 11f) + 0.4f * bits * Exp(-t * 1.7f))));
                    });
                case ShoulderNoise.Emp: // everything that runs on current goes down at once
                    a = new Filter(1400f, 1.4f);
                    return HeistSynth.One(3.4f, 0.95f, t =>
                    {
                        a.Tune(300f + 4200f * Exp(-t * 2.2f), 1.4f); a.Run(hiss.Next()); phase += (28f + 1500f * Exp(-t * 2.6f)) / Rate;
                        return Synth.Drive(1.7f * (0.7f * Sin(phase + 0.5f * Sin(phase * 0.5f)) * Exp(-t * 1.1f) + a.Band * Exp(-t * 1.6f) + Sin(41f * t) * Exp(-t * 1.4f)));
                    });
                case ShoulderNoise.Beep: return HeistSynth.One(0.2f, 0.5f, t => (Sin(988f * t) + 0.4f * Sin(1976f * t) + 0.2f * Sin(2964f * t)) * Clamp01(t * 200f) * Clamp01((0.16f - t) * 60f));
                case ShoulderNoise.Gas:
                    a = new Filter(3800f, 0.8f);
                    return HeistSynth.One(2.6f, 0.55f, t => { a.Run(hiss.Next()); return (a.Band + 0.4f * a.High) * Clamp01(t * 9f) * Exp(-t * 1.0f) + (t < 0.2f ? 0.6f * Sin(520f * t) * Exp(-t * 30f) : 0f); });
                case ShoulderNoise.Tear: // a bandage comes off its roll
                    a = new Filter(2900f, 1.2f);
                    return HeistSynth.One(0.6f, 0.5f, t => { a.Tune(2100f + 2600f * t, 1.2f); a.Run(hiss.Next()); if (hiss.Range(0f, 1f) < 0.02f) bits = 1f; bits *= 0.985f; return a.Band * (0.3f + bits) * Sin(Clamp01(t / 0.6f) * 0.5f); });
                case ShoulderNoise.Step:
                    a = new Filter(700f, 0.9f);
                    return HeistSynth.One(0.12f, 0.5f, t => { a.Run(hiss.Next()); return (a.Band + 0.6f * Sin(95f * t)) * Exp(-t * 45f); });
                case ShoulderNoise.Brake: // the air goes out, the tyres hold
                    a = new Filter(1500f, 5f); b = new Filter(3500f, 0.8f);
                    return HeistSynth.One(3.2f, 0.75f, t => { float n = hiss.Next(); a.Tune(1150f - 160f * t + 40f * Sin(t * 9f), 5f); a.Run(n); b.Run(n); return a.Band * Clamp01(t * 6f) * Clamp01((2.7f - t) * 2f) + (t > 2.7f ? 1.1f * b.Band * Exp(-(t - 2.7f) * 9f) : 0f); });
                case ShoulderNoise.Door:
                    a = new Filter(900f, 1.2f);
                    return HeistSynth.One(0.45f, 0.75f, t => { a.Run(hiss.Next()); return a.Band * (Exp(-t * 60f) + (t > 0.14f ? 1.2f * Exp(-(t - 0.14f) * 32f) : 0f)) + (t > 0.14f ? 0.8f * Sin(88f * (t - 0.14f)) * Exp(-(t - 0.14f) * 18f) : 0f); });
                default: // how it ends: a low chord and a drum
                    a = new Filter(1300f, 1.1f); float[] notes = { HeistSynth.Hz(26), HeistSynth.Hz(38), HeistSynth.Hz(45), HeistSynth.Hz(53), HeistSynth.Hz(57) };
                    return HeistSynth.One(3.6f, 0.85f, t =>
                    {
                        float v = 0f;
                        foreach (float n in notes) v += HeistSynth.Saw(n * t) + HeistSynth.Saw(n * 1.005f * t);
                        a.Tune(300f + 1700f * Clamp01(t * 5f) * Exp(-t * 0.9f), 1.1f); a.Run(v * 0.3f); phase += (40f + 110f * Exp(-t * 20f)) / Rate;
                        return a.Low * Clamp01(t * 30f) * Exp(-t * 1.0f) + 1.2f * Sin(phase) * Exp(-t * 3.5f);
                    });
            }
        }
    }
}
