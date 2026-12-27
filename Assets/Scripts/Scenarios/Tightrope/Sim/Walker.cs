using UnityEngine;

namespace Wire.Sim
{
    public enum Blow : byte { Coming, Hit, Miss, Clash, Blocked }

    /// <summary>One of the two on the rope. Left and right are their own.</summary>
    public sealed class Walker
    {
        /// <summary>How far along the rope from their own end, and how fast they go.</summary>
        public float Along = Rules.Start, Speed;
        /// <summary>How far they lean, to the right if it's more than 0, and how fast that changes.</summary>
        public float Lean, Tilt;
        /// <summary>The key they lean with, -1 to 1.</summary>
        public float Effort;

        /// <summary>The side they swing at: -1 left, 1 right, 0 not at all. Then how long ago it began, what became of it, and how long ago that was.</summary>
        public int Side;
        public float Swing;
        public Blow Blow;
        public float Since;

        /// <summary>The side they hold their stick up on: -1 left, 1 right, 0 neither. Raised: how far up it is, 0 to 1. Jarred: seconds since it stopped a swing.</summary>
        public int Guard;
        public float Raised, Jarred = 9f;

        /// <summary>Seconds since they were hit, and the side it came from.</summary>
        public float Hurt = 9f;
        public int HurtSide;

        /// <summary>Seconds since they fell off, or less than 0 while they're up.</summary>
        public float Fallen = -1f;

        public bool Up => Fallen < 0f;
        public bool Swinging => Side != 0;
        /// <summary>Drawn back or on its way, so it can still hit, and stop another stick.</summary>
        public bool Live => Side != 0 && Blow == Blow.Coming;

        /// <summary>Whether the other stick stopped theirs.</summary>
        public bool Stopped => Blow == Blow.Clash || Blow == Blow.Blocked;
        /// <summary>Whether the stick is all the way up, so that nothing gets past on that side.</summary>
        public bool Blocks => Guard != 0 && Side == 0 && Raised >= 1f;

        internal int Next; // clicked early
        internal float NextLeft;
        internal int Asked; // the side to block, and which of the two were held last time
        internal bool HeldLeft, HeldRight;
    }
}
