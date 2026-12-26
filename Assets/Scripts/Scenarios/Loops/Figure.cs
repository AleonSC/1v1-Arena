using UnityEngine;

namespace Loops
{
    /// <summary>
    /// How a body stands, told the way somebody would who draws it: which way the back leans, and which way each piece of an arm
    /// or a leg points. Out, up and ahead for the limbs: the same numbers do for the left and the right one.
    /// </summary>
    public struct Shape
    {
        public Vector3 Spine, Head;
        /// <summary>How far the shoulders are turned against the hips, in degrees; how high the feet are off the floor.</summary>
        public float Twist, Lift;
        public Vector3 ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, ThighR, ShinR;
        /// <summary>1: on the floor at full length, so that nothing stands on its feet.</summary>
        public float Flat;

        public static Shape Mix(in Shape a, in Shape b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return new Shape
            {
                Spine = Vector3.Slerp(a.Spine, b.Spine, t), Head = Vector3.Slerp(a.Head, b.Head, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t), Lift = Mathf.Lerp(a.Lift, b.Lift, t), Flat = Mathf.Lerp(a.Flat, b.Flat, t),
                ArmL = Vector3.Slerp(a.ArmL, b.ArmL, t), ForeL = Vector3.Slerp(a.ForeL, b.ForeL, t), ArmR = Vector3.Slerp(a.ArmR, b.ArmR, t), ForeR = Vector3.Slerp(a.ForeR, b.ForeR, t),
                ThighL = Vector3.Slerp(a.ThighL, b.ThighL, t), ShinL = Vector3.Slerp(a.ShinL, b.ShinL, t), ThighR = Vector3.Slerp(a.ThighR, b.ThighR, t), ShinR = Vector3.Slerp(a.ShinR, b.ShinR, t),
            };
        }

        /// <summary>The same the other way round.</summary>
        public Shape Mirrored
        {
            get
            {
                var s = this;
                s.Spine.x = -Spine.x; s.Head.x = -Head.x; s.Twist = -Twist;
                s.ArmL = ArmR; s.ArmR = ArmL; s.ForeL = ForeR; s.ForeR = ForeL; s.ThighL = ThighR; s.ThighR = ThighL; s.ShinL = ShinR; s.ShinR = ShinL;
                return s;
            }
        }
    }

    /// <summary>The bones, and where a shape puts them.</summary>
    public sealed class Figure
    {
        public const int Hips = 0, Chest = 1, Head = 2, ArmL = 3, ForeL = 4, HandL = 5, ArmR = 6, ForeR = 7, HandR = 8, ThighL = 9, ShinL = 10, FootL = 11, ThighR = 12, ShinR = 13, FootR = 14, Bones = 15;

        /// <summary>The joints of the model as it was made, facing +z. Art/Loops/suit.py reads them from here.</summary>
        public static readonly Vector3[] Rest =
        {
            new Vector3(0f, 0.950f, 0f),          // hips
            new Vector3(0f, 1.090f, 0f),          // chest
            new Vector3(0f, 1.420f, 0f),          // head
            new Vector3(-0.175f, 1.375f, 0f),     // left arm
            new Vector3(-0.366f, 1.184f, 0f),     // left forearm
            new Vector3(-0.536f, 1.014f, 0f),     // left hand
            new Vector3(0.175f, 1.375f, 0f),      // right arm
            new Vector3(0.366f, 1.184f, 0f),      // right forearm
            new Vector3(0.536f, 1.014f, 0f),      // right hand
            new Vector3(-0.095f, 0.920f, 0f),     // left thigh
            new Vector3(-0.125f, 0.501f, 0f),     // left shin
            new Vector3(-0.135f, 0.091f, 0f),     // left foot
            new Vector3(0.095f, 0.920f, 0f),      // right thigh
            new Vector3(0.125f, 0.501f, 0f),      // right shin
            new Vector3(0.135f, 0.091f, 0f),      // right foot
        };

        public const float Upper = 0.27f, Fore = 0.24f, Thigh = 0.42f, Shin = 0.41f, Sole = 0.091f;
        static readonly Vector3 toe = new Vector3(0f, -0.055f, 0.145f), heel = new Vector3(0f, -0.075f, -0.045f);

        public readonly Vector3[] At = new Vector3[Bones];
        public readonly Quaternion[] Turn = new Quaternion[Bones];

        static Vector3 Out(Vector3 v, float side) => new Vector3(v.x * side, v.y, v.z).normalized;
        static Vector3 Away(int bone, int from) => (Rest[bone] - Rest[from]).normalized;

