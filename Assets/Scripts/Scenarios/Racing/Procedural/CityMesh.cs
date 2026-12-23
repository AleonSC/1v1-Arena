using System;
using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Fills the area around the circuit with lit towers, keeping clear of the road.</summary>
    public static class CityMesh
    {
        const float Cell = 62f, Margin = 520f, ChunkSize = 420f;

        public static List<MeshData> Build(Track track)
        {
            Vector3 min = track.Frames[0].pos, max = min;
            foreach (var f in track.Frames)
            {
                min = new Vector3(Mathf.Min(min.x, f.pos.x), 0, Mathf.Min(min.z, f.pos.z));
                max = new Vector3(Mathf.Max(max.x, f.pos.x), 0, Mathf.Max(max.z, f.pos.z));
            }

            var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var chunks = new Dictionary<(int, int), MeshData>();

            for (float gx = min.x - Margin; gx < max.x + Margin; gx += Cell)
                for (float gz = min.z - Margin; gz < max.z + Margin; gz += Cell)
                {
                    float x = gx + R(-9, 9), z = gz + R(-9, 9);
                    float hx = R(11, 21), hz = R(11, 21);
                    float near = float.MaxValue;
                    for (int i = 0; i < track.Frames.Length; i += 5)
                    {
                        Vector3 p = track.Frames[i].pos;
                        float dx = Mathf.Max(0, Mathf.Abs(p.x - x) - hx), dz = Mathf.Max(0, Mathf.Abs(p.z - z) - hz);
                        near = Mathf.Min(near, dx * dx + dz * dz);
                    }
                    near = Mathf.Sqrt(near);
                    if (near < 22f || R(0, 1) < 0.12f) continue;

                    // Low by the road so the sky stays open, a skyline further back.
                    float height = Mathf.Lerp(34f, 95f, near / 260f) * R(0.55f, 1.25f);
                    if (R(0, 1) < 0.10f) height *= 1.7f;

                    var key = (Mathf.FloorToInt(x / ChunkSize), Mathf.FloorToInt(z / ChunkSize));
                    if (!chunks.TryGetValue(key, out var mesh)) chunks[key] = mesh = new MeshData();
                    Surface wall = R(0, 1) < 0.55f ? Surface.TowerA : Surface.TowerB;
                    Tower(mesh, wall, x, z, hx, hz, 0, height);
                    if (height > 70)
                    {
                        float top = height * R(1.15f, 1.35f);
                        Tower(mesh, wall, x, z, hx * 0.62f, hz * 0.62f, height, top);
                        Trim(mesh, x, z, hx * 0.62f, hz * 0.62f, top, R(0, 1) < 0.5f ? Surface.NeonLeft : Surface.NeonRight);
                    }
                    else if (R(0, 1) < 0.3f)
                        Trim(mesh, x, z, hx, hz, height, R(0, 1) < 0.5f ? Surface.NeonLeft : Surface.NeonRight);
                }
            return new List<MeshData>(chunks.Values);
        }

        public static MeshData Ground()
        {
            var mesh = new MeshData();
            const float size = 4200f, cx = 640f, cz = 190f, tile = 124f;
            mesh.Quad(Surface.Ground, new Vector3(cx - size, 0, cz - size), new Vector3(cx - size, 0, cz + size),
                new Vector3(cx + size, 0, cz + size), new Vector3(cx + size, 0, cz - size), size * 2 / tile, size * 2 / tile);
            return mesh;
        }

        static void Tower(MeshData mesh, Surface wall, float x, float z, float hx, float hz, float bottom, float top)
        {
            float h = (top - bottom) * 0.5f;
            mesh.Box(wall, new Vector3(x, bottom + h, z), new Vector3(hx, 0, 0), new Vector3(0, h, 0),
                new Vector3(0, 0, hz), 32f, Surface.Concrete);
        }

        static void Trim(MeshData mesh, float x, float z, float hx, float hz, float y, Surface m)
        {
            const float t = 0.35f;
            foreach (int side in new[] { -1, 1 })
            {
                mesh.Box(m, new Vector3(x, y, z + side * hz), new Vector3(hx + t, 0, 0), new Vector3(0, t, 0), new Vector3(0, 0, t));
                mesh.Box(m, new Vector3(x + side * hx, y, z), new Vector3(t, 0, 0), new Vector3(0, t, 0), new Vector3(0, 0, hz + t));
            }
        }
    }
}
