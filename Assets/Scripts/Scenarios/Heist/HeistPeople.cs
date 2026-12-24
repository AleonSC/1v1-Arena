using System.Collections.Generic;
using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>
    /// One of the two characters. The model comes with its bones and the pose it was made in; everything they do is worked
    /// out here, by turning each bone away from that pose about the character's own axes: x bends forward and back
    /// (positive leans or swings backwards for limbs hanging down), y twists, z tips sideways.
    /// </summary>
    public sealed class HeistPerson
    {
        static readonly string[] Names =
        {
            "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR",
        };
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, LegL = 11, ShinL = 12, FootL = 13, LegR = 14, ShinR = 15, FootR = 16;
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        public readonly HeistModel Model;
        readonly Transform[] bones = new Transform[Names.Length];
        readonly Quaternion[] rest = new Quaternion[Names.Length];
        readonly Vector3[] turn = new Vector3[Names.Length], want = new Vector3[Names.Length];
        readonly Quaternion[] total = new Quaternion[Names.Length];
        readonly Vector3 hipsAt;
        readonly float legs;
        readonly bool guard;
        readonly HeistModel torch, pistol, cutter, tablet;
        float stride, wild, sink, sinkWant;
        Vector2 was;
        bool placed;

        public Transform Root => Model.Root;
        public bool Whole { get; private set; }

        public HeistPerson(bool guard, Transform parent, Color color)
        {
            this.guard = guard;
            Model = HeistLook.Add(guard ? "Guard" : "Thief", parent);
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

            if (guard)
            {
                torch = Hold("Torch", HandL); pistol = Hold("Pistol", HandR); tablet = Hold("Tablet", HandR);
                pistol.Tint(color);
            }
            else
            {
                cutter = Hold("Cutter", HandR);
                var bag = HeistLook.Add("Bag", null);
                Hang(bag, Chest, new Vector3(0f, 1.34f, -0.1f), Quaternion.identity);
            }
            Model.Tint(color);
        }

        /// <summary>Fixes something to a bone, given where it is on the character as it was made.</summary>
        void Hang(HeistModel thing, int bone, Vector3 at, Quaternion turned)
        {
            thing.Root.position = Model.Root.TransformPoint(at);
            thing.Root.rotation = Model.Root.rotation * turned;
            thing.Root.SetParent(bones[bone], true);
            foreach (var r in thing.Renderers) Model.Add("Held", r);
        }

        HeistModel Hold(string name, int hand)
        {
            var thing = HeistLook.Add(name, null);
            // In the fist, pointing the way the fingers would if the arm were straight.
            var palm = Model.Root.InverseTransformPoint(bones[hand].position) + new Vector3(hand == HandL ? -0.035f : 0.035f, -0.085f, 0.03f);
            Hang(thing, hand, palm, Quaternion.Euler(90f, 0f, 0f));
            return thing;
        }

        /// <summary>Where the torch's light starts, and the muzzle.</summary>
        public Vector3 TorchAt => torch.Root.position;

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
            wild = Mathf.Max(0f, wild - dt);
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
            Vector2 ahead = HeistSim.Heading(yaw), right = new Vector2(ahead.y, -ahead.x);
            return new Vector2(Vector2.Dot(going, right), Vector2.Dot(going, ahead));
        }

        public void Thief(HeistState s, float dt)
        {
            if (!Whole) return;
            Begin(s.At, s.Yaw, dt);
            if (s.Outcome == 2) { Caught(s, dt); return; }
            float speed = s.Going.magnitude, low = s.Slide > 0f ? 0f : Mathf.Clamp01(s.Duck);
            var way = speed > 0.1f ? Seen(s.Going / speed, s.Yaw) : Vector2.up;
            Walk(way, speed, low);
            float look = Mathf.Clamp(s.Pitch, -50f, 50f);
            want[Neck].x -= look * 0.4f; want[Head].x -= look * 0.5f;
            float quick = 18f;
            if (s.Slide > 0f)
            {
                // Down on one hip, leading foot out.
                Set(Hips, -52f, 18f); Set(Spine, 12f); Set(Chest, 16f); Set(Neck, 14f); Set(Head, 12f);
                Set(LegL, -46f, 0f, 4f); Set(ShinL, 14f); Set(FootL, -10f); Set(LegR, -58f, 0f, -14f); Set(ShinR, 96f); Set(FootR, 20f);
                Set(ArmL, -70f, 0f, 30f); Set(ForeL, -50f); Set(ArmR, 62f, 0f, -40f); Set(ForeR, -18f);
                sinkWant = legs - 0.24f;
                quick = 26f;
            }
            else if (s.Cutting >= 0 || s.Forcing >= 0)
            {
                bool door = s.Forcing >= 0;
                float saw = Mathf.Sin(s.Time * (door ? 21f : 9f));
                want[Spine].x += 8f; want[Chest].x += 10f;
                Set(ArmR, -72f + saw * (door ? 8f : 3f), -16f, -6f); Set(ForeR, -34f - saw * 8f); Set(HandR, -14f + saw * 10f);
                Set(ArmL, -66f, 22f, 8f); Set(ForeL, -42f); Set(HandL, -20f);
                want[Head].x += 10f;
            }
            if (s.Stun > 0f)
            {
                // Full of electricity.
                for (int i = 0; i < want.Length; i++) want[i] += new Vector3(Mathf.PerlinNoise(s.Time * 31f, i * 7.3f) - 0.5f, 0f, Mathf.PerlinNoise(i * 3.1f, s.Time * 29f) - 0.5f) * 46f * Mathf.Clamp01(s.Stun * 2f);
                quick = 40f;
            }
            cutter.Shown = s.Cutting >= 0;
            End(dt, quick);
        }

        /// <summary>Down on their knees, hands up, facing the guard.</summary>
        void Caught(HeistState s, float dt)
        {
            Model.Root.localRotation = Quaternion.Euler(0f, HeistSim.Bearing(s.GuardAt - s.At), 0f);
            Set(LegL, -6f, 0f, 5f); Set(ShinL, 96f); Set(FootL, 58f); Set(LegR, -6f, 0f, -5f); Set(ShinR, 96f); Set(FootR, 58f);
            Set(Spine, 8f); Set(Chest, 6f); Set(Neck, 6f); Set(Head, 10f);
            Set(ArmL, -14f, 0f, -66f); Set(ForeL, -24f, 0f, -96f); Set(ArmR, -14f, 0f, 66f); Set(ForeR, -24f, 0f, 96f);
            sinkWant = legs * 0.5f;
            cutter.Shown = false;
            End(dt, 9f);
        }

        public void Guard(HeistState s, float dt)
        {
            if (!Whole) return;
            Begin(s.GuardAt, s.GuardYaw, dt);
            float speed = s.GuardGoing.magnitude;
            Walk(speed > 0.1f ? Seen(s.GuardGoing / speed, s.GuardYaw) : Vector2.up, speed, 0f);
            float look = Mathf.Clamp(s.GuardPitch, -50f, 50f), quick = 16f;
            want[Neck].x -= look * 0.4f; want[Head].x -= look * 0.5f;
            // The torch held up in the left hand, the dart gun in the right.
            Set(ArmL, -46f - look * 0.6f, 6f, 10f); Set(ForeL, -44f - look * 0.4f);
            if (Rules.DartWait - s.DartWait < 0.5f && s.DartWait > 0f) { Set(ArmR, -86f - look, -10f, -4f); Set(ForeR, -4f); quick = 40f; }
            if (s.OnScreens)
            {
                Set(ArmR, -34f, -18f, -4f); Set(ForeR, -82f); want[Neck].x = 18f; want[Head].x = 22f;
            }
            pistol.Shown = !s.OnScreens; tablet.Shown = s.OnScreens;
            if (s.Lunge > 0f)
            {
                Set(Hips, 22f); Set(Spine, 14f); Set(Chest, 14f); Set(Neck, -22f); Set(Head, -24f);
                Set(ArmL, -112f, 0f, 14f); Set(ForeL, -12f); Set(ArmR, -112f, 0f, -14f); Set(ForeR, -12f);
                Set(LegL, -64f); Set(ShinL, 40f); Set(LegR, 40f); Set(ShinR, 22f);
                sinkWant = 0.14f;
                quick = 30f;
            }
            else if (s.Stumble > 0f)
            {
                want[Hips].x += 18f; want[Spine].x += 16f; want[Chest].x += 14f;
                Set(ArmL, -48f, 0f, 46f); Set(ArmR, -30f, 0f, -52f); Set(ForeL, -26f); Set(ForeR, -30f);
            }
            if (s.Dazed > 0f)
            {
                // Arms over the eyes, staggering.
                float sway = Mathf.Sin(s.Time * 4.4f);
                want[Hips] += new Vector3(6f, sway * 10f, sway * 5f); want[Spine] += new Vector3(12f, 0f, -sway * 6f); want[Chest].x += 12f;
                Set(ArmL, -96f, 40f, -6f); Set(ForeL, -96f); Set(ArmR, -96f, -40f, 6f); Set(ForeR, -96f); Set(Neck, 16f); Set(Head, 20f);
                sinkWant += 0.08f;
            }
            torch.Glow("Light", Color.white, s.Torch ? 5f : 0f);
            End(dt, quick);
        }
    }
}
