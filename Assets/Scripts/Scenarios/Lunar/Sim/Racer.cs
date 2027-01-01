using Foresight;
using UnityEngine;

namespace Lunar.Sim
{
    /// <summary>
    /// How far somebody is. Land: on their way down. Tape: it fell to pieces, and is taped up again. Out: climbing down the ladder. Foot:
    /// on the moon. Dig, Plant, In, Stow: busy with something there. Down: knocked over. Lift: on their way back up. Fell: that went wrong. Home.
    /// </summary>
    public enum Stage { Land, Tape, Out, Foot, Dig, Plant, In, Stow, Down, Lift, Fell, Home }

    /// <summary>What two hands ask for in one step.</summary>
    public struct Stick
    {
        /// <summary>East and north. Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Held. Burn is the engine, and a hop on foot. Use does whatever there is to do here. Drop lets go of the last sample.</summary>
        public bool Burn, Gentle, Use, Drop;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1 << 0 | 1 << 2 | 1 << 3;

        void Through(ref Press p) { p.Do(ref Burn); p.Do(ref Gentle); p.Do(ref Use); p.Do(ref Drop); p.Do(ref Move, 8); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t) { t.Open(); t.Rare(ref Move); t.Rare(ref Burn); t.Rare(ref Gentle); t.Rare(ref Use); t.Rare(ref Drop); t.Close(); }
    }

    /// <summary>One of the two, with their lander.</summary>
    public sealed class Racer
    {
        public readonly int Who;
        public Stage Stage;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Theirs, or the lander's while they sit in it: the ground under its feet.</summary>
        public Vector3 Pos, Vel;
        /// <summary>How far the lander leans, in degrees, east and north.</summary>
        public Vector2 Lean;
        /// <summary>Which way they look: 0 is east, 90 north.</summary>
        public float Yaw;
        public float Fuel = 100f;
        /// <summary>Where the lander stands once it's down.</summary>
        public Vector2 Site;
        /// <summary>What they are digging up, or -1.</summary>
        public int Digs = -1;
        /// <summary>Until they can be knocked over again.</summary>
        public float Safe;
        /// <summary>How hard the engine burns, 0 to 1. Not sent: it follows from what they press.</summary>
        public bool Burns, Gentles;

        /// <summary>What they have got so far, apart from the samples. Gas and Smooth count from the landing on.</summary>
        public int Smooth, Gas, Ring, Flag, First;
        public bool Wreck;
        /// <summary>How the landing was: how fast it fell and slid, and how far off the middle it was.</summary>
        public Vector3 Touch;
        public Stick Held;

        public Racer(int who) { Who = who; Yaw = Luna.Fronts[who]; }

        public Vector2 Flat => new Vector2(Pos.x, Pos.z);
        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));
        /// <summary>They sit in their lander, and it flies.</summary>
        public bool Flies => Stage == Stage.Land || Stage == Stage.Lift;
        /// <summary>They are out on the moon.</summary>
        public bool Walks => Stage >= Stage.Foot && Stage <= Stage.Down;
        public bool Landed => Stage != Stage.Land;
        /// <summary>The upper half isn't on the lower one any more.</summary>
        public bool Split => Stage >= Stage.Lift;
        public bool Air => Walks && Pos.y > Luna.At(Flat) + 0.02f;
        /// <summary>Which way up is for the lander.</summary>
        public static Vector3 Up(Vector2 lean) => new Vector3(Mathf.Tan(lean.x * Mathf.Deg2Rad), 1f, Mathf.Tan(lean.y * Mathf.Deg2Rad)).normalized;

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw); t.Do(ref Fuel);
            int all = (int)Stage | (Burns ? 16 : 0) | (Gentles ? 32 : 0) | (Wreck ? 64 : 0) | Digs + 1 << 7;
            t.Do(ref all);
            Stage = (Stage)Mathf.Clamp(all & 15, 0, (int)Stage.Home); Burns = (all & 16) != 0; Gentles = (all & 32) != 0; Wreck = (all & 64) != 0; Digs = Mathf.Clamp((all >> 7) - 1, -1, Luna.Samples - 1);
            int points = Smooth | Gas << 7 | Ring << 14 | (Flag > 0 ? 1 << 20 : 0) | (First > 0 ? 1 << 21 : 0);
            t.Do(ref points);
            Smooth = points & 127; Gas = points >> 7 & 127; Ring = points >> 14 & 63; Flag = (points >> 20 & 1) * Rules.Flag; First = (points >> 21 & 1) * Rules.First;
            t.Open();
            t.Rare(ref Vel); t.Rare(ref T); t.Rare(ref Lean); t.Rare(ref Site); t.Rare(ref Safe); t.Rare(ref Touch);
            t.Close();
            Held.Sync(t);
        }
    }
}
