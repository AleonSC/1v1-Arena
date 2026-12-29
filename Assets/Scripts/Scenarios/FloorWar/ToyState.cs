using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>A soldier, as far as the picture is concerned.</summary>
    public struct Body
    {
        public Act Act;
        public Vector2 At;
        public float Yaw, Heat, Health;
        /// <summary>Safe: right behind something. Seen: the other side knows where he is.</summary>
        public bool Moves, Safe, Seen;
        /// <summary>On the train.</summary>
        public bool Aboard;
        public bool Here => Act != Act.Gone;

        // A float holds 24 bits without loss: 12 each way are a bit more than a millimetre.
        const float FromX = -2.6f, FromY = -2.4f, Wide = 5f;
        static int Bits(float v, float from, float wide, int most) => Mathf.RoundToInt(Mathf.Clamp01((v - from) / wide) * most);
        public static float Spot(Vector2 p) => Bits(p.x, FromX, Wide, 4095) | Bits(p.y, FromY, Wide, 4095) << 12;
        public static Vector2 Spot(float f) { int v = (int)f; return new Vector2(FromX + Wide * (v & 4095) / 4095f, FromY + Wide * (v >> 12 & 4095) / 4095f); }

        public void Pack(float[] into, int at)
        {
            into[at] = Spot(At);
            into[at + 1] = (int)Act | (Mathf.RoundToInt(Mathf.Repeat(Yaw, 360f) / 360f * 256f) & 255) << 3 | Bits(Heat, 0f, 1f, 31) << 11 | Bits(Health, 0f, 100f, 15) << 16 | (Moves ? 1 << 20 : 0) | (Safe ? 1 << 21 : 0) | (Seen ? 1 << 22 : 0) | (Aboard ? 1 << 23 : 0);
        }

        public void Unpack(float[] from, int at)
        {
            At = Spot(from[at]);
            int v = (int)from[at + 1];
            Act = (Act)(v & 7); Yaw = (v >> 3 & 255) * 360f / 256f; Heat = (v >> 11 & 31) / 31f; Health = (v >> 16 & 15) * 100f / 15f;
            Moves = (v >> 20 & 1) != 0; Safe = (v >> 21 & 1) != 0; Seen = (v >> 22 & 1) != 0; Aboard = (v >> 23 & 1) != 0;
        }

        public static Body Mix(in Body a, in Body b, float t)
        {
            var m = b;
            if (a.Here != b.Here || (a.At - b.At).sqrMagnitude > 0.09f) return m;
            m.At = Vector2.Lerp(a.At, b.At, t); m.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t); m.Heat = Mathf.Lerp(a.Heat, b.Heat, t);
            return m;
        }
    }

    /// <summary>One squad: where it was sent, how long until its special is ready and until it's back, and since when Mom has it (below 0 if she hasn't).</summary>
    public struct Unit
    {
        public Vector2 Goal;
        public float Wait, Away, Hand;
        public bool Tidied;
    }

    /// <summary>Everything it takes to draw and hear one moment. The host copies it out of War; online it is also what is sent.</summary>
    public sealed class ToyState
    {
        /// <summary>Counts from before the start. Pace: how fast it goes by.</summary>
        public float Time, Pace, Clock = Rules.Seconds;
        public int Seed, Winner = -1, Broken;
        /// <summary>Where it is: a number for Map.Of.</summary>
        public int Place;
        public Map Map => Map.Of(Place);
        public bool WipedOut;
        public readonly Body[] Men = new Body[Rules.All];
        public readonly Unit[] Units = new Unit[Rules.Squads * 2];
        public readonly float[] Points = new float[2], Hold = new float[3];
        public readonly int[] Reserve = new int[2], Owner = { -1, -1, -1 };
        public readonly bool[] Frozen = new bool[2];
        public readonly Mine[] Laid = new Mine[War.Mines];

        public Mom Mom;
        public Dog Dog;
        public float MomT, DogT, DogYaw, Vacuum = -1f, VacuumWakes;
        public Vector2 Beam, DogAt;
        public bool RightFirst;
        /// <summary>The train: how far round it is, and how long it still waits (see War.Yard). The sprinkler: how long it's been on, or below 0, and until it is.</summary>
        public float TrainAt, TrainWait, Water = -1f, WaterWakes;

        /// <summary>The latest things that happened: number n is at [n % War.Kept].</summary>
        public readonly Moment[] Moments = new Moment[War.Kept];
        public int MomentCount;

        /// <summary>Since the start.</summary>
        public float Played => Rules.Seconds - Clock;
        public Unit Of(int side, int squad) => Units[side * Rules.Squads + squad];
        public Body Man(int side, int squad, int n) => Men[War.Index(side, squad, n)];

        public int Alive(int side, int squad)
        {
            int k = 0;
            for (int n = 0; n < Rules.Men; n++) if (Men[War.Index(side, squad, n)].Here) k++;
            return k;
        }

        /// <summary>The middle of a squad. False if nobody's there.</summary>
        public bool Middle(int side, int squad, out Vector2 at)
        {
            int k = 0;
            at = Vector2.zero;
            for (int n = 0; n < Rules.Men; n++) { var m = Men[War.Index(side, squad, n)]; if (m.Here) { at += m.At; k++; } }
            if (k == 0) return false;
            at /= k;
            return true;
        }

        public void Take(War w, float pace)
        {
            Time = w.Time; Place = w.Map.Index; Pace = pace; Clock = w.Clock; Seed = w.Seed; Winner = w.Winner; WipedOut = w.WipedOut; Broken = w.Broken;
            for (int i = 0; i < Men.Length; i++)
            {
                var m = w.Men[i];
                Men[i] = new Body { Act = m.Act, At = m.At, Yaw = m.Yaw, Heat = m.Heat, Health = Mathf.Max(0f, m.Health), Moves = m.Moves, Seen = m.Seen, Aboard = m.Aboard, Safe = m.Here && !m.Moves && w.Covered(m.At, m.At + Field.Way(m.Yaw) * 0.25f) >= 0 };
            }
            for (int side = 0; side < 2; side++)
            {
                Points[side] = w.Sides[side].Points; Reserve[side] = w.Sides[side].Reserve; Frozen[side] = w.Sides[side].Frozen;
                for (int s = 0; s < Rules.Squads; s++)
                {
                    var q = w.Sides[side].Squads[s];
                    Units[side * Rules.Squads + s] = new Unit { Goal = q.Goal, Wait = q.Wait, Away = q.Away, Hand = q.Hand, Tidied = q.Tidied };
                }
            }
            w.Hold.CopyTo(Hold, 0); w.Owner.CopyTo(Owner, 0); w.Laid.CopyTo(Laid, 0); w.Moments.CopyTo(Moments, 0);
            MomentCount = w.MomentCount;
            Mom = w.Mom; MomT = w.MomT; Beam = w.Beam; Dog = w.Dog; DogT = w.DogT; DogAt = w.DogAt; DogYaw = w.DogYaw; Vacuum = w.Vacuum; VacuumWakes = w.VacuumWakes; RightFirst = w.RightFirst;
            TrainAt = w.TrainAt; TrainWait = w.TrainWait; Water = w.Water; WaterWakes = w.WaterWakes;
        }

        /// <summary>The moment `t` of the way from a to b.</summary>
        public void Blend(ToyState a, ToyState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            b.Men.CopyTo(Men, 0);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            for (int i = 0; i < Men.Length; i++) Men[i] = Body.Mix(a.Men[i], b.Men[i], t);
            for (int i = 0; i < 2; i++) Points[i] = Mathf.Lerp(a.Points[i], b.Points[i], t);
            for (int i = 0; i < 3; i++) Hold[i] = Mathf.Lerp(a.Hold[i], b.Hold[i], t);
            for (int i = 0; i < Units.Length; i++) if (a.Units[i].Hand >= 0f && b.Units[i].Hand >= a.Units[i].Hand) Units[i].Hand = Mathf.Lerp(a.Units[i].Hand, b.Units[i].Hand, t);
            if (a.Mom == b.Mom) { MomT = Mathf.Lerp(a.MomT, b.MomT, t); Beam = Vector2.Lerp(a.Beam, b.Beam, t); }
            if (a.Dog == b.Dog) DogT = Mathf.Lerp(a.DogT, b.DogT, t);
            DogAt = Vector2.Lerp(a.DogAt, b.DogAt, t); DogYaw = Mathf.LerpAngle(a.DogYaw, b.DogYaw, t);
            if (a.Vacuum >= 0f && b.Vacuum >= 0f) Vacuum = Mathf.Lerp(a.Vacuum, b.Vacuum, t);
            if (a.Water >= 0f && b.Water >= 0f) Water = Mathf.Lerp(a.Water, b.Water, t);
            // It only ever goes on, past the start of the loop too.
            TrainAt = Mathf.Repeat(a.TrainAt + Mathf.Repeat(b.TrainAt - a.TrainAt + 0.5f, Rails.Length) * t - 0.5f * t, Rails.Length);
        }
        float[] scratch;

        // ---------------------------------------------------------------- on the line

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;
        static int Size
        {
            get
            {
                if (size == 0) { var s = new ToyState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
                return size;
            }
        }

        public float[] Write(float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            data = into; at = 0; writing = true;
            Walk();
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < Size) return false;
            data = from; at = 0; writing = false;
            Walk();
            return true;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Seed); Pass(ref Broken);
            int all = Winner + 1 | (WipedOut ? 1 << 2 : 0) | (Frozen[0] ? 1 << 3 : 0) | (Frozen[1] ? 1 << 4 : 0) | (int)Mom << 5 | (int)Dog << 7 | (RightFirst ? 1 << 10 : 0) | Owner[0] + 1 << 11 | Owner[1] + 1 << 13 | Owner[2] + 1 << 15 | Place << 17;
            Pass(ref all);
            Winner = (all & 3) - 1; WipedOut = (all >> 2 & 1) != 0; Frozen[0] = (all >> 3 & 1) != 0; Frozen[1] = (all >> 4 & 1) != 0;
            Mom = (Mom)(all >> 5 & 3); Dog = (Dog)(all >> 7 & 7); RightFirst = (all >> 10 & 1) != 0; Place = all >> 17 & 3;
            for (int i = 0; i < 3; i++) { Owner[i] = (all >> 11 + 2 * i & 3) - 1; Pass(ref Hold[i]); }
            Pass(ref MomT); Pass(ref DogT); Pass(ref DogYaw); Pass(ref Vacuum); Pass(ref VacuumWakes); Pass(ref Beam); Pass(ref DogAt);
            Pass(ref TrainAt); Pass(ref TrainWait); Pass(ref Water); Pass(ref WaterWakes);
            for (int i = 0; i < Men.Length; i++) { if (writing) Men[i].Pack(data, at); else Men[i].Unpack(data, at); at += 2; }
            for (int i = 0; i < 2; i++) { Pass(ref Points[i]); Pass(ref Reserve[i]); }
            for (int i = 0; i < Units.Length; i++)
            {
                Pass(ref Units[i].Goal); Pass(ref Units[i].Wait); Pass(ref Units[i].Hand);
                // How long it's away for, and why, in one.
                float away = Units[i].Tidied ? -Units[i].Away : Units[i].Away;
                Pass(ref away);
                Units[i].Away = Mathf.Abs(away); Units[i].Tidied = away < 0f;
            }
            for (int i = 0; i < Laid.Length; i++)
            {
                int one = (Laid[i].Here ? 1 : 0) | (Laid[i].Found ? 2 : 0) | Laid[i].Side << 2;
                Pass(ref one);
                Laid[i].Here = (one & 1) != 0; Laid[i].Found = (one & 2) != 0; Laid[i].Side = one >> 2;
                Pass(ref Laid[i].At); Pass(ref Laid[i].Age);
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int one = (int)Moments[i].Kind | Moments[i].Who + 1 << 6 | Moments[i].What << 12;
                Pass(ref one);
                Moments[i].Kind = (Happening)(one & 63); Moments[i].Who = (one >> 6 & 63) - 1; Moments[i].What = one >> 12;
                Pass(ref Moments[i].At); Pass(ref Moments[i].To);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector2 v) { float f = writing ? Body.Spot(v) : 0f; Pass(ref f); if (!writing) v = Body.Spot(f); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// </summary>
    public sealed class ToyStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly ToyState[] ring = new ToyState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public ToyStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new ToyState(); }

        ToyState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && (next.Seed != Back(1).Seed || next.Time < Back(1).Time - 0.01f))
            {
                // A new round: forget the old one.
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
            }
            if (count == 1) clock = next.Time;
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(ToyState into, float dt)
        {
            if (count == 0) return false;
            var newest = Back(0);
            since += dt;
            float target = newest.Time + (since - Delay) * newest.Pace;
            clock += dt * newest.Pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Time);
            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).Time > clock) older++;
            if (most == 0) { into.Blend(newest, newest, 1f); return true; }
            ToyState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
