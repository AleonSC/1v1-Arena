using System.Collections.Generic;
using UnityEngine;

namespace Train
{
    /// <summary>What a bit looks like: see TrainShapes.</summary>
    public enum Shape { Puff, Chip, Star, Dash }

    /// <summary>
    /// Smoke, dust, splinters and the flash of a shot. Ink can't be see-through, so all of it is solid, and shrinks away instead of
    /// fading. Only sums in here: TrainLook draws them.
    /// </summary>
    public sealed class TrainBits
    {
        const int Most = 360;

        struct Bit
        {
            public Shape Shape; public string Kind;
            public Vector3 At, Way;
            public Quaternion Turn; public Vector3 Spin; // degrees a second
            public float From, To, Age, Life, Drag, Fall, Long; // Long: how much further it goes along z
        }

        readonly List<Bit> bits = new List<Bit>();

        public void Clear() => bits.Clear();

        void Add(in Bit b) { if (bits.Count < Most) bits.Add(b); }

        public void Puff(Vector3 at, string kind, float from, float to, float life, Vector3 way, float drag) =>
            Add(new Bit { Shape = Shape.Puff, Kind = kind, At = at, Way = way, From = from, To = to, Life = life, Drag = drag, Long = 1f, Turn = Random.rotation, Spin = Random.insideUnitSphere * 40f });

        public void Chips(Vector3 at, string kind, int count, float speed, float size, float life, float fall)
        {
            for (int i = 0; i < count; i++)
                Add(new Bit { Shape = Shape.Chip, Kind = kind, At = at, Way = Random.insideUnitSphere * speed + Vector3.up * speed * 0.35f, From = size * Random.Range(0.6f, 1.4f), Life = life * Random.Range(0.7f, 1.2f), Fall = fall, Long = Random.Range(1f, 2.6f), Turn = Random.rotation, Spin = Random.insideUnitSphere * 900f });
        }

        /// <summary>A flash with points, flat and turned to the eye, and a paler one in it. A little behind the spot, so that the gun is in front of it.</summary>
        public void Star(Vector3 at, Vector3 eye, float size, float life)
        {
            var to = (eye - at).normalized;
            var turn = Quaternion.LookRotation(to, Quaternion.AngleAxis(Random.Range(0f, 360f), to) * Vector3.up);
            Add(new Bit { Shape = Shape.Star, Kind = "Fire", At = at - to * 0.16f, From = size, To = size, Life = life, Long = 1f, Turn = turn });
            Add(new Bit { Shape = Shape.Star, Kind = "Flash", At = at - to * 0.11f, From = size * 0.52f, To = size * 0.52f, Life = life, Long = 1f, Turn = turn * Quaternion.Euler(0f, 0f, 17f) });
        }

        /// <summary>The way a bullet went.</summary>
        public void Dash(Vector3 from, Vector3 to, float thick, float life)
        {
            var way = to - from;
            if (way.sqrMagnitude < 0.01f) return;
            Add(new Bit { Shape = Shape.Dash, Kind = "Flash", At = (from + to) * 0.5f, From = thick, To = thick, Life = life, Long = way.magnitude / thick, Turn = Quaternion.LookRotation(way, Vector3.up) });
        }

        /// <summary>Something small that flies along with the wind.</summary>
        public void Mote(Vector3 at, string kind, float thick, Vector3 way, float life) =>
            Add(new Bit { Shape = Shape.Dash, Kind = kind, At = at, Way = way, From = thick, To = thick, Life = life, Long = 16f, Turn = Quaternion.LookRotation(way, Vector3.up) });

        public void Update(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += dt;
                if (b.Age >= b.Life) { bits[i] = bits[bits.Count - 1]; bits.RemoveAt(bits.Count - 1); continue; }
                b.Way = b.Way * Mathf.Exp(-b.Drag * dt) + Vector3.down * (b.Fall * dt);
                b.At += b.Way * dt;
                b.Turn = Quaternion.Euler(b.Spin * dt) * b.Turn;
                bits[i] = b;
            }
        }

