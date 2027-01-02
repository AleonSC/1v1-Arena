using System.Collections.Generic;
using UnityEngine;

namespace Picnic.Sim
{
    public enum Lies { Home, Ground, Carried }

    public sealed class Food
    {
        public int Id;
        public Snack What;
        public int Spot;
        public Lies At;
        /// <summary>On the ground: where.</summary>
        public Vector2 Where;
        /// <summary>Carried: by which bug.</summary>
        public int By;
    }

    public sealed class Tower
    {
        public int Id, C, R, Level, Paid;
        public Tool What;
        public float Wait = 0.4f;
        /// <summary>A magnifying glass: 0 to 1. The others: nothing.</summary>
        public float Heat;
        /// <summary>It lies on its side for so many seconds more.</summary>
        public float Down;
        /// <summary>The bug it's turned to, or 0.</summary>
        public int Aim;
        public Vector2 At => new Vector2(C + 0.5f, R + 0.5f);
    }

    public sealed class Bug
    {
        public int Id;
        public Pest What;
        /// <summary>Who sent it, or -1 if it came by itself.</summary>
        public int From;
        public float Health, Most;
        public Vector2 At, Way = Vector2.right;
        /// <summary>A hopper: how high it is, and what its next jump is at.</summary>
        public float Up, Hop;
        public bool GoesHome;
        public readonly List<Food> Has = new List<Food>();
        internal Vector2 Off;
        internal float Slow, SlowTo = 1f, Knock = 2.5f, Slid;
        internal int Wants = -1;
        public bool Flies => Rules.Of(What).Flies;
        /// <summary>Out of reach of what stands on the ground.</summary>
        public bool High => Flies || Up > 0.15f;
    }

    public struct Slime { public Vector2 At; public float Till; }

    public enum Ev : byte { Build, Gone, Stronger, Shot, Squash, Grab, Taken, Back, Slap, Pay, Send, Wave, Late, Knock, Over }

    /// <summary>Something that has just happened, for whoever shows it.</summary>
    public struct Event
    {
        public Ev Kind;
        public byte Side;
        /// <summary>Which Tool or Pest.</summary>
        public byte What;
        /// <summary>A tower, a bug or something to eat.</summary>
        public int Id;
        /// <summary>Sugar; or for a shot, 1 if it went up. Taken: who has it now. Over: who has won, or -1.</summary>
        public int N;
        public Vector2 At;
    }

    public enum Verb : byte { None, Build, Stronger, Remove, Send, Slap, PutBack }

    /// <summary>One thing a player wants done. The game looks at it, whoever it comes from.</summary>
    public struct Order
    {
        public Verb What;
        /// <summary>Which Tool or Pest, or which tower or food.</summary>
        public int Id;
        public Vector2 At;
        public static Order Build(Tool t, int c, int r) => new Order { What = Verb.Build, Id = (int)t, At = new Vector2(c, r) };
        public static Order Stronger(int tower) => new Order { What = Verb.Stronger, Id = tower };
        public static Order Remove(int tower) => new Order { What = Verb.Remove, Id = tower };
        public static Order Send(Pest p) => new Order { What = Verb.Send, Id = (int)p };
        public static Order Slap(Vector2 at) => new Order { What = Verb.Slap, At = at };
        public static Order PutBack(int food) => new Order { What = Verb.PutBack, Id = food };
    }

    public enum Answer { Done, Taken, NoSugar, NoWay, Bug, Later, No }

    public sealed class Side
    {
        public readonly int Number;
        public int Sugar = Rules.StartSugar, Income = Rules.StartIncome;
        public int Squashed, Stolen;
        public readonly bool[] Full = new bool[Rules.Cols * Rules.Rows];
        public readonly List<Tower> Towers = new List<Tower>();
        public readonly List<Bug> Bugs = new List<Bug>();
        public readonly List<Food> Food = new List<Food>();
        public readonly List<Slime> Slime = new List<Slime>();
        /// <summary>Until the hand can slap again.</summary>
        public float Tired;
        /// <summary>From every square: how far it is to the blanket, and back to the gate.</summary>
        public readonly float[] ToFood = new float[Rules.Cols * Rules.Rows], ToHome = new float[Rules.Cols * Rules.Rows];

