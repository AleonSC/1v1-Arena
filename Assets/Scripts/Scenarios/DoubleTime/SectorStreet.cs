using System.Collections.Generic;
using Sector.Sim;
using UnityEngine;

namespace Sector
{
    using Block = Sim.Block; // there is another one, outside

    /// <summary>The street the course goes down: houses with shops and signs, towers behind them, gates across it, and what is in the way.</summary>
    public sealed class SectorStreet
    {
        /// <summary>The walls on both sides, and the middle of the rival's lane.</summary>
        public const float Left = -4.4f, Right = 7.8f, Rival = 4.425f;
        const float Chunk = 64f;
        const string letters = "ラーメンホテル酒場電脳薬質カオケ第七区";
        static readonly string[] signs = { "ラーメン", "ホテル", "酒場", "電脳", "薬", "質", "カラオケ" };

        readonly Course course;
        readonly List<Mesh> made = new List<Mesh>();
        readonly SectorShape s = new SectorShape();

        static float Hash(float a, float b) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.547f, 1f);
        static Color32 P(Color c, float glow = 0f) => SectorShape.Paint(c, glow);

        public SectorStreet(Transform world, Course course, Material solid, Material wet, Material road)
        {
            this.course = course;
            s.Bend = p => new Vector3(p.x + Course.Look(course.Across, p.z), p.y + Course.Look(course.High, p.z), p.z);
            s.Ground = z => Course.Look(course.High, z);
            float end = course.Length + Course.Beyond - 8f;
            for (float from = -32f; from < end; from += Chunk)
            {
                float to = Mathf.Min(from + Chunk, end);
                s.Clear();
                for (int i = Mathf.CeilToInt(from / 6.4f); i * 6.4f < to; i++) { House(i, -1); House(i, 1); }
                for (int i = Mathf.CeilToInt(from / 17f); i * 17f < to; i++) { Behind(i, -1); Behind(i, 1); }
                for (int i = Mathf.CeilToInt(from / 23f); i * 23f < to; i++) Gate(i);
                foreach (var b in course.Blocks) if (b.At >= from && b.At < to) { if (b.Slide) Beam(b.At); else Pit(b); }
                for (int leg = 0; leg < Rules.Legs; leg++)
                {
                    float z = course.From[leg + 1] + SectorView.Stop;
                    if (z < from || z >= to) continue;
                    if (leg == Rules.Legs - 1) Arch(course.Length + 0.4f); else { Posts(0f, z, 1f); Posts(Rival, z + SectorView.Theirs, 0.82f); }
                }
                if (s.Count == 0) continue;
                var mesh = Keep(s.Make("Street"));
                SectorThing.Part(world, "Street", mesh, solid);
                SectorThing.Part(world, "Street wet", mesh, wet);

                s.Clear();
                Road(from, to);
                SectorThing.Part(world, "Road", Keep(s.Make("Road")), road);
            }
        }

        public void Destroy() { foreach (var m in made) Object.Destroy(m); }
        Mesh Keep(Mesh m) { made.Add(m); return m; }

        void Box(float x0, float x1, float y0, float y1, float z0, float z1, Color32 c, float kind = SectorShape.Plain, float seed = 0f) => s.Box(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(Mathf.Abs(x1 - x0), y1 - y0, z1 - z0), c, kind, seed);

