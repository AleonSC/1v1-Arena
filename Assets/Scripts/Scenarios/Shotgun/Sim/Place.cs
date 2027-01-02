using Foresight;
using UnityEngine;

namespace Dibs.Sim
{
    /// <summary>Something nobody gets through, seen from above. High: who is higher up than that flies over it.</summary>
    public struct Block
    {
        public Vector2 Min, Max;
        public float High;
        public Block(float x, float y, float wide, float deep, float high) { Min = new Vector2(x - wide * 0.5f, y - deep * 0.5f); Max = new Vector2(x + wide * 0.5f, y + deep * 0.5f); High = high; }
        public Vector2 Mid => (Min + Max) * 0.5f;
    }

    /// <summary>What somebody falls over who doesn't jump.</summary>
    public struct Hurdle
    {
        public enum Sort { Cone, Hole, Lamp, Crates }
        public Sort What;
        public Vector2 At, Half;
    }

    /// <summary>Something that moves by itself: a car or a row of carts. Where it is only depends on the time.</summary>
    public struct Mover
    {
        public enum Sort { Backing, Traffic, Carts, Loose }
        public Sort What;
        public Vector2 At, Half, Vel;
        /// <summary>One can jump over it from this high.</summary>
        public float High;
        /// <summary>It's there at all.</summary>
        public bool On;
        /// <summary>Which model it has.</summary>
        public int Look;
    }

    /// <summary>
    /// The shop and the parking lot. x: to the right, y: from the back of the shop through its doors (y = 0) and up the lot to the car. Art/Shotgun/pack.py
    /// builds what stands still from the same numbers.
    /// </summary>
    public static class Place
    {
        // ---------------------------------------------------------------- the shop

        public const float ShopWide = 10f, ShopDeep = 16f, Doors = 2.3f;
        public static readonly Block[] Shop =
        {
            // Four shelves, two on each side of the middle
            new Block(-6.4f, -9.4f, 1.1f, 6.4f, 1.3f), new Block(-2.9f, -9.4f, 1.1f, 6.4f, 1.3f), new Block(2.9f, -9.4f, 1.1f, 6.4f, 1.3f), new Block(6.4f, -9.4f, 1.1f, 6.4f, 1.3f),
            // Registers. Mom is at the first
            new Block(4.6f, -2.9f, 1.1f, 2.4f, 1.1f), new Block(-4.6f, -2.9f, 1.1f, 2.4f, 1.1f), new Block(7.6f, -2.9f, 1.1f, 2.4f, 1.1f), new Block(-7.6f, -2.9f, 1.1f, 2.4f, 1.1f),
            // A table in the middle, and boxes along the walls
            new Block(0f, -9.4f, 1.5f, 1.5f, 0.9f),
            new Block(-4.65f, -15.4f, 1.1f, 0.9f, 0.7f), new Block(0f, -15.4f, 1.1f, 0.9f, 0.7f), new Block(4.65f, -15.4f, 1.1f, 0.9f, 0.7f), new Block(-9.4f, -9.4f, 0.9f, 1.1f, 0.7f), new Block(9.4f, -9.4f, 0.9f, 1.1f, 0.7f),
        };
        public static readonly Vector2[] Starts = { new Vector2(-1.1f, -4.4f), new Vector2(1.1f, -4.4f) };
        /// <summary>Where Mom pays.</summary>
        public static readonly Vector2 Mom = new Vector2(3.55f, -2.9f);

        /// <summary>Where things can lie, on the right: five places on each shelf, and the boxes. There is one just like it on the left. The last is the middle: its two are the table and the box behind it.</summary>
        static readonly Vector2[] spots =
        {
            new Vector2(2.9f, -6.9f), new Vector2(2.9f, -8.15f), new Vector2(2.9f, -9.4f), new Vector2(2.9f, -10.65f), new Vector2(2.9f, -11.9f),
            new Vector2(6.4f, -6.9f), new Vector2(6.4f, -8.15f), new Vector2(6.4f, -9.4f), new Vector2(6.4f, -10.65f), new Vector2(6.4f, -11.9f),
            new Vector2(4.65f, -15.2f), new Vector2(9.1f, -9.4f), new Vector2(0f, -9.4f),
        };
        public const int Things = 18;

