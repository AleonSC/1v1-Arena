using UnityEngine;

namespace Moon.Sim
{
    /// <summary>
    /// A town on the night of its festival: shop against shop on both sides of a wide street, a lane behind them, and a second way
    /// along over the roofs. In the street: the drum on its tower, a festival car, stalls, and strings of lanterns to cross on.
    /// </summary>
    public sealed class VillageTown : Village
    {
        protected override void Make()
        {
            Name = "Town";
            Storey = 3f;
            Starts(new Vector3(-12f, 0f, -16f), 90f, new Vector3(12f, 0f, 16f), 270f);
            Box(-X - 6f, -4f, -Z - 6f, X + 6f, 0f, Z + 6f, Stuff.Earth);
            Both(Side);
            Stage();
            Car(new Vector3(13.6f, 0f, 1f), 78f);
            Tower(-15.6f, -0.6f);
            Prop("Well", new Vector3(-8.2f, 0f, 1.6f), new Vector3(1.5f, 0.85f, 1.5f), 0f, Stuff.Stone);
            // Lanterns on ropes: from the drum to the roofs, and across the street at either end
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Line(LineKind.Rope, a * 2.4f, b * 2.4f, a * 4.3f, b * 7.4f, 0.3f);
                Line(LineKind.Rope, a * 2.5f, b * 1.6f, a * 13f, b * 6.6f, 0.6f);
            }
            Line(LineKind.Rope, -20f, -6.6f, -20f, 6.6f, 0.6f);
            Line(LineKind.Rope, 19.5f, -6.6f, 19.5f, 6.6f, 0.6f);
        }

        // ------------------------------------------------------------------ one side of the street

        void Side(int s)
        {
            Shop("Shop0", -27, 10, true, "PLLP..PLLP", "PLLPPLLP", s > 0);
            Shop("Shop1", -16, 9, false, "PLLP..PLP", null, true);
            Shop("Shop2", -5, 10, true, "PSSP..PSSP", "PSDDDDSP", true);
            Shop("Shop3", 7, 8, false, "PSSP..LP", null, true);
            Shop("Shop4", 16, 11, true, "PLLP..PLLLP", "PLLPPPLLP", s < 0);

            // Behind them a lane, and low houses along the wall, all of them shut for the night
            foreach (var (x, w) in new[] { (-27, 11), (-14, 12), (0, 12), (14, 13) })
                Add(new House
                {
                    Name = "Row", X = x, Z = -22, Wide = w, Deep = 4, Floor = 0.3f, High = 2.2f, Eave = 0.6f, Shut = true,
                    South = new string('P', w), North = "PWWPLLPWWPLLPP".Substring(0, w - 1) + "P", West = "PPPP", East = "PPPP",
                });
            Lamp(LampKind.Hanging, -17.6f, 2f, -14.7f, -1, true);
            Lamp(LampKind.Hanging, -5.6f, 2f, -14.7f, -1, s > 0);
            Prop("Barrel", new Vector3(-8.4f, 0f, -14.6f), new Vector3(0.7f, 0.95f, 0.7f), 0f, Stuff.Wood);
            Prop("Barrel", new Vector3(-9.2f, 0f, -14.65f), new Vector3(0.7f, 0.95f, 0.7f), 30f, Stuff.Wood);
            Prop("Crate", new Vector3(-6f, 0f, -12f), new Vector3(1f, 1f, 1f), 8f, Stuff.Wood);
            Prop("Crate", new Vector3(-6.1f, 1f, -12f), new Vector3(0.8f, 0.8f, 0.8f), 20f, Stuff.Wood);
            Prop("Crate", new Vector3(6f, 0f, -10f), new Vector3(1f, 1f, 1f), -8f, Stuff.Wood);
            Prop("Wood", new Vector3(2f, 0f, -14.65f), new Vector3(3f, 1.2f, 0.9f), 0f, Stuff.Wood);
            Prop("Cart", new Vector3(21f, 0f, -16f), new Vector3(1.5f, 0.95f, 2.6f), 90f, Stuff.Wood);

            // Over the roof in the middle, a deck for drying clothes
            Deck(-1.9f, 1.9f, -12f, -9.3f, 7.35f, 5.6f);
            Railing(new Vector3(-1.85f, 7.35f, -12f), new Vector3(-1.85f, 7.35f, -9.3f));
            Railing(new Vector3(1.85f, 7.35f, -12f), new Vector3(1.85f, 7.35f, -9.3f));
            Prop("Washing", new Vector3(-1.5f, 7.35f, -10.65f), new Vector3(0.1f, 2f, 2.5f), 0f);

            foreach (var (x, z) in new[] { (-22.5f, -4.4f), (-11.5f, -4.6f), (8f, -4.4f), (22f, -4.7f) }) Stall(new Vector3(x, 0f, z), 0f);
            Lamp(LampKind.Hanging, -10.4f, 2.3f, -4.2f, -1, true);
            Lamp(LampKind.Hanging, 23.1f, 2.3f, -4.3f, -1, true);

            Fence(new Vector3(-X, 0f, -Z), new Vector3(X, 0f, -Z), 2.5f);
            Fence(new Vector3(-X, 0f, -Z), new Vector3(-X, 0f, -3f), 2.5f);
            Fence(new Vector3(X, 0f, -Z), new Vector3(X, 0f, -3f), 2.5f);
            Gate(new Vector3(-X, 0f, 0f), 90f);
        }

