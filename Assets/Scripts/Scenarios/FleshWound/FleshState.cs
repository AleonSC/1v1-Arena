using System;
using Flesh.Sim;
using UnityEngine;

namespace Flesh
{
    /// <summary>One line, in metres.</summary>
    public struct Limb { public Vector2 A, B; public float Length => (B - A).magnitude; }

    /// <summary>A wound as it's drawn: a thrust runs from Hole along Way, a cut along its marks (along the part, forward of its middle, depth).</summary>
    public sealed class Scar
    {
        public const int Most = 6;
        public int Part, Found, Marks;
        public bool Thrust, Broken;
        public float Depth, Speed, Born;
        public Vector2 Hole, Way;
        public readonly Vector3[] Trace = new Vector3[Most];
        /// <summary>Its number in the bout, so that a label can stay with it.</summary>
        public int Number;
        /// <summary>Did it do more than bleed?</summary>
        public bool Bad => Found != 0 || Broken;
    }

    /// <summary>One of the two, as much as it takes to draw them.</summary>
    public sealed class Figure
    {
        public const int MostScars = 14;
        public readonly int Who;
        public float Face => Who == 0 ? 1f : -1f;
        public readonly Vector2[] Joints = new Vector2[Bones.Count];
        /// <summary>The ends of the hands, and both ends of the feet: not simply between two joints.</summary>
        public readonly Vector2[] Hands = new Vector2[2], Feet = new Vector2[4];
        public Vector2 Hilt;
        public float Angle, ShieldTurn, Raised, X, V;
        /// <summary>For the bars, all 0 to 1. Blood is empty when they fall.</summary>
        public float Blood, Breath, SwordArm, Legs;
        public bool Down, LeftHanded, ShieldLost, Stuck;
        public int Broken;
        /// <summary>By part: a bit for each organ that's hit, and Part.BoneBit.</summary>
        public readonly int[] Gone = new int[16];
        /// <summary>Why they fell: part * 8 + organ, -1 for all the bleeding, -2 for both arms gone.</summary>
        public int Cause = -1;
        /// <summary>The wrench on a stuck blade, in newtons, and where it's stuck.</summary>
        public Vector2 Burst, StuckAt;
        public int ScarCount;
        public readonly Scar[] Scars = new Scar[MostScars];
        /// <summary>Every part of the body. Worked out here: call Stand after changing anything else.</summary>
        public readonly Limb[] Parts = new Limb[16];

        public Figure(int who) { Who = who; for (int i = 0; i < MostScars; i++) Scars[i] = new Scar(); }

        public Vector2 Point => new Vector2(Mathf.Cos(Angle), Mathf.Sin(Angle));
        public Vector2 Tip(float s = (float)Rules.Blade) => Hilt + Point * s;

        /// <summary>From a part's own measure (metres along it, metres forward of its middle) to the world.</summary>
        public Vector2 At(int part, float along, float forward)
        {
            var q = Parts[part];
            var way = q.B - q.A;
            float l = way.magnitude, s = (float)Part.All[part].Of.Side * Face;
            way = l > 1e-6f ? way / l : Vector2.right;
            return q.A + way * along + new Vector2(way.y, -way.x) * (s * forward);
        }
        public Vector2 At(Scar w)
        {
            if (w.Thrust) return At(w.Part, w.Hole.x, w.Hole.y);
            if (w.Marks == 0) return At(w.Part, Parts[w.Part].Length / 2f, 0f);
            var m = w.Trace[w.Marks >> 1];
            return At(w.Part, m.x, m.y);
        }

        /// <summary>The shield seen edge on, from its lower to its upper rim.</summary>
        public Limb Board
        {
            get
            {
                var way = new Vector2(Mathf.Cos(ShieldTurn), Mathf.Sin(ShieldTurn));
                Vector2 middle = Joints[Bones.Wrist(1)] + way * 0.05f, up = new Vector2(-way.y, way.x) * ((float)Rules.ShieldHalf * Face);
                return new Limb { A = middle - up, B = middle + up };
            }
        }

        public void Stand()
        {
            Vector2 On(Bones.Spot s) => Vector2.LerpUnclamped(Joints[s.A], Joints[s.B], (float)s.U);
            for (int n = 0; n < Parts.Length; n++) Parts[n] = new Limb { A = On(Bones.Ends[n, 0]), B = On(Bones.Ends[n, 1]) };
            for (int i = 0; i < 2; i++)
            {
                Parts[6 + i * 3].B = Hands[i];
                Parts[12 + i * 3] = new Limb { A = Feet[i * 2], B = Feet[i * 2 + 1] };
            }
        }