        void House(int i, int side)
        {
            float z = i * 6.4f, back = Hash(i, side + 61) < 0.35f ? Hash(i, side + 62) * 0.9f : 0f, x = (side < 0 ? Left : Right) + side * back, long0 = 6.05f, h = 6f + Hash(i, side + 2) * 11f + (Hash(i, side + 3) > 0.8f ? 7f : 0f), seed = Hash(i, side + 5);
            int which = ((i * 3 + side) % 4 + 4) % 4;
            Color own = new[] { SectorLook.Cyan, SectorLook.Pink, SectorLook.Amber, SectorLook.Violet }[which], other = which == 1 ? SectorLook.Cyan : SectorLook.Pink;
            Color wall = Color.Lerp(SectorLook.Tower, new Color(0.18f, 0.08f, 0.24f), Hash(i, side + 8) * 0.8f), dark = SectorLook.Night;
            for (int k = 0; k < 3; k++) // in three pieces, because the street goes up and down
            {
                float a = z + long0 * k / 3f, b = z + long0 * (k + 1) / 3f;
                Vector4 from = new Vector4(a - z, 0f, SectorShape.Windows, seed), to = new Vector4(b - z, h, 0f, 0f);
                if (side < 0) s.Quad(new Vector3(x, 0f, a), new Vector3(x, h, a), new Vector3(x, h, b), new Vector3(x, 0f, b), P(wall), from, to);
                else { from.x = b - z; to.x = a - z; s.Quad(new Vector3(x, 0f, b), new Vector3(x, h, b), new Vector3(x, h, a), new Vector3(x, 0f, a), P(wall), from, to); }
            }
            s.Quad(new Vector3(side < 0 ? x - 9f : x, 0f, z), new Vector3(side < 0 ? x - 9f : x, h, z), new Vector3(side < 0 ? x : x + 9f, h, z), new Vector3(side < 0 ? x : x + 9f, 0f, z), P(Color.Lerp(wall, dark, 0.35f)), new Vector4(side < 0 ? 0f : 0.3f, 0f, SectorShape.Windows, seed + 0.31f), new Vector4(side < 0 ? 9f : 9.3f, h, 0f, 0f));
            // Edges of light, a parapet, and what stands on the roof
            if (Hash(i, side + 11) > 0.45f) Box(x - side * 0.05f, x + side * 0.05f, 3f, h, z - 0.05f, z + 0.05f, P(own, 1f));
            Box(x - side * 0.14f, x + side * 0.3f, h - 0.1f, h + 0.35f, z - 0.1f, z + long0, P(SectorLook.Dark2));
            if (Hash(i, side + 12) > 0.55f) Box(x - side * 0.17f, x - side * 0.13f, h - 0.02f, h + 0.05f, z, z + long0, P(own, 1f));
            if (Hash(i, side + 13) > 0.6f) { float t = h + 1.2f + Hash(i, 3) * 3f; Box(x + side * 1.2f - 0.04f, x + side * 1.2f + 0.04f, h, t, z + 2f, z + 2.08f, P(SectorLook.Edge)); Box(x + side * 1.2f - 0.1f, x + side * 1.2f + 0.1f, t, t + 0.2f, z + 1.94f, z + 2.14f, P(SectorLook.Pink, 1f)); }
            // The shop, with a roof over its window
            float in0 = x - side * 0.03f, a0 = z + 0.65f, b0 = z + 4.95f;
            var shop = new Vector4(0f, 0f, SectorShape.Shop, seed); var top = new Vector4(b0 - a0, 2.24f, 0f, 0f);
            if (side < 0) s.Quad(new Vector3(in0, 0.26f, a0), new Vector3(in0, 2.5f, a0), new Vector3(in0, 2.5f, b0), new Vector3(in0, 0.26f, b0), P(own), shop, top);
            else s.Quad(new Vector3(in0, 0.26f, b0), new Vector3(in0, 2.5f, b0), new Vector3(in0, 2.5f, a0), new Vector3(in0, 0.26f, a0), P(own), shop, top);
            Box(x - side * 0.08f, x, 0f, 0.26f, a0 - 0.1f, b0 + 0.1f, P(SectorLook.Dark2));
            foreach (float e in new[] { a0 - 0.1f, b0 }) Box(x - side * 0.12f, x, 0f, 2.6f, e, e + 0.1f, P(SectorLook.Dark2));
            float roof = 0.55f + Hash(i, side + 14) * 0.45f;
            Box(x - side * roof, x, 2.6f, 2.72f, a0 - 0.2f, b0 + 0.2f, P(SectorLook.Dark));
            Box(x - side * (roof + 0.03f), x - side * (roof - 0.03f), 2.58f, 2.66f, a0 - 0.2f, b0 + 0.2f, P(own, 1f));
            if (Hash(i, side + 15) > 0.5f) for (int k = 0; k < 6; k++) Box(x - side * (roof - 0.12f), x - side * (roof - 0.14f), 2.24f, 2.6f, a0 + 0.1f + k * 0.72f, a0 + 0.68f + k * 0.72f, P(k % 2 == 0 ? Color.Lerp(own, SectorLook.Ink, 0.45f) : SectorLook.Dark)); // cloth in front of the door
            // Boxes that hum, pipes and cables
            for (int k = 0; k < 3; k++)
            {
                if (Hash(i * 5 + k, side + 16) < 0.4f) continue;
                float y = 3.6f + Hash(i * 5 + k, side + 17) * (h - 5f), w = z + 0.5f + Hash(i * 5 + k, side + 18) * 4.4f;
                Box(x - side * 0.42f, x, y, y + 0.62f, w, w + 0.85f, P(SectorLook.Dark), SectorShape.Grille);
                Box(x - side * 0.44f, x - side * 0.42f, y + 0.08f, y + 0.12f, w + 0.6f, w + 0.75f, P(k == 1 ? SectorLook.Pink : SectorLook.Cyan, 1f));
            }
            float pipe = z + 5.35f; Box(x - side * 0.14f, x - side * 0.02f, 0f, h, pipe, pipe + 0.12f, P(SectorLook.Dark2)); Box(x - side * 0.1f, x - side * 0.02f, 0f, h * 0.8f, pipe + 0.2f, pipe + 0.27f, P(SectorLook.Edge));
            Sign(i, side, x, z, own);
            if (((i % 3) + 3) % 3 == 0) Vending(side < 0 ? x + 0.45f : x - 0.45f, z + 5.75f, side, other);
        }

