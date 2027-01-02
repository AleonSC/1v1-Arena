using Foresight;
using UnityEngine;

namespace Beach.Sim
{
    /// <summary>What somebody is up to. Told: the pelican has seen them, and says so. Poke: they jab at something, or at the pelican.</summary>
    public enum Act { Free, Swing, Stumble, Told, Poke }

    /// <summary>What two hands ask for in one step.</summary>
    public struct Stick
    {
        /// <summary>East and out to sea. Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Held. Use does whatever there is to do here: pick up, fill, pour, put down, wake the pelican. Poke makes a hole in something.</summary>
        public bool Run, Use, Hit, Poke;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1 << 1 | 1 << 2 | 1 << 3;

        void Through(ref Press p) { p.Do(ref Run); p.Do(ref Use); p.Do(ref Hit); p.Do(ref Poke); p.Do(ref Move, 8); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t) { t.Open(); t.Rare(ref Move); t.Rare(ref Run); t.Rare(ref Use); t.Rare(ref Hit); t.Rare(ref Poke); t.Close(); }
    }

    /// <summary>One of the two.</summary>
    public sealed class Swimmer
    {
        public const int Nothing = -1;

        public readonly int Who;
        public Vector2 Pos, Vel;
        /// <summary>Which way they look: 0 is east, 90 out to sea.</summary>
        public float Yaw;
        public Act Act;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Which way they were hit.</summary>
        public Vector2 Way;
        /// <summary>Until they can be hit again, and until they can hit again.</summary>
        public float Safe, Rest;
        /// <summary>What they carry: its number (Kind), or Nothing.</summary>
        public int Holds = Nothing;
        /// <summary>They are filling it, or pouring it out into their tank. Poured: how much of it has gone in so far.</summary>
        public bool Fills, Pours;
        public float Poured;
        /// <summary>Litres in their tank.</summary>
        public float Tank;
        /// <summary>How many things they can still puncture.</summary>
        public int Pokes = Rules.Pokes;
        /// <summary>How sure the pelican is, 0 to 1.</summary>
        public float Seen;
        public Stick Held;

        public Swimmer(int who) { Who = who; Pos = Shore.Starts[who]; Yaw = who == 0 ? 45f : 135f; }

        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw); t.Do(ref Tank);
            int all = (int)Act | (Fills ? 8 : 0) | (Pours ? 16 : 0) | Holds + 1 << 5 | Pokes << 9;
            t.Do(ref all);
            Act = (Act)Mathf.Min(all & 7, (int)Act.Poke); Fills = (all & 8) != 0; Pours = (all & 16) != 0; Holds = Mathf.Clamp((all >> 5 & 15) - 1, Nothing, Shore.Vessels.Length - 1); Pokes = Mathf.Clamp(all >> 9, 0, Rules.Pokes);
            t.Open();
            t.Rare(ref Vel); t.Rare(ref T); t.Rare(ref Way); t.Rare(ref Safe); t.Rare(ref Rest); t.Rare(ref Poured); t.Rare(ref Seen);
            t.Close();
            Held.Sync(t);
        }
    }
}
