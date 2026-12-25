using System.Collections.Generic;
using Ships.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ships
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Broadside) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by. Plain textures are shared with Heist.
    /// </summary>
    public static class ShipLook
    {
        /// <summary>Texture, smoothness, metalness. base.py has the same table, with how large the textures lie.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Oak"] = ("Broadside/Grain", 0.3f, 0f), ["Rope"] = ("Heist/Fabric", 0.08f, 0f), ["Iron"] = ("Heist/Metal", 0.45f, 0.85f), ["Brass"] = ("Heist/Metal", 0.75f, 1f),
            ["Cloth"] = ("Heist/Fabric", 0.1f, 0f), ["Striped"] = ("Heist/Fabric", 0.1f, 0f), ["Hide"] = ("Heist/Leather", 0.4f, 0f), ["Flesh"] = ("Heist/Plaster", 0.35f, 0f),
            ["Rock"] = ("Heist/Stone", 0.2f, 0f), ["Plaster"] = ("Heist/Plaster", 0.2f, 0f), ["Lamp"] = ("Heist/Smooth", 0.5f, 0f), ["Paint"] = ("Heist/Smooth", 0.45f, 0f),
        };

        /// <summary>Under this height above the sea, a hull or a rock is wet.</summary>
        public const float HullWet = 0.35f, RockWet = 0.9f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();

        public static Shader Shader(string path)
        {
            if (shaders.TryGetValue(path, out var s) && s != null) return s;
            s = Resources.Load<Shader>(path);
            if (s == null) { Debug.LogError("Missing shader: Resources/" + path); s = Make.LitBase.shader; }
            return shaders[path] = s;
        }

        static Texture2D Picture(string path)
        {
            var t = Resources.Load<Texture2D>(path);
            if (t == null) Debug.LogError("Missing texture: Resources/" + path);
            return t;
        }

        static Material Keep(string name, Material m) { m.name = name; m.hideFlags = HideFlags.DontUnloadUnusedAsset; return materials[name] = m; }

        /// <summary>A material that isn't in the table: one of Broadside's own shaders, or one shared with other games.</summary>
        public static Material Plain(string name, string shader)
        {
            if (materials.TryGetValue(name, out var m) && m != null) return m;
            return Keep(name, new Material(Shader(shader)));
        }

        public static Material Sail()
        {
            if (materials.TryGetValue("Sail", out var m) && m != null) return m;
            m = Keep("Sail", new Material(Shader("Broadside/ShipSail")));
            m.SetTexture("_Main", Picture("Broadside/Canvas"));
            m.SetTexture("_Bumps", Picture("Broadside/CanvasBumps"));
            return m;
        }

        public static Texture2D Ripples => Picture("Broadside/Ripples");

        static Material Get(string name, float wet)
        {
            // A hull is drawn from both sides: through its holes you see the inside.
            string key = name + (wet > 0f ? " wet " + wet : "");
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = ("Heist/Smooth", 0.4f, 0f);
            m = Keep(key, new Material(Shader("Broadside/ShipSolid")));
            m.SetTexture("_Main", Picture(row.texture));
            m.SetTexture("_Bumps", Picture(row.texture + "Bumps"));
            m.SetVector("_Look", new Vector4(name == "Lamp" ? 3f : row.smooth, row.metal, name == "Striped" ? 1f : name == "Lamp" ? 2f : 0f, wet));
            m.SetFloat("_Cull", (float)(wet == HullWet ? CullMode.Off : CullMode.Back));
            return m;
        }

        /// <summary>A new copy of a model, facing +z. wetPart: the part of it that stands in the sea ("" is all of it).</summary>
        public static ShipModel Add(string name, Transform parent, Vector3 at = default, float yaw = 0f, float wet = 0f, string wetPart = "")
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var source = Resources.Load<GameObject>("Broadside/" + name);
            var model = new ShipModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/Broadside/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = name == "Sail" || name == "Flag" ? Sail() : Get(made, wetPart == "" || part == wetPart ? wet : 0f);
                Quiet(r);
                if (made == "Lamp") r.shadowCastingMode = ShadowCastingMode.Off;
                model.Add(part, r);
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

        public static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000f);

        /// <summary>From a ship's own metres into the world, and back.</summary>
        public static Matrix4x4 Out(Berth b)
        {
            var m = Matrix4x4.identity;
            m.SetColumn(0, b.Right); m.SetColumn(1, b.Up); m.SetColumn(2, b.Ahead);
            m.SetColumn(3, new Vector4(b.At.x, b.At.y, b.At.z, 1f));
            return m;
        }

        public static Matrix4x4 In(Berth b)
        {
            var m = Matrix4x4.identity;
            m.SetRow(0, Row(b.Right, b.At)); m.SetRow(1, Row(b.Up, b.At)); m.SetRow(2, Row(b.Ahead, b.At));
            return m;
        }
        static Vector4 Row(Vector3 way, Vector3 from) => new Vector4(way.x, way.y, way.z, -Vector3.Dot(way, from));

        public static Quaternion Turn(Berth b) => Quaternion.LookRotation(b.Ahead, b.Up);
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class ShipModel
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly Dictionary<string, List<Renderer>> parts = new Dictionary<string, List<Renderer>>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tinted = Shader.PropertyToID("_Tint"), flashing = Shader.PropertyToID("_Flash");

        public ShipModel(Transform root) => Root = root;

        public void Add(string part, Renderer r)
        {
            Renderers.Add(r);
            if (!parts.TryGetValue(part, out var all)) parts[part] = all = new List<Renderer>();
            all.Add(r);
        }

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <summary>The scene object that a part hangs on, or null.</summary>
        public Transform Part(string part) => parts.TryGetValue(part, out var all) ? all[0].transform : null;

        /// <summary>Everything belonging to one part moves together: puts it under a joint of its own.</summary>
        public Transform Joint(string part)
        {
            var joint = new GameObject(part).transform;
            joint.SetParent(Root, false);
            if (parts.TryGetValue(part, out var all)) foreach (var r in all) r.transform.SetParent(joint, true);
            return joint;
        }

        public void Show(string part, bool on)
        {
            if (parts.TryGetValue(part, out var all)) foreach (var r in all) if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
        }

        /// <summary>The player's colour, on what was painted to take it.</summary>
        public ShipModel Tint(Color color) => Set(b => b.SetVector(tinted, color));
        /// <summary>Extra light on all of it.</summary>
        public ShipModel Flash(float strength) => Set(b => b.SetFloat(flashing, strength));

        public ShipModel Set(System.Action<MaterialPropertyBlock> how)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                how(block);
                r.SetPropertyBlock(block);
            }
            return this;
        }
    }
}
