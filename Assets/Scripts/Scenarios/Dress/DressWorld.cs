using System.Collections.Generic;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// The place: a stage of glass in a digital void. Round it stand giants made of points, readings and cubes float by, and below lies a sea
    /// of data. The floor mirrors whoever fights on it, and answers every blow.
    /// </summary>
    public sealed class DressWorld
    {
        static readonly int now = Shader.PropertyToID("_DressNow"), rims = Shader.PropertyToID("_DressRims"), ringsId = Shader.PropertyToID("_Rings"), ringGlow = Shader.PropertyToID("_RingGlow"), whoId = Shader.PropertyToID("_Who"), whoGlow = Shader.PropertyToID("_WhoGlow");
        const float Wide = 14.4f, Deep = 9f;

        readonly List<Object> made = new List<Object>();
        readonly Material floor;
        readonly Transform sun, sky;
        readonly Vector4[] rings = new Vector4[6], glows = new Vector4[6], stand = new Vector4[2], stands = new Vector4[2], grazes = new Vector4[2];
        int ring;

        /// <summary>Everything made of light; and the same in the floor.</summary>
        public readonly Material Air, Below;

        // While a mesh is put together
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector4> uv = new List<Vector4>(), more = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        public DressWorld(Transform parent)
        {
            var luck = new System.Random(77);
            float R() => (float)luck.NextDouble();
            for (int i = 0; i < 6; i++) rings[i] = new Vector4(0f, 0f, 99f, 0f);
            sun = Make.Sun(parent, new Color(0.87f, 0.91f, 1f), 1f, new Vector3(50f, 0f, 0f)).transform;
            Lamps();

            Material Paint(string name) { var m = DressLook.Paint(name); made.Add(m); return m; }
            Air = Paint("DressGlow"); Below = Paint("DressGlow");
            Below.SetFloat("_Flip", -1f); Air.SetFloat("_Flip", 1f);
            Below.renderQueue = 2006; // after the two of them in the floor, before the glass
            foreach (var m in new[] { Air, Below }) m.SetTexture("_MainTex", DressLook.Picture("panes"));
            floor = Paint("DressFloor");
            floor.SetTexture("_MainTex", DressLook.Picture("floor"));

            // The void, as a box round the camera, and what the floor mirrors of it
            Box(Vector3.zero, Vector3.one * 200f, 0f);
            sky = DressLook.Put(parent, "Void", Done("Void"), Paint("DressSky")).transform;
            var mirror = Paint("DressSky");
            mirror.SetFloat("_Flip", -1f);
            mirror.renderQueue = 2002;
            Ground();
            var ground = Done("Stage");
            DressLook.Put(parent, "Void in the floor", ground, mirror);
            DressLook.Put(parent, "Floor", ground, floor);
            Box(new Vector3(0f, -0.256f, 0f), new Vector3(Wide, 0.5f, Deep), 0f);
            Box(new Vector3(0f, -0.03f, 0f), new Vector3(Wide + 0.06f, 0.03f, Deep + 0.06f), 1.6f);
            Box(new Vector3(0f, -0.47f, 0f), new Vector3(Wide + 0.06f, 0.03f, Deep + 0.06f), 0.5f);
            DressLook.Put(parent, "Base", Done("Base"), Paint("DressBase"));

            // The giants, and the sea
            var shine = System.Array.ConvertAll(DressLook.Robes, r => Shade(DressLook.Light(r.Glow)));
            foreach (var g in DressLook.Giants) Point(g, shine[(int)g.w], g.w - Mathf.Floor(g.w), 1f);
            for (int i = 0; i < 26000; i++)
            {
                float a = R() * Mathf.PI * 2f, d = 7f + 130f * Mathf.Pow(R(), 1.5f), x = Mathf.Round(Mathf.Cos(a) * d * 1.15f / 0.55f) * 0.55f, z = Mathf.Round(Mathf.Sin(a) * d / 0.55f) * 0.55f, any = R();
                if (Mathf.Abs(x) < 8.2f && Mathf.Abs(z) < 5.2f) continue;
                int Side(float v) => Mathf.Min(3, (int)(Mathf.Clamp01(v / 80f) * 4f));
                Point(new Vector3(x, 0f, z), Color.Lerp(shine[Side(x + 40f)], shine[Side(x + 52f)], 0.5f), any, 0f);
            }
            DressLook.Put(parent, "Giants and sea", Done("Giants and sea"), Air);

            // Readings and cubes
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * Mathf.PI * 2f + R() * 0.2f, d = 13f + R() * 14f, w = 3f + R() * 5f, any = R();
                int k = (int)(Mathf.Clamp01((Mathf.Cos(a) * d + 24f) / 48f) * 3.99f);
                var p = new Vector3(Mathf.Cos(a) * d * 1.15f, 1.5f + R() * 7.5f, Mathf.Sin(a) * d);
                var turn = Quaternion.LookRotation(p - new Vector3(0f, p.y * 0.6f + 1f, 0f));
                Vector3 x = turn * Vector3.right * (w / 2f), y = turn * Vector3.up * (w * 0.35f);
                float u = k % 2 * 0.5f, v = k < 2 ? 0.5f : 0f;
                Quad(p - x - y, p + x - y, p + x + y, p - x + y, shine[k], new Vector4(u, v, any, 2f), 0.5f);
            }
            for (int i = 0; i < 70; i++)
            {
                float a = R() * 6.283f, d = 9.5f + R() * 22f, s = R(), any = R();
                var where = new Vector4(Mathf.Cos(a) * d * 1.2f, -2f + R() * 12f, Mathf.Sin(a) * d, 0.12f + s * s * s * 1.1f);
                int first = at.Count;
                foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    Vector3 x = new Vector3(n.y, n.z, n.x) * 0.5f, y = Vector3.Cross(n, x), c = n * 0.5f;
                    Quad(c - x - y, c + x - y, c + x + y, c - x + y, new Color32(255, 255, 255, 255), new Vector4(0f, 0f, any, 3f), 1f);
                }
                for (int k = first; k < at.Count; k++) more[k] = where;
            }
            var floating = Done("Floating");
            DressLook.Put(parent, "Floating", floating, Air);
            DressLook.Put(parent, "Floating in the floor", floating, Below);
        }

        public void Destroy() { foreach (var o in made) Object.Destroy(o); }

        static Color32 Shade(Vector3 c) => new Color(c.x, c.y, c.z);

        // ---------------------------------------------------------------- shapes

        void Corner(Vector3 p, Color32 c, Vector4 where) { at.Add(p); normals.Add(Vector3.up); colors.Add(c); uv.Add(where); more.Add(Vector4.zero); }
        void Two(int i) { triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 1); triangles.Add(i); triangles.Add(i + 3); triangles.Add(i + 2); }

        /// <param name="wide">How much of the picture it takes up each way.</param>
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color, Vector4 where, float wide)
        {
            int i = at.Count;
            Corner(a, color, where); Corner(b, color, where + new Vector4(wide, 0f, 0f, 0f)); Corner(c, color, where + new Vector4(wide, wide, 0f, 0f)); Corner(d, color, where + new Vector4(0f, wide, 0f, 0f));
            Two(i);
        }

        void Point(Vector3 p, Color32 color, float any, float kind) => Quad(p, p, p, p, color, new Vector4(0f, 0f, any, kind), 1f);

        void Ground()
        {
            const float x = Wide / 2f, z = Deep / 2f;
            Quad(new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z), new Color32(255, 255, 255, 255), Vector4.zero, 1f);
        }

        /// <param name="bright">0: metal.</param>
        void Box(Vector3 middle, Vector3 size, float bright)
        {
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                if (n == Vector3.up && size.y < 1f) continue; // the glass is there
                Vector3 x = new Vector3(n.y, n.z, n.x), y = Vector3.Cross(n, x);
                Vector3 Of(float a, float b) { var v = n + x * a + y * b; return middle + new Vector3(v.x * size.x, v.y * size.y, v.z * size.z) * 0.5f; }
                int i = at.Count;
                foreach (var p in new[] { Of(-1f, -1f), Of(1f, -1f), Of(1f, 1f), Of(-1f, 1f) }) { Corner(p, new Color32(255, 255, 255, 255), new Vector4(bright, 0f, 0f, 0f)); normals[normals.Count - 1] = n; }
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        }

        Mesh Done(string name)
        {
            var m = DressLook.New(name);
            m.SetVertices(at); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0, uv); m.SetUVs(1, more); m.SetTriangles(triangles, 0);
            m.bounds = DressLook.Everywhere;
            m.UploadMeshData(true);
            at.Clear(); normals.Clear(); uv.Clear(); more.Clear(); colors.Clear(); triangles.Clear();
            made.Add(m);
            return m;
        }

        /// <summary>The sheets of light that chrome and cloth mirror.</summary>
        static void Lamps()
        {
            var all = new[]
            {
                (new Vector3(-8f, 3f, -6f), 3f, 8f, new Color(0.145f, 0.878f, 0.627f), 3.2f), (new Vector3(8f, 3f, -6f), 3f, 8f, new Color(0.753f, 0.302f, 1f), 4f),
                (new Vector3(-9f, 3f, 5f), 2.5f, 7f, new Color(0.18f, 0.659f, 1f), 4f), (new Vector3(9f, 3f, 5f), 2.5f, 7f, new Color(1f, 0.604f, 0.227f), 2.6f),
                (new Vector3(0f, 9f, 0.01f), 7f, 3f, new Color(0.875f, 0.918f, 1f), 5.5f), (new Vector3(0f, 4f, 10f), 1.2f, 7f, Color.white, 3.6f), (new Vector3(0f, 4f, -10f), 1.2f, 7f, new Color(0.624f, 0.839f, 1f), 3f),
            };
            Vector4[] where = new Vector4[7], wide = new Vector4[7], tall = new Vector4[7], light = new Vector4[7];
            for (int i = 0; i < 7; i++)
            {
                var (p, w, h, color, strong) = all[i];
                var turn = Quaternion.LookRotation(Vector3.up - p);
                float far = p.magnitude;
                where[i] = p; where[i].w = w * h * Mathf.Max(0.2f, Vector3.Dot(turn * Vector3.forward, -p / far)) / (far * far) / Mathf.PI;
                wide[i] = turn * Vector3.right * (2f / w); tall[i] = turn * Vector3.up * (2f / h);
                light[i] = DressLook.Light(color) * strong;
            }
            Shader.SetGlobalVectorArray("_DressAt", where); Shader.SetGlobalVectorArray("_DressWide", wide); Shader.SetGlobalVectorArray("_DressTall", tall); Shader.SetGlobalVectorArray("_DressLamp", light);
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>A ring of light that runs over the floor.</summary>
        public void Ripple(Vector3 from, Vector3 color, float strong)
        {
            ring = (ring + 1) % rings.Length;
            rings[ring] = new Vector4(from.x, from.z, 0f, strong); glows[ring] = color;
        }

        public void Clear() { for (int i = 0; i < rings.Length; i++) rings[i].z = 99f; }

        /// <summary>Before the camera is asked for anything.</summary>
        public static void Clock(float time, int lines) => Shader.SetGlobalVector(now, new Vector4(time, lines / 720f, 0f, 0f));

        public void Draw(DressMan[] men, Vector3 middle, Transform camera, float dt)
        {
            for (int i = 0; i < rings.Length; i++) rings[i].z += dt;
            for (int i = 0; i < 2; i++) { stand[i] = men[i].Bones.At[DressLook.Pel]; stands[i] = men[i].Glow * (men[i].Seen ? 1f : 0f); }
            floor.SetVectorArray(ringsId, rings); floor.SetVectorArray(ringGlow, glows); floor.SetVectorArray(whoId, stand); floor.SetVectorArray(whoGlow, stands);
            sky.position = camera.position;

            // The main light comes over the camera's shoulder, the two that graze them from behind
            var ahead = middle - camera.position;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.0001f ? ahead.normalized : Vector3.forward;
            var side = new Vector3(-ahead.z, 0f, ahead.x);
            sun.rotation = Quaternion.LookRotation(ahead * 3.4f + side * 3.2f + Vector3.up * (0.9f - middle.y - 6.2f));
            for (int i = 0; i < 2; i++) grazes[i] = (ahead * 4f + side * (i == 0 ? -4.5f : 4.5f) + Vector3.up * 2.6f).normalized;
            Shader.SetGlobalVectorArray(rims, grazes);
        }
    }
}
