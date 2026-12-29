using System.Collections.Generic;
using Sumo.Sim;
using UnityEngine;

namespace Sumo
{
    /// <summary>What flies about: dust, foam, sparks, petals, bits of clay, strokes behind whoever charges. In numbers only: SumoMarks.shader draws it.</summary>
    public sealed class SumoMarks
    {
        // As in the shader
        const float Puff = 0f, Drop = 1f, Star = 2f, Ring = 3f, Streak = 4f, Petal = 5f, Chip = 6f, Claw = 7f, Glow = 8f, Lines = 9f, Sweat = 10f, Salt = 11f;

        /// <summary>The arena's red and blue as a printer has them: cinnabar, and the blue from Berlin.</summary>
        public static readonly Color[] Players = { new Color(0.84f, 0.17f, 0.11f), new Color(0.13f, 0.33f, 0.68f) };
        public static readonly Color Ink = new Color(0.075f, 0.075f, 0.12f), Dust = new Color(0.94f, 0.86f, 0.70f), Foam = new Color(0.95f, 0.96f, 0.93f), Gold = new Color(0.98f, 0.76f, 0.24f), Halo = new Color(1f, 0.60f, 0.10f), Clay = new Color(0.80f, 0.58f, 0.34f), Blossom = new Color(0.97f, 0.72f, 0.74f);

        struct Mark { public float Kind, Size, Grows, Life, T, Seed, Soft, Falls, Slows, Turn, Spin, Much; public Vector3 At, Speed, Long; public Color C; public bool Flat; }

        readonly List<Mark> marks = new List<Mark>();
        readonly System.Random dice = new System.Random(5);
        /// <summary>On the water: x and z, how far they have got (0 to 1), how strong.</summary>
        public readonly Vector4[] Ripples = new Vector4[6];
        readonly float[] step = new float[2], bob = new float[2];
        float petals, crumbs, wind;
        int ripple;

        public readonly List<Vector3> At = new List<Vector3>();
        public readonly List<Color32> Colors = new List<Color32>();
        public readonly List<Vector4> Spot = new List<Vector4>(), More = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();

        public SumoMarks() { Reset(); }

