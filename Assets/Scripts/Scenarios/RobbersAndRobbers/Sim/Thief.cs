using Foresight;
using UnityEngine;

namespace Robbers.Sim
{
    /// <summary>What a thief is up to. Held, Flying and Dizzy: a guard has caught them, throws them out, and there they lie.</summary>
    public enum Act { Free, Shove, Stumble, Held, Flying, Dizzy }

    /// <summary>What two hands ask for in one step.</summary>
    public struct Stick
    {
        /// <summary>East and north. Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Held.</summary>
        public bool Run, Take, Shove, Throw;
        public bool Phone, Light, Tip;
        /// <summary>Where in the house they point, which is where a throw goes.</summary>
        public Vector2 Aim;

        /// <summary>What counts even if it was only pressed for a moment. A throw is let go of, so it isn't one of them.</summary>
        public const long Taps = 1 << 1 | 1 << 2 | 1 << 4 | 1 << 5 | 1 << 6;

        void Through(ref Press p)
        {
            p.Do(ref Run); p.Do(ref Take); p.Do(ref Shove); p.Do(ref Throw); p.Do(ref Phone); p.Do(ref Light); p.Do(ref Tip);
            p.Do(ref Move, 8);
            p.Do(ref Aim.x, House.West, House.East, 12); p.Do(ref Aim.y, House.South, House.North, 12);
        }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t)
        {
            t.Do(ref Aim);
            t.Open();
            t.Rare(ref Move); t.Rare(ref Run); t.Rare(ref Take); t.Rare(ref Shove); t.Rare(ref Throw); t.Rare(ref Phone); t.Rare(ref Light); t.Rare(ref Tip);
            t.Close();
        }
    }

    /// <summary>One of the two.</summary>
    public sealed class Thief
    {
        public const int Nothing = -1, Dial = 100, Pocket = 101;

        public readonly int Who;
        public Vector2 Pos, Vel;
        /// <summary>Which way they look: 0 is east, 90 north.</summary>
        public float Yaw;
        public Act Act;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Which way they were shoved.</summary>
        public Vector2 Way;
        /// <summary>Until they can be shoved again, and until they can shove again.</summary>
        public float Safe, Rest;
        /// <summary>A suit of armour came down on them.</summary>
        public bool Buried;

        /// <summary>What their hands are on: a piece's number, the vault's dial, the other one's sack, or Nothing. And for how long.</summary>
        public int On = Nothing;
        public float Work;
        /// <summary>They have let go of Take since the last piece.</summary>
        public bool Fresh = true;

        public int Banked;
        /// <summary>What is left of each trick.</summary>
        public int Throws = Rules.Throws, Phones = Rules.Phones, Lights = Rules.Lights, Tips = Rules.Tips;
        public float Refill;
        /// <summary>An arm is drawn back.</summary>
        public bool Aiming;
        /// <summary>What they have thrown is this long in the air. Less than nothing: there isn't anything.</summary>
        public float Toss = -1f;
        public Vector2 From, To;
        /// <summary>How long until the clock in their arms chimes.</summary>
        public float Chime;

        public Stick Held;

        public Thief(int who) { Who = who; Pos = House.Starts[who]; Yaw = who == 0 ? 60f : 120f; Held.Aim = Pos; }

        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));
        public bool Running => Act == Act.Free && Held.Run && Vel.sqrMagnitude > 9f;
        /// <summary>Guards see them and get hold of them.</summary>
        public bool Loose => Act <= Act.Stumble;
        public float TossFor => 0.32f + (To - From).magnitude * 0.055f;

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw);
            int all = (int)Act | Throws << 3 | Phones << 5 | Lights << 7 | Tips << 9 | (Aiming ? 1 << 10 : 0) | (Buried ? 1 << 11 : 0) | (Fresh ? 1 << 12 : 0) | On + 1 << 13;
            t.Do(ref all);
            Act = (Act)Mathf.Clamp(all & 7, 0, (int)Act.Dizzy); Throws = all >> 3 & 3; Phones = all >> 5 & 3; Lights = all >> 7 & 3; Tips = all >> 9 & 1; Aiming = (all >> 10 & 1) != 0; Buried = (all >> 11 & 1) != 0; Fresh = (all >> 12 & 1) != 0; On = (all >> 13) - 1;
            t.Do(ref Banked); t.Do(ref Toss);
            t.Open();
            t.Rare(ref Vel); t.Rare(ref T); t.Rare(ref Way); t.Rare(ref Safe); t.Rare(ref Rest); t.Rare(ref Work); t.Rare(ref Refill); t.Rare(ref From); t.Rare(ref To); t.Rare(ref Chime);
            t.Close();
            Held.Sync(t);
        }
    }

    public enum Mode { Sleep, Stroll, Wonder, Go, Look, Chase, Proud }

    /// <summary>Somebody with a cap and a torch.</summary>
    public sealed class Guard
    {
        public readonly int N;
        public Vector2 Pos;
        public float Yaw, Speed;
        public Mode Mode;
        /// <summary>How long they have been at it, and since they last saw whoever they are after.</summary>
        public float T, Lost;
        /// <summary>He has looked and found nobody. For so long a glimpse won't bring him back: he has to be nearly sure.</summary>
        public float Bored;
        /// <summary>Where to: what they heard, or saw.</summary>
        public Vector2 Goal;
        /// <summary>Where on their round they are.</summary>
        public int Leg;
        /// <summary>How sure they are of each of the two, 0 to 1.</summary>
        public readonly float[] Sure = new float[2];
        /// <summary>Whom they chase.</summary>
        public int After;
        /// <summary>Which way they looked when they began to look about.</summary>
        public float Base;

        public Guard(int n)
        {
            N = n;
            Mode = n == 0 ? Mode.Sleep : Mode.Stroll;
            Leg = n == 0 ? 0 : 1;
            Pos = n == 0 ? House.Bed : House.Rounds[n][0];
            var to = House.Rounds[n][Leg] - Pos;
            Yaw = n == 0 ? House.BedTurn : Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        }

        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));
        public bool Awake => Mode != Mode.Sleep;
        /// <summary>Looking for somebody, or sure of one.</summary>
        public bool Alert => Mode >= Mode.Wonder && Mode <= Mode.Look;

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw);
            int all = (int)Mode | Leg << 3 | After << 7;
            t.Do(ref all);
            Mode = (Mode)Mathf.Clamp(all & 7, 0, (int)Mode.Proud); Leg = Mathf.Clamp(all >> 3 & 15, 0, House.Rounds[N].Length - 1); After = all >> 7 & 1;
            t.Open();
            t.Rare(ref Speed); t.Rare(ref T); t.Rare(ref Lost); t.Rare(ref Goal); t.Rare(ref Base); t.Rare(ref Sure[0]); t.Rare(ref Sure[1]); t.Rare(ref Bored);
            t.Close();
        }
    }

    /// <summary>What has become of a piece.</summary>
    public struct Loot
    {
        /// <summary>Who carries it, or -1.</summary>
        public int By;
        /// <summary>It is in somebody's car.</summary>
        public bool Safe;
        /// <summary>It isn't where it belongs any more.</summary>
        public bool Moved;
        /// <summary>Where it lies, if nobody has it.</summary>
        public Vector2 Pos;

        public bool There => By < 0 && !Safe;
    }
}
