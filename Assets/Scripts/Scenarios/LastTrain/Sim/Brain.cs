using System;
using System.Collections.Generic;

namespace Train.Sim
{
    /// <summary>
    /// The computer's player. It weighs every plan of its own against every plan of the rival, looks for a mix that can't be
    /// outguessed, and leans away from it towards whatever beats the habits it has seen. It never looks at what has been picked:
    /// only at what everybody can see. The thinking is spread over a few dozen steps, so the game doesn't stutter.
    /// </summary>
    public sealed class Brain
    {
        const int Rounds = 160, RoundsAStep = 6;

        readonly TrainSim sim;
        readonly int me;
        readonly float skill; // 0 easy, 1 hard
        readonly Random dice;

        static readonly Move[][] all = Plans();
        readonly List<Move[]> mine = new List<Move[]>(), theirs = new List<Move[]>();
        readonly float[,] worth = new float[64, 64]; // to me
        readonly float[] regret = new float[64], theirRegret = new float[64], mix = new float[64], theirMix = new float[64], now = new float[64], theirNow = new float[64], pull = new float[64];
        readonly float[,] habits = new float[8, 5]; // what the rival did in which position, see Position
        readonly Move[] chosen = new Move[Rules.Beats];
        int turn = -1, round, given, learned = -1;
        float wait;

        public Brain(TrainSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = Math.Max(0f, Math.Min(1f, skill));
            dice = new Random(seed);
        }

        float Roll() => (float)dice.NextDouble();
        float By(float easy, float hard) => easy + (hard - easy) * skill;

        /// <summary>Every three moves there are, with at most one switch.</summary>
        static Move[][] Plans()
        {
            var plans = new List<Move[]>();
            for (int i = 0; i < 64; i++)
            {
                var p = new[] { (Move)(1 + i % 4), (Move)(1 + i / 4 % 4), (Move)(1 + i / 16) };
                if (Array.FindAll(p, m => m == Move.Switch).Length <= 1) plans.Add(p);
            }
            return plans.ToArray();
        }

        static bool Possible(Move[] plan, bool loaded)
        {
            foreach (var m in plan)
            {
                if (m == Move.Shoot && !loaded) return false;
                loaded = m == Move.Duck || loaded && m != Move.Shoot;
            }
            return true;
        }

        /// <summary>What it picks in this step, or None.</summary>
        public Move Think(float dt)
        {
            Learn();
            if (sim.Stage != Stage.Plan) return Move.None;
            if (turn != sim.Turn) Begin();
            if (round < Rounds) { for (int i = 0; i < RoundsAStep && round < Rounds; i++) Weigh(); if (round >= Rounds) Decide(); return Move.None; }
            wait -= dt;
            if (wait > 0f || given >= Rules.Beats) return Move.None;
            wait = 0.25f + 0.7f * Roll();
            return chosen[given++];
        }

        void Begin()
        {
            turn = sim.Turn; round = 0; given = 0;
            wait = 0.6f + 1.6f * Roll();
            mine.Clear(); theirs.Clear();
            foreach (var p in all) { if (Possible(p, sim.Board.Loaded(me))) mine.Add(p); if (Possible(p, sim.Board.Loaded(1 - me))) theirs.Add(p); }
            for (int i = 0; i < mine.Count; i++) for (int j = 0; j < theirs.Count; j++) worth[i, j] = Outlook(mine[i], theirs[j]);
            Array.Clear(regret, 0, 64); Array.Clear(theirRegret, 0, 64); Array.Clear(mix, 0, 64); Array.Clear(theirMix, 0, 64);
        }

        /// <summary>How a turn like this ends for me, from -1 to 1.</summary>
        float Outlook(Move[] own, Move[] other)
        {
            var b = sim.Board;
            for (int i = 0; i < Rules.Beats && !b.Over; i++) b.Play(me == 0 ? own[i] : other[i], me == 0 ? other[i] : own[i], i == sim.Tunnel);
            return Worth(b);
        }

        /// <summary>What a position is worth to me. The numbers are what solving the whole game came to.</summary>
        float Worth(Board b)
        {
            int own = b.Hearts(me), other = b.Hearts(1 - me);
            if (other <= 0) return 1f;
            if (own <= 0) return -1f;
            int ahead = own - other, less = Math.Min(own, other);
            float v = Math.Sign(ahead) * (Math.Abs(ahead) >= 2 ? 0.97f : less >= 2 ? 0.7f : 0.82f);
            float bullet = (b.Loaded(me) ? 1f : 0f) - (b.Loaded(1 - me) ? 1f : 0f);
            return v + bullet * (b.InReach ? 0.33f : 0.05f) * (1f - Math.Abs(v));
        }

