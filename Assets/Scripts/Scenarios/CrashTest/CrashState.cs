using Crash.Sim;
using UnityEngine;
using Pose = Crash.Sim.Pose;

namespace Crash
{
    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of CrashSim; online, the same
    /// numbers go to the joiner, who works out every bone from them as well.
    /// </summary>
    public sealed class CrashState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        public readonly Fighter[] Fighters = { new Fighter(), new Fighter() };

        /// <summary>The latest things that happened: number n is at [n % CrashSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[CrashSim.Kept];
        public int MomentCount;

        /// <summary>Where every bone is. Worked out here, not sent: call Stand after changing anything else.</summary>
        public readonly Pose[] Poses = { new Pose(), new Pose() };

        public void Stand() { for (int i = 0; i < 2; i++) Poses[i].Take(Fighters[i], Time); }

        public void Take(CrashSim s, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Outcome = s.Outcome;
            for (int i = 0; i < 2; i++) Copy(s.Fighters[i], Fighters[i]);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(CrashState a, CrashState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            for (int i = 0; i < 2; i++) Fighters[i].Blend(a.Fighters[i], b.Fighters[i], t);
        }
        float[] scratch;

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        static int Size
        {
            get
            {
                if (size == 0) { var s = new CrashState { data = new float[1024], writing = true }; s.Walk(); size = s.at; }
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

        static readonly CrashState copier = new CrashState { data = new float[256] };
        static void Copy(Fighter from, Fighter to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Clock); Pass(ref Outcome);
            Pass(Fighters[0]); Pass(Fighters[1]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                // Four small numbers in one.
                int all = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7 | Moments[i].Bone << 14;
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 31); Moments[i].Who = all >> 5 & 3; Moments[i].What = all >> 7 & 127; Moments[i].Bone = all >> 14 & 31;
                Pass(ref Moments[i].Spot); Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }
        }

        void Pass(Fighter f)
        {
            Pass(ref f.At); Pass(ref f.Going); Pass(ref f.Yaw); Pass(ref f.Pitch); Pass(ref f.AimYaw); Pass(ref f.AimPitch); Pass(ref f.KnifeOff); Pass(ref f.ShieldOff);
            Pass(ref f.Low); Pass(ref f.Stamina); Pass(ref f.Stride); Pass(ref f.Lurch); Pass(ref f.Sprinting);
            Pass(ref f.Vitals); Pass(ref f.ArmR); Pass(ref f.ArmL); Pass(ref f.LegR); Pass(ref f.LegL);
            int stage = (int)f.Stage;
            Pass(ref stage);
            f.Stage = (Stage)stage;
            Pass(ref f.StageTime); Pass(ref f.StageLong); Pass(ref f.Lunge); Pass(ref f.Knife); Pass(ref f.Blade); Pass(ref f.KnifeHand); Pass(ref f.Swap);
            Pass(ref f.HasShield); Pass(ref f.Guard); Pass(ref f.Broken); Pass(ref f.Shield); Pass(ref f.Face); Pass(ref f.Flinch); Pass(ref f.Fall);
            Pass(ref f.Charge); Pass(ref f.Stumble);
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see CrashView.
    /// </summary>
    public sealed class CrashStream
    {
        const float Delay = 0.05f, Lost = 0.3f;
        readonly CrashState[] ring = new CrashState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public CrashStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new CrashState(); }

        CrashState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public CrashState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(CrashState into, float dt)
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
            CrashState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
