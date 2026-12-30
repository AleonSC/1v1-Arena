using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>Every number to tune, in metres and seconds. Each player has a frame of their own: they stand at the origin, x is their right, y is up from the table, z is away from them.</summary>
    public static class Rules
    {
        public const float Seconds = 210f;

        // The big moment. Up over their heads, down on the table, and pieces everywhere.
        public const float Lift = 0.85f, Impact = 1.0f; // when the cube is all the way up, and when it hits
        public const float Free = 1.9f;                 // from here on there are pieces to be had

        // The table.
        public const float Unit = 0.05f;                // how wide one of the little cubes is
        public const float Middle = 0.58f;              // from a player to the middle of the table
        public const float High = 0.70f;                // how high the table stands
        public const float CubeZ = 0.37f, CubeY = 0.125f; // where they hold what's left of it
        public const float Near = 0.18f, Far = 0.53f, Narrow = 0.34f, Wide = 0.42f; // where pieces lie: from and to, and how far to either side there
        public const float Apart = 0.058f;              // how close two pieces lie at the least

        // The thump.
        public const float FirstCharge = 14f, Charge = 22f; // until the first one, and until the next
        public const float WindUp = 0.75f;              // their fist is up this long: time to hold on
        public const float Grace = 0.3f;                // online it waits this much longer at the most, to hear whether the joiner held on in time
        public const float TooEarly = 1f;               // whoever presses that before a fist is up can't hold on for this long. Every press starts it anew
        public const float Recover = 0.45f;             // and this long after it, their hands are of no use
        public const float Shaken = 0.55f;              // nor are the other's

        public const float OverSeconds = 2.4f;          // the winner shows it off
    }
}
