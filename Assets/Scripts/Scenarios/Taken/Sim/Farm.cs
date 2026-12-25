using System.Collections.Generic;
using UnityEngine;

namespace Abduction.Sim
{
    /// <summary>What can be hidden in or behind. Each has a model of the same name in Art/Taken (props.py).</summary>
    public enum Cover { Hay, Crate, Wardrobe, Bed, Tub, Freezer, Outhouse, Truck, Kennel, Stack }

    /// <summary>What else stands about. Also models by name.</summary>
    public enum Thing { Silo, Pump, Well, Tree, Tractor, Sofa, Table, Stove, Bench, Trough, Bale, Scarecrow, Cart, Rack, Barrel, TvStand, Fridge, Clock, Sink, Rocker, Pole }

    /// <summary>Things that make a noise when they're set.</summary>
    public enum Racket { Radio, Tractor, Tv }

    /// <summary>Something solid: an upright box, or a cylinder if Round. High: where it ends, for looking over it. Hideout: it goes when that does.</summary>
    public struct Solid { public Vector2 At, Half; public float High; public bool Round; public int Hideout; }

    public struct Placed { public Thing What; public Vector2 At; public float Turn; }

    /// <summary>A place to hide. Door: where to stand to get in, and the way out.</summary>
    public struct Hideout { public Cover What; public Vector2 At, Half, Door; public float Turn, High; }

    /// <summary>A piece of roof that the beam can pull off.</summary>
    public struct Roof { public Vector2 Low, High; public int House; public Vector2 Middle => (Low + High) / 2f; }

    /// <summary>A gap in a wall. Across: the wall runs north-south.</summary>
    public struct Doorway { public Vector2 At; public float Half; public bool Across; }

    public struct House
    {
        public string Name;
        public Vector2 Low, High;
        public float Tall, Ridge;
        /// <summary>How many pieces its roof is in, from west to east and from south to north.</summary>
        public int Wide, Deep;
        public Doorway[] Doors;
        public bool Holds(Vector2 p) => p.x > Low.x && p.x < High.x && p.y > Low.y && p.y < High.y;
    }

    /// <summary>
    /// The farm, the same every time. Measured in metres from the middle of the yard; a Vector2 here is (x, z), and z is north.
    /// The Blender models are placed from this too (menu: Tools / 1v1 Arena / Write Farm Layout For Blender), so change it here first.
    /// </summary>
    public static class Farm
    {
        public const float East = 36f, North = 30f, WallHalf = 0.12f;

        public static readonly House[] Houses =
        {
            new House { Name = "BARN", Low = new Vector2(-21f, 4f), High = new Vector2(-5f, 16f), Tall = 3.6f, Ridge = 7.2f, Wide = 4, Deep = 2, Doors = new[]
            {
                new Doorway { At = new Vector2(-13f, 4f), Half = 1.7f }, new Doorway { At = new Vector2(-10f, 16f), Half = 0.9f }, new Doorway { At = new Vector2(-5f, 10f), Half = 0.8f, Across = true },
            } },
            new House { Name = "FARMHOUSE", Low = new Vector2(12f, -18f), High = new Vector2(24f, -8f), Tall = 2.8f, Ridge = 5.6f, Wide = 3, Deep = 2, Doors = new[]
            {
                new Doorway { At = new Vector2(12f, -12f), Half = 0.65f, Across = true }, new Doorway { At = new Vector2(24f, -13.4f), Half = 0.65f, Across = true }, new Doorway { At = new Vector2(16f, -18f), Half = 0.65f },
            } },
            new House { Name = "SHED", Low = new Vector2(16f, 8f), High = new Vector2(25f, 15f), Tall = 2.8f, Ridge = 3.9f, Wide = 3, Deep = 1, Doors = new[]
            {
                new Doorway { At = new Vector2(16f, 11.5f), Half = 1.6f, Across = true }, new Doorway { At = new Vector2(23.2f, 8f), Half = 0.65f },
            } },
        };

        /// <summary>The corn: from corner to corner. It hides whoever walks in it from ordinary eyes.</summary>
        public static readonly Vector2 CornLow = new Vector2(-34f, -28f), CornHigh = new Vector2(-9f, -9f);
        public const float CornTall = 2.3f;

