using System.Collections.Generic;
using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Sunder) and sets the light. The fighters are painted here: a model only
    /// says which of four paints goes where, so one model can be in any form, or half way between two.
    /// </summary>
    public static class SunderLook
    {
        /// <summary>One form's paints, what shines out of its cracks, how many of those there are and how brightly they shine.</summary>
        public struct Coat
        {
            public Color Plate, Trim, Under, Accent, Shine;
            public float Cracks, Strength;

            public static Coat Mix(Coat a, Coat b, float t) => new Coat
            {
                Plate = Color.Lerp(a.Plate, b.Plate, t), Trim = Color.Lerp(a.Trim, b.Trim, t), Under = Color.Lerp(a.Under, b.Under, t), Accent = Color.Lerp(a.Accent, b.Accent, t),
                Shine = Color.Lerp(a.Shine, b.Shine, t), Cracks = Mathf.Lerp(a.Cracks, b.Cracks, t), Strength = Mathf.Lerp(a.Strength, b.Strength, t),
            };
        }

        static Coat C(string plate, string trim, string under, string accent, string shine, float cracks, float strength) => new Coat
        { Plate = Make.Hex(plate), Trim = Make.Hex(trim), Under = Make.Hex(under), Accent = Make.Hex(accent), Shine = Make.Hex(shine), Cracks = cracks, Strength = strength };

        /// <summary>The same colours as FORMS in Art/Sunder/base.py: change both.</summary>
        public static readonly Coat[][] Coats =
        {
            new[]
            {
                C("#b5603a", "#6d3a28", "#2b2422", "#d9a066", "#ff7a1e", 0.1f, 1.6f), C("#9c4228", "#4a2a24", "#241c1c", "#e2a04a", "#ff6a10", 0.7f, 2.2f), C("#59606c", "#8c3a22", "#1d1b1f", "#d8dde6", "#ff5a14", 0.9f, 2.8f),
                C("#17141b", "#3a2630", "#0e0c10", "#c23a24", "#ff2e14", 1.1f, 3.6f), C("#d3c4a6", "#a8875a", "#33241d", "#e8a23c", "#ffc866", 0.9f, 2f),
            },
            new[]
            {
                C("#5fb3ad", "#cfe6dc", "#17323a", "#f0c987", "#7df5e0", 0.1f, 1.5f), C("#2f8fb0", "#d6eef0", "#122a3c", "#ffd27a", "#4fe6ff", 0.7f, 1.7f), C("#bfe2f2", "#5e9cc4", "#14283f", "#eef8ff", "#8fdcff", 0.7f, 1.8f),
                C("#22356b", "#6f8fd0", "#0d1430", "#b9d4ff", "#7ab4ff", 1f, 2.6f), C("#0a1c26", "#12485a", "#04090d", "#5ff2d8", "#3affd2", 1.1f, 2.4f),
            },
        };

        /// <summary>What burns round a fighter: the light it throws and the colour of its blasts.</summary>
        public static Color Aura(int who, int form) => who == 0
            ? form == 4 ? new Color(1f, 0.80f, 0.42f) : form == 3 ? new Color(1f, 0.16f, 0.07f) : new Color(1f, 0.42f - 0.05f * form, 0.10f)
            : form == 4 ? new Color(0.16f, 1f, 0.78f) : form == 3 ? new Color(0.36f, 0.58f, 1f) : form == 2 ? new Color(0.58f, 0.88f, 1f) : new Color(0.22f, 0.80f, 0.92f);

        /// <summary>Where the sun is: over the gap in the rim.</summary>
        public static readonly Vector3 Sun = new Vector3(-0.267f, 0.21f, -0.963f).normalized;

        static Shader body, rock, sky, water, glow;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int
            sun = Shader.PropertyToID("_SunderSun"), column = Shader.PropertyToID("_SunderColumn"), lampAt = Shader.PropertyToID("_SunderLampAt"), lamp = Shader.PropertyToID("_SunderLamp"), dim = Shader.PropertyToID("_SunderDim");
        static readonly int[] paint = { Shader.PropertyToID("_Paint0"), Shader.PropertyToID("_Paint1"), Shader.PropertyToID("_Paint2"), Shader.PropertyToID("_Paint3") };
        static readonly int shine = Shader.PropertyToID("_Shine"), veins = Shader.PropertyToID("_Veins"), flash = Shader.PropertyToID("_Flash"), edge = Shader.PropertyToID("_Edge");

        public const int Lamps = 4;
        public static readonly Vector4[] LampAt = new Vector4[Lamps], Lamp = new Vector4[Lamps];
        static readonly Vector4[] columns = new Vector4[Basin.Count];

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Sunder/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Sunder/" + name);
            return Make.LitBase.shader;
        }

        static Material New(string key, ref Shader shader, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (shader == null) shader = Load(from);
            return made[key] = new Material(shader) { name = key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        public static Material Body() => New("Sunder body", ref body, "SunderBody");
        public static Material Rock() => New("Sunder rock", ref rock, "SunderRock");
        /// <summary>The same stone as it falls: it thins out right in front of an eye.</summary>
        public static Material Falling() { var m = New("Sunder falling", ref rock, "SunderRock"); m.SetVector("_Thin", new Vector4(6.5f, 11f, 0f, 0f)); return m; }
        public static Material Rubble() { var m = New("Sunder rubble", ref rock, "SunderRock"); m.SetVector("_Thin", new Vector4(2f, 3.6f, 0f, 0f)); return m; }
        public static Material Sky() => New("Sunder sky", ref sky, "SunderSky");
        public static Material Water() => New("Sunder water", ref water, "SunderWater");
        public static Material Glow() => New("Sunder glow", ref glow, "SunderGlow");

        /// <summary>A lamp for this picture: where, how far it reaches, and its light.</summary>
        public static void Light(int slot, Vector3 at, float reach, Color color, float strength)
        {
            LampAt[slot] = new Vector4(at.x, at.y, at.z, 1f / Mathf.Max(0.1f, reach));
            Lamp[slot] = Linear(color, strength);
        }

        /// <summary>Hands everything that changes to the shaders. darker: how far the world steps back for whoever has the stage.</summary>
        public static void Set(float time, int standing, float darker, Color tint)
        {
            Shader.SetGlobalVector(sun, new Vector4(Sun.x, Sun.y, Sun.z, time));
            for (int i = 0; i < Basin.Count; i++)
            {
                var c = Basin.Columns[i];
                columns[i] = new Vector4(c.X, c.Z, c.Radius, (standing & 1 << i) != 0 ? c.High : 1f);
            }
            Shader.SetGlobalVectorArray(column, columns);
            Shader.SetGlobalVectorArray(lampAt, LampAt);
            Shader.SetGlobalVectorArray(lamp, Lamp);
            var t = Linear(tint, 1f);
            Shader.SetGlobalVector(dim, new Vector4(t.x, t.y, t.z, darker));
        }

        public static Vector4 Linear(Color c, float strength)
        {
            float To(float v) => Mathf.Pow(Mathf.Max(0f, v), 2.2f) * strength;
            return new Vector4(To(c.r), To(c.g), To(c.b), 1f);
        }

        /// <summary>Fills in a fighter's paints. over: light laid over all of it, its alpha says how much.</summary>
        public static void Dress(MaterialPropertyBlock b, int who, Coat coat, Color over, Color rim, float glows)
        {
            b.SetColor(paint[0], coat.Plate); b.SetColor(paint[1], coat.Trim); b.SetColor(paint[2], coat.Under); b.SetColor(paint[3], coat.Accent);
            b.SetColor(shine, new Color(coat.Shine.r, coat.Shine.g, coat.Shine.b, coat.Strength * glows));
            b.SetVector(veins, new Vector4(coat.Cracks, who == 0 ? 0.045f : 0.032f, who == 0 ? 7f : 10f, who));
            b.SetColor(flash, over);
            b.SetColor(edge, rim);
        }

        /// <summary>
        /// A new copy of a model, facing +z. Its parts are named Part_Material, or Part-Forms_Material for one that is only
        /// there in some forms: each is handed to `each` as the part's name and those forms (null: all of them).
        /// </summary>
        public static Transform Put(string name, Transform parent, Material material, System.Action<Renderer, string, string> each)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Sunder/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Sunder/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, forms = null;
                int dash = part.IndexOf('-');
                if (dash > 0) { forms = part.Substring(dash + 1); part = part.Substring(0, dash); }
                Plain(r, material);
                each(r, part, forms);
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

        /// <summary>Hangs a part of a model on a joint, exactly as it lay in the model with that joint at the middle.</summary>
        public static void Hang(Renderer r, Transform holder, Transform joint)
        {
            var t = r.transform;
            Quaternion turn = Quaternion.Inverse(holder.rotation) * t.rotation;
            Vector3 at = holder.InverseTransformPoint(t.position), size = t.lossyScale;
            t.SetParent(joint, false);
            t.localPosition = at; t.localRotation = turn; t.localScale = size;
        }
    }
}
