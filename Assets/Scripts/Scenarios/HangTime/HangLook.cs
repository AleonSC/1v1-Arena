using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hang
{
    /// <summary>One of the two as they come out of the box: standing, arms out, and where their joints are.</summary>
    public sealed class HangModel
    {
        public Mesh Mesh;
        /// <summary>In the order of HangPose.Bones.</summary>
        public Vector3[] Joints;
    }

    /// <summary>A thing by its corners, so that it can become part of something larger.</summary>
    public sealed class HangThing
    {
        public Vector3[] At, Normals;
        public Color32[] Colors;
        public int[] Triangles;
    }

    /// <summary>The models of Hang Time, from Resources/HangTime/Models.bytes, and what they are drawn with. Art/HangTime/pack.py builds that and says what is in it.</summary>
    public static class HangLook
    {
        /// <summary>The Magpie's red and The Gumshoe's blue: the only colours in town. Line: of what they hang from.</summary>
        public static readonly Color[] Own = { new Color(0.93f, 0.07f, 0.13f), new Color(0.16f, 0.42f, 1f) }, Line = { new Color(1f, 0.29f, 0.29f), new Color(0.37f, 0.63f, 1f) };
        public static readonly string[] Names = { "The Magpie", "The Gumshoe" };

        static readonly string[] things = { "street_lamp_classic", "street_water_tower", "aircraft_blimp", "racer_hotrod", "car_sedan" };
        static readonly HangModel[] people = new HangModel[2];
        static readonly Dictionary<string, HangThing> all = new Dictionary<string, HangThing>();

        public static HangModel Person(int who) { Load(); return people[who]; }
        public static HangThing Thing(string name) { Load(); return all[name]; }

        public static Material Paint(string shader)
        {
            var s = Resources.Load<Shader>("HangTime/" + shader);
            if (s == null) Debug.LogError("Missing shader: Resources/HangTime/" + shader);
            return new Material(s) { name = shader, hideFlags = HideFlags.DontSave };
        }

        static void Load()
        {
            if (all.Count > 0 && people[0].Mesh != null) return;
            var b = Resources.Load<TextAsset>("HangTime/Models").bytes;
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(b, at - 4); }
            float Float() { at += 4; return BitConverter.ToSingle(b, at - 4); }
            Vector3[] Places(int n, float step) { var v = new Vector3[n]; for (int i = 0; i < n; i++, at += 6) v[i] = new Vector3(BitConverter.ToInt16(b, at), BitConverter.ToInt16(b, at + 2), BitConverter.ToInt16(b, at + 4)) * step; return v; }
            Vector3[] Ways(int n) { var v = new Vector3[n]; for (int i = 0; i < n; i++, at += 3) v[i] = new Vector3((sbyte)b[at], (sbyte)b[at + 1], (sbyte)b[at + 2]) / 127f; return v; }
            Color32[] Paints(int n) { var v = new Color32[n]; for (int i = 0; i < n; i++, at += 4) v[i] = new Color32(b[at], b[at + 1], b[at + 2], b[at + 3]); return v; }
            Vector4[] Fours(int n, float step) { var v = new Vector4[n]; for (int i = 0; i < n; i++, at += 4) v[i] = new Vector4(b[at], b[at + 1], b[at + 2], b[at + 3]) * step; return v; }
            int[] Corners(int n) { var v = new int[n]; for (int i = 0; i < n; i++, at += 2) v[i] = BitConverter.ToUInt16(b, at); return v; }

            for (int p = 0; p < 2; p++)
            {
                int n = Int(), corners = Int();
                var joints = new Vector3[HangPose.Bones];
                for (int i = 0; i < joints.Length; i++) joints[i] = new Vector3(Float(), Float(), Float());
                var mesh = new Mesh { name = Names[p], hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.SetVertices(Places(n, 1e-4f)); mesh.SetNormals(Ways(n)); mesh.SetColors(Paints(n));
                mesh.SetUVs(0, Fours(n, 1f)); mesh.SetUVs(1, Fours(n, 1f / 255f));
                mesh.SetTriangles(Corners(corners), 0);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f); // its bones put it anywhere
                mesh.UploadMeshData(false);
                people[p] = new HangModel { Mesh = mesh, Joints = joints };
            }
            foreach (string name in things)
            {
                int n = Int(), corners = Int();
                float step = Float();
                all[name] = new HangThing { At = Places(n, step), Normals = Ways(n), Colors = Paints(n), Triangles = Corners(corners) };
            }
        }
    }
}
