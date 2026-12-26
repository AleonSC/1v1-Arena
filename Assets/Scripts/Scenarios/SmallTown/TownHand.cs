using Tiny.Sim;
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
    /// One of the giant's hands, with the arm it's on. Art/SmallTown/hand.py makes a right arm as one skin, from the fingers to the shoulder, and
    /// notes for every corner which finger it belongs to, or that it's on the arm, and how far along; the bones are put into it here. The arm has
    /// a row of them, along a line that is bent at the wrist and at the elbow. A left hand is the same in a mirror.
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

        /// <summary>The end of the pointing finger, in the hand's own space.</summary>
        public static readonly Vector3 Tip = new Vector3(-1.90f, 0.45f, 3.72f);

        // The arm leaves the palm here, and this far along it are wrist, elbow and shoulder. The same as in hand.py too.
        static readonly Vector3 palm = new Vector3(0f, 1.25f, -3.6f);
        const float Wrist = 2.2f, Elbow = 18.4f, Shoulder = 36.9f;
        /// <summary>How far along the bones of the arm are: close together where it bends. And how far from the wrist and the elbow the bend begins.</summary>
        static readonly float[] links = { 0f, 0.55f, 1.1f, 1.65f, 2.2f, 2.75f, 3.3f, 3.85f, 4.4f, 7f, 10f, 13.4f, 14.7f, 15.9f, 17.2f, 18.4f, 19.6f, 20.9f, 22.1f, 23.4f, 28f, Shoulder };
        const float WristBend = 2.2f, ElbowBend = 5f;
        /// <summary>How much shorter than modelled the arm gets rather than fold up, and how far it is stretched out when it reaches for something.</summary>
        const float Shortest = 0.8f, Straight = 0.97f;
        /// <summary>How high the elbow stays over the town, so that the arm goes over the houses, and beside it.</summary>
        const float OverTown = 8.5f, Beside = 1f;
        const int Fingers = 16; // bones: the palm's, and the fingers'
        const float Round = 14f; // metres round an arm, for its cloth

        public readonly Transform Root;
        public readonly TownGrip Grip = new TownGrip();
        readonly Transform[] bones = new Transform[Fingers + links.Length];
        readonly Vector3[] axes = new Vector3[15];
        readonly SkinnedMeshRenderer skin, sleeve;
        readonly Mesh[] meshes = new Mesh[2];
        readonly float side;
        Vector3 hangs; // which way the elbow points

        /// <summary>bare: their top has short sleeves.</summary>
        public TownHand(string name, Transform parent, bool left, bool bare)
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

            for (int i = 0; i < links.Length; i++) bones[Fingers + i] = TownLook.Joint("Arm " + (i + 1), Root, palm + Vector3.back * links[i]);
            skin = Skin("Skin", 0, left);
            sleeve = Skin(bare ? "Short" : "Long", 1, left);
            Grip.Towards(TownGrip.Loose, 1f);
        }

        SkinnedMeshRenderer Skin(string part, int which, bool left)
        {
            var r = TownLook.Joint(part, Root).gameObject.AddComponent<SkinnedMeshRenderer>();
            r.sharedMaterial = TownLook.Get("TownSolid");
            r.bones = bones;
            r.rootBone = bones[0];
            r.sharedMesh = meshes[which] = Bones(TownLook.File("Hand").TryGetValue(part, out var shape) ? shape : null, left);
            r.localBounds = new Bounds(Vector3.zero, Vector3.one * 160f); // as far as the arm goes, any way it bends
            r.quality = SkinQuality.Bone2;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // their shadow is drawn on purpose, straight below: see TownView.Seen
            TownLook.Quiet(r);
            return r;
        }

        public void Drop() { foreach (var m in meshes) Object.Destroy(m); }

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
                if (uv[i].x > 5.5f)
                {
                    float far = uv[i].y;
                    int next = 1;
                    while (next < links.Length - 1 && links[next] < far) next++;
                    float t = Mathf.InverseLerp(links[next - 1], links[next], far);
                    w = new BoneWeight { boneIndex0 = Fingers + next - 1, weight0 = 1f - t, boneIndex1 = Fingers + next, weight1 = t };
                    if (t > 0.5f) w = new BoneWeight { boneIndex0 = w.boneIndex1, weight0 = w.weight1, boneIndex1 = w.boneIndex0, weight1 = w.weight0 };
                    uv[i] = new Vector2((uv[i].x - 6f) * Round, far); // metres, for the weave of a sleeve
                }
                else if (finger > 0)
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
            m.vertices = at; m.normals = normals; m.uv = uv;
            if (left)
            {
                var tris = m.triangles;
                for (int i = 0; i < tris.Length; i += 3) { int a = tris[i]; tris[i] = tris[i + 1]; tris[i + 1] = a; }
                m.triangles = tris;
            }
            var rest = new Matrix4x4[Fingers + links.Length];
            rest[0] = Matrix4x4.identity;
            for (int f = 0; f < 5; f++)
                for (int i = 0; i < 3; i++) { var j = joints[f][i]; rest[1 + f * 3 + i] = Matrix4x4.Translate(new Vector3(-j.x * mirror, -j.y, -j.z)); }
            for (int i = 0; i < links.Length; i++) rest[Fingers + i] = Matrix4x4.Translate(Vector3.forward * links[i] - palm);
            m.bindposes = rest;
            m.boneWeights = weights;
            m.RecalculateBounds();
            return m;
        }

        public void Paint(Color skinned, Color top, Color trim)
        {
            TownLook.Paint(skin, skinned, skinned);
            TownLook.Paint(sleeve, top, trim, sewn: true);
        }

        /// <summary>Bends the fingers, and the arm from its shoulder to the hand. out_: away from their body, on this arm's side.</summary>
        public void Pose(Vector3 at, Quaternion turn, Vector3 shoulder, Vector3 out_, float dt)
        {
            Root.SetPositionAndRotation(at, turn);
            for (int f = 0; f < 5; f++)
                for (int i = 0; i < 3; i++)
                {
                    var q = Quaternion.AngleAxis(Grip.Bend[f * 3 + i], axes[f * 3 + i]);
                    if (i == 0) q = Quaternion.AngleAxis(side * (f == 0 ? Grip.Fold : (f - 2.4f) * Grip.Spread), Vector3.up) * q;
                    bones[1 + f * 3 + i].localRotation = q;
                }
            Arm(at + turn * palm, turn, shoulder, out_, dt);
        }

        /// <summary>Puts the bones of the arm along a line from the palm by wrist and elbow to the shoulder, with both corners rounded off.</summary>
        void Arm(Vector3 from, Quaternion turn, Vector3 shoulder, Vector3 out_, float dt)
        {
            Vector3 back = turn * Vector3.back, wrist = from + back * Wrist;
            // A giant's arm gets there, however far it is.
            float longer = Mathf.Max(Shortest, (shoulder - wrist).magnitude / ((Shoulder - Wrist) * Straight));
            var elbow = Bent(wrist, shoulder, back, out_, (Elbow - Wrist) * longer, (Shoulder - Elbow) * longer, dt);
            Vector3 fore = (elbow - wrist).normalized, upper = (shoulder - elbow).normalized, last = back;
            var along = turn;
            for (int i = 0; i < links.Length; i++)
            {
                float d = links[i];
                Vector3 p, way;
                if (d < Wrist + WristBend) Corner(wrist, back, fore, d - Wrist, WristBend, 1f, out p, out way);
                else if (d < Elbow - ElbowBend) { p = wrist + fore * ((d - Wrist) * longer); way = fore; }
                else if (d < Elbow + ElbowBend) Corner(elbow, fore, upper, d - Elbow, ElbowBend, longer, out p, out way);
                else { p = elbow + upper * ((d - Elbow) * longer); way = upper; }
                along = Quaternion.FromToRotation(last, way) * along; // it bends, but doesn't wring
                last = way;
                bones[Fingers + i].SetPositionAndRotation(p, along);
            }
        }

        /// <summary>Round a corner: off is how far past it, from -reach to reach.</summary>
        static void Corner(Vector3 corner, Vector3 before, Vector3 after, float off, float reach, float longer, out Vector3 at, out Vector3 way)
        {
            float t = Mathf.Clamp01((off + reach) / (2f * reach)), r = reach * longer;
            at = corner - before * (r * (1f - t) * (1f - t)) + after * (r * t * t);
            way = (before * (1f - t) + after * t).normalized;
        }

        /// <summary>Where the elbow goes: down and to the side, but behind the hand if it can, and not into the houses.</summary>
        Vector3 Bent(Vector3 wrist, Vector3 shoulder, Vector3 back, Vector3 out_, float fore, float upper, float dt)
        {
            Vector3 way = shoulder - wrist;
            float far = Mathf.Max(way.magnitude, 1f);
            way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.up;
            // Everywhere it can be is on a circle round the line from wrist to shoulder.
            float to = (fore * fore - upper * upper + far * far) / (2f * far), wide = Mathf.Sqrt(Mathf.Max(0f, fore * fore - to * to));
            Vector3 mid = wrist + way * to, want = Vector3.ProjectOnPlane(wrist + back * fore - mid + out_ * 7f + Vector3.down * 8f, way);

            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, way);
            var there = mid + want.normalized * wide;
            float steep = up.magnitude, off = Mathf.Max(Mathf.Abs(there.x) - Town.East, Mathf.Abs(there.z) - Town.North), least = Mathf.Lerp(OverTown, Beside, off / 4f);
            if (steep > 0.05f)
            {
                // The more it would hang too low, the more it's lifted.
                up /= steep;
                float low = Vector3.Dot(want, up), high = Mathf.Clamp((least - mid.y) / Mathf.Max(wide * steep, 0.1f), -1f, 0.95f), aside = (want - up * low).magnitude;
                float lifted = Mathf.Max(low, Mathf.Max(aside, 6f) * high / Mathf.Sqrt(1f - high * high + 1e-4f));
                want += up * ((lifted - low) * Mathf.Clamp01((least - mid.y + wide * steep) / 3f));
            }
            want = want.sqrMagnitude > 1e-4f ? want.normalized : out_;
            hangs = hangs == Vector3.zero ? want : Vector3.Slerp(hangs, want, 1f - Mathf.Exp(-12f * dt));
            var along = Vector3.ProjectOnPlane(hangs, way);
            return mid + (along.sqrMagnitude > 1e-4f ? along.normalized : want) * wide;
        }
    }
}
