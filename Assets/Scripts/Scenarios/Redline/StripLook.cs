using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Strip
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Redline) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class StripLook
    {
        // ---- In metres; Art/Redline/base.py, car.py and the shaders have the same numbers.
        public const float Lane = 2.7f, TreeAt = 8f;
        /// <summary>
        /// The strip was built for a quarter of a mile, and a song is longer than that. So what stands between Seam - Again and Seam is there
        /// twice, and everything behind it is that much further on. Rules.Length and AGAIN in Strip.cginc go by the same.
        /// </summary>
        public const float Seam = 360f, Again = 240f;
        /// <summary>From the middle of a car to its nose, which is what crosses lines.</summary>
        public const float Nose = 2.3f;
        /// <summary>The wheels: how far to the side and ahead of the middle, and their radius.</summary>
        public static readonly Vector3 Front = new Vector3(0.86f, 1.38f, 0.345f), Rear = new Vector3(0.90f, -1.38f, 0.38f);

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();

        /// <summary>Which shader draws which material.</summary>
        static readonly Dictionary<string, string> drawnBy = new Dictionary<string, string> { ["Lit"] = "StripWorld", ["Lamp"] = "StripGlow", ["Bulb"] = "StripGlow", ["Suit"] = "StripCar", ["Dirt"] = "StripGround", ["Folk"] = "StripFolk", ["Sky"] = "StripSky", ["Fx"] = "StripFx", ["Page"] = "StripPage" };

        /// <summary>The places by their numbers in Tour, as in Looks.txt. Each has a model, the light on its ground (Light) and where its people stand (Places).</summary>
        static readonly string[] names = { "Desert", "City", "Beach", "Lake", "Blossom" };
        /// <summary>The desert's files have the oldest names.</summary>
        public static string Model(int place) => place == Sim.Tour.Desert ? "Strip" : names[place];
        public static string File(int place, string what) => "Redline/" + (place == Sim.Tour.Desert ? "" : names[place]) + what;

        static Dictionary<string, Vector4>[] colours;

        /// <summary>One line of Looks.txt.</summary>
        public static Vector4 Colour(int place, string name)
        {
            if (colours == null) Read();
            return colours[place].TryGetValue(name, out var c) ? c : Vector4.zero;
        }

        static void Read()
        {
            colours = new Dictionary<string, Vector4>[names.Length];
            for (int i = 0; i < names.Length; i++) colours[i] = new Dictionary<string, Vector4>();
            var file = Resources.Load<TextAsset>("Redline/Looks");
            if (file == null) { Debug.LogError("Missing: Resources/Redline/Looks"); return; }
            int at = -1;
            foreach (var line in file.text.Split('\n'))
            {
                var words = line.Trim().Split(' ');
                if (words[0] == "place") at = Array.IndexOf(names, words[1]);
                if (at < 0 || words.Length != 5 || words[0] == "#") continue;
                float n(int i) => float.Parse(words[i], CultureInfo.InvariantCulture);
                colours[at][words[0]] = new Vector4(n(1), n(2), n(3), n(4));
            }
        }

        /// <summary>Has the shaders draw this place from now on: its colours, and the light on its ground. Call when a round is set up as well: the scene may have been reloaded.</summary>
        public static void Show(int place)
        {
            if (colours == null) Read();
            foreach (var c in colours[place]) Shader.SetGlobalVector("_Strip" + c.Key, c.Value);
            var light = Resources.Load<Texture2D>(File(place, "Light"));
            if (light == null) Debug.LogError("Missing picture: Resources/" + File(place, "Light"));
            BakedLight.Set("_StripLight", light);
        }

        public static Material Get(string name)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            string file = drawnBy[name];
            if (!shaders.TryGetValue(file, out var shader) || shader == null)
            {
                shader = Resources.Load<Shader>("Redline/" + file);
                if (shader == null) { Debug.LogError("Missing shader: Resources/Redline/" + file); shader = Make.LitBase.shader; }
                shaders[file] = shader;
            }
            return made[name] = new Material(shader) { name = "Strip " + name, enableInstancing = name == "Folk", hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>Neither lights nor shadows are Unity's: these shaders do their own.</summary>
        public static Renderer Plain(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>A new copy of a model, facing +z. each: gets every piece with the name of its part.</summary>
        public static Transform Put(string name, Transform parent, Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Redline/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Redline/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", of = cut > 0 ? r.name.Substring(cut + 1) : "Suit";
                r.sharedMaterial = Get(drawnBy.ContainsKey(of) ? of : "Suit");
                Plain(r);
                each?.Invoke(r, part);
            }
            return holder;
        }

        /// <summary>The players' colours as car paint: louder than on the score board.</summary>
        public static Color Paint(int player) => player == 0 ? new Color(0.95f, 0.13f, 0.12f) : new Color(0.08f, 0.42f, 0.97f);

        /// <summary>A colour as light, for the shaders' globals.</summary>
        public static Vector4 Light(Color c, float k) => new Vector4(c.r * k, c.g * k, c.b * k, 0f);

        /// <summary>Puts a part of the strip where it belongs, and those that are there twice in their second place as well. part: S and the number of its stretch.</summary>
        public static void Stretch(Renderer r, string part)
        {
            if (part.Length != 3 || part[0] != 'S' || !int.TryParse(part.Substring(1), out int n) || n < 3) return;
            var t = n > 6 ? r.transform : Object.Instantiate(r.gameObject, r.transform.parent, true).transform;
            t.position += Vector3.forward * Again;
        }
    }
}
