using UnityEngine;
using UnityEngine.Rendering;

namespace Strip
{
    /// <summary>A mesh of loose quads for StripFx.shader, filled anew for every picture.</summary>
    public sealed class Quads
    {
        public const float Soft = 0f, Glow = 1f, Chip = 2f, Strip = 3f, Smoke = 4f; // shapes

        readonly Mesh mesh;
        readonly Vector3[] at;
        readonly Color[] color;
        readonly Vector2[] corner, shape;
        readonly int[] tris;
        readonly int most;
        int n, shown;

        public Quads(Transform parent, string name, int most, Material look)
        {
            this.most = most;
            at = new Vector3[most * 4]; color = new Color[most * 4]; corner = new Vector2[most * 4]; shape = new Vector2[most * 4]; tris = new int[most * 6];
            for (int q = 0; q < most; q++)
            {
                int v = q * 4, i = q * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = most * 4 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = look;
            StripLook.Plain(r);
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        public void Begin() => n = 0;

        void Corner(int k, Vector3 p, Color c, float u, float v, float size, float kind)
        {
            int i = n * 4 + k;
            at[i] = p; color[i] = c; corner[i] = new Vector2(u, v); shape[i] = new Vector2(size, kind);
        }

        /// <summary>A spot that faces the viewer. Its colour is light if its alpha is 0, and smoke if it is 1. Smoke + 0 to 1: which of its many shapes.</summary>
        public void Dot(Vector3 p, float size, Color c, float kind = Soft)
        {
            if (n >= most) return;
            Corner(0, p, c, -1f, -1f, size, kind); Corner(1, p, c, -1f, 1f, size, kind); Corner(2, p, c, 1f, 1f, size, kind); Corner(3, p, c, 1f, -1f, size, kind);
            n++;
        }

        public void End()
        {
            if (n == 0 && shown == 0) return;
            shown = n;
            mesh.Clear(true);
            if (n == 0) return;
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(at, 0, n * 4, quick);
            mesh.SetColors(color, 0, n * 4, quick);
            mesh.SetUVs(0, corner, 0, n * 4, quick);
            mesh.SetUVs(1, shape, 0, n * 4, quick);
            mesh.SetIndices(tris, 0, n * 6, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
        }
    }

    /// <summary>Tyre smoke, flames from the exhaust, sparks from a broken gearbox, and fireworks for whoever wins.</summary>
    public sealed class StripFx
    {
        struct Bit { public Vector3 At, Going; public Color Color; public float Size, Grow, Age, Life, Fall, Drag, Kind; }
        struct Rocket { public Vector3 At; public float Wait; public Color Color; }

        const int Bits = 1400;
        readonly Bit[] bits = new Bit[Bits];
        readonly Rocket[] rockets = new Rocket[10];
        readonly Quads spots;
        int next, nextRocket;

        public StripFx(Transform root)
        {
            spots = new Quads(root, "Smoke and sparks", Bits + 60, StripLook.Get("Fx"));
            for (int i = 0; i < rockets.Length; i++) rockets[i].Wait = -1f;
        }

        public void Destroy() => spots.Destroy();

        static Vector3 Any => Random.insideUnitSphere;
        static Color Lit(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 0f);
        static readonly Color Fire = new Color(1f, 0.52f, 0.14f), Blue = new Color(0.35f, 0.55f, 1f), Hot = new Color(1f, 0.78f, 0.36f);

        void Add(Vector3 at, Vector3 going, Color c, float size, float life, float fall = 9.8f, float drag = 0.5f, float grow = 0f, float kind = Quads.Soft)
        {
            bits[next] = new Bit { At = at, Going = going, Color = c, Size = size, Life = life, Fall = fall, Drag = drag, Grow = grow, Kind = kind };
            next = (next + 1) % Bits;
        }

        void Puff(Vector3 at, Vector3 going, float grey, float thick, float size, float life, float grow, float rise = 0.7f) =>
            Add(at, going, new Color(grey * thick, grey * thick, grey * thick, thick), size, life, -rise, 1.7f, grow, Quads.Smoke + Random.Range(0f, 0.95f));

        /// <summary>Rubber going up in smoke behind a driven wheel.</summary>
        public void Tyre(Vector3 at, float much) => Puff(at + Any * 0.12f, new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.2f, 0.9f), Random.Range(-3.4f, -0.8f)), 0.92f, 0.55f * much, Random.Range(0.28f, 0.5f), Random.Range(0.9f, 1.9f), Random.Range(0.9f, 1.8f));

        /// <summary>An exhaust spits fire. big: 0 to 1. clean: a perfect shift burns blue at its heart.</summary>
        public void Flame(Vector3 at, float speed, float big, bool clean)
        {
            var along = new Vector3(0f, 0f, speed);
            for (int i = 0; i < 3 + 5 * big; i++)
            {
                float back = Random.Range(0.4f, 3.2f + 3.5f * big);
                Add(at + new Vector3(0f, 0f, -0.05f * i), along + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.1f, 0.35f), -back), Lit(clean && i < 4 ? Blue : Fire, 0.9f), Random.Range(0.10f, 0.16f + 0.12f * big), Random.Range(0.06f, 0.10f + 0.07f * big), 0f, 1f, -0.6f, Quads.Glow);
            }
            if (big > 0.5f) for (int i = 0; i < 4; i++) Add(at, along * 0.92f + Any * 1.6f + Vector3.back * 2f, Lit(Hot, 0.9f), Random.Range(0.012f, 0.022f), Random.Range(0.2f, 0.45f), 4f, 1f, 0f, Quads.Glow);
        }

