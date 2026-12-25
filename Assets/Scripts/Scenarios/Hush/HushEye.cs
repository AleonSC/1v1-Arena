using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>One player's camera: over the shoulder on the platform, closer on the train, and round whoever lost at the end.</summary>
    public sealed class HushEye
    {
        public Vector3 At, Look;
        public float Zoom = 56f;
        /// <summary>Knocks that wear off: up, in degrees, and to the side.</summary>
        public float Kick, Roll;
        public Quaternion Turn => Quaternion.LookRotation(Look.sqrMagnitude > 1e-6f ? Look : Vector3.forward) * Quaternion.Euler(-Kick, 0f, Roll);

        const float Wide = 56f;
        /// <summary>How far to the side of their head the camera hangs in the carriage.</summary>
        const float Beside = 0.74f;
        float hurry, circle = float.NaN, shoulder = 1f, over = 1f;
        bool riding;

        static float Soft(float quick, float dt) => 1f - Mathf.Exp(-quick * dt);

        public void Update(HushState s, int who, float dt)
        {
            Kick = Mathf.Lerp(Kick, 0f, Soft(9f, dt)); Roll = Mathf.Lerp(Roll, 0f, Soft(7f, dt));
            var me = s.Seats[who];
            if (s.Riding) { Ride(s, me, s.Seats[1 - who], dt); riding = true; return; }
            riding = false;
            // Exactly where the rules shoot from: see Sight.
            Look = Geo.Way(me.Yaw, me.Pitch);
            At = Sight.Eye(me.At, me.Yaw, me.Pitch, me.Ready);
            hurry = Mathf.Lerp(hurry, me.Hurrying ? 1f : 0f, Soft(5f, dt));
            Zoom = Mathf.Lerp(Wide, 44f, me.Ready) + 6f * hurry;
        }

        /// <summary>Over whichever shoulder there is room for, so that neither a wall nor their own back hides the other one.</summary>
        void Ride(HushState s, Seat me, Seat foe, float dt)
        {
            Vector2 to = foe.At - me.At;
            float yaw = to.sqrMagnitude > 0.01f ? Geo.YawOf(to) : me.Yaw;
            Vector2 ahead = Geo.Heading(yaw), right = Geo.RightOf(yaw), back = me.At - ahead * 1.5f;
            float Space(float side) => 0.95f - Mathf.Abs((back + right * (side * Beside)).x);
            if (!riding) { shoulder = Space(1f) >= Space(-1f) - 0.2f ? 1f : -1f; over = shoulder; }
            else if (Space(shoulder) < -0.12f && Space(-shoulder) > Space(shoulder) + 0.3f) shoulder = -shoulder;
            over = Mathf.MoveTowards(over, shoulder, dt * 3.2f);
            var at = back + right * (over * Beside);
            // Between the seats and in front of those at the end of the carriage.
            at.x = Mathf.Clamp(at.x, -0.95f, 0.95f); at.y = Mathf.Clamp(at.y, -Carriage.CrowdFrom + 0.42f, Carriage.CrowdFrom - 0.42f);
            float sway = Mathf.Sin(s.Time * 1.7f) * 0.012f + Mathf.Sin(s.Time * 7.3f) * 0.004f;
            var eye = new Vector3(at.x + sway, 1.78f + Mathf.Abs(Mathf.Sin(s.Time * 8.1f)) * 0.004f, at.y);
            var aim = Geo.Up(Vector2.Lerp(me.At, foe.At, 0.75f), 1.2f) - eye;
            float k = riding ? Soft(9f, dt) : 1f;
            At = Vector3.Lerp(At, eye, k);
            Look = Vector3.Slerp(Look.normalized, aim.normalized, riding ? Soft(11f, dt) : 1f);
            Zoom = Mathf.Lerp(Zoom, me.Act == Act.Lock ? 50f : 60f, k);
        }

        /// <summary>It's over: round whoever is on the floor, slowly.</summary>
        public void Leave(HushState s, Vector3 at, Vector3 winner, float t, float dt)
        {
            if (s.Riding)
            {
                // Past whoever is on the floor, towards whoever isn't, if there's room for that.
                float side = Mathf.Sign(at.z - winner.z + 1e-3f), end = Carriage.CrowdFrom - 0.5f;
                if (end - at.z * side < 1.3f) side = -side;
                var spot = new Vector3(Mathf.Clamp(-winner.x, -0.7f, 0.7f), 1.5f + 0.05f * t, Mathf.Clamp(at.z + side * (2f + 0.12f * t), -end, end));
                At = Vector3.Lerp(At, spot, Soft(2.2f, dt)); Look = Vector3.Slerp(Look.normalized, (at + Vector3.up * 0.45f - At).normalized, Soft(4f, dt));
                Zoom = Mathf.Lerp(Zoom, 52f, Soft(2f, dt));
                return;
            }
            var from = at + Vector3.up * 1.2f;
            if (float.IsNaN(circle))
            {
                // Start where there's most room, not far from where they were looking from.
                float best = -1f, was = Geo.YawOf(Geo.Flat(At - at));
                for (int i = 0; i < 24; i++)
                {
                    float a = i * 15f, room = Mathf.Min(Station.WallHit(from, Geo.Up(Geo.Heading(a), 0f)), 3f) - Mathf.Abs(Geo.Wrap(a - was)) * 0.006f;
                    if (room > best) { best = room; circle = a; }
                }
            }
            var way = Geo.Up(Geo.Heading(circle + t * 5f), 0.32f).normalized;
            float far = Mathf.Clamp(Station.WallHit(from, way) - 0.25f, 0.5f, 2.9f);
            At = Vector3.Lerp(At, from + way * far, Soft(2.4f, dt));
            Look = Vector3.Slerp(Look.normalized, (at + Vector3.up * 0.7f - At).normalized, Soft(4f, dt));
            Zoom = Mathf.Lerp(Zoom, 50f, Soft(2f, dt));
        }
    }
}
