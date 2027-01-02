using System;
using System.Collections.Generic;
using UnityEngine;
using static Sunder.Sim.Carve;

namespace Sunder.Sim
{
    /// <summary>What is special about a stage.</summary>
    public enum Twist { None, Hole, Plates, Ribs, Star, Mirrors, Gate }

    /// <summary>
    /// One of the places in the void where they fight: what hangs there, and its colours. What can break comes first in Pieces, so that
    /// one bit each in Duel.Standing says whether it still does. In metres: x to the right, y up, z ahead, and the fight starts at Start.
    /// </summary>
    public sealed class Stage
    {
        public int Number;
        public string Name, Says;
        public Twist Twist;
        public Piece[] Pieces;
        public List<Hull> Dust;
        /// <summary>How many of the pieces can break, and the bits of all of them.</summary>
        public int Breaks;
        public int All => (1 << Breaks) - 1;

        /// <summary>The star or the gate: where, and how big. The black hole: only which way.</summary>
        public Vector3 At, Way;
        public float Radius;

        // ---- for the eye, as it picks them
        public Vector3 Deep, Cloud, Edge, Key, Shade, Hot, Mid, Low;
        /// <summary>Which way its light comes from, where there is no star; and the great thing in its sky: which way, how big, which one.</summary>
        public Vector3 Sun, Land;
        public float LandSize;
        public int Kind;

        /// <summary>Whether this piece is still there.</summary>
        public bool Stands(int standing, int piece) => piece >= Breaks || (standing & 1 << piece) != 0;

        /// <summary>The nearest stone within `extra` of a spot, or -1. way: out of it; gap: how far off it is, less than nought inside.</summary>
        public int Touch(int standing, Vector3 p, float extra, out Vector3 way, out float gap)
        {
            int at = -1;
            way = Vector3.up; gap = extra;
            for (int i = 0; i < Pieces.Length; i++)
            {
                var piece = Pieces[i];
                float r = piece.Reach + gap;
                if ((p - piece.Mid).sqrMagnitude > r * r || r < 0f || !Stands(standing, i)) continue;
                foreach (var h in piece.Hulls)
                {
                    float q = h.Reach + gap;
                    if (q < 0f || (p - h.Mid).sqrMagnitude > q * q || !h.Solid) continue;
                    float far = h.Away(p, out var n);
                    if (far >= gap) continue;
                    gap = far; way = n; at = i;
                }
            }
            return at;
        }

        public int Touch(int standing, Vector3 p, float extra) => Touch(standing, p, extra, out _, out _);

        /// <summary>How far along a line the first stone is, or `far` if there is none before that. way: out of it there. One that the line starts in doesn't count.</summary>
        public float Along(int standing, Vector3 from, Vector3 line, float far, float extra, out int hit, out Vector3 way)
        {
            hit = -1; way = -line;
            for (int i = 0; i < Pieces.Length; i++)
            {
                var piece = Pieces[i];
                if (!Stands(standing, i) || !Near(piece.Mid, piece.Reach + extra, from, line, far)) continue;
                foreach (var h in piece.Hulls) if (h.Solid && Near(h.Mid, h.Reach + extra, from, line, far) && h.Cut(from, line, extra, ref far, ref way)) hit = i;
            }
            return far;
        }

        public float Along(int standing, Vector3 from, Vector3 line, float far, float extra) => Along(standing, from, line, far, extra, out _, out _);

        /// <summary>Whether a piece is in the way of something that wide that goes straight up through a spot.</summary>
        public bool Pierced(int piece, Vector3 at, float wide)
        {
            foreach (var h in Pieces[piece].Hulls)
            {
                float x = h.Mid.x - at.x, z = h.Mid.z - at.z, r = h.Reach * 0.6f + wide;
                if (x * x + z * z < r * r) return true;
            }
            return false;
        }

        /// <summary>Whether a ball comes near a line.</summary>
        static bool Near(Vector3 mid, float r, Vector3 from, Vector3 line, float far)
        {
            Vector3 to = mid - from;
            float on = Mathf.Clamp(Vector3.Dot(to, line), 0f, far);
            return (to - line * on).sqrMagnitude <= r * r;
        }
    }

