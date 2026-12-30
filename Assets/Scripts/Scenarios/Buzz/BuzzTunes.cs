using System;
using Racing.Procedural;
using Robbery;

namespace Buzz
{
    /// <summary>The music of the maps other than the house, and what can be heard there. Each piece comes in three layers of the same length.</summary>
    public static partial class BuzzSynth
    {
        /// <summary>A piece: how long a sixteenth is, in samples, its chords, one for each bar of sixteen, and its melodies, sixteen numbers a bar (0: let it ring).</summary>
        sealed class Piece
        {
            public int Step; public int[] Song; public int[][] Tune; public int[][] Chords; public int[] Way;
            /// <summary>How late every second eighth is, as part of a sixteenth.</summary>
            public float Swing;
            public int Bars => Song.Length;
            public float[] Room() => new float[Step * 16 * Bars];
            public int At(int bar, int step) => (int)((bar * 16 + step + (step % 4 == 2 ? Swing : 0f)) * Step);
            public int[] Chord(int bar) => Chords[Way[bar % Way.Length]];
        }

        // Sunny and unhurried: a whistle over a small guitar
        static readonly Piece garden = new Piece
        {
            Step = 4600, Swing = 0.5f,
            Chords = new[] { new[] { 43, 67, 71, 74 }, new[] { 48, 67, 72, 76 }, new[] { 50, 66, 69, 74 }, new[] { 52, 67, 71, 76 }, new[] { 45, 69, 72, 76 } },
            Way = new[] { 0, 0, 1, 0, 3, 4, 2, 2, 0, 0, 1, 0, 1, 2, 0, 0, 3, 3, 1, 1, 4, 4, 2, 2, 0, 3, 1, 2, 1, 2, 0, 0 },
            Tune = new[]
            {
                new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, new[] { 83, 0, 86, 0, 91, 0, 0, 0, 90, 0, 88, 0, 86, 0, 0, 0 }, new[] { 83, 0, 86, 0, 88, 0, 86, 0, 83, 0, 0, 0, 0, 0, 0, 0 },
                new[] { 84, 0, 88, 0, 91, 0, 0, 0, 88, 0, 84, 0, 88, 0, 0, 0 }, new[] { 86, 0, 0, 0, 83, 0, 79, 0, 81, 0, 83, 0, 0, 0, 0, 0 }, new[] { 88, 0, 86, 0, 83, 0, 0, 0, 79, 0, 83, 0, 86, 0, 0, 0 },
                new[] { 84, 0, 83, 0, 81, 0, 0, 0, 84, 0, 88, 0, 0, 0, 0, 0 }, new[] { 86, 0, 84, 0, 81, 0, 78, 0, 81, 0, 84, 0, 86, 0, 0, 0 }, new[] { 86, 0, 0, 0, 0, 0, 0, 0, 0, 0, 81, 0, 82, 0, 83, 0 },
                new[] { 79, 0, 0, 0, 0, 0, 86, 0, 91, 0, 0, 0, 0, 0, 0, 0 }, new[] { 91, 0, 88, 0, 83, 0, 88, 0, 91, 0, 0, 0, 93, 0, 0, 0 }, new[] { 91, 0, 88, 0, 84, 0, 88, 0, 91, 0, 88, 0, 84, 0, 0, 0 },
            },
            Song = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 1, 2, 3, 4, 3, 7, 9, 0, 10, 5, 11, 3, 6, 6, 7, 8, 1, 5, 3, 7, 11, 7, 9, 0 },
        };
        // After closing: square waves, and a bass that never sits down
        static readonly Piece arcade = new Piece
        {
            Step = 5150,
            Chords = new[] { new[] { 33, 57, 60, 64 }, new[] { 29, 57, 60, 65 }, new[] { 36, 55, 60, 64 }, new[] { 31, 55, 59, 62 }, new[] { 38, 57, 62, 65 }, new[] { 40, 56, 59, 64 } },
            Way = new[] { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 4, 1, 5, 5, 4, 0, 1, 2, 4, 0, 5, 5, 0, 1, 2, 3, 4, 1, 5, 5 },
            Tune = new[]
            {
                new[] { 69, 0, 72, 76, 0, 72, 69, 0, 76, 0, 74, 72, 0, 74, 0, 0 }, new[] { 69, 0, 72, 77, 0, 72, 69, 0, 77, 0, 76, 72, 0, 74, 0, 0 }, new[] { 67, 0, 72, 76, 0, 72, 67, 0, 79, 0, 76, 74, 0, 72, 0, 0 },
                new[] { 67, 0, 71, 74, 0, 71, 67, 0, 79, 0, 77, 76, 0, 74, 0, 0 }, new[] { 81, 0, 0, 77, 0, 0, 74, 0, 77, 0, 0, 81, 0, 0, 84, 0 }, new[] { 83, 0, 0, 80, 0, 0, 76, 0, 80, 0, 83, 0, 88, 0, 0, 0 },
                new[] { 88, 0, 0, 0, 86, 84, 83, 0, 80, 0, 83, 0, 76, 0, 0, 0 }, new[] { 81, 84, 88, 84, 81, 84, 88, 84, 81, 84, 88, 84, 86, 0, 84, 0 }, new[] { 81, 0, 84, 0, 88, 0, 0, 0, 86, 0, 84, 0, 81, 0, 0, 0 },
            },
            Song = new[] { 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 4, 1, 5, 6, 4, 8, 4, 2, 4, 8, 5, 6, 7, 1, 2, 3, 4, 1, 5, 6 },
        };
        // Twelve bars, twice and a bit, on a guitar with too much spring in it
        static readonly Piece garage = new Piece
        {
            Step = 3900, Swing = 0.62f,
            Chords = new[] { new[] { 40, 56, 59, 62 }, new[] { 45, 57, 61, 67 }, new[] { 47, 57, 63, 66 } },
            Way = new[] { 0, 0, 0, 0, 1, 1, 0, 0, 2, 1, 0, 2, 0, 1, 0, 0, 1, 1, 0, 0, 2, 1, 0, 2, 0, 0, 0, 0, 1, 1, 0, 0, 2, 1, 0, 2 },
            Tune = new[]
            {
                new[] { 64, 0, 0, 0, 67, 0, 68, 0, 71, 0, 0, 0, 73, 0, 71, 0 }, new[] { 74, 0, 0, 0, 73, 0, 71, 0, 68, 0, 67, 0, 64, 0, 0, 0 }, new[] { 69, 0, 0, 0, 72, 0, 73, 0, 76, 0, 0, 0, 78, 0, 76, 0 },
                new[] { 79, 0, 0, 0, 78, 0, 76, 0, 73, 0, 72, 0, 69, 0, 0, 0 }, new[] { 71, 0, 75, 0, 78, 0, 81, 0, 0, 0, 78, 0, 75, 0, 0, 0 }, new[] { 69, 0, 73, 0, 76, 0, 79, 0, 0, 0, 76, 0, 73, 0, 0, 0 },
                new[] { 64, 0, 0, 0, 0, 0, 62, 0, 64, 0, 0, 0, 0, 0, 0, 0 }, new[] { 76, 0, 76, 0, 0, 0, 74, 0, 76, 0, 0, 0, 71, 0, 0, 0 }, new[] { 59, 0, 61, 0, 63, 0, 66, 0, 69, 0, 71, 0, 75, 0, 0, 0 },
            },
            Song = new[] { 0, 1, 0, 1, 2, 3, 0, 1, 4, 5, 6, 8, 7, 5, 7, 1, 2, 3, 7, 6, 4, 5, 6, 8, 0, 7, 0, 7, 2, 3, 7, 1, 4, 5, 6, 8 },
        };

