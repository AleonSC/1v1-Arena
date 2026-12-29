using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// Two halves of a village with a gorge between them, and a river at the bottom of it. Over it: a rope bridge in the open, a
    /// bridge with a roof, a log, and two ropes from roof to roof; or down the steps, through the water and up the other side.
    /// </summary>
    public sealed class VillageGorge : Village
    {
        /// <summary>Where the edges are (z), how deep the gorge is, and the river's bed; the ledge halfway down; and how high the terraces are.</summary>
        public const float Rim = 8f, Foot = -7f, Bed = -7.75f, Ledge = -3.4f, Up = 2.2f;

        protected override void Make()
        {
            Name = "Gorge";
            Water = -7.2f;
            Starts(new Vector3(-14f, 0f, -18.6f), 90f, new Vector3(14f, 0f, 18.6f), 270f);
            Both(Ground);
            River();
            Inn();
            Dojo();
            Tea();
            Home();
            Mill();
            RopeBridge();
            CoveredBridge();
            Log();
            Both(Things);
            Prop("Well", new Vector3(-4f, 0f, -17f), new Vector3(1.5f, 0.85f, 1.5f), 0f, Stuff.Stone);
            Prop("Cart", new Vector3(3.6f, 0f, 18f), new Vector3(1.5f, 0.95f, 2.6f), 60f, Stuff.Wood);
            Tree("Pine", new Vector3(-26f, 0f, -12.5f), 7.6f, 20f, 2.6f, 4.1f, 5.4f);
            Tree("Pine", new Vector3(26f, 0f, 12.4f), 7.6f, 200f, 2.6f, 4.1f, 5.4f);
            Tree("Cherry", new Vector3(3.6f, 0f, -20f), 5.2f, 60f, 2.3f, 2.9f, 3.5f);
            Tree("Cherry", new Vector3(-3.6f, 0f, 20f), 5.2f, 240f, 2.3f, 2.9f, 3.5f);
            Tree("Pine", new Vector3(24.6f, Up, -11.6f), 7f, 120f, 2.7f, 4f, 5.2f);
            Tree("Pine", new Vector3(-24.6f, Up, 11.6f), 7f, 300f, 2.7f, 4f, 5.2f);
            Prop("Bamboo", new Vector3(25f, Up, -19.4f), new Vector3(4f, 7f, 4f), 0f);
            Prop("Bamboo", new Vector3(-25f, Up, 19.4f), new Vector3(4f, 7f, 4f), 0f);
            Line(LineKind.Rope, -9.6f, -9f, 8.4f, 9f, 0.5f);
            Line(LineKind.Rope, -17.6f, -8f, -15f, 12f, 0.5f);
        }

        // ------------------------------------------------------------------ the ground

        void Ground(int s)
        {
            // The cliff: down to a ledge halfway, which one can get along and up by; and on to the bottom
            Prism(-X - 6f, X + 6f, Stuff.Earth, -Z - 6f, 0f, -Rim, 0f, -7.5f, -1.5f, -7.2f, Ledge + 0.1f, -Z - 6f, Ledge + 0.1f);
            Prism(-X - 6f, X + 6f, Stuff.Stone, -Z - 6f, Ledge, -6f, Ledge, -5f, Foot - 0.4f, -5f, -12f, -Z - 6f, -12f);
            // A terrace, held by a wall of large stones; steps up to it from the middle, and others along the rim
            const float x = 6f, z = -9.6f, b = 0.35f;
            Solids.Add(Solid.Hull(Stuff.Earth, new Vector3(x - b, 0f, -Z - 6f), new Vector3(X + 6f, 0f, -Z - 6f), new Vector3(x - b, 0f, z + b), new Vector3(X + 6f, 0f, z + b),
                new Vector3(x, Up, -Z - 6f), new Vector3(X + 6f, Up, -Z - 6f), new Vector3(x, Up, z), new Vector3(X + 6f, Up, z)));
            Steps(new Vector3(2.6f, 0f, -13.7f), 90f, 1.8f, Up, 3.4f);
            Steps(new Vector3(21.8f, 0f, -9.05f), 270f, 1.1f, Up, 3.4f);

            Fence(new Vector3(-X, 0f, -Z), new Vector3(x, 0f, -Z), 2.5f);
            Fence(new Vector3(x, Up, -Z), new Vector3(X, Up, -Z), 2.5f);
            Fence(new Vector3(-X, 0f, -Z), new Vector3(-X, 0f, -Rim - 0.3f), 2.5f);
            Fence(new Vector3(X, Up, -Z), new Vector3(X, Up, z - 0.1f), 2.5f);
        }

        /// <summary>From x0 to x1, cut across: z and y of each corner.</summary>
        void Prism(float x0, float x1, Stuff stuff, params float[] cut)
        {
            var c = new Vector3[cut.Length];
            for (int i = 0; i < cut.Length; i += 2) { c[i] = new Vector3(x0, cut[i + 1], cut[i]); c[i + 1] = new Vector3(x1, cut[i + 1], cut[i]); }
            Solids.Add(Solid.Hull(stuff, c));
        }

        void River()
        {
            Box(-X - 6f, -12f, -6f, X + 6f, Bed, 6f, Stuff.Water);
            // A dry bank on the south side, for the mill
            Prism(-X - 6f, X + 6f, Stuff.Earth, -6f, Foot, -1.8f, Foot, -0.6f, Bed, -6f, Bed);
            // It comes down a fall in the west, and leaves over a weir in the east.
            Box(-X - 6f, -12f, -Rim - 0.5f, -X - 0.2f, 4f, Rim + 0.5f, Stuff.Stone);
            Box(X - 0.12f, -12f, -5.6f, X + 0.3f, Foot + 1f, 5.6f, Stuff.Wood);
            Prop("Weir", new Vector3(X, Foot, 0f), new Vector3(0.24f, 1f, 11.2f), 0f);
            // Steps down to it from either rim
            Stairway(15.9f, -1, 1, Foot);
            Stairway(-2.2f, 1, -1, Bed);
        }

        /// <summary>From the rim down along the cliff to the ledge, round a landing, and back below it to the bottom. x: where it leaves the rim; way: 1 going east, -1 west.</summary>
        void Stairway(float x, int s, int way, float foot)
        {
            const float upper = 5.4f, lower = 5f;
            float turn = x + way * upper;
            Steps(new Vector3(turn, Ledge, s * 7f), way > 0 ? 270f : 90f, 1.9f, -Ledge, upper);
            Landing(x - way * 0.4f, 0.8f, s * 7f, 1.9f, -1f, 0f);
            Landing(turn + way * 0.85f, 1.7f, s * 5.1f, 1.8f, foot, Ledge);
            Steps(new Vector3(turn - way * lower, foot, s * 5.1f), way > 0 ? 90f : 270f, 1.8f, Ledge - foot, lower);
        }

        void Landing(float x, float deep, float z, float wide, float y0, float y1)
        {
            Box(x - deep * 0.5f, y0, z - wide * 0.5f, x + deep * 0.5f, y1, z + wide * 0.5f, Stuff.Stone);
            Prop("Landing", new Vector3(x, y0, z), new Vector3(deep, y1 - y0, wide), 0f);
        }

        /// <summary>What a house stands on that hangs out over the drop.</summary>
        void Stilts(float x0, float x1, float z, float high)
        {
            int n = Mathf.RoundToInt((x1 - x0) / 2.6f);
            for (int i = 0; i <= n; i++) Solids.Add(Solid.Post(new Vector3(x0 + (x1 - x0) * i / n, Bed, z), 0.14f, 0.13f, high - Bed, 6, Stuff.Wood));
            Prop("Stilts", new Vector3((x0 + x1) * 0.5f, Bed, z), new Vector3(x1 - x0, high - Bed, 0.28f), 0f);
        }

        // ------------------------------------------------------------------ the houses

        void Inn()
        {
            var g = Add(new House
            {
                Name = "Inn", X = -20, Z = -15, Wide = 13, Deep = 9, High = 2.4f, Roof = RoofKind.Skirt, Pitch = 0.36f, Porch = new Vector4(0f, 1.2f, 0f, 0f),
                South = "PPLPPWWPPLPPP", North = "PSDDSSSPSDDSP", West = "PPLLPPSSP", East = "PPWWPPSSP",
            }.Add(false, 8, 0, "PSDDSSDDP"));
            var u = Add(new House
            {
                Name = "InnTop", X = -19, Z = -14, Wide = 11, Deep = 7, Floor = 3.3f, High = 2.4f, Roof = RoofKind.Hip, Upper = true,
                South = "PPLLPPPLLPP", North = "PSDDPSSDDSP", West = "PPLLLPP", East = "PSSDDSP",
            }.Add(false, 4, 0, "PDDSDDP"));
            Lamp(LampKind.Hanging, -15f, 2.35f, -10.2f, Room(g, 0, 0, 8, 9, 3.05f), true);
            Lamp(LampKind.Floor, -8.2f, 0.5f, -7.4f, Room(g, 8, 0, 13, 9, 3.05f), true);
            Room(u, 0, 0, 4, 7);
            Lamp(LampKind.Floor, -9.4f, 3.3f, -8.2f, Room(u, 4, 0, 11, 7), true);
            Upstairs(u, -19f, -12f, -17.4f, -7.5f, new Vector3(-18.2f, 0.5f, -7.6f), 180f, 4.4f);
            Prop("Rail", new Vector3(-17.35f, 3.3f, -9.75f), new Vector3(4.4f, 0.8f, 0.08f), 90f, Stuff.Wood);
            Prop("Table", new Vector3(-14.6f, 0.5f, -12.6f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Table", new Vector3(-13.8f, 0.5f, -8.4f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Stove", new Vector3(-7.8f, 0.5f, -14f), new Vector3(1f, 0.75f, 1.6f), 0f, Stuff.Plaster);
            Prop("Shelf", new Vector3(-10.4f, 0.5f, -14.6f), new Vector3(1.6f, 1.7f, 0.5f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-19.4f, 0.5f, -14.4f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Bed", new Vector3(-10.6f, 3.3f, -12.4f), new Vector3(1f, 0.16f, 2f), 90f);
            Prop("Bed", new Vector3(-13.4f, 3.3f, -9f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Screen", new Vector3(-12f, 3.3f, -10.8f), new Vector3(1.8f, 1.5f, 0.1f), 15f);
            Stilts(-19.8f, -7.2f, -4.95f, 0f);
            Lamp(LampKind.Hanging, -13f, 2.15f, -5.4f, -1, true);
        }

        void Dojo()
        {
            var h = Add(new House
            {
                Name = "Dojo", X = 7, Z = 6, Wide = 13, Deep = 9, High = 3.7f, Lofty = true, Pitch = 0.56f, Porch = new Vector4(1.3f, 0f, 0f, 0f),
                South = "PSSDDSSSPDDSP", North = "PPPPPPWWPLLPP", West = "PSSPPWWPP", East = "PSSPPLLPP",
            }.Add(false, 9, 0, "SSDDSSSSP"));
            int hall = Room(h, 0, 0, 9, 9, Under(h));
            Lamp(LampKind.Floor, 8.2f, 0.5f, 13.8f, hall, true);
            Lamp(LampKind.Floor, 14.6f, 0.5f, 7.2f, hall, true);
            Lamp(LampKind.Floor, 18.8f, 0.5f, 13.6f, Room(h, 9, 0, 13, 9, Under(h)), true);
            for (int i = 0; i < 3; i++) Beam(new Vector3(7f, 3.5f, 8.2f + i * 2.3f), new Vector3(16f, 3.5f, 8.2f + i * 2.3f));
            Prop("Rack", new Vector3(10.6f, 0.5f, 14.7f), new Vector3(2.4f, 1.5f, 0.4f), 0f, Stuff.Wood);
            Prop("Dummy", new Vector3(12.6f, 0.5f, 11f), new Vector3(0.4f, 1.7f, 0.4f), 0f, Stuff.Straw);
            Prop("Drum", new Vector3(17f, 0.5f, 14.1f), new Vector3(1f, 1.5f, 1f), 200f, Stuff.Wood);
            Prop("Crate", new Vector3(19.3f, 0.5f, 6.8f), new Vector3(0.9f, 0.9f, 0.9f), 5f, Stuff.Wood);
            Stilts(7.2f, 19.8f, 4.85f, 0f);
            Lamp(LampKind.Hanging, 13.5f, 3.1f, 5.4f, -1, true);
        }

        void Tea()
        {
            var h = Add(new House
            {
                Name = "Tea", X = 10, Z = -17, Wide = 10, Deep = 6, Foot = Up, Floor = Up + 0.5f, Porch = new Vector4(0f, 1.2f, 0f, 0f),
                South = "PLLPPPPLLP", North = "PSSDDPSSSP", West = "PSDDSP", East = "PPWWPP",
            }.Add(false, 5, 0, "PSDDSP"));
            Lamp(LampKind.Floor, 14.3f, h.Floor, -11.8f, Room(h, 0, 0, 5, 6), true);
            Lamp(LampKind.Hanging, 17.8f, h.Floor + 1.95f, -14f, Room(h, 5, 0, 10, 6), true);
            Prop("Table", new Vector3(12.4f, h.Floor, -14f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Shelf", new Vector3(17f, h.Floor, -16.6f), new Vector3(2f, 1.7f, 0.5f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(19.4f, h.Floor, -16.4f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
        }

        void Home()
        {
            var h = Add(new House
            {
                Name = "Home", X = -20, Z = 11, Wide = 10, Deep = 6, Foot = Up, Floor = Up + 0.5f, Roof = RoofKind.Hip, Porch = new Vector4(1.2f, 0f, 0f, 0f),
                South = "PSSSPDDSSP", North = "PLLPPPPLLP", West = "PPWWPP", East = "PSDDSP",
            }.Add(false, 5, 0, "PSDDSP"));
            Lamp(LampKind.Floor, -15.7f, h.Floor, 11.8f, Room(h, 0, 0, 5, 6), false);
            Lamp(LampKind.Floor, -10.8f, h.Floor, 16.2f, Room(h, 5, 0, 10, 6), true);
            Prop("Bed", new Vector3(-18.4f, h.Floor, 15.4f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Bed", new Vector3(-16.8f, h.Floor, 15.4f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Table", new Vector3(-12.6f, h.Floor, 13.6f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Screen", new Vector3(-17.6f, h.Floor, 13.4f), new Vector3(1.8f, 1.5f, 0.1f), 0f);
        }

        /// <summary>Down by the river, with its wheel in it.</summary>
        void Mill()
        {
            var h = Add(new House
            {
                Name = "Mill", X = 9, Z = -5, Wide = 7, Deep = 3, Foot = Foot, Floor = Foot + 0.4f, High = 2.4f, Eave = 0.6f,
                South = "PPPPPPP", North = "PP..PLP", West = "PPP", East = "PWW",
            });
            Lamp(LampKind.Hanging, 11.6f, Foot + 2.25f, -3.5f, Room(h, 0, 0, 7, 3), true);
            Prop("Sacks", new Vector3(14.2f, h.Floor, -4.4f), new Vector3(1.6f, 0.8f, 0.9f), 0f, Stuff.Straw);
            Prop("Barrel", new Vector3(9.6f, h.Floor, -4.4f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Wheel", new Vector3(14.6f, Foot + 1.75f, -0.75f), new Vector3(0.9f, 4.6f, 4.6f), 0f);
            Block(new Vector3(14.6f, Foot + 1.75f, -0.75f), 0f, -0.45f, -1.6f, -1.6f, 0.45f, 1.6f, 1.6f, Stuff.Wood);
        }

        // ------------------------------------------------------------------ the ways over

        /// <summary>How far the rope bridge hangs down in the middle.</summary>
        public const float Sag = 1.1f;

        void RopeBridge()
        {
            const int parts = 16;
            float Y(float z) => -Sag * (1f - z * z / (Rim * Rim));
            for (int i = 0; i < parts; i++)
            {
                float a = -Rim + 2f * Rim * i / parts, b = a + 2f * Rim / parts;
                Solids.Add(Solid.Sheet(new Vector3(-0.75f, Y(a), a), new Vector3(0.75f, Y(a), a), new Vector3(-0.75f, Y(b), b), new Vector3(0.75f, Y(b), b), 0.12f, Stuff.Wood));
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 p = new Vector3(s * 0.75f - 0.04f, Y(a) + 0.95f, a), q = new Vector3(s * 0.75f - 0.04f, Y(b) + 0.95f, b), w = Vector3.right * 0.08f;
                    Solids.Add(Open(Solid.Sheet(p, p + w, q, q + w, 0.95f, Stuff.Wood), true));
                    Thin();
                }
            }
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -Rim, Rim }) { Solids.Add(Solid.Post(new Vector3(s * 0.8f, -0.4f, z), 0.14f, 0.12f, 1.75f, 6, Stuff.Wood)); Thin(); }
            Prop("RopeBridge", Vector3.zero, new Vector3(1.5f, Sag, 2f * Rim), 0f);
        }

        void CoveredBridge()
        {
            const string side = "PLLPLLPLLLLPLLPLLP";
            var h = Add(new House
            {
                Name = "Bridge", X = -25, Z = -9, Wide = 3, Deep = 18, Foot = -0.35f, Floor = 0.12f, High = 2.4f, Lofty = true, Eave = 0.6f,
                South = "...", North = "...", West = side, East = side,
            }.Add(true, 9, 0, "..."));
            Lamp(LampKind.Hanging, -23.5f, 2f, -4.5f, Room(h, 0, 0, 3, 9, Under(h)), false);
            Room(h, 0, 9, 3, 18, Under(h));
            Lamp(LampKind.Hanging, -23.5f, 1.95f, -9.35f, -1, true);
            Prop("Struts", new Vector3(-23.5f, -0.35f, 0f), new Vector3(3f, 3.1f, 12.6f), 0f);
        }

        void Log()
        {
            Vector3 a = new Vector3(24.6f, 0f, -8.9f), b = new Vector3(23.4f, 0.1f, 9.4f);
            var c = new Vector3[16];
            for (int i = 0; i < 8; i++)
            {
                float t = 2f * Mathf.PI * (i + 0.5f) / 8f, x = Mathf.Cos(t), y = Mathf.Sin(t);
                c[i] = a + new Vector3(x, y, 0f) * 0.48f;
                c[i + 8] = b + new Vector3(x, y, 0f) * 0.35f;
            }
            Solids.Add(Solid.Hull(Stuff.Wood, c));
            Thin();
            Lines.Add(new Line { A = Vector3.Lerp(a, b, 0.04f) + Vector3.up * 0.44f, B = Vector3.Lerp(a, b, 0.96f) + Vector3.up * 0.33f, Kind = LineKind.Beam });
            Prop("Log", (a + b) * 0.5f, new Vector3(0.96f, 0.96f, (b - a).magnitude), Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg);
        }

        // ------------------------------------------------------------------ on either side

        void Things(int s)
        {
            Prop("Barrel", new Vector3(-6.4f, 0f, -13.6f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Crate", new Vector3(-21.4f, 0f, -13.5f), new Vector3(1f, 1f, 1f), 8f, Stuff.Wood);
            Prop("Crate", new Vector3(-21.3f, 0f, -12.3f), new Vector3(0.9f, 0.9f, 0.9f), -14f, Stuff.Wood);
            Prop("Crate", new Vector3(-21.4f, 1f, -13.5f), new Vector3(0.8f, 0.8f, 0.8f), 30f, Stuff.Wood);
            Prop("Straw", new Vector3(-23.5f, 0f, -18.6f), new Vector3(2.6f, 1.1f, 1.6f), 15f, Stuff.Straw);
            Prop("Wood", new Vector3(-9f, 0f, -21f), new Vector3(3f, 1.2f, 0.9f), 0f, Stuff.Wood);
            Toro(-2.2f, -9.4f, true);
            Toro(2.2f, -9.4f, s > 0);
            Toro(-5.2f, -18.8f, false);
        }
    }
}
