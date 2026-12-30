using UnityEngine;

namespace Tapes.Sim
{
    /// <summary>What a box is made up as. The rules don't care: see YardLook.cs.</summary>
    public enum Dress { None, School, Annex, Canopy, Machines, Terrace, Step, MuralA, MuralB, Planter, Trailer, Wheels, Container, Dumpster, Shed, Van, Barrier, Table }

    /// <summary>Something solid, straight along the yard.</summary>
    public readonly struct Box
    {
        public readonly Dress Dress;
        public readonly float X0, X1, Z0, Z1, Y0, Y1;
        /// <summary>The fence: nobody runs on that.</summary>
        public readonly bool Soft;

        public Box(Dress dress, float x0, float x1, float z0, float z1, float y0, float y1, bool soft = false) { Dress = dress; X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; Y0 = y0; Y1 = y1; Soft = soft; }

        public bool Hits(float x, float y, float z, float half, float tall) => x + half > X0 && x - half < X1 && z + half > Z0 && z - half < Z1 && y + tall > Y0 + 0.001f && y < Y1 - 0.001f;
        public Vector3 Middle => new Vector3((X0 + X1) * 0.5f, (Y0 + Y1) * 0.5f, (Z0 + Z1) * 0.5f);
        public Vector3 Size => new Vector3(X1 - X0, Y1 - Y0, Z1 - Z0);
    }

    /// <summary>The schoolyard: x to the right, z towards the school, the start at the near end.</summary>
    public static class Yard
    {
        public static readonly Box[] Boxes =
        {
            new Box(Dress.School, -30f, 30f, 18f, 26f, 0f, 9f),
            new Box(Dress.Annex, -24f, -12f, 10f, 18f, 0f, 3.4f),
            new Box(Dress.Canopy, -6f, 4f, 14.6f, 18f, 2.75f, 3f),
            new Box(Dress.Machines, 7.4f, 9.8f, 15.4f, 18f, 0f, 2.2f),
            new Box(Dress.Terrace, 13f, 24f, 2f, 18f, 0f, 1.4f),
            new Box(Dress.Step, 10.9f, 13f, 6f, 10f, 0f, 0.35f),
            new Box(Dress.Step, 11.6f, 13f, 6f, 10f, 0f, 0.7f),
            new Box(Dress.Step, 12.3f, 13f, 6f, 10f, 0f, 1.05f),
            new Box(Dress.MuralA, -5.2f, -4.8f, -6f, 3.5f, 0f, 3.6f),
            new Box(Dress.MuralB, -1.5f, -1.1f, 0.5f, 9.5f, 0f, 3.6f),
            new Box(Dress.Planter, 3f, 7.4f, -8.4f, -7.4f, 0f, 0.9f),
            new Box(Dress.Planter, 3f, 7.4f, -3.4f, -2.4f, 0f, 0.9f),
            new Box(Dress.Trailer, 2.4f, 11.4f, 1.4f, 4f, 1.05f, 3.5f),
            new Box(Dress.Wheels, 2.6f, 3.5f, 1.5f, 3.9f, 0f, 1.05f),
            new Box(Dress.Wheels, 9.8f, 11.2f, 1.5f, 3.9f, 0f, 1.05f),
            new Box(Dress.Container, -14.6f, -12.2f, -0.4f, 6f, 0f, 2.6f),
            new Box(Dress.Dumpster, -14.4f, -12.4f, -4.2f, -2.6f, 0f, 1.3f),
            new Box(Dress.Shed, 18.6f, 24f, -14f, -6.4f, 0f, 4.2f),
            new Box(Dress.Van, 18.8f, 21.4f, -3.6f, -0.2f, 0f, 2.3f),
            new Box(Dress.Barrier, -20.5f, -17.5f, -3f, -2.4f, 0f, 0.95f),
            new Box(Dress.Barrier, -20.5f, -17.5f, 2.6f, 3.2f, 0f, 0.95f),
            new Box(Dress.Table, 14f, 16.6f, 11.6f, 13f, 1.4f, 2.2f),
            // The fence, higher than it looks
            new Box(Dress.None, -25f, -24f, -19f, 27f, 0f, 12f, true),
            new Box(Dress.None, 24f, 25f, -19f, 27f, 0f, 12f, true),
            new Box(Dress.None, -25f, 25f, -19f, -18f, 0f, 12f, true),
        };

        /// <summary>To slide along: a bar on the ground, and the rail of the steps.</summary>
        public static readonly (Vector3 A, Vector3 B)[] Rails =
        {
            (new Vector3(-11.6f, 0.75f, -9.6f), new Vector3(-4.6f, 0.75f, -9.6f)),
            (new Vector3(13.4f, 2.25f, 5.6f), new Vector3(9.4f, 0.7f, 5.6f)),
        };

        /// <summary>Where every tape starts, looking at the school.</summary>
        public static readonly Vector3 Start = new Vector3(0f, 0f, -14.5f);
        /// <summary>Nobody gets further from the middle than this.</summary>
        public const float EndX = 23.7f, EndZ = 17.7f;

        /// <summary>The first box that somebody here would be inside of, or -1.</summary>
        public static int Hit(float x, float y, float z, float half, float tall)
        {
            for (int i = 0; i < Boxes.Length; i++) if (Boxes[i].Hits(x, y, z, half, tall)) return i;
            return -1;
        }

        public static bool Free(float x, float y, float z, float tall = Rules.Tall) => Hit(x, y, z, Rules.Half - 0.02f, tall) < 0;

        /// <summary>What somebody whose feet are at y would come down on.</summary>
        public static float Floor(float x, float z, float y)
        {
            float top = 0f;
            foreach (var b in Boxes) if (b.Y1 <= y + 0.05f && b.Y1 > top && b.Hits(x, b.Y1 - 0.01f, z, Rules.Half - 0.001f, 0.01f)) top = b.Y1;
            return top;
        }

        /// <summary>Which box somebody stands on, or -1 for the ground.</summary>
        public static int On(float x, float y, float z)
        {
            for (int i = 0; i < Boxes.Length; i++) if (Mathf.Abs(Boxes[i].Y1 - y) < 0.03f && Boxes[i].Hits(x, Boxes[i].Y1 - 0.02f, z, Rules.Half, 0.01f)) return i;
            return -1;
        }

        /// <summary>How much of the way from a to b nothing is in, 0 to 1.</summary>
        public static float Clear(Vector3 a, Vector3 b, float pad = 0.18f)
        {
            float best = 1f;
            foreach (var x in Boxes)
            {
                float t0 = 0f, t1 = 1f;
                if (!Between(a.x, b.x, x.X0 - pad, x.X1 + pad, ref t0, ref t1) || !Between(a.y, b.y, x.Y0 - pad, x.Y1 + pad, ref t0, ref t1) || !Between(a.z, b.z, x.Z0 - pad, x.Z1 + pad, ref t0, ref t1)) continue;
                if (t0 < t1) best = Mathf.Min(best, t0);
            }
            return best;
        }

        /// <summary>Narrows down which part of a line lies between two sides. False: none.</summary>
        public static bool Between(float from, float to, float low, float high, ref float t0, ref float t1)
        {
            float d = to - from;
            if (Mathf.Abs(d) < 1e-6f) return from >= low && from <= high;
            float u = (low - from) / d, v = (high - from) / d;
            t0 = Mathf.Max(t0, Mathf.Min(u, v)); t1 = Mathf.Min(t1, Mathf.Max(u, v));
            return t0 < t1;
        }
    }
}
