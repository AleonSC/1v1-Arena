using UnityEngine;

namespace Cats.Sim
{
    /// <summary>What a player is pressing. The same buttons as Controls.Fps.</summary>
    public struct Pad
    {
        public Vector2 Move, Look;
        /// <summary>Pounce (held to wind up), swat, sneak and the higher jump are held; jump and meow count when they go down.</summary>
        public bool Fire, Swat, Sneak, Jump, JumpHeld, Meow;
    }

    /// <summary>What there is to catch.</summary>
    public enum Kind : byte { Mouse, Butterfly, Sparrow, Fish, Rat, Count }

    public enum Happening : byte
    {
        None,
        // Cats. Who: which one.
        Step, Jump, Land, Pounce, Miss, Caught, Dropped, Snatched, Swat, SwatHit, Tackle, Bitten, Splash, Shake, Meow, Given,
        // What they hunt. What: its number.
        Alarm, Flee, TakeOff, Hid, Peep, Recovered, Dive,
        // The owner, and the clock.
        Called, Rush, Overtime, Over,
    }

    /// <summary>Something that happened, for the picture and the sound to react to. Who: the cat it happened to or came from, or -1. What: a kind of prey, a prey's number, or how hard.</summary>
    public struct Moment { public Happening Kind; public Vector2 At; public float High, What; public int Who; }

    /// <summary>The numbers to tune the game with. Metres and seconds.</summary>
    public static class Rules
    {
        public const float Seconds = 150f;
        /// <summary>For the last bit every mouse in the garden comes out. If it's even then, the next gift wins, for so long.</summary>
        public const float RushAt = 30f, OvertimeSeconds = 30f;

        // ---- What everything is worth in gifts, and how many of it there are at once. In the order of Kind.
        public static readonly int[] Worth = { 1, 2, 2, 2, 3 };
        public static readonly int[] Many = { 6, 2, 2, 2, 1 };
        /// <summary>How many more mice in the rush.</summary>
        public const int RushMice = 4;
        /// <summary>How fast a cat still is with one in its mouth, how high its body lies when it stands there, and how much it can be missed by.</summary>
        public static readonly float[] Burden = { 0.92f, 0.97f, 0.86f, 0.84f, 0.70f };
        public static readonly float[] Middle = { 0.035f, 0.0f, 0.06f, 0.0f, 0.07f };
        public static readonly float[] Grab = { 0.46f, 0.42f, 0.40f, 0.52f, 0.50f };

        // ---- A cat.
        public const float Radius = 0.15f, Tall = 0.32f, StepUp = 0.17f, AirStep = 0.26f;
        public const float RunSpeed = 5.3f, SneakSpeed = 1.6f, WetFactor = 0.68f, WadeFactor = 0.45f;
        public const float Push = 34f, AirPush = 11f, TurnSpeed = 900f;
        public const float Gravity = 17f, HeldGravity = 10.5f, JumpSpeed = 4.7f, JumpEarly = 0.12f, JumpLate = 0.09f;
        /// <summary>From a quick hop to a full pounce, over so many seconds of wiggling: how fast forward, and how fast up.</summary>
        public const float WindTime = 0.55f, PounceLow = 3.9f, PounceFar = 7.4f, UpLow = 2.1f, UpFar = 3.2f, PounceGravity = 12.5f;
        /// <summary>How far a pounce bends by itself towards something that can be caught, in degrees, and how long the paws still count after landing.</summary>
        public const float Assist = 17f, PawsAfter = 0.09f, MissTime = 0.26f;
        /// <summary>Right after a gift, a cat has the zoomies.</summary>
        public const float ZoomTime = 3f, ZoomFactor = 1.24f, GiveTime = 0.55f;
        public const float WetTime = 4.5f;

        // ---- Cat against cat.
        public const float SwatWind = 0.09f, SwatTime = 0.32f, SwatWait = 0.95f, SwatReach = 0.92f, SwatAngle = 62f, SwatPush = 3.4f;
        public const float SwatStun = 0.62f, TackleStun = 0.95f, BiteStun = 0.85f, SafeTime = 1.6f, TackleReach = 0.46f;
        /// <summary>How long something that was dropped lies there before it gets away, and how near a cat has to come to pick it up.</summary>
        public const float Dazed = 2.8f, PickUp = 0.42f, DropWait = 0.5f;

        // ---- What gives a cat away: how loud it is, from 0 to 1.
        public const float LoudRun = 1f, LoudSneak = 0.24f, LoudStill = 0.13f, LoudLand = 1.3f, GrassQuiet = 0.5f;
        /// <summary>How far each kind hears a running cat, and how fast it takes fright right next to one.</summary>
        public static readonly float[] Ears = { 4.2f, 2.0f, 5.4f, 1.7f, 3.8f };
        public static readonly float[] Nerves = { 5.5f, 4f, 7f, 5.5f, 4.5f };

        // ---- Mice.
        public const float MouseWalk = 0.9f, MouseRun = 4.1f, MouseIn = 2.5f, MouseInMore = 3.5f;
        // ---- Butterflies.
        public const float FlutterSpeed = 1.05f, FlutterFlee = 1.9f, FlutterLow = 0.30f, FlutterHigh = 1.05f;
        // ---- Sparrows. After taking off they can still be plucked out of the air for a moment.
        public const float BirdHop = 0.8f, BirdUp = 3.0f, BirdFly = 6.5f, BirdStays = 9f, BirdAway = 3.2f;
        // ---- Fish.
        public const float FishSwim = 0.55f, FishDart = 2.2f, FishDeep = 0.10f, HookReach = 0.68f;
        // ---- The rat. It bites whoever comes at its front.
        public const float RatWalk = 1.0f, RatRun = 3.3f, RatFront = 62f, RatFirst = 14f;
        /// <summary>How long until another one turns up after one was given away, in the order of Kind.</summary>
        public static readonly float[] Back = { 2.5f, 12f, 8f, 11f, 20f };

        // ---- The owner. A gift counts as soon as it's this near.
        public const float GiveReach = 1.05f, OwnerWalk = 1.15f, OwnerHurry = 1.9f, OwnerRadius = 0.27f;
        public const float ChoreTime = 15f, ChoreMore = 7f, AdmireTime = 1.7f;
        /// <summary>A meow brings the owner over for so long; then that cat has to wait before they listen to it again.</summary>
        public const float CallTime = 9f, MeowWait = 14f, CallStop = 0.9f;
    }
}
