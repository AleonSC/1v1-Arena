using System.Collections.Generic;
using UnityEngine;

namespace Cursed.Sim
{
    public enum Place { Library, Dining, Kitchen, Parlour, Hall, Gallery, Nursery, Foyer, Bedroom }

    /// <summary>Things that stand about. CurseHouse knows what each looks like.</summary>
    public enum Thing
    {
        Shelf, Desk, Armchair, DiningTable, Sideboard, Cabinet, Counter, Stove, KitchenTable, Larder, TvStand, OldSet, Sofa, Piano, SideTable, Stairs,
        Console, Sheeted, Covered, Crib, SmallBed, Horse, Chest, Dollhouse, RoundTable, CoatStand, Bench, FourPoster, Wardrobe, Dresser, Nightstand,
    }

    /// <summary>One of them. Half and High are its own, before it's turned. Its back is to the north, and Turn is in quarter turns to the right.</summary>
    public struct Piece
    {
        public Thing Kind;
        public Vector2 At, Half;
        public float High;
        public int Turn;
        public bool Round;
    }

    /// <summary>Something solid that stands on the floor: a box, or a cylinder with radius Half.x.</summary>
    public struct Solid { public Vector2 At, Half; public float High; public bool Round; }

    public struct Room { public Vector2 Min, Max; public Vector2 Middle => (Min + Max) / 2f; }

    /// <summary>A doorway. Across: people go through it along x.</summary>
    public struct Doorway { public Vector2 At; public bool Across; public Place A, B; }

    public enum LampKind { Television, NightLight }
    /// <summary>Whatever is left on at night. At: where its light comes from. Foot and Yaw: where the thing itself is, and the way it faces.</summary>
    public struct Lamp { public Vector3 At, Foot; public float Yaw; public LampKind Kind; public Place Room; }

    /// <summary>
    /// The map: nine rooms on one floor, every one with at least two doors, so there is always a way round. x runs east,
    /// y (z in the picture) north, in metres.
    /// </summary>
    public static class House
    {
        public const float East = 14f, North = 10f, Tall = 3.3f, WallHalf = 0.12f, DoorHalf = 0.75f, DoorTall = 2.3f;

        public static readonly Room[] Rooms =
        {
            R(-14f, 3.5f, -4f, 10f), R(-4f, 3.5f, 6f, 10f), R(6f, 3.5f, 14f, 10f),
            R(-14f, -3.5f, -6f, 3.5f), R(-6f, -3.5f, 5.5f, 3.5f), R(5.5f, -3.5f, 14f, 3.5f),
            R(-14f, -10f, -5f, -3.5f), R(-5f, -10f, 4f, -3.5f), R(4f, -10f, 14f, -3.5f),
        };

        public static readonly Doorway[] Doors =
        {
            D(-4f, 7.5f, true, Place.Library, Place.Dining), D(6f, 6f, true, Place.Dining, Place.Kitchen),
            D(-11f, 3.5f, false, Place.Parlour, Place.Library), D(11f, 3.5f, false, Place.Gallery, Place.Kitchen),
            D(-8.5f, -3.5f, false, Place.Nursery, Place.Parlour), D(9.5f, -3.5f, false, Place.Bedroom, Place.Gallery),
            D(-5f, -7f, true, Place.Nursery, Place.Foyer), D(4f, -6f, true, Place.Foyer, Place.Bedroom),
            D(1.5f, 3.5f, false, Place.Hall, Place.Dining), D(-5f, 3.5f, false, Place.Hall, Place.Library),
            D(-6f, 1f, true, Place.Parlour, Place.Hall), D(5.5f, -1f, true, Place.Hall, Place.Gallery),
            D(-1f, -3.5f, false, Place.Foyer, Place.Hall),
        };

