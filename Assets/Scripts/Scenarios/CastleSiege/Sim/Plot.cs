using System;
using System.Collections.Generic;

namespace Siege.Sim
{
    /// <summary>Why something can't be built there.</summary>
    public enum Trouble : byte { None, NoGold, NoFooting, Outside, Taken, Braced, NoFloor, TooMany, Nothing, Truce, NotReady, Crowded }

    /// <summary>One wall that is going to be built, between two neighbouring points of the grid.</summary>
    public struct Piece
    {
        public int C0, R0, C1, R1;
        /// <summary>There is a timber one already.</summary>
        public bool Upgrade;
    }

    /// <summary>
    /// What stands where in one castle, by its place on the grid. Made from the game itself or, for the online joiner, from
    /// what the host sent, so both check a plan against the same rules.
    /// </summary>
    public sealed class Plot
    {
        const int W = Field.Columns + 1, H = Field.Rows + 1;
        /// <summary>Walls start at a point and run right, up, or slanting right-up or left-up.</summary>
        static readonly int[] Dx = { 1, 0, 1, -1 }, Dy = { 0, 1, 1, 1 };

        public struct Wall { public bool There; public Stuff Stuff; public float Health; public int Id; }

        readonly Wall[] walls = new Wall[W * H * 4];
        readonly bool[] joints = new bool[W * H];
        readonly int[] machines = new int[W * H]; // kind + 1, standing on the floor that starts here
        readonly int[] count = new int[16];
        public float Gold;

        static int Spot(int c, int r) => c + r * W;
        static bool Inside(int c, int r) => c >= 0 && c < W && r >= 0 && r < H;

        public void Clear()
        {
            Array.Clear(walls, 0, walls.Length); Array.Clear(joints, 0, joints.Length);
            Array.Clear(machines, 0, machines.Length); Array.Clear(count, 0, count.Length);
        }

        static int Index(int c0, int r0, int c1, int r1)
        {
            if (r1 < r0 || r1 == r0 && c1 < c0) { (c0, c1) = (c1, c0); (r0, r1) = (r1, r0); }
            for (int d = 0; d < 4; d++) if (c0 + Dx[d] == c1 && r0 + Dy[d] == r1) return Spot(c0, r0) * 4 + d;
            return -1;
        }

        public void Put(int c0, int r0, int c1, int r1, Wall w)
        {
            if (!Inside(c0, r0) || !Inside(c1, r1)) return;
            int i = Index(c0, r0, c1, r1);
            if (i < 0) return;
            w.There = true;
            walls[i] = w;
            joints[Spot(c0, r0)] = joints[Spot(c1, r1)] = true;
        }

        public void Put(Kind k, int c, int r) { count[(int)k]++; if (c >= 0 && c < W && r >= 0 && r < H) machines[Spot(c, r)] = (int)k + 1; }

        public Wall At(int c0, int r0, int c1, int r1)
        {
            int i = Inside(c0, r0) && Inside(c1, r1) ? Index(c0, r0, c1, r1) : -1;
            return i < 0 ? default : walls[i];
        }
        public bool Joint(int c, int r) => Inside(c, r) && joints[Spot(c, r)];
        /// <summary>Somewhere a new wall may start: the ground or a joint.</summary>
        public bool Footing(int c, int r) => Inside(c, r) && (r == 0 || joints[Spot(c, r)]);
        /// <summary>The cell from this column to the next has something to stand on: the ground, or a floor.</summary>
        public bool Floor(int c, int r) => c >= 0 && c < Field.Columns && r >= 0 && r < H && (r == 0 || At(c, r, c + 1, r).There);
        public int MachineAt(int c, int r) => Inside(c, r) ? machines[Spot(c, r)] - 1 : -1;
        public bool Brace(int c, int r) => At(c, r, c + 1, r + 1).There || At(c + 1, r, c, r + 1).There;
        public int Count(Kind k) => count[(int)k];

        // ---------------------------------------------------------------- plans

        /// <summary>
        /// Splits a drag from one point of the grid towards another into walls: along whichever of the eight directions is
        /// closest, as far as it goes. What stands there already is skipped.
        /// </summary>
        public Trouble Plan(int c0, int r0, int c1, int r1, Stuff stuff, List<Piece> into, out int price)
        {
            into.Clear();
            price = 0;
            int dc = c1 - c0, dr = r1 - r0;
            if (dc == 0 && dr == 0) return Trouble.Nothing;
            int ac = Math.Abs(dc), ar = Math.Abs(dr), sc = Math.Sign(dc), sr = Math.Sign(dr), steps = Math.Max(ac, ar);
            if (ac > ar * 2) { sr = 0; steps = ac; }
            else if (ar > ac * 2) { sc = 0; steps = ar; }
            else steps = (ac + ar + 1) / 2;

            // It has to hang on to something: from here on, or from the far end back.
            bool footing = Footing(c0, r0);
            var trouble = Trouble.None;
            int c = c0, r = r0;
            for (int i = 0; i < steps; i++, c += sc, r += sr)
            {
                int c2 = c + sc, r2 = r + sr;
                if (!Inside(c2, r2)) { if (into.Count == 0) trouble = Trouble.Outside; break; }
                footing |= Footing(c2, r2);
                if (r == 0 && r2 == 0) continue; // the ground is a floor already
                var there = At(c, r, c2, r2);
                if (there.There && (there.Stuff == stuff || stuff == Stuff.Timber)) continue;
                if (sc != 0 && sr != 0 && MachineAt(Math.Min(c, c2), Math.Min(r, r2)) >= 0) { trouble = Trouble.Braced; break; }
                into.Add(new Piece { C0 = c, R0 = r, C1 = c2, R1 = r2, Upgrade = there.There });
                price += Price(stuff, sc != 0 && sr != 0, there.There);
            }
            if (into.Count == 0) return trouble != Trouble.None ? trouble : Trouble.Nothing;
            if (!footing) return Trouble.NoFooting;
            if (trouble != Trouble.None) return trouble;
            return price > Gold ? Trouble.NoGold : Trouble.None;
        }

