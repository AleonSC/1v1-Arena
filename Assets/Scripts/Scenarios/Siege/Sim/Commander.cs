using System.Collections.Generic;
using UnityEngine;

namespace Siege.Sim
{
    /// <summary>
    /// The computer-driven player. Gives the same orders as a person, one at a time: it works down the plan of a castle,
    /// repairs what gets hit, corrects its aim from shot to shot, and sends troops with what is left.
    /// </summary>
    public sealed class Commander
    {
        /// <summary>One line of a plan: a wall from one point to another, or a machine on a floor.</summary>
        struct Wish
        {
            public bool Wall;
            public int C0, R0, C1, R1;
            public Stuff Stuff;
            public Kind Kind;
        }

        static Wish S(int c0, int r0, int c1, int r1) => new Wish { Wall = true, C0 = c0, R0 = r0, C1 = c1, R1 = r1, Stuff = Stuff.Stone };
        static Wish T(int c0, int r0, int c1, int r1) => new Wish { Wall = true, C0 = c0, R0 = r0, C1 = c1, R1 = r1 };
        static Wish M(Kind k, int c, int r) => new Wish { Kind = k, C0 = c, R0 = r };

        /// <summary>Castles to work towards. What comes first is wanted most, and gets rebuilt first.</summary>
        static readonly Wish[][] plans =
        {
            new[] // guns behind a thick front
            {
                S(2, 0, 2, 2), S(3, 0, 3, 2), S(4, 0, 4, 2), S(5, 0, 5, 2), S(2, 1, 5, 1), S(2, 2, 5, 2), M(Kind.Mint, 2, 0),
                S(6, 0, 6, 2), S(5, 1, 6, 1), S(5, 2, 6, 2), M(Kind.Archers, 5, 2), M(Kind.Cannon, 2, 2), M(Kind.Mint, 3, 0),
                S(7, 0, 7, 1), T(6, 1, 7, 1), T(6, 2, 7, 1), S(3, 2, 3, 3), S(4, 2, 4, 3), S(2, 3, 5, 3), M(Kind.Masons, 4, 0),
                M(Kind.Cannon, 3, 3), M(Kind.Archers, 5, 1), M(Kind.Catapult, 2, 3), M(Kind.Oil, 6, 1),
                S(5, 2, 5, 4), S(2, 3, 2, 4), S(3, 3, 3, 4), S(4, 3, 4, 4), S(2, 4, 5, 4), M(Kind.Cannon, 4, 4), M(Kind.Catapult, 3, 4),
            },
            new[] // high arcs from the back
            {
                S(2, 0, 2, 2), S(3, 0, 3, 2), S(4, 0, 4, 2), S(5, 0, 5, 2), S(2, 1, 5, 1), S(2, 2, 5, 2),
                T(1, 0, 1, 2), T(1, 1, 2, 1), T(1, 2, 2, 2), M(Kind.Catapult, 1, 2), M(Kind.Mint, 1, 0), M(Kind.FirePot, 2, 2),
                S(6, 0, 6, 2), S(5, 1, 6, 1), S(5, 2, 6, 2), M(Kind.Oil, 5, 1), M(Kind.Mint, 2, 0), M(Kind.Archers, 5, 2), M(Kind.Mint, 3, 0),
                S(3, 2, 3, 3), S(4, 2, 4, 3), S(2, 3, 5, 3), M(Kind.Catapult, 2, 3), M(Kind.FirePot, 3, 3), M(Kind.Masons, 4, 0),
                S(0, 0, 0, 1), T(0, 1, 1, 1), M(Kind.Catapult, 0, 1), M(Kind.Archers, 4, 3), M(Kind.Mint, 0, 0), M(Kind.Cannon, 4, 1),
            },
            new[] // bolts from a wide front
            {
                S(2, 0, 2, 2), S(3, 0, 3, 2), S(4, 0, 4, 2), S(5, 0, 5, 2), S(2, 1, 5, 1), S(2, 2, 5, 2),
                M(Kind.Ballista, 2, 2), M(Kind.Mint, 2, 0), S(6, 0, 6, 2), S(5, 1, 6, 1), S(5, 2, 6, 2), M(Kind.Ballista, 5, 2),
                M(Kind.Archers, 5, 1), M(Kind.Mint, 3, 0), S(3, 2, 3, 3), S(4, 2, 4, 3), S(2, 3, 5, 3), M(Kind.Cannon, 3, 3), M(Kind.Ballista, 4, 3),
                M(Kind.Masons, 4, 0), T(7, 0, 7, 1), T(6, 1, 7, 1), T(6, 2, 7, 1), M(Kind.Catapult, 2, 3), M(Kind.Oil, 6, 1), M(Kind.Ballista, 4, 1),
                S(2, 3, 2, 4), S(3, 3, 3, 4), S(4, 3, 4, 4), S(5, 2, 5, 4), S(2, 4, 5, 4), M(Kind.Cannon, 3, 4), M(Kind.Archers, 4, 4),
            },
        };

