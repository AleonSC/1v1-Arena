using UnityEngine;

namespace Wire.Sim
{
    /// <summary>What a player is pressing. Move: x = lean right, y = walk on, each -1 to 1. Left and Right: swing, pressed since the last step. BlockLeft and BlockRight: held down.</summary>
    public struct Pad
    {
        public Vector2 Move;
        public bool Left, Right, BlockLeft, BlockRight;
    }

    public enum Happening : byte { None, Step, Swing, Hit, Whiff, Clash, Fall, Gust, TimeUp, Block }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>Whose doing it is (on a Block, whoever blocked), or on a Hit or Fall, who it happened to.</summary>
        public int Who;
        /// <summary>The side of the rope it was on: 1 is towards +x, -1 towards -x.</summary>
        public int Side;
    }

    /// <summary>The numbers to tune the game with. Metres, seconds and degrees.</summary>
    public static class Rules
    {
        public const float Seconds = 90f;

        // The rope runs along z. Player 1 starts at the low end of it and looks towards +z, Player 2 the other way round.
        public const float Length = 13f, Start = 0.7f, End = 0.35f;

        // Walking. Feet land a Pace apart, and a step that was begun is finished.
        public const float Walk = 1.35f, Back = 1.05f, Quickness = 9f, Pace = 0.32f;
        /// <summary>Nobody gets closer than this.</summary>
        public const float Near = 1.3f;
        /// <summary>Leaning further than this, it takes all you have to stay up: walking slows down and stops.</summary>
        public const float Unsteady = 8f, Stuck = 24f;
        /// <summary>A foot lands this much of a Pace before the body is in the middle of both again.</summary>
        public const float Lands = 0.15f;
        /// <summary>How much every step rocks you.</summary>
        public const float StepSway = 2.7f;

        // Balance. Up to Steady you come upright by yourself; beyond it, gravity pulls harder the further you lean.
        public const float Steady = 6.5f, Settle = 3.5f, Calm = 3.6f, Gravity = 5.8f, Drag = 1.7f, FallAt = 42f;
        /// <summary>What leaning into it with A or D does.</summary>
        public const float Effort = 205f;

        // Swinging. The stick is drawn back first, which is what the rival can see coming.
        public const float Contact = 0.36f, SwingTime = 0.74f, ClashTime = 0.42f;
        /// <summary>A click this long before a swing is over still counts.</summary>
        public const float Early = 0.16f;
        /// <summary>From one player to the other.</summary>
        public const float Reach = 2.05f, ClashReach = 2.5f;
        /// <summary>From this far into a swing until it lands, the sticks can cross. They clash if the other has been swinging on the same side of the rope for at least ClashFrom.</summary>
        public const float Cross = 0.30f, ClashFrom = 0.04f;
        /// <summary>How hard a hit tips you at first and in the end, when legs are tired, and how fast it sends you back along the rope.</summary>
        public const float Push = 58f, LatePush = 92f, Shove = 1.1f;
        /// <summary>What swinging does to your own balance. Missing takes more out of you.</summary>
        public const float SwingSway = 7f, MissSway = 10f;

        // Blocking. The stick is held upright on one side, and stops whatever comes there.
        /// <summary>How long it takes to get it up, and down again. Changing sides takes both.</summary>
        public const float GuardUp = 0.1f;
        /// <summary>All that weight on one side tips you that way, this hard, for as long as you hold it: nobody can hide behind it.</summary>
        public const float GuardLean = 42f;
        /// <summary>How much slower you walk with it up, and how much of a hit still gets through.</summary>
        public const float GuardWalk = 0.5f, GuardLeaks = 0.2f;

        // The wind. It gets up towards the end, so that nobody can wait it out.
        public const float Breeze = 5f, Gale = 95f, GaleFrom = 40f;

        /// <summary>How long after the fall the round is over.</summary>
        public const float FallTime = 0.9f;
        /// <summary>Two who fall this close together both lose.</summary>
        public const float Together = 0.25f;
    }
}
