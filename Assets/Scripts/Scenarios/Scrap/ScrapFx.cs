using UnityEngine;

namespace Scrap
{
    /// <summary>
    /// Sparks, smoke, flames and chips. Each is written down once, when it is born: what becomes of it is worked out in
    /// ScrapAir.shader. And up to four spots that light up whatever is near.
    /// </summary>
    public sealed class ScrapFx
    {
        public const int Spark = 0, Smoke = 1, Fire = 2, Flash = 3, Ring = 4, Chip = 5;
        const int Most = 1800;
        static readonly int flash = Shader.PropertyToID("_ScrapFlash"), flashOf = Shader.PropertyToID("_ScrapFlashOf");

        readonly Vector3[] at = new Vector3[Most * 4], normals = new Vector3[Most * 4];
        readonly Color32[] colors = new Color32[Most * 4];
        readonly Vector4[] uv = new Vector4[Most * 4], move = new Vector4[Most * 4], more = new Vector4[Most * 4];
        readonly Mesh mesh;
        readonly Material material;
        readonly Vector4[] where = new Vector4[4], of = new Vector4[4];
        readonly float[] left = new float[4], lasts = new float[4], bright = new float[4];
        int next;
        bool dirty;

        /// <summary>Seconds, as the shaders know them.</summary>
        public float Now { get; private set; } = 1f;

        public ScrapFx(Transform parent)
        {
            mesh = new Mesh { name = "Sparks", hideFlags = HideFlags.DontUnloadUnusedAsset };
            mesh.MarkDynamic();
            var triangles = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                for (int k = 0; k < 4; k++) { uv[v + k] = new Vector4(0f, 0f, 0f, 0.001f); move[v + k] = new Vector4(0f, 0f, 0f, -100f); }
            }
            Write();
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            material = Shop.Air(10);
            Shop.Hang(parent, "Sparks", mesh, material, false);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(material); }

        void Write() { mesh.SetVertices(at); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0, uv); mesh.SetUVs(1, move); mesh.SetUVs(2, more); }

        public void Add(int kind, Vector3 p, Vector3 vel, Color c, float size, float life, float gravity = 0f, float drag = 0f, Vector3 normal = default, float late = 0f)
        {
            int v = next * 4;
            next = (next + 1) % Most;
            float seed = Random.value;
            for (int k = 0; k < 4; k++)
            {
                at[v + k] = p; normals[v + k] = normal; colors[v + k] = c;
                uv[v + k] = new Vector4(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f, size, life);
                move[v + k] = new Vector4(vel.x, vel.y, vel.z, Now + late);
                more[v + k] = new Vector4(kind, gravity, drag, seed);
            }
            dirty = true;
        }

        /// <summary>A light that goes out again.</summary>
        public void Light(Vector3 p, Color c, float strength, float life)
        {
            int k = 0;
            for (int i = 1; i < 4; i++) if (left[i] * bright[i] < left[k] * bright[k]) k = i;
            for (int i = 0; i < 4; i++) if (left[i] > 0f && (new Vector3(where[i].x, where[i].y, where[i].z) - p).sqrMagnitude < 0.09f) k = i;
            where[k] = new Vector4(p.x, p.y, p.z, 0f); of[k] = c; left[k] = lasts[k] = life; bright[k] = strength;
        }

        public void Sparks(Vector3 p, Vector3 way, int n, float speed, Color c, float size = 0.004f)
        {
            for (int i = 0; i < n; i++)
            {
                float fast = Random.value;
                Vector3 v = (way.normalized * Random.Range(0.4f, 1.1f) + Random.insideUnitSphere * 0.75f) * (speed * (0.25f + 0.75f * fast * fast));
                Add(Spark, p, v, Color.Lerp(c, Color.white, Random.value * 0.5f), size * Random.Range(0.7f, 1.5f), Random.Range(0.25f, 0.95f), 7f, 0.9f);
            }
        }

        public void Puff(Vector3 p, Vector3 vel, Color c, float size, float life, int n = 1)
        {
            for (int i = 0; i < n; i++) Add(Smoke, p + Random.insideUnitSphere * size * 0.3f, vel + Random.insideUnitSphere * 0.35f, c, size * Random.Range(0.7f, 1.3f), life * Random.Range(0.7f, 1.2f), -0.25f, 1.6f);
        }

        public void Update(float dt)
        {
            Now += dt;
            for (int i = 0; i < 4; i++) { left[i] = Mathf.Max(0f, left[i] - dt); float k = lasts[i] > 0f ? left[i] / lasts[i] : 0f; where[i].w = bright[i] * k * k; }
            Shader.SetGlobalVectorArray(flash, where); Shader.SetGlobalVectorArray(flashOf, of);
            if (!dirty) return;
            dirty = false;
            Write();
        }
    }
}
