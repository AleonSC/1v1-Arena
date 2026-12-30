using System.Collections.Generic;
using Giants.Sim;
using UnityEngine;

namespace Giants
{
    /// <summary>What the big sign over the stand shows, lamp by lamp: how often each of them was kicked, how long there is left, and which turn it is.</summary>
    public sealed class GiantsSign
    {
        const int W = 128, H = 26;
        // Five wide and seven high, from the top down
        static readonly Dictionary<char, string> letters = new Dictionary<char, string>
        {
            { '0', "0E 11 11 11 11 11 0E" }, { '1', "04 0C 04 04 04 04 0E" }, { '2', "0E 11 01 02 04 08 1F" }, { '3', "1F 02 04 02 01 11 0E" }, { '4', "02 06 0A 12 1F 02 02" }, { '5', "1F 10 1E 01 01 11 0E" }, { '6', "06 08 10 1E 11 11 0E" }, { '7', "1F 01 02 04 08 08 08" }, { '8', "0E 11 11 0E 11 11 0E" }, { '9', "0E 11 11 0F 01 02 0C" },
            { 'A', "0E 11 11 1F 11 11 11" }, { 'B', "1E 11 11 1E 11 11 1E" }, { 'C', "0E 11 10 10 10 11 0E" }, { 'D', "1E 11 11 11 11 11 1E" }, { 'E', "1F 10 10 1E 10 10 1F" }, { 'F', "1F 10 10 1E 10 10 10" }, { 'G', "0E 11 10 17 11 11 0E" }, { 'H', "11 11 11 1F 11 11 11" }, { 'I', "0E 04 04 04 04 04 0E" }, { 'J', "07 02 02 02 02 12 0C" }, { 'K', "11 12 14 18 14 12 11" }, { 'L', "10 10 10 10 10 10 1F" }, { 'M', "11 1B 15 15 11 11 11" },
            { 'N', "11 19 15 13 11 11 11" }, { 'O', "0E 11 11 11 11 11 0E" }, { 'P', "1E 11 11 1E 10 10 10" }, { 'Q', "0E 11 11 11 15 12 0D" }, { 'R', "1E 11 11 1E 14 12 11" }, { 'S', "0F 10 10 0E 01 01 1E" }, { 'T', "1F 04 04 04 04 04 04" }, { 'U', "11 11 11 11 11 11 0E" }, { 'V', "11 11 11 11 11 0A 04" }, { 'W', "11 11 11 15 15 1B 11" }, { 'X', "11 11 0A 04 0A 11 11" }, { 'Y', "11 11 0A 04 04 04 04" }, { 'Z', "1F 01 02 04 08 10 1F" },
            { '/', "01 01 02 04 08 10 10" }, { '!', "04 04 04 04 04 00 04" }, { '-', "00 00 00 1F 00 00 00" },
        };

        readonly Color32[] px = new Color32[W * H];
        public readonly Texture2D Picture = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = "Giants sign", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        string key = "";
        static readonly Color32 amber = new Color32(255, 190, 84, 255), white = new Color32(255, 244, 220, 255);

        static int Wide(string text, int big) { int w = 0; foreach (char c in text) w += (c == '.' || c == ' ' ? 2 : 6) * big; return w - big; }

        /// <summary>x, y: its top left, from the top left of the sign.</summary>
        void Write(string text, int x, int y, int big, Color32 hue)
        {
            foreach (char c in text)
            {
                if (c == '.') { for (int i = 0; i < big * big; i++) Dot(x + i % big, y + 6 * big + i / big, hue); x += 2 * big; continue; }
                if (c == ' ' || !letters.TryGetValue(c, out var rows)) { x += 2 * big; continue; }
                for (int r = 0; r < 7; r++)
                {
                    int bits = System.Convert.ToInt32(rows.Substring(r * 3, 2), 16);
                    for (int k = 0; k < 5; k++) if ((bits >> 4 - k & 1) != 0) for (int i = 0; i < big * big; i++) Dot(x + k * big + i % big, y + r * big + i / big, hue);
                }
                x += 6 * big;
            }
        }
        void Dot(int x, int y, Color32 hue) { if (x >= 0 && x < W && y >= 0 && y < H) px[(H - 1 - y) * W + x] = hue; }

        /// <summary>Somebody's name, if the sign can write it and has the room.</summary>
        static string Name(int p, int me)
        {
            if (me >= 0) return p == me ? "YOU" : "RIVAL";
            string s = "";
            foreach (char c in Make.PlayerName(p).ToUpperInvariant()) { if (!letters.ContainsKey(c)) return p == 0 ? "RED" : "BLUE"; s += c; }
            return s.Length == 0 ? p == 0 ? "RED" : "BLUE" : s.Length > 6 ? s.Substring(0, 6) : s;
        }

        /// <summary>me: who sits here, or -1. hit: how long ago the last kick was.</summary>
        public void Draw(Game g, int me, float hit, float now)
        {
            bool blink = hit < 1f && Mathf.Repeat(hit, 0.22f) < 0.11f, over = g.Over && Mathf.Repeat(now, 1f) < 0.65f;
            string clock = g.Phase == Phase.Ready ? "READY" : g.Over ? "END" : g.Phase == Phase.After ? "TIME" : g.Clock > Rules.LastSeconds ? Mathf.CeilToInt(g.Clock).ToString() : (Mathf.CeilToInt(g.Clock * 10f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string want = clock + g.Turn + "," + g.Kicks[0] + "," + g.Kicks[1] + "," + blink + over + me + g.Who;
            if (want == key) return;
            key = want;
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 255);
            for (int side = 0; side < 2; side++)
            {
                int p = me == 1 ? 1 - side : side, mid = side == 0 ? 19 : W - 19;
                Color32 hue = GiantsView.Lamp(p);
                string name = Name(p, me), kicks = Mathf.Min(99, g.Kicks[p]).ToString();
                bool dark = g.Over && g.Winner == p && !over || !g.Over && g.Who == p && blink;
                Write(name, mid - Wide(name, 1) / 2, 1, 1, hue);
                if (!dark) Write(kicks, mid - Wide(kicks, 2) / 2, 10, 2, amber);
                // Whose turn it is
                if (!g.Over && g.Who == p) for (int x = -Wide(name, 1) / 2; x <= Wide(name, 1) / 2; x++) Dot(mid + x, 25, hue);
            }
            string turn = "TURN " + (g.Turn + 1) + "/" + Rules.Turns;
            int big = clock.Length > 4 ? 1 : 2;
            Write(clock, (W - Wide(clock, big)) / 2, big == 1 ? 6 : 1, big, g.Phase == Phase.Live && g.Clock <= Rules.LastSeconds ? new Color32(255, 96, 34, 255) : white);
            Write(turn, (W - Wide(turn, 1)) / 2, 18, 1, amber);
            Picture.SetPixels32(px);
            Picture.Apply(false, false);
        }
    }
}
