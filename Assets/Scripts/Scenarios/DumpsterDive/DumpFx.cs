using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>What flies about: dust, scraps of paper, flames, sparks, flies over whatever is buried, and the dots of the aim line.</summary>
    public sealed class DumpFx
    {
        enum Look { Smoke = 0, Light = 1, Flame = 2, Dot = 3, Scrap = 4 }

        struct Puff
        {
            public Vector3 At, Going;
            public Color Color;
            public float Size, Grow, Left, Long, Fall, Drag, Seed, Bright, Turn, Spin;
            public Look Look;
        }

        /// <summary>Squares that face the camera, all in one mesh: see DumpPuff.shader.</summary>
        public sealed class Squares
        {
            public readonly MeshRenderer Shown;
            readonly Mesh mesh;
            readonly Vector3[] at;
            readonly Vector4[] uv, made;
            readonly Color[] colors;
            int used, was;

            public Squares(string name, Transform root, int most)
            {
                at = new Vector3[most * 4]; uv = new Vector4[most * 4]; made = new Vector4[most * 4]; colors = new Color[most * 4];
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                var corners = new int[most * 6];
                for (int i = 0; i < most; i++)
                {
                    int v = i * 4, k = i * 6;
                    corners[k] = v; corners[k + 1] = v + 2; corners[k + 2] = v + 1; corners[k + 3] = v + 1; corners[k + 4] = v + 2; corners[k + 5] = v + 3;
                }
                Send();
                mesh.triangles = corners;
                Shown = DumpLook.Surface(name, root, mesh, "DumpPuff");
            }

            public void Add(int look, Vector3 p, float wide, float tall, Color c, float seed = 0f, float bright = 1f, float turn = 0f)
            {
                if (used * 4 >= at.Length) return;
                for (int k = 0, v = used * 4; k < 4; k++, v++)
                {
                    at[v] = p;
                    uv[v] = new Vector4((k & 1) * 2f - 1f, (k >> 1) * 2f - 1f, wide, tall);
                    made[v] = new Vector4(look, seed, bright, turn);
                    colors[v] = c;
                }
                used++;
            }

            /// <summary>Hands them over, and starts again with none.</summary>
            public void Send()
            {
                for (int v = used * 4; v < was * 4; v++) uv[v] = Vector4.zero;
                was = used; used = 0;
                mesh.vertices = at; mesh.SetUVs(0, uv); mesh.SetUVs(1, made); mesh.colors = colors;
            }

            public void Drop() => Object.Destroy(mesh);
        }

        const int Most = 700, Flies = 7, Motes = 60;
        static readonly Color Dust = new Color(0.62f, 0.54f, 0.43f), Smut = new Color(0.20f, 0.19f, 0.19f);
        static readonly Color[] litter = { new Color(0.85f, 0.82f, 0.74f), new Color(0.66f, 0.52f, 0.36f), new Color(0.45f, 0.58f, 0.60f), new Color(0.62f, 0.32f, 0.28f), new Color(0.2f, 0.2f, 0.22f) };

        readonly Puff[] puffs = new Puff[Most];
        readonly Squares all;
        readonly Squares[] lines = new Squares[2];
        readonly Vector3[] arc = new Vector3[110];
        int next;
        float chimney, flame;

        public DumpFx(Transform root)
        {
            all = new Squares("Puffs", root, Most + Rules.Bananas * Flies + Motes * 2);
            for (int i = 0; i < 2; i++) lines[i] = new Squares("Aim " + (i + 1), root, 1000);
        }

        public void Drop() { all.Drop(); foreach (var l in lines) l.Drop(); }

        /// <summary>Just before a camera draws: nobody sees where the other one is aiming.</summary>
        public void Seen(int viewer) { for (int i = 0; i < 2; i++) lines[i].Shown.enabled = i == viewer; }

        // ---------------------------------------------------------------- puffs

        void Add(Look look, Vector3 p, Vector3 going, float size, float grow, float life, Color c, float fall = 0f, float drag = 0f, float bright = 1f, float spin = 0f) =>
            puffs[next++ % Most] = new Puff { Look = look, At = p, Going = going, Size = size, Grow = grow, Left = life, Long = life, Color = c, Fall = fall, Drag = drag, Seed = Random.value, Bright = bright, Turn = Random.value * 6.3f, Spin = spin };

        static Vector3 Any => Random.insideUnitSphere;

        /// <summary>Dust knocked out of the rubbish.</summary>
        public void Cloud(Vector3 p, float hard, Vector3 way = default)
        {
            for (int i = 0; i < 3 + 9 * hard; i++)
                Add(Look.Smoke, p + Any * (0.15f + 0.25f * hard), way * Random.Range(0.1f, 0.5f) + Any * (0.5f + 1.2f * hard) + Vector3.up * 0.4f, Random.Range(0.1f, 0.2f) * (1f + hard), Random.Range(0.3f, 0.7f) * (0.6f + hard), Random.Range(0.6f, 1.6f), UI.Alpha(Dust, Random.Range(0.12f, 0.32f)), -0.05f, 2.2f);
        }

        /// <summary>Bits of paper and card thrown up.</summary>
        public void Litter(Vector3 p, int count, float speed)
        {
            for (int i = 0; i < count; i++)
                Add(Look.Scrap, p + Any * 0.25f, Any * speed * 0.6f + Vector3.up * Random.Range(0.4f, 1f) * speed, Random.Range(0.012f, 0.04f), 0f, Random.Range(0.8f, 1.9f), litter[Random.Range(0, litter.Length)], 5f, 1.6f, 1f, Random.Range(-9f, 9f));
        }

        /// <summary>Stars, as in the comics.</summary>
        public void Knock(Vector3 p, float hard)
        {
            Add(Look.Light, p, Vector3.zero, 0.12f + 0.08f * hard, 0.12f, 0.10f, new Color(1f, 0.88f, 0.66f), 0f, 0f, 0.7f);
            for (int i = 0; i < 5 + 7 * hard; i++) Add(Look.Dot, p, Any * Random.Range(1.5f, 4.5f), Random.Range(0.012f, 0.026f), -0.01f, Random.Range(0.15f, 0.4f), new Color(1f, 0.86f, 0.4f), 3f, 2f, 2f);
        }

        public void Sparks(Vector3 p, Vector3 way, int count)
        {
            for (int i = 0; i < count; i++) Add(Look.Light, p + Any * 0.2f, way * Random.Range(1f, 5f) + Any * 2f + Vector3.up, Random.Range(0.02f, 0.045f), 0f, Random.Range(0.4f, 1.3f), new Color(1f, 0.62f, 0.22f), 2f, 0.8f, 5f);
        }

        public void Shine(Vector3 p, Color c)
        {
            Add(Look.Light, p, Vector3.zero, 0.4f, 0.4f, 0.4f, c, 0f, 0f, 0.6f);
            for (int i = 0; i < 16; i++) Add(Look.Light, p, Any * 2.2f + Vector3.up * 0.6f, 0.05f, 0f, Random.Range(0.4f, 0.9f), c, 1.2f, 1.5f, 4f);
        }

        // ---------------------------------------------------------------- every frame

        public void Update(DumpState s, DumpAir air, Vector3[] eyes, float dt)
        {
            // The chimney smokes all the time, and more once it's fed.
            for (chimney += dt * (4f + 14f * air.Burning); chimney > 1f; chimney--)
                Add(Look.Smoke, new Vector3(0f, 11.6f, 15.65f) + Any * 0.2f, new Vector3(0.7f, 1.5f + air.Burning, -0.35f) + Any * 0.3f, 0.35f, 1.9f, Random.Range(3.5f, 6f), UI.Alpha(Color.Lerp(new Color(0.42f, 0.40f, 0.38f), Smut, air.Burning), 0.34f), -0.06f, 0.25f);
            if (s.Fire > 0f)
                for (flame += dt * 46f; flame > 1f; flame--)
                {
                    var p = Pit.Mouth + new Vector3(Random.Range(-0.45f, 0.45f), -0.33f, Random.Range(0.1f, 0.5f));
                    Add(Look.Flame, p, new Vector3(0f, 0.5f, -0.5f), Random.Range(0.16f, 0.32f), 0.22f, Random.Range(0.2f, 0.45f), Color.white, 0f, 0f, 1f);
                    if (Random.value < 0.4f) Sparks(p, Vector3.back, 1);
                }

            for (int i = 0; i < Most; i++)
            {
                ref var p = ref puffs[i];
                if (p.Left <= 0f) continue;
                p.Left -= dt;
                p.Going *= Mathf.Exp(-p.Drag * dt);
                p.Going.y -= p.Fall * dt;
                p.At += p.Going * dt;
                p.Turn += p.Spin * dt;
                if (p.Left <= 0f) continue;
                float age = 1f - p.Left / p.Long, size = Mathf.Max(0f, p.Size + p.Grow * (1f - (1f - age) * (1f - age)));
                float fade = p.Look == Look.Smoke ? Mathf.Clamp01(age * 10f) * (1f - age) * 1.4f : p.Look == Look.Scrap || p.Look == Look.Dot ? Mathf.Clamp01((1f - age) * 4f) : 1f - age;
                all.Add((int)p.Look, p.At, size, p.Look == Look.Flame ? size * 2.2f : p.Look == Look.Scrap ? size * (0.3f + 0.7f * Mathf.Abs(Mathf.Sin(p.Turn * 1.7f))) : size, UI.Alpha(p.Color, Mathf.Clamp01(p.Color.a * fade)), p.Seed, p.Bright, p.Look == Look.Flame ? 0f : p.Turn);
            }

            for (int i = 0; i < Rules.Bananas; i++) if (Buzzing(s, i)) Swarm(s.At[i], i, s.Time);
            foreach (var e in eyes) Air(e, s.Time);
            all.Send();
        }

        /// <summary>Flies love bananas: they are over every one that is still in the rubbish.</summary>
        public static bool Buzzing(DumpState s, int banana) => banana < s.Kinds.Length && s.Kinds[banana] == Kind.Banana && !s.Gone[banana] && s.Hand[banana] < 0;

        void Swarm(Vector3 at, int salt, float t)
        {
            float top = Mathf.Max(at.y + 0.45f, DumpLook.Pit.Ground(at) + 0.75f);
            for (int k = 0; k < Flies; k++)
            {
                float a = t * (2.1f + 0.37f * k) * (k % 2 == 0 ? 1f : -1f) + k * 2.4f + salt, b = t * (3.3f + 0.21f * k) + k * 1.7f;
                var p = new Vector3(at.x + Mathf.Sin(a) * (0.22f + 0.05f * k) + 0.10f * Mathf.Sin(b * 2.3f), top + 0.28f * Mathf.Sin(b) + 0.05f * Mathf.Sin(b * 5f), at.z + Mathf.Cos(a) * (0.26f + 0.04f * k) + 0.08f * Mathf.Cos(b * 1.9f));
                all.Add((int)Look.Dot, p, 0.013f, 0.009f, new Color(0.03f, 0.03f, 0.035f, 0.95f), 0f, 1f, b);
            }
        }

        /// <summary>Specks of dust in the sun, always the same ones as long as nobody moves.</summary>
        void Air(Vector3 eye, float t)
        {
            const float room = 7f;
            for (int i = 0; i < Motes; i++)
            {
                var p = new Vector3(DumpJunk.Chance(i, 11) * room + t * 0.12f, DumpJunk.Chance(i, 12) * room - t * 0.03f, DumpJunk.Chance(i, 13) * room + 0.3f * Mathf.Sin(t * 0.4f + i));
                for (int k = 0; k < 3; k++) p[k] = eye[k] + Mathf.Repeat(p[k] - eye[k], room) - room * 0.5f;
                float far = (p - eye).magnitude;
                all.Add((int)Look.Light, p, 0.011f, 0.011f, new Color(1f, 0.86f, 0.62f, Mathf.Clamp01(far - 0.6f) * Mathf.Clamp01(3.4f - far) * 0.55f), 0f, 1.6f);
            }
        }

        // ---------------------------------------------------------------- the aim line

        /// <summary>Dots along the way a throw would go, and a ring where it comes down.</summary>
        public void Aim(DumpState s, int who, DumpEye eye)
        {
            var d = s.Divers[who];
            var line = lines[who];
            if (d.Item >= 0 && d.Item < s.Kinds.Length && d.Wind > 0f && s.Going)
            {
                var j = Junk.Of(s.Kinds[d.Item]);
                int n = DumpSim.Arc(DumpLook.Pit, d.ThrowFrom(j), d.ThrowSpeed(j), j.Size * 0.6f, s.Divers[1 - who], d.At, arc, out bool hits);
                Color c = hits ? new Color(1f, 0.25f, 0.12f) : Color.Lerp(new Color(1f, 0.95f, 0.8f), new Color(1f, 0.78f, 0.2f), d.Wind);
                float run = s.Time * 2.2f % 1f, along = 0f, wait = 0.3f;
                for (int i = 1; i < n; i++)
                {
                    Vector3 a = arc[i - 1], b = arc[i];
                    float step = (b - a).magnitude;
                    for (; wait < along + step; wait += 0.30f)
                    {
                        var p = Vector3.Lerp(a, b, (wait - along) / step) + (b - a).normalized * (run * 0.30f);
                        Dot(line, p, eye, c, 1.25f, Mathf.Clamp01((wait + run * 0.30f - 0.3f) * 1.4f));
                    }
                    along += step;
                }
                var end = arc[n - 1];
                if (hits) { for (int i = 0; i < 20; i++) Dot(line, end + eye.Turn * Geo.Spin(Vector3.forward, i * 18f) * Vector3.up * 0.26f, eye, c, 1.2f); }
                else
                {
                    DumpLook.Pit.Ground(end.x, end.z, out var up);
                    var turn = DumpPose.Aim(Vector3.Cross(up, Vector3.right), up);
                    float wide = 0.20f + j.Size * 0.8f;
                    for (int i = 0; i < 24; i++) Dot(line, end + up * 0.05f + turn * (Geo.Ahead(i * 15f + s.Time * 40f) * wide), eye, c, 1f);
                }
            }
            line.Send();
        }

        /// <summary>One dot, with a dark edge so that it shows up against the sky and the rubbish alike.</summary>
        static void Dot(Squares line, Vector3 p, DumpEye eye, Color c, float big, float seen = 1f)
        {
            float size = (0.010f + 0.0034f * (p - eye.At).magnitude) * big;
            line.Add((int)Look.Dot, p, size * 1.5f, size * 1.5f, new Color(0.06f, 0.04f, 0.02f, 0.6f * seen));
            line.Add((int)Look.Dot, p, size, size, UI.Alpha(c, seen), 0f, 1.7f);
        }
    }
}
