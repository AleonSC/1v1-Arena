using System.Collections.Concurrent;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>BREAKWATER: a container port in a storm at night.</summary>
    sealed class Harbour : World
    {
        const float Quay = 7.3f, Cell = 44f;
        readonly Ground ground;
        readonly ConcurrentDictionary<(int, int), bool> land = new ConcurrentDictionary<(int, int), bool>(); // the ground is worked out by several threads
        static readonly Color[] Boxes = { C(0.55f, 0.12f, 0.09f), C(0.10f, 0.24f, 0.46f), C(0.72f, 0.34f, 0.07f), C(0.12f, 0.36f, 0.27f), C(0.62f, 0.62f, 0.60f), C(0.18f, 0.42f, 0.55f), C(0.60f, 0.48f, 0.12f), C(0.34f, 0.12f, 0.16f) };

        protected override float Floor(Vector3 p) => IsLand(p.x, p.z) ? Quay : -3f;
        protected override bool Blocks(Vector3 a, Vector3 b, Vector3 c) => ground.Inside(a, b, c);
        protected override float Room(Vector3 p) => ground.Near(p.x, p.z);

        public override float Foot(Vector3 p) => IsLand(p.x, p.z) ? Quay - 1 : -4;
        public override bool Pillar(Vector3 p) => p.y < 27f;

        bool OnBridge(int lane, float s) => track.At(lane, s).pos.y > 14.5f && track.Wrap(s) > track.Length * 0.44f && track.Wrap(s) < track.Length * 0.72f;

        bool IsLand(float x, float z)
        {
            var cell = (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
            return land.GetOrAdd(cell, c => ground.Near((c.Item1 + 0.5f) * Cell, (c.Item2 + 0.5f) * Cell, false) < 52f);
        }

        public Harbour(Track track) : base(track)
        {
            ground = new Ground(track, OnBridge) { Bank = 0.9f, Cut = 1.2f, Under = 1.15f };
            ground.Natural = (x, z, near, around) => IsLand(x, z) ? Quay : -9f;
        }

        protected override void Fill()
        {
            Lay(ground, 80f, 4f, 11f, -8.5f);
            var water = new MeshData();
            void Sheet(float x0, float z0, float x1, float z1)
            {
                int P(float x, float z) => water.Raw(new Vector3(x, 0, z), Vector3.up, new Color32(255, 255, 255, 255), default);
                water.Quad(P(x0, z0), P(x0, z1), P(x1, z1), P(x1, z0));
            }
            const float X0 = -9 * Cell, X1 = 34 * Cell, Z0 = -15 * Cell, Z1 = 26 * Cell, Far = 5000;
            Sheet(-Far, -Far, Far, Z0); Sheet(-Far, Z1, Far, Far); Sheet(-Far, Z0, X0, Z1); Sheet(X1, Z0, Far, Z1);
            for (float x = X0; x < X1; x += Cell)
                for (float z = Z0; z < Z1; z += Cell)
                {
                    // Not under the quay: the dry dock goes down below the sea.
                    bool inland = IsLand(x + 1, z + 1);
                    Fork dock = track.Forks[0];
                    bool below = false;
                    for (float s = dock.Nose; s < dock.Rejoin; s += 8f) { Vector3 p = track.At(1, s).pos; if (p.x > x - 9 && p.x < x + Cell + 9 && p.z > z - 9 && p.z < z + Cell + 9) below = true; }
                    if (!(inland && below)) Sheet(x, z, x + Cell, z + Cell);
                }
            Pieces.Add(new Piece { name = "Water", surface = Surface.Water, mesh = water });

            Signs(230f, 74f, 7f, 2.5f, new[]
            {
                ("anchor", "DOCK 7", "NIGHT SHIFT", Aqua, Ruby), ("glass", "PORT BAR", "OPEN LATE", Rose, Aqua), ("fish", "FISH", "24 HOURS", Amber, Aqua), (null, "HOTEL", "SEA VIEW", Ruby, Lemon),
                ("wave", "TIDE", "KARAOKE", Violet, Lime), ("anchor", "INK", "TATTOO", Lime, Rose), (null, "NOODLES", "HOT 24H", Rose, Amber), ("star", "CARGO", "CASINO", Lemon, Violet),
            });
            Yard();
            Edges();
            Cranes();
            Ship(V(-90f, 0, 60f), Vector3.forward, 1f, 1);
            Ship(V(1230f, 0, 330f), V(0.96f, 0, -0.28f).normalized, 1f, 2);
            Ship(V(500f, 0, 620f), V(0.10f, 0, 1f).normalized, 0.62f, 3);
            Bridge();
            Stacks();
            Light(V(-70f, 0, 930f));
            for (int i = 0; i < 26; i++)
            {
                Vector3 p = V(R(-500, 1700), 1.2f, R(-700, 1200));
                if (ground.Near(p.x, p.z) < 80 || IsLand(p.x, p.z)) continue;
                Solid(p).Use(Stuff.Plain, i % 2 == 0 ? C(0.6f, 0.08f, 0.06f) : C(0.06f, 0.4f, 0.16f), 0.5f);
                Solid(p).Bar(p - Vector3.up * 1.5f, p + Vector3.up * 2.6f, 1.3f, 8, 0.35f);
                Beacon(p + Vector3.up * 3f, 0.22f, i % 2 == 0 ? C(1f, 0.12f, 0.08f) : C(0.1f, 1f, 0.4f), 4f, 0.8f);
            }
        }

        void Box20(MeshData mesh, Vector3 c, Vector3 along, int color, bool door)
        {
            Vector3 across = Vector3.Cross(Vector3.up, along);
            mesh.Use(Stuff.Container, Boxes[color % Boxes.Length] * R(0.7f, 1.1f), 0.55f, 0.1f, 0, (color * 0.137f) % 1f);
            mesh.Box(c, along * 6.05f, Vector3.up * 1.27f, across * 1.2f);
        }

        /// <summary>Boxes in rows on every bit of quay the road leaves free.</summary>
        void Yard()
        {
            Vector3 min = V(-200, 0, -500), max = V(1300, 0, 900);
            for (float x = min.x; x < max.x; x += Cell / 2)
                for (float z = min.z; z < max.z; z += Cell / 2)
                {
                    float cx = x + Cell / 4, cz = z + Cell / 4;
                    float near = ground.Near(cx, cz);
                    if (near < 19f || !IsLand(cx, cz)) continue;
                    float stand = track.Gap(track.Length - 130f, Closest(cx, cz));
                    if (near < 48f && stand > 0 && stand < 340f) continue; // the grandstands
                    var centre = V(cx, Quay, cz);
                    float pick = R(0, 1);
                    MeshData mesh = Solid(centre);
                    if (pick < 0.72f)
                    {
                        bool turned = Relief.Hash(Mathf.FloorToInt(cx / 88), Mathf.FloorToInt(cz / 88), 4) < 0.5f;
                        Vector3 along = turned ? Vector3.right : Vector3.forward, across = Vector3.Cross(Vector3.up, along);
                        int most = near > 34 ? 5 : 3;
                        for (int row = -3; row <= 3; row++)
                        {
                            int high = Mathf.Clamp(Mathf.RoundToInt(R(0.2f, most + 0.6f)), 0, most), color = random.Next(40);
                            for (int k = 0; k < high; k++) Box20(mesh, centre + across * (row * 2.6f) + Vector3.up * (1.3f + k * 2.6f), along, R(0, 1) < 0.5f ? color : random.Next(40), false);
                        }
                    }
                    else if (pick < 0.80f) Mast(centre);
                    else if (pick < 0.88f && near > 26f)
                    {
                        float seed = R(0, 1);
                        House(centre, V(8.6f, 0, 0), V(0, 0, 9.6f), R(7, 10), 2.4f, C(0.30f, 0.33f, 0.36f), C(0.22f, 0.25f, 0.29f), Stuff.Concrete, 2.2f, seed, new[] { Aqua, Rose, Amber, Lime }[random.Next(4)]);
                    }
                }
        }

        float Closest(float x, float z)
        {
            float best = float.MaxValue, at = 0;
            for (int i = 0; i < track.Frames.Length; i += 6)
            {
                Vector3 p = track.Frames[i].pos;
                float d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z);
                if (d < best) { best = d; at = i * track.Step; }
            }
            return at;
        }

        void Mast(Vector3 foot)
        {
            MeshData mesh = Solid(foot);
            mesh.Use(Stuff.Plain, C(0.40f, 0.42f, 0.45f), 0.4f, 0.6f);
            mesh.Bar(foot, foot + Vector3.up * 31f, 0.42f, 8, 0.2f);
            mesh.Box(foot + Vector3.up * 31f, V(2.6f, 0, 0), V(0, 0.18f, 0), V(0, 0, 2.6f));
            foreach (int i in new[] { -1, 1 })
                foreach (int k in new[] { -1, 1 })
                {
                    Vector3 p = foot + V(i * 2.2f, 30.5f, k * 2.2f);
                    mesh.Light(C(0.90f, 0.96f, 1f), 16f);
                    mesh.Box(p, V(0.75f, 0, 0), V(0, 0.22f, 0), V(0, 0, 0.75f));
                    Flares(p).Flare(p, 7f, new Color(0.75f, 0.88f, 1f, 0.42f), 1.5f);
                }
            Shine(foot + Vector3.up * 27f, 62f, C(0.80f, 0.92f, 1f), 1.5f);
            Beams(foot).Cone(foot + Vector3.up * 30f, foot + Vector3.up * 2f, 2.2f, 17f, new Color(0.7f, 0.85f, 1f, 0.10f), 18);
        }

        /// <summary>Kerbs, tyres and lamps along the water's edge.</summary>
        void Edges()
        {
            for (int i = -8; i < 32; i++)
                for (int k = -14; k < 24; k++)
                {
                    float x = i * Cell, z = k * Cell, m = Cell / 2;
                    bool here = IsLand(x + m, z + m);
                    foreach (bool alongZ in new[] { true, false })
                    {
                        if (here == (alongZ ? IsLand(x - m, z + m) : IsLand(x + m, z - m))) continue;
                        Vector3 mid = alongZ ? V(x, Quay, z + m) : V(x + m, Quay, z), run = alongZ ? Vector3.forward : Vector3.right, sea = (alongZ ? Vector3.right : Vector3.forward) * (here ? -1 : 1);
                        if (ground.Near(mid.x, mid.z, false) < 16f) continue;
                        // The land slopes off over a few metres here: hide that behind a wall.
                        MeshData mesh = Solid(mid);
                        mesh.Use(Stuff.Concrete, C(0.36f, 0.37f, 0.38f), 0.7f);
                        mesh.Box(mid + sea * 3.4f - Vector3.up * 5f, run * m, Vector3.up * 5.25f, sea * 1.4f);
                        mesh.Use(Stuff.Plain, C(0.66f, 0.50f, 0.08f), 0.6f);
                        mesh.Box(mid + sea * 4.3f + Vector3.up * 0.42f, run * m, Vector3.up * 0.18f, sea * 0.5f);
                        mesh.Use(Stuff.Plain, C(0.05f, 0.05f, 0.055f), 0.9f);
                        for (int t = -3; t <= 3; t++) mesh.Bar(mid + run * (t * 6f) + sea * 4.9f - Vector3.up * 1.2f, mid + run * (t * 6f) + sea * 4.9f - Vector3.up * 5.4f, 0.55f, 8);
                        Tube(mid + sea * 5.0f - run * m - Vector3.up * 0.4f, mid + sea * 5.0f + run * m - Vector3.up * 0.4f, Relief.Hash(i / 4, k / 4, 6) < 0.5f ? Aqua : Rose, 0.13f);
                        Vector3 lamp = mid + sea * 3.6f;
                        mesh.Use(Stuff.Plain, C(0.3f, 0.31f, 0.33f), 0.5f, 0.5f);
                        mesh.Bar(lamp, lamp + Vector3.up * 6f, 0.12f, 6);
                        Beacon(lamp + Vector3.up * 6.2f, 0.3f, C(1f, 0.72f, 0.36f), 3.4f, 0.7f, 12f);
                    }
                }
        }

        void Cranes()
        {
            int count = 0;
            for (float s = 60; s < track.Length && count < 12; s += 118f)
            {
                Frame f = track.At(s);
                if (f.pos.y > 13) continue;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 way = V(f.right.x, 0, f.right.z).normalized * side;
                    // Squared up to the quay.
                    way = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? V(Mathf.Sign(way.x), 0, 0) : V(0, 0, Mathf.Sign(way.z));
                    float edge = 0;
                    for (float d = 24; d < 100; d += 2) if (!IsLand(f.pos.x + way.x * d, f.pos.z + way.z * d)) { edge = d; break; }
                    if (edge < 46f) continue;
                    Vector3 at = V(f.pos.x + way.x * edge, Quay, f.pos.z + way.z * edge);
                    bool room = true;
                    for (float d = -24; d <= 0; d += 6) foreach (int k in new[] { -1, 0, 1 }) { Vector3 q = at + way * d + Vector3.Cross(Vector3.up, way) * (k * 14f); if (ground.Near(q.x, q.z) < 7f) room = false; }
                    for (float d = 12; d <= 60; d += 12) if (ground.Near(at.x + way.x * d, at.z + way.z * d) < 14f) room = false;
                    if (!room) continue;
                    Crane(at, way, count % 3 == 1 ? C(0.10f, 0.26f, 0.55f) : count % 3 == 2 ? C(0.78f, 0.78f, 0.76f) : C(0.72f, 0.10f, 0.07f), count % 2 == 0);
                    count++;
                    break;
                }
            }
        }

        /// <summary>One of the big ones that lift boxes off ships, its boom out over the water.</summary>
        void Crane(Vector3 at, Vector3 sea, Color paint, bool lowered)
        {
            MeshData mesh = Solid(at);
            Vector3 run = Vector3.Cross(Vector3.up, sea), up = Vector3.up;
            mesh.Use(Stuff.Plain, paint, 0.45f, 0.1f);
            void Beam(Vector3 a, Vector3 b, float half) { Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? up : run).normalized, y = Vector3.Cross(x, way); mesh.Box((a + b) / 2, x * half, (b - a) / 2, y * half); }
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 front = at - sea * 3f + run * (12f * k), back = at - sea * 25f + run * (12f * k);
                Beam(front, front + up * 46f, 0.95f);
                Beam(back, back + up * 46f, 0.95f);
                Beam(front + up * 13f, back + up * 13f, 0.7f);
                Beam(front + up * 45f, back + up * 45f, 0.8f);
                Beam(front + up * 14f, back + up * 44f, 0.42f);
                Beam(front + up * 46f, at - sea * 10f + run * (4f * k) + up * 74f, 0.6f);
                Beam(back + up * 46f, at - sea * 10f + run * (4f * k) + up * 74f, 0.5f);
            }
            foreach (float d in new[] { -3f, -25f }) foreach (float y in new[] { 13f, 45f }) Beam(at + sea * d - run * 12f + up * y, at + sea * d + run * 12f + up * y, 0.7f);
            Beam(at - sea * 10f - run * 4f + up * 74f, at - sea * 10f + run * 4f + up * 74f, 0.6f);
            Vector3 hinge = at - sea * 1f + up * 47f, tip = lowered ? hinge + sea * 58f : hinge + sea * 22f + up * 52f;
            foreach (int k in new[] { -1, 1 })
            {
                Beam(at - sea * 40f + run * (3.2f * k) + up * 47f, hinge + run * (3.2f * k), 0.75f);
                Beam(hinge + run * (3.2f * k), tip + run * (3.2f * k), 0.75f);
                mesh.Use(Stuff.Plain, C(0.3f, 0.3f, 0.32f), 0.4f, 0.6f);
                foreach (float t in new[] { 0.5f, 0.95f }) mesh.Bar(at - sea * 10f + run * (3.4f * k) + up * 74f, Vector3.Lerp(hinge, tip, t) + run * (3.2f * k), 0.16f, 4);
                mesh.Bar(at - sea * 10f + run * (3.4f * k) + up * 74f, at - sea * 38f + run * (3.2f * k) + up * 47f, 0.16f, 4);
                mesh.Use(Stuff.Plain, paint, 0.45f, 0.1f);
            }
            for (int i = 1; i < 8; i++) Beam(Vector3.Lerp(hinge, tip, i / 8f) - run * 3.2f, Vector3.Lerp(hinge, tip, i / 8f) + run * 3.2f, 0.3f);
            // Traced in neon, so that the skyline reads from the far side of the harbour.
            Color line = new[] { Aqua, Rose, Amber, Lime, Violet }[Mathf.FloorToInt(Mathf.Abs(at.x + at.z)) % 5];
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 front = at - sea * 1.9f + run * (13.1f * k), back = at - sea * 26.1f + run * (13.1f * k), crown = at - sea * 10f + run * (4.8f * k) + up * 74f;
                Tubes(line, 0.17f, front, front + up * 46f, crown, back + up * 46f, back);
                Tube(front + up * 13f, back + up * 13f, line, 0.17f);
                Tube(hinge + run * (4.1f * k), tip + run * (4.1f * k), line, 0.17f);
            }
            Tube(at - sea * 1.9f - run * 12f + up * 13f, at - sea * 1.9f + run * 12f + up * 13f, line, 0.17f);
            Tube(at - sea * 26.1f - run * 12f + up * 13f, at - sea * 26.1f + run * 12f + up * 13f, line, 0.17f);
            // The machine house, the cab, and a box on its way down.
            mesh.Use(Stuff.Windows, C(0.62f, 0.63f, 0.62f), 0.6f, 0, 2f, 0.3f);
            mesh.Box(at - sea * 30f + up * 51f, run * 5f, up * 3f, sea * 8f);
            if (lowered)
            {
                Vector3 load = hinge + sea * 30f;
                mesh.Box(load - up * 3.4f, run * 1.6f, up * 1.6f, sea * 1.6f);
                mesh.Use(Stuff.Plain, C(0.2f, 0.2f, 0.2f), 0.5f);
                foreach (int k in new[] { -1, 1 }) mesh.Bar(load + run * (k * 2.4f) + sea * 5f, load + run * (k * 2.4f) + sea * 5f - up * 19f, 0.07f, 3);
                Box20(mesh, load + sea * 5f - up * 20f, run, random.Next(30), false);
            }
            foreach (float t in new[] { 0.06f, 0.3f, 0.55f, 0.8f })
            {
                Vector3 p = Vector3.Lerp(hinge, tip, t) - up * 1f;
                mesh.Light(C(0.95f, 0.97f, 1f), 14f);
                mesh.Box(p, run * 1.2f, up * 0.14f, sea * 0.4f);
                Flares(at).Flare(p, 5.5f, new Color(0.85f, 0.92f, 1f, 0.45f));
            }
            Shine(at - sea * 12f + up * 36f, 75f, C(0.90f, 0.95f, 1f), 1.7f);
            if (lowered) Shine(at + sea * 28f + up * 38f, 70f, C(0.90f, 0.95f, 1f), 1.5f);
            Beams(at).Cone(Vector3.Lerp(hinge, tip, 0.06f) - up, at - sea * 6f, 1f, 15f, new Color(0.8f, 0.9f, 1f, 0.09f), 16);
            Beacon(at - sea * 10f + up * 75.2f, 0.4f, C(1f, 0.10f, 0.06f), 7f, 0.9f);
            Beacon(tip + up * 1.2f, 0.35f, C(1f, 0.10f, 0.06f), 6f, 0.9f);
        }

        /// <summary>A ship full of boxes. `bow` is the way it points, from its stern at `at`.</summary>
        void Ship(Vector3 at, Vector3 bow, float size, int seed)
        {
            Vector3 side = Vector3.Cross(Vector3.up, bow), up = Vector3.up;
            float length = 285f * size, beam = 18f * size, deck = 17f * size;
            Color hull = seed == 1 ? C(0.09f, 0.13f, 0.20f) : seed == 2 ? C(0.42f, 0.07f, 0.06f) : C(0.07f, 0.22f, 0.24f), keel = C(0.40f, 0.09f, 0.07f);
            MeshData mesh = Solid(at + bow * length * 0.5f);
            const int n = 26;
            int before = -1;
            Color rail = seed == 1 ? Rose : seed == 2 ? Aqua : Amber;
            var edge = new Vector3[2];
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, nose = Mathf.Clamp01((t - 0.80f) / 0.20f), tail = Mathf.Clamp01((0.07f - t) / 0.07f);
                float wide = beam * Mathf.Sqrt(Mathf.Max(0, 1 - nose * nose)) * (1 - tail * 0.18f), high = deck + nose * nose * 5.5f * size;
                Vector3 c = at + bow * (t * length);
                int k = mesh.Vertices.Count;
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 normal = (side * s + bow * nose * 0.9f - bow * tail * 0.3f).normalized;
                    foreach (var (y, w, col) in new[] { (-3f, 0.80f, keel), (1.6f, 0.93f, keel), (1.7f, 0.93f, hull), (high, 1f, hull) })
                    {
                        mesh.Use(Stuff.Concrete, col, 0.5f);
                        mesh.Vertex(c + side * (s * wide * w) + bow * (nose * y * 0.45f) + up * y, normal, t * 60, y);
                    }
                }
                for (int e = 0; e < 2; e++)
                {
                    Vector3 p = c + side * ((e * 2 - 1) * (wide + 0.15f)) + bow * (nose * high * 0.45f) + up * (high - 0.4f);
                    if (i > 0) { Tube(edge[e], p, rail, 0.16f); Tube(edge[e] - up * (deck * 0.62f), p - up * (deck * 0.62f), rail, 0.10f); }
                    edge[e] = p;
                }
                mesh.Use(Stuff.Plain, C(0.34f, 0.20f, 0.16f), 0.8f);
                mesh.Vertex(c - side * wide + bow * (nose * high * 0.45f) + up * (high - 1.2f), up);
                mesh.Vertex(c + side * wide + bow * (nose * high * 0.45f) + up * (high - 1.2f), up);
                if (before >= 0)
                {
                    foreach (int j in new[] { 0, 2 })
                    {
                        mesh.Quad(before + j + 1, before + j, k + j, k + j + 1);
                        mesh.Quad(before + 4 + j, before + 5 + j, k + 5 + j, k + 4 + j);
                    }
                    mesh.Quad(before + 8, k + 8, k + 9, before + 9);
                }
                else mesh.Quad(k + 3, k + 7, k + 4, k + 0);
                before = k;
            }
            foreach (int s in new[] { -1, 1 }) NeonText.Write(mesh, seed == 1 ? "APEX LINE" : seed == 2 ? "MIDNIGHT STAR" : "NORDLYS", at + bow * (length * 0.46f) + side * (s * (beam + 0.25f)) + up * (deck * 0.68f), Vector3.Cross(up, side * -s), up, 6.2f * size, 0.30f, seed == 2 ? Amber : Aqua, Bright);
            // Boxes on deck, in bays.
            for (float t = 0.20f; t < 0.86f; t += 14.2f / length)
            {
                float wide = beam * (t > 0.78f ? 0.72f : 0.95f);
                int across = Mathf.FloorToInt(wide / 1.3f), most = t > 0.75f ? 3 : 6;
                for (int i = 0; i < across; i++)
                {
                    int high = Mathf.Clamp(most - random.Next(3) + (random.Next(5) == 0 ? -2 : 0), 1, 7);
                    for (int k = size < 1 ? Mathf.Max(0, high - 2) : 0; k < high; k++)
                    {
                        if (k < high - 1 && i > 0 && i < across - 1) continue; // nobody sees those inside
                        Box20(mesh, at + bow * (t * length) + side * ((i - (across - 1) * 0.5f) * 2.6f) + up * (deck + 1.2f + k * 2.6f), bow, random.Next(40), false);
                    }
                }
            }
            // The bridge and the funnel.
            Vector3 house = at + bow * (length * 0.12f) + up * deck;
            mesh.Use(Stuff.Windows, C(0.80f, 0.80f, 0.78f), 0.5f, 0, 3f, 0.55f);
            mesh.Box(house + up * 12f * size, side * (beam * 0.72f), up * 12f * size, bow * 6.5f * size);
            mesh.Box(house + up * 26.5f * size, side * (beam * 1.02f), up * 2.2f * size, bow * 4.5f * size);
            mesh.Use(Stuff.Plain, hull * 1.6f, 0.5f);
            mesh.Box(house - bow * 13f * size + up * 12f * size, side * 4f * size, up * 12f * size, bow * 4.5f * size);
            mesh.Use(Stuff.Plain, C(0.8f, 0.8f, 0.8f), 0.5f);
            mesh.Bar(house + up * 28f * size, house + up * 42f * size, 0.5f, 6, 0.2f);
            for (float t = 0.2f; t < 0.9f; t += 0.23f) Shine(at + bow * (t * length) + up * (deck + 30f * size), 62f, C(1f, 0.82f, 0.58f), 1.2f);
            Beacon(house + up * 42.5f * size, 0.4f, C(1f, 1f, 1f), 7f, 0.9f, 14f);
            foreach (int s in new[] { -1, 1 })
                for (float t = 0.05f; t < 0.97f; t += 0.08f)
                {
                    Vector3 p = at + bow * (t * length) + side * (s * beam * (t > 0.84f ? 0.5f : 1f)) + up * (deck + 1.5f);
                    Beacon(p, 0.24f, C(1f, 0.80f, 0.50f), 3.2f, 0.55f, 11f);
                }
        }

        /// <summary>The way back over the harbour mouth hangs from two towers.</summary>
        void Bridge()
        {
            float from = track.Length * 0.475f, to = track.Length * 0.665f, a = Mathf.Lerp(from, to, 0.20f), b = Mathf.Lerp(from, to, 0.80f);
            const float out1 = W + 2.4f, rise = 64f;
            Color paint = C(0.62f, 0.14f, 0.08f);
            foreach (float s in new[] { a, b })
            {
                Frame f = track.At(s);
                MeshData mesh = Solid(f.pos);
                Vector3 flat = V(f.right.x, 0, f.right.z).normalized, ahead = Vector3.Cross(flat, Vector3.up);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 p = V(f.pos.x, 0, f.pos.z) + flat * (side * (out1 + 1.2f));
                    mesh.Use(Stuff.Concrete, C(0.38f, 0.38f, 0.40f), 0.7f);
                    mesh.Box(p + Vector3.up * 1f, flat * 5f, Vector3.up * 5f, ahead * 8f);
                    mesh.Use(Stuff.Plain, paint, 0.45f, 0.1f);
                    float top = f.pos.y + rise + 2;
                    mesh.Box(p + Vector3.up * (top / 2), flat * 1.5f, Vector3.up * (top / 2), ahead * 2.3f);
                    mesh.Light(side < 0 ? Theme.left : Theme.right, 5f);
                    Shine(p + V(0, f.pos.y + 22f, 0) - ahead * 12f, 60f, C(1f, 0.62f, 0.42f), 1.3f);
                    mesh.Box(p + Vector3.up * (f.pos.y + rise * 0.5f) - ahead * 2.36f, flat * 0.12f, Vector3.up * (rise * 0.44f), ahead * 0.05f);
                    Beacon(p + Vector3.up * (top + 1.2f), 0.6f, C(1f, 0.10f, 0.06f), 10f, 0.95f);
                    Beams(p).Cone(p + V(0, f.pos.y + 3, 0) - ahead * 8, p + V(0, f.pos.y + rise, 0) - ahead * 3, 0.8f, 7f, new Color(1f, 0.55f, 0.35f, 0.18f));
                }
                foreach (float y in new[] { 13f, 36f, rise - 3f })
                {
                    mesh.Use(Stuff.Plain, paint, 0.45f, 0.1f);
                    mesh.Box(f.pos + Vector3.up * y, flat * (out1 + 1f), Vector3.up * 1.9f, ahead * 1.5f);
                }
            }
            float Cable(float s)
            {
                if (s < a) { float t = (s - from) / (a - from); return Mathf.Lerp(1.5f, rise, t * t * 0.45f + t * 0.55f); }
                if (s > b) { float t = (to - s) / (to - b); return Mathf.Lerp(1.5f, rise, t * t * 0.45f + t * 0.55f); }
                float m = (s - a) / (b - a) * 2 - 1;
                return Mathf.Lerp(4f, rise, m * m);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 last = default;
                int i = 0;
                for (float s = from; s <= to; s += 9f, i++)
                {
                    Frame f = track.At(s);
                    Vector3 deck = f.Point(side * out1, 0), p = deck + Vector3.up * Cable(s);
                    MeshData mesh = Solid(p);
                    mesh.Use(Stuff.Plain, paint * 0.9f, 0.45f, 0.1f);
                    if (i > 0) mesh.Bar(last, p, 0.42f, 6);
                    mesh.Use(Stuff.Plain, C(0.34f, 0.35f, 0.38f), 0.4f, 0.6f);
                    if (p.y - deck.y > 2f) mesh.Bar(deck - Vector3.up * 1.2f, p, 0.09f, 4);
                    Color cable = side < 0 ? Theme.left : Theme.right;
                    Vector3 inward = f.right * (-0.45f * side);
                    if (i > 0) Tube(last + inward, p + inward, cable, 0.17f);
                    if (i % 3 == 0 && p.y - deck.y > 4f) Tube(deck + Vector3.up * 1.6f, p, Color.Lerp(cable, Lemon, 0.3f), 0.07f);
                    if (i % 2 == 0) Beacon(p + Vector3.up * 0.7f, 0.2f, C(1f, 0.86f, 0.62f), 2.6f, 0.6f, 10f);
                    last = p;
                }
            }
            for (float s = from; s < to; s += 14f)
            {
                // Bracing below the deck.
                Frame f = track.At(s), g = track.At(s + 14f);
                MeshData mesh = Solid(f.pos);
                mesh.Use(Stuff.Plain, paint * 0.8f, 0.5f, 0.1f);
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Bar(f.Point(side * W, -5.2f), g.Point(side * W, -5.2f), 0.35f, 5);
                    mesh.Bar(f.Point(side * W, -5.2f), g.Point(side * W, -1.2f), 0.22f, 4);
                    mesh.Bar(f.Point(side * W, -1.2f), f.Point(side * W, -5.2f), 0.22f, 4);
                }
                mesh.Bar(f.Point(-W, -5.2f), f.Point(W, -5.2f), 0.25f, 4);
            }
        }

        /// <summary>STACKS: a slit between boxes piled four and five high.</summary>
        void Stacks()
        {
            Fork fork = track.Forks[2];
            int i = 0;
            for (float s = fork.Nose + 44; s < fork.Rejoin - 40; s += 12.9f, i++)
            {
                Frame f = track.At(3, s);
                Vector3 ahead = V(f.forward.x, 0, f.forward.z).normalized, right = Vector3.Cross(Vector3.up, ahead);
                MeshData mesh = Solid(f.pos);
                foreach (int side in new[] { -1, 1 })
                    for (int deep = 0; deep < 2; deep++)
                    {
                        if (side != fork.Side && deep > 0 && fork.Offset(s) < 27f) continue;
                        int high = 4 + random.Next(2) + deep;
                        for (int k = 0; k < high; k++)
                        {
                            mesh.Beside(f, s, L);
                            Box20(mesh, f.pos + right * (side * (L + 2.5f + deep * 2.7f + R(-0.12f, 0.12f))) + Vector3.up * (0.4f + k * 2.6f), ahead, random.Next(40), false);
                            mesh.Away();
                        }
                    }
                if (i % 2 == 1)
                    foreach (int side in new[] { -1, 1 }) { Vector3 p = f.pos + right * (side * (L + 1.12f)) + ahead * 6.4f; Tube(p + Vector3.up * 0.4f, p + Vector3.up * 10.4f, (i / 2 + (side > 0 ? 1 : 0)) % 2 == 0 ? Rose : Aqua, 0.10f); }
                if (i % 5 == 2)
                {
                    // One laid across the top, with lamps under it.
                    Vector3 c = f.pos + Vector3.up * 14.6f;
                    Box20(mesh, c + right * 3f, right, random.Next(40), false);
                    Box20(mesh, c - right * 9.2f, right, random.Next(40), false);
                    Shine(c - Vector3.up * 4f, 26f, C(1f, 0.74f, 0.36f), 1.6f);
                    foreach (int k in new[] { -1, 1 }) Beacon(c + right * (k * 3f) - Vector3.up * 1.5f, 0.35f, C(1f, 0.74f, 0.36f), 4f, 0.7f, 14f);
                }
                if (i % 2 == 0)
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector3 p = f.pos + right * (side * (L + 1.15f)) + Vector3.up * 5.4f;
                        mesh.Light(side < 0 ? C(1f, 0.70f, 0.32f) : C(0.75f, 0.92f, 1f), 11f);
                        mesh.Box(p, ahead * 0.9f, Vector3.up * 0.09f, right * 0.09f);
                        Flares(p).Flare(p, 2.6f, side < 0 ? new Color(1f, 0.70f, 0.32f, 0.5f) : new Color(0.75f, 0.92f, 1f, 0.5f));
                    }
            }
        }

        void Light(Vector3 at)
        {
            for (int i = 0; i < 40; i++) Boulder(at + V(R(-26, 26), R(-3, 1), R(-20, 20)), R(4, 9), 0.7f, i);
            MeshData mesh = Solid(at);
            for (int i = 0; i < 6; i++)
            {
                mesh.Use(Stuff.Concrete, i % 2 == 0 ? C(0.78f, 0.78f, 0.76f) : C(0.62f, 0.08f, 0.06f), 0.5f);
                mesh.Bar(at + Vector3.up * (2 + i * 8f), at + Vector3.up * (10 + i * 8f), 5.4f - i * 0.45f, 16, 5.4f - (i + 1) * 0.45f);
            }
            Vector3 top = at + Vector3.up * 52f;
            mesh.Use(Stuff.Plain, C(0.15f, 0.15f, 0.16f), 0.5f, 0.4f);
            mesh.Bar(top - Vector3.up * 1.5f, top, 4.2f, 16);
            mesh.Bar(top + Vector3.up * 4.5f, top + Vector3.up * 7.5f, 3.2f, 16, 0.2f);
            mesh.Light(C(1f, 0.95f, 0.78f), 26f);
            mesh.Bar(top, top + Vector3.up * 4.5f, 2.2f, 14);
            Flares(at).Flare(top + Vector3.up * 2.2f, 30f, new Color(1f, 0.92f, 0.75f, 0.9f), 6f);
            foreach (int k in new[] { -1, 1 })
                Beams(at).Cone(top + Vector3.up * 2.2f, top + V(k * 420f, 6f, -230f * k), 1.6f, 34f, new Color(1f, 0.94f, 0.8f, 0.5f), 20);
        }
    }
}
