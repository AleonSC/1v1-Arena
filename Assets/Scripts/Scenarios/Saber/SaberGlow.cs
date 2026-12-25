using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Saber
{
    /// <summary>
    /// Everything in the duel that is made of light: blades, the streaks behind them, sparks and waves. One mesh, filled
    /// anew for every picture and added onto it, so the order doesn't matter. The polished floor mirrors it all.
    /// </summary>
    public class Glow
    {
        /// <summary>How a square is shaded across. See SaberGlow.shader.</summary>
        enum Kind { Soft, Core, Ring, Flat }

        /// <summary>Radius of the mirroring floor, just above y = 0, and how much of the light it gives back.</summary>
        public float Floor = 4.6f, Mirror = 0.3f;

        readonly Mesh mesh;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector4> uvs = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> faces = new List<int>();
        Vector3 eye;

        public Glow(Transform parent)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Saber glow", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("SaberGlow");
            r.sharedMaterial = new Material(shader != null && shader.isSupported ? shader : Resources.Load<Shader>("VertexColor"));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Destroy() => Object.Destroy(mesh);

        public void Begin(Vector3 camera)
        {
            eye = camera;
            points.Clear(); uvs.Clear(); colors.Clear(); faces.Clear();
        }

        public void End()
        {
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        }

        // ---------------------------------------------------------------- shapes

        void Point(Vector3 p, float x, float y, Kind kind, Color c, float light)
        {
            points.Add(p);
            uvs.Add(new Vector4(x, y, light, (float)kind));
            colors.Add(c);
        }

        void Face()
        {
            int n = points.Count - 4;
            faces.Add(n); faces.Add(n + 1); faces.Add(n + 2);
            faces.Add(n); faces.Add(n + 2); faces.Add(n + 3);
        }

        /// <summary>Four corners in order, with where each is across the shape (-1..1 both ways) and how bright.</summary>
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 ab, Vector4 cd, Kind kind, Color color, float la, float lb, float lc, float ld, bool mirror)
        {
            Point(a, ab.x, ab.y, kind, color, la); Point(b, ab.z, ab.w, kind, color, lb); Point(c, cd.x, cd.y, kind, color, lc); Point(d, cd.z, cd.w, kind, color, ld);
            Face();
            if (!mirror || Mirror <= 0f) return;
            la *= Reflect(ref a); lb *= Reflect(ref b); lc *= Reflect(ref c); ld *= Reflect(ref d);
            if (la + lb + lc + ld < 0.004f) return;
            Point(a, ab.x, ab.y, kind, color, la); Point(b, ab.z, ab.w, kind, color, lb); Point(c, cd.x, cd.y, kind, color, lc); Point(d, cd.z, cd.w, kind, color, ld);
            Face();
        }

        /// <summary>Moves a point to where the floor shows its reflection. Returns how strongly.</summary>
        float Reflect(ref Vector3 p)
        {
            const float skin = 0.012f;
            float above = Mathf.Max(0f, p.y - skin), up = eye.y - skin;
            if (up < 0.05f) return 0f;
            var under = new Vector3(p.x, skin - above, p.z);
            p = eye + (under - eye) * (up / (up + above));
            p.y = skin;
            float edge = Mathf.Clamp01((Floor - new Vector2(p.x, p.z).magnitude) / 0.25f);
            return Mirror * edge * Mathf.Exp(-above * 0.55f);
        }

        /// <summary>A round-ended beam that faces the camera.</summary>
        void Beam(Vector3 a, Vector3 b, float ra, float rb, Kind kind, Color color, float la, float lb, bool mirror, int pieces = 1)
        {
            var way = b - a;
            float length = way.magnitude;
            way = length > 1e-5f ? way / length : Vector3.up;
            var view = eye - (a + b) * 0.5f;
            var side = Vector3.Cross(way, view);
            side = side.sqrMagnitude > 1e-9f ? side.normalized : Vector3.right;
            Vector3 sa = side * ra, sb = side * rb;
            Vector4 body0 = new Vector4(-1f, 0f, 1f, 0f), body1 = new Vector4(1f, 0f, -1f, 0f);
            Quad(a - way * ra - sa, a - way * ra + sa, a + sa, a - sa, new Vector4(-1f, -1f, 1f, -1f), body1, kind, color, la, la, la, la, mirror);
            for (int i = 0; i < pieces; i++)
            {
                float t0 = i / (float)pieces, t1 = (i + 1) / (float)pieces, l0 = Mathf.Lerp(la, lb, t0), l1 = Mathf.Lerp(la, lb, t1);
                Vector3 p = Vector3.Lerp(a, b, t0), q = Vector3.Lerp(a, b, t1), sp = Vector3.Lerp(sa, sb, t0), sq = Vector3.Lerp(sa, sb, t1);
                Quad(p - sp, p + sp, q + sq, q - sq, body0, body1, kind, color, l0, l0, l1, l1, mirror);
            }
            Quad(b - sb, b + sb, b + way * rb + sb, b + way * rb - sb, body0, new Vector4(1f, 1f, -1f, 1f), kind, color, lb, lb, lb, lb, mirror);
        }

        // ---------------------------------------------------------------- things

        /// <summary>A lit blade: a white-hot core in a coloured haze.</summary>
        public void Blade(Vector3 low, Vector3 high, Color c, float power)
        {
            if ((high - low).sqrMagnitude < 1e-4f) return;
            Beam(low, high, 0.3f, 0.26f, Kind.Soft, c, 0.34f * power, 0.3f * power, true, 6);
            Beam(low, high, 0.075f, 0.065f, Kind.Soft, c, 1.5f * power, 1.4f * power, true, 6);
            Beam(low, high, 0.021f, 0.0165f, Kind.Core, Color.Lerp(c, Color.white, 0.82f), 1.75f * power, 1.75f * power, true, 6);
        }

        /// <summary>The streak a fast blade leaves: the last few places it was in, newest first.</summary>
        public void Streak(Duelist d, Vector3 low, Vector3 high, float part, Color c, float strength)
        {
            const int Ticks = 8, Fine = 4;
            if (strength < 0.01f) return;
            var past = d.Past;
            // The blade as drawn is between the last two ticks, so the streak starts there.
            Duelist.Edge At(int i) => i <= 0 ? new Duelist.Edge { Low = low, High = high } : past[i];
            Duelist.Edge last = At(0);
            int n = Ticks * Fine;
            float lit = strength * past[0].Fast;
            for (int i = 1; i <= n; i++)
            {
                float x = i / (float)Fine;
                int k = Mathf.Min((int)x, Ticks - 1);
                float f = x - k;
                Duelist.Edge p0 = At(k - 1), p1 = At(k), p2 = At(k + 1), p3 = At(k + 2), now = default;
                now.Low = Curve(p0.Low, p1.Low, p2.Low, p3.Low, f);
                now.High = Curve(p0.High, p1.High, p2.High, p3.High, f);
                float age = (x + (1f - part)) / Ticks, dim = Mathf.Clamp01(1f - age);
                dim = dim * dim * strength * Mathf.Lerp(past[k].Fast, past[k + 1].Fast, f); // as bright as the blade was fast just there
                var root0 = Vector3.Lerp(last.Low, last.High, 0.12f); var root1 = Vector3.Lerp(now.Low, now.High, 0.12f);
                Quad(root0, last.High, now.High, root1, new Vector4(0f, 1f, 1f, 1f), new Vector4(1f, 1f, 0f, 1f), Kind.Flat, c, lit * 0.25f, lit, dim, dim * 0.25f, true);
                last = now; lit = dim;
            }
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float f) =>
            0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);

        public void Spark(Vector3 a, Vector3 b, float radius, Color c, float light)
        {
            Beam(a, b, radius * 3f, radius * 1.5f, Kind.Soft, c, light * 0.6f, 0f, true);
            Beam(a, b, radius, radius * 0.4f, Kind.Core, Color.Lerp(c, Color.white, 0.6f), light, light * 0.3f, false);
        }

        /// <summary>A round flare in the air.</summary>
        public void Ball(Vector3 at, float radius, Color c, float light)
        {
            var to = (eye - at).normalized;
            var right = Vector3.Cross(Vector3.up, to).normalized * radius;
            var up = Vector3.Cross(to, right.normalized) * radius;
            at += to * Mathf.Min(0.3f, radius * 0.5f);
            Quad(at - right - up, at + right - up, at + right + up, at - right + up, new Vector4(-1f, -1f, 1f, -1f), new Vector4(1f, 1f, -1f, 1f), Kind.Soft, c, light, light, light, light, true);
        }

        /// <summary>A thin ring in the air, facing the camera.</summary>
        public void Ring(Vector3 at, float radius, float thick, Color c, float light)
        {
            var to = (eye - at).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, to).normalized, up = Vector3.Cross(to, right);
            at += to * 0.25f;
            const int n = 32;
            Vector3 Way(int i) { float a = i * 2f * Mathf.PI / n; return right * Mathf.Cos(a) + up * Mathf.Sin(a); }
            for (int i = 0; i < n; i++)
            {
                Vector3 p = Way(i), q = Way(i + 1);
                Quad(at + p * (radius - thick), at + p * radius, at + q * radius, at + q * (radius - thick), new Vector4(0f, 1f, 1f, 1f), new Vector4(1f, 1f, 0f, 1f), Kind.Flat, c, 0f, light, light, 0f, false);
            }
        }

        /// <summary>Four thin rays, as from a light too bright to look at. turn: degrees from upright.</summary>
        public void Star(Vector3 at, float size, float turn, Color c, float light)
        {
            var to = (eye - at).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, to).normalized, up = Vector3.Cross(to, right);
            at += to * 0.25f;
            for (int k = 0; k < 4; k++)
            {
                float a = (turn + k * 90f) * Mathf.Deg2Rad, far = k % 2 == 0 ? size : size * 0.62f;
                var way = up * Mathf.Cos(a) + right * Mathf.Sin(a);
                Beam(at, at + way * far, 0.05f, 0.006f, Kind.Soft, c, light, 0f, false);
                Beam(at, at + way * (far * 0.7f), 0.012f, 0.002f, Kind.Core, Color.Lerp(c, Color.white, 0.7f), light, 0f, false);
            }
        }

        /// <summary>A line of light that runs out thin at both ends: where a blade went through someone.</summary>
        public void Slit(Vector3 at, Vector3 way, float size, Color c, float light)
        {
            at += (eye - at).normalized * 0.25f;
            for (int k = -1; k < 2; k += 2)
            {
                Beam(at, at + way * (size * k), 0.08f, 0.008f, Kind.Soft, c, light, 0f, false);
                Beam(at, at + way * (size * 0.8f * k), 0.016f, 0.003f, Kind.Core, Color.Lerp(c, Color.white, 0.75f), light, 0f, false);
            }
        }

        /// <summary>A thin ring lying on the floor.</summary>
        public void FloorRing(Vector3 at, float radius, Color c, float light)
        {
            Vector3 x = Vector3.right * radius, z = Vector3.forward * radius;
            at.y = 0.014f;
            Quad(at - x - z, at + x - z, at + x + z, at - x + z, new Vector4(-1f, -1f, 1f, -1f), new Vector4(1f, 1f, -1f, 1f), Kind.Ring, c, light, light, light, light, false);
        }

        /// <summary>A bow-shaped wave front travelling along `way`, seen from the side. bend: degrees to each side.</summary>
        public void Bow(Vector3 middle, Vector3 way, float radius, float bend, float thick, Color c, float light)
        {
            var view = Vector3.ProjectOnPlane(eye - middle, way).normalized;
            var up = Vector3.Cross(way, view);
            const int n = 14;
            Vector3 Spot(float t, float r) { float a = Mathf.Lerp(-bend, bend, t) * Mathf.Deg2Rad; return middle + way * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r); }
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n, l0 = light * Mathf.Sin(t0 * Mathf.PI), l1 = light * Mathf.Sin(t1 * Mathf.PI);
                Quad(Spot(t0, radius - thick), Spot(t0, radius), Spot(t1, radius), Spot(t1, radius - thick), new Vector4(0f, 1f, 1f, 1f), new Vector4(1f, 1f, 0f, 1f), Kind.Flat, c, 0f, l0, l1, 0f, true);
            }
        }

        /// <summary>The fence round the ring lights up where someone gets near it.</summary>
        public void Fence(Vector2 from, float radius, float high, float wide, Color c, float light)
        {
            if (light < 0.01f) return;
            float middle = Mathf.Atan2(from.y, from.x);
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n * 2f - 1f, t1 = (i + 1) / (float)n * 2f - 1f, l0 = light * (1f - t0 * t0) * (1f - t0 * t0), l1 = light * (1f - t1 * t1) * (1f - t1 * t1);
                float a0 = middle + t0 * wide, a1 = middle + t1 * wide;
                Vector3 p = new Vector3(Mathf.Cos(a0) * radius, 0.03f, Mathf.Sin(a0) * radius), q = new Vector3(Mathf.Cos(a1) * radius, 0.03f, Mathf.Sin(a1) * radius), up = Vector3.up * high;
                Quad(p + up, p, q, q + up, new Vector4(0f, 1f, 1f, 1f), new Vector4(1f, 1f, 0f, 1f), Kind.Flat, c, 0f, l0, l1, 0f, false);
            }
        }
    }
}
