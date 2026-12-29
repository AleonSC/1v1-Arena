using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Rip.Sim
{
    /// <summary>One blade. Up: how high above the floor. Lean: which way it leans, and how far, in radians.</summary>
    public struct Top
    {
        public Vector2 At, Vel, Lean;
        public float Up, UpVel, Spin, Turn;
        /// <summary>Its beast is there, since when, and how long ago it last did something. Just under 0: it has been called and is about to.</summary>
        public bool Awake;
        public float AwakeFor, SincePower;
        /// <summary>This time, the power has got to the rival.</summary>
        public bool Reached;
        public bool NetUsed, Out;
        /// <summary>The last thing its player shouted, how long ago, and whether that has already been decided one way or the other.</summary>
        public Shout Shout;
        public float Said;
        public bool Spent;
        /// <summary>For how long it has been running from somebody who is only digging in.</summary>
        public float Slipping;
        /// <summary>How far up the bank it was when it set off to attack, 0 to 1.</summary>
        public float Drop;
    }

    /// <summary>What one player has chosen and how they pulled.</summary>
    public struct Seat
    {
        public Build Build;
        /// <summary>Which row they are at (Rules.Rows: done), and the card they are on.</summary>
        public int Row, Card;
        public bool Pulled;
        /// <summary>0 to 1. And how far off the gold the needle was, -1 to 1.</summary>
        public float Power, Needle;
        /// <summary>In the gold.</summary>
        public bool Clean;
        /// <summary>What they held down in the last step, and the card their mouse was on.</summary>
        public int Held, Point;
    }

    /// <summary>
    /// The whole game: both players choose, then pull, and from then on all they can do is shout. No scene objects, 120 steps a
    /// second, and the same every time from the same start, which online play counts on. Fighting is in Arena.Fight.cs, and what
    /// the shouts do in Arena.Shout.cs.
    /// </summary>
    public sealed partial class Arena : ITold<Moment>
    {
        public Phase Phase;
        public Ending End;
        public int Winner = -1;
        /// <summary>How many steps it has taken.</summary>
        public int Tick { get => tick; private set => tick = value; }
        int tick;
        /// <summary>Seconds left of choosing or fighting; and since this phase began.</summary>
        public float Clock = Rules.PickSeconds, Age;
        /// <summary>Everything stands still for this long, because a beast is waking.</summary>
        public float Hold;
        /// <summary>Seconds since the blades last touched. The longer, the more they are drawn together, or they could circle for ever.</summary>
        public float Apart;
        public readonly Seat[] Seats = new Seat[2];
        public readonly Top[] Tops = new Top[2];
        public readonly Spec[] Specs = new Spec[2];
        /// <summary>The cards of each row after the beasts: both players choose from the same.</summary>
        public readonly int[] Offers = new int[(Rules.Rows - 1) * Rules.Offers];
        /// <summary>The latest things that happened.</summary>
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);
        public const int Kept = 24;
        /// <summary>What it all began with: the cards and the place come from that. It is also which round this is.</summary>
        public readonly int Seed;
        public Place Place;
        public Ground Ground => Ground.Of(Place);
        uint dice;

        public Arena(int seed)
        {
            Seed = seed;
            dice = (uint)seed * 2654435761u + 77u;
            for (int i = 0; i < 8; i++) Roll();
            int[] kinds = { Rules.Rings, Rules.Tips, Rules.Cords };
            for (int row = 0; row < kinds.Length; row++)
            {
                var left = new List<int>();
                for (int i = 0; i < kinds[row]; i++) left.Add(i);
                for (int i = 0; i < Rules.Offers; i++)
                {
                    int k = (int)(Roll() * left.Count);
                    Offers[row * Rules.Offers + i] = left[k];
                    left.RemoveAt(k);
                }
            }
            Place = Roll() < 0.5f ? Place.Canyon : Place.Volcano;
            for (int p = 0; p < 2; p++) { Seats[p].Card = p == 0 ? 0 : 1; Fit(p); }
        }

        /// <summary>0 up to, but not quite, 1.</summary>
        float Roll()
        {
            dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5;
            return (dice & 0xffffff) / 16777216f;
        }
        float Roll(float from, float to) => from + (to - from) * Roll();

        void Say(Happening kind, int who, Vector2 at = default, float what = 0f) => Moments.Add(new Moment { Kind = kind, Who = who, At = at, What = what });

        void Go(Phase to) { Phase = to; Age = 0f; }

        // ---------------------------------------------------------------- choosing

        public static int Cards(int row) => row == 0 ? Rules.Beasts : Rules.Offers;
        public int Offer(int row, int card) => row == 0 ? card : Offers[(row - 1) * Rules.Offers + card];
        public bool Done(int p) => Seats[p].Row >= Rules.Rows;

        /// <summary>The blade as it is with the card they are on, so that they can see it before they take it.</summary>
        void Fit(int p)
        {
            ref var s = ref Seats[p];
            if (s.Row < Rules.Rows)
            {
                int what = Offer(s.Row, s.Card);
                if (s.Row == 0) s.Build.Beast = (Beast)what;
                else if (s.Row == 1) s.Build.Ring = (Ring)what;
                else if (s.Row == 2) s.Build.Tip = (Tip)what;
                else s.Build.Cord = (Cord)what;
            }
            Specs[p] = Spec.Of(s.Build);
        }

        void Choose(int p, Pad pad)
        {
            ref var s = ref Seats[p];
            if (s.Row >= Rules.Rows) return;
            int cards = Cards(s.Row), to = s.Card, by = (Down(p, Pad.Right) ? 1 : 0) - (Down(p, Pad.Left) ? 1 : 0);
            // Resting on a card doesn't stop the keys from choosing another.
            bool on = pad.Point > 0 && pad.Point <= cards, click = Down(p, Pad.Click) && on;
            if (on && (click || pad.Point != s.Point)) to = pad.Point - 1;
            else if (by != 0) to = (s.Card + by + cards) % cards;
            if (to != s.Card) { s.Card = to; Fit(p); Say(Happening.Moved, p, default, to); }
            if (click || Down(p, Pad.Act)) Take(p);
        }

        void Take(int p)
        {
            ref var s = ref Seats[p];
            Fit(p);
            Say(Happening.Locked, p, default, s.Row);
            s.Row++;
            s.Card = 0;
            Fit(p);
        }

        // ---------------------------------------------------------------- pulling

        /// <summary>
        /// Where the needle is, -1 to 1, so many seconds into the pull; which swing this is and how much a pull is worth in it.
        /// False: it isn't swinging yet, or not any more.
        /// </summary>
        public static bool Needle(float age, out float at, out int swing, out float tight)
        {
            float t = age - Rules.PullLead;
            at = -1f; swing = 0; tight = Rules.Tight[0];
            if (t < 0f) return false;
            for (int i = 0; i < Rules.Swings.Length; i++)
            {
                if (t < Rules.Swings[i])
                {
                    at = -Mathf.Cos(t / Rules.Swings[i] * Mathf.PI) * (i % 2 == 0 ? 1f : -1f);
                    swing = i; tight = Rules.Tight[i];
                    return true;
                }
                t -= Rules.Swings[i];
            }
            at = Rules.Swings.Length % 2 == 0 ? -1f : 1f;
            swing = Rules.Swings.Length;
            tight = Rules.Missed;
            return false;
        }

        /// <summary>What a pull is worth at this moment, 0 to 1. clean: right in the gold.</summary>
        public static float Worth(float age, float gold, out bool clean)
        {
            clean = false;
            if (!Needle(age, out float at, out _, out float tight)) return Rules.Missed;
            float off = Mathf.Abs(at);
            clean = off <= gold;
            return tight * (clean ? 1f : Mathf.Lerp(0.93f, Rules.Worst, Mathf.Sqrt((off - gold) / (1f - gold))));
        }

        public static float PullSeconds
        {
            get { float t = Rules.PullLead; foreach (float s in Rules.Swings) t += s; return t; }
        }

        /// <summary>power: what it is worth, or less than 0 for whatever that is right now.</summary>
        public void Pull(int p, float power = -1f)
        {
            ref var s = ref Seats[p];
            if (Phase != Phase.Pull || s.Pulled) return;
            Needle(Age, out s.Needle, out _, out _);
            s.Power = Worth(Age, Specs[p].Gold, out s.Clean);
            if (power >= 0f) { s.Power = power; s.Clean = false; }
            s.Pulled = true;
            Say(Happening.Pulled, p, default, s.Power);
        }

        // ---------------------------------------------------------------- every step

        readonly int[] down = new int[2];
        /// <summary>Whether they have pressed that just now.</summary>
        bool Down(int p, int button) => (down[p] & button) != 0;

        /// <summary>One step of 1/120 of a second.</summary>
        public void Step(Pad one, Pad two)
        {
            Tick++;
            Age += Rules.Dt;
            for (int p = 0; p < 2; p++) { int now = p == 0 ? one.Buttons : two.Buttons; down[p] = now & ~Seats[p].Held; Seats[p].Held = now; }
            Phased(one, two);
            Seats[0].Point = one.Point; Seats[1].Point = two.Point;
        }

        void Phased(Pad one, Pad two)
        {
            switch (Phase)
            {
                case Phase.Pick:
                    Choose(0, one); Choose(1, two);
                    if (Done(0) && Done(1)) { Clock = Mathf.Max(Clock, 0.01f); if (Rest(Rules.PickPause)) BeginPull(); break; }
                    Clock = Mathf.Max(0f, Clock - Rules.Dt);
                    if (Clock <= 0f) for (int p = 0; p < 2; p++) while (!Done(p)) Take(p);
                    wait = 0f;
                    break;

                case Phase.Pull:
                    if (Needle(Age, out _, out int swing, out _) && swing != swings) { swings = swing; Say(Happening.Swing, -1, default, swing); }
                    float left = PullSeconds - Age;
                    for (int p = 0; p < 2; p++)
                        if (left <= 0f) Pull(p, Rules.Missed);
                        else if (Age > Rules.PullLead && Down(p, Pad.Act | Pad.Click)) Pull(p);
                    Clock = Mathf.Max(0.01f, left);
                    if (Seats[0].Pulled && Seats[1].Pulled && Rest(Rules.PullPause)) BeginFly();
                    break;

                case Phase.Fly:
                    for (int p = 0; p < 2; p++) Tops[p].Turn = Whole(Tops[p].Turn + Specs[p].Way * Rules.TurnRate * Tops[p].Spin / 100f * Rules.Dt);
                    if (Age >= Rules.FlySeconds) BeginFight();
                    break;

                case Phase.Fight: case Phase.Over: Fight(); break;
            }
        }

        float wait;
        int swings = -1;

        /// <summary>Counts from when it is first asked.</summary>
        bool Rest(float seconds)
        {
            wait += Rules.Dt;
            if (wait < seconds) return false;
            wait = 0f;
            return true;
        }

        void BeginPull() { swings = -1; wait = 0f; Go(Phase.Pull); }

        void BeginFly()
        {
            Go(Phase.Fly);
            Clock = Rules.FightSeconds;
            for (int p = 0; p < 2; p++)
            {
                float side = p == 0 ? -1f : 1f, power = Seats[p].Power;
                var at = Aim(Roll(-0.4f, 0.4f)) * (side * Roll(4.9f, 5.8f)); // onto the bank
                Vector2 outward = at.normalized, round = new Vector2(-outward.y, outward.x) * Specs[p].Way;
                Tops[p] = new Top
                {
                    At = at, Vel = round * (1.6f + 1.4f * power) - outward * Roll(3.5f, 5.5f), // down the slope, and at each other
                    Spin = Rules.LeastSpin + Rules.PowerSpin * power + Specs[p].Extra,
                    Turn = Roll(0f, 6.28f), Lean = Aim(Roll(0f, 6.28f)) * 0.06f, Said = Rules.Breath, // nobody is out of it yet
                };
            }
            Say(Happening.Launched, -1);
        }

        void BeginFight()
        {
            Go(Phase.Fight);
            Apart = 0f;
            for (int p = 0; p < 2; p++) { Tops[p].UpVel = 1.6f; Say(Happening.Landed, p, Tops[p].At, 1f); }
        }

        static Vector2 Aim(float turn) => new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));

        /// <summary>Kept small, so that a float has room for the fine part.</summary>
        static float Whole(float turn) => turn > 6.2831853f ? turn - 6.2831853f : turn < 0f ? turn + 6.2831853f : turn;

        // ---------------------------------------------------------------- online

        /// <summary>Everything there is to know about the game, onto the tape or back.</summary>
        public void Sync(Tape t)
        {
            int low = (int)(dice & 0xffff), high = (int)(dice >> 16), what = (int)Phase | (int)End << 3 | (int)Place << 5 | Winner + 1 << 6;
            t.Do(ref tick); t.Do(ref what); t.Do(ref low); t.Do(ref high);
            Phase = (Phase)Mathf.Min(what & 7, (int)Phase.Over); End = (Ending)(what >> 3 & 3); Place = (Place)(what >> 5 & 1); Winner = Mathf.Clamp((what >> 6 & 3) - 1, -1, 1);
            dice = (uint)low & 0xffff | (uint)high << 16;
            t.Do(ref Clock); t.Do(ref Age); t.Do(ref Hold); t.Do(ref Apart); t.Do(ref wait); t.Do(ref swings);
            for (int i = 0; i < Offers.Length; i++) t.Do(ref Offers[i]);
            for (int p = 0; p < 2; p++)
            {
                ref var s = ref Seats[p];
                int build = (int)s.Build.Beast | (int)s.Build.Ring << 3 | (int)s.Build.Tip << 5 | (int)s.Build.Cord << 7 | s.Row << 10 | s.Card << 13 | s.Point << 16;
                t.Do(ref build);
                s.Build.Beast = (Beast)Mathf.Min(build & 7, Rules.Beasts - 1); s.Build.Ring = (Ring)(build >> 3 & 3); s.Build.Tip = (Tip)(build >> 5 & 3); s.Build.Cord = (Cord)Mathf.Min(build >> 7 & 7, Rules.Cords - 1);
                s.Row = Mathf.Min(build >> 10 & 7, Rules.Rows); s.Card = Mathf.Min(build >> 13 & 7, Rules.Beasts - 1); s.Point = build >> 16 & 7;
                t.Do(ref s.Held); t.Do(ref s.Power); t.Do(ref s.Needle);
                ref var b = ref Tops[p];
                int shout = (int)b.Shout;
                t.Do(ref b.At); t.Do(ref b.Vel); t.Do(ref b.Lean); t.Do(ref b.Spin); t.Do(ref b.Turn); t.Do(ref b.AwakeFor); t.Do(ref b.SincePower); t.Do(ref b.Said); t.Do(ref shout);
                b.Shout = (Shout)Mathf.Clamp(shout, 0, 4);
                t.Open();
                t.Rare(ref s.Pulled); t.Rare(ref s.Clean); t.Rare(ref b.Awake); t.Rare(ref b.Reached); t.Rare(ref b.NetUsed); t.Rare(ref b.Out); t.Rare(ref b.Spent);
                t.Rare(ref b.Up); t.Rare(ref b.UpVel); t.Rare(ref b.Slipping); t.Rare(ref b.Drop);
                t.Close();
                if (!t.Writing) Specs[p] = Spec.Of(s.Build);
            }
            Moments.Sync(t);
        }
    }
}
