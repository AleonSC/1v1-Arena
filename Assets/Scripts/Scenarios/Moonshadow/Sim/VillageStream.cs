using UnityEngine;

namespace Moon.Sim
{
    /// <summary>A street from gate to gate, and a stream across it. x is east, z is north; the street runs along x = 0, the stream along z = 0.</summary>
    public sealed class VillageStream : Village
    {
        public const float Bank = 2.2f, Bed = -0.9f;

        protected override void Make()
        {
            Name = "Stream";
            Water = -0.45f;
            // Behind the tea house, and behind the residence
            Starts(new Vector3(9f, 0f, -17f), 270f, new Vector3(-12f, 0f, 18f), 90f);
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
                Gate(new Vector3(0f, 0f, s * Z), 0f);
            }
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

            Terrace();
            Tower(-6.6f, 18.4f);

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

        void Terrace()
        {
            Box(-26.2f, 0f, 15.6f, -22.2f, 0.45f, 19.6f, Stuff.Stone);
            Shrine(new Vector3(-24.2f, 0.45f, 18f), 180f);
            Torii(new Vector3(-24.2f, 0f, 12.6f), 3.1f);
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

        void Trees()
        {
            Tree("Pine", new Vector3(-24.6f, 0f, -11f), 7.5f, 20f, 2.6f, 4.1f, 5.4f);
            Tree("Pine", new Vector3(24.4f, 0f, 12.6f), 8f, 200f, 2.8f, 4.2f, 5.6f);
            Tree("Pine", new Vector3(18f, 0f, 18.8f), 7f, 120f, 2.7f, 4f, 5.2f);
            Tree("Cherry", new Vector3(-22.6f, 0f, 5.6f), 5.6f, 60f, 2.3f, 2.9f, 3.5f);
            Tree("Cherry", new Vector3(20.6f, 0f, -5.2f), 5.4f, 250f, 2.2f, 2.9f, 3.4f);
            Tree("Pine", new Vector3(2.6f, 0f, -18.9f), 6.4f, 300f, 2.6f, 3.8f, 4.9f);
        }
    }
}
