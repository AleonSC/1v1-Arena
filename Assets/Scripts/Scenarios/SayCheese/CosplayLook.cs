using System.Collections.Generic;
using Cosplay.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosplay
{
    /// <summary>What Say Cheese is made of on the graphics card: the hall and everybody's shapes. Loaded the first time it is played, then kept.</summary>
    public static class CosplayLook
    {
        public static readonly Color Paper = new Color(0.965f, 0.95f, 0.918f), Ink = new Color(0.12f, 0.125f, 0.15f), Soft = new Color(0.55f, 0.53f, 0.50f), Line = new Color(0.86f, 0.84f, 0.79f), Focus = new Color(1f, 0.84f, 0.29f);
        public static readonly Color Own = new Color(0.13f, 0.54f, 0.31f), Rival = new Color(0.82f, 0.33f, 0.37f), Glass = new Color(0.055f, 0.063f, 0.08f, 0.88f);

        static Venue venue;
        static Mesh hall, signs, flash, beam;
        static Mesh[] shapes; // heads, bodies, visitors: all levels of each
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static int next;

        public static Venue Venue => venue ?? (venue = new Venue(Resources.Load<TextAsset>("SayCheese/World").bytes));
        public static Mesh Hall => hall;
        public static Mesh Signs => signs;
        public static Mesh Flash => flash;
        public static Mesh Beam => beam;

        /// <summary>All there is on the card. See Load.</summary>
        public static bool Ready => shapes != null && next == shapes.Length;

        public static Material Of(string name)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            m = new Material(Resources.Load<Shader>("SayCheese/" + name)) { name = name, enableInstancing = name == "ConPeople", hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (name == "ConSign") m.mainTexture = Picture("Signs");
            if (name == "ConHall") m.SetTexture("_Floor", Picture("Floor"));
            return made[name] = m;
        }

        public static Texture2D Picture(string name)
        {
            if (pictures.TryGetValue(name, out var t) && t != null) return t;
            return pictures[name] = Resources.Load<Texture2D>("SayCheese/" + name);
        }

        public static Mesh Head(int i, int level) => shapes[i * Venue.Levels + level];
        public static Mesh Body(int i, int level) => shapes[(venue.Heads.Length + i) * Venue.Levels + level];
        public static Mesh Visitor(int i, int level) => shapes[(venue.Heads.Length + venue.Bodies.Length + i) * Venue.Levels + level];

        /// <summary>Hands so many shapes to the graphics card. Once a frame, during the briefing, until it is Ready.</summary>
        public static void Load(int many)
        {
            if (shapes == null)
            {
                var v = Venue;
                shapes = new Mesh[(v.Heads.Length + v.Bodies.Length + v.Visitors.Length) * Venue.Levels];
                hall = Made(v.Hall, "Hall");
                signs = Boards(v);
                flash = Quad("Flash", 1f, 1f, -1f, 1f, false);
                beam = Quad("Beam", 0.05f, 1f, 0f, 1f, true);
            }
            for (; many > 0 && next < shapes.Length; many--, next++)
            {
                int i = next / Venue.Levels, level = next % Venue.Levels, h = venue.Heads.Length, b = h + venue.Bodies.Length;
                var from = i < h ? venue.Heads[i].Levels : i < b ? venue.Bodies[i - h].Levels : venue.Visitors[i - b];
                shapes[next] = Made(from[level], "Person " + i + " " + level);
            }
        }

        static Mesh New(string name, int corners) => new Mesh { name = name, indexFormat = corners > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, hideFlags = HideFlags.DontUnloadUnusedAsset };

        static Mesh Made(Mould s, string name)
        {
            int n = s.At.Length;
            var m = New(name, n);
            var c = new Color32[n];
            var all = venue.Colours;
            for (int i = 0; i < n; i++) { int k = s.Colour[i] * 3; c[i] = new Color32(all[k], all[k + 1], all[k + 2], s.Light[i]); }
            m.vertices = s.At; m.normals = s.Facing; m.colors32 = c;
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++) uv[i] = new Vector2(s.Kind[i] % Mould.Arm, s.Kind[i] / Mould.Arm);
            m.uv = uv;
            m.SetIndices(s.Corners, MeshTopology.Triangles, 0);
            var b = m.bounds; b.Expand(1f); m.bounds = b; // they sway
            m.UploadMeshData(true);
            return m;
        }

        static Mesh Boards(Venue v)
        {
            int n = v.Signs.Length;
            var at = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var c = new Color32[n * 4]; var corners = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var s = v.Signs[i];
                int k = i * 4;
                at[k] = s.A; at[k + 1] = s.B; at[k + 2] = s.C; at[k + 3] = s.D;
                uv[k] = new Vector2(s.Part.xMin, s.Part.yMin); uv[k + 1] = new Vector2(s.Part.xMax, s.Part.yMin); uv[k + 2] = new Vector2(s.Part.xMax, s.Part.yMax); uv[k + 3] = new Vector2(s.Part.xMin, s.Part.yMax);
                var light = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(s.Light) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(s.Glow) * 255f), 0, 255); // how much falls on it, and how much is its own
                for (int j = 0; j < 4; j++) c[k + j] = light;
                corners[i * 6] = k; corners[i * 6 + 1] = k + 2; corners[i * 6 + 2] = k + 1; corners[i * 6 + 3] = k; corners[i * 6 + 4] = k + 3; corners[i * 6 + 5] = k + 2;
            }
            var m = New("Signs", at.Length);
            m.vertices = at; m.uv = uv; m.colors32 = c; m.triangles = corners;
            return m;
        }

        /// <summary>Flat, facing z: so wide at the top and at the bottom, from low to high.</summary>
        static Mesh Quad(string name, float top, float bottom, float low, float high, bool light)
        {
            var c = new Color32(255, 255, 255, (byte)(light ? 255 : 0));
            return new Mesh
            {
                name = name, hideFlags = HideFlags.DontUnloadUnusedAsset,
                vertices = new[] { new Vector3(-bottom, low, 0f), new Vector3(bottom, low, 0f), new Vector3(top, high, 0f), new Vector3(-top, high, 0f), new Vector3(0f, low, 0f), new Vector3(0f, high, 0f) },
                uv = new[] { new Vector2(-1f, low), new Vector2(1f, low), new Vector2(1f, high), new Vector2(-1f, high), new Vector2(0f, low), new Vector2(0f, high) },
                colors32 = new[] { c, c, c, c, c, c },
                triangles = new[] { 0, 5, 4, 0, 3, 5, 4, 5, 2, 4, 2, 1 },
            };
        }

        // ---------------------------------------------------------------- pictures for the screen

        const int Across = 10; // Icons.png: a row for every head, a column for every body

        /// <summary>Somebody on the list. The picture is five wide and eight high.</summary>
        public static void Icon(Rect r, int costume, float alpha) => Part(r, "Icons", new Rect(costume % Across / (float)Across, 1f - (costume / Across + 1f) / Across, 1f / Across, 1f / Across), new Color(1f, 1f, 1f, alpha));

        /// <summary>What's in Parts.png, from left to right.</summary>
        public enum Bit { Round, Corner, Shutter, Tick, Cross, Speaker }

        public static void Put(Rect r, Bit b, Color c) => Part(r, "Parts", new Rect((int)b / 8f, 0f, 1f / 8f, 1f), c);

        /// <summary>A box with round corners.</summary>
        public static void Box(Rect r, float corner, Color c)
        {
            corner = Mathf.Min(corner, Mathf.Min(r.width, r.height) / 2f);
            const float cell = 1f / 8f;
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                {
                    float left = x == 0 ? r.x : x == 1 ? r.x + corner : r.xMax - corner, wide = x == 1 ? r.width - corner * 2f : corner, top = y == 0 ? r.y : y == 1 ? r.y + corner : r.yMax - corner, high = y == 1 ? r.height - corner * 2f : corner;
                    if (wide <= 0f || high <= 0f) continue;
                    float u = x == 0 ? 0.02f : x == 1 ? 0.5f : 0.5f, w = x == 1 ? 0.001f : 0.48f, v = y == 0 ? 0.5f : y == 1 ? 0.5f : 0.02f, h = y == 1 ? 0.001f : 0.48f;
                    Part(new Rect(left, top, wide, high), "Parts", new Rect(u * cell, v, w * cell, h), c);
                }
        }

        static void Part(Rect r, string picture, Rect of, Color c)
        {
            var t = Picture(picture);
            if (t == null || c.a <= 0f) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTextureWithTexCoords(r, t, of);
            GUI.color = old;
        }
    }
}
