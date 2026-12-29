using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// A temple in the snow: a court with a wall round it and a gate at either end, both shut. The way in is over the wall, or
    /// through the galleries on its two sides; behind them are a pagoda, which can be climbed roof after roof, and the great hall.
    /// </summary>
    public sealed class VillageTemple : Village
    {
        protected override void Make()
        {
            Name = "Temple";
            Storey = 50f; // nothing has a second floor
            Starts(new Vector3(-6f, 0f, -18f), 0f, new Vector3(6f, 0f, 18f), 180f);
            Box(-X - 6f, -4f, -Z - 6f, X + 6f, 0f, Z + 6f, Stuff.Snow);
            foreach (int s in new[] { -1, 1 })
            {
                Fence(new Vector3(-X, 0f, s * Z), new Vector3(X, 0f, s * Z), 2.5f);
                Fence(new Vector3(s * X, 0f, -Z), new Vector3(s * X, 0f, Z), 2.5f);
            }
            Both(Court);
            Hall();
            Pagoda(-20.6f, 0f);
            Bell(21.5f, 15.5f);
            Monks();
            Storehouse();
            Pond();
            Tree("Pine", new Vector3(-8.4f, 0f, -8.6f), 6.8f, 20f, 2.6f, 3.9f, 5.1f);
            Tree("Pine", new Vector3(8.4f, 0f, 8.6f), 6.8f, 200f, 2.6f, 3.9f, 5.1f);
            Tree("Pine", new Vector3(-25f, 0f, -10f), 7.6f, 80f, 2.7f, 4.1f, 5.4f);
            Tree("Pine", new Vector3(25.4f, 0f, 9.6f), 7.2f, 140f, 2.7f, 4.1f, 5.4f);
            Tree("Pine", new Vector3(12.4f, 0f, -18f), 7f, 300f, 2.7f, 4f, 5.2f);
            Tree("Pine", new Vector3(-11.6f, 0f, 18.6f), 7f, 120f, 2.7f, 4f, 5.2f);
        }

        // ------------------------------------------------------------------ the court, half of it

        void Court(int s)
        {
            Fence(new Vector3(-11f, 0f, -13f), new Vector3(-2.7f, 0f, -13f), 2.9f);
            Fence(new Vector3(2.7f, 0f, -13f), new Vector3(11f, 0f, -13f), 2.9f);
            Fence(new Vector3(11f, 0f, -13f), new Vector3(11f, 0f, -12.1f), 2.9f);
            Fence(new Vector3(-11f, 0f, -13f), new Vector3(-11f, 0f, -12.1f), 2.9f);
            Gate(new Vector3(0f, 0f, -13f), 0f);

            // The gallery on the right of whoever comes in here. In the middle of it one can go straight through.
            var h = Add(new House
            {
                Name = "Gallery", X = 11, Z = -12, Wide = 3, Deep = 24, Floor = 0.45f, High = 2.5f, Lofty = true, Eave = 0.8f, Pitch = 0.6f,
                South = "..P", North = "..P", West = "P..PP..PPP....PPP..PP..P", East = "PLLPPLLPPP....PPPLLPPLLP",
            }.Add(true, 14, 0, "..."));
            int a = Room(h, 0, 0, 3, 14, Under(h)), b = Room(h, 0, 14, 3, 24, Under(h));
            Lamp(LampKind.Hanging, 12.5f, 2.3f, -8f, a, true);
            Lamp(LampKind.Hanging, 12.5f, 2.3f, 0f, a, s > 0);
            Lamp(LampKind.Hanging, 12.5f, 2.3f, 8f, b, s < 0);

            Toro(3.3f, -9f, true);
            Toro(-3.3f, -9f, false);
            Toro(3.3f, -3f, false);
            Toro(-3.3f, -3f, true);
            Toro(-2.6f, -16f, true);
            Toro(2.6f, -16f, false);
            Prop("Burner", new Vector3(-6.4f, 0f, 0f), new Vector3(1.5f, 0.75f, 1.5f), 0f, Stuff.Stone);
            Prop("Crate", new Vector3(9.6f, 0f, -15f), new Vector3(1f, 1f, 1f), 8f, Stuff.Wood);
            Prop("Crate", new Vector3(9.7f, 1f, -15f), new Vector3(0.8f, 0.8f, 0.8f), -15f, Stuff.Wood);
            Prop("Barrel", new Vector3(9.8f, 0f, -16.4f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Wood", new Vector3(-10f, 0f, -20.9f), new Vector3(3f, 1.2f, 0.9f), 0f, Stuff.Wood);
        }

        // ------------------------------------------------------------------ what lies round it

        void Hall()
        {
            var h = Add(new House
            {
                Name = "Hall", X = 16, Z = -6, Wide = 11, Deep = 12, Floor = 1f, High = 4f, Roof = RoofKind.Hip, Eave = 1.5f, Pitch = 0.58f, Porch = new Vector4(1.5f, 1.5f, 1.5f, 0f),
                South = "PPLLPWWPLLP", North = "PPLLPWWPLLP", West = "PSSPDDDDPSSP", East = "PPPLLPPLLPPP",
            }.Add(false, 8, 0, "PSSSPDDPSSSP"));
            int hall = Room(h, 0, 0, 8, 12);
            Lamp(LampKind.Floor, 17f, 1f, -4.8f, hall, true);
            Lamp(LampKind.Floor, 23f, 1f, 4.8f, hall, true);
            Lamp(LampKind.Floor, 26f, 1f, 4.8f, Room(h, 8, 0, 11, 12), false);
            Box(14.06f, 0f, -2f, 14.5f, 0.72f, 2f, Stuff.Stone);
            Prop("Block", new Vector3(14.28f, 0f, 0f), new Vector3(0.44f, 0.72f, 4f), 0f);
            Prop("Drum", new Vector3(17.1f, 1f, 4.9f), new Vector3(1f, 1.5f, 1f), 120f, Stuff.Wood);
            Prop("Table", new Vector3(22.6f, 1f, -4.4f), new Vector3(1.3f, 0.5f, 0.8f), 90f, Stuff.Wood);
            // Pillars to go from one to the next behind
            foreach (float x in new[] { 18.5f, 21.5f }) foreach (float z in new[] { -2.6f, 2.6f })
            {
                Solids.Add(Solid.Post(new Vector3(x, 1f, z), 0.24f, 0.24f, 4f, 8, Stuff.Wood));
                Prop("Pillar", new Vector3(x, 1f, z), new Vector3(0.48f, 4f, 0.48f), 0f);
            }
            Prop("Altar", new Vector3(26.3f, 1f, 0f), new Vector3(1f, 1.1f, 3f), 0f, Stuff.Wood);
        }

        public const int Tiers = 5;
        public const float Narrower = 1.05f;

        /// <summary>Five roofs over each other, each to be climbed to from the one below. What the model is built from too.</summary>
        void Pagoda(float x, float z)
        {
            float y = 0.7f, w = 6.4f;
            Prop("Pagoda", new Vector3(x, 0f, z), new Vector3(w, y, w), 0f);
            Box(x - w * 0.5f - 1.5f, 0f, z - w * 0.5f - 1.5f, x + w * 0.5f + 1.5f, y, z + w * 0.5f + 1.5f, Stuff.Stone);
            Box(x + w * 0.5f + 1.5f, 0f, z - 1.2f, x + w * 0.5f + 2f, 0.35f, z + 1.2f, Stuff.Stone);
            for (int t = 0; t < Tiers; t++)
            {
                bool last = t == Tiers - 1;
                float high = t == 0 ? 3f : 1.75f, h = w * 0.5f, o = h + 1.75f, inn = last ? 0.12f : h - 0.85f, rise = (o - inn) * (last ? 0.62f : 0.44f), lo = y + high - 0.22f;
                Box(x - h, y, z - h, x + h, y + high, z + h, Stuff.Wood);
                if (t > 0)
                {
                    float b = h + 0.55f;
                    Box(x - b, y - 0.1f, z - b, x + b, y, z + b, Stuff.Wood);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Box(x - b, y, z + s * (b - 0.05f) - 0.04f, x + b, y + 0.64f, z + s * (b - 0.05f) + 0.04f, Stuff.Wood);
                        Thin(); Solids[Solids.Count - 1].Open = true;
                        Box(x + s * (b - 0.05f) - 0.04f, y, z - b, x + s * (b - 0.05f) + 0.04f, y + 0.64f, z + b, Stuff.Wood);
                        Thin(); Solids[Solids.Count - 1].Open = true;
                    }
                }
                var c = new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) };
                Vector3 P(Vector2 d, float r, float at) => new Vector3(x + d.x * r, at, z + d.y * r);
                for (int i = 0; i < 4; i++)
                    Solids.Add(Solid.Sheet(P(c[i], o, lo), P(c[(i + 1) % 4], o, lo), P(c[(i + 1) % 4], inn, lo + rise), P(c[i], inn, lo + rise), 0.2f, Stuff.Tile));
                y = lo + rise + (last ? 0.02f : 0.1f);
                w -= last ? 0f : Narrower;
            }
            Solids.Add(Solid.Post(new Vector3(x, y - 0.15f, z), 0.4f, 0.1f, 4.4f, 6, Stuff.Stone));
            Thin();
        }

        void Bell(float x, float z)
        {
            Prop("Bell", new Vector3(x, 0f, z), new Vector3(4.6f, 4f, 4.6f), 0f);
            Box(x - 2.3f, 0f, z - 2.3f, x + 2.3f, 0.6f, z + 2.3f, Stuff.Stone);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Solids.Add(Solid.Post(new Vector3(x + a * 1.55f, 0.6f, z + b * 1.55f), 0.17f, 0.15f, 3.4f, 6, Stuff.Wood));
            Solids.Add(Solid.Post(new Vector3(x, 2.1f, z), 0.62f, 0.3f, 1.45f, 8, Stuff.Stone));
            Canopy(Mathf.RoundToInt(x - 1.5f), Mathf.RoundToInt(z - 1.5f), 3, 3, 3.9f, 1.4f, 0.62f);
        }

        void Monks()
        {
            var h = Add(new House
            {
                Name = "Monks", X = -26, Z = 12, Wide = 11, Deep = 6, Roof = RoofKind.Hip, Pitch = 0.6f, Porch = new Vector4(1.2f, 0f, 0f, 0f),
                South = "PSDDSPSDDSP", North = "PPLLPPPLLPP", West = "PPWWPP", East = "PSDDSP",
            }.Add(false, 5, 0, "PSDDSP"));
            Lamp(LampKind.Floor, -21.8f, 0.5f, 12.8f, Room(h, 0, 0, 5, 6), false);
            Lamp(LampKind.Hanging, -18f, 2.45f, 15f, Room(h, 5, 0, 11, 6), true);
            for (int i = 0; i < 3; i++) Prop("Bed", new Vector3(-25f + i * 1.5f, 0.5f, 16.4f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Table", new Vector3(-17.6f, 0.5f, 15.2f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Stove", new Vector3(-20f, 0.5f, 17f), new Vector3(1.6f, 0.75f, 1f), 0f, Stuff.Plaster);
        }

        void Storehouse()
        {
            var h = Add(new House
            {
                Name = "Kura", X = 17, Z = -19, Wide = 6, Deep = 6, Floor = 0.3f, High = 3.8f, Thick = 0.3f, Eave = 0.7f, Pitch = 0.6f,
                South = "PPPPPP", North = "PPWWPP", West = "PPLLPP", East = "PPPPPP",
            });
            Lamp(LampKind.Hanging, 20f, 2.7f, -15.4f, Room(h, 0, 0, 6, 6), false);
            Box(17.2f, 2.5f, -18.8f, 22.8f, 2.65f, -16.4f, Stuff.Wood);
            Prop("Loft", new Vector3(20f, 2.5f, -17.6f), new Vector3(5.6f, 0.15f, 2.4f), 0f);
            Prop("Crate", new Vector3(22.1f, 0.3f, -15.2f), new Vector3(1.1f, 1f, 1.1f), 0f, Stuff.Wood);
            Prop("Crate", new Vector3(18f, 0.3f, -16.6f), new Vector3(0.9f, 0.9f, 0.9f), 12f, Stuff.Wood);
            Prop("Sacks", new Vector3(18.2f, 0.3f, -18.2f), new Vector3(1.6f, 0.8f, 0.9f), 0f, Stuff.Straw);
        }

        /// <summary>Frozen over: hard, and loud to walk on.</summary>
        void Pond()
        {
            var at = new Vector3(-20.5f, 0f, -14.2f);
            const int sides = 12;
            var c = new Vector3[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                Vector3 d = Solid.Dir(360f * (i + 0.5f) / sides);
                c[i] = at + new Vector3(d.x * 5f, 0.02f, d.z * 3.4f);
                c[i + sides] = c[i] + Vector3.down;
            }
            Solids.Add(Solid.Hull(Stuff.Stone, c));
            Prop("Pond", at, new Vector3(5f, 0.02f, 3.4f), 0f);
        }
    }
}
