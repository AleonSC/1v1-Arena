using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SprayFilming
{
    /// <summary>
    /// SPRAY over RUSH, as lines a can follows. Gives a picture of when each spot gets its paint and how thick (for FilmTitle.shader), and where
    /// each can is at any moment. Everything lies in the frame: x from 0 to 16, y from 0 to 9.
    /// </summary>
    sealed class Letters
    {
        public const float Wide = 16f, Tall = 9f;
        public const int W = 1920, H = 1080;
        const float Fat = 0.31f; // half as wide as a line of paint

        sealed class Line { public List<Vector2> At = new List<Vector2>(); public float From, To, Long; }
        readonly List<Line>[] words = { new List<Line>(), new List<Line>() };

        // Corner to corner (true) or round. In a box from 0,0 to 1,1.
        static readonly Dictionary<char, (bool corners, float[] at)[]> alphabet = new Dictionary<char, (bool, float[])[]>
        {
            ['S'] = new[] { (false, new[] { 0.94f,0.82f, 0.66f,1.0f, 0.28f,0.97f, 0.08f,0.76f, 0.26f,0.57f, 0.66f,0.46f, 0.93f,0.27f, 0.76f,0.04f, 0.38f,0.0f, 0.02f,0.17f }) },
            ['P'] = new[] { (true, new[] { 0.16f,0.96f, 0.10f,-0.04f }), (false, new[] { 0.0f,0.92f, 0.42f,1.03f, 0.88f,0.92f, 0.95f,0.66f, 0.68f,0.45f, 0.20f,0.43f }) },
            ['R'] = new[] { (true, new[] { 0.16f,0.96f, 0.10f,-0.02f }), (false, new[] { 0.0f,0.92f, 0.42f,1.03f, 0.86f,0.92f, 0.92f,0.68f, 0.66f,0.50f, 0.28f,0.46f }), (true, new[] { 0.42f,0.47f, 0.98f,-0.04f }) },
            ['A'] = new[] { (true, new[] { 0.0f,-0.03f, 0.50f,1.02f, 1.0f,-0.03f }), (true, new[] { 0.22f,0.29f, 0.80f,0.32f }) },
            ['Y'] = new[] { (true, new[] { 0.0f,1.0f, 0.47f,0.50f }), (true, new[] { 1.0f,1.03f, 0.47f,0.50f, 0.36f,-0.10f }) },
            ['U'] = new[] { (false, new[] { 0.06f,1.0f, 0.03f,0.62f, 0.06f,0.26f, 0.24f,0.03f, 0.56f,0.0f, 0.84f,0.13f, 0.95f,0.42f, 0.97f,1.02f }) },
            ['H'] = new[] { (true, new[] { 0.10f,1.02f, 0.05f,-0.03f }), (true, new[] { 0.95f,1.04f, 0.90f,-0.05f }), (true, new[] { 0.10f,0.50f, 0.90f,0.55f }) },
        };

        public Letters()
        {
            Word(0, "SPRAY", 2.45f, 5.05f, 1.72f, 2.42f, 0.55f);
            Word(1, "RUSH", 4.10f, 1.45f, 1.80f, 2.46f, 0.62f);
        }

        void Word(int who, string text, float x, float y, float wide, float tall, float gap)
        {
            var lines = words[who];
            var luck = new System.Random(5 + who);
            float each = 1f / text.Length;
            for (int k = 0; k < text.Length; k++)
            {
                float lift = ((float)luck.NextDouble() - 0.5f) * 0.26f + k * 0.07f, turn = ((float)luck.NextDouble() - 0.5f) * 0.12f + 0.03f;
                var strokes = alphabet[text[k]].Select(a =>
                {
                    var c = Enumerable.Range(0, a.at.Length / 2).Select(i => new Vector2(a.at[i * 2], a.at[i * 2 + 1])).ToArray();
                    var l = new Line();
                    for (int i = 0; i + 1 < c.Length; i++)
                        for (int s = 0; s < 40; s++)
                        {
                            float t = s / 40f;
                            Vector2 p0 = c[Math.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Math.Min(i + 2, c.Length - 1)];
                            l.At.Add(a.corners ? p1 + (p2 - p1) * t : (p1 * 2f + (p2 - p0) * t + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * (t * t) + (p1 * 3f - p0 - p2 * 3f + p3) * (t * t * t)) * 0.5f);
                        }
                    l.At.Add(c[c.Length - 1]);
                    for (int i = 0; i < l.At.Count; i++)
                    {
                        var p = l.At[i];
                        float px = p.x * wide + (p.y - 0.5f) * 0.30f, py = p.y * tall;
                        float mx = px - wide * 0.5f, my = py - tall * 0.5f;
                        l.At[i] = new Vector2(x + k * (wide + gap) + wide * 0.5f + mx - my * turn, y + lift + tall * 0.5f + my + mx * turn);
                        if (i > 0) l.Long += (l.At[i] - l.At[i - 1]).magnitude;
                    }
                    return l;
                }).ToList();
                // A letter fills its share of the word, less a moment between lines to lift the can.
                const float lifted = 0.13f;
                float all = strokes.Sum(l => l.Long), now = k * each, work = each * (1f - lifted * strokes.Count);
                foreach (var l in strokes) { l.From = now; now = l.To = now + work * l.Long / all; now += each * lifted; }
                lines.AddRange(strokes);
            }
        }

        static Vector2 On(Line l, float k)
        {
            k = k * k * (3f - 2f * k) * 0.35f + k * 0.65f;
            float at = Mathf.Clamp01(k) * (l.At.Count - 1); int i = Math.Min((int)at, l.At.Count - 2);
            return l.At[i] + (l.At[i + 1] - l.At[i]) * (at - i);
        }

        /// <summary>Where a can points at this moment of its word, and is it spraying?</summary>
        public (Vector2 at, bool on) Pen(int who, float t)
        {
            var lines = words[who];
            if (t <= lines[0].From) return (lines[0].At[0], false);
            for (int i = 0; i < lines.Count; i++)
            {
                if (t < lines[i].To) return (On(lines[i], (t - lines[i].From) / (lines[i].To - lines[i].From)), true);
                if (i + 1 < lines.Count && t < lines[i + 1].From)
                {
                    float k = Mathf.SmoothStep(0f, 1f, (t - lines[i].To) / (lines[i + 1].From - lines[i].To));
                    var a = lines[i].At[lines[i].At.Count - 1];
                    return (a + (lines[i + 1].At[0] - a) * k, false);
                }
            }
            var last = lines[lines.Count - 1];
            return (last.At[last.At.Count - 1], false);
        }

        /// <summary>From when to when the cans hiss, in shares of the word.</summary>
        public IEnumerable<(float from, float to)> Hisses(int who) => words[who].Select(l => (l.From, l.To));

        /// <summary>Some places in a word, for paint to fly off.</summary>
        public Vector2 Somewhere(int who, float a, float b)
        {
            var l = words[who][Math.Min((int)(a * words[who].Count), words[who].Count - 1)];
            return On(l, b);
        }

        /// <summary>W by H. Takes a second: not for the main thread.</summary>
        public Color32[] Picture()
        {
            const float scale = W / Wide;
            var when = new float[W * H]; var thick = new float[W * H]; var shade = new float[W * H]; var whose = new float[W * H]; var near = new float[W * H]; var late = new float[W * H];
            for (int i = 0; i < when.Length; i++) { when[i] = 2f; near[i] = 1e9f; }
            var rough = Rough();
            float Noise(float x, float y) => rough[((int)x & 255) + ((int)y & 255) * 256];

            void Dab(Vector2 at, float t, int who, float radius, float most, float ragged)
            {
                float r = radius * scale, reach = r * 2.1f; int x0 = Math.Max(0, (int)(at.x * scale - reach)), x1 = Math.Min(W - 1, (int)(at.x * scale + reach)), y0 = Math.Max(0, (int)(at.y * scale - reach)), y1 = Math.Min(H - 1, (int)(at.y * scale + reach));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x - at.x * scale, dy = y - at.y * scale, d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (d > 2.1f) continue;
                        int i = x + y * W;
                        float edge = d + (ragged > 0f ? Noise(x * 0.9f, y * 0.9f) * ragged : 0f), k = most * (1f - Mathf.SmoothStep(0f, 1f, (edge - 0.80f) / 0.26f)), s = Mathf.Clamp01((2.1f - d) / 1.15f); s *= s;
                        if (d < 1.05f && k > 0.02f) { if (t < when[i]) when[i] = t; whose[i] = who; near[i] = 0f; }
                        else if (d < near[i]) { near[i] = d; late[i] = t; whose[i] = who; }
                        if (k > thick[i]) thick[i] = k;
                        if (s > shade[i]) shade[i] = s;
                    }
            }

            var luck = new System.Random(11);
            float Luck(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            for (int who = 0; who < 2; who++)
                foreach (var l in words[who])
                {
                    int n = (int)(l.Long / 0.022f);
                    for (int i = 0; i <= n; i++)
                    {
                        float k = (float)i / n;
                        Dab(On(l, k), Mathf.Lerp(l.From, l.To, k), who, Fat * (1f + 0.05f * Mathf.Sin(k * 9f)), 1f, 0.35f);
                    }
                    // Specks that miss.
                    for (int i = 0; i < l.Long * 62f; i++)
                    {
                        float k = Luck(0f, 1f), a = Luck(0f, 6.28f), far = Fat * (0.95f + 1.1f * Luck(0f, 1f) * Luck(0f, 1f));
                        Dab(On(l, k) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far, Mathf.Lerp(l.From, l.To, k) + 0.003f, who, Luck(0.008f, 0.030f) * (Luck(0f, 1f) < 0.08f ? 1.9f : 1f), Luck(0.5f, 1f), 0f);
                    }
                    // And runs, from where a line is lowest.
                    int runs = luck.Next(1, 3);
                    for (int q = 0; q < runs; q++)
                    {
                        float k = Luck(0f, 1f); var from = On(l, k);
                        for (int tries = 0; tries < 6; tries++) { float k2 = Luck(0.03f, 0.97f); var other = On(l, k2); if (other.y < from.y) { k = k2; from = other; } }
                        float far = Fat + Luck(0.22f, 0.85f), wide = Luck(0.028f, 0.045f), start = Mathf.Lerp(l.From, l.To, k);
                        for (float d = Fat * 0.6f; d < far; d += 0.012f) Dab(from + new Vector2(0.01f * Mathf.Sin(d * 7f), -d), Mathf.Min(start + 0.02f + (d - Fat * 0.6f) * 0.38f, 1.2f), who, wide * (d > far - 0.06f ? 1.35f : 1f), 1f, 0f);
                    }
                }
            // Times go up to 1.25, so that there is room after the word for its last runs.
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(Mathf.Clamp01((when[i] < 2f ? when[i] : late[i]) / 1.25f), thick[i], whose[i], shade[i]);
            return px;
        }

        /// <summary>Clouds on 256 by 256, for ragged edges: -0.5 to 0.5.</summary>
        static float[] Rough()
        {
            var all = new float[256 * 256];
            float Own(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xFFFF) / 65535f; } }
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float sum = 0f, share = 0.5f, total = 0f;
                    for (int o = 0, cell = 64; o < 5; o++, cell /= 2, share *= 0.5f)
                    {
                        int n = 256 / cell, ix = x / cell, iy = y / cell; float fx = Mathf.SmoothStep(0f, 1f, x % cell / (float)cell), fy = Mathf.SmoothStep(0f, 1f, y % cell / (float)cell);
                        sum += share * Mathf.Lerp(Mathf.Lerp(Own(ix, iy, o), Own((ix + 1) % n, iy, o), fx), Mathf.Lerp(Own(ix, (iy + 1) % n, o), Own((ix + 1) % n, (iy + 1) % n, o), fx), fy);
                        total += share;
                    }
                    all[x + y * 256] = sum / total - 0.5f;
                }
            return all;
        }
    }
}
