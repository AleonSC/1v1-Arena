using UnityEngine;

namespace Belt.Sim
{
    /// <summary>
    /// How whoever stands at a belt holds their body, worked out from where their hand has to be. Feet step after it, the back bends as
    /// far as the arm is too short, and the head follows the hand. Everything here is as they see it themselves: x to the right, z ahead.
    /// It only looks at the game and never changes it. The people come from Art/MixedSignals/people.py, all with the same bones in the same order.
    /// </summary>
    public sealed class Worker
    {
        // The bones: the middle, then an arm and a leg on the left, then the same on the right
        public const int Pelvis = 0, Spine = 1, Chest = 3, Neck = 4, Head = 5, LeftSide = 6, PerSide = 23, Bones = LeftSide + 2 * PerSide;
        const int Clavicle = 0, Upper = 1, Fore = 2, Hand = 3, Fingers = 4, Thigh = 19, Calf = 20, Foot = 21, Toe = 22;
        /// <summary>Which bone each one hangs on. The thumb is the first of the five fingers, with three bones each.</summary>
        public static readonly int[] Parent = Parents();

        static int[] Parents()
        {
            var p = new int[Bones];
            p[0] = -1;
            for (int i = 1; i < LeftSide; i++) p[i] = i - 1;
            for (int s = 0; s < 2; s++)
            {
                int b = LeftSide + s * PerSide;
                p[b + Clavicle] = Chest; p[b + Upper] = b; p[b + Fore] = b + Upper; p[b + Hand] = b + Fore;
                for (int f = 0; f < 5; f++) for (int k = 0; k < 3; k++) p[b + Fingers + f * 3 + k] = k == 0 ? b + Hand : b + Fingers + f * 3 + k - 1;
                p[b + Thigh] = Pelvis; p[b + Calf] = b + Thigh; p[b + Foot] = b + Calf; p[b + Toe] = b + Foot;
            }
            return p;
        }

        /// <summary>What somebody is doing, for one picture.</summary>
        public struct Doing
        {
            /// <summary>Where the palm of the right hand should be.</summary>
            public Vector3 Palm;
            public bool Holds;
            /// <summary>Since something was thrown and since something was turned over, in seconds.</summary>
            public float Threw, Turned;
            /// <summary>The belts stand still, and they only watch.</summary>
            public bool Watches;
            /// <summary>1: they have won. -1: they haven't.</summary>
            public int Told;
        }

        /// <summary>Where the bones are when nothing is turned, and where they are now, and how far each is turned from there.</summary>
        readonly Vector3[] rest;
        public readonly Vector3[] At = new Vector3[Bones];
        public readonly Quaternion[] Turn = new Quaternion[Bones];
        /// <summary>Where the right palm really got to.</summary>
        public Vector3 Palm { get; private set; }

        readonly Vector3[] foot = new Vector3[2], from = new Vector3[2];
        readonly float[] step = { 1f, 1f };
        float x, lean, twist, grip, clock, still;
        Vector3 palm;
        bool begun;

        public Worker(Vector3[] rest) { this.rest = rest; for (int i = 0; i < Bones; i++) Turn[i] = Quaternion.identity; }

