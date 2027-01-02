using UnityEngine;

namespace Cats.Sim
{
    public enum Doing : byte { Free, Wind, Leap, Miss, Stun, Give }

    public sealed class Cat
    {
        public Vector2 At, Going;
        /// <summary>How high its feet are, how fast that changes, which way the body points, and which way the player looks (up is positive).</summary>
        public float High, Rise, Yaw, View, Pitch;
        public bool Grounded = true, Sneaking;
        public Doing Doing;
        /// <summary>How long it has been doing that, and how far it is wound up for a pounce, 0 to 1.</summary>
        public float Since, Wind;
        /// <summary>Seconds since the paw went out, or less than 0.</summary>
        public float Swat = -1f;
        /// <summary>Seconds left: until the next swat and the next meow, safe from the other cat, soaked, with the zoomies.</summary>
        public float SwatWait, MeowWait, Safe, Wet, Zoom;
        /// <summary>Which of the prey is in its mouth, and which one a pounce would go for right now (Rival: the other cat). -1: none.</summary>
        public int Carry = -1, Aim = -1;
        /// <summary>Where a pounce would come down.</summary>
        public Vector2 LandAt;
        /// <summary>What it has given: worth, and how many of each kind.</summary>
        public int Gifts;
        public readonly int[] Given = new int[(int)Kind.Count];
        public int Stolen, Swats;
        /// <summary>How easily it's heard, 0 to 1 and a bit.</summary>
        public float Loud;

        public const int Rival = 100;

        // Only the simulation needs these.
        internal bool Fired, Swatted, SwatDone;
        internal float StunFor, Thump, JumpAsked, OffGround, DropWait, StepLeft;
        internal Vector2 LeapFrom;
    }

    public enum Life : byte
    {
        /// <summary>Not in the garden; out of reach (in a hole, up on a perch); looking out of the hole.</summary>
        Gone, Home, Peep,
        /// <summary>About its business; running or fluttering off; flying.</summary>
        Out, Flee, Fly,
        /// <summary>A rat that has turned round to fight.</summary>
        Stand,
        Carried, Dazed,
    }

    public sealed class Prey
    {
        public Kind Kind;
        public Life State;
        public Vector2 At, Going;
        public float High, Yaw;
        /// <summary>0: hasn't noticed anything. 1: off it goes. From Uneasy on it stops and looks.</summary>
        public float Alarm;
        /// <summary>The cat that has it, or had it last.</summary>
        public int By = -1;
        public const float Uneasy = 0.35f;

        /// <summary>Whether a cat could get its paws on it.</summary>
        public bool Loose => State == Life.Out || State == Life.Flee || State == Life.Fly || State == Life.Stand || State == Life.Dazed;

        internal bool Extra; // only for the rush
        internal float Timer, Stay, Pause, Phase, Rise;
        internal int Spot = -1;
        internal Vector2 Goal;
        internal float GoalHigh;
    }

    public enum Mood : byte { Walk, Chore, Called, Listen, Admire }

    public sealed class Owner
    {
        public Vector2 At, Going;
        public float High, Yaw, Since;
        public Mood Mood = Mood.Chore;
        /// <summary>The chore they're at or on their way to, and the cat they look at.</summary>
        public int Chore, Cat = -1;
        /// <summary>How many gifts they've had, and what the last one was: picks what they say.</summary>
        public int Thanked;
        public Kind Last;

        internal float Left, Measured;
    }

    /// <summary>Something lying in the garden with a ribbon round it.</summary>
    public struct Gift { public Kind Kind; public int Who; public Vector2 At; public float High; }
}
