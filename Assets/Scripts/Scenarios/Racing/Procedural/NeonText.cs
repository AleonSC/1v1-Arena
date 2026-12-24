using System.Collections.Generic;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Words bent out of glass tube. Each letter is a few strokes on a grid 4 wide and 6 high.</summary>
    public static class NeonText
    {
        // Strokes are separated by spaces; each is a run of points, written as two digits: across, up.
        static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
        {
            ['A'] = "0004264440 0242", ['B'] = "00063645443303 3342413000", ['C'] = "4536160501103041", ['D'] = "00062644422000", ['E'] = "46060040 0333",
            ['F'] = "460600 0333", ['G'] = "45361605011030414323", ['H'] = "0006 4046 0343", ['I'] = "2026", ['J'] = "4641301001", ['K'] = "0006 460340",
            ['L'] = "060040", ['M'] = "0006234640", ['N'] = "00064046", ['O'] = "100105163645413010", ['P'] = "00063645443303", ['Q'] = "100105163645413010 2240",
            ['R'] = "00063645443303 2340", ['S'] = "453616050413334241301001", ['T'] = "0646 2620", ['U'] = "060110304146", ['V'] = "062046", ['W'] = "0610233046",
            ['X'] = "0046 0640", ['Y'] = "062346 2320", ['Z'] = "06460040", ['0'] = "100105163645413010 1135", ['1'] = "152620", ['2'] = "05163645440040",
            ['3'] = "05163645443313 334241301001", ['4'] = "30360242", ['5'] = "4606043443413000", ['6'] = "45361605011030414233 3303", ['7'] = "064610", ['8'] = "130405163645443313 1302011030414233",
            ['9'] = "01103041453616050413 1344", ['-'] = "1333", ['>'] = "0343 254321", ['<'] = "4303 250321", ['!'] = "2622 2120", ['.'] = "2021",
        };
        const float Advance = 5.6f;

        /// <param name="x">To the reader's right, one unit long.</param>
        /// <param name="height">Of the letters, in metres.</param>
        public static void Write(MeshData mesh, string text, Vector3 centre, Vector3 x, Vector3 y, float height, float tube, Color color, float glow, float seed = 0)
        {
            float unit = height / 6f, start = -(text.Length * Advance - (Advance - 4f)) * 0.5f;
            Vector3 out1 = Vector3.Cross(x, y).normalized; // away from the reader
            mesh.Light(color, glow, seed);
            for (int i = 0; i < text.Length; i++)
            {
                if (!Letters.TryGetValue(text[i], out string strokes)) continue;
                foreach (string raw in strokes.Split(' '))
                    for (int k = 0; k + 3 < raw.Length; k += 2)
                    {
                        Vector3 a = At(raw, k), b = At(raw, k + 2);
                        Tube(mesh, a, b, out1, tube);
                    }

                Vector3 At(string s, int k) => centre + x * ((start + i * Advance + s[k] - '0') * unit) + y * ((s[k + 1] - '0' - 3f) * unit);
            }
        }

        public static float Width(string text, float height) => (text.Length * Advance - 1.6f) * height / 6f;

        // A half-round tube: three faces towards the reader. Ends run on a little, so corners close.
        static void Tube(MeshData mesh, Vector3 a, Vector3 b, Vector3 back, float r)
        {
            Vector3 way = (b - a).normalized, side = Vector3.Cross(way, back).normalized * r;
            a -= way * r * 0.5f;
            b += way * r * 0.5f;
            Vector3 front = -back * r;
            mesh.Quad(a + side, a + side * 0.5f + front, b + side * 0.5f + front, b + side);
            mesh.Quad(a + side * 0.5f + front, a - side * 0.5f + front, b - side * 0.5f + front, b + side * 0.5f + front);
            mesh.Quad(a - side * 0.5f + front, a - side, b - side, b - side * 0.5f + front);
        }
    }
}