        /// <summary>The sign that sticks out over the pavement. One can read it from both sides.</summary>
        void Sign(int i, int side, float x, float z, Color own)
        {
            string text = signs[((i * 2 + (side > 0 ? 3 : 0)) % 7 + 7) % 7];
            const float size = 1.02f;
            float tall = text.Length * size, y = 3f + Hash(i, side + 9) * 1.4f, near = x - side * 0.16f, far = x - side * 1.36f, x0 = Mathf.Min(near, far), x1 = Mathf.Max(near, far), z0 = z + 0.25f, z1 = z0 + 0.2f, bad = Hash(i, side + 40);
            Box(x0, x1, y, y + tall + 0.3f, z0, z1, P(SectorLook.Ink));
            foreach (float h in new[] { y + tall * 0.2f, y + tall * 0.8f }) Box(x, near, h, h + 0.08f, z0 + 0.06f, z1 - 0.06f, P(SectorLook.Edge));
            var tube = P(bad > 0.8f ? Color.Lerp(own, SectorLook.Edge, 0.6f) : own, bad > 0.8f ? 0.5f : 1f);
            const float w = 0.055f;
            Box(x0 - w, x0 + w, y - w, y + tall + 0.3f + w, z0 - w, z1 + w, tube); Box(x1 - w, x1 + w, y - w, y + tall + 0.3f + w, z0 - w, z1 + w, tube);
            Box(x0, x1, y - w, y + w, z0 - w, z1 + w, tube); Box(x0, x1, y + tall + 0.3f - w, y + tall + 0.3f + w, z0 - w, z1 + w, tube);
            for (int k = 0; k < text.Length; k++) Letter(text[k], (x0 + x1) * 0.5f, y + 0.15f + (text.Length - k - 0.5f) * size, z0 - 0.01f, size, own, bad);
        }

        void Letter(char c, float x, float y, float z, float size, Color own, float bad = 0f)
        {
            int n = letters.IndexOf(c);
            Word(new Rect(n % 8 / 8f, 1f - (n / 8 + 1) / 4f, 1f / 8f, 1f / 4f), x, y, z, size, size, own, bad);
        }
        void Word(Rect from, float x, float y, float z, float wide, float tall, Color own, float bad = 0f) => s.Quad(new Vector3(x - wide * 0.5f, y - tall * 0.5f, z), new Vector3(x - wide * 0.5f, y + tall * 0.5f, z), new Vector3(x + wide * 0.5f, y + tall * 0.5f, z), new Vector3(x + wide * 0.5f, y - tall * 0.5f, z), P(own), new Vector4(from.x, from.y, SectorShape.Letters, bad), new Vector4(from.x + from.width, from.y + from.height, 0f, 0f));

