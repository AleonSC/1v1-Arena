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

        public const int Size = 40;

        public int Save(float[] d, int at)
        {
            int end = at + Size;
            void V(Vector3 v) { d[at++] = v.x; d[at++] = v.y; d[at++] = v.z; }
            V(Pos); V(Vel); V(Spot);
            d[at++] = Yaw; d[at++] = Pitch; d[at++] = Fuel; d[at++] = Heat; d[at++] = Peace; d[at++] = Dazed; d[at++] = Safe; d[at++] = NoSnag; d[at++] = ChargeIn; d[at++] = BumpIn;
            d[at++] = Charges; d[at++] = Boosting ? 1f : 0f; d[at++] = LineCut; d[at++] = LineAt; d[at++] = (int)Target; d[at++] = Which; d[at++] = Drawing; d[at++] = Count;
            for (int k = 0; k < Rules.Most; k++) d[at++] = Line[k];
            d[at++] = Held.Move.x; d[at++] = Held.Move.y; d[at++] = Held.Buttons; d[at++] = Before; d[at++] = Held.Yaw; d[at++] = Held.Pitch;
            return end;
        }

        public int Load(float[] d, int at)
        {
            int end = at + Size;
            Vector3 V() { var v = new Vector3(d[at], d[at + 1], d[at + 2]); at += 3; return v; }
            Pos = V(); Vel = V(); Spot = V();
            Yaw = d[at++]; Pitch = d[at++]; Fuel = d[at++]; Heat = d[at++]; Peace = d[at++]; Dazed = d[at++]; Safe = d[at++]; NoSnag = d[at++]; ChargeIn = d[at++]; BumpIn = d[at++];
            Charges = (int)d[at++]; Boosting = d[at++] != 0f; LineCut = d[at++]; LineAt = (int)d[at++]; Target = (Aim)(int)d[at++]; Which = (int)d[at++]; Drawing = (int)d[at++];
            Count = Mathf.Clamp((int)d[at++], 0, Rules.Most);
            for (int k = 0; k < Rules.Most; k++) Line[k] = Mathf.Clamp((int)d[at++], 0, Dig.MaxPieces - 1);
            var move = new Vector2(d[at], d[at + 1]);
            int buttons = (int)d[at + 2];
            Before = (int)d[at + 3];
            Held = Stick.From(move, d[at + 4], d[at + 5], buttons);
            return end;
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

        public const int Size = 7;
        public int Save(float[] d, int at) { d[at] = Score; d[at + 1] = Lost; d[at + 2] = Jam; d[at + 3] = Hatch; d[at + 4] = HatchIn; d[at + 5] = Alarm; d[at + 6] = BankIn; return at + Size; }
        public int Load(float[] d, int at) { Score = (int)d[at]; Lost = (int)d[at + 1]; Jam = d[at + 2]; Hatch = d[at + 3]; HatchIn = d[at + 4]; Alarm = d[at + 5]; BankIn = d[at + 6]; return at + Size; }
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
    public struct Event
    {
        public Ev Kind;
        /// <summary>Whose doing it is; for Burn, Dazed, Woken, Ram, Wallop, Bump and Cut, who it happened to; for Booby, Jam, Unjam, Alarm and Spill, whose ship.</summary>
        public int Who;
        public Vector3 At;
        /// <summary>How much, or which kind of ore.</summary>
        public int N;
    }
}
