using UnityEngine;

namespace Siege.Sim
{
    /// <summary>
    /// The battlefield, seen from the side: x to the right, y up, in metres. Each side has a plot of flat land with a grid
    /// on it that the castle snaps to. Columns count from the back of the plot towards the enemy, rows from the ground up.
    /// </summary>
    public static class Field
    {
        public const float Cell = 3f;
        /// <summary>How many cells wide and high a castle may be.</summary>
        public const int Columns = 8, Rows = 10;
        /// <summary>From the middle of the field to the front and the back of each plot, and to where the world ends.</summary>
        public const float Front = 21f, Back = Front + Columns * Cell, Edge = 60f;
        /// <summary>Where each side's troops come out of their tent.</summary>
        public const float Camp = 17.5f;
        public const int Kinds = 4;

        static readonly string[] names = { "Greenfields", "The Ridge", "The Gorge", "Winter Hills" };
        public static string Name(int kind) => names[kind];

        /// <summary>1 for the side on the left, which fires to the right.</summary>
        public static int Way(int side) => side == 0 ? 1 : -1;
        public static float X(int side, float column) => -Way(side) * (Back - column * Cell);
        /// <summary>The other way round.</summary>
        public static float Column(int side, float x) => (Back + Way(side) * x) / Cell;
        public static Vector2 Spot(int side, int column, int row) => new Vector2(X(side, column), row * Cell);

        /// <summary>Height of the ground, the same on both sides.</summary>
        public static float Ground(int kind, float x)
        {
            x = Mathf.Abs(x);
            float middle = Mathf.SmoothStep(1f, 0f, x / (Front - 5f));
            switch (kind)
            {
                case 1: return 8.5f * middle;
                case 2: return -6.5f * middle;
                case 3: return 5f * Mathf.Exp(-(x - 8.5f) * (x - 8.5f) / 14f);
                default: return 1.6f * middle * (0.6f + 0.4f * Mathf.Cos(x * 0.9f));
            }
        }
    }
}