        /// <summary>A gear that didn't fit.</summary>
        public void Broken(Vector3 at, float speed)
        {
            var along = new Vector3(0f, 0f, speed);
            for (int i = 0; i < 44; i++) Add(at + Any * 0.25f, along * Random.Range(0.55f, 0.95f) + Any * 4f + Vector3.up * Random.Range(0f, 2.6f), Lit(Hot, 1f), Random.Range(0.012f, 0.032f), Random.Range(0.35f, 0.9f), 9f, 0.5f, 0f, Quads.Glow);
            for (int i = 0; i < 12; i++) Puff(at + Any * 0.4f, along * Random.Range(0.6f, 0.9f) + Any, 0.16f, 0.75f, 0.35f, Random.Range(0.8f, 1.6f), 1.3f);
        }

        /// <summary>And what comes out of the engine from then on.</summary>
        public void Trail(Vector3 at, float speed) => Puff(at + Any * 0.1f, new Vector3(0f, 0.6f, speed * 0.55f) + Any * 0.4f, 0.13f, 0.5f, 0.22f, Random.Range(0.6f, 1.1f), 1.2f);

        /// <summary>Dust that a fast car pulls up off the road.</summary>
        public void Dust(Vector3 at, float speed) => Puff(at, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.2f, 0.8f), speed * 0.25f), 0.42f, 0.10f, 0.3f, Random.Range(0.4f, 0.8f), 1.8f);

        /// <summary>Glitter shot up beside the finish.</summary>
        public void Confetti(Vector3 at)
        {
            for (int i = 0; i < 80; i++)
            {
                var c = Color.HSVToRGB(Random.value < 0.5f ? Random.Range(0.02f, 0.14f) : Random.Range(0.5f, 0.62f), 0.75f, 1f); c.a = 1f;
                Add(at + Any * 0.4f, Any * 3.6f + Vector3.up * Random.Range(5f, 11f), c, Random.Range(0.03f, 0.06f), Random.Range(1.8f, 3.4f), 4f, 1.4f, 0f, Quads.Chip);
            }
        }

        /// <summary>Fireworks over the desert ahead, one after the other.</summary>
        public void Fireworks(Vector3 over, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                rockets[nextRocket] = new Rocket { At = over + new Vector3(Random.Range(-46f, 46f), Random.Range(-6f, 16f), Random.Range(-14f, 14f)), Wait = 0.02f + i * 0.34f, Color = i % 3 == 2 ? Hot : c };
                nextRocket = (nextRocket + 1) % rockets.Length;
            }
        }

        void Bang(in Rocket r)
        {
            for (int i = 0; i < 90; i++) Add(r.At, Random.onUnitSphere * Random.Range(13f, 19f), Lit(r.Color, 1f), Random.Range(0.16f, 0.30f), Random.Range(1.1f, 2.1f), 3.4f, 1.1f, -0.06f, Quads.Glow);
            Add(r.At, Vector3.zero, Lit(Color.white, 0.8f), 9f, 0.16f, 0f, 0f, 0f, Quads.Glow);
        }

        /// <summary>Glow that is only there for this picture: call between Begin and End.</summary>
        public void Glow(Vector3 at, float size, Color c, float strength) => spots.Dot(at, size, Lit(c, strength), Quads.Glow);

        public void Clear() { for (int i = 0; i < Bits; i++) bits[i].Life = 0f; }

        public void Begin() => spots.Begin();

        public void End(float dt)
        {
            for (int i = 0; i < rockets.Length; i++)
            {
                ref var r = ref rockets[i];
                if (r.Wait < 0f) continue;
                r.Wait -= dt;
                if (r.Wait < 0f) Bang(r);
            }
            for (int i = 0; i < Bits; i++)
            {
                ref var b = ref bits[i];
                if (b.Life <= 0f || b.Age >= b.Life) continue;
                b.Age += dt;
                b.Going *= Mathf.Exp(-b.Drag * dt);
                b.Going.y -= b.Fall * dt;
                b.At += b.Going * dt;
                if (b.At.y < 0.02f) { b.At.y = 0.02f; b.Going = new Vector3(b.Going.x * 0.6f, -b.Going.y * 0.3f, b.Going.z * 0.6f); }
                float t = b.Age / b.Life, k = b.Kind >= Quads.Smoke ? Mathf.Clamp01(t * 9f) * (1f - t) * (1f - t) : Mathf.Clamp01((1f - t) * 2f);
                spots.Dot(b.At, Mathf.Max(0.004f, b.Size + b.Grow * b.Age), b.Color * k, b.Kind);
            }
            spots.End();
        }
    }
}
