using System.Collections.Generic;
using UnityEngine;

namespace Moon.Sim
{
    public enum RoofKind { Gable, Hip, Skirt }
    public enum LampKind { Floor, Hanging, Stone }

    /// <summary>
    /// A house on a grid of one metre bays. Its walls are written out a letter per metre, west to east or south to north:
    /// P plaster, S paper that stays put, D sliding paper doors (always two together), W sliding wooden doors (likewise),
    /// L lattice window, '.' nothing. It is what both the game and the Blender script build from.
    /// </summary>
    public sealed class House
    {
        public string Name;
        public int X, Z, Wide, Deep;
        public float Floor = 0.5f, High = 2.6f;
        public string South, North, West, East;
        public readonly List<Wall> Inner = new List<Wall>();
        public RoofKind Roof;
        public float Eave = 0.9f, Pitch = 0.5f;
        /// <summary>No ceiling: the roof can be seen from below.</summary>
        public bool Lofty;
        /// <summary>The wall is this thick.</summary>
        public float Thick = 0.12f;
        /// <summary>Upstairs, standing on another house.</summary>
        public bool Upper;
        /// <summary>How far the floor sticks out as a veranda: south, north, west, east.</summary>
        public Vector4 Porch;
        /// <summary>For a skirt: how far in the walls of the floor above are.</summary>
        public float Inset = 1f;

        public float Top => Floor + High;
        public const float Door = 2f, Sheet = 0.22f, Sill = 0.8f;

        /// <summary>A wall inside: along x at depth At, or along z.</summary>
        public struct Wall { public bool AlongX; public int At, From; public string Bays; }

        public House Add(bool alongX, int at, int from, string bays) { Inner.Add(new Wall { AlongX = alongX, At = at, From = from, Bays = bays }); return this; }
    }

    /// <summary>A room is a box of air. Light from a lamp stays in it but for what comes through its walls.</summary>
    public sealed class Room
    {
        public Vector3 Min, Max;
        public int House;
        public bool Has(Vector3 p, float slack = 0f) =>
            p.x > Min.x - slack && p.x < Max.x + slack && p.z > Min.z - slack && p.z < Max.z + slack && p.y > Min.y - slack && p.y < Max.y + slack;
    }

    public sealed class Lamp
    {
        public Vector3 At;
        public LampKind Kind;
        /// <summary>The room it stands in, or -1 for out in the open.</summary>
        public int Room = -1;
        public bool Lit;
        /// <summary>How far its light gets.</summary>
        public float Reach;
    }

    /// <summary>Something that stands about. Size is its solid part; the model is made to fit.</summary>
    public struct Prop { public string Name; public Vector3 At, Size; public float Yaw; }

    /// <summary>
    /// The whole place, as it was built: nothing in here changes during a match (see World for what does).
    /// x is east, z is north; the street runs along x = 0, the stream along z = 0.
    /// </summary>
    public sealed class Village
    {
        public const float X = 28f, Z = 22f, Bank = 2.2f, Bed = -0.9f, Water = -0.45f;

        public readonly List<House> Houses = new List<House>();
        public readonly List<Room> Rooms = new List<Room>();
        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Panel> Panels = new List<Panel>();
        public readonly List<Line> Lines = new List<Line>();
        public readonly List<Lamp> Lamps = new List<Lamp>();
        public readonly List<Prop> Props = new List<Prop>();

        static Village place;
        public static Village Place => place ?? (place = new Village());

        public static readonly Vector3 SouthGate = new Vector3(0f, 0f, -20f), NorthGate = new Vector3(0f, 0f, 20f);
        public static Vector3 Spawn(int who) => who == 0 ? SouthGate : NorthGate;

        Village()
        {
            Ground();
            Inn();
            TeaHouse();
            Storehouse();
            Dojo();
            Residence();
            foreach (var h in Houses) Build(h);
            Outside();
            Crossings();
            Trees();
            foreach (var p in Panels) for (int j = 0; j < Panels.Count; j++)
                if (p.Slides != 0 && Panels[j].Slides == -p.Slides && Panels[j].AlongX == p.AlongX && (Panels[j].Foot - p.Foot - p.Way * -p.Slides).sqrMagnitude < 0.01f) p.Pair = j;
        }

        // ------------------------------------------------------------------ the ground

        void Ground()
        {
            Box(-X - 6f, -4f, Bank, X + 6f, 0f, Z + 6f, Stuff.Earth);
            Box(-X - 6f, -4f, -Z - 6f, X + 6f, 0f, -Bank, Stuff.Earth);
            Box(-X - 6f, -4f, -Bank, X + 6f, Bed, Bank, Stuff.Water);
            // A plastered wall with a tiled top goes all the way round.
            foreach (int s in new[] { -1, 1 })
            {
                Fence(new Vector3(-X, 0f, s * Z), new Vector3(-3f, 0f, s * Z), 2.5f);
                Fence(new Vector3(3f, 0f, s * Z), new Vector3(X, 0f, s * Z), 2.5f);
                Fence(new Vector3(s * X, 0f, -Z), new Vector3(s * X, 0f, -Bank), 2.5f);
                Fence(new Vector3(s * X, 0f, Bank), new Vector3(s * X, 0f, Z), 2.5f);
                Gate(s * Z);
            }
        }

