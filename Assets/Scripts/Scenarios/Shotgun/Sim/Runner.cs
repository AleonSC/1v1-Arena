using Foresight;
using UnityEngine;

namespace Dibs.Sim
{
    /// <summary>What somebody is up to. Slip: on spilt milk. In: they sit in the car.</summary>
    public enum Act { Free, Shove, Trip, Down, Slip, In }

    /// <summary>What two hands ask for in one step.</summary>
    public struct Stick
    {
        /// <summary>To the right and up the lot. Length ≤ 1.</summary>
        public Vector2 Move;
        /// <summary>Held. Do: takes something, in the shop, and jumps outside. One to Four: uses what is in there, or puts it back in the shop.</summary>
        public bool Do, Shove, One, Two, Three, Four;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 63;

        void Through(ref Press p) { p.Do(ref Do); p.Do(ref Shove); p.Do(ref One); p.Do(ref Two); p.Do(ref Three); p.Do(ref Four); p.Do(ref Move, 8); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public bool Slot(int k) => k == 0 ? One : k == 1 ? Two : k == 2 ? Three : Four;
        public void Push(int k) { if (k == 0) One = true; else if (k == 1) Two = true; else if (k == 2) Three = true; else Four = true; }

        public void Sync(Tape t)
        {
            t.Open();
            t.Rare(ref Move); t.Rare(ref Do); t.Rare(ref Shove); t.Rare(ref One); t.Rare(ref Two); t.Rare(ref Three); t.Rare(ref Four);
            t.Close();
        }
    }

    /// <summary>One of the two.</summary>
    public sealed class Runner
    {
        public readonly int Who;
        public Vector2 Pos, Vel;
        /// <summary>Which way they look: 0 is to the right, 90 up the lot.</summary>
        public float Yaw = 90f;
        /// <summary>How high up they are, and how fast that changes.</summary>
        public float High, Up;
        public Act Act;
        /// <summary>How long they have been at it.</summary>
        public float T;
        /// <summary>Until something can happen to them again, and until they can shove again.</summary>
        public float Safe, Rest;
        /// <summary>What is in the bag: a Good, or -1.</summary>
        public readonly int[] Bag = { -1, -1, -1, -1 };
        /// <summary>How much longer: the drink, the umbrella, the balloons, the geese, the car locked, the aerial on their back.</summary>
        public float Fast, Shield, Float, Geese, Locked, Aerial;
        /// <summary>How far they are into the seat, 0 to 1.</summary>
        public float Seat;
        public Stick Held;
        /// <summary>Pressed, but it couldn't be done yet: for how much longer each still counts (Rules.Early), and which slot it was.</summary>
        public float DoIn, ShoveIn, UseIn;
        public int UseWhat;

        public Runner(int who) { Who = who; Pos = Place.Starts[who]; }

        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));
        public bool Lying => Act == Act.Down || Act == Act.Slip;
        /// <summary>Geese are at them, not just on their way.</summary>
        public bool Pecked => Geese > 0f && Geese <= Rules.GeeseFor;
        public int Free { get { for (int i = 0; i < Rules.Slots; i++) if (Bag[i] < 0) return i; return -1; } }

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw);
            int all = (int)Act;
            for (int i = 0; i < Rules.Slots; i++) all |= Bag[i] + 1 << 3 + i * 4;
            all |= UseWhat << 19;
            t.Do(ref all);
            Act = (Act)Mathf.Min(all & 7, (int)Act.In);
            for (int i = 0; i < Rules.Slots; i++) Bag[i] = Mathf.Min(all >> 3 + i * 4 & 15, Goods.Kinds) - 1;
            UseWhat = all >> 19 & 3;
            t.Open();
            t.Rare(ref Vel); t.Rare(ref T); t.Rare(ref Safe); t.Rare(ref Rest);
            t.Close();
            t.Open();
            t.Rare(ref High); t.Rare(ref Up); t.Rare(ref Fast); t.Rare(ref Shield); t.Rare(ref Float); t.Rare(ref Geese); t.Rare(ref Locked); t.Rare(ref Aerial); t.Rare(ref Seat);
            t.Close();
            t.Open();
            t.Rare(ref DoIn); t.Rare(ref ShoveIn); t.Rare(ref UseIn);
            t.Close();
            Held.Sync(t);
        }
    }
}
