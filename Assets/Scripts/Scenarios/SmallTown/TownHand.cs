using UnityEngine;

namespace Tiny
{
    /// <summary>How the fingers of a hand are bent, in degrees: three joints each, thumb first.</summary>
    public sealed class TownGrip
    {
        public readonly float[] Bend = new float[15];
        /// <summary>How far the fingers are spread, and how far the thumb is folded in under the palm.</summary>
        public float Spread, Fold;

        static TownGrip Make(float spread, float fold, params float[] bend)
        {
            var g = new TownGrip { Spread = spread, Fold = fold };
            bend.CopyTo(g.Bend, 0);
            return g;
        }

        public static readonly TownGrip
            Flat = Make(3f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f),
            Loose = Make(2f, 8f, 12f, 12f, 10f, 10f, 18f, 12f, 14f, 22f, 14f, 18f, 24f, 16f, 22f, 26f, 18f),
            Raised = Make(9f, -10f, -6f, -4f, 0f, -12f, -4f, 0f, -13f, -4f, 0f, -12f, -4f, 0f, -10f, -4f, 0f),
            Point = Make(0f, 48f, 26f, 30f, 28f, 4f, 6f, 4f, 78f, 92f, 58f, 82f, 94f, 58f, 84f, 94f, 58f),
            Fist = Make(0f, 56f, 30f, 38f, 34f, 78f, 94f, 60f, 80f, 96f, 60f, 82f, 96f, 60f, 84f, 96f, 60f),
            Pinch = Make(5f, 30f, 34f, 26f, 14f, 46f, 40f, 24f, 50f, 42f, 24f, 50f, 42f, 24f, 46f, 40f, 24f),
            Sore = Make(14f, -14f, 6f, 18f, 24f, 16f, 34f, 30f, 10f, 30f, 28f, 14f, 32f, 30f, 20f, 36f, 32f);

        public void Towards(TownGrip to, float t)
        {
            for (int i = 0; i < Bend.Length; i++) Bend[i] = Mathf.Lerp(Bend[i], to.Bend[i], t);
            Spread = Mathf.Lerp(Spread, to.Spread, t); Fold = Mathf.Lerp(Fold, to.Fold, t);
        }
    }

    /// <summary>
    /// One of the giant's hands, with the arm it's on. Art/SmallTown/hand.py makes a right hand as one skin and notes for every corner which
    /// finger it belongs to and how far along; the bones are put into it here. A left hand is the same in a mirror.
    /// </summary>
    public sealed class TownHand
    {
        // Where every finger starts, bends and ends. The same as JOINTS in hand.py: change both.
        static readonly Vector3[][] joints =
        {
            new[] { new Vector3(-1.75f, 0.80f, -2.35f), new Vector3(-2.45f, 0.78f, -1.35f), new Vector3(-2.80f, 0.74f, -0.40f), new Vector3(-2.90f, 0.70f, 0.45f) },
            new[] { new Vector3(-1.55f, 0.92f, 0.30f), new Vector3(-1.72f, 0.86f, 1.62f), new Vector3(-1.82f, 0.76f, 2.56f), new Vector3(-1.88f, 0.68f, 3.34f) },
            new[] { new Vector3(-0.50f, 0.96f, 0.52f), new Vector3(-0.54f, 0.90f, 1.95f), new Vector3(-0.56f, 0.80f, 2.98f), new Vector3(-0.57f, 0.70f, 3.80f) },
            new[] { new Vector3(0.58f, 0.92f, 0.36f), new Vector3(0.66f, 0.86f, 1.68f), new Vector3(0.72f, 0.76f, 2.62f), new Vector3(0.75f, 0.68f, 3.40f) },
            new[] { new Vector3(1.58f, 0.84f, -0.12f), new Vector3(1.78f, 0.78f, 0.92f), new Vector3(1.90f, 0.70f, 1.68f), new Vector3(1.98f, 0.62f, 2.36f) },
        };

        /// <summary>The end of the pointing finger, and where the sleeve begins, in the hand's own space.</summary>
        public static readonly Vector3 Tip = new Vector3(-1.90f, 0.45f, 3.72f);
        static readonly Vector3 wrist = new Vector3(0f, 1.3f, -5.6f);
        const float CuffLong = 2.4f;

        public readonly Transform Root;
        public readonly TownGrip Grip = new TownGrip();
        readonly Transform[] bones = new Transform[16];
        readonly Vector3[] axes = new Vector3[15];
        readonly Transform sleeve;
        readonly SkinnedMeshRenderer skin;
        readonly MeshRenderer cuff, arm;
        readonly Mesh mesh;
        readonly float side;

        public TownHand(string name, Transform parent, bool left)
        {
            side = left ? -1f : 1f;
            Root = TownLook.Joint(name, parent);
            bones[0] = TownLook.Joint("Palm", Root);
            for (int f = 0; f < 5; f++)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = Own(joints[f][i]), from = i == 0 ? Vector3.zero : Own(joints[f][i - 1]);
                    bones[1 + f * 3 + i] = TownLook.Joint("Finger " + (f + 1) + "." + (i + 1), i == 0 ? bones[0] : bones[f * 3 + i], at - from);
                    axes[f * 3 + i] = Vector3.Cross(Vector3.up, Own(joints[f][i + 1]) - at).normalized;
                }

