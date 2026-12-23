using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// Follows along the track itself rather than through the air, so it never clips a wall
    /// and never lags or jitters at high speed. It keeps looking down the road however far round the car goes.
    /// </summary>
    public sealed class ChaseCamera
    {
        public readonly Camera Camera;
        readonly PostFx post;
        float side, height, look, distance, fov, shake, rush;

        public ChaseCamera(Camera camera)
        {
            Camera = camera;
            post = camera.GetComponent<PostFx>();
        }

        public void Shake(float amount) => shake = Mathf.Min(1f, shake + amount);

        /// <summary>Jump straight to the car, for the start of a race.</summary>
        public void Snap(in CarPose pose)
        {
            side = pose.x * 0.86f;
            height = look = shake = rush = 0;
            distance = 6.2f;
            fov = 60f;
        }

        public void Follow(Track track, in CarState car, float dt)
        {
            CarPose pose = car.pose;
            float speed01 = Mathf.Clamp01(car.along / Car.BoostSpeed), slide = car.Slide;
            side = CarView.Damp(side, pose.x * 0.86f, 9f, dt);
            height = CarView.Damp(height, pose.y, 7f, dt);
            // Look into the turn while the tyres hold, and where the car is really going once they don't.
            float into = Mathf.Clamp(pose.wheel * 5f, -1f, 1f) * 1.1f * (1 - slide) + Mathf.Sin(pose.yaw) * Mathf.Lerp(3f, 1f, slide);
            look = CarView.Damp(look, into, 5f, dt);
            distance = CarView.Damp(distance, car.boosting ? 7.6f : 6.2f + speed01 * 0.7f, 4f, dt);
            float wide = 60f + 24f * speed01 * speed01 + (car.boosting ? 12f : 0f);
            if (Camera.aspect < 1.2f) wide += 8f; // half a screen
            fov = CarView.Damp(fov, wide, 5f, dt);

            Frame at = track.At(pose.progress - distance), ahead = track.At(pose.progress + 13f);
            Vector3 position = at.Point(side, 2.35f + height * 0.8f);
            Vector3 target = ahead.Point(Mathf.Lerp(pose.x, side, 0.4f) + look, 1.0f + height * 0.7f);
            // Lean partly into banked corners.
            Vector3 up = Vector3.Lerp(Vector3.up, track.At(pose.progress).up, 0.65f);

            shake = Mathf.Max(0, shake - dt * 2.2f);
            float t = Time.time * 24f;
            float amount = shake * shake * 0.55f + speed01 * speed01 * speed01 * 0.022f;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0) * (amount * 2f);
            var rotation = Quaternion.LookRotation(target - position, up);
            Camera.transform.SetPositionAndRotation(position + rotation * offset, rotation);
            Camera.fieldOfView = fov;

            rush = CarView.Damp(rush, Mathf.Clamp01((car.along - 40f) / 80f) * 0.6f + (car.boosting ? 0.4f : 0f), 6f, dt);
            post.Rush = rush;
        }
    }
}
