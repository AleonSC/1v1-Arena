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

        public const int Size = 24;

        public int Save(float[] d, int at)
        {
            int end = at + Size;
            d[at++] = Pos.x; d[at++] = Pos.y; d[at++] = Pos.z; d[at++] = Vel.x; d[at++] = Vel.y; d[at++] = Vel.z;
            d[at++] = Yaw; d[at++] = Pitch; d[at++] = Hand; d[at++] = Dazed; d[at++] = Peace; d[at++] = KickIn; d[at++] = ShoveIn; d[at++] = Grip;
            d[at++] = (int)Work; d[at++] = At; d[at++] = Done; d[at++] = Fresh ? 1f : 0f;
            d[at++] = Held.Move.x; d[at++] = Held.Move.y; d[at++] = Held.Buttons; d[at++] = Before; d[at++] = Held.Yaw; d[at++] = Held.Pitch;
            return end;
        }

        public int Load(float[] d, int at)
        {
            int end = at + Size;
            Pos = new Vector3(d[at], d[at + 1], d[at + 2]); Vel = new Vector3(d[at + 3], d[at + 4], d[at + 5]); at += 6;
            Yaw = d[at++]; Pitch = d[at++]; Hand = Mathf.Clamp((int)d[at++], -1, Station.Things - 1); Dazed = d[at++]; Peace = d[at++]; KickIn = d[at++]; ShoveIn = d[at++]; Grip = d[at++];
            Work = (Work)Mathf.Clamp((int)d[at++], 0, 2); At = Mathf.Clamp((int)d[at++], -1, Station.Slots - 1); Done = d[at++]; Fresh = d[at++] != 0f;
            var move = new Vector2(d[at], d[at + 1]);
            Held = Stick.From(move, d[at + 4], d[at + 5], (int)d[at + 2]); Before = (int)d[at + 3];
            if (At < 0) Work = Work.None;
            return end;
        }
    }
}
