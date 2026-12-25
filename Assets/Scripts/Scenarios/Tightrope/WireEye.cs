using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>
    /// Where a player's camera goes: behind their own walker and above the right shoulder, so that both of them, both sticks
    /// and the drop are in the picture. It watches whoever falls. Only sums in here.
    /// </summary>
    public sealed class WireEye
    {
        public Vector3 At, Look, Up = Vector3.up;
        public float Fov = 58f;
        readonly int who;
        Vector3 foot;
        float gap, roll, side, apart;
        bool placed;

        public WireEye(int who) => this.who = who;

        static float Near(float now, float want, float speed, float dt) => Mathf.Lerp(now, want, 1f - Mathf.Exp(-speed * dt));
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>feet: where the rope is under each, or was when they fell. bodies: their middles. won: seconds since this player won, or less than 0.</summary>
        public void Update(WireState s, Vector3[] feet, Vector3[] bodies, float won, float aspect, float dt)
        {
            Walker me = s.Walkers[who], rival = s.Walkers[1 - who];
            int way = WireSim.Way(who);
            bool narrow = aspect < 1.2f;
            if (!placed) { placed = true; foot = feet[who]; gap = s.Gap; dt = 0f; }
            foot = Vector3.Lerp(foot, feet[who], 1f - Mathf.Exp(-9f * dt));
            gap = Near(gap, s.Gap, 5f, dt);
            roll = Near(roll, me.Up ? me.Lean * 0.13f : 0f, 8f, dt);
            side = Near(side, me.Up ? Mathf.Sin(me.Lean * Mathf.Deg2Rad) * 0.55f : side, 6f, dt);
            apart = Near(apart, Mathf.InverseLerp(2.5f, 8f, gap), 3f, dt);

            Vector3 Of(float x, float y, float z) => new Vector3(foot.x + x * way, foot.y + y, foot.z + z * way);
            At = Of((narrow ? 1.12f : 1.3f) + side, 2.5f, narrow ? -2.7f : -2.45f);
            Look = Of(side * 0.8f + 0.06f, 0.92f - 0.1f * apart, Mathf.Clamp(gap, 1.3f, 7f) * 0.62f + 0.3f);
            Up = new Vector3(Mathf.Sin(roll * Mathf.Deg2Rad) * way, Mathf.Cos(roll * Mathf.Deg2Rad), 0f);
            Fov = narrow ? 60f : 50f;

            if (!me.Up)
            {
                // Over the edge: down after them for a while, and then only watching.
                float t = me.Fallen, k = Smooth(t / 0.45f);
                var body = bodies[who];
                Look = Vector3.Lerp(Look, body, k);
                At += new Vector3(-(body.x - foot.x) * 0.25f, -Mathf.Min(WirePose.Fell(Mathf.Max(0f, t - 0.15f)) * 0.30f, 5.5f) + 0.5f * k, way * 1.1f * k);
                Fov = Mathf.Lerp(Fov, 44f, Smooth((t - 0.6f) / 1.6f));
            }
            else if (!rival.Up)
            {
                float k = Smooth(rival.Fallen / 0.3f) * (1f - Smooth((rival.Fallen - 1.1f) / 0.8f));
                Look = Vector3.Lerp(Look, bodies[1 - who], k * 0.5f);
            }
            if (won > 1.6f)
            {
                // Round to the front of whoever is still up there.
                float k = Smooth((won - 1.6f) / 2.6f), a = Mathf.Lerp(-19f, -152f, k) * Mathf.Deg2Rad, far = Mathf.Lerp(2.8f, 3.6f, k);
                At = Vector3.Lerp(At, Of(-Mathf.Sin(a) * far, Mathf.Lerp(2.3f, 1.25f, k), -Mathf.Cos(a) * far), Smooth((won - 1.6f) / 0.8f));
                Look = Vector3.Lerp(Look, Of(0f, 1.35f, 0f), Smooth((won - 1.6f) / 1.2f));
            }
        }
    }
}
