using System;
using System.Collections.Generic;
using UnityEngine;
using Ring = ModelBuilder.Ring;

namespace ZombieFilming
{
    /// <summary>
    /// Where it's filmed. The map is the game's own (Street.cs), with its pieces laid out by hand and a hole in its +Z wall. Beyond that
    /// hole a street runs on to z = 170: that one is only made for the intro. Another seed is another street.
    /// </summary>
    sealed class Set
    {
        public const float Half = 25f, End = 170f, Front = 7.6f; // Front: from the middle of the street to the houses
        const float Road = 3.5f, Kerb = 3.78f;
        static readonly Grit Brick = (Grit)14; // only FilmSolid.shader knows it
        static readonly Color Concrete = new Color(0.44f, 0.43f, 0.41f), Iron = new Color(0.16f, 0.16f, 0.17f), Glass = new Color(0.03f, 0.04f, 0.05f);

        readonly List<Stage.Thing> things = new List<Stage.Thing>();
        /// <summary>Cars: where, how they're turned. The horde climbs over them.</summary>
        readonly List<(Vector3 at, float turn)> cars = new List<(Vector3, float)>();
        /// <summary>What the horde goes round: x, z and how wide.</summary>
        readonly List<Vector3> round = new List<Vector3>();
        /// <summary>The street's lamps: foot, and which way the arm reaches.</summary>
        public static readonly (Vector3 foot, float turn)[] StreetLamps = { (new Vector3(4.5f, 0, 34f), -90f), (new Vector3(-4.5f, 0, 50f), 90f), (new Vector3(4.5f, 0, 65f), -90f), (new Vector3(4.5f, 0, 77f), -90f), (new Vector3(-4.5f, 0, 90f), 90f), (new Vector3(4.5f, 0, 105f), -90f), (new Vector3(-4.5f, 0, 121f), 90f), (new Vector3(4.5f, 0, 138f), -90f) };
        public static readonly (Vector3 foot, float turn)[] MapLamps = { (new Vector3(4.6f, 0, -14), -90f), (new Vector3(-4.6f, 0, 11), 90f), (new Vector3(4.6f, 0, 19), -90f), (new Vector3(14, 0, 4.6f), 180f), (new Vector3(-16, 0, -4.6f), 0f), (new Vector3(-21, 0, 4.6f), 180f) };
        public static readonly Vector3[] Fires = { new Vector3(-8.2f, 0, -20.5f), new Vector3(9.5f, 0, -8f), new Vector3(-10f, 0, 14f) };
        public static readonly Vector3 PoliceAt = new Vector3(8.6f, 0, 9.5f); public const float PoliceTurn = 205f;

        public Set(int seed)
        {
            Map();
            Street(seed);
        }

        void Put(int mesh, Vector3 at, float turn = 0f, Color? tint = null, float luck = 0f, float size = 1f) => things.Add(new Stage.Thing { Mesh = mesh, At = Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one * size), Tint = tint ?? Color.white, Fx = new Vector4(0, 0, 0, luck) });
        void Put(Shape shape, int variant, Vector3 at, float turn = 0f, Color? tint = null, float luck = 0f, float size = 1f) => Put(Stage.Of(shape, variant), at, turn, tint, luck, size);

        // ---------------------------------------------------------------- the map

        void Map()
        {
            for (int i = 0; i < StreetModels.TilesAcross * StreetModels.TilesAcross; i++) Put(Shape.Ground, i, Vector3.zero);
            // kinds: 0 whole with a hazard sign, 1 RUN, 2 broken, 3 HELP US, 4 NO WAY OUT. The far wall, where they end up, first; then -X, +Z (with the hole), +X.
            int[][] kinds = { new[] { 0, 3, 2, 1, 4, 0, 3, 2, 1, 0 }, new[] { 0, 1, 4, 3, 2, 0, 1, 3, 4, 0 }, new[] { 0, 3, 1, 2, -1, -1, 2, 0, 4, 0 }, new[] { 0, 2, 0, 3, 1, 4, 2, 0, 3, 0 } };
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < 10; i++)
                    if (kinds[side][i] >= 0) Put(Shape.Wall, kinds[side][i], Quaternion.Euler(0, side * 90f, 0) * new Vector3((i + 0.5f) * StreetModels.WallLength - Half, 0, -Half), side * 90f);
            Put(city = Stage.Keep(City), Vector3.zero, 0f); Put(Beyond(), Vector3.zero, 0f);
            foreach (var l in MapLamps) Put(Shape.StreetLamp, 0, l.foot, l.turn);

