using System.Collections.Generic;
using UnityEngine;

namespace Fold
{
    using Sim; // in here, or the Block and Skin of another game would come first

    /// <summary>The town of Sim/City.cs to look at: its houses, what stands on their roofs, the streets and the harbour.</summary>
    public sealed class FoldCity
    {
        /// <summary>A model from Resources/Updraft (see Art/Updraft), read once and copied into bigger meshes.</summary>
        sealed class Prop { public Vector3[] At, Normal; public Color[] Color; public int[] Index; }

        static readonly Dictionary<string, Prop> props = new Dictionary<string, Prop>();
        readonly List<Object> made = new List<Object>();
        readonly Transform root;
        readonly City city;
        readonly System.Random dice;
        readonly Transform[] boats = new Transform[7];
        readonly Vector4[] ways = new Vector4[7]; // where from (x, z), how fast, how big
        readonly Mesh birds = new Mesh { name = "Birds" };
        readonly Sheet flock = new Sheet();

        public FoldCity(Transform parent, City city)
        {
            this.city = city;
            dice = new System.Random(city.Blocks.Count * 7919 + city.Marks[0] * 31 + city.Marks[2]);
            root = new GameObject("Town").transform;
            root.SetParent(parent, false);
            made.Add(FoldLook.Shadows(city));
            Put("Houses", Houses(), "City");
            Put("Roofs", Roofs(), "Solid");
            Put("Ground", Ground(), "Ground");
            Put("Sky", Ball(), "Sky");
            Harbour();
            birds.MarkDynamic();
            made.Add(birds);
            FoldLook.Put("Birds", root, birds, FoldLook.Get("Solid"));
        }

        public void Destroy() { foreach (var o in made) if (o != null) Object.Destroy(o); }

        Renderer Put(string name, Mesh mesh, string material) { made.Add(mesh); return FoldLook.Put(name, root, mesh, FoldLook.Get(material)); }
        float Roll(float from, float to) => from + (to - from) * (float)dice.NextDouble();

        // ---------------------------------------------------------------- models

        static Prop Get(string name)
        {
            if (props.TryGetValue(name, out var p)) return p;
            var go = Resources.Load<GameObject>("Updraft/" + name);
            if (go == null) { Debug.LogError("Missing model: Resources/Updraft/" + name); return props[name] = null; }
            var f = go.GetComponentInChildren<MeshFilter>(true);
            // The file's own turn (Blender's z is up) stays on the node.
            var m = go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
            p = new Prop { At = f.sharedMesh.vertices, Normal = f.sharedMesh.normals, Color = f.sharedMesh.colors, Index = f.sharedMesh.triangles };
            for (int i = 0; i < p.At.Length; i++) { p.At[i] = m.MultiplyPoint3x4(p.At[i]); p.Normal[i] = m.MultiplyVector(p.Normal[i]).normalized; }
            return props[name] = p;
        }

        /// <summary>A copy of a model in this sheet. turn: in degrees about the upright.</summary>
        public static void Add(Sheet to, string name, Vector3 at, float turn, float size = 1f, float dark = 1f)
        {
            var p = Get(name);
            if (p == null) return;
            int n = to.At.Count;
            float s = Mathf.Sin(turn * Mathf.Deg2Rad), c = Mathf.Cos(turn * Mathf.Deg2Rad);
            for (int i = 0; i < p.At.Length; i++)
            {
                Vector3 v = p.At[i], m = p.Normal[i];
                var k = p.Color[i];
                to.At.Add(new Vector3(at.x + (v.x * c + v.z * s) * size, at.y + v.y * size, at.z + (v.z * c - v.x * s) * size));
                to.Normal.Add(new Vector3(m.x * c + m.z * s, m.y, m.z * c - m.x * s));
                to.Color.Add(new Color(k.r * dark, k.g * dark, k.b * dark, k.a));
            }
            foreach (int i in p.Index) to.Index.Add(n + i);
        }

        // ---------------------------------------------------------------- houses

