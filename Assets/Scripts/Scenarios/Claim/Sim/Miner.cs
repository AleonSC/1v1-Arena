using Foresight;
using UnityEngine;

namespace Claim.Sim
{
    /// <summary>What a miner does with their hands. Yaw and pitch are where they look, not how fast they turn.</summary>
    public struct Stick
    {
        /// <summary>x: to the right, y: ahead, where they look. No longer than 1.</summary>
        public Vector2 Move;
        public float Yaw, Pitch;
        public bool Cut, Pull, Boost, Throw, Drop;

        public int Buttons => (Cut ? 1 : 0) | (Pull ? 2 : 0) | (Boost ? 4 : 0) | (Throw ? 8 : 0) | (Drop ? 16 : 0);
        /// <summary>Hands off, eyes where they were.</summary>
        public static Stick Idle(Miner m) => new Stick { Yaw = m.Yaw, Pitch = m.Pitch };
        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 31;

        void Through(ref Press p)
        {
            p.Do(ref Cut); p.Do(ref Pull); p.Do(ref Boost); p.Do(ref Throw); p.Do(ref Drop); p.Do(ref Move, 8);
            p.Turn(ref Yaw, 14); p.Do(ref Pitch, -Rules.Steepest, Rules.Steepest, 13);
        }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t)
        {
            t.Open();
            t.Rare(ref Move); t.Rare(ref Yaw); t.Rare(ref Pitch); t.Rare(ref Cut); t.Rare(ref Pull); t.Rare(ref Boost); t.Rare(ref Throw); t.Rare(ref Drop);
            t.Close();
        }
        public static Stick From(Vector2 move, float yaw, float pitch, int buttons) => new Stick
        {
            Move = move, Yaw = yaw, Pitch = pitch, Cut = (buttons & 1) != 0, Pull = (buttons & 2) != 0, Boost = (buttons & 4) != 0, Throw = (buttons & 8) != 0, Drop = (buttons & 16) != 0,
        };
    }

    /// <summary>What the cutter points at.</summary>
    public enum Aim { Nothing, Rock, Vein, Loose, Line, Rival, Charge, Hatch, Ship }

    /// <summary>One miner and all that is going on with them. Times are in seconds left.</summary>
    public sealed class Miner
    {
        public Vector3 Pos, Vel;
        /// <summary>Degrees: round, and up.</summary>
        public float Yaw, Pitch;
        public float Fuel = 100f;
        /// <summary>How hot the suit is; at 1 it gives out.</summary>
        public float Heat;
        public float Peace, Dazed, Safe, NoSnag, ChargeIn, BumpIn;
        public int Charges = Rules.Charges;
        public bool Boosting;
        /// <summary>What hangs on the line, nearest first: which pieces of ore. The first Count of them.</summary>
        public readonly int[] Line = new int[Rules.Most];
        public int Count;
        /// <summary>On the same link of the rival's line, or on their hatch, for so long now.</summary>
        public float LineCut;
        public int LineAt = -1;
        /// <summary>What it points at, which one of those, and where that is.</summary>
        public Aim Target;
        public int Which;
        public Vector3 Spot;
        /// <summary>The piece of loose ore being drawn in, or -1.</summary>
        public int Drawing = -1;
        public Stick Held;
        public int Before; // the buttons one step ago

        public bool Awake => Dazed <= 0f;
        public bool Cutting => Awake && Held.Cut;
        public Quaternion Turn => Look(Yaw, Pitch);
        public Vector3 Fwd => Turn * Vector3.forward;

        public static Quaternion Look(float yaw, float pitch) => Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-pitch, Vector3.right);

        public void Sync(Tape t)
        {
            int what = Charges | (Boosting ? 4 : 0) | LineAt + 1 << 3 | (int)Target << 6 | Count << 10 | Before << 13 | Drawing + 1 << 18;
            int near = Line[0] | Line[1] << 6 | Line[2] << 12, far = Line[3] | Line[4] << 6 | Line[5] << 12;
            t.Do(ref what); t.Do(ref near); t.Do(ref far); t.Do(ref Which);
            Charges = Mathf.Min(what & 3, Rules.Charges); Boosting = (what & 4) != 0; LineAt = Mathf.Min((what >> 3 & 7) - 1, Rules.Most - 1); Target = (Aim)Mathf.Min(what >> 6 & 15, (int)Aim.Ship);
            Count = Mathf.Min(what >> 10 & 7, Rules.Most); Before = what >> 13 & 31; Drawing = Mathf.Min((what >> 18 & 63) - 1, Dig.MaxPieces - 1);
            for (int k = 0; k < Rules.Most; k++) Line[k] = Mathf.Min((k < 3 ? near : far) >> k % 3 * 6 & 63, Dig.MaxPieces - 1);
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Spot); t.Do(ref Yaw); t.Do(ref Pitch); t.Do(ref Fuel); t.Do(ref ChargeIn);
            t.Open(); t.Rare(ref Heat); t.Rare(ref Peace); t.Rare(ref Dazed); t.Rare(ref Safe); t.Rare(ref NoSnag); t.Rare(ref BumpIn); t.Rare(ref LineCut); t.Close();
            Held.Sync(t);
        }
    }

    /// <summary>A piece of ore that has been cut out.</summary>
    public struct Piece
    {
        public bool There;
        public Ore Kind;
        public Vector3 Pos, Vel;
        /// <summary>On whose line it is, or -1.</summary>
        public int On;
        /// <summary>Whose doing it is that it flies the way it does, or -1.</summary>
        public int By;
        /// <summary>Into which ship it is being taken, or -1.</summary>
        public int Into;
        /// <summary>Seconds since it came loose.</summary>
        public float Age;
        /// <summary>A crystal that is about to go off: seconds left.</summary>
        public float Fuse;
        /// <summary>The player who has cut it out gets it by itself: seconds left of that.</summary>
        public float Home;

        public float Radius => Rules.Size[(int)Kind];
        public float Mass => Rules.Mass[(int)Kind];
        public int Worth => Rules.Worth[(int)Kind];

        public static Piece None => new Piece { On = -1, By = -1, Into = -1 };

        /// <summary>Of one that is there.</summary>
        public void Sync(Tape t)
        {
            int what = (int)Kind | On + 1 << 2 | By + 1 << 4 | Into + 1 << 6;
            t.Do(ref what); t.Do(ref Pos);
            There = true; Kind = (Ore)(what & 3); On = Mathf.Min(1, (what >> 2 & 3) - 1); By = Mathf.Min(1, (what >> 4 & 3) - 1); Into = Mathf.Min(1, (what >> 6 & 3) - 1);
            t.Open(); t.Rare(ref Vel); t.Rare(ref Age); t.Rare(ref Fuse); t.Rare(ref Home); t.Close();
        }
    }

    /// <summary>What a charge has stuck to.</summary>
    public enum Stuck { Not, Flying, Rock, Piece, Miner, Ship }

    public struct Charge
    {
        public Stuck State;
        public int Who, On; // whose it is; which rock, piece, miner or ship
        /// <summary>Where it is while it flies. Once stuck: from the middle of what it is on, on a rock as that was before it began to turn.</summary>
        public Vector3 Pos, Vel;
        public float Left; // flying: until it is gone. On a rock: until it is armed. On a miner or ship: until it goes off
        /// <summary>On a machine that isn't the host's: it has got where only the host can say what comes of it.</summary>
        public bool Waits;

        public void Sync(Tape t)
        {
            int what = (int)State | Who << 3 | On << 4;
            t.Do(ref what);
            State = (Stuck)Mathf.Min(what & 7, (int)Stuck.Ship); Who = what >> 3 & 1; On = what >> 4; Waits = false;
            if (State == Stuck.Not) { this = default; return; }
            t.Open(); t.Rare(ref Pos); t.Rare(ref Vel); t.Rare(ref Left); t.Close();
        }
    }

    /// <summary>A miner's home: one end takes ore in, the other has the hatch of its silo.</summary>
    public sealed class Ship
    {
        public int Score, Lost;
        public float Jam, Hatch, HatchIn, Alarm, BankIn;
        public readonly Vector3 Pos, Ahead;

        public Ship(int who) { Ahead = who == 0 ? Vector3.right : Vector3.left; Pos = -Ahead * Rules.ShipAt; }

        /// <summary>Where ore goes in.</summary>
        public Vector3 Intake => Pos + Ahead * 9f;
        /// <summary>The weak spot of the silo, at the back.</summary>
        public Vector3 HatchAt => Pos - Ahead * 11.5f;
        /// <summary>The body is a rounded rod from here to there, this thick.</summary>
        public Vector3 Stern => Pos - Ahead * 6.5f;
        public Vector3 Bow => Pos + Ahead * 1.5f;
        public const float Thick = 4.6f;

        public void Sync(Tape t) { t.Do(ref Score); t.Do(ref Lost); t.Open(); t.Rare(ref Jam); t.Rare(ref Hatch); t.Rare(ref HatchIn); t.Rare(ref Alarm); t.Rare(ref BankIn); t.Close(); }
    }

    public enum Ev
    {
        Mined, Dry,                                // a piece came out; it was the last one
        Hooked, Dropped, Cut,                      // onto the line; let go by its owner; cut by the rival
        Bank,                                      // N: worth
        Throw, Stick, Restock, Empty, Defused,
        Blast, Crystal,                            // a charge, a crystal going off
        Booby, Jam, Unjam,                         // somebody banked a charge along with the ore; an intake is stuck; and free again
        Alarm, Spill,                              // somebody is at the silo; N: how much ran out of it
        Burn, Dazed, Woken,                        // cutter on a suit; it gave out; and is back
        Ram, Wallop, Bump, Clunk,                  // into each other; ore into somebody; somebody, or ore, into rock
        Rush, Litter, Won,
    }

    /// <summary>Something that has just happened, for whoever draws it and makes it heard.</summary>
    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>Whose doing it is; for Burn, Dazed, Woken, Ram, Wallop, Bump and Cut, who it happened to; for Booby, Jam, Unjam, Alarm and Spill, whose ship.</summary>
        public int Who;
        public Vector3 At;
        /// <summary>How much, or which kind of ore.</summary>
        public int N;
        /// <summary>In which step, counted up to this and round again: many of the same come close together.</summary>
        public int When;
        public const int Round = 1024;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | Mathf.Clamp(N, 0, 255) << 6 | When << 14;
            t.Do(ref what); t.Do(ref At);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.Won); Who = what >> 5 & 1; N = what >> 6 & 255; When = what >> 14 & Round - 1;
        }
    }
}
