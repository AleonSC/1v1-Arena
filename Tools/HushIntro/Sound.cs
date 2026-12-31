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

        const float red = Intro.RedIn, redFace = Intro.RedFace, redWaist = Intro.RedWaist, blue = Intro.BlueIn, blueFace = Intro.BlueFace, blueWaist = Intro.BlueWaist, over = Intro.Over, title = Intro.Title;
        float roarRed(float t) => Ramp(B(red) - 0.15f, B(red) + 0.1f, t) * (1 - Ramp(B(red) + 2.1f, B(red) + 3.1f, t));
        float roarBlue(float t) => Ramp(B(blue) - 0.15f, B(blue) + 0.1f, t) * (1 - Ramp(B(blue) + 1.9f, B(blue) + 2.9f, t));
        float under(float t) => 1 - 0.55f * Math.Max(roarRed(t), roarBlue(t));
        float Between(float from, float till, float t) => Ramp(B(from) - 0.1f, B(from) + 0.1f, t) * (1 - Ramp(B(till) - 0.1f, B(till), t));
        float close(float t) => Math.Max(Between(redFace, blue, t), Between(blueFace, over, t));
        float fade(float t) => 1 - Ramp(B(Intro.Last - 1.5f), length, t);

        // The station.
        Play(Get(HushNoise.Murmur), 0, t => 0.42f * Ramp(0, 1.2f, t) * under(t) * (1 - 0.6f * close(t)) * (1 - 0.7f * Ramp(B(title - 3), B(title), t)), 0.5f, true);
        Play(Get(HushNoise.Vent), 0, t => 0.14f * fade(t), 0.5f, true);
        Play(Get(HushNoise.Chime), 0.25f, t => 0.26f);
        for (float t = 0.1f; t < B(red) - 0.1f; t += 0.13f + 0.1f * (float)luck.NextDouble())
        {
            float v = 0.22f + 0.4f * (float)Math.Pow(luck.NextDouble(), 2);
            Play(Get((HushNoise)((int)HushNoise.Step1 + luck.Next(3))), t, _ => v, 0.2f + 0.6f * (float)luck.NextDouble());
        }

        // The game's three layers, in step with each other from the start.
        Play(Get(HushNoise.Prowl), 0, t => 0.62f * Ramp(0, 1.5f, t) * under(t) * (1 - 0.5f * close(t)) * (1 - Ramp(B(title) - 0.1f, B(title), t)), 0.5f, true);
        Play(Get(HushNoise.Nerves), 0, t => 0.55f * Ramp(B(redFace) - 0.2f, B(redFace + 2), t) * under(t) * (0.8f + 0.5f * Ramp(B(title - 8), B(title), t)) * (1 - Ramp(B(title) - 0.1f, B(title), t)), 0.5f, true);
        Play(Get(HushNoise.Blades), 0, t => (0.3f + 0.55f * Ramp(B(over), B(title), t)) * Ramp(B(over) - 0.05f, B(over), t) * (1 - Ramp(B(title) - 0.05f, B(title), t)), 0.5f, true);

        // The two trains.
        Play(Get(HushNoise.Roar), B(red) - 0.2f, t => 0.95f * roarRed(t), 0.62f, true, B(red) + 3.6f);
        Play(Get(HushNoise.Whistle), B(red) + 0.05f, t => 0.16f, 0.7f);
        Play(Get(HushNoise.Roar), B(blue) - 0.2f, t => 0.95f * roarBlue(t), 0.38f, true, B(blue) + 3.2f, 0.7);
        Play(Get(HushNoise.Stare), B(red) + 2.3f, t => 0.34f);
        Play(Get(HushNoise.Stare), B(blue) + 2.05f, t => 0.34f);
        Play(Get(HushNoise.Heart), B(redFace), t => 0.8f * close(t), 0.5f, true, B(blue));
        Play(Get(HushNoise.Heart), B(blueFace), t => 0.8f * close(t), 0.5f, true, B(over));
        foreach (float beat in new[] { redFace, blueFace }) Play(Get(HushNoise.Cloth), B(beat) + 0.45f, t => 0.35f);
        // Down to the hip: the coat, and the pistol's catch.
        foreach (float beat in new[] { redWaist, blueWaist })
        {
            Play(Get(HushNoise.Cloth), B(beat) + 0.1f, t => 0.6f);
            Play(Get(HushNoise.MagIn), B(beat) + 0.42f, t => 0.34f);
            Play(Get(HushNoise.Dry), B(beat) + 0.85f, t => 0.42f);
        }

        // The rise: a rush of air and a chord that climbs, then drums that hurry.
        float start = over - 2, rise = B(title) - B(start);
        foreach (var (note, pan, high) in new[] { (45, 0.4f, 0.11f), (57, 0.3f, 0.09f), (64, 0.7f, 0.08f), (69, 0.45f, 0.07f), (72, 0.65f, 0.06f), (76, 0.35f, 0.05f) })
            Bow(B(start), rise, note, pan, k => high * (float)Math.Pow(k, 2.2), 0.6f);
        {
            var hiss = new Hiss(31); var f = new Filter(300, 1.4f);
            for (int i = 0; i < (int)(rise * Rate); i++)
            {
                float k = (float)i / Rate / rise;
                if ((i & 31) == 0) f.Tune(300 + 6500 * k * k * k, 1.4f);
                f.Run(hiss.Next());
                float v = f.Band * 0.34f * k * k * k;
                Put((int)(B(start) * Rate) + i, v, v * (0.8f + 0.2f * Sin(k * 7)));
            }
        }
        for (float beat = over; beat < title - 0.01f; beat += beat < over + 3 ? 1f : beat < title - 2 ? 0.5f : beat < title - 1 ? 0.25f : 0.125f)
        {
            float loud = 0.18f + 0.55f * (float)Math.Pow((beat - over) / (title - over), 2);
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = (float)i / Rate;
                float v = (float)Math.Tanh(Sin(58 * t + 1.5 * (1 - Math.Exp(-t * 34))) * 2) * (float)Math.Exp(-t * 16) * loud;
                Put((int)(B(beat) * Rate) + i, v, v);
            }
        }
        // Each cut out from the crowd lands on a blow, and the title on the biggest.
        foreach (var (beat, loud) in new[] { (over, 0.45f), (Intro.Zoom1, 0.5f), (Intro.Zoom2, 0.6f), (Intro.Zoom3, 0.7f), (title, 1.05f) }) Boom(B(beat), loud);
        Play(Get(HushNoise.Clang1), B(title), t => 0.3f, 0.35f);
        Play(Get(HushNoise.Parry), B(title), t => 0.22f, 0.65f);
        Play(Get(HushNoise.LampOut), B(title), t => 0.25f);
        foreach (var (note, pan, high) in new[] { (33, 0.5f, 0.2f), (45, 0.4f, 0.14f), (57, 0.3f, 0.1f), (60, 0.7f, 0.1f), (64, 0.55f, 0.09f), (71, 0.45f, 0.06f) })
            Bow(B(title), length - B(title), note, pan, k => high * Clamp01(k * 80) * (float)Math.Pow(1 - k, 1.6), 0f);
        Play(Get(HushNoise.Roar), B(title - 1) - 0.1f, t => 0.3f * Ramp(B(title - 1) - 0.1f, B(title - 1) + 0.2f, t) * (1 - Ramp(B(title + 1), B(title + 4), t)), 0.5f, true, B(title + 4));

        float peak = 1e-4f;
        for (int i = 0; i < mix.Length; i++) { mix[i] = (float)Math.Tanh(mix[i] * 0.9f); peak = Math.Max(peak, Math.Abs(mix[i])); }
        using var w = new BinaryWriter(File.Create(to));
        w.Write("RIFF".ToCharArray()); w.Write(36 + mix.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(mix.Length * 2);
        for (int i = 0; i < mix.Length; i++) w.Write((short)(mix[i] * 0.93f / peak * 32767));
        Console.WriteLine($"{length:0.0} s of sound");
    }
}
