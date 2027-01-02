using System;
using System.Collections.Generic;
using UnityEngine;

namespace Manor.Sim
{
    public enum Room { Hall, Kitchen, Study, West, East, Green, Sewing, Bedroom, Nursery }

    public sealed class Chamber
    {
        public readonly string Name;
        /// <summary>From its north-west corner, how big, and how high.</summary>
        public readonly Vector2 At, Size;
        public readonly float High;
        /// <summary>Nothing gets in here as long as the candle burns.</summary>
        public readonly bool Safe;
        public Chamber(string name, float x, float z, float w, float d, float high, bool safe = false) { Name = name; At = new Vector2(x, z); Size = new Vector2(w, d); High = high; Safe = safe; }
    }

    public sealed class Door
    {
        public int Id;
        /// <summary>A is to the north or the west of it, B to the south or the east.</summary>
        public readonly Room A, B;
        public readonly Vector2 At;
        /// <summary>It is in a wall from north to south.</summary>
        public readonly bool Side;
        public Door(Room a, Room b, float x, float z, bool side = false) { A = a; B = b; At = new Vector2(x, z); Side = side; }
        public Room Other(Room r) => A == r ? B : A;
        public bool Of(Room r) => A == r || B == r;
    }

    /// <summary>Something that nobody can walk through.</summary>
    public readonly struct Block
    {
        public readonly Vector2 Low, High;
        public readonly float Tall;
        public Block(float x, float z, float w, float d, float tall) { Low = new Vector2(x - w / 2f, z - d / 2f); High = new Vector2(x + w / 2f, z + d / 2f); Tall = tall; }
        public bool Has(float x, float z, float m) => x > Low.x - m && x < High.x + m && z > Low.y - m && z < High.y + m;
    }

    /// <summary>A camera that never moves, and the piece of floor it is for.</summary>
    public sealed class Shot
    {
        public readonly Vector3 At, To;
        public readonly float Fov;
        /// <summary>Without one it takes what the others in the room leave.</summary>
        public readonly bool Zoned;
        public readonly Vector2 Low, High;
        readonly Vector3 ahead, right, up;
        readonly float tall;

        public Shot(float x, float y, float z, float tx, float ty, float tz, float fov) { At = new Vector3(x, y, z); To = new Vector3(tx, ty, tz); Fov = fov; ahead = (To - At).normalized; right = new Vector3(-ahead.z, 0f, ahead.x).normalized; up = new Vector3(right.y * ahead.z - right.z * ahead.y, right.z * ahead.x - right.x * ahead.z, right.x * ahead.y - right.y * ahead.x); tall = Mathf.Tan(fov * Mathf.PI / 360f); }
        public Shot(float x, float y, float z, float tx, float ty, float tz, float fov, float x0, float z0, float x1, float z1) : this(x, y, z, tx, ty, tz, fov) { Zoned = true; Low = new Vector2(x0, z0); High = new Vector2(x1, z1); }

        public bool Holds(Vector2 p, float m) => p.x > Low.x - m && p.x < High.x + m && p.y > Low.y - m && p.y < High.y + m;

        /// <summary>Is that in the picture, or just beyond its edge?</summary>
        public bool Shows(Vector2 p, float y)
        {
            var d = new Vector3(p.x - At.x, y - At.y, p.y - At.z);
            float far = Vector3.Dot(d, ahead);
            return far > 0.2f && Mathf.Abs(Vector3.Dot(d, up)) < far * tall && Mathf.Abs(Vector3.Dot(d, right)) < far * tall * Wide;
        }
        /// <summary>The picture is 16 : 9 on every screen, so that everybody is seen from the same places.</summary>
        public const float Wide = 16f / 9f;

