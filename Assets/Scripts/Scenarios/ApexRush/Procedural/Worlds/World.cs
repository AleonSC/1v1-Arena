using System;
using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Everything that stands around a circuit, sorted into blocks so that what is off-screen can be left out.</summary>
    public abstract partial class World
    {
        protected readonly Track track;
        protected readonly System.Random random = new System.Random(11);
        readonly Dictionary<(int, int, Surface), MeshData> chunks = new Dictionary<(int, int, Surface), MeshData>();
        public readonly List<Piece> Pieces = new List<Piece>();
        /// <summary>Lamps that light up what is around them: where, how far they reach, their colour.</summary>
        public readonly List<(Vector3 at, float reach, Color color)> Lamps = new List<(Vector3, float, Color)>();
        protected void Shine(Vector3 at, float reach, Color c, float power) => Lamps.Add((at, reach, c * power));
        protected const float W = Track.HalfWidth, L = Fork.HalfWidth;

        public readonly Theme Theme;

        protected World(Track track)
        {
            this.track = track;
            Theme = Theme.Of(track);
        }

        /// <summary>What there is around a circuit.</summary>
        public static World Of(Track track)
        {
            switch (track.Which)
            {
                case Layout.Harbour: return new Harbour(track);
                case Layout.Pass: return new Pass(track);
                case Layout.Mesa: return new Mesa(track);
                case Layout.Orbit: return new Orbit(track);
                default: return new City(track);
            }
        }

        /// <summary>The height of the ground under a place, for what holds the road up.</summary>
        public virtual float Foot(Vector3 p) => 0;
        /// <summary>Whether a pillar can stand here.</summary>
        public virtual bool Pillar(Vector3 p) => true;
        /// <summary>Whether the third side lane runs between houses.</summary>
        public virtual bool Streets => false;
        protected abstract void Fill();
        protected virtual bool Blocks(Vector3 a, Vector3 b, Vector3 c) => false;


        public List<Piece> Build()
        {
            Fill();
            foreach (var c in chunks)
            {
                // Nothing may stand in the tunnel.
                MeshData m = c.Value;
                if (c.Key.Item3 != Surface.Solid) continue;
                var keep = new List<int>();
                for (int i = 0; i < m.Triangles.Count; i += 3)
                    if (!Blocks(m.Vertices[m.Triangles[i]], m.Vertices[m.Triangles[i + 1]], m.Vertices[m.Triangles[i + 2]])) for (int k = 0; k < 3; k++) keep.Add(m.Triangles[i + k]);
                m.Triangles.Clear();
                m.Triangles.AddRange(keep);
            }
            foreach (var c in chunks) if (!c.Value.Empty) Pieces.Add(new Piece { name = "Scenery", surface = c.Key.Item3, mesh = c.Value });
            return Pieces;
        }

        protected float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        protected static Color C(float r, float g, float b) => new Color(r, g, b);
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        MeshData At(Vector3 p, Surface surface)
        {
            const float size = 260f;
            var key = (Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size), surface);
            if (!chunks.TryGetValue(key, out var mesh)) chunks[key] = mesh = new MeshData();
            return mesh;
        }

        protected MeshData Solid(Vector3 p) => At(p, Surface.Solid).Away();
        protected MeshData Flares(Vector3 p) => At(p, Surface.Flare);
        protected MeshData Beams(Vector3 p) => At(p, Surface.Beam);
        protected MeshData Stone(Vector3 p) => At(p, Surface.Land);

        protected void Lay(Ground ground, float margin, float fine = 4f, float coarse = 24f, float drop = -9999f)
        {
            foreach (var mesh in ground.Build(margin, fine, coarse, drop)) Pieces.Add(new Piece { name = "Land", surface = Surface.Land, mesh = mesh });
        }

        /// <summary>A lamp with a glare in front of it.</summary>
        protected void Beacon(Vector3 p, float size, Color c, float glare = 2f, float alpha = 0.7f, float glow = 9f)
        {
            Solid(p).Light(c, glow);
            Solid(p).Box(p, V(size, 0, 0), V(0, size, 0), V(0, 0, size));
            Flares(p).Flare(p, glare, new Color(c.r, c.g, c.b, alpha));
        }

        /// <summary>A lattice between two points: four rails and zigzags.</summary>
        protected void Lattice(MeshData mesh, Vector3 a, Vector3 b, float half, float bar, int bays)
        {
            Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized * half, y = Vector3.Cross(x, way).normalized * half;
            var corners = new[] { x + y, x - y, -x - y, -x + y };
            for (int k = 0; k < 4; k++)
            {
                mesh.Bar(a + corners[k], b + corners[k], bar, 4);
                for (int i = 0; i < bays; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (float)i / bays), q = Vector3.Lerp(a, b, (i + 1f) / bays);
                    mesh.Bar(p + corners[(k + i) % 4], q + corners[(k + i + 1) % 4], bar * 0.55f, 4);
                }
            }
        }

        /// <summary>A house with a pitched roof. `x` is half its width, `z` half its length.</summary>
        protected void House(Vector3 foot, Vector3 x, Vector3 z, float height, float pitch, Color wall, Color roof, Stuff cover, float lit, float seed, Color? neon = null)
        {
            MeshData mesh = Solid(foot);
            Vector3 up = Vector3.up * height, ridge = Vector3.up * (height + pitch);
            mesh.Use(Stuff.Windows, wall, 0.7f, 0, lit, seed);
            foreach (int k in new[] { -1, 1 })
            {
                mesh.Quad(foot + x * k - z * k - Vector3.up * 6, foot + x * k - z * k + up, foot + x * k + z * k + up, foot + x * k + z * k - Vector3.up * 6, z.magnitude * 2, height + 6);
                mesh.Quad(foot + z * k + x * k - Vector3.up * 6, foot + z * k + x * k + up, foot + z * k - x * k + up, foot + z * k - x * k - Vector3.up * 6, x.magnitude * 2, height + 6);
            }
            mesh.Use(Stuff.Plain, wall * 0.8f, 0.7f);
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 a = foot + z * k + x * k + up, b = foot + z * k + ridge, c = foot + z * k - x * k + up, n = z.normalized * k;
                int v = mesh.Vertex(a, n);
                mesh.Vertex(b, n, 0, 1);
                mesh.Vertex(c, n, 1, 1);
                mesh.Triangle(v, v + 1, v + 2);
            }
            mesh.Use(cover, roof, 0.6f);
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 eave = foot + x * (k * 1.22f) + up * (1 - 0.22f * pitch / height), z2 = z * 1.14f, top = foot + ridge + Vector3.up * 0.25f;
                Vector3 slope = (top - eave) * 0.5f, thick = Vector3.Cross(slope, z2).normalized * 0.28f;
                mesh.Box((top + eave) * 0.5f + Vector3.up * 0.1f, slope, thick, z2);
                if (neon is Color c) { Vector3 o = Vector3.up * 0.12f + x.normalized * (k * 0.2f); foreach (int e in new[] { -1, 1 }) Tube(eave + z2 * (e * 1.02f) + o, top + z2 * (e * 1.02f) + o, c, 0.10f); Tube(eave - z2 * 1.02f + o, eave + z2 * 1.02f + o, c, 0.10f); mesh.Use(cover, roof, 0.6f); }
            }
        }

        /// <summary>A lump of rock.</summary>
        protected void Boulder(Vector3 p, float size, float squash, int seed)
        {
            MeshData mesh = Stone(p);
            const int rows = 6, across = 9;
            int first = mesh.Vertices.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= across; i++)
                {
                    float a = i % across * Mathf.PI * 2 / across, b = Mathf.PI * (0.06f + 0.94f * j / rows), r = size * (0.68f + 0.6f * Relief.Hash(i % across, j == 0 || j == rows ? 0 : j, seed));
                    Vector3 n = V(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    mesh.Raw(p + V(n.x * r, n.y * r * squash, n.z * r), n, new Color32(255, 255, 255, 255), default, new Vector4(99, 1, 0, 0));
                    if (i > 0 && j > 0) { int k = first + j * (across + 1) + i, u = k - across - 1; mesh.Quad(u - 1, u, k, k - 1); }
                }
        }

        /// <summary>A face of rock along one side of a road: `foot` metres from its edge, rising `high`, and falling away behind over `deep`.</summary>
        protected void Cliff(int lane, float from, float to, int side, float foot, Func<float, float> high, float deep, float rough, int seed, float below = 4f)
        {
            const int up = 11, back = 4;
            int n = Mathf.CeilToInt((to - from) / 3.2f), before = -1;
            float half = lane == 0 ? W : L;
            MeshData mesh = null;
            for (int i = 0; i <= n; i++)
            {
                float s = Mathf.Lerp(from, to, (float)i / n);
                Frame f = track.At(lane, s);
                Vector3 flat = V(f.right.x, 0, f.right.z).normalized * side;
                if (mesh == null) mesh = Stone(f.pos);
                float h = high(s);
                int first = mesh.Vertices.Count;
                for (int j = 0; j <= up + back; j++)
                {
                    float t = Mathf.Min(1f, (float)j / up), b = Mathf.Max(0, j - up) / (float)back;
                    float y = t * h - (j == 0 ? below : 0) - b * h * 0.5f;
                    // Ledges, and lumps that come and go along the way.
                    float lump = (Relief.Sum(s * 0.045f, y * 0.10f + seed * 7, 3, seed) - 0.35f) * rough + Relief.Value(y * 0.33f, s * 0.012f, seed + 3) * rough * 0.5f;
                    float x = half + foot + Mathf.Max(0, lump) * Mathf.Clamp01(y * 0.12f) + t * t * rough * 0.45f + b * deep;
                    y += Relief.Value(s * 0.07f, j * 0.5f, seed + 5) * h * 0.10f * t;
                    Vector3 p = f.pos + flat * x + Vector3.up * y;
                    mesh.Raw(p, -flat, new Color32(255, 255, 255, 255), y < 14 ? new Vector4(x * side, y, s, half) : default, new Vector4(99, 1, 0, 0));
                }
                if (before >= 0)
                    for (int j = 0; j < up + back; j++)
                        if (side > 0) mesh.Quad(before + j, before + j + 1, first + j + 1, first + j);
                        else mesh.Quad(first + j, first + j + 1, before + j + 1, before + j);
                before = first;
            }
        }

        /// <summary>Gives the stone the slopes it really has, once all of it is there.</summary>
        protected void Smooth()
        {
            foreach (var c in chunks)
            {
                if (c.Key.Item3 != Surface.Land) continue;
                MeshData m = c.Value;
                var sum = new Vector3[m.Vertices.Count];
                for (int i = 0; i < m.Triangles.Count; i += 3)
                {
                    int a = m.Triangles[i], b = m.Triangles[i + 1], d = m.Triangles[i + 2];
                    Vector3 n = Vector3.Cross(m.Vertices[b] - m.Vertices[a], m.Vertices[d] - m.Vertices[a]);
                    sum[a] += n; sum[b] += n; sum[d] += n;
                }
                for (int i = 0; i < sum.Length; i++) if (sum[i].sqrMagnitude > 1e-8f) m.Normals[i] = sum[i].normalized;
            }
        }
    }
}
