using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>RED MESA: flat out across the desert, late in the afternoon.</summary>
    sealed class Mesa : World
    {
        readonly Ground ground;
        Frame gorge;
        Vector3 gorgeWay;

        protected override float Floor(Vector3 p) => ground.Height(p.x, p.z);
        public override float Foot(Vector3 p) => ground.Height(p.x, p.z) - 3f;
        protected override bool Blocks(Vector3 a, Vector3 b, Vector3 c) => ground.Inside(a, b, c);
        protected override float Room(Vector3 p) => ground.Near(p.x, p.z);

        const float GorgeAt = 0.325f, CanyonFrom = 0.555f, CanyonTo = 0.665f;

        public Mesa(Track track) : base(track)
        {
            Bright = 9f; // against the sun
            gorge = track.At(track.Length * GorgeAt);
            gorgeWay = V(gorge.forward.x, 0, gorge.forward.z).normalized;
            ground = new Ground(track, (lane, s) => lane == 0 && Mathf.Abs(track.Gap(track.Length * GorgeAt, s)) < 62f) { Bank = 0.42f, Cut = 1.0f, Verge = 5f };
            ground.Natural = (x, z, near, around) =>
            {
                float h = around - 3.5f + 7f * (Relief.Sum(x * 0.006f, z * 0.006f, 4, 3) - 0.5f) + 1.6f * (Relief.Sum(x * 0.05f, z * 0.05f, 2, 5) - 0.5f);
                // Tables of rock with steep sides, further out.
                float table = Relief.Sum(x * 0.0021f + 3.7f, z * 0.0021f + 8.2f, 4, 31), room = Mathf.Clamp01((near - 46f) / 70f);
                float up = Mathf.Clamp01((table - 0.545f) / 0.035f), second = Mathf.Clamp01((table - 0.615f) / 0.025f);
                h += room * (up * (46f + 26f * Relief.Value(x * 0.0016f, z * 0.0016f, 77)) + second * 42f + Mathf.Clamp01((table - 0.49f) / 0.055f) * 13f);
                // The gorge, right across under the jump.
                float across = Mathf.Abs((x - gorge.pos.x) * gorgeWay.x + (z - gorge.pos.z) * gorgeWay.z + 34f * (Relief.Sum((x * gorgeWay.z - z * gorgeWay.x) * 0.004f, 3.3f, 3, 12) - Relief.Sum((gorge.pos.x * gorgeWay.z - gorge.pos.z * gorgeWay.x) * 0.004f, 3.3f, 3, 12)) * 2f);
                float edge = 40f + 8f * Relief.Sum(x * 0.03f, z * 0.03f, 2, 9), way = Mathf.Abs((x - gorge.pos.x) * gorgeWay.z - (z - gorge.pos.z) * gorgeWay.x);
                h -= (64f * Mathf.Clamp01((edge - across) / 6f) * 0.5f + 64f * Mathf.Clamp01((edge - 12f - across) / 6f) * 0.5f) * Mathf.Clamp01((900f - way) / 200f);
                return h;
            };
        }

        protected override void Fill()
        {
            Lay(ground, 1500f, 4f, 12f);
            float a = track.Length * CanyonFrom, b = track.Length * CanyonTo;
            foreach (int side in new[] { -1, 1 })
                Cliff(0, a, b, side, 7f, s => 6f + 38f * Mathf.Clamp01(Mathf.Min(s - a, b - s) / 60f) * (0.55f + 0.65f * Relief.Sum(s * 0.012f, side * 3.1f, 3, 50)), 60f, 11f, 5 + side, 6f);
            // SLOT: rock on both sides, close enough to touch, leaning in at the top.
            Fork slot = track.Forks[2];
            foreach (int side in new[] { -1, 1 })
            {
                bool inner = side != (int)slot.Side;
                Cliff(3, slot.Nose + 36, slot.Rejoin - 36, side, 1.5f, s => 3f + 21f * Mathf.Clamp01(Mathf.Min(s - slot.Nose - 36, slot.Rejoin - 36 - s) / 40f) * (0.7f + 0.5f * Relief.Value(s * 0.03f, side, 60)), inner ? 4.5f : 46f, inner ? 3.0f : 4.5f, 15 + side, 5f);
            }
            Cliff(0, slot.Nose + 40, slot.Rejoin - 40, (int)slot.Side, 5.2f, s => 2f + 17f * Mathf.Clamp01(Mathf.Min(s - slot.Nose - 40, slot.Rejoin - 40 - s) / 40f) * (0.7f + 0.5f * Relief.Value(s * 0.03f, 4, 61)), 6f, 3f, 25, 5f);
            Signs(300f, 84f, 7f, 2.9f, new[]
            {
                ("cactus", "MIRAGE", "MOTEL", Rose, Aqua), ("boot", "BOOTS", "AND HATS", Amber, Aqua), ("arrow", "DINER", "EAT NOW", Aqua, Ruby), ("star", "CASINO", "LOOSE SLOTS", Lemon, Rose),
                ("shoe", "LUCKY", "SALOON", Lime, Amber), ("sun", "LAST GAS", "99 MILES", Ruby, Lemon), ("cactus", "TAQUERIA", "COLD BEER", Lime, Rose), (null, "VACANCY", "COLOR TV", Rose, Lemon),
            });
            // Old drawings in new light, up the walls of the canyon.
            int drawn = 0;
            for (float s = a + 34f; s < b - 24f; s += 41f, drawn++)
            {
                Frame f = track.At(s);
                int side = drawn % 2 == 0 ? -1 : 1;
                if (Stood.Exists(q => q.side == side && Mathf.Abs(q.s - s) < 27f)) side = -side;
                if (Stood.Exists(q => q.side == side && Mathf.Abs(q.s - s) < 27f)) continue;
                Vector3 flat = V(f.right.x, 0, f.right.z).normalized, face = (Vector3.Cross(flat, Vector3.up) + flat * (side * 0.8f)).normalized;
                Picture(new[] { "sun", "cactus", "star", "shoe", "boot", "sun" }[drawn % 6], f.pos + flat * (side * (W + 5.6f)) + Vector3.up * 9.5f, Vector3.Cross(Vector3.up, face), Vector3.up, 8.5f, new[] { Lemon, Aqua, Rose, Amber }[drawn % 4], new[] { Rose, Lime, Aqua, Violet }[drawn % 4], 0.13f);
                Shine(f.pos + flat * (side * (W + 2f)) + Vector3.up * 9f, 34f, new[] { Lemon, Aqua, Rose, Amber }[drawn % 4], 1.6f);
            }
            Arch();
            Span();
            Town();
            Poles();
            Plants();
            Balloons();
            for (int i = 0; i < 900; i++)
            {
                float s = R(0, track.Length), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + 5f + R(0, 1) * R(4, 120));
                Vector3 p = track.At(s).Point(out1, 0);
                if (ground.Near(p.x, p.z) < 5f) continue;
                float size = R(0, 1) < 0.08f ? R(3f, 7f) : R(0.35f, 1.8f);
                if (ground.Near(p.x, p.z) < size + 3f) continue;
                Boulder(V(p.x, ground.Height(p.x, p.z) + size * 0.15f, p.z), size, R(0.6f, 1f), i);
            }
            // Hoodoos: pillars with hats on.
            for (int i = 0; i < 700 && hoodoos < 70; i++)
            {
                float s = R(0, track.Length), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + R(26f, 150f));
                Vector3 p = track.At(s).Point(out1, 0);
                if (ground.Near(p.x, p.z) < 18f || Relief.Sum(p.x * 0.008f, p.z * 0.008f, 2, 90) < 0.56f || track.Gap(0, s) > -160 && track.Gap(0, s) < 260) continue;
                Hoodoo(V(p.x, ground.Height(p.x, p.z) - 1f, p.z), R(9f, 26f), i);
            }
            Smooth();
        }

        int hoodoos;
        void Hoodoo(Vector3 foot, float high, int seed)
        {
            hoodoos++;
            MeshData mesh = Stone(foot);
            const int rows = 14, sides = 10;
            float r = high * R(0.10f, 0.17f), lean = R(-0.05f, 0.05f);
            int first = mesh.Vertices.Count;
            for (int j = 0; j <= rows; j++)
            {
                float t = (float)j / rows, neck = 1.35f - t * 0.75f + 0.22f * Relief.Value(j * 0.9f, 0, seed) + (j >= rows - 3 ? 0.55f : 0) - (j == rows ? 0.9f : 0);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i % sides * Mathf.PI * 2 / sides, q = r * Mathf.Max(0.05f, neck) * (0.85f + 0.3f * Relief.Hash(i % sides, j / 2, seed));
                    mesh.Raw(foot + V(Mathf.Cos(a) * q + lean * high * t, t * high, Mathf.Sin(a) * q), V(Mathf.Cos(a), 0, Mathf.Sin(a)), new Color32(255, 255, 255, 255), default, new Vector4(99, 1, 0, 0));
                    if (i > 0 && j > 0) { int k = first + j * (sides + 1) + i, u = k - sides - 1; mesh.Quad(u, u - 1, k - 1, k); }
                }
            }
        }

        /// <summary>A natural arch over both roads, where the high lane jumps.</summary>
        void Arch()
        {
            Fork fork = track.Forks[1];
            float s = (fork.Nose + fork.Rejoin) * 0.5f + 26f;
            Frame f = track.At(s);
            Vector3 x = V(f.right.x, 0, f.right.z).normalized * -fork.Side, z = Vector3.Cross(x, Vector3.up);
            Vector3 mid = V(f.pos.x, f.pos.y - 5f, f.pos.z) - x * 15f;
            MeshData mesh = Stone(mid);
            const int along = 44, round = 16;
            int first = mesh.Vertices.Count;
            for (int i = 0; i <= along; i++)
            {
                float a = Mathf.PI * (-0.06f + 1.12f * i / along), thick = 8.5f + 6.5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 2f) + 2.5f * Relief.Value(i * 0.4f, 0, 5);
                Vector3 c = mid + x * (Mathf.Cos(a) * 56f) + Vector3.up * (Mathf.Sin(a) * 47f), out1 = (x * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)).normalized;
                for (int k = 0; k <= round; k++)
                {
                    float b = k % round * Mathf.PI * 2 / round, r = thick * (0.75f + 0.5f * Relief.Sum(i * 0.33f, k % round * 0.9f, 2, 7));
                    Vector3 n = out1 * Mathf.Cos(b) + z * (Mathf.Sin(b) * 1.15f);
                    mesh.Raw(c + n * r, n.normalized, new Color32(255, 255, 255, 255), default, new Vector4(99, 1, 0, 0));
                    if (i > 0 && k > 0) { int v = first + i * (round + 1) + k, u = v - round - 1; mesh.Quad(u - 1, u, v, v - 1); }
                }
            }
        }

        /// <summary>Iron under the road where it leaps the gorge.</summary>
        void Span()
        {
            float mid = track.Length * GorgeAt;
            const float half = 54f;
            for (float d = -half; d < half; d += 9f)
            {
                Frame f = track.At(mid + d), g = track.At(mid + d + 9f);
                MeshData mesh = Solid(f.pos);
                mesh.Use(Stuff.Concrete, C(0.36f, 0.17f, 0.11f), 0.7f);
                float Deep(float at) => 5f + 22f * (at / half) * (at / half);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 a = f.Point(side * 8.4f, -1.4f), b = g.Point(side * 8.4f, -1.4f), c = a - Vector3.up * Deep(d), e = b - Vector3.up * Deep(d + 9f);
                    mesh.Bar(c, e, 0.55f, 6);
                    Tube(c + f.right * (side * 0.75f), e + g.right * (side * 0.75f), side < 0 ? Theme.left : Theme.right, 0.15f);
                    mesh.Use(Stuff.Concrete, C(0.36f, 0.17f, 0.11f), 0.7f);
                    mesh.Bar(a, c, 0.26f, 5);
                    mesh.Bar(d < 0 ? a : c, d < 0 ? e : b, 0.2f, 4);
                }
                mesh.Bar(f.Point(-8.4f, -1.4f) - Vector3.up * Deep(d), f.Point(8.4f, -1.4f) - Vector3.up * Deep(d), 0.22f, 4);
            }
        }

        /// <summary>The one place to stop for a hundred miles.</summary>
        void Town()
        {
            void Block(float s, float out1, float w, float l, float h, Color wall, float lit)
            {
                Frame f = track.At(s);
                Vector3 p = f.Point(out1, 0), x = V(f.right.x, 0, f.right.z).normalized, z = Vector3.Cross(x, Vector3.up);
                p.y = ground.Height(p.x, p.z);
                MeshData mesh = Solid(p);
                mesh.Use(Stuff.Windows, wall, 0.8f, 0, lit, 0.4f);
                mesh.Box(p + Vector3.up * (h * 0.5f - 1f), x * w, Vector3.up * (h * 0.5f + 1f), z * l);
                mesh.Use(Stuff.Plain, wall * 0.7f, 0.8f);
                mesh.Box(p + Vector3.up * h, x * (w + 0.5f), Vector3.up * 0.3f, z * (l + 0.5f));
                Vector3 e = p + Vector3.up * (h + 0.1f);
                Color line = s < 255f ? Rose : s < 262.5f ? Lemon : Aqua;
                Tubes(line, 0.11f, e - x * (w + 0.6f) - z * (l + 0.6f), e + x * (w + 0.6f) - z * (l + 0.6f), e + x * (w + 0.6f) + z * (l + 0.6f), e - x * (w + 0.6f) + z * (l + 0.6f), e - x * (w + 0.6f) - z * (l + 0.6f));
            }
            // Past the stands, on the straight.
            for (int i = 0; i < 5; i++) Block(248f + i * 15f, W + 22f, 5f, 6.6f, 4.6f, i % 2 == 0 ? C(0.80f, 0.62f, 0.44f) : C(0.42f, 0.66f, 0.62f), 1.4f);
            Roadside(232f, 1, 13f, (foot, face) => Sign(foot, face, "cactus", "MIRAGE", "MOTEL", 4.2f, 5f, Rose, Aqua));
            Block(262f, -W - 26f, 6f, 9f, 5f, C(0.86f, 0.82f, 0.74f), 1.4f);
            Roadside(240f, -1, 13f, (foot, face) => Sign(foot, face, "arrow", "GAS", "APEX 98", 3.4f, 6f, Lemon, Ruby));
            Frame g = track.At(256f);
            Vector3 roof = g.Point(-W - 12.5f, 0);
            roof.y = ground.Height(roof.x, roof.z);
            MeshData canopy = Solid(roof);
            Vector3 rx = V(g.right.x, 0, g.right.z).normalized, rz = Vector3.Cross(rx, Vector3.up);
            canopy.Use(Stuff.Plain, C(0.86f, 0.84f, 0.80f), 0.5f);
            canopy.Box(roof + Vector3.up * 5.6f, rx * 6f, Vector3.up * 0.35f, rz * 8f);
            canopy.Use(Stuff.Plain, C(0.70f, 0.14f, 0.10f), 0.4f);
            canopy.Box(roof + Vector3.up * 5.6f, rx * 6.1f, Vector3.up * 0.14f, rz * 8.1f);
            foreach (int i in new[] { -1, 1 })
            {
                canopy.Use(Stuff.Plain, C(0.86f, 0.84f, 0.80f), 0.5f);
                canopy.Bar(roof + rz * (5f * i) - Vector3.up, roof + rz * (5f * i) + Vector3.up * 5.5f, 0.25f, 8);
                Tube(roof + Vector3.up * 5.6f - rx * 6.2f + rz * (8.2f * i), roof + Vector3.up * 5.6f + rx * 6.2f + rz * (8.2f * i), Ruby);
                Tube(roof + Vector3.up * 5.6f + rx * (6.2f * i) - rz * 8.2f, roof + Vector3.up * 5.6f + rx * (6.2f * i) + rz * 8.2f, Ruby);
                canopy.Use(Stuff.Plain, C(0.70f, 0.14f, 0.10f), 0.4f);
                canopy.Box(roof + rz * (2f * i) + Vector3.up * 0.9f, rx * 0.4f, Vector3.up * 0.95f, rz * 0.6f);
            }
            Tank(track.At(330f).Point(W + 30f, 0));
        }

        void Tank(Vector3 p)
        {
            p.y = ground.Height(p.x, p.z);
            MeshData mesh = Solid(p);
            mesh.Use(Stuff.Plain, C(0.45f, 0.36f, 0.30f), 0.6f, 0.3f);
            foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) mesh.Bar(p + V(i * 5f, -2, k * 5f), p + V(i * 3.2f, 17f, k * 3.2f), 0.26f, 5);
            foreach (float y in new[] { 5f, 11f }) foreach (int i in new[] { -1, 1 }) { mesh.Bar(p + V(-4.4f, y, i * 4.4f), p + V(4.4f, y, i * 4.4f), 0.12f, 4); mesh.Bar(p + V(i * 4.4f, y, -4.4f), p + V(i * 4.4f, y, 4.4f), 0.12f, 4); }
            mesh.Use(Stuff.Concrete, C(0.72f, 0.38f, 0.24f), 0.6f);
            mesh.Bar(p + Vector3.up * 17f, p + Vector3.up * 26f, 5.2f, 18);
            mesh.Use(Stuff.Plain, C(0.52f, 0.26f, 0.18f), 0.6f);
            mesh.Bar(p + Vector3.up * 26f, p + Vector3.up * 30f, 5.7f, 18, 0.3f);
            NeonText.Write(mesh, "APEX", p + Vector3.up * 21.5f - Vector3.forward * 5.4f, Vector3.right, Vector3.up, 2.6f, 0.16f, Lemon, Bright);
            foreach (float y in new[] { 17.2f, 25.8f }) Circle(p + Vector3.up * y, V(5.4f, 0, 0), V(0, 0, 5.4f), Rose, 0.12f, 22);
        }

        /// <summary>Telegraph poles along the plain.</summary>
        void Poles()
        {
            Vector3 last = default;
            bool strung = false;
            for (float s = 420f; s < track.Length * 0.99f; s += 46f)
            {
                Frame f = track.At(s);
                Vector3 p = f.Point(-W - 11f, 0), x = V(f.right.x, 0, f.right.z).normalized;
                p.y = ground.Height(p.x, p.z);
                float at = s / track.Length;
                if (ground.Near(p.x, p.z) < 7f || at > CanyonFrom - 0.02f && at < CanyonTo + 0.02f || Mathf.Abs(p.y - f.pos.y) > 9f || at > 0.42f && at < 0.55f) { strung = false; continue; }
                MeshData mesh = Solid(p);
                mesh.Use(Stuff.Concrete, C(0.38f, 0.26f, 0.18f), 0.9f);
                mesh.Bar(p - Vector3.up * 2, p + Vector3.up * 10.5f, 0.2f, 6, 0.14f);
                Vector3 arm = p + Vector3.up * 9.6f;
                mesh.Box(arm, x * 1.5f, Vector3.up * 0.09f, f.forward * 0.09f);
                if (strung)
                    foreach (float k in new[] { -1.35f, 0f, 1.35f })
                    {
                        Vector3 from = last + x * k;
                        for (int i = 1; i <= 6; i++)
                        {
                            float t = i / 6f;
                            Vector3 q = Vector3.Lerp(last, arm, t) + x * k + Vector3.up * (0.25f - 4f * t * (1 - t) * 1.3f);
                            mesh.Use(Stuff.Plain, C(0.06f, 0.05f, 0.05f), 0.8f);
                            mesh.Bar(from, q, 0.028f, 3);
                            from = q;
                        }
                    }
                last = arm;
                strung = true;
            }
        }

        void Plants()
        {
            for (int i = 0, n = 0; i < 6000 && n < 420; i++)
            {
                float s = R(0, track.Length), far = R(0, 1), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + 7f + far * far * 130f);
                Vector3 p = track.At(s).Point(out1, 0);
                if (ground.Near(p.x, p.z) < 6f || Relief.Sum(p.x * 0.01f, p.z * 0.01f, 2, 70) < 0.44f) continue;
                float h = ground.Height(p.x, p.z);
                if (Mathf.Abs(ground.Height(p.x + 2, p.z) - h) > 1.2f) continue;
                float gap = track.Gap(0, s);
                if (gap > -140f && gap < 360f && ground.Near(p.x, p.z) < 44f) continue;
                n++;
                Cactus(V(p.x, h, p.z), R(3.2f, 7.5f), n % 3 == 0 && ground.Near(p.x, p.z) < 30f);
            }
            for (int i = 0, n = 0; i < 9000 && n < 1500; i++)
            {
                float s = R(0, track.Length), far = R(0, 1), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + 3.5f + far * far * 90f);
                Vector3 p = track.At(s).Point(out1, 0);
                if (ground.Near(p.x, p.z) < 2.6f) continue;
                n++;
                p.y = ground.Height(p.x, p.z);
                MeshData mesh = Solid(p);
                mesh.Use(Stuff.Plain, Color.Lerp(C(0.42f, 0.44f, 0.24f), C(0.62f, 0.50f, 0.30f), R(0, 1)), 0.95f);
                float size = R(0.35f, 0.95f);
                for (int k = 0; k < 7; k++)
                {
                    float a = R(0, 6.28f);
                    Vector3 way = V(Mathf.Cos(a), R(0.5f, 1.4f), Mathf.Sin(a)).normalized;
                    mesh.Bar(p - Vector3.up * 0.1f, p + way * size, 0.09f * size, 3, 0.02f);
                }
            }
        }

        void Cactus(Vector3 foot, float high, bool lit)
        {
            MeshData mesh = Solid(foot);
            Color green = C(0.25f, 0.36f, 0.20f) * R(0.8f, 1.15f);
            mesh.Use(Stuff.Cactus, green, 0.8f);
            float r = high * 0.062f;
            mesh.Bar(foot - Vector3.up * 0.4f, foot + Vector3.up * (high - r), r, 9);
            mesh.Bar(foot + Vector3.up * (high - r), foot + Vector3.up * high, r, 9, r * 0.35f);
            Color neon = random.Next(2) == 0 ? Lime : Rose;
            if (lit) for (float y = 0.12f; y < 0.95f; y += 0.075f) Circle(foot + Vector3.up * (y * high), V(r * 1.12f, 0, 0), V(0, 0, r * 1.12f), neon, 0.035f, 9);
            mesh.Use(Stuff.Cactus, green, 0.8f);
            int arms = random.Next(1, 4);
            for (int i = 0; i < arms; i++)
            {
                float a = R(0, 6.28f), at = high * R(0.35f, 0.62f), up = high * R(0.18f, 0.36f), out1 = high * R(0.13f, 0.18f), q = r * 0.72f;
                Vector3 way = V(Mathf.Cos(a), 0, Mathf.Sin(a)), elbow = foot + Vector3.up * at + way * out1;
                mesh.Bar(foot + Vector3.up * (at - q), elbow, q, 7);
                mesh.Bar(elbow - Vector3.up * q, elbow + Vector3.up * up, q, 7);
                mesh.Bar(elbow + Vector3.up * up, elbow + Vector3.up * (up + q), q, 7, q * 0.3f);
            }
        }

        void Balloons()
        {
            Color[] colors = { C(0.85f, 0.16f, 0.12f), C(0.95f, 0.70f, 0.14f), C(0.12f, 0.45f, 0.62f), C(0.92f, 0.90f, 0.84f), C(0.20f, 0.58f, 0.40f), C(0.90f, 0.42f, 0.12f) };
            var at = new[] { V(-140, 150, 760), V(210, 205, 1330), V(520, 170, 700), V(860, 190, 1250), V(1230, 165, 380), V(300, 140, 300), V(-260, 190, 250), V(1500, 200, 960) };
            for (int b = 0; b < at.Length; b++)
            {
                MeshData mesh = Solid(at[b]);
                const int sides = 16, rows = 12;
                for (int i = 0; i < sides; i++)
                {
                    mesh.Use(Stuff.Plain, i % 4 < 2 ? colors[b % 6] : colors[(b + 3) % 6], 0.6f);
                    float a = i * Mathf.PI * 2 / sides, c = (i + 1) * Mathf.PI * 2 / sides;
                    int first = mesh.Vertices.Count;
                    for (int j = 0; j <= rows; j++)
                    {
                        float t = (float)j / rows, r = 13f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t * 0.93f + 0.07f, 1.45f)), 0.72f) + (j == 0 ? 1.0f : 0), y = t * 31f - 14f;
                        foreach (float q in new[] { a, c })
                        {
                            Vector3 n = V(Mathf.Cos(q), t * 2.2f - 1.1f, Mathf.Sin(q)).normalized;
                            mesh.Vertex(at[b] + V(Mathf.Cos(q) * r, y, Mathf.Sin(q) * r), n);
                        }
                        if (j > 0) { int k = first + j * 2; mesh.Quad(k - 1, k - 2, k, k + 1); }
                    }
                }
                Circle(at[b] + Vector3.up * 1.5f, V(13.2f, 0, 0), V(0, 0, 13.2f), b % 2 == 0 ? Aqua : Rose, 0.22f, 30);
                Circle(at[b] - Vector3.up * 9f, V(6.6f, 0, 0), V(0, 0, 6.6f), Lemon, 0.18f, 22);
                mesh.Use(Stuff.Plain, C(0.36f, 0.22f, 0.12f), 0.9f);
                mesh.Box(at[b] - Vector3.up * 21f, V(1.5f, 0, 0), V(0, 1.2f, 0), V(0, 0, 1.5f));
                foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) mesh.Bar(at[b] + V(i * 1.4f, -20f, k * 1.4f), at[b] + V(i * 2.0f, -13f, k * 2.0f), 0.05f, 3);
            }
        }
    }
}