        /// <summary>What a pointer is on: the floor there, or the foot of the wall. at: -1 to 1, from the left and from below.</summary>
        public Vector2 Point(Room r, Vector2 at)
        {
            var d = ahead + right * (at.x * tall * Wide) + up * (at.y * tall);
            var q = House.Of(r);
            float t = d.y < -0.01f ? -At.y / d.y : 99f;
            if (d.x > 0f) t = Mathf.Min(t, (q.At.x + q.Size.x - At.x) / d.x); else if (d.x < 0f) t = Mathf.Min(t, (q.At.x - At.x) / d.x);
            if (d.z > 0f) t = Mathf.Min(t, (q.At.y + q.Size.y - At.z) / d.z); else if (d.z < 0f) t = Mathf.Min(t, (q.At.y - At.z) / d.z);
            return new Vector2(At.x + d.x * t, At.z + d.z * t);
        }

        /// <summary>How far to the left (-1) or the right (1) that is in the picture.</summary>
        public float Side(Vector2 p) { var d = new Vector3(p.x - At.x, 0f, p.y - At.z); return Mathf.Clamp(Vector3.Dot(d, right) / (Mathf.Max(0.5f, Vector3.Dot(d, ahead)) * tall * Wide), -1f, 1f); }

        /// <summary>Which way on the floor is up, or to the right, in this picture.</summary>
        public Vector2 Floor(Vector2 stick) { var f = new Vector2(ahead.x, ahead.z).normalized; return f * stick.y + new Vector2(-f.y, f.x) * stick.x; }
    }

    /// <summary>Where a key, a box of rounds or a tonic can lie.</summary>
    public readonly struct Spot
    {
        public readonly Room Room;
        public readonly Vector2 At;
        public Spot(Room room, float x, float z) { Room = room; At = new Vector2(x, z); }
    }

    /// <summary>
    /// The house: rooms, doors, furniture, where things can lie, and the cameras. Metres, x to the east and y to the south, angles in radians from south
    /// towards east. Whoever moves something here has to take the pictures again: Art/GuestOfHorror/pack.js draws them from Art/GuestOfHorror/source/house.js,
    /// which has the same numbers (a test compares the two).
    /// </summary>
    public static class House
    {
        public const int Rooms = 9;
        public static readonly Chamber[] Chambers =
        {
            new Chamber("Hall", 8f, 10f, 12f, 10f, 5.4f),
            new Chamber("Kitchen", 0f, 10f, 8f, 10f, 3.3f),
            new Chamber("Study", 20f, 10f, 8f, 10f, 3.6f),
            new Chamber("West passage", 0f, 7f, 14f, 3f, 3.2f),
            new Chamber("East passage", 14f, 7f, 14f, 3f, 3.2f),
            new Chamber("Greenhouse", 0f, 0f, 8f, 7f, 3.8f),
            new Chamber("Sewing room", 8f, 0f, 5f, 7f, 3f, true),
            new Chamber("Bedroom", 13f, 0f, 7f, 7f, 3.3f),
            new Chamber("Nursery", 20f, 0f, 8f, 7f, 3.2f),
        };

        public static readonly Door[] Doors =
        {
            new Door(Room.West, Room.Hall, 11f, 10f),
            new Door(Room.East, Room.Hall, 17f, 10f),
            new Door(Room.Kitchen, Room.Hall, 8f, 15f, true),
            new Door(Room.Hall, Room.Study, 20f, 15f, true),
            new Door(Room.West, Room.Kitchen, 4f, 10f),
            new Door(Room.East, Room.Study, 24.5f, 10f),
            new Door(Room.West, Room.East, 14f, 8.5f, true),
            new Door(Room.Green, Room.West, 2.4f, 7f),
            new Door(Room.Sewing, Room.West, 10.2f, 7f),
            new Door(Room.Bedroom, Room.East, 16.5f, 7f),
            new Door(Room.Nursery, Room.East, 22.2f, 7f),
            new Door(Room.Bedroom, Room.Nursery, 20f, 3.6f, true),
            new Door(Room.Green, Room.Sewing, 8f, 3.6f, true),
        };

