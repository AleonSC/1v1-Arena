using System.Collections.Generic;
using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// One of the two characters. The model comes with its bones and the pose it was made in; everything they do is worked
    /// out here, by turning each bone away from that pose about the character's own axes: x bends forward and back
    /// (positive leans or swings backwards for limbs hanging down), y twists, z tips sideways.
    /// </summary>
    public sealed class DeadAirPerson
    {
        static readonly string[] Names =
        {
            "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR",
        };
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, LegL = 11, ShinL = 12, FootL = 13, LegR = 14, ShinR = 15, FootR = 16;
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        public readonly DeadAirModel Model;
        readonly Transform[] bones = new Transform[Names.Length];
        readonly Quaternion[] rest = new Quaternion[Names.Length];
        readonly Vector3[] turn = new Vector3[Names.Length], want = new Vector3[Names.Length];
        readonly Quaternion[] total = new Quaternion[Names.Length];
        readonly Vector3 hipsAt;
        readonly float legs;
        float stride, sink, sinkWant, dead;
        Vector2 was;
        bool placed;

        public Transform Root => Model.Root;
        public bool Whole { get; private set; }

        public DeadAirPerson(bool operates, Transform parent, Color color)
        {
            Model = DeadAirLook.Add(operates ? "Operator" : "Boarder", parent);
            var found = new Dictionary<string, Transform>();
            foreach (var t in Model.Root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            Whole = true;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!found.TryGetValue(Names[i], out bones[i])) { Whole = false; continue; }
                rest[i] = Quaternion.Inverse(Model.Root.rotation) * bones[i].rotation;
            }
            if (!Whole) { Debug.LogError("A bone is missing from " + Model.Root.name); return; }
            hipsAt = Model.Root.InverseTransformPoint(bones[Hips].position);
            legs = hipsAt.y;
            foreach (var r in Model.Renderers) if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            Model.Tint(color);
        }

        // ---------------------------------------------------------------- posing

        void Set(int bone, float x, float y = 0f, float z = 0f) => want[bone] = new Vector3(x, y, z);

        void Begin(Vector2 at, float yaw, float dt)
        {
            float step = placed ? (at - was).magnitude : 0f;
            if (step > 1.5f) step = 0f;
            was = at;
            placed = true;
            stride += step;
            Model.Root.localPosition = new Vector3(at.x, 0f, at.y);
            Model.Root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            System.Array.Clear(want, 0, want.Length);
            sinkWant = 0f;
        }

        /// <summary>Legs that keep up with the ground. way: which way they move, seen from themselves; low: 0 upright, 1 crouched.</summary>
        void Walk(Vector2 way, float speed, float low)
        {
            float pace = Mathf.Clamp01(speed / 5f), length = Mathf.Lerp(0.95f, 2.1f, pace) * (1f - 0.35f * low), phase = stride / length * Mathf.PI * 2f;
            float back = way.y < -0.3f ? -1f : 1f, side = Mathf.Clamp(way.x, -1f, 1f) * 28f * Mathf.Min(1f, pace * 2f);
            for (int k = 0; k < 2; k++)
            {
                float p = phase * back + k * Mathf.PI, swing = Mathf.Sin(p), lift = Mathf.Max(0f, Mathf.Cos(p));
                int leg = k == 0 ? LegL : LegR;
                float reach = Mathf.Lerp(20f, 46f, pace) * pace01(speed);
                float bend = Mathf.Lerp(18f, 78f, pace) * lift * pace01(speed) + 8f * pace;
                // Crouching: thighs forward, shins back under.
                Set(leg, -swing * reach - 6f * pace - 62f * low, side * 0.6f, side * swing * 0.35f);
                Set(leg + 1, bend + 104f * low);
                Set(leg + 2, -(bend * 0.25f) + 8f * swing * pace01(speed) - 42f * low);
            }
            Set(Hips, 4f * pace + 8f * low, side * 0.5f + Mathf.Sin(phase) * 7f * pace);
            Set(Spine, 5f * pace + 16f * low, -side * 0.3f - Mathf.Sin(phase) * 6f * pace);
            Set(Chest, 4f * pace + 14f * low, -side * 0.2f - Mathf.Sin(phase) * 7f * pace);
            Set(Neck, -4f * pace - 16f * low); Set(Head, -4f * pace - 16f * low);
            sinkWant = 0.36f * low * legs + 0.045f * pace * (1f - Mathf.Abs(Mathf.Cos(phase))) + 0.01f;
            float arms = Mathf.Lerp(12f, 52f, pace) * pace01(speed);
            Set(ArmL, Mathf.Sin(phase) * arms - 10f * low, 0f, 14f); Set(ForeL, -Mathf.Lerp(14f, 78f, pace) - 30f * low);
            Set(ArmR, -Mathf.Sin(phase) * arms - 10f * low, 0f, -14f); Set(ForeR, -Mathf.Lerp(14f, 78f, pace) - 30f * low);
        }
        static float pace01(float speed) => Mathf.Clamp01(speed / 1.2f);

        void End(float dt, float quick)
        {
            float k = 1f - Mathf.Exp(-quick * dt);
            sink = Mathf.Lerp(sink, sinkWant, k);
            for (int i = 0; i < bones.Length; i++)
            {
                turn[i] = new Vector3(Mathf.Lerp(turn[i].x, want[i].x, k), Mathf.Lerp(turn[i].y, want[i].y, k), Mathf.Lerp(turn[i].z, want[i].z, k));
                var own = Quaternion.Euler(turn[i]);
                total[i] = Parent[i] < 0 ? own : total[Parent[i]] * own;
                if (i == Hips) bones[i].position = Model.Root.TransformPoint(hipsAt - Vector3.up * sink);
                bones[i].rotation = Model.Root.rotation * total[i] * rest[i];
            }
        }

        static Vector2 Seen(Vector2 going, float yaw)
        {
            Vector2 ahead = ShipSim.Heading(yaw), right = new Vector2(ahead.y, -ahead.x);
            return new Vector2(Vector2.Dot(going, right), Vector2.Dot(going, ahead));
        }

        public void Boarder(DeadAirState s, float dt)
        {
            if (!Whole) return;
            Begin(s.At, s.Yaw, dt);
            if (s.Outcome == 2) { Adrift(s, dt); return; }
            if (s.Outcome == 3) { Fallen(dt); return; }
            float speed = s.Going.magnitude, low = Mathf.Clamp01(s.Duck);
            Walk(speed > 0.1f ? Seen(s.Going / speed, s.Yaw) : Vector2.up, speed, low);
            float look = Mathf.Clamp(s.Pitch, -50f, 50f), quick = 16f;
            want[Neck].x -= look * 0.4f; want[Head].x -= look * 0.5f;
            if (s.Working >= 0)
            {
                // Both hands on it, and their weight behind them.
                float heave = Mathf.Sin(s.Time * 7f);
                want[Hips].x += 6f; want[Spine].x += 8f + heave * 3f; want[Chest].x += 8f + heave * 3f;
                Set(ArmR, -72f + heave * 9f, -14f, -4f); Set(ForeR, -38f - heave * 12f); Set(ArmL, -76f - heave * 9f, 14f, 4f); Set(ForeL, -34f + heave * 12f);
                Set(LegL, -24f); Set(ShinL, 22f); Set(LegR, 22f); Set(ShinR, 12f);
                sinkWant = 0.07f;
            }
            else if (s.Drag.magnitude > 2f)
            {
                // Losing their footing.
                float wild = Mathf.Clamp01(s.Drag.magnitude / 6f);
                for (int i = ArmL; i <= ForeR; i++) want[i] += new Vector3(Mathf.Sin(s.Time * 11f + i * 2f) * 34f - 40f, 0f, Mathf.Sin(s.Time * 9f + i) * 24f) * wild;
                want[Hips].x -= 22f * wild; want[Chest].x += 18f * wild;
                quick = 30f;
            }
            End(dt, quick);
        }

        /// <summary>Out of the airlock: turning over slowly, arms and legs loose.</summary>
        void Adrift(DeadAirState s, float dt)
        {
            float t = s.Time * 1.3f;
            Set(ArmL, -70f + 20f * Mathf.Sin(t), 0f, 58f); Set(ForeL, -38f); Set(ArmR, -52f - 20f * Mathf.Sin(t), 0f, -66f); Set(ForeR, -46f);
            Set(LegL, -34f, 0f, 10f); Set(ShinL, 48f); Set(LegR, 12f, 0f, -12f); Set(ShinR, 34f); Set(Spine, -8f); Set(Head, -14f);
            End(dt, 5f);
        }

        void Fallen(float dt)
        {
            // Knees first, then face down.
            dead = Mathf.MoveTowards(dead, 1f, dt * 1.5f);
            float k = dead * dead;
            Set(LegL, -10f + 6f * k, 0f, 9f); Set(ShinL, 96f - 70f * k); Set(FootL, 58f); Set(LegR, -20f + 6f * k, 0f, -7f); Set(ShinR, 100f - 52f * k); Set(FootR, 58f);
            Set(ArmL, -30f - 90f * k, 0f, 40f); Set(ForeL, -50f); Set(ArmR, -16f, 0f, -34f); Set(ForeR, -34f); Set(Hips, 88f * k); Set(Spine, 10f); Set(Head, 22f - 40f * k, 30f);
            sinkWant = legs * Mathf.Lerp(0.5f, 0.86f, k);
            End(dt, 12f);
        }

        /// <summary>At the desk, until somebody opens the hatch behind them.</summary>
        public void Operator(DeadAirState s, Vector2 at, float yaw, Vector2 cursor, float dt)
        {
            if (!Whole) return;
            float round = s.Outcome == 1 ? 1f : 0f;
            dead = Mathf.MoveTowards(dead, round, dt * 2.6f);
            float k = Mathf.SmoothStep(0f, 1f, dead);
            Begin(at, yaw + 180f * k, dt);
            Set(LegL, -82f, 0f, 7f); Set(ShinL, 80f); Set(LegR, -82f, 0f, -7f); Set(ShinR, 80f);
            sinkWant = legs - 0.53f;
            // One hand on the ball, the other at the keys.
            Set(Spine, 9f); Set(Chest, 7f); Set(Neck, 2f + (cursor.y - 120f) * 0.03f, (cursor.x - 160f) * 0.04f); Set(Head, 2f, (cursor.x - 160f) * 0.05f);
            Set(ArmR, -34f + (cursor.y - 120f) * 0.02f, -8f + (cursor.x - 160f) * 0.02f, -9f); Set(ForeR, -62f); Set(ArmL, -34f, 16f, 8f); Set(ForeL, -62f + 2f * Mathf.Sin(s.Time * 13f)); 
            if (k > 0f)
            {
                want[Spine] = new Vector3(-10f, 0f, 0f); want[Chest] = new Vector3(-8f, 0f, 0f); want[Neck] = want[Head] = Vector3.zero;
                Set(ArmL, -14f, 0f, -66f); Set(ForeL, -24f, 0f, -96f); Set(ArmR, -14f, 0f, 66f); Set(ForeR, -24f, 0f, 96f);
            }
            End(dt, 13f);
        }
    }
}
