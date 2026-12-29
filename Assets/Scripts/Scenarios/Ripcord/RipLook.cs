using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>Brings in the models made in Blender (see Art/Ripcord), knows every colour, and hands the light to the shaders.</summary>
    public static class RipLook
    {
        /// <summary>How smooth, how much of a metal, how strongly it glows. The same table as SURFACES in Art/Ripcord/base.py.</summary>
        static readonly Dictionary<string, Vector4> surfaces = new Dictionary<string, Vector4>
        {
            { "Metal", new Vector4(0.78f, 1f, 0f, 0f) }, { "Plastic", new Vector4(0.72f, 0f, 0f, 0f) }, { "Rubber", new Vector4(0.3f, 0f, 0f, 0f) },
            { "Glow", new Vector4(0.5f, 0f, 1.7f, 0f) }, { "Deck", new Vector4(0.55f, 0.3f, 0f, 0f) },
        };

        /// <summary>What a beast glows with.</summary>
        public static Color Of(Beast b) => b switch
        {
            Beast.Phoenix => new Color(1f, 0.48f, 0.12f), Beast.Wyvern => new Color(0.16f, 0.95f, 0.76f), Beast.Tortoise => new Color(0.62f, 0.95f, 0.26f),
            Beast.Stag => new Color(0.55f, 1f, 0.80f), Beast.Mammoth => new Color(0.52f, 0.80f, 1f), _ => new Color(0.76f, 0.40f, 1f),
        };

        public static string Name(Beast b) => b switch
        {
            Beast.Phoenix => "PHOENIX", Beast.Wyvern => "WYVERN", Beast.Tortoise => "TORTOISE", Beast.Stag => "SPIRIT STAG", Beast.Mammoth => "MAMMOTH", _ => "OCTOPUS",
        };

        /// <summary>What it does.</summary>
        public static string Power(Beast b) => b switch
        {
            Beast.Phoenix => "Gust", Beast.Wyvern => "Dive", Beast.Tortoise => "Shell", Beast.Stag => "Second wind", Beast.Mammoth => "Quake", _ => "Whirlpool",
        };

        static Shader solid, spin, bowl, crowd, beast, glow;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int time = Shader.PropertyToID("_RipTime"), tone = Shader.PropertyToID("_RipTone"), lampAt = Shader.PropertyToID("_RipLampAt"), lamp = Shader.PropertyToID("_RipLamp"),
            look = Shader.PropertyToID("_Look");
        public static readonly int Tint = Shader.PropertyToID("_Tint"), Flash = Shader.PropertyToID("_Flash"), Edge = Shader.PropertyToID("_Edge"), Spin = Shader.PropertyToID("_Spin"),
            Shine = Shader.PropertyToID("_Shine"), Move = Shader.PropertyToID("_Move"), Show = Shader.PropertyToID("_Show"), Aura = Shader.PropertyToID("_Aura"),
            Blade = Shader.PropertyToID("_RipBlade"), Under = Shader.PropertyToID("_RipColor"), Wave = Shader.PropertyToID("_RipWave"), Pool = Shader.PropertyToID("_RipPool"), Own = Shader.PropertyToID("_RipBeast");

        public const int Lamps = 4;
        static readonly Vector4[] lampsAt = new Vector4[Lamps], lamps = new Vector4[Lamps];

        static Material New(string key, ref Shader shader, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (shader == null) shader = Resources.Load<Shader>("Ripcord/" + from);
            if (shader == null) { Debug.LogError("Missing shader: Resources/Ripcord/" + from); shader = Make.LitBase.shader; }
            return made[key] = new Material(shader) { name = "Ripcord " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>The one for a mesh that is named Part_Surface.</summary>
        static Material For(string surface, bool blade)
        {
            switch (surface)
            {
                case "Floor": return New("bowl", ref bowl, "RipBowl");
                case "Crowd": return New("crowd", ref crowd, "RipCrowd");
                case "Blur": return New("spin", ref spin, "RipSpin");
                case "Spirit": return New("beast", ref beast, "RipBeast");
            }
            // The blades keep their colours when the stage steps back.
            var m = New(blade ? surface + " blade" : surface, ref solid, "RipSolid");
            if (!surfaces.TryGetValue(surface, out var l)) l = surfaces["Plastic"];
            l.w = blade ? 0.75f : 0f;
            m.SetVector(look, l);
            return m;
        }
        public static Material Glow() => New("glow", ref glow, "RipGlow");

        /// <summary>A lamp for this picture: where, how far it reaches, and its light.</summary>
        public static void Light(int slot, Vector3 at, float reach, Color color, float strength)
        {
            lampsAt[slot] = new Vector4(at.x, at.y, at.z, 1f / Mathf.Max(0.1f, reach));
            lamps[slot] = Linear(color, strength);
        }

        /// <summary>house: how bright the hall is. back: how far the world steps back for a beast. wild: the crowd.</summary>
        public static void Set(float now, float beat, float house, float back, Color tint, float wild)
        {
            Shader.SetGlobalVector(time, new Vector4(now, beat, house, back));
            var t = Linear(tint, 1f);
            Shader.SetGlobalVector(tone, new Vector4(t.x, t.y, t.z, wild));
            Shader.SetGlobalVectorArray(lampAt, lampsAt);
            Shader.SetGlobalVectorArray(lamp, lamps);
        }

        public static Vector4 Linear(Color c, float strength, float w = 1f)
        {
            float To(float v) => Mathf.Pow(Mathf.Max(0f, v), 2.2f) * strength;
            return new Vector4(To(c.r), To(c.g), To(c.b), w);
        }

        /// <summary>A new copy of a model, facing +z. Its meshes are named Part_Surface: each is handed to `each` with those two.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string, string> each = null, bool blade = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Ripcord/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Ripcord/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Plastic";
                Plain(r, For(surface, blade));
                each?.Invoke(r, part, surface);
            }
            return holder;
        }

        /// <summary>These shaders do their own light and shade.</summary>
        public static void Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }
}
