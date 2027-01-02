using System.Collections.Generic;
using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Skysunder) and sets the light. The fighters are painted here: a model only
    /// says which of four paints goes where, so one model can be in any form, or half way between two.
    /// </summary>
    public static class SunderLook
    {
        /// <summary>One form's four paints, and what shines: fire, eyes, lamps.</summary>
        public struct Coat
        {
            public Color Plate, Trim, Under, Accent, Shine;

            public static Coat Mix(Coat a, Coat b, float t) => new Coat
            {
                Plate = Color.Lerp(a.Plate, b.Plate, t), Trim = Color.Lerp(a.Trim, b.Trim, t), Under = Color.Lerp(a.Under, b.Under, t), Accent = Color.Lerp(a.Accent, b.Accent, t),
                Shine = Color.Lerp(a.Shine, b.Shine, t),
            };
        }

        static Coat C(string plate, string trim, string under, string accent, string shine) => new Coat
        { Plate = Make.Hex(plate), Trim = Make.Hex(trim), Under = Make.Hex(under), Accent = Make.Hex(accent), Shine = Make.Hex(shine) };

        /// <summary>The same colours as FORMS in Art/Skysunder/base.py: change both.</summary>
        public static readonly Coat[][] Coats =
        {
            new[]
            {
                C("#f4742a", "#a5281f", "#41374a", "#ffc53d", "#ffa01f"), C("#ee4f22", "#7d1a24", "#392f43", "#ffc22e", "#ff8a14"), C("#8d9cb8", "#c23a1f", "#322d41", "#f2f5fb", "#ff7a1c"),
                C("#3b3150", "#8a1430", "#221c30", "#ff4a2a", "#ff3a1c"), C("#fff0d2", "#d8912c", "#54372c", "#ffc53a", "#ffcf5a"),
            },
            new[]
            {
                C("#25c4bd", "#f1fbf6", "#27497e", "#ffcb52", "#8dfff0"), C("#1f95e0", "#eef8ff", "#243a78", "#ffcb4a", "#6cecff"), C("#a9e2ff", "#3f8fdc", "#2b3f85", "#f4fbff", "#a5ecff"),
                C("#4058d8", "#b9c9ff", "#221f5c", "#ffd75a", "#a9c8ff"), C("#0f6f78", "#54f0cf", "#12253e", "#8bffe6", "#6cffe0"),
            },
        };
        static readonly Color[] cores = { Make.Hex("#fff6c4"), Color.white }, rims = { Make.Hex("#ffd86a"), Make.Hex("#a8fff2") };

        /// <summary>What a fighter's energy is drawn with: white heat, its colour, the same in the dark, the shine round it, the line round the body, the sparks of another colour, and the light it throws.</summary>
        public struct Inks
        {
            public Color Hot, Mid, Low, Halo, Line, Bolt, Flare;

            public static Inks Mix(Inks a, Inks b, float t) => new Inks
            {
                Hot = Color.Lerp(a.Hot, b.Hot, t), Mid = Color.Lerp(a.Mid, b.Mid, t), Low = Color.Lerp(a.Low, b.Low, t), Halo = Color.Lerp(a.Halo, b.Halo, t),
                Line = Color.Lerp(a.Line, b.Line, t), Bolt = Color.Lerp(a.Bolt, b.Bolt, t), Flare = Color.Lerp(a.Flare, b.Flare, t),
            };
        }

        static Inks I(string hot, string mid, string low, string halo, string line, string bolt, string flare) => new Inks
        { Hot = Make.Hex(hot), Mid = Make.Hex(mid), Low = Make.Hex(low), Halo = Make.Hex(halo), Line = Make.Hex(line), Bolt = Make.Hex(bolt), Flare = Make.Hex(flare) };

        static readonly Inks[][] inks =
        {
            new[] { I("#fff0d8", "#ff2450", "#c20a34", "#5a2cff", "#ffe27a", "#ff8a1e", "#ff3a6c"), I("#fff0d8", "#ff3a2a", "#c2101a", "#a02cff", "#ffe27a", "#ff9a1e", "#ff4a4a"), I("#fff0e0", "#ff5a1a", "#b81a10", "#7a2cff", "#ffd9a0", "#ffb01e", "#ff6a3a"),
                    I("#ffe0d8", "#ff1426", "#7a0418", "#a01cff", "#ff9a7a", "#ff6a1e", "#ff2a40"), I("#fffdf0", "#ffb81f", "#e0620a", "#ff7a2a", "#fff6c8", "#ff5a1e", "#ffb03c") },
            new[] { I("#f0ffff", "#1fb4ff", "#0a4fd0", "#6a35ff", "#c8fff6", "#3dffd0", "#38a8ff"), I("#f0ffff", "#1f9aff", "#0a3cd0", "#4a35ff", "#c8f4ff", "#3df0ff", "#3894ff"), I("#f8ffff", "#62d4ff", "#1a6ad8", "#5a4cff", "#e4fbff", "#a8fff6", "#6ac8ff"),
                    I("#eef2ff", "#4f78ff", "#1c2cc8", "#9a35ff", "#c4d4ff", "#ffe05a", "#5a7cff"), I("#f4fffb", "#14f5b4", "#078a80", "#2a7aff", "#d8fff2", "#3da8ff", "#22ffbe") },
        };

        /// <summary>form: with halves, on the way from one to the next.</summary>
        public static Inks Of(int who, float form)
        {
            int low = Mathf.Clamp(Mathf.FloorToInt(form), 0, Rules.Top), high = Mathf.Min(low + 1, Rules.Top);
            return Inks.Mix(inks[who][low], inks[who][high], form - low);
        }

        /// <summary>A fighter's own colour: the light it throws, its blasts, and its side of the HUD.</summary>
        public static Color Aura(int who, int form) => inks[who][form].Flare;

        static Shader body, line, stone, sky, glow, storm, frame;
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly int
            sun = Shader.PropertyToID("_SunderSun"), star = Shader.PropertyToID("_SunderStar"), colours = Shader.PropertyToID("_SunderVoid"), land = Shader.PropertyToID("_SunderLand"), stage = Shader.PropertyToID("_SunderStage"), lampAt = Shader.PropertyToID("_SunderLampAt"), lamp = Shader.PropertyToID("_SunderLamp"), dim = Shader.PropertyToID("_SunderDim"),
            blast = Shader.PropertyToID("_SunderBlast"), flare = Shader.PropertyToID("_SunderFlare"), ink = Shader.PropertyToID("_SunderInk"), heart = Shader.PropertyToID("_SunderHeart");
        static readonly int[] paint = { Shader.PropertyToID("_Paint0"), Shader.PropertyToID("_Paint1"), Shader.PropertyToID("_Paint2"), Shader.PropertyToID("_Paint3") };
        static readonly int shine = Shader.PropertyToID("_Shine"), core = Shader.PropertyToID("_Core"), flash = Shader.PropertyToID("_Flash"), edge = Shader.PropertyToID("_Edge"), outline = Shader.PropertyToID("_Line"), halo = Shader.PropertyToID("_Halo"), toward = Shader.PropertyToID("_Toward");

        public const int Lamps = 4;
        public static readonly Vector4[] LampAt = new Vector4[Lamps], Lamp = new Vector4[Lamps];
        static readonly Vector4[] shades = new Vector4[8];

        /// <summary>Where each fighter's energy is and how strong (w), and its light: the sky, the two of them and the stones are lit by it. Filled in by SunderView.</summary>
        public static readonly Vector4[] Blast = new Vector4[2], Flare = new Vector4[2];
        /// <summary>Where the two of them are, for SunderStorm: w is 1 if nothing nearby may cover one that is further off.</summary>
        public static readonly Vector4[] Heart = new Vector4[2];
        static readonly Vector4[] sets = new Vector4[SunderStorm.Sets * 4];

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Skysunder/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Skysunder/" + name);
            return Make.LitBase.shader;
        }

        static Material New(string key, ref Shader shader, string from)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (shader == null) shader = Load(from);
            return made[key] = new Material(shader) { name = key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>A fighter's own, so that each keeps the line round the other one off itself.</summary>
        public static Material Body(int who) { var m = New("Sunder body " + who, ref body, "SunderBody"); m.SetFloat("_Who", who + 1f); return m; }
        public static Material Line(int who) { var m = New("Sunder line " + who, ref line, "SunderLine"); m.SetFloat("_Who", who + 1f); return m; }
        /// <summary>What stands, and what doesn't any more: bits thin out right in front of an eye.</summary>
        public static Material Stone() => New("Sunder stone", ref stone, "SunderStone");
        public static Material Broken() { var m = New("Sunder broken", ref stone, "SunderStone"); m.SetVector("_Thin", new Vector4(6.5f, 11f, 0f, 0f)); return m; }
        public static Material Rubble() { var m = New("Sunder rubble", ref stone, "SunderStone"); m.SetVector("_Thin", new Vector4(2f, 3.6f, 0f, 0f)); return m; }
        public static Material Sky() => New("Sunder sky", ref sky, "SunderSky");
        public static Material Glow() => New("Sunder glow", ref glow, "SunderGlow");
        public static Material Storm() => New("Sunder storm", ref storm, "SunderStorm");
        /// <summary>The same for what is part of the stage: behind all that the fight throws up.</summary>
        public static Material Far() { var m = New("Sunder far", ref storm, "SunderStorm"); m.renderQueue = 2960; return m; }
        /// <summary>For PostFx.Before, or null if it can't be had.</summary>
        public static Material Frame() { var m = New("Sunder frame", ref frame, "SunderFrame"); return frame.isSupported && m.passCount >= 2 ? m : null; }

        /// <summary>One set of inks for SunderStorm.</summary>
        public static void Ink(int set, Color hot, Color mid, Color low, Color shine) { sets[set * 4] = hot; sets[set * 4 + 1] = mid; sets[set * 4 + 2] = low; sets[set * 4 + 3] = shine; }

        /// <summary>A lamp for this picture: where, how far it reaches, and its light.</summary>
        public static void Light(int slot, Vector3 at, float reach, Color color, float strength)
        {
            LampAt[slot] = new Vector4(at.x, at.y, at.z, 1f / Mathf.Max(0.1f, reach));
            Lamp[slot] = Linear(color, strength);
        }

        /// <summary>The light and the colours of a stage, and what is in its sky. Once for each fight.</summary>
        public static void Go(Stage s)
        {
            var all = new[] { s.Deep, s.Cloud, s.Edge, s.Key, s.Shade, s.Hot, s.Mid, s.Low };
            for (int i = 0; i < all.Length; i++) shades[i] = Linear(Paint(all[i]), 1f);
            lit = s.Sun;
            Shader.SetGlobalVectorArray(colours, shades);
            Shader.SetGlobalVector(star, new Vector4(s.At.x, s.At.y, s.At.z, s.Twist == Twist.Star ? 1f : 0f));
            Shader.SetGlobalVector(land, new Vector4(s.Land.x, s.Land.y, s.Land.z, s.LandSize));
            Shader.SetGlobalVector(stage, new Vector4(s.Kind, s.Number, s.Twist == Twist.Mirrors ? 1f : 0f, 0f));
            Ink(SunderStorm.Stage, Paint(s.Hot), Paint(s.Mid), Paint(s.Low), Paint(s.Mid));
        }
        static Vector3 lit = Vector3.up;

        public static Color Paint(Vector3 c) => new Color(c.x, c.y, c.z);

        /// <summary>Hands everything that changes to the shaders. darker: how far the world steps back for whoever has the stage.</summary>
        public static void Set(float time, float darker, Color tint)
        {
            Shader.SetGlobalVector(sun, new Vector4(lit.x, lit.y, lit.z, time));
            Shader.SetGlobalVectorArray(lampAt, LampAt);
            Shader.SetGlobalVectorArray(lamp, Lamp);
            Shader.SetGlobalVectorArray(blast, Blast);
            Shader.SetGlobalVectorArray(flare, Flare);
            Shader.SetGlobalVectorArray(ink, sets);
            Shader.SetGlobalVectorArray(heart, Heart);
            var t = Linear(tint, 1f);
            Shader.SetGlobalVector(dim, new Vector4(t.x, t.y, t.z, darker));
        }

        public static Vector4 Linear(Color c, float strength)
        {
            float To(float v) => Mathf.Pow(Mathf.Max(0f, v), 2.2f) * strength;
            return new Vector4(To(c.r), To(c.g), To(c.b), 1f);
        }

        /// <summary>Fills in a fighter's paints. over: light laid over all of it, its alpha says how much. heat: how brightly it shines, 1 as always. from: which way its own energy is, and how strong (w). round: how strong the shine round it is.</summary>
        public static void Dress(MaterialPropertyBlock b, int who, Coat coat, Inks inks, Color over, float heat, Vector4 from, float round)
        {
            b.SetColor(paint[0], coat.Plate); b.SetColor(paint[1], coat.Trim); b.SetColor(paint[2], coat.Under); b.SetColor(paint[3], coat.Accent);
            b.SetColor(shine, new Color(coat.Shine.r, coat.Shine.g, coat.Shine.b, heat));
            b.SetColor(core, cores[who]);
            b.SetColor(flash, over);
            b.SetColor(edge, rims[who]);
            b.SetColor(outline, inks.Line);
            b.SetColor(halo, new Color(inks.Mid.r, inks.Mid.g, inks.Mid.b, round));
            b.SetVector(toward, from);
        }

        /// <summary>
        /// A new copy of a model, facing +z. Its parts are named Part_Material, or Part-Forms_Material for one that is only
        /// there in some forms: each is handed to `each` as the part's name and those forms (null: all of them).
        /// </summary>
        public static Transform Put(string name, Transform parent, Material material, System.Action<Renderer, string, string> each)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Skysunder/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Skysunder/" + name); return holder; }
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
