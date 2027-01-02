using System.Collections.Generic;
using Claim.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Claim
{
    /// <summary>
    /// Claim Jumpers' materials and models. The models come out of Blender (Art/ClaimJumpers) and keep their names there: Part_Material.
    /// Everything has shaders of its own, in Resources/ClaimJumpers: no Unity lights, but a sun with shade from every asteroid, the glow of
    /// the planet and a handful of lamps, all handed over by Set().
    /// </summary>
    public static class ClaimLook
    {
        /// <summary>Straight over the middle and a little to one side, so that neither player has it in their eyes.</summary>
        public static readonly Vector3 Sun = new Vector3(0f, 0.8f, 0.42f).normalized;

        public static readonly Color Red = Make.Hex("#ff4a3d"), Blue = Make.Hex("#3fa2ff"), Gold = Make.Hex("#ffc861"), Hot = Make.Hex("#ff8a2a"), Ice = Make.Hex("#7fe9ff");
        public static Color Of(int player) => player == 0 ? Red : Blue;
        /// <summary>Iron, gold, crystal, the nugget.</summary>
        public static readonly Color[] Ores = { Make.Hex("#ff9a5c"), Make.Hex("#ffd23c"), Make.Hex("#7fe9ff"), Make.Hex("#ffe27a") };
        public static readonly string[] Names = { "Iron", "Gold", "Crystal", "Nugget" };

        const int Rocks = 13, Lamps = 8;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int sun = Shader.PropertyToID("_ClaimSun"), rocks = Shader.PropertyToID("_ClaimRocks"), lampAt = Shader.PropertyToID("_ClaimLampAt"), lampColor = Shader.PropertyToID("_ClaimLampColor"), haze = Shader.PropertyToID("_ClaimNebula");
        static readonly int team = Shader.PropertyToID("_Team"), state = Shader.PropertyToID("_State"), more = Shader.PropertyToID("_More"), bones = Shader.PropertyToID("_Bones");
        static readonly Vector4[] stones = new Vector4[Rocks], at = new Vector4[Lamps], lit = new Vector4[Lamps];
        static int lamps;

        static Material New(string shader)
        {
            if (made.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("ClaimJumpers/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/ClaimJumpers/" + shader); s = Make.LitBase.shader; }
            return made[shader] = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        public static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("ClaimJumpers/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/ClaimJumpers/" + name);
            return t;
        }

        public static Material Skin() => New("ClaimSkin");
        public static Material Glow() => New("ClaimGlow");
        public static Material Suit() => New("ClaimSuit");
        /// <summary>What is made of the big plates.</summary>
        public static Material Hull() { var m = New("ClaimHull"); m.mainTexture = Picture("Hull"); return m; }
        public static Material Rock() { var m = New("ClaimRock"); m.mainTexture = Picture("Rock"); return m; }
        public static Material Sky() { var m = New("ClaimSky"); m.mainTexture = Picture("Planet"); m.SetTexture("_Rings", Picture("Rings")); return m; }

        // ---------------------------------------------------------------- light

        /// <summary>Lamps are lit anew for every picture.</summary>
        public static void Dark() => lamps = 0;

        /// <summary>The first few that ask for it get to light up what is around them.</summary>
        public static void Lamp(Vector3 where, Color c, float bright, float reach)
        {
            if (lamps >= Lamps || bright <= 0.01f) return;
            at[lamps] = new Vector4(where.x, where.y, where.z, reach);
            lit[lamps++] = new Vector4(c.r, c.g, c.b, bright);
        }

        /// <summary>Hands everything to the shaders that all of them share.</summary>
        public static void Set(Field field, float time)
        {
            for (int k = 0; k < Rocks; k++)
            {
                var r = k < field.Rocks.Count ? field.Rocks[k] : null;
                stones[k] = r != null ? new Vector4(r.Pos.x, r.Pos.y, r.Pos.z, r.Size * 0.98f) : new Vector4(0f, -9999f, 0f, 0.1f);
            }
            for (int k = lamps; k < Lamps; k++) { at[k] = new Vector4(0f, -9999f, 0f, 1f); lit[k] = Vector4.zero; }
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            Shader.SetGlobalVectorArray(rocks, stones);
            Shader.SetGlobalVectorArray(lampAt, at);
            Shader.SetGlobalVectorArray(lampColor, lit);
            Shader.SetGlobalTexture(haze, Picture("Nebula"));
        }

        /// <summary>For one thing: whose it is; a flash of white, how hot it is, how brightly its lamps shine, whether it is jammed; how full its silo is;
        /// whether you see through it when it is close to the camera.</summary>
        public static void Dress(MaterialPropertyBlock b, Color whose, float flash = 0f, float heat = 0f, float lampsOn = 1f, float jammed = 0f, float full = 0f, bool thin = false)
        {
            b.SetVector(team, whose);
            b.SetVector(state, new Vector4(flash, heat, lampsOn, jammed));
            b.SetVector(more, new Vector4(full, thin ? 1f : 0f, 0f, 0f));
        }

        public static void Bend(MaterialPropertyBlock b, Matrix4x4[] with) => b.SetMatrixArray(bones, with);

        // ---------------------------------------------------------------- models

        static GameObject Source(string file)
        {
            var source = Resources.Load<GameObject>("ClaimJumpers/" + file);
            if (source == null) Debug.LogError("Missing model: Resources/ClaimJumpers/" + file);
            return source;
        }

        /// <summary>One part of a model: its mesh, and how that lies in its file.</summary>
        public static bool Part(string file, string part, out Mesh mesh, out Matrix4x4 lies)
        {
            mesh = null; lies = Matrix4x4.identity;
            var source = Source(file);
            if (source == null) return false;
            foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                if (f.name.StartsWith(part + "_")) { mesh = f.sharedMesh; lies = f.transform.localToWorldMatrix; return true; }
            Debug.LogError("Missing part: " + part + " in Resources/ClaimJumpers/" + file);
            return false;
        }

        /// <summary>A copy of one part, facing +z, under a holder of its own.</summary>
        public static Renderer Put(string file, string part, Transform parent, Material material)
        {
            var holder = new GameObject(part);
            holder.transform.SetParent(parent, false);
            var body = new GameObject("Mesh");
            body.transform.SetParent(holder.transform, false);
            if (Part(file, part, out var mesh, out var lies))
            {
                body.transform.localPosition = lies.GetColumn(3);
                body.transform.localRotation = lies.rotation;
                body.transform.localScale = lies.lossyScale;
            }
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = body.AddComponent<MeshRenderer>();
            Plain(r, material);
            return r;
        }

        /// <summary>These shaders do their own light and shade.</summary>
        public static void Plain(Renderer r, Material material)
        {
            r.sharedMaterial = material;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public static Renderer Hold(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            Plain(r, material);
            return r;
        }
    }
}
