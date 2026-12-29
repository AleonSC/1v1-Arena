using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Robbers
{
    /// <summary>What is drawn onto the picture rather than being in the house: rings where it was loud, the way a throw goes, beams of light. A mesh that is made anew every frame.</summary>
    public sealed class RobbersMarks
    {
        readonly Mesh mesh = new Mesh { name = "Marks" };
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Vector3> up = new List<Vector3>();
        readonly List<Color32> color = new List<Color32>();
        readonly List<int> turns = new List<int>();
        readonly MeshRenderer body;

        /// <summary>above: walls and furniture don't hide them.</summary>
        public RobbersMarks(Transform parent, bool above)
        {
            var go = new GameObject(above ? "Marks" : "Beams");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            body = go.AddComponent<MeshRenderer>();
            body.sharedMaterial = RobbersLook.Ink(above);
            body.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetVector("_Own", new Vector4(0f, 2f, -1f, 0f));
            body.SetPropertyBlock(block);
            mesh.MarkDynamic();
        }

        public void Begin() { at.Clear(); up.Clear(); color.Clear(); turns.Clear(); }
        public void End()
        {
            mesh.Clear();
            body.enabled = at.Count > 0;
            if (at.Count == 0) return;
            mesh.SetVertices(at); mesh.SetNormals(up); mesh.SetColors(color); mesh.SetTriangles(turns, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        }
        public void Destroy() => Object.Destroy(mesh);

        void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string what)
        {
            int n = at.Count;
            var col = new Color32((byte)RobbersLook.Color(what), 0, 0, 1);
            at.Add(a); at.Add(b); at.Add(c); at.Add(d);
            for (int i = 0; i < 4; i++) { up.Add(Vector3.up); color.Add(col); }
            turns.Add(n); turns.Add(n + 1); turns.Add(n + 2); turns.Add(n); turns.Add(n + 2); turns.Add(n + 3);
            turns.Add(n); turns.Add(n + 2); turns.Add(n + 1); turns.Add(n); turns.Add(n + 3); turns.Add(n + 2);
        }

        /// <summary>Part of a ring on the floor, from 0 to 1 of the way round, clockwise from the north. gaps: how many, or 0.</summary>
        public void Ring(Vector2 mid, float radius, float wide, string what, float part = 1f, int gaps = 0, float turn = 0f, float high = 0.04f)
        {
            int n = Mathf.Max(14, Mathf.RoundToInt(radius * 30f));
            for (int i = 0; i < n * part; i++)
            {
                float a = (float)i / n, b = Mathf.Min(part, (i + 1f) / n);
                if (gaps > 0 && Mathf.Repeat((a + turn) * gaps, 1f) > 0.72f) continue;
                Vector3 P(float t, float r) => new Vector3(mid.x + Mathf.Sin(t * Mathf.PI * 2f) * r, high, mid.y + Mathf.Cos(t * Mathf.PI * 2f) * r);
                // The brush is pressed harder here and there
                float w0 = wide * (1f + 0.25f * Mathf.Sin(a * 19f + radius * 3f)), w1 = wide * (1f + 0.25f * Mathf.Sin(b * 19f + radius * 3f));
                Four(P(a, radius - w0 * 0.5f), P(a, radius + w0 * 0.5f), P(b, radius + w1 * 0.5f), P(b, radius - w1 * 0.5f), what);
            }
        }

        /// <summary>A stroke, as seen from the south and above.</summary>
        public void Line(Vector3 a, Vector3 b, float wide, string what)
        {
            var side = Vector3.Cross(b - a, new Vector3(0f, 0.81f, -0.59f)).normalized * (wide * 0.5f);
            Four(a - side, a + side, b + side, b - side, what);
        }

        /// <summary>A star with so many points, facing whoever looks.</summary>
        public void Star(Vector3 mid, float radius, int points, float turn, string what)
        {
            Vector3 right = Vector3.right, high = new Vector3(0f, 0.59f, 0.81f);
            for (int i = 0; i < points; i++)
            {
                float a = (i + turn) * Mathf.PI * 2f / points, half = Mathf.PI / points;
                Vector3 P(float t, float r) => mid + (right * Mathf.Sin(t) + high * Mathf.Cos(t)) * r;
                Four(mid, P(a - half, radius * 0.22f), P(a, radius), P(a + half, radius * 0.22f), what);
            }
        }
    }
}