    /// <summary>All six of them. Which one a fight is in is told online by its number.</summary>
    public static class Stages
    {
        public const int Count = 6;
        /// <summary>The void with nothing in it.</summary>
        public const int Open = -1;
        /// <summary>The stages are laid out round the start; this is how high above the lowest spot that is.</summary>
        const float Up = 20f;

        /// <summary>Where the two of them start.</summary>
        public static Vector3 Start(int who) => new Vector3(-3.5f, Up + 5f, who == 0 ? 12f : -6f);

        static readonly Dictionary<int, Stage> made = new Dictionary<int, Stage>();

        public static Stage Of(int number)
        {
            if (number < Open || number >= Count) number = Open;
            lock (made)
            {
                if (made.TryGetValue(number, out var s)) return s;
                var c = new Carve(Mathf.Max(0, number) * 977 + 5, Up);
                s = number == 1 ? Moon(c) : number == 2 ? Eater(c) : number == 3 ? Star(c) : number == 4 ? Reef(c) : number == 5 ? Gate(c) : Horizon(number == Open ? null : c);
                s.Number = number;
                if (number == Open) { s.Name = s.Says = ""; s.Twist = Twist.None; }
                // What can break first, each with a ball round it.
                var all = new List<Piece>(number == Open ? new List<Piece>() : c.Pieces);
                all.RemoveAll(p => p.Hulls.Count == 0);
                var sorted = all.FindAll(p => p.Breaks);
                s.Breaks = sorted.Count;
                if (s.Breaks > Duel.Breakable) throw new InvalidOperationException("more than " + Duel.Breakable + " pieces can break in " + s.Name);
                sorted.AddRange(all.FindAll(p => !p.Breaks));
                foreach (var p in sorted)
                {
                    Vector3 low = Vector3.one * 1e9f, high = -low;
                    foreach (var h in p.Hulls) { low = Vector3.Min(low, h.Mid - Vector3.one * h.Reach); high = Vector3.Max(high, h.Mid + Vector3.one * h.Reach); }
                    p.Mid = (low + high) * 0.5f;
                    foreach (var h in p.Hulls) p.Reach = Mathf.Max(p.Reach, (h.Mid - p.Mid).magnitude + h.Reach);
                }
                s.Pieces = sorted.ToArray();
                s.Dust = number == Open ? new List<Hull>() : c.Dust;
                return made[number] = s;
            }
        }

        static Vector3 Hex(string h) { int v = Convert.ToInt32(h, 16); return V((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }
        /// <summary>So many degrees round to the right from straight ahead, and so many up.</summary>
        static Vector3 Way(float yaw, float up) { float a = yaw * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad; return V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)); }

        static Stage S(string name, string says, Twist twist, int kind, Vector3 land, float size, Vector3 sun, string deep, string cloud, string edge, string key, string shade, string hot, string mid, string low) => new Stage
        {
            Name = name, Says = says, Twist = twist, Kind = kind, Land = land, LandSize = size, Sun = sun,
            Deep = Hex(deep), Cloud = Hex(cloud), Edge = Hex(edge), Key = Hex(key), Shade = Hex(shade), Hot = Hex(hot), Mid = Hex(mid), Low = Hex(low),
        };

        // ---- shards that circle a black hole

