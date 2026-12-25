using System.Collections.Generic;
using UnityEngine;

namespace Hushed
{
    /// <summary>Shadows under feet, blood, holes, smoke, sparks and splinters: two meshes, made anew every frame.</summary>
    public sealed class HushFx
    {
        /// <summary>A mesh of loose squares.</summary>
        sealed class Squares
        {
            public readonly Mesh Mesh;
            readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>(), kinds = new List<Vector2>();
            readonly List<Color> colours = new List<Color>();
            readonly List<int> corners = new List<int>();
            static readonly Vector2[] four = { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };

            public Squares(string name, Transform parent, string shader) => Mesh = HushLook.Surface(name, parent, shader);

            public void Clear() { points.Clear(); normals.Clear(); uv.Clear(); kinds.Clear(); colours.Clear(); }

            /// <summary>right and up of 0: the shader turns it towards whoever looks.</summary>
            public void Add(Vector3 at, Vector3 right, Vector3 up, Vector3 normal, Vector2 kind, Color colour)
            {
                foreach (var c in four) { points.Add(at + right * c.x + up * c.y); normals.Add(normal); uv.Add(c); kinds.Add(kind); colours.Add(colour); }
            }

            public void Done()
            {
                Mesh.Clear();
                if (points.Count == 0) return;
                for (int b = corners.Count / 6 * 4; b < points.Count; b += 4) { corners.Add(b); corners.Add(b + 1); corners.Add(b + 2); corners.Add(b); corners.Add(b + 2); corners.Add(b + 3); }
                Mesh.SetVertices(points); Mesh.SetNormals(normals); Mesh.SetUVs(0, uv); Mesh.SetUVs(1, kinds); Mesh.SetColors(colours);
                Mesh.SetTriangles(corners, 0, points.Count / 4 * 6, 0, false);
                Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            }
        }

        const float Smoke = 0f, Spark = 1f, Drop_ = 2f, Shard = 3f, Glow = 5f;

        struct Bit { public Vector3 At, Way; public Color Colour; public float Kind, Size, Grow, Life, Left, Heavy, Drag, Stretch; }
        struct Mark { public Vector3 At, Right, Up; public float Kind, Own, Size, Full, Alpha; }

        readonly Squares marks, bits;
        readonly List<Bit> flying = new List<Bit>();
        readonly Mark[] left = new Mark[220];
        int count;
        readonly List<Mark> shadows = new List<Mark>();
        Vector4 flash;
        float fade;

        public HushFx(Transform root)
        {
            marks = new Squares("Marks", root, "HushMark");
            bits = new Squares("Bits", root, "HushSpark");
        }

        public void Drop() { Object.Destroy(marks.Mesh); Object.Destroy(bits.Mesh); }

        /// <summary>Somewhere else altogether: nothing of this came along.</summary>
        public void Clear() { flying.Clear(); count = 0; flash = Vector4.zero; }

        static Vector3 Any => Random.insideUnitSphere;

        // ---------------------------------------------------------------- one thing each

        /// <summary>For this frame only.</summary>
        public void Shadow(Vector3 feet, float size, float alpha) => shadows.Add(new Mark { At = feet + Vector3.up * 0.012f, Right = Vector3.right * size, Up = Vector3.forward * size, Alpha = alpha });

        void Leave(Vector3 at, Vector3 normal, float kind, float size)
        {
            var right = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.forward).normalized;
            left[count++ % left.Length] = new Mark { At = at + normal * (0.014f + count % 7 * 0.0006f), Right = right, Up = Vector3.Cross(normal, right), Kind = kind, Own = Random.value, Size = 0.4f, Full = size, Alpha = 1f };
        }

        public void Blood(Vector3 floor, float size) => Leave(floor, Vector3.up, 1f, size);
        public void Hole(Vector3 at, Vector3 normal) => Leave(at, normal, 2f, 0.075f);

        public void Flash(Vector3 at, float much) { if (much > flash.w) flash = new Vector4(at.x, at.y, at.z, much); }
        /// <summary>What lights up everything near for a moment: for HushLook.Shine.</summary>
        public Vector4 Light => flash;

        void Add(float kind, Vector3 at, Vector3 way, Color colour, float size, float life, float grow = 0f, float heavy = 0f, float drag = 0f, float stretch = 0f)
            => flying.Add(new Bit { Kind = kind, At = at, Way = way, Colour = colour, Size = size, Life = life, Left = life, Grow = grow, Heavy = heavy, Drag = drag, Stretch = stretch });

        /// <summary>A silenced shot: a cough of smoke and hardly a spark.</summary>
        public void Shot(Vector3 at, Vector3 way)
        {
            Flash(at, 0.28f);
            Add(Glow, at + way * 0.03f, Vector3.zero, new Color(1f, 0.75f, 0.4f, 0.8f), 0.07f, 0.05f);
            for (int i = 0; i < 7; i++) Add(Smoke, at, way * Random.Range(0.4f, 2.2f) + Any * 0.25f, new Color(0.75f, 0.75f, 0.78f, 0.22f), Random.Range(0.025f, 0.05f), Random.Range(0.5f, 1.1f), 0.14f, -0.25f, 3.4f);
        }

        /// <summary>Its bullet, as a streak that is gone at once.</summary>
        public void Streak(Vector3 from, Vector3 to)
        {
            var way = to - from; float far = way.magnitude;
            if (far < 0.8f) return;
            way /= far;
            for (float d = 0.5f; d < far; d += 1.1f) Add(Glow, from + way * d, way * 6f, new Color(1f, 0.92f, 0.75f, 0.10f), 0.012f, 0.09f, 0f, 0f, 0f, 1f);
        }

