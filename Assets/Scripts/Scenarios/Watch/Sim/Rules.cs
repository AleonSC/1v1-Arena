using UnityEngine;

namespace Watch.Sim
{
    /// <summary>The numbers that You Watch It is played with. Lengths are in steps of its own, of 20 cm.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        /// <summary>From one player to the other, and where it stands at first: in the middle.</summary>
        public const int Far = 20, Start = Far / 2;
        /// <summary>It takes one every so many seconds.</summary>
        public const float Step = 0.25f;
        /// <summary>For this long it stands still when it has just been looked at, or has just turned on the other one.</summary>
        public const float Still = 0.15f, Turn = 0.35f;

        /// <summary>Pins in a lock, and the seconds that one takes.</summary>
        public const int Pins = 5;
        public const float Pin = 3.6f;
        /// <summary>To get a head down, or up again.</summary>
        public const float Head = 0.32f;
        /// <summary>
        /// Look it in the face for this long, without a break, and it goes for the other one. The nearer it has come, the quicker: otherwise whoever
        /// looks up at once, every time, would always win.
        /// </summary>
        public static float Stare(int away) => 0.8f + 2.2f * Mathf.Clamp01((away - 2) / 16f);

        /// <summary>The bulb lasts this long. It blinks for the first time after First, for about Dark, and then more and more often.</summary>
        public const float Bulb = 45f, First = 14f, Dark = 0.6f;
    }
}
