using System;
using System.IO;
using Hushed;
using Racing.Procedural;

/// <summary>The intro's sound: the game's own music and noises, laid out in time, and a rise to the title made here.</summary>
static class Sound
{
    const int Rate = 44100;
    static float[] mix;

    static float B(float beat) => beat * Intro.Beat;
    static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    static float Ramp(float a, float b, float t) { float k = Clamp01((t - a) / (b - a)); return k * k * (3 - 2 * k); }
    static float Sin(double p) => (float)Math.Sin(p * 2 * Math.PI);
    static float Hz(int note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);

    /// <summary>One sound from `at` on; round: over and over until `till`. loud: by the time on the film's clock.</summary>
    static void Play(Samples s, float at, Func<float, float> loud, float pan = 0.5f, bool round = false, float till = 1e9f, double offset = 0)
    {
        int n = s.data.Length / s.channels, from = (int)(at * Rate), end = mix.Length / 2;
        float v = 0;
        for (int i = Math.Max(0, from); i < end; i++)
        {
            float t = (float)i / Rate;
            if (t >= till) break;
            double p = ((i - from) * (double)s.rate / Rate) + offset * s.rate;
            if (!round && p >= n - 1) break;
            int a = (int)(p % n), b = (a + 1) % n; float k = (float)(p - Math.Floor(p));
            if ((i & 63) == 0 || i == from) v = loud(t);
            for (int c = 0; c < 2; c++)
            {
                int sc = s.channels == 2 ? c : 0;
                float x = s.data[a * s.channels + sc] * (1 - k) + s.data[b * s.channels + sc] * k;
                mix[i * 2 + c] += x * v * (s.channels == 2 ? 1f : (c == 0 ? 1 - pan : pan) * 2);
            }
        }
    }

    static void Put(int i, float l, float r) { if (i >= 0 && i * 2 + 1 < mix.Length) { mix[i * 2] += l; mix[i * 2 + 1] += r; } }

    static void Boom(float at, float loud)
    {
        for (int i = 0; i < Rate * 3; i++)
        {
            float t = (float)i / Rate;
            float v = (float)Math.Tanh(Sin(41 * t + 2.2 * (1 - Math.Exp(-t * 22))) * 2.4) * (float)Math.Exp(-t * 1.9) * loud;
            Put((int)(at * Rate) + i, v, v);
        }
    }

    /// <summary>Strings on one note, two bows a little apart.</summary>
    static void Bow(float at, float seconds, int note, float pan, Func<float, float> loud, float shake)
    {
        float hz = Hz(note); double p = 0, q = 0;
        var f = new Filter(3000, 0.8f);
        for (int i = 0; i < (int)(seconds * Rate); i++)
        {
            float t = (float)i / Rate, k = t / seconds;
            p += hz * (1 + 0.004f * Sin(5.6f * t)) / Rate; q += hz * 1.006 / Rate;
            f.Run((float)(2 * (p - Math.Floor(p)) - 1 + 2 * (q - Math.Floor(q)) - 1));
            float v = f.Low * loud(k) * (1 - shake * k * 0.5f * (1 + Sin(t * (4 + 9 * k))));
            Put((int)(at * Rate) + i, v * (1 - pan), v * pan);
        }
    }