        /// <summary>One of the two places of a pair.</summary>
        static Vector2 Half(Vector2 spot, int k) => spot.x > 0f ? new Vector2(k == 0 ? -spot.x : spot.x, spot.y) : k == 0 ? spot : new Vector2(0f, -15.2f);

        /// <summary>Puts everything somewhere else every time. Both have it equally far: what lies on one side lies on the other, too, and only the key and the aerial, of which there is one each, face each other.</summary>
        public static void Stock(Dice dice, Item[] items)
        {
            // All six at least once, and another one of two of them
            var kinds = new[] { Good.Melon, (Good)(1 + dice.Next(5)), Good.Milk, Good.Drink, Good.Umbrella, Good.Bread, Good.Balloons, (Good)dice.Next(6) };
            var free = (Vector2[])spots.Clone();
            for (int i = free.Length - 1; i > 0; i--) { int k = dice.Next(i + 1); var t = free[i]; free[i] = free[k]; free[k] = t; }
            int first = dice.Next(2);
            for (int i = 0; i * 2 < Things; i++)
                for (int k = 0; k < 2; k++) items[i * 2 + k] = new Item { Kind = i < kinds.Length ? kinds[i] : k == first ? Good.Key : Good.Aerial, By = -1, Pos = Half(free[i], k) };
        }

        // ---------------------------------------------------------------- the lot

        /// <summary>Half of the lane, how deep a space beside it is, and how wide.</summary>
        public const float Lane = 4.3f, Deep = 5.3f, Space = 2.85f;
        public const float Side = Lane + Deep;
        /// <summary>Where the car stands, across the end of the lane, and where one gets into it.</summary>
        public const float Goal = 74f;
        public static readonly Vector2 Seat = new Vector2(0.40f, Goal - 1.5f);
        /// <summary>The road across: between these two there is nothing parked.</summary>
        public const float RoadFrom = 39.8f, RoadTo = 47.8f;

        /// <summary>Which spaces have a car in them, row by row from the shop on: a letter for each model, a dot for none. Left, then right.</summary>
        public static readonly string[] Parked = { "abc.deaf.gbh.///cde..fga.b", "cd.gfab..h.ce///bg.hac.dfe" };
        /// <summary>Cars that back out: which space (row, side) they are in. Their spaces are dots.</summary>
        static readonly (int Row, int Side)[] backs = { (3, -1), (8, 1), (20, -1) };
        public static float Row(int k) => 3.2f + (k + 0.5f) * Space;
        public static Vector2 Spot(int row, int side) => new Vector2(side * (Lane + Deep * 0.5f), Row(row));

        /// <summary>What stands in the lane: cars that burn, and what is left of them.</summary>
        public static readonly Block[] Wrecks = { new Block(-1.9f, 21.5f, 4.3f, 2.0f, 1.5f), new Block(2.3f, 54.2f, 2.0f, 4.3f, 1.5f) };

        public static readonly Hurdle[] Hurdles =
        {
            new Hurdle { What = Hurdle.Sort.Hole, At = new Vector2(1.7f, 8.4f), Half = new Vector2(0.85f, 0.6f) },
            new Hurdle { What = Hurdle.Sort.Crates, At = new Vector2(-2.4f, 11.6f), Half = new Vector2(1.5f, 0.35f) },
            new Hurdle { What = Hurdle.Sort.Lamp, At = new Vector2(0.9f, 28.6f), Half = new Vector2(3.4f, 0.22f) },
            new Hurdle { What = Hurdle.Sort.Hole, At = new Vector2(-1.8f, 34.2f), Half = new Vector2(0.85f, 0.6f) },
            new Hurdle { What = Hurdle.Sort.Cone, At = new Vector2(-0.6f, 50.6f), Half = new Vector2(1.6f, 0.25f) },
            new Hurdle { What = Hurdle.Sort.Lamp, At = new Vector2(-0.9f, 60.4f), Half = new Vector2(3.4f, 0.22f) },
            new Hurdle { What = Hurdle.Sort.Hole, At = new Vector2(1.9f, 65.2f), Half = new Vector2(0.85f, 0.6f) },
        };

