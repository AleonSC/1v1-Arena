using UnityEngine;

namespace Moon
{
    /// <summary>
    /// How a ninja holds itself: where its hips, hands and feet are, and which way they're turned. The limbs in between follow
    /// from that. Metres; it stands at the origin and looks along z.
    /// </summary>
    public sealed class Pose
    {
        public Vector3 Hips;
        public Quaternion HipsTurn = Quaternion.identity, Chest = Quaternion.identity, Head = Quaternion.identity;
        /// <summary>The whole of it turned about its middle, and moved: somersaults, slides, lying down.</summary>
        public Quaternion Whole = Quaternion.identity;
        public Vector3 Shift;
        /// <summary>Its fists, seen from the chest; and what is in them: z is where that points, -y its edge.</summary>
        public Vector3 FistL, FistR;
        public Quaternion HoldL = Quaternion.identity, HoldR = Quaternion.identity;
        /// <summary>Which way the elbows and knees go.</summary>
        public Vector3 ElbowL, ElbowR, KneeL, KneeR;
        /// <summary>The ankles.</summary>
        public Vector3 FootL, FootR;
        public Quaternion TurnL = Quaternion.identity, TurnR = Quaternion.identity;
        /// <summary>How much the left hand has hold of the weapon too, how far along it from the right one; and how much the weapon is put away.</summary>
        public float Both, Apart, Stow;

