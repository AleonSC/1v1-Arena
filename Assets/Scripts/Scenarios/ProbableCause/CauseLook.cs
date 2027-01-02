using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>Brings in what was made in Blender (see Art/ProbableCause). One material does for nearly all of it: the models say what they are made of.</summary>
    public static class CauseLook
    {
        /// <summary>A model out of a file, with the spot it turns round and how it is turned in there (Blender's z is up).</summary>
        public sealed class Shape { public Mesh Mesh; public Vector3 Pivot, Scale; public Quaternion Rest; }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, Shape>> files = new Dictionary<string, Dictionary<string, Shape>>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("ProbableCause/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/ProbableCause/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (shader == "CauseSolid") { m.SetVector(tint, new Vector4(1f, 1f, 1f, 0f)); m.SetVector(team, Vector4.one); }
            return materials[shader] = m;
        }
        public static Material Solid => Get("CauseSolid");

        /// <summary>All the parts of a file, by name.</summary>
        public static Dictionary<string, Shape> File(string name)
        {
            if (files.TryGetValue(name, out var parts)) { foreach (var p in parts.Values) if (p.Mesh == null) { parts = null; break; } if (parts != null) return parts; }
            parts = new Dictionary<string, Shape>();
            var source = Resources.Load<GameObject>("ProbableCause/" + name);
            if (source == null) Debug.LogError("Missing model: Resources/ProbableCause/" + name);
            else foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                parts[f.name] = new Shape { Mesh = f.sharedMesh, Pivot = f.transform.position, Rest = f.transform.rotation, Scale = f.transform.lossyScale };
            return files[name] = parts;
        }

        /// <summary>A copy of a part, with the spot it turns round on its parent's own.</summary>
        public static MeshRenderer Part(string file, string part, Transform parent, string shader = "CauseSolid")
        {
            var go = new GameObject(part);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            Quiet(r);
            if (!File(file).TryGetValue(part, out var shape)) { Debug.LogError("Resources/ProbableCause/" + file + " has no " + part); return r; }
            go.AddComponent<MeshFilter>().sharedMesh = shape.Mesh;
            go.transform.localRotation = shape.Rest;
            go.transform.localScale = shape.Scale;
            return r;
        }

        public static Vector3 Pivot(string file, string part) => File(file).TryGetValue(part, out var shape) ? shape.Pivot : Vector3.zero;

        /// <summary>A part on a joint of its own, where it belongs in the model.</summary>
        public static Transform Hinged(string file, string part, Transform parent, out MeshRenderer r, string shader = "CauseSolid")
        {
            var j = Joint(part + " joint", parent, Pivot(file, part));
            r = Part(file, part, j, shader);
            return j;
        }

        /// <summary>An empty thing to hang parts on.</summary>
        public static Transform Joint(string name, Transform parent, Vector3 at = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>The player's colour (or a car's own); how brightly its lamps glow; how much it's picked out for whoever looks at it.</summary>
        public static void Paint(Renderer r, Color color, float glow = 1f, float light = 0f)
        {
            block.Clear();
            block.SetVector(team, new Vector4(color.r, color.g, color.b, glow));
            block.SetVector(tint, new Vector4(1f, 1f, 1f, light));
            r.SetPropertyBlock(block);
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
