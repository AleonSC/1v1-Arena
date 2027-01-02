using System.Collections.Generic;
using UnityEngine;

namespace Doodle.Sim
{
    public enum Print { Lined, Graph, Music }

    /// <summary>What is printed on a sheet: it can't be rubbed out. (0, 0) is the top left, y goes down.</summary>
    public sealed class Sheet
    {
        public const float W = 1000f, H = 640f;

        public Print Print;
        public Vector2 Start, Exit;
        public Vector2[][] Walls;
        Route.Map bare;

        /// <summary>The way to the corner from everywhere, without any pencil.</summary>
        public Route.Map Bare => bare ??= Route.Find(this, null, 0f);

        static Vector2[] Line(params float[] v)
        {
            var p = new Vector2[v.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return p;
        }

        static readonly Vector2 Low = new Vector2(965f, 605f), High = new Vector2(965f, 35f);

        public static readonly Sheet[] All =
        {
            new Sheet { Print = Print.Lined, Start = new Vector2(80f, 100f), Exit = Low, Walls = new[] { Line(250, 0, 250, 420), Line(480, 640, 480, 220), Line(720, 0, 720, 420) } },
            new Sheet { Print = Print.Graph, Start = new Vector2(70f, 320f), Exit = High, Walls = new[]
            {
                Line(230, 130, 350, 130, 350, 250, 230, 250, 230, 130), Line(250, 410, 320, 520, 180, 520, 250, 410),
                Line(470, 290, 560, 230, 650, 290, 650, 410, 470, 410, 470, 290), Line(560, 0, 560, 110), Line(780, 90, 780, 330), Line(780, 480, 780, 640),
            } },
            new Sheet { Print = Print.Music, Start = new Vector2(70f, 320f), Exit = Low, Walls = new[]
            {
                Line(180, 210, 820, 210), Line(180, 430, 820, 430), Line(500, 0, 500, 110), Line(500, 530, 500, 640), Line(400, 280, 400, 360), Line(640, 210, 640, 340),
            } },
            new Sheet { Print = Print.Lined, Start = new Vector2(70f, 540f), Exit = High, Walls = new[] { Line(200, 640, 380, 290), Line(330, 0, 520, 350), Line(600, 640, 740, 270), Line(720, 0, 850, 190) } },
            new Sheet { Print = Print.Graph, Start = new Vector2(70f, 80f), Exit = Low, Walls = new[]
            {
                Line(330, 0, 330, 200), Line(330, 330, 330, 640), Line(330, 430, 560, 430), Line(560, 330, 560, 200, 800, 200), Line(760, 340, 760, 640),
            } },
        };

        /// <summary>The order they lie in: the same for both players.</summary>
        public static int[] Pile(int seed)
        {
            var order = new int[All.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            var dice = new System.Random(seed);
            for (int i = order.Length - 1; i > 0; i--) { int j = dice.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            return order;
        }
    }

    /// <summary>Lines and loops.</summary>
    public static class Shape
    {
        /// <summary>The spot on the line from a to b that is closest to p.</summary>
        public static Vector2 Near(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float l = d.sqrMagnitude;
            return l < 1e-6f ? a : a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / l);
        }

        public static float Length(List<Vector2> p)
        {
            float l = 0f;
            for (int i = 1; i < p.Count; i++) l += Vector2.Distance(p[i - 1], p[i]);
            return l;
        }

        public static float Area(List<Vector2> p)
        {
            float s = 0f;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) s += p[j].x * p[i].y - p[i].x * p[j].y;
            return Mathf.Abs(s) / 2f;
        }

        public static bool Inside(Vector2 at, List<Vector2> p)
        {
            bool hit = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if (p[i].y > at.y != p[j].y > at.y && at.x < (p[j].x - p[i].x) * (at.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) hit = !hit;
            return hit;
        }

        /// <summary>What a stroke turns into: a closed loop is a hole, a scribble is a tangle, and the rest is a wall.</summary>
        public static Kind Read(List<Vector2> p)
        {
            Vector2 low = p[0], high = p[0];
            foreach (var q in p) { low = new Vector2(Mathf.Min(low.x, q.x), Mathf.Min(low.y, q.y)); high = new Vector2(Mathf.Max(high.x, q.x), Mathf.Max(high.y, q.y)); }
            float length = Length(p), size = Mathf.Max(1f, (high - low).magnitude), area = Area(p);
            if (Vector2.Distance(p[0], p[p.Count - 1]) < Mathf.Max(26f, length * 0.2f) && area >= Rules.HoleLeast && area <= Rules.HoleMost
                && 4f * Mathf.PI * area / (length * length) > 0.35f) return Kind.Hole;
            return length / size > 2.6f && size < 170f ? Kind.Mud : Kind.Wall;
        }
    }
}
