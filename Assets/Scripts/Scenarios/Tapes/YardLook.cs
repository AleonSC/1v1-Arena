using System.Collections.Generic;
using Tapes.Sim;
using UnityEngine;
using static Tapes.Shape;

namespace Tapes
{
    /// <summary>The schoolyard as one sees it: every box of Yard.cs made up as what it is, the ground, the fence and the street behind it. All pictures are painted here.</summary>
    public sealed class YardLook
    {
        /// <summary>From where on things run into the haze: how far it takes.</summary>
        public const float Haze = 150f;

        readonly Transform root;
        readonly List<Object> made = new List<Object>();
        readonly System.Random dice = new System.Random(96);
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        static Color32 C(int rgb) => Pix.C(rgb);

        public YardLook(Transform parent)
        {
            root = new GameObject("Yard").transform; root.SetParent(parent, false);
            var sky = new Shape(); sky.Box(-Vector3.one * 150f, Vector3.one * 150f);
            Hang("Sky", sky, Own(TapesLook.Paint("TapeSky")), false);
            Ground(); Buildings(); Things(); Bars(); Fence(); Street(); Green();
        }

        public void Destroy() { foreach (var o in made) Object.Destroy(o); if (root != null) Object.Destroy(root.gameObject); }

        T Own<T>(T o) where T : Object { made.Add(o); return o; }
        Material Paper(Pix p, string name, bool repeat = true) { var m = Own(TapesLook.Paint("TapeSolid")); m.name = name; m.SetTexture(TapesLook.Main, Own(p.Done(name, repeat))); return m; }
        void Hang(string name, Shape s, Material paint, bool casts = true) { var mesh = Own(s.Mesh(name)); Shape.Hang(root, name, mesh, paint, casts); }
        void Hang(string name, Pix p, System.Action<Shape> build, bool casts = true, bool repeat = true) { var s = new Shape().On(p.W, p.H); build(s); Hang(name, s, Paper(p, name, repeat), casts); }

        static Box The(Dress d, int n = 0) { foreach (var b in Yard.Boxes) if (b.Dress == d && n-- == 0) return b; return default; }
        static Vector3 Low(in Box b) => new Vector3(b.X0, b.Y0, b.Z0);
        static Vector3 High(in Box b) => new Vector3(b.X1, b.Y1, b.Z1);

        // ================================================================ stuff

        static void Concrete(Pix p, int x, int y, int w, int h, Color32 c)
        {
            p.Fill(x, y, w, h, c);
            p.Speck(x, y, w, h, w * h / 22, Pix.Tone(c, 0.93f), 2); p.Speck(x, y, w, h, w * h / 30, Pix.Tone(c, 1.10f), 2); p.Speck(x, y, w, h, w * h / 160, Pix.Tone(c, 0.72f));
        }
        static void Bricks(Pix p, int x, int y, int w, int h)
        {
            p.Fill(x, y, w, h, C(0xC79A7C));
            for (int r = 0; r * 4 < h; r++) for (int i = -1; i * 8 < w; i++)
            {
                var c = p.Pick(0xB0573C, 0xB0573C, 0xBA6445, 0xA14C38, 0xC2704C, 0x94443A);
                int bx = i * 8 + (r & 1) * 4;
                for (int k = 0; k < 7; k++) for (int j = 0; j < 3; j++) { int px = bx + k, py = r * 4 + j; if (px >= 0 && px < w && py < h) p.Dot(x + px, y + py, j == 0 ? Pix.Tone(c, 1.10f) : c); }
            }
        }
        /// <summary>Sheet metal: ribs from top to bottom.</summary>
        static void Ribs(Pix p, int x, int y, int w, int h, Color32 c, int step) { for (int i = 0; i < w; i++) { int k = i % step; p.Fill(x + i, y, 1, h, k == 0 ? Pix.Tone(c, 0.66f) : k == 1 ? Pix.Tone(c, 0.82f) : k == step / 2 ? Pix.Tone(c, 1.20f) : c); } }

        // ================================================================ the ground

        void Ground()
        {
            // One picture for all of it: 16 dots a metre, 48 by 36 metres
            const int w = 768, h = 576; var p = new Pix(w, h, 7);
            int X(float x) => Mathf.RoundToInt((x + 24f) * 16f); int Z(float z) => Mathf.RoundToInt((18f - z) * 16f);
            Color32 c = C(0xBDB09A);
            Concrete(p, 0, 0, w, h, c);
            for (int x = 0; x < w; x += 48) for (int y = 0; y < h; y += 48) { float t = p.Any(-0.045f, 0.045f); var s = t < 0f ? Pix.C(0x3A2440, (int)(-t * 900f)) : Pix.C(0xFFF0D0, (int)(t * 900f)); p.Fill(x, y, 48, 48, s); }
            for (int x = 0; x < w; x += 48) p.Fill(x, 0, 1, h, C(0x8E8270)); for (int y = 0; y < h; y += 48) p.Fill(0, y, w, 1, C(0x8E8270));
            // Half a basketball court in the west
            for (int y = Z(8f); y < Z(-14f); y++) for (int x = 6; x < X(-15.1f); x++) if (p.Any() > 0.06f) p.Dot(x, y, Pix.Spread(x, y, 0.5f) ? C(0x3F8C86) : C(0x47958C));
            Color32 line = C(0xF6EEDA); void Mark(int x, int y) { if (p.Any() > 0.12f) p.Dot(x, y, line); }
            void Along(int x0, int y0, int x1, int y1) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Mark(x, y); }
            void Round(float cx, float cz, float r, float from, float to) { int n = (int)(r * 16f * (to - from)) * 2; for (int i = 0; i <= n; i++) { float a = from + (to - from) * i / n; int x = X(cx + Mathf.Cos(a) * r), y = Z(cz + Mathf.Sin(a) * r); Mark(x, y); Mark(x + 1, y); } }
            Along(X(-23.3f), Z(7.6f), X(-15.6f), Z(7.6f) + 1); Along(X(-23.3f), Z(-13.6f), X(-15.6f), Z(-13.6f) + 1); Along(X(-15.6f), Z(7.6f), X(-15.6f) + 1, Z(-13.6f));
            Along(X(-23.3f), Z(-1.2f), X(-18.8f), Z(-1.2f) + 1); Along(X(-23.3f), Z(-4.8f), X(-18.8f), Z(-4.8f) + 1); Along(X(-18.8f), Z(-1.2f), X(-18.8f) + 1, Z(-4.8f)); Round(-18.8f, -3f, 1.8f, -1.57f, 1.57f); Round(-23f, -3f, 6.4f, -1.45f, 1.45f);
            // Cracks with weeds in them, oil, skid marks, gum, leaves
            for (int i = 0; i < 34; i++)
            {
                float x = p.Any(0f, w), y = p.Any(0f, h), a = p.Any(0f, 6.3f);
                for (int k = 0; k < 46; k++) { if (k % 5 == 0) a += p.Any(-0.8f, 0.8f); x += Mathf.Cos(a); y += Mathf.Sin(a); p.Dot((int)x, (int)y, C(0x6A5C52)); if (p.Pick(9) == 0) p.Fill((int)x, (int)y, 2, 2, p.Pick(0x6E8A3C, 0x55752F, 0x8AA04A)); }
            }
            for (int i = 0; i < 15; i++) p.Blot(p.Any(0f, w), p.Any(0f, h), p.Any(5f, 14f), Pix.C(0x4A3A4A, 90));
            for (int i = 0; i < 9; i++) { float x = p.Any(0f, w), y = p.Any(0f, h), a = p.Any(0f, 6.3f), b = p.Any(-0.03f, 0.03f); for (int k = 0; k < 70; k++) { a += b; x += Mathf.Cos(a); y += Mathf.Sin(a); p.Fill((int)x, (int)y, 3, 3, Pix.C(0x3A2C3A, 70)); } }
            p.Speck(0, 0, w, h, 260, C(0x4E4048), 2); p.Speck(0, 0, w, h, 90, C(0xF6B8C4), 2); foreach (int leaf in new[] { 0xD9812C, 0xC4532A, 0xE0A838 }) p.Speck(0, 0, w, h, 220, C(leaf), 2);
            // Where every tape starts
            int sx = X(Yard.Start.x), sy = Z(Yard.Start.z); Color32 spray = C(0xF0452E);
            p.Disc(sx, sy, 19f, 19f, spray, 0.80f); for (int s = -1; s <= 1; s += 2) p.Line(sx - 7, sy - 7 * s, sx + 7, sy + 7 * s, spray, 3);
            for (int i = 0; i < 130; i++) { float a = p.Any(0f, 6.3f), r = 19f + Mathf.Abs(p.Any(-1f, 1f) * p.Any(0f, 9f)); p.Dot(sx + (int)(Mathf.Cos(a) * r), sy + (int)(Mathf.Sin(a) * r), spray); }
            p.Text("START", sx, sy + 24, spray, 1, 1);
            // Chalk
            for (int i = 0; i < 6; i++) { bool two = i % 3 == 2; for (int k = 0; k < (two ? 2 : 1); k++) { int x = X(9f) + (two ? (k == 0 ? -13 : 0) : -6), y = Z(-9.6f) + i * -13; p.Frame(x, y, 13, 13, i % 2 == 0 ? C(0xFFF6FA) : C(0xF7A8C8)); p.Text((i + 1).ToString(), x + 4, y + 3, C(0xBDE8F4)); } }
            p.Spray("RUN IT BACK", X(-9f), Z(12.4f) + 16, 5, C(0xFFE27A), C(0xF79A3A), C(0xE2502D), C(0x3A1E46), C(0x9A8C80));
            Hang("Ground", p, s => s.Side(new Vector3(-24f, 0f, -18f), Vector3.right * 48f, Vector3.forward * 36f, true), true, false);

