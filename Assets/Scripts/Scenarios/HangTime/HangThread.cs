using UnityEngine;

namespace Hang
{
    /// <summary>A line from here to there, round, that can sag and shiver.</summary>
    public sealed class HangThread
    {
        const int Rings = 26, Round = 6;
        readonly Vector3[] at = new Vector3[Rings * Round];
        readonly Color32[] colors = new Color32[Rings * Round];
        readonly Mesh mesh;
        readonly GameObject go;

        public HangThread(Transform world, Material paint)
        {
            var triangles = new int[(Rings - 1) * Round * 6];
            int n = 0;
            for (int a = 0; a < Rings - 1; a++)
                for (int b = 0; b < Round; b++)
                {
                    int c = (b + 1) % Round, i = a * Round;
                    triangles[n++] = i + b; triangles[n++] = i + c; triangles[n++] = i + Round + b; triangles[n++] = i + c; triangles[n++] = i + Round + c; triangles[n++] = i + Round + b;
                }
            mesh = new Mesh { name = "Line", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertices(at); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            go = new GameObject("Line");
            go.transform.SetParent(world, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            go.SetActive(false);
        }

        public void Destroy() => Object.Destroy(mesh);
        public void Hide() => go.SetActive(false);

        public void Lay(Vector3 from, Vector3 to, float thick, Color color, float now, float shiver = 0f, float sag = 0f)
        {
            go.SetActive(true);
            Vector3 way = (to - from).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(x, way);
            Color32 c = color;
            for (int i = 0; i < Rings; i++)
            {
                float t = i / (Rings - 1f), w = shiver * Mathf.Sin(t * Mathf.PI);
                var p = Vector3.Lerp(from, to, t) + x * (w * Mathf.Sin(t * 22f + now * 50f)) + y * (w * Mathf.Cos(t * 17f + now * 43f));
                p.y -= sag * 4f * t * (1f - t);
                for (int k = 0; k < Round; k++)
                {
                    float a = k * (2f * Mathf.PI / Round);
                    at[i * Round + k] = p + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * thick;
                    colors[i * Round + k] = c;
                }
            }
            mesh.SetVertices(at); mesh.SetColors(colors);
        }
    }
}
