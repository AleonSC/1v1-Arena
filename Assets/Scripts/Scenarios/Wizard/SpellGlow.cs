using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wizardry
{
    /// <summary>How a square is shaded across. As in WizardGlow.shader.</summary>
    public enum Look { Soft, Core, Ring, Flat, Flame, Fire, Smoke, Glint, Circle, Sign, Ball, Stream, Flake }

    /// <summary>
    /// Everything that is light, fire or smoke, as one mesh filled anew for every picture. Each player's camera has its
    /// own, as the squares turn towards it.
    /// </summary>
    public class SpellGlow
    {
        readonly Mesh mesh;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector4> uvs = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> faces = new List<int>();
        Vector3 eye;
        System.Random dice = new System.Random();

        public SpellGlow(Transform parent, int player)
        {
            var go = new GameObject("Glow " + (player + 1)) { layer = Make.PrivateLayer(player) };
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Spell glow", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(Resources.Load<Shader>("WizardGlow"));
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

        // ---------------------------------------------------------------- squares

        void Point(Vector3 p, float x, float y, float kind, Color c, float light)
        {
            points.Add(p);
            uvs.Add(new Vector4(x, y, light, kind));
            colors.Add(c);
        }

        void Face()
        {
            int n = points.Count - 4;
            faces.Add(n); faces.Add(n + 1); faces.Add(n + 2);
            faces.Add(n); faces.Add(n + 2); faces.Add(n + 3);
        }

        void Square(Vector3 at, Vector3 right, Vector3 up, float kind, Color c, float light)
        {
            Point(at - right - up, -1f, -1f, kind, c, light); Point(at + right - up, 1f, -1f, kind, c, light);
            Point(at + right + up, 1f, 1f, kind, c, light); Point(at - right + up, -1f, 1f, kind, c, light);
            Face();
        }

        /// <summary>A round thing in the air. age: 0 to 1, for fire and smoke. turn: degrees.</summary>
        public void Puff(Look look, Vector3 at, float radius, Color c, float light, float age = 0f, float seed = 0f, float turn = 0f)
        {
            var to = eye - at;
            float far = to.magnitude;
            if (far < 0.05f) return;
            to /= far;
            var right = Vector3.Cross(Vector3.up, to).normalized;
            var up = Vector3.Cross(to, right);
            if (turn != 0f) { float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a); (right, up) = (right * k + up * s, up * k - right * s); }
            if (look != Look.Smoke) at += to * Mathf.Min(0.25f, radius * 0.5f); // so that whatever it's on doesn't cut it in half
            c.a = age;
            Square(at, right * radius, up * radius, (float)look + Mathf.Clamp(seed, 0f, 0.98f), c, light);
        }

        /// <summary>
        /// The magic circle of a spell (by its number; Hall is the one in the middle of the hall), standing across a way.
        /// drawn: 0 to 1, how much of it is written yet. turn: degrees.
        /// </summary>
        public void Circle(int whose, Vector3 at, Vector3 way, float radius, Color c, float light, float drawn = 1f, float turn = 0f)
        {
            if (light <= 0.003f || drawn <= 0f || radius <= 0.01f) return;
            var right = Vector3.Cross(Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.forward, way).normalized;
            var up = Vector3.Cross(way, right).normalized;
            float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a);
            (right, up) = (right * k + up * s, up * k - right * s);
            c.a = Mathf.Clamp01(drawn);
            Square(at, right * radius, up * radius, (float)Look.Circle + (whose + 0.5f) / 16f, c, light);
        }
        public const int Hall = 8;

        /// <summary>The same, lying on the floor.</summary>
        public void FloorCircle(int whose, Vector3 at, float radius, Color c, float light, float drawn = 1f, float turn = 0f)
        {
            at.y = Mathf.Max(at.y, 0.016f);
            Circle(whose, at, Vector3.up, radius, c, light, drawn, turn);
        }

        /// <summary>One sign, upright, towards the camera. which: 0 to 15.</summary>
        public void Sign(int which, Vector3 at, float radius, Color c, float light, float turn = 0f) => Puff(Look.Sign, at, radius, c, light, 0f, ((which & 15) + 0.5f) / 16f, turn);

        /// <summary>
        /// A band along a line of places, from its head to its end. silk: 0 for flames, 1 for threads of light. ends: how wide
        /// its end is next to its head.
        /// </summary>
        public void Stream(Vector3[] way, int n, float wide, Color c, float silk, float light, float seed, float ends = 0.5f)
        {
            if (n < 2 || light <= 0.003f) return;
            float kind = (float)Look.Stream + Mathf.Clamp(seed, 0f, 0.98f);
            c.a = silk;
            for (int i = 0; i < n; i++)
            {
                var along = way[Mathf.Min(i + 1, n - 1)] - way[Mathf.Max(i - 1, 0)];
                var side = Vector3.Cross(along, eye - way[i]);
                side = side.sqrMagnitude > 1e-9f ? side.normalized : Vector3.right;
                float y = i / (n - 1f);
                side *= wide * Mathf.Lerp(1f, ends, y);
                Point(way[i] - side, -1f, y, kind, c, light); Point(way[i] + side, 1f, y, kind, c, light);
                if (i == 0) continue;
                int k = points.Count - 4;
                faces.Add(k); faces.Add(k + 1); faces.Add(k + 3);
                faces.Add(k); faces.Add(k + 3); faces.Add(k + 2);
            }
        }

        /// <summary>A round-ended beam that faces the camera.</summary>
        public void Beam(Vector3 a, Vector3 b, float ra, float rb, Look look, Color c, float la, float lb)
        {
            var way = b - a;
            float length = way.magnitude, kind = (float)look;
            way = length > 1e-5f ? way / length : Vector3.up;
            var side = Vector3.Cross(way, eye - (a + b) * 0.5f);
            side = side.sqrMagnitude > 1e-9f ? side.normalized : Vector3.right;
            Vector3 sa = side * ra, sb = side * rb;
            Point(a - way * ra - sa, -1f, -1f, kind, c, la); Point(a - way * ra + sa, 1f, -1f, kind, c, la); Point(a + sa, 1f, 0f, kind, c, la); Point(a - sa, -1f, 0f, kind, c, la); Face();
            Point(a - sa, -1f, 0f, kind, c, la); Point(a + sa, 1f, 0f, kind, c, la); Point(b + sb, 1f, 0f, kind, c, lb); Point(b - sb, -1f, 0f, kind, c, lb); Face();
            Point(b - sb, -1f, 0f, kind, c, lb); Point(b + sb, 1f, 0f, kind, c, lb); Point(b + way * rb + sb, 1f, 1f, kind, c, lb); Point(b + way * rb - sb, -1f, 1f, kind, c, lb); Face();
        }

        // ---------------------------------------------------------------- things

        /// <summary>Something small and hot that leaves a streak.</summary>
        public void Spark(Vector3 a, Vector3 b, float radius, Color c, float light)
        {
            Beam(a, b, radius * 3f, radius * 1.5f, Look.Soft, c, light * 0.6f, 0f);
            Beam(a, b, radius, radius * 0.4f, Look.Core, Color.Lerp(c, Color.white, 0.6f), light, light * 0.3f);
        }

        /// <summary>A candle's flame. at: the wick.</summary>
        public void Flame(Vector3 at, float seed, float light)
        {
            var to = eye - at;
            to.y = 0f;
            if (to.sqrMagnitude < 0.04f) return;
            Square(at + Vector3.up * 0.045f, Vector3.Cross(Vector3.up, to).normalized * 0.036f, Vector3.up * 0.056f, (float)Look.Flame + seed * 0.98f, new Color(1f, 0.52f, 0.13f, 0f), light);
            Puff(Look.Soft, at + Vector3.up * 0.05f, 0.30f, new Color(1f, 0.45f, 0.13f), 0.16f * light);
        }

        public void FloorRing(Vector3 at, float radius, Color c, float light)
        {
            at.y = 0.018f;
            Square(at, Vector3.right * radius, Vector3.forward * radius, (float)Look.Ring, c, light);
        }

        /// <summary>A ring round a given way, such as one that a spell leaves the wand through.</summary>
        public void Hoop(Vector3 at, Vector3 way, float radius, Color c, float light)
        {
            var right = Vector3.Cross(Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right, way).normalized;
            Square(at, right * radius, Vector3.Cross(way, right) * radius, (float)Look.Ring, c, light);
        }

        /// <summary>Light standing up from a circle on the floor, gone at the top.</summary>
        public void Curtain(Vector3 at, float radius, float high, Color c, float light)
        {
            const int n = 28;
            const float kind = (float)Look.Flat;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                float ha = high * (0.7f + 0.3f * Mathf.Sin(a * 3f + Time.time * 1.7f)), hb = high * (0.7f + 0.3f * Mathf.Sin(b * 3f + Time.time * 1.7f));
                Vector3 p = at + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius, q = at + new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * radius;
                Point(p, 1f, 0f, kind, c, light); Point(q, 1f, 0f, kind, c, light); Point(q + Vector3.up * hb, 0f, 0f, kind, c, light); Point(p + Vector3.up * ha, 0f, 0f, kind, c, light);
                Face();
            }
        }

        readonly Vector3[] path = new Vector3[33];

        /// <summary>Lightning from a to b. The same seed gives the same bolt.</summary>
        public void Bolt(Vector3 a, Vector3 b, int seed, float wild, float wide, Color c, float light, int branches = 3)
        {
            dice = new System.Random(seed);
            float length = (b - a).magnitude;
            if (length < 0.02f) return;
            int last = length > 3f ? 32 : length > 1f ? 16 : 8;
            path[0] = a; path[last] = b;
            // Seen from behind, all of it lies on top of itself.
            light *= Mathf.Lerp(0.28f, 1f, Vector3.Cross((b - a) / length, ((a + b) * 0.5f - eye).normalized).magnitude);
            // Halfway between two points it's a bit off, and so on.
            for (int gap = last; gap > 1; gap /= 2)
                for (int i = gap / 2; i < last; i += gap)
                {
                    float off = Mathf.Min(length, 5f) * gap / last * 0.16f * wild; // a long one would be a tangle from behind
                    path[i] = (path[i - gap / 2] + path[i + gap / 2]) * 0.5f + new Vector3(Roll(), Roll(), Roll()) * off;
                }
            for (int i = 0; i < last; i++)
            {
                float l = light * (0.8f + 0.2f * Roll()), piece = (path[i + 1] - path[i]).magnitude;
                // Short pieces lie on top of each other's round ends.
                float haze = l * 0.22f * Mathf.Min(1f, piece / (wide * 14f)), glow = l * 0.55f * Mathf.Min(1f, piece / (wide * 5f));
                Beam(path[i], path[i + 1], wide * 11f, wide * 11f, Look.Soft, c, haze, haze);
                Beam(path[i], path[i + 1], wide * 2.6f, wide * 2.6f, Look.Soft, c, glow, glow);
                Beam(path[i], path[i + 1], wide * 0.6f, wide * 0.6f, Look.Core, Color.Lerp(c, Color.white, 0.7f), l * 1.4f, l * 1.4f);
            }
            var way = (b - a) / length;
            for (int k = 0; k < branches; k++)
            {
                int from = 1 + dice.Next(last - 1);
                var p = path[from];
                var q = p + (way * 0.6f + new Vector3(Roll(), Roll(), Roll())) * (Mathf.Min(length, 4f) * (0.12f + 0.12f * (Roll() + 1f)));
                var mid = (p + q) * 0.5f + new Vector3(Roll(), Roll(), Roll()) * 0.12f;
                Beam(p, mid, wide * 1.8f, wide * 1.4f, Look.Soft, c, light * 0.8f, light * 0.5f);
                Beam(mid, q, wide * 1.4f, wide * 0.7f, Look.Soft, c, light * 0.5f, 0f);
                Beam(p, mid, wide * 0.4f, wide * 0.3f, Look.Core, Color.Lerp(c, Color.white, 0.8f), light, light * 0.7f);
                Beam(mid, q, wide * 0.3f, wide * 0.15f, Look.Core, Color.Lerp(c, Color.white, 0.8f), light * 0.7f, 0f);
            }
        }

        float Roll() => (float)dice.NextDouble() * 2f - 1f;
    }
}
