using System.Collections.Generic;
using UnityEngine;

namespace Flesh
{
    /// <summary>
    /// Draws flat shapes with smooth edges into one mesh, each on top of the last, in metres. Shapes that are cut off by another (see
    /// Clip) have to bulge outwards everywhere, which all of these do.
    /// </summary>
    public sealed class Pen
    {
        public readonly List<Vector3> Spots = new List<Vector3>(16384);
        public readonly List<Color> Colours = new List<Color>(16384);
        public readonly List<int> Triangles = new List<int>(49152);

        /// <summary>What to do to every colour first, if anything: in a linear project they have to be converted.</summary>
        public System.Func<Color, Color> Tone;
        /// <summary>How big a pixel is.</summary>
        float pixel = 0.003f;
        List<Vector2> shape = new List<Vector2>(64), other = new List<Vector2>(64);
        readonly List<Vector2> clip = new List<Vector2>(64), corners = new List<Vector2>(64);
        bool clipped;

        public void Begin(float pixel) { this.pixel = pixel; Spots.Clear(); Colours.Clear(); Triangles.Clear(); clipped = false; }

        /// <summary>Puts what was drawn into a mesh.</summary>
        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(Spots);
            mesh.SetColors(Colours);
            mesh.SetTriangles(Triangles, 0, false);
        }

        int Add(Vector2 p, Color c) { Spots.Add(p); Colours.Add(c); return Spots.Count - 1; }
        void Triangle(int a, int b, int c) { Triangles.Add(a); Triangles.Add(b); Triangles.Add(c); }

        // ---------------------------------------------------------------- outlines

        static readonly Vector2[] round = Round();
        const int Steps = 96;
        static Vector2[] Round()
        {
            var all = new Vector2[Steps];
            for (int i = 0; i < Steps; i++) all[i] = new Vector2(Mathf.Cos(i * Mathf.PI * 2f / Steps), Mathf.Sin(i * Mathf.PI * 2f / Steps));
            return all;
        }

        /// <summary>A body part, exactly as the rules see it: everything within r of a line.</summary>
        void Pill(List<Vector2> to, Vector2 a, Vector2 b, float r)
        {
            to.Clear();
            int skip = r < pixel * 5f ? 12 : r < pixel * 14f ? 6 : r < pixel * 40f ? 4 : r < pixel * 160f ? 2 : 1; // no rounder than you can see
            var way = b - a;
            float l = way.magnitude;
            way = l > 1e-6f ? way / l : Vector2.right;
            for (int end = 0; end < 2; end++)
                for (int i = 0; i <= Steps / 2; i += skip)
                {
                    // Half a turn round b, then half a turn round a.
                    var c = round[(i + Steps * 3 / 4) % Steps] * (end == 0 ? 1f : -1f);
                    to.Add((end == 0 ? b : a) + new Vector2(way.x * c.x - way.y * c.y, way.y * c.x + way.x * c.y) * r);
                }
        }

        /// <summary>From here on, only what falls inside this body part is drawn.</summary>
        public void Clip(Limb p, float r) { Pill(clip, p.A, p.B, r); clipped = true; }
        public void Unclip() => clipped = false;

