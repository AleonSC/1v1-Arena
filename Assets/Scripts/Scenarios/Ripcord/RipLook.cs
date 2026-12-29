using System.Collections.Generic;
using Rip.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rip
{
    /// <summary>Brings in the models made in Blender (see Art/Ripcord), knows every colour, and tells the shaders which tones a place is drawn in.</summary>
    public static class RipLook
    {
        /// <summary>How smooth, how much of a metal, how strongly it glows. The same table as SURFACES in Art/Ripcord/base.py.</summary>
        static readonly Dictionary<string, Vector4> surfaces = new Dictionary<string, Vector4>
        {
            { "Metal", new Vector4(0.78f, 1f, 0f, 0f) }, { "Plastic", new Vector4(0.72f, 0f, 0f, 0f) }, { "Rubber", new Vector4(0.3f, 0f, 0f, 0f) },
            { "Glow", new Vector4(0.5f, 0f, 1.7f, 0f) }, { "Deck", new Vector4(0.55f, 0.3f, 0f, 0f) },
        };

        static Color Rgb(uint hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        /// <summary>What a beast shines with.</summary>
        public static Color Of(Beast b) => b switch
        {
            Beast.Phoenix => Rgb(0xff9a2e), Beast.Wyvern => Rgb(0x35ffd0), Beast.Tortoise => Rgb(0xa8ff5a), Beast.Stag => Rgb(0xb8ffe0), Beast.Mammoth => Rgb(0x8fd8ff), _ => Rgb(0xd07bff),
        };

        public static readonly Color Ink = Rgb(0x10121f), Paper = Rgb(0xfffaf0);

        /// <summary>A player's own colour, and the dark end of it.</summary>
        public static Color Player(int p) => p == 0 ? Rgb(0xff5c52) : Rgb(0x479eff);
        public static Color Bright(int p) => p == 0 ? Rgb(0xff6a3c) : Rgb(0x3f9bff);
        public static Color Deep(int p) => p == 0 ? Rgb(0x6a0f1c) : Rgb(0x0c2a78);

        public static Color Of(Shout s) => s switch { Shout.Attack => Rgb(0xff6a3c), Shout.Counter => Rgb(0xffc62e), Shout.Defend => Rgb(0x5aa8ff), Shout.Flee => Rgb(0x5fdc7a), _ => Color.white };
        public static string Word(Shout s) => s switch { Shout.Attack => "ATTACK", Shout.Counter => "COUNTER", Shout.Defend => "DEFEND", Shout.Flee => "FLEE", _ => "" };

        public static string Name(Beast b) => b switch
        {
            Beast.Phoenix => "PHOENIX", Beast.Wyvern => "WYVERN", Beast.Tortoise => "TORTOISE", Beast.Stag => "SPIRIT STAG", Beast.Mammoth => "MAMMOTH", _ => "OCTOPUS",
        };

        /// <summary>What it does.</summary>
        public static string Power(Beast b) => b switch
        {
            Beast.Phoenix => "Gust", Beast.Wyvern => "Dive", Beast.Tortoise => "Shell", Beast.Stag => "Second wind", Beast.Mammoth => "Quake", _ => "Whirlpool",
        };

        /// <summary>What dust is like in a place.</summary>
        public static Color Dust(Place p) => p == Place.Canyon ? Rgb(0xf7dfb4) : Rgb(0x8f86ac);

        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static int Id(string name) => Shader.PropertyToID(name);
        static readonly int time = Id("_RipTime"), lampAt = Id("_RipLampAt"), lamp = Id("_RipLamp"), look = Id("_Look");
        public static readonly int Tint = Id("_Tint"), Flash = Id("_Flash"), Edge = Id("_Edge"), Spin = Id("_Spin"), Shine = Id("_Shine"), Move = Id("_Move"), Show = Id("_Show"), Aura = Id("_Aura"), Whose = Id("_Whose"),
            Wave = Id("_RipWave"), Pool = Id("_RipPool"), Own = Id("_RipOwn");

        public const int Lamps = 4;
        static readonly Vector4[] lampsAt = new Vector4[Lamps], lamps = new Vector4[Lamps];

        public static Shader Load(string name)
        {
            if (shaders.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Shader>("Ripcord/" + name);
            if (s == null) { Debug.LogError("Missing shader: Resources/Ripcord/" + name); s = Make.LitBase.shader; }
            return shaders[name] = s;
        }

        static Material New(string key, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(Load(from)) { name = "Ripcord " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>The one for a mesh that is named Part_Surface.</summary>
        static Material For(string surface)
        {
            switch (surface)
            {
                case "Rock": return New("place", "RipPlace");
                case "Lava": return New("lava", "RipLava");
                case "Blur": return New("spin", "RipSpin");
                case "Spirit": return New("beast", "RipBeast");
            }
            var m = New(surface, "RipSolid");
            m.SetVector(look, surfaces.TryGetValue(surface, out var l) ? l : surfaces["Plastic"]);
            return m;
        }
        public static Material Glow() => New("glow", "RipGlow");
        public static Material Sky() => New("sky", "RipSky");
        public static Material Cloud() => New("cloud", "RipCloud");
        public static Material Puff() => New("puff", "RipPuff");
        public static Material Page() => new Material(Load("RipPage")) { name = "Ripcord page", hideFlags = HideFlags.HideAndDontSave };

        // ---------------------------------------------------------------- tones

        static Place place;

        /// <summary>Which way the sunlight goes.</summary>
        public static Vector3 Sunlight(Place p) => p == Place.Canyon ? new Vector3(-0.36f, -0.62f, 0.62f).normalized : new Vector3(-0.40f, -0.60f, 0.60f).normalized;

        /// <summary>The two tones everything in a place is drawn in: see Rip.cginc. The numbers are those of the pictures in Mockups/Ripcord.</summary>
        public static void Tones(Place p)
        {
            place = p;
            bool day = p == Place.Canyon;
            void Set(string name, float x, float y, float z, float w = 0f) => Shader.SetGlobalVector(name, new Vector4(x, y, z, w));
            if (day) { Set("_RipShade", 0.60f, 0.47f, 0.64f, 0.30f); Set("_RipBright", 1.04f, 1.02f, 0.97f); Set("_RipInk", 0.42f, 0.27f, 0.32f, 2f); Set("_RipRim", 0.50f, 0.42f, 0.22f); Set("_RipBack", -0.6f, 0.4f, 0.7f); }
            else { Set("_RipShade", 0.46f, 0.36f, 0.66f, 0.34f); Set("_RipBright", 0.98f, 0.96f, 1.10f); Set("_RipInk", 0.30f, 0.18f, 0.34f, 2f); Set("_RipRim", 0.75f, 0.30f, 0.10f); Set("_RipBack", -0.2f, 0.1f, 0.9f); }
            if (day) { Set("_RipDark", 0.74f, 0.70f, 0.80f); Set("_RipPale", 1.12f, 1.12f, 1.08f); }
            else { Set("_RipDark", 0.92f, 0.72f, 0.84f); Set("_RipPale", 1.36f, 1.24f, 1.12f); }
        }

        /// <summary>A lamp for this picture: where, how far it reaches, and its light.</summary>
        public static void Light(int slot, Vector3 at, float reach, Color color, float strength)
        {
            lampsAt[slot] = new Vector4(at.x, at.y, at.z, 1f / Mathf.Max(0.1f, reach));
            lamps[slot] = new Vector4(color.r, color.g, color.b, strength);
        }

        public static void Set(float now, float beat)
        {
            Shader.SetGlobalVector(time, new Vector4(now, beat, 0f, (float)place));
            Shader.SetGlobalVectorArray(lampAt, lampsAt);
            Shader.SetGlobalVectorArray(lamp, lamps);
        }

        /// <summary>A colour as it looks: Unity never converts a vector.</summary>
        public static Vector4 Seen(Color c, float w = 1f) => new Vector4(c.r, c.g, c.b, w);

        // ---------------------------------------------------------------- models

        /// <summary>A new copy of a model, facing +z. Its meshes are named Part_Surface: each is handed to `each` with those two.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string, string> each = null)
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
                // Nothing far off can throw a shadow on where they fight, and lava none at all.
                Plain(r, For(surface), part != "Far" && surface != "Lava");
                each?.Invoke(r, part, surface);
            }
            return holder;
        }

        /// <summary>These shaders do their own light and shade, but Unity's shadow.</summary>
        public static void Plain(Renderer r, Material m, bool shades = false)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = shades ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shades;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }
}
