using UnityEngine;

namespace Beach.Sim
{
    public enum Kind { Teapot, Bucket, Potty, Pail, Can, Bowl, Wellies, Pot, Cooler, Barrow, Tub }

    /// <summary>Something to carry water in.</summary>
    public struct Vessel
    {
        public string Name;
        /// <summary>What goes in, how fast it fills in the sea, how fast one is with it (a part of how fast one could be), and how much it slops about (a bucket: 1).</summary>
        public float Litres, Fill, Pace, Slosh;
        /// <summary>It takes both hands and all of one's back: no swinging a paddle.</summary>
        public bool Big;
    }

    /// <summary>A beach: where the water begins, where the tanks are, what stands in the way, and what lies about. x: east, y: out to sea.</summary>
    public static class Shore
    {
        public static readonly Vessel[] Vessels =
        {
            new Vessel { Name = "Teapot", Litres = 5f, Fill = 5f, Pace = 1f, Slosh = 0.25f },
            new Vessel { Name = "Bucket", Litres = 8f, Fill = 6f, Pace = 0.98f, Slosh = 1f },
            new Vessel { Name = "Potty", Litres = 8f, Fill = 6f, Pace = 0.98f, Slosh = 1.1f },
            new Vessel { Name = "Pail", Litres = 10f, Fill = 6f, Pace = 0.95f, Slosh = 1f },
            new Vessel { Name = "Watering can", Litres = 11f, Fill = 5f, Pace = 0.93f, Slosh = 0.3f },
            new Vessel { Name = "Goldfish bowl", Litres = 12f, Fill = 6f, Pace = 0.92f, Slosh = 1.2f },
            new Vessel { Name = "Wellies", Litres = 13f, Fill = 6f, Pace = 0.9f, Slosh = 0.8f },
            new Vessel { Name = "Stockpot", Litres = 16f, Fill = 6f, Pace = 0.8f, Slosh = 0.9f },
            new Vessel { Name = "Cool box", Litres = 20f, Fill = 6f, Pace = 0.64f, Slosh = 0.3f },
            new Vessel { Name = "Wheelbarrow", Litres = 27f, Fill = 6.5f, Pace = 0.57f, Slosh = 1.4f, Big = true },
            new Vessel { Name = "Bathtub", Litres = 38f, Fill = 7f, Pace = 0.42f, Slosh = 0.8f, Big = true },
        };

        public static readonly Vector2[] Tanks = { new Vector2(-5.7f, -1.3f), new Vector2(5.7f, -1.3f) };
        public static readonly Vector2[] Starts = { new Vector2(-3.5f, -1.3f), new Vector2(3.5f, -1.3f) };
        public const float TankRound = 1.1f;
        public static readonly Vector2 Tower = new Vector2(0f, 5.15f);

        /// <summary>What nobody walks through: x, y, how wide.</summary>
        public static readonly Vector3[] Blocks =
        {
            new Vector3(-5.7f, -1.3f, TankRound), new Vector3(5.7f, -1.3f, TankRound), new Vector3(0f, 5.15f, 0.85f),
            new Vector3(-2.7f, 3.1f, 0.62f), // a sandcastle
            new Vector3(2.75f, 3.1f, 0.60f), // a deckchair
        };

        /// <summary>Pairs of about the same use. One of each lies on the left, the other just as far on the right.</summary>
        static readonly Kind[,] pairs = { { Kind.Bowl, Kind.Can }, { Kind.Wellies, Kind.Pot }, { Kind.Bucket, Kind.Potty }, { Kind.Teapot, Kind.Pail } };
        static readonly Vector2[] sides = { new Vector2(1.9f, 0.9f), new Vector2(2.3f, -2.3f), new Vector2(4.3f, 0.8f), new Vector2(5.1f, 2.9f) };
        static readonly Vector2[] middle = { new Vector2(0f, 2.3f), new Vector2(0f, 0f), new Vector2(0f, -2.3f) };
        static readonly Kind[] large = { Kind.Cooler, Kind.Barrow, Kind.Tub };

        /// <summary>Where the water begins.</summary>
        public static float Edge(float x) => 4.75f + 0.28f * Mathf.Cos(x * 0.62f) + 0.12f * Mathf.Cos(x * 1.5f);
        /// <summary>How far somebody can go to either side: the picture is narrower in front.</summary>
        public static float Side(float y) => Mathf.Min(8.2f, 6.6f + 0.3f * (y + 3.1f));
        public const float South = -2.7f, Out = 1.7f;

        public static bool Wet(Vector2 at) => at.y > Edge(at.x);
        public static bool Deep(Vector2 at) => at.y > Edge(at.x) + Rules.Deep;

        /// <summary>The nearest spot to that one where somebody can stand.</summary>
        public static Vector2 Clear(Vector2 at, float body)
        {
            foreach (var b in Blocks)
            {
                var off = at - new Vector2(b.x, b.y);
                float far = off.magnitude, least = b.z + body;
                if (far >= least) continue;
                at = new Vector2(b.x, b.y) + (far > 0.001f ? off / far : Vector2.down) * least;
            }
            at.y = Mathf.Clamp(at.y, South, Edge(at.x) + Out);
            float side = Side(at.y);
            at.x = Mathf.Clamp(at.x, -side, side);
            return at;
        }

        /// <summary>Where everything lies today.</summary>
        public static void Scatter(Foresight.Dice dice, Item[] items)
        {
            void Swap<T>(T[] all) { for (int i = all.Length - 1; i > 0; i--) { int k = dice.Next(i + 1); var t = all[i]; all[i] = all[k]; all[k] = t; } }
            var spots = (Vector2[])sides.Clone(); var mids = (Vector2[])middle.Clone();
            Swap(spots); Swap(mids);
            for (int i = 0; i < spots.Length; i++)
            {
                int left = dice.Next(2);
                float dx = (float)dice.NextDouble() * 0.5f - 0.25f, dy = (float)dice.NextDouble() * 0.5f - 0.25f;
                for (int k = 0; k < 2; k++) items[(int)pairs[i, k]].Pos = Clear(new Vector2((spots[i].x + dx) * (k == left ? -1f : 1f), spots[i].y + dy), 0.4f);
            }
            for (int i = 0; i < large.Length; i++) items[(int)large[i]].Pos = mids[i];
            for (int i = 0; i < items.Length; i++) { items[i].By = -1; items[i].Yaw = (float)dice.NextDouble() * 360f - 180f; }
            foreach (var k in large) items[(int)k].Yaw = 90f + (dice.Next(2) == 0 ? 20f : -20f);
        }
    }

    /// <summary>What has become of one of them.</summary>
    public struct Item
    {
        /// <summary>Who carries it, or -1.</summary>
        public int By;
        public Vector2 Pos;
        public float Yaw;
        /// <summary>Litres in it.</summary>
        public float Water;
        /// <summary>Somebody has punctured it, and it leaks.</summary>
        public bool Holed;
    }
}
