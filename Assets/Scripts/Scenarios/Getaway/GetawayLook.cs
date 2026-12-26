using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pursuit
{
    /// <summary>Brings in what was made in Blender (see Art/Getaway). One material does for nearly all of it: the models say what they are made of.</summary>
    public static class GetawayLook
    {
        /// <summary>A model out of a file, and how it is turned in there (Blender's z is up). They all turn round their own middle.</summary>
        public sealed class Shape { public Mesh Mesh; public Vector3 Scale; public Quaternion Rest; }

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Dictionary<string, Shape>> files = new Dictionary<string, Dictionary<string, Shape>>();
        static readonly int tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team"), lights = Shader.PropertyToID("_Lights"), more = Shader.PropertyToID("_More");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>One of the shaders in Resources/Getaway, as a material. All of a kind share it; what differs goes in property blocks.</summary>
        public static Material Get(string shader)
        {
            if (materials.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Getaway/Getaway" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Getaway/Getaway" + shader); s = Make.LitBase.shader; }
            m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            return materials[shader] = m;
        }

        /// <summary>All the parts of a file, by name.</summary>
        public static Dictionary<string, Shape> File(string name)
        {
            if (files.TryGetValue(name, out var parts)) { foreach (var p in parts.Values) if (p.Mesh == null) { parts = null; break; } if (parts != null) return parts; }
            parts = new Dictionary<string, Shape>();
            var source = Resources.Load<GameObject>("Getaway/" + name);
            if (source == null) Debug.LogError("Missing model: Resources/Getaway/" + name);
            else foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                parts[f.name] = new Shape { Mesh = f.sharedMesh, Rest = f.transform.rotation, Scale = f.transform.lossyScale };
            return files[name] = parts;
        }

        /// <summary>A copy of a part.</summary>
        public static MeshRenderer Part(string file, string part, Transform parent, string shader = "Solid")
        {
            var go = new GameObject(part);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            Quiet(r);
            Become(r, file, part);
            return r;
        }

        /// <summary>Makes it a copy of another part.</summary>
        public static void Become(MeshRenderer r, string file, string part)
        {
            if (!File(file).TryGetValue(part, out var shape)) { Debug.LogError("Resources/Getaway/" + file + " has no " + part); return; }
            r.GetComponent<MeshFilter>().sharedMesh = shape.Mesh;
            r.transform.localRotation = shape.Rest;
            r.transform.localScale = shape.Scale;
        }

        /// <summary>An empty thing to hang parts on.</summary>
        public static Transform Joint(string name, Transform parent, Vector3 at = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        /// <summary>A mesh made by code.</summary>
        public static MeshRenderer Surface(string name, Transform parent, Mesh mesh, string shader)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Get(shader);
            Quiet(r);
            return r;
        }

        /// <summary>own: the paint, and in a how much of it. lights: head, brake, the siren's red and blue. soot: how beaten up it is. added: light it's picked out with.</summary>
        public static void Paint(Renderer r, Color own, Vector4 lamps = default, Color player = default, float glow = 0f, float soot = 0f, float added = 0f)
        {
            block.Clear();
            block.SetVector(tint, new Vector4(own.r, own.g, own.b, own.a));
            block.SetVector(team, new Vector4(player.r, player.g, player.b, glow));
            block.SetVector(lights, lamps);
            block.SetVector(more, new Vector4(0f, soot, 0f, added));
            r.SetPropertyBlock(block);
        }

        /// <summary>There are no Unity lights here and so no shadows either: what light there is comes with the shaders.</summary>
        static void Quiet(Renderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }

    /// <summary>
    /// A mesh made of nothing but quads that is put together again every frame: halos, smoke, sparks, tyre marks. The sort (made.x)
    /// tells GetawayGlow or GetawayHaze what one is.
    /// </summary>
    public sealed class GetawayQuads
    {
        public readonly Mesh Mesh;
        public readonly MeshRenderer Shown;
        readonly List<Vector3> at = new List<Vector3>(), turn = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>(), made = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> corners = new List<int>();
        int known;

        public GetawayQuads(string name, Transform parent, string shader)
        {
            Mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
            Shown = GetawayLook.Surface(name, parent, Mesh, shader);
        }

        public int Count => at.Count / 4;
        public void Clear() { at.Clear(); turn.Clear(); uv.Clear(); made.Clear(); colors.Clear(); }

        void Corner(Vector3 p, float u, float v, Color c, Vector3 n, float sort, float own) { at.Add(p); uv.Add(new Vector2(u, v)); colors.Add(c); turn.Add(n); made.Add(new Vector2(sort, own)); }

        /// <summary>Always turned to the camera. For halos and smoke, both sort 0.</summary>
        public void Facing(Vector3 mid, float wide, float high, Color c, float turned = 0f, float own = 0f)
        {
            var n = new Vector3(wide, high, turned);
            Corner(mid, -1f, -1f, c, n, 0f, own); Corner(mid, 1f, -1f, c, n, 0f, own); Corner(mid, 1f, 1f, c, n, 0f, own); Corner(mid, -1f, 1f, c, n, 0f, own);
        }

        /// <summary>Long and thin: rain (sort 4 of the haze), sparks and flames (sort 5 of the glow). along: half of it.</summary>
        public void Streak(Vector3 mid, Vector3 along, float wide, Color c, float sort)
        {
            Corner(mid, -1f, -1f, c, along, sort, wide); Corner(mid, 1f, -1f, c, along, sort, wide); Corner(mid, 1f, 1f, c, along, sort, wide); Corner(mid, -1f, 1f, c, along, sort, wide);
        }

        /// <summary>Lies where it's put. right, front: half of it each way.</summary>
        public void Flat(Vector3 mid, Vector3 right, Vector3 front, Color c, float sort, float own = 0f, float from = -1f, float to = 1f)
        {
            Corner(mid - right - front, -1f, from, c, Vector3.zero, sort, own); Corner(mid + right - front, 1f, from, c, Vector3.zero, sort, own);
            Corner(mid + right + front, 1f, to, c, Vector3.zero, sort, own); Corner(mid - right + front, -1f, to, c, Vector3.zero, sort, own);
        }

        /// <summary>From one line to another: a piece of a ribbon.</summary>
        public void Between(Vector3 left0, Vector3 right0, Vector3 left1, Vector3 right1, Color c0, Color c1, float sort, float v0, float v1)
        {
            Corner(left0, -1f, v0, c0, Vector3.zero, sort, 0f); Corner(right0, 1f, v0, c0, Vector3.zero, sort, 0f); Corner(right1, 1f, v1, c1, Vector3.zero, sort, 0f); Corner(left1, -1f, v1, c1, Vector3.zero, sort, 0f);
        }

        /// <summary>Hands it all over.</summary>
        public void Done()
        {
            Shown.enabled = at.Count > 0;
            if (at.Count == 0) return;
            int n = at.Count / 4;
            Mesh.Clear(true); // keeps what it was made of, so nothing is thrown away
            Mesh.SetVertices(at); Mesh.SetNormals(turn); Mesh.SetUVs(0, uv); Mesh.SetUVs(1, made); Mesh.SetColors(colors);
            if (n != known)
            {
                known = n;
                corners.Clear();
                for (int i = 0; i < n; i++) { int k = i * 4; corners.Add(k); corners.Add(k + 1); corners.Add(k + 2); corners.Add(k); corners.Add(k + 2); corners.Add(k + 3); }
            }
            Mesh.SetTriangles(corners, 0, false);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f); // they turn and stretch in the shader
        }

        public void Drop() => Object.Destroy(Mesh);
    }
}
