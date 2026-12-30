using System.Collections.Generic;
using UnityEngine;

namespace Crash
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/CrashTest) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by. Plain textures are shared with Heist.
    /// </summary>
    public static class CrashLook
    {
        /// <summary>Texture, smoothness, metalness. base.py has the same table, with how large the textures lie.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Floor"] = ("Heist/Plaster", 0.7f, 0f), ["Concrete"] = ("Heist/Concrete", 0.32f, 0f), ["Wood"] = ("Heist/Wood", 0.55f, 0f), ["Fabric"] = ("Heist/Fabric", 0.08f, 0f),
            ["Leather"] = ("Heist/Leather", 0.45f, 0f), ["Glove"] = ("Heist/Leather", 0.4f, 0f), ["Foam"] = ("Heist/Plaster", 0.05f, 0f), ["Steel"] = ("Heist/Metal", 0.8f, 1f),
            ["Paint"] = ("Heist/Smooth", 0.6f, 0f), ["Rubber"] = ("Heist/Smooth", 0.3f, 0f), ["Vinyl"] = ("Heist/Smooth", 0.52f, 0f), ["Visor"] = ("Heist/Smooth", 0.97f, 0.25f),
            ["Glow"] = ("Heist/Smooth", 0.5f, 0f), ["Decal"] = ("CrashTest/Decals", 0.4f, 0f), ["Screen"] = ("CrashTest/Decals", 0.5f, 0f),
        };

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static Shader solid, glass;
        static readonly int power = Shader.PropertyToID("_CrashPower"), eyes = Shader.PropertyToID("_CrashEyes");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("CrashTest/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/CrashTest/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null) { solid = Load("Crash"); glass = Load("CrashGlass"); }
            Shader.SetGlobalTexture("_CrashLight", Resources.Load<Texture2D>("CrashTest/Light"));
            Shader.SetGlobalTexture("_CrashAround", Resources.Load<Texture2D>("CrashTest/Around"));
            Light(1f, 1f);
            Eyes(-1);
        }

        /// <summary>How strong all light is, and how much of it comes from the one light that throws shadows.</summary>
        public static void Light(float all, float shadows) => Shader.SetGlobalVector(power, new Vector4(all, shadows, 0f, 0f));

        /// <summary>Who is about to look (-1: nobody in particular): their own head isn't drawn. The neck is cut at this height.</summary>
        public static void Eyes(int player) => Shader.SetGlobalVector(eyes, new Vector4(player < 0 ? -9f : player, NeckCut, 0f, 0f));
        const float NeckCut = 1.5f;

        static Material Get(string name, bool building)
        {
            var all = building ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            if (name == "Glass") return all[name] = new Material(glass) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (!Table.TryGetValue(name, out var row)) row = ("Heist/Smooth", 0.5f, 0f);
            bool picture = name == "Decal" || name == "Screen";
            m = new Material(solid) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_Main", Resources.Load<Texture2D>(row.texture));
            if (!picture) m.SetTexture("_Bumps", Resources.Load<Texture2D>(row.texture + "Bumps"));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, picture ? 1f : 0f, name == "Glow" ? 1f : name == "Screen" ? 2f : 0f));
            m.SetFloat("_Still", building ? 1f : 0f);
            return all[name] = m;
        }

        /// <summary>A new copy of a model, facing +z.</summary>
        public static CrashModel Add(string name, Transform parent, Vector3 at = default, float yaw = 0f, bool building = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var source = Resources.Load<GameObject>("CrashTest/" + name);
            var model = new CrashModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/CrashTest/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = Get(made, building);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                // The room's own shadows are in its light already.
                if (building || made == "Glass" || made == "Glow") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                model.Add(part, r);
            }
            return model;
        }
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class CrashModel
    {
        /// <summary>As many wounds as the shader knows about.</summary>
        public const int MostWounds = 16;

        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly Dictionary<string, List<Renderer>> parts = new Dictionary<string, List<Renderer>>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tinted = Shader.PropertyToID("_Tint"), glowing = Shader.PropertyToID("_Glow"), stained = Shader.PropertyToID("_Stain"), owned = Shader.PropertyToID("_Owner"),
            woundCount = Shader.PropertyToID("_WoundCount"), woundAt = Shader.PropertyToID("_Wounds"), woundWay = Shader.PropertyToID("_WoundWays");

        public CrashModel(Transform root) => Root = root;

        public void Add(string part, Renderer r)
        {
            Renderers.Add(r);
            if (!parts.TryGetValue(part, out var all)) parts[part] = all = new List<Renderer>();
            all.Add(r);
        }

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <summary>Shows one part and hides another.</summary>
        public void Show(string part, bool on)
        {
            if (parts.TryGetValue(part, out var all)) foreach (var r in all) r.enabled = on;
        }

        /// <summary>The player's colour, on what was painted to take it. flash: extra light on all of it.</summary>
        public CrashModel Tint(Color color, float flash = 0f)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(tinted, color);
                block.SetColor(glowing, new Color(flash, flash, flash, 1f));
                r.SetPropertyBlock(block);
            }
            return this;
        }

        /// <summary>How strongly its lamps shine: 1 as they were painted.</summary>
        public void Lamps(float strength)
        {
            if (Mathf.Abs(strength - lamps) < 0.004f) return;
            lamps = strength;
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(glowing, new Color(0f, 0f, 0f, strength));
                r.SetPropertyBlock(block);
            }
        }
        float lamps = -1f;

        /// <summary>Whose body this is part of: see CrashLook.Eyes.</summary>
        public CrashModel Owner(int player)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(owned, player);
                r.SetPropertyBlock(block);
            }
            return this;
        }

        /// <summary>Places on the body as it was modelled (w: how far each has soaked) and the ways the blade went in. Both arrays hold MostWounds.</summary>
        public void Wounds(Vector4[] at, Vector4[] ways, int count, Color stain)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(woundCount, count);
                block.SetVectorArray(woundAt, at);
                block.SetVectorArray(woundWay, ways);
                block.SetColor(stained, stain);
                r.SetPropertyBlock(block);
            }
        }
    }
}