        /// <summary>The front door.</summary>
        public static readonly Vector2 Exit = new Vector2(14f, 20f);
        public const Room ExitRoom = Room.Hall;

        /// <summary>By room. Their fifth number is how high they are: what is low can be seen and shot over.</summary>
        public static readonly Block[][] Blocks =
        {
            new[] { // Hall
                new Block(14f, 12.1f, 3.4f, 4.2f, 2.1f), new Block(10.3f, 14.7f, 0.7f, 0.7f, 5.4f), new Block(17.7f, 14.7f, 0.7f, 0.7f, 5.4f), new Block(8.75f, 18.3f, 1f, 2f, 0.9f), new Block(19.3f, 12f, 0.8f, 0.8f, 1.5f), new Block(8.5f, 11.5f, 0.7f, 0.9f, 2.3f), new Block(19.4f, 17.6f, 0.7f, 0.7f, 2f) },
            new[] { // Kitchen
                new Block(0.55f, 13f, 1.1f, 2.2f, 1f), new Block(0.45f, 16.4f, 0.9f, 3.2f, 0.95f), new Block(4.5f, 15.6f, 1.5f, 3f, 0.9f), new Block(7.4f, 11.4f, 1f, 1.4f, 2.1f), new Block(3.6f, 19.55f, 3f, 0.9f, 0.95f), new Block(7.3f, 19.3f, 0.9f, 0.9f, 0.8f) },
            new[] { // Study
                new Block(24.6f, 15.4f, 2.3f, 1.2f, 0.8f), new Block(27.68f, 13f, 0.64f, 4.2f, 2.7f), new Block(27.68f, 17.9f, 0.64f, 3.2f, 2.7f), new Block(22.6f, 19.68f, 3.6f, 0.64f, 2.7f), new Block(21.1f, 11.2f, 0.8f, 0.8f, 1.2f), new Block(21.1f, 18f, 0.95f, 0.95f, 1f) },
            new[] { // West passage
                new Block(7f, 7.35f, 1.5f, 0.5f, 0.85f), new Block(0.5f, 8.5f, 0.6f, 0.8f, 2.3f), new Block(13.3f, 9.55f, 0.6f, 0.6f, 2f) },
            new[] { // East passage
                new Block(27.3f, 8.5f, 0.9f, 0.9f, 2.1f), new Block(19.5f, 7.35f, 1.5f, 0.5f, 0.85f), new Block(20.3f, 9.55f, 0.6f, 0.6f, 1f) },
            new[] { // Greenhouse
                new Block(4.2f, 2.9f, 3f, 1.1f, 0.7f), new Block(0.65f, 3f, 1.1f, 3.6f, 0.7f), new Block(6.6f, 5.5f, 0.9f, 0.9f, 3f), new Block(4.2f, 0.6f, 5f, 1f, 0.7f), new Block(5.2f, 6.5f, 1.2f, 0.7f, 0.8f), new Block(0.7f, 6.2f, 0.7f, 0.7f, 0.8f) },
            new[] { // Sewing room
                new Block(12.35f, 2.2f, 0.9f, 1.7f, 1f), new Block(10.6f, 0.45f, 2f, 0.8f, 2.1f), new Block(8.7f, 5.9f, 0.5f, 0.5f, 1.5f), new Block(12.3f, 5.4f, 0.95f, 0.95f, 1f), new Block(8.7f, 1f, 0.5f, 0.5f, 1.6f) },
            new[] { // Bedroom
                new Block(15.6f, 1.5f, 2.1f, 2.7f, 1f), new Block(18.6f, 0.42f, 1.5f, 0.7f, 0.8f), new Block(13.45f, 4.8f, 0.8f, 1.9f, 2.2f), new Block(18.6f, 1.3f, 0.5f, 0.5f, 1f), new Block(19.4f, 6.2f, 0.8f, 1.1f, 0.6f) },
            new[] { // Nursery
                new Block(26.9f, 1.5f, 1.2f, 1.9f, 1.1f), new Block(23f, 2f, 0.6f, 1.3f, 1.1f), new Block(24.3f, 0.5f, 1.5f, 0.8f, 1.5f), new Block(27.65f, 4.9f, 0.6f, 2f, 1.5f), new Block(25.3f, 6.5f, 1.3f, 0.7f, 0.6f), new Block(24.9f, 4f, 0.6f, 0.6f, 0.5f) },
        };