        static Stage Horizon(Carve c)
        {
            var hole = Way(196f, 14f);
            var s = S("Event Horizon", "Whoever is sent towards the hole is dragged further", Twist.Hole, 1, hole, 0.23f, Way(205f, 24f), "0b0814", "2b1836", "5d3040", "ffdcae", "a088c8", "fff2d2", "ffab3f", "8c3416");
            s.Way = hole;
            if (c == null) return s;
            Vector3 stone = Hex("6a5a72"), pale = Hex("8f7a86");
            c.Begin("Floor"); c.Rock(V(-3f, -7.5f, 2f), V(17f, 7f, 13f), stone, true, pale);
            for (int k = 0; k < 15; k++)
            {
                float a = k * 0.74f + 0.5f, d = 19f + k * 3.3f;
                var at = V(Mathf.Cos(a) * d, Mathf.Sin(k * 1.9f) * 9f + 3f, Mathf.Sin(a) * d);
                if (Mathf.Sqrt((at.x + 3f) * (at.x + 3f) + (at.z - 7f) * (at.z - 7f)) <= 15f) continue;
                var t = Unit(V(-Mathf.Sin(a), 0f, Mathf.Cos(a)) + hole * 0.9f + Vector3.up * 0.5f);
                float l = c.Span(12f, 21f), wide = c.Span(2.6f, 4.2f);
                c.Begin("Shard", true); c.Shard(at - t * (l * 0.4f), at + t * (l * 0.6f), wide, k % 3 != 0 ? stone : pale);
            }
            foreach (var (x, y, z, r) in new[] { (26f, -9f, -18f, 10f), (-34f, -4f, -24f, 11f), (-30f, 9f, 27f, 7f), (36f, 4f, 22f, 9f), (6f, -12f, 42f, 11f), (-8f, 16f, -52f, 8f), (-44f, -10f, 34f, 9f), (42f, 10f, 46f, 8f), (-14f, 6f, 62f, 9f), (60f, -6f, -8f, 8f) })
            { c.Begin("Ledge"); c.Rock(V(x, y, z), V(r, r * 0.5f, r * 0.8f), stone, true, pale); }
            // What has been torn off lies in the disc round it.
            Vector3 mid = hole * 230f, side = Unit(Vector3.Cross(Vector3.up, hole)) * 0.955f + Vector3.up * -0.296f, deep = Unit(hole + Vector3.up * 0.02f);
            c.Crumbs(230, stone, () =>
            {
                float a = c.Luck() * Turn, d = 75f + 135f * c.Luck();
                var p = mid + side * (Mathf.Cos(a) * d * 1.15f) + deep * (Mathf.Sin(a) * d * 0.8f);
                return (p + Vector3.up * ((c.Luck() - 0.5f) * 9f), 1.5f + c.Luck() * 2f);
            }, 0.15f, 0.9f);
            return s;
        }

        // ---- broad plates of crust

        static Stage Moon(Carve c)
        {
            var s = S("Shattered Moon", "Hide behind the plates, or send somebody through one", Twist.Plates, 2, Way(200f, 15f), 0.28f, Way(95f, 34f), "070a18", "172444", "33506f", "e9f2ff", "6f86b8", "e6fff0", "3df0a4", "0c6e62");
            Vector3 stone = Hex("767f92"), pale = Hex("a3adbc");
            foreach (var (x, y, z, r, lx, lz) in new[]
            {
                (-3f, -7f, 3f, 17f, 0f, 0f), (22f, -2f, -16f, 14f, 0.18f, 0.1f), (-29f, 3f, -14f, 15f, -0.22f, 0.12f), (4f, 13f, -34f, 13f, 0.05f, 0.3f), (34f, 11f, 18f, 12f, 0.3f, -0.1f), (-28f, -6f, 30f, 13f, -0.1f, -0.2f), (-46f, 15f, 8f, 11f, -0.35f, 0f),
                (14f, -11f, 38f, 14f, 0.1f, -0.1f), (47f, -6f, -28f, 13f, 0.2f, 0.2f), (-18f, -13f, -46f, 15f, 0f, 0.15f), (16f, 21f, 6f, 8f, 0.1f, 0.25f), (-14f, 8f, 58f, 13f, 0.1f, 0.2f), (46f, 2f, 48f, 12f, -0.2f, 0.1f), (-56f, -4f, 32f, 10f, 0.2f, -0.2f),
            })
            { c.Begin("Plate", true); c.Rock(V(x, y, z), V(r, r * 0.34f, r * 0.82f), stone, true, pale, 0.1f, V(lx, 1f, lz), 18, 0.5f); }
            foreach (var (x, y, z, h) in new[] { (17f, 4f, -11f, 15f), (-24f, 9f, -19f, 17f), (27f, 4f, -24f, 11f), (-33f, -1f, 26f, 14f), (39f, -1f, -33f, 18f), (8f, -5f, 43f, 13f), (50f, 6f, 44f, 12f), (-20f, 12f, 62f, 11f), (-12f, -8f, -41f, 13f) })
            {
                c.Begin("Spire", true);
                float tx = x + c.Span(-3f, 3f), tz = z + c.Span(-3f, 3f);
                c.Shard(V(x, y - 5f, z), V(tx, y + h, tz), c.Span(2.4f, 3.6f), stone, 0.5f);
            }
            c.Crumbs(170, stone, c.Around(30f, 150f, -40f, 50f), 0.2f, 1.5f);
            return s;
        }

