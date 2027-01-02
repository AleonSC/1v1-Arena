using System.Collections.Generic;
using Mart.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mart
{
    /// <summary>Brings in what was made in Blender (see Art/ExpressLane) and dresses it in the game's own materials.</summary>
    public static class MartLook
    {
        /// <summary>Texture, and smoothness, metal, kind, what shines: see Mart.shader. Art/ExpressLane/base.py has the same table.</summary>
        static readonly Dictionary<string, (string texture, Vector4 look)> table = new Dictionary<string, (string, Vector4)>
        {
            ["Floor"] = ("ExpressLane/Vinyl", new Vector4(0.80f, 0f)), ["Ceiling"] = ("ExpressLane/Vinyl", new Vector4(0.10f, 0f)),
            ["Goods"] = ("ExpressLane/Goods", new Vector4(0f, 0f, 2f)), ["Picture"] = ("ExpressLane/Posters", new Vector4(0.45f, 0f, 1f)), ["Sign"] = ("ExpressLane/Signs", new Vector4(0.45f, 0f, 1f)),
            ["Steel"] = ("Heist/Metal", new Vector4(0.55f, 0.85f)), ["Metal"] = ("Heist/Metal", new Vector4(0.68f, 0.9f)), ["Concrete"] = ("Heist/Concrete", new Vector4(0.2f, 0f)),
            ["Plaster"] = ("Heist/Plaster", new Vector4(0.18f, 0f)), ["Wood"] = ("Heist/Wood", new Vector4(0.55f, 0f)), ["Fabric"] = ("Heist/Fabric", new Vector4(0.08f, 0f)),
            ["Paint"] = ("Heist/Smooth", new Vector4(0.6f, 0f)), ["Glow"] = ("Heist/Smooth", new Vector4(0.5f, 0f, 0f, 1f)), ["Outside"] = ("Heist/Smooth", new Vector4(0f, 0f, 0f, 2f)),
        };

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, Transform>> files = new Dictionary<string, Dictionary<string, Transform>>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint"), bodies = Shader.PropertyToID("_MartBodies"), stage = Shader.PropertyToID("_DenStage");

        static T Find<T>(string path) where T : Object
        {
            var it = Resources.Load<T>(path);
            if (it == null) Debug.LogError("Missing: Resources/" + path);
            return it;
        }

        static Material Make_(string shader)
        {
            var s = Find<Shader>("ExpressLane/" + shader);
            return new Material(s != null ? s : Make.LitBase.shader) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Material Get(string name, bool still)
        {
            string key = still ? name + "!" : name;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (name == "Glass")
            {
                m = Make_("MartMark");
                m.SetFloat("_Kind", 3f);
                return materials[key] = m;
            }
            if (!table.TryGetValue(name, out var row)) { Debug.LogError("No such material: " + name); row = table["Paint"]; }
            m = Make_("Mart");
            m.SetTexture("_Main", Find<Texture2D>(row.texture));
            var bumps = Resources.Load<Texture2D>(row.texture + "Bumps");
            if (bumps != null) m.SetTexture("_Bumps", bumps);
            m.SetVector("_Look", row.look);
            m.SetFloat("_Still", still ? 1f : 0f);
            return materials[key] = m;
        }

        static void Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A new copy of a model. Its meshes are named after their part and their material: Body_Steel.</summary>
        public static Transform Add(string name, Transform parent, bool still = false)
        {
            var made = new GameObject(name).transform;
            made.SetParent(parent, false);
            var source = Find<GameObject>("ExpressLane/" + name);
            if (source == null) return made;
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            foreach (var r in Object.Instantiate(source, made, false).GetComponentsInChildren<Renderer>(true)) Plain(r, Get(r.name.Substring(r.name.LastIndexOf('_') + 1), still));
            return made;
        }

        /// <summary>One thing for sale, standing on the floor of whatever it's put in. Or, from "Bays", 2.4 m of shelf full of it.</summary>
        public static Transform Product(int product, Transform parent, string file = "Goods")
        {
            if (!files.TryGetValue(file, out var parts) || parts.Count == 0)
            {
                files[file] = parts = new Dictionary<string, Transform>();
                var source = Find<GameObject>("ExpressLane/" + file);
                if (source != null) foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) parts[f.name] = f.transform;
            }
            var made = new GameObject(Goods.Name[product]).transform;
            made.SetParent(parent, false);
            if (parts.TryGetValue(product.ToString("00") + "_Goods", out var one))
            {
                var r = Object.Instantiate(one.gameObject, made, false).GetComponent<Renderer>();
                // The file's own turn (Blender's z is up) is on the node above this one, which stays behind: without it everything lies on the floor.
                r.transform.localRotation = one.rotation;
                r.transform.localScale = one.lossyScale;
                Plain(r, Get("Goods", false));
            }
            else Debug.LogError("Missing from " + file + ": " + Goods.Name[product]);
            return made;
        }

        /// <summary>How big a product is, as it stands.</summary>
        public static Vector3 Size(Transform product)
        {
            var f = product.GetComponentInChildren<MeshFilter>();
            if (f == null) return Vector3.one * 0.2f;
            Vector3 v = f.transform.localRotation * Vector3.Scale(f.sharedMesh.bounds.size, f.transform.localScale);
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        /// <summary>Paints one part of a model. Its light parts take the colour.</summary>
        public static void Tint(Transform model, string part, Color colour)
        {
            colour.a = 0f; // no glow of its own
            block.Clear();
            block.SetColor(tint, colour);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith(part + "_")) r.SetPropertyBlock(block);
        }

        // ---------------------------------------------------------------- signs and marks

        /// <summary>A mesh of flat pictures: for the letters on the signs over the aisles.</summary>
        public sealed class Sheets
        {
            readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color32> colour = new List<Color32>();
            readonly List<int> corners = new List<int>();

            /// <summary>across: the way the picture's right-hand side points, seen from the front.</summary>
            public void Add(Vector3 middle, Vector3 across, float wide, float high, Rect on)
            {
                int n = at.Count;
                Vector3 r = across * (wide / 2f), u = Vector3.up * (high / 2f), face = Vector3.Cross(Vector3.up, across);
                at.Add(middle - r - u); at.Add(middle - r + u); at.Add(middle + r + u); at.Add(middle + r - u);
                uv.Add(new Vector2(on.xMin, on.yMin)); uv.Add(new Vector2(on.xMin, on.yMax)); uv.Add(new Vector2(on.xMax, on.yMax)); uv.Add(new Vector2(on.xMax, on.yMin));
                for (int i = 0; i < 4; i++) { normal.Add(face); colour.Add(new Color32(255, 255, 255, 255)); }
                corners.Add(n); corners.Add(n + 1); corners.Add(n + 2); corners.Add(n); corners.Add(n + 2); corners.Add(n + 3);
            }

            public void Build(string name, Transform parent, string material)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(at); mesh.SetNormals(normal); mesh.SetUVs(0, uv); mesh.SetColors(colour); mesh.SetTriangles(corners, 0);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                Plain(go.AddComponent<MeshRenderer>(), Get(material, false));
            }
        }

        /// <summary>Something only the game shows, and only to one player: see MartMark.shader. It has a material of its own.</summary>
        public sealed class Mark
        {
            public readonly Transform At;
            readonly Renderer drawn;
            readonly Material look;
            static readonly int color = Shader.PropertyToID("_Color"), how = Shader.PropertyToID("_How"), cell = Shader.PropertyToID("_Cell");

            /// <summary>kind: 0 a spot on the floor, 1 a badge, 2 a ring on the floor.</summary>
            public Mark(string name, Transform parent, int player, int kind)
            {
                var go = Make.Shape(PrimitiveType.Quad);
                go.name = name;
                go.layer = Make.PrivateLayer(player);
                Make.StripCollider(go);
                At = go.transform;
                At.SetParent(parent, false);
                look = Make_("MartMark");
                look.hideFlags = HideFlags.None;
                look.SetFloat("_Kind", kind);
                if (kind == 1) look.SetTexture("_Main", Icons);
                drawn = go.GetComponent<Renderer>();
                Plain(drawn, look);
                Shown = false;
            }

            public bool Shown { set { if (drawn.enabled != value) drawn.enabled = value; } }
            public Color Colour { set => look.SetColor(color, value); }
            public Vector4 How { set => look.SetVector(how, value); }
            public int Product { set { var r = Icon(value); look.SetVector(cell, new Vector4(r.width, r.height, r.x, r.y)); } }
        }

        public static Texture2D Icons => icons != null ? icons : icons = Find<Texture2D>("ExpressLane/Icons");
        static Texture2D icons;

        /// <summary>Where a product's picture is on the sheet: 8 across, 6 down, from the top.</summary>
        public static Rect Icon(int product) => new Rect(product % 8 / 8f, 1f - (product / 8 + 1) / 6f, 1f / 8f, 1f / 6f);
        /// <summary>A department's name, and an aisle's number, on Signs.png.</summary>
        public static Rect Strip(int department) => new Rect(department % 2 * 0.5f, 1f - (department / 2 + 1) / 8f, 0.5f, 1f / 8f);
        public static Rect Digit(int n) => new Rect((n - 1) / 8f, 0f, 1f / 8f, 0.25f);

        // ---------------------------------------------------------------- the light

        /// <summary>Hands the baked light to the shaders.</summary>
        public static void Light()
        {
            foreach (string n in new[] { "Light", "Air", "Around" }) BakedLight.Set("_Mart" + n, Find<Texture2D>("ExpressLane/" + n));
        }

        /// <summary>Whatever throws a shadow on the floor: x, z, how wide, how dark. Also lights the players' own bodies like the shop.</summary>
        public static void Shine(Vector4[] shadows)
        {
            Shader.SetGlobalVectorArray(bodies, shadows);
            if (Shader.GetGlobalVector(stage).x != 1f) Shader.SetGlobalVector(stage, new Vector4(3f, 0f, 0f, 0f)); // 1: the face-off is on, which has a light of its own
        }

        public static void Leave()
        {
            if (Shader.GetGlobalVector(stage).x != 1f) Shader.SetGlobalVector(stage, Vector4.zero);
        }
    }
}
