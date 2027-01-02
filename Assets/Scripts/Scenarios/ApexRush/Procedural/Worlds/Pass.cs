using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>SWITCHBACK: hairpins up a mountain in the snow, through a ski town, as the sun comes up.</summary>
    sealed class Pass : World
    {
        readonly Ground ground;

        protected override float Floor(Vector3 p) => ground.Height(p.x, p.z);
        public override float Foot(Vector3 p) => ground.Height(p.x, p.z) - 3f;
        protected override bool Blocks(Vector3 a, Vector3 b, Vector3 c) => ground.Inside(a, b, c);
        protected override float Room(Vector3 p) => ground.Near(p.x, p.z);

        // The two jumps go over gaps: a waterfall's bed, and a crevasse.
        bool Gap(int lane, float s) => lane == 0 && Mathf.Abs(track.Gap(track.Length * 0.80f, s)) < 46f;

        public Pass(Track track) : base(track)
        {
            ground = new Ground(track, Gap) { Bank = 0.75f, Cut = 1.25f };
            Frame gap = track.At(track.Length * 0.80f);
            Vector3 along = V(gap.forward.x, 0, gap.forward.z).normalized;
            ground.Natural = (x, z, near, around) =>
            {
                float wild = Mathf.Clamp01((near - 14f) / 420f);
                float h = around - 7f + 14f * Relief.Sum(x * 0.011f, z * 0.011f, 4, 3) + Mathf.Pow(wild, 1.25f) * 330f * Relief.Ridges(x * 0.0017f + 5.3f, z * 0.0017f + 2.1f, 6, 21) - wild * 60f;
                // Higher towards the summit, in the north-east.
                float peak = Mathf.Max(0, 1 - Mathf.Sqrt((x - 930) * (x - 930) + (z - 1015) * (z - 1015)) / 900f);
                h += peak * peak * 420f * Mathf.Clamp01((near - 30f) / 260f);
                float across = Mathf.Abs((x - gap.pos.x) * along.x + (z - gap.pos.z) * along.z), beside = Mathf.Abs((x - gap.pos.x) * along.z - (z - gap.pos.z) * along.x);
                float edge = 22f + 10f * Relief.Sum(x * 0.03f, z * 0.03f, 2, 9);
                return h - 85f * Mathf.Clamp01((edge - across) / 9f) * Mathf.Clamp01((170f - beside) / 60f);
            };
        }

        protected override void Fill()
        {
            Lay(ground, 1050f, 4f, 24f);
            Signs(222f, 118f, 6f, 2.3f, new[]
            {
                ("snow", "LODGE", "HOT TUB", Ice, Rose), ("cup", "COCOA", "OPEN 5 AM", Amber, Ice), ("peaks", "SKI HIRE", "FIRST LIFT", Rose, Ice), ("fir", "PINE INN", "ROOMS", Lime, Lemon),
                ("sun", "SUNRISE", "SPA", Lemon, Rose), ("snow", "ICE BAR", "MINUS 9", Sky, Violet), ("star", "APRES", "DISCO", Violet, Aqua),
            });
            // Snowflakes on tall poles where there is no room for more.
            int flakes = 0;
            for (float s = 260f; s < track.Length - 100f; s += 59f, flakes++)
                Roadside(s, flakes % 2 == 0 ? -1 : 1, 5.5f, (foot, face) =>
                {
                    float y = Mathf.Max(foot.y, track.At(s).pos.y) + 9.5f;
                    Solid(foot).Use(Stuff.Plain, C(0.16f, 0.16f, 0.19f), 0.5f, 0.4f);
                    Solid(foot).Bar(foot - Vector3.up * 2f, V(foot.x, y, foot.z) + face * 0.3f, 0.16f, 6);
                    Picture("snow", V(foot.x, y, foot.z), Vector3.Cross(Vector3.up, face), Vector3.up, 4.2f, flakes % 4 < 2 ? Ice : Sky, flakes % 4 < 2 ? Sky : Violet, 0.085f);
                });
            Trees();
            Village();
            Cable();
            Summit();
            Mine();
            for (int i = 0; i < 420; i++)
            {
                float s = R(0, track.Length), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + 4f + R(0, 1) * R(4, 60));
                Vector3 p = track.At(s).Point(out1, 0);
                if (ground.Near(p.x, p.z) < 4.5f) continue;
                float size = R(0.6f, 3.2f);
                Boulder(V(p.x, ground.Height(p.x, p.z) + size * 0.1f, p.z), size, 0.75f, i);
            }
            // Poles that show where the road is under deep snow.
            for (float s = 10; s < track.Length; s += 24f)
            {
                Frame f = track.At(s);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 p = f.Point(side * (W + 2.6f), 0);
                    if (ground.Near(p.x, p.z) < 1.4f) continue;
                    float y = ground.Height(p.x, p.z);
                    MeshData mesh = Solid(p);
                    mesh.Beside(f, s, W);
                    for (int k = 0; k < 4; k++)
                    {
                        mesh.Use(Stuff.Plain, k % 2 == 0 ? C(0.75f, 0.12f, 0.06f) : C(0.8f, 0.8f, 0.8f), 0.6f);
                        mesh.Bar(V(p.x, y + k * 0.8f - 0.3f, p.z), V(p.x, y + k * 0.8f + 0.5f, p.z), 0.055f, 5);
                    }
                    mesh.Light(side < 0 ? Theme.left : Theme.right, 8f);
                    mesh.Bar(V(p.x, y + 3.0f, p.z), V(p.x, y + 3.7f, p.z), 0.09f, 5);
                    mesh.Away();
                }
            }
            // Rock where the road was cut into the mountain.
            for (float s = 0; s < track.Length; s += 90f)
                foreach (int side in new[] { -1, 1 })
                {
                    Frame f = track.At(s + 45f);
                    Vector3 far = f.Point(side * (W + 26f), 0);
                    if (track.ForkAt(s + 45f, 70f) != null || ground.Height(far.x, far.z) < f.pos.y + 8f) continue;
                    float mid = s + 45f;
                    Cliff(0, s, s + 90f, side, 4.2f, t => 3f + 10f * Mathf.Clamp01((45f - Mathf.Abs(t - mid)) / 26f) * (0.6f + 0.6f * Relief.Value(t * 0.05f, side, 8)), 9f, 3.4f, (int)s + side);
                }
            Smooth();
        }

        /// <param name="near">Metres to the road, which decides how finely it is made.</param>
        void Tree(Vector3 foot, float high, float near, bool lit = false)
        {
            MeshData mesh = Solid(foot);
            int sides = near < 20f ? 10 : near < 45f ? 8 : 6, tiers = near < 20f ? 6 : near < 45f ? 4 : 2;
            mesh.Use(Stuff.Plain, C(0.20f, 0.13f, 0.09f), 0.9f);
            if (near < 45f) mesh.Bar(foot - Vector3.up, foot + Vector3.up * high * 0.3f, high * 0.030f, 5);
            float turn = R(0, 6.28f), wide = high * R(0.17f, 0.23f), shade = R(0.75f, 1.2f);
            mesh.Use(Stuff.Snowy, C(0.055f, 0.13f, 0.095f) * shade, 0.9f, 0, 0, R(0, 1));
            if (lit)
            {
                // A string of light wound round it.
                Color c = new[] { Rose, Sky, Amber, Lime, Violet }[random.Next(5)];
                Vector3 last = default;
                mesh.Light(c, Bright);
                for (int i = 0; i <= 34; i++)
                {
                    float t = 0.10f + 0.84f * i / 34f, a = i * 0.85f, r = wide * (1.12f - t * 1.02f);
                    Vector3 p = foot + V(Mathf.Cos(a) * r, t * high, Mathf.Sin(a) * r);
                    if (i > 0) mesh.Bar(last, p, 0.075f, 3);
                    last = p;
                }
                mesh.Use(Stuff.Snowy, C(0.055f, 0.13f, 0.095f) * shade, 0.9f, 0, 0, R(0, 1));
            }
            for (int i = 0; i < tiers; i++)
            {
                float t = (float)i / tiers, low = high * (0.10f + 0.80f * t), top = high * Mathf.Min(1f, 0.10f + 0.80f * t + 1.25f / tiers), r = wide * (1.02f - t * 0.92f);
                int k = mesh.Vertices.Count;
                for (int j = 0; j <= sides; j++)
                {
                    float a = turn + i * 0.7f + j * Mathf.PI * 2 / sides, droop = j % 2 == 0 ? 0.86f : 1.08f;
                    Vector3 n = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    mesh.Vertex(foot + n * (r * droop) + Vector3.up * (low - (j % 2 == 0 ? 0 : high * 0.022f)), (n + Vector3.up * 0.55f).normalized, 1, 0);
                    mesh.Vertex(foot + n * 0.04f + Vector3.up * top, (n + Vector3.up * 0.9f).normalized, 0, 0);
                    if (j > 0) { mesh.Quad(k + j * 2, k + j * 2 + 1, k + j * 2 - 1, k + j * 2 - 2); }
                }
            }
        }

        void Trees()
        {
            // Close to the road, then thinning out over the slopes.
            int count = 0;
            for (int i = 0; i < 16000 && count < 2800; i++)
            {
                float s = R(0, track.Length), far = R(0, 1);
                float out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + 6f + far * far * 170f);
                Vector3 p = track.At(s).Point(out1, 0);
                float wood = Relief.Sum(p.x * 0.012f, p.z * 0.012f, 3, 40), near = wood < 0.40f ? 0 : ground.Near(p.x, p.z);
                if (near < 5.5f) continue;
                float h = ground.Height(p.x, p.z);
                if (h > 210f || wood < 0.40f + 0.0011f * h) continue;
                float steep = Mathf.Abs(ground.Height(p.x + 2, p.z) - h) + Mathf.Abs(ground.Height(p.x, p.z + 2) - h);
                if (steep > 3.6f) continue;
                float stand = track.Gap(0, s);
                if (stand > -140f && stand < 210f && near < 40f) continue;
                Tree(V(p.x, h - 0.4f, p.z), R(6f, 15f), near, near < 30f && count % 4 == 0);
                count++;
            }
            // PINES: a lane through the thick of them.
            Fork fork = track.Forks[2];
            for (float s = fork.Nose + 40; s < fork.Rejoin - 36; s += 3.1f)
                foreach (int side in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 p = track.At(3, s + R(-1.4f, 1.4f)).Point(side * (L + 3.0f + k * 4.4f + R(0, 1.6f)), 0);
                        if (ground.Near(p.x, p.z) < 2.3f) continue;
                        Tree(V(p.x, ground.Height(p.x, p.z) - 0.4f, p.z), R(9f, 17f), ground.Near(p.x, p.z));
                    }
            for (float s = fork.Nose + 60; s < fork.Rejoin - 50; s += 26f)
            {
                // Lanterns on strings between them.
                Frame f = track.At(3, s);
                Shine(f.Point(0, 5f), 24f, C(1f, 0.62f, 0.26f), 1.1f);
                Vector3 last = default;
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    Vector3 p = f.Point(Mathf.Lerp(-L - 3f, L + 3f, t), 7.2f - Mathf.Sin(t * Mathf.PI) * 1.2f);
                    MeshData mesh = Solid(p);
                    mesh.Use(Stuff.Plain, C(0.1f, 0.1f, 0.1f), 0.8f);
                    if (k > 0) mesh.Bar(last, p, 0.025f, 3);
                    if (k > 0 && k < 8) Beacon(p - Vector3.up * 0.3f, 0.17f, k % 2 == 0 ? C(1f, 0.55f, 0.18f) : C(1f, 0.80f, 0.45f), 1.6f, 0.5f, 9f);
                    last = p;
                }
            }
        }

        void Village()
        {
            int built = 0;
            for (int i = 0; i < 2400 && built < 58; i++)
            {
                float s = built < 36 ? R(-420f, 520f) : R(0, track.Length), out1 = (R(0, 1) < 0.5f ? -1 : 1) * (W + R(14f, built < 36 ? 110f : 42f));
                Frame f = track.At(s);
                Vector3 p = f.Point(out1, 0);
                float gap = track.Gap(0, s), h = ground.Height(p.x, p.z);
                if (ground.Near(p.x, p.z) < 13f || gap > -140f && gap < 205f && ground.Near(p.x, p.z) < 46f) continue;
                if (Mathf.Abs(ground.Height(p.x + 5, p.z) - h) + Mathf.Abs(ground.Height(p.x, p.z + 5) - h) > 5f || !Free(p, 15f)) continue;
                float a = Mathf.Atan2(f.right.x, f.right.z) + R(-0.4f, 0.4f), w = R(3.8f, 5.6f), l = R(5f, 8f);
                Vector3 x = V(Mathf.Cos(a), 0, -Mathf.Sin(a)) * w, z = V(Mathf.Sin(a), 0, Mathf.Cos(a)) * l;
                float high = R(4.4f, 7.2f);
                House(V(p.x, h, p.z), x, z, high, w * 0.95f, C(0.34f, 0.21f, 0.13f) * R(0.7f, 1.15f), C(0.92f, 0.94f, 1f), Stuff.Plain, 3.6f, R(0, 1), new[] { Rose, Sky, Amber, Aqua, Violet }[built % 5]);
                Shine(V(p.x, h + 4f, p.z), 24f, C(1f, 0.62f, 0.28f), 0.8f);
                Vector3 chimney = V(p.x, h, p.z) + x * 0.45f + z * 0.3f;
                Solid(p).Use(Stuff.Concrete, C(0.3f, 0.28f, 0.28f), 0.8f);
                Solid(p).Box(chimney + Vector3.up * (high + w * 0.8f), V(0.5f, 0, 0), V(0, 1.6f, 0), V(0, 0, 0.5f));
                built++;
            }
        }

        readonly System.Collections.Generic.List<Vector3> taken = new System.Collections.Generic.List<Vector3>();
        bool Free(Vector3 p, float room)
        {
            foreach (var q in taken) if ((p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z) < room * room) return false;
            taken.Add(p);
            return true;
        }

        /// <summary>A cable car from the village to the summit, straight over the hairpins.</summary>
        void Cable()
        {
            Vector3 a = V(160, 0, -77), b = V(930, 0, 775);
            const int n = 9;
            var tops = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / n);
                for (int k = 0; k < 40 && ground.Near(p.x, p.z) < 14f; k++) p += (b - a).normalized * 4f;
                p.y = ground.Height(p.x, p.z);
                tops[i] = p + Vector3.up * 30f;
                MeshData mesh = Solid(p);
                mesh.Use(Stuff.Plain, C(0.36f, 0.38f, 0.42f), 0.5f, 0.5f);
                Lattice(mesh, p - Vector3.up * 3f, tops[i], 1.5f, 0.17f, 8);
                Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized);
                mesh.Box(tops[i], across * 6f, Vector3.up * 0.4f, (b - a).normalized * 0.7f);
                foreach (float t in new[] { 0.35f, 0.6f, 0.85f }) Circle(Vector3.Lerp(p, tops[i], t), V(2.9f, 0, 0), V(0, 0, 2.9f), i % 2 == 0 ? Rose : Sky, 0.13f, 18);
                Beacon(tops[i] + Vector3.up * 1.4f, 0.3f, C(1f, 0.12f, 0.08f), 5f, 0.9f);
            }
            for (int i = 0; i < n; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized) * (5.4f * side), last = tops[i] + across;
                    for (int k = 1; k <= 14; k++)
                    {
                        float t = k / 14f;
                        Vector3 p = Vector3.Lerp(tops[i], tops[i + 1], t) + across - Vector3.up * (4f * t * (1 - t) * 7f);
                        Solid(p).Use(Stuff.Plain, C(0.12f, 0.12f, 0.13f), 0.5f, 0.5f);
                        Solid(p).Bar(last, p, 0.07f, 4);
                        if (k == (side > 0 ? 5 : 10))
                        {
                            MeshData mesh = Solid(p);
                            mesh.Bar(p, p - Vector3.up * 3.2f, 0.1f, 4);
                            Vector3 way = (tops[i + 1] - tops[i]), flat = V(way.x, 0, way.z).normalized, x = Vector3.Cross(Vector3.up, flat);
                            mesh.Use(Stuff.Plain, side > 0 ? C(0.75f, 0.10f, 0.06f) : C(0.08f, 0.25f, 0.62f), 0.35f);
                            mesh.Box(p - Vector3.up * 5.9f, x * 1.5f, Vector3.up * 0.65f, flat * 2.3f);
                            mesh.Box(p - Vector3.up * 3.3f, x * 1.5f, Vector3.up * 0.2f, flat * 2.3f);
                            foreach (float y in new[] { 5.2f, 3.4f }) foreach (int e in new[] { -1, 1 }) { Vector3 q = p - Vector3.up * y; Tube(q + x * (1.6f * e) - flat * 2.4f, q + x * (1.6f * e) + flat * 2.4f, side > 0 ? Rose : Aqua, 0.08f); Tube(q - x * 1.6f + flat * (2.4f * e), q + x * 1.6f + flat * (2.4f * e), side > 0 ? Rose : Aqua, 0.08f); }
                            mesh.Light(C(1f, 0.76f, 0.42f), 3.4f);
                            mesh.Box(p - Vector3.up * 4.4f, x * 1.42f, Vector3.up * 0.95f, flat * 2.2f);
                            Flares(p).Flare(p - Vector3.up * 4.4f, 4.5f, new Color(1f, 0.72f, 0.38f, 0.4f));
                        }
                        last = p;
                    }
                }
        }

        /// <summary>An observatory on the shoulder over the highest bend, its beam in the sky.</summary>
        void Summit()
        {
            Frame f = track.At(track.Length * 0.515f);
            Vector3 p = f.pos;
            float best = -1;
            for (float a = 0; a < 6.28f; a += 0.2f)
                for (float d = 60; d < 130; d += 10)
                {
                    Vector3 q = f.pos + V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                    float h = ground.Height(q.x, q.z);
                    if (ground.Near(q.x, q.z) > 34f && h > best && h < f.pos.y + 45f) { best = h; p = q; }
                }
            p.y = best - 1f;
            MeshData mesh = Solid(p);
            mesh.Use(Stuff.Concrete, C(0.62f, 0.64f, 0.70f), 0.6f);
            mesh.Bar(p - Vector3.up * 14f, p + Vector3.up * 9f, 13f, 24);
            mesh.Light(C(1f, 0.72f, 0.36f), 3.2f);
            mesh.Bar(p + Vector3.up * 4.4f, p + Vector3.up * 6.2f, 13.1f, 24);
            mesh.Use(Stuff.Plain, C(0.80f, 0.83f, 0.90f), 0.3f, 0.4f);
            const int rows = 7;
            for (int i = 0; i < rows; i++)
            {
                float a = i * Mathf.PI / 2 / rows, b = (i + 1) * Mathf.PI / 2 / rows;
                mesh.Bar(p + Vector3.up * (9f + Mathf.Sin(a) * 12.4f), p + Vector3.up * (9f + Mathf.Sin(b) * 12.4f), Mathf.Cos(a) * 12.6f, 24, Mathf.Max(0.05f, Mathf.Cos(b) * 12.6f));
            }
            Vector3 way = V(-0.42f, 0.86f, -0.28f).normalized;
            mesh.Use(Stuff.Plain, C(0.2f, 0.2f, 0.22f), 0.4f, 0.5f);
            mesh.Bar(p + Vector3.up * 9f + way * 6f, p + Vector3.up * 9f + way * 16f, 2.2f, 14);
            Shine(p + Vector3.up * 14f - V(0, 0, 18f), 50f, C(1f, 0.72f, 0.36f), 1.2f);
            mesh.Light(C(0.45f, 0.95f, 0.75f), 12f);
            mesh.Bar(p + Vector3.up * 9f + way * 15.9f, p + Vector3.up * 9f + way * 16.1f, 1.9f, 14);
            Beams(p).Cone(p + Vector3.up * 9f + way * 16f, p + Vector3.up * 9f + way * 620f, 1.9f, 10f, new Color(0.45f, 1f, 0.78f, 0.22f), 18);
            foreach (float y in new[] { 0.4f, 8.6f }) Circle(p + Vector3.up * y, V(13.3f, 0, 0), V(0, 0, 13.3f), Rose, 0.16f, 32);
            Flares(p).Flare(p + Vector3.up * 9f + way * 16.5f, 12f, new Color(0.45f, 1f, 0.78f, 0.6f), 3f);
        }

        /// <summary>OLD MINE: timber round the way in, and lamps.</summary>
        void Mine()
        {
            Fork fork = track.Forks[0];
            foreach (float s in new[] { fork.Nose + 44f, fork.Rejoin - 44f })
            {
                Frame f = track.At(1, s);
                Vector3 back = f.forward * (s < fork.Nose + 60 ? -1.3f : 1.3f);
                MeshData mesh = Solid(f.pos);
                mesh.Use(Stuff.Concrete, C(0.42f, 0.27f, 0.16f), 0.85f);
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Box(f.Point(side * 7.0f, 3f) + back, f.right * 0.5f, f.up * 4.6f, f.forward * 0.5f);
                    mesh.Bar(f.Point(side * 7.0f, 4.6f) + back, f.Point(side * 3.6f, 7.6f) + back, 0.34f, 4);
                    Beacon(f.Point(side * 7.0f, 6.0f) + back * 1.8f, 0.24f, C(1f, 0.68f, 0.28f), 3f, 0.7f, 12f);
                }
                Vector3 near1 = back * 1.55f;
                Tubes(Amber, 0.10f, f.Point(-6.3f, 0) + near1, f.Point(-6.3f, 5.2f) + near1, f.Point(-3.4f, 7.1f) + near1, f.Point(3.4f, 7.1f) + near1, f.Point(6.3f, 5.2f) + near1, f.Point(6.3f, 0) + near1);
                foreach (float y in new[] { 7.7f, 8.9f }) mesh.Use(Stuff.Concrete, C(0.42f, 0.27f, 0.16f), 0.85f).Box(f.Point(0, y) + back, f.right * 8.2f, f.up * 0.45f, f.forward * 0.5f);
            }
        }
    }
}