        public void Reset()
        {
            marks.Clear();
            for (int i = 0; i < Ripples.Length; i++) Ripples[i] = new Vector4(0f, 0f, 1f, 0f);
            // The air is full of petals from the start
            for (int i = 0; i < 26; i++) Blow(Any(0f, 6f));
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        Vector3 Round(out float a) { a = Any(0f, 6.2832f); return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }
        static Vector3 On(Vector3 v, float y) => new Vector3(v.x, y, v.z);

        void Put(Mark m)
        {
            m.Seed = Any(0f, 60f);
            if (m.Much <= 0f) m.Much = 1f;
            if (marks.Count > 420) marks.RemoveAt(0);
            marks.Add(m);
        }

        /// <summary>A cloud of dust out of a few puffs. way: where most of it goes.</summary>
        void Cloud(Vector3 at, Vector3 way, int many, float fast, float size, float life = 0.55f)
        {
            for (int i = 0; i < many; i++)
            {
                var d = Round(out _);
                Put(new Mark { Kind = Puff, At = at + d * size * Any(0.2f, 0.9f) + Vector3.up * Any(0.02f, 0.16f), Speed = (d * Any(0.4f, 1f) + way) * fast + Vector3.up * Any(0.2f, 1f), Slows = 4.5f, C = Dust, Size = size * Any(0.55f, 1.1f), Grows = size * 0.9f, Life = life * Any(0.7f, 1.3f), Turn = Any(0f, 6.28f), Soft = 0.10f });
            }
        }

        void Drops(float kind, Vector3 at, Vector3 way, Color c, int many, float fast, float size, float falls, float life = 0.6f)
        {
            for (int i = 0; i < many; i++)
                Put(new Mark { Kind = kind, At = at, Speed = new Vector3(Any(-1f, 1f), Any(-0.1f, 1.3f), Any(-1f, 1f)) * (fast * 0.6f) + way * Any(0.2f, 1f) * fast, C = c, Size = Any(0.45f, 1f) * size, Life = life * Any(0.6f, 1.2f), Falls = falls, Turn = Any(0f, 6.28f), Spin = Any(-9f, 9f), Soft = 0.05f });
        }

        void Floor(Vector3 at, Color c, float size, float grows, float life, float much = 1f) => Put(new Mark { Kind = Ring, Flat = true, At = On(at, 0.05f), C = c, Size = size, Grows = grows, Life = life, Soft = 0.10f, Much = much });
        void Ripple(Vector3 at, float strong) { ripple = (ripple + 1) % Ripples.Length; Ripples[ripple] = new Vector4(at.x, at.z, 0f, strong); }
        void Blow(float old)
        {
            var m = new Mark { Kind = Petal, At = new Vector3(Any(-15f, 11f), Any(2.5f, 7.5f), Any(-7f, 13f)), Speed = new Vector3(Any(0.8f, 1.5f), Any(-1.05f, -0.6f), Any(-0.5f, 0.1f)), C = Blossom, Size = Any(0.085f, 0.13f), Life = 9f, Turn = Any(0f, 6.28f), Spin = Any(-2.2f, 2.2f), Soft = 0.04f };
            m.At += m.Speed * old; m.T = old;
            if (m.At.y > -1f) Put(m);
        }

        /// <summary>Something has happened, and whoever it happened to was there.</summary>
        public void Happen(SumoState s, Moment e)
        {
            Ball by = s.Balls[e.Who], other = s.Balls[1 - e.Who];
            var c = Players[e.Who];
            switch (e.Kind)
            {
                case Happening.Dash:
                    Cloud(On(e.At, 0f), -e.Way * 0.9f, 7, 2.6f, 0.34f * by.Grow);
                    Floor(e.At, c, 0.45f, 1.0f, 0.32f, 0.9f);
                    break;
                case Happening.Hit:
                    float hard = Mathf.InverseLerp(2f, 16f, e.Hard);
                    if (e.Hard > 4f) Put(new Mark { Kind = Star, At = e.At + Vector3.up * 0.25f, C = Gold, Size = 0.55f + 1.35f * hard, Grows = 0.35f, Life = 0.20f + 0.16f * hard, Turn = Any(0f, 6.28f), Soft = 0f });
                    if (e.Hard > 10f) Put(new Mark { Kind = Lines, At = e.At + Vector3.up * 0.3f, C = Ink, Size = 5.2f, Grows = 1.4f, Life = 0.24f, Turn = Any(0f, 6.28f), Soft = 0f, Much = 0.75f });
                    Cloud(On(e.At, 0f), e.Way * 0.5f, 3 + (int)(8f * hard), 2f + 3f * hard, 0.22f + 0.22f * hard);
                    Floor(e.At, Foam, 0.4f, 1.1f + 1.8f * hard, 0.32f, 0.8f);
                    Drops(Sweat, e.At + Vector3.up * 0.5f, e.Way * 0.4f + Vector3.up * 0.5f, Foam, 3 + (int)(12f * hard), 3f + 3f * hard, 0.085f, 12f);
                    break;
                case Happening.Plant:
                    Cloud(On(e.At, 0f), Vector3.zero, 6, 2.0f, 0.24f * by.Grow, 0.45f);
                    Floor(e.At, c, 0.7f * by.Grow, 0.9f, 0.35f);
                    break;
                case Happening.Lock:
                    Put(new Mark { Kind = Star, At = e.At + Vector3.up * 0.4f, C = Gold, Size = 1.5f, Grows = 0.5f, Life = 0.30f, Turn = Any(0f, 6.28f), Soft = 0f });
                    Put(new Mark { Kind = Lines, At = e.At, C = Ink, Size = 5f, Grows = 1.2f, Life = 0.26f, Turn = Any(0f, 6.28f), Soft = 0f, Much = 0.8f });
                    Cloud(On(e.At, 0f), Vector3.zero, 10, 3.6f, 0.36f);
                    Floor(e.At, Foam, 0.6f, 2.2f, 0.36f);
                    break;
                case Happening.Even:
                    Cloud(On(e.At, 0f), Vector3.zero, 5, 2f, 0.24f);
                    Drops(Sweat, e.At + Vector3.up * 0.7f, Vector3.up * 0.4f, Foam, 6, 2.6f, 0.08f, 12f);
                    break;
                case Happening.Beat:
                    Cloud(On(e.At, 0f), e.Way * 0.8f, 9, 3f, 0.32f);
                    Floor(e.At, c, 0.6f, 1.7f, 0.36f);
                    Drops(Sweat, On(other.At, 1.0f), e.Way * 0.6f + Vector3.up * 0.4f, Foam, 9, 3f, 0.085f, 12f);
                    break;
                case Happening.Shove:
                    Put(new Mark { Kind = Star, At = e.At + Vector3.up * 0.2f, C = Gold, Size = 2.1f, Grows = 0.5f, Life = 0.38f, Turn = Any(0f, 6.28f), Soft = 0f });
                    Put(new Mark { Kind = Lines, At = e.At, C = Ink, Size = 5.6f, Grows = 1.5f, Life = 0.32f, Turn = Any(0f, 6.28f), Soft = 0f, Much = 0.9f });
                    Cloud(On(e.At, 0f), e.Way * 1.1f, 12, 4.4f, 0.40f, 0.7f);
                    Floor(e.At, c, 0.6f, 2.8f, 0.42f);
                    Drops(Sweat, e.At + Vector3.up * 0.4f, e.Way + Vector3.up * 0.4f, Foam, 14, 5f, 0.09f, 12f);
                    break;
                case Happening.Splash:
                    var top = On(e.At, SumoScene.Water);
                    for (int i = 0; i < 13; i++)
                    {
                        float a = i / 13f * 6.2832f + Any(-0.15f, 0.15f);
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Put(new Mark { Kind = Claw, At = top + d * 0.7f, Long = d * 0.9f + Vector3.up * Any(1.9f, 3.0f), C = Foam, Size = Any(0.55f, 0.85f), Grows = 0.3f, Life = Any(0.62f, 0.88f), Soft = 0.3f });
                    }
                    Drops(Drop, top + Vector3.up * 0.6f, Vector3.up * 1.4f, Foam, 46, 5.6f, 0.21f, 15f, 1.15f);
                    Ripple(top, 1f);
                    bob[1 - e.Who] = bob[e.Who] = 0.5f;
                    break;
                case Happening.Rice:
                    Floor(e.At, Gold, 0.4f, 1.8f, 0.5f);
                    Put(new Mark { Kind = Star, At = e.At, C = Gold, Size = 0.9f, Grows = 0.4f, Life = 0.35f, Soft = 0f });
                    break;
                case Happening.Grow:
                    Floor(e.At, Gold, 0.6f, 2.6f, 0.5f);
                    Put(new Mark { Kind = Star, At = e.At + Vector3.up * 0.4f, C = Gold, Size = 1.6f, Grows = 0.9f, Life = 0.36f, Turn = Any(0f, 6.28f), Soft = 0f });
                    Drops(Salt, e.At, Vector3.up * 0.5f, Foam, 16, 4.4f, 0.07f, 10f);
                    Cloud(On(e.At, 0f), Vector3.zero, 8, 3f, 0.34f);
                    break;
                case Happening.Shrink:
                    Cloud(On(e.At, 0.3f), Vector3.up * 0.3f, 8, 1.8f, 0.36f);
                    break;
            }
        }

        /// <summary>A foot has come down in a stamp.</summary>
        public void Stamp(Vector3 at) { Cloud(On(at, 0f), Vector3.zero, 9, 2.6f, 0.30f); Floor(at, Dust, 0.5f, 1.6f, 0.4f); }

        /// <summary>As the seconds go by: what is there moves on, and what goes on all the time leaves its traces.</summary>
        public void Tick(SumoState s, SumoFigure[] figures, float t, float dt)
        {
            if (dt <= 0f) return;
            wind += dt;
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var m = marks[i];
                m.T += dt;
                if (m.T >= m.Life) { marks.RemoveAt(i); continue; }
                m.Speed *= Mathf.Exp(-m.Slows * dt);
                m.Speed.y -= m.Falls * dt;
                m.At += m.Speed * dt;
                if (m.Kind == Petal) m.At += new Vector3(Mathf.Sin(wind * 1.7f + m.Seed), 0.35f * Mathf.Sin(wind * 2.9f + m.Seed * 2f), Mathf.Cos(wind * 1.3f + m.Seed)) * (0.55f * dt);
                // On the clay it stays, and in the lake it is gone
                bool above = new Vector2(m.At.x, m.At.z).sqrMagnitude < s.Radius * s.Radius;
                if (m.Falls > 0f || m.Kind == Petal)
                {
                    if (above && m.At.y < 0.03f && m.At.y > -0.4f) { m.At.y = 0.03f; m.Speed = Vector3.zero; m.Falls = 0f; m.Spin = 0f; m.Flat = true; m.Life = Mathf.Min(m.Life, m.T + (m.Kind == Petal ? 2.5f : 0.3f)); }
                    else if (m.At.y < SumoScene.Water) { marks.RemoveAt(i); continue; }
                }
                m.Turn += m.Spin * dt;
                marks[i] = m;
            }
            for (int i = 0; i < Ripples.Length; i++) Ripples[i].z = Mathf.Min(1f, Ripples[i].z + dt / 2.6f);

            petals += dt * 5.5f;
            for (; petals > 1f; petals -= 1f) Blow(0f);

            // Bits of clay break off as the ring gets smaller
            if (s.Stage == Stage.Playing && !s.Hold.On) crumbs += dt * Mathf.Lerp(7f, 18f, s.Progress);
            for (; crumbs > 1f; crumbs -= 1f)
            {
                var d = Round(out _);
                Put(new Mark { Kind = Chip, At = d * (s.Radius + 0.05f) + Vector3.down * 0.12f, Speed = d * Any(0.3f, 1.4f) + Vector3.up * Any(-0.5f, 1.2f), C = Clay, Size = Any(0.06f, 0.17f), Life = 1.6f, Falls = 12f, Turn = Any(0f, 6.28f), Spin = Any(-8f, 8f), Soft = 0.05f });
            }

            for (int i = 0; i < 2; i++)
            {
                Ball b = s.Balls[i];
                float fast = new Vector2(b.Speed.x, b.Speed.z).magnitude;
                bool on = b.Feet.y > -0.15f && b.At.y > 0f;
                step[i] += dt * (!on || s.Hold.On ? 0f : b.Dash > 0f ? 34f : b.Planted ? fast > 2f ? 32f : 0f : fast > 8.2f ? 26f : fast * 0.9f);
                for (; step[i] > 1f; step[i] -= 1f)
                {
                    bool much = b.Dash > 0f || fast > 8.2f || b.Planted;
                    Put(new Mark { Kind = Puff, At = On(b.At, 0.06f) + new Vector3(Any(-0.3f, 0.3f), 0f, Any(-0.3f, 0.3f)) * b.Grow, Speed = new Vector3(b.Speed.x * -0.06f + Any(-0.5f, 0.5f), Any(0.3f, 0.9f), b.Speed.z * -0.06f + Any(-0.5f, 0.5f)), Slows = 3f, C = Dust, Size = (much ? Any(0.18f, 0.32f) : Any(0.09f, 0.16f)) * b.Grow, Grows = much ? 0.28f : 0.12f, Life = much ? 0.5f : 0.34f, Turn = Any(0f, 6.28f), Soft = 0.14f, Much = much ? 1f : 0.75f });
                }
                // Straining against each other
                if (s.Hold.On && dice.NextDouble() < dt * 5f) Drops(Sweat, figures[i].Skull + Vector3.up * 0.2f, Vector3.up * 0.6f, Foam, 1, 2.2f, 0.08f, 11f, 0.5f);
                // Rings go out from whoever swims
                if (b.At.y < SumoScene.Water && (bob[i] -= dt) < 0f) { bob[i] = 1.1f; Ripple(figures[i].Feet, 0.42f); }
            }

            // The salt before a bout goes up out of their hands
            if (s.Stage == Stage.Counting && s.Since > 0.52f && s.Since < 0.80f)
                for (int i = 0; i < 2; i++)
                    for (int n = 0; n < 3; n++)
                    {
                        Vector3 way = Quaternion.Euler(0f, s.Balls[i].Yaw, 0f) * new Vector3(Any(-0.5f, 0.3f), 0f, 1f);
                        Vector3 hand = s.Balls[i].Feet + Quaternion.Euler(0f, s.Balls[i].Yaw, 0f) * new Vector3(0.45f, 1.35f, 0.4f);
                        Put(new Mark { Kind = Salt, At = hand + new Vector3(Any(-0.08f, 0.08f), Any(-0.1f, 0.1f), Any(-0.08f, 0.08f)), Speed = way * Any(0.6f, 2.6f) + Vector3.up * Any(1.8f, 4.2f), C = Foam, Size = Any(0.035f, 0.075f), Life = 1.1f, Falls = 9f, Soft = 0.04f });
                    }
        }

