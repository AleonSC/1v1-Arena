using System;
using UnityEngine;

namespace Tapes
{
    /// <summary>A sheet of pixels to paint on, dot by dot: every picture in Run It Back is made on one. x from the left, y from the top.</summary>
    public sealed class Pix
    {
        public readonly int W, H;
        public readonly Color32[] All;
        System.Random dice;

        public Pix(int w, int h, int seed = 3) { W = w; H = h; All = new Color32[w * h]; dice = new System.Random(seed); }
        public Pix(int w, int h, Color32 c, int seed = 3) : this(w, h, seed) => Fill(0, 0, w, h, c);

        public static Color32 C(int rgb, int a = 255) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8 & 255), (byte)(rgb & 255), (byte)a);
        public static Color32 Mix(Color32 a, Color32 b, float t) => new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t));
        /// <summary>Darker below 1, brighter above.</summary>
        public static Color32 Tone(Color32 c, float k) => k <= 1f ? Mix(new Color32(20, 8, 40, c.a), c, k) : Mix(c, new Color32(255, 244, 214, c.a), k - 1f);

        // ---------------------------------------------------------------- chance

        public float Any() => (float)dice.NextDouble();
        public float Any(float a, float b) => a + (b - a) * Any();
        public int Pick(int n) => dice.Next(n);
        public Color32 Pick(params int[] rgb) => C(rgb[dice.Next(rgb.Length)]);

        // ---------------------------------------------------------------- dots

        public Color32 this[int x, int y]
        {
            get => x < 0 || y < 0 || x >= W || y >= H ? default : All[(H - 1 - y) * W + x];
            set { if (x >= 0 && y >= 0 && x < W && y < H) All[(H - 1 - y) * W + x] = value; }
        }

        /// <summary>Over what is there.</summary>
        public void Dot(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || c.a == 0) return;
            int i = (H - 1 - y) * W + x;
            var o = All[i];
            if (c.a == 255 || o.a == 0) { All[i] = c; return; }
            float a = c.a / 255f;
            All[i] = new Color32((byte)(o.r + (c.r - o.r) * a), (byte)(o.g + (c.g - o.g) * a), (byte)(o.b + (c.b - o.b) * a), Math.Max(o.a, c.a));
        }

        public void Clear() => Array.Clear(All, 0, All.Length);
        public void Fill(int x, int y, int w, int h, Color32 c) { for (int j = Mathf.Max(0, y); j < Mathf.Min(H, y + h); j++) for (int i = Mathf.Max(0, x); i < Mathf.Min(W, x + w); i++) Dot(i, j, c); }
        public void Frame(int x, int y, int w, int h, Color32 c) { Fill(x, y, w, 1, c); Fill(x, y + h - 1, w, 1, c); Fill(x, y, 1, h, c); Fill(x + w - 1, y, 1, h, c); }

        public void Line(int x0, int y0, int x1, int y1, Color32 c, int thick = 1)
        {
            int n = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= n; i++) Fill(Mathf.RoundToInt(x0 + (x1 - x0) * i / (float)n) - thick / 2, Mathf.RoundToInt(y0 + (y1 - y0) * i / (float)n) - thick / 2, thick, thick, c);
        }

        public void Disc(float cx, float cy, float rx, float ry, Color32 c, float hole = 0f)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry; y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
                {
                    float a = (x + 0.5f - cx) / rx, b = (y + 0.5f - cy) / ry, d = a * a + b * b;
                    if (d <= 1f && d >= hole * hole) Dot(x, y, c);
                }
        }

        static readonly int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        /// <summary>True for this part of all dots, spread evenly.</summary>
        public static bool Spread(int x, int y, float part) => (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f < part;

        /// <summary>From one colour at the top to another at the bottom, in dots.</summary>
        public void Fade(int x, int y, int w, int h, Color32 top, Color32 low, int steps = 5)
        {
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float t = (j + 0.5f) / h * (steps - 1); int k = (int)t;
                    Dot(x + i, y + j, Mix(top, low, (k + (Spread(x + i, y + j, t - k) ? 1 : 0)) / (float)(steps - 1)));
                }
        }

        /// <summary>Here and there a dot, or a small clump.</summary>
        public void Speck(int x, int y, int w, int h, int n, Color32 c, int most = 1) { for (int i = 0; i < n; i++) { int s = 1 + dice.Next(most); Fill(x + dice.Next(w), y + dice.Next(h), s, s, c); } }

        /// <summary>A patch with an uneven edge.</summary>
        public void Blot(float cx, float cy, float r, Color32 c)
        {
            float a = Any(6.3f, 0f), b = Any(6.3f, 0f);
            for (int y = (int)(cy - r * 1.4f); y <= cy + r * 1.4f; y++)
                for (int x = (int)(cx - r * 1.4f); x <= cx + r * 1.4f; x++)
                {
                    float dx = x - cx, dy = y - cy, w = Mathf.Atan2(dy, dx), d = Mathf.Sqrt(dx * dx + dy * dy) / r / (1f + 0.22f * Mathf.Sin(w * 3f + a) + 0.13f * Mathf.Sin(w * 7f + b));
                    if (d < 0.75f || d < 1f && Spread(x, y, (1f - d) * 4f)) Dot(x, y, c);
                }
        }

        /// <summary>Dirt running down.</summary>
        public void Drips(int x, int y, int w, int h, int n, Color32 c) { for (int i = 0; i < n; i++) { int at = x + dice.Next(w), l = (int)Any(h * 0.15f, h * 0.8f); for (int k = 0; k < l; k++) if (Spread(at, y + k, 1.2f - k / (float)l)) Dot(at, y + k, c); } }

        public void Put(Pix other, int x, int y, int times = 1) { for (int j = 0; j < other.H * times; j++) for (int i = 0; i < other.W * times; i++) Dot(x + i, y + j, other[i / times, j / times]); }

        // ---------------------------------------------------------------- letters

        const string Font = "0000000000 00005F0000 0007000700 147F147F14 242A7F2A12 2313086462 3649552250 0005030000 001C224100 0041221C00 14083E0814 08083E0808 0050300000 0808080808 0060600000 2010080402 " +
            "3E5149453E 00427F4000 4261514946 2141454B31 1814127F10 2745454539 3C4A494930 0171090503 3649494936 064949291E 0036360000 0056360000 0814224100 1414141414 0041221408 0201510906 " +
            "324979413E 7E1111117E 7F49494936 3E41414122 7F4141221C 7F49494941 7F09090901 3E4149497A 7F0808087F 00417F4100 2040413F01 7F08142241 7F40404040 7F020C027F 7F0408107F 3E4141413E " +
            "7F09090906 3E4151215E 7F09192946 4649494931 01017F0101 3F4040403F 1F2040201F 3F4038403F 6314081463 0708700807 6151494543 007F414100 0204081020 0041417F00 0402010204 4040404040";
        static readonly byte[] font = Read();
        static byte[] Read() { var s = Font.Replace(" ", ""); var b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(s.Substring(i * 2, 2), 16); return b; }

        // Signs of a tape deck, and a few more
        const string Signs = "▶◀■●❚←→↑↓✓";
        static readonly byte[] signs = { 0x7F, 0x7F, 0x3E, 0x1C, 0x08, 0x08, 0x1C, 0x3E, 0x7F, 0x7F, 0x3E, 0x3E, 0x3E, 0x3E, 0x3E, 0x1C, 0x3E, 0x3E, 0x3E, 0x1C, 0x3E, 0x3E, 0x00, 0x3E, 0x3E, 0x08, 0x1C, 0x2A, 0x08, 0x08, 0x08, 0x08, 0x2A, 0x1C, 0x08, 0x04, 0x02, 0x7F, 0x02, 0x04, 0x10, 0x20, 0x7F, 0x20, 0x10, 0x10, 0x20, 0x10, 0x08, 0x04 };

        static byte Column(char c, int k)
        {
            int s = Signs.IndexOf(c);
            if (s >= 0) return signs[s * 5 + k];
            c = char.ToUpperInvariant(c);
            if (c > '_')
            {
                // What it is without its accent
                string plain = c.ToString();
                try { plain = plain.Normalize(System.Text.NormalizationForm.FormD); } catch (Exception) { }
                c = plain[0];
            }
            int i = c < ' ' || c > '_' ? '?' - ' ' : c - ' ';
            return font[i * 5 + k];
        }

        public static bool Ink(char c, int x, int y) => x >= 0 && x < 5 && y >= 0 && y < 7 && (Column(c, x) >> y & 1) != 0;
        /// <summary>How wide that is, in dots.</summary>
        public static int Wide(string text, int size = 1) => string.IsNullOrEmpty(text) ? 0 : (text.Length * 6 - 1) * size;

        /// <param name="align">0: x is the left end, 1 the middle, 2 the right end.</param>
        /// <param name="edge">Round every letter, if it has a colour.</param>
        public void Text(string text, int x, int y, Color32 c, int size = 1, int align = 0, Color32 edge = default)
        {
            if (string.IsNullOrEmpty(text)) return;
            x -= align * Wide(text, size) / 2;
            for (int pass = edge.a > 0 ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < text.Length; i++)
                    for (int k = 0; k < 5; k++)
                    {
                        int bits = Column(text[i], k);
                        for (int j = 0; j < 7; j++)
                        {
                            if ((bits >> j & 1) == 0) continue;
                            int px = x + (i * 6 + k) * size, py = y + j * size;
                            if (pass == 1) Fill(px, py, size, size, c); else Fill(px - 1, py - 1, size + 2, size + 3, edge);
                        }
                    }
        }

        /// <summary>Letters off a spray can: fat, crooked, with an edge, a shadow and a shine.</summary>
        public void Spray(string text, int cx, int cy, int size, Color32 top, Color32 mid, Color32 low, Color32 edge, Color32 back)
        {
            int step = 6 * size - Mathf.Max(1, size / 2), wide = text.Length * step, left = cx - wide / 2;
            for (int pass = 0; pass < 5; pass++)
                for (int i = 0; i < text.Length; i++)
                {
                    int ox = left + i * step, oy = cy - 7 * size / 2 + ((i & 1) == 0 ? -1 : 1) * size / 3;
                    for (int k = 0; k < 5; k++)
                        for (int j = 0; j < 7; j++)
                        {
                            if (!Ink(text[i], k, j)) continue;
                            int px = ox + k * size + (3 - j) * size / 7, py = oy + j * size;
                            if (pass == 0) Disc(px + size * 0.5f, py + size * 0.5f, size * 1.5f + 2f, size * 1.4f + 2f, back);
                            else if (pass == 1) Disc(px + size * 0.5f + size * 0.45f, py + size * 0.5f + size * 0.45f, size * 0.95f, size * 0.95f, edge);
                            else if (pass == 2) Disc(px + size * 0.5f, py + size * 0.5f, size * 0.95f, size * 0.95f, edge);
                            else if (pass == 3) for (int q = 0; q < size; q++) { float down = (j * size + q) / (7f * size) * 2f; for (int e = 0; e < size; e++) Dot(px + e, py + q, down < 0.75f ? top : down < 1f ? (Spread(px + e, py + q, (down - 0.75f) * 4f) ? mid : top) : down < 1.5f ? mid : Spread(px + e, py + q, (down - 1.5f) * 4f) ? low : mid); }
                            else if (!Ink(text[i], k - 1, j) && !Ink(text[i], k, j - 1)) Fill(px + size / 4, py + size / 5, Mathf.Max(1, size / 3), Mathf.Max(1, size / 4), C(0xFFFFFF, 230));
                        }
                }
        }

        // ---------------------------------------------------------------- done

        /// <summary>As a texture that is never made soft.</summary>
        public Texture2D Done(string name, bool repeat = true)
        {
            // As it is, whatever colours the game counts in: the shaders do the rest
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            Again(t);
            return t;
        }
        public void Again(Texture2D t) { t.SetPixels32(All); t.Apply(false); }
    }
}
