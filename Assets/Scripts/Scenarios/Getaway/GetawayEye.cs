using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>The camera behind a car: it hangs back at speed, swings out in a slide, and stays out of the houses.</summary>
    public sealed class GetawayEye
    {
        public Vector3 At { get; private set; }
        public Quaternion Turn { get; private set; } = Quaternion.identity;
        public float Fov { get; private set; } = 62f;
        /// <summary>Which way it looks, in radians like the cars.</summary>
        public float Yaw { get; private set; }

        float far = 6.4f, high, room = 1f, shake, kick, backing, swing = 2.5f, circle, lean;
        bool placed;

        public void Shake(float amount) => shake = Mathf.Min(1f, shake + amount);
        /// <summary>Falls back for a moment, as the car leaps away.</summary>
        public void Kick(float amount) => kick = Mathf.Max(kick, amount);

        static float Damp(float from, float to, float fast, float dt) => Mathf.Lerp(from, to, 1f - Mathf.Exp(-fast * dt));

        /// <summary>ready: the countdown is running, so it comes round to the back. narrow: a window about as high as it is wide.</summary>
        public void Follow(in GetawayState.Ride r, Vector3 car, bool ready, bool narrow, float dt)
        {
            float speed = r.Speed, forward = r.Forward, want = r.Yaw;
            backing = forward < -4f ? backing + dt : Mathf.Max(0f, backing - dt * 3f);
            if (backing > 0.7f) { want += Mathf.PI; backing = Mathf.Min(backing, 1.2f); }
            else if (speed > 5f && forward > 0f && !r.Flying) want += Car.Wrap(Mathf.Atan2(r.Going.x, r.Going.y) - r.Yaw) * 0.55f; // where it's going, more than where it points
            if (!placed) { Yaw = r.Yaw; high = car.y; placed = true; }
            swing = ready ? Damp(swing, 0f, r.Speed > 3f ? 6f : 2.3f, dt) : 2.5f + 0.25f * Mathf.Sin(Time.unscaledTime * 0.3f);
            Yaw = Car.Wrap(Yaw + Car.Wrap(want - Yaw) * (1f - Mathf.Exp(-(backing > 0.7f ? 7f : 5.2f) * dt)));
            high = Damp(high, Mathf.Max(car.y, 0f), car.y > high ? 9f : 6f, dt);
            kick = Mathf.Max(0f, kick - dt * 2.2f);
            float fast = Mathf.Clamp01(speed / 46f);
            far = Damp(far, 6.2f + 1.5f * fast + (r.Boosting ? 0.8f : 0f) + kick * 1.4f, 4.5f, dt);
            Fov = Damp(Fov, 60f + 20f * fast * fast + (r.Boosting ? 9f : 0f) + (narrow ? 7f : 0f), 5f, dt);
            lean = Damp(lean, Mathf.Clamp(r.Turning * fast, -1f, 1f), 4f, dt);

            Look(car, new Vector3(car.x, high, car.z), Yaw + swing, far + swing * 0.3f, 2.45f - 0.35f * fast + 0.5f * Mathf.Min(1f, swing), Mathf.Lerp(7f, 1.5f, Mathf.Clamp01(swing)), fast, dt);
        }

        /// <summary>It's over: slowly round whoever it's about.</summary>
        public void Circle(Vector3 star, float over, float dt)
        {
            if (circle == 0f) circle = Yaw;
            circle += dt * Mathf.Lerp(0.2f, 0.34f, Mathf.Clamp01(over));
            Yaw = Car.Wrap(circle);
            Fov = Damp(Fov, 52f, 2f, dt);
            far = Damp(far, 9f, 1.5f, dt);
            Look(star, star, Yaw, far, 2.6f, 0f, 0f, dt);
        }

        void Look(Vector3 car, Vector3 middle, float yaw, float back, float up, float ahead, float fast, float dt)
        {
            Vector2 nose = Car.Nose(yaw), from = new Vector2(car.x, car.z);
            float free = 1f;
            while (free > 0.25f && !City.Clear(from, from - nose * (back * free), 0.45f)) free -= 0.08f;
            room = free < room ? Damp(room, free, 18f, dt) : Damp(room, free, 3f, dt);
            back *= room;
            up += (1f - room) * 1.6f;
            var eye = new Vector3(car.x - nose.x * back, middle.y + up, car.z - nose.y * back);
            var to = new Vector3(car.x + nose.x * ahead, middle.y + 1.05f, car.z + nose.y * ahead);

            shake = Mathf.Max(0f, shake - dt * 1.8f);
            float t = Time.unscaledTime * 23f, amount = shake * shake * 0.55f + fast * fast * fast * 0.014f;
            var turn = Quaternion.LookRotation(to - eye);
            var off = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (amount * 2f);
            float roll = (Mathf.PerlinNoise(t * 0.7f, 5.1f) - 0.5f) * shake * shake * 8f - lean * 2.2f;
            At = eye + turn * off;
            Turn = turn * Quaternion.Euler(0f, 0f, roll);
        }
    }
}