        /// <summary>Goes through a melody: where, which note, and how many sixteenths until the next.</summary>
        static void Each(Piece x, Action<int, int, float, int> play)
        {
            for (int b = 0; b < x.Bars; b++)
            {
                var bar = x.Tune[x.Song[b]];
                for (int i = 0; i < 16; i++)
                {
                    if (bar[i] == 0) continue;
                    int k = i + 1;
                    while (k < 16 && bar[k] == 0) k++;
                    play(x.At(b, i), bar[i], (k - i) * x.Step / (float)Rate, i);
                }
            }
        }

        static float Square(float p, float wide) => (p - (float)Math.Floor(p) < wide ? 1f : -1f);

        static float Pluck(float hz, float t, float bright) => Sin(hz * t) * Exp(-t * 4.2f) + 0.5f * Sin(hz * 2.002f * t) * Exp(-t * 6f * bright) + 0.3f * Sin(hz * 3.005f * t) * Exp(-t * 9f * bright) + 0.16f * Sin(hz * 5.01f * t) * Exp(-t * 16f * bright);

        static Samples Whistle()
        {
            var o = garden.Room(); var hiss = new Hiss(301);
            Each(garden, (at, note, sec, i) =>
            {
                float hz = HeistSynth.Hz(note), p = 0, len = Math.Min(sec, 0.9f) + 0.05f; var air = new Filter(hz, 8f);
                Put(o, at, len, t => { float f = hz * (1 - 0.05f * Exp(-t * 40) + 0.006f * Clamp01(t * 3 - 0.4f) * Sin(5.6f * t)); p += f / Rate; air.Run(hiss.Next()); return (Sin(p) + 0.08f * Sin(p * 2) + air.Band * 0.10f) * Clamp01(t * 45) * Clamp01((len - t) * 16) * 0.6f; });
                Put(o, at, 0.6f, t => Pluck(hz * 0.5f, t, 1.4f) * 0.20f * Clamp01(t * 700)); // and something small and wooden with it
            });
            return Done(o, 0.62f);
        }