        /// <summary>Everything in its place, for somebody who stands at `at` and faces that way.</summary>
        public void Take(in Shape s, Vector3 at, Quaternion facing)
        {
            Vector3 up = s.Spine.normalized;
            float t = s.Twist * Mathf.Deg2Rad;
            Vector3 shoulders = new Vector3(Mathf.Cos(t), 0f, -Mathf.Sin(t)), hips = new Vector3(Mathf.Cos(-t * 0.5f), 0f, -Mathf.Sin(-t * 0.5f));
            Quaternion chest = Frame(shoulders, up), hip = Frame(hips, Vector3.Slerp(Vector3.up, up, 0.55f + 0.45f * s.Flat));
            At[Hips] = Vector3.zero; Turn[Hips] = hip;
            At[Chest] = up * (Rest[Chest].y - Rest[Hips].y); Turn[Chest] = chest;
            At[Head] = At[Chest] + chest * (Rest[Head] - Rest[Chest]);
            Turn[Head] = Frame(Vector3.Slerp(shoulders, Vector3.right, 0.6f), s.Head.normalized);
            Limb(ArmL, Chest, Out(s.ArmL, -1f), Out(s.ForeL, -1f));
            Limb(ArmR, Chest, Out(s.ArmR, 1f), Out(s.ForeR, 1f));
            Limb(ThighL, Hips, Out(s.ThighL, -1f), Out(s.ShinL, -1f));
            Limb(ThighR, Hips, Out(s.ThighR, 1f), Out(s.ShinR, 1f));
            Turn[HandL] = Turn[ForeL]; Turn[HandR] = Turn[ForeR];
            float low = 99f;
            for (int foot = FootL; foot <= FootR; foot += 3)
            {
                Vector3 shin = (At[foot] - At[foot - 1]).normalized, ahead = new Vector3(foot == FootL ? -0.13f : 0.13f, 0f, 1f);
                ahead -= shin * Vector3.Dot(ahead, shin);
                // A foot under them lies flat, whatever the shin does
                var flat = Quaternion.LookRotation(new Vector3(ahead.x, 0f, Mathf.Max(0.2f, ahead.z)), Vector3.up);
                var hangs = ahead.sqrMagnitude > 0.01f ? Quaternion.LookRotation(ahead, -shin) : flat;
                Turn[foot] = Quaternion.Slerp(flat, hangs, Mathf.Clamp01(Mathf.Abs(shin.z) * 1.6f - 0.15f));
                low = Mathf.Min(low, (At[foot] + Turn[foot] * toe).y, (At[foot] + Turn[foot] * heel).y);
            }
            low = Mathf.Lerp(low - 0.016f, -0.13f, s.Flat);
            Vector3 raise = new Vector3(0f, s.Lift - low, 0f);
            for (int i = 0; i < Bones; i++) { At[i] = at + facing * (At[i] + raise); Turn[i] = facing * Turn[i]; }
        }

        static Quaternion Frame(Vector3 right, Vector3 up)
        {
            Vector3 ahead = Vector3.Cross(right, up);
            return ahead.sqrMagnitude > 1e-5f ? Quaternion.LookRotation(ahead, up) : Quaternion.FromToRotation(Vector3.up, up);
        }

        void Limb(int upper, int on, Vector3 a, Vector3 b)
        {
            At[upper] = At[on] + Turn[on] * (Rest[upper] - Rest[on]);
            Turn[upper] = Quaternion.FromToRotation(Turn[on] * Away(upper + 1, upper), a) * Turn[on];
            At[upper + 1] = At[upper] + a * (Rest[upper + 1] - Rest[upper]).magnitude;
            Turn[upper + 1] = Quaternion.FromToRotation(Turn[upper] * Away(upper + 2, upper + 1), b) * Turn[upper];
            At[upper + 2] = At[upper + 1] + b * (Rest[upper + 2] - Rest[upper + 1]).magnitude;
        }

        /// <summary>Puts a hand there, as far as the arm goes. elbow: which way that sticks out.</summary>
        public void Reach(bool right, Vector3 to, Vector3 elbow, float much = 1f)
        {
            if (much <= 0f) return;
            int arm = right ? ArmR : ArmL;
            Vector3 palm = Turn[arm + 2] * Vector3.zero, from = At[arm], way = Vector3.Lerp(At[arm + 2], to, much) + palm - from;
            float far = Mathf.Clamp(way.magnitude, 0.08f, Upper + Fore - 0.004f);
            way = way.normalized;
            float along = (Upper * Upper - Fore * Fore + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, Upper * Upper - along * along));
            Vector3 side = elbow - way * Vector3.Dot(elbow, way);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.down;
            Vector3 joint = from + way * along + side * off, hand = from + way * far;
            Turn[arm] = Quaternion.FromToRotation(Turn[arm] * Away(arm + 1, arm), (joint - from).normalized) * Turn[arm];
            Turn[arm + 1] = Quaternion.FromToRotation(Turn[arm + 1] * Away(arm + 2, arm + 1), (hand - joint).normalized) * Turn[arm + 1];
            Turn[arm + 2] = Turn[arm + 1];
            At[arm + 1] = joint; At[arm + 2] = hand;
        }

        public void Move(Vector3 by) { for (int i = 0; i < Bones; i++) At[i] += by; }
        /// <summary>All of it turned round a spot.</summary>
        public void Tilt(Quaternion q, Vector3 round) { for (int i = 0; i < Bones; i++) { At[i] = round + q * (At[i] - round); Turn[i] = q * Turn[i]; } }

        /// <summary>For the shader: from the model as it was made to where it is now.</summary>
        public void Bend(Matrix4x4[] into) { for (int i = 0; i < Bones; i++) into[i] = Matrix4x4.TRS(At[i], Turn[i], Vector3.one) * Matrix4x4.Translate(-Rest[i]); }

        /// <summary>The middle of the helmet.</summary>
        public Vector3 Top => At[Head] + Turn[Head] * new Vector3(0f, 0.22f, 0f);
    }
}