        public static readonly Lamp[] Lamps =
        {
            Tv(-13.35f, 0.42f, 0f, 90f, 0.6f, 0.2f, Place.Parlour), Tv(-5.25f, 0f, -2.85f, 42f, 0.67f, 0.36f, Place.Hall), Tv(13.5f, 0.86f, -8.4f, 270f, 0.55f, 0.26f, Place.Bedroom),
            Plug(-9.6f, 0.42f, 9.88f, 180f, Place.Library), Plug(4.6f, 0.42f, 9.88f, 180f, Place.Dining), Plug(6.12f, 0.95f, 8.6f, 90f, Place.Kitchen),
            Plug(-6.12f, 0.42f, -2.2f, 270f, Place.Parlour), Plug(-5.88f, 1.15f, 2.35f, 90f, Place.Hall), Plug(5.38f, 0.42f, 1.9f, 270f, Place.Hall),
            Plug(13.88f, 0.42f, 1.4f, 270f, Place.Gallery), Plug(-13.88f, 0.42f, -6.4f, 90f, Place.Nursery), Plug(3.88f, 0.42f, -7.6f, 270f, Place.Foyer), Plug(4.12f, 0.42f, -8.4f, 90f, Place.Bedroom),
        };

        /// <summary>The clock on the wall of the hall.</summary>
        public static readonly Vector3 Clock = new Vector3(-3.4f, 2.05f, -3.38f);

        /// <summary>Windows in the outer walls: where along the wall, and which wall (0 north, 1 east, 2 south, 3 west).</summary>
        public static readonly (int Wall, float Along)[] Windows =
        {
            (0, -11f), (0, -8.2f), (0, -1.2f), (0, 3.2f), (0, 9f), (0, 11.6f), (1, 2.2f), (1, -1.6f), (1, 5.7f), (2, -11.6f), (2, 9.4f), (2, -3f), (2, 2.1f), (3, 8.2f), (3, 2.3f), (3, -2.4f), (3, -8.7f),
        };
        public const float WindowHalf = 0.55f, WindowLow = 0.95f, WindowHigh = 2.55f;

        public static readonly Piece[] Pieces =
        {
            // The library.
            P(Thing.Shelf, -10.6f, 7.2f, 1), P(Thing.Shelf, -8.2f, 7.2f, 1), P(Thing.Shelf, -13.66f, 6.1f, 3),
            P(Thing.Desk, -6.1f, 9.2f, 0), P(Thing.Armchair, -13.0f, 9.2f, 3),
            // The dining room.
            P(Thing.DiningTable, 1f, 7f, 0), P(Thing.Sideboard, 1f, 9.6f, 0), P(Thing.Cabinet, -3.62f, 4.7f, 3), P(Thing.Cabinet, 5.62f, 8.6f, 1),
            // The kitchen.
            P(Thing.Counter, 10.4f, 9.55f, 0), P(Thing.Stove, 13.5f, 7.3f, 1), P(Thing.KitchenTable, 10f, 6.9f, 0), P(Thing.Larder, 13.62f, 4.6f, 1),
            // The parlour.
            P(Thing.TvStand, -13.35f, 0f, 3), P(Thing.Sofa, -10.4f, 0f, 1), P(Thing.Piano, -12f, -3.1f, 2), P(Thing.SideTable, -6.45f, 2.9f, 0),
            // The hall.
            P(Thing.Stairs, 0.7f, 0f, 0), P(Thing.OldSet, -5.25f, -2.85f, 0), P(Thing.Console, 3.3f, -3.2f, 2),
            // The gallery: everything is under dust sheets.
            P(Thing.Covered, 9.9f, 0.1f, 0), P(Thing.Sheeted, 7f, 2.6f, 0), P(Thing.Sheeted, 13.1f, 2.7f, 1), P(Thing.Sheeted, 13.1f, -2.6f, 3), P(Thing.Sheeted, 7.2f, -2.6f, 2), P(Thing.Bench, 13.6f, 0.2f, 1),
            // The nursery.
            P(Thing.Crib, -10f, -6.9f, 0), P(Thing.SmallBed, -13.2f, -8.8f, 2), P(Thing.Horse, -6.6f, -4.8f, 1), P(Thing.Chest, -7.2f, -9.55f, 2), P(Thing.Dollhouse, -10.4f, -9.5f, 2),
            // The foyer.
            P(Thing.RoundTable, -0.5f, -6.8f, 0), P(Thing.CoatStand, -4.4f, -9.4f, 0), P(Thing.Bench, 3.62f, -8.4f, 1),
            // The bedroom.
            P(Thing.FourPoster, 9.4f, -7.4f, 2), P(Thing.Wardrobe, 13.5f, -4.75f, 1), P(Thing.Dresser, 13.55f, -8.4f, 1), P(Thing.Nightstand, 7.35f, -9.45f, 2),
        };

