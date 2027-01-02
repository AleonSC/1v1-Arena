using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>HIGH ORBIT: round the outside of a space station, as the sun comes round the edge of the Earth.</summary>
    sealed class Orbit : World
    {
        static readonly Color White = C(0.80f, 0.81f, 0.84f), Grey = C(0.42f, 0.44f, 0.50f), Gold = C(0.80f, 0.52f, 0.16f);

        public Orbit(Track track) : base(track) { }
        protected override float Floor(Vector3 p) => p.y - 3f;
        protected override float Room(Vector3 p) => Clear(p, 11f) ? 99 : 0;

        public override float Foot(Vector3 p) => p.y - 34f;
        public override bool Pillar(Vector3 p) => false;

        bool Clear(Vector3 p, float room)
        {
            for (int i = 0; i < track.Frames.Length; i += 3) if ((track.Frames[i].pos - p).magnitude < room) return false;
            foreach (var fork in track.Forks)
                for (float s = fork.Nose; s < fork.Rejoin; s += 6f) if ((track.At(fork.Lane, s).pos - p).magnitude < room) return false;
            return true;
        }

        protected override void Fill()
        {
            Keel(0, 0, track.Length);
            foreach (var fork in track.Forks) Keel(fork.Lane, fork.Nose, fork.Rejoin);
            Signs(214f, 92f, 5f, 2.3f, new[]
            {
                ("planet", "ORBIT", "LOUNGE", Rose, Aqua), ("rocket", "TAXI", "TO THE MOON", Lemon, Violet), ("star", "ZERO G", "DANCE CLUB", Aqua, Rose), ("moon", "MOTEL", "NO GRAVITY", Violet, Lemon),
                ("glass", "VOID BAR", "HAPPY HOUR", Lime, Rose), (null, "DUTY FREE", "ALL WORLDS", Aqua, Amber),
            });
            // Pictures made of nothing but light, big enough to steer by.
            var shows = new (Vector3 at, string what, float size, Color a, Color b)[] { (V(60, 150, 640), "planet", 74f, Rose, Aqua), (V(700, 150, 620), "rocket", 66f, Aqua, Rose), (V(960, 142, -60), "star", 60f, Lemon, Violet), (V(-420, 140, -330), "moon", 58f, Violet, Aqua), (V(-820, 130, 160), "planet", 80f, Lemon, Rose), (V(240, 130, -230), "rocket", 52f, Lime, Violet) };
            foreach (var it in shows) { Vector3 face = V(it.at.x - 90f, 0, it.at.z - 130f).normalized; Picture(it.what, it.at, Vector3.Cross(Vector3.up, face), Vector3.up, it.size, it.a, it.b, it.size * 0.009f); }
            Modules();
            Ring(V(-300, 84, 90), 128f, 15f);
            Ring(V(420, 78, 190), 96f, 12f);
            Sails();
            Bay();
            Ferry(V(190, 118, 330), V(0.6f, 0.05f, 0.8f).normalized, 1f);
            Ferry(V(-60, 40, 480), V(-0.7f, 0.0f, -0.7f).normalized, 1.3f);
            Ferry(V(930, 130, 300), V(-0.9f, 0.05f, -0.4f).normalized, 0.9f);
            Ferry(V(-720, 120, 260), V(0.3f, 0, 0.95f).normalized, 1.5f);
            for (int i = 0; i < 60; i++)
            {
                Vector3 p = V(R(-900, 1100), R(-30, 220), R(-600, 800));
                if (!Clear(p, 60f)) continue;
                Boulder(p, R(1.5f, 7f), R(0.6f, 0.9f), i);
            }
            Smooth();
        }

        /// <summary>What holds the road together from below: two tubes, struts and lights.</summary>
        void Keel(int lane, float from, float to)
        {
            float half = lane == 0 ? 6.5f : 3.4f, deep = lane == 0 ? -7f : -5f;
            int i = 0;
            for (float s = from; s < to - 6f; s += 12f, i++)
            {
                float e = Mathf.Min(s + 12f, to);
                Frame f = track.At(lane, s), g = track.At(lane, e);
                MeshData mesh = Solid(f.pos);
                mesh.Use(Stuff.Plain, White, 0.4f, 0.2f);
                mesh.Bar(f.Point(0, deep), g.Point(0, deep), 0.75f, 7);
                mesh.Use(Stuff.Plain, Grey, 0.4f, 0.5f);
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Bar(f.Point(side * half, -1.2f), f.Point(0, deep), 0.24f, 5);
                    mesh.Bar(f.Point(0, deep), g.Point(side * half, -1.2f), 0.18f, 4);
                }
                if (i % 3 == 0)
                    foreach (int side in new[] { -1, 1 })
                    {
                        // Plates and lamps along the sides.
                        float x = (lane == 0 ? W : L) + 0.95f;
                        if (lane == 0 && track.ForkAt(s, 6f) is Fork k && !k.Apart(s) && k.Side == side) continue;
                        mesh.Use(Stuff.Panels, White, 0.45f, 0.1f, 0, R(0, 1));
                        mesh.Box((f.Point(side * x, -1.9f) + g.Point(side * x, -1.9f)) / 2, f.right * 0.22f, f.up * 1.25f, f.forward * 5.4f);
                        mesh.Light(side < 0 ? Theme.left : Theme.right, 4f);
                        mesh.Box((f.Point(side * (x + 0.25f), -1.9f) + g.Point(side * (x + 0.25f), -1.9f)) / 2, f.right * 0.04f, f.up * 0.08f, f.forward * 4.6f);
                    }
            }
        }

        /// <summary>A pressurised tin along `way`, with bands and lit windows.</summary>
        void Module(Vector3 a, Vector3 b, float r, Color paint)
        {
            MeshData mesh = Solid((a + b) / 2);
            Vector3 way = (b - a).normalized;
            float length = (b - a).magnitude;
            mesh.Use(Stuff.Panels, paint, 0.42f, 0.1f, 0, R(0, 1));
            mesh.Bar(a, b, r, 20);
            mesh.Bar(a, a - way * r * 0.5f, r, 20, r * 0.45f);
            mesh.Bar(b, b + way * r * 0.5f, r, 20, r * 0.45f);
            mesh.Use(Stuff.Plain, Grey, 0.35f, 0.6f);
            for (float t = 0; t <= 1.001f; t += 0.5f) mesh.Bar(Vector3.Lerp(a, b, t) - way * 0.35f, Vector3.Lerp(a, b, t) + way * 0.35f, r * 1.05f, 20);
            mesh.Bar(a - way * r * 0.5f, a - way * r * 0.8f, r * 0.45f, 12);
            mesh.Bar(b + way * r * 0.5f, b + way * r * 0.8f, r * 0.45f, 12);
            mesh.Light(C(1f, 0.86f, 0.62f), 5f);
            Vector3 x = Vector3.Cross(way, Vector3.up).normalized;
            for (float t = 2f; t < length - 1.5f; t += 3f)
                foreach (int side in new[] { -1, 1 }) mesh.Bar(a + way * t + x * (side * r * 0.96f) + Vector3.up * r * 0.18f, a + way * t + x * (side * r * 1.012f) + Vector3.up * r * 0.18f, 0.42f, 9, 0.38f);
        }

        void Modules()
        {
            int i = 0;
            for (float s = 210f; s < track.Length - 150f; s += 97f, i++)
            {
                Frame f = track.At(s);
                int side = i % 2 == 0 ? 1 : -1;
                if (track.ForkAt(s, 50f) is Fork fork && fork.Side == side) side = -side;
                float r = R(3.4f, 5.2f), l = R(13, 22);
                Vector3 c = f.Point(side * (W + 9f + r), R(-5f, 2f));
                Shine(f.Point(side * (W + 4f), 9f), 34f, side < 0 ? Theme.left : Theme.right, 0.7f);
                if (i % 3 != 2)
                {
                    Vector3 a = c - f.forward * l * 0.5f, b = c + f.forward * l * 0.5f;
                    Module(a, b, r, i % 5 == 1 ? Gold : White);
                    MeshData mesh = Solid(c);
                    mesh.Use(Stuff.Plain, Grey, 0.4f, 0.5f);
                    mesh.Bar(f.Point(side * (W + 0.6f), -1.6f), c, 0.8f, 8);
                    Beacon(b + f.up * (r + 0.6f), 0.3f, side < 0 ? Theme.left : Theme.right, 3.5f, 0.8f);
                    if (i % 3 == 0) Wing(c + f.up * r, f.up, f.forward, 20f, 5f);
                }
                else Dish(f, side);
            }
        }

        void Dish(in Frame f, int side)
        {
            Vector3 foot = f.Point(side * (W + 1.4f), -1.5f), top = f.Point(side * (W + 11f), 13f), way = (f.right * side * 0.5f + f.up * 0.8f - f.forward * 0.6f).normalized;
            MeshData mesh = Solid(foot);
            mesh.Use(Stuff.Plain, Grey, 0.4f, 0.5f);
            Lattice(mesh, foot, top, 0.6f, 0.1f, 9);
            mesh.Use(Stuff.Panels, White, 0.4f, 0.1f);
            for (int i = 0; i < 4; i++) mesh.Bar(top + way * (i * i * 0.28f), top + way * ((i + 1) * (i + 1) * 0.28f), 0.4f + i * 1.7f, 22, 0.4f + (i + 1) * 1.7f);
            for (int i = 3; i >= 0; i--) mesh.Bar(top + way * ((i + 1) * (i + 1) * 0.28f + 0.1f), top + way * (i * i * 0.28f + 0.12f), 0.35f + (i + 1) * 1.7f, 22, 0.35f + i * 1.7f);
            mesh.Bar(top, top + way * 7f, 0.1f, 5);
            Beacon(top + way * 7f, 0.22f, C(1f, 0.15f, 0.1f), 3f, 0.8f);
        }

        /// <summary>A solar panel: `out1` the way it reaches, `wide` the other way.</summary>
        void Wing(Vector3 root, Vector3 out1, Vector3 wide, float length, float half)
        {
            MeshData mesh = Solid(root);
            mesh.Use(Stuff.Plain, C(0.72f, 0.72f, 0.74f), 0.4f, 0.5f);
            mesh.Bar(root, root + out1 * (length + 2f), 0.22f, 6);
            Vector3 n = Vector3.Cross(out1, wide).normalized;
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 c = root + out1 * (length * 0.5f + 2f) + wide * (k * (half * 0.5f + 0.4f));
                mesh.Use(Stuff.Cells, C(0.10f, 0.16f, 0.42f), 0.22f, 0.3f);
                mesh.Box(c, wide * (half * 0.5f), out1 * (length * 0.5f), n * 0.06f);
                Vector3 w = wide * (half * 0.5f + 0.1f), o = out1 * (length * 0.5f + 0.1f);
                Tubes(k < 0 ? Violet : Aqua, length > 40f ? 0.24f : 0.09f, c - w - o, c + w - o, c + w + o, c - w + o, c - w - o);
            }
        }

        /// <summary>A wheel where people live, turning slowly.</summary>
        void Ring(Vector3 c, float radius, float tube)
        {
            const int sides = 64, round = 14;
            Vector3 up = V(0.16f, 1f, 0.10f).normalized, x = Vector3.Cross(up, Vector3.forward).normalized, z = Vector3.Cross(x, up);
            MeshData mesh = Solid(c);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 p = x * Mathf.Cos(a) + z * Mathf.Sin(a), q = x * Mathf.Cos(b) + z * Mathf.Sin(b);
                mesh.Use(Stuff.Panels, i % 8 == 0 ? Grey : White, 0.42f, 0.1f, 0, (i / 4 * 0.173f) % 1f);
                int first = mesh.Vertices.Count;
                for (int k = 0; k <= round; k++)
                {
                    float t = k * Mathf.PI * 2 / round;
                    float u = k * tube * 0.45f;
                    mesh.Vertex(c + p * (radius + Mathf.Cos(t) * tube * 0.62f) + up * (Mathf.Sin(t) * tube), p * Mathf.Cos(t) + up * Mathf.Sin(t), u, i * radius * 0.098f);
                    mesh.Vertex(c + q * (radius + Mathf.Cos(t) * tube * 0.62f) + up * (Mathf.Sin(t) * tube), q * Mathf.Cos(t) + up * Mathf.Sin(t), u, (i + 1) * radius * 0.098f);
                    if (k > 0) mesh.Quad(first + k * 2 - 2, first + k * 2 - 1, first + k * 2 + 1, first + k * 2);
                }
                mesh.Light(C(1f, 0.84f, 0.58f), 4.5f);
                foreach (float y in new[] { -0.45f, 0f, 0.45f })
                {
                    if ((i * 7 + (int)(y * 10)) % 5 == 0) continue;
                    Vector3 w = (p + q).normalized, along = (q - p) * 0.36f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        float e = Mathf.Sqrt(1 - y * y) * tube * 0.62f + 0.06f;
                        mesh.Box(c + w * (radius * 0.9988f + side * e) + up * (y * tube), along, up * 0.55f, w * 0.08f);
                    }
                }
            }
            foreach (int side in new[] { -1, 1 }) Circle(c + up * (side * tube * 1.02f), x * radius, z * radius, side < 0 ? Theme.left : Rose, 0.42f, 72);
            Circle(c, x * (radius + tube * 0.66f), z * (radius + tube * 0.66f), Theme.right, 0.42f, 72);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3 + 0.2f;
                Vector3 p = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                mesh.Use(Stuff.Panels, White, 0.42f, 0.1f, 0, 0.5f);
                mesh.Bar(c, c + p * (radius - tube * 0.5f), tube * 0.16f, 10);
                mesh.Light(i % 2 == 0 ? Theme.left : Theme.right, 5f);
                mesh.Bar(c + up * tube * 0.17f, c + up * tube * 0.17f + p * (radius - tube * 0.6f), 0.16f, 4);
            }
            Module(c - up * tube * 1.9f, c + up * tube * 1.9f, tube * 0.75f, White);
            Beacon(c + up * tube * 2.6f, 0.8f, C(1f, 0.15f, 0.1f), 9f, 0.9f);
            foreach (int side in new[] { -1, 1 }) Wing(c + up * (side * tube * 2.2f), x * side, z, radius * 0.62f, 13f);
        }

        /// <summary>SOLAR SAIL: the high lane runs between rows of panels.</summary>
        void Sails()
        {
            Fork fork = track.Forks[1];
            for (float s = fork.Nose + 34; s < fork.Rejoin - 24; s += 17f)
            {
                Frame f = track.At(2, s);
                Vector3 out1 = (f.right * -1f + f.up * 0.55f).normalized;
                Wing(f.Point(-L - 0.9f, 0.4f), out1, f.forward, 27f, 6.8f);
                Vector3 in1 = (f.right * 0.35f + f.up * 1f).normalized;
                if (fork.Offset(s) > 27f) Wing(f.Point(L + 1.0f, 0.4f), in1, f.forward, 14f, 6.8f);
            }
        }

        /// <summary>CARGO BAY: a hangar open to space, full of crates.</summary>
        void Bay()
        {
            Fork fork = track.Forks[2];
            Color[] paints = { C(0.72f, 0.30f, 0.08f), C(0.75f, 0.76f, 0.80f), C(0.16f, 0.30f, 0.55f), C(0.68f, 0.52f, 0.12f) };
            int i = 0;
            for (float s = fork.Nose + 46; s < fork.Rejoin - 42; s += 13f, i++)
            {
                Frame f = track.At(3, s);
                MeshData mesh = Solid(f.pos);
                mesh.Beside(f, s, L);
                // Ribs.
                mesh.Use(Stuff.Panels, White, 0.42f, 0.15f, 0, 0.2f);
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Box(f.Point(side * (L + 7.4f), 3.6f), f.right * 0.45f, f.up * 6.6f, f.forward * 0.7f);
                    mesh.Box(f.Point(side * (L + 3.7f), 10.6f), f.right * 4.4f + f.up * (-side * 0.9f), f.up * 0.45f, f.forward * 0.7f);
                }
                Tubes(i % 2 == 0 ? Rose : Aqua, 0.10f, f.Point(-L - 6.8f, -1f), f.Point(-L - 6.8f, 9.6f), f.Point(-L - 0.4f, 10.2f), f.Point(L + 0.4f, 10.2f), f.Point(L + 6.8f, 9.6f), f.Point(L + 6.8f, -1f));
                mesh.Beside(f, s, L);
                mesh.Light(i % 2 == 0 ? C(1f, 0.70f, 0.24f) : C(0.85f, 0.94f, 1f), 8f);
                if (i % 2 == 0) Shine(f.Point(0, 8.5f), 24f, i % 4 == 0 ? C(1f, 0.74f, 0.32f) : C(0.8f, 0.92f, 1f), 1.2f);
                mesh.Box(f.Point(0, 10.8f), f.right * 3.4f, f.up * 0.10f, f.forward * 0.22f);
                Flares(f.pos).Flare(f.Point(0, 10.5f), 4f, i % 2 == 0 ? new Color(1f, 0.7f, 0.25f, 0.35f) : new Color(0.8f, 0.92f, 1f, 0.35f));
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Use(Stuff.Plain, Grey, 0.5f, 0.4f);
                    mesh.Box(f.Point(side * (L + 3.9f), -0.9f) + f.forward * 6.5f, f.right * 3.4f, f.up * 0.2f, f.forward * 6.6f);
                    int high = random.Next(1, 4);
                    for (int k = 0; k < high; k++)
                    {
                        mesh.Use(Stuff.Container, paints[random.Next(4)], 0.5f, 0.1f, 0, R(0, 1));
                        mesh.Box(f.Point(side * (L + 3.9f + R(-0.5f, 0.5f)), 0.65f + k * 2.7f) + f.forward * (6.5f + R(-0.6f, 0.6f)), f.right * 1.9f, f.up * 1.3f, f.forward * 4.6f);
                    }
                }
                mesh.Away();
            }
        }

        void Ferry(Vector3 at, Vector3 way, float size)
        {
            if (!Clear(at, 34f * size)) at += Vector3.up * 46f;
            Vector3 x = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, x);
            MeshData mesh = Solid(at);
            Module(at - way * 11f * size, at + way * 8f * size, 3.6f * size, White);
            mesh.Use(Stuff.Panels, C(0.72f, 0.24f, 0.08f), 0.4f, 0.1f);
            mesh.Bar(at + way * 9.8f * size, at + way * 15f * size, 3.2f * size, 18, 0.9f * size);
            mesh.Use(Stuff.Plain, C(0.015f, 0.02f, 0.03f), 0.06f, 0.3f);
            mesh.Box(at + way * 11.4f * size + up * 1.9f * size, x * 1.5f * size, up * 0.6f * size, way * 1.3f * size);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Use(Stuff.Panels, White, 0.42f, 0.1f);
                mesh.Box(at + x * (side * 6.4f * size) - way * 7f * size, x * 3.4f * size, up * 0.22f * size, way * 3.6f * size);
                mesh.Bar(at + x * (side * 9.6f * size) - way * 12f * size, at + x * (side * 9.6f * size) - way * 2f * size, 1.3f * size, 14, 1.0f * size);
                Vector3 jet = at + x * (side * 9.6f * size) - way * 12.2f * size;
                mesh.Light(C(0.40f, 0.70f, 1f), 14f);
                mesh.Bar(jet, jet + way * 0.2f, 1.0f * size, 14);
                Flares(at).Flare(jet - way, 8f * size, new Color(0.40f, 0.70f, 1f, 0.75f), 2f);
                Beams(at).Cone(jet, jet - way * 26f * size, 0.9f * size, 0.2f, new Color(0.45f, 0.75f, 1f, 0.6f), 12);
            }
        }
    }
}
