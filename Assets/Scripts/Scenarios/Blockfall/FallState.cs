using System.Collections.Generic;
using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>
    /// Everything it takes to draw and hear the pit at one moment. The host copies it out of FallSim; online, the joiner gets it
    /// as numbers. An update holds the whole pit, so it doesn't matter if one gets lost.
    /// </summary>
    public sealed class FallState
    {
        /// <summary>Pace: how fast the time goes by.</summary>
        public float Time, Pace, Beat;
        public int Seed, Level = 1, Lines, Outcome;
        public bool HasGold;
        public Vector3 Gold;
        public readonly Runner[] Runners = { new Runner(), new Runner() };
        public readonly Pit Pit = new Pit();
        public readonly List<Body> Bodies = new List<Body>();
        public readonly List<Row> Rows = new List<Row>();
        public readonly List<Crack> Cracks = new List<Crack>();
        /// <summary>How high every column will be once all that is in the air has landed.</summary>
        public readonly int[] Tops = new int[Pit.Wide * Pit.Wide];
        /// <summary>The latest things that happened: number n is at [n % FallSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[FallSim.Kept];
        public int MomentCount;

        public bool Going => Outcome == 0;
        readonly Stack<Body> spare = new Stack<Body>();

        public void Take(FallSim s, int seed, float pace)
        {
            Time = s.Time; Pace = pace; Beat = s.Beat; Seed = seed; Level = s.Level; Lines = s.Lines; Outcome = s.Outcome; HasGold = s.HasGold; Gold = s.Gold;
            for (int i = 0; i < 2; i++) Copy(s.Runners[i], Runners[i]);
            Piles(s.Pit);
            Room(s.Bodies.Count);
            for (int i = 0; i < Bodies.Count; i++) Copy(s.Bodies[i], Bodies[i]);
            Rows.Clear(); Rows.AddRange(s.Rows);
            Cracks.Clear(); Cracks.AddRange(s.Cracks);
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
            Pit.Foresee(Bodies, Tops);
        }

        void Piles(Pit from) { from.Cells.CopyTo(Pit.Cells, 0); from.Top.CopyTo(Pit.Top, 0); }

        void Room(int bodies)
        {
            while (Bodies.Count > bodies) { spare.Push(Bodies[Bodies.Count - 1]); Bodies.RemoveAt(Bodies.Count - 1); }
            while (Bodies.Count < bodies) Bodies.Add(spare.Count > 0 ? spare.Pop() : new Body());
        }

        static void Copy(Body a, Body b)
        {
            b.Id = a.Id; b.Shape = a.Shape; b.Way = a.Way; b.X = a.X; b.Y = a.Y; b.Z = a.Z; b.Value = a.Value; b.Owner = a.Owner; b.Slam = a.Slam;
            b.Set = a.Set; b.Speed = a.Speed; b.Land = a.Land; b.Wait = a.Wait;
        }

        /// <summary>
        /// The moment `t` of the way from a to b. Whatever is there or isn't comes from a: a piece that has landed in b is still
        /// on its last bit of the way until then.
        /// </summary>
        public void Blend(FallState a, FallState b, float t)
        {
            if (t >= 1f || a == b) a = b;
            Pace = b.Pace; Seed = b.Seed; Level = a.Level; Lines = a.Lines; Outcome = a.Outcome; HasGold = a.HasGold;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Beat = Mathf.Repeat(a.Beat + Mathf.Repeat(b.Beat - a.Beat, 1f) * t, 1f);
            Gold = a.HasGold && b.HasGold && (a.Gold - b.Gold).sqrMagnitude < 1f ? Vector3.Lerp(a.Gold, b.Gold, t) : a.Gold;
            Piles(a.Pit);
            Room(a.Bodies.Count);
            for (int i = 0; i < Bodies.Count; i++)
            {
                Body from = a.Bodies[i], to = null;
                Copy(from, Bodies[i]);
                if (a == b) continue;
                foreach (var m in b.Bodies) if (m.Id == from.Id) { to = m; break; }
                Bodies[i].Y = Mathf.Lerp(from.Y, to != null ? to.Y : Mathf.Round(from.Land), t);
                if (to != null) Bodies[i].Wait = Mathf.Lerp(from.Wait, to.Wait, t);
            }
            Rows.Clear(); Cracks.Clear(); Cracks.AddRange(a.Cracks);
            foreach (var r in a.Rows) Rows.Add(new Row { Along = r.Along, Y = r.Y, At = r.At, Left = r.Left - (b.Time - a.Time) * t });
            a.Tops.CopyTo(Tops, 0);
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
            for (int i = 0; i < 2; i++)
            {
                Runner r = Runners[i], p = a.Runners[i], q = b.Runners[i];
                Copy(p, r);
                if (a == b) continue;
                r.At = Vector3.Lerp(p.At, q.At, t); r.Going = Vector3.Lerp(p.Going, q.Going, t);
                r.Yaw = Geo.Wrap(p.Yaw + Geo.Wrap(q.Yaw - p.Yaw) * t); r.Pitch = Mathf.Lerp(p.Pitch, q.Pitch, t);
                r.Height = Mathf.Lerp(p.Height, q.Height, t); r.Stride = Mathf.Lerp(p.Stride, q.Stride, t);
                r.DashWait = Mathf.Lerp(p.DashWait, q.DashWait, t); r.ShoveWait = Mathf.Lerp(p.ShoveWait, q.ShoveWait, t);
                if (q.SinceShove >= p.SinceShove) r.SinceShove = Mathf.Lerp(p.SinceShove, q.SinceShove, t);
                if (q.SinceShoved >= p.SinceShoved) r.SinceShoved = Mathf.Lerp(p.SinceShoved, q.SinceShoved, t);
                if (q.Roof >= p.Roof) r.Roof = Mathf.Lerp(p.Roof, q.Roof, t);
            }
        }

        // ---------------------------------------------------------------- on the line

        // Read and Write walk the same fields in the same order; a float array is what the network carries. A float holds 24 whole
        // bits, so the pile goes three blocks to a number.
        float[] data;
        int at;
        bool writing;
        const int Most = 2400;

        public float[] Write(float[] into, float[] scratch)
        {
            data = scratch; at = 0; writing = true;
            Walk();
            if (into == null || into.Length != at) into = new float[at];
            System.Array.Copy(scratch, into, at);
            return into;
        }
        public static float[] Scratch => new float[Most];

        public bool Read(float[] from)
        {
            if (from == null || from.Length < 8 || from[0] != from.Length) return false;
            data = from; at = 0; writing = false;
            Walk();
            Pit.Count();
            Pit.Foresee(Bodies, Tops);
            return true;
        }

        void Walk()
        {
            int start = at;
            float size = 0f;
            Pass(ref size);
            Pass(ref Time); Pass(ref Pace); Pass(ref Beat); Pass(ref Seed); Pass(ref Level); Pass(ref Lines); Pass(ref Outcome); Pass(ref HasGold); Pass(ref Gold);
            for (int i = 0; i < 2; i++) Pass(Runners[i]);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                int all = (int)Moments[i].Kind | Moments[i].Who << 5 | Moments[i].What << 7;
                Pass(ref all);
                Moments[i].Kind = (Happening)(all & 31); Moments[i].Who = all >> 5 & 3; Moments[i].What = all >> 7;
                Pass(ref Moments[i].At); Pass(ref Moments[i].Way);
            }

            int high = writing ? Pit.Highest : 0;
            Pass(ref high);
            int cells = high * Pit.Wide * Pit.Wide;
            for (int i = 0; i < cells; i += 3)
            {
                int three = Pit.Cells[i] | (i + 1 < cells ? Pit.Cells[i + 1] << 7 : 0) | (i + 2 < cells ? Pit.Cells[i + 2] << 14 : 0);
                Pass(ref three);
                if (writing) continue;
                Pit.Cells[i] = (ushort)(three & 127);
                if (i + 1 < cells) Pit.Cells[i + 1] = (ushort)(three >> 7 & 127);
                if (i + 2 < cells) Pit.Cells[i + 2] = (ushort)(three >> 14 & 127);
            }
            if (!writing) System.Array.Clear(Pit.Cells, cells, Pit.Size - cells);

            // Every body in two numbers: a loose block says what it is, a piece which way it lies and whom it belongs to.
            int count = Mathf.Min(Bodies.Count, 220);
            Pass(ref count);
            if (!writing) Room(count);
            for (int i = 0; i < count; i++)
            {
                var m = Bodies[i];
                int one = (m.Id & 1023) | m.X << 10 | m.Z << 13 | (m.Loose ? 1 : 0) << 16 | (m.Loose ? m.Value & 15 : m.Shape) << 17 | (m.Set ? 1 : 0) << 21 | (m.Slam ? 1 : 0) << 22;
                int two = Mathf.RoundToInt(Mathf.Clamp(m.Y + 1f, 0f, 63f) * 1024f) | (m.Loose ? 0 : m.Way) << 16 | m.Owner + 1 << 21 | (m.Wait > 0f ? 1 : 0) << 23;
                Pass(ref one); Pass(ref two);
                if (writing) continue;
                m.Id = one & 1023; m.X = one >> 10 & 7; m.Z = one >> 13 & 7;
                bool loose = (one >> 16 & 1) != 0;
                m.Shape = loose ? -1 : one >> 17 & 15; m.Value = (ushort)(loose ? one >> 17 & 15 : 0);
                m.Set = (one >> 21 & 1) != 0; m.Slam = (one >> 22 & 1) != 0;
                m.Y = (two & 65535) / 1024f - 1f; m.Way = two >> 16 & 31; m.Owner = (two >> 21 & 3) - 1; m.Wait = (two >> 23 & 1) != 0 ? 0.1f : 0f; m.Speed = 0f;
            }

            int rows = Mathf.Min(Rows.Count, 40), cracks = Mathf.Min(Cracks.Count, 12);
            Pass(ref rows); Pass(ref cracks);
            if (!writing) { Rows.Clear(); Cracks.Clear(); }
            for (int i = 0; i < rows; i++)
            {
                var r = writing ? Rows[i] : default;
                int all = r.Along | r.Y << 1 | r.At << 7 | Mathf.RoundToInt(Mathf.Clamp01(r.Left) * 1023f) << 11;
                Pass(ref all);
                if (!writing) Rows.Add(new Row { Along = all & 1, Y = all >> 1 & 63, At = all >> 7 & 15, Left = (all >> 11) / 1023f });
            }
            for (int i = 0; i < cracks; i++)
            {
                var c = writing ? Cracks[i] : default;
                int all = c.Cell | c.Kicks << 12;
                Pass(ref all);
                if (!writing) Cracks.Add(new Crack { Cell = all & 4095, Kicks = all >> 12, Left = 1f });
            }
            if (writing) data[start] = at - start;
        }

        static readonly FallState copier = new FallState { data = new float[128] };
        static void Copy(Runner from, Runner to)
        {
            copier.at = 0; copier.writing = true; copier.Pass(from);
            copier.at = 0; copier.writing = false; copier.Pass(to);
        }

        void Pass(Runner r)
        {
            Pass(ref r.At); Pass(ref r.Going); Pass(ref r.Yaw); Pass(ref r.Pitch); Pass(ref r.Height); Pass(ref r.Stride); Pass(ref r.Climb); Pass(ref r.DashLeft); Pass(ref r.DashWait); Pass(ref r.ShoveWait);
            Pass(ref r.SinceShove); Pass(ref r.SinceShoved); Pass(ref r.Stagger); Pass(ref r.Roof); Pass(ref r.Impact);
            int all = (r.Grounded ? 1 : 0) | r.Wall << 1 | (r.Aiming ? 1 : 0) << 4 | (r.Sealed ? 1 : 0) << 5 | (r.Dead ? 1 : 0) << 6 | r.Holds + 1 << 7 | r.AimX << 11 | r.AimZ << 14 | r.AimWay << 17;
            Pass(ref all);
            r.Grounded = (all & 1) != 0; r.Wall = all >> 1 & 7; r.Aiming = (all >> 4 & 1) != 0; r.Sealed = (all >> 5 & 1) != 0; r.Dead = (all >> 6 & 1) != 0;
            r.Holds = (all >> 7 & 15) - 1; r.AimX = all >> 11 & 7; r.AimZ = all >> 14 & 7; r.AimWay = all >> 17 & 31;
        }

        void Pass(ref float v) { if (writing) data[at++] = v; else v = at < data.Length ? data[at++] : 0f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector3 v) { Pass(ref v.x); Pass(ref v.y); Pass(ref v.z); }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.
    /// Their own turning isn't delayed: see FallView.
    /// </summary>
    public sealed class FallStream
    {
        const float Delay = 0.05f, Lost = 0.3f;

        readonly FallState[] ring = new FallState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public FallStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new FallState(); }

        FallState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public FallState Newest => count > 0 ? Back(0) : null;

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
        public bool Sample(FallState into, float dt)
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
            FallState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, b.Time > a.Time ? Mathf.Clamp01((clock - a.Time) / (b.Time - a.Time)) : 1f);
            return true;
        }
    }
}
