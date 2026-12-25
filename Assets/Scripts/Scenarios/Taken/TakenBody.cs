using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abduction
{
    /// <summary>
    /// A farmer or an alien: the body the others see, the arms they see of themselves, and the shape the heat pulse leaves behind.
    /// How they move is worked out in TakenPose; this only puts the models there.
    /// </summary>
    public sealed class TakenBody
    {
        sealed class Figure
        {
            public readonly TakenPose Pose;
            public readonly Transform[] Joints = new Transform[(int)Bone.Count];
            public readonly GameObject[,] Hands = new GameObject[2, 3];
            public readonly List<MeshRenderer> All = new List<MeshRenderer>();
            public Figure(TakenPose pose) { Pose = pose; }

            public void Place()
            {
                for (int i = 0; i < Joints.Length; i++) if (Joints[i] != null) Joints[i].SetPositionAndRotation(Pose.At[i], Pose.Turn[i]);
                for (int s = 0; s < 2; s++) for (int g = 0; g < 3; g++) { bool on = (int)Pose.Hands[s] == g; if (Hands[s, g].activeSelf != on) Hands[s, g].SetActive(on); }
            }

            public void Show(bool on, ShadowCastingMode shadows) { foreach (var r in All) { r.enabled = on; r.shadowCastingMode = shadows; } }
        }

        static readonly Dictionary<Bone, string> models = new Dictionary<Bone, string>
        {
            [Bone.Torso] = "Torso", [Bone.Head] = "Head", [Bone.UpperArmL] = "UpperArm", [Bone.UpperArmR] = "UpperArm", [Bone.ForearmL] = "Forearm", [Bone.ForearmR] = "Forearm",
            [Bone.ThighL] = "Thigh", [Bone.ThighR] = "Thigh", [Bone.ShinL] = "Shin", [Bone.ShinR] = "Shin", [Bone.FootL] = "Foot", [Bone.FootR] = "Foot",
        };
        static readonly Bone[] armBones = { Bone.UpperArmL, Bone.UpperArmR, Bone.ForearmL, Bone.ForearmR };

        readonly string file;
        readonly Figure body, arms, ghost;
        readonly MeshRenderer[] torches = new MeshRenderer[2], guns = new MeshRenderer[2];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool there = true, torch, gun;
        public TakenPose Body => body.Pose;
        public TakenPose Arms => arms.Pose;
        public bool Shown => there;

        public TakenBody(string file, Transform root, Color color, TakenPose.Build build)
        {
            this.file = file;
            body = Make_(file, root, models.Keys, new TakenPose(build), "TakenSolid");
            arms = Make_(file + "'s arms", root, armBones, new TakenPose(build), "TakenSolid");
            bool farmer = file == "Farmer";
            if (farmer) ghost = Make_("Warmth", root, models.Keys, body.Pose, "TakenGhost");
            foreach (var f in new[] { body, arms })
            {
                if (farmer)
                {
                    int k = f == body ? 0 : 1;
                    f.All.Add(torches[k] = TakenLook.Part("Props", "Torch", f.Joints[(int)Bone.HandL]));
                    f.All.Add(guns[k] = TakenLook.Part("Props", "Gun", f.Joints[(int)Bone.HandR]));
                    Hold(torches[k], TakenPose.TorchLies); Hold(guns[k], TakenPose.GunLies);
                }
                foreach (var r in f.All) TakenLook.Paint(r, color, 1f, farmer ? 1f : 0.55f);
            }
            if (ghost != null) { foreach (var r in ghost.All) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; } }
        }

        static void Hold(MeshRenderer r, Quaternion lies)
        {
            r.transform.localPosition = TakenPose.Palm;
            r.transform.localRotation = lies * r.transform.localRotation;
        }

        Figure Make_(string name, Transform root, IEnumerable<Bone> bones, TakenPose pose, string shader)
        {
            var f = new Figure(pose);
            var holder = TakenLook.Joint(name, root);
            foreach (var b in bones)
            {
                var j = f.Joints[(int)b] = TakenLook.Joint(b.ToString(), holder);
                f.All.Add(TakenLook.Part(file, models[b], j, shader));
                if (file == "Alien" && b == Bone.ForearmR) f.All.Add(TakenLook.Part(file, "Emitter", j, shader)); // what the ray comes out of
            }
            for (int s = 0; s < 2; s++)
            {
                var wrist = f.Joints[(int)(s == 0 ? Bone.HandL : Bone.HandR)] = TakenLook.Joint(s == 0 ? "HandL" : "HandR", holder);
                for (int g = 0; g < 3; g++) { var r = TakenLook.Part(file, "Hand" + (Grasp)g, wrist, shader); f.All.Add(r); f.Hands[s, g] = r.gameObject; }
                if (s == 0) wrist.localScale = new Vector3(-1f, 1f, 1f); // only a right hand was modelled
            }
            return f;
        }

        /// <summary>After the pose has been worked out. there: it can be seen at all; torch, gun: whether they are in their hands.</summary>
        public void Place(bool there, bool torch = false, bool gun = false)
        {
            this.there = there; this.torch = torch; this.gun = gun;
            body.Place(); arms.Place();
            if (ghost != null) ghost.Place();
        }

        /// <summary>
        /// Just before a camera draws. inside: it looks out of these eyes, so it sees arms, and of the body no more than the shadow.
        /// warm: what shows through walls.
        /// </summary>
        public void Seen(bool inside, float warm = 0f)
        {
            body.Show(there, inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            arms.Show(inside && there, ShadowCastingMode.Off);
            for (int k = 0; k < 2; k++) if (torches[k] != null) { torches[k].enabled &= torch; guns[k].enabled &= gun; }
            if (ghost == null) return;
            ghost.Show(warm > 0.01f && there, ShadowCastingMode.Off);
            if (warm <= 0.01f || !there) return;
            block.SetVector("_Color", new Vector4(1f, 0.42f, 0.30f, 0.8f * warm));
            foreach (var r in ghost.All) r.SetPropertyBlock(block);
        }

        /// <summary>Where the torch or the ray's emitter is, and which way it points: as its owner sees it, or as the others do.</summary>
        public Vector3 Tip(bool own, bool left, out Vector3 way)
        {
            var p = own ? arms.Pose : body.Pose;
            int hand = (int)(left ? Bone.HandL : Bone.HandR), fore = (int)(left ? Bone.ForearmL : Bone.ForearmR);
            if (file == "Alien") { way = p.Turn[fore] * Vector3.forward; return p.At[fore] + p.Turn[fore] * new Vector3(0f, 0.056f, 0.42f); }
            var palm = p.At[hand] + p.Turn[hand] * TakenPose.Palm;
            if (left) { way = p.Turn[hand] * Vector3.right; return palm + way * 0.115f; } // the left hand is a mirrored right one
            var gun = p.Turn[hand] * TakenPose.GunLies;
            way = gun * Vector3.forward;
            return palm + gun * TakenPose.Muzzle;
        }
    }
}