        public Side(int number)
        {
            Number = number;
            for (int i = 0; i < Rules.Lunch; i++) Food.Add(new Food { Id = number * 100 + i, What = (Snack)i, Spot = i * 2 });
            Plan();
        }

        public int Left => Food.Count;
        public void Plan() { Field.Fill(Full, false, ToFood); Field.Fill(Full, true, ToHome); }
        public Tower Tower(int id) { foreach (var t in Towers) if (t.Id == id) return t; return null; }
        public Tower On(int c, int r) { foreach (var t in Towers) if (t.C == c && t.R == r) return t; return null; }
        public Bug Bug(int id) { foreach (var b in Bugs) if (b.Id == id) return b; return null; }
        public Food Thing(int id) { foreach (var f in Food) if (f.Id == id) return f; return null; }
        internal bool AnyHome() { foreach (var f in Food) if (f.At == Lies.Home) return true; return false; }
    }

    /// <summary>Ways round whatever stands on a lawn.</summary>
    public static class Field
    {
        public static readonly int[] X = { 1, -1, 0, 0, 1, 1, -1, -1 }, Y = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly int[] open = new int[4096];

        /// <summary>Whether one can go from a square to the next in this direction. Nobody squeezes through between two corners.</summary>
        public static bool Can(bool[] full, int c, int r, int way, out int cell)
        {
            int a = c + X[way], b = r + Y[way];
            cell = Rules.Cell(a, b);
            if (!Rules.Inside(a, b) || full[cell]) return false;
            return way < 4 || !full[Rules.Cell(a, r)] && !full[Rules.Cell(c, b)];
        }

        /// <param name="home">To the gate. Otherwise to the nearest square next to the blanket.</param>
        public static void Fill(bool[] full, bool home, float[] d)
        {
            int n = 0;
            for (int i = 0; i < d.Length; i++) d[i] = float.PositiveInfinity;
            void Start(int i) { if (full[i]) return; d[i] = 0f; open[n++] = i; }
            if (home) Start(Rules.Cell(0, Rules.Gate)); else for (int r = 0; r < Rules.Rows; r++) Start(Rules.Cell(Rules.Cols - 1, r));
            for (int k = 0; k < n; k++)
            {
                int i = open[k], c = i / Rules.Rows, r = i % Rules.Rows;
                for (int w = 0; w < 8; w++)
                {
                    if (!Can(full, c, r, w, out int to)) continue;
                    float far = d[i] + (w < 4 ? 1f : 1.414f);
                    if (far < d[to] - 1e-4f && n < open.Length) { d[to] = far; open[n++] = to; }
                }
            }
        }

        /// <summary>The next square on the way, or -1 if one is there already.</summary>
        public static int Next(bool[] full, float[] d, int c, int r)
        {
            float best = d[Rules.Cell(c, r)];
            int next = -1;
            for (int w = 0; w < 8; w++)
            {
                if (!Can(full, c, r, w, out int to)) continue;
                float far = d[to] + (w < 4 ? 0f : 0.414f);
                if (far < best - 1e-3f) { best = far; next = to; }
            }
            return next;
        }
    }

    /// <summary>A picnic for two: both lawns, thirty steps a second. Nothing in here draws anything.</summary>
    public sealed partial class Game
    {
        public float Time;
        /// <summary>Until both are paid again.</summary>
        public float Pay = Rules.PayEvery;
        public readonly Side[] Sides = { new Side(0), new Side(1) };
        public bool Over;
        /// <summary>Once it's over: 0, 1, or -1 if nobody has.</summary>
        public int Winner = -1;
        /// <summary>What has happened. Whoever reads it empties it.</summary>
        public readonly List<Event> Events = new List<Event>();

        struct Due { public float At; public int To, From; public Pest What; }
        readonly List<Due> due = new List<Due>();
        readonly List<Bug> near = new List<Bug>();
        readonly float[] scratch = new float[Rules.Cols * Rules.Rows];
        Luck luck;
        int ids = 1000;
        /// <summary>How many times they have come by themselves, and when they do again.</summary>
        public int Wave { get; private set; }
        internal float NextWave = 10f;
        bool smelt;

