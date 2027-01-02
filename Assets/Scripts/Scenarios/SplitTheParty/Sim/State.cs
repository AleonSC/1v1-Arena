using System;
using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>A game as numbers, for the joiner and whoever looks on. Without what nobody may know yet: what the dice will be, and which chest bites.</summary>
    public sealed partial class Game
    {
        public void Write(List<float> to)
        {
            to.Add(N); to.Add(Turns); to.Add(Round); to.Add(At); to.Add(Doze); to.Add(Bank[0]); to.Add(Bank[1]); to.Add((left ? 1 : 0) + (Over ? 2 : 0));
            to.Add(Order.Count);
            foreach (int id in Order) to.Add(id);
            to.Add(Units.Count);
            foreach (var u in Units)
            {
                to.Add(u.Id); to.Add((int)u.Kind); to.Add(u.Side); to.Add((float)u.X); to.Add((float)u.Y); to.Add(u.Hp); to.Add(u.Carry); to.Add((float)u.Left);
                to.Add((u.Act ? 1 : 0) + (u.Bonus ? 2 : 0) + (u.React ? 4 : 0) + (u.Slip ? 8 : 0) + (u.Asleep ? 16 : 0) + (u.Out ? 32 : 0) + (u.Prone ? 64 : 0));
                to.Add(u.Held);
                int used = 0;
                for (int i = 0; i < u.Kit.Length; i++) used += Math.Min(3, (int)u.Uses[(int)u.Kit[i]]) << i * 2;
                to.Add(used);
            }
            to.Add(Loot.Count);
            foreach (var l in Loot) { to.Add(l.Id); to.Add((int)l.Is.Sort); to.Add(l.Is.Name); to.Add(l.Value); to.Add((float)l.X); to.Add((float)l.Y); }
            to.Add(Chests.Count);
            foreach (var c in Chests) { to.Add(c.Id); to.Add(c.Value); to.Add((c.Big ? 1 : 0) + (c.Open ? 2 : 0) + (c.Gone ? 4 : 0)); to.Add((float)c.X); to.Add((float)c.Y); }
            to.Add(Barrels.Count);
            foreach (var b in Barrels) { to.Add(b.Id); to.Add((float)b.X); to.Add((float)b.Y); }
            if (!Over) return;
            to.Add(Out[0].Count + Out[1].Count);
            for (int s = 0; s < 2; s++) foreach (var b in Out[s]) { to.Add(s); to.Add((int)b.Sort); to.Add(b.Name); to.Add(b.Value); to.Add((int)b.By); }
        }

        /// <summary>The other way round. Gives where in the numbers it ends.</summary>
        public int Read(float[] from, int at)
        {
            int Int() => (int)Math.Round(from[at++]);
            int n = Int();
            if (n != N || ground == null) Open(n);
            Turns = Int(); Round = Int(); At = Int(); Doze = Int(); Bank[0] = Int(); Bank[1] = Int();
            int f = Int();
            left = (f & 1) != 0; Over = (f & 2) != 0;
            Order.Clear();
            for (int i = Int(); i > 0; i--) Order.Add(Int());
            var was = Units.ToArray();
            Units.Clear(); Heroes.Clear();
            for (int i = Int(); i > 0; i--)
            {
                int id = Int();
                var kind = (Kind)Int();
                var u = Array.Find(was, t => t.Id == id && t.Kind == kind) ?? new Unit { Id = id, Kind = kind, R = Breed.Of(kind).R };
                u.Side = Int(); u.At = new Spot(from[at], from[at + 1]); at += 2;
                u.Hp = Int(); u.Carry = Int(); u.Left = from[at++];
                f = Int();
                u.Act = (f & 1) != 0; u.Bonus = (f & 2) != 0; u.React = (f & 4) != 0; u.Slip = (f & 8) != 0; u.Asleep = (f & 16) != 0; u.Out = (f & 32) != 0; u.Prone = (f & 64) != 0;
                u.Held = Int();
                int used = Int();
                for (int k = 0; k < u.Kit.Length; k++) u.Uses[(int)u.Kit[k]] = (byte)(used >> k * 2 & 3);
                Units.Add(u);
                if (u.Hero) Heroes.Add(u);
            }
            Loot.Clear();
            for (int i = Int(); i > 0; i--)
            {
                var l = new Loot { Id = Int(), Is = new Item { Sort = (Sort)Int(), Name = Int(), Value = Int() }, At = new Spot(from[at], from[at + 1]) };
                at += 2;
                Loot.Add(l);
            }
            Chests.Clear();
            for (int i = Int(); i > 0; i--)
            {
                var c = new Chest { Id = Int(), Value = Int() };
                f = Int();
                c.Big = (f & 1) != 0; c.Open = (f & 2) != 0; c.Gone = (f & 4) != 0; c.At = new Spot(from[at], from[at + 1]);
                at += 2;
                Chests.Add(c);
            }
            Barrels.Clear();
            for (int i = Int(); i > 0; i--) { Barrels.Add(new Barrel { Id = Int(), At = new Spot(from[at], from[at + 1]) }); at += 2; }
            if (!Over) return at;
            Out[0].Clear(); Out[1].Clear();
            for (int i = Int(); i > 0; i--) Out[Int()].Add(new Item { Sort = (Sort)Int(), Name = Int(), Value = Int(), By = (Kind)Int() });
            return at;
        }
    }
}
