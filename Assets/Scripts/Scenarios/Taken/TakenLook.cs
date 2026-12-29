using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abduction
{
    /// <summary>Brings in what was made in Blender (see Art/Taken). One material does for nearly all of it: the models say what they are made of.</summary>
    public static class TakenLook
    {
        /// <summary>A model out of a file, with the spot it turns round and how it is turned in there (Blender's z is up).</summary>
        public sealed class Shape { public Mesh Mesh; public Vector3 Pivot, Scale; public Quaternion Rest; }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, Shape>> files = new Dictionary<string, Dictionary<string, Shape>>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team"), more = Shader.PropertyToID("_More");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Taken/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Taken/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (shader == "TakenSolid") { m.SetVector(tint, new Vector4(1f, 1f, 1f, 0f)); m.SetVector(team, Vector4.one); m.SetVector(more, Vector4.zero); }
            return materials[shader] = m;
        }
        public static Material Solid => Get("TakenSolid");

        /// <summary>All the parts of a file, by name.</summary>
        public static Dictionary<string, Shape> File(string name)
        {
            if (files.TryGetValue(name, out var parts)) { foreach (var p in parts.Values) if (p.Mesh == null) { parts = null; break; } if (parts != null) return parts; }
            parts = new Dictionary<string, Shape>();
            var source = Resources.Load<GameObject>("Taken/" + name);
            if (source == null) Debug.LogError("Missing model: Resources/Taken/" + name);
            else foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                parts[f.name] = new Shape { Mesh = f.sharedMesh, Pivot = f.transform.position, Rest = f.transform.rotation, Scale = f.transform.lossyScale };
            return files[name] = parts;
        }

        /// <summary>A copy of a part, with the spot it turns round on its parent's own.</summary>
        public static MeshRenderer Part(string file, string part, Transform parent, string shader = "TakenSolid")
        {
            var go = new GameObject(part);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            Quiet(r);
            if (!File(file).TryGetValue(part, out var shape)) { Debug.LogError("Resources/Taken/" + file + " has no " + part); return r; }
            go.AddComponent<MeshFilter>().sharedMesh = shape.Mesh;
            go.transform.localRotation = shape.Rest;
            go.transform.localScale = shape.Scale;
            return r;
        }

        public static Vector3 Pivot(string file, string part) => File(file).TryGetValue(part, out var shape) ? shape.Pivot : Vector3.zero;

        /// <summary>An empty thing to hang parts on.</summary>
        public static Transform Joint(string name, Transform parent, Vector3 at = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>
        /// The player's colour; how brightly lamps glow; how warm it is; the beam's lens; which cow it is; light it's picked out with, warm or in the player's colour.
        /// </summary>
        public static void Paint(Renderer r, Color color, float glow = 1f, float heat = 0f, float lens = 0f, float which = 0f, float light = 0f, float own = 0f)
        {
            block.Clear();
            block.SetVector(team, new Vector4(color.r, color.g, color.b, glow));
            block.SetVector(tint, new Vector4(1f, 1f, 1f, heat));
            block.SetVector(more, new Vector4(lens, which, light, own));
            r.SetPropertyBlock(block);
        }

        /// <summary>A colour as strong as ink gets, the same as Hue in Taken.cginc.</summary>
        public static Color Hue(Color c)
        {
            float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b), 0.001f);
            float K(float v) => Mathf.Clamp01(1f - (1f - v / most) * 1.45f);
            return new Color(K(c.r), K(c.g), K(c.b));
        }

        public static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A mesh made by code.</summary>
        public static MeshRenderer Surface(string name, Transform parent, Mesh mesh, Material material, bool casts = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = casts;
            Quiet(r);
            return r;
        }
    }
}
