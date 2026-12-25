using System.Collections.Generic;
using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>The corn and the grass: a few plants from Blender, put down hundreds of times and joined into one mesh for every patch of the farm.</summary>
    public sealed class TakenFields
    {
        const float RowGap = 0.8f, PieceLong = 2.4f, CornPatch = 6.4f, GrassPatch = 18f;
        const int Tufts = 1700;
        readonly List<Mesh> made = new List<Mesh>();

        /// <summary>One plant, taken out of its file: turned upright once and for all.</summary>
        sealed class Plant
        {
            public Vector3[] At, Out;
            public Vector2[] Uv, Made;
            public Color32[] Paint;
            public int[] Corners;

            public Plant(string name)
            {
                if (!TakenLook.File("Plants").TryGetValue(name, out var s) || s.Mesh == null) { Debug.LogError("There is no " + name); At = new Vector3[0]; Corners = new int[0]; return; }
                At = s.Mesh.vertices; Out = s.Mesh.normals; Uv = s.Mesh.uv; Made = s.Mesh.uv2; Paint = s.Mesh.colors32; Corners = s.Mesh.triangles;
                for (int i = 0; i < At.Length; i++) { At[i] = s.Rest * Vector3.Scale(At[i], s.Scale); Out[i] = s.Rest * Out[i]; }
            }
        }

        sealed class Patch
        {
            readonly List<Vector3> at = new List<Vector3>(), out_ = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(), made = new List<Vector2>();
            readonly List<Color32> paint = new List<Color32>();
            readonly List<int> corners = new List<int>();

            public void Add(Plant p, Vector3 where, float turn, float size, float tall, float bright, float dry)
            {
                int first = at.Count;
                var q = Quaternion.Euler(0f, turn, 0f);
                for (int i = 0; i < p.At.Length; i++)
                {
                    var v = p.At[i];
                    at.Add(where + q * new Vector3(v.x * size, v.y * tall, v.z * size));
                    out_.Add(q * p.Out[i]);
                    uv.Add(p.Uv[i]); made.Add(p.Made[i]);
                    var c = p.Paint[i];
                    paint.Add(new Color32((byte)Mathf.Min(255f, c.r * bright * (1f + 0.25f * dry)), (byte)Mathf.Min(255f, c.g * bright), (byte)Mathf.Min(255f, c.b * bright * (1f - 0.2f * dry)), c.a));
                }
                foreach (int c in p.Corners) corners.Add(first + c);
            }

            public bool Empty => at.Count == 0;

            public Mesh Done(string name)
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(at); m.SetNormals(out_); m.SetUVs(0, uv); m.SetUVs(1, made); m.SetColors(paint); m.SetTriangles(corners, 0);
                m.RecalculateBounds();
                var b = m.bounds;
                b.Expand(1.6f); // the shader bends them
                m.bounds = b;
                m.UploadMeshData(true);
                return m;
            }
        }

        public TakenFields(Transform root)
        {
            var luck = new System.Random(7);
            float Roll() => (float)luck.NextDouble();
            var holder = TakenLook.Joint("Fields", root);

            var corn = new[] { new Plant("Corn0"), new Plant("Corn1"), new Plant("Corn2") };
            Fill(holder, "Corn", CornPatch, true, add =>
            {
                Vector2 low = Farm.CornLow, high = Farm.CornHigh;
                for (float z = low.y + RowGap * 0.5f; z < high.y; z += RowGap)
                    for (float x = low.x + PieceLong * (0.2f + 0.3f * Roll()); x < high.x - 0.2f; x += PieceLong * 0.98f)
                        add(new Vector2(Mathf.Min(x, high.x - PieceLong * 0.5f), z + 0.10f * (Roll() - 0.5f)), corn[luck.Next(3)], luck.Next(2) * 180f + 6f * (Roll() - 0.5f), 1f, 0.92f + 0.16f * Roll(), 0.80f + 0.35f * Roll(), Roll());
            });

            var grass = new[] { new Plant("Grass0"), new Plant("Grass1"), new Plant("Grass2") };
            Fill(holder, "Grass", GrassPatch, false, add =>
            {
                for (int i = 0; i < Tufts; i++)
                {
                    var p = new Vector2(Mathf.Lerp(-Farm.East - 3f, Farm.East + 3f, Roll()), Mathf.Lerp(-Farm.North - 3f, Farm.North + 3f, Roll()));
                    // More of it in some places than in others, along fences most of all, and none where people and wheels go.
                    float thick = 0.25f + 0.75f * Mathf.PerlinNoise(p.x * 0.13f + 40f, p.y * 0.13f + 40f) + 0.8f * Mathf.Clamp01(1f - Fence(p) / 0.7f);
                    if (Roll() > thick || Worn(p) || Farm.InCorn(p)) continue;
                    add(p, grass[Roll() < 0.12f ? 2 : luck.Next(2)], 360f * Roll(), 0.8f + 0.6f * Roll(), 0.7f + 0.7f * Roll(), 0.85f + 0.4f * Roll(), Roll());
                }
            });
        }

        delegate void Adder(Vector2 at, Plant plant, float turn, float size, float tall, float bright, float dry);

        void Fill(Transform holder, string name, float size, bool casts, System.Action<Adder> all)
        {
            var patches = new Dictionary<(int, int), Patch>();
            all((at, plant, turn, wide, tall, bright, dry) =>
            {
                var key = (Mathf.FloorToInt(at.x / size), Mathf.FloorToInt(at.y / size));
                if (!patches.TryGetValue(key, out var patch)) patches[key] = patch = new Patch();
                patch.Add(plant, new Vector3(at.x, 0f, at.y), turn, wide, tall, bright, dry);
            });
            foreach (var p in patches.Values)
            {
                if (p.Empty) continue;
                var mesh = p.Done(name);
                made.Add(mesh);
                TakenLook.Surface(name, holder, mesh, TakenLook.Solid, casts).receiveShadows = true;
            }
        }

        /// <summary>How far it is to the nearest fence.</summary>
        static float Fence(Vector2 p)
        {
            float best = 99f;
            for (int i = 0; i < Farm.Fences.GetLength(0); i++)
            {
                Vector2 a = Farm.Fences[i, 0], d = Farm.Fences[i, 1] - a;
                best = Mathf.Min(best, (a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) - p).magnitude);
            }
            return best;
        }

        /// <summary>The tracks, the yard, and all round the houses.</summary>
        static bool Worn(Vector2 p)
        {
            foreach (var h in Farm.Houses) if (p.x > h.Low.x - 0.7f && p.x < h.High.x + 0.7f && p.y > h.Low.y - 0.7f && p.y < h.High.y + 0.7f) return true;
            if ((p - new Vector2(-1f, 6f)).magnitude < 5.5f) return true;
            for (int n = 0; n < Farm.Tracks.Length; n++)
                for (int i = 1; i < Farm.Tracks[n].Length; i++)
                {
                    Vector2 a = Farm.Tracks[n][i - 1], d = Farm.Tracks[n][i] - a;
                    float far = (a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) - p).magnitude / Farm.TrackWide[n];
                    // Some grows between the wheels.
                    if (far < 0.85f && (far > 0.2f || Mathf.PerlinNoise(p.x * 2f + 9f, p.y * 2f + 9f) < 0.55f)) return true;
                }
            return Farm.Settle(p, 0.15f, null) != p;
        }

        public void Drop() { foreach (var m in made) Object.Destroy(m); made.Clear(); }
    }
}
