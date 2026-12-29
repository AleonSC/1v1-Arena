using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Wobbly Tower: pull a block out from lower down, put it on top, and whoever brings the tower down has lost. These are the rules, and
    /// what holds: every level has three places, its blocks lie across those of the one below, and what's above has to have its weight
    /// over what's left. How it sways and what a hand does to it is in Tower.Sway.cs, where each block is in Tower.Shape.cs.
    ///
    /// Pulling and letting go take skill, and only the machine of whoever does it knows how that went. So a move says so: a block came
    /// out, it's been put down this far off, or it all came down that way.
    /// </summary>
    public sealed partial class Tower : TableGame
    {
        /// <summary>How many levels it has at first, and at most: then nobody has lost. And how many blocks there are.</summary>
        public const int Start0 = 15, Most = 26, Blocks = Start0 * 3, Cells = Most * 3;
        /// <summary>How long, wide and high a block is.</summary>
        public const float Long = 0.081f, Wide = 0.027f, High = 0.0165f;
        /// <summary>How finely it's said where a block lies on top, or how far one has been pulled out, and how far one on top sticks out at most.</summary>
        public const int Fine = 40;
        public const float Slip = 0.030f;
        /// <summary>With no more than this left before it goes over, in radians, nothing holds it.</summary>
        public const float Edge = 0.022f;

        // The moves: a block out of a cell, one onto a place on top, the same and it all falls, and it all falls before that.
        public const int Lay = Cells, Spill = Lay + 3 * Fine, Topple = Spill + 3 * 4;
        public override int Range => Topple + 4;

        // The four ways it can lean: along the even levels' blocks and back, and along the odd ones' and back.
        public const int Ways = 4;
        public static Vector2 Way(int way) => way == 0 ? Vector2.right : way == 1 ? Vector2.left : way == 2 ? Vector2.up : Vector2.down;

        readonly int[] rows = new int[Most];            // three bits a level
        readonly byte[] slips = new byte[Cells - Blocks]; // of those that have been put on top
        int seed, winner = -1;
        bool plain; // it fell without a block being put down

        /// <summary>How many have been put on top.</summary>
        public int Placed { get; private set; }
        /// <summary>Whoever's turn it is has one in their hand.</summary>
        public bool Held { get; private set; }
        /// <summary>Which way it fell, or -1.</summary>
        public int Fell { get; private set; } = -1;
        public int Seed => seed;

        /// <summary>The level that's being built on top.</summary>
        public int Top => Start0 + Placed / 3;
        /// <summary>How many levels there's anything on.</summary>
        public int Levels => Top + (Placed % 3 > 0 ? 1 : 0);
        public bool Has(int cell) => (rows[cell / 3] >> cell % 3 & 1) != 0;

        public override int Turn => First + Placed & 1;
        public override bool Over => Fell >= 0 || Placed == Cells - Blocks;
        /// <summary>How many each of them has put on top.</summary>
        public override int Points(int side) => (Placed + (side == First ? 1 : 0)) / 2;
        public override float Pause => 0.35f;
        public override float Suspense => Fell >= 0 ? 1.7f : 0f;

        public override void Clear(int first, int seed)
        {
            First = first & 1; this.seed = seed & 0xFFFF;
            Placed = 0; Held = plain = false; Fell = winner = -1;
            for (int l = 0; l < Most; l++) rows[l] = l < Start0 ? 7 : 0;
            Array.Clear(slips, 0, slips.Length);
            Counted();
            Stand();
        }

        void Counted() { Count = Placed * 2 + (Held ? 1 : 0) + (plain ? 1 : 0); Winner = winner; }

        // ------------------------------------------------------------------ moves

        /// <summary>From everywhere but the highest level that's complete, and what lies on that.</summary>
        public bool Loose(int cell) => cell >= 0 && cell < (Top - 1) * 3 && Has(cell);
        /// <summary>A place on top is free.</summary>
        public bool Free(int slot) => Top < Most && (rows[Top] >> slot & 1) == 0;

        public override bool Fits(int move)
        {
            if (Over || move < 0 || move >= Range) return false;
            if (move < Lay) return !Held && Loose(move);
            if (move < Spill) return Held && Free((move - Lay) / Fine);
            return move >= Topple || Held && Free((move - Spill) / 4);
        }

        public override bool Play(int move)
        {
            if (!Fits(move)) return false;
            int side = Turn;
            if (move >= Topple) { plain = true; Fall(side, move - Topple); }
            else if (move < Lay)
            {
                rows[move / 3] &= ~(1 << move % 3);
                Held = true; swung = 0f;
            }
            else
            {
                bool spill = move >= Spill;
                int slot = spill ? (move - Spill) / 4 : (move - Lay) / Fine, way = spill ? (move - Spill) % 4 : -1;
                slips[Top * 3 + slot - Blocks] = (byte)(spill ? way / 2 == Top % 2 ? way % 2 == 0 ? Fine - 4 : 3 : Fine / 2 : (move - Lay) % Fine);
                off = Off(slips[Top * 3 + slot - Blocks]);
                rows[Top] |= 1 << slot;
                Held = false;
                Placed++;
                if (spill) Fall(side, way);
            }
            if (Fell < 0)
            {
                // Nothing holds it any more, whatever they say.
                float least = Reserve(-1, reserve, joints);
                if (least <= Edge) Fall(side, Array.IndexOf(reserve, least));
            }
            Counted();
            Stand();
            return true;
        }

        void Fall(int side, int way) { Fell = way; winner = 1 - side; }

        // ------------------------------------------------------------------ what holds

        /// <summary>How far a block on top sticks out, from -1 to 1: along the way it lies.</summary>
        public static float Off(int fine) => (fine - (Fine - 1) * 0.5f) / ((Fine - 1) * 0.5f);
        public static int Fined(float off) => Mathf.Clamp(Mathf.RoundToInt((Mathf.Clamp(off, -1f, 1f) + 1f) * 0.5f * (Fine - 1)), 0, Fine - 1);
        public float Slipped(int cell) => cell < Blocks ? 0f : Off(slips[cell - Blocks]) * Slip;

        /// <summary>The middle of a cell, off the tower's: x along the even levels' blocks, y along the odd ones'.</summary>
        public Vector2 Middle(int cell)
        {
            float across = (cell % 3 - 1) * Wide, along = Slipped(cell);
            return cell / 3 % 2 == 0 ? new Vector2(along, across) : new Vector2(across, along);
        }

        readonly float[] reserve = new float[Ways];
        readonly int[] joints = new int[Ways];

        /// <summary>What's left of a level, across its blocks.</summary>
        static void Reach(int row, out float from, out float to)
        {
            from = (row & 1) != 0 ? -1.5f * Wide : (row & 2) != 0 ? -0.5f * Wide : 0.5f * Wide;
            to = (row & 4) != 0 ? 1.5f * Wide : (row & 2) != 0 ? 0.5f * Wide : -0.5f * Wide;
        }

        /// <summary>Where two levels touch: l is the upper one, or 0 for the lowest on the table. x from and to, y from and to.</summary>
        void Touch(int l, int without, out float x0, out float x1, out float y0, out float y1)
        {
            int Row(int level) => without >= 0 && without / 3 == level ? rows[level] & ~(1 << without % 3) : rows[level];
            float a0 = -Long * 0.5f, a1 = Long * 0.5f, b0 = a0, b1 = a1; // x, y
            if (l % 2 == 0) Reach(Row(l), out b0, out b1); else Reach(Row(l), out a0, out a1);
            if (l > 0) { if (l % 2 == 0) Reach(Row(l - 1), out a0, out a1); else Reach(Row(l - 1), out b0, out b1); }
            x0 = a0; x1 = a1; y0 = b0; y1 = b1;
        }

        /// <summary>
        /// How far the tower can lean each way before it goes over, in radians, and where it would break: below which level. Returns the
        /// least of them, 0 or less if it can't stand at all. without: a cell that doesn't carry anything any more, or -1. each: the same for
        /// every level, way after way.
        /// </summary>
        public float Reserve(int without, float[] least, int[] where, float[] each = null)
        {
            for (int w = 0; w < Ways; w++) { least[w] = 9f; where[w] = 0; }
            float mass = 0f, mx = 0f, my = 0f, mh = 0f;
            for (int l = Levels - 1; l >= 0; l--)
            {
                for (int s = 0; s < 3; s++)
                {
                    if ((rows[l] >> s & 1) == 0 || l * 3 + s == without) continue;
                    Vector2 at = Middle(l * 3 + s);
                    mass += 1f; mx += at.x; my += at.y; mh += (l + 0.5f) * High;
                }
                if (mass <= 0f) continue;
                Touch(l, without, out float x0, out float x1, out float y0, out float y1);
                float x = mx / mass, y = my / mass, up = mh / mass - l * High;
                Least(0, x1 - x); Least(1, x - x0); Least(2, y1 - y); Least(3, y - y0);
                void Least(int w, float room) { float a = room / up; if (each != null) each[w * Most + l] = a; if (a < least[w]) { least[w] = a; where[w] = l; } }
            }
            return Mathf.Min(Mathf.Min(least[0], least[1]), Mathf.Min(least[2], least[3]));
        }

        readonly float[] probe = new float[Ways];
        readonly int[] probed = new int[Ways];

        /// <summary>It all comes down without this one.</summary>
        public bool Carries(int cell) => Reserve(cell, probe, probed) <= Edge;

        static float Chance(int seed, int i, int salt)
        {
            uint h = (uint)(seed * 7919 + i * 104729 + salt * 1299709 + 12345);
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }

        /// <summary>How tight a block sits, 0 to 1. No two are cut quite the same: on every level some carry more than others, and what one of them carried goes to the rest.</summary>
        public float Grip(int cell)
        {
            int level = cell / 3, n = 0;
            float all = 0f, own = 0f;
            for (int s = 0; s < 3; s++)
            {
                if (!Has(level * 3 + s)) continue;
                float c = Chance(seed, level * 3 + s, 1), share = 0.03f + c * c;
                all += share; n++;
                if (s == cell % 3) own = share;
            }
            if (own <= 0f) return 0f;
            if (n == 1) return 1f;
            float above = 1f - level / (float)Mathf.Max(1, Levels);
            return Mathf.Clamp(own / all * n * 0.62f * (0.6f + 0.4f * above), 0.06f, 1f);
        }

        // ------------------------------------------------------------------ somebody to play against

        public override int Think(int skill, System.Random dice)
        {
            float worst = float.MaxValue, blur = skill == 0 ? 0.75f : skill == 1 ? 0.18f : 0.05f;
            int best = -1;
            if (Held)
            {
                // Where the weight is missing, if there's a choice.
                for (int s = 0; s < 3; s++)
                {
                    if (!Free(s)) continue;
                    float off = Mathf.Abs(s - 1) * 0.1f + (float)dice.NextDouble() * blur;
                    if (off < worst) { worst = off; best = s; }
                }
                float far = ((float)dice.NextDouble() - 0.5f) * 2f * blur;
                return Lay + best * Fine + Fined(far);
            }
            for (int c = 0; c < Cells; c++)
            {
                if (!Loose(c)) continue;
                float left = Reserve(c, probe, probed), bad = Grip(c) * 0.8f + (left <= Edge ? skill == 0 ? 1.2f : 4f : 0.05f / left) + (float)dice.NextDouble() * blur;
                if (bad < worst) { worst = bad; best = c; }
            }
            return best;
        }

        // ------------------------------------------------------------------ for the other machines

        static void Pack(byte[] to, ref int bit, int v, int bits) { for (int i = 0; i < bits; i++, bit++) if ((v >> i & 1) != 0) to[bit >> 3] |= (byte)(1 << (bit & 7)); }
        static int Unpack(byte[] from, ref int bit, int bits) { int v = 0; for (int i = 0; i < bits; i++, bit++) v |= (from[bit >> 3] >> (bit & 7) & 1) << i; return v; }

        public override void Save(byte[] to)
        {
            int bit = 0;
            Pack(to, ref bit, First, 1); Pack(to, ref bit, Held ? 1 : 0, 1); Pack(to, ref bit, Fell + 1, 3); Pack(to, ref bit, plain ? 1 : 0, 1); Pack(to, ref bit, winner + 1, 2);
            Pack(to, ref bit, Placed, 8); Pack(to, ref bit, seed, 16);
            for (int l = 0; l < Most; l++) Pack(to, ref bit, rows[l], 3);
            for (int i = 0; i < slips.Length; i++) Pack(to, ref bit, slips[i], 6);
        }

        public override void Load(byte[] from)
        {
            int bit = 0;
            First = Unpack(from, ref bit, 1); Held = Unpack(from, ref bit, 1) != 0; Fell = Unpack(from, ref bit, 3) - 1; plain = Unpack(from, ref bit, 1) != 0; winner = Unpack(from, ref bit, 2) - 1;
            Placed = Unpack(from, ref bit, 8); seed = Unpack(from, ref bit, 16);
            int all = 0, fresh = -1;
            bool fine = Placed <= Cells - Blocks && Fell < Ways && winner < 2 && Fell >= 0 == winner >= 0 && (!plain || Fell >= 0) && !(Held && Placed == Cells - Blocks);
            for (int l = 0; l < Most; l++)
            {
                int row = Unpack(from, ref bit, 3), n = (row & 1) + (row >> 1 & 1) + (row >> 2), added = row & ~rows[l];
                if (l >= Start0 && added != 0) fresh = l * 3 + added / 2;
                rows[l] = row;
                all += n;
                fine &= l < Top - 1 ? n > 0 || Fell >= 0 : l == Top - 1 ? n == 3 : l == Top ? n == Placed % 3 : n == 0;
            }
            for (int i = 0; i < slips.Length; i++) slips[i] = (byte)Mathf.Min(Unpack(from, ref bit, 6), Fine - 1);
            fine &= all == Blocks - (Held ? 1 : 0);
            if (!fine) { Clear(First, seed); return; }
            if (fresh >= 0) off = Slipped(Mathf.Min(fresh, Cells - 1)) / Slip; // that's how it was put down
            Counted();
            Stand();
        }
    }
}
