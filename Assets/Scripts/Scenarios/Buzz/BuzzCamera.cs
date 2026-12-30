using System;
using System.Collections.Generic;
using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>What has to be set anew for every camera that draws: which parts of the house it can see, and what is mirrored there.</summary>
    public sealed class BuzzLens : MonoBehaviour
    {
        public Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>
    /// One player's eye. It flies after the drone along the way that took, because in a duct there's only one way to be behind
    /// somebody, or it sits in the drone's nose. While the rules are read it wanders along the course.
    /// </summary>
    public sealed class BuzzCamera
    {
        const int Kept = 90;

        readonly int player;
        readonly PostFx post;
        readonly Course course;
        readonly Solid house;
        readonly Vector3[] trail = new Vector3[Kept]; // where the drone was, a step of the race each
        int last;
        Quaternion look = Quaternion.identity;
        Vector3 off, slide;
        float room = 1f, fast, intro, end, roll, tour, boost;
        bool placed;

        public readonly Camera Camera;
        public readonly BuzzLens Lens;
        /// <summary>Looking out of the drone itself.</summary>
        public bool Goggles;
        /// <summary>How far along the course the eye is.</summary>
        public float S { get; private set; }
        public Vector3 At => Camera.transform.position;

        public BuzzCamera(Transform parent, int player, Course course, Solid house, float far)
        {
            this.player = player; this.course = course; this.house = house;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.02f, 0.03f, 0.06f));
            Camera.nearClipPlane = 0.04f;
            Camera.farClipPlane = far;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            Lens = Camera.gameObject.AddComponent<BuzzLens>();
            post = Camera.GetComponent<PostFx>();
            // Bloom counts in whichever numbers the project keeps its light in: half as bright is 0.5 in one and 0.74 in the other.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) post.Set(0.7f, 0.9f, 0.34f, 1.1f, 0.14f);
            else post.Set(0.4f, 0.96f, 0.34f, 1.1f, 0.14f);
            tour = 60f + player * course.Length * 0.47f;
        }

        public void Reset() { placed = false; intro = end = 0f; slide = Vector3.zero; }

        /// <summary>Once every step of the race.</summary>
        public void Step(Vector3 at) { last = (last + 1) % Kept; trail[last] = at; }

        /// <summary>The drone has been put somewhere else: go there, instead of being there at once.</summary>
        public void Moved(Vector3 by) { if (by.sqrMagnitude < 25f) slide -= by; else placed = false; for (int i = 0; i < Kept; i++) trail[i] += by; }

        static float Ease(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        /// <summary>The place so far behind the drone, on the way it came.</summary>
        Vector3 Behind(Vector3 from, float far, Vector3 back)
        {
            var p = from;
            for (int i = 0; i < Kept - 1; i++)
            {
                var q = trail[(last - i + Kept) % Kept];
                float m = (q - p).magnitude;
                if (m > 2f) break;
                if (m >= far) return Vector3.Lerp(p, q, far / Mathf.Max(1e-4f, m));
                far -= m; p = q;
            }
            return p + back * far;
        }

        /// <summary>As much of the way from a to b as there's room for: 0 to 1.</summary>
        float Clear(Vector3 a, Vector3 b, float need)
        {
            const int steps = 12;
            for (int i = 1; i <= steps; i++) if (house.At(Vector3.Lerp(a, b, i / (float)steps)) < need) return (i - 1f) / steps;
            return 1f;
        }

        Vector3 Out(Vector3 p, float need)
        {
            for (int i = 0; i < 3; i++)
            {
                float far = house.At(p, out var away);
                if (far >= need || away == Vector3.zero) break;
                p += away * (need - far);
            }
            return p;
        }

        /// <summary>stage: 0 while the rules are read, 1 once it is about to begin, 2 once it has.</summary>
        public void Draw(in Drone d, Vector3 at, Quaternion turn, float bank, int stage, bool won, float dt)
        {
            float aspect = Mathf.Max(0.3f, Camera.aspect), wide = 70f;
            bool narrow = aspect < 1.25f;
            slide *= Mathf.Exp(-5f * dt);
            float speed = Mathf.InverseLerp(Rules.Cruise * 0.8f, Rules.Boosted, d.Speed);
            fast = Mathf.Lerp(fast, speed, Ease(3f, dt));
            boost = Mathf.MoveTowards(boost, d.Boosting ? 1f : 0f, dt * 3f);
            Vector3 eye;
            Quaternion to;

            if (stage == 0)
            {
                // A look round
                tour += dt * 3.4f;
                course.Across(tour, out var aside, out var over);
                eye = Out(course.At(tour) + aside * (0.25f * Mathf.Sin(tour * 0.21f)) + over * 0.12f, 0.2f);
                to = Quaternion.LookRotation(course.At(tour + 3.2f) - eye);
                look = placed ? Quaternion.Slerp(look, to, Ease(3f, dt)) : to;
                placed = true; S = tour; intro = 0f;
                Set(eye, look, 74f, 0f, narrow, dt);
                return;
            }

            Vector3 nose = turn * Vector3.forward, up = turn * Vector3.up;
            S = d.S;
            if (Goggles && stage == 2 && !d.Done && d.State != State.Tumbling)
            {
                eye = at + nose * 0.10f + up * 0.07f;
                look = turn;
                roll = Mathf.Lerp(roll, bank * 0.5f, Ease(12f, dt));
                placed = false; off = -nose * 0.6f;
                Set(eye, look, 92f + 12f * boost, roll, narrow, dt);
                return;
            }

            if (d.State == State.Tumbling && placed)
            {
                // Watch it fall
                eye = Camera.transform.localPosition;
                look = Quaternion.Slerp(look, Quaternion.LookRotation(at - eye), Ease(5f, dt));
                off = eye - at;
                Set(eye, look, 66f, roll *= Mathf.Exp(-4f * dt), narrow, dt);
                return;
            }

            float far = 1.42f + 0.34f * fast + 0.2f * boost + (narrow ? 0.12f : 0f);
            var spot = Behind(at, far, -nose) + Vector3.up * (0.40f + 0.05f * fast);
            // Partly at where the course goes: it sees round the bend, and steering moves the drone across the picture instead of swinging the house about.
            Vector3 aim = at + Vector3.Lerp(nose, course.Way(d.S + 2.4f), 0.4f).normalized * 2.6f + Vector3.up * 0.10f;
            wide = 68f + 10f * fast + 8f * boost;

            intro = stage == 2 ? Mathf.MoveTowards(intro, 1f, dt * 1.2f) : Mathf.Min(0.92f, intro + dt * 0.36f);
            if (intro < 1f)
            {
                // Round from their face at the very beginning
                float u = Mathf.SmoothStep(0f, 1f, intro), a = Mathf.Lerp(player == 0 ? -158f : 158f, 0f, u);
                var ring = at + turn * (Quaternion.AngleAxis(a, Vector3.up) * new Vector3(0f, 0.30f, -1f)) * Mathf.Lerp(1.15f, far, u);
                spot = Vector3.Lerp(ring, spot, u * u); aim = Vector3.Lerp(at + Vector3.up * 0.04f, aim, u * u);
                wide = Mathf.Lerp(48f, wide, u);
            }
            if (d.Done && won || d.Done && end > 0f)
            {
                end += dt;
                float k = Mathf.SmoothStep(0f, 1f, end / 1.6f), a = 170f * k + end * 14f;
                spot = Vector3.Lerp(spot, at + turn * (Quaternion.AngleAxis(a, Vector3.up) * new Vector3(0f, 0.30f, -1f)) * 1.35f, k);
                aim = Vector3.Lerp(aim, at, k); wide = Mathf.Lerp(wide, 52f, k);
            }

            var want = Out(spot, 0.17f) - at;
            off = placed ? Vector3.Lerp(off, want, Ease(14f, dt)) : want;
            // Something in between: come closer, at once; and back again without any hurry.
            float clear = Mathf.Max(0.28f, Clear(at, at + off, 0.09f));
            room = !placed || clear < room ? Mathf.Lerp(room, clear, placed ? Ease(24f, dt) : 1f) : Mathf.Lerp(room, clear, Ease(3.5f, dt));
            eye = Out(at + off * room + slide, 0.10f);
            to = Quaternion.LookRotation(aim - eye);
            look = placed ? Quaternion.Slerp(look, to, Ease(17f, dt)) : to;
            roll = Mathf.Lerp(roll, bank * 0.22f, Ease(6f, dt));
            placed = true;
            Set(eye, look, wide, roll, narrow, dt);
        }

        void Set(Vector3 eye, Quaternion turn, float wide, float lean, bool narrow, float dt)
        {
            // Fx.Shake moves the camera from wherever it is put.
            Camera.transform.localPosition = eye;
            Camera.transform.localRotation = turn * Quaternion.AngleAxis(lean, Vector3.forward);
            // A tall, narrow window still sees both walls.
            float shape = narrow ? Mathf.Min(1.3f, 1.25f / Mathf.Max(0.3f, Camera.aspect)) : 1f;
            Camera.fieldOfView = Mathf.Min(118f, 2f * Mathf.Atan(Mathf.Tan(wide * 0.5f * Mathf.Deg2Rad) * shape) * Mathf.Rad2Deg);
            post.Rush = Mathf.Clamp01(boost * 0.8f + fast - 0.6f) * 0.8f;
            post.Grain = Goggles ? 0.35f : 0.05f;
            post.Fringe = Goggles ? 0.5f : 0f;
        }

        public void Shake(float much) => Fx.Shake(Camera, much);
    }
}
