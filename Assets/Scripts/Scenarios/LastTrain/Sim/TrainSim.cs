using System;

namespace Train.Sim
{
    /// <summary>
    /// The game itself: turns in which both pick three moves in secret, which then play out at the same time. There are no scene
    /// objects in here; LastTrain.cs steps it 60 times a second, and TrainView shows it. What a turn comes to is worked out the
    /// moment both have picked (see Beats); after that the clock only walks through it.
    /// </summary>
    public sealed class TrainSim
    {
        public float Time, Clock = Rules.Seconds;
        public Stage Stage = Stage.Plan;
        /// <summary>Seconds in this stage.</summary>
        public float Since;
        /// <summary>Counted from 0. And the carriage they are on, from the back.</summary>
        public int Turn, Carriage;
        /// <summary>Which move of this turn the tunnel comes on, or -1.</summary>
        public int Tunnel = -1;
        /// <summary>Time is up and it's level: both are down to one heart, and every turn starts with both guns loaded.</summary>
        public bool NextHit;
        /// <summary>0 while it goes on, 1 or 2 for who won. And seconds since.</summary>
        public int Outcome;
        public float Over;

        /// <summary>How it stands before this turn; during a Show, after what has been played of it, see Now.</summary>
        public Board Board = Board.Fresh;
        public readonly Move[][] Plans = { new Move[Rules.Beats], new Move[Rules.Beats] };
        public readonly int[] Picked = new int[2];
        public readonly Beat[] Beats = new Beat[Rules.Beats];
        /// <summary>How many of this turn's moves there are: fewer than three if somebody goes down.</summary>
        public int BeatCount;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 24;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Random dice;
        // What is still to happen in this stage, in order.
        readonly (float At, Moment What)[] ahead = new (float, Moment)[64];
        int aheadCount, aheadNext;
        int lastTunnel = -1;

        public TrainSim(int seed) => dice = new Random(seed);

        void Tell(Happening kind, int who = 0, int what = 0) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what };

        public float PlanTime => Turn == 0 ? Rules.FirstPlanTime : Rules.PlanTime;
        /// <summary>The move that is playing out, or the last one there was, and how far into it they are.</summary>
        public int Playing => Stage != Stage.Show ? -1 : Math.Max(0, Math.Min(BeatCount - 1, (int)Math.Floor((Since - Rules.Lead) / Rules.Beat)));

        /// <summary>a, b: what each player picks in this step, or None.</summary>
        public void Step(Move a, Move b, float dt)
        {
            Time += dt;
            Since += dt;
            if (Outcome != 0) Over += dt;
            else Clock = Math.Max(0f, Clock - dt);
            switch (Stage)
            {
                case Stage.Plan:
                    Pick(0, a); Pick(1, b);
                    bool both = Picked[0] == Rules.Beats && Picked[1] == Rules.Beats;
                    if (both && Since < PlanTime - Rules.LockTime) Since = PlanTime - Rules.LockTime;
                    if (Since >= PlanTime) Reveal();
                    break;
                case Stage.Show:
                    Happen();
                    if (Outcome == 0 && Since >= Rules.Lead + Rules.Beat * BeatCount + Rules.Tail) EndTurn();
                    break;
                case Stage.Shift:
                    Happen();
                    if (Since >= Rules.ShiftTime) NewTurn();
                    break;
            }
        }

        // ---------------------------------------------------------------- picking

        /// <summary>Whether there will be a bullet in the gun after what has been picked so far.</summary>
        public bool WillBeLoaded(int who)
        {
            bool loaded = Board.Loaded(who);
            for (int i = 0; i < Picked[who]; i++) loaded = Plans[who][i] == Move.Duck || loaded && Plans[who][i] != Move.Shoot;
            return loaded;
        }

        public bool HasSwitched(int who) => Array.IndexOf(Plans[who], Move.Switch, 0, Picked[who]) >= 0;

        /// <summary>No shot without a bullet, and one switch a turn.</summary>
        public bool CanPick(int who, Move m) => Stage == Stage.Plan && Picked[who] < Rules.Beats && m != Move.None && (m != Move.Shoot || WillBeLoaded(who)) && (m != Move.Switch || !HasSwitched(who));

        void Pick(int who, Move m)
        {
            if (m == Move.None || Picked[who] >= Rules.Beats) return;
            if (!CanPick(who, m)) { Tell(Happening.Refused, who, (int)m); return; }
            Plans[who][Picked[who]++] = m;
            Tell(Picked[who] == Rules.Beats ? Happening.Locked : Happening.Pick, who);
        }

        // ---------------------------------------------------------------- playing it out