        static Samples Strum()
        {
            var o = garden.Room();
            for (int b = 0; b < garden.Bars; b++)
            {
                var c = garden.Chord(b);
                foreach (int e in new[] { 0, 4, 6, 10, 12, 14 })
                {
                    bool down = e % 4 == 0;
                    for (int k = 1; k < 4; k++) { float hz = HeistSynth.Hz(c[down ? k : 4 - k]), loud = e == 0 ? 0.42f : down ? 0.34f : 0.24f; Put(o, garden.At(b, e) + (k - 1) * 330, 0.42f, t => Pluck(hz, t, 1f) * loud * Clamp01(t * 600) * Clamp01((0.42f - t) * 9)); }
                }
                foreach (int e in new[] { 0, 8 }) { float hz = HeistSynth.Hz(e == 0 ? c[0] : c[0] - 5 < 38 ? c[0] + 7 : c[0] - 5); Put(o, garden.At(b, e), 0.6f, t => (Sin(hz * t) + 0.35f * Sin(hz * 2 * t) * Exp(-t * 6)) * Exp(-t * 4.5f) * Clamp01(t * 250) * 0.8f); }
            }
            return Done(o, 0.74f);
        }

        static Samples Shaker()
        {
            var o = garden.Room(); var hiss = new Hiss(303);
            for (int b = 0; b < garden.Bars; b++)
                for (int e = 0; e < 16; e += 2)
                {
                    int at = garden.At(b, e); var high = new Filter(6800, 1.2f); float loud = e % 8 == 4 ? 0.36f : e % 4 == 0 ? 0.2f : 0.26f;
                    Put(o, at, 0.12f, t => { high.Run(hiss.Next()); return high.Band * loud * Clamp01(t * 60) * Exp(-t * 30); });
                    if (e == 0 || e == 8 || e == 10) { float p = 0; Put(o, at, 0.25f, t => { p += (58 + 90 * Exp(-t * 40)) / Rate; return Sin(p) * Exp(-t * 14) * 0.9f; }); }
                    if (e == 4 || e == 12) { var f = new Filter(1500, 1.6f); Put(o, at, 0.16f, t => { f.Run(hiss.Next()); float k = t % 0.012f; return f.Band * (t < 0.03f ? Exp(-k * 220) : Exp(-(t - 0.024f) * 34)) * 0.8f; }); }
                    if (b % 8 == 7 && e >= 8) Put(o, at, 0.2f, t => Sin((900 - e * 26) * t) * Exp(-t * 26) * 0.4f); // on a flower pot
                }
            return Done(o, 0.78f);
        }

