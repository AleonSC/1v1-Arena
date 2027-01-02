using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Push
{
    /// <summary>
    /// Pushover's colours, materials and models. The models come out of one file that Art/Pushover writes (Resources/Pushover/Models.bytes),
    /// the shaders are in the same folder. Set() tells those what they need to know; a flash somewhere lights up all around it.
    /// </summary>
    public static class PushLook
    {
        public static readonly Color Red = Make.Hex("#ff2f22"), Blue = Make.Hex("#1f8cff"), Gold = Make.Hex("#ffce3a"), Pink = Make.Hex("#d63bff"), Ink = Make.Hex("#1b0a2e");
        public static Color Of(int player) => player == 0 ? Red : Blue;

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Dictionary<string, Mesh> models;
        static readonly int main = Shader.PropertyToID("_Main"), tint = Shader.PropertyToID("_Tint"), kind = Shader.PropertyToID("_Kind"), clock = Shader.PropertyToID("_PushClock"), red = Shader.PropertyToID("_PushRed"), blue = Shader.PropertyToID("_PushBlue"), statue = Shader.PropertyToID("_PushStatue"), hold = Shader.PropertyToID("_PushHold"), aim = Shader.PropertyToID("_PushAim"), flashAt = Shader.PropertyToID("_PushFlashAt"), flash = Shader.PropertyToID("_PushFlash");

        // ---------------------------------------------------------------- materials

        static Material New(string name, string shader)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            var s = Resources.Load<Shader>("Pushover/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/Pushover/" + shader); s = Make.LitBase.shader; }
            return made[name] = new Material(s) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        /// <summary>Something solid. kind: see PushSolid.shader. player: whose it is, or -1.</summary>
        public static Material Solid(int k, string picture = null, int player = -1)
        {
            string name = "Push solid " + k + " " + picture + " " + player;
            bool there = made.TryGetValue(name, out var m) && m != null;
            if (there) return m;
            m = New(name, "PushSolid");
            m.SetFloat(kind, k);
            if (picture != null) m.SetTexture(main, Picture(picture));
            var c = player < 0 ? Color.white : Of(player);
            c.a = player < 0 ? 0f : 1f;
            m.SetColor(tint, c);
            return m;
        }

        public static Material Coin
        {
            get
            {
                var m = New("Push coin", "PushCoin");
                m.enableInstancing = SystemInfo.supportsInstancing;
                m.SetTexture(main, Picture("Coin"));
                return m;
            }
        }

        public static Material Air => New("Push air", "PushAir");
        public static Material Fx => New("Push fx", "PushFx");

        public static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("Pushover/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/Pushover/" + name);
            return t;
        }

        // ---------------------------------------------------------------- models

        public static Mesh Model(string name)
        {
            if (models == null || !models.TryGetValue(name, out var m) || m == null) { Load(); models.TryGetValue(name, out m); }
            if (m == null) Debug.LogError("Missing model: " + name + " in Resources/Pushover/Models");
            return m;
        }

        /// <summary>The file as Art/Pushover/mesh.py writes it.</summary>
        static void Load()
        {
            models = new Dictionary<string, Mesh>();
            var file = Resources.Load<TextAsset>("Pushover/Models");
            if (file == null) { Debug.LogError("Missing models: Resources/Pushover/Models"); return; }
            using (var plain = new MemoryStream())
            {
                using (var packed = new DeflateStream(new MemoryStream(file.bytes), CompressionMode.Decompress)) packed.CopyTo(plain);
                plain.Position = 0;
                var r = new BinaryReader(plain);
                for (int left = r.ReadInt32(); left > 0; left--) { var m = One(r); models[m.name] = m; }
            }
            Resources.UnloadAsset(file);
        }

        static Mesh One(BinaryReader r)
        {
            string name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
            int n = r.ReadInt32(), count = r.ReadInt32();
            Vector3 lo = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), size = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var at = new Vector3[n]; var way = new Vector3[n]; var paint = new Color32[n]; var look = new Vector4[n]; var uv = new Vector2[n]; var tris = new int[count];
            for (int i = 0; i < n; i++) at[i] = lo + Vector3.Scale(size, new Vector3(r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16()) / 65535f);
            for (int i = 0; i < n; i++) way[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
            for (int i = 0; i < n; i++) paint[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
            for (int i = 0; i < n; i++) look[i] = new Vector4(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()) / 255f;
            for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < count; i++) tris[i] = r.ReadInt32();
            var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = at; m.normals = way; m.colors32 = paint; m.uv = uv; m.SetUVs(1, look);
            m.triangles = tris;
            m.UploadMeshData(true);
            return m;
        }

        // ---------------------------------------------------------------- what all shaders share

        const int Flashes = 6;
        static readonly Vector4[] at = new Vector4[Flashes], colors = new Vector4[Flashes], shown = new Vector4[Flashes];
        static readonly float[] since = new float[Flashes], lasts = new float[Flashes];
        static int next;

        public static void Reset() { for (int k = 0; k < Flashes; k++) { lasts[k] = 0f; shown[k] = Vector4.zero; at[k] = Vector4.zero; } next = 0; }

        /// <summary>Light, for a moment.</summary>
        public static void Flash(Vector3 where, Color c, float bright, float reach, float seconds)
        {
            at[next] = new Vector4(where.x, where.y, where.z, reach);
            var l = c.linear;
            colors[next] = new Vector4(l.r, l.g, l.b, 0f) * bright;
            since[next] = 0f; lasts[next] = seconds;
            next = (next + 1) % Flashes;
        }

        static Vector4 Linear(Color c) { c = c.linear; return new Vector4(c.r, c.g, c.b, 1f); }

        /// <summary>statueAt.w: how close it is to an edge. magnets, aims: the red player's in x, the blue one's in y; aims.zw: how much of that is shown.</summary>
        public static void Set(float time, float beat, float rush, Vector4 statueAt, Vector2 magnets, Vector4 aims, float dt)
        {
            for (int k = 0; k < Flashes; k++)
            {
                since[k] += dt;
                float left = lasts[k] > 0f ? Mathf.Clamp01(1f - since[k] / lasts[k]) : 0f;
                shown[k] = colors[k] * (left * left);
            }
            Shader.SetGlobalVector(clock, new Vector4(time, beat, rush, 1f));
            Shader.SetGlobalVector(red, Linear(Red));
            Shader.SetGlobalVector(blue, Linear(Blue));
            Shader.SetGlobalVector(statue, statueAt);
            Shader.SetGlobalVector(hold, magnets);
            Shader.SetGlobalVector(aim, aims);
            Shader.SetGlobalVectorArray(flashAt, at);
            Shader.SetGlobalVectorArray(flash, shown);
        }

        public static void SetPictures()
        {
            BakedLight.Set("_PushAround", Resources.Load<Texture2D>("AirHockey/Around"));
            BakedLight.Set("_PushSides", Picture("Panels"));
        }
    }
}
