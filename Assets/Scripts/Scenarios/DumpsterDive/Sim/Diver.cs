using UnityEngine;

namespace Dump.Sim
{
    /// <summary>One player, up to their knees in it.</summary>
    public sealed class Diver
    {
        public Vector3 At, Going;
        public float Yaw, Pitch;
        public bool Grounded;
        /// <summary>Still in the air after being thrown in.</summary>
        public bool Tossed;

        /// <summary>What is in hand: a number in Heap.Things, or -1.</summary>
        public int Item = -1;
        /// <summary>How firmly. At 0 it falls.</summary>
        public float ItemGrip = 1f;
        /// <summary>Has the rival by the arm.</summary>
        public bool Holding;
        /// <summary>How firmly. At 0 they get away.</summary>
        public float FoeGrip;
        public float NoHold;

        public float Balance = 1f, Calm;
        /// <summary>Seconds left on the floor, of stumbling, and of being left alone after getting up.</summary>
        public float Down, Stumble, Safe;
        /// <summary>How far back the arm is: 0 not throwing, up to 1.</summary>
        public float Wind;
        /// <summary>Since the last punch or grab at something. PunchLeft: with which hand.</summary>
        public float SincePunch = 9f, SinceReach = 9f, SinceThrow = 9f;
        public bool PunchLeft;
        /// <summary>How much rubbish is in the way, for the slowing down and for the sound of it.</summary>
        public float Load;
        /// <summary>Counts steps, for bobbing and feet.</summary>
        public float Stride;
        public int Score;

        // What was pressed the step before, and for how long.
        internal bool GrabWas, HitWas, JumpWas;
        internal float Feeling, HitFor, PunchWait;
        internal bool Winding;

        public bool Busy => Down > 0f || Tossed;
        public Vector3 Eye => At + Vector3.up * (Down > 0f ? 0.45f : Rules.Eye);
        public Vector3 Look => Geo.Way(Yaw, Pitch);

        /// <summary>Where something in hand floats: a little to the right, or in front with both arms.</summary>
        public Vector3 HoldSpot(Junk j)
        {
            float pitch = Mathf.Clamp(Pitch, -50f, 40f);
            Vector3 ahead = Geo.Way(Yaw, pitch), right = Geo.Right(Yaw), up = Vector3.Cross(ahead, right);
            return j.TwoHands ? Eye + ahead * (0.62f + j.Size * 0.35f) - up * (0.30f + j.Size * 0.25f) + right * 0.05f - ahead * (0.18f * Wind) + up * (0.12f * Wind)
                : Eye + ahead * (0.62f - 0.3f * Wind) + right * (0.30f + 0.06f * Wind) - up * (0.27f - 0.16f * Wind);
        }

        /// <summary>How something in hand is turned.</summary>
        public Quaternion HoldTurn(Junk j) => Geo.Facing(Yaw, Mathf.Clamp(Pitch, -50f, 40f) * 0.7f) * (Geo.Spin(Vector3.up, j.Held.y) * Geo.Spin(Vector3.right, j.Held.x) * Geo.Spin(Vector3.forward, j.Held.z));

        /// <summary>Where a throw starts, and which way and how fast it goes.</summary>
        public Vector3 ThrowFrom(Junk j) => Eye + Look * 0.55f + Geo.Right(Yaw) * (j.TwoHands ? 0f : 0.16f) - Vector3.up * 0.08f;
        public Vector3 ThrowSpeed(Junk j)
        {
            float speed = Rules.ThrowSpeed / (1f + j.Mass / Rules.ThrowWeight) * Mathf.Lerp(Rules.ThrowTap, 1f, Wind);
            // It leaves a little beside the eye and still comes by where they look, some way off.
            var to = Eye + Look * 9f - ThrowFrom(j);
            return Geo.Way(Geo.YawOf(to), Mathf.Min(88f, Geo.PitchOf(to) + Rules.ThrowUp)) * speed + Geo.Flat(Going) * 0.35f;
        }

        // ---------------------------------------------------------------- the body, as something to hit

        /// <summary>One limb as a stick from a to b with a thickness. foe: where the rival is, for the arm that holds them.</summary>
        public float Stick(Limb limb, Vector3 foe, out Vector3 a, out Vector3 b)
        {
            Vector3 f = Geo.Ahead(Yaw), r = Geo.Right(Yaw), u = Vector3.up;
            if (Down > 0f)
            {
                // Flat on their back, feet ahead.
                switch (limb)
                {
                    case Limb.Head: a = b = At - f * 0.55f + u * 0.32f; return 0.17f;
                    case Limb.Body: a = At - f * 0.35f + u * 0.28f; b = At + f * 0.15f + u * 0.25f; return 0.22f;
                    case Limb.LeftArm: case Limb.RightArm: r *= limb == Limb.LeftArm ? -1f : 1f; a = At - f * 0.3f + r * 0.25f + u * 0.3f; b = a + r * 0.4f - u * 0.1f; return 0.09f;
                    default: r *= limb == Limb.LeftLeg ? -1f : 1f; a = At + f * 0.2f + r * 0.12f + u * 0.25f; b = a + f * 0.75f; return 0.10f;
                }
            }
            switch (limb)
            {
                case Limb.Head: a = At + u * 1.56f + f * 0.03f; b = At + u * 1.66f + f * 0.03f; return 0.15f;
                case Limb.Body: a = At + u * 0.98f; b = At + u * 1.36f; return 0.2f;
                case Limb.RightArm:
                    a = At + r * 0.24f + u * 1.36f;
                    b = Holding ? Vector3.Lerp(a, foe + u * 1.25f, 0.85f) : Item >= 0 || Wind > 0f ? At + r * 0.30f + f * 0.48f + u * 1.2f : At + r * 0.34f + f * 0.12f + u * 0.82f;
                    return 0.10f;
                case Limb.LeftArm:
                    a = At - r * 0.24f + u * 1.36f;
                    b = At - r * 0.30f + f * 0.34f + u * 1.12f;
                    return 0.10f;
                default:
                    r *= limb == Limb.LeftLeg ? -1f : 1f;
                    a = At + r * 0.11f + u * 0.88f; b = At + r * 0.13f + u * 0.1f;
                    return 0.11f;
            }
        }
    }
}
