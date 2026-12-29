using Gap.Sim;
using UnityEngine;

namespace Gap
{
    public enum Bone { Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the three modelled hands to show.</summary>
    public enum Grasp { Open, Grip, Fist }

    /// <summary>
    /// How somebody in a hurry stands, hops, hauls, shoves, reels and falls into a canyon: where every part of the body goes. Also
    /// the arms that players see of themselves, and where their eyes are. Only sums, nothing from the scene. Parts are measured in
    /// Art/Stopgap/people.py.
    /// </summary>
    public sealed class GapPose
    {
        const float Upper = 0.28f, Fore = 0.26f, Leg = 0.42f, HipUp = 0.93f, Ankle = 0.10f;
        /// <summary>Metres to a step.</summary>
        public const float Step = 0.80f;

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];

        /// <summary>The other one has made it.</summary>
        public bool Lost;
        readonly Vector3[] hand = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), so that they never jump
        float lean, amp, stride, air, sad;
        bool begun;

        static readonly Vector3 up = Vector3.up;

        void Put(Bone b, Vector3 at, Quaternion turn) { At[(int)b] = at; Turn[(int)b] = turn; }

        /// <summary>Turned so that z goes along `ahead` and y as near to `top` as it can.</summary>
        public static Quaternion Aim(Vector3 ahead, Vector3 top)
        {
            var z = ahead.normalized;
            var x = Vector3.Cross(top, z);
            x = x.sqrMagnitude < 1e-6f ? Vector3.Cross(Mathf.Abs(z.y) < 0.9f ? up : Vector3.right, z).normalized : x.normalized;
            var y = Vector3.Cross(z, x);
            float t = x.x + y.y + z.z;
            Quaternion q;
            if (t > 0f) q = new Quaternion(y.z - z.y, z.x - x.z, x.y - y.x, t + 1f);
            else if (x.x > y.y && x.x > z.z) q = new Quaternion(1f + x.x - y.y - z.z, x.y + y.x, z.x + x.z, y.z - z.y);
            else if (y.y > z.z) q = new Quaternion(x.y + y.x, 1f - x.x + y.y - z.z, y.z + z.y, z.x - x.z);
            else q = new Quaternion(z.x + x.z, y.z + z.y, 1f - x.x - y.y + z.z, x.y - y.x);
            return Geo.Even(q);
        }

        /// <summary>Two bones from a towards b, bent to the side of `bend`. b comes back within reach.</summary>
        static Vector3 Bend(Vector3 a, ref Vector3 b, float first, float second, Vector3 bend, out Vector3 side)
        {
            var to = b - a;
            float far = Mathf.Clamp(to.magnitude, 0.12f, (first + second) * 0.995f);
            to = to.sqrMagnitude < 1e-6f ? Vector3.down : to.normalized;
            b = a + to * far;
            side = bend - to * Vector3.Dot(bend, to);
            side = side.sqrMagnitude < 1e-6f ? Vector3.Cross(to, Vector3.right).normalized : side.normalized;
            float along = (first * first - second * second + far * far) / (2f * far);
            return a + to * along + side * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        }

        static float Quick(float k, float dt) => dt <= 0f ? 1f : 1f - Mathf.Exp(-k * dt);

        /// <summary>Out in a moment, and back more slowly.</summary>
        static float Jab(float since) => since < 0.08f ? since / 0.08f : Mathf.Clamp01(1f - (since - 0.16f) / 0.28f);
        static float Swing(float since) => since < 0.09f ? since / 0.09f : Mathf.Clamp01(1f - (since - 0.14f) / 0.30f);

        void Common(GapState.Man m, float dt)
        {
            stride += m.Pace * dt;
            amp = Mathf.Lerp(amp, m.Grounded && m.Free ? Mathf.Clamp01(m.Pace / Rules.Walk) : 0f, Quick(10f, dt));
            air = Mathf.Lerp(air, m.Grounded ? 0f : 1f, Quick(12f, dt));
            sad = Mathf.MoveTowards(sad, Lost ? 1f : 0f, dt * 1.2f);
        }

