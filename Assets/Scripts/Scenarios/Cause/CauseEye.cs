using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>One player's eyes: where the camera is, with the bobbing, the knocks and the nerves; and how it ends.</summary>
    public sealed class CauseEye
    {
        public const float DriverFov = 76f, OfficerFov = 70f;

        public Vector3 At;
        public Quaternion Turn = Quaternion.identity;
        public float Fov = DriverFov;
        /// <summary>Degrees the view has been knocked by: up, and to the side. They wear off.</summary>
        public float Kick, Roll;
        /// <summary>Whether they look out of a head, so that its body can't be seen but its hands can.</summary>
        public bool Inside = true;
        float tilt, close, lean;
        bool begun;

        float Quick(float k, float dt) => dt <= 0f || !begun ? 1f : 1f - Mathf.Exp(-k * dt);

        void Settle(float dt)
        {
            if (dt <= 0f) return;
            Kick = Mathf.Lerp(Kick, 0f, 1f - Mathf.Exp(-7f * dt));
            Roll = Mathf.Lerp(Roll, 0f, 1f - Mathf.Exp(-5f * dt));
        }

        /// <summary>yaw, pitch: with what the joiner's own mouse did since the last update came.</summary>
        public void Driver(CauseState s, float yaw, float pitch, float dt)
        {
            Settle(dt);
            Inside = true;
            var d = s.Driver;
            float t = s.Time, busy = d.Doing != Job.None ? 1f : 0f, startled = Mathf.Clamp01(d.Startled * 3f), flinch = Mathf.Clamp01(d.Flinching * 2f);
            lean = Mathf.Lerp(lean, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(60f, 125f, yaw)), Quick(20f, dt));
            close = Mathf.Lerp(close, busy, Quick(6f, dt));
            At = Car.Eye + new Vector3(0.24f, 0.02f, -0.04f) * lean + new Vector3(0.004f * Mathf.Sin(t * 0.9f), 0.005f * Mathf.Sin(t * 1.6f), 0f) + Vector3.up * (0.05f * startled * Mathf.Sin(t * 20f) * 0.3f);
            // They bend towards what their hands are at.
            if (d.Which >= 0) At += (StopSim.Place(d.Which) - At).normalized * (0.075f * close);
            float shiver = s.Phase == Phase.Look ? 0.35f * (1f - d.Nerve) + 1.6f * flinch : 0f;
            Turn = Quaternion.Euler(-Mathf.Clamp(pitch + Kick + shiver * Mathf.Sin(t * 41f), -85f, 85f), yaw + shiver * 0.7f * Mathf.Sin(t * 37f), Roll + 2.5f * startled * Mathf.Sin(t * 33f) + 0.4f * Mathf.Sin(t * 0.7f));
            float pulse = s.Phase == Phase.Look ? 1.6f * Mathf.Exp(-Mathf.Repeat(d.Beat + 0.5f, 1f) * 7f) : 0f;
            Fov = Mathf.Lerp(Fov, DriverFov - 5f * close, Quick(8f, dt)) - pulse * Quick(30f, dt);
            begun = true;
        }

        /// <summary>cruiser: where it is, since they come along in it.</summary>
        public void Officer(CauseState s, CausePose pose, Vector3 cruiser, float yaw, float pitch, float dt)
        {
            Settle(dt);
            Inside = true;
            var o = s.Officer;
            float t = s.Time, amp = pose.Moving, beat = pose.Beat;
            if (s.Phase == Phase.Hide)
            {
                // Parked at the end of the bridge, beside a billboard, with a doughnut.
                At = new Vector3(2.9f, 1.32f, -58f);
                Turn = Quaternion.Euler(1f + 0.3f * Mathf.Sin(t * 0.7f), -11f + 5f * Mathf.Sin(t * 0.21f), 0f);
                Fov = 62f;
                Inside = false;
                return;
            }
            float strafe = Vector2.Dot(o.Going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad)));
            tilt = Mathf.Lerp(tilt, -strafe * 0.45f, Quick(8f, dt));
            At = o.Eye + Vector3.up * (0.022f * amp * Mathf.Cos(beat * 2f)) + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (0.016f * amp * Mathf.Sin(beat));
            float wind = s.Trouble == Nuisance.Truck ? Mathf.Exp(-Mathf.Pow((s.TroubleFor - Rules.PassesAt - 0.25f) * 2.2f, 2f)) : 0f;
            Turn = Quaternion.Euler(-Mathf.Clamp(pitch + Kick + 2f * wind * Mathf.Sin(t * 29f), -85f, 85f), yaw, tilt + Roll + 0.35f * amp * Mathf.Sin(beat) + 3f * wind * Mathf.Sin(t * 23f));
            Fov = Mathf.Lerp(Fov, OfficerFov - (o.Progress > 0f && s.Phase == Phase.Look ? 7f : 0f), Quick(7f, dt));
            if (s.Phase == Phase.Stop && s.Since < Rules.GetOut)
            {
                // Rolls up behind the car, stops, and gets out.
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.7f, Rules.GetOut, s.Since));
                var seat = cruiser + new Vector3(-0.38f, 1.24f, 0.30f);
                At = Vector3.Lerp(seat, At, k) + Vector3.up * (0.12f * Mathf.Sin(k * Mathf.PI)) + Vector3.left * (0.5f * Mathf.Sin(k * Mathf.PI));
                Turn = Quaternion.Slerp(Quaternion.Euler(2f + 2.5f * Mathf.Exp(-Mathf.Pow((s.Since - 1.5f) * 4f, 2f)), 1.5f, 0f), Turn, k) * Quaternion.Euler(0f, -28f * Mathf.Sin(k * Mathf.PI), 4f * Mathf.Sin(k * Mathf.PI));
                Inside = k > 0.6f;
            }
            begun = true;
        }

        // ---------------------------------------------------------------- how it ends

        bool chosen;
        Vector3 from;
        Quaternion fromTurn;

        /// <summary>It's over: out of their head, and round the car, or after it. what: what there is to look at.</summary>
        public void Leave(CauseState s, Vector3 what, float over, float dt)
        {
            if (!chosen) { chosen = true; from = At; fromTurn = Turn; }
            float k = Mathf.SmoothStep(0f, 1f, over / 0.7f);
            Vector3 spot, look;
            if (s.Outcome == 1)
            {
                // From in front, through the open window: everybody's hands where they can be seen.
                float a = (-52f + 7f * over) * Mathf.Deg2Rad, side = s.Officer.At.x > 0f ? -1f : 1f;
                spot = new Vector3(-side * Mathf.Abs(Mathf.Sin(a)) * 3.1f, 1.62f - 0.03f * over, 0.35f + Mathf.Cos(a) * 3.1f);
                look = Vector3.Lerp(what, new Vector3(-0.1f, 1.12f, 0.1f), 0.55f);
            }
            else
            {
                spot = new Vector3(2.0f + 0.03f * over, 1.45f + 0.08f * over, -7.4f + 0.25f * over);
                look = Vector3.Lerp(what, new Vector3(-0.3f, 1.0f, 0f), 0.25f);
            }
            At = Vector3.Lerp(from, spot, k);
            Turn = Quaternion.Slerp(fromTurn, CausePose.Aim(look - spot, Vector3.up), k);
            Fov = Mathf.Lerp(Fov, s.Outcome == 1 ? 46f : 50f, Quick(4f, dt));
            Inside = false;
        }
    }
}