        public static readonly Spot[] Spots =
        {
            new Spot(Room.Hall, 18.6f, 11.2f),
            new Spot(Room.Kitchen, 6.3f, 11.6f), new Spot(Room.Kitchen, 1.5f, 15f), new Spot(Room.Kitchen, 5.4f, 18.4f),
            new Spot(Room.Study, 26.5f, 15.4f), new Spot(Room.Study, 22f, 12.2f), new Spot(Room.Study, 26.3f, 11.2f),
            new Spot(Room.West, 12.4f, 7.7f),
            new Spot(Room.East, 26.2f, 9.4f),
            new Spot(Room.Green, 6f, 2.9f), new Spot(Room.Green, 2.2f, 1.6f), new Spot(Room.Green, 4.2f, 4.1f),
            new Spot(Room.Sewing, 11f, 1.6f),
            new Spot(Room.Bedroom, 17.5f, 0.9f), new Spot(Room.Bedroom, 14.1f, 3.3f), new Spot(Room.Bedroom, 18.5f, 5.9f),
            new Spot(Room.Nursery, 25.7f, 1.6f), new Spot(Room.Nursery, 21f, 1f), new Spot(Room.Nursery, 26.5f, 5.9f),
        };

        /// <summary>A key lies in three of these.</summary>
        public static readonly Room[] KeyRooms = { Room.Green, Room.Bedroom, Room.Nursery, Room.Kitchen, Room.Study };
        public static readonly string[] KeyNames = { "Brass key", "Silver key", "Bone key" };

        /// <summary>By room: from, at, field of view, and the piece of floor they are for. The last one in a room has none.</summary>
        public static readonly Shot[][] Shots =
        {
            new[] { // Hall
                new Shot(14f, 4.5f, 11.2f, 14f, 0.2f, 17.6f, 62f, 10.8f, 15.9f, 17.2f, 20f),
                new Shot(19.5f, 4.2f, 19.5f, 10.8f, 0.2f, 13f, 56f, 8f, 10f, 12.2f, 20f),
                new Shot(8.5f, 4.4f, 19.5f, 17f, 0.2f, 13.2f, 58f),
            },
            new[] { // Kitchen
                new Shot(7.6f, 3.05f, 12.6f, 2.6f, 0f, 17.6f, 66f, 0f, 14.9f, 8f, 20f),
                new Shot(0.5f, 2.95f, 17.6f, 5.2f, 0.3f, 11.4f, 62f),
            },
            new[] { // Study
                new Shot(20.5f, 3.1f, 19.2f, 25.2f, 0.2f, 14.2f, 64f, 20f, 10f, 28f, 14.1f),
                new Shot(27.1f, 3.2f, 10.5f, 23f, 0.1f, 17f, 64f),
            },
            new[] { // West passage
                new Shot(0.5f, 2.5f, 7.5f, 6f, 0.5f, 8.7f, 54f, 2.4f, 7f, 6.6f, 10f),
                new Shot(9.4f, 2.95f, 7.25f, 13.4f, 0.2f, 9f, 58f, 11.6f, 7f, 14f, 10f),
                new Shot(13.5f, 2.8f, 7.4f, 8.2f, 0.3f, 8.9f, 52f),
            },
            new[] { // East passage
                new Shot(27.5f, 2.6f, 9.6f, 22f, 0.5f, 8.4f, 54f, 21f, 7f, 25.4f, 10f),
                new Shot(18.6f, 2.95f, 7.25f, 14.6f, 0.2f, 9f, 58f, 14f, 7f, 16.6f, 10f),
                new Shot(14.5f, 2.9f, 9.6f, 19f, 0.3f, 8.3f, 54f),
            },
            new[] { // Greenhouse
                new Shot(7.5f, 3.4f, 0.5f, 3f, 0.1f, 4.7f, 62f, 0f, 3.5f, 6.5f, 7f),
                new Shot(0.5f, 3.3f, 6.6f, 5f, 0.1f, 2.5f, 66f),
            },
            new[] { // Sewing room
                new Shot(12.7f, 2.75f, 0.6f, 9.7f, 0.2f, 4.9f, 66f, 8f, 3.4f, 13f, 7f),
                new Shot(12.6f, 2.7f, 6.6f, 9.6f, 0.3f, 2.2f, 66f),
            },
            new[] { // Bedroom
                new Shot(13.4f, 2.95f, 6.6f, 17.6f, 0.2f, 2.6f, 62f, 14.6f, 0f, 20f, 4f),
                new Shot(19.6f, 2.95f, 0.5f, 15.7f, 0.1f, 3.9f, 68f),
            },
            new[] { // Nursery
                new Shot(27.5f, 2.85f, 6.6f, 23.2f, 0.2f, 2.4f, 62f, 20f, 0f, 28f, 4.1f),
                new Shot(20.4f, 2.85f, 0.5f, 24.2f, 0.1f, 5f, 62f),
            },
        };

