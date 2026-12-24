using System.Collections.Generic;
using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Heist) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class HeistLook
    {
        /// <summary>Texture, smoothness, metalness. kit.py has the same table, with how large the textures lie.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Marble"] = ("Marble", 0.86f, 0f), ["Tiles"] = ("Tiles", 0.84f, 0f), ["Stone"] = ("Stone", 0.25f, 0f), ["Plaster"] = ("Plaster", 0.18f, 0f),
            ["Parquet"] = ("Parquet", 0.62f, 0f), ["Wood"] = ("Wood", 0.55f, 0f), ["Concrete"] = ("Concrete", 0.32f, 0f),
            ["Fabric"] = ("Fabric", 0.08f, 0f), ["Leather"] = ("Leather", 0.45f, 0f), ["Bone"] = ("Stone", 0.35f, 0f), ["Skin"] = ("Plaster", 0.4f, 0f),
            ["Metal"] = ("Metal", 0.68f, 0.9f), ["Gold"] = ("Metal", 0.86f, 1f), ["Paint"] = ("Smooth", 0.6f, 0f), ["Jewel"] = ("Smooth", 0.96f, 0.3f),
            ["Art"] = ("Art", 0.35f, 0f), ["Glow"] = ("Smooth", 0.5f, 0f),
        };

        /// <summary>Where each room's panorama was taken from. bake.py has the same list.</summary>
        static readonly Vector4[] Eyes =
        {
            new Vector4(-11.6f, 2f, -11f), new Vector4(0f, 2f, -8.6f), new Vector4(13.5f, 2f, -11.2f), new Vector4(-13.5f, 2.2f, 1.9f), new Vector4(0f, 2.4f, 2f),
            new Vector4(13.5f, 2f, 1.6f), new Vector4(-12f, 2f, 11.6f), new Vector4(1.2f, 2.2f, 8.2f), new Vector4(15.6f, 2f, 9.4f),
        };

        /// <summary>The colour of each room's lamps.</summary>
        public static readonly Color[] Lamps =
        {
            Rgb(1f, 0.86f, 0.62f), Rgb(1f, 0.8f, 0.55f), Rgb(1f, 0.83f, 0.62f), Rgb(0.86f, 0.93f, 1f), Rgb(1f, 0.86f, 0.66f),
            Rgb(0.8f, 0.78f, 1f), Rgb(1f, 0.62f, 0.3f), Rgb(0.88f, 0.95f, 0.9f), Rgb(1f, 0.7f, 0.42f),
        };
        static readonly Color Moon = Rgb(0.42f, 0.62f, 1f), AlarmRed = Rgb(1f, 0.1f, 0.06f);

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static Shader solid, glass, shaft, flame;
        static readonly int power = Shader.PropertyToID("_HeistPower"), watch = Shader.PropertyToID("_HeistWatch"), watched = Shader.PropertyToID("_HeistWatched"), lampColors = Shader.PropertyToID("_HeistLamps");
        static readonly Vector4[] watchAt = new Vector4[Museum.Rooms], watchColor = new Vector4[Museum.Rooms], lampColor = new Vector4[Museum.Rooms];

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Heist/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Heist/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>The lighting that never changes. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null) { solid = Load("Heist"); glass = Load("HeistGlass"); shaft = Load("HeistShaft"); flame = Load("HeistFlame"); }
            Shader.SetGlobalTexture("_HeistLight", Resources.Load<Texture2D>("Heist/Light"));
            Shader.SetGlobalTexture("_HeistAir", Resources.Load<Texture2D>("Heist/Air"));
            Shader.SetGlobalTexture("_HeistRooms", Resources.Load<Texture2D>("Heist/Rooms"));
            Shader.SetGlobalVectorArray("_HeistEyes", Eyes);
            Firelight(1f);
            Shader.SetGlobalVector("_HeistMoon", Moon);
            Alarm(false);
            for (int i = 0; i < watchAt.Length; i++) watchAt[i] = watchColor[i] = Vector4.zero;
            Power(Vector3.one, 0f);
        }

        /// <summary>The colours of the lamps, with the room that is lit by fire a little brighter or darker.</summary>
        public static void Firelight(float strength)
        {
            for (int i = 0; i < lampColor.Length; i++) lampColor[i] = Lamps[i] * (i == 6 ? strength : 1f);
            Shader.SetGlobalVectorArray(lampColors, lampColor);
        }

        /// <summary>How strong moonlight, lamps and alarm are, and what the goggles of whoever is about to look add.</summary>
        public static void Power(Vector3 light, float goggles) => Shader.SetGlobalVector(power, new Vector4(light.x * Exposure, light.y * Exposure, light.z * Exposure, goggles));
        const float Exposure = 2.4f;

        /// <summary>Where a room's security camera looks, and the colour of the patch it sees. a: how bright its edge is.</summary>
        public static void Watch(int room, Vector2 at, float yaw, Color color)
        {
            var way = HeistSim.Heading(yaw);
            watchAt[room] = new Vector4(at.x, at.y, way.x, way.y);
            watchColor[room] = color;
        }
        public static void Watching()
        {
            Shader.SetGlobalVectorArray(watch, watchAt);
            Shader.SetGlobalVectorArray(watched, watchColor);
        }

        static Material Get(string name, bool building)
        {
            var all = building ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            if (name == "Glass") return all[name] = new Material(glass) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (!Table.TryGetValue(name, out var row)) row = ("Smooth", 0.5f, 0f);
            m = new Material(solid) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_Main", Resources.Load<Texture2D>("Heist/" + row.texture));
            if (name != "Art") m.SetTexture("_Bumps", Resources.Load<Texture2D>("Heist/" + row.texture + "Bumps"));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, name == "Art" ? 1f : 0f, name == "Glow" ? 1f : 0f));
            m.SetFloat("_Still", building ? 1f : 0f);
            return all[name] = m;
        }

        /// <summary>Moonlight in the air: see HeistShaft.shader. room: the walls it stops at (x, z from; x, z to).</summary>
        public static Material Shaft(Vector4 box, Vector4 way, Vector4 room)
        {
            var m = new Material(shaft);
            m.SetVector("_Box", box);
            m.SetVector("_Way", way);
            m.SetVector("_Room", room);
            return m;
        }

        public static Material Flame() => new Material(flame);

        /// <summary>Something that shines by itself.</summary>
        public static Material Lamp(Color color, float strength)
        {
            var m = new Material(Get("Glow", false));
            m.SetColor(HeistModel.Tinted, color);
            m.SetColor(HeistModel.Glowing, new Color(0f, 0f, 0f, strength));
            return m;
        }

        /// <summary>The alarm is red, but the police bring blue as well.</summary>
        public static void Alarm(bool blue) => Shader.SetGlobalVector("_HeistAlarm", blue ? Rgb(0.1f, 0.22f, 1f) : AlarmRed);

        /// <summary>A new copy of a model, facing +z. Its first renderer's name ends in what it's made of.</summary>
        public static HeistModel Add(string name, Transform parent, Vector3 at = default, float yaw = 0f, bool building = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var source = Resources.Load<GameObject>("Heist/" + name);
            var model = new HeistModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/Heist/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = Get(made, building);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                if (made == "Glass" || made == "Glow") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                model.Add(part, r);
            }
            return model;
        }
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class HeistModel
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly Dictionary<string, List<Renderer>> parts = new Dictionary<string, List<Renderer>>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public static readonly int Tinted = Shader.PropertyToID("_Tint"), Glowing = Shader.PropertyToID("_Glow");
        static readonly int cut = Shader.PropertyToID("_Cut");

        public HeistModel(Transform root) => Root = root;

        public void Add(string part, Renderer r)
        {
            Renderers.Add(r);
            if (!parts.TryGetValue(part, out var all)) parts[part] = all = new List<Renderer>();
            all.Add(r);
        }

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <summary>Makes a part turn about a point of the model (metres, from its foot) by hanging it on a joint there.</summary>
        public Transform Joint(string part, Vector3 at) => Joint(new[] { part }, at);
        public Transform Joint(string[] names, Vector3 at)
        {
            var joint = new GameObject(names[0]).transform;
            joint.SetParent(Root, false);
            joint.localPosition = at;
            foreach (string part in names)
                if (parts.TryGetValue(part, out var all))
                    foreach (var r in all) r.transform.SetParent(joint, true);
            return joint;
        }

        public HeistModel Layer(int layer)
        {
            foreach (var r in Renderers) r.gameObject.layer = layer;
            return this;
        }

        public HeistModel NoShadow()
        {
            foreach (var r in Renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return this;
        }

        /// <summary>The player's colour, on what was painted to take it.</summary>
        public HeistModel Tint(Color color, float flash = 0f)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(Tinted, color);
                block.SetColor(Glowing, new Color(flash, flash, flash, 1f));
                r.SetPropertyBlock(block);
            }
            return this;
        }

        /// <summary>The colour and strength of a part that is a lamp, or an extra glow on one that isn't.</summary>
        public void Glow(string part, Color color, float strength)
        {
            if (!parts.TryGetValue(part, out var all)) return;
            foreach (var r in all)
            {
                r.GetPropertyBlock(block);
                bool lamp = r.name.EndsWith("Glow"); // its white parts take the tint
                if (lamp) block.SetColor(Tinted, color);
                block.SetColor(Glowing, lamp ? new Color(0f, 0f, 0f, strength) : new Color(color.r * strength, color.g * strength, color.b * strength, 1f));
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>How far round the glass is cut, and on which side (a direction on the floor).</summary>
        public void Cut(float round, Vector2 side)
        {
            foreach (var r in Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetVector(cut, new Vector4(round, side.x, side.y, 0f));
                r.SetPropertyBlock(block);
            }
        }
    }
}