        public static readonly Solid[] Walls, Solids;

        static Room R(float x0, float y0, float x1, float y1) => new Room { Min = new Vector2(x0, y0), Max = new Vector2(x1, y1) };
        static Doorway D(float x, float y, bool across, Place a, Place b) => new Doorway { At = new Vector2(x, y), Across = across, A = a, B = b };
        /// <summary>A television, whose light comes from a spot `ahead` metres before it and `up` from its foot.</summary>
        static Lamp Tv(float x, float y, float z, float yaw, float ahead, float up, Place room) => L(LampKind.Television, new Vector3(x, y, z), yaw, ahead, up, room);
        /// <summary>A night-light in a socket.</summary>
        static Lamp Plug(float x, float y, float z, float yaw, Place room) => L(LampKind.NightLight, new Vector3(x, y, z), yaw, 0.1f, 0f, room);
        static Lamp L(LampKind kind, Vector3 foot, float yaw, float ahead, float up, Place room) =>
            new Lamp { Kind = kind, Foot = foot, Yaw = yaw, Room = room, At = foot + new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * ahead, up, Mathf.Cos(yaw * Mathf.Deg2Rad) * ahead) };

        static Piece P(Thing kind, float x, float y, int turn)
        {
            var p = new Piece { Kind = kind, At = new Vector2(x, y), Turn = turn };
            (float w, float d, float high, bool round) = kind switch
            {
                Thing.Shelf => (1.3f, 0.24f, 2.35f, false), Thing.Desk => (0.75f, 0.38f, 0.8f, false), Thing.Armchair => (0.45f, 0.45f, 1.05f, false),
                Thing.DiningTable => (2.2f, 0.95f, 0.8f, false), Thing.Sideboard => (1.1f, 0.26f, 0.95f, false), Thing.Cabinet => (0.7f, 0.25f, 2.1f, false),
                Thing.Counter => (3.1f, 0.33f, 0.92f, false), Thing.Stove => (0.55f, 0.38f, 1f, false), Thing.KitchenTable => (1.1f, 0.55f, 0.85f, false), Thing.Larder => (0.75f, 0.26f, 2.1f, false),
                Thing.TvStand => (0.55f, 0.26f, 0.94f, false), Thing.OldSet => (0.36f, 0.36f, 0.54f, true), Thing.Sofa => (1.05f, 0.45f, 0.95f, false), Thing.Piano => (0.78f, 0.34f, 1.3f, false), Thing.SideTable => (0.3f, 0.3f, 0.7f, true),
                Thing.Stairs => (1.9f, 0.85f, Tall, false), Thing.Console => (0.65f, 0.2f, 0.85f, false),
                Thing.Sheeted => (0.36f, 0.36f, 2.05f, true), Thing.Covered => (1.1f, 0.45f, 1.1f, false),
                Thing.Crib => (0.72f, 0.42f, 1f, false), Thing.SmallBed => (0.5f, 0.95f, 0.6f, false), Thing.Horse => (0.2f, 0.5f, 0.9f, false), Thing.Chest => (0.5f, 0.28f, 0.55f, false), Thing.Dollhouse => (0.5f, 0.28f, 1.15f, false),
                Thing.RoundTable => (0.62f, 0.62f, 0.8f, true), Thing.CoatStand => (0.2f, 0.2f, 1.85f, true), Thing.Bench => (0.65f, 0.2f, 0.48f, false),
                Thing.FourPoster => (1f, 1.1f, 0.75f, false), Thing.Wardrobe => (0.75f, 0.33f, 2.2f, false), Thing.Dresser => (0.7f, 0.26f, 0.85f, false),
                _ => (0.28f, 0.24f, 0.65f, false),
            };
            p.Half = new Vector2(w, d); p.High = high; p.Round = round;
            return p;
        }

