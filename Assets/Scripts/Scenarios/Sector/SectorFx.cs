using UnityEngine;

namespace Sector
{
    /// <summary>Everything that is only light and gone again in a moment: rain, sparks, arcs, beams. Bands and squares that look at the camera, all in one mesh that is made anew for every picture.</summary>
    public sealed class SectorFx
    {
        const int Most = 1100;
        readonly Vector3[] at = new Vector3[Most * 4];
        readonly Color32[] colors = new Color32[Most * 4];
        readonly Vector4[] uv = new Vector4[Most * 4];
        readonly Mesh mesh;
        Vector3 eye, right, up;
        int n, before;

        public SectorFx(Transform world, Material glow)
        {
            mesh = new Mesh { name = "Lights", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            var t = new int[Most * 6];
            for (int i = 0; i < Most; i++) { int v = i * 4, k = i * 6; t[k] = v; t[k + 1] = v + 1; t[k + 2] = v + 2; t[k + 3] = v; t[k + 4] = v + 2; t[k + 5] = v + 3; }
            mesh.SetVertices(at); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            SectorThing.Part(world, "Lights", mesh, glow);
        }

        public void Destroy() => Object.Destroy(mesh);

        public void Begin(Vector3 eye, Quaternion look) { this.eye = eye; right = look * Vector3.right; up = look * Vector3.up; n = 0; }

        public void End()
        {
            for (int i = n; i < before; i++) for (int k = 0; k < 4; k++) at[i * 4 + k] = Vector3.zero;
            before = n;
            mesh.SetVertices(at); mesh.SetColors(colors); mesh.SetUVs(0, uv);
        }

        void Put(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 paint, float kind, float number)
        {
            if (n >= Most || paint.a == 0) return;
            int v = n++ * 4;
            at[v] = a; at[v + 1] = b; at[v + 2] = c; at[v + 3] = d;
            for (int k = 0; k < 4; k++) { colors[v + k] = paint; uv[v + k] = new Vector4(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f, kind, number); }
        }

        static Color32 Paint(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        public void Spot(Vector3 p, float r, Color c, float a) { Vector3 x = right * r, y = up * r; Put(p - x - y, p - x + y, p + x + y, p + x - y, Paint(c, a), 1f, 0f); }
        /// <param name="wide">How much of its radius the line takes.</param>
        public void Hoop(Vector3 p, float r, float wide, Color c, float a) { Vector3 x = right * r, y = up * r; Put(p - x - y, p - x + y, p + x + y, p + x - y, Paint(c, a), 2f, Mathf.Clamp(wide, 0.01f, 0.45f)); }
        public void Splinter(Vector3 p, Vector3 way, float r, float turn, Color c, float a)
        {
            Vector3 x = (right * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * r, y = (up * Mathf.Cos(turn) - right * Mathf.Sin(turn)) * (r * 0.55f), z = Vector3.ClampMagnitude(way * 0.035f, r * 3f);
            Put(p - x - z, p + y, p + x + z, p - y, Paint(c, a), 0f, 0f);
        }

        public void Line(Vector3 a, Vector3 b, float wide, Color c, float alpha, float ends = 1f)
        {
            Vector3 w = Vector3.Cross(b - a, (a + b) * 0.5f - eye).normalized * wide;
            Put(a - w * ends, b - w, b + w, a + w * ends, Paint(c, alpha), 0f, 0f);
        }
        /// <summary>The same with light round it.</summary>
        public void Beam(Vector3 a, Vector3 b, float wide, Color c, float alpha)
        {
            Line(a, b, wide * 3.4f, c, alpha * 0.2f); Line(a, b, wide * 1.7f, c, alpha * 0.45f); Line(a, b, wide * 0.6f, SectorLook.White, alpha);
        }

        /// <summary>An arc from here to there that jumps about.</summary>
        public void Arc(Vector3 a, Vector3 b, float wild, float wide, Color c, float alpha, int seed, int parts = 9)
        {
            Vector3 last = a, x = Vector3.Cross(b - a, eye - a).normalized, y = Vector3.Cross(b - a, x).normalized;
            float N(int k) { float v = Mathf.Sin(seed * 78.233f + k * 37.719f) * 43758.547f; return (v - Mathf.Floor(v)) * 2f - 1f; }
            for (int i = 1; i <= parts; i++)
            {
                float t = (float)i / parts, w = wild * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)));
                var p = Vector3.Lerp(a, b, t) + x * (N(i) * w) + y * (N(i + 40) * w * 0.6f);
                Line(last, p, wide * 3.2f, c, alpha * 0.32f); Line(last, p, wide, Color.Lerp(c, SectorLook.White, 0.6f), alpha);
                if (i % 3 == 1 && wild > 0.12f && i < parts) { var q = p + (x * N(i + 80) + y * N(i + 120) + (b - a).normalized * 0.5f) * (wild * 1.3f); Line(p, q, wide * 0.6f, c, alpha * 0.8f); }
                last = p;
            }
        }
    }
}