        public void Mix(Pose a, Pose b, float t)
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t); Shift = Vector3.Lerp(a.Shift, b.Shift, t);
            HipsTurn = Quaternion.Slerp(a.HipsTurn, b.HipsTurn, t); Chest = Quaternion.Slerp(a.Chest, b.Chest, t); Head = Quaternion.Slerp(a.Head, b.Head, t); Whole = Quaternion.Slerp(a.Whole, b.Whole, t);
            FistL = Vector3.Lerp(a.FistL, b.FistL, t); FistR = Vector3.Lerp(a.FistR, b.FistR, t);
            HoldL = Quaternion.Slerp(a.HoldL, b.HoldL, t); HoldR = Quaternion.Slerp(a.HoldR, b.HoldR, t);
            ElbowL = Vector3.Lerp(a.ElbowL, b.ElbowL, t); ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, t); KneeL = Vector3.Lerp(a.KneeL, b.KneeL, t); KneeR = Vector3.Lerp(a.KneeR, b.KneeR, t);
            FootL = Vector3.Lerp(a.FootL, b.FootL, t); FootR = Vector3.Lerp(a.FootR, b.FootR, t);
            TurnL = Quaternion.Slerp(a.TurnL, b.TurnL, t); TurnR = Quaternion.Slerp(a.TurnR, b.TurnR, t);
            Both = Mathf.Lerp(a.Both, b.Both, t); Apart = Mathf.Lerp(a.Apart, b.Apart, t); Stow = Mathf.Lerp(a.Stow, b.Stow, t);
        }

        public void Set(Pose from) => Mix(from, from, 1f);
    }

    /// <summary>
    /// The bones: works out where all of them are for a pose, and what the shader needs to bend the mesh. The joints are the same as in
    /// Art/Moonshadow/ninja.py. Shoulders, elbows, hips and knees have a bone of their own, turned half as far as the limb: a knee
    /// bent double stays round.
    /// </summary>
    public sealed class MoonBody
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Head = 3, UpperL = 4, ForeL = 5, HandL = 6, UpperR = 7, ForeR = 8, HandR = 9, ThighL = 10, ShinL = 11, FootL = 12, ThighR = 13, ShinR = 14, FootR = 15, Halves = 16, Count = 24;
        /// <summary>Between which two the halves are, from 16 on: shoulders, elbows, hips, knees, the left one first.</summary>
        static readonly int[,] between = { { Chest, UpperL }, { Chest, UpperR }, { UpperL, ForeL }, { UpperR, ForeR }, { Hips, ThighL }, { Hips, ThighR }, { ThighL, ShinL }, { ThighR, ShinR } };

        const float S = 0.70710678f, UpperArm = 0.27f, Fist = 0.068f;
        static readonly Vector3 shoulder = new Vector3(0.175f, 1.4f, -0.005f), elbow = shoulder + new Vector3(0.27f * S, -0.27f * S, 0f), wrist = new Vector3(0.175f + 0.52f * S, 1.4f - 0.52f * S, 0.01f);
        static readonly Vector3 hip = new Vector3(0.092f, 0.91f, 0f), knee = new Vector3(0.098f, 0.5f, 0.012f), ankle = new Vector3(0.1f, 0.085f, -0.012f);
        static readonly Vector3 hips = new Vector3(0f, 0.95f, 0f), spine = new Vector3(0f, 1.08f, 0f), chest = new Vector3(0f, 1.24f, -0.005f), head = new Vector3(0f, 1.5f, 0.005f);
        static readonly float ForeArm = (wrist - elbow).magnitude, Thigh = (knee - hip).magnitude, Shin = (ankle - knee).magnitude;
        static readonly Quaternion[] unturn = new Quaternion[Count];
        static readonly Matrix4x4[] rest = Rest();

        /// <summary>Where each bone begins and how it's turned, in the world.</summary>
        public readonly Vector3[] At = new Vector3[Count];
        public readonly Quaternion[] Turn = new Quaternion[Count];
        /// <summary>For the shader: from where a corner of the mesh lies in the model to where it is.</summary>
        public readonly Matrix4x4[] Bones = new Matrix4x4[Count];
        /// <summary>What it has in its hands (z along it, -y its edge), and the fists.</summary>
        public Vector3 GripL, GripR;
        public Quaternion HoldL, HoldR;

        /// <summary>Where its weapon is: the katana and its sheath, the staff, or the right and the left sai. See Carry.</summary>
        public Vector3 OneAt, TwoAt;
        public Quaternion OneTurn = Quaternion.identity, TwoTurn = Quaternion.identity;

        static Vector3 Left(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        static Quaternion Aim(Vector3 way, Vector3 up) => way.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.LookRotation(way, up);

        static Matrix4x4[] Rest()
        {
            var m = new Matrix4x4[Count];
            var from = new Vector3[Count];
            void Bone(int i, Vector3 at, Quaternion turn) { m[i] = Matrix4x4.TRS(at, turn, Vector3.one).inverse; unturn[i] = Quaternion.Inverse(turn); from[i] = at; }
            Bone(Hips, hips, Quaternion.identity); Bone(Spine, spine, Quaternion.identity); Bone(Chest, chest, Quaternion.identity); Bone(Head, head, Quaternion.identity);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 M(Vector3 v) => s < 0 ? Left(v) : v;
                int arm = s < 0 ? UpperL : UpperR, leg = s < 0 ? ThighL : ThighR;
                Bone(arm, M(shoulder), Aim(M(elbow) - M(shoulder), Vector3.back));
                Bone(arm + 1, M(elbow), Aim(M(wrist) - M(elbow), Vector3.back));
                Bone(arm + 2, M(wrist), Aim(M(new Vector3(S, -S, 0f)), Vector3.forward));
                Bone(leg, M(hip), Aim(M(knee) - M(hip), Vector3.forward));
                Bone(leg + 1, M(knee), Aim(M(ankle) - M(knee), Vector3.forward));
                Bone(leg + 2, M(ankle), Quaternion.identity);
            }
            for (int i = Halves; i < Count; i++) Bone(i, from[between[i - Halves, 1]], Quaternion.identity);
            return m;
        }

        /// <summary>Two bones from a towards an end, bending out along pole. Gives where they meet, and the end if it's out of reach.</summary>
        static Vector3 Reach(Vector3 a, ref Vector3 end, float one, float two, Vector3 pole)
        {
            Vector3 way = end - a;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(one - two) + 0.02f, (one + two) * 0.998f);
            way = way.sqrMagnitude < 1e-8f ? Vector3.down : way.normalized;
            end = a + way * far;
            Vector3 aside = pole - way * Vector3.Dot(pole, way);
            aside = aside.sqrMagnitude < 1e-6f ? Vector3.Cross(way, Vector3.right).normalized : aside.normalized;
            float along = (one * one + far * far - two * two) / (2f * far);
            return a + way * along + aside * Mathf.Sqrt(Mathf.Max(0f, one * one - along * along));
        }

        /// <summary>pos, yaw: where it stands. model: how the mesh lies in its file. flat: 1 as it is, 0 pressed to the ground (up: the ground's).</summary>
        public void Solve(Pose p, Vector3 pos, float yaw, Matrix4x4 model, float flat = 1f, Vector3 up = default)
        {
            Quaternion root = Quaternion.Euler(0f, yaw, 0f), all = root * p.Whole;
            Vector3 middle = new Vector3(0f, 0.95f, 0f), from = pos + root * (middle + p.Shift) - all * middle;
            Vector3 Out(Vector3 v) => from + all * v;

            Quaternion waist = Quaternion.Slerp(p.HipsTurn, p.Chest, 0.45f);
            Vector3 low = p.Hips, mid = low + p.HipsTurn * (spine - hips), top = mid + waist * (chest - spine), neck = top + p.Chest * (head - chest);
            Put(Hips, Out(low), all * p.HipsTurn); Put(Spine, Out(mid), all * waist); Put(Chest, Out(top), all * p.Chest); Put(Head, Out(neck), all * p.Head);

            Vector3 fistR = top + p.Chest * p.FistR, fistL = top + p.Chest * p.FistL;
            Quaternion holdR = p.Chest * p.HoldR, holdL = p.Chest * p.HoldL;
            Arm(UpperR, 1f, p, top, ref fistR, holdR, p.ElbowR, all, Out);
            // The left hand goes to where the right one has brought the weapon.
            if (p.Both > 0f)
            {
                fistL = Vector3.Lerp(fistL, fistR + holdR * Vector3.forward * p.Apart, p.Both);
                holdL = Quaternion.Slerp(holdL, holdR, p.Both);
            }
            Arm(UpperL, -1f, p, top, ref fistL, holdL, p.ElbowL, all, Out);
            GripR = Out(fistR); GripL = Out(fistL);
            HoldR = all * holdR; HoldL = all * holdL;
            Leg(ThighR, 1f, p, low, p.FootR, p.TurnR, p.KneeR, all, Out);
            Leg(ThighL, -1f, p, low, p.FootL, p.TurnL, p.KneeL, all, Out);
            for (int i = Halves; i < Count; i++)
            {
                int a = between[i - Halves, 0], b = between[i - Halves, 1];
                Put(i, At[b], Quaternion.Slerp(Turn[a] * unturn[a], Turn[b] * unturn[b], 0.5f));
            }

            var press = Matrix4x4.identity;
            if (flat < 1f)
            {
                Quaternion lie = Quaternion.FromToRotation(Vector3.up, up);
                press = Matrix4x4.TRS(pos + up * 0.03f, lie, new Vector3(1f, Mathf.Max(flat, 0.012f), 1f)) * Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one).inverse;
            }
            for (int i = 0; i < Count; i++) Bones[i] = press * Matrix4x4.TRS(At[i], Turn[i], Vector3.one) * rest[i] * model;
        }

        /// <summary>Lays the weapon in its hands, or stow (0 to 1) where it's kept. ground: how high that is, so that nothing long goes into it.</summary>
        public void Carry(Moon.Sim.Weapon w, float stow, float ground)
        {
            Vector3 low = At[Hips], back = At[Chest];
            Quaternion hips_ = Turn[Hips], chest_ = Turn[Chest];
            if (w == Moon.Sim.Weapon.Katana)
            {
                TwoAt = low + hips_ * new Vector3(-0.17f, 0.1f, 0.13f);
                TwoTurn = Above(TwoAt, hips_ * Quaternion.LookRotation(new Vector3(-0.16f, -0.34f, -0.92f), Vector3.up), 0f, 0.74f, ground);
                One(TwoAt - TwoTurn * Vector3.forward * 0.15f, TwoTurn, stow);
                OneTurn = Above(OneAt, OneTurn, 0f, 0.88f, ground);
            }
            else if (w == Moon.Sim.Weapon.Bo)
            {
                One(back + chest_ * new Vector3(0f, 0f, -0.18f), chest_ * Quaternion.LookRotation(new Vector3(0.62f, 0.78f, 0.05f), Vector3.back), stow);
                OneTurn = Above(OneAt, OneTurn, -0.92f, 0.92f, ground);
            }
            else
            {
                One(low + hips_ * new Vector3(0.17f, 0.13f, -0.1f), hips_ * Quaternion.LookRotation(new Vector3(0.1f, -1f, -0.18f), Vector3.back), stow);
                Second(stow);
                OneTurn = Above(OneAt, OneTurn, 0f, 0.46f, ground); TwoTurn = Above(TwoAt, TwoTurn, 0f, 0.46f, ground);
            }
        }

        void One(Vector3 kept, Quaternion lies, float stow) { OneAt = Vector3.Lerp(GripR, kept, stow); OneTurn = Quaternion.Slerp(HoldR, lies, stow); }

        /// <summary>The left sai, in the hand or in the belt.</summary>
        public void Second(float stow)
        {
            TwoAt = Vector3.Lerp(GripL, At[Hips] + Turn[Hips] * new Vector3(-0.17f, 0.13f, -0.1f), stow);
            TwoTurn = Quaternion.Slerp(HoldL, Turn[Hips] * Quaternion.LookRotation(new Vector3(-0.1f, -1f, -0.18f), Vector3.back), stow);
        }

        /// <summary>Turns something long, held at `at`, until neither end is under the ground. from, upTo: where its ends are along it.</summary>
        static Quaternion Above(Vector3 at, Quaternion turn, float from, float upTo, float ground)
        {
            Vector3 way = turn * Vector3.forward;
            float room = at.y - ground - 0.02f, least = upTo > 0f ? -room / upTo : -1f, most = from < 0f ? room / -from : 1f, y = Mathf.Clamp(way.y, Mathf.Clamp(least, -1f, 0.95f), Mathf.Clamp(most, -0.95f, 1f));
            if (Mathf.Abs(y - way.y) < 1e-4f) return turn;
            float flat = new Vector2(way.x, way.z).magnitude;
            Vector3 along = flat > 1e-3f ? new Vector3(way.x, 0f, way.z) / flat : Vector3.forward;
            return Quaternion.FromToRotation(way, along * Mathf.Sqrt(1f - y * y) + Vector3.up * y) * turn;
        }

        void Put(int i, Vector3 at, Quaternion turn) { At[i] = at; Turn[i] = turn; }

        void Arm(int bone, float side, Pose p, Vector3 top, ref Vector3 fist, Quaternion hold, Vector3 pole, Quaternion all, System.Func<Vector3, Vector3> Out)
        {
            Vector3 a = top + p.Chest * new Vector3(side * shoulder.x, shoulder.y - chest.y, 0f);
            // The hand is somewhere between where the arm points and where the edge does.
            Vector3 way = (fist - a).normalized, edge = hold * Vector3.down, point = hold * Vector3.forward;
            Vector3 hand = way + edge * 0.75f;
            hand -= point * Vector3.Dot(hand, point) * 0.7f;
            hand = hand.sqrMagnitude < 1e-4f ? edge : hand.normalized;
            Vector3 end = fist - hand * Fist, elbow = Reach(a, ref end, UpperArm, ForeArm, p.Chest * pole);
            fist = end + hand * Fist;
            // The skin's hinge opens the way the elbow points.
            Vector3 bend = p.Chest * pole;
            Put(bone, Out(a), all * Aim(elbow - a, bend));
            Put(bone + 1, Out(elbow), all * Aim(end - elbow, Vector3.Lerp(bend, -point, 0.35f)));
            Put(bone + 2, Out(end), all * Aim(hand, point));
        }

        void Leg(int bone, float side, Pose p, Vector3 low, Vector3 foot, Quaternion turn, Vector3 pole, Quaternion all, System.Func<Vector3, Vector3> Out)
        {
            Vector3 a = low + p.HipsTurn * new Vector3(side * hip.x, hip.y - hips.y, 0f), knee = Reach(a, ref foot, Thigh, Shin, pole);
            Put(bone, Out(a), all * Aim(knee - a, pole));
            Put(bone + 1, Out(knee), all * Aim(foot - knee, pole));
            Put(bone + 2, Out(foot), all * turn);
        }
    }
}