        static float Ease(float have, float want, float speed, float dt) => have + (want - have) * (1f - Mathf.Exp(-speed * dt));
        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        /// <summary>For the next picture. A big jump, as when somebody arrives late, is not walked.</summary>
        public void Set(Doing d, float dt)
        {
            clock += dt;
            var want = d.Palm;
            float upright = Ease(still, d.Watches ? 1f : 0f, 4f, dt); still = upright;

            float stand = Mathf.Clamp(want.x - 0.16f, Place.Left - 0.1f, Place.RightEnd);
            if (!begun || Mathf.Abs(stand - x) > 2.5f)
            {
                begun = true; x = stand; palm = want; step[0] = step[1] = 1f;
                for (int s = 0; s < 2; s++) foot[s] = Home(s);
            }
            if (!d.Watches) x = Ease(x, stand, 7f, dt);
            Step(dt);

            // The hand: quick, but not at once. Up and over for a throw
            float thrown = d.Threw < 0.5f ? Mathf.Sin(Mathf.Clamp01(d.Threw / 0.5f) * Mathf.PI) : 0f;
            palm = Vector3.Lerp(palm, want + new Vector3(0f, 0.34f, 0.16f) * thrown, 1f - Mathf.Exp(-36f * dt));
            grip = Ease(grip, d.Holds ? 1f : 0f, 18f, dt);

            // How far to bend: as little as gets the hand there
            var reach = palm;
            float need = Mathf.Lerp(7f, 2f, upright), arm = (rest[R(Fore)] - rest[R(Upper)]).magnitude + (rest[R(Hand)] - rest[R(Fore)]).magnitude;
            float turn = Mathf.Clamp((reach.x - x) * 42f - 6f, -32f, 26f) * (1f - upright);
            if (!d.Watches)
                for (; need < 60f; need += 3f)
                {
                    Back(need, turn);
                    var wrist = reach + new Vector3(0f, 0.04f, -0.08f);
                    if ((wrist - At[R(Upper)]).magnitude < arm * 0.93f) break;
                }
            lean = Ease(lean, need, 11f, dt); twist = Ease(twist, turn, 9f, dt);
            Back(lean, twist);
            Legs();

            // The right arm
            if (upright < 0.5f)
            {
                var ahead = reach - At[R(Upper)]; ahead.y = 0f;
                var fingers = (ahead.normalized * 0.8f + new Vector3(0f, -0.42f - 0.1f * grip, 0.35f)).normalized;
                float roll = d.Turned < Rules.TurnTakes ? 55f * Mathf.Sin(d.Turned / Rules.TurnTakes * Mathf.PI) : 0f;
                Arm(1, reach, fingers, Quaternion.AngleAxis(roll, fingers) * new Vector3(0f, -1f, 0.1f), Mathf.Lerp(16f, 38f, grip));
            }
            else if (d.Told > 0) Arm(1, new Vector3(x + 0.34f, 1.86f + 0.07f * Mathf.Sin(clock * 11f), Place.Stand + 0.16f), new Vector3(0f, 1f, 0.15f), new Vector3(-0.4f, 0f, -1f), 78f);
            else Hang(1, d.Told);

            // The left one rests on the rail
            if (upright < 0.5f) Arm(0, new Vector3(x - 0.27f, Place.Top + 0.065f, -0.315f), new Vector3(0.35f, -0.18f, 1f), new Vector3(0f, -1f, 0.05f), 24f);
            else if (d.Told > 0) Arm(0, new Vector3(x - 0.34f, 1.86f + 0.07f * Mathf.Sin(clock * 11f + 0.6f), Place.Stand + 0.16f), new Vector3(0f, 1f, 0.15f), new Vector3(0.4f, 0f, -1f), 78f);
            else Hang(0, d.Told);
        }

        static int R(int part) => LeftSide + PerSide + part;
        static int Of(int side, int part) => LeftSide + side * PerSide + part;

        // ---------------------------------------------------------------- the back and the head

        void Back(float bend, float turn)
        {
            float breath = Mathf.Sin(clock * 1.7f) * 0.6f, down = bend * Mathf.Deg2Rad;
            var hips = new Vector3(x, rest[Pelvis].y - 0.022f - 0.07f * (1f - Mathf.Cos(down)), Place.Stand - 0.05f * Mathf.Sin(down) + Shift().z);
            hips.x += Shift().x;
            Put(Pelvis, hips, Quaternion.Euler(bend * 0.42f, turn * 0.3f, 0f));
            for (int i = 0; i < 3; i++) Put(Spine + i, Quaternion.Euler(bend * (0.42f + 0.2f * (i + 1)) + breath, turn * (0.3f + 0.24f * (i + 1)), 0f));
            // Clavicles go along with the chest
            for (int s = 0; s < 2; s++) { Put(Of(s, Clavicle), Turn[Chest]); Follow(Of(s, Upper)); }
        }

        /// <summary>The weight is over whichever foot is down.</summary>
        Vector3 Shift() => new Vector3(((step[0] < 1f ? 1f : 0f) - (step[1] < 1f ? 1f : 0f)) * 0.02f, 0f, 0f);

