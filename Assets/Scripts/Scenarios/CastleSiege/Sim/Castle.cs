using System;
using System.Collections.Generic;
using UnityEngine;

namespace Siege.Sim
{
    /// <summary>Something that stands on a floor: a weapon with its crew, a workshop, or the king himself.</summary>
    public sealed class Machine
    {
        public int Id, Side;
        public Kind Kind;
        public int Column, Row;
        /// <summary>What it stands on. Null on the ground.</summary>
        public Beam Floor;
        public Vector2 At;
        /// <summary>How the floor leans, in radians.</summary>
        public float Tilt;
        public float Health, Full, Built;
        /// <summary>Seconds until it can fire again.</summary>
        public float Reload;
        /// <summary>Where it points, in degrees above level, towards the enemy.</summary>
        public float Aim = 30f;
        public float Mending;
        public bool Falling, Gone;
        internal float speed, from;

        public Vector2 Middle => At + new Vector2(0f, Kind == Kind.King ? 1.3f : 1f);
        public bool Ready => !Falling && Built >= 1f && Reload <= 0f;
        /// <summary>Where its shots leave from.</summary>
        public Vector2 Muzzle => Battle.Muzzle(Kind, Side, At, Aim);
    }

    /// <summary>One side: the walls, what stands on them, and the purse.</summary>
    public sealed class Castle
    {
        public readonly int Side;
        public readonly Truss Truss;
        public readonly List<Machine> Machines = new List<Machine>();
        public Machine King;
        public float Gold = Rules.StartGold;
        readonly Battle battle;
        readonly Plot plot = new Plot();
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Beam> broken = new List<Beam>();
        float creak, thud;

        public Castle(Battle battle, int side, int map)
        {
            this.battle = battle;
            Side = side;
            Truss = new Truss(map);
        }

        // ---------------------------------------------------------------- building

        /// <summary>What stands where right now, to check a plan against.</summary>
        public Plot Survey()
        {
            Truss.Survey();
            plot.Clear();
            plot.Gold = Gold;
            foreach (var b in Truss.Beams)
                if (b.Held) plot.Put(b.A.Column, b.A.Row, b.B.Column, b.B.Row, new Plot.Wall { Stuff = b.Stuff, Health = Mathf.Max(b.Health / b.Full, b.Built < 1f ? 0.7f : 0f), Id = b.Id });
            foreach (var m in Machines) if (!m.Falling) plot.Put(m.Kind, m.Column, m.Row);
            return plot;
        }

        public Trouble Build(int c0, int r0, int c1, int r1, Stuff stuff, bool free = false)
        {
            var trouble = Survey().Plan(c0, r0, c1, r1, stuff, pieces, out int price);
            if (trouble != Trouble.None && !(free && trouble == Trouble.NoGold)) return trouble;
            if (!free) Gold -= price;
            // From the end that has something to hold on to, so every new joint can be measured from an old one.
            if (Joint(pieces[0].C0, pieces[0].R0) == null && pieces[0].R0 != 0) pieces.Reverse();
            for (int round = pieces.Count; round > 0 && pieces.Count > 0; round--)
                for (int i = 0; i < pieces.Count; i++)
                {
                    var p = pieces[i];
                    Node a = Joint(p.C0, p.R0), b = Joint(p.C1, p.R1);
                    if (a == null && b == null) continue;
                    a = a ?? NewJoint(p.C0, p.R0, b);
                    b = b ?? NewJoint(p.C1, p.R1, a);
                    Raise(a, b, stuff, free);
                    pieces.RemoveAt(i--);
                }
            return Trouble.None;
        }

        Node Joint(int c, int r) => Truss.Find(c, r) ?? (r == 0 ? Truss.Add(c, 0, Field.Spot(Side, c, 0)) : null);
        Node NewJoint(int c, int r, Node from) => Truss.Add(c, r, from.At + Field.Spot(Side, c, r) - Field.Spot(Side, from.Column, from.Row));

        void Raise(Node a, Node b, Stuff stuff, bool done)
        {
            Beam old = null;
            foreach (var x in a.Beams) if (x.Other(a) == b) old = x;
            var wall = Truss.Join(a, b, stuff, battle.NewId());
            if (old != null)
            {
                foreach (var m in Machines) if (m.Floor == old) m.Floor = wall;
                Truss.Remove(old);
                Weigh();
            }
            if (done) { wall.Built = 1f; wall.Health = wall.Full; }
            else battle.Say(Happening.Hammer, wall.Middle, Side, (float)stuff);
        }