        void Reveal()
        {
            Stage = Stage.Show; Since = 0f;
            BeatCount = 0; aheadCount = aheadNext = 0;
            Tell(Happening.Show);
            while (BeatCount < Rules.Beats && !Board.Over)
            {
                var beat = Board.Play(Plans[0][BeatCount], Plans[1][BeatCount], BeatCount == Tunnel);
                Foresee(beat, Rules.Lead + BeatCount * Rules.Beat);
                Beats[BeatCount++] = beat;
            }
            Array.Sort(ahead, 0, aheadCount, order);
        }
        static readonly System.Collections.Generic.IComparer<(float At, Moment What)> order = System.Collections.Generic.Comparer<(float At, Moment What)>.Create((x, y) => x.At.CompareTo(y.At));

        void Later(float at, Happening kind, int who = 0, int what = 0) => ahead[aheadCount++] = (at, new Moment { Kind = kind, Who = who, What = what });

        /// <summary>Notes down everything that is going to happen in a move.</summary>
        void Foresee(Beat b, float from)
        {
            Later(from, Happening.Beat, 0, BeatCount);
            for (int i = 0; i < 2; i++)
            {
                // A hair apart, so that Player 1's always comes first.
                float t = from + i * 0.0001f;
                switch (b.Move(i))
                {
                    case Move.Shoot: Later(t + Rules.ShotAt, b.Fired(i) ? Happening.Shot : Happening.Click, i); break;
                    case Move.Duck: Later(t + Rules.DownAt, Happening.Drop, i); if (b.Hurt(i) == Hurt.None) Later(t + Rules.LoadAt, Happening.Load, i); break;
                    case Move.Switch: Later(t + 0.08f, Happening.Hop, i); Later(t + Rules.ThereAt, Happening.Land, i); break;
                    case Move.Kick: Later(t + 0.1f, Happening.Step, i); if (b.Hurt(i) != Hurt.Shot) Later(t + Rules.KickAt - 0.12f, Happening.Kick, i); break;
                }
                if (b.Hurt(i) != Hurt.None) Later(t + Beat.When(b.Hurt(i)) + 0.002f, Happening.Hurt, i, (int)b.Hurt(i));
                if (!b.Spared && b.After.Hearts(i) <= 0) Later(t + Beat.When(b.Hurt(i)) + 0.004f, Happening.Over, i);
            }
            if (b.Met) Later(from + Rules.ShotAt + 0.001f, Happening.Met);
            if (b.Clash) Later(from + Rules.KickAt, Happening.Clash);
            if (b.Tunnel) Later(from + Rules.TunnelAt, Happening.Tunnel);
        }

        void Happen()
        {
            for (; aheadNext < aheadCount && ahead[aheadNext].At <= Since; aheadNext++)
            {
                var m = ahead[aheadNext].What;
                Tell(m.Kind, m.Who, m.What);
                if (m.Kind == Happening.Over && Outcome == 0) Outcome = 2 - m.Who;
            }
        }

        void EndTurn()
        {
            if (Clock <= 0f && !NextHit)
            {
                if (Board.Hearts0 != Board.Hearts1)
                {
                    Outcome = Board.Hearts0 > Board.Hearts1 ? 1 : 2;
                    Tell(Happening.Over, 2 - Outcome);
                    return;
                }
                NextHit = true;
                Board.Hearts0 = Board.Hearts1 = 1;
                Tell(Happening.NextHit);
            }
            if (Carriage < Rules.Carriages - 1 && Turn + 1 >= (Carriage + 1) * Rules.TurnsEach)
            {
                Stage = Stage.Shift; Since = 0f;
                Carriage++;
                Board = Board.On(Carriage);
                aheadCount = aheadNext = 0;
                Later(Rules.UncoupleAt, Happening.Uncouple);
                // The one in front has further to go, and goes first.
                Later(1.15f, Happening.Leap, 1); Later(1.75f, Happening.Land, 1);
                Later(1.65f, Happening.Leap, 0); Later(2.25f, Happening.Land, 0);
                Array.Sort(ahead, 0, aheadCount, order);
                return;
            }
            NewTurn();
        }

        void NewTurn()
        {
            Stage = Stage.Plan; Since = 0f;
            Turn++;
            for (int i = 0; i < 2; i++) { Picked[i] = 0; Array.Clear(Plans[i], 0, Rules.Beats); }
            BeatCount = 0;
            // Two empty guns with no room to back off could kick each other for good.
            if (NextHit) Board.Loaded0 = Board.Loaded1 = true;
            // Every other turn, and every turn on the last carriage. Never on the same move twice running.
            Tunnel = -1;
            if (Turn % 2 == 1 || Carriage == Rules.Carriages - 1)
            {
                Tunnel = lastTunnel < 0 ? dice.Next(Rules.Beats) : (lastTunnel + 1 + dice.Next(Rules.Beats - 1)) % Rules.Beats;
                lastTunnel = Tunnel;
            }
            Tell(Happening.Turn);
        }
    }
}