        public void Chips(Vector3 at, Vector3 normal, int n)
        {
            for (int i = 0; i < n; i++) Add(Shard, at, (normal + Any * 0.8f) * Random.Range(0.8f, 3f), new Color(0.62f, 0.6f, 0.55f, 1f), Random.Range(0.006f, 0.014f), Random.Range(0.4f, 0.9f), 0f, 9f, 0.5f);
            for (int i = 0; i < 3; i++) Add(Smoke, at, normal * 0.5f + Any * 0.3f, new Color(0.7f, 0.68f, 0.64f, 0.3f), 0.04f, 0.8f, 0.16f, 0f, 2f);
        }

        public void Sparks(Vector3 at, Vector3 way, int n, float fast = 4f)
        {
            for (int i = 0; i < n; i++) Add(Spark, at, (way + Any).normalized * (fast * Random.Range(0.3f, 1f)), new Color(1f, 0.7f, 0.32f, 1f), Random.Range(0.004f, 0.009f), Random.Range(0.15f, 0.45f), 0f, 9f, 0.8f, 0.8f);
        }

        public void Glass(Vector3 at, Vector3 way, int n)
        {
            for (int i = 0; i < n; i++) Add(Shard, at + Any * 0.12f, (way + Any) * Random.Range(0.6f, 2.4f), new Color(0.75f, 0.82f, 0.85f, 0.9f), Random.Range(0.008f, 0.024f), Random.Range(0.7f, 1.3f), 0f, 9.5f, 0.2f);
        }

        public void Bleed(Vector3 at, Vector3 way, int n, float fast)
        {
            for (int i = 0; i < n; i++) Add(Drop_, at, (way + Any * 0.7f) * (fast * Random.Range(0.2f, 1f)), new Color(0.45f, 0.02f, 0.03f, 0.95f), Random.Range(0.006f, 0.016f), Random.Range(0.35f, 0.8f), 0f, 9f, 0.6f, 0.5f);
            for (int i = 0; i < n / 5; i++) Add(Smoke, at, way * 0.5f + Any * 0.4f, new Color(0.4f, 0.03f, 0.03f, 0.35f), 0.03f, 0.4f, 0.12f, 0f, 3f);
        }

        /// <summary>The path of a blade.</summary>
        public void Trail(Vector3 from, Vector3 to)
        {
            var way = to - from; float far = way.magnitude;
            if (far < 0.01f || far > 1f) return;
            Add(Glow, (from + to) * 0.5f, way * 4f, new Color(0.7f, 0.8f, 0.95f, 0.35f), 0.02f, 0.11f, 0f, 0f, 6f, far * 0.5f);
        }

        /// <summary>Dust and scraps that a train drives along the platform.</summary>
        public void Draught(Vector3 at, Vector3 way)
        {
            Add(Smoke, at, way * Random.Range(0.3f, 0.6f) + Any * 0.6f, new Color(0.62f, 0.58f, 0.5f, 0.10f), Random.Range(0.10f, 0.22f), Random.Range(0.8f, 1.6f), 0.25f, -0.1f, 0.8f);
        }

        // ---------------------------------------------------------------- every frame

        public void Update(float dt)
        {
            flash.w = flash.w > 0.01f ? flash.w * Mathf.Exp(-22f * dt) : 0f;
            marks.Clear();
            foreach (var m in shadows) marks.Add(m.At, m.Right, m.Up, Vector3.up, Vector2.zero, new Color(0f, 0f, 0f, m.Alpha));
            shadows.Clear();
            for (int i = 0; i < Mathf.Min(count, left.Length); i++)
            {
                ref var m = ref left[i];
                m.Size = Mathf.Lerp(m.Size, 1f, 1f - Mathf.Exp((m.Kind < 1.5f ? -2.5f : -60f) * dt)); // blood spreads
                float r = m.Full * m.Size;
                marks.Add(m.At, m.Right * r, m.Up * r, Vector3.up, new Vector2(m.Kind, m.Own), new Color(1f, 1f, 1f, m.Alpha));
            }
            marks.Done();

            bits.Clear();
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var b = flying[i];
                b.Left -= dt;
                if (b.Left <= 0f) { flying[i] = flying[flying.Count - 1]; flying.RemoveAt(flying.Count - 1); continue; }
                b.Way.y -= b.Heavy * dt;
                b.Way *= Mathf.Exp(-b.Drag * dt);
                b.At += b.Way * dt;
                b.Size += b.Grow * dt;
                if (b.At.y < 0.01f && b.Heavy > 1f)
                {
                    if (b.Kind == Drop_ && b.Size > 0.011f) { Blood(new Vector3(b.At.x, 0f, b.At.z), b.Size * 4f); b.Left = 0f; }
                    b.At.y = 0.01f; b.Way = new Vector3(b.Way.x * 0.5f, -b.Way.y * 0.3f, b.Way.z * 0.5f);
                }
                flying[i] = b;
                float k = b.Left / b.Life;
                var c = b.Colour; c.a *= b.Kind == Smoke ? Mathf.Min(1f, (1f - k) * 8f) * k : Mathf.Min(1f, k * 3f);
                bits.Add(b.At, Vector3.zero, Vector3.zero, b.Stretch > 0f ? b.Way * b.Stretch : Vector3.zero, new Vector2(b.Size, b.Kind), c);
            }
            bits.Done();
        }
    }
}
