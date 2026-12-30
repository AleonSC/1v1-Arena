using System;
using System.Collections.Generic;
using Pointed.Sim;
using UnityEngine;
using Random = System.Random;

namespace Pointed
{
    /// <summary>
    /// Every kind of visitor as a list of simple shapes, 30 to the metre, looking along z. Up close they are turned into little cubes, far
    /// off into plain boxes. What a corner of the mesh belongs to is in its first texture coordinate: which part of the body, and which
    /// of the colours that somebody wears.
    /// </summary>
    public static class Folk
    {
        const int Body = 0, Head = 1, LegL = 2, LegR = 3, ArmL = 4, ArmR = 5, Limbs = 6;
        // The colours: see Look. These two are the same for everybody
        const int Skin = Look.Skin, Hair = Look.Hair, Top = Look.Top, Top2 = Look.Top2, Legs = Look.Legs, Shoe = Look.Shoe, Hat = Look.Hat, Extra = Look.Extra, Dark = 8, Light = 9;

        struct Shape
        {
            public char Kind; // b: a box, e: an egg, c: a cone
            public int Part, Slot, Alt, Every;
            public float X, Y, Z, W, H, D, R, T;
            /// <summary>Too small to be seen from afar.</summary>
            public bool Fine;

            public bool Has(float x, float y, float z)
            {
                x -= X; y -= Y; z -= Z;
                if (Kind == 'e') return Sq(2f * x / W) + Sq(2f * y / H) + Sq(2f * z / D) <= 1f;
                if (Kind == 'c') { float v = y / H + 0.5f; if (v < 0f || v > 1f) return false; float s = 1f + (T - 1f) * v; return Sq(2f * x / W / s) + Sq(2f * z / D / s) <= 1f; }
                if (Mathf.Abs(x) > W / 2f || Mathf.Abs(y) > H / 2f || Mathf.Abs(z) > D / 2f) return false;
                float r = Mathf.Min(R, Mathf.Min(W, Mathf.Min(H, D)) / 2f);
                if (r == 0f) return true;
                float a = Mathf.Max(0f, Mathf.Abs(x) - W / 2f + r), b = Mathf.Max(0f, Mathf.Abs(y) - H / 2f + r), c = Mathf.Max(0f, Mathf.Abs(z) - D / 2f + r);
                return Mathf.Sqrt(a * a + b * b + c * c) <= r + 0.35f;
            }
            static float Sq(float v) => v * v;
        }

        static Shape B(int part, int slot, float x, float y, float z, float w, float h, float d, float r = 1.2f, bool fine = false) => new Shape { Kind = 'b', Part = part, Slot = slot, Alt = -1, X = x, Y = y, Z = z, W = w, H = h, D = d, R = r, Fine = fine };
        static Shape E(int part, int slot, float x, float y, float z, float w, float h, float d) => new Shape { Kind = 'e', Part = part, Slot = slot, Alt = -1, X = x, Y = y, Z = z, W = w, H = h, D = d };
        /// <param name="t">How wide its top is, next to its foot.</param>
        static Shape C(int part, int slot, float x, float y, float z, float w, float h, float d, float t, bool fine = false) => new Shape { Kind = 'c', Part = part, Slot = slot, Alt = -1, X = x, Y = y, Z = z, W = w, H = h, D = d, T = t, Fine = fine };