        public static int Price(Stuff stuff, bool slanted, bool upgrade = false)
        {
            float length = Field.Cell * (slanted ? 1.41421f : 1f), price = Rules.Of(stuff).Price * length;
            if (upgrade) price -= Rules.Timber.Price * length * 0.6f;
            return (int)Math.Round(price);
        }

        /// <summary>Whether this can go on the floor of that cell.</summary>
        public Trouble Check(Kind kind, int c, int r)
        {
            var spec = Rules.Of(kind);
            if (c < 0 || c >= Field.Columns || r < 0 || r > Field.Rows) return Trouble.Outside;
            if (!Floor(c, r)) return Trouble.NoFloor;
            if (MachineAt(c, r) >= 0) return Trouble.Taken;
            if (Brace(c, r)) return Trouble.Braced;
            if (Count(kind) >= spec.Limit) return Trouble.TooMany;
            return spec.Price > Gold ? Trouble.NoGold : Trouble.None;
        }
    }

    /// <summary>
    /// Works out in advance whether a plan will hold, by building it on paper and letting it settle. Takes a few frames, so
    /// it can go on while the player is still dragging.
    /// </summary>
    public sealed class Engineer
    {
        const int Steps = 260;
        Truss paper;
        int left;
        readonly List<Beam> planned = new List<Beam>();

        /// <summary>The verdict is in.</summary>
        public bool Done => paper != null && left <= 0;
        /// <summary>The highest strain anywhere: above 1 something will break.</summary>
        public float Worst { get; private set; }

        public void Forget() { paper = null; Worst = 0f; }

        public void Begin(Plot plot, List<Piece> pieces, Stuff stuff, Kind? machine = null, int column = 0, int row = 0)
        {
            paper = new Truss(0) { Drag = 9f };
            left = Steps;
            planned.Clear();
            Node Joint(int c, int r) => paper.Find(c, r) ?? paper.Add(c, r, new UnityEngine.Vector2(c * Field.Cell, r * Field.Cell));
            void Build(int c0, int r0, int c1, int r1, Stuff s, float health)
            {
                var b = paper.Join(Joint(c0, r0), Joint(c1, r1), s, 0);
                b.Health = b.Full * health; b.Built = 1f;
            }
            for (int r = 0; r <= Field.Rows; r++)
                for (int c = 0; c <= Field.Columns; c++)
                    for (int d = 0; d < 4; d++)
                    {
                        int c2 = c + (d == 0 || d == 2 ? 1 : d == 3 ? -1 : 0), r2 = r + (d == 0 ? 0 : 1);
                        var w = plot.At(c, r, c2, r2);
                        if (w.There && !Replaced(pieces, c, r, c2, r2)) Build(c, r, c2, r2, w.Stuff, w.Health);
                    }
            if (pieces != null) foreach (var p in pieces) Build(p.C0, p.R0, p.C1, p.R1, stuff, 1f);
            void Load(Kind k, int c, int r)
            {
                Node a = paper.Find(c, r), b = paper.Find(c + 1, r);
                if (r == 0 || a == null || b == null) return;
                a.Load += Rules.Of(k).Mass / 2f; b.Load += Rules.Of(k).Mass / 2f;
            }
            for (int r = 1; r <= Field.Rows; r++)
                for (int c = 0; c < Field.Columns; c++)
                    if (plot.MachineAt(c, r) >= 0) Load((Kind)plot.MachineAt(c, r), c, r);
            if (machine.HasValue) Load(machine.Value, column, row);
            paper.Changed();
        }

        static bool Replaced(List<Piece> pieces, int c0, int r0, int c1, int r1)
        {
            if (pieces != null)
                foreach (var p in pieces)
                    if (p.Upgrade && (p.C0 == c0 && p.R0 == r0 && p.C1 == c1 && p.R1 == r1 || p.C0 == c1 && p.R0 == r1 && p.C1 == c0 && p.R1 == r0)) return true;
            return false;
        }

        public void Work(int steps)
        {
            if (paper == null) return;
            for (; steps > 0 && left > 0; steps--, left--) paper.Step();
            if (left > 0) return;
            Worst = 0f;
            foreach (var b in paper.Beams) Worst = Math.Max(Worst, b.Held ? b.Now : 9f);
        }
    }
}