        public static readonly Hideout[] Hideouts =
        {
            Hide(Cover.Hay, -19f, 14f, 1.3f, 1.2f, 1.5f, 180f), Hide(Cover.Hay, -19f, 6f, 1.3f, 1.2f, 1.5f, 0f),
            Hide(Cover.Crate, -6.4f, 14.5f, 0.75f, 0.75f, 1.6f, 180f), Hide(Cover.Hay, -7.2f, 5.9f, 1.3f, 1.2f, 1.5f, 0f),
            Hide(Cover.Wardrobe, 20.6f, -17.45f, 0.73f, 0.38f, 2.1f, 0f), Hide(Cover.Bed, 22.6f, -9.3f, 0.8f, 1.13f, 0.7f, 180f),
            Hide(Cover.Tub, 12.7f, -16.6f, 0.46f, 0.95f, 0.7f, 90f),
            Hide(Cover.Freezer, 24.35f, 12.6f, 0.47f, 1f, 1f, 270f), Hide(Cover.Crate, 17.2f, 14f, 0.75f, 0.75f, 1.6f, 90f),
            Hide(Cover.Outhouse, 28.5f, -7.5f, 0.75f, 0.75f, 2.4f, 270f), Hide(Cover.Truck, 2.5f, 5.5f, 1.05f, 2.5f, 1.5f, 180f),
            Hide(Cover.Kennel, 9f, -21f, 0.65f, 0.8f, 1.1f, 0f), Hide(Cover.Stack, -2.5f, -4.5f, 1.4f, 1.4f, 1.9f, 90f),
            Hide(Cover.Stack, 11f, 26f, 1.4f, 1.4f, 1.9f, 180f), Hide(Cover.Stack, -30f, 3f, 1.4f, 1.4f, 1.9f, 90f), Hide(Cover.Stack, 31f, 20f, 1.4f, 1.4f, 1.9f, 270f),
        };

        public static readonly Placed[] Things =
        {
            Put(Thing.Silo, -25.5f, 13f), Put(Thing.Pump, 3f, 15f, 20f), Put(Thing.Well, 5f, -9.5f), Put(Thing.Tree, 29.5f, 3f, 40f), Put(Thing.Tree, -29f, 24f, 130f), Put(Thing.Tree, 2f, -25f, 220f), Put(Thing.Tree, 32f, -24f, 300f),
            Put(Thing.Tractor, 20.4f, 11.6f, 270f), Put(Thing.Sofa, 14.6f, -8.9f, 180f), Put(Thing.Table, 15f, -14.4f), Put(Thing.Stove, 17.2f, -16.9f, 0f), Put(Thing.Bench, 20.8f, 14.4f, 180f),
            Put(Thing.Trough, 8f, 20.5f, 0f), Put(Thing.Bale, -12f, 13.6f, 15f), Put(Thing.Bale, -16f, 9.5f, 90f), Put(Thing.Scarecrow, -21f, -18f, 25f), Put(Thing.Cart, -1.5f, 21f, 60f), Put(Thing.Rack, -14.4f, 15.55f, 180f), Put(Thing.Barrel, -9.4f, 9.9f, 0f), Put(Thing.TvStand, 17.6f, -8.7f, 205f), Put(Thing.Fridge, 17.85f, -15.2f, 270f), Put(Thing.Clock, 18.8f, -10f, 90f), Put(Thing.Sink, 12.42f, -14.3f, 90f), Put(Thing.Rocker, 23f, -16.2f, 320f), Put(Thing.Pole, -3.4f, 1.6f, 0f),
        };

        /// <summary>Where a racket can be made, in the order of Racket: the thing itself, which is stood next to.</summary>
        public static readonly Vector2[] Rackets = { new Vector2(-9.4f, 9.9f), new Vector2(20.4f, 11.6f), new Vector2(17.6f, -8.7f) };
        /// <summary>How big each of them is to somebody reaching for it.</summary>
        public static readonly float[] RacketWide = { 0.3f, 1.3f, 0.4f };
        public static readonly string[] RacketNames = { "RADIO", "TRACTOR", "TELEVISION" };

