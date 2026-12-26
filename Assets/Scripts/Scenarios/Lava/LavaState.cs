using FloorIsLava.Sim;
using UnityEngine;

namespace FloorIsLava
{
    /// <summary>One kid as they are seen: what LavaState needs of a Kid.</summary>
    public sealed class Racer
    {
        public Doing Doing;
        public float DoingFor;
        public Vector3 At, Vel;
        public float Yaw, Pitch, Face, Stunned, Ghost, Stride, Threw = 9f, Shoved = 9f, Along;
        /// <summary>Which cushion they hold, which lamp or blade they hang from, which banister they're on, or -1.</summary>
        public int Holds = -1, Grip = -1, Rail = -1;
        /// <summary>They wobble along on the desk chair, or stand on something that sinks.</summary>
        public bool Rolls, Sinks;
        public int Burns;
    }

    /// <summary>A cushion as it is seen.</summary>
    public sealed class Pillow
    {
        public Cushion.Is Is;
        public int By;
        public Vector3 At;
        public float Turn, For;
    }

    /// <summary>
    /// Everything it takes to draw and hear the race at one moment. The host copies it out of LavaSim; online, the same numbers
    /// go to the joiner. What moves by the clock (train, stove, fan, vacuum, geysers, melting carpet) isn't sent: Time is enough.
    /// </summary>
    public sealed class LavaState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        public int Outcome;
        public readonly Racer[] Kids = { new Racer(), new Racer() };
        public readonly Vector2[] Lean;
        public readonly float[] Afloat;
        public readonly Pillow[] Pillows;
        /// <summary>The desk chair: where it is along x. The bookcase: how far over, in radians.</summary>
        public float Roller, Toppled;

        /// <summary>The latest things that happened: number n is at [n % LavaSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[LavaSim.Kept];
        public int MomentCount;

        public LavaState(House plan)
        {
            Lean = new Vector2[plan.Grips.Count];
            Afloat = new float[plan.Floats.Count];
            for (int i = 0; i < Afloat.Length; i++) Afloat[i] = plan.Floats[i].At.y;
            Pillows = new Pillow[plan.CushionHomes.Count];
            for (int i = 0; i < Pillows.Length; i++) Pillows[i] = new Pillow { At = plan.CushionHomes[i], By = -1 };
            Roller = plan.Roller.At.x;
        }

        public void Take(LavaSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Outcome = s.Outcome;
            var h = s.House;
            for (int p = 0; p < 2; p++)
            {
                Kid k = s.Kids[p];
                var r = Kids[p];
                r.Doing = k.Doing; r.DoingFor = k.DoingFor; r.At = k.At; r.Vel = k.Vel; r.Yaw = k.Yaw; r.Pitch = k.Pitch; r.Face = k.Face;
                r.Stunned = k.Stunned; r.Ghost = k.Ghost; r.Stride = k.Stride; r.Threw = k.Threw; r.Shoved = k.Shoved; r.Along = k.Along;
                r.Holds = k.Holds; r.Grip = k.Grip == null ? -1 : h.Grips.IndexOf(k.Grip); r.Rail = k.Rail; r.Burns = k.Burns;
                bool on = k.Doing == Doing.Ground && k.Ground != null;
                r.Rolls = on && k.Ground == h.Roller;
                r.Sinks = on && (k.Ground.Way == Way.Float || k.Ground.Way == Way.Cushion) && k.Ground.Sunk > 0.45f;
            }
            for (int i = 0; i < Lean.Length; i++) Lean[i] = h.Grips[i].Lean;
            for (int i = 0; i < Afloat.Length; i++) Afloat[i] = h.Floats[i].At.y;
            for (int i = 0; i < Pillows.Length; i++)
            {
                var c = s.Cushions[i];
                var o = Pillows[i];
                o.Is = c.State; o.By = c.By; o.At = c.At; o.Turn = c.Turn; o.For = c.For;
            }
            Roller = h.Roller.At.x;
            Toppled = h.Toppled;
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(LavaState a, LavaState b, float t)
        {
            float k = a == b ? 1f : Mathf.Clamp01(t);
            Time = Mathf.Lerp(a.Time, b.Time, k);
            Pace = b.Pace; Clock = b.Clock; Outcome = b.Outcome;
            for (int p = 0; p < 2; p++) Blend(Kids[p], a.Kids[p], b.Kids[p], k);
            for (int i = 0; i < Lean.Length; i++) Lean[i] = Vector2.Lerp(a.Lean[i], b.Lean[i], k);
            for (int i = 0; i < Afloat.Length; i++) Afloat[i] = Mathf.Lerp(a.Afloat[i], b.Afloat[i], k);
            for (int i = 0; i < Pillows.Length; i++)
            {
                Pillow o = Pillows[i], x = a.Pillows[i], y = b.Pillows[i];
                float m = x.Is == y.Is ? k : 1f;
                o.Is = y.Is; o.By = y.By; o.For = Mathf.Lerp(x.For, y.For, m); o.At = Vector3.Lerp(x.At, y.At, m); o.Turn = Mathf.Lerp(x.Turn, y.Turn, m);
            }
            Roller = Mathf.Lerp(a.Roller, b.Roller, k);
            Toppled = Mathf.Lerp(a.Toppled, b.Toppled, k);
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }

        static void Blend(Racer r, Racer a, Racer b, float t)
        {
            if ((a.At - b.At).sqrMagnitude > 9f) t = 1f;
            r.Doing = b.Doing; r.Holds = b.Holds; r.Grip = b.Grip; r.Rail = b.Rail; r.Rolls = b.Rolls; r.Sinks = b.Sinks; r.Burns = b.Burns;
            r.DoingFor = a.Doing == b.Doing ? Mathf.Lerp(a.DoingFor, b.DoingFor, t) : b.DoingFor;
            r.At = Vector3.Lerp(a.At, b.At, t); r.Vel = Vector3.Lerp(a.Vel, b.Vel, t);
            r.Yaw = Turn(a.Yaw, b.Yaw, t); r.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); r.Face = Turn(a.Face, b.Face, t);
            r.Stunned = Mathf.Lerp(a.Stunned, b.Stunned, t); r.Ghost = Mathf.Lerp(a.Ghost, b.Ghost, t); r.Stride = Mathf.Lerp(a.Stride, b.Stride, t);
            r.Threw = a.Threw <= b.Threw ? Mathf.Lerp(a.Threw, b.Threw, t) : b.Threw; r.Shoved = a.Shoved <= b.Shoved ? Mathf.Lerp(a.Shoved, b.Shoved, t) : b.Shoved;
            r.Along = Mathf.Lerp(a.Along, b.Along, t);
        }

