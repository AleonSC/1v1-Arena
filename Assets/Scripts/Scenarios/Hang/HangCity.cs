using System.Collections.Generic;
using Hang.Sim;
using UnityEngine;

namespace Hang
{
    /// <summary>
    /// The avenue as it is seen: every block of Avenue once, moved up the avenue as soon as it is behind them. How it is painted is in
    /// HangCity.shader.
    /// </summary>
    public sealed class HangCity
    {
        /// <summary>How many blocks there are to see behind the camera; the rest are ahead.</summary>
        const int Behind = 1;
        const int CarsEach = 12;
        const float Lane = 420f;

        readonly Transform[] blocks = new Transform[Avenue.Blocks];
        readonly List<(Transform At, float X, float Z, float Speed)> cars = new List<(Transform, float, float, float)>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Material paint;

        public HangCity(Transform world, Avenue street, int seed)
        {
            paint = HangLook.Paint("HangCity");
            var dice = new System.Random(seed);
            for (int n = 0; n < blocks.Length; n++) blocks[n] = Put(world, "Block", new Block(street, n, dice).Mesh());
            foreach (string name in new[] { "racer_hotrod", "car_sedan" })
            {
                var car = new Block(); car.Add(HangLook.Thing(name), Vector3.zero, 0f, 1.15f);
                var mesh = car.Mesh();
                for (int i = 0; i < CarsEach; i++)
                {
                    float way = dice.NextDouble() < 0.5 ? 1f : -1f;
                    var t = Put(world, "Car", mesh);
                    t.localRotation = Quaternion.Euler(0f, way > 0f ? 0f : 180f, 0f);
                    cars.Add((t, way * (dice.NextDouble() < 0.5 ? 2.8f : 8f), (float)dice.NextDouble() * Lane, way * (11f + (float)dice.NextDouble() * 4f)));
                }
            }
        }

        public void Destroy() { foreach (var m in meshes) Object.Destroy(m); Object.Destroy(paint); }

        Transform Put(Transform world, string name, Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            if (!meshes.Contains(mesh)) meshes.Add(mesh);
            return go.transform;
        }

        /// <param name="z">Where the camera is.</param>
        public void Update(float z, float now)
        {
            int first = Mathf.FloorToInt((z + 10f) / Avenue.Pitch) - Behind;
            for (int n = first; n < first + Avenue.Blocks; n++) blocks[Avenue.Round(n)].localPosition = new Vector3(0f, 0f, n * Avenue.Pitch);
            foreach (var c in cars) c.At.localPosition = new Vector3(c.X, 0.05f, z - 50f + Mathf.Repeat(c.Z + c.Speed * now - z + 50f, Lane));
        }

        /// <summary>Puts corners together into one mesh.</summary>
        sealed class Block
        {
            readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<Vector4> uv = new List<Vector4>(), more = new List<Vector4>();
            readonly List<int> triangles = new List<int>();
            static readonly float[] stones = { 0.416f, 0.541f, 0.337f, 0.624f };

            public Block() { }

            float Any(System.Random dice) => (float)dice.NextDouble();

            public Block(Avenue street, int number, System.Random dice)
            {
                const float block = Avenue.Block, wide = 260f;
                Quad(new Vector3(wide, 0f, -Avenue.Gap), new Vector3(-wide, 0f, -Avenue.Gap), new Vector3(-wide, 0f, block), new Vector3(wide, 0f, block), Vector3.up, 0.5f, Vector2.zero, 2f, 0f, 0f);
                for (float s = -1f; s < 2f; s += 2f)
                {
                    foreach (var l in street.Row(number, s)) House(l, s, dice);
                    // The rows behind, for the skyline
                    for (int k = 0; k < 3; k++)
                    {
                        float w = 20f + Any(dice) * 14f, z = -6f + k * 27f, x = s * (42f + Any(dice) * 12f + w / 2f), h = 90f + Any(dice) * Any(dice) * 170f, c = stones[dice.Next(4)], seed = Any(dice) * 99f;
                        Box(x - w / 2f, x + w / 2f, 0f, h, z, z + w, c, 1f, seed, 0f, false);
                        if (Any(dice) < 0.6f) Box(x - w / 3f, x + w / 3f, h, h + 8f + Any(dice) * 22f, z + w * 0.17f, z + w * 0.83f, c, 1f, seed, 0f, false);
                    }
                    for (int k = 0; k < 4; k++) Add(HangLook.Thing("street_lamp_classic"), new Vector3(s * (Rules.Half - 3.6f), 0f, 6f + k * 17f), s > 0f ? 180f : 0f, 1.15f);
                }
                if (number % 6 == 3) Add(HangLook.Thing("aircraft_blimp"), new Vector3(-24f, 104f, 40f), 155f, 4f);
            }

