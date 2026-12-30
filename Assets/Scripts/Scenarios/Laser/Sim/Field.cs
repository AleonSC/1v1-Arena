using System.Collections.Generic;
using UnityEngine;

namespace Laser.Sim
{
    public enum Ink { Green, Yellow, Orange, Magenta, Cyan, Blue, Tower }

    /// <summary>Something that stands in the field. All of them are convex and stand on a flat foot, so walking, beams and the picture share one shape.</summary>
    public sealed class Solid
    {
        public Ink Ink;
        public Vector2[] Foot; // seen from above, against the clock
        public Vector4[] Planes; // which way it faces, and how far out it is
        public Vector3[][] Faces;
        public (Vector3 a, Vector3 b)[] Edges;
        public float Low, High;
        /// <summary>You can stand on it.</summary>
        public bool Walk, Ramp;
        /// <summary>Whose tower it is part of, or -1.</summary>
        public int Tower = -1;
        public Vector2 Middle;
        public float Round;

        /// <param name="low">The foot's corners, and the top's in the same order.</param>
        /// <param name="tops">How high each corner of the top is.</param>
        public Solid(Ink ink, Vector2[] low, Vector2[] up, float y0, params float[] tops)
        {
            Ink = ink; Low = y0;
            int n = low.Length;
            var v = new Vector3[2 * n];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3(low[i].x, y0, low[i].y);
                v[n + i] = new Vector3(up[i].x, tops[tops.Length == 1 ? 0 : i], up[i].y);
            }
            var middle = Vector3.zero;
            foreach (var p in v) { middle += p / v.Length; High = Mathf.Max(High, p.y); }
            Middle = new Vector2(middle.x, middle.z);
            foreach (var p in v) Round = Mathf.Max(Round, (new Vector2(p.x, p.z) - Middle).magnitude);

            var sides = new List<int[]>();
            int[] bottom = new int[n], top = new int[n];
            for (int i = 0; i < n; i++) { bottom[i] = n - 1 - i; top[i] = n + i; int j = (i + 1) % n; sides.Add(new[] { i, j, n + j, n + i }); }
            sides.Add(bottom); sides.Add(top);
            var planes = new List<Vector4>(); var faces = new List<Vector3[]>(); var edges = new List<(Vector3, Vector3)>();
            foreach (var side in sides)
            {
                Vector3 way = Vector3.zero, at = Vector3.zero;
                for (int i = 0; i < side.Length; i++)
                {
                    Vector3 p = v[side[i]], q = v[side[(i + 1) % side.Length]];
                    way += new Vector3((p.y - q.y) * (p.z + q.z), (p.z - q.z) * (p.x + q.x), (p.x - q.x) * (p.y + q.y));
                    at += p / side.Length;
                }
                if (way.magnitude < 1e-4f) continue;
                way = way.normalized;
                if (Vector3.Dot(way, at - middle) < 0f) way = -way;
                planes.Add(new Vector4(way.x, way.y, way.z, Vector3.Dot(way, at)));
                var face = new Vector3[side.Length];
                for (int i = 0; i < side.Length; i++)
                {
                    Vector3 p = face[i] = v[side[i]], q = v[side[(i + 1) % side.Length]];
                    if ((p - q).magnitude < 0.01f) continue;
                    bool there = false;
                    foreach (var (a, b) in edges) there |= (a - p).magnitude + (b - q).magnitude < 0.02f || (a - q).magnitude + (b - p).magnitude < 0.02f;
                    if (!there) edges.Add((p, q));
                }
                faces.Add(face);
            }
            Planes = planes.ToArray(); Faces = faces.ToArray(); Edges = edges.ToArray();

            float area = 0f;
            for (int i = 0; i < n; i++) { Vector2 p = low[i], q = low[(i + 1) % n]; area += p.x * q.y - q.x * p.y; }
            Foot = (Vector2[])low.Clone();
            if (area < 0f) System.Array.Reverse(Foot);
        }

