using System;
using System.Collections.Generic;
using Aces.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aces
{
    /// <summary>
    /// The clouds of World.Clouds, as many soft pictures each. They have to be drawn farthest first, and that isn't the same for
    /// two players: each eye has a mesh of its own, which only its camera sees.
    /// </summary>
    public sealed class AcesClouds
    {
        struct Puff { public Vector3 At; public float Size, High, Solid, Turn, Which; }

        readonly Puff[] puffs;
        readonly Mesh[] mesh = new Mesh[2];
        readonly float[] far;
        readonly int[] order;
        readonly Vector3[] at;
        readonly Vector4[] uv, more;
        readonly int[] tris;

        public AcesClouds(Transform parent)
        {
            var all = new List<Puff>();
            var luck = new System.Random(4);
            float Any(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            foreach (var c in World.Clouds)
            {
                float low = 1e9f, top = -1e9f;
                foreach (var q in c.Puffs) { low = Mathf.Min(low, q.y - q.w * 0.6f); top = Mathf.Max(top, q.y + q.w * 0.7f); }
                foreach (var q in c.Puffs)
                {
                    var middle = new Vector3(q.x, q.y, q.z);
                    void Add(Vector3 p, float size, float solid) => all.Add(new Puff { At = p, Size = size, Solid = solid, High = Mathf.InverseLerp(low, top, p.y), Turn = Any(-0.5f, 0.5f), Which = luck.Next(4) });
                    Add(middle, q.w * 1.45f, 1f);
                    // Smaller ones on its skin, to break up the round
                    for (int k = 0; k < 3; k++)
                    {
                        float a = Any(0f, 6.28f), y = Any(-0.35f, 0.9f), r = Mathf.Sqrt(1f - y * y * 0.9f);
                        Add(middle + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * (q.w * 0.68f), q.w * Any(0.55f, 0.85f), 0.9f);
                    }
                }
            }
            puffs = all.ToArray();
            int n = puffs.Length;
            far = new float[n]; order = new int[n];
            at = new Vector3[n * 4]; uv = new Vector4[n * 4]; more = new Vector4[n * 4]; tris = new int[n * 6];
            for (int q = 0; q < n; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
            for (int p = 0; p < 2; p++)
            {
                var go = new GameObject("Clouds " + (p + 1)) { layer = Make.PrivateLayer(p) };
                go.transform.SetParent(parent, false);
                mesh[p] = new Mesh { name = "Clouds", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
                mesh[p].MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh[p];
                AcesLook.Plain(go.AddComponent<MeshRenderer>(), AcesLook.Cloud());
            }
        }

        public void Destroy() { foreach (var m in mesh) if (m != null) UnityEngine.Object.Destroy(m); }

        /// <summary>Puts them in order for one player's eye.</summary>
        public void Draw(int player, Vector3 eye)
        {
            int n = puffs.Length;
            for (int k = 0; k < n; k++) { order[k] = k; far[k] = -(puffs[k].At - eye).sqrMagnitude; }
            Array.Sort(far, order);
            for (int k = 0; k < n; k++)
            {
                var p = puffs[order[k]];
                int v = k * 4;
                var rest = new Vector4(p.Size, p.High, p.Solid, 0f);
                at[v] = at[v + 1] = at[v + 2] = at[v + 3] = p.At;
                more[v] = more[v + 1] = more[v + 2] = more[v + 3] = rest;
                uv[v] = new Vector4(-1f, -1f, p.Which, p.Turn); uv[v + 1] = new Vector4(-1f, 1f, p.Which, p.Turn);
                uv[v + 2] = new Vector4(1f, 1f, p.Which, p.Turn); uv[v + 3] = new Vector4(1f, -1f, p.Which, p.Turn);
            }
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            var m = mesh[player];
            m.SetVertices(at, 0, n * 4, quick);
            m.SetUVs(0, uv, 0, n * 4, quick);
            m.SetUVs(1, more, 0, n * 4, quick);
            if (m.GetIndexCount(0) == 0) m.SetIndices(tris, 0, n * 6, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
        }
    }
}
