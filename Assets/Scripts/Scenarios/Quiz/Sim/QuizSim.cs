using System;
using System.Collections.Generic;

namespace Quiz.Sim
{
    public enum Phase
    {
        Ready,
        /// <summary>What the next question is about.</summary>
        Card,
        /// <summary>It's read out, and whoever buzzes first has it.</summary>
        Ask,
        /// <summary>Somebody has buzzed. Online: a moment to hear if the other was earlier.</summary>
        Close,
        /// <summary>Whoever buzzed answers, or dares the other to.</summary>
        Answer,
        Dared,
        /// <summary>Both answer, in secret.</summary>
        Everyone,
        /// <summary>Both turn a dial: the nearest wins.</summary>
        Dial,
        /// <summary>A drum roll.</summary>
        Drums,
        Reveal,
        /// <summary>A trapdoor opens.</summary>
        Fall,
        Done
    }

    /// <summary>
    /// A quiz with trapdoors. Every wrong answer costs a bolt, every right one costs the other a bolt, and without bolts it's a long
    /// way down. No scene objects.
    /// </summary>
    public sealed class QuizSim
    {
        public const int Kept = 16;

        readonly Bank bank;
        readonly Random dice;
        public Phase Phase;
        /// <summary>Since the phase began.</summary>
        public float Time;
        public int Round;
        public Question Q = new Question();
        public readonly List<Question> Before = new List<Question>();
        public readonly int[] Bolts = { Rules.Bolts, Rules.Bolts }, Dares = { Rules.Dares, Rules.Dares };

        /// <summary>How long the question has been read out: what a buzz goes by.</summary>
        public float Clock;
        /// <summary>Who buzzed, and who has to answer now. -1: nobody, or both.</summary>
        public int Buzzer = -1, Turn = -1;
        public readonly Way[] Picks = new Way[2];
        /// <summary>What the dials say, and how long they have been turned.</summary>
        public readonly float[] Dials = new float[2];
        readonly float[] held = new float[2];
        readonly int[] heldWay = new int[2];
        /// <summary>For the reveal: who was right (1) or wrong (2), and who loses a bolt.</summary>
        public readonly int[] Verdict = new int[2];
        readonly bool[] losing = new bool[2];
        bool mercy, heat;
        int bullseye = -1;
        public int Winner = -1;

        /// <summary>Online: how long a buzz waits for one that was earlier but had further to travel.</summary>
        public float Grace;
        float buzzedAt;
        Sort last = Sort.Number;

        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        public QuizSim(Bank bank, int seed)
        {
            this.bank = bank;
            dice = new Random(seed);
        }

        void Tell(Happening kind, int who = -1, int what = 0) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what };
        void Enter(Phase next) { Phase = next; Time = 0f; }

