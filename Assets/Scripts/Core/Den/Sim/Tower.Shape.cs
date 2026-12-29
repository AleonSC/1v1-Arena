using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Where each block is, in the room. The tower stands on the table on one of its corners as both players see it, so that each has two
    /// of its faces before them, and an end of every block: those of the even levels on the left, those of the odd ones on the right.
    /// Where it leans, it does so where it's weakest, and what's above tips over the edge of what's left there.
    /// </summary>
    public sealed partial class Tower
    {
        /// <summary>How far a block has been pulled out by the time it's free.</summary>
        public const float Drawn = Long * 0.92f;

        static readonly Quaternion Turned = Q.Axis(45f, 0f, 1f, 0f), Across = Q.Axis(90f, 0f, 1f, 0f);
        /// <summary>The middle of its foot.</summary>
        public static Vector3 Foot => new Vector3(Floor.NookX, Floor.TableTop, Floor.NookZ);

        readonly Vector3[] mids = new Vector3[Most + 1]; // of the underside of each level, and of whatever comes on top
        readonly Quaternion[] turns = new Quaternion[Most + 1];
        readonly float[] bends = new float[Ways * Most];
        readonly float[] bent = new float[Ways];
        readonly int[] bentAt = new int[Ways];

        /// <summary>Works out how it stands now, whenever something has changed.</summary>
        void Stand()
        {
            Wake();
            Reserve(-1, bent, bentAt, bends);
            int levels = Levels, x = lean.x >= 0f ? 0 : 1, y = lean.y >= 0f ? 2 : 3;
            float allX = 0f, allY = 0f;
            for (int l = 0; l < levels; l++) { allX += Share(x, l); allY += Share(y, l); }
            Vector3 at = Foot;
            Quaternion turn = Turned;
            for (int l = 0; l <= Most; l++)
            {
                if (l < levels)
                {
                    Touch(l, -1, out float x0, out float x1, out float y0, out float y1);
                    Tip(ref at, ref turn, new Vector3(lean.x >= 0f ? x1 : x0, 0f, 0f), Q.Axis(-lean.x * Share(x, l) / allX * Mathf.Rad2Deg, 0f, 0f, 1f));
                    Tip(ref at, ref turn, new Vector3(0f, 0f, lean.y >= 0f ? y1 : y0), Q.Axis(lean.y * Share(y, l) / allY * Mathf.Rad2Deg, 1f, 0f, 0f));
                }
                mids[l] = at; turns[l] = turn;
                at += turn * new Vector3(0f, High, 0f);
            }
        }

        float Share(int way, int level) { float a = Mathf.Max(0.01f, bends[way * Most + level]); return 1f / (a * a * a); }

        static void Tip(ref Vector3 at, ref Quaternion turn, Vector3 round, Quaternion by)
        {
            at += turn * (round - by * round);
            turn = turn * by;
        }

        /// <summary>The middle of a cell and how a block lies in it, whether there is one or not. x: along the block.</summary>
        public void Where(int cell, out Vector3 at, out Quaternion turn)
        {
            int l = cell / 3;
            Vector2 m = Middle(cell);
            at = mids[l] + turns[l] * new Vector3(m.x, High * 0.5f, m.y);
            turn = l % 2 == 0 ? turns[l] : turns[l] * Across;
        }

        /// <summary>The same in a tower that has just been built, and stands still.</summary>
        public static void Home(int cell, out Vector3 at, out Quaternion turn)
        {
            float across = (cell % 3 - 1) * Wide;
            bool even = cell / 3 % 2 == 0;
            at = Foot + Turned * new Vector3(even ? 0f : across, (cell / 3 + 0.5f) * High, even ? across : 0f);
            turn = even ? Turned : Turned * Across;
        }

        /// <summary>The same for the block that somebody is pulling, as far as it's out.</summary>
        public void Slid(int cell, int side, float far, out Vector3 at, out Quaternion turn)
        {
            Where(cell, out at, out turn);
            Vector2 way = Out(cell, side) * (far * Drawn);
            at += turns[cell / 3] * new Vector3(way.x, 0f, way.y);
        }

        /// <summary>Over a place on top, this far off its middle.</summary>
        public void Atop(int slot, float off, out Vector3 at, out Quaternion turn)
        {
            int l = Mathf.Min(Top, Most - 1);
            float across = (slot - 1) * Wide, along = off * Slip;
            // It isn't on the tower yet: so it only goes along with it, and doesn't lean.
            at = mids[l] + turns[l] * (l % 2 == 0 ? new Vector3(along, High * 0.5f, across) : new Vector3(across, High * 0.5f, along));
            turn = l % 2 == 0 ? turns[l] : turns[l] * Across;
        }

        /// <summary>Where it breaks that goes over this way: from which level on, over which edge, and how what's above turns then.</summary>
        public void Breaks(int way, out int level, out Vector3 edge, out Vector3 axis)
        {
            way = Mathf.Clamp(way, 0, Ways - 1);
            level = 0;
            for (int l = 1; l < Levels; l++) if (bends[way * Most + l] < bends[way * Most + level]) level = l;
            Touch(level, -1, out float x0, out float x1, out float y0, out float y1);
            edge = mids[level] + turns[level] * (way == 0 ? new Vector3(x1, 0f, 0f) : way == 1 ? new Vector3(x0, 0f, 0f) : new Vector3(0f, 0f, way == 2 ? y1 : y0));
            Vector2 to = Way(way);
            axis = Vector3.Cross(Vector3.up, Turned * new Vector3(to.x, 0f, to.y));
        }

        /// <summary>How high it is.</summary>
        public float Tall => Levels * High;

        // ------------------------------------------------------------------ pointing at it

        /// <summary>Which of the six columns of ends that a player sees a cell is in, from left to right.</summary>
        public static int Column(int side, int cell) => cell / 3 % 2 == 0 ? side == 0 ? 2 - cell % 3 : cell % 3 : 3 + (side == 0 ? cell % 3 : 2 - cell % 3);
        static int InColumn(int side, int level, int column) => level * 3 + (level % 2 == 0 ? side == 0 ? 2 - column : column : side == 0 ? column - 3 : 5 - column);

        /// <summary>The block next to this one, as the player on this side sees them: x to the right, y up.</summary>
        public int Beside(int side, int cell, int x, int y)
        {
            int level = cell / 3, column = Column(side, cell);
            if (Held) return Nearer(side, cell, x);
            for (int l = level + 2 * y; y != 0 && l >= 0 && l < Top - 1; l += 2 * y)
                for (int far = 0; far < 3; far++) // the same column, or else the one next to it
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int c = column + far * s;
                        if (c / 3 == column / 3 && c >= 0 && Loose(InColumn(side, l, c))) return InColumn(side, l, c);
                    }
            for (int c = column + x; x != 0 && c >= 0 && c < 6; c += x)
                for (int up = 0; up < 4; up++) // round the corner it's the level above or below
                {
                    int l = level + (up % 2 == 0 ? up / 2 : -(up + 1) / 2);
                    if (c / 3 == l % 2 && l >= 0 && Loose(InColumn(side, l, c)) && (c / 3 != column / 3 || l == level)) return InColumn(side, l, c);
                }
            return cell;
        }

        /// <summary>The free place on top to the right of this one, or to the left. They lie across the line of sight: right is right.</summary>
        int Nearer(int side, int slot, int x)
        {
            int way = x * (Column(side, Top * 3 + 2) > Column(side, Top * 3) ? 1 : -1);
            for (int s = slot + way; way != 0 && s >= 0 && s < 3; s += way) if (Free(s)) return s;
            return slot;
        }

        /// <summary>The block that a line of sight meets first, or -1. Every one that's there counts, not only those that can be pulled.</summary>
        public int Under(Vector3 from, Vector3 to)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int c = 0; c < Levels * 3; c++)
            {
                if (!Has(c)) continue;
                Where(c, out var at, out var turn);
                if (Meets(from, to, at, turn, new Vector3(Long, High, Wide) * 0.5f, out float far) && far < least) { least = far; best = c; }
            }
            return best;
        }

        /// <summary>The free place on top that's nearest to a line of sight, or -1 if that goes by.</summary>
        public int Above(Vector3 from, Vector3 to)
        {
            int l = Mathf.Min(Top, Most - 1), best = -1;
            Quaternion back = Quaternion.Inverse(l % 2 == 0 ? turns[l] : turns[l] * Across);
            Vector3 p = back * (from - mids[l]), d = back * to;
            if (p.y <= 0f || d.y > -1e-4f) return -1;
            p += d * ((p.y - High * 0.5f) / -d.y);
            if (Mathf.Abs(p.x) > Long || Mathf.Abs(p.z) > Long) return -1;
            float least = float.MaxValue;
            for (int s = 0; s < 3; s++)
            {
                if (!Free(s)) continue;
                Atop(s, 0f, out var at, out _);
                float far = Mathf.Abs((back * (at - mids[l])).z - p.z);
                if (far < least) { least = far; best = s; }
            }
            return best;
        }

        static bool Meets(Vector3 from, Vector3 to, Vector3 at, Quaternion turn, Vector3 half, out float far)
        {
            Quaternion back = Quaternion.Inverse(turn);
            Vector3 p = back * (from - at), d = back * to;
            float near = 0f, end = 99f;
            for (int i = 0; i < 3; i++)
            {
                float a = i == 0 ? p.x : i == 1 ? p.y : p.z, v = i == 0 ? d.x : i == 1 ? d.y : d.z, h = i == 0 ? half.x : i == 1 ? half.y : half.z;
                if (Mathf.Abs(v) < 1e-6f) { if (Mathf.Abs(a) > h) { far = 0f; return false; } continue; }
                float t0 = (-h - a) / v, t1 = (h - a) / v;
                near = Mathf.Max(near, Mathf.Min(t0, t1)); end = Mathf.Min(end, Mathf.Max(t0, t1));
            }
            far = near;
            return near <= end;
        }

        // ------------------------------------------------------------------ a hand

        /// <summary>How high over its place a block is held, and how many seconds it takes to get there.</summary>
        public const float Carry = 0.030f, Lifting = 0.5f;

        /// <summary>Where the block is that whoever's turn it is has in their hand: out of the tower, up past it, and then over its place on top.</summary>
        public void Carried(out Vector3 at, out Quaternion turn)
        {
            Atop(slot, off, out at, out turn);
            at += Vector3.up * Carry;
            if (swung >= Lifting) return;
            float k = swung / Lifting, up = Q.Ease(0f, 0.72f, k), over = Q.Ease(0.38f, 1f, k);
            Vector3 beside = cameAt - (puller == 0 ? Vector3.right : Vector3.left) * (0.05f * Q.Ease(0f, 0.4f, k));
            at = new Vector3(Mathf.Lerp(beside.x, at.x, over), Mathf.Lerp(cameAt.y, at.y + 0.02f * (1f - over), up), Mathf.Lerp(beside.z, at.z, over));
            turn = Q.Slide(cameTurn, turn, Q.Ease(0.15f, 0.95f, k));
        }

        /// <summary>Where the hand of whoever's turn it is goes: to the end of the block they point at, or with it over the top.</summary>
        public Vector3 Reach(int side, int hover)
        {
            if (Held)
            {
                Carried(out var over, out var how);
                // By its near end at first, and by its middle once it's over the top.
                return over + how * Vector3.right * ((Vector3.Dot(how * Vector3.right, Floor.Ahead(side)) > 0f ? -1f : 1f) * (Long * 0.5f + 0.006f) * (1f - Q.Ease(0.2f, 0.9f, swung / Lifting)));
            }
            int cell = Pointed(hover);
            Slid(cell, side, cell == grabbed ? pulled : 0f, out var at, out _);
            Vector2 way = Out(cell, side) * (Long * 0.5f + 0.006f);
            return at + turns[cell / 3] * new Vector3(way.x, 0f, way.y);
        }
    }
}
