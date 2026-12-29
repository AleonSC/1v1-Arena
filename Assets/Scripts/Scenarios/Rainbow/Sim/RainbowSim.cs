using UnityEngine;

namespace Rainbow.Sim
{
    /// <summary>What just happened, for sounds and sparks.</summary>
    public enum Happening : byte
    { None, Jump, Land, Bounce, Bump, Hit, Spill, Pick, Fall, Back, Flag, Grab, Lunge, Slip, Mantle, Home, Clink, LastCall, Empty, Out }

    public struct Moment
    {
        public Happening Kind;
        public int Who;
        /// <summary>Where, on their own course, and how much of it.</summary>
        public Vector3 At;
        public float Much;
    }

    /// <summary>
    /// The race: two people, two courses, sixty coins each and ten more at every flag. Most gold in the pot wins. No scene objects, so it runs just as well in a test.
    /// </summary>
    public sealed class RainbowSim
    {
        public const int Kept = 16;

        public readonly Runner[] Runners = { new Runner(), new Runner() };
        public float Time, Clock = Rules.Seconds;
        /// <summary>Seconds the second one has left once the first is home. Less than 0: nobody is.</summary>
        public float LastCall = -1f;
        /// <summary>Whoever got to the pot first, or -1.</summary>
        public int First = -1;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>How long it takes to empty a sack into the pot.</summary>
        public const float PourTime = 3.2f;

        public RainbowSim()
        {
            for (int p = 0; p < 2; p++)
            {
                int who = p;
                Runners[p].Tell = (kind, at, much) => Tell(kind, who, at, much);
            }
        }

        void Tell(Happening kind, int who, Vector3 at, float much) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, At = at, Much = much };

        /// <summary>What a player's gold counts for: what is in the pot, and the bonus for being first.</summary>
        public int Total(int p) => Runners[p].Banked < 0 ? 0 : Runners[p].Banked + (First == p ? Rules.FirstBonus : 0);

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            bool over = Outcome != 0;
            Runners[0].Step(over ? default : a, Time, dt);
            Runners[1].Step(over ? default : b, Time, dt);
            if (over) return;
            Clock = Mathf.Max(0f, Clock - dt);

            for (int p = 0; p < 2; p++)
            {
                var r = Runners[p];
                if (r.Banked >= 0 && First < 0) { First = p; LastCall = Rules.LastCall; Tell(Happening.LastCall, 1 - p, Runners[1 - p].At, 1f); }
                bool empty = r.Banked < 0 && r.Sack.Count == 0;
                if (empty && r.EmptyFor == 0f) Tell(Happening.Empty, p, r.At, 1f);
                r.EmptyFor = empty ? r.EmptyFor + dt : 0f;
                if (r.EmptyFor > Rules.EmptyFor) { Tell(Happening.Out, p, r.At, 1f); End(2 - p); return; }
            }
            if (First >= 0)
            {
                Runner first = Runners[First], other = Runners[1 - First];
                bool poured = first.DoingFor > PourTime;
                if (other.Banked < 0)
                {
                    LastCall = Mathf.Max(0f, LastCall - dt);
                    // Nothing left to run for, or no time to do it in.
                    int most = other.Sack.Count + other.Sack.Loose + (Rules.Flags - other.Flag) * Rules.FlagCoins;
                    if (LastCall <= 0f || poured && most <= Total(First)) End(First + 1);
                }
                else if (poured && other.DoingFor > PourTime) End(Total(0) == Total(1) ? 3 : Total(0) > Total(1) ? 1 : 2);
                return;
            }
            if (Clock > 0f) return;
            float ahead = Runners[0].Along - Runners[1].Along;
            End(Mathf.Abs(ahead) < 0.002f ? 3 : ahead > 0f ? 1 : 2);
        }

        void End(int outcome) => Outcome = outcome;
    }
}
