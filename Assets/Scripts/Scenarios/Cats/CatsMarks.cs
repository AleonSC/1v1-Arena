using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cats
{
    /// <summary>What CatsMark.shader can draw. The numbers are its _Shape.x.</summary>
    public enum Mark { Ring, Puff, Sparkle, Heart, Feather, Drop, Petal }

    /// <summary>Little things that fly about for a moment: dust, drops, feathers, hearts. All of them flat, and turned to whichever camera looks.</summary>
    public sealed class CatsMarks
    {
        const int Most = 260;
        static readonly int colorId = Shader.PropertyToID("_Color"), shapeId = Shader.PropertyToID("_Shape");

        struct Bit { public Mark What; public Vector3 At, Going; public Color Color; public float Size, Grows, Fall, Drag, Age, Life, Turn, Spin; }

        readonly List<Bit> bits = new List<Bit>(Most);
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh quad;
        readonly Material material;

        public CatsMarks()
        {
            material = CatsLook.Get("CatsMark");
            quad = new Mesh
            {
                name = "Mark", vertices = new[] { new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f), new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 }, bounds = new Bounds(Vector3.zero, Vector3.one * 3f),
            };
        }

        public void Drop() => Object.Destroy(quad);

        /// <summary>size: half as wide as it is, in metres. fall: how fast it falls faster; drag: how soon it slows down.</summary>
        public void Add(Mark what, Vector3 at, Vector3 going, Color color, float size, float life, float fall = 0f, float drag = 0f, float grows = 0f, float spin = 0f)
        {
            if (bits.Count >= Most) bits.RemoveAt(0);
            bits.Add(new Bit { What = what, At = at, Going = going, Color = color, Size = size, Life = life * Random.Range(0.8f, 1.2f), Fall = fall, Drag = drag, Grows = grows, Turn = spin == 0f ? 0f : Random.Range(0f, 360f), Spin = spin * Random.Range(-1f, 1f) });
        }

        /// <summary>A lot of them at once, to all sides.</summary>
        public void Burst(Mark what, int count, Vector3 at, float fast, float up, Color color, float size, float life, float fall = 0f, float drag = 0f, float grows = 0f, float spin = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * 2f * Mathf.PI, r = Mathf.Sqrt(Random.value);
                Add(what, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.05f * r), new Vector3(Mathf.Cos(a) * r * fast, up * Random.Range(0.5f, 1.2f), Mathf.Sin(a) * r * fast), color, size * Random.Range(0.7f, 1.3f), life, fall, drag, grows, spin);
            }
        }

        public void Update(float dt)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Age += dt;
                if (b.Age >= b.Life) { bits.RemoveAt(i); continue; }
                b.Going += Vector3.down * (b.Fall * dt);
                b.Going *= Mathf.Exp(-b.Drag * dt);
                b.At += b.Going * dt;
                if (b.At.y < 0.012f && b.Fall > 0f) { b.At.y = 0.012f; b.Going = Vector3.zero; b.Spin = 0f; }
                b.Turn += b.Spin * dt; b.Size += b.Grows * dt;
                bits[i] = b;
            }
        }

        public void Draw(Camera cam)
        {
            var turn = cam.transform.rotation;
            foreach (var b in bits)
            {
                float t = b.Age / b.Life, fade = b.What == Mark.Heart || b.What == Mark.Petal || b.What == Mark.Feather ? Mathf.Clamp01((1f - t) * 4f) : (1f - t) * Mathf.Clamp01(t * 12f + 0.3f);
                fade *= Mathf.Clamp01(((b.At - cam.transform.position).magnitude - 0.35f) * 2.2f); // not right in front of the lens
                if (fade <= 0f) continue;
                block.SetVector(colorId, new Vector4(b.Color.r, b.Color.g, b.Color.b, b.Color.a * fade));
                block.SetVector(shapeId, new Vector4((int)b.What, 0f, 0f, t));
                Graphics.DrawMesh(quad, Matrix4x4.TRS(b.At, turn * Quaternion.Euler(0f, 0f, b.Turn), Vector3.one * b.Size), material, 0, cam, 0, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
            }
        }

        /// <summary>Where a pounce would come down. wind: how far it is wound up; hits: whether something is there.</summary>
        public void Ring(Camera cam, Vector3 at, Color color, float size, float wind, bool hits)
        {
            block.SetVector(colorId, new Vector4(color.r, color.g, color.b, 0.95f));
            block.SetVector(shapeId, new Vector4(0f, wind, hits ? 1f : 0f, 0f));
            Graphics.DrawMesh(quad, Matrix4x4.TRS(at, Quaternion.Euler(90f, 0f, 0f), Vector3.one * size), material, 0, cam, 0, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
    }
}
