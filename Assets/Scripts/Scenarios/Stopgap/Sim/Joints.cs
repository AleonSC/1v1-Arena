using UnityEngine;

namespace Gap.Sim
{
    /// <summary>A strip of tape: keeps two things the way they were to each other, until it is asked for too much.</summary>
    public sealed class Weld : Joint
    {
        const float Hertz = 14f, Calm = 1.2f;
        /// <summary>What it stands, in newtons and newton metres.</summary>
        public float Tug = 6000f, Wrench = 1500f;
        /// <summary>How near it is to giving up: 1 is where it rips.</summary>
        public float Strain;
        /// <summary>Where it sits, as each of the two sees it.</summary>
        public Vector3 OwnA, OwnB;
        /// <summary>Which way the seam faces, as A sees it.</summary>
        public Vector3 Out;
        Quaternion between;
        Vector3 ra, rb, apart, push, twist;
        Quaternion askew;
        Give give, turn;
        Spring spring;

        public Weld(Body a, Body b, Vector3 at, Vector3 normal = default)
        {
            Out = Geo.Back(a.Face) * normal;
            A = a; B = b;
            OwnA = a.Own(at);
            OwnB = b.Own(at);
            between = Geo.Back(a.Face) * b.Face;
        }
        public Vector3 At => A.Out(OwnA);

        internal override void Ready(float h)
        {
            ra = A.Face * OwnA;
            rb = B.Face * OwnB;
            apart = B.At + rb - A.At - ra;
            askew = B.Face * Geo.Back(A.Face * between);
            give = Give.At(A.Light, A.Ease, ra) + Give.At(B.Light, B.Ease, rb);
            turn = A.Ease + B.Ease;
            spring = new Spring(Hertz, Calm, h);
        }
        internal override void Warm()
        {
            A.Pull(push, ra); B.Push(push, rb);
            A.Spin -= A.Ease * twist; B.Spin += B.Ease * twist;
        }
        internal override void Solve(bool lean, float h)
        {
            // How far B has turned from where A wants it.
            var off = Bow(B.Swung * askew * Geo.Back(A.Swung));
            var t = turn.Solve(B.Spin - A.Spin + off * spring.Rate) * -spring.Hold - twist * spring.Leak;
            twist += t;
            A.Spin -= A.Ease * t; B.Spin += B.Ease * t;

            var gap = apart + B.Drift(rb) - A.Drift(ra);
            var speed = B.Going + Vector3.Cross(B.Spin, rb) - A.Going - Vector3.Cross(A.Spin, ra);
            var p = give.Solve(speed + gap * spring.Rate) * -spring.Hold - push * spring.Leak;
            push += p;
            A.Pull(p, ra); B.Push(p, rb);
        }
        internal override bool Done(float h)
        {
            float now = Mathf.Max(push.magnitude / h / Tug, twist.magnitude / h / Wrench);
            Strain += (now - Strain) * 0.35f; // a jerk stretches it, a lasting pull rips it
            return Strain < 1f;
        }

        /// <summary>A small turn as an arrow along its axis, as long as the angle.</summary>
        internal static Vector3 Bow(Quaternion q)
        {
            var v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            if (s < 1e-6f) return v * (q.w < 0f ? -2f : 2f);
            return v * (2f * Mathf.Atan2(q.w < 0f ? -s : s, Mathf.Abs(q.w)) / s);
        }
    }

    /// <summary>
    /// Two hands on something. They pull it to where the holder wants it and turn it the way they want it, but only as hard as
    /// arms can: the far end of a log stays on the ground. What the thing pulls back with, the holder feels.
    /// </summary>
    public sealed class Hands : Joint
    {
        const float Hertz = 5f, Calm = 1f, TurnHertz = 3.5f;
        public float Strength = 850f, Twist = 750f;
        /// <summary>Where it is held, as the thing sees it; where that should be, from the holder's middle; and which way it should face.</summary>
        public Vector3 Own, Want;
        public Quaternion Facing = Quaternion.identity;
        Vector3 rb, apart, push, twist;
        Quaternion askew;
        Give give;
        Spring spring, turning;

        public Vector3 Grip => B.Out(Own);
        /// <summary>How far it is from where they want it.</summary>
        public float Lag => (Grip - A.At - Want).magnitude;
        public float Load(float dt) => push.magnitude / dt * World.Steps;