        static Block[] lot;
        /// <summary>Everything out there that nobody walks through.</summary>
        public static Block[] Out
        {
            get
            {
                if (lot != null) return lot;
                var all = new System.Collections.Generic.List<Block>();
                for (int side = -1; side < 2; side += 2)
                    for (int k = 0; k < Parked[0].Length; k++) if (char.IsLetter(Parked[side < 0 ? 0 : 1][k])) { var at = Spot(k, side); all.Add(new Block(at.x, at.y, 4.9f, 2.0f, 1.5f)); }
                all.AddRange(Wrecks);
                all.Add(new Block(0.2f, Goal, 5.5f, 2.0f, 9f)); // the car, and its open door
                all.Add(new Block(1.25f, Goal - 1.72f, 0.5f, 1.55f, 9f));
                return lot = all.ToArray();
            }
        }

        public const int Moving = 9;

        static float Hash(int seed, int n) { unchecked { uint h = (uint)(seed * 374761393 + n * 668265263); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xffffff) / 16777216f; } }
        /// <summary>Some number between these two, always the same one for the same game.</summary>
        public static float Luck(int seed, int n, float a, float b) => a + (b - a) * Hash(seed, n);

        /// <summary>Everything that moves by itself, s seconds after the doors have opened.</summary>
        public static Mover Move(int seed, int n, float s)
        {
            var m = new Mover { On = s >= 0f, High = 1.5f };
            if (n < 3)
            {
                // Out of its space, a while, and in again
                var (row, side) = backs[n];
                float round = 5.2f, t = Mathf.Repeat(s + Luck(seed, 10 + n, 0f, round), round), way = Out01(t);
                var home = Spot(row, side);
                m.What = Mover.Sort.Backing; m.Look = n; m.Half = new Vector2(2.35f, 0.98f);
                m.At = home + new Vector2(-side * 4.6f * way, 0f);
                m.Vel = new Vector2(-side * 4.6f * (Out01(t + 0.01f) - way) / 0.01f, 0f);
                m.On = true;
            }
            else if (n < 7)
            {
                // Two on each side of the road across, all on their way out of here
                int k = n - 3, right = k < 2 ? 1 : -1;
                const float far = 26f, fast = 11.5f, each = 2f * far / fast + 1.1f;
                float t = Mathf.Repeat(s + (k % 2) * each * 0.5f + (k / 2) * 0.9f + Luck(seed, 20 + k / 2, 0f, each), each);
                m.What = Mover.Sort.Traffic; m.Look = k; m.Half = new Vector2(2.35f, 0.98f);
                m.At = new Vector2(right * (-far + fast * t), right > 0 ? RoadFrom + 2.0f : RoadTo - 2.0f); m.Vel = new Vector2(right * fast, 0f);
                m.On &= t < 2f * far / fast;
            }
            else if (n == 7)
            {
                // Somebody still puts the carts away
                const float round = 9f; float t = Mathf.Repeat(s + Luck(seed, 30, 0f, round), round), way = t < round * 0.5f ? 1f : -1f, u = Mathf.Repeat(t, round * 0.5f) / (round * 0.5f);
                m.What = Mover.Sort.Carts; m.High = 0.75f; m.Half = new Vector2(1.75f, 0.34f);
                m.At = new Vector2(way * Mathf.Lerp(-2.7f, 2.7f, u), 15.6f); m.Vel = new Vector2(way * 5.4f / (round * 0.5f), 0f);
            }
            else
            {
                // One has got away in the wind
                const float round = 6.5f; float t = Mathf.Repeat(s + Luck(seed, 31, 0f, round), round), a = t / round * Mathf.PI * 2f;
                m.What = Mover.Sort.Loose; m.High = 0.7f; m.Half = new Vector2(0.45f, 0.45f);
                m.At = new Vector2(3.1f * Mathf.Sin(a), 57.4f + 0.9f * Mathf.Sin(a * 2f)); m.Vel = new Vector2(3.1f * Mathf.Cos(a), 1.8f * Mathf.Cos(a * 2f)) * (Mathf.PI * 2f / round);
            }
            return m;
        }