        /// <summary>What everybody has. stripes: how wide each is, or 0.</summary>
        static List<Shape> Person(int stripes = 0, bool shorts = false, bool bare = false, bool open = false, bool robe = false, bool cape = false, bool pack = false, bool wings = false, bool face = true, int gloves = Skin)
        {
            var a = new List<Shape>();
            Shape Striped(Shape s) { if (stripes > 0) { s.Alt = Top2; s.Every = stripes; } return s; }
            for (int s = -1; s < 2; s += 2)
            {
                int leg = s < 0 ? LegL : LegR, arm = s < 0 ? ArmL : ArmR;
                a.Add(B(leg, shorts ? Skin : Legs, 3.5f * s, 13.5f, 0f, 5f, 22f, 6f));
                if (shorts) a.Add(B(leg, Legs, 3.5f * s, 20f, 0f, 5.4f, 10f, 6.4f));
                a.Add(B(leg, Shoe, 3.5f * s, 2f, 1f, 5f, 4f, 8f));
                var sleeve = B(arm, bare ? Skin : Top, 8f * s, 34f, 0f, 4f, 18f, 5f);
                a.Add(bare ? sleeve : Striped(sleeve));
                if (bare) a.Add(Striped(B(arm, Top, 8f * s, 40f, 0f, 4.4f, 8f, 5.4f)));
                a.Add(B(arm, gloves, 8f * s, 24f, 0f, 4f, 5f, 5f));
            }
            a.Add(Striped(B(Body, Top, 0f, 34f, 0f, 12f, 20f, 8f, 2f)));
            if (!robe) a.Add(B(Body, Dark, 0f, 25f, 0f, 12f, 2f, 8f, 1.2f, true));
            if (open) a.Add(B(Body, Top2, 0f, 35f, 3.5f, 4f, 18f, 2f, 0f));
            if (robe) { a.Add(C(Body, Top, 0f, 15f, 0f, 19f, 24f, 15f, 0.62f)); a.Add(C(Body, Top2, 0f, 4.5f, 0f, 20f, 3f, 16f, 0.95f, true)); }
            if (cape) a.Add(C(Body, Extra, 0f, 26f, -5f, 19f, 36f, 5f, 0.65f));
            if (pack) a.AddRange(new[] { B(Body, Extra, 0f, 35f, -7f, 11f, 15f, 7f, 2f), B(Body, Dark, 0f, 33f, -10.5f, 7f, 6f, 1f, 0f, true), B(Body, Extra, -4f, 37f, 3.6f, 2f, 13f, 2f, 0f, true), B(Body, Extra, 4f, 37f, 3.6f, 2f, 13f, 2f, 0f, true) });
            if (wings) for (int s = -1; s < 2; s += 2) { a.Add(E(Body, Extra, 11f * s, 42f, -6f, 18f, 20f, 2.4f)); a.Add(E(Body, Extra, 9f * s, 29f, -6f, 13f, 13f, 2.4f)); }
            a.Add(B(Body, Skin, 0f, 45f, 0f, 5f, 4f, 5f));
            a.Add(B(Head, Skin, 0f, 51.5f, 0f, 10f, 11f, 10f, 3f));
            if (face) { Eyes(a); a.Add(B(Head, Dark, 0f, 48.5f, 4.5f, 2f, 1f, 1f, 0f, true)); }
            return a;
        }
        static void Eyes(List<Shape> a) { for (int s = -1; s < 2; s += 2) a.Add(B(Head, Dark, 2.5f * s, 52f, 4.5f, 1f, 2f, 1f, 0f, true)); }

        static readonly Shape[]
            shortHair = { B(Head, Hair, 0f, 56f, -0.5f, 11f, 5f, 11f, 2.4f), B(Head, Hair, 0f, 52f, -4f, 11f, 9f, 4f, 1.5f) },
            longHair = { B(Head, Hair, 0f, 56f, -0.5f, 12f, 5f, 12f, 2.4f), B(Head, Hair, 0f, 48f, -4.5f, 13f, 18f, 4f, 1.5f), B(Head, Hair, -5.5f, 50f, -1f, 2f, 14f, 7f), B(Head, Hair, 5.5f, 50f, -1f, 2f, 14f, 7f) },
            beard = { B(Head, Hair, 0f, 47.5f, 4f, 9f, 5f, 4f), B(Head, Dark, 0f, 48.5f, 5.5f, 2f, 1f, 1f, 0f, true) },
            back = { B(Head, Hair, 0f, 51f, -4f, 11f, 8f, 4f) };

        static List<Shape> With(List<Shape> a, Shape[] hair, params Shape[] more) { a.AddRange(hair); a.AddRange(more); return a; }

