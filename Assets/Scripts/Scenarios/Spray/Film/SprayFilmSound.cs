using System;
using System.Linq;

namespace SprayFilming
{
    /// <summary>
    /// What Spray Rush's intro sounds like, made from nothing: drum and bass at 174, in F minor, and the cans. Beats are those of SprayFilm.cs.
    /// No scene objects: it can be made away from the main thread.
    /// </summary>
    public sealed class SprayFilmSound
    {
        public const int Rate = 44100;
        /// <summary>Left and right, turn about. The two are played together, and each can be turned down.</summary>
        public readonly float[] Music = new float[Length * 2], Sounds = new float[Length * 2];

        const float Tau = MathF.PI * 2f;
        static readonly int Length = (int)(SprayFilm.Seconds * Rate);
        readonly Random luck = new Random(8);
        /// <summary>Drums, what ducks under them, and what is heard of the two. Then what of the music rings in the room, and what of the rest.</summary>
        readonly float[][] drums = Two(), music = Two(), noises = Two(), room = Two(), hall = Two();
        readonly float[] duck = new float[Length];
        static float[][] Two() => new[] { new float[Length], new float[Length] };

        static int At(float beat) => (int)(beat * SprayFilm.Beat * Rate);
        float Noise() => (float)luck.NextDouble() * 2f - 1f;
        static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }
        static float Note(float n) => 440f * MathF.Pow(2f, (n - 69f) / 12f);

        /// <summary>A filter that can be moved while it runs.</summary>
        struct Filter
        {
            float low, band; public float High; public float Band => band; public float Low => low;
            public float Run(float x, float hz, float q)
            {
                float f = MathF.Min(1.2f, 2f * MathF.Sin(MathF.PI * MathF.Min(hz, 9000f) / (Rate * 2f)));
                for (int k = 0; k < 2; k++) { low += f * band; High = x - low - q * band; band += f * High; }
                return low;
            }
        }

        void Put(float[][] to, float beat, float[] what, float loud, float pan = 0f, float wet = 0f, float speed = 1f)
        {
            int from = At(beat); float l = loud * MathF.Min(1f, 1f - pan), r = loud * MathF.Min(1f, 1f + pan);
            for (int i = 0; from + i < Length; i++)
            {
                float at = i * speed; int k = (int)at; if (k + 1 >= what.Length) break; if (from + i < 0) continue;
                float v = what[k] + (what[k + 1] - what[k]) * (at - k);
                to[0][from + i] += v * l; to[1][from + i] += v * r;
                if (wet > 0f) { var rings = to == noises ? hall : room; rings[0][from + i] += v * l * wet; rings[1][from + i] += v * r * wet; }
            }
        }

        static float[] Make(float seconds, Func<float, float> f) { var a = new float[(int)(seconds * Rate)]; for (int i = 0; i < a.Length; i++) a[i] = f((float)i / Rate) * MathF.Min(1f, (a.Length - i) / 200f); return a; }

