using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What bends a body's skin and clothes. Stance says where the limbs are; between them go bones of their own, turned half as far, so
    /// that a joint stays round however far it's bent. A shoulder or hip first swings, and only further down the limb does it roll:
    /// a sleeve doesn't get wrung out. The meshes were made in the pose of RestAt and RestTurn (see Art/Den/soft.py), with the hips at 0.
    /// </summary>
    public static class Rig
    {
        /// <summary>After the limbs. Each pair is left, right.</summary>
        public enum Bone
        {
            Waist = Frame.Limbs, Neck,
            ShoulderL, ShoulderR, UpperL, UpperR, TwistL, TwistR, ElbowL, ElbowR, WristL, WristR,
            GroinL, GroinR, LegL, LegR, RollL, RollR, KneeL, KneeR, AnkleL, AnkleR,
        }
        public const int Count = (int)Bone.AnkleR + 1;

        /// <summary>How far arms and legs stick out while a mesh is made, in degrees: halfway between where they go most.</summary>
        public const float ArmOut = 45f, LegOut = 6f;

        public static readonly Vector3[] RestAt = new Vector3[Count];
        public static readonly Quaternion[] RestTurn = new Quaternion[Count];

        static Rig()
        {
            var straight = new Quaternion(0f, 0f, 0f, 1f);
            for (int i = 0; i < Count; i++) RestTurn[i] = straight;
            Vector3 waist = new Vector3(0f, Frame.Waist, 0f), neck = waist + new Vector3(0f, Frame.Neck, 0f);
            RestAt[(int)Limb.Chest] = RestAt[(int)Bone.Waist] = waist;
            RestAt[(int)Limb.Head] = RestAt[(int)Bone.Neck] = neck;
            for (int side = 0; side < 2; side++)
            {
                float way = side == 0 ? -1f : 1f;
                Quaternion arm = Q.Axis(way * ArmOut, 0f, 0f, 1f), leg = Q.Axis(way * LegOut, 0f, 0f, 1f);
                Vector3 shoulder = waist + new Vector3(way * Frame.ShoulderOut, Frame.Shoulder, 0f), elbow = shoulder + arm * new Vector3(0f, -Frame.Arm, 0f), wrist = elbow + arm * new Vector3(0f, -Frame.Fore, 0f);
                Vector3 hip = new Vector3(way * Frame.HipOut, -Frame.HipDown, 0f), knee = hip + leg * new Vector3(0f, -Frame.Thigh, 0f), ankle = knee + leg * new Vector3(0f, -Frame.Shin, 0f);
                void Set(int i, Vector3 at, Quaternion turn) { RestAt[i + side] = at; RestTurn[i + side] = turn; }
                foreach (int i in new[] { (int)Limb.ArmL, (int)Bone.ShoulderL, (int)Bone.UpperL, (int)Bone.TwistL }) Set(i, shoulder, arm);
                foreach (int i in new[] { (int)Limb.ForeL, (int)Bone.ElbowL }) Set(i, elbow, arm);
                foreach (int i in new[] { (int)Limb.HandL, (int)Bone.WristL }) Set(i, wrist, arm);
                foreach (int i in new[] { (int)Limb.ThighL, (int)Bone.GroinL, (int)Bone.LegL, (int)Bone.RollL }) Set(i, hip, leg);
                foreach (int i in new[] { (int)Limb.ShinL, (int)Bone.KneeL }) Set(i, knee, leg);
                Set((int)Limb.FootL, ankle, straight);
                Set((int)Bone.AnkleL, ankle, straight);
            }
        }

        static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        static Quaternion Half(Quaternion a, Quaternion b) => Q.Mix(a, b, 0.5f);

        /// <summary>The shortest way from one direction to another. Both have length 1.</summary>
        static Quaternion Swing(Vector3 from, Vector3 to)
        {
            float w = 1f + Vector3.Dot(from, to);
            if (w < 1e-4f) return new Quaternion(0f, 0f, 1f, 0f); // straight back: arms and legs lie in that plane
            Vector3 c = Vector3.Cross(from, to);
            float n = 1f / Mathf.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + w * w);
            return new Quaternion(c.x * n, c.y * n, c.z * n, w * n);
        }

        /// <summary>For somebody who gets arms from elsewhere, after Solve: all of an arm is drawn in to the middle of the seam it's sewn on with, so what's left of the sleeve closes the shirt there.</summary>
        public static void Unarm(Vector3[] at, Quaternion[] turn, Vector3[] size)
        {
            for (int side = 0; side < 2; side++)
            {
                Vector3 seam = at[(int)Limb.ArmL + side] + turn[(int)Limb.Chest] * new Vector3(side == 0 ? -0.004f : 0.004f, -0.08f, 0f);
                foreach (int i in new[] { (int)Limb.ForeL, (int)Limb.HandL, (int)Bone.UpperL, (int)Bone.TwistL, (int)Bone.ElbowL, (int)Bone.WristL, (int)Limb.ArmL })
                {
                    at[i + side] = seam;
                    size[i + side] = new Vector3(0f, 0f, 0f);
                }
            }
        }

        /// <summary>All of the bones, the limbs too, for a stance. size: arms can be longer than they are (Stance.LongL), and the right one thinner (Stance.Slim).</summary>
        public static void Solve(Stance s, Vector3[] at, Quaternion[] turn, Vector3[] size)
        {
            for (int i = 0; i < Frame.Limbs; i++) { at[i] = s.At[i]; turn[i] = s.Turn[i]; }
            for (int i = 0; i < Count; i++) size[i] = new Vector3(1f, 1f, 1f);
            Between((int)Bone.Waist, (int)Limb.Hips, (int)Limb.Chest);
            Between((int)Bone.Neck, (int)Limb.Chest, (int)Limb.Head);
            for (int side = 0; side < 2; side++)
            {
                Root((int)Limb.Chest, (int)Limb.ArmL + side, (int)Bone.ShoulderL + side, (int)Bone.UpperL + side, (int)Bone.TwistL + side);
                Between((int)Bone.ElbowL + side, (int)Limb.ArmL + side, (int)Limb.ForeL + side);
                Between((int)Bone.WristL + side, (int)Limb.ForeL + side, (int)Limb.HandL + side);
                turn[(int)Bone.WristL + side] = s.Eased(2 + side, turn[(int)Limb.ForeL + side], turn[(int)Bone.WristL + side]);
                turn[(int)Bone.TwistL + side] = s.Eased(4 + side, turn[(int)Limb.ArmL + side], turn[(int)Bone.TwistL + side]);
                Root((int)Limb.Hips, (int)Limb.ThighL + side, (int)Bone.GroinL + side, (int)Bone.LegL + side, (int)Bone.RollL + side);
                Between((int)Bone.KneeL + side, (int)Limb.ThighL + side, (int)Limb.ShinL + side);
                Between((int)Bone.AnkleL + side, (int)Limb.ShinL + side, (int)Limb.FootL + side);
                float slim = side == 0 ? 1f : s.Slim, hand = 0.5f + 0.5f * slim, wrist = 0.5f * (slim + hand);
                var by = new Vector3(slim, side == 0 ? s.LongL : s.LongR, slim);
                size[(int)Limb.ArmL + side] = size[(int)Limb.ForeL + side] = size[(int)Bone.UpperL + side] = size[(int)Bone.TwistL + side] = by;
                size[(int)Bone.ShoulderL + side] = new Vector3(hand, 1f, hand); // halfway, like how it's turned
                size[(int)Bone.ElbowL + side] = new Vector3(slim, 1f, slim);
                size[(int)Bone.WristL + side] = new Vector3(wrist, 1f, wrist);
                size[(int)Limb.HandL + side] = new Vector3(hand, hand, hand);
            }

            // Half as far as the second of two, where that one begins. How they're turned at rest differs only for an ankle.
            void Between(int bone, int first, int second)
            {
                at[bone] = at[second];
                turn[bone] = Half(turn[first] * Back(RestTurn[first]) * RestTurn[bone], turn[second] * Back(RestTurn[second]) * RestTurn[bone]);
            }

            // Where a limb leaves the trunk.
            void Root(int trunk, int limb, int half, int swung, int rolled)
            {
                at[half] = at[swung] = at[rolled] = at[limb];
                var down = new Vector3(0f, -1f, 0f);
                Quaternion rest = RestTurn[limb], swing = Swing(rest * down, Back(turn[trunk]) * (turn[limb] * down));
                turn[half] = turn[trunk] * Half(new Quaternion(0f, 0f, 0f, 1f), swing) * rest;
                turn[swung] = turn[trunk] * swing * rest;
                turn[rolled] = Half(turn[swung], turn[limb]);
            }
        }
    }
}