        static List<Shape> Shapes(Kind kind)
        {
            Shape brim(float w) => C(Head, Hat, 0f, 56f, 0f, w, 2f, w, 0.95f);
            Shape hard(int slot, float x, float y, float z, float w, float h, float d) => B(Head, slot, x, y, z, w, h, d, 0f);
            var none = new Shape[0];
            switch (kind)
            {
                case Kind.Short: return With(Person(bare: true), shortHair);
                case Kind.Coat: return With(Person(open: true), shortHair);
                case Kind.Long: return With(Person(shorts: true), longHair);
                case Kind.Dress: return With(Person(robe: true, bare: true), longHair);
                case Kind.Striped: return With(Person(stripes: 3, bare: true), shortHair);
                case Kind.Afro: return With(Person(open: true), none, E(Head, Hair, 0f, 56f, -1.5f, 19f, 17f, 17f));
                case Kind.Bald: return With(Person(open: true), beard);
                case Kind.Cap: return With(Person(bare: true), back, B(Head, Hat, 0f, 57f, -0.5f, 11f, 5f, 11f, 2.4f), B(Head, Hat, 0f, 55.5f, 7f, 9f, 1.6f, 6f, 0.4f));
                case Kind.Beanie: return With(Person(), back, B(Head, Hat, 0f, 57f, -0.3f, 11.6f, 7f, 11.6f, 3f), B(Head, Extra, 0f, 54f, -0.3f, 12f, 2f, 12f), E(Head, Extra, 0f, 62f, 0f, 5f, 5f, 5f));
                case Kind.Bucket: return With(Person(stripes: 3, pack: true), back, C(Head, Hat, 0f, 58f, 0f, 12f, 6f, 12f, 0.8f), C(Head, Hat, 0f, 55f, 0f, 17f, 2.6f, 17f, 0.72f));
                case Kind.Hood: { var a = With(Person(pack: true), none, B(Head, Top, 0f, 52f, -1.6f, 13f, 14f, 11f, 3.5f), B(Head, Skin, 0f, 51.5f, 3.6f, 8f, 8f, 2.6f, 1f)); Eyes(a); return a; }
                case Kind.Wizard: return With(Person(robe: true), beard, B(Head, Hair, 0f, 43f, 5f, 7f, 8f, 3f), brim(20f), C(Head, Hat, 0f, 66f, -1f, 12f, 19f, 12f, 0.12f), C(Head, Extra, 0f, 58f, 0f, 12.4f, 2f, 12.4f, 0.95f, true));
                case Kind.Mushroom:
                {
                    var a = With(Person(bare: true), none, E(Head, Hat, 0f, 57f, 0f, 23f, 15f, 23f));
                    foreach (var p in new[] { new Vector3(0f, 64f, 3f), new Vector3(7f, 60f, 6f), new Vector3(-7f, 60f, 5f), new Vector3(8f, 60f, -4f), new Vector3(-7f, 61f, -6f), new Vector3(0f, 58f, 10.4f) }) a.Add(E(Head, Light, p.x, p.y, p.z, 6f, 5f, 6f));
                    return a;
                }
                case Kind.Knight: return With(Person(gloves: Top, face: false, cape: true), none, B(Head, Top, 0f, 52f, 0f, 12f, 13f, 12f, 3f), hard(Dark, 0f, 52f, 5.6f, 8f, 2f, 1.6f), B(Head, Hat, 0f, 61f, -2f, 2.4f, 7f, 11f));
                case Kind.Fairy: return With(Person(wings: true, robe: true, bare: true), longHair);
                case Kind.Robot: return With(Person(gloves: Top2, face: false), none, hard(Hat, 0f, 53f, 0f, 15f, 14f, 14f), hard(Dark, 0f, 54f, 6.8f, 11f, 6f, 1.4f), hard(Extra, -3f, 54f, 7.4f, 2f, 2f, 1.4f), hard(Extra, 3f, 54f, 7.4f, 2f, 2f, 1.4f), hard(Dark, 0f, 63f, 0f, 1f, 6f, 1f), E(Head, Extra, 0f, 67f, 0f, 4f, 4f, 4f));
                case Kind.Straw: return With(Person(bare: true), back, brim(23f), C(Head, Hat, 0f, 59.5f, 0f, 13f, 6f, 13f, 0.8f), B(Head, Extra, 0f, 57.8f, 0f, 12.6f, 1.6f, 12.6f, 1.2f, true));
                case Kind.Pirate: return With(Person(open: true, stripes: 2), beard, B(Head, Hat, 0f, 58.5f, 0f, 21f, 6f, 9f, 2f), B(Head, Hat, 0f, 60f, 0f, 12f, 8f, 11f, 2f), B(Head, Light, 0f, 59.5f, 5f, 4f, 4f, 2.4f, 1f), B(Head, Dark, 2.5f, 52f, 4.8f, 3f, 3f, 1.4f, 0f, true));
                case Kind.Viking: return With(Person(cape: true), beard, B(Head, Hat, 0f, 57f, 0f, 12f, 7f, 12f, 3f), C(Head, Light, -8f, 61f, 0f, 4f, 9f, 4f, 0.2f), C(Head, Light, 8f, 61f, 0f, 4f, 9f, 4f, 0.2f));
                case Kind.Cat: return With(Person(gloves: Top2), shortHair, C(Head, Hair, -4f, 60.5f, 0f, 5f, 6f, 3f, 0.1f), C(Head, Hair, 4f, 60.5f, 0f, 5f, 6f, 3f, 0.1f), B(Body, Hair, 0f, 24f, -10f, 3f, 3f, 13f));
                case Kind.Astronaut: return With(Person(gloves: Top2, face: false, pack: true), none, E(Head, Top, 0f, 53f, 0f, 17f, 17f, 17f), E(Head, Hat, 0f, 53f, 4f, 12f, 10f, 11f));
                case Kind.Crown:
                {
                    var a = With(Person(robe: true, cape: true), longHair, hard(Hat, 0f, 59f, 0f, 11f, 3f, 11f));
                    foreach (var p in new[] { new Vector2(-4f, 4f), new Vector2(4f, 4f), new Vector2(-4f, -4f), new Vector2(4f, -4f), new Vector2(0f, 4.6f) }) a.Add(hard(Hat, p.x, 61.5f, p.y, 2f, 4f, 2f));
                    return a;
                }
                case Kind.Pumpkin: return With(Person(robe: true, face: false), none, E(Head, Hat, 0f, 54f, 0f, 18f, 15f, 17f), hard(Dark, -3.5f, 55f, 8f, 3f, 3f, 3f), hard(Dark, 3.5f, 55f, 8f, 3f, 3f, 3f), hard(Dark, 0f, 50.5f, 7.6f, 8f, 2f, 3f), hard(Extra, 0f, 63f, 0f, 2f, 4f, 2f));
                default: return With(Person(bare: true, face: false), none, E(Head, Skin, 0f, 55f, 0f, 16f, 18f, 14f), E(Head, Dark, -4f, 54f, 5.6f, 5f, 6f, 4f), E(Head, Dark, 4f, 54f, 5.6f, 5f, 6f, 4f), hard(Skin, -4f, 66f, 0f, 1f, 7f, 1f), hard(Skin, 4f, 66f, 0f, 1f, 7f, 1f), E(Head, Extra, -4f, 70f, 0f, 4f, 4f, 4f), E(Head, Extra, 4f, 70f, 0f, 4f, 4f, 4f));
            }
        }

