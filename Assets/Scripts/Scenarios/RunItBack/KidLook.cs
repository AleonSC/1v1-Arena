using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tapes
{
    /// <summary>What a kid bends at. The tail is whatever hangs off them: a shirt round the waist, or a ponytail.</summary>
    public enum Bone { Hips, Chest, Head, ArmR, ForeR, HandR, ArmL, ForeL, HandL, LegR, ShinR, FootR, LegL, ShinL, FootL, TailA, TailB, Count }

    /// <summary>The two kids: what they're made of and what is painted on it. Kid.cs moves them.</summary>
    public static class KidLook
    {
        /// <summary>Where every bone begins, standing with the arms down.</summary>
        public static Vector3[] Rest(int who)
        {
            var r = new Vector3[(int)Bone.Count];
            r[(int)Bone.Hips] = new Vector3(0f, 0.76f, 0f); r[(int)Bone.Chest] = new Vector3(0f, 0.90f, 0f); r[(int)Bone.Head] = new Vector3(0f, 1.22f, 0f);
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? 1f : -1f; int a = (int)Bone.ArmR + s * 3, l = (int)Bone.LegR + s * 3;
                r[a] = new Vector3(0.215f * x, 1.14f, 0f); r[a + 1] = new Vector3(0.215f * x, 1.14f - Upper, 0f); r[a + 2] = new Vector3(0.215f * x, 1.14f - Upper - Lower, 0f);
                r[l] = new Vector3(0.1f * x, 0.72f, 0f); r[l + 1] = new Vector3(0.1f * x, 0.72f - Thigh, 0f); r[l + 2] = new Vector3(0.1f * x, Ankle, 0f);
            }
            r[(int)Bone.TailA] = who == 0 ? new Vector3(0f, 0.77f, -0.165f) : new Vector3(0f, 1.47f, -0.21f);
            r[(int)Bone.TailB] = who == 0 ? new Vector3(0f, 0.60f, -0.185f) : new Vector3(0f, 1.32f, -0.27f);
            return r;
        }
        public const float Upper = 0.24f, Lower = 0.22f, Thigh = 0.33f, Shin = 0.31f, Ankle = 0.08f;

        /// <summary>One corner: how far it is from the bones it hangs on.</summary>
        public struct Corner { public byte A, B; public float W; public Vector3 AtA, AtB, Normal; }

        public sealed class Body { public Corner[] Corners; public Vector4[] Uv; public Color32[] Colors; public int[] Triangles; public Vector3[] Rest; public Texture2D Paint; }

        static readonly Body[] made = new Body[2];
        public static Body Of(int who) => made[who] != null && made[who].Paint != null ? made[who] : made[who] = new Tailor(who).Body;

        /// <summary>How many faces there are, one next to the other on the sheet, and how far apart, 0 to 1.</summary>
        public const int Faces = 6;
        public const float NextFace = 72f / 512f;

        // ================================================================ sewing

        struct Ring { public Vector3 C, U, V; public float Square, W, T; public Bone A, B; }

        sealed class Tailor
        {
            const int Wide = 512, High = 256;
            readonly Pix p = new Pix(Wide, High, 11);
            readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Corner> corners = new List<Corner>();
            readonly List<Vector4> uv = new List<Vector4>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> triangles = new List<int>();
            readonly Vector3[] rest;
            readonly int who;
            public readonly Body Body;
            int shelfX, shelfY, shelfH;

            /// <summary>Room on the sheet.</summary>
            RectInt Take(int w, int h)
            {
                if (shelfX + w > Wide) { shelfX = 0; shelfY += shelfH; shelfH = 0; }
                var r = new RectInt(shelfX, shelfY, w, h); shelfX += w; shelfH = Mathf.Max(shelfH, h);
                if (shelfY + shelfH > High) throw new Exception("The sheet of a kid is full");
                return r;
            }
            RectInt Plain(int w, int h, Color32 c) { var r = Take(w, h); p.Fill(r.x, r.y, w, h, c); return r; }
            /// <summary>Cloth: folds, and darker towards the ends.</summary>
            RectInt Cloth(int w, int h, Color32 c, int folds, float dirt = 0f)
            {
                var r = Plain(w, h, c); Color32 dark = Pix.Tone(c, 0.80f), light = Pix.Tone(c, 1.16f);
                for (int i = 0; i < folds; i++)
                {
                    int x = p.Pick(w - 6), y = p.Pick(h - 3), l = 4 + p.Pick(8), up = p.Pick(3) - 1;
                    for (int k = 0; k < l; k++) { int py = r.y + Mathf.Clamp(y + up * k / 3, 0, h - 2), px = r.x + Mathf.Min(x + k, w - 1); p.Dot(px, py, dark); if (k > 0 && k < l - 1) p.Dot(px, py + 1, light); }
                }
                if (dirt > 0f) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (Pix.Spread(x, y, (y / (float)h - 1f + dirt) * 1.2f)) p.Dot(r.x + x, r.y + y, Pix.Tone(c, 0.84f));
                return r;
            }

            static Ring R(float y, float w, float d, Bone a, float z = 0f, float x = 0f, float square = 2.5f, Bone b = Bone.Count, float mix = 0f) =>
                new Ring { C = new Vector3(x, y, z), U = new Vector3(w, 0f, 0f), V = new Vector3(0f, 0f, d), Square = square, A = a, B = b == Bone.Count ? a : b, W = mix };
            /// <summary>One that is stacked along z, for shoes.</summary>
            static Ring Z(float z, float w, float h, float y, float x, Bone a, float square = 2.5f) => new Ring { C = new Vector3(x, y, z), U = new Vector3(w, 0f, 0f), V = new Vector3(0f, h, 0f), Square = square, A = a, B = a };

            /// <summary>A skin over rings. On the sheet it is cut open at the back: the middle of its room is the front.</summary>
            void Tube(RectInt room, int sides, Ring[] rings, bool even = false, bool face = false)
            {
                int first = at.Count, n = rings.Length;
                float all = 0f; var far = new float[n];
                for (int i = 1; i < n; i++) { float open = Mathf.Abs(rings[i].U.magnitude + rings[i].V.magnitude - rings[i - 1].U.magnitude - rings[i - 1].V.magnitude) * 0.5f, along = (rings[i].C - rings[i - 1].C).magnitude; far[i] = all += even ? along : Mathf.Sqrt(open * open + along * along); }
                Vector3 P(int j, int i)
                {
                    var r = rings[j]; float a = i * Mathf.PI * 2f / sides, s = Mathf.Sin(a), c = -Mathf.Cos(a), e = 2f / r.Square;
                    return r.C + r.U * (Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e)) + r.V * (Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e));
                }
                for (int j = 0; j < n; j++)
                    for (int i = 0; i <= sides; i++)
                    {
                        Vector3 here = P(j, i), round = P(j, i + 1) - P(j, i - 1), along = P(Mathf.Min(j + 1, n - 1), i) - P(Mathf.Max(j - 1, 0), i), m = Vector3.Cross(round, along);
                        if (m.sqrMagnitude < 1e-12f) m = here - rings[j].C;
                        m = m.normalized; if (Vector3.Dot(m, here - rings[j].C + (j == 0 ? -1f : j == n - 1 ? 1f : 0f) * (rings[n - 1].C - rings[0].C) * 0.2f) < 0f) m = -m;
                        Sew(here, m, rings[j].A, rings[j].B, rings[j].W, new Vector4((room.x + i / (float)sides * room.width) / Wide, 1f - (room.y + 0.02f + far[j] / all * (room.height - 0.04f)) / High, face ? 1f : 0f, 0f));
                        if (i > 0 && j > 0) Two(first, j, i, sides + 1);
                    }
            }
            void Two(int first, int j, int i, int wide) { int q = first + j * wide + i, up = q - wide; triangles.AddRange(new[] { q, up, q - 1, q - 1, up, up - 1 }); }

            void Sew(Vector3 here, Vector3 n, Bone a, Bone b, float w, Vector4 t)
            {
                at.Add(here); normals.Add(n); uv.Add(t); colors.Add(new Color32(255, 255, 255, 255));
                corners.Add(new Corner { A = (byte)a, B = (byte)b, W = w, AtA = here - rest[(int)a], AtB = here - rest[(int)b], Normal = n });
            }

            /// <summary>A sheet of cloth: rows from the top down, each with its bones.</summary>
            void Sheet(RectInt room, Func<int, int, Vector3> where, int across, int down, Func<int, (Bone, Bone, float)> hangs)
            {
                int first = at.Count;
                for (int j = 0; j <= down; j++)
                    for (int i = 0; i <= across; i++)
                    {
                        Vector3 r = where(Mathf.Min(i + 1, across), j) - where(Mathf.Max(i - 1, 0), j), d = where(i, Mathf.Min(j + 1, down)) - where(i, Mathf.Max(j - 1, 0));
                        var h = hangs(j);
                        Sew(where(i, j), Vector3.Cross(r, d).normalized, h.Item1, h.Item2, h.Item3, new Vector4((room.x + i / (float)across * room.width) / Wide, 1f - (room.y + j / (float)down * room.height) / High, 0f, 0f));
                        if (i > 0 && j > 0) Two(first, j, i, across + 1);
                    }
            }

            /// <summary>A stub between two points: a thumb, a knot, a nose.</summary>
            void Stub(RectInt room, Vector3 a, Vector3 b, float ra, float rb, Bone bone, Bone end = Bone.Count, int sides = 6)
            {
                Vector3 way = (b - a).normalized, u = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, v = Vector3.Cross(way, u);
                Ring At(Vector3 c, float r, Bone o) => new Ring { C = c, U = u * r, V = v * r, Square = 2.2f, A = o, B = o };
                if (end == Bone.Count) end = bone;
                Tube(room, sides, new[] { At(a - way * ra * 0.5f, ra * 0.4f, bone), At(a, ra, bone), At(b, rb, end), At(b + way * rb * 0.5f, rb * 0.4f, end) });
            }

            // ================================================================ painting

            static readonly Color32 ink = Pix.C(0x1C1326), white = Pix.C(0xFFF8EC);

            /// <summary>All the way round the head, 72 across: the face is in the middle.</summary>
            void Head(RectInt r, Color32 skin, Color32 hair, int face)
            {
                Color32 dark = Pix.Tone(skin, 0.80f), blush = Pix.Mix(skin, Pix.C(0xE2523F), 0.35f), lip = Pix.Mix(skin, Pix.C(0x6A1E2A), 0.65f);
                p.Fill(r.x, r.y, r.width, r.height, skin);
                int m = r.x + 36, e = r.y + 17;
                p.Fill(r.x, r.y, 72, 14, hair); // under the hat
                for (int x = 0; x < 72; x++)
                {
                    int off = Mathf.Abs(x - 36), low = off > 25 ? 26 : off > 19 ? 20 + (off & 1) * 2 : 14 + (who == 0 ? new[] { 1, 2, 3, 1, 0, 1, 2 }[x % 7] : new[] { 0, 1, 2, 2, 1 }[x % 5] + (off > 13 ? 3 : 0));
                    p.Fill(r.x + x, r.y + 12, 1, low - 12, hair);
                }
                p.Fill(m - 18, r.y + 30, 36, 2, dark); // under the chin
                if (face != 4) { p.Fill(m - 11, e + 5, 3, 2, blush); p.Fill(m + 8, e + 5, 3, 2, blush); }
                if (who == 0) foreach (int x in new[] { -10, -8, 8, 10 }) p.Dot(m + x, e + 5 + (x & 2) / 2, dark); // freckles
                for (int s = -1; s <= 1; s += 2)
                {
                    int x = m + s * 5 - (s < 0 ? 3 : 1); // the left end of an eye of 4
                    switch (face)
                    {
                        case 1: p.Fill(x, e + 2, 4, 1, ink); p.Dot(x + (s < 0 ? 0 : 3), e + 1, ink); break;
                        case 2: p.Fill(x, e + 1, 4, 2, ink); p.Dot(x + 1, e + 1, white); for (int k = 0; k < 5; k++) p.Dot(m + s * (3 + k) - (s < 0 ? 1 : 0), e - 1 - k / 2, ink); break;
                        case 4: for (int k = 0; k < 4; k++) { p.Dot(x + k, e + k, ink); p.Dot(x + 3 - k, e + k, ink); } break;
                        default:
                            int tall = 5;
                            p.Fill(x, e - (face == 5 ? 1 : 0), 4, tall, ink); p.Fill(x + 1, e - (face == 5 ? 1 : 0), 1, 2, white); p.Dot(x + 2, e + (face == 5 ? 2 : 3), Pix.C(who == 0 ? 0x5C8FB0 : 0x9A5A2A));
                            if (face == 3) { p.Fill(x, e + 3, 4, 2, skin); p.Dot(x, e + 2, skin); p.Dot(x + 3, e + 2, skin); }
                            if (who == 1) p.Dot(x + (s < 0 ? -1 : 4), e, ink); // lashes
                            break;
                    }
                }
                int l = r.y + 25;
                switch (face)
                {
                    case 0: p.Fill(m - 3, l + 1, 6, 1, lip); p.Dot(m + 3, l, lip); break;
                    case 1: p.Fill(m - 3, l + 1, 6, 1, lip); break;
                    case 2: p.Fill(m - 4, l, 8, 3, lip); p.Fill(m - 3, l + 1, 6, 1, white); break;
                    case 3: p.Fill(m - 5, l - 1, 10, 1, ink); p.Fill(m - 4, l, 8, 1, white); p.Fill(m - 4, l + 1, 8, 1, ink); p.Fill(m - 3, l + 2, 6, 1, Pix.C(0xD9465A)); break;
                    case 4: for (int k = 0; k < 8; k++) p.Dot(m - 4 + k, l + (k >> 1 & 1), ink); break;
                    default: p.Fill(m - 2, l - 1, 4, 4, ink); p.Fill(m - 1, l + 1, 2, 1, Pix.C(0xD9465A)); break;
                }
            }

            public Tailor(int who)
            {
                this.who = who; rest = KidLook.Rest(who);
                bool red = who == 0;
                Color32 skin = Pix.C(red ? 0xE3A47C : 0xA0683F), hair = Pix.C(red ? 0x5A3220 : 0x241620), hat = Pix.C(red ? 0xE23A2E : 0xF7C531),
                    top = Pix.C(red ? 0xF6EFDF : 0x17A79B), arm = Pix.C(red ? 0x34344A : 0x17A79B), trousers = Pix.C(red ? 0x4F70A8 : 0xC4A370), shoe = Pix.C(red ? 0x2C2838 : 0xF4EEE0);

                // ---- the head, once for every face
                var head = Take(72 * Faces, 32);
                for (int f = 0; f < Faces; f++) Head(new RectInt(head.x + f * 72, 0, 72, 32), skin, hair, f);
                head.width = 72;
                Tube(head, 14, new[]
                {
                    R(1.665f, 0.02f, 0.02f, Bone.Head), R(1.64f, 0.11f, 0.12f, Bone.Head), R(1.59f, 0.16f, 0.17f, Bone.Head), R(1.52f, 0.186f, 0.192f, Bone.Head), R(1.43f, 0.196f, 0.198f, Bone.Head), R(1.35f, 0.192f, 0.194f, Bone.Head, 0.004f),
                    R(1.28f, 0.166f, 0.174f, Bone.Head, 0.014f), R(1.235f, 0.12f, 0.13f, Bone.Head, 0.02f), R(1.215f, 0.05f, 0.06f, Bone.Head, 0.01f),
                }, true, true);
                var bare = Plain(16, 8, skin);
                Stub(bare, new Vector3(0f, 1.385f, 0.18f), new Vector3(0f, 1.365f, 0.215f), 0.02f, 0.024f, Bone.Head);
                for (int s = -1; s <= 1; s += 2) Stub(bare, new Vector3(s * 0.185f, 1.39f, -0.01f), new Vector3(s * 0.212f, 1.395f, -0.02f), 0.036f, 0.034f, Bone.Head);
                Tube(bare, 8, new[] { R(1.26f, 0.07f, 0.07f, Bone.Head), R(1.18f, 0.075f, 0.075f, Bone.Chest) });

                // ---- hair and hat
                var locks = Cloth(48, 14, hair, 4);
                for (int x = 0; x < 48; x += 2) p.Fill(locks.x + x, locks.y + 4 + p.Pick(5), 1, 9, Pix.Tone(hair, 1.14f));
                if (red)
                {
                    Tube(locks, 12, new[] { R(1.54f, 0.19f, 0.18f, Bone.Head, -0.03f), R(1.42f, 0.208f, 0.184f, Bone.Head, -0.04f), R(1.31f, 0.196f, 0.165f, Bone.Head, -0.052f), R(1.265f, 0.15f, 0.12f, Bone.Head, -0.055f) });
                    for (int i = 0; i < 5; i++) Stub(locks, new Vector3(-0.13f + i * 0.062f, 1.47f, 0.175f - Mathf.Abs(i - 2) * 0.012f), new Vector3(-0.12f + i * 0.068f, 1.435f - (i & 1) * 0.012f, 0.202f - Mathf.Abs(i - 2) * 0.012f), 0.034f, 0.014f, Bone.Head, Bone.Count, 5);
                    var wool = Take(56, 30); p.Fill(wool.x, wool.y, 56, 30, hat);
                    for (int x = 0; x < 56; x++) { if (x % 4 == 0) p.Fill(wool.x + x, wool.y, 1, 18, Pix.Tone(hat, 0.80f)); if (x % 4 == 2) p.Fill(wool.x + x, wool.y + 3, 1, 15, Pix.Tone(hat, 1.14f)); if (x % 3 == 0) p.Fill(wool.x + x, wool.y + 20, 1, 10, Pix.Tone(hat, 0.72f)); }
                    p.Fill(wool.x, wool.y + 18, 56, 2, Pix.Tone(hat, 0.62f)); p.Fill(wool.x + 24, wool.y + 21, 8, 7, white); p.Text("X", wool.x + 26, wool.y + 21, ink);
                    Tube(wool, 14, new[]
                    {
                        R(1.765f, 0.002f, 0.002f, Bone.Head, -0.05f), R(1.75f, 0.10f, 0.10f, Bone.Head, -0.045f), R(1.70f, 0.165f, 0.17f, Bone.Head, -0.03f), R(1.61f, 0.205f, 0.21f, Bone.Head, -0.014f), R(1.555f, 0.212f, 0.217f, Bone.Head, -0.004f),
                        R(1.56f, 0.232f, 0.236f, Bone.Head), R(1.49f, 0.232f, 0.236f, Bone.Head), R(1.48f, 0.20f, 0.20f, Bone.Head),
                    });
                }
                else
                {
                    Tube(locks, 12, new[] { R(1.54f, 0.20f, 0.18f, Bone.Head, -0.03f), R(1.42f, 0.216f, 0.188f, Bone.Head, -0.036f), R(1.30f, 0.205f, 0.175f, Bone.Head, -0.046f), R(1.22f, 0.15f, 0.12f, Bone.Head, -0.06f) });
                    for (int i = 0; i < 4; i++) Stub(locks, new Vector3(-0.10f + i * 0.066f, 1.52f, 0.172f), new Vector3(-0.13f + i * 0.066f, 1.47f, 0.198f), 0.038f, 0.02f, Bone.Head, Bone.Count, 5);
                    var cap = Take(56, 20); p.Fill(cap.x, cap.y, 56, 20, hat);
                    for (int x = 4; x < 56; x += 9) p.Fill(cap.x + x, cap.y, 1, 17, Pix.Tone(hat, 0.80f));
                    p.Fill(cap.x, cap.y + 17, 56, 3, Pix.C(0x17A79B)); p.Fill(cap.x + 23, cap.y + 12, 10, 5, hair); // the gap over the strap
                    Tube(cap, 14, new[] { R(1.735f, 0.002f, 0.002f, Bone.Head, -0.02f), R(1.72f, 0.10f, 0.105f, Bone.Head, -0.018f), R(1.67f, 0.168f, 0.175f, Bone.Head, -0.012f), R(1.585f, 0.207f, 0.213f, Bone.Head, -0.004f), R(1.505f, 0.213f, 0.219f, Bone.Head), R(1.495f, 0.19f, 0.19f, Bone.Head) });
                    var peak = Plain(24, 10, Pix.Tone(hat, 0.92f)); p.Fill(peak.x, peak.y + 8, 24, 2, Pix.Tone(hat, 0.70f)); // to the back
                    for (int side = 0; side < 2; side++) { float dy = side * -0.014f; Sheet(peak, (i, j) => { float a = (i / 6f - 0.5f) * 2f, far = j / 2f; return new Vector3(a * 0.165f * (1f - far * far * 0.18f), 1.525f + dy - far * 0.045f - a * a * 0.045f, -0.17f - far * 0.19f * Mathf.Sqrt(1f - a * a * 0.62f)); }, 6, 2, j => (Bone.Head, Bone.Head, 0f)); }
                    // the ponytail
                    var tail = Cloth(24, 22, hair, 4); p.Fill(tail.x, tail.y + 3, 24, 3, Pix.C(0xE2466E));
                    Tube(tail, 8, new[]
                    {
                        R(1.50f, 0.03f, 0.03f, Bone.Head, -0.18f), R(1.48f, 0.05f, 0.045f, Bone.TailA, -0.215f), R(1.41f, 0.066f, 0.058f, Bone.TailA, -0.25f), R(1.32f, 0.068f, 0.058f, Bone.TailA, -0.27f, 0f, 2.5f, Bone.TailB, 0.5f),
                        R(1.23f, 0.052f, 0.045f, Bone.TailB, -0.28f), R(1.14f, 0.024f, 0.022f, Bone.TailB, -0.27f), R(1.12f, 0.005f, 0.005f, Bone.TailB, -0.265f),
                    });
                }

                // ---- shirt
                var body = Cloth(88, 40, top, 9);
                int cx = body.x + 44, cy = body.y;
                if (red)
                {
                    p.Fill(cx - 7, cy + 6, 14, 1, Pix.Tone(top, 0.8f));
                    Color32 a = Pix.C(0xF2A23A), b = Pix.C(0xE2502D), c = Pix.C(0x7A2D5C); // a sun going down behind bars
                    for (int y = 0; y < 14; y++) for (int x = -7; x < 7; x++) { float d = (x + 0.5f) * (x + 0.5f) + (y - 6.5f) * (y - 6.5f); if (d < 49f && !(y > 6 && (y & 1) == 0)) p.Dot(cx + x, cy + 11 + y, y < 5 ? a : y < 9 ? b : c); }
                    p.Fill(cx - 7, cy + 27, 14, 1, c);
                    p.Text("RUN", body.x + 1, cy + 13, b); p.Text("IT", body.x + 70, cy + 13, b); p.Text("IT", body.x + 76, cy + 13, b);
                }
                else
                {
                    p.Fill(body.x, cy + 13, 88, 5, Pix.C(0xF4EEE0)); p.Fill(body.x, cy + 15, 88, 1, Pix.C(0xF7C531)); // a stripe all the way round
                    p.Fill(cx - 10, cy + 25, 20, 10, Pix.Tone(top, 0.86f)); p.Frame(cx - 10, cy + 25, 20, 10, Pix.Tone(top, 0.66f)); // the pocket
                    p.Fill(cx - 3, cy + 4, 1, 9, white); p.Fill(cx + 3, cy + 4, 1, 7, white); p.Text("96", cx - 5, cy + 11, ink); p.Text("9", body.x + 1, cy + 11, ink); p.Text("6", body.x + 82, cy + 11, ink);
                    p.Fill(body.x, cy + 37, 88, 3, Pix.Tone(top, 0.76f));
                }
                Tube(body, 12, new[]
                {
                    R(1.24f, 0.05f, 0.05f, Bone.Chest), R(1.228f, 0.105f, 0.095f, Bone.Chest), R(1.19f, 0.175f, 0.12f, Bone.Chest), R(1.13f, 0.212f, 0.138f, Bone.Chest), R(1.02f, 0.208f, 0.148f, Bone.Chest),
                    R(0.90f, 0.198f, 0.142f, Bone.Hips, 0f, 0f, 2.5f, Bone.Chest, 0.5f), R(0.80f, 0.206f, 0.150f, Bone.Hips), R(0.70f, 0.218f, 0.160f, Bone.Hips), R(0.695f, 0.17f, 0.13f, Bone.Hips),
                });
                if (!red)
                {
                    var hood = Cloth(48, 14, Pix.Tone(top, 0.93f), 3); p.Fill(hood.x + 14, hood.y, 20, 5, Pix.Tone(top, 0.58f));
                    Tube(hood, 12, new[] { R(1.262f, 0.125f, 0.125f, Bone.Chest, -0.02f), R(1.255f, 0.165f, 0.165f, Bone.Chest, -0.045f), R(1.20f, 0.185f, 0.185f, Bone.Chest, -0.065f), R(1.12f, 0.15f, 0.15f, Bone.Chest, -0.075f), R(1.07f, 0.09f, 0.09f, Bone.Chest, -0.07f) });
                }

                // ---- trousers
                var seat = Cloth(64, 14, trousers, 3);
                p.Fill(seat.x + 31, seat.y, 1, 12, Pix.Tone(trousers, 0.7f)); p.Frame(seat.x + 4, seat.y + 4, 9, 9, Pix.Tone(trousers, 0.74f)); p.Frame(seat.x + 51, seat.y + 4, 9, 9, Pix.Tone(trousers, 0.74f));
                Tube(seat, 12, new[] { R(0.82f, 0.19f, 0.135f, Bone.Hips), R(0.72f, 0.196f, 0.145f, Bone.Hips), R(0.64f, 0.188f, 0.14f, Bone.Hips), R(0.60f, 0.11f, 0.09f, Bone.Hips) });
                var leg = Cloth(48, 44, trousers, 8, 0.30f);
                p.Fill(leg.x + 12, leg.y, 1, 43, Pix.Tone(trousers, 0.76f)); p.Fill(leg.x + 36, leg.y, 1, 43, Pix.Tone(trousers, 0.76f)); // seams
                p.Fill(leg.x, leg.y + 40, 48, 1, Pix.Tone(trousers, 0.7f));
                if (red) { p.Fill(leg.x + 20, leg.y + 19, 8, 6, Pix.Tone(trousers, 1.3f)); p.Fill(leg.x + 21, leg.y + 21, 6, 2, skin); p.Dot(leg.x + 22, leg.y + 20, white); p.Dot(leg.x + 25, leg.y + 23, white); } // the knees are through
                else for (int s = 0; s < 2; s++) { int x = leg.x + (s == 0 ? 7 : 31); p.Fill(x, leg.y + 14, 11, 10, Pix.Tone(trousers, 0.92f)); p.Frame(x, leg.y + 14, 11, 10, Pix.Tone(trousers, 0.72f)); p.Fill(x, leg.y + 14, 11, 3, Pix.Tone(trousers, 0.8f)); p.Dot(x + 5, leg.y + 16, ink); }
                var upper = Take(40, 20); p.Fill(upper.x, upper.y, 40, 20, shoe);
                { // laces on top, a flash on both sides, the toe cap at the far end
                    Color32 flash = Pix.C(red ? 0xE23A2E : 0x17A79B);
                    p.Fill(upper.x, upper.y + 15, 40, 5, red ? Pix.C(0xF4EEE0) : Pix.Tone(shoe, 0.9f));
                    for (int k = 0; k < 4; k++) p.Fill(upper.x + 16, upper.y + 5 + k * 2, 8, 1, red ? white : Pix.C(0xE2466E));
                    for (int k = 0; k < 7; k++) { p.Fill(upper.x + 8 + k / 2, upper.y + 3 + k, 2, 2, flash); p.Fill(upper.x + 30 - k / 2, upper.y + 3 + k, 2, 2, flash); }
                    p.Fill(upper.x, upper.y, 40, 2, flash);
                }
                var sole = Plain(40, 12, Pix.C(0xF4EEE0)); for (int y = 0; y < 12; y += 2) p.Fill(sole.x, sole.y + y, 6, 1, Pix.C(0x9A8E80)); for (int y = 0; y < 12; y += 2) p.Fill(sole.x + 34, sole.y + y, 6, 1, Pix.C(0x9A8E80));

                // ---- arms
                var sleeve = Cloth(36, 14, top, 2); p.Fill(sleeve.x, sleeve.y + 11, 36, 1, Pix.Tone(top, 0.78f));
                var longs = Cloth(36, 30, arm, 5); p.Fill(longs.x, longs.y + 26, 36, 4, Pix.Tone(arm, red ? 1.18f : 0.76f));
                if (red) for (int y = 14; y < 24; y += 4) p.Fill(longs.x, longs.y + y, 36, 1, Pix.C(0xE23A2E)); else p.Fill(longs.x + 7, longs.y, 3, 26, Pix.C(0xF4EEE0));
                var hand = Plain(24, 12, skin); for (int k = 0; k < 4; k++) p.Fill(hand.x + 9 + k * 2, hand.y + 7, 1, 5, Pix.Tone(skin, 0.74f));
                if (!red) p.Fill(hand.x, hand.y, 24, 2, Pix.C(0xE2466E)); // a band round the wrist

                for (int s = 0; s < 2; s++)
                {
                    float x = s == 0 ? 1f : -1f;
                    Bone A = Bone.ArmR + s * 3, F = A + 1, H = A + 2, L = Bone.LegR + s * 3, S = L + 1, T = L + 2;
                    float ax = 0.215f * x, lx = 0.1f * x;
                    if (red)
                    {
                        Tube(sleeve, 8, new[] { R(1.20f, 0.03f, 0.04f, A, 0f, 0.18f * x), R(1.18f, 0.082f, 0.085f, A, 0f, 0.20f * x), R(1.11f, 0.094f, 0.098f, A, 0f, ax), R(1.00f, 0.098f, 0.104f, A, 0f, ax), R(0.995f, 0.066f, 0.07f, A, 0f, ax) });
                        Tube(longs, 8, new[] { R(1.06f, 0.064f, 0.066f, A, 0f, ax), R(0.95f, 0.062f, 0.064f, A, 0f, ax, 2.5f, F, 0.25f), R(0.90f, 0.062f, 0.064f, A, 0f, ax, 2.5f, F, 0.5f), R(0.85f, 0.062f, 0.064f, A, 0f, ax, 2.5f, F, 0.8f), R(0.74f, 0.060f, 0.063f, F, 0f, ax), R(0.715f, 0.066f, 0.069f, F, 0f, ax), R(0.69f, 0.064f, 0.067f, F, 0f, ax), R(0.688f, 0.04f, 0.04f, F, 0f, ax) });
                    }
                    else
                        Tube(longs, 8, new[] { R(1.20f, 0.03f, 0.04f, A, 0f, 0.18f * x), R(1.18f, 0.084f, 0.088f, A, 0f, 0.20f * x), R(1.08f, 0.088f, 0.094f, A, 0f, ax), R(0.95f, 0.080f, 0.086f, A, 0f, ax, 2.5f, F, 0.25f), R(0.90f, 0.080f, 0.086f, A, 0f, ax, 2.5f, F, 0.5f), R(0.85f, 0.080f, 0.086f, A, 0f, ax, 2.5f, F, 0.8f), R(0.755f, 0.082f, 0.086f, F, 0f, ax), R(0.735f, 0.064f, 0.068f, F, 0f, ax), R(0.69f, 0.062f, 0.066f, F, 0f, ax), R(0.688f, 0.04f, 0.04f, F, 0f, ax) });
                    Tube(hand, 8, new[] { R(0.71f, 0.036f, 0.044f, H, 0f, ax), R(0.685f, 0.05f, 0.058f, H, 0f, ax), R(0.635f, 0.056f, 0.068f, H, 0.004f, ax), R(0.585f, 0.05f, 0.06f, H, 0.008f, ax), R(0.562f, 0.022f, 0.03f, H, 0.01f, ax) }, true);
                    Stub(bare, new Vector3(ax - 0.012f * x, 0.665f, 0.045f), new Vector3(ax - 0.02f * x, 0.622f, 0.088f), 0.024f, 0.02f, H);

                    Tube(leg, 8, new[]
                    {
                        R(0.76f, 0.075f, 0.10f, Bone.Hips, 0f, 0.09f * x, 2.5f, L, 0.5f), R(0.69f, 0.112f, 0.130f, L, 0f, lx), R(0.56f, 0.110f, 0.124f, L, 0f, lx), R(0.44f, 0.104f, 0.116f, L, 0f, lx, 2.5f, S, 0.25f), R(0.39f, 0.103f, 0.116f, L, 0f, lx, 2.5f, S, 0.5f), R(0.34f, 0.103f, 0.115f, L, 0f, lx, 2.5f, S, 0.8f),
                        R(0.22f, 0.110f, 0.122f, S, 0f, lx), R(0.115f, 0.122f, 0.140f, S, 0.01f, lx), R(0.075f, 0.120f, 0.140f, S, 0.012f, lx), R(0.08f, 0.06f, 0.07f, S, 0f, lx),
                    });
                    Tube(upper, 10, new[] { Z(0.228f, 0.02f, 0.012f, 0.055f, lx, T), Z(0.205f, 0.064f, 0.034f, 0.062f, lx, T), Z(0.14f, 0.080f, 0.050f, 0.072f, lx, T), Z(0.06f, 0.074f, 0.066f, 0.088f, lx, T), Z(-0.02f, 0.068f, 0.076f, 0.098f, lx, T), Z(-0.095f, 0.06f, 0.062f, 0.088f, lx, T), Z(-0.108f, 0.03f, 0.035f, 0.08f, lx, T) });
                    Tube(sole, 10, new[] { Z(0.240f, 0.03f, 0.018f, 0.026f, lx, T, 4f), Z(0.205f, 0.074f, 0.024f, 0.024f, lx, T, 4f), Z(0.13f, 0.088f, 0.024f, 0.024f, lx, T, 4f), Z(0f, 0.076f, 0.024f, 0.024f, lx, T, 4f), Z(-0.10f, 0.070f, 0.024f, 0.024f, lx, T, 4f), Z(-0.12f, 0.045f, 0.02f, 0.024f, lx, T, 4f) });
                }

                if (red)
                {
                    // ---- a flannel shirt tied round the waist
                    var check = Take(48, 34); Color32 a = Pix.C(0xC23A35), b = Pix.C(0x5A1E34), c = Pix.C(0xF0C060);
                    for (int y = 0; y < 34; y++) for (int x = 0; x < 48; x++) { bool u = x % 8 < 4, v = y % 8 < 4; p.Dot(check.x + x, check.y + y, u && v ? b : u || v ? ((x + y) % 2 == 0 ? b : a) : a); if (x % 8 == 6 || y % 8 == 6) p.Dot(check.x + x, check.y + y, Pix.Mix(a, c, 0.55f)); }
                    var band = new RectInt(check.x, check.y, 48, 8);
                    Tube(band, 12, new[] { R(0.835f, 0.19f, 0.135f, Bone.Hips), R(0.83f, 0.222f, 0.168f, Bone.Hips), R(0.775f, 0.232f, 0.178f, Bone.Hips), R(0.755f, 0.19f, 0.14f, Bone.Hips) });
                    Sheet(check, (i, j) => { float q = (i / 6f - 0.5f) * 2f; return new Vector3(q * (0.225f + j * 0.012f), 0.80f - j * 0.083f - (j == 4 ? 0.03f * (1f - q * q) : 0f), -0.175f + q * q * 0.10f - j * 0.008f + ((i & 1) == 0 ? 0.008f : -0.008f) * j * 0.5f); }, 6, 4,
                        j => j == 0 ? (Bone.Hips, Bone.Hips, 0f) : j == 1 ? (Bone.Hips, Bone.TailA, 0.6f) : j == 2 ? (Bone.TailA, Bone.TailB, 0.3f) : (Bone.TailB, Bone.TailB, 0f));
                    Stub(band, new Vector3(-0.03f, 0.79f, 0.185f), new Vector3(0.035f, 0.785f, 0.185f), 0.036f, 0.036f, Bone.Hips);
                    Stub(band, new Vector3(0.025f, 0.775f, 0.19f), new Vector3(0.085f, 0.60f, 0.195f), 0.026f, 0.036f, Bone.Hips);
                    Stub(band, new Vector3(-0.025f, 0.775f, 0.19f), new Vector3(-0.06f, 0.635f, 0.20f), 0.026f, 0.034f, Bone.Hips);
                }

                Body = new Body { Corners = corners.ToArray(), Uv = uv.ToArray(), Colors = colors.ToArray(), Triangles = triangles.ToArray(), Rest = rest, Paint = p.Done("Kid " + who, false) };
            }
        }
    }
}
