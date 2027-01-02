namespace Sector.Sim
{
    /// <summary>
    /// "Sector 7 Loop": where the targets stand, and which part of it is heard where. The targets stand on hits that are in the recording, so a
    /// change here has to be checked against it. Art/DoubleTime/song.py cuts the file (Resources/DoubleTime/Sector7Loop.ogg) out of the whole song.
    /// </summary>
    public static class Song
    {
        /// <summary>Beats a minute in the recording.</summary>
        public const float Tempo = 108f;

        /// <summary>For every bar of every leg: which sixteenth a target stands on, and how high its note is. That's how high it hovers.</summary>
        public static readonly string[][] Chart =
        {
            new[] { "8 60, 12 65", "0 60, 4 63, 8 60", "0 63, 4 59, 8 66, 12 66, 14 66", "0 63, 4 61, 8 62", "0 78, 4 72, 8 72, 12 72", "0 60, 4 72, 6 63, 8 72", "0 81, 4 81, 8 74, 12 74, 14 66", "0 71, 4 71, 8 74" },
            new[] { "8 60, 12 64, 14 60", "0 72, 4 60, 6 67, 8 72", "0 59, 4 66, 8 71, 10 66, 12 59", "0 66, 2 66, 4 71, 8 74", "0 71, 4 79, 6 72, 8 72, 12 72", "0 72, 2 60, 4 72, 8 72", "0 78, 4 78, 8 71, 10 59, 12 78", "0 71, 4 87, 6 66, 8 71" },
            new[] { "8 75, 12 75, 14 60", "0 75, 2 67, 4 72, 6 60, 8 74", "0 74, 3 67, 6 74, 8 74, 12 62, 14 74", "0 62, 4 67, 6 74, 8 62", "0 60, 2 65, 4 68, 6 77, 8 77, 10 65, 12 75", "0 68, 2 75, 4 68, 7 79", "0 87, 3 67, 6 77, 9 67, 12 79, 14 67", "0 67, 2 75, 5 67, 8 79" },
        };

        /// <summary>Which beat of the whole song belongs to a beat of the part a player is in.</summary>
        public static float Beat(Phase phase, int leg, float beat)
        {
            switch (phase)
            {
                case Phase.Run: return (leg == 0 ? 16f : leg == 1 ? 144f : 208f) + beat;
                case Phase.Aim: return (leg == 0 ? 176f : 183f) + beat;
                case Phase.Done: return 240f + (beat < 12f ? beat : 12f + (beat - 12f) % 4f); // the last bar goes round
                default: return (leg == 0 ? 136f : 200f) + (beat % 8f + 8f) % 8f;
            }
        }

        /// <summary>Beats of the song that the recording has: from the first to the second, and from the third to the fourth. In between something was cut out.</summary>
        public const float From = 11f, Cut = 49f, Goes = 135f, End = 257f;
        /// <summary>Seconds in the file before the song. A click in it says where that is, whatever has been done to the file since.</summary>
        public const float Before = 0.25f, Click = 0.1f;

        /// <summary>Seconds into the file for a beat of the whole song.</summary>
        public static float Second(float beat) => Before + (beat < 100f ? beat - From : beat - (Goes - (Cut - From))) * 60f / Tempo;
    }
}