        /// <summary>Their mesh, in metres. fine: cube by cube.</summary>
        public static Clay Make(Kind kind, bool fine)
        {
            var clay = new Clay(1f / 30f);
            var shapes = Shapes(kind);
            if (!fine)
            {
                foreach (var p in shapes)
                {
                    if (p.Fine) continue;
                    int bands = p.Kind == 'c' || p.Kind == 'b' && p.Alt >= 0 ? 3 : 1;
                    for (int i = 0; i < bands; i++)
                    {
                        float v = (i + 0.5f) / bands, q = p.Kind == 'e' ? 0.84f : p.Kind == 'c' ? (1f + (p.T - 1f) * v) * 0.9f : 1f;
                        clay.Cube(new Vector3(p.X, p.Y + (v - 0.5f) * p.H, p.Z), new Vector3(p.W * q, p.H / bands * (p.Kind == 'e' ? 0.84f : 1f), p.D * q), p.Part, i % 2 == 1 && p.Alt >= 0 ? p.Alt : p.Slot);
                    }
                }
                return clay;
            }
            const int w = 48, h = 96, middle = w / 2; // their cubes: from side to side and from back to front, and from the floor up
            var cells = new sbyte[w * h * w];
            for (int part = 0; part < Limbs; part++)
            {
                for (int i = 0; i < cells.Length; i++) cells[i] = -1;
                foreach (var p in shapes)
                {
                    if (p.Part != part) continue;
                    for (int z = Mathf.FloorToInt(p.Z - p.D / 2f); z < p.Z + p.D / 2f; z++)
                        for (int y = Mathf.FloorToInt(p.Y - p.H / 2f); y < p.Y + p.H / 2f; y++)
                            for (int x = Mathf.FloorToInt(p.X - p.W / 2f); x < p.X + p.W / 2f; x++)
                                if (y >= 0 && p.Has(x + 0.5f, y + 0.5f, z + 0.5f)) cells[x + middle + w * (y + h * (z + middle))] = (sbyte)(p.Alt >= 0 && y / p.Every % 2 == 1 ? p.Alt : p.Slot);
                }
                int At(int x, int y, int z) => x < 0 || y < 0 || z < 0 || x >= w || y >= h || z >= w ? -1 : cells[x + w * (y + h * z)];
                for (int z = 0, n = 0; z < w; z++)
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++, n++)
                        {
                            if (cells[n] < 0) continue;
                            for (int f = 0; f < 6; f++)
                            {
                                var to = Clay.Faces[f];
                                if (At(x + (int)to.x, y + (int)to.y, z + (int)to.z) < 0) clay.Face(new Vector3(x - middle + 0.5f, y + 0.5f, z - middle + 0.5f), Vector3.one, f, to, part, cells[n]);
                            }
                        }
            }
            return clay;
        }
    }
}