        public Game(int seed) { luck = new Luck(seed); }

        void Say(Ev kind, int side, int id = 0, Vector2 at = default, int what = 0, int n = 0) => Events.Add(new Event { Kind = kind, Side = (byte)side, Id = id, At = at, What = (byte)what, N = n });

        // ---------------------------------------------------------------- what a player can do

        public Answer Do(int side, in Order o)
        {
            if (Over || side < 0 || side > 1) return Answer.No;
            var s = Sides[side];
            switch (o.What)
            {
                case Verb.Build: return o.Id < 0 || o.Id >= Rules.Guns ? Answer.No : Build(side, (Tool)o.Id, Mathf.RoundToInt(o.At.x), Mathf.RoundToInt(o.At.y));
                case Verb.Stronger: return Stronger(side, s.Tower(o.Id));
                case Verb.Remove: return Remove(side, s.Tower(o.Id));
                case Verb.Send: return o.Id < 0 || o.Id >= Rules.Breeds ? Answer.No : Send(side, (Pest)o.Id);
                case Verb.Slap: return Slap(side, o.At);
                case Verb.PutBack: return PutBack(side, s.Thing(o.Id));
                default: return Answer.No;
            }
        }

        static int Floor(float v) => Mathf.FloorToInt(v);

        public Answer CanBuild(int side, Tool what, int c, int r)
        {
            var s = Sides[side];
            if (!Rules.Inside(c, r) || s.Full[Rules.Cell(c, r)] || c == 0 && r == Rules.Gate) return Answer.Taken;
            if (s.Sugar < Rules.Of(what).Cost) return Answer.NoSugar;
            foreach (var b in s.Bugs) if (!b.High && Floor(b.At.x) == c && Floor(b.At.y) == r) return Answer.Bug;
            // There always has to be a way through, for those who are on the lawn already too.
            s.Full[Rules.Cell(c, r)] = true;
            Field.Fill(s.Full, false, scratch);
            s.Full[Rules.Cell(c, r)] = false;
            if (float.IsInfinity(scratch[Rules.Cell(0, Rules.Gate)])) return Answer.NoWay;
            foreach (var b in s.Bugs)
            {
                int x = Floor(b.At.x), y = Floor(b.At.y);
                if (!Rules.Of(b.What).Over && Rules.Inside(x, y) && float.IsInfinity(scratch[Rules.Cell(x, y)])) return Answer.NoWay;
            }
            return Answer.Done;
        }

        Answer Build(int side, Tool what, int c, int r)
        {
            var can = CanBuild(side, what, c, r);
            if (can != Answer.Done) return can;
            var s = Sides[side];
            int cost = Rules.Of(what).Cost;
            s.Sugar -= cost;
            var t = new Tower { Id = ids++, What = what, C = c, R = r, Paid = cost };
            s.Towers.Add(t);
            s.Full[Rules.Cell(c, r)] = true;
            s.Plan();
            Say(Ev.Build, side, t.Id, t.At, (int)what);
            return Answer.Done;
        }

        /// <summary>What it costs to make it stronger, or -1 if it can't be.</summary>
        public static int Price(Tower t) => t.What == Tool.Juice || t.Level >= Rules.MostLevel ? -1 : Rules.Price(t.What, t.Level + 1);
        public static int Worth(Tower t) => Mathf.FloorToInt(t.Paid * Rules.Back + 1e-3f);

        Answer Stronger(int side, Tower t)
        {
            if (t == null) return Answer.No;
            var s = Sides[side];
            int cost = Price(t);
            if (cost < 0) return Answer.No;
            if (s.Sugar < cost) return Answer.NoSugar;
            s.Sugar -= cost; t.Paid += cost; t.Level++;
            Say(Ev.Stronger, side, t.Id, t.At, (int)t.What);
            return Answer.Done;
        }

        Answer Remove(int side, Tower t)
        {
            if (t == null) return Answer.No;
            var s = Sides[side];
            s.Towers.Remove(t);
            s.Full[Rules.Cell(t.C, t.R)] = false;
            s.Sugar += Worth(t);
            s.Plan();
            Say(Ev.Gone, side, t.Id, t.At, (int)t.What, Worth(t));
            return Answer.Done;
        }