        static Vector2 V2(double x, double y) => new Vector2((float)x, (float)y);

        public void Take(Fighter f, double since)
        {
            for (int j = 0; j < Joints.Length; j++) Joints[j] = V2(f.Joints[j].X, f.Joints[j].Y);
            for (int i = 0; i < 2; i++)
            {
                Seg hand = f.Parts[6 + i * 3], foot = f.Parts[12 + i * 3];
                Hands[i] = V2(hand.Bx, hand.By); Feet[i * 2] = V2(foot.Ax, foot.Ay); Feet[i * 2 + 1] = V2(foot.Bx, foot.By);
            }
            Hilt = V2(f.Hx, f.Hy); Angle = (float)f.A; ShieldTurn = (float)f.ShieldTurn; Raised = (float)f.Raised; X = (float)f.X; V = (float)f.V;
            Blood = f.Down ? 0f : Mathf.Clamp01((float)((f.Blood - Rules.Faint) / (1 - Rules.Faint)));
            Breath = (float)f.Breath; SwordArm = (float)f.ArmPower(f.Arm); Legs = (float)(f.Legs[0] + f.Legs[1]) / 2f;
            Down = f.Down; LeftHanded = f.Arm == 1; ShieldLost = f.ShieldLost; Stuck = f.Stuck != null && f.Stuck.Wedged && !f.Down;
            Broken = f.Broken; Cause = f.CauseOrgan;
            Array.Copy(f.Gone, Gone, Gone.Length);
            Burst = f.Burst > 0 ? V2(f.BurstX * f.Burst, f.BurstY * f.Burst) : Vector2.zero;
            var at = f.Tip(f.StuckAt);
            StuckAt = Stuck ? V2(at.X, at.Y) : Vector2.zero;

            // More wounds than there's room for? The scratches go first.
            ScarCount = 0;
            int skip = f.Wounds.Count - MostScars;
            double least = 0;
            if (skip > 0)
            {
                var sizes = new double[f.Wounds.Count];
                for (int i = 0; i < sizes.Length; i++) sizes[i] = Size(f.Wounds[i]);
                Array.Sort(sizes);
                least = sizes[skip - 1];
            }
            for (int i = 0; i < f.Wounds.Count && ScarCount < MostScars; i++)
            {
                if (skip > 0 && Size(f.Wounds[i]) <= least) { skip--; continue; }
                Take(f.Wounds[i], Scars[ScarCount++], i, since);
            }
            Stand();
        }
        static double Size(Wound w) => w.Depth + (w.Found != 0 || w.Broken ? 1 : 0);

        static void Take(Wound w, Scar to, int number, double since)
        {
            to.Part = w.Part; to.Thrust = w.Thrust; to.Broken = w.Broken; to.Found = w.Found; to.Number = number;
            to.Depth = (float)w.Depth; to.Speed = (float)w.Speed; to.Born = (float)(since + w.Time);
            to.Hole = V2(w.Hole.X, w.Hole.Y); to.Way = V2(w.Way.X, w.Way.Y);
            int all = w.Thrust ? 0 : w.Trace.Count;
            to.Marks = Mathf.Min(all, Scar.Most);
            for (int k = 0; k < to.Marks; k++)
            {
                var m = w.Trace[to.Marks < 2 ? 0 : k * (all - 1) / (to.Marks - 1)];
                to.Trace[k] = new Vector3((float)m.U, (float)m.O, (float)m.Depth);
            }
        }

        public void Blend(Figure a, Figure b, float t)
        {
            for (int j = 0; j < Joints.Length; j++) Joints[j] = Vector2.Lerp(a.Joints[j], b.Joints[j], t);
            for (int i = 0; i < 2; i++) Hands[i] = Vector2.Lerp(a.Hands[i], b.Hands[i], t);
            for (int i = 0; i < 4; i++) Feet[i] = Vector2.Lerp(a.Feet[i], b.Feet[i], t);
            Hilt = Vector2.Lerp(a.Hilt, b.Hilt, t); Angle = Turn(a.Angle, b.Angle, t); ShieldTurn = Turn(a.ShieldTurn, b.ShieldTurn, t);
            Raised = Mathf.Lerp(a.Raised, b.Raised, t); X = Mathf.Lerp(a.X, b.X, t); V = Mathf.Lerp(a.V, b.V, t);
            Blood = Mathf.Lerp(a.Blood, b.Blood, t); Breath = Mathf.Lerp(a.Breath, b.Breath, t);
            Burst = Vector2.Lerp(a.Burst, b.Burst, t);
            if (a.Stuck && b.Stuck) StuckAt = Vector2.Lerp(a.StuckAt, b.StuckAt, t);
            Stand();
        }
        static float Turn(float a, float b, float t) => a + Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad * t;
    }

