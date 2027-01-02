using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Foam
{
    /// <summary>Brings in the models made in Blender (see Art/SoldSeparately) and gives them their materials, by the names of their meshes. The lawn and the sky are made here.</summary>
    public static class FoamLook
    {
        public static readonly Color Yellow = Make.Hex("#ffdc28"), Pink = Make.Hex("#ff3c8c"), Orange = Make.Hex("#ff6a13"), Purple = Make.Hex("#6a30aa"), Cream = Make.Hex("#fff6dc"), Aqua = Make.Hex("#28d4e8"), Lime = Make.Hex("#8fe82f"), Danger = Make.Hex("#ff2d20");
        static readonly Color[] team = { Make.Hex("#e8433a"), Make.Hex("#2f7bff") };
        public static Color Of(int player) => team[player & 1];

        /// <summary>The way to the sun: SUN in Foam.cginc.</summary>
        public static readonly Vector3 Sun = new Vector3(0.76f, 0.60f, -0.25f);
        /// <summary>How high the grass begins. The mats are as thick as that, and they stand on those at 0. See Art/SoldSeparately/base.py.</summary>
        public const float Lawn = -0.03f;
        /// <summary>Half of a mat, as modelled: models.py and FoamLawn.shader have the same.</summary>
        public const float MatWide = 1.625f, MatDeep = 1.05f;

        // Where things turn round: see Art/SoldSeparately/models.py
        public static readonly Vector3 Drum = new Vector3(0f, 0.020f, 0.215f), Trigger = new Vector3(0f, 0.010f, 0.045f), Sprinkler = new Vector3(1.75f, Lawn + 0.13f, 4.62f), Duck = new Vector3(-2.83f, 0.27f, 0.37f);
        public static Vector3 Swing(int i) => new Vector3(3.35f, 1.95f, 1.55f + (i == 0 ? -0.5f : 0.5f));
        public static readonly Vector2 Pool = new Vector2(-3.05f, 0.55f);
        public const float PoolWide = 0.74f, PoolHigh = 0.245f;

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly int look = Shader.PropertyToID("_Look"), paint = Shader.PropertyToID("_Paint"), clock = Shader.PropertyToID("_FoamClock");

        public static Material New(string key, string shader)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!shaders.TryGetValue(shader, out var s) || s == null)
            {
                shaders[shader] = s = Resources.Load<Shader>("SoldSeparately/" + shader);
                if (s == null) { Debug.LogError("Missing shader: Resources/SoldSeparately/" + shader); s = Make.LitBase.shader; }
            }
            return made[key] = new Material(s) { name = "Sold Separately " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>For all of its shaders. wind: 1 is a breeze.</summary>
        public static void Set(float time, float wind) => Shader.SetGlobalVector(clock, new Vector4(time, wind, 0f, 0f));

        /// <summary>How smooth, and how much of it is metal: base.py has the same.</summary>
        static Vector4 Finish(string surface) => surface switch { "Wood" => new Vector4(0.15f, 0f), "Plastic" => new Vector4(0.62f, 0f), "Gloss" => new Vector4(0.9f, 0f), "Rubber" => new Vector4(0.3f, 0f), "Metal" => new Vector4(0.7f, 0.8f), "Cloth" => new Vector4(0.05f, 0f), "Pane" => new Vector4(0.97f, 0f), _ => new Vector4(0.2f, 0f) };

        static Material For(string surface)
        {
            if (surface == "Leaf") return New(surface, "FoamLeaf");
            if (surface == "Water") return New(surface, "FoamWater");
            var m = New(surface, "FoamSolid");
            m.SetVector(look, Finish(surface));
            return m;
        }

        /// <summary>A new copy of a model, looking along z. Each of its meshes is named Part_Surface, and handed to `each` with the part.</summary>
        public static Transform Put(string name, Transform parent, System.Action<Renderer, string> each = null)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("SoldSeparately/" + name);
            if (source == null) { Debug.LogError("Missing model: Resources/SoldSeparately/" + name); return holder; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : r.name, surface = cut > 0 ? r.name.Substring(cut + 1) : "Flat";
                r.sharedMaterial = For(surface);
                Quiet(r);
                r.shadowCastingMode = surface == "Water" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                each?.Invoke(r, part);
            }
            return holder;
        }

        static void Quiet(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.receiveShadows = true;
        }

        /// <summary>Something to turn a few parts round. at: in the space of `under`.</summary>
        public static Transform Pivot(string name, Transform under, Vector3 at, IEnumerable<Renderer> parts)
        {
            var t = new GameObject(name).transform;
            t.SetParent(under, false);
            t.localPosition = at;
            foreach (var r in parts) r.transform.SetParent(t, true);
            return t;
        }

        /// <summary>A colour on top of a part's own.</summary>
        public static void Tint(Renderer r, MaterialPropertyBlock block, Color c)
        {
            block.Clear();
            block.SetColor(paint, c);
            r.SetPropertyBlock(block);
        }

        public static Renderer Mesh(string name, Transform parent, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            Quiet(r);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        // ---------------------------------------------------------------- the lawn and the sky

        /// <summary>A box of nothing but directions. The shader puts it round whichever camera is drawing.</summary>
        public static Mesh Sky()
        {
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
            return new Mesh { name = "Sky", vertices = p, triangles = new[] { 0, 1, 3, 0, 3, 2, 5, 4, 6, 5, 6, 7, 4, 0, 2, 4, 2, 6, 1, 5, 7, 1, 7, 3, 2, 3, 7, 2, 7, 6, 4, 5, 1, 4, 1, 0 }, bounds = new Bounds(Vector3.zero, Vector3.one * 900f) };
        }

        /// <summary>All the ground there is, as far as the haze.</summary>
        public static Mesh Ground()
        {
            const float far = 90f;
            var mesh = new Mesh { name = "Lawn", vertices = new[] { new Vector3(-far, Lawn, -far), new Vector3(-far, Lawn, far), new Vector3(far, Lawn, far), new Vector3(far, Lawn, -far) }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Every blade of grass inside the fence, in stripes as the mower left them: see FoamGrass.shader. Closest together round the mats, where one looks.</summary>
        public static Mesh Blades(int count)
        {
            var dice = new System.Random(7);
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var at = new Vector3[count * 3]; var wide = new Vector3[count * 3]; var color = new Color32[count * 3]; var lean = new Vector2[count * 3]; var tris = new int[count * 3];
            // As the lawn under them, a little darker and lighter in turns
            Color dark = new Color(0.10f, 0.26f, 0.027f), light = new Color(0.17f, 0.36f, 0.046f);
            for (int k = 0; k < count;)
            {
                float x = Any(-4.62f, 4.62f), z = Any(-5.55f, 6.42f);
                float near = Mathf.Min(new Vector2(x, z - 3.6f).magnitude, new Vector2(x, z + 3.6f).magnitude);
                if (Any(0f, 1f) > Mathf.Clamp(2.6f / (near + 0.6f), 0.35f, 1f)) continue;
                float px = x - Pool.x, pz = z - Pool.y;
                if (px * px + pz * pz < 0.86f * 0.86f) continue;
                bool mat = Mathf.Abs(x) < MatWide + 0.01f && Mathf.Abs(Mathf.Abs(z) - 3.1f) < MatDeep + 0.01f;
                if (mat) continue;
                // It's trodden down next to the mats
                float edge = Mathf.Max(Mathf.Abs(x) - MatWide, Mathf.Abs(Mathf.Abs(z) - 3.1f) - MatDeep);
                float tall = Any(0.040f, 0.080f) * Mathf.Lerp(0.55f, 1f, edge * 3f), half = Any(0.0030f, 0.0055f), yaw = Any(0f, 6.2832f), way = Any(0f, 6.2832f), much = Any(0f, 0.034f);
                bool stripe = Mathf.Sin((x + 9f) * 5.0671f) > 0f;
                Color c = (stripe ? light : dark) * Any(0.70f, 1.32f);
                if (Any(0f, 1f) < 0.035f) c = Color.Lerp(c, new Color(0.45f, 0.38f, 0.10f), 0.6f); // a dry one
                Color32 shown = new Color(c.r, c.g, c.b, 1f).gamma;
                for (int i = 0; i < 3; i++)
                {
                    int v = k * 3 + i;
                    at[v] = new Vector3(x, Lawn, z);
                    wide[v] = new Vector3(Mathf.Cos(yaw) * half, tall, Mathf.Sin(yaw) * half);
                    lean[v] = new Vector2(Mathf.Cos(way) * much, Mathf.Sin(way) * much);
                    shown.a = (byte)(i == 0 ? 0 : i == 1 ? 128 : 255);
                    color[v] = shown;
                    tris[v] = v;
                }
                k++;
            }
            var mesh = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32, vertices = at, normals = wide, colors32 = color, uv = lean };
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(new Vector3(0f, 0f, 0.4f), new Vector3(9.6f, 0.4f, 12.4f));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    /// <summary>
    /// On each player's camera. The kids stand in the sun (Resources/Den/DenStage.cginc, InYard), but only while this camera draws: the
    /// living room's own light has to be as it was afterwards.
    /// </summary>
    public sealed class FoamEyes : MonoBehaviour
    {
        static readonly int stage = Shader.PropertyToID("_DenStage");
        void OnPreRender() => Shader.SetGlobalVector(stage, new Vector4(5f, 0f, 0f, 1f));
        void OnPostRender() => Shader.SetGlobalVector(stage, Vector4.zero);
        void OnDisable() => Shader.SetGlobalVector(stage, Vector4.zero);
    }

    /// <summary>
    /// What a player's picture goes through last (Resources/SoldSeparately/FoamTape.shader): a videotape. It has to be added after PostFx, and is
    /// there with "Glow effects" off, too: it's how the game looks.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FoamTape : MonoBehaviour
    {
        static readonly int tape = Shader.PropertyToID("_Tape");
        /// <summary>How badly the picture is torn just now, 0 to 1, and how much of a tape it is at all.</summary>
        public float Torn, Much = 1f;
        Material material;

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null) material = FoamLook.New("tape", "FoamTape");
            // As many lines as a television has, but never so many that they'd flicker against the screen's own
            float lines = Mathf.Min(480f, source.height / 2f);
            material.SetVector(tape, new Vector4(Time.unscaledTime % 600f, Torn, lines, Much));
            Graphics.Blit(source, destination, material);
        }
    }
}
