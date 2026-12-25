using System.Collections.Generic;
using UnityEngine;

namespace Derelict.Sim
{
    /// <summary>What stands on the deck. Each has a model of the same name in Art/DeadAir (see props.py there).</summary>
    public enum Fixture
    {
        Reactor, Console, Tank, Container, Crates, Crate, Barrel, Planter, Pod, Bench, Bunk, Table, Cabinet, Scrubber, Compactor, Bin, Bed, Scanner,
        SuitRack, Helm, Chair, Chart, Locker,
    }

    public enum Room { Engine, Aft, Fore, Bridge, Cargo, Hydro, Shuttle, Quarters, Life, Disposal, Medbay, Eva }

    /// <summary>Something solid: an upright box, or a cylinder if Round. Low is above 0 for what can be crawled under.</summary>
    public struct Solid
    {
        public Vector2 At, Half;
        public float Low, High;
        public bool Round;
    }

    /// <summary>A model standing on the deck. Turn: degrees clockwise from facing port (+z).</summary>
    public struct Placed { public Fixture What; public Vector2 At; public float Turn; }

    /// <summary>A compartment. It has one way to hurt you: an airlock in the hull, or else a steam line. Trap: where that is on the map.</summary>
    public struct Space
    {
        public string Name;
        public Vector2 Low, High, Trap;
        public bool Airlock;
        /// <summary>Where the room's cable leaves the one along the spine.</summary>
        public float Spur;
        public Vector2 Middle => (Low + High) / 2f;
        public float Area => (High.x - Low.x) * (High.y - Low.y);
        public bool Holds(Vector2 p) => p.x >= Low.x && p.x <= High.x && p.y >= Low.y && p.y <= High.y;
    }

    /// <summary>A door or a crawl vent in an inside wall. Across: it's in a wall that runs port to starboard.</summary>
    public struct Gap { public Vector2 At; public bool Across, Vent; public int A, B; public float Half; }

    /// <summary>One of the little control rooms. Hatch: the middle of its door. Way: 1 if you go in heading port, -1 starboard.</summary>
    public struct Booth { public Vector2 Hatch, Low, High; public int Room, Way; public Vector2 Middle => (Low + High) / 2f; }

    /// <summary>
    /// The ship: twelve compartments along a spine, and six control rooms hanging off them. The same every time.
    /// Measured in metres from the bulkhead door in the middle of the spine; a Vector2 here is (x, z): +x is the bow, +z is port.
    /// The Blender scene is built from this too (menu: Tools / 1v1 Arena / Write Dead Air Layout), so change it here first.
    /// </summary>
    public static class Ship
    {
        public const int Rooms = 12, Gaps = 21, Booths = 6, Lockers = 4, Devices = Gaps + Rooms;
        public const float Bow = 24f, Beam = 10f, SpineHalf = 1.5f, WallHalf = 0.15f, WallTall = 2.8f, DoorTall = 2.2f;
        public const float VentTall = 1.05f, VentRoof = 1.2f, VentReach = 0.75f, HatchHalf = 0.55f, HatchTall = 1.95f, AirlockHalf = 1.2f, AirlockTall = 2.3f;
        public const float BoothWide = 3f, BoothDeep = 2.8f;

        public static readonly Space[] AllRooms =
        {
            Make("ENGINE ROOM", -24f, -7f, -16f, 7f, -20f), Make("AFT SPINE", -16f, -1.5f, 0f, 1.5f, -8f),
            Make("FORE SPINE", 0f, -1.5f, 16f, 1.5f, 8f), Make("BRIDGE", 16f, -6f, 24f, 6f, 20f),
            Make("CARGO BAY", -16f, 1.5f, -8f, 10f, -12.5f, -12f), Make("HYDROPONICS", -8f, 1.5f, 0f, 10f, -4f),
            Make("SHUTTLE BAY", 0f, 1.5f, 8f, 10f, 4f, 4f), Make("QUARTERS", 8f, 1.5f, 16f, 10f, 11.5f),
            Make("LIFE SUPPORT", -16f, -10f, -8f, -1.5f, -11.5f), Make("DISPOSAL", -8f, -10f, 0f, -1.5f, -4.5f, -4f),
            Make("MEDBAY", 0f, -10f, 8f, -1.5f, 4f), Make("EVA BAY", 8f, -10f, 16f, -1.5f, 12.5f, 12f),
        };

