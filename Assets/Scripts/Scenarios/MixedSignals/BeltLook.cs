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
    /// Mixed Signals' colours, materials, models and people, and how a Piece gets on the screen. The models and the people come out of two
    /// files that Art/MixedSignals writes (Resources/MixedSignals/Models.bytes and People.bytes), the shaders are in the same folder.
    /// </summary>
    public static class BeltLook
    {
        public static readonly Color Cream = Make.Hex("#f4f7f8"), Ink = Make.Hex("#1f2428"), Good = Make.Hex("#7ddc7a"), Bad = Make.Hex("#ff6a55"), Gold = Make.Hex("#f2c42e");
        /// <summary>The colour of each word's plate, as in Art/MixedSignals/words.py.</summary>
        static readonly Color[] plates = { Make.Hex("#c8472a"), Make.Hex("#d4567c"), Make.Hex("#2f6fb0"), Make.Hex("#4b5563"), Make.Hex("#1f918c"), Make.Hex("#4c8c36"), Make.Hex("#7a4396"), Make.Hex("#c07a12") };
        public static Color Plate(int word) => plates[word];

        /// <summary>The second of each is for what the floor reflects: drawn before the floor, which then lets a little of it through.</summary>
        static readonly Material[] solid = new Material[2];
        static readonly Material[,,] folk = new Material[2, 2, 2];
        static Material floor;
        static Dictionary<string, Mesh> models;
        static readonly int main = Shader.PropertyToID("_Main"), bumps = Shader.PropertyToID("_Bumps"), tint = Shader.PropertyToID("_Tint"), kind = Shader.PropertyToID("_Kind"), run = Shader.PropertyToID("_Run"), glow = Shader.PropertyToID("_Glow"),
            mirror = Shader.PropertyToID("_Mirror"), cull = Shader.PropertyToID("_Cull"), skin = Shader.PropertyToID("_Skin"), bones = Shader.PropertyToID("_Bones"), clock = Shader.PropertyToID("_BeltClock"), spot = Shader.PropertyToID("_BeltSpot");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly Matrix4x4 below = Matrix4x4.Scale(new Vector3(1f, -1f, 1f));

        static Material New(string shader, int upside)
        {
            var s = Resources.Load<Shader>("MixedSignals/" + shader);
            if (s == null) { Debug.LogError("Missing shader: Resources/MixedSignals/" + shader); s = Make.LitBase.shader; }
            var m = new Material(s) { name = shader, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetFloat(mirror, upside);
            if (upside > 0) { m.renderQueue = 1980; m.SetFloat(cull, (float)CullMode.Off); }
            return m;
        }

        static Texture2D Picture(string name)
        {
            var t = Resources.Load<Texture2D>("MixedSignals/" + name);
            if (t == null) Debug.LogError("Missing picture: Resources/MixedSignals/" + name);
            return t;
        }

        static void Prepare()
        {
            if (floor != null) return;
            var words = Picture("Words");
            for (int k = 0; k < 2; k++) { solid[k] = New("BeltSolid", k); solid[k].SetTexture(main, words); }
            floor = New("BeltFloor", 0);
        }

        /// <summary>Call every time the game is put up: its light isn't kept once it's over.</summary>
        public static void Light()
        {
            BakedLight.Set("_BeltLight", Picture("Light"));
            BakedLight.Set("_BeltAround", Picture("Around"));
        }

        /// <summary>For this picture only: it has to be asked for again for the next.</summary>
        public static void Draw(Piece p)
        {
            Prepare();
            var mesh = Model(p.Model);
            if (mesh == null) return;
            var at = Matrix4x4.TRS(p.At, p.Turn, p.Size);
            if (p.Kind == 4) { Graphics.DrawMesh(mesh, at, floor, 0, null, 0, null, ShadowCastingMode.Off, true, null, LightProbeUsage.Off, null); return; }
            var c = p.Of < 0 ? Color.white : Make.PlayerColors[p.Of];
            c.a = p.Of < 0 ? 0f : 1f;
            block.Clear();
            block.SetColor(tint, c);
            block.SetFloat(kind, p.Kind); block.SetFloat(run, p.Run); block.SetFloat(glow, p.Glow);
            // What stands still has its shadows already
            Graphics.DrawMesh(mesh, at, solid[0], 0, null, 0, block, p.Kind == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off, true, null, LightProbeUsage.Off, null);
            Graphics.DrawMesh(mesh, below * at, solid[1], 0, null, 0, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off, null);
        }

        // ---------------------------------------------------------------- people

        static Person[] people;
        static Mesh[] bodies;
        static readonly int[] who = { -1, -1 };
        static readonly Vector4[] rows = new Vector4[Worker.Bones * 3];

        /// <summary>Whoever works at this belt this time: their bones, as they were made.</summary>
        public static Vector3[] Cast(int player, int seed)
        {
            if (people == null)
            {
                var file = Resources.Load<TextAsset>("MixedSignals/People");
                if (file == null) { Debug.LogError("Missing people: Resources/MixedSignals/People"); return null; }
                people = Person.Read(file.bytes);
                bodies = new Mesh[people.Length];
                Resources.UnloadAsset(file);
            }
            int k = Person.Pick(seed, player, people.Length);
            if (who[player] != k || folk[player, 0, 0] == null)
            {
                who[player] = k;
                for (int part = 0; part < 2; part++)
                {
                    string name = "Person" + k + (part == 0 ? "Body" : "Head");
                    Texture2D paint = Picture(name + "Color"), bump = Picture(name + "Normal");
                    for (int up = 0; up < 2; up++)
                    {
                        if (folk[player, part, up] == null) folk[player, part, up] = New("BeltPerson", up);
                        var m = folk[player, part, up];
                        m.SetTexture(main, paint); m.SetTexture(bumps, bump); m.SetFloat(skin, part); m.SetColor(tint, Make.PlayerColors[player]);
                    }
                }
            }
            return people[k].Rest;
        }

        static Mesh Body(int k)
        {
            if (bodies[k] != null) return bodies[k];
            var p = people[k];
            var glove = new Vector2[p.Glove.Length];
            for (int i = 0; i < glove.Length; i++) glove[i].x = p.Glove[i];
            var m = new Mesh { name = "Person " + k, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = p.At; m.normals = p.Way; m.uv = p.Uv; m.SetUVs(1, p.Bones); m.SetUVs(2, p.Much); m.SetUVs(3, glove);
            m.subMeshCount = 2;
            m.SetTriangles(p.Body, 0); m.SetTriangles(p.Head, 1);
            m.bounds = new Bounds(Vector3.up, new Vector3(9f, 4f, 4f)); // the shader moves them along their belt
            m.UploadMeshData(true);
            return bodies[k] = m;
        }

        public static void Draw(int player, Worker w)
        {
            if (people == null || who[player] < 0 || w == null) return;
            Prepare();
            Person.Rows(w, people[who[player]].Rest, rows);
            block.Clear();
            block.SetVectorArray(bones, rows);
            var mesh = Body(who[player]);
            var at = Matrix4x4.TRS(Stage.World(player, Vector3.zero), Stage.Facing(player), Vector3.one);
            for (int part = 0; part < 2; part++)
            {
                Graphics.DrawMesh(mesh, at, folk[player, part, 0], 0, null, part, block, ShadowCastingMode.On, true, null, LightProbeUsage.Off, null);
                Graphics.DrawMesh(mesh, below * at, folk[player, part, 1], 0, null, part, block, ShadowCastingMode.Off, false, null, LightProbeUsage.Off, null);
            }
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
            if (m == null) Debug.LogError("Missing model: " + name + " in Resources/MixedSignals/Models");
            return m;
        }

        /// <summary>The file as Art/Pushover/mesh.py writes it, which Art/MixedSignals uses too.</summary>
        static void Load()
        {
            models = new Dictionary<string, Mesh>();
            var file = Resources.Load<TextAsset>("MixedSignals/Models");
            if (file == null) { Debug.LogError("Missing models: Resources/MixedSignals/Models"); return; }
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
