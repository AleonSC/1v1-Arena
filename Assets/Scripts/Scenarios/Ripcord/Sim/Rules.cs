using UnityEngine;

namespace Rip.Sim
{
    public enum Phase : byte { Pick, Pull, Fly, Fight, Over }
    public enum Ending : byte { None, SpunOut, RingOut, TimeUp }

    /// <summary>What wakes above a blade once it is down to half its spin.</summary>
    public enum Beast : byte { Phoenix, Wyvern, Tortoise, Stag, Mammoth, Octopus }
    public enum Ring : byte { Iron, Saw, Rubber, Wide }
    public enum Tip : byte { Flat, Round, Needle, Gum }
    public enum Cord : byte { Long, Left, Double, Bell, Horn, Net }

    /// <summary>What a player presses in one step. Moves and presses are only there in the step they happen in.</summary>
    public struct Pad
    {
        /// <summary>-1: the card to the left, 1: the one to the right.</summary>
        public int Move;
        /// <summary>Take the card, or pull the cord.</summary>
        public bool Act;
        /// <summary>1 and up: the card the mouse is on, counted from 1. 0: it isn't on any.</summary>
        public int Point;
        /// <summary>More than 0: they pulled, and this is what it was worth on their own screen. For the online joiner and the bot.</summary>
        public float Pulled;
    }

    public enum Happening : byte { Moved, Locked, Swing, Pulled, Launched, Landed, Hit, Wall, Woke, Power, Reached, Saved, Out, Toppled, Won }

    /// <summary>Something that happened, for the picture and the sound to react to. Who: whose blade. What: how much of it.</summary>
    public struct Moment
    {
        public Happening Kind;
        public int Who;
        public Vector2 At;
        public float What;
    }

    /// <summary>One player's choices.</summary>
    public struct Build
    {
        public Beast Beast;
        public Ring Ring;
        public Tip Tip;
        public Cord Cord;
    }

    /// <summary>What those choices come to.</summary>
    public struct Spec
    {
        public float Radius, Weight, Hurts, Takes, Steals, Drive, Lasts, Pushed, Gold, Extra, WakeAt, Power;
        /// <summary>1: turns anticlockwise seen from above, -1: the other way.</summary>
        public int Way;
        public bool Net;

        public static Spec Of(Build b)
        {
            var s = new Spec
            {
                Radius = Rules.Radius, Weight = 1f, Hurts = 1f, Takes = 1f, Steals = 0f, Drive = Rules.Drive, Lasts = 1f, Pushed = 1f,
                Gold = Rules.Gold, Extra = 0f, WakeAt = Rules.WakeAt, Power = 1f, Way = 1,
            };
            switch (b.Ring)
            {
                case Ring.Iron: s.Weight = 1.25f; s.Hurts = 1.06f; s.Takes = 0.94f; break;
                case Ring.Saw: s.Hurts = 1.14f; break;
                case Ring.Rubber: s.Steals = 0.13f; break;
                case Ring.Wide: s.Radius *= 1.1f; s.Hurts = 1.07f; s.Takes = 0.92f; break;
            }
            switch (b.Tip)
            {
                case Tip.Flat: s.Drive *= 1.4f; s.Hurts *= 1.12f; break;
                case Tip.Round: s.Drive *= 0.5f; s.Takes *= 0.9f; break;
                case Tip.Needle: s.Drive *= 0.8f; s.Lasts = 0.74f; break;
                case Tip.Gum: s.Pushed = 0.72f; s.Takes *= 0.94f; break;
            }
            switch (b.Cord)
            {
                case Cord.Long: s.Gold *= 1.7f; s.Extra = 2f; break;
                case Cord.Left: s.Way = -1; s.Extra = 1.5f; break;
                case Cord.Double: s.Extra = 4.5f; break;
                case Cord.Bell: s.WakeAt = Rules.WakeEarly; break;
                case Cord.Horn: s.Power = 1.25f; break;
                case Cord.Net: s.Net = true; s.Extra = 2f; break;
            }
            return s;
        }
    }

