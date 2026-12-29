using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>
    /// The driver or the officer: the body the others see, and the hands and lap they see of themselves. How they move is worked out in
    /// CausePose; this only puts the models there. Nothing joins a hand to its body.
    /// </summary>
    public sealed class CauseBody
    {
        sealed class Figure
        {
            public readonly CausePose Pose = new CausePose();
            public readonly Transform[] Joints = new Transform[(int)Bone.Count];
            public readonly GameObject[,] Hands = new GameObject[2, Grasps];
            public readonly List<MeshRenderer> All = new List<MeshRenderer>();

            public void Place()
            {
                for (int i = 0; i < Joints.Length; i++) if (Joints[i] != null) Joints[i].SetPositionAndRotation(Pose.At[i], Pose.Turn[i]);
                for (int s = 0; s < 2; s++)
                {
                    // Only a right hand was modelled.
                    float size = Pose.Size[s];
                    Joints[(int)(s == 0 ? Bone.HandL : Bone.HandR)].localScale = new Vector3(s == 0 ? -size : size, size, size);
                    for (int g = 0; g < Grasps; g++) { bool on = (int)Pose.Hands[s] == g; if (Hands[s, g].activeSelf != on) Hands[s, g].SetActive(on); }
                }
            }

            public void Show(bool on, ShadowCastingMode shadows) { foreach (var r in All) { r.enabled = on; r.shadowCastingMode = shadows; } }
        }

        static readonly Dictionary<Bone, string> models = new Dictionary<Bone, string>
        {
            [Bone.Torso] = "Torso", [Bone.Head] = "Head",
            [Bone.ThighL] = "Thigh", [Bone.ThighR] = "Thigh", [Bone.ShinL] = "Shin", [Bone.ShinR] = "Shin", [Bone.FootL] = "Foot", [Bone.FootR] = "Foot",
        };
        const int Grasps = (int)Grasp.Count;
        static readonly Bone[] none = { }, lap = { Bone.Torso, Bone.ThighL, Bone.ThighR, Bone.ShinL, Bone.ShinR, Bone.FootL, Bone.FootR };

        readonly string file;
        readonly bool officer;
        readonly Figure body, own;
        /// <summary>What they may have in their hands: in the body's, and in those they see themselves.</summary>
        readonly MeshRenderer[] torches = new MeshRenderer[2], packs = new MeshRenderer[2], bars = new MeshRenderer[2];
        readonly MeshRenderer hat, clipped;
        readonly Transform brim;
        bool there = true;
        public CausePose Body => body.Pose;
        /// <summary>What they see of themselves.</summary>
        public CausePose Own => own.Pose;
        /// <summary>What they hold at the moment.</summary>
        public bool Torch, Package, Bar, Hat = true;

        public CauseBody(string file, Transform root, Color color)
        {
            this.file = file;
            officer = file == "Officer";
            body = Make_(file, root, models.Keys);
            own = Make_(file + "'s own hands", root, officer ? none : lap);
            for (int k = 0; k < 2; k++)
            {
                var f = k == 0 ? body : own;
                f.All.Add(packs[k] = Hold("Package", f.Joints[(int)Bone.HandR], CausePose.Pack, Quaternion.Euler(0f, 90f, 90f)));
                if (!officer) continue;
                f.All.Add(torches[k] = Hold("Torch", f.Joints[(int)Bone.HandL], CausePose.Palm, CausePose.TorchLies));
                f.All.Add(bars[k] = Hold("Crowbar", f.Joints[(int)Bone.HandR], CausePose.Palm, Quaternion.LookRotation(CausePose.BarLies, Vector3.right)));
            }
            if (officer)
            {
                brim = CauseLook.Joint("Hat", body.Joints[(int)Bone.Head]);
                body.All.Add(hat = CauseLook.Part(file, "Hat", brim));
                // Clipped to the chest while both hands are busy with the notebook.
                body.All.Add(clipped = Hold("Torch", body.Joints[(int)Bone.Torso], new Vector3(-0.115f, 0.33f, 0.135f), Quaternion.Euler(4f, 0f, 0f)));
            }
            foreach (var f in new[] { body, own }) foreach (var r in f.All) CauseLook.Paint(r, color);
        }

        static MeshRenderer Hold(string part, Transform joint, Vector3 at, Quaternion lies)
        {
            var r = CauseLook.Part("Props", part, joint);
            r.transform.localPosition = at;
            r.transform.localRotation = lies * r.transform.localRotation;
            return r;
        }

        Figure Make_(string name, Transform root, IEnumerable<Bone> bones)
        {
            var f = new Figure();
            var holder = CauseLook.Joint(name, root);
            foreach (var b in bones)
            {
                var j = f.Joints[(int)b] = CauseLook.Joint(b.ToString(), holder);
                var r = CauseLook.Part(file, models[b], j);
                f.All.Add(r);
            }
            for (int s = 0; s < 2; s++)
            {
                var wrist = f.Joints[(int)(s == 0 ? Bone.HandL : Bone.HandR)] = CauseLook.Joint(s == 0 ? "HandL" : "HandR", holder);
                for (int g = 0; g < Grasps; g++) { var r = CauseLook.Part(file, "Hand" + (Grasp)g, wrist); f.All.Add(r); f.Hands[s, g] = r.gameObject; }
            }
            return f;
        }

        /// <summary>After the pose has been worked out.</summary>
        public void Place(bool there) { this.there = there; body.Place(); own.Place(); }

        /// <summary>The hat doesn't fit through a window: it goes from their head to `at`. k: how far it's there.</summary>
        public void Doff(Vector3 at, Quaternion turn, float k)
        {
            var head = body.Joints[(int)Bone.Head];
            brim.SetPositionAndRotation(Vector3.Lerp(head.position, at, k) + Vector3.up * (0.22f * Mathf.Sin(Mathf.PI * k)), Quaternion.Slerp(head.rotation, turn, k));
        }

        /// <summary>Just before a camera draws. inside: it looks out of these eyes, so it sees hands (and a lap, sitting down), and of the body no more than the shadow.</summary>
        public void Seen(bool inside)
        {
            body.Show(there, inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            own.Show(inside && there, ShadowCastingMode.Off);
            for (int k = 0; k < 2; k++)
            {
                packs[k].enabled &= Package;
                if (torches[k] == null) continue;
                torches[k].enabled &= Torch; bars[k].enabled &= Bar;
            }
            if (!officer) return;
            hat.enabled &= Hat; clipped.enabled &= !Torch;
            // Their own torch throws no shadow of itself.
            torches[0].shadowCastingMode = inside ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off;
            if (inside) torches[0].enabled = false;
        }

        /// <summary>Not there at all, for this camera.</summary>
        public void Hide() { body.Show(false, ShadowCastingMode.On); own.Show(false, ShadowCastingMode.Off); }

        /// <summary>Where the torch shines from, and which way it points: as its owner sees it, or as the others do.</summary>
        public Vector3 Tip(bool own, Quaternion gaze, Vector3 eye, out Vector3 way)
        {
            way = gaze * Vector3.forward;
            if (!Torch) return own ? eye + gaze * new Vector3(-0.12f, -0.20f, 0.16f) : body.Pose.At[(int)Bone.Torso] + body.Pose.Turn[(int)Bone.Torso] * new Vector3(-0.115f, 0.33f, 0.295f);
            var p = own ? this.own.Pose : body.Pose;
            int hand = (int)Bone.HandL;
            var palm = p.At[hand] + p.Turn[hand] * new Vector3(0f, CausePose.Palm.y, CausePose.Palm.z);
            var points = p.Turn[hand] * Vector3.right; // the left hand is a mirrored right one
            // It points where they look, whatever the wrist is doing.
            way = (way * 4f + points).normalized;
            return palm + points * 0.165f;
        }
    }
}