        /// <summary>By room.</summary>
        public static readonly Door[][] DoorsOf = new Door[Rooms][];
        /// <summary>How much room everybody takes up, and how big a square of Grids is.</summary>
        public const float Wide = 0.28f, Cell = 0.25f;

        static House()
        {
            for (int i = 0; i < Doors.Length; i++) Doors[i].Id = i;
            for (int r = 0; r < Rooms; r++)
            {
                var all = new List<Door>();
                foreach (var d in Doors) if (d.Of((Room)r)) all.Add(d);
                DoorsOf[r] = all.ToArray();
            }
        }

        public static Chamber Of(Room r) => Chambers[(int)r];
        public static Vector2 Way(float a) => new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        public static float Angle(Vector2 way) => Mathf.Atan2(way.x, way.y);
        /// <summary>How far apart two angles are, with its sign.</summary>
        public static float Off(float from, float to) { float d = (to - from) % (Mathf.PI * 2f); return d > Mathf.PI ? d - Mathf.PI * 2f : d < -Mathf.PI ? d + Mathf.PI * 2f : d; }
        public static float Turned(float a, float to, float most) => a + Mathf.Clamp(Off(a, to), -most, most);

        /// <summary>Where one stands at a door, in this room, and which way one looks then: into it.</summary>
        public static Vector2 At(Door d, Room r, out float a, float far = 0.55f)
        {
            float s = d.A == r ? -1f : 1f;
            a = d.Side ? s * Mathf.PI / 2f : s > 0f ? 0f : Mathf.PI;
            return d.Side ? new Vector2(d.At.x + s * far, d.At.y) : new Vector2(d.At.x, d.At.y + s * far);
        }
        public static Vector2 At(Door d, Room r, float far = 0.55f) => At(d, r, out _, far);

        public static bool Free(Room r, Vector2 p, float m = Wide)
        {
            var q = Of(r);
            if (!(p.x > q.At.x + m && p.x < q.At.x + q.Size.x - m && p.y > q.At.y + m && p.y < q.At.y + q.Size.y - m)) return false;
            foreach (var b in Blocks[(int)r]) if (b.Has(p.x, p.y, m)) return false;
            return true;
        }

        /// <summary>Out of the furniture and the walls. In a corner one of them pushes into the other, so it takes a few times.</summary>
        public static void Push(Room r, ref Vector2 p, float m = Wide)
        {
            for (int i = 0; i < 6; i++) { var was = p; Once(r, ref p, m); if ((p - was).sqrMagnitude < 1e-8f) return; }
        }