        public Answer CanSend(int side, Pest what) => Time < Rules.Of(what).From ? Answer.Later : Sides[side].Sugar < Rules.Of(what).Cost ? Answer.NoSugar : Answer.Done;

        Answer Send(int side, Pest what)
        {
            var can = CanSend(side, what);
            if (can != Answer.Done) return can;
            var b = Rules.Of(what);
            var s = Sides[side];
            s.Sugar -= b.Cost; s.Income += b.Pays;
            for (int i = 0; i < b.Many; i++) due.Add(new Due { At = Time + i * 0.42f, To = 1 - side, What = what, From = side });
            Say(Ev.Send, side, 0, default, (int)what);
            return Answer.Done;
        }

        Answer Slap(int side, Vector2 at)
        {
            var s = Sides[side];
            if (s.Tired > 0f) return Answer.Later;
            if (!(at.x > -1f && at.x < Rules.Cols + 3.2f && at.y > -0.5f && at.y < Rules.Rows + 0.5f)) return Answer.No;
            s.Tired = Rules.SlapWait;
            for (int i = s.Bugs.Count - 1; i >= 0; i--) if ((s.Bugs[i].At - at).magnitude < Rules.SlapReach) Hurt(s, s.Bugs[i], Rules.SlapHurts * Rules.Grown(Time), true);
            Say(Ev.Slap, side, 0, at);
            return Answer.Done;
        }

        Answer PutBack(int side, Food f)
        {
            if (f == null || f.At != Lies.Ground) return Answer.No;
            f.At = Lies.Home;
            Say(Ev.Back, side, f.Id, f.Where);
            return Answer.Done;
        }

        // ---------------------------------------------------------------- what happens by itself

        public Bug Hatch(int to, Pest what, int from)
        {
            float health = Rules.Of(what).Health * Rules.Grown(Time) * (from < 0 ? 0.85f : 1f);
            var b = new Bug
            {
                Id = ids++, What = what, From = from, Health = health, Most = health,
                At = new Vector2(-0.6f, Rules.Gate + 0.5f + (luck.Next() - 0.5f) * 0.5f),
                Off = new Vector2((luck.Next() - 0.5f) * 0.56f, (luck.Next() - 0.5f) * 0.56f),
                Hop = luck.Next() * 0.4f,
            };
            Sides[to].Bugs.Add(b);
            return b;
        }

        public static bool Shaded(int side, Tower t, float time)
        {
            Vector2 off = Rules.Ground(side, t.At) - Rules.Cloud(time);
            return new Vector2(off.x, off.y * 1.15f).magnitude < Rules.CloudWide;
        }

        void Hurt(Side s, Bug b, float much, bool through = false)
        {
            if (b.Health <= 0f) return;
            var breed = Rules.Of(b.What);
            if (breed.Armor > 0f && !through) much = Mathf.Max(much * 0.35f, much - breed.Armor * Rules.Grown(Time));
            b.Health -= much;
            if (b.Health > 0f) return;
            s.Bugs.Remove(b);
            s.Sugar += breed.Tip;
            s.Squashed++;
            for (int i = 0; i < b.Has.Count; i++)
            {
                b.Has[i].At = Lies.Ground;
                b.Has[i].Where = new Vector2(Mathf.Clamp(b.At.x + i * 0.3f, 0.3f, Rules.Cols + 2.4f), Mathf.Clamp(b.At.y + i % 2 * 0.35f, 0.3f, Rules.Rows - 0.3f));
            }
            Say(Ev.Squash, s.Number, b.Id, b.At, (int)b.What, breed.Tip);
        }

