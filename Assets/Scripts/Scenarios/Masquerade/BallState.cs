using Masked.Sim;
using UnityEngine;

namespace Masked
{
    /// <summary>
    /// One moment of the ball, from the simulation or the network: all that the picture and the HUD are made from. Who the
    /// players are is left out until it's over, so not even the joiner's machine knows.
    /// </summary>
    public sealed class BallState
    {
        public struct Figure
        {
            public Vector2 At;
            public float Yaw, Act, Gun;
            public int Mark;
            public bool Down, Gone;
        }

        public readonly Figure[] Guests = new Figure[Rules.Guests];
        public readonly int[] List = new int[Rules.Errands];
        /// <summary>A bit for every errand done, and seconds until the next one counts. Per player.</summary>
        public readonly int[] Done = new int[2];
        public readonly float[] LieLow = new float[2];
        /// <summary>Which guests the players were, once it's over. -1 until then.</summary>
        public readonly int[] Who = { -1, -1 };
        public float Clock, Fear;
        public int Chimes, LastChime = -1, Shots, Winner = -1;
        public Vector2 ShotFrom, ShotTo;
        public Ending End;

        const int Head = 20, Each = 7;

        public void Take(BallSim sim)
        {
            for (int i = 0; i < Guests.Length; i++)
            {
                var g = sim.Guests[i];
                Guests[i] = new Figure { At = g.At, Yaw = g.Yaw, Act = g.Act, Gun = g.Gun, Mark = g.Mark, Down = g.Down, Gone = g.Gone };
            }
            for (int i = 0; i < List.Length; i++) List[i] = sim.List[i];
            for (int p = 0; p < 2; p++)
            {
                Done[p] = 0;
                for (int i = 0; i < List.Length; i++) if (sim.Seats[p].Done[i]) Done[p] |= 1 << i;
                LieLow[p] = sim.Seats[p].LieLow;
                Who[p] = sim.End == Ending.None ? -1 : sim.Seats[p].Guest;
            }
            Clock = sim.Clock; Fear = sim.Fear;
            Chimes = sim.Chimes; LastChime = sim.LastChime;
            Shots = sim.Shots; ShotFrom = sim.ShotFrom; ShotTo = sim.ShotTo;
            End = sim.End; Winner = sim.Winner;
        }

        public float[] Write(float[] d)
        {
            if (d == null || d.Length != Head + Each * Guests.Length) d = new float[Head + Each * Guests.Length];
            int n = 0;
            d[n++] = Clock; d[n++] = Fear;
            foreach (int i in List) d[n++] = i;
            for (int p = 0; p < 2; p++) { d[n++] = Done[p]; d[n++] = LieLow[p]; d[n++] = Who[p]; }
            d[n++] = Chimes; d[n++] = LastChime; d[n++] = Shots;
            d[n++] = ShotFrom.x; d[n++] = ShotFrom.y; d[n++] = ShotTo.x; d[n++] = ShotTo.y;
            d[n++] = (int)End; d[n++] = Winner;
            foreach (var g in Guests)
            {
                d[n++] = g.At.x; d[n++] = g.At.y; d[n++] = g.Yaw; d[n++] = g.Act; d[n++] = g.Gun; d[n++] = g.Mark;
                d[n++] = (g.Down ? 1 : 0) + (g.Gone ? 2 : 0);
            }
            return d;
        }

        public bool Read(float[] d)
        {
            if (d == null || d.Length != Head + Each * Guests.Length) return false;
            int n = 0;
            Clock = d[n++]; Fear = d[n++];
            for (int i = 0; i < List.Length; i++) List[i] = (int)d[n++];
            for (int p = 0; p < 2; p++) { Done[p] = (int)d[n++]; LieLow[p] = d[n++]; Who[p] = (int)d[n++]; }
            Chimes = (int)d[n++]; LastChime = (int)d[n++]; Shots = (int)d[n++];
            ShotFrom = new Vector2(d[n], d[n + 1]); ShotTo = new Vector2(d[n + 2], d[n + 3]); n += 4;
            End = (Ending)(int)d[n++]; Winner = (int)d[n++];
            for (int i = 0; i < Guests.Length; i++)
            {
                int flags = (int)d[n + 6];
                Guests[i] = new Figure
                {
                    At = new Vector2(d[n], d[n + 1]), Yaw = d[n + 2], Act = d[n + 3], Gun = d[n + 4], Mark = (int)d[n + 5],
                    Down = (flags & 1) != 0, Gone = (flags & 2) != 0,
                };
                n += Each;
            }
            return true;
        }
    }
}