        void Vending(float x, float z, int side, Color own)
        {
            Box(x - 0.42f, x + 0.42f, 0f, 1.95f, z, z + 0.75f, P(SectorLook.Dark2));
            Box(x - 0.36f, x + 0.36f, 0.85f, 1.82f, z - 0.02f, z, P(own, 0.9f));
            for (int k = 0; k < 8; k++) { float a = x - 0.3f + k % 4 * 0.16f, y = 0.92f + k / 4 * 0.44f; Box(a, a + 0.11f, y, y + 0.32f, z - 0.05f, z - 0.02f, P(new[] { SectorLook.White, SectorLook.Amber, SectorLook.Pink, SectorLook.Cyan }[(k * 5 + side + 3) % 4], 0.75f)); }
            Box(x - 0.3f, x + 0.3f, 0.3f, 0.46f, z - 0.03f, z, P(SectorLook.Ink));
        }

        /// <summary>Towers one sees over the houses.</summary>
        void Behind(int i, int side)
        {
            float z = i * 17f, x = side < 0 ? -15f - Hash(i, 71) * 6f : 19f + Hash(i, 72) * 6f, h = 20f + Hash(i, side + 73) * 24f, wide = 9f + Hash(i, side + 74) * 4f, seed = Hash(i, side + 75);
            Color own = Hash(i, side + 76) > 0.5f ? SectorLook.Violet : Hash(i, side + 77) > 0.5f ? SectorLook.Pink : SectorLook.Cyan, wall = Color.Lerp(SectorLook.Night, SectorLook.Tower, 0.6f);
            Box(x - wide * 0.5f, x + wide * 0.5f, 0f, h, z, z + 12f, P(wall), SectorShape.Windows, seed);
            float inner = x - side * wide * 0.5f;
            Box(inner - 0.12f, inner + 0.12f, h * 0.35f, h, z - 0.12f, z + 0.12f, P(own, 1f));
            Box(x - wide * 0.5f, x + wide * 0.5f, h * 0.82f, h * 0.82f + 0.3f, z - 0.15f, z, P(own, 1f));
            if (Hash(i, side + 78) < 0.5f) return;
            string text = signs[((i * 3 + side) % 7 + 7) % 7]; // a sign as tall as a house
            for (int k = 0; k < text.Length; k++) Letter(text[k], inner + side * 1.9f, h * 0.78f - 1.6f - k * 3.2f, z - 0.2f, 3.2f, own, 0f);
        }

        /// <summary>Cables across the street, and on every other one a sign with where this is.</summary>
        void Gate(int i)
        {
            float z = i * 23f;
            const int parts = 14;
            for (int n = 0; n < 3; n++)
                for (int k = 0; k < parts; k++)
                {
                    float U(int q) => (float)q / parts;
                    Vector3 At(float u) => new Vector3(Mathf.Lerp(Left, Right, u), 6.4f + n * 0.4f - (1.1f - n * 0.25f) * 4f * u * (1f - u), z + n * 0.3f);
                    s.Tube(P(SectorLook.Ink), 4, false, (At(U(k)), 0.03f), (At(U(k + 1)), 0.03f));
                    if (n == 1 && k > 0) s.Box(At(U(k)) - new Vector3(0f, 0.14f, 0f), Vector3.one * 0.15f, P(k % 3 == 0 ? SectorLook.Cyan : k % 3 == 1 ? SectorLook.Pink : SectorLook.Amber, 1f));
                }
            if ((i % 2 + 2) % 2 != 0) return;
            const float x = 1.7f, y = 5.05f, wide = 5f, tall = 1.3f, w = 0.06f;
            Box(x - wide * 0.5f, x + wide * 0.5f, y - tall * 0.5f, y + tall * 0.5f, z, z + 0.24f, P(SectorLook.Ink));
            var tube = P(SectorLook.Cyan, 1f);
            for (int e = -1; e < 2; e += 2) { float a = x + e * wide * 0.5f, b = y + e * tall * 0.5f; Box(a - w, a + w, y - tall * 0.5f, y + tall * 0.5f, z - w, z + 0.24f, tube); Box(x - wide * 0.5f - w, x + wide * 0.5f + w, b - w, b + w, z - w, z + 0.24f, tube); Box(a - 0.02f - e * 0.4f, a + 0.02f - e * 0.4f, y + tall * 0.5f, y + tall * 0.5f + 0.55f, z + 0.1f, z + 0.14f, P(SectorLook.Edge)); }
            for (int k = 0; k < 3; k++) Letter("第七区"[k], x + (k - 1) * 1.5f, y, z - 0.01f, 1.15f, k == 1 ? SectorLook.Pink : SectorLook.Cyan);
        }

