using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mart.Sim
{
    public enum Fixture { Shelf, Stand, Fridge, Cabinet, Chest }

    /// <summary>Something nobody gets through, seen from above. High: how far up things on the floor bounce off it.</summary>
    public struct Block
    {
        public Vector2 Min, Max;
        public float High;
        public Block(float x0, float z0, float x1, float z1, float high) { Min = new Vector2(x0, z0); Max = new Vector2(x1, z1); High = high; }
        public Vector2 Nearest(Vector2 p) => new Vector2(Mathf.Clamp(p.x, Min.x, Max.x), Mathf.Clamp(p.y, Min.y, Max.y));
    }

    /// <summary>A place on the shelves for one product, 2.4 m wide.</summary>
    public struct Bay
    {
        /// <summary>The middle of its front, on the floor, and the way it faces.</summary>
        public Vector2 At, Out;
        public Fixture Fixture;
        /// <summary>Which four belong together, and which aisle (1 to 5) they are in. 0: along the back wall.</summary>
        public int Zone, Aisle;
        /// <summary>What's in it this time.</summary>
        public int Product;

        public const float Wide = 2.4f;
        /// <summary>The way along its front.</summary>
        public Vector2 Along => new Vector2(-Out.y, Out.x);
        /// <summary>The spot on its front that's nearest to somebody.</summary>
        public Vector2 Nearest(Vector2 p) => At + Along * Mathf.Clamp(Vector2.Dot(p - At, Along), -Wide / 2f + 0.2f, Wide / 2f - 0.2f);
        public float Yaw => Mathf.Atan2(Out.x, Out.y) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// The floor plan. x: to the right, z (y in a Vector2): away from the street. Registers in front, five aisles in two rows of
    /// shelves behind them, fruit on the left, drinks on the right, frozen food and dairy along the back. The building is the
    /// same every time, what stands where isn't. Art/ExpressLane/shop.py has the same numbers: a test compares them.
    /// </summary>
    public sealed class Shop
    {
        public const float Wide = 10.4f, Deep = 23.4f, High = 4.4f; // Wide: from the middle to either side
        /// <summary>The rows of shelves: how far from the middle, half as deep as they are, and where the two halves begin and end.</summary>
        public static readonly float[] Rows = { -5.85f, -1.95f, 1.95f, 5.85f };
        public const float RowHalf = 0.5f, ShelfHigh = 1.72f;
        public const float FrontFrom = 7f, FrontTo = 11.8f, BackFrom = 15f, BackTo = 19.8f;
        /// <summary>How deep what stands along the walls is.</summary>
        public const float Side = 1.05f, Rear = 1.1f;
        public static readonly float[] Aisles = { -7.8f, -3.9f, 0f, 3.9f, 7.8f };

        // ---- the registers
        public const float CounterHalf = 0.48f, CounterFrom = 1.7f, CounterTo = 4.32f, CornerFrom = 6.33f;
        public static readonly float[] Lanes = { -3.9f, 0f, 3.9f };
        /// <summary>The spot in a lane where the cart has to be: this far to either side, and from here to there.</summary>
        public const float LaneHalf = 1.35f, PayFrom = 1.75f, PayTo = 4.25f;

        /// <summary>Two towers of tins, where the middle aisles cross.</summary>
        public static readonly Vector2[] Towers = { new Vector2(-1.95f, 13.4f), new Vector2(1.95f, 13.4f) };
        public const float TowerWide = 0.36f, TowerHigh = 1.5f;

        public static Vector2 Start(int who) => new Vector2(who == 0 ? -3.9f : 3.9f, 5.3f);

        public static readonly Block[] Blocks = Build();
        public readonly Bay[] Bays = new Bay[Goods.Count];
        /// <summary>Which bay a product is in.</summary>
        public readonly int[] Where = new int[Goods.Count];
        /// <summary>The same number stacks the same shelves: it's all the joiner has to be told.</summary>
        public readonly int Seed;

        static Block[] Build()
        {
            var all = new List<Block>
            {
                new Block(-Wide - 1f, -1f, Wide + 1f, 0f, High), new Block(-Wide - 1f, Deep, Wide + 1f, Deep + 1f, High),
                new Block(-Wide - 1f, -1f, -Wide, Deep + 1f, High), new Block(Wide, -1f, Wide + 1f, Deep + 1f, High),
                new Block(-Wide, FrontFrom, -Wide + Side, BackTo, 0.95f), new Block(Wide - Side, FrontFrom, Wide, BackTo, 2.1f),
                new Block(-Wide, Deep - Rear, 0f, Deep, 1f), new Block(0f, Deep - Rear, Wide, Deep, 2.1f),
                new Block(-Wide, 0f, -CornerFrom, CounterTo, 1f), new Block(CornerFrom, 0f, Wide, CounterTo, 1f),
            };
            foreach (float x in Rows)
            {
                all.Add(new Block(x - RowHalf, FrontFrom, x + RowHalf, FrontTo, ShelfHigh));
                all.Add(new Block(x - RowHalf, BackFrom, x + RowHalf, BackTo, ShelfHigh));
                all.Add(new Block(x - CounterHalf, CounterFrom, x + CounterHalf, CounterTo, 0.95f));
            }
            return all.ToArray();
        }

        public Shop(int seed)
        {
            Seed = seed;
            var random = new System.Random(seed);
            int n = 0;
            void Put(int zone, int aisle, Fixture f, float x, float z, float ox, float oz) =>
                Bays[n++] = new Bay { At = new Vector2(x, z), Out = new Vector2(ox, oz), Zone = zone, Aisle = aisle, Fixture = f };
            float[] halves = { FrontFrom, BackFrom };
            // The walls: always the same department.
            foreach (float half in halves) for (int k = 0; k < 2; k++) Put(0, 1, Fixture.Stand, -Wide + Side, half + 1.2f + 2.4f * k, 1f, 0f);
            foreach (float half in halves) for (int k = 0; k < 2; k++) Put(1, 5, Fixture.Fridge, Wide - Side, half + 1.2f + 2.4f * k, -1f, 0f);
            for (int k = 0; k < 4; k++) Put(2, 0, Fixture.Cabinet, 1.5f + 2.4f * k, Deep - Rear, 0f, -1f);
            for (int k = 0; k < 4; k++) Put(3, 0, Fixture.Chest, -1.5f - 2.4f * k, Deep - Rear, 0f, -1f);
            // The three aisles between shelves, front and back: two bays on either side.
            for (int h = 0; h < 2; h++)
                for (int a = 1; a < 4; a++)
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 0; k < 2; k++) Put(4 + h * 3 + a - 1, a + 1, Fixture.Shelf, Aisles[a] + side * (1.95f - RowHalf), halves[h] + 1.2f + 2.4f * k, -side, 0f);
            // And the shelves across from the fruit and from the drinks.
            foreach (float half in halves) for (int k = 0; k < 2; k++) Put(10, 1, Fixture.Shelf, Rows[0] - RowHalf, half + 1.2f + 2.4f * k, -1f, 0f);
            foreach (float half in halves) for (int k = 0; k < 2; k++) Put(11, 5, Fixture.Shelf, Rows[3] + RowHalf, half + 1.2f + 2.4f * k, 1f, 0f);

            var zones = new int[Goods.Departments];
            for (int i = 0; i < zones.Length; i++) zones[i] = i;
            Shuffle(zones, Goods.OnWalls, zones.Length - Goods.OnWalls, random);
            var four = new int[Goods.Each];
            for (int z = 0; z < Goods.Departments; z++)
            {
                for (int i = 0; i < four.Length; i++) four[i] = i;
                Shuffle(four, 0, four.Length, random);
                for (int i = 0; i < Goods.Each; i++)
                {
                    int bay = z * Goods.Each + i, product = zones[z] * Goods.Each + four[i];
                    Bays[bay].Product = product;
                    Where[product] = bay;
                }
            }
        }

        public static void Shuffle(int[] what, int from, int count, System.Random random)
        {
            for (int i = count - 1; i > 0; i--)
            {
                int k = random.Next(i + 1);
                (what[from + i], what[from + k]) = (what[from + k], what[from + i]);
            }
        }

        public Bay BayOf(int product) => Bays[Where[product]];

        /// <summary>What an aisle's sign says: the departments in its front half (0) or its back half (1). -1: only one.</summary>
        public void Sign(int aisle, int half, out int first, out int second)
        {
            int zone = aisle == 1 ? 0 : aisle == 5 ? 1 : 4 + half * 3 + aisle - 2, other = aisle == 1 ? 10 : aisle == 5 ? 11 : -1;
            first = Goods.Of(Bays[zone * Goods.Each].Product);
            second = other < 0 ? -1 : Goods.Of(Bays[other * Goods.Each].Product);
        }

        /// <summary>Which lane's paying spot this is in, or -1.</summary>
        public static int LaneAt(Vector2 p)
        {
            if (p.y < PayFrom || p.y > PayTo) return -1;
            for (int i = 0; i < Lanes.Length; i++) if (Mathf.Abs(p.x - Lanes[i]) < LaneHalf) return i;
            return -1;
        }

        /// <summary>
        /// Two lists, one from each of the same departments, but never the same thing: both have to go to the same places, and
        /// nobody takes what the other one needs.
        /// </summary>
        public static int[][] Lists(int seed)
        {
            var random = new System.Random(seed);
            var from = new int[Goods.Departments];
            for (int i = 0; i < from.Length; i++) from[i] = i;
            Shuffle(from, 0, from.Length, random);
            var lists = new[] { new int[Rules.Items], new int[Rules.Items] };
            for (int i = 0; i < Rules.Items; i++)
            {
                int a = random.Next(Goods.Each), b = (a + 1 + random.Next(Goods.Each - 1)) % Goods.Each;
                lists[0][i] = from[i] * Goods.Each + a;
                lists[1][i] = from[i] * Goods.Each + b;
            }
            Shuffle(lists[1], 0, Rules.Items, random);
            return lists;
        }
    }
}
