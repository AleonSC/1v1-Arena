using System;

namespace Racing.Procedural
{
    /// <summary>
    /// The music: fifty seconds of synthwave in A minor that go round for ever. Eight bars of groove, eight with
    /// the tune, a quiet stretch that builds, and the tune again with everything on.
    /// </summary>
    public sealed class Soundtrack
    {
        const int Rate = 32000, Step = 3200, StepsPerBar = 16, Bars = 32; // a sixteenth is a tenth of a second: 150 bpm
        const int Bar = Step * StepsPerBar, Length = Bar * Bars;

        static readonly int[][] Chords = // root first
        {
            new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 48, 52, 55 }, new[] { 43, 47, 50 },
            new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 50, 53, 57 }, new[] { 40, 44, 47 },
        };
        /// <summary>Start and length in sixteenths, and the note.</summary>
        static readonly int[,] Tune =
        {
            { 0, 6, 76 }, { 6, 2, 74 }, { 8, 4, 72 }, { 12, 4, 69 },
            { 16, 6, 72 }, { 22, 2, 74 }, { 24, 6, 77 }, { 30, 2, 76 },
            { 32, 8, 79 }, { 40, 4, 76 }, { 44, 4, 72 },
            { 48, 6, 74 }, { 54, 2, 71 }, { 56, 8, 74 },
            { 64, 6, 76 }, { 70, 2, 79 }, { 72, 4, 81 }, { 76, 4, 79 },
            { 80, 6, 81 }, { 86, 2, 79 }, { 88, 4, 77 }, { 92, 4, 72 },
            { 96, 6, 77 }, { 102, 2, 76 }, { 104, 4, 74 }, { 108, 4, 77 },
            { 112, 8, 76 }, { 120, 4, 80 }, { 124, 4, 83 },
        };
        static readonly int[] Arp = { 0, 1, 2, 3, 4, 3, 2, 1, 0, 2, 1, 3, 2, 4, 3, 5 };

        // The dry mix, and what is sent to the delay and to the room, left and right taking turns.
        readonly float[] mix = new float[Length * 2], delay = new float[Length * 2], room = new float[Length * 2];
        /// <summary>Everything but the drums ducks out of the kick's way.</summary>
        readonly float[] pump = new float[Length];
        Hiss noise = new Hiss(7);

        public static Samples Make()
        {
            var s = new Soundtrack();
            s.Play();
            return new Samples(s.mix, 2, Rate);
        }

        /// <summary>The quiet stretch: no kick for its first four bars.</summary>
        static bool Quiet(int bar) => bar >= 16 && bar < 20;

        void Play()
        {
            for (int i = 0; i < Length; i++)
            {
                float t = (float)(i % (Step * 4)) / (Step * 4);
                pump[i] = Quiet(i / Bar) ? 0.9f : 0.30f + 0.70f * Math.Min(1, t * t * 3.2f + t * 0.5f);
            }
            for (int bar = 0; bar < Bars; bar++)
            {
                int[] chord = Chords[bar % 8];
                Pad(bar * Bar, chord, Quiet(bar) ? 1.25f : 0.8f);
                Drums(bar);
                for (int s = 0; s < StepsPerBar; s++)
                {
                    int at = bar * Bar + s * Step;
                    if (!Quiet(bar)) Bass(at, chord[0] - 12 + (s % 8 == 3 || s % 8 == 6 ? 12 : 0), s % 4 == 0 ? 0.7f : 1f, bar >= 24 ? 1.25f : 1f);
                    int k = Arp[(s + bar % 2 * 5) % Arp.Length];
                    float open = Quiet(bar) ? 0.35f + 0.65f * (bar - 16 + s / 16f) / 4f : bar < 8 ? 0.8f : 0.55f;
                    Pluck(at, chord[k % 3] + 24 + k / 3 * 12, s % 2 == 0 ? 0.32f : 0.68f, open);
                }
            }
            for (int i = 0; i < Tune.GetLength(0); i++)
            {
                int at = Tune[i, 0] * Step, length = Tune[i, 1] * Step, note = Tune[i, 2];
                Lead(8 * Bar + at, length, note, 0.9f);
                if (at < 4 * Bar) Lead(16 * Bar + at, length, note - 12, 0.5f);
                Lead(24 * Bar + at, length, note, 0.85f);
                Lead(24 * Bar + at, length, note + 12, 0.38f);
            }
            Delay();
            Room();
            for (int i = 0; i < mix.Length; i++) mix[i] = Synth.Drive(mix[i] * 1.05f) * 0.88f;
        }

        static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

        void Add(int i, float v, float pan, float toDelay, float toRoom)
        {
            int at = i % Length * 2;
            float l = v * (1 - pan), r = v * pan;
            mix[at] += l;
            mix[at + 1] += r;
            if (toDelay > 0) { delay[at] += l * toDelay; delay[at + 1] += r * toDelay; }
            if (toRoom > 0) { room[at] += l * toRoom; room[at + 1] += r * toRoom; }
        }

        /// <summary>A sawtooth with its corner rounded off, so that high notes don't fizz.</summary>
        struct Saw
        {
            float phase, step;
            public Saw(float hz, float from) { phase = from; step = hz / Rate; }
            public void Bend(float hz) => step = hz / Rate;

            public float Next()
            {
                phase += step;
                if (phase >= 1) phase -= 1;
                float v = 2 * phase - 1;
                if (phase < step) { float t = phase / step; v -= t + t - t * t - 1; }
                else if (phase > 1 - step) { float t = (phase - 1) / step; v -= t * t + t + t + 1; }
                return v;
            }
        }

        // ---- Instruments ----------------------------------------------------------------------------------

        void Pad(int at, int[] chord, float loud)
        {
            for (int n = 0; n < 4; n++)
            {
                float hz = Hz(chord[n % 3] + (n == 3 ? 24 : 12));
                for (int v = 0; v < 3; v++)
                {
                    var saw = new Saw(hz * (1 + (v - 1) * 0.0052f), (n * 0.31f + v * 0.43f) % 1);
                    var tone = new Filter(Quiet(at / Bar) ? 1500 : 1050, 0.7f, Rate);
                    float pan = 0.5f + (v - 1) * 0.38f;
                    const int tail = Step * 2;
                    for (int i = 0; i < Bar + tail; i++)
                    {
                        float env = Math.Min(1, i / (Step * 1.5f)) * Math.Min(1, (Bar + tail - i) / (float)tail);
                        tone.Run(saw.Next());
                        Add(at + i, tone.Low * env * pump[(at + i) % Length] * 0.062f * loud, pan, 0, 0.5f);
                    }
                }
            }
        }

        void Bass(int at, int note, float hard, float open)
        {
            float hz = Hz(note);
            Saw a = new Saw(hz, 0.1f), b = new Saw(hz * 1.008f, 0.6f);
            var tone = new Filter(500, 1.6f, Rate);
            const int n = (int)(Step * 0.96f);
            float sub = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, env = Math.Min(1, i / 60f) * Math.Min(1, (n - i) / 260f);
                if (i % 16 == 0) tone.Tune(210 + 2600 * hard * open * (float)Math.Exp(-t * 24), 1.6f, Rate);
                tone.Run(a.Next() + b.Next());
                sub += hz / Rate;
                Add(at + i, (Synth.Drive(tone.Low * 1.1f) * 0.34f + Synth.Sin(sub) * 0.13f) * env * pump[(at + i) % Length], 0.5f, 0, 0);
            }
        }

        void Pluck(int at, int note, float pan, float open)
        {
            float hz = Hz(note);
            Saw a = new Saw(hz, 0.2f), b = new Saw(hz * 1.006f, 0.7f);
            var tone = new Filter(900, 1.8f, Rate);
            const int n = Step * 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, env = Math.Min(1, i / 40f) * (float)Math.Exp(-t * 15) * Math.Min(1, (n - i) / 400f);
                if (i % 16 == 0) tone.Tune(380 + 5200 * open * (float)Math.Exp(-t * 19), 1.8f, Rate);
                tone.Run(a.Next() + b.Next());
                Add(at + i, tone.Low * env * (0.35f + 0.65f * pump[(at + i) % Length]) * 0.19f, pan, 0.45f, 0.12f);
            }
        }

        void Lead(int at, int length, int note, float loud)
        {
            float hz = Hz(note);
            Saw a = new Saw(hz, 0.15f), b = new Saw(hz, 0.55f), c = new Saw(hz * 0.5f, 0.35f);
            var tone = new Filter(2000, 1.1f, Rate);
            int n = length + Step / 2;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, env = Math.Min(1, i / 250f) * (i < length ? 0.72f + 0.28f * (float)Math.Exp(-t * 7) : 0.72f * (n - i) / (n - length));
                if (i % 16 == 0)
                {
                    // Slides up into the note, and wavers when it is held.
                    float bend = 1 - 0.028f * (float)Math.Exp(-t * 42) + 0.0065f * Synth.Sin(t * 5.6f) * Math.Min(1, Math.Max(0, t - 0.22f) * 5);
                    a.Bend(hz * bend * 0.9965f);
                    b.Bend(hz * bend * 1.0035f);
                    c.Bend(hz * bend * 0.5f);
                    tone.Tune(1900 + 3000 * (float)Math.Exp(-t * 5), 1.1f, Rate);
                }
                float left = a.Next(), right = b.Next(), under = c.Next() * 0.4f;
                tone.Run((left + right) * 0.6f + under);
                Add(at + i, tone.Low * env * loud * 0.27f, 0.5f, 0.42f, 0.30f);
            }
        }

        // ---- Drums ----------------------------------------------------------------------------------------

        void Drums(int bar)
        {
            int start = bar * Bar;
            bool quiet = Quiet(bar), building = bar >= 20 && bar < 24, fill = bar % 8 == 7;
            if (bar % 8 == 0) Cymbal(start, 2.4f, 0.20f);
            if (bar == 22) Riser(start, Bar * 2);
            for (int s = 0; s < StepsPerBar; s++)
            {
                int at = start + s * Step;
                if (s % 4 == 0 && !quiet) Kick(at);
                if (quiet ? s == 8 : s % 8 == 4) Snare(at, 1f);
                if (bar == 23 && s >= 8) Snare(at, 0.35f + 0.08f * (s - 8)); // the roll into the last part
                if (fill && bar != 23 && s >= 10 && s % 2 == 0) Tom(at, 190 - (s - 10) * 20, 0.35f + (s - 10) * 0.07f);
                if (quiet) { if (s % 4 == 2) Hat(at, 0.05f, 60); continue; }
                Hat(at, s % 4 == 2 ? 0.22f : 0.10f, s % 4 == 2 && !building ? 17 : 62);
            }
        }

        void Kick(int at)
        {
            float phase = 0;
            const int n = (int)(Rate * 0.26f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                phase += (46 + 175 * (float)Math.Exp(-t * 42)) / Rate;
                float click = i < 90 ? noise.Next() * (1 - i / 90f) * 0.25f : 0;
                Add(at + i, (Synth.Drive(Synth.Sin(phase) * 1.7f) * (float)Math.Exp(-t * 11) + click) * Math.Min(1, (n - i) / 300f) * 0.80f, 0.5f, 0, 0);
            }
        }

        void Snare(int at, float loud)
        {
            var body = new Filter(1900, 0.7f, Rate);
            const int n = (int)(Rate * 0.24f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                body.Run(noise.Next());
                float v = (body.Band * 0.9f + body.High * 0.45f) * (float)Math.Exp(-t * 17) + (Synth.Sin(196 * t) + 0.6f * Synth.Sin(331 * t)) * (float)Math.Exp(-t * 25) * 0.55f;
                Add(at + i, v * loud * 0.78f, 0.5f, 0, 0.75f);
            }
        }

        void Hat(int at, float loud, float fall)
        {
            var top = new Filter(8200, 0.9f, Rate);
            int n = Math.Min((int)(Rate * 5f / fall), Step * 2);
            for (int i = 0; i < n; i++)
            {
                top.Run(noise.Next());
                Add(at + i, top.High * (float)Math.Exp(-i * fall / Rate) * loud * 1.6f, 0.58f, 0, 0.05f);
            }
        }

        void Tom(int at, float hz, float loud)
        {
            float phase = 0;
            const int n = (int)(Rate * 0.34f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                phase += hz * (1 + 0.7f * (float)Math.Exp(-t * 24)) / Rate;
                Add(at + i, Synth.Drive(Synth.Sin(phase) * 1.4f) * (float)Math.Exp(-t * 9) * loud, 0.2f + (hz - 90) / 170f, 0, 0.5f);
            }
        }

        void Cymbal(int at, float seconds, float loud)
        {
            for (int c = 0; c < 2; c++)
            {
                var top = new Filter(4800, 0.6f, Rate);
                for (int i = 0; i < Rate * seconds; i++)
                {
                    top.Run(noise.Next());
                    Add(at + i, top.High * (float)Math.Exp(-i * 2.2f / Rate) * loud, c, 0, 0.2f);
                }
            }
        }

        void Riser(int at, int n)
        {
            var air = new Filter(400, 2f, Rate);
            for (int i = 0; i < n; i++)
            {
                float k = (float)i / n;
                if (i % 16 == 0) air.Tune(350 + 6500 * k * k, 2f, Rate);
                air.Run(noise.Next());
                Add(at + i, air.Band * k * k * 0.42f, 0.5f + 0.4f * Synth.Sin(k * 6), 0.1f, 0.3f);
            }
        }

        // ---- Space ----------------------------------------------------------------------------------------

        /// <summary>Echoes a dotted eighth apart that bounce from side to side. Twice round, so the end runs into the start.</summary>
        void Delay()
        {
            const int gap = Step * 3;
            var wet = new float[Length * 2];
            float dullL = 0, dullR = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Length; i++)
                {
                    int from = (i - gap + Length) % Length * 2;
                    dullL += (delay[from + 1] + wet[from + 1] * 0.46f - dullL) * 0.55f;
                    dullR += (delay[from] + wet[from] * 0.46f - dullR) * 0.55f;
                    wet[i * 2] = dullL;
                    wet[i * 2 + 1] = dullR;
                }
            for (int i = 0; i < wet.Length; i++)
            {
                mix[i] += wet[i];
                room[i] += wet[i] * 0.2f;
            }
        }

        void Room()
        {
            int[] delays = { 1109, 1277, 1423, 1597 };
            for (int c = 0; c < 2; c++)
                for (int d = 0; d < delays.Length; d++)
                {
                    int gap = delays[d] + c * 37;
                    var line = new float[gap];
                    float dull = 0;
                    for (int i = -Rate * 2; i < Length; i++)
                    {
                        int at = (i + Length) % Length, k = at % gap;
                        float back = line[k];
                        dull += (back - dull) * 0.5f;
                        line[k] = room[at * 2 + c] + dull * 0.80f;
                        if (i >= 0) mix[at * 2 + c] += back * 0.115f;
                    }
                }
        }
    }
}