    public static void Make(string to, float length)
    {
        mix = new float[(int)(length * Rate) * 2];
        var clips = new Samples[(int)HushNoise.Count];
        Samples Get(HushNoise n) => clips[(int)n] ??= HushSynth.Make(n);
        var luck = new Random(4);

        float roarRed(float t) => Ramp(B(6) - 0.15f, B(6) + 0.45f, t) * (1 - Ramp(B(6) + 2.5f, B(6) + 3.5f, t));
        float roarBlue(float t) => Ramp(B(16) - 0.15f, B(16) + 0.25f, t) * (1 - Ramp(B(16) + 2.1f, B(16) + 3.1f, t));
        float under(float t) => 1 - 0.55f * Math.Max(roarRed(t), roarBlue(t));
        float close(float t) => Math.Max(Ramp(B(12) - 0.1f, B(12) + 0.1f, t) * (1 - Ramp(B(16) - 0.1f, B(16), t)), Ramp(B(21) - 0.1f, B(21) + 0.1f, t) * (1 - Ramp(B(25) - 0.1f, B(25), t)));
        float over(float t) => 1 - Ramp(B(36), length, t);

        // The station.
        Play(Get(HushNoise.Murmur), 0, t => 0.42f * Ramp(0, 1.2f, t) * under(t) * (1 - 0.6f * close(t)) * (1 - 0.7f * Ramp(B(29), B(32), t)), 0.5f, true);
        Play(Get(HushNoise.Vent), 0, t => 0.14f * over(t), 0.5f, true);
        Play(Get(HushNoise.Chime), 0.25f, t => 0.26f);
        for (float t = 0.1f; t < B(6) - 0.1f; t += 0.13f + 0.1f * (float)luck.NextDouble())
        {
            float v = 0.22f + 0.4f * (float)Math.Pow(luck.NextDouble(), 2);
            Play(Get((HushNoise)((int)HushNoise.Step1 + luck.Next(3))), t, _ => v, 0.2f + 0.6f * (float)luck.NextDouble());
        }

        // The game's three layers, in step with each other from the start.
        Play(Get(HushNoise.Prowl), 0, t => 0.62f * Ramp(0, 1.5f, t) * under(t) * over(t) * (1 - 0.5f * close(t)) * (1 - Ramp(B(32) - 0.1f, B(32), t)), 0.5f, true);
        Play(Get(HushNoise.Nerves), 0, t => 0.55f * Ramp(B(12) - 0.2f, B(14), t) * under(t) * (0.8f + 0.5f * Ramp(B(24), B(32), t)) * (1 - Ramp(B(32) - 0.1f, B(32), t)), 0.5f, true);
        Play(Get(HushNoise.Blades), 0, t => (0.3f + 0.55f * Ramp(B(25), B(32), t)) * Ramp(B(25) - 0.05f, B(25), t) * (1 - Ramp(B(32) - 0.05f, B(32), t)), 0.5f, true);

        // The two trains.
        Play(Get(HushNoise.Roar), B(6) - 0.2f, t => 0.95f * roarRed(t), 0.62f, true, B(6) + 3.6f);
        Play(Get(HushNoise.Whistle), B(6) + 0.05f, t => 0.16f, 0.7f);
        Play(Get(HushNoise.Roar), B(16) - 0.2f, t => 0.95f * roarBlue(t), 0.38f, true, B(16) + 3.2f, 0.7);
        Play(Get(HushNoise.Stare), B(6) + 2.62f, t => 0.34f);
        Play(Get(HushNoise.Stare), B(16) + 2.25f, t => 0.34f);
        Play(Get(HushNoise.Heart), B(12), t => 0.8f * close(t), 0.5f, true, B(16));
        Play(Get(HushNoise.Heart), B(21), t => 0.8f * close(t), 0.5f, true, B(25));
        foreach (float beat in new[] { 12f, 21f }) Play(Get(HushNoise.Cloth), B(beat) + 0.45f, t => 0.35f);

        // The rise: a rush of air and a chord that climbs, then drums that hurry.
        float rise = B(32) - B(23);
        foreach (var (note, pan, high) in new[] { (45, 0.4f, 0.11f), (57, 0.3f, 0.09f), (64, 0.7f, 0.08f), (69, 0.45f, 0.07f), (72, 0.65f, 0.06f), (76, 0.35f, 0.05f) })
            Bow(B(23), rise, note, pan, k => high * (float)Math.Pow(k, 2.2), 0.6f);
        {
            var hiss = new Hiss(31); var f = new Filter(300, 1.4f);
            for (int i = 0; i < (int)(rise * Rate); i++)
            {
                float k = (float)i / Rate / rise;
                if ((i & 31) == 0) f.Tune(300 + 6500 * k * k * k, 1.4f);
                f.Run(hiss.Next());
                float v = f.Band * 0.34f * k * k * k;
                Put((int)(B(23) * Rate) + i, v, v * (0.8f + 0.2f * Sin(k * 7)));
            }
        }
        for (float beat = 25; beat < 31.99f; beat += beat < 28 ? 1f : beat < 30 ? 0.5f : beat < 31 ? 0.25f : 0.125f)
        {
            float loud = 0.18f + 0.55f * (float)Math.Pow((beat - 25) / 7f, 2);
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = (float)i / Rate;
                float v = (float)Math.Tanh(Sin(58 * t + 1.5 * (1 - Math.Exp(-t * 34))) * 2) * (float)Math.Exp(-t * 16) * loud;
                Put((int)(B(beat) * Rate) + i, v, v);
            }
        }
        // Each cut out from the crowd lands on a blow, and the title on the biggest.
        foreach (var (beat, loud) in new[] { (25f, 0.45f), (28f, 0.5f), (29.5f, 0.6f), (31f, 0.7f), (32f, 1.05f) }) Boom(B(beat), loud);
        Play(Get(HushNoise.Clang1), B(32), t => 0.3f, 0.35f);
        Play(Get(HushNoise.Parry), B(32), t => 0.22f, 0.65f);
        Play(Get(HushNoise.LampOut), B(32), t => 0.25f);
        foreach (var (note, pan, high) in new[] { (33, 0.5f, 0.2f), (45, 0.4f, 0.14f), (57, 0.3f, 0.1f), (60, 0.7f, 0.1f), (64, 0.55f, 0.09f), (71, 0.45f, 0.06f) })
            Bow(B(32), length - B(32), note, pan, k => high * Clamp01(k * 80) * (float)Math.Pow(1 - k, 1.6), 0f);
        Play(Get(HushNoise.Roar), B(31) - 0.1f, t => 0.3f * Ramp(B(31) - 0.1f, B(31) + 0.2f, t) * (1 - Ramp(B(33), B(36), t)), 0.5f, true, B(36));

        float peak = 1e-4f;
        for (int i = 0; i < mix.Length; i++) { mix[i] = (float)Math.Tanh(mix[i] * 0.9f); peak = Math.Max(peak, Math.Abs(mix[i])); }
        using var w = new BinaryWriter(File.Create(to));
        w.Write("RIFF".ToCharArray()); w.Write(36 + mix.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(mix.Length * 2);
        for (int i = 0; i < mix.Length; i++) w.Write((short)(mix[i] * 0.93f / peak * 32767));
        Console.WriteLine($"{length:0.0} s of sound");
    }
}