        static House()
        {
            var walls = new List<Solid>();
            foreach (var r in Rooms)
            {
                // Each inner wall once: the ones to the south and west of a room, and the outside.
                Wall(walls, r.Min, new Vector2(r.Max.x, r.Min.y));
                Wall(walls, r.Min, new Vector2(r.Min.x, r.Max.y));
            }
            Wall(walls, new Vector2(-East, North), new Vector2(East, North));
            Wall(walls, new Vector2(East, -North), new Vector2(East, North));
            Walls = walls.ToArray();

            Solids = new Solid[Pieces.Length];
            for (int i = 0; i < Solids.Length; i++)
            {
                var p = Pieces[i];
                Solids[i] = new Solid { At = p.At, Half = p.Turn % 2 == 0 ? p.Half : new Vector2(p.Half.y, p.Half.x), High = p.High, Round = p.Round };
            }
        }

        /// <summary>A wall from a to b, with gaps for the doors in it.</summary>
        static void Wall(List<Solid> all, Vector2 a, Vector2 b)
        {
            bool x = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
            float from = x ? a.x : a.y, to = x ? b.x : b.y, line = x ? a.y : a.x;
            var gaps = new List<float>();
            foreach (var d in Doors)
                if (d.Across != x && Mathf.Abs((x ? d.At.y : d.At.x) - line) < 0.01f && (x ? d.At.x : d.At.y) > from && (x ? d.At.x : d.At.y) < to) gaps.Add(x ? d.At.x : d.At.y);
            gaps.Sort();
            float start = from - WallHalf;
            for (int i = 0; i <= gaps.Count; i++)
            {
                float end = i < gaps.Count ? gaps[i] - DoorHalf : to + WallHalf, mid = (start + end) / 2f, half = (end - start) / 2f;
                all.Add(new Solid { At = x ? new Vector2(mid, line) : new Vector2(line, mid), Half = x ? new Vector2(half, WallHalf) : new Vector2(WallHalf, half), High = Tall });
                if (i < gaps.Count) start = gaps[i] + DoorHalf;
            }
        }

        public static int RoomAt(Vector2 p)
        {
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i < Rooms.Length; i++)
            {
                var r = Rooms[i];
                float off = Mathf.Max(Mathf.Max(r.Min.x - p.x, p.x - r.Max.x), Mathf.Max(r.Min.y - p.y, p.y - r.Max.y));
                if (off < near) { near = off; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- bumping into things

        /// <summary>A door blocks the way from here on.</summary>
        public static bool Blocks(float shut) => shut > 0.5f;

        static Solid Leaf(int door) => new Solid { At = Doors[door].At, Half = Doors[door].Across ? new Vector2(0.05f, DoorHalf) : new Vector2(DoorHalf, 0.05f), High = DoorTall };

        /// <summary>Moves someone who stands in something out of it. shut: how far each door is closed, or null to ignore them.</summary>
        public static Vector2 Settle(Vector2 p, float radius, float[] shut)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                bool clear = true;
                foreach (var s in Walls) clear &= !Push(ref p, radius, s);
                foreach (var s in Solids) clear &= !Push(ref p, radius, s);
                if (shut != null) for (int i = 0; i < Doors.Length; i++) if (Blocks(shut[i])) clear &= !Push(ref p, radius, Leaf(i));
                if (clear) break;
            }
            return p;
        }

        static bool Push(ref Vector2 p, float radius, in Solid s)
        {
            var d = p - s.At;
            if (s.Round)
            {
                float reach = radius + s.Half.x, far = d.sqrMagnitude;
                if (far >= reach * reach) return false;
                p = s.At + (far > 1e-6f ? d / Mathf.Sqrt(far) : Vector2.up) * reach;
                return true;
            }
            var near = new Vector2(Mathf.Clamp(d.x, -s.Half.x, s.Half.x), Mathf.Clamp(d.y, -s.Half.y, s.Half.y));
            var off = d - near;
            float gap = off.sqrMagnitude;
            if (gap >= radius * radius) return false;
            if (gap > 1e-8f) { p = s.At + near + off / Mathf.Sqrt(gap) * radius; return true; }
            // Its middle is inside: out through the nearest side.
            float x = s.Half.x - Mathf.Abs(d.x), y = s.Half.y - Mathf.Abs(d.y);
            if (x < y) p.x = s.At.x + Mathf.Sign(d.x) * (s.Half.x + radius); else p.y = s.At.y + Mathf.Sign(d.y) * (s.Half.y + radius);
            return true;
        }

