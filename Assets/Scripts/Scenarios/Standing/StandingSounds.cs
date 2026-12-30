using System;
using System.Collections.Generic;
using System.Threading;
using Racing.Procedural;
using UnityEngine;

namespace Standing
{
    /// <summary>Works out all sounds of Last Two Standing in the background the first time it is played, and keeps them. From noise and a few tones.</summary>
    public static class StandingSounds
    {
        const int Rate = Synth.Rate;
        static readonly AudioClip[] clips = new AudioClip[(int)Noise.Count];
        static readonly Queue<KeyValuePair<Noise, Samples>> made = new Queue<KeyValuePair<Noise, Samples>>();
        static int next = -1, left;
        static bool started;

        /// <summary>The clip, or null if it isn't ready yet.</summary>
        public static AudioClip Get(Noise n) => clips[(int)n];

        public static void Prepare()
        {
            if (started) return;
            started = true;
            left = (int)Noise.Count;
            if (Application.platform == RuntimePlatform.WebGLPlayer) { Work(); return; } // has no threads
            int threads = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 3);
            for (int i = 0; i < threads; i++) new Thread(Work) { IsBackground = true, Name = "Standing sounds", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next);
                if (n >= (int)Noise.Count) return;
                Samples samples = null;
                try { samples = Make((Noise)n); }
                catch (Exception e) { Debug.LogException(e); }
                lock (made) made.Enqueue(new KeyValuePair<Noise, Samples>((Noise)n, samples));
            }
        }

        /// <summary>Turns one finished sound into a clip, which only the main thread may do. Call once a frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            KeyValuePair<Noise, Samples> one;
            lock (made) { if (made.Count == 0) return; one = made.Dequeue(); }
            left--;
            var s = one.Value;
            if (s == null) return;
            var clip = AudioClip.Create(one.Key.ToString(), s.data.Length / s.channels, s.channels, s.rate, false);
            clip.SetData(s.data, 0);
            clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            clips[(int)one.Key] = clip;
        }

        // ---------------------------------------------------------------- how they are made

        enum Let { Low, Band, High }

        /// <summary>A sound that is being put together: hiss and tones, each from some moment on and dying away.</summary>
        sealed class Mix
        {
            readonly float[] o;
            Hiss hiss;
            public Mix(float seconds, int seed) { o = new float[(int)(Rate * seconds)]; hiss = new Hiss(seed); }

            static float Env(float t, float rise, float len) => t < rise ? t / rise : (float)Math.Exp(-6.5f * (t - rise) / len);

            public Mix Air(Let let, float hz, float to, float q, float len, float loud, float at = 0f, float rise = 0.001f)
            {
                var f = new Filter(hz, q);
                int from = (int)(at * Rate), many = Math.Min(o.Length - from, (int)((len * 1.15f + rise) * Rate));
                for (int i = 0; i < many; i++)
                {
                    float t = (float)i / Rate;
                    if (i % 32 == 0) f.Tune(hz * (float)Math.Pow(to / hz, Math.Min(1f, t / len)), q);
                    f.Run(hiss.Next());
                    o[from + i] += (let == Let.Low ? f.Low : let == Let.Band ? f.Band : f.High) * Env(t, rise, len) * loud;
                }
                return this;
            }

            public Mix Tone(float hz, float to, float len, float loud, float at = 0f, float rise = 0.002f, int shape = 0)
            {
                int from = (int)(at * Rate), many = Math.Min(o.Length - from, (int)((len * 1.15f + rise) * Rate));
                double p = 0;
                for (int i = 0; i < many; i++)
                {
                    float t = (float)i / Rate, w = (float)(p % 1.0);
                    p += hz * Math.Pow(to / hz, Math.Min(1f, t / len)) / Rate;
                    float v = shape == 0 ? Synth.Sin(w) : shape == 1 ? 1f - 4f * Math.Abs(w - 0.5f) : w < 0.5f ? 0.7f : -0.7f;
                    o[from + i] += v * Env(t, rise, len) * loud;
                }
                return this;
            }

            /// <summary>What the houses give back: a few late, dull copies.</summary>
            public Mix Echo(float much)
            {
                var dry = (float[])o.Clone();
                foreach (var (at, v) in new[] { (0.071f, 0.5f), (0.113f, 0.42f), (0.187f, 0.36f), (0.263f, 0.27f), (0.371f, 0.2f), (0.523f, 0.13f) })
                {
                    int d = (int)(at * Rate);
                    float soft = 0f;
                    for (int i = d; i < o.Length; i++) { soft += (dry[i - d] - soft) * (0.22f - at * 0.25f); o[i] += soft * v * much; }
                }
                return this;
            }

            public Samples Done(float loud, float drive = 1f)
            {
                float peak = 1e-4f;
                for (int i = 0; i < o.Length; i++) { if (drive != 1f) o[i] = Synth.Drive(o[i] * drive); peak = Math.Max(peak, Math.Abs(o[i])); }
                int fade = Math.Min(o.Length, Rate / 40);
                for (int i = 0; i < o.Length; i++) o[i] *= loud / peak * Math.Min(1f, (o.Length - i) / (float)fade);
                return new Samples(o);
            }
        }

        static Samples Gun(int seed, float hz, float len, float low, float loud, bool heavy)
        {
            var m = new Mix(len * 2f + 1f, seed).Air(Let.Low, hz * 1.6f, 260f, 0.7f, len * 1.3f, 1f).Air(Let.High, 3800f, 3800f, 0.7f, 0.03f, 0.55f).Tone(low * 1.7f, low * 0.42f, len, 0.95f);
            if (heavy) m.Air(Let.Low, 420f, 80f, 0.7f, 0.9f, 0.6f);
            return m.Air(Let.Band, 5200f, 5200f, 3f, 0.03f, 0.1f, 0.05f).Echo(heavy ? 0.9f : 0.6f).Done(loud, 1.9f);
        }

        public static Samples Make(Noise n)
        {
            int seed = 71 + (int)n * 13;
            Mix M(float seconds) => new Mix(seconds, seed);
            switch (n)
            {
                case Noise.Rifle: return Gun(seed, 2600f, 0.16f, 120f, 0.85f, false);
                case Noise.Smg: return Gun(seed, 3400f, 0.1f, 170f, 0.72f, false);
                case Noise.Sniper: return Gun(seed, 1800f, 0.42f, 75f, 0.98f, true);
                case Noise.Pistol: return Gun(seed, 3000f, 0.13f, 160f, 0.78f, false);
                case Noise.Shotgun: return Gun(seed, 1500f, 0.34f, 70f, 0.97f, true);
                case Noise.Crossbow: return M(0.3f).Tone(190f, 70f, 0.09f, 0.6f, 0f, 0.002f, 1).Air(Let.Band, 1900f, 1400f, 1f, 0.07f, 0.8f).Done(0.5f);
                case Noise.Wind: return Wind(seed);
                case Noise.Drone: return Hum(seed, false);
                case Noise.Strain: return Hum(seed, true);
                case Noise.Crack: return M(0.3f).Air(Let.High, 2600f, 2600f, 0.7f, 0.035f, 0.55f).Air(Let.Band, 4200f, 900f, 5f, 0.17f, 0.9f, 0.012f).Done(0.6f);
                case Noise.Boom:
                    var boom = M(2.4f).Air(Let.Low, 1600f, 70f, 0.7f, 1.2f, 1.6f).Tone(95f, 26f, 0.8f, 1.3f);
                    for (int i = 0; i < 6; i++) boom.Air(Let.Band, 1300f + i * 430f, 1200f + i * 400f, 4f, 0.05f, 0.25f, 0.35f + i * 0.13f);
                    return boom.Echo(0.8f).Done(0.98f, 1.6f);
                case Noise.Bang: return M(1.4f).Air(Let.High, 900f, 900f, 0.7f, 0.2f, 1.2f).Tone(300f, 60f, 0.2f, 0.9f).Echo(0.7f).Done(0.95f, 1.5f);
                case Noise.Ring: return M(2.2f).Tone(3650f, 3650f, 2f, 0.6f, 0f, 0.03f).Tone(3520f, 3520f, 1.7f, 0.35f, 0f, 0.03f).Done(0.32f);
                case Noise.Far: return M(3f).Air(Let.Low, 170f, 50f, 0.8f, 1.4f, 1f, 0f, 0.04f).Air(Let.Low, 150f, 50f, 0.8f, 1.4f, 0.8f, 0.42f, 0.04f).Air(Let.Low, 180f, 45f, 0.8f, 1.5f, 0.9f, 0.9f, 0.04f).Echo(0.8f).Done(0.7f);
                case Noise.Step1: case Noise.Step2: case Noise.Step3:
                    float k = n - Noise.Step1;
                    return M(0.2f).Air(Let.Low, 560f + k * 90f, 120f, 0.8f, 0.085f, 0.9f).Air(Let.Band, 2300f + k * 500f, 2600f, 1.4f, 0.05f, 0.4f, 0.015f).Tone(95f, 60f, 0.07f, 0.35f).Done(0.55f);
                case Noise.Slide: return M(0.8f).Air(Let.Band, 900f, 420f, 0.8f, 0.62f, 1f, 0f, 0.05f).Done(0.6f);
                case Noise.Thud: return M(0.3f).Tone(110f, 42f, 0.16f, 0.8f).Air(Let.Low, 700f, 140f, 0.7f, 0.13f, 0.7f).Done(0.7f);
                case Noise.Cloth: return M(0.3f).Air(Let.Band, 1300f, 600f, 0.7f, 0.18f, 1f, 0f, 0.04f).Done(0.4f);
                case Noise.Punch: return M(0.25f).Tone(190f, 50f, 0.12f, 0.9f).Air(Let.Low, 1500f, 250f, 0.7f, 0.09f, 0.9f).Done(0.85f);
                case Noise.Clang: case Noise.Clink:
                    float f = n == Noise.Clang ? 420f : 1500f;
                    var metal = M(0.7f);
                    foreach (float o in new[] { 1f, 1.51f, 2.37f, 3.1f }) metal.Tone(f * o * 1.01f, f * o, 0.3f / o + 0.06f, 1f / o, 0f, 0.002f, 1);
                    return metal.Air(Let.Band, 2600f, 1800f, 1f, 0.03f, 0.5f).Echo(0.25f).Done(n == Noise.Clang ? 0.75f : 0.4f);
                case Noise.Click: return M(0.08f).Air(Let.Band, 2400f, 2400f, 5f, 0.035f, 1f).Tone(770f, 770f, 0.025f, 0.3f, 0f, 0.001f, 2).Done(0.4f);
                case Noise.Reload: // a second long: played faster or slower
                    var reload = M(1.1f);
                    foreach (var (at, hz) in new[] { (0.12f, 1500f), (0.42f, 1900f), (0.8f, 2700f), (0.87f, 2000f) }) reload.Air(Let.Band, hz, hz, 4f, 0.04f, 1f, at).Tone(hz * 0.32f, hz * 0.3f, 0.03f, 0.35f, at, 0.001f, 2);
                    return reload.Air(Let.Band, 1200f, 700f, 0.8f, 0.2f, 0.15f, 0.2f, 0.05f).Done(0.45f);
                case Noise.Hit: return M(0.12f).Tone(900f, 640f, 0.07f, 0.8f, 0f, 0.001f, 1).Air(Let.Band, 2600f, 2600f, 2f, 0.03f, 0.8f).Done(0.4f);
                case Noise.Head: return M(0.16f).Tone(1500f, 1100f, 0.1f, 0.8f, 0f, 0.001f, 1).Tone(2250f, 1700f, 0.08f, 0.4f, 0f, 0.001f, 1).Air(Let.Band, 2600f, 2600f, 2f, 0.03f, 0.8f).Done(0.45f);
                case Noise.Hurt: return M(0.3f).Tone(120f, 48f, 0.17f, 0.9f).Air(Let.Low, 900f, 200f, 0.7f, 0.1f, 0.7f).Done(0.8f);
                case Noise.Puff: return M(2f).Air(Let.Band, 2600f, 900f, 0.6f, 1.7f, 1f, 0f, 0.03f).Done(0.5f);
                case Noise.Zip: return M(0.7f).Tone(240f, 90f, 0.08f, 0.9f).Air(Let.Band, 1400f, 3600f, 3f, 0.5f, 0.8f, 0.05f).Air(Let.Band, 1700f, 1700f, 5f, 0.04f, 1f, 0.12f).Done(0.6f);
                case Noise.Heart: return M(0.45f).Tone(62f, 40f, 0.13f, 1f, 0f, 0.008f).Tone(56f, 38f, 0.12f, 0.7f, 0.17f, 0.008f).Done(0.7f);
                case Noise.Flare: return M(1.8f).Air(Let.Band, 500f, 3200f, 2f, 1.1f, 0.8f, 0f, 0.05f).Tone(150f, 60f, 0.2f, 0.9f, 1.05f).Echo(0.6f).Done(0.6f);
                case Noise.Won: case Noise.Lost:
                    float b = n == Noise.Won ? 196f : 131f;
                    var bell = M(3.2f);
                    foreach (var (o, v) in new[] { (1f, 0.35f), (2.01f, 0.2f), (2.98f, 0.14f), (4.2f, 0.07f) }) bell.Tone(b * o, b * o, 2.6f / o + 0.3f, v);
                    if (n == Noise.Won) bell.Tone(b * 1.5f, b * 1.5f, 1.8f, 0.2f, 0.28f);
                    return bell.Echo(0.5f).Done(0.6f);
                case Noise.Tape: // cloth pulled off a roll, twice
                    return M(0.75f).Air(Let.Band, 1500f, 2600f, 1.1f, 0.3f, 1f, 0f, 0.06f).Air(Let.Band, 1700f, 3000f, 1.1f, 0.26f, 0.8f, 0.38f, 0.05f).Done(0.4f);
                default: return M(0.9f).Tone(330f, 330f, 0.3f, 0.5f).Tone(494f, 494f, 0.6f, 0.5f, 0.12f).Air(Let.Band, 1300f, 700f, 0.8f, 0.15f, 0.4f).Done(0.45f); // Mended
            }
        }

        /// <summary>Four seconds of a low, rough note, and its end runs into its start. Or what lies above it: the brighter part of the same note, and a thin whistle.</summary>
        static Samples Hum(int seed, bool high)
        {
            const int n = Rate * 4;
            var o = new float[n];
            foreach (var (hz, loud, rough) in new[] { (41.25f, 0.32f, true), (41.75f, 0.32f, true), (61.75f, 0.4f, false), (83f, 0.12f, false) }) // all go into four seconds without a rest
                for (int k = 1; k <= (rough ? high ? 24 : 6 : 1); k++)
                {
                    float f = hz * k, dark = 1f / (1f + (f / 95f) * (f / 95f)), bright = 1f / (1f + (f / 480f) * (f / 480f)), v = loud / k * (high ? bright - dark : dark);
                    for (int i = 0; i < n; i++) o[i] += v * Synth.Sin((float)((double)f * i / Rate % 1.0));
                }
            if (high)
            {
                const int fade = Rate / 2;
                var hiss = new Hiss(seed);
                var thin = new Filter(2350f, 30f);
                var raw = new float[n + fade];
                for (int i = -Rate / 4; i < raw.Length; i++) { thin.Run(hiss.Next()); if (i >= 0) raw[i] = thin.Band; }
                for (int i = 0; i < n; i++) { float k = Math.Min(1f, (float)i / fade); o[i] += 0.12f * (raw[i] * (float)Math.Sqrt(k) + (i < fade ? raw[n + i] * (float)Math.Sqrt(1f - k) : 0f)); }
            }
            float peak = 1e-4f;
            foreach (float v in o) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) o[i] *= (high ? 0.4f : 0.6f) / peak;
            return new Samples(o);
        }

        /// <summary>Ten seconds of wind between ruins, and something that burns. Its end runs into its start.</summary>
        static Samples Wind(int seed)
        {
            const int n = Rate * 10, fade = Rate;
            var hiss = new Hiss(seed);
            Filter low = new Filter(260f, 1.1f), whistle = new Filter(620f, 7f), fire = new Filter(2400f, 0.8f);
            var raw = new float[n + fade];
            float crackle = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = (float)i / Rate, w = hiss.Next(), gust = 0.6f + 0.3f * Synth.Sin(t * 0.1f) + 0.2f * Synth.Sin(t * 0.3f + 0.3f);
                if (i % 64 == 0) { low.Tune(200f + 160f * gust, 1.1f); whistle.Tune(520f + 260f * gust, 7f); }
                low.Run(w); whistle.Run(w); fire.Run(w);
                if (hiss.Range(0f, 1f) < 0.0002f) crackle = 1f;
                crackle *= 0.9965f;
                raw[i] = low.Low * gust + whistle.Band * 0.05f * gust * gust + fire.Band * crackle * 0.35f;
            }
            var o = new float[n];
            float peak = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                o[i] = raw[i];
                if (i < fade) { float k = (float)i / fade; o[i] = raw[i] * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1f - k); }
                peak = Math.Max(peak, Math.Abs(o[i]));
            }
            for (int i = 0; i < n; i++) o[i] *= 0.5f / peak;
            return new Samples(o);
        }
    }
}
