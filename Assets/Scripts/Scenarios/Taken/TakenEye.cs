using Abduction.Sim;
using UnityEngine;

namespace Abduction
{
    /// <summary>One player's eyes: where the camera is, with the bobbing, the knocks and being dragged; from behind the ship while it flies; and how it ends.</summary>
    public sealed class TakenEye
    {
        public const float FarmerFov = 74f, AlienFov = 80f, PilotFov = 62f, PilotFar = 25f;

        public Vector3 At;
        public Quaternion Turn = Quaternion.identity;
        public float Fov = FarmerFov;
        /// <summary>Degrees the view has been knocked by: up, and to the side. They wear off.</summary>
        public float Kick, Roll;
        /// <summary>Whether they look out of a head, so that its body can't be seen but its arms can.</summary>
        public bool Inside = true;
        float lying, leap, wide = 1f, tilt, down, side;
        Vector2 ahead;
        bool begun;

        static readonly Vector3 up = Vector3.up;
        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        float Quick(float k, float dt) => dt <= 0f || !begun ? 1f : 1f - Mathf.Exp(-k * dt);
        float Go(float now, float want, float speed, float dt) => dt <= 0f || !begun ? want : Mathf.MoveTowards(now, want, speed * dt);

        void Settle(float dt)
        {
            if (dt <= 0f) return;
            Kick = Mathf.Lerp(Kick, 0f, 1f - Mathf.Exp(-7f * dt));
            Roll = Mathf.Lerp(Roll, 0f, 1f - Mathf.Exp(-5f * dt));
        }

