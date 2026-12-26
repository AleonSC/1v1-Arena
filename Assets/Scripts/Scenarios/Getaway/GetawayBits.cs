using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>Everything small and short-lived: smoke, spray, sparks, flames, water, tyre marks and the rain.</summary>
    public sealed class GetawayBits
    {
        enum Sort : byte { Smoke, Halo, Spark, Drop }
        struct Bit { public Vector3 At, Going; public float Left, Life, Size, Grow, Turn, Own, Weight, Drag; public Color Color; public Sort Sort; }
        struct Mark { public Vector3 LeftA, RightA, LeftB, RightB; public float A, B, Born; }

        const int Most = 900, Marks = 420, Drops = 210;
        readonly Bit[] bits = new Bit[Most];
        readonly Mark[] marks = new Mark[Marks];
        int next, nextMark;
        /// <summary>For each rear wheel of the two: where its mark got to.</summary>
        readonly Vector3[] lastLeft = new Vector3[4], lastRight = new Vector3[4];
        readonly float[] lastDark = new float[4];
        readonly Vector3[] rain = new Vector3[Drops * 2];

        /// <summary>Glow: halos, flames, beams. Haze: smoke and rain. The other two lie flat on the street.</summary>
        public readonly GetawayQuads Glow, Haze, GroundGlow, GroundHaze;

        public GetawayBits(Transform root)
        {
            Glow = new GetawayQuads("Sparks", root, "Glow");
            Haze = new GetawayQuads("Smoke", root, "Haze");
            GroundGlow = new GetawayQuads("Rings", root, "Glow");
            GroundHaze = new GetawayQuads("Marks", root, "Haze");
            GroundGlow.Shown.gameObject.layer = GroundHaze.Shown.gameObject.layer = GetawayNight.Ground;
            for (int i = 0; i < rain.Length; i++) rain[i] = new Vector3(Random.value, Random.value, Random.value);
        }

        public void Drop() { Glow.Drop(); Haze.Drop(); GroundGlow.Drop(); GroundHaze.Drop(); }

        // ---------------------------------------------------------------- making them

        void Add(Sort sort, Vector3 at, Vector3 going, float life, float size, float grow, Color c, float weight, float drag) =>
            bits[next++ % Most] = new Bit { Sort = sort, At = at, Going = going, Left = life, Life = life, Size = size, Grow = grow, Color = c, Weight = weight, Drag = drag, Own = Random.value * 9f, Turn = Random.Range(-3f, 3f) };

        static Vector3 Any(float much) => Random.insideUnitSphere * much;

        public void Smoke(Vector3 at, Vector3 going, float life, float size, float grow, Color c, float up = 0.6f) => Add(Sort.Smoke, at, going + Any(0.5f), life * Random.Range(0.8f, 1.2f), size, grow, c, -up, 1.6f);
        public void Halo(Vector3 at, float life, float size, float grow, Color c) => Add(Sort.Halo, at, Vector3.zero, life, size, grow, c, 0f, 0f);

        /// <summary>Metal on metal. hard: the speed they came together at.</summary>
        public void Sparks(Vector3 at, Vector3 way, float hard, int n)
        {
            for (int i = 0; i < n; i++) Add(Sort.Spark, at, way * (hard * 0.35f) + Any(3f + hard * 0.35f) + Vector3.up * Random.Range(1f, 4f), Random.Range(0.25f, 0.7f), 0.022f, 0f, new Color(1f, Random.Range(0.55f, 0.85f), 0.25f, 3.2f), 12f, 0.6f);
        }

        public void Water(Vector3 at, Vector3 going, float wild, int n, float size = 0.03f)
        {
            for (int i = 0; i < n; i++) Add(Sort.Drop, at, going * Random.Range(0.6f, 1.15f) + Any(wild), Random.Range(0.6f, 1.1f), size, 0f, new Color(0.75f, 0.82f, 0.95f, 0.5f), 12f, 0.3f);
        }

        /// <summary>A whole car goes up.</summary>
        public void Blast(Vector3 at)
        {
            Halo(at, 0.5f, 9f, 10f, new Color(1f, 0.62f, 0.25f, 2.4f));
            for (int i = 0; i < 26; i++) Smoke(at + Any(1.2f), Any(7f) + Vector3.up * 4f, 2.6f, 1.5f, 2.2f, new Color(0.06f, 0.055f, 0.05f, 0.9f), 1.6f);
            for (int i = 0; i < 18; i++) Add(Sort.Halo, at + Any(1f), Any(6f) + Vector3.up * 5f, Random.Range(0.4f, 0.9f), 1.6f, 1.5f, new Color(1f, 0.45f, 0.12f, 1.3f), -2f, 2f);
            Sparks(at, Vector3.up, 24f, 60);
        }

        /// <summary>The bag bursts with it.</summary>
        public void Coins(Vector3 at)
        {
            Halo(at, 0.45f, 3f, 6f, new Color(1f, 0.8f, 0.3f, 1.3f));
            for (int i = 0; i < 30; i++) Add(Sort.Spark, at, Any(5f) + Vector3.up * Random.Range(3f, 8f), Random.Range(0.6f, 1.2f), 0.05f, 0f, new Color(1f, 0.82f, 0.3f, 2.2f), 9f, 0.5f);
        }

        // ---------------------------------------------------------------- tyre marks

        /// <summary>wheel: 0 and 1 the cop's rear ones, 2 and 3 the robber's. dark: 0 when it leaves none.</summary>
        public void Tyre(int wheel, Vector3 at, Vector3 right, float dark, float now)
        {
            const float half = 0.13f;
            Vector3 l = at - right * half, r = at + right * half;
            float far = (l - lastLeft[wheel]).magnitude;
            if (dark <= 0.02f && lastDark[wheel] <= 0.02f || far > 4f) { lastLeft[wheel] = l; lastRight[wheel] = r; lastDark[wheel] = far > 4f ? 0f : dark; return; }
            if (far < 0.45f) return;
            marks[nextMark++ % Marks] = new Mark { LeftA = lastLeft[wheel], RightA = lastRight[wheel], LeftB = l, RightB = r, A = lastDark[wheel], B = dark, Born = now + 0.001f };
            lastLeft[wheel] = l; lastRight[wheel] = r; lastDark[wheel] = dark;
        }

        // ---------------------------------------------------------------- every frame

        public void Begin() { Glow.Clear(); Haze.Clear(); GroundGlow.Clear(); GroundHaze.Clear(); }

        /// <summary>A dark spot under a car, or it seems to float.</summary>
        public void Shade(Vector3 at, float yaw, float wide, float along, float dark)
        {
            Vector2 n = Car.Nose(yaw);
            var front = new Vector3(n.x, 0f, n.y);
            GroundHaze.Flat(at, new Vector3(n.y, 0f, -n.x) * wide, front * along, new Color(0f, 0f, 0f, dark), 3f);
        }

        /// <summary>eyes: the cameras in use, for the rain to fall round.</summary>
        public void Update(float now, float dt, Vector3[] eyes, Vector3[] going, int count)
        {
            foreach (var m in marks)
            {
                if (m.Born <= 0f) continue;
                float old = Mathf.Clamp01((26f - (now - m.Born)) / 6f);
                if (old > 0f) GroundHaze.Between(m.LeftA, m.RightA, m.LeftB, m.RightB, new Color(0.02f, 0.02f, 0.02f, m.A * old), new Color(0.02f, 0.02f, 0.02f, m.B * old), 1f, 0f, 1f);
            }
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref bits[i];
                if (b.Left <= 0f) continue;
                b.Left -= dt;
                if (b.Left <= 0f) continue;
                b.Going *= Mathf.Exp(-b.Drag * dt);
                b.Going.y -= b.Weight * dt;
                b.At += b.Going * dt;
                b.Size += b.Grow * dt;
                float k = b.Left / b.Life;
                var c = b.Color;
                switch (b.Sort)
                {
                    case Sort.Smoke:
                        c.a *= Mathf.Clamp01((1f - k) * 9f) * Mathf.Min(1f, k * 1.6f);
                        Haze.Facing(b.At, b.Size, b.Size, c, b.Turn + (1f - k) * b.Turn * 0.25f, b.Own);
                        break;
                    case Sort.Halo:
                        c.a *= k * k;
                        Glow.Facing(b.At, b.Size, b.Size, c);
                        break;
                    default:
                        if (b.At.y < 0.04f && b.Going.y < 0f)
                        {
                            if (b.Sort == Sort.Drop) { b.Left = 0f; continue; }
                            b.At.y = 0.04f; b.Going = new Vector3(b.Going.x * 0.7f, -b.Going.y * 0.45f, b.Going.z * 0.7f);
                        }
                        c.a *= Mathf.Min(1f, k * 2f);
                        if (b.Sort == Sort.Spark) Glow.Streak(b.At, b.Going * 0.014f + Vector3.up * 0.004f, b.Size, c, 5f); else Haze.Streak(b.At, b.Going * 0.022f, b.Size, c, 4f);
                        break;
                }
            }

            // A thin rain, in a box that goes along with each camera.
            var box = new Vector3(26f, 13f, 26f);
            for (int e = 0; e < count; e++)
                for (int i = 0; i < Drops; i++)
                {
                    ref var q = ref rain[e * Drops + i];
                    q.y = Mathf.Repeat(q.y - dt * (0.85f + 0.3f * (i % 7) / 7f), 1f);
                    // Where it is in the world doesn't move with the camera, only which piece of the world is drawn.
                    var p = eyes[e] + new Vector3(Mathf.Repeat(q.x * box.x - eyes[e].x, box.x) - box.x / 2f, q.y * box.y - 4f, Mathf.Repeat(q.z * box.z - eyes[e].z, box.z) - box.z / 2f);
                    if (p.y < 0.1f) continue;
                    var fall = new Vector3(1.2f, -11.5f, 0.6f) - going[e] * 0.35f; // how it looks from something fast
                    Haze.Streak(p, fall * 0.020f, 0.008f, new Color(0.72f, 0.80f, 0.95f, 0.30f), 4f);
                }
        }

        public void Done() { Glow.Done(); Haze.Done(); GroundGlow.Done(); GroundHaze.Done(); }
    }
}