        static readonly Color[][] paints =
        {
            new[] { new Color(0.16f, 0.19f, 0.23f), new Color(0.30f, 0.27f, 0.24f), new Color(0.42f, 0.45f, 0.48f), new Color(0.12f, 0.13f, 0.16f) },
            new[] { new Color(0.78f, 0.70f, 0.58f), new Color(0.70f, 0.64f, 0.57f), new Color(0.83f, 0.78f, 0.69f), new Color(0.62f, 0.52f, 0.43f) },
            new[] { new Color(0.52f, 0.27f, 0.19f), new Color(0.44f, 0.24f, 0.19f), new Color(0.60f, 0.38f, 0.27f), new Color(0.37f, 0.25f, 0.22f) },
            new[] { new Color(0.56f, 0.55f, 0.54f), new Color(0.66f, 0.63f, 0.58f), new Color(0.47f, 0.48f, 0.51f), new Color(0.72f, 0.66f, 0.60f) },
        };

        static Color Of(in Block b) => paints[(int)b.Skin][Mathf.Min(3, (int)(b.Look * 4f))];

        Mesh Houses()
        {
            var s = new Sheet();
            for (int i = 0; i < city.Blocks.Count; i++) House(s, city.Blocks[i]);
            // More of them out where no plane comes, so that the town has no end to it.
            for (int col = City.Columns + 1; col < City.Columns + 9; col++)
                for (int row = -4; row < City.Rows; row++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = City.Avenue * 0.5f + col * City.Pitch, z = City.FirstRow + row * City.Pitch, far = (col - City.Columns) / 8f;
                        int n = dice.Next(1, 3);
                        for (int k = 0; k < n; k++)
                        {
                            float wide = City.Lot / n, from = x + k * wide, high = Mathf.Lerp(12f, 30f, (float)dice.NextDouble()) + (far > 0.3f ? 70f * Mathf.Pow((float)dice.NextDouble(), 3f) : 0f);
                            var min = new Vector3((side > 0 ? from : -from - wide) + 1.5f, 0f, z + Roll(0f, 3f));
                            House(s, new Block { Min = min, Max = new Vector3(min.x + wide - 3f, high, min.z + City.Lot - Roll(3f, 14f)), Skin = high > 55f ? Skin.Glass : (Skin)dice.Next(1, 4), Look = (float)dice.NextDouble() });
                        }
                    }
            return s.Mesh("Houses");
        }

        static void House(Sheet s, Block b)
        {
            var paint = Of(b);
            float floor = b.Skin == Skin.Glass ? 3.6f : 3.3f, unit = b.Skin == Skin.Glass ? 1.7f : b.Skin == Skin.Concrete ? 4.2f : 2.6f;
            void Wall(Vector3 from, Vector3 to, Vector3 normal)
            {
                float wide = (to - from).magnitude, high = b.Max.y - b.Min.y;
                float w = wide / Mathf.Max(1f, Mathf.Round(wide / unit)), h = high / Mathf.Max(1f, Mathf.Round(high / floor));
                Vector3 up = new Vector3(0f, high, 0f);
                s.Quad(from, from + up, to + up, to, normal, new Color(paint.r, paint.g, paint.b, 0f));
                s.Uv.Add(new Vector4(0f, 0f, wide, high)); s.Uv.Add(new Vector4(0f, high, wide, high)); s.Uv.Add(new Vector4(wide, high, wide, high)); s.Uv.Add(new Vector4(wide, 0f, wide, high));
                for (int i = 0; i < 4; i++) s.Uv1.Add(new Vector4((int)b.Skin, b.Look, w, h));
            }
            Vector3 a = b.Min, c = b.Max;
            Wall(new Vector3(a.x, a.y, a.z), new Vector3(c.x, a.y, a.z), Vector3.back);
            Wall(new Vector3(c.x, a.y, c.z), new Vector3(a.x, a.y, c.z), Vector3.forward);
            Wall(new Vector3(a.x, a.y, c.z), new Vector3(a.x, a.y, a.z), Vector3.left);
            Wall(new Vector3(c.x, a.y, a.z), new Vector3(c.x, a.y, c.z), Vector3.right);

            void Flat(float x0, float z0, float x1, float z1, float y, Color color)
            {
                s.Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up, color);
                Vector2 mid = new Vector2((a.x + c.x) * 0.5f, (a.z + c.z) * 0.5f), size = new Vector2(c.x - a.x, c.z - a.z);
                for (int i = 4; i > 0; i--) { var p = s.At[s.At.Count - i]; s.Uv.Add(new Vector4(p.x - mid.x, p.z - mid.y, size.x, size.y)); s.Uv1.Add(new Vector4(0f, b.Look, 1f, 1f)); }
            }
            Color tar = b.Hot ? new Color(0.17f, 0.15f, 0.15f, 0.5f) : Color.Lerp(new Color(0.36f, 0.34f, 0.33f), new Color(0.56f, 0.50f, 0.44f), Mathf.Repeat(b.Look * 7.3f, 1f));
            tar.a = b.Mark > 0 ? 1f : 0.5f;
            Flat(a.x, a.z, c.x, c.z, c.y, tar);

