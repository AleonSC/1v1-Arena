using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// What a fighter's energy looks like: ink and light, drawn with SunderStorm. What burns round a body depends only on the state of
    /// the fight, and tilts and turns with that body; a Bang is something that went off and is over in a moment. It all stays close to the fighters, so that both can be seen.
    /// </summary>
    public sealed partial class SunderView
    {
        enum Act { Star, Boom, Wave, Ring, Splash, Slash, Wake }
        /// <summary>Way: what it lies across; nought: it faces you. Age below nought: it is still to come.</summary>
        struct Bang { public Act Act; public int Ink; public Vector3 At, Way; public float Size, To, Age, Life, Seed; }

        readonly Bang[] bangs = new Bang[140];
        int nextBang;

        /// <summary>Each from 0 to 1, and never at once: how full the bar is, gathering, flying fast, the guard, what is pushing on it, and how strong it all shines.</summary>
        readonly float[] ki = new float[2], gather = new float[2], rush = new float[2], guard = new float[2], pressed = new float[2], power = new float[2];
        readonly Vector3[] energyAt = new Vector3[2];

        // ---------------------------------------------------------------- small help

        static float Sat(float x) => Mathf.Clamp01(x);
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float Rnd(float k) { float s = Mathf.Sin(k * 127.1f + 11.7f) * 437.5453f; return s - Mathf.Floor(s); }
        static Vector3 Ball(float z) { float y = Rnd(z + 0.37f) * 2f - 1f, a = Rnd(z) * 6.283f, r = Mathf.Sqrt(1f - y * y); return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
        static Vector4 K(float a = 0f, float b = 0f, float c = 0f, float d = 0f) => new Vector4(a, b, c, d);
        static void Sides(Vector3 way, out Vector3 x, out Vector3 y) { x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f * way.magnitude ? Vector3.up : Vector3.right).normalized; y = Vector3.Cross(x, way).normalized; }
        /// <summary>It is drawn anew so many times a second.</summary>
        float Step(float often) => Mathf.Floor(Mathf.Repeat(time, 600f) * often);
        /// <summary>Something that comes again and again: u is how far it is this time, and the result tells this time from the others.</summary>
        float Again(int k, float life, out float u) { float c = Mathf.Repeat(time, 600f) / life + Rnd(k + 4), n = Mathf.Floor(c); u = c - n; return k * 5.1f + n * 2.7f; }

        void Set(Act act, Vector3 at, Vector3 way, int ink, float size, float to, float life, float wait = 0f)
        {
            bangs[nextBang++ % bangs.Length] = new Bang { Act = act, At = at, Way = way, Ink = ink, Size = size, To = to, Life = life, Age = -wait, Seed = Mathf.Floor(Random.value * 90f) };
        }

        void Star(Vector3 at, int ink, float size, float life = 0.26f) => Set(Act.Star, at, default, ink, size, 0f, life);
        void Boom(Vector3 at, int ink, float size, float life = 1.25f) => Set(Act.Boom, at, default, ink, size, 0f, life);
        /// <summary>A thin ring of light.</summary>
        void Wave(Vector3 at, Vector3 way, int ink, float from, float to, float life, float wait = 0f) => Set(Act.Wave, at, way, ink, from, to, life, wait);

        void TickStorm(Duel d, float dt)
        {
            for (int i = 0; i < bangs.Length; i++) if (bangs[i].Life > 0f && (bangs[i].Age += dt) >= bangs[i].Life) bangs[i].Life = 0f;
            for (int i = 0; i < 2; i++)
            {
                var f = d.P[i];
                bool gone = f.Hidden || f.St == St.Ko, fast = f.St == St.Dash || f.St == St.Rush || f.St == St.Chase;
                ki[i] = Mathf.Lerp(ki[i], gone ? 0f : f.Energy / Rules.Full, 0.12f);
                gather[i] = Mathf.Lerp(gather[i], !gone && f.St == St.Gather && f.F > 3 ? 1f : 0f, 0.13f);
                rush[i] = Mathf.Lerp(rush[i], !gone && fast ? Sat(f.Vel.magnitude / 26f) : 0f, 0.2f);
                guard[i] = Mathf.Lerp(guard[i], !gone && f.St == St.Guard ? 1f : 0f, 0.3f);
                pressed[i] = Mathf.Max(0f, pressed[i] - pressed[i] * 0.10f - 0.004f);

                float want = 0.06f + 0.5f * ki[i];
                energyAt[i] = f.Heart - Figures[i].Up * 0.9f;
                if (gather[i] > 0.1f) want = Mathf.Max(want, 0.85f * gather[i]);
                if (rush[i] > 0.1f) { want = Mathf.Max(want, 0.7f * rush[i]); energyAt[i] = f.Heart + f.Vel.normalized * 0.9f; }
                if (guard[i] > 0.1f) { want = Mathf.Max(want, 0.3f * guard[i] + 0.7f * pressed[i]); energyAt[i] = f.Heart + f.Face * 1.05f; }
                if (f.St == St.Aim || f.St == St.Smash && f.Dur == 0) { want = Mathf.Max(want, 0.25f + 0.75f * f.Charge); energyAt[i] = f.St == St.Aim ? Palm(i) : Figures[i].Hand(0); }
                if (d.Beaming(i)) { want = 1f; energyAt[i] = d.Mouth(i); }
                if (f.St == St.Ascend) want = f.F < Rules.AscendAt ? 0.15f + 0.6f * f.F / Rules.AscendAt : 1f;
                if (f.St == St.Unleash) want = 0.9f;
                power[i] = Mathf.Lerp(power[i], gone ? 0f : want, 0.25f);

                if (rush[i] > 0.6f && d.Tick % 2 == 0 && d.Under(f.Pos, 2.6f) is float under && under < 2.6f) Set(Act.Wake, f.Pos + Vector3.down * (under - 0.03f), f.Vel.normalized, SunderStorm.Pale, 1f, 0f, 0.7f);
            }
        }

        // ---------------------------------------------------------------- all of it, from the back to the front

        void DrawStorm(Duel d, float t)
        {
            for (int i = 0; i < 2; i++)
            {
                var ink = SunderLook.Of(i, Figures[i].Paint);
                SunderLook.Ink(i, ink.Hot, ink.Mid, ink.Low, ink.Halo);
                SunderLook.Ink(SunderStorm.Bolt + i, ink.Hot, ink.Bolt, ink.Mid, ink.Halo);
                Vector3 at = energyAt[i]; float how = Figures[i].Shown ? power[i] : 0f;
                if (d.Zone == i) { at = d.ZoneAt + Vector3.up * 2f; how = i == 0 && d.ZoneT < Rules.EruptAt ? 0.4f : 1f; }
                SunderLook.Blast[i] = new Vector4(at.x, at.y, at.z, how * 0.8f);
                SunderLook.Flare[i] = SunderLook.Linear(ink.Flare, 1f);
                Vector3 h = Figures[i].Heart;
                SunderLook.Heart[i] = new Vector4(h.x, h.y, h.z, d.Star < 0 && !d.Over && !d.Locked ? 1f : 0f);
                Figures[i].Energy = at; Figures[i].Power = how;
            }
            SunderLook.Ink(SunderStorm.Pale, Color.white, new Color(0.72f, 0.74f, 0.86f), new Color(0.34f, 0.36f, 0.52f), new Color(0.45f, 0.42f, 0.62f));
            SunderLook.Ink(SunderStorm.White, Color.white, Color.white, new Color(0.7f, 0.7f, 0.8f), new Color(0.6f, 0.55f, 0.9f));

            storm.Begin();
            DrawBooms(t);
            if (d.Zone >= 0) { if (d.Zone == 0) Fire(d, t); else Pool(d, t); }
            for (int i = 0; i < 2; i++)
            {
                if (!Figures[i].Shown) continue;
                DrawKi(d, i); DrawRush(d, i); DrawGather(d, i); DrawRise(d, i, t); DrawFlung(d, i);
                DrawGuard(d, i); DrawPalm(d, i, t); DrawTop(d, i);
            }
            DrawBolts(d, t);
            DrawBeams(d);
            DrawBangs(t);
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = sparks[i];
                if (s.Life <= 0f) continue;
                float left = 1f - s.Age / s.Life, speed = Mathf.Max(0.01f, s.Way.magnitude);
                var at = s.At + s.Way * (t * Rules.Frame);
                storm.Along(SunderStorm.Streak, s.Ink, at - s.Way * (Mathf.Clamp(speed * 0.05f, 0.10f, 0.9f) / speed), at, s.Size * (0.35f + 0.5f * left), K(1f), 0f, Sat(left * 2.5f));
            }
            storm.End();
        }

        // ---------------------------------------------------------------- what goes off

        /// <summary>Splashes all round a point: flat in the picture, or round `way` and pulled along it by `back`.</summary>
        void Jets(Vector3 at, Vector3 way, int n, float from, float length, float wide, float seed, int ink, float back = 0f, float full = 1f, float behind = 0f)
        {
            bool flat = way.sqrMagnitude < 0.01f;
            Vector3 x = default, y = default;
            if (!flat) Sides(way, out x, out y);
            for (int k = 0; k < n; k++)
            {
                float z = k * 3.1f + seed * 17f, a = (k + 0.7f * Rnd(z)) / n * 6.283f, l = length * (0.45f + 0.9f * Rnd(z + 2f)), w = wide * (0.6f + 0.6f * Rnd(z + 3f));
                if (l < 0.02f) continue;
                var shape = K(l / w);
                if (flat) { storm.Ray(SunderStorm.Jet, ink, at, a, from, l, w, shape, Rnd(z + 4f) * 5f, full, behind); continue; }
                var o = x * Mathf.Cos(a) + y * Mathf.Sin(a);
                var v = (o + way * (back * (0.6f + 0.8f * Rnd(z + 1f)))).normalized;
                storm.Along(SunderStorm.Jet, ink, at + o * from, at + o * from + v * l, w, shape, Rnd(z + 4f) * 5f, full, behind);
            }
        }

        /// <summary>Explosions are behind whoever stands in them.</summary>
        void DrawBooms(float t)
        {
            for (int i = 0; i < bangs.Length; i++)
            {
                var b = bangs[i];
                float age = b.Age + t * Rules.Frame;
                if (b.Act != Act.Boom || b.Life <= 0f || age < 0f || age >= b.Life) continue;
                float u = age / b.Life, open = 1f - Mathf.Exp(-age * 8f), thin = (1f - u) * (1f - u), size = b.Size;
                for (int k = 0; k < 3; k++)
                    storm.Facing(SunderStorm.Ink, b.Ink, b.At, size * (1.5f + 0.2f * k) * (0.4f + 0.8f * open), K(0.66f, 0.4f + 2.1f * k + age * (k == 1 ? -1.5f : 2f), 0.9f * (1f - u) + 0.05f, 0.25f * thin + 0.002f), k + 1 + Step(6f), 1f, 0.9f, 0.2f, -0.1f);
                Jets(b.At, default, 13, size * 0.55f * open, size * 1.5f * open * thin, size * 0.22f * thin + 0.01f, b.Seed + 8f, b.Ink, 0f, 1f, 0.8f);
                storm.Facing(SunderStorm.Boom, b.Ink, b.At, size * 1.35f * (0.25f + 0.75f * open + 0.12f * u), K(0.72f, u), b.Seed, 1f, 0.7f);
                if (age < 0.22f) storm.Facing(SunderStorm.Burst, b.Ink, b.At, size * 1.9f, K(1f - age * 3.4f), b.Seed + 2f, 1f, 0.6f);
                storm.Facing(SunderStorm.Cut, b.Ink, b.At, size * (0.5f + 1.15f * open), K(0.9f, 0f, 3.1f, 0.045f * thin), 0f, 1f - u, 0.5f);
                storm.Across(SunderStorm.Cut, b.Ink, b.At, Vector3.up, size * (0.5f + 1.5f * open), K(0.9f, 0f, 3.1f, 0.05f * thin), 0f, 1f - u);
                storm.Facing(SunderStorm.Arc, b.Ink, b.At, size * (0.9f + 0.7f * open), K(0.72f, 0.28f, 0.011f, 0.7f * (1f - u)), b.Seed, 1f - u);
                for (int k = 0; k < 22; k++)
                {
                    float z = b.Seed * 41f + k;
                    var o = Ball(z); var p = b.At + o * (size * (0.4f + 2.2f * open * (0.35f + 0.65f * Rnd(z + 1f))));
                    storm.Along(SunderStorm.Streak, b.Ink, p, p + o * (size * 0.5f * thin * (0.3f + Rnd(z + 2f))), 0.022f * size, K(1f));
                }
            }
        }

        void DrawBangs(float t)
        {
            for (int i = 0; i < bangs.Length; i++)
            {
                var b = bangs[i];
                float age = b.Age + t * Rules.Frame;
                if (b.Act == Act.Boom || b.Life <= 0f || age < 0f || age >= b.Life) continue;
                float u = age / b.Life, out_ = 1f - (1f - u) * (1f - u) * (1f - u), size = b.Size;
                switch (b.Act)
                {
                    case Act.Star: // ink, white heat and a torn ring
                        Jets(b.At, default, 8, size * (0.3f + 0.5f * out_), size * 1.25f * (1f - u), size * 0.24f * (1f - u) + 0.01f, b.Seed + 3f, b.Ink, 0f, 1f, 0.3f);
                        storm.Facing(SunderStorm.Burst, b.Ink, b.At, size * 1.5f * (1f - 0.5f * u) * (0.9f + 0.2f * Rnd(Step(12f))), K(1f - u * 0.6f), b.Seed, 1f, 0.3f); // whoever struck the blow stays in front of it
                        storm.Facing(SunderStorm.Cut, b.Ink, b.At, size * (0.6f + 1.5f * out_), K(0.84f, b.Seed * 2f + u * 3f, 2.4f, 0.07f * (1f - u)), 0f, 1f - u * u, -0.5f);
                        for (int k = 0; k < 10; k++)
                        {
                            float z = b.Seed * 23f + k;
                            storm.Ray(SunderStorm.Streak, b.Ink, b.At, Rnd(z) * 6.283f, size * (0.5f + 2.4f * out_ * (0.4f + 0.6f * Rnd(z + 1f))), size * (0.3f + 0.7f * Rnd(z + 2f)) * (1f - u), 0.03f * size, K(1f), 0f, 1f, -0.5f);
                        }
                        break;
                    case Act.Wave:
                    {
                        float r = Mathf.Lerp(size, b.To, out_) / 0.86f;
                        var k = K(0.86f, b.Seed + age * 3f, 3.1f, 0.07f * (1f - u));
                        if (b.Way.sqrMagnitude > 0.01f) storm.Across(SunderStorm.Cut, b.Ink, b.At, b.Way, r, k, 0f, 1f - u * u); else storm.Facing(SunderStorm.Cut, b.Ink, b.At, r, k, 0f, 1f - u * u);
                        break;
                    }
                    case Act.Ring: // the same, but painted
                    {
                        float r = Mathf.Lerp(size, b.To, out_) / 0.74f;
                        var k = K(0.74f, b.Seed + age, 3f, 0.10f * (1f - u) + 0.01f);
                        if (b.Way.sqrMagnitude > 0.01f) storm.Across(SunderStorm.Ring, b.Ink, b.At, b.Way, r, k, b.Seed, 1f - u); else storm.Facing(SunderStorm.Ring, b.Ink, b.At, r, k, b.Seed, 1f - u, 0.4f);
                        break;
                    }
                    case Act.Splash:
                        Jets(b.At, b.Way, 11, b.To + size * 0.5f * out_, size * Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 0.9f + 0.25f)), size * 0.17f * (1f - u * 0.6f), b.Seed, b.Ink, b.Way.y > 0.7f ? 1.3f : 0.7f);
                        break;
                    case Act.Slash: // where a fist went
                    {
                        float way = b.Seed % 2f < 1f ? 1f : -1f, at = way * (-2.4f + 2.2f * Ease(u * 2.2f));
                        storm.Facing(SunderStorm.Ink, b.Ink, b.At, size * 1.13f, K(0.66f, at, 1.15f * (1f - u * 0.6f), 0.28f * (1f - u)), b.Seed, 1f, 0.3f, 0.2f * way, 0.2f);
                        storm.Facing(SunderStorm.Cut, b.Ink, b.At, size, K(0.66f, at, 0.95f * (1f - u * 0.5f), 0.15f * (1f - u)), 0f, 1f, -0.3f, 0.2f * way, 0.2f);
                        break;
                    }
                    case Act.Wake: // dust, cut open
                        var side = new Vector3(b.Way.z, 0f, -b.Way.x).normalized;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float l = (0.9f + 1.1f * Rnd(b.Seed + s)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 0.12f + u * 1.1f)) * (1f - u * 0.4f), w = 0.24f * (1f - u * 0.5f);
                            var p = b.At + side * (s * (0.35f + 1.3f * u));
                            if (l > 0.05f) storm.Along(SunderStorm.Jet, b.Ink, p, p + side * (s * l * 0.75f) + Vector3.up * l, w, K(l / w), Rnd(b.Seed + 1f) * 5f);
                        }
                        break;
                }
            }
        }

        // ---------------------------------------------------------------- round a body

        /// <summary>What burns round a fighter all the time: the fuller the bar, the taller, the wilder and the brighter. Nearly empty, it can be seen through. Where a move has a fire of its own, that one takes over.</summary>
        void DrawKi(Duel d, int i)
        {
            var f = d.P[i];
            float k = ki[i] * (1f - Sat(gather[i] * 2f)) * (1f - Sat(rush[i] * 1.2f)) * (f.St == St.Ascend || f.Helpless ? 0.35f : 1f);
            if (k < 0.02f) return;
            Vector3 h = Figures[i].Heart, up = Figures[i].Up; var body = Figures[i].Body; // it leans with the body, whichever way that flies
            float beat = 0.5f + 0.5f * Mathf.Sin(time * (3f + 8f * ki[i])), faint = k < 0.3f ? 0.45f + 0.55f * Rnd(Step(12f) + 3f) * (1f - k) + k : 1f;
            float high = (0.98f + 1.0f * k) * (1f + 0.05f * k * beat), wide = (0.90f + 0.54f * k) * (1f + 0.05f * k * beat), more = Sat((k - 0.40f) / 0.35f), glass = 1f - Ease((k - 0.15f) / 0.7f), solid = 0.22f + 0.78f * Ease(k / 0.85f);
            var root = h - up * (1.38f + 0.12f * k);
            if (more > 0f) storm.Along(SunderStorm.Aura, i, root, root + up * (high * 2.32f), wide * 1.38f * (0.75f + 0.25f * more), K(i, 1f, glass), 5f, more * 0.9f * solid, 0.9f);
            storm.Along(SunderStorm.Aura, i, root, root + up * (high * 2f), wide, K(i, 0.25f + 0.75f * k, glass), 1f, solid * faint, 0.8f);
            for (int j = 0, n = Mathf.RoundToInt(4f + 34f * k); j < n; j++)
            {
                float z = Again(j, 0.35f + 0.35f * Rnd(j), out float u), a = Rnd(z) * 6.283f, r = 0.35f + 0.75f * Rnd(z + 1f) * (0.6f + 0.6f * k);
                var p = h + body * new Vector3(Mathf.Cos(a) * r, -1.3f + (1.6f + 2f * k) * u, Mathf.Sin(a) * r);
                storm.Along(SunderStorm.Streak, i, p, p + up * ((0.12f + 0.6f * Rnd(z + 2f)) * (0.4f + k)), 0.008f + 0.02f * Mathf.Pow(Rnd(z + 3f), 3f), K(1f), 0f, Mathf.Sin(Mathf.PI * u) * (0.4f + 0.6f * k));
            }
            float bolts = Sat((k - 0.45f) / 0.3f), blaze = Sat((k - 0.72f) / 0.2f), brim = Sat((k - 0.93f) / 0.06f);
            if (bolts > 0f) storm.Facing(SunderStorm.Arc, i, h, 1.25f + 0.25f * k, K(0.70f, 0.40f, 0.010f, 0.12f + 0.34f * bolts), 2f, bolts, -0.4f);
            if (brim > 0f)
            {
                storm.Facing(SunderStorm.Arc, i, h + up * 0.15f, 2f, K(0.72f, 0.26f, 0.010f, 0.62f), 5f, brim);
                float u = Mathf.Repeat(time * 0.9f, 1f); storm.Facing(SunderStorm.Cut, i, h, 0.9f + 1.3f * u, K(0.84f, time * 2f, 2.6f, 0.05f * (1f - u)), 0f, brim * (1f - u));
            }
            if (blaze > 0f) { Orbit(i, h, -0.55f, 1.05f, 0.36f, 0f, 5f, 1, 1.1f * blaze, 0.11f * blaze, 0.045f * blaze + 0.001f, 1f); Orbit(i, h, 0.35f, 1f, -0.44f, 2.5f, -4.4f, 2, 1.1f * blaze, 0.11f * blaze, 0.045f * blaze + 0.001f, 1f); }
        }

        /// <summary>A stroke of ink and a cut of light that fly round the body and tilt with it, so that half of each goes behind it.</summary>
        void Orbit(int i, Vector3 h, float y, float r, float tip, float at, float speed, int seed, float span, float thick, float cut, float full)
        {
            var body = Figures[i].Body; Vector3 x = body * new Vector3(r * 1.4f, tip * r, 0f), z = body * new Vector3(0f, Mathf.Abs(tip) * r, r * 1.4f), up = body * Vector3.up, m = h + up * y;
            float a = at + time * speed;
            storm.Card(SunderStorm.Ink, i, m, x, z, K(0.70f, a, span, thick), seed + Step(5f) * 0.1f, full);
            storm.Card(SunderStorm.Cut, i, m + up * 0.04f, x, z, K(0.66f, a + 0.15f * Mathf.Sign(speed), span * 1.05f, cut), 0f, full);
        }

        void DrawGather(Duel d, int i)
        {
            var f = d.P[i];
            float g = gather[i];
            if (f.St == St.Ascend) g = Mathf.Max(g, f.F < Rules.AscendAt ? 0.42f * Ease(f.F / 30f) : 1f - Ease((f.F - Rules.AscendLast + 30f) / 30f));
            if (g < 0.03f) return;
            const float often = 0.97f;
            Vector3 me = Figures[i].Heart, up = Figures[i].Up; var body = Figures[i].Body; float under = d.Under(f.Pos, 6f); bool low = under < 6f; var foot = low ? new Vector3(me.x, f.Pos.y - under + 0.05f, me.z) : me - up * 1.25f;
            var lies = low ? Quaternion.identity : body; // on the stone below, or hanging under its feet
            float beat = Mathf.Repeat(time, often) / often, kick = 1f - beat, near = low ? 1f - Sat((under - 1f) / 5f) * 0.6f : 0.6f;
            void Flat(int kind, float r, Vector4 k, float seed, float full, float y) => storm.Card(kind, i, foot + lies * new Vector3(0f, y, 0f), lies * new Vector3(r, 0f, 0f), lies * new Vector3(0f, 0f, r), k, seed, full);
            Flat(SunderStorm.Ring, 2.3f * (0.5f + 0.5f * g), K(0.74f, time * 0.9f, 2.9f, 0.10f), 3f + Step(8f) * 0.37f, g * near, 0f);
            Flat(SunderStorm.Arc, 1.9f * (0.6f + 0.4f * g), K(0.76f, 0.2f, 0.016f, 0.8f), 4f, g * near, 0.02f);
            Flat(SunderStorm.Cut, 1.2f + 1.8f * (1f - kick * kick), K(0.86f, time, 3.1f, 0.05f), 0f, g * kick * near, 0.03f);
            if (low)
                for (int k = 0; k < 20; k++)
                {
                    float z = k * 3.1f + Mathf.Floor(time / often) * 7f, a = (k + Rnd(z)) / 20f * 6.283f, r = 1f + 0.6f * beat + 0.3f * Rnd(z + 1f), l = (0.5f + 0.8f * Rnd(z + 2f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, beat * 1.3f + 0.12f)) * g * near;
                    var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var p = foot + o * r;
                    if (l > 0.05f) storm.Along(SunderStorm.Jet, i, p, p + o * (l * 0.35f) + Vector3.up * l, 0.17f, K(l / 0.17f), Rnd(z + 3f) * 5f);
                }
            float tall = 2.05f * (0.45f + 0.55f * g) * (1f + 0.10f * kick), wide = 1.75f * (0.6f + 0.4f * g) * (1f + 0.06f * kick);
            var root = me - up * 1.45f;
            storm.Along(SunderStorm.Aura, i, root, root + up * (tall * 2.24f), wide * 1.35f, K(i, 1f), 5f, g * 0.9f, 0.9f);
            storm.Along(SunderStorm.Aura, i, root, root + up * (tall * 1.72f), wide, K(i, 0.7f), 1f, g, 0.8f);
            for (int k = 0; k < 36; k++)
            {
                float z = Again(k, 0.25f + 0.3f * Rnd(k), out float u), a = Rnd(z) * 6.283f, r = 0.7f + 1.1f * Rnd(z + 1f);
                var p = root + body * new Vector3(Mathf.Cos(a) * r, 0.2f + 4.2f * u, Mathf.Sin(a) * r);
                storm.Along(SunderStorm.Streak, i, p, p + up * (0.4f + 1.5f * Rnd(z + 2f)), 0.010f + 0.025f * Mathf.Pow(Rnd(z + 3f), 3f), K(1f), 0f, Mathf.Sin(Mathf.PI * u) * g * 0.85f);
            }
            for (int k = 0; k < 26; k++) // splinters that rise
            {
                float z = Again(k + 50, 1.6f + 1.6f * Rnd(k), out float u), a = Rnd(z) * 6.283f, r = 1.1f + 1.1f * Rnd(z + 1f), size = (0.05f + 0.19f * Mathf.Pow(Rnd(z + 3f), 2f)) * Mathf.Min(1f, u * 8f) * Mathf.Min(1f, (1f - u) * 5f) * g, turn = time * (Rnd(z + 4f) - 0.5f) * 5f + z;
                storm.Facing(SunderStorm.Chip, i, foot + lies * new Vector3(Mathf.Cos(a) * r, 4.2f * u * (0.5f + 0.7f * Rnd(z + 2f)), Mathf.Sin(a) * r), size, K(-1.57f - turn), Mathf.Floor(Rnd(z + 5f) * 50f), 1f, 0f, 0f, 0f, turn);
            }
            float s = 1.3f - 0.3f * g, t2 = Mathf.Sin(time * 2f) * 0.12f;
            Orbit(i, me, -0.8f + t2, 1.5f * s, 0.38f, 0f, 5.2f, 1, 1.2f, i == 1 ? 0.12f : 0.16f, 0.05f, Sat(g * 2f));
            Orbit(i, me, -0.1f - t2, 1.35f * s, -0.52f, 2f, -4.4f, 2, 1.2f, i == 1 ? 0.12f : 0.16f, 0.05f, Sat(g * 2f));
            Orbit(i, me, 0.6f + t2, 1.5f * s, 0.46f, 4f, 4.8f, 3, 1.2f, i == 1 ? 0.12f : 0.16f, 0.05f, Sat(g * 2f));
            storm.Facing(SunderStorm.Arc, i, me, 1.75f, K(0.70f, 0.42f, 0.010f, 0.36f + 0.4f * kick), 2f, g, -0.45f);
        }

        /// <summary>Flying fast: a cone of fire that it pushes ahead of itself and trails behind.</summary>
        void DrawRush(Duel d, int i)
        {
            float v = rush[i];
            var speed = d.P[i].Vel;
            if (v < 0.05f || speed.sqrMagnitude < 4f) return;
            Vector3 way = speed.normalized, h = Figures[i].Heart, back = (Vector3.up * 0.07f - way).normalized;
            Sides(way, out var x, out var y);
            for (int k = 0; k < 4; k++)
            {
                float a = 0.5f + k * 1.7f + time * 1.5f, l = (3.3f + Rnd(k)) * v, w = 0.20f + 0.08f * Rnd(k + 7);
                var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); var p = h + o * 0.72f + way * 0.5f;
                storm.Along(SunderStorm.Jet, i, p, p + (back + o * 0.10f) * l, w, K(l / w), a - time * 1.5f, v);
            }
            float L = 5.4f * (0.3f + 0.7f * v); var nose = h + way * 1.5f;
            storm.Along(SunderStorm.Aura, i, nose, nose + back * L, 1.25f, K(i, 1f), 3f, v * 0.95f, 0.5f);
            for (int k = 0; k < 34; k++)
            {
                float z = Again(k, 0.16f + 0.16f * Rnd(k), out float u), a = Rnd(z) * 6.283f, r = 0.9f + 1.5f * Rnd(z + 1f);
                var p = h + way * (4.5f - 10f * u) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
                storm.Along(SunderStorm.Streak, i, p, p - way * (0.8f + 2f * Rnd(z + 2f)), 0.010f + 0.026f * Mathf.Pow(Rnd(z + 3f), 3f), K(1f), 0f, Mathf.Sin(Mathf.PI * u) * v * 0.85f);
            }
            for (int k = 0; k < 4; k++) { float u = Mathf.Repeat(time * 2.3f + k * 0.25f, 1f); storm.Across(SunderStorm.Cut, i, h + way * (1.7f - 4.4f * u), way, 0.35f + 1.35f * Mathf.Sqrt(u), K(0.82f, k * 2.1f + time * 7f, 1.5f, 0.09f * (1f - u)), 0f, v * (1f - u)); } // the air it pushes aside
            for (int k = 0; k < 2; k++) storm.Across(SunderStorm.Cut, i, h + way * 1.25f, way, 0.95f, K(0.74f, k * 3.1f + time * 9f, 0.9f, 0.10f), 0f, v);
        }

        /// <summary>Going up a form: everything is drawn in, until it breaks open.</summary>
        void DrawRise(Duel d, int i, float t)
        {
            var f = d.P[i];
            if (f.St != St.Ascend || f.F >= Rules.AscendAt) return;
            float a = (f.F + t) / Rules.AscendAt, curl = Ease(a * 3f), press = a * a; var h = Figures[i].Heart;
            for (int k = 0; k < 3; k++) storm.Facing(SunderStorm.Ink, i, h, (2.7f + 0.15f * k) * (1f - 0.42f * press), K(0.66f, 0.4f + 2.1f * k + time * (k == 1 ? -1.3f : 1.6f), 0.95f * curl, 0.12f + 0.16f * press), k + 1 + Step(5f) * 0.13f, curl, 0.9f);
            Inward(h, 40, 3f, i, curl);
            storm.Facing(SunderStorm.Arc, i, h, 1.35f, K(0.70f, 0.46f, 0.012f, 0.25f + 0.7f * press), 2f, curl, -0.4f);
            storm.Facing(SunderStorm.Arc, i, h, 2.1f, K(0.72f, 0.24f, 0.010f, 0.5f * press), 3f, curl);
            for (int k = 0; k < 2; k++) { float u = Mathf.Repeat(time * 2.6f + k * 0.5f, 1f); storm.Facing(SunderStorm.Cut, i, h, 2.6f - 1.9f * u, K(0.84f, k * 2f + time * 3f, 2.2f, 0.05f * u + 0.004f), 0f, u * curl); }
        }

        /// <summary>Light that is drawn in from all round.</summary>
        void Inward(Vector3 at, int n, float from, int ink, float full)
        {
            for (int k = 0; k < n; k++)
            {
                float z = Again(k, 0.25f + 0.3f * Rnd(k + 3), out float u);
                var o = Ball(z); var p = at + o * (from * (1f - u) + 0.35f);
                storm.Along(SunderStorm.Streak, ink, p + o * ((0.25f + 0.5f * Rnd(z + 2f)) * from * 0.35f), p, 0.010f + 0.024f * Mathf.Pow(Rnd(z + 3f), 3f), K(1f), 0f, Mathf.Sin(Mathf.PI * u) * full);
            }
        }

        /// <summary>Thrown through the air: a tail in the colours of whoever did it.</summary>
        void DrawFlung(Duel d, int i)
        {
            var f = d.P[i];
            float speed = f.Vel.magnitude;
            if (f.St != St.Flung && f.St != St.Ko || speed < 10f) return;
            float how = Sat((speed - 10f) / 16f), l = 1f + 4.5f * how; Vector3 way = f.Vel / speed, h = Figures[i].Heart;
            storm.Along(SunderStorm.Jet, 1 - i, h + way * 0.7f, h - way * l, 0.8f * how + 0.02f, K(l / 0.8f), 4f, how, 0.5f);
            for (int k = 0; k < 3; k++) { float u = Mathf.Repeat(time * 3f + k / 3f, 1f); storm.Across(SunderStorm.Cut, 1 - i, h - way * (l * u), way, 0.6f + 0.9f * u, K(0.84f, k * 2f + time * 4f, 2.4f, 0.07f * (1f - u)), 0f, how * (1f - u)); }
        }

        void DrawGuard(Duel d, int i)
        {
            var f = d.P[i];
            float g = guard[i], hit = pressed[i];
            Vector3 h = Figures[i].Heart, front = Figures[i].Front;
            if (g > 0.03f)
            {
                Vector3 y = Figures[i].Up, x = Vector3.Cross(front, y), pane = h + front * 1.05f + y * 0.1f;
                float size = 1.62f * g * (1f + 0.07f * hit);
                if (hit > 0.05f) { storm.Facing(SunderStorm.Burst, 1 - i, pane + front * 0.25f, 2.3f * hit * (0.88f + 0.24f * Rnd(Step(12f))), K(1f), 2f, 1f, 0.1f); Jets(pane, -front, 12, 0.85f, 1.5f * hit, 0.30f * hit + 0.01f, Step(6f), 1 - i, 0.9f, g); }
                storm.Card(SunderStorm.Shield, i, pane, x * size, y * size, K(0.9f * hit, Mathf.Repeat(time * 2.2f, 1f)), 0f, g * 0.9f);
                for (int k = 0; k < 3; k++) storm.Card(SunderStorm.Cut, i, pane + front * 0.12f, x * (size * 1.22f), y * (size * 1.22f), K(0.80f, k * 2.2f + time * (k == 2 ? -1.6f : 2.1f), 0.8f - 0.15f * (k % 2), 0.030f + 0.03f * hit), 0f, g);
                storm.Card(SunderStorm.Arc, i, pane, x * (size * 1.5f), y * (size * 1.5f), K(0.72f, 0.16f, 0.012f, 0.25f + 0.6f * hit), 1f, g * (0.4f + 0.6f * hit));
            }
            if (f.St != St.Sense) return;
            float on = Sat(f.F / (float)Rules.SenseAt), wave = Mathf.Repeat(time * 1.6f, 1f);
            storm.Facing(SunderStorm.Cut, i, h, 1.5f, K(0.82f, time * 2f, 2.9f, 0.05f), 0f, on, 0.3f);
            storm.Facing(SunderStorm.Cut, i, h, 1.5f - 1.05f * wave, K(0.82f, -time * 3f, 2.4f, 0.04f), 0f, on * wave, 0.3f);
            storm.Facing(SunderStorm.Arc, i, h, 1.6f, K(0.72f, 0.14f, 0.009f, 0.5f), 3f, on);
        }

        /// <summary>What it holds in its hands: a blast, or the fist that is wound up.</summary>
        void DrawPalm(Duel d, int i, float t)
        {
            var f = d.P[i];
            bool fist = f.St == St.Smash && f.Dur == 0, aim = f.St == St.Aim || f.St == St.Beam && f.F < Rules.BeamAt;
            float c = f.Charge;
            if (f.St == St.Unleash)
            {
                float call = Ease((f.F + t - 6f) / 24f) * (1f - Ease((f.F + t - Rules.UnleashShow + 4f) / 14f));
                var hand = i == 0 ? (Figures[0].Hand(0) + Figures[0].Hand(1)) * 0.5f : Figures[1].Hand(0);
                if (call > 0.02f) Held(hand, i, call, 0.08f + 0.26f * call, 1f);
                return;
            }
            if (!fist && !aim || fist && c < 0.03f) return;
            var at = fist ? i == 0 ? Figures[0].Hand(0) : Figures[1].Foot(0) : Palm(i);
            float ready = fist ? Sat(c * 5f) : Sat(f.F / 8f);
            Held(at, i, Mathf.Max(c, 0.12f) * ready, fist ? 0.05f + 0.15f * c : 0.09f + 0.30f * c, c);
        }

        void Held(Vector3 at, int i, float how, float size, float charge)
        {
            storm.Facing(SunderStorm.Ring, i, at, size * 4f, K(0.74f, time * 1.3f, 2.2f, 0.09f), 3f + Step(8f) * 0.37f, Sat(charge), 0.3f);
            for (int k = 0; k < 3; k++) storm.Facing(SunderStorm.Ink, i, at, size * 4.6f, K(0.64f, 2.1f * k + time * 5f, 0.9f, 0.17f * how + 0.01f), k + Step(6f), Sat(charge * 2f), -0.1f);
            storm.Facing(SunderStorm.Core, i, at, size / 0.17f * (1f + 0.04f * (Step(12f) % 2f)), K(0.17f, 1f, Sat(how * 1.2f), time * 1.6f), 0f, Sat(how * 6f), -0.1f);
            storm.Facing(SunderStorm.Arc, i, at, 0.55f + 2f * size, K(0.70f, 0.26f, 0.011f, 0.6f), 1f, Sat(charge), -0.1f);
            if (charge > 0.05f) Inward(at, 22, 1.7f, i, Sat(charge * 1.5f));
        }

        /// <summary>What the last form brings with it: blows that Kiln can still shrug off, the mirror round Tarn.</summary>
        void DrawTop(Duel d, int i)
        {
            var f = d.P[i];
            if (f.Form != Rules.Top || f.St == St.Ko) return;
            var h = Figures[i].Heart;
            if (i == 0)
                for (int k = 0; k < f.Shell; k++) { float a = time * 1.7f + k * 2.094f; var p = h + Figures[0].Body * new Vector3(Mathf.Cos(a), 0.25f * Mathf.Sin(a * 1.3f), Mathf.Sin(a)) * 0.95f; storm.Facing(SunderStorm.Core, 0, p, 0.42f, K(0.17f, 1f, 0.5f, time * 2f + k), k, 0.9f); }
            else if (f.MirrorOn > 0) { storm.Facing(SunderStorm.Shield, 1, h, 1.9f, K(0.6f, Mathf.Repeat(time * 2f, 1f)), 0f, 0.8f, -0.5f); storm.Facing(SunderStorm.Arc, 1, h, 2.2f, K(0.72f, 0.2f, 0.01f, 0.6f), 4f); }
            else if (f.MirrorIn == 0) for (int k = 0; k < 2; k++) storm.Facing(SunderStorm.Cut, 1, h, 1.55f, K(0.84f, k * 3.14f + time * 1.2f, 0.9f, 0.035f), 0f, 0.7f);
        }

        // ---------------------------------------------------------------- what is thrown

        void DrawBolts(Duel d, float t)
        {
            for (int k = 0; k < Duel.Bolts; k++)
            {
                var b = d.Bolt[k];
                if (!b.On) continue;
                Vector3 at = b.Pos + b.Vel * (d.Stop > 0 ? 0f : t * Rules.Frame), way = b.Vel.normalized;
                float size = b.Big > 0f ? 3.1f * b.Big : b.Owner == 0 ? 1f : 0.72f;
                if (b.Big > 0f) for (int j = 0; j < 2; j++) storm.Facing(SunderStorm.Ink, b.Owner, at, size * 0.88f, K(0.66f, time * 9f + 3f * j, 1.05f, 0.24f), 2f + 3f * j, 1f, 0.2f);
                storm.Along(SunderStorm.Jet, b.Owner, at + way * (0.45f * size), at - way * (4.2f * size), 0.44f * size, K(6f), k);
                storm.Facing(SunderStorm.Core, b.Owner, at, 1.25f * size, K(0.17f, 1f, 0.7f, time * 3f));
                storm.Across(SunderStorm.Cut, b.Owner, at - way * (0.9f * size), way, 0.62f * size, K(0.8f, time * 20f + k, 1.6f, 0.06f));
            }
        }

        void DrawBeams(Duel d)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = d.P[i];
                if (d.Beaming(i) && f.Beam > 0.3f)
                {
                    bool bent = d.Bend(i, out var turn, out var on, out float leg);
                    Pour(d.Mouth(i), f.Way, bent ? leg : f.Beam, d.Width(i), i, 1f, !d.Locked && !bent);
                    if (bent) Pour(turn, on, f.Beam - leg, d.Width(i), i, 1f, true, false);
                }
                else if (rests[i].Age < 0.22f) 
                {
                    var r = rests[i]; float open = 1f - r.Age / 0.22f;
                    Pour(r.A, (r.B - r.A).normalized, (r.B - r.A).magnitude, r.Wide, i, open, false);
                    if (r.Bent) Pour(r.B, (r.C - r.B).normalized, (r.C - r.B).magnitude, r.Wide, i, open, false, false);
                }
            }
            if (!d.Locked) return;
            // Where they meet.
            Vector3 at = d.Meeting, n = d.P[0].Way; float seed = Step(6f), first = Mathf.Exp(-d.LockT / 12f), push = 1f + 0.12f * Mathf.Sin(time * 31f);
            for (int i = 0; i < 2; i++)
            {
                storm.Across(SunderStorm.Ring, i, at, n, 2.7f, K(0.74f, time + 3.1f * i, 1.5f, 0.09f), 3f + Step(8f) * 0.37f);
                Jets(at, i == 0 ? n : -n, 11, 0.5f, 2.3f, 0.46f, seed + 5f * i, i, -0.55f); // each is pushed back towards its own
                storm.Facing(SunderStorm.Burst, i, at, (2.5f - 0.5f * i + 2f * first) * (0.88f + 0.24f * Rnd(Step(12f) + 5f * i)), K(1f), 2f + 4f * i);
            }
            for (int k = 0; k < 3; k++) storm.Facing(SunderStorm.Ink, k % 2, at, 2.3f + 0.3f * k, K(0.66f, 0.4f + 2.1f * k + time * (k == 1 ? -1.6f : 2.2f), 1f, 0.24f), k + seed);
            for (int k = 0; k < 4; k++) { float u = Mathf.Repeat(time * 1.9f + k * 0.25f, 1f); storm.Across(SunderStorm.Cut, k % 2, at, n, 0.8f + 2.3f * u, K(0.84f, k * 2f + time * 5f, 2.2f, 0.07f * (1f - u)), 0f, 1f - u); }
            storm.Facing(SunderStorm.Core, SunderStorm.White, at, 2.5f * push, K(0.17f, 1f, 0.8f, time * 2f));
            for (int i = 0; i < 2; i++) storm.Facing(SunderStorm.Arc, i, at, 2.4f - 0.5f * i, K(0.72f, 0.32f, 0.011f, 0.65f), 3f + i);
            for (int k = 0; k < 26; k++)
            {
                float z = seed * 7f + k, a = Rnd(z) * 6.283f; Sides(n, out var x, out var y);
                var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); var p = at + o * (0.8f + 1.9f * Rnd(z + 1f));
                storm.Along(SunderStorm.Streak, Rnd(z + 5f) > 0.5f ? 0 : 1, p, p + o * (0.4f + 0.9f * Rnd(z + 3f)) + n * (Rnd(z + 4f) - 0.5f), 0.028f, K(1f));
            }
        }

        /// <summary>A beam. ends: it strikes something, and doesn't just meet the other one. starts: somebody fires it here, and it hasn't bounced.</summary>
        void Pour(Vector3 from, Vector3 way, float far, float wide, int i, float open, bool ends, bool starts = true)
        {
            Vector3 end = from + way * far; float card = wide * 2.4f;
            if (ends)
            {
                float r = Mathf.Min(wide * 1.3f, 1.05f);
                for (int k = 0; k < 3; k++) storm.Facing(SunderStorm.Ink, i, end, r * (2.9f + 0.4f * k), K(0.66f, 0.4f + 2.1f * k + time * (2.2f - 0.3f * k), 0.95f, 0.24f), k + Step(6f), open, 0.3f);
                storm.Facing(SunderStorm.Burst, i, end, r * 3.1f * (0.85f + 0.3f * Rnd(Step(12f))), K(1f), 2f, open, 1.3f); // whoever it strikes stays in front of it
            }
            storm.Along(SunderStorm.Beam, i, from, end + way * 0.15f, card, K(far / (wide * 1.65f), 1f, 0.72f * open), 4f, Sat(open * 1.4f));
            for (int k = 0; k < 4; k++) { float u = Mathf.Repeat(time * 1.9f + k * 0.25f, 1f); if (u * 13f < far) storm.Across(SunderStorm.Arc, i, from + way * (0.6f + u * 13f), way, wide * (1.2f + 2.4f * u), K(0.82f, 0.10f, 0.016f, 0.8f), k, (1f - u) * open); }
            for (int k = 0; k < 5; k++) { float u = Mathf.Repeat(time * 2.6f + k * 0.2f, 1f); if (u * 14f < far) storm.Across(SunderStorm.Cut, i, from + way * (u * 14f), way, wide * (1.1f + 1.8f * u), K(0.8f, k * 2.4f + time * 9f, 1.25f, 0.05f), 0f, (1f - u) * open); }
            if (!starts) { storm.Facing(SunderStorm.Core, i, from, (0.2f + 0.1f * wide) * open / 0.17f, K(0.17f, 1f, 0.8f, time * 1.4f), 0f, open); storm.Facing(SunderStorm.Burst, i, from, wide * 2.6f * (0.85f + 0.3f * Rnd(Step(12f) + 3f)), K(1f), 5f, open); return; }
            float held = (0.24f + 0.16f * wide) * open * (ends ? 1f : 0.7f);
            storm.Across(SunderStorm.Ring, i, from, way, 1.7f, K(0.74f, time, 2.15f, 0.085f), 3f + Step(8f) * 0.37f, open);
            for (int k = 0; k < 3; k++) storm.Facing(SunderStorm.Ink, i, from, 1.75f + 0.2f * k, K(0.66f, 2.05f * k + 0.4f + Mathf.Sin(time * 0.6f + k) * 0.3f, 0.85f * open, 0.22f * open), k + Step(4f) * 0.13f, 1f, 1.6f);
            storm.Facing(SunderStorm.Core, i, from, held / 0.17f, K(0.17f, 1f, 0.8f, time * 1.4f), 0f, open, 1.6f); // whoever fires it stays in front of it
            storm.Facing(SunderStorm.Arc, i, from, 1.5f, K(0.70f, 0.17f, 0.0085f, 0.8f), 1f, open);
        }

        // ---------------------------------------------------------------- the finales

        /// <summary>A ring under the other one, and then a pillar of fire out of it.</summary>
        void Fire(Duel d, float t)
        {
            const float R = Rules.EruptRadius * 0.92f;
            float T = d.ZoneT + t, off = (T - Rules.EruptAt) / 60f, near = Sat(T / Rules.EruptAt), fade = 1f - Sat((T - Rules.EruptEnd + 20f) / 20f), ring = off > 0f ? fade : Sat(T / 12f), wide = off > 0f ? 1f + 0.5f * (1f - Mathf.Exp(-off * 5f)) : 1f;
            var foot = d.ZoneAt + Vector3.up * 0.05f; float floor = d.Under(d.ZoneAt, 1f) < 1f ? 0f : -9f;
            void Flat(int kind, float r, Vector4 k, float seed, float full, float y) => storm.Card(kind, 0, foot + Vector3.up * y, Vector3.right * r, Vector3.forward * r, k, seed, full);
            if (ring <= 0.01f) return;
            Flat(SunderStorm.Ring, R / 0.74f * wide, K(0.74f, time * 0.8f, 3.1f, 0.07f), 3f + Step(8f) * 0.37f, ring, 0f);
            for (int k = 0; k < 3; k++) Flat(SunderStorm.Ink, R * 1.45f * wide, K(0.70f, 2.1f * k + time * 1.4f, 0.9f, 0.16f), k + Step(5f) * 0.1f, ring, 0.02f);
            Flat(SunderStorm.Arc, R * (0.35f + 0.8f * near), K(0.76f, 0.2f, 0.012f, 0.8f), 4f, ring, 0.03f);
            for (int k = 0; k < 3; k++) { float u = Mathf.Repeat(time * (0.8f + near) + k / 3f, 1f); Flat(SunderStorm.Cut, R * 1.15f * (1f - u) + 0.3f, K(0.86f, k * 2f + time * 2f, 2.4f, 0.05f * u), 0f, u * ring, 0.04f); }
            for (int k = 0; k < 24; k++)
            {
                float z = Again(k, 0.2f, out float u), a = (k + Rnd(z)) / 24f * 6.283f, r = R * (0.55f + 0.45f * Rnd(z + 1f)) * wide, l = (0.5f + 2.1f * near) * (0.4f + Rnd(z + 2f)) * Mathf.Sin(Mathf.PI * u) * ring, w = 0.14f + 0.10f * l;
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (l > 0.08f) storm.Along(SunderStorm.Jet, 0, foot + o * r, foot + o * (r + l * 0.25f) + Vector3.up * l, w, K(l / w), Rnd(z + 3f) * 5f);
            }
            if (off <= 0f || fade <= 0f) return;
            float open = (1f - Mathf.Exp(-off * 9f)) * fade, high = 40f * Sat(off * 6f), pillar = R * 0.95f; var top = foot + Vector3.up * high;
            storm.Along(SunderStorm.Aura, 0, foot - Vector3.up * 0.5f, foot + Vector3.up * 17f, 6.6f * open * R / 4.6f, K(0f, 1f), 7f, fade);
            storm.Along(SunderStorm.Aura, 0, foot - Vector3.up * 0.5f, foot + Vector3.up * 12f, 8f * open * R / 4.6f, K(0f, 1f), 2f, fade * 0.9f);
            storm.Along(SunderStorm.Beam, 0, foot, top, pillar * 1.25f, K(high / pillar * 0.5f, 1f, 0.62f * open * (1f + 0.06f * Mathf.Sin(time * 40f))), 4f, Sat(fade * 1.5f), 0.5f);
            for (int k = 0; k < 6; k++)
            {
                float u = Mathf.Repeat(time * 0.9f + k / 6f, 1f), r = (3.6f + 1.4f * Mathf.Sin(k * 2f)) * open * R / 4.6f;
                Vector3 x = new Vector3(r, 0.25f * r * Mathf.Sin(k), 0f), z = new Vector3(0f, 0f, r), m = foot + Vector3.up * (15f * u);
                storm.Card(SunderStorm.Ink, 0, m, x, z, K(0.68f, k * 2.3f + time * 7f, 1.25f, 0.17f * (1f - u)), k, fade);
                storm.Card(SunderStorm.Cut, 0, m + Vector3.up * 0.3f, x, z, K(0.66f, k * 2.3f + 0.3f + time * 7f, 1.1f, 0.05f * (1f - u)), 0f, fade);
            }
            Jets(foot, Vector3.up, 20, R * 0.75f, 3.8f * (0.6f + 0.6f * Mathf.Exp(-off * 3f)) * fade, 0.5f, Step(6f), 0, 1.1f);
            for (int k = 0; k < 30; k++)
            {
                float z = k * 5.3f, a = Rnd(z) * 6.283f, age = off - 0.25f * Rnd(z + 2f);
                if (age < 0f) continue;
                float y = (9f + 12f * Rnd(z + 1f)) * age - 6f * age * age, r = 1.5f + (2f + 3f * Rnd(z + 3f)) * age, turn = time * (Rnd(z + 5f) - 0.5f) * 8f + z;
                if (y > floor) storm.Facing(SunderStorm.Chip, 0, foot + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), 0.14f + 0.34f * Mathf.Pow(Rnd(z + 4f), 2f), K(-1.57f - turn), k, 1f, 0f, 0f, 0f, turn);
            }
        }

        /// <summary>A ball of water, turning. Its strokes lie flat in the air, so half of each goes behind whoever is in it.</summary>
        void Pool(Duel d, float t)
        {
            float T = d.ZoneT + t, open = T < Rules.SwirlAt ? 0.35f * Sat((T - Rules.UnleashShow) / (Rules.SwirlAt - Rules.UnleashShow)) : Sat(0.35f + (T - Rules.SwirlAt) / 14f), shut = Sat((T - Rules.SwirlEnd + 16f) / 16f), R = Rules.SwirlRadius * 0.95f * open * (1f - 0.75f * shut), full = Sat(R);
            var mid = d.ZoneAt;
            if (R < 0.1f) return;
            storm.Facing(SunderStorm.Ring, 1, mid, R * 1.42f, K(0.74f, time * 1.4f, 2.9f, 0.075f), 3f + Step(8f) * 0.37f, full, 1f);
            storm.Facing(SunderStorm.Core, 1, mid, (0.25f + 0.35f * shut) * R / 0.31f, K(0.17f, 1f, 0.8f, time * 3f), 0f, full * 0.8f, 1f);
            for (int k = 0; k < 11; k++)
            {
                float l = (k + 0.5f) / 11f - 0.5f, r = R * Mathf.Sqrt(Mathf.Max(0.1f, 1f - l * l * 3.2f)), tip = 0.30f * Mathf.Sin(k * 1.9f + time * 0.6f), speed = 5.5f + 2.2f * Rnd(k) + 5f * shut;
                Vector3 x = new Vector3(r * 1.42f, tip * r, 0f), z = new Vector3(0f, 0.22f * r * Mathf.Cos(k * 2.7f), r * 1.42f), at = mid + Vector3.up * (l * R * 1.65f);
                for (int j = 0; j < 2; j++)
                {
                    float a = k * 2.4f + j * Mathf.PI + time * speed, span = 1.05f + 0.5f * Rnd(k + 3);
                    storm.Card(SunderStorm.Ink, 1, at, x, z, K(0.71f, a, span, 0.13f), k + j + Step(5f) * 0.1f, full);
                    storm.Card(SunderStorm.Cut, 1, at, x, z, K(0.67f, a + 0.12f, span * 0.95f, 0.022f + 0.03f * Rnd(k + 5)), 0f, full);
                }
            }
            storm.Facing(SunderStorm.Arc, 1, mid, R * 1.35f, K(0.72f, 0.22f, 0.005f, 0.65f), 2f, full);
            for (int k = 0; k < 60; k++)
            {
                float z = Again(k, 0.35f + 0.3f * Rnd(k), out float u), a = Rnd(z) * 6.283f + u * 1.6f, r = R * (1.45f - 0.7f * u) * (0.7f + 0.4f * Rnd(z + 1f));
                float s = Mathf.Sin(a), c = Mathf.Cos(a); var p = mid + new Vector3(c * r, (Rnd(z + 2f) - 0.5f) * 1.7f * R * (1f - 0.5f * u), s * r);
                storm.Along(SunderStorm.Streak, 1, p, p + new Vector3(s * 0.9f + c * 0.4f, 0f, s * 0.4f - c * 0.9f) * (0.5f + 1.1f * Rnd(z + 3f)), 0.012f + 0.03f * Mathf.Pow(Rnd(z + 4f), 3f), K(1f), 0f, Mathf.Sin(Mathf.PI * u) * full);
            }
        }
    }
}
