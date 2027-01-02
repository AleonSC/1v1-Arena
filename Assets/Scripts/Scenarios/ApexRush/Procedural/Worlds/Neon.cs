using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Everything bent out of glass tube: lines, rings, pictures and signs. Every circuit has its own.</summary>
    public abstract partial class World
    {
        /// <summary>Pictures on a grid of 10 by 10: runs of points, `o x y r` for a ring.</summary>
        static readonly Dictionary<string, string> Pictures = new Dictionary<string, string>
        {
            ["cactus"] = "4,0 4,8 4.5,9 5.5,9 6,8 6,0; 4,3 2,3 1,4 1,6.5 1.6,7.1 2.2,6.5 2.2,4.6 4,4.6; 6,4 8,4 9,5 9,7.5 8.4,8.1 7.8,7.5 7.8,5.6 6,5.6",
            ["boot"] = "3,10 6.6,10 6,5.2 6.6,3.7 9.4,2.7 10,1.2 4.5,1 4.3,0 2.8,0 2.7,3 3.4,5.2 3,10; 3,8.7 6.4,8.7; 3.6,7.6 4.8,6.4 5.9,7.6",
            ["arrow"] = "0,7 6,7 6,9.4 10,5 6,0.6 6,3 0,3 0,7; 1.2,5 8,5",
            ["anchor"] = "5,0.4 5,8; 3,7 7,7; 1,3.6 1.6,1.8 3.2,0.7 5,0.3 6.8,0.7 8.4,1.8 9,3.6; 0.2,2.7 1,4 2.1,3; 7.9,3 9,4 9.8,2.7; o 5 9 1",
            ["fish"] = "0,2.6 1.6,5 0,7.4 3,5.8 5,7.4 7.6,7.2 10,5 7.6,2.8 5,2.6 3,4.2 0,2.6; 6.2,6.6 5.6,5 6.2,3.4; o 8 5.6 0.25",
            ["glass"] = "1,9 9,9 5,4 1,9; 5,4 5,0.6; 2.8,0.4 7.2,0.4; 2.7,7 7.3,7; 6.3,7.4 8.4,10.6; o 3.6 8 0.5",
            ["wave"] = "0,2 1.2,4.8 3.4,7 6,7.2 7.6,5.8 7.4,4.2 6,3.8; 0,1.4 10,1.4; 3,3 4.6,2.6 6.2,3 7.8,2.6 9.4,3",
            ["snow"] = "*",
            ["fir"] = "5,10 2.6,7 3.8,7 1.4,4 3,4 0,1 10,1 7,4 8.6,4 6.2,7 7.4,7 5,10; 5,1 5,-0.4",
            ["peaks"] = "0,0.6 3.4,7 5,4.4 7,9.4 10,0.6 0,0.6; 2.3,5 3,4.3 3.7,5.2 4.3,5.5; 5.9,7 6.6,6.2 7.3,7.2 7.9,6.8",
            ["cup"] = "2,6 2.4,1 6.6,1 7,6 2,6; 6.9,5 8.7,4.7 8.4,2.8 6.7,2.6; 3.4,7 3.9,8 3.3,9.2; 5.4,7 5.9,8 5.3,9.2",
            ["planet"] = "o 5 5 3; ~",
            ["rocket"] = "5,10 3.6,7.4 3.6,3 6.4,3 6.4,7.4 5,10; 3.6,4.8 2,2 3.6,3; 6.4,4.8 8,2 6.4,3; 4.2,2.6 5,0 5.8,2.6; o 5 6.4 0.8",
            ["star"] = "5,10 6.2,6.4 10,6.4 7,4 8,0.4 5,2.6 2,0.4 3,4 0,6.4 3.8,6.4 5,10",
            ["sun"] = "+",
            ["moon"] = "6.5,9.6 3.6,9 1.6,6.8 1.4,4 3,1.6 5.8,0.5 8.4,1.2 6,2.4 4.8,4.6 5,7.2 6.5,9.6",
            ["shoe"] = "2,1 1.2,4 1.4,7 3,9.2 5,10 7,9.2 8.6,7 8.8,4 8,1 6.4,1 7,4 6.8,6.4 5,8 3.2,6.4 3,4 3.6,1 2,1",
        };

        protected static readonly Color Ruby = C(1f, 0.10f, 0.06f), Rose = C(1f, 0.06f, 0.46f), Amber = C(1f, 0.46f, 0.05f), Lemon = C(1f, 0.74f, 0.10f), Lime = C(0.18f, 1f, 0.24f), Aqua = C(0.05f, 0.92f, 0.84f), Sky = C(0.10f, 0.50f, 1f), Violet = C(0.52f, 0.14f, 1f), Ice = C(0.42f, 0.82f, 1f);

        protected float Bright = 5.5f;

        /// <summary>The floor beside the road, and the metres from there to the nearest road.</summary>
        protected virtual float Floor(Vector3 p) => p.y;
        protected virtual float Room(Vector3 p) => 99f;

        protected void Tube(Vector3 a, Vector3 b, Color c, float r = 0.11f, float glow = 0)
        {
            MeshData mesh = Solid((a + b) / 2);
            mesh.Light(c, glow > 0 ? glow : Bright);
            Vector3 way = (b - a).normalized * r * 0.6f;
            mesh.Bar(a - way, b + way, r, 5);
        }

        protected void Tubes(Color c, float r, params Vector3[] points)
        {
            for (int i = 1; i < points.Length; i++) Tube(points[i - 1], points[i], c, r);
        }

        protected void Circle(Vector3 c, Vector3 x, Vector3 y, Color color, float r = 0.11f, int sides = 28, float from = 0, float to = 1)
        {
            Vector3 At(float t) => c + x * Mathf.Cos(t * Mathf.PI * 2) + y * Mathf.Sin(t * Mathf.PI * 2);
            for (int i = 0; i < sides; i++) Tube(At(Mathf.Lerp(from, to, (float)i / sides)), At(Mathf.Lerp(from, to, (i + 1f) / sides)), color, r);
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <param name="x">To the reader's right, one unit long.</param>
        protected void Picture(string name, Vector3 middle, Vector3 x, Vector3 y, float size, Color c, Color second, float r = 0)
        {
            float k = size / 10f;
            if (r <= 0) r = size * 0.014f;
            Vector3 P(float u, float v) => middle + x * ((u - 5) * k) + y * ((v - 5) * k);
            int part = 0;
            foreach (string run in Pictures[name].Split(';').Select(t => t.Trim()))
            {
                Color now = part++ == 0 ? c : second;
                if (run == "*")
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3 + Mathf.PI / 6;
                        Vector3 w = x * Mathf.Cos(a) + y * Mathf.Sin(a), n = y * Mathf.Cos(a) - x * Mathf.Sin(a);
                        Tube(middle, middle + w * (5 * k), c, r);
                        foreach (int side in new[] { -1, 1 }) foreach (float t in new[] { 2.1f, 3.5f }) Tube(middle + w * (t * k), middle + (w * (t + 1.2f) + n * (side * 1.2f)) * k, second, r);
                    }
                else if (run == "+")
                {
                    Circle(middle, x * (2.4f * k), y * (2.4f * k), c, r, 20);
                    for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Vector3 w = x * Mathf.Cos(a) + y * Mathf.Sin(a); Tube(middle + w * (3.2f * k), middle + w * ((i % 2 == 0 ? 5f : 4.2f) * k), second, r); }
                }
                else if (run == "~") Circle(middle, (x * 5.4f + y * 1.7f) * k, (y * 1.3f - x * 0.4f) * k, second, r, 30, 0.56f, 1.44f);
                else if (run[0] == 'o') { var q = run.Split(' '); Circle(P(F(q[1]), F(q[2])), x * (F(q[3]) * k), y * (F(q[3]) * k), now, r, 20); }
                else Tubes(now, r, run.Split(' ').Select(p => P(F(p.Split(',')[0]), F(p.Split(',')[1]))).ToArray());
            }
        }

        /// <summary>A sign on two legs: a picture, a word in one colour, and a smaller one under it in the other.</summary>
        /// <param name="face">The way you look when you read it.</param>
        protected void Sign(Vector3 foot, Vector3 face, string picture, string word, string under, float size, float high, Color c, Color second, bool legs = true)
        {
            Vector3 x = Vector3.Cross(Vector3.up, face).normalized, up = Vector3.up;
            float pic = picture == null ? 0 : size * 2.1f, text = word == null ? 0 : Mathf.Max(NeonText.Width(word, size), under == null ? 0 : NeonText.Width(under, size * 0.55f)), gap = pic > 0 && text > 0 ? size * 0.4f : 0;
            float wide = pic + gap + text, tall = Mathf.Max(pic, size * (under == null ? 1.0f : 1.85f)), hx = wide * 0.5f + size * 0.45f, hy = tall * 0.5f + size * 0.4f;
            Vector3 mid = foot + up * (high + hy);
            MeshData mesh = Solid(foot);
            mesh.Use(Stuff.Plain, C(0.16f, 0.16f, 0.19f), 0.5f, 0.4f);
            if (legs) foreach (int k in new[] { -1, 1 }) mesh.Bar(foot + x * (hx * 0.62f * k) - up * 3f, foot + x * (hx * 0.62f * k) + up * (high + 0.2f), 0.24f, 6);
            mesh.Use(Stuff.Plain, C(0.045f, 0.04f, 0.055f), 0.35f, 0.2f);
            mesh.Box(mid + face * 0.35f, x * hx, up * hy, face * 0.22f);
            Vector3 a = mid - x * hx - up * hy, b = mid + x * hx - up * hy, d = mid + x * hx + up * hy, e = mid - x * hx + up * hy;
            Tubes(second, 0.09f, a, b, d, e, a);
            if (picture != null) Picture(picture, mid + x * (-wide * 0.5f + pic * 0.5f), x, up, pic * 0.94f, c, second, size * 0.034f);
            if (word != null)
            {
                Vector3 at = mid + x * (wide * 0.5f - text * 0.5f) + up * (under == null ? 0 : size * 0.42f);
                NeonText.Write(Solid(foot), word, at, x, up, size, size * 0.055f, c, Bright);
                if (under != null) NeonText.Write(Solid(foot), under, at - up * (size * 0.95f), x, up, size * 0.55f, size * 0.04f, second, Bright);
            }
            Shine(mid - face * 5f, 20f + size * 5f, Color.Lerp(c, second, 0.35f), 1.0f);
        }

        /// <summary>One of those beside the road, turned a little towards it, if there is room.</summary>
        protected bool Roadside(float s, int side, float away, System.Action<Vector3, Vector3> put)
        {
            Frame f = track.At(s);
            float stand = track.Gap(0, s);
            if (stand > -140f && stand < 205f && away < 46f) return false;
            if (track.ForkAt(s, 45f) is Fork fork && fork.Side == side) return false;
            Vector3 flat = V(f.right.x, 0, f.right.z).normalized, ahead = Vector3.Cross(flat, Vector3.up), foot = f.pos + flat * (side * (W + away));
            foot.y = f.pos.y;
            if (Room(foot) < away * 0.62f) return false;
            foot.y = Floor(foot);
            if (foot.y > f.pos.y + 14f || foot.y < f.pos.y - 26f) return false;
            put(foot, (ahead + flat * (side * 0.30f)).normalized);
            return true;
        }

        /// <summary>All of them in turn, on the left and on the right, over the whole lap.</summary>
        protected readonly List<(float s, int side)> Stood = new List<(float, int)>();
        protected void Signs(float from, float step, float away, float size, (string picture, string word, string under, Color c, Color second)[] all)
        {
            int i = 0;
            for (float s = from; s < track.Length - 90f; s += step)
            {
                var it = all[i % all.Length];
                int side = i % 2 == 0 ? 1 : -1;
                float big = size * (0.85f + 0.35f * Relief.Hash(i, 3, 9)), y = track.At(s).pos.y;
                bool Try(int k) => Roadside(s, k, away + big * 2f, (foot, face) => Sign(foot, face, it.picture, it.word, it.under, big, Mathf.Max(3f, y - foot.y + 6.6f), it.c, it.second));
                if (Try(side)) { Stood.Add((s, side)); i++; }
                else if (Try(-side)) { Stood.Add((s, -side)); i++; }
            }
        }
    }
}
