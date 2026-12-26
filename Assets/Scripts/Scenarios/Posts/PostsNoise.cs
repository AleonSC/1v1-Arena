using UnityEngine;

namespace Posts
{
    /// <summary>
    /// The one picture all the ink is made uneven with: clouds in red, the same but all of one size in green, and in blue something
    /// different in every pixel. It fits on to itself on all sides. PostsInk.cginc reads it.
    /// </summary>
    public static class PostsNoise
    {
        public const int Wide = 512;
        const int Cells = 8;

        public static byte[] Make()
        {
            var to = new byte[Wide * Wide * 4];
            var dice = new System.Random(20);
            // A grid of numbers for every size: each is twice as fine and half as strong
            var grids = new float[6][];
            for (int o = 0; o < 6; o++)
            {
                int n = o == 5 ? Cells : Cells << o;
                grids[o] = new float[n * n];
                for (int i = 0; i < grids[o].Length; i++) grids[o][i] = (float)dice.NextDouble();
            }
            for (int y = 0; y < Wide; y++)
                for (int x = 0; x < Wide; x++)
                {
                    float sum = 0f, much = 0.5f;
                    for (int o = 0; o < 5; o++, much *= 0.5f) sum += much * At(grids[o], Cells << o, x, y);
                    int k = (y * Wide + x) * 4;
                    to[k] = (byte)(sum * 255f);
                    to[k + 1] = (byte)(At(grids[5], Cells, x, y) * 255f);
                    to[k + 2] = (byte)dice.Next(256);
                    to[k + 3] = 255;
                }
            return to;
        }

        static float At(float[] grid, int n, int x, int y)
        {
            float u = (float)x * n / Wide, v = (float)y * n / Wide;
            int i = (int)u, j = (int)v, i2 = (i + 1) % n, j2 = (j + 1) % n;
            u -= i; v -= j;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(grid[j * n + i], grid[j * n + i2], u), Mathf.Lerp(grid[j2 * n + i], grid[j2 * n + i2], u), v);
        }
    }
}