        /// <summary>Where the two hands take hold of what is carried.</summary>
        static void Grips(GapState.Man m, Junk load, Vector3 at, Quaternion turn, Vector3 right, Vector3 ahead, Vector3[] into)
        {
            var mid = at + turn * Hauler.HandsOn(load, m.Hold, m.End);
            var side = turn * (m.Hold == Hold.Across ? Vector3.forward : Vector3.right);
            if (Vector3.Dot(side, right) < 0f) side = -side;
            float wide = Mathf.Min(m.Hold == Hold.Across ? load.Half.z * 0.8f : load.Half.x, 0.36f);
            // Not through the middle of a fridge, but on the near side of it.
            float thick = m.Hold == Hold.Ahead ? 0f : Mathf.Min(0.3f, Mathf.Max(0f, load.Half.y - 0.06f));
            for (int s = 0; s < 2; s++) into[s] = mid + side * (s == 0 ? -wide : wide) - ahead * thick;
        }
        readonly Vector3[] grips = new Vector3[2];

        // ---------------------------------------------------------------- from outside

        /// <summary>load: what they carry, or null, and where it is. haste: 0 to 1, how badly they have to go.</summary>
        public void Body(GapState.Man m, Junk load, Vector3 loadAt, Quaternion loadTurn, float haste, float time, float dt)
        {
            Common(m, dt);
            Vector3 f = Geo.Ahead(m.Yaw), r = Geo.Right(m.Yaw), look = m.Look;
            float beat = stride * Mathf.PI / Step, speed = Geo.Flat(m.Going).magnitude;
            var going = speed > 0.1f ? Geo.Flat(m.Going) / speed : f;
            float ahead = Vector3.Dot(going, f), reel = Mathf.Clamp01(m.Reel * 2.5f), swing = m.SinceThrow < 0.5f ? Swing(m.SinceThrow) : 0f, shove = m.SinceShove < 0.5f ? Jab(m.SinceShove) : 0f;
            bool carrying = load != null;
            // Nobody who has to go this badly can stand still.
            float jig = (1f - amp) * (1f - air) * (1f - sad) * (carrying ? 0.35f : 1f) * (0.35f + 0.65f * haste), hop = Mathf.Sin(time * (6f + 5f * haste));

            // Hips and back.
            float bow = 6f + 10f * amp * ahead + 20f * reel + 20f * swing - 14f * m.Wind + 16f * shove - (carrying ? 8f * Mathf.Clamp01(load.Mass / 40f) : 0f) + Mathf.Clamp(-m.Pitch, 0f, 60f) * 0.35f + 12f * jig;
            bow = Mathf.Lerp(bow, 38f, sad);
            lean = Mathf.Lerp(lean, Mathf.Clamp(bow, -20f, 50f), Quick(12f, dt));
            float twist = -24f * swing + 26f * m.Wind + 7f * amp * Mathf.Cos(beat) + 5f * jig * hop;
            float roll = Mathf.Sin(time * 11f) * 9f * reel;
            var hips = m.At + up * (HipUp - 0.04f - 0.04f * amp + 0.025f * amp * Mathf.Cos(beat * 2f) - 0.10f * reel - Mathf.Clamp(-m.Pitch - 25f, 0f, 60f) * 0.004f - 0.045f * jig + 0.02f * jig * Mathf.Abs(hop) - 0.42f * sad);
            var back = Geo.Facing(m.Yaw + twist, -lean) * Geo.Turn(Vector3.forward, roll);
            if (m.Fallen) back = Geo.Facing(m.Yaw, 25f * Mathf.Sin(time * 3.1f) - 25f) * Geo.Turn(Vector3.forward, 30f * Mathf.Sin(time * 2.3f));
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, 0.530f, 0.008f);
            float nod = m.Fallen ? 30f : Mathf.Lerp(Mathf.Clamp(m.Pitch, -55f, 55f) * 0.85f, -35f, sad);
            Put(Bone.Head, neck, Geo.Facing(m.Yaw + (sad > 0f ? 14f * sad * Mathf.Sin(time * 2.6f) : 0f), nod));

