using UnityEngine;

namespace Train
{
    /// <summary>
    /// What goes by: the train stands still, and the desert comes to it. Everything has a spot along a loop and moves back by how far
    /// they have ridden. Only sums in here.
    /// </summary>
    public static class TrainLand
    {
        public readonly struct Prop
        {
            public readonly string Name;
            public readonly Vector3 At;
            public readonly float Turn, Size;
            public Prop(string name, float x, float y, float z, float turn, float size) { Name = name; At = new Vector3(x, y, z); Turn = turn; Size = size; }
        }

        /// <summary>A piece of ground, as in desert.py, and after how far the same things come round again: near ones and mountains.</summary>
        public const float Tile = 24f, Loop = Tile * 15f, FarLoop = 2600f;
        /// <summary>Pieces of ground and of track, and where the first of them is.</summary>
        public const int Grounds = 24, Tracks = 12;
        public const float GroundFrom = -Tile * 11f, TrackFrom = -Tile * 9f;

        public static readonly Prop[] Near =
        {
            // plant.py from here
            new Prop("Pole", -5.60f, -4.88f, -174.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.93f, -138.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.88f, -102.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.93f, -66.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.88f, -30.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.93f, 6.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.88f, 42.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.93f, 78.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.88f, 114.0f, 0f, 1.00f),
            new Prop("Pole", -5.60f, -4.93f, 150.0f, 0f, 1.00f),
            new Prop("Tower", -9.60f, -4.83f, 60.0f, 180f, 1.00f),
            new Prop("Skull", 3.30f, -4.95f, -20.0f, 200f, 1.10f),
            new Prop("Skull", -4.40f, -4.98f, 110.0f, 40f, 1.00f),
            new Prop("Saguaro", 49.55f, -4.34f, -93.8f, 136f, 1.16f),
            new Prop("Saguaro", 16.61f, -4.72f, -25.0f, 145f, 1.01f),
            new Prop("Saguaro", 19.68f, -5.04f, -127.3f, 253f, 0.95f),
            new Prop("Saguaro", 44.55f, -4.62f, -26.6f, 104f, 1.24f),
            new Prop("Saguaro", -12.39f, -4.88f, -83.8f, 105f, 1.09f),
            new Prop("Saguaro", 11.02f, -4.82f, -154.5f, 81f, 0.95f),
            new Prop("Saguaro", -51.68f, -4.91f, 62.5f, 44f, 0.92f),
            new Prop("Saguaro", -10.02f, -4.96f, 95.1f, 338f, 0.91f),
            new Prop("Saguaro", -4.81f, -4.97f, -155.3f, 217f, 1.15f),
            new Prop("Saguaro", -8.37f, -4.92f, 30.2f, 14f, 0.97f),
            new Prop("Saguaro", 7.25f, -4.93f, -89.8f, 304f, 1.17f),
            new Prop("Saguaro", 36.50f, -4.71f, 83.2f, 338f, 1.22f),
            new Prop("Saguaro", -14.24f, -4.83f, -15.6f, 222f, 1.08f),
            new Prop("Saguaro", 17.26f, -4.77f, 102.0f, 339f, 0.81f),
            new Prop("Saguaro", 38.36f, -4.79f, -69.7f, 146f, 1.16f),
            new Prop("Saguaro", 26.49f, -4.66f, -168.3f, 38f, 0.87f),
            new Prop("Saguaro", 8.87f, -4.89f, 114.8f, 190f, 1.22f),
            new Prop("Rocks", -28.65f, -5.21f, 2.5f, 144f, 1.07f),
            new Prop("Rocks", -41.99f, -4.84f, -72.5f, 50f, 1.53f),
            new Prop("Rocks", 4.21f, -4.93f, -144.1f, 331f, 1.09f),
            new Prop("Rocks", -44.15f, -4.40f, 126.0f, 293f, 1.01f),
            new Prop("Rocks", -24.75f, -5.24f, 70.3f, 336f, 1.20f),
            new Prop("Rocks", 5.87f, -4.99f, -179.7f, 356f, 1.84f),
            new Prop("Rocks", -19.67f, -4.59f, 10.5f, 203f, 1.78f),
            new Prop("Rocks", -4.50f, -4.95f, -1.7f, 150f, 1.16f),
            new Prop("Rocks", -26.06f, -4.80f, 137.8f, 12f, 1.26f),
            new Prop("Rocks", 38.85f, -4.21f, 30.4f, 155f, 0.76f),
            new Prop("Rocks", -19.05f, -5.02f, 20.4f, 191f, 1.41f),
            new Prop("Rocks", 9.19f, -4.90f, -98.6f, 292f, 0.88f),
            new Prop("Rocks", 4.74f, -4.93f, -47.5f, 64f, 1.03f),
            new Prop("Rocks", 7.48f, -4.91f, 152.9f, 328f, 1.62f),
            new Prop("Cactus", -18.01f, -4.84f, -8.6f, 219f, 0.89f),
            new Prop("Cactus", 6.55f, -4.93f, 47.1f, 109f, 1.29f),
            new Prop("Cactus", 24.15f, -5.35f, 162.3f, 153f, 0.99f),
            new Prop("Cactus", 29.71f, -4.72f, -156.2f, 279f, 1.24f),
            new Prop("Cactus", 15.05f, -4.85f, -104.8f, 315f, 1.14f),
            new Prop("Cactus", -24.73f, -5.00f, -68.1f, 62f, 0.99f),
            new Prop("Cactus", -13.78f, -4.86f, 162.7f, 66f, 1.02f),
            new Prop("Cactus", -4.64f, -4.92f, 49.7f, 262f, 1.09f),
            new Prop("Cactus", -3.41f, -5.00f, 175.6f, 156f, 1.15f),
            new Prop("Cactus", 11.53f, -4.84f, -81.0f, 206f, 1.06f),
            new Prop("Cactus", -21.17f, -5.24f, 121.2f, 265f, 0.90f),
            new Prop("Cactus", 4.18f, -4.93f, -111.9f, 251f, 1.26f),
            new Prop("Cactus", 25.54f, -4.86f, -115.4f, 227f, 1.29f),
            new Prop("Cactus", 15.41f, -4.74f, -135.5f, 239f, 1.15f),
            new Prop("Cactus", 16.41f, -4.89f, -178.3f, 274f, 1.00f),
            new Prop("Cactus", 13.90f, -4.76f, -163.0f, 237f, 1.18f),
            new Prop("Brush", -12.61f, -4.81f, -33.3f, 295f, 1.48f),
            new Prop("Brush", 29.35f, -4.75f, 82.7f, 270f, 0.84f),
            new Prop("Brush", 10.17f, -4.85f, 11.7f, 353f, 1.27f),
            new Prop("Brush", 19.16f, -4.96f, -57.6f, 117f, 1.37f),
            new Prop("Brush", 3.33f, -4.97f, 10.6f, 15f, 1.45f),
            new Prop("Brush", 11.52f, -4.94f, -31.8f, 143f, 1.16f),
            new Prop("Brush", 4.18f, -4.93f, -62.1f, 336f, 1.06f),
            new Prop("Brush", 7.63f, -4.94f, 36.4f, 89f, 1.00f),
            new Prop("Brush", -11.93f, -4.83f, -157.7f, 145f, 1.48f),
            new Prop("Brush", 4.02f, -4.95f, 78.2f, 171f, 1.27f),
            new Prop("Brush", 8.97f, -4.88f, -11.9f, 337f, 1.24f),
            new Prop("Brush", -3.63f, -4.96f, 169.8f, 319f, 1.48f),
            new Prop("Brush", -8.76f, -4.99f, -99.4f, 125f, 0.89f),
            new Prop("Brush", -25.97f, -4.82f, -150.1f, 10f, 1.48f),
            new Prop("Brush", 24.76f, -4.85f, -129.4f, 358f, 1.41f),
            new Prop("Brush", 22.35f, -4.84f, -42.2f, 15f, 1.24f),
            new Prop("Brush", -32.65f, -4.79f, -62.7f, 335f, 1.17f),
            new Prop("Brush", 9.65f, -4.82f, 79.6f, 59f, 1.00f),
            new Prop("Brush", -34.37f, -4.85f, -68.9f, 211f, 1.02f),
            new Prop("Brush", -23.85f, -5.27f, -45.3f, 249f, 1.47f),
            new Prop("Brush", -8.19f, -4.98f, -20.7f, 319f, 1.44f),
            new Prop("Brush", -3.60f, -5.01f, -112.4f, 20f, 1.28f),
            new Prop("Brush", 11.91f, -4.94f, 138.6f, 193f, 0.85f),
            new Prop("Brush", 34.08f, -4.74f, -61.0f, 261f, 1.32f),
            new Prop("Brush", -24.82f, -4.92f, 125.2f, 120f, 0.92f),
            new Prop("Brush", 25.75f, -4.92f, 110.9f, 40f, 1.49f),
            new Prop("Brush", 7.37f, -4.87f, 106.6f, 250f, 1.19f),
            new Prop("Brush", -28.43f, -5.18f, -178.4f, 117f, 0.90f),
            new Prop("Brush", 3.72f, -4.93f, 132.3f, 79f, 0.81f),
            new Prop("Brush", 19.77f, -4.85f, 29.7f, 245f, 1.12f),
            // to here
        };