        /// <summary>Cuts the shape off along every side of the clip.</summary>
        void Cut()
        {
            for (int i = 0; i < clip.Count && shape.Count > 0; i++)
            {
                Vector2 a = clip[i], b = clip[(i + 1) % clip.Count], side = b - a;
                if (side.sqrMagnitude < 1e-12f) continue;
                other.Clear();
                float before = Cross(side, shape[shape.Count - 1] - a);
                for (int k = 0; k < shape.Count; k++)
                {
                    float now = Cross(side, shape[k] - a);
                    var last = shape[(k + shape.Count - 1) % shape.Count];
                    if (now >= 0f != before >= 0f) other.Add(Vector2.LerpUnclamped(last, shape[k], before / (before - now)));
                    if (now >= 0f) other.Add(shape[k]);
                    before = now;
                }
                (shape, other) = (other, shape);
            }
        }
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>Paints what's in `shape`, anticlockwise, with an edge that fades over one pixel.</summary>
        void Paint(Color c)
        {
            if (Tone != null) c = Tone(c);
            if (clipped) Cut();
            // Corners that are all but on top of each other would make the edge go wild.
            corners.Clear();
            float near = pixel * pixel * 0.01f;
            foreach (var p in shape) if (corners.Count == 0 || (p - corners[corners.Count - 1]).sqrMagnitude > near) corners.Add(p);
            while (corners.Count > 1 && (corners[0] - corners[corners.Count - 1]).sqrMagnitude <= near) corners.RemoveAt(corners.Count - 1);
            int n = corners.Count;
            if (n < 3) return;
            var clear = c; clear.a = 0f;
            int first = Spots.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = corners[i], a = (p - corners[(i + n - 1) % n]).normalized, b = (corners[(i + 1) % n] - p).normalized;
                Vector2 u = new Vector2(a.y, -a.x), v = new Vector2(b.y, -b.x), m = u + v;
                float k = m.sqrMagnitude;
                m = k > 0.02f ? m * Mathf.Min(2f / k, 3f) : u; // straight out from the corner, as far as both edges need
                Add(p - m * pixel * 0.5f, c); Add(p + m * pixel * 0.5f, clear);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                if (i > 0 && i < n - 1) Triangle(first, a, b);
                Triangle(a, a + 1, b + 1); Triangle(a, b + 1, b);
            }
        }

        // ---------------------------------------------------------------- shapes

        public void Pill(Limb p, float r, Color c) { Pill(shape, p.A, p.B, r); Paint(c); }
        public void Line(Vector2 a, Vector2 b, float width, Color c) { Pill(shape, a, b, width / 2f); Paint(c); }
        public void Disc(Vector2 at, float r, Color c) { Pill(shape, at, at, r); Paint(c); }

        /// <summary>Flat and wide or upright: a shadow, a stain.</summary>
        public void Oval(Vector2 at, float across, float up, Color c)
        {
            shape.Clear();
            for (int i = 0; i < Steps; i += 4) shape.Add(at + new Vector2(round[i].x * across, round[i].y * up));
            Paint(c);
        }

        public void Box(float x0, float y0, float x1, float y1, Color c)
        {
            shape.Clear();
            shape.Add(new Vector2(x0, y0)); shape.Add(new Vector2(x1, y0)); shape.Add(new Vector2(x1, y1)); shape.Add(new Vector2(x0, y1));
            Paint(c);
        }

        /// <summary>A line with square ends.</summary>
        public void Bar(Vector2 a, Vector2 b, float width, Color c)
        {
            var way = (b - a).normalized;
            var side = new Vector2(-way.y, way.x) * (width / 2f);
            Shape(c, a - side, b - side, b + side, a + side);
        }

        /// <summary>Any shape without dents, either way round.</summary>
        public void Shape(Color c, params Vector2[] points)
        {
            float area = 0f;
            for (int i = 0; i < points.Length; i++) area += Cross(points[i], points[(i + 1) % points.Length]);
            shape.Clear();
            if (area >= 0f) shape.AddRange(points); else for (int i = points.Length - 1; i >= 0; i--) shape.Add(points[i]);
            Paint(c);
        }

        /// <summary>A line along all of these.</summary>
        public void Trace(float width, Color c, bool closed, params Vector2[] points)
        {
            for (int i = closed ? 0 : 1; i < points.Length; i++) Line(points[(i + points.Length - 1) % points.Length], points[i], width, c);
        }

        /// <summary>A line round a body part.</summary>
        public void Rim(Limb p, float r, float width, Color c)
        {
            if (Tone != null) c = Tone(c);
            var clear = c; clear.a = 0f;
            int first = Spots.Count, n = 0;
            for (int k = 0; k < 4; k++)
            {
                // Clear, full, full, clear. All four go round in the same steps.
                Pill(rim, p.A, p.B, r);
                float far = (k < 2 ? -width : width) / 2f + (k % 2 == 0 ? -pixel : pixel) / 2f;
                n = rim.Count;
                for (int i = 0; i < n; i++) { var from = i < n / 2 ? p.B : p.A; Add(from + (rim[i] - from) * Mathf.Max(0f, 1f + far / r), k == 0 || k == 3 ? clear : c); }
            }
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                {
                    int a = first + k * n + i, b = first + k * n + (i + 1) % n;
                    Triangle(a, a + n, b + n); Triangle(a, b + n, b);
                }
        }
        public void Ring(Vector2 at, float r, float width, Color c) => Rim(new Limb { A = at, B = at }, r, width, c);

        /// <summary>The same in dashes.</summary>
        public void Rim(Limb p, float r, float width, Color c, float dash, float gap)
        {
            Pill(rim, p.A, p.B, r);
            float left = dash;
            bool on = true;
            for (int i = 0; i < rim.Count; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Count];
                float l = (b - a).magnitude, at = 0f;
                while (at < l)
                {
                    float to = Mathf.Min(l, at + left);
                    if (on) Bar(Vector2.Lerp(a, b, at / l), Vector2.Lerp(a, b, to / l), width, c);
                    left -= to - at;
                    if (left <= 1e-6f) { on = !on; left = on ? dash : gap; }
                    at = to;
                }
            }
        }
        readonly List<Vector2> rim = new List<Vector2>(128);

        public void Dashes(Vector2 a, Vector2 b, float width, Color c, float dash, float gap)
        {
            float l = (b - a).magnitude;
            for (float at = 0f; at < l; at += dash + gap) Bar(Vector2.Lerp(a, b, at / l), Vector2.Lerp(a, b, Mathf.Min(1f, (at + dash) / l)), width, c);
        }

        /// <summary>The band between two lines of as many points each.</summary>
        public void Band(Vector2[] one, Vector2[] two, Color c)
        {
            if (Tone != null) c = Tone(c);
            int first = Spots.Count;
            for (int i = 0; i < one.Length; i++) { Add(one[i], c); Add(two[i], c); }
            for (int i = 0; i < one.Length - 1; i++) { int a = first + i * 2; Triangle(a, a + 1, a + 3); Triangle(a, a + 3, a + 2); }
        }

        /// <summary>Four corners of any kind, with hard edges: for what's there for a moment.</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            if (Tone != null) colour = Tone(colour);
            int first = Add(a, colour);
            Add(b, colour); Add(c, colour); Add(d, colour);
            Triangle(first, first + 1, first + 2); Triangle(first, first + 2, first + 3);
        }

        /// <summary>A bent line between two points, as `into.Length` points: `by` is what it bends towards.</summary>
        public static void Curve(Vector2 a, Vector2 by, Vector2 b, Vector2[] into)
        {
            for (int i = 0; i < into.Length; i++)
            {
                float t = i / (into.Length - 1f);
                into[i] = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * by + t * t * b;
            }
        }
    }
}
