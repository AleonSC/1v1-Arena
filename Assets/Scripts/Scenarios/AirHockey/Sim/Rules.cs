using UnityEngine;

namespace Hockey.Sim
{
    /// <summary>What a player holds after the puck runs over a token.</summary>
    public enum Power : byte { None, Fire, Ghost, Shield, Giant, Freeze, Split }

    /// <summary>What the table itself gets up to.</summary>
    public enum Twist : byte { None, Bumpers, Portals, Hole, Slide, Mill, Wide }

    public enum Phase : byte { Drop, Play, Goal, Over }

    public enum Happening : byte
    {
        None, Rail, Post, Strike, Bumper, PortalIn, PortalOut, HoleIn, HoleOut, Mill, Goal, Dropped, TokenOut, TokenGone, Taken, Used,
        Blocked, FireShot, FireStop, Thawed, Blown, Warn, TwistOn, TwistOff, Golden, Won,
    }

    /// <summary>
    /// Something that happened, for the picture and the sound to react to. Who: a player, or -1. What: how hard a hit was (0..1),
    /// or which power-up or twist it's about.
    /// </summary>
    public struct Moment { public Happening Kind; public Vector2 At; public int Who; public float What; }

    /// <summary>
    /// What a player wants. Direct (a mouse): Aim is where the mallet should be. Otherwise (keys, a stick): Aim is which way to go,
    /// at most 1 long.
    /// </summary>
    public struct Pad { public Vector2 Aim; public bool Direct, Use; }

    /// <summary>The numbers to tune the game with. Metres and seconds; Player 1 has the end at y (Unity's z) below 0.</summary>
    public static class Rules
    {
        public const int StepsPerSecond = 120;
        public const float Dt = 1f / StepsPerSecond;

        public const int GoalsToWin = 7;
        public const float MatchSeconds = 150f, DropSeconds = 0.8f, GoalSeconds = 1.7f;

        // The table. Art/AirHockey/base.py and Resources/AirHockey/Hockey.cginc have the same numbers.
        public const float HalfWidth = 0.78f, HalfLength = 1.45f, Corner = 0.19f, GateReach = HalfWidth - Corner;
        public const float GoalHalf = 0.26f, WideGoalHalf = 0.45f, GoldenGrowth = 0.005f, GateSpeed = 0.55f, SlideRate = 1.5f;

        public const float PuckRadius = 0.06f, PuckDrag = 0.2f, RailBounce = 0.93f, MalletBounce = 0.82f, PuckTop = 6f, HitTop = 0.9f;
        /// <summary>A puck left on one side this long is blown back over the middle, so nobody can sit on a lead.</summary>
        public const float SevenSeconds = 7f, BlowSpeed = 2.4f;

        public const float MalletRadius = 0.075f, MalletTop = 6f, MalletGrip = 32f, KeySpeed = 2.7f, KeyGrip = 15f;

        // Power-ups.
        public const float FirstToken = 5f, TokenWait = 6f, TokenWaitMore = 4f, TokenLife = 12f, TokenRadius = 0.055f;
        public const float FireReady = 6f, FireSpeed = 8.6f, FireTime = 1.5f, KnockSpeed = 3.2f, StunTime = 0.45f;
        public const float GhostTime = 4.5f, ShieldTime = 15f, GiantTime = 8f, GiantRadius = 0.125f, FreezeTime = 1.4f, SplitTime = 9f, SplitAngle = 24f;

        // Twists.
        public const float FirstTwist = 14f, CalmTime = 8f, WarnTime = 2.5f, TwistTime = 17f, RiseTime = 0.5f;
        public const float BumperRadius = 0.066f, BumperKick = 3.4f;
        public const float PortalRadius = 0.08f, PortalCatch = 0.05f;
        public const float HoleRadius = 0.2f, HolePull = 3.4f, HoleReach = 0.62f, HoleCatch = 0.05f, HoleHold = 0.65f, HoleSpit = 3.6f;
        public const float MillReach = 0.31f, MillThick = 0.019f, MillRate = 2.5f;

        /// <summary>Where bumpers come up and where the two portals open. Each is the same seen from either end.</summary>
        public static readonly Vector2[][] BumperSpots =
        {
            new[] { new Vector2(0f, 0f), new Vector2(0.43f, 0.28f), new Vector2(-0.43f, -0.28f), new Vector2(-0.36f, 0.58f), new Vector2(0.36f, -0.58f) },
            new[] { new Vector2(0.29f, 0f), new Vector2(-0.29f, 0f), new Vector2(0f, 0.49f), new Vector2(0f, -0.49f) },
            new[] { new Vector2(0f, 0.23f), new Vector2(0f, -0.23f), new Vector2(0.48f, 0.42f), new Vector2(-0.48f, 0.42f), new Vector2(0.48f, -0.42f), new Vector2(-0.48f, -0.42f) },
        };

        public static readonly Vector2[] PortalSpots = { new Vector2(0.41f, 0.46f), new Vector2(-0.41f, 0.46f), new Vector2(0f, 0.60f) };

        public const int Layouts = 3;
        public static readonly Power[] Powers = { Power.Fire, Power.Ghost, Power.Shield, Power.Giant, Power.Freeze, Power.Split };
        public static readonly Twist[] Twists = { Twist.Bumpers, Twist.Portals, Twist.Hole, Twist.Slide, Twist.Mill, Twist.Wide };

        public static string Name(Power p) => p switch
        {
            Power.Fire => "FIREBALL", Power.Ghost => "GHOST PUCK", Power.Shield => "SHIELD", Power.Giant => "GIANT MALLET",
            Power.Freeze => "FREEZE", Power.Split => "THREE PUCKS", _ => "",
        };

        public static string Name(Twist t) => t switch
        {
            Twist.Bumpers => "BUMPERS", Twist.Portals => "PORTALS", Twist.Hole => "BLACK HOLE", Twist.Slide => "SLIDING GOALS",
            Twist.Mill => "WINDMILL", Twist.Wide => "WIDE GOALS", _ => "",
        };
    }
}