        /// <summary>Far away. Their feet are a little under the sand.</summary>
        public static readonly Prop[] Far =
        {
            new Prop("Mesa1", -330f, -6.5f, -900f, 20f, 1.5f), new Prop("Mesa3", -520f, -6.5f, -560f, 190f, 2.2f), new Prop("Mesa2", -260f, -6.5f, -250f, 70f, 1.3f), new Prop("Mesa1", -640f, -6.5f, 60f, 140f, 2.6f),
            new Prop("Mesa4", -120f, -6f, 120f, 30f, 1.6f), new Prop("Mesa3", -380f, -6.5f, 420f, 300f, 1.6f), new Prop("Mesa2", -430f, -6.5f, 760f, 200f, 2.1f), new Prop("Mesa1", -240f, -6.5f, 1080f, 250f, 1.1f),
            new Prop("Mesa3", 360f, -6.5f, -1010f, 60f, 1.8f), new Prop("Mesa2", 290f, -6.5f, -620f, 160f, 1.5f), new Prop("Mesa1", 520f, -6.5f, -180f, 80f, 2.0f), new Prop("Mesa4", 135f, -6f, 40f, 220f, 1.5f),
            new Prop("Mesa3", 300f, -6.5f, 330f, 10f, 1.4f), new Prop("Mesa1", 420f, -6.5f, 720f, 310f, 1.9f), new Prop("Mesa2", 620f, -6.5f, 1120f, 100f, 2.8f),
        };

