using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>Brings in the models made in Blender (see Art/FloorWar), and gives them their materials. Every mesh is named Part_Material.</summary>
    public static class ToyLook
    {
        /// <summary>One mesh of a model, and how the file has it lie.</summary>
        struct Piece { public string Part, Made; public Mesh Mesh; public Vector3 At, Size; public Quaternion Turn; }

        /// <summary>Texture, smoothness, metalness, and whether it's a picture. The living room's and Heist's.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float picture)> Table = new Dictionary<string, (string, float, float, float)>
        {
            ["Toy"] = ("Heist/Smooth", 0.62f, 0f, 0f), ["Paint"] = ("Heist/Smooth", 0.45f, 0f, 0f), ["Plastic"] = ("Heist/Smooth", 0.55f, 0f, 0f), ["Gloss"] = ("Heist/Smooth", 0.9f, 0f, 0f), ["Rubber"] = ("Heist/Smooth", 0.3f, 0f, 0f),
            ["Steel"] = ("Heist/Metal", 0.6f, 0.85f, 0f), ["Mirror"] = ("Heist/Smooth", 1f, 1f, 0f), ["Wood"] = ("Heist/Wood", 0.5f, 0f, 0f), ["Cloth"] = ("Heist/Fabric", 0.06f, 0f, 0f), ["Skin"] = ("Heist/Plaster", 0.4f, 0f, 0f),
            ["Panel"] = ("Heist/Wood", 0.42f, 0f, 0f), ["Stone"] = ("Heist/Stone", 0.3f, 0f, 0f), ["Plaid"] = ("Den/Plaid", 0.06f, 0f, 0f), ["Leather"] = ("Heist/Leather", 0.45f, 0f, 0f), ["Grass"] = ("Heist/Smooth", 0.1f, 0f, 0f),
            ["Sand"] = ("FloorWar/Sand", 0.05f, 0f, 0f), ["PlayMat"] = ("FloorWar/PlayMat", 0.05f, 0f, 1f), ["Goods"] = ("ExpressLane/Goods", 0.5f, 0f, 1f), ["Hair"] = ("Den/Hair", 0.35f, 0f, 0f), ["Decal"] = ("Den/Decals", 0.45f, 0f, 1f), ["Paper"] = ("Den/Posters", 0.3f, 0f, 1f), ["Glow"] = ("Heist/Smooth", 0.5f, 0f, 0f),
        };

        static readonly Dictionary<string, List<Piece>> stock = new Dictionary<string, List<Piece>>();
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Shader solid, mark;
        static readonly int main = Shader.PropertyToID("_Main"), look = Shader.PropertyToID("_Look"), glow = Shader.PropertyToID("_Glow");

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("FloorWar/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/FloorWar/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>Has everything ready that this map shows.</summary>
        public static void Prepare(Map map)
        {
            if (solid == null) { solid = Load("Toy"); mark = Load("ToyMark"); }
            stock.Clear(); // the meshes may have been unloaded since the last round
            foreach (string file in map.Index == 0 ? new[] { "Men", "Things", "House" } : new[] { "Men", "Things", "House", "Props", map.Index == 1 ? "Bedroom" : "Sandbox" })
            {
                var source = Resources.Load<GameObject>("FloorWar/" + file);
                if (source == null) { Debug.LogError("Missing model: Resources/FloorWar/" + file); continue; }
                foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    int cut = f.name.LastIndexOf('_');
                    if (cut < 0) continue;
                    string part = f.name.Substring(0, cut);
                    if (!stock.TryGetValue(part, out var list)) stock[part] = list = new List<Piece>();
                    list.Add(new Piece { Part = part, Made = f.name.Substring(cut + 1), Mesh = f.sharedMesh, At = f.transform.position, Turn = f.transform.rotation, Size = f.transform.lossyScale });
                }
            }
        }

        /// <summary>still: it's part of a room, so its light is baked.</summary>
        static Material Get(string name, bool still)
        {
            string key = still ? name + " still" : name;
            if (made.TryGetValue(key, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = ("Heist/Smooth", 0.5f, 0f, 0f);
            m = new Material(solid) { name = "Toy " + key, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var t = Resources.Load<Texture2D>(row.texture);
            if (t != null) m.SetTexture(main, t);
            m.SetVector(look, new Vector4(row.smooth, row.metal, row.picture, name == "Glow" ? 1f : name == "Toy" ? 2f : name == "Grass" ? 4f : still ? 3f : 0f));
            m.SetColor(glow, new Color(0f, 0f, 0f, 2f));
            return made[key] = m;
        }

        /// <summary>The material for marks. light: it brightens what's under it, rather than covering it.</summary>
        public static Material Mark(bool light, int queue)
        {
            var m = new Material(mark) { name = light ? "Toy light" : "Toy marks", renderQueue = queue };
            m.SetFloat("_From", (float)(light ? UnityEngine.Rendering.BlendMode.DstColor : UnityEngine.Rendering.BlendMode.One));
            m.SetFloat("_To", (float)(light ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return m;
        }

        /// <summary>A new copy of a model, facing +z. parts: which others belong to it, by what follows its name.</summary>
        public static ToyModel Add(string name, Transform parent, params string[] parts)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var model = new ToyModel(root);
            Fill(model, name, "");
            foreach (string p in parts) Fill(model, name + p, p);
            return model;
        }

        static void Fill(ToyModel model, string name, string part)
        {
            if (!stock.TryGetValue(name, out var list)) { Debug.LogError("Missing part: " + name); return; }
            foreach (var piece in list)
            {
                var go = new GameObject(name + " " + piece.Made);
                go.transform.SetParent(model.Root, false);
                go.AddComponent<MeshFilter>();
                var r = go.AddComponent<MeshRenderer>();
                Swap(r, piece);
                model.Add(part, r);
            }
        }

        static void Swap(MeshRenderer r, Piece piece)
        {
            r.GetComponent<MeshFilter>().sharedMesh = piece.Mesh;
            r.transform.localPosition = piece.At; r.transform.localRotation = piece.Turn; r.transform.localScale = piece.Size;
            r.sharedMaterial = Get(piece.Made, piece.Part == "Bedroom" || piece.Part == "BedroomWalls" || piece.Part == "Sandbox");
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Gives a soldier another shape: each pose is a model of one mesh.</summary>
        public static void Pose(MeshRenderer r, string name) { if (stock.TryGetValue(name, out var list)) Swap(r, list[0]); }
    }

    /// <summary>A model in the scene, and its parts by name.</summary>
    public sealed class ToyModel
    {
        public readonly Transform Root;
        readonly List<(string part, MeshRenderer r)> all = new List<(string, MeshRenderer)>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int tint = Shader.PropertyToID("_Tint"), glow = Shader.PropertyToID("_Glow"), foot = Shader.PropertyToID("_Foot"), melt = Shader.PropertyToID("_Melt"), show = Shader.PropertyToID("_Show");

        public ToyModel(Transform root) => Root = root;
        public void Add(string part, MeshRenderer r) => all.Add((part, r));
        public MeshRenderer First => all.Count > 0 ? all[0].r : null;

        public bool Shown { get => Root.gameObject.activeSelf; set { if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value); } }

        /// <summary>Hangs parts on a joint: a new node at `at`, in the model's own space, that they turn with.</summary>
        public Transform Joint(Vector3 at, Transform under, params string[] parts)
        {
            var joint = new GameObject(parts[0]).transform;
            joint.SetParent(under != null ? under : Root, false);
            joint.position = Root.TransformPoint(at);
            joint.rotation = Root.rotation;
            foreach (var (part, r) in all) if (System.Array.IndexOf(parts, part) >= 0) r.transform.SetParent(joint, true);
            return joint;
        }

        public void Layer(int layer) { foreach (var (_, r) in all) r.gameObject.layer = layer; }

        /// <summary>The colour of whatever takes the player's, and what shines out of it besides.</summary>
        public void Paint(Color c, Color shine = default)
        {
            foreach (var (_, r) in all)
            {
                r.GetPropertyBlock(block);
                block.SetColor(tint, c);
                block.SetColor(glow, new Color(shine.r, shine.g, shine.b, 2f));
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>How strong a lamp shines.</summary>
        public void Glow(string part, float strength)
        {
            foreach (var (name, r) in all)
            {
                if (name != part) continue;
                r.GetPropertyBlock(block);
                block.SetColor(glow, new Color(0f, 0f, 0f, strength));
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>How much of it can be seen, 0 to 1.</summary>
        public void Veil(float shown)
        {
            foreach (var (_, r) in all)
            {
                r.GetPropertyBlock(block);
                block.SetFloat(show, shown);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>A soldier: his plastic, what shines out of it, how far he has melted and how much of him can be seen.</summary>
        public void Man(Color c, Color shine, float melted, float shown, float tall)
        {
            var r = all[0].r;
            block.Clear();
            block.SetColor(tint, c);
            block.SetColor(glow, new Color(shine.r, shine.g, shine.b, 2f));
            Vector3 at = Root.position;
            block.SetVector(foot, new Vector4(at.x, at.y, at.z, tall));
            block.SetFloat(melt, melted);
            block.SetFloat(show, shown);
            r.SetPropertyBlock(block);
        }
    }

    /// <summary>What kind of mark. ToyMark.shader has the same numbers.</summary>
    public enum Shape { Spot, Ring, Fill, Box, Dashes, Danger, Smoke, Beam, Aim, Streak, Pool, Scorch, Line }

    /// <summary>One mesh, made anew for each frame, for everything flat and see-through that looks alike to everybody.</summary>
    public sealed class ToyMarks
    {
        readonly List<Vector3> points = new List<Vector3>(2048);
        readonly List<Color> colors = new List<Color>(2048);
        readonly List<Vector4> uvs = new List<Vector4>(2048);
        readonly List<int> corners = new List<int>(3072);
        readonly Mesh mesh;
        readonly Material material;
        readonly GameObject go;

        static Map map = Map.Home;
        /// <summary>Over everything flat that lies on the floor.</summary>
        public static float Top { get; private set; } = 0.0166f;
        public static void Lie(Map on) { map = on; Top = on.Index == 0 ? 0.0166f : on.Index == 1 ? 0.0188f : 0.0016f; }

        /// <summary>How high the floor is: there's a rug on some of the living room's, and rather more on the bedroom's.</summary>
        public static float Ground(Vector2 p) => Under(p, 0f);

        /// <summary>How high something that reaches this far has to lie: a mark that's only partly on the rug would vanish under its edge.</summary>
        public static float Under(Vector2 p, float reach)
        {
            if (map.Index == 2) return 0.0012f;
            if (map.Index == 0)
            {
                p = new Vector2(Mathf.MoveTowards(p.x, 0.62f, reach), Mathf.MoveTowards(p.y, 0.35f, reach));
                return p.x > -0.68f && p.x < 1.92f && p.y > -0.55f && p.y < 1.25f ? 0.0155f : 0.0012f;
            }
            // The rails, the platform, the jigsaw and the comics, all of them on the mat. places.py has the same sizes.
            if (Rails.Off(p, out _) < 0.069f + reach) return 0.0184f;
            if (On(p, map.Spots[1], 0.200f, 0.130f, reach)) return 0.0127f;
            if (On(p, map.Spots[0], 0.186f, 0.186f, reach)) return 0.0112f;
            if (On(p, map.Spots[2], 0.215f, 0.170f, reach)) return 0.0098f;
            return On(p, new Vector2(Field.Mid, -0.55f), 1.645f, 1.375f, reach) ? 0.0045f : 0.0012f;
        }
        static bool On(Vector2 p, Vector2 middle, float wide, float deep, float reach) => Mathf.Abs(p.x - middle.x) < wide + reach && Mathf.Abs(p.y - middle.y) < deep + reach;

        public ToyMarks(Transform parent, string name, bool light, int layer, int queue)
        {
            go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material = ToyLook.Mark(light, queue);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Close() { Object.Destroy(mesh); Object.Destroy(material); }

        void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 low, Vector2 high, Shape s, Color color, float w, bool shines)
        {
            int n = points.Count;
            float kind = (int)s + (shines ? 32 : 0);
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int i = 0; i < 4; i++) colors.Add(color);
            uvs.Add(new Vector4(low.x, low.y, kind, w)); uvs.Add(new Vector4(high.x, low.y, kind, w)); uvs.Add(new Vector4(high.x, high.y, kind, w)); uvs.Add(new Vector4(low.x, high.y, kind, w));
            corners.Add(n); corners.Add(n + 2); corners.Add(n + 1); corners.Add(n); corners.Add(n + 3); corners.Add(n + 2);
        }

        /// <summary>Lying on the floor. half: how far it reaches to the sides and ahead, before it's turned (degrees clockwise). up: over the floor.</summary>
        public void Floor(Shape s, Vector2 at, Vector2 half, float turn, Color c, float w = 0f, bool shines = false, float up = -1f)
        {
            float a = turn * Mathf.Deg2Rad, y = up >= 0f ? up : Under(at, Mathf.Max(half.x, half.y));
            Vector3 x = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * half.x, z = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * half.y, m = new Vector3(at.x, y, at.y);
            Four(m - x - z, m + x - z, m + x + z, m - x + z, new Vector2(-1f, -1f), Vector2.one, s, c, w, shines);
        }

        public void Round(Shape s, Vector2 at, float radius, Color c, float w = 0f, bool shines = false, float up = -1f) => Floor(s, at, new Vector2(radius, radius), 0f, c, w, shines, up);

        /// <summary>Along the floor from a to b: its shape is given in metres that way.</summary>
        public void Along(Shape s, Vector2 a, Vector2 b, float half, Color c, float w = 0f, float from = 0f, bool shines = false, float up = -1f)
        {
            Vector2 way = b - a;
            float far = way.magnitude;
            if (far < 1e-4f) return;
            way /= far;
            if (up < 0f) up = Top - 0.0001f;
            Vector3 side = new Vector3(-way.y, 0f, way.x) * half, p = new Vector3(a.x, up, a.y), q = new Vector3(b.x, up, b.y);
            Four(p - side, q - side, q + side, p + side, new Vector2(from, -1f), new Vector2(from + far, 1f), s, c, w, shines);
        }

        /// <summary>Facing whoever looks: x and y are the screen's own ways, as long as it is wide and high.</summary>
        public void Facing(Shape s, Vector3 at, Vector3 x, Vector3 y, Color c, float w = 0f, bool shines = false) =>
            Four(at - x - y, at + x - y, at + x + y, at - x + y, new Vector2(-1f, -1f), Vector2.one, s, c, w, shines);

        /// <summary>From a to b through the air, turned towards `eye`. wide: at a and at b.</summary>
        public void Through(Shape s, Vector3 a, Vector3 b, float wideA, float wideB, Vector3 eye, Color c, bool shines, float low = 0f)
        {
            Vector3 side = Vector3.Cross(b - a, eye - (a + b) * 0.5f).normalized;
            Four(a - side * wideA, a + side * wideA, b + side * wideB, b - side * wideB, new Vector2(-1f, low), Vector2.one, s, c, 0f, shines);
        }

        /// <summary>Shows what was added since the last time.</summary>
        public void Show()
        {
            mesh.Clear();
            if (points.Count > 0)
            {
                mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetUVs(0, uvs); mesh.SetTriangles(corners, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20f);
            }
            points.Clear(); colors.Clear(); uvs.Clear(); corners.Clear();
        }
    }
}
