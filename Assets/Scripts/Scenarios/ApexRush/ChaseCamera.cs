using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// Follows along the track itself rather than through the air, so it never clips a wall
    /// and never lags or jitters at high speed. It keeps looking down the road however far round the car goes.
    /// In a wormhole it does the same with the tunnel, and rolls with the car as that goes round the wall.
    /// </summary>
    public sealed class ChaseCamera
    {
        public readonly Camera Camera;
        readonly PostFx post;
        readonly int player;
        int lane;
        bool inside;
        readonly float fringe, saturation, shafts;
        float side, height, look, distance, fov, shake, rush, kick, swing, phased;
        Vector3 slipAt, slipTo; // what is left of the jump from one road's axes to another's

        public ChaseCamera(Camera camera, int player)
        {
            Camera = camera;
            this.player = player;
            post = camera.GetComponent<PostFx>();
            fringe = post.Fringe;
            saturation = post.Saturation;
            shafts = post.Shafts;
        }

        public void Shake(float amount) => shake = Mathf.Min(1f, shake + amount);
        /// <summary>Falls back for a moment, as the car leaps away.</summary>
        public void Kick(float amount) => kick = Mathf.Max(kick, amount);

        /// <summary>For the intro: looks from somewhere else, all of the way or only part of it.</summary>
        public void Borrow(Vector3 at, Quaternion turn, float zoom, float much)
        {
            Camera.transform.SetPositionAndRotation(Vector3.Lerp(Camera.transform.position, at, much), Quaternion.Slerp(Camera.transform.rotation, turn, much));
            Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, zoom, much);
            post.Rush = 0;
        }

        /// <summary>How much of the sun's shafts there is.</summary>
        public void Shine(float much) => post.Shafts = shafts * much;

        /// <summary>Jump straight to the car, for the start of a race.</summary>
        public void Snap(in CarPose pose)
        {
            lane = pose.lane;
            side = pose.x * 0.86f;
            height = look = shake = rush = kick = swing = phased = 0;
            slipAt = slipTo = Vector3.zero;
            distance = 6.0f;
            fov = 60f;
            inside = false;
        }

        public void Follow(Track track, in CarState car, float dt)
        {
            CarPose pose = car.pose;
            if (car.Inside) { Ride(car, dt); return; }
            if (inside)
            {
                // Out again, somewhere else on the track, and still seeing it at the speed of in there.
                Snap(pose);
                fov = 96f;
                distance = 5f;
                shake = 0.5f;
            }
            if (pose.lane != lane)
            {
                // The car has changed roads. Measure from the new one, and let the difference that makes fade away.
                CarPose old = pose;
                track.Shift(ref old, lane);
                Aim(track, old, out Vector3 at0, out Vector3 to0);
                side += pose.x - old.x;
                lane = pose.lane;
                Aim(track, pose, out Vector3 at1, out Vector3 to1);
                slipAt += at0 - at1;
                slipTo += to0 - to1;
            }
            slipAt = Vector3.Lerp(slipAt, Vector3.zero, 1 - Mathf.Exp(-5f * dt));
            slipTo = Vector3.Lerp(slipTo, Vector3.zero, 1 - Mathf.Exp(-5f * dt));

            float speed01 = Mathf.Clamp01(car.along / Car.BoostSpeed), slide = car.Slide;
            // In a drift, swing out to show the car from the side and look round the bend, but stay inside the walls.
            float aim = car.drifting && !car.airborne ? Mathf.Clamp(car.SlideAngle, -0.7f, 0.7f) : 0;
            swing = CarView.Damp(swing, aim, aim == 0 ? 3.5f : 5f, dt);
            track.Walls(lane, pose.progress - distance, side, out float left, out float right, out _, out _);
            side = CarView.Damp(side, Mathf.Clamp(pose.x * 0.86f - swing * 2.8f, left + 0.8f, right - 0.8f), 9f, dt);
            height = CarView.Damp(height, pose.y, 7f, dt);
            // Look into the turn while the tyres hold, and where the car is really going once they don't.
            float into = Mathf.Clamp(pose.wheel * 5f, -1f, 1f) * 1.1f * (1 - slide) + Mathf.Sin(pose.yaw) * Mathf.Lerp(3f, 1f, slide) + swing * 3.5f;
            look = CarView.Damp(look, into, 5f, dt);
            kick = Mathf.Max(0, kick - dt * 2.5f);
            distance = CarView.Damp(distance, (car.boosting ? 7.3f : 6.0f + speed01 * 0.7f) + kick * 1.6f, 4f, dt);
            float wide = 60f + 24f * speed01 * speed01 + (car.boosting ? 12f : 0f) + kick * 6f;
            if (Camera.aspect < 1.2f) wide += 8f; // a narrow window
            fov = CarView.Damp(fov, wide, 5f, dt);

            Aim(track, pose, out Vector3 position, out Vector3 target);
            position += slipAt;
            target += slipTo;
            // Lean partly into banked corners.
            Vector3 up = Vector3.Lerp(Vector3.up, track.At(lane, pose.progress).up, 0.65f);

            shake = Mathf.Max(0, shake - dt * 1.9f);
            float t = Time.time * 24f;
            float amount = shake * shake * 0.6f + speed01 * speed01 * speed01 * 0.020f;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0) * (amount * 2f);
            var rotation = Quaternion.LookRotation(target - position, up);
            float roll = (Mathf.PerlinNoise(t * 0.7f, 5.1f) - 0.5f) * shake * shake * 9f - swing * 7f;
            Camera.transform.SetPositionAndRotation(position + rotation * offset, rotation * Quaternion.Euler(0, 0, roll));
            Camera.fieldOfView = fov;

            post.Shafts = shafts;
            rush = CarView.Damp(rush, Mathf.Clamp01((car.along - 40f) / 80f) * 0.5f + (car.boosting ? 0.4f : 0f), 6f, dt);
            post.Rush = rush;

            // Phased out, the world loses its colour and its edges come apart.
            phased = Mathf.MoveTowards(phased, car.phase > 0 ? 1 : 0, dt * 6f);
            post.Fringe = fringe + phased * (1.2f + 2.6f * Mathf.PerlinNoise(t * 0.4f, 8.7f));
            post.Saturation = Mathf.Lerp(saturation, 0.3f, phased);
        }

        /// <summary>Behind the car in its wormhole. It is flung forward, and the camera is dragged along after it.</summary>
        void Ride(in CarState car, float dt)
        {
            if (!inside)
            {
                Snap(car.pose);
                inside = true;
                side = car.pose.x;
                distance = 4.2f;
                fov = 72f;
                shake = 0.7f;
            }
            side = CarView.Damp(side, car.pose.x, 6f, dt);
            distance = CarView.Damp(distance, 6.4f, 2.2f, dt);
            fov = CarView.Damp(fov, Camera.aspect < 1.2f ? 106f : 98f, 3.5f, dt);
            shake = Mathf.Max(0, shake - dt * 1.6f);
            rush = CarView.Damp(rush, 1, 5f, dt);

            float at = -car.wormhole * Wormholes.Speed, t = Time.time * 24f, amount = 0.03f + shake * shake * 0.5f;
            Frame behind = Tunnel.At(player, at - distance, side), ahead = Tunnel.At(player, at + 16f, side);
            Vector3 from = behind.Point(side, 2.9f + (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * amount) + behind.right * ((Mathf.PerlinNoise(0.7f, t) - 0.5f) * amount);
            float roll = (Mathf.PerlinNoise(t * 0.5f, 5.1f) - 0.5f) * (1.2f + shake * 8f);
            Camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(ahead.Point(side, 2.5f) - from, behind.up) * Quaternion.Euler(0, 0, roll));
            Camera.fieldOfView = fov;
            post.Rush = rush;
            post.Fringe = fringe + 0.35f + shake;
            post.Saturation = saturation;
            post.Shafts = 0; // there is no sun in here
        }

        void Aim(Track track, in CarPose pose, out Vector3 position, out Vector3 target)
        {
            float up = lane == 1 ? Mathf.Min(height, 2.4f) : height; // stay under the tunnel's roof
            position = track.At(lane, pose.progress - distance).Point(side, 2.15f + up * 0.8f);
            target = track.At(lane, pose.progress + 13f).Point(Mathf.Lerp(pose.x, side, 0.4f) + look, 0.95f + up * 0.7f);
        }
    }
}