        public void Step()
        {
            if (Over) return;
            const float dt = Rules.Step;
            Time += dt;
            if ((Pay -= dt) <= 0f)
            {
                Pay += Rules.PayEvery;
                foreach (var s in Sides) { s.Sugar += s.Income; Say(Ev.Pay, s.Number, 0, default, 0, s.Income); }
            }
            if (Time >= NextWave) Come();
            for (int i = 0; i < due.Count; i++)
            {
                if (due[i].At > Time) continue;
                var d = due[i];
                due.RemoveAt(i--);
                Hatch(d.To, d.What, d.From);
            }
            foreach (var s in Sides)
            {
                s.Tired = Mathf.Max(0f, s.Tired - dt);
                for (int i = s.Slime.Count - 1; i >= 0; i--) if (s.Slime[i].Till <= Time) s.Slime.RemoveAt(i);
                for (int i = 0; i < s.Bugs.Count; i++) { var b = s.Bugs[i]; if (Move(s, b, dt)) { s.Bugs.Remove(b); i--; } }
                foreach (var t in s.Towers) Work(s, t, dt);
            }
            int one = Sides[0].Left, two = Sides[1].Left;
            if (one == 0 || two == 0) End(one > 0 ? 0 : two > 0 ? 1 : -1);
            else if (Time >= Rules.Seconds && (one != two || Time >= Rules.Seconds + Rules.Extra)) End(one == two ? -1 : one > two ? 0 : 1);
        }

        void End(int winner)
        {
            Over = true; Winner = winner;
            Say(Ev.Over, Mathf.Max(winner, 0), 0, default, 0, winner);
        }

        /// <summary>The same ones for both: more each time, and towards the end a great many.</summary>
        void Come()
        {
            int w = Wave++;
            bool late = Time > Rules.Late;
            NextWave += late ? 10f : 14f;
            if (late && !smelt) { smelt = true; Say(Ev.Late, 0); }
            for (int to = 0; to < 2; to++)
            {
                if (late && w % 2 == 1) due.Add(new Due { At = Time, To = to, What = w % 4 == 1 ? Pest.Raccoon : Pest.Snail, From = 1 - to });
                for (int i = 0; i < 5 + w; i++) due.Add(new Due { At = Time + i * 0.5f, To = to, What = Pest.Ant, From = -1 });
                if (w >= 3) for (int i = 0; i < w / 2; i++) due.Add(new Due { At = Time + 1f + i, To = to, What = w % 2 == 1 ? Pest.Beetle : Pest.Wasp, From = -1 });
            }
            Say(Ev.Wave, 0, 0, default, 0, w + 1);
        }

        void Grab(Side s, Bug b, Food f, bool home)
        {
            f.At = Lies.Carried; f.By = b.Id;
            b.Has.Add(f);
            Say(Ev.Grab, s.Number, f.Id, b.At, (int)b.What, home ? 1 : 0);
        }

        /// <summary>The lunch it's after: not always the nearest, or they'd all go for the same.</summary>
        static Food Choose(Side s, Bug b)
        {
            Food best = null;
            float least = float.PositiveInfinity;
            foreach (var f in s.Food)
            {
                if (f.At != Lies.Home) continue;
                float far = (Rules.Spot(f.Spot) - b.At).magnitude + (f.Id * 7 + b.Id) % 5 * 0.5f;
                if (far < least) { least = far; best = f; }
            }
            return best;
        }