        /// <summary>How high its top is over a spot.</summary>
        public float Top(Vector2 at)
        {
            float y = 1e9f;
            foreach (var p in Planes) if (p.y > 0.01f) y = Mathf.Min(y, (p.w - p.x * at.x - p.z * at.y) / p.y);
            return y;
        }

        public bool Inside(Vector2 at)
        {
            for (int i = 0; i < Foot.Length; i++)
            {
                Vector2 a = Foot[i], b = Foot[(i + 1) % Foot.Length];
                if ((b.x - a.x) * (at.y - a.y) - (b.y - a.y) * (at.x - a.x) < 0f) return false;
            }
            return true;
        }

        /// <summary>The spot on the edge of its foot that is nearest.</summary>
        public Vector2 Nearest(Vector2 at)
        {
            var best = Vector2.zero;
            float least = float.MaxValue;
            for (int i = 0; i < Foot.Length; i++)
            {
                Vector2 a = Foot[i], d = Foot[(i + 1) % Foot.Length] - a, p = a + d * Mathf.Clamp01(Vector2.Dot(at - a, d) / d.sqrMagnitude);
                float far = (at - p).sqrMagnitude;
                if (far < least) { least = far; best = p; }
            }
            return best;
        }

        /// <summary>How far a line goes until it meets this, or -1.</summary>
        public float Meets(Vector3 from, Vector3 way, float far)
        {
            float a = 0f, b = far;
            bool met = false;
            foreach (var p in Planes)
            {
                float v = p.x * way.x + p.y * way.y + p.z * way.z, h = p.w - p.x * from.x - p.y * from.y - p.z * from.z;
                if (Mathf.Abs(v) < 1e-9f) { if (h < 0f) return -1f; continue; }
                float t = h / v;
                if (v < 0f) { if (t > a) { a = t; met = true; } }
                else if (t < b) b = t;
                if (a > b) return -1f;
            }
            return met ? a : -1f;
        }
    }

    /// <summary>
    /// The field: the same for whoever comes from either end, turned round. Red starts at -z and looks along +z.
    /// </summary>
    public static class Field
    {
        public static readonly Solid[] Solids;
        /// <summary>How high the deck in the middle is.</summary>
        public const float Deck = 1.3f;

        public static Vector2 Tower(int who) => new Vector2(0f, who == 0 ? -Rules.TowerAt : Rules.TowerAt);

        /// <summary>Four corners. turn: with the clock, as in Unity.</summary>
        static Vector2[] Quad(float x, float z, float w, float d, float turn = 0f)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            Vector2 At(float a, float b) => new Vector2(x + a * c + b * s, z - a * s + b * c);
            return new[] { At(-w, -d), At(w, -d), At(w, d), At(-w, d) };
        }

        static Vector2[] Ring(float z, float r)
        {
            var all = new Vector2[8];
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) / 8f * 2f * Mathf.PI; all[i] = new Vector2(Mathf.Cos(a) * r, z + Mathf.Sin(a) * r); }
            return all;
        }

        static Field()
        {
            var all = new List<Solid>();
            for (int half = 0; half < 2; half++)
            {
                float f = half == 0 ? -1f : 1f; // everything is written for the far end, and turned round for the near one
                void Box(Ink ink, float x, float z, float w, float d, float high, float turn = 0f, float low = 0f) { var q = Quad(x * f, z * f, w * 0.5f, d * 0.5f, turn); all.Add(new Solid(ink, q, q, low, high) { Walk = true }); }
                void Cone(Ink ink, float x, float z, float w, float top, float high, float turn = 0f) => all.Add(new Solid(ink, Quad(x * f, z * f, w, w, turn), Quad(x * f, z * f, top, top, turn), 0f, high));

                Cone(Ink.Green, 7f, 6f, 1.35f, 0.8f, 1.7f, -0.35f);
                Cone(Ink.Orange, 2.6f, 11.4f, 1.4f, 0.001f, 2.5f, -0.5f);
                Cone(Ink.Magenta, -11.4f, 2.6f, 1.6f, 0.9f, 3.2f, 0.2f);
                Cone(Ink.Yellow, -10.6f, 14f, 1.3f, 0.7f, 1.9f, -0.3f);
                Cone(Ink.Magenta, 12.2f, 2.8f, 0.9f, 0.001f, 3.5f, -0.2f);
                Cone(Ink.Orange, -6.8f, 17.2f, 1.1f, 0.001f, 2.1f, -0.2f);
                Box(Ink.Cyan, -4.2f, 12.3f, 3.6f, 0.6f, 1.02f, 0.12f);
                Box(Ink.Cyan, 10.8f, 12f, 0.6f, 4f, 1.02f, -0.1f);
                Box(Ink.Green, 5.6f, 16.6f, 2.8f, 0.8f, 2.2f, -0.15f);
                Box(Ink.Cyan, -1.2f, 16f, 2.6f, 0.5f, 1.02f);
                // A wall with a window
                const float turned = 0.14f;
                void Part(float u, float w, float high, float low) => Box(Ink.Yellow, -6.8f + u * Mathf.Cos(turned), 7.4f - u * Mathf.Sin(turned), w, 0.7f, high, turned, low);
                Part(-1.25f, 0.8f, 2.5f, 0f); Part(1.25f, 0.8f, 2.5f, 0f); Part(0f, 1.7f, 0.95f, 0f); Part(0f, 1.7f, 2.5f, 1.85f);
                // The ramp up to the deck
                var ramp = Quad(1.7f * f, 4.3f * f, 1.1f, 2.1f);
                var tops = new float[4];
                for (int i = 0; i < 4; i++) tops[i] = ramp[i].y * f < 4.3f ? Deck : 0.02f;
                all.Add(new Solid(Ink.Blue, ramp, ramp, 0f, tops) { Walk = true, Ramp = true });
            }
            all.Add(new Solid(Ink.Blue, Quad(0f, 0f, 3f, 2.2f), Quad(0f, 0f, 3f, 2.2f), 0f, Deck) { Walk = true });
            all.Add(new Solid(Ink.Cyan, Quad(0f, 0f, 0.7f, 0.7f, 0.78f), Quad(0f, 0f, 0.45f, 0.45f, 0.78f), Deck, 2.75f));
            for (int who = 0; who < 2; who++)
            {
                float z = Tower(who).y;
                foreach (var (a, b, y0, y1) in new[] { (1.15f, 0.75f, 0f, 0.7f), (0.75f, 0.38f, 0.7f, 1.5f), (0.38f, 0.38f, 1.5f, 2.9f), (0.38f, 0.95f, 2.9f, 3.5f), (0.95f, 0.02f, 3.5f, 4.2f) })
                    all.Add(new Solid(Ink.Tower, Ring(z, a), Ring(z, b), y0, y1) { Tower = who });
            }
            Solids = all.ToArray();
        }

        /// <summary>How far a beam goes, and which of them it meets: -1 for the floor, -2 for nothing.</summary>
        public static float Trace(Vector3 from, Vector3 way, out int met, float far = 90f)
        {
            met = -2;
            for (int i = 0; i < Solids.Length; i++) { float t = Solids[i].Meets(from, way, far); if (t >= 0f) { far = t; met = i; } }
            if (way.y < 0f && -from.y / way.y < far) { far = -from.y / way.y; met = -1; }
            return far;
        }

        /// <summary>Nothing is between these two.</summary>
        public static bool Open(Vector3 a, Vector3 b)
        {
            float far = (b - a).magnitude;
            return far < 0.01f || Trace(a, (b - a) / far, out _, far) >= far - 0.01f;
        }
    }
}
