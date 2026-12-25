using System.Collections.Generic;
using UnityEngine;

namespace Wire
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Tightrope) and dresses them: a part's name ends in what it is made of.
    /// Also hands the shaders what changes: the time, the rope, the wind.
    /// </summary>
    public static class WireLook
    {
        /// <summary>Straight across the rope, so that it's in nobody's eyes. SUN in Art/Tightrope/base.py is the same: change both.</summary>
        public static readonly Vector3 Sun = new Vector3(0.74f, 0.67f, 0f).normalized;
        public const float River = -30f;
        /// <summary>What a flag hangs from, over the deck. See Deck() in Art/Tightrope/gorge.py.</summary>
        const float FlagTop = 2.84f;

        /// <summary>In the order the shader counts them: see WireSolid.</summary>
        static readonly string[] kinds = { "", "Rock", "Leaf", "Wood", "Rope", "Cloth", "Skin", "Hair", "Gloss", "Cane" };
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int sun = Shader.PropertyToID("_WireSun"), load = Shader.PropertyToID("_WireLoad"), sway = Shader.PropertyToID("_WireSway"), river = Shader.PropertyToID("_WireRiver"),
            dye = Shader.PropertyToID("_Dye"), moves = Shader.PropertyToID("_Moves"), flash = Shader.PropertyToID("_Flash"), tint = Shader.PropertyToID("_Tint");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>A player's cloth: a little deeper than their colour on the score, for the sun is on it.</summary>
        public static Color Dye(int who) => Color.Lerp(Make.PlayerColors[who], Color.black, 0.08f);

        static Material New(string key, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!shaders.TryGetValue(from, out var s) || s == null)
            {
                s = Resources.Load<Shader>("Tightrope/" + from);
                if (s == null) { Debug.LogError("Missing shader: Resources/Tightrope/" + from); s = Make.LitBase.shader; }
                shaders[from] = s;
            }
            return made[key] = new Material(s) { name = "Tightrope " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>person: thins out right in front of an eye.</summary>
        public static Material Solid(string kind, bool person = false)
        {
            var m = New(kind + (person ? " worn" : ""), "WireSolid");
            m.SetFloat("_Kind", kind == "Dyed" ? 5 : Mathf.Max(0, System.Array.IndexOf(kinds, kind)));
            m.SetFloat("_Fade", person ? 1f : 0f);
            return m;
        }
        public static Material Sky() => New("sky", "WireSky");
        public static Material Water() => New("river", "WireRiver");
        public static Material Mist(int n, float high, float thick)
        {
            var m = New("mist " + n, "WireVeil");
            m.SetFloat("_Kind", 0f);
            m.SetColor("_Tint", new Color(1f, 1f, 1f, thick));
            m.SetVector("_Drift", new Vector4(0.9f, 0.35f, 0.045f, high * 3.1f));
            return m;
        }
        public static Material Streak() { var m = New("streak", "WireVeil"); m.SetFloat("_Kind", 1f); return m; }

        public static void Set(WireRope rope, float wind)
        {
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, rope.Time));
            Shader.SetGlobalVector(load, new Vector4(rope.Load[0].z, rope.Load[0].y, rope.Load[1].z, rope.Load[1].y));
            Shader.SetGlobalVector(sway, new Vector4(rope.Load[0].x, rope.Load[1].x, WireRope.Half, wind));
            Shader.SetGlobalVector(river, new Vector4(River, 0f, 0f, 0f));
        }

        /// <summary>A new copy of a model, facing +z. who: whose colour it takes, or -1.</summary>
        public static Transform Add(string name, Transform parent, int who = -1, bool person = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Tightrope/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Tightrope/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", kind = cut > 0 ? r.name.Substring(cut + 1) : "";
                if (part == "HairRed" && who != 0 || part == "HairBlue" && who != 1) { r.gameObject.SetActive(false); continue; }
                Dress(r, Solid(kind, person));
                r.GetPropertyBlock(block);
                block.SetColor(dye, kind == "Dyed" && who >= 0 ? Dye(who) : Color.white);
                block.SetVector(moves, name == "Rope" ? new Vector4(1f, 0f, 0f, 0f) : part == "Flag" ? new Vector4(2f, 0f, 0f, FlagTop) : Vector4.zero);
                r.SetPropertyBlock(block);
            }
            return holder;
        }

        static void Dress(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            // The shaders have a light of their own.
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        public static MeshRenderer Shape(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            Dress(r, material);
            return r;
        }

        public static void Dyed(Renderer r, Color c) { r.GetPropertyBlock(block); block.SetColor(dye, c); r.SetPropertyBlock(block); }
        public static void Flashed(Renderer r, float strength) { r.GetPropertyBlock(block); block.SetColor(flash, new Color(1f, 0.96f, 0.86f, strength)); r.SetPropertyBlock(block); }
        public static void Tinted(Renderer r, Color c) { r.GetPropertyBlock(block); block.SetColor(tint, c); r.SetPropertyBlock(block); }

        /// <summary>A flat square, lying down, that many metres from its middle to its sides.</summary>
        public static Mesh Sheet(float half)
        {
            var m = new Mesh { name = "Sheet" };
            m.vertices = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>The ball that the sky is on.</summary>
        public static Mesh Dome(float radius)
        {
            const int rows = 16, cols = 32;
            var at = new Vector3[(rows + 1) * (cols + 1)];
            var tris = new List<int>();
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    float a = Mathf.PI * i / rows, b = Mathf.PI * 2f * j / cols;
                    at[i * (cols + 1) + j] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * radius;
                    if (i == rows || j == cols) continue;
                    int k = i * (cols + 1) + j;
                    tris.AddRange(new[] { k, k + 1, k + cols + 1, k + 1, k + cols + 2, k + cols + 1 });
                }
            var m = new Mesh { name = "Dome", vertices = at };
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
