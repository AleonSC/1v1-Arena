using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// One step of a spring, worked out exactly, so that it moves the same however long the step is. What follows something on a
    /// spring sets off gently, takes its speed along when that something changes its mind, and never stops dead.
    /// </summary>
    public readonly struct Spring
    {
        readonly float xx, xv, vx, vv;

        /// <summary>quick: how soon it gets there, the more the sooner, in the same time as `step`. damp: 1 stops right there, less goes a little past it first.</summary>
        public Spring(float quick, float damp, float step)
        {
            quick = Mathf.Max(quick, 0.001f); damp = Mathf.Min(damp, 0.999f);
            float slows = damp * quick, turns = quick * Mathf.Sqrt(1f - damp * damp), left = Mathf.Exp(-slows * step), c = Mathf.Cos(turns * step), s = Mathf.Sin(turns * step) / turns;
            xx = left * (c + slows * s); xv = left * s;
            vx = -left * quick * quick * s; vv = left * (c - slows * s);
        }

        public void Step(ref float at, ref float speed, float to)
        {
            float off = at - to;
            at = to + xx * off + xv * speed;
            speed = vx * off + vv * speed;
        }

        public void Step(ref Vector3 at, ref Vector3 speed, Vector3 to)
        {
            Vector3 off = at - to;
            at = to + off * xx + speed * xv;
            speed = off * vx + speed * vv;
        }

        /// <summary>The same for a turn. speed: round which way, as long as it has radians.</summary>
        public void Step(ref Quaternion at, ref Vector3 speed, Quaternion to)
        {
            var off = at * Quaternion.Inverse(to);
            if (off.w < 0f) off = new Quaternion(-off.x, -off.y, -off.z, -off.w); // the short way round
            var round = new Vector3(off.x, off.y, off.z);
            float half = round.magnitude;
            round = half > 1e-5f ? round * (2f * Mathf.Atan2(half, off.w) / half) : round * 2f;
            Step(ref round, ref speed, Vector3.zero);
            float angle = round.magnitude;
            at = angle > 1e-6f ? Quaternion.AngleAxis(angle * Mathf.Rad2Deg, round / angle) * to : to;
        }
    }
}
