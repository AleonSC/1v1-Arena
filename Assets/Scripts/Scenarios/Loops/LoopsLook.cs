using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Loops
{
    /// <summary>Brings in what was made in Blender (see Art/Loops) and dresses it in the game's own materials.</summary>
    public static class LoopsLook
    {
        public static readonly Color Red = new Color(0.847f, 0.208f, 0.165f), Blue = new Color(0.169f, 0.384f, 0.851f);
        public static readonly Color Cream = new Color(0.955f, 0.915f, 0.815f), Ink = new Color(0.082f, 0.074f, 0.135f), Gold = new Color(1f, 0.78f, 0.28f);
        public static Color Whose(int who) => who == 0 ? Red : Blue;

        /// <summary>In which order things are drawn. The paint filter comes between the ship and everything after 2500 (see LoopsFilm.cs).</summary>
        public const int InkQueue = 2600, SelfQueue = 2650, PencilQueue = 2700, AirQueue = 3000;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Transform> kit = new Dictionary<string, Transform>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint"), shine = Shader.PropertyToID("_Shine"), clock = Shader.PropertyToID("_LoopsClock");

        static T Find<T>(string path) where T : Object
        {
            var it = Resources.Load<T>("Loops/" + path);
            if (it == null) Debug.LogError("Missing: Resources/Loops/" + path);
            return it;
        }

        public static Material New(string shader)
        {
            var s = Find<Shader>(shader);
            return new Material(s != null ? s : Make.LitBase.shader) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>own: its light isn't on Light.png.</summary>
        public static Material Get(string shader, bool own = false)
        {
            string key = shader + (own ? " own" : "");
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = New(shader);
            if (shader == "LoopsShip")
            {
                m.SetTexture("_Signs", Find<Texture2D>("Signs"));
                m.SetTexture("_Light", Find<Texture2D>("Light"));
                m.SetFloat("_Own", own ? 1f : 0f);
            }
            return materials[key] = m;
        }

        public static Texture2D Digits => Find<Texture2D>("Digits");

        /// <summary>Has to be there before anything is drawn.</summary>
        public static void Prepare() => Shader.SetGlobalTexture("_LoopsBrush", Find<Texture2D>("Brush"));

        /// <summary>Drawings are made anew 8 times a second.</summary>
        public static void Clock(float time, float alarm)
        {
            Shader.SetGlobalVector(clock, new Vector4(time % 600f, Mathf.Floor(time * 8f) % 64f, alarm, 0f));
        }

        public static Renderer Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        /// <summary>A mesh of the game's own making.</summary>
        public static Renderer Body(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Plain(go.AddComponent<MeshRenderer>(), material);
        }

        // ---------------------------------------------------------------- models

        /// <summary>Everything that stands still.</summary>
        public static void Ship(Transform parent)
        {
            var source = Find<GameObject>("Ship");
            if (source == null) return;
            // The file's own turn (Blender's z is up) stays on the nodes under the holder
            foreach (var r in Object.Instantiate(source, parent, false).GetComponentsInChildren<Renderer>(true)) Plain(r, Get("LoopsShip"));
            Body("Ship's ink", parent, Lines("Ship", "Ship"), Get("LoopsInk"));
        }

        /// <summary>One part of Things.fbx and the lines round it, under a holder of its own.</summary>
        public static Thing Part(string name, Transform parent)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var t = new Thing { Holder = holder };
            if (!kit.TryGetValue(name, out var it) || it == null)
            {
                kit.Clear();
                var source = Find<GameObject>("Things");
                if (source != null) foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) kit[f.name] = f.transform;
                if (!kit.TryGetValue(name, out it)) { Debug.LogError("Missing from Things: " + name); return t; }
            }
            t.Fill = Plain(Object.Instantiate(it.gameObject, holder, false).GetComponent<Renderer>(), Get("LoopsShip", true));
            var lines = Lines("Things", name);
            if (lines != null) t.Line = Body(name + "'s ink", holder, lines, Get("LoopsInk"));
            return t;
        }

        /// <summary>The suit, and how it lies in its file.</summary>
        public static Mesh Suit(out Matrix4x4 lies)
        {
            lies = Matrix4x4.identity;
            var source = Find<GameObject>("Suit");
            var f = source != null ? source.GetComponentsInChildren<MeshFilter>(true) : null;
            if (f == null || f.Length == 0) return null;
            lies = f[0].transform.localToWorldMatrix;
            return f[0].sharedMesh;
        }

        /// <summary>Makes something of the ship's lighter or darker than it is, or lets it shine.</summary>
        public static void Tint(Renderer r, Color c, float shines = 0f)
        {
            if (r == null) return;
            block.Clear();
            block.SetColor(tint, c);
            block.SetFloat(shine, shines);
            r.SetPropertyBlock(block);
        }

        public static void Show(Renderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        // ---------------------------------------------------------------- lines

        /// <summary>Corners of flat strips that the shaders turn to the eye.</summary>
        sealed class Strips
        {
            readonly List<Vector3> at = new List<Vector3>(), ways = new List<Vector3>();
            readonly List<Color32> colours = new List<Color32>();
            readonly List<Vector2> a = new List<Vector2>(), b = new List<Vector2>();
            readonly List<int> tris = new List<int>();

            public void Pair(Vector3 p, Vector3 way, Color32 c, float seed, Vector2 more)
            {
                for (int side = 0; side < 2; side++) { at.Add(p); ways.Add(way); colours.Add(c); a.Add(new Vector2(side, seed)); b.Add(more); }
            }

            /// <summary>Joins the last two pairs.</summary>
            public void Join()
            {
                int n = at.Count;
                tris.Add(n - 4); tris.Add(n - 3); tris.Add(n - 1); tris.Add(n - 4); tris.Add(n - 1); tris.Add(n - 2);
            }

            public Mesh Done(string name, Bounds bounds)
            {
                var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(at); m.SetNormals(ways); m.SetColors(colours); m.SetUVs(0, a); m.SetUVs(1, b);
                m.SetTriangles(tris, 0, false);
                m.bounds = bounds;
                return m;
            }
        }

        static float Float(byte[] d, ref int at) { at += 4; return System.BitConverter.ToSingle(d, at - 4); }
        static Vector3 Three(byte[] d, ref int at) { float x = Float(d, ref at), y = Float(d, ref at), z = Float(d, ref at); return new Vector3(x, y, z); }

        /// <summary>The edges of a model, which Art/Loops/base.py writes down next to it. Null if it has none.</summary>
        static Mesh Lines(string file, string name)
        {
            string key = file + "/" + name;
            if (meshes.TryGetValue(key, out var m) && m != null) return m;
            var text = Find<TextAsset>(file + "Ink");
            if (text == null) return null;
            byte[] d = text.bytes;
            int at = 0, sets = System.BitConverter.ToInt32(d, at); at += 4;
            for (int s = 0; s < sets; s++)
            {
                int l = d[at++]; string own = Encoding.ASCII.GetString(d, at, l); at += l;
                int n = System.BitConverter.ToInt32(d, at); at += 4;
                if (own != name) { at += n * 32; continue; }
                var strips = new Strips();
                Vector3 low = Vector3.one * 9999f, high = -low;
                float along = 0f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = Three(d, ref at), b = Three(d, ref at);
                    float thick = Float(d, ref at), far = (b - a).magnitude;
                    var c = new Color32(d[at], d[at + 1], d[at + 2], d[at + 3]); at += 4;
                    Vector3 way = (b - a) / Mathf.Max(far, 1e-5f);
                    float from = (along + (i + 1) * 0.37f) % 97f;
                    strips.Pair(a, way, c, 0f, new Vector2(thick, from));
                    strips.Pair(b, way, c, 0f, new Vector2(thick, from + far));
                    strips.Join();
                    along += far;
                    low = Vector3.Min(low, Vector3.Min(a, b)); high = Vector3.Max(high, Vector3.Max(a, b));
                }
                return meshes[key] = strips.Done(key + " ink", new Bounds((low + high) * 0.5f, high - low + Vector3.one * 0.2f));
            }
            return null;
        }

        /// <summary>The loose lines of a body. Each is there twice: nobody gets it right the first time.</summary>
        public static Mesh Pencil()
        {
            if (meshes.TryGetValue("Pencil", out var m) && m != null) return m;
            var text = Find<TextAsset>("Pencil");
            if (text == null) return null;
            byte[] d = text.bytes;
            var strips = new Strips();
            int at = 4;
            for (int s = System.BitConverter.ToInt32(d, 0); s > 0; s--)
            {
                int n = d[at], b0 = d[at + 1], b1 = d[at + 2]; at += 4;
                float wide = Float(d, ref at), seed = Float(d, ref at);
                int from = at;
                for (int copy = 0; copy < 2; copy++)
                {
                    at = from;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = Three(d, ref at), way = Three(d, ref at);
                        float along = Float(d, ref at), share = Float(d, ref at);
                        strips.Pair(p, way, new Color(wide / 1.3f * (copy == 0 ? 1f : 0.7f), along, 1f, share), (seed + copy * 0.417f) % 1f, new Vector2((b0 + 0.5f) / 32f, (b1 + 0.5f) / 32f));
                        if (i > 0) strips.Join();
                    }
                }
            }
            return meshes["Pencil"] = strips.Done("Pencil", new Bounds(Vector3.zero, Vector3.one * 400f));
        }

        /// <summary>What is out there: a box round the eye.</summary>
        public static Renderer Sky(Transform parent)
        {
            var at = new Vector3[8];
            for (int i = 0; i < 8; i++) at[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1);
            var m = new Mesh { name = "Sky", hideFlags = HideFlags.DontSave };
            m.SetVertices(new List<Vector3>(at));
            m.SetTriangles(new List<int> { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 }, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            return Body("Sky", parent, m, Get("LoopsSky"));
        }
    }

    /// <summary>Something that moves: what it's made of, and its lines.</summary>
    public sealed class Thing
    {
        public Transform Holder;
        public Renderer Fill, Line;
        public void At(Vector3 p, Quaternion q) => Holder.SetPositionAndRotation(p, q);
        public void At(Vector3 p) => Holder.position = p;
        public void Show(bool on) { LoopsLook.Show(Fill, on); LoopsLook.Show(Line, on); }
    }

    /// <summary>What LoopsAir.shader can draw on a square.</summary>
    public enum Air { Glow, Flame, Shadow, Bang, Shaft, Stroke, Stand, Dot, Dial }

    /// <summary>Squares that aren't solid, made anew all the time.</summary>
    public sealed class AirMesh
    {
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Color32> colours = new List<Color32>();
        readonly List<Vector2> on = new List<Vector2>(), kinds = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        static readonly Bounds everywhere = new Bounds(Vector3.zero, Vector3.one * 4000f);
        public readonly Mesh Mesh;

        public AirMesh(string name)
        {
            Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
        }

        public void Clear() { at.Clear(); colours.Clear(); on.Clear(); kinds.Clear(); tris.Clear(); }

        /// <summary>right and up reach from the middle to the rim. seed: a number of its own, or how full a Dial is.</summary>
        public void Add(Air kind, Vector3 middle, Vector3 right, Vector3 up, Color c, float seed = 0f)
        {
            int n = at.Count;
            Color32 k = c;
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -1f : 1f, y = i == 0 || i == 3 ? -1f : 1f;
                at.Add(middle + right * x + up * y); on.Add(new Vector2(x, y)); kinds.Add(new Vector2((int)kind, seed)); colours.Add(k);
            }
            tris.Add(n); tris.Add(n + 1); tris.Add(n + 2); tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
        }

        public void Done()
        {
            Mesh.Clear();
            Mesh.SetVertices(at); Mesh.SetColors(colours); Mesh.SetUVs(0, on); Mesh.SetUVs(1, kinds);
            Mesh.SetTriangles(tris, 0, false);
            Mesh.bounds = everywhere;
        }

        public void Free() { if (Mesh != null) Object.Destroy(Mesh); }
    }
}