        // ---- inside the ribs of something that ate suns

        static Stage Eater(Carve c)
        {
            var s = S("Star-Eater", "Every rib can be snapped", Twist.Ribs, 0, Way(180f, 10f), 0.2f, Way(70f, 46f), "04100f", "0e2b2c", "2a5a50", "fff3d4", "6d9a90", "fff0c0", "ff8a22", "8c2c10");
            Vector3 bone = Hex("b9ab8c"), old = Hex("8a8068"), dark = Hex("171412");
            var spine = new Vector3[30];
            for (int i = 0; i < 30; i++) { float u = i / 29f; spine[i] = V(Mathf.Sin(u * 2.6f) * 11f - 5f, 25f + Mathf.Sin(u * 3.1f) * 5f - Mathf.Max(0f, u - 0.82f) * 60f, 72f - u * 150f); }
            c.Begin("Spine");
            for (int i = 0; i < 29; i++)
            {
                Vector3 p = spine[i], q = spine[i + 1], m = (p + q) * 0.5f;
                Frame(q - p, out var ax, out var ay, out var az);
                c.Block(m, V(2.1f, 1.9f, 2.1f), new[] { ax, ay, az }, i % 2 == 1 ? bone : old, 0.35f);
                c.Shard(m + Vector3.up, m + V(0f, 7.5f + Mathf.Sin(i * 1.7f), 1.5f), 1.2f, bone);
            }
            float[] ends = { 1f, 0.55f, 1f, 1f, 0.42f, 1f, 0.7f, 1f, 1f }; // some of them are broken off
            for (int k = 0; k < 8; k++)
                for (int side = -1; side <= 1; side += 2)
                {
                    const int n = 15;
                    var at = spine[2 + k * 3];
                    float big = Mathf.Sin(0.35f + k * 0.31f) * 0.35f + 0.78f, end = ends[(k * 2 + (side > 0 ? 3 : 0)) % 9];
                    var line = new List<Vector3>();
                    for (int i = 0; i <= n; i++) { float u = i / (float)n * end, a = u * 2.75f; line.Add(V(at.x + side * (1.5f + Mathf.Sin(a) * 29f * big), at.y - 1f - (1f - Mathf.Cos(a)) * 21f * big, at.z + Mathf.Sin(u * 3f) * 4f)); }
                    c.Begin("Rib", true);
                    c.Tube(line, i => 2.35f * (1f - i / (float)n * end * 0.68f) * (i == n && end < 1f ? 0.55f : 1f), 6, k % 3 != 0 ? bone : old, 1.25f, 0.8f);
                }
            // The skull, turned round to look at whoever is fighting.
            c.Begin("Skull");
            Vector3 At(float x, float y, float z) => V(x * 1.25f - 6f, y * 1.25f + 8f, z * 1.25f - 96f);
            c.Rock(At(0f, 9f, -8f), V(21f, 16f, 20f), bone, flats: 30); c.Rock(At(0f, 14.5f, 3f), V(16f, 6f, 10f), bone, flats: 18); // the brow
            c.Block(At(0f, -1f, 13f), V(6.4f, 7.5f, 12f), new[] { Vector3.right, Unit(V(0f, 1f, 0.28f)), Unit(V(0f, -0.28f, 1f)) }, bone, 0.30f); c.Rock(At(0f, -5f, 23f), V(7.5f, 5f, 6f), bone); // the snout
            for (int side = -1; side <= 1; side += 2)
            {
                c.Rock(At(side * 10.2f, 4.5f, 8.5f), V(6.6f, 5.6f, 3.6f), dark, flats: 14); c.Rock(At(side * 15.5f, -2.5f, 3f), V(5f, 4f, 9f), old, flats: 12); c.Rock(At(side * 2.9f, 0f, 26.2f), V(1.9f, 3f, 1.6f), dark, flats: 9); // sockets, cheeks, nose
                c.Shard(At(side * 2f, 11.5f, 13f), At(side * 25f, 18f, 1f), 3.4f, old);
                var horn = new List<Vector3>();
                for (int i = 0; i <= 11; i++) { float u = i / 11f; horn.Add(At(side * (15f + 21f * Mathf.Sin(u * 2.1f)), 15f + 27f * u * u, -8f - 9f * u + 24f * u * u)); }
                c.Tube(horn, i => 5.6f * (1f - i / 11f) + 0.2f, 6, old, rings: true);
                for (int i = 0; i < 6; i++)
                {
                    float x = side * (i < 4 ? 7.6f - i * 0.25f : 5.6f - (i - 4) * 3f), z = 6f + i * 4f - Mathf.Max(0, i - 4) * 1.5f;
                    c.Shard(At(x, -5.5f, z), At(x * 1.02f, -13.5f - 3.5f * (i % 2), z + 1f), 1.9f, bone); c.Shard(At(x * 1.05f, -19f, z - 1f), At(x * 1.02f, -13f - 2f * (i % 2), z + 0.5f), 1.5f, bone);
                }
                c.Rock(At(side * 12f, -11f, -3f), V(4.5f, 11f, 7f), old, flats: 12);
            }
            c.Rock(At(0f, -21f, 11f), V(11.5f, 4.5f, 20f), old, flats: 18);
            foreach (var (x, y, z, r) in new[] { (-4f, -11f, 4f, 15f), (20f, -14f, -22f, 11f), (-24f, -13f, -30f, 12f), (-26f, -15f, 34f, 11f), (26f, -12f, 34f, 12f), (0f, -14f, 62f, 11f), (50f, -4f, 6f, 9f), (-52f, -2f, -4f, 9f) })
            { c.Begin("Plate"); c.Rock(V(x, y, z), V(r, r * 0.5f, r * 0.8f), old, true, bone); }
            c.Crumbs(130, old, c.Around(40f, 150f, -45f, 40f), 0.2f, 1.2f);
            return s;
        }