            // Legs.
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI);
                var hip = hips + r * (0.095f * side);
                var foot = m.At + r * (0.12f * side) + up * (Ankle + 0.20f * amp * Mathf.Max(0f, Mathf.Sin(phase))) - going * (0.33f * amp * Mathf.Cos(phase));
                float toe = -28f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.6f)) * ahead, inward = 0f;
                if (jig > 0.02f)
                {
                    // Knees together, one heel up and then the other.
                    foot = Vector3.Lerp(foot, m.At + r * (0.10f * side) + up * (Ankle + 0.07f * Mathf.Max(0f, hop * side)), jig);
                    toe -= 24f * jig * Mathf.Max(0f, hop * side);
                    inward = 0.9f * jig;
                }
                if (air > 0.02f && !m.Fallen) foot = Vector3.Lerp(foot, m.At + r * (0.13f * side) + up * (0.24f + 0.1f * s) + f * (0.14f * side), air);
                if (m.Fallen) foot = hips - up * (0.60f + 0.08f * Mathf.Sin(time * 8f + s * 2f)) + f * (0.40f * Mathf.Sin(time * 9f + s * 3f)) + r * (0.22f * side);
                if (sad > 0f) foot = Vector3.Lerp(foot, m.At - f * 0.34f + r * (0.14f * side) + up * 0.10f, sad);
                var knee = Bend(hip, ref foot, Leg, Leg, f + r * ((0.12f - inward) * side), out var front);
                Put(s == 0 ? Bone.ThighL : Bone.ThighR, hip, Aim(knee - hip, front));
                Put(s == 0 ? Bone.ShinL : Bone.ShinR, knee, Aim(foot - knee, front));
                Put(s == 0 ? Bone.FootL : Bone.FootR, foot, Geo.Facing(m.Yaw + (6f - 14f * inward) * side, toe - 65f * sad));
            }

            // Arms. First where each hand wants to be, seen from the hips.
            if (carrying) Grips(m, load, loadAt, loadTurn, r, f, grips);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                bool right = s == 1;
                var shoulder = hips + back * new Vector3(0.215f * side, 0.43f, 0f);
                var want = hips + r * (0.30f * side) + up * (0.04f + 0.10f * amp) + f * (0.10f + 0.26f * amp * Mathf.Cos(beat + (right ? 0f : Mathf.PI)));
                var bend = -f + r * (0.7f * side) - up * 0.4f;
                var palm = r * side;
                var grasp = amp > 0.4f ? Grasp.Fist : Grasp.Grip;
                float speedy = 14f;
                if (jig > 0.3f && !carrying) { want = Vector3.Lerp(want, hips + f * 0.22f + r * (0.07f * side) - up * (0.06f + 0.02f * hop), Mathf.Clamp01(jig * 1.2f)); grasp = Grasp.Fist; } // well, what would you do
                if (reel > 0.1f || air > 0.6f || m.Fallen)
                {
                    float wave = m.Fallen ? 16f : 10f;
                    want = shoulder + r * (0.40f * side) + up * (0.16f + 0.26f * Mathf.Sin(time * wave + s * 2.4f)) + f * (0.10f + 0.12f * Mathf.Cos(time * wave + s));
                    palm = up; grasp = Grasp.Open;
                }
                if (carrying) { want = grips[s]; palm = m.Hold == Hold.Ahead ? up * 0.7f + r * (0.7f * side) : r * side; bend = r * side - up * 0.8f; grasp = load.Half.y < 0.14f && m.Hold != Hold.Across ? Grasp.Grip : Grasp.Open; speedy = 30f; }
                else if (m.SinceGrab < 0.3f) { want = shoulder + look * 0.5f; palm = up; grasp = Grasp.Open; speedy = 22f; }
                if (m.SinceTape < 0.8f && !carrying) { float a = m.SinceTape * 16f + s * Mathf.PI; want = hips + f * 0.42f + up * (0.22f + 0.09f * Mathf.Sin(a)) + r * (0.12f * side + 0.05f * Mathf.Cos(a)); grasp = Grasp.Grip; speedy = 24f; }
                if (swing > 0f && !carrying) { want = Vector3.Lerp(want, shoulder + look * 0.55f + up * 0.06f - r * (0.08f * side), swing); palm = up; grasp = Grasp.Open; speedy = 40f; }
                if (shove > 0f && !carrying) { want = Vector3.Lerp(want, shoulder + f * 0.52f - r * (0.06f * side), shove); palm = f; grasp = Grasp.Open; speedy = 60f; }
                if (sad > 0f) { want = Vector3.Lerp(want, hips + f * (0.16f + 0.05f * s) + r * (0.05f * side) - up * 0.02f, sad); grasp = Grasp.Fist; }
                var from = want - hips;
                hand[s] = begun ? Vector3.Lerp(hand[s], from, Quick(speedy, dt)) : from;
                var wrist = hips + hand[s];
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, bend, out var outer);
                Put(right ? Bone.UpperArmR : Bone.UpperArmL, shoulder, Aim(elbow - shoulder, outer));
                Put(right ? Bone.ForearmR : Bone.ForearmL, elbow, Aim(wrist - elbow, outer));
                var fingers = (wrist - elbow).normalized + (carrying ? f * 0.8f : grasp == Grasp.Open ? look * 0.6f : Vector3.zero) + up * (shove * 1.2f);
                Put(right ? Bone.HandR : Bone.HandL, wrist, Aim(fingers, palm));
                Hands[s] = grasp;
            }
            begun = true;
        }

        // ---------------------------------------------------------------- from inside

        /// <summary>The arms as their owner sees them. eye, turn: the camera.</summary>
        public void Arms(GapState.Man m, Junk load, Vector3 loadAt, Quaternion loadTurn, Vector3 eye, Quaternion turn, float time, float dt)
        {
            Common(m, dt);
            float beat = stride * Mathf.PI / Step, swing = m.SinceThrow < 0.5f ? Swing(m.SinceThrow) : 0f, shove = m.SinceShove < 0.5f ? Jab(m.SinceShove) : 0f;
            bool carrying = load != null;
            var home = Geo.Back(turn);
            if (carrying) Grips(m, load, loadAt, loadTurn, turn * Vector3.right, Geo.Ahead(m.Yaw), grips);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI);
                var want = new Vector3(0.26f * side, -0.33f - 0.02f * (1f - amp), 0.44f) + new Vector3(0.02f * Mathf.Sin(phase), 0.035f * amp * Mathf.Sin(phase), 0.10f * amp * Mathf.Cos(phase));
                want.y += 0.004f * Mathf.Sin(time * 1.7f + s);
                var palm = new Vector3(0.9f * side, 0.6f, 0f);
                var grasp = amp > 0.4f ? Grasp.Fist : Grasp.Grip;
                float speedy = 13f, reach = 0.7f;
                if (m.Reel > 0f || air > 0.7f || m.Fallen) { want = new Vector3(0.36f * side, -0.14f + 0.12f * Mathf.Sin(time * 13f + s * 2.2f), 0.50f); palm = up; grasp = Grasp.Open; }
                if (carrying) { want = home * (grips[s] - eye); palm = new Vector3(side, 0.5f, 0f); grasp = load.Half.y < 0.14f && m.Hold != Hold.Across ? Grasp.Grip : Grasp.Open; speedy = 34f; reach = 1.1f; }
                else if (m.SinceGrab < 0.3f) { want = new Vector3(0.12f * side, -0.18f, 0.74f); palm = new Vector3(0.4f * side, 1f, 0f); grasp = Grasp.Open; speedy = 24f; }
                if (m.SinceTape < 0.8f && !carrying) { float a = m.SinceTape * 16f + s * Mathf.PI; want = new Vector3(0.13f * side + 0.06f * Mathf.Cos(a), -0.24f + 0.08f * Mathf.Sin(a), 0.62f); grasp = Grasp.Grip; speedy = 24f; }
                if (swing > 0f && !carrying) { want = Vector3.Lerp(want, new Vector3(0.09f * side, -0.08f, 0.78f), swing); palm = up; grasp = Grasp.Open; speedy = 45f; }
                if (shove > 0f && !carrying) { want = Vector3.Lerp(want, new Vector3(0.13f * side, -0.13f, 0.84f), shove); palm = Vector3.forward; grasp = Grasp.Open; speedy = 60f; }
                hand[s] = begun ? Vector3.Lerp(hand[s], want, Quick(speedy, dt)) : want;

                // The shoulder comes along if the hand goes farther than an arm is long: nobody sees it.
                Vector3 wrist = hand[s], shoulder = new Vector3(0.24f * side, -0.30f, -0.05f);
                var arm = wrist - shoulder;
                if (arm.magnitude > (Upper + Fore) * 0.96f) shoulder = wrist - arm.normalized * ((Upper + Fore) * 0.96f);
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, new Vector3(0.75f * side, -1f, -0.2f), out var outer);
                Put(s == 1 ? Bone.UpperArmR : Bone.UpperArmL, eye + turn * shoulder, turn * Aim(elbow - shoulder, outer));
                Put(s == 1 ? Bone.ForearmR : Bone.ForearmL, eye + turn * elbow, turn * Aim(wrist - elbow, outer));
                var fingers = (wrist - elbow).normalized + Vector3.forward * reach + up * (shove * 2.2f);
                Put(s == 1 ? Bone.HandR : Bone.HandL, eye + turn * wrist, turn * Aim(fingers, palm));
                Hands[s] = grasp;
            }
            begun = true;
        }
    }

    /// <summary>One player's eyes: where the camera is, with the bobbing, the shoves and the falling down.</summary>
    public sealed class GapEye
    {
        public const float Fov = 74f;
        public Vector3 At;
        public Quaternion Turn;
        public float Zoom = Fov;
        /// <summary>Degrees the view has been knocked by: up, and to the side. They wear off.</summary>
        public float Kick, Roll;
        float amp, load, wind, stride, fall, sway;

        public void Update(GapState s, int who, float dt)
        {
            var m = s.Men[who];
            float quick(float k) => dt <= 0f ? 1f : 1f - Mathf.Exp(-k * dt);
            var carried = s.Load(who);
            stride += m.Pace * dt;
            amp = Mathf.Lerp(amp, m.Grounded && m.Free ? Mathf.Clamp01(m.Pace / Rules.Walk) : 0f, quick(9f));
            load = Mathf.Lerp(load, carried == null ? 0f : Mathf.Clamp01(Mathf.Max(carried.Mass, m.Heft) / 60f), quick(6f));
            wind = Mathf.Lerp(wind, m.Wind, quick(14f));
            fall = Mathf.Lerp(fall, m.Fallen ? 1f : 0f, m.Fallen ? quick(2.5f) : 1f);
            // Over the canyon it's hard to look anywhere but down.
            sway = Mathf.Lerp(sway, m.Grounded && s.Going && m.At.z > 0.2f && m.Free ? 1f : 0f, quick(3f));
            Kick = Mathf.Lerp(Kick, 0f, dt <= 0f ? 0f : quick(7f));
            Roll = Mathf.Lerp(Roll, 0f, dt <= 0f ? 0f : quick(5.5f));

            float beat = stride * Mathf.PI / GapPose.Step, reel = Mathf.Clamp01(m.Reel * 2.5f);
            At = m.Eye + Vector3.up * (amp * (0.020f + 0.025f * load) * Mathf.Cos(beat * 2f) - 0.12f * reel) + Geo.Right(m.Yaw) * (amp * (0.014f + 0.03f * load) * Mathf.Sin(beat));
            float pitch = m.Pitch - Kick - 7f * reel - 40f * fall, roll = Roll + 1.6f * amp * load * Mathf.Sin(beat) + 6f * reel * Mathf.Sin(s.Time * 9f) + 0.7f * sway * Mathf.Sin(s.Time * 1.3f) + 22f * fall * Mathf.Sin(s.Time * 2.6f);
            Turn = Geo.Facing(m.Yaw, Mathf.Clamp(pitch, -88f, 88f)) * Geo.Turn(Vector3.forward, roll);
            Zoom = Mathf.Lerp(Zoom, Fov - 6f * wind + 12f * fall, quick(8f));
        }

        /// <summary>It's over: out of their head and round to the front of the outhouse, for `after` seconds.</summary>
        public void Leave(Canyon canyon, Vector3 star, bool inside, float after)
        {
            float k = Mathf.SmoothStep(0f, 1f, after / 1.1f);
            Vector3 mid, spot;
            if (inside)
            {
                mid = canyon.Door + new Vector3(0f, 1.25f, 0.7f);
                float a = Mathf.Sin(after * 0.4f) * 22f - 24f;
                spot = canyon.Door + Geo.Ahead(180f + a) * Mathf.Max(2.9f, 3.9f - 0.25f * after) + new Vector3(0f, 1.35f, 0.7f);
            }
            else
            {
                mid = star + Vector3.up * 1.1f;
                spot = star + Geo.Ahead(200f + after * 10f) * 3.6f + Vector3.up * 1.9f;
            }
            At = Vector3.Lerp(At, spot, k);
            Turn = Geo.Mix(Turn, GapPose.Aim(mid - At, Vector3.up), k);
            Zoom = Mathf.Lerp(Zoom, 60f, k);
        }
    }
}
