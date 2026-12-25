using System;

namespace Flesh.Sim
{
    /// <summary>
    /// The whole game: bout after bout until somebody has won enough of them. Keeps the clock and the bots, and slows time down for a
    /// moment when something happens that you'd want to see.
    /// </summary>
    public sealed class Match
    {
        /// <summary>How many of the latest moments are remembered.</summary>
        public const int Kept = 8;

        public Duel Duel { get; private set; }
        /// <summary>Counts from 1.</summary>
        public int Bout { get; private set; }
        /// <summary>Bouts won.</summary>
        public readonly int[] Falls = new int[2];
        public double Clock = Rules.Seconds;
        /// <summary>How fast time runs, next to Rules.Pace.</summary>
        public double Slow = 1;
        /// <summary>All the time the fighters have lived through, all bouts together.</summary>
        public double Time { get; private set; }

        /// <summary>This bout is over. Called: who won it, 0 or 1, or -1. OnTime: nobody fell, the clock ran out.</summary>
        public bool Ended, OnTime;
        public int Called = -1;
        /// <summary>Seconds since then.</summary>
        public double Since;
        /// <summary>All of it is over, and who won: 0, 1 or -1.</summary>
        public bool Over;
        public int Winner = -1;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Brain[] brains = new Brain[2];
        readonly int[] levels;
        int seed, steps;
        double left, slowFor;

        /// <summary>Levels: 0 to 2 for a bot, -1 for a person.</summary>
        public Match(int seed, int left, int right)
        {
            this.seed = seed; levels = new[] { left, right };
            Next();
        }

        public bool IsBot(int who) => brains[who] != null;

        void Next()
        {
            Bout++;
            Duel = new Duel();
            Clock = Rules.Seconds; Ended = OnTime = false; Called = -1; Since = 0; Slow = 1; slowFor = 0; steps = 0;
            for (int i = 0; i < 2; i++)
            {
                seed = (int)((seed * 48271L + 11) % 2147483647);
                brains[i] = levels[i] < 0 ? null : new Brain(Duel, i, levels[i], Math.Max(1, seed));
                Duel.Fighters[i].Pad.Carried = brains[i] == null;
                Duel.Fighters[i].Pad.Dx = Duel.Fighters[i].Face * 1.3;
            }
        }

        /// <summary>Plays on for `dt` seconds of the real clock.</summary>
        public void Run(double dt)
        {
            if (Ended && !Over && Since > (Decided ? Rules.Last : Rules.Rest)) { if (Decided) Over = true; else Next(); }
            if (slowFor > 0 && (slowFor -= dt) <= 0) Slow = 1;
            if (Ended) Since += dt; else Clock = Math.Max(0, Clock - dt * Slow);
            for (left += dt * Rules.Pace * Slow; left >= Rules.Step; left -= Rules.Step)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (brains[i] == null) Duel.Fighters[i].Pad.Time = Slow;
                    else if (steps % Brain.Every == 0) brains[i].Think();
                }
                steps++;
                Duel.Step();
                Time += Rules.Step;
            }
            foreach (var m in Duel.Moments) Happen(m);
            Duel.Moments.Clear();
            if (Ended) return;
            if (Duel.Over) End(Duel.Winner);
            else if (Clock <= 0 && !Duel.Fighters[0].Down && !Duel.Fighters[1].Down)
            {
                double more = Duel.Fighters[0].Blood - Duel.Fighters[1].Blood;
                OnTime = true;
                End(Math.Abs(more) < 0.01 ? -1 : more > 0 ? 0 : 1);
            }
        }

        void End(int winner)
        {
            Ended = true; Since = 0; Called = winner;
            if (winner >= 0) Falls[winner]++;
            if (Decided) Winner = Falls[0] == Falls[1] ? -1 : Falls[0] > Falls[1] ? 0 : 1;
        }
        /// <summary>Has somebody won enough bouts, or have there been enough of them?</summary>
        public bool Decided => Math.Max(Falls[0], Falls[1]) >= Rules.Falls || Bout >= Rules.MostBouts;

        void Happen(Moment m)
        {
            Moments[MomentCount++ % Kept] = m;
            switch (m.Kind)
            {
                case Happening.Wound:
                    var w = Duel.Fighters[m.On].Wounds[m.What];
                    if (w.Found != 0 || w.Broken) Pause(0.14, 0.45); else if (m.Flag && w.Depth > 0.012) Pause(0.14, 0.22);
                    break;
                case Happening.Clash: if (m.Force > 6) Pause(0.4, 0.07); break;
                case Happening.Snap: Pause(0.14, 0.6); break;
                case Happening.Down: Pause(0.25, 1.1); break;
            }
        }
        void Pause(double slow, double seconds) { if (slow <= Slow) { Slow = slow; slowFor = seconds; } }
    }
}
