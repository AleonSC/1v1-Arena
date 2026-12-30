using UnityEngine;
using UnityEngine.Rendering;

namespace Strip
{
    /// <summary>A mesh of loose quads for StripFx.shader, filled anew for every picture.</summary>
    public sealed class Quads
    {
        public const float Spark = 0f, Glow = 1f, Chip = 2f, Flame = 3f, Smoke = 4f, Star = 5f, Flake = 6f, Petal = 7f; // shapes: see StripFx.shader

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

        /// <summary>A shape that faces the viewer. Alpha: how much of it is left. kind: plus 0 to 1 is which of its many outlines.</summary>
        public void Dot(Vector3 p, float size, Color c, float kind)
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

    /// <summary>Tyre smoke, flames from the exhaust, sparks from a gearbox, and fireworks for whoever wins. All of it drawn: flat shapes with a line round them.</summary>
    public sealed class StripFx
    {
        struct Bit { public Vector3 At, Going; public Color Color; public float Size, Grow, Age, Life, Fall, Drag, Kind; }
        struct Rocket { public Vector3 At; public float Wait; public Color Color; }

        const int Bits = 1000, Flakes = 260;
        readonly Bit[] bits = new Bit[Bits];
        readonly Rocket[] rockets = new Rocket[10];
        readonly Quads spots;
        int next, nextRocket;
        /// <summary>What comes down in this place: snow or petals. In a box round the camera, where each comes in on one side as it leaves on the other.</summary>
        readonly Vector4[] flakes = new Vector4[Flakes]; // where in the box, 0 to 1, and one more number that makes it differ from the rest
        Vector4 fall, how;
        Color sand;

        public StripFx(Transform root)
        {
            spots = new Quads(root, "Smoke and sparks", Bits + 60 + 2 * Flakes, StripLook.Get("Fx"));
            for (int i = 0; i < Flakes; i++) flakes[i] = new Vector4(Random.value, Random.value, Random.value, Random.value * 0.97f);
            for (int i = 0; i < rockets.Length; i++) rockets[i].Wait = -1f;
        }

        public void Destroy() => spots.Destroy();

        static Vector3 Any => Random.insideUnitSphere;
        static readonly Color Fire = new Color(1f, 0.34f, 0.08f), Hot = new Color(1f, 0.86f, 0.24f), White = new Color(1f, 0.97f, 1f), Soot = new Color(0.34f, 0.27f, 0.46f);

        void Add(Vector3 at, Vector3 going, Color c, float size, float life, float kind, float fall = 9.8f, float drag = 0.5f, float grow = 0f)
        {
            bits[next] = new Bit { At = at, Going = going, Color = c, Size = size, Life = life, Fall = fall, Drag = drag, Grow = grow, Kind = kind + Random.Range(0f, 0.97f) };
            next = (next + 1) % Bits;
        }

        void Puff(Vector3 at, Vector3 going, Color c, float size, float life, float grow, float rise = 0.6f) => Add(at, going, c, size, life, Quads.Smoke, -rise, 1.7f, grow);

        /// <summary>Rubber going up in smoke behind a driven wheel. side: which one, -1 or 1.</summary>
        public void Tyre(Vector3 at, float side, float much) =>
            Puff(at + Any * 0.1f, new Vector3(side * Random.Range(0.4f, 2.4f), Random.Range(0.1f, 0.6f), Random.Range(-3.4f, -0.4f)), White, Random.Range(0.16f, 0.26f), Random.Range(0.5f, 1.0f + 0.4f * much), Random.Range(0.35f, 0.75f));

        /// <summary>An exhaust spits fire. big: 0 to 1.</summary>
        public void Flame(Vector3 at, float speed, float big)
        {
            var along = new Vector3(0f, 0f, speed);
            int n = big > 0.5f ? 4 : 2;
            for (int i = 0; i < n; i++) Add(at + new Vector3(0f, 0f, -0.10f * i), along + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.3f), -Random.Range(0.6f, 2f + 4f * big)), Fire, (0.13f + 0.20f * big) * (1f - 0.18f * i), Random.Range(0.07f, 0.11f + 0.08f * big), Quads.Flame, 0f, 1f, -0.3f);
            if (big > 0.5f) for (int i = 0; i < 5; i++) Add(at, along * 0.92f + Any * 1.8f + Vector3.back * 2f, Hot, Random.Range(0.03f, 0.06f), Random.Range(0.2f, 0.4f), Quads.Star, 4f, 1f);
        }

