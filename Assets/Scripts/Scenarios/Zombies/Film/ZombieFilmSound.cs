using System;
using UnityEngine;

namespace ZombieFilming
{
    /// <summary>Everything that is heard, made from nothing but numbers. The times are Film's.</summary>
    sealed class ZombieFilmSound
    {
        public const int Rate = 48000; const float Tau = 6.2831853f;
        static readonly int All = (int)(Film.End * Rate);
        readonly float[] left = new float[All], right = new float[All], hall = new float[All]; // hall: what echoes off the houses
        readonly System.Random dice = new System.Random(5);
        float Luck(float a = -1f, float b = 1f) => a + (b - a) * (float)dice.NextDouble();

        // ---------------------------------------------------------------- tools

        /// <summary>Adds a sound of `length` seconds at `at`. f: its height at a time since it began. Side: -1 left, 1 right.</summary>
        void Put(float at, float length, float loud, Func<float, float> f, float side = 0f, float echo = 0.2f)
        {
            int from = (int)(at * Rate), n = (int)(length * Rate); float l = Mathf.Cos((side + 1f) * 0.7854f) * 1.414f * loud, r = Mathf.Sin((side + 1f) * 0.7854f) * 1.414f * loud;
            for (int i = 0; i < n; i++)
            {
                float v = f(i / (float)Rate); int k = from + i; if (k < 0 || k >= All) continue;
                v *= Mathf.Min(1f, (n - i) / 240f); left[k] += v * l; right[k] += v * r; hall[k] += v * loud * echo;
            }
        }

        /// <summary>A filter that lets through what is near one pitch (or below it, or above it).</summary>
        sealed class Sieve
        {
            float low, band; readonly int kind; public Sieve(int kind) => this.kind = kind; // 0 below, 1 near, 2 above
            public float On(float v, float pitch, float tight = 0.7f)
            {
                float g = Mathf.Tan(Mathf.PI * Mathf.Min(pitch, 20000f) / Rate), k = 1f / tight, a = 1f / (1f + g * (g + k)), h = (v - low * 1f - band * (g + k)) * a, b = g * h + band, l = g * b + low; band = g * h + b; low = g * b + l; return kind == 0 ? l : kind == 1 ? b * k : h;
            }
        }
        static Sieve Below => new Sieve(0); static Sieve Near => new Sieve(1); static Sieve Above => new Sieve(2);
        static float Step(float a, float b, float x) => Stage.Step(a, b, x);
        static float Saw(float turns) => 2f * (turns - Mathf.Floor(turns)) - 1f;
        static float Hard(float x) => (float)Math.Tanh(x);

        // ---------------------------------------------------------------- what makes a noise

        void Boot(float at, float loud, float side, bool wet)
        {
            var a = Below; var b = Near; var c = Near; float thump = Luck(70f, 90f), slap = Luck(900f, 1600f);
            Put(at, 0.22f, loud, t => a.On(Luck(), 420f) * Mathf.Exp(-t * 38f) * 1.5f + Mathf.Sin(Tau * thump * t * (1f - t)) * Mathf.Exp(-t * 34f) * 0.8f + b.On(Luck(), slap, 1.2f) * Mathf.Exp(-t * 60f) * 0.8f + (wet ? c.On(Luck(), 3600f, 0.8f) * Mathf.Exp(-t * 20f) * 0.35f : 0f), side, 0.35f);
            if (Luck(0f, 1f) < 0.6f) { float ring = Luck(2600f, 5200f); Put(at + Luck(0.02f, 0.08f), 0.08f, loud * 0.16f, t => Mathf.Sin(Tau * ring * t) * Mathf.Exp(-t * 70f) + Luck() * Mathf.Exp(-t * 160f) * 0.5f, side); } // buckles
        }

        void Breath(float at, float length, float loud, float side, bool in_)
        {
            var a = Near; var b = Near; float p = in_ ? 1900f : 1150f;
            Put(at, length, loud, t => { float k = Mathf.Sin(Mathf.PI * Mathf.Pow(t / length, 0.7f)); float n = Luck(); return (a.On(n, p * (1f + 0.25f * k), 1.6f) + b.On(n, p * 2.3f, 1.4f) * 0.5f) * k * k; }, side, 0.08f);
        }

