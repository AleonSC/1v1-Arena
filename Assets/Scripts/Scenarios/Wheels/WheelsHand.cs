using System.Collections.Generic;
using UnityEngine;
using Wheels.Sim;

namespace Wheels
{
    /// <summary>
    /// One hand on its board, two fingers for legs. The poses were worked out in the mockup, in its space, where z points back instead of
    /// ahead: everything here is in that space until Set turns it round.
    /// </summary>
    public sealed class WheelsHand
    {
        const float Bone = 0.47f, Half = 180f;
        static readonly Vector3[] roots = { new Vector3(0.03f, 0.06f, -0.27f), new Vector3(0.03f, 0.03f, -0.06f) };

        readonly Transform root, tilt, board, hand;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], nail = new Transform[2];
        readonly List<Material> made = new List<Material>();
        float lean, squat, roll, pitch, looseSpin;
        Vector3 loose, looseSpeed;
        bool flew, wasDown;

        /// <summary>Where it is shown.</summary>
        public Vector3 At { get; private set; }

        public WheelsHand(Transform world, int who, Material ink)
        {
            root = Empty(world, "Hand " + who); tilt = Empty(root, "Tilt");
            board = WheelsLook.Put(tilt, "Board" + who, ink, made); hand = WheelsLook.Put(tilt, "Hand" + who, ink, made);
            for (int i = 0; i < 2; i++)
            {
                upper[i] = WheelsLook.Put(hand, "Upper" + who, ink, made); lower[i] = WheelsLook.Put(hand, "Lower" + who, ink, made); nail[i] = WheelsLook.Put(hand, "Nail" + who, ink, made);
                nail[i].localScale = new Vector3(0.5f, 1f, 0.8f);
            }
        }

        static Transform Empty(Transform parent, string name) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        public void Destroy() { foreach (var m in made) Object.Destroy(m); }
        public void Reset() { lean = squat = roll = pitch = looseSpin = 0f; flew = wasDown = false; }

        // ---------------------------------------------------------------- the mockup's space

