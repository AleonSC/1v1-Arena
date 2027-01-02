using UnityEngine;
using UnityEngine.Rendering;

namespace Splash
{
    /// <summary>
    /// The page on the screen: a mesh for the fighters and everything that changes, a few still ones behind it, and a camera of its own.
    /// It stands apart from the scenario's transform, so the Mirror leaves it alone: each machine has its own.
    /// </summary>
    public sealed class Board
    {
        const float Far = 94f; // the still layers begin there. The page's own mesh goes from 60 to 10 (see Sheet)
        const float H = Page.H;

        public readonly Page Page = new Page();
        public readonly GameObject Root = new GameObject("Splash Page");

        readonly Camera cam;
        readonly Transform paper; // y down and 720 high, with its corner at the top left, as everything on it is drawn
        readonly Material parts, inside;
        readonly Mesh page, sky = New("Sky");
        readonly GameObject still;
        readonly Place.Layer[] layers;
        readonly Transform[] moving;
        readonly Mesh[] meshes;
        float skyWide;

        public Board()
        {
            if (!Glyph.Loaded) Glyph.Load(Resources.Load<TextAsset>("SplashPage/Letters").bytes);
            var shader = Resources.Load<Shader>("SplashPage/Splash");
            // First all the parts, then whatever must stay inside one: that is only let through where its part is what shows
            parts = new Material(shader) { renderQueue = 2000 };
            parts.SetFloat("_Test", (float)CompareFunction.LessEqual);
            inside = new Material(shader) { renderQueue = 2010 };
            inside.SetFloat("_Test", (float)CompareFunction.Equal);

            // No PostFx: ink is black and paper is white.
            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.transform.SetParent(Root.transform, false);
            cam.orthographic = true;
            cam.nearClipPlane = 1f; cam.farClipPlane = 110f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = (Color)Look.K;
            cam.allowHDR = false;

            paper = new GameObject("Paper").transform;
            paper.SetParent(Root.transform, false);
            paper.localScale = new Vector3(1f, -1f, 1f);
            page = New("Page");
            page.MarkDynamic();
            Put("Page", page, paper);

            still = new GameObject("Behind");
            still.transform.SetParent(paper, false);
            Put("Sky", sky, still.transform);
            layers = Place.Draw(Far);
            moving = new Transform[layers.Length];
            meshes = new Mesh[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                moving[i] = new GameObject("Layer").transform;
                moving[i].SetParent(still.transform, false);
                meshes[i] = New("Layer");
                Fill(meshes[i], layers[i].Sheet);
                // One after the other: at most three are on the page at a time
                for (int k = -1; k <= 1; k++) Put("Piece", meshes[i], moving[i]).localPosition = new Vector3(k * Place.Tile, layers[i].Y, 0f);
            }
        }

        static Mesh New(string name) => new Mesh { name = "Splash " + name, indexFormat = IndexFormat.UInt32 };

        Transform Put(string name, Mesh mesh, Transform on)
        {
            var o = new GameObject(name);
            o.transform.SetParent(on, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { parts, inside };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return o.transform;
        }

        static void Fill(Mesh m, Sheet s)
        {
            m.Clear();
            m.SetVertices(s.Verts, 0, s.Count);
            m.SetColors(s.Cols, 0, s.Count);
            m.SetUVs(0, s.Dots, 0, s.Count);
            m.subMeshCount = 2;
            m.SetIndices(s.Solid, 0, s.SolidCount, MeshTopology.Triangles, 0, false);
            m.SetIndices(s.Inside, 0, s.InsideCount, MeshTopology.Triangles, 1, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
        }

        public void Draw(Sim.Game g, float blend, float dt)
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            Page.Draw(g, blend, dt, aspect);
            float w = Page.W;
            // A window that is taller than 4 to 3 has a bar above and below
            cam.orthographicSize = Mathf.Max(H, w / aspect) / 2f;
            paper.localPosition = new Vector3(-w / 2f, H / 2f, 0f);
            Fill(page, Page.Sheet);

            if (still.activeSelf == Page.Flashing) still.SetActive(!Page.Flashing);
            if (Page.Flashing) return;
            if (Mathf.Abs(skyWide - w) > 0.5f) Fill(sky, Place.Sky(Far + 6f, skyWide = w));
            for (int i = 0; i < layers.Length; i++)
            {
                float k = layers[i].Moves;
                Page.View(k, out var at, out float size, out float turn);
                // The piece that begins just left of the middle, and its neighbours
                float by = Mathf.Floor(Page.Cam.x * k / Place.Tile) * Place.Tile * size, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
                moving[i].localPosition = new Vector3(at.x + by * c, at.y + by * s, 0f);
                moving[i].localRotation = Quaternion.Euler(0f, 0f, turn);
                moving[i].localScale = new Vector3(size, size, 1f);
            }
        }

        public void Dispose()
        {
            Root.SetActive(false); // gone this frame, even if destroying it takes until the next
            Object.Destroy(Root);
            Object.Destroy(parts); Object.Destroy(inside);
            Object.Destroy(page); Object.Destroy(sky);
            foreach (var m in meshes) Object.Destroy(m);
        }
    }
}
