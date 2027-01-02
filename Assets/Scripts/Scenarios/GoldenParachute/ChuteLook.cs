using System.Collections.Generic;
using UnityEngine;

namespace Chute
{
    /// <summary>Brings in the models made in Blender (see Art/GoldenParachute) and gives them their materials, by the names of their meshes.</summary>
    public static class ChuteLook
    {
        public static readonly Color Gold = Make.Hex("#ffc62b"), Pale = Make.Hex("#fff3d0"), Sky = Make.Hex("#bfe3fb");
        /// <summary>Which way the sun is: SUN in Chute.cginc.</summary>
        public static readonly Vector3 Sun = new Vector3(-0.408f, 0.816f, -0.408f);

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int look = Shader.PropertyToID("_Look"), paint = Shader.PropertyToID("_Paint"), flash = Shader.PropertyToID("_Flash"), slack = Shader.PropertyToID("_Slack");

        public static Material New(string key, string shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!shaders.TryGetValue(shader, out var s) || s == null)
            {
                shaders[shader] = s = Resources.Load<Shader>("GoldenParachute/" + shader);
                if (s == null) { Debug.LogError("Missing shader: Resources/GoldenParachute/" + shader); s = Make.LitBase.shader; }
            }
            return made[key] = new Material(s) { name = "Golden Parachute " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Vector4 Finish(string surface) => surface switch { "Shiny" => new Vector4(0.8f, 0f, 0f, 0f), "Gold" => new Vector4(0.8f, 0.6f, 0f, 0f), "Cloth" => new Vector4(0.12f, 0f, 0f, 0.35f), "Glow" => new Vector4(0.4f, 0f, 1f, 0f), _ => new Vector4(0.3f, 0f, 0f, 0f) };

        static Material For(string surface)
        {
            var m = New(surface, "ChuteSolid");
            m.SetVector(look, Finish(surface));
            return m;
        }

        /// <summary>A new copy of a model, facing +z. Each of its meshes is named Part_Surface, and handed to `each` with the part.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string> each = null, bool shadows = true)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("GoldenParachute/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/GoldenParachute/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Flat";
                r.sharedMaterial = For(surface);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                each?.Invoke(r, part);
            }
            return holder;
        }

        /// <summary>A lamp: its colour, and whether it's on.</summary>
        public static void Lamp(Renderer r, MaterialPropertyBlock block, Color c, float on)
        {
            block.Clear();
            block.SetColor(paint, Color.Lerp(Make.Shade(c, 0.25f), c, on));
            block.SetVector(look, new Vector4(0.6f, 0f, on, 0f));
            r.SetPropertyBlock(block);
        }

        /// <summary>Lets something shine for a moment. flap: how much its cloth is blown about.</summary>
        public static void Shine(Renderer r, MaterialPropertyBlock block, Color c, float flap = 0f)
        {
            block.Clear();
            block.SetColor(flash, c);
            block.SetVector(slack, new Vector4(flap, 24f, 0f, 0f));
            r.SetPropertyBlock(block);
        }

        public static Renderer Mesh(string name, Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }
    }

    /// <summary>
    /// On each player's camera. The kids are lit as in the face-off (Resources/Den/DenStage.cginc), but only while this camera draws:
    /// the living room's own light has to be as it was afterwards. The streaks in the air are this one's own, too.
    /// </summary>
    public sealed class ChuteEyes : MonoBehaviour
    {
        /// <summary>Which way the air goes past, and how much of it shows.</summary>
        public Vector3 Fall = Vector3.up;
        public float Streaks;
        /// <summary>In the plane there's less light than outside.</summary>
        public float Indoors;

        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight"), fall = Shader.PropertyToID("_Fall");

        static Vector4 Light(Color c, float strength) { c = c.linear; return new Vector4(c.r * strength, c.g * strength, c.b * strength, 0f); }

        void OnPreRender()
        {
            float k = 1f - 0.45f * Indoors;
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(key, Light(new Color(1f, 0.97f, 0.92f), 1.35f * k));
            Shader.SetGlobalVector(left, Light(new Color(0.75f, 0.88f, 1f), 0.65f * k));
            Shader.SetGlobalVector(right, Light(new Color(0.75f, 0.88f, 1f), 0.65f * k));
            Shader.SetGlobalVector(fall, new Vector4(Fall.x, Fall.y, Fall.z, Streaks));
        }

        void OnPostRender() => Shader.SetGlobalVector(stage, Vector4.zero);
        void OnDisable() => Shader.SetGlobalVector(stage, Vector4.zero);
    }
}