        static void Set(Transform t, Vector3 at, Quaternion q) { t.localPosition = new Vector3(at.x, at.y, -at.z); t.localRotation = new Quaternion(-q.x, -q.y, q.z, q.w); }
        static Quaternion About(Vector3 axis, float radians) { float s = Mathf.Sin(radians * 0.5f); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(radians * 0.5f)); }
        static Quaternion Xyz(float x, float y, float z) => About(Vector3.right, x) * About(Vector3.up, y) * About(Vector3.forward, z);
        static Quaternion Yxz(float x, float y, float z) => About(Vector3.up, y) * About(Vector3.right, x) * About(Vector3.forward, z);
        static float Ease(float s, float dt) => 1f - Mathf.Exp(-s * dt);

        /// <summary>From one place to another: a finger's part lies along its y.</summary>
        static Quaternion Along(Vector3 a, Vector3 b)
        {
            var d = (b - a).normalized;
            if (d.y < -0.9999f) return new Quaternion(1f, 0f, 0f, 0f);
            float w = 1f + d.y, l = Mathf.Sqrt(w * w + d.x * d.x + d.z * d.z);
            return new Quaternion(d.z / l, 0f, -d.x / l, w / l);
        }

        /// <param name="now">Seconds, for whatever wobbles.</param>
        public void Pose(in Rider r, Vector3 at, float now, float dt)
        {
            const float pi = Mathf.PI, D = Mathf.Deg2Rad;
            At = at;
            root.localPosition = at;
            bool down = r.State == State.Down, ride = r.State == State.Ride, air = r.State == State.Air, grind = r.State == State.Grind;
            Game.Stand(r, out var ahead, out var up);
            root.localRotation = down ? Quaternion.Slerp(root.localRotation, Quaternion.Euler(0f, r.Yaw, 0f), Ease(6f, dt)) : Quaternion.LookRotation(ahead, up);

            float x = Mathf.Clamp(r.Held.Move.x, -1f, 1f), y = Mathf.Clamp(r.Held.Move.y, -1f, 1f);
            if (flew && ride) squat = 1f; // legs take the landing
            flew = air;
            squat = Mathf.Lerp(squat, ride || grind ? 0.1f + r.Crouch * 0.9f : air ? 0.2f + (r.AirTime < 0.16f ? -0.3f : 0.15f) : 0.2f, Ease(11f, dt));
            lean = Mathf.Lerp(lean, ride ? -r.Steer * 0.34f : air ? -x * 0.22f : 0f, Ease(14f, dt));
            // It leans the way it's steered, and turns under that lean, about the middle of hand and board; level again for the landing
            float turn = ((r.Fakie && !down ? Half : 0f) + (air ? r.Spin : 0f)) * D, level = air ? Mathf.Clamp01((r.AirLong - r.AirTime) / 0.22f) : 0f;
            roll = Mathf.Lerp(roll, air ? -x * 0.5f * level - r.SpinSpeed * 0.0005f : lean * 0.5f, Ease(12f, dt));
            pitch = Mathf.Lerp(pitch, air ? -y * 0.38f * level : 0f, Ease(12f, dt));
            var middle = new Vector3(0f, air ? 0.85f : 0f, 0f);
            var q = Xyz(pitch + (r.OnTwo ? 0.3f + Mathf.Sin(now * 9f) * 0.05f : 0f), 0f, down ? 0f : roll) * About(Vector3.up, -turn);
            var place = middle + new Vector3(0f, r.OnTwo ? 0.13f : 0f, 0f) - q * middle;
            if (grind) { q = Xyz(0f, Park.Rails[r.Rail].Along ? 0f : 1.35f, Mathf.Sin(now * 11f) * 0.05f); place.y = -0.05f; }
            if (r.State == State.Off) { float t = Rules.Lost - r.DownFor; q = Xyz(-t * 5f, t * 2f, t * 4f); }
            Set(tilt, place, q);

            // The board under the fingers
            float kick = Mathf.Clamp01(r.Kick / Rules.Kick), shove = Mathf.Clamp01(r.Shove / Rules.Shove), off = Mathf.Max(Mathf.Sin(kick * pi), Mathf.Sin(shove * pi)), g = r.Stretch, side = Mathf.Cos(turn);
            var boardAt = new Vector3(0f, off * 0.2f, 0f);
            float nose = 0f;
            if (kick > 0f) boardAt.y += 0.26f - 0.26f * Mathf.Cos(kick * 2f * pi);
            if (air && r.Hopped && r.AirTime < 0.4f) { float u = Mathf.Sin(pi * Mathf.Min(1f, r.AirTime / 0.4f)) * side; nose = 0.55f * u; boardAt.y += 0.12f * Mathf.Abs(u); } // the tail snaps down, the nose comes up
            var boardTurn = Yxz(nose, shove * 2f * pi * r.ShoveWay, kick * 2f * pi * r.KickWay + g * 0.75f);
            float tall = 0.39f + 2f * Bone * (1f - 0.5f * Mathf.Clamp(squat, -0.1f, 1f)) * 0.93f, handX = -0.12f - (ride ? r.Speed * 0.006f : 0f), handY = 0.8f, handZ = lean * side + g * 0.55f;
            var handAt = new Vector3(-g * 0.3f, tall + off * 0.3f - g * 0.2f, 0f);
            Vector3 front = new Vector3(0.02f, 0.36f, -0.42f), back = new Vector3(0.02f, 0.36f, 0.4f);
            if (off > 0f) { front += new Vector3(0.5f * off, 0.62f * off, -0.18f * off); back += new Vector3(-0.1f * off, 0.55f * off, 0.1f * off); }
            if (ride && r.Stroke > 0f) // pushing: the back finger steps off, sweeps the ground and comes back
            {
                float u = 1f - r.Stroke / Rules.Stroke, w = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(pi * u)), 0.6f);
                back = Vector3.Lerp(back, new Vector3(0.48f, 0.1f + 0.25f * Mathf.Max(0f, u - 0.6f), Mathf.LerpUnclamped(-0.35f, 0.75f, u / 0.6f) * side), w);
                handAt.y -= 0.1f * w;
            }
            if (g > 0f) front = Vector3.Lerp(front, new Vector3(0.75f, 0.7f, -0.75f), g);

            if (down)
            {
                // The board shoots off; the hand lands on its side, shakes it off and runs after it on two fingers
                float t = (Rules.Down - r.DownFor) * 1.7f / Rules.Down;
                if (!wasDown) { loose = new Vector3(0f, 0.3f, 0f); looseSpeed = new Vector3(Random.Range(-3f, 3f), 5f, -3f); looseSpin = 0f; }
                if (t < 1.1f)
                {
                    looseSpeed.y -= 14f * dt; loose += looseSpeed * dt;
                    if (loose.y < 0.05f) { loose.y = 0.05f; looseSpeed *= 0.55f; looseSpeed.y *= -1f; }
                    looseSpin += looseSpeed.magnitude * dt * 3f;
                }
                else { loose = Vector3.Lerp(loose, Vector3.zero, Ease(9f, dt)); looseSpin *= Mathf.Exp(-13f * dt); }
                boardAt = loose; boardTurn = Yxz(looseSpin * 0.6f, looseSpin * 0.4f, looseSpin);
                float fall = Mathf.Clamp01(t * 5f) * (1f - Mathf.Clamp01((t - 0.95f) * 4f)), w = t * 26f;
                handAt = new Vector3(0f, Mathf.Lerp(tall, 0.32f, fall) + Mathf.Abs(Mathf.Sin(t * 16f)) * 0.08f, 0f); handZ = -1.5f * fall; handY = 0.8f + t * 2f * fall;
                front = new Vector3(0.02f + 0.3f * fall, 0.16f + Mathf.Max(0f, Mathf.Sin(w)) * 0.3f, Mathf.Cos(w) * 0.4f); back = new Vector3(0.02f + 0.3f * fall, 0.16f + Mathf.Max(0f, -Mathf.Sin(w)) * 0.3f, -Mathf.Cos(w) * 0.4f);
            }
            wasDown = down;
            var handTurn = Yxz(handX, handY, handZ);
            Set(board, boardAt, boardTurn); Set(hand, handAt, handTurn);
            var into = new Quaternion(-handTurn.x, -handTurn.y, -handTurn.z, handTurn.w);
            Finger(0, into * (front - handAt)); Finger(1, into * (back - handAt));

            bool blinks = r.Safe > 0f && r.Safe < 4f && !down && Mathf.Sin(now * 26f) > 0.3f;
            if (root.gameObject.activeSelf == blinks) root.gameObject.SetActive(!blinks);
        }

        /// <summary>Bends a finger so that its tip gets there.</summary>
        void Finger(int i, Vector3 to)
        {
            Vector3 a = roots[i], d = to - a, way = d.normalized;
            float far = Mathf.Min(d.magnitude, 2f * Bone * 0.995f);
            var tip = a + way * far;
            var pole = new Vector3(1f, 0f, i == 1 ? 0.15f : -0.25f);
            pole = (pole - way * Vector3.Dot(pole, way)).normalized;
            var knee = a + way * (far / 2f) + pole * Mathf.Sqrt(Mathf.Max(0f, Bone * Bone - far * far / 4f));
            var last = Along(knee, tip);
            Set(upper[i], a, Along(a, knee)); Set(lower[i], knee, last);
            Set(nail[i], tip - (tip - knee).normalized * 0.06f + pole * 0.09f, last);
        }
    }
}
