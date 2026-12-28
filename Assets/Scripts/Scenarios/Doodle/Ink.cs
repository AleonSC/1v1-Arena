using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Doodle
{
    /// <summary>
    /// Everything there is to see in Draw the Line is coloured triangles, one after the other: this makes them. Places are on the sheet, 1000 by 640
    /// with y going down. Lines have soft edges of their own, so it looks the same with any smoothing.
    /// </summary>
    public sealed class Ink
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Corner { public Vector3 At; public Vector4 Tint; }

        public Corner[] Corners = new Corner[30000];
        /// <summary>How many of them there are, three for each triangle.</summary>
        public int Count;
        /// <summary>The project mixes its colours in linear light, so they have to be put that way.</summary>
        public bool Linear;

        const float Soft = 0.9f;

        // Where whatever comes next is put: turned and scaled by (cos, sin), then moved
        float cos = 1f, sin;
        Vector2 to;
        /// <summary>How see-through whatever comes next is.</summary>
        public float Alpha = 1f;
        Vector4 asked, given;

        public void Clear() { Count = 0; Alpha = 1f; Home(); asked = given = Vector4.zero; }
        public void Home() { cos = 1f; sin = 0f; to = Vector2.zero; }
        /// <summary>From here on (0, 0) is there, turned by so much (clockwise on the screen) and so large.</summary>
        public void Place(Vector2 at, float turn = 0f, float size = 1f) { cos = Mathf.Cos(turn) * size; sin = Mathf.Sin(turn) * size; to = at; }

        public static Vector4 Of(int rgb, float a = 1f) => new Vector4((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);
        public static Vector4 Fade(Vector4 c, float a) => new Vector4(c.x, c.y, c.z, c.w * a);

        static float Light(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);

        void Point(Vector2 p, Vector4 c)
        {
            if (Count == Corners.Length) Array.Resize(ref Corners, Count * 2);
            if (Linear)
            {
                float a = c.w;
                if (c.x != asked.x || c.y != asked.y || c.z != asked.z) { asked = c; given = new Vector4(Light(c.x), Light(c.y), Light(c.z), 1f); }
                c = given; c.w = a;
            }
            c.w *= Alpha;
            ref var o = ref Corners[Count++];
            o.At = new Vector3(p.x * cos - p.y * sin + to.x - Sim.Sheet.W / 2f, Sim.Sheet.H / 2f - (p.x * sin + p.y * cos + to.y), 0f);
            o.Tint = c;
        }

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Vector4 ca, Vector4 cb, Vector4 cc) { Point(a, ca); Point(b, cb); Point(c, cc); }
        public void Tri(Vector2 a, Vector2 b, Vector2 c, Vector4 col) => Tri(a, b, c, col, col, col);
        /// <summary>From one colour at a and b to another at c and d.</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector4 near, Vector4 far) { Tri(a, b, c, near, near, far); Tri(a, c, d, near, far, far); }
        public void Box(float x, float y, float w, float h, Vector4 c) => Quad(new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h), c, c);

        /// <summary>A box that fades out all round, over so much: a shadow.</summary>
        public void Haze(float x, float y, float w, float h, float over, Vector4 c)
        {
            var none = Fade(c, 0f);
            Vector2 a = new Vector2(x, y), b = new Vector2(x + w, y), d = new Vector2(x + w, y + h), e = new Vector2(x, y + h), u = new Vector2(0f, over), l = new Vector2(over, 0f);
            Box(x, y, w, h, c);
            Quad(a, b, b - u, a - u, c, none); Quad(d, e, e + u, d + u, c, none); Quad(b, d, d + l, b + l, c, none); Quad(e, a, a - l, e - l, c, none);
            void Turn(Vector2 at, float from) { for (int i = 0; i < 5; i++) Tri(at, at + Way(from + i * 0.31416f) * over, at + Way(from + (i + 1) * 0.31416f) * over, c, none, none); }
            Turn(d, 0f); Turn(e, Mathf.PI / 2f); Turn(a, Mathf.PI); Turn(b, Mathf.PI * 1.5f);
        }

        static Vector2 Way(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        /// <summary>Anything round, or round but flattened.</summary>
        public void Dot(Vector2 at, float rx, float ry, Vector4 c, float turn = 0f)
        {
            int n = Mathf.Clamp((int)(8f + Mathf.Max(rx, ry)), 8, 40);
            var none = Fade(c, 0f);
            float tc = Mathf.Cos(turn), ts = Mathf.Sin(turn);
            Vector2 On(int i, float more) { var w = Way(i * Mathf.PI * 2f / n); float x = w.x * (rx + more), y = w.y * (ry + more); return at + new Vector2(x * tc - y * ts, x * ts + y * tc); }
            for (int i = 0; i < n; i++)
            {
                Tri(at, On(i, 0f), On(i + 1, 0f), c);
                Quad(On(i, 0f), On(i + 1, 0f), On(i + 1, Soft), On(i, Soft), c, none);
            }
        }
        public void Dot(Vector2 at, float r, Vector4 c) => Dot(at, r, r, c);

        public void Ring(Vector2 at, float r, float wide, Vector4 c, int dashes = 0)
        {
            int n = dashes > 0 ? dashes * 2 : 32;
            for (int i = 0; i < n; i += dashes > 0 ? 2 : 1) { float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n; Line(at + Way(a) * r, at + Way(b) * r, wide, c); }
        }

        /// <summary>Straight, with blunt ends.</summary>
        public void Line(Vector2 a, Vector2 b, float wide, Vector4 c)
        {
            Vector2 d = b - a;
            float l = d.magnitude;
            if (l < 1e-4f) return;
            Vector2 s = new Vector2(-d.y, d.x) / l, h = s * Mathf.Max(0f, wide / 2f - Soft / 2f), o = h + s * Soft;
            var none = Fade(c, 0f);
            Quad(a - h, b - h, b + h, a + h, c, c);
            Quad(a + h, b + h, b + o, a + o, c, none); Quad(a - h, b - h, b - o, a - o, c, none);
        }

        /// <summary>A felt pen: round at every corner. Only for what isn't see-through.</summary>
        public void Felt(IReadOnlyList<Vector2> p, float wide, Vector4 c)
        {
            for (int i = 0; i < p.Count; i++) { if (i > 0) Line(p[i - 1], p[i], wide, c); Dot(p[i], wide / 2f - Soft / 2f, c); }
        }

        /// <summary>One stroke that never lies on top of itself where it bends, so it can be see-through. Closed: it ends where it began.</summary>
        public void Path(IReadOnlyList<Vector2> p, float wide, Vector4 c, bool closed = false)
        {
            int n = p.Count;
            if (n < 2) return;
            float h = Mathf.Max(0f, wide / 2f - Soft / 2f);
            var none = Fade(c, 0f);
            Vector2 before = default, side = default;
            for (int i = 0; i < (closed ? n + 1 : n); i++)
            {
                int k = i % n;
                Vector2 at = p[k], back = closed ? at - p[(k + n - 1) % n] : k > 0 ? at - p[k - 1] : p[1] - at, on = closed ? p[(k + 1) % n] - at : k < n - 1 ? p[k + 1] - at : back;
                back = back.sqrMagnitude > 1e-6f ? back.normalized : on.normalized; on = on.sqrMagnitude > 1e-6f ? on.normalized : back;
                Vector2 a = new Vector2(-back.y, back.x), b = new Vector2(-on.y, on.x), s = a + b;
                float m = s.magnitude;
                s = m > 0.5f ? s / m * Mathf.Min(1.6f, 2f / m) : a;
                if (i > 0)
                {
                    Quad(before - side * h, at - s * h, at + s * h, before + side * h, c, c);
                    Quad(before + side * h, at + s * h, at + s * (h + Soft), before + side * (h + Soft), c, none);
                    Quad(before - side * h, at - s * h, at - s * (h + Soft), before - side * (h + Soft), c, none);
                }
                before = at; side = s;
            }
        }

        /// <summary>Filled in, as seen from its middle.</summary>
        public void Fill(IReadOnlyList<Vector2> p, Vector2 middle, Vector4 c)
        {
            for (int i = 0; i < p.Count; i++) Tri(middle, p[i], p[(i + 1) % p.Count], c);
        }
    }
}
