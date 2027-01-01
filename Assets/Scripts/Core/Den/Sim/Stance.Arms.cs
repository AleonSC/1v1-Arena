using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Arms by their joints. A hand that's put somewhere in the yard leaves it to chance what the shoulder has to do for that; these say
    /// how the shoulder, the elbow and the wrist are, so an arm can only do what an arm can do.
    /// </summary>
    public sealed partial class Stance
    {
        /// <summary>Elbows never lock and wrists stay near their forearm. loose: the hands hold nothing; those on the blaster may bend further, to stay on it.</summary>
        bool eases, loose;
        /// <summary>How far a loose hand bends and turns on its forearm, in degrees, the same for one that holds something, and how much of its length an arm reaches with an elbow that's all but straight.</summary>
        public const float WristBend = 38f, WristTurn = 70f, HeldBend = 60f, HeldTurn = 82f, Locked = 0.985f;

        /// <summary>
        /// One arm. way: the upper arm as seen from the chest: outwards, up, ahead. roll: how far it's turned outwards, as for a tray
        /// (below 0 inwards, as for a hand on the back). elbow: 0 is straight. turn: how far the hand is turned about its forearm. wrist: how far it's bent sideways.
        /// </summary>
        static void Bent(ref Aim a, bool right, Vector3 way, float roll, float elbow, float turn = 0f, float wrist = 0f)
        {
            // As a left arm, whose outside is at -x; the right one is its mirror image
            Vector3 d = V(-way.x, way.y, way.z).normalized, c = Vector3.Cross(Vector3.down, d);
            float w = 1f + Vector3.Dot(Vector3.down, d), n = 1f / Mathf.Sqrt(c.sqrMagnitude + w * w);
            Vector3 front = Q.Axis(roll, d.x, d.y, d.z) * (new Quaternion(c.x * n, c.y * n, c.z * n, w * n) * Vector3.forward);
            float cos = Mathf.Cos(elbow * Mathf.Deg2Rad), sin = Mathf.Sin(elbow * Mathf.Deg2Rad);
            Vector3 fore = d * cos + front * sin, hand = V(-Frame.ShoulderOut, Frame.Shoulder, 0f) + d * Frame.Arm + fore * Frame.Fore, pole = front * -1f;
            Quaternion q = Q.Look(front * cos - d * sin, fore * -1f) * Q.Axis(turn, 0f, 1f, 0f) * Q.Axis(wrist, 0f, 0f, 1f);
            if (right) { hand.x = -hand.x; pole.x = -pole.x; q = new Quaternion(q.x, -q.y, -q.z, q.w); }
            hand = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f) + a.ChestTurn * hand; pole = a.ChestTurn * pole; q = a.ChestTurn * q;
            if (right) { a.HandR = hand; a.ElbowR = pole; a.HandTurnR = q; } else { a.HandL = hand; a.ElbowL = pole; a.HandTurnL = q; }
        }

        /// <summary>The chest has turned since it was like that: both arms go along.</summary>
        static void Along(ref Aim a, Quaternion was)
        {
            Quaternion by = a.ChestTurn * Quaternion.Inverse(was);
            Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f);
            a.HandL = waist + by * (a.HandL - waist); a.HandR = waist + by * (a.HandR - waist);
            a.ElbowL = by * a.ElbowL; a.ElbowR = by * a.ElbowR; a.HandTurnL = by * a.HandTurnL; a.HandTurnR = by * a.HandTurnR;
        }

        /// <summary>An arm on its way from how it is to how b has it, round its shoulder.</summary>
        static void Towards(ref Aim a, in Aim b, bool right, float t)
        {
            if (t <= 0f) return;
            var from = a; var to = a;
            if (right) { to.HandR = b.HandR; to.ElbowR = b.ElbowR; to.HandTurnR = b.HandTurnR; } else { to.HandL = b.HandL; to.ElbowL = b.ElbowL; to.HandTurnL = b.HandTurnL; }
            if (t >= 1f) a = to; else Aim.Arm(from, to, t, right, ref a);
        }

        /// <summary>What's left over after all the mixing: no locked elbows, and no hand that's bent further than it goes.</summary>
        void Ease(Vector3 shoulder, ref Vector3 hand, Vector3 elbow, ref Quaternion turn)
        {
            const float most = (Frame.Arm + Frame.Fore) * Locked;
            Vector3 way = hand - shoulder;
            if (way.sqrMagnitude > most * most) hand = shoulder + way.normalized * most;
            Bend(shoulder, hand, elbow, Frame.Arm, Frame.Fore, -1f, out _, out _, out _, out Quaternion fore);
            Quaternion q = Quaternion.Inverse(fore) * turn;
            if (q.w < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            // First how it's turned about the forearm, then how it's bent
            float n = Mathf.Sqrt(q.y * q.y + q.w * q.w);
            var about = n < 1e-4f ? new Quaternion(0f, 0f, 0f, 1f) : new Quaternion(0f, q.y / n, 0f, q.w / n);
            Quaternion bend = q * Quaternion.Inverse(about);
            float turned = 2f * Mathf.Atan2(about.y, about.w) * Mathf.Rad2Deg, bent = 2f * Mathf.Acos(Mathf.Clamp(Mathf.Abs(bend.w), 0f, 1f)) * Mathf.Rad2Deg;
            about = Q.Axis(Soft(turned, loose ? WristTurn : HeldTurn), 0f, 1f, 0f);
            if (bent > 1f) bend = Q.Slide(new Quaternion(0f, 0f, 0f, 1f), bend, Soft(bent, loose ? WristBend : HeldBend) / bent);
            turn = fore * bend * about;
        }

        /// <summary>v, but the nearer it gets to the most it can be the slower, and never past it.</summary>
        static float Soft(float v, float most)
        {
            float by = Mathf.Abs(v), free = most * 0.6f, left = most - free;
            return by <= free ? v : Mathf.Sign(v) * (free + left * (1f - Mathf.Exp((free - by) / left)));
        }
    }
}
