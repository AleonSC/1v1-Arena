using System.Collections.Generic;
using UnityEngine;

namespace Wire
{
    /// <summary>One walker on screen, with their stick and the loose ends of their sash and headband. Every bone goes where the WirePose says.</summary>
    public sealed class WirePerson
    {
        const int Head = (int)Bone.Head, HandL = (int)Bone.HandL, HandR = (int)Bone.HandR, FootL = (int)Bone.FootL, FootR = (int)Bone.FootR;

        readonly Transform root, stick;
        readonly Renderer[] skins;
        readonly Transform[] bones = new Transform[WirePose.Bones];
        readonly Vector3[] from = new Vector3[WirePose.Bones];
        readonly Quaternion[] rest = new Quaternion[WirePose.Bones]; // from the bone's directions to its own turn
        readonly WireRibbon[] ends = WireRibbon.Set();
        readonly Mesh[] cloth = new Mesh[4];
        readonly Renderer[] shown = new Renderer[4];
        readonly bool whole = true;
        float flash;
        bool lit;

        public WirePerson(int who, Transform parent)
        {
            root = WireLook.Add("Walker", parent, who, true);
            stick = WireLook.Add("Stick", parent, who);
            var found = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            for (int i = 0; i < bones.Length; i++)
                if (!found.TryGetValue(((Bone)i).ToString(), out bones[i])) { whole = false; Debug.LogError("The walker has no bone called " + (Bone)i); }
            if (whole) Learn();
            skins = root.GetComponentsInChildren<Renderer>();
            foreach (var r in skins) if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; }
            for (int i = 0; i < ends.Length; i++)
            {
                var white = new Color[ends[i].Spots.Length];
                for (int k = 0; k < white.Length; k++) white[k] = Color.white;
                cloth[i] = new Mesh { name = "Ribbon", vertices = ends[i].Spots, normals = ends[i].Flat, colors = white, triangles = WireRibbon.Triangles() };
                cloth[i].MarkDynamic();
                shown[i] = WireLook.Shape("Ribbon", parent, cloth[i], WireLook.Solid("Cloth", true));
                WireLook.Dyed(shown[i], i < 2 ? new Color(0.14f, 0.14f, 0.17f) : WireLook.Dye(who)); // the sash, and the headband
            }
        }

        /// <summary>Which way each bone runs on the model as it was made, and which way it bends there.</summary>
        void Learn()
        {
            for (int i = 0; i < bones.Length; i++) from[i] = root.InverseTransformPoint(bones[i].position);
            for (int i = 0; i < bones.Length; i++)
            {
                // The ends point where people.py's do.
                bool hand = i == HandL || i == HandR, foot = i == FootL || i == FootR, arm = i >= (int)Bone.ArmL && i < (int)Bone.LegL;
                var along = (i == Head ? Vector3.up : hand ? new Vector3(i == HandL ? -0.05f : 0.05f, -0.14f, 0.015f) : foot ? new Vector3(0f, -0.065f, 0.17f) : from[i + 1] - from[i]).normalized;
                var pole = WirePose.Square(hand ? Vector3.forward : arm ? Vector3.back : foot ? Vector3.up : Vector3.forward, along);
                rest[i] = Quaternion.Inverse(Quaternion.LookRotation(along, pole)) * Quaternion.Inverse(root.rotation) * bones[i].rotation;
            }
        }

        public void Hit() => flash = 1f;

        /// <summary>wind: which way the air goes, and how fast.</summary>
        public void Update(WirePose p, Vector3 wind, float dt)
        {
            bool gone = p.From[0].y < WireLook.River - 1f;
            if (root.gameObject.activeSelf == gone) root.gameObject.SetActive(!gone);
            stick.localPosition = p.StickAt;
            stick.localRotation = Quaternion.LookRotation(WirePose.Square(Vector3.forward, p.StickWay), Vector3.Cross(WirePose.Square(Vector3.forward, p.StickWay), p.StickWay));
            foreach (var r in shown) if (r.enabled == gone) r.enabled = !gone;
            if (gone || !whole) return;
            for (int i = 0; i < bones.Length; i++)
                bones[i].SetPositionAndRotation(root.TransformPoint(p.From[i]), root.rotation * Quaternion.LookRotation((p.To[i] - p.From[i]).normalized, p.Pole[i]) * rest[i]);

            WireRibbon.Update(ends, p, wind, dt);
            for (int i = 0; i < ends.Length; i++) { cloth[i].vertices = ends[i].Spots; cloth[i].normals = ends[i].Flat; cloth[i].RecalculateBounds(); }

            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            if (flash <= 0f && !lit) return;
            lit = flash > 0f;
            foreach (var r in skins) WireLook.Flashed(r, flash * 0.55f);
        }
    }
}
