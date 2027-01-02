using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rainbow
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/RainbowsEnd) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class RainLook
    {
        /// <summary>Towards the sun. The models' shadows are baked for exactly this: SUN_GAME in Art/RainbowsEnd/base.py.</summary>
        public static readonly Vector3 Sun = new Vector3(-0.50f, 0.60f, -0.62f).normalized;

        /// <summary>What RainSolid.shader calls each material, and whether both sides of it are seen.</summary>
        static readonly Dictionary<string, (float kind, bool thin)> Table = new Dictionary<string, (float, bool)>
        {
            ["Grass"] = (1f, false), ["Rock"] = (2f, false), ["Wood"] = (3f, false), ["Leather"] = (3f, false), ["Leaf"] = (4f, true),
            ["Cloth"] = (5f, true), ["Hair"] = (5f, false), ["Coat"] = (6f, true), ["Skin"] = (7f, false), ["Paint"] = (8f, false),
            ["Gold"] = (9f, false), ["Iron"] = (10f, false), ["Cloud"] = (11f, false), ["Glow"] = (12f, false), ["Burlap"] = (13f, false),
        };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, bow, sky, beam;
        static readonly int sun = Shader.PropertyToID("_RainSun"), wind = Shader.PropertyToID("_RainWind"), body = Shader.PropertyToID("_RainBody"), balls = Shader.PropertyToID("_RainBall");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("RainbowsEnd/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/RainbowsEnd/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid != null) return;
            solid = Load("RainSolid"); bow = Load("RainBow"); sky = Load("RainSky"); beam = Load("RainBeam");
        }

        /// <summary>The time and the wind, and what throws a shadow: see Rainbow.cginc.</summary>
        public static void Now(float time, float gust, Vector4[] bodies, Vector4[] hammers)
        {
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            Shader.SetGlobalVector(wind, new Vector4(gust, 0f, 0f, 0f));
            Shader.SetGlobalVectorArray(body, bodies);
            Shader.SetGlobalVectorArray(balls, hammers);
        }

        static Material New(string key, Shader shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(shader) { name = key, enableInstancing = true, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>own: a material of its own, for what has its own colour or is bent out of shape.</summary>
        public static Material Get(string of, string own = "")
        {
            if (of == "Bow") return New("Bow", bow);
            var m = New(of + own, solid);
            if (!Table.TryGetValue(of, out var row)) row = Table["Paint"];
            m.SetFloat("_Kind", row.kind);
            m.SetFloat("_Cull", (float)(row.thin ? UnityEngine.Rendering.CullMode.Off : UnityEngine.Rendering.CullMode.Back));
            return m;
        }

        public static Material Sky => New("Sky", sky);

        /// <summary>Light on nothing at all. shape: see RainBeam.shader.</summary>
        public static Material Beam(string own, float shape, Color color)
        {
            var m = New("Beam" + own, beam);
            m.SetFloat("_Shape", shape);
            m.SetColor("_Color", color);
            return m;
        }

        /// <summary>
        /// A new copy of a model, facing +z. own: if not empty, it has its own materials. Each of its pieces goes to `each` with
        /// the name of its part.
        /// </summary>
        public static Transform Put(string name, Transform parent, string own = "", Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("RainbowsEnd/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/RainbowsEnd/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                r.sharedMaterial = Get(cut > 0 ? r.name.Substring(cut + 1) : "Paint", own);
                Plain(r);
                each?.Invoke(r, cut > 0 ? r.name.Substring(0, cut) : "Body");
            }
            return holder;
        }

        /// <summary>These shaders do their own light and shade.</summary>
        public static void Plain(Renderer r)
        {
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Hangs a part of a model on a joint, exactly as it lay in the model with that joint at the middle.</summary>
        public static void Hang(Renderer r, Transform holder, Transform joint)
        {
            var t = r.transform;
            Quaternion turn = Quaternion.Inverse(holder.rotation) * t.rotation;
            Vector3 at = holder.InverseTransformPoint(t.position), size = t.lossyScale;
            t.SetParent(joint, false);
            t.localPosition = at; t.localRotation = turn; t.localScale = size;
        }

        /// <summary>A flat sheet of light, one metre each way.</summary>
        public static Transform Sheet(string name, Transform parent, Material look)
        {
            var go = Make.Shape(PrimitiveType.Quad);
            go.name = name;
            Make.StripCollider(go);
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = look;
            Plain(r);
            return go.transform;
        }
    }
}