            mesh = Bones(TownLook.File("Hand").TryGetValue("Skin", out var shape) ? shape : null, left);
            var go = TownLook.Joint("Skin", Root).gameObject;
            skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMaterial = TownLook.Get("TownSolid");
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMesh = mesh;
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 16f);
            skin.quality = SkinQuality.Bone2;
            TownLook.Quiet(skin);

            var at_ = TownLook.Joint("Wrist", Root, Own(wrist));
            at_.localScale = new Vector3(side, 1f, 1f);
            cuff = TownLook.Part("Hand", "Cuff", at_);
            sleeve = TownLook.Joint(name + "'s sleeve", parent);
            arm = TownLook.Part("Hand", "Sleeve", sleeve);
            // Their shadow is drawn on purpose, straight below: see TownLight.
            foreach (var r in new Renderer[] { skin, cuff, arm }) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Grip.Towards(TownGrip.Loose, 1f);
        }

        public void Drop() => Object.Destroy(mesh);

        Vector3 Own(Vector3 p) => new Vector3(p.x * side, p.y, p.z);

        /// <summary>The skin in the hand's own space, with every corner tied to the two bones next to it.</summary>
        static Mesh Bones(TownLook.Shape from, bool left)
        {
            if (from == null) return new Mesh();
            var m = Object.Instantiate(from.Mesh);
            m.name = left ? "Left hand" : "Right hand";
            Vector3[] at = m.vertices, normals = m.normals;
            var uv = m.uv;
            var weights = new BoneWeight[at.Length];
            float mirror = left ? -1f : 1f;
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 p = from.Rest * Vector3.Scale(at[i], from.Scale), n = (from.Rest * normals[i]).normalized;
                p.x *= mirror; n.x *= mirror;
                at[i] = p; normals[i] = n;
                int finger = Mathf.RoundToInt(uv[i].x);
                var w = new BoneWeight { weight0 = 1f };
                if (finger > 0)
                {
                    // Halfway between two joints it's all the one bone's, at a joint half and half.
                    float along = uv[i].y + 0.5f;
                    int near = Mathf.Clamp(Mathf.FloorToInt(along), 0, 3), first = (finger - 1) * 3;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.88f, along - near));
                    int before = near == 0 ? 0 : first + near, after = near >= 3 ? first + 3 : first + near + 1;
                    w = t < 0.5f ? new BoneWeight { boneIndex0 = before, weight0 = 1f - t, boneIndex1 = after, weight1 = t } : new BoneWeight { boneIndex0 = after, weight0 = t, boneIndex1 = before, weight1 = 1f - t };
                }
                weights[i] = w;
            }
            m.vertices = at; m.normals = normals;
            if (left)
            {
                var tris = m.triangles;
                for (int i = 0; i < tris.Length; i += 3) { int a = tris[i]; tris[i] = tris[i + 1]; tris[i + 1] = a; }
                m.triangles = tris;
            }
            var rest = new Matrix4x4[16];
            rest[0] = Matrix4x4.identity;
            for (int f = 0; f < 5; f++)
                for (int i = 0; i < 3; i++) { var j = joints[f][i]; rest[1 + f * 3 + i] = Matrix4x4.Translate(new Vector3(-j.x * mirror, -j.y, -j.z)); }
            m.bindposes = rest;
            m.boneWeights = weights;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>bare: their top has no long sleeves.</summary>
        public void Paint(Color skinned, Color top, Color trim, bool bare)
        {
            TownLook.Paint(skin, skinned, skinned);
            cuff.enabled = !bare;
            TownLook.Paint(cuff, top, trim);
            TownLook.Paint(arm, bare ? skinned : top, trim);
        }

        public bool Shown { set { skin.enabled = arm.enabled = value; if (!value) cuff.enabled = false; } }

        /// <summary>Bends the fingers, and stretches the arm to where it comes from.</summary>
        public void Pose(Vector3 at, Quaternion turn, Vector3 shoulder)
        {
            Root.SetPositionAndRotation(at, turn);
            for (int f = 0; f < 5; f++)
                for (int i = 0; i < 3; i++)
                {
                    var q = Quaternion.AngleAxis(Grip.Bend[f * 3 + i], axes[f * 3 + i]);
                    if (i == 0) q = Quaternion.AngleAxis(side * (f == 0 ? Grip.Fold : (f - 2.4f) * Grip.Spread), Vector3.up) * q;
                    bones[1 + f * 3 + i].localRotation = q;
                }
            Vector3 end = Root.TransformPoint(Own(wrist) + Vector3.back * (cuff.enabled ? CuffLong : 0.4f)), way = end - shoulder;
            if (way.sqrMagnitude < 1e-3f) return;
            sleeve.SetPositionAndRotation(end, Quaternion.LookRotation(way, Vector3.up));
            sleeve.localScale = new Vector3(1f, 1f, way.magnitude);
        }
    }
}
