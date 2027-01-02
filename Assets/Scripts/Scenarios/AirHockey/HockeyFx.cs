using System.Collections.Generic;
using UnityEngine;

namespace Hockey
{
    /// <summary>
    /// Sparks, rings, trails, beams and confetti. All of them are quads in one mesh that is built anew every frame, so any
    /// number costs a single draw. Things that live on by themselves are Bits; the rest is drawn between Begin and End.
    /// </summary>
    public sealed class HockeyFx
    {
        /// <summary>HockeyFx.shader knows the shapes by these numbers.</summary>
        public enum Shape { Spark, Ring, Streak, Beam, Paper }

        struct Bit
        {
            public Shape Shape;
            public Vector3 At, Vel;
            public Color Color;
            public float Age, Life, From, To, Gravity, Drag, Param, Turn, Spin;
        }

        const int Most = 700;
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Vector3> corners = new List<Vector3>();
        readonly List<Vector4> shapes = new List<Vector4>(), colors = new List<Vector4>();
        readonly List<int> order = new List<int>();
        readonly Mesh mesh;
        Vector3 right, up, eye;

        public HockeyFx(Transform root)
        {
            mesh = new Mesh { name = "Sparks", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            var go = new GameObject("Sparks");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = HockeyLook.Fx();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Destroy() => Object.Destroy(mesh);

        // ---------------------------------------------------------------- one frame

        public void Begin(Transform camera)
        {
            right = camera.rotation * Vector3.right; up = camera.rotation * Vector3.up; eye = camera.position;
            corners.Clear(); shapes.Clear(); colors.Clear(); order.Clear();
        }

        public void End(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += dt;
                if (b.Age >= b.Life) { bits[i] = bits[bits.Count - 1]; bits.RemoveAt(bits.Count - 1); continue; }
                b.Vel *= Mathf.Exp(-b.Drag * dt);
                b.Vel.y -= b.Gravity * dt;
                b.At += b.Vel * dt;
                if (b.Gravity > 0f && b.At.y < 0.004f && b.Vel.y < 0f && Mathf.Abs(b.At.x) < 0.7f && Mathf.Abs(b.At.z) < 1.3f) { b.At.y = 0.004f; b.Vel.y *= -0.45f; }
                b.Turn += b.Spin * dt;
                bits[i] = b;
                Draw(b);
            }
            mesh.Clear();
            mesh.SetVertices(corners);
            mesh.SetUVs(0, shapes);
            mesh.SetUVs(1, colors);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
        }

        void Draw(Bit b)
        {
            float t = b.Age / b.Life, out_ = 1f - (1f - t) * (1f - t), size = Mathf.Lerp(b.From, b.To, out_);
            var c = b.Color;
            c.a *= b.Shape == Shape.Paper ? Mathf.Clamp01((1f - t) * 4f) : 1f - t * t;
            switch (b.Shape)
            {
                case Shape.Ring: Flat(b.At, size, Shape.Ring, c, b.Param * (1f + t)); break;
                case Shape.Beam: Beam(b.At, size, b.Param * (0.6f + 0.4f * out_), c); break;
                case Shape.Streak:
                    float v = b.Vel.magnitude;
                    if (v < 0.05f) { Dot(b.At, size, c); break; }
                    Streak(b.At - b.Vel * Mathf.Min(0.035f, 0.10f / v), b.At, size, c);
                    break;
                case Shape.Paper:
                    var way = Quaternion.Euler(b.Turn * 57f, b.Turn * 31f, b.Turn * 43f);
                    Quad(b.At, way * Vector3.right * size, way * Vector3.up * size * 0.6f, Shape.Paper, 0f, c);
                    break;
                default: Dot(b.At, size, c); break;
            }
        }

        // ---------------------------------------------------------------- shapes, for this frame only

        void Corner(Vector3 at, float x, float y, Shape shape, float param, Color c)
        {
            corners.Add(at); shapes.Add(new Vector4(x, y, (float)shape, param)); colors.Add(new Vector4(c.r, c.g, c.b, c.a));
        }

        void Close()
        {
            int n = corners.Count - 4;
            order.Add(n); order.Add(n + 1); order.Add(n + 2); order.Add(n); order.Add(n + 2); order.Add(n + 3);
        }

        /// <summary>Colours may be brighter than 1: strength is multiplied in.</summary>
        public static Color Bright(Color c, float strength) => new Color(c.r * strength, c.g * strength, c.b * strength, c.a);

        void Quad(Vector3 at, Vector3 x, Vector3 y, Shape shape, float param, Color c)
        {
            if (c.a <= 0.002f) return;
            Corner(at - x - y, -1f, -1f, shape, param, c); Corner(at + x - y, 1f, -1f, shape, param, c);
            Corner(at + x + y, 1f, 1f, shape, param, c); Corner(at - x + y, -1f, 1f, shape, param, c);
            Close();
        }

        public void Dot(Vector3 at, float radius, Color c)
        {
            // Pulled towards the camera, and made as much smaller, so that the table doesn't cut it in half.
            var to = eye - at;
            float far = Mathf.Max(to.magnitude, 0.01f), pull = Mathf.Min(radius, far * 0.5f), size = radius * (1f - pull / far);
            Quad(at + to * (pull / far), right * size, up * size, Shape.Spark, 0f, c);
        }

        /// <summary>Lying on the ice.</summary>
        public void Flat(Vector3 at, float radius, Shape shape, Color c, float param = 0.1f) => Quad(at, Vector3.right * radius, Vector3.forward * radius, shape, param, c);
        /// <summary>A pillar of light, standing at a spot and turned to the camera.</summary>
        public void Beam(Vector3 foot, float half, float height, Color c)
        {
            var side = Vector3.Cross(Vector3.up, eye - foot).normalized;
            Quad(foot + Vector3.up * height * 0.5f, side * half, Vector3.up * height * 0.5f, Shape.Beam, 0f, c);
        }

        public void Streak(Vector3 tail, Vector3 head, float width, Color c)
        {
            var along = (head - tail) * 0.5f;
            var mid = (head + tail) * 0.5f;
            var across = Vector3.Cross(along, eye - mid).normalized * width;
            Quad(mid, along, across, Shape.Streak, 1f, c);
        }

        /// <summary>One piece of a trail on the ice. Pieces that share their ends join up without a seam.</summary>
        public void Ribbon(Vector3 a, Vector3 b, Vector3 acrossA, Vector3 acrossB, Color ca, Color cb)
        {
            Corner(a - acrossA, 0f, -1f, Shape.Streak, 0f, ca); Corner(b - acrossB, 0f, -1f, Shape.Streak, 0f, cb);
            Corner(b + acrossB, 0f, 1f, Shape.Streak, 0f, cb); Corner(a + acrossA, 0f, 1f, Shape.Streak, 0f, ca);
            Close();
        }

        // ---------------------------------------------------------------- things that live on

        void Add(Bit b) { if (bits.Count < Most) bits.Add(b); }

        public void Ring(Vector3 at, Color c, float from, float to, float life, float thick = 0.09f) =>
            Add(new Bit { Shape = Shape.Ring, At = at, Color = c, From = from, To = to, Life = life, Param = thick });

        public void Pillar(Vector3 at, Color c, float half, float height, float life) =>
            Add(new Bit { Shape = Shape.Beam, At = at, Color = c, From = half * 1.3f, To = half * 0.5f, Life = life, Param = height });

        public void Flash(Vector3 at, Color c, float size, float life = 0.18f) => Add(new Bit { Shape = Shape.Spark, At = at, Color = c, From = size * 0.5f, To = size, Life = life });

        public void Glow(Vector3 at, Vector3 vel, Color c, float from, float to, float life, float drag = 1.5f) =>
            Add(new Bit { Shape = Shape.Spark, At = at, Vel = vel, Color = c, From = from, To = to, Life = life, Drag = drag });

        /// <summary>Sparks fly round a direction, wider the smaller aim is.</summary>
        public void Sparks(Vector3 at, Vector3 way, float aim, Color c, int count, float speed, float size, float life = 0.45f, float gravity = 4f)
        {
            for (int i = 0; i < count; i++)
            {
                var v = Random.insideUnitSphere;
                v.y = Mathf.Abs(v.y) * 0.7f + 0.15f;
                v = (v + way * aim).normalized * speed * Random.Range(0.35f, 1f);
                Add(new Bit { Shape = Shape.Streak, At = at, Vel = v, Color = c, From = size * Random.Range(0.6f, 1.2f), To = size * 0.3f, Life = life * Random.Range(0.5f, 1f), Gravity = gravity, Drag = 1.2f });
            }
        }

        public void Confetti(Vector3 at, Vector3 way, Color c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var v = Random.insideUnitSphere * 0.9f + way * Random.Range(0.6f, 2.4f) + Vector3.up * Random.Range(1f, 2.9f);
                var paint = i % 3 == 0 ? new Color(1f, 0.85f, 0.35f, 0.9f) : i % 3 == 1 ? new Color(0.9f, 0.9f, 0.95f, 0.85f) : new Color(c.r, c.g, c.b, 0.95f);
                Add(new Bit { Shape = Shape.Paper, At = at, Vel = v, Color = paint, From = 0.011f, To = 0.011f, Life = Random.Range(1.4f, 2.6f), Gravity = 1.7f, Drag = 1.5f, Turn = Random.Range(0f, 6f), Spin = Random.Range(-9f, 9f) });
            }
        }
    }
}
