using Skate.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Skate
{
    /// <summary>A mesh of loose quads for SkateFx.shader, filled anew for every picture or once for good.</summary>
    public sealed class Quads
    {
        public const float Soft = 0f, Glow = 1f, Chip = 2f, Strip = 3f; // shapes

        readonly Mesh mesh;
        readonly Vector3[] at;
        readonly Color[] color;
        readonly Vector2[] corner, shape;
        readonly int[] tris;
        readonly int most;
        int n, shown;

        public Quads(Transform parent, string name, int most, params Material[] looks)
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
            r.sharedMaterials = looks;
            SkateLook.Plain(r);
        }

        public void Destroy() { if (mesh != null) Object.Destroy(mesh); }

        public void Begin() => n = 0;

        void Corner(int k, Vector3 p, Color c, float u, float v, float size, float kind)
        {
            int i = n * 4 + k;
            at[i] = p; color[i] = c; corner[i] = new Vector2(u, v); shape[i] = new Vector2(size, kind);
        }

        /// <summary>A spot that faces the viewer. Its colour is light if its alpha is 0, and powder if it is 1.</summary>
        public void Dot(Vector3 p, float size, Color c, float kind = Soft)
        {
            if (n >= most) return;
            Corner(0, p, c, -1f, -1f, size, kind); Corner(1, p, c, -1f, 1f, size, kind); Corner(2, p, c, 1f, 1f, size, kind); Corner(3, p, c, 1f, -1f, size, kind);
            n++;
        }

        /// <summary>A flat piece of ribbon: its two sides at each end.</summary>
        public void Band(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color from, Color to)
        {
            if (n >= most) return;
            Corner(0, a, from, -1f, 0f, 1f, Strip); Corner(1, b, from, 1f, 0f, 1f, Strip); Corner(2, c, to, 1f, 0f, 1f, Strip); Corner(3, d, to, -1f, 0f, 1f, Strip);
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

    /// <summary>Chips of ice, thrown snow and water, sparks, the grooves behind the blades, and the glow of a good push.</summary>
    public sealed class SkateFx
    {
        struct Bit { public Vector3 At, Going; public Color Color; public float Size, Grow, Age, Life, Fall, Drag, Kind; }
        struct Cut { public Vector3 At, Side; public float Born, Deep; public bool First, Hot; public Color Color; }
        struct Arc { public Vector3 At, Way; public float Side, Age; public Color Color; }

        const int Bits = 900, Cuts = 220;

        readonly Bit[] bits = new Bit[Bits];
        readonly Cut[][] cuts = new Cut[4][];
        readonly int[] lastCut = new int[4];
        readonly bool[] cutting = new bool[4];
        readonly Arc[] arcs = new Arc[8];
        readonly Quads spots, flat;
        int next, nextArc;
        float time;

        public SkateFx(Transform root)
        {
            spots = new Quads(root, "Powder and light", Bits + 140, SkateLook.Fx(1));
            flat = new Quads(root, "Grooves", Cuts * 4 + 8 * 14 + 320, SkateLook.Fx(0));
            for (int i = 0; i < 4; i++) cuts[i] = new Cut[Cuts];
            for (int i = 0; i < arcs.Length; i++) arcs[i].Age = 9f;
        }

        public void Destroy() { spots.Destroy(); flat.Destroy(); }

        static Vector3 Any => Random.insideUnitSphere;

        void Add(Vector3 at, Vector3 going, Color c, float size, float life, float fall = 9.8f, float drag = 0.5f, float grow = 0f, float kind = Quads.Soft)
        {
            bits[next] = new Bit { At = at, Going = going, Color = c, Size = size, Life = life, Fall = fall, Drag = drag, Grow = grow, Kind = kind };
            next = (next + 1) % Bits;
        }

        static Color White(float a) => new Color(0.62f * a, 0.68f * a, 0.78f * a, a);
        static Color Light(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 0f);

        /// <summary>What a blade throws up as it pushes: away from the way it pushes.</summary>
        public void Chips(Vector3 at, Vector3 way, float strength)
        {
            int n = Mathf.RoundToInt(6 + 14 * strength);
            for (int i = 0; i < n; i++) Add(at + Any * 0.06f, way * Random.Range(0.6f, 2.8f) * strength + Any * 0.7f + Vector3.up * Random.Range(0.4f, 1.9f) * strength, White(0.9f), Random.Range(0.008f, 0.02f), Random.Range(0.25f, 0.6f), 9.8f, 0.4f, 0f, Quads.Chip);
            for (int i = 0; i < n / 3; i++) Add(at + Any * 0.05f, way * Random.Range(0.2f, 1f) * strength + Vector3.up * 0.3f + Any * 0.3f, White(0.16f), 0.08f, Random.Range(0.3f, 0.6f), 0.6f, 2f, 0.5f);
        }

        /// <summary>A push right on the beat: an arc of light on the ice, and sparks.</summary>
        public void Shine(Vector3 at, Vector3 way, float side, Color c, float strength)
        {
            arcs[nextArc] = new Arc { At = at, Way = way, Side = side, Color = c };
            nextArc = (nextArc + 1) % arcs.Length;
            Vector3 out_ = Vector3.Cross(Vector3.up, way) * side;
            for (int i = 0; i < 5 + 9 * strength; i++) Add(at + Vector3.up * 0.03f, out_ * Random.Range(0.3f, 1.8f) + way * Random.Range(-1f, 3f) + Vector3.up * Random.Range(0.5f, 2.4f) + Any * 0.5f, Light(c, 1.0f), Random.Range(0.012f, 0.026f), Random.Range(0.3f, 0.7f), 5f, 0.8f, 0f, Quads.Glow);
        }

        /// <summary>Behind somebody who sprints: call for every bit of it.</summary>
        public void Trail(Vector3 at, Vector3 going, Color c)
        {
            Vector3 p = at + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.05f, 1.3f), Random.Range(-0.35f, 0.35f));
            Add(p, going * Random.Range(0.25f, 0.5f) + Any * 0.3f, Light(c, 0.8f), Random.Range(0.012f, 0.03f), Random.Range(0.35f, 0.75f), 0.4f, 1.8f, 0f, Quads.Glow);
            if (Random.value < 0.4f) Add(new Vector3(p.x, 0.06f, p.z), going * 0.2f + Any * 0.6f + Vector3.up * 0.5f, White(0.2f), 0.1f, Random.Range(0.4f, 0.8f), 0.8f, 2f, 0.5f);
        }

        public void Powder(Vector3 at, Vector3 going, float much)
        {
            for (int i = 0; i < 8 * much; i++) Add(at + Any * 0.2f, going * Random.Range(0.2f, 0.6f) + Any * 1.2f + Vector3.up * Random.Range(0.4f, 1.8f), White(0.26f), Random.Range(0.08f, 0.2f), Random.Range(0.5f, 1.1f), 1.6f, 2.2f, 0.45f);
            for (int i = 0; i < 8 * much; i++) Add(at + Any * 0.15f, going * Random.Range(0.2f, 0.8f) + Any * 1.6f + Vector3.up * Random.Range(0.6f, 2.6f), White(0.9f), Random.Range(0.012f, 0.03f), Random.Range(0.4f, 0.9f), 9.8f, 0.6f);
        }

        /// <summary>The ice gives way.</summary>
        public void Splash(Vector3 at, Vector3 going)
        {
            var water = new Color(0.20f, 0.24f, 0.28f, 0.35f);
            for (int i = 0; i < 46; i++) Add(at + Any * 0.4f, going * Random.Range(0.05f, 0.5f) + Any * 1.4f + Vector3.up * Random.Range(1.2f, 4.6f), water, Random.Range(0.015f, 0.045f), Random.Range(0.5f, 1.1f), 9.8f, 0.3f);
            for (int i = 0; i < 26; i++) Add(at + Any * 0.5f, going * Random.Range(0.1f, 0.5f) + Any * 2f + Vector3.up * Random.Range(1f, 3.4f), White(0.95f), Random.Range(0.03f, 0.075f), Random.Range(0.5f, 1.1f), 9.8f, 0.2f, 0f, Quads.Chip);
            for (int i = 0; i < 8; i++) Add(at + Any * 0.4f, going * 0.15f + Vector3.up * Random.Range(0.4f, 1.2f), White(0.18f), 0.3f, 0.9f, 0.8f, 1.5f, 0.9f);
        }

        public void Sparks(Vector3 at, Color c, int n, float speed)
        {
            for (int i = 0; i < n; i++) Add(at + Any * 0.1f, Any * speed + Vector3.up * speed * 0.5f, Light(c, 1.1f), Random.Range(0.014f, 0.034f), Random.Range(0.4f, 1.0f), 6f, 1f, 0f, Quads.Glow);
        }

        public void Confetti(Vector3 at)
        {
            for (int i = 0; i < 90; i++)
            {
                var c = Color.HSVToRGB(Random.value < 0.5f ? Random.Range(0.02f, 0.14f) : Random.Range(0.5f, 0.62f), 0.75f, 1f); c.a = 1f;
                Add(at + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * 0.4f, Any * 3.4f + Vector3.up * Random.Range(4f, 9f), c, Random.Range(0.025f, 0.05f), Random.Range(1.6f, 3f), 4f, 1.6f, 0f, Quads.Chip);
            }
        }

        /// <summary>A blade on the ice, or in the air. which: 0 to 3. light: what the groove glows with for a moment, if anything.</summary>
        public void Blade(int which, Vector3 at, Vector3 way, bool down, float deep, Color? light = null)
        {
            var mine = cuts[which];
            ref var last = ref mine[lastCut[which]];
            if (!down) { cutting[which] = false; return; }
            if (cutting[which] && (at - last.At).sqrMagnitude < 0.12f) return;
            bool first = !cutting[which] || (at - last.At).sqrMagnitude > 9f;
            var run = first ? way : (at - last.At).normalized;
            lastCut[which] = (lastCut[which] + 1) % Cuts;
            mine[lastCut[which]] = new Cut { At = at, Side = Vector3.Cross(Vector3.up, run), Born = time, Deep = deep, First = first, Hot = light.HasValue, Color = light.GetValueOrDefault() };
            cutting[which] = true;
        }

        /// <summary>Glow that is only there for this picture: call between Begin and End.</summary>
        public void Glow(Vector3 at, float size, Color c, float strength) => spots.Dot(at, size, Light(c, strength), Quads.Glow);

        float Hot(float born) { float k = Mathf.Clamp01(1f - (time - born) / 1.1f); return k * k; }

        public void Begin() => spots.Begin();

        public void End(float dt)
        {
            time += dt;
            for (int i = 0; i < Bits; i++)
            {
                ref var b = ref bits[i];
                if (b.Life <= 0f || b.Age >= b.Life) continue;
                b.Age += dt;
                b.Going *= Mathf.Exp(-b.Drag * dt);
                b.Going.y -= b.Fall * dt;
                b.At += b.Going * dt;
                if (b.At.y < 0.01f) { b.At.y = 0.01f; b.Going = new Vector3(b.Going.x * 0.5f, -b.Going.y * 0.25f, b.Going.z * 0.5f); }
                float k = Mathf.Clamp01((1f - b.Age / b.Life) * 2f);
                spots.Dot(b.At, b.Size + b.Grow * b.Age, b.Color * k, b.Kind);
            }
            spots.End();

            flat.Begin();
            const float lasts = 9f, up = 0.006f;
            for (int w = 0; w < 4; w++)
                for (int k = 0; k < Cuts - 1; k++)
                {
                    int i = (lastCut[w] - k + Cuts) % Cuts, j = (i - 1 + Cuts) % Cuts;
                    ref var a = ref cuts[w][i]; ref var b = ref cuts[w][j];
                    if (a.Deep <= 0f || b.Deep <= 0f || time - b.Born > lasts) break;
                    if (a.First) continue;
                    float wa = 0.006f + 0.016f * a.Deep, wb = 0.006f + 0.016f * b.Deep;
                    flat.Band(a.At - a.Side * wa + Vector3.up * up, a.At + a.Side * wa + Vector3.up * up, b.At + b.Side * wb + Vector3.up * up, b.At - b.Side * wb + Vector3.up * up,
                        White(0.75f * (1f - (time - a.Born) / lasts) * (0.35f + 0.65f * a.Deep)), White(0.75f * Mathf.Max(0f, 1f - (time - b.Born) / lasts) * (0.35f + 0.65f * b.Deep)));
                    if (!a.Hot) continue;
                    // Behind a sprint they glow, broad at first and then gone.
                    float ha = Hot(a.Born), hb = Hot(b.Born), va = 0.012f + 0.045f * ha, vb = 0.012f + 0.045f * hb;
                    if (ha > 0f) flat.Band(a.At - a.Side * va + Vector3.up * up * 1.5f, a.At + a.Side * va + Vector3.up * up * 1.5f, b.At + b.Side * vb + Vector3.up * up * 1.5f, b.At - b.Side * vb + Vector3.up * up * 1.5f, Light(a.Color, 0.95f * ha), Light(a.Color, 0.95f * hb));
                }
            for (int i = 0; i < arcs.Length; i++)
            {
                ref var a = ref arcs[i];
                if (a.Age > 0.7f) continue;
                a.Age += dt;
                // A thin crescent that opens up away from the foot.
                float k = Mathf.Clamp01(a.Age / 0.7f), far = 0.25f + 0.75f * (1f - (1f - k) * (1f - k)), bright = (1f - k) * (1f - k) * 1.1f;
                Vector3 out_ = Vector3.Cross(Vector3.up, a.Way) * a.Side, back = default, front = default;
                for (int q = 0; q <= 12; q++)
                {
                    float t = q / 12f * 2f - 1f, turn = t * 1.25f, thick = 0.035f * (1f - t * t) * (1f - 0.5f * k) + 0.002f;
                    Vector3 ray = out_ * Mathf.Cos(turn) + a.Way * Mathf.Sin(turn);
                    Vector3 p = a.At + Vector3.up * 0.012f + ray * (far - thick) - out_ * 0.2f, r = a.At + Vector3.up * 0.012f + ray * (far + thick) - out_ * 0.2f;
                    if (q > 0) flat.Band(back, front, r, p, Light(a.Color, bright), Light(a.Color, bright));
                    back = p; front = r;
                }
            }
            flat.End();
        }
    }
}
