using Fold.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fold
{
    /// <summary>
    /// The air, made visible: streaks that drift with the real wind of Sim/Wind.cs, the trails of the planes, steam, dust and paper.
    /// One mesh, filled anew for every picture; FoldGlow.shader turns it towards each camera.
    /// </summary>
    public sealed class FoldAir
    {
        public const int Soft = 0, Streak = 1, Trail = 2, Steam = 3, Ring = 4, Dot = 5;
        const int Max = 7000, Winds = 70, Steps = 12, MaxBits = 500;

        struct Bit
        {
            public Vector3 At, Vel;
            public float Left, For, Size, Grow, Full, Falls, Drag, Seed;
            public Color Color;
            public int Kind;
            public bool Drifts;
        }

        sealed class Wisp { public readonly Vector3[] Path = new Vector3[Steps]; public int Count, Who; public float Age, For, Clock, Warm; }

        readonly Mesh mesh = new Mesh { name = "Updraft air", hideFlags = HideFlags.DontSave };
        readonly Vector3[] at = new Vector3[Max * 4];
        readonly Color[] color = new Color[Max * 4];
        readonly Vector4[] uv = new Vector4[Max * 4], axis = new Vector4[Max * 4];
        readonly int[] tris = new int[Max * 6];
        readonly Bit[] bits = new Bit[MaxBits];
        readonly Wisp[] wisps = new Wisp[Winds];
        int n, thrown;

        public FoldAir(Transform parent)
        {
            mesh.MarkDynamic();
            FoldLook.Put("Air", parent, mesh, FoldLook.Get("Glow"));
            for (int i = 0; i < Winds; i++) wisps[i] = new Wisp();
            for (int q = 0; q < Max; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
        }

        public void Destroy() => Object.Destroy(mesh);
        public void Begin() => n = 0;

        void Corner(int k, Vector3 p, Color c, float full, float u, float v, int kind, float seed, Vector3 way, float wide)
        {
            int i = n * 4 + k;
            at[i] = p;
            color[i] = new Color(c.r, c.g, c.b, full);
            uv[i] = new Vector4(u, v, kind, seed);
            axis[i] = new Vector4(way.x, way.y, way.z, wide);
        }

        /// <summary>A round thing that faces the camera, or lies flat if it is a ring.</summary>
        public void Point(Vector3 p, float size, Color c, float full, int kind = Soft, float seed = 0f)
        {
            if (n >= Max || full < 0.004f) return;
            Corner(0, p, c, full, -1f, -1f, kind, seed, default, size); Corner(1, p, c, full, -1f, 1f, kind, seed, default, size);
            Corner(2, p, c, full, 1f, 1f, kind, seed, default, size); Corner(3, p, c, full, 1f, -1f, kind, seed, default, size);
            n++;
        }

        /// <summary>One piece of a ribbon. v: how far along a streak each end is, -1 to 1.</summary>
        public void Line(Vector3 a, Vector3 b, Vector3 wayA, Vector3 wayB, float wideA, float wideB, Color c, float fullA, float fullB, int kind = Trail, float vA = 0f, float vB = 0f)
        {
            if (n >= Max || (fullA < 0.004f && fullB < 0.004f)) return;
            Corner(0, a, c, fullA, -1f, vA, kind, 0f, wayA, wideA); Corner(1, b, c, fullB, -1f, vB, kind, 0f, wayB, wideB);
            Corner(2, b, c, fullB, 1f, vB, kind, 0f, wayB, wideB); Corner(3, a, c, fullA, 1f, vA, kind, 0f, wayA, wideA);
            n++;
        }

        public void Puff(Vector3 p, Vector3 vel, float size, float grow, float seconds, Color c, float full, int kind = Soft, float falls = 0f, float drag = 1f, bool drifts = false) => bits[thrown++ % MaxBits] = new Bit
        {
            At = p, Vel = vel, Size = size, Grow = grow, For = seconds, Left = seconds, Color = c, Full = full, Kind = kind, Falls = falls, Drag = drag, Drifts = drifts, Seed = Random.value,
        };

        /// <summary>Moves on what was thrown up. What drifts goes where the wind goes.</summary>
        public void Fly(Wind wind, float windTime, float dt)
        {
            for (int i = 0; i < MaxBits; i++)
            {
                ref var b = ref bits[i];
                if (b.Left <= 0f) continue;
                b.Left -= dt;
                if (b.Left <= 0f) continue;
                Vector3 to = b.Drifts && wind.Ready ? wind.Feel(b.At, windTime).Move * Rules.Pace : Vector3.zero;
                b.Vel += (to - b.Vel) * Mathf.Min(1f, b.Drag * dt) + Vector3.down * (b.Falls * dt);
                b.At += b.Vel * dt;
                b.Size += b.Grow * dt;
                float left = b.Left / b.For;
                Point(b.At, b.Size, b.Color, b.Full * Mathf.Clamp01(left * 2.5f) * Mathf.Clamp01((1f - left) * 12f), b.Kind, b.Seed);
            }
        }

        /// <summary>The wind around where each camera looks. eyes: the cameras in use.</summary>
        public void Blow(Wind wind, float windTime, Camera[] eyes, int count, float near, float reach, float strength, float dt)
        {
            if (count == 0 || !wind.Ready) return;
            for (int i = 0; i < Winds; i++)
            {
                var w = wisps[i];
                if (w.Count == 0 || w.Age > w.For || w.Who >= count)
                {
                    w.Who = i % count;
                    var eye = eyes[w.Who];
                    float far = Mathf.Lerp(near, reach, Random.value * Random.value * 0.6f + Random.value * 0.4f), high = Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = high * eye.aspect;
                    var t = eye.transform;
                    var p = t.position + t.forward * far + t.right * (far * wide * Random.Range(-1.1f, 1.1f)) + t.up * (far * high * Random.Range(-1f, 1f));
                    w.Count = 0; w.Age = 0f; w.For = Random.Range(1.8f, 3.4f); w.Clock = 0f; w.Warm = 0f;
                    if (p.y < 0.5f || Inside(wind.City, p)) { w.Count = 0; continue; }
                    w.Path[w.Count++] = p;
                }
                w.Age += dt; w.Clock += dt;
                var head = w.Path[w.Count - 1];
                var move = wind.Feel(head, windTime).Move * Rules.Pace;
                w.Warm = Mathf.Lerp(w.Warm, Mathf.InverseLerp(1.5f, 6f, move.y), dt * 4f);
                head += move * dt;
                if (w.Clock > 0.12f)
                {
                    w.Clock = 0f;
                    if (w.Count == Steps) System.Array.Copy(w.Path, 1, w.Path, 0, Steps - 1); else w.Count++;
                }
                if (w.Count == 1) w.Count = 2;
                w.Path[w.Count - 1] = head;
                float speed = move.magnitude, full = strength * Mathf.Clamp01(w.Age * 2f) * Mathf.Clamp01((w.For - w.Age) * 2f) * Mathf.Clamp01(speed * 0.35f) * (0.11f + 0.40f * w.Warm);
                var c = Color.Lerp(new Color(1f, 0.97f, 0.93f), new Color(1f, 0.62f, 0.28f), w.Warm);
                float size = 0.020f + 0.0022f * Vector3.Distance(head, eyes[w.Who].transform.position); // broad and faint: thin bright lines would be rain
                Vector3 way = w.Path[1] - w.Path[0];
                for (int k = 1; k < w.Count; k++)
                {
                    Vector3 a = w.Path[k - 1], b = w.Path[k], next = k + 1 < w.Count ? w.Path[k + 1] - a : b - a;
                    if (next.sqrMagnitude < 1e-6f) next = way;
                    float from = (k - 1f) / (w.Count - 1f), to = k / (w.Count - 1f);
                    if (way.sqrMagnitude > 1e-8f && next.sqrMagnitude > 1e-8f) Line(a, b, way, next, size * from, size * to, c, full * from, full * to);
                    way = next;
                }
            }
        }

        static bool Inside(City city, Vector3 p)
        {
            foreach (int i in city.Near(p.x, p.z)) { var b = city.Blocks[i]; if (p.y < b.Max.y && b.Over(p.x, p.z, 0.3f)) return true; }
            return false;
        }

        public void End()
        {
            mesh.Clear(true);
            if (n == 0) return;
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(at, 0, n * 4, quick);
            mesh.SetColors(color, 0, n * 4, quick);
            mesh.SetUVs(0, uv, 0, n * 4, quick);
            mesh.SetUVs(1, axis, 0, n * 4, quick);
            mesh.SetIndices(tris, 0, n * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 6000f);
        }
    }
}
