using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Beach.Sim
{
    /// <summary>
    /// The lifeguard. It looks at one stretch of the water after the other, and now and then it nods off. When and where is settled before
    /// the game begins, so nothing of it has to go over the line. Nobody can tell, but nobody is picked on either. This is only what it
    /// means to do: somebody may wake it, and then it looks elsewhere for a while. Where it really looks is in Game.
    /// </summary>
    public sealed class Pelican
    {
        struct Look { public float From, Until, At; public bool Doze; }
        readonly List<Look> looks = new List<Look>();
        public const float Wide = 6.6f;

        public Pelican(Dice dice)
        {
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            float at = 0f;
            int left = 2 + dice.Next(3), side = dice.Next(2) * 2 - 1;
            looks.Add(new Look { From = 0f, Until = 2f, At = 0f });
            for (float t = 2f; t < Rules.Seconds + 10f;)
            {
                bool doze = --left <= 0;
                if (doze) left = Rules.DozeOne - 1 + dice.Next(3);
                // Mostly to the other side, so that both get their share
                float to = doze ? at : Mathf.Clamp(side * Any(1.2f, Wide), -Wide, Wide);
                if (!doze && dice.Next(4) > 0) side = -side;
                float from = t + Mathf.Abs(to - at) / Rules.GazeSpeed, until = from + (doze ? Any(Rules.DozeLeast, Rules.DozeMost) : Any(Rules.RestLeast, Rules.RestMost));
                looks.Add(new Look { From = from, Until = until, At = to, Doze = doze });
                at = to; t = until;
            }
        }

        int Now(float time)
        {
            int low = 0, high = looks.Count - 1;
            while (low < high) { int mid = low + high >> 1; if (looks[mid].Until > time) high = mid; else low = mid + 1; }
            return low;
        }

        /// <summary>Which stretch of the water it looks at.</summary>
        public float At(float time)
        {
            int n = Now(time);
            var l = looks[n];
            return time >= l.From || n == 0 ? l.At : Mathf.MoveTowards(looks[n - 1].At, l.At, (time - looks[n - 1].Until) * Rules.GazeSpeed);
        }
        public bool Dozes(float time) { var l = looks[Now(time)]; return l.Doze && time >= l.From; }
        /// <summary>Whether it would see that spot, if nobody wakes it.</summary>
        public bool Sees(float time, Vector2 spot) => !Dozes(time) && Mathf.Abs(spot.x - At(time)) < Rules.GazeHalf && Shore.Wet(spot);
    }
}
