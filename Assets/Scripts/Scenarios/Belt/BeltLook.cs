using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Belt.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Belt
{
    /// <summary>
    /// Mixed Signals' colours, materials and models, and how a Piece gets on the screen. The models come out of one file that Art/Belt
    /// writes (Resources/Belt/Models.bytes), the shader is in the same folder.
    /// </summary>
    public static class BeltLook
    {
        public static readonly Color Cream = Make.Hex("#fff4dc"), Ink = Make.Hex("#2a211c"), Good = Make.Hex("#7ddc7a"), Bad = Make.Hex("#ff6a55"), Gold = Make.Hex("#f2c42e");
        /// <summary>The colour of each word's plate, as in Art/Belt/words.py.</summary>
        static readonly Color[] plates = { Make.Hex("#d9532c"), Make.Hex("#e2647c"), Make.Hex("#3a77b5"), Make.Hex("#5c6470"), Make.Hex("#2c9a96"), Make.Hex("#5a9440"), Make.Hex("#8a4a9c"), Make.Hex("#b8323c"), Make.Hex("#30343f"), Make.Hex("#7d5a3c"), Make.Hex("#f2c42e"), Make.Hex("#2a5fa8") };
        public static Color Plate(int word) => plates[word];

        static Material solid;
        static Dictionary<string, Mesh> models;
        static readonly int main = Shader.PropertyToID("_Main"), tint = Shader.PropertyToID("_Tint"), kind = Shader.PropertyToID("_Kind"), run = Shader.PropertyToID("_Run"), glow = Shader.PropertyToID("_Glow"), clock = Shader.PropertyToID("_BeltClock"), spot = Shader.PropertyToID("_BeltSpot");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        static Material Solid
        {
            get
            {
                if (solid != null) return solid;
                var s = Resources.Load<Shader>("Belt/BeltSolid");
                if (s == null) { Debug.LogError("Missing shader: Resources/Belt/BeltSolid"); s = Make.LitBase.shader; }
                solid = new Material(s) { name = "Belt solid", hideFlags = HideFlags.DontUnloadUnusedAsset };
                var words = Resources.Load<Texture2D>("Belt/Words");
                if (words == null) Debug.LogError("Missing picture: Resources/Belt/Words");
                solid.SetTexture(main, words);
                return solid;
            }
        }

        /// <summary>For this picture only: it has to be asked for again for the next.</summary>
        public static void Draw(Piece p)
        {
            var mesh = Model(p.Model);
            if (mesh == null) return;
            var c = p.Of < 0 ? Color.white : Make.PlayerColors[p.Of];
            c.a = p.Of < 0 ? 0f : 1f;
            block.SetColor(tint, c);
            block.SetFloat(kind, p.Kind); block.SetFloat(run, p.Run); block.SetFloat(glow, p.Glow);
            bool flat = p.Model == "hall" || p.Model == "belt" || p.Model == "sides" || p.Kind == 2; // nothing to throw a shadow onto
            Graphics.DrawMesh(mesh, Matrix4x4.TRS(p.At, p.Turn, p.Size), Solid, 0, null, 0, block, flat ? ShadowCastingMode.Off : ShadowCastingMode.On, true, null, LightProbeUsage.Off, null);
        }

        /// <summary>day: how much of the daylight is left. lamp: where the lamp points then (x and z), how wide and how bright.</summary>
        public static void Set(float time, float day, Vector4 lamp)
        {
            Shader.SetGlobalVector(clock, new Vector4(time, day, 0f, 0f));
            Shader.SetGlobalVector(spot, lamp);
        }

        // ---------------------------------------------------------------- models

        public static float High(string model) { var m = Model(model); return m != null ? m.bounds.max.y : 0.25f; }

        public static Mesh Model(string name)
        {
            if (models == null || !models.TryGetValue(name, out var m) || m == null) { Load(); models.TryGetValue(name, out m); }
            if (m == null) Debug.LogError("Missing model: " + name + " in Resources/Belt/Models");
            return m;
        }

        /// <summary>The file as Art/Push/mesh.py writes it, which Art/Belt uses too.</summary>
        static void Load()
        {
            models = new Dictionary<string, Mesh>();
            var file = Resources.Load<TextAsset>("Belt/Models");
            if (file == null) { Debug.LogError("Missing models: Resources/Belt/Models"); return; }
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
    }
}