        void Beam(float z)
        {
            const float a = -2.75f, b = 6.2f;
            foreach (float x in new[] { a, 2.67f, b }) { Box(x - 0.11f, x + 0.11f, 0f, 2.35f, z - 0.02f, z + 0.24f, P(SectorLook.Dark2)); Box(x - 0.03f, x + 0.03f, 0.1f, 1.1f, z - 0.05f, z - 0.02f, P(SectorLook.Pink, 1f)); }
            for (int k = 0; k < 12; k++) // slanted
            {
                float w = (b - a) / 12f, x = a + k * w;
                s.Quad(new Vector3(x, 1.15f, z), new Vector3(x, 2.05f, z), new Vector3(x + w, 2.05f, z), new Vector3(x + w, 1.15f, z), P(SectorLook.Night));
                s.Quad(new Vector3(x, 1.18f, z - 0.01f), new Vector3(x + w * 0.45f, 2.02f, z - 0.01f), new Vector3(x + w * 0.95f, 2.02f, z - 0.01f), new Vector3(x + w * 0.5f, 1.18f, z - 0.01f), P(SectorLook.Pink, 1f));
            }
            Box(a, b, 1.15f, 2.05f, z + 0.01f, z + 0.24f, P(SectorLook.Night));
            foreach (float y in new[] { 1.13f, 2.07f }) Box(a, b, y - 0.025f, y + 0.025f, z - 0.04f, z, P(SectorLook.White, 1f));
        }

        const float PitLeft = -2.65f, PitRight = 6.15f, Deep = 2.4f;
        static void Sides(in Block b, out float z0, out float z1) { z0 = b.At - b.Half * 0.8f; z1 = b.At + b.Half * 0.8f; }

        void Pit(in Block b)
        {
            Sides(b, out float z0, out float z1);
            float mid = (PitLeft + PitRight) * 0.5f;
            var wall = P(SectorLook.Night);
            s.Quad(new Vector3(PitLeft, -Deep, z0), new Vector3(PitLeft, -Deep, z1), new Vector3(PitRight, -Deep, z1), new Vector3(PitRight, -Deep, z0), wall);
            s.Quad(new Vector3(PitLeft, -Deep, z0), new Vector3(PitLeft, 0f, z0), new Vector3(PitLeft, 0f, z1), new Vector3(PitLeft, -Deep, z1), wall);
            s.Quad(new Vector3(PitRight, -Deep, z1), new Vector3(PitRight, 0f, z1), new Vector3(PitRight, 0f, z0), new Vector3(PitRight, -Deep, z0), wall);
            s.Quad(new Vector3(PitLeft, -Deep, z1), new Vector3(PitLeft, 0f, z1), new Vector3(PitRight, 0f, z1), new Vector3(PitRight, -Deep, z1), wall);
            s.Quad(new Vector3(PitRight, -Deep, z0), new Vector3(PitRight, 0f, z0), new Vector3(PitLeft, 0f, z0), new Vector3(PitLeft, -Deep, z0), wall);
            s.Quad(new Vector3(PitLeft, -0.55f, z1 - 0.01f), new Vector3(PitLeft, 0f, z1 - 0.01f), new Vector3(PitRight, 0f, z1 - 0.01f), new Vector3(PitRight, -0.55f, z1 - 0.01f), P(SectorLook.Pink, 0.95f), new Vector4(0f, 0f, SectorShape.Stripes, 0f), new Vector4(9f, 1f, 0f, 0f));
            for (int k = 0; k < 4; k++) Box(PitLeft, PitRight, -0.9f - k * 0.42f, -0.86f - k * 0.42f, z1 - 0.05f, z1 - 0.01f, P(Color.Lerp(SectorLook.Violet, SectorLook.Ink, k * 0.22f), 1f));
            foreach (float z in new[] { z0 - 0.15f, z1 + 0.15f }) s.Box(new Vector3(mid, 0.02f, z), new Vector3(PitRight - PitLeft, 0.05f, 0.26f), P(SectorLook.Pink, 1f));
        }

