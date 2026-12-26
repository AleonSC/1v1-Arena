using Gap.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gap
{
    /// <summary>What flies about: dust, splinters, steam, sparks, the light on the outhouse, and the dots that show where a thing would come down.</summary>
    public sealed class GapFx
    {
        enum Look { Dust = 0, Light = 1, Beam = 2, Dot = 3, Splinter = 4 }

        struct Puff
        {
            public Vector3 At, Going;
            public Color Color;
            public float Size, Grow, Left, Long, Fall, Drag, Seed, Bright, Turn, Spin;
            public Look Look;
        }

        /// <summary>Squares that face the camera, all in one mesh: see GapPuff.shader.</summary>
        sealed class Squares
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
                Shown = GapLook.Light(name, root, mesh, "GapPuff");
            }

            public void Add(Look look, Vector3 p, float wide, float tall, Color c, float seed = 0f, float bright = 1f, float turn = 0f)
            {
                if (used * 4 >= at.Length) return;
                for (int k = 0, v = used * 4; k < 4; k++, v++)
                {
                    at[v] = p;
                    uv[v] = new Vector4((k & 1) * 2f - 1f, (k >> 1) * 2f - 1f, wide, tall);
                    made[v] = new Vector4((float)look, seed, bright, turn);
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

        const int Most = 600, Motes = 50;
        static readonly Color Sand = new Color(0.86f, 0.66f, 0.47f), Steam = new Color(0.95f, 0.95f, 0.95f), Wood = new Color(0.80f, 0.60f, 0.38f);

        readonly Puff[] puffs = new Puff[Most];
        readonly Squares all;
        readonly Squares[] guides = new Squares[2];
        readonly Material through;
        int next;
        float steam, smoke;

        public GapFx(Transform root)
        {
            all = new Squares("Puffs", root, Most + Motes * 2 + 4);
            // Whoever holds a plank would never see what hangs from the far end of it.
            through = new Material(GapLook.Get("GapPuff")) { name = "Guide" };
            through.SetFloat("_Test", (float)CompareFunction.Always);
            for (int i = 0; i < 2; i++) (guides[i] = new Squares("Guide " + (i + 1), root, 500)).Shown.sharedMaterial = through;
        }

        public void Drop() { all.Drop(); foreach (var g in guides) g.Drop(); Object.Destroy(through); }

        /// <summary>Just before a camera draws: nobody sees where the other one is aiming.</summary>
        public void Seen(int viewer) { for (int i = 0; i < 2; i++) guides[i].Shown.enabled = i == viewer; }

        // ---------------------------------------------------------------- puffs

        void Add(Look look, Vector3 p, Vector3 going, float size, float grow, float life, Color c, float fall = 0f, float drag = 0f, float bright = 1f, float spin = 0f) =>
            puffs[next++ % Most] = new Puff { Look = look, At = p, Going = going, Size = size, Grow = grow, Left = life, Long = life, Color = c, Fall = fall, Drag = drag, Seed = Random.value, Bright = bright, Turn = Random.value * 6.3f, Spin = spin };

        static Vector3 Any => Random.insideUnitSphere;

        /// <summary>Dust kicked up off the ground.</summary>
        public void Dust(Vector3 p, float hard, Vector3 way = default)
        {
            for (int i = 0; i < 2 + 9 * hard; i++)
            {
                var off = Geo.Flat(Any).normalized;
                Add(Look.Dust, p + off * (0.1f + 0.3f * hard) + Vector3.up * 0.05f, way * Random.Range(0.1f, 0.5f) + off * Random.Range(0.4f, 0.6f + 2.2f * hard) + Vector3.up * Random.Range(0.1f, 0.4f + 0.7f * hard), Random.Range(0.07f, 0.16f) * (1f + hard), Random.Range(0.3f, 0.7f) * (0.5f + hard), Random.Range(0.6f, 1.7f), UI.Alpha(Sand, Random.Range(0.14f, 0.36f)), -0.05f, 2.6f);
            }
        }

        public void Splinters(Vector3 p, int count, float speed, Color c)
        {
            for (int i = 0; i < count; i++)
                Add(Look.Splinter, p + Any * 0.2f, Any * speed * 0.7f + Vector3.up * Random.Range(0.2f, 1f) * speed, Random.Range(0.006f, 0.016f), Random.Range(0.02f, 0.09f), Random.Range(0.7f, 1.8f), Make.Vary(c, 0.2f), 8f, 0.6f, 1f, Random.Range(-14f, 14f));
        }
        public void Splinters(Vector3 p, int count, float speed) => Splinters(p, count, speed, Wood);

        /// <summary>Stars, as in the comics.</summary>
        public void Knock(Vector3 p, float hard)
        {
            Add(Look.Light, p, Vector3.zero, 0.12f + 0.08f * hard, 0.12f, 0.10f, new Color(1f, 0.88f, 0.66f), 0f, 0f, 0.7f);
            for (int i = 0; i < 5 + 7 * hard; i++) Add(Look.Dot, p, Any * Random.Range(1.5f, 4.5f), Random.Range(0.012f, 0.026f), -0.01f, Random.Range(0.15f, 0.4f), new Color(1f, 0.86f, 0.4f), 3f, 2f, 2f);
        }

        public void Shine(Vector3 p, Color c)
        {
            Add(Look.Light, p, Vector3.zero, 0.4f, 0.4f, 0.4f, c, 0f, 0f, 0.6f);
            for (int i = 0; i < 16; i++) Add(Look.Light, p, Any * 2.2f + Vector3.up * 0.6f, 0.05f, 0f, Random.Range(0.4f, 0.9f), c, 1.2f, 1.5f, 4f);
        }

        // ---------------------------------------------------------------- every frame

        public void Update(GapState s, GapAir air, Vector3[] eyes, float dt)
        {
            // Somebody's car has given up. That's how they got here.
            for (steam += dt * 9f; steam > 1f; steam--)
                Add(Look.Dust, air.Engine + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.2f, 0.2f)), new Vector3(0.35f, 1.1f, 0.1f) + Any * 0.25f, 0.10f, 0.75f, Random.Range(1.4f, 2.8f), UI.Alpha(Steam, 0.26f), -0.05f, 0.4f);
            if (Mathf.Abs(air.PlaneAt) < 4.4f)
                for (smoke += dt * 16f; smoke > 1f; smoke--)
                    Add(Look.Dust, air.Plane + Any * 0.2f, Any * 0.3f, 0.14f, 0.8f, Random.Range(1.5f, 3f), UI.Alpha(new Color(0.75f, 0.72f, 0.70f), 0.22f), 0f, 0.5f);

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
                float age = 1f - p.Left / p.Long;
                if (p.Look == Look.Splinter)
                {
                    float end = Mathf.Clamp01((1f - age) * 5f);
                    all.Add(Look.Splinter, p.At, p.Size * end, p.Grow * end * (0.25f + 0.75f * Mathf.Abs(Mathf.Sin(p.Turn * 0.7f))), p.Color, p.Seed, 1f, p.Turn);
                    continue;
                }
                float size = Mathf.Max(0f, p.Size + p.Grow * (1f - (1f - age) * (1f - age)));
                float fade = p.Look == Look.Dust ? Mathf.Clamp01(age * 10f) * (1f - age) * 1.4f : p.Look == Look.Dot ? Mathf.Clamp01((1f - age) * 4f) : 1f - age;
                all.Add(p.Look, p.At, size, size, UI.Alpha(p.Color, Mathf.Clamp01(p.Color.a * fade)), p.Seed, p.Bright, p.Turn);
            }

            // Heaven itself points it out.
            if (air.Canyon != null && !(s.Men[0].Relieved || s.Men[1].Relieved))
                all.Add(Look.Beam, Geo.Flat(air.Canyon.House) + Vector3.up * 9f, 1.5f, 9f, new Color(1f, 0.86f, 0.55f, 0.32f + 0.05f * Mathf.Sin(s.Time * 1.3f)), 3f, 1f);
            foreach (var e in eyes) Air(e, s.Time);
            all.Send();
        }

        static float Chance(int i, int salt) { uint h = (uint)(i * 73856093 ^ salt * 19349663); h = (h ^ h >> 13) * 1274126177u; return (h >> 8) / 16777216f; }

        /// <summary>Specks of sand in the sun, always the same ones as long as nobody moves.</summary>
        void Air(Vector3 eye, float t)
        {
            const float room = 8f;
            for (int i = 0; i < Motes; i++)
            {
                var p = new Vector3(Chance(i, 11) * room + t * 0.45f, Chance(i, 12) * room + 0.2f * Mathf.Sin(t * 0.7f + i * 2f), Chance(i, 13) * room + t * 0.12f);
                for (int k = 0; k < 3; k++) p[k] = eye[k] + Mathf.Repeat(p[k] - eye[k], room) - room * 0.5f;
                float far = (p - eye).magnitude;
                all.Add(Look.Light, p, 0.011f, 0.011f, new Color(1f, 0.82f, 0.58f, Mathf.Clamp01(far - 0.7f) * Mathf.Clamp01(3.8f - far) * 0.5f), 0f, 1.4f);
            }
        }

        // ---------------------------------------------------------------- where it would come down

        /// <summary>What letting go would do with something long: nothing special, the far end lands on a rock, or it goes into the canyon.</summary>
        public enum Laid { No, Safe, Short }

        /// <summary>The end that points away from whoever holds it, and what is under it.</summary>
        public static Laid Lies(GapState s, int who, Canyon canyon, out Vector3 tip, out float ground)
        {
            var m = s.Men[who];
            var j = s.Load(who);
            tip = Vector3.zero;
            ground = 0f;
            if (j == null || canyon == null || m.Hold != Hold.Ahead || j.Length < 1.9f) return Laid.No;
            Vector3 mid = s.At[m.Held], along = s.Turn[m.Held] * Vector3.forward;
            if (Vector3.Dot(along, Geo.Ahead(m.Yaw)) < 0f) along = -along;
            tip = mid + along * j.Half.z;
            // Only where there is something to bridge.
            if (tip.z < 0.1f || tip.z > canyon.Width && m.At.z > canyon.Width) return Laid.No;
            return GapLand.Under(canyon, tip - along * 0.1f, out ground) && tip.y > ground - 0.25f ? Laid.Safe : Laid.Short;
        }

        public void Guide(GapState s, int who, GapEye eye, Canyon canyon)
        {
            var m = s.Men[who];
            var j = s.Load(who);
            var line = guides[who];
            if (j != null && canyon != null && s.Going)
            {
                if (m.Wind > 0f)
                {
                    Vector3 p = s.At[m.Held], going = m.Going * 0.8f + Hauler.ThrowWay(m.Yaw, m.Pitch) * Hauler.Throws(j, m.Wind);
                    var c = Color.Lerp(new Color(1f, 0.95f, 0.8f), new Color(1f, 0.72f, 0.2f), m.Wind);
                    const float tick = 0.02f, gap = 0.28f;
                    float run = s.Time * 2.2f % 1f * gap, along = 0f, wait = gap;
                    for (int i = 0; i < 150; i++)
                    {
                        var to = p + going * tick;
                        going.y -= Rules.Gravity * tick;
                        float step = (to - p).magnitude;
                        for (; wait < along + step; wait += gap) Dot(line, Vector3.Lerp(p, to, (wait - along) / step) + (to - p).normalized * run, eye, c, 1.2f, Mathf.Clamp01((wait + run - gap) * 1.4f));
                        along += step;
                        p = to;
                        if (p.y < -12f || GapLand.Under(canyon, p, out float y) && p.y < y + 0.1f && p.y > y - 0.6f) { if (p.y > -12f) Ring(line, p, 0.3f, eye, c, s.Time); break; }
                    }
                }
                else
                {
                    // A plumb line from the far end, down to whatever it would lie on.
                    var how = Lies(s, who, canyon, out var tip, out float ground);
                    if (how == Laid.Safe)
                    {
                        var c = new Color(0.5f, 1f, 0.45f);
                        var foot = new Vector3(tip.x, ground + 0.03f, tip.z);
                        for (float y = tip.y - 0.1f; y > foot.y + 0.05f; y -= 0.13f) Dot(line, new Vector3(tip.x, y, tip.z), eye, c, 0.8f);
                        Ring(line, foot, 0.26f, eye, c, s.Time);
                    }
                    else if (how == Laid.Short)
                        for (int i = 0; i < 9; i++) Dot(line, tip - Vector3.up * (0.12f + i * 0.17f + s.Time * 0.6f % 0.17f), eye, new Color(1f, 0.35f, 0.2f), 0.8f, 1f - i / 9f);
                }
            }
            line.Send();
        }

        static void Ring(Squares line, Vector3 at, float wide, GapEye eye, Color c, float time)
        {
            for (int i = 0; i < 20; i++) Dot(line, at + Geo.Ahead(i * 18f + time * 40f) * wide, eye, c, 0.9f);
        }

        /// <summary>One dot, with a dark edge so that it shows up against the sky and the rock alike.</summary>
        static void Dot(Squares line, Vector3 p, GapEye eye, Color c, float big, float seen = 1f)
        {
            float size = (0.010f + 0.0034f * (p - eye.At).magnitude) * big;
            line.Add(Look.Dot, p, size * 1.5f, size * 1.5f, new Color(0.06f, 0.04f, 0.02f, 0.6f * seen));
            line.Add(Look.Dot, p, size, size, UI.Alpha(c, seen), 0f, 1.7f);
        }
    }
}
