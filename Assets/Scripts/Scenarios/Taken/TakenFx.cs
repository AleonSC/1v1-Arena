using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abduction
{
    /// <summary>
    /// Puffs, sparks, splinters and rays, drawn as a comic would (Resources/Taken/TakenBits.shader). All of them are one mesh, written
    /// anew every frame; the shader turns them to whoever looks, so both players can.
    /// </summary>
    public sealed class TakenFx
    {
        public enum Shape { Puff, Spark, Chip, Streak, Ring, Flash, Orb, Light }

        struct Bit { public Shape Shape; public Vector3 At, Go, Long; public Color32 Color; public float Age, Life, From, To, Drag, Fall, Turn, Spin, Odd, Heat; }

        const int Most = 900;
        readonly List<Bit> bits = new List<Bit>(Most);
        readonly List<Vector3> at = new List<Vector3>(Most * 4), long_ = new List<Vector3>(Most * 4);
        readonly List<Vector4> what = new List<Vector4>(Most * 4);
        readonly List<Vector2> corner = new List<Vector2>(Most * 4), more = new List<Vector2>(Most * 4);
        readonly List<Color32> paint = new List<Color32>(Most * 4);
        readonly List<int> faces = new List<int>(Most * 6);
        readonly Mesh mesh;
        readonly MeshRenderer all;

        public TakenFx(Transform root)
        {
            mesh = new Mesh { name = "Bits", bounds = new Bounds(Vector3.zero, Vector3.one * 900f) };
            mesh.MarkDynamic();
            all = TakenLook.Surface("Bits", root, mesh, TakenLook.Get("TakenBits"));
        }

        public void Drop() => Object.Destroy(mesh);

        void Add(Bit b) { b.Odd = Random.value; if (bits.Count < Most) bits.Add(b); else bits[Random.Range(0, Most)] = b; }

        /// <summary>Smoke or dust. Sizes are how wide it is, first and last.</summary>
        public void Puff(Vector3 p, Color c, float from, float to, float life, Vector3 go, float drag = 1f) =>
            Add(new Bit { Shape = Shape.Puff, At = p, Color = c, From = from, To = to, Life = life, Go = go, Drag = drag, Turn = Random.Range(-0.5f, 0.5f), Spin = Random.Range(-0.4f, 0.4f), Heat = 0.2f });

        /// <summary>A handful of sparks that fly off every way.</summary>
        public void Sparks(Vector3 p, Color c, int count, float speed, float size, float life = 0.5f, float fall = 9f)
        {
            for (int i = 0; i < count; i++) Add(new Bit { Shape = Shape.Spark, At = p, Color = c, From = size * Random.Range(0.8f, 1.8f), To = 0f, Life = life * Random.Range(0.6f, 1.2f), Go = Random.insideUnitSphere * speed * 1.4f, Fall = fall * 0.6f, Drag = 1.5f, Turn = Random.value * 3f, Spin = Random.Range(-6f, 6f), Heat = 0.9f });
        }

        /// <summary>One small light, that rises or drifts.</summary>
        public void Ember(Vector3 p, Color c, float size, float life, Vector3 go, float fall = 0f) => Add(new Bit { Shape = Shape.Light, At = p, Color = c, From = size, To = 0f, Life = life, Go = go, Fall = fall, Heat = 0.6f });

        /// <summary>A splinter or a straw.</summary>
        public void Chip(Vector3 p, Color c, float size, Vector3 go, float life, float spin) => Add(new Bit { Shape = Shape.Chip, At = p, Color = c, From = size, To = size * 0.6f, Life = life, Go = go, Fall = 9f, Drag = 0.4f, Turn = Random.value * 6.3f, Spin = spin, Heat = 0.15f });

        public void Streak(Vector3 a, Vector3 b, Color c, float wide, float life) => Add(new Bit { Shape = Shape.Streak, At = (a + b) * 0.5f, Long = (b - a) * 0.5f, Color = c, From = wide * 2f, To = 0f, Life = life, Heat = 0.9f });

        public void Ring(Vector3 p, Color c, float from, float to, float life = 0.35f) => Add(new Bit { Shape = Shape.Ring, At = p, Color = c, From = from * 2f, To = to * 2f, Life = life, Heat = 0.7f });

        /// <summary>A star with points, for a moment.</summary>
        public void Flash(Vector3 p, Color c, float size, float life = 0.12f) => Add(new Bit { Shape = Shape.Flash, At = p, Color = c, From = size, To = size * 1.25f, Life = life, Turn = Random.value * 6.3f, Heat = 1f });

        /// <summary>The alien's ray on its way: only for this frame.</summary>
        public void Orb(Vector3 p, Color c, float size) => Add(new Bit { Shape = Shape.Orb, At = p, Color = c, From = size, To = size, Life = -1f, Heat = 1f });
        public void Light(Vector3 p, Color c, float size) => Add(new Bit { Shape = Shape.Light, At = p, Color = c, From = size, To = size, Life = -1f, Heat = 1f });

        /// <summary>Moves them all on, and writes them down for the cameras.</summary>
        public void Update(float dt)
        {
            at.Clear(); long_.Clear(); what.Clear(); corner.Clear(); more.Clear(); paint.Clear(); faces.Clear();
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                bool once = b.Life < 0f;
                b.Age += dt;
                if (!once && b.Age >= b.Life) { bits[i] = bits[bits.Count - 1]; bits.RemoveAt(bits.Count - 1); continue; }
                float t = once ? 0f : b.Age / b.Life;
                b.Go *= Mathf.Exp(-b.Drag * dt); b.Go.y -= b.Fall * dt;
                b.At += b.Go * dt; b.Turn += b.Spin * dt;
                if (b.Shape == Shape.Chip && b.At.y < 0.03f) { b.At.y = 0.03f; b.Go = Vector3.zero; b.Spin = 0f; }
                bits[i] = b;
                // Smoke swells at once, and then slowly; what shines goes out at the end.
                float grown = b.Shape == Shape.Puff || b.Shape == Shape.Ring ? 1f - (1f - t) * (1f - t) : b.Shape == Shape.Chip ? 0f : t * t;
                float size = Mathf.Lerp(b.From, b.To, grown) * 0.5f;
                if (size <= 0.0005f) { if (once) Remove(i); continue; }
                int first = at.Count;
                for (int k = 0; k < 4; k++)
                {
                    at.Add(b.At); long_.Add(b.Long); corner.Add(new Vector2(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f)); more.Add(new Vector2(size, b.Turn));
                    what.Add(new Vector4((int)b.Shape, t, b.Odd, b.Heat)); paint.Add(b.Color);
                }
                faces.Add(first); faces.Add(first + 2); faces.Add(first + 1); faces.Add(first); faces.Add(first + 3); faces.Add(first + 2);
                if (once) Remove(i);
            }
            mesh.Clear();
            all.enabled = at.Count > 0;
            if (at.Count == 0) return;
            mesh.SetVertices(at); mesh.SetNormals(long_); mesh.SetTangents(what); mesh.SetUVs(0, corner); mesh.SetUVs(1, more); mesh.SetColors(paint); mesh.SetTriangles(faces, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 900f); // somewhere in it, there's always one to be seen
        }

        void Remove(int i) { bits[i] = bits[bits.Count - 1]; bits.RemoveAt(bits.Count - 1); }
    }
}