        /// <summary>Where the shotgun might be. The farmer remembers which of them it is.</summary>
        public static readonly Vector2[] GunSpots = { new Vector2(-16.6f, 15.4f), new Vector2(23.3f, -11.4f), new Vector2(18.6f, 8.6f), new Vector2(0.9f, 7f) };

        public static readonly Vector2[] FarmerStarts = { new Vector2(-15f, 12f), new Vector2(15f, -11f), new Vector2(18.2f, 10f), new Vector2(6f, 17f), new Vector2(-16f, -14f) };
        public static readonly Vector2 ShipStart = new Vector2(-13f, 10f);

        /// <summary>Where the cows start. They keep to their pasture, more or less.</summary>
        public static readonly Vector2[] CowStarts =
        {
            new Vector2(3f, 24f), new Vector2(7f, 23f), new Vector2(14f, 21f), new Vector2(-3f, 26f), new Vector2(-17.5f, 10.5f), new Vector2(6f, 0f), new Vector2(-6f, -13f), new Vector2(27f, -16f),
        };

        /// <summary>Fences: from, to. They stop people but not looks.</summary>
        public static readonly Vector2[,] Fences =
        {
            { new Vector2(-8f, 18.6f), new Vector2(-0.5f, 18.6f) }, { new Vector2(5.5f, 18.6f), new Vector2(12f, 18.6f) }, { new Vector2(17f, 18.6f), new Vector2(23f, 18.6f) },
            { new Vector2(-8f, 18.6f), new Vector2(-8f, 22f) }, { new Vector2(-8f, 26f), new Vector2(-8f, 30f) }, { new Vector2(23f, 18.6f), new Vector2(23f, 22f) }, { new Vector2(23f, 26.5f), new Vector2(23f, 30f) },
            { new Vector2(8f, -5.2f), new Vector2(17f, -5.2f) }, { new Vector2(20.5f, -5.2f), new Vector2(26f, -5.2f) },
        };

        /// <summary>Where feet and wheels have worn the grass away: only for looks. And how wide each is, from the middle.</summary>
        public static readonly Vector2[][] Tracks =
        {
            Way(3f, -60f, 2.4f, -30f, 1.5f, -18f, 0f, -8f, -1f, -1f, -4f, 1.4f, -9f, 1.8f, -13f, 3f), Way(-1f, -1f, 3f, 3f, 8f, 7f, 12f, 10.5f, 16f, 11.5f), Way(0f, -8f, 4f, -11.6f, 8f, -12.4f, 12f, -12f),
            Way(-1f, -1f, -0.5f, 8f, 0.4f, 14f, 2.6f, 18.6f, 4f, 23f), Way(24f, -13.4f, 26.4f, -11f, 28f, -9f), Way(-13f, 3f, -13f, 6f),
        };
        public static readonly float[] TrackWide = { 1.5f, 1.4f, 0.7f, 0.8f, 0.5f, 2f };

