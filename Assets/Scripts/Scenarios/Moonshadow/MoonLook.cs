using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Moon
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Moonshadow) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class MoonLook
    {
        /// <summary>Texture (all of them 64 dots wide), shine, and what MoonSolid.shader does with it. base.py has the same table, with how large the textures lie.</summary>
        static readonly Dictionary<string, (string texture, float shine, float kind)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Wood"] = ("Timber", 0f, 0f), ["Boards"] = ("Boards", 0f, 0f), ["Floor"] = ("Planks", 0f, 0f), ["Plaster"] = ("Plaster", 0f, 0f), ["Tile"] = ("Kawara", 0f, 0f), ["Tatami"] = ("Tatami", 0f, 0f),
            ["Straw"] = ("Thatch", 0f, 0f), ["Earth"] = ("Earth", 0f, 0f), ["Stone"] = ("Stone", 0f, 0f), ["Slate"] = ("Slate", 0f, 0f), ["Iron"] = ("Metal", 0.4f, 0f), ["Steel"] = ("Metal", 1f, 0f), ["Cloth"] = ("Cloth", 0f, 0f),
            ["Leaf"] = ("Leaf", 0f, 1f), ["Bars"] = ("Lattice", 0f, 6f), ["Paint"] = ("Dirt", 0f, 0f), ["Lamp"] = ("Dirt", 0f, 2f), ["Far"] = ("Dirt", 0f, 3f),
            ["Snow"] = ("Dirt", 0f, 0f), ["Ice"] = ("Dirt", 0.5f, 0f),
        };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        public static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000f);

        static Shader Load(string name)
        {
            if (shaders.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Shader>("Moonshadow/" + name);
            if (s == null) { Debug.LogError("Missing shader: Resources/Moonshadow/" + name); s = Make.LitBase.shader; }
            return shaders[name] = s;
        }

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("Moonshadow/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/Moonshadow/" + name);
            return t;
        }

        /// <summary>A material of its own shader, made once and kept: the scene may be loaded again.</summary>
        public static Material New(string key, string shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(Load(shader)) { name = key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>loose: it moves about, and has no shade baked into it.</summary>
        public static Material Get(string of, bool loose = false)
        {
            string key = of + (loose ? " loose" : "");
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (of == "Paper" || of == "Ninja") { m = New(key, "Moon" + of); m.SetTexture("_Main", Picture(of == "Paper" ? "Shoji" : "Skin")); return m; }
            if (!Table.TryGetValue(of, out var row)) row = Table["Paint"];
            m = New(key, "MoonSolid");
            m.enableInstancing = true;
            m.SetTexture("_Main", Picture(row.texture));
            m.SetVector("_Look", new Vector4(row.shine, 0f, row.kind == 0f && loose ? 5f : row.kind, 0f));
            m.SetFloat("_Cull", (float)(row.kind == 1f || row.kind == 6f || of == "Cloth" || of == "Lamp" ? CullMode.Off : CullMode.Back));
            return m;
        }

        /// <summary>A new copy of a model, facing +z.</summary>
        public static MoonModel Put(string name, Transform parent, Vector3 at = default, float yaw = 0f, bool loose = true)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var model = new MoonModel(holder);
            var source = Resources.Load<GameObject>("Moonshadow/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Moonshadow/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string of = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = Get(of, loose);
                Quiet(r);
                // Light comes through paper and out of lamps: see Moon.cginc.
                r.shadowCastingMode = of == "Paper" || of == "Lamp" || of == "Far" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.receiveShadows = of != "Far";
                model.Add(cut > 0 ? r.name.Substring(0, cut) : "Body", of, r);
            }
            return model;
        }

        static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A mesh made by code, in the scene. It is drawn wherever the camera looks.</summary>
        public static MeshRenderer Surface(string name, Transform parent, Mesh mesh, Material material, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            Quiet(r);
            return r;
        }

        static Mesh sheet;
        /// <summary>One metre each way, facing back along z.</summary>
        public static Mesh Sheet
        {
            get
            {
                if (sheet != null) return sheet;
                sheet = new Mesh { name = "Moon sheet", hideFlags = HideFlags.DontUnloadUnusedAsset };
                sheet.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                sheet.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                sheet.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                sheet.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                return sheet;
            }
        }
    }

    /// <summary>A model in the scene, and its parts by name and by what they're made of.</summary>
    public sealed class MoonModel
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly List<string> parts = new List<string>(), stuff = new List<string>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public MoonModel(Transform root) => Root = root;

        public void Add(string part, string of, Renderer r) { Renderers.Add(r); parts.Add(part); stuff.Add(of); }

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <summary>What is made of this, or null.</summary>
        public Renderer Of(string of) { int i = stuff.IndexOf(of); return i < 0 ? null : Renderers[i]; }
        public Transform Part(string part) { int i = parts.IndexOf(part); return i < 0 ? null : Renderers[i].transform; }

        public MoonModel Set(System.Action<MaterialPropertyBlock> how, string of = null)
        {
            for (int i = 0; i < Renderers.Count; i++)
            {
                if (of != null && stuff[i] != of) continue;
                Renderers[i].GetPropertyBlock(block);
                how(block);
                Renderers[i].SetPropertyBlock(block);
            }
            return this;
        }

        public void Layer(int layer) { foreach (var r in Renderers) r.gameObject.layer = layer; }
    }
}
