using UnityEngine;

namespace Skate
{
    /// <summary>The two ends of a skater's scarf, streaming behind them: two strings of points that the wind drags at.</summary>
    public sealed class SkateScarf
    {
        const int Points = 9, Tails = 2;
        const float Each = 0.078f, Wide = 0.052f;

        readonly Vector3[,] at = new Vector3[Tails, Points], before = new Vector3[Tails, Points];
        readonly Mesh mesh;
        readonly Renderer look;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3[] verts = new Vector3[Tails * Points * 2], normals = new Vector3[Tails * Points * 2];
        readonly Color color;
        float time;
        bool there;

        public SkateScarf(Transform parent, Color color)
        {
            this.color = color;
            var go = new GameObject("Scarf");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Scarf", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            var colors = new Color[verts.Length];
            var marks = new Vector2[verts.Length];
            var tris = new int[Tails * (Points - 1) * 6];
            for (int t = 0, k = 0; t < Tails; t++)
                for (int i = 0; i < Points; i++)
                {
                    int v = (t * Points + i) * 2;
                    bool stripe = i == Points - 2 || i == Points - 4;
                    // Alpha is how shiny it is: wool. u: takes the skater's colour.
                    colors[v] = colors[v + 1] = stripe ? new Color(0.93f, 0.94f, 0.93f, 0.02f) : new Color(1f, 1f, 1f, 0.02f);
                    marks[v] = marks[v + 1] = new Vector2(stripe ? 0f : 1f, 0f);
                    if (i == Points - 1) continue;
                    tris[k++] = v; tris[k++] = v + 2; tris[k++] = v + 1; tris[k++] = v + 1; tris[k++] = v + 2; tris[k++] = v + 3;
                }
            mesh.vertices = verts; mesh.normals = normals; mesh.colors = colors; mesh.uv = marks; mesh.triangles = tris;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            look = go.AddComponent<MeshRenderer>();
            look.sharedMaterials = SkateLook.SuitBoth;
            SkateLook.Plain(look);
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        /// <summary>neck: where it comes from, on the back of the neck. back: out of the back there. going: how fast the skater goes.</summary>
        public void Update(Vector3 neck, Vector3 back, Vector3 right, Vector3 going, float s, float x, float dt)
        {
            if (!there || (at[0, 0] - neck).sqrMagnitude > 9f)
            {
                there = true;
                for (int t = 0; t < Tails; t++) for (int i = 0; i < Points; i++) at[t, i] = before[t, i] = neck + (back * 0.7f + Vector3.down).normalized * (Each * i);
            }
            time += dt;
            float fast = going.magnitude;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.009f), 1, 12);
            float h = dt / steps;
            if (h > 1e-5f)
                for (int n = 0; n < steps; n++)
                    for (int t = 0; t < Tails; t++)
                    {
                        Vector3 pin = neck + right * ((t * 2 - 1) * 0.045f) + back * 0.02f + going * (-dt + h * (n + 1));
                        for (int i = 1; i < Points; i++)
                        {
                            Vector3 p = at[t, i], v = (p - before[t, i]) / h;
                            float a = time * (7f + fast * 0.9f) - i * 0.85f + t * 2.1f;
                            Vector3 gust = right * Mathf.Sin(a) * (0.9f + fast * 0.13f) + Vector3.up * Mathf.Sin(a * 0.77f + 1f) * (0.4f + fast * 0.10f);
                            v += Vector3.down * 9.8f * h;
                            v += (gust - v) * (1f - Mathf.Exp(-(1.6f + 0.25f * (gust - v).magnitude) * h)); // the air stands still, but for its gusts
                            before[t, i] = p;
                            at[t, i] = p + v * h;
                        }
                        at[t, 0] = before[t, 0] = pin;
                        for (int k = 0; k < 4; k++)
                            for (int i = 1; i < Points; i++)
                            {
                                Vector3 d = at[t, i] - at[t, i - 1];
                                float far = d.magnitude, off = (far - Each) / Mathf.Max(far, 1e-5f);
                                if (i == 1) at[t, i] -= d * off; else { at[t, i] -= d * off * 0.5f; at[t, i - 1] += d * off * 0.5f; }
                                // Not into their back.
                                float into = Vector3.Dot(at[t, i] - neck, back) - 0.02f;
                                if (into < 0f && i < 6) at[t, i] -= back * into;
                            }
                    }
            for (int t = 0; t < Tails; t++)
                for (int i = 0; i < Points; i++)
                {
                    int v = (t * Points + i) * 2;
                    Vector3 way = (at[t, Mathf.Min(i + 1, Points - 1)] - at[t, Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 side = Vector3.Cross(way, Vector3.up);
                    side = side.sqrMagnitude < 0.05f ? right : side.normalized;
                    if (Vector3.Dot(side, right) < 0f) side = -side;
                    side = Vector3.Slerp(right, side, 0.6f);
                    side = Quaternion.AngleAxis(18f * Mathf.Sin(time * 5f - i * 0.6f + t), way) * side;
                    verts[v] = at[t, i] - side * Wide; verts[v + 1] = at[t, i] + side * Wide;
                    normals[v] = normals[v + 1] = Vector3.Cross(side, way).normalized;
                }
            mesh.vertices = verts; mesh.normals = normals;
            mesh.bounds = new Bounds(new Vector3(neck.x, 0f, neck.z), Vector3.one * 6f);
            SkateLook.Place(block, color, s, x, SkateLook.Racer);
            look.SetPropertyBlock(block);
        }
    }
}
