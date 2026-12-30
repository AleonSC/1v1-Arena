using UnityEngine;

namespace Den.Sim
{
    /// <summary>What a guest can do with their arms while they stand about. In the order they have on the wheel, clockwise from the top.</summary>
    public enum Emote : byte { None, Wave, Clap, Dance, Flex, Bow, Laugh, Facepalm, Shrug }

    /// <summary>The emotes: their names, how long they last and where they are on the wheel. What they look like is in Stance.Emote.cs.</summary>
    public static class Emotes
    {
        public const int Count = 8;
        /// <summary>How long it takes to get into one, and out of it again.</summary>
        public const float Fade = 0.36f;
        /// <summary>Seconds between two claps, and between two beats of the dance.</summary>
        public const float ClapTime = 0.30f, Beat = 0.5f;

        static readonly string[] names = { "", "Wave", "Clap", "Dance", "Flex", "Bow", "Laugh", "Facepalm", "Shrug" };
        static readonly float[] longs = { 0f, 2.2f, 2.7f, float.PositiveInfinity, 2.7f, 2.15f, 2.8f, 2.5f, 1.9f };

        public static string Name(Emote e) => names[(int)e];
        /// <summary>Seconds. Whoever dances does so until they walk off.</summary>
        public static float Long(Emote e) => longs[(int)e];

        /// <summary>Which way one is from the middle of the wheel. x: to the right, y: up.</summary>
        public static Vector2 Way(Emote e)
        {
            float a = ((int)e - 1) * 2f * Mathf.PI / Count;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        }

        /// <summary>The one that way.</summary>
        public static Emote At(Vector2 way) => (Emote)(1 + (Mathf.RoundToInt(Mathf.Atan2(way.x, way.y) * Count / (2f * Mathf.PI)) + Count) % Count);

        /// <summary>How the wheel looks on the screen: from its middle to the names at its sides, and to those above and below, and how big a name is.</summary>
        public const float Across = 200f, Upright = 132f, Wide = 176f, High = 48f;
        /// <summary>How near its middle a mouse is on none of them. 1: on the ring.</summary>
        const float Hub = 0.4f;

        /// <summary>The one a mouse is on, that far from the middle of the wheel (y: up): the name under it, or else the one that way.</summary>
        public static Emote Under(Vector2 from)
        {
            for (int i = 1; i <= Count; i++)
            {
                Vector2 way = Way((Emote)i);
                if (Mathf.Abs(from.x - way.x * Across) <= Wide / 2f && Mathf.Abs(from.y - way.y * Upright) <= High / 2f) return (Emote)i;
            }
            var ring = new Vector2(from.x / Across, from.y / Upright);
            return ring.magnitude < Hub ? Emote.None : At(ring);
        }

        /// <summary>The same place, or the nearest one on the ring if it's further out.</summary>
        public static Vector2 Within(Vector2 from) => from / Mathf.Max(1f, new Vector2(from.x / Across, from.y / Upright).magnitude);

        /// <summary>How many times their hands have met by then.</summary>
        public static int Claps(float act) => Mathf.FloorToInt(act / ClapTime);
    }
}
