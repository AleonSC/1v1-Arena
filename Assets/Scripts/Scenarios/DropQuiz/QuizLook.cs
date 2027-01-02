using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quiz
{
    /// <summary>Brings in the models made in Blender (see Art/DropQuiz) and gives them their materials, by the names of their meshes.</summary>
    public static class QuizLook
    {
        public static readonly Color Gold = Make.Hex("#ffc637"), Cream = Make.Hex("#fff1cf"), Night = Make.Hex("#1d1440"), Grape = Make.Hex("#3a2478"), Teal = Make.Hex("#17c3c9"), Pink = Make.Hex("#ff4f9a"), Goo = Make.Hex("#7dff3c"),
            Good = Make.Hex("#53e27a"), Bad = Make.Hex("#ff4d4d");
        /// <summary>Where the spotlights on the players are: KEY in Quiz.cginc.</summary>
        public static readonly Vector3 Key = new Vector3(0f, 0.83f, -0.558f);
        /// <summary>What each player's side of the studio is painted with.</summary>
        public static readonly Color[] Team = { Make.Hex("#f0402e"), Make.Hex("#2f7bff") };

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int look = Shader.PropertyToID("_Look"), paint = Shader.PropertyToID("_Paint");

        public static Material New(string key, string shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!shaders.TryGetValue(shader, out var s) || s == null)
            {
                shaders[shader] = s = Resources.Load<Shader>("DropQuiz/" + shader);
                if (s == null) { Debug.LogError("Missing shader: Resources/DropQuiz/" + shader); s = Make.LitBase.shader; }
            }
            return made[key] = new Material(s) { name = "Drop Quiz " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        static Vector4 Finish(string surface) => surface switch { "Shiny" => new Vector4(0.75f, 0f, 0f, 0f), "Metal" => new Vector4(0.75f, 0.7f, 0f, 0f), "Cloth" => new Vector4(0.1f, 0f, 0f, 0f), "Glow" => new Vector4(0.5f, 0f, 1f, 0f), _ => new Vector4(0.3f, 0f, 0f, 0f) };

        static Material For(string surface, bool set)
        {
            if (surface == "Bulb" || set && surface == "Glow") return New("bulbs", "QuizBulb");
            if (surface == "Face") return New("face", "QuizFace");
            var m = New((set ? "set " : "") + surface, set ? "QuizRoom" : "QuizSolid");
            m.SetVector(look, Finish(surface));
            if (set) m.SetTexture("_Light", Resources.Load<Texture2D>("DropQuiz/Light"));
            return m;
        }

        /// <summary>
        /// A new copy of a model, with its front to the audience: what is to the right and far away in Blender is so here. Each of its
        /// meshes is named Part_Surface, and handed to `each` with the part. set: it's the studio, whose light is on a picture.
        /// </summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string> each = null, bool set = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var source = Resources.Load<GameObject>("DropQuiz/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/DropQuiz/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Flat";
                r.sharedMaterial = For(surface, set);
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.shadowCastingMode = set ? ShadowCastingMode.Off : ShadowCastingMode.On; // the studio's own shadows are on its picture
                r.receiveShadows = true;
                each?.Invoke(r, part);
            }
            return holder;
        }

        /// <summary>Something to turn a few parts round. at: seen from the audience, in the space of `under`.</summary>
        public static Transform Pivot(string name, Transform under, Vector3 at, IEnumerable<Renderer> parts)
        {
            var t = new GameObject(name).transform;
            t.SetParent(under, false);
            t.localPosition = at;
            foreach (var r in parts) r.transform.SetParent(t, true);
            return t;
        }

        /// <summary>A colour on top of a part's own, and how much it shines by itself.</summary>
        public static void Tint(Renderer r, MaterialPropertyBlock block, Color c, float smooth, float glow)
        {
            block.Clear();
            block.SetColor(paint, c);
            block.SetVector(look, new Vector4(smooth, 0f, glow, 0f));
            r.SetPropertyBlock(block);
        }

        /// <summary>A lamp: its colour, and how far it's on. Above 1 it dazzles.</summary>
        public static void Lamp(Renderer r, MaterialPropertyBlock block, Color c, float on)
        {
            Color dim = Make.Shade(c, 0.16f);
            Tint(r, block, on <= 1f ? Color.Lerp(dim, c, on) : Color.Lerp(c, Color.white, Mathf.Clamp01(on - 1f)), 0.6f, Mathf.Clamp01(on));
        }

        public static Renderer Mesh(string name, Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>A flat grid from (x0, z0) to (x1, z1), fine enough for waves.</summary>
        public static Mesh Sheet(float x0, float z0, float x1, float z1, int wide, int deep)
        {
            var points = new Vector3[(wide + 1) * (deep + 1)];
            var faces = new int[wide * deep * 6];
            for (int j = 0, n = 0; j <= deep; j++) for (int i = 0; i <= wide; i++, n++) points[n] = new Vector3(Mathf.Lerp(x0, x1, i / (float)wide), 0f, Mathf.Lerp(z0, z1, j / (float)deep));
            for (int j = 0, n = 0; j < deep; j++)
                for (int i = 0; i < wide; i++)
                {
                    int a = j * (wide + 1) + i, b = a + wide + 1;
                    faces[n++] = a; faces[n++] = b; faces[n++] = b + 1; faces[n++] = a; faces[n++] = b + 1; faces[n++] = a + 1;
                }
            var mesh = new Mesh { name = "Slime", vertices = points, triangles = faces };
            mesh.bounds = new Bounds(new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f), new Vector3(x1 - x0, 1f, z1 - z0));
            return mesh;
        }

        /// <summary>A beam of light: from a lamp at the origin 1 m along +z, where it is 1 m across.</summary>
        public static Mesh Cone(float lamp)
        {
            const int around = 28;
            var points = new Vector3[(around + 1) * 2];
            var normals = new Vector3[points.Length];
            var uv = new Vector2[points.Length];
            var faces = new int[around * 6];
            for (int i = 0; i <= around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                points[i * 2] = d * lamp; points[i * 2 + 1] = d * 0.5f + Vector3.forward;
                normals[i * 2] = normals[i * 2 + 1] = d;
                uv[i * 2] = Vector2.zero; uv[i * 2 + 1] = Vector2.up;
                if (i == around) break;
                int f = i * 6, v = i * 2;
                faces[f] = v; faces[f + 1] = v + 1; faces[f + 2] = v + 3; faces[f + 3] = v; faces[f + 4] = v + 3; faces[f + 5] = v + 2;
            }
            return new Mesh { name = "Beam", vertices = points, normals = normals, uv = uv, triangles = faces };
        }
    }

    /// <summary>
    /// On the camera. The kids are lit as in the face-off (Resources/Den/DenStage.cginc), but only while this camera draws: the living
    /// room's own light has to be as it was afterwards.
    /// </summary>
    public sealed class QuizEyes : MonoBehaviour
    {
        /// <summary>How much of the studio's light is on, and how brightly its lamps shine.</summary>
        public Color House = Color.white;
        public float Lamps = 1f;
        /// <summary>For the strings of bulbs: how far the light has run, how dark the others are, all at once, how brightly.</summary>
        public Vector4 Chase;

        static readonly int stage = Shader.PropertyToID("_DenStage"), key = Shader.PropertyToID("_DenKey"), left = Shader.PropertyToID("_DenLeft"), right = Shader.PropertyToID("_DenRight"), house = Shader.PropertyToID("_QuizHouse"), chase = Shader.PropertyToID("_QuizChase");

        Vector4 Light(Color c, float strength) { c = c.linear; return new Vector4(c.r * strength * House.r, c.g * strength * House.g, c.b * strength * House.b, 0f); }

        void OnPreRender()
        {
            Shader.SetGlobalVector(stage, new Vector4(1f, 0f, 0f, 1f));
            Shader.SetGlobalVector(key, Light(new Color(1f, 0.96f, 0.90f), 1.35f));
            Shader.SetGlobalVector(left, Light(new Color(0.25f, 0.92f, 1f), 0.8f));
            Shader.SetGlobalVector(right, Light(new Color(1f, 0.45f, 0.75f), 0.8f));
            Shader.SetGlobalVector(house, new Vector4(House.r, House.g, House.b, Lamps));
            Shader.SetGlobalVector(chase, Chase);
        }

        void OnPostRender() => Shader.SetGlobalVector(stage, Vector4.zero);
        void OnDisable() => Shader.SetGlobalVector(stage, Vector4.zero);
    }
}