        /// <summary>Open to the street, with a door at the back to the lane; and some with a floor on top.</summary>
        void Shop(string name, int x, int w, bool top, string front, string upstairs, bool lit)
        {
            const int z = -14;
            var h = Add(new House
            {
                Name = name, X = x, Z = z, Wide = w, Deep = 7, Floor = 0.25f, High = top ? 2.5f : 2.9f, Roof = top ? RoofKind.Skirt : RoofKind.Gable, Pitch = top ? 0.36f : 0.52f,
                South = (new string('P', (w - 4) / 2) + "PWWP" + new string('P', w)).Substring(0, w), North = front, West = "PPPPPPP", East = "PPPPPPP",
            });
            int door = front.IndexOf('.') + 1;
            Prop("Noren", new Vector3(x + door, 2.42f, z + 7.18f), new Vector3(1.9f, 0.75f, 0.05f), 0f);
            Prop("Sign", new Vector3(x + door + 1.6f, 1.2f, z + 7.2f), new Vector3(0.4f, 1.2f, 0.08f), 0f);
            Lamp(LampKind.Hanging, x + w - 1.6f, top ? 2.2f : 2.35f, z + 4.6f, Room(h, 0, 0, w, 7, top ? 2.9f : 0f), true);
            Prop("Table", new Vector3(x + door - 0.4f, h.Floor, z + 3.9f), new Vector3(2f, 0.8f, 0.7f), 0f, Stuff.Wood);
            Prop("Shelf", new Vector3(x + w - 0.4f, h.Floor, z + 2.4f), new Vector3(2f, 1.7f, 0.5f), 270f, Stuff.Wood);
            Prop("Barrel", new Vector3(x + 0.6f, h.Floor, z + 6.3f), new Vector3(0.62f, 0.85f, 0.62f), 0f, Stuff.Wood);
            Prop("Sacks", new Vector3(x + w - 1.2f, h.Floor, z + 6.3f), new Vector3(1.6f, 0.8f, 0.9f), 0f, Stuff.Straw);
            if (!top) return;
            var u = Add(new House
            {
                Name = name + "Top", X = x + 1, Z = z + 1, Wide = w - 2, Deep = 5, Floor = 3.15f, High = 2.2f, Roof = name == "Shop2" ? RoofKind.Hip : RoofKind.Gable, Upper = true,
                South = "PLLPPPPPP".Substring(0, w - 3) + "P", North = upstairs, West = "PPPPP", East = "PPPPP",
            });
            Lamp(LampKind.Floor, x + w - 1.8f, u.Floor, z + 5.4f, Room(u, 0, 0, w - 2, 5), lit);
            // Up along the back wall, with room to get past it to the back door
            Upstairs(u, x + 2.6f, z + 1f, x + 7f, z + 2.4f, new Vector3(x + 7f, h.Floor, z + 1.7f), 270f, 4.4f);
            Prop("Rail", new Vector3(x + 4.8f, u.Floor, z + 2.45f), new Vector3(4.4f, 0.8f, 0.08f), 0f, Stuff.Wood);
            Prop("Bed", new Vector3(x + 3.4f, u.Floor, z + 4.4f), new Vector3(1f, 0.16f, 2f), 90f);
        }

