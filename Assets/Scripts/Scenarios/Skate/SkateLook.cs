using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Skate
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Skate) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class SkateLook
    {
        /// <summary>Stretches of the canal before this one have their light in Fields.png, the rest in Town.png: HALFWAY in Art/Skate/light.py.</summary>
        const string Halfway = "S06";
        const float Paint = 0f, Window = 1f, Thin = 2f, Lamp = 3f, Snowy = 4f; // kinds, as SkateSolid.cginc knows them

        /// <summary>Texture, smoothness, metalness and kind. Textures the canal doesn't have are Heist's.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float kind)> Table = new Dictionary<string, (string, float, float, float)>
        {
            ["Snow"] = ("Snow", 0.35f, 0f, Snowy), ["Brick"] = ("Brick", 0.3f, 0f, Paint), ["Paving"] = ("Paving", 0.45f, 0f, Paint), ["Roof"] = ("Pantiles", 0.35f, 0f, Paint),
            ["Thatch"] = ("Thatch", 0.1f, 0f, Paint), ["Panes"] = ("Panes", 0.9f, 0f, Window), ["Twig"] = ("Smooth", 0f, 0f, Thin), ["Glow"] = ("Smooth", 0f, 0f, Lamp),
            ["Wood"] = ("Wood", 0.4f, 0f, Paint), ["Stone"] = ("Stone", 0.3f, 0f, Paint), ["Metal"] = ("Metal", 0.6f, 1f, Paint), ["Paint"] = ("Smooth", 0.5f, 0f, Paint),
        };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, mirror, suit, suitMirror, deep, depth, ice, sky, fx;
        static readonly int mood = Shader.PropertyToID("_SkateMood"), team = Shader.PropertyToID("_Team"), spot = Shader.PropertyToID("_Spot"), origin = Shader.PropertyToID("_Origin");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Skate/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Skate/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>The map everything is on: its line, its colours and the name of its folder. See Prepare.</summary>
        public static Sim.Course Course { get; private set; } = Sim.Course.All[0];
        public static SkateMood Mood { get; private set; } = SkateMood.All[0];

        static readonly HashSet<string> own = new HashSet<string> { "Canal", "Fields", "Town", "Air", "Sky", "Places" };
        /// <summary>What every map has its own of is in the map's folder.</summary>
        static string Where(string name) => own.Contains(name) ? "Skate/" + Course.Folder + "/" + name : "Skate/" + name;
        public static TextAsset Places => Resources.Load<TextAsset>(Where("Places"));

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>(Where(name));
            return t != null ? t : Resources.Load<Texture2D>("Heist/" + name);
        }

        /// <summary>Call when a round is set up: it may be on another map, or the scene may have been reloaded.</summary>
        public static void Prepare(Sim.Course course)
        {
            Course = course; Mood = SkateMood.All[course.Index];
            if (solid == null)
            {
                solid = Load("SkateSolid"); mirror = Load("SkateMirror"); suit = Load("SkateSuit"); suitMirror = Load("SkateSuitMirror");
                deep = Load("SkateDeep"); depth = Load("SkateDepth"); ice = Load("SkateIce"); sky = Load("SkateSky"); fx = Load("SkateFx");
            }
            Shader.SetGlobalTexture("_SkateAir", Picture("Air"));
            Shader.SetGlobalTexture("_SkateSky", Picture("Sky"));
            Shader.SetGlobalVector(mood, new Vector4(1f, 0f, 0f, 0f));
            Mood.Set();
        }

        static Material New(string key, Shader shader, bool many = false)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(shader) { name = key, enableInstancing = many, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Material Get(string name, string light, Shader shader)
        {
            string key = Course.Folder + " " + name + " " + light + (shader == mirror ? " mirrored" : "");
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = Table["Paint"];
            m = New(key, shader);
            m.SetTexture("_Main", Picture(row.texture));
            var bumps = Picture(row.texture + "Bumps");
            if (bumps != null) m.SetTexture("_Bumps", bumps);
            m.SetTexture("_Light", Picture(light));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.kind, 0f));
            return m;
        }

        /// <summary>For skaters, onlookers and other things that move: with their reflection, and without.</summary>
        public static Material Suit => New("Suit", suit, true);
        public static Material SuitMirror => New("Suit mirrored", suitMirror, true);
        static readonly Material[] both = new Material[2];
        public static Material[] SuitBoth { get { both[0] = Suit; both[1] = SuitMirror; return both; } }
        public static Material Sky => New("Sky", sky);

        /// <summary>Light and powder. kind: 0 as it stands, 1 spots, 2 falling snow. inIce: its reflection.</summary>
        public static Material Fx(int kind, bool inIce = false)
        {
            var m = New("Fx " + kind + (inIce ? " mirrored" : ""), fx);
            m.SetFloat("_Kind", kind);
            m.SetFloat("_Flip", inIce ? -1f : 1f);
            m.SetFloat("_Stencil", inIce ? 1f : 0f);
            m.SetFloat("_Comp", (float)(inIce ? UnityEngine.Rendering.CompareFunction.Equal : UnityEngine.Rendering.CompareFunction.Always));
            m.renderQueue = inIce ? 1982 : 3000; // after what the ice mirrors, before the ice itself
            return m;
        }

        /// <summary>Neither lights nor shadows are Unity's: these shaders do their own.</summary>
        public static Renderer Plain(Renderer r)
        {
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>A new copy of a model, facing +z. each: gets every piece with the name of its part.</summary>
        public static Transform Put(string name, Transform parent, Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>(Where(name));
            if (source == null) { Debug.LogError("Missing model: Resources/" + Where(name)); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", of = cut > 0 ? r.name.Substring(cut + 1) : "Suit";
                // A mesh with one piece and several materials is drawn with each. The ice: the sky in it, its depth, and the ice itself;
                // what stands on the banks is drawn upside down in between. See SkateDeep.shader.
                if (of == "Ice") r.sharedMaterials = new[] { New("Deep", deep), New("Depth", depth), IceLook };
                else if (Table.ContainsKey(of) && (part[0] == 'S' || of == "Glow" || of == "Twig"))
                {
                    string light = of == "Twig" || of == "Glow" ? "Air" : string.CompareOrdinal(part, Halfway) < 0 ? "Fields" : "Town";
                    r.sharedMaterials = new[] { Get(of, light, solid), Get(of, light, mirror) };
                }
                else r.sharedMaterials = SuitBoth;
                Plain(r);
                each?.Invoke(r, part);
            }
            return holder;
        }

        static Material IceLook
        {
            get
            {
                var m = New("Ice", ice);
                m.SetTexture("_Main", Picture("Ice"));
                return m;
            }
        }

        public const float Racer = -1f;

        /// <summary>
        /// Tells the suit shader where on the canal something is, so that it finds its light, and what colour it takes.
        /// away: how much it sways by itself; Racer, below 0, turns to mist where it would stand between a camera and who that follows.
        /// </summary>
        public static void Place(MaterialPropertyBlock block, Color color, float s, float x, float away = 0f)
        {
            var at = Course.At(s, x, out float way);
            block.SetVector(team, color); // as it was picked: the shader converts it
            block.SetVector(spot, new Vector4(s, x, Mathf.Sin(way), Mathf.Cos(way)));
            block.SetVector(origin, new Vector4(at.x, 0f, at.y, away));
        }

        public static Vector3 World(float s, float x, float up = 0f) { var p = Course.At(s, x); return new Vector3(p.x, up, p.y); }
        public static Vector3 World(float s, float x, float up, out Quaternion turn)
        {
            var p = Course.At(s, x, out float way);
            turn = Quaternion.Euler(0f, way * Mathf.Rad2Deg, 0f);
            return new Vector3(p.x, up, p.y);
        }
    }
}