        void Drums()
        {
            float[] kick = Make(0.30f, t => MathF.Tanh(2.2f * MathF.Sin(Tau * (48f * t + 4.6f * (1f - MathF.Exp(-t * 34f)))) * MathF.Exp(-t * 11f)) * 0.95f + Noise() * MathF.Exp(-t * 700f) * 0.4f);
            var s1 = new Filter();
            float[] snare = Make(0.28f, t => { s1.Run(Noise(), 2600f, 0.7f); return MathF.Tanh(1.7f * ((MathF.Sin(Tau * (196f * t + 0.5f * (1f - MathF.Exp(-t * 60f)))) * 0.75f + MathF.Sin(Tau * 332f * t) * 0.35f) * MathF.Exp(-t * 24f) + (s1.Band * 0.8f + s1.High * 0.35f) * (MathF.Exp(-t * 19f) * 0.75f + MathF.Exp(-t * 90f) * 0.6f))); });
            var h1 = new Filter(); float[] hat = Make(0.06f, t => { h1.Run(Noise(), 8500f, 0.6f); return h1.High * MathF.Exp(-t * 75f); });
            var h2 = new Filter(); float[] ride = Make(0.22f, t => { h2.Run(Noise(), 7000f, 0.5f); return (h2.High * 0.7f + 0.10f * MathF.Sin(Tau * 5230f * t) + 0.08f * MathF.Sin(Tau * 6870f * t)) * MathF.Exp(-t * 16f); });
            var h3 = new Filter(); float[] crash = Make(2.4f, t => { h3.Run(Noise(), 4200f, 0.5f); return (h3.High + h3.Band * 0.3f) * (MathF.Exp(-t * 2.2f) * 0.7f + MathF.Exp(-t * 14f) * 0.4f); });
            float[] boom = Make(1.5f, t => MathF.Tanh(1.8f * MathF.Sin(Tau * (31f * t + 5.5f * (1f - MathF.Exp(-t * 11f)))) * MathF.Exp(-t * 2.6f)));

            // One bar of the break, in sixteenths: how loud each is.
            float[] kicks = { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0 }, turned = { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0 }, snares = { 0, 0, 0, 0, 1, 0, 0, .20f, 0, .26f, 0, 0, 1, 0, 0, .22f }, hats = { .7f, .2f, .5f, .3f, .7f, .2f, .6f, .3f, .7f, .2f, .5f, .3f, .7f, .25f, .6f, .4f };
            var early = Two();
            void Bar(float[][] to, float from, float loud, bool second, float wet = 0.03f, float end = 1e9f, bool rides = true)
            {
                for (int k = 0; k < 16; k++)
                {
                    float at = from + k * 0.25f + (k % 2 == 1 ? 0.022f : 0f); if (at >= end) break;
                    float hit = (second ? turned : kicks)[k];
                    if (hit > 0f) { Put(to, at, kick, 0.95f * loud * hit); if (to == drums) for (int i = At(at); i < Math.Min(Length, At(at) + Rate / 5); i++) duck[i] = MathF.Max(duck[i], 1f - (i - At(at)) / (Rate / 5f)); }
                    if (snares[k] > 0f) Put(to, at, snare, 0.80f * loud * snares[k], 0f, snares[k] > 0.5f ? wet + 0.10f : wet, snares[k] > 0.5f ? 1f : 1.12f);
                    Put(to, at, hat, 0.40f * loud * hats[k], k % 4 == 2 ? 0.25f : -0.15f);
                    if (rides && k % 4 == 2) Put(to, at, ride, 0.24f * loud, 0.3f);
                }
            }

            // The way up: the same break, heard through a wall that gives way.
            for (int b = 2; b < 6; b++) Bar(early, b * 4f, 0.35f + 0.13f * (b - 2), b % 2 == 1, 0f, 24f, b > 3);
            Bar(early, 24f, 0.75f, false, 0f, 28f); 
            var fl = new Filter(); var fr = new Filter();
            for (int i = 0; i < Length && i < At(33f); i++) { float beat = i / (SprayFilm.Beat * Rate), hz = 180f * MathF.Pow(42f, Step(8f, 27f, beat)); drums[0][i] += fl.Run(early[0][i], hz, 0.5f); drums[1][i] += fr.Run(early[1][i], hz, 0.5f); }

            // Three jumps, each harder.
            for (int k = 0; k < 3; k++)
            {
                float hard = 0.62f + 0.24f * k;
                Put(drums, SprayFilm.Jumps[k], kick, 1.0f * hard); Put(drums, SprayFilm.Jumps[k], snare, 0.75f * hard, 0f, 0.35f); Put(drums, SprayFilm.Jumps[k], boom, 0.85f * hard); Put(drums, SprayFilm.Jumps[k], crash, 0.16f + 0.13f * k, 0f, 0.3f);
            }
            // Then faster and faster, and a breath.
            for (float at = 29f, gap = 0.5f; at < 31.4f; at += gap) { gap = at < 30f ? 0.5f : at < 31f ? 0.25f : 0.125f; float k = (at - 29f) / 2.4f; Put(drums, at, snare, 0.22f + 0.38f * k, 0f, 0.12f, 1f + 0.35f * k); }

            // The two of them.
            for (int b = 8; b < 16; b++) Bar(drums, b * 4f, 1f, b % 2 == 1);
            Bar(drums, 64f, 0.95f, true, 0.05f, 68f);
            for (float at = 68f; at < 71.9f; at += 0.5f) { float k = (at - 68f) / 4f; Put(drums, at, kick, 0.9f); Put(drums, at, snare, 0.55f + 0.35f * k, 0f, 0.15f, 1f + 0.25f * k); if (k > 0.45f) Put(drums, at + 0.25f, snare, 0.35f + 0.3f * k, 0f, 0.15f, 1.05f + 0.3f * k); Put(drums, at + 0.25f, hat, 0.4f); }
            foreach (float at in new[] { 32f, 48f, 64f }) Put(drums, at, crash, 0.5f, 0.1f, 0.2f);
            Put(drums, 32f, boom, 0.9f);

            // And calm.
            Put(drums, 72f, boom, 1.0f, 0f, 0.3f); Put(drums, 72f, crash, 0.55f, 0f, 0.9f); Put(drums, 72f, kick, 0.8f, 0f, 0.2f);
            var soft = new[] { (76f, 0), (78f, 1), (80f, 0), (82f, 1), (83.5f, 0), (84f, 0), (86f, 1) };
            foreach (var (at, what) in soft) Put(drums, at, what == 0 ? kick : snare, (what == 0 ? 0.40f : 0.13f) * (1f - (at - 76f) / 16f), 0f, what == 0 ? 0.05f : 0.6f);
            for (float at = 74f; at < 88f; at += 0.5f) Put(drums, at, hat, 0.10f * (1f - (at - 74f) / 14f), at % 1f == 0f ? -0.3f : 0.3f, 0.3f);
        }

