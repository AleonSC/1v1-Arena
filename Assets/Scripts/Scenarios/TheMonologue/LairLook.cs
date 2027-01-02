using System.Collections.Generic;
using Robbery;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/TheMonologue) and gives them their materials. Every mesh in them is named
    /// Part_Material, as in Heist, whose textures and HeistModel they share.
    /// </summary>
    public static class LairLook
    {
        /// <summary>Texture, smoothness, metalness. Art/TheMonologue/base.py and Art/Heist/kit.py have the same table.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal)> Table = new Dictionary<string, (string, float, float)>
        {
            ["Rock"] = ("Stone", 0.12f, 0f), ["Wall"] = ("Concrete", 0.22f, 0f), ["Deck"] = ("Concrete", 0.62f, 0f), ["Check"] = ("Tiles", 0.8f, 0f),
            ["Steel"] = ("Metal", 0.55f, 0.85f), ["Metal"] = ("Metal", 0.68f, 0.9f), ["Gold"] = ("Metal", 0.86f, 1f), ["Wood"] = ("Wood", 0.55f, 0f),
            ["Paint"] = ("Smooth", 0.6f, 0f), ["Shine"] = ("Smooth", 0.92f, 0f), ["Satin"] = ("Smooth", 0.62f, 0f), ["Skin"] = ("Smooth", 0.42f, 0f),
            ["Jewel"] = ("Smooth", 0.96f, 0.3f), ["Suit"] = ("Fabric", 0.2f, 0f), ["Fabric"] = ("Fabric", 0.08f, 0f), ["Leather"] = ("Leather", 0.45f, 0f),
            ["Fur"] = ("Plaster", 0.05f, 0f), ["Tiles"] = ("Tiles", 0.84f, 0f), ["Concrete"] = ("Concrete", 0.32f, 0f), ["Stone"] = ("Stone", 0.25f, 0f),
            ["Plaster"] = ("Plaster", 0.18f, 0f),
        };

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static readonly int power = Shader.PropertyToID("_LairPower"), alarm = Shader.PropertyToID("_LairAlarm"), kind = Shader.PropertyToID("_Kind"), soot = Shader.PropertyToID("_Soot"), rim = Shader.PropertyToID("_Rim"), key = Shader.PropertyToID("_Key");
        static Shader solid, glow, glass, shade;
        static Mesh card, disc;

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("TheMonologue/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/TheMonologue/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>The lighting that never changes. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null) { solid = Load("Lair"); glow = Load("LairGlow"); glass = Load("LairGlass"); shade = Load("LairShade"); }
            BakedLight.Set("_LairLight", Resources.Load<Texture2D>("TheMonologue/Light"));
            BakedLight.Set("_LairGloss", Resources.Load<Texture2D>("TheMonologue/Gloss"));
            BakedLight.Set("_LairAir", Resources.Load<Texture2D>("TheMonologue/Air"));
            Light(1f, Color.black, new float[Sim.Plan.Floors]);
        }

        /// <summary>How bright the lamps are, what a fire or the great laser adds everywhere, and how loud the alarm is on each floor.</summary>
        public static void Light(float lamps, Color fire, float[] alarms)
        {
            Shader.SetGlobalVector(power, new Vector4(lamps * 1.5f, fire.r, fire.g, fire.b));
            Shader.SetGlobalFloatArray(alarm, alarms);
        }

        static Material New(Shader shader, string name) => new Material(shader) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };

        static Material Get(string name, bool building)
        {
            var all = building ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            if (name == "Pane" || name == "Water")
            {
                m = New(glass, name);
                m.SetFloat("_Water", name == "Water" ? 1f : 0f);
                return all[name] = m;
            }
            bool lamp = name == "Glow" || name == "Sky", screen = name == "Screen";
            if (!Table.TryGetValue(name, out var row)) row = ("Smooth", 0.5f, 0f);
            m = New(solid, name);
            m.SetTexture("_Main", Resources.Load<Texture2D>(screen ? "TheMonologue/Screens" : "Heist/" + row.texture));
            if (!screen) m.SetTexture("_Bumps", Resources.Load<Texture2D>("Heist/" + row.texture + "Bumps"));
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, screen ? 1f : 0f, lamp ? 1f : 0f));
            m.SetFloat("_Still", building ? 1f : 0f);
            m.SetColor(HeistModel.Glowing, new Color(0f, 0f, 0f, name == "Glow" ? 1.35f : screen ? 1.2f : 1f));
            return all[name] = m;
        }

        /// <summary>A new copy of a model, facing +z. Its renderers' names end in what they are made of.</summary>
        public static HeistModel Add(string name, Transform parent, Vector3 at = default, float yaw = 0f, bool building = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var source = Resources.Load<GameObject>("TheMonologue/" + name);
            var model = new HeistModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/TheMonologue/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = Get(made, building);
                Plain(r);
                model.Add(part, r);
            }
            return model;
        }

        /// <summary>The light is in the pictures: Unity has nothing to add but flashes.</summary>
        static void Plain(Renderer r)
        {
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>A picture of its own for a screen, such as another camera's.</summary>
        public static Material Picture(Texture picture, float strength)
        {
            var m = new Material(Get("Screen", false));
            m.SetTexture("_Main", picture);
            m.SetColor(HeistModel.Glowing, new Color(0f, 0f, 0f, strength));
            return m;
        }

        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>How burnt somebody is, how much light catches their edges, and how much they bring along themselves.</summary>
        public static void Char(HeistModel model, float burnt, float edge, float star = 0f)
        {
            foreach (var r in model.Renderers)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(soot, burnt);
                block.SetFloat(rim, edge);
                block.SetVector(key, new Vector4(1f, 0.90f, 0.80f, 0f) * star);
                r.SetPropertyBlock(block);
            }
        }

        // ---------------------------------------------------------------- light one can see, and shadows

        static Mesh Card()
        {
            if (card != null) return card;
            // Two crossed, so that it is there from every side. A metre along x, from 0, and one across.
            card = new Mesh { name = "Beam", hideFlags = HideFlags.DontUnloadUnusedAsset };
            card.vertices = new[] { new Vector3(0, -0.5f, 0), new Vector3(1, -0.5f, 0), new Vector3(1, 0.5f, 0), new Vector3(0, 0.5f, 0), new Vector3(0, 0, -0.5f), new Vector3(1, 0, -0.5f), new Vector3(1, 0, 0.5f), new Vector3(0, 0, 0.5f) };
            card.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            card.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            card.RecalculateBounds();
            return card;
        }

        static Mesh Disc()
        {
            if (disc != null) return disc;
            disc = new Mesh { name = "Card", hideFlags = HideFlags.DontUnloadUnusedAsset };
            disc.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            disc.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            disc.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            disc.RecalculateBounds();
            return disc;
        }

        static Renderer Shape(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            Plain(r);
            return r;
        }

        /// <summary>A beam along the x axis. See Stretch and Shine.</summary>
        public static Renderer Beam(Transform parent, Color color, float core = 1f, float flows = 1f)
        {
            var m = new Material(glow);
            m.SetVector(kind, new Vector4(0f, core, flows, 0f));
            m.SetColor(HeistModel.Tinted, color);
            return Shape("Beam", parent, Card(), m);
        }

        /// <summary>A round glow, which has to be turned to whoever is looking.</summary>
        public static Renderer Halo(Transform parent, Color color, float core = 0f)
        {
            var m = new Material(glow);
            m.SetVector(kind, new Vector4(1f, core, 0f, 0f));
            m.SetColor(HeistModel.Tinted, color);
            return Shape("Halo", parent, Disc(), m);
        }

        public static void Stretch(Renderer beam, Vector3 from, Vector3 to, float wide)
        {
            var d = to - from;
            float far = d.magnitude;
            beam.transform.localPosition = from;
            beam.transform.localRotation = Quaternion.FromToRotation(Vector3.right, d / Mathf.Max(far, 0.001f));
            beam.transform.localScale = new Vector3(far, wide, wide);
        }

        public static void Shine(Renderer light, float strength)
        {
            bool on = strength > 0.004f;
            if (light.enabled != on) light.enabled = on;
            if (!on) return;
            var c = light.sharedMaterial.GetColor(HeistModel.Tinted);
            c.a = strength;
            light.sharedMaterial.SetColor(HeistModel.Tinted, c);
        }

        /// <summary>The shadow under somebody's feet, lying on the floor.</summary>
        public static Renderer Shadow(Transform parent)
        {
            var r = Shape("Shadow", parent, Disc(), new Material(shade));
            r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return r;
        }

        /// <summary>floor: where it lies; above: how far up they are.</summary>
        public static void Lay(Renderer shadow, Vector3 floor, float above, float wide, bool shown)
        {
            float k = Mathf.Clamp01(1f - above / 2.6f);
            if (shadow.enabled != (shown && k > 0f)) shadow.enabled = shown && k > 0f;
            if (!shadow.enabled) return;
            shadow.transform.localPosition = floor + Vector3.up * 0.018f;
            shadow.transform.localScale = new Vector3(wide * (1.5f - 0.5f * k), wide * 0.75f * (1.5f - 0.5f * k), 1f);
            shadow.sharedMaterial.SetColor(HeistModel.Tinted, new Color(0f, 0f, 0f, 0.8f * k * k));
        }
    }
}
