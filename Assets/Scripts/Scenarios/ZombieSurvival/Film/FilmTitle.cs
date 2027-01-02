using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieFilming
{
    /// <summary>
    /// The pictures that the title is made of (FilmTitle.shader does the rest): ZOMBIE and SURVIVAL, the blood that runs off the letters and what
    /// is thrown on the wall, and sparks. Only numbers: it can be made away from the main thread. The lines are those of Anton and Saira Stencil One, from Fonts.
    /// </summary>
    sealed class Title
    {
        public const int Wide = 2048, High = 1024, Low = 384, SplatWide = 1600, SplatHigh = 900, Drips = 24, Sparks = 40;

        /// <summary>r: the letters, g: the same, a little soft, b: very soft. The first row is the lowest.</summary>
        public readonly Color32[] Zombie, Survival, Splat;
        /// <summary>Where a drop starts, how far it runs, and when.</summary>
        public readonly Vector4[] Runs = new Vector4[Drips];
        readonly (float x, float y, float u, float v, float size, float life)[] sparks = new (float, float, float, float, float, float)[Sparks];

        long seed = 7;
        double Luck(double a = 0, double b = 1) { seed = seed * 48271 % 2147483647; return a + (b - a) * seed / 2147483647.0; }

        public Title()
        {
            Zombie = Word(High, 0.80f, 0.62f, (0, Z), (840, O), (1836, M), (3364, B), (4344, I), (4808, E));
            Survival = Word(Low, 0.80f, 0.56f, (0, S), (612, U), (1302, R), (1971, V), (2634, I2), (2964, V), (3587, A), (4274, L));
            Run(); Splat = Thrown();
            for (int i = 0; i < Sparks; i++) sparks[i] = ((float)Luck(-0.55, 0.55), (float)Luck(-0.36, -0.24), (float)Luck(-1.1, 1.1), (float)Luck(0.1, 1.25), (float)Luck(0.5, 1.1), (float)Luck(0.35, 1.5));
        }

        /// <summary>Where the sparks are, how big and how bright, so long after SURVIVAL has landed.</summary>
        public void Fly(Vector4[] to, float since)
        {
            float drag = (1f - Mathf.Exp(-since * 1.8f)) / 1.8f;
            for (int i = 0; i < Sparks; i++) { var s = sparks[i]; to[i] = since < 0f ? Vector4.zero : new Vector4(s.x + s.u * drag, s.y + s.v * drag - 0.42f * since * since, s.size, Mathf.Max(0f, 1f - since / s.life)); }
        }

        // ---------------------------------------------------------------- letters. Corners of closed lines, one line after a |; ~ is what a curve is pulled towards

        const string Z = "32,0 32,320 435,1436 71,1436 71,1760 806,1760 806,1452 396,324 789,324 789,0";
        const string O = "498,-16 ~287,-16 ~64,239 64,480 64,1316 ~64,1542 ~285,1776 498,1776 ~711,1776 ~932,1542 932,1316 932,480 ~932,239 ~709,-16 | 501,308 ~581,308 581,463 581,1322 ~581,1452 503,1452 ~415,1452 415,1319 415,461 ~415,379 ~455,308";
        const string M = "78,0 78,1760 614,1760 762,687 909,1760 1450,1760 1450,0 1128,0 1128,1268 926,0 610,0 396,1268 396,0";
        const string B = "78,0 78,1760 555,1760 ~747,1760 ~922,1573 922,1358 922,1281 ~922,1157 ~833,1003 742,979 ~861,949 ~942,728 942,569 ~942,398 ~878,142 ~710,0 555,0 | 422,1097 494,1097 ~543,1097 ~571,1173 571,1226 571,1403 ~571,1488 496,1488 422,1488 | 457,310 ~594,310 594,440 594,660 ~594,735 ~549,822 487,822 422,822 422,312 ~444,310";
        const string I = "62,0 62,1760 402,1760 402,0";
        const string E = "78,0 78,1760 782,1760 782,1420 436,1420 436,1077 768,1077 768,746 436,746 436,343 805,343 805,0";
        const string S = "423,541 ~377,543 349,543 ~313,543 281,541 281,696 306,696 ~388,696 476,685 ~504,681 539,674 539,530 ~506,534 | 374,203 ~374,224 ~368,243 ~354,250 337,252 214,267 ~105,279 67,338 ~50,363 ~38,435 38,487 ~38,598 95,647 ~141,687 239,694 239,493 ~239,480 ~241,462 244,457 ~247,451 ~261,446 275,445 413,428 ~456,422 ~510,404 529,385 ~574,338 574,218 ~574,91 518,40 ~493,17 ~422,-4 374,-7 | 135,1 ~84,6 58,11 58,157 ~117,152 193,147 ~241,145 261,145 ~315,145 332,148 332,-8 321,-8 ~221,-8";
        const string U = "99,64 ~74,99 ~62,207 62,314 62,688 262,688 262,274 ~262,237 264,203 ~266,176 ~280,152 297,149 ~312,145 345,145 368,145 ~376,145 386,147 386,-7 ~379,-8 366,-8 345,-8 ~240,-8 ~126,26 | 428,688 628,688 628,314 ~628,216 ~620,116 602,82 ~582,43 ~500,1 428,-5";
        const string R = "65,688 265,688 265,0 65,0 | 347,234 307,234 307,387 341,387 ~372,387 ~404,392 413,399 ~421,406 ~427,434 427,461 ~427,488 ~421,517 413,524 ~405,531 ~374,535 341,535 307,535 307,688 410,688 ~481,688 ~569,660 593,631 ~615,604 ~630,524 630,461 ~630,380 615,336 ~594,280 541,257 645,0 435,0";
        const string V = "200,29 ~187,69 177,107 145,217 ~129,271 120,298 ~112,328 107,343 5,688 209,688 396,0 209,0 | 357,305 458,688 658,688 556,343 519,217 ~501,159 486,107 ~476,69 463,29 454,0 440,0";
        const string I2 = "65,688 265,688 265,0 65,0";
        const string A = "221,688 238,688 317,414 202,0 2,0 | 446,122 279,122 321,276 401,276 283,688 466,688 685,0 481,0";
        const string L = "65,688 265,688 265,0 65,0 | 307,161 521,161 521,0 307,0";

        /// <summary>The word in the middle of a picture, taking up so much of it.</summary>
        static Color32[] Word(int high, float across, float up, params (int x, string lines)[] letters)
        {
            var loops = new List<List<Vector2>>(); Vector2 low = Vector2.one * 1e9f, top = Vector2.one * -1e9f;
            foreach (var (x, lines) in letters) foreach (var line in lines.Split('|')) loops.Add(Loop(line, x));
            foreach (var l in loops) foreach (var p in l) { low = new Vector2(Mathf.Min(low.x, p.x), Mathf.Min(low.y, p.y)); top = new Vector2(Mathf.Max(top.x, p.x), Mathf.Max(top.y, p.y)); }
            float sx = Wide * across / (top.x - low.x), sy = high * up / (top.y - low.y), ox = Wide * (1f - across) * 0.5f, oy = high * (1f - up) * 0.5f;
            var sum = new float[Wide * high + 2];
            foreach (var l in loops) for (int i = 0; i < l.Count; i++) { Vector2 a = l[i], b = l[(i + 1) % l.Count]; Edge(sum, high, (a.x - low.x) * sx + ox, (a.y - low.y) * sy + oy, (b.x - low.x) * sx + ox, (b.y - low.y) * sy + oy); }
            for (int y = 0; y < high; y++) { float run = 0f; for (int x = 0; x < Wide; x++) { int i = y * Wide + x; run += sum[i]; sum[i] = Mathf.Min(1f, Mathf.Abs(run)); } }
            float[] soft = Soften(sum, high, Wide * 0.0042f), wide = Soften(sum, high, Wide * 0.018f);
            var o = new Color32[Wide * high];
            for (int i = 0; i < o.Length; i++) o[i] = new Color32((byte)(sum[i] * 255f + 0.5f), (byte)(soft[i] * 255f + 0.5f), (byte)(wide[i] * 255f + 0.5f), 255);
            return o;
        }

        static List<Vector2> Loop(string line, int x)
        {
            var at = new List<Vector2>(); var on = new List<bool>();
            foreach (var word in line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                bool bent = word[0] == '~'; var two = word.Substring(bent ? 1 : 0).Split(',');
                var p = new Vector2(x + int.Parse(two[0], System.Globalization.CultureInfo.InvariantCulture), int.Parse(two[1], System.Globalization.CultureInfo.InvariantCulture));
                if (bent && on.Count > 0 && !on[on.Count - 1]) { at.Add((at[at.Count - 1] + p) * 0.5f); on.Add(true); } // between two of these there is a corner that isn't written down
                at.Add(p); on.Add(!bent);
            }
            var o = new List<Vector2>();
            for (int i = 0; i < at.Count; i++)
            {
                if (on[i]) { o.Add(at[i]); continue; }
                Vector2 a = at[i - 1], c = at[i], b = at[(i + 1) % at.Count];
                for (int k = 1; k < 12; k++) { float t = k / 12f, u = 1f - t; o.Add(a * (u * u) + c * (2f * u * t) + b * (t * t)); }
            }
            return o;
        }

        /// <summary>Adds what is to the right of a line, as the change from each dot to the next one in its row. Added up along the rows, that's the letters.</summary>
        static void Edge(float[] sum, int high, float x0, float y0, float x1, float y1)
        {
            if (y0 == y1) return;
            float way = 1f; if (y0 > y1) { way = -1f; (x0, x1) = (x1, x0); (y0, y1) = (y1, y0); }
            float slope = (x1 - x0) / (y1 - y0), x = x0;
            for (int y = (int)y0; y < Mathf.Min(high, Mathf.CeilToInt(y1)); y++)
            {
                float dy = Mathf.Min(y + 1f, y1) - Mathf.Max(y, y0), next = x + slope * dy, d = way * dy, a = Mathf.Min(x, next), b = Mathf.Max(x, next); int row = y * Wide, i0 = (int)a, i1 = Mathf.CeilToInt(b);
                if (i1 <= i0 + 1) { float mid = 0.5f * (x + next) - i0; sum[row + i0] += d - d * mid; sum[row + i0 + 1] += d * mid; }
                else
                {
                    float s = 1f / (b - a), f = 1f - (a - i0), first = 0.5f * s * f * f, last = b - i1 + 1f, end = 0.5f * s * last * last; sum[row + i0] += d * first;
                    if (i1 == i0 + 2) sum[row + i0 + 1] += d * (1f - first - end);
                    else { float second = s * (f + 0.5f); sum[row + i0 + 1] += d * (second - first); for (int i = i0 + 2; i < i1 - 1; i++) sum[row + i] += d * s; sum[row + i1 - 1] += d * (1f - (second + (i1 - i0 - 3) * s) - end); }
                    sum[row + i1] += d * end;
                }
                x = next;
            }
        }

        /// <summary>Three times the average of what's near: as good as a lens.</summary>
        static float[] Soften(float[] of, int high, float by)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt((Mathf.Sqrt(4f * by * by + 1f) - 1f) * 0.5f)); float share = 1f / (2 * r + 1);
            float[] a = new float[Wide * high], b = new float[Wide * high], col = new float[Wide]; Array.Copy(of, a, a.Length);
            for (int n = 0; n < 3; n++)
            {
                for (int y = 0; y < high; y++) { float run = 0f; int row = y * Wide; for (int x = -r; x < Wide; x++) { if (x + r < Wide) run += a[row + x + r]; if (x - r - 1 >= 0) run -= a[row + x - r - 1]; if (x >= 0) b[row + x] = run * share; } }
                Array.Clear(col, 0, Wide);
                for (int y = -r; y < high; y++) { int more = (y + r) * Wide, less = (y - r - 1) * Wide, row = y * Wide; bool m = y + r < high, l = y - r - 1 >= 0; for (int x = 0; x < Wide; x++) { if (m) col[x] += b[more + x]; if (l) col[x] -= b[less + x]; if (y >= 0) a[row + x] = Mathf.Clamp01(col[x] * share); } }
            }
            return a;
        }

        // ---------------------------------------------------------------- blood

        /// <summary>It runs off the undersides of the letters.</summary>
        void Run()
        {
            int n = 0; var under = new List<int>();
            for (int tries = 0; tries < 900 && n < Drips; tries++)
            {
                int x = (int)(Luck(0.1, 0.9) * Wide); under.Clear();
                for (int y = 1; y < High; y++) if (Zombie[y * Wide + x].r > 128 && Zombie[(y - 1) * Wide + x].r <= 128 && y > High * 0.02f) under.Add(y);
                if (under.Count == 0) continue;
                int from = Luck() < 0.72 ? under[0] : under[(int)(Luck() * under.Count)]; var at = new Vector2((x / (float)Wide - 0.5f) * 1.5f, (from / (float)High - 0.5f) * 0.75f + 0.004f);
                bool close = false; for (int i = 0; i < n; i++) close |= Mathf.Abs(Runs[i].x - at.x) < 0.022f;
                if (close) continue;
                float l = (float)Luck(); Runs[n++] = new Vector4(at.x, at.y, 0.02f + 0.16f * l * l, (float)Luck());
            }
        }

        /// <summary>And is thrown on the wall when the word lands.</summary>
        Color32[] Thrown()
        {
            var o = new float[SplatWide * SplatHigh];
            void Drop(double x, double y, double r, double turn, double stretch)
            {
                double c = Math.Cos(turn), s = Math.Sin(turn), a = r * stretch, reach = a + 1.5;
                for (int py = Math.Max(0, (int)(y - reach)); py <= Math.Min(SplatHigh - 1, (int)(y + reach)); py++)
                    for (int px = Math.Max(0, (int)(x - reach)); px <= Math.Min(SplatWide - 1, (int)(x + reach)); px++)
                    {
                        double dx = px + 0.5 - x, dy = py + 0.5 - y, u = (dx * c + dy * s) / a, v = (dy * c - dx * s) / r, f = Math.Sqrt(u * u + v * v), steep = f < 1e-6 ? 1 / r : Math.Sqrt(u * u / (a * a) + v * v / (r * r)) / f;
                        float k = Mathf.Clamp01((float)((1 - f) / steep) + 0.5f); int i = (SplatHigh - 1 - py) * SplatWide + px; o[i] += (1f - o[i]) * k;
                    }
            }
            for (int i = 0; i < 430; i++)
            {
                double a = Luck(0, 6.283), far = 230 + 620 * Math.Pow(Luck(), 1.5), x = 800 + Math.Cos(a) * far * 1.25, y = 440 + Math.Sin(a) * far * 0.62, r = 1 + 13 * Math.Pow(Luck(), 6) * (1.3 - far / 900);
                Drop(x, y, Math.Max(r, 0.8), Math.Atan2(Math.Sin(a) * 0.62, Math.Cos(a) * 1.25), 1 + Luck(0, 3) * far / 700);
                if (Luck() < 0.05) for (int k = 0; k < 9; k++) Drop(x + Luck(-26, 26), y + Luck(-22, 22), Luck(1, 4), 0, 1);
            }
            var px8 = new Color32[o.Length]; for (int i = 0; i < o.Length; i++) { byte v = (byte)(o[i] * 255f + 0.5f); px8[i] = new Color32(v, v, v, 255); }
            return px8;
        }
    }
}
