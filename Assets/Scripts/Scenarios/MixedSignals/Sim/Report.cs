using UnityEngine;

namespace Belt.Sim
{
    /// <summary>What has come out so far, while the boxes are being opened.</summary>
    public static class Report
    {
        /// <summary>How many right ones of a box have been counted by now.</summary>
        public static int Right(Sorting g, int p, int box)
        {
            if (!g.Over || box > g.Box) return 0;
            int all = g.S[p].Good[box];
            return box < g.Box ? all : Mathf.RoundToInt(all * Mathf.Clamp01((g.InBox - 0.4f) / 1.0f));
        }

        /// <summary>How many wrong ones have come back out of it.</summary>
        public static int Wrong(Sorting g, int p, int box)
        {
            if (!g.Over || box > g.Box) return 0;
            int all = g.S[p].Bad[box];
            if (box < g.Box || g.InBox > 1.75f) return all;
            return Mathf.Clamp(Mathf.FloorToInt((g.InBox - 0.75f) / 0.13f) + 1, 0, Mathf.Min(all, Side.Shows));
        }

        /// <summary>The points so far. What the other one fell for comes last.</summary>
        public static int Score(Sorting g, int p)
        {
            int n = 0;
            for (int k = 0; k < Place.Outs; k++) n += Right(g, p, k) - Wrong(g, p, k);
            return g.Over && g.Box >= Place.Outs && g.InBox > 0.8f ? n + g.S[p].Fooled : n;
        }

        /// <summary>Everybody knows who has won.</summary>
        public static bool Told(Sorting g) => g.Over && g.Box >= Place.Outs && g.InBox > 1.4f;
    }
}