            var grass = new Pix(64, 64, C(0x8E9A4E), 5); grass.Speck(0, 0, 64, 64, 420, C(0x76853F), 2); grass.Speck(0, 0, 64, 64, 300, C(0xAEB05E), 2); grass.Speck(0, 0, 64, 64, 60, C(0xD0A84A), 2);
            Hang("Lawn", grass, s => { s.Side(new Vector3(-140f, -0.06f, -140f), Vector3.right * 280f, Vector3.forward * 280f); });
        }

        // ================================================================ buildings

        void Buildings()
        {
            // ---- the school, with the sun in its windows
            var b = The(Dress.School);
            { // 60 metres long, but only seen between 24 and 24
                const int w = 768, h = 144; var p = new Pix(w, h, 21); Bricks(p, 0, 0, w, h);
                int X(float x) => Mathf.RoundToInt((x + 24f) * 16f); Color32 stone = C(0xE2D2B2), glass = C(0x6E8FB4), glow = C(0xFFC070), dark = C(0x35425E);
                void Window(int x, int y, int ww, int hh)
                {
                    p.Fill(x - 2, y - 2, ww + 4, hh + 4, stone); p.Fill(x - 3, y + hh + 1, ww + 6, 2, Pix.Tone(stone, 0.8f)); p.Fade(x, y, ww, hh, glow, dark, 6);
                    int panes = ww / 16; for (int i = 1; i < panes; i++) p.Fill(x + i * ww / panes, y, 2, hh, stone); p.Fill(x, y + hh / 3, ww, 1, stone);
                    for (int i = 0; i < panes; i++) { int bx = x + i * ww / panes + (i > 0 ? 2 : 0), bw = ww / panes - (i > 0 ? 2 : 0); if (p.Any() < 0.55f) { int down = 4 + p.Pick(hh / 2); p.Fill(bx, y, bw, down, C(0xF0E4C6)); for (int k = 2; k < down; k += 3) p.Fill(bx, y + k, bw, 1, C(0xD8C49C)); } else if (p.Any() < 0.4f) { for (int k = 0; k < 6; k++) p.Dot(bx + 3 + k, y + 9 - k, C(0xFFF0D0)); } if (p.Any() < 0.25f) p.Fill(bx + bw / 3, y + hh / 2, 4, 5, p.Pick(0xE2466E, 0xF7C531, 0x4AA0D8)); }
                }
                for (float x = -22.6f; x < 22f; x += 4.65f) { Window(X(x), 20, 54, 38); if (x > -5f && x < 5f || x < -11f) continue; Window(X(x), 88, 54, 34); }
                p.Fill(0, 0, w, 8, stone); p.Fill(0, 7, w, 2, Pix.Tone(stone, 0.72f)); p.Fill(0, 70, w, 6, stone); p.Fill(0, 76, w, 1, Pix.Tone(stone, 0.7f)); p.Fill(0, h - 12, w, 12, C(0x9A8E8A)); p.Fill(0, h - 13, w, 1, C(0x6E6066));
                // The entrance under its roof, and the name over it
                p.Fill(X(-4.6f), 80, 116, 14, C(0x24406E)); p.Frame(X(-4.6f), 80, 116, 14, stone); p.Text("EASTVIEW JUNIOR HIGH", X(-1f) - 1, 83, C(0xFFF2D4), 1, 1);
                for (int i = 0; i < 2; i++) { int x = X(-2.6f + i * 1.7f); p.Fill(x - 1, 102, 27, 42, stone); p.Fill(x, 103, 25, 41, C(0x2F62A8)); p.Fill(x + 4, 107, 17, 14, C(0x9FC4DC)); p.Fill(x + 4, 107, 17, 5, glow); p.Fill(x + (i == 0 ? 19 : 3), 125, 3, 6, C(0xE8D8A0)); }
                p.Fill(X(-4.5f), 100, 20, 26, C(0xF4EAD0)); p.Frame(X(-4.5f), 100, 20, 26, C(0x7A5A3A)); for (int i = 0; i < 5; i++) p.Fill(X(-4.5f) + 3, 104 + i * 4, 8 + p.Pick(7), 2, p.Pick(0xE2466E, 0x4AA0D8, 0xF7C531, 0x55752F));
                p.Drips(0, 9, w, 60, 60, Pix.C(0x5A2A2A, 110)); p.Drips(0, 77, w, 55, 60, Pix.C(0x5A2A2A, 90));
                foreach (int x in new[] { X(5.4f), X(-11.6f) }) { p.Fill(x, 0, 4, h, C(0x8C98A8)); p.Fill(x, 0, 1, h, C(0xC4D0DC)); for (int y = 20; y < h; y += 34) p.Fill(x - 1, y, 6, 2, C(0x5E6878)); }
                Hang("School", p, s => { s.Side(new Vector3(-24f, 0f, b.Z0), Vector3.right * 48f, Vector3.up * 9f, true); }, true, false);
            }
            var brick = new Pix(64, 64, 4); Bricks(brick, 0, 0, 64, 64); brick.Drips(0, 0, 64, 64, 4, Pix.C(0x5A2A2A, 80));
            Hang("School sides", brick, s => { s.Side(new Vector3(-30f, 0f, b.Z0), Vector3.right * 6f, Vector3.up * 9f); s.Side(new Vector3(24f, 0f, b.Z0), Vector3.right * 6f, Vector3.up * 9f); s.Box(Low(b), High(b), Of6.Left | Of6.Right | Of6.Far); s.Block(-20f, 9.9f, 22f, 1.4f, 1.8f, 1.4f, Of6.Round); s.Block(9f, 9.7f, 23f, 1.2f, 1.4f, 1.2f, Of6.Round); });

            var roof = new Pix(64, 64, 9); Concrete(roof, 0, 0, 64, 64, C(0x9A94A0)); roof.Speck(0, 0, 64, 64, 260, C(0x6E6678)); roof.Frame(0, 0, 64, 64, C(0x7E7888)); roof.Blot(40f, 26f, 11f, Pix.C(0x5E5468, 110));
            var annex = The(Dress.Annex); var shed = The(Dress.Shed);
            Hang("Roofs", roof, s =>
            {
                s.Side(new Vector3(b.X0, b.Y1, b.Z0), Vector3.right * 60f, Vector3.forward * 8f); s.Of(C(0xE2D2B2)); s.Block(0f, 9.1f, b.Z0 + 0.1f, 60.2f, 0.3f, 0.4f); s.Of(new Color32(255, 255, 255, 255));
                s.Box(Low(annex), High(annex), Of6.Top); s.Box(Low(shed), High(shed), Of6.Top);
            });

            // ---- the annex: yellow plaster, a blue band
            {
                var p = new Pix(192, 54, 12); Color32 c = C(0xEFD59A); Concrete(p, 0, 0, 192, 54, c); p.Fill(0, 0, 192, 3, C(0x9A8258)); p.Drips(0, 3, 192, 40, 26, Pix.C(0x9A7440, 110));
                p.Fill(0, 42, 192, 12, C(0x3468B0)); p.Fill(0, 41, 192, 1, C(0xF6EEDA)); p.Speck(0, 42, 192, 12, 50, C(0x2A5490), 2);
                p.Fill(44, 18, 22, 36, C(0xF6EEDA)); p.Fill(46, 20, 18, 34, C(0x3468B0)); p.Fill(49, 24, 12, 9, C(0xFFC070)); p.Fill(60, 38, 2, 5, C(0xE8D8A0));
                p.Fill(88, 14, 38, 18, C(0xF6EEDA)); p.Fade(90, 16, 34, 14, C(0xFFC070), C(0x4E6890), 5); p.Fill(106, 16, 2, 14, C(0xF6EEDA));
                p.Spray("JAX", 156, 30, 4, C(0xF7B0D0), C(0xE2466E), C(0x9A2A6E), C(0x2A1236), C(0xF6EEDA));
                Hang("Annex", p, s => { s.Side(new Vector3(annex.X0, 0f, annex.Z0), Vector3.right * 12f, Vector3.up * 3.4f, true); s.Box(Low(annex), High(annex), Of6.Left | Of6.Right | Of6.Far); });
            }
            // ---- the gym's shed
            {
                var p = new Pix(122, 68, 14); Color32 c = C(0xD0603C); Ribs(p, 0, 0, 122, 68, c, 6); p.Drips(0, 0, 122, 60, 18, Pix.C(0x5A2018, 130)); p.Fill(0, 60, 122, 3, C(0xF6E8C8));
                p.Fill(32, 24, 58, 44, C(0xEADBB8)); for (int y = 24; y < 68; y += 4) p.Fill(32, y, 58, 1, C(0xB8A47C)); p.Fill(16, 6, 90, 13, C(0xF6E8C8)); p.Frame(16, 6, 90, 13, C(0x7A2A20)); p.Text("GYM STORE", 61, 9, C(0x7A2A20), 1, 1);
                p.Spray("ZIP", 62, 46, 5, C(0xE4FF9A), C(0x7AD84A), C(0x1F9A5A), C(0x10301E), C(0xF6F0E0));
                Hang("Shed", p, s => { s.Box(Low(shed), High(shed), Of6.Left | Of6.Right, true); s.On(24f, 68f); s.Box(Low(shed), High(shed), Of6.Near | Of6.Far); });
            }
        }