        /// <summary>Where the light in each of the Star-Eater's sockets is.</summary>
        public static Vector3 Socket(int side) => V(side == 0 ? -18.7f : 6.7f, 13.4f + Up, -80.5f);

        // ---- a small sun on a leash

        static Stage Star(Carve c)
        {
            const float R = 9.5f;
            var at = V(-9f, 4f, -31f);
            var s = S("Chained Star", "Its light fills your ki. Its heat burns", Twist.Star, 0, Way(180f, 10f), 0.2f, Vector3.up, "12060c", "3a1018", "7c2f22", "ffdf9c", "b87a94", "fffbe0", "ffb726", "d2400f");
            s.At = at + Vector3.up * Up; s.Radius = R;
            Vector3 stone = Hex("5d4a5c"), iron = Hex("4b4454"), pale = Hex("846a72");
            var isles = new[] { (-3f, -8f, 5f, 15f), (30f, -5f, -8f, 10f), (-42f, 1f, -6f, 11f), (26f, 13f, -46f, 9f), (-38f, -11f, -50f, 11f), (-14f, 22f, -62f, 8f), (34f, 8f, 26f, 9f), (-30f, 10f, 30f, 9f), (4f, -14f, -66f, 12f), (-46f, -12f, 38f, 11f), (8f, -10f, 54f, 13f), (50f, -4f, 38f, 8f), (-14f, 14f, 64f, 7f) };
            for (int i = 0; i < isles.Length; i++)
            {
                var (x, y, z, r) = isles[i];
                c.Begin("Isle"); c.Rock(V(x, y, z), V(r, r * 0.75f, r * 0.85f), stone, true, pale);
                if (i > 0 && i < 9) { c.Begin("Spire", true); c.Shard(V(x + r * 0.3f, y, z - r * 0.2f), V(x + r * 0.35f, y + r * 1.1f, z - r * 0.2f), r * 0.22f, stone); }
            }
            foreach (int i in new[] { 1, 2, 3, 4, 5, 8 })
            {
                var (x, y, z, r) = isles[i];
                Vector3 to = V(x, y + r * 0.15f, z), d = Unit(to - at);
                c.Begin("Chain", true); c.Chain(at + d * (R * 1.1f), to - d * (r * 0.55f), 2.3f, iron, 2.5f);
            }
            c.Begin("Star"); c.Ball(at, R);
            foreach (var (tip, turn, a0, a1) in new[] { (0.5f, 0.2f, 0.3f, 5.2f), (-0.9f, 1.2f, 1.2f, 5.9f) })
            {
                Vector3 x = Unit(V(Mathf.Cos(turn), tip, Mathf.Sin(turn))), y = Unit(Vector3.Cross(x, V(Mathf.Sin(turn), 0.2f, -Mathf.Cos(turn))));
                var p = new List<Vector3>();
                for (int i = 0; i <= 34; i++) { float a = a0 + (a1 - a0) * i / 34f; p.Add(at + x * (Mathf.Cos(a) * R * 1.42f) + y * (Mathf.Sin(a) * R * 1.42f)); }
                c.Begin("Ring"); c.Tube(p, i => 1.25f, 4, iron, 1.5f, 0.8f);
            }
            c.Crumbs(170, stone, c.Around(34f, 140f, -40f, 45f), 0.2f, 1.2f);
            return s;
        }

