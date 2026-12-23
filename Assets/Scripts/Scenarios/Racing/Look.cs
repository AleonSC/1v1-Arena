using System.Collections.Generic;
using Racing.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>All materials, plus helpers that turn generated data into Unity objects.</summary>
    public sealed class Look
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), EmissionMap = Shader.PropertyToID("_EmissionMap");
        static readonly int Metallic = Shader.PropertyToID("_Metallic"), Smoothness = Shader.PropertyToID("_Glossiness");

        public static readonly Color[] Paints =
        {
            new Color(0.90f, 0.04f, 0.07f), new Color(0.04f, 0.30f, 0.90f), new Color(0.95f, 0.55f, 0.02f),
            new Color(0.06f, 0.70f, 0.38f), new Color(0.85f, 0.85f, 0.90f), new Color(0.45f, 0.08f, 0.80f),
            new Color(0.95f, 0.85f, 0.05f), new Color(0.05f, 0.05f, 0.06f),
        };
        public static readonly Color Cyan = new Color(0.05f, 0.75f, 1f), Pink = new Color(1f, 0.08f, 0.55f);

        readonly Material[] shared = new Material[(int)Surface.Count];
        readonly Shader lit, glow;
        public readonly Texture2D Dot;

        public Look()
        {
            lit = Shader.Find("Standard");
            glow = Resources.Load<Shader>("ApexGlow");
            Dot = Tex(Pixels.Dot(64), 64);

            var chevron = Tex(Pixels.Chevron(128), 128);
            var arrow = Tex(Pixels.Arrow(128), 128);
            var checker = Tex(Pixels.Checker(64), 64);
            Color black = Color.black;

            Set(Surface.Road, Lit(Color.white, 0f, 0.45f, black, Tex(Pixels.Road(1024, 1024), 1024)));
            Set(Surface.Concrete, Lit(new Color(0.16f, 0.16f, 0.20f), 0.1f, 0.4f, black));
            Set(Surface.NeonLeft, Lit(black, 0, 0, Cyan * 3f));
            Set(Surface.NeonRight, Lit(black, 0, 0, Pink * 3f));
            Set(Surface.Pad, Lit(black, 0, 0, new Color(0.1f, 1f, 0.8f) * 1.4f, null, chevron));
            Set(Surface.Arrow, Lit(black, 0, 0, new Color(1f, 0.4f, 0.05f) * 3f, null, arrow));
            Set(Surface.Checker, Lit(Color.white, 0, 0.5f, Color.white * 0.25f, checker, checker));
            Set(Surface.Lamp, Lit(black, 0, 0, new Color(1f, 0.85f, 0.65f) * 4f));
            Set(Surface.TowerA, Lit(new Color(0.035f, 0.04f, 0.06f), 0.4f, 0.7f, Color.white * 1.6f, null, Tex(Pixels.Windows(256, 1, true), 256)));
            Set(Surface.TowerB, Lit(new Color(0.03f, 0.04f, 0.07f), 0.4f, 0.7f, Color.white * 1.6f, null, Tex(Pixels.Windows(256, 2, false), 256)));
            Set(Surface.Ground, Lit(new Color(0.012f, 0.014f, 0.025f), 0.2f, 0.7f, Color.white * 0.8f, null, Tex(Pixels.Streets(256), 256)));
            Set(Surface.Trim, Lit(new Color(0.03f, 0.03f, 0.035f), 0.3f, 0.6f, black));
            Set(Surface.Glass, Lit(new Color(0.015f, 0.02f, 0.03f), 0.6f, 0.95f, black));
            Set(Surface.Tyre, Lit(new Color(0.02f, 0.02f, 0.02f), 0, 0.25f, black));
            Set(Surface.Rim, Lit(new Color(0.6f, 0.6f, 0.65f), 0.9f, 0.75f, black));
            Set(Surface.HeadLight, Lit(Color.white, 0, 0.5f, new Color(0.9f, 0.95f, 1f) * 5f));
            Set(Surface.TailLight, Lit(new Color(0.2f, 0, 0), 0, 0.5f, new Color(1f, 0.03f, 0.03f) * 5f));
        }

        void Set(Surface s, Material m) => shared[(int)s] = m;

        public Material Lit(Color color, float metallic, float smoothness, Color emission, Texture map = null, Texture emissionMap = null)
        {
            var m = new Material(lit) { color = color, mainTexture = map };
            m.SetFloat(Metallic, metallic);
            m.SetFloat(Smoothness, smoothness);
            if (emission.maxColorComponent <= 0) return m;
            m.EnableKeyword("_EMISSION");
            m.SetColor(Emission, Bright(emission));
            if (emissionMap) m.SetTexture(EmissionMap, emissionMap);
            return m;
        }

        /// <summary>Additive, unlit and tinted by vertex colour. For flames, trails and particles.</summary>
        public Material Glow(Color color, Texture map = null)
        {
            var m = new Material(glow) { color = Bright(color) };
            if (map) m.mainTexture = map;
            return m;
        }

        /// <summary>Glowing colours are picked as amounts of light. Materials take gamma values, whatever the project's colour space.</summary>
        static Color Bright(Color light) => light.gamma;

        public static Texture2D Tex(Color32[] pixels, int width)
        {
            var t = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };
            t.SetPixels32(pixels);
            t.Apply(true, true);
            return t;
        }

        /// <summary>Creates a rendered object. Pass overrides to replace individual surfaces, such as car paint.</summary>
        public GameObject Spawn(string name, MeshData data, Transform parent, bool shadows = true, Dictionary<Surface, Material> overrides = null)
        {
            var mesh = new Mesh { name = name, indexFormat = data.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            mesh.SetUVs(0, data.Uvs);
            var white = new Color32[data.Vertices.Count]; // the glow shader multiplies by vertex colour
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = white;
            var materials = new List<Material>();
            for (int i = 0; i < data.Triangles.Length; i++)
            {
                if (data.Triangles[i] == null) continue;
                Material m = null;
                overrides?.TryGetValue((Surface)i, out m);
                materials.Add(m ? m : shared[i]);
            }
            mesh.subMeshCount = materials.Count;
            for (int i = 0, sub = 0; i < data.Triangles.Length; i++)
                if (data.Triangles[i] != null) mesh.SetTriangles(data.Triangles[i], sub++);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = materials.ToArray();
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
