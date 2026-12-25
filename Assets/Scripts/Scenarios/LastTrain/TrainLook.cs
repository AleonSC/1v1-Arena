using System.Collections.Generic;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Train) and dresses them: a part's name ends in what it is made of.
    /// Also hands the shaders what changes: the time, the ride, the tunnel, a shot, and where the two are for their shadows.
    /// </summary>
    public static class TrainLook
    {
        /// <summary>Low, from the right of the train. SUN_GAME in Art/Train/base.py is the same: change both.</summary>
        public static readonly Vector3 Sun = new Vector3(0.86f, 0.36f, -0.36f).normalized;
        /// <summary>Where the camera beside the train cuts a mountain open: between them and it. The cut's face is at 1.35, see Ridge() in desert.py.</summary>
        const float CutAt = 1.40f;

        /// <summary>What things go with, for the grain on them.</summary>
        public enum Goes { Land, Train, Self }

        /// <summary>In the order the shader counts them: see TrainSolid.</summary>
        static readonly string[] kinds = { "", "Rock", "Sand", "Leaf", "Wood", "Paint", "Iron", "Brass", "Cloth", "Leather", "Skin", "Hair", "Glow" };
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int sun = Shader.PropertyToID("_TrainSun"), ride = Shader.PropertyToID("_TrainRide"), tunnel = Shader.PropertyToID("_TrainTunnel"), shot = Shader.PropertyToID("_TrainFlash"),
            body = Shader.PropertyToID("_TrainBody"), dye = Shader.PropertyToID("_Dye"), flash = Shader.PropertyToID("_Flash");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>A player's cloth: a little deeper than their colour on the score, for the sun is on it.</summary>
        public static Color Dye(int who) => Color.Lerp(Make.PlayerColors[who], Color.black, 0.08f);

        static Material New(string key, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!shaders.TryGetValue(from, out var s) || s == null)
            {
                s = Resources.Load<Shader>("Train/" + from);
                if (s == null) { Debug.LogError("Missing shader: Resources/Train/" + from); s = Make.LitBase.shader; }
                shaders[from] = s;
            }
            return made[key] = new Material(s) { name = "Last Train " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>person: thins out right in front of an eye. cut: opens up for the camera beside the train.</summary>
        public static Material Solid(string kind, Goes goes, bool person = false, bool cut = false)
        {
            var m = New(kind + " " + goes + (person ? " worn" : "") + (cut ? " cut" : ""), "TrainSolid");
            m.SetFloat("_Kind", kind == "Dyed" ? 8 : Mathf.Max(0, System.Array.IndexOf(kinds, kind)));
            m.SetFloat("_Goes", (float)goes);
            m.SetFloat("_Slice", cut ? 1f : 0f);
            m.SetFloat("_Fade", person ? 1f : 0f);
            return m;
        }
        public static Material Sky() => New("sky", "TrainSky");

        /// <summary>under: from where to where the tunnel is. flare: where a shot goes off, and how bright. film: the camera beside the train is on.</summary>
        public static void Set(float time, float ridden, bool film, Vector2 under, Vector4 flare, Vector4[] bodies)
        {
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            Shader.SetGlobalVector(ride, new Vector4(ridden, film ? 1f : 0f, CutAt, 0f));
            Shader.SetGlobalVector(tunnel, new Vector4(under.x, under.y, 0f, 0f));
            Shader.SetGlobalVector(shot, flare);
            Shader.SetGlobalVectorArray(body, bodies);
        }

        /// <summary>A new copy of a model, facing +z. who: whose colour it takes, or -1.</summary>
        public static Transform Add(string name, Transform parent, Goes goes, int who = -1, bool person = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Train/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Train/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", kind = cut > 0 ? r.name.Substring(cut + 1) : "";
                if (part == "FaceRed" && who != 0 || part == "FaceBlue" && who != 1) { r.gameObject.SetActive(false); continue; }
                Dress(r, Solid(kind, goes, person, name == "Ridge"));
                if (kind == "Dyed" && who >= 0) Dyed(r, Dye(who));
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

        /// <summary>A joint for the parts of a model with this name, so that they can turn about a spot that isn't the model's own nought.</summary>
        public static Transform Joint(Transform holder, string part, Vector3 at)
        {
            var joint = new GameObject(part + " joint").transform;
            joint.SetParent(holder, false);
            joint.localPosition = at;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith(part + "_")) r.transform.SetParent(joint, true);
            return joint;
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
        public static void Flashed(Renderer r, float strength) { r.GetPropertyBlock(block); block.SetColor(flash, new Color(1f, 0.93f, 0.80f, strength)); r.SetPropertyBlock(block); }

        /// <summary>The ground beyond the ground: flat, that many metres from its middle to its sides.</summary>
        public static Mesh Sheet(float half)
        {
            var sand = new Color(0.80f, 0.56f, 0.37f, 1f);
            var m = new Mesh { name = "Sheet" };
            m.vertices = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.colors = new[] { sand, sand, sand, sand };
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
