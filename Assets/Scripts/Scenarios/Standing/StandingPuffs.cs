using System.Collections.Generic;
using UnityEngine;

namespace Standing
{
    /// <summary>Smoke, dust and blood; fire, sparks and tracers; bullet holes and burns. Soft cards that face the camera, or lie on a wall.</summary>
    public sealed class StandingPuffs
    {
        public struct Puff
        {
            public Vector3 At, Speed, Color;
            public float Age, Life, From, To, Thick, Fall, Drag, Turn, Spin, Tall, Fade, Power;
            /// <summary>What it is, when it isn't plain smoke or a plain glow: see StandingSmoke.shader.</summary>
            public float Kind;
            internal float Far;
        }

        struct Mark { public Vector3 At, A, B; public bool Burn; }
        struct Trace { public Vector3 From, Way; public float Long, Left, Full; }

        public const float Fire = 6f, Star = 7f;
        const int Smokes = 620, Glows = 420, Holes = 170, Burns = 16, Traces = 22;

        readonly List<Puff> smoke = new List<Puff>(Smokes), glow = new List<Puff>(Glows);
        readonly Mark[] holes = new Mark[Holes], burns = new Mark[Burns];
        readonly Trace[] traces = new Trace[Traces];
        int hole, burn, trace;
        readonly Material dull, bright;
        readonly Mesh dullMesh = Fresh("Smoke"), brightMesh = Fresh("Glow");
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<int> triangles = new List<int>();
        Vector3 eye, right, up;

        static Mesh Fresh(string name) { var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.MarkDynamic(); return m; }

        public StandingPuffs(Transform parent, Material dull)
        {
            this.dull = dull; bright = StandingLook.Paint("StandingGlow");
            StandingLook.Put(parent, "Smoke", dullMesh, dull, false); StandingLook.Put(parent, "Glow", brightMesh, bright, false);
        }

        public void Destroy() { Object.Destroy(dull); Object.Destroy(bright); Object.Destroy(dullMesh); Object.Destroy(brightMesh); }

        public void Clear()
        {
            smoke.Clear(); glow.Clear(); hole = burn = 0;
            for (int i = 0; i < Traces; i++) traces[i].Left = 0f;
        }

        public static Puff New(Vector3 at, Vector3 speed, Vector3 color, float life, float from, float to, float thick) =>
            new Puff { At = at, Speed = speed, Color = color, Life = life, From = from, To = to, Thick = thick, Drag = 1f, Turn = Random.value * 6.28f, Tall = 1f, Fade = 0.01f, Power = 1f };

        public void Smoke(in Puff p) { if (smoke.Count >= Smokes) smoke.RemoveAt(0); smoke.Add(p); }
        public void Glow(in Puff p) { if (glow.Count >= Glows) glow.RemoveAt(0); glow.Add(p); }

        /// <param name="least">How long it is there at least.</param>
        public void Tracer(Vector3 from, Vector3 to, float least = 0f)
        {
            float l = (to - from).magnitude;
            if (l < 2.5f) return;
            float life = Mathf.Max(least, Mathf.Min(0.13f, 0.035f + l / 420f));
            traces[trace++ % Traces] = new Trace { From = from, Way = (to - from) / l, Long = l, Left = life, Full = life };
        }

        /// <summary>What a bullet or a grenade leaves on whatever faces n.</summary>
        public void Hole(Vector3 at, Vector3 n, float size, bool burnt = false)
        {
            Vector3 a = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(n, a);
            float t = Random.value * 6f, c = Mathf.Cos(t) * size / 2f, s = Mathf.Sin(t) * size / 2f;
            var m = new Mark { At = at + n * 0.012f, A = a * c + b * s, B = b * c - a * s, Burn = burnt };
            if (burnt) burns[burn++ % Burns] = m; else holes[hole++ % Holes] = m;
        }

        // ---------------------------------------------------------------- drawing

        void Card(Vector3 p, Vector3 a, Vector3 b, Vector3 color, float alpha, float kind)
        {
            int i = at.Count;
            float far = (p - eye).magnitude;
            at.Add(p - a - b); at.Add(p + a - b); at.Add(p + a + b); at.Add(p - a + b);
            var c = new Color(color.x * 0.25f, color.y * 0.25f, color.z * 0.25f, Mathf.Clamp01(alpha));
            colors.Add(c); colors.Add(c); colors.Add(c); colors.Add(c);
            uv.Add(new Vector4(0f, 0f, far, kind)); uv.Add(new Vector4(1f, 0f, far, kind)); uv.Add(new Vector4(1f, 1f, far, kind)); uv.Add(new Vector4(0f, 1f, far, kind));
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2); triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        void Line(Vector3 a, Vector3 b, float wide, Vector3 color, float alpha, float kind = 4f) => Card((a + b) / 2f, (b - a) / 2f, Vector3.Cross(b - a, a - eye).normalized * wide, color, alpha, kind);

