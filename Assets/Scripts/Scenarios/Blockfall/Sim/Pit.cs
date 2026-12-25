using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fall.Sim
{
    /// <summary>
    /// Something on its way down: one of the seven pieces, or a single block that has lost its hold. Heights are in blocks,
    /// counted from the floor to its underside.
    /// </summary>
    public sealed class Body
    {
        public int Id;
        /// <summary>Which of the seven, or -1 for a loose block.</summary>
        public int Shape = -1;
        public int Way;
        public int X, Z;
        public float Y;
        /// <summary>What a loose block is: see Pit.Cells.</summary>
        public ushort Value;
        /// <summary>Who called it down, or -1. A called piece doesn't wait for the beat.</summary>
        public int Owner = -1;
        public bool Slam;

        /// <summary>Whom it is after (or -1), where it is heading, and whether it has made up its mind.</summary>
        public int Hunts = -1;
        public int GoalX, GoalZ;
        public bool Set;
        /// <summary>Loose blocks: how fast they are, in blocks a second.</summary>
        public float Speed;
        /// <summary>How far it moved in the last step (0 or less), and the height it will come to rest at.</summary>
        public float Moved, Land;
        /// <summary>It came to rest in this step.</summary>
        public bool Down;
        /// <summary>Called pieces: seconds until they start.</summary>
        public float Wait;

        static readonly int[] one = { 0 };
        public bool Loose => Shape < 0;
        public int Count => Loose ? 1 : 4;
        public Shapes.Pose Pose => Shapes.All[Shape][Way];
        public int[] Xs => Loose ? one : Pose.X;
        public int[] Ys => Loose ? one : Pose.Y;
        public int[] Zs => Loose ? one : Pose.Z;
        public int Color => Loose ? Value & Pit.ColorBits : Shape + 1;
    }

    /// <summary>
    /// What has come to rest, block by block. Whatever loses its hold takes everything over it along, so the height of each column
    /// nearly always says where things land. Only a piece that comes to rest on a taller neighbour can have something still
    /// falling underneath it: see Under.
    /// </summary>
    public sealed class Pit
    {
        public const int Wide = Rules.Wide, High = Rules.High, Size = Wide * Wide * High;
        /// <summary>The colour of a block: 1 to 7 for the pieces, 8 for old concrete. The next three bits: it hangs together with the one at x + 1, y + 1, z + 1.</summary>
        public const int ColorBits = 15, LinkX = 16, LinkY = 32, LinkZ = 64, Rubble = 8;

        public readonly ushort[] Cells = new ushort[Size];
        /// <summary>One more than the highest block of each column.</summary>
        public readonly int[] Top = new int[Wide * Wide];

        public static int At(int x, int y, int z) => (y * Wide + z) * Wide + x;
        public static bool Inside(int x, int z) => x >= 0 && z >= 0 && x < Wide && z < Wide;
        public static int Column(float metres) => Mathf.Clamp(Mathf.FloorToInt((metres + Rules.Half) / Rules.Cell), 0, Wide - 1);
        /// <summary>Metres to the near side of a column of blocks.</summary>
        public static float Side(int column) => column * Rules.Cell - Rules.Half;
        public static float Middle(int column) => (column + 0.5f) * Rules.Cell - Rules.Half;

        public bool Solid(int x, int y, int z) => y < 0 || !Inside(x, z) || y < High && Cells[At(x, y, z)] != 0;
        /// <summary>What something whose underside is at y will come down on in this column.</summary>
        public int Under(int column, float y)
        {
            int t = Top[column];
            if (t <= y + 0.5f) return t;
            for (t = Mathf.Max(0, Mathf.FloorToInt(y + 0.5f)); t > 0 && Cells[(t - 1) * Wide * Wide + column] == 0; t--) { }
            return t;
        }

        public int Highest { get { int most = 0; foreach (int t in Top) most = Math.Max(most, t); return most; } }

        public void Put(int x, int y, int z, int value)
        {
            if (y < 0 || y >= High || !Inside(x, z)) return;
            Cells[At(x, y, z)] = (ushort)value;
            Top[z * Wide + x] = Math.Max(Top[z * Wide + x], y + 1);
        }

        /// <summary>Takes a block out, and lets go of whatever it hung together with.</summary>
        public int Take(int x, int y, int z)
        {
            int i = At(x, y, z), was = Cells[i];
            Cells[i] = 0;
            if (x > 0) Cells[i - 1] &= 0xFFFF ^ LinkX;
            if (z > 0) Cells[i - Wide] &= 0xFFFF ^ LinkZ;
            if (y > 0) Cells[i - Wide * Wide] &= 0xFFFF ^ LinkY;
            int column = z * Wide + x;
            if (Top[column] == y + 1) { int t = y; while (t > 0 && Cells[At(x, t - 1, z)] == 0) t--; Top[column] = t; }
            return was & ColorBits;
        }

        public void Count()
        {
            for (int c = 0; c < Top.Length; c++) { int t = High; while (t > 0 && Cells[(t - 1) * Wide * Wide + c] == 0) t--; Top[c] = t; }
        }

        /// <summary>What block k of a piece is once it lies there: its colour, and which way it hangs together with the others.</summary>
        public static int Value(int shape, Shapes.Pose p, int k)
        {
            int v = shape + 1;
            for (int i = 0; i < 4; i++)
            {
                int x = p.X[i] - p.X[k], y = p.Y[i] - p.Y[k], z = p.Z[i] - p.Z[k];
                if (x == 1 && y == 0 && z == 0) v |= LinkX;
                if (x == 0 && y == 1 && z == 0) v |= LinkY;
                if (x == 0 && y == 0 && z == 1) v |= LinkZ;
            }
            return v;
        }

        /// <summary>Is a row full? along: 0 for one that runs along x, 1 for z.</summary>
        public bool Full(int along, int y, int at)
        {
            for (int i = 0; i < Wide; i++) if (Cells[along == 0 ? At(i, y, at) : At(at, y, i)] == 0) return false;
            return true;
        }

        static readonly Comparison<Body> byHeight = (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Id.CompareTo(b.Id);

        /// <summary>
        /// Works out where everything in the air will come to rest, lowest first, and leaves the bodies in that order. tops: how
        /// high each column will be by then.
        /// </summary>
        public void Foresee(List<Body> bodies, int[] tops)
        {
            Top.CopyTo(tops, 0);
            bodies.Sort(byHeight);
            foreach (var b in bodies)
            {
                int land = 0;
                for (int i = 0; i < b.Count; i++)
                {
                    int c = (b.Z + b.Zs[i]) * Wide + b.X + b.Xs[i];
                    float y = b.Y + b.Ys[i];
                    land = Math.Max(land, (tops[c] <= y + 0.5f ? tops[c] : Under(c, y)) - b.Ys[i]);
                }
                b.Land = Mathf.Min(land, b.Y);
                for (int i = 0; i < b.Count; i++)
                {
                    int c = (b.Z + b.Zs[i]) * Wide + b.X + b.Xs[i];
                    tops[c] = Math.Max(tops[c], land + b.Ys[i] + 1);
                }
            }
        }

        /// <summary>The height at which something comes to rest on columns this high.</summary>
        public static int Rest(int[] xs, int[] ys, int[] zs, int count, int x, int z, int[] tops)
        {
            int land = 0;
            for (int i = 0; i < count; i++) land = Math.Max(land, tops[(z + zs[i]) * Wide + x + xs[i]] - ys[i]);
            return land;
        }

        /// <summary>The first block along a line, stepping finely: its place, and the empty one just before it. False if there's only floor or wall.</summary>
        public bool Look(Vector3 from, Vector3 way, float far, out Vector3Int hit, out Vector3 end)
        {
            const float step = 0.05f;
            end = from;
            hit = default;
            for (float d = 0f; d < far; d += step)
            {
                var p = from + way * d;
                if (p.y <= 0f || Mathf.Abs(p.x) >= Rules.Half || Mathf.Abs(p.z) >= Rules.Half) return false;
                int x = Column(p.x), y = Mathf.FloorToInt(p.y / Rules.Cell), z = Column(p.z);
                if (Solid(x, y, z)) { hit = new Vector3Int(x, y, z); return true; }
                end = p;
            }
            return false;
        }
    }
}