        void Posts(float x, float z, float size)
        {
            foreach (int e in new[] { -1, 1 })
            {
                float a = x + e * 1.32f * size;
                Box(a - 0.08f, a + 0.08f, 0f, 1.3f * size, z + 0.1f, z + 0.26f, P(SectorLook.Dark2)); Box(a - 0.03f, a + 0.03f, 0.1f, 1.25f * size, z + 0.07f, z + 0.1f, P(SectorLook.Cyan, 1f));
                Box(a - 0.3f, a + 0.3f, 0f, 0.12f, z - 0.05f, z + 0.42f, P(SectorLook.Dark));
            }
        }

        void Arch(float z)
        {
            const float a = -3f, b = 6.5f;
            foreach (float x in new[] { a, b }) { Box(x - 0.2f, x + 0.2f, 0f, 4.75f, z, z + 0.4f, P(SectorLook.Dark2)); Box(x - 0.05f, x + 0.05f, 0.1f, 4.7f, z - 0.04f, z, P(SectorLook.Amber, 1f)); }
            const int n = 16;
            for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) { float w = (b - a) / n; Box(a + i * w, a + (i + 1) * w, 3.3f + j * 0.42f, 3.72f + j * 0.42f, z + 0.04f, z + 0.34f, (i + j) % 2 == 0 ? P(SectorLook.Ink) : P(SectorLook.White, 0.8f)); }
            Box(0.1f, 3.4f, 3.48f, 4.8f, z - 0.03f, z + 0.04f, P(SectorLook.Ink));
            Word(new Rect(0f, 0f, 0.5f, 0.25f), 1.75f, 4.12f, z - 0.05f, 3.6f, 0.9f, SectorLook.Pink);
            for (int e = 0; e < 2; e++) Box(a, b, e == 0 ? 3.25f : 4.98f, e == 0 ? 3.31f : 5.04f, z - 0.02f, z + 0.36f, P(SectorLook.Amber, 1f));
            for (int k = 0; k < 3; k++) Box(-2.4f, 5.9f, 0.005f, 0.02f, z - 0.4f + k * 0.3f, z - 0.25f + k * 0.3f, P(k == 1 ? SectorLook.Pink : SectorLook.White, 0.9f));
        }

        void Road(float from, float to)
        {
            void Strip(float x0, float x1, float a, float b) => s.Quad(new Vector3(x0, 0f, a), new Vector3(x0, 0f, b), new Vector3(x1, 0f, b), new Vector3(x1, 0f, a), P(Color.white), new Vector4(x0, a, 0f, 0f), new Vector4(x1, b, 0f, 0f));
            void Full(float a, float b)
            {
                for (float z = a; z < b - 0.001f; ) { float next = Mathf.Min(b, Mathf.Floor(z / 2f + 1.001f) * 2f); Strip(-40f, -4f, z, next); Strip(-4f, 8f, z, next); Strip(8f, 44f, z, next); z = next; }
            }
            float at = from;
            foreach (var b in course.Blocks)
            {
                if (b.Slide) continue;
                Sides(b, out float z0, out float z1);
                z0 = Mathf.Max(z0, from); z1 = Mathf.Min(z1, to);
                if (z1 <= z0) continue;
                Full(at, z0);
                for (float z = z0; z < z1 - 0.001f; ) { float next = Mathf.Min(z1, z + 2f); Strip(-40f, PitLeft, z, next); Strip(PitRight, 44f, z, next); z = next; }
                at = z1;
            }
            Full(at, to);
        }
    }
}
