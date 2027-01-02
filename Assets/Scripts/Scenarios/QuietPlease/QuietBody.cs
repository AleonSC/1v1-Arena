using UnityEngine;

namespace Quiet
{
    /// <summary>Somebody who can be anywhere between two poses, and what throws their shadow.</summary>
    public sealed class QuietBody
    {
        public readonly GameObject Thing;
        readonly QuietModel model;
        readonly Mesh mesh;
        readonly Material paint;
        readonly Vector3[] at, normals;
        readonly Vector4[] from, to;

        public QuietBody(Transform world, string name, QuietModel model, Material paint, int me)
        {
            this.model = model; this.paint = paint;
            paint.SetFloat("_Me", me);
            at = (Vector3[])model.At[0].Clone(); normals = (Vector3[])model.Normals[0].Clone();
            from = (Vector4[])model.From[0].Clone(); to = (Vector4[])model.To[0].Clone();
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetColors(model.Greys);
            mesh.SetUVs(0, Fours(model.At[0])); mesh.SetUVs(1, Fours(model.Normals[0]));
            mesh.SetTriangles(model.Triangles, 0);
            mesh.bounds = new Bounds(Vector3.up * 1.5f, Vector3.one * 5f);
            Thing = new GameObject(name);
            Thing.transform.SetParent(world, false);
            Thing.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = Thing.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static Vector4[] Fours(Vector3[] v) { var f = new Vector4[v.Length]; for (int i = 0; i < v.Length; i++) f[i] = v[i]; return f; }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(paint); }

        /// <summary>From pose a this far towards b. soft: how much of the way there in this frame, 0 to 1.</summary>
        public void Pose(int a, int b, float way, float soft)
        {
            Vector3[] p = model.At[a], q = model.At[b], n = model.Normals[a], m = model.Normals[b];
            for (int i = 0; i < at.Length; i++)
            {
                at[i].x += (p[i].x + (q[i].x - p[i].x) * way - at[i].x) * soft; at[i].y += (p[i].y + (q[i].y - p[i].y) * way - at[i].y) * soft; at[i].z += (p[i].z + (q[i].z - p[i].z) * way - at[i].z) * soft;
                normals[i].x += (n[i].x + (m[i].x - n[i].x) * way - normals[i].x) * soft; normals[i].y += (n[i].y + (m[i].y - n[i].y) * way - normals[i].y) * soft; normals[i].z += (n[i].z + (m[i].z - n[i].z) * way - normals[i].z) * soft;
            }
            mesh.SetVertices(at); mesh.SetNormals(normals);
            mesh.bounds = new Bounds(Vector3.up * 1.5f, Vector3.one * 5f);
            for (int i = 0; i < from.Length; i++)
            {
                from[i] += (Vector4.Lerp(model.From[a][i], model.From[b][i], way) + from[i] * -1f) * soft;
                to[i] += (Vector4.Lerp(model.To[a][i], model.To[b][i], way) + to[i] * -1f) * soft;
            }
        }

        /// <summary>Writes their rods down where they stand now.</summary>
        public void Rods(Vector4[] a, Vector4[] b, int first)
        {
            var t = Thing.transform;
            float size = t.localScale.x;
            for (int i = 0; i < from.Length; i++)
            {
                Vector3 p = t.localPosition + t.localRotation * ((Vector3)from[i] * size), q = t.localPosition + t.localRotation * ((Vector3)to[i] * size);
                a[first + i] = new Vector4(p.x, p.y, p.z, from[i].w * size); b[first + i] = new Vector4(q.x, q.y, q.z, to[i].w * size);
            }
        }
    }
}
