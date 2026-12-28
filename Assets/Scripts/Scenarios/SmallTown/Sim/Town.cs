using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiny.Sim
{
    /// <summary>What stands about in the town. Every one of them can be burnt down, and is out of the way after that.</summary>
    public enum Kind : byte { Car, Van, Engine, Bench, Stall, Oak, Pine, Bush, Lamp, Figure, Bin, Table, Bed, Crate }

    /// <summary>What a kind of thing is like. Hides: whoever is under it is out of sight, and the laser has to get through it first.</summary>
    public struct Nature
    {
        public Vector2 Half;
        public float High;
        /// <summary>What it's like to run into: round and this thick, or as big as Half if it's a box; 0 for nothing in the way.</summary>
        public float Trunk;
        public bool Box, Low, Hides;
        /// <summary>From how far up it hides what is under it.</summary>
        public float Foot;
    }

    public struct Thing
    {
        public Kind What;
        public Vector2 At;
        /// <summary>0 faces north, 90 east. Only whole quarter turns matter to whoever runs into it.</summary>
        public float Turn;
        /// <summary>The house it's in, or -1.</summary>
        public int In;
        public Vector2 Half { get { var h = Town.Of(What).Half; return Mathf.RoundToInt(Turn / 90f) % 2 != 0 ? new Vector2(h.y, h.x) : h; } }
    }

    public struct Gap
    {
        public Vector2 At;
        public float Half;
        /// <summary>In a wall that runs north-south.</summary>
        public bool Across;
        /// <summary>A mouse hole rather than a door.</summary>
        public bool Hole;
    }

    public sealed class House
    {
        public string Name;
        public Vector2 Low, High;
        public float Tall, Ridge;
        /// <summary>The ridge of its roof runs east-west.</summary>
        public bool Along;
        /// <summary>Its roof can't be lifted: the hill.</summary>
        public bool Fixed;
        public Gap[] Gaps;
        public Vector2 Mid => (Low + High) / 2f;
        public bool Has(Vector2 p, float more = 0f) => p.x > Low.x - more && p.x < High.x + more && p.y > Low.y - more && p.y < High.y + more;
    }

    public struct Solid { public Vector2 Low, High; public float Top; public int In; }

    public struct GemSpot { public Vector2 At; public int In; }

    /// <summary>The model town: 72 by 52 on its table, x to the east and y to the north, and all that can be asked about it.</summary>
    public static class Town
    {
        public const float East = 36f, North = 26f, Rim = 0.7f, WallHalf = 0.16f;

        static Gap Door(float x, float y, float half, bool across = false) => new Gap { At = new Vector2(x, y), Half = half, Across = across };
        static Gap Hole(float x, float y, bool across = false) => new Gap { At = new Vector2(x, y), Half = 0.46f, Across = across, Hole = true };
        static House Build(string name, float x0, float y0, float x1, float y1, float tall, float ridge, bool along, params Gap[] gaps) =>
            new House { Name = name, Low = new Vector2(x0, y0), High = new Vector2(x1, y1), Tall = tall, Ridge = ridge, Along = along, Gaps = gaps };

        public const int Hill = 13;
        public static readonly House[] Houses =
        {
            Build("Bakery", -28f, 4.5f, -19.2f, 11.5f, 4.6f, 7.6f, true, Door(-23.5f, 4.5f, 0.95f), Hole(-20.6f, 11.5f), Hole(-28f, 9.6f, true)),
            Build("Toys", -17.6f, 4.5f, -9.6f, 11.5f, 5.2f, 8.4f, false, Door(-15.4f, 4.5f, 0.95f), Hole(-9.6f, 9f, true), Hole(-15.5f, 11.5f)),
            Build("Clocks", -8.4f, 4.5f, -3.6f, 11.5f, 6.2f, 9f, false, Door(-3.6f, 8f, 0.9f, true), Hole(-6.8f, 11.5f), Hole(-5.8f, 4.5f)),
            Build("Post", 3.6f, 4.5f, 12.6f, 11.5f, 4.8f, 7.6f, true, Door(6.4f, 4.5f, 0.95f), Hole(11f, 11.5f), Hole(3.6f, 9.8f, true)),
            Build("Cinema", 14f, 4.5f, 24f, 12f, 6f, 7.4f, true, Door(19f, 4.5f, 1.4f), Hole(14f, 10.3f, true), Hole(24f, 6.4f, true)),
            Build("Church", -28f, 13.6f, -15f, 19.4f, 5.4f, 9.6f, true, Door(-15f, 16.5f, 1f, true), Hole(-25f, 13.6f), Hole(-26f, 19.4f)),
            Build("Cottage", -11.5f, 14f, -4.5f, 19.5f, 4.2f, 7f, true, Door(-8f, 14f, 0.9f), Hole(-11.5f, 17.4f, true), Hole(-4.5f, 17.8f, true)),
            Build("Fire", -28f, -11.5f, -19.4f, -4.5f, 5.2f, 7.8f, false, Door(-23.7f, -4.5f, 1.8f), Hole(-20.6f, -11.5f), Hole(-28f, -9.8f, true)),
            Build("Diner", -18f, -11.5f, -10f, -4.5f, 4.4f, 6f, true, Door(-14f, -4.5f, 0.95f), Hole(-10f, -9.9f, true), Hole(-16.8f, -11.5f)),
            Build("Hall", 10f, -12f, 20f, -4.5f, 5.8f, 9f, true, Door(10f, -8f, 1.1f, true), Hole(17.6f, -4.5f), Hole(12.2f, -12f)),
            Build("School", 21.6f, -11.5f, 29f, -4.5f, 5f, 8f, false, Door(24f, -4.5f, 0.95f), Hole(27.4f, -11.5f), Hole(29f, -6f, true)),
            Build("Farm", -27f, -19f, -19.4f, -13.5f, 4.2f, 7.2f, true, Door(-19.4f, -15.8f, 0.9f, true), Hole(-25f, -13.5f), Hole(-22f, -19f)),
            Build("Station", 19.8f, -18.7f, 29f, -14f, 4.4f, 7f, true, Door(24.4f, -18.7f, 1.2f), Hole(19.8f, -15.4f, true), Hole(27.8f, -14f)),
            new House { Name = "Hill", Low = new Vector2(10f, 17.4f), High = new Vector2(25f, 25.3f), Tall = 6.4f, Ridge = 7f, Along = true, Fixed = true,
                Gaps = new[] { Door(10f, 22f, 1.7f, true), Door(25f, 22f, 1.7f, true) } },
            Build("Barber", 10.6f, -19f, 17.4f, -13.8f, 4.2f, 6.8f, true, Door(10.6f, -16.4f, 0.9f, true), Hole(17.4f, -17.6f, true), Hole(13f, -19f)),
        };

        // ---------------------------------------------------------------- cracks

        static Vector2[] Line(params float[] xy)
        {
            var line = new Vector2[xy.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return line;
        }

        /// <summary>Where the board has split. They run under walls, and the laser doesn't get down into them.</summary>
        public static readonly Vector2[][] Cracks =
        {
            Line(-3.2f, -8.8f, -4.4f, -6f, -4f, -3.4f, -6.2f, -0.8f, -7f, 1.6f, -9f, 3.4f, -9f, 6.8f),       // the square, Main Street, the alley by the toy shop
            Line(-16.2f, -6.8f, -17f, -3.6f, -19.2f, -1.4f, -19.8f, 1.4f, -21.3f, 3.4f, -21.4f, 6.4f),        // the diner to the bakery
            Line(17f, -7f, 15.8f, -3.4f, 16.2f, -0.8f, 14.2f, 1.4f, 13.3f, 4.2f, 13.3f, 7.6f),               // the town hall to the alley by the cinema
            Line(-13.4f, 12.9f, -10.6f, 12.5f, -7.4f, 13f, -3.6f, 12.6f, -0.4f, 14f, 3.2f, 13.4f, 6.6f, 14f), // the gardens in the north
            Line(-21.6f, -15.2f, -18.2f, -14.6f, -15.2f, -16.4f, -11.4f, -15.4f, -8.2f, -16.8f),              // the farm to the market
            Line(7.6f, -14.8f, 10f, -13f, 13.4f, -12.9f, 16.6f, -13f, 19f, -13.6f, 21.6f, -15f),              // the square to the station
            Line(22.4f, 9.4f, 25.2f, 10.4f, 27.4f, 8.6f, 27.6f, 5.2f, 26.4f, 2f, 26.8f, -1.6f, 25.6f, -3.4f), // the cinema, the park, the school
            Line(-29.4f, 9f, -29.2f, 5f, -29.7f, 1f, -29.2f, -3f, -29.6f, -6.6f),                            // behind the houses in the west
        };

        /// <summary>How far from the middle of the nearest crack, and where that is.</summary>
        public static float ToCrack(Vector2 p, out Vector2 middle, out int which)
        {
            float best = float.MaxValue;
            middle = p; which = -1;
            for (int c = 0; c < Cracks.Length; c++)
                for (int i = 0; i + 1 < Cracks[c].Length; i++)
                {
                    var q = Onto(p, Cracks[c][i], Cracks[c][i + 1]);
                    float d = (p - q).sqrMagnitude;
                    if (d < best) { best = d; middle = q; which = c; }
                }
            return Mathf.Sqrt(best);
        }

        static Vector2 Onto(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            return a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        }

        // ---------------------------------------------------------------- things

        static readonly Nature[] Natures = Make();
        public static Nature Of(Kind k) => Natures[(int)k];

        static Nature[] Make()
        {
            var n = new Nature[Enum.GetValues(typeof(Kind)).Length];
            void Set(Kind k, float x, float y, float high, float trunk = 0f, bool box = false, bool low = false, bool hides = false, float foot = 0f) =>
                n[(int)k] = new Nature { Half = new Vector2(x, y), High = high, Trunk = trunk, Box = box, Low = low, Hides = hides, Foot = foot };
            // Under a car there's only room for someone on their belly.
            Set(Kind.Car, 1.4f, 3f, 2.1f, 0f, true, true, true);
            Set(Kind.Van, 1.5f, 3.3f, 3.1f, 0f, true, true, true);
            Set(Kind.Engine, 1.55f, 2.9f, 3.2f, 0f, true, true, true);
            Set(Kind.Bench, 1.6f, 0.75f, 1.8f, 0f, false, false, true);
            Set(Kind.Stall, 2f, 1.5f, 3.9f, 0f, false, false, true, 2.8f);
            Set(Kind.Oak, 2.3f, 2.3f, 7f, 0.4f, false, false, true, 2.4f);
            Set(Kind.Pine, 1.7f, 1.7f, 7.5f, 0.3f, false, false, true, 1.2f);
            Set(Kind.Bush, 1.3f, 1.3f, 1.7f, 0f, false, false, true);
            Set(Kind.Lamp, 1.1f, 1.1f, 5f, 0.16f, false, false, false, 4f);
            Set(Kind.Figure, 0.55f, 0.55f, 3f, 0.5f);
            Set(Kind.Bin, 0.5f, 0.5f, 1.5f, 0.45f);
            Set(Kind.Table, 1.25f, 0.95f, 1.7f, 0f, false, false, true);
            Set(Kind.Bed, 1.05f, 1.7f, 1.4f, 0f, false, false, true);
            Set(Kind.Crate, 0.7f, 0.7f, 1.3f, 0f, true);
            return n;
        }

        static Thing Put(Kind what, float x, float y, float turn = 0f) => new Thing { What = what, At = new Vector2(x, y), Turn = turn, In = Array.FindIndex(Houses, h => !h.Fixed && h.Has(new Vector2(x, y))) };

        public static readonly Thing[] Things =
        {
            // Main Street and the lane north of it.
            Put(Kind.Car, -25.4f, 1.9f, 90f), Put(Kind.Van, -11.8f, -2f, 270f), Put(Kind.Car, 2.6f, 2f, 90f), Put(Kind.Car, 9.6f, -2f, 270f), Put(Kind.Car, 21.6f, 2f, 90f), Put(Kind.Car, 1.2f, 8.8f, 180f),
            Put(Kind.Engine, -24.2f, -8.3f, 0f),
            Put(Kind.Lamp, -18.3f, 3.9f), Put(Kind.Lamp, -2.9f, 3.9f), Put(Kind.Lamp, 13.4f, -3.9f), Put(Kind.Lamp, -9.2f, -3.9f), Put(Kind.Lamp, 22f, -3.9f), Put(Kind.Lamp, 2.8f, 16.4f),
            // The square.
            Put(Kind.Bench, -5.2f, -12f, 90f), Put(Kind.Bench, 5.2f, -12f, 270f), Put(Kind.Bench, 0f, -17.4f, 180f),
            Put(Kind.Oak, -6.9f, -6.6f), Put(Kind.Oak, 6.9f, -6.4f, 70f), Put(Kind.Oak, 7f, -17.6f, 200f),
            Put(Kind.Stall, -5f, -17f, 180f), Put(Kind.Lamp, 2.9f, -8.1f), Put(Kind.Lamp, -2.9f, -15.6f),
            // The market in the south west.
            Put(Kind.Stall, -14.6f, -13.6f, 180f), Put(Kind.Stall, -10.8f, -18f, 0f), Put(Kind.Oak, -16.6f, -18f, 120f), Put(Kind.Crate, -11.5f, -12.4f), Put(Kind.Crate, -13.3f, -18.6f),
            // Gardens and the park.
            Put(Kind.Oak, -1.6f, 17.6f, 30f), Put(Kind.Bush, 5.4f, 16.8f), Put(Kind.Bush, -13.2f, 17.3f), Put(Kind.Bush, -12.9f, 14.6f), Put(Kind.Oak, 7.2f, 18.6f, 150f), Put(Kind.Bush, 8.7f, 14.4f),
            Put(Kind.Oak, 27.2f, 14f, 10f), Put(Kind.Bench, 28f, 11.2f, 270f), Put(Kind.Bush, 26.3f, 17.6f), Put(Kind.Pine, 28.6f, 17.8f), Put(Kind.Bush, 25.6f, 12.6f),
            // Along the rim, outside the rails.
            Put(Kind.Pine, -34.2f, 14f), Put(Kind.Pine, -34.1f, -11f, 60f), Put(Kind.Bush, -34.2f, 5f), Put(Kind.Bush, -34.3f, -20f), Put(Kind.Pine, 34.2f, 6f, 20f), Put(Kind.Pine, 34.1f, 19f, 90f), Put(Kind.Bush, 34.3f, -2f), Put(Kind.Bush, 34.2f, -17f),
            Put(Kind.Pine, -22f, 24.5f, 40f), Put(Kind.Bush, -12f, 24.6f), Put(Kind.Pine, 2f, 24.4f, 10f), Put(Kind.Bush, -27f, -24.5f), Put(Kind.Pine, -14f, -24.4f, 80f), Put(Kind.Bush, 3f, -24.5f), Put(Kind.Pine, 14f, -24.4f, 30f), Put(Kind.Bush, 31.2f, 24.4f),
            // People.
            Put(Kind.Figure, -16.8f, 3.3f, 160f), Put(Kind.Figure, -12.2f, 3.4f, 200f), Put(Kind.Figure, -11f, 3f, 250f), Put(Kind.Figure, 8.6f, 3.4f, 170f), Put(Kind.Figure, 16.6f, 3.2f, 20f), Put(Kind.Figure, 23f, -1.7f, 340f),
            Put(Kind.Figure, -2f, -7.6f, 130f), Put(Kind.Figure, 1.6f, -6.4f, 220f), Put(Kind.Figure, 4f, -15.2f, 40f), Put(Kind.Figure, 3.2f, -16.4f, 300f), Put(Kind.Figure, -7.6f, -9.6f, 90f),
            Put(Kind.Figure, 22f, -19.6f, 180f), Put(Kind.Figure, 27.4f, -19.7f, 200f), Put(Kind.Figure, -11.4f, -14f, 20f), Put(Kind.Figure, -8.6f, -14.4f, 100f), Put(Kind.Figure, 26.2f, 6.8f, 60f), Put(Kind.Figure, 3f, 12f, 260f),
            Put(Kind.Figure, -1.4f, 12f, 80f), Put(Kind.Figure, -13f, 20f, 180f), Put(Kind.Figure, 9f, 16.4f, 200f),
            Put(Kind.Bin, -12.2f, -3.9f), Put(Kind.Bin, 11.9f, 3.9f), Put(Kind.Bin, 9.2f, -4.8f), Put(Kind.Bin, -3f, 11.1f), Put(Kind.Bin, 22.7f, -12.3f),
            // Indoors.
            Put(Kind.Table, -22f, 8f), Put(Kind.Table, -14.6f, 8.7f), Put(Kind.Table, -11.9f, 6.5f, 90f), Put(Kind.Table, -6.2f, 8.2f, 90f), Put(Kind.Table, 6.6f, 9.2f), Put(Kind.Table, -10f, 16.2f), Put(Kind.Bed, -5.8f, 15.9f),
            Put(Kind.Table, -15.6f, -8.8f), Put(Kind.Table, -11.9f, -6.4f), Put(Kind.Table, 13.2f, -8.8f, 90f), Put(Kind.Table, 23.4f, -7.4f), Put(Kind.Table, 26.6f, -7.4f), Put(Kind.Table, 23.4f, -9.8f), Put(Kind.Table, 26.6f, -9.8f),
            Put(Kind.Bed, -25.7f, -15.5f), Put(Kind.Table, -22.6f, -17f), Put(Kind.Table, 26.2f, -16.6f), Put(Kind.Table, 14f, -15.4f), Put(Kind.Crate, -26.9f, 5.7f), Put(Kind.Crate, 16f, -11f), Put(Kind.Crate, -20.4f, -5.4f), Put(Kind.Crate, 4.8f, 5.6f),
        };

        // ---------------------------------------------------------------- what never moves

        static Solid Block(float x0, float y0, float x1, float y1, float top) => new Solid { Low = new Vector2(x0, y0), High = new Vector2(x1, y1), Top = top, In = Array.FindIndex(Houses, h => !h.Fixed && h.Has(new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f))) };

        /// <summary>What's built in: counters, shelves, pews, a stage.</summary>
        public static readonly Solid[] Fittings =
        {
            Block(-27.6f, 7.6f, -25f, 8.6f, 1.7f), Block(-27.8f, 10.4f, -23f, 11.3f, 3f), Block(-20.1f, 5f, -19.4f, 9.4f, 2.6f),      // bakery: counter, ovens, bread
            Block(-17.4f, 6.6f, -16.6f, 10.4f, 3.2f), Block(-13.6f, 10.6f, -10.2f, 11.3f, 3.2f), Block(-10.6f, 4.9f, -9.8f, 7.4f, 2.4f), // toys: shelves
            Block(-8.2f, 9.4f, -7.4f, 11f, 3.4f), Block(-5f, 10.5f, -3.9f, 11.3f, 3.6f),                                               // clocks
            Block(8.4f, 6.2f, 9.2f, 9.2f, 1.8f), Block(11.6f, 7.2f, 12.4f, 10.4f, 3.4f), Block(4f, 10.6f, 8.8f, 11.3f, 3f),            // post: counter, pigeonholes
            Block(15.4f, 10.9f, 22.6f, 11.8f, 1f), Block(15.4f, 6.4f, 17.6f, 7f, 1.3f), Block(20.4f, 6.4f, 22.6f, 7f, 1.3f), Block(15.4f, 8.2f, 17.6f, 8.8f, 1.3f), Block(20.4f, 8.2f, 21.6f, 8.8f, 1.3f), // cinema: stage, seats
            Block(-27.4f, 15.6f, -26f, 17.4f, 1.6f), Block(-24f, 14.4f, -23.4f, 15.9f, 1.4f), Block(-24f, 17.1f, -23.4f, 18.6f, 1.4f), Block(-21.6f, 14.4f, -21f, 15.9f, 1.4f), Block(-21.6f, 17.1f, -21f, 18.6f, 1.4f), Block(-19.2f, 14.4f, -18.6f, 15.9f, 1.4f), Block(-19.2f, 17.1f, -18.6f, 18.6f, 1.4f), // church: altar, pews
            Block(-9.6f, 18.5f, -6.6f, 19.3f, 1.9f), Block(-5.5f, 18.7f, -4.7f, 19.3f, 3f),                                     // cottage: kitchen
            Block(-20.6f, -9.6f, -19.6f, -6f, 3f), Block(-23f, -11.3f, -21.6f, -10.7f, 2.6f),                                          // fire station: lockers
            Block(-17.8f, -10.2f, -12.6f, -9.8f, 1.9f), Block(-12.6f, -11.3f, -11f, -10.6f, 2.4f),                               // diner: the bar
            Block(18.6f, -9.4f, 19.8f, -6.4f, 1.7f), Block(13.6f, -5.4f, 16.4f, -4.7f, 2.8f), Block(14.4f, -11.8f, 15.2f, -10f, 2.6f), // town hall: desk, files
            Block(24f, -11.3f, 26.4f, -10.9f, 2.9f), Block(21.8f, -6f, 22.4f, -4.8f, 2.8f),                                             // school: blackboard
            Block(-26.8f, -18.8f, -23.6f, -18f, 1.9f), Block(-20.8f, -14.3f, -19.8f, -13.7f, 2.8f),                                    // farmhouse: kitchen
            Block(20.4f, -14.9f, 23.4f, -14.2f, 2.4f), Block(28.2f, -17.6f, 28.8f, -14.8f, 1.2f),                                      // station: ticket desk, bench
            Block(11.2f, -14.6f, 12.4f, -14f, 2.4f), Block(16.2f, -16.4f, 17.2f, -14.2f, 2f), Block(13.8f, -18.8f, 16.4f, -18.1f, 2.2f), // barber: basins, mirrors
        };

        public static readonly Vector2 Fountain = new Vector2(0f, -12f);
        public const float FountainWide = 2.1f;

        /// <summary>All the walls, fittings and the hill, as boxes on the ground.</summary>
        public static readonly Solid[] Solids = Raise();

        static Solid[] Raise()
        {
            var all = new List<Solid>();
            for (int i = 0; i < Houses.Length; i++)
            {
                var h = Houses[i];
                if (h.Fixed)
                {
                    float half = h.Gaps[0].Half, mid = h.Gaps[0].At.y;
                    all.Add(new Solid { Low = h.Low, High = new Vector2(h.High.x, mid - half), Top = h.Tall, In = -1 });
                    all.Add(new Solid { Low = new Vector2(h.Low.x, mid + half), High = h.High, Top = h.Tall, In = -1 });
                    continue;
                }
                for (int side = 0; side < 4; side++)
                {
                    bool across = side >= 2;
                    float line = side == 0 ? h.Low.y : side == 1 ? h.High.y : side == 2 ? h.Low.x : h.High.x, from = across ? h.Low.y : h.Low.x, to = across ? h.High.y : h.High.x;
                    var gaps = new List<Gap>();
                    foreach (var g in h.Gaps) if (g.Across == across && Mathf.Abs((across ? g.At.x : g.At.y) - line) < 0.01f) gaps.Add(g);
                    gaps.Sort((a, b) => (across ? a.At.y : a.At.x).CompareTo(across ? b.At.y : b.At.x));
                    float t = from - WallHalf;
                    foreach (var g in gaps) { float mid = across ? g.At.y : g.At.x; all.Add(Wall(across, line, t, mid - g.Half, h.Tall, i)); t = mid + g.Half; }
                    all.Add(Wall(across, line, t, to + WallHalf, h.Tall, i));
                }
            }
            all.AddRange(Fittings);
            return all.ToArray();
        }

        static Solid Wall(bool across, float line, float a, float b, float top, int house) => new Solid
        {
            Low = across ? new Vector2(line - WallHalf, a) : new Vector2(a, line - WallHalf),
            High = across ? new Vector2(line + WallHalf, b) : new Vector2(b, line + WallHalf), Top = top, In = house,
        };

        /// <summary>The house someone at p is in, or -1. The tunnel counts, the rest of the hill can't be walked into anyway.</summary>
        public static int HouseAt(Vector2 p)
        {
            for (int i = 0; i < Houses.Length; i++) if (Houses[i].Has(p)) return i;
            return -1;
        }

        // ---------------------------------------------------------------- gems

        static GemSpot Spot(float x, float y) => new GemSpot { At = new Vector2(x, y), In = HouseAt(new Vector2(x, y)) };

        /// <summary>Where gems can be. The last one rides on the train, in its second wagon.</summary>
        public static readonly GemSpot[] GemSpots =
        {
            Spot(-26.4f, 9.5f), Spot(-11.2f, 8.2f), Spot(-7.4f, 5.6f), Spot(10.6f, 6f), Spot(22.9f, 7.9f), Spot(-26.9f, 18.6f), Spot(-10.6f, 18.6f), Spot(-27f, -6f), Spot(-17f, -10.8f), Spot(16.9f, -9.2f),
            Spot(28.2f, -10.6f), Spot(-26.2f, -14.3f), Spot(21f, -17.8f), Spot(17.5f, 22f), Spot(15f, -17.2f),
            Spot(2.9f, -11.2f), Spot(-18.3f, 9.4f), Spot(5.6f, 0.2f), Spot(-1.4f, 6.6f), Spot(28.2f, 15.4f), Spot(-17.2f, -14.2f), Spot(7.8f, -10.6f), Spot(-0.6f, 24.3f), Spot(-34.2f, -1.4f), Spot(34.2f, -9f), Spot(-32.6f, -23.8f),
            Spot(-16.4f, 12.9f), Spot(8.4f, 20f), Spot(-2f, -24.2f), Spot(20.8f, -8.2f), Spot(29.6f, 1f), Spot(-1.2f, -1.2f), Spot(12f, 14.8f),
        };
        public static int TrainGem => GemSpots.Length;
        public const int GemWagon = 2;

        // ---------------------------------------------------------------- the ground

        public enum Paving : byte { Road, Walk, Square, Platform, Path }
        public struct Patch { public Vector2 Low, High; public Paving What; }
        static Patch Lay(Paving what, float x0, float y0, float x1, float y1) => new Patch { What = what, Low = new Vector2(x0, y0), High = new Vector2(x1, y1) };

        /// <summary>What isn't grass. Whatever comes later lies on top.</summary>
        public static readonly Patch[] Patches =
        {
            Lay(Paving.Walk, -28.6f, 3f, 29.4f, 4.7f), Lay(Paving.Walk, -28.6f, -4.7f, 29.4f, -3f), Lay(Paving.Walk, -3.7f, 3f, 3.7f, 20f),
            Lay(Paving.Road, -30f, -3f, 30.6f, 3f), Lay(Paving.Road, -2.6f, 3f, 2.6f, 20.2f),
            Lay(Paving.Square, -9.4f, -19.2f, 9.4f, -4.7f), Lay(Paving.Square, -18f, -13f, -9.4f, -11.6f), Lay(Paving.Platform, 19.4f, -20.5f, 29.6f, -18.6f),
            Lay(Paving.Path, -14.9f, 15.5f, -11.6f, 17.4f), Lay(Paving.Path, -9f, 11.6f, -7f, 13.9f), Lay(Paving.Path, -19.3f, -16.8f, -17.6f, -14.8f), Lay(Paving.Path, 9.4f, -17.4f, 10.5f, -15.4f), Lay(Paving.Path, 25.6f, 3f, 27f, 12f),
        };

        /// <summary>Grass grows there: no paving, no rails, no house, no crack.</summary>
        public static bool Grassy(Vector2 p)
        {
            foreach (var l in Patches) if (p.x > l.Low.x - 0.1f && p.x < l.High.x + 0.1f && p.y > l.Low.y - 0.1f && p.y < l.High.y + 0.1f) return false;
            foreach (var h in Houses) if (h.Has(p, 0.25f)) return false;
            return Mathf.Abs(ToRail(p)) > 1.45f && Mathf.Abs(p.x) < East - Rim - 0.1f && Mathf.Abs(p.y) < North - Rim - 0.1f && ToCrack(p, out _, out _) > CrackEdge;
        }
        const float CrackEdge = Rules.CrackHalf + 0.12f;

        /// <summary>How far outside the line the rails run on, or inside it if below 0.</summary>
        public static float ToRail(Vector2 p)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - (RailX - RailBend), Mathf.Abs(p.y) - (RailY - RailBend));
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - RailBend;
        }

        // ---------------------------------------------------------------- the railway

        public const float RailX = 32f, RailY = 22f, RailBend = 6f;
        const float Straight = 2f * (RailX - RailBend), Upright = 2f * (RailY - RailBend), Bend = Mathf.PI / 2f * RailBend;
        public const float RailLong = 2f * (Straight + Upright) + 4f * Bend;
        /// <summary>Where the engine stops, so that the wagons stand at the platform: x = 14 on the south side.</summary>
        public const float StationAt = Straight + Upright + 2f * Bend + RailX - RailBend - 14f;

        /// <summary>The line, so many metres along: east on the north side first, then round with the clock.</summary>
        public static void Rail(float s, out Vector2 at, out float yaw)
        {
            s = Mathf.Repeat(s, RailLong);
            Vector2 from = new Vector2(-RailX + RailBend, RailY), way = Vector2.right;
            yaw = 90f;
            for (int side = 0; side < 4; side++)
            {
                float length = side % 2 == 0 ? Straight : Upright;
                if (s <= length) { at = from + way * s; return; }
                s -= length; from += way * length;
                var inward = new Vector2(way.y, -way.x); // to the right
                if (s <= Bend)
                {
                    float a = s / RailBend;
                    at = from + inward * RailBend + (way * Mathf.Sin(a) - inward * Mathf.Cos(a)) * RailBend;
                    yaw += a * Mathf.Rad2Deg;
                    return;
                }
                s -= Bend; from += (way + inward) * RailBend;
                way = inward; yaw += 90f;
            }
            at = from;
        }

        // ---------------------------------------------------------------- what's in the way

        /// <summary>Out of everything someone this thick can't be in. ducking: they'd fit under a car. broken: which things are gone.</summary>
        public static Vector2 Settle(Vector2 p, float radius, bool ducking, bool[] broken)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                var before = p;
                p = new Vector2(Mathf.Clamp(p.x, -East + Rim + radius, East - Rim - radius), Mathf.Clamp(p.y, -North + Rim + radius, North - Rim - radius));
                foreach (var s in Solids) p = Out(p, radius, s.Low, s.High);
                p = Off(p, radius, Fountain, FountainWide);
                for (int i = 0; i < Things.Length; i++)
                {
                    if (broken != null && broken[i]) continue;
                    var t = Things[i];
                    if (Mathf.Abs(t.At.x - p.x) > 4f || Mathf.Abs(t.At.y - p.y) > 4f) continue;
                    var n = Of(t.What);
                    if (n.Trunk > 0f) p = Off(p, radius, t.At, n.Trunk);
                    else if (n.Box && !(n.Low && ducking)) p = Out(p, radius, t.At - t.Half, t.At + t.Half);
                }
                if ((p - before).sqrMagnitude < 1e-8f) break;
            }
            return p;
        }

        public static bool Free(Vector2 p, float radius, bool ducking = false, bool[] broken = null) => (Settle(p, radius, ducking, broken) - p).sqrMagnitude < 1e-6f;

        static Vector2 Off(Vector2 p, float radius, Vector2 at, float thick)
        {
            var d = p - at;
            float far = d.magnitude, need = radius + thick;
            return far >= need ? p : at + (far > 1e-4f ? d / far : Vector2.up) * need;
        }

        static Vector2 Out(Vector2 p, float radius, Vector2 low, Vector2 high)
        {
            if (p.x <= low.x - radius || p.x >= high.x + radius || p.y <= low.y - radius || p.y >= high.y + radius) return p;
            var near = new Vector2(Mathf.Clamp(p.x, low.x, high.x), Mathf.Clamp(p.y, low.y, high.y));
            var d = p - near;
            float far = d.magnitude;
            if (far >= radius) return p;
            if (far > 1e-4f) return near + d / far * radius;
            // Right inside: out by the nearest side.
            float w = p.x - low.x, e = high.x - p.x, s = p.y - low.y, n = high.y - p.y, least = Mathf.Min(Mathf.Min(w, e), Mathf.Min(s, n));
            return least == w ? new Vector2(low.x - radius, p.y) : least == e ? new Vector2(high.x + radius, p.y) : least == s ? new Vector2(p.x, low.y - radius) : new Vector2(p.x, high.y + radius);
        }

        /// <summary>The thing whose cover someone at p is under, or -1.</summary>
        public static int Under(Vector2 p, bool[] broken)
        {
            for (int i = 0; i < Things.Length; i++)
            {
                if (broken != null && broken[i]) continue;
                if (!Of(Things[i].What).Hides) continue;
                if (Within(p, Things[i], 0f)) return i;
            }
            return -1;
        }

        /// <summary>Is p above or under this thing, or no further from it than that?</summary>
        public static bool Within(Vector2 p, Thing t, float more)
        {
            var d = p - t.At;
            var n = Of(t.What);
            if (Mathf.Approximately(n.Half.x, n.Half.y) && !n.Box) return d.sqrMagnitude < (n.Half.x + more) * (n.Half.x + more);
            var half = t.Half;
            return Mathf.Abs(d.x) < half.x + more && Mathf.Abs(d.y) < half.y + more;
        }

        // ---------------------------------------------------------------- what's in the way of a look

        /// <summary>Can someone with their eye there see that spot? open: the house whose roof is off, or -1.</summary>
        public static bool Sees(Vector3 eye, Vector3 spot, int open, bool[] broken)
        {
            for (int i = 0; i < Houses.Length; i++)
            {
                var h = Houses[i];
                if (i == open || h.Fixed) continue;
                if (Cuts(eye, spot, h.Low, h.High, 0f, h.Tall)) return false;
                // The roof, in two steps.
                float up = (h.Ridge - h.Tall) / 2f;
                var less = (h.High - h.Low) * 0.25f;
                if (h.Along) less.x = 0f; else less.y = 0f;
                if (Cuts(eye, spot, h.Low + less, h.High - less, h.Tall, h.Tall + up)) return false;
            }
            var hill = Houses[Hill];
            if (Cuts(eye, spot, hill.Low, hill.High, 3.4f, hill.Tall)) return false;
            foreach (var s in Solids) if ((s.In == open || s.In < 0) && Cuts(eye, spot, s.Low, s.High, 0f, s.Top)) return false;
            for (int i = 0; i < Things.Length; i++)
            {
                if (broken != null && broken[i]) continue;
                var t = Things[i];
                var n = Of(t.What);
                if (!n.Hides || t.In >= 0 && t.In != open) continue;
                // Round tops are a little smaller than the box around them.
                var half = t.Half * (n.Trunk > 0f || t.What == Kind.Bush ? 0.8f : 1f);
                if (Cuts(eye, spot, t.At - half, t.At + half, n.Foot, n.High)) return false;
            }
            return true;
        }

        /// <summary>
        /// Where a ray from the giant's eye to that spot on the ground is stopped, 0 to 1 of the way there. thing: what stopped it, or stands right
        /// there, or -1; roof: it was a house, or the hill. open: the house whose roof is off, or -1.
        /// </summary>
        public static float Ray(Vector3 eye, Vector3 spot, int open, bool[] broken, out int thing, out bool roof)
        {
            float first = 1f;
            thing = -1; roof = false;
            for (int i = 0; i < Houses.Length; i++)
            {
                var h = Houses[i];
                if (i == open) continue;
                if (h.Fixed) { roof |= Nearer(eye, spot, h.Low, h.High, 3.4f, h.Tall, ref first); continue; }
                float up = (h.Ridge - h.Tall) / 2f;
                var less = (h.High - h.Low) * 0.25f;
                if (h.Along) less.x = 0f; else less.y = 0f;
                roof |= Nearer(eye, spot, h.Low, h.High, 0f, h.Tall, ref first) | Nearer(eye, spot, h.Low + less, h.High - less, h.Tall, h.Tall + up, ref first);
            }
            foreach (var s in Solids) if (s.In == open || s.In < 0) roof |= Nearer(eye, spot, s.Low, s.High, 0f, s.Top, ref first);
            for (int i = 0; i < Things.Length; i++)
            {
                if (broken != null && broken[i]) continue;
                var t = Things[i];
                var n = Of(t.What);
                if (t.In >= 0 && t.In != open) continue;
                var half = t.Half * (n.Trunk > 0f || t.What == Kind.Bush ? 0.8f : 1f);
                if (n.Hides ? Nearer(eye, spot, t.At - half, t.At + half, n.Foot, n.High, ref first) : first >= 1f && Within(new Vector2(spot.x, spot.z), t, 0.1f)) { thing = i; roof = false; }
            }
            return first;
        }

        static bool Nearer(Vector3 a, Vector3 b, Vector2 low, Vector2 high, float foot, float top, ref float first)
        {
            if (!Cuts(a, b, low, high, foot, top, out float at) || at >= first) return false;
            first = at;
            return true;
        }

        /// <summary>Does the way from a to b go through this box?</summary>
        static bool Cuts(Vector3 a, Vector3 b, Vector2 low, Vector2 high, float foot, float top) => Cuts(a, b, low, high, foot, top, out _);

        static bool Cuts(Vector3 a, Vector3 b, Vector2 low, Vector2 high, float foot, float top, out float t0)
        {
            float t1 = 1f;
            t0 = 0f;
            return Slab(a.x, b.x, low.x, high.x, ref t0, ref t1) && Slab(a.z, b.z, low.y, high.y, ref t0, ref t1) && Slab(a.y, b.y, foot, top, ref t0, ref t1);
        }

        static bool Slab(float a, float b, float low, float high, ref float t0, ref float t1)
        {
            float d = b - a;
            if (Mathf.Abs(d) < 1e-6f) return a > low && a < high;
            float u = (low - a) / d, v = (high - a) / d;
            if (u > v) { float w = u; u = v; v = w; }
            t0 = Mathf.Max(t0, u); t1 = Mathf.Min(t1, v);
            return t0 < t1;
        }
    }
}