        static float Wrap(float z, float loop) => z - loop * Mathf.Floor(z / loop + 0.5f);

        /// <summary>Where it is after so many metres, and in size how much of it there is: at the ends of the loop it grows and goes.</summary>
        public static Vector3 Where(in Prop p, float ride, out float size)
        {
            var at = p.At;
            at.z = Wrap(p.At.z - ride, Loop);
            size = p.Size * (p.Name == "Pole" ? 1f : TrainLine.Smooth((Loop * 0.5f - Mathf.Abs(at.z)) / 14f));
            return at;
        }

        /// <summary>Mountains sink away beyond the horizon instead.</summary>
        public static Vector3 WhereFar(in Prop p, float ride)
        {
            var at = p.At;
            at.z = Wrap(p.At.z - ride, FarLoop);
            at.y -= 95f * p.Size * (1f - TrainLine.Smooth((FarLoop * 0.5f - Mathf.Abs(at.z)) / 420f));
            return at;
        }

        /// <summary>Where the pieces of ground begin.</summary>
        public static float Slip(float ride) => -(ride - Tile * Mathf.Floor(ride / Tile));

        // ---------------------------------------------------------------- the wheels

        public const float Small = 0.42f, Big = 0.86f, Lead = 0.40f, Pin = 0.33f, Gauge = 0.72f;
        /// <summary>Where the axles are: along the engine, and from the middle of a carriage.</summary>
        public static readonly float[] Tender = { 0.85f, 1.75f, 3.45f, 4.35f }, Drivers = { 7.55f, 9.55f }, Leads = { 11.45f, 12.75f };
        public static float Axle(int carriage, int n) => (n < 2 ? -1f : 1f) * (TrainLine.Long[carriage] * 0.5f - 2f) + (n % 2 == 0 ? -0.95f : 0.95f);

        /// <summary>How far a wheel has turned, in degrees.</summary>
        public static float Rolled(float ride, float radius) => Mathf.Repeat(ride / radius, Mathf.PI * 2f) * Mathf.Rad2Deg;

        /// <summary>The middle of the rod on one side of the engine (1: the right one), from the engine's own nought.</summary>
        public static Vector3 Rod(int side, float ride)
        {
            // At first the pins are behind on the right and up on the left: see BigWheel() in cars.py.
            float a = Rolled(ride, Big) * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a);
            return new Vector3(side * (Gauge + 0.17f), TrainLine.Rail + Big + Pin * (side > 0 ? n : c), (Drivers[0] + Drivers[1]) * 0.5f + Pin * (side > 0 ? -c : n));
        }
    }
}