        /// <summary>0: in its space, 1: right across the lane.</summary>
        static float Out01(float t) => Mathf.SmoothStep(0f, 1f, (t - 1.2f) / 1.1f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 3.3f) / 1.5f));

        /// <summary>How hard the wind blows across, -1 to 1.</summary>
        public static float Wind(int seed, float s)
        {
            if (s < 0f) return 0f;
            int n = Mathf.FloorToInt((s + 1.5f) / Rules.GustEach);
            float t = s + 1.5f - n * Rules.GustEach - Luck(seed, 40 + n, 2f, Rules.GustEach - Rules.GustFor);
            if (t < 0f || t > Rules.GustFor) return 0f;
            return Mathf.Clamp01(Mathf.Min(t, Rules.GustFor - t) * 4f) * (Hash(seed, 60 + n) < 0.5f ? -1f : 1f);
        }

        // ---------------------------------------------------------------- where one can be

        static bool Aside(ref Vector2 at, in Block b, float body)
        {
            var near = new Vector2(Mathf.Clamp(at.x, b.Min.x, b.Max.x), Mathf.Clamp(at.y, b.Min.y, b.Max.y));
            var off = at - near;
            float far = off.magnitude;
            if (far >= body) return false;
            if (far > 0.0001f) { at = near + off * (body / far); return true; }
            // Right inside: out by the nearest side
            float l = at.x - b.Min.x, r = b.Max.x - at.x, d = at.y - b.Min.y, u = b.Max.y - at.y, least = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
            if (least == l) at.x = b.Min.x - body; else if (least == r) at.x = b.Max.x + body; else if (least == d) at.y = b.Min.y - body; else at.y = b.Max.y + body;
            return true;
        }

        /// <summary>The nearest spot to that one where somebody can be. open: the doors are. wreck: what has come down from the sky, if anything has.</summary>
        public static Vector2 Clear(Vector2 at, float body, float high, bool open, Vector2 wreck = default)
        {
            for (int round = 0; round < 2; round++)
            {
                if (at.y < 1.2f)
                {
                    foreach (var b in Shop) if (high < b.High) Aside(ref at, b, body);
                    if (at.y < 0.2f)
                    {
                        at.x = Mathf.Clamp(at.x, -ShopWide + body, ShopWide - body);
                        at.y = Mathf.Max(at.y, -ShopDeep + body);
                        if (!open) at.y = Mathf.Min(at.y, -0.25f - body);
                    }
                    // The front, on both sides of the doors
                    if (open) { Aside(ref at, new Block(-(ShopWide + Doors) * 0.5f - 5f, 0f, ShopWide - Doors + 10f, 0.4f, 9f), body); Aside(ref at, new Block((ShopWide + Doors) * 0.5f + 5f, 0f, ShopWide - Doors + 10f, 0.4f, 9f), body); }
                }
                if (at.y > -0.5f)
                {
                    foreach (var b in Out) if (high < b.High && at.y > b.Min.y - body && at.y < b.Max.y + body) Aside(ref at, b, body);
                    if (wreck != Vector2.zero && high < 1.6f)
                    {
                        var off = at - wreck; float far = off.magnitude, least = Rules.WreckRound + body;
                        if (far < least) at = wreck + (far > 0.001f ? off / far : Vector2.right) * least;
                    }
                    if (at.y > 0.2f) at.x = Mathf.Clamp(at.x, -Side + body, Side - body);
                    at.y = Mathf.Min(at.y, Goal + 2.6f);
                }
            }
            return at;
        }
    }
}
