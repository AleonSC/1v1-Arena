using System.Collections.Generic;
using UnityEngine;

namespace Splash
{
    /// <summary>
    /// Where they fight: a floor of slabs high up, stone pillars over a sea of cloud, and a sky of dots. Drawn once; it only ever moves.
    /// Each layer is as wide as Tile and goes on again after that.
    /// </summary>
    public static class Place
    {
        public const float Tile = 1800f;
        /// <summary>Where the ground is on the page, when the camera is at rest.</summary>
        public const float Ground = 592f;

        /// <summary>One layer: how much it moves with the camera, how high it hangs, and what is on it.</summary>
        public sealed class Layer { public Sheet Sheet; public float Moves, Y; }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>From the farthest to the nearest. They lie behind everything on the page, from `far` on, and 5 deep each.</summary>
        public static Layer[] Draw(float far) => new[]
        {
            new Layer { Sheet = Far(far - 6f), Moves = 0.18f, Y = -520f },
            new Layer { Sheet = Mid(far - 12f), Moves = 0.42f, Y = -590f },
            new Layer { Sheet = Floor(far - 18f), Moves = 1f, Y = -26f },
        };

        /// <summary>The sky stays where it is. As wide as the page.</summary>
        public static Sheet Sky(float far, float wide)
        {
            var g = new Sheet(far, 5f, 400);
            const float Dots = 9.4f;
            g.Box(0f, 300f, wide, 420f, Look.P);
            g.Fade(0f, 0f, wide, 330f, new Fill(Look.P, 0.31f), new Fill(Look.P, 0.03f), Dots);
            float sun = wide * 0.64f;
            g.Oval(sun, 235f, 128f, 128f, Look.P);
            var R = new Dice(4);
            Vector2[] a = new Vector2[9], b = new Vector2[9];
            for (int i = 0; i < 10; i++)
            {
                float y = 60f + i * 40f + R.Next() * 20f, x = R.Next() * wide, w = 260f + R.Next() * 420f;
                for (int j = 0; j < 6; j++)
                {
                    float l = w * (0.4f + R.Next() * 0.6f), px = x + R.Off() * w * 0.6f, py = y + j * 6f - 15f, h = 4f + R.Next() * 12f;
                    for (int k = 0; k < 9; k++) { float t = k / 8f, up = 2f * t * (1f - t); a[k] = V(px - l / 2f + l * t, py - h * 2f * up); b[k] = V(px - l / 2f + l * t, py + h * up); }
                    g.Band(a, b, 9, Look.White);
                }
            }
            return g;
        }

        // ---------------------------------------------------------------- pillars

        struct Stone { public Fill Ink, Lit, Shade, Leaf, Under; public float Line; public int Marks; public bool Tree; }

        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, float t) => a * ((1f - t) * (1f - t)) + b * (2f * t * (1f - t)) + c * (t * t);

