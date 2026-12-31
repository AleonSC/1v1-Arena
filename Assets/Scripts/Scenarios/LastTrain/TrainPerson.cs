using System.Collections.Generic;
using UnityEngine;

namespace Train
{
    /// <summary>One gunslinger on screen, with their revolver, their hat and the skirts of their coat. Every bone goes where the TrainPose says.</summary>
    public sealed class TrainPerson
    {
        const int Head = (int)Bone.Head, HandL = (int)Bone.HandL, HandR = (int)Bone.HandR, FootL = (int)Bone.FootL, FootR = (int)Bone.FootR;

        readonly Transform root, gun, hammer, cylinder, hat, bullet;
        readonly Renderer[] skins;
        readonly Transform[] bones = new Transform[TrainPose.Bones];
        readonly Vector3[] from = new Vector3[TrainPose.Bones];
        readonly Quaternion[] rest = new Quaternion[TrainPose.Bones]; // from the bone's directions to its own turn
        readonly TrainCoat coat;
        readonly Mesh cloth;
        readonly Renderer skirts;
        readonly bool whole = true;
        float flash, spun, flown = -1f; // seconds since the hat came off
        Vector3 hatWay, hatAt;
        Quaternion hatTurn;
        Quaternion headRest = Quaternion.identity;
        bool lit, seen, shown = true;

        public TrainPerson(int who, Transform parent)
        {
            root = TrainLook.Add(who == 0 ? "GunmanRed" : "GunmanBlue", parent, TrainLook.Goes.Self, who, true);
            gun = TrainLook.Add("Colt", parent, TrainLook.Goes.Self);
            cylinder = TrainLook.Joint(gun, "Cylinder", new Vector3(0f, 0.057f, 0.07f));
            hammer = TrainLook.Joint(gun, "Hammer", new Vector3(0f, 0.066f, -0.004f));
            hat = TrainLook.Add(who == 0 ? "HatRed" : "HatBlue", parent, TrainLook.Goes.Self, who, true);
            bullet = TrainLook.Add("Bullet", parent, TrainLook.Goes.Self);
            var found = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            for (int i = 0; i < bones.Length; i++)
                if (!found.TryGetValue(((Bone)i).ToString(), out bones[i])) { whole = false; Debug.LogError("The gunman has no bone called " + (Bone)i); }
            if (whole) Learn();
            skins = root.GetComponentsInChildren<Renderer>();
            foreach (var r in skins) if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
            coat = new TrainCoat(who);
            cloth = new Mesh { name = "Coat", vertices = coat.Spots, normals = coat.Flat, colors = TrainCoat.Colors(), triangles = TrainCoat.Triangles() };
            cloth.MarkDynamic();
            skirts = TrainLook.Shape("Coat", parent, cloth, TrainLook.Solid(TrainLook.Coat(who), TrainLook.Goes.Self, true));
        }

        /// <summary>Which way each bone runs on the model as it was made, and which way it bends there.</summary>
        void Learn()
        {
            for (int i = 0; i < bones.Length; i++) from[i] = root.InverseTransformPoint(bones[i].position);
            headRest = Quaternion.Inverse(root.rotation) * bones[Head].rotation;
            for (int i = 0; i < bones.Length; i++)
            {
                // The ends point where people.py's do.
                bool hand = i == HandL || i == HandR, foot = i == FootL || i == FootR, arm = i >= (int)Bone.ArmL && i < (int)Bone.LegL;
                var along = (i == Head ? Vector3.up : hand ? new Vector3(i == HandL ? -0.05f : 0.05f, -0.14f, 0.015f) : foot ? new Vector3(0f, -0.065f, 0.17f) : from[i + 1] - from[i]).normalized;
                var pole = TrainPose.Square(hand ? Vector3.forward : arm ? Vector3.back : foot ? Vector3.up : Vector3.forward, along);
                rest[i] = Quaternion.Inverse(Quaternion.LookRotation(along, pole)) * Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
        }

        /// <summary>There or not: all of them, whatever they hold and wear.</summary>
        public void Show(bool on)
        {
            if (shown == on) return;
            shown = on;
            root.gameObject.SetActive(on); gun.gameObject.SetActive(on); hat.gameObject.SetActive(on); skirts.gameObject.SetActive(on);
            if (!on) bullet.gameObject.SetActive(false);
        }

        /// <summary>What their eyes do, after an Update: see TrainLook.Face.</summary>
        public void Stare(float aside, float down, float tight, float shut)
        {
            if (!whole) return;
            var turn = bones[Head].rotation * Quaternion.Inverse(headRest);
            TrainLook.Face(turn, bones[Head].position - turn * from[Head], new Vector4(aside, down, tight, shut));
        }

        public void Hit() => flash = 0.07f;

        /// <summary>wind: which way the air goes, and how fast. hatted: whether nobody has shot the hat off yet.</summary>
        public void Update(TrainPose p, bool hatted, Vector3 wind, float dt)
        {
            gun.localPosition = p.GunAt;
            gun.localRotation = Quaternion.LookRotation(p.GunAim, p.GunTop);
            hammer.localRotation = Quaternion.Euler(-38f * p.Hammer, 0f, 0f);
            cylinder.localRotation = Quaternion.Euler(0f, 0f, p.Cylinder);
            if (bullet.gameObject.activeSelf != p.Loading) bullet.gameObject.SetActive(p.Loading);
            if (p.Loading)
            {
                bullet.localPosition = p.Fingers;
                bullet.localRotation = Quaternion.LookRotation(Vector3.up, p.GunAim);
            }
            Hat(p, hatted, wind, dt);
            if (!whole) return;
            for (int i = 0; i < bones.Length; i++)
                bones[i].SetPositionAndRotation(root.TransformPoint(p.From[i]), root.rotation * Quaternion.LookRotation((p.To[i] - p.From[i]).normalized, p.Pole[i]) * rest[i]);
            coat.Update(p, wind, dt);
            cloth.vertices = coat.Spots; cloth.normals = coat.Flat; cloth.RecalculateBounds();

            flash = Mathf.MoveTowards(flash, 0f, dt);
            if (flash > 0f == lit) return;
            lit = flash > 0f;
            foreach (var r in skins) TrainLook.Flashed(r, lit);
            TrainLook.Flashed(skirts, lit);
        }

        /// <summary>On the head, or on its way to wherever hats go.</summary>
        void Hat(TrainPose p, bool hatted, Vector3 wind, float dt)
        {
            if (hatted)
            {
                seen = true; flown = -1f;
                if (!hat.gameObject.activeSelf) hat.gameObject.SetActive(true);
                hat.localPosition = hatAt = p.HatAt; hat.localRotation = hatTurn = p.HatTurn;
                return;
            }
            if (flown < 0f)
            {
                flown = 0f; spun = 0f;
                hatWay = new Vector3(Random.Range(-1.1f, 1.1f), 3.6f, -1.5f);
                if (!seen) flown = 99f; // it was gone before this screen came to look
            }
            flown += dt;
            bool there = flown < 2.5f && hatAt.y > TrainLine.Ground;
            if (hat.gameObject.activeSelf != there) hat.gameObject.SetActive(there);
            if (!there) return;
            hatWay += (Vector3.down * 6.5f + (wind * 2.4f - hatWay) * 0.9f) * dt;
            hatAt += hatWay * dt;
            spun += 620f * dt;
            hat.localPosition = hatAt;
            hat.localRotation = Quaternion.Euler(28f * Mathf.Sin(flown * 6f), spun, 24f * Mathf.Cos(flown * 5f)) * hatTurn;
        }
    }
}