        // ---- giant crystals

        static Stage Reef(Carve c)
        {
            var s = S("Prism Reef", "Beams and ki blasts bounce off the crystals", Twist.Mirrors, 5, Way(206f, 19f), 0.22f, Way(105f, 36f), "08081e", "1e1650", "4a3596", "f0e6ff", "7a72c8", "fff0ff", "c65cff", "3a1a9a");
            Vector3[] tint = { Hex("c9b8ff"), Hex("ffb8ee"), Hex("b8ccff") };
            foreach (var (x, y, z, k) in new[] { (20f, -10f, -14f, 1.25f), (-27f, -9f, -12f, 1.35f), (3f, -13f, -42f, 1.7f), (38f, -6f, 14f, 1.2f), (-34f, -8f, 28f, 1.25f), (10f, -12f, 40f, 1.35f), (-52f, 4f, -26f, 1.1f), (46f, 2f, -38f, 1.45f), (-16f, -14f, -66f, 1.5f), (-16f, -4f, 64f, 1.2f), (44f, -2f, 44f, 1.15f) })
            {
                c.Begin("Cluster", true);
                var own = tint[Mathf.Min(2, (int)(c.Luck() * 3f))];
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f + c.Luck(), d = i > 0 ? c.Span(0.35f, 0.95f) : 0.12f, l = (i > 0 ? c.Span(7f, 17f) : 23f) * k, wide = l * c.Span(0.085f, 0.125f) + 0.4f;
                    c.Crystal(V(x + Mathf.Cos(a) * d * 2f, y, z + Mathf.Sin(a) * d * 2f), V(Mathf.Cos(a) * d, 1f, Mathf.Sin(a) * d), l, wide, i % 4 == 3 ? tint[(i >> 2) % 3] : own);
                }
                for (int i = 0; i < 4; i++) { float a = i * 1.6f + c.Luck(), l = c.Span(5f, 11f) * k; c.Crystal(V(x, y + 1f, z), V(Mathf.Cos(a) * 0.6f, -1f, Mathf.Sin(a) * 0.6f), l, l * 0.13f + 0.4f, own); }
            }
            c.Begin("Floor");
            foreach (var (dx, dz, t, k) in new[] { (-10f, 0f, 0.12f, 1f), (-7f, 4.6f, -0.05f, 0.85f), (-8f, -4.6f, 0.05f, 0.9f) }) c.Crystal(V(-4f + dx, -4f - Mathf.Abs(dz) * 0.12f, 2f + dz), V(1f, t * 0.3f, t), 24f * k, 2.9f, tint[0]);
            foreach (var (x, y, z, d, l) in new[] { (24f, 15f, -30f, V(1f, 0.3f, 0.4f), 16f), (-22f, 17f, -30f, V(0.4f, 0.2f, -1f), 18f), (-14f, 20f, 26f, V(1f, -0.2f, 0.3f), 14f), (30f, 18f, 32f, V(-0.3f, 0.4f, 1f), 15f), (-46f, 20f, 6f, V(0.5f, 0.6f, 1f), 13f) })
            {
                var q = Unit(d);
                c.Begin("Drifter", true); c.Crystal(V(x, y, z) - q, q, l * 0.55f, l * 0.13f, tint[1]); c.Crystal(V(x, y, z) + q, -q, l * 0.55f, l * 0.13f, tint[1]);
            }
            c.Splinters(120, tint, c.Around(30f, 130f, -36f, 44f));
            return s;
        }

        // ---- a broken ring as tall as a tower

