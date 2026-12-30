using UnityEngine;

namespace Hang
{
    /// <summary>
    /// Which way every limb points, seen from the body: x to their left, y up, z ahead. Bend and Head in degrees: forwards, round, sideways.
    /// </summary>
    public sealed class HangPose
    {
        /// <summary>The order of the bones, in Models.bytes as well.</summary>
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, ShinL = 12, FootL = 13, ThighR = 14, ShinR = 15, FootR = 16, Bones = 17;

        public readonly Vector3 Bend;
        public readonly Vector2 Look;
        /// <summary>Left upper arm and lower, right, then the legs the same way.</summary>
        public readonly Vector3[] Limbs;
        public readonly float Toe;
        /// <summary>The same with left and right the other way round.</summary>
        public HangPose Other { get; private set; }

        HangPose(Vector3 bend, Vector2 look, Vector3[] limbs, float toe) { Bend = bend; Look = look; Limbs = limbs; Toe = toe; }

        static HangPose Of(float bend, float turn, float side, float nod, float shake, float toe, params float[] d)
        {
            var limbs = new Vector3[8]; var other = new Vector3[8];
            for (int i = 0; i < 8; i++) limbs[i] = new Vector3(d[i * 3], d[i * 3 + 1], d[i * 3 + 2]).normalized;
            for (int i = 0; i < 8; i++) { var v = limbs[i ^ 2]; other[i] = new Vector3(-v.x, v.y, v.z); }
            var p = new HangPose(new Vector3(bend, turn, side), new Vector2(nod, shake), limbs, toe);
            p.Other = new HangPose(new Vector3(bend, -turn, -side), new Vector2(nod, -shake), other, toe) { Other = p };
            return p;
        }

        public static readonly HangPose
            Back = Of(-14, 0, 0, -14, 0, 55, .75f, .5f, -.45f, .7f, .7f, -.1f, -.8f, -.35f, -.6f, -.6f, -.6f, -.5f, .1f, -.9f, -.42f, .06f, -.62f, -.78f, -.1f, -.97f, -.1f, -.02f, -.55f, -.84f),
            Tuck = Of(26, 0, 0, -22, 0, 55, .6f, .7f, .3f, .4f, .9f, .2f, -.75f, -.55f, .25f, -.3f, -.2f, .93f, .2f, -.42f, .9f, .06f, -.86f, -.5f, -.16f, -.75f, .62f, -.04f, -.7f, -.72f),
            Swing = Of(-6, 0, 0, 4, 0, 55, .6f, .7f, .2f, .4f, .9f, .2f, -.9f, .0f, -.42f, -.8f, .25f, -.5f, .14f, -.4f, .92f, .05f, -.22f, .97f, -.18f, -.68f, .72f, -.05f, -.62f, .78f),
            Leap = Of(-8, 14, 0, -6, -8, 55, .72f, .66f, .2f, .35f, .9f, .25f, -.88f, .1f, -.45f, -.85f, .45f, -.2f, .2f, -.28f, .95f, .08f, -.95f, -.12f, -.12f, -.9f, -.42f, -.04f, -.55f, -.83f),
            Spread = Of(6, -10, 0, -8, 6, 55, .95f, .25f, .1f, .8f, .55f, .2f, -.95f, .2f, .05f, -.75f, .62f, .15f, .45f, -.55f, .70f, .12f, -.8f, -.55f, -.42f, -.72f, -.25f, -.2f, -.50f, -.82f),
            Dive = Of(10, 0, 0, -34, 0, 70, .5f, -.35f, -.8f, .42f, -.3f, -.85f, -.5f, -.35f, -.8f, -.42f, -.3f, -.85f, .10f, -.98f, -.12f, .06f, -.96f, -.25f, -.12f, -.96f, .14f, -.05f, -.90f, -.42f),
            Ball = Of(52, 0, 0, 34, 0, 55, .45f, -.55f, .7f, -.25f, -.5f, .82f, -.45f, -.55f, .7f, .25f, -.5f, .82f, .14f, -.1f, .98f, .05f, -.86f, -.5f, -.14f, -.1f, .98f, -.05f, -.86f, -.5f),
            Coil = Of(24, -26, 0, -14, 20, 55, .7f, -.1f, .65f, .1f, .3f, .95f, -.7f, -.3f, -.6f, -.5f, .5f, -.6f, .12f, -.25f, .95f, .02f, -.7f, -.7f, -.12f, -.35f, .92f, -.02f, -.8f, -.6f),
            Kick = Of(-20, 34, 0, 14, -30, 30, .62f, .1f, -.75f, .5f, .6f, -.5f, -.55f, -.5f, -.6f, -.2f, -.1f, .95f, .25f, -.45f, .85f, -.1f, -.45f, -.88f, -.05f, -.12f, .99f, -.02f, -.10f, .99f),
            Roll = Of(12, 20, 14, 8, 22, 55, .3f, -.55f, .75f, -.6f, .25f, .75f, -.3f, -.6f, .7f, .6f, .1f, .78f, .08f, -.8f, .58f, .03f, -.72f, -.68f, -.06f, -.9f, .42f, -.02f, -.75f, -.65f),
            Hurt = Of(-34, 16, 10, -32, 14, 40, .8f, .45f, .55f, .55f, .5f, .7f, -.85f, .5f, .35f, -.5f, .75f, .5f, .32f, -.62f, .72f, .2f, -.5f, .55f, -.22f, -.85f, .42f, -.16f, -.9f, -.1f),
            Pull = Of(-10, 30, 0, 4, -14, 55, .4f, .1f, .92f, .1f, .12f, .98f, -.62f, .0f, -.5f, -.42f, .35f, .82f, .24f, -.5f, .82f, .08f, -.8f, -.55f, -.24f, -.9f, -.2f, -.1f, -.6f, -.78f),
            Gumshoe = Of(-4, 8, 0, 0, -6, 40, .55f, .78f, .1f, -.1f, .98f, .1f, -.72f, -.6f, .2f, -.2f, -.35f, .9f, .2f, -.62f, .75f, .05f, -.95f, -.32f, -.14f, -.97f, -.1f, -.06f, -.93f, -.36f),
            Magpie = Of(-2, -8, 0, 2, 6, 35, .78f, -.42f, .35f, -.35f, .35f, .86f, -.8f, -.42f, .3f, .15f, .45f, .88f, .28f, -.93f, .18f, .12f, -.93f, -.34f, -.26f, -.8f, .52f, -.06f, -.92f, -.38f);
    }

