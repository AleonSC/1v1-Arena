using System;
using Racing.Sim;

namespace Racing.Procedural
{
    /// <summary>
    /// The circuit being built, as one recording that goes with the picture (see Intro): a knock for every slab of road, faster and
    /// faster until it is a flutter, over a hum that rises with it. Then the world, much wider.
    /// </summary>
    public static class IntroSound
    {
        const float Seconds = Intro.Low + 0.4f;
        const int Rate = Synth.Rate;

        public static Samples Make()
        {
            int n = (int)(Seconds * Rate);
            var o = new float[n * 2];
            var dice = new Hiss(3);
            float from = Intro.LayFrom, to = Intro.LayTo, world = Intro.GrowFrom;

            // Added at a time, as loud as that, to one side, and played this much faster.
            void Put(Samples s, float at, float loud, float pan = 0, float pitch = 1)
            {
                float left = loud * (1 - Math.Max(0, pan) * 0.7f), right = loud * (1 + Math.Min(0, pan) * 0.7f);
                int first = (int)(at * Rate), long_ = (int)((s.data.Length / s.channels - 1) / pitch);
                for (int i = 0; i < long_ && first + i < n; i++)
                {
                    float p = i * pitch;
                    int k = (int)p;
                    float f = p - k, a = s.data[k * s.channels] * (1 - f) + s.data[(k + 1) * s.channels] * f, b = s.channels == 1 ? a : s.data[k * 2 + 1] * (1 - f) + s.data[k * 2 + 3] * f;
                    o[(first + i) * 2] += a * left;
                    o[(first + i) * 2 + 1] += b * right;
                }
            }

            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, u = Math.Min(1, Math.Max(0, (t - from) / (to - from)));
                phase += (55f + 110f * u) / Rate;
                float loud = t < from ? 0 : t < from + 0.3f ? (t - from) / 0.3f * 0.10f : t < to ? 0.10f + 0.06f * u : Math.Max(0, 0.16f * (1 - (t - to) / 0.25f));
                float hum = (Synth.Sin(phase) + 0.5f * Synth.Sin(phase * 2.0109f)) * loud;
                o[i * 2] += hum;
                o[i * 2 + 1] += hum;
            }

            Samples tick = Synth.Tick(), into = Synth.PhaseIn(), shimmer = Synth.ShieldUp();
            float[] notes = { 0.75f, 1, 1.5f, 2 }, lower = { 0.5f, 0.75f, 1, 1.5f };
            float Pick(float[] some) => some[Math.Min(3, (int)dice.Range(0, 4))];
            for (float t = from; t < to; t += Math.Max(0.022f + dice.Range(0, 0.03f), 0.17f * (1 - (t - from) / 1.4f))) Put(tick, t, dice.Range(0.16f, 0.26f), dice.Range(-0.8f, 0.8f), Pick(notes));
            Put(into, from, 0.5f);
            Put(Synth.Charge(), to - 0.55f, 0.5f);
            Put(Synth.Pulse(), to, 0.42f);
            Put(shimmer, world, 0.5f, 0, 0.6f);
            Put(into, world + 0.35f, 0.35f, -0.5f, 0.7f);
            Put(into, world + 0.8f, 0.35f, 0.5f, 0.55f);
            Put(shimmer, world + 1.9f, 0.4f, 0, 0.75f);
            Put(into, world + 2.2f, 0.3f, 0, 0.5f);
            Put(Synth.BigBoost(), world + 0.1f, 0.28f, 0, 0.7f);
            for (float t = world; t < Intro.GrowTo + 0.3f; t += dice.Range(0.012f, 0.042f)) Put(tick, t, dice.Range(0.10f, 0.20f), dice.Range(-1, 1), Pick(lower));

            // Never too loud, and gone by the time it is quiet.
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, left = Math.Min(1, Math.Max(0, (Intro.Low - t) / 0.35f));
                for (int c = 0; c < 2; c++) o[i * 2 + c] = Synth.Drive(o[i * 2 + c] * 1.15f) * 0.92f * left;
            }
            return new Samples(o, 2);
        }
    }
}
