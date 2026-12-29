using UnityEngine;

namespace Rip
{
    /// <summary>
    /// Balls that are all in one mesh: dust and smoke by RipPuff.shader, clouds by RipCloud.shader. A corner knows which ball it belongs
    /// to; where that is and how large is told with every picture. Balls that are thrown drift, swell up, and shrink to nothing.
    /// </summary>
    public sealed class RipPuffs
    {
        public const int Balls = 64; // PUFFS in the shaders

        struct Puff { public Vector3 At, Vel; public float Size, Left, For; public Color Tint; }

        static Mesh balls;
        static readonly int at = Shader.PropertyToID("_Puffs"), tint = Shader.PropertyToID("_PuffTint");
        readonly Renderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] spots = new Vector4[Balls], tints = new Vector4[Balls];
        readonly Puff[] puffs = new Puff[Balls];
        int thrown;
        bool shown = true;

        public RipPuffs(Transform parent, string name, Material material, bool shades)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = balls != null ? balls : balls = Many();
            renderer = go.AddComponent<MeshRenderer>();
            RipLook.Plain(renderer, material, shades);
            renderer.receiveShadows = false;
        }

        /// <summary>Balls of 642 corners each.</summary>
        static Mesh Many()
        {
            Ball(out var ball, out var faces);
            var corners = new Vector3[ball.Length * Balls];
            var normals = new Vector3[corners.Length];
            var which = new Vector2[corners.Length];
            var tris = new int[faces.Length * Balls];
            for (int b = 0; b < Balls; b++)
            {
                for (int i = 0; i < ball.Length; i++) { int k = b * ball.Length + i; corners[k] = normals[k] = ball[i]; which[k] = new Vector2(b, 0f); }
                for (int i = 0; i < faces.Length; i++) tris[b * faces.Length + i] = b * ball.Length + faces[i];
            }
            return new Mesh { name = "Ripcord balls", hideFlags = HideFlags.DontUnloadUnusedAsset, vertices = corners, normals = normals, uv = which, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 5000f) };
        }

        /// <summary>Twenty triangles, each cut into four, three times.</summary>
        static void Ball(out Vector3[] corners, out int[] faces)
        {
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var all = new System.Collections.Generic.List<Vector3>
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
            };
            for (int i = 0; i < all.Count; i++) all[i] = all[i].normalized;
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int cut = 0; cut < 3; cut++)
            {
                var halves = new System.Collections.Generic.Dictionary<(int, int), int>();
                int Half(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    if (halves.TryGetValue(key, out int i)) return i;
                    all.Add((all[a] + all[b]).normalized);
                    return halves[key] = all.Count - 1;
                }
                var finer = new int[f.Length * 4];
                for (int i = 0, k = 0; i < f.Length; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    foreach (int v in new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }) finer[k++] = v;
                }
                f = finer;
            }
            corners = all.ToArray(); faces = f;
        }

        // ---------------------------------------------------------------- balls that stay

        /// <summary>For clouds: ball number i, and which of the three kinds it is.</summary>
        public void Set(int i, Vector3 where, float size, float kind) { spots[i] = new Vector4(where.x, where.y, where.z, size); tints[i] = new Vector4(kind, 0f, 0f, 0f); }

        // ---------------------------------------------------------------- balls that are thrown

        /// <summary>What a ball says to the inker: see Rip.cginc.</summary>
        const float Dust = 0.14f;

        public void Throw(Vector3 where, Vector3 vel, float size, float seconds, Color c) => puffs[thrown++ % Balls] = new Puff { At = where, Vel = vel, Size = size, Left = seconds, For = seconds, Tint = c };

        /// <summary>A heap of them, thrown up all around.</summary>
        public void Burst(Vector3 where, int count, float reach, float size, float seconds, Color c, float rise = 0.8f)
        {
            float turn = Random.value * 6.2832f;
            for (int i = 0; i < count; i++)
            {
                float a = turn + (i + Random.value * 0.6f) / count * 6.2832f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Throw(where + out_ * (size * 0.6f), out_ * (reach * Random.Range(0.6f, 1.2f)) + Vector3.up * (rise * Random.Range(0.3f, 1.1f)), size * Random.Range(0.55f, 1.15f), seconds * Random.Range(0.7f, 1.2f), c);
            }
        }

        public void Clear() { for (int i = 0; i < Balls; i++) puffs[i].Left = 0f; }

        public void Fly(float dt)
        {
            for (int i = 0; i < Balls; i++)
            {
                ref var p = ref puffs[i];
                if (p.Left > 0f) p.Left -= dt;
                if (p.Left <= 0f) { spots[i] = default; continue; }
                p.Vel -= p.Vel * (2.6f * dt);
                p.At += p.Vel * dt;
                float age = 1f - p.Left / p.For, size = p.Size * Mathf.Min(1f - Mathf.Pow(1f - Mathf.Clamp01(age * 4f), 3f), Mathf.Sqrt(Mathf.Clamp01((1f - age) * 1.7f)));
                spots[i] = new Vector4(p.At.x, p.At.y, p.At.z, size);
                tints[i] = new Vector4(p.Tint.r, p.Tint.g, p.Tint.b, Dust);
            }
        }

        public void Draw()
        {
            bool any = false;
            for (int i = 0; i < Balls && !any; i++) any = spots[i].w > 0f;
            if (any != shown) renderer.enabled = shown = any;
            if (!any) return;
            block.SetVectorArray(at, spots); block.SetVectorArray(tint, tints);
            renderer.SetPropertyBlock(block);
        }
    }
}