        /// <summary>A gear that wouldn't go in.</summary>
        public void Grind(Vector3 at, float speed)
        {
            var along = new Vector3(0f, 0f, speed);
            for (int i = 0; i < 16; i++) Add(at + Any * 0.2f, along * Random.Range(0.7f, 0.95f) + Any * 3.4f + Vector3.up * Random.Range(0f, 2.6f), i % 3 == 0 ? Fire : Hot, Random.Range(0.03f, 0.08f), Random.Range(0.3f, 0.7f), Quads.Star, 9f, 0.5f);
            for (int i = 0; i < 4; i++) Puff(at + Any * 0.3f, along * 0.85f + Any, Soot, 0.18f, Random.Range(0.5f, 0.9f), 0.5f);
        }

        /// <summary>A beat without gas.</summary>
        public void Cough(Vector3 at, float speed) { for (int i = 0; i < 2; i++) Puff(at + Any * 0.05f, new Vector3(0f, 0.3f, speed * 0.88f) + Any * 0.5f, Soot, 0.09f, Random.Range(0.35f, 0.6f), 0.35f); }

        /// <summary>Dust that a fast car pulls up off the road, or snow, or whatever lies beside it here.</summary>
        public void Dust(Vector3 at, float speed) => Puff(at, new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(0.1f, 0.5f), speed * 0.35f), sand, 0.10f, Random.Range(0.3f, 0.55f), 0.55f);

        /// <summary>Paper shot up beside the finish.</summary>
        public void Confetti(Vector3 at)
        {
            for (int i = 0; i < 80; i++)
                Add(at + Any * 0.4f, Any * 3.6f + Vector3.up * Random.Range(5f, 11f), Color.HSVToRGB(Random.value < 0.5f ? Random.Range(0.02f, 0.15f) : Random.Range(0.5f, 0.92f), 0.78f, 1f), Random.Range(0.05f, 0.10f), Random.Range(1.8f, 3.4f), Quads.Chip, 4f, 1.4f);
        }

        /// <summary>Goes to another place: Land1, Fall and How in Looks.txt.</summary>
        public void Go(int place)
        {
            fall = StripLook.Colour(place, "Fall"); how = StripLook.Colour(place, "How");
            sand = Color.Lerp(StripLook.Colour(place, "Land1"), Color.white, 0.25f);
        }

        /// <summary>Snow or petals round one camera: call between Begin and End. time: seconds since anything.</summary>
        public void Weather(Vector3 eye, float time)
        {
            if (fall.w <= 0f) return;
            var box = new Vector3(26f, 11f, 30f);
            var corner = eye + new Vector3(-13f, -2f, 1f);
            var color = new Color(fall.x, fall.y, fall.z, 1f);
            float sideways = how.z * time;
            for (int i = 0; i < Flakes * fall.w; i++)
            {
                var f = flakes[i];
                float down = how.y * (0.7f + 0.6f * f.w) * time;
                var at = new Vector3(corner.x + Mathf.Repeat(f.x * box.x + sideways + 0.4f * Mathf.Sin(time * 1.3f + i) - corner.x, box.x), corner.y + Mathf.Repeat(f.y * box.y - down - corner.y, box.y), corner.z + Mathf.Repeat(f.z * box.z - corner.z, box.z));
                if (at.y > 0.02f) spots.Dot(at, how.x * (0.6f + 0.7f * f.y), color, how.w + f.w);
            }
        }

        /// <summary>Fireworks over the horizon ahead, one after the other.</summary>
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
            for (int i = 0; i < 44; i++) Add(r.At, Random.onUnitSphere * Random.Range(11f, 19f), i % 4 == 0 ? Color.white : r.Color, Random.Range(0.6f, 1.2f), Random.Range(0.9f, 1.7f), Quads.Star, 3.4f, 1.1f, -0.2f);
            Add(r.At, Vector3.zero, Fire, 7f, 0.18f, Quads.Flame, 0f, 0f, 14f);
        }

        /// <summary>Light round a lamp that is only there for this picture: call between Begin and End.</summary>
        public void Glow(Vector3 at, float size, Color c, float strength) { c.a = strength; spots.Dot(at, size, c, Quads.Glow); }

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
                float t = Mathf.Clamp01(b.Age / b.Life);
                // Smoke swells at once, and is eaten away in the end. Everything else shrinks.
                bool smoke = b.Kind >= Quads.Smoke && b.Kind < Quads.Star;
                float size = smoke ? b.Size * Mathf.Min(1f, 0.4f + t * 6f) + b.Grow * b.Age : (b.Size + b.Grow * b.Age) * Mathf.Min(1f, (1f - t) * 2.5f);
                var c = b.Color; c.a = smoke ? 1f - 0.95f * t * t * t : 1f;
                if (size > 0.004f) spots.Dot(b.At, size, c, b.Kind);
            }
            spots.End();
        }
    }
}
