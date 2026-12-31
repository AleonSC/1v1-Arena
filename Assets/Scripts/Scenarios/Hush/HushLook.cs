using System.Collections.Generic;
using Hushed.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hushed
{
    /// <summary>A copy of something made in Blender. Its meshes are named after their part and their material: Body_Steel.</summary>
    public sealed class HushModel
    {
        public Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tints = Shader.PropertyToID("_Tints");
        bool shown = true;

        /// <summary>Somebody's five colours (coat, legs, hair, skin, extra), and how brightly what they hold shines. player: 1 or 2 for
        /// one of the two, whose extra is the scarf they're known by.</summary>
        public void Tint(Color coat, Color legs, Color hair, Color skin, Color extra, float glow = 0f, int player = 0)
        {
            colours[0] = new Vector4(player, 0f, 0f, glow); colours[1] = coat; colours[2] = legs; colours[3] = hair; colours[4] = skin; colours[5] = extra;
            block.Clear();
            block.SetVectorArray(tints, colours);
            foreach (var r in Renderers) r.SetPropertyBlock(block);
        }
        static readonly Vector4[] colours = new Vector4[6];
        static readonly int cuttable = Shader.PropertyToID("_Cuttable");

        /// <summary>For the opening film's view from above: 1 the station, 2 a lamp. See Cut in Hushed.cginc.</summary>
        public void Cuttable(int kind)
        {
            block.Clear();
            block.SetFloat(cuttable, kind);
            foreach (var r in Renderers) r.SetPropertyBlock(block);
        }

        public void Show(bool on)
        {
            if (shown == on) return;
            shown = on;
            foreach (var r in Renderers) r.enabled = on;
        }
    }

    /// <summary>Brings in what was made in Blender (see Art/Hush) and dresses it in the game's own materials.</summary>
    public static class HushLook
    {
        /// <summary>Texture, smoothness, metal, kind, and what shines: see Hushed.shader. Art/Hush/base.py has the same table.</summary>
        static readonly Dictionary<string, (string texture, Vector4 look)> table = new Dictionary<string, (string, Vector4)>
        {
            ["Wall"] = ("Tile", new Vector4(0.72f, 0f)), ["Floor"] = ("Tile", new Vector4(0.74f, 0f)), ["Dots"] = ("Dots", new Vector4(0.35f, 0f)),
            ["Steel"] = ("Metal", new Vector4(0.55f, 0.85f)), ["Metal"] = ("Metal", new Vector4(0.68f, 0.9f)), ["Concrete"] = ("Concrete", new Vector4(0.2f, 0f)),
            ["Plaster"] = ("Plaster", new Vector4(0.18f, 0f)), ["Wood"] = ("Wood", new Vector4(0.55f, 0f)), ["Leather"] = ("Leather", new Vector4(0.45f, 0f)),
            ["Fabric"] = ("Fabric", new Vector4(0.08f, 0f)), ["Paint"] = ("Smooth", new Vector4(0.6f, 0f)), ["Picture"] = ("Posters", new Vector4(0.55f, 0f, 1f)),
            ["Suit"] = ("Smooth", new Vector4(0.5f, 0f, 2f)), ["Glow"] = ("Smooth", new Vector4(0.5f, 0f, 0f, 1f)), ["Night"] = ("Smooth", new Vector4(0f, 0f, 0f, 3f)),
        };
        static readonly HashSet<string> own = new HashSet<string> { "Tile", "Dots", "Posters" };

        public const int Air = 0, OfStation = 1, OfTrain = 2;
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly int lamps = Shader.PropertyToID("_HushLamps"), mood = Shader.PropertyToID("_HushMood"), train = Shader.PropertyToID("_HushTrain"), aboard = Shader.PropertyToID("_HushAboard"), flash = Shader.PropertyToID("_HushFlash");

        static Texture2D Texture(string name)
        {
            var t = Resources.Load<Texture2D>((own.Contains(name) || own.Contains(name.Replace("Bumps", "")) ? "Hush/" : "Heist/") + name);
            if (t == null && !name.EndsWith("Bumps")) Debug.LogError("Missing texture: " + name);
            return t;
        }

        static Material Make_(string shader)
        {
            var s = Resources.Load<Shader>("Hush/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Hush/" + shader); s = Make.LitBase.shader; }
            return new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>still: where its light comes from. lit: for lamps, 2 = goes out with the carriage's.</summary>
        public static Material Get(string name, int still = Air, bool ofTrain = false)
        {
            string key = name + still + (ofTrain ? "t" : "");
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (name == "Glass") m = Make_("HushGlass");
            else
            {
                if (!table.TryGetValue(name, out var row)) { Debug.LogError("No such material: " + name); row = table["Paint"]; }
                m = Make_("Hushed");
                m.SetTexture("_Main", Texture(row.texture));
                var bumps = Texture(row.texture + "Bumps");
                if (bumps != null) m.SetTexture("_Bumps", bumps);
                var look = row.look;
                if (ofTrain && look.w == 1f) look.w = 2f;
                m.SetVector("_Look", look);
                m.SetFloat("_Still", still);
            }
            return materials[key] = m;
        }

        /// <summary>Somebody's own face and clothes, from the two pictures Art/Hush/people.py paints of them; null for anything else.</summary>
        static Material Painted(string name, int still)
        {
            string key = "painted" + name + still;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            var colour = Resources.Load<Texture2D>("Hush/People/" + name);
            if (colour == null) return null;
            m = Make_("Hushed");
            m.SetTexture("_Main", colour);
            m.SetTexture("_Bumps", Resources.Load<Texture2D>("Hush/People/" + name + "Bumps"));
            m.SetVector("_Look", table["Suit"].look);
            m.SetFloat("_Still", still);
            m.SetFloat("_Painted", 1f);
            return materials[key] = m;
        }

        /// <summary>A material that needs nothing but its shader.</summary>
        public static Material Plain(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            m = Make_(shader);
            if (shader == "HushSpark") m.SetTexture("_Letters", Resources.Load<Texture2D>("Hush/Board"));
            return materials[shader] = m;
        }

        /// <summary>A new copy of a model.</summary>
        public static HushModel Add(string name, Transform parent, int still = Air, bool ofTrain = false)
        {
            var made = new HushModel();
            made.Root = new GameObject(name).transform;
            made.Root.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Hush/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Hush/" + name); return made; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            foreach (var r in Object.Instantiate(source, made.Root, false).GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name, of = n.Substring(n.LastIndexOf('_') + 1);
                var painted = of == "Suit" ? Painted(name, still) : null;
                // Outside faces of the train are lit by wherever it is.
                r.sharedMaterial = painted != null ? painted : Get(of, n.StartsWith("Out") ? Air : still, ofTrain);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                made.Renderers.Add(r);
            }
            return made;
        }

        public static HushModel Add(string name, Transform parent, Vector3 at, float yaw, int still = Air, bool ofTrain = false)
        {
            var m = Add(name, parent, still, ofTrain);
            m.Root.localPosition = at; m.Root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return m;
        }

        /// <summary>A mesh made by code, drawn wherever the camera looks.</summary>
        public static Mesh Surface(string name, Transform parent, string shader)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, bounds = new Bounds(Vector3.zero, Vector3.one * 4000f) };
            mesh.MarkDynamic();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Plain(shader);
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mesh;
        }

        // ---------------------------------------------------------------- the light

        public static readonly Vector4[] Globes = new Vector4[Station.Lamps];

        /// <summary>Hands the baked light to the shaders.</summary>
        public static void Light()
        {
            foreach (string n in new[] { "Light", "Air", "Around", "TrainLight", "TrainAround" })
            {
                var t = Resources.Load<Texture2D>("Hush/" + n);
                if (t == null) Debug.LogError("Missing light: Resources/Hush/" + n + ".png");
                Shader.SetGlobalTexture("_Hush" + n, t);
            }
            for (int i = 0; i < Globes.Length; i++) { Globes[i] = Station.Fixtures[i]; Globes[i].w = 1f; }
        }

        public static void Shine(Vector4 how, Vector4 passing, Vector3 carriage, Vector4 sparks)
        {
            Shader.SetGlobalVectorArray(lamps, Globes);
            Shader.SetGlobalVector(mood, how);
            Shader.SetGlobalVector(train, passing);
            Shader.SetGlobalVector(aboard, carriage);
            Shader.SetGlobalVector(flash, sparks);
        }
    }
}