        static float Saw(float phase) => 2f * (phase - MathF.Floor(phase)) - 1f;

        void Score()
        {
            // Two chords of eight beats: F minor with a ninth, and D flat.
            float[][] chords = { new[] { 41f, 56f, 60f, 63f, 67f }, new[] { 37f, 53f, 56f, 60f, 65f } };
            for (int side = 0; side < 2; side++)
            {
                var f = new Filter(); var phase = new float[15];
                for (int k = 0; k < 15; k++) phase[k] = (float)luck.NextDouble();
                for (int i = 0; i < Length; i++)
                {
                    float beat = i / (SprayFilm.Beat * Rate); int which = (int)(beat / 8f) % 2; float into = beat % 8f;
                    float loud = beat < 32f ? Step(0f, 10f, beat) * (0.55f + 0.45f * Step(16f, 31f, beat)) * (1f - Step(31.3f, 31.6f, beat)) : beat < 72f ? 0.32f : 1.15f * (1f - Step(84f, 95.5f, beat));
                    float open = beat < 32f ? 250f * MathF.Pow(14f, Step(2f, 31f, beat)) : beat < 72f ? 900f : 700f + 2600f * MathF.Exp(-(beat - 72f) * 0.16f);
                    float sum = 0f;
                    for (int n = 0; n < 5; n++) for (int d = 0; d < 3; d++)
                    {
                        int id = n * 3 + d; phase[id] += Note(chords[which][n]) * (1f + (d - 1) * 0.0045f * (side == 0 ? 1f : -1.2f) + 0.0008f * n) / Rate; if (phase[id] > 1f) phase[id] -= 1f;
                        sum += Saw(phase[id]) * (n == 0 ? 0.6f : 0.42f);
                    }
                    float v = f.Run(sum * 0.10f, open, 0.55f) * loud * MathF.Min(1f, MathF.Min(into * 5f, (8f - into) * 5f));
                    music[side][i] += v; room[side][i] += v * 0.35f;
                }
            }

            // The bass. Below 90 it's round, over that two saws grind against each other.
            var line = new (float at, float note, float to)[] { (0f, 29f, 1.4f), (1.5f, 29f, 1.9f), (2.5f, 32f, 3.3f), (3.5f, 36f, 3.9f), (4f, 29f, 5.4f), (5.5f, 27f, 6.3f), (6.5f, 25f, 7.4f), (7.5f, 27f, 7.95f) };
            var bl = new Filter(); var br = new Filter(); float pa = 0f, pb = 0f, pc = 0f, ps = 0f, on = 0f, hz = Note(29f);
            for (int i = 0; i < Length; i++)
            {
                float beat = i / (SprayFilm.Beat * Rate), want = 0f, wob = 0f;
                if (beat >= 32f && beat < 72f)
                {
                    float into = beat % 8f; if (beat >= 68f) into %= 0.5f;
                    foreach (var n in line) if (into >= n.at && into < n.to) { want = 1f; hz = Note(n.note + (beat >= 68f ? MathF.Floor((beat - 68f) * 2f) : 0f)); wob = (into - n.at) / (n.to - n.at); }
                }
                else if (beat < 31.4f) { want = 0.30f * Step(6f, 24f, beat); hz = Note(29f); }
                else if (beat >= 72f) { want = 0.55f * (1f - Step(82f, 94f, beat)); hz = Note((int)(beat / 8f) % 2 == 1 ? 25f : 29f); }
                on += (want - on) * 0.004f;
                pa += hz * 2f * 1.007f / Rate; pb += hz * 2f * 0.993f / Rate; pc += hz * 4.01f / Rate; ps += hz * 1f / Rate; pa %= 1f; pb %= 1f; pc %= 1f; ps %= 1f;
                float sub = MathF.Sin(Tau * ps) * 0.50f + MathF.Sin(Tau * ps * 2f) * 0.16f, mid = 0f, mid2 = 0f;
                if (beat >= 32f && beat < 72f)
                {
                    float cut = 260f + 1500f * (0.5f + 0.5f * MathF.Sin(Tau * (beat % 8f < 4f ? wob * 1.5f : beat * 1.5f) - 1.2f)) * (0.7f + 0.5f * Step(48f, 72f, beat));
                    float grind = MathF.Tanh(2.4f * (Saw(pa) + Saw(pb)) * 0.5f + 0.5f * Saw(pc));
                    mid = MathF.Tanh(1.5f * bl.Run(grind, cut, 0.35f)) * 0.30f; mid2 = MathF.Tanh(1.5f * br.Run(grind, cut * 1.12f, 0.35f)) * 0.30f;
                }
                music[0][i] += (sub * (beat >= 72f ? 0.8f : 1f) + mid) * on; music[1][i] += (sub * (beat >= 72f ? 0.8f : 1f) + mid2) * on;
            }

            // Stabs on the jumps and on the first cuts.
            float[] Stab(float bright) { var sf = new Filter(); return Make(0.55f, t => { float v = 0f; foreach (float n in new[] { 53f, 60f, 63f, 68f, 72f }) v += Saw(Note(n) * t) + Saw(Note(n) * 1.008f * t + 0.3f); return sf.Run(v * 0.08f, 300f + bright * MathF.Exp(-t * 9f), 0.4f) * MathF.Exp(-t * 5f); }); }
            for (int k = 0; k < 3; k++) Put(music, SprayFilm.Jumps[k], Stab(2500f + 1800f * k), 0.55f + 0.25f * k, 0f, 0.5f);
            foreach (var s in SprayFilm.Shots) if (s.Beats >= 2f) Put(music, s.From / SprayFilm.Beat, Stab(4200f), 0.42f, 0f, 0.35f);

            // A few high notes over the painted town.
            float[] Bell(float n) => Make(2.2f, t => (MathF.Sin(Tau * Note(n) * t) + 0.35f * MathF.Sin(Tau * Note(n) * 2f * t) * MathF.Exp(-t * 4f) + 0.15f * MathF.Sin(Tau * Note(n) * 3.01f * t) * MathF.Exp(-t * 9f)) * MathF.Exp(-t * 2.4f) * MathF.Min(1f, t * 300f));
            int which2 = 0;
            foreach (var (at, n) in new[] { (72f, 72f), (73.5f, 75f), (75f, 79f), (78f, 77f), (80f, 72f), (81.5f, 75f), (83f, 80f), (86f, 79f), (88f, 72f) }) Put(music, at, Bell(n), 0.17f, which2++ % 2 == 0 ? -0.35f : 0.35f, 0.9f);

            // Up to the drop, and up to the last cut.
            void Rise(float from, float to, float loud)
            {
                var a = new Filter(); var b = new Filter();
                for (int i = At(from); i < At(to); i++) { float k = (i / (SprayFilm.Beat * Rate) - from) / (to - from), hz2 = 400f * MathF.Pow(18f, k), v = loud * k * k; a.Run(Noise(), hz2, 0.25f); b.Run(Noise(), hz2 * 1.1f, 0.25f); noises[0][i] += a.Band * v; noises[1][i] += b.Band * v; }
            }
            Rise(14f, 31.5f, 0.24f); Rise(60f, 72f, 0.20f);
            for (int i = At(31.0f); i < At(32f); i++) { float k = (i / (SprayFilm.Beat * Rate) - 31.0f); float v = MathF.Pow(k, 3f) * 0.35f * Noise(); noises[0][i] += v; noises[1][i] += v * 0.8f; }
        }

