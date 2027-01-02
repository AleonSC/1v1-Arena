using System;
using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>A place on the floor, in metres. X to the right, Y away from the top edge: towards whoever looks at it.</summary>
    public readonly struct Spot
    {
        public readonly double X, Y;
        public Spot(double x, double y) { X = x; Y = y; }
        public static double Far(Spot a, Spot b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        public static Spot Between(Spot a, Spot b, double t) => new Spot(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }

    /// <summary>Anything that stands or lies in a room.</summary>
    public class Thing
    {
        public int Id;
        public Spot At;
        /// <summary>Half of how wide it is, for what can be hit. 0 for what can't.</summary>
        public double R;
        public double X => At.X;
        public double Y => At.Y;
    }

    public sealed class Barrel : Thing { public const int Ac = 8; public Barrel() { R = 0.35; } }

    /// <summary>Something worth having.</summary>
    public sealed class Item
    {
        public Sort Sort;
        public int Name, Value;
        /// <summary>Who carried it out, once it is out.</summary>
        public Kind By;
    }

    public sealed class Loot : Thing { public Item Is; public int Value => Is.Value; }

    public sealed class Chest : Thing
    {
        public int Value, Name;
        public bool Big, Open, Gone;
        /// <summary>Only the host knows.</summary>
        public bool Mimic;
    }

    public sealed class Unit : Thing
    {
        public Kind Kind;
        /// <summary>0 and 1: the players. 2: whoever lives here.</summary>
        public int Side;
        public int Hp, Carry;
        /// <summary>Metres left this turn.</summary>
        public double Left;
        public bool Act, Bonus, React, Slip, Asleep, Out, Prone;
        /// <summary>0 no, 1 from their next turn on, 2 this turn.</summary>
        public int Held;
        public readonly List<Item> Bag = new List<Item>();
        /// <summary>How often they have done what in this room.</summary>
        public readonly byte[] Uses = new byte[32];
        /// <summary>What the bot remembers.</summary>
        internal bool Idle;
        internal int Fire = 1;

        public Breed Is => Breed.Of(Kind);
        public bool Hero => Is.Hero;
        public int Max => Is.Hp;
        public string Name => Is.Name;
        public Act[] Kit => Is.Kit;
        public bool Up => Hp > 0 && !Out;
    }

    /// <summary>What has happened. What the numbers of each mean is next to it: A to F, and More.</summary>
    public enum Ev : byte
    {
        None,
        /// <summary>The next room. A which one. More: everything in it, as Game.Write puts it.</summary>
        Room,
        /// <summary>Who comes when. More: their numbers.</summary>
        Order,
        /// <summary>Id's turn.</summary>
        Turn,
        /// <summary>A which one.</summary>
        Round,
        /// <summary>Id. More: the way, x and y.</summary>
        Walk,
        /// <summary>Id steps off somebody else's toes, to A, B.</summary>
        Shuffle,
        /// <summary>Id, against To, for the act A. B the die, C the other die or 0, D what is added, E what it needs, F 1 enough, 2 a twenty.</summary>
        Roll,
        /// <summary>Id goes for To with A, who is at B, C. D whether it lands, E whether from behind.</summary>
        Strike,
        /// <summary>By Id, and To is fine. A: it was only a shove or a hand.</summary>
        Miss,
        /// <summary>Id. To did it, or 0. A how much, B 0 a blow, 1 fire, 2 a fall. C health now.</summary>
        Hurt,
        /// <summary>Id. To did it. A how much, B whether they get up, C health now.</summary>
        Heal,
        /// <summary>A hero falls.</summary>
        Down,
        /// <summary>A monster does.</summary>
        Dead,
        /// <summary>Id is pushed by To from A, B to C, D. E: 1 down the hole, 2 off a ledge.</summary>
        Push,
        /// <summary>Id is down the hole for the rest of this room.</summary>
        Gone,
        /// <summary>Id picks up loot To. A value, B name, C sort, D carries now, E, F where.</summary>
        Loot,
        /// <summary>Id lets go of things. A carries now. More: number, sort, name, value, x, y of each.</summary>
        Drop,
        /// <summary>Id opens chest To.</summary>
        Open,
        /// <summary>Chest To is a monster, Id. A, B where.</summary>
        Mimic,
        /// <summary>Barrel Id goes off at A, B, C metres around.</summary>
        Boom,
        /// <summary>Id throws A to B, C. D how far around, or how long a cone.</summary>
        Blast,
        /// <summary>Id can't move, and Free: can again.</summary>
        Held, Free,
        /// <summary>The dragon heard something. A the die, B wakes on that or less, C whether it does.</summary>
        Creak,
        Wake,
        /// <summary>Id says A, one of Cries.</summary>
        Cry,
        /// <summary>Id takes A from To. B Id carries now, C To.</summary>
        Steal,
        /// <summary>Id's ferret gets loot To from A, B.</summary>
        Fetch,
        /// <summary>Id hits everything A metres around.</summary>
        Swing,
        /// <summary>Id jumps from A, B to C, D. E: without crossing what is between.</summary>
        Leap,
        /// <summary>Id gets a swing at To for walking away.</summary>
        Chance,
        /// <summary>Out of the room A. B, C what the two parties got. D, E what they have now. F: that was the last one.</summary>
        Leave,
        /// <summary>The end. A who has won, or -1.</summary>
        Done,
    }

    public sealed class Event
    {
        public Ev What;
        public int Id, To;
        public float A, B, C, D, E, F;
        public float[] More;

        /// <summary>A way, out of More.</summary>
        public Spot[] Way()
        {
            var w = new Spot[More.Length / 2];
            for (int i = 0; i < w.Length; i++) w[i] = new Spot(More[i * 2], More[i * 2 + 1]);
            return w;
        }
    }

    public static class Cries
    {
        public const int Dash = 0, Slip = 1, Drop = 2, Stuck = 3;
        static readonly string[] all = { "Dash", "Slip Away", "Drop!", "Stuck" };
        public static string Of(int n) => all[n];
    }
}
