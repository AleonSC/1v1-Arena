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

        /// <summary>How many times their hands have met by then.</summary>
        public static int Claps(float act) => Mathf.FloorToInt(act / ClapTime);
    }
}