        public static readonly Gap[] AllGaps =
        {
            Door(-16f, 0f, true, Room.Engine, Room.Aft, 1f), Door(0f, 0f, true, Room.Aft, Room.Fore, 1f), Door(16f, 0f, true, Room.Fore, Room.Bridge, 1f),
            Door(-12.5f, 1.5f, false, Room.Aft, Room.Cargo), Door(-4f, 1.5f, false, Room.Aft, Room.Hydro), Door(4f, 1.5f, false, Room.Fore, Room.Shuttle), Door(11.5f, 1.5f, false, Room.Fore, Room.Quarters),
            Door(-11.5f, -1.5f, false, Room.Life, Room.Aft), Door(-4.5f, -1.5f, false, Room.Disposal, Room.Aft), Door(4f, -1.5f, false, Room.Medbay, Room.Fore), Door(12.5f, -1.5f, false, Room.Eva, Room.Fore),
            Door(-8f, 6.5f, true, Room.Cargo, Room.Hydro), Door(8f, 6.5f, true, Room.Shuttle, Room.Quarters), Door(0f, -6.5f, true, Room.Disposal, Room.Medbay),
            Door(-16f, -4.5f, true, Room.Engine, Room.Life), Door(16f, 4f, true, Room.Quarters, Room.Bridge),
            Vent(-16f, 4.5f, Room.Engine, Room.Cargo), Vent(0f, 7.5f, Room.Hydro, Room.Shuttle), Vent(-8f, -6.5f, Room.Life, Room.Disposal), Vent(8f, -6.5f, Room.Medbay, Room.Eva), Vent(16f, -4f, Room.Eva, Room.Bridge),
        };

        public static readonly Booth[] AllBooths =
        {
            Lair(-20f, 7f, 1, Room.Engine), Lair(-20f, -7f, -1, Room.Engine), Lair(20f, 6f, 1, Room.Bridge), Lair(20f, -6f, -1, Room.Bridge),
            Lair(-4f, 10f, 1, Room.Hydro), Lair(4f, -10f, -1, Room.Medbay),
        };

        /// <summary>Emergency lockers: one suit patch in each. All of them are in rooms with an airlock.</summary>
        public static readonly Placed[] AllLockers = { Kit(-14.6f, 1.9f, 0f), Kit(6.4f, 1.9f, 0f), Kit(-1.9f, -9.6f, 0f), Kit(10f, -1.9f, 180f) };

        /// <summary>Where the intruder comes aboard: one of these, and never next door to the operator.</summary>
        public static readonly Vector2[] Starts = { new Vector2(11.5f, 6.5f), new Vector2(-12f, -6f) };
        public static readonly int[] TooNear = { 2, 1 };

        public static readonly List<Solid> Walls = new List<Solid>(), Solids = new List<Solid>();
        public static readonly List<Placed> Furniture = new List<Placed>();

        static Space Make(string name, float x0, float z0, float x1, float z1, float spur, float? airlock = null)
        {
            var s = new Space { Name = name, Low = new Vector2(x0, z0), High = new Vector2(x1, z1), Spur = spur, Airlock = airlock.HasValue };
            s.Trap = airlock.HasValue ? new Vector2(airlock.Value, z0 > 0f ? Beam : -Beam) : s.Middle;
            return s;
        }

        static Gap Door(float x, float z, bool across, Room a, Room b, float half = 0.8f) => new Gap { At = new Vector2(x, z), Across = across, A = (int)a, B = (int)b, Half = half };
        static Gap Vent(float x, float z, Room a, Room b) => new Gap { At = new Vector2(x, z), Across = true, Vent = true, A = (int)a, B = (int)b, Half = 0.5f };
        static Placed Kit(float x, float z, float turn) => new Placed { What = Fixture.Locker, At = new Vector2(x, z), Turn = turn };

        static Booth Lair(float x, float z, int way, Room room)
        {
            float far = z + way * BoothDeep;
            return new Booth { Hatch = new Vector2(x, z), Way = way, Room = (int)room, Low = new Vector2(x - BoothWide / 2f, Mathf.Min(z, far)), High = new Vector2(x + BoothWide / 2f, Mathf.Max(z, far)) };
        }