        /// <summary>Panting for a while. hard: quick and loud, or getting over it.</summary>
        void Pant(float from, float to, Func<float, float> loud, float side, float beat, float shift = 0f) { bool in_ = true; for (float t = from + shift; t < to; t += beat * 0.5f * Luck(0.93f, 1.07f), in_ = !in_) Breath(t, beat * 0.42f, loud(t) * (in_ ? 0.7f : 1f), side, in_); }

        /// <summary>A throat: a rough voice, and the three places where a mouth rings.</summary>
        void Throat(float at, float length, float loud, float pitch, float side, float mouth, float rough, float fall = 0.2f, float echo = 0.5f)
        {
            Sieve a = Near, b = Near, c = Near, h = Below; float turn = 0f, wob = Luck(0f, 9f), jitter = 0f, open = Luck(0.7f, 1.2f);
            Put(at, length, loud, t =>
            {
                float k = t / length, env = Step(0f, 0.18f, k) * Step(1f, 0.6f, k); jitter += (Luck() - jitter) * 0.004f;
                turn += pitch * (1f + fall * Mathf.Sin(k * Mathf.PI) - fall * k + 0.05f * Mathf.Sin(Tau * 5.5f * t + wob) + jitter * 5f * rough) / Rate;
                float grate = 1f - rough * 0.6f * (0.5f + 0.5f * Mathf.Sin(Tau * (24f + wob) * t)), v = Saw(turn) * 0.7f + Saw(turn * 0.5f) * 0.5f + Luck() * (0.25f + rough * 0.6f); v *= grate; float o = mouth * (0.75f + 0.5f * Mathf.Sin(k * Mathf.PI) * open);
                return Hard((a.On(v, 560f * o, 4f) * 1.2f + b.On(v, 1050f * o, 5f) * 0.8f + c.On(v, 2500f * o, 5f) * 0.35f + h.On(v, 180f) * 0.5f) * 1.6f) * env;
            }, side, echo);
        }

        void Thud(float at, float loud, float high, float low, float length, float echo = 0.4f, float side = 0f) { float turn = 0f; var n = Below; Put(at, length, loud, t => { turn += (low + (high - low) * Mathf.Exp(-t * 26f)) / Rate; return Hard(Mathf.Sin(Tau * turn) * Mathf.Exp(-t * 4.2f / length) * 1.7f) + n.On(Luck(), 1400f) * Mathf.Exp(-t * 60f) * 0.9f; }, side, echo); }

        /// <summary>Metal struck: a handful of pitches that don't go together.</summary>
        void Clang(float at, float loud, float pitch, float length, float side = 0f, float echo = 0.4f, float bright = 1f)
        {
            var f = new[] { 1f, 1.51f, 2.23f, 2.78f, 3.67f, 4.91f, 6.3f }; var h = Above; Put(at, length, loud, t => { float v = 0f; for (int i = 0; i < f.Length; i++) v += Mathf.Sin(Tau * pitch * f[i] * t + i) * Mathf.Exp(-t * (3f + i * 1.8f) / length) / (1f + i * 0.6f / bright); return v * 0.4f + h.On(Luck(), 2500f) * Mathf.Exp(-t * 220f) * 1.4f; }, side, echo);
        }

