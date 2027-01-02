using System.Collections.Generic;
using Neon.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Neon
{
    /// <summary>
    /// Ricochet's colours, materials and meshes. Only the suit comes out of a file (Art/Ricochet makes it); the court and the balls are
    /// built here. Everything has shaders of its own, in Resources/Ricochet: no Unity lights, but the balls light up what they pass,
    /// and the glass remembers where it has been hit. Set() hands all that over.
    /// </summary>
    public static class NeonLook
    {
        public static readonly Color Red = Make.Hex("#ff4a14"), Blue = Make.Hex("#1fb4ff"), White = Make.Hex("#d8f4ff"), Gold = Make.Hex("#ffd266");
        public static Color Of(int player) => player == 0 ? Red : player == 1 ? Blue : White;

        const int Balls = Rules.MostBalls, Hits = 12;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int clock = Shader.PropertyToID("_NeonClock"), red = Shader.PropertyToID("_NeonRed"), blue = Shader.PropertyToID("_NeonBlue"), ballAt = Shader.PropertyToID("_NeonBalls"), ballColor = Shader.PropertyToID("_NeonBallColor"), hitAt = Shader.PropertyToID("_NeonHits"), hitColor = Shader.PropertyToID("_NeonHitColor"), folk = Shader.PropertyToID("_NeonFolk");
        static readonly Vector4[] lamps = new Vector4[Balls], lampColors = new Vector4[Balls], hits = new Vector4[Hits], hitColors = new Vector4[Hits], stand = new Vector4[2];
        static int hit;

        /// <summary>A material by the name of its shader. twin: for the one below the floor, which is the other way up.</summary>
        public static Material Get(string shader, bool twin = false)
        {
            string name = twin ? shader + " below" : shader;
            if (made.TryGetValue(name, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Ricochet/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Ricochet/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (twin)
            {
                m.SetFloat("_Flip", -1f);
                m.SetFloat("_Side", (float)CullMode.Front);
                if (m.renderQueue >= 3000) m.renderQueue = shader == "NeonGlass" ? 2985 : 2990; // before the floor, which goes over it
            }
            if (shader == "NeonSuit") { m.mainTexture = Picture("SuitMade"); m.SetTexture("_Way", Picture("SuitWay")); }
            if (shader == "NeonEcho") m.mainTexture = Picture("SuitMade");
            return made[name] = m;
        }

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("Ricochet/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/Ricochet/" + name);
            return t;
        }

        // ---------------------------------------------------------------- what all shaders share

        public static void Reset() { for (int k = 0; k < Hits; k++) hits[k] = new Vector4(0f, -99f, 0f, 99f); hit = 0; }

        /// <summary>Something has met the glass there.</summary>
        public static void Strike(Vector3 where, Color c, float hard)
        {
            hits[hit] = new Vector4(where.x, where.y, where.z, 0f);
            hitColors[hit] = new Vector4(c.r, c.g, c.b, hard);
            hit = (hit + 1) % Hits;
        }

        public static void Lamp(int k, Vector3 where, Color c, float bright) { lamps[k] = new Vector4(where.x, where.y, where.z, bright); lampColors[k] = c; }
        public static void Stand(int who, Vector3 where, float bright) => stand[who] = new Vector4(where.x, where.y, where.z, bright);

        public static void Set(float time, float crowd, float lightning, float rush, float dt)
        {
            for (int k = 0; k < Hits; k++) hits[k].w += dt;
            Shader.SetGlobalVector(clock, new Vector4(time, crowd, lightning, rush));
            Shader.SetGlobalVector(red, Red);
            Shader.SetGlobalVector(blue, Blue);
            Shader.SetGlobalVectorArray(ballAt, lamps);
            Shader.SetGlobalVectorArray(ballColor, lampColors);
            Shader.SetGlobalVectorArray(hitAt, hits);
            Shader.SetGlobalVectorArray(hitColor, hitColors);
            Shader.SetGlobalVectorArray(folk, stand);
        }

        // ---------------------------------------------------------------- the suit

        /// <summary>Its mesh, and how that lies in its file.</summary>
        public static Mesh Suit(out Matrix4x4 lies)
        {
            lies = Matrix4x4.identity;
            var source = Resources.Load<GameObject>("Ricochet/Suit");
            var f = source != null ? source.GetComponentInChildren<MeshFilter>(true) : null;
            if (f == null) { Debug.LogError("Missing model: Resources/Ricochet/Suit"); return null; }
            lies = f.transform.localToWorldMatrix;
            return f.sharedMesh;
        }

        public static Renderer Hold(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; // these shaders do their own light and shade
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 4000f); // the shaders move things about, which Unity can't know
            return r;
        }

        // ---------------------------------------------------------------- meshes

        static Mesh New(string name, List<Vector3> at, List<Vector3> way, List<int> tris)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(at);
            if (way != null) m.SetNormals(way);
            m.SetTriangles(tris, 0);
            return m;
        }

        static void Pane(List<Vector3> at, List<Vector3> way, List<int> tris, Vector3 mid, Vector3 a, Vector3 b, Vector3 looks)
        {
            int n = at.Count;
            at.Add(mid - a - b); at.Add(mid - a + b); at.Add(mid + a + b); at.Add(mid + a - b);
            for (int k = 0; k < 4; k++) way.Add(looks);
            tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }

        /// <summary>A box round whoever looks, for what is outside.</summary>
        public static Mesh Around()
        {
            List<Vector3> at = new List<Vector3>(), way = new List<Vector3>();
            var tris = new List<int>();
            foreach (float s in new[] { -1f, 1f })
            {
                Pane(at, way, tris, Vector3.right * s, Vector3.up, Vector3.forward, Vector3.left * s);
                Pane(at, way, tris, Vector3.up * s, Vector3.right, Vector3.forward, Vector3.down * s);
                Pane(at, way, tris, Vector3.forward * s, Vector3.up, Vector3.right, Vector3.back * s);
            }
            return New("Neon sky", at, way, tris);
        }

        public static Mesh Floor()
        {
            List<Vector3> at = new List<Vector3>(), way = new List<Vector3>();
            var tris = new List<int>();
            Pane(at, way, tris, Vector3.zero, Vector3.right * Rules.HalfWide, Vector3.forward * Rules.HalfLong, Vector3.up);
            return New("Neon floor", at, way, tris);
        }

        /// <summary>The walls and the ceiling. s: 1 as they are, -1 as the floor mirrors them.</summary>
        public static Mesh Glass(float s)
        {
            List<Vector3> at = new List<Vector3>(), way = new List<Vector3>();
            var tris = new List<int>();
            const float w = Rules.HalfWide, l = Rules.HalfLong, h = Rules.High / 2f;
            var up = Vector3.up * h * s;
            Pane(at, way, tris, Vector3.forward * l + up, Vector3.right * w, up, Vector3.back);
            Pane(at, way, tris, Vector3.back * l + up, Vector3.right * w, up, Vector3.forward);
            Pane(at, way, tris, Vector3.right * w + up, Vector3.forward * l, up, Vector3.left);
            Pane(at, way, tris, Vector3.left * w + up, Vector3.forward * l, up, Vector3.right);
            Pane(at, way, tris, up * 2f, Vector3.right * w, Vector3.forward * l, Vector3.down * s);
            return New("Neon glass", at, way, tris);
        }

        /// <summary>A ball of radius 1.</summary>
        public static Mesh Ball()
        {
            const int round = 28, high = 18;
            var at = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j <= high; j++)
                for (int i = 0; i <= round; i++)
                {
                    float a = i * 2f * Mathf.PI / round, e = (j / (float)high - 0.5f) * Mathf.PI;
                    at.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)));
                }
            for (int j = 0; j < high; j++)
                for (int i = 0; i < round; i++)
                {
                    int a = j * (round + 1) + i, b = a + round + 1;
                    tris.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            return New("Neon ball", at, at, tris);
        }
    }
}
