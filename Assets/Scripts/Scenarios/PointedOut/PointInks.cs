using System.Threading.Tasks;
using Pointed.Sim;
using UnityEngine;

namespace Pointed
{
    /// <summary>The colours as Unity wants them, the table that finds the nearest one, and the small pictures for the HUD.</summary>
    public static class PointInks
    {
        const int N = 40;
        static Texture2D row, table, arrow, cursor;
        static Task<Color32[]> work;

        public static Color32 Of(int ink) { int h = Hue.Hex[ink]; return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        /// <summary>Starts working out the table, on another thread.</summary>
        public static void Prepare() => work = work ?? Task.Run(Nearest);

        static Texture2D New(int w, int h, bool linear) => new Texture2D(w, h, TextureFormat.RGBA32, false, linear) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };

        /// <summary>All of them in a row.</summary>
        public static Texture2D Row
        {
            get
            {
                if (row != null) return row;
                row = New(64, 1, true);
                var c = new Color32[64];
                for (int i = 0; i < c.Length; i++) c[i] = Of(Mathf.Min(i, Hue.Hex.Length - 1));
                row.SetPixels32(c); row.Apply(false);
                return row;
            }
        }

        /// <summary>40 x 40 x 40 colours, each already the nearest of the 55: red across, green up, and a square for every blue.</summary>
        public static Texture2D Table
        {
            get
            {
                if (table != null) return table;
                Prepare();
                table = New(N * N, N, true);
                table.SetPixels32(work.Result); table.Apply(false);
                return table;
            }
        }

        static Vector3 Lab(float r, float g, float b)
        {
            float F(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            float C(float v) => Mathf.Pow(v, 1f / 3f);
            r = F(r); g = F(g); b = F(b);
            float l = C(0.4122f * r + 0.5363f * g + 0.0815f * b), m = C(0.2119f * r + 0.6807f * g + 0.1074f * b), s = C(0.0883f * r + 0.2817f * g + 0.63f * b);
            return new Vector3(0.2105f * l + 0.7936f * m - 0.0041f * s, 1.978f * l - 2.4286f * m + 0.4506f * s, 0.0259f * l + 0.7828f * m - 0.8087f * s);
        }

        static Color32[] Nearest()
        {
            var labs = new Vector3[Hue.Hex.Length];
            for (int i = 0; i < labs.Length; i++) { var c = Of(i); labs[i] = Lab(c.r / 255f, c.g / 255f, c.b / 255f); }
            var all = new Color32[N * N * N];
            for (int g = 0; g < N; g++)
                for (int b = 0; b < N; b++)
                    for (int r = 0; r < N; r++)
                    {
                        var c = Lab(r / (N - 1f), g / (N - 1f), b / (N - 1f));
                        int best = 0;
                        float least = 9f;
                        for (int i = 0; i < labs.Length; i++)
                        {
                            var d = c - labs[i];
                            float far = d.x * d.x * 1.1f + (d.y * d.y + d.z * d.z) * 1.6f;
                            if (far < least) { least = far; best = i; }
                        }
                        all[r + b * N + g * N * N] = Of(best);
                    }
            return all;
        }

        /// <summary>Where the pointer has cubes, its tip at the bottom.</summary>
        public static Texture2D Arrow
        {
            get
            {
                if (arrow != null) return arrow;
                arrow = New(HallShape.ArrowWide, HallShape.ArrowHigh, true);
                for (int j = 0; j < HallShape.ArrowHigh; j++) for (int i = 0; i < HallShape.ArrowWide; i++) arrow.SetPixel(i, j, HallShape.Dot(i, j) == ' ' ? Color.clear : Color.white);
                arrow.Apply(false);
                return arrow;
            }
        }

        /// <summary>The seeker's cursor, for the HUD.</summary>
        public static Texture2D Cursor
        {
            get
            {
                if (cursor != null) return cursor;
                cursor = New(HallShape.ArrowWide, HallShape.ArrowHigh, false);
                for (int j = 0; j < HallShape.ArrowHigh; j++) for (int i = 0; i < HallShape.ArrowWide; i++) { char c = HallShape.Dot(i, j); cursor.SetPixel(i, HallShape.ArrowHigh - 1 - j, c == ' ' ? Color.clear : (Color)Of(c == 'o' ? Hue.White : Hue.Black)); }
                cursor.Apply(false);
                return cursor;
            }
        }
    }
}