        internal override void Ready(float h)
        {
            rb = B.Face * Own;
            apart = B.At + rb - A.At - Want;
            askew = B.Face * Geo.Back(Facing);
            give = Give.At(A.Light + B.Light, B.Ease, rb);
            spring = new Spring(Hertz, Calm, h);
            turning = new Spring(TurnHertz, Calm, h);
        }
        internal override void Warm()
        {
            A.Going -= push * A.Light;
            B.Push(push, rb);
            B.Spin += B.Ease * twist;
        }
        internal override void Solve(bool lean, float h)
        {
            var off = Weld.Bow(B.Swung * askew);
            var was = twist;
            twist = Geo.Limit(twist + B.Ease.Solve(B.Spin + off * turning.Rate) * -turning.Hold - twist * turning.Leak, Twist * h);
            B.Spin += B.Ease * (twist - was);

            var gap = apart + B.Drift(rb) - A.Moved;
            var speed = B.Going + Vector3.Cross(B.Spin, rb) - A.Going;
            was = push;
            push = Geo.Limit(push + give.Solve(speed + gap * spring.Rate) * -spring.Hold - push * spring.Leak, Strength * h);
            var p = push - was;
            A.Going -= p * A.Light;
            B.Push(p, rb);
        }
    }

    /// <summary>
    /// Legs: they keep somebody standing at the right height over whatever is under their feet, and walk. Their weight, and
    /// some of the walking, bears on that. B: what they stand on, or nothing.
    /// </summary>
    public sealed class Legs : Joint
    {
        const float Hertz = 6f, Calm = 1f, Strongest = 5200f;
        /// <summary>How much of a step pushes the ground back. All of it would send every plank flying from under people's feet.</summary>
        const float Kick = 0.3f;
        /// <summary>Where the feet are, how much higher than that they should be, and which way the ground pushes.</summary>
        public Vector3 Foot, Normal = Vector3.up;
        public float Sunk;
        public bool Down;
        /// <summary>How fast and how hard they walk.</summary>
        public Vector3 Go;
        public float Effort;
        /// <summary>What they carry, in newtons.</summary>
        public float Bears;
        Vector3 rb, step;
        float push, heft, leak, lift;

        internal override void Ready(float h)
        {
            if (B == null || !Down) { push = 0f; return; }
            rb = Foot - B.At;
            var x = Vector3.Cross(rb, Normal);
            // As stiff as it takes to carry the person, however light the thing they stand on.
            float w = 2f * Mathf.PI * Hertz, stiff = A.Mass * w * w, damp = 2f * A.Mass * Calm * w;
            leak = 1f / (h * (damp + h * stiff));
            lift = h * stiff * leak;
            heft = 1f / (A.Light + B.Light + Vector3.Dot(x, B.Ease * x) + leak);
        }
        internal override void Warm()
        {
            if (B != null && Down)
            {
                A.Going += Normal * (push * A.Light);
                B.Pull(Normal * push, rb);
                A.Going += step * A.Light;
                B.Pull(step * Kick, rb);
            }
            else step = Vector3.zero;
        }
        internal override void Solve(bool lean, float h)
        {
            var under = B != null && Down ? B.Going + Vector3.Cross(B.Spin, rb) : Vector3.zero;
            if (B != null && Down)
            {
                float gap = -Sunk + Vector3.Dot(Normal, A.Moved - B.Drift(rb)), speed = Vector3.Dot(Normal, A.Going - under);
                float was = push;
                push = Mathf.Clamp(push - heft * (speed + gap * lift + leak * push), 0f, Strongest * h);
                A.Going += Normal * ((push - was) * A.Light);
                B.Pull(Normal * (push - was), rb);
                under = B.Going + Vector3.Cross(B.Spin, rb);
            }
            // Walking: as fast as wanted over the ground, as hard as the feet can.
            var off = under + Go - A.Going;
            off.y = 0f;
            float ease = A.Light + (B != null && Down ? Kick * B.Light : 0f);
            var old = step;
            step = Geo.Limit(step + off / ease, Effort * h);
            var p = step - old;
            A.Going += p * A.Light;
            if (B != null && Down) B.Pull(p * Kick, rb);
        }
        internal override bool Done(float h)
        {
            Bears = push / h;
            return true;
        }
    }
}
