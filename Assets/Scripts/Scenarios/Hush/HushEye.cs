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
        public Quaternion Turn => Quaternion.LookRotation(Look.sqrMagnitude > 1e-6f ? Look : Vector3.forward, Vector3.up) * Quaternion.Euler(-Kick, 0f, Roll);

        const float Wide = 56f;
        /// <summary>How far to the side of their head the camera hangs in the carriage, and how far behind it.</summary>
        const float Beside = 0.60f, Behind = 0.27f;
        /// <summary>There's a pole by the door, 0.8 from the middle: it stays behind the camera.</summary>
        const float PoleAt = 0.70f;
        float hurry, circle = float.NaN;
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

        /// <summary>Close over their right shoulder, one more head in the crowd: near enough to see both pairs of hands.</summary>
        void Ride(HushState s, Seat me, Seat foe, float dt)
        {
            // Along the carriage, never across it: they don't change ends.
            float ahead = Mathf.Abs(Geo.Wrap(me.Yaw)) < 90f ? 1f : -1f;
            var rock = Carriage.Rock(s.Time);
            var mid = Vector2.Lerp(me.At, foe.At, 0.5f);
            var eye = new Vector3(me.At.x * 0.6f + ahead * Beside + rock.x * 0.012f, 1.66f + Mathf.Abs(Mathf.Sin(s.Time * 8.1f)) * 0.003f, ahead * Mathf.Max(ahead * me.At.y - Behind, -PoleAt));
            var aim = Geo.Up(Vector2.Lerp(mid, foe.At, 0.35f), 1.12f) + new Vector3(ahead * 0.02f, 0f, 0f) - eye;
            float k = riding ? Soft(8f, dt) : 1f;
            At = Vector3.Lerp(At, eye, k);
            Look = Vector3.Slerp(Look.normalized, aim.normalized, riding ? Soft(9f, dt) : 1f);
            Zoom = Mathf.Lerp(Zoom, 60f, k);
        }

        /// <summary>Whether somebody on the train stands so that they would fill the picture.</summary>
        public static bool InTheWay(Vector2 eye, Vector2 who) => (who - eye).magnitude < 0.44f;

        /// <summary>It's over: round whoever is on the floor, slowly.</summary>
        public void Leave(HushState s, Vector3 at, Vector3 winner, float t, float dt)
        {
            if (s.Riding)
            {
                // Up and back into the crowd, with both of them in sight: one stands there, the other seems to have dozed off.
                float mid = Mathf.Lerp(at.z, winner.z, 0.5f), side = Mathf.Sign(At.z - mid + 1e-3f); // from the end they were already at
                var spot = new Vector3(-0.74f * side, 1.72f, mid + side * (1.0f + 0.04f * t));
                At = Vector3.Lerp(At, spot, Soft(2.2f, dt)); Look = Vector3.Slerp(Look.normalized, (Vector3.Lerp(at, winner, 0.4f) + Vector3.up * 1.05f - At).normalized, Soft(3f, dt));
                Zoom = Mathf.Lerp(Zoom, 60f, Soft(2f, dt));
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
