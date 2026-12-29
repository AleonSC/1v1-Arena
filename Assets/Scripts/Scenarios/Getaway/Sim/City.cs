using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>What a block of the city is.</summary>
    public enum Ward : byte { Tower, AlleyEast, AlleyNorth, Cross, Bank, Jeweller, Casino, Museum, Depot, Auction, Docks, Quay, Lot, Park, Market, Gas, Police, Works, Diner }

    /// <summary>Things on the pavement that a car goes straight through. It costs a little speed.</summary>
    public enum Thing : byte { Lamp, Hydrant, Bin, Bench, Mailbox, Cone, Barrier, Table, Crates, Fruit, BusStop, Signal, Kiosk, Meter, Dumpster, Phone }

    /// <summary>A building, or anything else as solid. Its sides run along the streets. Face: which side its front is on, see City.Ways.</summary>
    public struct Box
    {
        public Vector2 Mid, Half;
        public float Tall;
        public int Look, Face;
        public Vector2 Min => Mid - Half;
        public Vector2 Max => Mid + Half;
        public bool Holds(Vector2 p) => Mathf.Abs(p.x - Mid.x) < Half.x && Mathf.Abs(p.y - Mid.y) < Half.y;
    }

    /// <summary>Round and solid. Look: 0 a tree, 1 the fountain, 2 a statue, 3 a bollard, 4 a pillar.</summary>
    public struct Post { public Vector2 At; public float Radius; public int Look; }

    public struct Prop { public Thing What; public Vector2 At; public float Yaw; }

    /// <summary>A slope to drive up: from nothing at one end to High at the end that Way points to (see City.Ways). Bridge: a leaf of the drawbridge.</summary>
    public struct Ramp { public Vector2 Mid, Half; public float High; public int Way; public bool Bridge; }

    /// <summary>Somewhere worth robbing. Stop on the ring in front of it.</summary>
    public struct Site { public string Name; public Vector2 At; public int Block; }

    /// <summary>A way out of town. Past At it's over. Gate: what stands in the way until it's open.</summary>
    public struct Exit { public string Name; public Vector2 At, Way; public Box Gate; }

    /// <summary>
    /// The map: seven streets each way, a canal with two open drawbridges, a park, and alleys. x is east, y is north (Unity's z).
    /// The models are made from the same numbers: see Art/Getaway.
    /// </summary>
    public static class City
    {
        public const int Lines = 7, Wide = Lines - 1;
        public const float Pitch = 68f, Road = 7f, Walk = 4f, Edge = 204f, Rim = Edge + Road + Walk;
        /// <summary>Half of a block with its pavement, and half of what's built up.</summary>
        public const float Half = Pitch / 2f - Road, Built = Half - Walk;
        public const float Alley = 4.5f, Forecourt = 17f;
        public const float WaterLow = 92f, WaterHigh = 112f, LeafLong = 10.5f, LeafHigh = 2.3f, LeafFrom = 86f, Deep = -3.2f;
        /// <summary>The two streets whose bridge is up.</summary>
        public const int JumpA = 2, JumpB = 4;

        /// <summary>How tall the six sorts of house are. See Art/Getaway/houses.py.</summary>
        public static readonly float[] HouseTall = { 17.2f, 15.2f, 18.2f, 11.2f, 8.2f, 8.2f };

        public static readonly Vector2[] Ways = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        // From the north down. Every letter is a block.
        static readonly string[] map =
        {
            "dHmVTu", // the docks, the museum, the auction house
            "qqqqqq", // the canal
            "HbVTjH", // the bank, the jeweller
            "XlppMV", // the car park, the park, the night market
            "gHTcVs", // the filling station, the casino, the police station
            "aXHwnT", // the armoured depot, the building site, the diner
        };

        public static readonly Ward[] Wards = new Ward[Wide * Wide];
        public static readonly Box[] Buildings, Walls;
        public static readonly Post[] Posts;
        public static readonly Prop[] Props;
        public static readonly Ramp[] Ramps;
        public static readonly Site[] Sites;
        public static readonly Exit[] Exits;
        /// <summary>Everything solid that never moves: buildings, then walls.</summary>
        public static readonly Box[] Solids;

        // What a car could touch, by the square of the map it is in.
        const float Square = 17f;
        const int Squares = 36;
        static readonly int[][] solidsNear, postsNear, propsNear;
        static readonly int[] nothing = new int[0];
        static int[] Near(int[][] all, Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x / Square) + Squares / 2, y = Mathf.FloorToInt(p.y / Square) + Squares / 2;
            return x < 0 || y < 0 || x >= Squares || y >= Squares ? nothing : all[y * Squares + x];
        }
        /// <summary>Which of the Solids, Posts and Props a car here might touch.</summary>
        public static int[] SolidsNear(Vector2 p) => Near(solidsNear, p);
        public static int[] PostsNear(Vector2 p) => Near(postsNear, p);
        public static int[] PropsNear(Vector2 p) => Near(propsNear, p);

        static int[][] Sort(int n, Func<int, (Vector2 Mid, Vector2 Half)> where)
        {
            var lists = new List<int>[Squares * Squares];
            for (int i = 0; i < n; i++)
            {
                var (mid, half) = where(i);
                half += Vector2.one * 5f;
                int x0 = Mathf.FloorToInt((mid.x - half.x) / Square) + Squares / 2, x1 = Mathf.FloorToInt((mid.x + half.x) / Square) + Squares / 2;
                int y0 = Mathf.FloorToInt((mid.y - half.y) / Square) + Squares / 2, y1 = Mathf.FloorToInt((mid.y + half.y) / Square) + Squares / 2;
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(Squares - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(Squares - 1, x1); x++)
                        (lists[y * Squares + x] ??= new List<int>()).Add(i);
            }
            return Array.ConvertAll(lists, l => l == null ? nothing : l.ToArray());
        }

        public static float Line(int i) => Pitch * i - Edge;
        public static Vector2 Crossing(int column, int row) => new Vector2(Line(column), Line(row));
        public static Vector2 Block(int column, int row) => new Vector2(Line(column) + Pitch / 2f, Line(row) + Pitch / 2f);
        public static Ward At(int column, int row) => Wards[row * Wide + column];

        /// <summary>Is there a street from this crossing to the next one east / north?</summary>
        public static bool RoadEast(int column, int row) => column < Wide;
        public static bool RoadNorth(int column, int row) => row < Wide && !(column == 3 && row == 2);
        /// <summary>The street north of here goes over an open drawbridge.</summary>
        public static bool Jump(int column, int row) => row == 4 && (column == JumpA || column == JumpB);

        // The same numbers every time and everywhere: this is what makes one house different from the next.
        public static float Chance(int a, int b)
        {
            uint h = (uint)a * 374761393u + (uint)b * 668265263u + 1274126177u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777216f;
        }

        static City()
        {
            var built = new List<Box>();
            var walls = new List<Box>();
            var posts = new List<Post>();
            var props = new List<Prop>();
            var ramps = new List<Ramp>();
            var sites = new List<Site>();

            for (int row = 0; row < Wide; row++)
                for (int column = 0; column < Wide; column++)
                {
                    int id = row * Wide + column;
                    Wards[id] = Read(map[Wide - 1 - row][column]);
                    Lay(Wards[id], column, row, id, built, walls, posts, props, ramps, sites);
                }
            Around(walls, ramps);
            Sites = Order(sites);
            Exits = new[]
            {
                Leave("TUNNEL", new Vector2(-Edge, 0f), Vector2.left),
                Leave("HARBOUR BRIDGE", new Vector2(Edge, Line(5)), Vector2.right),
                Leave("HIGHWAY", new Vector2(Line(4), -Edge), Vector2.down),
            };
            foreach (var e in Exits) // what runs along both sides of the way out, and the end of the world
            {
                var side = new Vector2(Mathf.Abs(e.Way.y), Mathf.Abs(e.Way.x));
                for (int s = -1; s <= 1; s += 2)
                    walls.Add(Solid(e.At + e.Way * 7f + side * (s * 9.5f), new Vector2(Mathf.Abs(e.Way.x), Mathf.Abs(e.Way.y)) * 32f + side * 0.5f, 1f));
                walls.Add(Solid(e.At + e.Way * 40f, side * 12f + new Vector2(Mathf.Abs(e.Way.x), Mathf.Abs(e.Way.y)), 3f));
            }

            Buildings = built.ToArray(); Walls = walls.ToArray(); Posts = posts.ToArray(); Ramps = ramps.ToArray();
            // Nothing stands where somebody has to get through.
            props.RemoveAll(p => { foreach (var s in Sites) if ((s.At - p.At).sqrMagnitude < 49f) return true; foreach (var b in built) if (b.Holds(p.At)) return true; return false; });
            Props = props.ToArray();
            Solids = new Box[Buildings.Length + Walls.Length];
            Buildings.CopyTo(Solids, 0); Walls.CopyTo(Solids, Buildings.Length);
            solidsNear = Sort(Solids.Length, i => (Solids[i].Mid, Solids[i].Half));
            postsNear = Sort(Posts.Length, i => (Posts[i].At, Vector2.one * Posts[i].Radius));
            propsNear = Sort(Props.Length, i => (Props[i].At, Vector2.zero));
        }

        static Ward Read(char c)
        {
            switch (c)
            {
                case 'H': return Ward.AlleyEast;
                case 'V': return Ward.AlleyNorth;
                case 'X': return Ward.Cross;
                case 'b': return Ward.Bank;
                case 'j': return Ward.Jeweller;
                case 'c': return Ward.Casino;
                case 'm': return Ward.Museum;
                case 'a': return Ward.Depot;
                case 'u': return Ward.Auction;
                case 'd': return Ward.Docks;
                case 'q': return Ward.Quay;
                case 'l': return Ward.Lot;
                case 'p': return Ward.Park;
                case 'M': return Ward.Market;
                case 'g': return Ward.Gas;
                case 's': return Ward.Police;
                case 'w': return Ward.Works;
                case 'n': return Ward.Diner;
                default: return Ward.Tower;
            }
        }

        static Box Solid(Vector2 mid, Vector2 half, float tall) => new Box { Mid = mid, Half = half, Tall = tall, Look = -1 };

        static Exit Leave(string name, Vector2 crossing, Vector2 way)
        {
            var side = new Vector2(Mathf.Abs(way.y), Mathf.Abs(way.x));
            return new Exit { Name = name, Way = way, At = crossing + way * 36f, Gate = Solid(crossing + way * 14f, side * 9f + (Vector2.one - side) * 0.5f, 1.2f) };
        }

        static Site[] Order(List<Site> all)
        {
            string[] order = { "BANK", "JEWELLER", "CASINO", "MUSEUM", "DEPOT", "AUCTION HOUSE" };
            var sorted = new Site[order.Length];
            foreach (var s in all) sorted[Array.IndexOf(order, s.Name)] = s;
            return sorted;
        }

        // ---------------------------------------------------------------- the blocks

        static void Lay(Ward ward, int column, int row, int id, List<Box> built, List<Box> walls, List<Post> posts, List<Prop> props, List<Ramp> ramps, List<Site> sites)
        {
            Vector2 mid = Block(column, row);
            void House(float x, float y, float hx, float hy, float tall, int look = 0, int face = 2) => built.Add(new Box { Mid = mid + new Vector2(x, y), Half = new Vector2(hx, hy), Tall = tall, Look = look, Face = face });
            void Put(Thing what, float x, float y, float yaw = 0f) => props.Add(new Prop { What = what, At = mid + new Vector2(x, y), Yaw = yaw });
            void Stand(float x, float y, float radius, int look) => posts.Add(new Post { At = mid + new Vector2(x, y), Radius = radius, Look = look });
            float Odd(int n) => Chance(id + 1, n);
            float middle = Mathf.Clamp01(1.25f - mid.magnitude / 230f); // it gets taller towards the middle of town
            void Home(int n, float x, float y, float hx, float hy, int face)
            {
                int look = Mathf.Min(5, Mathf.FloorToInt(Mathf.Pow(Odd(20 + n), 0.75f + 0.9f * middle) * 6f));
                House(x, y, hx, hy, HouseTall[look] * Mathf.Lerp(1f, 1.18f, Odd(n)), look, face);
            }
            const float side = (Built - Alley) / 2f, off = Alley + (Built - Alley) / 2f;

            switch (ward)
            {
                case Ward.Tower:
                    House(0f, 0f, Built, Built, 4.6f + 3.5f * (9 + Mathf.Floor(Odd(1) * 6f)), 9, 2);
                    break;
                case Ward.AlleyEast: // two rows of three, back to back over an alley that runs east
                    for (int i = 0; i < 6; i++) Home(i, (i % 3 - 1) * Built * 2f / 3f, i < 3 ? -off : off, Built / 3f, side, i < 3 ? 2 : 0);
                    Alleyway(Vector2.right);
                    break;
                case Ward.AlleyNorth:
                    for (int i = 0; i < 6; i++) Home(i, i < 3 ? -off : off, (i % 3 - 1) * Built * 2f / 3f, side, Built / 3f, i < 3 ? 3 : 1);
                    Alleyway(Vector2.up);
                    break;
                case Ward.Cross:
                    for (int i = 0; i < 4; i++) Home(i, i % 2 == 0 ? -off : off, i < 2 ? -off : off, side, side, i < 2 ? 2 : 0);
                    Alleyway(Vector2.right); Alleyway(Vector2.up);
                    break;
                case Ward.Bank: Robbed("BANK", 2, 16f, 10); break;
                case Ward.Jeweller: Robbed("JEWELLER", 2, 12f, 11); break;
                case Ward.Casino: Robbed("CASINO", 0, 19f, 12); break;
                case Ward.Museum: Robbed("MUSEUM", 2, 14f, 13); break;
                case Ward.Depot: Robbed("DEPOT", 0, 9f, 14); break;
                case Ward.Auction: Robbed("AUCTION HOUSE", 2, 15f, 15); break;
                case Ward.Docks: // rows of containers with ways through, and the feet of the crane
                    for (int i = 0; i < 9; i++)
                    {
                        if (i == 4) continue;
                        House((i % 3 - 1) * 16f, (i / 3 - 1) * 15f, 6.1f, 1.25f, Odd(i) < 0.45f ? 5.2f : 2.6f, 30, 2);
                    }
                    for (int i = 0; i < 4; i++) Stand(i % 2 == 0 ? -7f : 7f, i < 2 ? -4.5f : 4.5f, 0.5f, 4);
                    for (int i = 0; i < 6; i++) Put(Thing.Crates, -20f + 8f * i, i % 2 == 0 ? 8.5f : -8f, 30f * i);
                    break;
                case Ward.Quay: Quay(); break;
                case Ward.Lot: // rows of parked cars with room between
                    for (int i = 0; i < 12; i++)
                    {
                        if (Odd(i) < 0.3f) continue;
                        walls.Add(new Box { Mid = mid + new Vector2(-17.5f + 7f * (i % 6), i < 6 ? -9f : 9f), Half = new Vector2(1f, 2.2f), Tall = 1.4f, Look = 40 + Mathf.FloorToInt(Odd(40 + i) * 5f), Face = Odd(60 + i) < 0.5f ? 0 : 2 });
                    }
                    House(-19f, 19.5f, 3f, 2f, 3f, 31, 2);
                    for (int i = 0; i < 4; i++) Put(Thing.Meter, -13f + 9f * i, -21.5f);
                    for (int i = 0; i < 3; i++) Put(Thing.Cone, 14f + 2.5f * i, 19f - i);
                    break;
                case Ward.Park: Park(column == 2 ? -1 : 1); break;
                case Ward.Market: // stalls to drive through
                    for (int i = 0; i < 15; i++)
                    {
                        float x = -18f + 9f * (i % 5), y = -14f + 14f * (i / 5);
                        Put(Odd(i) < 0.6f ? Thing.Fruit : Thing.Crates, x + (Odd(i + 30) - 0.5f) * 2f, y, Odd(i + 60) < 0.5f ? 0f : 180f);
                        if (Odd(i + 90) < 0.6f) Put(Thing.Table, x + 3.5f, y + 5f, 360f * Odd(i));
                    }
                    House(20f, 14f, 3f, 8f, 4f, 32, 3);
                    break;
                case Ward.Gas:
                    House(-11f, 14f, 12f, 7f, 4.6f, 20, 2);
                    for (int i = 0; i < 4; i++) Stand(i % 2 == 0 ? 3f : 13f, i < 2 ? -11f : -3f, 0.45f, 4);
                    House(8f, -11f, 1.6f, 0.5f, 2f, 33, 2); House(8f, -3f, 1.6f, 0.5f, 2f, 33, 2);
                    Put(Thing.Bin, 3f, 7f); Put(Thing.Crates, 5f, 14f); Put(Thing.Phone, -21f, 4f);
                    break;
                case Ward.Police:
                    House(3f, 9f, 20f, 12f, 11f, 21, 2);
                    for (int i = 0; i < 5; i++) if (i != 2) walls.Add(new Box { Mid = mid + new Vector2(-14f + 7f * i, -13f), Half = new Vector2(1f, 2.2f), Tall = 1.4f, Look = 45, Face = 2 });
                    break;
                case Ward.Works: // a shell of a building to drive through, and a way to jump out of it
                    for (int i = 0; i < 9; i++) if (i != 4) Stand((i % 3 - 1) * 13f + 4f, (i / 3 - 1) * 13f + 3f, 0.6f, 4);
                    ramps.Add(new Ramp { Mid = mid + new Vector2(-17f, 2f), Half = new Vector2(3.4f, 6f), High = 1.9f, Way = 0 });
                    for (int i = 0; i < 6; i++) Put(Thing.Barrier, -21f + 8.4f * i, -21f);
                    for (int i = 0; i < 5; i++) Put(Thing.Cone, -9f + 1.4f * i, 20f);
                    Put(Thing.Crates, 4f, 3f); Put(Thing.Crates, 10f, -4f, 40f); Put(Thing.Dumpster, 18f, 18f);
                    break;
                case Ward.Diner:
                    House(9f, 11f, 12f, 7f, 5f, 22, 2);
                    for (int i = 0; i < 4; i++) if (Odd(i) < 0.8f) walls.Add(new Box { Mid = mid + new Vector2(-19f, -14f + 7f * i), Half = new Vector2(2.2f, 1f), Tall = 1.4f, Look = 40 + Mathf.FloorToInt(Odd(40 + i) * 5f), Face = 1 });
                    for (int i = 0; i < 4; i++) Put(Thing.Table, -1f + 6f * i, 0f, 45f * i);
                    Put(Thing.Phone, -7f, 6f); Put(Thing.Dumpster, 16f, 21f);
                    break;
            }

            // The pavement all round: lamps on every side, and whatever else a street has.
            if (ward != Ward.Quay)
                for (int s = 0; s < 4; s++)
                {
                    if (ward == Ward.Park && s == (column == 2 ? 1 : 3)) continue;
                    Vector2 outward = Ways[s], along = new Vector2(outward.y, -outward.x);
                    float kerb = Half - 0.8f, yaw = 90f * s;
                    void Kerb(Thing what, float u, float back = 0f) { var p = outward * (kerb - back) + along * u; Put(what, p.x, p.y, yaw); }
                    Kerb(Thing.Lamp, -14f); Kerb(Thing.Lamp, 14f);
                    if (s % 2 == 0) Kerb(Thing.Signal, 24.2f);
                    for (int i = 0; i < 3; i++)
                    {
                        float u = (i - 1) * 9f + (Odd(s * 10 + i) - 0.5f) * 4f, pick = Odd(s * 10 + i + 100);
                        if (pick < 0.12f) Kerb(Thing.Hydrant, u);
                        else if (pick < 0.27f) Kerb(Thing.Bin, u);
                        else if (pick < 0.36f) Kerb(Thing.Mailbox, u);
                        else if (pick < 0.45f && i == 1) Kerb(Thing.BusStop, u, 0.4f);
                        else if (pick < 0.52f && i == 1) Kerb(Thing.Kiosk, u, 0.8f);
                        else if (pick < 0.60f) Kerb(Thing.Meter, u);
                    }
                }

            void Alleyway(Vector2 way)
            {
                var across = new Vector2(way.y, way.x);
                for (int i = 0; i < 3; i++)
                {
                    float u = -15f + 15f * i + (Odd(70 + i) - 0.5f) * 5f;
                    if (ward == Ward.Cross && Mathf.Abs(u) < 7f) continue;
                    var p = way * u + across * ((Odd(80 + i) < 0.5f ? -1f : 1f) * (Alley - 1.3f));
                    float turn = way.x > 0f ? 0f : 90f, pick = Odd(75 + i);
                    Put(pick < 0.5f ? Thing.Dumpster : pick < 0.8f ? Thing.Crates : Thing.Bin, p.x, p.y, turn);
                }
            }

            // Its front stands back from the street, and the ring is in the space before it.
            void Robbed(string name, int face, float tall, int look)
            {
                Vector2 front = Ways[face];
                Vector2 back = -front * (Forecourt / 2f);
                House(back.x, back.y, Built, Built - Forecourt / 2f, tall, look, face);
                var ring = front * (Built - Forecourt / 2f + 1.5f);
                sites.Add(new Site { Name = name, At = mid + ring, Block = id });
                for (int i = -1; i <= 1; i += 2) Put(Thing.Bench, i * 17f, front.y * (Built - Forecourt + 2f), face == 2 ? 180f : 0f);
            }

            // Both banks of the canal: trees, benches and lamps. The water is fenced off, except where the bridge is up.
            void Quay()
            {
                for (int bank = -1; bank <= 1; bank += 2)
                {
                    float rail = bank * 10.25f;
                    float from = Line(column) + (IsJump(column) ? 7.2f : 9.25f), to = Line(column + 1) - (IsJump(column + 1) ? 7.2f : 9.25f);
                    walls.Add(Solid(new Vector2((from + to) / 2f, mid.y + rail), new Vector2((to - from) / 2f, 0.25f), 1f));
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -19.5f + 13f * i;
                        Stand(x, bank * 15.4f, 0.4f, 0);
                        if (i < 3) Put(i == 1 ? Thing.Bench : Thing.Lamp, x + 6.5f, bank * 12.4f, bank < 0 ? 0f : 180f);
                    }
                    Put(Thing.Lamp, -14f, bank * 26.2f, bank < 0 ? 180f : 0f); Put(Thing.Lamp, 14f, bank * 26.2f, bank < 0 ? 180f : 0f);
                    if (Odd(bank + 5) < 0.6f) Put(Thing.Kiosk, 6f, bank * 21f, bank < 0 ? 180f : 0f);
                }
            }

            // Two blocks in one: the fountain in the middle, paths, and trees with room to race between them.
            void Park(int half)
            {
                float middleX = -half * Pitch / 2f; // where the whole park has its middle
                if (half < 0) { Stand(middleX, 0f, 4.6f, 1); }
                for (int i = 0; i < 15; i++)
                {
                    float x = half * (8f + 12.5f * (i % 5)) + (Odd(i) - 0.5f) * 5f, y = -17.5f + 17.5f * (i / 5) + (Odd(i + 40) - 0.5f) * 5f;
                    if (Mathf.Abs(y) < 5f || Mathf.Abs(x) < 12f && Mathf.Abs(y) < 14f) continue; // the path straight through
                    Stand(middleX + x, y, 0.4f, 0);
                }
                Stand(middleX + half * 34f, half * 8.5f, 1.3f, 2);
                for (int i = 0; i < 3; i++) { Put(Thing.Bench, middleX + half * (14f + 14f * i), 5.4f, 180f); Put(Thing.Bench, middleX + half * (20f + 14f * i), -5.4f); Put(Thing.Lamp, middleX + half * (12f + 16f * i), -5.6f, 0f); Put(Thing.Lamp, middleX + half * (20f + 16f * i), 5.6f, 180f); }
            }
        }

        static bool IsJump(int column) => column == JumpA || column == JumpB;

        /// <summary>The edge of town, the bridges and the open drawbridges.</summary>
        static void Around(List<Box> walls, List<Ramp> ramps)
        {
            const float far = Rim, thick = 6f;
            // West and north there are more houses; the harbour is east and south.
            walls.Add(Solid(new Vector2(-far - thick, -(far + 9f) / 2f), new Vector2(thick, (far - 9f) / 2f), 20f));
            walls.Add(Solid(new Vector2(-far - thick, (far + 9f) / 2f), new Vector2(thick, (far - 9f) / 2f), 20f));
            walls.Add(Solid(new Vector2(0f, far + thick), new Vector2(far + 2f * thick, thick), 20f));
            float gate = Line(5), way = Line(4);
            walls.Add(Solid(new Vector2(far + 0.5f, (gate - 9f - far) / 2f), new Vector2(0.5f, (gate - 9f + far) / 2f), 1f));
            walls.Add(Solid(new Vector2(far + 0.5f, (gate + 9f + far) / 2f), new Vector2(0.5f, (far - gate - 9f) / 2f), 1f));
            walls.Add(Solid(new Vector2((way - 9f - far) / 2f, -far - 0.5f), new Vector2((way - 9f + far) / 2f, 0.5f), 1f));
            walls.Add(Solid(new Vector2((way + 9f + far) / 2f, -far - 0.5f), new Vector2((far - way - 9f) / 2f, 0.5f), 1f));

            float mid = (WaterLow + WaterHigh) / 2f, half = (WaterHigh - WaterLow) / 2f;
            for (int i = 0; i < Lines; i++)
            {
                float x = Line(i);
                if (!IsJump(i))
                {
                    for (int s = -1; s <= 1; s += 2) walls.Add(Solid(new Vector2(x + s * 9.25f, mid), new Vector2(0.25f, half + 0.5f), 1f));
                    continue;
                }
                float leaf = LeafLong / 2f, other = WaterLow + WaterHigh - LeafFrom;
                ramps.Add(new Ramp { Mid = new Vector2(x, LeafFrom + leaf), Half = new Vector2(Road, leaf), High = LeafHigh, Way = 0, Bridge = true });
                ramps.Add(new Ramp { Mid = new Vector2(x, other - leaf), Half = new Vector2(Road, leaf), High = LeafHigh, Way = 2, Bridge = true });
                for (int s = -1; s <= 1; s += 2)
                {
                    walls.Add(Solid(new Vector2(x + s * 7.2f, LeafFrom + leaf + 1f), new Vector2(0.2f, leaf + 1f), 3f));
                    walls.Add(Solid(new Vector2(x + s * 7.2f, other - leaf - 1f), new Vector2(0.2f, leaf + 1f), 3f));
                }
            }
            // Where the canal comes out from under the houses, and where it gets to the harbour.
            for (int s = -1; s <= 1; s += 2) walls.Add(Solid(new Vector2(-far + 1f, mid + s * (half + 0.25f)), new Vector2(3f, 0.25f), 1f));
            for (int s = -1; s <= 1; s += 2) walls.Add(Solid(new Vector2(far - 1f, mid + s * (half + 0.25f)), new Vector2(3f, 0.25f), 1f));
        }

        // ---------------------------------------------------------------- questions

        /// <summary>How high the ground is for a car. Kerbs don't count: see Kerb.</summary>
        public static float Ground(Vector2 p)
        {
            foreach (var r in Ramps)
            {
                Vector2 d = p - r.Mid;
                if (Mathf.Abs(d.x) > r.Half.x || Mathf.Abs(d.y) > r.Half.y) continue;
                Vector2 way = Ways[r.Way];
                float along = Vector2.Dot(d, way) / Vector2.Dot(r.Half, new Vector2(Mathf.Abs(way.x), Mathf.Abs(way.y)));
                return r.High * (along * 0.5f + 0.5f);
            }
            return OverWater(p) ? Deep : 0f;
        }

        public static bool OverWater(Vector2 p)
        {
            // Over the railing, from the top of a ramp: the harbour. The two ways out over it are bridges.
            if (p.y < -Rim - 1f) return Mathf.Abs(p.x - Line(4)) > 9f;
            if (p.x > Rim + 1f) return Mathf.Abs(p.y - Line(5)) > 9f;
            if (p.y <= WaterLow || p.y >= WaterHigh) return false;
            for (int i = 0; i < Lines; i++) if (!IsJump(i) && Mathf.Abs(p.x - Line(i)) < 9.5f) return false;
            return true;
        }

        /// <summary>The pavement is a hand higher than the street. Only for the picture.</summary>
        public static float Kerb(Vector2 p)
        {
            if (Mathf.Abs(p.x) > Rim || Mathf.Abs(p.y) > Rim) return 0f;
            return OnRoad(p) ? 0f : 0.14f;
        }

        public static bool OnRoad(Vector2 p)
        {
            float x = Mathf.Repeat(p.x + Edge + Pitch / 2f, Pitch) - Pitch / 2f, y = Mathf.Repeat(p.y + Edge + Pitch / 2f, Pitch) - Pitch / 2f;
            if (Mathf.Abs(y) < Road && Mathf.Abs(p.y) < Edge + Road) return true;
            return Mathf.Abs(x) < Road && !(Mathf.Abs(p.x) < Road && p.y > Line(2) + Road && p.y < Line(3) - Road);
        }

        /// <summary>The grass is slippery.</summary>
        public static bool OnGrass(Vector2 p) => p.x > Line(2) + Road + Walk && p.x < Line(4) - Road - Walk && p.y > Line(2) + Road + Walk && p.y < Line(3) - Road - Walk && Mathf.Abs(p.y - Line(2) - Pitch / 2f) > 4.5f;

        /// <summary>Is there nothing but air between the two?</summary>
        public static bool Clear(Vector2 a, Vector2 b, float room = 0f)
        {
            float x0 = (a.x < b.x ? a.x : b.x) - room, x1 = (a.x > b.x ? a.x : b.x) + room, y0 = (a.y < b.y ? a.y : b.y) - room, y1 = (a.y > b.y ? a.y : b.y) + room;
            for (int i = 0; i < Buildings.Length; i++)
            {
                ref var s = ref Buildings[i];
                if (s.Mid.x + s.Half.x < x0 || s.Mid.x - s.Half.x > x1 || s.Mid.y + s.Half.y < y0 || s.Mid.y - s.Half.y > y1 || s.Tall <= 2f) continue;
                if (Crosses(s, a, b, room)) return false;
            }
            return true;
        }

        public static bool Crosses(in Box s, Vector2 a, Vector2 b, float room)
        {
            float from = 0f, to = 1f;
            return Slab(a.x, b.x - a.x, s.Mid.x - s.Half.x - room, s.Mid.x + s.Half.x + room, ref from, ref to) && Slab(a.y, b.y - a.y, s.Mid.y - s.Half.y - room, s.Mid.y + s.Half.y + room, ref from, ref to);
        }

        static bool Slab(float at, float way, float low, float high, ref float from, ref float to)
        {
            if (way < 1e-5f && way > -1e-5f) return at > low && at < high;
            float x = (low - at) / way, y = (high - at) / way;
            if (x > y) { float z = x; x = y; y = z; }
            if (x > from) from = x;
            if (y < to) to = y;
            return from < to;
        }
    }
}
