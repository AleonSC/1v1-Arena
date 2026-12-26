using System.Collections.Generic;
using Gap.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gap
{
    /// <summary>
    /// One tourist in a hurry: the body the other one sees, and the arms they see of themselves. How it moves is worked out in
    /// GapPose; this only puts the models there.
    /// </summary>
    public sealed class GapBody
    {
        /// <summary>A part of the body. Hands come in three shapes, of which one is shown.</summary>
        sealed class Figure
        {
            public readonly GapPose Pose = new GapPose();
            public readonly Transform[] Joints = new Transform[(int)Bone.Count];
            public readonly GameObject[,] Hands = new GameObject[2, 3];
            public readonly List<Renderer> All = new List<Renderer>();

            public void Place()
            {
                for (int i = 0; i < Joints.Length; i++) if (Joints[i] != null) Joints[i].SetPositionAndRotation(Pose.At[i], Pose.Turn[i]);
                for (int s = 0; s < 2; s++) for (int g = 0; g < 3; g++) { bool on = (int)Pose.Hands[s] == g; if (Hands[s, g].activeSelf != on) Hands[s, g].SetActive(on); }
            }

            public void Show(bool on, ShadowCastingMode shadows)
            {
                foreach (var r in All) { r.enabled = on; r.shadowCastingMode = shadows; }
            }
        }

        static readonly Dictionary<Bone, string> models = new Dictionary<Bone, string>
        {
            [Bone.Torso] = "Torso", [Bone.Head] = "Head", [Bone.UpperArmL] = "UpperArm", [Bone.UpperArmR] = "UpperArm", [Bone.ForearmL] = "Forearm", [Bone.ForearmR] = "Forearm",
            [Bone.ThighL] = "Thigh", [Bone.ThighR] = "Thigh", [Bone.ShinL] = "Shin", [Bone.ShinR] = "Shin", [Bone.FootL] = "Foot", [Bone.FootR] = "Foot",
        };

        readonly int who;
        readonly Figure body, arms;
        bool gone;

        public GapBody(int who, Transform root)
        {
            this.who = who;
            body = Build("Tourist " + (who + 1), root, models.Keys);
            arms = Build("Arms " + (who + 1), root, new[] { Bone.UpperArmL, Bone.UpperArmR, Bone.ForearmL, Bone.ForearmR });
        }

        Figure Build(string name, Transform root, IEnumerable<Bone> bones)
        {
            var f = new Figure();
            var holder = new GameObject(name).transform;
            holder.SetParent(root, false);
            GameObject Copy(string part, Transform joint)
            {
                var r = GapLook.Copy("Tourist", part, joint);
                GapLook.Paint(r, Color.white, 0f, Make.PlayerColors[who], 0f);
                f.All.Add(r);
                return r.gameObject;
            }
            Transform Joint(Bone b)
            {
                var j = new GameObject(b.ToString()).transform;
                j.SetParent(holder, false);
                return f.Joints[(int)b] = j;
            }
            foreach (var b in bones) Copy(models[b], Joint(b));
            for (int s = 0; s < 2; s++)
            {
                var wrist = Joint(s == 0 ? Bone.HandL : Bone.HandR);
                for (int g = 0; g < 3; g++) f.Hands[s, g] = Copy("Hand" + (Grasp)g, wrist);
                if (s == 0) wrist.localScale = new Vector3(-1f, 1f, 1f); // only a right hand was modelled
            }
            return f;
        }

        static Vector3 Spot(GapState s, int slot) => s.Is(slot) ? s.At[slot] : Vector3.zero;
        static Quaternion Face(GapState s, int slot) => s.Is(slot) ? s.Turn[slot] : Quaternion.identity;

        /// <summary>gone: behind the door of the outhouse.</summary>
        public void Update(GapState s, bool gone, float dt)
        {
            var m = s.Men[who];
            this.gone = gone;
            body.Pose.Lost = s.Outcome == 2 - who;
            body.Pose.Body(m, s.Load(who), Spot(s, m.Held), Face(s, m.Held), Mathf.Clamp01(1f - s.Clock / Rules.Seconds), s.Time, dt);
            body.Place();
        }

        public void Arms(GapState s, GapEye eye, float dt)
        {
            var m = s.Men[who];
            arms.Pose.Arms(m, s.Load(who), Spot(s, m.Held), Face(s, m.Held), eye.At, eye.Turn, s.Time, dt);
            arms.Place();
        }

        /// <summary>Just before a camera draws. mine: it looks out of this one's eyes, so it sees arms, and of the body no more than the shadow.</summary>
        public void Seen(bool mine)
        {
            body.Show(!gone, mine ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            arms.Show(mine && !gone, ShadowCastingMode.Off);
        }
    }
}
