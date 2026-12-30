using Foresight;
using UnityEngine;

namespace Giants.Sim
{
    /// <summary>What one of the men does. Wind: his leg goes back. Kick: it comes. Down: he missed, and lies there.</summary>
    public enum Does { Run, Wind, Kick, Down }

    /// <summary>What two hands ask for in one step.</summary>
    public struct Stick
    {
        /// <summary>Right, and up the pitch. Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Held.</summary>
        public bool Dash;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1 << 0;

        void Through(ref Press p) { p.Do(ref Dash); p.Do(ref Move, 8); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t) { t.Open(); t.Rare(ref Move); t.Rare(ref Dash); t.Close(); }
    }

    /// <summary>One of the ten.</summary>
    public sealed class Man
    {
        public readonly int Id;
        public int Team => Id / 5;
        /// <summary>Where he goes back to.</summary>
        public readonly Vector2 Home;
        public Does Does;
        /// <summary>How long he has been at it, and until he may kick again.</summary>
        public float T, Cool;
        public Vector2 Pos, Vel;
        /// <summary>Which way he looks, and which way he kicks: 0 is to the right, 90 up the pitch.</summary>
        public float Face, Aim;
        /// <summary>How long he swings back this time.</summary>
        public float Wind;

        static readonly Vector2[] spots = { new Vector2(-31f, 0f), new Vector2(-19f, 13f), new Vector2(-19f, -13f), new Vector2(-9f, 5f), new Vector2(-11f, -17f) };

        public Man(int id) { Id = id; Home = spots[id % 5] * (Team == 0 ? 1f : -1f); }

        public void Start(Dice dice)
        {
            Does = Does.Run; T = 0f; Cool = 0.8f + 1.6f * (float)dice.NextDouble(); Pos = Home; Vel = Vector2.zero; Face = Aim = Team == 0 ? 0f : 180f; Wind = Rules.Wind;
        }

        /// <summary>He is after somebody, right now.</summary>
        public bool Busy => Does == Does.Wind || Does == Does.Kick;
        /// <summary>He has made up his mind: whoever gets off his line now is safe.</summary>
        public bool Sure => Does == Does.Kick || Does == Does.Wind && T >= Wind * Rules.Locked;
        public Vector2 Way => new Vector2(Mathf.Cos(Aim * Mathf.Deg2Rad), Mathf.Sin(Aim * Mathf.Deg2Rad));

        public void Sync(Tape t)
        {
            int all = (int)Does;
            t.Do(ref all);
            Does = (Does)Mathf.Clamp(all, 0, 3);
            t.Do(ref T); t.Do(ref Cool); t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Face); t.Do(ref Aim); t.Do(ref Wind);
        }
    }
}
