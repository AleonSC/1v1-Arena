using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>The camera: low and close behind the board, a little to one side, on a wide lens.</summary>
    public sealed class WheelsEye
    {
        readonly Transform at;
        readonly Camera camera;
        Vector3 eye, look;
        float far, high, yaw, wide, dip, bank, lap;
        bool set, lost, flew;
        public float Shake;

        public WheelsEye(Camera camera) { this.camera = camera; at = camera.transform; Reset(); }

        public void Reset() { far = 5f; high = 2.6f; wide = 60f; yaw = dip = bank = lap = Shake = 0f; set = lost = flew = false; }

        static float Ease(float s, float dt) => 1f - Mathf.Exp(-s * dt);

        /// <param name="shown">Where the hand is on the screen.</param>
        /// <param name="round">Goes round to their side: they have won.</param>
        public void Follow(in Rider r, Vector3 shown, bool round, float now, float dt)
        {
            if (r.State == State.Off) { lost = true; look = Vector3.Lerp(look, shown, Ease(9f, dt)); Place(now); return; }
            if (lost) lost = set = false;
            float flat = new Vector2(r.Vel.x, r.Vel.z).magnitude, want = flat > 1.5f ? Park.Yaw(r.Vel) : r.State == State.Down ? yaw : r.Yaw;
            if (!set) yaw = want;
            bool air = r.State == State.Air;
            yaw += Mathf.DeltaAngle(yaw, want) * Ease(air ? 4f : r.State == State.Down ? 0f : 6f, dt);
            float over = Mathf.Max(0f, r.Pos.y - Park.Height(r.Pos.x, r.Pos.z)), speed = Mathf.Clamp01(r.Vel.magnitude / 14f);
            far = Mathf.Lerp(far, air ? 4.5f + Mathf.Min(2.2f, over * 0.4f) : 3.7f + speed * 0.7f, Ease(4f, dt));
            high = Mathf.Lerp(high, air ? 2f : 1.75f - r.Crouch * 0.35f, Ease(5f, dt));
            if (round && r.Done) lap = Mathf.MoveTowards(lap, Mathf.DeltaAngle(yaw, r.Pos.z < -5f ? 180f : 0f) + 14f * Mathf.Sin(now * 0.6f), 55f * dt); // out over the rug, where nothing is in the way
            if (flew && r.State == State.Ride) { dip = 0.4f; Shake = Mathf.Max(Shake, 0.3f); }
            flew = air;
            dip = Mathf.Lerp(dip, 0f, Ease(7f, dt)); bank = Mathf.Lerp(bank, r.State == State.Ride ? -r.Steer * 0.05f : 0f, Ease(5f, dt));
            float a = (yaw + lap) * Mathf.Deg2Rad;
            Vector3 on = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(on.z, 0f, -on.x) * 0.6f, to = shown - on * far + side;
            to.x = Mathf.Clamp(to.x, -57.5f, 57.5f); to.z = Mathf.Clamp(to.z, -43.5f, 43.5f);
            to.y = Mathf.Max(shown.y + high - dip, Park.Height(to.x, to.z) + 0.9f);
            var aim = shown + on * (air ? 0.6f : 1.8f) + side + new Vector3(0f, air ? 0.75f : 1f, 0f);
            if (!set) { eye = to; look = aim; set = true; }
            eye = Vector3.Lerp(eye, to, Ease(11f, dt)); look = Vector3.Lerp(look, aim, Ease(18f, dt));
            wide = Mathf.Lerp(wide, 64f + 14f * speed, Ease(3f, dt)); Shake = Mathf.Max(0f, Shake - dt * 1.6f);
            Place(now);
        }

        void Place(float now)
        {
            float s = Shake * 0.25f;
            at.localPosition = eye + new Vector3(Mathf.Sin(now * 90f) * s, Mathf.Cos(now * 110f) * s, 0f);
            at.localRotation = Quaternion.LookRotation(look - eye) * Quaternion.Euler(0f, 0f, bank * Mathf.Rad2Deg);
            camera.fieldOfView = camera.aspect >= 1.25f ? wide : Mathf.Min(100f, 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * Mathf.Min(1.4f, 1.25f / camera.aspect)));
        }
    }
}