        void Look(Vector3 at, float much)
        {
            Put(Neck, Quaternion.Slerp(Turn[Chest], Quaternion.Euler(lean * 0.7f, twist * 0.8f, 0f), 0.6f));
            Follow(Head);
            var way = at - (At[Head] + new Vector3(0f, 0.09f, 0.08f));
            float yaw = Mathf.Clamp(Mathf.Atan2(way.x, Mathf.Max(0.12f, way.z)) * Mathf.Rad2Deg, -62f, 62f), pitch = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -20f, 58f);
            headYaw = Mathf.Lerp(headYaw, yaw, much); headPitch = Mathf.Lerp(headPitch, pitch * 0.82f, much);
            Put(Head, Quaternion.Euler(headPitch, headYaw, 0f));
            Put(Neck, Quaternion.Slerp(Turn[Chest], Turn[Head], 0.45f)); Follow(Head);
        }
        float headYaw, headPitch = 25f;

        /// <summary>Where they look: afterwards, once the hand is where it is.</summary>
        public void LookAt(Vector3 at, float dt) => Look(at, 1f - Mathf.Exp(-9f * dt));

        // ---------------------------------------------------------------- legs

        Vector3 Home(int s) => new Vector3(x + (s == 0 ? -0.13f : 0.13f), 0f, Place.Stand + (s == 0 ? 0.03f : -0.05f));

        /// <summary>One foot after the other goes to where it should be. The quicker they have to be, the longer the steps.</summary>
        void Step(float dt)
        {
            for (int s = 0; s < 2; s++)
            {
                if (step[s] >= 1f) continue;
                step[s] = Mathf.Min(1f, step[s] + dt / 0.17f);
                foot[s] = Vector3.Lerp(from[s], Home(s) + ahead[s], Smooth(step[s]));
            }
            if (step[0] < 0.75f || step[1] < 0.75f) return;
            float left = Home(0).x - foot[0].x, right = Home(1).x - foot[1].x;
            int next = Mathf.Abs(left) > Mathf.Abs(right) + 0.02f || Mathf.Abs(left - right) <= 0.02f && left < 0f ? 0 : 1;
            float off = next == 0 ? left : right;
            if (Mathf.Abs(off) < 0.09f || step[next] < 1f) return;
            from[next] = foot[next]; step[next] = 0f;
            ahead[next] = new Vector3(Mathf.Clamp(off * 0.25f, -0.10f, 0.10f), 0f, 0f);
        }
        readonly Vector3[] ahead = new Vector3[2];

        void Legs()
        {
            for (int s = 0; s < 2; s++)
            {
                int thigh = Of(s, Thigh), calf = Of(s, Calf), down = Of(s, Foot);
                Follow(thigh);
                float up = step[s] < 1f ? Mathf.Sin(step[s] * Mathf.PI) * 0.07f : 0f, tip = step[s] < 1f ? Mathf.Sin(step[s] * Mathf.PI) * 14f : 0f;
                var flat = Quaternion.Euler(tip, s == 0 ? -7f : 9f, 0f);
                var ankle = foot[s] + new Vector3(0f, rest[down].y + up, rest[down].z);
                Two(thigh, calf, down, ankle, new Vector3(s == 0 ? -0.15f : 0.15f, 0f, 1f));
                Put(down, flat);
                Put(Of(s, Toe), flat);
            }
        }

        // ---------------------------------------------------------------- arms

        void Hang(int s, int told)
        {
            float side = s == 0 ? -1f : 1f;
            if (told < 0) Arm(s, new Vector3(x + side * 0.185f, 1.00f, Place.Stand + 0.02f), new Vector3(-side * 0.55f, -0.25f, 0.8f), new Vector3(-side, 0f, -0.35f), 30f);
            else Arm(s, new Vector3(x + side * 0.29f, 0.80f, Place.Stand + 0.09f), new Vector3(-side * 0.05f, -1f, 0.18f), new Vector3(-side, 0f, -0.1f), 26f);
        }

