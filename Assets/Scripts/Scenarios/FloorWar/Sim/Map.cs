using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sim
{
    /// <summary>
    /// A place to fight over, as the soldiers know it: where the spots, the boxes and everything to hide behind are, and what's dangerous
    /// there. Nothing in here changes during a war. Red comes from the left, blue from the right, and it's the same for both: mirrored at
    /// the middle, or turned half round it.
    /// </summary>
    public sealed class Map
    {
        public const int Count = 3;
        static readonly Map[] all = { LivingRoom(), Bedroom(), Sandbox() };
        /// <summary>Those that a match can be on: the bedroom and the sandbox. The living room, which was there first, is out; put 0 in to have it back.</summary>
        static readonly int[] played = { 1, 2 };
        /// <summary>Where the next match is. roll: 0 to 1, by chance. The same place may well come twice: with two of them, anybody would know the next one otherwise.</summary>
        public static Map Drawn(float roll) => all[played[Mathf.Clamp((int)(roll * played.Length), 0, played.Length - 1)]];
        /// <summary>The first one, which most of the tests are about.</summary>
        public static Map Home => all[0];
        public static Map Of(int index) => all[Mathf.Clamp(index, 0, Count - 1)];

        /// <summary>For the network: both machines draw the same one.</summary>
        public int Index { get; private set; }
        public string Name { get; private set; }
        /// <summary>The three places to hold, and what they're called.</summary>
        public Vector2[] Spots { get; private set; }
        public string[] Names { get; private set; }
        public Cover[] Things { get; private set; }

        /// <summary>The spot that a hot lamp shines on, or -1. And what else is there besides Mom and the dog.</summary>
        public int Lit { get; private set; } = -1;
        public bool Vacuum { get; private set; }
        public bool Train { get; private set; }
        public bool Sprinkler { get; private set; }

        /// <summary>Where the dog sleeps, and from where Mom's light comes in.</summary>
        public Vector2 Basket { get; private set; }
        public Vector2 Entry { get; private set; }

        /// <summary>It's turned half round this height of the middle for the other side, rather than mirrored.</summary>
        public bool Turned { get; private set; }
        public float Centre { get; private set; }

        readonly Vector2[] gates = new Vector2[2], boxes = new Vector2[2];
        /// <summary>Where a side's soldiers come out of their shoebox, and where the box stands.</summary>
        public Vector2 Gate(int side) => gates[side];
        public Vector2 Box(int side) => boxes[side];

        /// <summary>What p is for the other side.</summary>
        public Vector2 Other(Vector2 p) => new Vector2(2f * Field.Mid - p.x, Turned ? 2f * Centre - p.y : p.y);
        /// <summary>A step to a side: `off` is how red sees it, whose enemy is on the right.</summary>
        public Vector2 By(int side, Vector2 off) => side == 0 ? off : new Vector2(-off.x, Turned ? -off.y : off.y);
        public Vector2 By(int side, float x, float y) => By(side, new Vector2(x, y));

        // ---------------------------------------------------------------- how they're built

        readonly List<Cover> list = new List<Cover>();
        readonly int[] kinds = new int[32];

        Map One(Prop what, float x, float y, float turn, float halfX, float halfY, bool round = false)
        {
            list.Add(new Cover { What = what, At = new Vector2(Field.Mid + x, y), Turn = turn, Half = new Vector2(halfX, halfY), Round = round, Look = kinds[(int)what]++ });
            return this;
        }

        /// <summary>One for each side.</summary>
        Map Two(Prop what, float x, float y, float turn, float halfX, float halfY, bool round = false) =>
            One(what, x, y, turn, halfX, halfY, round).One(what, -x, Turned ? 2f * Centre - y : y, Turned ? turn : -turn, halfX, halfY, round);

        Map Start(float x, float y)
        {
            gates[0] = new Vector2(Field.Mid + x, y); gates[1] = Other(gates[0]);
            boxes[0] = new Vector2(Field.Mid - 1.65f, y); boxes[1] = Other(boxes[0]);
            return Two(Prop.Box, -1.65f, y, 0f, 0.170f, 0.185f);
        }

        Map Done() { Things = list.ToArray(); return this; }

        static Vector2 M(float x, float y) => new Vector2(Field.Mid + x, y);

        /// <summary>Between the couch and the TV, by the pizza, under the lamp and by the comics.</summary>
        static Map LivingRoom()
        {
            var m = new Map
            {
                Index = 0, Name = "THE LIVING ROOM", Names = new[] { "PIZZA", "LAMP", "COMICS" }, Spots = new[] { M(0f, 0.38f), M(0f, -0.60f), M(0f, -1.55f) },
                Lit = 1, Vacuum = true, Basket = new Vector2(1.62f, 1.38f), Entry = new Vector2(Field.Left - 0.1f, Field.Far + 0.5f),
            };
            // In front of the spots.
            m.Two(Prop.Blocks, -0.56f, 0.44f, 0f, 0.024f, 0.120f);
            m.Two(Prop.Blocks, -0.55f, -0.42f, 0f, 0.024f, 0.096f);
            m.Two(Prop.Blocks, -0.55f, -0.80f, 0f, 0.024f, 0.096f);
            m.Two(Prop.Blocks, -0.56f, -1.58f, 0f, 0.024f, 0.120f);
            // On the way there.
            m.Two(Prop.Video, -0.80f, -0.08f, 28f, 0.100f, 0.030f);
            m.Two(Prop.Video, -0.80f, -1.16f, -28f, 0.100f, 0.030f);
            m.Two(Prop.Tape, -1.08f, 0.36f, -50f, 0.055f, 0.035f);
            m.Two(Prop.Tape, -1.08f, -1.52f, 50f, 0.055f, 0.035f);
            // Between the vacuum cleaner's lanes.
            m.One(Prop.Can, 0f, -1.08f, 0f, 0.034f, 0.034f, true);
            m.One(Prop.Lamp, 0f, -0.24f, 0f, 0.060f, 0.060f, true);
            m.One(Prop.Comics, 0f, -1.88f, 0f, 0.100f, 0.055f);
            m.Start(-1.34f, -0.60f);
            // The room's own pizza box reaches in at the back, and so that this is fair, there's a board game across from it.
            return m.Two(Prop.Pizza, -0.32f, 0.98f, 24f, 0.200f, 0.200f).Done();
        }

        /// <summary>A play mat with a railway on it. The boxes stand in opposite corners. Rails.cs has the loop.</summary>
        static Map Bedroom()
        {
            var m = new Map
            {
                Index = 1, Name = "THE BEDROOM", Names = new[] { "PUZZLE", "STATION", "COMIC" }, Spots = new[] { M(-0.80f, 0.36f), M(0f, Rails.Centre), M(0.80f, -1.46f) },
                Train = true, Turned = true, Centre = Rails.Centre, Basket = new Vector2(2.18f, 0.95f), Entry = new Vector2(Field.Left - 0.1f, Field.Far + 0.5f),
            };
            // What the train goes through.
            m.Two(Prop.Tunnel, 0f, Rails.Centre + Rails.HalfY, 0f, 0.145f, 0.100f);
            // In front of the spots.
            m.Two(Prop.Blocks, -0.30f, -0.55f, 0f, 0.024f, 0.110f);
            m.Two(Prop.Blocks, -0.44f, 0.40f, 0f, 0.024f, 0.110f);
            m.Two(Prop.Crayons, -0.86f, 0.02f, 8f, 0.110f, 0.032f);
            m.Two(Prop.Crayons, -0.14f, -1.72f, 80f, 0.110f, 0.032f);
            // On the way there.
            m.Two(Prop.Books, -0.98f, -0.58f, 62f, 0.105f, 0.036f);
            m.Two(Prop.Car, -0.76f, -1.02f, 32f, 0.120f, 0.050f);
            m.Two(Prop.Ball, -0.36f, -1.56f, 0f, 0.085f, 0.085f, true);
            m.Two(Prop.Teddy, -1.42f, 0.36f, 0f, 0.085f, 0.085f, true);
            m.Two(Prop.Pencils, -0.80f, -1.66f, -14f, 0.100f, 0.030f);
            return m.Start(-1.34f, -1.28f).Done();
        }

        /// <summary>A sand castle, with a gate on either side, a gap at either end and walls that come down.</summary>
        static Map Sandbox()
        {
            var m = new Map
            {
                Index = 2, Name = "THE SANDBOX", Names = new[] { "NORTH", "KEEP", "SOUTH" }, Spots = new[] { M(0f, 0f), M(0f, -0.55f), M(0f, -1.10f) },
                Sprinkler = true, Basket = new Vector2(1.72f, 1.52f), Entry = new Vector2(Field.Left - 0.1f, Field.Far + 0.3f),
            };
            foreach (float y in new[] { 0.30f, -1.40f }) m.Two(Prop.Tower, -0.62f, y, 0f, 0.100f, 0.100f, true).Two(Prop.Wall, -0.31f, y, 0f, 0.205f, 0.040f);
            foreach (float y in new[] { 0.05f, -1.15f }) m.Two(Prop.Wall, -0.62f, y, 90f, 0.150f, 0.040f);
            foreach (float y in new[] { -0.26f, -0.84f }) m.Two(Prop.Weak, -0.62f, y, 90f, 0.160f, 0.040f);
            foreach (float y in new[] { -0.275f, -0.825f }) m.Two(Prop.Shell, -0.24f, y, 0f, 0.045f, 0.035f);
            // Out in the open.
            m.Two(Prop.Bucket, -1.12f, 0.30f, 0f, 0.105f, 0.105f, true);
            m.Two(Prop.Truck, -1.08f, -1.46f, 24f, 0.150f, 0.075f);
            m.Two(Prop.Spade, -0.96f, -0.14f, 62f, 0.130f, 0.030f);
            m.Two(Prop.Rake, -0.96f, -1.02f, -62f, 0.130f, 0.030f);
            return m.Start(-1.34f, -0.60f).Done();
        }

        // ---------------------------------------------------------------- standing about in it

        /// <summary>How much room somebody needs to every side.</summary>
        public const float Room = Rules.Body + 0.004f;

        /// <summary>Whether somebody can stand at p. broken: which of the things are gone, a bit for each.</summary>
        public bool Free(Vector2 p, int broken, float room = Room)
        {
            if (p.x < Field.Left + room || p.x > Field.Right - room || p.y < Field.Near + room || p.y > Field.Far - room) return false;
            for (int k = 0; k < Things.Length; k++)
                if ((broken >> k & 1) == 0 && Field.Off(Things[k], p, out _) < room) return false;
            return true;
        }

        /// <summary>The nearest place to p where somebody can stand.</summary>
        public Vector2 Settle(Vector2 p, int broken)
        {
            p = Field.Clamp(p, Room + 0.002f);
            for (int go = 0; go < 6; go++)
            {
                bool moved = false;
                for (int k = 0; k < Things.Length; k++)
                {
                    if ((broken >> k & 1) != 0) continue;
                    float d = Field.Off(Things[k], p, out var way);
                    if (d >= Room) continue;
                    p = Field.Clamp(p + way * (Room - d + 0.002f), Room + 0.002f);
                    moved = true;
                }
                if (!moved) return p;
            }
            // In between something and the edge: towards the middle, then.
            for (int go = 0; go < 60 && !Free(p, broken, Room - 0.001f); go++) p.x = Mathf.MoveTowards(p.x, Field.Mid, 0.02f);
            return p;
        }

        /// <summary>Somewhere to stay: not on the rails.</summary>
        public Vector2 Rest(Vector2 p, int broken)
        {
            p = Settle(p, broken);
            if (!Train) return p;
            for (int go = 0; go < 5 && Rails.Off(p, out var way) < Rails.Clear; go++) p = Settle(p + way * (Rails.Clear - Rails.Off(p, out _) + 0.004f), broken);
            return p;
        }

        /// <summary>Nothing in the way that's too tall to see over.</summary>
        public bool Sight(Vector2 a, Vector2 b)
        {
            foreach (var c in Things) if (c.Tall && Field.Cuts(c, a, b)) return false;
            return true;
        }
    }
}