    /// <summary>A body: goes from pose to pose, looks and reaches where it should, and says where all of its bones are.</summary>
    public sealed class HangFigure
    {
        const float Size = 1.3f, Heads = 1.04f;

        readonly Vector3[] joints, limbs = new Vector3[8], at = new Vector3[HangPose.Bones];
        readonly Quaternion[] turn = new Quaternion[HangPose.Bones];
        public readonly Vector4[] Bones = new Vector4[HangPose.Bones * 3];
        Vector3 bend;
        Vector2 nod;
        float toe = 50f;

        public Vector3 Place;
        public Quaternion Facing = Quaternion.identity;
        /// <summary>Which way each arm should reach, in the world, and how much.</summary>
        public readonly Vector3[] Reach = new Vector3[2];
        public readonly bool[] Reaching = new bool[2];
        /// <summary>Where they look, from where they are. Zero: straight ahead.</summary>
        public Vector3 Gaze;

        public HangFigure(Vector3[] joints)
        {
            this.joints = joints;
            HangPose.Spread.Limbs.CopyTo(limbs, 0);
        }

        // Some of this pose and some of that, gathered before it goes there
        readonly Vector3[] wantLimbs = new Vector3[8];
        Vector3 wantBend;
        Vector2 wantNod;
        float wantToe;

        public void Clear() { for (int i = 0; i < 8; i++) wantLimbs[i] = Vector3.zero; wantBend = Vector3.zero; wantNod = Vector2.zero; wantToe = 0f; }

        public void Mix(HangPose p, float much)
        {
            if (much <= 0f) return;
            for (int i = 0; i < 8; i++) wantLimbs[i] += p.Limbs[i] * much;
            wantBend += p.Bend * much; wantNod += p.Look * much; wantToe += p.Toe * much;
        }