        static Vector2[] Way(params float[] xz)
        {
            var all = new Vector2[xz.Length / 2];
            for (int i = 0; i < all.Length; i++) all[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
            return all;
        }

        /// <summary>Walls inside the houses: from, to, and how high. Low ones can be looked over.</summary>
        static readonly (Vector2 From, Vector2 To, float High)[] inside =
        {
            // The house: a wall down the middle with a way through.
            (new Vector2(18.4f, -18f), new Vector2(18.4f, -14.2f), 2.8f), (new Vector2(18.4f, -12.6f), new Vector2(18.4f, -8f), 2.8f),
            // Stalls along the barn's back and front.
            (new Vector2(-17.4f, 12.6f), new Vector2(-17.4f, 16f), 1.35f), (new Vector2(-17.4f, 4f), new Vector2(-17.4f, 7.6f), 1.35f), (new Vector2(-8.8f, 4f), new Vector2(-8.8f, 7.4f), 1.35f), (new Vector2(-7.8f, 12.9f), new Vector2(-7.8f, 16f), 1.35f),
        };
        public static int InsideCount => inside.Length;
        public static (Vector2 From, Vector2 To, float High) Inside(int i) => inside[i];

        public static readonly Roof[] Roofs = MakeRoofs();
        public static readonly List<Solid> Solids = MakeSolids();

        static Hideout Hide(Cover what, float x, float z, float halfX, float halfZ, float high, float turn)
        {
            // A model's front looks along +z when it isn't turned; getting in is from the front.
            var way = TakenSim.Heading(turn);
            float deep = Mathf.Abs(way.x) > 0.5f ? halfX : halfZ;
            return new Hideout { What = what, At = new Vector2(x, z), Half = new Vector2(halfX, halfZ), High = high, Turn = turn, Door = new Vector2(x, z) + way * (deep + Rules.Radius + 0.12f) };
        }

        static Placed Put(Thing what, float x, float z, float turn = 0f) => new Placed { What = what, At = new Vector2(x, z), Turn = turn };

        static Roof[] MakeRoofs()
        {
            var all = new List<Roof>();
            for (int h = 0; h < Houses.Length; h++)
            {
                var o = Houses[h];
                var size = o.High - o.Low;
                for (int z = 0; z < o.Deep; z++)
                    for (int x = 0; x < o.Wide; x++)
                        all.Add(new Roof { House = h, Low = o.Low + new Vector2(size.x * x / o.Wide, size.y * z / o.Deep), High = o.Low + new Vector2(size.x * (x + 1) / o.Wide, size.y * (z + 1) / o.Deep) });
            }
            return all.ToArray();
        }

        /// <summary>Half the size of a thing as people bump into it, before it's turned; a round one has only x. Zero: walk through it.</summary>
        static (Vector2 Half, float High, bool Round) Size(Thing t)
        {
            switch (t)
            {
                case Thing.Silo: return (new Vector2(2.6f, 0f), 9f, true);
                case Thing.Pump: return (new Vector2(0.9f, 0f), 1f, true);
                case Thing.Well: return (new Vector2(0.95f, 0f), 1f, true);
                case Thing.Tree: return (new Vector2(0.45f, 0f), 6f, true);
                case Thing.Tractor: return (new Vector2(0.95f, 1.75f), 1.5f, false);
                case Thing.Sofa: return (new Vector2(1.12f, 0.45f), 0.8f, false);
                case Thing.Table: return (new Vector2(0.8f, 0.55f), 0.8f, false);
                case Thing.Stove: return (new Vector2(0.5f, 0.4f), 0.95f, false);
                case Thing.Bench: return (new Vector2(1.3f, 0.35f), 0.95f, false);
                case Thing.Trough: return (new Vector2(1.2f, 0.4f), 0.6f, false);
                case Thing.Bale: return (new Vector2(0.62f, 0f), 0.6f, true);
                case Thing.Scarecrow: return (new Vector2(0.15f, 0f), 2f, true);
                case Thing.Cart: return (new Vector2(0.9f, 0f), 1f, true);
                case Thing.Barrel: return (new Vector2(0.32f, 0f), 0.9f, true);
                case Thing.Fridge: return (new Vector2(0.39f, 0.37f), 1.86f, false);
                case Thing.Clock: return (new Vector2(0.28f, 0.22f), 2.1f, false);
                case Thing.Sink: return (new Vector2(0.3f, 0.26f), 0.9f, false);
                case Thing.Rocker: return (new Vector2(0.45f, 0f), 1f, true);
                case Thing.Pole: return (new Vector2(0.14f, 0f), 7f, true);
                case Thing.TvStand: return (new Vector2(0.4f, 0f), 1f, true);
                default: return (new Vector2(1f, 0.25f), 1.4f, false);
            }
        }

        static List<Solid> MakeSolids()
        {
            var all = new List<Solid>();
            foreach (var h in Houses)
            {
                Wall(all, h, new Vector2(h.Low.x, h.Low.y), new Vector2(h.High.x, h.Low.y)); Wall(all, h, new Vector2(h.Low.x, h.High.y), new Vector2(h.High.x, h.High.y));
                Wall(all, h, new Vector2(h.Low.x, h.Low.y), new Vector2(h.Low.x, h.High.y)); Wall(all, h, new Vector2(h.High.x, h.Low.y), new Vector2(h.High.x, h.High.y));
            }
            foreach (var (from, to, high) in inside) all.Add(Between(from, to, WallHalf, high));
            for (int i = 0; i < Fences.GetLength(0); i++) all.Add(Between(Fences[i, 0], Fences[i, 1], 0.08f, 1.1f));
            foreach (var t in Things)
            {
                var (half, high, round) = Size(t.What);
                bool side = Mathf.Abs(TakenSim.Heading(t.Turn).x) > 0.7f;
                all.Add(new Solid { At = t.At, Half = side && !round ? new Vector2(half.y, half.x) : half, High = high, Round = round, Hideout = -1 });
            }
            for (int i = 0; i < Hideouts.Length; i++) all.Add(new Solid { At = Hideouts[i].At, Half = Hideouts[i].Half, High = Hideouts[i].High, Hideout = i });
            return all;
        }

        static Solid Between(Vector2 a, Vector2 b, float thick, float high) =>
            new Solid { At = (a + b) / 2f, Half = new Vector2(Mathf.Abs(b.x - a.x) / 2f + thick, Mathf.Abs(b.y - a.y) / 2f + thick), High = high, Hideout = -1 };

        /// <summary>One wall of a house, left open at its doors.</summary>
        static void Wall(List<Solid> all, House h, Vector2 a, Vector2 b)
        {
            bool across = a.x == b.x;
            float from = across ? a.y : a.x, end = across ? b.y : b.x, line = across ? a.x : a.y;
            var gaps = new List<Doorway>();
            foreach (var d in h.Doors) if (d.Across == across && Mathf.Abs((across ? d.At.x : d.At.y) - line) < 0.1f) gaps.Add(d);
            gaps.Sort((p, q) => (across ? p.At.y - q.At.y : p.At.x - q.At.x) < 0f ? -1 : 1);
            foreach (var d in gaps)
            {
                float mid = across ? d.At.y : d.At.x;
                Piece(from, mid - d.Half);
                from = mid + d.Half;
            }
            Piece(from, end);

            void Piece(float p, float q)
            {
                if (q - p < 0.05f) return;
                all.Add(across ? Between(new Vector2(line, p), new Vector2(line, q), WallHalf, h.Tall) : Between(new Vector2(p, line), new Vector2(q, line), WallHalf, h.Tall));
            }
        }

        public static bool InCorn(Vector2 p) => p.x > CornLow.x && p.x < CornHigh.x && p.y > CornLow.y && p.y < CornHigh.y;

        /// <summary>The house someone is in, or -1.</summary>
        public static int HouseAt(Vector2 p)
        {
            for (int i = 0; i < Houses.Length; i++) if (Houses[i].Holds(p)) return i;
            return -1;
        }

        /// <summary>The piece of roof over a spot, whether it's still there or not, or -1.</summary>
        public static int RoofOver(Vector2 p)
        {
            for (int i = 0; i < Roofs.Length; i++) if (p.x >= Roofs[i].Low.x && p.x < Roofs[i].High.x && p.y >= Roofs[i].Low.y && p.y < Roofs[i].High.y) return i;
            return -1;
        }

        /// <summary>Pushes somebody out of whatever they are standing in. gone: the hideouts that aren't there any more; may be null.</summary>
        public static Vector2 Settle(Vector2 p, float radius, bool[] gone)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                foreach (var s in Solids)
                {
                    if (s.Hideout >= 0 && gone != null && gone[s.Hideout]) continue;
                    var d = p - s.At;
                    if (s.Round)
                    {
                        float reach = s.Half.x + radius, far = d.magnitude;
                        if (far >= reach) continue;
                        p = s.At + (far > 1e-4f ? d / far : Vector2.right) * reach;
                        moved = true;
                        continue;
                    }
                    if (Mathf.Abs(d.x) >= s.Half.x + radius || Mathf.Abs(d.y) >= s.Half.y + radius) continue;
                    var near = new Vector2(Mathf.Clamp(d.x, -s.Half.x, s.Half.x), Mathf.Clamp(d.y, -s.Half.y, s.Half.y));
                    var out_ = d - near;
                    float gap = out_.magnitude;
                    if (gap >= radius) continue;
                    if (gap > 1e-4f) p = s.At + near + out_ / gap * radius;
                    else if (s.Half.x + radius - Mathf.Abs(d.x) < s.Half.y + radius - Mathf.Abs(d.y)) p.x = s.At.x + Mathf.Sign(d.x) * (s.Half.x + radius);
                    else p.y = s.At.y + Mathf.Sign(d.y) * (s.Half.y + radius);
                    moved = true;
                }
                if (!moved) break;
            }
            return new Vector2(Mathf.Clamp(p.x, -East, East), Mathf.Clamp(p.y, -North, North));
        }

