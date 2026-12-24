using System;

namespace Racing.Procedural
{
    /// <summary>
    /// A V8 with a flat crank, built the way a real one makes its noise: eight bangs per cycle, no two quite
    /// alike, echoing down an exhaust whose own notes stay put while the revs climb. Speeding up one recording
    /// would drag those notes along, so there is one for every step of the way and the race fades between them.
    /// </summary>
    public static class EngineSound
    {
        /// <summary>The revs each of the recordings was made at.</summary>
        public static readonly float[] Revs = { 1900, 3000, 4500, 6300, 8600 };
        /// <summary>And those with the driver off the accelerator.</summary>
        public static readonly float[] Coasting = { 3000, 6300 };
        public const float Idle = 1700, Limit = 9000;

        // The exhaust: what it rings at, how sharply, and how much of each is heard with the driver on it.
        static readonly float[] Pipe = { 118, 255, 510, 990, 1850, 3300 }, Sharp = { 1.6f, 2.2f, 2.8f, 3.2f, 3f, 2.2f }, Loud = { 1.6f, 1.1f, 1.0f, 1.5f, 2.3f, 2.1f };
        static readonly float[] Cylinder = { 1.15f, 0.72f, 1f, 0.62f, 1.22f, 0.78f, 0.90f, 0.66f }, Late = { 0, 0.07f, -0.03f, 0.09f, 0.02f, 0.05f, -0.04f, 0.08f };

        public static Samples Pull(float revs) => new Samples(Make(revs, true));
        public static Samples Coast(float revs) => new Samples(Make(revs, false));

        /// <summary>The same engine heard off the walls of a tunnel.</summary>
        public static Samples Tunnel(float revs) => new Samples(Echo(Make(revs, true)));

        static float[] Make(float revs, bool pulling)
        {
            const int rate = Synth.Rate;
            float gap = rate / (revs / 60f * 4f); // samples between bangs
            int bangs = Math.Max(1, (int)Math.Round(1.3f * rate / (gap * 8))) * 8, n = (int)Math.Round(gap * bangs);
            gap = (float)n / bangs;
            var noise = new Hiss((int)revs + (pulling ? 1 : 2));

            // Each bang is a sharp push of pressure and a softer pull after it.
            var push = new float[n];
            var breath = new float[n];
            float rise = rate * 0.00016f, fall = Math.Min(rate * (pulling ? 0.0006f : 0.0016f), gap * 0.45f);
            for (int b = 0; b < bangs; b++)
            {
                float at = (b + Late[b % 8] * (pulling ? 1 : 1.8f)) * gap, hard = Cylinder[b % 8] * (1 + noise.Next() * (pulling ? 0.07f : 0.35f));
                if (!pulling && noise.Next() > 0.86f) hard *= 2.4f; // fuel going off in the pipe
                int first = (int)Math.Ceiling(at), length = (int)(fall * 7);
                for (int i = 0; i < length; i++)
                {
                    float t = first + i - at, v = (1 - (float)Math.Exp(-t / rise)) * (float)Math.Exp(-t / fall) - 0.32f * (float)Math.Exp(-t / (fall * 2.6f)) * Math.Min(1, t / fall);
                    int k = ((first + i) % n + n) % n;
                    push[k] += v * hard;
                    breath[k] += v * v * hard;
                }
            }

            float fast = revs / Limit;
            var pipe = new Filter[Pipe.Length];
            for (int p = 0; p < pipe.Length; p++) pipe[p] = new Filter(Pipe[p], Sharp[p]);
            Filter intake = new Filter(1500 + 2200 * fast, 1.1f), dull = new Filter(pulling ? 9000 : 2000, 0.7f), rumble = new Filter(38, 0.7f);
            var o = new float[n];
            // The first time round only sets the pipe ringing, so that the end runs into the start.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++)
                {
                    float w = noise.Next(), v = push[i], sum = v * 0.5f;
                    for (int p = 0; p < pipe.Length; p++)
                    {
                        pipe[p].Run(v + w * breath[i] * 0.35f);
                        sum += pipe[p].Band * Loud[p] * (pulling || p < 3 ? 1 : 0.4f);
                    }
                    intake.Run(w * (0.25f + breath[i]));
                    sum += intake.Band * (pulling ? 0.16f + 0.34f * fast : 0.12f);
                    dull.Run((float)Math.Tanh(sum * (pulling ? 2.6f : 1.4f)));
                    rumble.Run(dull.Low);
                    o[i] = rumble.High;
                }
            return Level(o, 0.23f);
        }

        /// <summary>Makes them all equally loud on average, so the fades between them don't show.</summary>
        static float[] Level(float[] v, float to)
        {
            double sum = 0;
            foreach (float s in v) sum += s * s;
            float k = to / (float)Math.Sqrt(sum / v.Length + 1e-9);
            for (int i = 0; i < v.Length; i++)
            {
                float s = v[i] * k;
                v[i] = Math.Abs(s) < 0.6f ? s : Math.Sign(s) * (0.6f + 0.38f * (float)Math.Tanh((Math.Abs(s) - 0.6f) / 0.38f));
            }
            return v;
        }

        /// <summary>Echoes going round and round. The loop is played through until every echo of it has settled.</summary>
        static float[] Echo(float[] v)
        {
            int[] delays = { 1557, 1801, 2137, 2511 }, spread = { 556, 341 };
            float[] keep = { 0.88f, 0.87f, 0.85f, 0.84f };
            int n = v.Length;
            var o = new float[n];
            var soft = new float[4];
            var lines = new float[4][];
            for (int d = 0; d < 4; d++) lines[d] = new float[delays[d]];
            var mix = new float[2][] { new float[spread[0]], new float[spread[1]] };
            var body = new Filter(180, 0.7f);
            int at = 0;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++, at++)
                {
                    float sum = 0;
                    for (int d = 0; d < 4; d++)
                    {
                        int k = at % delays[d];
                        float back = lines[d][k];
                        soft[d] += (back - soft[d]) * 0.45f; // walls swallow the top end
                        lines[d][k] = v[i] + soft[d] * keep[d];
                        sum += back;
                    }
                    for (int m = 0; m < 2; m++)
                    {
                        int k = at % spread[m];
                        float back = mix[m][k], go = sum + back * 0.5f;
                        mix[m][k] = go;
                        sum = back - go * 0.5f;
                    }
                    body.Run(sum);
                    o[i] = body.High;
                }
            return Level(o, 0.23f);
        }
    }
}