        static Samples Chip()
        {
            var o = arcade.Room();
            Each(arcade, (at, note, sec, i) =>
            {
                float hz = HeistSynth.Hz(note), len = Math.Min(sec, 0.5f);
                for (int echo = 0; echo < 3; echo++) { float loud = 0.36f / (1 + echo * 1.8f); float wide = echo == 0 ? 0.25f : 0.5f; Put(o, at + echo * arcade.Step * 3, len + 0.06f, t => Square(hz * (1 + 0.004f * Sin(6.5f * t) * Clamp01(t * 4 - 0.5f)) * t, wide) * loud * Clamp01(t * 400) * (0.45f + 0.55f * Exp(-t * 9)) * Clamp01((len + 0.06f - t) * 30)); }
            });
            for (int b = 0; b < arcade.Bars; b++) // and a chord that runs up and down
                for (int e = 0; e < 16; e++) { var c = arcade.Chord(b); float hz = HeistSynth.Hz(c[1 + (e % 4 == 3 ? 1 : e % 4)] + (e % 8 > 3 ? 24 : 12)); Put(o, arcade.At(b, e), 0.1f, t => Square(hz * t, 0.125f) * 0.10f * Exp(-t * 22)); }
            return Done(o, 0.5f);
        }

        static Samples Synths()
        {
            var o = arcade.Room();
            for (int b = 0; b < arcade.Bars; b++)
            {
                var c = arcade.Chord(b); float bar = arcade.Step * 16f / Rate;
                for (int e = 0; e < 16; e++)
                {
                    if (e % 4 == 0) continue; // where the drum is
                    float hz = HeistSynth.Hz(c[0] + (e % 4 == 2 ? 12 : 0)); var low = new Filter(400, 2.2f);
                    Put(o, arcade.At(b, e), 0.13f, t => { low.Tune(180 + 1700 * Exp(-t * 26), 2.2f); low.Run(HeistSynth.Saw(hz * t) + HeistSynth.Saw(hz * 1.006f * t + 0.4f) * 0.7f); return low.Low * 0.8f * Clamp01(t * 500) * Clamp01((0.13f - t) * 40); });
                }
                for (int k = 1; k < 4; k++)
                {
                    float hz = HeistSynth.Hz(c[k]); var low = new Filter(900, 0.8f);
                    Put(o, arcade.At(b, 0), bar + 0.1f, t => { low.Tune(700 + 500 * Sin(t / bar * 0.5f), 0.8f); low.Run(HeistSynth.Saw(hz * 0.996f * t) + HeistSynth.Saw(hz * 1.005f * t + 0.3f)); float pump = Clamp01(t * Rate % (arcade.Step * 4) / (arcade.Step * 3f)); return low.Low * 0.14f * (0.25f + 0.75f * pump) * Clamp01(t * 20) * Clamp01((bar + 0.1f - t) * 10); });
                }
            }
            return Done(o, 0.72f);
        }

        static Samples Beat()
        {
            var o = arcade.Room(); var hiss = new Hiss(305);
            for (int b = 0; b < arcade.Bars; b++)
                for (int e = 0; e < 16; e++)
                {
                    int at = arcade.At(b, e);
                    if (e % 4 == 0) { float p = 0; Put(o, at, 0.32f, t => { p += (46 + 210 * Exp(-t * 48)) / Rate; return Drive(Sin(p) * 1.9f) * Exp(-t * 10) * 1.1f; }); }
                    if (e == 4 || e == 12 || b % 8 == 7 && e > 12) { var f = new Filter(1800, 0.9f); Put(o, at, 0.26f, t => { f.Run(hiss.Next()); return (f.Band * 1.1f * Exp(-t * 15) + Sin((190 + 120 * Exp(-t * 60)) * t) * 0.5f * Exp(-t * 26)) * 0.8f; }); }
                    if (e % 4 == 2 || e % 2 == 1 && b % 2 == 1) { var f = new Filter(9000, 1f); float loud = e % 4 == 2 ? 0.5f : 0.22f; Put(o, at, 0.12f, t => { f.Run(hiss.Next()); return f.Band * loud * Exp(-t * (e % 4 == 2 ? 24 : 60)); }); }
                    if (b % 4 == 3 && (e == 11 || e == 14)) { float p = 0; Put(o, at, 0.2f, t => { p += (260 * Exp(-t * 9) + 90) / Rate; return Sin(p) * Exp(-t * 13) * 0.6f; }); }
                }
            return Done(o, 0.82f);
        }

