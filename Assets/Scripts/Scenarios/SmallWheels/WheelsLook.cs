using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wheels
{
    /// <summary>Some of the shapes of one part, that are drawn at once.</summary>
    public sealed class WheelsShape
    {
        public string Part, Picture;
        /// <summary>No light on it; seen from both sides; an ink line; throws a shadow; is in the shade of others; its picture repeats; no haze.</summary>
        public bool Flat, Both, Inked, Casts, Shaded, Repeats, Clear;
        public Mesh Mesh;
    }

    /// <summary>
    /// What Art/SmallWheels/bake.js took out of the mockup: the room, the hands and boards, and all that is painted on them. How the file is
    /// built, that says. All colours are kept as they are on the screen, whatever the project's colour space: the shaders see to that.
    /// </summary>
    public static class WheelsLook
    {
        static Color C(int rgb) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

        public static readonly Color[] Own = { C(0xff2d4a), C(0x1f7bff) }, Light = { C(0xff8a5c), C(0x5fe0ff) };
        public static readonly Color Ink = C(0x17101f), Lime = C(0xc6ff4d), Yellow = C(0xffe14a), Pink = C(0xff9ab8), Cream = C(0xfff7e0), Wall = C(0xfff3dc);

        static List<WheelsShape> all;

        public static Shader Get(string name)
        {
            var s = Resources.Load<Shader>("SmallWheels/" + name);
            if (s == null) Debug.LogError("Missing shader: Resources/SmallWheels/" + name);
            return s;
        }

        public static Material Paint(string shader, string picture = "")
        {
            var m = new Material(Get(shader)) { name = shader + " " + picture, hideFlags = HideFlags.DontSave };
            if (picture == "") return m;
            var t = Resources.Load<Texture2D>("SmallWheels/" + picture);
            if (t == null) Debug.LogError("Missing picture: Resources/SmallWheels/" + picture); else m.SetTexture("_Main", t);
            return m;
        }

        static Material Paint(WheelsShape s)
        {
            var m = Paint("WheelsThing", s.Picture);
            m.SetVector("_Look", new Vector4(s.Flat ? 1f : 0f, s.Both ? 1f : 0f, s.Clear ? 0f : 1f, s.Repeats ? 1f : 0f));
            m.SetFloat("_Cull", s.Both ? 0f : 2f);
            if (!s.Part.StartsWith("Hand") || !s.Flat) return m;
            m.SetFloat("_From", 5f); m.SetFloat("_Onto", 10f); m.renderQueue = 2450; // the mark on the back of a hand is see-through round it
            return m;
        }

        /// <summary>Puts a part somewhere, and says which materials it made for that.</summary>
        public static Transform Put(Transform parent, string part, Material ink, List<Material> made)
        {
            Load();
            var root = new GameObject(part).transform;
            root.SetParent(parent, false);
            foreach (var s in all)
            {
                if (s.Part != part) continue;
                var paint = Paint(s);
                made.Add(paint);
                Put(root, part + " " + s.Picture, s.Mesh, paint, s.Casts, s.Shaded);
                if (s.Inked) Put(root, part + " ink", s.Mesh, ink, false, false);
            }
            return root;
        }

        public static Transform Put(Transform parent, string name, Mesh mesh, Material paint, bool casts, bool shaded)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shaded;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go.transform;
        }

        static void Load()
        {
            if (all != null && all[0].Mesh != null) return;
            all = new List<WheelsShape>();
            var b = Resources.Load<TextAsset>("SmallWheels/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
            string Word() { int n = b[at]; at += 1 + n; return System.Text.Encoding.ASCII.GetString(b, at - n, n); }
            Vector3 Way() { at += 3; return new Vector3((sbyte)b[at - 3], (sbyte)b[at - 2], (sbyte)b[at - 1]).normalized; }
            for (int left = Int(); left > 0; left--)
            {
                var s = new WheelsShape { Part = Word(), Picture = Word() };
                int f = b[at++], points = Int(), corners = Int();
                s.Flat = (f & 1) != 0; s.Both = (f & 2) != 0; s.Inked = (f & 4) != 0; s.Casts = (f & 8) != 0; s.Shaded = (f & 16) != 0; s.Repeats = (f & 32) != 0; s.Clear = (f & 64) != 0;
                Vector3 low = new Vector3(Float(), Float(), Float()), high = new Vector3(Float(), Float(), Float()), step = (high - low) / 65535f;
                var place = new Vector3[points]; var normal = new Vector3[points]; var color = new Color32[points]; var turns = new int[corners];
                for (int i = 0; i < points; i++, at += 6) place[i] = low + new Vector3(step.x * BitConverter.ToUInt16(b, at), step.y * BitConverter.ToUInt16(b, at + 2), step.z * BitConverter.ToUInt16(b, at + 4));
                for (int i = 0; i < points; i++) normal[i] = Way();
                for (int i = 0; i < points; i++, at += 3) color[i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                s.Mesh = new Mesh { name = s.Part + " " + s.Picture, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (points >= 65536) s.Mesh.indexFormat = IndexFormat.UInt32;
                s.Mesh.SetVertices(place); s.Mesh.SetNormals(normal); s.Mesh.SetColors(color);
                if (s.Picture != "") { var uv = new Vector4[points]; for (int i = 0; i < points; i++) uv[i] = new Vector4(Float(), Float(), 0f, 0f); s.Mesh.SetUVs(0, uv); }
                if (s.Inked) { var away = new Vector4[points]; for (int i = 0; i < points; i++) away[i] = Way(); s.Mesh.SetUVs(1, away); }
                if (points < 65536) for (int i = 0; i < corners; i++, at += 2) turns[i] = BitConverter.ToUInt16(b, at); else for (int i = 0; i < corners; i++) turns[i] = Int();
                s.Mesh.SetTriangles(turns, 0);
                s.Mesh.bounds = new Bounds((low + high) * 0.5f, high - low);
                s.Mesh.UploadMeshData(true);
                all.Add(s);
            }
        }
    }
}
