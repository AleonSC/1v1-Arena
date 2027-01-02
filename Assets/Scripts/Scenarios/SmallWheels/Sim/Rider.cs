using Foresight;
using UnityEngine;

namespace Wheels.Sim
{
    public enum State { Ride, Air, Grind, Down, Off }

    /// <summary>What pays.</summary>
    public enum Kind { None, Half, Full, Kickflip, Heelflip, Shove, Tre, Laser, Grab, Grind, Phones, Manual, Air }

    /// <summary>One hand and its board.</summary>
    public struct Rider
    {
        /// <summary>So many different spots of one combo turn into paint.</summary>
        public const int MostMarks = 8;
        const int Nowhere = 30;

        public State State;
        public Vector3 Pos, Vel;
        public float Yaw, Speed, Steer;
        /// <summary>How far along the way they are, and the number of the top they start again on.</summary>
        public float Far;
        public int Back;
        /// <summary>Home, after so many seconds, for so many points.</summary>
        public bool Done;
        public float Took;
        public int Extra;
        public Stick Held;
        /// <summary>For the eye: 1 while they duck. And what is left of the push they're in.</summary>
        public float Crouch, Stroke;
        /// <summary>An ollie that was asked for and hasn't come yet; the same for tricks.</summary>
        public float PopLeft, PopAs, AskKick, AskShove, AskTurn;
        public int KickWay, ShoveWay, TurnWay;

        /// <summary>In the air: for how long, how long it will be, and how they stood when they left and will stand when they land.</summary>
        public float AirTime, AirLong;
        public Vector3 FromAhead, FromUp, ToAhead, ToUp, LeftAt;
        public float Drift, Pace;
        public bool Hopped;
        /// <summary>The spot they left from, or -1.</summary>
        public int From;

        /// <summary>Degrees they have turned in the air, how fast, and where to. Fakie: riding backwards.</summary>
        public float Spin, SpinSpeed;
        public int Halves;
        public bool Fakie;
        /// <summary>Seconds into a flip or a shove-it, 0 for none; how many are done, and how many of them went together.</summary>
        public float Kick, Shove;
        public int Kicks, Shoves, Mixes;
        public bool Mixing, Heel;
        /// <summary>How far they have hold of the board, 0 to 1, and for how long they had all of it.</summary>
        public float Stretch, Grabs;
        public bool Grabbing;

        public int Rail, RailWay;
        public float RailAt, RailTime, NoRail;
        /// <summary>Two wheels: for how long, and what is left.</summary>
        public float Manual, ManualLeft;
        public bool OnTwo;

        public int Score, Best, Times, Pot, Falls;
        public float LinkLeft;
        public bool Linking;
        /// <summary>The kinds in this combo, a bit each, and the last eight tricks, four bits each.</summary>
        public int Kinds;
        public uint Old;
        /// <summary>How often each spot has been jumped off, two bits each.</summary>
        public long Used;
        /// <summary>The spots in this combo and where on them: see Mark.</summary>
        public int[] Marks;
        public int Marked;

        public float DownFor, Safe;

        public int Goal => Halves * 180;
        /// <summary>What isn't theirs yet.</summary>
        public int Worth => Pot * Mathf.Max(1, Times);

        // ---------------------------------------------------------------- small print

        /// <summary>One more jump off a spot: how many that makes. It stops counting at 3.</summary>
        public int Use(int spot)
        {
            int at = (spot < 0 ? Nowhere : spot) * 2, n = Mathf.Min(3, (int)(Used >> at & 3) + 1);
            Used = Used & ~(3L << at) | (long)n << at;
            return n;
        }

        /// <summary>A spot and a place on it, a quarter of a metre exact, in one number.</summary>
        public void Mark(int spot, Vector3 at)
        {
            for (int i = 0; i < Marked; i++) if ((Marks[i] & 31) == spot) { Marks[i] = Packed(spot, at); return; }
            if (Marked < MostMarks) Marks[Marked++] = Packed(spot, at);
        }
        static int Packed(int spot, Vector3 at) => spot | Mathf.Clamp(Mathf.RoundToInt((at.x + 60f) * 4f), 0, 511) << 5 | Mathf.Clamp(Mathf.RoundToInt((at.z + 60f) * 4f), 0, 511) << 14;
        public static Vector3 Place(int mark) => new Vector3((mark >> 5 & 511) / 4f - 60f, 0f, (mark >> 14 & 511) / 4f - 60f);