        /// <summary>Cocking the rifle: the bolt goes back, waits, and slams home.</summary>
        void Rack(float at, float side)
        {
            void Slide(float a, float n, float p0, float p1) { var s = Near; var q = Above; Put(a, n, 0.55f, t => { float k = t / n, v = Luck() * (0.55f + 0.45f * Mathf.Sin(Tau * 210f * t)); return (s.On(v, Mathf.Lerp(p0, p1, k), 1.8f) + q.On(v, 6000f) * 0.25f) * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.6f)); }, side, 0.15f); }
            float back = at + Film.BoltBack * Film.Racking, home = at + Film.BoltHome * Film.Racking;
            Clang(at + 0.13f, 0.14f, 2100f, 0.07f, side, 0.1f); Slide(back - 0.13f, 0.13f, 1500f, 2900f); // a hand on it, and back
            Clang(back, 0.62f, 940f, 0.16f, side, 0.45f, 1.6f); Thud(back, 0.5f, 260f, 130f, 0.09f, 0.3f, side); Clang(back + 0.013f, 0.3f, 1730f, 0.12f, side, 0.3f);
            Slide(home - 0.05f, 0.05f, 2800f, 1500f); Clang(home, 0.85f, 690f, 0.24f, side, 0.6f, 1.9f); Clang(home + 0.006f, 0.5f, 1490f, 0.16f, side, 0.4f); Thud(home, 1f, 210f, 82f, 0.16f, 0.5f, side); Clang(home + 0.05f, 0.12f, 3100f, 0.2f, side);
        }

        void Drum(float at, float loud, float low, float side = 0f) { Thud(at, loud, low * 2.6f, low, 0.55f, 0.5f, side); var s = Near; Put(at, 0.12f, loud * 0.5f, t => s.On(Luck(), 1900f, 0.8f) * Mathf.Exp(-t * 45f), side, 0.4f); }

        /// <summary>A pack of low brass that has gone sour.</summary>
        void Brass(float at, float length, float loud, float pitch, float bend = 0f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var f = Below; var turn = new float[6]; for (int i = 0; i < 6; i++) turn[i] = Luck(0f, 1f); float[] of = { 0.5f, 1f, 1.006f, 0.994f, 1.498f, 2.01f }; int sd = side;
                Put(at, length, loud, t => { float k = t / length, v = 0f; for (int i = 0; i < 6; i++) { turn[i] += pitch * of[i] * (1f + sd * 0.0025f * i) * (1f + bend * k) / Rate; v += Saw(turn[i]) * (i == 4 ? 0.5f : 1f); } return Hard(f.On(v * 0.34f, 90f + 2600f * Mathf.Exp(-t * 2.2f) * Step(0f, 0.05f, t) + 160f, 0.9f) * 1.8f) * Step(0f, 0.03f, t) * Mathf.Pow(1f - k, 1.4f); }, side * 0.7f, 0.35f);
            }
        }

        /// <summary>Strings, too many and too close together, sliding from one pitch to another.</summary>
        void Strings(float at, float length, float p0, float p1, Func<float, float> loud, float edge = 2600f)
        {
            for (int v = 0; v < 10; v++)
            {
                var f = Below; float turn = Luck(0f, 1f), off = 1f + 0.075f * (v - 4.5f) / 4.5f, wob = Luck(4.5f, 7f), ph = Luck(0f, 6f), pulse = Luck(11f, 14f);
                Put(at, length, 0.10f, t => { float k = t / length; turn += p0 * Mathf.Pow(p1 / p0, k) * off * (1f + 0.009f * Mathf.Sin(Tau * wob * t + ph)) / Rate; return f.On(Saw(turn), edge * (0.4f + 0.6f * k)) * loud(k) * (0.6f + 0.4f * Mathf.Sin(Tau * pulse * t + ph)); }, (v - 4.5f) / 5f, 0.5f);
            }
        }

        /// <summary>A bed of something for the whole of a time: how loud it is, and what it's made of.</summary>
        void Bed(float from, float to, Func<float, float> loud, Func<float, float, float> of, float echo = 0f) { for (int side = -1; side <= 1; side += 2) { int s = side; Put(from, to - from, 1f, t => loud(from + t) * of(from + t, s), side, echo); } }

        // ---------------------------------------------------------------- the horde

        /// <summary>How near and how angry the horde is.</summary>
        static float Horde(float t) =>
            t < Film.EyesOpen ? 0f : t < Film.Chase ? 0.03f + 0.32f * Step(Film.EyesOpen, Film.Charge - 0.2f, t) + 1.0f * Step(Film.Charge - 0.1f, Film.Chase, t)
            : t < Film.Gap ? (t < Film.Horde ? 0.50f : t < Film.Boots ? 0.95f : 0.6f) : t < Film.Halt ? 0.42f : t < Film.Above ? 0.10f + 0.06f * Step(Film.Wall, Film.Above, t) : t < Film.Look ? 0.34f : t < Film.Turn ? 0.15f : t < Film.Aim ? 0.15f + 0.2f * Step(Film.Turn, Film.Aim, t) : t < Film.Dark ? 0.36f + 1.1f * Step(Film.Aim, Film.Dark, t) : 0f;

        void Dead()
        {
            for (float t = Film.EyesOpen + 0.35f; t < Film.Dark - 0.3f;)
            {
                float h = Horde(t + 0.2f), length = Mathf.Min(Luck(0.5f, 1.7f), Film.Dark - t); bool scream = Luck(0f, 1f) < 0.10f + 0.22f * h;
                if (t < Film.Chase && t + length > Film.Chase + 0.5f) length = Film.Chase + 0.5f - t;
                float loud = 0.33f * h * Luck(0.5f, 1.1f), side = Luck(-0.95f, 0.95f);
                if (scream) Throat(t, length * 0.6f, loud * 0.5f, Luck(210f, 420f), side, Luck(1.2f, 1.7f), 1f, 0.5f); else Throat(t, length, loud, Luck(58f, 135f), side, Luck(0.55f, 1.05f), Luck(0.4f, 1f));
                t += Luck(0.3f, 1f) * 0.24f / (0.25f + h);
            }
            var a = new[] { Near, Near }; var b = new[] { Near, Near }; var c = new[] { Below, Below }; // all of them together: a roar and feet
            Bed(Film.EyesOpen, Film.Dark, t => Horde(t) * 0.5f, (t, s) => { int i = s < 0 ? 0 : 1; float n = Luck(), w = 0.7f + 0.3f * Stage.Drift(t * 9f, 3 + i); return (a[i].On(n, 330f + 120f * Stage.Drift(t * 3f, 8 + i), 2.2f) + b[i].On(n, 840f + 200f * Stage.Drift(t * 4f, 12 + i), 3f) * 0.6f) * w; }, 0.25f);
            for (float t = Film.Charge; t < Film.Dark; t += Luck(0.012f, 0.05f)) { float h = Horde(t); if (t > Film.Halt && t < Film.Rush) h *= 0.3f; if (Luck(0f, 1f) < h) { var f = Below; Put(t, 0.12f, 0.17f * h, u => f.On(Luck(), 260f) * Mathf.Exp(-u * 40f) * 2.6f, Luck(-0.9f, 0.9f), 0.3f); } }
        }

        void Shriek(float at, float length, float loud) { Throat(at, length, loud, 330f, 0.05f, 1.5f, 1f, 0.9f, 0.3f); Throat(at, length, loud * 0.8f, 497f, -0.2f, 1.75f, 1f, 1.1f, 0.3f); Throat(at + 0.03f, length - 0.03f, loud, 92f, 0.1f, 1f, 1f, 0.3f, 0.3f); }

        // ---------------------------------------------------------------- all of it

        /// <summary>All of it. Takes a few seconds, and needs no main thread.</summary>
        public static float[] Make() { var s = new ZombieFilmSound(); s.Play(); return s.Mixed(); }

        void Play()
        {
            const float Fast = 6.7f; float Side(float x, float ahead) => Mathf.Clamp(x / Mathf.Max(1.2f, Mathf.Abs(ahead)), -0.9f, 0.9f);

            // Wind between the houses. It stops with everything else.
            var w = new[] { Near, Near }; var w2 = new[] { Below, Below };
            float Wind(float t) => t < Film.Still ? 0.11f * Step(0f, 1.2f, t) * Step(Film.Still, Film.Still - 0.25f, t) : t < Film.EyesOpen ? 0f : t < Film.Chase ? 0.05f * Step(Film.EyesOpen, Film.EyesOpen + 1f, t) : t < Film.Halt ? 0.08f : t < Film.Dark ? 0.10f : 0f;
            Bed(0f, Film.Dark, Wind, (t, s) => { int i = s < 0 ? 0 : 1; float n = Luck(); return w[i].On(n, 420f + 230f * Stage.Drift(t * 0.45f, 30 + i), 6f) * (0.7f + 0.5f * Stage.Drift(t * 0.6f, 40 + i)) + w2[i].On(n, 140f) * 0.8f; }, 0.1f);

            // 1. Two pairs of boots, from far off to right past the camera.
            for (int who = 0; who < 2; who++)
            {
                float pass = Film.Pass + who * 0.32f, x = who == 0 ? -1f : 1.15f;
                for (int k = 0; k < 40; k++) { float t = ((k * Mathf.PI + 1.9f) / 2.05f - who * 0.8f) / Fast; if (t < 0.7f || t > pass + 0.55f) continue; float d = Mathf.Abs(pass - t) * Fast; Boot(t, 0.95f / (0.9f + d * 0.30f) * Step(0.6f, 2.2f, t) * (t > pass ? Step(pass + 0.6f, pass, t) : 1f), Side(x, d), d < 9f); }
                Pant(2.2f, pass + 0.3f, t => 0.62f / (1f + Mathf.Abs(pass - t) * Fast * 0.32f) * Step(2f, 4f, t), Side(x, 2f) * 0.6f, 0.46f, who * 0.13f);
                var q = Near; Put(pass - 0.35f, 0.75f, 0.75f, t => q.On(Luck(), 300f + 1500f * Mathf.Exp(-Mathf.Pow((t - 0.35f) * 6f, 2f)), 1.1f) * Mathf.Exp(-Mathf.Pow((t - 0.36f) * 8f, 2f)), x * 0.7f, 0.2f);
            }
            float hum = 0f; Bed(1f, Film.Still, t => 0.09f * Step(1f, 6f, t) * Step(Film.Still, Film.Still - 0.2f, t), (t, s) => { hum += 36.7f / Rate / 2f; return Mathf.Sin(Tau * hum) + 0.4f * Mathf.Sin(Tau * hum * 2.02f + s); });

            // 2. A second of nothing. Then something breathes, and the lamps come on.
            Throat(Film.EyesOpen + 0.18f, 1.25f, 0.40f, 52f, -0.25f, 0.62f, 0.9f, 0.1f, 0.9f);
            foreach (var (lamp, at) in Film.Surge)
            {
                float near = lamp == 3 ? 1f : lamp == 4 ? 0.8f : lamp == 5 ? 0.62f : 0.5f, side = lamp % 2 == 1 ? 0.45f : -0.4f; Clang(at, 0.55f * near, 310f, 0.7f, side, 0.9f, 0.7f); Thud(at, 1.0f * near, 170f, 55f, 0.5f, 0.9f, side);
                var f = Above; Put(at + 0.02f, Film.Chase - at, 0.05f * near, t => (Hard(3f * Mathf.Sin(Tau * 100f * t)) + f.On(Hard(5f * Mathf.Sin(Tau * 100f * t)), 1800f) * 1.5f) * (t > 0.1f && t < 0.3f ? 0.2f : 1f) * Step(Film.Chase, Film.Chase - 0.3f, at + t), side, 0.1f);
            }
            Dead(); Shriek(Film.Chase - 0.55f, 0.57f, 0.85f); Strings(Film.EyesOpen + 0.3f, Film.Charge - Film.EyesOpen, 110f, 139f, k => 0.5f * k * Step(1f, 0.85f, k), 1400f); Strings(Film.Charge - 0.9f, Film.Chase - Film.Charge + 0.9f, 180f, 640f, k => 0.15f + 0.95f * k * k); Brass(Film.Charge, 2.6f, 0.42f, 36.7f);

            // 3. The chase, at 152 beats a minute.
            float beat = 60f / 152f; float[] bar = { 1f, 0f, 0.4f, 0.6f, 0f, 0.4f, 0.85f, 0.4f, 0.55f, 0f, 0.4f, 0.8f, 0f, 0.5f, 0.75f, 0.6f }; int n16 = 0;
            for (float t = Film.Chase; t < Film.Halt - 0.05f; t += beat * 0.25f, n16++) { float v = bar[n16 % 16]; if (v > 0f) Drum(t, 0.52f * v, n16 % 16 == 0 ? 48f : n16 % 4 == 3 ? 82f : 62f, (n16 % 3 - 1) * 0.35f); }
            { var f = Below; float turn = 0f; Put(Film.Chase, Film.Halt - Film.Chase, 0.30f, t => { int k = (int)(t / (beat * 0.5f)); float u = t - k * beat * 0.5f, p = 36.7f * new[] { 1f, 1f, 1f, 1.0595f, 1f, 1f, 1.189f, 1.0595f }[k % 8]; turn += p * 2f / Rate; return Hard(f.On(Saw(turn) + Saw(turn * 1.007f) + 0.6f * Saw(turn * 0.5f), 240f + 1400f * Mathf.Exp(-u * 16f), 1.4f) * 1.2f) * Mathf.Exp(-u * 3.5f); }, 0f, 0.1f); }
            Strings(Film.Chase, Film.Halt - Film.Chase, 294f, 880f, k => 0.35f + 0.65f * k); Brass(Film.Horde, 1.3f, 0.5f, 43.7f); Brass(Film.Chase, 1.8f, 0.42f, 36.7f);
            for (int who = 0; who < 2; who++) { for (float t = Film.Chase + who * 0.11f; t < Film.Halt + 0.75f; t += Mathf.PI / 2.05f / Fast) Boot(t, (t > Film.Horde && t < Film.Boots ? 0.18f : t > Film.Boots && t < Film.Gap ? 0.75f : 0.5f) * (t > Film.Halt ? 0.8f : 1f), who == 0 ? -0.3f : 0.3f, t < Film.Halt); Pant(Film.Chase, Film.Halt, t => t > Film.Horde && t < Film.Boots ? 0.05f : 0.26f, who == 0 ? -0.35f : 0.35f, 0.42f, who * 0.1f); }

            // 4. The dead end. The music runs out, and there is only breath and a heart.
            for (int who = 0; who < 2; who++) { var f = Near; float at = Film.Halt + 0.72f + who * 0.07f; Put(at, 0.5f, 0.5f, t => f.On(Luck() * (0.6f + 0.4f * Luck()), 1500f - 1300f * t, 0.9f) * Step(0f, 0.04f, t) * Mathf.Exp(-t * 6f), who == 0 ? -0.35f : 0.35f, 0.3f); for (int k = 0; k < 3; k++) Boot(at + 0.18f + k * 0.21f + who * 0.05f, 0.3f - k * 0.07f, who == 0 ? -0.3f : 0.3f, false); }
            Drum(Film.Halt, 0.8f, 41f); Brass(Film.Halt, 2.2f, 0.32f, 36.7f, -0.06f); Pant(Film.Halt + 0.7f, Film.Red, t => (t > Film.Above && t < Film.Look ? 0.05f : 0.34f) * (1f - 0.45f * Step(Film.Look, Film.Red, t)), -0.35f, 0.62f); Pant(Film.Halt + 0.8f, Film.Red, t => (t > Film.Above && t < Film.Look ? 0.05f : 0.32f) * (1f - 0.45f * Step(Film.Look, Film.Red, t)), 0.35f, 0.70f);
            Thud(Film.Wall + 0.95f, 0.9f, 90f, 34f, 1.6f, 0.8f); Brass(Film.Wall + 0.95f, 1.9f, 0.40f, 34.6f); // NO WAY OUT
            Strings(Film.Above, Film.Look - Film.Above, 220f, 233f, k => 0.38f * Mathf.Sin(k * Mathf.PI), 1500f); Thud(Film.Above, 0.6f, 70f, 30f, 1.4f, 0.8f);
            for (float t = Film.Look - 0.1f, gap = 0.86f; t < Film.Rush; t += gap) { gap = t < Film.Turn ? 0.86f : Mathf.Lerp(0.8f, 0.5f, Step(Film.Turn, Film.Rush, t)); float v = t < Film.Red - 0.1f ? 0.85f : 0.5f; Thud(t, v, 85f, 44f, 0.26f, 0.1f); Thud(t + 0.19f, v * 0.7f, 75f, 40f, 0.24f, 0.1f); }
            { float a = 0f; Bed(Film.Halt + 1f, Film.Dark, t => 0.08f * Step(Film.Halt + 1f, Film.Look, t) + 0.08f * Step(Film.Turn, Film.Dark, t), (t, s) => { a += 36.7f / Rate / 2f; return Hard(Mathf.Sin(Tau * a) * 1.4f) + 0.5f * Mathf.Sin(Tau * a * 1.503f + s) + 0.2f * Mathf.Sin(Tau * a * 4.02f + s * 2f) * (0.5f + 0.5f * Mathf.Sin(t * 2.1f)); }); }
            for (int who = 0; who < 2; who++) for (int k = 0; k < 3; k++) Boot(Film.Turn + 0.12f + k * 0.26f + who * 0.09f, 0.32f, who == 0 ? -0.3f : 0.3f, false); // they turn

            // 5. The rifles.
            Rack(Film.Red + 0.04f, -0.12f); Rack(Film.Blue + 0.04f, 0.12f);
            for (int who = 0; who < 2; who++) { var f = Near; float at = Film.Aim + 0.14f + who * 0.16f; Put(at, 0.4f, 0.30f, t => f.On(Luck(), 2400f, 0.7f) * Mathf.Sin(Mathf.PI * t / 0.4f) * (0.6f + 0.4f * Mathf.Sin(Tau * 31f * t)), who == 0 ? 0.3f : -0.3f); Clang(at + 0.40f, 0.30f, 1250f, 0.12f, who == 0 ? 0.3f : -0.3f, 0.3f); }

            // 6. Here they come: ever quicker, ever higher, and cut off.
            for (float t = Film.Aim, gap = beat; t < Film.Dark - 0.05f; t += gap) { gap = Mathf.Lerp(beat, beat * 0.25f, Step(Film.Aim, Film.Dark - 0.5f, t)); Drum(t, Mathf.Lerp(0.35f, 0.62f, Step(Film.Aim, Film.Dark, t)), 50f, Luck(-0.3f, 0.3f)); }
            Strings(Film.Aim, Film.Dark - Film.Aim, 147f, 1175f, k => 0.12f + 1.1f * k * k, 4200f); { var f = new[] { Near, Near }; Bed(Film.Rush - 0.6f, Film.Dark, t => 0.55f * Mathf.Pow(Mathf.Clamp01((t - Film.Rush + 0.6f) / (Film.Dark - Film.Rush + 0.6f)), 2.5f), (t, s) => f[s < 0 ? 0 : 1].On(Luck(), 500f + 5200f * Mathf.Pow(Mathf.Clamp01((t - Film.Rush + 0.6f) / 2.5f), 2f), 1.2f)); }
            Shriek(Film.Dark - 0.62f, 0.62f, 0.95f);
            for (int i = (int)(Film.Dark * Rate); i < (int)((Film.Dark + 0.012f) * Rate); i++) { float k = 1f - (i - Film.Dark * Rate) / (0.012f * Rate); left[i] *= k; right[i] *= k; hall[i] *= k; }

            // 7. ZOMBIE. SURVIVAL.
            { var f = Near; Put(Film.Zombie - 0.40f, 0.40f, 0.5f, t => f.On(Luck(), 300f + 3000f * t / 0.4f, 1f) * Mathf.Pow(t / 0.4f, 4f), 0f, 0.1f); }
            float z = Film.Zombie; Thud(z, 1.5f, 150f, 27f, 3.4f, 0.8f); Thud(z, 1f, 320f, 58f, 0.7f, 0.9f); Clang(z, 0.55f, 118f, 3f, -0.2f, 1f, 0.6f); Clang(z + 0.012f, 0.45f, 173f, 2.2f, 0.25f, 1f, 0.6f); Brass(z, 3.6f, 0.85f, 36.7f); Brass(z, 3.2f, 0.5f, 38.9f);
            { var f = Below; Put(z, 1.1f, 1f, t => f.On(Luck(), 300f + 5000f * Mathf.Exp(-t * 9f)) * Mathf.Exp(-t * 6f) * 1.3f, 0f, 0.8f); } Throat(z + 0.12f, 1.7f, 0.34f, 61f, -0.1f, 0.8f, 1f, 0.25f, 1f);
            foreach (float at in new[] { 0.42f, 0.58f }) { var f = Above; Put(z + at, 0.09f, 0.28f, t => f.On(Hard(8f * Mathf.Sin(Tau * 100f * t)) * Luck(0f, 1f), 1500f), 0.2f, 0.3f); } // the light behind it stutters
            float g = Film.Survival; { var f = Below; var h = Above; Put(g, 0.9f, 1.5f, t => Hard((f.On(Luck(), 260f + 9000f * Mathf.Exp(-t * 30f)) * 2.2f + h.On(Luck(), 3000f) * Mathf.Exp(-t * 90f)) * 1.6f) * Mathf.Exp(-t * 9f), 0f, 1f); } // a shot
            Thud(g, 1.4f, 210f, 33f, 2.4f, 0.8f); Clang(g + 0.01f, 0.7f, 236f, 2.4f, 0.1f, 1f, 1.1f); Brass(g, 3.4f, 0.75f, 36.7f); Brass(g, 3f, 0.38f, 55f); Clang(g + 0.62f, 0.10f, 2900f, 0.4f, 0.4f, 0.4f); Clang(g + 0.80f, 0.07f, 3300f, 0.3f, 0.5f, 0.4f); // and the case it leaves
            Throat(g + 1.5f, 1.5f, 0.13f, 57f, 0.5f, 0.6f, 0.9f, 0.1f, 1f); Throat(g + 2.2f, 1.4f, 0.10f, 74f, -0.6f, 0.7f, 0.9f, 0.1f, 1f);

            Echo();
        }

        /// <summary>What comes back off the walls. In the second of silence nothing does, and when the picture is cut off so is this.</summary>
        void Echo()
        {
            int[] size = { 1557, 1949, 2371, 2939, 3407, 4001, 4663, 5281 }; var lines = new float[8][]; var dull = new float[8]; for (int i = 0; i < 8; i++) lines[i] = new float[size[i]]; var at = new int[8]; var o = new float[8]; var cut = Above;
            for (int i = 0; i < All; i++)
            {
                float t = i / (float)Rate, sum = 0f, v = cut.On(hall[i], 90f) * 0.35f; for (int k = 0; k < 8; k++) { dull[k] += (lines[k][at[k]] - dull[k]) * 0.36f; o[k] = dull[k]; sum += o[k]; }
                float hold = t < Film.Still ? 0.8f : t < Film.EyesOpen ? 0.4f : t > Film.Dark && t < Film.Zombie - 0.05f ? 0.25f : t > Film.Dark ? 0.9f : 0.82f; for (int k = 0; k < 8; k++) { lines[k][at[k]] = v + (o[k] - sum * 0.25f) * hold; at[k] = (at[k] + 1) % size[k]; }
                left[i] += o[0] - o[2] + o[4] - o[6]; right[i] += o[1] - o[3] + o[5] - o[7];
            }
        }

        /// <summary>Left and right, turn about.</summary>
        float[] Mixed()
        {
            float gain = 1f, push = 1.7f; Sieve[] deep = { Below, Below }, floor = { Above, Above }; var both = new float[All * 2];
            for (int i = 0; i < All; i++)
            {
                float t = i / (float)Rate, l = floor[0].On(left[i], 32f), r = floor[1].On(right[i], 32f); l = (l - 0.5f * deep[0].On(l, 95f)) * push; r = (r - 0.5f * deep[1].On(r, 95f)) * push; float top = Mathf.Max(Mathf.Abs(l), Mathf.Abs(r)) * gain; // turned down in time when it gets too loud
                gain = top > 0.8f ? gain * (1f - 0.02f * Mathf.Min(1f, top - 0.8f)) : gain + (1f - gain) * 0.00004f; float fade = Step(Film.End, Film.End - 1.6f, t);
                both[i * 2] = Hard(l * gain) * 0.717f * fade; both[i * 2 + 1] = Hard(r * gain) * 0.717f * fade;
            }
            return both;
        }
    }
}
