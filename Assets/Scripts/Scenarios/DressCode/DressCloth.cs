using System.Collections.Generic;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// The loose cloth of a robe: nets of points on strings, held along their top row by one bone, that fall over the legs. Not part of the
    /// rules: each machine lets it swing for itself.
    /// </summary>
    public sealed class DressCloth
    {
        const float Step = 1f / 90f;
        struct String { public int A, B; public float Long, Tight; }

        readonly DressLook.Panel[] panels;
        readonly int[] from;
        readonly Vector3[] rest, at, before, want, held;
        readonly float[] deep;
        readonly bool[] pinned;
        readonly String[] strings;
        readonly Vector3[] normals;
        readonly int[] triangles;
        readonly float hem;
        readonly (Vector3 A, Vector3 B, float R1, float R2)[] legs = new (Vector3, Vector3, float, float)[5];
        float left;
        bool fresh = true;

        public readonly Mesh Mesh;

        public DressCloth(int robe)
        {
            panels = DressLook.Loose[robe]; hem = DressLook.Robes[robe].Hem;
            from = new int[panels.Length + 1];
            for (int i = 0; i < panels.Length; i++) from[i + 1] = from[i] + panels[i].Rest.Length;
            int n = from[panels.Length];
            rest = new Vector3[n]; at = new Vector3[n]; before = new Vector3[n]; want = new Vector3[n]; held = new Vector3[n]; normals = new Vector3[n];
            deep = new float[n]; pinned = new bool[n];
            var uv = new Vector4[n]; var own = new Vector4[n];
            var all = new List<String>(); var corners = new List<int>();
            for (int k = 0; k < panels.Length; k++)
            {
                var p = panels[k];
                int wide = p.Across + 1, o = from[k];
                int Id(int i, int j) => o + j * wide + i;
                System.Array.Copy(p.Rest, 0, rest, o, p.Rest.Length);
                void Tie(int a, int b, float tight) => all.Add(new String { A = a, B = b, Long = (rest[a] - rest[b]).magnitude, Tight = tight });
                for (int j = 0; j <= p.Down; j++)
                    for (int i = 0; i < wide; i++)
                    {
                        int q = Id(i, j);
                        pinned[q] = j == 0;
                        if (j > 0) deep[q] = deep[q - wide] + (rest[q] - rest[q - wide]).magnitude;
                        float u = (float)i / p.Across, v = 1f - (float)j / p.Down;
                        uv[q] = new Vector4(Mathf.Lerp(p.Uv.x, p.Uv.z, u), Mathf.Lerp(p.Uv.y, p.Uv.w, v), 0f, 0f);
                        own[q] = new Vector4(u, v, p.Cells.x, p.Cells.y);
                        if (j < p.Down) Tie(q, Id(i, j + 1), 1f);
                        if (i < p.Across && j > 0) Tie(q, Id(i + 1, j), 1f);
                        if (i < p.Across && j < p.Down) { Tie(q, Id(i + 1, j + 1), 0.6f); Tie(Id(i + 1, j), Id(i, j + 1), 0.6f); corners.AddRange(new[] { q, q + wide, q + 1, q + 1, q + wide, q + wide + 1 }); }
                        if (j < p.Down - 1) Tie(q, Id(i, j + 2), p.Stiff);
                        if (i < p.Across - 1 && j > 0) Tie(q, Id(i + 2, j), p.Stiff);
                    }
            }
            strings = all.ToArray(); triangles = corners.ToArray();
            Mesh = DressLook.New("Loose cloth");
            Mesh.MarkDynamic();
            Mesh.SetVertices(rest); Mesh.SetNormals(normals); Mesh.SetUVs(0, uv); Mesh.SetUVs(1, own); Mesh.SetTriangles(triangles, 0);
            Mesh.bounds = DressLook.Everywhere;
        }

        public void Fresh() => fresh = true;

        public void Move(DressSkeleton sk, float size, float dt, float time)
        {
            for (int k = 0; k < panels.Length; k++)
            {
                int bone = panels[k].Bone * 3;
                Vector4 a = sk.Rows[bone], b = sk.Rows[bone + 1], c = sk.Rows[bone + 2];
                for (int q = from[k]; q < from[k + 1]; q++) { var p = rest[q]; want[q] = new Vector3(a.x * p.x + a.y * p.y + a.z * p.z + a.w, b.x * p.x + b.y * p.y + b.z * p.z + b.w, c.x * p.x + c.y * p.y + c.z * p.z + c.w); }
            }
            if (fresh) { fresh = false; System.Array.Copy(want, at, at.Length); System.Array.Copy(want, before, at.Length); System.Array.Copy(want, held, at.Length); left = 0f; }
            for (int i = 0; i < 2; i++)
            {
                legs[i * 2] = (sk.Hips[i], sk.Knees[i], 0.108f * size, 0.088f * size);
                legs[i * 2 + 1] = (sk.Knees[i], sk.Ankles[i], 0.088f * size, hem * size);
            }
            legs[4] = (sk.At[DressLook.Pel], sk.At[DressLook.Che], 0.15f * size, 0.15f * size);

            left = Mathf.Min(left + dt, Step * 5f);
            int steps = Mathf.FloorToInt(left / Step);
            left -= steps * Step;
            for (int s = 0; s < steps; s++) One((s + 1f) / steps, size, time);
            if (steps > 0) System.Array.Copy(want, held, held.Length);
            Show();
        }

        void One(float part, float size, float time)
        {
            const float h2 = Step * Step, wind = 0.77f;
            for (int k = 0; k < panels.Length; k++)
            {
                var p = panels[k];
                float fall = p.Heavy * 9.8f * h2;
                for (int q = from[k]; q < from[k + 1]; q++)
                {
                    var x = at[q];
                    if (pinned[q]) { before[q] = x; at[q] = held[q] + (want[q] - held[q]) * part; continue; }
                    var v = (x - before[q]) * p.Drag;
                    before[q] = x;
                    v.x += wind * Mathf.Sin(time * 1.7f + x.y * 5f + q * 0.05f) * h2; v.y -= fall; v.z += wind * Mathf.Cos(time * 1.3f + x.y * 4f + q * 0.07f) * h2;
                    x += v;
                    if (p.Shape > 0f) x += (want[q] + 0.05f * new Vector3(Mathf.Sin(time * 1.3f + q * 0.3f), Mathf.Sin(time * 1.9f + q * 0.35f), Mathf.Sin(time * 1.3f + q * 0.3f + 2f)) - x) * p.Shape;
                    at[q] = x;
                }
            }
            for (int turn = 0; turn < 4; turn++)
            {
                for (int i = 0; i < strings.Length; i++)
                {
                    var c = strings[i];
                    float a = pinned[c.A] ? 0f : 1f, b = pinned[c.B] ? 0f : 1f;
                    if (a + b == 0f) continue;
                    Vector3 pa = at[c.A], pb = at[c.B];
                    float dx = pb.x - pa.x, dy = pb.y - pa.y, dz = pb.z - pa.z, d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz) + 0.000001f, f = (d - c.Long * size) / d / (a + b) * c.Tight;
                    a *= f; b *= f;
                    pa.x += dx * a; pa.y += dy * a; pa.z += dz * a; pb.x -= dx * b; pb.y -= dy * b; pb.z -= dz * b;
                    at[c.A] = pa; at[c.B] = pb;
                }
                if ((turn & 1) == 0) continue;
                for (int k = 0; k < panels.Length; k++)
                    for (int q = from[k] + panels[k].Across + 1; q < from[k + 1]; q++)
                    {
                        var x = at[q];
                        if (!panels[k].Free)
                            for (int l = 0; l < legs.Length; l++)
                            {
                                var g = legs[l];
                                Vector3 e = g.B - g.A, d = x - g.A;
                                float t = Mathf.Clamp01(Vector3.Dot(d, e) / Mathf.Max(0.0001f, Vector3.Dot(e, e))), r = g.R1 + (g.R2 - g.R1) * t + panels[k].Lift;
                                d -= e * t;
                                float far = Vector3.Dot(d, d);
                                if (far >= r * r || far < 0.000000001f) continue;
                                far = Mathf.Sqrt(far);
                                x += d * ((r - far) / far);
                                before[q] += (x - before[q]) * 0.3f;
                            }
                        if (x.y < 0.015f) { x.y = 0.015f; before[q].x = x.x; before[q].z = x.z; }
                        at[q] = x;
                    }
            }
            for (int k = 0; k < panels.Length; k++) // never further from where it hangs than it is long
            {
                int wide = panels[k].Across + 1;
                for (int q = from[k] + wide; q < from[k + 1]; q++)
                {
                    var root = at[from[k] + (q - from[k]) % wide];
                    var d = at[q] - root;
                    float most = deep[q] * 1.03f * size, far = d.magnitude;
                    if (far > most) at[q] = root + d * (most / far);
                }
            }
        }

        void Show()
        {
            System.Array.Clear(normals, 0, normals.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]);
                normals[a] += n; normals[b] += n; normals[c] += n;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;
            Mesh.SetVertices(at); Mesh.SetNormals(normals);
        }
    }
}