        /// <summary>look: what the joiner's own mouse did since the last update came.</summary>
        public void Farmer(TakenState s, TakenPose pose, float yaw, float pitch, float dt)
        {
            var me = s.Farmer;
            Settle(dt);
            Inside = true;
            float t = s.Time, amp = pose.Moving, beat = pose.Beat;
            lying = Go(lying, me.Held ? 1f : 0f, 4.5f, dt);
            float strafe = Vector2.Dot(me.Going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad)));
            tilt = Mathf.Lerp(tilt, -strafe * 0.35f, Quick(8f, dt));
            var at = V(me.At, me.Eye + amp * (me.Sprinting ? 0.045f : 0.028f) * Mathf.Cos(beat * 2f)) + Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (0.02f * amp * Mathf.Sin(beat));
            float roll = tilt + Roll + 0.5f * amp * Mathf.Sin(beat), fov = FarmerFov + (me.Sprinting ? 7f : 0f) + (me.Safe > 0.3f && me.Hidden < 0 ? 4f : 0f);
            if (me.Hidden >= 0)
            {
                // Out through a crack.
                var h = Farm.Hideouts[me.Hidden];
                var way = TakenSim.Heading(h.Turn);
                float deep = Mathf.Abs(way.x) > 0.5f ? h.Half.x : h.Half.y;
                at = Vector3.Lerp(at, V(h.At + way * (deep + 0.03f), Mathf.Clamp(h.High * 0.62f, 0.5f, 1.35f)), Mathf.SmoothStep(0f, 1f, me.In));
                fov = Mathf.Lerp(fov, 62f, me.In);
            }
            if (me.Stun > 0f) { roll += 5f * Mathf.Sin(t * 31f) * Mathf.Min(1f, me.Stun * 3f); pitch += 2.5f * Mathf.Sin(t * 37f) * Mathf.Min(1f, me.Stun * 3f); }
            if (lying > 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, lying);
                at = Vector3.Lerp(at, V(me.At - TakenSim.Heading(s.Alien.Yaw) * 0.72f, 0.46f + 0.02f * Mathf.Abs(Mathf.Sin(t * 5f))), k);
                roll += k * (7f * Mathf.Sin(t * 4.1f)); pitch += k * 2f * Mathf.Sin(t * 6.3f);
            }
            if (me.InBeam > 0f) { roll += 1.4f * Mathf.Sin(t * 19f); at += up * (0.03f * Mathf.Sin(t * 23f)); }
            At = at;
            Turn = Quaternion.Euler(-Mathf.Clamp(pitch + Kick, -85f, 85f), yaw, roll);
            Fov = Mathf.Lerp(Fov, fov, Quick(8f, dt));
            begun = true;
        }

        public void Alien(TakenState s, TakenPose pose, float yaw, float pitch, float bank, float dt)
        {
            Settle(dt);
            if (s.Ship.State != ShipPhase.Parked)
            {
                Pilot(s, yaw, pitch, dt);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 1f, s.Ship.Landed));
                if (k > 0f)
                {
                    // Down and out of the ship, into its own head.
                    At = Vector3.Lerp(At, V(s.Ship.At + TakenSim.Heading(s.Ship.View) * 0.4f, Rules.AlienEye), k);
                    Turn = Quaternion.Slerp(Turn, Quaternion.Euler(0f, s.Ship.View, 0f), k);
                    Fov = Mathf.Lerp(Fov, AlienFov, k);
                }
                Inside = false;
                return;
            }
            var it = s.Alien;
            Inside = true;
            float t = s.Time, amp = pose.Moving, beat = pose.Beat;
            down = Go(down, it.Down > 0.45f ? 1f : 0f, it.Down > 0.45f ? 4.5f : 2.4f, dt);
            leap = Mathf.Lerp(leap, it.Leaping > 0f ? 1f : 0f, Quick(it.Leaping > 0f ? 16f : 7f, dt));
            float strafe = Vector2.Dot(it.Going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad))), low = Mathf.SmoothStep(0f, 1f, down);
            tilt = Mathf.Lerp(tilt, -strafe * 0.5f, Quick(8f, dt));
            side = Mathf.Lerp(side, it.Searching >= 0 ? 1f : 0f, Quick(9f, dt));
            // It glides more than it walks, and sways.
            At = V(it.At, Mathf.Lerp(Rules.AlienEye - 0.32f * side - 0.10f * (it.Carrying ? 1f : 0f) + 0.24f * leap, 0.42f, low) + amp * 0.032f * Mathf.Cos(beat * 2f)) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.05f * amp * Mathf.Sin(beat) + 0.012f * Mathf.Sin(t * 0.8f), 0f, 0.22f * side);
            float roll = tilt + Roll + 0.9f * amp * Mathf.Sin(beat) + 34f * low, dazzled = Mathf.Clamp01(it.Dazzled * 3f);
            pitch += Kick + 30f * low - 7f * side;
            if (dazzled > 0f) { roll += 5f * dazzled * Mathf.Sin(t * 7f); yaw += 4f * dazzled * Mathf.Sin(t * 5.3f); }
            if (it.Stumbling > 0f) pitch -= 9f * Mathf.Clamp01(it.Stumbling * 2.5f);
            Turn = Quaternion.Euler(-Mathf.Clamp(pitch, -85f, 85f), yaw, roll);
            Fov = Mathf.Lerp(Fov, AlienFov + 14f * leap - (it.Searching >= 0 ? 8f : 0f), Quick(9f, dt));
            begun = true;
        }

        /// <summary>From above and behind, round the spot under the ship.</summary>
        void Pilot(TakenState s, float yaw, float steep, float dt)
        {
            var ship = s.Ship;
            ahead = Vector2.Lerp(ahead, ship.State == ShipPhase.Flying ? ship.Going * 0.16f : Vector2.zero, Quick(2.6f, dt));
            wide = Mathf.Lerp(wide, ship.Beam ? 0.86f : 1f, Quick(3f, dt));
            float landing = Mathf.SmoothStep(0f, 1f, ship.Landed * 1.6f);
            var look = Quaternion.Euler(Mathf.Lerp(steep, 26f, landing), yaw, 0f);
            float shake = ship.Beam ? 0.05f : 0f, t = s.Time;
            At = V(ship.At + ahead, 2f + 0.8f * landing) - look * Vector3.forward * Mathf.Lerp(PilotFar * wide, 12f, landing) + look * new Vector3(Mathf.Sin(t * 41f), Mathf.Cos(t * 37f), 0f) * shake;
            Turn = look * Quaternion.Euler(-Kick, 0f, Roll);
            Fov = Mathf.Lerp(Fov, PilotFov, Quick(5f, dt));
            begun = true;
        }

        // ---------------------------------------------------------------- how it ends

        float best, round;
        bool chosen;
        Vector2 focus;
        Vector3 from;
        Quaternion fromTurn;

        /// <summary>It's over: out of their head, and slowly round what there is to see. star: the middle of it; tall: how high it goes.</summary>
        public void Leave(TakenState s, Vector3 star, float over, float dt)
        {
            bool morning = s.Outcome == 3;
            float spin = morning ? 5f : 9f;
            if (!chosen)
            {
                chosen = true;
                from = At; fromTurn = Turn; focus = new Vector2(star.x, star.z);
                // From where there is the most room, for as long as it goes round; at dawn, towards the sun if possible.
                float most = -99f, want = morning ? 250f : TakenSim.Bearing(new Vector2(At.x, At.z) - focus);
                int house = Farm.HouseAt(focus);
                for (int i = 0; i < 48; i++)
                {
                    float way = i / 2 * 15f, hand = i % 2 == 0 ? 1f : -1f, room = 11f;
                    for (int j = 0; j < 7; j++)
                    {
                        var out_ = TakenSim.Heading(way + (j * 0.75f - 0.75f) * spin * hand);
                        float free = 0f;
                        while (free < room && Farm.Clear(focus, focus + out_ * (free + 0.5f), 0.9f, null) && (free < 2f || Farm.HouseAt(focus + out_ * (free + 0.5f)) == house)) free += 0.5f;
                        room = Mathf.Min(room, free);
                    }
                    float good = Mathf.Min(room, morning ? 4.5f : 10f) - Mathf.Abs(Mathf.DeltaAngle(way, want)) / (morning ? 40f : 60f);
                    if (good > most) { most = good; best = way; round = hand; side = Mathf.Min(room - 0.5f, morning ? 3.6f : 9.5f); }
                }
                side = Mathf.Max(side, 2.2f);
            }
            float k = Mathf.SmoothStep(0f, 1f, over / 0.55f), turn = best + round * spin * over;
            var spot = V(focus + TakenSim.Heading(turn) * side, morning ? 1.35f : 1.5f);
            var to = star - spot;
            At = Vector3.Lerp(from, spot, k);
            Turn = Quaternion.Slerp(fromTurn, TakenPose.Aim(to, up), k);
            Fov = Mathf.Lerp(Fov, morning ? 50f : 66f, Quick(4f, dt));
            Inside = false;
        }
    }
}
