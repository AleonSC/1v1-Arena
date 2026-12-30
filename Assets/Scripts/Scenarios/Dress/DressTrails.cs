using System.Collections.Generic;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// What is drawn anew every picture out of light: one single trail behind each hand and foot, and the sparks of blows. All of it is one
    /// mesh, drawn a second time for the floor.
    /// </summary>
    public sealed class DressTrails
    {
        const int Limbs = 8, Along = 30, Sparks = 420, Points = Limbs * Along * 2 + Sparks * 4;
        const float Life = 0.34f;

        struct Was { public Vector3 At; public float Age, Glow; }
        struct Spark { public Vector3 At, Speed; public Vector4 Color; public float Age, Life, Size, Fall; }

        readonly List<Was>[] trails = new List<Was>[Limbs];
        readonly Spark[] sparks = new Spark[Sparks];
        readonly Vector3[] at = new Vector3[Points];
        readonly Vector4[] uv = new Vector4[Points], colors = new Vector4[Points];
        readonly Mesh mesh;
        int next;

        public DressTrails(Transform parent, Material air, Material floor)
        {
            for (int i = 0; i < Limbs; i++) trails[i] = new List<Was>(48);
            var triangles = new List<int>();
            for (int t = 0; t < Limbs; t++) for (int i = 0; i < Along - 1; i++) { int a = (t * Along + i) * 2; triangles.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
            for (int i = 0; i < Sparks; i++)
            {
                int a = Limbs * Along * 2 + i * 4;
                triangles.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 });
                uv[a] = new Vector4(0f, 0f, 0f, 5f); uv[a + 1] = new Vector4(1f, 0f, 0f, 5f); uv[a + 2] = new Vector4(1f, 1f, 0f, 5f); uv[a + 3] = new Vector4(0f, 1f, 0f, 5f);
            }
            mesh = DressLook.New("Trails");
            mesh.MarkDynamic();
            mesh.SetVertices(at); mesh.SetUVs(0, uv); mesh.SetUVs(1, colors); mesh.SetTriangles(triangles, 0);
            mesh.bounds = DressLook.Everywhere;
            DressLook.Put(parent, "Trails", mesh, air);
            DressLook.Put(parent, "Trails in the floor", mesh, floor);
        }

        public void Destroy() => Object.Destroy(mesh);

        public void Clear() { foreach (var t in trails) t.Clear(); for (int i = 0; i < Sparks; i++) sparks[i].Life = 0f; }

        public void Add(Vector3 from, Vector3 color, int many, float speed, Vector3 way = default, float along = 0f, float up = 0f, float wide = 0.1f, float life = 0.6f, float size = 0.026f, float fall = 5f)
        {
            for (int i = 0; i < many; i++)
            {
                var v = Random.onUnitSphere * (speed * (0.3f + Random.value)) + way * (along * Random.value);
                if (up > 0f) v.y = Mathf.Abs(v.y) * up;
                sparks[next = (next + 1) % Sparks] = new Spark
                {
                    At = from + new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f) * wide, Speed = v, Life = life * (0.5f + Random.value * 0.8f), Size = size * (0.5f + Random.value), Fall = fall,
                    Color = Vector3.Lerp(color, Vector3.one, Random.value * 0.4f) * (1.6f + Random.value * 2f),
                };
            }
        }

        static float Curve(float a, float b, float c, float d, float f) => 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);

        static Vector3 On(List<Was> h, float k)
        {
            int n = h.Count, i = Mathf.Clamp(Mathf.FloorToInt(k), 0, n - 1);
            float f = k - i;
            Vector3 a = h[Mathf.Max(0, i - 1)].At, b = h[i].At, c = h[Mathf.Min(n - 1, i + 1)].At, d = h[Mathf.Min(n - 1, i + 2)].At;
            return new Vector3(Curve(a.x, b.x, c.x, d.x, f), Curve(a.y, b.y, c.y, d.y, f), Curve(a.z, b.z, c.z, d.z, f));
        }

        /// <param name="acts">Whether each hand and foot is what is being struck or dodged with: then its trail is brighter.</param>
        /// <param name="dt">Seconds in the fight; real: seconds.</param>
        public void Draw(DressMan[] men, bool[] acts, Camera camera, float dt, float real)
        {
            Vector3 eye = camera.transform.position, right = camera.transform.right, up = camera.transform.up;
            for (int t = 0; t < Limbs; t++)
            {
                var m = men[t >> 2];
                var h = trails[t];
                int limb = t & 3;
                var tip = limb < 2 ? m.Bones.Hands[limb] : m.Bones.Toes[limb - 2];
                int old = 0;
                for (int i = 0; i < h.Count; i++) { var w = h[i]; w.Age += dt + real * 0.15f; h[i] = w; if (w.Age > Life) old = i + 1; }
                if (old > 0) h.RemoveRange(0, old);
                if (m.Seen && (h.Count == 0 || dt > 0f))
                {
                    float far = h.Count > 0 ? (tip - h[h.Count - 1].At).magnitude : 0f, speed = h.Count > 0 && dt > 0f ? far / dt : 0f, before = h.Count > 0 ? h[h.Count - 1].Glow : 0f;
                    if (far > 1.2f) h.Clear();
                    float glow = Mathf.Clamp01((speed - (acts[t] ? 1.6f : 3.2f)) / (acts[t] ? 3.5f : 6f)) * (acts[t] ? 1f : 0.75f);
                    h.Add(new Was { At = tip, Glow = Mathf.Lerp(before, glow, glow > before ? 0.7f : 0.35f) });
                    if (h.Count > 40) h.RemoveAt(0);
                }
                Band(t * Along * 2, h, tip, m.Glow, limb < 2 ? 0.024f : 0.032f, eye);
            }

            for (int i = 0; i < Sparks; i++)
            {
                int v = Limbs * Along * 2 + i * 4;
                ref var s = ref sparks[i];
                if (s.Life <= 0f) { at[v] = at[v + 1] = at[v + 2] = at[v + 3] = Vector3.zero; continue; }
                if ((s.Age += dt + real * 0.1f) >= s.Life) s.Life = 0f;
                s.Speed.y -= s.Fall * dt;
                s.Speed *= Mathf.Exp(-2.6f * dt);
                s.At += s.Speed * dt;
                if (s.At.y < 0.02f && s.Fall > 0f) { s.At.y = 0.02f; s.Speed.y *= -0.4f; }
                float near = Mathf.Min(1f, (s.At - eye).magnitude / 3.4f), wide = s.Life > 0f ? s.Size * (1f - s.Age / s.Life) * near * near * 0.6f : 0f;
                Vector3 a = right * wide, b = up * wide;
                at[v] = s.At - a - b; at[v + 1] = s.At + a - b; at[v + 2] = s.At + a + b; at[v + 3] = s.At - a + b;
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = s.Color;
            }
            mesh.SetVertices(at); mesh.SetUVs(0, uv); mesh.SetUVs(1, colors);
        }

        void Band(int v, List<Was> h, Vector3 tip, Vector3 color, float wide, Vector3 eye)
        {
            int n = h.Count;
            for (int i = 0; i < Along; i++, v += 2)
            {
                colors[v] = colors[v + 1] = color;
                if (n < 3) { at[v] = at[v + 1] = tip; uv[v] = uv[v + 1] = new Vector4(0f, 0f, 0f, 4f); continue; }
                float k = (float)i / (Along - 1) * (n - 1);
                var p = On(h, k);
                var way = On(h, Mathf.Min(n - 1, k + 0.3f)) - p;
                if (way.sqrMagnitude < 0.000000001f) way = p - On(h, Mathf.Max(0f, k - 0.3f));
                int j = Mathf.Clamp(Mathf.FloorToInt(k), 0, n - 1), l = Mathf.Min(n - 1, j + 1);
                float age = Mathf.Lerp(h[j].Age, h[l].Age, k - j) / Life, glow = Mathf.Lerp(h[j].Glow, h[l].Glow, k - j) * Mathf.Pow(Mathf.Clamp01(1f - age), 1.3f) * 1.25f;
                var side = Vector3.Cross(way, eye - p).normalized * (wide * (1f - age * 0.8f));
                at[v] = p - side; at[v + 1] = p + side;
                uv[v] = new Vector4(-1f, glow, 0f, 4f); uv[v + 1] = new Vector4(1f, glow, 0f, 4f);
            }
        }
    }
}
