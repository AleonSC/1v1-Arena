using System.Collections.Generic;
using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/DeadAir), gives them their materials, and tells the shaders how much
    /// light there is in every room. Every mesh is named Part_Material, and that is all the game goes by.
    /// </summary>
    public static class DeadAirLook
    {
        /// <summary>Texture, smoothness, metalness. base.py has the same table, with how large the textures lie. Heist's are borrowed for some.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Panel"] = ("DeadAir/Panel", 0.42f, 0f), ["Deck"] = ("DeadAir/Deck", 0.45f, 0.5f), ["Quilt"] = ("DeadAir/Quilt", 0.38f, 0f), ["Steel"] = ("Heist/Metal", 0.5f, 0.85f),
            ["Paint"] = ("Heist/Smooth", 0.5f, 0f), ["Rubber"] = ("Heist/Leather", 0.25f, 0f), ["Leaf"] = ("Heist/Smooth", 0.35f, 0f), ["Shell"] = ("Heist/Smooth", 0.85f, 0f),
            ["Fabric"] = ("Heist/Fabric", 0.08f, 0f), ["Leather"] = ("Heist/Leather", 0.45f, 0f), ["Skin"] = ("Heist/Plaster", 0.4f, 0f), ["Glow"] = ("Heist/Smooth", 0.5f, 0f),
        };

        public const int Rooms = Ship.Rooms + Ship.Booths;

        /// <summary>Where each room's panorama was taken from. light.py has the same list. All control rooms share the last.</summary>
        static readonly Vector3[] Eyes =
        {
            new Vector3(-18.75f, 1.6f, -0.5f), new Vector3(-8f, 1.6f, 0f), new Vector3(8.25f, 1.6f, 0.25f), new Vector3(20.25f, 1.6f, 0f),
            new Vector3(-12f, 1.6f, 5.75f), new Vector3(-4f, 1.6f, 5.75f), new Vector3(4f, 1.6f, 5.75f), new Vector3(11.75f, 1.6f, 5.5f),
            new Vector3(-12f, 1.6f, -5.75f), new Vector3(-4f, 1.6f, -5.75f), new Vector3(4f, 1.6f, -5.75f), new Vector3(12f, 1.6f, -5.75f),
        };

        /// <summary>The colour of each compartment's lamps, and of what glows in it by itself.</summary>
        static readonly Color[] Lamps =
        {
            Rgb(1f, 0.70f, 0.42f), Rgb(1f, 0.86f, 0.66f), Rgb(1f, 0.86f, 0.66f), Rgb(0.74f, 0.88f, 1f), Rgb(1f, 0.78f, 0.46f), Rgb(0.90f, 1f, 0.84f),
            Rgb(0.86f, 0.93f, 1f), Rgb(1f, 0.76f, 0.50f), Rgb(0.80f, 1f, 0.84f), Rgb(1f, 0.68f, 0.38f), Rgb(0.88f, 0.98f, 1f), Rgb(1f, 0.92f, 0.78f),
        }, Glows =
        {
            Rgb(0.30f, 0.68f, 1f), Rgb(1f, 0.66f, 0.30f), Rgb(1f, 0.66f, 0.30f), Rgb(0.36f, 0.80f, 1f), Rgb(1f, 0.62f, 0.26f), Rgb(0.86f, 0.40f, 1f),
            Rgb(0.45f, 0.75f, 1f), Rgb(1f, 0.60f, 0.28f), Rgb(0.42f, 1f, 0.62f), Rgb(1f, 0.50f, 0.20f), Rgb(0.40f, 0.92f, 1f), Rgb(1f, 0.72f, 0.36f),
        };
        static readonly Color BoothLamp = Rgb(1f, 0.70f, 0.40f), BoothGlow = Rgb(0.36f, 1f, 0.55f), AlarmRed = Rgb(1f, 0.10f, 0.05f);

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static Shader solid, screen, space;
        static readonly Vector4[] lamp = new Vector4[Rooms], alarm = new Vector4[Rooms], glow = new Vector4[Rooms], fog = new Vector4[Rooms];
        static readonly int lampId = Shader.PropertyToID("_ShipLamp"), alarmId = Shader.PropertyToID("_ShipAlarm"), glowId = Shader.PropertyToID("_ShipGlow"), fogId = Shader.PropertyToID("_ShipFog");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("DeadAir/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/DeadAir/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>The lighting that never changes. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null) { solid = Load("DeadAir"); screen = Load("DeadAirScreen"); space = Load("DeadAirSpace"); }
            Shader.SetGlobalTexture("_ShipLight", Resources.Load<Texture2D>("DeadAir/Light"));
            Shader.SetGlobalTexture("_ShipAir", Resources.Load<Texture2D>("DeadAir/Air"));
            Shader.SetGlobalTexture("_ShipRooms", Resources.Load<Texture2D>("DeadAir/Rooms"));
            var box = new Vector4[Rooms];
            var eye = new Vector4[Rooms];
            for (int i = 0; i < Rooms; i++)
            {
                bool booth = i >= Ship.Rooms;
                Vector2 low = booth ? Ship.AllBooths[i - Ship.Rooms].Low : Ship.AllRooms[i].Low, high = booth ? Ship.AllBooths[i - Ship.Rooms].High : Ship.AllRooms[i].High;
                box[i] = new Vector4(low.x + Ship.WallHalf, low.y + Ship.WallHalf, high.x - Ship.WallHalf, high.y - Ship.WallHalf);
                if (!booth) { eye[i] = Eyes[i]; eye[i].w = 1f; continue; }
                // One picture for all six: those to starboard are the same room turned round.
                var o = Ship.AllBooths[i - Ship.Rooms];
                eye[i] = new Vector4(o.Hatch.x, 1.6f, o.Hatch.y + o.Way, o.Way);
            }
            Shader.SetGlobalVectorArray("_ShipBox", box);
            Shader.SetGlobalVectorArray("_ShipEye", eye);
            for (int i = 0; i < Rooms; i++) Light(i, 1f, 0f, 1f, 0f);
            Lit();
        }

        const float Exposure = 3.1f;

        /// <summary>How strong a room's lamps, its alarm, and everything that glows by itself in it are, and how thick the steam is. Lit() passes them on.</summary>
        public static void Light(int room, float lamps, float alarms, float glows, float steam)
        {
            bool booth = room >= Ship.Rooms;
            lamp[room] = (booth ? BoothLamp : Lamps[room]) * (lamps * Exposure);
            alarm[room] = AlarmRed * (alarms * Exposure);
            glow[room] = (booth ? BoothGlow : Glows[room]) * (glows * Exposure);
            float bright = 0.05f + 0.34f * lamps;
            fog[room] = new Vector4(bright + 0.35f * alarms, bright * 0.97f, bright * 0.95f, steam);
        }

        public static void Lit()
        {
            Shader.SetGlobalVectorArray(lampId, lamp);
            Shader.SetGlobalVectorArray(alarmId, alarm);
            Shader.SetGlobalVectorArray(glowId, glow);
            Shader.SetGlobalVectorArray(fogId, fog);
        }

        static Material Get(string name, bool building)
        {
            var all = building ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            if (name == "Screen") return all[name] = new Material(screen) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (!Table.TryGetValue(name, out var row)) row = ("Heist/Smooth", 0.5f, 0f);
            m = new Material(solid) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_Main", Resources.Load<Texture2D>(row.texture));
            m.SetTexture("_Bumps", Resources.Load<Texture2D>(row.texture + "Bumps"));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, 0f, name == "Glow" ? 1f : 0f));
            m.SetFloat("_Still", building ? 1f : 0f);
            return all[name] = m;
        }

        /// <summary>A monitor of its own, showing this picture.</summary>
        public static Material Screen(Texture picture)
        {
            var m = new Material(screen);
            m.SetTexture("_Picture", picture);
            return m;
        }

        public static Material Space() => new Material(space);

        /// <summary>Something that shines by itself.</summary>
        public static Material Lamp(Color color, float strength)
        {
            var m = new Material(Get("Glow", false));
            m.SetColor(DeadAirModel.Tinted, color);
            m.SetColor(DeadAirModel.Glowing, new Color(0f, 0f, 0f, strength));
            return m;
        }

        /// <summary>A new copy of a model, facing +z. Its first renderer's name ends in what it's made of.</summary>
        public static DeadAirModel Add(string name, Transform parent, Vector3 at = default, float yaw = 0f, bool building = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var source = Resources.Load<GameObject>("DeadAir/" + name);
            var model = new DeadAirModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/DeadAir/" + name); return model; }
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
                if (made == "Screen" || made == "Glow") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                model.Add(part, r);
            }
            return model;
        }
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class DeadAirModel
    {
        public readonly Transform Root;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        readonly Dictionary<string, List<Renderer>> parts = new Dictionary<string, List<Renderer>>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public static readonly int Tinted = Shader.PropertyToID("_Tint"), Glowing = Shader.PropertyToID("_Glow");

        public DeadAirModel(Transform root) => Root = root;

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

        public DeadAirModel Layer(int layer)
        {
            foreach (var r in Renderers) r.gameObject.layer = layer;
            return this;
        }

        public DeadAirModel NoShadow()
        {
            foreach (var r in Renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return this;
        }

        /// <summary>The player's colour, on what was painted to take it.</summary>
        public DeadAirModel Tint(Color color, float flash = 0f)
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

        /// <summary>The renderers of one part.</summary>
        public IEnumerable<Renderer> Part(string part) => parts.TryGetValue(part, out var all) ? all : (IEnumerable<Renderer>)System.Array.Empty<Renderer>();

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
    }
}
