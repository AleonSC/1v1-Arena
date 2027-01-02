using Fair.Sim;
using UnityEngine;

namespace Fair
{
    /// <summary>Where the picture is taken from.</summary>
    public sealed partial class FairShow
    {
        readonly Vector3[] lookedFrom = new Vector3[3];
        readonly Quaternion[] lookedTo = { Quaternion.identity, Quaternion.identity, Quaternion.identity };
        readonly float[] zoomed = { 38f, 38f, 38f };

        /// <summary>whose: 0, 1, or -1 for the one they share at the booth. wide: width / height.</summary>
        public Seen Look(int whose, float wide, float dt)
        {
            int k = whose < 0 ? 2 : whose;
            Vector3 eye; Quaternion turn; float fov = 41f;
            if (whose < 0)
            {
                eye = Track.BoothEye + new Vector3(0.03f * Mathf.Sin(Now * 0.5f), 0.02f * Mathf.Sin(Now * 0.7f), 0f);
                turn = Quaternion.LookRotation(new Vector3(0f, 2.2f, 1.5f) - eye, Vector3.up); // that leaves room for the clock over the sign
            }
            else
            {
                var p = Game.P[whose];
                eye = Eye(whose);
                if (p.Act == Act.Perch) { turn = Quaternion.LookRotation(Vector3.down, Vector3.forward); fov = 50f; }
                else { turn = Quaternion.Euler(-p.Pitch + (p.Act == Act.Drop ? 30f * Ease(p.T / 0.5f) : 0f), p.Yaw, 0f); fov = 50f + (p.Act == Act.Ride ? Mathf.Clamp(p.Vel.z - 8f, 0f, 6f) * 1.6f : p.Boost > 0f ? 5f : 0f); }
                if (wide < 1.2f) fov += 8f;
                if (Game.Struck >= 0f)
                {
                    // For the end they both get the same seat
                    float u = Ease(Game.Struck / 0.35f);
                    var far = new Vector3(0f, 1.5f, wide < 1.2f ? 217.4f : 218.4f);
                    eye = Vector3.Lerp(eye, far, u); turn = Quaternion.Slerp(turn, Quaternion.LookRotation(new Vector3(0f, 2.65f, 227.3f) - far, Vector3.up), u); fov = Mathf.Lerp(fov, wide < 1.2f ? 52f : 42f, u);
                }
            }
            // From one kind of view to another it swings across, but it never lags behind an aim
            bool leap = (eye - lookedFrom[k]).sqrMagnitude > 0.8f * 0.8f && (eye - lookedFrom[k]).sqrMagnitude < 14f * 14f && dt > 0f;
            if (leap && swing[k] <= 0f) { swing[k] = 1f; swungFrom[k] = lookedFrom[k]; swungTo[k] = lookedTo[k]; }
            lookedFrom[k] = eye; lookedTo[k] = turn;
            zoomed[k] = Mathf.Lerp(zoomed[k], fov, 1f - Mathf.Exp(-dt * 6f));
            if (dt <= 0f) zoomed[k] = fov;
            if (swing[k] > 0f)
            {
                swing[k] -= dt * 2.4f;
                float u = Ease(1f - swing[k]);
                eye = Vector3.Lerp(swungFrom[k], eye, u); turn = Quaternion.Slerp(swungTo[k], turn, u);
            }
            float shake = whose < 0 ? Mathf.Max(Shake[0], Shake[1]) * 0.5f : Shake[whose];
            if (shake > 0f) eye += turn * new Vector3(Mathf.Sin(Now * 71f), Mathf.Sin(Now * 83f + 1f), 0f) * (shake * 0.5f);
            return new Seen { Eye = eye, Turn = turn, Fov = zoomed[k], Wide = wide };
        }
        readonly float[] swing = new float[3];
        readonly Vector3[] swungFrom = new Vector3[3];
        readonly Quaternion[] swungTo = new Quaternion[3];

        /// <summary>Is the crosshair away from the middle of the picture? Then it isn't the camera that moves.</summary>
        public static bool Fixed(Toon p) => p.Act == Act.Booth || p.Act == Act.Perch;

        /// <summary>Where a spot is in a picture: 0 to 1 from the left and from the bottom. False: behind it.</summary>
        public static bool Place(in Seen from, Vector3 at, out Vector2 where)
        {
            var d = Quaternion.Inverse(from.Turn) * (at - from.Eye);
            float t = Mathf.Tan(from.Fov * 0.5f * Mathf.Deg2Rad);
            where = d.z > 0.05f ? new Vector2(0.5f + 0.5f * d.x / (d.z * t * from.Wide), 0.5f + 0.5f * d.y / (d.z * t)) : default;
            return d.z > 0.05f;
        }

        /// <summary>Where this one's crosshair is in that picture.</summary>
        public Vector2 Cross(int who, in Seen from)
        {
            var p = Game.P[who];
            var eye = Fixed(p) ? Game.Eye(p) : from.Eye;
            return Place(from, eye + Sim.Game.Way(p) * 8f, out var at) ? at : new Vector2(0.5f, 0.5f);
        }
    }
}
