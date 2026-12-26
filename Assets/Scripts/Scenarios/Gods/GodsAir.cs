using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// What is in the air: smoke, breath, rain, sparks, whispers, and the ash on its way. Two meshes, made anew for every picture:
    /// one that can be seen through and one that can't. Whatever is flat faces whoever sits at one of the ends of the table.
    /// </summary>
    public sealed class GodsAir
    {
        enum Kind { Puff, Glow, Streak, Chunk, Soul }

        struct Bit { public Kind Kind; public Vector3 At, Way; public float Age, Life, Size, Grow, Pull, Drag, Turn; public Color Colour; }

        const int Most = 420, Links = 16;
        const float Pace = 0.17f; // seconds from one link of the smoke to the next

        readonly Bit[] bits = new Bit[Most];
        readonly Brush clear = new Brush("Gods air", true, Wide), solid = new Brush("Gods bits", false, Wide);
        static readonly Bounds Wide = new Bounds(new Vector3(0f, 1.3f, 0f), Vector3.one * 60f);
        readonly Vector3[][] smoke = { new Vector3[Links], new Vector3[Links] };
        readonly float[] since = new float[2];
        readonly Vector3[] tips = new Vector3[2];
        readonly Renderer seen, hard;
        int next, links;
        float clock;

        public GodsAir(Transform parent)
        {
            seen = GodsLook.Body("Air", parent, clear.Mesh, "GodsGlow", "World");
            hard = GodsLook.Body("Bits", parent, solid.Mesh, "Gods", "World");
            GodsLook.Paint(hard, 0.35f, 0.8f);
        }

        public void Free() { clear.Free(); solid.Free(); }
        public void Jump() { for (int i = 0; i < Most; i++) bits[i].Life = 0f; links = 0; }

        static float Any(float a, float b) => Random.Range(a, b);
        static Vector3 Out(float by) => Random.insideUnitSphere * by;

        void Add(Bit b) { b.Age = 0f; b.Turn = Any(0f, 6.28f); bits[next++ % Most] = b; }

        // ---------------------------------------------------------------- what may be added

        public void Puff(Vector3 at, Vector3 way, float size, float grow, float life, Color c, float pull = 0f) => Add(new Bit { Kind = Kind.Puff, At = at, Way = way, Size = size, Grow = grow, Life = life, Colour = c, Pull = pull, Drag = 1.2f });
        public void Glow(Vector3 at, Vector3 way, float size, float life, Color c, float pull = 0f) => Add(new Bit { Kind = Kind.Glow, At = at, Way = way, Size = size, Life = life, Colour = c, Pull = pull });

        static readonly Color Dust = new Color(0.46f, 0.38f, 0.28f, 0.75f), Flame = new Color(1f, 0.55f, 0.16f, 1f), Drop = new Color(0.55f, 0.72f, 0.95f, 0.75f), Breath = new Color(0.80f, 0.90f, 1f, 0.42f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 0.9f), Folly = new Color(0.72f, 0.95f, 0.30f, 0.9f);

        /// <summary>A meteor has come down.</summary>
        public void Boom(Vector3 at, Vector3 up, float power)
        {
            Glow(at + up * 0.02f, Vector3.zero, 0.16f, 0.25f, new Color(1f, 0.85f, 0.5f, 1f));
            for (int i = 0; i < 12; i++) Puff(at + Out(0.015f), (up + Out(0.9f)) * Any(0.05f, 0.16f), Any(0.015f, 0.03f), 0.05f, Any(0.8f, 1.8f), Dust);
            for (int i = 0; i < 16; i++) Add(new Bit { Kind = Kind.Chunk, At = at, Way = (up + Out(0.8f)) * Any(0.2f, 0.6f), Size = Any(0.003f, 0.007f), Life = Any(0.4f, 0.9f), Pull = -0.9f, Colour = i % 3 == 0 ? new Color(1f, 0.6f, 0.2f, 0f) : new Color(0.42f, 0.33f, 0.26f) });
            for (int i = 0; i < 10; i++) Glow(at, (up + Out(1f)) * Any(0.2f, 0.7f), 0.008f, Any(0.3f, 0.7f), Flame, -0.6f);
        }

        public void Splash(Vector3 at, Vector3 up)
        {
            for (int i = 0; i < 26; i++) Add(new Bit { Kind = Kind.Streak, At = at, Way = (up * 1.3f + Out(0.8f)) * Any(0.2f, 0.45f), Size = 0.003f, Life = Any(0.4f, 0.8f), Pull = -0.9f, Colour = Drop });
            for (int i = 0; i < 5; i++) Puff(at, (up + Out(0.6f)) * 0.06f, 0.02f, 0.06f, 0.9f, new Color(0.8f, 0.88f, 0.95f, 0.5f));
        }

        public void Shards(Vector3 at, Vector3 up)
        {
            for (int i = 0; i < 14; i++) Add(new Bit { Kind = Kind.Chunk, At = at + Out(0.04f), Way = (up + Out(0.8f)) * Any(0.1f, 0.35f), Size = Any(0.003f, 0.008f), Life = Any(0.4f, 0.8f), Pull = -0.9f, Colour = new Color(0.85f, 0.95f, 1f) });
        }

        /// <summary>Somebody isn't there any more.</summary>
        public void Soul(Vector3 at, Vector3 up)
        {
            for (int i = 0; i < 3; i++) Add(new Bit { Kind = Kind.Soul, At = at + Out(0.02f), Way = up * 0.02f + Vector3.up * Any(0.05f, 0.08f), Size = Any(0.011f, 0.015f), Life = Any(1.6f, 2.6f), Colour = new Color(0.86f, 0.95f, 0.88f, 0.75f) });
        }

        /// <summary>A ring of sparks: an idea, good or bad.</summary>
        public void Idea(Vector3 at, Vector3 up, Color c)
        {
            for (int i = 0; i < 18; i++) { Vector3 o = Vector3.Cross(up, Out(1f)).normalized; Glow(at + up * 0.02f + o * 0.02f, o * Any(0.05f, 0.14f) + up * Any(0.02f, 0.1f), Any(0.006f, 0.012f), Any(0.6f, 1.3f), c); }
            Glow(at + up * 0.03f, up * 0.03f, 0.09f, 0.5f, c);
        }

        public void Party(Vector3 at, Vector3 up)
        {
            for (int i = 0; i < 26; i++) Add(new Bit { Kind = Kind.Chunk, At = at, Way = (up + Out(0.7f)) * Any(0.15f, 0.5f), Size = Any(0.002f, 0.004f), Life = Any(0.8f, 1.6f), Pull = -0.35f, Drag = 1f, Colour = Color.HSVToRGB(Random.value, 0.7f, 1f) });
        }

        public void Catch(Vector3 at) { for (int i = 0; i < 14; i++) Glow(at, Out(0.5f), Any(0.006f, 0.014f), Any(0.2f, 0.5f), Flame); Glow(at, Vector3.zero, 0.10f, 0.2f, Flame); }

        // ---------------------------------------------------------------- what goes on for a while. Call once a picture

        static bool Now(float a_second, float dt) => Random.value < a_second * dt;

        public void Rain(Vector3 cloud, Vector3 on, Vector3 up, float dt)
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Now(45f, dt)) continue;
                Vector3 from = cloud + new Vector3(Any(-0.05f, 0.05f), -0.02f, Any(-0.03f, 0.03f)), to = on + (from - cloud) * 1.2f, way = to - from;
                Add(new Bit { Kind = Kind.Streak, At = from, Way = way / 0.26f, Size = 0.0022f, Life = 0.26f, Colour = Drop });
            }
            if (Now(14f, dt)) Puff(on + Out(0.03f), up * 0.02f, 0.008f, 0.03f, 0.4f, new Color(0.7f, 0.82f, 0.95f, 0.4f));
        }

        public void Blow(Vector3 mouth, Vector3 on, float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                if (!Now(26f, dt)) continue;
                Vector3 way = on + Out(0.10f) - mouth;
                Puff(mouth + way * 0.06f, way * 1.5f, 0.012f, 0.13f, 0.85f, Breath);
                if (i == 0) Glow(mouth + way * 0.1f + Out(0.02f), way * 1.3f + Out(0.1f), 0.004f, 0.8f, new Color(0.8f, 0.95f, 1f, 0.9f));
            }
        }

        /// <summary>Words that go over the table, in letters nobody can read.</summary>
        public void Whisper(Vector3 mouth, Vector3 on, Color c, float dt)
        {
            if (!Now(34f, dt)) return;
            Vector3 way = on - mouth, side = Out(0.05f);
            Glow(mouth + way * 0.05f + side * 0.3f, way * 1.15f + side, 0.007f, 0.85f, c);
        }

        public void Steam(Vector3 at, Vector3 up, float hot, float dt)
        {
            if (Now(10f + 40f * hot, dt)) { Vector3 o = Vector3.Cross(up, Out(1f)).normalized; Puff(at + o * 0.01f, o * Any(0.05f, 0.14f) + up * 0.01f, 0.010f, 0.05f, Any(0.5f, 1.1f), new Color(0.85f, 0.82f, 0.74f, 0.55f), 0.03f); }
        }

        public void Flames(Vector3 at, Vector3 way, float size, float dt)
        {
            for (int i = 0; i < 4; i++) if (Now(60f, dt)) Glow(at + Out(0.004f * size), way * Any(0.25f, 0.5f) + Out(0.05f), 0.016f * size, 0.22f, i == 0 ? new Color(1f, 0.9f, 0.6f) : Flame);
            if (Now(50f, dt)) Puff(at + way * 0.03f, way * 0.12f + Out(0.04f), 0.014f * size, 0.10f * size, Any(1.2f, 2.4f), new Color(0.72f, 0.66f, 0.56f, 0.55f));
        }

        public void Chimney(Vector3 at, Vector3 up) => Puff(at, up * 0.035f + Vector3.up * 0.02f + Out(0.006f), 0.004f, 0.012f, Any(0.9f, 1.5f), new Color(0.34f, 0.30f, 0.27f, 0.6f));

        // ---------------------------------------------------------------- one picture

        public void Draw(Creation c, Vector3 tip0, Vector3 tip1, float t, float dt)
        {
            clock += dt;
            clear.Clear(); solid.Clear();
            Vector3 right = Vector3.right, up = new Vector3(0f, 0.94f, 0f);
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref bits[i];
                if (b.Life <= 0f) continue;
                b.Age += dt;
                if (b.Age >= b.Life) { b.Life = 0f; continue; }
                b.Way += Vector3.up * (b.Pull * dt);
                if (b.Drag > 0f) b.Way *= Mathf.Exp(-b.Drag * dt);
                b.At += b.Way * dt;
                float k = b.Age / b.Life;
                Color col = b.Colour;
                switch (b.Kind)
                {
                    case Kind.Puff:
                    {
                        float s = b.Size + b.Grow * b.Age;
                        col.a *= (1f - k) * Mathf.Clamp01(k * 8f);
                        clear.Blot(b.At, right * s, up * s + Vector3.forward * (s * 0.3f), col, 0.85f, 5, b.Turn);
                        break;
                    }
                    case Kind.Glow:
                        col.a *= 1f - k * k;
                        clear.Blot(b.At, right * b.Size, up * b.Size, col, 0.1f, 4, b.Turn + clock * 3f);
                        break;
                    case Kind.Streak:
                    {
                        Vector3 e = b.At - b.Way.normalized * Mathf.Min(0.028f, b.Way.magnitude * b.Age), w = right * b.Size;
                        Color end = col; end.a = 0f;
                        clear.Quad(b.At - w, e - w, e + w, b.At + w, Tile.Plain, col, end, 0.5f);
                        break;
                    }
                    case Kind.Chunk:
                    {
                        float s = b.Size * (1f - k * 0.5f), a = b.Turn + clock * 9f;
                        Vector3 x = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0.3f) * s, y = new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0.5f) * s, z = Vector3.Cross(x, y).normalized * s;
                        Lump(b.At, x, y, z, col, Color.Lerp(col, Color.black, 0.35f));
                        break;
                    }
                    default: // somebody's soul: a drop with two eyes
                    {
                        col.a *= 1f - k;
                        Vector3 at = b.At + right * (0.006f * Mathf.Sin(b.Age * 4f + b.Turn));
                        clear.Blot(at, right * (b.Size * 0.8f), up * (b.Size * 1.5f), col, 0.6f, 6, 0f);
                        break;
                    }
                }
            }
            for (int k = 0; k < Creation.Rocks; k++) if (!c.R[k].Free) Stone(c.R[k], t);
            tips[0] = tip0; tips[1] = tip1;
            for (int p = 0; p < 2; p++) Smoke(p, dt);
            clear.Done(); solid.Done();
        }

        void Lump(Vector3 at, Vector3 x, Vector3 y, Vector3 z, Color32 light, Color32 dark)
        {
            Vector2 u = GodsLook.On(Tile.Plain, 0.4f, 0.4f), v = GodsLook.On(Tile.Plain, 0.9f, 0.9f);
            for (int s = 0; s < 8; s++)
            {
                Vector3 a = (s & 1) == 0 ? x : -x, b = (s & 2) == 0 ? y : -y, d = (s & 4) == 0 ? z : -z;
                bool even = ((s & 1) + (s >> 1 & 1) + (s >> 2 & 1)) % 2 == 0;
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), a + b + d) < 0f) { var m = b; b = d; d = m; }
                solid.Tri(at + a, at + b, at + d, u, v, u, even ? light : dark, even ? light : dark, even ? light : dark);
            }
        }

        /// <summary>A bit of glowing ash. The more often it has been thrown back, the bigger and brighter it is.</summary>
        void Stone(Rock r, float t)
        {
            float age = Mathf.Min(r.Age + t * Rules.Frame, r.Flight), k = age / r.Flight, big = 0.011f + 0.0045f * Mathf.Min(4, r.Again) + 0.006f * k;
            Vector3 at = Rock.Along(r.From, r.Way, k), back = Rock.Along(r.From, r.Way, Mathf.Max(0f, k - 0.03f)) - at;
            float a = clock * 7f;
            Vector3 x = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0.4f) * big, y = new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0.4f) * big, z = Vector3.Cross(x, y).normalized * big;
            Lump(at, x, y, z, new Color(1f, 0.62f, 0.22f, 0f), new Color(0.36f, 0.20f, 0.13f, 0.35f));
            clear.Blot(at, Vector3.right * (big * 3.2f), Vector3.up * (big * 3.2f), new Color(1f, 0.45f, 0.12f, 0.75f), 0.05f, 6, clock);
            // Its tail
            Vector3 way = back.normalized, side = Vector3.Cross(way, Vector3.forward);
            if (side.sqrMagnitude < 0.05f) side = Vector3.right;
            side = side.normalized;
            const int parts = 5;
            for (int i = 0; i < parts; i++)
            {
                float k0 = Mathf.Max(0f, k - 0.035f * i), k1 = Mathf.Max(0f, k - 0.035f * (i + 1));
                Vector3 p = Rock.Along(r.From, r.Way, k0), q = Rock.Along(r.From, r.Way, k1);
                float w0 = big * (1.25f - i * 0.22f), w1 = big * (1.25f - (i + 1) * 0.22f);
                Color c0 = new Color(1f, 0.55f - 0.07f * i, 0.16f, 0.85f * (1f - i / (float)parts)), c1 = new Color(1f, 0.48f - 0.07f * i, 0.14f, 0.85f * (1f - (i + 1f) / parts));
                clear.Quad(p - side * w0, q - side * w1, q + side * w1, p + side * w0, Tile.Smoke, c0, c1, 0.25f);
            }
            if (Random.value < 0.25f) Puff(at, Out(0.02f), big * 0.8f, 0.05f, 1.1f, new Color(0.40f, 0.35f, 0.29f, 0.45f));
        }

        /// <summary>The broad, slow ribbon that rises from a cigarette.</summary>
        void Smoke(int p, float dt)
        {
            var at = smoke[p];
            if (links < 2 * Links) { for (int i = 0; i < Links; i++) at[i] = tips[p]; links += Links; }
            since[p] += dt;
            if (since[p] >= Pace) { since[p] %= Pace; for (int i = Links - 1; i > 0; i--) at[i] = at[i - 1]; at[0] = tips[p]; }
            float into = since[p] / Pace;
            Vector3 Where(int i)
            {
                if (i == 0) return tips[p];
                float age = (i - 1 + into) * Pace, rise = 0.17f * age + 0.035f * age * age;
                float sway = 0.030f * age * Mathf.Sin(clock * 0.9f - age * 2.1f + p * 2f) + 0.012f * age * Mathf.Sin(clock * 2.3f - age * 4.3f);
                return at[i - 1] + new Vector3(sway, rise, 0.4f * sway);
            }
            float Wide(int i) => 0.0022f + 0.0052f * i + 0.0024f * i * Mathf.Sin(clock * 0.8f - i * 0.7f + p);
            float Thick(int i) => i == 0 ? 0.55f : 0.40f * (1f - i / (float)Links);
            for (int i = 0; i + 1 < Links; i++)
            {
                Vector3 a = Where(i), b = Where(i + 1), wa = Vector3.right * Wide(i), wb = Vector3.right * Wide(i + 1);
                Color ca = new Color(0.78f, 0.74f, 0.62f, Thick(i)), cb = new Color(0.78f, 0.74f, 0.62f, Thick(i + 1)), ra = ca, rb = cb;
                ra.a = 0f; rb.a = 0f;
                Vector2 m0 = GodsLook.On(Tile.Smoke, 0.5f, i % 4 * 0.25f), m1 = GodsLook.On(Tile.Smoke, 0.5f, i % 4 * 0.25f + 0.25f), l0 = GodsLook.On(Tile.Smoke, 0f, i % 4 * 0.25f), l1 = GodsLook.On(Tile.Smoke, 0f, i % 4 * 0.25f + 0.25f), r0 = GodsLook.On(Tile.Smoke, 1f, i % 4 * 0.25f), r1 = GodsLook.On(Tile.Smoke, 1f, i % 4 * 0.25f + 0.25f);
                clear.Tri(a, a - wa, b - wb, m0, l0, l1, ca, ra, rb, 0.7f); clear.Tri(a, b - wb, b, m0, l1, m1, ca, rb, cb, 0.7f);
                clear.Tri(a, b, b + wb, m0, m1, r1, ca, cb, rb, 0.7f); clear.Tri(a, b + wb, a + wa, m0, r1, r0, ca, rb, ra, 0.7f);
            }
        }
    }
}
