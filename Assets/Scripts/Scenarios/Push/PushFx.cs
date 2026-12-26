using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Push
{
    /// <summary>Sparks, rings, dust and stars: squares that look at each player's eye, all in one mesh per eye.</summary>
    public sealed class PushFx
    {
        public enum Kind { Glow, Ring, Spark, Smoke, Star }

        struct Bit { public Vector3 At, Going; public Color Color; public Kind Kind; public float Size, Grow, Age, Lasts, Fall, Turn, Spin; }

        const int Most = 700;
        readonly Bit[] bits = new Bit[Most];
        int next;
        readonly Mesh[] meshes = new Mesh[2];
        readonly List<Vector3> at = new List<Vector3>(Most * 4);
        readonly List<Color> colors = new List<Color>(Most * 4);
        readonly List<Vector2> uv = new List<Vector2>(Most * 4), kinds = new List<Vector2>(Most * 4);
        readonly List<int> tris = new List<int>(Most * 6);
        static readonly Vector2[] corner = { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) };

        public PushFx()
        {
            for (int p = 0; p < 2; p++) { meshes[p] = new Mesh { name = "Push fx " + p, bounds = new Bounds(Vector3.zero, Vector3.one * 200f) }; meshes[p].MarkDynamic(); }
        }

        public void Clear() { for (int i = 0; i < Most; i++) bits[i].Lasts = 0f; }
        public void Destroy() { foreach (var m in meshes) if (m != null) Object.Destroy(m); }

        static float Any(float a, float b) => Random.Range(a, b);

        /// <summary>grow: how large it is in the end, against the beginning. fall: how hard it is pulled down.</summary>
        public void Add(Kind kind, Vector3 where, Vector3 going, Color c, float size, float grow, float lasts, float fall = 0f)
        {
            bits[next] = new Bit { Kind = kind, At = where, Going = going, Color = c, Size = size, Grow = grow, Lasts = lasts, Fall = fall, Turn = Any(0f, 6.28f), Spin = Any(-4f, 4f) };
            next = (next + 1) % Most;
        }

        public void Ring(Vector3 where, Color c, float size, float grow, float lasts) => Add(Kind.Ring, where, Vector3.zero, c, size, grow, lasts);

        /// <summary>Sparks that fly off, mostly in one direction.</summary>
        public void Sparks(Vector3 where, Vector3 way, Color c, int many, float fast)
        {
            for (int k = 0; k < many; k++) Add(Kind.Spark, where, way * Any(0.3f, 1f) + Random.insideUnitSphere * fast + Vector3.up * Any(0f, fast * 0.6f), Color.Lerp(c, Color.white, Any(0f, 0.6f)), Any(0.03f, 0.06f), 0.6f, Any(0.25f, 0.7f), 18f);
        }

        public void Dust(Vector3 from, Vector3 to, Color c, int many, float fast)
        {
            for (int k = 0; k < many; k++) Add(Kind.Smoke, Vector3.Lerp(from, to, Any(0f, 1f)), new Vector3(Any(-1f, 1f), Any(0.2f, 1f), Any(-1f, 1f)) * fast, UI.Alpha(c, Any(0.10f, 0.24f)), Any(0.25f, 0.5f), 2.4f, Any(0.5f, 1.1f));
        }

        public void Stars(Vector3 where, Color c, int many, float fast, float up)
        {
            for (int k = 0; k < many; k++) Add(Kind.Star, where + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * fast + Vector3.up * Any(0.4f, 1f) * up, Color.Lerp(c, Color.white, Any(0f, 0.5f)), Any(0.12f, 0.34f), 0.7f, Any(0.6f, 1.6f), 9f);
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref bits[i];
                if (b.Lasts <= 0f) continue;
                if ((b.Age += dt) >= b.Lasts) { b.Lasts = 0f; continue; }
                b.Going.y -= b.Fall * dt;
                if (b.Kind == Kind.Smoke) b.Going *= Mathf.Exp(-2.5f * dt);
                b.At += b.Going * dt;
                b.Turn += b.Spin * dt;
            }
        }

        public void Draw(int player, Camera eye)
        {
            at.Clear(); colors.Clear(); uv.Clear(); kinds.Clear(); tris.Clear();
            Vector3 right = eye.transform.right, up = eye.transform.up, look = eye.transform.forward;
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref bits[i];
                if (b.Lasts <= 0f) continue;
                float u = b.Age / b.Lasts, size = b.Size * Mathf.Lerp(1f, b.Grow, b.Kind == Kind.Ring ? 1f - (1f - u) * (1f - u) : u);
                Vector3 x = right * size, y = up * size;
                if (b.Kind == Kind.Ring) { x = Vector3.right * size; y = Vector3.forward * size; }
                else if (b.Kind == Kind.Spark)
                {
                    var along = b.Going - look * Vector3.Dot(b.Going, look);
                    if (along.sqrMagnitude > 1e-4f) { y = along * 0.035f + along.normalized * size; x = Vector3.Cross(look, along).normalized * size; }
                }
                else if (b.Kind == Kind.Star) { float c = Mathf.Cos(b.Turn), s = Mathf.Sin(b.Turn); Vector3 was = x; x = x * c + y * s; y = y * c - was * s; }
                var color = b.Color;
                color.a *= b.Kind == Kind.Smoke ? Mathf.Min(1f, u * 6f) * (1f - u) : 1f - u * u;
                int first = at.Count;
                for (int k = 0; k < 4; k++)
                {
                    at.Add(b.At + x * corner[k].x + y * corner[k].y);
                    uv.Add(corner[k]); kinds.Add(new Vector2((float)b.Kind, 0f)); colors.Add(color);
                }
                tris.Add(first); tris.Add(first + 1); tris.Add(first + 2); tris.Add(first); tris.Add(first + 2); tris.Add(first + 3);
            }
            var m = meshes[player];
            m.Clear();
            if (at.Count == 0) return;
            m.SetVertices(at); m.SetColors(colors); m.SetUVs(0, uv); m.SetUVs(1, kinds); m.SetTriangles(tris, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            Graphics.DrawMesh(m, Matrix4x4.identity, PushLook.Fx, 0, eye, 0, null, ShadowCastingMode.Off, false);
        }
    }
}
