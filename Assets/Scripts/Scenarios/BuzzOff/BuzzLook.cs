using System.Collections.Generic;
using System.Globalization;
using Buzz.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Buzz
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/BuzzOff) and gives them their materials. Every mesh in them is named Part_Material,
    /// and that is all the game goes by.
    /// </summary>
    public static class BuzzLook
    {
        const float Grey = 0f, Toy = 1f, Print = 2f, Lamp = 3f; // kinds, as BuzzSolid.shader knows them

        /// <summary>Texture, smoothness, metalness and kind: MATERIALS in Art/BuzzOff/base.py. The wallpaper is Masquerade's.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float kind)> table = new Dictionary<string, (string, float, float, float)>
        {
            ["Toy"] = ("Smooth", 0.5f, 0f, Toy), ["Glow"] = ("Smooth", 0.5f, 0f, Lamp), ["Print"] = ("Print", 0.5f, 0f, Print),
            ["Grain"] = ("Grain", 0.45f, 0f, Grey), ["Rough"] = ("Grain", 0.1f, 0f, Grey), ["Weave"] = ("Weave", 0.08f, 0f, Grey), ["Paper"] = ("Paper", 0.3f, 0f, Grey), ["Card"] = ("Card", 0.12f, 0f, Grey),
            ["Ginger"] = ("Ginger", 0.25f, 0f, Grey), ["Sheet"] = ("Sheet", 0.62f, 0.9f, Grey), ["Metal"] = ("Brushed", 0.72f, 1f, Grey), ["Plaster"] = ("Plaster", 0.1f, 0f, Grey), ["Brick"] = ("Brick", 0.12f, 0f, Grey),
            ["Stone"] = ("Granite", 0.8f, 0f, Grey), ["Slab"] = ("Concrete", 0.15f, 0f, Grey), ["Lawn"] = ("Lawn", 0.1f, 0f, Grey), ["Damask"] = ("Damask", 0.16f, 0f, Grey),
            ["Wrap0"] = ("Wrap0", 0.62f, 0f, Grey), ["Wrap1"] = ("Wrap1", 0.62f, 0f, Grey), ["Wrap2"] = ("Wrap2", 0.62f, 0f, Grey), ["Wrap3"] = ("Wrap3", 0.62f, 0f, Grey), ["Wrap4"] = ("Wrap4", 0.62f, 0f, Grey), ["Wrap5"] = ("Wrap5", 0.62f, 0f, Grey),
        };

        /// <summary>Which light map a part of the place has its light in: PAGE in Art/BuzzOff/light.py, which writes it down.</summary>
        static readonly Dictionary<string, int> pages = new Dictionary<string, int>();
        /// <summary>The map's own folder in Resources/BuzzOff, with a / behind it; empty for the house.</summary>
        static string folder = "";
        static Course course;

        static int Page(string part) => pages.TryGetValue(part, out int page) ? page : 0;

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, leaf, glass, fx;
        static readonly int team = Shader.PropertyToID("_Team"), spot = Shader.PropertyToID("_Spot");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("BuzzOff/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/BuzzOff/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>The map's own, or else one that all of them share.</summary>
        static T Find<T>(string name) where T : Object
        {
            var own = folder == "" ? null : Resources.Load<T>("BuzzOff/" + folder + name);
            return own != null ? own : Resources.Load<T>("BuzzOff/" + name);
        }

        static Texture2D Picture(string name)
        {
            var t = Find<Texture2D>(name);
            return t != null ? t : Resources.Load<Texture2D>("Masquerade/" + name);
        }

        /// <summary>What never changes during a race. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare(Map map)
        {
            string at = map.Folder == "" ? "" : map.Folder + "/";
            if (at != folder)
            {
                // Another map has other light, and other leaves.
                foreach (var m in made.Values) if (m != null) Object.Destroy(m);
                made.Clear();
            }
            folder = at; course = map.Course;
            pages.Clear();
            foreach (var w in Lines("Pages")) pages[w[0]] = (int)Number(w[1]);
            if (solid == null) { solid = Load("BuzzSolid"); leaf = Load("BuzzLeaf"); glass = Load("BuzzGlass"); fx = Load("BuzzFx"); }
            BakedLight.Set("_BuzzAir", Picture("Air"));
            BakedLight.Set("_BuzzShine", Picture("Shine"));
        }

        static Material New(string key, Shader shader, out bool fresh)
        {
            fresh = !(made.TryGetValue(key, out var m) && m != null);
            return fresh ? made[key] = new Material(shader) { name = key, hideFlags = HideFlags.DontUnloadUnusedAsset } : m;
        }

        /// <summary>page: which light map, or -1 for something that moves about.</summary>
        static Material Get(string name, int page)
        {
            string key = name + " " + page;
            Material m; bool fresh;
            switch (name)
            {
                case "Glass": return New("Glass", glass, out _);
                case "Twig": case "Fluff": case "Pile":
                    m = New(name, leaf, out fresh);
                    if (!fresh) return m;
                    m.SetTexture("_Main", Picture(name == "Pile" ? "Rug" : name));
                    if (name == "Pile") { m.SetTexture("_Cut", Picture("Pile")); m.SetTexture("_Light", Picture("RugLight")); }
                    m.SetVector("_Look", new Vector4(name == "Twig" ? 0f : name == "Fluff" ? 1f : 2f, 0f, 0f, 0f));
                    return m;
            }
            m = New(key, solid, out fresh);
            if (!fresh) return m;
            if (!table.TryGetValue(name, out var row)) row = table["Toy"];
            m.SetTexture("_Main", Picture(row.texture));
            var bumps = Picture(row.texture + "Bumps");
            if (bumps != null) m.SetTexture("_Bumps", bumps);
            if (page >= 0) m.SetTexture("_Light", Picture("Light" + page));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.kind, page < 0 ? 1f : 0f));
            return m;
        }

        /// <summary>Light, fire and dust. kind: 0 as it stands, 1 spots, 2 dust in the air.</summary>
        public static Material Fx(int kind)
        {
            var m = New("Fx " + kind, fx, out bool fresh);
            if (fresh) m.SetFloat("_Kind", kind);
            return m;
        }

        /// <summary>Neither lights nor shadows are Unity's: these shaders do their own.</summary>
        static void Plain(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static readonly List<Renderer> found = new List<Renderer>();

        static Transform Put(string name, Transform parent, bool stands)
        {
            found.Clear();
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Find<GameObject>(name);
            if (source == null) { Debug.LogError("Missing model: Resources/BuzzOff/" + folder + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false).GetComponentsInChildren(true, found);
            foreach (var r in found)
            {
                Split(r.name, out string part, out string of);
                r.sharedMaterial = Get(of, stands ? Page(part) : -1);
                Plain(r);
            }
            return holder;
        }

        static void Split(string name, out string part, out string of)
        {
            int cut = name.LastIndexOf('_');
            part = cut > 0 ? name.Substring(0, cut) : name;
            of = cut > 0 ? name.Substring(cut + 1) : "Toy";
        }

        /// <summary>Everything that stands still: the renderers of every part of it, by the part's name.</summary>
        public static Dictionary<string, List<Renderer>> House(Transform parent)
        {
            Put(folder == "" ? "House" : folder.TrimEnd('/'), parent, true);
            var parts = new Dictionary<string, List<Renderer>>();
            foreach (var r in found)
            {
                Split(r.name, out string part, out _);
                if (!parts.TryGetValue(part, out var all)) parts[part] = all = new List<Renderer>();
                all.Add(r);
            }
            return parts;
        }

        /// <summary>Something that moves: where it goes, and the light that falls on it there.</summary>
        public sealed class Mover
        {
            public readonly Transform At;
            readonly Renderer[] renderers;
            readonly bool[] shell;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            readonly Color color;

            public Mover(string name, Transform parent, Color? color = null)
            {
                At = Put(name, parent, false);
                renderers = found.ToArray();
                shell = new bool[renderers.Length];
                // The pilot's colour goes on what's in Shell, or on all of it.
                bool all = !System.Array.Exists(renderers, r => r.name.StartsWith("Shell"));
                for (int i = 0; i < shell.Length; i++) shell[i] = color.HasValue && (all || renderers[i].name.StartsWith("Shell"));
                this.color = color ?? Color.white;
            }

            /// <summary>u: its place in the light of the air (see BuzzLook.Along). glow: how bright its lamps are. gone: 0 there, 1 not.</summary>
            public void Light(float u, float glow = 1f, float gone = 0f)
            {
                block.SetVector(spot, new Vector4(u, glow, gone, 0f));
                for (int i = 0; i < renderers.Length; i++)
                {
                    block.SetVector(team, shell[i] ? color : Color.white); // as it was picked: the shader converts it
                    renderers[i].SetPropertyBlock(block);
                }
            }

            public void Show(bool on) { foreach (var r in renderers) r.forceRenderingOff = !on; }
        }

        const float Columns = 1024f, Rail = 64f; // in Air.png: AIR and RAIL in Art/BuzzOff/light.py

        /// <summary>The place in the light of the air that belongs to a spot on the course.</summary>
        public static float Along(float s) => (Mathf.Clamp(Mathf.Repeat(s / course.Length, 1f) * Columns, 0f, Columns - 1f) + 0.5f) / (Columns + Rail);
        /// <summary>The same for a spot on the railway.</summary>
        public static float Railway(float s) => (Columns + Mathf.Clamp(Mathf.Repeat(s / Things.TrackLength, 1f) * Rail, 0f, Rail - 1f) + 0.5f) / (Columns + Rail);

        /// <summary>The lines of one of the small lists that come with the models, in words.</summary>
        public static IEnumerable<string[]> Lines(string name)
        {
            var file = Resources.Load<TextAsset>("BuzzOff/" + folder + name); // never another map's
            if (file == null) { Debug.LogError("Missing: Resources/BuzzOff/" + folder + name); yield break; }
            foreach (var line in file.text.Split('\n'))
            {
                var words = line.Trim().Split(' ');
                if (words.Length > 1) yield return words;
            }
        }

        public static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>Which parts are out of the walls the drones fly between.</summary>
        public static Solid Walls(Map map)
        {
            var file = Resources.Load<TextAsset>("BuzzOff/" + (map.Folder == "" ? "" : map.Folder + "/") + "Solid");
            if (file != null) return new Solid(file.bytes);
            Debug.LogError("Missing: Resources/BuzzOff/" + map.Folder + "/Solid");
            return new Solid();
        }
    }
}
