using Foresight;
using UnityEngine;

namespace Chute.Sim
{
    /// <summary>What falls or floats about up there.</summary>
    public enum Kind { Goose, Balloon, Blimp, Cow, Piano, Couch, Bath, Count }

    /// <summary>Every number to tune, in metres and seconds. y is how high above the ground something is.</summary>
    public static class Rules
    {
        // The drop.
        public const float Top = 3600f;           // where the plane is
        public const float Line = 420f;           // whoever has the parachute down here opens it, buckled or not
        public const float TooLow = 300f;         // no use catching it below this
        public const float Wide = 55f;            // how far from the middle the wind lets them get

        /// <summary>How far away the parachute is when they jump: it went first.</summary>
        public static readonly Vector3 HeadStart = new Vector3(0f, -46f, -26f);

        // Falling: spread out, and head first. Whoever has the parachute can't do either as well, so they can always be caught.
        public const float Slow = 44f, Fast = 70f;
        public const float SlowLaden = 48f, FastLaden = 66f;
        public const float Loose = 54f;           // the parachute by itself
        public const float Glide = 17f, GlideDiving = 12f, Laden = 0.92f; // sideways
        public const float Catching = 0.25f, CatchingFrom = 25f; // how much quicker they fall for every metre they're behind, from there on
        public const float CatchingMost = 14f;

        // Getting hold of it.
        public const float Reach = 1.6f;          // near enough to the loose parachute
        public const float Dropped = 0.55f;       // whoever just lost it has to wait this long
        public const float LungeFrom = 14f, LungeSpeed = 27f, LungeTime = 0.5f, LungeEvery = 1.7f, LungeHit = 1.7f;
        public const float Overshoot = 0.35f;     // a lunge into nothing: hands empty this long
        public const float Shoved = 0.7f;         // both without it: a lunge at each other
        public const float FirstLunge = 3f;       // not straight out of the plane: they're still side by side, and whoever shoved first would get the parachute
        public const float RollTime = 0.55f, RollSpeed = 19f, RollEvery = 2.3f;
        public const float RollSoon = 0.6f;       // whoever has just got it can roll after this. Not at once: they're still clicking, and would waste it
        public const float Whiff = 1.0f;          // lunged at somebody who rolled away
        public const float RollLate = 0.35f;      // online: a roll the joiner made in time counts even if it gets here this late

        // The buckles.
        public const int Buckles = 4;
        public const float Fasten = 4.6f;         // each

        // Both have hold of it.
        public const float TugTime = 3.8f, TugReady = 0.8f; // all of it, and how much of that is to see what is going on: tugs don't count yet
        public const float Pull = 0.06f, PullEvery = 0.07f; // what one tug is worth, and how quick they count
        public const float Surprise = 0.12f, PerBuckle = 0.12f; // where it starts: the one who grabs is two tugs ahead, every buckle takes that back
        public const float TugFall = 56f, TugGlide = 11f, TugArm = 0.62f, TugSpin = 210f;
        public const float Kicked = 0.9f;         // the loser of it is out this long
        public const float Safe = 0.9f;           // and nobody touches the winner that long

        // Things in the way.
        public const float Tumble = 1.1f;         // hit by one
        public const float Body = 0.7f;           // how big a player is
        public const float Ahead = 230f;          // how far below them things turn up
        public const float LayerEvery = 2.4f;     // seconds
        public const float Spread = 22f;          // how far from the middle of it all
        public const float GooseSpeed = 11f;
        public const float MadeUp = 1.5f, Blown = 9f;
        public const int Most = 48;               // things at once
        public const float NearMiss = 1.9f;
        public const float Boing = 15f;           // up they go, off a balloon

        public static float Size(Kind k) => k switch { Kind.Goose => 1.0f, Kind.Balloon => 7.5f, Kind.Blimp => 5.5f, Kind.Cow => 1.9f, Kind.Piano => 2.2f, Kind.Couch => 2.0f, _ => 1.8f };
        /// <summary>A blimp is this much longer than it is wide.</summary>
        public const float BlimpLong = 2.6f;
        public static bool Soft(Kind k) => k == Kind.Balloon || k == Kind.Blimp;

        // The end.
        public const float OpenTime = 2.6f;       // it opens, and the other one goes on down
        public const float LandTime = 6.2f;       // what the field looks like afterwards
    }

    /// <summary>What one player holds down for one step.</summary>
    public struct Pad
    {
        /// <summary>x: to the right, y: away from the camera.</summary>
        public Vector2 Move;
        public bool Dive;
        /// <summary>Pressed since the last step: lunge, roll or tug.</summary>
        public bool Grab;
        /// <summary>The joiner's machine says so: they had it, and nobody had hold of them, when they pressed that. See ChuteSim.Slipped.</summary>
        public bool InTime;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1 << 1 | 1 << 2;

        void Go(ref Press p) { p.Do(ref Dive); p.Do(ref Grab); p.Do(ref InTime); p.Do(ref Move, 8); }
        /// <summary>In one number, for the line.</summary>
        public long Pack() { var p = Press.Packing(); Go(ref p); return p.All; }
        public static Pad Unpack(long all) { var p = Press.Unpacking(all); var pad = new Pad(); pad.Go(ref p); return pad; }
        /// <summary>The same held down, but nothing pressed anew.</summary>
        public Pad Still => new Pad { Move = Move, Dive = Dive };
    }

    public enum Happening
    {
        None,
        /// <summary>Who has caught the loose parachute.</summary>
        Caught,
        /// <summary>It got loose. Who: who had it.</summary>
        Lost,
        /// <summary>Another buckle. What: how many now.</summary>
        Buckled,
        /// <summary>One came undone. What: how many are left.</summary>
        Unbuckled,
        Lunged, Rolled,
        /// <summary>Who lunged at somebody who rolled out of it.</summary>
        Whiffed,
        /// <summary>Who got shoved.</summary>
        Shoved,
        /// <summary>Both have hold of it. Who: who grabbed.</summary>
        Grappled,
        /// <summary>One tug. Who: whose.</summary>
        Tugged,
        /// <summary>Who has ripped it off the other.</summary>
        Ripped,
        /// <summary>Who has kicked the other off.</summary>
        KickedOff,
        /// <summary>Who hit something. What: its Kind.</summary>
        Hit,
        /// <summary>Who bounced off something. What: its Kind.</summary>
        Bounced,
        /// <summary>Just past it. What: its Kind.</summary>
        Close,
        /// <summary>Who has opened it.</summary>
        Opened,
        /// <summary>Who hit the ground. 2: both.</summary>
        Landed,
        Count
    }

    public struct Moment : IMoment
    {
        public Happening Kind;
        public int Who, What;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who << 5 | What << 7;
            t.Do(ref all);
            Kind = (Happening)Mathf.Min(all & 31, (int)Happening.Count - 1); Who = all >> 5 & 3; What = all >> 7 & 15;
            t.Do(ref At);
        }
    }
}
