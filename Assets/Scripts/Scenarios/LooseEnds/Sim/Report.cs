using System.Collections.Generic;
using UnityEngine;

namespace Ends.Sim
{
    /// <summary>One job, as Mission Control finds it.</summary>
    public struct Finding { public int Slot, Thing, Owner; public bool Right, Strapped; }

    /// <summary>
    /// Mission Control's round through the station once time is up. All of it is settled the moment it starts: this only says when
    /// what is shown, so both machines of an online game see the same.
    /// </summary>
    public sealed class Report
    {
        /// <summary>The slots in the order of the tour: room by room, from the hatch to the far end. Cables come last.</summary>
        static readonly int[][] tour =
        {
            new[] { 20, 23, 21, 24, 22, 25 }, new[] { 0, 5, 2, 4, 1, 3 }, new[] { 6, 11, 8, 10, 7, 9 }, new[] { 15, 14, 13, 12 }, new[] { 16, 17, 18, 19 },
        };
        public const int Stops = 5;

        public readonly List<Finding> All = new List<Finding>();
        /// <summary>For each stop with something in it: which, when it's reached, and when the first job there is looked at.</summary>
        readonly List<(int stop, float from, float open)> stops = new List<(int, float, float)>();
        readonly List<float> times = new List<float>();
        public float Verdict { get; private set; }
        public float End => Verdict + Rules.After;
        public readonly int[] Rights = new int[2], Wrongs = new int[2], Straps = new int[2];
        /// <summary>0, 1, or -1 if nothing sets them apart.</summary>
        public int Winner { get; private set; }

        public Report(Cleanup c)
        {
            foreach (var room in tour)
                foreach (int s in room)
                {
                    int k = c.In[s];
                    if (k < 0 || c.T[k].Owner < 0) continue;
                    var f = new Finding { Slot = s, Thing = k, Owner = c.T[k].Owner, Right = c.Right(s), Strapped = c.T[k].Strapped };
                    All.Add(f);
                    (f.Right ? Rights : Wrongs)[f.Owner]++;
                    if (f.Strapped) Straps[f.Owner]++;
                }
            float each = Mathf.Min(Rules.Most, All.Count > 0 ? Rules.All / All.Count : 0f), t = Rules.Before;
            int at = -1;
            for (int i = 0; i < All.Count; i++)
            {
                int stop = Stop(All[i].Slot);
                if (stop != at) { stops.Add((stop, t, t + Rules.Room)); t += Rules.Room; at = stop; }
                t += i == All.Count - 1 && i > 0 ? each + Rules.Last : each;
                times.Add(t);
            }
            Verdict = t + (All.Count > 0 ? 0.9f : 0f);
            int a = Score(0), b = Score(1);
            if (a == b) { a = -Wrongs[0]; b = -Wrongs[1]; }
            if (a == b) { a = Straps[0]; b = Straps[1]; }
            Winner = a == b ? -1 : a > b ? 0 : 1;
        }

        /// <summary>At which stop a slot is looked at.</summary>
        public static int Stop(int slot) => Mathf.Max(0, System.Array.FindIndex(tour, room => System.Array.IndexOf(room, slot) >= 0));

        public int Score(int who) => Rights[who] - Wrongs[who];

        /// <summary>When job i gets its stamp, in seconds after time was up.</summary>
        public float When(int i) => times[i];

        /// <summary>How many have been stamped by then.</summary>
        public int Shown(float t)
        {
            int n = 0;
            while (n < times.Count && t >= times[n]) n++;
            return n;
        }

        /// <summary>The score as far as it's known by then.</summary>
        public int Score(int who, float t)
        {
            int n = Shown(t), sum = 0;
            for (int i = 0; i < n; i++) if (All[i].Owner == who) sum += All[i].Right ? 1 : -1;
            return sum;
        }

        /// <summary>Where the inspection is: at which stop (-1 before the first), since when, and which stop comes before it.</summary>
        public (int stop, int from, float since) Where(float t)
        {
            int now = -1, was = -1; float since = t;
            foreach (var (stop, from, _) in stops)
                if (t >= from) { was = now; now = stop; since = t - from; }
            return (now, was, since);
        }
    }
}