    /// <summary>The numbers to tune the game with. Seconds, and blades about 1.2 across in a dish 8.6 across.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 240f;

        // Choosing. Four rows of cards: a beast, then a ring, a tip and a cord out of three.
        public const float PickSeconds = 45f, PickPause = 0.7f;
        public const int Rows = 4, Beasts = 6, Offers = 3, Rings = 4, Tips = 4, Cords = 6;

        // Pulling. The needle swings through the gold in the middle, each time faster; and the cord gets tighter, so each is worth more.
        public const float PullLead = 1.4f;
        public static readonly float[] Swings = { 1.25f, 1.05f, 0.9f, 0.78f, 0.7f, 0.64f, 0.6f };
        public static readonly float[] Tight = { 0.82f, 0.9f, 0.96f, 1f, 1f, 1f, 1f };
        /// <summary>How far from the middle still is gold, the needle going from -1 to 1. And what a pull at the very end, or none at all, is worth.</summary>
        public const float Gold = 0.17f, Worst = 0.35f, Missed = 0.25f;
        /// <summary>How long a joiner's pull may take to get here.</summary>
        public const float Patience = 0.4f;
        public const float PullPause = 0.55f, FlySeconds = 0.7f;

        // The spin is a blade's health. Full power is 100.
        public const float LeastSpin = 58f, PowerSpin = 42f;
        /// <summary>Spin lost every second just by turning, and more by scraping the floor while leaning over.</summary>
        public const float Fade = 1.1f, Scrape = 9f;
        public const float WakeAt = 50f, WakeEarly = 60f, WakeHold = 1.5f;

        // Moving. A blade leans into the slope and its tip drives it round the dish.
        public const float Radius = 0.62f, Gravity = 26f, Drive = 4.4f, Drag = 0.6f, Seek = 22f;
        /// <summary>
        /// The opening: fresh off the cord they go straight for each other, less and less, until this many seconds in or a beast wakes.
        /// Rush: how hard. Aim: how fast they stop circling to do it. Fresh: how much of a hit's usual spin it costs meanwhile.
        /// Spring: how much more it throws them apart (less: they are back at it sooner). Cling: how well they keep off the wall.
        /// </summary>
        public const float Opening = 9f, Rush = 20f, Aim = 2.6f, Fresh = 0.35f, Spring = -0.1f, Cling = 30f;
        /// <summary>How fast it turns at full spin, in radians a second.</summary>
        public const float TurnRate = 42f;

        // Hits. Whether tooth meets tooth or gap depends on how both are turned just then, which is where the luck is.
        public const float Bounce = 0.4f, Kick = 4.5f, Rub = 0.26f, RimSpeed = 12f, RimGrip = 0.42f, Hurt = 0.76f;
        public const float HopFrom = 7.5f, HopPer = 0.5f, HopMost = 5.2f;

        // Beasts: seconds between two of their powers, and what those do.
        public static readonly float[] Every = { 2.7f, 3.0f, 3.7f, 2.7f, 3.3f, 4.1f };
        public const float FirstPower = 0.45f;
        public const float GustTime = 0.6f, GustPush = 30f, GustSpin = 3.4f;
        public const float DiveTime = 0.85f, DiveSpeed = 8.6f, DiveHurts = 1.25f, DiveTakes = 0.6f;
        public const float ShellTime = 1.5f, ShellTakes = 0.2f, ShellThrow = 3.2f;
        public const float SecondWind = 4.4f;
        public const float QuakeSpeed = 9f, QuakeReach = 5.4f, QuakeSpin = 5.8f, QuakeHop = 5f, QuakeShove = 2.6f;
        public const float WhirlTime = 1.9f, WhirlPull = 11f, WhirlSpin = 2.7f;

        public const float FightSeconds = 75f, OverSeconds = 2.8f;

        /// <summary>A bar of the health display.</summary>
        public const float FullSpin = LeastSpin + PowerSpin;
    }
}
