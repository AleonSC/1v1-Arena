using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>Smooth random numbers over the plane, the same every time.</summary>
    static class Relief
    {
        public static float Hash(int x, int y, int seed = 0)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
        }

        public static float Value(float x, float y, int seed = 0)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10);
            fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy, seed), Hash(ix + 1, iy, seed), fx), Mathf.Lerp(Hash(ix, iy + 1, seed), Hash(ix + 1, iy + 1, seed), fx), fy);
        }

        /// <summary>Layers of it, 0 to 1.</summary>
        public static float Sum(float x, float y, int layers, int seed = 0)
        {
            float sum = 0, weight = 0.5f, total = 0;
            for (int i = 0; i < layers; i++, weight *= 0.5f)
            {
                sum += Value(x, y, seed + i) * weight;
                total += weight;
                (x, y) = (x * 1.62f + y * 1.18f, y * 1.62f - x * 1.18f);
            }
            return sum / total;
        }

        /// <summary>The same with sharp crests, like a mountain range.</summary>
        public static float Ridges(float x, float y, int layers, int seed = 0)
        {
            float sum = 0, weight = 0.5f, total = 0, last = 1;
            for (int i = 0; i < layers; i++, weight *= 0.5f)
            {
                float v = 1 - Mathf.Abs(Value(x, y, seed + i) * 2 - 1);
                v *= v;
                sum += v * weight * last;
                total += weight;
                last = Mathf.Clamp01(v * 1.4f);
                (x, y) = (x * 1.62f + y * 1.18f, y * 1.62f - x * 1.18f);
            }
            return sum / total;
        }
    }
}
