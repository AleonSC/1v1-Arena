using System.Collections.Generic;
using Den;
using UnityEngine;

namespace Bridge
{
    /// <summary>Brings in the models made in Blender (see Art/TheHandoff). The cases and what's in them are of the living room's materials, the bridge has its own.</summary>
    public static class BridgeLook
    {
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, air;

        static Shader Load(ref Shader shader, string name)
        {
            if (shader == null) shader = Resources.Load<Shader>("TheHandoff/" + name);
            if (shader != null) return shader;
            Debug.LogError("Missing shader: Resources/TheHandoff/" + name);
            return shader = Make.LitBase.shader;
        }

        static Material New(string key, Shader shader, string slot, float kind)
        {
            var m = new Material(shader) { name = "Bridge " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_Fog", Resources.Load<Texture2D>("TheHandoff/Fog"));
            m.SetFloat(slot, kind);
            return made[key] = m;
        }

        /// <summary>Iron, Stone, Lamp or Far, as the meshes are named.</summary>
        public static Material Solid(string surface)
        {
            if (made.TryGetValue(surface, out var m) && m != null) return m;
            m = New(surface, Load(ref solid, "Bridge"), "_Kind", surface == "Iron" ? 0f : surface == "Stone" ? 1f : surface == "Lamp" ? 2f : 3f);
            m.mainTexture = Resources.Load<Texture2D>("TheHandoff/Far");
            return m;
        }

        /// <summary>One sheet of fog: 0 behind the bridge, 1 behind the players, 2 before them.</summary>
        public static Material Air(int sheet)
        {
            if (made.TryGetValue("Air" + sheet, out var m) && m != null) return m;
            m = New("Air" + sheet, Load(ref air, "BridgeAir"), "_Sheet", sheet);
            m.renderQueue = 2990 + sheet;
            return m;
        }

        /// <summary>A new copy of a model, facing +z.</summary>
        public static DenModel Put(string name, Transform parent)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var model = new DenModel(holder);
            var source = Resources.Load<GameObject>("TheHandoff/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/TheHandoff/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = surface == "Iron" || surface == "Stone" || surface == "Lamp" ? Solid(surface) : DenLook.Get(surface, false);
                Plain(r);
                model.Add(part, surface, r);
            }
            return model;
        }

        static void Plain(Renderer r)
        {
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>A picture that stands across the bridge, facing the camera.</summary>
        public static void Sheet(Transform parent, Material m, Vector3 middle, float wide, float high)
        {
            var go = Make.Shape(PrimitiveType.Quad);
            Make.StripCollider(go);
            go.name = m.name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = middle;
            go.transform.localScale = new Vector3(wide, high, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            Plain(r);
        }
    }

    /// <summary>
    /// On the camera. The players and their cases are lit as in the face-off (Resources/Den/DenStage.cginc), but only while this
    /// camera draws: the living room's own light has to be as it was afterwards.
    /// </summary>
    public sealed class BridgeEyes : MonoBehaviour
    {
        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight"), fire = Shader.PropertyToID("_DenFire");
        static readonly Vector4[] none = new Vector4[2];
        readonly Vector4[] shine = new Vector4[2];

        /// <summary>Where the gold is and how strongly it shines; and how bright the lamps are.</summary>
        public readonly Vector4[] Gold = new Vector4[2];
        public float Lamp = 1f;

        static Vector4 Light(float r, float g, float b, float strength) => new Vector4(r * strength, g * strength, b * strength, 0f);

        void OnPreRender()
        {
            // The night is in front of them, and the lamp behind.
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(key, Light(0.62f, 0.78f, 1f, 0.52f));
            Shader.SetGlobalVector(left, Light(1f, 0.62f, 0.30f, 0.58f * Lamp));
            Shader.SetGlobalVector(right, Light(1f, 0.62f, 0.30f, 0.58f * Lamp));
            for (int i = 0; i < 2; i++) { shine[i] = Gold[i]; shine[i].w *= 0.055f; }
            Shader.SetGlobalVectorArray(fire, shine);
        }

        void OnPostRender() => Off();
        void OnDisable() => Off();

        static void Off()
        {
            Shader.SetGlobalVector(stage, Vector4.zero);
            Shader.SetGlobalVectorArray(fire, none);
        }
    }
}
