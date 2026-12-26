using System;
using System.Collections.Generic;
using Gap.Sim;
using UnityEngine;

namespace Gap
{
    /// <summary>
    /// The land, worked out from the same number as the rules: the two rims, the cliffs round them, the rocks to build on, the river
    /// down below and the mesas far away. Only sums and lists here; GapLook makes meshes of them. What a corner carries is the same
    /// as in the models: see Art/Stopgap/bench.py.
    /// </summary>
    public sealed class GapLand
    {
        /// <summary>What GapSolid.shader calls the materials that are used here.</summary>
        public const float Sand = 11f, Rock = 14f, Water = 15f;

        /// <summary>One surface: a grid of corners, seen from the side from which `across` goes right and `down` goes down.</summary>
        public sealed class Patch
        {
            public string Name;
            public readonly List<Vector3> At = new List<Vector3>();
            /// <summary>Colour, and in w how much light gets there.</summary>
            public readonly List<Vector4> Look = new List<Vector4>();
            public readonly List<Vector2> Made = new List<Vector2>();
            public readonly List<int> Corners = new List<int>();
            public Vector3[] Normals;
            /// <summary>Whether its shadow can fall on anything that matters.</summary>
            public bool Shades = true;

            public int Add(Vector3 p, Vector3 color, float open, float kind, float shine)
            {
                At.Add(p); Look.Add(new Vector4(color.x, color.y, color.z, open)); Made.Add(new Vector2(kind, shine));
                return At.Count - 1;
            }

            /// <summary>Joins two rows of corners, `one` above or behind `two`.</summary>
            public void Join(int one, int two, int count, bool round)
            {
                for (int i = 0; i < count - (round ? 0 : 1); i++)
                {
                    int k = (i + 1) % count;
                    Face(one + i, one + k, two + k); Face(one + i, two + k, two + i);
                }
            }
            public void Face(int a, int b, int c) { Corners.Add(a); Corners.Add(b); Corners.Add(c); }

            public Patch Done()
            {
                Normals = new Vector3[At.Count];
                for (int i = 0; i < Corners.Count; i += 3)
                {
                    int a = Corners[i], b = Corners[i + 1], c = Corners[i + 2];
                    var n = Vector3.Cross(At[b] - At[a], At[c] - At[a]);
                    Normals[a] += n; Normals[b] += n; Normals[c] += n;
                }
                for (int i = 0; i < Normals.Length; i++) Normals[i] = Normals[i].sqrMagnitude < 1e-12f ? Vector3.up : Normals[i].normalized;
                return this;
            }
        }

        /// <summary>Something that only stands there: a model from Scenery.fbx.</summary>
        public struct Prop { public string Name; public Vector3 At; public float Yaw, Size; public Vector3 Tint; }

        public readonly List<Patch> Patches = new List<Patch>();
        public readonly List<Prop> Props = new List<Prop>();

        // The open ground is wider than where people can go: rocks and cactuses stand along that line.
        const float Side = 15f, Back = 20f, Ahead = 15.5f, Far = 150f, Lid = 1.2f, Deep = Canyon.Bottom;

        static readonly Vector3 sand = V(0.82f, 0.54f, 0.37f), red = V(0.80f, 0.42f, 0.27f), cap = V(0.88f, 0.60f, 0.42f), pale = V(0.90f, 0.62f, 0.45f), wet = V(0.16f, 0.36f, 0.34f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>How high the ground or a rock is under a spot. False over the canyon itself.</summary>
        public static bool Under(Canyon canyon, Vector3 p, out float y)
        {
            y = 0f;
            if (p.z <= 0f || p.z >= canyon.Width) return true;
            for (int i = 0; i < Canyon.Pillars; i++)
            {
                var rock = canyon.Of(p.x < 0f ? -1 : 1, i);
                if (p.z < rock.Near || p.z > rock.Far) continue;
                bool inside = true;
                for (int k = 0; k < rock.Rim.Length && inside; k++)
                {
                    Vector2 a = rock.Rim[k], b = rock.Rim[(k + 1) % rock.Rim.Length], c = new Vector2(rock.Top.x, rock.Top.z);
                    // On the same side of every edge as the middle is.
                    inside = ((b.x - a.x) * (p.z - a.y) - (b.y - a.y) * (p.x - a.x)) * ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) >= 0f;
                }
                if (!inside) continue;
                y = rock.Top.y;
                return true;
            }
            return false;
        }