        public Trouble Place(Kind kind, int c, int r, bool free = false)
        {
            if (kind == Kind.King && !free) return Trouble.Nothing;
            var trouble = Survey().Check(kind, c, r);
            if (trouble != Trouble.None && !(free && trouble == Trouble.NoGold)) return trouble;
            var spec = Rules.Of(kind);
            if (!free) Gold -= spec.Price;
            var m = new Machine { Id = battle.NewId(), Side = Side, Kind = kind, Column = c, Row = r, Floor = Floor(c, r), Full = spec.Health, Health = spec.Health * 0.3f };
            m.At = new Vector2(Field.X(Side, c + 0.5f), 0f);
            if (free) { m.Built = 1f; m.Health = m.Full; }
            if (kind == Kind.King) King = m;
            Machines.Add(m);
            Weigh();
            Follow(m);
            battle.Say(Happening.Hammer, m.At, Side, 2f);
            return Trouble.None;
        }

        Beam Floor(int c, int r)
        {
            if (r == 0) return null;
            var a = Truss.Find(c, r);
            if (a != null) foreach (var b in a.Beams) if (b.Other(a).Column == c + 1 && b.Level) return b;
            return null;
        }

        /// <summary>Puts the weight of the machines on the joints under them.</summary>
        void Weigh()
        {
            foreach (var n in Truss.Nodes) n.Load = 0f;
            foreach (var m in Machines)
                if (m.Floor != null && !m.Falling)
                {
                    float half = Rules.Of(m.Kind).Mass / 2f;
                    m.Floor.A.Load += half; m.Floor.B.Load += half;
                }
            Truss.Changed();
        }

        /// <summary>The wall closest to a point, if it is close enough to mean it.</summary>
        public Beam WallNear(Vector2 at, float reach)
        {
            Beam best = null;
            foreach (var b in Truss.Beams)
            {
                float d = Battle.Distance(at, b.A.At, b.B.At);
                if (d < reach && b.Held) { reach = d; best = b; }
            }
            return best;
        }

        public Machine MachineNear(Vector2 at, float reach)
        {
            Machine best = null;
            foreach (var m in Machines)
            {
                float d = (m.Middle - at).magnitude;
                if (d < reach) { reach = d; best = m; }
            }
            return best;
        }

        /// <summary>How close to something you have to click to repair it or tear it down.</summary>
        public const float Reach = 1.25f;

        /// <summary>What a repair costs.</summary>
        public static int MendCost(float price, float missing) => Mathf.CeilToInt(price * Rules.MendPrice * missing);
        public static float Worth(Beam b) => Rules.Of(b.Stuff).Price * b.rest;

        /// <summary>Repairs whatever is there, and puts out the fire.</summary>
        public Trouble Mend(Vector2 at)
        {
            var m = MachineNear(at, Reach);
            if (m != null && m.Kind != Kind.King && m.Mending <= 0f && m.Built >= 1f && m.Health < m.Full * 0.995f)
            {
                int price = MendCost(Rules.Of(m.Kind).Price, 1f - m.Health / m.Full);
                if (price > Gold) return Trouble.NoGold;
                Gold -= price;
                m.Mending = Rules.MendTime * (1f - m.Health / m.Full);
                battle.Say(Happening.Hammer, m.Middle, Side, 2f);
                return Trouble.None;
            }
            Beam b = null;
            float reach = Reach;
            foreach (var w in Truss.Beams)
            {
                if (!w.Held || w.Mending > 0f || w.Built < 1f || w.Health >= w.Full * 0.995f && w.Fire <= 0f) continue;
                float d = Battle.Distance(at, w.A.At, w.B.At);
                if (d < reach) { reach = d; b = w; }
            }
            if (b == null) return Trouble.Nothing;
            int cost = MendCost(Worth(b), 1f - b.Health / b.Full);
            if (cost > Gold) return Trouble.NoGold;
            Gold -= cost;
            b.Mending = Mathf.Max(0.05f, Rules.MendTime * (1f - b.Health / b.Full));
            b.Fire = 0f;
            battle.Say(Happening.Hammer, b.Middle, Side, (float)b.Stuff);
            return Trouble.None;
        }

        /// <summary>Takes something down for part of the price.</summary>
        public Trouble Raze(Vector2 at)
        {
            var m = MachineNear(at, Reach);
            if (m != null && m.Kind != Kind.King && !m.Falling)
            {
                Gold += Rules.Of(m.Kind).Price * Rules.Refund * m.Health / m.Full;
                m.Gone = true;
                battle.Say(Happening.Razed, m.Middle, Side, 2f);
                return Trouble.None;
            }
            var b = WallNear(at, Reach);
            if (b == null) return Trouble.Nothing;
            Gold += Worth(b) * Rules.Refund * b.Health / b.Full;
            battle.Say(Happening.Razed, b.Middle, Side, (float)b.Stuff);
            Truss.Remove(b);
            return Trouble.None;
        }

        // ---------------------------------------------------------------- damage

