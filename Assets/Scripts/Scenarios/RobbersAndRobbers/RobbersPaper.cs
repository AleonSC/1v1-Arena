using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbers
{
    /// <summary>Cut paper and the lettering that goes on it, for RobbersHud. The shapes come from Art/RobbersAndRobbers/pack.py (Resources/RobbersAndRobbers/Paper.bytes).</summary>
    public static class RobbersPaper
    {
        public static readonly Color Ink = Hex(0x1b1230), Paper = Hex(0xf7e9c6), Cream = Hex(0xffe9b0), Red = Hex(0xec3b2b), Blue = Hex(0x2a6bf0), RedDark = Hex(0x8a1a20), BlueDark = Hex(0x153a90), Amber = Hex(0xf2b544), Pink = Hex(0xf6b49c), Lime = Hex(0xb8c44e), Mint = Hex(0x7fd8c0), Yellow = Hex(0xffe14d), Orange = Hex(0xff6a2c), Rust = Hex(0x7a3a1c);
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        static readonly Dictionary<string, Texture2D> shapes = new Dictionary<string, Texture2D>();
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        static Font font;

        static Texture2D Shape(string name)
        {
            if (shapes.TryGetValue(name, out var t) && t != null) return t;
            shapes.Clear();
            var all = Resources.Load<TextAsset>("RobbersAndRobbers/Paper").bytes;
            int at = 4;
            for (int left = BitConverter.ToInt32(all, 0); left > 0; left--)
            {
                int n = all[at];
                string which = System.Text.Encoding.ASCII.GetString(all, at + 1, n);
                at += 1 + n;
                int w = BitConverter.ToInt32(all, at), h = BitConverter.ToInt32(all, at + 4);
                at += 8;
                var px = new Color32[w * h];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, all[at + i]);
                at += px.Length;
                var made = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Robbers " + which, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontUnloadUnusedAsset };
                made.SetPixels32(px);
                made.Apply(true);
                shapes[which] = made;
            }
            return shapes[name];
        }

        /// <summary>A shape, with its middle there. shadow: how far its shadow falls, or 0.</summary>
        public static void Cut(string shape, Vector2 mid, float w, float h, Color c, float shadow = 0f, float turn = 0f)
        {
            var was = Turn(mid, turn);
            var r = new Rect(mid.x - w * 0.5f, mid.y - h * 0.5f, w, h);
            if (shadow > 0f) UI.Image(new Rect(r.x + shadow, r.y + shadow * 1.2f, w, h), Shape(shape), Thin(Ink, c.a));
            UI.Image(r, Shape(shape), c);
            GUI.matrix = was;
        }

        public static Color Thin(Color c, float a) { c.a *= a; return c; }

        /// <summary>Everything from here on is turned round a spot, clockwise, and made larger. Put back what it gives afterwards.</summary>
        public static Matrix4x4 Turn(Vector2 at, float degrees, float size = 1f)
        {
            var was = GUI.matrix;
            if (degrees != 0f || size != 1f) GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, degrees), new Vector3(size, size, 1f)) * Matrix4x4.TRS(-at, Quaternion.identity, Vector3.one);
            return was;
        }

        static GUIStyle Style(int size, TextAnchor how)
        {
            int key = size * 16 + (int)how;
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            if (font == null) font = Resources.Load<Font>("Fonts/FontdinerSwanky-Regular");
            s = new GUIStyle { font = font, fontSize = size, alignment = how, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }
        static GUIContent Say(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 400) said.Clear();
            return said[text] = new GUIContent(text);
        }

        public static float Wide(string text, int size) => Style(size, TextAnchor.MiddleCenter).CalcSize(Say(text)).x;
        public static int Fits(string text, float width, int size) { while (size > 11 && Wide(text, size) > width) size--; return size; }

        /// <summary>One line, its middle there. side: -1 it begins there, 1 it ends there. edge: a line of ink round it, this wide.</summary>
        public static void Write(string text, Vector2 mid, int size, Color c, int side = 0, float edge = 0f, float turn = 0f)
        {
            var was = Turn(mid, turn);
            var style = Style(size, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            var what = Say(text);
            var r = new Rect(mid.x - (side < 0 ? 0f : side > 0 ? 800f : 400f), mid.y - size, 800f, size * 2f);
            var old = GUI.color;
            if (edge > 0f)
            {
                GUI.color = Thin(Ink, c.a);
                for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), what, style); }
            }
            GUI.color = c;
            GUI.Label(r, what, style);
            GUI.color = old;
            GUI.matrix = was;
        }

        // What Controls.Say gives, "Hold [Space]", in pieces: every second one is a key
        static readonly Dictionary<string, string[]> pieces = new Dictionary<string, string[]>();
        static string[] Pieces(string text)
        {
            if (pieces.TryGetValue(text, out var p)) return p;
            if (pieces.Count > 100) pieces.Clear();
            p = text.Split('[', ']');
            for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim();
            return pieces[text] = p;
        }
        static float PieceWide(string[] p, int i, int size) => p[i] == "" ? 0f : i % 2 == 0 ? Wide(p[i], size) : Mathf.Max(size * 1.6f, Wide(p[i], size) + size * 0.8f);

        public static float KeysWide(string text, int size)
        {
            var p = Pieces(text);
            float wide = 0f;
            for (int i = 0; i < p.Length; i++) if (p[i] != "") wide += PieceWide(p, i, size) + (wide > 0f ? size * 0.35f : 0f);
            return wide;
        }
        public static int KeysFit(string text, float width, int size) { while (size > 11 && KeysWide(text, size) > width) size--; return size; }

        /// <summary>One line, its middle there, with what's between brackets on a key. c and edge are for the words beside it.</summary>
        public static void Keys(string text, Vector2 mid, int size, Color c, float edge = 0f)
        {
            var p = Pieces(text);
            float x = mid.x - KeysWide(text, size) * 0.5f;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] == "") continue;
                float wide = PieceWide(p, i, size);
                var at = new Vector2(x + wide * 0.5f, mid.y);
                if (i % 2 == 0) Write(p[i], at, size, c, 0, edge);
                else
                {
                    Cut("key", at + new Vector2(0f, size * 0.1f), wide + 5f, size * 1.5f + 5f, Thin(Ink, c.a)); // thicker below, as a key is
                    Cut("key", at, wide, size * 1.4f, Thin(Paper, c.a));
                    Write(p[i], at, size, Thin(Ink, c.a));
                }
                x += wide + size * 0.35f;
            }
        }
    }
}