        public void Draw(Transform root)
        {
            foreach (var b in bits)
            {
                float t = b.Age / b.Life, size;
                switch (b.Shape)
                {
                    case Shape.Puff: size = Mathf.Lerp(b.From, b.To, 1f - Mathf.Exp(-3.2f * t)) * TrainLine.Smooth((1f - t) / 0.4f); break;
                    case Shape.Star: size = b.From * (0.72f + 0.28f * TrainLine.Smooth(t * 5f)) * TrainLine.Smooth((1f - t) / 0.35f); break;
                    default: size = b.From * TrainLine.Smooth((1f - t) / 0.4f); break;
                }
                if (size < 0.002f) continue;
                TrainLook.Draw(b.Shape, b.Kind, root, b.At, b.Turn, new Vector3(size, size, b.Shape == Shape.Dash ? b.From * b.Long : size * b.Long));
            }
        }
    }

    /// <summary>The few shapes that aren't from Blender, each about as large as 1. Only sums in here.</summary>
    public static class TrainShapes
    {
        public static void Make(Shape shape, out Vector3[] at, out Vector3[] flat, out int[] tris)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            switch (shape)
            {
                case Shape.Puff: // a cloud: one large ball, and smaller ones all round it
                    Ball(p, n, t, Vector3.zero, 0.34f, 2);
                    for (int i = 0; i < 6; i++)
                    {
                        float up = 1f - 2f * (i + 0.5f) / 6f, round = i * 2.39996f, wide = Mathf.Sqrt(1f - up * up);
                        Ball(p, n, t, new Vector3(Mathf.Cos(round) * wide, up, Mathf.Sin(round) * wide) * 0.25f, 0.20f + 0.08f * Mathf.Abs(Mathf.Sin(i * 5.3f)), 2);
                    }
                    break;
                case Shape.Chip:
                    for (int k = 0; k < 6; k++)
                    {
                        float s = k % 2 == 0 ? 1f : -1f;
                        Vector3 way = k < 2 ? new Vector3(s, 0f, 0f) : k < 4 ? new Vector3(0f, s, 0f) : new Vector3(0f, 0f, s), a = k < 2 ? Vector3.up : k < 4 ? Vector3.forward : Vector3.right, b = Vector3.Cross(way, a);
                        int first = p.Count;
                        for (int c = 0; c < 4; c++) { p.Add((way + a * (c < 2 ? -1f : 1f) + b * (c == 0 || c == 3 ? -1f : 1f)) * 0.5f); n.Add(way); }
                        t.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }
                    break;
                case Shape.Star:
                    const int points = 13;
                    p.Add(Vector3.zero); n.Add(Vector3.forward);
                    for (int i = 0; i < points * 2; i++)
                    {
                        float a = Mathf.PI * i / points, far = i % 2 == 0 ? 0.56f + 0.44f * Mathf.Abs(Mathf.Sin(i * 1.7f + 0.6f)) : 0.34f;
                        p.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * far * 0.5f); n.Add(Vector3.forward);
                        t.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % (points * 2) });
                    }
                    break;
                case Shape.Dash: // a rod with a point at both ends
                    const int sides = 6;
                    for (int r = 0; r < 4; r++)
                        for (int i = 0; i < sides; i++)
                        {
                            float a = Mathf.PI * 2f * i / sides, wide = r == 0 || r == 3 ? 0f : r == 1 ? 0.30f : 0.5f;
                            var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                            p.Add(way * wide + Vector3.forward * (r == 0 ? -0.5f : r == 1 ? -0.4f : r == 2 ? 0.48f : 0.5f)); n.Add(way);
                            if (r == 3) continue;
                            int k = r * sides + i, next = r * sides + (i + 1) % sides;
                            t.AddRange(new[] { k, next, k + sides, next, next + sides, k + sides });
                        }
                    break;
            }
            at = p.ToArray(); flat = n.ToArray(); tris = t.ToArray();
        }

        /// <summary>finer: how often every triangle of a twenty-sided one is cut in four.</summary>
        static void Ball(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 middle, float radius, int finer)
        {
            const float g = 1.618034f;
            var at = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            var tris = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < at.Count; i++) at[i] = at[i].normalized;
            for (; finer > 0; finer--)
            {
                var half = new Dictionary<long, int>(); var next = new List<int>();
                int Mid(int a, int b)
                {
                    long key = (long)Mathf.Min(a, b) * 65536 + Mathf.Max(a, b);
                    if (!half.TryGetValue(key, out int m)) { half[key] = m = at.Count; at.Add((at[a] + at[b]).normalized); }
                    return m;
                }
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }
            int first = p.Count;
            foreach (var v in at) { p.Add(middle + v * radius); n.Add(v); }
            foreach (int k in tris) t.Add(first + k);
        }
    }
}