        static void Once(Room r, ref Vector2 p, float m)
        {
            foreach (var b in Blocks[(int)r])
            {
                var near = new Vector2(Mathf.Clamp(p.x, b.Low.x, b.High.x), Mathf.Clamp(p.y, b.Low.y, b.High.y));
                var d = p - near;
                float l = d.magnitude;
                if (l >= m) continue;
                if (l > 1e-5f) { p = near + d / l * m; continue; }
                float west = p.x - b.Low.x, east = b.High.x - p.x, north = p.y - b.Low.y, south = b.High.y - p.y, least = Mathf.Min(Mathf.Min(west, east), Mathf.Min(north, south));
                if (least == west) p.x = b.Low.x - m; else if (least == east) p.x = b.High.x + m; else if (least == north) p.y = b.Low.y - m; else p.y = b.High.y + m;
            }
            var q = Of(r);
            p.x = Mathf.Clamp(p.x, q.At.x + m, q.At.x + q.Size.x - m);
            p.y = Mathf.Clamp(p.y, q.At.y + m, q.At.y + q.Size.y - m);
        }

        /// <summary>Is there nothing in between that is higher than this?</summary>
        public static bool Clear(Room r, Vector2 a, Vector2 b, float m = 0f, float high = 0f)
        {
            var all = Blocks[(int)r];
            int n = Mathf.CeilToInt((b - a).magnitude / 0.15f);
            for (int i = 1; i < n; i++)
            {
                var p = a + (b - a) * (i / (float)n);
                foreach (var s in all) if (s.Tall > high && s.Has(p.x, p.y, m)) return false;
            }
            return true;
        }

        /// <summary>Which camera sees someone there. now: the one that does already, or -1. It keeps them a little longer, so that the picture doesn't flip to and fro.</summary>
        public static int ShotFor(Room r, Vector2 p, int now = -1)
        {
            var all = Shots[(int)r];
            if (now >= all.Length) now = -1;
            if (now >= 0 && all[now].Zoned && all[now].Holds(p, 0.3f)) return now;
            if (now >= 0 && !all[now].Zoned)
            {
                bool others = false;
                foreach (var c in all) others |= c.Zoned && c.Holds(p, -0.3f);
                if (!others) return now;
            }
            for (int i = 0; i < all.Length; i++) if (!all[i].Zoned || all[i].Holds(p, 0f)) return i;
            return all.Length - 1;
        }
    }

    /// <summary>Finds the way round the furniture. Every game has its own, since it remembers what it has worked out. That is never more than a shortcut: the same question always gets the same answer.</summary>
    public sealed class Nav
    {
        const float Tight = House.Wide - 0.03f;

        sealed class Grid { public int W, D; public bool[] Free; }
        sealed class Field { public int Room = -1, To = -1; public readonly short[] Far = new short[2400]; }

        static readonly Grid[] grids = new Grid[House.Rooms];
        static readonly int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
        readonly Field[] fields = { new Field(), new Field(), new Field() };
        readonly int[] queue = new int[2400];
        readonly int[] from = new int[House.Rooms];
        int next;

        static Nav()
        {
            for (int r = 0; r < House.Rooms; r++)
            {
                var q = House.Chambers[r];
                var g = new Grid { W = Mathf.RoundToInt(q.Size.x / House.Cell), D = Mathf.RoundToInt(q.Size.y / House.Cell) };
                g.Free = new bool[g.W * g.D];
                grids[r] = g;
                for (int i = 0; i < g.Free.Length; i++) g.Free[i] = House.Free((Room)r, Middle((Room)r, i), Tight);
            }
        }

        static Vector2 Middle(Room r, int cell) { var q = House.Of(r); int w = grids[(int)r].W; return new Vector2(q.At.x + (cell % w + 0.5f) * House.Cell, q.At.y + (cell / w + 0.5f) * House.Cell); }

