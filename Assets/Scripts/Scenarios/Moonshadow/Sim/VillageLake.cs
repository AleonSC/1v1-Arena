using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// Houses on posts in a shallow lake: a row of them along either shore with a boardwalk in front, and open water between,
    /// with a great gate in the middle, an island with a shrine to the west of it and a tea house to the east. One can wade everywhere.
    /// </summary>
    public sealed class VillageLake : Village
    {
        /// <summary>How deep it is, how high the decks are, and the floors.</summary>
        public const float Bed = -0.55f, Top = 1f, Floor = 1.06f;

        protected override void Make()
        {
            Name = "Lake";
            Water = 0f;
            Storey = 3.6f;
            Starts(new Vector3(-24f, Top, -19f), 0f, new Vector3(24f, Top, 19f), 180f);
            Box(-X - 6f, -4f, -Z - 6f, X + 6f, Bed, Z + 6f, Stuff.Water);
            Both(Shore);
            TeaHouse();
            Island();
            GreatTorii();
            Water_();
            // A net on poles goes all the way round.
            foreach (int s in new[] { -1, 1 })
            {
                Net(new Vector3(0f, Bed, s * Z), 2f * X, 0f);
                Net(new Vector3(s * X, Bed, 0f), 2f * Z, 90f);
            }
        }

        void Net(Vector3 at, float wide, float yaw)
        {
            Block(at, yaw, -wide * 0.5f, 0f, -0.06f, wide * 0.5f, 1.2f - Bed, 0.06f, Stuff.Wood);
            Thin();
            Solids[Solids.Count - 1].Open = true;
            Prop("Net", at, new Vector3(wide, 1.2f - Bed, 0.12f), yaw);
        }

        // ------------------------------------------------------------------ either shore

        void Shore(int s)
        {
            bool south = s > 0;
            // Where one of them starts: a landing behind the boathouse. From there it's the boardwalk, or the water.
            Deck(-26.4f, -21.2f, -21f, -12.6f, Top, Bed);
            Railing(new Vector3(-26.35f, Top, -21f), new Vector3(-26.35f, Top, -10.4f));
            Railing(new Vector3(-26.4f, Top, -20.95f), new Vector3(-21.2f, Top, -20.95f));
            Deck(-26.4f, 22f, -12.6f, -10.4f, Top, Bed);
            Boathouse(south);
            if (south) Inn(); else FishHall();
            Home(south);

            LampPost(new Vector3(-7.5f, Top, -10.7f), 0f, 2.7f, true);
            LampPost(new Vector3(8.5f, Top, -10.7f), 0f, 2.7f, true);
            LampPost(new Vector3(21.7f, Top, -10.7f), 0f, 2.7f, south);
            Prop("Barrel", new Vector3(-10.8f, Top, -12.1f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(9.8f, Top, -12.1f), new Vector3(0.8f, 0.95f, 0.8f), 40f, Stuff.Wood);
            Prop("Crate", new Vector3(-22f, Top, -14.4f), new Vector3(1f, 1f, 1f), 8f, Stuff.Wood);
            Prop("Crate", new Vector3(-22.1f, Top + 1f, -14.4f), new Vector3(0.8f, 0.8f, 0.8f), -20f, Stuff.Wood);
            Prop("Barrel", new Vector3(-25.8f, Top, -17f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);

            Boat(new Vector3(-9.5f, -0.08f, -7.6f), 72f, true);
            Boat(new Vector3(4.5f, -0.08f, -8.9f), 95f, false);
            Boat(new Vector3(10.4f, -0.08f, -4.6f), 24f, false);
        }

        void Boathouse(bool south)
        {
            var h = Add(new House
            {
                Name = "Boats", X = -21, Z = -21, Wide = 9, Deep = 8, Floor = Floor, Foot = Bed, High = 3.2f, Lofty = true, Porch = new Vector4(0f, 0.4f, 0f, 0f),
                South = "PPLLPLLPP", North = "PPWWP..PP", West = "PPPPPPPP", East = "PPLLLPPP",
            });
            Lamp(LampKind.Hanging, -16.5f, 3.1f, -15.4f, Room(h, 0, 0, 9, 8, Under(h)), !south);
            Boat(new Vector3(-17.4f, 1.48f, -18.4f), 84f, false);
            Prop("Crate", new Vector3(-20.2f, Floor, -14f), new Vector3(1f, 1f, 1f), 5f, Stuff.Wood);
            Prop("Crate", new Vector3(-20.1f, Floor + 1f, -14f), new Vector3(0.8f, 0.8f, 0.8f), -12f, Stuff.Wood);
            Prop("Barrel", new Vector3(-12.7f, Floor, -20.2f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Sacks", new Vector3(-13.2f, Floor, -17f), new Vector3(1.6f, 0.8f, 0.9f), 90f, Stuff.Straw);
            Beam(new Vector3(-21f, 4.1f, -18.6f), new Vector3(-12f, 4.1f, -18.6f));
            Beam(new Vector3(-21f, 4.1f, -15.4f), new Vector3(-12f, 4.1f, -15.4f));
        }

        void Inn()
        {
            var g = Add(new House
            {
                Name = "Inn", X = -6, Z = -21, Wide = 13, Deep = 7, Floor = Floor, Foot = Bed, High = 2.4f, Roof = RoofKind.Skirt, Pitch = 0.36f, Porch = new Vector4(0f, 1.4f, 0f, 0f),
                South = "PLLPPPPPPSDDP", North = "PSDDSP..PSDDP", West = "PPLLSSP", East = "PSSLLPP",
            }.Add(false, 9, 0, "PSDDSSP"));
            var u = Add(new House
            {
                Name = "InnTop", X = -5, Z = -20, Wide = 11, Deep = 5, Floor = Floor + 2.8f, High = 2.4f, Roof = RoofKind.Hip, Upper = true,
                South = "PLLPLLPSDDP", North = "PSDDSSPSDDP", West = "PLLLP", East = "PLLLP",
            }.Add(false, 7, 0, "PSDDS"));
            Lamp(LampKind.Hanging, -4.2f, 2.9f, -16.4f, Room(g, 0, 0, 9, 7, 3.6f), true);
            Lamp(LampKind.Floor, 5.4f, Floor, -15.6f, Room(g, 9, 0, 13, 7, 3.6f), true);
            Lamp(LampKind.Floor, -4.3f, u.Floor, -16f, Room(u, 0, 0, 7, 5), false);
            Lamp(LampKind.Floor, 5.2f, u.Floor, -19.2f, Room(u, 7, 0, 11, 5), true);
            Upstairs(u, -3.8f, -20f, 0.6f, -18.7f, new Vector3(0.6f, Floor, -19.35f), 270f, 4.4f);
            Prop("Rail", new Vector3(-1.6f, u.Floor, -18.65f), new Vector3(4.4f, 0.8f, 0.08f), 0f, Stuff.Wood);
            Prop("Table", new Vector3(-3.4f, Floor, -15.6f), new Vector3(1.3f, 0.36f, 0.8f), 0f, Stuff.Wood);
            Prop("Table", new Vector3(4.6f, Floor, -18.4f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Barrel", new Vector3(2.3f, Floor, -20.4f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(1.5f, Floor, -20.5f), new Vector3(0.62f, 0.85f, 0.62f), 40f, Stuff.Wood);
            Prop("Bed", new Vector3(3.6f, u.Floor, -16.4f), new Vector3(1f, 0.16f, 2f), 90f);
            Prop("Bed", new Vector3(-0.4f, u.Floor, -16.2f), new Vector3(1f, 0.16f, 2f), 0f);
        }

        /// <summary>Across the water from the inn: one great room, to cross on its beams or on its floor.</summary>
        void FishHall()
        {
            var h = Add(new House
            {
                Name = "Fish", X = -6, Z = -21, Wide = 13, Deep = 7, Floor = Floor, Foot = Bed, High = 3.4f, Pitch = 0.62f, Lofty = true, Porch = new Vector4(0f, 1.4f, 0f, 0f),
                South = "PLLPLLPLLPWWP", North = "PSDDSP..PSDDP", West = "PPLLSSP", East = "PSSLLPP",
            });
            int hall = Room(h, 0, 0, 13, 7, Under(h));
            Lamp(LampKind.Hanging, -2.6f, 3.2f, -17.5f, hall, true);
            Lamp(LampKind.Hanging, 4.2f, 3.2f, -17.5f, hall, false);
            for (int i = 0; i < 3; i++) Beam(new Vector3(-6f, 4.3f, -19.4f + i * 1.9f), new Vector3(7f, 4.3f, -19.4f + i * 1.9f));
            Prop("Table", new Vector3(-2.6f, Floor, -17.4f), new Vector3(2.2f, 0.85f, 0.9f), 0f, Stuff.Wood);
            Prop("Table", new Vector3(3.2f, Floor, -18.8f), new Vector3(2.2f, 0.85f, 0.9f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-5.4f, Floor, -14.6f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-5.4f, Floor, -15.5f), new Vector3(0.7f, 0.95f, 0.7f), 30f, Stuff.Wood);
            Prop("Crate", new Vector3(6.3f, Floor, -14.8f), new Vector3(1f, 1f, 1f), 0f, Stuff.Wood);
            Prop("Rack", new Vector3(-0.4f, Floor, -20.6f), new Vector3(2.4f, 1.5f, 0.4f), 0f, Stuff.Wood);
        }

        void Home(bool south)
        {
            var h = Add(new House
            {
                Name = "Home", X = 12, Z = -20, Wide = 8, Deep = 6, Floor = Floor, Foot = Bed, Roof = RoofKind.Hip, Porch = new Vector4(0f, 1.4f, 0f, 0f),
                South = "PLLPPLLP", North = "PSDDPSSP", West = "PSDDSP", East = "PPLLPP",
            }.Add(false, 4, 0, "PSDDSP"));
            Lamp(LampKind.Floor, 13f, Floor, -18.8f, Room(h, 0, 0, 4, 6), south);
            Lamp(LampKind.Hanging, 18f, 3.05f, -16.6f, Room(h, 4, 0, 8, 6), !south);
            Prop("Table", new Vector3(14.6f, Floor, -18.6f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Bed", new Vector3(18.8f, Floor, -18.6f), new Vector3(1f, 0.16f, 2f), 0f);
            Prop("Screen", new Vector3(17.2f, Floor, -18f), new Vector3(1.8f, 1.5f, 0.1f), 80f);
            Prop("Shelf", new Vector3(19.6f, Floor, -14.8f), new Vector3(1.4f, 1.7f, 0.5f), 90f, Stuff.Wood);
        }

        // ------------------------------------------------------------------ out on the water

        void TeaHouse()
        {
            var h = Add(new House
            {
                Name = "Tea", X = 15, Z = -3, Wide = 6, Deep = 6, Floor = Floor, Foot = Bed, Roof = RoofKind.Hip, Pitch = 0.66f, Porch = new Vector4(1f, 1f, 1f, 1f),
                South = "PSDDSP", North = "PSDDSP", West = "SSDDSS", East = "PSDDSP",
            });
            Lamp(LampKind.Floor, 19.8f, Floor, 1.8f, Room(h, 0, 0, 6, 6), true);
            Prop("Table", new Vector3(17.8f, Floor, 0f), new Vector3(1.3f, 0.36f, 0.8f), 90f, Stuff.Wood);
            Prop("Screen", new Vector3(19.4f, Floor, -1.8f), new Vector3(1.8f, 1.5f, 0.1f), -40f);
        }

        /// <summary>How far out, as a part of its size, and how high it is there: ring after ring, from the lake's bed to the top.</summary>
        public static readonly float[] Rings = { 1.12f, Bed, 0.98f, 0.1f, 0.86f, 0.62f, 0.7f, 0.98f, 0.45f, 1.22f };

        void Island()
        {
            var mid = new Vector3(-17.5f, 0f, 0f);
            var size = new Vector3(5.6f, 1.22f, 4.2f);
            const int sides = 12;
            for (int r = 0; r + 3 < Rings.Length; r += 2)
            {
                var c = new Vector3[sides * 2];
                for (int i = 0; i < sides; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        Vector3 d = Solid.Dir(360f * (i + 0.5f) / sides) * Rings[r + k * 2];
                        c[i + k * sides] = mid + new Vector3(d.x * size.x, Rings[r + k * 2 + 1], d.z * size.z);
                    }
                Solids.Add(Solid.Hull(Stuff.Earth, c));
            }
            Prop("Island", mid, size, 0f);
            Shrine(new Vector3(-18.6f, 1.2f, 0f), 90f);
            Torii(new Vector3(-14.6f, 1.05f, 0f), 3.1f, 90f);
            Toro(-16.2f, 1.7f, true, 1.18f);
            Toro(-16.2f, -1.7f, false, 1.18f);
            Tree("Pine", new Vector3(-20.6f, 0.68f, 2.6f), 6.8f, 20f, 2.6f, 3.9f, 5.1f);
            Tree("Cherry", new Vector3(-20.4f, 0.68f, -2.7f), 5f, 60f, 2.2f, 2.8f, 3.4f);
        }

        /// <summary>In the middle of it all. Its top beam can be walked along, for whoever gets up there.</summary>
        void GreatTorii()
        {
            const float w = 3.7f, high = 6.6f, wing = 5.05f, bow = 0.42f;
            Prop("GreatTorii", Vector3.zero, new Vector3(2f * w, high, 3f), 0f);
            foreach (int s in new[] { -1, 1 })
            {
                Solids.Add(Solid.Post(new Vector3(s * w, Bed, 0f), 0.42f, 0.3f, high - 0.4f - Bed, 8, Stuff.Wood));
                foreach (float z in new[] { -1.5f, 1.5f }) { Solids.Add(Solid.Post(new Vector3(s * w, Bed, z), 0.2f, 0.18f, 3.25f - Bed, 6, Stuff.Wood)); Thin(); }
                foreach (float y in new[] { 1.3f, 2.5f }) { Box(s * w - 0.07f, y - 0.12f, -1.75f, s * w + 0.07f, y + 0.12f, 1.75f, Stuff.Wood); Thin(); }
            }
            Box(-w - 0.55f, high - 1.8f, -0.12f, w + 0.55f, high - 1.4f, 0.12f, Stuff.Wood);
            Thin();
            float Y(float x) => high + bow * (x / wing) * (x / wing);
            for (int i = 0; i < 6; i++)
            {
                float a = -wing + 2f * wing * i / 6f, b = a + 2f * wing / 6f;
                Solids.Add(Solid.Sheet(new Vector3(a, Y(a), -0.3f), new Vector3(a, Y(a), 0.3f), new Vector3(b, Y(b), -0.3f), new Vector3(b, Y(b), 0.3f), 0.6f, Stuff.Wood));
                Thin();
            }
            Lines.Add(new Line { A = new Vector3(-wing + 0.15f, high + bow, 0f), B = new Vector3(wing - 0.15f, high + bow, 0f), Kind = LineKind.Beam, Sag = bow });
        }

        void Water_()
        {
            // Out to the tea house over planks that zigzag, as evil spirits only go straight; to the island from post to post
            foreach (int s in new[] { 1, -1 })
            {
                void Plank(float x, float a, float b) => Deck(x, x + 1.4f, s > 0 ? a : -b, s > 0 ? b : -a, Top - 0.02f, Bed);
                Plank(17f, -10.4f, -7.4f);
                Plank(18.4f, -8.6f, -5.4f);
                Plank(17f, -6.6f, -3.9f);
                Post(new Vector3(-21f, Bed, s * -8.6f), 1f);
                Post(new Vector3(-19.6f, Bed, s * -7.2f), 1.3f);
                Post(new Vector3(-20.4f, Bed, s * -5.6f), 1.1f);
            }
            // Lanterns set adrift. Some of them are bright enough to be seen by.
            foreach (var at in new[] { new Vector2(1f, -3.4f), new Vector2(-1.2f, 2.9f), new Vector2(6.6f, 1.7f), new Vector2(-6.8f, -1.9f) }) Lamp(LampKind.Afloat, at.x, 0.26f, at.y, -1, true);
            foreach (var at in new[] { new Vector2(-1.6f, -5.4f), new Vector2(-0.5f, -1.2f), new Vector2(0.9f, 1f), new Vector2(0.5f, 5.2f), new Vector2(2.7f, 7f), new Vector2(-3f, 6.8f), new Vector2(8.5f, 6.4f), new Vector2(-8.6f, 4.6f), new Vector2(12f, 1f), new Vector2(-3.7f, -7.7f) })
                Prop("Afloat", new Vector3(at.x, 0f, at.y), new Vector3(0.4f, 0.4f, 0.4f), at.x * 37f);
        }
    }
}
