using Foresight;
using UnityEngine;

namespace Rc.Sim
{
    /// <summary>What a remote asks for in one step.</summary>
    public struct Stick
    {
        /// <summary>-1 is the car's left. Pedals from 0 to 1.</summary>
        public float Steer, Gas, Brake;
        /// <summary>Held.</summary>
        public bool Drift, Boost;
        /// <summary>While a car is chosen: pressed.</summary>
        public bool Left, Right, Ok;

        /// <summary>What counts even if it was only pressed for a moment.</summary>
        public const long Taps = 1 << 2 | 1 << 3 | 1 << 4;

        void Through(ref Press p) { p.Do(ref Drift); p.Do(ref Boost); p.Do(ref Left); p.Do(ref Right); p.Do(ref Ok); p.Do(ref Steer, -1f, 1f, 8); p.Do(ref Gas, 0f, 1f, 4); p.Do(ref Brake, 0f, 1f, 4); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }

        public void Sync(Tape t) { t.Open(); t.Rare(ref Steer); t.Rare(ref Gas); t.Rare(ref Brake); t.Rare(ref Drift); t.Rare(ref Boost); t.Rare(ref Left); t.Rare(ref Right); t.Rare(ref Ok); t.Close(); }
    }

    /// <summary>What a car is up to. Dizzy: it spins after a crash. Fetched: somebody puts it back on the track.</summary>
    public enum Act { Drive, Dizzy, Fetched }

    /// <summary>One of the two, with its remote.</summary>
    public sealed class Car
    {
        public readonly int Who;
        public Model Model;
        public bool Ready;

        public Vector2 Pos, Vel;
        /// <summary>Which way it points in degrees, 0 to the right and 90 away from whoever looks, and how fast that changes.</summary>
        public float Yaw, Spin;
        /// <summary>How far above the ground it all stands on, and how fast it goes up.</summary>
        public float High, Up;
        /// <summary>Its front wheels, -1 to the right... 1 to the left.</summary>
        public float Wheel;
        public float Boost;
        /// <summary>It boosts, slides, or flies.</summary>
        public bool Fast, Slides, Flies;
        public Act Act;
        public float T, Safe;
        /// <summary>The point of the track it is at, and how far it has come from the starting line, all laps together.</summary>
        public int At;
        public float Far;
        /// <summary>How many times it has been over the line.</summary>
        public int Laps;
        public Stick Held;

        public Car(int who) { Who = who; }

        public Kit Kit => Rules.Kits[(int)Model];
        public Vector2 Ahead => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), Mathf.Sin(Yaw * Mathf.Deg2Rad));
        /// <summary>How fast it goes the way it points.</summary>
        public float Pace => Vector2.Dot(Vel, Ahead);

        public void Sync(Tape t)
        {
            t.Do(ref Pos); t.Do(ref Yaw); t.Do(ref Far); t.Do(ref Boost);
            int all = (int)Model | (Ready ? 4 : 0) | (Fast ? 8 : 0) | (Slides ? 16 : 0) | (Flies ? 32 : 0) | (int)Act << 6 | At << 8;
            t.Do(ref all); t.Do(ref Laps);
            Model = (Model)Mathf.Min(all & 3, 2); Ready = (all & 4) != 0; Fast = (all & 8) != 0; Slides = (all & 16) != 0; Flies = (all & 32) != 0;
            Act = (Act)Mathf.Min(all >> 6 & 3, 2); At = Mathf.Clamp(all >> 8, 0, Track.Points - 1);
            t.Open();
            t.Rare(ref Vel); t.Rare(ref Spin); t.Rare(ref High); t.Rare(ref Up); t.Rare(ref Wheel); t.Rare(ref T); t.Rare(ref Safe);
            t.Close();
            Held.Sync(t);
        }
    }

    /// <summary>
    /// The cat, which only uses the crossing. When it goes is settled before the race: the same on both machines, and nothing a car does changes that.
    /// </summary>
    public sealed class Cat
    {
        /// <summary>When it sets out, in seconds from green.</summary>
        readonly float[] leaves = new float[24];
        readonly Vector2 from, to;
        readonly float takes;

        public Cat(Dice dice, Track track)
        {
            from = track.CatFrom; to = track.CatTo;
            takes = (to - from).magnitude / Rules.CatSpeed;
            float t = Rules.CatFirst + (float)dice.NextDouble() * 4f;
            for (int i = 0; i < leaves.Length; i++) { leaves[i] = t; t += takes + Mathf.Lerp(Rules.CatLeast, Rules.CatMost, (float)dice.NextDouble()); }
        }

        /// <summary>Where it is, which way it looks, and what it does: 0 sits, up to 1 gets ready to go, above that walks (how far across it is, + 1).</summary>
        public void At(float time, out Vector2 at, out Vector2 way, out float does)
        {
            int n = 0;
            while (n < leaves.Length && time >= leaves[n] + takes) n++;
            bool back = n % 2 == 1;
            Vector2 a = back ? to : from, b = back ? from : to;
            float gone = n < leaves.Length ? time - leaves[n] : -99f;
            way = (b - a).normalized;
            at = Vector2.Lerp(a, b, gone / takes);
            does = gone >= 0f ? 1f + gone / takes : Mathf.Clamp01(1f + gone / Rules.CatWarns) * 0.999f;
        }
    }
}
