using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dibs
{
    /// <summary>The models of Shotgun, from Resources/Shotgun/Dibs.bytes, and pictures of what is in the bag. Art/Shotgun/pack.py builds both and says what is in them.</summary>
    public static class DibsLook
    {
        /// <summary>Somebody's bones, before they move: which one each hangs on, and where it turns.</summary>
        public sealed class Rig { public int[] Parent; public Vector3[] At; }

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Rig> rigs = new Dictionary<string, Rig>();
        static readonly Dictionary<Mesh, string> pictures = new Dictionary<Mesh, string>();
        static readonly Dictionary<string, Texture2D> paintings = new Dictionary<string, Texture2D>();
        static readonly Material[] airs = new Material[6];
        static readonly Texture2D[] icons = new Texture2D[Sim.Goods.Kinds];
        static Material world, mirror, ground;
        static Mesh rain;

        public static Mesh Shape(string name)
        {
            Load();
            if (meshes.TryGetValue(name, out var m) && m != null) return m;
            Debug.LogError("Shotgun has no model called " + name);
            return meshes[name] = new Mesh();
        }
        /// <summary>What is painted on it (under Resources), or null.</summary>
        public static string Picture(Mesh of) => pictures.TryGetValue(of, out string p) ? p : null;
        public static Texture2D Painting(string path)
        {
            if (paintings.TryGetValue(path, out var t) && t != null) return t;
            if ((t = Resources.Load<Texture2D>(path)) == null) Debug.LogError("Missing picture: Resources/" + path);
            return paintings[path] = t;
        }
        public static Rig Bones(string name) { Load(); return rigs[name]; }

        /// <summary>What everything solid is made of.</summary>
        public static Material World => world != null ? world : world = new Material(Get("DibsWorld")) { name = "Dibs world", hideFlags = HideFlags.DontUnloadUnusedAsset };

        /// <summary>The same upside down, for the puddles, and the asphalt that is drawn over that.</summary>
        public static Material Mirror => mirror != null ? mirror : mirror = new Material(Get("DibsMirror")) { name = "Dibs mirror", hideFlags = HideFlags.DontUnloadUnusedAsset };
        public static Material Ground => ground != null ? ground : ground = new Material(Get("DibsGround")) { name = "Dibs ground", hideFlags = HideFlags.DontUnloadUnusedAsset };

        /// <summary>What one can see through. kind: 0 light, 1 a beam, 2 rain, 3 glass, 4 smoke.</summary>
        public static Material Air(int kind)
        {
            if (airs[kind] != null) return airs[kind];
            var m = airs[kind] = new Material(Get("DibsAir")) { name = "Dibs air " + kind, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetFloat("_Kind", kind); m.SetVector("_Own", Vector4.one);
            m.renderQueue = kind == 3 ? 3000 : kind == 4 ? 3010 : kind == 2 ? 3030 : 3020;
            return m;
        }

        static Shader Get(string name)
        {
            var shader = Resources.Load<Shader>("Shotgun/" + name);
            if (shader == null) Debug.LogError("Missing shader: Resources/Shotgun/" + name);
            return shader;
        }

        /// <summary>What it looks like in the bag.</summary>
        public static Texture2D Icon(int good)
        {
            if (icons[good] != null) return icons[good];
            var all = Resources.Load<TextAsset>("Shotgun/Icons").bytes;
            const int n = 128;
            for (int k = 0; k < icons.Length; k++)
            {
                var px = new Color32[n * n];
                for (int i = 0, at = k * n * n * 4; i < px.Length; i++, at += 4) px[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                icons[k] = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Dibs icon " + k, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
                icons[k].SetPixels32(px);
                icons[k].Apply(true);
            }
            return icons[good];
        }

        /// <summary>Drops, each a thin strip that the shader puts where it belongs.</summary>
        public static Mesh Rain
        {
            get
            {
                if (rain != null) return rain;
                const int drops = 2600;
                var dice = new System.Random(3);
                var at = new Vector3[drops * 4]; var up = new Vector3[drops * 4]; var hue = new Color32[drops * 4]; var corner = new Vector4[drops * 4]; var turns = new int[drops * 6];
                for (int i = 0; i < drops; i++)
                {
                    var p = new Vector3((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble()); float luck = (float)dice.NextDouble();
                    for (int k = 0; k < 4; k++) { int v = i * 4 + k; at[v] = p; up[v] = Vector3.up; hue[v] = new Color32(255, 255, 255, 255); corner[v] = new Vector4(k % 2 == 0 ? -1f : 1f, k / 2, luck, 0f); }
                    int[] order = { 0, 2, 1, 1, 2, 3 };
                    for (int k = 0; k < 6; k++) turns[i * 6 + k] = i * 4 + order[k];
                }
                rain = new Mesh { name = "Dibs rain", hideFlags = HideFlags.DontUnloadUnusedAsset };
                rain.SetVertices(at); rain.SetNormals(up); rain.SetColors(hue); rain.SetUVs(0, corner); rain.SetTriangles(turns, 0);
                rain.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
                return rain;
            }
        }

        static void Load()
        {
            if (meshes.Count > 0) return;
            var all = Resources.Load<TextAsset>("Shotgun/Dibs").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(all, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(all, at - 4); }
            string Word() { int letters = all[at]; at += 1 + letters; return System.Text.Encoding.ASCII.GetString(all, at - letters, letters); }
            for (int left = Int(); left > 0; left--)
            {
                string name = Word(), picture = Word();
                int bones = Int();
                if (bones > 0)
                {
                    var rig = rigs[name] = new Rig { Parent = new int[bones], At = new Vector3[bones] };
                    for (int i = 0; i < bones; i++) { rig.Parent[i] = Int(); rig.At[i] = new Vector3(Float(), Float(), Float()); }
                }
                int points = Int(), corners = Int();
                Vector3 low = new Vector3(Float(), Float(), Float()), high = new Vector3(Float(), Float(), Float()), size = (high - low) / 65535f;
                bool painted = picture.Length > 0;
                var from = painted ? new Vector4(Float(), Float(), Float() / 65535f, Float() / 65535f) : Vector4.zero;
                var where = new Vector3[points]; var faces = new Vector3[points]; var color = new Color32[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) where[i] = low + new Vector3(size.x * BitConverter.ToUInt16(all, at), size.y * BitConverter.ToUInt16(all, at + 2), size.z * BitConverter.ToUInt16(all, at + 4));
                for (int i = 0; i < points; i++, at += 4) faces[i] = new Vector3((sbyte)all[at], (sbyte)all[at + 1], (sbyte)all[at + 2]).normalized;
                for (int i = 0; i < points; i++, at += 4) color[i] = new Color32(all[at], all[at + 1], all[at + 2], all[at + 3]);
                var mesh = new Mesh { name = "Dibs " + name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(where); mesh.SetNormals(faces); mesh.SetColors(color);
                if (painted)
                {
                    // Where on the picture, the colour that it lets through (all three in one number), and whether this corner has it on at all
                    var paint = new Vector4[points];
                    for (int i = 0; i < points; i++, at += 4) paint[i] = new Vector4(from.x + from.z * BitConverter.ToUInt16(all, at), from.y + from.w * BitConverter.ToUInt16(all, at + 2));
                    for (int i = 0; i < points; i++, at += 4) { paint[i].z = all[at] * 65536 + all[at + 1] * 256 + all[at + 2]; paint[i].w = all[at + 3] / 255f; }
                    mesh.SetUVs(2, paint);
                    pictures[mesh] = picture;
                }
                if (bones > 0)
                {
                    var which = new Vector4[points]; var much = new Vector4[points];
                    for (int i = 0; i < points; i++, at += 8)
                    {
                        which[i] = new Vector4(all[at], all[at + 1], all[at + 2], all[at + 3]);
                        much[i] = new Vector4(all[at + 4] / 255f, all[at + 5] / 255f, all[at + 6] / 255f, all[at + 7] / 255f);
                    }
                    mesh.SetUVs(0, which); mesh.SetUVs(1, much);
                }
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(all, at);
                else for (int i = 0; i < corners; i++) turns[i] = Int();
                mesh.SetTriangles(turns, 0);
                // Whoever has bones reaches further than they do at rest
                mesh.bounds = bones > 0 ? new Bounds(new Vector3(0f, 1f, 0f), Vector3.one * 4f) : new Bounds((low + high) * 0.5f, high - low);
                mesh.UploadMeshData(true);
                meshes[name] = mesh;
            }
        }
    }

    /// <summary>One model somewhere.</summary>
    public sealed class Prop
    {
        static readonly int own = Shader.PropertyToID("_Own"), glow = Shader.PropertyToID("_Glow"), skin = Shader.PropertyToID("_Skin"), bone = Shader.PropertyToID("_Bone"), hot = Shader.PropertyToID("_Hot"), paint = Shader.PropertyToID("_Paint"), painted = Shader.PropertyToID("_Painted"), main = Shader.PropertyToID("_Main"), bumps = Shader.PropertyToID("_Bumps");
        public readonly Transform At;
        readonly MeshRenderer body;
        readonly MeshFilter shape;
        MeshRenderer below;
        MeshFilter shapeBelow;
        string dressed;
        MaterialPropertyBlock block;
        bool shown = true;

        /// <summary>air: -1 it is solid, otherwise what DibsLook.Air says. wet: puddles show it, too.</summary>
        public Prop(Transform parent, string model, bool shadow = true, int air = -1, bool wet = false) : this(parent, DibsLook.Shape(model), model, shadow, air, wet) { }
        public Prop(Transform parent, Mesh mesh, string name, bool shadow, int air, bool wet = false)
        {
            var go = new GameObject(name);
            At = go.transform;
            At.SetParent(parent, false);
            shape = go.AddComponent<MeshFilter>();
            shape.sharedMesh = mesh;
            body = Draw(go, air < 0 ? DibsLook.World : DibsLook.Air(air), shadow && air < 0);
            if (wet) Below(name, mesh);
            Dress(mesh);
        }
        void Below(string name, Mesh mesh)
        {
            var under = new GameObject(name + " below");
            under.transform.SetParent(At, false);
            shapeBelow = under.AddComponent<MeshFilter>();
            shapeBelow.sharedMesh = mesh;
            below = Draw(under, DibsLook.Mirror, false);
        }
        /// <summary>Puts its picture on. People have a second one that says where their clothes have folds.</summary>
        void Dress(Mesh mesh)
        {
            string picture = DibsLook.Picture(mesh);
            if (picture == dressed) return;
            dressed = picture;
            Block.SetFloat(painted, picture == null ? 0f : picture.StartsWith("Hush/") ? 2f : 1f);
            if (picture != null) block.SetTexture(main, DibsLook.Painting(picture));
            if (picture != null && picture.StartsWith("Hush/")) block.SetTexture(bumps, DibsLook.Painting(picture + "Bumps"));
            Set();
        }
        static MeshRenderer Draw(GameObject go, Material of, bool shadow)
        {
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = of;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        /// <summary>It is asphalt.</summary>
        public Prop Ground() { body.sharedMaterial = DibsLook.Ground; return this; }

        public bool Shown { get => shown; set { if (shown != value) At.gameObject.SetActive(shown = value); } }
        public string Model { set { var m = DibsLook.Shape(value); if (shape.sharedMesh == m) return; shape.sharedMesh = m; if (below != null) shapeBelow.sharedMesh = m; Dress(m); } }
        public int Air { set { var m = value < 0 ? DibsLook.World : DibsLook.Air(value); if (body.sharedMaterial != m) body.sharedMaterial = m; } }
        MaterialPropertyBlock Block => block ?? (block = new MaterialPropertyBlock());
        void Set() { body.SetPropertyBlock(block); if (below != null) below.SetPropertyBlock(block); }
        public void Tint(Color c, float much) { Block.SetVector(own, new Vector4(c.r, c.g, c.b, much)); Set(); }
        public void Glow(float much) { Block.SetFloat(glow, much); Set(); }
        /// <summary>What colour a car is.</summary>
        public Prop Paint(Color c) { Block.SetVector(paint, new Vector4(c.r, c.g, c.b, 1f)); Set(); return this; }
        /// <summary>It burns. 0: it doesn't.</summary>
        public void Hot(float much) { Block.SetFloat(hot, much); Set(); }
        public void Bones(Vector4[] all) { Block.SetFloat(skin, 1f); block.SetVectorArray(bone, all); Set(); }

        public void Put(Vector3 at, Quaternion turn, Vector3 size) { At.localPosition = at; At.localRotation = turn; At.localScale = size; }
        public void Put(Vector3 at, Quaternion turn, float size = 1f) => Put(at, turn, Vector3.one * size);
        /// <summary>yaw: as in the game, 0 is to the right and 90 up the lot.</summary>
        public void Put(Vector2 at, float high, float yaw, float size = 1f) => Put(new Vector3(at.x, high, at.y), Quaternion.Euler(0f, 90f - yaw, 0f), size);
    }
}
