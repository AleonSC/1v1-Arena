using Dibs.Sim;
using UnityEngine;

namespace Dibs
{
    /// <summary>
    /// Somebody with bones. A pose is how far each bone is turned from where it hangs at rest, in degrees: x forwards and back, y about itself, z to the
    /// side. How high they stand follows from their feet, or, if they lie, from whatever is lowest. The shader bends the skin.
    /// </summary>
    public sealed class DibsBody
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, CalfL = 12, FootL = 13, ThighR = 14, CalfR = 15, FootR = 16, Count = 17;

        readonly Prop prop;
        readonly DibsLook.Rig rig;
        readonly Vector3[] now = new Vector3[Count], to = new Vector3[Count];
        readonly Quaternion[] turn = new Quaternion[Count];
        readonly Vector3[] joint = new Vector3[Count];
        readonly Vector4[] rows = new Vector4[Count * 3];
        float phase, pitch, wantPitch, drop;
        bool fresh = true, lies;
        bool seated;
        Vector3 at; Quaternion facing = Quaternion.identity; float big;

        /// <summary>A foot has just come down.</summary>
        public bool Stepped { get; private set; }
        public Vector3 Top => at + Vector3.up * (1.95f * big);
        public float Phase => phase;

        public DibsBody(Transform parent, string who, float size = 1f) { prop = new Prop(parent, who, true, -1, true); rig = DibsLook.Bones(who); big = size; }

        public bool Shown { get => prop.Shown; set => prop.Shown = value; }
        public void Fresh() => fresh = true;
        public void Tint(Color c, float much) => prop.Tint(c, much);

        static Vector3 V(float x, float y = 0f, float z = 0f) => new Vector3(x, y, z);
        void Set(int bone, float x, float y = 0f, float z = 0f) => to[bone] = new Vector3(x, y, z);
        void Arms(Vector3 l, Vector3 fl, Vector3 r, Vector3 fr) { to[ArmL] = l; to[ForeL] = fl; to[ArmR] = r; to[ForeR] = fr; }

        // ---------------------------------------------------------------- poses

        void Stand(float time, float luck)
        {
            for (int i = 0; i < Count; i++) to[i] = Vector3.zero;
            float w = Mathf.Sin(time * 2f + luck);
            Arms(V(1.5f * w, 0f, 36f), V(-10f), V(-1.5f * w, 0f, -36f), V(-14f));
            Set(Chest, 1.5f * w); Set(Head, 0f, 16f * Mathf.Sin(time * 0.6f + luck * 2f));
            wantPitch = 0f; lies = false;
        }

        /// <summary>how: 0 a stroll, 1 a sprint. k: a left and a right step, 0 to 1.</summary>
        void Stride(float k, float how)
        {
            for (int s = 0; s < 2; s++)
            {
                float a = (k + s * 0.5f) * Mathf.PI * 2f, c = Mathf.Cos(a), n = Mathf.Sin(a);
                float thigh = Mathf.Lerp(-3f - 23f * c, -22f - 50f * c, how), calf = Mathf.Lerp(16f + 2f * c - 16f * n, 54f + 6f * c - 44f * n, how), foot = Mathf.Lerp(0f, -8f - 26f * c, how);
                Set(s == 0 ? ThighL : ThighR, thigh); Set(s == 0 ? CalfL : CalfR, Mathf.Max(2f, calf)); Set(s == 0 ? FootL : FootR, foot);
                float side = s == 0 ? 1f : -1f, arm = Mathf.Lerp(20f * c, 4f + 50f * c, how);
                to[s == 0 ? ArmL : ArmR] = V(arm, 0f, side * Mathf.Lerp(37f, 38f, how)); to[s == 0 ? ForeL : ForeR] = V(Mathf.Lerp(-16f, -82f, how) + (how > 0.5f ? 12f * c : 0f));
            }
            float t = Mathf.Cos(k * Mathf.PI * 2f);
            Set(Hips, Mathf.Lerp(1f, 7f, how), -5f * t * how); Set(Chest, Mathf.Lerp(2f, 9f, how), 13f * t * how); Set(Head, -11f * how, -8f * t * how);
        }

        void March(float speed, float how, float dt)
        {
            float last = phase;
            phase = Mathf.Repeat(phase + speed / Mathf.Lerp(1.35f, 2.75f, how) * dt, 1f);
            Stepped = phase < last || last < 0.5f && phase >= 0.5f;
        }

        // ---------------------------------------------------------------- one of the two

