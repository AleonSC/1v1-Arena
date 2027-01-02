using System;
using System.Collections.Generic;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>
    /// A light cycle and whoever lies on it, all worked out here: a skin over a row of rounded ribs, wheels without hubs turned on a lathe,
    /// and ribbons of light laid along them. The front is -z in here, until the end. About as large as that of Art/HalfLight/source/bike.js, but much finer.
    /// </summary>
    public sealed class HalfBike
    {
        /// <summary>Tint is lacquer in the rider's own colour.</summary>
        enum Part { Paint, Dark, Glow, Metal, Tint }

        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Part> parts = new List<Part>();

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Sin(float v) => Mathf.Sin(v);
        static float Cos(float v) => Mathf.Cos(v);
        const float Round = Mathf.PI * 2f;

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Part part)
        {
            at.Add(a); at.Add(b); at.Add(c); at.Add(a); at.Add(c); at.Add(d);
            for (int i = 0; i < 6; i++) parts.Add(part);
        }

        /// <summary>A surface from 0 to 1 both ways.</summary>
        void Sheet(int many, int wide, Func<float, float, Vector3> place, Part part)
        {
            for (int i = 0; i < many; i++) for (int j = 0; j < wide; j++)
            {
                float u = (float)i / many, u2 = (i + 1f) / many, v = (float)j / wide, v2 = (j + 1f) / wide;
                Quad(place(u, v), place(u, v2), place(u2, v2), place(u2, v), part);
            }
        }

        /// <summary>Through all of these without a corner. t: 0 to 1.</summary>
        static Vector3 Curve(Vector3[] p, float t)
        {
            float f = Mathf.Clamp01(t) * (p.Length - 1);
            int i = Mathf.Min((int)f, p.Length - 2);
            f -= i;
            Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2f - c, d = i + 2 < p.Length ? p[i + 2] : c * 2f - b;
            return (b * 2f + (c - a) * f + (a * 2f - b * 5f + c * 4f - d) * (f * f) + (b * 3f - a - c * 3f + d) * (f * f * f)) * 0.5f;
        }

        /// <summary>A limb or a pipe along a curve, from this thick to that, closed at its ends. flat: how high it is for its width.</summary>
        void Tube(Vector3[] path, float from, float to, Part part, float flat = 1f, int sides = 10)
        {
            int many = (path.Length - 1) * 6;
            Vector3 On(float u, float v)
            {
                Vector3 p = Curve(path, u), d = (Curve(path, Mathf.Min(1f, u + 0.02f)) - Curve(path, Mathf.Max(0f, u - 0.02f))).normalized;
                Vector3 side = Vector3.Cross(Mathf.Abs(d.x) > 0.9f ? V(0, 0, 1) : V(1, 0, 0), d).normalized, across = Vector3.Cross(d, side);
                float end = Mathf.Min(u, 1f - u) * many, r = Mathf.Lerp(from, to, u) * (end < 0.5f ? 0.001f : 1f);
                return p + side * (Cos(v * Round) * r * flat) + across * (Sin(v * Round) * r);
            }
            // The ends are drawn together within a step
            Sheet(many, sides, (u, v) => { float n = u * many; return On(n < 0.5f ? 0f : n > many - 0.5f ? 1f : u, v); }, part);
        }

        void Ball(Vector3 middle, Vector3 size, Part part, int fine = 12) =>
            Sheet(fine, fine + 4, (u, v) => middle + V(Cos(v * Round) * Sin(u * Mathf.PI) * size.x, Cos(u * Mathf.PI) * size.y, Sin(v * Round) * Sin(u * Mathf.PI) * size.z), part);

        /// <summary>A flat blade with an edge of light: from its root to its tip, each from front to back.</summary>
        void Fin(Vector3 front, Vector3 back, Vector3 tipFront, Vector3 tipBack, float thick, Part part)
        {
            var side = Vector3.Cross(back - front, tipFront - front).normalized * thick;
            Quad(front + side, back + side, tipBack + side * 0.4f, tipFront + side * 0.4f, part);
            Quad(front - side, back - side, tipBack - side * 0.4f, tipFront - side * 0.4f, part);
            Quad(front + side, front - side, tipFront - side * 0.4f, tipFront + side * 0.4f, part);
            Quad(tipFront + side * 0.4f, tipBack + side * 0.4f, tipBack - side * 0.4f, tipFront - side * 0.4f, Part.Glow);
            Quad(back + side, back - side, tipBack - side * 0.4f, tipBack + side * 0.4f, Part.Glow);
        }

        // ---- the body: how far along, how high, half as wide as it is, how far up and down from there
        static readonly float[][] ribs =
        {
            new[] { -2.62f, 1.02f, 0.02f, 0.02f, 0.02f }, new[] { -2.35f, 1.17f, 0.15f, 0.07f, 0.07f }, new[] { -1.95f, 1.38f, 0.22f, 0.10f, 0.07f }, new[] { -1.45f, 1.48f, 0.27f, 0.15f, 0.12f },
            new[] { -0.95f, 1.36f, 0.33f, 0.26f, 0.30f }, new[] { -0.40f, 1.14f, 0.36f, 0.30f, 0.34f }, new[] { 0.15f, 1.06f, 0.31f, 0.24f, 0.26f }, new[] { 0.65f, 1.18f, 0.26f, 0.20f, 0.20f },
            new[] { 1.15f, 1.50f, 0.25f, 0.15f, 0.11f }, new[] { 1.75f, 1.66f, 0.22f, 0.11f, 0.08f }, new[] { 2.30f, 1.77f, 0.13f, 0.06f, 0.05f }, new[] { 2.62f, 1.81f, 0.03f, 0.02f, 0.02f },
        };

        /// <summary>On the skin. u: 0 at the nose, 1 at the tail. a: 0 is the top, a quarter the right side, a half below. out: this far off it.</summary>
        static Vector3 Skin(float u, float a, float out_ = 0f)
        {
            float f = Mathf.Clamp01(u) * (ribs.Length - 1);
            int i = Mathf.Min((int)f, ribs.Length - 2);
            f -= i;
            float At(int k)
            {
                float b = ribs[i][k], c = ribs[i + 1][k], p = i > 0 ? ribs[i - 1][k] : b, d = i + 2 < ribs.Length ? ribs[i + 2][k] : c;
                return 0.5f * (2f * b + (c - p) * f + (2f * p - 5f * b + 4f * c - d) * f * f + (3f * b - p - 3f * c + d) * f * f * f);
            }
            // Between round and a box, with a keel
            float s = Sin(a * Round), t = Cos(a * Round), x = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.8f), y = Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), 0.85f);
            return V(x * (Mathf.Max(0.01f, At(2)) + out_), At(1) + y * (Mathf.Max(0.01f, t > 0f ? At(3) : At(4)) + out_), At(0));
        }

        /// <summary>Something laid onto the skin on both sides: from there to there, along which line, how wide.</summary>
        void Inlay(float from, float to, Func<float, float> line, Func<float, float> wide, Part part, float off = 0.008f)
        {
            for (int e = -1; e <= 1; e += 2)
            {
                float side = e;
                Sheet(40, wide(0.5f) > 0.05f ? 5 : 1, (u, v) => Skin(Mathf.Lerp(from, to, u), side * (line(u) + (v - 0.5f) * wide(u)), off), part);
            }
        }

        /// <summary>A wheel without a hub. Each ring on the lathe: how far to the side, how far out, as parts of its half width and its radius.</summary>
        void Wheel(float z, float r, float h)
        {
            void Turn(float x1, float r1, float x2, float r2, Part part, bool both = true)
            {
                for (int e = -1; e <= (both ? 1 : -1); e += 2)
                {
                    float side = e;
                    Sheet(72, 1, (u, v) => { float a = u * Round, far = r * Mathf.Lerp(r1, r2, v); return V(side * h * Mathf.Lerp(x1, x2, v), r + Cos(a) * far, z + Sin(a) * far); }, part);
                }
            }
            // The tyre, round, with two lines of light in its tread
            Turn(0f, 1f, 0.30f, 0.995f, Part.Dark); Turn(0.30f, 0.992f, 0.40f, 0.985f, Part.Glow); Turn(0.40f, 0.985f, 0.72f, 0.955f, Part.Dark);
            Turn(0.72f, 0.955f, 0.94f, 0.90f, Part.Dark); Turn(0.94f, 0.90f, 1f, 0.83f, Part.Dark);
            // The rim: a broad ring of light between two of metal, and a thin one inside
            Turn(1f, 0.83f, 1.04f, 0.80f, Part.Metal); Turn(1.04f, 0.80f, 1.04f, 0.70f, Part.Glow); Turn(1.04f, 0.70f, 0.96f, 0.66f, Part.Metal);
            Turn(0.96f, 0.66f, 0.70f, 0.62f, Part.Dark); Turn(0.70f, 0.62f, 0.25f, 0.61f, Part.Metal); Turn(-0.25f, 0.61f, 0.25f, 0.61f, Part.Glow, false);
            // Teeth on the metal
            for (int i = 0; i < 18; i++) for (int e = -1; e <= 1; e += 2)
            {
                float a = i / 18f * Round, b = a + 0.16f, x = e * h * 1.05f;
                Vector3 P(float w, float far) => V(x, r + Cos(w) * r * far, z + Sin(w) * r * far);
                Quad(P(a, 0.695f), P(b, 0.695f), P(b - 0.05f, 0.64f), P(a + 0.05f, 0.64f), Part.Dark);
            }
        }

        /// <summary>A guard round a wheel, from this angle to that (0: straight up, more: to the back), with a line of light along its middle and its edges.</summary>
        void Guard(float z, float r, float h, float far, float from, float to, Part part)
        {
            Vector3 P(float u, float v, float off)
            {
                float a = Mathf.Lerp(from, to, u), narrow = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 5f))) * 0.85f + 0.15f, x = (v * 2f - 1f) * narrow, out_ = far - 0.09f * x * x + off;
                return V(x * h, r + Cos(a) * out_, z + Sin(a) * out_);
            }
            Sheet(28, 8, (u, v) => P(u, v, 0f), part);
            Sheet(28, 8, (u, v) => P(u, v, -0.035f), Part.Dark);
            Sheet(28, 1, (u, v) => P(0.04f + u * 0.92f, 0.47f + v * 0.06f, 0.008f), Part.Glow);
            for (int e = 0; e < 2; e++) { float s = e; Sheet(28, 1, (u, v) => P(u, s, -0.04f * v), Part.Glow); }
        }

        HalfBike()
        {
            const float frontZ = -1.72f, frontR = 0.66f, backZ = 1.5f, backR = 0.74f;
            Wheel(frontZ, frontR, 0.17f);
            Wheel(backZ, backR, 0.27f);
            Guard(frontZ, frontR, 0.20f, frontR + 0.06f, -1.5f, 1.15f, Part.Tint);
            Guard(backZ, backR, 0.27f, backR + 0.07f, -0.95f, 0.75f, Part.Paint);

            // The skin, and what is laid onto it: a dark belly, a panel in the rider's colour, lines of light
            Sheet(66, 28, (u, v) => Skin(u, v), Part.Paint);
            Inlay(0.10f, 0.80f, u => 0.42f, u => 0.16f * Sin(u * Mathf.PI) + 0.001f, Part.Dark, 0.006f);
            Inlay(0.16f, 0.62f, u => 0.245f - 0.03f * u, u => 0.11f * Sin(Mathf.Pow(u, 0.7f) * Mathf.PI) + 0.001f, Part.Tint, 0.007f);
            Inlay(0.06f, 0.97f, u => 0.165f + 0.03f * Sin(u * 7f), u => 0.022f, Part.Glow, 0.013f);
            Inlay(0.14f, 0.66f, u => 0.315f - 0.045f * u, u => 0.016f, Part.Glow, 0.013f);
            Sheet(30, 1, (u, v) => Skin(0.02f + u * 0.24f, (v - 0.5f) * 0.05f, 0.012f), Part.Glow); // down the nose
            Sheet(24, 1, (u, v) => Skin(0.76f + u * 0.23f, (v - 0.5f) * 0.05f, 0.012f), Part.Glow); // and along the tail
            // A low screen of dark glass in front of the helmet
            Sheet(16, 12, (u, v) => { float a = (v - 0.5f) * 2f, w = 0.25f * (0.35f + 0.65f * Mathf.Sqrt(u)); return V(Sin(a * 1.35f) * w, 1.56f + u * 0.30f - (1f - Cos(a * 1.35f)) * (0.10f + 0.16f * u), -1.62f + 0.52f * u); }, Part.Metal);

            // The engine: ribs of metal with light between them
            Tube(new[] { V(0, 0.60f, -0.95f), V(0, 0.55f, -0.1f), V(0, 0.60f, 0.78f) }, 0.20f, 0.20f, Part.Dark, 1.05f, 14);
            for (int i = 0; i < 9; i++)
            {
                float z = -0.74f + i * 0.17f, big = 0.245f + 0.035f * Sin(i / 8f * Mathf.PI);
                Sheet(20, 1, (u, v) => V(Sin(u * Round) * big, 0.57f + Cos(u * Round) * big, z + v * 0.07f), Part.Metal);
                for (int e = 0; e < 2; e++) { float zz = z + e * 0.07f; Sheet(20, 1, (u, v) => V(Sin(u * Round) * Mathf.Lerp(big, 0.19f, v), 0.57f + Cos(u * Round) * Mathf.Lerp(big, 0.19f, v), zz), Part.Metal); }
                if (i < 8) Sheet(20, 1, (u, v) => V(Sin(u * Round) * 0.215f, 0.57f + Cos(u * Round) * 0.215f, z + 0.10f + v * 0.04f), Part.Glow);
            }

            for (int x = -1; x <= 1; x += 2)
            {
                // The fork: a bent blade down to the front wheel, with a line along it, and a second one of metal behind it
                Vector3 X(float a, float y, float z) => V(x * a, y, z);
                Tube(new[] { X(0.27f, 1.36f, -0.95f), X(0.30f, 1.16f, -1.28f), X(0.27f, 0.82f, -1.56f), X(0.225f, 0.66f, -1.76f) }, 0.10f, 0.055f, Part.Paint, 0.5f);
                Tube(new[] { X(0.325f, 1.33f, -0.99f), X(0.355f, 1.16f, -1.29f), X(0.32f, 0.83f, -1.57f) }, 0.018f, 0.014f, Part.Glow);
                Tube(new[] { X(0.22f, 1.10f, -0.85f), X(0.25f, 0.80f, -1.16f), X(0.22f, 0.50f, -1.48f) }, 0.045f, 0.035f, Part.Metal);
                // The arm to the back wheel, and a light upright at its end
                Tube(new[] { X(0.24f, 0.66f, 0.45f), X(0.34f, 0.60f, 0.92f), X(0.37f, 0.68f, 1.5f), X(0.35f, 0.80f, 1.98f) }, 0.15f, 0.07f, Part.Paint, 0.9f);
                Tube(new[] { X(0.42f, 0.64f, 0.75f), X(0.47f, 0.66f, 1.35f), X(0.425f, 0.80f, 1.96f) }, 0.022f, 0.022f, Part.Glow);
                Tube(new[] { X(0.25f, 0.95f, 0.55f), X(0.33f, 0.98f, 0.98f), X(0.34f, 0.84f, 1.42f) }, 0.05f, 0.04f, Part.Metal);
                Tube(new[] { X(0.35f, 0.62f, 2.03f), X(0.37f, 0.82f, 2.10f), X(0.34f, 1.02f, 2.06f) }, 0.035f, 0.025f, Part.Glow);
                // Two exhausts under the tail, glowing inside
                Tube(new[] { X(0.20f, 1.22f, 0.72f), X(0.25f, 1.42f, 1.25f), X(0.20f, 1.56f, 2.10f) }, 0.06f, 0.085f, Part.Metal, 1f, 14);
                Sheet(16, 1, (u, v) => X(0.20f + Sin(u * Round) * 0.062f * v, 1.565f + Cos(u * Round) * 0.062f * v, 2.135f), Part.Glow);
                // Winglets at the nose, and a tail that opens like a swallow's
                Fin(X(0.22f, 1.40f, -1.85f), X(0.27f, 1.38f, -1.30f), X(0.46f, 1.28f, -1.52f), X(0.47f, 1.28f, -1.22f), 0.018f, Part.Tint);
                Fin(X(0.16f, 1.66f, 1.35f), X(0.10f, 1.76f, 2.30f), X(0.42f, 1.94f, 2.30f), X(0.44f, 1.98f, 2.72f), 0.024f, Part.Paint);
                Fin(X(0.20f, 1.58f, 1.60f), X(0.15f, 1.64f, 2.15f), X(0.40f, 1.50f, 2.15f), X(0.41f, 1.50f, 2.40f), 0.018f, Part.Tint);

                // The rider's arms and legs, with a line of light down each, and pads where they bend
                Tube(new[] { X(0.27f, 1.90f, -0.30f), X(0.45f, 1.74f, -0.52f), X(0.44f, 1.56f, -0.84f), X(0.33f, 1.50f, -1.22f) }, 0.105f, 0.06f, Part.Dark);
                Tube(new[] { X(0.37f, 1.93f, -0.34f), X(0.55f, 1.77f, -0.54f), X(0.515f, 1.58f, -0.88f) }, 0.014f, 0.012f, Part.Glow);
                Ball(X(0.29f, 1.92f, -0.28f), V(0.13f, 0.11f, 0.15f), Part.Tint);
                Ball(X(0.47f, 1.62f, -0.72f), V(0.075f, 0.085f, 0.10f), Part.Paint);
                Ball(X(0.33f, 1.50f, -1.24f), V(0.07f, 0.06f, 0.09f), Part.Metal);
                Tube(new[] { X(0.19f, 1.58f, 0.86f), X(0.37f, 1.42f, 0.48f), X(0.43f, 1.16f, 0.06f), X(0.41f, 0.90f, 0.42f), X(0.38f, 0.62f, 0.86f) }, 0.155f, 0.065f, Part.Dark);
                Tube(new[] { X(0.36f, 1.56f, 0.72f), X(0.52f, 1.38f, 0.36f), X(0.545f, 1.17f, 0.02f) }, 0.014f, 0.014f, Part.Glow);
                Ball(X(0.44f, 1.17f, 0.03f), V(0.10f, 0.12f, 0.10f), Part.Paint);
                Ball(X(0.38f, 0.60f, 0.84f), V(0.075f, 0.07f, 0.17f), Part.Metal);
                Tube(new[] { X(0.475f, 1.00f, 0.28f), X(0.46f, 0.82f, 0.56f), X(0.44f, 0.66f, 0.78f) }, 0.014f, 0.012f, Part.Glow);
            }
            // The handlebars, the lamp, and the light at the very end
            Tube(new[] { V(-0.36f, 1.50f, -1.22f), V(0, 1.47f, -1.34f), V(0.36f, 1.50f, -1.22f) }, 0.03f, 0.03f, Part.Metal);
            Ball(V(0, 1.10f, -2.52f), V(0.10f, 0.035f, 0.06f), Part.Glow);
            Tube(new[] { V(-0.17f, 1.72f, 2.42f), V(0, 1.68f, 2.56f), V(0.17f, 1.72f, 2.42f) }, 0.028f, 0.028f, Part.Glow);

            // The rider lies along it: a back that narrows at the waist
            var back = new[] { V(0, 1.58f, 0.98f), V(0, 1.68f, 0.70f), V(0, 1.77f, 0.30f), V(0, 1.90f, -0.10f), V(0, 1.96f, -0.42f), V(0, 1.96f, -0.62f) };
            float Wide(float u) => 0.245f - 0.055f * Sin(u * Mathf.PI * 1.1f) + 0.13f * Mathf.Exp(-(u - 0.72f) * (u - 0.72f) * 30f);
            Vector3 Torso(float u, float a, float off)
            {
                float end = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(u * 8f + 0.02f, (1f - u) * 8f + 0.02f)));
                var p = Curve(back, u);
                return p + V(Sin(a * Round) * (Wide(u) * end + off), Cos(a * Round) * (0.19f * end + off), 0f);
            }
            Sheet(30, 18, (u, v) => Torso(u, v, 0f), Part.Dark);
            for (int x = -1; x <= 1; x += 2)
            {
                float side = x;
                Sheet(26, 1, (u, v) => Torso(0.10f + u * 0.72f, side * (0.115f + 0.03f * Sin(u * 5f) + v * 0.022f), 0.008f), Part.Glow);
                Sheet(14, 3, (u, v) => Torso(0.52f + u * 0.34f, side * (0.03f + v * 0.065f), 0.016f), Part.Paint); // plates on the shoulder blades
            }
            // A disc between them, its rim of light
            {
                Vector3 middle = V(0, 2.045f, 0.10f), up = V(0, 0.95f, 0.31f), on = V(0, 0.31f, -0.95f);
                void Disc(float r1, float h1, float r2, float h2, Part part) => Sheet(40, 1, (u, v) => middle + (V(1, 0, 0) * Sin(u * Round) + on * Cos(u * Round)) * Mathf.Lerp(r1, r2, v) + up * Mathf.Lerp(h1, h2, v), part);
                Disc(0.225f, -0.06f, 0.225f, 0.02f, Part.Metal); Disc(0.225f, 0.02f, 0.205f, 0.045f, Part.Metal); Disc(0.205f, 0.045f, 0.165f, 0.048f, Part.Glow);
                Disc(0.165f, 0.048f, 0.10f, 0.03f, Part.Dark); Disc(0.10f, 0.03f, 0.085f, 0.03f, Part.Glow); Disc(0.085f, 0.03f, 0.001f, 0.03f, Part.Metal);
            }
            // The helmet, long at the back, with a visor and lines round it
            Vector3 Helmet(float u, float v, float off)
            {
                float a = v * Round, s = Sin(u * Mathf.PI), z = Sin(a) * s;
                return V(Cos(a) * s * (0.215f + off), 2.15f + Cos(u * Mathf.PI) * (0.225f + off) - 0.05f * Mathf.Max(0f, z), -0.78f + z * (0.27f + off) + Mathf.Max(0f, z) * 0.10f);
            }
            Sheet(20, 32, (u, v) => Helmet(u, v, 0f), Part.Dark);
            Sheet(5, 18, (u, v) => Helmet(0.43f + u * 0.19f, 0.52f + v * 0.46f, 0.012f), Part.Metal);
            Sheet(1, 20, (u, v) => Helmet(0.405f + u * 0.025f, 0.51f + v * 0.48f, 0.016f), Part.Glow);
            for (int x = -1; x <= 1; x += 2)
            {
                float side = x;
                // Over the top to the back
                Sheet(1, 24, (u, v) => { float a = (v - 0.25f) * 2.6f; var q = V(side * (0.055f + 0.022f * u), 0f, 0f); return V(q.x, 2.15f + Cos(a) * 0.232f - 0.05f * Mathf.Max(0f, Sin(a)), -0.78f + Sin(a) * 0.28f + Mathf.Max(0f, Sin(a)) * 0.10f); }, Part.Glow);
                Ball(V(side * 0.205f, 2.10f, -0.74f), V(0.03f, 0.07f, 0.07f), Part.Tint, 8);
            }
        }

        static Color32 Of(Part part)
        {
            // The alpha says what it is made of: see HalfWorld.shader
            switch (part)
            {
                case Part.Paint: return HalfLook.Paint;
                case Part.Metal: return new Color32(128, 140, 158, 128);
                case Part.Tint: return new Color32(255, 255, 255, 64);
                case Part.Glow: return new Color32(255, 255, 255, 255);
                default: return HalfLook.Dark;
            }
        }

        static Mesh mesh;
        /// <summary>The front is z, up is y, the ground is y 0. As large as in the pictures.</summary>
        public static Mesh Mesh
        {
            get
            {
                if (mesh != null) return mesh;
                var b = new HalfBike();
                int n = b.at.Count;
                var p = new Vector3[n]; var face = new Vector3[n];
                var same = new Dictionary<(int, int, int, Part), List<int>>();
                for (int i = 0; i < n; i++) p[i] = new Vector3(b.at[i].x * 1.5f, b.at[i].y * 1.3f, b.at[i].z * -1.25f);
                for (int i = 0; i < n; i += 3)
                {
                    var f = Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]);
                    bool none = f.magnitude < 1e-7f; // drawn together at an end: the rest of its corner says which way it looks
                    f = none ? Vector3.zero : f / f.magnitude;
                    for (int q = i; q < i + 3; q++)
                    {
                        face[q] = f;
                        if (none) continue;
                        var key = (Mathf.RoundToInt(b.at[q].x * 1000f), Mathf.RoundToInt(b.at[q].y * 1000f), Mathf.RoundToInt(b.at[q].z * 1000f), b.parts[q]);
                        if (!same.TryGetValue(key, out var list)) same[key] = list = new List<int>();
                        list.Add(q);
                    }
                }
                // Round where it bends a little, sharp where it bends a lot
                var way = new Vector3[n];
                for (int i = 0; i < n; i++) way[i] = Vector3.up;
                foreach (var list in same.Values) foreach (int a in list) { var sum = Vector3.zero; foreach (int q in list) if (Vector3.Dot(face[q], face[a]) > 0.6f) sum += face[q]; way[a] = sum.normalized; }
                var heap = new HalfHeap();
                var kind = new Vector4(0f, 0f, 0f, (float)Kind.Bike);
                for (int i = 0; i < n; i += 3)
                {
                    if (face[i] == Vector3.zero) continue;
                    int c = heap.Corner(p[i], way[i], kind, Of(b.parts[i]));
                    heap.Corner(p[i + 1], way[i + 1], kind, Of(b.parts[i])); heap.Corner(p[i + 2], way[i + 2], kind, Of(b.parts[i]));
                    heap.Three(c, c + 1, c + 2);
                }
                return mesh = heap.Into(null);
            }
        }
    }
}
