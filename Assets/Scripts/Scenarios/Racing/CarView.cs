using System.Collections.Generic;
using Racing.Procedural;
using Racing.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Racing
{
    /// <summary>Draws one car: position, body lean, wheels, boost flames, light trails and the rubber it leaves behind.</summary>
    public sealed class CarView
    {
        public readonly Transform Root;
        public Vector3 Velocity { get; private set; }
        /// <summary>Metres right of the centre line.</summary>
        public float Side { get; private set; }
        readonly Transform body;
        readonly Transform[] wheels = new Transform[4];
        readonly Transform[] flames = new Transform[2];
        readonly TrailRenderer[] trails = new TrailRenderer[2];
        readonly TrailRenderer[] marks = new TrailRenderer[4];
        float spin, flame, dip, wasLift;

        public CarView(Look look, Material trailMaterial, Material flameMaterial, Material rubber, int index, Transform parent)
        {
            Root = new GameObject("Car " + index).transform;
            Root.SetParent(parent, false);
            var overrides = new Dictionary<Surface, Material>
            {
                [Surface.Paint] = look.Lit(Look.Paints[index], 0.45f, 0.86f, Color.black),
                [Surface.Glow] = look.Lit(Color.black, 0, 0, (index % 2 == 0 ? Look.Cyan : Look.Pink) * 4f),
            };
            body = look.Spawn("Body", CarMesh.Body(), Root, true, overrides).transform;
            var wheelMesh = CarMesh.Wheel();
            for (int i = 0; i < 4; i++)
            {
                Vector3 hub = CarMesh.Wheels[i];
                wheels[i] = look.Spawn("Wheel", wheelMesh, Root).transform;
                wheels[i].localPosition = hub;

                marks[i] = Trail(Root, new Vector3(hub.x, 0.04f, hub.z), rubber, 4f, 0.26f, 0.26f);
                marks[i].transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
                marks[i].alignment = LineAlignment.TransformZ; // flat on the road
                marks[i].startColor = new Color(0.01f, 0.01f, 0.012f, 0.6f);
                marks[i].endColor = new Color(0.01f, 0.01f, 0.012f, 0f);
            }
            var flameOverrides = new Dictionary<Surface, Material> { [Surface.Glow] = flameMaterial };
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                flames[i] = look.Spawn("Flame", CarMesh.Flame(), body, false, flameOverrides).transform;
                flames[i].localPosition = new Vector3(side * 0.30f, 0.40f, -2.32f);
                trails[i] = Trail(body, new Vector3(side * 0.80f, 0.70f, -2.28f), trailMaterial, 0.16f, 0.09f, 0f);
                trails[i].startColor = new Color(1f, 0.10f, 0.08f, 0.8f);
                trails[i].endColor = new Color(1f, 0.05f, 0.25f, 0f);
            }
        }

        static TrailRenderer Trail(Transform parent, Vector3 at, Material material, float seconds, float startWidth, float endWidth)
        {
            var go = new GameObject("Trail");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = material;
            t.time = seconds;
            t.startWidth = startWidth;
            t.endWidth = endWidth;
            t.minVertexDistance = 0.8f;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.emitting = false;
            return t;
        }

        /// <summary>Call after moving a car back to the grid so nothing streaks across the map.</summary>
        public void Reset()
        {
            foreach (var t in trails) Stop(t);
            foreach (var t in marks) Stop(t);
            flame = dip = wasLift = 0;
        }

        static void Stop(TrailRenderer t)
        {
            t.emitting = false;
            t.Clear();
        }

        public void Update(Track track, in CarState car, float dt, float time)
        {
            CarPose pose = car.pose;
            Side = pose.x;
            Frame f = track.At(pose.progress);
            Vector3 up = f.up;
            Root.SetPositionAndRotation(f.Point(pose.x, pose.y),
                Quaternion.LookRotation(f.forward, up) * Quaternion.Euler(0, pose.yaw * Mathf.Rad2Deg, 0));
            Velocity = f.forward * car.along + f.right * car.side + up * car.lift;

            if (dt <= 0) return;
            float speed = car.Speed;
            if (wasLift < -4f && !car.airborne) dip = Mathf.Max(dip, Mathf.Clamp(-wasLift * 0.012f, 0, 0.12f)); // just landed
            wasLift = car.airborne ? car.lift : 0;
            dip = Damp(dip, 0, 9f, dt);
            float rumble = Mathf.Sin(time * 71f) * (0.004f + 0.01f * car.Slide) * Mathf.Clamp01(speed / 80f);
            body.localRotation = Quaternion.Euler(pose.pitch * Mathf.Rad2Deg, 0, -pose.roll * Mathf.Rad2Deg);
            body.localPosition = new Vector3(0, rumble - dip, 0);

            spin = Mathf.Repeat(spin + car.Forward / CarMesh.WheelRadius * Mathf.Rad2Deg * dt, 360f);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                wheels[i].localRotation = Quaternion.Euler(0, front ? pose.wheel * Mathf.Rad2Deg : 0, 0) * Quaternion.Euler(spin, 0, 0);
                marks[i].emitting = !car.airborne && speed > 8f && (front ? car.frontSlide : car.rearSlide) > 0.3f;
            }

            flame = Damp(flame, car.boosting ? 1 : 0, car.boosting ? 18f : 9f, dt);
            for (int i = 0; i < 2; i++)
            {
                bool on = flame > 0.02f;
                if (flames[i].gameObject.activeSelf != on) flames[i].gameObject.SetActive(on);
                float flicker = 0.85f + 0.15f * Mathf.Sin(time * 93f + i * 2f);
                flames[i].localScale = new Vector3(1.25f, 1.25f, 2.6f * flicker) * flame;
                trails[i].emitting = speed > 35f;
            }
        }

        public static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - Mathf.Exp(-rate * dt));
    }
}