        static Samples Twang()
        {
            var o = garage.Room();
            Each(garage, (at, note, sec, i) =>
            {
                float hz = HeistSynth.Hz(note), len = Math.Min(sec + 0.25f, 1.1f), p = 0; var low = new Filter(2600, 1.1f);
                for (int echo = 0; echo < 2; echo++)
                {
                    float loud = echo == 0 ? 0.8f : 0.3f; p = 0; float q = 0; var f = new Filter(2600, 1.1f);
                    Put(o, at + echo * 5200, len, t =>
                    {
                        q += hz * (1 + 0.012f * Exp(-t * 14) + 0.004f * Sin(5.5f * t)) / Rate; f.Tune(1100 + 2900 * Exp(-t * 7), 1.1f);
                        f.Run(Drive((HeistSynth.Saw(q) + 0.6f * Square(q, 0.18f)) * 1.3f)); return f.Low * loud * Exp(-t * 2.8f) * Clamp01(t * 700) * (1 + 0.35f * Sin(7.4f * t)) * Clamp01((len - t) * 12) * 0.5f;
                    });
                }
            });
            return Done(o, 0.6f);
        }

        static Samples Walk()
        {
            var o = garage.Room(); int[] steps = { 0, 4, 7, 9, 10, 9, 7, 4 };
            for (int b = 0; b < garage.Bars; b++)
            {
                var c = garage.Chord(b);
                for (int q = 0; q < 4; q++)
                {
                    int n = c[0] - 12 + steps[(b % 2) * 4 + q]; float hz = HeistSynth.Hz(n < 33 ? n + 12 : n); var low = new Filter(500, 0.9f);
                    Put(o, garage.At(b, q * 4), 0.36f, t => { low.Run(HeistSynth.Saw(hz * t) * 0.5f + Sin(hz * t) * 1.2f); return (low.Low + Sin(1900 * t) * Exp(-t * 160) * 0.3f) * Exp(-t * 4f) * Clamp01(t * 400) * Clamp01((0.36f - t) * 20); });
                    for (int k = 1; k < 4; k++) { float up = HeistSynth.Hz(c[k]); var f = new Filter(2000, 0.9f); Put(o, garage.At(b, q * 4 + 2) + k * 60, 0.10f, t => { f.Run(HeistSynth.Saw(up * t)); return f.Low * 0.34f * Clamp01(t * 500) * Clamp01((0.10f - t) * 40); }); }
                }
            }
            return Done(o, 0.76f);
        }

        static Samples Kit()
        {
            var o = garage.Room(); var hiss = new Hiss(307);
            for (int b = 0; b < garage.Bars; b++)
                for (int e = 0; e < 16; e += 2)
                {
                    int at = garage.At(b, e);
                    if (e == 0 || e == 8 || e == 6 && b % 2 == 1) { float p = 0; Put(o, at, 0.26f, t => { p += (55 + 110 * Exp(-t * 44)) / Rate; return Drive(Sin(p) * 1.6f) * Exp(-t * 13); }); }
                    if (e == 4 || e == 12 || b % 12 == 11 && e >= 8) { var f = new Filter(2300, 0.8f); Put(o, at, 0.2f, t => { f.Run(hiss.Next()); return f.Band * Exp(-t * 19) * 0.9f + Sin(205 * t) * Exp(-t * 28) * 0.5f; }); }
                    if (e % 4 == 0 || e % 8 == 6) { var f = new Filter(7600, 1.4f); Put(o, at, 0.3f, t => { f.Run(hiss.Next()); return (f.Band * 0.3f + (Sin(3710 * t) + Sin(5230 * t)) * 0.05f) * Exp(-t * 9); }); }
                }
            return Done(o, 0.78f);
        }