        // ---------------------------------------------------------------- onto the page

        void Corner(Vector3 at, Color c, float u, float v, in Mark m, float shape)
        {
            At.Add(at); Colors.Add(c); Spot.Add(new Vector4(u, v, m.Kind, shape)); More.Add(new Vector4(m.T / m.Life, m.Seed, m.Soft, m.Much));
        }

        public void Fill(SumoState s, SumoFigure[] figures, SumoEye eye, float t)
        {
            At.Clear(); Colors.Clear(); Spot.Clear(); More.Clear(); Triangles.Clear();
            if (s.Rice) Shine(eye, s.RiceAt, 1.25f + 0.08f * Mathf.Sin(t * 5f), 0.4f, t * 0.4f, 0.9f);
            for (int i = 0; i < 2; i++)
            {
                Ball b = s.Balls[i];
                // Whoever has eaten the rice shines, and flickers when it is nearly over
                if (b.Giant > 0f && b.At.y > -1f) Shine(eye, b.At + Vector3.up * 0.5f * b.Grow, 1.9f * b.Grow, 0.8f * b.Grow, t * 0.3f, b.Giant < 0.25f && Mathf.Repeat(t * 6f, 1f) < 0.4f ? 0.3f : 0.9f);
                if (b.Dash <= 0f || s.Hold.On) continue;
                // Strokes of a brush behind whoever charges
                var way = new Vector3(b.Speed.x, 0f, b.Speed.z).normalized;
                var side = Vector3.Cross(Vector3.up, way);
                for (int k = 0; k < 4; k++)
                {
                    float off = (k - 1.5f) * 0.34f, high = 0.35f + 0.32f * (k % 3);
                    var m = new Mark { Kind = Streak, At = On(b.At, high * b.Grow) + side * off * b.Grow - way * 0.35f, Long = way * -(1.5f + 0.5f * (k % 2)) * Mathf.Clamp01(b.Dash / 0.12f), C = Color.Lerp(Players[i], Foam, k % 2 == 0 ? 0f : 0.6f), Size = 0.10f * b.Grow, Seed = k * 7.3f + i, Life = 1f, T = 0.1f, Soft = 0.06f, Much = 0.95f };
                    Stretch(eye, m);
                }
            }
            foreach (var m in marks) if (m.Flat && m.Kind == Ring) Card(eye, m);
            foreach (var m in marks) if (!(m.Flat && m.Kind == Ring)) { if (m.Kind == Claw) Stretch(eye, m); else Card(eye, m); }
        }

