using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Watch.Sim
{
    /// <summary>What a player does in one step: head down and at the lock, or not.</summary>
    public struct Stick
    {
        public bool Down;

        /// <summary>It counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1;

        void Go(ref Press p) => p.Do(ref Down);
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }
    }

    public enum Ev
    {
        /// <summary>Who has their head down, or up again.</summary>
        Down, Up,
        /// <summary>Who has got pin N open. Slip: who let go of one that was half done.</summary>
        Pin, Slip,
        /// <summary>It took a step, and is N steps from player 1 now. Who: the one it's after.</summary>
        Step,
        /// <summary>It's after Who now. N: 1 if the other one has stared it down, 0 if Who was the first to look away.</summary>
        Turn,
        /// <summary>The bulb goes off for a moment, and comes on again.</summary>
        Dark, Light,
        /// <summary>Who has won, or -1. N: see End.</summary>
        Over,
    }

    /// <summary>Somebody has all pins open, it has got somebody, or the bulb is dead.</summary>
    public enum End { Out, Grab, Bulb }

    public struct Event : IMoment
    {
        public Ev Kind;
        /// <summary>-1: neither of them.</summary>
        public int Who;
        public int N;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who + 1 << 4 | N << 6;
            t.Do(ref all);
            Kind = (Ev)Mathf.Min(all & 15, (int)Ev.Over); Who = Mathf.Min(1, (all >> 4 & 3) - 1); N = all >> 6 & 31;
        }
    }

    public sealed class Player
    {
        public readonly int Who;
        /// <summary>0 looking up, 1 down at the lock.</summary>
        public float Head;
        /// <summary>How many are open, and how far the one they're on has got, 0 to 1.</summary>
        public int Pins;
        public float Pin;
        /// <summary>How long they've looked it in the face, while it's after them.</summary>
        public float Stare;
        public Stick Held;

        public Player(int who) { Who = who; }

        public void Sync(Tape t)
        {
            t.Do(ref Head); t.Do(ref Pins); t.Do(ref Pin); t.Do(ref Stare); t.Do(ref Held.Down);
            Pins = Mathf.Clamp(Pins, 0, Rules.Pins);
        }
    }

    /// <summary>
    /// Two people at two padlocks, and a dummy between them that only moves while neither of them looks at it. It's always after one of the
    /// two: first after whoever looks down first, and from then on after whoever didn't stare it down last.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        public const int Kept = 24;

        public readonly Player[] P = { new Player(0), new Player(1) };
        /// <summary>It stands so many steps from player 1, and Far less that from player 2.</summary>
        public int At = Rules.Start;
        /// <summary>Who it's after. -1: nobody yet.</summary>
        public int After = -1;
        /// <summary>Until it takes its next step.</summary>
        public float Wait;
        /// <summary>Seconds left in the bulb. Dark: how long it's off for now.</summary>
        public float Bulb = Rules.Bulb, Dark;
        /// <summary>It next goes off when it has been on for this long.</summary>
        public float Next;

        public bool Over;
        public int Winner = -1;
        public End How;
        /// <summary>How long it has been over.</summary>
        public float Ended;

        public int Tick { get; private set; }
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The joiner's copy: it doesn't say when it is over.</summary>
        public bool Led;

        readonly Dice dice;

        public Match(int seed) { dice = new Dice(seed); Next = Rules.First + 3f * (float)dice.NextDouble(); }

        /// <summary>Steps between it and a player.</summary>
        public int Away(int who) => who == 0 ? At : Rules.Far - At;
        /// <summary>It could be seen by them.</summary>
        public bool Sees(int who) => P[who].Head < 0.5f && Dark <= 0f;
        /// <summary>How far they are with staring it down, 0 to 1.</summary>
        public float Stared(int who) => Mathf.Clamp01(P[who].Stare / Rules.Stare(Away(who)));
        /// <summary>For when somebody else's clock has run out.</summary>
        public int Ahead => After < 0 ? -1 : 1 - After;

        void Say(Ev kind, int who = -1, int n = 0)
        {
            var e = new Event { Kind = kind, Who = who, N = n };
            Moments.Add(e); Events.Add(e);
        }

        public void Step(in Stick a, in Stick b)
        {
            Tick++;
            P[0].Held = a; P[1].Held = b;
            if (Over) { Ended += Rules.Frame; return; }
            Light();
            if (Bulb <= 0f) { Finish(Ahead, End.Bulb); return; }

            bool first = Nod(P[0]), second = Nod(P[1]);
            if (After < 0 && (first || second)) Turn(first && second ? dice.Next(2) : first ? 0 : 1, 0);
            foreach (var p in P) if (!Sees(p.Who) || After != p.Who) p.Stare = 0f;
            if (After >= 0 && Sees(After) && (P[After].Stare += Rules.Frame) >= Rules.Stare(Away(After))) Turn(1 - After, 1);

            first = Pick(P[0]); second = Pick(P[1]);
            if (first || second) { Finish(first && second ? dice.Next(2) : first ? 0 : 1, End.Out); return; }
            Walk();
        }

        void Light()
        {
            Bulb = Mathf.Max(0f, Bulb - Rules.Frame);
            if (Dark > 0f) { if ((Dark -= Rules.Frame) <= 0f) { Dark = 0f; Say(Ev.Light); } }
            else if (Rules.Bulb - Bulb > Next)
            {
                Dark = Rules.Dark * Mathf.Lerp(0.8f, 1.3f, (float)dice.NextDouble());
                Next += Dark + Mathf.Lerp(3.5f, 7f, (float)dice.NextDouble()) * Mathf.Max(0.4f, Bulb / 38f);
                Say(Ev.Dark);
            }
        }

        /// <summary>Head down, or up. Says whether it has just gone down.</summary>
        bool Nod(Player p)
        {
            float was = p.Head;
            p.Head = Mathf.Clamp01(was + (p.Held.Down ? 1f : -1f) * Rules.Frame / Rules.Head);
            if (was >= 0.5f && p.Head < 0.5f) Say(Ev.Up, p.Who);
            if (was >= 0.5f || p.Head < 0.5f) return false;
            Say(Ev.Down, p.Who);
            return true;
        }

        /// <summary>At the lock. Says whether that was the last pin.</summary>
        bool Pick(Player p)
        {
            if (!p.Held.Down)
            {
                if (p.Head >= 0.9f) return false;
                if (p.Pin > 0.1f) Say(Ev.Slip, p.Who);
                p.Pin = 0f; // one that is half done drops back
                return false;
            }
            if (p.Head < 1f || p.Pins == Rules.Pins || (p.Pin += Rules.Frame / Rules.Pin) < 1f) return false;
            p.Pin = 0f;
            Say(Ev.Pin, p.Who, ++p.Pins);
            return p.Pins == Rules.Pins;
        }

        void Walk()
        {
            if (Sees(0) || Sees(1)) { Wait = Mathf.Max(Wait, Rules.Still); return; }
            if (After < 0 || (Wait -= Rules.Frame) > 0f || Away(After) == 0) return;
            Wait += Rules.Step;
            At += After == 0 ? -1 : 1;
            Say(Ev.Step, After, At);
            if (Away(After) == 0) Finish(1 - After, End.Grab);
        }

        void Turn(int to, int how)
        {
            After = to; Wait = Rules.Turn;
            P[0].Stare = P[1].Stare = 0f;
            Say(Ev.Turn, to, how);
        }

        void Finish(int winner, End how)
        {
            if (Led) return;
            Over = true; Winner = winner; How = how;
            Say(Ev.Over, winner, (int)how);
        }

        public void Sync(Tape t)
        {
            int tick = Tick; t.Do(ref tick); Tick = tick;
            foreach (var p in P) p.Sync(t);
            int all = At | After + 1 << 5 | (Over ? 1 << 7 : 0) | Winner + 1 << 8 | (int)How << 10;
            t.Do(ref all);
            At = Mathf.Min(all & 31, Rules.Far); After = Mathf.Min(1, (all >> 5 & 3) - 1); Over = (all >> 7 & 1) != 0; Winner = Mathf.Min(1, (all >> 8 & 3) - 1); How = (End)Mathf.Min(all >> 10 & 3, 2);
            t.Do(ref Wait); t.Do(ref Bulb); t.Do(ref Dark); t.Do(ref Next); t.Do(ref Ended);
            dice.Sync(t);
            Moments.Sync(t);
        }
    }
}
