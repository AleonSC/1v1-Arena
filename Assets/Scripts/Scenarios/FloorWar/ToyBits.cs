using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>Everything that flies about and is gone again: smoke, fire, sparks, tracers, bits of plastic, blocks that tumble.</summary>
    public sealed class ToyBits
    {
        struct Bit
        {
            public Shape Shape;
            public Vector3 At, Way;
            public float Size, Grow, Left, Life, Fall, Drag, Seed;
            public Color Color;
            public bool Shines;
        }

        struct Line { public Vector3 From, To; public float Left, Life, Wide; public Color Color; }
        struct Burn { public Vector2 At; public float Size, Left, Seed; }

        sealed class Lump
        {
            public ToyModel Model;
            public Vector3 Way;
            public Vector3 Spin;
            public float Left, Rest, Size;
        }

        const int MostBits = 700, MostLumps = 70, MostBurns = 26;
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Line> lines = new List<Line>();
        readonly List<Burn> burns = new List<Burn>();
        readonly List<Lump> chips = new List<Lump>(), blocks = new List<Lump>(), clods = new List<Lump>();
        readonly Transform root;
        int nextChip, nextBlock, nextClod;

        // The newest explosions light up what's around them.
        readonly Vector4[] flashes = new Vector4[4], flashColors = new Vector4[4], sent = new Vector4[4];
        readonly float[] flashLeft = new float[4];
        int nextFlash;
        static readonly int flash = Shader.PropertyToID("_ToyFlash"), flashColor = Shader.PropertyToID("_ToyFlashColor");

        public ToyBits(Transform root)
        {
            this.root = new GameObject("Bits").transform;
            this.root.SetParent(root, false);
        }

        static float R(float a, float b) => Random.Range(a, b);

        void Add(Bit b)
        {
            if (bits.Count >= MostBits) bits.RemoveAt(0);
            b.Life = b.Left;
            b.Seed = R(0f, 50f);
            bits.Add(b);
        }

        public void Smoke(Vector3 at, float size, float grow, float life, Color c, Vector3 way, float drag = 1.5f) =>
            Add(new Bit { Shape = Shape.Smoke, At = at, Way = way, Size = size, Grow = grow, Left = life, Color = c, Drag = drag });
        public void Glow(Vector3 at, float size, float grow, float life, Color c, Vector3 way = default, float fall = 0f) =>
            Add(new Bit { Shape = Shape.Spot, At = at, Way = way, Size = size, Grow = grow, Left = life, Color = c, Shines = true, Fall = fall, Drag = 1f });

        public void Tracer(Vector3 a, Vector3 b, Color c, float wide, float life) => lines.Add(new Line { From = a, To = b, Color = c, Wide = wide, Left = life, Life = life });

        public void Flash(Vector3 at, float reach, Color c, float strength, float life)
        {
            int i = nextFlash++ % 4;
            flashes[i] = new Vector4(at.x, at.y, at.z, reach);
            flashColors[i] = new Vector4(c.r, c.g, c.b, 0f) * strength;
            flashLeft[i] = life;
        }

        /// <summary>Crumbs of a soldier.</summary>
        public void Chips(Vector3 at, Color c, int count, float speed, Vector3 way = default)
        {
            for (int i = 0; i < count; i++)
            {
                Lump l;
                if (chips.Count < MostLumps) chips.Add(l = new Lump { Model = ToyLook.Add("Chip", root) }); else l = chips[nextChip++ % MostLumps];
                l.Model.Shown = true;
                l.Model.Paint(c);
                l.Model.Root.position = at + Random.insideUnitSphere * 0.012f;
                l.Model.Root.rotation = Random.rotation;
                l.Way = (Random.onUnitSphere + Vector3.up * 0.9f + way).normalized * (speed * R(0.4f, 1f));
                l.Spin = Random.insideUnitSphere * 900f;
                l.Size = R(0.5f, 1.15f); l.Rest = 0.003f; l.Left = R(1.4f, 2.6f);
            }
        }

        /// <summary>A wall of blocks comes down.</summary>
        public void Tumble(Cover c)
        {
            int n = Mathf.RoundToInt(c.Half.y * 2f / 0.048f);
            for (int i = 0; i <= n; i++)
            {
                Lump l;
                if (blocks.Count < 36) blocks.Add(l = new Lump { Model = ToyLook.Add("Block", root) }); else l = blocks[nextBlock++ % blocks.Count];
                Vector2 at = c.At + Field.Turned(new Vector2(0f, (i - (n - 1) / 2f) * 0.048f), c.Turn);
                l.Model.Shown = true;
                l.Model.Paint(Color.white);
                l.Model.Root.SetPositionAndRotation(new Vector3(at.x, i == n ? 0.075f : 0.03f, at.y), Quaternion.Euler(0f, c.Turn + R(-10f, 10f) + 90f * Random.Range(0, 4), 0f));
                l.Way = new Vector3(R(-0.5f, 0.5f), R(0.5f, 1.1f), R(-0.5f, 0.5f));
                l.Spin = Random.insideUnitSphere * 700f;
                l.Size = 1f; l.Rest = 0.024f; l.Left = R(3.2f, 4.2f);
            }
        }

        /// <summary>A wall of sand does.</summary>
        public void Crumble(Cover c)
        {
            for (int i = 0; i < 22; i++)
            {
                Lump l;
                if (clods.Count < 66) clods.Add(l = new Lump { Model = ToyLook.Add("Clod", root) }); else l = clods[nextClod++ % clods.Count];
                Vector2 at = c.At + Field.Turned(new Vector2(R(-1f, 1f) * c.Half.x, R(-0.6f, 0.6f) * c.Half.y), c.Turn);
                l.Model.Shown = true;
                l.Model.Root.SetPositionAndRotation(new Vector3(at.x, R(0.015f, 0.07f), at.y), Random.rotation);
                l.Way = new Vector3(R(-0.6f, 0.6f), R(0.3f, 1.1f), R(-0.6f, 0.6f));
                l.Spin = Random.insideUnitSphere * 500f;
                l.Size = R(0.35f, 1.1f); l.Rest = 0.008f * l.Size; l.Left = R(2.6f, 4.4f);
                if (i % 2 == 0) Smoke(new Vector3(at.x, 0.03f, at.y), R(0.035f, 0.055f), 0.09f, R(0.8f, 1.5f), new Color(0.80f, 0.66f, 0.46f, 0.55f), new Vector3(R(-0.15f, 0.15f), R(0.05f, 0.22f), R(-0.15f, 0.15f)), 2f);
            }
        }

        /// <summary>size: 0 a rocket, 1 a grenade, 2 a mine.</summary>
        public void Boom(Vector2 where, int size)
        {
            float k = size == 0 ? 0.8f : 1.1f, floor = ToyMarks.Ground(where);
            var at = new Vector3(where.x, floor + 0.02f, where.y);
            Flash(at + Vector3.up * 0.05f, 0.75f * k, new Color(1f, 0.62f, 0.25f), 5f, 0.35f);
            Glow(at + Vector3.up * 0.03f, 0.16f * k, 0.10f, 0.16f, new Color(1f, 0.85f, 0.55f, 1.6f));
            for (int i = 0; i < 9; i++)
            {
                var way = Random.onUnitSphere; way.y = Mathf.Abs(way.y) * 0.9f + 0.15f;
                Glow(at + way * 0.02f, R(0.035f, 0.06f) * k, 0.05f, R(0.18f, 0.38f), new Color(1f, R(0.35f, 0.65f), 0.12f, 1.2f), way * (R(0.25f, 0.6f) * k));
            }
            for (int i = 0; i < 12; i++)
            {
                var way = Random.onUnitSphere; way.y = Mathf.Abs(way.y) * 0.7f + 0.2f;
                float grey = R(0.16f, 0.34f);
                Smoke(at + way * (0.03f * k), R(0.035f, 0.055f) * k, R(0.06f, 0.11f) * k, R(0.7f, 1.5f), new Color(grey, grey * 0.95f, grey * 0.9f, 0.75f), way * (R(0.12f, 0.38f) * k), 2.4f);
            }
            for (int i = 0; i < 10; i++) { var way = Random.onUnitSphere; way.y = Mathf.Abs(way.y) + 0.3f; Glow(at, 0.006f, 0f, R(0.3f, 0.7f), new Color(1f, 0.75f, 0.3f, 2f), way * R(0.5f, 1.2f), 2.6f); }
            if (burns.Count >= MostBurns) burns.RemoveAt(0);
            burns.Add(new Burn { At = where, Size = R(0.085f, 0.105f) * k, Left = 26f, Seed = R(0f, 40f) });
        }

        /// <summary>A bullet that hit the carpet, or a block.</summary>
        public void Puff(Vector3 at, Color c)
        {
            Smoke(at, 0.010f, 0.022f, 0.35f, c, new Vector3(R(-0.04f, 0.04f), 0.12f, R(-0.04f, 0.04f)));
            Glow(at, 0.012f, 0f, 0.07f, new Color(1f, 0.9f, 0.6f, 1f));
        }

        public void Update(float dt, ToyMarks marks, ToyMarks light, ToyCamera by)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Left -= dt;
                if (b.Left <= 0f) { bits.RemoveAt(i); continue; }
                b.Way *= 1f / (1f + b.Drag * dt);
                b.Way.y -= b.Fall * dt;
                b.At += b.Way * dt;
                bits[i] = b;
                float t = 1f - b.Left / b.Life, size = b.Size + b.Grow * (1f - (1f - t) * (1f - t));
                var c = b.Color;
                c.a *= b.Shape == Shape.Smoke ? (1f - t) * Mathf.Min(1f, t * 9f) : 1f - t;
                // Closer to whoever looks, and smaller by as much, until the floor doesn't cut it off.
                float low = size * by.Up.y, near = Mathf.Clamp((ToyMarks.Under(new Vector2(b.At.x, b.At.z), size) + low - b.At.y) / Mathf.Max(0.1f, by.Eye.y - b.At.y + low), 0f, 0.6f);
                size *= 1f - near;
                marks.Facing(b.Shape, Vector3.Lerp(b.At, by.Eye, near), by.Right * size, by.Up * size, c, b.Seed, b.Shines);
            }
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var l = lines[i];
                l.Left -= dt;
                if (l.Left <= 0f) { lines.RemoveAt(i); continue; }
                lines[i] = l;
                float t = 1f - l.Left / l.Life;
                var c = l.Color; c.a *= 1f - t * t;
                marks.Through(Shape.Streak, Vector3.Lerp(l.From, l.To, t * 0.8f), l.To, l.Wide * 0.3f, l.Wide, by.Eye, c, true, -1f);
            }
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                var b = burns[i];
                b.Left -= dt;
                if (b.Left <= 0f) { burns.RemoveAt(i); continue; }
                burns[i] = b;
                marks.Floor(Shape.Scorch, b.At, new Vector2(b.Size, b.Size), b.Seed * 9f, new Color(0.02f, 0.015f, 0.01f, 0.62f * Mathf.Min(1f, b.Left / 5f)), b.Seed);
            }
            Fall(chips, dt, 0.35f);
            Fall(blocks, dt, 0.5f);
            Fall(clods, dt, 0.12f);
            for (int i = 0; i < 4; i++)
            {
                flashLeft[i] = Mathf.Max(0f, flashLeft[i] - dt);
                float k = Mathf.Clamp01(flashLeft[i] / 0.3f);
                sent[i] = flashColors[i] * (k * k);
                if (k > 0f) { var c = flashColors[i]; light.Round(Shape.Spot, new Vector2(flashes[i].x, flashes[i].z), flashes[i].w * 0.8f, new Color(c.x, c.y, c.z, 0.35f * k * k), 0f, false, ToyMarks.Top); }
            }
            Shader.SetGlobalVectorArray(flash, flashes);
            Shader.SetGlobalVectorArray(flashColor, sent);
        }

        static void Fall(List<Lump> all, float dt, float bounce)
        {
            foreach (var l in all)
            {
                if (!l.Model.Shown) continue;
                l.Left -= dt;
                if (l.Left <= 0f) { l.Model.Shown = false; continue; }
                var t = l.Model.Root;
                l.Way.y -= 5.5f * dt;
                var p = t.position + l.Way * dt;
                float floor = ToyMarks.Ground(new Vector2(p.x, p.z)) + l.Rest;
                if (p.y < floor)
                {
                    p.y = floor;
                    l.Way = new Vector3(l.Way.x * 0.6f, Mathf.Abs(l.Way.y) > 0.25f ? -l.Way.y * bounce : 0f, l.Way.z * 0.6f);
                    l.Spin *= 0.55f;
                    // It comes to rest on one of its sides.
                    if (l.Way.y == 0f) { l.Spin = Vector3.zero; l.Way = Vector3.zero; var e = t.eulerAngles; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(Mathf.Round(e.x / 90f) * 90f, e.y, Mathf.Round(e.z / 90f) * 90f), 1f - Mathf.Exp(-14f * dt)); }
                }
                t.position = p;
                if (l.Spin != Vector3.zero) t.Rotate(l.Spin * dt, Space.World);
                t.localScale = Vector3.one * (l.Size * Mathf.Clamp01(l.Left * 3f));
            }
        }

        public void Close() => Shader.SetGlobalVectorArray(flashColor, new Vector4[4]);
    }
}