        static Ship()
        {
            const float b = Beam, s = SpineHalf;
            Along(-Bow, false, -7f, 7f); Along(7f, true, -Bow, -16f); Along(-7f, true, -Bow, -16f);
            Along(-16f, false, -b, b); Along(0f, false, -b, b); Along(16f, false, -b, b);
            Along(-8f, false, s, b); Along(-8f, false, -b, -s); Along(8f, false, s, b); Along(8f, false, -b, -s);
            Along(s, true, -16f, 16f); Along(-s, true, -16f, 16f); Along(b, true, -16f, 16f); Along(-b, true, -16f, 16f);
            Along(6f, true, 16f, Bow); Along(-6f, true, 16f, Bow); Along(Bow, false, -6f, 6f);
            foreach (var o in AllBooths)
            {
                float back = o.Hatch.y + o.Way * BoothDeep;
                Along(back, true, o.Low.x, o.High.x); Along(o.Low.x, false, o.Low.y, o.High.y); Along(o.High.x, false, o.Low.y, o.High.y);
            }
            foreach (var g in AllGaps)
            {
                if (!g.Vent) continue;
                foreach (int side in new[] { -1, 1 }) Walls.Add(new Solid { At = g.At + new Vector2(0f, side * (g.Half + 0.08f)), Half = new Vector2(VentReach, 0.08f), High = VentRoof });
                Walls.Add(new Solid { At = g.At, Half = new Vector2(VentReach, g.Half), Low = VentTall, High = VentRoof });
            }
            Furnish();
            foreach (var k in AllLockers) Solids.Add(new Solid { At = k.At, Half = new Vector2(0.45f, 0.25f), High = 1.9f });
        }