        /// <summary>The palm goes there, with the fingers this way and the inside of the hand facing that way.</summary>
        void Arm(int s, Vector3 to, Vector3 fingers, Vector3 inside, float curl)
        {
            int clavicle = Of(s, Clavicle), upper = Of(s, Upper), fore = Of(s, Fore), hand = Of(s, Hand);
            // The shoulder helps a little
            var way = to - At[upper]; var plain = Turn[Chest] * (rest[upper] - rest[clavicle]);
            Put(clavicle, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(plain, plain + way * 0.22f), 0.8f) * Turn[Chest]);
            Follow(upper);

            // As it is when nothing is turned: along the fingers, and out of the palm
            Vector3 along = (rest[hand + 7] - rest[hand]).normalized, across = rest[hand + 4] - rest[hand + 13], out_ = Vector3.Cross(along, across).normalized;
            if (out_.x * (s == 0 ? 1f : -1f) - out_.y < 0f) out_ = -out_; // towards the body
            var turn = Frame(fingers, inside) * Quaternion.Inverse(Frame(along, out_));
            var middle = along * 0.085f + out_ * 0.030f;
            Two(upper, fore, hand, to - turn * middle, new Vector3(s == 0 ? -0.75f : 0.75f, -0.75f, -0.45f));

            // Half of the hand's roll is done by the forearm
            var bone = (At[hand] - At[fore]).normalized; var q = turn * Quaternion.Inverse(Turn[fore]);
            float roll = 2f * Mathf.Atan2(q.x * bone.x + q.y * bone.y + q.z * bone.z, q.w) * Mathf.Rad2Deg;
            roll = Mathf.Repeat(roll + 180f, 360f) - 180f;
            Turn[fore] = Quaternion.AngleAxis(Mathf.Clamp(roll, -140f, 140f) * 0.55f, bone) * Turn[fore];
            Turn[hand] = turn;

            var bend = Vector3.Cross(along, out_);
            for (int f = 0; f < 5; f++)
                for (int k = 0; k < 3; k++)
                {
                    int b = hand + 1 + f * 3 + k;
                    float by = f == 0 ? curl * 0.35f * (k + 0.5f) : curl * (k + 0.7f) * (0.85f + 0.08f * f);
                    Put(b, turn * Quaternion.AngleAxis(Mathf.Min(by, 175f), bend));
                }
            var got = At[hand] + turn * middle;
            if (s == 1) Palm = got;
        }

        static Quaternion Frame(Vector3 ahead, Vector3 up)
        {
            up -= ahead * (Vector3.Dot(up, ahead) / ahead.sqrMagnitude);
            return Quaternion.LookRotation(ahead.normalized, up.normalized);
        }

        /// <summary>Two bones in a row, such as a thigh and a calf: the end gets there, the joint points towards pole.</summary>
        void Two(int a, int b, int c, Vector3 to, Vector3 pole)
        {
            Vector3 first = rest[b] - rest[a], second = rest[c] - rest[b], whole = rest[c] - rest[a];
            float l1 = first.magnitude, l2 = second.magnitude;
            var way = to - At[a];
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(l1 - l2) + 0.02f, (l1 + l2) * 0.997f);
            way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down;
            pole = (pole - way * Vector3.Dot(pole, way)).normalized;
            float along = (l1 * l1 - l2 * l2 + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - along * along));
            Vector3 joint = At[a] + way * along + pole * off, end = At[a] + way * far;
            var out_ = first - whole * (Vector3.Dot(first, whole) / whole.sqrMagnitude); // which way it is bent already
            Turn[a] = Frame(joint - At[a], pole) * Quaternion.Inverse(Frame(first, out_));
            At[b] = joint;
            Turn[b] = Frame(end - joint, pole) * Quaternion.Inverse(Frame(second, out_));
            At[c] = end;
        }

        // ---------------------------------------------------------------- bones

        void Put(int b, Vector3 at, Quaternion turn) { At[b] = at; Turn[b] = turn; }
        void Put(int b, Quaternion turn) { Follow(b); Turn[b] = turn; }
        /// <summary>It is where the bone it hangs on takes it.</summary>
        void Follow(int b) { int p = Parent[b]; At[b] = At[p] + Turn[p] * (rest[b] - rest[p]); }
    }
}