        void Cans()
        {
            void Hiss(float from, float to, float loud, Func<float, float> pan)
            {
                var f = new Filter(); int a = At(from), b = At(to);
                for (int i = a; i < b + Rate / 25 && i < Length; i++)
                {
                    float t = (i - a) / (float)Rate, left = (b - i) / (float)Rate, v = MathF.Min(1f, t * 120f) * (left > 0f ? 1f : MathF.Exp(left * 90f)) * (1f + 0.9f * MathF.Exp(-t * 45f));
                    f.Run(Noise(), 5200f + 700f * MathF.Sin(t * 31f), 0.55f); float p = pan(i / (SprayFilm.Beat * Rate)), x = (f.High * 0.55f + f.Band * 0.8f) * v * loud;
                    if (i < 0) continue; noises[0][i] += x * MathF.Min(1f, 1f - p); noises[1][i] += x * MathF.Min(1f, 1f + p); hall[0][i] += x * 0.12f; hall[1][i] += x * 0.12f;
                }
            }
            var words = new Letters();
            for (int who = 0; who < 2; who++)
            {
                float from = who == 0 ? SprayFilm.RedFrom : SprayFilm.BlueFrom, long_ = (who == 0 ? SprayFilm.RedTo : SprayFilm.BlueTo) - from;
                foreach (var (a, b) in words.Hisses(who)) Hiss(from + a * long_, from + b * long_, 0.20f, beat => -0.55f + 1.1f * Math.Clamp((beat - from) / long_, 0f, 1f));
                // The ball inside, as it's shaken.
                for (float at = from - 2.45f; at < from - 0.55f; at += 0.25f)
                {
                    float a = 1900f + 500f * (float)luck.NextDouble(), loud = 0.30f + 0.20f * (float)luck.NextDouble();
                    Put(noises, at + 0.01f * Noise(), Make(0.09f, t => (MathF.Sin(Tau * a * t) + 0.7f * MathF.Sin(Tau * a * 1.72f * t) + 0.5f * MathF.Sin(Tau * a * 2.61f * t)) * MathF.Exp(-t * 85f) * 0.5f + Noise() * MathF.Exp(-t * 300f) * 0.4f), loud * (who == 0 ? 1f : 0.8f), who == 0 ? -0.4f : 0.1f, 0.15f);
                }
            }
            var w = new Filter(); float[] whoosh = Make(0.34f, t => { w.Run(Noise(), 500f + 3800f * MathF.Sin(MathF.PI * MathF.Min(1f, t / 0.34f)), 0.4f); return w.Band * MathF.Pow(MathF.Sin(MathF.PI * t / 0.34f), 2f); });
            var q = new Filter(); float[] splat = Make(0.16f, t => { q.Run(Noise(), 900f + 1800f * MathF.Exp(-t * 40f), 0.4f); return (q.Band * 1.2f + MathF.Sin(Tau * (150f * t + 1.2f * (1f - MathF.Exp(-t * 50f))))) * MathF.Exp(-t * 32f); });
            int n = 0;
            foreach (var s in SprayFilm.Shots)
            {
                float from = s.From / SprayFilm.Beat; bool one = s.Beats < 1f; n++;
                Put(noises, from - 0.45f, whoosh, one ? 0.16f : 0.34f, n % 2 == 0 ? 0.4f : -0.4f, 0.1f);
                foreach (var a in s.Cast) { float side = s.Cast.Length == 1 ? 0f : a.Who == 0 ? -0.5f : 0.5f; Hiss(from, from + s.Beats * 0.96f, 0.105f / MathF.Sqrt(s.Cast.Length), _ => side); }
                for (float at = 0.5f; at < s.Beats; at += 0.75f) Put(noises, from + at, splat, 0.10f + 0.06f * (float)luck.NextDouble(), 0.5f * Noise(), 0.1f, 0.85f + 0.4f * (float)luck.NextDouble());
            }
        }

