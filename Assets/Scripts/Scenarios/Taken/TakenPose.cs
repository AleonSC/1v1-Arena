using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    public enum Bone { Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the three modelled hands to show.</summary>
    public enum Grasp { Open, Grip, Fist }

    /// <summary>
    /// How the farmer and the alien stand, run, hide their eyes, drag and get dragged: where every part of a body goes, and the
    /// arms that players see of themselves. Parts are measured in Art/Taken/clothes.py.
    /// </summary>
    public sealed class TakenPose
    {
        /// <summary>How long the bones are, and where the limbs start.</summary>
        public sealed class Build { public float Upper, Fore, Thigh, Shin, Hip, Shoulder, Wide, Neck, Hips, Ankle, Stride; }
        public static readonly Build Farmer = new Build { Upper = 0.28f, Fore = 0.26f, Thigh = 0.42f, Shin = 0.42f, Hip = 0.93f, Shoulder = 0.43f, Wide = 0.215f, Neck = 0.555f, Hips = 0.095f, Ankle = 0.09f, Stride = 0.82f };
        public static readonly Build Alien = new Build { Upper = 0.38f, Fore = 0.42f, Thigh = 0.53f, Shin = 0.54f, Hip = 1.14f, Shoulder = 0.47f, Wide = 0.185f, Neck = 0.60f, Hips = 0.085f, Ankle = 0.075f, Stride = 1.05f };

        /// <summary>Where the alien has the farmer by the ankle, seen from its own feet.</summary>
        static readonly Vector3 Grip = new Vector3(0.16f, 0.72f, -0.42f);

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];

        readonly Build b;
        readonly Vector3[] hand = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), so that they never jump
        float step, amp, lean, down, held, up_, reach, aim;
        bool begun;

        static readonly Vector3 up = Vector3.up;

        public TakenPose(Build build) { b = build; }

        /// <summary>How far the farmer has been carried off from where the game has them: up the beam, or into the ship.</summary>
        public Vector3 Raise;

        /// <summary>How far they are through their stride, for the bobbing of the eyes.</summary>
        public float Beat => step * Mathf.PI / b.Stride;
        public float Moving => amp;
        /// <summary>0 on their feet, 1 on the floor.</summary>
        public float Fallen => down;

        void Put(Bone bone, Vector3 at, Quaternion turn) { At[(int)bone] = at; Turn[(int)bone] = turn; }
        public Vector3 Of(Bone bone) => At[(int)bone];

        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        /// <summary>Turned so that z goes along `ahead` and y as near to `top` as it can.</summary>
        public static Quaternion Aim(Vector3 ahead, Vector3 top)
        {
            if (ahead.sqrMagnitude < 1e-8f) ahead = Vector3.forward;
            if (Vector3.Cross(ahead, top).sqrMagnitude < 1e-8f) top = Mathf.Abs(ahead.normalized.y) < 0.9f ? up : Vector3.forward;
            return Quaternion.LookRotation(ahead, top);
        }

        /// <summary>
        /// What a closed hand holds runs across its palm and out at the thumb: where that is from the wrist, and how the torch and the gun
        /// lie in there (the gun by its grip, which leans). ForeEnd: from the grip to where the other hand goes; Muzzle: to where the barrels end.
        /// </summary>
        public static readonly Vector3 Palm = new Vector3(0f, -0.045f, 0.085f), ForeEnd = new Vector3(0f, 0.025f, 0.30f), Muzzle = new Vector3(0f, 0.086f, 0.66f);
        public static readonly Quaternion TorchLies = Quaternion.LookRotation(Vector3.left, Vector3.up), GunLies = Quaternion.LookRotation(new Vector3(-0.64f, 0f, 0.77f), new Vector3(-0.77f, 0f, -0.64f));

        /// <summary>Which way the fingers of a hand point that holds the gun this way.</summary>
        static Vector3 Around(Vector3 way, Vector3 top) => way * 0.77f - top * 0.64f;

        /// <summary>Two bones from a towards c, bent to the side of `bend`. c comes back within reach.</summary>
        static Vector3 Bend(Vector3 a, ref Vector3 c, float first, float second, Vector3 bend, out Vector3 side)
        {
            var to = c - a;
            float far = Mathf.Clamp(to.magnitude, 0.12f, (first + second) * 0.995f);
            to = to.sqrMagnitude < 1e-6f ? Vector3.down : to.normalized;
            c = a + to * far;
            side = bend - to * Vector3.Dot(bend, to);
            side = side.sqrMagnitude < 1e-6f ? Vector3.Cross(to, Vector3.right).normalized : side.normalized;
            float along = (first * first - second * second + far * far) / (2f * far);
            return a + to * along + side * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        }

        float Quick(float k, float dt) => dt <= 0f || !begun ? 1f : 1f - Mathf.Exp(-k * dt);
        static float Go(float now, float want, float speed, float dt, bool begun) => dt <= 0f || !begun ? want : Mathf.MoveTowards(now, want, speed * dt);

        /// <summary>One arm: from the shoulder to where the hand should be. from: what `want` is measured from.</summary>
        void Arm(int s, Vector3 shoulder, Vector3 from, Vector3 want, Vector3 bend, Vector3 ahead, Vector3 back, Grasp grasp, float speedy, float dt)
        {
            hand[s] = Vector3.Lerp(hand[s], want - from, Quick(speedy, dt));
            var wrist = from + hand[s];
            var elbow = Bend(shoulder, ref wrist, b.Upper, b.Fore, bend, out var outer);
            Put(s == 1 ? Bone.UpperArmR : Bone.UpperArmL, shoulder, Aim(elbow - shoulder, outer));
            Put(s == 1 ? Bone.ForearmR : Bone.ForearmL, elbow, Aim(wrist - elbow, outer));
            Put(s == 1 ? Bone.HandR : Bone.HandL, wrist, Aim((wrist - elbow).normalized + ahead, back));
            Hands[s] = grasp;
        }

        void Leg(int s, Vector3 hip, Vector3 foot, Vector3 knee, Quaternion sole)
        {
            var bent = Bend(hip, ref foot, b.Thigh, b.Shin, knee, out var front);
            Put(s == 0 ? Bone.ThighL : Bone.ThighR, hip, Aim(bent - hip, front));
            Put(s == 0 ? Bone.ShinL : Bone.ShinR, bent, Aim(foot - bent, front));
            Put(s == 0 ? Bone.FootL : Bone.FootR, foot, sole);
        }

        /// <summary>Both legs under hips that move along the ground.</summary>
        void Walk(Vector3 at, Vector3 hips, Quaternion back, Vector3 going, float yaw, float duck, float lying, Vector3 f, Vector3 r)
        {
            float ahead = Vector3.Dot(going, f), beat = Beat;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI), swing = Mathf.Sin(phase);
                var hip = hips + Vector3.Lerp(r * (b.Hips * side), back * new Vector3(b.Hips * side, 0f, 0f), lying);
                var foot = at + r * ((b.Hips + 0.025f + 0.05f * duck) * side) + up * (b.Ankle + 0.22f * amp * Mathf.Max(0f, swing)) - going * (b.Stride * 0.42f * amp * Mathf.Cos(phase)) + f * (0.10f * duck * side);
                float toe = 28f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.6f)) * ahead;
                var flat = at + f * (0.92f * b.Hip / 0.93f - 0.12f * s) + r * (0.17f * side) + up * (0.14f + 0.22f * s * Mathf.Sin(Mathf.PI * Mathf.Clamp01(lying)));
                foot = Vector3.Lerp(foot, flat, lying);
                Leg(s, hip, foot, Vector3.Lerp(f + r * ((0.12f + 0.4f * duck) * side), up, lying), Quaternion.Slerp(Quaternion.Euler(toe, yaw + (6f + 14f * duck) * side, 0f), Aim(up - f * 0.2f, -f), lying));
            }
        }

        void Stride(Vector2 going, float full, bool grounded, float dt)
        {
            float speed = going.magnitude;
            step += speed * dt;
            amp = Mathf.Lerp(amp, grounded ? Mathf.Clamp01(speed / full) : 0f, Quick(10f, dt));
        }

        // ---------------------------------------------------------------- the farmer

        /// <summary>over: how long it's been over. The torch is in the left hand, and so is what needs pulling; the gun in the right.</summary>
        public void FarmerBody(TakenState s, float over, float dt)
        {
            var me = s.Farmer;
            var it = s.Alien;
            Stride(me.Going, 3.6f, !me.Held, dt);
            float yaw = me.Yaw, t = s.Time, duck = me.Duck, stun = Mathf.Clamp01(me.Stun * 3f);
            bool won = s.Outcome > 1, dragged = me.Held && s.Outcome == 0;
            held = Go(held, dragged ? 1f : 0f, 5f, dt, begun);
            var at = V(me.At) + Raise;
            if (held > 0f) yaw = Mathf.LerpAngle(yaw, it.Yaw, held); // on their back, feet first
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, r = Vector3.Cross(up, f), look = Quaternion.Euler(-me.Pitch, yaw, 0f) * Vector3.forward;
            var going = V(me.Going);
            going = going.sqrMagnitude > 0.01f ? going.normalized : f;
            float ahead = Vector3.Dot(going, f), wiring = me.Doing == Job.Wire ? 1f : 0f, busy = me.Doing != Job.None && wiring < 1f ? 1f : 0f;

            // Dragged, they lie with their head away from the alien, and kick.
            float bow = 4f + 13f * amp * ahead * (me.Sprinting ? 1.5f : 1f) + 30f * duck + 22f * busy + 16f * stun * Mathf.Abs(Mathf.Sin(t * 21f)) - 12f * wiring;
            if (won) bow = -5f;
            lean = Mathf.Lerp(lean, bow, Quick(12f, dt));
            var hips = at + up * (b.Hip - 0.04f - 0.04f * amp + 0.03f * amp * Mathf.Cos(Beat * 2f) - 0.40f * duck - 0.18f * busy);
            if (won) hips += up * (0.02f + 0.10f * Mathf.Abs(Mathf.Sin(t * 6.5f + 0.4f)));
            var back = Quaternion.Euler(lean, yaw + 7f * amp * Mathf.Cos(Beat), stun * 7f * Mathf.Sin(t * 33f));
            float kick = Mathf.Sin(t * 9f), lying = Mathf.SmoothStep(0f, 1f, held);
            if (lying > 0f)
            {
                hips = Vector3.Lerp(hips, at - f * 0.25f + up * (0.22f + 0.03f * Mathf.Abs(kick)), lying);
                back = Quaternion.Slerp(back, Aim(up + f * 0.35f, -f + up * 0.45f) * Quaternion.Euler(0f, 6f * kick, 9f * kick), lying);
            }
            if (s.Outcome == 1) { hips = at + up * (b.Hip + 0.25f); back = Quaternion.Euler(16f * Mathf.Sin(over * 2.2f), yaw + over * 70f, 14f * Mathf.Sin(over * 1.7f)); lying = 0f; }
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, b.Neck, 0.005f);
            float nod = won ? 12f : Mathf.Clamp(me.Pitch, -55f, 55f) * 0.85f;
            Put(Bone.Head, neck, Quaternion.Slerp(s.Outcome == 1 ? back * Quaternion.Euler(-20f, 0f, 0f) : Quaternion.Euler(-nod + 2f * Mathf.Sin(t * 1.4f), yaw, 0f), back * Quaternion.Euler(24f, 12f * Mathf.Sin(t * 7f), 0f), lying));

            if (s.Outcome == 1)
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    Leg(k, hips + back * new Vector3(b.Hips * side, 0f, 0f), hips + back * new Vector3(0.2f * side, -0.72f, 0.32f * Mathf.Sin(over * 7f + k * 2.6f)), back * Vector3.forward, back * Quaternion.Euler(30f, 0f, 0f));
                }
            else Walk(at, hips, back, going, yaw, duck, lying, f, r);
            if (lying > 0.4f)
            {
                // One ankle is in the alien's hand, the other foot kicks at it.
                var hold = V(it.At) + Quaternion.Euler(0f, it.Yaw, 0f) * Grip;
                Leg(1, hips + back * new Vector3(b.Hips, 0f, 0f), Vector3.Lerp(hips + f * 0.8f, hold, lying), up + r * 0.2f, Aim(up + f * 0.3f, -f));
                Leg(0, hips - back * new Vector3(b.Hips, 0f, 0f), hips + f * (0.55f + 0.24f * kick) + up * (0.18f + 0.12f * Mathf.Cos(t * 9f)) - r * 0.16f, up - r * 0.4f, Aim(up + f * 0.5f, -f));
            }

            aim = Go(aim, me.TorchOn ? 1f : 0f, 7f, dt, begun);
            bool gun = me.Shells > 0;
            var top = Vector3.Cross(look, r);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                var shoulder = hips + back * new Vector3(b.Wide * side, b.Shoulder, 0f);
                var want = hips + r * (0.30f * side) + up * (0.02f + 0.10f * amp) + f * (0.12f + 0.26f * amp * Mathf.Cos(Beat + (k == 1 ? 0f : Mathf.PI)));
                Vector3 bend = -f + r * (0.7f * side) - up * 0.4f, fingers = Vector3.zero, palm = r * side;
                var grasp = amp > 0.75f && k == 1 ? Grasp.Fist : Grasp.Grip;
                float speedy = 14f;
                var grip = hips + r * 0.17f + up * (0.27f - 0.03f * amp) + f * 0.27f;
                if (k == 1 && gun) { want = grip; fingers = Around(look, top) * 8f; palm = r; }
                if (k == 0 && gun && aim < 0.5f) { want = grip + Aim(Around(look, top), r) * Palm + look * ForeEnd.z - top * 0.02f - r * Palm.z; fingers = (r * 0.95f + top * 0.3f) * 8f; palm = -top; }
                if (k == 0 && aim > 0.02f) { want = Vector3.Lerp(want, shoulder + look * 0.40f + r * 0.02f - up * 0.12f, aim); fingers = (r * 0.95f + top * 0.3f) * (8f * aim); palm = Vector3.Lerp(palm, -top, aim); speedy = 20f; }
                if (busy > 0f) { want = shoulder + f * 0.42f - up * (0.30f + 0.05f * Mathf.Sin(t * 9f + k * 2f)) - r * (0.06f * side); grasp = Grasp.Open; }
                if (wiring > 0f) { want = shoulder + f * (0.18f + 0.04f * Mathf.Sin(t * 13f + k)) + up * (0.42f + 0.04f * Mathf.Sin(t * 9f + k * 2f)) - r * (0.10f * side); bend = r * side - f * 0.3f; grasp = Grasp.Grip; fingers = up; }
                if (stun > 0.2f) { want = shoulder + r * (0.34f * side) + up * (0.05f + 0.12f * Mathf.Sin(t * 27f + k * 2.4f)) + f * 0.16f; grasp = Grasp.Open; }
                if (lying > 0.3f) { want = shoulder - f * (0.26f + 0.12f * Mathf.Sin(t * 8f + k * 3f)) + r * (0.28f * side) - up * 0.10f; bend = up + r * side; grasp = Grasp.Open; palm = up; }
                if (won) { want = shoulder + r * (0.20f * side) + up * (0.42f + 0.08f * Mathf.Sin(t * 13f + k * 1.3f)) + f * 0.06f; bend = r * side - f * 0.3f; palm = f; grasp = Grasp.Fist; }
                if (s.Outcome == 1) { want = shoulder + back * new Vector3(0.40f * side, 0.12f + 0.25f * Mathf.Sin(over * 8f + k * 2.4f), 0.16f); grasp = Grasp.Open; palm = up; }
                Arm(k, shoulder, hips, want, bend, fingers, palm, grasp, speedy, dt);
            }
            begun = true;
        }

        /// <summary>Their arms as they see them. eye, turn: the camera. At: where the torch and the gun are held is where those hands are.</summary>
        public void FarmerArms(TakenState s, Vector3 eye, Quaternion turn, float kick, float dt)
        {
            var me = s.Farmer;
            Stride(me.Going, 3.6f, !me.Held, dt);
            float t = s.Time, stun = Mathf.Clamp01(me.Stun * 3f);
            aim = Go(aim, me.TorchOn ? 1f : 0f, 6f, dt, begun);
            up_ = Go(up_, me.Shells > 0 || kick > 0.01f ? 1f : 0f, 4f, dt, begun);
            reach = Go(reach, me.Doing != Job.None ? 1f : 0f, 6f, dt, begun);
            var tilt = Quaternion.Euler(-24f * kick, -3.5f, 0f);
            Vector3 way = tilt * Vector3.forward, top = tilt * up, grip = new Vector3(0.155f, -0.215f - 0.01f * amp * Mathf.Abs(Mathf.Sin(Beat)), 0.30f - 0.10f * kick);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, phase = Beat + (k == 0 ? 0f : Mathf.PI);
                var want = new Vector3(0.25f * side, -0.31f, 0.40f) + new Vector3(0.02f * Mathf.Sin(phase), 0.035f * amp * Mathf.Sin(phase), 0.10f * amp * Mathf.Cos(phase));
                want.y += 0.004f * Mathf.Sin(t * 1.7f + k);
                Vector3 palm = new Vector3(0.9f * side, 0.6f, 0f), fingers = Vector3.forward * 0.7f;
                var grasp = Grasp.Grip;
                float speedy = 13f;
                if (k == 1 && up_ > 0f) { want = Vector3.Lerp(want, grip, up_); palm = Vector3.Lerp(palm, Vector3.right, up_); fingers = Vector3.Lerp(fingers, Around(way, top) * 14f, up_); speedy = 26f; }
                if (k == 0)
                {
                    float fore = up_ * (1f - aim);
                    var under = new Vector3(0.95f, 0.3f, 0f);
                    want = Vector3.Lerp(want, grip + Aim(Around(way, top), Vector3.right) * Palm + way * ForeEnd.z - top * 0.02f - Vector3.right * Palm.z, fore);
                    want = Vector3.Lerp(want, new Vector3(-0.20f, -0.19f, 0.46f), aim);
                    fingers = Vector3.Lerp(fingers, under * 14f, Mathf.Max(aim, fore)); palm = Vector3.Lerp(palm, new Vector3(0.3f, -0.95f, 0f), Mathf.Max(aim, fore));
                    speedy = Mathf.Lerp(speedy, 25f, Mathf.Max(aim, fore));
                }
                if (reach > 0f && k == 1 && up_ > 0.5f) want += new Vector3(0.05f, -0.09f, -0.04f) * reach; // the gun stays where it is
                else if (reach > 0f)
                {
                    bool wire = me.Doing == Job.Wire;
                    var work = wire ? new Vector3(0.10f * side + 0.02f * Mathf.Sin(t * 11f + k), 0.02f + 0.03f * Mathf.Sin(t * 8f + k * 2f), 0.54f) : new Vector3(0.12f * side, -0.13f + 0.03f * Mathf.Sin(t * 10f + k * 2f), 0.52f);
                    want = Vector3.Lerp(want, work, reach); fingers = Vector3.forward + up * (wire ? 0.9f : 0f); palm = new Vector3(0.4f * side, 1f, 0f); grasp = wire ? Grasp.Grip : Grasp.Open;
                }
                if (me.Held) { float tug = Mathf.Sin(t * 8f + k * 3f); want = new Vector3(0.24f * side, -0.12f + 0.06f * tug, 0.42f + 0.10f * tug); palm = new Vector3(0.3f * side, 1f, 0f); grasp = Grasp.Open; fingers = Vector3.forward; speedy = 18f; }
                if (stun > 0.2f) { want = new Vector3(0.26f * side, -0.10f, 0.46f) + new Vector3(Mathf.Sin(t * 41f + k), Mathf.Cos(t * 37f + k * 2f), 0f) * 0.02f; palm = up; grasp = Grasp.Open; speedy = 30f; }
                Own(k, eye, turn, want, new Vector3(0.24f * side, -0.32f, -0.06f), new Vector3(0.75f * side, -1f, -0.2f), fingers, palm, grasp, speedy, dt);
            }
            begun = true;
        }

        /// <summary>One arm seen by whose it is. Everything as the camera has it: right, up, ahead.</summary>
        void Own(int k, Vector3 eye, Quaternion turn, Vector3 want, Vector3 shoulder, Vector3 bend, Vector3 fingers, Vector3 palm, Grasp grasp, float speedy, float dt)
        {
            hand[k] = Vector3.Lerp(hand[k], want, Quick(speedy, dt));
            // The shoulder comes along if the hand goes farther than an arm is long: nobody sees it.
            var arm = hand[k] - shoulder;
            if (arm.magnitude > (b.Upper + b.Fore) * 0.96f) shoulder = hand[k] - arm.normalized * ((b.Upper + b.Fore) * 0.96f);
            var wrist = hand[k];
            var elbow = Bend(shoulder, ref wrist, b.Upper, b.Fore, bend, out var outer);
            Put(k == 1 ? Bone.UpperArmR : Bone.UpperArmL, eye + turn * shoulder, turn * Aim(elbow - shoulder, outer));
            Put(k == 1 ? Bone.ForearmR : Bone.ForearmL, eye + turn * elbow, turn * Aim(wrist - elbow, outer));
            Put(k == 1 ? Bone.HandR : Bone.HandL, eye + turn * wrist, turn * Aim((wrist - elbow).normalized + fingers, palm));
            Hands[k] = grasp;
        }

        // ---------------------------------------------------------------- the alien

        /// <summary>shot: seconds since it last fired.</summary>
        public void AlienBody(TakenState s, float shot, float over, float dt)
        {
            var it = s.Alien;
            var foe = s.Farmer;
            Stride(it.Going, 4.2f, it.Leaping <= 0f, dt);
            float yaw = it.Yaw, t = s.Time, dazzled = Mathf.Clamp01(it.Dazzled * 4f), leap = Mathf.Clamp01(it.Leaping * 8f), stumble = Mathf.Clamp01(it.Stumbling * 2f);
            down = Go(down, it.Down > 0.45f ? 1f : 0f, it.Down > 0.45f ? 4.5f : 2.4f, dt, begun);
            held = Go(held, it.Carrying ? 1f : 0f, 6f, dt, begun);
            aim = Go(aim, shot < 0.55f ? 1f : 0f, shot < 0.55f ? 12f : 4f, dt, begun);
            reach = Go(reach, it.Searching >= 0 ? 1f : 0f, 7f, dt, begun);
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, r = Vector3.Cross(up, f), look = Quaternion.Euler(-it.Pitch, yaw, 0f) * Vector3.forward, at = V(it.At);
            var going = V(it.Going);
            going = going.sqrMagnitude > 0.01f ? going.normalized : f;
            float ahead = Vector3.Dot(going, f), lying = Mathf.SmoothStep(0f, 1f, down);
            bool lost = s.Outcome > 1;

            float bow = 9f + 9f * amp * ahead + 34f * leap + 22f * stumble + 16f * held + 34f * reach - 16f * dazzled + 2f * Mathf.Sin(t * 1.1f);
            if (lost) bow = 30f;
            lean = Mathf.Lerp(lean, bow, Quick(11f, dt));
            var hips = at + up * (b.Hip - 0.10f - 0.05f * amp + 0.035f * amp * Mathf.Cos(Beat * 2f) + 0.28f * Mathf.Sin(leap * Mathf.PI * 0.5f) * leap - 0.16f * stumble - 0.10f * held - 0.30f * reach);
            var back = Quaternion.Euler(lean, yaw + 9f * amp * Mathf.Cos(Beat), 3f * Mathf.Sin(t * 0.9f) + 8f * dazzled * Mathf.Sin(t * 15f));
            if (lying > 0f) { hips = Vector3.Lerp(hips, at + up * 0.20f, lying); back = Quaternion.Slerp(back, Aim(up, -f + up * 0.12f), lying); }
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, b.Neck, 0.01f);
            // It never stops looking about.
            float peer = (1f - amp) * 13f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.31f + 1f), tilt = 7f * Mathf.Sin(t * 0.53f);
            Put(Bone.Head, neck, Quaternion.Slerp(Quaternion.Euler(-Mathf.Clamp(it.Pitch, -50f, 50f) * 0.85f + (dazzled > 0f ? 25f : 0f), yaw + peer + (dazzled > 0f ? 35f * Mathf.Sin(t * 9f) : 0f), tilt), back * Quaternion.Euler(-10f, 0f, 14f * Mathf.Sin(t * 3f)), lying));
            if (leap > 0.05f)
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    Leg(k, hips + r * (b.Hips * side), hips - f * (k == 0 ? 0.62f : 0.05f) - up * (k == 0 ? 0.52f : 0.62f) + r * (0.14f * side), f + r * (0.2f * side), Quaternion.Euler(45f, yaw, 0f));
                }
            else Walk(at, hips, back, going, yaw, 0.18f + 0.3f * reach, lying, f, r);

            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f;
                var shoulder = hips + back * new Vector3(b.Wide * side, b.Shoulder, 0f);
                // Long arms, carried a little in front, that never hang quite still.
                var want = hips + r * (0.30f * side + 0.02f * Mathf.Sin(t * 1.3f + k)) + up * (-0.02f + 0.05f * Mathf.Sin(t * 0.9f + k * 1.7f) * (1f - amp)) + f * (0.30f + 0.30f * amp * Mathf.Cos(Beat + (k == 1 ? 0f : Mathf.PI)));
                Vector3 bend = -f * 0.8f + r * side - up * 0.2f, fingers = -up * 0.25f + f * 0.4f, palm = r * (side * 0.7f) + up * 0.5f;
                var grasp = Grasp.Open;
                float speedy = 11f;
                if (leap > 0.05f) { want = shoulder + f * 0.62f + r * (0.20f * side) + up * 0.02f; fingers = f; palm = up; speedy = 24f; }
                if (k == 1 && aim > 0f) { want = Vector3.Lerp(want, shoulder + look * (0.74f - 0.12f * Mathf.Clamp01(1f - shot * 5f)), aim); grasp = Grasp.Fist; fingers = look * 0.5f; palm = up; speedy = 34f; }
                if (reach > 0f) { want = Vector3.Lerp(want, shoulder + f * (0.60f + 0.07f * Mathf.Sin(t * 12f + k * 2.5f)) - up * (0.25f - 0.10f * Mathf.Sin(t * 10f + k)) - r * (0.05f * side), reach); fingers = f; palm = up; speedy = 20f; }
                if (k == 1 && held > 0f && s.Outcome == 0) { want = Vector3.Lerp(want, at + Quaternion.Euler(0f, yaw, 0f) * Grip, held); bend = r + up * 0.2f; fingers = -up * 0.5f - f * 0.6f; palm = r; grasp = Grasp.Fist; speedy = 26f; }
                if (dazzled > 0f) { want = neck + f * 0.20f + r * (0.10f * side) + up * (0.13f + 0.05f * k); bend = r * side - up * 0.6f; fingers = up * 0.4f - r * (0.6f * side); palm = f; speedy = 22f; }
                if (lying > 0.3f) { want = shoulder + r * (0.55f * side) + up * (0.05f + 0.06f * Mathf.Sin(t * 6f + k)); palm = -up; grasp = Grasp.Open; }
                if (lost) { want = shoulder + f * 0.30f + r * (0.15f * side) + up * (0.35f + 0.16f * Mathf.Sin(t * 9f + k * 1.4f)); grasp = Grasp.Fist; palm = -f; fingers = up; }
                Arm(k, shoulder, hips, want, bend, fingers, palm, grasp, speedy, dt);
            }
            begun = true;
        }

        /// <summary>Its arms as it sees them.</summary>
        public void AlienArms(TakenState s, Vector3 eye, Quaternion turn, float shot, float dt)
        {
            var it = s.Alien;
            Stride(it.Going, 4.2f, it.Leaping <= 0f, dt);
            float t = s.Time, kick = Mathf.Clamp01(1f - shot * 4f), leap = Mathf.Clamp01(it.Leaping * 8f);
            held = Go(held, it.Carrying ? 1f : 0f, 6f, dt, begun);
            aim = Go(aim, shot < 0.7f ? 1f : 0f, shot < 0.7f ? 14f : 4f, dt, begun);
            reach = Go(reach, it.Searching >= 0 ? 1f : 0f, 7f, dt, begun);
            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? -1f : 1f, phase = Beat + (k == 0 ? 0f : Mathf.PI);
                var want = new Vector3(0.30f * side, -0.36f + 0.01f * Mathf.Sin(t * 1.1f + k * 2f), 0.56f) + new Vector3(0.02f * Mathf.Sin(phase), 0.03f * amp * Mathf.Sin(phase), 0.10f * amp * Mathf.Cos(phase));
                Vector3 palm = new Vector3(0.45f * side, 1f, 0f), fingers = new Vector3(-0.15f * side, 0.15f, 0.8f);
                var grasp = Grasp.Open;
                float speedy = 12f;
                if (k == 1) { want = Vector3.Lerp(want, new Vector3(0.20f, -0.24f + 0.05f * kick, 0.72f - 0.16f * kick), Mathf.Max(aim, it.RayWait <= 0f && !it.Carrying ? 0.35f : 0f)); if (aim > 0.3f) { grasp = Grasp.Fist; fingers = Vector3.forward * 1.5f + up * (0.5f * kick); speedy = 30f; } }
                if (leap > 0.05f) { want = new Vector3(0.20f * side, -0.14f, 0.92f); fingers = Vector3.forward; speedy = 26f; }
                if (reach > 0f) { want = Vector3.Lerp(want, new Vector3(0.15f * side + 0.05f * Mathf.Sin(t * 11f + k), -0.18f + 0.07f * Mathf.Sin(t * 13f + k * 2.2f), 0.78f + 0.08f * Mathf.Sin(t * 9f + k)), reach); fingers = Vector3.forward; speedy = 22f; }
                if (k == 1 && held > 0f) { want = Vector3.Lerp(want, new Vector3(0.42f, -0.52f, 0.12f), held); grasp = Grasp.Fist; }
                if (it.Dazzled > 0.1f) { want = new Vector3(0.12f * side, 0.02f - 0.05f * k + 0.02f * Mathf.Sin(t * 17f + k), 0.34f + 0.05f * k); fingers = new Vector3(-0.9f * side, 0.7f, 0f); palm = Vector3.forward; speedy = 24f; }
                if (it.Down > 0f) { want = new Vector3(0.42f * side, -0.05f + 0.05f * Mathf.Sin(t * 6f + k), 0.60f); palm = -up; }
                Own(k, eye, turn, want, new Vector3(0.24f * side, -0.40f, -0.08f), new Vector3(0.9f * side, -0.9f, -0.2f), fingers, palm, grasp, speedy, dt);
            }
            begun = true;
        }
    }
}
