using System.Collections.Generic;
using Dump.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dump
{
    /// <summary>
    /// One diver: the body the other one sees, and the arms they see of themselves. How it moves is worked out in DumpPose; this
    /// only puts the models there.
    /// </summary>
    public sealed class DumpBody
    {
        /// <summary>A part of the body. Hands come in three shapes, of which one is shown.</summary>
        sealed class Figure
        {
            public readonly DumpPose Pose = new DumpPose();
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

        public DumpBody(int who, Transform root)
        {
            this.who = who;
            body = Build("Diver " + (who + 1), root, models.Keys);
            arms = Build("Arms " + (who + 1), root, new[] { Bone.UpperArmL, Bone.UpperArmR, Bone.ForearmL, Bone.ForearmR });
        }

        Figure Build(string name, Transform root, IEnumerable<Bone> bones)
        {
            var f = new Figure();
            var parts = DumpLook.Add("Diver", root);
            Transform holder = null;
            MeshRenderer Copy(string part, Transform joint)
            {
                if (!parts.TryGetValue(part, out var r)) { Debug.LogError("The diver has no " + part); return null; }
                if (holder == null) { holder = r.transform; while (holder.parent != root) holder = holder.parent; holder.name = name; }
                // The file's own turn stays on the copy.
                var c = Object.Instantiate(r, r.transform.parent);
                c.name = part;
                c.transform.SetParent(joint, true);
                DumpLook.Quiet(c);
                DumpLook.Paint(c, Make.PlayerColors[who]);
                f.All.Add(c);
                return c;
            }
            Transform Joint(Bone b)
            {
                var j = new GameObject(b.ToString()).transform;
                j.SetParent(root, false);
                return f.Joints[(int)b] = j;
            }
            foreach (var b in bones) Copy(models[b], Joint(b));
            for (int s = 0; s < 2; s++)
            {
                var wrist = Joint(s == 0 ? Bone.HandL : Bone.HandR);
                for (int g = 0; g < 3; g++) f.Hands[s, g] = Copy("Hand" + (Grasp)g, wrist)?.gameObject;
                if (s == 0) wrist.localScale = new Vector3(-1f, 1f, 1f); // only a right hand was modelled
            }
            foreach (var r in parts.Values) Object.Destroy(r.gameObject);
            if (holder != null) foreach (var j in f.Joints) if (j != null) j.SetParent(holder, true);
            return f;
        }

        Kind InHand(DumpState s) => s.Divers[who].Item >= 0 && s.Divers[who].Item < s.Kinds.Length ? s.Kinds[s.Divers[who].Item] : Kind.Can;

        public void Update(DumpState s, float dt)
        {
            body.Pose.Won = s.Outcome == who + 1; body.Pose.Lost = s.Outcome == 2 - who;
            body.Pose.Body(s.Divers[who], s.Divers[1 - who], InHand(s), s.Time, dt);
            body.Place();
        }

        public void Arms(DumpState s, DumpEye eye, float dt)
        {
            arms.Pose.Arms(s.Divers[who], s.Divers[1 - who], InHand(s), eye.At, eye.Turn, s.Time, dt);
            arms.Place();
        }

        /// <summary>Just before a camera draws. mine: it looks out of this one's eyes, so it sees arms, and of the body no more than the shadow.</summary>
        public void Seen(bool mine)
        {
            body.Show(true, mine ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            arms.Show(mine, ShadowCastingMode.Off);
        }

        public Vector3 Hips => body.Pose.At[(int)Bone.Torso];
    }
}
