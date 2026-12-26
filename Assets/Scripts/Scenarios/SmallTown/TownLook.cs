using System.Collections.Generic;
using Tiny.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tiny
{
    /// <summary>Brings in what was made in Blender (see Art/SmallTown). One material does for all that's solid: the models say what they are made of.</summary>
    public static class TownLook
    {
        /// <summary>A model out of a file, with the spot it turns round and how it is turned in there (Blender's z is up).</summary>
        public sealed class Shape { public Mesh Mesh; public Vector3 Pivot, Scale; public Quaternion Rest; }

        /// <summary>How far under the roof the lamp of a house hangs, and how bright it is.</summary>
        const float LampDown = 0.92f, LampBright = 1.5f;

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, Shape>> files = new Dictionary<string, Dictionary<string, Shape>>();
        static readonly int tint = Shader.PropertyToID("_Tint"), trim = Shader.PropertyToID("_Trim"), room = Shader.PropertyToID("_Room"), lamp = Shader.PropertyToID("_Lamp"), more = Shader.PropertyToID("_More"),
            color = Shader.PropertyToID("_Color"), shape_ = Shader.PropertyToID("_Shape"), faint = Shader.PropertyToID("_Faint");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static Mesh quad;

        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("SmallTown/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/SmallTown/" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (shader == "TownSolid") { m.SetVector(tint, Vector4.one); m.SetVector(trim, Vector4.one); m.SetVector(room, Vector4.zero); m.SetVector(lamp, Vector4.zero); m.SetVector(more, new Vector4(1f, 0f, 0f, 0f)); }
            return materials[shader] = m;
        }

        /// <summary>All the parts of a file, by name.</summary>
        public static Dictionary<string, Shape> File(string name)
        {
            if (files.TryGetValue(name, out var parts)) { foreach (var p in parts.Values) if (p.Mesh == null) { parts = null; break; } if (parts != null) return parts; }
            parts = new Dictionary<string, Shape>();
            var source = Resources.Load<GameObject>("SmallTown/" + name);
            if (source == null) Debug.LogError("Missing model: Resources/SmallTown/" + name);
            else foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                parts[f.name] = new Shape { Mesh = f.sharedMesh, Pivot = f.transform.position, Rest = f.transform.rotation, Scale = f.transform.lossyScale };
            return files[name] = parts;
        }

        /// <summary>A copy of a part, with the spot it turns round on its parent's own.</summary>
        public static MeshRenderer Part(string file, string part, Transform parent)
        {
            var go = new GameObject(part);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get("TownSolid");
            Quiet(r);
            if (!File(file).TryGetValue(part, out var shape)) { Debug.LogError("Resources/SmallTown/" + file + " has no " + part); return r; }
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

        /// <summary>Its colours, and the house it stands in, or -1. glow: how bright its lamps are; edge: a rim of light; flat: how much it has been squashed; sewn: a sleeve, that bends.</summary>
        public static void Paint(Renderer r, Color one, Color two, int house = -1, float glow = 1f, float edge = 0f, float flat = 0f, bool sewn = false)
        {
            block.Clear();
            block.SetVector(tint, one);
            block.SetVector(trim, two);
            if (house >= 0)
            {
                var h = Town.Houses[house];
                block.SetVector(room, new Vector4(h.Low.x, h.Low.y, h.High.x, h.High.y));
                block.SetVector(lamp, new Vector4(h.Mid.x, h.Tall - LampDown, h.Mid.y, h.Fixed ? 0f : LampBright));
            }
            block.SetVector(more, new Vector4(glow, edge, flat, sewn ? 1f : 0f));
            r.SetPropertyBlock(block);
        }

        public static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>Something flat on the ground: see TownMark.shader. Say what it's like with Mark.</summary>
        public static MeshRenderer Flat(string name, Transform parent)
        {
            if (quad == null)
            {
                quad = new Mesh { name = "Mark", hideFlags = HideFlags.DontUnloadUnusedAsset, vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
                quad.RecalculateBounds();
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get("TownMark");
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            Quiet(r);
            return r;
        }

        /// <summary>half: as wide and as long; round: the corners of an outline, or below 0 for a soft spot; through: how much shows through things.</summary>
        public static void Mark(MeshRenderer r, Color c, Vector2 half, float round = -1f, float through = 0f)
        {
            r.transform.localScale = new Vector3(2f * (half.x + 0.6f), 1f, 2f * (half.y + 0.6f)); // the shader draws within this
            block.Clear();
            block.SetVector(color, c);
            block.SetVector(shape_, new Vector4(round < 0f ? 0f : 1f, half.x, half.y, Mathf.Max(round, 0f)));
            block.SetFloat(faint, through);
            r.SetPropertyBlock(block);
        }

        public static void Layer(Transform root, int layer) { foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
    }
}
