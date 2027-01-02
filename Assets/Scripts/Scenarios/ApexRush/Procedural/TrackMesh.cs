using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>One mesh ready to be drawn with one material.</summary>
    public struct Piece
    {
        public string name;
        public Surface surface;
        public MeshData mesh;
        /// <summary>It belongs to the road, rather than to the world round it.</summary>
        public bool road;
    }

    /// <summary>
    /// Builds the roads and everything along them: barriers, lamps, arches, signs, stands and the three side lanes.
    /// It comes in stretches, so the ones off-screen are culled.
    /// </summary>
    public static class TrackMesh
    {
        const float W = Track.HalfWidth, L = Fork.HalfWidth, Stretch = 180f;
        /// <summary>Where the grandstands are, in metres along the lap, and how far out they reach.</summary>
        public const float StandsFrom = -120f, StandsTo = 190f, StandsReach = 34f;

        static Theme theme;
        static World world;
        static Color Left => theme.left; static Color Right => theme.right; static Color Amber => theme.amber;
        static Color Dark => theme.dark; static Color Steel => theme.steel; static Color Concrete => theme.concrete; static Color Lamp => theme.lamp;

        // Cross-section of a barrier: metres out from the road's edge, metres up.
        static readonly Vector2[] Barrier =
        {
            new Vector2(0, 0), new Vector2(0.06f, 0.28f), new Vector2(0.17f, 0.86f), new Vector2(0.23f, 0.98f),
            new Vector2(0.50f, 0.98f), new Vector2(0.58f, 0.86f), new Vector2(0.74f, -1.3f),
        };
        const float TubeOut = 0.37f, TubeUp = 1.05f;

        /// <summary>A stretch of one road that looks the same all along.</summary>
        sealed class Span
        {
            public int lane;
            public float from, to;
            public Fork mouth; // the side lane whose way in or out widens this stretch of the main road
            public readonly MeshData road = new MeshData(), solid = new MeshData(), flares = new MeshData(), pads = new MeshData(), beams = new MeshData();
        }

        /// <param name="around">What it runs through, which has to be ready to stand on.</param>
        public static List<Piece> Build(Track track, World around)
        {
            world = around;
            theme = around.Theme;
            var spans = Cut(track);
            foreach (var span in spans)
            {
                Road(track, span);
                Edge(track, span, 1);
                Edge(track, span, -1);
                Underside(track, span);
            }

            Span On(int lane, float s)
            {
                s = track.Wrap(s);
                foreach (var span in spans)
                    if (span.lane == lane && s >= span.from && s < span.to) return span;
                return spans[0];
            }

            foreach (var pad in track.Pads) Pad(On(pad.lane, pad.s).pads, track, pad);
            if (theme.lamps) for (float s = 20; s < track.Length; s += 42f) Lamps(track, On(0, s), s);
            for (float s = 150; s < track.Length - 190; s += 310f) // none on the last stretch: that is where the cars come down in the intro
                if (Clear(track, s)) Arch(On(0, s).solid, On(0, s).flares, track.At(s), s, 8.4f);
            for (float s = theme.hoopFrom * track.Length; s < theme.hoopTo * track.Length; s += 15f) Hoop(On(0, s).solid, track.At(s), s, W + 1.2f, 7.4f, (int)(s / 15f) % 2 == 0 ? Left : Right);
            for (float s = 44; s < track.Length; s += 22f) Sign(track, On(0, s).solid, s);
            for (float s = 0; s < track.Length; s += 64f) Pillar(On(0, s).solid, track.At(s), 2.6f);
            if (theme.screens) for (float s = 420; s < track.Length - 200; s += 385f) Screen(track, On(0, s), s);
            foreach (var fork in track.Forks)
            {
                Wedge(track, fork, On(0, fork.Nose - 1), fork.Nose, -1);
                Wedge(track, fork, On(0, fork.Rejoin + 1), fork.Rejoin, 1);
                Gantry(track, fork, On(0, BetweenLamps(fork.Nose - 85)));
                for (float s = fork.Nose + 30; s < fork.Rejoin - 20; s += 48f) Pillar(On(fork.Lane, s).solid, track.At(fork.Lane, s), 1.8f);
                if (fork.Lane == 1) Tunnel(track, fork, s => On(1, s));
                else if (fork.Lane == 2) Skyway(track, fork, s => On(2, s));
                else if (world.Streets) Alley(track, fork, s => On(3, s));
                else Entrance(track, fork, On(3, fork.Nose + 12), Amber);
            }
            Start(track, On(0, 0));
            for (float s = StandsFrom; s < StandsTo; s += 31f)
                foreach (int side in new[] { -1, 1 })
                    if (s > 18f || s + 31f < -10f) Stand(track, On(0, s).solid, On(0, s).flares, s, side);

            var pieces = new List<Piece>();
            void Add(string name, Surface surface, MeshData mesh)
            {
                if (!mesh.Empty) pieces.Add(new Piece { name = name, surface = surface, mesh = mesh, road = true });
            }
            foreach (var span in spans)
            {
                Add("Road", Surface.Road, span.road);
                Add("Roadside", Surface.Solid, span.solid);
                Add("Glare", Surface.Flare, span.flares);
                Add("Pads", Surface.Pad, span.pads);
                Add("Beams", Surface.Beam, span.beams);
            }
            world = null;
            return pieces;
        }

        // Cuts the main road wherever it changes shape, and all roads into stretches.
        static List<Span> Cut(Track track)
        {
            var cuts = new List<float> { 0, track.Length };
            foreach (var f in track.Forks) cuts.AddRange(new[] { f.From, f.Nose, f.Rejoin, f.To });
            cuts.Sort();
            var spans = new List<Span>();
            void Add(int lane, float from, float to)
            {
                int n = Mathf.CeilToInt((to - from) / Stretch);
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(from, to, (float)i / n), b = Mathf.Lerp(from, to, (i + 1f) / n), mid = (a + b) * 0.5f;
                    Fork fork = lane == 0 ? track.ForkAt(mid) : null;
                    spans.Add(new Span { lane = lane, from = a, to = b, mouth = fork != null && !fork.Apart(mid) ? fork : null });
                }
            }
            for (int i = 0; i + 1 < cuts.Count; i++) Add(0, cuts[i], cuts[i + 1]);
            foreach (var f in track.Forks) Add(f.Lane, f.Nose, f.Rejoin);
            return spans;
        }

        /// <summary>The places along a stretch where the road is sliced: every two metres or so, and exactly at both ends.</summary>
        static IEnumerable<float> Slices(Span span, float gap = 2f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((span.to - span.from) / gap));
            for (int i = 0; i <= n; i++) yield return Mathf.Lerp(span.from, span.to, (float)i / n);
        }

        static Frame FrameAt(Track track, int lane, float s) => lane == 0 && s >= track.Length ? track.Frames[0] : track.At(lane, s);

        /// <summary>Metres from the middle of the road to its edge on one side.</summary>
        static float EdgeAt(Span span, float s, int side) =>
            span.lane != 0 ? L : span.mouth != null && span.mouth.Side == side ? Mathf.Max(W, span.mouth.Offset(s) + L) : W;

        /// <summary>Whether something as wide as the main road and a bit more fits over it here.</summary>
        static bool Clear(Track track, float s)
        {
            Fork fork = track.ForkAt(s, 12f);
            return fork == null || fork.Apart(s) && fork.Offset(s) - L > W + 4f;
        }

        static float BetweenLamps(float s) => 41f + 42f * Mathf.Round((s - 41f) / 42f);

        /// <summary>How deep in the tunnel a place is, 0 to 1.</summary>
        public static float Cover(Track track, int lane, float s) =>
            lane != 1 ? 0 : Mathf.Clamp01(Mathf.Min(s - TunnelFrom(track), TunnelTo(track) - s) / 10f + 0.5f);
        static float TunnelFrom(Track track) => track.Forks[0].Nose + 46f;
        static float TunnelTo(Track track) => track.Forks[0].Rejoin - 46f;

        static void Road(Track track, Span span)
        {
            int before = -1;
            foreach (float s in Slices(span))
            {
                Frame f = FrameAt(track, span.lane, s);
                float left = -EdgeAt(span, s, -1), right = EdgeAt(span, s, 1), past = -99, hatch = 0;
                float side = 0;
                if (span.mouth != null)
                {
                    side = span.mouth.Side;
                    float gap = Mathf.Min(Mathf.Abs(s - span.mouth.Nose), Mathf.Abs(s - span.mouth.Rejoin)), wide = Mathf.Max(-left, right);
                    // A dashed line once there is room for one, then hatching in front of the barrier.
                    hatch = gap < 52f ? Mathf.Lerp(1.15f, 0.02f, (gap - 6f) / 46f) : wide > span.mouth.Parting + 3f ? -1 : 0;
                }
                var way = new Vector4(f.forward.x, f.forward.y, f.forward.z, span.lane == 0 ? W : L);
                int Point(float x)
                {
                    if (side != 0) past = x * side - span.mouth.Parting;
                    return span.road.Raw(f.Point(x, 0), f.up, new Color32(255, 255, 255, 255), new Vector4(x, s, x - left, right - x),
                        new Vector4(span.lane == 0 ? 0 : 1, past, hatch, Cover(track, span.lane, s)), way);
                }
                int a = Point(left), b = Point(right);
                if (before >= 0) span.road.Quad(before, a, b, before + 1);
                before = a;
            }
        }

        // The barrier along one side, with the neon tube on top.
        static void Edge(Track track, Span span, int side)
        {
            MeshData mesh = span.solid;
            float half = span.lane == 0 ? W : L;
            Color neon = side > 0 ? Right : Left;
            for (int i = 0; i + 1 < Barrier.Length; i++)
            {
                if (i < 3) mesh.Use(Stuff.Barrier, Concrete, 0.45f, 0, 0, side);
                else mesh.Use(Stuff.Concrete, Dark, 0.6f);
                Vector2 a = Barrier[i], b = Barrier[i + 1];
                Rail(track, span, side, half, a, b, a.y / 0.98f, b.y / 0.98f);
            }
            mesh.Light(neon, 5f);
            const float r = 0.055f;
            Rail(track, span, side, half, new Vector2(TubeOut - r, TubeUp - 0.07f), new Vector2(TubeOut - r, TubeUp + r), 0, 1);
            Rail(track, span, side, half, new Vector2(TubeOut - r, TubeUp + r), new Vector2(TubeOut + r, TubeUp + r), 0, 1);
            Rail(track, span, side, half, new Vector2(TubeOut + r, TubeUp + r), new Vector2(TubeOut + r, TubeUp - 0.07f), 0, 1);
            mesh.Away();
        }

        // A strip along the road between two points of a cross-section, measured from the edge.
        static void Rail(Track track, Span span, int side, float half, Vector2 a, Vector2 b, float u0, float u1, float gap = 3f)
        {
            MeshData mesh = span.solid;
            int before = -1;
            foreach (float s in Slices(span, gap))
            {
                Frame f = FrameAt(track, span.lane, s);
                float edge = EdgeAt(span, s, side);
                mesh.Beside(f, s, half, Cover(track, span.lane, s));
                Vector3 normal = (f.right * (-(b.y - a.y) * side) + f.up * (b.x - a.x)).normalized;
                int k = mesh.Vertex(f.Point((edge + a.x) * side, a.y), normal, u0, s);
                mesh.Vertex(f.Point((edge + b.x) * side, b.y), normal, u1, s);
                if (before >= 0)
                {
                    if (side > 0) mesh.Quad(before, k, k + 1, before + 1);
                    else mesh.Quad(before + 1, k + 1, k, before);
                }
                before = k;
            }
        }

        static void Underside(Track track, Span span)
        {
            MeshData mesh = span.solid;
            mesh.Away().Use(Stuff.Concrete, Dark, 0.7f, 0, 0, 0, 0.5f);
            int before = -1;
            foreach (float s in Slices(span, 6f))
            {
                Frame f = FrameAt(track, span.lane, s);
                int k = mesh.Vertex(f.Point(-EdgeAt(span, s, -1) - 0.74f, -1.3f), -f.up, 0, s);
                mesh.Vertex(f.Point(EdgeAt(span, s, 1) + 0.74f, -1.3f), -f.up, 20, s);
                if (before >= 0) mesh.Quad(before + 1, k + 1, k, before);
                before = k;
            }
        }

        static void Pad(MeshData mesh, Track track, BoostPad pad)
        {
            const int steps = 7;
            for (int i = 0; i <= steps; i++)
            {
                float d = BoostPad.Length * i / steps;
                Frame f = track.At(pad.lane, pad.s + d);
                int k = mesh.Raw(f.Point(pad.x - BoostPad.HalfWidth, 0.05f), f.up, new Color32(255, 255, 255, 255), new Vector4(0, d / 2.4f, 0, 0));
                mesh.Raw(f.Point(pad.x + BoostPad.HalfWidth, 0.05f), f.up, new Color32(255, 255, 255, 255), new Vector4(1, d / 2.4f, 0, 0));
                if (i > 0) mesh.Quad(k - 2, k, k + 1, k - 1);
            }
        }

        static void Beam(MeshData mesh, in Frame f, float x, float y, float hx, float hy, float hz, float z = 0) =>
            mesh.Box(f.Point(x, y) + f.forward * z, f.right * hx, f.up * hy, f.forward * hz);

        // A pair of street lamps on curved arms. ApexArt.cginc knows where they hang.
        static void Lamps(Track track, Span span, float s)
        {
            Frame f = track.At(s);
            MeshData mesh = span.solid;
            mesh.Beside(f, s, W);
            foreach (int side in new[] { -1, 1 })
            {
                float foot = EdgeAt(span, s, side) + 0.95f;
                if (foot > W + 5f) continue;
                mesh.Use(Stuff.Plain, Dark, 0.35f, 0.6f);
                Vector3 a = f.Point(side * foot, -0.6f), b = f.Point(side * foot, 6.6f), c = f.Point(side * (foot - 0.35f), 7.5f), d = f.Point(side * (W - 0.1f), 7.85f), e = f.Point(side * (W - 1.1f), 7.86f);
                mesh.Bar(a, b, 0.13f, 6, 0.085f);
                mesh.Bar(b, c, 0.085f, 6, 0.075f);
                mesh.Bar(c, d, 0.075f, 6, 0.06f);
                Beam(mesh, f, side * (W - 0.55f), 7.84f, 0.62f, 0.05f, 0.17f);
                mesh.Light(Lamp, 14f);
                Beam(mesh, f, side * (W - 0.5f), 7.77f, 0.50f, 0.03f, 0.12f);
                span.flares.Flare(f.Point(side * (W - 0.5f), 7.7f), 1.7f, Faint(theme.glare, 0.55f), 0.6f);
                span.beams.Cone(f.Point(side * (W - 0.5f), 7.7f), f.Point(side * (W - 1.2f), 0.2f), 0.45f, 3.4f, Faint(theme.cone, 0.16f));
            }
            mesh.Away();
        }

        /// <summary>A lit frame over the main road.</summary>
        static void Arch(MeshData mesh, MeshData flares, in Frame f, float s, float height)
        {
            mesh.Beside(f, s, W);
            const float foot = W + 1.5f;
            foreach (int side in new[] { -1, 1 })
            {
                Color neon = side < 0 ? Left : Right;
                mesh.Use(Stuff.Plain, Dark, 0.4f, 0.5f);
                Vector3 a = f.Point(side * foot, -1.2f), b = f.Point(side * foot, height - 1.6f), c = f.Point(side * (foot - 1.5f), height), d = f.Point(0, height);
                Vector3 t = f.forward * 0.42f, away = f.forward * -0.47f;
                Beam2(mesh, a, b, f.right * 0.34f, t);
                Beam2(mesh, b, c, f.right * 0.34f + f.up * 0.1f, t);
                Beam2(mesh, c, d, f.up * 0.34f, t);
                mesh.Light(neon, 6f);
                Vector3 inX = f.right * (-side * 0.36f), low = f.up * -0.36f;
                mesh.Bar(a + inX + away, b + inX + away, 0.05f, 5);
                mesh.Bar(b + inX + away, c + low * 0.7f + inX * 0.7f + away, 0.05f, 5);
                mesh.Bar(c + low * 0.7f + inX * 0.7f + away, d + low + away, 0.05f, 5);
                flares.Flare(c + away * 2f, 0.9f, new Color(neon.r, neon.g, neon.b, 0.35f));
            }
            // A panel of arrows across the top.
            mesh.Use(Stuff.Plain, Dark, 0.5f);
            Beam(mesh, f, 0, height + 0.75f, 3.4f, 0.55f, 0.10f);
            mesh.Use(Stuff.Arrows, Amber, 0.5f, 0, 3f, 1f);
            mesh.Panel(f.Point(-1.65f, height + 0.75f) - f.forward * 0.12f, f.right * 1.6f, f.up * 0.42f, 3f);
            mesh.Panel(f.Point(1.65f, height + 0.75f) - f.forward * 0.12f, f.right * -1.6f, f.up * -0.42f, 3f);
            mesh.Away();
        }

        static Color Faint(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        static void Beam2(MeshData mesh, Vector3 a, Vector3 b, Vector3 x, Vector3 z) => mesh.Box((a + b) * 0.5f, x, (b - a) * 0.5f, z);

        /// <summary>A thin ring of light round the road.</summary>
        static void Hoop(MeshData mesh, in Frame f, float s, float half, float height, Color neon, float cover = 0)
        {
            mesh.Beside(f, s, half);
            var points = new Vector3[11];
            for (int i = 0; i < points.Length; i++)
            {
                // Straight legs, then half an ellipse.
                if (i == 0 || i == points.Length - 1) { points[i] = f.Point(i == 0 ? -half : half, -1f); continue; }
                float a = Mathf.PI * (i - 1) / (points.Length - 3);
                points[i] = f.Point(-Mathf.Cos(a) * half, height * 0.5f + Mathf.Sin(a) * height * 0.5f);
            }
            for (int i = 0; i + 1 < points.Length; i++)
            {
                mesh.Use(Stuff.Plain, Dark, 0.35f, 0.6f);
                mesh.Bar(points[i], points[i + 1], 0.17f, 6);
                mesh.Light(neon, 6f);
                mesh.Bar(points[i] - f.forward * 0.17f, points[i + 1] - f.forward * 0.17f, 0.07f, 5);
            }
            mesh.Away();
        }

        // Arrows round the outside of bends.
        static void Sign(Track track, MeshData mesh, float s)
        {
            Frame f = track.At(s);
            if (Mathf.Abs(f.curve) < 0.0045f || !Clear(track, s)) return;
            float turn = Mathf.Sign(f.curve), x = -turn * (W + 1.55f);
            mesh.Beside(f, s, W);
            mesh.Use(Stuff.Plain, Dark, 0.5f, 0.4f);
            foreach (int k in new[] { -1, 1 }) mesh.Bar(f.Point(x + k * 1.1f, -0.8f) + f.forward * 0.2f, f.Point(x + k * 1.1f, 2f) + f.forward * 0.2f, 0.06f, 5);
            Beam(mesh, f, x, 2.55f, 1.75f, 0.78f, 0.07f, 0.14f);
            mesh.Use(Stuff.Arrows, new Color(1f, 0.5f, 0.12f), 0.5f, 0, 4.5f, 1f);
            // Turned a little to face the traffic; the arrows run along u, so flip the panel for left-hand bends.
            Vector3 out1 = f.Point(x, 2.55f) + f.forward * 0.05f;
            mesh.Panel(out1, f.right * (1.65f * turn), f.up * (0.68f * turn), 2.2f);
            mesh.Away();
        }

        static void Pillar(MeshData mesh, in Frame f, float half)
        {
            float top = f.pos.y - 1.2f;
            if (top < 1f || !world.Pillar(f.pos)) return;
            mesh.Away().Use(Stuff.Concrete, Concrete, 0.7f, 0, 0, 0, 0.7f);
            Vector3 flat = new Vector3(f.forward.x, 0, f.forward.z).normalized, x = Vector3.Cross(Vector3.up, flat);
            var foot = new Vector3(f.pos.x, 0, f.pos.z);
            mesh.Box(foot + Vector3.up * (top * 0.5f - 0.8f), x * (half * 0.62f), Vector3.up * (top * 0.5f), flat * 1.1f);
            // A hammerhead under the deck.
            Vector3 cap = f.Point(0, -2.1f);
            mesh.Box(cap, f.right * (half * 2.4f), f.up * 0.75f, flat * 1.3f);
        }

        // A big screen on a pole.
        static void Screen(Track track, Span span, float s)
        {
            Fork near = track.ForkAt(s, 60f);
            if (near != null) return;
            Frame f = track.At(s);
            MeshData mesh = span.solid;
            int side = f.curve > 0 ? -1 : 1; // outside of the bend, where you look
            float seed = Mathf.Repeat(s * 0.01237f, 1f);
            Vector3 c = f.Point(side * (W + 9.5f), 9.5f), ahead = Quaternion.AngleAxis(-side * 14f, Vector3.up) * f.forward;
            Vector3 x = Vector3.Cross(Vector3.up, ahead).normalized * 6.6f, y = Vector3.up * 3.6f;
            mesh.Away().Use(Stuff.Plain, Dark, 0.4f, 0.5f);
            mesh.Box(c + ahead * 0.45f, x * 1.04f, y * 1.07f, ahead * 0.35f);
            mesh.Bar(new Vector3(c.x, world.Foot(c), c.z) + ahead * 0.8f, c + ahead * 0.8f, 0.55f, 8, 0.4f);
            mesh.Use(Stuff.Screen, Color.black, 0.3f, 0, 2.6f, seed);
            mesh.Panel(c, x, y);
            mesh.Light(side > 0 ? Right : Left, 4f);
            foreach (int k in new[] { -1, 1 }) mesh.Bar(c - x * 1.04f + y * (1.07f * k) + ahead * 0.05f, c + x * 1.04f + y * (1.07f * k) + ahead * 0.05f, 0.07f, 5);
        }

        // The crash barrier where two roads part (way -1) or meet (way 1): a wedge of barrels with a flashing arrow board.
        static void Wedge(Track track, Fork fork, Span span, float at, int way)
        {
            MeshData mesh = span.solid;
            const int steps = 8;
            int before = -1;
            for (int i = 0; i <= steps; i++)
            {
                float blunt = (float)i / steps, s = at + way * Fork.Wedge * (1 - blunt) * 0.92f;
                Frame f = track.At(s);
                mesh.Beside(f, s, W).Use(Stuff.Barrier, new Color(0.75f, 0.52f, 0.12f), 0.5f);
                float near = Mathf.Lerp(fork.Parting, W, blunt) * fork.Side, far = Mathf.Lerp(fork.Parting, fork.Offset(at) - L, blunt) * fork.Side;
                int k = mesh.Vertices.Count;
                foreach (float x in new[] { near, far })
                {
                    Vector3 n = f.right * (x == near ? -fork.Side : fork.Side);
                    mesh.Vertex(f.Point(x, 0), n, 0, s);
                    mesh.Vertex(f.Point(x, 0.98f), n, 1, s);
                }
                mesh.Vertex(f.Point(near, 0.98f), f.up, 0, s);
                mesh.Vertex(f.Point(far, 0.98f), f.up, 0.2f, s);
                if (before >= 0)
                    foreach (var q in new[] { (0, 1), (2, 3), (4, 5) })
                    {
                        // Which way round depends on the side and the end; add both and let the back one be culled.
                        mesh.Quad(before + q.Item1, k + q.Item1, k + q.Item2, before + q.Item2);
                        mesh.Quad(before + q.Item2, k + q.Item2, k + q.Item1, before + q.Item1);
                    }
                before = k;
            }
            float tip = at + way * Fork.Wedge * 0.95f;
            Frame t = track.At(tip);
            mesh.Beside(t, tip, W);
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = t.Point(fork.Parting * fork.Side, 0) - t.forward * (way * i * 0.95f);
                mesh.Use(Stuff.Plain, i % 2 == 0 ? new Color(0.95f, 0.70f, 0.10f) : new Color(0.12f, 0.12f, 0.13f), 0.4f);
                mesh.Bar(p, p + t.up * 1.02f, 0.46f, 10);
                mesh.Use(Stuff.Plain, new Color(0.85f, 0.85f, 0.85f), 0.3f);
                mesh.Bar(p + t.up * 0.55f, p + t.up * 0.75f, 0.475f, 10);
            }
            if (way > 0) { mesh.Away(); return; }
            // The board: arrows both ways.
            Vector3 c = t.Point(fork.Parting * fork.Side, 2.35f) + t.forward * 1.9f;
            mesh.Use(Stuff.Plain, Dark, 0.5f);
            mesh.Bar(c - t.up * 2.3f + t.forward * 0.1f, c + t.forward * 0.1f, 0.08f, 6);
            mesh.Box(c + t.forward * 0.08f, t.right * 1.35f, t.up * 0.62f, t.forward * 0.05f);
            mesh.Use(Stuff.Arrows, Amber, 0.5f, 0, 5f, 1f);
            mesh.Panel(c + t.right * 0.65f, t.right * 0.6f, t.up * 0.5f, 1.4f);
            mesh.Panel(c - t.right * 0.65f, t.right * -0.6f, t.up * -0.5f, 1.4f);
            span.flares.Flare(c, 1.6f, new Color(1f, 0.6f, 0.15f, 0.4f));
            mesh.Away();
        }

        // Overhead signs in front of a side lane: its name on the side it leaves from.
        static void Gantry(Track track, Fork fork, Span span)
        {
            float s = BetweenLamps(fork.Nose - 85f);
            Frame f = track.At(s);
            MeshData mesh = span.solid;
            mesh.Beside(f, s, W);
            float near = -(W + 1.5f) * fork.Side, far = (EdgeAt(span, s, (int)fork.Side) + 1.5f) * fork.Side, mid = (near + far) * 0.5f, wide = Mathf.Abs(far - near) * 0.5f;
            mesh.Use(Stuff.Plain, Dark, 0.4f, 0.5f);
            foreach (float x in new[] { near, far }) Beam(mesh, f, x, 3.6f, 0.30f, 5.0f, 0.30f);
            foreach (float y in new[] { 7.3f, 8.5f }) Beam(mesh, f, mid, y, wide, 0.11f, 0.11f);
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(near, far, i / 12f), b = Mathf.Lerp(near, far, (i + 1) / 12f);
                mesh.Bar(f.Point(a, i % 2 == 0 ? 7.3f : 8.5f), f.Point(b, i % 2 == 0 ? 8.5f : 7.3f), 0.05f, 4);
            }
            Color neon = fork.Lane == 1 ? Left : fork.Lane == 2 ? Right : new Color(1f, 0.62f, 0.12f);
            string name = fork.Side > 0 ? fork.Name + ">" : "<" + fork.Name;
            float height = 1.25f, half = NeonText.Width(name, height) * 0.5f + 0.7f, at = fork.Side * Mathf.Max(W - half + 1.5f, 2f);
            mesh.Use(Stuff.Plain, new Color(0.08f, 0.08f, 0.11f), 0.35f, 0.2f);
            Beam(mesh, f, at, 7.9f, half, 1.05f, 0.08f, -0.28f);
            NeonText.Write(mesh, name, f.Point(at, 7.9f) - f.forward * 0.42f, f.right, f.up, height, 0.075f, neon, 9f);
            mesh.Light(neon, 4f);
            foreach (int k in new[] { -1, 1 }) mesh.Bar(f.Point(at - half, 7.9f + k * 1.05f) - f.forward * 0.36f, f.Point(at + half, 7.9f + k * 1.05f) - f.forward * 0.36f, 0.04f, 4);
            span.flares.Flare(f.Point(at, 7.9f) - f.forward * 0.6f, 3.4f, new Color(neon.r, neon.g, neon.b, 0.18f));
            mesh.Away();
        }

        // UNDERPASS: a tiled tube with rings of light. ApexArt.cginc puts one every 14 metres.
        static void Tunnel(Track track, Fork fork, System.Func<float, Span> on)
        {
            float from = TunnelFrom(track), to = TunnelTo(track);
            var inner = new[] { new Vector2(-5.75f, 0.9f), new Vector2(-5.75f, 4.6f), new Vector2(-4.6f, 5.8f), new Vector2(-2.2f, 6.3f), new Vector2(2.2f, 6.3f), new Vector2(4.6f, 5.8f), new Vector2(5.75f, 4.6f), new Vector2(5.75f, 0.9f) };
            int n = Mathf.RoundToInt((to - from) / 3.5f);
            Color tile = new Color(0.46f, 0.50f, 0.56f), shell = new Color(0.20f, 0.21f, 0.25f);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / n), b = Mathf.Lerp(from, to, (i + 1f) / n);
                Frame f = track.At(1, a), g = track.At(1, b);
                MeshData mesh = on(a).solid;
                for (int k = 0; k + 1 < inner.Length; k++)
                {
                    Vector2 p = inner[k], q = inner[k + 1], o = new Vector2(q.y - p.y, p.x - q.x).normalized; // into the tube
                    void Strip(float push, bool inside)
                    {
                        Vector2 p2 = p * push, q2 = q * push;
                        Vector3 nf = f.right * (inside ? o.x : -o.x) + f.up * (inside ? o.y : -o.y), ng = g.right * (inside ? o.x : -o.x) + g.up * (inside ? o.y : -o.y);
                        mesh.Beside(f, a, L, inside ? 1 : 0);
                        int v = mesh.Vertex(f.Point(p2.x, p2.y), nf, k, a);
                        mesh.Vertex(f.Point(q2.x, q2.y), nf, k + 1, a);
                        mesh.Beside(g, b, L, inside ? 1 : 0);
                        mesh.Vertex(g.Point(p2.x, p2.y), ng, k, b);
                        mesh.Vertex(g.Point(q2.x, q2.y), ng, k + 1, b);
                        if (inside) mesh.Quad(v, v + 1, v + 3, v + 2);
                        else mesh.Quad(v + 1, v, v + 2, v + 3);
                    }
                    mesh.Use(Stuff.Concrete, k == 0 || k == inner.Length - 2 ? tile : tile * 0.8f, 0.25f);
                    Strip(1f, true);
                    mesh.Use(Stuff.Concrete, shell, 0.5f);
                    Strip(1.09f, false);
                }
                // Lines of light along both walls.
                foreach (int side in new[] { -1, 1 })
                {
                    mesh.Beside(f, a, L, 1).Light(side > 0 ? Right : Left, 4f);
                    mesh.Bar(f.Point(side * 5.7f, 2.9f), g.Point(side * 5.7f, 2.9f), 0.05f, 4);
                    mesh.Beside(f, a, L).Light(side > 0 ? Right : Left, 3f);
                    mesh.Bar(f.Point(side * 5.1f, 6.35f), g.Point(side * 5.1f, 6.35f), 0.07f, 4);
                }
            }
            for (float s = Mathf.Ceil(from / 14f) * 14f; s < to; s += 14f)
            {
                Frame f = track.At(1, s);
                MeshData mesh = on(s).solid;
                mesh.Beside(f, s, L, 1).Light(new Color(0.75f, 0.90f, 1f), 7f);
                for (int k = 0; k + 1 < inner.Length; k++)
                    mesh.Bar(f.Point(inner[k].x * 0.985f, inner[k].y * 0.985f), f.Point(inner[k + 1].x * 0.985f, inner[k + 1].y * 0.985f), 0.075f, 5);
            }
            foreach (float s in new[] { from, to })
            {
                Frame f = track.At(1, s);
                MeshData mesh = on(s).solid;
                float way = s == from ? -1 : 1;
                mesh.Beside(f, s, L);
                for (int k = 0; k + 1 < inner.Length; k++)
                {
                    Vector3 a = f.Point(inner[k].x * 1.06f, inner[k].y * 1.06f), b = f.Point(inner[k + 1].x * 1.06f, inner[k + 1].y * 1.06f), z = f.forward * way * 0.5f;
                    mesh.Use(Stuff.Plain, Dark, 0.4f, 0.4f);
                    mesh.Bar(a, b, 0.62f, 6);
                    mesh.Light(Left, 7f);
                    mesh.Bar(a + z * 1.3f, b + z * 1.3f, 0.07f, 5);
                }
            }
            on(from).solid.Away();
        }

        // SKYWAY: glass sides, hoops overhead, and masts holding it up on cables.
        static void Skyway(Track track, Fork fork, System.Func<float, Span> on)
        {
            int i = 0;
            for (float s = fork.Nose + 40; s < fork.Rejoin - 36; s += 20f, i++) Hoop(on(s).solid, track.At(2, s), s, L + 0.95f, 6.6f, i % 2 == 0 ? Right : new Color(0.55f, 0.35f, 1f));
            foreach (float at in new[] { 0.32f, 0.68f })
            {
                float s = Mathf.Lerp(fork.Nose, fork.Rejoin, at);
                Frame f = track.At(2, s);
                MeshData mesh = on(s).solid;
                Vector3 foot = new Vector3(f.pos.x, world.Foot(f.pos), f.pos.z) - f.right * (L + 2.6f), top = f.pos + Vector3.up * 30f - f.right * (L + 1.2f);
                mesh.Away().Use(Stuff.Concrete, Concrete, 0.5f);
                mesh.Bar(foot, top, 1.0f, 8, 0.45f);
                mesh.Light(Right, 5f);
                mesh.Bar(top + Vector3.up * 0.2f, top + Vector3.up * 3f, 0.09f, 5);
                on(s).flares.Flare(top + Vector3.up * 3f, 1.6f, new Color(1f, 0.15f, 0.1f, 0.6f));
                mesh.Use(Stuff.Plain, Steel, 0.4f, 0.6f);
                for (int k = 1; k <= 5; k++)
                    foreach (int way in new[] { -1, 1 })
                    {
                        Frame g = track.At(2, s + way * k * 9f);
                        mesh.Bar(top - Vector3.up * (k * 1.3f), g.Point(-L - 0.6f, 0.6f), 0.045f, 4);
                    }
            }
            Entrance(track, fork, on(fork.Nose + 12), Right);
        }

        // ALLEY: back streets, with signs hanging over the road.
        static void Alley(Track track, Fork fork, System.Func<float, Span> on)
        {
            Color[] colors = { Left, Right, new Color(1f, 0.55f, 0.10f), new Color(0.35f, 1f, 0.45f), new Color(1f, 0.20f, 0.15f), new Color(0.65f, 0.40f, 1f) };
            string[] words = { "RAMEN", "HOTEL", "24H", "BAR", "SUSHI", "ARCADE", "NOODLE", "OPEN", "CLUB", "TAXI", "PIZZA", "NOVA", "TYRES", "DELI" };
            var random = new System.Random(5);
            int i = 0;
            for (float s = fork.Nose + 44; s < fork.Rejoin - 40; s += 15.5f, i++)
            {
                Frame f = track.At(3, s);
                MeshData mesh = on(s).solid;
                foreach (int side in new[] { -1, 1 })
                {
                    Color c = colors[random.Next(colors.Length)];
                    string word = words[random.Next(words.Length)];
                    float seed = (float)random.NextDouble(), out1 = L + 1.55f, up = 3.6f + (float)random.NextDouble() * 1.6f;
                    mesh.Beside(f, s, L);
                    if (random.Next(3) > 0)
                    {
                        // A sign sticking out from the wall, read from the road.
                        float height = 0.95f, half = NeonText.Width(word, height) * 0.5f + 0.35f;
                        Vector3 at = f.Point(side * (out1 - half), up + 0.9f);
                        mesh.Use(Stuff.Plain, new Color(0.10f, 0.10f, 0.13f), 0.4f, 0.2f);
                        mesh.Box(at + f.forward * 0.16f, f.right * half, f.up * 0.85f, f.forward * 0.08f);
                        NeonText.Write(mesh, word, at, f.right, f.up, height, 0.06f, c, 8f, seed);
                        mesh.Light(c, 3f, seed);
                        foreach (int k in new[] { -1, 1 }) mesh.Bar(at - f.right * half + f.up * (0.8f * k), at + f.right * half + f.up * (0.8f * k), 0.035f, 4);
                    }
                    else
                    {
                        mesh.Use(Stuff.Screen, Color.black, 0.3f, 0, 2.2f, seed);
                        Vector3 at = f.Point(side * (out1 + 0.05f), 4.6f);
                        mesh.Panel(at, f.forward * (-side * 3.2f), f.up * 1.9f);
                    }
                    on(s).flares.Flare(f.Point(side * (out1 - 0.8f), up + 0.8f), 2.0f, new Color(c.r, c.g, c.b, 0.25f));
                }
                // Cables with lanterns across the road.
                if (i % 2 == 0)
                {
                    mesh.Beside(f, s, L);
                    Vector3 last = f.Point(-L - 1.6f, 7.8f);
                    for (int k = 1; k <= 8; k++)
                    {
                        float t = k / 8f;
                        Vector3 p = f.Point(Mathf.Lerp(-L - 1.6f, L + 1.6f, t), 7.8f - Mathf.Sin(t * Mathf.PI) * 0.9f) + f.forward * 5f;
                        if (k == 1) last += f.forward * 5f;
                        mesh.Use(Stuff.Plain, Dark, 0.6f);
                        mesh.Bar(last, p, 0.02f, 3);
                        if (k < 8)
                        {
                            mesh.Light(k % 2 == 0 ? new Color(1f, 0.30f, 0.12f) : Lamp, 4.5f);
                            mesh.Bar(p - f.up * 0.05f, p - f.up * 0.42f, 0.15f, 7);
                        }
                        last = p;
                    }
                }
                mesh.Away();
            }
            Entrance(track, fork, on(fork.Nose + 12), colors[2]);
        }

        /// <summary>The name over the way in.</summary>
        static void Entrance(Track track, Fork fork, Span span, Color neon)
        {
            float s = fork.Nose + 14f;
            Frame f = track.At(fork.Lane, s);
            Hoop(span.solid, f, s, L + 0.95f, 6.6f, neon);
            span.solid.Beside(f, s, L);
            float height = Mathf.Min(1.1f, 9f / (fork.Name.Length * 0.93f));
            NeonText.Write(span.solid, fork.Name, f.Point(0, 7.6f) - f.forward * 0.2f, f.right, f.up, height, 0.07f, neon, 9f);
            span.solid.Away();
        }

        // The line, the gantry over it and its lights.
        static void Start(Track track, Span span)
        {
            MeshData mesh = span.solid;
            for (int i = 0; i < 2; i++)
            {
                Frame a = track.At(-1.6f + i * 1.6f), b = track.At(i * 1.6f);
                mesh.Beside(a, 0, W).Use(Stuff.Chequers, Color.white, 0.4f);
                mesh.Quad(a.Point(-W, 0.03f), b.Point(-W, 0.03f), b.Point(W, 0.03f), a.Point(W, 0.03f), W * 2 / 0.8f, 2);
            }
            Frame f = track.At(0);
            mesh.Beside(f, 0, W);
            mesh.Use(Stuff.Plain, Dark, 0.35f, 0.6f);
            foreach (int side in new[] { -1, 1 })
            {
                Beam(mesh, f, side * (W + 1.9f), 4.6f, 0.65f, 5.8f, 0.65f);
                mesh.Light(side < 0 ? Left : Right, 6f);
                foreach (int k in new[] { -1, 1 }) mesh.Bar(f.Point(side * (W + 1.9f) + k * 0.66f, 0) - f.forward * 0.68f, f.Point(side * (W + 1.9f) + k * 0.66f, 10.3f) - f.forward * 0.68f, 0.06f, 5);
                mesh.Use(Stuff.Plain, Dark, 0.35f, 0.6f);
            }
            Beam(mesh, f, 0, 9.0f, W + 2.6f, 1.45f, 0.55f);
            mesh.Use(Stuff.Chequers, Color.white, 0.5f, 0, 0.5f);
            mesh.Panel(f.Point(0, 7.75f) - f.forward * 0.57f, f.right * (W + 1.2f), f.up * 0.22f, (W + 1.2f) * 2 / 0.44f, 1);
            NeonText.Write(mesh, "APEX RUSH", f.Point(0, 9.25f) - f.forward * 0.66f, f.right, f.up, 1.45f, 0.10f, new Color(1f, 0.90f, 0.80f), 7f);
            NeonText.Write(mesh, "FINISH", f.Point(0, 9.25f) + f.forward * 0.66f, -f.right, f.up, 1.5f, 0.09f, Amber, 7f);
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Use(Stuff.Screen, Color.black, 0.3f, 0, 2.2f, side < 0 ? 0.1f : 0.62f);
                mesh.Panel(f.Point(side * 9.6f, 9.05f) - f.forward * 0.6f, f.right * 2.0f, f.up * 1.15f);
                span.flares.Flare(f.Point(side * 4f, 9.2f) - f.forward, 4.5f, new Color(1f, 0.75f, 0.55f, 0.16f));
            }
            // Boxes painted on the grid.
            mesh.Use(Stuff.Plain, new Color(0.75f, 0.75f, 0.75f), 0.4f);
            for (int i = 0; i < 8; i++)
            {
                float s = -8f - i * 7f, x = i % 2 == 0 ? -3f : 3f;
                Frame g = track.At(s);
                mesh.Beside(g, s, W);
                mesh.Quad(g.Point(x - 1.5f, 0.025f), g.Point(x - 1.5f, 0.025f) + g.forward * 0.16f, g.Point(x + 1.5f, 0.025f) + g.forward * 0.16f, g.Point(x + 1.5f, 0.025f));
            }
            mesh.Away();
        }

        // Tiers full of people under a lit roof.
        static void Stand(Track track, MeshData mesh, MeshData flares, float s, int side)
        {
            const float length = 28f;
            Frame f = track.At(s + length * 0.5f);
            Vector3 along = f.forward * (length * 0.5f), outward = f.right * side, o = f.Point(side * (W + 3.2f), 0);
            Vector3 x = along * -side; // to the right, for someone looking at the stand from the road
            mesh.Away();
            const int tiers = 9;
            for (int i = 0; i < tiers; i++)
            {
                Vector3 step = o + outward * (i * 1.75f) + Vector3.up * (1.2f + i * 1.05f);
                mesh.Use(Stuff.Plain, Concrete, 0.7f, 0, 0, 0, 0.6f);
                mesh.Box(step + outward * 0.87f - Vector3.up * 0.55f, along, Vector3.up * 0.55f, outward * 0.87f);
                mesh.Use(Stuff.Crowd, Color.black, 0.8f, 0, 0, 0, 0.6f);
                int k = mesh.Vertices.Count;
                Vector3 c = step + outward * 0.35f + Vector3.up * 0.80f, y = Vector3.up * 0.85f;
                // Leaning back a little, so each row shows over the one in front.
                float u = i * 13.7f + (side > 0 ? 0 : 50) + s;
                mesh.Vertex(c - x - y, -outward, u, i);
                mesh.Vertex(c - x + y, -outward, u, i + 0.995f);
                mesh.Vertex(c + x + y, -outward, u + length, i + 0.995f);
                mesh.Vertex(c + x - y, -outward, u + length, i);
                mesh.Quad(k, k + 1, k + 2, k + 3);
            }
            Vector3 back = o + outward * (tiers * 1.75f + 0.4f);
            mesh.Use(Stuff.Concrete, Dark, 0.6f);
            mesh.Box(back + Vector3.up * (-f.pos.y * 0.5f + 7.5f), along, Vector3.up * (f.pos.y * 0.5f + 7.5f), outward * 0.4f);
            foreach (int k in new[] { -1, 1 }) mesh.Box(o + outward * 8f + along * k + Vector3.up * (-f.pos.y * 0.5f), f.forward * 0.4f, Vector3.up * (f.pos.y * 0.5f), outward * 7.5f);
            // Roof, on arms from the back wall.
            Vector3 roof = back + Vector3.up * 15.2f - outward * 7.5f, slope = outward * 8.2f - Vector3.up * 0.9f;
            mesh.Use(Stuff.Plain, new Color(0.24f, 0.24f, 0.29f), 0.4f, 0.4f);
            mesh.Box(roof, along, Vector3.up * 0.18f, slope);
            foreach (float k in new[] { -0.8f, 0f, 0.8f }) mesh.Bar(back + along * k + Vector3.up * 9f, roof + along * k - slope * 0.7f, 0.16f, 6);
            mesh.Light(side > 0 ? Right : Left, 5f);
            mesh.Bar(roof - slope - along, roof - slope + along, 0.09f, 5);
            mesh.Light(new Color(0.9f, 0.95f, 1f), 9f);
            foreach (float k in new[] { -0.6f, 0f, 0.6f })
            {
                Vector3 p = roof - slope * 0.85f + along * k - Vector3.up * 0.3f;
                mesh.Box(p, f.forward * 0.8f, Vector3.up * 0.08f, outward * 0.25f);
                flares.Flare(p - Vector3.up * 0.2f, 2.2f, new Color(0.8f, 0.9f, 1f, 0.4f));
            }
            // Boards along the front.
            mesh.Use(Stuff.Screen, Color.black, 0.3f, 0, 1.6f, Mathf.Repeat(s * 0.0371f + side * 0.2f, 1f));
            Vector3 front = o + Vector3.up * 0.95f - outward * 0.05f;
            int q = mesh.Vertices.Count;
            Vector3 h = Vector3.up * 0.5f;
            mesh.Quad(front - x - h, front - x + h, front + x + h, front + x - h);
        }
    }
}
