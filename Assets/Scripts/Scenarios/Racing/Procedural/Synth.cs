using System;

namespace Racing.Procedural
{
    /// <summary>Generates every sound in the game. Loops contain whole cycles so they repeat without a click.</summary>
    public static class Synth
    {
        public const int Rate = 44100;
        const float Tau = (float)(Math.PI * 2);

        static float Sin(float phase) => (float)Math.Sin(phase * Tau);
        static float Saw(float phase) => 2f * (phase - (float)Math.Floor(phase)) - 1f;
        static float Drive(float v) => (float)Math.Tanh(v);

        /// <summary>One second of engine at 60 Hz; pitch-shift it for revs.</summary>
        public static float[] Engine()
        {
            var o = new float[Rate];
            var random = new Random(5);
            float noise = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                float v = 0.55f * Saw(60 * t) + 0.40f * Saw(120 * t + 0.13f) + 0.30f * Sin(30 * t) + 0.22f * Sin(180 * t)
                    + 0.12f * Sin(360 * t) * (0.6f + 0.4f * Sin(30 * t));
                noise += ((float)random.NextDouble() * 2 - 1 - noise) * 0.2f;
                o[i] = Drive(v * 1.3f + noise * 0.12f) * 0.55f;
            }
            return Smooth(o, 0.35f);
        }

        /// <summary>Two seconds of filtered noise, cross-faded into itself. Low brightness is wind, high is tyres.</summary>
        public static float[] Noise(float brightness, int seed)
        {
            int n = Rate * 2, fade = Rate / 4;
            var random = new Random(seed);
            var raw = new float[n + fade];
            float a = 0, b = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                a += ((float)random.NextDouble() * 2 - 1 - a) * brightness;
                b += (a - b) * brightness * 0.15f;
                raw[i] = a - b;
            }
            var o = new float[n];
            float peak = 0.001f;
            for (int i = 0; i < n; i++)
            {
                float k = i < fade ? (float)i / fade : 1;
                o[i] = i < fade ? raw[i] * (float)Math.Sqrt(k) + raw[n + i] * (float)Math.Sqrt(1 - k) : raw[i];
                peak = Math.Max(peak, Math.Abs(o[i]));
            }
            for (int i = 0; i < n; i++) o[i] *= 0.7f / peak;
            return o;
        }

        public static float[] Beep(float hz, float seconds)
        {
            var o = new float[(int)(Rate * seconds)];
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, k = (float)i / o.Length;
                o[i] = (Sin(hz * t) + 0.35f * Sin(hz * 2 * t)) * 0.45f * Math.Min(1, t * 200) * (1 - k);
            }
            return o;
        }

        /// <summary>Rising rush of air for boosts and pads.</summary>
        public static float[] Whoosh()
        {
            var o = new float[(int)(Rate * 0.9f)];
            var random = new Random(9);
            float low = 0, phase = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float k = (float)i / o.Length;
                low += ((float)random.NextDouble() * 2 - 1 - low) * (0.05f + 0.35f * k);
                phase += (90 + 420 * k) / Rate;
                float env = Math.Min(1, k * 12) * (1 - k) * (1 - k);
                o[i] = Drive(low * 1.8f + 0.5f * Sin(phase)) * env * 0.9f;
            }
            return o;
        }

        public static float[] Crash()
        {
            var o = new float[(int)(Rate * 0.45f)];
            var random = new Random(13);
            float low = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                low += ((float)random.NextDouble() * 2 - 1 - low) * 0.35f;
                o[i] = Drive(low * 2.2f * (float)Math.Exp(-t * 11) + Sin(62 * t) * (float)Math.Exp(-t * 16)) * 0.85f;
            }
            return o;
        }

        /// <summary>A 16-bar synthwave loop at 150 bpm.</summary>
        public static float[] Music()
        {
            const int rate = Rate / 2;
            const float beat = 60f / 150f;
            int step = (int)(rate * beat / 4), bar = step * 16, n = bar * 16;
            var o = new float[n];
            int[] roots = { 33, 29, 36, 31 };                         // Am F C G
            int[][] chords = { new[] { 0, 3, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 }, new[] { 0, 4, 7 } };
            int[] arp = { 0, 1, 2, 3, 2, 1, 2, 3 };
            var random = new Random(21);

            void Add(int at, float seconds, Func<float, float> voice)
            {
                int len = (int)(rate * seconds);
                for (int i = 0; i < len; i++) o[(at + i) % n] += voice((float)i / rate);
            }
            float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

            for (int b = 0; b < 16; b++)
            {
                int root = roots[b % 4], at = b * bar;
                int[] chord = chords[b % 4];
                for (int s = 0; s < 16; s++)
                {
                    int pos = at + s * step;
                    if (s % 4 == 0)
                        Add(pos, 0.22f, t => Sin(48 * t + 5f * (1 - (float)Math.Exp(-t * 32)) / 1.6f) * (float)Math.Exp(-t * 15) * 0.60f);
                    if (s % 8 == 4)
                        Add(pos, 0.2f, t => ((float)random.NextDouble() * 2 - 1) * (float)Math.Exp(-t * 20) * 0.24f + Sin(190 * t) * (float)Math.Exp(-t * 28) * 0.22f);
                    if (s % 2 == 0)
                        Add(pos, 0.05f, t => ((float)random.NextDouble() * 2 - 1) * (float)Math.Exp(-t * 80) * (s % 4 == 2 ? 0.11f : 0.05f));

                    float bass = Hz(root + (s % 8 == 6 ? 12 : 0));
                    float duck = s % 4 == 0 ? 0.35f : 1f;
                    if (s % 4 != 0 || b >= 8)
                        Add(pos, 0.095f, t => Drive((Saw(bass * t) + Saw(bass * 1.006f * t)) * 1.1f * (float)Math.Exp(-t * 9)) * 0.20f * duck * Math.Min(1, t * 300));

                    if (b >= 4 && (b < 12 || s % 2 == 0))
                    {
                        int k = arp[(s + (b % 2) * 3) % 8];
                        float hz = Hz(root + 36 + (k == 3 ? 12 : chord[k]));
                        Add(pos, 0.16f, t => (Saw(hz * t) * 0.4f + Sin(hz * t)) * (float)Math.Exp(-t * 16) * 0.085f * Math.Min(1, t * 400));
                        Add(pos + step * 3, 0.16f, t => Sin(hz * t) * (float)Math.Exp(-t * 16) * 0.035f);
                    }
                }
                foreach (int k in chord)
                {
                    float hz = Hz(root + 24 + k), length = 16 * step / (float)rate;
                    Add(at, length, t =>
                    {
                        float env = Math.Min(1, t * 6) * Math.Min(1, (length - t) * 8);
                        float pump = 0.45f + 0.55f * (t % beat) / beat;
                        return (Saw(hz * t) + Saw(hz * 1.004f * t) + Saw(hz * 0.997f * t)) * 0.022f * env * pump;
                    });
                }
            }
            for (int i = 0; i < n; i++) o[i] = Drive(o[i] * 1.15f) * 0.8f;
            return Smooth(o, 0.55f);
        }

        // One-pole low-pass that wraps, so loops stay seamless.
        static float[] Smooth(float[] v, float k)
        {
            float y = v[v.Length - 1];
            for (int pass = 0; pass < 2; pass++)
                for (int i = pass == 0 ? v.Length - 2000 : 0; i < v.Length; i++)
                {
                    y += (v[i] - y) * k;
                    if (pass == 1) v[i] = y;
                }
            return v;
        }
    }
}
