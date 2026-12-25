using System;

namespace Flesh.Sim
{
    public struct Vec
    {
        public double X, Y;
        public Vec(double x, double y) { X = x; Y = y; }
        public double Length => Math.Sqrt(X * X + Y * Y);
    }

    /// <summary>A line from A to B.</summary>
    public struct Seg
    {
        public double Ax, Ay, Bx, By;
        public Seg(double ax, double ay, double bx, double by) { Ax = ax; Ay = ay; Bx = bx; By = by; }
    }

    /// <summary>Two lines at their nearest: how far along each (0 to 1), the way from the second to the first, and how far that is.</summary>
    public struct Near { public double S, T, X, Y, D; }

    public static class Geo
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);
        public static double Or(double v, double instead) => v == 0 ? instead : v;
        /// <summary>The same angle, between minus and plus half a turn.</summary>
        public static double Turn(double a) { a %= Math.PI * 2; return a > Math.PI ? a - Math.PI * 2 : a < -Math.PI ? a + Math.PI * 2 : a; }

        public static Near Nearest(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy)
        {
            double ux = bx - ax, uy = by - ay, vx = dx - cx, vy = dy - cy, wx = ax - cx, wy = ay - cy;
            double a = Or(ux * ux + uy * uy, 1e-12), e = Or(vx * vx + vy * vy, 1e-12), f = vx * wx + vy * wy, c = ux * wx + uy * wy, b = ux * vx + uy * vy, den = a * e - b * b;
            double s = den > 1e-12 ? Clamp((b * f - c * e) / den, 0, 1) : 0, t = (b * s + f) / e;
            if (t < 0) { t = 0; s = Clamp(-c / a, 0, 1); } else if (t > 1) { t = 1; s = Clamp((b - c) / a, 0, 1); }
            double x = ax + ux * s - cx - vx * t, y = ay + uy * s - cy - vy * t;
            return new Near { S = s, T = t, X = x, Y = y, D = Hypot(x, y) };
        }

        /// <summary>How far a point is from a line.</summary>
        public static double Apart(double ax, double ay, double bx, double by, double x, double y)
        {
            double ux = bx - ax, uy = by - ay, t = Clamp(((x - ax) * ux + (y - ay) * uy) / Or(ux * ux + uy * uy, 1e-12), 0, 1);
            return Hypot(x - ax - ux * t, y - ay - uy * t);
        }

        /// <summary>Whether two lines cross, and how far along the first and the second.</summary>
        public static bool Cross(in Seg p, in Seg q, out double t, out double u)
        {
            double rx = p.Bx - p.Ax, ry = p.By - p.Ay, sx = q.Bx - q.Ax, sy = q.By - q.Ay, k = rx * sy - ry * sx;
            t = u = 0;
            if (Math.Abs(k) < 1e-9) return false;
            t = ((q.Ax - p.Ax) * sy - (q.Ay - p.Ay) * sx) / k; u = ((q.Ax - p.Ax) * ry - (q.Ay - p.Ay) * rx) / k;
            return t >= 0 && t <= 1 && u >= 0 && u <= 1;
        }
        public static bool Cross(in Seg p, in Seg q) => Cross(p, q, out _, out _);

        /// <summary>Elbow or knee: where a limb of two bones bends.</summary>
        public static Vec Bend(double ax, double ay, double bx, double by, double l1, double l2, double way)
        {
            double dx = bx - ax, dy = by - ay, d = Clamp(Hypot(dx, dy), 0.02, l1 + l2 - 1e-4);
            double a = (l1 * l1 - l2 * l2 + d * d) / (2 * d), h = Math.Sqrt(Math.Max(0, l1 * l1 - a * a)), n = Or(Hypot(dx, dy), 1);
            return new Vec(ax + dx / n * a - dy / n * h * way, ay + dy / n * a + dx / n * h * way);
        }
    }
}
