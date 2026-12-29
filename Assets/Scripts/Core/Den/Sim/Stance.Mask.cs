using UnityEngine;

namespace Den.Sim
{
    /// <summary>A mask is bigger than a head. Hands that go to a face, or right by one, stay outside of it, and what they hold comes along.</summary>
    public sealed partial class Stance
    {
        /// <summary>What they have on instead of a head, or null. Only for whoever is looked at: a pose that counts for something is the same whatever they wear.</summary>
        public Mask Mask;

        // Balls that fill a right hand, from its wrist, and how thick a forearm is in its sleeve.
        static readonly Vector3[] fist = { V(0f, 0f, 0f), V(-0.003f, -0.045f, -0.014f), V(-0.003f, -0.045f, 0.028f), V(-0.007f, -0.066f, 0.030f), V(-0.010f, -0.082f, -0.014f), V(-0.010f, -0.082f, 0.014f) };
        static readonly float[] fistSize = { 0.028f, 0.021f, 0.021f, 0.018f, 0.019f, 0.019f };
        const float Sleeve = 0.040f;

        /// <summary>How long an arm may get to go round a mask.</summary>
        const float Around = 1.4f;

        /// <summary>LongL and LongR, or more than that to get round a mask: what an arm is in the end.</summary>
        public float ArmL { get; private set; } = 1f;
        public float ArmR { get; private set; } = 1f;

        /// <summary>A spot at their face, in the head's own space: as far ahead of a mask as it is of their own skin.</summary>
        Vector3 Before(float x, float y, float z) => Mask == null ? V(x, y, z) : V(x, y, z - Mask.Face + Mask.Out(V(x, y, 0f), Vector3.forward));

        /// <summary>Where they put what they eat, in the head's own space.</summary>
        public Vector3 Lips => Before(0f, Mask == null ? 0.086f : Mask.Mouth, 0.142f);

        /// <summary>
        /// One hand, and the arm behind it. hand, elbow, longer: what the pose asks for, and then what they are. Gives how far the hand has moved: only as far as it has to, since
        /// most of them hold something. Everything here changes little when the pose does, so that nothing jumps: no search for the shortest way out, that's now here and now there.
        /// </summary>
        Vector3 Clear(bool right, Vector3 neck, Quaternion head, Vector3 shoulder, ref Vector3 hand, Quaternion turn, ref Vector3 elbow, ref float longer)
        {
            const float whole = (Frame.Arm + Frame.Fore) * 0.998f;
            Vector3 was = shoulder + Short(hand - shoulder, whole * longer);
            Quaternion back = Quaternion.Inverse(head), held = back * turn;
            // From here on as the head has it.
            Vector3 from = back * (shoulder - neck), at = back * (was - neck), line = at - from;
            if ((at - Mask.Middle).magnitude > Mask.Far + 0.13f && (from + line * Mathf.Clamp01(Vector3.Dot(Mask.Middle - from, line) / line.sqrMagnitude) - Mask.Middle).magnitude > Mask.Far + 0.10f) return Vector3.zero;

            // The hand goes straight away from the middle of it, till all of it is out.
            Vector3 way = (at - Mask.Core(at)).normalized;
            float by = 0f;
            for (int i = 0; i < fist.Length; i++)
            {
                Vector3 f = fist[i];
                if (!right) f.x = -f.x;
                f = at + held * f;
                for (int k = 0; k < 24; k++)
                {
                    float deep = fistSize[i] - Mask.Off(f + way * by);
                    if (deep < 0.0003f) break;
                    by += deep;
                }
            }
            float most = Mathf.Max(longer, Around);
            line = Short(at + way * by - from, whole * most);
            float least = Mathf.Max(longer, line.magnitude / whole);

            // The elbow swings aside and the arm gets longer, both as far as it takes, and then the hand gives way after all.
            Vector3 along = line.normalized, mid = from + along * Mathf.Clamp(Vector3.Dot(Mask.Middle - from, along), 0f, line.magnitude);
            Vector3 aside = Beside(mid - Mask.Core(mid) + V(right ? 0.04f : -0.04f, -0.03f, 0f), along), pole = Beside(back * elbow, along), to = pole, end = line;
            float round = Mathf.Atan2(Vector3.Dot(Vector3.Cross(pole, aside), along), Vector3.Dot(pole, aside)) * Mathf.Rad2Deg, size = least;

            float Deep(float swing, float give)
            {
                to = Q.Axis(round * swing, along.x, along.y, along.z) * pole;
                size = Mathf.Lerp(least, most, swing);
                end = Short(line + aside * give, whole * size);
                Bend(from, from + end, to, Frame.Arm * size, Frame.Fore * size, -1f, out Vector3 joint, out Vector3 tip, out _, out _);
                float worst = float.MinValue;
                for (int i = 0; i < 3; i++) worst = Mathf.Max(worst, Sleeve - Mask.Off(Vector3.Lerp(from, joint, 0.6f + 0.2f * i)));
                for (int i = 1; i < 5; i++) worst = Mathf.Max(worst, Mathf.Lerp(Sleeve, 0.028f, i * 0.225f) - Mask.Off(Vector3.Lerp(joint, tip, i * 0.225f)));
                return worst;
            }

            // How much of it is needed: every bit of the way counts by how deep they still are there. A little too much of it, but it never comes all at once.
            float Enough(bool give, float swing, float all)
            {
                const int steps = 16;
                const float soft = 0.008f;
                float sum = 0f, need = 1f;
                for (int i = 0; i <= steps && need > 0f; i++)
                {
                    float far = all * i / steps;
                    need = Mathf.Min(need, Mathf.Clamp01(1f + (give ? Deep(swing, far) : Deep(far, 0f)) / soft));
                    sum += need * (i == 0 || i == steps ? 0.5f : 1f);
                }
                return all * sum / steps;
            }

            float swung = Enough(false, 0f, 1f), gives = Enough(true, swung, 0.15f);
            Deep(swung, gives);
            longer = size;
            elbow = head * to;
            hand = neck + head * (from + end);
            return hand - was;
        }

        /// <summary>What of a direction isn't along another one.</summary>
        static Vector3 Beside(Vector3 v, Vector3 along) => (v - along * Vector3.Dot(v, along)).normalized;

        static Vector3 Short(Vector3 v, float most) { float far = v.magnitude; return far > most ? v * (most / far) : v; }

        /// <summary>What's in their hands, after those were moved.</summary>
        void Bring(ref Aim a, Vector3 left, Vector3 right)
        {
            if (Treat != Food.None) { TreatAt += Spoon ? left : right; SpoonAt += right; }
            if (CamShown) Cam += right;
            if (PadShown) a.Pad += right;
        }
    }
}