            // The edge around the roof: outside it goes on from the wall, inside it stands on the roof.
            const float thick = 0.4f;
            float high_ = c.y + Rules.Edge;
            var edge = new Color(paint.r * 1.05f, paint.g * 1.05f, paint.b * 1.05f, 0.5f);
            void Rim(Vector3 from, Vector3 to, Vector3 out_)
            {
                Vector3 up = new Vector3(0f, Rules.Edge, 0f), in_ = -out_ * thick, along = (to - from).normalized * thick;
                void Side(Vector3 p, Vector3 q, Vector3 r, Vector3 t, Vector3 n)
                {
                    s.Quad(p, q, r, t, n, edge);
                    for (int i = 0; i < 4; i++) { s.Uv.Add(new Vector4(0f, 0f, 90f, 90f)); s.Uv1.Add(new Vector4(0f, b.Look, 1f, 1f)); }
                }
                Side(from, from + up, to + up, to, out_);
                Side(to + in_ - along, to + in_ - along + up, from + in_ + along + up, from + in_ + along, -out_);
                Side(from + up, from + in_ + along + up, to + in_ - along + up, to + up, Vector3.up);
            }
            Rim(new Vector3(a.x, c.y, a.z), new Vector3(c.x, c.y, a.z), Vector3.back);
            Rim(new Vector3(c.x, c.y, c.z), new Vector3(a.x, c.y, c.z), Vector3.forward);
            Rim(new Vector3(a.x, c.y, c.z), new Vector3(a.x, c.y, a.z), Vector3.left);
            Rim(new Vector3(c.x, c.y, a.z), new Vector3(c.x, c.y, c.z), Vector3.right);
        }

        // ---------------------------------------------------------------- on the roofs

