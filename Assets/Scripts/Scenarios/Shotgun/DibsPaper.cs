using System.Collections.Generic;
using UnityEngine;

namespace Dibs
{
    /// <summary>Cards, and the lettering that goes on them, for DibsHud: a film's, in a storm.</summary>
    public static class DibsPaper
    {
        public static readonly Color Ink = Hex(0x05080b), Paper = Hex(0xf4f1e8), Red = Hex(0xff4b3a), Blue = Hex(0x3d9bff), Yellow = Hex(0xffd15a), Pick = Yellow, Trough = Hex(0x26323a);
        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);

        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        static readonly Font[] fonts = new Font[2];
        /// <summary>What is written from here on is what somebody says, and not the film's own lettering.</summary>
        public static bool Spoken;

        /// <summary>A card: paper with a line of ink round it.</summary>
        public static void Card(Rect r, Color paper, float edge = 4f)
        {
            if (edge > 0f) UI.Fill(new Rect(r.x - edge, r.y - edge, r.width + edge * 2f, r.height + edge * 2f), Thin(Ink, paper.a));
            UI.Fill(r, paper);
        }

        /// <summary>How full something is.</summary>
        public static void Bar(Rect r, float part, Color c, float a = 1f)
        {
            UI.Fill(r, Thin(Trough, a));
            UI.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(part), r.height), Thin(c, a));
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
            int key = (size * 16 + (int)how) * 2 + (Spoken ? 1 : 0);
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            ref var font = ref fonts[Spoken ? 1 : 0];
            if (font == null) font = Resources.Load<Font>(Spoken ? "Fonts/Outfit-SemiBold" : "Fonts/Anton-Regular");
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
                    Card(new Rect(x + 1f, mid.y - size * 0.72f, wide - 2f, size * 1.44f), Thin(Pick, c.a), Mathf.Max(2f, size * 0.09f));
                    Write(p[i], at, size, Thin(Ink, c.a));
                }
                x += wide + size * 0.35f;
            }
        }
    }
}