        // ------------------------------------------------------------------ in the street

        /// <summary>The drum's tower, in the middle of everything.</summary>
        void Stage()
        {
            const float w = 1.9f, y = 2.6f;
            Prop("Stage", Vector3.zero, new Vector3(2f * w, y, 2f * w), 0f);
            foreach (int a in new[] { -1, 1 })
            {
                foreach (int b in new[] { -1, 1 }) Solids.Add(Solid.Post(new Vector3(a * w, 0f, b * w), 0.13f, 0.11f, y + 2.5f, 6, Stuff.Wood));
                Railing2(new Vector3(a * 2.35f, y, 0f), 90f);
                Railing2(new Vector3(0f, y, a * 2.35f), 0f);
            }
            Box(-w, 0f, -w, w, y - 0.16f, w, Stuff.Straw);
            Box(-w - 0.5f, y - 0.16f, -w - 0.5f, w + 0.5f, y, w + 0.5f, Stuff.Wood);
            Solids.Add(Solid.Post(new Vector3(0f, y, 0f), 0.65f, 0.65f, 1.7f, 8, Stuff.Wood));
            Prop("StageDrum", new Vector3(0f, y, 0f), new Vector3(1.3f, 1.7f, 1.3f), 30f);
            Canopy(-2, -2, 4, 4, y + 2.5f, 0.8f, 0.5f);
            Lamp(LampKind.Hanging, 1.2f, y + 1.7f, 1.2f, -1, true);
            Prop("Crate", new Vector3(-3f, 0f, 0.4f), new Vector3(1f, 1f, 1f), 6f, Stuff.Wood);
            Prop("Crate", new Vector3(3f, 0f, -0.4f), new Vector3(1f, 1f, 1f), -10f, Stuff.Wood);
        }

        /// <summary>All along one side of the stage. It belongs to its model.</summary>
        void Railing2(Vector3 at, float yaw)
        {
            Block(at, yaw, -2.4f, 0f, -0.05f, 2.4f, 0.75f, 0.05f, Stuff.Wood);
            Thin();
            Solids[Solids.Count - 1].Open = true;
        }

        /// <summary>The festival car: on four wheels, and as high as a roof.</summary>
        void Car(Vector3 at, float yaw)
        {
            Prop("Car", at, new Vector3(2.7f, 5.64f, 4.8f), yaw);
            Block(at, yaw, -1.25f, 0f, -2.2f, 1.25f, 1.25f, 2.2f, Stuff.Wood);
            Block(at, yaw, -1.12f, 1.25f, -1.72f, 1.12f, 2.7f, 1.72f, Stuff.Straw);
            Block(at, yaw, -1.35f, 2.7f, -1.95f, 1.35f, 2.85f, 1.95f, Stuff.Wood);
            foreach (int a in new[] { -1, 1 })
            {
                foreach (int b in new[] { -1, 1 }) Solids.Add(Solid.Post(In(at, yaw, a * 1.15f, 2.85f, b * 1.75f), 0.09f, 0.09f, 1.85f, 4, Stuff.Wood));
                Block(at, yaw, a * 1.3f - 0.04f, 2.85f, -1.9f, a * 1.3f + 0.04f, 3.45f, 1.9f, Stuff.Wood);
                Thin();
                Solids[Solids.Count - 1].Open = true;
                Solids.Add(Solid.Sheet(In(at, yaw, 0f, 5.64f, -2.4f), In(at, yaw, 0f, 5.64f, 2.4f), In(at, yaw, a * 1.8f, 4.56f, -2.4f), In(at, yaw, a * 1.8f, 4.56f, 2.4f), 0.22f, Stuff.Tile));
            }
        }
    }
}
