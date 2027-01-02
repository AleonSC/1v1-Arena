using System.Collections.Generic;
using UnityEngine;

namespace Train
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/LastTrain) and dresses them: a part's name ends in what it is made of, and TrainInk
    /// has the colours that go with that.
    /// Also hands the shaders what changes: the time, the ride, the tunnel, a shot, and where the two are for their shadows.
    /// </summary>
    public static class TrainLook
    {
        /// <summary>Low, from the right of the train. SUN_GAME in Art/LastTrain/base.py is the same: change both.</summary>
        public static readonly Vector3 Sun = new Vector3(0.86f, 0.36f, -0.36f).normalized;
        /// <summary>Where the camera beside the train cuts a mountain open: between them and it. The cut's face is at 1.35, see Ridge() in desert.py.</summary>
        const float CutAt = 1.40f;

        /// <summary>What things go with, for the grain on them.</summary>
        public enum Goes { Land, Train, Self }

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int sun = Shader.PropertyToID("_TrainSun"), ride = Shader.PropertyToID("_TrainRide"), tunnel = Shader.PropertyToID("_TrainTunnel"), shot = Shader.PropertyToID("_TrainFlash"),
            body = Shader.PropertyToID("_TrainBody"), face = Shader.PropertyToID("_TrainFace"), stare = Shader.PropertyToID("_TrainStare"), flash = Shader.PropertyToID("_Flash");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>One of the shaders in Resources/LastTrain.</summary>
        public static Shader Get(string name)
        {
            if (shaders.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Shader>("LastTrain/" + name);
            if (s == null) { Debug.LogError("Missing shader: Resources/LastTrain/" + name); s = Make.LitBase.shader; }
            return shaders[name] = s;
        }

        /// <summary>person: one of the two, who get the thickest lines. cut: opens up for the camera beside the train.</summary>
        public static Material Solid(string kind, Goes goes, bool person = false, bool cut = false)
        {
            string key = kind + " " + goes + (person ? " worn" : "") + (cut ? " cut" : "");
            if (made.TryGetValue(key, out var m) && m != null) return m;
            made[key] = m = new Material(Get("TrainSolid")) { name = "Last Train " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetFloat("_Row", TrainInk.Row(kind));
            m.SetFloat("_Goes", (float)goes);
            m.SetFloat("_Slice", cut ? 1f : 0f);
            m.SetFloat("_Person", person ? 1f : 0f);
            m.SetFloat("_Lit", kind == "Fire" || kind == "Flash" || kind == "Glow" || kind == "Streak" ? 1f : 0f);
            return m;
        }

        /// <summary>under: from where to where the tunnel is. flare: where a shot goes off, and how bright. film: the camera beside the train is on.</summary>
        public static void Set(float time, float ridden, bool film, Vector2 under, Vector4 flare, Vector4[] bodies)
        {
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            Shader.SetGlobalVector(ride, new Vector4(ridden, film ? 1f : 0f, CutAt, 0f));
            Shader.SetGlobalVector(tunnel, new Vector4(under.x, under.y, 0f, 0f));
            Shader.SetGlobalVector(shot, flare);
            Shader.SetGlobalVectorArray(body, bodies);
        }

        /// <summary>The sun from somewhere else, until the next Set.</summary>
        public static void Shine(Vector3 way, float time) => Shader.SetGlobalVector(sun, new Vector4(way.x, way.y, way.z, time));

        static readonly Vector4[] head = new Vector4[3];

        /// <summary>Eyes that do something, seen close. turn and move: from their head as it was made to where it is now. look: how far aside and down (1 is a lot), how narrow and how far shut.</summary>
        public static void Face(Quaternion turn, Vector3 move, Vector4 look)
        {
            for (int i = 0; i < 3; i++)
            {
                var axis = turn * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                head[i] = new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(axis, move));
            }
            Shader.SetGlobalVectorArray(face, head);
            Shader.SetGlobalVector(stare, look);
        }

        /// <summary>And back to eyes that only look ahead.</summary>
        public static void NoFace()
        {
            for (int i = 0; i < 3; i++) head[i] = Vector4.zero;
            Shader.SetGlobalVectorArray(face, head);
        }

        /// <summary>A new copy of a model, facing +z. who: whose colour it takes, or -1.</summary>
        public static Transform Add(string name, Transform parent, Goes goes, int who = -1, bool person = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("LastTrain/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/LastTrain/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string kind = cut > 0 ? r.name.Substring(cut + 1) : "";
                Dress(r, Solid(kind == "Dyed" ? Coat(who) : kind, goes, person, name == "Ridge"));
            }
            return holder;
        }

        /// <summary>What a player's cloth is made of.</summary>
        public static string Coat(int who) => who == 0 ? "Red" : who == 1 ? "Blue" : "Dyed";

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

        /// <summary>For a moment there is nothing but paper of them.</summary>
        public static void Flashed(Renderer r, bool on) { r.GetPropertyBlock(block); block.SetFloat(flash, on ? 1f : 0f); r.SetPropertyBlock(block); }

        static readonly Mesh[] shapes = new Mesh[4];

        /// <summary>One of the shapes made here, this frame only, for every camera.</summary>
        public static void Draw(Shape shape, string kind, Transform root, Vector3 at, Quaternion turn, Vector3 size)
        {
            var mesh = shapes[(int)shape];
            if (mesh == null)
            {
                TrainShapes.Make(shape, out var spots, out var flat, out var tris);
                shapes[(int)shape] = mesh = new Mesh { name = shape.ToString(), vertices = spots, normals = flat, triangles = tris, hideFlags = HideFlags.DontUnloadUnusedAsset };
                var white = new Color[spots.Length];
                for (int i = 0; i < white.Length; i++) white[i] = Color.white;
                mesh.colors = white;
                mesh.RecalculateBounds();
            }
            Graphics.DrawMesh(mesh, root.localToWorldMatrix * Matrix4x4.TRS(at, turn, size), Solid(kind, Goes.Self), 0, null, 0, null, false, false);
        }

        /// <summary>The ground beyond the ground: flat, that many metres from its middle to its sides.</summary>
        public static Mesh Sheet(float half)
        {
            var sand = Color.white;
            var m = new Mesh { name = "Sheet" };
            m.vertices = new[] { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.colors = new[] { sand, sand, sand, sand };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }
    }
}