        /// <summary>True once it's back in the anthill.</summary>
        bool Move(Side s, Bug b, float dt)
        {
            var breed = Rules.Of(b.What);
            b.Slow = Mathf.Max(0f, b.Slow - dt);
            float v = breed.Speed * (b.Slow > 0f ? b.SlowTo : 1f);
            if (b.What != Pest.Snail && !breed.Flies) foreach (var m in s.Slime) if ((m.At - b.At).sqrMagnitude < 0.55f * 0.55f) { v *= 1.6f; break; }
            if (b.Has.Count > 0) v *= 0.82f;
            // Nobody walks through the one in front.
            if (!breed.Over) foreach (var o in s.Bugs)
            {
                if (o == b || o.GoesHome != b.GoesHome || Rules.Of(o.What).Over) continue;
                var off = o.At - b.At;
                if (off.sqrMagnitude < 0.2f && Vector2.Dot(off, b.Way) > 0.12f) { v *= 0.45f; break; }
            }

            // Something to eat that lies about.
            if (b.Has.Count < breed.Takes) foreach (var f in s.Food) if (f.At == Lies.Ground && (f.Where - b.At).magnitude < 0.55f && b.Has.Count < breed.Takes) Grab(s, b, f, false);

            Vector2 goal = default, gate = new Vector2(-0.7f, Rules.Gate + 0.5f);
            if (!b.GoesHome)
            {
                Food f = b.Wants >= 0 ? s.Thing(b.Wants) : null;
                if (f == null || f.At != Lies.Home) { f = Choose(s, b); b.Wants = f != null ? f.Id : -1; }
                if (b.Has.Count >= breed.Takes) b.GoesHome = true;
                else if (f == null)
                {
                    if (b.Has.Count > 0 || b.At.x > Rules.Cols - 0.5f) b.GoesHome = true; else goal = new Vector2(Rules.Cols + 1f, Rules.Gate + 0.5f);
                }
                else
                {
                    goal = Rules.Spot(f.Spot);
                    if ((goal - b.At).magnitude < 0.3f)
                    {
                        Grab(s, b, f, true);
                        if (b.Has.Count >= breed.Takes || !s.AnyHome()) b.GoesHome = true;
                    }
                }
            }
            if (b.GoesHome) goal = gate;

            var to = goal;
            if (!breed.Over)
            {
                int c = Floor(b.At.x), r = Floor(b.At.y);
                var field = b.GoesHome ? s.ToHome : s.ToFood;
                if (b.GoesHome && b.At.x >= Rules.Cols)
                {
                    // Off the blanket, where the way back is shortest.
                    int best = 0;
                    float least = float.PositiveInfinity;
                    for (int q = 0; q < Rules.Rows; q++) { float d = field[Rules.Cell(Rules.Cols - 1, q)] + Mathf.Abs(q + 0.5f - b.At.y) * 1.02f; if (d < least) { least = d; best = q; } }
                    to = new Vector2(Rules.Cols - 0.5f, best + 0.5f + b.Off.y * 0.6f);
                }
                else if (c < 0) to = b.GoesHome ? goal : new Vector2(0.5f, Rules.Gate + 0.5f);
                else if (Rules.Inside(c, r) && !(!b.GoesHome && c == Rules.Cols - 1) && !(b.GoesHome && c == 0 && r == Rules.Gate))
                {
                    int next = Field.Next(s.Full, field, c, r);
                    if (next >= 0) to = new Vector2(next / Rules.Rows + 0.5f, next % Rules.Rows + 0.5f) + b.Off * 0.7f;
                }
            }

            Vector2 way = to - b.At;
            float left = Mathf.Max(way.magnitude, 1e-6f);
            way /= left;
            if (breed.Hops)
            {
                b.Hop -= dt;
                if (b.Hop <= -0.5f) { b.Hop = 0.45f + (b.Slow > 0f ? 0.5f : 0f); b.Up = 0f; }
                else if (b.Hop <= 0f) { b.Up = Mathf.Sin(Mathf.PI * -b.Hop / 0.5f) * 1.25f; b.At += way * Mathf.Min(left, v * 1.9f * dt); b.Way = way; }
            }
            else
            {
                b.At += way * Mathf.Min(left, v * dt);
                b.Way += (way - b.Way) * Mathf.Min(1f, dt * 9f);
            }
            if (b.What == Pest.Snail && (b.Slid -= dt) < 0f) { b.Slid = 0.8f; s.Slime.Add(new Slime { At = b.At, Till = Time + 9f }); }
            if (b.What == Pest.Raccoon && (b.Knock -= dt) < 0f)
                foreach (var t in s.Towers)
                {
                    if (t.Down > 0f || (t.At - b.At).magnitude >= 1.5f) continue;
                    t.Down = 5f; b.Knock = 3f;
                    Say(Ev.Knock, s.Number, t.Id, t.At, (int)t.What);
                    break;
                }
            if (!b.GoesHome || b.At.x >= -0.45f) return false;

            // What gets this far lands on the other blanket.
            var rival = Sides[1 - s.Number];
            foreach (var f in b.Has)
            {
                s.Food.Remove(f);
                int spot = 0;
                while (spot < Rules.Spots - 1 && rival.Food.Exists(o => o.Spot == spot)) spot++;
                f.Spot = spot; f.At = Lies.Home; f.By = 0;
                rival.Food.Add(f);
                rival.Stolen++;
                Say(Ev.Taken, s.Number, f.Id, default, (int)f.What, 1 - s.Number);
            }
            return true;
        }