        /// <summary>Returns how much of the damage was used up.</summary>
        public float Hurt(Beam b, float damage)
        {
            if (b.Gone || damage <= 0f) return 0f;
            float taken = Mathf.Min(damage, b.Health);
            b.Health -= damage;
            b.Mending = 0f;
            if (b.Health <= 0f) Break(b);
            return taken;
        }

        void Break(Beam b)
        {
            if (b.Gone) return;
            battle.Say(Happening.Broken, b.Middle, Side, (float)b.Stuff);
            Truss.Remove(b);
        }

        public float Hurt(Machine m, float damage)
        {
            if (m.Gone || damage <= 0f) return 0f;
            float taken = Mathf.Min(damage, m.Health);
            m.Health -= damage;
            m.Mending = 0f;
            if (m.Kind == Kind.King && damage >= 5f) battle.Say(Happening.KingHurt, m.Middle, Side, damage);
            if (m.Health <= 0f) { m.Health = 0f; Lose(m); }
            return taken;
        }

        void Lose(Machine m)
        {
            if (m.Gone) return;
            m.Gone = true;
            battle.Say(Happening.Lost, m.Middle, Side, (float)m.Kind);
            if (m.Kind == Kind.Cannon) battle.Blast(m.Middle, 1 - Side, 90f, 3f); // all that powder
        }

        public void Ignite(Beam b, float heat = 1f)
        {
            if (b.Stuff != Stuff.Timber || b.Gone || b.Fire > 0.3f) return;
            if (b.Fire <= 0f) battle.Say(Happening.Ignite, b.Middle, Side, 0f);
            b.Fire = heat;
        }

        // ---------------------------------------------------------------- time passing

        /// <summary>Gold a second.</summary>
        public float Earns
        {
            get
            {
                float rate = Rules.Income * (battle.Rushing ? 2f : 1f);
                foreach (var m in Machines) if (m.Kind == Kind.Mint && m.Built >= 1f && !m.Falling) rate += Rules.MintIncome;
                return rate;
            }
        }

        public void Tick(float dt)
        {
            Gold += Earns * dt;

            for (int i = 0; i < 4; i++) Truss.Step();
            Walls(dt);
            foreach (var m in Machines) Tick(m, dt);
            if (Machines.RemoveAll(m => m.Gone) > 0) Weigh();
        }

        void Walls(float dt)
        {
            float worst = 0f, calm = 1f - Mathf.Exp(-dt / 0.15f);
            Beam loudest = null;
            broken.Clear();
            thud -= dt;
            foreach (var n in Truss.Nodes)
            {
                if (n.thud <= 0f) continue;
                if (n.thud > 2f && !n.Held)
                {
                    foreach (var b in n.Beams) b.Health -= b.Full * n.thud * n.thud * 0.006f;
                    battle.Crush(n.At, n.thud);
                    if (thud < 0f) { battle.Say(Happening.Crash, n.At, Side, n.thud); thud = 0.08f; }
                }
                n.thud = 0f;
            }
            foreach (var b in Truss.Beams)
            {
                b.Strain += (b.now - b.Strain) * calm;
                if (b.Built < 1f)
                {
                    float share = dt / (Rules.Of(b.Stuff).BuildTime * b.rest / Field.Cell);
                    b.Built = Mathf.Min(1f, b.Built + share);
                    b.Health = Mathf.Min(b.Full, b.Health + b.Full * 0.7f * share);
                    Truss.Changed();
                }
                if (b.Mending > 0f)
                {
                    b.Health = Mathf.Min(b.Full, b.Health + b.Full * dt / Rules.MendTime);
                    b.Mending -= dt;
                }
                if (!b.Held)
                {
                    b.loose += dt;
                    if (b.loose > 0.6f) b.Health -= b.Full * 0.45f * dt;
                }
                else if (b.Strain > 1f)
                {
                    b.Health -= b.Full * (0.25f + (b.Strain - 1f) * 1.2f) * dt;
                    if (b.Strain > worst) { worst = b.Strain; loudest = b; }
                }
                if (b.Fire > 0f) Burn(b, dt);
                if (b.Health <= 0f) broken.Add(b);
            }
            foreach (var b in broken) Break(b);
            creak -= dt;
            if (loudest != null && creak < 0f) { battle.Say(Happening.Creak, loudest.Middle, Side, worst); creak = 0.45f; }
        }

        void Burn(Beam b, float dt)
        {
            b.Fire = Mathf.Max(0f, b.Fire - dt / Rules.FireTime);
            b.Health -= Rules.FireDamage * dt;
            b.Mending = 0f;
            b.spread += dt;
            if (b.spread < Rules.SpreadEvery) return;
            b.spread = 0f;
            foreach (var end in new[] { b.A, b.B })
                foreach (var next in end.Beams)
                    if (next != b && next.Fire <= 0f && next.Stuff == Stuff.Timber && battle.Chance(Rules.SpreadChance * (next.Middle.y > b.Middle.y ? 1f : 0.45f)))
                    {
                        Ignite(next, 0.8f);
                        return;
                    }
        }