        // ---------------------------------------------------------------- seeing

        /// <summary>Whether someone at a can see someone at b. Shut doors are in the way, furniture lower than `eye` isn't.</summary>
        public static bool Sees(Vector2 a, Vector2 b, float[] shut, float eye = 1.4f)
        {
            foreach (var s in Walls) if (Meet(s, a, b - a) < 1f) return false;
            foreach (var s in Solids) if (s.High > eye && Meet(s, a, b - a) < 1f) return false;
            if (shut != null) for (int i = 0; i < Doors.Length; i++) if (Blocks(shut[i]) && Meet(Leaf(i), a, b - a) < 1f) return false;
            return true;
        }

        /// <summary>How far along a + d (0 to 1) something is met, seen from above, or 1 if it isn't.</summary>
        public static float Meet(in Solid s, Vector2 a, Vector2 d) => Meet(s, a, d, out _);

        /// <summary>out leave: how far along it's left again.</summary>
        public static float Meet(in Solid s, Vector2 a, Vector2 d, out float leave)
        {
            float from = 0f, to = 1f;
            leave = 1f;
            var p = a - s.At;
            if (s.Round)
            {
                float k = d.sqrMagnitude, m = Vector2.Dot(p, d), c = p.sqrMagnitude - s.Half.x * s.Half.x, inside = m * m - k * c;
                if (k < 1e-8f) return c > 0f ? 1f : 0f;
                if (inside <= 0f) return 1f;
                float root = Mathf.Sqrt(inside);
                from = Mathf.Max(from, (-m - root) / k); to = Mathf.Min(to, (-m + root) / k);
            }
            else if (!Slab(p.x, d.x, s.Half.x, ref from, ref to) || !Slab(p.y, d.y, s.Half.y, ref from, ref to)) return 1f;
            if (from >= to) return 1f;
            leave = to;
            return from;
        }

