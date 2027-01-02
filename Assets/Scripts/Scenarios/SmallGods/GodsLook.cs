using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gods
{
    /// <summary>What World.png has on it, 4 by 4 from the top left. Art/SmallGods/textures.py paints it.</summary>
    public enum Tile { Grass, Dust, Swamp, Sea, Ice, Crater, Cliff, Field, Hut, House, Tower, Roof, Rocket, Plain, Lit, Smoke }

    /// <summary>Brings in what was made in Blender (see Art/SmallGods) and dresses it in the game's own materials.</summary>
    public static class GodsLook
    {
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Transform> kit = new Dictionary<string, Transform>();
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int look = Shader.PropertyToID("_Look"), cell = Shader.PropertyToID("_Cell"), tint = Shader.PropertyToID("_Tint");
        static readonly int glow = Shader.PropertyToID("_GodsGlow"), stretch = Shader.PropertyToID("_GodsLong");
        static readonly int[] bulbs = { Shader.PropertyToID("_GodsBulb0"), Shader.PropertyToID("_GodsBulb1") };

        static T Find<T>(string path) where T : Object
        {
            var it = Resources.Load<T>("SmallGods/" + path);
            if (it == null) Debug.LogError("Missing: Resources/SmallGods/" + path);
            return it;
        }

        public static Material New(string shader)
        {
            var s = Find<Shader>(shader);
            return new Material(s != null ? s : Make.LitBase.shader) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        public static Material Get(string shader, string texture)
        {
            string key = shader + texture;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = New(shader);
            m.SetTexture("_Main", Find<Texture2D>(texture));
            return materials[key] = m;
        }

        static Renderer Plain(Renderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }

        /// <summary>The hallway. Its meshes are named after their picture: Room_Wall. Room_Lit shines, and is on the same one as Room_Things.</summary>
        public static void Room(Transform parent)
        {
            var source = Find<GameObject>("Room");
            if (source == null) return;
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            foreach (var r in Object.Instantiate(source, parent, false).GetComponentsInChildren<Renderer>(true))
            {
                string made = r.name.Substring(r.name.LastIndexOf('_') + 1);
                Plain(r, Get("GodsRoom", made == "Lit" ? "Things" : made));
                var b = r.bounds; b.Expand(60f); r.bounds = b; // the hallway gets longer than it was made
            }
        }

        /// <summary>One part of Things.fbx, such as "Flat0_Skin", under a holder. Null if there's no such part.</summary>
        public static Renderer Part(string name, Transform holder)
        {
            if (!kit.TryGetValue(name, out var it) || it == null)
            {
                kit.Clear();
                var source = Find<GameObject>("Things");
                if (source != null) foreach (var f in source.GetComponentsInChildren<MeshFilter>(true)) kit[f.name] = f.transform;
                if (!kit.TryGetValue(name, out it)) { Debug.LogError("Missing from Things: " + name); return null; }
            }
            var r = Object.Instantiate(it.gameObject, holder, false).GetComponent<Renderer>();
            r.name = name;
            return Plain(r, Get("Gods", name.Substring(name.LastIndexOf('_') + 1)));
        }

        /// <summary>A mesh of the game's own making.</summary>
        public static Renderer Body(string name, Transform parent, Mesh mesh, string shader, string texture)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Plain(go.AddComponent<MeshRenderer>(), Get(shader, texture));
        }

        /// <summary>shine: light of its own. lit: how much of the room's it gets. far: it stretches along with the hallway. face: which quarter of its picture.</summary>
        public static void Paint(Renderer r, float shine, float lit = 1f, bool far = false, float face = 0f, Color? colour = null)
        {
            if (r == null) return;
            block.Clear();
            block.SetVector(look, new Vector4(shine, lit, 0.4f, far ? 1f : 0f));
            block.SetVector(cell, new Vector4(face, 0f, 0f, 0f));
            block.SetColor(tint, colour ?? Color.white);
            r.SetPropertyBlock(block);
        }

        public static void Show(Renderer r, bool on) { if (r != null && r.enabled != on) r.enabled = on; }

        /// <summary>How bright the bulbs on the walls, the light from outside and the lamp over the table are, and how long the hallway has become.</summary>
        public static void Shine(float bulb, float outside, float lamp, float longer, float bent, float time)
        {
            Shader.SetGlobalVector(glow, new Vector4(bulb, outside, lamp, 0f));
            Shader.SetGlobalVector(stretch, new Vector4(longer, bent, time, 0f));
        }

        /// <summary>The sun a god holds.</summary>
        public static void Sun(int who, Vector3 at, float bright) => Shader.SetGlobalVector(bulbs[who], new Vector4(at.x, at.y, at.z, bright));

        /// <summary>A place on one of World.png's pictures. u and v from 0 to 1.</summary>
        public static Vector2 On(Tile tile, float u, float v)
        {
            const float edge = 0.5f / 128f;
            int i = (int)tile;
            return new Vector2(i % 4 * 0.25f + edge + u * (0.25f - 2f * edge), 1f - (i / 4 + 1) * 0.25f + edge + v * (0.25f - 2f * edge));
        }
    }

    /// <summary>A mesh that is made anew all the time: a few triangles at a time, each with corners of its own.</summary>
    public sealed class Brush
    {
        readonly List<Vector3> at = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color32> colours = new List<Color32>();
        readonly List<Vector2> places = new List<Vector2>(), covers = new List<Vector2>();
        readonly List<int> tris = new List<int>();
        readonly bool clear;
        public readonly Mesh Mesh;

        /// <summary>clear: one can see through it. See GodsGlow.shader.</summary>
        public Brush(string name, bool clear, Bounds bounds)
        {
            this.clear = clear;
            Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
            this.bounds = bounds;
        }
        readonly Bounds bounds;

        public int Count => tris.Count / 3;
        public void Clear() { at.Clear(); normals.Clear(); colours.Clear(); places.Clear(); covers.Clear(); tris.Clear(); }

        /// <summary>Hands it all over to the mesh.</summary>
        public void Done()
        {
            Mesh.Clear();
            Mesh.SetVertices(at);
            Mesh.SetNormals(normals);
            Mesh.SetColors(colours);
            Mesh.SetUVs(0, places);
            if (clear) Mesh.SetUVs(1, covers);
            Mesh.SetTriangles(tris, 0, false);
            Mesh.bounds = bounds;
        }

        void Corner(Vector3 p, Vector3 n, Vector2 uv, Color32 c, float cover)
        {
            tris.Add(at.Count);
            at.Add(p); normals.Add(n); places.Add(uv); colours.Add(c);
            if (clear) covers.Add(new Vector2(cover, 0f));
        }

        /// <summary>Clockwise, as seen from the front.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Color32 ca, Color32 cb, Color32 cc, float cover = 1f)
        {
            Vector3 n = clear ? Vector3.up : Vector3.Cross(b - a, c - a).normalized;
            Corner(a, n, ua, ca, cover); Corner(b, n, ub, cb, cover); Corner(c, n, uc, cc, cover);
        }

        /// <summary>Bottom left, top left, top right, bottom right.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Tile tile, Color32 low, Color32 high, float cover = 1f)
        {
            Vector2 ua = GodsLook.On(tile, 0f, 0f), uc = GodsLook.On(tile, 1f, 1f);
            Tri(a, b, c, ua, GodsLook.On(tile, 0f, 1f), uc, low, high, high, cover);
            Tri(a, c, d, ua, uc, GodsLook.On(tile, 1f, 0f), low, high, low, cover);
        }

        /// <summary>Four walls that may lean in, on a spot with its own up and ahead, and a roof: 0 none, 1 flat, 2 to a point, 3 with a ridge.</summary>
        public void Block(Vector3 foot, Vector3 up, Vector3 ahead, float wide, float deep, float high, float lean, Tile side, Color32 colour, int roof, float peak, Color32 top, float hang = 1.25f)
        {
            Vector3 right = Vector3.Cross(up, ahead);
            Vector3 P(float x, float z, float y, float s) => foot + right * (x * wide * 0.5f * s) + ahead * (z * deep * 0.5f * s) + up * y;
            for (int k = 0; k < 4; k++)
            {
                float x0 = k == 0 || k == 3 ? -1f : 1f, z0 = k < 2 ? -1f : 1f, x1 = k < 2 ? 1f : -1f, z1 = k == 0 || k == 3 ? -1f : 1f;
                // Seen from outside the first corner is on the left
                Quad(P(x0, z0, 0f, 1f), P(x0, z0, high, lean), P(x1, z1, high, lean), P(x1, z1, 0f, 1f), side, colour, colour);
            }
            if (roof == 1) Quad(P(-1f, -1f, high, lean), P(-1f, 1f, high, lean), P(1f, 1f, high, lean), P(1f, -1f, high, lean), Tile.Roof, top, top);
            else if (roof == 2)
                for (int k = 0; k < 4; k++)
                {
                    float x0 = k == 0 || k == 3 ? -1f : 1f, z0 = k < 2 ? -1f : 1f, x1 = k < 2 ? 1f : -1f, z1 = k == 0 || k == 3 ? -1f : 1f;
                    Tri(P(x0, z0, high * 0.92f, lean * hang), P(0f, 0f, high + peak, 1f), P(x1, z1, high * 0.92f, lean * hang), GodsLook.On(Tile.Roof, 0f, 0f), GodsLook.On(Tile.Roof, 0.5f, 1f), GodsLook.On(Tile.Roof, 1f, 0f), top, top, top);
                }
            else if (roof == 3)
            {
                Vector3 r0 = P(0f, -1f, high + peak, hang), r1 = P(0f, 1f, high + peak, hang), e = -up * (high * 0.08f);
                Quad(P(-1f, 1f, high, hang) + e, r1, r0, P(-1f, -1f, high, hang) + e, Tile.Roof, top, top);
                Quad(P(1f, -1f, high, hang) + e, r0, r1, P(1f, 1f, high, hang) + e, Tile.Roof, top, top);
                Vector2 u0 = GodsLook.On(Tile.Plain, 0f, 0f), u1 = GodsLook.On(Tile.Plain, 0.5f, 1f), u2 = GodsLook.On(Tile.Plain, 1f, 0f);
                Tri(P(-1f, -1f, high, 1f), P(0f, -1f, high + peak, 1f), P(1f, -1f, high, 1f), u0, u1, u2, colour, colour, colour);
                Tri(P(1f, 1f, high, 1f), P(0f, 1f, high + peak, 1f), P(-1f, 1f, high, 1f), u0, u1, u2, colour, colour, colour);
            }
        }

        /// <summary>A soft blot: bright in the middle and gone at the rim. right and up are how far it reaches.</summary>
        public void Blot(Vector3 middle, Vector3 right, Vector3 up, Color colour, float cover, int corners = 6, float turned = 0f)
        {
            Color rim = colour; rim.a = 0f;
            Color32 c = colour, r = rim;
            Vector2 mid = GodsLook.On(Tile.Smoke, 0.5f, 0.5f);
            for (int k = 0; k < corners; k++)
            {
                float a = turned + k * 2f * Mathf.PI / corners, b = turned + (k + 1) * 2f * Mathf.PI / corners;
                float ax = Mathf.Sin(a), ay = Mathf.Cos(a), bx = Mathf.Sin(b), by = Mathf.Cos(b);
                Tri(middle, middle + right * ax + up * ay, middle + right * bx + up * by, mid, GodsLook.On(Tile.Smoke, 0.5f + 0.5f * ax, 0.5f + 0.5f * ay), GodsLook.On(Tile.Smoke, 0.5f + 0.5f * bx, 0.5f + 0.5f * by), c, r, r, cover);
            }
        }

        public void Free() { if (Mesh != null) Object.Destroy(Mesh); }
    }
}