        /// <summary>Whether a straight line passes over nothing higher than `high`.</summary>
        public static bool Clear(Vector2 a, Vector2 b, float high, bool[] gone)
        {
            var d = b - a;
            foreach (var s in Solids)
            {
                if (s.High <= high || s.Hideout >= 0 && gone != null && gone[s.Hideout]) continue;
                if (s.Round)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(s.At - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f));
                    if ((a + d * t - s.At).sqrMagnitude < s.Half.x * s.Half.x) return false;
                    continue;
                }
                float from = 0f, to = 1f;
                if (Slab(a.x - s.At.x, d.x, s.Half.x, ref from, ref to) && Slab(a.y - s.At.y, d.y, s.Half.y, ref from, ref to)) return false;
            }
            return true;
        }

        static bool Slab(float at, float way, float half, ref float from, ref float to)
        {
            if (Mathf.Abs(way) < 1e-6f) return Mathf.Abs(at) < half;
            float p = (-half - at) / way, q = (half - at) / way;
            from = Mathf.Max(from, Mathf.Min(p, q)); to = Mathf.Min(to, Mathf.Max(p, q));
            return from < to;
        }

        /// <summary>Can one see the other? Corn takes some looking through.</summary>
        public static bool Sees(Vector2 a, Vector2 b, bool[] gone)
        {
            float from = 0f, to = 1f;
            var d = b - a;
            Vector2 mid = (CornLow + CornHigh) / 2f, half = (CornHigh - CornLow) / 2f;
            if (Slab(a.x - mid.x, d.x, half.x, ref from, ref to) && Slab(a.y - mid.y, d.y, half.y, ref from, ref to) && (to - from) * d.magnitude > 2.6f) return false;
            return Clear(a, b, 1.45f, gone);
        }
    }

    /// <summary>
    /// The farm as a grid, for finding the way about. Measure() fills a map of walking distances from a point;
    /// Next() reads the way back to it out of that map.
    /// </summary>
    public sealed class Paths
    {
        public const float Cell = 0.5f, Room = 0.38f, Far = 1e6f;
        public const int Wide = 145, Deep = 121, Cells = Wide * Deep;

        static readonly bool[] open = new bool[Cells];
        /// <summary>Which of its eight neighbours each cell leads to, straight ones first.</summary>
        static readonly byte[] roads = new byte[Cells];
        static readonly int[] Sideways = { 1, -1, 0, 0, 1, 1, -1, -1 }, Up = { 0, 0, 1, -1, 1, -1, 1, -1 }, Step = { 1, -1, Wide, -Wide, Wide + 1, 1 - Wide, Wide - 1, -Wide - 1 };
        public static readonly List<int> Floor = new List<int>();

        static Paths()
        {
            for (int i = 0; i < Cells; i++)
            {
                var p = Point(i);
                open[i] = (Farm.Settle(p, Room, null) - p).sqrMagnitude < 1e-6f;
                if (open[i]) Floor.Add(i);
            }
            foreach (int c in Floor)
                for (int k = 0; k < 8; k++)
                {
                    int x = c % Wide + Sideways[k], y = c / Wide + Up[k];
                    if (x < 0 || x >= Wide || y < 0 || y >= Deep || !open[x + y * Wide]) continue;
                    // No squeezing past corners.
                    if (k >= 4 && (!open[c + Sideways[k]] || !open[c + Up[k] * Wide])) continue;
                    roads[c] |= (byte)(1 << k);
                }
        }

        public static Vector2 Point(int cell) => new Vector2((cell % Wide - Wide / 2) * Cell, (cell / Wide - Deep / 2) * Cell);
        static int Column(float x) => Mathf.RoundToInt(x / Cell) + Wide / 2;
        static int Row(float z) => Mathf.RoundToInt(z / Cell) + Deep / 2;

        /// <summary>The nearest open cell.</summary>
        public static int At(Vector2 p)
        {
            int cx = Mathf.Clamp(Column(p.x), 0, Wide - 1), cy = Mathf.Clamp(Row(p.y), 0, Deep - 1);
            if (open[cx + cy * Wide]) return cx + cy * Wide;
            int best = Floor[0];
            float bestGap = float.MaxValue;
            for (int ring = 1; ring < 9; ring++)
            {
                for (int y = Mathf.Max(0, cy - ring); y <= Mathf.Min(Deep - 1, cy + ring); y++)
                    for (int x = Mathf.Max(0, cx - ring); x <= Mathf.Min(Wide - 1, cx + ring); x++)
                    {
                        int i = x + y * Wide;
                        float gap = (Point(i) - p).sqrMagnitude;
                        if (open[i] && gap < bestGap) { bestGap = gap; best = i; }
                    }
                if (bestGap < float.MaxValue) break;
            }
            return best;
        }

        // Cells waiting to be looked at, sorted into slots by how far off they are; near enough in order for this.
        const int Slots = 128;
        const float PerSlot = 8f;
        readonly int[] first = new int[Slots], cellOf = new int[Cells * 4], after = new int[Cells * 4];
        public readonly float[] Map = new float[Cells];

        /// <summary>
        /// Walking distances from a point. Around `danger`, if there is one, every step counts for more the closer it is.
        /// until: whoever is going to walk; further off than them needn't be measured.
        /// </summary>
        public void Measure(Vector2 from, Vector2? danger = null, float reach = 12f, float fear = 6f, Vector2? until = null)
        {
            for (int i = 0; i < Cells; i++) Map[i] = Far;
            for (int i = 0; i < Slots; i++) first[i] = -1;
            int start = At(from), stop = until.HasValue ? At(until.Value) : -1, count = 0, waiting = 0, idle = 0;
            Map[start] = 0f;
            Add(start, 0f);
            for (int slot = 0; waiting > 0 && idle <= Slots; slot++)
            {
                if (first[slot % Slots] < 0) { idle++; continue; }
                idle = 0;
                if (stop >= 0 && Map[stop] * PerSlot < slot - 8) return;
                while (first[slot % Slots] >= 0)
                {
                    int e = first[slot % Slots];
                    first[slot % Slots] = after[e];
                    waiting--;
                    int c = cellOf[e];
                    if ((int)(Map[c] * PerSlot) < slot) continue;
                    float extra = danger.HasValue ? 1f + fear * Mathf.Max(0f, 1f - (Point(c) - danger.Value).magnitude / reach) : 1f, here = Map[c];
                    int ways = roads[c];
                    for (int k = 0; k < 8; k++)
                    {
                        if ((ways & 1 << k) == 0) continue;
                        int n = c + Step[k];
                        float far = here + (k < 4 ? Cell : Cell * 1.4142f) * extra;
                        if (far >= Map[n] - 1e-4f || count >= cellOf.Length) continue;
                        Map[n] = far;
                        Add(n, far);
                    }
                }
            }

            void Add(int cell, float far)
            {
                int slot = (int)(far * PerSlot) % Slots;
                cellOf[count] = cell; after[count] = first[slot]; first[slot] = count++;
                waiting++;
            }
        }

        public float To(Vector2 p) => Map[At(p)];

        /// <summary>From p, the furthest point on the way to where Measure() started that can be walked to in a straight line.</summary>
        public Vector2 Next(Vector2 p, float ahead = 5f)
        {
            int c = At(p), best = c;
            for (int step = 0; step < Mathf.CeilToInt(ahead / Cell); step++)
            {
                int down = c;
                for (int k = 0; k < 8; k++) if ((roads[c] & 1 << k) != 0 && Map[c + Step[k]] < Map[down]) down = c + Step[k];
                if (down == c) break;
                c = down;
                if (step > 0 && !Straight(p, Point(c))) break;
                best = c;
            }
            return Point(best);
        }

        /// <summary>Can someone walk straight from a to b?</summary>
        public static bool Straight(Vector2 a, Vector2 b)
        {
            int steps = Mathf.CeilToInt((b - a).magnitude / (Cell * 0.4f));
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                int x = Column(p.x), y = Row(p.y);
                if (x < 0 || y < 0 || x >= Wide || y >= Deep || !open[x + y * Wide]) return false;
            }
            return true;
        }
    }
}
