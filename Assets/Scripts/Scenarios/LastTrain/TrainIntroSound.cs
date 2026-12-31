using System;
using Racing.Procedural;
using Robbery;

namespace Train
{
    /// <summary>
    /// What the intro sounds like: the game's own train, music and guns, and what a western needs besides. All made in code. In two halves,
    /// music and sounds, so that each can be turned down. No Unity in it: it can be made away from the main thread.
    /// </summary>
    public sealed class TrainIntroSound
    {
        public const int Rate = Synth.Rate;
        /// <summary>Left and right, turn about. The two are played together.</summary>
        public readonly float[] Music, Sounds;

        static readonly int length = (int)(TrainIntro.End * Rate);

        /// <summary>One half while it's being made: as it is, and what goes out into the canyon.</summary>
        sealed class Half { public readonly float[][] Dry = { new float[length], new float[length] }, Wet = { new float[length], new float[length] }; }
        readonly Half music = new Half(), sounds = new Half();
        Half to; // the one being written to

        TrainIntroSound() { Everything(); Canyon(music); Canyon(sounds); Mix(out Music, out Sounds); }
        public static TrainIntroSound Make() => new TrainIntroSound();

        static float Sin(float p) => Synth.Sin(p);
        static float Exp(float v) => (float)Math.Exp(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Smooth(float v) { v = Clamp01(v); return v * v * (3 - 2 * v); }
        static float Part(float a, float b, float t) => Clamp01((t - a) / (b - a));
        static float Hz(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12);

        void Put(int i, float v, float pan, float room)
        {
            if (i < 0 || i >= length) return;
            float l = v * (float)Math.Sqrt(1 - pan) * 1.414f, r = v * (float)Math.Sqrt(pan) * 1.414f;
            to.Dry[0][i] += l; to.Dry[1][i] += r; to.Wet[0][i] += l * room; to.Wet[1][i] += r * room;
        }

        /// <summary>One of the game's sounds. speed: how much faster and higher.</summary>
        void Play(Samples s, float at, float loud, float pan = 0.5f, float room = 0.15f, float speed = 1f)
        {
            int n = s.data.Length / s.channels, from = (int)(at * Rate); float step = speed * s.rate / Rate;
            for (int i = 0; i * step < n - 2; i++) { float p = i * step; int k = (int)p; float f = p - k, v = 0; for (int c = 0; c < s.channels; c++) v += s.data[k * s.channels + c] * (1 - f) + s.data[(k + 1) * s.channels + c] * f; Put(from + i, v / s.channels * loud, pan, room); }
        }

        static Samples Game(TrainNoise n) => TrainSynth.Make(n);

        /// <summary>A sound worked out here: seconds in, a sample out.</summary>
        void Own(float at, float seconds, float loud, Func<float, float> f, float pan = 0.5f, float room = 0.3f)
        {
            int n = (int)(seconds * Rate), from = (int)(at * Rate);
            for (int i = 0; i < n; i++) { float t = i / (float)Rate; Put(from + i, f(t) * loud * Math.Min(1, (n - i) / 400f), pan, room); }
        }

        /// <summary>One that goes round and round, louder and quieter as told, and quicker or slower.</summary>
        void Loop(Samples s, float from, float to, Func<float, float> loud, Func<float, float> speed = null, Func<float, float> pan = null, float room = 0.1f)
        {
            int n = s.data.Length / s.channels; double p = 0;
            for (int i = (int)(from * Rate); i < Math.Min(length, (int)(to * Rate)); i++)
            {
                float t = i / (float)Rate; int k = (int)p, j = (k + 1) % n; float f = (float)(p - k), v = 0;
                for (int c = 0; c < s.channels; c++) v += s.data[k * s.channels + c] * (1 - f) + s.data[j * s.channels + c] * f;
                Put(i, v / s.channels * loud(t), pan == null ? 0.5f : pan(t), room);
                p += (speed == null ? 1f : speed(t)) * s.rate / Rate; if (p >= n) p -= n;
            }
        }

        // ---------------------------------------------------------------- instruments

        /// <summary>A thick string with a lot of spring reverb and tremolo on it.</summary>
        void Twang(float at, float note, float loud, float seconds, float pan = 0.4f, float bend = 0f)
        {
            float hz = Hz(note); int size = (int)(Rate / hz); var line = new float[size]; var noise = new Hiss((int)(note * 77 + at * 100)); float last = 0;
            for (int i = 0; i < size; i++) { float x = i / (float)size; line[i] = (x < 0.13f ? x / 0.13f : (1 - x) / 0.87f) * 1.2f - 0.6f + noise.Next() * 0.35f; }
            double p = 0; int made = 0; float before = 0, now = 0;
            Own(at, seconds, loud, t =>
            {
                for (; made < p + 1; made++) { int j = made % size; float v = line[j]; line[j] = (v * 0.52f + last * 0.48f) * 0.9985f; last = v; before = now; now = v; }
                float o = before + (now - before) * (float)(p + 2 - made); p += hz * size / Rate * (1 + bend * Exp(-t * 6) + 0.004f * Sin(5.5f * t) * Clamp01(t * 2));
                return Synth.Drive(o * 1.6f) * (0.78f + 0.22f * Sin(6.2f * t)) * Math.Min(1, t * 900) * Exp(-t * 0.9f);
            }, pan, 0.75f);
        }

        /// <summary>A jaw harp: one low note, and a mouth that opens and shuts round it.</summary>
        void Harp(float at, float note, float loud, float seconds = 0.9f, float wah = 5f)
        {
            var a = new Filter(600, 9); var b = new Filter(1800, 7); float p = 0;
            Own(at, seconds, loud, t => { p += Hz(note) / Rate; float v = HeistSynth.Saw(p); if ((int)(t * Rate) % 16 == 0) { float o = 0.5f - 0.5f * (float)Math.Cos(t * wah * Math.PI * 2 * (1 + t)); a.Tune(420 + 900 * o, 8); b.Tune(1300 + 1700 * o, 8); } a.Run(v); b.Run(v); return (a.Band * 1.4f + b.Band) * Exp(-t * 3.6f) * Math.Min(1, t * 700); }, 0.5f, 0.45f);
        }

        /// <summary>Somebody whistles, with all of the desert to themselves. notes: which one, from when and to when.</summary>
        void Whistle(float at, float loud, float fall, params (float Note, float From, float To)[] notes)
        {
            float end = notes[^1].To, p = 0, hz = Hz(notes[0].Note); var air = new Filter(2000, 5); var hiss = new Hiss(5);
            Own(at, end + 0.05f, loud, t =>
            {
                var n = notes[0]; foreach (var q in notes) if (t >= q.From) n = q;
                float since = t - n.From, to = Hz(n.Note) * (1 - fall * Smooth(Part(n.To - 0.55f, n.To, t)) * (n.To == end ? 1 : 0)); hz += (to - hz) * 0.0011f;
                float held = Part(0.25f, 0.7f, since); p += hz * (1 + 0.013f * held * Sin(5.6f * t)) / Rate;
                if ((int)(t * Rate) % 32 == 0) air.Tune(hz, 6); air.Run(hiss.Next());
                float e = Clamp01(since * 45 + 0.45f) * Clamp01((end - t) * 9) * Math.Min(1, t * 60);
                return (Sin(p) + 0.10f * Sin(2 * p) + 0.03f * Sin(3 * p) + air.Band * 0.35f) * e;
            }, 0.47f, 1.0f);
        }

        /// <summary>A horn with a hat over it, that opens on every note.</summary>
        void Wah(float at, float loud, params (float Note, float From, float To)[] notes)
        {
            float end = notes[^1].To, p = 0, hz = Hz(notes[0].Note); var a = new Filter(500, 3); var b = new Filter(1400, 4);
            Own(at, end + 0.05f, loud, t =>
            {
                var n = notes[0]; foreach (var q in notes) if (t >= q.From) n = q;
                float s = t - n.From, k = n.To - n.From; hz += (Hz(n.Note) - hz) * 0.0016f; p += hz * (1 + 0.012f * Part(0.3f, 0.7f, s) * Sin(5.2f * t)) / Rate;
                if ((int)(t * Rate) % 16 == 0) { float o = Smooth(s / 0.16f) * (1 - 0.8f * Smooth(Part(k * 0.45f, k, s))); a.Tune(330 + 620 * o, 3.2f); b.Tune(900 + 1300 * o, 4.5f); }
                float v = HeistSynth.Saw(p) + 0.6f * HeistSynth.Saw(p * 1.004f); a.Run(v); b.Run(v);
                return (a.Band + b.Band * 0.6f) * Clamp01(s * 40) * Clamp01((n.To - t) * 14);
            }, 0.55f, 0.8f);
        }

        void Bell(float at, float hz, float loud) => Own(at, 4f, loud, t => (Sin(hz * t) * Exp(-t * 0.9f) + 0.6f * Sin(hz * 0.5f * t) * Exp(-t * 0.6f) + 0.5f * Sin(hz * 1.19f * t) * Exp(-t * 1.6f) + 0.35f * Sin(hz * 1.5f * t) * Exp(-t * 2f) + 0.3f * Sin(hz * 2.02f * t) * Exp(-t * 2.8f) + 0.15f * Sin(hz * 2.9f * t) * Exp(-t * 5f)) * Math.Min(1, t * 500), 0.52f, 0.7f);
        void Drum(float at, float hz, float loud, float pan = 0.5f) { var a = new Filter(hz * 5, 1.2f); var hiss = new Hiss((int)(at * 991)); Own(at, 0.7f, loud, t => { a.Run(hiss.Next()); return Synth.Drive(Sin(hz * t + 1.3f * (1 - Exp(-t * 28))) * 2f * Exp(-t * 7) + a.Band * Exp(-t * 45) * 1.4f); }, pan, 0.45f); }

        // ---------------------------------------------------------------- all of it

        void Everything()
        {
            to = sounds;
            var hiss = new Hiss(77); Filter a, b;
            Samples rails = Game(TrainNoise.Rails), wind = Game(TrainNoise.Wind), roar = Game(TrainNoise.Roar), whistle = Game(TrainNoise.Whistle), clank = Game(TrainNoise.Clank), crack = Game(TrainNoise.Shot2), sting = Game(TrainNoise.Sting), step = Game(TrainNoise.Step1);

            // ---- The station: a sign that creaks, somebody at the telegraph, and paper in the wind
            float tick = 0.055f, when = 0.45f; var ticker = new Hiss(31);
            void Click(float at, float hz, float loud) => Own(at, 0.05f, loud, t => (Sin(hz * t) * 0.5f + Sin(hz * 2.71f * t) * 0.35f + ticker.Next() * 0.5f * Exp(-t * 900)) * Exp(-t * 150), 0.68f, 0.35f);
            foreach (char d in ".-.. .- ... -  - .-. .- .. -.") // LAST TRAIN
            {
                if (d == ' ') { when += 2 * tick; continue; }
                float held = d == '.' ? tick : 3 * tick, near = 0.10f + 0.10f * Smooth(when / 3f);
                Click(when, 1900, near); Click(when + held * 0.8f, 1350, near * 0.6f); when += held + tick;
            }
            foreach (var (at, long_, low) in new[] { (0.35f, 0.7f, 410f), (1.55f, 0.6f, 455f), (3.85f, 0.75f, 390f) })
            {
                var f = new Filter(low * 3, 7); float q = 0;
                Own(at, long_, 0.10f, t => { float k = t / long_, hz = low * (0.16f + 0.10f * Sin(k * 0.5f) + 0.03f * Sin(9 * t)); q += hz / Rate; if ((int)(t * Rate) % 16 == 0) f.Tune(low * (2.4f + 1.3f * k), 7); f.Run(HeistSynth.Saw(q) + ticker.Next() * 0.2f); return f.Band * Smooth(t * 9) * Clamp01((long_ - t) * 7); }, 0.30f, 0.4f);
            }
            for (int who = 0; who < 2; who++)
            {
                var f = new Filter(2600, 0.9f); var g = new Hiss(61 + who); int one = who; float was = 0;
                Own(0, TrainIntro.Track, 5.5f, t => { f.Run(g.Next()); float now = TrainIntro.Flap(one, t), quick = Math.Abs(now - was) * Rate; was = now; return f.Band * quick * quick * 0.30f * Smooth((t - 1f) / 2.2f) * Clamp01((TrainIntro.Track - t) * 40); }, who == 0 ? 0.35f : 0.65f, 0.1f);
            }
            to = music;
            Harp(0.40f, 33, 0.24f, 1.1f, 3f); Twang(0.40f, 33, 0.34f, 3.0f, 0.40f);
            Twang(1.65f, 40, 0.24f, 1.6f, 0.58f); Twang(1.98f, 45, 0.24f, 1.8f, 0.48f);
            Twang(3.05f, 48, 0.26f, 1.2f, 0.34f); Twang(3.38f, 45, 0.26f, 1.2f, 0.66f); Twang(3.71f, 44, 0.28f, 1.7f, 0.5f, 0.03f); Harp(3.71f, 32, 0.22f, 1.1f, 6f);
            to = sounds;

            // ---- Beside the track: wind, a hawk, a tumbleweed, and a rail that begins to sing
            Loop(wind, 0, TrainIntro.End, t => t < TrainIntro.Pass ? 0.34f * Smooth(t / 0.8f) : t < TrainIntro.Above ? 0.13f : 0.20f, null, t => 0.5f + 0.25f * Sin(t * 0.13f));
            a = new Filter(3000, 6); float p = 0;
            Own(TrainIntro.Track + 0.75f, 1.25f, 0.075f, t => { float hz = 2900 - 1250 * Smooth(t / 1.1f) + 260 * Exp(-t * 14); p += hz / Rate; if ((int)(t * Rate) % 16 == 0) a.Tune(hz, 5); float n = hiss.Next(); a.Run(n); return (HeistSynth.Saw(p) * 0.5f + a.Band * 0.9f) * Clamp01(t * 30) * Clamp01((1.2f - t) * 3); }, 0.78f, 1.0f);
            void Rustle(float at, float seconds, float loud, float pan) { var f = new Filter(3400, 1.2f); var g = new Filter(1500, 1.5f); float grain = 0; Own(at, seconds, loud, t => { float w = hiss.Next(); if (hiss.Next() > 0.9965f) grain = 1; grain *= 0.9965f; f.Run(w); g.Run(w); return (f.Band * 0.8f + g.Band * 0.6f) * grain * Smooth(t * 12) * Clamp01((seconds - t) * 8); }, pan, 0.12f); }
            Rustle(TrainIntro.Track + 0.7f, TrainIntro.Hop - TrainIntro.Track - 0.65f, 0.55f, 0.32f); Rustle(TrainIntro.Hop, 0.25f, 0.6f, 0.5f); Rustle(TrainIntro.Sit - 0.03f, 0.55f, 0.9f, 0.58f); Rustle(TrainIntro.Called + 0.3f, TrainIntro.Gust - TrainIntro.Called - 0.3f, 0.45f, 0.58f); Rustle(TrainIntro.Gust, 1.4f, 1.1f, 0.72f);
            foreach (float at in new[] { 1.06f, 1.92f }) Play(step, TrainIntro.Track + at, 0.10f, 0.4f, 0.1f, 1.5f);
            Own(TrainIntro.Hop, 1.6f, 0.10f, t => Sin(1310 * t) * Exp(-t * 5) + 0.6f * Sin(2087 * t) * Exp(-t * 7) + 0.4f * Sin(3410 * t) * Exp(-t * 11), 0.52f, 0.6f); // the rail
            a = new Filter(500, 1.1f); Own(TrainIntro.Gust - 0.35f, 1.7f, 0.55f, t => { a.Tune(420 + 900 * Smooth(t / 0.6f) * Exp(-t * 0.8f), 1.3f); a.Run(hiss.Next()); return a.Band * Smooth(t / 0.45f) * Clamp01((1.7f - t) * 1.2f); }, 0.55f, 0.2f);
            Own(TrainIntro.Called, TrainIntro.Pass - TrainIntro.Called, 0.055f, t => { float k = Smooth(t / 2.6f); return (Sin(880 * t + 0.4f * Sin(7 * t)) + 0.7f * Sin(1327 * t) + 0.5f * Sin(2210 * t) * k) * k * (0.6f + 0.4f * Sin(9.3f * t)); }, 0.6f, 0.3f);

            // ---- The train: from far away, right past the ear, and gone
            a = new Filter(900, 0.7f); var far = new float[whistle.data.Length]; for (int i = 0; i < far.Length; i++) { a.Run(whistle.data[i]); far[i] = a.Low; }
            Play(new Samples(far), TrainIntro.Called, 0.16f, 0.35f, 1.0f, 0.96f); Play(whistle, TrainIntro.Pass - 1.55f, 0.30f, 0.38f, 0.6f, 1.07f);
            float Away(float t) => t < TrainIntro.Pass ? (TrainIntro.Pass - t) * 26 : t < TrainIntro.Tail ? 0 : (t - TrainIntro.Tail) * 26;
            float After(float t) => t < TrainIntro.Red ? 1 : 0.42f * Exp(-(t - TrainIntro.Red) * 2.2f) + 0.02f; // the shot is over, and most of its noise
            float Bent(float t) => 1.07f - 0.13f * Smooth(Part(TrainIntro.Pass - 0.25f, TrainIntro.Pass + 0.6f, t));
            Loop(rails, TrainIntro.Track + 2.5f, TrainIntro.Above, t => 0.62f / (1 + Away(t) * 0.075f) * Smooth((t - TrainIntro.Track - 2.5f) / 2) * After(t), Bent, t => 0.36f + 0.28f * Smooth(Part(TrainIntro.Pass - 0.4f, TrainIntro.Tail, t)));
            Loop(roar, TrainIntro.Track + 3.5f, TrainIntro.Blue, t => 0.60f / (1 + Away(t) * 0.16f) * Smooth((t - TrainIntro.Track - 3.5f) / 2) * After(t), t => Bent(t) * 0.92f, null, 0.05f);
            a = new Filter(75, 1.2f); Own(TrainIntro.Pass - 1.6f, TrainIntro.Red - TrainIntro.Pass + 1.9f, 1.5f, t => { a.Run(hiss.Next()); return a.Low * Smooth(t / 1.7f) * Clamp01((TrainIntro.Red - TrainIntro.Pass + 1.9f - t) * 4); }, 0.5f, 0);
            foreach (float car in new[] { 16.6f, 26.2f, 37.6f, 49.3f, 60.6f }) for (int k = 0; k < 2; k++) Play(clank, TrainIntro.Pass + (car + k * 2.2f) / 26f, 0.16f, 0.5f + 0.1f * k, 0.05f, 1.5f + 0.2f * k); // from one carriage to the next

            // ---- Eyes. A whistle for the first pair, a horn for the second, and a whip between them
            float r = TrainIntro.Red + 0.32f;
            to = music;
            Harp(r - 0.10f, 33, 0.40f); Twang(r - 0.10f, 33, 0.42f, 2.6f, 0.36f);
            Whistle(r, 0.235f, 0.10f, (69, 0, 0.12f), (72, 0.12f, 0.24f), (69, 0.24f, 0.36f), (72, 0.36f, 0.48f), (76, 0.48f, 1.75f));
            Harp(r + 1.22f, 33, 0.22f, 0.7f, 8f); Twang(r + 1.28f, 40, 0.30f, 1.5f, 0.62f, -0.06f); Twang(r + 1.55f, 39, 0.30f, 1.3f, 0.62f);
            to = sounds;
            a = new Filter(1200, 2.4f); Own(TrainIntro.Blue - 0.36f, 0.42f, 0.85f, t => { float k = t / 0.36f; a.Tune(500 + 4200 * k * k, 2.2f); a.Run(hiss.Next()); return a.Band * k * k * (0.75f + 0.25f * Sin(t * 38)) * Clamp01((0.40f - t) * 25); }, 0.35f, 0.15f); // it comes round
            var c = new Filter(2600, 0.8f); b = new Filter(5200, 0.8f);
            Own(TrainIntro.Blue, 0.5f, 1.5f, t => { float w = hiss.Next(); c.Run(w); b.Run(w); float k = Math.Max(0, t - 0.013f); return Synth.Drive((w * Exp(-t * 420) + (t > 0.013f ? w * 1.2f * Exp(-k * 260) : 0)) * 3f + c.Band * Exp(-t * 55) * 2.2f + b.Band * Exp(-t * 34) * 1.2f); }, 0.6f, 0.9f); // and cracks
            float u = TrainIntro.Blue + 0.34f;
            to = music;
            Harp(u - 0.06f, 28, 0.40f); Twang(u - 0.06f, 28, 0.46f, 2.6f, 0.62f);
            Wah(u, 0.20f, (64, 0, 0.24f), (62, 0.26f, 0.50f), (58, 0.52f, 1.62f));
            to = sounds;
            a = new Filter(5200, 1.6f); Own(TrainIntro.Blue + 1.25f, 1.5f, 0.30f, t => { a.Run(hiss.Next()); float k = t * 27 % 1f; return a.Band * Exp(-k * 7) * Smooth(t / 0.5f) * Clamp01((1.5f - t) * 5); }, 0.7f, 0.35f); // a rattlesnake
            foreach (float at in new[] { TrainIntro.Red + 0.9f, TrainIntro.Red + 1.9f, TrainIntro.Blue + 0.9f, TrainIntro.Blue + 1.75f }) { Drum(at, 46, 0.30f); Drum(at + 0.19f, 42, 0.20f); } // a heart

            // ---- From above: the game's own music, and every letter couples up
            Loop(rails, TrainIntro.Above, TrainIntro.End, t => 0.17f * Smooth((t - TrainIntro.Above) / 0.3f), null, null, 0.05f);
            to = music;
            Bell(TrainIntro.Above, 220, 0.24f); Drum(TrainIntro.Above, 55, 0.7f);
            Loop(Game(TrainNoise.Drums), TrainIntro.Above, TrainIntro.Last, t => 0.62f * Clamp01((TrainIntro.Last - t) * 40));
            Loop(Game(TrainNoise.Guitar), TrainIntro.Above, TrainIntro.Last, t => 0.42f * Clamp01((TrainIntro.Last - t) * 40));
            to = sounds;
            for (int word = 0; word < 2; word++) for (int n = 0; n < 4 + word; n++) { float at = TrainIntro.Stops(word, n); Play(clank, at, 0.22f, word == 0 ? 0.32f : 0.68f, 0.2f, 1.35f + 0.09f * n); Drum(at, 74 + 6 * n, 0.32f, word == 0 ? 0.35f : 0.65f); }
            Play(crack, TrainIntro.Set, 0.42f, 0.5f, 0.5f); Drum(TrainIntro.Set, 48, 0.85f);
            Play(whistle, TrainIntro.Set + TrainIntro.Beat, 0.17f, 0.6f, 0.9f, 1f);
            to = music;
            foreach (var n in new[] { 33, 40, 45, 48, 52, 57 }) Twang(TrainIntro.Last + (n - 33) * 0.0022f, n, n < 41 ? 0.36f : 0.20f, 2.2f, 0.35f + (n - 33) * 0.012f);
            Play(sting, TrainIntro.Last, 0.32f, 0.5f, 0.5f); Bell(TrainIntro.Last, 220, 0.20f); Drum(TrainIntro.Last, 50, 0.8f); Harp(TrainIntro.Last + 0.02f, 33, 0.24f, 1.2f, 4f);
        }

        /// <summary>Walls a long way off on both sides.</summary>
        static void Canyon(Half h)
        {
            int[] taps = { 2903, 4019, 5209, 6733, 8887, 11311 }; var lines = new float[taps.Length][]; var damp = new float[taps.Length];
            for (int k = 0; k < taps.Length; k++) lines[k] = new float[taps[k]];
            for (int i = 0; i < length; i++)
            {
                float sum = 0; for (int k = 0; k < taps.Length; k++) sum += lines[k][i % taps[k]]; sum /= taps.Length;
                for (int k = 0; k < taps.Length; k++)
                {
                    int j = i % taps[k]; float back = lines[k][j]; damp[k] += (back - 0.6f * sum - damp[k]) * 0.45f;
                    lines[k][j] = h.Wet[k % 2][i] * 0.5f + damp[k] * 0.80f; h.Dry[k % 2][i] += back * 0.24f;
                }
            }
        }

        /// <summary>Holds the loud parts down by what both halves are together, and fades out.</summary>
        void Mix(out float[] one, out float[] two)
        {
            const float loudest = 0.94f, hard = 1.25f;
            one = new float[length * 2]; two = new float[length * 2];
            float peak = 0.0001f;
            for (int c = 0; c < 2; c++) for (int i = 0; i < length; i++) peak = Math.Max(peak, Math.Abs(Synth.Drive((music.Dry[c][i] + sounds.Dry[c][i]) * hard)));
            for (int c = 0; c < 2; c++) for (int i = 0; i < length; i++)
            {
                float both = music.Dry[c][i] + sounds.Dry[c][i], less = Math.Abs(both) < 1e-4f ? hard : Synth.Drive(both * hard) / both;
                less *= Clamp01((TrainIntro.End - i / (float)Rate) / 0.7f) / peak * loudest;
                one[i * 2 + c] = music.Dry[c][i] * less; two[i * 2 + c] = sounds.Dry[c][i] * less;
            }
        }
    }
}
