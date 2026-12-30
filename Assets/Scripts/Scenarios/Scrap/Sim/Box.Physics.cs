using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>
    /// Two rigid bodies, the box they are in, and everything they touch it and each other with. Every contact is found anew in each
    /// step, then all of them are solved together, going over them again and again: what presses can only push, what rubs can't rub
    /// harder than its grip times that, and what drives can't pull harder than its motor.
    /// </summary>
    public sealed partial class Box
    {
        struct Contact
        {
            public Robot A, B; // B: what is pushed back, or null for the box itself
            public Vector3 At, N, T1, T2;
            public float InvN, Inv1, Inv2, Push, Rub1, Rub2, Aim, Grip1, Grip2, Aim1, Aim2, Most1, Most2;
            /// <summary>How the two rubs share one grip: both together, or each its own (rollers).</summary>
            public bool Own;
        }

        readonly Contact[] contacts = new Contact[220];
        readonly Pad[] pads = new Pad[2];
        int count;

        void Physics(float h)
        {
            count = 0;
            for (int p = 0; p < 2; p++)
            {
                var r = Robots[p];
                r.Prepare();
                r.Vel.y -= Rules.Gravity * h;
                Gyro(r, h);
                Work(p, h);
            }
            for (int p = 0; p < 2; p++) { Ground(p, h); Walls(p, h); }
            Meet(h);
            for (int n = 0; n < 10; n++)
            {
                for (int i = 0; i < count; i++) Solve(ref contacts[i], h);
                for (int p = 0; p < 2; p++) if (Robots[p].Biting) Hold(p, h);
            }
            for (int p = 0; p < 2; p++)
            {
                var r = Robots[p];
                r.At += r.Vel * h;
                Quaternion q = r.Turn, w = new Quaternion(r.Spin.x * h * 0.5f, r.Spin.y * h * 0.5f, r.Spin.z * h * 0.5f, 0f), d = w * q;
                q.x += d.x; q.y += d.y; q.z += d.z; q.w += d.w;
                float one = 1f / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
                r.Turn = new Quaternion(q.x * one, q.y * one, q.z * one, q.w * one);
            }
        }

        public static Vector3 WeaponAxis(Robot r) => r.Spec.Axis.y > 0.5f ? r.Ay : r.Build.Weapon == Weapon.Flipper ? -r.Ax : r.Ax;

        /// <summary>A fast weapon doesn't want to be turned over: whoever steers with one leans, as the real ones do. In two half steps, or a heavy one would shake itself apart.</summary>
        static void Gyro(Robot r, float h)
        {
            if (!r.Spec.Weapon.Spins || r.Rate == 0f || !r.Armed) return;
            Vector3 l = WeaponAxis(r) * (r.Spec.WeaponInertia * r.Rate);
            Vector3 half = r.Spin + r.Twist(Vector3.Cross(l, r.Spin)) * (h * 0.5f);
            r.Spin += r.Twist(Vector3.Cross(l, half)) * h;
        }

        // ---------------------------------------------------------------- finding contacts

        void Touch(Robot a, Robot b, Vector3 at, Vector3 n, float deep, float grip, float bounce, float h, Vector3 along = default, float aim1 = 0f, float aim2 = 0f, float grip2 = -1f, float most1 = float.MaxValue, float most2 = float.MaxValue, bool own = false)
        {
            if (count == contacts.Length) return;
            ref var c = ref contacts[count++];
            c = default;
            c.A = a; c.B = b; c.At = at; c.N = n;
            Vector3 speed = a.VelAt(at) - (b != null ? b.VelAt(at) : Vector3.zero);
            if (along == default)
            {
                along = speed - n * Vector3.Dot(speed, n);
                if (along.sqrMagnitude < 1e-6f) along = Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.Cross(n, Vector3.up);
            }
            c.T1 = (along - n * Vector3.Dot(along, n)).normalized; c.T2 = Vector3.Cross(n, c.T1);
            float Of(Vector3 way) => 1f / (a.Give(at, way) + (b != null ? b.Give(at, way) : 0f));
            c.InvN = Of(n); c.Inv1 = Of(c.T1); c.Inv2 = Of(c.T2);
            float into = -Vector3.Dot(speed, n);
            // Out of each other again, but not in a jump; and back a little, if it was hard.
            c.Aim = Mathf.Max(Mathf.Min(1.2f, Mathf.Max(0f, deep - 0.003f) * 0.2f / h), into > 0.8f ? into * bounce : 0f);
            if (deep < 0f) c.Aim = deep / h; // not there yet: it may come this close
            c.Grip1 = grip; c.Grip2 = grip2 < 0f ? grip : grip2;
            c.Aim1 = aim1; c.Aim2 = aim2; c.Most1 = most1; c.Most2 = most2; c.Own = own;
        }

        static void Solve(ref Contact c, float h)
        {
            Vector3 speed = c.A.VelAt(c.At);
            if (c.B != null) speed -= c.B.VelAt(c.At);
            float was = c.Push;
            c.Push = Mathf.Max(0f, was + (c.Aim - Vector3.Dot(speed, c.N)) * c.InvN);
            Vector3 push = c.N * (c.Push - was);
            float most1 = Mathf.Min(c.Push * c.Grip1, c.Most1), most2 = Mathf.Min(c.Push * c.Grip2, c.Most2);
            float r1 = c.Rub1, r2 = c.Rub2;
            c.Rub1 = Mathf.Clamp(r1 + (c.Aim1 - Vector3.Dot(speed, c.T1)) * c.Inv1, -most1, most1);
            c.Rub2 = Mathf.Clamp(r2 + (c.Aim2 - Vector3.Dot(speed, c.T2)) * c.Inv2, -most2, most2);
            if (!c.Own)
            {
                // One grip for both ways: a wheel that spins or skids doesn't hold sideways either.
                float all = Mathf.Max(c.Grip1, c.Grip2) * c.Push, much = Mathf.Sqrt(c.Rub1 * c.Rub1 + c.Rub2 * c.Rub2);
                if (much > all && much > 0f) { c.Rub1 *= all / much; c.Rub2 *= all / much; }
            }
            push += c.T1 * (c.Rub1 - r1) + c.T2 * (c.Rub2 - r2);
            c.A.Push(push, c.At);
            if (c.B != null) c.B.Push(-push, c.At);
        }

        /// <summary>How high the floor is here, and which way it pushes: near the open pit, that may be sideways.</summary>
        bool Floor(Vector3 p, float near, out Vector3 n, out float deep)
        {
            n = Vector3.up; deep = -p.y;
            if (deep < -near) return false;
            if (!PitOpen) return true;
            float dx = Mathf.Abs(p.x) - Rules.PitHalf, dz = Mathf.Abs(p.z) - Rules.PitHalf, d = Mathf.Max(dx, dz);
            if (d < 0f) { deep = -Rules.PitDeep - p.y; return deep > -near; }
            if (d >= deep) return true;
            // Under the floor and right beside the hole: that's its wall.
            n = dx > dz ? new Vector3(-Mathf.Sign(p.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(p.z));
            deep = d;
            return true;
        }

        void Ground(int who, float h)
        {
            var r = Robots[who];
            var s = r.Spec;
            var d = s.Drive;
            var kind = r.Build.Drive;
            ref var pad = ref pads[who];
            Vector3 up = Vector3.up, ahead = new Vector3(r.Az.x, 0f, r.Az.z);
            if (ahead.sqrMagnitude < 0.04f) ahead = r.Ay.y > 0f ? new Vector3(-r.Ay.x, 0f, -r.Ay.z) : new Vector3(r.Ay.x, 0f, r.Ay.z);
            ahead.Normalize();
            Vector3 right = Vector3.Cross(up, ahead);
            bool upside = r.Ay.y < 0f;
            // Upside down, left is right.
            float turn = pad.Turn * (upside ? -1f : 1f), whirl = kind == Drive.Tracks ? 1.7f : kind == Drive.Legs ? 1.25f : 2.3f;
            float go = pad.Go * s.TopSpeed, side = pad.Side * s.TopSpeed * 0.75f;
            int standing = 0, live = 0;
            for (int i = 0; i < d.Feet; i++) if (r.Feet[i] > 0f) live++;

            for (int i = 0; i < d.Feet; i++)
            {
                if (r.Feet[i] <= 0f) continue;
                Vector3 at = r.World(s.Feet[i]);
                if (kind == Drive.Legs || kind == Drive.Hover) at -= r.Ay * d.Radius;
                else
                {
                    Vector3 down = r.Ax * r.Ax.y - up; // straight down, but in the plane of the wheel
                    if (down.sqrMagnitude < 0.05f) continue; // flat on its side
                    at += down.normalized * d.Radius;
                }
                if (!Floor(at, 0.006f, out var n, out float deep)) continue;
                standing++;
                int half = i & 1;
                float power = r.Side(half), most = s.Thrust / d.Feet * h * power;
                if (n.y < 0.5f) { Touch(r, null, at, n, deep, 0.4f, 0f, h); continue; }
                if (kind == Drive.Magnets && r.Ay.y > 0.5f && deep > -0.004f) r.Push(new Vector3(0f, -Rules.Magnet / d.Feet * h, 0f), at);
                float drive = go + (half == 0 ? turn : -turn) * whirl;
                switch (kind)
                {
                    case Drive.Hover:
                        Touch(r, null, at, n, deep, d.Grip, 0.05f, h);
                        break;
                    case Drive.Legs:
                        // Each foot goes where its part of the body should.
                        Vector3 arm = at - r.At;
                        Vector3 want = ahead * go + right * side + Vector3.Cross(up * (pad.Turn * 2.6f), arm);
                        Touch(r, null, at, n, deep, d.Grip, 0f, h, ahead, power > 0f ? Vector3.Dot(want, ahead) : 0f, power > 0f ? Vector3.Dot(want, right) : 0f, -1f, Mathf.Max(most * 2f, 0.4f * h * 300f), Mathf.Max(most * 2f, 0.4f * h * 300f));
                        break;
                    case Drive.Mecanum:
                        // Rollers at 45 degrees: a wheel only grips along them, and four of those make any direction.
                        bool cross = (i & 1) == (i >> 1 & 1) ^ upside;
                        Vector3 roll = (ahead + (cross ? right : -right)).normalized;
                        float spin = go + (cross ? side : -side) + (half == 0 ? turn : -turn) * whirl * 1.35f;
                        Touch(r, null, at, n, deep, power > 0f ? d.Grip : 0.25f, 0f, h, roll, power > 0f ? spin * 0.7071f : 0f, 0f, 0.05f, power > 0f ? most * 1.2f : float.MaxValue, float.MaxValue, true);
                        break;
                    default:
                        // A wheel without a motor still rolls, but its gears drag.
                        Touch(r, null, at, n, deep, d.Grip, 0.05f, h, ahead, power > 0f ? drive : 0f, 0f, d.Grip * (d.Feet > 2 ? 0.55f : 0.9f), power > 0f ? most * (d.Feet / (float)live) : 60f * h);
                        break;
                }
            }
            // Four wheels that all slide by nature need something to keep them straight: a gyro on the brain, as in the real ones.
            if (kind == Drive.Mecanum && standing > 2 && r.Powered) r.Spin += r.Ay * (Mathf.Clamp((turn * 5f - Vector3.Dot(r.Spin, r.Ay)) * 8f, -22f, 22f) * (r.Side(0) + r.Side(1)) * 0.5f * h);
            if (kind == Drive.Hover)
            {
                if (r.Ay.y < 0.6f || live < 3) standing = 0;
                float lift = r.Powered && standing > 1 ? (r.Side(0) + r.Side(1)) * 0.5f : 0f;
                if (lift > 0f)
                {
                    // Fans: they push it along, and it takes a while to stop.
                    Vector3 want = ahead * go + right * side, gap = want - new Vector3(r.Vel.x, 0f, r.Vel.z);
                    float calm = Mathf.Abs(pad.Go) + Mathf.Abs(pad.Side) > 0.05f ? 1f : 0.35f;
                    r.Vel += Vector3.ClampMagnitude(gap * (4f * s.Mass), s.Thrust * lift * calm) * (h * r.InvMass);
                    r.Spin += r.Ay * (Mathf.Clamp((pad.Turn * 4.6f - Vector3.Dot(r.Spin, r.Ay)) * 9f, -26f, 26f) * lift * h);
                }
            }
            r.Standing = standing;
            if (standing > 0)
            {
                float speed = Vector3.Dot(r.Vel, ahead), round = Vector3.Dot(r.Spin, up) * s.Half(0) * (upside ? -1f : 1f);
                bool slips = kind != Drive.Legs && Mathf.Abs(pad.Go) + Mathf.Abs(pad.Turn) > 0.1f;
                r.RollLeft = Mathf.Repeat(r.RollLeft + h * (slips && r.Side(0) > 0f ? Mathf.Lerp(speed + round, go + turn * whirl, 0.35f) : speed + round), 1000f);
                r.RollRight = Mathf.Repeat(r.RollRight + h * (slips && r.Side(1) > 0f ? Mathf.Lerp(speed - round, go - turn * whirl, 0.35f) : speed - round), 1000f);
                r.RollSide = Mathf.Repeat(r.RollSide + h * Vector3.Dot(r.Vel, right), 1000f);
            }

            // The hull itself, and what sticks out.
            float worst = 0f;
            Vector3 where = default;
            for (int i = 0; i < s.Points.Length; i++)
            {
                if (i >= s.Solid && !r.Armed && r.Build.Extra != Extra.Forks && d.Feet > 2) break;
                Vector3 at = r.World(s.Points[i]);
                if (at.y > 0.004f || !Floor(at, 0.004f, out var n, out float deep)) continue;
                float into = -Vector3.Dot(r.VelAt(at), n);
                if (into > worst) { worst = into; where = at; }
                Touch(r, null, at, n, deep, i >= s.Solid && r.Ay.y > 0.7f ? 0.10f : Rules.FloorGrip, 0.12f, h);
            }
            if (worst > 2.4f && bumped <= 0f)
            {
                bumped = 0.12f;
                float e = 0.5f * worst * worst * s.Mass * 0.5f;
                Tell(Happening.Bump, who, 2, where, Vector3.up, e);
                int since = Moments.Count;
                float before = r.Frame;
                Shake(who, e * 110f); // nothing inside likes being dropped
                Bend(who, e * 5f);
                if (r.Thrown && worst > Rules.FallFrom) Blow(who, where, Vector3.up, Mathf.Min(0.15f, worst * Rules.BlowFall), since, before);
                r.Thrown = false;
            }
            else if (r.Thrown && standing > 1 && Mathf.Abs(r.Vel.y) < 0.3f) r.Thrown = false; // down again, softly
        }

        void Walls(int who, float h)
        {
            var r = Robots[who];
            var s = r.Spec;
            float edge = Rules.Half;
            if (Mathf.Abs(r.At.x) < edge - s.Reach && Mathf.Abs(r.At.z) < edge - s.Reach) return;
            float worst = 0f;
            Vector3 where = default, way = default;
            for (int i = 0; i < s.Points.Length; i++)
            {
                Vector3 at = r.World(s.Points[i]);
                for (int axis = 0; axis < 2; axis++)
                {
                    float v = axis == 0 ? at.x : at.z, deep = Mathf.Abs(v) - edge;
                    if (deep < 0f) continue;
                    Vector3 n = axis == 0 ? new Vector3(-Mathf.Sign(v), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(v));
                    float into = -Vector3.Dot(r.VelAt(at), n);
                    if (into > worst) { worst = into; where = at; way = n; }
                    Touch(r, null, at, n, deep, 0.3f, Rules.WallBounce, h);
                }
            }
            if (worst < 2.2f || bumped > 0f) return;
            bumped = 0.12f;
            float e = 0.5f * worst * worst / r.Give(where, way);
            Tell(Happening.Bump, who, 1, where, way, e);
            Hurt(who, r.Local(where), r.In(way), e * 1.2f, 0f, true);
        }

        /// <summary>Hull against hull: every point of one that is inside the other is pushed out the shortest way. That's how a wedge gets under somebody.</summary>
        void Meet(float h)
        {
            Robot a = Robots[0], b = Robots[1];
            float near = a.Spec.Reach + b.Spec.Reach;
            if ((a.At - b.At).sqrMagnitude > near * near) return;
            for (int p = 0; p < 2; p++)
            {
                Robot r = Robots[p], o = Robots[1 - p];
                float worst = 0f;
                int spot = -1, face = 0;
                Vector3 where = default, way = default;
                for (int i = 0; i < r.Spec.Points.Length; i++)
                {
                    if (i >= r.Spec.Solid && !r.Armed && r.Build.Extra != Extra.Forks) break;
                    Vector3 at = r.World(r.Spec.Points[i]), q = o.Local(at);
                    float deep = o.Spec.Depth(q, out int f);
                    if (deep < 0f || deep > 0.25f) continue;
                    // A thin lip under their belly lifts, it doesn't get pushed down through the floor.
                    Vector3 n = o.Out(o.Spec.Normals[f]);
                    float into = -Vector3.Dot(r.VelAt(at) - o.VelAt(at), n);
                    touched = 0.25f;
                    if (into > worst) { worst = into; where = at; way = n; spot = i; face = f; }
                    Touch(r, o, at, n, deep, f == (int)Face.Front && o.Spec.Shape.SlopeTop > 0.3f ? 0.12f : 0.3f, 0.12f, h);
                }
                if (spot < 0 || worst < 1.1f || bumped > 0f) continue;
                bumped = 0.16f;
                float e = 0.5f * worst * worst / (r.Give(where, way) + o.Give(where, way));
                bool spike = r.Build.Weapon == Weapon.Ram && r.Armed && spot >= r.Spec.Solid, hard = o.Build.Weapon == Weapon.Ram && o.Armed && face == (int)Face.Front;
                Tell(Happening.Bump, p, 0, where, -way, e * (spike ? 3f : 1f));
                int since = Moments.Count;
                float before = o.Frame;
                // A point goes in where a flat plate only knocks.
                Hurt(1 - p, o.Local(where), o.In(-way), e * (spike ? r.Spec.Power : hard ? 0.3f : 1.3f), spike ? 0.4f : 0f, !spike);
                Hurt(p, r.Local(where), r.In(way), e * (hard ? o.Spec.Power * 0.8f : spike ? 0.2f : 1.3f), 0f, !hard);
                if (!spike || worst < Rules.RamFrom || r.Wait > 0f || Vector3.Dot(r.Vel, -way) < 1f) continue; // it's the one with the ram who has to do the running
                r.Wait = Rules.RamWait;
                // A good run at them sends them off, and stops the one who made it.
                Vector3 off = new Vector3(-way.x, 0.25f, -way.z) * (worst * 0.45f * o.Spec.Mass);
                o.Push(off, where); r.Push(-off * 0.6f, r.At);
                Blow(1 - p, where, -way, Mathf.Min(0.2f, worst * Rules.BlowRam), since, before);
            }
        }

        /// <summary>The jaws of a crusher have hold of the other one: that spot of them stays where the jaws are, as long as those are strong enough.</summary>
        void Hold(int p, float h)
        {
            Robot r = Robots[p], o = Robots[1 - p];
            Vector3 jaws = r.World(Jaws(r)), spot = o.World(r.Bite), gap = Vector3.ClampMagnitude(jaws - spot, 0.2f);
            Vector3 speed = o.VelAt(spot) - r.VelAt(spot), want = gap * (0.12f / h) - speed;
            float much = want.magnitude;
            if (much < 1e-5f) return;
            Vector3 way = want / much;
            float most = 5200f * h * 0.25f;
            Vector3 push = way * Mathf.Min(most, much / (r.Give(spot, way) + o.Give(spot, way)));
            o.Push(push, spot); r.Push(-push, spot);
        }
    }
}
