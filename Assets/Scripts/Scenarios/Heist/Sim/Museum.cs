using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbery.Sim
{
    /// <summary>What stands in the museum. Each has a model of the same name in Art/Heist (see props.py there).</summary>
    public enum Fixture
    {
        Case, StarPlinth, Column, Bench, Desk, Dinosaur, Statue, Bust, Sarcophagus, Anubis, Obelisk, Stele, Armour, Rack, Cannon,
        Screen, Counter, Partition, Crates, Crate, Shelf, Forklift, Planter,
    }

    /// <summary>What can be stolen. The order of the cases, and of their models.</summary>
    public enum Loot { Vase, Painting, Idol, Star, Crown, Mask, Astrolabe, Helmet }

    /// <summary>Something solid: an upright box, or a cylinder if Round. Its top and bottom only matter to eyes and darts.</summary>
    public struct Solid
    {
        public Vector2 At, Half;
        public float Low, High;
        public bool Round;
    }

    /// <summary>A model standing in the museum. Turn: degrees clockwise from facing north (+z).</summary>
    public struct Placed { public Fixture What; public Vector2 At; public float Turn; }

    /// <summary>A gap in an inside wall, with a steel grille above it. Across: it's in a wall that runs north-south.</summary>
    public struct Door { public Vector2 At; public bool Across; public int A, B; }

    /// <summary>A security camera. Turn: the middle of its sweep, in degrees clockwise from north.</summary>
    public struct Watcher { public Vector2 At; public float Turn, Swing; public int Room; }

    /// <summary>A way out of the building. In: the way a person coming in would face.</summary>
    public struct Exit { public Vector2 At; public float In; public string Name; }

    /// <summary>
    /// The Meridian Museum: nine rooms, three by three, every one joined to its neighbours. The same every time.
    /// Everything is measured in metres from the middle of the rotunda; a Vector2 here is (x, z).
    /// The Blender scene is built from this too (menu: Tools / 1v1 Arena / Write Heist Layout), so change it here first.
    /// </summary>
    public sealed class Museum
    {
        public const int Columns = 3, Rooms = 9, Doors = 12;
        public const float East = 21f, North = 16f, Inner = 6f, WallHalf = 0.25f, DoorHalf = 1.3f, DoorTall = 2.7f, WallTall = 5f;
        public const float WatcherTall = 3.4f, CaseHalf = 0.5f, CaseTall = 1f;
        public const int Star = (int)Loot.Star;

        public static readonly string[] RoomNames =
        {
            "LOADING BAY", "LOBBY", "PAINTINGS", "SCULPTURE HALL", "ROTUNDA", "JEWEL ROOM", "EGYPT", "GREAT HALL", "ARMOURY",
        };
        public static readonly string[] LootNames = { "MING VASE", "LOST MASTERPIECE", "GOLDEN IDOL", "THE STAR", "CROWN", "PHARAOH'S MASK", "ASTROLABE", "SHOGUN'S HELMET" };

        /// <summary>Where each piece of loot is on show, in the order of Loot.</summary>
        public static readonly Vector2[] Cases =
        {
            new Vector2(-16.2f, -13.6f), new Vector2(13.5f, -13.4f), new Vector2(-13.5f, 0f), new Vector2(0f, 0f),
            new Vector2(13.5f, 0f), new Vector2(-17.8f, 13f), new Vector2(3.8f, 13.6f), new Vector2(17.8f, 12.6f),
        };

        public static readonly Door[] AllDoors =
        {
            Hole(-Inner, -12.2f, true, 0, 1), Hole(Inner, -9.4f, true, 1, 2),
            Hole(-Inner, 0f, true, 3, 4), Hole(Inner, 0f, true, 4, 5),
            Hole(-Inner, 12.4f, true, 6, 7), Hole(Inner, 9.4f, true, 7, 8),
            Hole(-17.2f, -Inner, false, 0, 3), Hole(0f, -Inner, false, 1, 4), Hole(10f, -Inner, false, 2, 5),
            Hole(-10f, Inner, false, 3, 6), Hole(0f, Inner, false, 4, 7), Hole(17.2f, Inner, false, 5, 8),
        };

        public static readonly Watcher[] Watchers =
        {
            new Watcher { Room = 0, At = new Vector2(-6.5f, -6.5f), Turn = 235f, Swing = 32f },
            new Watcher { Room = 2, At = new Vector2(20.5f, -6.5f), Turn = 225f, Swing = 34f },
            new Watcher { Room = 3, At = new Vector2(-20.5f, 5.5f), Turn = 125f, Swing = 32f },
            new Watcher { Room = 5, At = new Vector2(20.5f, -5.5f), Turn = 305f, Swing = 32f },
            new Watcher { Room = 6, At = new Vector2(-6.5f, 6.5f), Turn = 305f, Swing = 32f },
            new Watcher { Room = 7, At = new Vector2(-5.5f, 15.5f), Turn = 135f, Swing = 34f },
            new Watcher { Room = 8, At = new Vector2(6.5f, 15.5f), Turn = 125f, Swing = 32f },
        };

        public static readonly Exit[] Exits =
        {
            new Exit { Name = "FRONT DOORS", At = new Vector2(0f, -North), In = 0f },
            new Exit { Name = "LOADING DOCK", At = new Vector2(-East, -11.5f), In = 90f },
            new Exit { Name = "EAST FIRE EXIT", At = new Vector2(East, 3.6f), In = 270f },
            new Exit { Name = "NORTH FIRE EXIT", At = new Vector2(-3.2f, North), In = 180f },
        };

        /// <summary>The solid walls between the doors, and everything standing on the floor.</summary>
        public static readonly List<Solid> Walls = new List<Solid>(), Solids = new List<Solid>();
        public static readonly List<Placed> Furniture = new List<Placed>();

        static Door Hole(float x, float z, bool across, int a, int b) => new Door { At = new Vector2(x, z), Across = across, A = a, B = b };

        static Museum()
        {
            // Outside walls, then the inside ones with their doors cut out.
            Wall(-East, -North, East, -North); Wall(-East, North, East, North);
            Wall(-East, -North, -East, North); Wall(East, -North, East, North);
            foreach (float at in new[] { -Inner, Inner })
            {
                WallWithDoors(at, true, North);
                WallWithDoors(at, false, East);
            }
            Furnish();
            foreach (var at in Cases) Solids.Add(new Solid { At = at, Half = new Vector2(CaseHalf, CaseHalf), High = CaseTall });
        }

        static void Wall(float x0, float z0, float x1, float z1) => Walls.Add(new Solid
        {
            At = new Vector2((x0 + x1) / 2f, (z0 + z1) / 2f),
            Half = new Vector2(Mathf.Abs(x1 - x0) / 2f + (x0 == x1 ? WallHalf : 0f), Mathf.Abs(z1 - z0) / 2f + (z0 == z1 ? WallHalf : 0f)),
            High = WallTall,
        });

        static void WallWithDoors(float at, bool across, float end)
        {
            var holes = new List<float>();
            foreach (var d in AllDoors)
            {
                if (d.Across != across || Mathf.Abs((across ? d.At.x : d.At.y) - at) > 0.01f) continue;
                holes.Add(across ? d.At.y : d.At.x);
                Walls.Add(new Solid { At = d.At, Half = across ? new Vector2(WallHalf, DoorHalf) : new Vector2(DoorHalf, WallHalf), Low = DoorTall, High = WallTall }); // over the door
            }
            holes.Sort();
            float from = -end;
            foreach (float h in holes) { Part(from, h - DoorHalf); from = h + DoorHalf; }
            Part(from, end);
            void Part(float a, float b) { if (across) Wall(at, a, at, b); else Wall(a, at, b, at); }
        }

        static void Box(Fixture f, float x, float z, float halfX, float halfZ, float high, float turn = 0f)
        {
            Furniture.Add(new Placed { What = f, At = new Vector2(x, z), Turn = turn });
            Solids.Add(new Solid { At = new Vector2(x, z), Half = new Vector2(halfX, halfZ), High = high });
        }

        static void Post(Fixture f, float x, float z, float radius, float high, float turn = 0f)
        {
            Furniture.Add(new Placed { What = f, At = new Vector2(x, z), Turn = turn });
            Solids.Add(new Solid { At = new Vector2(x, z), Half = new Vector2(radius, radius), High = high, Round = true });
        }

        static void Furnish()
        {
            // Rotunda: a ring of columns round the Star.
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + 45f * i) * Mathf.Deg2Rad;
                Post(Fixture.Column, Mathf.Sin(a) * 4.5f, Mathf.Cos(a) * 4.5f, 0.42f, WallTall);
            }
            // Lobby.
            Box(Fixture.Desk, 0f, -10.6f, 2f, 0.55f, 1.12f, 180f);
            Post(Fixture.Column, -3.7f, -13.4f, 0.42f, WallTall); Post(Fixture.Column, 3.7f, -13.4f, 0.42f, WallTall);
            Post(Fixture.Planter, -4.9f, -7.2f, 0.45f, 1.9f); Post(Fixture.Planter, 4.9f, -7.2f, 0.45f, 1.9f);
            // Great Hall: the dinosaur, on its island.
            Box(Fixture.Dinosaur, -0.2f, 10.6f, 3.1f, 1.15f, 0.45f, 180f);
            Box(Fixture.Bench, 4.4f, 7.3f, 0.3f, 0.9f, 0.48f, 90f);
            // Sculpture Hall.
            Post(Fixture.Statue, -17.6f, -2.9f, 0.6f, 2.7f, 60f); Post(Fixture.Statue, -17.6f, 2.6f, 0.6f, 2.7f, 120f);
            Post(Fixture.Statue, -9.3f, -3f, 0.6f, 2.7f, -50f); Post(Fixture.Statue, -9.3f, 3f, 0.6f, 2.7f, 230f);
            Post(Fixture.Bust, -13.5f, -3.9f, 0.42f, 1.9f, 0f); Post(Fixture.Bust, -13.5f, 3.9f, 0.42f, 1.9f, 180f);
            Box(Fixture.Bench, -20f, -0.2f, 0.3f, 0.9f, 0.48f, 90f);
            // Jewel Room: two velvet screens with the crown between them.
            Box(Fixture.Screen, 13.5f, 2.5f, 2.6f, 0.2f, 2.9f); Box(Fixture.Screen, 13.5f, -2.5f, 2.6f, 0.2f, 2.9f);
            Box(Fixture.Counter, 8.8f, 4.4f, 1.3f, 0.42f, 1.02f, 180f); Box(Fixture.Counter, 17.6f, -4.5f, 1.3f, 0.42f, 1.02f);
            Box(Fixture.Counter, 18.9f, 0.2f, 0.42f, 1.3f, 1.02f, 270f);
            // Egypt.
            Box(Fixture.Sarcophagus, -14.2f, 9.6f, 1.35f, 0.62f, 1.15f); Box(Fixture.Sarcophagus, -14.2f, 13.6f, 1.35f, 0.62f, 1.15f, 180f);
            Post(Fixture.Anubis, -19.6f, 14.8f, 0.6f, 2.6f, 135f); Post(Fixture.Anubis, -19.6f, 10.2f, 0.6f, 2.6f, 60f);
            Post(Fixture.Obelisk, -10f, 13.4f, 0.55f, 3.6f); Post(Fixture.Obelisk, -18.2f, 7.8f, 0.55f, 3.6f);
            Box(Fixture.Stele, -10f, 10.2f, 0.3f, 1.1f, 2.6f, 90f);
            // Armoury.
            Box(Fixture.Rack, 13.2f, 11.4f, 0.3f, 2.3f, 2.6f, 90f);
            Post(Fixture.Armour, 8.6f, 14.8f, 0.5f, 2.4f, 180f); Post(Fixture.Armour, 11f, 14.8f, 0.5f, 2.4f, 180f);
            Post(Fixture.Armour, 20.1f, 8f, 0.5f, 2.4f, 270f); Post(Fixture.Armour, 20.1f, 10.4f, 0.5f, 2.4f, 270f);
            Box(Fixture.Cannon, 9.4f, 11.6f, 0.75f, 1.1f, 1.15f, 180f);
            // Paintings: two hanging walls to slip round.
            Box(Fixture.Partition, 10.4f, -12.2f, 0.2f, 2.4f, 3.2f, 90f); Box(Fixture.Partition, 16.6f, -10.2f, 0.2f, 2.4f, 3.2f, 90f);
            Box(Fixture.Bench, 13.5f, -9.6f, 0.9f, 0.3f, 0.48f); Box(Fixture.Bench, 19.6f, -13.4f, 0.3f, 0.9f, 0.48f, 90f);
            // Loading Bay.
            Box(Fixture.Crates, -18.6f, -8.4f, 1.2f, 1.2f, 2.3f); Box(Fixture.Crate, -13.4f, -10.4f, 0.75f, 0.75f, 1.35f, 0f);
            Box(Fixture.Crates, -9.6f, -8.8f, 1.2f, 1.2f, 2.3f, 90f); Box(Fixture.Shelf, -10.6f, -15.2f, 2.2f, 0.5f, 2.7f);
            Box(Fixture.Forklift, -13.2f, -12.6f, 1.25f, 0.65f, 2.1f);
        }

        public static int RoomAt(Vector2 p) => (p.y < -Inner ? 0 : p.y < Inner ? 1 : 2) * Columns + (p.x < -Inner ? 0 : p.x < Inner ? 1 : 2);

        // ---------------------------------------------------------------- bumping into things

        /// <summary>Push a circle out of whatever it is in. `shut`: how far down each grille is, 0 to 1.</summary>
        public static Vector2 Settle(Vector2 p, float radius, float tall, float[] shut)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool clear = true;
                for (int i = 0; i < Walls.Count; i++) if (Walls[i].Low < tall) clear &= !Push(ref p, radius, Walls[i]);
                for (int i = 0; i < Solids.Count; i++) clear &= !Push(ref p, radius, Solids[i]);
                for (int i = 0; i < Doors; i++) if (Blocks(shut[i], tall)) clear &= !Push(ref p, radius, Grille(i));
                if (clear) break;
            }
            return p;
        }

        /// <summary>Whether someone this tall is stopped by a grille that has come this far down.</summary>
        public static bool Blocks(float shut, float tall) => DoorTall * (1f - shut) < tall;

        static Solid Grille(int door) => new Solid { At = AllDoors[door].At, Half = AllDoors[door].Across ? new Vector2(0.08f, DoorHalf) : new Vector2(DoorHalf, 0.08f), High = DoorTall };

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

        /// <summary>How far along the line from a to b (0 to 1) something solid is, or 1 if nothing is in the way. Grilles don't count.</summary>
        public static float Cast(Vector3 a, Vector3 b)
        {
            float best = 1f;
            var d = b - a;
            foreach (var s in Walls) Meet(s, a, d, ref best);
            foreach (var s in Solids) Meet(s, a, d, ref best);
            return best;
        }

        public static bool Sees(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float best = 1f;
            foreach (var s in Walls) if (Meet(s, a, d, ref best)) return false;
            foreach (var s in Solids) if (Meet(s, a, d, ref best)) return false;
            return true;
        }

        static bool Meet(in Solid s, Vector3 a, Vector3 d, ref float best)
        {
            float from = 0f, to = best;
            if (!Slab(a.y, d.y, s.Low, s.High, ref from, ref to)) return false;
            if (!s.Round)
            {
                if (!Slab(a.x, d.x, s.At.x - s.Half.x, s.At.x + s.Half.x, ref from, ref to) || !Slab(a.z, d.z, s.At.y - s.Half.y, s.At.y + s.Half.y, ref from, ref to)) return false;
            }
            else
            {
                float x = a.x - s.At.x, z = a.z - s.At.y, k = d.x * d.x + d.z * d.z, m = x * d.x + z * d.z, c = x * x + z * z - s.Half.x * s.Half.x, inside = m * m - k * c;
                if (k < 1e-8f) { if (c > 0f) return false; }
                else
                {
                    if (inside <= 0f) return false;
                    float root = Mathf.Sqrt(inside);
                    from = Mathf.Max(from, (-m - root) / k); to = Mathf.Min(to, (-m + root) / k);
                    if (from >= to) return false;
                }
            }
            best = from;
            return true;
        }

        static bool Slab(float a, float d, float low, float high, ref float from, ref float to)
        {
            if (Mathf.Abs(d) < 1e-7f) return a > low && a < high;
            float t0 = (low - a) / d, t1 = (high - a) / d;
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
        public const float Cell = 0.5f, Room = 0.45f;
        public const int Wide = 84, Deep = 64, Cells = Wide * Deep;
        public const float Far = 1e6f;

        static readonly bool[] open = new bool[Cells];
        /// <summary>The door whose opening this cell is in, or -1.</summary>
        static readonly sbyte[] doorway = new sbyte[Cells];
        public static readonly List<int> Floor = new List<int>();

        static Paths()
        {
            var up = new float[Museum.Doors];
            for (int i = 0; i < Cells; i++)
            {
                var p = Point(i);
                open[i] = (Museum.Settle(p, Room, 1.7f, up) - p).sqrMagnitude < 1e-6f;
                if (open[i]) Floor.Add(i);
                doorway[i] = -1;
                for (int d = 0; d < Museum.Doors; d++)
                {
                    var off = p - Museum.AllDoors[d].At;
                    if (Museum.AllDoors[d].Across) off = new Vector2(off.y, off.x);
                    if (Mathf.Abs(off.x) < Museum.DoorHalf && Mathf.Abs(off.y) < 0.6f) doorway[i] = (sbyte)d;
                }
            }
        }

        public static Vector2 Point(int cell) => new Vector2((cell % Wide + 0.5f) * Cell - Museum.East, (cell / Wide + 0.5f) * Cell - Museum.North);

        /// <summary>The nearest open cell.</summary>
        public static int At(Vector2 p)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt((p.x + Museum.East) / Cell), 0, Wide - 1), cy = Mathf.Clamp(Mathf.FloorToInt((p.y + Museum.North) / Cell), 0, Deep - 1);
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

        /// <summary>Walking distances from a point. `shut`: grilles (null = ignore them). `cost`: extra metres for stepping on a cell.</summary>
        public void Measure(Vector2 from, float[] shut = null, float[] cost = null)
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
                        if (shut != null && doorway[n] >= 0 && Museum.Blocks(shut[doorway[n]], 1.7f)) continue;
                        float far = Map[c] + (dx != 0 && dy != 0 ? Cell * 1.4142f : Cell) + (cost != null ? cost[n] : 0f);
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
                int x = Mathf.FloorToInt((p.x + Museum.East) / Cell), y = Mathf.FloorToInt((p.y + Museum.North) / Cell);
                if (x < 0 || y < 0 || x >= Wide || y >= Deep || !open[x + y * Wide]) return false;
            }
            return true;
        }
    }
}
