using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>Every number to tune. Metres and seconds.</summary>
    public static class Rules
    {
        public const float Seconds = 180f;

        // ---- the kid
        public const float Gravity = 20f;
        public const float Run = 5.5f, Accel = 34f, Brake = 40f, AirAccel = 15f;
        public const float Jump = 7.2f, Coyote = 0.12f, JumpBuffer = 0.14f;
        /// <summary>Let go of the button on the way up, and gravity pulls this much harder: a tap is a hop.</summary>
        public const float CutShort = 2.1f;
        /// <summary>Radius of the body, and the middles of the three balls it is made of, above the soles.</summary>
        public const float Body = 0.24f, Low = 0.24f, Middle = 0.66f, High = 1.06f;
        /// <summary>How far above the soles a ledge can be and still be caught, and what counts as a step.</summary>
        public const float Reach = 1.5f, Step = 0.3f;
        /// <summary>Hands above the soles while hanging from something.</summary>
        public const float Hang = 1.5f, HangNear = 0.55f;
        /// <summary>Whoever is far behind runs a little faster: this much more, from Behind metres on, all of it at Behind + 14.</summary>
        public const float CatchUp = 0.07f, Behind = 8f;

        // ---- the lava
        /// <summary>From touching it to standing on the last safe spot again, and how long nothing can hurt you after that.</summary>
        public const float BurnTime = 1.35f, Ghost = 1.3f;
        /// <summary>When the carpet turns, far away and where they stand at the start.</summary>
        public const float MeltFar = 0.5f, MeltNear = 1.7f, MeltStart = 3.6f;
        /// <summary>How long something that floats carries you, and how long it takes to come up again.</summary>
        public const float SinkTime = 1.15f, RiseTime = 1.5f;
        public const float GeyserEvery = 3.6f, GeyserWarns = 1.1f, GeyserLasts = 0.9f, GeyserHigh = 2.7f, GeyserWide = 0.42f;
        public const float BurnerEvery = 2.6f, BurnerOn = 0.42f, BurnerWarns = 0.17f; // the last two are parts of the first

        // ---- hands
        public const float ShoveReach = 1.3f, ShovePush = 6.2f, ShoveLift = 2.6f, ShoveRest = 0.9f, ShoveStun = 0.4f;
        public const float Throw = 13.5f, ThrowLift = 2.4f, CushionPush = 5f, CushionStun = 0.45f;
        /// <summary>A cushion on the lava floats this long before it burns, and is back in its place after Gone.</summary>
        public const float CushionLasts = 9f, CushionGone = 3f;
        /// <summary>Landing on somebody's head.</summary>
        public const float Stomp = 8f;
    }
}
