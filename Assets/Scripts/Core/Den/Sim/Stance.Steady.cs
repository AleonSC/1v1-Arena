using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Arms that don't snap. Which way an elbow points can swap from one picture to the next while the hand hardly moves, and so can
    /// a wrist that's turned as far as it goes. Whatever a pose asks for, here they go round to it instead.
    /// </summary>
    public sealed partial class Stance
    {
        /// <summary>For whoever is only looked at. A pose that counts for something, such as where a dart hits, has to be the same on every machine, whatever came before it.</summary>
        public bool Steadies;
        /// <summary>The furthest an elbow swings round, or a wrist or a sleeve turns, from one picture to the next, in degrees. A hand that's suddenly further off than Put has been put there: that's a new pose, and starts as it is.</summary>
        public const float Most = 30f;
        const float Put = 0.16f;

        readonly Vector3[] heldAt = new Vector3[2], elbowAt = new Vector3[2]; // as seen from the chest
        readonly Quaternion[] eased = new Quaternion[6];                      // the wrists, and what's halfway to them and to the shoulders: see Rig
        readonly bool[] follows = new bool[2];
        bool begun;

        /// <summary>Which way the elbow points this time. way: from the shoulder to the hand.</summary>
        Vector3 Steady(int side, Quaternion chest, Vector3 way, Vector3 elbow)
        {
            Quaternion back = Quaternion.Inverse(chest);
            Vector3 hand = back * way, dir = hand.normalized, to = Across(back * elbow, dir);
            follows[side] = Steadies && begun && (hand - heldAt[side]).sqrMagnitude < Put * Put;
            if (side == 1) begun = true;
            if (follows[side])
            {
                Vector3 was = Across(elbowAt[side], dir);
                float off = Mathf.Atan2(Vector3.Dot(Vector3.Cross(was, to), dir), Vector3.Dot(was, to)) * Mathf.Rad2Deg;
                if (Mathf.Abs(off) > Most) to = Q.Axis(off < 0f ? -Most : Most, dir.x, dir.y, dir.z) * was;
            }
            heldAt[side] = hand; elbowAt[side] = to;
            return chest * to;
        }

        /// <summary>What of v is square to a direction, with length 1.</summary>
        static Vector3 Across(Vector3 v, Vector3 dir)
        {
            v -= dir * Vector3.Dot(v, dir);
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.Cross(dir, Vector3.right).normalized;
        }

        /// <summary>Something that turns along with an arm. which: 0 and 1 the hands, 2 and 3 the wrists, 4 and 5 the sleeves, left and right.</summary>
        internal Quaternion Eased(int which, Quaternion arm, Quaternion turn)
        {
            Quaternion to = Quaternion.Inverse(arm) * turn;
            if (follows[which & 1])
            {
                float off = Quaternion.Angle(eased[which], to);
                if (off > Most) to = Q.Slide(eased[which], to, Most / off);
            }
            eased[which] = to;
            return arm * to;
        }
    }
}