        static void Pillar(Sheet g, int seed, float x, float top, float w, float low, in Stone c)
        {
            const int N = 10;
            var R = new Dice(seed);
            Vector2[] l = new Vector2[N], r = new Vector2[N], s = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), y = Mathf.Lerp(top, low, u), half = w * (0.62f + 0.38f * u) * (0.9f + R.Next() * 0.22f) / 2f;
                l[i] = V(x - half + R.Off() * w * 0.12f, y); r[i] = V(x + half + R.Off() * w * 0.12f, y + R.Off() * 20f);
                s[i] = V(r[i].x - w * (0.34f + 0.16f * (i * 7 % 3 - 1)), r[i].y);
            }
            g.Part(l, r, N, new Pair(c.Lit), c.Ink, 0f, 0f, c.Line * 1.4f);
            for (int i = 0; i < N; i++) r[i].x += w;
            g.Band(s, r, N, c.Shade, true);
            for (int i = 0; i < c.Marks; i++)
            {
                float px = x + R.Off() * w * 0.95f, y = Mathf.Lerp(top, low, R.Next()), h = 30f + R.Next() * 110f;
                g.Pen(V(px, y), V(px + R.Off() * 16f, y + h * 0.5f), V(px + R.Off() * 14f, y + h), c.Line * (1f + R.Next() * 1.6f), c.Ink);
            }
            for (int i = 0; i < c.Marks * 0.3f; i++)
            {
                float y = Mathf.Lerp(top + 20f, low, R.Next()), px = x + R.Off() * w * 0.7f;
                g.Pen(V(px - 26f, y), V(px, y + 7f), V(px + 24f, y - 2f), c.Line * 1.4f, c.Ink);
            }
            if (!c.Tree) return;
            var leaves = new Pair(c.Leaf, c.Under); var ink = c.Ink; float line = c.Line * 1.4f;
            void Leaves(float bx, float by, float size)
            {
                var xy = new float[24];
                for (int i = 0; i < 12; i++) { float t = i / 12f * 6.2832f; xy[i * 2] = Mathf.Cos(t) * size * (i % 2 != 0 ? 1f : 0.8f); xy[i * 2 + 1] = Mathf.Sin(t) * size * 0.42f * (i % 2 != 0 ? 1f : 0.75f); }
                g.Save(); g.Move(bx, by); g.Part(Shape.Round(0.17f, xy), leaves, ink, size * 0.12f, size * 0.16f, line); g.Restore();
            }
            float e = R.Next() > 0.5f ? 1f : -1f, tx = x + e * w * 0.1f;
            g.Pen(V(tx, top + 14f), V(tx + e * 14f, top - 34f), V(tx + e * 44f, top - 74f), 13f, c.Ink, 0.02f, false);
            Leaves(tx + e * 14f, top - 40f, 34f); Leaves(tx + e * 52f, top - 70f, 44f); Leaves(tx + e * 24f, top - 92f, 32f); Leaves(x - w * 0.2f, top + 2f, w * 0.24f); Leaves(x + w * 0.2f, top + 5f, w * 0.2f);
        }

        /// <summary>A bank of cloud: every lump inked first, then filled, so that only its upper edge keeps a line.</summary>
        static void Clouds(Sheet g, float y, int seed, Fill ink, float line, float s = 1f)
        {
            var R = new Dice(seed);
            for (int row = 0; row < 2; row++)
            {
                var a = new List<Vector3>();
                for (int i = 0; i < 30; i++) a.Add(new Vector3(i * Tile / 30f + R.Next() * 40f, y + row * 30f * s + R.Off() * 26f, (24f + R.Next() * 40f) * s));
                for (int pass = 0; pass < 2; pass++)
                    foreach (var q in a)
                    {
                        float p = pass == 0 ? line : 0f;
                        for (int o = -1; o < 2; o++) { float x = q.x + o * Tile; if (x > -120f && x < Tile + 120f) g.Oval(x, q.y, q.z * 1.5f + p, q.z + p, pass == 0 ? ink : Look.P); }
                    }
            }
            g.Box(-1f, y + 34f * s, Tile + 2f, 420f, Look.P);
            for (int i = 0; i < 26; i++)
            {
                float px = R.Next() * (Tile - 80f), py = y + 8f + R.Next() * 60f * s, w = 20f + R.Next() * 46f;
                g.Pen(V(px, py), V(px + w * 0.5f, py - 9f), V(px + w, py - 1f), line * 1.5f, ink, 0.35f, false);
            }
        }

        static void Again(float x, float w, System.Action<float> draw) { for (int o = -1; o < 2; o++) if (x + o * Tile > -w && x + o * Tile < Tile + w) draw(x + o * Tile); }

        static Sheet Far(float z)
        {
            var g = new Sheet(z, 5f, 1500);
            var c = new Stone { Ink = Fill.Hex(0x8c8c90), Lit = Fill.Hex(0xe9e9e6), Shade = Fill.Hex(0xc9c9c8), Line = 1f, Marks = 9 };
            var R = new Dice(11);
            for (int i = 0; i < 13; i++)
            {
                float x = i * Tile / 13f + R.Next() * 60f, top = 170f + R.Next() * 230f, w = 50f + R.Next() * 80f;
                int seed = (int)(R.Next() * 99f);
                Again(x, w, at => Pillar(g, seed, at, top, w, 640f, c));
            }
            Clouds(g, 520f, 5, Fill.Hex(0x9a9a9d), 2f, 0.7f);
            return g;
        }

        static readonly float[] Pillars = { 70, 250, 170, 3, 330, 420, 130, 8, 640, 180, 210, 21, 900, 470, 120, 5, 1190, 300, 190, 31, 1480, 390, 150, 13, 1650, 210, 130, 44 };

        static Sheet Mid(float z)
        {
            var g = new Sheet(z, 5f, 1500);
            var c = new Stone { Ink = Look.K, Lit = Look.P, Shade = Fill.Hex(0x77777b), Leaf = Fill.Hex(0x3a3a3e), Under = Look.K, Line = 1.7f, Marks = 34, Tree = true };
            for (int i = 0; i < Pillars.Length; i += 4)
            {
                int j = i;
                Again(Pillars[i], 260f, at => Pillar(g, (int)Pillars[j + 3], at, Pillars[j + 1], Pillars[j + 2], 700f, c));
            }
            Clouds(g, 560f, 9, Look.K, 3f);
            return g;
        }

        // ---------------------------------------------------------------- the floor

        static readonly float[] Rows = { 34, 70, 150, 70, 128, 200, 128, 214, 300, 214, 336, 450, 336, 420, 600 };

        static Sheet Floor(float z)
        {
            var g = new Sheet(z, 5f, 1500);
            var R = new Dice(17);
            const int N = 45;
            Vector2[] a = new Vector2[N + 1], b = new Vector2[N + 1];
            Fill grey = Fill.Hex(0xcfcfcc), ink = Look.K;
            for (int i = 0; i <= N; i++) { a[i] = V(i * Tile / N, 26f + (i % N != 0 ? R.Next() * 9f : 0f)); b[i] = V(a[i].x, 900f); }
            g.Band(a, b, N + 1, Look.P);
            for (int i = 0; i <= N; i++) { b[i] = a[i] + V(0f, 3f); a[i].y -= 3f; }
            g.Band(a, b, N + 1, ink);
            for (int i = 0; i < 40; i++)
            {
                float x = R.Next() * Tile, y = 48f + R.Next() * 300f, w = 60f + R.Next() * 200f;
                Again(x, w, at => g.Quad(V(at - w, y), V(at - w * 0.3f, y - 5f - y * 0.02f), V(at + w, y + 2f), V(at + w * 0.2f, y + 5f + y * 0.02f), grey));
            }
            foreach (float y in new[] { 70f, 128f, 214f, 336f })
            {
                float h = (1.5f + y / 90f) / 2f;
                for (int i = 0; i <= 30; i++) { float at = y + (i % 30 != 0 ? R.Off() * 5f : 0f); a[i] = V(i * 60f, at - h); b[i] = V(i * 60f, at + h); }
                g.Band(a, b, 31, ink);
            }
            for (int j = 0; j < 5; j++)
            {
                float top = Rows[j * 3], low = Rows[j * 3 + 1], every = Rows[j * 3 + 2], h = low - top;
                for (int i = 0; i < Tile / every; i++)
                {
                    float x = i * every + j * 67f;
                    g.Pen(V(x, top), V(x + 4f, (top + low) / 2f), V(x - 2f, low), 3f + j, ink, 0.1f, false);
                    if (R.Next() <= 0.4f) continue;
                    float q = x + R.Next() * every * 0.7f + 20f;
                    g.Pen(V(q, top + 6f), V(q + 16f, top + h * 0.5f), V(q + 34f, low - 4f), 2.5f + j * 0.7f, ink, 0.35f, false);
                    g.Pen(V(q + 18f, top + h * 0.4f), V(q + 44f, top + h * 0.45f), V(q + 60f, top + h * 0.3f), 2f + j * 0.6f, ink, 0.35f, false);
                }
            }
            return g;
        }
    }
}