        static int Cell(Room r, Vector2 p)
        {
            var q = House.Of(r);
            var g = grids[(int)r];
            int i = Mathf.Clamp((int)((p.x - q.At.x) / House.Cell), 0, g.W - 1), j = Mathf.Clamp((int)((p.y - q.At.y) / House.Cell), 0, g.D - 1), best = 0, least = int.MaxValue;
            if (g.Free[j * g.W + i]) return j * g.W + i;
            for (int k = 0; k < g.Free.Length; k++)
            {
                int x = k % g.W - i, y = k / g.W - j, l = x * x + y * y;
                if (g.Free[k] && l < least) { least = l; best = k; }
            }
            return best;
        }

        Field To(Room r, int cell)
        {
            foreach (var had in fields) if (had.Room == (int)r && had.To == cell) return had;
            var f = fields[next++ % fields.Length];
            var g = grids[(int)r];
            f.Room = (int)r; f.To = cell;
            for (int i = 0; i < g.Free.Length; i++) f.Far[i] = -1;
            f.Far[cell] = 0; queue[0] = cell;
            for (int h = 0, n = 1; h < n; h++)
            {
                int c = queue[h], x = c % g.W, y = c / g.W;
                for (int k = 0; k < 4; k++)
                {
                    int X = x + dx[k], Y = y + dy[k], to = Y * g.W + X;
                    if (X < 0 || Y < 0 || X >= g.W || Y >= g.D || !g.Free[to] || f.Far[to] >= 0) continue;
                    f.Far[to] = (short)(f.Far[c] + 1); queue[n++] = to;
                }
            }
            return f;
        }

        /// <summary>The next point to walk to on the way from a to b.</summary>
        public Vector2 Way(Room r, Vector2 a, Vector2 b)
        {
            if (House.Clear(r, a, b, House.Wide - 0.02f)) return b;
            var g = grids[(int)r];
            int c = Cell(r, a), end = Cell(r, b);
            var far = To(r, end).Far;
            if (far[c] < 0) return b;
            var best = b;
            for (int k = 0; k < 14 && c != end; k++)
            {
                int x = c % g.W, y = c / g.W, n = -1;
                for (int i = 0; i < 4 && n < 0; i++)
                {
                    int X = x + dx[i], Y = y + dy[i];
                    if (X >= 0 && Y >= 0 && X < g.W && Y < g.D && far[Y * g.W + X] == far[c] - 1) n = Y * g.W + X;
                }
                if (n < 0) break;
                c = n;
                var m = Middle(r, c);
                if (k >= 2 && !House.Clear(r, a, m, Tight)) break;
                best = m;
            }
            return best;
        }

        public static bool Reaches(Room r, Vector2 a, Vector2 b) => new Nav().To(r, Cell(r, b)).Far[Cell(r, a)] >= 0;

        /// <summary>The first door on the way from one room to another, or null. length: through how many.</summary>
        /// <param name="shut">Rooms it can't go into, a bit for each.</param>
        /// <param name="locks">Doors of the first room that are bolted can't be used.</param>
        public Door Route(Room a, Room b, int shut, float[] locks, out int length)
        {
            length = 0;
            if (a == b) return null;
            for (int i = 0; i < from.Length; i++) from[i] = -1;
            from[(int)a] = House.Doors.Length; queue[0] = (int)a;
            for (int h = 0, n = 1; h < n && from[(int)b] < 0; h++)
                foreach (var d in House.DoorsOf[queue[h]])
                {
                    int to = (int)d.Other((Room)queue[h]);
                    if (from[to] >= 0 || (shut >> to & 1) != 0 || locks != null && queue[h] == (int)a && locks[d.Id] > 0f) continue;
                    from[to] = d.Id; queue[n++] = to;
                }
            if (from[(int)b] < 0) return null;
            Door first = null;
            for (var r = b; r != a; r = first.Other(r)) { first = House.Doors[from[(int)r]]; length++; }
            return first;
        }
    }
}
