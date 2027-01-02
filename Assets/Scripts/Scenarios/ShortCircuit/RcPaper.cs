using System.Collections.Generic;
using Rc.Sim;
using UnityEngine;

namespace Rc
{
    /// <summary>Cards and lettering for RcHud. Each place has its own: round and toy-like on the rug, a race marshal's in the backyard, and chalk on the pavement.</summary>
    public sealed class RcPaper
    {
        public readonly Color Card, Ink, Quiet;
        /// <summary>By player, on a card.</summary>
        public readonly Color[] Hue;
        /// <summary>There are no cards: it is written on the ground.</summary>
        public readonly bool Bare;
        readonly string file;
        readonly float size;
        readonly bool square;
        readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        readonly Dictionary<string, GUIContent> said = new Dictionary<string, GUIContent>();
        Font font;

        static Color Hex(int v) => new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        public static readonly Color Gold = Hex(0xffd23a), White = Color.white, Night = Hex(0x26324d);
        /// <summary>For a sign in a player's colour with white on it.</summary>
        public static readonly Color[] Sign = { Hex(0xe2382c), Hex(0x1f6fe0) };

        RcPaper(string file, float size, int card, int ink, int quiet, int red, int blue, bool bare, bool square) { this.file = file; this.size = size; Card = Hex(card); Ink = Hex(ink); Quiet = Hex(quiet); Hue = new[] { Hex(red), Hex(blue) }; Bare = bare; this.square = square; }
        static readonly RcPaper[] all =
        {
            new RcPaper("LilitaOne-Regular", 1f, 0xfffaf0, 0x26324d, 0x6b7488, 0xe2382c, 0x1f6fe0, false, false),
            new RcPaper("BarlowCondensed-SemiBold", 1.2f, 0xf3e8cf, 0x2a231c, 0x75695a, 0xc8301f, 0x1c5fc4, false, true),
            new RcPaper("CaveatBrush-Regular", 1.32f, 0x26282e, 0xf4f2ea, 0xb9bac0, 0xf79a9a, 0x7cc4f6, true, true),
        };
        public static RcPaper Of(Place p) => all[(int)p];
        /// <summary>For the workbench.</summary>
        public static RcPaper Toy => all[0];

        public static Color Thin(Color c, float a) { c.a *= a; return c; }

        public void Sheet(Rect r, Color c)
        {
            if (square) UI.Fill(r, c);
            else UI.Panel(r, c);
        }
        /// <summary>What the numbers stand on. Without cards that's only a little darkness.</summary>
        public void Board(Rect r)
        {
            if (Bare) { UI.Fill(r, new Color(0.09f, 0.10f, 0.12f, 0.45f)); return; }
            Sheet(new Rect(r.x, r.y + 5f, r.width, r.height), new Color(0.08f, 0.08f, 0.12f, 0.32f));
            Sheet(r, Card);
        }

        GUIStyle Style(int points, TextAnchor how)
        {
            int key = points * 16 + (int)how;
            if (styles.TryGetValue(key, out var s) && s.font != null) return s;
            if (font == null) font = Resources.Load<Font>("Fonts/" + file);
            s = new GUIStyle { font = font, fontSize = Mathf.Max(1, Mathf.RoundToInt(points * size)), alignment = how, clipping = TextClipping.Overflow, wordWrap = false, richText = false };
            s.normal.textColor = Color.white;
            return styles[key] = s;
        }
        GUIContent Say(string text)
        {
            if (said.TryGetValue(text, out var c)) return c;
            if (said.Count > 400) said.Clear();
            return said[text] = new GUIContent(text);
        }

        public float Wide(string text, int points) => Style(points, TextAnchor.MiddleCenter).CalcSize(Say(text)).x;
        public int Fits(string text, float width, int points) { while (points > 11 && Wide(text, points) > width) points--; return points; }

        /// <summary>One line, its middle there. side: -1 it begins there, 1 it ends there. edge: a dark line round it, this wide.</summary>
        public void Write(string text, Vector2 mid, int points, Color c, int side = 0, float edge = 0f)
        {
            var style = Style(points, side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            var what = Say(text);
            var r = new Rect(mid.x - (side < 0 ? 0f : side > 0 ? 900f : 450f), mid.y - points, 900f, points * 2f);
            var old = GUI.color;
            if (edge > 0f)
            {
                GUI.color = Thin(Night, c.a);
                for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * edge, r.y + Mathf.Sin(a) * edge, r.width, r.height), what, style); }
            }
            GUI.color = c;
            GUI.Label(r, what, style);
            GUI.color = old;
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
        float PieceWide(string[] p, int i, int points) => p[i] == "" ? 0f : i % 2 == 0 ? Wide(p[i], points) : Mathf.Max(points * 1.6f, Wide(p[i], points) + points * 0.8f);
        public float KeysWide(string text, int points)
        {
            var p = Pieces(text);
            float wide = 0f;
            for (int i = 0; i < p.Length; i++) if (p[i] != "") wide += PieceWide(p, i, points) + (wide > 0f ? points * 0.35f : 0f);
            return wide;
        }

        /// <summary>One line that begins there, with what's between brackets on a key.</summary>
        public void Keys(string text, Vector2 from, int points, Color c, float edge = 0f)
        {
            var p = Pieces(text);
            float x = from.x;
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] == "") continue;
                float wide = PieceWide(p, i, points);
                var at = new Vector2(x + wide * 0.5f, from.y);
                if (i % 2 == 0) Write(p[i], at, points, c, 0, edge);
                else { Sheet(new Rect(x, from.y - points * 0.8f, wide, points * 1.6f), Thin(Gold, c.a)); Write(p[i], at, points, Thin(Night, c.a)); }
                x += wide + points * 0.35f;
            }
        }
    }
}
