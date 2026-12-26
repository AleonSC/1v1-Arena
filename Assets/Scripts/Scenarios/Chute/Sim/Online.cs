using System.Collections.Generic;
using UnityEngine;

namespace Chute.Sim
{
    /// <summary>
    /// Everything it takes to draw and hear the fall at one moment. The host copies it out of ChuteSim; online, the joiner gets it as
    /// numbers. An update holds everything, so it doesn't matter if one gets lost.
    /// </summary>
    public sealed class ChuteState
    {
        /// <summary>Clock: since the round was built, countdown and all. Pace: how fast that goes by.</summary>
        public float Clock, Pace, PhaseTime;
        public int Seed, Winner = -1;
        public Phase Phase;
        public readonly Diver[] Divers = { new Diver(), new Diver() };
        public int Holder = -1, Buckles, Grabber = -1;
        public float Fasten, PackSpin, Tug, TugLeft, TugTurn;
        public bool Even;
        public Vector3 Pack;
        public readonly float[] SincePull = { 9f, 9f };
        public readonly List<Thing> Things = new List<Thing>();
        /// <summary>The latest things that happened: number n is at [n % ChuteSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[ChuteSim.Kept];
        public int MomentCount;

        readonly Stack<Thing> spare = new Stack<Thing>();

        /// <summary>What somebody keeps their eyes on.</summary>
        public Vector3 Focus(int who) => Holder == who ? Divers[1 - who].At : Pack;
        public bool Falling => Phase == Phase.Fall;

        public void Take(ChuteSim s, float clock, float pace)
        {
            Clock = clock; Pace = pace; PhaseTime = s.PhaseTime; Seed = s.Seed; Winner = s.Winner; Phase = s.Phase;
            for (int i = 0; i < 2; i++) { Copy(s.Divers[i], Divers[i]); SincePull[i] = s.SincePull[i]; }
            Holder = s.Holder; Buckles = s.Buckles; Grabber = s.Grabber; Fasten = s.Fasten; PackSpin = s.PackSpin; Tug = s.Tug; TugLeft = s.TugLeft; TugTurn = s.TugTurn; Even = s.Even; Pack = s.Pack;
            Room(s.Things.Count);
            for (int i = 0; i < Things.Count; i++) Copy(s.Things[i], Things[i]);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        void Room(int things)
        {
            while (Things.Count > things) { spare.Push(Things[Things.Count - 1]); Things.RemoveAt(Things.Count - 1); }
            while (Things.Count < things) Things.Add(spare.Count > 0 ? spare.Pop() : new Thing());
        }

        static void Copy(Thing a, Thing b) { b.Id = a.Id; b.Kind = a.Kind; b.At = a.At; b.Going = a.Going; b.Turn = a.Turn; b.Met = a.Met; }

        static void Copy(Diver a, Diver b)
        {
            b.At = a.At; b.Going = a.Going; b.Yaw = a.Yaw; b.Dive = a.Dive; b.Now = a.Now; b.Since = a.Since; b.Left = a.Left; b.LungeWait = a.LungeWait; b.RollWait = a.RollWait;
            b.Safe = a.Safe; b.Butter = a.Butter; b.Held = a.Held; b.Lean = a.Lean;
        }

        /// <summary>The moment `t` of the way from a to b.</summary>
        public void Blend(ChuteState a, ChuteState b, float t)
        {
            if (t >= 1f || a == b) a = b;
            Seed = b.Seed; Pace = b.Pace; Winner = a.Winner; Phase = a.Phase; Holder = a.Holder; Buckles = a.Buckles; Grabber = a.Grabber; Even = a.Even; Fasten = a.Fasten; TugLeft = a.TugLeft;
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            PhaseTime = a.Phase == b.Phase ? Mathf.Lerp(a.PhaseTime, b.PhaseTime, t) : a.PhaseTime + (b.Clock - a.Clock) * t;
            PackSpin = Mathf.Lerp(a.PackSpin, b.PackSpin, t); Tug = Mathf.Lerp(a.Tug, b.Tug, t);
            TugTurn = Mathf.LerpAngle(a.TugTurn, b.TugTurn, t);
            Pack = Vector3.Lerp(a.Pack, b.Pack, t);
            for (int i = 0; i < 2; i++)
            {
                Diver d = Divers[i], p = a.Divers[i], q = b.Divers[i];
                Copy(p, d);
                SincePull[i] = a.SincePull[i];
                if (a == b) continue;
                d.At = Vector3.Lerp(p.At, q.At, t); d.Going = Vector3.Lerp(p.Going, q.Going, t); d.Yaw = Mathf.LerpAngle(p.Yaw, q.Yaw, t);
                d.Dive = Mathf.Lerp(p.Dive, q.Dive, t); d.Lean = Vector2.Lerp(p.Lean, q.Lean, t);
                if (p.Now == q.Now && q.Since >= p.Since) d.Since = Mathf.Lerp(p.Since, q.Since, t);
            }
            Room(a.Things.Count);
            for (int i = 0; i < Things.Count; i++)
            {
                Copy(a.Things[i], Things[i]);
                if (a == b) continue;
                // Nearly always in the same place in both.
                Thing to = i < b.Things.Count && b.Things[i].Id == Things[i].Id ? b.Things[i] : null;
                for (int n = 0; to == null && n < b.Things.Count; n++) if (b.Things[n].Id == Things[i].Id) to = b.Things[n];
                if (to != null) Things[i].At = Vector3.Lerp(Things[i].At, to.At, t);
            }
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }

        // ---------------------------------------------------------------- on the line

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        public static float[] Scratch => new float[512];

        public float[] Write(float[] into, float[] scratch)
        {
            data = scratch; at = 0; writing = true;
            Walk();
            if (into == null || into.Length != at) into = new float[at];
            System.Array.Copy(scratch, into, at);
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length < 8 || from[0] != from.Length) return false;
            foreach (float f in from) if (float.IsNaN(f) || float.IsInfinity(f)) return false;
            data = from; at = 0; writing = false;
            Walk();
            return true;
        }