    /// <summary>
    /// Everything it takes to draw and hear the fight at one moment. The host copies it out of the Match; online, the same numbers go
    /// to the joiner.
    /// </summary>
    public sealed class FleshState
    {
        /// <summary>Seconds the fighters have lived through, and how fast those go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public int Bout = 1;
        public readonly int[] Falls = new int[2];
        /// <summary>This bout: 0 while it goes on, 1 or 2 for who won it, 3 for nobody. OnTime: the clock ran out.</summary>
        public int Called;
        public bool OnTime;
        /// <summary>0: clear, 1: black, on the way to the next bout.</summary>
        public float Fade;
        public readonly Figure[] Figures = { new Figure(0), new Figure(1) };

        /// <summary>The latest things that happened: number n is at [n % Match.Kept].</summary>
        public readonly Moment[] Moments = new Moment[Match.Kept];
        public int MomentCount;

        double start;
        int startOf;

        public void Take(Match m, float pace)
        {
            if (startOf != m.Bout) { startOf = m.Bout; start = m.Time - m.Duel.Time; }
            Time = (float)m.Time; Pace = pace; Bout = m.Bout;
            Falls[0] = m.Falls[0]; Falls[1] = m.Falls[1];
            Called = !m.Ended ? 0 : m.Called < 0 ? 3 : m.Called + 1; OnTime = m.OnTime;
            // Out at the end of a bout, unless it was the last, and in at the start of the next.
            Fade = m.Ended && !m.Decided ? Mathf.Clamp01((float)(m.Since - Rules.Rest + 0.25) / 0.25f) : m.Bout > 1 ? Mathf.Clamp01(1f - (float)m.Duel.Time / 0.2f) : 0f;
            for (int i = 0; i < 2; i++) Figures[i].Take(m.Duel.Fighters[i], start);
            m.Moments.CopyTo(Moments, 0);
            MomentCount = m.MomentCount;
        }

        /// <summary>The moment `t` of the way from a to b. What doesn't move comes from b.</summary>
        public void Blend(FleshState a, FleshState b, float t)
        {
            scratch = b.Write(scratch);
            Read(scratch);
            if (a == b || t >= 1f || a.Bout != b.Bout) return;
            Time = Mathf.Lerp(a.Time, b.Time, t); Fade = Mathf.Lerp(a.Fade, b.Fade, t);
            for (int i = 0; i < 2; i++) Figures[i].Blend(a.Figures[i], b.Figures[i], t);
        }
        float[] scratch;

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;
        static int size;

        public static int Size
        {
            get
            {
                if (size == 0) { var s = new FleshState { data = new float[2048], writing = true }; s.Walk(); size = s.at; }
                return size;
            }
        }

        public float[] Write(float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            Array.Clear(into, 0, into.Length);
            data = into; at = 0; writing = true;
            Walk();
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length != Size) return false;
            data = from; at = 0; writing = false;
            Walk();
            foreach (var f in Figures) f.Stand();
            return true;
        }

        void Walk()
        {
            Pass(ref Time); Pass(ref Pace); Pass(ref Bout); Pass(ref Falls[0]); Pass(ref Falls[1]); Pass(ref Called); Pass(ref OnTime); Pass(ref Fade);
            foreach (var f in Figures) Pass(f);
            Pass(ref MomentCount);
            for (int i = 0; i < Moments.Length; i++)
            {
                ref var m = ref Moments[i];
                // Four small numbers in one.
                int all = (int)m.Kind | m.On << 3 | (m.Flag ? 16 : 0) | m.What + 2 << 5;
                Pass(ref all);
                m.Kind = (Happening)(all & 7); m.On = all >> 3 & 1; m.Flag = (all & 16) != 0; m.What = (all >> 5) - 2;
                Pass(ref m.X); Pass(ref m.Y); Pass(ref m.Force); Pass(ref m.At);
            }
        }