        void Fence(Vector3 a, Vector3 b, float high)
        {
            bool x = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float t = 0.16f, cap = 0.3f;
            Vector3 w = x ? new Vector3(0f, 0f, t) : new Vector3(t, 0f, 0f), c = x ? new Vector3(0f, 0f, cap) : new Vector3(cap, 0f, 0f);
            Vector3 lo = Vector3.Min(a, b), hi = Vector3.Max(a, b);
            Solids.Add(Solid.Box(lo - w, hi + w + Vector3.up * (high - 0.2f), Stuff.Plaster));
            Vector3 up = Vector3.up * (high - 0.2f), top = Vector3.up * high;
            Vector3 e = x ? new Vector3(0f, 0f, 0.13f) : new Vector3(0.13f, 0f, 0f);
            Solids.Add(Solid.Hull(Stuff.Tile, lo - c + up, hi - c + up, lo + c + up, hi + c + up, lo - e + top, hi - e + top, lo + e + top, hi + e + top));
            Thin();
            Lines.Add(new Line { A = lo + top, B = hi + top, Kind = LineKind.Rail });
            Props.Add(new Prop { Name = "Fence", At = (a + b) * 0.5f, Size = new Vector3(x ? hi.x - lo.x : hi.z - lo.z, high, t * 2f), Yaw = x ? 0f : 90f });
        }

        /// <summary>The way in, at either end of the street: two posts and a small roof that can be stood on.</summary>
        void Gate(float z)
        {
            Prop("Gate", new Vector3(0f, 0f, z), new Vector3(6f, 3.9f, 1.8f), 0f);
            foreach (int s in new[] { -1, 1 }) Box(s * 2.6f - 0.18f, 0f, z - 0.18f, s * 2.6f + 0.18f, 3.2f, z + 0.18f, Stuff.Wood);
            Box(-3f, 2.75f, z - 0.12f, 3f, 3.05f, z + 0.12f, Stuff.Wood);
            foreach (int s in new[] { -1, 1 })
                Solids.Add(Solid.Sheet(new Vector3(-3.3f, 3.85f, z), new Vector3(3.3f, 3.85f, z), new Vector3(-3.3f, 3.3f, z + s * 1.1f), new Vector3(3.3f, 3.3f, z + s * 1.1f), 0.2f, Stuff.Tile));
            // The gate itself is shut.
            Box(-2.45f, 0f, z - 0.08f, 2.45f, 2.75f, z + 0.08f, Stuff.Wood);
        }

        // ------------------------------------------------------------------ the houses