        /// <summary>A room: echoes that feed each other, and get duller. Puts out the two sides turn about.</summary>
        static void Room(float[][] from, float loud, float[] into)
        {
            int[] long_ = { 1559, 1811, 2099, 2423, 2767, 3163, 3571, 3989 }; var lines = long_.Select(n => new float[n]).ToArray(); var dull = new float[8]; var outs = new float[8];
            for (int i = 0; i < Length; i++)
            {
                float sum = 0f; for (int k = 0; k < 8; k++) { outs[k] = lines[k][i % long_[k]]; sum += outs[k]; }
                for (int k = 0; k < 8; k++) { dull[k] += (outs[k] - sum * 0.25f - dull[k]) * 0.45f; lines[k][i % long_[k]] = from[k % 2][i] * 0.5f + dull[k] * 0.90f; }
                into[i * 2] += (outs[0] + outs[2] + outs[4] + outs[6]) * 0.42f * loud; into[i * 2 + 1] += (outs[1] + outs[3] + outs[5] + outs[7]) * 0.42f * loud;
            }
        }

        /// <summary>Takes a second or a few: not for the main thread.</summary>
        public static SprayFilmSound Make() => new SprayFilmSound();

        SprayFilmSound()
        {
            Drums(); Score(); Cans();
            Room(room, 0.8f, Music); Room(hall, 0.8f, Sounds);
            float most = 0f;
            for (int i = 0; i < Length; i++)
                for (int side = 0; side < 2; side++)
                {
                    int k = i * 2 + side; float beat = i / (SprayFilm.Beat * Rate), end = 1f - Step(91f, 95.8f, beat);
                    Music[k] = MathF.Tanh((Music[k] + drums[side][i] * 0.85f + music[side][i] * (1f - 0.55f * duck[i]) * 0.95f) * 0.95f) * end;
                    Sounds[k] = MathF.Tanh(Sounds[k] + noises[side][i] * 1.1f) * end;
                    most = MathF.Max(most, MathF.Abs(Music[k] + Sounds[k]));
                }
            for (int k = 0; k < Length * 2; k++) { Music[k] = 0.93f * MathF.Tanh(1.45f * Music[k] / most); Sounds[k] = 0.93f * MathF.Tanh(1.45f * Sounds[k] / most); }
        }
    }
}