            Car(PoliceAt, PoliceTurn, StreetModels.Police, new Color(0.2f, 0.23f, 0.3f));
            Car(new Vector3(-7.4f, 0, 5.2f), 62f, StreetModels.Wreck, new Color(0.42f, 0.1f, 0.08f));
            Car(new Vector3(12.5f, 0, -15.5f), 20f, StreetModels.Sedan, new Color(0.12f, 0.3f, 0.34f));
            foreach (var f in Fires) { Put(Shape.FireDrum, 0, f, 40f); round.Add(new Vector3(f.x, f.z, 1f)); }
            var paint = new Color(0.13f, 0.24f, 0.34f);
            foreach (var c in new[] { new Vector3(7.4f, 0, -21f), new Vector3(9.2f, 0, -21.6f), new Vector3(-12.5f, 0, -13f), new Vector3(-11f, 0, -21.8f), new Vector3(15f, 0, 2f), new Vector3(-15f, 0, 10f), new Vector3(17f, 0, 17f) })
            {
                Put(Shape.Crate, (int)(c.x + 30) % 3, c + Vector3.up * 0.75f, c.x * 17f, null, 0.3f, 1.5f); round.Add(new Vector3(c.x, c.z, 1.3f));
                if (c.x < -10f) Put(Shape.Crate, 1, c + Vector3.up * 2.05f, c.x * 31f, null, 0.7f, 1.1f);
            }
            foreach (var d in new[] { new Vector3(6.1f, 0, -22.4f), new Vector3(-6.4f, 0, -22.6f), new Vector3(11f, 0, -5f), new Vector3(-13.2f, 0, 3f) }) { Put(Shape.Drum, StreetModels.Rusty, d, d.z * 50f, paint, 0.4f); round.Add(new Vector3(d.x, d.z, 0.8f)); }
            foreach (var b in new[] { new Vector3(-6.2f, 0, 21f), new Vector3(7f, 0, 16f), new Vector3(-8f, 0, -9f) }) { Put(Shape.Barricade, 0, b, b.x * 23f, null, 0.2f); round.Add(new Vector3(b.x, b.z, 1.6f)); }
            for (int i = 0; i < 6; i++) { var p = new[] { new Vector3(-19, 0, -19), new Vector3(18, 0, -9), new Vector3(-20, 0, 8), new Vector3(12, 0, 21), new Vector3(20, 0, 9), new Vector3(-12, 0, 20) }[i]; Put(Shape.Tree, i % 3, p, i * 77f, null, i * 0.17f, 1.05f); }
            foreach (var (x, z, r) in new[] { (-1.5f, 13f, 1.2f), (2.2f, -6f, 0.9f), (-2.8f, -17f, 1.1f), (1f, 27f, 1.3f) }) Put(Shape.Splat, (int)(x + 5) % 4, new Vector3(x, 0.012f, z), x * 60f, new Color(0.24f, 0.012f, 0.01f), 0f, r);
        }

        /// <summary>The far-off city, without the part of it where the street is.</summary>
        static Mesh City()
        {
            var m = ModelShop.MeshFor(Shape.City, 0); var at = m.vertices; var three = m.triangles; int n = at.Length; var root = new int[n]; for (int i = 0; i < n; i++) root[i] = i; // each of these copies all of it
            int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            var same = new Dictionary<Vector3, int>(n); for (int i = 0; i < n; i++) if (same.TryGetValue(at[i], out int j)) root[Root(i)] = Root(j); else same[at[i]] = i;
            for (int i = 0; i < three.Length; i += 3) { root[Root(three[i])] = Root(three[i + 1]); root[Root(three[i + 1])] = Root(three[i + 2]); }
            var low = new Dictionary<int, Vector3>(); var high = new Dictionary<int, Vector3>();
            for (int i = 0; i < n; i++) { int r = Root(i); var v = at[i]; low[r] = low.TryGetValue(r, out var a) ? Vector3.Min(a, v) : v; high[r] = high.TryGetValue(r, out var b) ? Vector3.Max(b, v) : v; }
            bool Gone(int r) => high[r].z > 24f && low[r].x < 21f && high[r].x > -21f;
            var keep = new List<int>(three.Length); for (int i = 0; i < three.Length; i += 3) if (!Gone(Root(three[i]))) for (int k = 0; k < 3; k++) keep.Add(three[i + k]);
            return Stage.Part(m, "City", keep);
        }

        /// <summary>Dark ground out to the horizon, for when the camera sees over the walls.</summary>
        static int Beyond() { var s = new ModelBuilder(47); s.Paint(new Color(0.03f, 0.03f, 0.035f), Grit.Plain).Box(new Vector3(0, -1.2f, 60f), new Vector3(600f, 1f, 600f), 0f); return Stage.Keep(s, "Beyond"); }

        void Car(Vector3 at, float turn, int kind, Color paint) { Put(Shape.Car, kind, at, turn, paint, Stage.Luck((int)(at.x * 10f + at.z * 7f))); cars.Add((at, turn)); }

        /// <summary>How high the horde stands there: on top of a car, or on the ground.</summary>
        public float Ground(float x, float z)
        {
            float high = 0f;
            foreach (var c in cars)
            {
                var p = Quaternion.Euler(0, -c.turn, 0) * new Vector3(x - c.at.x, 0, z - c.at.z);
                float over = Stage.Step(2.75f, 1.9f, Mathf.Abs(p.x)) * Stage.Step(1.5f, 0.75f, Mathf.Abs(p.z)); if (over <= 0f) continue;
                high = Mathf.Max(high, over * Mathf.Lerp(1.02f, 1.78f, Stage.Step(1.35f, 0.6f, Mathf.Abs(p.x + 0.25f))));
            }
            return high;
        }

        /// <summary>Steps aside for what can't be climbed.</summary>
        public Vector3 Around(Vector3 p)
        {
            foreach (var o in round) { var d = new Vector2(p.x - o.x, p.z - o.y); float far = d.magnitude; if (far < o.z * 2f) p.x += (d.x >= 0f ? 1f : -1f) * o.z * Stage.Step(o.z * 2f, 0f, far) * 1.1f; }
            return p;
        }

        // ---------------------------------------------------------------- the street outside

        void Street(int seed)
        {
            const float Tile = 13.5f;
            for (int i = 0; Half + i * Tile < End; i++) Ground(Half + i * Tile, Half + (i + 1) * Tile, seed + i);
            foreach (int side in new[] { -1, 1 })
            {
                float z = 26.5f; int n = 0;
                while (z < End)
                {
                    int id = seed * 31 + n * 7 + (side + 1) * 500; n++;
                    float wide = Mathf.Lerp(9f, 15f, Stage.Luck(id)); wide = Mathf.Round(wide / 1.5f) * 1.5f;
                    var turn = Quaternion.Euler(0, side * 90f, 0);
                    Put(Building(id, wide), new Vector3(side * Front, 0, z + wide * 0.5f), side * 90f);
                    z += wide + (Stage.Luck(id, 5) < 0.35f ? 2.6f : 0.02f);
                }
            }
            foreach (var l in StreetLamps) Put(Shape.StreetLamp, 0, l.foot, l.turn);

            // What's been left behind.
            var paints = new[] { new Color(0.42f, 0.1f, 0.08f), new Color(0.12f, 0.3f, 0.34f), new Color(0.52f, 0.48f, 0.4f), new Color(0.2f, 0.23f, 0.3f) };
            (float x, float z, float turn, int kind)[] parked = { (-3.3f, 33.5f, 82f, 2), (3.5f, 44f, 97f, 0), (-3.4f, 60f, 86f, 0), (3.6f, 83.5f, 108f, 2), (-3.2f, 84f, 74f, 0), (-3.7f, 97f, 97f, 2), (3.3f, 98f, 88f, 0), (3.4f, 113f, 60f, 2), (-3.3f, 112f, 92f, 0), (-1.6f, 131f, 35f, 2), (3.4f, 146f, 90f, 0) };
            for (int i = 0; i < parked.Length; i++) Car(new Vector3(parked[i].x, 0, parked[i].z), parked[i].turn, parked[i].kind, paints[(i + seed) % 4]);
            int bags = Rubbish(), box = PaperBox(), plug = Hydrant(), bin = Dumpster(), sign = DeadEnd(), bits = Debris();
            for (int i = 0; i < 16; i++)
            {
                int side = i % 2 == 0 ? 1 : -1; float z = 31f + i * 8.1f + Stage.Luck(seed, i) * 4f, x = side * Stage.Luck(seed, i + 40, 5.4f, 6.8f);
                int what = i % 4;
                Put(what == 0 ? bags : what == 1 ? box : what == 2 ? plug : bin, new Vector3(what == 2 ? side * 4.7f : what == 3 ? side * 6.6f : x, 0.075f, z), what == 0 ? i * 70f : side * 90f, null, i * 0.13f);
            }
            for (int i = 0; i < 12; i++) Put(bits, new Vector3(Stage.Luck(seed, i + 80, -2.5f, 2.5f), 0.01f, 30f + i * 9.5f), i * 47f, null, i * 0.09f);
            for (int i = 0; i < 9; i++) Put(Shape.Splat, i % 4, new Vector3(Stage.Luck(seed, i + 60, -3f, 3f), 0.012f, 36f + i * 13f), i * 61f, new Color(0.24f, 0.012f, 0.01f), 0f, Stage.Luck(seed, i + 70, 0.6f, 1.4f));
            Put(sign, new Vector3(-4.6f, 0.05f, 39f), 0f);
            Put(Shape.Barricade, 0, new Vector3(-5.6f, 0.02f, 27.6f), 12f); Put(Shape.Barricade, 0, new Vector3(5.8f, 0.02f, 28f), -20f);
        }

        static float Smooth(float x, float z) => 0.005f * ModelBuilder.Wobble(new Vector3(x * 0.35f, 0, z * 0.35f), 5f) - 0.002f; // StreetModels has it too, so the two roads meet

        void Ground(float z0, float z1, int seed)
        {
            var s = new ModelBuilder(seed * 3 + 1);
            s.Paint(new Color(0.17f, 0.17f, 0.18f), Grit.Asphalt).Sheet(-Road, Road, z0, z1, 1f, Smooth, (x, z) => Make.Shade(new Color(0.17f, 0.17f, 0.18f), 0.95f + 0.3f * ModelBuilder.Wobble(new Vector3(x * 0.2f, 0, z * 0.2f), 2f)));
            for (int side = -1; side <= 1; side += 2)
            {
                for (float z = z0; z < z1 - 0.01f; z += (z1 - z0) / 11f) { s.Paint(s.Vary(Make.Shade(Concrete, 0.8f), 0.14f), Grit.Concrete); s.At(side * (Road + Kerb) * 0.5f, 0.02f + s.Range(-0.012f, 0.012f), z + (z1 - z0) / 22f, s.Range(-1f, 1f), s.Range(-1f, 1f), s.Range(-1f, 1f)).Box(Vector3.zero, new Vector3(Kerb - Road, 0.13f, (z1 - z0) / 11f - 0.02f), 0.02f).Home(); }
                for (float z = z0; z < z1 - 0.01f; z += 1.35f) for (int k = 0; k < 3; k++) // paving
                {
                    float w = (Front - Kerb) / 3f;
                    s.Paint(s.Vary(Make.Shade(Concrete, 0.62f), 0.12f), Grit.Concrete);
                    s.At(side * (Kerb + w * (k + 0.5f)), 0.03f + s.Range(-0.012f, 0.008f), z + 0.675f, s.Range(-0.7f, 0.7f), 0, s.Range(-0.7f, 0.7f)).Box(Vector3.zero, new Vector3(w - 0.015f, 0.1f, 1.335f), 0.012f).Home();
                }
            }
            s.Paint(new Color(0.72f, 0.56f, 0.16f), Grit.Asphalt); // the line down the middle, worn
            for (float z = z0 + 0.8f; z < z1; z += 3f) for (int k = 0; k < 4; k++) if (!s.Chance(0.15f)) { float a = z + k * 0.37f, b = a + 0.36f, h = 0.075f * s.Range(0.85f, 1f); s.Quad(new Vector3(-h, 0.01f, a), new Vector3(-h, 0.01f, b), new Vector3(h, 0.01f, b), new Vector3(h, 0.01f, a)); }
            s.Paint(new Color(0.12f, 0.12f, 0.12f), Grit.Rust); // a drain
            s.Box(new Vector3(3.2f, 0.0f, (z0 + z1) * 0.5f), new Vector3(0.5f, 0.025f, 0.8f), 0.005f);
            Put(Stage.Keep(s, "Road"), Vector3.zero);
        }

        // A house stands with its front at z = 0, facing -Z, and its middle at x = 0.
        int Building(int id, float wide)
        {
            var s = new ModelBuilder(id);
            int floors = 3 + (int)(Stage.Luck(id, 1) * 3f), bays = Mathf.RoundToInt(wide / 3f); float bay = wide / bays, shop = 4.1f, storey = 3.3f, high = shop + floors * storey;
            bool brick = Stage.Luck(id, 2) < 0.72f;
            var wall = brick ? new[] { new Color(0.34f, 0.15f, 0.11f), new Color(0.27f, 0.17f, 0.13f), new Color(0.38f, 0.27f, 0.2f), new Color(0.22f, 0.12f, 0.1f) }[(int)(Stage.Luck(id, 3) * 4f)] : new[] { new Color(0.4f, 0.38f, 0.35f), new Color(0.33f, 0.35f, 0.36f) }[(int)(Stage.Luck(id, 3) * 2f)];
            var kind = brick ? Brick : Grit.Concrete; var trim = Make.Shade(Concrete, 0.72f);
            void Wall(float x0, float x1, float y0, float y1, float z0 = 0f, float z1 = 0.4f) { s.Paint(wall, kind).Box(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), 0.012f); }
            float left = -wide * 0.5f;

            // The sides and the dark inside.
            s.Paint(wall, kind).Box(new Vector3(0, high * 0.5f, 4.5f), new Vector3(wide, high, 7.9f), 0.02f);
            for (int f = 0; f < floors; f++)
            {
                float y = shop + f * storey, sill = y + 0.85f, top = y + 2.65f;
                Wall(left, left + wide, y, sill); Wall(left, left + wide, top, y + storey);
                for (int b = 0; b < bays; b++)
                {
                    float mid = left + (b + 0.5f) * bay, half = 0.62f;
                    Wall(left + b * bay, mid - half, sill, top); Wall(mid + half, left + (b + 1) * bay, sill, top);
                    s.Paint(trim, Grit.Concrete).Box(new Vector3(mid, sill - 0.05f, -0.05f), new Vector3(half * 2f + 0.3f, 0.12f, 0.24f), 0.015f).Box(new Vector3(mid, top + 0.12f, -0.015f), new Vector3(half * 2f + 0.34f, 0.24f, 0.09f), 0.015f);
                    float luck = s.Range(0f, 1f);
                    if (luck < 0.2f) // boarded up
                    {
                        for (int k = 0; k < 4; k++) { s.Paint(s.Vary(new Color(0.36f, 0.27f, 0.17f), 0.25f), Grit.Wood); s.At(new Vector3(mid, 0, 0), Quaternion.identity); s.Box(new Vector3(s.Range(-0.04f, 0.04f), sill + 0.25f + k * 0.44f, 0.08f), new Vector3(1.42f, 0.36f, 0.04f), 0.006f); s.Home(); }
                        continue;
                    }
                    s.Paint(Glass, luck < 0.45f ? Grit.Plain : Grit.Glass).Box(new Vector3(mid, (sill + top) * 0.5f, 0.27f), new Vector3(half * 2f, top - sill, 0.04f), 0.002f);
                    s.Paint(new Color(0.3f, 0.29f, 0.26f), Grit.Rust);
                    foreach (float y1 in new[] { sill + 0.04f, (sill + top) * 0.5f, top - 0.04f }) s.Box(new Vector3(mid, y1, 0.22f), new Vector3(half * 2f, 0.07f, 0.07f), 0.006f);
                    foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(mid + k * (half - 0.035f), (sill + top) * 0.5f, 0.22f), new Vector3(0.07f, top - sill, 0.07f), 0.006f);
                    if (luck > 0.8f) { s.Paint(new Color(0.42f, 0.41f, 0.38f), Grit.Rust).Box(new Vector3(mid, sill + 0.24f, -0.12f), new Vector3(0.72f, 0.45f, 0.6f), 0.02f); s.Paint(Iron, Grit.Metal); for (int k = 0; k < 6; k++) s.Box(new Vector3(mid, sill + 0.08f + k * 0.065f, -0.425f), new Vector3(0.62f, 0.02f, 0.02f), 0.002f); }
                    else if (luck > 0.68f) { s.Paint(new Color(0.4f, 0.36f, 0.3f), Grit.Cloth).Quad(new Vector3(mid - half, top, 0.24f), new Vector3(mid - half * 0.2f, top, 0.24f), new Vector3(mid - half * 0.55f, sill + 0.3f, 0.24f), new Vector3(mid - half, sill + 0.05f, 0.24f), true); }
                }
                s.Paint(trim, Grit.Concrete).Box(new Vector3(0, y + 0.06f, -0.03f), new Vector3(wide, 0.16f, 0.12f), 0.02f);
            }
            // The cornice, with its brackets.
            s.Paint(trim, Grit.Concrete).Box(new Vector3(0, high + 0.05f, -0.16f), new Vector3(wide + 0.1f, 0.34f, 0.7f), 0.03f).Box(new Vector3(0, high - 0.25f, -0.06f), new Vector3(wide, 0.3f, 0.34f), 0.03f);
            for (int k = 0; k <= bays * 2; k++) s.Box(new Vector3(left + k * bay * 0.5f, high - 0.3f, -0.22f), new Vector3(0.14f, 0.36f, 0.4f), 0.02f);
            s.Paint(wall, kind).Box(new Vector3(0, high + 0.6f, 0.2f), new Vector3(wide, 0.9f, 0.35f), 0.02f);

            // Shops: shutters, broken windows, doors, and a sign over them.
            var paint = new[] { new Color(0.1f, 0.2f, 0.16f), new Color(0.3f, 0.08f, 0.06f), new Color(0.1f, 0.13f, 0.24f), new Color(0.34f, 0.27f, 0.1f) }[(int)(Stage.Luck(id, 6) * 4f)];
            for (int b = 0; b <= bays; b++) { float x = left + b * bay; Wall(Mathf.Max(left, x - 0.24f), Mathf.Min(-left, x + 0.24f), 0f, shop); s.Paint(paint, Grit.Rust).Box(new Vector3(Mathf.Clamp(x, left + 0.12f, -left - 0.12f), 1.55f, -0.03f), new Vector3(0.24f, 3.1f, 0.07f), 0.01f); }
            s.Paint(paint, Grit.Rust).Box(new Vector3(0, 3.55f, -0.08f), new Vector3(wide, 0.78f, 0.2f), 0.02f).Box(new Vector3(0, 3.98f, -0.14f), new Vector3(wide, 0.1f, 0.36f), 0.02f);
            string name = new[] { "DINER", "PAWN", "DRUGS", "LIQUOR", "TOYS", "BOOKS", "BAKERY", "LAUNDRY", "HOTEL", "CAFE" }[(int)(Stage.Luck(id, 7) * 10f)];
            Letters(s, name, new Vector3(0, 3.55f, -0.186f), 0.5f, new Color(0.62f, 0.58f, 0.48f));
            int door = (int)(Stage.Luck(id, 8) * bays);
            for (int b = 0; b < bays; b++)
            {
                float x0 = left + b * bay + 0.24f, x1 = left + (b + 1) * bay - 0.24f, mid = (x0 + x1) * 0.5f, w = x1 - x0, luck = s.Range(0f, 1f);
                if (b == door)
                {
                    Wall(x0, mid - 0.6f, 0f, 3.2f, 0.1f); Wall(mid + 0.6f, x1, 0f, 3.2f, 0.1f);
                    s.Paint(Make.Shade(paint, 1.2f), Grit.Wood).Box(new Vector3(mid, 1.25f, 0.3f), new Vector3(1.16f, 2.5f, 0.07f), 0.01f);
                    s.Paint(Glass, Grit.Glass).Box(new Vector3(mid, 1.75f, 0.255f), new Vector3(0.7f, 1.1f, 0.03f), 0.004f).Box(new Vector3(mid, 2.85f, 0.25f), new Vector3(1.1f, 0.5f, 0.03f), 0.004f);
                    if (luck < 0.5f) foreach (float tilt in new[] { -28f, 24f }) { s.Paint(s.Vary(new Color(0.38f, 0.28f, 0.17f), 0.2f), Grit.Wood).At(mid, 1.5f, -0.02f, 0, 0, tilt).Box(Vector3.zero, new Vector3(1.7f, 0.17f, 0.04f), 0.006f).Home(); }
                }
                else if (luck < 0.45f) // a shutter
                {
                    s.Paint(new Color(0.33f, 0.34f, 0.34f), Grit.Rust);
                    for (int k = 0; k < 18; k++) s.Box(new Vector3(mid, 0.1f + k * 0.17f, 0.14f), new Vector3(w, 0.15f, 0.06f), 0.03f);
                    if (luck < 0.22f) Letters(s, luck < 0.1f ? "DEAD INSIDE" : "RUN", new Vector3(mid, 1.6f, 0.1f), luck < 0.1f ? 0.3f : 0.8f, new Color(0.42f, 0.04f, 0.03f), true);
                }
                else // a shop window, mostly gone
                {
                    Wall(x0, x1, 0f, 0.6f, 0.05f);
                    s.Paint(new Color(0.02f, 0.02f, 0.025f), Grit.Plain).Box(new Vector3(mid, 1.9f, 0.5f), new Vector3(w, 2.6f, 0.05f), 0.004f);
                    s.Paint(new Color(0.1f, 0.13f, 0.14f), Grit.Glass);
                    for (int k = 0; k < 7; k++)
                    {
                        bool up = k % 2 == 0; float x = Mathf.Lerp(x0, x1, (k + 0.5f) / 7f), y = up ? 3.2f : 0.6f, dir = up ? -1f : 1f, r = w / 7f;
                        s.Triangle(new Vector3(x - r, y, 0.2f), new Vector3(x + r, y, 0.2f), new Vector3(x + s.Range(-0.2f, 0.2f), y + dir * s.Range(0.3f, 1.3f), 0.2f), true);
                    }
                    s.Paint(new Color(0.24f, 0.23f, 0.21f), Grit.Rust); foreach (float x in new[] { x0, x1 }) s.Box(new Vector3(x, 1.9f, 0.2f), new Vector3(0.09f, 2.6f, 0.09f), 0.008f);
                    if (luck > 0.72f) // an awning in rags
                    {
                        var cloth = Make.Shade(paint, 1.7f);
                        for (int k = 0; k < 8; k++)
                        {
                            float a = Mathf.Lerp(x0, x1, k / 8f), c = Mathf.Lerp(x0, x1, (k + 1) / 8f), hang = s.Range(0.15f, 0.55f); if (s.Chance(0.18f)) continue;
                            s.Paint(k % 2 == 0 ? cloth : new Color(0.5f, 0.47f, 0.4f), Grit.Cloth).Quad(new Vector3(a, 3.15f, -0.1f), new Vector3(c, 3.15f, -0.1f), new Vector3(c, 2.55f, -1.25f), new Vector3(a, 2.55f, -1.25f), true).Quad(new Vector3(a, 2.55f, -1.25f), new Vector3(c, 2.55f, -1.25f), new Vector3(c - 0.03f, 2.55f - hang, -1.24f), new Vector3(a + 0.03f, 2.55f - hang * 0.7f, -1.26f), true);
                        }
                        s.Paint(Iron, Grit.Metal); foreach (float x in new[] { x0, x1 }) s.Rod(new Vector3(x, 3.15f, -0.05f), new Vector3(x, 2.55f, -1.25f), 0.018f).Rod(new Vector3(x, 2.4f, 0f), new Vector3(x, 2.55f, -1.25f), 0.014f);
                    }
                }
            }
            if (Stage.Luck(id, 9) < 0.5f) Escape(s, left + (0.5f + (int)(Stage.Luck(id, 10) * (bays - 1))) * bay, shop, storey, floors, bay);
            s.Paint(Iron, Grit.Rust).Rod(new Vector3(-left - 0.35f, 0f, -0.07f), new Vector3(-left - 0.35f, high, -0.07f), 0.055f, -1f, 7); // a drainpipe
            s.Recolour((p, c) => Make.Shade(c, Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0f, 2.2f, p.y))));
            return Stage.Keep(s, "House");
        }

        static void Escape(ModelBuilder s, float x, float shop, float storey, int floors, float bay)
        {
            s.Paint(Iron, Grit.Rust);
            float x0 = x - 0.95f, x1 = x + bay * 0.5f + 1.2f, out_ = -1.15f;
            for (int f = 0; f < floors; f++)
            {
                float y = shop + f * storey + 0.55f;
                for (int k = 0; k < 9; k++) s.Box(new Vector3((x0 + x1) * 0.5f, y, Mathf.Lerp(-0.08f, out_, k / 8f)), new Vector3(x1 - x0, 0.03f, 0.06f), 0.004f);
                foreach (float h in new[] { 0.5f, 0.95f }) { s.Rod(new Vector3(x0, y + h, out_), new Vector3(x1, y + h, out_), 0.016f, -1f, 5); foreach (float e in new[] { x0, x1 }) s.Rod(new Vector3(e, y + h, 0f), new Vector3(e, y + h, out_), 0.016f, -1f, 5); }
                for (int k = 0; k <= 8; k++) s.Rod(new Vector3(Mathf.Lerp(x0, x1, k / 8f), y, out_), new Vector3(Mathf.Lerp(x0, x1, k / 8f), y + 0.95f, out_), 0.01f, -1f, 4);
                if (f == floors - 1) continue;
                foreach (float z in new[] { -0.4f, -0.95f }) s.Rod(new Vector3(x0 + 0.2f, y, z), new Vector3(x1 - 0.2f, y + storey, z), 0.025f, -1f, 5);
                for (int k = 1; k < 12; k++) s.Box(Vector3.Lerp(new Vector3(x0 + 0.2f, y, -0.67f), new Vector3(x1 - 0.2f, y + storey, -0.67f), k / 12f), new Vector3(0.18f, 0.02f, 0.54f), 0.003f);
            }
            foreach (float z in new[] { -0.5f, -0.9f }) s.Rod(new Vector3(x0 + 0.3f, shop + 0.55f, z), new Vector3(x0 + 0.3f, shop - 1.6f, z), 0.02f, -1f, 5); // the ladder, pulled up
            for (int k = 0; k < 7; k++) s.Rod(new Vector3(x0 + 0.3f, shop + 0.4f - k * 0.3f, -0.5f), new Vector3(x0 + 0.3f, shop + 0.4f - k * 0.3f, -0.9f), 0.014f, -1f, 4);
        }

        /// <summary>Letters as strokes between points on a 2 wide, 4 high grid, as StreetModels paints them on its walls. Read from -Z.</summary>
        static readonly Dictionary<char, string> Strokes = new Dictionary<char, string>
        {
            { 'A', "00 04 24 22 02 22 20" }, { 'B', "00 04 14 23 12 02 12 21 10 00" }, { 'C', "24 04 00 20" }, { 'D', "00 04 14 23 21 10 00" }, { 'E', "20 00 02 12 02 04 24" }, { 'F', "00 02 12 02 04 24" }, { 'G', "24 04 00 20 22 12" }, { 'H', "00 04 02 22 24 20" }, { 'I', "10 14" },
            { 'K', "00 04 02 24 02 20" }, { 'L', "04 00 20" }, { 'N', "00 04 20 24" }, { 'O', "00 04 24 20 00" }, { 'P', "00 04 24 22 02" }, { 'Q', "00 04 24 20 00 20 11" }, { 'R', "00 04 24 22 02 20" }, { 'S', "00 20 22 02 04 24" }, { 'T', "04 24 14 10" }, { 'U', "04 00 20 24" }, { 'W', "04 00 12 20 24" }, { 'Y', "04 12 24 12 10" },
        };

        static void Letters(ModelBuilder s, string text, Vector3 middle, float size, Color c, bool byHand = false)
        {
            float step = size * 0.74f, x = middle.x - (text.Length - 1) * step * 0.5f;
            s.Paint(c, byHand ? Grit.Concrete : Grit.Rust);
            foreach (char letter in text)
            {
                if (Strokes.TryGetValue(letter, out var strokes))
                {
                    var points = strokes.Split(' '); float shake = byHand ? 0.03f : 0f;
                    Vector2 At(string p) => new Vector2(x + ((p[0] - '0') * 0.25f - 0.25f) * size + s.Range(-shake, shake), middle.y + ((p[1] - '0') * 0.25f - 0.5f) * size + s.Range(-shake, shake));
                    var a = At(points[0]);
                    for (int i = 1; i < points.Length; i++)
                    {
                        var b = At(points[i]); Vector2 d = (b - a).normalized * size * (byHand ? s.Range(0.06f, 0.085f) : 0.07f), n = new Vector2(-d.y, d.x);
                        Vector2 e = a - d * 0.7f, f = b + d * 0.7f; Vector3 V(Vector2 p) => new Vector3(p.x, p.y, middle.z - 0.002f);
                        s.Quad(V(e + n), V(f + n), V(f - n), V(e - n), true);
                        a = b;
                    }
                }
                x += step;
            }
        }

        // ---------------------------------------------------------------- odds and ends

        static int Rubbish()
        {
            var s = new ModelBuilder(41);
            for (int i = 0; i < 6; i++) { s.Paint(s.Vary(new Color(0.05f, 0.05f, 0.055f), 0.4f), Grit.Glass); var at = new Vector3(s.Range(-0.7f, 0.7f), 0.24f + (i > 3 ? 0.36f : 0f), s.Range(-0.35f, 0.35f)); float r = s.Range(0.26f, 0.38f); s.Blob(12, 9, d => at + new Vector3(d.x * r, d.y * r * (d.y > 0.8f ? 1.35f : 0.85f), d.z * r)); }
            s.Rough(0.05f, 6f);
            s.Paint(new Color(0.4f, 0.3f, 0.19f), Grit.Wood).At(1.1f, 0.2f, 0.1f, 0, 24f).Box(Vector3.zero, new Vector3(0.5f, 0.38f, 0.4f), 0.01f).Home();
            return Stage.Keep(s, "Rubbish");
        }

        static int PaperBox()
        {
            var s = new ModelBuilder(42);
            for (int i = 0; i < 2; i++)
            {
                var c = i == 0 ? new Color(0.42f, 0.08f, 0.06f) : new Color(0.1f, 0.2f, 0.36f); s.At(i * 0.62f - 0.3f, 0, 0, 0, s.Range(-9f, 9f), i == 1 ? 3f : 0f);
                s.Paint(c, Grit.Rust).Box(new Vector3(0, 0.78f, 0), new Vector3(0.5f, 0.72f, 0.42f), 0.03f).Box(new Vector3(0, 0.22f, 0), new Vector3(0.12f, 0.42f, 0.12f), 0.01f).Box(new Vector3(0, 0.03f, 0), new Vector3(0.42f, 0.05f, 0.36f), 0.01f);
                s.Paint(Glass, Grit.Glass).Box(new Vector3(0, 0.88f, -0.212f), new Vector3(0.38f, 0.36f, 0.01f), 0.003f).Home();
            }
            return Stage.Keep(s, "Newspapers");
        }

        static int Hydrant()
        {
            var s = new ModelBuilder(43);
            s.Paint(new Color(0.45f, 0.1f, 0.06f), Grit.Rust).Tube(12, new[] { new Ring(0f, 0.17f), new Ring(0.05f, 0.17f), new Ring(0.06f, 0.115f), new Ring(0.5f, 0.11f), new Ring(0.52f, 0.145f), new Ring(0.57f, 0.145f), new Ring(0.66f, 0.1f), new Ring(0.72f, 0.03f), new Ring(0.77f, 0.03f) });
            s.Rod(new Vector3(-0.19f, 0.42f, 0), new Vector3(0.19f, 0.42f, 0), 0.055f, -1f, 9).Rod(new Vector3(0, 0.36f, -0.19f), new Vector3(0, 0.36f, 0), 0.07f, -1f, 9);
            return Stage.Keep(s, "Hydrant");
        }

        static int Dumpster()
        {
            var s = new ModelBuilder(44); var c = new Color(0.1f, 0.22f, 0.15f);
            s.Paint(c, Grit.Rust).Box(new Vector3(0, 0.68f, 0), new Vector3(1.9f, 1.05f, 1.05f), 0.03f);
            for (int i = 0; i < 6; i++) s.Box(new Vector3(-0.8f + i * 0.32f, 0.66f, -0.55f), new Vector3(0.07f, 0.95f, 0.07f), 0.01f);
            s.Paint(new Color(0.05f, 0.05f, 0.05f), Grit.Plain); for (int i = 0; i < 2; i++) s.At(-0.48f + i * 0.96f, 1.26f, 0.05f, i == 0 ? -14f : 4f).Box(Vector3.zero, new Vector3(0.93f, 0.05f, 1.1f), 0.01f).Home();
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) s.Ball(new Vector3(x * 0.8f, 0.08f, z * 0.4f), new Vector3(0.04f, 0.08f, 0.08f), 8, 6);
            return Stage.Keep(s, "Dumpster");
        }

        static int Debris()
        {
            var s = new ModelBuilder(45);
            for (int i = 0; i < 16; i++) { float r = s.Range(0.02f, 0.09f); s.Paint(s.Vary(i % 3 == 0 ? new Color(0.3f, 0.14f, 0.1f) : Concrete, 0.3f), Grit.Concrete).At(new Vector3(s.Range(-1.8f, 1.8f), r * 0.4f, s.Range(-2.5f, 2.5f)), Quaternion.Euler(s.Range(-30f, 30f), s.Range(0f, 360f), s.Range(-30f, 30f))).Box(Vector3.zero, new Vector3(r * 2f, r, r * 1.4f), r * 0.2f).Home(); }
            for (int i = 0; i < 12; i++) { s.Paint(s.Vary(new Color(0.5f, 0.48f, 0.42f), 0.2f), Grit.Cloth).At(new Vector3(s.Range(-2.4f, 2.4f), 0.006f, s.Range(-3f, 3f)), Quaternion.Euler(s.Range(-4f, 4f), s.Range(0f, 360f), s.Range(-4f, 4f))).Box(Vector3.zero, new Vector3(0.21f, 0.004f, 0.29f), 0.001f).Home(); }
            return Stage.Keep(s, "Debris");
        }

        /// <summary>A yellow diamond on a post. It faces up the street, so whoever comes running could have read it.</summary>
        static int DeadEnd()
        {
            var s = new ModelBuilder(46);
            s.Paint(new Color(0.3f, 0.31f, 0.3f), Grit.Metal).Rod(Vector3.zero, new Vector3(0.05f, 2.9f, 0), 0.03f, -1f, 6);
            s.At(0.05f, 2.35f, 0.05f, 0, 180f, 45f).Paint(new Color(0.8f, 0.55f, 0.05f), Grit.Rust).Box(Vector3.zero, new Vector3(0.92f, 0.92f, 0.012f), 0.004f).Home();
            s.At(0.05f, 2.35f, 0.066f, 0, 180f, 0f); Letters(s, "DEAD", new Vector3(0, 0.16f, 0), 0.24f, new Color(0.03f, 0.03f, 0.03f)); Letters(s, "END", new Vector3(0, -0.13f, 0), 0.24f, new Color(0.03f, 0.03f, 0.03f)); s.Home();
            return Stage.Keep(s, "Dead end");
        }

        // ---------------------------------------------------------------- every picture

        int city;
        /// <summary>far: with the city in the distance, which is only made to be seen from inside the walls.</summary>
        public void Draw(Stage s, bool far = true) { foreach (var t in things) if (far || t.Mesh != city) s.Things.Add(t); }

        /// <summary>A street lamp that is on, this much.</summary>
        public static void Lamp(Stage s, (Vector3 foot, float turn) lamp, float on, float power = 1f, bool shadow = true, float air = 0.5f)
        {
            var turn = Quaternion.Euler(0, lamp.turn, 0); var head = lamp.foot + turn * new Vector3(0, 5.06f, 1.12f);
            if (on <= 0.01f) return;
            s.Put(Stage.Of(Shape.StreetLamp, 1), Matrix4x4.TRS(lamp.foot, turn, Vector3.one), Color.white * on);
            var warm = new Color(1f, 0.76f, 0.45f);
            s.Glow(head + Vector3.down * 0.1f, 2.4f, UI.Alpha(warm, 0.5f * on), 0.5f);
            s.Lamps.Add(new Stage.Lamp { At = head + Vector3.down * 0.06f, Way = Vector3.down, Colour = warm, Power = 62f * on * power, Reach = 19f, Wide = 128f, Core = 0.25f, Air = air * 0.3f, Shadow = shadow, Near = 0.4f });
        }

        /// <summary>The map as it is at night: its lamps, its fires and the police car's lights.</summary>
        public static void MapLights(Stage s, float t, int shadows, float lamps = 1f, float fires = 1f)
        {
            for (int i = 0; i < MapLamps.Length; i++) Lamp(s, MapLamps[i], i == 1 ? 0.55f + 0.45f * Stage.Step(-0.4f, 0f, Stage.Drift(t * 3f, 77)) : 1f, lamps, i < shadows, 0.35f);
            for (int i = 0; i < Fires.Length; i++) Fire(s, Fires[i], t + i * 5f, fires);
            // Red and blue in turn, once a second each.
            float beat = Mathf.Repeat(t * 1.0f, 1f), red = Stage.Step(0f, 0.12f, beat) * Stage.Step(0.5f, 0.3f, beat), blue = Stage.Step(0.5f, 0.62f, beat) * Stage.Step(1f, 0.8f, beat);
            for (int k = 0; k < 2; k++)
            {
                float on = k == 0 ? red : blue; if (on < 0.02f) continue;
                var c = k == 0 ? new Color(1f, 0.08f, 0.05f) : new Color(0.12f, 0.25f, 1f);
                var at = PoliceAt + Quaternion.Euler(0, PoliceTurn, 0) * new Vector3(-0.3f, 1.86f, k == 0 ? -0.33f : 0.33f);
                s.Glow(at, 2.2f, UI.Alpha(c, 0.9f * on)); s.Lamps.Add(new Stage.Lamp { At = at + Vector3.up * 0.9f, Wide = 0f, Colour = c, Power = 17f * on, Reach = 17f });
            }
        }

        public static void Fire(Stage s, Vector3 at, float t, float power)
        {
            if (power <= 0f) return;
            var c = new Color(1f, 0.5f, 0.16f); float waver = 0.75f + 0.35f * Mathf.PerlinNoise(at.x * 3f, t * 6f);
            for (int i = 0; i < 3; i++) s.Cards.Add(new Stage.Card { Mode = 4, At = at + new Vector3((i - 1) * 0.16f, 1.52f - i % 2 * 0.1f, i == 1 ? 0.08f : -0.06f), Wide = 0.75f, High = i == 1 ? 1.35f : 1f, Seed = i * 0.37f, Colour = new Color(1f, 0.8f, 0.6f, 0.95f), Soft = 0.15f });
            s.Glow(at + Vector3.up * 1.4f, 3.2f, UI.Alpha(c, 0.4f * waver), 0.5f);
            for (int k = 0; k < 7; k++) // smoke going up, over and over
            {
                float age = Mathf.Repeat(t * 0.38f + k / 7f, 1f); int n = Mathf.FloorToInt(t * 0.38f + k / 7f) * 7 + k;
                s.Cards.Add(new Stage.Card { Mode = 2, At = at + new Vector3(Stage.Luck(n, 1, -0.2f, 0.2f) + age * 0.7f, 1.9f + age * 2.6f, Stage.Luck(n, 2, -0.2f, 0.2f) + age * 0.35f), Wide = 0.6f + age * 1.5f, High = 0.6f + age * 1.5f, Seed = Stage.Luck(n, 3), Colour = new Color(0.05f, 0.045f, 0.045f, 0.4f * Mathf.Sin(age * Mathf.PI)), Soft = 0.6f });
            }
            s.Lamps.Add(new Stage.Lamp { At = at + Vector3.up * 1.9f, Wide = 0f, Colour = c, Power = 20f * waver * power, Reach = 15f });
        }
    }
}
