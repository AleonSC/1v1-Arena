namespace Sunder.Sim
{
    /// <summary>The buttons, with the same numbers as Fighting.Pad: that is how they arrive.</summary>
    public static class Btn
    {
        public const int L = 1, R = 2, U = 4, D = 8, Strike = 16, Blast = 64, Power = 128, Dash = 256, Guard = 1024, Rise = 2048, Sink = 4096, Sense = 8192, Change = 16384, Revenge = 32768;
        public const int Move = L | R | U | D | Rise | Sink;
    }

    /// <summary>What sets the two fighters apart. Everything else in Rules is the same for both.</summary>
    public sealed class Nature
    {
        public string Name, Beam, Finale;
        /// <summary>The names of the five forms, from the first to the last.</summary>
        public string[] Forms;
        public float Hurts, Speed, Homing;
        /// <summary>Bolts per tap, and what each does.</summary>
        public int Bolts;
        public float BoltDamage;
    }

    /// <summary>Every number to tune. Times are in frames, 60 a second; distances in metres.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // ---- the void: no further out, up or down than this from its middle and its lowest spot
        public const float Radius = 75f, Roof = 46f, BodyRadius = 0.62f, BodyTop = 1.5f, Middle = 1.05f;

        // ---- what is special about the stages
        /// <summary>How much whoever flies at the black hole is sped up with every step.</summary>
        public const float HolePull = 1.15f;
        /// <summary>How near the star has to be to warm, and to burn; and what that gives and takes with every step.</summary>
        public const float StarWarm = 16f, StarHot = 3.2f, StarKi = 0.55f, StarBurn = 1.1f;
        /// <summary>How far behind the other one the gate lets go of somebody.</summary>
        public const float GateBehind = 4.5f;
        /// <summary>What bouncing off a crystal takes off the life of a bolt.</summary>
        public const int BounceCost = 15;

        // ---- the fighters
        public const float Health = 1900f, Full = 100f;
        public const int Top = 4;
        public static readonly Nature[] Natures =
        {
            new Nature { Name = "KILN", Beam = "Furnace Breath", Finale = "ERUPTION", Forms = new[] { "Clay", "Ember", "Forge", "Obsidian", "White Heat" }, Hurts = 0.96f, Speed = 0.97f, Homing = 0.9f, Bolts = 1, BoltDamage = 15f },
            new Nature { Name = "TARN", Beam = "Glacier Lance", Finale = "MAELSTROM", Forms = new[] { "Shallows", "Current", "Frost", "Storm", "The Deep" }, Hurts = 1.04f, Speed = 1.04f, Homing = 1.7f, Bolts = 2, BoltDamage = 7.5f },
        };
        /// <summary>What each form multiplies damage and speed by.</summary>
        public static readonly float[] FormHurts = { 1f, 1.1f, 1.21f, 1.34f, 1.5f }, FormSpeed = { 1f, 1.05f, 1.1f, 1.15f, 1.22f };

        // ---- flying
        /// <summary>FlyPush: how soon it goes where the buttons say. FlyStop: the same once they are let go, so that it glides to a halt.</summary>
        public const float FlySpeed = 14f, FlyPush = 0.19f, FlyStop = 0.12f, DashSpeed = 36f, DashPush = 0.2f, DashCost = 0.22f, RushSpeed = 50f, RushCost = 6f;
        public const int StepTime = 16, StepSafe = 11, RushTime = 42;
        public const float StepSpeed = 40f, StepCost = 8f;
        /// <summary>A long dash at the other one eases off this close to them, and is over this close.</summary>
        public const float DashStop = 1.6f, DashThere = 2.4f;
        /// <summary>How fast a fighter turns to face the other one: how much of what is left, and at most how many degrees.</summary>
        public const float Turn = 0.5f, TurnMost = 22f;
        /// <summary>So many times as high above (or below) as it is far away: from the first on it turns less, from the second on not at all.</summary>
        public const float Steep = 1.5f, Steepest = 3.5f;
        /// <summary>How long a button pressed too early is kept for. The time that a blow holds everything still doesn't count.</summary>
        public const int Early = 12;
        /// <summary>Two buttons pressed within so many frames of each other are pressed together.</summary>
        public const int Together = 5;

        // ---- energy, and the surge that forms are bought with
        public const float Regen = 0.1f, Gather = 0.62f, SurgeRegen = 1.5f / 60f, SurgeGather = 5f / 60f, SurgeDealt = 0.085f, SurgeTaken = 0.13f;
        public const int GatherStart = 10;

        // ---- fists
        public const float Reach = 3.4f, Close = 1.55f;
        public const int Combo = 5;
        public static readonly int[] StrikeAt = { 6, 6, 7, 7, 10 }, StrikeNext = { 13, 13, 14, 15, 99 }, StrikeEnd = { 20, 20, 22, 23, 34 };
        public static readonly float[] StrikeDamage = { 13f, 13f, 15f, 16f, 30f };
        /// <summary>Strike let go of within this many frames is a light blow. Held for longer it winds up a smash. TapOn: the same after the first blow of a combo.</summary>
        public const int Tap = 12, TapOn = 16;
        public const int StrikeStun = 21, SmashAt = 9, SmashEnd = 36, SmashHold = 42, ParryWindow = 8, ParryStun = 36, BreakStun = 66;
        public const float SmashDamage = 42f, SmashMore = 46f, SmashLunge = 44f, SmashReach = 3.6f, FlingSpeed = 38f, FlingMore = 16f;

        // ---- the chase after a smash, and the way out of it
        public const int ChaseWindow = 22, ChaseHide = 9, ChaseHit = 19, ChaseEnd = 40, CounterFrom = 8, Fumble = 16;
        public const float ChaseCost = 20f, CounterCost = 22f, ChaseDamage = 34f;
        /// <summary>Flying after them instead: what it costs, how slow they have to be for the blow, and how many hits in a row they may have taken by then.</summary>
        public const float HomingCost = 10f, HomingSlow = 18f;
        public const int HomingMost = 5;
        /// <summary>Appearing behind someone who isn't flying anywhere, from how close, and for what.</summary>
        public const float AssaultReach = 16f, AssaultCost = 20f;

        // ---- not being hit
        /// <summary>A guard raised just in time: behind them, who stand there for so long.</summary>
        public const float SlipCost = 10f;
        public const int SlipStun = 22;
        /// <summary>The stance that turns blows aside: ready after so many frames, and what it takes a frame, for a blow, for a bolt, and a frame against a beam.</summary>
        public const int SenseAt = 4;
        public const float SenseFrom = 12f, SenseDrain = 0.35f, SenseBlow = 10f, SenseBolt = 3f, SenseBeam = 1.2f;
        /// <summary>Hitting back in the middle of being hit: for energy at any time, or for nothing at the very moment, with one try in so many frames.</summary>
        public const float RevengeCost = 50f, RevengeDamage = 24f, RevengeReach = 5f;
        public const int SuperWindow = 5, SuperLock = 26;

        // ---- blasts
        public const int TapTime = 13, AimTime = 48, BallTime = 34, CastTime = 15, CastNext = 9, BoltLife = 100, BeamAt = 9, BeamTime = 52, BeamMore = 24;
        public const float BoltSpeed = 58f, BoltFan = 0.1f, BoltCost = 4f, BoltRadius = 0.35f, BallCost = 9f, BallCostMore = 7f, BallDamage = 28f, BallDamageMore = 26f, BallRadius = 0.35f, BallRadiusMore = 0.45f, BeamSpeed = 120f, BeamLong = 150f, BeamCost = 24f, BeamCostMore = 18f, BeamRadius = 0.8f, BeamRadiusMore = 1f, BeamDamage = 2.3f, BeamDamageMore = 1.1f, BeamTurn = 0.0065f;
        public const int ClashTime = 305, ClashReady = 45; // hammering counts from ClashReady on: first both have to see what's going on
        public const float ClashPush = 0.06f, ClashDamage = 170f;

        // ---- going up a form, and the finales
        public const int AscendTime = 84, AscendLast = 132, AscendAt = 48;
        public const float AscendHeals = 70f, AscendReach = 12f;
        public const int UnleashShow = 48;
        public const int EruptFollow = 104, EruptAt = 130, EruptEnd = 160;
        public const float EruptRadius = 6.5f, EruptSpeed = 15f, EruptUnder = 3f, EruptDamage = 210f;
        public const int SwirlAt = 62, SwirlEnd = 172;
        public const float SwirlRadius = 11f, SwirlCore = 3.4f, SwirlPull = 24f, SwirlDamage = 1f, SwirlBurst = 170f, SwirlBurstRadius = 6.5f;

        // ---- what only the last form has
        /// <summary>White Heat: light blows it shrugs off, how long each takes to come back, and how long its fists burn.</summary>
        public const int Shell = 2, ShellBack = 130, BurnTime = 70;
        public const float Burn = 0.12f;
        /// <summary>The Deep: how long its mirror takes to come back, and how long it holds against a beam.</summary>
        public const int MirrorBack = 260, MirrorHold = 34;

        // ---- hitting things
        public const float GuardLets = 0.12f, GuardStrike = 5f, GuardSmash = 24f, GuardBeam = 0.5f, GroundDamage = 26f, StoneDamage = 22f, Smashing = 17f, Hard = 12f;
        public const int DownTime = 34, DownSafe = 18, FlungTime = 48, Recover = 24;
        public const float RecoverCost = 10f;
    }
}
