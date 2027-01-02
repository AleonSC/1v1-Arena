using UnityEngine;

namespace Loops.Sim
{
    /// <summary>What can be held or stood on. There's one of each on either side: red's to the left, blue's to the right.</summary>
    public enum Kind { Lever, Plate, Shutter, Wheel }

    /// <summary>
    /// The ship: one long corridor from the bunks (z 0) to the pod (z 63), with a wall, a hole, another wall and a hatch on the
    /// way. x is to the right. Vector2 is (x, z) here. Art/Loops/plan.py reads these numbers.
    /// </summary>
    public static class Deck
    {
        public const float HalfWide = 3.2f; // of the floor
        public const float First = 0.9f, LeverZ = 12f, DoorZ = 17f, PlateZ = 26f, GapFrom = 30f, GapTo = 35f, HoldZ = 45.0f, ShutterZ = 46f, WheelZ = 61.35f, EndZ = 62f, PodZ = 63.1f;
        public const float BunkX = 1.55f, LaneX = 1.8f, DoorHalf = 1.05f, HatchX = 1.05f, HatchHalf = 0.72f, WallHalf = 0.2f, BridgeHalf = 0.95f;
        public const float LeverX = 2.62f, WheelX = 2.42f, HoldX = 2.35f, SlotApart = 0.55f;
        public const float FireZ0 = 21.5f, FireZ1 = 54.5f, TankZ = 40.2f, TankX = 2.6f;

        public const int Stations = 8, Gates = 3, Slots = 3;

        public static int Station(Kind kind, int side) => (int)kind * 2 + side;
        public static Kind KindOf(int station) => (Kind)(station / 2);
        public static int SideOf(int station) => station & 1;
        /// <summary>Which side of the ship: -1 for red's, 1 for blue's.</summary>
        public static float Sign(int side) => side == 0 ? -1f : 1f;
        public static int Side(float x) => x < 0f ? 0 : 1;

        public static Vector2 Bunk(int who) => new Vector2(Sign(who) * BunkX, First);

        /// <summary>Where somebody stands who has hold of it. There's room for three.</summary>
        public static Vector2 At(int station, int slot)
        {
            float s = Sign(SideOf(station)), off = slot == 0 ? 0f : slot == 1 ? SlotApart : -SlotApart;
            switch (KindOf(station))
            {
                case Kind.Lever: return new Vector2(s * LeverX, LeverZ + off);
                case Kind.Plate: return new Vector2(s * LaneX, PlateZ);
                case Kind.Shutter: return new Vector2(s * (HoldX - slot * SlotApart), HoldZ);
                default: return new Vector2(s * (WheelX + off * 0.8f), WheelZ);
            }
        }

        /// <summary>Which way they look while they do.</summary>
        public static float Facing(int station) => KindOf(station) == Kind.Lever ? Sign(SideOf(station)) * 90f : 0f;

        public static float WallZ(int wall) => wall == 0 ? DoorZ : wall == 1 ? ShutterZ : EndZ;
        public static float DoorX(int wall, int side) => Sign(side) * (wall == 2 ? HatchX : LaneX);
        public static float HalfDoor(int wall) => wall == 2 ? HatchHalf : DoorHalf;
        /// <summary>What opens the doorways of a wall.</summary>
        public static Kind Opens(int wall) => wall == 0 ? Kind.Lever : wall == 1 ? Kind.Shutter : Kind.Wheel;

        /// <summary>One step of somebody's way, round the walls. open: how far each station's gate is, 0 to 1.</summary>
        public static Vector2 Go(Vector2 from, Vector2 by, float[] open)
        {
            const float r = Rules.Radius, band = WallHalf + r;
            Vector2 to = from + by;
            to.x = Mathf.Clamp(to.x, -HalfWide + r, HalfWide - r);
            to.y = Mathf.Max(to.y, 0.45f);
            for (int w = 0; w < 3; w++)
            {
                float z = WallZ(w);
                if (Mathf.Abs(to.y - z) >= band && (from.y - z) * (to.y - z) > 0f) continue;
                int side = Side(to.x);
                float mid = DoorX(w, side), half = HalfDoor(w) - r, off = to.x - mid;
                bool clear = open[Station(Opens(w), side)] >= Rules.Enough;
                bool inside = Mathf.Abs(from.y - z) < band - 0.001f;
                if (clear && (inside || Mathf.Abs(off) <= half + 0.34f)) { to.x = mid + Mathf.Clamp(off, -half, half); if (!inside && Mathf.Abs(off) > half) to.x = Mathf.MoveTowards(from.x, to.x, 0.09f); continue; }
                // Out on the side they came from. A door that shuts on somebody puts them back where they're closest to
                to.y = from.y < z ? z - band : z + band;
            }
            return to;
        }

