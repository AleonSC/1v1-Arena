using System;

namespace Racing.Procedural
{
    /// <summary>A finished recording: samples from -1 to 1, left and right taking turns when there are two channels.</summary>
    public sealed class Samples
    {
        public readonly float[] data;
        public readonly int channels, rate;

        public Samples(float[] data, int channels = 1, int rate = Synth.Rate)
        {
            this.data = data;
            this.channels = channels;
            this.rate = rate;
        }
    }

    /// <summary>White noise. Quicker than System.Random, which matters at 44100 a second.</summary>
    public struct Hiss
    {
        uint state;
        public Hiss(int seed) => state = (uint)seed * 2654435761u + 1u;

        /// <summary>-1 to 1.</summary>
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state * (2f / uint.MaxValue) - 1f;
        }

        public float Range(float from, float to) => from + (to - from) * (Next() * 0.5f + 0.5f);
    }

    /// <summary>A filter with a low, a band and a high output. Stays stable when its pitch is swept.</summary>
    public struct Filter
    {
        float g, k, scale, a, b;
        public float Low, Band, High;

        /// <param name="q">How sharply it rings. 0.7 doesn't.</param>
        public Filter(float hz, float q, int rate = Synth.Rate) : this() => Tune(hz, q, rate);

        public void Tune(float hz, float q, int rate = Synth.Rate)
        {
            g = (float)Math.Tan(Math.PI * Math.Min(hz / rate, 0.45f));
            k = 1f / q;
            scale = 1f / (1f + g * (g + k));
        }

        public void Run(float v)
        {
            float rest = v - b, band = scale * (a + g * rest), low = b + g * band;
            a = 2 * band - a;
            b = 2 * low - b;
            Low = low;
            Band = band * k; // as loud as what goes in, at the pitch it is tuned to
            High = v - Band - low;
        }
    }

    /// <summary>
    /// The race's sound effects, all made from scratch. Loops either hold whole cycles or are faded into
    /// themselves, so they repeat without a click.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 44100;

        public static float Sin(float phase) => (float)Math.Sin(phase * (Math.PI * 2));
        public static float Drive(float v) => (float)Math.Tanh(v);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float[] Seconds(float s) => new float[(int)(Rate * s)];

        /// <summary>Makes the loudest sample this loud.</summary>
        static float[] Peak(float[] v, float to)
        {
            float peak = 0.0001f;
            foreach (float s in v) peak = Math.Max(peak, Math.Abs(s));
            for (int i = 0; i < v.Length; i++) v[i] *= to / peak;
            return v;
        }

        /// <summary>Fades the extra bit at the end into the start, so what is left repeats without a seam.</summary>
        static float[] Loop(float[] raw, int channels, float fadeSeconds, bool noise)
        {
            int fade = (int)(Rate * fadeSeconds), n = raw.Length / channels - fade;
            var o = new float[n * channels];
            Array.Copy(raw, o, o.Length);
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade, more = noise ? (float)Math.Sqrt(k) : k, less = noise ? (float)Math.Sqrt(1 - k) : 1 - k;
                for (int c = 0; c < channels; c++) o[i * channels + c] = raw[i * channels + c] * more + raw[(n + i) * channels + c] * less;
            }
            return o;
        }

        // ---- What is heard all the time ------------------------------------------------------------------

        /// <summary>Air rushing past, a different rush in each ear.</summary>
        public static Samples Wind()
        {
            const float fade = 0.6f;
            var raw = new float[(int)(Rate * (4 + fade)) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(11 + c);
                var body = new Filter(420, 0.6f);
                var edge = new Filter(1500, 1.4f);
                float gust = 0;
                for (int i = 0; i < raw.Length / 2; i++)
                {
                    float w = noise.Next();
                    gust += (w - gust) * 0.0004f;
                    body.Run(w);
                    edge.Run(w);
                    raw[i * 2 + c] = (body.Low * 0.9f + edge.Band * 0.35f) * (1 + gust * 22f);
                }
            }
            return new Samples(Peak(Loop(raw, 2, fade, true), 0.8f), 2);
        }

        /// <summary>Rubber singing as it slides: a wavering howl with grit in it.</summary>
        public static Samples Squeal()
        {
            const float fade = 0.4f;
            var raw = Seconds(2.4f + fade);
            var noise = new Hiss(23);
            Filter a = new Filter(930, 16), b = new Filter(1410, 14), c = new Filter(2350, 6), grit = new Filter(3600, 0.9f);
            float drift = 0, phase = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                float w = noise.Next();
                drift += (w - drift) * 0.0009f;
                float bend = 1 + drift * 1.6f;
                if (i % 32 == 0) { a.Tune(930 * bend, 16); b.Tune(1410 * bend, 14); c.Tune(2350 * bend, 6); }
                phase += 930 * bend / Rate;
                a.Run(w);
                b.Run(w);
                c.Run(w);
                grit.Run(w);
                raw[i] = Drive(a.Band * 4.2f + b.Band * 2.6f + c.Band * 1.1f + Sin(phase + w * 0.03f) * 0.22f) * 0.8f + grit.Band * 0.22f;
            }
            return new Samples(Peak(Loop(raw, 1, fade, true), 0.7f));
        }

        /// <summary>Bodywork dragged along concrete.</summary>
        public static Samples Scrape()
        {
            const float fade = 0.3f;
            var raw = Seconds(1.6f + fade);
            var noise = new Hiss(31);
            Filter low = new Filter(310, 3), mid = new Filter(1240, 7), high = new Filter(3300, 5), top = new Filter(5200, 1);
            float catches = 0;
            for (int i = 0; i < raw.Length; i++)
            {
                float w = noise.Next();
                if (noise.Next() > 0.9985f) catches = 1; // where it snags
                catches *= 0.9985f;
                float v = w * (0.5f + catches * 1.5f);
                low.Run(v);
                mid.Run(v);
                high.Run(v);
                top.Run(v);
                raw[i] = Drive(low.Band * 1.6f + mid.Band * 1.7f + high.Band * 1.2f + top.Band * 0.5f);
            }
            return new Samples(Peak(Loop(raw, 1, fade, true), 0.8f));
        }

        /// <summary>How fast a car has to go for the kerb to sound the way it was made.</summary>
        public const float KerbSpeed = 48f;

        /// <summary>A wheel on the kerb's ridges: thirty thumps a second.</summary>
        public static Samples Kerb()
        {
            const int gap = Rate / 30, thumps = 30;
            var o = new float[gap * thumps];
            var noise = new Hiss(37);
            var hiss = new Filter(900, 1);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 0; k < thumps; k++)
                {
                    float hard = noise.Range(0.75f, 1f);
                    for (int i = 0; i < gap; i++)
                    {
                        float t = (float)i / Rate;
                        hiss.Run(noise.Next());
                        o[k * gap + i] = Drive((Sin(92 * t) * Exp(-t * 70) * 0.8f + Sin(236 * t) * Exp(-t * 95) * 0.7f + hiss.Band * Exp(-t * 130) * 2.4f) * hard * Math.Min(1, t * 900));
                    }
                }
            }
            return new Samples(Peak(o, 0.8f));
        }

        /// <summary>Air through the turbo, whistling.</summary>
        public static Samples Turbo()
        {
            const float fade = 0.2f;
            var raw = Seconds(1f + fade);
            var noise = new Hiss(41);
            Filter a = new Filter(4100, 26), b = new Filter(6200, 14), air = new Filter(7500, 0.8f);
            for (int i = 0; i < raw.Length; i++)
            {
                float w = noise.Next(), t = (float)i / Rate;
                a.Run(w);
                b.Run(w);
                air.Run(w);
                raw[i] = a.Band * 2.6f + b.Band * 0.9f + air.Band * 0.12f + Sin(4100 * t) * 0.16f;
            }
            return new Samples(Peak(Loop(raw, 1, fade, true), 0.6f));
        }

        /// <summary>The roar of the flames under boost.</summary>
        public static Samples Afterburner()
        {
            const float fade = 0.3f;
            var raw = new float[(int)(Rate * (1.8f + fade)) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(47 + c);
                Filter low = new Filter(170, 1.2f), mid = new Filter(720, 0.8f), top = new Filter(2600, 0.7f);
                float flutter = 0;
                for (int i = 0; i < raw.Length / 2; i++)
                {
                    float w = noise.Next();
                    flutter += (w - flutter) * 0.004f;
                    low.Run(w);
                    mid.Run(w);
                    top.Run(w);
                    raw[i * 2 + c] = Drive((low.Band * 3f + mid.Band * 1.2f + top.Band * 0.35f) * (1 + flutter * 9f));
                }
            }
            return new Samples(Peak(Loop(raw, 2, fade, true), 0.8f), 2);
        }

        /// <summary>A rocket's motor.</summary>
        public static Samples Rocket()
        {
            const float fade = 0.25f;
            var raw = Seconds(1.25f + fade);
            var noise = new Hiss(53);
            Filter body = new Filter(520, 1.1f), hiss = new Filter(2900, 1f);
            for (int i = 0; i < raw.Length; i++)
            {
                float t = (float)i / Rate, w = noise.Next(), saw = 2 * (88 * t % 1) - 1;
                body.Run(w + saw * 0.4f);
                hiss.Run(w);
                raw[i] = Drive((body.Band * 2.2f + hiss.Band * 0.8f) * (0.75f + 0.25f * Sin(44 * t)));
            }
            return new Samples(Peak(Loop(raw, 1, fade, true), 0.8f));
        }

        /// <summary>A full grandstand, all of them shouting.</summary>
        public static Samples Crowd()
        {
            const int seconds = 5;
            int n = Rate * seconds;
            var o = new float[n * 2];
            var random = new Hiss(59);
            for (int voice = 0; voice < 130; voice++)
            {
                int from = (int)(random.Range(0, 0.999f) * n), length = (int)(Rate * random.Range(0.35f, 1.3f));
                float hz = random.Range(150, 420), rise = random.Range(0.8f, 1.5f), pan = random.Range(0.1f, 0.9f), loud = random.Range(0.4f, 1f), phase = 0;
                Filter throat = new Filter(random.Range(620, 950), 4), mouth = new Filter(random.Range(1100, 1700), 5);
                bool whistle = voice % 26 == 0;
                for (int i = 0; i < length; i++)
                {
                    float k = (float)i / length, env = Clamp01(k * 9) * Clamp01((1 - k) * 4) * loud;
                    float v;
                    if (whistle)
                    {
                        phase += (1900 + 700 * Sin(k * 1.3f)) / Rate;
                        v = Sin(phase) * 0.18f;
                    }
                    else
                    {
                        phase += hz * (1 + (rise - 1) * Sin(k * 0.5f) + 0.012f * Sin(k * 9)) / Rate;
                        float raw = 2 * (phase % 1) - 1 + random.Next() * 0.25f;
                        throat.Run(raw);
                        mouth.Run(raw);
                        v = throat.Band + mouth.Band * 0.6f;
                    }
                    int at = (from + i) % n * 2;
                    o[at] += v * env * (1 - pan);
                    o[at + 1] += v * env * pan;
                }
            }
            // The thousands behind them.
            const float fade = 0.5f;
            var far = new float[(int)(Rate * (seconds + fade)) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(61 + c);
                Filter a = new Filter(620, 1.2f), b = new Filter(1350, 1.6f);
                for (int i = 0; i < far.Length / 2; i++)
                {
                    float w = noise.Next();
                    a.Run(w);
                    b.Run(w);
                    far[i * 2 + c] = a.Band + b.Band * 0.7f;
                }
            }
            far = Loop(far, 2, fade, true);
            for (int i = 0; i < o.Length; i++) o[i] = o[i] * 0.8f + far[i] * 1.6f;
            return new Samples(Peak(o, 0.8f), 2);
        }

        // ---- Driving --------------------------------------------------------------------------------------

        /// <summary>A gear going in, and what is left in the exhaust going off.</summary>
        public static Samples Shift()
        {
            var o = Seconds(0.28f);
            var noise = new Hiss(67);
            Filter crack = new Filter(1500, 1.1f), body = new Filter(330, 1.6f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, w = noise.Next(), late = Math.Max(0, t - 0.045f);
                crack.Run(w);
                body.Run(w);
                float pop = t < 0.045f ? 0 : Exp(-late * 46) * Math.Min(1, late * 2500);
                o[i] = Drive(crack.Band * Exp(-t * 130) * 1.6f + (body.Band * 3.4f + crack.Band * 2.4f + Sin(110 * t) * 0.3f) * pop);
            }
            return new Samples(Peak(o, 0.8f));
        }

        /// <summary>The pressure let out of the turbo when the driver lifts off.</summary>
        public static Samples BlowOff()
        {
            var o = Seconds(0.42f);
            var noise = new Hiss(71);
            var air = new Filter(3000, 1.2f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, k = (float)i / o.Length;
                if (i % 32 == 0) air.Tune(4300 - 2400 * k, 1.2f);
                air.Run(noise.Next());
                float flutter = 0.55f + 0.45f * Sin(t * 31 - 0.1f);
                o[i] = air.Band * flutter * Math.Min(1, t * 160) * (1 - k) * (1 - k);
            }
            return new Samples(Peak(o, 0.6f));
        }

        /// <summary>A rising rush for boosts and pads.</summary>
        public static Samples Boost() => Rush(1.05f, 300, 3400, 70, 210, 73);

        /// <summary>The same with a lot more behind it.</summary>
        public static Samples BigBoost() => Rush(1.9f, 200, 5200, 46, 290, 79);

        static Samples Rush(float seconds, float from, float to, float low, float high, int seed)
        {
            var o = new float[(int)(Rate * seconds) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(seed + c);
                var air = new Filter(from, 1.3f);
                float phase = 0, sub = 0;
                int n = o.Length / 2;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, k = (float)i / n, up = Clamp01(k * 2.6f);
                    if (i % 32 == 0) air.Tune(from * (float)Math.Pow(to / from, up * (1.15f - 0.35f * k)), 1.3f);
                    air.Run(noise.Next());
                    phase += (low + (high - low) * up) * (c == 0 ? 1 : 1.006f) / Rate;
                    sub += 52f / Rate;
                    float env = Math.Min(1, t * 45) * (float)Math.Pow(1 - k, 1.6f);
                    float saw = 2 * (phase % 1) - 1;
                    o[i * 2 + c] = Drive(air.Band * 2.4f + saw * 0.34f * (1 - k) + Sin(sub) * Exp(-t * 9) * 1.4f) * env;
                }
            }
            return new Samples(Peak(o, 0.85f), 2);
        }

        /// <summary>Another car going by, close.</summary>
        public static Samples PassBy()
        {
            var o = Seconds(0.55f);
            var noise = new Hiss(83);
            var air = new Filter(900, 0.9f);
            for (int i = 0; i < o.Length; i++)
            {
                float k = (float)i / o.Length;
                if (i % 32 == 0) air.Tune(1500 - 1150 * k, 0.9f);
                air.Run(noise.Next());
                float swell = (float)Math.Sin(Math.PI * Math.Pow(k, 0.7));
                o[i] = (air.Band + air.Low * 0.8f) * swell * swell;
            }
            return new Samples(Peak(o, 0.7f));
        }

        /// <summary>Into the wall: a thud, metal folding, and bits falling off.</summary>
        public static Samples Crash()
        {
            var o = new float[(int)(Rate * 1.1f) * 2];
            float[] metal = { 217, 341, 523, 787, 1103, 1619, 2411 };
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(89 + c);
                Filter crunch = new Filter(850, 0.8f), glass = new Filter(4200, 1.5f);
                float crumble = 0;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float t = (float)i / Rate, w = noise.Next();
                    if (noise.Next() > 0.9975f + 0.002f * Clamp01(t * 1.2f)) crumble = noise.Range(0.4f, 1f) * Exp(-t * 3.2f);
                    crumble *= 0.997f;
                    crunch.Run(w * (Exp(-t * 13) + crumble * 0.6f));
                    glass.Run(w * crumble);
                    float ring = 0;
                    for (int m = 0; m < metal.Length; m++) ring += Sin(metal[m] * (1 + 0.004f * c) * t) * Exp(-t * (13 + m * 5));
                    o[i * 2 + c] = Drive(crunch.Band * 3.4f + glass.Band * 1.3f + ring * 0.16f + Sin(58 * t + 0.6f * Exp(-t * 40)) * Exp(-t * 15) * 1.5f);
                }
            }
            return new Samples(Peak(o, 0.9f), 2);
        }

        /// <summary>Two cars leaning on each other.</summary>
        public static Samples Bump()
        {
            var o = Seconds(0.34f);
            var noise = new Hiss(97);
            Filter thud = new Filter(300, 1.2f), panel = new Filter(1350, 2f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, w = noise.Next();
                thud.Run(w * Exp(-t * 26));
                panel.Run(w * Exp(-t * 48));
                o[i] = Drive(thud.Band * 5f + panel.Band * 3.4f + Sin(94 * t) * Exp(-t * 26) * 0.7f + (Sin(486 * t) + Sin(733 * t) + Sin(1180 * t) * 0.6f) * Exp(-t * 34) * 0.30f);
            }
            return new Samples(Peak(o, 0.85f));
        }

        /// <summary>Back on the road after a jump.</summary>
        public static Samples Land()
        {
            var o = Seconds(0.5f);
            var noise = new Hiss(101);
            Filter dust = new Filter(480, 0.8f), tyre = new Filter(1150, 5f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, w = noise.Next(), late = Math.Max(0, t - 0.05f);
                dust.Run(w * Exp(-t * 17));
                tyre.Run(w * Exp(-late * 20) * (t > 0.05f ? 1 : 0));
                o[i] = Drive(Sin(52 * t + 0.9f * (1 - Exp(-t * 30))) * Exp(-t * 13) * 0.9f + Sin(148 * t) * Exp(-t * 24) * 0.6f + dust.Band * 3.6f + tyre.Band * 2.2f);
            }
            return new Samples(Peak(o, 0.85f));
        }

        // ---- Power-ups ------------------------------------------------------------------------------------

        /// <summary>Struck glass or metal: partials that ring for different times.</summary>
        static void Ring(float[] o, float at, float hz, float loud, float seconds)
        {
            int from = (int)(Rate * at);
            for (int i = from; i < o.Length; i++)
            {
                float t = (float)(i - from) / Rate, fall = Exp(-t * 5f / seconds);
                if (fall < 0.002f) return;
                o[i] += (Sin(hz * t) + 0.45f * Sin(hz * 2.003f * t) * Exp(-t * 6) + 0.22f * Sin(hz * 4.1f * t) * Exp(-t * 14)) * fall * loud * Math.Min(1, t * 700);
            }
        }

        /// <summary>An item box bursting: glass, then a run of bells.</summary>
        public static Samples Box()
        {
            var o = Seconds(1.1f);
            var random = new Hiss(103);
            for (int i = 0; i < 16; i++) Ring(o, random.Range(0, 0.09f), random.Range(2300, 8200), random.Range(0.05f, 0.16f), random.Range(0.10f, 0.4f));
            float[] run = { 880f, 1318.5f, 1760f, 2637f };
            for (int i = 0; i < run.Length; i++) Ring(o, 0.04f + i * 0.055f, run[i], 0.26f, 0.55f);
            return new Samples(Peak(o, 0.7f));
        }

        /// <summary>A drift has saved up another size of slingshot: a zap that climbs into a bright double note.</summary>
        public static Samples Charge()
        {
            var o = Seconds(0.6f);
            var noise = new Hiss(109);
            var air = new Filter(5200, 2.5f);
            float phase = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, hz = 260 + 1500 * (1 - Exp(-t * 26));
                phase += hz / Rate;
                air.Run(noise.Next() * Exp(-t * 26));
                o[i] = Drive((Sin(phase) + 0.5f * Sin(phase * 2.01f)) * 1.6f) * Exp(-t * 20) * Math.Min(1, t * 900) * 0.4f + air.Band * 0.7f;
            }
            Ring(o, 0.045f, 1174.7f, 0.42f, 0.28f);
            Ring(o, 0.085f, 1760f, 0.46f, 0.45f);
            return new Samples(Peak(o, 0.65f));
        }

        public static Samples Tick()
        {
            var o = Seconds(0.05f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                o[i] = (Sin(1760 * t) + 0.5f * Sin(3520 * t)) * Exp(-t * 110) * Math.Min(1, t * 1500);
            }
            return new Samples(Peak(o, 0.5f));
        }

        /// <summary>The draw is over: there is something in the slot.</summary>
        public static Samples Ready()
        {
            var o = Seconds(0.7f);
            Ring(o, 0, 1318.5f, 0.5f, 0.4f);
            Ring(o, 0.07f, 1975.5f, 0.6f, 0.6f);
            return new Samples(Peak(o, 0.6f));
        }

        /// <summary>A rocket leaving the rail.</summary>
        public static Samples Launch()
        {
            var o = Seconds(1.15f);
            var noise = new Hiss(107);
            Filter air = new Filter(700, 1.2f), low = new Filter(150, 1f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, k = (float)i / o.Length, w = noise.Next();
                if (i % 32 == 0) air.Tune(600 + 3200 * Exp(-(t - 0.12f) * (t - 0.12f) * 26), 1.2f);
                air.Run(w);
                low.Run(w);
                float env = Math.Min(1, t * 120) * (1 - k) * (1 - k);
                o[i] = Drive(air.Band * 2.6f + low.Band * 3f + Sin(120 * t * (1 - 0.4f * k)) * Exp(-t * 18) * 1.6f) * env;
            }
            return new Samples(Peak(o, 0.85f));
        }

        /// <summary>The rocket behind you.</summary>
        public static Samples Warning()
        {
            var o = Seconds(0.075f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, k = (float)i / o.Length;
                o[i] = Drive((Sin(1480 * t) + 0.4f * Sin(2960 * t)) * 1.8f) * Math.Min(1, t * 700) * Math.Min(1, (1 - k) * 8);
            }
            return new Samples(Peak(o, 0.5f));
        }

        /// <summary>A mine clanking down on the road and arming itself.</summary>
        public static Samples Mine()
        {
            var o = Seconds(0.75f);
            var noise = new Hiss(109);
            var clank = new Filter(1900, 4f);
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate, bounce = t > 0.13f ? Exp(-(t - 0.13f) * 60) * 0.5f : 0;
                clank.Run(noise.Next() * (Exp(-t * 55) + bounce));
                float hit = Exp(-t * 26) + bounce;
                o[i] = Drive(clank.Band * 1.6f + (Sin(310 * t) + Sin(827 * t) * 0.7f + Sin(1390 * t) * 0.4f) * hit * 0.5f);
            }
            for (int b = 0; b < 3; b++) Ring(o, 0.28f + b * 0.1f, 1900 + b * 280, 0.38f, 0.08f);
            return new Samples(Peak(o, 0.75f));
        }

        /// <summary>A crack, a fireball, a floor-shaking drop, and debris raining down.</summary>
        public static Samples Bang()
        {
            var o = new float[(int)(Rate * 2.6f) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(113 + c);
                Filter fire = new Filter(2600, 0.7f), roar = new Filter(640, 0.7f), rumble = new Filter(130, 0.9f), bits = new Filter(3100, 2f);
                float phase = 0, bit = 0;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float t = (float)i / Rate, w = noise.Next();
                    if (i % 32 == 0) fire.Tune(260 + 4200 * Exp(-t * 5), 0.7f);
                    fire.Run(w);
                    rumble.Run(w);
                    roar.Run(w);
                    if (t > 0.15f && noise.Next() > 0.9992f) bit = noise.Range(0.2f, 1f) * Exp(-t * 1.6f);
                    bit *= 0.9965f;
                    bits.Run(w * bit);
                    phase += (31 + 95 * Exp(-t * 9)) / Rate;
                    float v = w * Exp(-t * 110) * 2f + fire.Low * Exp(-t * 4.2f) * 3.0f + fire.Band * Exp(-t * 3.4f) * 1.8f + roar.Band * Exp(-t * 2.8f) * 2.2f + rumble.Band * Exp(-t * 1.9f) * 1.8f + Sin(phase) * Exp(-t * 3.6f) * 0.75f;
                    o[i * 2 + c] = Drive(v * 1.2f) * Clamp01((2.6f - t) * 3) + bits.Band * 0.7f;
                }
            }
            return new Samples(Peak(o, 0.95f), 2);
        }

        /// <summary>The pulse going out: electricity, falling away to nothing.</summary>
        public static Samples Pulse()
        {
            var o = new float[(int)(Rate * 1.7f) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(127 + c);
                var zap = new Filter(3000, 1.4f);
                float a = 0, b = 0, sub = 0, hold = 0;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float t = (float)i / Rate, sweep = Exp(-t * 3.4f);
                    a += (130 + 1700 * sweep) * (1 + 0.01f * c) / Rate;
                    b += (113 + 640 * sweep) / Rate;
                    sub += (34 + 70 * Exp(-t * 7)) / Rate;
                    if (i % 90 == 0) hold = noise.Next(); // crackle
                    if (i % 32 == 0) zap.Tune(500 + 5200 * sweep, 1.4f);
                    zap.Run(hold * 0.8f + noise.Next() * 0.4f);
                    float tone = Sin(a + 1.6f * Sin(b) * sweep);
                    o[i * 2 + c] = Drive(tone * 1.0f * Exp(-t * 2.6f) + zap.Band * 2.6f * Exp(-t * 2.6f) + Sin(sub) * 0.7f * Exp(-t * 3)) * Math.Min(1, t * 300);
                }
            }
            return new Samples(Peak(o, 0.9f), 2);
        }

        /// <summary>A shield taking a hit.</summary>
        public static Samples Block()
        {
            var o = Seconds(1.2f);
            var noise = new Hiss(131);
            var spark = new Filter(5200, 1.2f);
            float phase = 0;
            for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / Rate;
                spark.Run(noise.Next());
                phase += (180 + 520 * Exp(-t * 11)) / Rate;
                o[i] = Drive(spark.Band * Exp(-t * 20) * 1.6f + Sin(phase) * Exp(-t * 8) * 1.1f);
            }
            float[] partials = { 523, 891, 1244, 1787, 2630 };
            for (int i = 0; i < partials.Length; i++) Ring(o, 0.004f * i, partials[i], 0.28f / (1 + i * 0.4f), 0.9f);
            return new Samples(Peak(o, 0.8f));
        }

        public static Samples ShieldUp() => Shimmer(0.95f, 1);
        public static Samples ShieldDown() => Shimmer(0.6f, -1);

        static Samples Shimmer(float seconds, int way)
        {
            var o = Seconds(seconds);
            float[] notes = { 220, 329.6f, 440, 659.3f, 880 };
            for (int v = 0; v < notes.Length; v++)
            {
                float phase = v * 0.21f;
                for (int i = 0; i < o.Length; i++)
                {
                    float k = (float)i / o.Length, slide = way > 0 ? 0.5f + 0.5f * Clamp01(k * 3) : 1 - 0.55f * k;
                    phase += notes[v] * slide / Rate;
                    float env = Clamp01(k * 14) * (1 - k) * (0.75f + 0.25f * Sin(k * seconds * 17 + v * 0.3f));
                    o[i] += (Sin(phase) + 0.35f * Sin(phase * 2.01f) + 0.2f * Sin(phase * 3.98f)) * env;
                }
            }
            return new Samples(Peak(o, 0.6f));
        }

        /// <summary>A phase glitch: the sound of the car skips like a scratched disc and drops through the floor, or climbs back up.</summary>
        public static Samples PhaseOut() => Glitch(0.75f, -1);
        public static Samples PhaseIn() => Glitch(0.5f, 1);

        static Samples Glitch(float seconds, int way)
        {
            var o = new float[(int)(Rate * seconds) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(137 + way + c);
                var soft = new Filter(2400, 0.7f);
                float a = 0, b = 0, held = 0, pitch = 1, gate = 1;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float k = (float)i / (o.Length / 2), high = way > 0 ? k : 1 - k;
                    // Every skip lands on another note, and some land on nothing.
                    if (i % (Rate / 34) == 0)
                    {
                        pitch = 1 + (int)noise.Range(0, 4) * 0.5f;
                        gate = noise.Next() > -0.55f ? 1 : 0.12f;
                    }
                    a += (70 + 620 * high * high) * pitch / Rate;
                    b += (55 + 190 * high) / Rate;
                    int coarse = 6 + (int)(34 * (1 - high)); // fewer and fewer samples
                    if (i % coarse == 0) held = Drive((a % 1 < 0.5f ? 0.7f : -0.7f) + 0.8f * Sin(b) + 0.35f * noise.Next());
                    soft.Run((float)Math.Round(held * 7) / 7 * gate);
                    o[i * 2 + c] = soft.Low * Clamp01(k * 60) * (way > 0 ? Clamp01((1 - k) * 6) : (1 - k) * (1 - k));
                }
            }
            return new Samples(Peak(o, 0.7f), 2);
        }

        /// <summary>A portal tearing open: a hum winding itself up out of nothing.</summary>
        public static Samples Portal()
        {
            var o = new float[(int)(Rate * 1.0f) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(149 + c);
                var air = new Filter(300, 2.2f);
                float a = 0, b = 0, beat = c * 0.25f;
                int n = o.Length / 2;
                for (int i = 0; i < n; i++)
                {
                    float k = (float)i / n, up = Clamp01(k * 1.9f), climb = up * up;
                    a += (62 + 250 * climb) / Rate;
                    b += (93 + 379 * climb) * (c == 0 ? 1 : 1.007f) / Rate;
                    beat += (7 + 26 * climb) / Rate;
                    if (i % 32 == 0) air.Tune(300 + 4200 * climb, 2.2f);
                    air.Run(noise.Next());
                    float swirl = 0.55f + 0.45f * Sin(beat), fade = up < 1 ? 0.15f + 0.85f * climb : 1 - Clamp01((k - 0.526f) / 0.474f);
                    o[i * 2 + c] = Drive((Sin(a + 0.35f * Sin(b)) * 1.1f + 0.5f * Sin(b * 2) * swirl + air.Band * 1.5f * swirl) * fade * Clamp01(k * 40));
                }
            }
            return new Samples(Peak(o, 0.75f), 2);
        }

        /// <summary>Into a wormhole: everything is sucked away, and then the floor drops out.</summary>
        public static Samples WarpIn()
        {
            const float gulp = 0.16f;
            var o = new float[(int)(Rate * 1.5f) * 2];
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(157 + c);
                var air = new Filter(800, 1.1f);
                float sub = 0, fall = 0;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float t = (float)i / Rate, after = Math.Max(0, t - gulp), k = Clamp01(t / gulp);
                    if (i % 32 == 0) air.Tune(t < gulp ? 500 + 6500 * k * k : 250 + 5200 * Exp(-after * 4.5f), 1.1f);
                    air.Run(noise.Next());
                    sub += (31 + 95 * Exp(-after * 6)) / Rate;
                    fall += (110 + 1500 * Exp(-after * 5.5f)) * (c == 0 ? 1 : 1.009f) / Rate;
                    float before = t < gulp ? k * k : 0, boom = t < gulp ? 0 : Math.Min(1, after * 250);
                    o[i * 2 + c] = Drive(air.Band * (before * 2.2f + boom * 3.4f * Exp(-after * 2.8f)) + boom * (Sin(sub) * 0.7f * Exp(-after * 4) + Sin(fall + 0.8f * Sin(fall * 0.5f)) * 0.75f * Exp(-after * 3)));
                }
            }
            return new Samples(Peak(o, 0.9f), 2);
        }

        /// <summary>Out of a wormhole: a clap, and the ringing it leaves in the air.</summary>
        public static Samples WarpOut()
        {
            var o = new float[(int)(Rate * 1.4f) * 2];
            float[] notes = { 392f, 587.3f, 784f, 1174.7f, 1568f };
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(163 + c);
                Filter clap = new Filter(1900, 0.8f), tail = new Filter(700, 0.7f);
                float sub = 0;
                for (int i = 0; i < o.Length / 2; i++)
                {
                    float t = (float)i / Rate, w = noise.Next();
                    clap.Run(w);
                    tail.Run(w);
                    sub += (40 + 120 * Exp(-t * 13)) / Rate;
                    float v = clap.Band * 3.4f * Exp(-t * 13) + tail.Low * 1.5f * Exp(-t * 4) + Sin(sub) * 0.65f * Exp(-t * 7);
                    for (int k = 0; k < notes.Length; k++) v += Sin(notes[k] * (1 + 0.004f * c) * (t - 0.05f * t * t) + k * 0.3f) * 0.30f * Exp(-t * (2.4f + k * 0.8f)) * (0.7f + 0.3f * Sin(t * 11 + k * 0.21f + c * 0.5f));
                    o[i * 2 + c] = Drive(v) * Math.Min(1, t * 700);
                }
            }
            return new Samples(Peak(o, 0.9f), 2);
        }

        /// <summary>What it is like in there: air tearing past, round and round, over a chord that never settles.</summary>
        public static Samples Warp()
        {
            const float seconds = 2f, fade = 0.4f;
            var raw = new float[(int)(Rate * (seconds + fade)) * 2];
            float[] notes = { 55, 82.5f, 110, 165, 247.5f }; // whole cycles in two seconds
            for (int c = 0; c < 2; c++)
            {
                var noise = new Hiss(167 + c);
                Filter air = new Filter(900, 1.6f), high = new Filter(4200, 1.2f);
                for (int i = 0; i < raw.Length / 2; i++)
                {
                    float t = (float)i / Rate, w = noise.Next(), round = Sin(t * 1.5f + c * 0.5f); // from one ear to the other
                    if (i % 32 == 0) air.Tune(1000 + 620 * round, 1.6f);
                    air.Run(w);
                    high.Run(w);
                    float v = air.Band * (1.5f + 0.7f * round) + high.Band * 0.4f * (0.6f + 0.4f * Sin(t * 4 + c * 0.25f));
                    for (int k = 0; k < notes.Length; k++) v += Sin(notes[k] * t + 0.5f * Sin(t * (k + 1) * 0.5f + c * 0.25f)) * 0.30f / (1 + k * 0.3f);
                    raw[i * 2 + c] = Drive(v * 0.8f);
                }
            }
            return new Samples(Peak(Loop(raw, 2, fade, true), 0.8f), 2);
        }

        // ---- The race -------------------------------------------------------------------------------------

        public static Samples Lap()
        {
            var o = Seconds(0.9f);
            Ring(o, 0, 1046.5f, 0.5f, 0.4f);
            Ring(o, 0.09f, 1318.5f, 0.5f, 0.4f);
            Ring(o, 0.18f, 1760f, 0.6f, 0.7f);
            return new Samples(Peak(o, 0.6f));
        }

        /// <summary>One lap to go. In the music's key.</summary>
        public static Samples FinalLap()
        {
            var o = new float[(int)(Rate * 1.7f) * 2];
            float[][] stabs = { new[] { 440f, 523.3f, 659.3f }, new[] { 440f, 523.3f, 659.3f }, new[] { 523.3f, 659.3f, 784f }, new[] { 587.3f, 740f, 880f } };
            float[] at = { 0, 0.2f, 0.4f, 0.6f }, length = { 0.16f, 0.16f, 0.16f, 1.0f };
            for (int i = 0; i < stabs.Length; i++) Brass(o, at[i], length[i], stabs[i], 0.3f);
            return new Samples(Peak(o, 0.75f), 2);
        }

        /// <summary>Over the line. Winners get the trumpets.</summary>
        public static Samples Finish(bool won)
        {
            var o = new float[(int)(Rate * 3.4f) * 2];
            if (won)
            {
                float[] c = { 261.6f, 392f, 523.3f, 659.3f }, f = { 349.2f, 440f, 523.3f, 698.5f }, g = { 392f, 493.9f, 587.3f, 784f }, top = { 261.6f, 523.3f, 659.3f, 784f, 1046.5f };
                Brass(o, 0, 0.12f, c, 0.3f);
                Brass(o, 0.16f, 0.12f, c, 0.3f);
                Brass(o, 0.32f, 0.12f, c, 0.3f);
                Brass(o, 0.48f, 0.34f, f, 0.3f);
                Brass(o, 0.88f, 0.34f, g, 0.3f);
                Brass(o, 1.28f, 1.9f, top, 0.3f);
            }
            else
            {
                Brass(o, 0, 0.3f, new[] { 440f, 523.3f, 659.3f }, 0.25f);
                Brass(o, 0.36f, 0.3f, new[] { 392f, 493.9f, 587.3f }, 0.25f);
                Brass(o, 0.72f, 1.8f, new[] { 349.2f, 440f, 523.3f }, 0.25f);
            }
            return new Samples(Peak(o, 0.75f), 2);
        }

        /// <summary>A chord on a stack of detuned saws, opening up as it is blown.</summary>
        static void Brass(float[] o, float at, float seconds, float[] chord, float loud)
        {
            int from = (int)(Rate * at), n = Math.Min((int)(Rate * (seconds + 0.25f)), o.Length / 2 - from);
            for (int c = 0; c < 2; c++)
            {
                var tone = new Filter(800, 0.9f);
                var phase = new float[chord.Length * 3];
                for (int i = 0; i < phase.Length; i++) phase[i] = (i * 0.377f + c * 0.19f) % 1;
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / Rate, env = Math.Min(1, t * 60) * (t < seconds ? 1 - 0.25f * t / seconds : 0.75f * Math.Max(0, 1 - (t - seconds) / 0.25f)), v = 0;
                    for (int p = 0; p < phase.Length; p++)
                    {
                        phase[p] = (phase[p] + chord[p / 3] * (1 + (p % 3 - 1) * 0.0045f) / Rate) % 1;
                        v += 2 * phase[p] - 1;
                    }
                    if (i % 32 == 0) tone.Tune(700 + 3600 * Math.Min(1, t * 14) * env, 0.9f);
                    tone.Run(v);
                    o[(from + i) * 2 + c] += Drive(tone.Low * 0.35f) * env * loud;
                }
            }
        }
    }
}
