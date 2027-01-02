using UnityEngine;

namespace Hang
{
    /// <summary>Cloth that hangs off somebody: rows of points on threads. The first row is sewn on.</summary>
    public sealed class HangCloth
    {
        const int Often = 3, Tight = 5;

        readonly HangFigure body;
        readonly int bone, cols, rows;
        readonly float thread, taper, drag;
        readonly Vector3[] sewn, sewing, at, was, normals;
        readonly float[] wide;
        readonly Vector3[] round = new Vector3[3];
        readonly Mesh mesh;
        readonly GameObject go;
        bool fresh = true;

        /// <param name="grey">How light it is. tag: 2 for their own colour (see HangPerson.shader).</param>
        public HangCloth(Transform world, string name, HangFigure body, int bone, Vector3[] sewn, int rows, float length, float taper, float drag, float grey, byte tag, Material paint)
        {
            this.body = body; this.bone = bone; this.sewn = sewn; this.rows = rows; this.taper = taper; this.drag = drag;
            cols = sewn.Length; thread = length / (rows - 1);
            sewing = new Vector3[cols]; wide = new float[cols];
            at = new Vector3[cols * rows]; was = new Vector3[at.Length]; normals = new Vector3[at.Length];
            var colors = new Color32[at.Length]; var triangles = new int[(cols - 1) * (rows - 1) * 6];
            byte g = (byte)(grey * 255f);
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(g, g, g, tag);
            int n = 0;
            for (int y = 0; y < rows - 1; y++)
                for (int x = 0; x < cols - 1; x++)
                {
                    int i = y * cols + x;
                    triangles[n++] = i; triangles[n++] = i + 1; triangles[n++] = i + cols; triangles[n++] = i + 1; triangles[n++] = i + cols + 1; triangles[n++] = i + cols;
                }
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }

        public bool Shown { set => go.SetActive(value); }
        public void Destroy() => Object.Destroy(mesh);
        public void Reset() => fresh = true;

        /// <param name="speed">How fast they fly.</param>
        public void Update(Vector3 speed, float dt, float now)
        {
            for (int x = 0; x < cols; x++) sewing[x] = body.Spot(bone, sewn[x]);
            for (int x = 1; x < cols; x++) wide[x] = (sewing[x] - sewing[x - 1]).magnitude;
            if (fresh || (sewing[0] - at[0]).sqrMagnitude > 36f)
            {
                fresh = false;
                for (int i = 0; i < at.Length; i++) at[i] = was[i] = sewing[i % cols] + new Vector3(0f, -0.5f, -0.85f) * (thread * (i / cols));
            }
            if (dt > 0f)
            {
                float h = dt / Often, fast = speed.magnitude;
                round[0] = body.Bone(HangPose.Spine); round[1] = body.Spot(HangPose.Chest, body.Rest(HangPose.Chest) + new Vector3(0f, 0.12f, 0f)); round[2] = body.Bone(HangPose.Hips);
                for (int k = 0; k < Often; k++)
                {
                    for (int x = 0; x < cols; x++) at[x] = Vector3.Lerp(at[x], sewing[x], (k + 1f) / Often);
                    for (int i = cols; i < at.Length; i++)
                    {
                        var v = (at[i] - was[i]) / h;
                        was[i] = at[i];
                        float a = now * 9f + i / cols * 1.1f + i % cols * 0.4f;
                        v += (v * -drag + new Vector3(Mathf.Sin(a) * fast * 0.75f, Mathf.Cos(a * 0.83f) * fast * 0.65f - 9f, 0f)) * h;
                        at[i] += Vector3.ClampMagnitude(v, 60f) * h;
                    }
                    for (int t = 0; t < Tight; t++) Pull();
                }
            }
            for (int i = 0; i < at.Length; i++)
            {
                int x = i % cols, y = i / cols;
                Vector3 across = at[y * cols + Mathf.Min(x + 1, cols - 1)] - at[y * cols + Mathf.Max(x - 1, 0)], along = at[Mathf.Max(y - 1, 0) * cols + x] - at[Mathf.Min(y + 1, rows - 1) * cols + x];
                normals[i] = Vector3.Cross(along, across).normalized; // away from whoever wears it
            }
            mesh.SetVertices(at); mesh.SetNormals(normals);
        }

        void Pull()
        {
            for (int i = cols; i < at.Length; i++)
            {
                int x = i % cols, y = i / cols;
                Link(i - cols, i, thread);
                if (x > 0) Link(i - 1, i, wide[x] * (1f + (taper - 1f) * y / (rows - 1)));
            }
            const float body_ = 0.16f; // they are this thick
            for (int i = cols; i < at.Length; i++)
                for (int b = 0; b < 3; b++)
                {
                    var d = at[i] - round[b];
                    float r = body_ * HangFigure.Scale, l = d.sqrMagnitude;
                    if (l < r * r && l > 1e-6f) { l = Mathf.Sqrt(l); at[i] += d * ((r - l) / l); }
                }
        }

        void Link(int a, int b, float length)
        {
            var d = at[b] - at[a];
            float l = Mathf.Max(1e-4f, d.magnitude);
            d *= (l - length) / l;
            if (a < cols) at[b] -= d; else { d *= 0.5f; at[a] += d; at[b] -= d; }
        }
    }
}