        static float Turn(float a, float b, float t) => a + (Mathf.Repeat(b - a + 180f, 360f) - 180f) * t;

        // ---------------------------------------------------------------- over the wire

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data = new float[300];
        int at;
        bool writing;

        public float[] Write(float[] into)
        {
            at = 0; writing = true;
            Walk();
            if (into == null || into.Length != at) into = new float[at];
            System.Array.Copy(data, into, at);
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < 60) return false;
            if (data.Length < from.Length) data = new float[from.Length];
            System.Array.Copy(from, data, from.Length);
            at = 0; writing = false;
            Walk();
            return at == from.Length;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Outcome); Pass(ref Roller); Pass(ref Toppled);
            Pass(Kids[0]); Pass(Kids[1]);
            for (int i = 0; i < Lean.Length; i++)
            {
                float x = Lean[i].x, y = Lean[i].y;
                Pass(ref x); Pass(ref y);
                Lean[i] = new Vector2(x, y);
            }
            for (int i = 0; i < Afloat.Length; i++) Pass(ref Afloat[i]);
            foreach (var c in Pillows)
            {
                int all = (int)c.Is | c.By + 1 << 3;
                Pass(ref all);
                c.Is = (Cushion.Is)(all & 7); c.By = (all >> 3) - 1;
                Pass(ref c.At); Pass(ref c.Turn); Pass(ref c.For);
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int kind = (int)Moments[i].Kind | Moments[i].Who << 6;
                Pass(ref kind);
                Moments[i].Kind = (Happening)(kind & 63); Moments[i].Who = kind >> 6;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Much);
            }
        }

        void Pass(Racer r)
        {
            int all = (int)r.Doing | (r.Rolls ? 8 : 0) | (r.Sinks ? 16 : 0) | r.Holds + 1 << 5 | r.Grip + 1 << 10 | r.Rail + 1 << 15;
            Pass(ref all);
            r.Doing = (Doing)(all & 7); r.Rolls = (all & 8) != 0; r.Sinks = (all & 16) != 0;
            r.Holds = (all >> 5 & 31) - 1; r.Grip = (all >> 10 & 31) - 1; r.Rail = (all >> 15) - 1;
            Pass(ref r.DoingFor); Pass(ref r.At); Pass(ref r.Vel); Pass(ref r.Yaw); Pass(ref r.Pitch); Pass(ref r.Face);
            Pass(ref r.Stunned); Pass(ref r.Ghost); Pass(ref r.Stride); Pass(ref r.Threw); Pass(ref r.Shoved); Pass(ref r.Along); Pass(ref r.Burns);
        }

        void Pass(ref float v) { if (writing) { if (at == data.Length) System.Array.Resize(ref data, at * 2); data[at++] = v; } else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see LavaView.
    /// </summary>
    public sealed class LavaStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly LavaState[] ring = new LavaState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public LavaStream(House plan) { for (int i = 0; i < ring.Length; i++) ring[i] = new LavaState(plan); }

        LavaState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public LavaState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(LavaState into, float dt)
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
            LavaState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
