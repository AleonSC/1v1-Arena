using System.Collections.Generic;
using Aces.Sim;
using UnityEngine;

namespace Aces
{
    /// <summary>
    /// Ace High's materials and models. The models come out of Blender (Art/AceHigh) and keep their names there: Part_Material.
    /// Everything has shaders of its own, in Resources/AceHigh.
    /// </summary>
    public static class AcesLook
    {
        /// <summary>Which way the sun is. The islands were lit by it in Blender: SUN in Art/AceHigh/base.py is the same.</summary>
        public static readonly Vector3 Sun = new Vector3(-0.62f, 0.6f, -0.5f).normalized;
        /// <summary>Metres across the maps of the sea and of the clouds' shade, as in Ace.cginc.</summary>
        public const float Span = 2200f;

        public static readonly Color Red = Make.Hex("#ff4a3d"), Blue = Make.Hex("#3fa2ff"), Gold = Make.Hex("#ffc861"), Ink = new Color(0.03f, 0.05f, 0.10f);
        public static Color Of(int player) => player == 0 ? Red : Blue;
        /// <summary>What hangs from a balloon: repair, rockets, hot guns.</summary>
        public static readonly Color[] Gifts = { Make.Hex("#39b54a"), Make.Hex("#ff8a1f"), Make.Hex("#ffd23c") };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int sun = Shader.PropertyToID("_AceSun"), clouds = Shader.PropertyToID("_AceClouds"), shore = Shader.PropertyToID("_AceShore");
        static readonly int tint = Shader.PropertyToID("_Tint"), flash = Shader.PropertyToID("_Flash"), wear = Shader.PropertyToID("_Wear"), fire = Shader.PropertyToID("_Fire");
        static Texture2D shade;

        static Material New(string shader)
        {
            if (made.TryGetValue(shader, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("AceHigh/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/AceHigh/" + shader); s = Make.LitBase.shader; }
            return made[shader] = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        public static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("AceHigh/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/AceHigh/" + name);
            return t;
        }

        public static Material Paint() => New("AcePlane");
        public static Material Glass() => New("AceGlass");
        public static Material Land() => New("AceLand");
        public static Material Sea() => New("AceSea");
        public static Material Glow() => New("AceGlow");
        public static Material Sky() { var m = New("AceSky"); m.mainTexture = Picture("Horizon"); return m; }
        public static Material Cloud() { var m = New("AceCloud"); m.mainTexture = Picture("Puffs0"); m.SetTexture("_Under", Picture("Puffs1")); return m; }

        /// <summary>Hands everything to the shaders that all of them share.</summary>
        public static void Set(float time)
        {
            if (shade == null) shade = Shade();
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            Shader.SetGlobalTexture(clouds, shade);
            Shader.SetGlobalTexture(shore, Picture("Shore") ?? Texture2D.whiteTexture);
        }

        /// <summary>The shade of the clouds. They stand still, so it is drawn once: every puff slides down the sun's rays to sea level.</summary>
        static Texture2D Shade()
        {
            const int n = 256;
            var thick = new float[n * n];
            foreach (var c in World.Clouds)
                foreach (var q in c.Puffs)
                {
                    float x = (q.x - Sun.x / Sun.y * q.y) / Span * n + n / 2f, y = (q.z - Sun.z / Sun.y * q.y) / Span * n + n / 2f, r = q.w / Span * n * 1.05f;
                    for (int j = Mathf.Max(0, (int)(y - r) - 1); j <= Mathf.Min(n - 1, (int)(y + r) + 1); j++)
                        for (int i = Mathf.Max(0, (int)(x - r) - 1); i <= Mathf.Min(n - 1, (int)(x + r) + 1); i++)
                        {
                            float d = Mathf.Sqrt((i + 0.5f - x) * (i + 0.5f - x) + (j + 0.5f - y) * (j + 0.5f - y)) / r;
                            if (d < 1f) thick[j * n + i] += (1f - d * d) * 0.9f;
                        }
                }
            var pixels = new Color32[n * n];
            for (int i = 0; i < pixels.Length; i++) { byte v = (byte)(255f * (0.42f + 0.58f * Mathf.Exp(-thick[i] * 1.5f))); pixels[i] = new Color32(v, v, v, 255); }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { name = "Shade of the clouds", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// <summary>For one plane: soot 0 to 1, how much sun gets there, the glow of its own fire, and light laid over all of it (alpha says how much).</summary>
        public static void Dress(MaterialPropertyBlock b, float soot, float sunny, float burning, Color over)
        {
            b.SetVector(wear, new Vector4(soot, sunny, burning, 0f));
            b.SetColor(fire, new Color(1f, 0.42f, 0.12f));
            b.SetColor(flash, over);
        }

        public static void Tint(MaterialPropertyBlock b, Color c) => b.SetColor(tint, c);

        /// <summary>A new copy of a model, facing +z. Each of its parts is handed to `each`, by name.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("AceHigh/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/AceHigh/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, stuff = cut > 0 ? r.name.Substring(cut + 1) : "";
                Plain(r, stuff.StartsWith("Glass") ? Glass() : stuff.StartsWith("Land") ? Land() : Paint());
                each?.Invoke(r, part);
            }
            return holder;
        }

        /// <summary>These shaders do their own light and shade.</summary>
        public static void Plain(Renderer r, Material material)
        {
            r.sharedMaterial = material;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