        // ---------------------------------------------------------------- machines

        /// <summary>Rides along on its floor.</summary>
        static void Follow(Machine m)
        {
            if (m.Floor == null) { m.Tilt = 0f; return; }
            m.At = m.Floor.Middle;
            m.Tilt = m.Floor.Tilt;
        }

        void Tick(Machine m, float dt)
        {
            if (m.Falling) { Fall(m, dt); return; }
            if (m.Floor != null && (m.Floor.Gone || !m.Floor.Held || Mathf.Abs(m.Tilt) > 0.6f))
            {
                m.Falling = true; m.speed = 0f; m.from = m.At.y;
                Weigh();
                return;
            }
            Follow(m);
            if (m.Built < 1f)
            {
                float share = dt / Rules.Of(m.Kind).BuildTime;
                m.Built = Mathf.Min(1f, m.Built + share);
                m.Health = Mathf.Min(m.Full, m.Health + m.Full * 0.7f * share);
                return;
            }
            if (m.Mending > 0f) { m.Health = Mathf.Min(m.Full, m.Health + m.Full * dt / Rules.MendTime); m.Mending -= dt; }
            m.Reload = Mathf.Max(0f, m.Reload - dt * (battle.Rushing ? Rules.RushReload : 1f));
            if (m.Kind == Kind.Masons) Masons(m, dt);
            else if (battle.AtWar && m.Reload <= 0f)
            {
                if (m.Kind == Kind.Archers) battle.Volley(m);
                else if (m.Kind == Kind.Oil) battle.Pour(m);
            }
        }

        void Fall(Machine m, float dt)
        {
            m.speed += Rules.Gravity * dt;
            float next = m.At.y - m.speed * dt, ground = Field.Ground(Truss.Map, m.At.x);
            Beam floor = null;
            foreach (var b in Truss.Beams)
            {
                if (!b.Level || !b.Held || Mathf.Abs(b.Tilt) > 0.5f) continue;
                float left = Mathf.Min(b.A.At.x, b.B.At.x), right = Mathf.Max(b.A.At.x, b.B.At.x), y = b.Middle.y;
                if (m.At.x < left - 0.2f || m.At.x > right + 0.2f || y > m.At.y - 0.05f || y < next) continue;
                floor = b;
                next = y;
            }
            m.At.y = Mathf.Max(next, ground);
            if (floor == null && next > ground) return;

            float drop = m.from - m.At.y;
            battle.Say(Happening.Crash, m.At, Side, m.speed);
            m.Falling = false;
            m.Floor = floor;
            m.Row = floor != null ? floor.A.Row : 0;
            if (floor != null) { m.Column = Mathf.Min(floor.A.Column, floor.B.Column); Hurt(floor, drop * 12f); }
            Weigh();
            if (m.Kind != Kind.King) { if (drop > Rules.FallBreaks) Lose(m); return; }
            Hurt(m, drop * Rules.KingFall);
            foreach (var other in Machines) // his Majesty needs the room
                if (other != m && !other.Falling && Mathf.Abs(other.At.x - m.At.x) < 1.2f && Mathf.Abs(other.At.y - m.At.y) < 1f) Lose(other);
        }

        void Masons(Machine m, float dt)
        {
            m.Aim = 0f;
            Beam worst = null;
            float most = 0.02f;
            foreach (var b in Truss.Beams)
            {
                if (!b.Held || b.Built < 1f || b.Strain > 1f || (b.Middle - m.At).magnitude > Rules.MasonReach) continue;
                float need = 1f - b.Health / b.Full + b.Fire * 2f;
                if (need > most) { most = need; worst = b; }
            }
            if (worst == null) return;
            m.Aim = 1f; // at work
            worst.Fire = Mathf.Max(0f, worst.Fire - dt * 0.6f);
            worst.Health = Mathf.Min(worst.Full, worst.Health + Rules.MasonHeals * dt);
            if (m.Reload <= 0f) { battle.Say(Happening.Hammer, worst.Middle, Side, (float)worst.Stuff); m.Reload = 1.1f; }
        }

        /// <summary>What the whole castle is worth, for when time runs out with both kings standing.</summary>
        public float Value()
        {
            float sum = 0f;
            foreach (var b in Truss.Beams) if (b.Held) sum += Worth(b) * b.Health / b.Full;
            foreach (var m in Machines) sum += Rules.Of(m.Kind).Price * m.Health / m.Full;
            return sum;
        }
    }
}