        readonly Canyon canyon;
        readonly float salt;

        public GapLand(Canyon canyon)
        {
            this.canyon = canyon;
            salt = canyon.Seed % 977 * 1.37f;
            float w = canyon.Width;
            Ground("Near rim", -Back - 2f, 0f, true);
            Ground("Far rim", w, w + Ahead + 2f, false);
            Cliff("Near cliff", 0f, false);
            Cliff("Far cliff", w, true);
            Round("Near walls", 0f, -Back, false);
            Round("Far walls", w, w + Ahead, true);
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < Canyon.Pillars; i++) Pillar(canyon.Of(side, i), side * (i + 1));
            River();
            Mesas();
            Scatter();
        }

        // ---------------------------------------------------------------- noise

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2147483647u;
                h = (h ^ h >> 13) * 1274126177u;
                return ((h ^ h >> 16) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Smooth, from 0 to 1.</summary>
        public static float Noise(float x, float y, float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z);
            float u = x - i, v = y - j, w = z - k;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); w = w * w * (3f - 2f * w);
            float a = Mix(Mix(Hash(i, j, k), Hash(i + 1, j, k), u), Mix(Hash(i, j + 1, k), Hash(i + 1, j + 1, k), u), v);
            float b = Mix(Mix(Hash(i, j, k + 1), Hash(i + 1, j, k + 1), u), Mix(Hash(i, j + 1, k + 1), Hash(i + 1, j + 1, k + 1), u), v);
            return Mix(a, b, w);
        }
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static float Smooth(float from, float to, float v) { v = Mathf.Clamp01((v - from) / (to - from)); return v * v * (3f - 2f * v); }

        /// <summary>
        /// How far a cliff sticks out at some spot, about -1 to 1: hard layers and soft ones, which run on at the same height all
        /// through the canyon, and clefts from top to bottom.
        /// </summary>
        float Rugged(Vector3 p, float size)
        {
            float x = p.x / size + salt, z = p.z / size, y = p.y / size + Noise(p.x * 0.05f / size, 0.5f, p.z * 0.05f / size) * 2f;
            float layer = Noise(0.3f, y * 0.62f, 0.7f) * 0.6f + Noise(3.3f, y * 1.9f, 0.7f) * 0.4f;
            layer = Smooth(0.30f, 0.66f, layer);
            float cleft = Noise(x * 0.32f, y * 0.05f, z * 0.32f), crack = Mathf.Abs(Noise(x * 0.9f, y * 0.12f, z * 0.9f) - 0.5f) * 2f, bump = Noise(x * 1.5f, y * 1.1f, z * 1.5f);
            return (layer - 0.5f) * 0.8f + (cleft - 0.5f) * 1.5f - Mathf.Max(0f, 0.22f - crack) * 1.8f + (bump - 0.5f) * 0.5f;
        }

        // ---------------------------------------------------------------- walls

        /// <summary>
        /// A rock face along a path. path: x and z; the air is on its right-hand side. top, foot: how high it goes there. most: how
        /// far it sticks out at some spot. Rows lie closer together near the top.
        /// </summary>
        Patch Wall(string name, List<Vector2> path, bool round, int rows, Func<int, float> top, Func<int, float> foot, Func<int, float, float> most, Func<int, float, float> lean, float size, Func<Vector3, float, float> open, bool lid, Func<Vector3, Vector3> behind = null)
        {
            var p = new Patch { Name = name };
            int n = path.Count, from = lid ? -1 : 0;
            var mid = Vector2.zero;
            foreach (var q in path) mid += q / n;
            for (int r = from; r <= rows; r++)
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = path[round ? (i + n - 1) % n : Math.Max(0, i - 1)], b = path[round ? (i + 1) % n : Math.Min(n - 1, i + 1)], d = (b - a).normalized;
                    var air = V(d.y, 0f, -d.x);
                    float t = Mathf.Max(0, r) / (float)rows;
                    t = t * (0.45f + 0.55f * t);
                    float hi = top(i), lo = foot(i), y = Mix(hi, lo, t);
                    var spot = V(path[i].x, y, path[i].y);
                    float much = most(i, y), sticks = much > 0f ? Rugged(spot, size) : 0f;
                    var at = spot + air * (sticks * much + lean(i, y));
                    if (r < 0) // what lies behind the edge
                        at = round ? Vector3.Lerp(at, V(mid.x, y + size, mid.y), 0.7f) : behind(spot + air * -Mathf.Lerp(Lid, 9f, Smooth(Side + 2f, Side + 9f, Mathf.Abs(spot.x))) + V(0f, 0.5f * size, 0f));
                    p.Add(at, Vector3.Lerp(red, pale, Noise(spot.x * 0.13f + 9f, spot.y * 0.21f, spot.z * 0.13f)), Mathf.Clamp01(open(at, sticks)), Rock, 0.1f);
                }
            for (int r = 0; r < rows - from; r++) p.Join(r * n, (r + 1) * n, n, round);
            Patches.Add(p.Done());
            return p;
        }

        /// <summary>Which way the canyon goes on, out of sight.</summary>
        static float Bend(float x)
        {
            float t = Mathf.Max(0f, Mathf.Abs(x) - Side) / 100f;
            return (x > 0f ? 58f : -64f) * t * t * (1.6f - 0.6f * t);
        }

        /// <summary>Where the corners of anything along the whole canyon go: close together near the middle.</summary>
        static List<float> Along(float to)
        {
            var all = new List<float>();
            for (float x = -to; x < -Side - 0.01f;) { all.Add(x); x += Mathf.Max(0.6f, (-Side - x) * 0.09f); }
            for (float x = -Side; x <= Side + 0.01f; x += 0.5f) all.Add(x);
            int left = all.Count - 1;
            for (int i = left; i >= 0; i--) if (all[i] < -Side - 0.01f) all.Add(-all[i]);
            return all;
        }

        float High(float x, float z) => 4.6f + 2.6f * Noise(x * 0.11f + salt, 1.5f, z * 0.11f) + 7f * Smooth(16f, 70f, Mathf.Abs(x));

        /// <summary>From the edge down to the river. The edge itself is where the rules say it is.</summary>
        void Cliff(string name, float z, bool turned)
        {
            var path = new List<Vector2>();
            foreach (float x in Along(Far)) path.Add(new Vector2(x, z + Bend(x)));
            Wall(name, Right(path, turned ? -1f : 1f), false, 30, i => 0f, i => -Deep - 1f,
                (i, y) => Mathf.Lerp(Smooth(-0.1f, -3f, y), 1f, Smooth(Side, Side + 2f, Mathf.Abs(path[i].x))) * 1.7f,
                (i, y) => -0.35f * Smooth(-0.3f, -4f, y) + 3.4f * Smooth(-Deep + 12f, -Deep, y), 1f,
                (p, s) => 0.78f + 0.4f * s, false);
        }

        /// <summary>The path as it is if the air is on the side `way` of z, or else the other way round.</summary>
        static List<Vector2> Right(List<Vector2> path, float way)
        {
            var d = path[1] - path[0];
            if (-d.x * way < 0f) path.Reverse();
            return path;
        }

        /// <summary>The walls on three sides of a rim, and on along the canyon.</summary>
        void Round(string name, float edge, float back, bool far)
        {
            var path = new List<Vector2>();
            var all = Along(Far);
            foreach (float x in all) if (x < -Side - 0.01f) path.Add(new Vector2(x, edge + Bend(x)));
            int n = Mathf.RoundToInt(Mathf.Abs(back - edge) / 0.6f);
            for (int i = 0; i <= n; i++) path.Add(new Vector2(-Side, Mix(edge, back, i / (float)n)));
            for (float x = -Side + 0.6f; x < Side - 0.1f; x += 0.6f) path.Add(new Vector2(x, back));
            for (int i = n; i >= 0; i--) path.Add(new Vector2(Side, Mix(edge, back, i / (float)n)));
            foreach (float x in all) if (x > Side + 0.01f) path.Add(new Vector2(x, edge + Bend(x)));
            if (Vector3.Dot(V((path[1] - path[0]).y, 0f, -(path[1] - path[0]).x), V(0f, 0f, far ? -1f : 1f)) < 0f) path.Reverse();
            float Top(int i)
            {
                var q = path[i];
                float h = High(q.x, q.y);
                // Behind the outhouse it is low, so that the mesas can be seen.
                return far ? Mathf.Lerp(h, 2.3f + 1.3f * Noise(q.x * 0.3f + salt, 7f, 0f), Smooth(edge + 3f, back - 3f, q.y) * Smooth(Side + 0.5f, Side - 3f, Mathf.Abs(q.x) - 1.5f)) : h;
            }
            bool Out(int i) => Mathf.Abs(path[i].x) > Side + 0.01f;
            // Where the canyon meets the side wall there is a corner of rock: what lies behind the one mustn't fold over the other.
            Vector3 Behind(Vector3 q)
            {
                float x = Mathf.Abs(q.x);
                if (x < Side - 0.3f || x > Side + 2f) return q;
                return V(Mathf.Sign(q.x) * Mathf.Max(x, Side + Lid), q.y, far ? Mathf.Max(q.z, edge + Lid) : Mathf.Min(q.z, edge - Lid));
            }
            Wall(name, path, false, 12, Top, i => Out(i) ? 0f : -0.4f,
                (i, y) => Out(i) ? 1.7f * Mathf.Lerp(Smooth(0f, 1.5f, y), 1f, Smooth(Side, Side + 2f, Mathf.Abs(path[i].x))) : 1.35f,
                (i, y) => 0.5f * Smooth(1.6f, 0f, y) - 0.12f * y, 1f,
                (p, s) => (0.82f + 0.35f * s) * Mathf.Lerp(0.6f, 1f, Smooth(-0.2f, 1.4f, p.y)), true, Behind);
        }

        /// <summary>One of the rocks to build on.</summary>
        void Pillar(Canyon.Pillar rock, int salted)
        {
            var path = new List<Vector2>();
            int c = rock.Rim.Length, per = 6;
            for (int i = 0; i < c; i++)
                for (int k = 0; k < per; k++) path.Add(Vector2.Lerp(rock.Rim[i], rock.Rim[(i + 1) % c], k / (float)per));
            var mid = new Vector2(rock.Top.x, rock.Top.z);
            var first = path[1] - path[0];
            if (Vector2.Dot(new Vector2(first.y, -first.x), path[0] - mid) < 0f) path.Reverse();
            float top = rock.Top.y;
            Wall("Rock " + salted, path, true, 34, i => top, i => -Deep - 1f,
                (i, y) => Mathf.Lerp(0.05f, 0.75f, Smooth(top - 0.25f, top - 5f, y)),
                (i, y) => (path[i] - mid).magnitude * (0.12f * (top - y) / (top + Deep) + 0.9f * Smooth(-Deep + 14f, -Deep, y)) + 0.05f * Smooth(top, top - 0.05f, y) + 0.10f * Smooth(top - 0.2f, top - 3f, y), 0.55f,
                (p, s) => 0.85f + 0.3f * s, false);
            var lid = new Patch { Name = "Top " + salted };
            int m = path.Count, middle = lid.Add(V(mid.x, top, mid.y), cap, 1f, Rock, 0.08f);
            foreach (float r in new[] { 0.5f, 0.86f, 1f })
                for (int i = 0; i < m; i++)
                {
                    var q = Vector2.Lerp(mid, path[i], r) + (path[i] - mid).normalized * (r < 1f ? 0f : Mathf.Max(0f, Rugged(V(path[i].x, top, path[i].y), 0.55f) * 0.05f));
                    lid.Add(V(q.x, r < 1f ? top + 0.004f : top, q.y), Vector3.Lerp(cap, red, r < 1f ? 0.25f * Noise(q.x * 3f, 0f, q.y * 3f) : 0.35f), 1f, Rock, 0.08f);
                }
            for (int i = 0; i < m; i++) lid.Face(middle, middle + 1 + (i + 1) % m, middle + 1 + i);
            for (int r = 0; r < 2; r++) lid.Join(1 + r * m, 1 + (r + 1) * m, m, true);
            Patches.Add(lid.Done());
        }

        // ---------------------------------------------------------------- ground and river

        /// <summary>Flat where people walk; a little uneven along the walls.</summary>
        void Ground(string name, float from, float to, bool near)
        {
            var p = new Patch { Name = name, Shades = false };
            int nx = 72, nz = Mathf.RoundToInt((to - from) / 0.5f);
            for (int j = nz; j >= 0; j--)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mix(-Side - 2.5f, Side + 2.5f, i / (float)nx), z = Mix(from, to, j / (float)nz);
                    float inner = Mathf.Min(near ? z - from - 2f : to - 2f - z, Side - Mathf.Abs(x)); // how far from the walls
                    float off = near ? Mathf.Max(Mathf.Abs(x) - Canyon.Wide, -Canyon.Behind - z) : Mathf.Max(Mathf.Abs(x) - Canyon.Wide, z - canyon.Width - Canyon.Beyond);
                    float y = Smooth(0.6f, 4f, off) * (0.25f + 0.7f * Noise(x * 0.4f + salt, 2f, z * 0.4f));
                    float brink = near ? -z : z - canyon.Width;
                    if (brink < 0.02f) y = Mathf.Min(y, 0f);
                    p.Add(V(x, y * Smooth(0f, 2f, brink), z), Vector3.Lerp(sand, cap, Noise(x * 0.35f, 4f, z * 0.35f + salt) * 0.6f + 0.6f * Smooth(1.2f, 0f, brink)),
                        Mathf.Lerp(0.55f, 1f, Smooth(-0.5f, 2.2f, inner)), brink < 0.35f ? Rock : Sand, 0.05f);
                }
            for (int j = 0; j < nz; j++) p.Join(j * (nx + 1), (j + 1) * (nx + 1), nx + 1, false);
            Patches.Add(p.Done());
        }

        void River()
        {
            var xs = Along(Far);
            var floor = new Patch { Name = "Canyon floor", Shades = false };
            var water = new Patch { Name = "River", Shades = false };
            float w = canyon.Width;
            const int across = 14;
            for (int j = across; j >= 0; j--)
                foreach (float x in xs)
                {
                    float t = j / (float)across, z = Mix(-3f, w + 3f, t) + Bend(x), bank = Mathf.Abs(t - 0.5f) * 2f;
                    float y = -Deep + 3.2f * Smooth(0.35f, 1f, bank) - 1.4f * Smooth(0.45f, 0.1f, bank) + 0.9f * Noise(x * 0.3f + salt, 3f, z * 0.3f);
                    floor.Add(V(x, y, z), Vector3.Lerp(red, sand, 0.4f), 0.6f, Sand, 0.05f);
                }
            for (int j = 0; j < across; j++) floor.Join(j * xs.Count, (j + 1) * xs.Count, xs.Count, false);
            for (int j = 1; j >= 0; j--) foreach (float x in xs) water.Add(V(x, -Deep + 0.45f, w * (0.18f + 0.64f * j) + Bend(x)), wet, 0.8f, Water, 0.92f);
            water.Join(0, xs.Count, xs.Count, false);
            Patches.Add(floor.Done());
            Patches.Add(water.Done());
        }

        // ---------------------------------------------------------------- far away

        void Mesas()
        {
            var dice = new Dice(canyon.Seed * 17 + 5);
            // Which way, how far, how wide, how high.
            var all = new List<Vector4>();
            for (int i = 0; i < 6; i++) all.Add(new Vector4(-62f + i * 25f + dice.Range(-7f, 7f), dice.Range(170f, 300f), dice.Range(16f, 44f), dice.Range(30f, 62f)));
            for (int i = 0; i < 4; i++) all.Add(new Vector4(118f + i * 41f + dice.Range(-9f, 9f), dice.Range(200f, 300f), dice.Range(20f, 46f), dice.Range(34f, 60f)));
            int name = 0;
            foreach (var m in all)
            {
                var mid = Geo.Ahead(m.x) * m.y;
                var path = new List<Vector2>();
                const int n = 46;
                float turn = dice.Range(0f, 6.28f), oval = dice.Range(0.55f, 1f);
                for (int i = 0; i < n; i++)
                {
                    float a = -i * 2f * Mathf.PI / n, r = m.z * (0.8f + 0.45f * Noise(Mathf.Cos(a) * 1.3f + name * 7f, 2f, Mathf.Sin(a) * 1.3f));
                    float px = Mathf.Cos(a) * r, pz = Mathf.Sin(a) * r * oval;
                    path.Add(new Vector2(mid.x + px * Mathf.Cos(turn) - pz * Mathf.Sin(turn), mid.z + px * Mathf.Sin(turn) + pz * Mathf.Cos(turn)));
                }
                var first = path[1] - path[0];
                if (Vector2.Dot(new Vector2(first.y, -first.x), path[0] - new Vector2(mid.x, mid.z)) < 0f) path.Reverse();
                float high = m.w;
                Wall("Mesa " + ++name, path, true, 13, i => high, i => -6f, (i, y) => m.z * 0.16f, (i, y) => m.z * (0.9f * Smooth(high * 0.62f, -6f, y) + 0.05f), 5f, (p, s) => 0.85f + 0.3f * s, true).Shades = false;
            }
        }

        // ---------------------------------------------------------------- what stands about

        void Scatter()
        {
            var dice = new Dice(canyon.Seed * 13 + 3);
            void Put(string name, float x, float z, float yaw, float size, float sunk = 0f) =>
                Props.Add(new Prop { Name = name, At = V(x, -sunk, z), Yaw = yaw, Size = size, Tint = Vector3.one * dice.Range(0.88f, 1.05f) });
            float w = canyon.Width, wide = Canyon.Wide;
            // A line of rocks says how far one can go.
            void Row(float x0, float z0, float x1, float z1)
            {
                float long_ = new Vector2(x1 - x0, z1 - z0).magnitude;
                for (float s = 0.4f; s < long_; s += dice.Range(1.0f, 2.1f))
                {
                    float t = s / long_, x = Mix(x0, x1, t), z = Mix(z0, z1, t);
                    if (dice.Below(3) == 0) Put("Rocks", x, z, dice.Range(0f, 360f), dice.Range(0.55f, 0.95f), 0.05f);
                    else Put("Boulder", x, z, dice.Range(0f, 360f), dice.Range(0.7f, 1.5f), 0.12f);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Row(s * (wide + 0.75f), -0.9f, s * (wide + 0.75f), -Canyon.Behind);
                Row(s * (wide + 0.75f), w + 0.9f, s * (wide + 0.75f), w + Canyon.Beyond);
                Put("Boulder", s * (Side - 0.6f), -0.9f, dice.Range(0f, 360f), 2.6f, 0.3f);
                Put("Boulder", s * (Side - 0.6f), w + 0.9f, dice.Range(0f, 360f), 2.6f, 0.3f);
                Put("Cactus", s * dice.Range(12.6f, 13.4f), dice.Range(-5f, -3f), dice.Range(0f, 360f), dice.Range(0.85f, 1.15f));
                Put("Cactus", s * dice.Range(12.4f, 13.4f), w + dice.Range(2.5f, 5f), dice.Range(0f, 360f), dice.Range(0.9f, 1.25f));
                Put("Cactus", s * dice.Range(5f, 9f), w + dice.Range(12.4f, 13.4f), dice.Range(0f, 360f), dice.Range(0.9f, 1.3f));
                Put("Barrier", s * 12.4f, -1.5f, 180f + s * 14f, 1f);
            }
            float car = dice.Below(2) == 0 ? 1f : -1f;
            Row(-wide, -Canyon.Behind - 0.75f, wide, -Canyon.Behind - 0.75f);
            Row(-wide, w + Canyon.Beyond + 0.75f, wide, w + Canyon.Beyond + 0.75f);
            Put("Car", car * dice.Range(4.6f, 6.4f), -17.1f, 90f * car + dice.Range(-14f, 14f), 1f);
            Put("DeadTree", -car * dice.Range(6f, 9f), -16.6f, dice.Range(0f, 360f), 1.1f, 0.05f);
            Put("DeadTree", car * dice.Range(12.6f, 13.2f), w + dice.Range(7f, 9f), dice.Range(0f, 360f), 0.95f, 0.05f);
            Put("Signpost", -car * 1.75f, -14.6f, dice.Range(-10f, 10f), 1f);
        }
    }
}
