using Foresight;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>What a driver is pressing. The same as Controls.Drive.</summary>
    public struct Pedals
    {
        /// <summary>-1 = full left, 1 = full right; the others 0 to 1.</summary>
        public float Steer, Gas, Brake;
        public bool Drift, Nitro;
        /// <summary>The three gadgets, one bit each. They go off when pressed, not while held.</summary>
        public int Use;

        /// <summary>All of it in one number, for the line.</summary>
        public int Pack() =>
            Mathf.RoundToInt(Mathf.Clamp(Steer, -1f, 1f) * 127f) + 127 | Mathf.RoundToInt(Mathf.Clamp01(Gas) * 31f) << 8 | Mathf.RoundToInt(Mathf.Clamp01(Brake) * 31f) << 13
            | (Drift ? 1 << 18 : 0) | (Nitro ? 1 << 19 : 0) | (Use & 7) << 20;
        /// <summary>The gadgets in there.</summary>
        public const int Taps = 7 << 20;

        public static Pedals Unpack(int bits) => new Pedals
        {
            Steer = Mathf.Clamp(((bits & 255) - 127) / 127f, -1f, 1f), Gas = (bits >> 8 & 31) / 31f, Brake = (bits >> 13 & 31) / 31f,
            Drift = (bits >> 18 & 1) != 0, Nitro = (bits >> 19 & 1) != 0, Use = bits >> 20 & 7,
        };

        public void Sync(Tape t)
        {
            t.Do(ref Steer); t.Do(ref Gas); t.Do(ref Brake);
            int keys = (Drift ? 1 : 0) | (Nitro ? 2 : 0) | Use << 2;
            t.Do(ref keys);
            Drift = (keys & 1) != 0; Nitro = (keys & 2) != 0; Use = keys >> 2;
        }
    }

    public enum Happening : byte
    {
        None,
        // Driving. Who: a car, see ChaseSim.Cars. What: how hard.
        Crash, Ram, Smash, Launch, Land, Splash, Back, NearMiss, Honk, Nitro, Dead, Alive,
        // The cop's gadgets.
        SpikesOut, SpikesDown, Popped, Mended, BlockSet, BlockHit, HeliOut, HeliOver,
        // The robber's.
        OilOut, Slipped, SmokeOut, Disguised, Unmasked,
        // The job.
        Grabbed, ExitsOpen, Lost, Spotted, TipOff, Cornered,
        /// <summary>Pressed a gadget that isn't ready. What: which.</summary>
        NotReady,
        // The end.
        Escaped, Wrecked, Busted, Sealed,
    }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float What; public int Who; }

    /// <summary>How it ended. The first is the robber's win, the others are the cop's.</summary>
    public enum Ending { None, Escaped, Wrecked, Busted, Sealed }

    /// <summary>The numbers to tune the game with. Metres, seconds, and 100 is a whole car.</summary>
    public static class Rules
    {
        public const float Seconds = 180f;
        public const int Cop = 0, Robber = 1;

        // ---- The job.
        /// <summary>Bags to get before the ways out open, and how many places have one.</summary>
        public const int Bags = 4;
        /// <summary>Stop in the ring this long. It goes by the car's speed: all of it below Slow, nothing above Fast.</summary>
        public const float LoadTime = 2f, LoadReach = 8f, LoadSlow = 6f, LoadFast = 15f;
        /// <summary>The cop starts this much later.</summary>
        public const float HeadStart = 2.5f;

        // ---- The arrest. The robber nearly standing still, the cop right beside them.
        public const float BustTime = 2.5f, BustReach = 7.5f, BustSpeed = 4.5f, BustCopSpeed = 11f, BustSlack = 0.7f;

        // ---- Damage. A hit counts by the speed the two come together at.
        public const float RamFrom = 3.5f, RamHurt = 1.05f, WallFrom = 10f, WallHurt = 0.4f, TrafficFrom = 8f, TrafficHurt = 0.35f, HurtMost = 20f, HurtAgain = 0.45f;
        /// <summary>The cop's own car takes this share of it. At 0 the engine is dead for a while, and then it's as new.</summary>
        public const float CopHurt = 0.55f, CopDead = 4f;
        public const float SplashHurt = 12f, SplashTime = 2.1f;

        // ---- Nitro.
        public const float NitroUse = 0.36f, NitroRest = 0.028f, NitroDrift = 0.20f, NitroMiss = 0.12f, NitroMissReach = 2.1f, NitroMissSpeed = 17f;

        // ---- Who sees whom. Without a clear view the cop only knows where they last were, but somebody rings in now and then.
        public const float SeeFar = 120f, SeeNear = 22f, LoseTime = 1.4f, TipEvery = 13f;

        // ---- The cop's gadgets: spikes, roadblock, helicopter. The robber's: oil, smoke, disguise.
        public static readonly float[] CopRest = { 11f, 20f, 26f }, RobberRest = { 10f, 15f, 21f };
        /// <summary>What's ready at the start: the rest have to load first.</summary>
        public static readonly float[] CopStart = { 4f, 9f, 12f }, RobberStart = { 0f, 4f, 9f };

        public const float SpikeFlight = 0.75f, SpikeThrow = 27f, SpikeWide = 4.6f, SpikeDeep = 0.55f, SpikeTime = 9f, FlatTime = 6.5f, FlatSpeed = 0.68f, FlatGrip = 0.74f;
        public const float BlockNear = 42f, BlockFar = 125f, BlockTime = 15f, BlockWarn = 0.9f, BlockSlow = 0.5f, BlockHurt = 14f, BlockGap = 2.5f;
        public const float HeliCome = 1.6f, HeliTime = 11f;
        public const float OilTime = 14f, OilReach = 3.7f, OilSafe = 1.2f, SlipTime = 1.7f;
        public const float SmokeTime = 3f, SmokeLast = 6.5f, SmokeEvery = 0.16f, SmokeReach = 6.5f;
        public const float DisguiseTime = 9f, DisguiseBump = 6f;

        // ---- Traffic.
        public const int Traffic = 16;
        public const float TrafficSpeed = 11.5f, PullOver = 42f, WreckTime = 7f;
    }
}
