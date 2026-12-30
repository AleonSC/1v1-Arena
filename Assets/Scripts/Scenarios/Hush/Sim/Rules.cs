using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        /// <summary>x = right, y = ahead, no longer than 1. Look: degrees to turn, x = right, y = up.</summary>
        public Vector2 Move, Look;
        public bool Fire, Ready, Hurry, Press;
    }

    public enum Phase : byte { Station, Boarding, Train }
    /// <summary>Quiet: a knife from behind, on the platform.</summary>
    public enum How : byte { None, Shot, Caught, Knifed, NextStop, Quiet }

    /// <summary>What somebody on the platform is up to.</summary>
    public enum Mood : byte { Calm, Phone, Curious, Telling, Scared, Hurt }

    /// <summary>How far somebody has got with reporting a player: on the way to a guard, on the way back with one, looking for the player there.</summary>
    public enum Tell : byte { None, Fetching, Bringing, Searching }

    /// <summary>What a player with a knife is doing.</summary>
    public enum Act : byte { None, Cut, Guard, Slip, Recoil, Hurt, Stagger, Down }

    public enum Happening : byte
    {
        None, Shot, Reload, Reloaded, HitRival, HitInnocent, HitWall, Smash, Noticed, Warned, Caught, Bandaged, Bump, TrainComing, TrainGone,
        LastTrain, Boarding, Knives, Swing, Cut, Blocked, Broken, Parried, Clash, Slip, LightsOut, Down, NextStop,
        Sneak, SneakMiss, Telling, GivenUp, // no more than 32: see HushState
    }

    /// <summary>Something that happened, for the picture and the sound to react to.</summary>
    public struct Moment
    {
        public Happening Kind;
        /// <summary>Who did it. On HitRival, Cut, Broken, Down, Caught: who it happened to. On Telling and GivenUp: who is looked for.</summary>
        public int Who;
        /// <summary>Which person or fixture, or how much of it. On Noticed: how suspicious a witness is by now, 1 to 3. On Telling: see Tell.</summary>
        public int What;
        public Vector3 At, Way;
    }

    /// <summary>The numbers to tune the game with. Seconds, metres and degrees; health goes from 100 to 0, attention from 0 to 1.</summary>
    public static class Rules
    {
        // ---- how long it takes
        /// <summary>The platform, the walk on to the train, and the ride to the next stop.</summary>
        public const float StationSeconds = 50f, BoardingSeconds = 3f, TrainSeconds = 47f, Seconds = StationSeconds + BoardingSeconds + TrainSeconds;

        // ---- the platform
        public const int People = 80, Police = 4, Sitters = 8;
        public const float Stroll = 1.75f, Hurry = 3.7f, ReadyWalk = 1.15f, Quickness = 11f, Body = 0.26f, Tall = 1.76f;
        public const float LookUp = 40f, LookDown = 45f;

        // The pistol: how far shots stray, in degrees. Standing still and steady they go exactly where one aims.
        public const float ReadyStill = 0f, ReadyStroll = 3.4f, HipStill = 4f, HipStroll = 5.5f, HurryStray = 9.5f, Kick = 3.4f, Settle = 5.5f, Loosen = 24f, MostStray = 10f;
        public const float Again = 0.7f, ReloadTime = 1.8f, Bullet = 34f;
        /// <summary>After a hit the coat's lining holds for a moment: a shot in that time doesn't count.</summary>
        public const float Lining = 3.5f;
        public const int Magazine = 6;

        // Trains that don't stop. While one roars through, nobody notices anything.
        public const float FirstTrain = 12f, TrainEvery = 16f, TrainJitter = 1.5f, Warning = 6f, Roar = 4.4f, LoudFrom = 0.5f, LoudTo = 3.9f;
        public const int Trains = 2;
        /// <summary>The last one stops, this long before everybody gets on.</summary>
        public const float LastTrain = 5f;

        // A shot is only noticed close by: within ShotNear of it, or ShotSeen by whoever is looking; MoreNear and MoreSeen further for every one they noticed before.
        // The first makes them curious, the second suspicious, and with the third they go and fetch a guard.
        public const float ShotNear = 2.6f, MoreNear = 0.7f, ShotSeen = 3.4f, MoreSeen = 1.3f;
        public const int Enough = 3;
        /// <summary>How long it takes somebody to forget one shot, and how much further and wider they look for each until then. They also count for more: Keener.</summary>
        public const float CalmTime = 13f, MoreFar = 1.3f, MoreWide = 13f, Keener = 0.35f;
        /// <summary>Metres a second to the guard and back; how long it takes to tell them; and how long the guard looks round.</summary>
        public const float TellRun = 2.7f, TellTime = 1.3f, SearchTime = 5f;
        /// <summary>Within Area of where they shot, a guard who has got there and can see a player from GuardFar knows them: the bar fills by Found a second. Anywhere else they are one of many. A guard needs GuardWait to grasp what it's about.</summary>
        public const float Area = 5.5f, GuardFar = 7f, Found = 0.75f, GuardWait = 1.5f;

        // Attention. What each witness adds, every second.
        public const float SeenHurry = 0.026f, SeenBlood = 0.011f, SeenReady = 0.018f;
        public const float InnocentHit = 0.45f, SmashNear = 0.16f, SmashReach = 3.2f, BumpCost = 0.03f, PoliceCount = 2.5f;
        /// <summary>How fast it is forgotten, once nothing odd has happened for a while; twice that while nobody is looking.</summary>
        public const float Forget = 0.032f, ForgetWait = 1.4f, Warn = 0.7f;
        public const float SeeFar = 10f, SeeWide = 58f, PhoneFar = 1.7f, BloodFar = 5.5f, ReadyFar = 3.4f;
        public const float TurnReach = 9.5f, CuriousTime = 3.6f, ScareReach = 7f, ScareTime = 4.5f;

        /// <summary>How long a wound has to be pressed, standing still, and how much of it that mends.</summary>
        public const float PressTime = 2f, Mend = 22f;

        // The quiet way: a knife from right behind, with nobody close by looking. It takes SneakTime; whoever turns round or runs by then lives.
        public const float SneakReach = 1.15f, SneakLast = 1.35f, SneakTime = 0.45f, SneakEyes = 4.5f, SneakRest = 1.3f, SneakStep = 2.4f;
        /// <summary>From how far round, in degrees from straight ahead of the rival, it counts as behind; and at the last moment.</summary>
        public const float SneakBehind = 115f, SneakTurned = 85f;
        /// <summary>Nobody can be followed quietly at a run: this long after one.</summary>
        public const float SneakAfterRun = 0.7f;

        // ---- the train: shoulder to shoulder, and nobody around them may notice, so everything they do is small
        /// <summary>Nobody gets on with less health than this.</summary>
        public const float AtLeast = 25f;
        public const float KnifeWalk = 1.15f, GuardWalk = 0.65f, KnifeQuick = 12f, Apart = 0.64f;
        /// <summary>A cut lands CutTime after the press; one that follows straight on another, NextCut after it. After Flurry of them comes a rest.</summary>
        public const float CutTime = 0.28f, NextCut = 0.22f, CutAfter = 0.17f, FlurryRest = 0.26f, Whiff = 0.12f;
        public const int Flurry = 3;
        public const float CutReach = 1.02f, CutHurt = 6f, FreeHurt = 1.5f, Press = 0.8f;
        public const float ParryWindow = 0.16f, GuardUp = 0.05f, StaggerTime = 0.75f, RecoilTime = 0.3f, HurtTime = 0.24f, Shove = 0.75f;
        public const float SlipTime = 0.32f, SlipSpeed = 2.3f, SafeFrom = 0.02f, SafeTo = 0.24f;
        // Breath: 1 is full. Out of it, everything takes longer, and a guard gives way.
        public const float CutCost = 0.09f, BlockCost = 0.17f, SlipCost = 0.24f, GuardDrain = 0.09f, Breathe = 0.34f, BreatheWait = 0.4f, Winded = 1.4f;
        // Tunnels without lights.
        public const float DarkFirst = 9f, DarkEvery = 10f, DarkFor = 1.7f;
    }

    /// <summary>Sums with angles: degrees, clockwise from above, 0 = along +z. No calls into the engine, so that the tests run anywhere.</summary>
    public static class Geo
    {
        public static float YawOf(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static Vector2 RightOf(float yaw) => new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad));
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            var h = Heading(yaw);
            return new Vector3(h.x * c, Mathf.Sin(pitch * Mathf.Deg2Rad), h.y * c);
        }
        /// <summary>-180 to 180.</summary>
        public static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }
        public static float Towards(float a, float b, float most) => Wrap(a + Mathf.Clamp(Wrap(b - a), -most, most));
        public static Vector3 Up(Vector2 p, float h) => new Vector3(p.x, h, p.y);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        /// <summary>How far p is from the line between a and b.</summary>
        public static float Off(Vector2 p, Vector2 a, Vector2 b, out float along)
        {
            var d = b - a;
            along = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-8f));
            return (p - a - d * along).magnitude;
        }
    }
}