        /// <summary>used: how long ago they used something.</summary>
        public void Play(Runner me, Vector3 where, float yaw, float time, float used, float dt)
        {
            Stepped = false;
            float speed = me.Vel.magnitude, how = Mathf.InverseLerp(2.2f, 5f, speed), haste = 18f, lean = 0f;
            Stand(time, me.Who * 2f);
            if (me.Act == Act.Free || me.Act == Act.Shove)
            {
                if (me.High > 0.05f && me.Float <= 0f)
                {
                    // Over it
                    Set(ThighL, -78f); Set(CalfL, 40f); Set(ThighR, 34f); Set(CalfR, 62f); Set(FootR, 30f); Arms(V(30f, 0f, 60f), V(-40f), V(-60f, 0f, -50f), V(-40f)); Set(Chest, 12f); haste = 26f;
                }
                else if (me.Float > 0f && me.High > 0.4f)
                {
                    float w = Mathf.Sin(time * 5f);
                    Set(ThighL, -30f + 16f * w); Set(CalfL, 40f + 10f * w); Set(ThighR, -4f - 16f * w); Set(CalfR, 34f - 10f * w); haste = 12f;
                }
                else if (speed > 0.3f) { March(speed, how, dt); Stride(phase, how); haste = 40f; }
                if (me.Pecked && !lies) { float w = Mathf.Sin(time * 23f); Arms(V(-120f + 26f * w, 0f, 30f), V(-30f), V(-120f - 26f * w, 0f, -30f), V(-30f)); Set(Head, 20f, 20f * w); haste = 30f; }
                if (me.Float > 0f || me.Shield > 0f) { to[ArmR] = V(-150f, 0f, -26f); to[ForeR] = V(-14f); }
                else if (used < 0.34f) { float k = used / 0.34f; to[ArmR] = V(Mathf.Lerp(-165f, -30f, Mathf.Clamp01(k * 1.6f)), 0f, -30f); to[ForeR] = V(Mathf.Lerp(-60f, -8f, k)); Set(Chest, 12f, Mathf.Lerp(-26f, 22f, k)); haste = 46f; }
                if (me.Act == Act.Shove) { Arms(V(-78f, 0f, 38f), V(-12f), V(-78f, 0f, -38f), V(-12f)); Set(Chest, 18f); lean = 12f; haste = 46f; }
                if (me.Seat > 0f && speed < 1.5f) { Set(ThighR, -64f * me.Seat); Set(CalfR, 60f * me.Seat); Arms(V(-60f, 0f, 38f), V(-20f), V(-95f, 0f, -20f), V(-10f)); Set(Chest, 22f * me.Seat); }
            }
            switch (me.Act)
            {
                case Act.Trip:
                {
                    float k = me.T / Rules.Trip, w = Mathf.Sin(time * 30f);
                    March(4f, 0.6f, dt); Stride(phase, 0.6f); Stepped = false;
                    Arms(V(-80f + 40f * w, 0f, 0f), V(-20f), V(-80f - 40f * w, 0f, 0f), V(-20f)); lean = 38f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); haste = 30f;
                    break;
                }
                case Act.Down:
                {
                    // Over backwards, and up again
                    float up = Mathf.InverseLerp(Rules.Down - 0.45f, Rules.Down, me.T), air = Mathf.Clamp01(1f - me.T * 2f);
                    Arms(V(-30f - 60f * air, 0f, -20f), V(-20f), V(-30f - 60f * air, 0f, 20f), V(-20f));
                    Set(ThighL, -34f - 40f * air); Set(CalfL, 40f); Set(ThighR, -14f - 50f * air); Set(CalfR, 24f); Set(Head, 14f);
                    lean = -84f * Mathf.Min(Mathf.Clamp01(me.T * 5f), 1f - up); lies = up < 0.9f; haste = 26f;
                    break;
                }
                case Act.Slip:
                {
                    float up = Mathf.InverseLerp(Rules.Slide - 0.3f, Rules.Slide, me.T), w = Mathf.Sin(time * 22f);
                    Arms(V(-60f + 30f * w, 0f, -50f), V(-10f), V(-60f - 30f * w, 0f, 50f), V(-10f)); Set(ThighL, -70f); Set(CalfL, 14f); Set(ThighR, -58f); Set(CalfR, 24f); Set(Chest, 20f);
                    lean = -46f * (1f - up); lies = up < 0.9f; haste = 34f;
                    break;
                }
                case Act.In: Climb(); break;
            }
            wantPitch = lean;
            Settle(where, Quaternion.Euler(0f, 90f - yaw, 0f), me.High, haste, dt);
        }

        /// <summary>One foot is in already.</summary>
        void Climb() { Set(ThighR, -78f); Set(CalfR, 70f); Set(ThighL, -14f); Set(CalfL, 20f); Arms(V(-60f, 0f, 30f), V(-40f), V(-110f, 0f, -20f), V(-30f)); Set(Chest, 26f); Set(Head, 14f); }

        /// <summary>Who sits in the car, and how: at the wheel, next to it, where they wanted to be, or behind that.</summary>
        public enum Chair { Wheel, Won, Lost }

        /// <summary>In one of the car's seats. hips: where they are, which is what counts here: the car is as high as it is.</summary>
        public void Sit(Vector3 hips, Quaternion way, Chair chair, float time, float dt)
        {
            float w = Mathf.Sin(time * 9f);
            Stand(time, 0f); Stepped = false;
            // Leaning back a little, as the seats do, with their knees up and their feet on the floor
            Set(Hips, -9f); Set(ThighL, -101f, 0f, -5f); Set(ThighR, -101f, 0f, 5f); Set(CalfL, 72f); Set(CalfR, 72f); Set(FootL, 32f); Set(FootR, 32f);
            switch (chair)
            {
                case Chair.Wheel: Set(Hips, -3f); Set(Chest, 8f); Set(ThighL, -107f, 0f, -5f); Set(ThighR, -107f, 0f, 5f); Arms(V(-47f, 38f, 16f), V(-54f, 5f), V(-57f, -21f, -30f), V(-47f, -12f)); Set(Head, 5f, 10f * Mathf.Sin(time * 0.8f)); break;
                case Chair.Won: // both fists up, but not through the roof
                    Arms(V(-60f + 6f * w, 45f, 8f), V(-101f + 9f * w, 8f), V(-60f - 6f * w, -45f, -8f), V(-101f - 9f * w, -8f)); Set(Chest, 4f, 5f * w); Set(Head, 2f, 10f * w); break;
                default: // arms folded, and not looking at anybody
                    Set(CalfL, 79f); Set(CalfR, 79f); Set(FootL, 26f); Set(FootR, 26f);
                    Arms(V(-34f, 0f, 30f), V(-84f, 40f), V(-34f, 0f, -30f), V(-84f, -40f)); Set(Head, 22f, -20f); Set(Chest, 8f); break;
            }
            wantPitch = 0f; lies = false;
            Settle(hips, way, 0f, 20f, dt, true);
        }

        /// <summary>Mom, behind her cart. Nothing out there is any reason to hurry.</summary>
        public void Stroll(Vector3 where, float yaw, float speed, float time, float dt)
        {
            Stand(time, 1f);
            if (speed > 0.05f) { March(speed, 0f, dt); Stride(phase, 0f); }
            Arms(V(-52f, 0f, 36f), V(-24f), V(-52f, 0f, -36f), V(-24f));
            wantPitch = 0f;
            Settle(where, Quaternion.Euler(0f, 90f - yaw, 0f), 0f, 14f, dt);
        }

        /// <summary>Whoever stands at a register. beep: 1 just after something went over the glass.</summary>
        public void Till(Vector3 where, float yaw, float beep, float time, float dt)
        {
            Stand(time, 3f);
            Arms(V(-44f - 16f * beep, 0f, 24f), V(-54f, 20f * beep), V(-44f, 0f, -28f), V(-50f)); Set(Head, 16f, 12f * beep);
            wantPitch = 0f;
            Settle(where, Quaternion.Euler(0f, 90f - yaw, 0f), 0f, 12f, dt);
        }

        // ---------------------------------------------------------------- putting it together

        void Settle(Vector3 where, Quaternion way, float high, float haste, float dt, bool sits = false)
        {
            if (sits != seated) { seated = sits; fresh = true; }
            float k = fresh ? 1f : 1f - Mathf.Exp(-haste * dt);
            for (int i = 0; i < Count; i++) now[i] = Vector3.Lerp(now[i], to[i], k);
            pitch = Mathf.Lerp(pitch, wantPitch, fresh ? 1f : 1f - Mathf.Exp(-20f * dt));
            float low = 99f;
            for (int i = 0; i < Count; i++)
            {
                var e = i == Hips ? now[i] + V(pitch) : now[i];
                var own = Quaternion.AngleAxis(e.x, Vector3.right) * Quaternion.AngleAxis(e.z, Vector3.forward) * Quaternion.AngleAxis(e.y, Vector3.up);
                int up = rig.Parent[i];
                if (up < 0) { turn[i] = own; joint[i] = rig.At[i]; }
                else { turn[i] = turn[up] * own; joint[i] = joint[up] + turn[up] * (rig.At[i] - rig.At[up]); }
                bool foot = i == FootL || i == FootR;
                if (foot) low = Mathf.Min(low, joint[i].y - rig.At[i].y);
                else if (lies) low = Mathf.Min(low, joint[i].y - (i == Head ? 0.02f : 0.11f));
            }
            if (seated) low = joint[Hips].y;
            drop = fresh ? low : Mathf.Lerp(drop, low, 1f - Mathf.Exp(-45f * dt));
            fresh = false;
            for (int i = 0; i < Count; i++)
            {
                Vector3 x = turn[i] * Vector3.right, y = turn[i] * Vector3.up, z = turn[i] * Vector3.forward, p = joint[i] - turn[i] * rig.At[i] - Vector3.up * drop;
                rows[i * 3] = new Vector4(x.x, y.x, z.x, p.x); rows[i * 3 + 1] = new Vector4(x.y, y.y, z.y, p.y); rows[i * 3 + 2] = new Vector4(x.z, y.z, z.z, p.z);
            }
            at = where + Vector3.up * high; facing = way;
            prop.Bones(rows);
            prop.Put(at, way, big);
        }

        /// <summary>Where a joint is now, and what is that far from it.</summary>
        public Vector3 Where(int bone, Vector3 off) => at + facing * ((joint[bone] - Vector3.up * drop + turn[bone] * off) * big);
        public Quaternion Turned(int bone) => facing * turn[bone];
        /// <summary>What the right hand holds.</summary>
        public Vector3 Grip => Where(HandR, new Vector3(0.08f, -0.08f, 0f));
    }
}