        /// <summary>Regret matching: each side leans towards the plans it wishes it had played, and the average settles on a mix that nothing beats.</summary>
        void Weigh()
        {
            Lean(regret, now, mine.Count); Lean(theirRegret, theirNow, theirs.Count);
            float value = 0f;
            Array.Clear(pull, 0, 64);
            for (int i = 0; i < mine.Count; i++)
            {
                float u = 0f;
                for (int j = 0; j < theirs.Count; j++) { u += worth[i, j] * theirNow[j]; pull[j] += worth[i, j] * now[i]; }
                value += u * now[i];
                regret[i] += u;
            }
            round++;
            for (int i = 0; i < mine.Count; i++) { regret[i] = Math.Max(0f, regret[i] - value); mix[i] += now[i] * round; }
            for (int j = 0; j < theirs.Count; j++) { theirRegret[j] = Math.Max(0f, theirRegret[j] + value - pull[j]); theirMix[j] += theirNow[j] * round; }
        }

        static void Lean(float[] by, float[] into, int count)
        {
            float sum = 0f;
            for (int i = 0; i < count; i++) sum += by[i];
            for (int i = 0; i < count; i++) into[i] = sum > 0f ? by[i] / sum : 1f / count;
        }

        void Decide()
        {
            Lean(mix, now, mine.Count); Lean(theirMix, theirNow, theirs.Count);
            // An easy one often just does something. A good one often plays to what it has seen the rival do.
            int pick;
            if (Roll() < By(0.75f, 0f)) pick = dice.Next(mine.Count);
            else if (Roll() < By(0f, 0.55f) && learned > 5) pick = Counter();
            else pick = Draw(now, mine.Count);
            Array.Copy(mine[pick], chosen, Rules.Beats);
        }

        int Draw(float[] odds, int count)
        {
            float r = Roll();
            for (int i = 0; i < count; i++) if ((r -= odds[i]) <= 0f) return i;
            return count - 1;
        }

        // ---------------------------------------------------------------- habits

        /// <summary>What matters most to somebody picking a move: a bullet of their own, one of mine, and whether we can kick.</summary>
        int Position(Board b) => (b.Loaded(1 - me) ? 1 : 0) | (b.Loaded(me) ? 2 : 0) | (b.InReach ? 4 : 0);

        /// <summary>Takes down what the rival did, once it has been seen.</summary>
        void Learn()
        {
            if (sim.Stage == Stage.Plan || sim.Since < Rules.Lead || learned / 8 == sim.Turn + 1) return;
            for (int i = 0; i < sim.BeatCount; i++) if (!sim.Beats[i].Tunnel) habits[Position(sim.Beats[i].Before), (int)sim.Beats[i].Move(1 - me)] += 1f;
            learned = (sim.Turn + 1) * 8;
        }

        /// <summary>The best plan against somebody who goes on as they did: half habit, half what a good player would do.</summary>
        int Counter()
        {
            float sum = 0f;
            for (int j = 0; j < theirs.Count; j++)
            {
                float odds = 1f;
                bool loaded = sim.Board.Loaded(1 - me);
                for (int i = 0; i < Rules.Beats; i++)
                {
                    if (i == sim.Tunnel) continue;
                    var b = sim.Board;
                    int at = (loaded ? 1 : 0) | (b.Loaded(me) ? 2 : 0) | (b.InReach ? 4 : 0), m = (int)theirs[j][i];
                    float seen = 0f;
                    for (int k = 1; k < 5; k++) seen += habits[at, k];
                    odds *= (habits[at, m] + 0.7f) / (seen + 2.8f);
                    loaded = m == (int)Move.Duck || loaded && m != (int)Move.Shoot;
                }
                pull[j] = odds; sum += odds;
            }
            int best = 0;
            float most = float.MinValue;
            for (int i = 0; i < mine.Count; i++)
            {
                float u = 0f;
                for (int j = 0; j < theirs.Count; j++) u += worth[i, j] * (0.5f * pull[j] / sum + 0.5f * theirNow[j]);
                u += 0.02f * Roll();
                if (u > most) { most = u; best = i; }
            }
            return best;
        }
    }
}