        /// <summary>What can be heard in only one of them. Null: it isn't one of these.</summary>
        static Samples There(BuzzNoise noise, Hiss hiss)
        {
            Filter a, b; float p = 0;
            switch (noise)
            {
                case BuzzNoise.Whistle: return Whistle();
                case BuzzNoise.Strum: return Strum();
                case BuzzNoise.Shaker: return Shaker();
                case BuzzNoise.Chip: return Chip();
                case BuzzNoise.Synths: return Synths();
                case BuzzNoise.Beat: return Beat();
                case BuzzNoise.Twang: return Twang();
                case BuzzNoise.Walk: return Walk();
                case BuzzNoise.Kit: return Kit();

                // ---- The garden
                case BuzzNoise.Mower: // a small electric one, and its blades
                    a = new Filter(700, 1.4f); b = new Filter(3100, 1f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(); a.Run(HeistSynth.Saw(88 * t) + HeistSynth.Saw(132.5f * t) * 0.5f + w * 0.3f); b.Run(w); return a.Low * 0.8f + b.Band * (0.35f + 0.25f * Sin(22 * t)); });
                case BuzzNoise.Spray: // tss, tss, tss, and round again
                    a = new Filter(5200, 0.8f); b = new Filter(1300, 1f);
                    return HeistSynth.Round(1.6f, 0.6f, t => { float w = hiss.Next(), k = t % 0.2f; a.Run(w); b.Run(w); return a.Band * (0.35f + Exp(-k * 18)) + b.Band * 0.3f * Exp(-k * 40); });
                case BuzzNoise.Bee:
                    a = new Filter(900, 1.6f);
                    return HeistSynth.Round(2f, 0.6f, t => { float f = 196 * t + 1.6f * Sin(1.5f * t) + 0.35f * Sin(7 * t); a.Run(HeistSynth.Saw(f) + 0.6f * HeistSynth.Saw(f * 2.0f)); return a.Band * (0.75f + 0.25f * Sin(4 * t)); });
                case BuzzNoise.Birds: // three of them, none listening to the others
                    return HeistSynth.Round(9f, 0.5f, t =>
                    {
                        float v = 0;
                        for (int i = 0; i < 9; i++)
                        {
                            float k = t - (0.4f + i * 0.93f + 0.3f * Hash(i * 7)), hz = 2600 + 1500 * Hash(i * 13 + 1); int kind = (int)(Hash(i * 31 + 5) * 2.99f);
                            if (k < 0 || k > 0.8f) continue;
                            float q = kind == 0 ? k % 0.11f : kind == 1 ? k % 0.2f : k, len = kind == 0 ? 0.07f : kind == 1 ? 0.13f : 0.5f;
                            if (q < len) v += Sin(hz * k + (kind == 2 ? 14 * Sin(3f * k) : 60 * q * q * (kind == 0 ? 90 : -40))) * (float)Math.Sin(Math.PI * q / len) * Clamp01((0.8f - k) * 5) * (0.3f + 0.5f * Hash(i * 3 + 2));
                        }
                        return v;
                    });
                case BuzzNoise.Water:
                    a = new Filter(1500, 1f);
                    return HeistSynth.Round(4f, 0.6f, t =>
                    {
                        a.Run(hiss.Next()); float v = a.Band * 0.12f;
                        for (int i = 0; i < 26; i++) { float k = t - 3.8f * Hash(i * 17 + 3), hz = 420 + 900 * Hash(i * 5 + 1); if (k > 0 && k < 0.12f) v += Sin((hz + 2600 * k) * k) * Exp(-k * 34) * (0.3f + 0.5f * Hash(i)); }
                        return v;
                    });
                case BuzzNoise.Sizzle:
                    a = new Filter(6400, 0.9f); b = new Filter(2600, 1.2f);
                    return HeistSynth.Round(3f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w * (Hash((int)(t * 400)) > 0.86f ? 1f : 0.1f)); return a.Band * (0.45f + 0.2f * Hash((int)(t * 60))) + b.Band * 0.9f; });
                case BuzzNoise.Creak: // a rope that has held for years
                    a = new Filter(620, 5f);
                    return HeistSynth.One(0.9f, 0.6f, t => { p += (34 + 40 * (float)Math.Sin(Math.PI * t / 0.9f)) / Rate; a.Tune(540 + 260 * t, 5f); a.Run(HeistSynth.Saw(p)); return a.Band * Clamp01(t * 9) * Clamp01((0.9f - t) * 6); });
                case BuzzNoise.Croak:
                    a = new Filter(620, 3f); b = new Filter(1500, 3f);
                    return HeistSynth.One(0.55f, 0.85f, t => { float k = t < 0.2f ? t : t - 0.24f, len = t < 0.2f ? 0.2f : 0.3f; float beat = (float)Math.Pow(0.5 + 0.5 * Math.Sin(2 * Math.PI * (t < 0.2f ? 52 : 40) * t), 4); float v = HeistSynth.Saw(150 * t) * beat; a.Run(v); b.Run(v); return k < 0 ? 0 : (a.Band * 1.3f + b.Band * 0.6f) * (float)Math.Sin(Math.PI * Clamp01(k / len)); });
                case BuzzNoise.Slurp: // out, and back with something on it
                    a = new Filter(900, 4f);
                    return HeistSynth.One(0.42f, 0.95f, t => { a.Tune(500 + 5200 * t, 4f); a.Run(hiss.Next()); return a.Band * Clamp01(t * 40) * Exp(-t * 6) * 0.8f + (t < 0.05f ? Sin(180 * t) * Exp(-t * 50) * 1.4f : 0) + (t > 0.33f ? Sin(240 * t) * Exp(-(t - 0.33f) * 60) : 0); });

                // ---- The arcade
                case BuzzNoise.Cabinets: // left on: whoever walks by should want to play
                    return HeistSynth.Round(4.8f, 0.4f, t =>
                    {
                        int n = (int)(t / 0.15f); int[] notes = { 60, 67, 72, 76, 72, 79, 84, 0, 58, 65, 70, 74, 0, 77, 82, 0 }; int note = notes[n % 16]; float k = t % 0.15f, v = note == 0 ? 0 : Square(HeistSynth.Hz(note + (n / 16 == 1 ? 5 : 0)) * t, 0.25f) * Exp(-k * 12) * 0.5f;
                        float j = t % 2.4f; if (j < 0.5f) v += Square((1400 - 2300 * j) * j, 0.5f) * 0.3f * Exp(-j * 5); return v;
                    });
                case BuzzNoise.Neon:
                    a = new Filter(2400, 1.2f);
                    return HeistSynth.Round(2f, 0.4f, t => { a.Run(HeistSynth.Saw(120 * t) + (Hash((int)(t * 30)) > 0.93f ? hiss.Next() * 1.5f : 0)); return a.Band * 0.6f + Sin(120 * t) * 0.5f + Sin(60 * t) * 0.25f; });
                case BuzzNoise.Roll: // a wooden ball on a wooden lane
                    a = new Filter(260, 1.6f); b = new Filter(1100, 1.4f);
                    return HeistSynth.Round(2f, 0.7f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * (1 + 0.5f * Sin(7 * t)) + b.Band * 0.25f * (0.6f + 0.4f * Sin(14 * t)); });
                case BuzzNoise.Bumper: // pinball: ding, and up goes the score
                    return HeistSynth.One(0.7f, 0.7f, t => { float v = (Sin(1318 * t) + 0.6f * Sin(2637 * t) * Exp(-t * 6) + 0.3f * Sin(3951 * t) * Exp(-t * 14)) * Exp(-t * 7) + Sin(130 * t) * Exp(-t * 45); float k = t - 0.12f; if (k > 0) v += (Sin(1760 * k) + 0.5f * Sin(3520 * k)) * Exp(-k * 8) * 0.7f; return v; });
                case BuzzNoise.Whack: // up it pops, and down again
                    a = new Filter(700, 1.4f);
                    return HeistSynth.One(0.5f, 0.8f, t => { a.Run(hiss.Next()); p += (240 + 900 * Clamp01(t * 9)) / Rate; return Sin(p) * Exp(-t * 16) * 0.8f + a.Band * Exp(-t * 34); });
                case BuzzNoise.Coins:
                    return HeistSynth.One(1.1f, 0.6f, t => { float v = 0; for (int i = 0; i < 9; i++) { float k = t - i * 0.085f - 0.02f * Hash(i * 3), hz = 2700 + 1500 * Hash(i * 11); if (k > 0) v += (Sin(hz * k) + 0.6f * Sin(hz * 1.53f * k)) * Exp(-k * 28) * 0.45f; } return v; });
                case BuzzNoise.Claw: // the winch, and the tune it plays when somebody is about to lose their money
                    a = new Filter(1300, 1.2f);
                    return HeistSynth.One(0.75f, 0.7f, t => { a.Run(HeistSynth.Saw((90 + 60 * t) * t)); int n = (int)(t / 0.12f); int[] notes = { 72, 76, 79, 84, 79, 84, 88 }; return a.Low * 0.5f + Square(HeistSynth.Hz(notes[Math.Min(n, 6)]) * t, 0.5f) * 0.3f * Exp(-(t % 0.12f) * 10); });
                case BuzzNoise.Clamp:
                    a = new Filter(2300, 2f);
                    return HeistSynth.One(0.6f, 0.95f, t => { a.Run(hiss.Next()); return (Sin(520 * t) + 0.8f * Sin(1373 * t) + 0.6f * Sin(2210 * t)) * Exp(-t * 14) * 0.6f + a.Band * Exp(-t * 50) * 1.5f + Sin(110 * t) * Exp(-t * 24); });
                case BuzzNoise.Air: // the table that blows
                    a = new Filter(3000, 0.7f); b = new Filter(500, 1f);
                    return HeistSynth.Round(2f, 0.5f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return a.Band * 0.6f + b.Band * 0.5f + Sin(118 * t) * 0.12f; });

                // ---- The garage
                case BuzzNoise.Saw: // it sings, and now and then it bites
                    a = new Filter(4200, 2.4f); b = new Filter(1200, 1f);
                    return HeistSynth.Round(3f, 0.6f, t => { float w = hiss.Next(), bite = Clamp01(Sin(t / 3f) * 3); a.Run(w); b.Run(w); return a.Band * (0.3f + 0.6f * bite) + (Sin(1240 * t) + 0.6f * Sin(2480 * t)) * (0.2f - 0.08f * bite) + HeistSynth.Saw(105 * t) * 0.16f + b.Band * bite * 0.5f; });
                case BuzzNoise.Grind:
                    a = new Filter(5400, 1.4f); b = new Filter(800, 1.2f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w + HeistSynth.Saw(150 * t)); return a.Band * (0.7f + 0.3f * Sin(50 * t)) + b.Band * 0.5f; });
                case BuzzNoise.Engine: // eight cylinders, not in a hurry
                    a = new Filter(240, 1.4f); b = new Filter(1200, 1f);
                    return HeistSynth.Round(1.6f, 0.75f, t =>
                    {
                        float k = t % 0.05f, w = hiss.Next(), hit = Exp(-k * 70) * (0.75f + 0.25f * Hash((int)(t / 0.05f) % 8)); a.Run((w * 0.6f + 1f) * hit * 1.6f); b.Run(w); return a.Low * 1.2f + b.Band * 0.14f * (0.6f + 0.4f * Sin(20 * t)) + Sin(40 * t) * 0.35f;
                    });
                case BuzzNoise.Whir: // the fan behind the radiator
                    a = new Filter(620, 0.9f); b = new Filter(2200, 0.8f);
                    return HeistSynth.Round(2f, 0.6f, t => { float w = hiss.Next(); a.Run(w); b.Run(w); return (a.Band + b.Band * 0.5f) * (0.7f + 0.5f * Sin(9 * t)) + Sin(135 * t) * 0.14f; });
                case BuzzNoise.Door: // a motor, a chain and ninety kilos of door
                    a = new Filter(480, 1.6f); b = new Filter(2600, 2f);
                    return HeistSynth.Round(2.4f, 0.6f, t => { float w = hiss.Next(), k = t % 0.15f; a.Run(HeistSynth.Saw(58 * t) + w * 0.4f); b.Run(w); return a.Band + b.Band * Exp(-k * 60) * 0.8f; });
                case BuzzNoise.Ratchet:
                    a = new Filter(3200, 3f);
                    return HeistSynth.One(0.6f, 0.75f, t => { float k = t % (0.075f - 0.05f * t); a.Run(hiss.Next() * Exp(-k * 220)); return a.Band * 2f + Sin(1900 * k) * Exp(-k * 160) * 0.4f; });
                case BuzzNoise.Boing: // the glove, and its spring
                    a = new Filter(420, 1f);
                    return HeistSynth.One(0.9f, 0.95f, t => { a.Run(hiss.Next()); p += (150 + 70 * Sin(11f * t) * Exp(-t * 3)) / Rate; return Sin(84 * t) * Exp(-t * 18) * 1.3f + a.Band * Exp(-t * 26) * 1.4f + (Sin(p) + 0.5f * Sin(p * 2.7f)) * Exp(-t * 4.5f) * 0.45f; });
                case BuzzNoise.Hammer:
                    a = new Filter(2800, 2f);
                    return HeistSynth.One(0.7f, 0.8f, t => { a.Run(hiss.Next()); return Sin(96 * t) * Exp(-t * 22) + (Sin(1130 * t) + 0.7f * Sin(2870 * t) + 0.5f * Sin(4410 * t)) * Exp(-t * 11) * 0.35f + a.Band * Exp(-t * 60); });
            }
            return null;
        }
    }
}
