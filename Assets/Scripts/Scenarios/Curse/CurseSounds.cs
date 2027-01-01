using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Cursed
{
    /// <summary>What the house can sound like.</summary>
    public enum CurseNoise
    {
        Dread, Chase, // the music
        Rain, Croak, Television, Clock, MusicBox,
        Heart, Step1, Step2, Step3, Tile1, Tile2, Foot1, Foot2, Foot3, Boards, Moan, Lunge, Passed, Relief,
        Slam, Rattle, Burst, Creak, Thunder1, Thunder2, Bell, Scream,
        Pulse, Freeze,
        Count
    }

    /// <summary>Works all of them out in the background the first time the game is played, and keeps them.</summary>
    public static class CurseSounds
    {
        static readonly AudioClip[] clips = new AudioClip[(int)CurseNoise.Count];
        static readonly Queue<KeyValuePair<CurseNoise, Samples>> made = new Queue<KeyValuePair<CurseNoise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(CurseNoise noise) => clips[(int)noise];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)CurseNoise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Curse sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)CurseNoise.Count) return;
                Samples samples = null;
                try { samples = CurseSynth.Make((CurseNoise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<CurseNoise, Samples>((CurseNoise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<CurseNoise, Samples> one;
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
    public static class CurseSynth
    {
        const int Rate = Synth.Rate;

        static float Sin(float p) => Synth.Sin(p);
        static float Drive(float v) => Synth.Drive(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Smooth(float a, float b, float v) { v = Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        /// <summary>Quickly up at `at`, then dying away.</summary>
        static float Hit(float t, float at, float fall) => t < at ? 0f : Math.Min(1f, (t - at) * 700f) * Exp(-(t - at) * fall);
        /// <summary>A hump of this width around `at`.</summary>
        static float Hump(float t, float at, float wide) => Exp(-(t - at) * (t - at) / (wide * wide));

        // ---------------------------------------------------------------- making them

        static float[] Fill(float seconds, Func<float, float> at)
        {
            var o = new float[(int)(Rate * seconds)];
            for (int i = 0; i < o.Length; i++) o[i] = at((float)i / Rate);
            return o;
        }

        static float[] Peak(float[] v, float to)
        {
            float peak = 1e-4f;
            foreach (float s in v) peak = Math.Max(peak, Math.Abs(s));
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>One sound, in a room: `wet` of it comes back off the walls. fades: seconds to fade out over at the end.</summary>
        static Samples One(float seconds, float loud, float wet, Func<float, float> at, float fades = 0.05f)
        {
            var o = Fill(seconds, at);
            if (wet > 0f) o = Room(o, wet, 0.80f);
            int fade = Math.Min(o.Length, (int)(Rate * fades));
            for (int i = 0; i < fade; i++) o[o.Length - 1 - i] *= (float)i / fade;
            return new Samples(Peak(o, loud));
        }

        /// <summary>Echoes: four combs and two all-passes. stay: how long they ring, below 1.</summary>
        static float[] Room(float[] dry, float wet, float stay, int spread = 0)
        {
            int[] combs = { 1557 + spread, 1617 + spread, 1491 + spread, 1277 + spread }, alls = { 225 + spread, 556 + spread };
            var sum = new float[dry.Length];
            foreach (int length in combs)
            {
                var line = new float[length];
                float dull = 0f;
                for (int i = 0, k = 0; i < dry.Length; i++, k = k + 1 == length ? 0 : k + 1)
                {
                    float v = line[k];
                    dull += (v - dull) * 0.55f;
                    line[k] = dry[i] + dull * stay;
                    sum[i] += v;
                }
            }
            foreach (int length in alls)
            {
                var line = new float[length];
                for (int i = 0, k = 0; i < dry.Length; i++, k = k + 1 == length ? 0 : k + 1)
                {
                    float v = line[k], into = sum[i] + v * 0.5f;
                    sum[i] = v - into * 0.5f;
                    line[k] = into;
                }
            }
            for (int i = 0; i < dry.Length; i++) sum[i] = dry[i] + sum[i] * wet * 0.25f;
            return sum;
        }

        /// <summary>Its end runs into its start. channel: what each ear hears.</summary>
        static Samples Round(float seconds, float loud, int channels, float wet, Func<int, Func<float, float>> channel)
        {
            int n = (int)(Rate * seconds), fade = (int)(Rate * 0.8f);
            var o = new float[n * channels];
            for (int c = 0; c < channels; c++)
            {
                var raw = Fill(seconds + 0.81f, channel(c));
                if (wet > 0f) raw = Room(raw, wet, 0.84f, c * 23);
                for (int i = 0; i < n; i++)
                {
                    float v = raw[i];
                    if (i < fade) { float k = (float)i / fade; v = v * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1 - k); }
                    o[i * channels + c] = v;
                }
            }
            return new Samples(Peak(o, loud), channels);
        }

        /// <summary>A throat: pulses `rate` a second, uneven, that ring in a mouth.</summary>
        sealed class Throat
        {
            Filter a, b, c;
            Hiss luck;
            float wait, pulse;
            public Throat(int seed, float f1, float f2, float f3) { luck = new Hiss(seed); a = new Filter(f1, 9f); b = new Filter(f2, 11f); c = new Filter(f3, 12f); }

            public float Next(float rate, float breath)
            {
                wait -= rate / Rate;
                if (wait <= 0f) { wait += 1f + luck.Range(-0.28f, 0.28f); pulse = luck.Range(0.6f, 1f); }
                pulse *= 0.93f;
                float v = pulse * 1.6f + luck.Next() * breath;
                a.Run(v); b.Run(v); c.Run(v);
                return a.Band * 1.4f + b.Band * 1.1f + c.Band * 0.6f;
            }
        }

        // ---------------------------------------------------------------- all of them

        public static Samples Make(CurseNoise noise)
        {
            var hiss = new Hiss(301 + (int)noise * 29);
            Filter a, b, c;
            float p = 0, q = 0, r = 0;
            switch (noise)
            {
                case CurseNoise.Dread: return Dread();
                case CurseNoise.Chase: return Chase();
                case CurseNoise.MusicBox: return MusicBox();

                // ---- Loops

                case CurseNoise.Rain: // on a roof and on glass
                    return Round(7f, 0.6f, 2, 0f, ear =>
                    {
                        var h = new Hiss(41 + ear * 7);
                        Filter roof = new Filter(520, 0.6f), glass = new Filter(3100, 0.8f), drop = new Filter(1900, 7f);
                        float tap = 0f, gust = 0f;
                        return t =>
                        {
                            float w = h.Next();
                            gust += (w - gust) * 0.0003f;
                            roof.Run(w); glass.Run(w);
                            if (h.Next() > 0.99925f) tap = h.Range(0.2f, 1f);
                            tap *= 0.985f;
                            drop.Run(tap * h.Next());
                            return roof.Low * (0.55f + gust * 14f) + glass.Band * 0.16f * (1f + gust * 25f) + drop.Band * 0.9f;
                        };
                    });
                case CurseNoise.Croak: // it, breathing: a rattle that starts and stops, and air dragged back in
                    return Round(5.6f, 0.8f, 1, 0.5f, ear =>
                    {
                        var low = new Throat(5, 560, 1040, 2500);
                        var air = new Filter(1500, 1.1f);
                        return t =>
                        {
                            float s = t % 5.6f, on = Smooth(0.2f, 0.5f, s) * (1f - Smooth(1.9f, 2.3f, s)) + 0.8f * Smooth(2.75f, 2.9f, s) * (1f - Smooth(3.5f, 3.7f, s)), suck = Hump(s, 4.6f, 0.42f);
                            float v = low.Next(24f + 15f * Smooth(0.3f, 1.6f, s) - 9f * Smooth(2.8f, 3.6f, s), 0.05f) * on;
                            air.Run(hiss.Next());
                            return v + air.Band * suck * 0.20f * (0.7f + 0.3f * Sin(s * 31f));
                        };
                    });
                case CurseNoise.Television: // turned down low: hum, hiss, and somebody who can't quite be made out
                    a = new Filter(3800, 0.7f); b = new Filter(620, 1.2f);
                    return Round(9f, 0.5f, 1, 0.3f, _ =>
                    {
                        var voice = new Throat(5, 430, 1020, 2300);
                        return t =>
                        {
                            float word = Mathf.Max(0f, Sin(t * 2.3f) + 0.7f * Sin(t * 5.1f + 0.2f) - 0.2f) * Smooth(0.35f, 0.6f, 0.5f + 0.5f * Sin(t * 0.21f));
                            b.Run(voice.Next(96f + 22f * Sin(t * 1.9f) + 14f * Sin(t * 4.7f), 0.10f) * word);
                            a.Run(hiss.Next());
                            return b.Low * 0.9f + a.Band * 0.10f + 0.05f * Sin(t * 60f) + 0.03f * Sin(t * 120f);
                        };
                    });
                case CurseNoise.Clock:
                    a = new Filter(1300, 9f); b = new Filter(2700, 12f); c = new Filter(240, 4f);
                    return Round(4f, 0.6f, 1, 0.35f, _ => t =>
                    {
                        float s = t % 1f;
                        bool tock = (int)t % 2 == 1;
                        float v = hiss.Next() * (Hit(s, 0f, 260f) + 0.4f * Hit(s, 0.045f, 300f));
                        a.Run(v * (tock ? 0.4f : 1f)); b.Run(v * (tock ? 1f : 0.5f)); c.Run(v);
                        return a.Band + b.Band * 0.6f + c.Band * 1.6f;
                    });

                // ---- Bodies

                case CurseNoise.Heart:
                    return One(0.55f, 0.95f, 0f, t => Drive((Sin((52 - 14 * t) * t) * Hit(t, 0f, 17f) + 0.7f * Sin((46 - 12 * (t - 0.19f)) * (t - 0.19f)) * Hit(t, 0.19f, 15f)) * 1.8f));
                case CurseNoise.Step1: case CurseNoise.Step2: case CurseNoise.Step3: // a shoe on old boards
                {
                    int k = noise - CurseNoise.Step1;
                    a = new Filter(190 + k * 24, 3f); b = new Filter(820 + k * 130, 2f); c = new Filter(330 + k * 41, 14f);
                    return One(0.42f, 0.75f, 0.35f, t =>
                    {
                        float w = hiss.Next(), v = w * (Hit(t, 0f, 75f) + 0.5f * Hit(t, 0.055f + k * 0.008f, 95f));
                        a.Run(v); b.Run(v); c.Run(v);
                        return Drive(a.Band * 2.6f + b.Band * 0.55f + c.Band * 0.8f + Sin(82 * t) * Hit(t, 0f, 42f) * 0.6f);
                    });
                }
                case CurseNoise.Tile1: case CurseNoise.Tile2: // on stone: a click with an echo
                {
                    int k = noise - CurseNoise.Tile1;
                    a = new Filter(1650 + k * 210, 3f); b = new Filter(420, 1.5f);
                    return One(0.6f, 0.65f, 0.9f, t =>
                    {
                        float v = hiss.Next() * (Hit(t, 0f, 170f) + 0.45f * Hit(t, 0.062f, 190f));
                        a.Run(v); b.Run(v);
                        return a.Band * 1.1f + b.Band * 0.9f + Sin(120 * t) * Hit(t, 0f, 60f) * 0.35f;
                    });
                }
                case CurseNoise.Foot1: case CurseNoise.Foot2: case CurseNoise.Foot3: // bare and wet; the other one is dragged after it
                {
                    int k = noise - CurseNoise.Foot1;
                    a = new Filter(640 + k * 90, 1.2f); b = new Filter(1500, 1.4f); c = new Filter(2600, 2f);
                    return One(1.05f, 0.9f, 0.6f, t =>
                    {
                        float w = hiss.Next(), slap = Hit(t, 0f, 48f), drag = Smooth(0.18f, 0.42f, t) * (1f - Smooth(0.55f, 0.92f, t));
                        if (hiss.Next() > 0.996f) p = 1f;
                        p *= 0.992f;
                        a.Run(w * slap); b.Run(w * slap); c.Tune(1300 + 700 * drag + 250 * k, 2f); c.Run(w * drag * (0.45f + p));
                        return Drive(Sin((66 - 20 * t) * t) * Hit(t, 0f, 19f) * 1.5f + a.Band * 2.2f + b.Band * 0.8f) + c.Band * 0.42f;
                    });
                }
                case CurseNoise.Lunge:
                    a = new Filter(700, 1.2f);
                    return One(0.42f, 0.7f, 0.2f, t =>
                    {
                        float hump = Hump(t, 0.13f, 0.085f);
                        a.Tune(380 + 1500 * hump, 1.2f);
                        a.Run(hiss.Next());
                        return a.Band * hump + 0.35f * Sin(75 * t) * Hit(t, 0.02f, 18f);
                    });

                // ---- The curse

                case CurseNoise.Passed: // drawn in, then struck: a low cluster, and something hissing in the ear
                {
                    float[] notes = { 55f, 58.3f, 77.8f, 82.4f, 116.5f, 174.6f, 185f };
                    var phase = new float[notes.Length];
                    var croak = new Throat(77, 640, 1180, 2700);
                    a = new Filter(2600, 1.2f); b = new Filter(900, 0.8f);
                    return One(3.6f, 0.97f, 0.7f, t =>
                    {
                        float draw = t < 0.22f ? (t / 0.22f) * (t / 0.22f) : 0f, chord = 0f, w = hiss.Next();
                        for (int i = 0; i < notes.Length; i++)
                        {
                            phase[i] = (phase[i] + notes[i] * (1f + 0.004f * Sin(t * (3f + i * 0.7f))) / Rate) % 1f;
                            chord += (2f * phase[i] - 1f) * (i > 4 ? 0.6f : 1f);
                        }
                        b.Tune(180 + 2600 * Exp(-Math.Max(0f, t - 0.22f) * 5f), 0.8f);
                        b.Run(chord * 0.3f);
                        a.Run(w);
                        return Drive(b.Low * Hit(t, 0.22f, 1.3f) * 1.7f + Sin((48 - 9 * Math.Min(1.5f, t)) * t) * Hit(t, 0.22f, 2.6f) * 1.3f) + a.Band * (draw * 0.8f + 0.14f * Hump(t, 1.2f, 0.5f)) + croak.Next(31f - 5f * t, 0.05f) * Smooth(0.5f, 0.8f, t) * (1f - Smooth(1.5f, 2.3f, t)) * 0.7f;
                    }, 0.8f);
                }
                case CurseNoise.Relief: // let go: a breath out, and a chord that opens
                {
                    float[] notes = { 146.8f, 220f, 293.7f, 349.2f, 440f };
                    a = new Filter(1300, 0.9f);
                    return One(2.4f, 0.6f, 0.8f, t =>
                    {
                        a.Run(hiss.Next());
                        float v = 0f;
                        for (int i = 0; i < notes.Length; i++) v += Sin(notes[i] * t + 0.002f * Sin(5f * t)) * Hit(t, 0.02f + i * 0.055f, 2.1f) / (1f + i * 0.35f);
                        return v * 0.4f + a.Band * Hump(t, 0.24f, 0.18f) * 0.45f;
                    }, 0.6f);
                }
                case CurseNoise.Pulse: // sonar, out of a toy: a ping that sinks, and its echoes
                    a = new Filter(900, 1.5f);
                    return One(2.2f, 0.8f, 1.1f, t =>
                    {
                        float v = 0f;
                        for (int i = 0; i < 4; i++)
                        {
                            float s = t - i * 0.34f;
                            if (s < 0f) break;
                            v += (Sin((660f - 60f * Math.Min(s, 0.5f)) * s) + 0.35f * Sin(1324f * s)) * Hit(s, 0f, 6f) * Exp(-i * 1.1f);
                        }
                        a.Tune(300 + 1500 * Hump(t, 0.12f, 0.12f), 1.5f);
                        a.Run(hiss.Next());
                        return v * 0.6f + a.Band * Hump(t, 0.14f, 0.1f) * 0.5f + 0.7f * Sin((70 - 25 * Math.Min(t, 0.6f)) * t) * Hit(t, 0f, 6f);
                    }, 0.5f);
                case CurseNoise.Freeze: // a flashgun: a pop, ice, and the whine of it loading again
                    a = new Filter(5200, 1.5f); b = new Filter(2900, 16f); c = new Filter(4300, 20f);
                    return One(1.9f, 0.85f, 0.6f, t =>
                    {
                        float w = hiss.Next(), crack = w > 0.992f ? Exp(-t * 2.5f) : 0f;
                        a.Run(w * Hit(t, 0f, 34f)); b.Run(crack * 6f); c.Run(crack * 5f);
                        p = (p + (1900f + 2600f * t) / Rate) % 1f;
                        return a.Band * 1.6f + b.Band + c.Band + Sin(95 * t) * Hit(t, 0f, 22f) * 0.9f + 0.05f * Sin(p) * Smooth(0.25f, 0.7f, t) * (1f - Smooth(1.3f, 1.85f, t));
                    }, 0.3f);
                case CurseNoise.Moan: // from another room
                {
                    var mouth = new Filter(420, 5f); var nose = new Filter(980, 6f); var far = new Filter(900, 0.7f);
                    return One(4.2f, 0.7f, 1.3f, t =>
                    {
                        float hum = 118 + 38 * Smooth(0.2f, 1.3f, t) - 52 * Smooth(1.5f, 3f, t) + 3f * Sin(5.1f * t) + 2f * Sin(8.3f * t);
                        p = (p + hum / Rate) % 1f;
                        float v = ((2f * p - 1f) * 0.8f + hiss.Next() * 0.35f) * Smooth(0.1f, 0.9f, t) * (1f - Smooth(1.9f, 3.2f, t));
                        mouth.Tune(360 + 330 * Smooth(0.4f, 1.6f, t), 5f);
                        mouth.Run(v); nose.Run(v); far.Run(mouth.Band + nose.Band * 0.5f);
                        return far.Low;
                    }, 0.6f);
                }
                case CurseNoise.Scream:
                {
                    // A shriek of several torn voices, strings all at once, and a blow underneath.
                    float[] strings = { 1244.5f, 1318.5f, 1396.9f, 1864.7f, 1975.5f, 2637f };
                    var phase = new float[strings.Length];
                    Filter f1 = new Filter(1050, 4f), f2 = new Filter(2500, 5f), f3 = new Filter(3700, 5f), bow = new Filter(5200, 0.7f);
                    float jitter = 0f, u = 0f;
                    return One(2.7f, 1f, 0.55f, t =>
                    {
                        float w = hiss.Next();
                        jitter += (w - jitter) * 0.004f;
                        float hum = 610 + 420 * Smooth(0f, 0.16f, t) - 260 * Smooth(0.9f, 1.9f, t) + 2600 * jitter + 26 * Sin(27 * t);
                        p = (p + hum / Rate) % 1f; q = (q + hum * 1.057f / Rate) % 1f; r = (r + hum * 0.497f / Rate) % 1f; u = (u + 71f / Rate) % 1f;
                        float voice = (2 * p - 1) + (2 * q - 1) * 0.8f + (2 * r - 1) * 0.9f + w * 0.9f, env = Math.Min(1f, t * 90f) * (1f - Smooth(1.0f, 2.1f, t));
                        voice *= 0.72f + 0.28f * Sin(u);
                        f1.Run(voice); f2.Run(voice); f3.Run(voice);
                        float s = 0f;
                        for (int i = 0; i < strings.Length; i++) { phase[i] = (phase[i] + strings[i] * (1f + 0.006f * Sin(t * (6f + i))) / Rate) % 1f; s += 2 * phase[i] - 1; }
                        bow.Run(s);
                        return Drive((f1.Band * 1.7f + f2.Band * 1.5f + f3.Band * 0.8f) * env * 1.9f) * 0.8f + bow.Low * 0.14f * Hit(t, 0f, 2.6f) + Drive(Sin((58 - 13 * Math.Min(1.2f, t)) * t) * Hit(t, 0f, 2.8f) * 2.2f) * 0.75f;
                    }, 0.7f);
                }

                // ---- Doors and boards

                case CurseNoise.Slam:
                    a = new Filter(210, 1.6f); b = new Filter(900, 1.1f); c = new Filter(2900, 5f);
                    return One(1.5f, 0.97f, 1.1f, t =>
                    {
                        float w = hiss.Next(), v = w * Hit(t, 0f, 36f);
                        a.Run(v); b.Run(v); c.Run(w * (Hit(t, 0.012f, 160f) + 0.5f * Hit(t, 0.075f, 130f) + 0.3f * Hit(t, 0.13f, 130f)));
                        return Drive(a.Band * 4f + b.Band * 1.4f + Sin((74 - 26 * t) * t) * Hit(t, 0f, 13f) * 1.9f) + c.Band * 0.5f;
                    });
                case CurseNoise.Rattle:
                    a = new Filter(260, 3f); b = new Filter(2400, 9f); c = new Filter(3500, 10f);
                    return One(0.75f, 0.8f, 0.5f, t =>
                    {
                        float v = 0f;
                        for (int k = 0; k < 5; k++) v += Hit(t, k * 0.088f + 0.016f * (k % 2), 90f) * (1f - 0.12f * k);
                        v *= hiss.Next();
                        a.Run(v); b.Run(v); c.Run(v);
                        return Drive(a.Band * 2.8f) + b.Band * 0.8f + c.Band * 0.5f;
                    });
                case CurseNoise.Burst:
                    a = new Filter(300, 1.2f); b = new Filter(1700, 1f); c = new Filter(700, 6f);
                    return One(1.3f, 0.95f, 0.8f, t =>
                    {
                        float w = hiss.Next();
                        if (t < 0.45f && hiss.Next() > 0.9982f) p = hiss.Range(0.4f, 1f) * (1f - t * 1.8f);
                        p *= 0.986f;
                        float v = w * (Hit(t, 0f, 30f) + p * 1.2f + 0.6f * Hit(t, 0.19f, 40f));
                        a.Run(v); b.Run(v); c.Run(v);
                        return Drive(a.Band * 2.8f + b.Band * 1.3f + c.Band * 1.2f + Sin(68 * t) * Hit(t, 0f, 16f) * 1.4f);
                    });
                case CurseNoise.Creak: // a hinge that sticks and slips
                    a = new Filter(430, 8f); b = new Filter(980, 10f); c = new Filter(1890, 11f);
                    return One(1.9f, 0.7f, 0.9f, t =>
                    {
                        float open = Smooth(0f, 0.2f, t) * (1f - Smooth(1.2f, 1.65f, t)), pitch = 38 + 75 * Hump(t, 0.55f, 0.35f) + 42 * Hump(t, 1.15f, 0.22f);
                        q -= pitch / Rate;
                        if (q <= 0f) { q += 1f + hiss.Range(-0.12f, 0.12f); p = hiss.Range(0.7f, 1f); }
                        p *= 0.95f;
                        float bend = 1f + 0.35f * Hump(t, 0.6f, 0.4f);
                        a.Tune(430 * bend, 8f); b.Tune(980 * bend, 10f); c.Tune(1890 * bend, 11f);
                        float v = p * open + hiss.Next() * 0.02f * open;
                        a.Run(v); b.Run(v); c.Run(v);
                        return a.Band + b.Band * 0.9f + c.Band * 0.55f;
                    });
                case CurseNoise.Boards:
                    a = new Filter(310, 9f); b = new Filter(690, 10f);
                    return One(1.1f, 0.65f, 0.8f, t =>
                    {
                        float on = Hump(t, 0.32f, 0.17f);
                        q -= (26 + 40 * t) / Rate;
                        if (q <= 0f) { q += 1f + hiss.Range(-0.3f, 0.3f); p = hiss.Range(0.4f, 1f); }
                        p *= 0.94f;
                        a.Run(p * on); b.Run(p * on);
                        return a.Band + b.Band * 0.7f;
                    });

                // ---- Outside, and the hour

                case CurseNoise.Thunder1: case CurseNoise.Thunder2:
                {
                    bool close = noise == CurseNoise.Thunder1;
                    a = new Filter(400, 0.7f); b = new Filter(120, 0.8f); c = new Filter(2200, 0.7f);
                    float roll = 0f;
                    return One(5.5f, 0.95f, 0.5f, t =>
                    {
                        float w = hiss.Next();
                        roll += (hiss.Next() - roll) * 0.0009f;
                        float crack = close ? Hit(t, 0f, 9f) + 0.7f * Hit(t, 0.11f, 7f) + 0.5f * Hit(t, 0.3f, 5f) : 0f, body = Smooth(0f, close ? 0.12f : 0.8f, t) * Exp(-t * 0.75f) * (0.35f + Math.Abs(roll) * 45f);
                        a.Tune(90 + 700 * Exp(-t * 2.2f), 0.7f);
                        a.Run(w); b.Run(w); c.Run(w * crack);
                        return Drive(a.Low * body * 2.4f + b.Low * body * 3.6f + c.Low * 0.9f);
                    }, 1.5f);
                }
                case CurseNoise.Bell: // the clock in the hall
                {
                    float[] ratio = { 0.5f, 1f, 1.19f, 1.5f, 2f, 2.52f, 3.01f, 4.1f, 5.4f }, loud = { 0.5f, 1f, 0.5f, 0.35f, 0.6f, 0.3f, 0.25f, 0.18f, 0.12f };
                    a = new Filter(2300, 2f);
                    return One(4.6f, 0.85f, 0.8f, t =>
                    {
                        float v = 0f;
                        for (int i = 0; i < ratio.Length; i++) v += Sin(174.6f * ratio[i] * t) * loud[i] * Hit(t, 0f, 0.55f + ratio[i] * 0.62f) * (1f + 0.12f * Sin((0.9f + i * 0.4f) * t));
                        a.Run(hiss.Next() * Hit(t, 0f, 90f));
                        return v * 0.5f + a.Band * 0.35f;
                    }, 1f);
                }
            }
            return new Samples(new float[Rate / 10]);
        }

        // ---------------------------------------------------------------- music

        /// <summary>Two low notes that rub against each other, something high that never quite settles, and now and then a piano, far off.</summary>
        static Samples Dread()
        {
            const float seconds = 32f;
            // When, how high, how loud.
            float[,] notes = { { 1.5f, 220f, 1f }, { 2.7f, 233.1f, 0.8f }, { 6.5f, 164.8f, 0.9f }, { 10.2f, 329.6f, 0.6f }, { 11.1f, 311.1f, 0.8f }, { 15f, 220f, 0.9f }, { 16.2f, 207.7f, 0.9f }, { 20.4f, 164.8f, 0.8f }, { 20.9f, 174.6f, 0.7f }, { 25.6f, 440f, 0.5f }, { 26.8f, 415.3f, 0.6f }, { 28.3f, 233.1f, 0.7f } };
            return Round(seconds, 0.8f, 2, 1.0f, ear =>
            {
                float[] low = { 55f, 55.31f, 58.27f, 82.1f, 110.4f }, phase = new float[low.Length];
                float[] high = { 622.3f, 659.3f, 698.5f, 987.8f };
                var tone = new Filter(200, 0.9f);
                var wind = new Filter(500, 6f);
                var h = new Hiss(911 + ear * 13);
                return t =>
                {
                    float v = 0f, turn = t / seconds;
                    for (int i = 0; i < low.Length; i++)
                    {
                        phase[i] = (phase[i] + low[i] * (1f + (ear == 0 ? 0.0009f : -0.0009f)) / Rate) % 1f;
                        v += (2f * phase[i] - 1f) * (i == 2 ? 0.55f + 0.45f * Sin(turn * 3f) : i > 2 ? 0.5f : 1f);
                    }
                    float swell = 0.5f + 0.5f * Sin(turn * 4f + ear * 0.1f);
                    tone.Tune(130 + 190 * swell, 0.9f);
                    tone.Run(v * 0.22f);
                    wind.Tune(330 + 260 * (0.5f + 0.5f * Sin(turn * 5f + ear * 0.23f)), 7f);
                    wind.Run(h.Next());
                    float top = 0f;
                    for (int i = 0; i < high.Length; i++) { float on = Math.Max(0f, Sin(turn * 3f + i * 0.21f + ear * 0.08f)); top += Sin(high[i] * t + 0.35f * Sin(4.7f * t + i)) * on * on; }
                    float keys = 0f;
                    for (int n = 0; n < notes.GetLength(0); n++)
                    {
                        float since = t - notes[n, 0], f = notes[n, 1];
                        if (since < 0f) since += seconds; // still ringing from the last time round
                        if (since > 7f) continue;
                        float at = Math.Min(1f, since * 260f) * notes[n, 2];
                        keys += at * (Sin(f * since) * Exp(-since * 0.95f) + 0.45f * Sin(f * 2.004f * since) * Exp(-since * 1.6f) + 0.22f * Sin(f * 3.012f * since) * Exp(-since * 2.6f) + 0.10f * Sin(f * 5.03f * since) * Exp(-since * 5f));
                    }
                    return tone.Low * 1.2f + wind.Band * 0.11f + top * 0.020f + keys * 0.135f;
                };
            });
        }

        /// <summary>It's near: cellos sawing away at two notes, a pulse, and violins that shiver above them.</summary>
        static Samples Chase()
        {
            const float beat = 0.4f, seconds = beat * 32f;
            float[] bass = { 73.4f, 73.4f, 77.8f, 73.4f, 73.4f, 73.4f, 77.8f, 82.4f, 73.4f, 73.4f, 77.8f, 73.4f, 69.3f, 69.3f, 77.8f, 82.4f };
            return Round(seconds, 0.85f, 2, 0.55f, ear =>
            {
                var bow = new Filter(700, 1.4f);
                var air = new Filter(4200, 0.7f);
                var h = new Hiss(77 + ear * 5);
                float a = 0f, b = 0f;
                float[] high = { 1174.7f, 1244.5f, 1318.5f, 1661.2f }, phase = new float[4];
                return t =>
                {
                    float s = t % seconds, at = s / (beat / 2f), into = at - (int)at;
                    int step = (int)at;
                    float f = bass[(step / 2) % 16] * (step % 2 == 1 && step % 8 == 7 ? 1.4142f : 1f), hit = step % 4 == 0 ? 1f : step % 2 == 0 ? 0.75f : 0.55f;
                    a = (a + f * (1.002f - ear * 0.004f) / Rate) % 1f; b = (b + f * 2.003f / Rate) % 1f;
                    float env = Math.Min(1f, into * 14f) * (1f - 0.72f * into);
                    bow.Tune(320 + 1500 * env * hit, 1.4f);
                    bow.Run((2 * a - 1) + 0.55f * (2 * b - 1) + h.Next() * 0.16f * env);
                    float drum = s % (beat * 2f), boom = Sin((56 - 20 * drum) * drum) * Hit(drum, 0f, 9f) + 0.6f * Sin((50 - 18 * (drum - 0.2f)) * (drum - 0.2f)) * Hit(drum, 0.2f, 11f);
                    float top = 0f, shiver = 0.6f + 0.4f * Sin(11.5f * t + ear * 0.3f), rise = 0.35f + 0.65f * (s / seconds);
                    for (int i = 0; i < high.Length; i++) { phase[i] = (phase[i] + high[i] * (1f + 0.004f * Sin(5.5f * t + i * 0.3f)) / Rate) % 1f; top += 2 * phase[i] - 1; }
                    air.Run(top * shiver);
                    return Drive(bow.Low * env * hit * 0.85f) * 0.62f + Drive(boom * 1.5f) * 0.55f + air.Low * 0.045f * rise;
                };
            });
        }

        /// <summary>A lullaby on a comb with bent teeth.</summary>
        static Samples MusicBox()
        {
            const float beat = 0.52f;
            // Steps above A4, one for each beat; -99 is silence.
            int[] tune = { 7, 3, 0, 3, 7, 8, 7, -99, 5, 2, -2, 2, 5, 7, 5, -99, 3, 0, -4, 0, 3, 5, 3, 2, 0, -1, 0, 2, 0, -99, -99, -99 };
            return Round(beat * tune.Length, 0.7f, 1, 0.7f, _ => t =>
            {
                float v = 0f;
                for (int back = 0; back < 5; back++)
                {
                    int n = (int)(t / beat) - back;
                    if (n < 0) continue;
                    int step = tune[n % tune.Length];
                    if (step < -90) continue;
                    // Some teeth are a little late, some a little flat.
                    float since = t - n * beat - 0.03f * ((n * 7) % 3), f = 880f * (float)Math.Pow(2, step / 12.0) * (1f + 0.006f * ((n * 5) % 4 - 2));
                    if (since < 0f) continue;
                    v += Math.Min(1f, since * 900f) * (Sin(f * since) * Exp(-since * 2.6f) + 0.35f * Sin(f * 2.76f * since) * Exp(-since * 7f) + 0.18f * Sin(f * 5.4f * since) * Exp(-since * 16f));
                    if (n % 4 == 0) v += 0.5f * Sin(f * 0.5f * since) * Exp(-since * 2f);
                }
                return v;
            });
        }
    }
}
