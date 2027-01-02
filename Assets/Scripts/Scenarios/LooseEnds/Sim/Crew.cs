using Foresight;
using UnityEngine;

namespace Ends.Sim
{
    /// <summary>What somebody does with their hands. Yaw and pitch are where they look, not how fast they turn.</summary>
    public struct Stick
    {
        /// <summary>x: to the right, y: ahead, where they look. No longer than 1.</summary>
        public Vector2 Move;
        public float Yaw, Pitch;
        /// <summary>Use: take, put, and held down, strap. Hold: tapped, push off; held down, hold on. Throw: what's in hand, or shove.</summary>
        public bool Use, Hold, Throw;

        public int Buttons => (Use ? 1 : 0) | (Hold ? 2 : 0) | (Throw ? 4 : 0);
        public static Stick From(Vector2 move, float yaw, float pitch, int buttons) => new Stick
        {
            Move = move, Yaw = yaw, Pitch = pitch, Use = (buttons & 1) != 0, Hold = (buttons & 2) != 0, Throw = (buttons & 4) != 0,
        };

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 7;

        void Through(ref Press p)
        {
            p.Do(ref Use); p.Do(ref Hold); p.Do(ref Throw); p.Do(ref Move, 8);
            p.Turn(ref Yaw, 15); p.Do(ref Pitch, -Rules.Steepest, Rules.Steepest, 14);
        }
        /// <summary>All of it in one number, for the line: see Foresight.</summary>
        public long Pack() { var p = Press.Packing(); Through(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t)
        {
            t.Open();
            t.Rare(ref Move); t.Rare(ref Yaw); t.Rare(ref Pitch); t.Rare(ref Use); t.Rare(ref Hold); t.Rare(ref Throw);
            t.Close();
        }
    }

    public enum Work { None, Strap, Undo }

    /// <summary>What somebody's hand would take hold of, if they clicked: a loose thing, or a place for one. -1 for none.</summary>
    public struct Target
    {
        public int Thing, Slot;
        public static readonly Target None = new Target { Thing = -1, Slot = -1 };
        public bool Any => Thing >= 0 || Slot >= 0;
    }

    /// <summary>One astronaut, and all that is going on with them. Times are in seconds left, unless they say otherwise.</summary>
    public sealed class Crew
    {
        /// <summary>Where their eyes are. The rest of them hangs behind wherever there's room, and nothing bumps into that.</summary>
        public Vector3 Pos, Vel;
        /// <summary>Degrees: round, and up.</summary>
        public float Yaw, Pitch;
        /// <summary>What's in their hand, or -1.</summary>
        public int Hand = -1;
        public float Dazed, Peace, KickIn, ShoveIn;
        /// <summary>How long they have been holding on.</summary>
        public float Grip;
        public Work Work;
        /// <summary>On which slot, and for how long.</summary>
        public int At = -1;
        public float Done;
        /// <summary>They only just put it there, so letting go early doesn't take it out again.</summary>
        public bool Fresh;
        public Stick Held;
        public int Before; // the buttons one step ago
        /// <summary>Worked out anew every step.</summary>
        public Target Look = Target.None;

        public bool Awake => Dazed <= 0f;
        public bool Busy => Work != Work.None;
        /// <summary>They have a wall by the handrail, or their work.</summary>
        public bool Braced => Awake && (Busy || Grip > Rules.Tap && Station.Wall(Pos) < Station.Grab);
        public Quaternion Turn => Facing(Yaw, Pitch);
        public Vector3 Fwd => Turn * Vector3.forward;

        public static Quaternion Facing(float yaw, float pitch) => Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-pitch, Vector3.right);

        /// <summary>Where what they hold is.</summary>
        public Vector3 Palm(Kind kind) => Pos + Turn * (kind == Kind.Bag ? new Vector3(0f, -0.30f, 0.72f) : new Vector3(0.20f, -0.20f, 0.55f));

        public void Sync(Tape t)
        {
            int what = Hand + 1 | At + 1 << 5 | Look.Thing + 1 << 10 | Look.Slot + 1 << 15 | (int)Work << 20;
            t.Do(ref what); t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Yaw); t.Do(ref Pitch);
            Hand = Mathf.Min((what & 31) - 1, Station.Things - 1); At = Mathf.Min((what >> 5 & 31) - 1, Station.Slots - 1);
            Look = new Target { Thing = Mathf.Min((what >> 10 & 31) - 1, Station.Things - 1), Slot = Mathf.Min((what >> 15 & 31) - 1, Station.Slots - 1) };
            Work = At < 0 ? Work.None : (Work)Mathf.Min(what >> 20 & 3, (int)Work.Undo);
            t.Open(); t.Rare(ref Dazed); t.Rare(ref Peace); t.Rare(ref KickIn); t.Rare(ref ShoveIn); t.Rare(ref Grip); t.Rare(ref Done); t.Rare(ref Fresh); t.Close();
            Held.Sync(t);
            Before = Held.Buttons; // between two steps they are the same
        }
    }
}
