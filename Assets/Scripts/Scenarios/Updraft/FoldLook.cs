using System.Collections.Generic;
using Fold.Sim;
using UnityEngine;

namespace Fold
{
    /// <summary>The materials, the light of the evening, and the shadows of the town (see Resources/Updraft/Fold.cginc).</summary>
    public static class FoldLook
    {
        /// <summary>Towards the sun. Fold.cginc has the same.</summary>
        public static readonly Vector3 Sun = new Vector3(0.5353f, 0.2588f, 0.8040f);

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int time = Shader.PropertyToID("_FoldTime"), clear = Shader.PropertyToID("_FoldClear"), shade = Shader.PropertyToID("_FoldShade"), shadeAt = Shader.PropertyToID("_FoldShadeAt");
        public static readonly int Tint = Shader.PropertyToID("_Tint"), Kind = Shader.PropertyToID("_Kind"), Part = Shader.PropertyToID("_Part"), SunHere = Shader.PropertyToID("_Sun");
        // The same light on the players: their shader is the living room's (see DenStage.cginc).
        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight");

        /// <summary>One of the shaders in Resources/Updraft, by the end of its name: City, Ground, Sky, Solid, Glass, Paper, Glow.</summary>
        public static Material Get(string name)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            var shader = Resources.Load<Shader>("Updraft/Fold" + name);
            if (shader == null) { Debug.LogError("Missing shader: Resources/Updraft/Fold" + name); shader = Make.LitBase.shader; }
            return made[name] = new Material(shader) { name = "Updraft " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>Once a frame, before anything is drawn. haze: 1 as it is, 0 none to speak of.</summary>
        public static void Set(float now, Wind wind, float haze)
        {
            Shader.SetGlobalFloat(clear, 1f - haze);
            Shader.SetGlobalVector(time, new Vector4(now, wind.Way.x, wind.Way.z, wind.Speed));
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            // The camera is on the side away from the sun: a soft light from there, and the sun behind them on the right.
            Shader.SetGlobalVector(key, new Vector4(0.62f, 0.56f, 0.64f, 0f));
            Shader.SetGlobalVector(left, new Vector4(0.36f, 0.31f, 0.46f, 0f));
            Shader.SetGlobalVector(right, new Vector4(1.25f, 0.70f, 0.35f, 0f));
        }

        /// <summary>Or the living room would stay dark.</summary>
        public static void Leave() => Shader.SetGlobalVector(stage, Vector4.zero);

        // ---------------------------------------------------------------- shadows

        const float Step = 2f, FromX = -330f, FromZ = -260f;
        const int Wide = 330, Deep = 400;

        /// <summary>How high the shadow of the town reaches above every spot. The sun hardly moves in two minutes, so once is enough.</summary>
        public static Texture2D Shadows(City city)
        {
            var high = new float[Wide * Deep];
            foreach (var b in city.Blocks)
            {
                int x0 = Mathf.Max(0, Mathf.CeilToInt((b.Min.x - FromX) / Step - 0.5f)), x1 = Mathf.Min(Wide - 1, Mathf.FloorToInt((b.Max.x - FromX) / Step - 0.5f));
                int z0 = Mathf.Max(0, Mathf.CeilToInt((b.Min.z - FromZ) / Step - 0.5f)), z1 = Mathf.Min(Deep - 1, Mathf.FloorToInt((b.Max.z - FromZ) / Step - 0.5f));
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) high[z * Wide + x] = Mathf.Max(high[z * Wide + x], b.Max.y);
            }
            // From the side the sun is on, row by row: a shadow comes from the row before, a little lower.
            float slant = Sun.x / Sun.z, drop = Sun.y / Sun.z * Step;
            for (int z = Deep - 2; z >= 0; z--)
                for (int x = 0; x < Wide; x++)
                {
                    float from = x + slant;
                    int a = (int)from;
                    if (a + 1 >= Wide) continue;
                    float k = from - a, before = Mathf.Lerp(high[(z + 1) * Wide + a], high[(z + 1) * Wide + a + 1], k) - drop;
                    if (before > high[z * Wide + x]) high[z * Wide + x] = before;
                }
            var pixels = new ushort[high.Length];
            for (int i = 0; i < high.Length; i++) pixels[i] = Mathf.FloatToHalf(high[i]);
            var t = new Texture2D(Wide, Deep, TextureFormat.RHalf, false, true) { name = "Updraft shadows", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixelData(pixels, 0);
            t.Apply(false, true);
            Shader.SetGlobalTexture(shade, t);
            Shader.SetGlobalVector(shadeAt, new Vector4(FromX, FromZ, 1f / (Wide * Step), 1f / (Deep * Step)));
            return t;
        }

        // ---------------------------------------------------------------- things in the scene

        /// <summary>These shaders do their own light and shade.</summary>
        public static void Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        public static Renderer Put(string name, Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            Plain(r, m);
            return r;
        }
    }

    /// <summary>A mesh in the making.</summary>
    public sealed class Sheet
    {
        public readonly List<Vector3> At = new List<Vector3>(), Normal = new List<Vector3>();
        public readonly List<Color> Color = new List<Color>();
        public readonly List<Vector4> Uv = new List<Vector4>(), Uv1 = new List<Vector4>();
        public readonly List<int> Index = new List<int>();

        public void Clear() { At.Clear(); Normal.Clear(); Color.Clear(); Uv.Clear(); Uv1.Clear(); Index.Clear(); }

        /// <summary>Four corners, clockwise as seen from the side it faces.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color)
        {
            int n = At.Count;
            At.Add(a); At.Add(b); At.Add(c); At.Add(d);
            for (int i = 0; i < 4; i++) { Normal.Add(normal); Color.Add(color); }
            Index.Add(n); Index.Add(n + 1); Index.Add(n + 2); Index.Add(n); Index.Add(n + 2); Index.Add(n + 3);
        }

        public void Box(Vector3 min, Vector3 max, Color color)
        {
            Vector3 P(int i) => new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
            Quad(P(0), P(2), P(3), P(1), Vector3.back, color);
            Quad(P(5), P(7), P(6), P(4), Vector3.forward, color);
            Quad(P(4), P(6), P(2), P(0), Vector3.left, color);
            Quad(P(1), P(3), P(7), P(5), Vector3.right, color);
            Quad(P(2), P(6), P(7), P(3), Vector3.up, color);
            Quad(P(4), P(0), P(1), P(5), Vector3.down, color);
        }

        /// <summary>A round bar from one point to another, thinner at one end if it has to be.</summary>
        public void Bar(Vector3 a, Vector3 b, float ra, float rb, int sides, Color color)
        {
            Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(way, x);
            int n = At.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 out_ = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                At.Add(a + out_ * ra); At.Add(b + out_ * rb);
                Normal.Add(out_); Normal.Add(out_); Color.Add(color); Color.Add(color);
                if (i == sides) break;
                int k = n + i * 2;
                Index.Add(k); Index.Add(k + 2); Index.Add(k + 1); Index.Add(k + 1); Index.Add(k + 2); Index.Add(k + 3);
            }
        }

        public Mesh Into(Mesh mesh, bool measure = true)
        {
            mesh.Clear();
            mesh.indexFormat = At.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(At);
            if (Normal.Count == At.Count) mesh.SetNormals(Normal);
            mesh.SetColors(Color);
            if (Uv.Count == At.Count) mesh.SetUVs(0, Uv);
            if (Uv1.Count == At.Count) mesh.SetUVs(1, Uv1);
            mesh.SetTriangles(Index, 0, measure);
            return mesh;
        }

        public Mesh Mesh(string name) => Into(new Mesh { name = name });
    }
}