        /// <param name="k">How much of the way, 0 to 1.</param>
        public void Go(float k)
        {
            for (int i = 0; i < 8; i++) limbs[i] = Vector3.Lerp(limbs[i], wantLimbs[i].normalized, k).normalized;
            bend = Vector3.Lerp(bend, wantBend, k); nod = Vector2.Lerp(nod, wantNod, k); toe = Mathf.Lerp(toe, wantToe, k);
        }

        public Vector3 Bone(int bone) => at[bone];
        /// <summary>A spot on them, given where it is when they stand in the box.</summary>
        public Vector3 Spot(int bone, Vector3 p) => at[bone] + turn[bone] * ((p - joints[bone]) * (bone == HangPose.Head ? Size * Heads : Size));
        /// <summary>The palm of a hand: 0 left, 1 right.</summary>
        public Vector3 Palm(int hand) { int b = hand == 0 ? HangPose.HandL : HangPose.HandR; return Spot(b, joints[b] + new Vector3(hand == 0 ? 0.06f : -0.06f, -0.02f, 0f)); }
        public Vector3 Rest(int bone) => joints[bone];
        public static float Scale => Size;

        public void Solve()
        {
            turn[0] = Facing;
            var half = Quaternion.Euler(bend * 0.5f);
            turn[1] = turn[0] * half; turn[2] = turn[1] * half;
            turn[3] = turn[2] * Quaternion.Euler(nod.x * 0.4f, nod.y * 0.4f, 0f);
            turn[4] = turn[3] * Quaternion.Euler(nod.x * 0.6f, nod.y * 0.6f, 0f);
            var back = Quaternion.Inverse(turn[2]);
            if (Gaze != Vector3.zero)
            {
                var l = (back * Gaze).normalized;
                if (l.z > -0.2f)
                {
                    float round = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -63f, 63f), up = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(l.y, -1f, 1f)) * Mathf.Rad2Deg, -52f, 40f);
                    turn[4] = Quaternion.Slerp(turn[4], turn[2] * Quaternion.Euler(up, round, 0f), 0.75f);
                    turn[3] = Quaternion.Slerp(turn[3], turn[4], 0.3f);
                }
            }
            for (int s = 0; s < 2; s++)
            {
                int arm = HangPose.ArmL + s * 3, leg = HangPose.ThighL + s * 3;
                float out_ = s == 0 ? 1f : -1f;
                Vector3 upper = limbs[s * 2], lower = limbs[s * 2 + 1], rest = new Vector3(out_, 0f, 0f);
                if (Reaching[s])
                {
                    var to = (back * Reach[s]).normalized;
                    upper = (to + new Vector3(0.22f * out_, -0.12f, -0.1f)).normalized;
                    lower = (to + new Vector3(-0.1f * out_, 0.06f, 0.05f)).normalized;
                }
                turn[arm] = turn[2] * Quaternion.FromToRotation(rest, upper);
                turn[arm + 1] = turn[arm + 2] = turn[2] * Quaternion.FromToRotation(rest, lower);
                turn[leg] = turn[0] * Quaternion.FromToRotation(Vector3.down, limbs[4 + s * 2]);
                turn[leg + 1] = turn[0] * Quaternion.FromToRotation(Vector3.down, limbs[5 + s * 2]);
                turn[leg + 2] = turn[leg + 1] * Quaternion.Euler(toe, 0f, 0f);
            }
            at[0] = Place;
            for (int b = 1; b < HangPose.Bones; b++)
            {
                int from = b == HangPose.ArmL || b == HangPose.ArmR ? HangPose.Chest : b == HangPose.ThighL || b == HangPose.ThighR ? HangPose.Hips : b - 1;
                at[b] = at[from] + turn[from] * ((joints[b] - joints[from]) * Size);
            }
            for (int b = 0; b < HangPose.Bones; b++)
            {
                float s = b == HangPose.Head ? Size * Heads : Size;
                Vector3 x = turn[b] * Vector3.right * s, y = turn[b] * Vector3.up * s, z = turn[b] * Vector3.forward * s, j = joints[b], o = at[b] - x * j.x - y * j.y - z * j.z;
                Bones[b * 3] = new Vector4(x.x, y.x, z.x, o.x); Bones[b * 3 + 1] = new Vector4(x.y, y.y, z.y, o.y); Bones[b * 3 + 2] = new Vector4(x.z, y.z, z.z, o.z);
            }
        }
    }
}
