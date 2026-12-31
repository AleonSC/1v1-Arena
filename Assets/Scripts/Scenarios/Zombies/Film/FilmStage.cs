using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieFilming
{
    /// <summary>Everything that is in front of the camera at one moment. FilmPainter draws it.</summary>
    sealed class Stage
    {
        public struct Thing { public int Mesh; public Matrix4x4 At; public Color Tint; public Vector4 Fx; }
        /// <summary>A soft, see-through card that faces the camera, as Haze.shader draws them (here: FilmCard.shader). Mode: 1 glow, 2 smoke, 4 flame, 5 muzzle flash.</summary>
        public struct Card { public int Mode; public Vector3 At; public float Wide, High, Seed, Soft; public Color Colour; }
        public sealed class Lamp
        {
            public Vector3 At, Way = Vector3.down; public Color Colour = Color.white;
            public float Power = 1f, Reach = 20f, Wide = 60f; // Wide: the cone, in degrees. 0: shines all round
            public float Core = 0.5f;                         // how much of the cone is fully lit
            public float Air;                                 // how much of its light is seen in the air
            public bool Shadow; public float Near = 0.3f;
        }

        // ---------------------------------------------------------------- models. They have numbers, so that a film can be thought up away from the main thread

        sealed class Model { public Func<Mesh> How; public Mesh Is; public Vector3 Middle; public float Size; }
        static readonly List<Model> models = new List<Model>();
        static readonly Dictionary<int, int> known = new Dictionary<int, int>();
        static int made;

        public static int Keep(Func<Mesh> how) { models.Add(new Model { How = how }); return models.Count - 1; }
        public static int Keep(ModelBuilder built, string name) => Keep(() => built.Bake(name));
        public static int Of(Shape shape, int variant = 0)
        {
            int key = (int)shape << 8 | variant;
            return known.TryGetValue(key, out int i) ? i : known[key] = Keep(() => ModelShop.MeshFor(shape, (byte)variant));
        }

        public static int Models => models.Count;
        /// <summary>Its mesh, and the ball that is round it. Main thread only.</summary>
        public static Mesh Mesh(int i) => Made(i).Is;
        public static void Ball(int i, out Vector3 middle, out float size) { var m = Made(i); middle = m.Middle; size = m.Size; }
        static Model Made(int i)
        {
            var m = models[i];
            if (m.Is != null) return m;
            m.Is = m.How(); // its how is kept: Unity may have thrown the mesh away by the next match
            var b = m.Is.bounds; m.Middle = b.center; m.Size = b.size.magnitude * 0.5f;
            return m;
        }
        /// <summary>Makes the next few meshes, for so many seconds. True once there are all of them.</summary>
        public static bool Make(float seconds)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (made < models.Count && watch.Elapsed.TotalSeconds < seconds) Made(made++);
            return made >= models.Count;
        }
        /// <summary>This mesh, but only with these of its triangles.</summary>
        public static Mesh Part(Mesh m, string name, List<int> triangles)
        {
            var p = new Mesh { name = name, indexFormat = m.indexFormat };
            p.vertices = m.vertices; p.normals = m.normals; p.colors = m.colors; p.uv = m.uv; p.SetTriangles(triangles, 0); p.RecalculateBounds();
            return p;
        }

        // ---------------------------------------------------------------- what there is to see

        public readonly List<Thing> Things = new List<Thing>();
        public readonly List<Card> Cards = new List<Card>();
        public readonly List<Lamp> Lamps = new List<Lamp>();

        public void Clear() { Things.Clear(); Cards.Clear(); Lamps.Clear(); }

        public void Put(int mesh, Matrix4x4 at, Color? tint = null, float seed = 0f, float blood = 0f) =>
            Things.Add(new Thing { Mesh = mesh, At = at, Tint = tint ?? Color.white, Fx = new Vector4(0f, 0f, blood, seed) });
        public void Put(Shape shape, int variant, Vector3 at, float turn = 0f, Color? tint = null, float seed = 0f, float size = 1f) =>
            Put(Of(shape, variant), Matrix4x4.TRS(at, Quaternion.Euler(0f, turn, 0f), Vector3.one * size), tint, seed);
        public void Glow(Vector3 at, float size, Color c, float soft = 0.3f) => Cards.Add(new Card { Mode = 1, At = at, Wide = size, High = size, Colour = c, Soft = soft });

        // ---------------------------------------------------------------- luck that is the same every time

        public static float Luck(int a, int b = 0) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263 + 974711); h = (h ^ h >> 13) * 1274126177u; h ^= h >> 16; h *= 2246822519u; return ((h ^ h >> 13) & 0xFFFFFF) / 16777216f; } }
        public static float Luck(int a, int b, float from, float to) => from + (to - from) * Luck(a, b);
        /// <summary>Drifts between -1 and 1.</summary>
        public static float Drift(float t, int seed)
        {
            int i = Mathf.FloorToInt(t); float f = t - i; f = f * f * (3f - 2f * f);
            return Mathf.Lerp(Luck(i, seed), Luck(i + 1, seed), f) * 2f - 1f;
        }
        public static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
    }
}
