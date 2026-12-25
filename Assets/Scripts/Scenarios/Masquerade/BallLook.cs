using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Masked
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/Masquerade) and gives them their materials. Every mesh in them is named
    /// Part_Material, and that is all the game goes by.
    /// </summary>
    public static class BallLook
    {
        public enum Mark { Errand, Aim, Player, Chime }

        /// <summary>Texture, smoothness, metalness, kind and shine, as Masked.shader wants them. Textures the ball doesn't have are Heist's.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float kind, float shines)> Table = new Dictionary<string, (string, float, float, float, float)>
        {
            ["Dress"] = ("Smooth", 0f, 0f, 2f, 0f), ["Marble"] = ("Marble", 0.86f, 0f, 0f, 0f), ["Tiles"] = ("Tiles", 0.8f, 0f, 0f, 0f),
            ["Stone"] = ("Stone", 0.25f, 0f, 0f, 0f), ["Plaster"] = ("Plaster", 0.18f, 0f, 0f, 0f), ["Parquet"] = ("Parquet", 0.7f, 0f, 0f, 0f),
            ["Wood"] = ("Wood", 0.62f, 0f, 0f, 0f), ["Fabric"] = ("Fabric", 0.08f, 0f, 0f, 0f), ["Damask"] = ("Damask", 0.4f, 0f, 0f, 0f),
            ["Gold"] = ("Metal", 0.86f, 1f, 0f, 0f), ["Silver"] = ("Metal", 0.92f, 1f, 0f, 0f), ["Lacquer"] = ("Smooth", 0.95f, 0f, 0f, 0f),
            ["Paint"] = ("Smooth", 0.6f, 0f, 0f, 0f), ["Portrait"] = ("Portrait", 0.45f, 0f, 1f, 0f),
            ["Glow"] = ("Smooth", 0f, 0f, 0f, 1f), ["Sky"] = ("Smooth", 0f, 0f, 0f, 2f),
        };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, mirror, deep, depth, floor, mark;
        static readonly int look = Shader.PropertyToID("_Look"), mood = Shader.PropertyToID("_MaskedMood"), flash = Shader.PropertyToID("_MaskedFlash");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("Masquerade/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/Masquerade/" + name);
            return Make.LitBase.shader;
        }

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("Masquerade/" + name);
            return t != null ? t : Resources.Load<Texture2D>("Heist/" + name);
        }

        /// <summary>The lighting that never changes. Call when a round is set up: the scene may have been reloaded.</summary>
        public static void Prepare()
        {
            if (solid == null)
            {
                solid = Load("Masked"); mirror = Load("MaskedMirror"); deep = Load("MaskedDeep");
                depth = Load("MaskedDepth"); floor = Load("MaskedFloor"); mark = Load("MaskedMark");
            }
            Shader.SetGlobalTexture("_MaskedLight", Resources.Load<Texture2D>("Masquerade/Light"));
            Shader.SetGlobalTexture("_MaskedAir", Resources.Load<Texture2D>("Masquerade/Air"));
            Shader.SetGlobalTexture("_MaskedAround", Resources.Load<Texture2D>("Masquerade/Around"));
            Mood(1f, 0f, Vector3.zero, 0f);
        }

        /// <summary>How bright the candles are, how frightened the room is (0 to 1), and the light of a shot.</summary>
        public static void Mood(float candles, float fear, Vector3 shot, float bright)
        {
            Shader.SetGlobalVector(mood, new Vector4(candles, fear, 0f, 0f));
            Shader.SetGlobalVector(flash, new Vector4(shot.x, shot.y, shot.z, bright));
        }

        static Material New(string key, Shader shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            return made[key] = new Material(shader) { name = key, enableInstancing = true, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Material Get(string name, Shader shader, bool still)
        {
            string key = name + (still ? " still" : "") + (shader == mirror ? " mirrored" : shader == floor ? " floor" : "");
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = Table["Paint"];
            m = New(key, shader);
            m.SetTexture("_Main", Picture(row.texture));
            m.SetVector(look, new Vector4(row.smooth, row.metal, row.kind, row.shines));
            if (shader == floor) return m;
            var bumps = Picture(row.texture + "Bumps");
            if (bumps != null) m.SetTexture("_Bumps", bumps);
            m.SetFloat("_Still", still ? 1f : 0f);
            return m;
        }

        /// <summary>
        /// A new copy of a model, facing +z; each of its pieces goes to `each` with the name of its part. still: it is part of the
        /// room, so its light is on the light map.
        /// </summary>
        public static Transform Put(string name, Transform parent, bool still = false, Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("Masquerade/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/Masquerade/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", of = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                // A mesh with one piece and several materials is drawn with each. The floor: what the room looks like in it, which
                // plank is on top, and the wood itself; what stands on it is drawn upside down in between. See MaskedDeep.shader.
                if (part == "Floor") r.sharedMaterials = new[] { New("Deep", deep), New("Depth", depth), Get(of, floor, true) };
                else if (part == "Room" || part == "Night") r.sharedMaterial = Get(of, solid, still); // the floor has a picture of the room already
                else r.sharedMaterials = new[] { Get(of, solid, still), Get(of, mirror, still) };
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // these shaders do their own light and shade
                r.receiveShadows = false;
                each?.Invoke(r, part);
            }
            return holder;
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

        /// <summary>A mark of light that lies on the floor. radius: how far its ring reaches.</summary>
        public static BallMark On(Transform parent, Mark kind, Color color, float radius, string name)
        {
            var go = Make.Shape(PrimitiveType.Quad);
            go.name = name;
            Make.StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float wide = (radius + 0.12f) * 2f;
            go.transform.localScale = new Vector3(wide, wide, 1f);
            var m = New("Mark " + name, mark);
            m.SetFloat("_Kind", (float)kind);
            m.SetFloat("_Wide", wide);
            Make.NoShadow(go).GetComponent<Renderer>().sharedMaterial = m;
            return new BallMark(go.transform, m, color);
        }
    }

    /// <summary>A mark of light on the floor (MaskedMark.shader).</summary>
    public sealed class BallMark
    {
        readonly Transform at;
        readonly Material look;
        readonly Color color;
        static readonly int tint = Shader.PropertyToID("_Color"), fill = Shader.PropertyToID("_Fill");

        public BallMark(Transform at, Material look, Color color) { this.at = at; this.look = look; this.color = color; }

        public void Hide() { if (at.gameObject.activeSelf) at.gameObject.SetActive(false); }

        public void Show(Vector2 where, float height, float strength = 1f, float along = 0f)
        {
            if (!at.gameObject.activeSelf) at.gameObject.SetActive(true);
            at.localPosition = new Vector3(where.x, height, where.y);
            look.SetColor(tint, new Color(color.r, color.g, color.b, strength));
            look.SetFloat(fill, along);
        }
    }
}