        /// <summary>A straight wall from a to b, with a hole for everything that opens in it. Flat: it runs along the ship.</summary>
        static void Along(float at, bool flat, float a, float b)
        {
            var holes = new List<(float At, float Half, float Tall)>();
            foreach (var g in AllGaps) if (g.Across != flat) Try(g.At, g.Half, g.Vent ? VentTall : DoorTall);
            if (flat) foreach (var o in AllBooths) Try(o.Hatch, HatchHalf, HatchTall);
            if (flat) foreach (var r in AllRooms) if (r.Airlock) Try(r.Trap, AirlockHalf, AirlockTall);
            holes.Sort((p, q) => p.At.CompareTo(q.At));
            float from = a;
            foreach (var h in holes)
            {
                Piece(from, h.At - h.Half, 0f);
                Piece(h.At - h.Half, h.At + h.Half, h.Tall);
                from = h.At + h.Half;
            }
            Piece(from, b, 0f);

            void Try(Vector2 p, float half, float tall)
            {
                float over = flat ? p.y : p.x, along = flat ? p.x : p.y;
                if (Mathf.Abs(over - at) < 0.01f && along > a && along < b) holes.Add((along, half, tall));
            }

            void Piece(float p, float q, float low)
            {
                if (q - p < 0.01f) return;
                float mid = (p + q) / 2f, half = (q - p) / 2f + (low > 0f ? 0f : 0.0001f);
                Walls.Add(new Solid { At = flat ? new Vector2(mid, at) : new Vector2(at, mid), Half = flat ? new Vector2(half, WallHalf) : new Vector2(WallHalf, half), Low = low, High = WallTall });
            }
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
            // Engine room.
            Post(Fixture.Reactor, -20.6f, 0f, 1.5f, WallTall);
            Box(Fixture.Console, -23.35f, 3f, 0.4f, 0.9f, 1.3f, 90f); Box(Fixture.Console, -23.35f, -3f, 0.4f, 0.9f, 1.3f, 90f);
            Post(Fixture.Tank, -23f, 6f, 0.65f, 2.4f); Post(Fixture.Tank, -23f, -6f, 0.65f, 2.4f);
            // The spine.
            Post(Fixture.Barrel, -14.9f, 0.98f, 0.32f, 0.95f); Post(Fixture.Barrel, 7.6f, -0.98f, 0.32f, 0.95f, 40f);
            // Bridge.
            Box(Fixture.Helm, 22.7f, 0f, 0.6f, 2.1f, 1.15f, 270f);
            Post(Fixture.Chair, 21.4f, 1.1f, 0.36f, 1.3f, 90f); Post(Fixture.Chair, 21.4f, -1.1f, 0.36f, 1.3f, 90f);
            Post(Fixture.Chart, 18.9f, 0f, 0.75f, 0.95f);
            Box(Fixture.Console, 23.35f, 4.7f, 0.4f, 0.9f, 1.3f, 270f); Box(Fixture.Console, 23.35f, -4.7f, 0.4f, 0.9f, 1.3f, 270f);
            // Cargo bay.
            Box(Fixture.Container, -14.4f, 8.5f, 1.25f, 1.15f, 2.3f, 180f); Box(Fixture.Crates, -9.3f, 3f, 0.9f, 0.9f, 1.9f);
            Box(Fixture.Crate, -9.1f, 9f, 0.6f, 0.6f, 1.1f, 90f); Post(Fixture.Barrel, -10.2f, 9.3f, 0.32f, 0.95f);
            // Hydroponics: beds of plants to walk between.
            Box(Fixture.Planter, -6f, 4f, 0.5f, 1.5f, 1.9f, 90f); Box(Fixture.Planter, -2f, 4f, 0.5f, 1.5f, 1.9f, 270f);
            Box(Fixture.Planter, -6.3f, 9.3f, 1.5f, 0.5f, 1.9f, 180f); Box(Fixture.Planter, -1.7f, 9.3f, 1.5f, 0.5f, 1.9f, 180f);
            // Shuttle bay.
            Box(Fixture.Pod, 1.7f, 4.3f, 1f, 1.6f, 1.9f); Box(Fixture.Bench, 7.4f, 3.9f, 0.4f, 0.9f, 1.1f, 270f);
            Box(Fixture.Crate, 7.2f, 9.2f, 0.6f, 0.6f, 1.1f); Post(Fixture.Barrel, 0.7f, 9.4f, 0.32f, 0.95f);
            // Quarters.
            Box(Fixture.Bunk, 9.5f, 9.3f, 1.05f, 0.5f, 2f, 180f); Box(Fixture.Bunk, 14.5f, 9.3f, 1.05f, 0.5f, 2f, 180f);
            Post(Fixture.Table, 13f, 6.2f, 0.6f, 0.75f); Box(Fixture.Cabinet, 9f, 2f, 0.7f, 0.33f, 1.9f);
            // Life support.
            Post(Fixture.Tank, -14.9f, -9f, 0.65f, 2.4f); Post(Fixture.Tank, -13.4f, -9f, 0.65f, 2.4f);
            Box(Fixture.Scrubber, -10f, -9.2f, 1.2f, 0.6f, 2.1f); Box(Fixture.Console, -9f, -2.25f, 0.9f, 0.4f, 1.3f, 180f);
            // Disposal.
            Box(Fixture.Compactor, -6.8f, -9f, 0.95f, 0.8f, 2.1f); Box(Fixture.Bin, -0.8f, -2.3f, 0.5f, 0.5f, 1.2f, 180f); Box(Fixture.Bin, -2f, -2.3f, 0.5f, 0.5f, 1.2f, 180f);
            Box(Fixture.Crates, -6.9f, -2.7f, 0.9f, 0.9f, 1.9f, 90f); Post(Fixture.Barrel, -0.8f, -9.3f, 0.32f, 0.95f);
            // Medbay.
            Box(Fixture.Bed, 1.7f, -3.2f, 0.5f, 1.05f, 0.95f, 180f); Box(Fixture.Bed, 6.4f, -3.2f, 0.5f, 1.05f, 0.95f, 180f);
            Post(Fixture.Scanner, 6.8f, -8.9f, 0.85f, 2.3f); Box(Fixture.Cabinet, 1.2f, -9.5f, 0.7f, 0.33f, 1.9f);
            // EVA bay.
            Box(Fixture.SuitRack, 8.55f, -3.4f, 0.4f, 1.1f, 2.1f, 90f); Box(Fixture.SuitRack, 15.45f, -7.8f, 0.4f, 1.1f, 2.1f, 270f);
            Box(Fixture.Bench, 9.3f, -9.4f, 0.9f, 0.4f, 1.1f); Box(Fixture.Crate, 15.2f, -2.3f, 0.6f, 0.6f, 1.1f);
        }

        /// <summary>The compartment someone is in. A control room counts as part of the one it opens off.</summary>
        public static int RoomAt(Vector2 p)
        {
            for (int i = 0; i < Rooms; i++) if (AllRooms[i].Holds(p)) return i;
            foreach (var o in AllBooths) if (p.x > o.Low.x && p.x < o.High.x && p.y > o.Low.y && p.y < o.High.y) return o.Room;
            int best = 0;
            float gap = float.MaxValue;
            for (int i = 0; i < Rooms; i++)
            {
                var s = AllRooms[i];
                float far = (p - new Vector2(Mathf.Clamp(p.x, s.Low.x, s.High.x), Mathf.Clamp(p.y, s.Low.y, s.High.y))).sqrMagnitude;
                if (far < gap) { gap = far; best = i; }
            }
            return best;
        }

