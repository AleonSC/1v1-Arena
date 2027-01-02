using UnityEngine;

namespace Showroom
{
    /// <summary>What things are made of, in the order of Art/FloorModel/pack.py, and which wood that is when it's dark, lit by the flashlight, or lit by the lamps.</summary>
    public static class ShowWoods
    {
        public const byte Floor = 0, Wall = 1, Paper = 2, Skirting = 3, Frame = 4, Glass = 5, Brass = 6, Exit = 7, Plinth = 10, Chair = 11, ChairTrim = 12, You = 13, YouTrim = 14, Dent = 15, Wood = 22, WoodB = 23, Pot = 38, ShadeA = 30, ShadeB = 31, Rug = 33, RugB = 34, RugC = 35, Ceramic = 29, Lens = 48, Night = 65;

        static readonly string[] names = { "ebony", "wenge", "rosewood", "walnut", "fume", "mahogany", "teak", "cherry", "oak", "ash", "maple", "holly", "padauk", "padauk_l", "padauk_d", "green", "green_d", "green_l", "blue", "blue_d", "blue_l", "satin" };
        static readonly int[] colors = { 0x2a1c16, 0x432a1c, 0x5c2e1f, 0x6d4427, 0x80573a, 0x8d4524, 0xa86c33, 0xb9703d, 0xc2955a, 0xd8b987, 0xecd3a0, 0xfbeccb, 0xd1501c, 0xee7a34, 0x8d2f12, 0x33503f, 0x20372d, 0x6f9070, 0x2f4c5f, 0x1d323f, 0x6f94a0, 0xf3cf7c };

        /// <summary>Dark, middle, light, in the flashlight. After "|" what it is with the lamps on, if that isn't one step paler.</summary>
        static readonly string[] made =
        {
            "wenge rosewood rosewood oak", "ebony ebony wenge oak", "green_d green_d green ash", "ebony wenge walnut maple", "walnut fume teak maple", "blue_d blue blue blue_l", "oak ash satin holly", "green_l green_l green_l green_l", "holly holly holly holly", "oak oak ash holly",
            "wenge walnut fume ash", "padauk_d padauk_d mahogany padauk_l | padauk_d padauk padauk", "oak oak oak ash", "padauk padauk_l padauk_l padauk_l | padauk_l padauk_l padauk_l", "satin satin satin holly", "ebony ebony ebony wenge", "ebony ebony ebony ebony", "holly holly holly holly", "ebony ebony ebony ebony", "maple holly holly holly", "wenge wenge wenge walnut", "fume fume oak oak",
            "wenge walnut fume satin", "ebony wenge walnut oak", "fume oak ash holly", "blue_d blue blue blue_l", "walnut mahogany mahogany cherry", "green_d green green green_l", "mahogany cherry cherry padauk_l", "fume oak ash holly", "fume teak oak holly", "mahogany mahogany cherry satin", "ash ash maple holly",
            "blue_d blue_d blue blue_l", "wenge mahogany mahogany cherry", "walnut fume fume holly", "green_d green green_l green_l", "green_d green green ash", "mahogany mahogany cherry satin", "green_d green green_l green_l", "maple maple holly holly", "oak oak ash holly",
            "blue_d blue blue_l blue_l", "ebony blue_d blue blue_l", "ebony ebony wenge walnut", "cherry oak ash maple", "ebony ebony wenge walnut", "fume oak ash maple", "holly holly holly holly", "wenge walnut fume oak", "oak ash maple holly", "ebony wenge walnut oak", "ash maple holly holly", "mahogany mahogany mahogany cherry", "green_d green green green_l", "oak oak oak maple", "blue blue blue blue_l",
            // From here on only the shader asks: four blocks of the floor, two sheets each of wall and of wallpaper, and the night outside
            "wenge wenge wenge oak | teak teak teak", "rosewood rosewood rosewood ash | cherry cherry cherry", "walnut walnut walnut maple | oak oak oak", "rosewood rosewood rosewood ash | teak teak teak",
            "wenge wenge wenge oak | fume fume fume", "ebony ebony ebony ash | walnut walnut walnut", "green_d green_d green_d ash | green green green", "green green green maple | green_l green_l green_l", "holly holly holly holly | maple maple maple",
        };

        static string Paler(string wood)
        {
            switch (wood)
            {
                case "ebony": return "walnut"; case "wenge": return "fume"; case "rosewood": return "cherry"; case "walnut": return "cherry"; case "fume": return "oak"; case "mahogany": return "cherry"; case "teak": return "oak"; case "cherry": return "oak";
                case "oak": return "ash"; case "ash": return "maple"; case "maple": return "holly"; case "padauk_d": return "padauk"; case "padauk": return "padauk_l"; case "green_d": return "green"; case "green": return "green_l"; case "blue_d": return "blue"; case "blue": return "blue_l"; default: return wood;
            }
        }

        static Color32 Of(string wood)
        {
            int c = 0xff00ff;
            for (int i = 0; i < names.Length; i++) if (names[i] == wood) c = colors[i];
            bool pale = wood == "maple" || wood == "holly" || wood == "satin" || wood == "ash"; // their grain is faint
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)(pale ? 90 : 155));
        }

        /// <summary>One dot for every wood: 128 across, 16 up. Rows 0 to 2 by night, 3 in the flashlight, 4 to 6 seen through its light, 8 to 10 with the lamps on.</summary>
        public static Texture2D Table()
        {
            var px = new Color32[128 * 16];
            for (int i = 0; i < made.Length; i++)
            {
                var halves = made[i].Split('|');
                var w = halves[0].Trim().Split(' ');
                var on = halves.Length > 1 ? halves[1].Trim().Split(' ') : null;
                for (int k = 0; k < 4; k++) px[i + 128 * k] = Of(w[k]);
                for (int k = 0; k < 3; k++) { px[i + 128 * (4 + k)] = Of(Paler(w[k])); px[i + 128 * (8 + k)] = Of(on != null ? on[k] : Paler(w[k])); }
                px[i + 128 * 7] = Of(w[3]); px[i + 128 * 11] = Of(w[3]);
            }
            var t = new Texture2D(128, 16, TextureFormat.RGBA32, false, true) { name = "Woods", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(false);
            return t;
        }
    }
}
