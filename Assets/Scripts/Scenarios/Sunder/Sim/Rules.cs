namespace Sunder.Sim
{
    /// <summary>The buttons, with the same numbers as Fighting.Pad: that is how they arrive.</summary>
    public static class Btn
    {
        public const int L = 1, R = 2, U = 4, D = 8, Strike = 16, Smash = 32, Blast = 64, Power = 128, Dash = 256, Guard = 1024, Rise = 2048, Sink = 4096;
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

        // ---- the basin
        public const float Radius = 75f, Roof = 46f, BodyRadius = 0.62f, Middle = 1.05f;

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
        public const float StepSpeed = 40f, StepCost = 8f, BreakCost = 35f;
        /// <summary>A dash at the other one eases off this close to them. One that is still held goes on after a move, with this much energy.</summary>
        public const float DashStop = 1.6f, DashAgain = 10f;
        /// <summary>How fast a fighter turns to face the other one: how much of what is left, and at most how many degrees.</summary>
        public const float Turn = 0.5f, TurnMost = 22f;
        /// <summary>How long a button pressed too early is kept for. The time that a blow holds everything still doesn't count.</summary>
        public const int Early = 12;

        // ---- energy, and the surge that forms are bought with
        public const float Regen = 0.1f, Gather = 0.62f, SurgeRegen = 1.5f / 60f, SurgeGather = 5f / 60f, SurgeDealt = 0.085f, SurgeTaken = 0.13f;
        public const int GatherStart = 10;

        // ---- fists
        public const float Reach = 3.4f, Close = 1.55f;
        public const int Combo = 5;
        public static readonly int[] StrikeAt = { 6, 6, 7, 7, 10 }, StrikeNext = { 13, 13, 14, 15, 99 }, StrikeEnd = { 20, 20, 22, 23, 34 };
        public static readonly float[] StrikeDamage = { 13f, 13f, 15f, 16f, 30f };
        public const int StrikeStun = 21, SmashAt = 9, SmashEnd = 36, SmashHold = 46, ParryWindow = 8, ParryStun = 36, BreakStun = 66;
        public const float SmashDamage = 42f, SmashMore = 46f, SmashLunge = 44f, SmashReach = 3.6f, FlingSpeed = 38f, FlingMore = 16f;

        // ---- the chase after a smash, and the way out of it
        public const int ChaseWindow = 22, ChaseHide = 9, ChaseHit = 19, ChaseEnd = 40, CounterFrom = 8, Fumble = 16;
        public const float ChaseCost = 20f, CounterCost = 22f, ChaseDamage = 34f;

        // ---- blasts
        public const int TapTime = 13, AimTime = 48, CastTime = 15, CastNext = 9, BoltLife = 100, BeamAt = 9, BeamTime = 52, BeamMore = 24;
        public const float BoltSpeed = 58f, BoltCost = 4f, BoltRadius = 0.35f, BeamSpeed = 120f, BeamCost = 24f, BeamCostMore = 18f, BeamRadius = 0.8f, BeamRadiusMore = 1f, BeamDamage = 2.3f, BeamDamageMore = 1.1f, BeamTurn = 0.0065f;
        public const int ClashTime = 305, ClashReady = 45; // hammering counts from ClashReady on: first both have to see what's going on
        public const float ClashPush = 0.06f, ClashDamage = 170f;

        // ---- going up a form, and the finales
        public const int AscendTime = 84, AscendLast = 132, AscendAt = 48;
        public const float AscendHeals = 70f, AscendReach = 12f;
        public const int UnleashShow = 48;
        public const int EruptFollow = 104, EruptAt = 130, EruptEnd = 160;
        public const float EruptRadius = 6.5f, EruptSpeed = 15f, EruptDamage = 210f;
        public const int SwirlAt = 62, SwirlEnd = 172;
        public const float SwirlRadius = 11f, SwirlCore = 3.4f, SwirlPull = 24f, SwirlDamage = 1f, SwirlBurst = 170f, SwirlBurstRadius = 6.5f;

        // ---- what only the last form has
        /// <summary>White Heat: light blows it shrugs off, how long each takes to come back, and how long its fists burn.</summary>
        public const int Shell = 2, ShellBack = 130, BurnTime = 70;
        public const float Burn = 0.12f;
        /// <summary>The Deep: how long its mirror takes to come back, and how long it holds against a beam.</summary>
        public const int MirrorBack = 260, MirrorHold = 34;

        // ---- hitting things
        public const float GuardLets = 0.12f, GuardStrike = 5f, GuardSmash = 24f, GuardBeam = 0.5f, GroundDamage = 26f, ColumnDamage = 22f, Smashing = 17f;
        public const int DownTime = 34, DownSafe = 18, FlungTime = 48, Recover = 24;
        public const float RecoverCost = 10f;
    }
}