        /// <summary>Did they go through a wall just now that has no open door there?</summary>
        public static bool Blocked(Vector2 from, Vector2 to, float[] open)
        {
            for (int w = 0; w < 3; w++)
            {
                float z = WallZ(w);
                if ((from.y - z) * (to.y - z) <= 0f && from.y != to.y && open[Station(Opens(w), Side(to.x))] < Rules.Enough) return true;
            }
            return false;
        }

        /// <summary>There's something under their feet.</summary>
        public static bool Floor(Vector2 at, float[] open)
        {
            if (at.y <= GapFrom || at.y >= GapTo) return true;
            int side = Side(at.x);
            return Mathf.Abs(at.x - Sign(side) * LaneX) <= BridgeHalf && at.y <= GapFrom + 0.15f + (GapTo - GapFrom) * open[Station(Kind.Plate, side)];
        }

        /// <summary>From one spot to the other without a wall between them.</summary>
        public static bool Sees(Vector2 a, Vector2 b)
        {
            for (int w = 0; w < 3; w++)
            {
                float z = WallZ(w);
                if ((a.y - z) * (b.y - z) >= 0f) continue;
                float x = Mathf.Lerp(a.x, b.x, (z - a.y) / (b.y - a.y));
                if (Mathf.Abs(Mathf.Abs(x) - Mathf.Abs(DoorX(w, 0))) > HalfDoor(w)) return false;
            }
            return true;
        }
    }

    /// <summary>What goes wrong aboard, at the same moment in every loop. Which moment, the match decides.</summary>
    public readonly struct Trouble
    {
        readonly float fire0, fire1, tank;
        /// <summary>When gravity goes.</summary>
        public readonly float Off;

        public Trouble(int seed)
        {
            uint h = (uint)seed * 2654435761u;
            float Next() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h >> 8) / 16777216f; }
            for (int i = 0; i < 4; i++) Next();
            // The first fire never burns right when somebody gets there who just ran
            fire0 = 4.3f + Next() * 1.7f; fire1 = Next() * Rules.FireEvery; tank = Next() * 8f; Off = 10.5f + Next() * 4f;
        }

        /// <summary>Seconds since it lit up. Below 0: it is about to.</summary>
        public float Fire(int which, float t)
        {
            float at = (t - (which == 0 ? fire0 : fire1)) % Rules.FireEvery;
            if (at < 0f) at += Rules.FireEvery;
            return at > Rules.FireEvery * 0.5f ? at - Rules.FireEvery : at;
        }

        public bool Burns(int which, float t) { float f = Fire(which, t); return f >= 0f && f < Rules.FireFor; }
        public static float FireZ(int which) => which == 0 ? Deck.FireZ0 : Deck.FireZ1;

        public bool Floats(float t) => t >= Off && t < Off + Rules.Weightless;

        /// <summary>The loose tank, rolling from one wall to the other as the ship leans: where it is. It rests in between.</summary>
        public float Tank(float t)
        {
            const float across = 1.5f, rest = 2.5f, all = 2f * (across + rest);
            float at = (t + tank) % all, half = at % (across + rest), k = Mathf.Clamp01(half / across), x = Mathf.Lerp(-Deck.TankX, Deck.TankX, k * k * (3f - 2f * k));
            return at < across + rest ? x : -x;
        }

        public float TankSpeed(float t) => (Tank(t + 0.02f) - Tank(t - 0.02f)) / 0.04f;
    }
}
