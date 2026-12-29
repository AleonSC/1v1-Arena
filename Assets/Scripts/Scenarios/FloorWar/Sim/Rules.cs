using UnityEngine;

namespace Toys.Sim
{
    /// <summary>What a squad is made of. Rifles bring the man with the mine detector along: he has no gun.</summary>
    public enum Kind : byte { Rifles, Rockets, Crawlers }

    /// <summary>What a soldier is doing. Gone: dead, or not back from the box yet. Held: in Mom's hand.</summary>
    public enum Act : byte { Gone, Stand, Run, Shoot, Throw, Defuse, Down, Held }

    public enum Verb : byte { None, Go, Special, Freeze }

    /// <summary>One thing a player wants done. The war checks it, whoever it comes from.</summary>
    public struct Order
    {
        public Verb What;
        public int Squad;
        public Vector2 At;
        /// <summary>Freeze: whether to, or to carry on.</summary>
        public bool On;

        public static Order Go(int squad, Vector2 at) => new Order { What = Verb.Go, Squad = squad, At = at };
        public static Order Special(int squad, Vector2 at) => new Order { What = Verb.Special, Squad = squad, At = at };
        public static Order Freeze(bool on) => new Order { What = Verb.Freeze, On = on };
    }

    /// <summary>What came of it.</summary>
    public enum Answer : byte { Done, NotReady, TooFar, Nobody, TooMany, NotNow }

    public enum Happening : byte
    {
        None, Shot, Rocket, Grenade, Boom, Died, Mine, MineFound, Smashed, Taken, Lost, Back, Wiped, Froze, Thawed,
        MomComing, MomHere, MomGone, Caught, DogUp, DogGrab, DogGone, VacuumUp, VacuumOff, Sucked, LampClick, LampOn, LampOff, Melted, Leading, Won,
        TrainCalls, TrainGoes, TrainStops, Boarded, RunOver, WaterUp, WaterOn, WaterOff, Washed,
    }

    public enum Death : byte { Shot, Blast, Dog, Vacuum, Lamp, Train, Water }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>A soldier (see War.Man), a side or a spot: whatever it is about.</summary>
        public int Who;
        /// <summary>Whom he shot at, how he died, or how much of it.</summary>
        public int What;
        public Vector2 At, To;
    }

    /// <summary>The numbers to tune the game with. Seconds, and the living room's metres: a soldier is 10 cm tall, as he is drawn (see ToyMen.Size), and has 100 health.</summary>
    public static class Rules
    {
        // ---- how it's won
        public const float Seconds = 240f;
        /// <summary>Holding two of the three spots is worth 1 a second, all three 2.</summary>
        public const float ToWin = 75f;
        /// <summary>Seconds that one soldier needs to take a spot from nobody, and how much faster each of his friends makes it.</summary>
        public const float TakeTime = 5f, TakeMore = 0.35f;

        // ---- the soldiers
        public const int Squads = 3, Men = 5, PerSide = Squads * Men, All = PerSide * 2;
        /// <summary>How many more are in each box, how fast they come out, how close a squad has to be for it, and how long a squad that is wiped out is away.</summary>
        public const int Reserve = 25;
        public const float RefillEvery = 1.8f, RefillNear = 0.45f, Regroup = 8f, March = 0.3f;
        public const float Health = 100f, Mend = 12f, Body = 0.026f, Gap = 0.078f;
        public static readonly float[] Speed = { 0.25f, 0.21f, 0.14f };

        // ---- shooting: by kind
        public static readonly float[] Range = { 0.95f, 1.2f, 1.1f }, Reload = { 1.7f, 10f, 2.6f };
        public const float RocketNear = 0.28f, RifleHit = 25f, HitClose = 0.5f, HitFar = 0.2f;
        /// <summary>What's left of the chance to hit: somebody behind cover, somebody lying down, somebody who runs, and by somebody who runs.</summary>
        public const float BehindCover = 0.32f, Lying = 0.6f, Running = 0.75f, OnTheRun = 0.45f;
        /// <summary>How close to cover it helps.</summary>
        public const float Hug = 0.115f;
        public const float RocketSpeed = 1.5f, RocketBlast = 0.12f, RocketHit = 34f, RocketEdge = 5f, BlockBlast = 60f, BlockHealth = 230f, BlockHit = 5f;

        // ---- crawlers: how close they are seen from, also by the man with the detector, how long after a shot, and what a shot from hiding does
        public const float Spotted = 0.40f, Detected = 0.62f, Shown = 3.4f, Ambush = 75f;

        // ---- specials
        public static readonly float[] Recharge = { 18f, 22f, 14f };
        public const float GrenadeRange = 0.85f, GrenadeTime = 0.95f, GrenadeBlast = 0.17f, GrenadeHit = 82f, GrenadeEdge = 12f;
        public const float BarrageRange = 1.5f, BarrageStray = 0.075f;
        public const int MostMines = 3;
        public const float MineArm = 1.2f, MineStep = 0.055f, MineBlast = 0.16f, MineHit = 130f, MineEdge = 45f, MineFind = 0.42f, DefuseTime = 1.1f;

        // ---- Mom: warning, looking, leaving; how far her light reaches, how fast it moves, and how long you may still move in it
        public const float MomWarn = 3.2f, MomLooks = 6.5f, MomLeaves = 0.8f, Beam = 0.42f, BeamSpeed = 0.75f, Grace = 0.28f, HandTime = 1.5f, InBox = 7f;

        // ---- the dog
        public const float DogWarn = 2.4f, DogSpeed = 0.85f, DogBump = 0.085f, DogDown = 1.6f;
        // ---- the vacuum cleaner: half as wide and as deep as its mouth
        public const float VacuumWarn = 3.2f, VacuumSpeed = 0.55f, VacuumWide = 0.15f, VacuumDeep = 0.10f, Lane = 0.30f;
        // ---- the lamp: how far its heat reaches, how long until somebody melts, how long to cool down
        public const float LampFirst = 28f, LampEvery = 30f, LampLasts = 9f, LampClick = 1.2f, LampReach = 0.185f, MeltTime = 4.2f, CoolTime = 7f;
        // ---- the train: how long it waits at a stop, how long before it leaves it whistles, how fast it goes and gets there, and how often it goes round once more
        public const float TrainWaits = 15f, TrainWarn = 3f, TrainSpeed = 0.5f, TrainPull = 0.55f, TrainAgain = 0.4f;
        // ---- the sprinkler: half as wide and as deep as where its water comes down, how fast that moves, and how long somebody stands it
        public const float WaterWarn = 3.4f, WaterSpeed = 0.32f, WaterWide = 0.80f, WaterDeep = 0.07f, WashTime = 0.34f;
    }
}