        /// <summary>What a trick still pays, after the same one among the last eight.</summary>
        public float Fresh(Kind kind)
        {
            int n = 0;
            for (int i = 0; i < 8; i++) if ((int)(Old >> i * 4 & 15) == (int)kind) n++;
            return Mathf.Max(Rules.Stalest, 1f / (1f + Rules.Stale * n));
        }

        public void Sync(Tape t)
        {
            int a = (int)State | Back << 3 | Rail << 8 | (Done ? 1 << 10 : 0) | (Hopped ? 1 << 11 : 0) | (Fakie ? 1 << 12 : 0) | (Mixing ? 1 << 13 : 0) | (Heel ? 1 << 14 : 0) | (Grabbing ? 1 << 15 : 0) | (OnTwo ? 1 << 16 : 0) | (Linking ? 1 << 17 : 0)
                | (KickWay < 0 ? 1 << 18 : 0) | (ShoveWay < 0 ? 1 << 19 : 0) | (TurnWay < 0 ? 1 << 20 : 0) | (RailWay < 0 ? 1 << 21 : 0);
            t.Do(ref a);
            State = (State)Mathf.Min(a & 7, (int)State.Off); Back = Mathf.Min(a >> 3 & 31, Park.Tops.Length - 1); Rail = Mathf.Min(a >> 8 & 3, Park.Rails.Length - 1);
            bool Bit(int n) => (a >> n & 1) != 0;
            Done = Bit(10); Hopped = Bit(11); Fakie = Bit(12); Mixing = Bit(13); Heel = Bit(14); Grabbing = Bit(15); OnTwo = Bit(16); Linking = Bit(17);
            KickWay = Bit(18) ? -1 : 1; ShoveWay = Bit(19) ? -1 : 1; TurnWay = Bit(20) ? -1 : 1; RailWay = Bit(21) ? -1 : 1;

            int b = From + 1 | Halves + 2 << 5 | Kicks << 8 | Shoves << 11 | Mixes << 14 | Times << 17;
            t.Do(ref b);
            From = Mathf.Min((b & 31) - 1, Park.Spots.Length - 1); Halves = (b >> 5 & 7) - 2; Kicks = b >> 8 & 7; Shoves = b >> 11 & 7; Mixes = b >> 14 & 7; Times = b >> 17 & 15;
            int held = (int)Held.Pack();
            t.Do(ref held);
            Held = Stick.Unpack(held);

            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Yaw); t.Do(ref Speed); t.Do(ref Far); t.Do(ref PopAs); t.Do(ref ManualLeft);
            t.Open();
            t.Rare(ref Steer); t.Rare(ref Took); t.Rare(ref Crouch); t.Rare(ref Stroke); t.Rare(ref PopLeft); t.Rare(ref AskKick); t.Rare(ref AskShove); t.Rare(ref AskTurn);
            t.Rare(ref RailAt); t.Rare(ref RailTime); t.Rare(ref NoRail); t.Rare(ref Manual); t.Rare(ref LinkLeft); t.Rare(ref DownFor); t.Rare(ref Safe);
            t.Rare(ref Kick); t.Rare(ref Shove); t.Rare(ref Stretch); t.Rare(ref Grabs);
            t.Close();
            t.Open();
            t.Rare(ref AirTime); t.Rare(ref AirLong); t.Rare(ref FromAhead); t.Rare(ref FromUp); t.Rare(ref ToAhead); t.Rare(ref ToUp); t.Rare(ref Drift); t.Rare(ref Pace); t.Rare(ref Spin); t.Rare(ref SpinSpeed); t.Rare(ref LeftAt);
            t.Close();

            t.Do(ref Score); t.Do(ref Best); t.Do(ref Pot);
            int more = Falls | Marked << 8;
            t.Do(ref more);
            Falls = more & 255; Marked = Mathf.Min(more >> 8 & 15, MostMarks);
            t.Do(ref Extra); t.Do(ref Kinds);
            int low = (int)(Old & 0xFFFF), high = (int)(Old >> 16);
            t.Do(ref low); t.Do(ref high);
            Old = (uint)high << 16 | (uint)low;
            Bits(t, ref Used);
            for (int i = 0; i < Marked; i++) t.Do(ref Marks[i]);
            for (int i = Marked; i < MostMarks; i++) Marks[i] = 0;
        }

        /// <summary>Up to 63 bits.</summary>
        public static void Bits(Tape t, ref long all)
        {
            int a = (int)(all & 0x1FFFFF), b = (int)(all >> 21 & 0x1FFFFF), c = (int)(all >> 42 & 0x1FFFFF);
            t.Do(ref a); t.Do(ref b); t.Do(ref c);
            all = (long)c << 42 | (long)b << 21 | (uint)a;
        }
    }
}