        Mesh Roofs()
        {
            var s = new Sheet();
            for (int i = 1; i < city.Blocks.Count; i++)
            {
                var b = city.Blocks[i];
                if (city.Stepped(i)) continue;
                Vector2 half = b.Size * 0.5f, mid = b.Middle;
                // Near the edge, so that a plane has most of the roof to itself.
                Vector3 Spot(float in_)
                {
                    float u = Roll(-1f, 1f), v = Roll(-1f, 1f);
                    if (dice.Next(2) == 0) u = Mathf.Sign(u); else v = Mathf.Sign(v);
                    return new Vector3(mid.x + u * Mathf.Max(0f, half.x - in_), b.Top, mid.y + v * Mathf.Max(0f, half.y - in_));
                }
                if (b.Mark > 0)
                {
                    // Four lamps at the corners of a marked roof, and nothing in the way.
                    for (int k = 0; k < 4; k++)
                    {
                        var at = new Vector3(mid.x + (half.x - 0.9f) * ((k & 1) == 0 ? -1f : 1f), b.Top, mid.y + (half.y - 0.9f) * (k < 2 ? -1f : 1f));
                        s.Bar(at, at + Vector3.up * 2.4f, 0.09f, 0.07f, 6, new Color(0.25f, 0.25f, 0.27f, 0.2f));
                        s.Box(at + new Vector3(-0.22f, 2.4f, -0.22f), at + new Vector3(0.22f, 2.8f, 0.22f), new Color(1f, 0.72f, 0.36f, 1f));
                    }
                    continue;
                }
                float area = b.Size.x * b.Size.y;
                if (b.Hot)
                {
                    for (int k = 0; k < 5; k++) Add(s, "Solar", Spot(3f), 180f + Roll(-8f, 8f));
                    Add(s, "Vent", Spot(2.2f), 90f * dice.Next(4));
                    continue;
                }
                bool old = b.Skin == Skin.Brick || b.Skin == Skin.Stone;
                if (old && b.Top < 60f && dice.NextDouble() < 0.34) Garden(s, b);
                else
                {
                    if (old && dice.NextDouble() < 0.55) Add(s, dice.NextDouble() < 0.6 ? "Tank" : "Tower", Spot(3.4f), Roll(0f, 360f), Roll(0.85f, 1.1f));
                    if (old && dice.NextDouble() < 0.5) Add(s, "Stack", Spot(1.8f), 90f * dice.Next(2));
                    if (!old && dice.NextDouble() < 0.35) Add(s, "Dish", Spot(3f), Roll(0f, 360f));
                    int n = Mathf.Min(4, 1 + (int)(area / 500f));
                    for (int k = 0; k < n; k++) Add(s, dice.Next(3) == 0 ? "Vent" : "Cooler", Spot(2.6f), 90f * dice.Next(4));
                }
                if (b.Top > 74f && dice.NextDouble() < 0.7)
                {
                    // A mast, with a red lamp for real aeroplanes.
                    var at = new Vector3(mid.x + half.x * Roll(-0.4f, 0.4f), b.Top, mid.y + half.y * Roll(-0.4f, 0.4f));
                    float high = Roll(9f, 18f);
                    s.Bar(at, at + Vector3.up * high, 0.28f, 0.08f, 6, new Color(0.62f, 0.30f, 0.26f, 0.1f));
                    s.Box(at + new Vector3(-0.3f, high, -0.3f), at + new Vector3(0.3f, high + 0.6f, 0.3f), new Color(1f, 0.16f, 0.10f, 1f));
                }
            }
            // Trees along the avenue.
            for (float z = City.FirstRow + 5f; z < City.Shore - 12f; z += 13f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float into = Mathf.Repeat(z - City.FirstRow, City.Pitch);
                    if (into < City.Lot - 2f) Add(s, "Tree", new Vector3(side * 9.6f, 0f, z), Roll(0f, 360f), Roll(1.1f, 1.45f), Roll(0.75f, 1f));
                }
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 3; k++) Add(s, "Crane", new Vector3(side * (95f + 78f * k), 0f, City.Shore - 3f), side * 12f + Roll(-10f, 10f), Roll(0.9f, 1.15f));
            // The quay goes down into the water.
            s.Quad(new Vector3(3000f, -3f, City.Shore), new Vector3(3000f, 0f, City.Shore), new Vector3(-3000f, 0f, City.Shore), new Vector3(-3000f, -3f, City.Shore), Vector3.forward, new Color(0.32f, 0.29f, 0.27f, 0f));
            return s.Mesh("Roofs");
        }

        /// <summary>Somebody grows things up here.</summary>
        void Garden(Sheet s, Block b)
        {
            Vector2 mid = b.Middle, half = b.Size * 0.5f;
            var lawn = new Color(0.30f, 0.42f, 0.17f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = mid.x + side * (half.x - 2.6f);
                s.Box(new Vector3(x - 1.6f, b.Top, mid.y - half.y + 1.4f), new Vector3(x + 1.6f, b.Top + 0.5f, mid.y + half.y - 1.4f), new Color(0.42f, 0.30f, 0.20f, 0f));
                s.Box(new Vector3(x - 1.4f, b.Top + 0.45f, mid.y - half.y + 1.6f), new Vector3(x + 1.4f, b.Top + 0.6f, mid.y + half.y - 1.6f), lawn);
                for (float z = mid.y - half.y + 3f; z < mid.y + half.y - 2.5f; z += Roll(2.4f, 4.5f)) Add(s, dice.Next(4) == 0 ? "Palm" : dice.Next(3) == 0 ? "Tree" : "Bush", new Vector3(x + Roll(-0.4f, 0.4f), b.Top + 0.55f, z), Roll(0f, 360f), Roll(0.7f, 1f));
            }
            if (half.x > 9f && half.y > 9f && dice.Next(2) == 0) Add(s, "Glasshouse", new Vector3(mid.x, b.Top, mid.y + half.y - 5f), 90f);
        }

        // ---------------------------------------------------------------- streets, sky, water

        static Mesh Ground()
        {
            var s = new Sheet();
            const float far = 3600f;
            s.Quad(new Vector3(-far, 0f, -far), new Vector3(-far, 0f, City.Shore), new Vector3(far, 0f, City.Shore), new Vector3(far, 0f, -far), Vector3.up, Color.white);
            s.Quad(new Vector3(-far, -Rules.Water, City.Shore), new Vector3(-far, -Rules.Water, far), new Vector3(far, -Rules.Water, far), new Vector3(far, -Rules.Water, City.Shore), Vector3.up, Color.white);
            return s.Mesh("Ground");
        }

        /// <summary>The sky's shader puts it around whichever camera looks.</summary>
        static Mesh Ball()
        {
            var s = new Sheet();
            const int around = 24, up = 12;
            for (int j = 0; j <= up; j++)
                for (int i = 0; i <= around; i++)
                {
                    float a = i * Mathf.PI * 2f / around, b = (j / (float)up - 0.5f) * Mathf.PI;
                    s.At.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b))); s.Color.Add(Color.white);
                    if (i == around || j == up) continue;
                    int n = j * (around + 1) + i;
                    s.Index.Add(n); s.Index.Add(n + 1); s.Index.Add(n + around + 1); s.Index.Add(n + 1); s.Index.Add(n + around + 2); s.Index.Add(n + around + 1);
                }
            var m = s.Mesh("Sky");
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            return m;
        }

        void Harbour()
        {
            var s = new Sheet();
            Vector3 rock = new Vector3(-190f, -Rules.Water, 690f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f, r = 6f + 7f * (i % 3);
                var at = rock + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                s.Bar(at + Vector3.down * 2f, at + Vector3.up * Roll(2f, 4.5f), Roll(9f, 13f), Roll(4f, 7f), 7, new Color(0.25f, 0.22f, 0.21f, 0f));
            }
            s.Bar(rock, rock + Vector3.up * 4.6f, 13f, 10f, 10, new Color(0.33f, 0.30f, 0.27f, 0f));
            Add(s, "Lighthouse", rock + Vector3.up * 4.4f, 20f);
            Put("Lighthouse", s.Mesh("Lighthouse"), "Solid");

            s.Clear();
            Add(s, "Boat", Vector3.zero, 0f, 2.6f);
            var mast = new Color(0.55f, 0.42f, 0.28f, 0.1f);
            s.Bar(new Vector3(0f, 0.6f, 0.6f), new Vector3(0f, 11f, 0.6f), 0.12f, 0.07f, 6, mast);
            s.Bar(new Vector3(0f, 1.9f, 0.6f), new Vector3(0f, 1.8f, -4.2f), 0.08f, 0.06f, 6, mast);
            // Two sails, full of wind.
            void Sail(Vector3 a, Vector3 b, Vector3 top)
            {
                var cloth = new Color(0.95f, 0.88f, 0.76f, 0f);
                Vector3 mid = (a + b + top) / 3f + Vector3.right * 0.7f, n = Vector3.right;
                int k = s.At.Count;
                foreach (var p in new[] { a, b, top, mid }) { s.At.Add(p); s.Normal.Add((n + (p - mid) * 0.12f).normalized); s.Color.Add(cloth); }
                for (int i = 0; i < 3; i++) { s.Index.Add(k + i); s.Index.Add(k + (i + 1) % 3); s.Index.Add(k + 3); }
            }
            Sail(new Vector3(0f, 2.1f, 0.4f), new Vector3(0f, 2f, -4f), new Vector3(0f, 10.6f, 0.4f));
            Sail(new Vector3(0f, 1.8f, 4f), new Vector3(0f, 1.8f, 0.9f), new Vector3(0f, 9f, 0.8f));
            var boat = s.Mesh("Boat");
            made.Add(boat);
            for (int i = 0; i < boats.Length; i++)
            {
                boats[i] = FoldLook.Put("Boat", root, boat, FoldLook.Get("Solid")).transform;
                ways[i] = new Vector4(Roll(-420f, 420f), 520f + 62f * i + Roll(-15f, 15f), Roll(1.6f, 3.2f) * (i % 2 == 0 ? 1f : -1f), Roll(0.9f, 1.7f));
            }
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>Boats sail, and birds circle where warm air goes up: whoever watches them knows where to throw.</summary>
        public void Update(float time)
        {
            for (int i = 0; i < boats.Length; i++)
            {
                var w = ways[i];
                float x = Mathf.Repeat(w.x + w.z * time + 600f, 1200f) - 600f;
                boats[i].localPosition = new Vector3(x, -Rules.Water + 0.15f * Mathf.Sin(time * 0.9f + i), w.y);
                boats[i].localRotation = Quaternion.Euler(1.5f * Mathf.Sin(time * 0.7f + i * 2f), w.z > 0f ? 90f : -90f, 6f + 2f * Mathf.Sin(time * 0.8f + i));
                boats[i].localScale = Vector3.one * w.w;
            }
            flock.Clear();
            int n = 0;
            foreach (var b in city.Blocks)
            {
                if (!b.Hot) continue;
                for (int k = 0; k < 6; k++, n++)
                {
                    float way = n % 2 == 0 ? 1f : -1f, r = 6f + 2.2f * (k % 4), a = way * time * (5.2f / r) + n * 2.4f, y = b.Top + 13f + 4.5f * k + 2f * Mathf.Sin(time * 0.3f + n);
                    var at = new Vector3(b.Middle.x + Mathf.Cos(a) * r, y, b.Middle.y + Mathf.Sin(a) * r);
                    Vector3 ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * way, in_ = new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a));
                    // They mostly glide, and beat their wings now and then.
                    float beat = Mathf.Max(0f, Mathf.Sin(time * 0.7f + n * 1.7f) - 0.6f) * 2f, lift = 0.10f + beat * 0.6f * Mathf.Sin(time * 13f + n);
                    Bird(at, ahead, (in_ + Vector3.up * -0.5f).normalized, lift);
                }
            }
            flock.Into(birds, false);
            birds.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }

        void Bird(Vector3 at, Vector3 ahead, Vector3 side, float lift)
        {
            var up = Vector3.Cross(ahead, side);
            if (up.y < 0f) up = -up;
            Color white = new Color(0.92f, 0.90f, 0.88f, 0f), tip = new Color(0.25f, 0.25f, 0.28f, 0f);
            void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cc)
            {
                int n = flock.At.Count;
                flock.At.Add(a); flock.At.Add(b); flock.At.Add(c);
                for (int i = 0; i < 3; i++) flock.Normal.Add(up);
                flock.Color.Add(ca); flock.Color.Add(ca); flock.Color.Add(cc);
                flock.Index.Add(n); flock.Index.Add(n + 1); flock.Index.Add(n + 2);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 elbow = at + side * (k * 0.55f) + up * (0.16f + lift * 0.5f) + ahead * 0.10f, end = at + side * (k * 1.25f) + up * lift - ahead * 0.22f;
                Tri(at + ahead * 0.16f, at - ahead * 0.20f, elbow, white, white);
                Tri(at - ahead * 0.20f, elbow - ahead * 0.28f, elbow, white, white);
                Tri(elbow, elbow - ahead * 0.28f, end, white, tip);
            }
            Tri(at + ahead * 0.42f, at - ahead * 0.5f + side * 0.10f, at - ahead * 0.5f - side * 0.10f, white, white);
        }
    }
}
