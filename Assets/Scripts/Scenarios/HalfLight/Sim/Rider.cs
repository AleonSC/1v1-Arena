using Foresight;
using UnityEngine;

namespace HalfPipe.Sim
{
    /// <summary>What somebody does with the bike in one step. It goes by itself.</summary>
    public struct Stick
    {
        /// <summary>-1 to the left, 1 to the right.</summary>
        public float Steer;
        /// <summary>0 to 1.</summary>
        public float Brake;
        /// <summary>Counts when it goes down.</summary>
        public bool Dash;

        /// <summary>What counts even if it was only touched.</summary>
        public const long Taps = 1L << 12;

        void Through(ref Press p) { p.Do(ref Steer, -1f, 1f, 8); p.Do(ref Brake, 0f, 1f, 4); p.Do(ref Dash); }
        long Raw() { var p = Press.Packing(); Through(ref p); return p.All; }
        static readonly long still = new Stick().Raw();
        /// <summary>All of it in one number, for the line: see Foresight. 0, which is what there is before anything has come, stands for hands off.</summary>
        public long Pack() => Raw() ^ still;
        public static Stick Unpack(long all) { var p = Press.Unpacking(all ^ still); var s = new Stick(); s.Through(ref p); return s; }
        public void Sync(Tape t) { t.Open(); t.Rare(ref Steer); t.Rare(ref Brake); t.Rare(ref Dash); t.Close(); }
    }

    /// <summary>One of the two, their bike, and the wall of light behind it.</summary>
    public sealed class Rider
    {
        /// <summary>The light is kept every so many units, and only in as fine steps as fit two into a number.</summary>
        public const int Every = 8, Kept = 64;
        const int Fine = 4096;

        public readonly int Who;
        /// <summary>How far along, how far round, how fast, and how fast round.</summary>
        public float S, A, V, W;
        /// <summary>Where the handlebars are.</summary>
        public float Steer;
        /// <summary>For how long nothing can hurt it, until the next arrow counts, and until a crash is over.</summary>
        public float Safe, Pad, Hurt;
        /// <summary>How long a dash still lasts (below 0: not long over), until the next one, and for how long it has been knocked off its line.</summary>
        public float Dash, Wait, Knocked;
        public bool Dashing => Dash > 0f;
        /// <summary>It is in the other one's slipstream, has broken the sound barrier, has been at the top, is over the line, is at the edge.</summary>
        public bool Draft, Boomed, Topped, Done, Lip;
        /// <summary>How far beside the other one's light it was a step ago, and if there was any.</summary>
        public float Near;
        public bool Beside;
        public Stick Held;
        readonly int[] way = new int[Kept];

        public Rider(int who) { Who = who; Put(Rules.Start, who == 0 ? -16f : 16f, 0f); }

        public void Put(float s, float a, float v)
        {
            S = s; A = Track.Wrap(a); V = v;
            W = Steer = Pad = Hurt = Near = Knocked = 0f; Wait = Rules.DashFirst; Dash = -Rules.DashThrough; Safe = Rules.StartSafe;
            Draft = Topped = Done = Lip = Beside = false; Boomed = v > Rules.Sound;
            Held = default;
            for (int i = 0; i < Kept; i++) way[i] = Whole(A);
        }

        static int Whole(float a) => Mathf.RoundToInt((a + 180f) / 360f * Fine) & Fine - 1;

        /// <summary>How fast it is going, with what a dash adds: that fades towards its end.</summary>
        public float Speed => V + Rules.DashPush * Mathf.Clamp01(Dash / Rules.DashLong * 2f);

        /// <summary>How far back its light reaches.</summary>
        public float Trail => Rules.Trail(V);

        /// <summary>The light where it went by this many times Every.</summary>
        public float Way(int k) => way[(k % Kept + Kept) % Kept] * 360f / Fine - 180f;
        /// <summary>For pictures: as if it had come from there.</summary>
        public void SetWay(int k, float a) => way[(k % Kept + Kept) % Kept] = Whole(Track.Wrap(a));

        /// <summary>It has gone from there to where it is now.</summary>
        public void Mark(float s, float a)
        {
            if (S <= s) return;
            for (int k = Mathf.FloorToInt(s / Every) + 1; k * Every <= S; k++) SetWay(k, Mathf.LerpAngle(a, A, (k * Every - s) / (S - s)));
        }

        /// <summary>Where its light stands. False: there is none, or what there is has begun to go out.</summary>
        public bool Wall(float s, out float a)
        {
            a = 0f;
            if (s > S - 3f || s < S - Trail * Rules.Solid || s < Rules.Start) return false;
            int k = (int)(s / Every);
            float next = (k + 1) * Every;
            a = next <= S ? Mathf.LerpAngle(Way(k), Way(k + 1), s / Every - k) : Mathf.LerpAngle(Way(k), A, (s - k * Every) / Mathf.Max(0.01f, S - k * Every));
            a = Track.Wrap(a);
            return true;
        }

        public void Sync(Tape t)
        {
            t.Do(ref S); t.Do(ref A); t.Do(ref V); t.Do(ref W); t.Do(ref Steer);
            t.Open();
            t.Rare(ref Safe); t.Rare(ref Pad); t.Rare(ref Hurt); t.Rare(ref Near);
            t.Rare(ref Dash); t.Rare(ref Wait); t.Rare(ref Knocked);
            t.Rare(ref Draft); t.Rare(ref Boomed); t.Rare(ref Topped); t.Rare(ref Done); t.Rare(ref Lip); t.Rare(ref Beside);
            t.Close();
            Held.Sync(t);
            for (int i = 0; i < Kept; i += 2)
            {
                int two = way[i] | way[i + 1] << 12;
                t.Do(ref two);
                way[i] = two & Fine - 1; way[i + 1] = two >> 12 & Fine - 1;
            }
        }
    }
}
