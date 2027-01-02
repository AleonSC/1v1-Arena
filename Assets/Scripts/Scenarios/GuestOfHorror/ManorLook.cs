using System.Collections.Generic;
using Manor.Sim;
using UnityEngine;

namespace Manor
{
    /// <summary>What everything in the house is drawn with: what Art/GuestOfHorror/pack.js has put into Resources/GuestOfHorror.</summary>
    public static class ManorLook
    {
        /// <summary>The film: as many lines as a television had.</summary>
        public const int Wide = 427, High = 240;
        /// <summary>How many metres the depth in the pictures goes, see pack.js.</summary>
        public const float Far = 40f;

        public static readonly string[] Kinds = { "guest", "butler", "hound", "cook", "snare", "gift", "chain", "blob", "door", "star", "floor" };
        public enum Kind { Guest, Butler, Hound, Cook, Snare, Gift, Chain, Blob, Door, Star, Floor }

        /// <summary>One piece of somebody, and what it hangs on.</summary>
        public sealed class Joint { public string Name; public int On; public Vector3 At; public Quaternion Turn; public Mesh Mesh; public bool Empty; }

        /// <summary>A lamp of a room, for whoever moves: the room itself has its light in its pictures.</summary>
        public readonly struct Lamp
        {
            public readonly Vector3 At, Glow;
            public readonly bool Fire;
            public Lamp(float x, float y, float z, int color, float strong, bool fire) { At = new Vector3(x, y + 0.12f, -z); var c = Real(color) * (strong * 0.26f); Glow = new Vector3(c.x, c.y, c.z); Fire = fire; }
        }

        /// <summary>By room, three each.</summary>
        public static readonly Lamp[][] Lamps =
        {
            new[] { new Lamp(14f, 3.7f, 16.4f, 0xffb668, 34f, true), new Lamp(8.3f, 2.3f, 13.3f, 0xff9a48, 7f, true), new Lamp(19.7f, 2.3f, 13.3f, 0xff9a48, 7f, true) },
            new[] { new Lamp(4.5f, 2.35f, 15.4f, 0xffc27a, 17f, false), new Lamp(0.9f, 1.15f, 13f, 0xff5a20, 6f, true), new Lamp(5.9f, 2.6f, 10.4f, 0x8fb0c8, 3f, false) },
            new[] { new Lamp(24.1f, 1.35f, 15.3f, 0x9be08a, 9f, false), new Lamp(20.3f, 2f, 12.6f, 0xff9a48, 9f, true), new Lamp(26f, 2.9f, 18.6f, 0xffa050, 7f, false) },
            new[] { new Lamp(2.2f, 2f, 9.75f, 0xff9a48, 4.6f, true), new Lamp(7f, 1.35f, 7.35f, 0xffb060, 8f, true), new Lamp(12.4f, 2f, 9.75f, 0xff9a48, 4.6f, true) },
            new[] { new Lamp(15.4f, 2f, 9.75f, 0xff9a48, 4.6f, true), new Lamp(19.5f, 1.35f, 7.35f, 0xffb060, 8f, true), new Lamp(26f, 2f, 9.75f, 0xff9a48, 4.6f, true) },
            new[] { new Lamp(4.2f, 2.5f, 3.4f, 0xffd890, 17f, false), new Lamp(7.7f, 2f, 1.3f, 0xff9a48, 5f, true), new Lamp(0.6f, 2.4f, 0.6f, 0x5f90b0, 8f, false) },
            new[] { new Lamp(8.7f, 1.75f, 5.9f, 0xffc070, 13f, true), new Lamp(12.2f, 1.5f, 2.9f, 0xffa858, 5f, false), new Lamp(10.6f, 2.5f, 3f, 0xffb878, 2f, false) },
            new[] { new Lamp(18.6f, 1.3f, 0.5f, 0xffa858, 8f, true), new Lamp(13.25f, 2f, 3.1f, 0xff9a48, 7f, true), new Lamp(17f, 2.9f, 4.6f, 0x8a7aa8, 2f, false) },
            new[] { new Lamp(27.5f, 1.75f, 4.5f, 0xffb878, 4.5f, true), new Lamp(20.25f, 2f, 1.9f, 0xff9a48, 6f, true), new Lamp(23.5f, 2.8f, 4f, 0x7890b8, 2f, false) },
        };
        /// <summary>By room: where the moon falls in, or nothing.</summary>
        public static readonly Vector3?[] Moons = { new Vector3(14f, 2.2f, -17.25f), new Vector3(3.8f, 2.2f, -16.5f), null, null, null, new Vector3(2f, 2.2f, -3.5f), null, new Vector3(17.27f, 2.2f, -1.875f), new Vector3(23.07f, 2.2f, -1.875f) };