        /// <summary>Where a device is: the doors and vents first, then each room's trap.</summary>
        public static Vector2 DeviceAt(int device) => device < Gaps ? AllGaps[device].At : AllRooms[device - Gaps].Trap;

        /// <summary>The cable from a control room to a device: along its room's spur, down the spine, and up another spur. A light runs along it with every command.</summary>
        public static void Cable(int booth, int device, List<Vector2> into)
        {
            into.Clear();
            var o = AllBooths[booth];
            var to = DeviceAt(device);
            float leave = AllRooms[o.Room].Spur, join;
            into.Add(o.Middle);
            into.Add(new Vector2(leave, o.Hatch.y));
            if (device < Gaps && Mathf.Abs(AllGaps[device].At.y) < 0.1f) join = to.x;
            else
            {
                int room = device >= Gaps ? device - Gaps : AllGaps[device].A <= (int)Room.Bridge ? AllGaps[device].B : AllGaps[device].A;
                join = AllRooms[room].Spur;
            }
            if (Mathf.Abs(join - leave) > 0.1f) { into.Add(new Vector2(leave, 0f)); into.Add(new Vector2(join, 0f)); }
            if (Mathf.Abs(to.y) > 0.1f) into.Add(new Vector2(join, to.y));
            if ((into[into.Count - 1] - to).sqrMagnitude > 0.01f) into.Add(to);
        }

        // ---------------------------------------------------------------- bumping into things

