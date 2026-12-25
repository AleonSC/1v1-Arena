using UnityEngine;

namespace Fold.Sim
{
    /// <summary>What the air does around one spot: how it moves there, and how that changes along x, y and z.</summary>
    public struct Air
    {
        public Vector3 Move, X, Y, Z;
        public Vector3 At(Vector3 off) => Move + X * off.x + Y * off.y + Z * off.z;
    }

    /// <summary>A plane in the air: where it is, how it moves and turns. Metres and seconds on screen (see Rules.Big).</summary>
    public struct Body
    {
        public Vector3 At, Vel;
        public Quaternion Turn;
        /// <summary>Radians a second, about the plane's own axes.</summary>
        public Vector3 Spin;
        /// <summary>0 to 1: how crumpled it is from flying into things.</summary>
        public float Bent;

        public Vector3 Ahead => Turn * Vector3.forward;
        public Vector3 Over => Turn * Vector3.up;
    }

    /// <summary>
    /// The sums. Every plate of the plane meets the air at its own speed and angle: that of the plane, of its turning, and of the
    /// wind right there. It gets lift and drag for it, at its own spot, and those move and turn the plane. Gliding, stalling,
    /// diving, swaying, tumbling and being tipped over by a gust all come out of that; none of them is written down anywhere.
    /// </summary>
    public static class Flight
    {
        /// <summary>One step of so many seconds, in the plane's own time. The faster it goes, the smaller the bits it is cut into.</summary>
        public static void Step(ref Body b, Craft c, in Air air, float dt)
        {
            float fast = (b.Vel - air.Move).magnitude / Rules.Big + b.Spin.magnitude * 0.1f;
            int bits = Mathf.Clamp(1 + (int)(fast * dt * (c.Mass < 0.004f ? 112f : 64f)), Mathf.CeilToInt(dt * 319f), 32);
            for (int i = 0; i < bits; i++) Bit(ref b, c, air, dt / bits);
        }

        static void Bit(ref Body b, Craft c, in Air air, float dt)
        {
            var back = Quaternion.Inverse(b.Turn);
            Vector3 force = Vector3.zero, twist = Vector3.zero;
            for (int i = 0; i < c.Plates.Length; i++)
            {
                ref var p = ref c.Plates[i];
                // The air is felt three quarters of the way along a plate, and pushes a quarter of the way along it.
                Vector3 feel = p.At - new Vector3(0f, 0f, p.Chord * 0.5f);
                Vector3 there = b.Turn * feel;
                Vector3 meets = back * ((b.Vel - air.At(there * Rules.Big)) / Rules.Big) + Vector3.Cross(b.Spin, feel);
                Vector3 push = Push(c, p, meets, b.Bent, out Vector3 at, out float nose);
                force += push;
                twist += Vector3.Cross(at, push);
                twist.x -= nose;
            }
            // Round and round costs a little more than the plates alone say.
            float fast = (b.Vel - air.Move).magnitude / Rules.Big, damp = Rules.AirWeight * fast * c.Area;
            twist -= Vector3.Scale(b.Spin, new Vector3(damp * c.Root * c.Root * 0.055f, damp * c.Root * c.Root * 0.02f, damp * c.Span * c.Span * 0.012f));

            // Air that stands still can slow a plane down, but never drive it. The sums above forget that when it tumbles very fast.
            float gives = Vector3.Dot(force, back * ((b.Vel - air.Move) / Rules.Big)) + Vector3.Dot(twist, b.Spin), spin2 = b.Spin.sqrMagnitude;
            float most = -0.02f * Rules.AirWeight * c.Area * c.Root * c.Root * c.Root * spin2 * Mathf.Sqrt(spin2);
            if (gives > most && spin2 > 1f) twist -= b.Spin * ((gives - most) / spin2);

            Vector3 spun = Vector3.Scale(c.Inertia, b.Spin);
            twist -= Vector3.Cross(b.Spin, spun);
            b.Spin += new Vector3(twist.x / c.Inertia.x, twist.y / c.Inertia.y, twist.z / c.Inertia.z) * dt;
            b.Spin = Vector3.ClampMagnitude(b.Spin, 40f);
            // Half of the turn, the push, and the other half: pushed the way it pointed before, it would gain speed out of nothing.
            float angle = b.Spin.magnitude * dt * 0.5f;
            Vector3 axis = b.Spin.normalized * Mathf.Sin(angle * 0.5f);
            var half = new Quaternion(axis.x, axis.y, axis.z, Mathf.Cos(angle * 0.5f));
            b.Turn = b.Turn * half;
            b.Vel += (b.Turn * force / c.Mass + Vector3.down * Rules.Gravity) * (Rules.Big * dt);
            b.At += b.Vel * dt;
            b.Turn = b.Turn * half;
            float k = 1f / Mathf.Sqrt(b.Turn.x * b.Turn.x + b.Turn.y * b.Turn.y + b.Turn.z * b.Turn.z + b.Turn.w * b.Turn.w);
            b.Turn = new Quaternion(b.Turn.x * k, b.Turn.y * k, b.Turn.z * k, b.Turn.w * k);
        }

        /// <summary>
        /// The force on one plate, in newtons, that moves through the air like this. at: where it pushes. nose: how much a bent
        /// edge lifts the nose on top of that.
        /// </summary>
        static Vector3 Push(Craft c, in Plate p, Vector3 meets, float bent, out Vector3 at, out float nose)
        {
            nose = 0f;
            at = p.At;
            // Along the plate, towards its lifting side, and what is left goes sideways along its edge and does nothing.
            float up = Vector3.Dot(meets, p.Up), along = meets.z, speed2 = up * up + along * along;
            if (speed2 < 1e-6f) return Vector3.zero;
            float speed = Mathf.Sqrt(speed2), angle = Mathf.Atan2(-up, Mathf.Abs(along)), press = 0.5f * Rules.AirWeight * speed2 * p.Area;
            bool backwards = along < 0f;
            float flap = backwards ? 0f : p.Flap, slope = p.Wing ? c.Lift : 2.2f, stall = p.Wing ? c.Stall : 0.35f;

            // While the air follows the plate; and once it doesn't, when it is just a board held into the wind.
            float eff = angle - 0.42f * flap, sin = Mathf.Sin(angle), size = Mathf.Abs(sin);
            float follows = slope * eff * (1f - 0.55f * bent), costs = c.Drag + 0.16f * bent + (p.Wing ? c.Cost : 0.3f) * follows * follows;
            float board = 1.9f * sin / (0.56f + 0.44f * size) - 0.25f * flap;
            float gone = Mathf.Clamp01((Mathf.Abs(eff) - stall) / 0.14f);
            gone = gone * gone * (3f - 2f * gone);
            float lift = Mathf.Lerp(follows, board * Mathf.Cos(angle), gone), drag = Mathf.Lerp(costs, c.Drag + Mathf.Abs(board * sin), gone);

            // Lift is square to the way the air comes, drag along it.
            Vector3 way = (Vector3.forward * along + p.Up * up) / speed, over = (p.Up * Mathf.Abs(along) - Vector3.forward * (up * (backwards ? -1f : 1f))) / speed;
            Vector3 f = over * (lift * press) - way * (drag * press);

            float to = backwards ? Mathf.Lerp(0.5f, 0.25f, gone) : Mathf.Lerp(0f, 0.25f, gone);
            at.z -= p.Chord * to;
            if (p.Wing) nose = 0.52f * flap * (1f - 0.6f * gone) * press * p.Chord * (backwards ? 0f : 1f);
            return f;
        }
    }
}