        void Pass(Figure f)
        {
            for (int j = 0; j < f.Joints.Length; j++) Pass(ref f.Joints[j]);
            for (int i = 0; i < 2; i++) Pass(ref f.Hands[i]);
            for (int i = 0; i < 4; i++) Pass(ref f.Feet[i]);
            Pass(ref f.Hilt); Pass(ref f.Angle); Pass(ref f.ShieldTurn); Pass(ref f.Raised); Pass(ref f.X); Pass(ref f.V);
            Pass(ref f.Blood); Pass(ref f.Breath); Pass(ref f.SwordArm); Pass(ref f.Legs); Pass(ref f.Cause); Pass(ref f.Burst); Pass(ref f.StuckAt);
            int flags = (f.Down ? 1 : 0) | (f.LeftHanded ? 2 : 0) | (f.ShieldLost ? 4 : 0) | (f.Stuck ? 8 : 0) | f.Broken << 4 | f.ScarCount << 8;
            Pass(ref flags);
            f.Down = (flags & 1) != 0; f.LeftHanded = (flags & 2) != 0; f.ShieldLost = (flags & 4) != 0; f.Stuck = (flags & 8) != 0; f.Broken = flags >> 4 & 15; f.ScarCount = Mathf.Min(flags >> 8, Figure.MostScars);
            // Five bits for each part: up to four organs and the bone.
            for (int k = 0; k < 4; k++)
            {
                int some = 0;
                for (int i = 0; i < 4; i++) some |= (f.Gone[k * 4 + i] & 15 | ((f.Gone[k * 4 + i] & Part.BoneBit) != 0 ? 16 : 0)) << i * 5;
                Pass(ref some);
                for (int i = 0; i < 4; i++) { int v = some >> i * 5; f.Gone[k * 4 + i] = v & 15 | ((v & 16) != 0 ? Part.BoneBit : 0); }
            }
            for (int i = 0; i < Figure.MostScars; i++)
            {
                if (writing && i >= f.ScarCount) { at += 4 + Scar.Most; continue; } // nothing there
                Pass(f.Scars[i]);
            }
        }

        void Pass(Scar w)
        {
            int what = w.Part | (w.Thrust ? 16 : 0) | (w.Broken ? 32 : 0) | w.Found << 6 | w.Marks << 10 | w.Number << 13;
            Pass(ref what);
            w.Part = what & 15; w.Thrust = (what & 16) != 0; w.Broken = (what & 32) != 0; w.Found = what >> 6 & 15; w.Marks = Mathf.Min(what >> 10 & 7, Scar.Most); w.Number = what >> 13;
            Pass(ref w.Depth); Pass(ref w.Speed); Pass(ref w.Born);
            if (w.Thrust)
            {
                Pass(ref w.Hole); Pass(ref w.Way);
                at += Scar.Most - 4;
                return;
            }
            // Each mark in one number: a millimetre along, two across and two deep.
            for (int k = 0; k < Scar.Most; k++)
            {
                ref var m = ref w.Trace[k];
                int all = k >= w.Marks ? 0 : Fit(m.x * 1000f, 511) | Fit(m.y * 500f + 128f, 255) << 9 | Fit(m.z * 500f + 0.49f, 127) << 17;
                Pass(ref all);
                if (!writing) m = new Vector3((all & 511) / 1000f, ((all >> 9 & 255) - 128) / 500f, (all >> 17) / 500f);
            }
        }
        static int Fit(float v, int most) => Mathf.Clamp(Mathf.RoundToInt(v), 0, most);

        void Pass(ref float v) { if (writing) data[at++] = v; else v = data[at++]; }
        void Pass(ref double v) { float f = (float)v; Pass(ref f); v = f; }
        void Pass(ref int v) { float f = v; Pass(ref f); v = Mathf.RoundToInt(f); }
        void Pass(ref bool v) { float f = v ? 1f : 0f; Pass(ref f); v = f > 0.5f; }
        void Pass(ref Vector2 v) { Pass(ref v.x); Pass(ref v.y); }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class FleshStream
    {
        const float Delay = 0.05f, Lost = 0.25f;
        readonly FleshState[] ring = new FleshState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public FleshStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new FleshState(); }

        FleshState Back(int n) => ring[(count - 1 - n) % ring.Length];
        /// <summary>The last update as it came, or null.</summary>
        public FleshState Newest => count > 0 ? Back(0) : null;

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            if (count > 1 && next.Time < Back(1).Time - 0.01f) // a new game: forget the old one
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.Time;
            }
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(FleshState into, float dt)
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
            FleshState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.Time, b.Time, clock)));
            return true;
        }
    }
}