        /// <summary>Push a circle out of whatever it is in. `sim`: for what is open and shut (null = everything open).</summary>
        public static Vector2 Settle(Vector2 p, float radius, float tall, ShipSim sim)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool clear = true;
                for (int i = 0; i < Walls.Count; i++) if (Walls[i].Low < tall) clear &= !Push(ref p, radius, Walls[i]);
                for (int i = 0; i < Solids.Count; i++) clear &= !Push(ref p, radius, Solids[i]);
                if (sim != null)
                {
                    for (int i = 0; i < Gaps; i++) if (sim.Blocked(i)) clear &= !Push(ref p, radius, Panel(AllGaps[i].At, AllGaps[i].Half, AllGaps[i].Across));
                    for (int i = 0; i < Booths; i++) if (!sim.Opened[i]) clear &= !Push(ref p, radius, Panel(AllBooths[i].Hatch, HatchHalf, false));
                }
                for (int i = 0; i < Rooms; i++) if (AllRooms[i].Airlock && (sim == null || sim.Outer[i] < 0.5f)) clear &= !Push(ref p, radius, Panel(AllRooms[i].Trap, AirlockHalf, false));
                if (clear) break;
            }
            return p;
        }

        static Solid Panel(Vector2 at, float half, bool across) => new Solid { At = at, Half = across ? new Vector2(0.08f, half) : new Vector2(half, 0.08f), High = DoorTall };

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

        /// <summary>Is someone here in the crawlway of a vent, where they can't stand up? Which one, or -1.</summary>
        public static int VentAt(Vector2 p)
        {
            for (int i = 0; i < Gaps; i++)
            {
                if (!AllGaps[i].Vent) continue;
                var d = p - AllGaps[i].At;
                if (Mathf.Abs(d.x) < VentReach + Rules.Radius && Mathf.Abs(d.y) < AllGaps[i].Half) return i;
            }
            return -1;
        }
    }

    /// <summary>The operator's screen, in its own pixels: 320 by 240 with the map in the middle. y goes down.</summary>
    public static class Scope
    {
        public const int Wide = 320, High = 240;
        public const float PerMetre = 6f;
        public static readonly Vector2 Middle = new Vector2(160f, 116f);

        public static Vector2 Pixel(Vector2 deck) => new Vector2(Middle.x + deck.x * PerMetre, Middle.y - deck.y * PerMetre);
        public static Vector2 Deck(Vector2 pixel) => new Vector2((pixel.x - Middle.x) / PerMetre, (Middle.y - pixel.y) / PerMetre);

        /// <summary>The device the cursor is on, or -1.</summary>
        public static int Under(Vector2 cursor)
        {
            int best = -1;
            float gap = Rules.Grab;
            for (int i = 0; i < Ship.Devices; i++)
            {
                float far = (Pixel(Ship.DeviceAt(i)) - cursor).magnitude;
                if (far < gap) { gap = far; best = i; }
            }
            return best;
        }

        /// <summary>The room the cursor is in, or -1.</summary>
        public static int RoomUnder(Vector2 cursor)
        {
            var p = Deck(cursor);
            for (int i = 0; i < Ship.Rooms; i++) if (Ship.AllRooms[i].Holds(p)) return i;
            return -1;
        }
    }

    /// <summary>
    /// The deck as a grid, for finding the way about. Measure() fills a map of walking distances from a point;
    /// Next() reads the way back to it out of that map.
    /// </summary>
    public sealed class Paths
    {
        public const float Cell = 0.5f, Room = 0.34f, Far = 1e6f;
        public const int Wide = 101, Deep = 55, Cells = Wide * Deep;

        static readonly bool[] open = new bool[Cells];
        /// <summary>The door or vent this cell is in, or -1; and for a hatch, the control room behind it plus Ship.Gaps.</summary>
        static readonly sbyte[] doorway = new sbyte[Cells];
        public static readonly List<int> Floor = new List<int>();

        static Paths()
        {
            for (int i = 0; i < Cells; i++)
            {
                var p = Point(i);
                int vent = Ship.VentAt(p);
                open[i] = Inside(p) && (Ship.Settle(p, Room, vent >= 0 ? Rules.DuckTall : 1.7f, null) - p).sqrMagnitude < 1e-6f;
                if (open[i]) Floor.Add(i);
                doorway[i] = (sbyte)vent;
                for (int d = 0; d < Ship.Gaps; d++) if (!Ship.AllGaps[d].Vent && In(p, Ship.AllGaps[d].At, Ship.AllGaps[d].Across, Ship.AllGaps[d].Half)) doorway[i] = (sbyte)d;
                for (int b = 0; b < Ship.Booths; b++) if (In(p, Ship.AllBooths[b].Hatch, false, Ship.HatchHalf)) doorway[i] = (sbyte)(Ship.Gaps + b);
            }
        }

        static bool Inside(Vector2 p)
        {
            foreach (var r in Ship.AllRooms) if (r.Holds(p)) return true;
            foreach (var o in Ship.AllBooths) if (p.x > o.Low.x && p.x < o.High.x && p.y >= o.Low.y && p.y <= o.High.y) return true;
            return false;
        }

        static bool In(Vector2 p, Vector2 at, bool across, float half)
        {
            var d = p - at;
            return Mathf.Abs(across ? d.y : d.x) < half && Mathf.Abs(across ? d.x : d.y) < 0.3f;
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

        /// <summary>Walking distances from a point. `gaps`: extra metres to get through each door and vent, then each hatch. `rooms`: extra for each step in a room.</summary>
        public void Measure(Vector2 from, float[] gaps = null, float[] rooms = null)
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
                float extra = rooms != null ? rooms[Home(c)] : 0f;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0 || x + dx < 0 || x + dx >= Wide || y + dy < 0 || y + dy >= Deep) continue;
                        int n = c + dx + dy * Wide;
                        if (!open[n] || dx != 0 && dy != 0 && (!open[c + dx] || !open[c + dy * Wide])) continue;
                        float far = Map[c] + (dx != 0 && dy != 0 ? Cell * 1.4142f : Cell) * (1f + extra);
                        if (gaps != null && doorway[n] >= 0 && doorway[c] != doorway[n]) far += gaps[doorway[n]];
                        if (far >= Map[n] - 1e-4f || count >= heap.Length) continue;
                        Map[n] = far;
                        Add(n, far);
                    }
            }
        }

        static sbyte[] home;
        static int Home(int cell)
        {
            if (home == null)
            {
                home = new sbyte[Cells];
                for (int i = 0; i < Cells; i++) home[i] = (sbyte)Ship.RoomAt(Point(i));
            }
            return home[cell];
        }

        public float To(Vector2 p) => Map[At(p)];

        /// <summary>From p, the furthest point on the way to where Measure() started that can be walked to in a straight line.</summary>
        public Vector2 Next(Vector2 p, float ahead = 4f)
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
