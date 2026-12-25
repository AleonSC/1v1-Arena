using System.Collections.Generic;
using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>
    /// What flies about: dust, sparks, rings of light, the beam over the gold block, specks in the air. All of it is squares that face
    /// the camera, in one mesh (see FallPuff.shader); this only works out where they are.
    /// </summary>
    public sealed class FallFx
    {
        public enum Look { Dust = 0, Light = 1, Beam = 2, Dot = 3, Ring = 4 }

        struct Puff
        {
            public Vector3 At, Going;
            public Color Color;
            public float Size, Grow, Left, Long, Fall, Drag, Seed, Bright, Turn;
            public Look Look;
        }

        const int Most = 800, Motes = 70, Extra = 40;
        public const int Squares = Most + Motes * 2 + Extra;
        static readonly Color Grey = new Color(0.60f, 0.60f, 0.62f), Spark = new Color(1f, 0.74f, 0.38f);

        /// <summary>Four corners for every square, as the shader wants them. Used: how many squares there are.</summary>
        public readonly Vector3[] At = new Vector3[Squares * 4];
        public readonly Vector4[] Uv = new Vector4[Squares * 4], Made = new Vector4[Squares * 4];
        public readonly Color[] Colors = new Color[Squares * 4];
        public int Used { get; private set; }

        readonly Puff[] puffs = new Puff[Most];
        readonly System.Random dice = new System.Random(11);
        int next, shown;
        float glint, streak;

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        Vector3 Ball() { for (; ; ) { var v = new Vector3(Any(-1f, 1f), Any(-1f, 1f), Any(-1f, 1f)); if (v.sqrMagnitude <= 1f) return v; } }
        static Color Alpha(Color c, float a) { c.a = a; return c; }

        void Add(Look look, Vector3 p, Vector3 going, float size, float grow, float life, Color c, float fall = 0f, float drag = 0f, float bright = 1f) =>
            puffs[next++ % Most] = new Puff { Look = look, At = p, Going = going, Size = size, Grow = grow, Left = life, Long = life, Color = c, Fall = fall, Drag = drag, Seed = Any(0f, 1f), Bright = bright, Turn = Any(0f, 6.3f) };

        // ---------------------------------------------------------------- one at a time

        /// <summary>Dust pressed out from under something `wide` across that comes down hard (0 to 1).</summary>
        public void Slam(Vector3 p, float wide, float hard)
        {
            int n = (int)(8 + 16 * hard);
            for (int i = 0; i < n; i++)
            {
                var out_ = Geo.Ahead(i * 360f / n + Any(-12f, 12f));
                Add(Look.Dust, p + out_ * (wide * Any(0.7f, 1f)) + Vector3.up * 0.15f, out_ * Any(1.5f, 4.5f) * (0.5f + hard) + Vector3.up * Any(0.1f, 0.8f), Any(0.18f, 0.32f), Any(0.5f, 1.1f) * (0.6f + hard), Any(0.6f, 1.5f), Alpha(Grey, Any(0.14f, 0.30f)), -0.05f, 2.6f);
            }
        }

        public void Cloud(Vector3 p, float hard, Vector3 way = default)
        {
            for (int i = 0; i < 4 + 10 * hard; i++)
                Add(Look.Dust, p + Ball() * (0.2f + 0.7f * hard), way * Any(0.1f, 0.5f) + Ball() * (0.5f + 1.4f * hard) + Vector3.up * 0.4f, Any(0.14f, 0.28f) * (1f + hard), Any(0.4f, 0.9f) * (0.6f + hard), Any(0.6f, 1.7f), Alpha(Grey, Any(0.14f, 0.34f)), -0.05f, 2f);
        }

        public void Sparks(Vector3 p, Vector3 way, int count, Color? color = null)
        {
            for (int i = 0; i < count; i++) Add(Look.Light, p + Ball() * 0.1f, way * Any(1f, 4f) + Ball() * 2.6f + Vector3.up, Any(0.02f, 0.05f), 0f, Any(0.25f, 0.8f), color ?? Spark, 9f, 0.6f, 5f);
        }

        public void Ring(Vector3 p, Color c, float size, float life = 0.35f, float bright = 1.4f) => Add(Look.Ring, p, Vector3.zero, size * 0.25f, size, life, c, 0f, 0f, bright);

        public void Shine(Vector3 p, Color c, float size = 1f)
        {
            Add(Look.Light, p, Vector3.zero, 0.7f * size, 0.8f * size, 0.35f, c, 0f, 0f, 1.1f);
            for (int i = 0; i < 16; i++) Add(Look.Light, p, Ball() * 3.2f * size + Vector3.up, 0.06f, 0f, Any(0.4f, 0.9f), c, 1.2f, 1.5f, 4f);
        }

        readonly List<Row> flashing = new List<Row>();
        /// <summary>A whole row bursts: light all along it.</summary>
        public void Burst(Row r, Color c)
        {
            for (int i = 0; i < Pit.Wide; i++)
            {
                var p = new Vector3(Pit.Middle(r.Along == 0 ? i : r.At), (r.Y + 0.5f) * Rules.Cell, Pit.Middle(r.Along == 0 ? r.At : i));
                Add(Look.Light, p, Vector3.zero, 1.3f, 1.3f, Any(0.25f, 0.4f), c, 0f, 0f, 0.8f);
                Sparks(p, Vector3.up, 5, c);
                Add(Look.Dust, p, Ball() * 1.5f, 0.7f, 1f, Any(0.8f, 1.5f), Alpha(Grey, 0.2f), -0.1f, 1.6f);
            }
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>eyes: where the cameras are, for the specks round them.</summary>
        public void Update(FallState s, Vector3[] eyes, float dt)
        {
            // Rows that were as good as gone the last time and aren't there any more.
            foreach (var r in flashing) if (r.Left < 0.2f && !s.Rows.Exists(q => q.Along == r.Along && q.Y == r.Y && q.At == r.At)) Burst(r, new Color(1f, 0.93f, 0.75f));
            flashing.Clear();
            flashing.AddRange(s.Rows);
            if (s.HasGold)
                for (glint += dt * 9f; glint > 1f; glint--) Add(Look.Light, s.Gold + new Vector3(Any(-0.45f, 0.45f), Any(0.2f, 1f), Any(-0.45f, 0.45f)), Vector3.up * Any(0.5f, 1.4f), Any(0.02f, 0.045f), 0f, Any(0.5f, 1.1f), FallScene.GoldColor, 0f, 0f, 3f);
            // A dash leaves streaks, and so does whatever comes down fast.
            for (streak += dt * 60f; streak > 1f; streak--)
            {
                for (int i = 0; i < 2; i++)
                {
                    var r = s.Runners[i];
                    if (r.DashLeft > 0f && !r.Dead) Add(Look.Light, r.At + Vector3.up * Any(0.2f, 1.5f) + Ball() * 0.25f, r.Going * 0.15f, 0.10f, 0f, 0.28f, FallScene.Teams[i], 0f, 0f, 1.4f);
                }
                if (s.Bodies.Count == 0) continue;
                var m = s.Bodies[dice.Next(s.Bodies.Count)];
                if (!m.Slam || m.Wait > 0f) continue;
                int k = dice.Next(m.Count);
                Add(Look.Light, new Vector3(Pit.Side(m.X + m.Xs[k]) + Any(0f, 2f), (m.Y + m.Ys[k] + 1f) * Rules.Cell + Any(0f, 1.5f), Pit.Side(m.Z + m.Zs[k]) + Any(0f, 2f)), Vector3.down * 9f, 0.16f, 0f, 0.4f, m.Owner >= 0 ? FallScene.Teams[m.Owner] : Spark, 0f, 0f, 1.4f);
            }

            Used = 0;
            for (int i = 0; i < Most; i++)
            {
                ref var p = ref puffs[i];
                if (p.Left <= 0f) continue;
                p.Left -= dt;
                p.Going *= Mathf.Exp(-p.Drag * dt);
                p.Going.y -= p.Fall * dt;
                p.At += p.Going * dt;
                if (p.Left <= 0f) continue;
                float age = 1f - p.Left / p.Long, size = Mathf.Max(0f, p.Size + p.Grow * (1f - (1f - age) * (1f - age)));
                float fade = p.Look == Look.Dust ? Mathf.Clamp01(age * 10f) * (1f - age) * 1.4f : 1f - age;
                Square(p.Look, p.At, size, size, Alpha(p.Color, Mathf.Clamp01(p.Color.a * fade)), p.Seed, p.Bright, p.Turn);
            }
            if (s.HasGold) Square(Look.Beam, s.Gold + Vector3.up * 4.6f, 0.62f, 4.6f, Alpha(FallScene.GoldColor, 0.55f + 0.12f * Mathf.Sin(s.Time * 4f)), 1f, 0.75f, 0f);
            foreach (var m in s.Bodies)
                if (m.Slam && m.Owner >= 0)
                    for (int i = 0; i < m.Count; i++)
                    {
                        // A light where a called piece is about to come down.
                        int x = m.X + m.Xs[i], z = m.Z + m.Zs[i];
                        if (!Pit.Inside(x, z)) continue;
                        Square(Look.Beam, new Vector3(Pit.Middle(x), s.Pit.Top[z * Pit.Wide + x] * Rules.Cell + 8f, Pit.Middle(z)), 1.1f, 8f, Alpha(FallScene.Teams[m.Owner], 0.5f), i, 0.8f, 0f);
                    }
            foreach (var e in eyes) Air(e, s.Time);
        }

        /// <summary>Squares that were there last time and aren't now shrink to nothing.</summary>
        public void Close()
        {
            for (int v = Used * 4; v < shown * 4; v++) Uv[v] = Vector4.zero;
            shown = Used;
        }

        void Square(Look look, Vector3 p, float wide, float tall, Color c, float seed, float bright, float turn)
        {
            if (Used >= Squares) return;
            for (int k = 0, v = Used * 4; k < 4; k++, v++)
            {
                At[v] = p;
                Uv[v] = new Vector4((k & 1) * 2f - 1f, (k >> 1) * 2f - 1f, wide, tall);
                Made[v] = new Vector4((int)look, seed, bright, turn);
                Colors[v] = c;
            }
            Used++;
        }

        static float Chance(int i, int salt) { uint h = (uint)(i * 73856093 ^ salt * 19349663); h = (h ^ h >> 13) * 1274126177u; return (h >> 8) / 16777216f; }

        /// <summary>Specks of dust, always the same ones as long as nobody moves.</summary>
        void Air(Vector3 eye, float t)
        {
            const float room = 8f;
            for (int i = 0; i < Motes; i++)
            {
                var p = new Vector3(Chance(i, 11) * room + 0.4f * Mathf.Sin(t * 0.3f + i), Chance(i, 12) * room - t * 0.45f, Chance(i, 13) * room + 0.4f * Mathf.Sin(t * 0.4f + i * 2f));
                for (int k = 0; k < 3; k++) p[k] = eye[k] + Mathf.Repeat(p[k] - eye[k], room) - room * 0.5f;
                float far = (p - eye).magnitude;
                Square(Look.Light, p, 0.012f, 0.012f, new Color(0.95f, 0.95f, 1f, Mathf.Clamp01(far - 0.7f) * Mathf.Clamp01(3.8f - far) * 0.5f), 0f, 1.5f, 0f);
            }
        }
    }
}
