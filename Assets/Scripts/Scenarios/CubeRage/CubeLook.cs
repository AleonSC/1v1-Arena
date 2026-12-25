using System.Collections.Generic;
using Cubes.Sim;
using UnityEngine;

namespace Cubes
{
    /// <summary>Brings in the models made in Blender (see Art/CubeRage), and knows every colour.</summary>
    public static class CubeLook
    {
        /// <summary>By face, as in Puzzle.Ways. base.py has the same.</summary>
        public static readonly Color[] Stickers = { Make.Hex("#d42a24"), Make.Hex("#ff7a12"), Make.Hex("#f4f4ee"), Make.Hex("#ffd21f"), Make.Hex("#1f5fd6"), Make.Hex("#18a34a") };

        static Shader room, solid, ghost;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int look = Shader.PropertyToID("_Look"), light = Shader.PropertyToID("_Light"), flash = Shader.PropertyToID("_Flash");
        static readonly int[] stickers = { Shader.PropertyToID("_First"), Shader.PropertyToID("_Second"), Shader.PropertyToID("_Third") };

        static Material New(string key, ref Shader shader, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (shader == null) shader = Resources.Load<Shader>("CubeRage/" + from);
            if (shader == null) { Debug.LogError("Missing shader: Resources/CubeRage/" + from); shader = Make.LitBase.shader; }
            return made[key] = new Material(shader) { name = "Cube Rage " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>The one for a mesh that is named Part_Surface.</summary>
        static Material For(string surface)
        {
            if (surface == "Cube") return New("plastic", ref solid, "CubeSolid");
            var m = New(surface, ref room, "CubeRoom");
            // How smooth it is; or that it needs no light, and how bright it is then.
            m.SetVector(look, surface switch { "Planks" => new Vector4(0.62f, 0f), "Wood" => new Vector4(0.5f, 0f), "Plaster" => new Vector4(0.15f, 0f), "Glow" => new Vector4(0f, 1f, 1.5f), "Chalk" => new Vector4(0f, 1f, 0.8f), _ => new Vector4(0.35f, 0f) });
            var picture = surface == "Planks" || surface == "Wood" || surface == "Plaster" ? Resources.Load<Texture2D>("CubeRage/" + surface) : null;
            if (picture != null) m.mainTexture = picture;
            m.SetTexture(light, Resources.Load<Texture2D>("CubeRage/Light"));
            return m;
        }

        public static Material Ghost() => New("ghost", ref ghost, "CubeGhost");

        /// <summary>A new copy of a model, facing +z. Each of its meshes is named Part_Surface, and handed to `each` with the part.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("CubeRage/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/CubeRage/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Flat";
                r.sharedMaterial = For(surface);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                // The room's own shadows are in its light already.
                r.shadowCastingMode = surface == "Cube" ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                each?.Invoke(r, part);
            }
            return holder;
        }

        /// <summary>Gives a piece its stickers (or none of its own: -1), and lets it shine.</summary>
        public static void Paint(Renderer r, MaterialPropertyBlock block, int piece, Color shine)
        {
            block.Clear();
            for (int k = 0; piece >= 0 && k < Puzzle.On[piece].Length; k++) block.SetColor(stickers[k], Stickers[Puzzle.On[piece][k]]);
            block.SetColor(flash, shine);
            r.SetPropertyBlock(block);
        }
    }

    /// <summary>
    /// On each player's camera. The kids are lit as in the face-off (Resources/Den/DenStage.cginc), but only while this camera draws:
    /// the living room's own light has to be as it was afterwards.
    /// </summary>
    public sealed class CubeEyes : MonoBehaviour
    {
        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight");

        static Vector4 Light(Color c, float strength) { c = c.linear; return new Vector4(c.r * strength, c.g * strength, c.b * strength, 0f); }

        void OnPreRender()
        {
            // The windows are where that light has its front.
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(key, Light(new Color(1f, 0.97f, 0.93f), 1.15f));
            Shader.SetGlobalVector(left, Light(new Color(1f, 0.90f, 0.78f), 0.42f));
            Shader.SetGlobalVector(right, Light(new Color(0.95f, 0.93f, 0.90f), 0.42f));
        }

        void OnPostRender() => Shader.SetGlobalVector(stage, Vector4.zero);
        void OnDisable() => Shader.SetGlobalVector(stage, Vector4.zero);
    }
}
