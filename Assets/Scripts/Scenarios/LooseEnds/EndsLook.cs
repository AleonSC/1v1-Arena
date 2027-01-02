using System.Collections.Generic;
using Ends.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ends
{
    /// <summary>Brings in what was made in Blender (see Art/LooseEnds) and dresses it in the game's own materials.</summary>
    public static class EndsLook
    {
        /// <summary>Texture, and smoothness, metal, kind, what shines: see Ends.shader. Art/LooseEnds/base.py has the same table.</summary>
        static readonly Dictionary<string, (string texture, Vector4 look)> table = new Dictionary<string, (string, Vector4)>
        {
            ["Pad"] = ("Heist/Fabric", new Vector4(0.14f, 0f)), ["Paint"] = ("Heist/Smooth", new Vector4(0.55f, 0f)), ["Steel"] = ("Heist/Metal", new Vector4(0.6f, 0.85f)),
            ["Print"] = ("LooseEnds/Prints", new Vector4(0.45f, 0f, 1f)), ["Label"] = ("LooseEnds/Labels", new Vector4(0.4f, 0f, 4f)), ["Kit"] = (null, new Vector4(0f, 0f, 2f)),
            ["Strap"] = (null, new Vector4(0.25f, 0f, 3f)), ["Lit"] = (null, new Vector4(0f, 0f, 0f, 2f)), ["Glow"] = (null, new Vector4(0f, 0f, 0f, 1f)),
        };

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Transform> kit = new Dictionary<string, Transform>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint"), cell = Shader.PropertyToID("_Cell"), cut = Shader.PropertyToID("_Cut");
        static readonly int stage = Shader.PropertyToID("_DenStage"), alarm = Shader.PropertyToID("_EndsAlarm");

        static T Find<T>(string path) where T : Object
        {
            var it = Resources.Load<T>(path);
            if (it == null) Debug.LogError("Missing: Resources/" + path);
            return it;
        }

        public static Material New(string shader)
        {
            var s = Find<Shader>("LooseEnds/" + shader);
            return new Material(s != null ? s : Make.LitBase.shader) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>still: 0 for what moves, 1 for the walls, 2 for what is outside in the sun.</summary>
        static Material Get(string name, int still)
        {
            string key = name + still;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            if (name == "Glass") return materials[key] = New("EndsGlow");
            if (!table.TryGetValue(name, out var row)) { Debug.LogError("No such material: " + name); row = table["Paint"]; }
            m = New("Ends");
            if (row.texture != null)
            {
                m.SetTexture("_Main", Find<Texture2D>(row.texture));
                var bumps = Resources.Load<Texture2D>(row.texture + "Bumps");
                if (bumps != null) m.SetTexture("_Bumps", bumps);
            }
            m.SetVector("_Look", row.look);
            m.SetFloat("_Still", still);
            return materials[key] = m;
        }

        public static void Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        static string Made(Component r) => r.name.Substring(r.name.LastIndexOf('_') + 1);

        /// <summary>All that stands still, inside and out. Its meshes are named after their part and their material: Body_Steel.</summary>
        public static Transform Station(Transform parent)
        {
            var made = new GameObject("Station").transform;
            made.SetParent(parent, false);
            var source = Find<GameObject>("LooseEnds/Station");
            if (source == null) return made;
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            foreach (var r in Object.Instantiate(source, made, false).GetComponentsInChildren<Renderer>(true)) Plain(r, Get(Made(r), r.name.StartsWith("Out") ? 2 : 1));
            return made;
        }

        /// <summary>One part of Things.fbx, such as "Mug_Kit", under a holder. Null if there's no such part.</summary>
        public static Renderer Part(string name, Transform holder)
        {
            if (!kit.TryGetValue(name, out var it) || it == null)
            {
                kit.Clear();
                var source = Find<GameObject>("LooseEnds/Things");
                if (source != null) foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) kit[f.name] = f.transform;
                if (!kit.TryGetValue(name, out it)) { Debug.LogError("Missing from Things: " + name); return null; }
            }
            var r = Object.Instantiate(it.gameObject, holder, false).GetComponent<Renderer>();
            r.name = name;
            // The file's own turn (Blender's z is up) is on the node above this one, which stays behind.
            r.transform.localRotation = it.rotation;
            r.transform.localScale = it.lossyScale;
            Plain(r, Get(Made(r), 0));
            return r;
        }

        /// <summary>Where a word is on Labels.png: 5 across, 8 down, from the top.</summary>
        public static Rect Label(int label) => new Rect(label % 5 / 5f, 1f - (label / 5 + 1) / 8f, 1f / 5f, 1f / 8f);
        public static Texture2D Labels => labels != null ? labels : labels = Find<Texture2D>("LooseEnds/Labels");
        static Texture2D labels;
        static Mesh sheet;

        public static void Write(Renderer r, int label)
        {
            var at = Label(label);
            block.Clear();
            block.SetVector(cell, new Vector4(at.width, at.height, at.x, at.y));
            r.SetPropertyBlock(block);
        }

        /// <summary>A label on a wall, facing its holder's +z.</summary>
        public static Renderer Sign(Transform holder, float wide, float high)
        {
            var go = Flat("Sign", holder);
            go.transform.localScale = new Vector3(wide, high, 1f);
            var r = go.AddComponent<MeshRenderer>();
            Plain(r, Get("Label", 0));
            return r;
        }

        static GameObject Flat(string name, Transform holder)
        {
            if (sheet == null)
                sheet = new Mesh
                {
                    name = "Ends sheet", hideFlags = HideFlags.DontUnloadUnusedAsset,
                    // Whoever looks at it has the +x side on their left
                    vertices = new[] { new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f), new Vector3(-0.5f, -0.5f) },
                    normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward },
                    uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
                    colors32 = new[] { White, White, White, White }, triangles = new[] { 0, 1, 2, 0, 2, 3 },
                };
            var go = new GameObject(name);
            go.transform.SetParent(holder, false);
            go.AddComponent<MeshFilter>().sharedMesh = sheet;
            return go;
        }

        static readonly Color32 White = new Color32(255, 255, 255, 255);

        /// <summary>A strap in somebody's colour, drawn as far as this (0 to 1), or a light in it.</summary>
        public static void Paint(Renderer r, Color colour, float bright, float far = 1f)
        {
            colour.a = bright;
            block.Clear();
            block.SetColor(tint, colour);
            block.SetFloat(cut, far >= 1f ? 2f : far);
            r.SetPropertyBlock(block);
        }

        /// <summary>One of Mission Control's stamps: see EndsGlow.shader. It has a material of its own.</summary>
        public sealed class Stamp
        {
            public readonly Transform At;
            readonly Renderer drawn;
            readonly Material look;

            public Stamp(Transform parent)
            {
                var go = Flat("Stamp", parent);
                At = go.transform;
                look = New("EndsGlow");
                look.hideFlags = HideFlags.None;
                look.SetFloat("_Kind", 1f);
                look.renderQueue = 3100;
                Plain(drawn = go.AddComponent<MeshRenderer>(), look);
                drawn.enabled = false;
            }

            public void Show(bool on, bool right = false, float there = 0f)
            {
                if (drawn.enabled != on) drawn.enabled = on;
                if (on) look.SetVector("_How", new Vector4(right ? 1f : -1f, there, 0f, 0f));
            }
        }

        // ---------------------------------------------------------------- what surrounds it all

        /// <summary>The Earth and the stars, on the inside of a ball that every camera is in the middle of.</summary>
        public static Material Sky(Transform parent)
        {
            const int round = 16, high = 8;
            var at = new Vector3[(round + 1) * (high + 1)];
            var tris = new int[round * high * 6];
            for (int j = 0; j <= high; j++)
                for (int i = 0; i <= round; i++)
                {
                    float a = i * 2f * Mathf.PI / round, e = (j / (float)high - 0.5f) * Mathf.PI;
                    at[j * (round + 1) + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
                }
            for (int j = 0, k = 0; j < high; j++)
                for (int i = 0; i < round; i++)
                {
                    int a = j * (round + 1) + i, b = a + round + 1;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = b; tris[k++] = a + 1; tris[k++] = b + 1; tris[k++] = b;
                }
            var m = New("EndsEarth");
            m.hideFlags = HideFlags.None;
            m.SetTexture("_Main", Find<Texture2D>("LooseEnds/Earth"));
            Body("Earth", parent, new Mesh { name = "Ends sky", hideFlags = HideFlags.DontSave, vertices = at, triangles = tris, bounds = Everywhere }, m);
            return m;
        }

        static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 20000f);

        /// <summary>Specks of dust. The shader puts them round every camera, and knows how the air has moved.</summary>
        public static Material Dust(Transform parent, int count)
        {
            var luck = new System.Random(5);
            float Any() => (float)luck.NextDouble();
            var at = new Vector3[count * 4]; var corner = new Vector3[count * 4]; var colour = new Color[count * 4]; var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(Any(), Any(), Any()); var c = new Color(Any(), Any(), Any(), Any());
                for (int k = 0; k < 4; k++) { at[i * 4 + k] = p; colour[i * 4 + k] = c; corner[i * 4 + k] = new Vector3(k == 0 || k == 3 ? -1f : 1f, k < 2 ? -1f : 1f, 0f); }
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2; tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
            }
            var m = New("EndsGlow");
            m.hideFlags = HideFlags.None;
            m.SetFloat("_Kind", 2f);
            Body("Dust", parent, new Mesh { name = "Ends dust", hideFlags = HideFlags.DontSave, vertices = at, normals = corner, colors = colour, triangles = tris, bounds = Everywhere }, m);
            return m;
        }

        /// <summary>A mesh of the game's own making.</summary>
        public static Renderer Body(string name, Transform parent, Mesh mesh, Material m = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            Plain(r, m != null ? m : Get("Kit", 0));
            return r;
        }

        // ---------------------------------------------------------------- the light

        /// <summary>Hands the baked light to the shaders. The air's goes where the players' own bodies look for it.</summary>
        public static void Light()
        {
            BakedLight.Set("_EndsLight", Find<Texture2D>("LooseEnds/Light"));
            BakedLight.Set("_MartAir", Find<Texture2D>("LooseEnds/Air"));
            BakedLight.Set("_EndsAround", Find<Texture2D>("LooseEnds/Around"));
        }

        /// <summary>How bright the lamps and the alarm are. Also lights the players' own bodies like the station.</summary>
        public static void Shine(float lamps, float loud)
        {
            Shader.SetGlobalVector(alarm, new Vector4(lamps, loud));
            if (Shader.GetGlobalVector(stage).x != 1f) Shader.SetGlobalVector(stage, new Vector4(4f, 0f, 0f, 0f)); // 1: the face-off is on, which has a light of its own
        }

        public static void Leave()
        {
            if (Shader.GetGlobalVector(stage).x != 1f) Shader.SetGlobalVector(stage, Vector4.zero);
        }
    }
}