        static readonly Joint[][] models = new Joint[Kinds.Length][];
        static readonly Texture2D[][] rooms = new Texture2D[House.Rooms][];
        static readonly Dictionary<int, Texture2D> masks = new Dictionary<int, Texture2D>();
        static Texture2D skins, cards;

        /// <summary>A colour as an amount of light.</summary>
        public static Vector4 Real(int c) { float L(int v) { float f = v / 255f; return f <= 0.04045f ? f / 12.92f : Mathf.Pow((f + 0.055f) / 1.055f, 2.4f); } return new Vector4(L(c >> 16 & 255), L(c >> 8 & 255), L(c & 255), 0f); }

        /// <summary>From the plan of the house into the world. How many degrees it is turned there.</summary>
        public static Vector3 Place(Vector2 p, float y = 0f) => new Vector3(p.x, y, -p.y);
        public static Quaternion Turn(float a) => Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.up);
        /// <summary>A turn of the mock-up's: round x, y and z, in a world that is a mirror of this one.</summary>
        public static Quaternion Turn(float x, float y, float z) => Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("GuestOfHorror/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/GuestOfHorror/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        static Texture2D Sheet(string name)
        {
            var t = Resources.Load<Texture2D>("GuestOfHorror/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/GuestOfHorror/" + name);
            return t;
        }

        /// <summary>What a camera of a room sees.</summary>
        public static Texture2D Backdrop(Room r, int cam)
        {
            var all = rooms[(int)r] = rooms[(int)r] ?? new Texture2D[House.Shots[(int)r].Length];
            return all[cam] = all[cam] != null ? all[cam] : Sheet(r.ToString().ToLowerInvariant() + cam);
        }
        public static Texture2D Skins => skins = skins != null ? skins : Sheet("Cast");
        public static Texture2D Cards => cards = cards != null ? cards : Sheet("Cards");

        /// <summary>The floor that a camera of the guest's sees, hatched.</summary>
        public static Texture2D Hatch(Room r, int cam)
        {
            int key = (int)r * 4 + cam;
            if (masks.TryGetValue(key, out var t) && t != null) return t;
            const int each = 12;
            var q = House.Of(r);
            int w = Mathf.RoundToInt(q.Size.x * each), h = Mathf.RoundToInt(q.Size.y * each);
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    px[(h - 1 - j) * w + i] = new Color32(255, 255, 255, (byte)((i + j) % 6 == 0 && House.Shots[(int)r][cam].Shows(q.At + new Vector2(i + 0.5f, j + 0.5f) / each, 0.4f) ? 255 : 0));
            t = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "Hatch", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(false, true);
            return masks[key] = t;
        }

        public static Joint[] Model(Kind kind)
        {
            if (models[0] == null || models[0].Length > 0 && models[0][0].Mesh == null) Load();
            return models[(int)kind];
        }

        static void Load()
        {
            var data = Resources.Load<TextAsset>("GuestOfHorror/Cast").bytes;
            int at = 0;
            int Int() { int v = System.BitConverter.ToInt32(data, at); at += 4; return v; }
            float Number() { float v = System.BitConverter.ToSingle(data, at); at += 4; return v; }
            Vector3 Point() => new Vector3(Number(), Number(), Number());
            for (int k = 0; k < Kinds.Length; k++)
            {
                var all = models[k] = new Joint[Int()];
                for (int j = 0; j < all.Length; j++)
                {
                    int letters = Int();
                    var o = all[j] = new Joint { Name = System.Text.Encoding.ASCII.GetString(data, at, letters) };
                    at += letters;
                    o.On = Int(); o.At = Point();
                    var turn = Point();
                    o.Turn = Turn(turn.x, turn.y, turn.z);
                    int corners = Int(), indices = Int();
                    Vector3[] places = new Vector3[corners], normals = new Vector3[corners];
                    var uv = new List<Vector2>(corners);
                    for (int i = 0; i < corners; i++) places[i] = Point();
                    for (int i = 0; i < corners; i++) normals[i] = Point();
                    for (int i = 0; i < corners; i++) uv.Add(new Vector2(Number(), Number()));
                    if (k == (int)Kind.Floor) for (int i = 0; i < corners; i++) uv[i] = new Vector2(places[i].x + 0.5f, places[i].z + 0.5f); // it has a texture to itself: see Hatch
                    var triangles = new int[indices];
                    for (int i = 0; i < indices; i++) { triangles[i] = System.BitConverter.ToUInt16(data, at); at += 2; }
                    o.Mesh = new Mesh { name = "Manor " + Kinds[k] + " " + o.Name, hideFlags = HideFlags.DontSave };
                    if (o.Empty = corners == 0) continue;
                    o.Mesh.SetVertices(new List<Vector3>(places)); o.Mesh.SetNormals(new List<Vector3>(normals)); o.Mesh.SetUVs(0, uv); o.Mesh.SetTriangles(triangles, 0);
                    o.Mesh.RecalculateBounds();
                }
            }
        }
    }
}
