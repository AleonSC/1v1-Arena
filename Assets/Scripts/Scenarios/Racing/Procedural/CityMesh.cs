using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>The city the circuit runs through: towers on every block that isn't in the way, and the streets below.</summary>
    public static class CityMesh
    {
        public const float Cell = 62f;
        const float Margin = 560f, ChunkSize = 430f;
        // Window sizes for each style of tower, the same as in ApexTower.shader.
        static readonly Vector2[] Windows = { new Vector2(2.6f, 3.4f), new Vector2(4.2f, 3.8f), new Vector2(1.9f, 3.9f), new Vector2(3.2f, 6f) };
        static readonly Color[] Walls =
        {
            new Color(0.34f, 0.27f, 0.25f), new Color(0.27f, 0.27f, 0.31f), new Color(0.38f, 0.33f, 0.30f), new Color(0.22f, 0.24f, 0.30f), new Color(0.30f, 0.24f, 0.29f),
        };
        static readonly Color[] Neons = { new Color(0.16f, 0.8f, 1f), new Color(1f, 0.22f, 0.62f), new Color(1f, 0.55f, 0.12f), new Color(0.6f, 0.4f, 1f) };
        static readonly string[] Names = { "NOVA", "ORBIT", "HOTEL", "KAIJU", "VOLT", "ZENITH", "LUNA", "AXIS", "RADIO", "TITAN", "MIRAGE", "PULSE" };

        sealed class Chunk { public readonly MeshData towers = new MeshData(), solid = new MeshData(), flares = new MeshData(); }

        /// <summary>The corner of the street grid: x, z.</summary>
        public static Vector2 Corner(Track track)
        {
            Bounds(track, out Vector3 min, out _);
            return new Vector2(min.x - Margin + Cell * 0.5f, min.z - Margin + Cell * 0.5f);
        }

        static void Bounds(Track track, out Vector3 min, out Vector3 max)
        {
            min = max = track.Frames[0].pos;
            foreach (var f in track.Frames)
            {
                min = Vector3.Min(min, f.pos);
                max = Vector3.Max(max, f.pos);
            }
        }

        public static List<Piece> Build(Track track)
        {
            Bounds(track, out Vector3 min, out Vector3 max);
            // Everything to keep clear of: x, z, and how much more room than usual it needs.
            var road = new List<Vector3>();
            for (int i = 0; i < track.Frames.Length; i += 4)
            {
                float s = i * track.Step, before = track.Gap(TrackMesh.StandsFrom, s);
                Vector3 p = track.Frames[i].pos;
                road.Add(new Vector3(p.x, before > -10f && before < TrackMesh.StandsTo - TrackMesh.StandsFrom + 20f ? TrackMesh.StandsReach - 20f : 0, p.z));
            }
            foreach (var fork in track.Forks)
                for (float s = fork.Nose; s < fork.Rejoin; s += 8f)
                {
                    Vector3 p = track.At(fork.Lane, s).pos;
                    road.Add(new Vector3(p.x, -4f, p.z));
                }

            var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var chunks = new Dictionary<(int, int), Chunk>();

            for (float gx = min.x - Margin; gx < max.x + Margin; gx += Cell)
                for (float gz = min.z - Margin; gz < max.z + Margin; gz += Cell)
                {
                    float hx = R(12, 20.5f), hz = R(12, 20.5f), x = gx + R(-1, 1) * (21.5f - hx), z = gz + R(-1, 1) * (21.5f - hz);
                    float near = float.MaxValue;
                    Vector3 closest = default;
                    foreach (var p in road)
                    {
                        float dx = Mathf.Max(0, Mathf.Abs(p.x - x) - hx), dz = Mathf.Max(0, Mathf.Abs(p.z - z) - hz), d = Mathf.Sqrt(dx * dx + dz * dz) - p.y;
                        if (d >= near) continue;
                        near = d;
                        closest = new Vector3(p.x, 0, p.z);
                    }
                    float chance = R(0, 1), size = R(0.55f, 1.25f), tall = R(0, 1), pick = R(0, 1), seed = R(0, 1), roof = R(0, 1);
                    if (near < 20f || chance < 0.08f) continue;

                    // Low by the road so the sky stays open, a skyline further back.
                    float height = Mathf.Lerp(36f, 104f, near / 280f) * size;
                    if (tall < 0.10f && near > 40f) height *= 1.9f;

                    var key = (Mathf.FloorToInt(x / ChunkSize), Mathf.FloorToInt(z / ChunkSize));
                    if (!chunks.TryGetValue(key, out var chunk)) chunks[key] = chunk = new Chunk();
                    int style = pick < 0.34f ? 0 : pick < 0.60f ? 1 : pick < 0.88f ? 2 : 3;
                    var b = new Tower { x = x, z = z, hx = hx, hz = hz, seed = seed, style = style, color = Walls[(int)(seed * 97) % Walls.Length] };
                    Raise(chunk, b, height, near, roof, closest, random);
                }

            foreach (var fork in track.Forks) if (fork.Lane == 3) BackStreets(track, fork, chunks, random);

            var pieces = new List<Piece>();
            foreach (var c in chunks.Values)
            {
                if (!c.towers.Empty) pieces.Add(new Piece { name = "Towers", surface = Surface.Tower, mesh = c.towers });
                if (!c.solid.Empty) pieces.Add(new Piece { name = "Rooftops", surface = Surface.Solid, mesh = c.solid });
                if (!c.flares.Empty) pieces.Add(new Piece { name = "Beacons", surface = Surface.Flare, mesh = c.flares });
            }
            pieces.Add(new Piece { name = "Streets", surface = Surface.Streets, mesh = Ground(min, max) });
            return pieces;
        }

        struct Tower
        {
            public float x, z, hx, hz, seed;
            public int style;
            public Color color;
        }

        static MeshData Ground(Vector3 min, Vector3 max)
        {
            var mesh = new MeshData();
            Vector3 mid = (min + max) * 0.5f;
            const float size = 4200f;
            int V(float x, float z) => mesh.Raw(new Vector3(mid.x + x * size, 0, mid.z + z * size), Vector3.up, new Color32(255, 255, 255, 255), default);
            mesh.Quad(V(-1, -1), V(-1, 1), V(1, 1), V(1, -1));
            return mesh;
        }

        static void Raise(Chunk chunk, Tower b, float height, float near, float roof, Vector3 road, System.Random random)
        {
            float R(float from, float to) => from + (float)random.NextDouble() * (to - from);
            MeshData solid = chunk.solid;
            Color neon = Neons[random.Next(Neons.Length)];
            float hx = b.hx, hz = b.hz, bottom = 0, top = height;
            // A base, then up to three setbacks.
            int tiers = height > 120 ? 3 : height > 70 ? 2 : 1;
            for (int i = 0; i < tiers; i++)
            {
                top = i == tiers - 1 ? height : Mathf.Lerp(bottom, height, tiers == 2 ? 0.68f : i == 0 ? 0.45f : 0.55f);
                Walls4(chunk.towers, b, hx, hz, bottom, top);
                solid.Away().Use(Stuff.Plain, b.color * 0.8f, 0.7f, 0, 0, 0, 0.8f);
                Rim(solid, b.x, b.z, hx, hz, top + 0.5f, 0.45f, 0.75f);
                if (i > 0 || roof < 0.35f && near < 260f)
                {
                    solid.Light(neon, 3.5f);
                    Rim(solid, b.x, b.z, hx + 0.3f, hz + 0.3f, top + 1.0f, 0.14f, 0.14f);
                }
                if (i == tiers - 1) break;
                bottom = top;
                hx *= R(0.62f, 0.82f);
                hz *= R(0.62f, 0.82f);
            }
            if (near > 420f) return;

            // What stands on the roof.
            solid.Use(Stuff.Plain, new Color(0.30f, 0.30f, 0.33f), 0.6f, 0.2f);
            int boxes = random.Next(2, 5);
            for (int i = 0; i < boxes; i++)
            {
                float w = R(1.2f, 3.2f), h = R(0.8f, 2.4f), d = R(1.2f, 3.2f);
                solid.Box(new Vector3(b.x + R(-1, 1) * (hx - w - 1), top + h, b.z + R(-1, 1) * (hz - d - 1)), new Vector3(w, 0, 0), new Vector3(0, h, 0), new Vector3(0, 0, d));
            }
            if (top > 78f)
            {
                float mast = R(9f, 24f);
                Vector3 foot = new Vector3(b.x + R(-0.4f, 0.4f) * hx, top, b.z + R(-0.4f, 0.4f) * hz);
                solid.Bar(foot, foot + Vector3.up * mast, 0.32f, 5, 0.08f);
                chunk.flares.Flare(foot + Vector3.up * mast, 2.2f, new Color(1f, 0.10f, 0.07f, 0.8f));
                solid.Light(new Color(1f, 0.15f, 0.1f), 9f);
                solid.Box(foot + Vector3.up * mast, Vector3.right * 0.22f, Vector3.up * 0.22f, Vector3.forward * 0.22f);
            }
            else if (roof > 0.72f)
            {
                // A water tank on legs.
                Vector3 c = new Vector3(b.x + R(-0.5f, 0.5f) * hx, top, b.z + R(-0.5f, 0.5f) * hz);
                solid.Use(Stuff.Plain, new Color(0.36f, 0.24f, 0.17f), 0.8f);
                solid.Bar(c + Vector3.up * 2.2f, c + Vector3.up * 5.4f, 1.7f, 10);
                solid.Bar(c + Vector3.up * 5.4f, c + Vector3.up * 6.6f, 1.8f, 10, 0.05f);
                solid.Use(Stuff.Plain, new Color(0.2f, 0.2f, 0.2f), 0.6f, 0.5f);
                foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) solid.Bar(c + new Vector3(i * 1.1f, 0, k * 1.1f), c + new Vector3(i * 1.1f, 2.4f, k * 1.1f), 0.1f, 4);
            }

            // Names and pictures on the towers you drive past, on the side towards the road.
            if (near > 95f || height < 34f) return;
            Vector3 to = new Vector3(road.x - b.x, 0, road.z - b.z);
            bool alongX = Mathf.Abs(to.x) / b.hx < Mathf.Abs(to.z) / b.hz;
            Vector3 n = alongX ? new Vector3(0, 0, Mathf.Sign(to.z)) : new Vector3(Mathf.Sign(to.x), 0, 0), right = Vector3.Cross(Vector3.up, -n);
            float half = alongX ? b.hx : b.hz, deep = alongX ? b.hz : b.hx, lift = Mathf.Min(height * (tiers == 1 ? 1f : 0.45f), 60f);
            Vector3 wall = new Vector3(b.x, 0, b.z) + n * (deep + 0.45f);
            float choice = R(0, 1);
            if (choice < 0.34f)
            {
                string name = Names[random.Next(Names.Length)];
                float size = Mathf.Min(4.2f, half * 1.7f / NeonText.Width(name, 1));
                NeonText.Write(solid, name, wall + Vector3.up * (lift - size * 0.9f), right, Vector3.up, size, size * 0.055f, neon, 7f, (float)random.NextDouble());
                chunk.flares.Flare(wall + n * 2 + Vector3.up * (lift - size * 0.9f), size * 2.2f, new Color(neon.r, neon.g, neon.b, 0.22f));
            }
            else if (choice < 0.62f)
            {
                float w = half * R(0.55f, 0.85f), h = w * R(0.8f, 1.5f);
                h = Mathf.Min(h, lift * 0.32f);
                Vector3 c = wall + Vector3.up * (lift - h - 2f);
                solid.Use(Stuff.Plain, new Color(0.12f, 0.12f, 0.15f), 0.5f);
                solid.Box(c - n * 0.25f, right * (w + 0.35f), Vector3.up * (h + 0.35f), n * 0.2f);
                solid.Use(Stuff.Screen, Color.black, 0.3f, 0, 1.9f, (float)random.NextDouble());
                solid.Panel(c, right * w, Vector3.up * h);
            }
            else if (choice < 0.8f)
            {
                solid.Light(neon, 5f);
                foreach (int k in new[] { -1, 1 }) solid.Bar(wall + right * (half * 0.94f * k) + Vector3.up * 4f, wall + right * (half * 0.94f * k) + Vector3.up * lift, 0.16f, 5);
            }
        }

        static void Walls4(MeshData mesh, Tower b, float hx, float hz, float bottom, float top)
        {
            Vector2 window = Windows[b.style];
            Color32 color = b.color;
            float high = Mathf.Max(1, Mathf.Round((top - bottom) / window.y)) * window.y;
            for (int i = 0; i < 4; i++)
            {
                Vector3 n = i == 0 ? Vector3.forward : i == 1 ? Vector3.right : i == 2 ? Vector3.back : Vector3.left, right = Vector3.Cross(Vector3.up, -n);
                float half = i % 2 == 0 ? hx : hz, deep = i % 2 == 0 ? hz : hx;
                Vector3 c = new Vector3(b.x, bottom, b.z) + n * deep, up = Vector3.up * (top - bottom);
                // A whole number of windows across; a different set of rooms on each side.
                float wide = Mathf.Max(1, Mathf.Round(half * 2 / window.x)) * window.x, u = i * 40 * window.x, v = Mathf.Round(bottom / window.y) * window.y;
                var kind = new Vector4(0, 0, b.seed, b.style);
                int V(float s, float t) => mesh.Raw(c + right * (half * (s * 2 - 1)) + up * t, n, color, new Vector4(u + wide * s, v + high * t, kind.z, kind.w));
                mesh.Quad(V(0, 0), V(0, 1), V(1, 1), V(1, 0));
            }
            int T(float x, float z) => mesh.Raw(new Vector3(b.x + x * hx, top, b.z + z * hz), Vector3.up, color, new Vector4(0, 0, b.seed, b.style), new Vector4(1, 0, 0, 0));
            mesh.Quad(T(-1, -1), T(-1, 1), T(1, 1), T(1, -1));
        }

        static void Rim(MeshData mesh, float x, float z, float hx, float hz, float y, float thick, float high)
        {
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Box(new Vector3(x, y, z + side * hz), new Vector3(hx + thick, 0, 0), new Vector3(0, high, 0), new Vector3(0, 0, thick));
                mesh.Box(new Vector3(x + side * hx, y, z), new Vector3(thick, 0, 0), new Vector3(0, high, 0), new Vector3(0, 0, hz));
            }
        }

        // The buildings that make ALLEY one: low ones, shoulder to shoulder on both sides of it.
        static void BackStreets(Track track, Fork fork, Dictionary<(int, int), Chunk> chunks, System.Random random)
        {
            for (float s = fork.Nose + 44; s < fork.Rejoin - 40; s += 15.5f)
                foreach (int side in new[] { -1, 1 })
                {
                    // On the main road's side there is only room where the two are far enough apart.
                    float deep = side == fork.Side ? 6f : Mathf.Min(6f, (fork.Offset(s) - Fork.HalfWidth - Track.HalfWidth - 5f) * 0.5f);
                    if (deep < 2f) continue;
                    Frame f = track.At(fork.Lane, s);
                    Vector3 ahead = new Vector3(f.forward.x, 0, f.forward.z).normalized, right = Vector3.Cross(Vector3.up, ahead);
                    Vector3 c = f.pos + right * (side * (Fork.HalfWidth + 1.7f + deep));
                    var key = (Mathf.FloorToInt(c.x / ChunkSize), Mathf.FloorToInt(c.z / ChunkSize));
                    if (!chunks.TryGetValue(key, out var chunk)) chunks[key] = chunk = new Chunk();
                    float top = f.pos.y + 9f + (float)random.NextDouble() * 9f, seed = (float)random.NextDouble();
                    int style = random.Next(3);
                    Vector2 window = Windows[style];
                    Color wall = Walls[random.Next(Walls.Length)];
                    Vector3 x = right * deep, z = ahead * 7.6f;
                    c.y = 0;
                    foreach (var (n, w, half) in new[] { (x, z, 7.6f), (-x, -z, 7.6f), (z, -x, deep), (-z, x, deep) })
                    {
                        float wide = Mathf.Max(1, Mathf.Round(half * 2 / window.x)) * window.x, high = Mathf.Round(top / window.y) * window.y;
                        Vector3 normal = n.normalized;
                        int V(float a, float t) => chunk.towers.Raw(c + n - w * (a * 2 - 1) + Vector3.up * (top * t), normal, wall, new Vector4(wide * (1 - a), high * t, seed, style));
                        chunk.towers.Quad(V(1, 0), V(1, 1), V(0, 1), V(0, 0));
                    }
                    chunk.solid.Away().Use(Stuff.Plain, wall * 0.7f, 0.7f, 0, 0, 0, 0.8f);
                    chunk.solid.Box(c + Vector3.up * top, x * 1.04f, Vector3.up * 0.4f, z);
                }
        }
    }
}
