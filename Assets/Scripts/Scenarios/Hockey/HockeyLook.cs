using System.Collections.Generic;
using Hockey.Sim;
using UnityEngine;

namespace Hockey
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Hockey) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class HockeyLook
    {
        /// <summary>Texture, smoothness, metalness, and how it shines by itself (1 lamp, 2 screen, 3 scoreboard). Textures it doesn't have are Heist's.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float shines)> Table = new Dictionary<string, (string, float, float, float)>
        {
            ["Metal"] = ("Metal", 0.72f, 0.92f, 0f), ["Paint"] = ("Smooth", 0.72f, 0f, 0f), ["Rubber"] = ("Smooth", 0.35f, 0f, 0f), ["Carpet"] = ("Carpet", 0.06f, 0f, 0f),
            ["Decal"] = ("Decals", 0.6f, 0f, 0f), ["Screen"] = ("Decals", 0f, 0f, 2f), ["Glow"] = ("Smooth", 0f, 0f, 1f), ["Board"] = ("Smooth", 0f, 0f, 3f),
        };

        public static readonly Color Red = new Color(1f, 0.15f, 0.08f), Blue = new Color(0.08f, 0.40f, 1f);
        public static Color End(int player) => player == 0 ? Red : Blue;

        public static Color Of(Power p) => p switch
        {
            Power.Fire => new Color(1f, 0.36f, 0.06f), Power.Ghost => new Color(0.66f, 0.38f, 1f), Power.Shield => new Color(0.12f, 0.95f, 0.5f),
            Power.Giant => new Color(1f, 0.74f, 0.12f), Power.Freeze => new Color(0.35f, 0.82f, 1f), Power.Split => new Color(1f, 0.25f, 0.72f), _ => Color.white,
        };

        public static Color Of(Twist t) => t switch
        {
            Twist.Bumpers => new Color(1f, 0.8f, 0.15f), Twist.Portals => new Color(1f, 0.5f, 0.12f), Twist.Hole => new Color(0.68f, 0.3f, 1f),
            Twist.Slide => new Color(0.2f, 0.95f, 1f), Twist.Mill => new Color(1f, 0.45f, 0.2f), Twist.Wide => new Color(0.3f, 1f, 0.45f), _ => Color.white,
        };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, mirror, deep, ice, swirl, glass, fx;
        static readonly int power = Shader.PropertyToID("_HockeyPower"), red = Shader.PropertyToID("_HockeyRed"), blue = Shader.PropertyToID("_HockeyBlue");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Hockey/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Hockey/" + name);
            return Make.LitBase.shader;
        }

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("Hockey/" + name);
            return t != null ? t : Resources.Load<Texture2D>("Heist/" + name);
        }

        /// <summary>The lighting that never changes. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null)
            {
                solid = Load("Hockey"); mirror = Load("HockeyMirror"); deep = Load("HockeyDeep"); ice = Load("HockeyIce");
                swirl = Load("HockeySwirl"); glass = Load("HockeyGlass"); fx = Load("HockeyFx");
            }
            Shader.SetGlobalTexture("_HockeyLight", Resources.Load<Texture2D>("Hockey/Light"));
            Shader.SetGlobalTexture("_HockeyStrips", Resources.Load<Texture2D>("Hockey/Strips"));
            Shader.SetGlobalTexture("_HockeyAround", Resources.Load<Texture2D>("Hockey/Around"));
            Shine(1f, 1f, 1f, 1f, Red, Blue);
        }

        /// <summary>How bright the room, the red end, the blue end and the lamps over the table are, and the colours of the ends.</summary>
        public static void Shine(float room, float redEnd, float blueEnd, float lamps, Color redColor, Color blueColor)
        {
            Shader.SetGlobalVector(power, new Vector4(room * 1.7f, redEnd * 0.6f, blueEnd * 0.6f, lamps * 2.2f));
            Shader.SetGlobalVector(red, Linear(redColor));
            Shader.SetGlobalVector(blue, Linear(blueColor));
        }

        /// <summary>For shaders that get numbers rather than colours, which Unity doesn't convert.</summary>
        public static Vector4 Linear(Color c, float strength = 1f)
        {
            float To(float v) => Mathf.Pow(Mathf.Max(0f, v), 2.2f) * strength;
            return new Vector4(To(c.r), To(c.g), To(c.b), 1f);
        }

        static Material New(string key, Shader shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(shader) { name = key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Material Get(string name, bool still, bool upsideDown)
        {
            string key = name + (still ? " still" : "") + (upsideDown ? " mirrored" : "");
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = ("Smooth", 0.5f, 0f, 0f);
            m = New(key, upsideDown ? mirror : solid);
            m.SetTexture("_Main", Picture(row.texture));
            var bumps = row.texture == "Decals" || row.texture == "Carpet" ? null : Picture(row.texture + "Bumps");
            if (bumps != null) m.SetTexture("_Bumps", bumps);
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.texture == "Decals" ? 1f : 0f, row.shines));
            m.SetFloat("_Still", still ? 1f : 0f);
            return m;
        }

        /// <summary>For the quads of HockeyFx.</summary>
        public static Material Fx() => New("Fx", fx);

        /// <summary>A new copy of a model, facing +z. mirrored: it's on the table, so the ice shows it upside down.</summary>
        public static HockeyModel Add(string name, Transform parent, bool still = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Hockey/" + name);
            var model = new HockeyModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/Hockey/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", of = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                if (part == "Swirl")
                {
                    r.sharedMaterial = New("Swirl " + name, swirl);
                    r.sharedMaterial.SetFloat("_Kind", name == "Hole" ? 1f : 0f);
                }
                // The ice is drawn twice, once under what it mirrors and once over it: see HockeyDeep.shader. A mesh with one
                // piece and two materials is drawn with each.
                else if (of == "Ice") r.sharedMaterials = new[] { New("Deep", deep), New("Ice", ice) };
                else if (of == "Glass") r.sharedMaterial = New("Glass " + name, glass);
                else if (part == "Room") r.sharedMaterial = Get(of, still, false); // the ice has a picture of the room already
                else r.sharedMaterials = new[] { Get(of, still, false), Get(of, still, true) };
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                r.shadowCastingMode = of == "Glass" || of == "Glow" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                model.Renderers.Add(r);
            }
            return model;
        }
    }

    /// <summary>A model in the scene.</summary>
    public sealed class HockeyModel
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint"), glow = Shader.PropertyToID("_Glow"), open = Shader.PropertyToID("_Open");

        public HockeyModel(Transform root) => Root = root;

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        public void Put(Vector2 at, float height = 0f, float turn = 0f)
        {
            Root.localPosition = new Vector3(at.x, height, at.y);
            Root.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        /// <summary>The colour of what was painted to take one, how bright its lamps are, and light added to all of it.</summary>
        public HockeyModel Tint(Color color, float lamps = 1f, Color flash = default, float opened = 1f)
        {
            block.SetColor(tint, color);
            block.SetColor(glow, new Color(flash.r, flash.g, flash.b, lamps));
            block.SetFloat(open, opened);
            foreach (var r in Renderers) r.SetPropertyBlock(block);
            return this;
        }
    }
}