        void Walk()
        {
            float size = 0f;
            Pass(ref size);
            Pass(ref Clock); Pass(ref Pace); Pass(ref PhaseTime); Pass(ref Seed);
            int all = (int)Phase | Winner + 1 << 4 | Holder + 1 << 6 | Grabber + 1 << 8 | (Even ? 1 : 0) << 10 | Buckles << 11;
            Pass(ref all);
            Phase = (Phase)Mathf.Min(all & 15, (int)Phase.Done); Winner = (all >> 4 & 3) - 1; Holder = (all >> 6 & 3) - 1; Grabber = (all >> 8 & 3) - 1; Even = (all >> 10 & 1) != 0; Buckles = all >> 11 & 7;
            Pass(ref Fasten); Pass(ref PackSpin); Pass(ref Tug); Pass(ref TugLeft); Pass(ref TugTurn); Pass(ref Pack);
            for (int i = 0; i < 2; i++)
            {
                var d = Divers[i];
                int now = (int)d.Now;
                Pass(ref d.At); Pass(ref d.Going); Pass(ref d.Yaw); Pass(ref d.Dive); Pass(ref now); Pass(ref d.Since); Pass(ref d.Left); Pass(ref d.LungeWait); Pass(ref d.RollWait); Pass(ref d.Safe); Pass(ref d.Held);
                Pass(ref d.Lean.x); Pass(ref d.Lean.y); Pass(ref SincePull[i]);
                d.Now = (Doing)Mathf.Clamp(now, 0, (int)Doing.Tug);
            }
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int m = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7;
                Pass(ref m);
                Moments[i].Kind = (Happening)Mathf.Min(m & 31, (int)Happening.Count - 1); Moments[i].Who = m >> 5 & 3; Moments[i].What = m >> 7 & 15;
                Pass(ref Moments[i].At);
            }
            int count = Mathf.Min(Things.Count, Rules.Most);
            Pass(ref count);
            count = Mathf.Clamp(count, 0, Rules.Most);
            if (!writing) Room(count);
            for (int i = 0; i < count; i++)
            {
                var t = Things[i];
                Pass(ref t.At);
                int what = t.Id | (int)t.Kind << 8 | t.Met << 12 | Mathf.RoundToInt(Mathf.Repeat(t.Turn, 360f)) << 14;
                Pass(ref what);
                if (writing) continue;
                t.Id = what & 255; t.Kind = (Kind)Mathf.Min(what >> 8 & 15, (int)Kind.Count - 1); t.Met = what >> 12 & 3; t.Turn = what >> 14 & 511;
            }
            if (writing) data[0] = at;
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(Mathf.Clamp(f, -16777216f, 16777216f)); }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class ChuteStream
    {
        const float Delay = 0.05f, Lost = 0.3f;

        readonly ChuteState[] ring = new ChuteState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public ChuteStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new ChuteState(); }

        ChuteState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            if (count > 0 && next.Seed == Back(0).Seed && next.Clock < Back(0).Clock && next.Clock > Back(0).Clock - 1f) return; // it was overtaken
            count++;
            if (count > 1 && (next.Seed != Back(1).Seed || next.Clock < Back(1).Clock))
            {
                // A new round: forget the old one.
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
            }
            if (count == 1) clock = next.Clock;
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(ChuteState into, float dt)
        {
            if (count == 0) return false;
            var newest = Back(0);
            since += dt;
            float target = newest.Clock + (since - Delay) * newest.Pace;
            clock += dt * newest.Pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Clock);
            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).Clock > clock) older++;
            if (most == 0) { into.Blend(newest, newest, 1f); return true; }
            ChuteState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, b.Clock > a.Clock ? Mathf.Clamp01((clock - a.Clock) / (b.Clock - a.Clock)) : 1f);
            return true;
        }
    }
}