        void Inn()
        {
            var g = new House
            {
                Name = "Inn", X = -19, Z = -16, Wide = 14, Deep = 9, High = 2.4f, Roof = RoofKind.Skirt, Pitch = 0.36f, Porch = new Vector4(0f, 1.2f, 0f, 1.2f),
                South = "PPLPPPSDDSPLPP", North = "PSDDSPSSDDSSPP", West = "PPLPPWWPP", East = "PSSDDSSPP",
            };
            g.Add(false, 5, 0, "PDDSSSDDP").Add(true, 5, 5, "SSDDSSDDS");
            Houses.Add(g);
            var u = new House
            {
                Name = "InnTop", X = -18, Z = -15, Wide = 12, Deep = 7, Floor = 3.3f, High = 2.4f, Roof = RoofKind.Hip, Upper = true,
                South = "PSDDSPPSDDSP", North = "PSDDSPPSDDSP", West = "PPLLLPP", East = "PSSDDSP",
            };
            u.Add(false, 4, 0, "PDDSDDP").Add(true, 3, 4, "SSDDSSSS");
            Houses.Add(u);
            int gi = 0, ui = 1;
            Lamp(LampKind.Hanging, -16.4f, 2.35f, -14.3f, Room(gi, 0, 0, 5, 9, 3.05f), true);
            Lamp(LampKind.Floor, -10.6f, 0.5f, -13.6f, Room(gi, 5, 0, 14, 5, 3.05f), true);
            Lamp(LampKind.Floor, -8.2f, 0.5f, -9.2f, Room(gi, 5, 5, 14, 9, 3.05f), true);
            Room(ui, 0, 0, 4, 7);
            Lamp(LampKind.Floor, -8.2f, 3.3f, -13.4f, Room(ui, 4, 0, 12, 3), false);
            Lamp(LampKind.Floor, -11.4f, 3.3f, -10.2f, Room(ui, 4, 3, 12, 7), true);
            // The floor upstairs, round the hole the stairs come up through; and the stairs.
            Box(-16.4f, 3.1f, -15f, -6f, 3.3f, -8f, Stuff.Wood);
            Box(-18f, 3.1f, -15f, -16.4f, 3.3f, -13f, Stuff.Wood);
            Box(-18f, 3.1f, -8.5f, -16.4f, 3.3f, -8f, Stuff.Wood);
            Solids.Add(Solid.Sheet(new Vector3(-17.8f, 0.5f, -8.6f), new Vector3(-16.6f, 0.5f, -8.6f), new Vector3(-17.8f, 3.3f, -13f), new Vector3(-16.6f, 3.3f, -13f), 0.3f, Stuff.Wood));
            Prop("Stairs", new Vector3(-17.2f, 0.5f, -10.8f), new Vector3(1.2f, 2.8f, 4.4f), 180f);
            Prop("Rail", new Vector3(-16.35f, 3.3f, -10.75f), new Vector3(4.4f, 0.8f, 0.08f), 90f, Stuff.Wood);
            Prop("Table", new Vector3(-7.4f, 0.5f, -13.4f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Table", new Vector3(-11.8f, 0.5f, -8.9f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Stove", new Vector3(-18.2f, 0.5f, -14.9f), new Vector3(1f, 0.75f, 1.8f), 0f, Stuff.Plaster);
            Prop("Barrel", new Vector3(-14.7f, 0.5f, -15.3f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-14.7f, 0.5f, -14.6f), new Vector3(0.62f, 0.85f, 0.62f), 40f, Stuff.Wood);
            Prop("Screen", new Vector3(-12.6f, 3.3f, -9.1f), new Vector3(1.8f, 1.5f, 0.1f), 20f);
            Prop("Bed", new Vector3(-7.4f, 3.3f, -9.3f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Bed", new Vector3(-12.4f, 3.3f, -13.6f), new Vector3(1f, 0.16f, 2f), 90f);
        }

        void TeaHouse()
        {
            var h = new House
            {
                Name = "Tea", X = 5, Z = -13, Wide = 10, Deep = 7, Roof = RoofKind.Gable, Porch = new Vector4(0f, 1.2f, 1.2f, 0f),
                South = "PLLPSDDSPP", North = "PSSDDSSSSP", West = "PSDDSSP", East = "PPWWPLP",
            };
            h.Add(false, 6, 0, "SDDSSSP");
            int i = Houses.Count;
            Houses.Add(h);
            Lamp(LampKind.Floor, 8.2f, 0.5f, -9.2f, Room(i, 0, 0, 6, 7), true);
            Lamp(LampKind.Hanging, 13f, 2.45f, -10.4f, Room(i, 6, 0, 10, 7), true);
            Prop("Table", new Vector3(7.4f, 0.5f, -11.4f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Table", new Vector3(9.8f, 0.5f, -8f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Shelf", new Vector3(12.6f, 0.5f, -6.45f), new Vector3(2f, 1.7f, 0.5f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(14.4f, 0.5f, -12.4f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
        }

        void Storehouse()
        {
            var h = new House
            {
                Name = "Kura", X = 19, Z = -19, Wide = 6, Deep = 6, Floor = 0.3f, High = 4.2f, Thick = 0.3f, Eave = 0.7f, Pitch = 0.55f, Roof = RoofKind.Gable,
                South = "PPPPPP", North = "PPWWPP", West = "PPLLPP", East = "PPPPPP",
            };
            int i = Houses.Count;
            Houses.Add(h);
            Lamp(LampKind.Hanging, 22f, 2.7f, -15.4f, Room(i, 0, 0, 6, 6), false);
            // A loft over the back half, with crates to get up by.
            Box(19.2f, 2.5f, -18.8f, 24.8f, 2.65f, -16.4f, Stuff.Wood);
            Prop("Loft", new Vector3(22f, 2.5f, -17.6f), new Vector3(5.6f, 0.15f, 2.4f), 0f);
            Prop("Crate", new Vector3(24.1f, 0.3f, -15.2f), new Vector3(1.1f, 1f, 1.1f), 0f, Stuff.Wood);
            Prop("Crate", new Vector3(20f, 0.3f, -16.6f), new Vector3(0.9f, 0.9f, 0.9f), 12f, Stuff.Wood);
            Prop("Sacks", new Vector3(20.2f, 0.3f, -18.2f), new Vector3(1.6f, 0.8f, 0.9f), 0f, Stuff.Straw);
        }

        void Dojo()
        {
            var h = new House
            {
                Name = "Dojo", X = 6, Z = 6, Wide = 14, Deep = 10, High = 3.9f, Lofty = true, Roof = RoofKind.Gable, Eave = 1f, Porch = new Vector4(1.3f, 0f, 1.3f, 0f),
                South = "PSSDDSSSSDDSSP", North = "PPLLPPLLPPLLPP", West = "PPSSDDSSPP", East = "PPPPWWPPPP",
            };
            h.Add(false, 10, 0, "SSDDSSSDDS").Add(true, 5, 10, "SDDS");
            int i = Houses.Count;
            Houses.Add(h);
            int hall = Room(i, 0, 0, 10, 10, 6.6f);
            Lamp(LampKind.Floor, 8f, 0.5f, 8f, hall, true);
            Lamp(LampKind.Floor, 14.4f, 0.5f, 14.4f, hall, true);
            Lamp(LampKind.Floor, 18.6f, 0.5f, 8.2f, Room(i, 10, 0, 14, 5, 6.2f), true);
            Lamp(LampKind.Floor, 18.6f, 0.5f, 13.9f, Room(i, 10, 5, 14, 10, 6.2f), false);
            // Beams across the hall, to cross it unseen.
            for (int b = 0; b < 3; b++)
            {
                float z = 8.4f + b * 2.6f;
                Box(6f, 3.3f, z - 0.11f, 16f, 3.56f, z + 0.11f, Stuff.Wood);
                Thin();
                Lines.Add(new Line { A = new Vector3(6.2f, 3.56f, z), B = new Vector3(15.8f, 3.56f, z), Kind = LineKind.Beam });
            }
            Prop("Rack", new Vector3(11f, 0.5f, 15.7f), new Vector3(2.4f, 1.5f, 0.4f), 0f, Stuff.Wood);
            Prop("Dummy", new Vector3(12.9f, 0.5f, 11f), new Vector3(0.4f, 1.7f, 0.4f), 0f, Stuff.Straw);
            Prop("Drum", new Vector3(7.1f, 0.5f, 15.1f), new Vector3(1f, 1.5f, 1f), 135f, Stuff.Wood);
            Prop("Crate", new Vector3(16.8f, 0.5f, 15.2f), new Vector3(0.9f, 0.9f, 0.9f), 5f, Stuff.Wood);
        }

        void Residence()
        {
            var h = new House
            {
                Name = "Home", X = -19, Z = 6, Wide = 13, Deep = 9, Roof = RoofKind.Hip, Porch = new Vector4(1.3f, 0f, 0f, 1.2f),
                South = "PSDDSSPSSDDSP", North = "PPLLPSDDSPLLP", West = "PPSDDSPPP", East = "PSSDDSSPP",
            };
            h.Add(false, 7, 0, "SDDSPSDDS").Add(true, 4, 0, "SSSDDSS").Add(true, 5, 7, "SDDSSS");
            int i = Houses.Count;
            Houses.Add(h);
            Lamp(LampKind.Floor, -17.2f, 0.5f, 8.7f, Room(i, 0, 0, 7, 4), true);
            Lamp(LampKind.Floor, -13.4f, 0.5f, 13.6f, Room(i, 0, 4, 7, 9), false);
            Lamp(LampKind.Floor, -10.8f, 0.5f, 7.4f, Room(i, 7, 0, 13, 5), true);
            Lamp(LampKind.Hanging, -9f, 2.45f, 13f, Room(i, 7, 5, 13, 9), true);
            Prop("Table", new Vector3(-9.6f, 0.5f, 8.6f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Screen", new Vector3(-14f, 0.5f, 7.2f), new Vector3(1.8f, 1.5f, 0.1f), -25f);
            Prop("Bed", new Vector3(-16f, 0.5f, 12.6f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Bed", new Vector3(-17.6f, 0.5f, 12.6f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Stove", new Vector3(-6.8f, 0.5f, 14f), new Vector3(1f, 0.75f, 1.6f), 0f, Stuff.Plaster);
            Prop("Shelf", new Vector3(-11.4f, 0.5f, 14.55f), new Vector3(1.6f, 1.7f, 0.5f), 0f, Stuff.Wood);
        }

        // ------------------------------------------------------------------ building one

        void Build(House h)
        {
            int i = Houses.IndexOf(h);
            float x0 = h.X, z0 = h.Z, x1 = h.X + h.Wide, z1 = h.Z + h.Deep, y = h.Floor;
            if (!h.Upper)
            {
                Box(x0 - h.Thick * 0.5f, 0f, z0 - h.Thick * 0.5f, x1 + h.Thick * 0.5f, y, z1 + h.Thick * 0.5f, Stuff.Wood);
                var p = h.Porch;
                if (p.x > 0f) Box(x0 - p.z, 0f, z0 - p.x, x1 + p.w, y - 0.06f, z0, Stuff.Wood);
                if (p.y > 0f) Box(x0 - p.z, 0f, z1, x1 + p.w, y - 0.06f, z1 + p.y, Stuff.Wood);
                if (p.z > 0f) Box(x0 - p.z, 0f, z0, x0, y - 0.06f, z1, Stuff.Wood);
                if (p.w > 0f) Box(x1, 0f, z0, x1 + p.w, y - 0.06f, z1, Stuff.Wood);
            }
            Row(h, i, h.South, true, new Vector3(x0, y, z0), h.Thick);
            Row(h, i, h.North, true, new Vector3(x0, y, z1), h.Thick);
            Row(h, i, h.West, false, new Vector3(x0, y, z0), h.Thick);
            Row(h, i, h.East, false, new Vector3(x1, y, z0), h.Thick);
            foreach (var w in h.Inner)
                Row(h, i, w.Bays, w.AlongX, w.AlongX ? new Vector3(x0 + w.From, y, z0 + w.At) : new Vector3(x0 + w.At, y, z0 + w.From), 0.1f);
            Roofs(h);
        }

        void Row(House h, int house, string bays, bool x, Vector3 at, float thick)
        {
            Vector3 way = x ? Vector3.right : Vector3.forward, side = (x ? Vector3.forward : Vector3.right) * (thick * 0.5f);
            void Piece(int from, int to, float lo, float hi, bool open = false) =>
                Solids.Add(Open(Solid.Box(at + way * from - side + Vector3.up * lo, at + way * to + side + Vector3.up * hi, open ? Stuff.Wood : Stuff.Plaster), open));
            for (int i = 0; i < bays.Length;)
            {
                int j = i;
                while (j < bays.Length && bays[j] == bays[i]) j++;
                char c = bays[i];
                if (c == 'P') Piece(i, j, 0f, h.High);
                if (c == 'L') { Piece(i, j, 0f, House.Sill); Piece(i, j, House.Sill, House.Door, true); }
                if (c == 'S' || c == 'D' || c == 'W')
                    for (int k = i; k < j; k++)
                        Panels.Add(new Panel
                        {
                            Foot = at + way * (k + 0.5f), AlongX = x, High = House.Door, House = house, Wood = c == 'W',
                            Slides = c == 'S' ? 0 : (k - i) % 2 == 0 ? -1 : 1,
                        });
                i = j;
            }
            // What is over the openings, in one piece from wall to wall.
            for (int i = 0; i < bays.Length;)
            {
                if (bays[i] == 'P') { i++; continue; }
                int j = i;
                while (j < bays.Length && bays[j] != 'P') j++;
                Piece(i, j, House.Door, h.High);
                i = j;
            }
        }

        static Solid Open(Solid s, bool open) { s.Open = open; return s; }

        void Roofs(House h)
        {
            float x0 = h.X - h.Eave, z0 = h.Z - h.Eave, x1 = h.X + h.Wide + h.Eave, z1 = h.Z + h.Deep + h.Eave;
            float eave = h.Top + House.Sheet - h.Eave * h.Pitch;
            void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Solids.Add(Solid.Sheet(a, b, c, d, House.Sheet, Stuff.Tile));
            if (h.Roof == RoofKind.Skirt)
            {
                float run = h.Eave + h.Inset, top = eave + run * h.Pitch;
                Vector3 a = new Vector3(x0, eave, z0), b = new Vector3(x1, eave, z0), c = new Vector3(x1, eave, z1), d = new Vector3(x0, eave, z1);
                Vector3 e = new Vector3(x0 + run, top, z0 + run), f = new Vector3(x1 - run, top, z0 + run), g = new Vector3(x1 - run, top, z1 - run), i = new Vector3(x0 + run, top, z1 - run);
                Sheet(a, b, f, e); Sheet(b, c, g, f); Sheet(c, d, i, g); Sheet(d, a, e, i);
                return;
            }
            bool x = h.Wide >= h.Deep;
            float half = (x ? h.Deep : h.Wide) * 0.5f + h.Eave, ridge = eave + half * h.Pitch, inn = h.Roof == RoofKind.Hip ? half : 0f;
            Vector3 mid = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
            float along = ((x ? x1 - x0 : z1 - z0) * 0.5f);
            Vector3 P(float u, float v, float y) => mid + (x ? new Vector3(u, y, v) : new Vector3(v, y, u));
            Vector3 r0 = P(-along + inn, 0f, ridge), r1 = P(along - inn, 0f, ridge);
            foreach (int s in new[] { -1, 1 })
            {
                Sheet(P(-along, s * half, eave), P(along, s * half, eave), r1, r0);
                if (inn > 0f) Sheet(P(s * along, -half, eave), P(s * along, half, eave), s < 0 ? r0 : r1, s < 0 ? r0 : r1);
                else
                {
                    // The gable: what the roof leaves open at either end.
                    float u = s * (along - h.Eave), t = h.Thick * 0.5f, low = h.Top, w = half - h.Eave, peak = ridge - House.Sheet;
                    Solids.Add(Solid.Hull(Stuff.Plaster, P(u - t, -w, low), P(u - t, w, low), P(u - t, 0f, peak), P(u + t, -w, low), P(u + t, w, low), P(u + t, 0f, peak)));
                }
            }
            if (!h.Lofty) Box(h.X, h.Top - 0.02f, h.Z, h.X + h.Wide, h.Top + 0.04f, h.Z + h.Deep, Stuff.Wood);
        }

        // ------------------------------------------------------------------ out of doors

        void Outside()
        {
            // Along the street
            Prop("Well", new Vector3(-3.4f, 0f, -4.6f), new Vector3(1.5f, 0.85f, 1.5f), 0f, Stuff.Stone);
            Prop("Cart", new Vector3(2.9f, 0f, -14.6f), new Vector3(1.5f, 0.95f, 2.6f), 24f, Stuff.Wood);
            Prop("Barrel", new Vector3(-3.6f, 0f, -16.4f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-3.5f, 0f, -17.3f), new Vector3(0.7f, 0.95f, 0.7f), 30f, Stuff.Wood);
            Prop("Barrel", new Vector3(-4.3f, 0f, -16.9f), new Vector3(0.7f, 0.95f, 0.7f), 70f, Stuff.Wood);
            Stall(new Vector3(2.9f, 0f, 14.4f), 90f);
            Stall(new Vector3(-4.1f, 0f, 9.2f), -90f);
            Prop("Crate", new Vector3(3.9f, 0f, 17.4f), new Vector3(1f, 1f, 1f), 8f, Stuff.Wood);
            Prop("Crate", new Vector3(2.8f, 0f, 17.7f), new Vector3(0.9f, 0.9f, 0.9f), -14f, Stuff.Wood);
            // Behind the tea house: a way up onto it, and across to the storehouse
            Prop("Crate", new Vector3(16f, 0f, -8f), new Vector3(1.1f, 1.1f, 1.1f), 0f, Stuff.Wood);
            Prop("Crate", new Vector3(16f, 1.1f, -8f), new Vector3(0.9f, 0.9f, 0.9f), 10f, Stuff.Wood);
            Prop("Crate", new Vector3(16f, 0f, -9.3f), new Vector3(1.1f, 1.1f, 1.1f), 4f, Stuff.Wood);
            Prop("Straw", new Vector3(22.5f, 0f, -8.6f), new Vector3(2.6f, 1.1f, 1.6f), 15f, Stuff.Straw);
            Prop("Straw", new Vector3(24.6f, 0f, -9.4f), new Vector3(1.7f, 0.8f, 1.3f), -30f, Stuff.Straw);
            Prop("Wood", new Vector3(-20.6f, 0f, -11f), new Vector3(3f, 1.2f, 0.9f), 90f, Stuff.Wood);
            Prop("Wood", new Vector3(8.5f, 0f, 17.1f), new Vector3(3f, 1.2f, 0.9f), 0f, Stuff.Wood);
            Fence(new Vector3(-19f, 0f, 15f), new Vector3(-19f, 0f, 18.6f), 1.8f);
            Fence(new Vector3(20f, 0f, 9f), new Vector3(24.4f, 0f, 9f), 1.8f);
            Fence(new Vector3(-28f, 0f, 9.4f), new Vector3(-22.4f, 0f, 9.4f), 1.8f);
            Fence(new Vector3(-6f, 0f, 15f), new Vector3(-3.4f, 0f, 15f), 1.8f);
            Fence(new Vector3(15f, 0f, -16.4f), new Vector3(15f, 0f, -13f), 1.8f);
            Fence(new Vector3(-24.6f, 0f, -7f), new Vector3(-19.6f, 0f, -7f), 1.8f);

            Shrine();
            Tower();

            // Lamps out in the open
            Toro(-2.4f, -4.1f, true);
            Toro(2.4f, 4.1f, true);
            Toro(-22.4f, 13f, false);
            Toro(-26f, 13f, true);
            Toro(17.4f, -4f, false);
            Lamp(LampKind.Hanging, -4.4f, 2.05f, -11.5f, -1, true);
            Lamp(LampKind.Hanging, 4.4f, 2.1f, -9.5f, -1, true);
            Lamp(LampKind.Hanging, 5f, 2.6f, 11f, -1, true);
            Lamp(LampKind.Hanging, -5.2f, 2.2f, 10.5f, -1, false);
        }

        void Stall(Vector3 at, float yaw)
        {
            Prop("Stall", at, new Vector3(2.4f, 0.85f, 0.9f), yaw, Stuff.Wood);
            Vector3 f = Solid.Dir(yaw), r = Solid.Dir(yaw + 90f), b = at - f * 0.75f;
            Solids.Add(Solid.Sheet(b - r * 1.4f + Vector3.up * 2.95f, b + r * 1.4f + Vector3.up * 2.95f, b - r * 1.4f + f * 1.7f + Vector3.up * 2.7f, b + r * 1.4f + f * 1.7f + Vector3.up * 2.7f, 0.1f, Stuff.Straw));
            foreach (int s in new[] { -1, 1 }) Solids.Add(Solid.Post(b + r * (1.25f * s), 0.05f, 0.05f, 2.9f, 4, Stuff.Wood));
        }

        void Shrine()
        {
            Box(-26.2f, 0f, 15.6f, -22.2f, 0.45f, 19.6f, Stuff.Stone);
            Prop("Shrine", new Vector3(-24.2f, 0.45f, 18f), new Vector3(2.2f, 2.1f, 1.8f), 180f, Stuff.Wood);
            foreach (int s in new[] { -1, 1 })
                Solids.Add(Solid.Sheet(new Vector3(-24.2f, 3.5f, 16.3f), new Vector3(-24.2f, 3.5f, 19.4f), new Vector3(-24.2f + s * 1.9f, 2.35f, 16.3f), new Vector3(-24.2f + s * 1.9f, 2.35f, 19.4f), 0.2f, Stuff.Tile));
            Torii(new Vector3(-24.2f, 0f, 12.6f), 3.1f);
        }

        void Torii(Vector3 at, float high)
        {
            Prop("Torii", at, new Vector3(3.4f, high, 0.3f), 0f);
            foreach (int s in new[] { -1, 1 }) Solids.Add(Solid.Post(at + Vector3.right * (1.25f * s), 0.15f, 0.12f, high - 0.25f, 6, Stuff.Wood));
            Solids.Add(Solid.Box(at + new Vector3(-1.95f, high - 0.28f, -0.15f), at + new Vector3(1.95f, high, 0.15f), Stuff.Wood));
            Thin();
            Solids.Add(Solid.Box(at + new Vector3(-1.5f, high - 0.85f, -0.07f), at + new Vector3(1.5f, high - 0.65f, 0.07f), Stuff.Wood));
            Lines.Add(new Line { A = at + new Vector3(-1.8f, high, 0f), B = at + new Vector3(1.8f, high, 0f), Kind = LineKind.Beam });
        }

        void Tower()
        {
            const float x = -6.6f, z = 18.4f, y = 5.4f;
            Prop("Tower", new Vector3(x, 0f, z), new Vector3(2.4f, 7.6f, 2.4f), 0f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                Solids.Add(Solid.Post(new Vector3(x + a * 1.05f, 0f, z + b * 1.05f), 0.12f, 0.1f, 7.3f, 4, Stuff.Wood));
            Box(x - 1.3f, y - 0.16f, z - 1.3f, x + 1.3f, y, z + 1.3f, Stuff.Wood);
            foreach (int a in new[] { -1, 1 })
            {
                Box(x + a * 1.2f - 0.05f, y, z - 1.25f, x + a * 1.2f + 0.05f, y + 0.75f, z + 1.25f, Stuff.Wood);
                Solids.Add(Solid.Sheet(new Vector3(x - 1.7f, 8f, z), new Vector3(x + 1.7f, 8f, z), new Vector3(x - 1.7f, 7.2f, z + a * 1.7f), new Vector3(x + 1.7f, 7.2f, z + a * 1.7f), 0.15f, Stuff.Straw));
            }
            // The ladder
            Solids.Add(Open(Solid.Box(new Vector3(x - 0.3f, 0f, z - 1.42f), new Vector3(x + 0.3f, y - 0.02f, z - 1.32f), Stuff.Wood), true));
        }

        void Toro(float x, float z, bool lit)
        {
            Prop("Toro", new Vector3(x, 0f, z), new Vector3(0.5f, 1.5f, 0.5f), 0f, Stuff.Stone);
            Lamp(LampKind.Stone, x, 1.08f, z, -1, lit);
        }

        // ------------------------------------------------------------------ over the stream, and from roof to roof

        void Crossings()
        {
            // The bridge: an arch in five pieces, with rails to run along
            float Arch(float z) => 0.95f * (1f - z * z / 12.25f);
            for (int i = 0; i < 7; i++)
            {
                float a = -3.5f + i, b = a + 1f;
                Solids.Add(Solid.Sheet(new Vector3(-1.4f, Arch(a), a), new Vector3(1.4f, Arch(a), a), new Vector3(-1.4f, Arch(b), b), new Vector3(1.4f, Arch(b), b), 0.25f, Stuff.Wood));
                foreach (int s in new[] { -1, 1 })
                {
                    if (i == 0 || i == 6) continue;
                    Vector3 p = new Vector3(s * 1.36f - 0.06f, Arch(a) + 0.8f, a), q = new Vector3(s * 1.36f - 0.06f, Arch(b) + 0.8f, b), w = Vector3.right * 0.12f;
                    Solids.Add(Open(Solid.Sheet(p, p + w, q, q + w, 0.85f, Stuff.Wood), true));
                    Thin();
                    Lines.Add(new Line { A = p + w * 0.5f, B = q + w * 0.5f, Kind = LineKind.Rail });
                }
            }
            Prop("Bridge", Vector3.zero, new Vector3(2.8f, 0.95f, 7f), 0f);
            // A plank, further up
            Box(-23.6f, -0.1f, -2.9f, -22.6f, 0.08f, 2.9f, Stuff.Wood);
            Prop("Plank", new Vector3(-23.1f, 0f, 0f), new Vector3(1f, 0.08f, 5.8f), 0f);
            // Posts in the water, to practise on
            float[] tall = { 0.7f, 1.2f, 0.9f, 1.6f, 2.1f, 1.5f, 1f };
            for (int i = 0; i < tall.Length; i++) Post(new Vector3(8f + i * 1.75f, Bed, (i % 2 == 0 ? -0.75f : 0.8f)), tall[i]);
            for (int i = 0; i < 3; i++) Post(new Vector3(-8.4f - i * 1.1f, Bed, -1.4f + i * 1.45f), 0.55f + 0.25f * (i % 2));

            Line(LineKind.Rope, -5.2f, -11.5f, 4.15f, -9.5f, 0.5f);
            Line(LineKind.Rope, -10.6f, 10.5f, 5.05f, 11f, 0.7f);
            Line(LineKind.Rope, -5.4f, 18.4f, 5.05f, 13.4f, 0.45f, 5.4f);
            Line(LineKind.Rope, -12.5f, -6.15f, -12.5f, 5.15f, 0.35f);
            Line(LineKind.Pole, 10.5f, -5.15f, 10.5f, 5.05f, 0f);
            Line(LineKind.Pole, 14.2f, -11.6f, 18.35f, -15.4f, 0f);
            Lines.Add(new Line { A = new Vector3(-19.8f, On(-19.8f, -8.4f), -8.4f), B = new Vector3(-23f, 3.6f, -4.4f), Kind = LineKind.Pole });
            Post(new Vector3(-23f, 0f, -4.4f), 3.6f);
            Prop("Bamboo", new Vector3(-25.4f, 0f, -14.6f), new Vector3(3.6f, 7f, 5f), 0f);
            Prop("Bamboo", new Vector3(25.4f, 0f, 17.6f), new Vector3(3.4f, 7f, 4.4f), 0f);
        }

        /// <summary>The top of whatever has been built at a spot so far.</summary>
        float On(float x, float z, float from = 20f)
        {
            float best = 0f;
            foreach (var s in Solids) if (s.Top(x, z, from, out float y, out _)) best = Mathf.Max(best, y);
            return best;
        }

        /// <summary>From one roof to another.</summary>
        void Line(LineKind kind, float x0, float z0, float x1, float z1, float sag, float from = 20f) =>
            Lines.Add(new Line { A = new Vector3(x0, On(x0, z0, from), z0), B = new Vector3(x1, On(x1, z1), z1), Kind = kind, Sag = sag });

        void Post(Vector3 foot, float top)
        {
            float high = top - foot.y;
            Solids.Add(Solid.Post(foot, 0.13f, 0.12f, high, 6, Stuff.Wood));
            Thin();
            Prop("Post", foot, new Vector3(0.26f, high, 0.26f), 0f);
            var at = new Vector3(foot.x, top, foot.z);
            Lines.Add(new Line { A = at, B = at, Kind = LineKind.Perch });
        }

        void Trees()
        {
            Tree("Pine", new Vector3(-24.6f, 0f, -11f), 7.5f, 20f, 2.6f, 4.1f, 5.4f);
            Tree("Pine", new Vector3(24.4f, 0f, 12.6f), 8f, 200f, 2.8f, 4.2f, 5.6f);
            Tree("Pine", new Vector3(18f, 0f, 18.8f), 7f, 120f, 2.7f, 4f, 5.2f);
            Tree("Cherry", new Vector3(-22.6f, 0f, 5.6f), 5.6f, 60f, 2.3f, 2.9f, 3.5f);
            Tree("Cherry", new Vector3(20.6f, 0f, -5.2f), 5.4f, 250f, 2.2f, 2.9f, 3.4f);
            Tree("Pine", new Vector3(2.6f, 0f, -18.9f), 6.4f, 300f, 2.6f, 3.8f, 4.9f);
        }

        /// <summary>A trunk, and branches thick enough to run out on.</summary>
        void Tree(string name, Vector3 at, float high, float yaw, params float[] branches)
        {
            Solids.Add(Solid.Post(at, 0.26f, 0.13f, branches[branches.Length - 1] + 0.4f, 6, Stuff.Wood));
            Prop(name, at, new Vector3(0.5f, high, 0.5f), yaw);
            for (int i = 0; i < branches.Length; i++)
            {
                var d = Solid.Dir(yaw + i * 130f);
                float l = 2.5f - i * 0.35f;
                Lines.Add(new Line { A = at + d * 0.22f + Vector3.up * branches[i], B = at + d * l + Vector3.up * (branches[i] + 0.25f), Kind = LineKind.Branch });
            }
        }

        // ------------------------------------------------------------------ small tools

        /// <summary>The last thing built is only wide enough for one foot before the other.</summary>
        void Thin() => Solids[Solids.Count - 1].Thin = true;

        void Box(float x0, float y0, float z0, float x1, float y1, float z1, Stuff stuff) => Solids.Add(Solid.Box(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), stuff));

        void Prop(string name, Vector3 at, Vector3 size, float yaw) => Props.Add(new Prop { Name = name, At = at, Size = size, Yaw = yaw });

        /// <summary>One that is in the way.</summary>
        void Prop(string name, Vector3 at, Vector3 size, float yaw, Stuff stuff)
        {
            Prop(name, at, size, yaw);
            bool round = name == "Barrel" || name == "Well" || name == "Toro" || name == "Dummy";
            Solids.Add(round ? Solid.Post(at, size.x * 0.5f, size.x * 0.5f, size.y, 8, stuff) : Solid.Turned(at, size, yaw, stuff));
        }

        int Room(int house, int u0, int v0, int u1, int v1, float top = 0f)
        {
            var h = Houses[house];
            Rooms.Add(new Room { House = house, Min = new Vector3(h.X + u0, h.Floor, h.Z + v0), Max = new Vector3(h.X + u1, top > 0f ? top : h.Top, h.Z + v1) });
            return Rooms.Count - 1;
        }

        void Lamp(LampKind kind, float x, float y, float z, int room, bool lit)
        {
            // y is where a hanging one hangs; the others stand there, and burn a little higher.
            float up = kind == LampKind.Floor ? 0.42f : 0f;
            Lamps.Add(new Lamp { Kind = kind, At = new Vector3(x, y + up, z), Room = room, Lit = lit, Reach = kind == LampKind.Stone ? 6f : room < 0 ? 7f : 10f });
        }
    }
}
