using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>
    /// Everything it takes to draw and hear the game at one moment. The host copies it out of GiftSim; online, the same
    /// numbers go to the joiner, who draws from them too.
    /// </summary>
    public sealed class CatsState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace, Clock = Rules.Seconds;
        public bool Rush, Overtime, Over;
        public int Winner = -1;

        // The same boxes the simulation keeps its numbers in; only what is seen is filled in.
        public readonly Cat[] Cats = { new Cat(), new Cat() };
        public readonly Prey[] Prey = new Prey[Count];
        public readonly Owner Owner = new Owner();
        /// <summary>The latest gifts: number n is at [n % GiftSim.GiftsKept].</summary>
        public readonly Gift[] Gifts = new Gift[GiftSim.GiftsKept];
        public int GiftCount;

        /// <summary>The latest things that happened: number n is at [n % GiftSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[GiftSim.Kept];
        public int MomentCount;

        /// <summary>How many of all kinds together there can be at once.</summary>
        public static readonly int Count = new GiftSim(1).Prey.Length;

        public CatsState() { for (int i = 0; i < Prey.Length; i++) Prey[i] = new Prey { State = Life.Gone }; }

        /// <summary>How far the evening has got: 0 to 1.</summary>
        public float Late => Overtime ? 1f : 1f - Mathf.Clamp01(Clock / Rules.Seconds);

        public void Take(GiftSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Rush = s.Rush; Overtime = s.Overtime; Over = s.Over; Winner = s.Winner;
            for (int i = 0; i < 2; i++)
            {
                Cat a = Cats[i], b = s.Cats[i];
                a.At = b.At; a.Going = b.Going; a.High = b.High; a.Rise = b.Rise; a.Yaw = b.Yaw; a.View = b.View; a.Pitch = b.Pitch; a.Grounded = b.Grounded; a.Sneaking = b.Sneaking;
                a.Doing = b.Doing; a.Since = b.Since; a.Wind = b.Wind; a.Swat = b.Swat; a.SwatWait = b.SwatWait; a.MeowWait = b.MeowWait; a.Safe = b.Safe; a.Wet = b.Wet; a.Zoom = b.Zoom;
                a.Carry = b.Carry; a.Aim = b.Aim; a.LandAt = b.LandAt; a.Gifts = b.Gifts; a.Loud = b.Loud;
                b.Given.CopyTo(a.Given, 0);
            }
            for (int i = 0; i < Prey.Length; i++)
            {
                Prey a = Prey[i], b = s.Prey[i];
                a.Kind = b.Kind; a.State = b.State; a.At = b.At; a.Going = b.Going; a.High = b.High; a.Yaw = b.Yaw; a.Alarm = b.Alarm; a.By = b.By;
            }
            Owner o = Owner, q = s.Owner;
            o.At = q.At; o.Going = q.Going; o.High = q.High; o.Yaw = q.Yaw; o.Since = q.Since; o.Mood = q.Mood; o.Chore = q.Chore; o.Cat = q.Cat; o.Thanked = q.Thanked; o.Last = q.Last;
            s.Gifts.CopyTo(Gifts, 0); GiftCount = s.GiftCount;
            s.Moments.CopyTo(Moments, 0); MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(CatsState a, CatsState b, float t)
        {
            Copy(b);
            b.Gifts.CopyTo(Gifts, 0); // to the millimetre, if b has them like that
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = b.Clock > a.Clock ? b.Clock : Mathf.Lerp(a.Clock, b.Clock, t);
            for (int i = 0; i < 2; i++)
            {
                Cat c = Cats[i], p = a.Cats[i], q = b.Cats[i];
                c.At = Near(p.At, q.At, t); c.High = Mathf.Lerp(p.High, q.High, t); c.Going = Vector2.Lerp(p.Going, q.Going, t); c.Rise = Mathf.Lerp(p.Rise, q.Rise, t);
                c.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t); c.View = Mathf.LerpAngle(p.View, q.View, t); c.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t); c.LandAt = Near(p.LandAt, q.LandAt, t);
                if (p.Doing == q.Doing && q.Since > p.Since) c.Since = Mathf.Lerp(p.Since, q.Since, t);
                if (p.Swat >= 0f && q.Swat > p.Swat) c.Swat = Mathf.Lerp(p.Swat, q.Swat, t);
                if (q.Doing == Doing.Wind) c.Wind = Mathf.Lerp(p.Wind, q.Wind, t);
            }
            for (int i = 0; i < Prey.Length; i++)
            {
                Prey c = Prey[i], p = a.Prey[i], q = b.Prey[i];
                if (p.State == Life.Gone || q.State == Life.Gone) continue;
                c.At = Near(p.At, q.At, t); c.High = Mathf.Lerp(p.High, q.High, t); c.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t); c.Alarm = Mathf.Lerp(p.Alarm, q.Alarm, t);
            }
            Owner.At = Near(a.Owner.At, b.Owner.At, t); Owner.High = Mathf.Lerp(a.Owner.High, b.Owner.High, t); Owner.Yaw = Mathf.LerpAngle(a.Owner.Yaw, b.Owner.Yaw, t);
            if (b.Owner.Since > a.Owner.Since) Owner.Since = Mathf.Lerp(a.Owner.Since, b.Owner.Since, t);
        }

        static Vector2 Near(Vector2 a, Vector2 b, float t) => (b - a).sqrMagnitude > 4f ? b : Vector2.Lerp(a, b, t);

        float[] scratch;
        void Copy(CatsState from) { scratch = from.Write(scratch); Read(scratch); }

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new CatsState { data = new float[2048], writing = true }; s.Walk(); size = s.at; }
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
            if (from == null || from.Length != Size) return false;
            data = from; at = 0; writing = false;
            Walk();
            return true;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Rush); Pass(ref Overtime); Pass(ref Over); Pass(ref Winner);
            foreach (var c in Cats)
            {
                int doing = (int)c.Doing;
                Pass(ref c.At); Pass(ref c.Going); Pass(ref c.High); Pass(ref c.Rise); Pass(ref c.Yaw); Pass(ref c.View); Pass(ref c.Pitch); Pass(ref c.Grounded); Pass(ref c.Sneaking);
                Pass(ref doing); c.Doing = (Doing)doing;
                Pass(ref c.Since); Pass(ref c.Wind); Pass(ref c.Swat); Pass(ref c.SwatWait); Pass(ref c.MeowWait); Pass(ref c.Safe); Pass(ref c.Wet); Pass(ref c.Zoom);
                Pass(ref c.Carry); Pass(ref c.Aim); Pass(ref c.LandAt); Pass(ref c.Gifts); Pass(ref c.Loud);
                for (int i = 0; i < c.Given.Length; i++) Pass(ref c.Given[i]);
            }
            foreach (var p in Prey)
            {
                // What it is, what it's up to and whose it was, in one number.
                int all = (int)p.Kind + 8 * (int)p.State + 128 * (p.By + 1);
                Pass(ref all);
                p.Kind = (Kind)(all & 7); p.State = (Life)(all >> 3 & 15); p.By = (all >> 7) - 1;
                Pass(ref p.At); Pass(ref p.High); Pass(ref p.Yaw); Pass(ref p.Going); Pass(ref p.Alarm);
            }
            var o = Owner;
            int mood = (int)o.Mood, last = (int)o.Last;
            Pass(ref o.At); Pass(ref o.Going); Pass(ref o.High); Pass(ref o.Yaw); Pass(ref o.Since); Pass(ref mood); Pass(ref o.Chore); Pass(ref o.Cat); Pass(ref o.Thanked); Pass(ref last);
            o.Mood = (Mood)mood; o.Last = (Kind)last;
            Pass(ref GiftCount);
            for (int i = 0; i < Gifts.Length; i++)
            {
                // They don't move, so a rough spot will do: 24 bits is what a float keeps whole.
                var g = Gifts[i];
                int x = Mathf.Clamp(Mathf.RoundToInt((g.At.x + 16f) * 31f), 0, 1023), z = Mathf.Clamp(Mathf.RoundToInt((g.At.y + 16f) * 31f), 0, 1023), all = x + 1024 * (z + 1024 * ((int)g.Kind * 2 + g.Who));
                Pass(ref all);
                if (writing) continue;
                g.Kind = (Kind)(all >> 21); g.Who = all >> 20 & 1; g.At = new Vector2((all & 1023) / 31f - 16f, (all >> 10 & 1023) / 31f - 16f);
                g.High = Garden.Ground(g.At, 1.2f, 0f);
                Gifts[i] = g;
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int all = (int)Moments[i].Kind + 64 * (Moments[i].Who + 1);
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 63); Moments[i].Who = (all >> 6) - 1;
                Pass(ref Moments[i].At); Pass(ref Moments[i].High); Pass(ref Moments[i].What);
            }
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own looking about isn't delayed: see CatsView.
    /// </summary>
    public sealed class CatsStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly CatsState[] ring = new CatsState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public CatsStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new CatsState(); }

        CatsState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public CatsState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new round: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(CatsState into, float dt)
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
            CatsState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