        static bool Slab(float a, float d, float half, ref float from, ref float to)
        {
            if (Mathf.Abs(d) < 1e-7f) return Mathf.Abs(a) < half;
            float t0 = (-half - a) / d, t1 = (half - a) / d;
            from = Mathf.Max(from, Mathf.Min(t0, t1)); to = Mathf.Min(to, Mathf.Max(t0, t1));
            return from < to;
        }
    }

    /// <summary>
    /// The floor as a grid, for finding the way about. Measure() fills a map of walking distances from a point;
    /// Next() reads the way back to it out of that map.
    /// </summary>
    public sealed class Paths
    {
        public const float Cell = 0.4f, Room = 0.42f, Far = 1e6f;
        public const int Wide = 70, Deep = 50, Cells = Wide * Deep;

        static readonly bool[] open = new bool[Cells];
        /// <summary>The door whose opening this cell is in, or -1.</summary>
        static readonly sbyte[] doorway = new sbyte[Cells];
        public static readonly List<int> Floor = new List<int>();

        static Paths()
        {
            for (int i = 0; i < Cells; i++)
            {
                var p = Point(i);
                open[i] = (House.Settle(p, Room, null) - p).sqrMagnitude < 1e-6f;
                if (open[i]) Floor.Add(i);
                doorway[i] = -1;
                for (int d = 0; d < House.Doors.Length; d++)
                {
                    var off = p - House.Doors[d].At;
                    if (House.Doors[d].Across) off = new Vector2(off.y, off.x);
                    if (Mathf.Abs(off.x) < House.DoorHalf && Mathf.Abs(off.y) < Cell * 0.51f) doorway[i] = (sbyte)d;
                }
            }
            // Not the gaps behind the furniture that nobody can get to.
            var all = new Paths();
            all.Measure(House.Doors[0].At);
            foreach (int c in Floor) open[c] = all.Map[c] < Far;
            Floor.RemoveAll(c => !open[c]);
        }

        public static Vector2 Point(int cell) => new Vector2((cell % Wide + 0.5f) * Cell - House.East, (cell / Wide + 0.5f) * Cell - House.North);

        /// <summary>The nearest open cell.</summary>
        public static int At(Vector2 p)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt((p.x + House.East) / Cell), 0, Wide - 1), cy = Mathf.Clamp(Mathf.FloorToInt((p.y + House.North) / Cell), 0, Deep - 1);
            if (open[cx + cy * Wide]) return cx + cy * Wide;
            int best = Floor[0];
            float bestGap = float.MaxValue;
            for (int ring = 1; ring < 7; ring++)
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

        readonly int[] heap = new int[Cells * 4];
        readonly float[] keys = new float[Cells * 4];
        int count;
        public readonly float[] Map = new float[Cells];

        void Add(int cell, float key)
        {
            int i = count++;
            while (i > 0 && keys[(i - 1) / 2] > key) { heap[i] = heap[(i - 1) / 2]; keys[i] = keys[(i - 1) / 2]; i = (i - 1) / 2; }
            heap[i] = cell; keys[i] = key;
        }

        int Take()
        {
            int top = heap[0], last = heap[--count];
            float key = keys[count];
            int i = 0;
            while (true)
            {
                int k = i * 2 + 1;
                if (k >= count) break;
                if (k + 1 < count && keys[k + 1] < keys[k]) k++;
                if (keys[k] >= key) break;
                heap[i] = heap[k]; keys[i] = keys[k]; i = k;
            }
            heap[i] = last; keys[i] = key;
            return top;
        }

        /// <summary>
        /// Walking distances from a point. `shut` and `door`: a closed door counts as this many metres more. `feared` and
        /// `fear`: places near this one count for more, up to `fear` metres a step right next to it.
        /// </summary>
        public void Measure(Vector2 from, float[] shut = null, float door = 0f, Vector2 feared = default, float fear = 0f, float fearReach = 2.6f)
        {
            for (int i = 0; i < Cells; i++) Map[i] = Far;
            count = 0;
            int start = At(from);
            Map[start] = 0f;
            Add(start, 0f);
            while (count > 0)
            {
                float key = keys[0];
                int c = Take();
                if (key > Map[c] + 1e-4f) continue;
                int x = c % Wide, y = c / Wide;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0 || x + dx < 0 || x + dx >= Wide || y + dy < 0 || y + dy >= Deep) continue;
                        int n = c + dx + dy * Wide;
                        if (!open[n] || dx != 0 && dy != 0 && (!open[c + dx] || !open[c + dy * Wide])) continue;
                        float far = Map[c] + (dx != 0 && dy != 0 ? Cell * 1.4142f : Cell);
                        if (shut != null && doorway[n] >= 0 && doorway[c] < 0 && House.Blocks(shut[doorway[n]])) far += door;
                        if (fear > 0f)
                        {
                            float gap = (Point(n) - feared).magnitude;
                            if (gap < fearReach) far += fear * (1f - gap / fearReach);
                        }
                        if (far >= Map[n] - 1e-4f || count >= heap.Length) continue;
                        Map[n] = far;
                        Add(n, far);
                    }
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
                int x = c % Wide, y = c / Wide;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (x + dx < 0 || x + dx >= Wide || y + dy < 0 || y + dy >= Deep) continue;
                        int n = c + dx + dy * Wide;
                        if (Map[n] >= Map[down] || dx != 0 && dy != 0 && (!open[c + dx] || !open[c + dy * Wide])) continue;
                        down = n;
                    }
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
            int steps = Mathf.CeilToInt((b - a).magnitude / (Cell * 0.5f));
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                int x = Mathf.FloorToInt((p.x + House.East) / Cell), y = Mathf.FloorToInt((p.y + House.North) / Cell);
                if (x < 0 || y < 0 || x >= Wide || y >= Deep || !open[x + y * Wide]) return false;
            }
            return true;
        }
    }
}
