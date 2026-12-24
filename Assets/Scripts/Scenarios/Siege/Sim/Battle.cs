using System;
using System.Collections.Generic;
using UnityEngine;

namespace Siege.Sim
{
    /// <summary>What just happened, for sounds and effects. Sent over the network as a number: only add to the end.</summary>
    public enum Happening : byte
    {
        Horn, Hammer, Fired, Struck, Broken, Crash, Lost, Blast, Ignite, Pour, Clash, KingHurt, Down, March, Creak, Razed, Shatter
    }

    /// <summary>One happening. What Size means depends on what it is: a weapon, a material, a speed.</summary>
    public struct Moment
    {
        public Happening What;
        public int Side;
        public Vector2 At;
        public float Size;
    }

    public enum Command : byte { None, Build, Place, Shoot, Recruit, Mend, Raze }

    /// <summary>One thing a player wants done. The battle checks it, whoever it comes from.</summary>
    public struct Order
    {
        public Command What;
        public float A, B, C, D, E;

        public static Order Build(int c0, int r0, int c1, int r1, Stuff s) => new Order { What = Command.Build, A = c0, B = r0, C = c1, D = r1, E = (int)s };
        public static Order Place(Kind k, int c, int r) => new Order { What = Command.Place, A = (int)k, B = c, C = r };
        public static Order Shoot(int machine, float angle) => new Order { What = Command.Shoot, A = machine, B = angle };
        public static Order Recruit(Troop t) => new Order { What = Command.Recruit, A = (int)t };
        public static Order Mend(Vector2 at) => new Order { What = Command.Mend, A = at.x, B = at.y };
        public static Order Raze(Vector2 at) => new Order { What = Command.Raze, A = at.x, B = at.y };
    }

    /// <summary>Something in the air.</summary>
    public sealed class Missile
    {
        public int Id, Side;
        public Shot Kind;
        public Vector2 At, Speed;
        /// <summary>How much of its force is left after going through things, out of 1.</summary>
        public float Power = 1f;
        public bool Gone;
        internal float age;
        /// <summary>What it went through already.</summary>
        internal readonly List<object> through = new List<object>();
    }

    /// <summary>A patch of burning ground.</summary>
    public sealed class Blaze
    {
        public int Id;
        public float X, Left;
    }

    /// <summary>
    /// The whole siege, without any scene objects: two castles, what flies between them and who walks between them.
    /// Runs in steps of a sixtieth of a second.
    /// </summary>
    public sealed partial class Battle
    {
        public const float Step = 1f / 60f;

        public readonly int Map;
        public readonly Castle[] Castles = new Castle[2];
        public readonly List<Missile> Missiles = new List<Missile>();
        public readonly List<Soldier> Soldiers = new List<Soldier>();
        public readonly List<Blaze> Blazes = new List<Blaze>();
        /// <summary>Seconds until each side can send each kind of troop again.</summary>
        public readonly float[,] Wait = new float[2, 3];
        /// <summary>What happened, oldest first. Whoever shows it keeps count of how far it got.</summary>
        public readonly List<Moment> Moments = new List<Moment>();
        /// <summary>How many moments were dropped from the front of the list.</summary>
        public int Forgotten { get; private set; }

        public float Time { get; private set; }
        public float TimeLeft => Rules.Length - Time;
        public bool AtWar => Time >= Rules.Truce;
        /// <summary>The last stretch: see Rules.Rush.</summary>
        public bool Rushing => TimeLeft < Rules.Rush;
        /// <summary>Above 0 it blows to the right.</summary>
        public float Wind { get; private set; }
        /// <summary>-1 while it goes on, 0 or 1 for the winner, 2 for a draw.</summary>
        public int Winner { get; private set; } = -1;

        readonly System.Random dice;
        readonly float gust;
        int ids;

        struct Charge { public Vector2 At; public int By; public float Damage, Reach; }
        readonly Queue<Charge> charges = new Queue<Charge>();
        readonly List<Beam> near = new List<Beam>();

        public Battle(int map, int seed)
        {
            Map = map;
            dice = new System.Random(seed);
            gust = Range(0f, 100f);
            for (int side = 0; side < 2; side++)
            {
                Castles[side] = new Castle(this, side, map);
                Found(Castles[side]);
            }
        }

        /// <summary>The small keep both sides start with.</summary>
        static void Found(Castle c)
        {
            for (int column = 2; column <= 5; column++) c.Build(column, 0, column, column == 2 || column == 5 ? 3 : 2, Stuff.Stone, true);
            c.Build(2, 1, 5, 1, Stuff.Stone, true);
            c.Build(2, 2, 5, 2, Stuff.Stone, true);
            c.Place(Kind.King, 3, 1, true);
            c.Place(Kind.Archers, 4, 2, true);
            c.Place(Kind.Catapult, 3, 2, true);
        }