        readonly Battle battle;
        readonly int side;
        readonly float skill;
        readonly System.Random dice;
        readonly Wish[] plan;
        readonly Dictionary<int, float> error = new Dictionary<int, float>();
        readonly List<Piece> pieces = new List<Piece>();
        float busy, fireBusy, marchBusy;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Commander(Battle battle, int side, float skill, int seed)
        {
            this.battle = battle; this.side = side; this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            plan = plans[dice.Next(plans.Length)];
            marchBusy = Rules.Truce + Range(2f, 12f);
        }

        float Range(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float BySkill(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public void Think(float dt)
        {
            busy -= dt; fireBusy -= dt; marchBusy -= dt;
            if (busy <= 0f) { busy = Range(0.7f, 1.3f) * BySkill(1.4f, 0.35f); Build(); }
            if (fireBusy <= 0f && battle.AtWar) { fireBusy = Range(0.6f, 1.4f) * BySkill(1.8f, 0.5f); Fire(); }
            if (marchBusy <= 0f && battle.AtWar) March();
        }

        // ---------------------------------------------------------------- building

        void Build()
        {
            var me = battle.Castles[side];
            var plot = me.Survey();

            // First whatever is about to go.
            Beam worst = null;
            float most = BySkill(0.55f, 0.3f);
            foreach (var b in me.Truss.Beams)
            {
                if (!b.Held || b.Built < 1f || b.Mending > 0f) continue;
                float need = 1f - b.Health / b.Full + (b.Fire > 0f ? 0.5f : 0f) + (b.Strain > 1f ? 0.5f : 0f);
                if (need > most) { most = need; worst = b; }
            }
            if (worst != null && battle.Do(side, Order.Mend(worst.Middle)) == Trouble.None) return;
            foreach (var m in me.Machines)
                if (m.Built >= 1f && m.Mending <= 0f && m.Health < m.Full * BySkill(0.4f, 0.6f) && battle.Do(side, Order.Mend(m.Middle)) == Trouble.None) return;

            foreach (var w in plan)
            {
                if (w.Wall)
                {
                    var t = plot.Plan(w.C0, w.R0, w.C1, w.R1, w.Stuff, pieces, out int price);
                    if (t == Trouble.NoGold)
                    {
                        // As far as the money goes.
                        if (price - me.Gold > Rules.Income * 4f && pieces.Count > 1 && me.Gold > price / pieces.Count)
                            foreach (var p in pieces) if (battle.Do(side, Order.Build(p.C0, p.R0, p.C1, p.R1, w.Stuff)) == Trouble.None) return;
                        return;
                    }
                    if (t == Trouble.None && battle.Do(side, Order.Build(w.C0, w.R0, w.C1, w.R1, w.Stuff)) == Trouble.None) return;
                }
                else
                {
                    var t = plot.Check(w.Kind, w.C0, w.R0);
                    if (t == Trouble.NoGold) return; // save up
                    if (t == Trouble.None && battle.Do(side, Order.Place(w.Kind, w.C0, w.R0)) == Trouble.None) return;
                }
            }
        }

        // ---------------------------------------------------------------- firing

        void Fire()
        {
            foreach (var m in battle.Castles[side].Machines)
            {
                if (!Rules.Of(m.Kind).Aimed || !m.Ready) continue;
                float off = error.TryGetValue(m.Id, out float e) ? e : Range(-1f, 1f) * BySkill(7f, 3f);
                float angle = Aim(m, Target(m)) + off + Range(-1f, 1f) * BySkill(1.6f, 0.35f);
                error[m.Id] = off * BySkill(0.8f, 0.5f);
                battle.Do(side, Order.Shoot(m.Id, angle));
                return;
            }
        }

        Vector2 Target(Machine by)
        {
            var enemy = battle.Castles[1 - side];
            var king = enemy.King.Middle;
            float roll = Range(0f, 1f);
            if (roll < 0.55f) return king;
            if (roll < 0.75f && enemy.Machines.Count > 1) return enemy.Machines[dice.Next(enemy.Machines.Count)].Middle;
            // What holds the king up.
            Beam best = null;
            float near = by.Kind == Kind.FirePot ? 30f : 9f;
            foreach (var b in enemy.Truss.Beams)
            {
                if (!b.Held || b.Level || by.Kind == Kind.FirePot && b.Stuff != Stuff.Timber) continue;
                float d = (b.Middle - king).magnitude + Range(0f, 5f);
                if (d < near) { near = d; best = b; }
            }
            return best != null ? best.Middle : king;
        }

        /// <summary>The angle whose path comes closest to a point. A good one also picks the way with the fewest walls.</summary>
        float Aim(Machine m, Vector2 to)
        {
            var spec = Rules.Of(m.Kind);
            float best = (spec.Low + spec.High) / 2f, near = float.MaxValue;
            void Look(float from, float until, float by)
            {
                for (float a = from; a <= until; a += by)
                {
                    float miss = Miss(m, spec, a, to);
                    if (miss < near) { near = miss; best = a; }
                }
            }
            Look(spec.Low, spec.High, 3f);
            Look(Mathf.Max(spec.Low, best - 3f), Mathf.Min(spec.High, best + 3f), 0.4f);
            return best;
        }

        float Miss(Machine m, Spec spec, float angle, Vector2 to)
        {
            var walls = battle.Castles[1 - side].Truss.Beams;
            float damage = Rules.Of(spec.Shot).Damage, crossed = 0f, before = 0f;
            Vector2 at = Battle.Muzzle(m.Kind, side, m.At, angle), speed = Battle.Launch(side, angle, spec.Speed), pull = Battle.Pull(spec.Shot, battle.Wind);
            const float step = 0.05f;
            float near = float.MaxValue;
            for (int i = 0; i < 160 && at.y > -8f; i++)
            {
                var next = at + speed * step + pull * (step * step / 2f);
                float miss = Battle.Distance(to, at, next);
                if (miss < near) { near = miss; before = crossed; }
                if (skill > 0.3f && next.x * Field.Way(side) > Field.Front - 1f)
                    foreach (var b in walls) if (Battle.Crosses(at, next, b.A.At, b.B.At, 0f, out _)) crossed += b.Health / damage;
                speed += pull * step;
                at = next;
            }
            return near + before * 0.8f * skill;
        }

        // ---------------------------------------------------------------- troops

        void March()
        {
            marchBusy = Range(5f, 9f) * BySkill(1.7f, 1f);
            float roll = Range(0f, 1f);
            var kind = roll < 0.5f ? Troop.Swords : roll < 0.8f ? Troop.Sapper : Troop.Ram;
            if (battle.Castles[side].Gold < Rules.Of(kind).Price + BySkill(0f, 40f)) { marchBusy = 1.5f; return; }
            battle.Do(side, Order.Recruit(kind));
        }
    }
}
