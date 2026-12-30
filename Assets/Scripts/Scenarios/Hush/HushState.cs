using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>One of the people on the platform, as far as the picture is concerned.</summary>
    public struct Folk
    {
        public Vector2 At;
        public float Yaw, Gaze, Up;
        public int Sees;
        public Mood Mood;
        public bool Sits, Gone, FarEnd;

        const int Fine = 4095;
        static int Bits(float v, float from, float to, int most) => Mathf.RoundToInt(Mathf.Clamp01((v - from) / (to - from)) * most);
        static float Value(int v, float from, float to, int most) => from + (to - from) * v / most;
        static int Turn(float a) => Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 360f * 128f) & 127;

        /// <summary>Two floats of 24 whole bits: where to (or how far up the stairs), and everything else.</summary>
        public void Pack(float[] into, int at)
        {
            into[at] = Up > 0f ? Bits(Up, 0f, 1f, Fine) | (FarEnd ? 1 << 12 : 0) : Bits(At.x, -7f, 7f, Fine) | Bits(At.y, -23f, 23f, Fine) << 12;
            into[at + 1] = Turn(Yaw) | Turn(Gaze) << 7 | (int)Mood << 14 | Sees << 17 | (Sits ? 1 << 19 : 0) | (Gone ? 1 << 20 : 0) | (Up > 0f ? 1 << 21 : 0);
        }

        public void Unpack(float[] from, int at)
        {
            int a = (int)from[at], b = (int)from[at + 1];
            Yaw = Geo.Wrap((b & 127) * 360f / 128f); Gaze = Geo.Wrap((b >> 7 & 127) * 360f / 128f);
            Mood = (Mood)(b >> 14 & 7); Sees = b >> 17 & 3;
            Sits = (b >> 19 & 1) != 0; Gone = (b >> 20 & 1) != 0;
            if ((b >> 21 & 1) != 0) { Up = Mathf.Max(0.001f, Value(a & Fine, 0f, 1f, Fine)); FarEnd = (a >> 12 & 1) != 0; At = Geo.Flat(Station.OnStairs(FarEnd ? 1 : -1, Up)); }
            else { Up = 0f; At = new Vector2(Value(a & Fine, -7f, 7f, Fine), Value(a >> 12 & Fine, -23f, 23f, Fine)); }
        }

        public static Folk Mix(in Folk a, in Folk b, float t)
        {
            var f = b;
            if (a.Gone != b.Gone || a.Up > 0f != b.Up > 0f || (a.At - b.At).sqrMagnitude > 1f) return f;
            f.At = Vector2.Lerp(a.At, b.At, t); f.Up = Mathf.Lerp(a.Up, b.Up, t);
            f.Yaw = Geo.Wrap(a.Yaw + Geo.Wrap(b.Yaw - a.Yaw) * t); f.Gaze = Geo.Wrap(a.Gaze + Geo.Wrap(b.Gaze - a.Gaze) * t);
            return f;
        }
    }

    /// <summary>Everything it takes to draw and hear one moment. The host copies it out of HushSim; online it is also what is sent.</summary>
    public sealed class HushState
    {
        /// <summary>Counts from before the start. Pace: how fast it goes by.</summary>
        public float Time, Pace, Clock = Rules.Seconds;
        public int Seed, Outcome, Broken, NextTrain, TrainSide = 1;
        public How How;
        public Phase Phase;
        /// <summary>Seconds until the next train is here, below 0 since it came.</summary>
        public float TrainT = 99f;
        public bool Loud, Dark;
        public float RideT;
        public readonly Seat[] Seats = { new Seat(), new Seat() };
        public readonly Folk[] People = new Folk[Rules.People];
        /// <summary>How many shots each person has noticed: by the first player, + 4 times by the second.</summary>
        readonly int[] noticed = new int[Rules.People];
        public int Noticed(int person, int by) => noticed[person] >> 2 * by & 3;

        /// <summary>The latest things that happened: number n is at [n % HushSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[HushSim.Kept];
        public int MomentCount;

        public bool Going => Outcome == 0;
        public bool Riding => Phase == Phase.Train;
        /// <summary>The next one is the one that stops.</summary>
        public bool Last => NextTrain >= Rules.Trains;

        public void Take(HushSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Seed = s.Seed; Outcome = s.Outcome; How = s.How; Phase = s.Phase; Broken = s.Broken;
            NextTrain = s.NextTrain; TrainSide = s.TrainSide; TrainT = s.TrainT; Loud = s.Loud; Dark = s.Dark; RideT = s.RideT;
            for (int i = 0; i < 2; i++) Copy(s.Seats[i], Seats[i]);
            for (int i = 0; i < People.Length; i++)
            {
                var p = s.Crowd.All[i];
                People[i] = new Folk { At = p.Up > 0f ? Geo.Flat(Station.OnStairs(p.End, p.Up)) : p.At, Yaw = p.Yaw, Gaze = p.Gaze, Up = p.Up, FarEnd = p.End > 0, Sees = p.Sees, Mood = p.Mood, Sits = p.Sits, Gone = p.Gone };
                noticed[i] = p.Noticed[0] | p.Noticed[1] << 2;
            }
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b.</summary>
        public void Blend(HushState a, HushState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            b.People.CopyTo(People, 0);
            if (a == b || t >= 1f || a.Phase == Phase.Train != (b.Phase == Phase.Train)) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            if (a.NextTrain == b.NextTrain) TrainT = Mathf.Lerp(a.TrainT, b.TrainT, t);
            RideT = Mathf.Lerp(a.RideT, b.RideT, t);
            for (int i = 0; i < People.Length; i++) People[i] = Folk.Mix(a.People[i], b.People[i], t);
            for (int i = 0; i < 2; i++)
            {
                Seat s = Seats[i], p = a.Seats[i], q = b.Seats[i];
                s.At = Vector2.Lerp(p.At, q.At, t); s.Vel = Vector2.Lerp(p.Vel, q.Vel, t);
                s.Yaw = Geo.Wrap(p.Yaw + Geo.Wrap(q.Yaw - p.Yaw) * t); s.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
                s.Heat = Mathf.Lerp(p.Heat, q.Heat, t); s.Ready = Mathf.Lerp(p.Ready, q.Ready, t); s.Stray = Mathf.Lerp(p.Stray, q.Stray, t);
                s.Breath = Mathf.Lerp(p.Breath, q.Breath, t); s.Pressed = Mathf.Lerp(p.Pressed, q.Pressed, t);
                if (q.SinceShot >= p.SinceShot) s.SinceShot = Mathf.Lerp(p.SinceShot, q.SinceShot, t);
                if (q.SinceHurt >= p.SinceHurt) s.SinceHurt = Mathf.Lerp(p.SinceHurt, q.SinceHurt, t);
                if (q.Act == p.Act && q.T >= p.T) s.T = Mathf.Lerp(p.T, q.T, t);
            }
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
                if (size == 0) { var s = new HushState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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

        static readonly HushState copier = new HushState { data = new float[64] };
        static void Copy(Seat from, Seat to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Seed); Pass(ref Broken);
            int all = Outcome | (int)How << 2 | (int)Phase << 5 | NextTrain << 7 | (TrainSide > 0 ? 1 << 11 : 0) | (Loud ? 1 << 12 : 0) | (Dark ? 1 << 13 : 0);
            Pass(ref all);
            Outcome = all & 3; How = (How)(all >> 2 & 7); Phase = (Phase)(all >> 5 & 3); NextTrain = all >> 7 & 15; TrainSide = (all >> 11 & 1) != 0 ? 1 : -1; Loud = (all >> 12 & 1) != 0; Dark = (all >> 13 & 1) != 0;
            Pass(ref TrainT); Pass(ref RideT);
            Pass(Seats[0]); Pass(Seats[1]);
            for (int i = 0; i < People.Length; i++) { if (writing) People[i].Pack(data, at); else People[i].Unpack(data, at); at += 2; }
            for (int i = 0; i < noticed.Length; i += 6)
            {
                int six = 0;
                for (int k = i; k < i + 6 && k < noticed.Length; k++) six |= noticed[k] << 4 * (k - i);
                Pass(ref six);
                for (int k = i; k < i + 6 && k < noticed.Length; k++) noticed[k] = six >> 4 * (k - i) & 15;
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int one = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7;
                Pass(ref one);
                Moments[i].Kind = (Happening)(one & 31); Moments[i].Who = one >> 5 & 3; Moments[i].What = one >> 7;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
        }

        void Pass(Seat s)
        {
            Pass(ref s.At); Pass(ref s.Vel); Pass(ref s.Yaw); Pass(ref s.Pitch); Pass(ref s.Health); Pass(ref s.Heat); Pass(ref s.Ready); Pass(ref s.Stray);
            Pass(ref s.Reload); Pass(ref s.SinceShot); Pass(ref s.SinceHurt); Pass(ref s.Pressed); Pass(ref s.T); Pass(ref s.Breath); Pass(ref s.Way);
            int more = s.Sneak | (int)s.Tell << 2;
            Pass(ref more); Pass(ref s.Spot);
            s.Sneak = more & 3; s.Tell = (Tell)(more >> 2 & 3);
            int all = s.Ammo | Mathf.Min(s.Watchers, 63) << 4 | s.On << 10 | (int)s.Act << 13 | (s.Bleeding ? 1 << 17 : 0) | (s.Hurrying ? 1 << 18 : 0) | (s.Left ? 1 << 19 : 0) | s.Flurry << 20;
            Pass(ref all);
            s.Ammo = all & 15; s.Watchers = all >> 4 & 63; s.On = all >> 10 & 7; s.Act = (Act)(all >> 13 & 15);
            s.Bleeding = (all >> 17 & 1) != 0; s.Hurrying = (all >> 18 & 1) != 0; s.Left = (all >> 19 & 1) != 0; s.Flurry = all >> 20 & 3;
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see HushView.
    /// </summary>
    public sealed class HushStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly HushState[] ring = new HushState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public HushStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new HushState(); }

        HushState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public HushState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(HushState into, float dt)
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
            HushState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
