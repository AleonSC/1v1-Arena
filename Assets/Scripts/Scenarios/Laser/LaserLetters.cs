using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Laser
{
    /// <summary>Letters made of strokes: the Hershey simplex font (A. V. Hershey, U.S. National Bureau of Standards). Capitals only, 21 units tall.</summary>
    public static class LaserLetters
    {
        /// <summary>The letter, how wide it is, and its strokes: x and y by turns, y downwards from the top.</summary>
        static readonly string[] Drawn =
        {
            " 14",
            "!10|5 0 5 14|5 19 4 20 5 21 6 20 5 19",
            "+26|13 3 13 21|4 12 22 12",
            "-26|4 12 22 12",
            ".8|4 16 3 17 4 18 5 17 4 16",
            ",8|5 17 4 18 3 17 4 16 5 17 5 19 3 21",
            ":8|4 9 3 10 4 11 5 10 4 9|4 16 3 17 4 18 5 17 4 16",
            "'10|5 2 4 1 5 0 6 1 6 3 5 5 4 6",
            "?18|3 5 3 4 4 2 5 1 7 0 11 0 13 1 14 2 15 4 15 6 14 8 13 9 9 11 9 14|9 19 8 20 9 21 10 20 9 19",
            "/22|20 -4 2 28",
            "020|9 0 6 1 4 4 3 9 3 12 4 17 6 20 9 21 11 21 14 20 16 17 17 12 17 9 16 4 14 1 11 0 9 0",
            "120|6 4 8 3 11 0 11 21",
            "220|4 5 4 4 5 2 6 1 8 0 12 0 14 1 15 2 16 4 16 6 15 8 13 11 3 21 17 21",
            "320|5 0 16 0 10 8 13 8 15 9 16 10 17 13 17 15 16 18 14 20 11 21 8 21 5 20 4 19 3 17",
            "420|13 0 3 14 18 14|13 0 13 21",
            "520|15 0 5 0 4 9 5 8 8 7 11 7 14 8 16 10 17 13 17 15 16 18 14 20 11 21 8 21 5 20 4 19 3 17",
            "620|16 3 15 1 12 0 10 0 7 1 5 4 4 9 4 14 5 18 7 20 10 21 11 21 14 20 16 18 17 15 17 14 16 11 14 9 11 8 10 8 7 9 5 11 4 14",
            "720|17 0 7 21|3 0 17 0",
            "820|8 0 5 1 4 3 4 5 5 7 7 8 11 9 14 10 16 12 17 14 17 17 16 19 15 20 12 21 8 21 5 20 4 19 3 17 3 14 4 12 6 10 9 9 13 8 15 7 16 5 16 3 15 1 12 0 8 0",
            "920|16 7 15 10 13 12 10 13 9 13 6 12 4 10 3 7 3 6 4 3 6 1 9 0 10 0 13 1 15 3 16 7 16 12 15 17 13 20 10 21 8 21 5 20 4 18",
            "A18|9 0 1 21|9 0 17 21|4 14 14 14",
            "B21|4 0 4 21|4 0 13 0 16 1 17 2 18 4 18 6 17 8 16 9 13 10|4 10 13 10 16 11 17 12 18 14 18 17 17 19 16 20 13 21 4 21",
            "C21|18 5 17 3 15 1 13 0 9 0 7 1 5 3 4 5 3 8 3 13 4 16 5 18 7 20 9 21 13 21 15 20 17 18 18 16",
            "D21|4 0 4 21|4 0 11 0 14 1 16 3 17 5 18 8 18 13 17 16 16 18 14 20 11 21 4 21",
            "E19|4 0 4 21|4 0 17 0|4 10 12 10|4 21 17 21",
            "F18|4 0 4 21|4 0 17 0|4 10 12 10",
            "G21|18 5 17 3 15 1 13 0 9 0 7 1 5 3 4 5 3 8 3 13 4 16 5 18 7 20 9 21 13 21 15 20 17 18 18 16 18 13|13 13 18 13",
            "H22|4 0 4 21|18 0 18 21|4 10 18 10",
            "I8|4 0 4 21",
            "J16|12 0 12 16 11 19 10 20 8 21 6 21 4 20 3 19 2 16 2 14",
            "K21|4 0 4 21|18 0 4 14|9 9 18 21",
            "L17|4 0 4 21 16 21",
            "M24|4 0 4 21|4 0 12 21|20 0 12 21|20 0 20 21",
            "N22|4 0 4 21|4 0 18 21|18 0 18 21",
            "O22|9 0 7 1 5 3 4 5 3 8 3 13 4 16 5 18 7 20 9 21 13 21 15 20 17 18 18 16 19 13 19 8 18 5 17 3 15 1 13 0 9 0",
            "P21|4 0 4 21|4 0 13 0 16 1 17 2 18 4 18 7 17 9 16 10 13 11 4 11",
            "Q22|9 0 7 1 5 3 4 5 3 8 3 13 4 16 5 18 7 20 9 21 13 21 15 20 17 18 18 16 19 13 19 8 18 5 17 3 15 1 13 0 9 0|12 17 18 23",
            "R21|4 0 4 21|4 0 13 0 16 1 17 2 18 4 18 6 17 8 16 9 13 10 4 10|11 10 18 21",
            "S20|17 3 15 1 12 0 8 0 5 1 3 3 3 5 4 7 5 8 7 9 13 11 15 12 16 13 17 15 17 18 15 20 12 21 8 21 5 20 3 18",
            "T16|8 0 8 21|1 0 15 0",
            "U22|4 0 4 15 5 18 7 20 10 21 12 21 15 20 17 18 18 15 18 0",
            "V18|1 0 9 21|17 0 9 21",
            "W24|2 0 7 21|12 0 7 21|12 0 17 21|22 0 17 21",
            "X20|3 0 17 21|17 0 3 21",
            "Y18|1 0 9 10 9 21|17 0 9 10",
            "Z20|17 0 3 21|3 0 17 0|3 21 17 21",
            "%24|21 0 3 21|8 0 10 2 10 4 9 6 7 7 5 7 3 5 3 3 4 1 6 0 8 0 10 1 13 2 16 2 19 1 21 0|17 14 15 15 14 17 14 19 16 21 18 21 20 20 21 18 21 16 19 14 17 14",
        };

        sealed class Letter { public float Wide; public float[][] Strokes; }
        static readonly Dictionary<char, Letter> letters = new Dictionary<char, Letter>();

        static LaserLetters()
        {
            foreach (string s in Drawn)
            {
                var parts = s.Substring(1).Split('|');
                var l = new Letter { Wide = float.Parse(parts[0], CultureInfo.InvariantCulture), Strokes = new float[parts.Length - 1][] };
                for (int i = 1; i < parts.Length; i++) l.Strokes[i - 1] = System.Array.ConvertAll(parts[i].Split(' '), n => float.Parse(n, CultureInfo.InvariantCulture));
                letters[s[0]] = l;
            }
        }

        static Letter Of(char c) => letters.TryGetValue(c, out var l) ? l : letters[' '];

        public static float Wide(string text, float high)
        {
            float w = 0f;
            foreach (char c in text) w += Of(c).Wide;
            return w * high / 21f;
        }

        /// <param name="anchor">Where x is in it: 0 at its left, 1 at its right.</param>
        public static void Write(LaserPen pen, string text, float x, float y, float high, Color c, float anchor = 0f, float much = 1f, float wide = 1.9f)
        {
            float k = high / 21f;
            x -= Wide(text, high) * anchor;
            foreach (char q in text)
            {
                var l = Of(q);
                foreach (var s in l.Strokes) for (int j = 0; j + 3 < s.Length; j += 2) pen.Line(new Vector3(x + s[j] * k, y + s[j + 1] * k), new Vector3(x + s[j + 2] * k, y + s[j + 3] * k), c, much, wide);
                x += l.Wide * k;
            }
        }
    }
}
