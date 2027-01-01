using System;
using System.Collections.Generic;

namespace Split.Sim
{
    public enum Phase : byte { Pick, Play, Over }

    /// <summary>What a player wants done. The joiner's go to the host, which looks at them once more.</summary>
    public enum Verb : byte
    {
        None,
        /// <summary>To: the heroes they have picked, a bit each. Act other than None: and that's it.</summary>
        Pick,
        /// <summary>As far towards At as the legs carry.</summary>
        Go,
        /// <summary>Act at To, or at At. Walks there first if it has to.</summary>
        Use,
        /// <summary>Chest To, and friend To.</summary>
        Open, Help,
        End,
    }
    public struct Order
    {
        public Verb What;
        public Act Act;
        public int To;
        public Spot At;
        /// <summary>In which turn they wanted it: what comes too late is for nobody.</summary>
        public int Turn;
    }

    /// <summary>Picking heroes, then the dungeon, and the clock on both.</summary>
    public sealed class Match
    {
        public const int All = (1 << Rules.Heroes) - 1;
        public Phase Phase { get; internal set; }
        /// <summary>Who has picked whom, a bit each, and whether they are done with it.</summary>
        public readonly int[] Picks = new int[2];
        public readonly bool[] Ready = new bool[2];
        /// <summary>Seconds left to pick, for this turn, or to look at the end. Below 0: there is no clock, or it has run out.</summary>
        public float Clock { get; internal set; }
        public Game Game { get; internal set; }
        /// <summary>Joiner: how often something was missed, so that the picture has to start from what is there now.</summary>
        public int Gaps { get; internal set; }

        readonly uint seed;
        readonly Random luck;
        readonly bool timed;
        int turn = -1;

        /// <summary>timed: two people, who shouldn't have to wait for ever.</summary>
        public Match(int seed, bool timed)
        {
            this.seed = (uint)seed; this.timed = timed;
            luck = new Random(seed);
            Clock = timed ? Rules.Pick : -1f;
        }
        /// <summary>The joiner's, filled by Feed.</summary>
        public Match() { }

        public static int Count(int picks) { int n = 0; for (; picks != 0; picks &= picks - 1) n++; return n; }
        public static Kind[] Party(int picks)
        {
            var all = new List<Kind>();
            for (int i = 0; i < Rules.Heroes; i++) if ((picks & 1 << i) != 0) all.Add((Kind)i);
            return all.ToArray();
        }

        /// <summary>Three of them, those already picked included.</summary>
        public void Fill(int side)
        {
            while (Count(Picks[side]) < Rules.Party) Picks[side] |= 1 << luck.Next(Rules.Heroes);
            Ready[side] = true;
        }

        /// <summary>settled: everybody has seen what has happened so far, so whoever's turn it is can think. human: and a person does.</summary>
        public void Step(float dt, bool settled, bool human)
        {
            if (Phase == Phase.Pick)
            {
                if (timed && (Clock -= dt) <= 0f) for (int s = 0; s < 2; s++) Fill(s);
                if (!Ready[0] || !Ready[1]) return;
                Game = new Game(seed, Party(Picks[0]), Party(Picks[1]));
                Phase = Phase.Play;
                return;
            }
            if (Phase == Phase.Over) { if (settled) Clock -= dt; return; }
            if (Game.Over) { Phase = Phase.Over; Clock = Rules.Sheet; return; }
            if (!timed) return;
            if (turn != Game.Turns) { turn = Game.Turns; Clock = Rules.Turn; }
            if (settled && human && (Clock -= dt) <= 0f) Game.End();
        }

        public bool Do(int side, Order o)
        {
            if (o.What == Verb.Pick)
            {
                if (Phase != Phase.Pick || Ready[side]) return false;
                int picks = o.To & All;
                if (Count(picks) > Rules.Party) return false;
                Picks[side] = picks;
                Ready[side] = o.Act != Act.None && Count(picks) == Rules.Party;
                return true;
            }
            var g = Game;
            if (Phase != Phase.Play || g.Now == null || g.Now.Side != side || o.Turn != g.Turns) return false;
            var u = g.Now;
            bool There(Way p, Func<bool> then)
            {
                if (p == null || p.Far) return false;
                if (p.Cost > 0.1) { g.Go(p.Spots); if (g.Now != u || !u.Up || g.Turns != o.Turn) return true; }
                return then();
            }
            switch (o.What)
            {
                case Verb.End: g.End(); return true;
                case Verb.Go:
                {
                    var p = g.Walk(g.Field(u), o.At.X, o.At.Y);
                    if (p != null && p.Far) p = g.Clip(u, p);
                    return p != null && g.Go(p.Spots);
                }
                case Verb.Open: return g.Any(o.To) is Chest c && u.Act && !c.Open && !c.Gone && There(g.Stand(g.Field(u), 1.8, false, c), () => g.Open(c));
                case Verb.Help: return g.Any(o.To) is Unit f && u.Act && f != u && f.Side == side && f.Hp == 0 && !f.Out && There(g.Stand(g.Field(u), 1.8, false, f), () => g.Help(f));
                case Verb.Use:
                {
                    var d = Deed.Of(o.Act);
                    if (d == null || Array.IndexOf(u.Kit, o.Act) < 0 && Array.IndexOf(Deed.Extra, o.Act) < 0 || !g.Can(u, o.Act)) return false;
                    if (d.At == Aim.Self) return g.Use(o.Act, null);
                    if (d.At == Aim.Point) return g.Use(o.Act, null, o.At);
                    var t = g.Any(o.To);
                    if (t == null || !g.Targets(u, o.Act).Contains(t)) return false;
                    return d.At == Aim.Foe || d.At == Aim.Rival ? There(g.Stand(g.Field(u), d, t), () => g.Use(o.Act, t)) : g.Use(o.Act, t);
                }
            }
            return false;
        }
    }
}