            /// <summary>Set back in steps, with piers up the front, and now and then a neon sign, a canopy, a spire or a water tower.</summary>
            void House(in Lot l, float s, System.Random dice)
            {
                const float Deep = 24f;
                float f = s * Rules.Half, stone = stones[Mathf.Min(3, (int)(l.Seed * 4f))], trim = Mathf.Lerp(stone, 0.795f, 0.5f), seed = l.Seed * 99f, middle = (l.From + l.To) / 2f;
                void Bar(float a, float b, float low, float high, float from, float to, float c, float kind, float sort = 0f, float number = 0f) => Box(Mathf.Min(f + s * a, f + s * b), Mathf.Max(f + s * a, f + s * b), low, high, from, to, c, kind, number, sort, true);

                var steps = l.High > Avenue.Tall ? new[] { (0f, l.High * 0.55f), (2.6f, l.High * 0.78f), (5.4f, l.High * 0.93f), (8f, l.High) } : new[] { (0f, l.High * 0.8f), (3f, l.High) };
                float bottom = 0f;
                foreach (var (back, top) in steps)
                {
                    float from = l.From + back * 0.6f, to = l.To - back * 0.6f;
                    Bar(back, Deep - back * 0.5f, bottom, top, from, to, stone, 1f, 0f, seed);
                    Bar(back - 0.35f, Deep - back, top - 0.9f, top + 0.6f, from - 0.2f, to + 0.2f, trim, 5f);
                    int piers = Mathf.Max(2, Mathf.RoundToInt((to - from) / 4.2f));
                    for (int k = 0; k <= piers; k++)
                    {
                        float c = from + (to - from) * k / piers;
                        Bar(back - 0.75f, back + 0.2f, back > 0f ? top * 0.6f : 9f, top + (k % 2 == 1 ? 1.6f : 2.8f), Mathf.Max(from, c - 0.45f), Mathf.Min(to, c + 0.45f), trim, 5f);
                    }
                    if (back == 0f) Bar(-0.9f, 2f, 7.6f, 9f, l.From, l.To, trim, 5f);
                    bottom = top;
                }
                var (inside, roof) = steps[steps.Length - 1];
                if (l.High > 95f)
                {
                    Bar(inside + 6f, inside + 8f, roof, roof + 16f + Any(dice) * 14f, middle - 1f, middle + 1f, trim, 5f);
                    Bar(inside + 4.5f, inside + 9.5f, roof, roof + 6f, middle - 2.5f, middle + 2.5f, trim, 5f);
                }
                if (l.Extra < 0.6f)
                {
                    float z = l.From + 3f + Any(dice) * 4f, y = 14f + Any(dice) * 10f;
                    Bar(-2.5f, -0.8f, y, y + 12f + Any(dice) * 12f, z, z + 0.5f, 0.92f, 6f, 1f, l.Seed * 9f);
                }
                if (l.Extra > 0.55f) Bar(-3.6f, 0f, 5.2f, 6.1f, middle - 4.5f, middle + 4.5f, 0.92f, 6f, 2f);
                Bar(inside + 7f, inside + 12f, roof, roof + 3.2f, middle - 3f, middle + 3f, trim, 5f);
                if (l.High < 80f) Add(HangLook.Thing("street_water_tower"), new Vector3(f + s * (inside + 7f), roof, middle), Any(dice) * 360f, 1.3f);
            }

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float grey, Vector2 size, float kind, float seed, float sort)
            {
                int i = at.Count;
                seed = Mathf.Round(seed * 32f) / 32f; // the shader does the same, so that every pixel has the very same number
                byte g = (byte)(grey * 255f);
                at.Add(a); at.Add(b); at.Add(c); at.Add(d);
                uv.Add(new Vector4(0f, 0f, kind, seed)); uv.Add(new Vector4(size.x, 0f, kind, seed)); uv.Add(new Vector4(size.x, size.y, kind, seed)); uv.Add(new Vector4(0f, size.y, kind, seed));
                for (int k = 0; k < 4; k++) { normals.Add(n); colors.Add(new Color32(g, g, g, 0)); more.Add(new Vector4(sort, 0f, 0f, 0f)); }
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2); triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }

            void Box(float x0, float x1, float y0, float y1, float z0, float z1, float grey, float kind, float seed, float sort, bool under)
            {
                float w = x1 - x0, h = y1 - y0, d = z1 - z0;
                Quad(new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), Vector3.right, grey, new Vector2(d, h), kind, seed, sort);
                Quad(new Vector3(x0, y0, z0), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), Vector3.left, grey, new Vector2(d, h), kind, seed, sort);
                Quad(new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), Vector3.forward, grey, new Vector2(w, h), kind, seed, sort);
                Quad(new Vector3(x1, y0, z0), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), Vector3.back, grey, new Vector2(w, h), kind, seed, sort);
                Quad(new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0), Vector3.up, grey, new Vector2(w, d), 5f, seed, 0f);
                if (under) Quad(new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down, grey, new Vector2(w, d), 5f, seed, 0f);
            }

            public void Add(HangThing t, Vector3 where, float turn, float size)
            {
                int i = at.Count;
                var q = Quaternion.Euler(0f, turn, 0f);
                for (int k = 0; k < t.At.Length; k++) { at.Add(where + q * t.At[k] * size); normals.Add(q * t.Normals[k]); colors.Add(t.Colors[k]); uv.Add(Vector4.zero); more.Add(Vector4.zero); }
                foreach (int k in t.Triangles) triangles.Add(i + k);
            }

            public Mesh Mesh()
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0, uv); m.SetUVs(1, more); m.SetTriangles(triangles, 0);
                m.RecalculateBounds();
                m.UploadMeshData(false);
                return m;
            }
        }
    }
}