        /// <summary>How much somebody matters to a tower: first whoever is nearly home with something, then whoever is nearest the food.</summary>
        static float Along(Side s, Bug b)
        {
            int c = Mathf.Clamp(Floor(b.At.x), 0, Rules.Cols - 1), r = Mathf.Clamp(Floor(b.At.y), 0, Rules.Rows - 1);
            float d = Rules.Of(b.What).Over ? b.GoesHome ? b.At.x : Rules.Cols - b.At.x : (b.GoesHome ? s.ToHome : s.ToFood)[Rules.Cell(c, r)];
            return (b.GoesHome && b.Has.Count > 0 ? 100f : 50f) - Mathf.Min(d, 40f);
        }

        void Work(Side s, Tower t, float dt)
        {
            var gun = Rules.Of(t.What);
            if (t.Down > 0f) { t.Down = Mathf.Max(0f, t.Down - dt); t.Aim = 0; t.Heat = 0f; return; }
            if (gun.Hurts <= 0f) return;
            t.Wait -= dt;
            float much = gun.Hurts * Rules.More(t.Level), range = Rules.Range(t.What, t.Level), best = float.NegativeInfinity;
            Bug at = null, still = null;
            near.Clear();
            foreach (var b in s.Bugs)
            {
                if (gun.Air <= 0f && b.High || (b.At - t.At).magnitude >= range) continue;
                near.Add(b);
                if (b.Id == t.Aim) still = b;
                float a = Along(s, b);
                if (a > best) { best = a; at = b; }
            }
            if (t.What == Tool.Glass)
            {
                if (near.Count == 0 || Shaded(s.Number, t, Time)) { t.Heat = Mathf.Max(0f, t.Heat - dt * 2f); t.Aim = 0; return; }
                if (still != null) at = still; else { t.Aim = at.Id; t.Heat = 0f; }
                t.Heat = Mathf.Min(1f, t.Heat + dt / Rules.GlassHeats);
                Hurt(s, at, (much + (Rules.GlassMost * Rules.More(t.Level) - much) * t.Heat * t.Heat) * dt, true);
                return;
            }
            if (near.Count == 0) { t.Aim = 0; return; }
            if (t.Wait > 0f) return;
            t.Wait = gun.Every;
            if (t.What == Tool.Salt)
            {
                Say(Ev.Shot, s.Number, t.Id, t.At, (int)t.What);
                foreach (var b in near)
                {
                    b.Slow = 0.7f; b.SlowTo = 1f - Rules.SaltSlow - t.Level * 0.08f;
                    Hurt(s, b, much * (b.What == Pest.Snail ? Rules.SaltSnail : 1f));
                }
                return;
            }
            t.Aim = at.Id;
            var mid = at.At;
            Say(Ev.Shot, s.Number, t.Id, mid, (int)t.What, at.High ? 1 : 0);
            if (gun.Splash <= 0f) { Hurt(s, at, much); return; }
            for (int i = s.Bugs.Count - 1; i >= 0; i--)
            {
                var b = s.Bugs[i];
                if ((b.At - mid).magnitude < gun.Splash && (gun.Air > 0f || !b.High)) Hurt(s, b, much * (b.High ? gun.Air : 1f));
            }
        }

        /// <summary>The way somebody on foot would take now, for the thread on the lawn.</summary>
        public void Path(int side, List<Vector2> into)
        {
            var s = Sides[side];
            into.Clear();
            into.Add(new Vector2(-0.5f, Rules.Gate + 0.5f));
            int c = 0, r = Rules.Gate;
            into.Add(new Vector2(0.5f, r + 0.5f));
            for (int n = 0; c < Rules.Cols - 1 && n < 200; n++)
            {
                int next = Field.Next(s.Full, s.ToFood, c, r);
                if (next < 0) break;
                c = next / Rules.Rows; r = next % Rules.Rows;
                into.Add(new Vector2(c + 0.5f, r + 0.5f));
            }
            into.Add(new Vector2(Rules.Cols + 0.35f, r + 0.5f));
        }
    }
}
