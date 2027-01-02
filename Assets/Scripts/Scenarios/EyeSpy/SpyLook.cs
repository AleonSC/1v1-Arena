using System;
using System.Threading;
using Spy.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Spy
{
    /// <summary>What Eye Spy is printed with: its inks, its pictures and the island. Loaded the first time it is played, then kept.</summary>
    public static class SpyLook
    {
        // The same paper and inks as in SpyPrint.shader
        public static readonly Color Paper = new Color(0.973f, 0.941f, 0.871f), Card = new Color(1f, 0.985f, 0.95f), Ink = new Color(0.19f, 0.15f, 0.33f);
        public static readonly Color Yellow = new Color(1f, 0.80f, 0.16f), Pink = new Color(1f, 0.47f, 0.56f), Blue = new Color(0.18f, 0.60f, 0.86f);
        /// <summary>The arena's red and blue, as deep as ink on paper.</summary>
        public static readonly Color[] Players = { new Color(0.88f, 0.22f, 0.20f), new Color(0.13f, 0.36f, 0.78f) };

        static Isle isle;
        static Texture2D icons, marks;
        static Material ink, print;

        public static Isle Isle => isle ?? (isle = new Isle(Resources.Load<TextAsset>("EyeSpy/World").bytes));
        static Texture2D Icons => icons != null ? icons : (icons = Resources.Load<Texture2D>("EyeSpy/Icons"));
        static Texture2D Marks => marks != null ? marks : (marks = Resources.Load<Texture2D>("EyeSpy/Marks"));
        public static Material InkMaterial => ink != null ? ink : (ink = New("EyeSpy/SpyInk"));
        public static Material PrintMaterial => print != null ? print : (print = New("EyeSpy/SpyPrint"));

        static Material New(string shader) => new Material(Resources.Load<Shader>(shader)) { hideFlags = HideFlags.HideAndDontSave };

        /// <summary>The pictures in Marks.png, from Art/EyeSpy/marks.py.</summary>
        public enum Mark { Card, Frame, Stamp, Blot, Glass, Behind, Dashes, Dot, Hole, Tick }

        const int Across = 12, Down = 10; // Icons.png

        /// <summary>A thing's picture, as on the list.</summary>
        public static void Icon(Rect r, int what, float alpha = 1f) => Part(r, Icons, new Rect(what % Across / (float)Across, 1f - (what / Across + 1f) / Down, 1f / Across, 1f / Down), new Color(1f, 1f, 1f, alpha));
        public static void Put(Rect r, Mark m, Color c) => Part(r, Marks, new Rect((int)m % 4 * 0.25f, 1f - ((int)m / 4 + 1f) / 3f, 0.25f, 1f / 3f), c);

        public static void Put(Vector2 at, float size, Mark m, Color c) => Put(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), m, c);

        /// <summary>The same, turned clockwise by so many degrees. `left` is where the group it is drawn in starts: GUI.matrix counts from the edge of the screen.</summary>
        public static void Put(Vector2 at, float size, Mark m, Color c, float turn, float left)
        {
            var was = GUI.matrix;
            var pivot = new Vector2(at.x + left, at.y);
            GUI.matrix = was * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, turn), Vector3.one) * Matrix4x4.Translate(-pivot);
            Put(at, size, m, c);
            GUI.matrix = was;
        }

        static void Part(Rect r, Texture t, Rect of, Color c)
        {
            if (t == null) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, t, of);
            GUI.color = old;
        }
    }

    /// <summary>One round's island as the graphics card wants it. Most of the work is done in the background, during the briefing.</summary>
    public sealed class SpyModel
    {
        struct Bag { public Vector3[] At, Facing; public Color32[] Ink; }

        readonly Hunt hunt;
        Bag bag;
        Sun sun;
        volatile bool worked;
        Mesh island;
        readonly Mesh[] things = new Mesh[Rules.Around];
        Texture2D shadows;

        public bool Ready { get; private set; }
        public Mesh Island => island;
        public Mesh Thing(int placed) => things[placed];
        public Texture Shadows => shadows;

        public SpyModel(Hunt hunt)
        {
            this.hunt = hunt;
            if (Application.platform == RuntimePlatform.WebGLPlayer) Work(); // has no threads
            else new Thread(Work) { IsBackground = true, Name = "Eye Spy's island" }.Start();
        }

        void Work()
        {
            try
            {
                int n = 0, o = 0;
                foreach (var p in hunt.Isle.Props) n += p.What.At.Length;
                var b = new Bag { At = new Vector3[n], Facing = new Vector3[n], Ink = new Color32[n] };
                foreach (var p in hunt.Isle.Props) { Fill(b, o, p.What, p.At, p.Yaw, p.Size); o += p.What.At.Length; }
                bag = b;
                sun = new Sun(hunt);
            }
            catch (Exception e) { Debug.LogException(e); }
            worked = true;
        }

        void Fill(Bag b, int o, Solid s, Vector3 at, float yaw, float size)
        {
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            var inks = hunt.Isle.Inks;
            for (int i = 0; i < s.Slot.Length; i++)
            {
                int k = s.Slot[i] * 4;
                var ink = new Color32(inks[k], inks[k + 1], inks[k + 2], inks[k + 3]);
                Vector3 facing = Isle.Turned(s.Facing[i], sin, cos);
                for (int j = i * 3; j < i * 3 + 3; j++) { b.At[o + j] = Isle.Turned(s.At[j], sin, cos) * size + at; b.Facing[o + j] = facing; b.Ink[o + j] = ink; }
            }
        }

        static Mesh Made(Bag b, string name)
        {
            var m = new Mesh { name = name, indexFormat = b.At.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = b.At; m.normals = b.Facing; m.colors32 = b.Ink;
            var all = new int[b.At.Length];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            m.SetIndices(all, MeshTopology.Triangles, 0);
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>Once a frame, until it is there.</summary>
        public void Collect()
        {
            if (Ready || !worked || sun == null) return;
            island = Made(bag, "Island");
            for (int i = 0; i < things.Length; i++)
            {
                var s = hunt.Shape(i);
                var b = new Bag { At = new Vector3[s.At.Length], Facing = new Vector3[s.At.Length], Ink = new Color32[s.At.Length] };
                Fill(b, 0, s, Vector3.zero, 0f, 1f);
                things[i] = Made(b, s.Name);
            }
            shadows = new Texture2D(Sun.Wide, Sun.Wide, TextureFormat.RFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Shadows" };
            shadows.SetPixelData(sun.Far, 0);
            shadows.Apply(false, true);
            bag = default; sun = null;
            Ready = true;
        }

        public void Destroy()
        {
            UnityEngine.Object.Destroy(island);
            foreach (var m in things) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(shadows);
        }
    }
}
