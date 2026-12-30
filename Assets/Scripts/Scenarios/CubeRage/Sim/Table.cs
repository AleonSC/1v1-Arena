using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>Smash: they still have a whole cube, or it is flying about. Over: somebody has finished theirs, or the time is up.</summary>
    public enum Phase { Smash, Build, Over }
    public enum Where { Whole, Loose, Held, Fitted }

    /// <summary>What a player can do. What: a piece, a slot. At: a spot on the table.</summary>
    public enum Verb { None, Take, Pull, Fit, Put, Act }
    public struct Order { public Verb Verb; public int What, Twist; public Vector2 At; }

    /// <summary>Where a player's busy hand is over the table and how high, what they do to the piece in it, and which way they hold the cube.</summary>
    public struct Hand { public Vector2 At; public float High; public int Twist, View; }

    public enum Happening
    {
        Lifted, Smashed, Took, Put, Fitted, Loose, Pulled, Landed,
        FistUp, Braced, Thump, Held, Shaken, Fell, Charged, Close, Won, Time, Early,
    }
    /// <summary>Something to see or hear. What: the piece or slot it is about.</summary>
    public struct Moment { public Happening Kind; public int Who, What; }

    public struct Piece
    {
        public Where Where;
        public int Slot, Twist;
        /// <summary>On the table: where it lies, or will when it has landed. From: where it flew off, and Start how high that was.</summary>
        public Vector2 At, From;
        public float Start;
        /// <summary>When it flew off, how long that takes, and how it is turned once it lies there.</summary>
        public float Left, Long, Yaw;

        public bool Landed(float clock) => clock >= Left + Long;
    }

    /// <summary>One player and everything on their half of the table.</summary>
    public sealed class Side
    {
        public readonly Piece[] Pieces = new Piece[Puzzle.Pieces];
        public Hand Hand = new Hand { At = new Vector2(0.2f, 0.3f) };
        /// <summary>The piece in their hand, or -1.</summary>
        public int Held = -1;
        /// <summary>How many are where they belong, and when the last one got there.</summary>
        public int Right;
        public float RightAt;
        /// <summary>The last one that did, or -1: a thump shakes it loose again.</summary>
        public int Last = -1;
        /// <summary>0 to 1: at 1 they can thump the table.</summary>
        public float Charge;
        /// <summary>When their fist went up, or below 0. And until when their hands are of no use.</summary>
        public float Fist = -1f, Busy;
        /// <summary>They hold on tight until this fist has come down.</summary>
        public bool Braced;
        /// <summary>They pressed too early, and can't hold on until then.</summary>
        public float Numb;
        /// <summary>The last order from the joiner that was carried out or turned down: see Online.cs.</summary>
        public int Heard;
        /// <summary>The joiner's own clock, as it last told the host. Below 0 for whoever plays on this machine. A fist is judged by it: they see it later.</summary>
        public float Sees = -1f;

        /// <summary>The piece in a slot, or -1.</summary>
        public int In(int slot)
        {
            for (int n = 0; n < Pieces.Length; n++) if (Pieces[n].Where == Where.Fitted && Pieces[n].Slot == slot) return n;
            return -1;
        }
        public bool IsRight(int n) => Pieces[n].Where == Where.Fitted && Pieces[n].Slot == n && Pieces[n].Twist == 0;
    }

    /// <summary>
    /// The whole game: two players, a table, and two cubes that don't stay in one piece for long. No scene objects. Pieces fly along
    /// paths that are worked out when they set off (Path), so where one is only depends on the clock.
    /// </summary>
    public sealed class Table
    {
        public readonly Side[] Sides = { new Side(), new Side() };
        public readonly List<Moment> Moments = new List<Moment>();
        public float Clock;
        public Phase Phase;
        /// <summary>Once it is over: 0, 1 or -1 for a draw. And when that was.</summary>
        public int Winner = -1;
        public float OverAt;
        /// <summary>A number that tells this game from the one before.</summary>
        public int Seed { get; private set; }
        System.Random dice;

        public Table(int seed) { Seed = seed; dice = new System.Random(seed); }

        public float TimeLeft => Mathf.Max(0f, Rules.Seconds - Clock);
        public bool Finished => Phase == Phase.Over && Clock > OverAt + Rules.OverSeconds;

        float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();
        void Tell(Happening kind, int who, int what = 0) => Moments.Add(new Moment { Kind = kind, Who = who, What = what });

        // ---------------------------------------------------------------- the clock

        public void Step(float dt)
        {
            float was = Clock;
            Clock += dt;
            bool Now(float at) => was < at && Clock >= at;
            if (was <= 0f && Clock > 0f) for (int p = 0; p < 2; p++) Tell(Happening.Lifted, p);
            if (Now(Rules.Impact))
            {
                Phase = Phase.Build;
                for (int p = 0; p < 2; p++) { Smash(Sides[p]); Tell(Happening.Smashed, p); }
            }
            for (int p = 0; p < 2; p++)
            {
                var s = Sides[p];
                for (int n = 0; n < s.Pieces.Length; n++) if (s.Pieces[n].Where == Where.Loose && Now(s.Pieces[n].Left + s.Pieces[n].Long * Bounce1)) Tell(Happening.Landed, p, n);
                if (Phase != Phase.Build) continue;
                if (s.Charge < 1f && s.Fist < 0f)
                {
                    s.Charge = Mathf.Min(1f, s.Charge + dt / Rules.Charge);
                    if (s.Charge >= 1f) Tell(Happening.Charged, p);
                }
                if (s.Fist >= 0f && Clock >= s.Fist + Rules.WindUp && Judged(Sides[1 - p], s.Fist + Rules.WindUp)) Thump(p);
            }
            if (Phase == Phase.Build && Clock >= Rules.Seconds) TimeUp();
        }

        void TimeUp()
        {
            Side a = Sides[0], b = Sides[1];
            // As many each: whoever got there first.
            Winner = a.Right != b.Right ? a.Right > b.Right ? 0 : 1 : a.Right == 0 || a.RightAt == b.RightAt ? -1 : a.RightAt < b.RightAt ? 0 : 1;
            Tell(Happening.Time, Winner);
            End();
        }

        void End() { Phase = Phase.Over; OverAt = Clock; }

        // ---------------------------------------------------------------- spots on the table

        // Where the arm that holds the cube is in the way, seen by whoever it belongs to. Either may.
        static readonly Vector2 elbow = new Vector2(0.18f, 0.12f), wrist = new Vector2(0.14f, 0.30f);

        /// <summary>Whether a piece can lie there: not under or behind the cube or somebody's arm, and where they see it.</summary>
        public static bool Room(Vector2 at)
        {
            if (at.y < Rules.Near || at.y > Rules.Far) return false;
            float side = Mathf.Abs(at.x);
            if (side > Mathf.Lerp(Rules.Narrow, Rules.Wide, (at.y - Rules.Near) / (Rules.Far - Rules.Near))) return false;
            if (side < 0.15f && at.y > Rules.CubeZ - 0.03f) return false;
            Vector2 along = wrist - elbow, off = new Vector2(side, at.y) - elbow;
            if ((off - along * Mathf.Clamp01(Vector2.Dot(off, along) / along.sqrMagnitude)).magnitude < 0.07f) return false;
            return (at - new Vector2(0f, Rules.CubeZ)).magnitude > 0.155f;
        }

        /// <summary>Rows of spots, a bit further apart than they have to be. There are always more than pieces.</summary>
        public static readonly Vector2[] Spots = MakeSpots();

        static Vector2[] MakeSpots()
        {
            var all = new List<Vector2>();
            const float across = 0.064f, down = 0.058f;
            for (int row = 0; Rules.Near + row * down <= Rules.Far + 0.001f; row++)
                for (int i = -7; i <= 7; i++)
                {
                    var at = new Vector2((i + (row % 2 == 0 ? 0f : 0.5f)) * across, Mathf.Min(Rules.Near + row * down, Rules.Far));
                    if (Room(at)) all.Add(at);
                }
            return all.ToArray();
        }

        static bool Clear(Side s, Vector2 at, int but, float apart)
        {
            for (int n = 0; n < s.Pieces.Length; n++)
                if (n != but && s.Pieces[n].Where == Where.Loose && (s.Pieces[n].At - at).sqrMagnitude < apart * apart) return false;
            return true;
        }

        /// <summary>A free spot: any, or the one nearest to where somebody wants to put something.</summary>
        Vector2 Spot(Side s, int but, Vector2? near)
        {
            if (near.HasValue && Room(near.Value) && Clear(s, near.Value, but, Rules.Apart)) return near.Value;
            Vector2 best = Spots[0];
            float least = float.MaxValue;
            foreach (var spot in Spots)
            {
                var at = near.HasValue ? spot : spot + new Vector2(Any(-0.003f, 0.003f), Any(-0.002f, 0.002f));
                float far = near.HasValue ? (at - near.Value).sqrMagnitude : Any(0f, 1f);
                if (!Clear(s, at, but, near.HasValue ? Rules.Apart : 0.05f)) far += 100f; // better on top of another than nowhere
                if (far < least) { least = far; best = at; }
            }
            return best;
        }

        // ---------------------------------------------------------------- flying

        /// <summary>Three hops: where in the flight it first touches the table, and the second time.</summary>
        public const float Bounce1 = 0.60f, Bounce2 = 0.86f;

        /// <summary>Where a loose piece is now, over its player's half, and how much of its tumbling is still to come: 1 to 0.</summary>
        public static Vector3 Path(in Piece p, float clock, out float tumble)
        {
            float t = p.Long > 0f ? Mathf.Clamp01((clock - p.Left) / p.Long) : 1f;
            tumble = (1f - t) * (1f - 0.35f * t);
            float hop, along, high = 0.45f * p.Long * p.Long * 1.4f; // how high the first one goes
            if (t < Bounce1)
            {
                float k = t / Bounce1;
                along = 0.76f * (1f - Mathf.Pow(1f - k, 1.5f)); // away at once, and slower and slower
                hop = Mathf.Lerp(p.Start, 0f, k * k) + high * 4f * k * (1f - k);
            }
            else if (t < Bounce2) { float k = (t - Bounce1) / (Bounce2 - Bounce1); along = 0.76f + 0.18f * k; hop = high * 0.22f * 4f * k * (1f - k); }
            else { float k = (t - Bounce2) / (1f - Bounce2); along = 0.94f + 0.06f * k; hop = high * 0.05f * 4f * k * (1f - k); }
            var at = Vector2.Lerp(p.From, p.At, along);
            return new Vector3(at.x, Rules.Unit * 0.5f + hop, at.y);
        }

        /// <summary>Sends a piece off through the air to a spot of its own.</summary>
        void Throw(Side s, int n, Vector2 from, float start, float long_, bool spin = true)
        {
            ref var p = ref s.Pieces[n];
            p.Where = Where.Whole; // so that it isn't in its own way
            var to = Spot(s, n, null);
            p = new Piece { Where = Where.Loose, Twist = spin ? dice.Next(Puzzle.Kinds(n)) : p.Twist, At = to, From = from, Start = start, Left = Clock, Long = long_, Yaw = Any(-32f, 32f) };
        }

        void Smash(Side s)
        {
            s.Charge = 1f - Rules.FirstCharge / Rules.Charge;
            s.Busy = Rules.Free;
            for (int n = 0; n < s.Pieces.Length; n++) s.Pieces[n].Where = Where.Whole;
            // In any order, or the same ones would always get the good spots.
            var order = new int[Puzzle.Pieces];
            for (int i = 0; i < order.Length; i++) { int k = dice.Next(i + 1); order[i] = order[k]; order[k] = i; }
            foreach (int n in order)
            {
                var c = Puzzle.Cells[n] * Rules.Unit;
                Throw(s, n, new Vector2(c.x, Rules.CubeZ + c.z), Rules.Unit * (1f + Puzzle.Cells[n].y), Any(0.62f, 1.02f));
            }
        }

        // ---------------------------------------------------------------- what players do

        /// <summary>Whether they can use their hands.</summary>
        public bool Able(int who) => Phase == Phase.Build && Clock >= Sides[who].Busy && Sides[who].Fist < 0f && !Sides[who].Braced;

        /// <summary>The other one's fist is up, and there's still time to hold on.</summary>
        public bool Threatened(int who) => Phase == Phase.Build && Sides[1 - who].Fist >= 0f && !Sides[who].Braced && Sides[who].Fist < 0f;

        /// <summary>How much of that time is left, 1 to 0.</summary>
        public float TimeToHold(int who) => Mathf.Clamp01(1f - (Clock - Sides[1 - who].Fist) / Rules.WindUp);

        public void Steer(int who, Hand hand)
        {
            var s = Sides[who];
            hand.At = new Vector2(Mathf.Clamp(hand.At.x, -0.5f, 0.5f), Mathf.Clamp(hand.At.y, 0.05f, 0.75f));
            hand.High = Mathf.Clamp(hand.High, 0f, 0.4f);
            hand.View = Mathf.Clamp(hand.View, 0, Puzzle.Views - 1);
            hand.Twist = s.Held < 0 ? 0 : Mathf.Clamp(hand.Twist, 0, Puzzle.Kinds(s.Held) - 1);
            s.Hand = hand;
        }

        public bool Do(int who, Order o)
        {
            var s = Sides[who];
            if (Phase != Phase.Build) return false;
            if (o.Verb == Verb.Act) return Act(who, Sides[who].Sees < 0f ? Clock : Mathf.Clamp(o.At.x, Clock - 1f, Clock), o.What == TooSoon);
            if (!Able(who)) return false;
            switch (o.Verb)
            {
                case Verb.Take:
                {
                    if (s.Held >= 0 || o.What < 0 || o.What >= Puzzle.Pieces) return false;
                    ref var p = ref s.Pieces[o.What];
                    if (p.Where != Where.Loose || !p.Landed(Clock)) return false;
                    p.Where = Where.Held;
                    s.Held = o.What; s.Hand.Twist = p.Twist;
                    Tell(Happening.Took, who, o.What);
                    return true;
                }
                case Verb.Pull:
                {
                    if (s.Held >= 0 || o.What < 0 || o.What >= Puzzle.Pieces) return false;
                    int n = s.In(o.What);
                    if (n < 0 || s.IsRight(n)) return false;
                    s.Pieces[n].Where = Where.Held;
                    s.Held = n; s.Hand.Twist = s.Pieces[n].Twist;
                    Tell(Happening.Pulled, who, o.What);
                    return true;
                }
                case Verb.Put:
                {
                    if (s.Held < 0) return false;
                    int n = s.Held;
                    var to = Spot(s, n, o.At);
                    s.Pieces[n] = new Piece { Where = Where.Loose, Twist = Mathf.Clamp(o.Twist, 0, Puzzle.Kinds(n) - 1), At = to, From = o.At, Start = 0.06f, Left = Clock, Long = 0.22f, Yaw = s.Pieces[n].Yaw };
                    s.Held = -1;
                    Tell(Happening.Put, who, n);
                    return true;
                }
                case Verb.Fit:
                {
                    if (s.Held < 0 || o.What < 0 || o.What >= Puzzle.Pieces || !Puzzle.Alike(s.Held, o.What)) return false;
                    int n = s.Held, there = s.In(o.What);
                    if (there >= 0 && s.IsRight(there)) return false;
                    ref var p = ref s.Pieces[n];
                    p.Where = Where.Fitted; p.Slot = o.What; p.Twist = Mathf.Clamp(o.Twist, 0, Puzzle.Kinds(n) - 1);
                    s.Held = -1;
                    if (there >= 0) { s.Pieces[there].Where = Where.Held; s.Held = there; s.Hand.Twist = s.Pieces[there].Twist; } // what was in there comes out
                    if (!s.IsRight(n)) { Tell(Happening.Loose, who, o.What); return true; }
                    s.Right++; s.RightAt = Clock; s.Last = n;
                    Tell(Happening.Fitted, who, o.What);
                    if (s.Right == Puzzle.Pieces) { Winner = who; End(); Tell(Happening.Won, who); }
                    else if (s.Right == Puzzle.Pieces - 3) Tell(Happening.Close, who);
                    return true;
                }
            }
            return false;
        }

        /// <summary>What an order to Act says if it was too early where the joiner is: it must not become a thump on the way here.</summary>
        public const int TooSoon = 1;

        /// <summary>
        /// One button for both: hold on while the other's fist is up, or else raise your own. If it's time for neither, that costs them:
        /// or they could just keep pressing. now: when they pressed, by their own clock.
        /// </summary>
        bool Act(int who, float now, bool soon)
        {
            var s = Sides[who];
            if (s.Braced || s.Fist >= 0f || Clock < s.Busy) return false;
            bool ready = s.Charge >= 1f && !soon;
            // A joiner who was about to thump holds on instead, even if they hadn't seen the fist yet.
            if (Threatened(who) && now >= s.Numb && (ready || Sides[1 - who].Fist <= now)) { s.Braced = true; Tell(Happening.Braced, who); return true; }
            if (ready && !Threatened(who)) { s.Fist = Clock; Tell(Happening.FistUp, who); return true; }
            s.Numb = now + Rules.TooEarly;
            Tell(Happening.Early, who);
            return true;
        }

        /// <summary>Whether it's clear if they held on until then. Somebody online may have, without this machine having heard of it yet.</summary>
        bool Judged(Side other, float then) => other.Braced || other.Sees < 0f || other.Sees >= then || Clock >= then + Rules.Grace;

        void Thump(int who)
        {
            Side s = Sides[who], other = Sides[1 - who];
            s.Fist = -1f; s.Charge = 0f; s.Busy = Clock + Rules.Recover;
            Tell(Happening.Thump, who);
            bool held = other.Braced;
            other.Braced = false;
            // Everything on the table jumps. On their own side, and around somebody who holds on, it comes down where it was.
            for (int p = 0; p < 2; p++)
                for (int n = 0; n < Puzzle.Pieces; n++)
                {
                    ref var one = ref Sides[p].Pieces[n];
                    if (one.Where != Where.Loose || !one.Landed(Clock)) continue;
                    one.From = one.At; one.Start = 0f; one.Left = Clock; one.Long = Any(0.24f, 0.36f);
                }
            Tell(held ? Happening.Held : Happening.Shaken, 1 - who);
            if (held) return;

            other.Busy = Clock + Rules.Shaken;
            // On the other's, nothing does.
            for (int n = 0; n < Puzzle.Pieces; n++)
            {
                if (other.Pieces[n].Where != Where.Loose) continue;
                var at = Path(other.Pieces[n], Clock, out _);
                Throw(other, n, new Vector2(at.x, at.z), at.y - Rules.Unit * 0.5f, Any(0.42f, 0.62f));
            }
            if (other.Held >= 0)
            {
                int n = other.Held;
                other.Held = -1;
                Throw(other, n, other.Hand.At, 0.10f, Any(0.55f, 0.7f));
            }
            for (int n = 0; n < Puzzle.Pieces; n++)
                if (other.Pieces[n].Where == Where.Fitted && (!other.IsRight(n) || n == other.Last)) Fall(1 - who, n);
            other.Last = -1;
        }

        /// <summary>A piece comes out of the cube again.</summary>
        void Fall(int who, int n)
        {
            var s = Sides[who];
            if (s.IsRight(n)) { s.Right--; s.RightAt = Clock; }
            var c = Puzzle.Held(s.Hand.View) * (Puzzle.Cells[s.Pieces[n].Slot] * Rules.Unit);
            Tell(Happening.Fell, who, n);
            Throw(s, n, new Vector2(c.x, Rules.CubeZ + c.z), Rules.CubeY + c.y, Any(0.6f, 0.8f));
        }
    }
}