        static Stage Gate(Carve c)
        {
            const float R = 25f;
            var at = V(-7f, 11f, -46f);
            var s = S("World Gate", "Fly in, and you come out behind your rival", Twist.Gate, 0, Way(180f, 10f), 0.2f, Way(110f, 36f), "0a0c16", "232a42", "50587c", "ffe2ea", "7c88b4", "fff0f2", "ff6f9e", "7a1f5a");
            s.At = at + Vector3.up * Up; s.Radius = 23.4f;
            Vector3 stone = Hex("6c7186"), pale = Hex("9aa0b4"), Z = Vector3.forward;
            for (int i = 0; i < 16; i++) // three of its stones have drifted off
            {
                float a = (i + 0.5f) / 16f * Turn, off = i == 2 ? 9f : i == 3 ? 5f : i == 11 ? 3f : 0f, tip = 0.05f * off;
                Vector3 o = V(Mathf.Cos(a), Mathf.Sin(a), 0f), t = V(-Mathf.Sin(a), Mathf.Cos(a), 0f), o2 = Unit(o + t * tip), t2 = Unit(t - o * tip), p = at + o * (R + 2.6f + off) + Z * (off * 0.5f);
                Vector3[] axes = { o2, t2, Z };
                c.Begin("Gate stone");
                c.Block(p, V(3.1f, 5.25f, 3f), axes, i % 2 == 1 ? stone : pale, 0.09f); c.Block(p - o2 * 2.9f, V(0.9f, 4.3f, 3.5f), axes, stone);
                if (i % 4 == 0) c.Block(p + o2 * 3.9f, V(2f, 2.2f, 2.2f), axes, pale, 0.2f);
                c.Block(p + Z * 3f, V(0.55f, 2.3f, 0.22f), axes, stone, 0.02f, 1f); // the sign on it, still lit
            }
            foreach (var (x, y, z, r) in new[] { (-3f, -7f, 4f, 13f), (-5f, -8.6f, -13f, 7.5f), (-7f, -10f, -27f, 6.5f) }) { c.Begin("Steps"); c.Rock(V(x, y, z), V(r, r * 0.45f, r * 0.8f), stone, true, pale); }
            foreach (var (x, y, z, h, l) in new[] { (17f, -9f, -9f, 26f, 0.05f), (-25f, -9f, -9f, 26f, -0.06f), (21f, -10f, -31f, 30f, 0.1f), (-35f, -10f, -30f, 21f, -0.16f), (20f, -9f, 22f, 22f, 0.12f), (-27f, -9f, 25f, 25f, -0.1f) }) // pairs of pillars on the way to it
            {
                Vector3 foot = V(x, y, z), up = Unit(V(l, 1f, l * 0.4f)), ax = Unit(Vector3.Cross(up, Z)), az = Vector3.Cross(ax, up);
                Vector3[] axes = { ax, up, az };
                c.Begin("Pillar", true);
                c.Block(foot + up * (h * 0.45f), V(2f, h * 0.45f, 2f), axes, stone, 0.18f); c.Block(foot + up * (h * 0.93f), V(2.7f, 1.5f, 2.7f), axes, pale, 0.25f); c.Block(foot + up * 0.8f, V(2.9f, 1.6f, 2.9f), axes, pale, 0.2f);
                c.Block(foot + up * (h * 0.6f) + az * (2f * Mathf.Sign(az.z)), V(0.3f, h * 0.16f, 0.12f), axes, stone, 0.02f, 1f);
                c.Begin("Foot"); c.Rock(V(x, y - 3f, z), V(7f, 5f, 6.5f), stone, true, pale);
            }
            foreach (var (x, y, z, r) in new[] { (43f, 8f, -6f, 10f), (-50f, 6f, 4f, 11f), (8f, -13f, 44f, 12f), (44f, -8f, 36f, 9f), (-46f, -6f, 46f, 10f), (-4f, 4f, 66f, 8f), (60f, 0f, 22f, 7f) }) { c.Begin("Isle"); c.Rock(V(x, y, z), V(r, r * 0.5f, r * 0.8f), stone, true, pale); }
            c.Crumbs(150, stone, c.Around(34f, 140f, -40f, 45f), 0.2f, 1.2f);
            return s;
        }
    }
}
