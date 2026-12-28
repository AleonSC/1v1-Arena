namespace Bmx.Sim
{
    /// <summary>Big Air in numbers: metres, seconds, degrees and points.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 60f;
        public const int Fine = 2; // so often a step is cut, for the steep parts
        public const float Seconds = 120f, Grace = 6f; // the round, and how long whoever is still in the air gets after it

        // Rolling
        public const float Cruise = 9.5f, Sprint = 12.5f, Slow = 3f, Push = 8f, Brake = 15f, Drag = 0.5f;
        public const float Hard = 14.5f, HardPush = 14f; // pedalling harder: how fast that gets, and how quickly
        public const float Turn = 175f, FastTurn = 105f; // a second, standing still and at a sprint
        public const float Gravity = 11f, Climb = 0.55f; // on a ramp it pulls only this much of that, so speed lasts

        // Getting off the ground
        public const float Hop = 4.6f, Pop = 1.9f, Charge = 0.4f, PopLasts = 0.22f, EarlyPop = 0.5f; // a jump on the flat, what it adds at the top of a ramp, how long to crouch for all of it, how long letting go counts, and what's left of it at the lip if that was too early
        public const float Bunny = 0.5f; // a bunny hop: so much of a full jump, without any crouching
        public const float Glued = 0.3f; // shorter flights than this aren't any
        public const float Inward = 0.5f, Lift = 0.94f; // off the wall: how fast back in, and how much of the speed goes up

        // In the air
        public const float Spin = 430f, Flip = 400f, Settle = 9f, Lead = 0.13f; // a second; how firmly it comes to rest, and how far ahead it looks for where
        public const float Barspin = 0.45f, Tailwhip = 0.72f, Reach = 0.22f; // how long they take; Reach: out to a superman, and back again
        public const float FlipSlack = 52f, SpinSlack = 58f, Sloppy = 30f; // off by more: down you go. By more than Sloppy: half the points
        public const float TrickSlack = 0.86f; // so much of a trick is enough
        public const float Waits = 0.3f; // a press that comes too early, on the ramp or during another trick, counts for so long, or as long as it's held

        // Rails
        public const float Near = 0.75f, Below = 0.45f, Above = 0.5f, GrindSpeed = 7.5f, OffRail = 2.6f, OffHop = 5.4f;

        // Points
        public const int HalfTurn = 100, Backflip = 500, Bars = 150, Whip = 300, Super = 100, SuperSecond = 350, Rail = 100, RailSecond = 260, AirSecond = 150;
        public const float AirFrom = 1.1f; // seconds up before the height itself is worth something
        public const float Link = 1.5f; // on the ground, before a combo is yours
        public const int MostTimes = 8;
        public const float Stale = 0.4f, Stalest = 0.3f; // what a trick loses for every time it was among your last eight
        public const float Hot = 2f, HotFirst = 12f, HotLasts = 18f; // the gold spot: times this; when the first one lights up, and for how long each does

        // Going down
        public const float Down = 1.7f, Safe = 3f; // on the floor, and how long nobody can knock you over afterwards
        public const float Slither = 3.4f; // how fast they come sliding down off the wall
        public const float Touch = 1.05f, TouchHigh = 1.3f, Faster = 1.2f, Taken = 0.5f; // how close is a hit, by how much the winner has to be faster, and what they get of the other's combo
    }
}