        public int NewId() => ids = ids % 1000000 + 1;
        public float Range(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        public bool Chance(float p) => dice.NextDouble() < p;

        public void Say(Happening what, Vector2 at, int side, float size)
        {
            Moments.Add(new Moment { What = what, At = at, Side = side, Size = size });
            if (Moments.Count > 256) { Moments.RemoveRange(0, 128); Forgotten += 128; }
        }

        // ---------------------------------------------------------------- orders

        public Trouble Do(int side, Order o)
        {
            if (Winner >= 0 || !Sound(o.A) || !Sound(o.B) || !Sound(o.C) || !Sound(o.D) || !Sound(o.E)) return Trouble.Nothing;
            var c = Castles[side];
            switch (o.What)
            {
                case Command.Build: return c.Build((int)o.A, (int)o.B, (int)o.C, (int)o.D, o.E > 0.5f ? Stuff.Stone : Stuff.Timber);
                case Command.Place: return o.A < 0f || o.A > (int)Kind.Masons ? Trouble.Nothing : c.Place((Kind)(int)o.A, (int)o.B, (int)o.C);
                case Command.Shoot:
                    foreach (var m in c.Machines) if (m.Id == (int)o.A) return Shoot(m, o.B);
                    return Trouble.Nothing;
                case Command.Recruit: return o.A < 0f || o.A > (int)Troop.Ram ? Trouble.Nothing : Recruit(side, (Troop)(int)o.A);
                case Command.Mend: return c.Mend(new Vector2(o.A, o.B));
                case Command.Raze: return c.Raze(new Vector2(o.A, o.B));
                default: return Trouble.Nothing;
            }
        }

        /// <summary>Orders come over the network as well. Not for NaN, or anything too big for a whole number.</summary>
        static bool Sound(float v) => v > -2e9f && v < 2e9f;

        // ---------------------------------------------------------------- time passing

        public void Tick()
        {
            if (Winner >= 0) { Aftermath(); return; }
            bool peace = !AtWar;
            Time += Step;
            if (peace && AtWar) Say(Happening.Horn, Vector2.zero, 0, 0f);
            Wind = 1.6f * Mathf.Clamp(Mathf.Sin(Time * 0.31f + gust) * 0.75f + Mathf.Sin(Time * 0.117f + gust * 1.7f) * 0.6f, -1f, 1f);
            for (int side = 0; side < 2; side++)
                for (int t = 0; t < 3; t++) Wait[side, t] = Mathf.Max(0f, Wait[side, t] - Step);

            Castles[0].Tick(Step); Castles[1].Tick(Step);
            Fly(Step);
            March(Step);
            Burn(Step);
            Explode();

            bool left = Castles[0].King.Health <= 0f, right = Castles[1].King.Health <= 0f;
            if (left || right) Winner = left && right ? 2 : left ? 1 : 0;
            else if (Time >= Rules.Length)
            {
                float a = Castles[0].King.Health, b = Castles[1].King.Health;
                if (Mathf.Abs(a - b) < 1f) { a = Castles[0].Value(); b = Castles[1].Value(); }
                Winner = Mathf.Abs(a - b) < 1f ? 2 : a > b ? 0 : 1;
            }
        }

        /// <summary>Once it is decided, the rubble still comes down.</summary>
        void Aftermath()
        {
            Castles[0].Tick(Step); Castles[1].Tick(Step);
            Fly(Step);
            Burn(Step);
            Explode();
        }

        void Burn(float dt)
        {
            foreach (var z in Blazes)
            {
                z.Left -= dt;
                float y = Field.Ground(Map, z.X);
                foreach (var s in Soldiers)
                    if (Mathf.Abs(s.At.x - z.X) < Rules.GroundFireReach) Hurt(s, Rules.GroundFireDamage * dt);
                foreach (var c in Castles)
                    foreach (var b in c.Truss.Beams)
                        if (b.Fire <= 0f && b.Stuff == Stuff.Timber && Distance(new Vector2(z.X, y + 0.8f), b.A.At, b.B.At) < 1.6f && Chance(dt * 0.6f)) c.Ignite(b);
            }
            Blazes.RemoveAll(z => z.Left <= 0f);
        }

        /// <summary>Sets something off at the end of this step.</summary>
        public void Blast(Vector2 at, int by, float damage, float reach) => charges.Enqueue(new Charge { At = at, By = by, Damage = damage, Reach = reach });

        void Explode()
        {
            while (charges.Count > 0)
            {
                var c = charges.Dequeue();
                Say(Happening.Blast, c.At, c.By, c.Reach);
                Splash(c.At, c.By, c.Damage, c.Reach, 1f, 14f);
                foreach (var s in Soldiers)
                {
                    float d = (s.At + Vector2.up - c.At).magnitude;
                    if (d < c.Reach + 0.5f) Hurt(s, c.Damage * 0.5f * (1f - 0.6f * d / (c.Reach + 0.5f)));
                }
            }
        }

        /// <summary>Hurts everything of the other side around a point: the closer, the worse.</summary>
        void Splash(Vector2 at, int by, float damage, float reach, float stone, float push)
        {
            var c = Castles[1 - by];
            near.Clear();
            near.AddRange(c.Truss.Beams);
            foreach (var b in near)
            {
                float d = Distance(at, b.A.At, b.B.At);
                if (d >= reach) continue;
                float share = 1f - 0.7f * d / reach;
                Push(b, b.Middle - at, push * share);
                c.Hurt(b, damage * share * (b.Stuff == Stuff.Stone ? stone : 1f));
            }
            for (int i = 0; i < c.Machines.Count; i++)
            {
                var m = c.Machines[i];
                float d = Mathf.Max(0f, (m.Middle - at).magnitude - 0.8f);
                if (d < reach) c.Hurt(m, damage * (1f - 0.7f * d / reach) * (m.Kind == Kind.King ? 0.7f : 1f));
            }
        }

        /// <summary>Gives a wall a shove. The rest of the castle feels it too.</summary>
        static void Push(Beam b, Vector2 way, float force)
        {
            way = way.normalized * force / 2f;
            foreach (var n in new[] { b.A, b.B }) if (!n.Fixed) n.Speed += Vector2.ClampMagnitude(way / Mathf.Max(1f, n.mass), 5f);
        }

        /// <summary>From a point to a line between two others.</summary>
        public static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(0.0001f, d.sqrMagnitude));
            return (a + d * t - p).magnitude;
        }
    }
}
