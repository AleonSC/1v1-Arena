using UnityEngine;

namespace Rip.Sim
{
    /// <summary>The stadium: a round dish with a wall, and three gaps in it to fall out of. Art/Ripcord/dish.py has the same numbers.</summary>
    public static class Dish
    {
        /// <summary>From the middle to the wall, and how high that stands above the floor next to it.</summary>
        public const float Wall = 4.3f, WallHigh = 0.5f;
        const float Bowl = 0.055f, Steep = 3.15f, Steeper = 0.34f;

        /// <summary>Where the gaps are, in degrees round from +x: one at the back, two in front, so that neither side has more of them.</summary>
        public static readonly float[] Gaps = { 90f, 210f, 330f };
        public const float GapHalf = 16f;

        public static float Height(float r)
        {
            float up = Mathf.Max(0f, r - Steep);
            return Bowl * r * r + Steeper * up * up;
        }

        public static float Slope(float r) => 2f * Bowl * r + 2f * Steeper * Mathf.Max(0f, r - Steep);

        /// <summary>Whether something half this wide fits through the wall here.</summary>
        public static bool Open(Vector2 at, float half)
        {
            float turn = Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg;
            foreach (float g in Gaps)
                if (Mathf.Abs(Mathf.DeltaAngle(turn, g)) < GapHalf - Mathf.Asin(Mathf.Clamp01(half / Wall)) * Mathf.Rad2Deg) return true;
            return false;
        }
    }
}