        /// <summary>Rays behind something, so far behind it.</summary>
        void Shine(SumoEye eye, Vector3 at, float size, float behind, float turn, float much) => Card(eye, new Mark { Kind = Glow, At = at + (at - eye.At).normalized * behind, C = Halo, Size = size, Life = 1f, T = 0.3f, Turn = turn, Soft = 0.12f, Much = much });

        /// <summary>One mark, square to the eye or flat on the clay.</summary>
        void Card(SumoEye eye, in Mark m)
        {
            float age = m.T / m.Life, size = m.Size + m.Grows * (1f - (1f - age) * (1f - age)), a = Mathf.Cos(m.Turn) * size, b = Mathf.Sin(m.Turn) * size;
            Vector3 right = m.Flat ? Vector3.right : eye.Right, up = m.Flat ? Vector3.forward : eye.Up, x = right * a + up * b, y = up * a - right * b;
            int n = At.Count;
            for (int k = 0; k < 4; k++)
            {
                float u = k == 0 || k == 3 ? -1f : 1f, v = k < 2 ? -1f : 1f;
                Corner(m.At + x * u + y * v, m.C, u, v, m, size);
            }
            Faces(n);
        }

        /// <summary>One mark from here to there, as wide as it is and turned to the eye. v: from 0 to 1 along it.</summary>
        void Stretch(SumoEye eye, in Mark m)
        {
            var side = Vector3.Cross(m.Long, m.At - eye.At).normalized * (m.Size + m.Grows * m.T / m.Life);
            int n = At.Count;
            for (int k = 0; k < 4; k++)
            {
                float u = k == 0 || k == 3 ? -1f : 1f, v = k < 2 ? 0f : 1f;
                Corner(m.At + side * u + m.Long * v, m.C, u, v, m, m.Long.magnitude / Mathf.Max(0.01f, m.Size));
            }
            Faces(n);
        }

        void Faces(int n) { Triangles.Add(n); Triangles.Add(n + 1); Triangles.Add(n + 2); Triangles.Add(n); Triangles.Add(n + 2); Triangles.Add(n + 3); }
    }
}
