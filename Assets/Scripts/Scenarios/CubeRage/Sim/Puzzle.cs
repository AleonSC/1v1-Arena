using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>
    /// The cube itself. Its six middles are screwed to the core and never come off. Everything else can: 8 corners and 12 edges.
    /// Piece n belongs in slot n. Seen from the player before it is turned: x is right, y is up, z is away from them.
    ///
    /// A piece has 3 or 2 stickers in a fixed order, the same way round for all corners. In a slot, its twist says which of them
    /// goes where: sticker k is on the slot's face (k + twist). So a piece is right only in its own slot with twist 0.
    /// </summary>
    public static class Puzzle
    {
        public const int Corners = 8, Pieces = 20, Faces = 6;

        /// <summary>Which way each face looks. A face is its colour, too: red, orange, white, yellow, blue, green.</summary>
        public static readonly Vector3Int[] Ways =
        {
            new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
        };
        /// <summary>The faces a slot is on, in the order its stickers are counted.</summary>
        public static readonly int[][] On = new int[Pieces][];
        /// <summary>Where a slot is, each -1 to 1.</summary>
        public static readonly Vector3[] Cells = new Vector3[Pieces];
        static readonly Quaternion[] turns = new Quaternion[Pieces * 3];

        public static int Kinds(int n) => n < Corners ? 3 : 2;
        public static bool Alike(int a, int b) => a < Corners == b < Corners;
        public static Vector3 Way(int face) { var w = Ways[face]; return new Vector3(w.x, w.y, w.z); }

        static Puzzle()
        {
            int n = 0;
            for (int i = 0; i < 8; i++)
            {
                int x = i & 1, y = 2 + (i >> 1 & 1), z = 4 + (i >> 2 & 1);
                bool odd = (x + (y - 2) + (z - 4)) % 2 == 1; // a mirror image: counted the other way round, so that every corner fits everywhere
                On[n++] = odd ? new[] { x, z, y } : new[] { x, y, z };
            }
            for (int a = 0; a < Faces; a++) for (int b = a + 1; b < Faces; b++) if (a / 2 != b / 2) On[n++] = new[] { a, b };
            for (n = 0; n < Pieces; n++)
            {
                foreach (int f in On[n]) Cells[n] += Way(f);
                for (int t = 0; t < Kinds(n); t++) turns[n * 3 + t] = Turned(n, t);
            }
            showCorner = Slot(Red, White, Green);
            showEdge = Slot(White, Green);
            Facing = Everyway();
        }

        /// <summary>
        /// How a piece lies in a slot. All corners share a model with its stickers on +x, +y and +z, all edges one with +x and +y.
        /// </summary>
        public static Quaternion Turn(int slot, int twist) => turns[slot * 3 + twist];

        static Quaternion Turned(int slot, int twist)
        {
            var on = On[slot];
            Vector3 x = Way(on[twist % on.Length]), y = Way(on[(1 + twist) % on.Length]), z = Vector3.Cross(x, y);
            return Q.Look(z, y);
        }

        /// <summary>The colour that shows on a face of a slot with this piece in it.</summary>
        public static int Shows(int piece, int twist, int slot, int face)
        {
            var on = On[slot];
            for (int k = 0; k < on.Length; k++) if (on[(k + twist) % on.Length] == face) return On[piece][k];
            return -1;
        }

        /// <summary>A slot by the faces it is on.</summary>
        public static int Slot(params int[] faces)
        {
            for (int n = 0; n < Pieces; n++)
            {
                if (On[n].Length != faces.Length) continue;
                bool all = true;
                foreach (int f in faces) all &= System.Array.IndexOf(On[n], f) >= 0;
                if (all) return n;
            }
            return -1;
        }

        public const int Red = 0, Orange = 1, White = 2, Yellow = 3, Blue = 4, Green = 5;
        static readonly int showCorner, showEdge;

        /// <summary>On the table or in the hand every sticker can be seen: one on top, the others towards the player. yaw: turned a bit off that, in degrees.</summary>
        public static Quaternion Rest(int piece, int twist, float yaw) =>
            Q.Axis(yaw + (piece < Corners ? 45f : 0f), 0f, 1f, 0f) * Turn(piece < Corners ? showCorner : showEdge, twist);

        // ---------------------------------------------------------------- turning the whole cube

        public const int Views = 24;
        /// <summary>Every way the cube can face, and which one each push leads to: left, right, up, down.</summary>
        public static readonly Quaternion[] Facing;
        static readonly int[,] next = new int[Views, 4];

        public enum Push { Left, Right, Up, Down }
        public static int Pushed(int view, Push way) => next[view, (int)way];

        static Quaternion[] Everyway()
        {
            var push = new[] { Q.Axis(90f, 0f, 1f, 0f), Q.Axis(-90f, 0f, 1f, 0f), Q.Axis(90f, 1f, 0f, 0f), Q.Axis(-90f, 1f, 0f, 0f) };
            var all = new List<Quaternion> { new Quaternion(0f, 0f, 0f, 1f) };
            for (int i = 0; i < all.Count; i++)
                for (int k = 0; k < 4; k++)
                {
                    var q = push[k] * all[i];
                    int at = all.FindIndex(o => Mathf.Abs(o.x * q.x + o.y * q.y + o.z * q.z + o.w * q.w) > 0.99f);
                    if (at < 0) { at = all.Count; all.Add(q); }
                    next[i, k] = at;
                }
            return all.ToArray();
        }

        /// <summary>They hold it a little askew, so that three sides show at once.</summary>
        public static readonly Quaternion Askew = Q.Axis(12f, 1f, 0f, 0f) * Q.Axis(33f, 0f, 1f, 0f);
        /// <summary>The cube in the player's own frame, facing one of the ways it can.</summary>
        public static Quaternion Held(int view) => Askew * Facing[view];
    }
}