        // ================================================================ what stands about

        void Things()
        {
            var smooth = new Pix(64, 64, 31); Concrete(smooth, 0, 0, 64, 64, C(0xCDC2AE)); smooth.Fill(0, 0, 64, 1, C(0xA0947F)); smooth.Fill(0, 0, 1, 64, C(0xA0947F)); smooth.Blot(24f, 40f, 9f, Pix.C(0x8E8270, 90));
            var white = new Color32(255, 255, 255, 255);
            Hang("Concrete", smooth, s =>
            {
                foreach (var d in new[] { Dress.Terrace, Dress.Step, Dress.Step, Dress.Step }) { }
                for (int i = 0; i < Yard.Boxes.Length; i++)
                {
                    var b = Yard.Boxes[i];
                    if (b.Dress == Dress.Terrace || b.Dress == Dress.Step) s.Box(Low(b), High(b));
                    else if (b.Dress == Dress.MuralA || b.Dress == Dress.MuralB) { s.Box(Low(b), High(b), Of6.Near | Of6.Far); s.Of(C(0xF0E4D0)); s.Box(new Vector3(b.X0 - 0.06f, b.Y1 - 0.12f, b.Z0 - 0.06f), new Vector3(b.X1 + 0.06f, b.Y1, b.Z1 + 0.06f)); s.Of(white); }
                    else if (b.Dress == Dress.Planter) { s.Of(C(0xF6E8D0)); s.Box(new Vector3(b.X0 - 0.05f, 0.76f, b.Z0 - 0.05f), new Vector3(b.X1 + 0.05f, 0.90f, b.Z1 + 0.05f)); s.Of(white); }
                }
            });
            var plain = new Pix(4, 4, white);
            Hang("Edges", plain, s =>
            {
                s.Of(C(0xF7C531));
                foreach (var b in Yard.Boxes) if (b.Dress == Dress.Step) s.Box(new Vector3(b.X0 - 0.01f, b.Y1 - 0.09f, b.Z0 - 0.01f), new Vector3(b.X0 + 0.12f, b.Y1 + 0.006f, b.Z1 + 0.01f));
                s.Block(13.03f, 1.36f, 4f, 0.10f, 0.10f, 4f); s.Block(13.03f, 1.36f, 14f, 0.10f, 0.10f, 8f); s.Block(18.5f, 1.36f, 2.03f, 11f, 0.10f, 0.10f);
            }, false);

            // ---- the two walls
            for (int k = 0; k < 2; k++)
            {
                var b = The(k == 0 ? Dress.MuralA : Dress.MuralB); int w = Mathf.RoundToInt((b.Z1 - b.Z0) * 16f), h = 58; var p = new Pix(w, h, 40 + k); Concrete(p, 0, 0, w, h, C(0xCFC4B0));
                for (int i = 0; i < 7; i++) p.Fill(p.Pick(w), p.Pick(h), 14 + p.Pick(26), 7 + p.Pick(14), p.Pick(0xBCB29E, 0xDAD0BC, 0xB0A490)); // painted over, again and again
                Color32 back = C(k == 0 ? 0xF25C96 : 0x1FB8AE); for (int i = 0; i < 16; i++) p.Blot(p.Any(10f, w - 10f), p.Any(14f, h - 6f), p.Any(6f, 13f), back);
                if (k == 0) p.Spray("RUN IT", w / 2, 30, 4, C(0xD4FAFF), C(0x42BCEC), C(0x2A5CD0), C(0x1E1040), C(0xFFF6E4)); else p.Spray("BACK", w / 2, 29, 5, C(0xFFF08A), C(0xFFB52E), C(0xF2542D), C(0x32123E), C(0xFFF6E4));
                p.Drips(0, 40, w, 24, 14, C(k == 0 ? 0x1E1040 : 0x32123E)); for (int i = 0; i < 7; i++) { int x = p.Pick(w), y = 4 + p.Pick(10); p.Fill(x, y, 3, 3, C(0xFFF6E4)); p.Fill(x + 1, y - 2, 1, 7, C(0xFFF6E4)); p.Fill(x - 2, y + 1, 7, 1, C(0xFFF6E4)); }
                p.Fill(0, h - 3, w, 3, C(0x8E8270));
                Hang(k == 0 ? "Mural A" : "Mural B", p, s => s.Box(Low(b), High(b), Of6.Left | Of6.Right, true), true, false);
            }

            // ---- brick planters
            var brick = new Pix(64, 64, 6); Bricks(brick, 0, 0, 64, 64);
            Hang("Planters", brick, s => { foreach (var b in Yard.Boxes) if (b.Dress == Dress.Planter) s.Box(Low(b), new Vector3(b.X1, 0.8f, b.Z1), Of6.Round); });
            Hang("Planted", plain, s =>
            {
                foreach (var b in Yard.Boxes)
                {
                    if (b.Dress != Dress.Planter) continue;
                    s.Of(C(0x5A3E30)); s.Box(new Vector3(b.X0 + 0.14f, 0.84f, b.Z0 + 0.14f), new Vector3(b.X1 - 0.14f, 0.905f, b.Z1 - 0.14f), Of6.Top);
                    for (int i = 0; i < 40; i++) { s.Of(C(new[] { 0x4E7A36, 0x6F9A40, 0x3C6638, 0x8AAE48 }[dice.Next(4)])); s.Lump(new Vector3(Any(b.X0 + 0.24f, b.X1 - 0.24f), 0.93f, Any(b.Z0 + 0.24f, b.Z1 - 0.24f)), new Vector3(Any(0.09f, 0.2f), Any(0.05f, 0.15f), Any(0.09f, 0.2f)), dice, 5, 3); }
                    for (int i = 0; i < 9; i++) { s.Of(C(new[] { 0xE2466E, 0xF7C531, 0xFFF6E4 }[dice.Next(3)])); float x = Any(b.X0 + 0.3f, b.X1 - 0.3f), z = Any(b.Z0 + 0.25f, b.Z1 - 0.25f); s.Block(x, 1.06f, z, 0.07f, 0.07f, 0.07f); }
                }
            });

            // ---- the canopy over the door, and the two machines
            var can = The(Dress.Canopy); var tin = new Pix(16, 16); Ribs(tin, 0, 0, 16, 16, C(0xE6E2DA), 8);
            Hang("Canopy", tin, s => s.Box(Low(can), High(can), Of6.Top | Of6.Under));
            Hang("Canopy posts", plain, s => { s.Of(C(0x3468B0)); s.Box(Low(can) - Vector3.one * 0.03f, new Vector3(can.X1 + 0.03f, can.Y1 + 0.03f, can.Z0 + 0.06f)); s.Box(new Vector3(can.X0 - 0.03f, can.Y0, can.Z0), new Vector3(can.X0 + 0.05f, can.Y1 + 0.03f, can.Z1)); s.Box(new Vector3(can.X1 - 0.05f, can.Y0, can.Z0), new Vector3(can.X1 + 0.03f, can.Y1 + 0.03f, can.Z1)); foreach (float x in new[] { -5.6f, -1f, 3.6f }) s.Rod(new Vector3(x, 0f, 14.9f), new Vector3(x, 2.75f, 14.9f), 0.08f); });
            {
                var b = The(Dress.Machines); var p = new Pix(76, 70, 3);
                for (int k = 0; k < 2; k++)
                {
                    int x = k * 38; Color32 c = C(k == 0 ? 0xD62E34 : 0x2A5CC0), t = C(k == 0 ? 0xFFF6E4 : 0xFFD23C); p.Fill(x, 0, 38, 70, c); p.Frame(x, 0, 38, 70, Pix.Tone(c, 0.6f)); p.Fill(x + 3, 2, 2, 64, Pix.Tone(c, 1.35f));
                    string say = k == 0 ? "FIZZ" : "KOLA"; for (int i = 0; i < 4; i++) p.Text(say[i].ToString(), x + 7, 5 + i * 11, t, k == 0 ? 1 : 1); for (int i = 0; i < 4; i++) p.Text(say[i].ToString(), x + 8, 5 + i * 11, t);
                    for (int i = 0; i < 3; i++) p.Disc(x + 17, 8 + i * 9, 2.4f, 2.4f, t);
                    p.Fill(x + 23, 6, 12, 34, C(0x15131E)); for (int i = 0; i < 6; i++) { p.Fill(x + 25, 8 + i * 5, 8, 3, C(0xFFE9A8)); p.Fill(x + 25, 8 + i * 5, 2, 3, p.Pick(0xD62E34, 0x2A5CC0, 0x4AA040)); } p.Fill(x + 25, 42, 7, 4, C(0xB8C4D0)); p.Fill(x + 28, 43, 1, 2, C(0x15131E)); p.Fill(x + 6, 53, 26, 10, C(0x15131E)); p.Fill(x + 6, 53, 26, 2, C(0x5E5468));
                }
                Hang("Machines", p, s => s.Box(Low(b), High(b), Of6.Near, true), true, false);
                Hang("Machine sides", plain, s => { s.Of(C(0xA82226)); s.Box(Low(b), new Vector3(b.X0 + 1.2f, b.Y1, b.Z1), Of6.Left | Of6.Top); s.Of(C(0x1F4796)); s.Box(new Vector3(b.X0 + 1.2f, 0f, b.Z0), High(b), Of6.Right | Of6.Top); });
            }

            // ---- the trailer
            {
                var b = The(Dress.Trailer); int w = 144, h = 40; var p = new Pix(w, h * 2, 17);
                for (int k = 0; k < 2; k++)
                {
                    int y = k * h; p.Fill(0, y, w, h, C(0xF4ECDA)); for (int x = 0; x < w; x += 8) p.Fill(x, y, 1, h, C(0xCDC2AE));
                    for (int x = 0; x < w; x++) { int t = 25 - x * 8 / w; p.Fill(x, y + t, 1, 6, C(0xEC7E2E)); p.Fill(x, y + t + 6, 1, 3, C(0x8A2E20)); }
                    p.Text("BIG HAUL", 14, y + 6, C(0x8A2E20), 2); p.Drips(0, y, w, h, 16, Pix.C(0x7A604A, 120)); p.Frame(0, y, w, h, C(0x9A9084)); p.Fill(0, y, w, 2, C(0xB8AE9E));
                    p.Spray(k == 0 ? "OKEY" : "ZEB", 122, y + 25, 2, C(0xFFFFFF), C(0x9AF0FF), C(0x4AB0E8), C(0x1E1030), C(0xE2466E));
                }
                Hang("Trailer", p, s =>
                {
                    Vector3 r = Vector3.right * (b.X1 - b.X0), u = Vector3.up * (b.Y1 - b.Y0); Vector2 V(float x, float y) => new Vector2(x, y);
                    s.Quad(Low(b), Low(b) + u, Low(b) + u + r, Low(b) + r, V(0f, 0.5f), V(0f, 1f), V(1f, 1f), V(1f, 0.5f));
                    var f = new Vector3(b.X1, b.Y0, b.Z1); s.Quad(f, f + u, f + u - r, f - r, V(0f, 0f), V(0f, 0.5f), V(1f, 0.5f), V(1f, 0f));
                }, true, false);
                Hang("Trailer more", plain, s =>
                {
                    s.Of(C(0xE0D6C2)); s.Box(Low(b), High(b), Of6.Left | Of6.Right); s.Of(C(0xF6F0E2)); s.Box(Low(b), High(b), Of6.Top); s.Of(C(0x2E2A3A)); s.Box(Low(b), High(b), Of6.Under); s.Block(6.9f, 0.98f, 2.7f, 8.8f, 0.14f, 0.5f);
                    s.Of(C(0x8E98A8)); s.Rod(new Vector3(8.2f, 0f, 2f), new Vector3(8.2f, 1f, 2f), 0.06f); s.Rod(new Vector3(8.2f, 0f, 3.4f), new Vector3(8.2f, 1f, 3.4f), 0.06f);
                    foreach (var q in Yard.Boxes) if (q.Dress == Dress.Wheels) { s.Of(C(0x2E2A3A)); s.Block((q.X0 + q.X1) * 0.5f, 0.76f, 2.7f, q.X1 - q.X0, 0.3f, 1f); for (int k = 0; k < 2; k++) { float z = k == 0 ? q.Z0 + 0.02f : q.Z1 - 0.40f, x = (q.X0 + q.X1) * 0.5f; Wheel(s, new Vector3(x, 0.47f, z), 0.47f, 0.38f); } }
                    s.Of(C(0xE23A2E)); foreach (float x in new[] { 2.7f, 11.1f }) s.Block(x, 1.16f, 1.38f, 0.2f, 0.1f, 0.05f);
                });
            }
            // ---- the container
            {
                var b = The(Dress.Container); var p = new Pix(104, 42, 19); Color32 c = C(0x2E68A4); Ribs(p, 0, 0, 104, 42, c, 5); p.Drips(0, 0, 104, 42, 22, Pix.C(0xA0522A, 170)); p.Speck(0, 0, 104, 42, 40, C(0xB8623A), 2); p.Fill(0, 0, 104, 2, Pix.Tone(c, 0.6f)); p.Fill(0, 40, 104, 2, Pix.Tone(c, 0.6f)); p.Text("CARGO 4471", 6, 6, C(0xF6EEDA)); p.Spray("KID", 78, 26, 3, C(0xFFE8F0), C(0xF7A0C0), C(0xE2466E), C(0x20102E), C(0xF6EEDA));
                Hang("Container", p, s => { s.Box(Low(b), High(b), Of6.Left | Of6.Right, true); s.Box(Low(b), High(b), Of6.Top); }, true);
                var e = new Pix(38, 42, 20); Ribs(e, 0, 0, 38, 42, c, 9); e.Fill(18, 0, 2, 42, Pix.Tone(c, 0.5f)); foreach (int x in new[] { 5, 13, 24, 32 }) { e.Fill(x, 1, 1, 40, C(0xCBD6E0)); e.Fill(x - 1, 22, 3, 2, C(0xCBD6E0)); } e.Spray("NO", 19, 13, 2, C(0xFFFBE0), C(0xFFD23C), C(0xF79A3A), C(0x20102E), C(0xE2466E)); e.Frame(0, 0, 38, 42, Pix.Tone(c, 0.6f));
                Hang("Container ends", e, s => s.Box(Low(b), High(b), Of6.Near | Of6.Far, true), true, false);
            }
            // ---- the van
            {
                var b = The(Dress.Van); int w = 54, h = 37; var p = new Pix(w + 42, h, 23); Color32 cream = C(0xF8ECCE), sea = C(0x35A49E), glass = C(0x34425A);
                p.Fill(0, 0, w + 42, 20, cream); p.Fill(0, 20, w + 42, 13, sea); p.Fill(0, 19, w + 42, 1, C(0xFFFFFF)); p.Fill(0, 33, w + 42, 4, C(0x24202E));
                foreach (int x in new[] { 3, 20, 37 }) { p.Fill(x - 1, 4, 15, 12, C(0xB8AE9E)); p.Fill(x, 5, 13, 10, glass); for (int k = 0; k < 7; k++) p.Fill(x + k, 5 + (6 - k), 2, 1, C(0xFFC58A)); }
                p.Fill(19, 4, 1, 29, C(0x9A9084)); p.Fill(36, 4, 1, 29, C(0x9A9084)); p.Fill(32, 22, 3, 1, C(0xE8E0D0)); foreach (int x in new[] { 11, 44 }) { p.Disc(x, 33f, 6.5f, 6.5f, C(0x1E1A28)); p.Disc(x, 33f, 3.2f, 3.2f, C(0xD8D4CC)); }
                int o = w; p.Fill(o + 4, 4, 34, 13, glass); for (int k = 0; k < 12; k++) p.Fill(o + 6 + k, 4 + (12 - k), 3, 1, C(0xFFC58A)); foreach (int x in new[] { 7, 35 }) { p.Disc(o + x, 24f, 3.4f, 3.4f, C(0xFFF4C8)); p.Disc(o + x, 24f, 3.4f, 3.4f, C(0xB8AE9E), 0.75f); } p.Fill(o + 1, 29, 40, 4, C(0xC8C4BC)); p.Fill(o + 15, 28, 13, 6, C(0xFFF8E0)); p.Fill(o + 17, 30, 9, 2, C(0x34425A));
                Hang("Van", p, s =>
                {
                    Vector3 u = Vector3.up * b.Y1, r = Vector3.right * (b.X1 - b.X0), d = Vector3.forward * (b.Z1 - b.Z0); float k = w / (float)p.W; Vector2 V(float x, float y) => new Vector2(x, y);
                    void Side(Vector3 a, Vector3 along, float t0, float t1) => s.Quad(a, a + u, a + u + along, a + along, V(t0, 0f), V(t0, 1f), V(t1, 1f), V(t1, 0f));
                    Side(Low(b) + d, -d, 0f, k); Side(Low(b) + r, d, 0f, k); Side(Low(b), r, k, 1f); Side(Low(b) + d + r, -r, k, 1f);
                }, true, false);
                Hang("Van roof", plain, s => { s.Of(C(0xFBF2DC)); s.Box(Low(b), High(b), Of6.Top); s.Of(C(0x8A6A4A)); for (int i = 0; i < 4; i++) s.Block(20.1f, 2.33f, -3f + i * 0.75f, 2f, 0.05f, 0.07f); });
            }
            // ---- barriers
            {
                var p = new Pix(48, 16, 27); p.Fill(0, 0, 48, 16, C(0xF6EEDA)); for (int y = 0; y < 16; y++) for (int x = 0; x < 48; x++) if (Mathf.Repeat(x + y, 16f) < 8f) p.Dot(x, y, C(0xEC5A30)); p.Speck(0, 0, 48, 16, 30, C(0x9A8270), 2); p.Fill(0, 14, 48, 2, C(0x8E8270));
                Hang("Barriers", p, s => { foreach (var b in Yard.Boxes) if (b.Dress == Dress.Barrier) s.Box(Low(b), High(b), Of6.Round); });
                Hang("Barrier tops", plain, s => { s.Of(C(0xF6EEDA)); foreach (var b in Yard.Boxes) if (b.Dress == Dress.Barrier) { s.Box(Low(b), High(b), Of6.Top); s.Of(C(0xF7C531)); s.Block(b.X0 + 0.25f, b.Y1 + 0.02f, (b.Z0 + b.Z1) * 0.5f, 0.16f, 0.04f, 0.16f); s.Of(C(0xF6EEDA)); } });
            }
            // ---- the dumpster and what fell next to it, the table, the hoop
            Hang("Odds and ends", plain, s =>
            {
                var b = The(Dress.Dumpster); Color32 g = C(0x4A8A52);
                s.Of(g); s.Box(new Vector3(b.X0, 0.10f, b.Z0), new Vector3(b.X1, 1.22f, b.Z1), Of6.Round); s.Of(Pix.Tone(g, 0.72f)); for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(b.X0 + 0.12f, b.X1 - 0.12f, i / 3f); s.Block(x, 0.66f, b.Z0 - 0.03f, 0.1f, 1.1f, 0.08f); s.Block(x, 0.66f, b.Z1 + 0.03f, 0.1f, 1.1f, 0.08f); }
                s.Block(-13.4f, 1.16f, -3.4f, 2.1f, 0.1f, 1.7f, Of6.Round); s.Of(C(0x34303E)); s.Box(new Vector3(b.X0 - 0.03f, 1.22f, b.Z0 - 0.03f), new Vector3(b.X1 + 0.03f, b.Y1, b.Z1 + 0.03f)); s.Of(C(0xF6EEDA)); s.Block(-13.4f, 0.75f, b.Z0 - 0.01f, 0.5f, 0.35f, 0.04f);
                s.Of(C(0x24202E)); s.Lump(new Vector3(-14.9f, 0.24f, -3.0f), new Vector3(0.34f, 0.3f, 0.32f), dice, 7, 4); s.Lump(new Vector3(-14.8f, 0.2f, -3.7f), new Vector3(0.28f, 0.24f, 0.28f), dice, 7, 4); s.Of(C(0xC49A60)); s.Box(new Vector3(-12.1f, 0f, -4.6f), new Vector3(-11.5f, 0.42f, -4.1f));
                var t = The(Dress.Table); s.Of(C(0xB07A46)); float z = (t.Z0 + t.Z1) * 0.5f, cx = (t.X0 + t.X1) * 0.5f;
                for (int i = -2; i <= 2; i++) s.Block(cx, 2.165f, z + i * 0.21f, 2.6f, 0.07f, 0.18f); foreach (int k in new[] { -1, 1 }) { s.Of(C(0x9A6638)); s.Block(cx, 1.85f, z + k * 0.62f, 2.6f, 0.07f, 0.24f); s.Of(C(0x8E98A8)); s.Block(cx + k * 0.9f, 1.77f, z, 0.1f, 0.74f, 0.9f); }
                s.Of(C(0x8E98A8)); s.Rod(new Vector3(-23.6f, 0f, -3f), new Vector3(-23.6f, 3.4f, -3f), 0.09f); s.Rod(new Vector3(-23.6f, 3.3f, -3f), new Vector3(-23.3f, 3.45f, -3f), 0.05f); s.Of(C(0xF6F0E2)); s.Block(-23.26f, 3.5f, -3f, 0.07f, 1.1f, 1.8f); s.Of(C(0xEC5A30)); s.Block(-23.21f, 3.28f, -3f, 0.03f, 0.05f, 0.62f); s.Block(-23.21f, 3.72f, -3f, 0.03f, 0.05f, 0.62f); s.Block(-23.21f, 3.5f, -3.3f, 0.03f, 0.47f, 0.05f); s.Block(-23.21f, 3.5f, -2.7f, 0.03f, 0.47f, 0.05f);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f, c = a + Mathf.PI / 6f; Vector3 q = new Vector3(-22.95f + Mathf.Cos(a) * 0.24f, 3.08f, -3f + Mathf.Sin(a) * 0.24f), r = new Vector3(-22.95f + Mathf.Cos(c) * 0.24f, 3.08f, -3f + Mathf.Sin(c) * 0.24f); s.Of(C(0xEC5A30)); s.Rod(q, r, 0.025f, -1f, 4, false); s.Of(C(0xFFF6E4)); s.Rod(q, new Vector3(-22.95f + Mathf.Cos(c) * 0.14f, 2.7f, -3f + Mathf.Sin(c) * 0.14f), 0.012f, -1f, 3, false); }
                s.Of(C(0xE07A2C)); s.Lump(new Vector3(-21.4f, 0.13f, -5.2f), Vector3.one * 0.13f, new System.Random(1), 8, 5); // the ball
                // A boombox and a pile of school bags by the wall
                s.Of(C(0x34303E)); s.Block(-7.2f, 0.17f, 8.9f, 0.72f, 0.34f, 0.2f); s.Rod(new Vector3(-7.5f, 0.4f, 8.9f), new Vector3(-6.9f, 0.4f, 8.9f), 0.025f, -1f, 4); s.Of(C(0xB8C4D0)); foreach (float x in new[] { -7.42f, -6.98f }) s.Rod(new Vector3(x, 0.16f, 8.76f), new Vector3(x, 0.16f, 8.80f), 0.11f, -1f, 10); s.Of(C(0xE23A2E)); s.Block(-7.2f, 0.24f, 8.79f, 0.18f, 0.08f, 0.03f);
                s.Of(C(0x7A4AA8)); s.Lump(new Vector3(-8.1f, 0.2f, 9.2f), new Vector3(0.24f, 0.24f, 0.18f), dice); s.Of(C(0xF7C531)); s.Lump(new Vector3(-8.6f, 0.18f, 9.0f), new Vector3(0.22f, 0.21f, 0.18f), dice);
            });
        }

        void Wheel(Shape s, Vector3 at, float r, float wide)
        {
            s.Of(C(0x282432)); s.Rod(at, at + Vector3.forward * wide, r, -1f, 12); s.Of(C(0xD8D4CC)); s.Rod(at - Vector3.forward * 0.015f, at + Vector3.forward * (wide + 0.015f), r * 0.52f, -1f, 8); s.Of(C(0x6E6678)); s.Rod(at - Vector3.forward * 0.03f, at + Vector3.forward * (wide + 0.03f), r * 0.18f, -1f, 6);
        }

        // ================================================================ rails and fence

        void Bars()
        {
            Hang("Rails", new Pix(4, 4, new Color32(255, 255, 255, 255)), s =>
            {
                var (a, b) = Yard.Rails[0]; s.Of(C(0xEE4030)); s.Rod(a, b, 0.055f, -1f, 6); foreach (float x in new[] { -11.2f, -8.1f, -5f }) { s.Of(C(0xC02E28)); s.Rod(new Vector3(x, 0f, a.z), new Vector3(x, 0.74f, a.z), 0.04f); s.Block(x, 0.025f, a.z, 0.12f, 0.05f, 0.7f); }
                (a, b) = Yard.Rails[1]; s.Of(C(0xF7C531)); s.Rod(a, b, 0.055f, -1f, 6); s.Of(C(0xB8C4D0)); foreach (float k in new[] { 0.02f, 0.5f, 0.97f }) { var p = Vector3.Lerp(a, b, k); s.Rod(new Vector3(p.x, k < 0.1f ? 1.4f : 0f, p.z), p, 0.04f); }
            });
        }

        void Fence()
        {
            var p = new Pix(16, 16, 1); p.Clear(); Color32 w = C(0xC4CCD8), d = C(0x8E98A8);
            for (int i = 0; i < 16; i++) { p.Dot(i, i, w); p.Dot(i, 15 - i, d); p.Dot((i + 8) % 16, i, w); p.Dot((i + 8) % 16, 15 - i, d); }
            // Wire: twice as fine as the rest
            Hang("Fence", p, s =>
            {
                s.On(8f, 8f); const float h = 3.6f;
                s.Side(new Vector3(-24f, 0f, -18f), Vector3.forward * 36f, Vector3.up * h, false); s.Side(new Vector3(24f, 0f, -18f), Vector3.forward * 20f, Vector3.up * h); s.Side(new Vector3(-24f, 0f, -18f), Vector3.right * 48f, Vector3.up * h);
            });
            Hang("Fence posts", new Pix(4, 4, new Color32(255, 255, 255, 255)), s =>
            {
                s.Of(d); void Run(Vector3 a, Vector3 way, float l) { for (float k = 0f; k <= l + 0.01f; k += 4f) s.Rod(a + way * k, a + way * k + Vector3.up * 3.7f, 0.05f, -1f, 5); s.Rod(a + Vector3.up * 3.6f, a + way * l + Vector3.up * 3.6f, 0.04f, -1f, 5); }
                Run(new Vector3(-24f, 0f, -18f), Vector3.forward, 36f); Run(new Vector3(24f, 0f, -18f), Vector3.forward, 20f); Run(new Vector3(-24f, 0f, -18f), Vector3.right, 48f);
                s.Of(C(0xF6EEDA)); s.Block(-9f, 2.1f, -17.94f, 1.8f, 0.9f, 0.05f); s.Block(-9f, 2.1f, -18.06f, 1.8f, 0.9f, 0.05f);
            });
            var sign = new Pix(30, 15, C(0xF6EEDA)); sign.Frame(0, 0, 30, 15, C(0xC43A2C)); sign.Text("NO", 15, 1, C(0xC43A2C), 1, 1); sign.Text("BALL", 15, 7, C(0x34303E), 1, 1);
            Hang("Sign", sign, s => s.Side(new Vector3(-8.1f, 1.65f, -17.90f), Vector3.left * 1.8f, Vector3.up * 0.9f, true), false, false);
        }

        // ================================================================ beyond

        void Street()
        {
            var road = new Pix(96, 32, 2); Concrete(road, 0, 0, 96, 32, C(0x6E6874)); road.Fill(10, 15, 40, 2, C(0xF2C84A));
            Hang("Road", road, s => { s.On(192f, 192f); s.Quad(new Vector3(-140f, -0.01f, -32f), new Vector3(-140f, -0.01f, -20f), new Vector3(140f, -0.01f, -20f), new Vector3(140f, -0.01f, -32f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(23f, 1f), new Vector2(23f, 0f)); }, false);
            var plain = new Pix(4, 4, new Color32(255, 255, 255, 255));
            int[] walls = { 0xF0C49A, 0xEADFC4, 0x9ACAC4, 0xE89E84, 0xD8CC88, 0xC8AECB, 0x8EB4D8 }, roofs = { 0xA05C42, 0x745C58, 0x8A4E3E, 0x5E6078 };
            Hang("Houses", plain, s =>
            {
                s.Of(C(0xD8CCB4)); s.Box(new Vector3(-140f, -0.1f, -19.9f), new Vector3(140f, 0.05f, -18.4f)); s.Box(new Vector3(-140f, -0.1f, -33.6f), new Vector3(140f, 0.05f, -32f));
                for (int i = 0; i < 26; i++)
                {
                    bool south = i < 14; float x = south ? -95f + i * 14.5f : (i < 20 ? -52f : 50f) + Any(-6f, 6f), z = south ? -43f + Any(0f, 3f) : -14f + (i - (i < 20 ? 14 : 20)) * 15f, w = Any(8f, 11f), h = Any(3.2f, 4.4f), d = 8f; float face = south ? 1f : 0f;
                    s.Of(C(walls[dice.Next(walls.Length)])); s.Block(x, h * 0.5f, z, w, h, d);
                    s.Of(C(roofs[dice.Next(roofs.Length)])); float e = 0.6f, top = h + Any(1.8f, 2.8f); Vector3 a = new Vector3(x - w * 0.5f - e, h, z - d * 0.5f - e), b = new Vector3(x + w * 0.5f + e, h, z - d * 0.5f - e), c = new Vector3(x + w * 0.5f + e, h, z + d * 0.5f + e), f = new Vector3(x - w * 0.5f - e, h, z + d * 0.5f + e), l = new Vector3(x - w * 0.22f, top, z), r = new Vector3(x + w * 0.22f, top, z); var o = Vector2.zero;
                    s.Quad(a, l, r, b, o, o, o, o); s.Quad(c, r, l, f, o, o, o, o); s.Quad(f, l, l, a, o, o, o, o); s.Quad(b, r, r, c, o, o, o, o);
                    if (!south) { float q = x < 0f ? 1f : -1f; s.Of(C(0xFFD08A)); s.Block(x + q * (w * 0.5f + 0.02f), 1.9f, z - 1.8f, 0.06f, 1.2f, 1.6f); s.Block(x + q * (w * 0.5f + 0.02f), 1.9f, z + 1.8f, 0.06f, 1.2f, 1.6f); continue; }
                    s.Of(C(0xFFF6E4)); s.Block(x - w * 0.22f, 1.7f, z + 4.02f, 2.1f, 1.5f, 0.05f); s.Of(C(0x5C7490)); s.Block(x - w * 0.22f, 1.7f, z + 4.05f, 1.8f, 1.2f, 0.06f); s.Of(C(0xFFC070)); s.Block(x - w * 0.22f, 2.0f, z + 4.08f, 1.8f, 0.4f, 0.04f);
                    s.Of(C(0x7A4630)); s.Block(x + w * 0.24f, 1.1f, z + 4.03f, 1.1f, 2.2f, 0.08f); s.Of(C(0xB8623A)); s.Block(x + w * 0.1f, h + 1.4f, z - 1f, 0.8f, 1.8f, 0.8f);
                }
                foreach (var (x, c) in new[] { (-17f, 0xC43A3A), (6f, 0x4478B4), (21f, 0xE0CC98), (-36f, 0x4E8462) })
                {
                    s.Of(C(c)); s.Block(x, 0.62f, -21.6f, 4.4f, 0.6f, 1.8f); s.Block(x - 0.2f, 1.42f, -21.6f, 2.0f, 0.08f, 1.5f); s.Of(C(0x34425A)); s.Block(x - 0.2f, 1.12f, -21.6f, 2.5f, 0.5f, 1.6f); s.Of(C(0xFFF4C8)); s.Block(x + 2.2f, 0.68f, -21.6f, 0.04f, 0.16f, 1.4f);
                    foreach (float d in new[] { -1.4f, 1.4f }) { s.Of(C(0x282432)); s.Rod(new Vector3(x + d, 0.33f, -22.55f), new Vector3(x + d, 0.33f, -20.65f), 0.33f, -1f, 8); s.Of(C(0xD8D4CC)); s.Rod(new Vector3(x + d, 0.33f, -22.58f), new Vector3(x + d, 0.33f, -20.62f), 0.17f, -1f, 6); }
                }
                // Poles and wires
                for (int i = 0; i < 6; i++)
                {
                    float x = -85f + i * 34f; s.Of(C(0x6E5244)); s.Rod(new Vector3(x, 0f, -18.9f), new Vector3(x, 9.5f, -18.9f), 0.14f, 0.11f, 6); s.Block(x, 8.9f, -18.9f, 0.14f, 0.14f, 2.2f); if (i == 0) continue; s.Of(C(0x3A3040));
                    foreach (float z in new[] { -0.95f, 0.95f }) for (int k = 0; k < 8; k++) { float F(float t) => 9f - 1.1f * Mathf.Sin(Mathf.PI * t); s.Rod(new Vector3(x - 34f + k * 4.25f, F(k / 8f), -18.9f + z), new Vector3(x - 34f + (k + 1) * 4.25f, F((k + 1) / 8f), -18.9f + z), 0.035f, -1f, 3, false); }
                }
            }, false);
            // Hills, and the town in front of them
            Hang("Hills", plain, s =>
            {
                var o = Vector2.zero;
                foreach (var (far, high, c) in new[] { (138f, 24f, 0xB88AA0), (112f, 13f, 0x9A7690) })
                {
                    float Y(float a) => high * (0.45f + 0.3f * Mathf.Sin(a * 5f + far) + 0.17f * Mathf.Sin(a * 11f) + 0.08f * Mathf.Sin(a * 29f)); Vector3 P(float a, float y) => new Vector3(Mathf.Sin(a) * far, y, Mathf.Cos(a) * far);
                    s.Of(Pix.C(c, 60)); for (int i = 0; i < 60; i++) { float a = i / 60f * Mathf.PI * 2f, b = (i + 1) / 60f * Mathf.PI * 2f; s.Quad(P(a, -2f), P(a, Y(a)), P(b, Y(b)), P(b, -2f), o, o, o, o); }
                }
                for (int i = 0; i < 30; i++) { float a = Any(-0.9f, 0.9f) + Mathf.PI * 0.5f * (i % 2 == 0 ? 1f : -1f); float h = Any(6f, 26f), w = Any(4f, 8f); Vector3 p = new Vector3(Mathf.Sin(a) * 100f, 0f, Mathf.Cos(a) * 100f); s.Of(Pix.C(new[] { 0xA88098, 0x967090, 0xB890A0 }[i % 3], 90)); s.Block(p.x, h * 0.5f, p.z, w, h, w); s.Of(Pix.C(0xFFD890, 30)); for (int k = 0; k < 6; k++) s.Block(p.x - Mathf.Sin(a) * (w * 0.5f + 0.4f), Any(1f, h - 1f), p.z + Any(-w * 0.4f, w * 0.4f), 0.4f, 0.8f, 0.6f); }
            }, false);
        }

        void Green()
        {
            // Trees in October, and hedges
            Hang("Trees", new Pix(4, 4, new Color32(255, 255, 255, 255)), s =>
            {
                int[][] leaves = { new[] { 0xE08A30, 0xC8642A, 0xF0AE44 }, new[] { 0xC4482E, 0xA0362C, 0xE06A3A }, new[] { 0x8A9A3C, 0x6E8236, 0xB4B04A }, new[] { 0xE8B840, 0xD09430, 0xF6D468 } };
                (float x, float z, float h)[] at = { (-29f, -23.5f, 8f), (-12f, -19.4f, 7f), (3f, -35f, 9f), (15f, -19.4f, 7.5f), (30f, -12f, 8.5f), (31f, 4f, 9.5f), (-29.5f, 3f, 9f), (-31f, 14f, 8f), (38f, -30f, 9f), (-44f, -36f, 10f), (48f, 12f, 9f), (-28.5f, -9f, 7f), (29.5f, 14f, 7f), (-62f, 6f, 9f), (62f, -20f, 9f), (-22f, -36f, 8f), (24f, -36f, 9f), (-70f, -36f, 9f), (70f, -38f, 9f) };
                for (int i = 0; i < at.Length; i++)
                {
                    var (x, z, h) = at[i]; var set = leaves[(i * 7 + 2) % 4]; s.Of(C(0x6E4C3E)); var up = new Vector3(x + Any(-0.4f, 0.4f), h * 0.55f, z); s.Rod(new Vector3(x, 0f, z), up, 0.26f, 0.17f, 6);
                    for (int k = 0; k < 3; k++) { float a = k * 2.1f + i; s.Rod(up, up + new Vector3(Mathf.Cos(a) * 1.3f, 1.5f, Mathf.Sin(a) * 1.3f), 0.12f, 0.05f, 5); }
                    for (int k = 0; k < 13; k++) { float a = k * 2.4f + i, r = h * 0.21f * Mathf.Sqrt(k / 13f) * 1.5f, y = h * (0.66f + 0.30f * (1f - k / 13f) + Any(-0.05f, 0.05f)); s.Of(C(set[k % 3])); float q = h * Any(0.11f, 0.17f); s.Lump(new Vector3(x + Mathf.Cos(a) * r, y, z + Mathf.Sin(a) * r), new Vector3(q * 1.15f, q * 0.85f, q * 1.15f), dice, 7, 4); }
                }
                foreach (var (x0, z0, x1, z1) in new[] { (-25.2f, -17f, -25.2f, 17f), (25.2f, -17f, 25.2f, 1f) }) for (float k = 0f; k < 1f; k += 0.035f) { s.Of(C(new[] { 0x6E8A3C, 0x55752F, 0x86A048 }[dice.Next(3)])); s.Lump(new Vector3(Mathf.Lerp(x0, x1, k) + Any(-0.2f, 0.2f), 0.6f, Mathf.Lerp(z0, z1, k)), new Vector3(0.7f, Any(0.55f, 0.95f), 0.85f), dice, 6, 3); }
            });
        }
    }
}