        /// <summary>How many letters of the question can be read.</summary>
        public static int Shown(Question q, float clock) => Math.Min(q.Ask.Length, (int)(clock * Rules.Letters));
        /// <summary>When all of it is out.</summary>
        public static float Out(Question q) => q.Ask.Length / Rules.Letters;
        /// <summary>When an answer turns up on the board, if nobody buzzes. They come in the order Up, Left, Right, Down.</summary>
        public static float Turns(Question q, int answer) => Out(q) + Rules.EachAnswer * (answer + 1);
        /// <summary>How long somebody has, in this phase. 0: nobody has to do anything.</summary>
        public static float Limit(Phase phase) => phase switch { Phase.Answer => Rules.Answer, Phase.Dared => Rules.Dared, Phase.Everyone => Rules.Everyone, Phase.Dial => Rules.Dial, _ => 0f };

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            switch (Phase)
            {
                case Phase.Ready: Next(); break;
                case Phase.Card: if (Time >= Rules.Card) { Clock = 0f; Enter(Phase.Ask); } break;
                case Phase.Ask:
                    Clock += dt;
                    if (Q.Sort == Sort.Number)
                    {
                        if (Clock > Out(Q) + 0.5f) { Enter(Phase.Dial); Tell(Happening.Dials); }
                        break;
                    }
                    // Both in the same step: a coin decides, not who is player 1.
                    if (a.Go && b.Go) { if (dice.Next(2) == 0) b.Go = false; else a.Go = false; }
                    if (a.Go) Buzz(0, Clock); else if (b.Go) Buzz(1, Clock);
                    else if (Clock > Turns(Q, 3) + Rules.Nobody) { Turn = -1; Enter(Phase.Everyone); Tell(Happening.Everyone); }
                    break;
                case Phase.Close:
                    if (Buzzer == 1 && a.Go) Buzz(0, buzzedAt + Time); else if (Buzzer == 0 && b.Go) Buzz(1, buzzedAt + Time);
                    if (Time >= Grace) Take();
                    break;
                case Phase.Answer: Answering(Buzzer == 0 ? a : b, true); break;
                case Phase.Dared: Answering(Buzzer == 0 ? b : a, false); break;
                case Phase.Everyone:
                    Decide(0, a.Pick); Decide(1, b.Pick);
                    if (Picks[0] != Way.None && Picks[1] != Way.None && Time > 0.5f || Time >= Rules.Everyone) { Quiet(0); Quiet(1); Judge(); }
                    break;
                case Phase.Dial:
                    TurnDial(0, a, dt); TurnDial(1, b, dt);
                    if (Time >= Rules.Dial) Judge();
                    break;
                case Phase.Drums: if (Time >= Rules.Drums) Verdicts(); break;
                case Phase.Reveal:
                    if (Time < Rules.Reveal) break;
                    if (Bolts[0] <= 0 || Bolts[1] <= 0) { Winner = Bolts[0] <= 0 ? 1 : 0; Enter(Phase.Fall); Tell(Happening.Drop, 1 - Winner); }
                    else Next();
                    break;
                case Phase.Fall: if (Time >= Rules.Fall) Enter(Phase.Done); break;
            }
        }

        // ---------------------------------------------------------------- the question

        void Next()
        {
            if (Round > 0) Before.Add(Q);
            Round++;
            int roll = dice.Next(100), level = Hard();
            Question q = null;
            if (Round > 1)
            {
                if (roll < Rules.Numbers && last != Sort.Number) q = bank.Pick(Sort.Number, level, dice);
                else if (roll < Rules.Numbers + Rules.Truths && last != Sort.Truth) q = bank.Pick(Sort.Truth, level, dice);
                else if (roll < Rules.Numbers + Rules.Truths + Rules.Quick) q = Maker.Make(level, dice, Before);
            }
            Begin(q ?? bank.Pick(Sort.Choice, level, dice) ?? Maker.Make(level, dice, Before));
        }

        /// <summary>Asks this one next.</summary>
        public void Begin(Question q)
        {
            Q = q;
            last = q.Sort;
            Buzzer = Turn = -1; Clock = 0f; bullseye = -1; mercy = heat = false;
            // Both dials start at the same place, which says nothing about the answer.
            float start = (float)Math.Round(q.Low + (q.High - q.Low) * (0.25 + 0.5 * dice.NextDouble()));
            for (int p = 0; p < 2; p++) { Picks[p] = Way.None; Verdict[p] = 0; losing[p] = false; Dials[p] = start; held[p] = 0f; heldWay[p] = 0; }
            Enter(Phase.Card);
            Tell(Happening.Card, -1, (int)q.Sort);
        }

        int Hard()
        {
            int roll = dice.Next(100);
            if (Round <= 1) return 1;
            if (Round <= 3) return roll < 55 ? 1 : 2;
            if (Round <= 7) return roll < 25 ? 1 : roll < 75 ? 2 : 3;
            return roll < 15 ? 1 : roll < 60 ? 2 : 3;
        }

        // ---------------------------------------------------------------- the buzzer

        /// <summary>at: the clock on the screen of whoever pressed it, which is what counts.</summary>
        public void Buzz(int who, float at)
        {
            if (Q.Sort == Sort.Number || at < 0f) return;
            if (Phase == Phase.Ask) { Buzzer = who; buzzedAt = Math.Min(at, Clock); Enter(Phase.Close); if (Grace <= 0f) Take(); }
            else if (Phase == Phase.Close && who != Buzzer && at < buzzedAt) { Buzzer = who; buzzedAt = at; }
        }

        void Take()
        {
            Clock = Math.Min(Clock, buzzedAt);
            Turn = Buzzer;
            Enter(Phase.Answer);
            Tell(Happening.Buzzed, Buzzer);
        }

        bool Fits(Way way) => way != Way.None && (Q.Sort != Sort.Truth || way == Way.Left || way == Way.Right);

        void Decide(int who, Way way)
        {
            if (Picks[who] != Way.None || !Fits(way)) return;
            Picks[who] = way;
            Tell(Happening.Picked, who, (int)way);
        }

        void Quiet(int who) { if (Picks[who] == Way.None) Tell(Happening.Silent, who); }

        void Answering(Pad pad, bool may)
        {
            if (may && pad.Go && Dares[Buzzer] > 0 && Time > Rules.Twice)
            {
                Dares[Buzzer]--;
                Turn = 1 - Buzzer;
                Clock = Turns(Q, 3) + 1f;
                Enter(Phase.Dared);
                Tell(Happening.Dared, Buzzer);
                return;
            }
            Decide(Turn, pad.Pick);
            if (Picks[Turn] == Way.None && Time < Limit(Phase)) return;
            Quiet(Turn);
            Judge();
        }

        // ---------------------------------------------------------------- the dial

        void TurnDial(int who, Pad pad, float dt)
        {
            int way = pad.Turn != 0 ? pad.Turn : pad.Lift, range = Q.High - Q.Low;
            if (way == 0) { heldWay[who] = 0; return; }
            way = Math.Sign(way);
            if (way != heldWay[who])
            {
                heldWay[who] = way; held[who] = 0f;
                Move(who, way * (pad.Turn == 0 ? Math.Max(1f, range / 20) : 1f));
                return;
            }
            held[who] += dt;
            float ran = held[who] - Rules.FirstStep;
            if (ran <= 0f) return;
            float most = range / Rules.Sweep, fast = pad.Turn == 0 ? most : Math.Min(most, Rules.Slowly + most * Math.Min(1f, ran / 1.6f) * Math.Min(1f, ran / 1.6f));
            Move(who, way * Math.Max(fast, Math.Min(Rules.Slowly, most)) * dt);
        }

        void Move(int who, float by) => Dials[who] = Math.Max(Q.Low, Math.Min(Q.High, Dials[who] + by));
        public static int Reads(float dial) => (int)Math.Floor(dial + 0.5f);

        // ---------------------------------------------------------------- right or wrong

        void Judge()
        {
            Clock = Turns(Q, 3) + 1f;
            for (int p = 0; p < 2; p++) losing[p] = false;
            if (Phase == Phase.Dial)
            {
                int a = Math.Abs(Reads(Dials[0]) - Q.Exact), b = Math.Abs(Reads(Dials[1]) - Q.Exact);
                heat = a == b;
                bullseye = heat ? -1 : a == 0 ? 0 : b == 0 ? 1 : -1;
                Verdict[0] = heat ? 0 : a < b ? 1 : 2; Verdict[1] = heat ? 0 : a < b ? 2 : 1;
                losing[0] = Verdict[0] == 2; losing[1] = Verdict[1] == 2;
            }
            else if (Turn < 0)
            {
                for (int p = 0; p < 2; p++) { Verdict[p] = Picks[p] == Q.Right ? 1 : 2; losing[p] = Verdict[p] == 2; }
                mercy = losing[0] && losing[1] && Bolts[0] <= 1 && Bolts[1] <= 1;
                if (mercy) losing[0] = losing[1] = false;
            }
            else
            {
                bool right = Picks[Turn] == Q.Right;
                Verdict[Turn] = right ? 1 : 2; Verdict[1 - Turn] = 0;
                losing[right ? 1 - Turn : Turn] = true;
            }
            Enter(Phase.Drums);
        }

        void Verdicts()
        {
            Enter(Phase.Reveal);
            for (int p = 0; p < 2; p++) if (Verdict[p] != 0) Tell(Verdict[p] == 1 ? Happening.Right : Happening.Wrong, p);
            if (heat) Tell(Happening.DeadHeat);
            if (mercy) Tell(Happening.Mercy);
            for (int p = 0; p < 2; p++) if (losing[p]) { Bolts[p]--; Tell(Happening.Bolt, p, Bolts[p]); }
            if (bullseye >= 0 && Bolts[bullseye] < Rules.Bolts) { Bolts[bullseye]++; Tell(Happening.Bullseye, bullseye, Bolts[bullseye]); }
        }

        /// <summary>Who would win if it ended now. -1: neither.</summary>
        public int Ahead => Bolts[0] == Bolts[1] ? -1 : Bolts[0] > Bolts[1] ? 0 : 1;
    }
}
