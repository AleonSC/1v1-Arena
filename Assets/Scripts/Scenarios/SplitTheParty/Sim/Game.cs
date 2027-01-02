using System;
using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>How likely something is, and why.</summary>
    public struct Odds
    {
        /// <summary>What the die has to come to, what is added to it, and 1 for the better of two dice, -1 for the worse.</summary>
        public int Needs, Plus, Edge, Percent;
        public List<string> Why;
    }

    /// <summary>
    /// A whole match: two parties of three and whoever lives in the dungeon, one after the other, through one room after the next. Whatever
    /// is done is done at once, and written down in Log. The picture (SplitView) plays that back at its own pace, and nobody can do anything
    /// before it has caught up. The joiner has one of these too, filled by Read, to see how far somebody gets and what the odds are.
    /// </summary>
    public sealed partial class Game
    {
        public readonly List<Event> Log = new List<Event>();
        public readonly int[] Bank = new int[2];
        public readonly List<Item>[] Out = { new List<Item>(), new List<Item>() };
        public readonly List<Unit> Heroes = new List<Unit>(), Units = new List<Unit>();
        public readonly List<Loot> Loot = new List<Loot>();
        public readonly List<Chest> Chests = new List<Chest>();
        public readonly List<Barrel> Barrels = new List<Barrel>();
        /// <summary>Who comes when, and whose turn it is.</summary>
        public readonly List<int> Order = new List<int>();
        public int At { get; private set; }
        /// <summary>Which room, from 0.</summary>
        public int N { get; private set; } = -1;
        public int Round { get; private set; }
        public bool Over { get; private set; }
        /// <summary>The dragon wakes on this or less.</summary>
        public int Doze { get; private set; }
        /// <summary>How many turns there have been.</summary>
        public int Turns { get; private set; }

        uint seed;
        int next = 1;
        bool left; // between two rooms, or over

        public Room Room => Room.All[Math.Max(0, N)];
        public Unit Now => left || At < 0 || At >= Order.Count ? null : Find(Order[At]);
        public int Winner => Bank[0] == Bank[1] ? -1 : Bank[0] > Bank[1] ? 0 : 1;
        public Unit Find(int id) { foreach (var u in Units) if (u.Id == id) return u; return null; }
        /// <summary>Somebody, a barrel, a chest or something lying around.</summary>
        public Thing Any(int id)
        {
            Thing t = Find(id);
            return t ?? Barrels.Find(b => b.Id == id) ?? Chests.Find(c => c.Id == id) ?? (Thing)Loot.Find(l => l.Id == id);
        }

        /// <summary>For Read.</summary>
        public Game() { }
        public Game(uint seed, Kind[] first, Kind[] second)
        {
            this.seed = seed;
            for (int s = 0; s < 2; s++)
                foreach (var k in s == 0 ? first : second) Heroes.Add(new Unit { Id = next++, Side = s, Kind = k, Hp = Breed.Of(k).Hp, R = 0.42 });
            Enter();
        }

        // ---------------------------------------------------------------- dice

        double Luck()
        {
            unchecked
            {
                seed += 0x6D2B79F5;
                uint t = (seed ^ seed >> 15) * (1 | seed);
                t ^= t + (t ^ t >> 7) * (61 | t);
                return (t ^ t >> 14) / 4294967296.0;
            }
        }
        int Die(int sides) => 1 + (int)Math.Floor(Luck() * sides);
        int Throw(Dice d, bool twice = false)
        {
            int t = d.Plus;
            for (int i = d.Many * (twice ? 2 : 1); i > 0; i--) t += Die(d.Sides);
            return t;
        }

        void Tell(Ev what, int id = 0, int to = 0, double a = 0, double b = 0, double c = 0, double d = 0, double e = 0, double f = 0, float[] more = null) =>
            Log.Add(new Event { What = what, Id = id, To = to, A = (float)a, B = (float)b, C = (float)c, D = (float)d, E = (float)e, F = (float)f, More = more });
        void TellOrder()
        {
            var all = new float[Order.Count];
            for (int i = 0; i < all.Length; i++) all[i] = Order[i];
            Tell(Ev.Order, more: all);
        }

        // ---------------------------------------------------------------- a room

        /// <summary>The ground of a room, both halves.</summary>
        void Open(int n)
        {
            N = n;
            ground = new string[H];
            for (int y = 0; y < H; y++)
            {
                var r = Room.Ground[y].ToCharArray();
                Array.Reverse(r);
                ground[y] = Room.Ground[y] + new string(r);
            }
            Lay();
        }

        void Enter()
        {
            Open(N + 1);
            var room = Room;
            Round = 1; Doze = Rules.Doze; At = 0; left = false;
            Loot.Clear(); Chests.Clear(); Barrels.Clear(); Units.Clear(); Order.Clear();
            int bad = (int)Math.Floor(Luck() * 3);
            var seat = new int[2];
            var maybe = new List<double>();
            for (int y = 0; y < H; y++) if (room.Things[y].Contains("M")) maybe.Add(y + 0.5);
            double mimic = maybe.Count > 0 ? maybe[bad % maybe.Count] : -1;
            void Put(char ch, double x, double y, int side)
            {
                var at = new Spot(x, y);
                if (ch >= '1' && ch <= '3')
                {
                    int s = seat[side]++;
                    foreach (var h in Heroes) if (h.Side == side && s-- == 0) { h.At = at; break; }
                    return;
                }
                int sort = "cvghR".IndexOf(ch);
                if (sort >= 0)
                {
                    var (first, many, value) = Names.Of((Sort)sort);
                    Loot.Add(new Loot { Id = next++, At = at, Is = new Item { Sort = (Sort)sort, Value = value, Name = first + (int)Math.Floor(Luck() * many) } });
                }
                else if (ch == 'C' || ch == 'X' || ch == 'M')
                    Chests.Add(new Chest { Id = next++, At = at, Value = ch == 'X' ? room.Big : room.Chest, Big = ch == 'X', Mimic = ch == 'M' && y == mimic, Name = Names.Treasure + (int)Math.Floor(Luck() * Names.Treasures) });
                else if (ch == 'b') Barrels.Add(new Barrel { Id = next++, At = at });
                else Spawn(ch == 'G' ? Kind.Goblin : ch == 'K' ? Kind.Skeleton : ch == 'A' ? Kind.Archer : ch == 'Q' ? Kind.Cube : Kind.Dragon, at);
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W / 2; x++)
                {
                    char ch = room.Things[y][x];
                    if (ch == '.') continue;
                    Put(ch, x + 0.5, y + 0.5, 0);
                    Put(ch, W - x - 0.5, y + 0.5, 1);
                }
            foreach (var (ch, y) in room.Mid) Put(ch, W / 2, y, 2);
            foreach (var h in Heroes)
            {
                h.Hp = N > 0 ? Math.Min(h.Max, Math.Max(0, h.Hp) + (int)Math.Ceiling(h.Max * Rules.Rest)) : h.Max;
                h.Carry = 0; h.Bag.Clear(); h.Out = h.Prone = false; h.Held = 0;
                Array.Clear(h.Uses, 0, h.Uses.Length);
                Fresh(h);
            }
            Units.InsertRange(0, Heroes);

            // The parties take turns with each other, and monsters come in where they rolled. Whoever is behind is a little luckier
            var roll = new List<(int id, int side, double v)>();
            foreach (var u in Units)
            {
                if (u.Asleep) continue;
                double v = Die(20) + u.Is.Nimble;
                v += Luck() * 0.5;
                int at = roll.Count;
                while (at > 0 && roll[at - 1].v < v) at--;
                roll.Insert(at, (u.Id, u.Side, v));
            }
            var by = new[] { new List<int>(), new List<int>() };
            var sum = new double[2];
            foreach (var r in roll) if (r.side < 2) { by[r.side].Add(r.id); sum[r.side] += r.v; }
            int begins = sum[0] + (Bank[1] - Bank[0]) * 0.05 >= sum[1] ? 0 : 1, hero = 0;
            foreach (var r in roll)
            {
                if (r.side == 2) { Order.Add(r.id); continue; }
                Order.Add(by[hero % 2 == 0 ? begins : 1 - begins][hero / 2]);
                hero++;
            }
            var all = new List<float>();
            Write(all);
            Tell(Ev.Room, a: N, more: all.ToArray());
            TellOrder();
            Start();
        }

        Unit Spawn(Kind k, Spot at)
        {
            var u = new Unit { Id = next++, Side = 2, Kind = k, Hp = Breed.Of(k).Hp, R = Breed.Of(k).R, At = at, Asleep = k == Kind.Dragon };
            Fresh(u);
            Units.Add(u);
            return u;
        }

        static void Fresh(Unit u)
        {
            u.Left = u.Held != 0 ? 0 : u.Is.Speed;
            u.Act = u.Bonus = u.React = true;
            u.Slip = false;
        }

        /// <summary>Nothing is left that anybody could want.</summary>
        bool Bare()
        {
            if (Loot.Count > 0) return false;
            foreach (var c in Chests) if (!c.Open && !c.Gone) return false;
            foreach (var u in Units) if (u.Side == 2 && u.Up) return false;
            return true;
        }

        void Check()
        {
            if (Over || left) return;
            bool up = false;
            foreach (var h in Heroes) up |= h.Up;
            if (!up || Bare()) Leave();
        }

        void Leave()
        {
            var got = new int[2];
            foreach (var h in Heroes)
            {
                got[h.Side] += h.Carry; Bank[h.Side] += h.Carry;
                foreach (var b in h.Bag) { b.By = h.Kind; Out[h.Side].Add(b); }
                h.Carry = 0; h.Bag.Clear();
            }
            bool last = N == Room.All.Length - 1;
            left = true;
            Order.Clear();
            Tell(Ev.Leave, a: N, b: got[0], c: got[1], d: Bank[0], e: Bank[1], f: last ? 1 : 0);
            if (!last) { Enter(); return; }
            Over = true;
            for (int s = 0; s < 2; s++) { var all = Sorted(Out[s]); Out[s].Clear(); Out[s].AddRange(all); } // the best first
            Tell(Ev.Done, a: Winner);
        }

        // ---------------------------------------------------------------- turns

        void Start()
        {
            var u = Now;
            if (u == null || !u.Up || u.Asleep) { Pass(); return; }
            Fresh(u);
            if (u.Held != 0) { u.Left = 0; u.Held = 2; }
            if (u.Prone) { u.Prone = false; u.Left /= 2; }
            Turns++;
            Tell(Ev.Turn, u.Id);
        }

        public void End()
        {
            var u = Now;
            if (u == null) return;
            if (u.Held == 2) { u.Held = 0; Tell(Ev.Free, u.Id); }
            Pass();
        }

        void Pass()
        {
            if (Over) return;
            for (int n = 0; n < 40; n++)
            {
                if (++At >= Order.Count)
                {
                    At = 0;
                    if (++Round > Room.Rounds) { Leave(); return; }
                    Tell(Ev.Round, a: Round);
                }
                var u = Now;
                if (u != null && u.Up && !u.Asleep) { Start(); return; }
            }
            Leave();
        }

        // ---------------------------------------------------------------- chances

        static int Percent(double p, int edge) => (int)Math.Floor((edge > 0 ? 1 - (1 - p) * (1 - p) : edge < 0 ? p * p : p) * 100 + 0.5);
        static double Chance(int needs, int plus) => Math.Min(0.95, Math.Max(0.05, (21 + plus - needs) / 20.0));

        public Odds Odds(Unit u, Act id, Thing t) => Odds(u, id, t, u.At);
        /// <summary>As if they stood there.</summary>
        public Odds Odds(Unit u, Act id, Thing t, Spot from)
        {
            var d = Deed.Of(id);
            var o = new Odds { Why = new List<string>() };
            var who = t as Unit;
            if (d.Skill != Skill.None)
            {
                o.Plus = d.Skill == Skill.Brawn ? u.Is.Brawn : d.Skill == Skill.Wits ? u.Is.Wits : u.Is.Locks;
                o.Needs = id == Act.Shove ? 9 + who.Is.Brawn : d.Needs;
                if (id == Act.Shove && u.Kind == Kind.Fighter) { o.Edge++; o.Why.Add("Hilda shoves for a living"); }
            }
            else
            {
                o.Plus = u.Is.Hit;
                o.Needs = who != null ? who.Is.Ac : Barrel.Ac;
                if (d.Far)
                {
                    double h = Height(from) - Height(t.At);
                    if (h > 0.9) { o.Plus += Rules.High; o.Why.Add("+2 from up here"); }
                    else if (h < -0.9) { o.Plus -= Rules.High; o.Why.Add("−2 from down there"); }
                    foreach (var f in Units) if (f.Side != u.Side && f.Up && !f.Asleep && Spot.Far(f.At, from) < 1.9) { o.Edge--; o.Why.Add("Someone’s in your face"); break; }
                }
                if (who != null && (who.Asleep || who.Held != 0 || who.Prone)) { o.Edge++; o.Why.Add(who.Asleep ? "It’s asleep" : who.Held != 0 ? "They’re stuck" : "They’re on the floor"); }
            }
            o.Edge = Math.Sign(o.Edge);
            o.Percent = Percent(Chance(o.Needs, o.Plus), o.Edge);
            return o;
        }

        /// <summary>For a chest.</summary>
        public Odds Lock(Unit u)
        {
            var o = new Odds { Needs = Rules.LockNeeds, Plus = u.Is.Locks, Edge = u.Kind == Kind.Rogue ? 1 : 0, Why = new List<string>() };
            o.Percent = Percent(Chance(o.Needs, o.Plus), o.Edge);
            if (o.Edge > 0) o.Why.Add("Pim does this blindfolded");
            return o;
        }

        bool Roll(Unit u, in Odds o, Act what, Thing to, out bool crit)
        {
            int a = Die(20), b = Die(20), die = o.Edge > 0 ? Math.Max(a, b) : o.Edge < 0 ? Math.Min(a, b) : a;
            bool ok = die == 20 || die != 1 && die + o.Plus >= o.Needs;
            crit = die == 20;
            Tell(Ev.Roll, u.Id, to.Id, (int)what, die, o.Edge != 0 ? die == a ? b : a : 0, o.Plus, o.Needs, crit ? 2 : ok ? 1 : 0);
            return ok;
        }

        // ---------------------------------------------------------------- what can be done

        public bool Can(Unit u, Act id)
        {
            var d = Deed.Of(id);
            return d != null && (d.Bonus ? u.Bonus : u.Act) && !(d.Uses > 0 && u.Uses[(int)id] >= d.Uses) && !(u.Held != 0 && (id == Act.Jump || id == Act.Slip || id == Act.Dash));
        }
        /// <summary>How often they still can in this room, or -1 for as often as they like.</summary>
        public int Uses(Unit u, Act id) { var d = Deed.Of(id); return d.Uses > 0 ? d.Uses - u.Uses[(int)id] : -1; }

        /// <summary>Everybody and everything it can be aimed at, near or far.</summary>
        public List<Thing> Targets(Unit u, Act id)
        {
            var all = new List<Thing>();
            switch (Deed.Of(id).At)
            {
                case Aim.Foe:
                    foreach (var f in Units) if (f.Side != u.Side && f.Up && (id != Act.Shove || f.Is.Brawn < 30)) all.Add(f);
                    if (id != Act.Shove) all.AddRange(Barrels);
                    break;
                case Aim.Rival: foreach (var f in Units) if (f.Side != u.Side && f.Up && f.Hero && f.Carry > 0) all.Add(f); break;
                case Aim.Friend: foreach (var f in Units) if (f.Side == u.Side && !f.Out && f.Hp < f.Max) all.Add(f); break;
                case Aim.Loot: all.AddRange(Loot); break;
            }
            return all;
        }

        /// <summary>Whether it can be thrown there, or landed at.</summary>
        public bool Lands(Unit u, Act id, double x, double y)
        {
            var at = new Spot(x, y);
            if (Spot.Far(at, u.At) > Deed.Of(id).Range + 0.05) return false;
            if (id == Act.Fireball) return Sees(u.At, at) && !Tall(Cell(x, y));
            return Grid(u)[Index(x, y)] == 0 && Sees(u.At, at);
        }

        /// <summary>Off somebody else's toes: the nearest free place.</summary>
        void Settle(Unit u)
        {
            var g = Grid(u);
            if (g[Index(u.X, u.Y)] == 0) return;
            double best = 1e9; int n = -1;
            for (int i = 0; i < g.Length; i++)
            {
                if (g[i] != 0) continue;
                double d = Spot.Far(Middle(i), u.At) + Math.Abs(high[i] - Height(u.At)) * 3;
                if (d < best) { best = d; n = i; }
            }
            if (n < 0) return;
            u.At = Middle(n);
            Tell(Ev.Shuffle, u.Id, 0, u.X, u.Y);
        }

        // ---------------------------------------------------------------- walking

        public bool Go(IReadOnlyList<Spot> way)
        {
            var u = Now;
            if (u == null || u.Held != 0 || way.Count < 2 || Length(way) > u.Left + 0.1) return false;
            Stroll(u, new List<Spot>(way));
            Check();
            return true;
        }

        void Stroll(Unit u, List<Spot> way)
        {
            for (int guard = 0; way.Count > 1 && u.Up && guard < 9; guard++)
            {
                var all = Threats(u, way);
                if (all.Count == 0) { Walked(u, way); return; }
                var t = all[0];
                var first = way.GetRange(0, t.Part);
                first.Add(t.At);
                Walked(u, first);
                way.RemoveRange(0, t.Part);
                way.Insert(0, t.At);
                t.Foe.React = false;
                Tell(Ev.Chance, t.Foe.Id, u.Id);
                Strike(t.Foe, Near(t.Foe), u);
                if (Over || left) return;
            }
        }

        /// <summary>What somebody hits with who is right there.</summary>
        static Act Near(Unit u)
        {
            foreach (var k in u.Kit) if (Deed.Of(k).At == Aim.Foe && !Deed.Of(k).Far) return k;
            return u.Hero ? Act.Fist : u.Kit[0];
        }

        void Walked(Unit u, List<Spot> way)
        {
            u.Left = Math.Max(0, u.Left - Length(way));
            var more = new float[way.Count * 2];
            for (int i = 0; i < way.Count; i++) { more[i * 2] = (float)way[i].X; more[i * 2 + 1] = (float)way[i].Y; }
            Tell(Ev.Walk, u.Id, more: more);
            Collect(u, way);
            u.At = way[way.Count - 1];
        }

        /// <summary>Whoever walks over something has it.</summary>
        void Collect(Unit u, IReadOnlyList<Spot> way)
        {
            if (!u.Hero) return;
            for (int i = 1; i < way.Count; i++)
            {
                int n = Math.Max(1, (int)Math.Ceiling(Spot.Far(way[i - 1], way[i]) / 0.25));
                for (int s = 0; s <= n; s++)
                {
                    var p = new Spot(way[i - 1].X + (way[i].X - way[i - 1].X) * s / n, way[i - 1].Y + (way[i].Y - way[i - 1].Y) * s / n);
                    foreach (var l in Loot.ToArray())
                        if (Spot.Far(l.At, p) < (l.Is.Sort == Sort.Hoard ? 1.25 : 0.85) && Math.Abs(Height(l.At) - Height(p)) < 0.7) Take(u, l.Id, l.Is, l.At);
                }
            }
        }

        void Take(Unit u, int id, Item it, Spot at)
        {
            Loot.RemoveAll(l => l.Id == id);
            u.Carry += it.Value;
            u.Bag.Add(it);
            Tell(Ev.Loot, u.Id, id, it.Value, it.Name, (int)it.Sort, u.Carry, at.X, at.Y);
            Creak(u, 0);
        }

        /// <summary>The dragon heard that.</summary>
        void Creak(Unit u, int extra)
        {
            Unit d = null;
            foreach (var t in Units) if (t.Kind == Kind.Dragon && t.Asleep) d = t;
            if (d == null) return;
            int die = Die(20);
            bool wakes = die <= Doze + extra;
            Tell(Ev.Creak, u.Id, 0, die, Doze + extra, wakes ? 1 : 0);
            Doze += Rules.Dozier;
            if (wakes) Wake(d);
        }

        void Wake(Unit d)
        {
            if (!d.Asleep) return;
            d.Asleep = false;
            Fresh(d);
            Order.Insert(Math.Min(At + 1, Order.Count), d.Id);
            Tell(Ev.Wake, d.Id);
            TellOrder();
        }

        /// <summary>Puts down what they carry. half: whoever falls keeps every other thing, stuffed down their boots.</summary>
        void Drop(Unit u, bool half)
        {
            if (u.Bag.Count == 0) return;
            var gone = new List<Item>(u.Bag);
            if (half)
            {
                var all = Sorted(u.Bag);
                gone.Clear();
                for (int i = 0; i < all.Count; i += 2) gone.Add(all[i]);
            }
            double r = u.Bag.Count > 1 ? 0.45 : 0.1;
            var more = new List<float>();
            for (int i = 0; i < gone.Count; i++)
            {
                double a = i * 2.4 + 1, x = u.X + Math.Cos(a) * r, y = u.Y + Math.Sin(a) * r;
                if (Solid(x, y) || Hole(x, y) || Math.Abs(Height(x, y) - Height(u.At)) > 0.5) { x = u.X; y = u.Y; }
                var l = new Loot { Id = next++, At = new Spot(x, y), Is = gone[i] };
                Loot.Add(l);
                more.AddRange(new[] { l.Id, (float)l.Is.Sort, l.Is.Name, l.Is.Value, (float)x, (float)y });
                u.Bag.Remove(gone[i]);
            }
            u.Carry = 0;
            foreach (var b in u.Bag) u.Carry += b.Value;
            Tell(Ev.Drop, u.Id, 0, u.Carry, more: more.ToArray());
        }

        /// <summary>The best first, and those worth the same as they were.</summary>
        static List<Item> Sorted(List<Item> bag)
        {
            var all = new List<Item>();
            foreach (var b in bag)
            {
                int at = all.Count;
                while (at > 0 && all[at - 1].Value < b.Value) at--;
                all.Insert(at, b);
            }
            return all;
        }

        // ---------------------------------------------------------------- hurting

        void Hurt(Thing what, int n, int how, Unit by)
        {
            if (what is Barrel b) { Boom(b); return; }
            var t = (Unit)what;
            if (!t.Up) return;
            if (t.Asleep) Wake(t);
            t.Hp = Math.Max(0, t.Hp - n);
            Tell(Ev.Hurt, t.Id, by?.Id ?? 0, n, how, t.Hp);
            if (t.Hp > 0) return;
            if (t.Hero) { Tell(Ev.Down, t.Id); Drop(t, true); return; }
            Tell(Ev.Dead, t.Id);
            t.Bag.Add(new Item { Name = Names.Purse(t.Kind), Value = t.Is.Purse, Sort = t.Is.Purse > 60 ? Sort.Hoard : Sort.Coins });
            Drop(t, false);
        }

        void Boom(Barrel b)
        {
            if (!Barrels.Remove(b)) return;
            Tell(Ev.Boom, b.Id, 0, b.X, b.Y, Rules.Boom);
            int all = Throw(new Dice(3, 6));
            foreach (var t in Units.ToArray())
                if (t.Up && Spot.Far(t.At, b.At) < Rules.Boom + t.R - 0.4) Hurt(t, Die(20) + t.Is.Nimble >= Rules.DodgeNeeds ? all / 2 : all, 1, null);
            foreach (var o in Barrels.ToArray()) if (Spot.Far(o.At, b.At) < Rules.Boom) Boom(o);
            Creak(Now ?? Heroes[0], Rules.Noise);
        }

        /// <summary>Somebody of theirs is next to them: that is how a dagger gets in from behind.</summary>
        public bool Helped(Unit u, Thing t, in Odds o)
        {
            if (o.Edge > 0) return true;
            foreach (var f in Units) if (f != u && f != t && f.Side == u.Side && f.Up && Spot.Far(f.At, t.At) < 2.2) return true;
            return false;
        }

        void Strike(Unit u, Act id, Thing t)
        {
            var d = Deed.Of(id);
            var o = Odds(u, id, t);
            bool helped = d.Sneak.Any && Helped(u, t, o), ok = Roll(u, o, id, t, out bool crit);
            var who = t as Unit;
            Tell(Ev.Strike, u.Id, t.Id, (int)id, t.X, t.Y, ok ? 1 : 0, helped && ok ? 1 : 0);
            if (!ok)
            {
                Tell(Ev.Miss, u.Id, t.Id);
                if (who != null && who.Asleep) Creak(u, Rules.Noise);
                return;
            }
            int n = Throw(d.Dice, crit);
            if (helped) n += Throw(d.Sneak, crit);
            Hurt(t, n, d.Fire ? 1 : 0, u);
            if (d.Hold && who != null && who.Up) { who.Held = 1; Tell(Ev.Held, who.Id); }
        }

        /// <summary>Whether it would get somebody there.</summary>
        public bool Catches(Unit u, Deed d, Spot at, Thing t)
        {
            if (d.Area > 0) return Spot.Far(t.At, at) < d.Area + (t.R > 0 ? t.R : 0.4) - 0.35;
            double a = Math.Atan2(t.Y - u.Y, t.X - u.X) - Math.Atan2(at.Y - u.Y, at.X - u.X);
            return t != u && Gap(u.At, t) < d.Range && Math.Abs(Math.Atan2(Math.Sin(a), Math.Cos(a))) < d.Cone && Sees(u.At, t.At);
        }

        void Blast(Unit u, Act id, Spot at)
        {
            var d = Deed.Of(id);
            Tell(Ev.Blast, u.Id, 0, (int)id, at.X, at.Y, d.Area > 0 ? d.Area : d.Range);
            int all = Throw(d.Dice);
            foreach (var t in Units.ToArray())
                if (t.Up && Catches(u, d, at, t)) Hurt(t, Die(20) + t.Is.Nimble >= d.Dodge ? all / 2 : all, 1, u);
            foreach (var b in Barrels.ToArray()) if (Catches(u, d, at, b)) Boom(b);
            if (d.Area > 0) Creak(u, Rules.Noise);
        }

        /// <summary>Where a shove sends somebody. Last: the last of the ground before a hole.</summary>
        public struct Slide { public Spot To, Last; public bool Pit, Ledge; }

        public Slide Slides(Unit u, Spot from, Unit t)
        {
            double a = Math.Atan2(t.Y - from.Y, t.X - from.X), far = Rules.Shove + (u.Kind == Kind.Fighter ? Rules.ShoveMore : 0), h0 = Height(t.At);
            var s = new Slide { To = t.At, Last = t.At };
            for (double m = 0.2; m <= far; m += 0.2)
            {
                double x = t.X + Math.Cos(a) * m, y = t.Y + Math.Sin(a) * m;
                if (x < 0.4 || y < 0.4 || x > W - 0.4 || y > H - 0.4 || Solid(x, y) || Height(x, y) > Height(s.To) + 0.7) break;
                var p = new Spot(x, y);
                bool stopped = false;
                foreach (var o in Units) stopped |= o != t && o.Up && Spot.Far(o.At, p) < o.R + 0.3;
                foreach (var o in Barrels) stopped |= Spot.Far(o.At, p) < o.R + 0.3;
                foreach (var o in Chests) stopped |= !o.Gone && Spot.Far(o.At, p) < 0.45 + 0.3;
                if (stopped) break;
                s.To = p;
                if (Hole(x, y)) { s.Pit = true; break; }
                s.Last = p;
                if (Height(x, y) < h0 - 0.9) s.Ledge = true;
            }
            return s;
        }

        void Push(Unit u, Unit t)
        {
            var s = Slides(u, u.At, t);
            var from = t.At;
            t.At = s.To;
            Tell(Ev.Push, t.Id, u.Id, from.X, from.Y, s.To.X, s.To.Y, s.Pit ? 1 : s.Ledge ? 2 : 0);
            if (s.Pit)
            {
                t.At = s.Last;
                Drop(t, true);
                if (!t.Hero)
                {
                    t.Bag.Clear();
                    t.Bag.Add(new Item { Name = Names.Edge(t.Kind), Value = t.Is.Purse, Sort = Sort.Coins });
                    Drop(t, false);
                    t.Hp = 0;
                }
                t.Out = true;
                Tell(Ev.Gone, t.Id);
                return;
            }
            Collect(t, new[] { from, s.To });
            if (s.Ledge && t.Up) { t.Prone = true; Hurt(t, Throw(new Dice(1, 6)), 2, u); }
        }

        // ---------------------------------------------------------------- doing it

        /// <summary>At somebody or something, or at a spot. False: it can't be done, and nothing was.</summary>
        public bool Use(Act id, Thing t, Spot at = default)
        {
            var u = Now;
            if (u == null || !Can(u, id)) return false;
            var d = Deed.Of(id);
            if (d.At == Aim.Point) { if (id != Act.Breath && !Lands(u, id, at.X, at.Y)) return false; }
            else if (d.At != Aim.Self && (t == null || !Reaches(u.At, d.Range, t))) return false;
            if (d.Bonus) u.Bonus = false; else u.Act = false;
            if (d.Uses > 0) u.Uses[(int)id]++;
            var who = t as Unit;
            switch (id)
            {
                case Act.Dash: u.Left += u.Is.Speed; Tell(Ev.Cry, u.Id, 0, Cries.Dash); break;
                case Act.Slip: u.Left += Rules.Slip; u.Slip = true; Tell(Ev.Cry, u.Id, 0, Cries.Slip); break;
                case Act.Wind: Cure(u, u, d); break;
                case Act.Word: Cure(u, who, d); break;
                case Act.Shove: if (Roll(u, Odds(u, id, t), id, t, out _)) Push(u, who); else Tell(Ev.Miss, u.Id, t.Id, 1); break;
                case Act.Pocket: if (Roll(u, Odds(u, id, t), id, t, out _)) Steal(u, who); else Tell(Ev.Miss, u.Id, t.Id, 1); break;
                case Act.Command:
                    if (Roll(u, Odds(u, id, t), id, t, out _)) { Tell(Ev.Cry, u.Id, 0, Cries.Drop); Drop(who, false); }
                    else Tell(Ev.Miss, u.Id, t.Id, 1);
                    break;
                case Act.Fetch: Tell(Ev.Fetch, u.Id, t.Id, t.X, t.Y); Take(u, t.Id, ((Loot)t).Is, t.At); break;
                case Act.Swing:
                    Tell(Ev.Swing, u.Id, 0, d.Range);
                    var near = Units.FindAll(f => f != u && f.Up && Reaches(u.At, d.Range, f));
                    foreach (var f in near)
                    {
                        var o = Odds(u, id, f);
                        int r = Die(20);
                        if (r == 20 || r != 1 && r + o.Plus >= o.Needs) Hurt(f, Throw(d.Dice), 0, u); else Tell(Ev.Miss, u.Id, f.Id);
                    }
                    break;
                case Act.Jump: case Act.Blink:
                    var from = u.At;
                    u.At = at;
                    Tell(Ev.Leap, u.Id, 0, from.X, from.Y, at.X, at.Y, id == Act.Blink ? 1 : 0);
                    Collect(u, new[] { at, at });
                    break;
                case Act.Fireball: case Act.Breath: Blast(u, id, at); break;
                default: Strike(u, id, t); break;
            }
            Check();
            return true;
        }

        void Cure(Unit u, Unit t, Deed d)
        {
            int was = t.Hp;
            t.Hp = Math.Min(t.Max, t.Hp + Throw(d.Heal));
            Tell(Ev.Heal, t.Id, u.Id, t.Hp - was, was == 0 ? 1 : 0, t.Hp);
            if (was > 0) return;
            t.Prone = false;
            Settle(t);
            if (!Order.Contains(t.Id)) Order.Add(t.Id);
        }

        void Steal(Unit u, Unit t)
        {
            int v = 0;
            double half = t.Carry / 2.0;
            var got = new List<Item>();
            foreach (var b in Sorted(t.Bag)) if (v + b.Value <= half || got.Count == 0) { got.Add(b); v += b.Value; }
            foreach (var b in got) { t.Bag.Remove(b); u.Bag.Add(b); }
            t.Carry -= v; u.Carry += v;
            Tell(Ev.Steal, u.Id, t.Id, v, u.Carry, t.Carry);
        }

        public bool Open(Chest c)
        {
            var u = Now;
            if (u == null || !u.Act || c == null || c.Open || c.Gone || Spot.Far(u.At, c.At) > Rules.Near) return false;
            u.Act = false;
            bool ok = Roll(u, Lock(u), Act.Open, c, out _);
            if (c.Mimic)
            {
                c.Gone = true;
                var m = Spawn(Kind.Mimic, c.At);
                Order.Insert(At + 1, m.Id);
                Tell(Ev.Mimic, m.Id, c.Id, c.X, c.Y);
                TellOrder();
                if (u.Up) Strike(m, Act.Bite, u);
            }
            else if (ok)
            {
                c.Open = true;
                Tell(Ev.Open, u.Id, c.Id);
                Take(u, -c.Id, new Item { Name = c.Name, Value = c.Value, Sort = Sort.Chest }, c.At);
            }
            else Tell(Ev.Cry, u.Id, 0, Cries.Stuck);
            Check();
            return true;
        }

        public bool Help(Unit t)
        {
            var u = Now;
            if (u == null || !u.Act || t == null || t.Hp > 0 || t.Out || t.Side != u.Side || Spot.Far(u.At, t.At) > Rules.Near) return false;
            u.Act = false;
            t.Hp = Rules.Help; t.Prone = false;
            Settle(t);
            Tell(Ev.Heal, t.Id, u.Id, Rules.Help, 1, t.Hp);
            return true;
        }
    }
}