        void Pour(Mesh m)
        {
            m.Clear();
            m.SetVertices(at); m.SetColors(colors); m.SetUVs(0, uv); m.SetTriangles(triangles, 0);
            m.bounds = new Bounds(eye, Vector3.one * 1000f);
            at.Clear(); colors.Clear(); uv.Clear(); triangles.Clear();
        }

        void Move(List<Puff> all, float dt)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if ((p.Age += dt) >= p.Life) continue;
                float d = Mathf.Exp(-p.Drag * dt);
                p.Speed = new Vector3(p.Speed.x * d, p.Speed.y * d - p.Fall * dt, p.Speed.z * d);
                p.At += p.Speed * dt; p.Turn += p.Spin * dt;
                if (p.Fall > 0f && p.At.y < 0.03f) { p.At.y = 0.03f; p.Speed = new Vector3(p.Speed.x * 0.6f, p.Speed.y * -0.3f, p.Speed.z * 0.6f); }
                p.Far = (p.At - eye).sqrMagnitude;
                all[n++] = p;
            }
            all.RemoveRange(n, all.Count - n);
        }

        void Cards(List<Puff> all, float kind)
        {
            foreach (var p in all)
            {
                float u = p.Age / p.Life, e = 1f - (1f - u) * (1f - u), size = Mathf.Lerp(p.From, p.To, e) / 2f, c = Mathf.Cos(p.Turn) * size, s = Mathf.Sin(p.Turn) * size;
                Card(p.At, right * c + up * s, (up * c - right * s) * p.Tall, p.Kind == Fire ? p.Color * (1f - u * u) : p.Color, p.Thick * Mathf.Min(1f, p.Age / p.Fade) * Mathf.Pow(1f - u, p.Power), p.Kind > 0f ? p.Kind : kind); // fire cools down
            }
        }

        /// <param name="arc">Where a grenade would fly, as dots, or null. The last one is where it comes down.</param>
        /// <param name="ropes">From where to where a line hangs.</param>
        public void Draw(Transform camera, float dt, List<Vector3> arc, List<(Vector3 A, Vector3 B)> ropes)
        {
            eye = camera.position; right = camera.right; up = camera.up;
            Move(smoke, dt); Move(glow, dt);
            smoke.Sort((a, b) => b.Far.CompareTo(a.Far));

            for (int i = Mathf.Max(0, burn - Burns); i < burn; i++) { var m = burns[i % Burns]; Card(m.At, m.A, m.B, Vector3.zero, 1f, 3f); }
            for (int i = Mathf.Max(0, hole - Holes); i < hole; i++) { var m = holes[i % Holes]; Card(m.At, m.A, m.B, Vector3.zero, 1f, 2f); }
            foreach (var (a, b) in ropes) Line(Vector3.MoveTowards(a, b, Mathf.Max(0f, 1.6f - (a - eye).magnitude)), b, 0.019f, /* not right in front of the lens */ new Vector3(0.06f, 0.047f, 0.033f), 1f);
            Cards(smoke, 0f);
            Pour(dullMesh);

            Cards(glow, 1f);
            for (int i = 0; i < Traces; i++)
            {
                if (traces[i].Left <= 0f) continue;
                var t = traces[i];
                float u = 1f - t.Left / t.Full, a = Mathf.Max(0f, u * 1.25f - 0.25f) * t.Long, b = Mathf.Min(1f, u * 1.25f) * t.Long;
                Line(t.From + t.Way * a, t.From + t.Way * Mathf.Max(b, a + 0.01f), 0.02f + 0.0009f * (t.From - eye).magnitude, new Vector3(3.2f, 1.7f, 0.6f), 1f, 8f);
                traces[i].Left -= dt;
            }
            if (arc != null)
            {
                for (int i = 0; i + 1 < arc.Count; i++) { float r = 0.03f + 0.002f * (arc[i] - eye).magnitude; Card(arc[i], right * r, up * r, new Vector3(1.1f, 0.95f, 0.75f), 0.75f, 1f); }
                var end = arc[arc.Count - 1] + Vector3.up * 0.03f;
                for (int i = 0; i < 20; i++)
                {
                    float a = i * Mathf.PI / 10f, b = (i + 1) * Mathf.PI / 10f;
                    Line(end + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.27f, end + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 0.27f, 0.03f, new Vector3(1.1f, 0.95f, 0.75f), 0.75f);
                }
            }
            Pour(brightMesh);
        }
    }
}
