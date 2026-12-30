using Foresight;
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

    /// <summary>
    /// What a player can shout to their blade. Each beats one of the others: attack catches whoever flees, a counterattack throws an
    /// attack back, whoever defends lets a counterattack bounce off, and whoever flees gets their breath back while the other digs in.
    /// </summary>
    public enum Shout : byte { None, Attack, Counter, Defend, Flee }

    /// <summary>How two blades came out of it, when a shout decided it. Who: who was right.</summary>
    public enum Outcome : byte { Countered, Caught, Blocked, Slipped, Clash, Braced }

    /// <summary>
    /// The buttons a player holds down in one step. The Arena finds out by itself when one of them goes down. Left and right are for
    /// the cards; in a fight all four ways are shouts, and Act calls the beast.
    /// </summary>
    public struct Pad
    {
        public const int Up = 1, Down = 2, Left = 4, Right = 8, Act = 16, Click = 32;
        /// <summary>Whatever counts even if it was only held for a moment, as Foresight wants to know it.</summary>
        public const long Taps = 63;

        public int Buttons;
        /// <summary>1 and up: the card the mouse is on, counted from 1. 0: it isn't on any.</summary>
        public int Point;

        public Pad(int buttons, int point = 0) { Buttons = buttons; Point = point; }

        /// <summary>The way that a shout is given.</summary>
        public static int Of(Shout s) => s switch { Shout.Attack => Up, Shout.Flee => Down, Shout.Defend => Left, Shout.Counter => Right, _ => 0 };

        void Do(ref Press p) { p.Do(ref Buttons, 6); p.Do(ref Point, 3); }
        public long Pack() { var p = Press.Packing(); Do(ref p); return p.All; }
        public static Pad Unpack(long all) { var pad = new Pad(); var p = Press.Unpacking(all); pad.Do(ref p); return pad; }
    }

    public enum Happening : byte { Moved, Locked, Swing, Pulled, Launched, Landed, Hit, Wall, Woke, Shouted, Read, Called, Power, Reached, Saved, Out, Toppled, Won }

    /// <summary>Something that happened, for the picture and the sound to react to. Who: whose blade. What: how much of it, or which.</summary>
    public struct Moment : IMoment
    {
        public Happening Kind;
        public int Who;
        public Vector2 At;
        public float What;

        public void Sync(Tape t)
        {
            int all = (int)Kind | (Who + 1) << 5;
            t.Do(ref all); t.Do(ref At); t.Do(ref What);
            Kind = (Happening)Mathf.Clamp(all & 31, 0, (int)Happening.Won); Who = Mathf.Clamp((all >> 5 & 3) - 1, -1, 1);
        }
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
                case Ring.Saw: s.Hurts = 1.2f; break;
                case Ring.Rubber: s.Steals = 0.13f; break;
                case Ring.Wide: s.Radius *= 1.1f; s.Hurts = 1.07f; s.Takes = 0.92f; break;
            }
            switch (b.Tip)
            {
                case Tip.Flat: s.Drive *= 1.3f; s.Hurts *= 1.12f; break;
                case Tip.Round: s.Drive *= 0.6f; s.Takes *= 0.9f; break;
                case Tip.Needle: s.Drive *= 0.85f; s.Lasts = 0.74f; break;
                case Tip.Gum: s.Pushed = 0.72f; s.Takes *= 0.94f; break;
            }
            switch (b.Cord)
            {
                case Cord.Long: s.Gold *= 1.7f; s.Extra = 3f; break;
                case Cord.Left: s.Way = -1; s.Extra = 1.5f; break;
                case Cord.Double: s.Extra = 6.5f; break;
                case Cord.Bell: s.WakeAt = Rules.WakeEarly; break;
                case Cord.Horn: s.Power = 1.2f; break;
                case Cord.Net: s.Net = true; s.Extra = 2f; break;
            }
            return s;
        }
    }

    /// <summary>The numbers to tune the game with. Seconds, and blades about 1.2 across in an arena 17 across: see Ground for that.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 120f;

        // Choosing. Four rows of cards: a beast, then a ring, a tip and a cord out of three.
        public const float PickSeconds = 45f, PickPause = 0.7f;
        public const int Rows = 4, Beasts = 6, Offers = 3, Rings = 4, Tips = 4, Cords = 6;

        // Pulling. The needle swings through the gold in the middle, each time faster; and the cord gets tighter, so each is worth more.
        public const float PullLead = 1.4f;
        public static readonly float[] Swings = { 1.25f, 1.05f, 0.9f, 0.78f, 0.7f, 0.64f, 0.6f };
        public static readonly float[] Tight = { 0.82f, 0.9f, 0.96f, 1f, 1f, 1f, 1f };
        /// <summary>How far from the middle still is gold, the needle going from -1 to 1. And what a pull at the very end, or none at all, is worth.</summary>
        public const float Gold = 0.17f, Worst = 0.35f, Missed = 0.25f;
        public const float PullPause = 0.55f, FlySeconds = 0.9f;

        // The spin is a blade's health. Full power is 100.
        public const float LeastSpin = 58f, PowerSpin = 42f;
        /// <summary>Spin lost every second just by turning, and more by scraping the floor while leaning over.</summary>
        public const float Fade = 0.38f, Scrape = 5f;
        public const float WakeAt = 50f, WakeEarly = 58f, WakeHold = 1.7f;

        // Moving. A blade leans into the slope and its tip drives it round the arena.
        public const float Radius = 0.62f, Gravity = 26f, Drive = 6.4f, Drag = 0.6f;
        /// <summary>
        /// They circle each other for a while after they have touched, and then are drawn together again: from so many seconds on, in so
        /// many more to the full pull. Fresh off the cord they go straight for each other (Rush, Aim: how fast they stop circling to do
        /// it), less and less until the Opening is over; what a hit costs meanwhile is only this much (Fresh).
        /// </summary>
        public const float SeekFrom = 2f, SeekIn = 2f, Seek = 14f, Opening = 4.5f, Rush = 17f, Aim = 2.8f, Fresh = 0.55f;
        /// <summary>From how far out a blade leans into the bank, and how well it does: the better, the more spin it has.</summary>
        public const float HoldFrom = 5.6f, HoldOn = 9f;
        /// <summary>How fast it turns at full spin, in radians a second.</summary>
        public const float TurnRate = 42f;

        // Hits. Whether tooth meets tooth or gap depends on how both are turned just then, which is where the luck is.
        public const float Bounce = 0.9f, Kick = 6f, Rub = 0.2f, RimSpeed = 12f, RimGrip = 0.42f, Hurt = 0.30f;
        public const float HopFrom = 10f, HopPer = 0.4f, HopMost = 4.4f;
        /// <summary>No hit makes a blade faster than this at full spin, and as much more without any.</summary>
        public const float MostSpeed = 7.5f, MostTired = 6.5f;
        /// <summary>Against the wall behind the edge.</summary>
        public const float WallBack = 0.55f, WallHurt = 0.18f;

        // Shouts: how long until a blade does as it is told, for how long it does, and until its player has the breath for another.
        public const float Wind = 0.25f, Told = 2.1f, Breath = 6f;
        /// <summary>It draws back and revs up for so long before it goes for them: enough for the other one to say something.</summary>
        public const float Rev = 0.55f, RevSpeed = 4.2f, RevPull = 34f;
        public const float AttackSpeed = 10.4f, AttackPull = 29f, AttackHurts = 1.8f, AttackTakes = 0.7f;
        /// <summary>How much faster an attack is that comes down from the very top of the bank.</summary>
        public const float DropSpeed = 3f;
        /// <summary>It waits this long to be hit; nobody came, so it goes for them itself, not as hard.</summary>
        public const float CounterWait = 1.1f, LungeSpeed = 7.4f, LungePull = 20f, CounterHurts = 7f, CounterThrow = 11f, ParryHurts = 1.7f, ParryTakes = 0.3f;
        /// <summary>What digging in leaves of a hit, of a push and of a beast's power, and the spin it costs every second.</summary>
        public const float DefendTakes = 0.25f, DefendPushed = 0.3f, DefendPower = 0.15f, Grind = 0.9f, BlockHurts = 7f, BlockThrow = 7.5f;
        /// <summary>Spin that comes back every second of running away, and as much more while the other digs in for nothing.</summary>
        public const float FleeSpeed = 7.3f, FleePull = 21f, Rest = 1.1f, Slip = 3.6f, SlipAfter = 0.45f, CaughtHurts = 8f, CaughtThrow = 7f;
        /// <summary>Everything stands still for so long when a shout has decided something, and while a beast is called.</summary>
        public const float ReadHold = 0.8f, ClashHold = 0.35f, CallHold = 1.15f;

        // Beasts: seconds between two of their powers, and what those do.
        public static readonly float[] Every = { 8.5f, 8.5f, 10f, 8.5f, 9f, 10f };
        public const float CallWind = 0.05f;
        public const float GustTime = 0.7f, GustPush = 17f, GustSpin = 10.5f;
        public const float DiveTime = 1.4f, DiveSpeed = 13f, DiveHurts = 9f, DiveTakes = 0.4f;
        public const float ShellTime = 2.4f, ShellTakes = 0.2f, ShellThrow = 5f, ShellHurts = 4.2f, ShellSpeed = 6.0f;
        public const float SecondWind = 10.5f;
        public const float QuakeSpeed = 12f, QuakeReach = 13f, QuakeSpin = 11f, QuakeHop = 5.5f, QuakeShove = 3f;
        public const float WhirlTime = 2.6f, WhirlPull = 12f, WhirlSpin = 3.0f;

        public const float FightSeconds = 100f, OverSeconds = 3.2f;

        /// <summary>A bar of the health display.</summary>
        public const float FullSpin = LeastSpin + PowerSpin;
    }
}
