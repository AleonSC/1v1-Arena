using System.Collections.Generic;
using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// The asteroids on screen, made from the same heights the rules bump you into (Sim/Field.cs), the veins that stick out of
    /// them, and the rest of the belt in the distance, which nobody can reach.
    /// </summary>
    public sealed class ClaimRocks
    {
        readonly Transform root, far;
        readonly Field field;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Transform[] rocks;
        readonly Transform[] veins;
        readonly Renderer[][] lumps; // of every vein; the first of them goes last
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly float[] fresh;      // how lately a vein has lost a lump, or grown back

        static readonly string[] Kinds = { "Iron", "Gold", "Crystal" };
        static readonly int look = Shader.PropertyToID("_Look");

        public ClaimRocks(Transform parent, Field field)
        {
            this.field = field;
            root = new GameObject("Belt").transform;
            root.SetParent(parent, false);
            rocks = new Transform[field.Rocks.Count];
            for (int k = 0; k < rocks.Length; k++)
            {
                var r = field.Rocks[k];
                var held = ClaimLook.Hold("Rock " + k, root, Grown(r), ClaimLook.Rock());
                // Every pair has a tint of its own; the last number keeps a rock out of its own shade
                float warm = r.Seed % 97 / 97f, dark = r.Seed % 61 / 61f;
                block.SetVector(look, new Vector4(warm, dark, 0f, k));
                held.SetPropertyBlock(block);
                rocks[k] = held.transform;
                rocks[k].localPosition = r.Pos;
            }
            veins = new Transform[field.Veins.Count];
            lumps = new Renderer[veins.Length][];
            fresh = new float[veins.Length];
            for (int k = 0; k < veins.Length; k++)
            {
                var v = field.Veins[k];
                veins[k] = new GameObject("Vein " + k).transform;
                veins[k].SetParent(rocks[v.Rock], false);
                veins[k].localPosition = v.At - v.Out * 0.1f;
                veins[k].localRotation = Quaternion.FromToRotation(Vector3.up, v.Out) * Quaternion.AngleAxis(k / 2 * 77f, Vector3.up);
                string kind = Kinds[(int)v.Kind];
                ClaimLook.Put("Vein", kind + "Bed", veins[k], ClaimLook.Skin());
                lumps[k] = new Renderer[Rules.Stock[(int)v.Kind]];
                for (int n = 0; n < lumps[k].Length; n++) lumps[k][n] = ClaimLook.Put("Vein", kind + n, veins[k], ClaimLook.Skin());
            }
            far = ClaimLook.Hold("Far", root, Distant(), ClaimLook.Rock()).transform;
            block.SetVector(look, new Vector4(0.5f, 0.4f, 1f, -1f));
            far.GetComponent<Renderer>().SetPropertyBlock(block);
            block.Clear();
        }

        public void Destroy()
        {
            foreach (var m in meshes) if (m != null) Object.Destroy(m);
            if (root != null) Object.Destroy(root.gameObject);
        }

        public Vector3 VeinUp(int k) => veins[k].up;
        /// <summary>A lump has just come out, or they are all back.</summary>
        public void Changed(int vein) => fresh[vein] = 1f;

        public void Draw(Dig d, float time, float dt)
        {
            for (int k = 0; k < rocks.Length; k++) rocks[k].localRotation = field.Rocks[k].Turn(time);
            far.localRotation = Quaternion.AngleAxis(time * 0.12f, Vector3.up);
            for (int k = 0; k < veins.Length; k++)
            {
                float left = Mathf.Max(0f, d.Left[k]), part = left - Mathf.Floor(left);
                int whole = Mathf.FloorToInt(left);
                fresh[k] = Mathf.MoveTowards(fresh[k], 0f, dt * 3f);
                for (int n = 0; n < lumps[k].Length; n++)
                {
                    var r = lumps[k][n];
                    // Just about to come out, or just grown in
                    bool on = n < whole;
                    if (r.enabled != on) { r.enabled = on; if (on) fresh[k] = 1f; }
                    if (!on) continue;
                    bool next = n == whole - 1;
                    float shaking = next && part > 0f ? part : 0f;
                    var t = r.transform.parent;
                    t.localPosition = shaking > 0f ? Random.insideUnitSphere * 0.07f * shaking : Vector3.zero;
                    t.localScale = Vector3.one * (whole == lumps[k].Length && part <= 0f ? 1f - fresh[k] * fresh[k] * 0.7f : 1f);
                    ClaimLook.Dress(block, Color.white, 0f, shaking);
                    r.SetPropertyBlock(block);
                }
            }
        }

        // ---------------------------------------------------------------- shapes

        static readonly Dictionary<int, (Vector3[], int[])> balls = new Dictionary<int, (Vector3[], int[])>();

        /// <summary>A ball of even triangles: a cube's worth of corners for every step finer.</summary>
        static (Vector3[] at, int[] tris) Ball(int fine)
        {
            if (balls.TryGetValue(fine, out var known)) return known;
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var at = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            for (int k = 0; k < at.Count; k++) at[k] = at[k].normalized;
            var tris = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int step = 0; step < fine; step++)
            {
                var middle = new Dictionary<long, int>();
                int Half(int a, int b)
                {
                    long key = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;
                    if (middle.TryGetValue(key, out int m)) return m;
                    at.Add(((at[a] + at[b]) * 0.5f).normalized);
                    return middle[key] = at.Count - 1;
                }
                var finer = new List<int>(tris.Count * 4);
                for (int k = 0; k < tris.Count; k += 3)
                {
                    int a = tris[k], b = tris[k + 1], c = tris[k + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = finer;
            }
            return balls[fine] = (at.ToArray(), tris.ToArray());
        }

        Mesh Grown(Rock r)
        {
            var (way, tris) = Ball(r.Size > 7.6f ? 5 : 4);
            int n = way.Length;
            var at = new Vector3[n];
            var high = new float[n];
            for (int k = 0; k < n; k++) { high[k] = r.Height(way[k]); at[k] = way[k] * high[k]; }
            // Hollows are darker: how much lower a corner is than what is round it, near by and further off
            var near = Smooth(high, tris, 2);
            var wide = Smooth(near, tris, 9);
            var color = new Color[n];
            for (int k = 0; k < n; k++)
            {
                float sharp = (high[k] - near[k]) / r.Size * 34f, broad = (high[k] - wide[k]) / r.Size * 9f;
                color[k] = new Color(Mathf.Clamp01(0.5f + sharp), Mathf.Clamp01(0.5f + broad), 0f, 1f);
            }
            var mesh = new Mesh { name = "Rock", hideFlags = HideFlags.DontSave, vertices = at, colors = color, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }

        /// <summary>Every corner takes the middle of its neighbours, so many times over.</summary>
        static float[] Smooth(float[] v, int[] tris, int times)
        {
            var now = (float[])v.Clone();
            for (int t = 0; t < times; t++)
            {
                var sum = new float[v.Length]; var count = new int[v.Length];
                for (int k = 0; k < tris.Length; k += 3)
                {
                    int a = tris[k], b = tris[k + 1], c = tris[k + 2];
                    sum[a] += now[b] + now[c]; sum[b] += now[a] + now[c]; sum[c] += now[a] + now[b];
                    count[a] += 2; count[b] += 2; count[c] += 2;
                }
                for (int k = 0; k < now.Length; k++) now[k] = sum[k] / Mathf.Max(1, count[k]);
            }
            return now;
        }

        /// <summary>A few hundred small ones, in a broad ring round everything.</summary>
        Mesh Distant()
        {
            var luck = new System.Random(77);
            float Any(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            var (way, ball) = Ball(1);
            const int many = 420;
            var at = new Vector3[many * way.Length];
            var color = new Color[at.Length];
            var tris = new int[many * ball.Length];
            for (int k = 0; k < many; k++)
            {
                float angle = Any(0f, 6.283f), away = 185f + 640f * Mathf.Pow(Any(0f, 1f), 1.6f), size = Any(1.2f, 4.5f) * (1f + (away - 185f) / 260f) * (k % 23 == 0 ? 2.6f : 1f);
                var middle = new Vector3(Mathf.Sin(angle) * away, Any(-0.17f, 0.17f) * away * Any(0.2f, 1f), Mathf.Cos(angle) * away);
                var stretch = new Vector3(Any(0.7f, 1.3f), Any(0.5f, 1f), Any(0.7f, 1.3f)) * size;
                var turn = Quaternion.Euler(Any(0f, 360f), Any(0f, 360f), 0f);
                int seed = luck.Next(10000);
                for (int v = 0; v < way.Length; v++)
                {
                    at[k * way.Length + v] = middle + turn * Vector3.Scale(way[v], stretch) * (1f + 0.55f * Rock.Noise(way[v] * 1.7f, seed));
                    color[k * way.Length + v] = new Color(0.5f, 0.5f, 0f, 1f);
                }
                for (int t = 0; t < ball.Length; t++) tris[k * ball.Length + t] = k * way.Length + ball[t];
            }
            var mesh = new Mesh { name = "Distant rocks", hideFlags = HideFlags.DontSave, vertices = at, colors = color, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshes.Add(mesh);
            return mesh;
        }
    }
}
