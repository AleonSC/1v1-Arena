using Dump.Sim;
using UnityEngine;

namespace Dump
{
    public enum Bone { Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the three modelled hands to show.</summary>
    public enum Grasp { Open, Grip, Fist }

    /// <summary>
    /// How a diver stands, wades, throws, punches, holds on and falls over: where every part of the body goes. Also the arms that
    /// players see of themselves, and where their eyes are. Only sums, nothing from the scene. Parts are measured in Art/DumpsterDive/diver.py.
    /// </summary>
    public sealed class DumpPose
    {
        const float Upper = 0.28f, Fore = 0.26f, Leg = 0.42f, HipUp = 0.93f, Ankle = 0.09f, Step = 0.80f;

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];

        /// <summary>It's over, and this one has won or lost.</summary>
        public bool Won, Lost;
        /// <summary>0 on their feet, 1 on the floor.</summary>
        public float Fallen { get; private set; }
        readonly Vector3[] hand = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), so that they never jump
        float lean, amp, held;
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

        /// <summary>A punch: out in a moment, back more slowly.</summary>
        static float Jab(float since) => since < 0.07f ? since / 0.07f : Mathf.Clamp01(1f - (since - 0.09f) / 0.22f);
        static float Swing(float since) => since < 0.09f ? since / 0.09f : Mathf.Clamp01(1f - (since - 0.14f) / 0.30f);

        void Common(Diver d, float dt)
        {
            float want = d.Down > 0.5f ? 1f : d.Down > 0f ? d.Down * 2f * 0.9f : 0f;
            Fallen = dt <= 0f && !begun ? want : Mathf.MoveTowards(Fallen, want, dt * (want > Fallen ? 5f : 3.2f));
            amp = Mathf.Lerp(amp, d.Grounded && d.Down <= 0f ? Mathf.Clamp01(Geo.Flat(d.Going).magnitude / 3.4f) : 0f, Quick(10f, dt));
        }

        // ---------------------------------------------------------------- from outside

        public void Body(Diver d, Diver foe, Kind item, float time, float dt)
        {
            Common(d, dt);
            Vector3 f = Geo.Ahead(d.Yaw), r = Geo.Right(d.Yaw), look = d.Look;
            float beat = d.Stride * Mathf.PI / Step, speed = Geo.Flat(d.Going).magnitude, down = Mathf.SmoothStep(0f, 1f, Fallen);
            var going = speed > 0.1f ? Geo.Flat(d.Going) / speed : f;
            float ahead = Vector3.Dot(going, f), stumble = Mathf.Clamp01(d.Stumble * 2.5f), swing = d.SinceThrow < 0.5f ? Swing(d.SinceThrow) : 0f, jab = d.SincePunch < 0.4f ? Jab(d.SincePunch) : 0f;
            bool carrying = d.Item >= 0;
            var junk = Junk.Of(item);
            bool both = carrying && junk.TwoHands;

            // Hips and back.
            float bow = 5f + 9f * amp * ahead + 24f * stumble + (d.Holding ? 12f : 0f) + (foe.Holding ? -8f : 0f) + 20f * swing - 14f * d.Wind + 8f * jab - (both ? 10f : 0f) + Mathf.Clamp(-d.Pitch, 0f, 60f) * 0.35f + d.Load * 0.6f;
            if (Won || Lost) bow = Won ? -6f : 34f;
            lean = Mathf.Lerp(lean, Mathf.Clamp(bow, -20f, 55f), Quick(12f, dt));
            float twist = (d.PunchLeft ? 26f : -26f) * jab - 24f * swing + 26f * d.Wind + 7f * amp * Mathf.Cos(beat);
            float roll = Mathf.Sin(time * 11f) * (9f * stumble + 5f * (1f - d.Balance)) + (foe.Holding ? Mathf.Sin(time * 14f) * 5f : 0f);
            var hips = d.At + up * (HipUp - 0.05f - 0.04f * amp + 0.025f * amp * Mathf.Cos(beat * 2f) - 0.10f * stumble - Mathf.Clamp(-d.Pitch - 25f, 0f, 60f) * 0.004f);
            if (Won) hips += up * (0.03f + 0.09f * Mathf.Abs(Mathf.Sin(time * 6.5f)));
            var back = Geo.Facing(d.Yaw + twist, -lean) * Geo.Spin(Vector3.forward, roll);
            if (d.Tossed) back = Geo.Facing(d.Yaw, 18f * Mathf.Sin(time * 5f)) * Geo.Spin(Vector3.forward, 22f * Mathf.Sin(time * 4f));
            if (down > 0f)
            {
                hips = Vector3.Lerp(hips, d.At + f * 0.15f + up * 0.24f, down);
                back = Geo.Mix(back, Aim(up - f * 0.25f, -f), down);
            }
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, 0.555f, 0f);
            Put(Bone.Head, neck, Geo.Mix(Geo.Facing(d.Yaw, Won ? 14f : Lost ? -48f : Mathf.Clamp(d.Pitch, -55f, 55f) * 0.85f), back, down));

            // Legs.
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI);
                var hip = hips + Vector3.Lerp(r * (0.095f * side), back * new Vector3(0.095f * side, 0f, 0f), down);
                var foot = d.At + r * (0.12f * side) + up * (Ankle + 0.20f * amp * Mathf.Max(0f, Mathf.Sin(phase))) - going * (0.33f * amp * Mathf.Cos(phase));
                float toe = -28f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.6f)) * ahead;
                if (!d.Grounded && !d.Tossed) foot = d.At + r * (0.13f * side) + up * (0.22f + 0.1f * s) + f * (0.12f * side);
                if (d.Tossed) foot = hips - up * (0.62f + 0.08f * Mathf.Sin(time * 8f + s * 2f)) + f * (0.36f * Mathf.Sin(time * 9f + s * 3f)) + r * (0.2f * side);
                foot = Vector3.Lerp(foot, d.At + f * (0.92f - 0.12f * s) + r * (0.17f * side) + up * (0.16f + 0.25f * s * Mathf.Sin(Mathf.PI * Mathf.Clamp01(Fallen))), down);
                var knee = Bend(hip, ref foot, Leg, Leg, Vector3.Lerp(f + r * (0.12f * side), up, down), out var front);
                Put(s == 0 ? Bone.ThighL : Bone.ThighR, hip, Aim(knee - hip, front));
                Put(s == 0 ? Bone.ShinL : Bone.ShinR, knee, Aim(foot - knee, front));
                Put(s == 0 ? Bone.FootL : Bone.FootR, foot, Geo.Mix(Geo.Facing(d.Yaw + 6f * side, toe), Aim(up - f * 0.2f, -f), down));
            }

            // Arms. First where each hand wants to be, seen from the hips.
            held = Mathf.Lerp(held, carrying ? 1f : 0f, Quick(14f, dt));
            var spot = d.HoldSpot(junk);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f;
                bool right = s == 1;
                var shoulder = hips + back * new Vector3(0.215f * side, 0.43f, 0f);
                // By the side, swinging; higher in deep rubbish.
                var want = hips + r * (0.31f * side) + up * (0.02f + Mathf.Clamp01(d.Load * 0.12f) * 0.16f) + f * (0.12f + 0.24f * amp * Mathf.Cos(beat + (right ? 0f : Mathf.PI)));
                var bend = -f + r * (0.7f * side) - up * 0.4f;
                var palm = r * side;
                Grasp grasp = amp > 0.75f ? Grasp.Fist : Grasp.Grip;
                float speedy = 14f;
                if (stumble > 0.1f || d.Balance < 0.45f || d.Tossed) { want = shoulder + r * (0.42f * side) + up * (0.12f + 0.22f * Mathf.Sin(time * 10f + s * 2.4f)) + f * 0.12f; palm = up; grasp = Grasp.Open; }
                if (both) { want = spot + r * (junk.Size * 0.82f * side) - up * 0.03f; palm = r * side; grasp = Grasp.Open; speedy = 26f; }
                else if (right && carrying) { want = spot - look * 0.10f; palm = r + up * 0.5f; grasp = Grasp.Grip; speedy = 26f; }
                else if (right && d.Holding) { want = foe.At + up * 1.25f - Geo.Flat(foe.At - d.At).normalized * 0.18f; palm = up; grasp = Grasp.Grip; speedy = 24f; }
                else if (right && d.SinceReach < 0.32f) { want = shoulder + look * 0.6f; palm = up; grasp = Grasp.Open; speedy = 22f; }
                if (right && swing > 0f && !carrying) { want = Vector3.Lerp(want, shoulder + look * 0.6f + up * 0.06f - r * 0.1f, swing); palm = up; grasp = Grasp.Open; speedy = 40f; }
                if (right != d.PunchLeft && jab > 0f) { want = Vector3.Lerp(want, shoulder + look * 0.64f - r * (0.12f * side), jab); palm = up; grasp = Grasp.Fist; speedy = 60f; }
                if (Won && !both) { want = shoulder + r * (0.22f * side) + up * (0.40f + 0.09f * Mathf.Sin(time * 13f + s * 1.3f)) + f * 0.06f; bend = r * side - f * 0.3f; palm = f; grasp = Grasp.Fist; speedy = 12f; }
                else if (Lost && !both) { want = hips + r * (0.20f * side) - up * 0.10f + f * 0.34f; grasp = Grasp.Open; speedy = 5f; }
                if (down > 0.3f) { want = Vector3.Lerp(want, shoulder + r * (0.36f * side) + up * (0.10f + 0.1f * Mathf.Sin(time * 5f + s)), down); palm = up; grasp = Grasp.Open; }
                var from = want - hips;
                hand[s] = begun ? Vector3.Lerp(hand[s], from, Quick(speedy, dt)) : from;
                var wrist = hips + hand[s];
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, bend, out var outer);
                Put(right ? Bone.UpperArmR : Bone.UpperArmL, shoulder, Aim(elbow - shoulder, outer));
                Put(right ? Bone.ForearmR : Bone.ForearmL, elbow, Aim(wrist - elbow, outer));
                var fingers = (wrist - elbow).normalized + (both ? f * 0.8f : grasp == Grasp.Open ? look * 0.6f : Vector3.zero);
                Put(right ? Bone.HandR : Bone.HandL, wrist, Aim(fingers, palm));
                Hands[s] = grasp;
            }
            begun = true;
        }

        // ---------------------------------------------------------------- from inside

        /// <summary>Whoever carries something big sees it lower than it really is, or there would be nothing else to see.</summary>
        public static Vector3 Lower(Junk j) => new Vector3(0f, -0.36f, 0.08f) * Mathf.Clamp01((j.Size - 0.12f) * 3.4f);

        /// <summary>The arms as their owner sees them. eye, turn: the camera.</summary>
        public void Arms(Diver d, Diver foe, Kind item, Vector3 eye, Quaternion turn, float time, float dt)
        {
            Common(d, dt);
            float beat = d.Stride * Mathf.PI / Step, swing = d.SinceThrow < 0.5f ? Swing(d.SinceThrow) : 0f, jab = d.SincePunch < 0.4f ? Jab(d.SincePunch) : 0f;
            bool carrying = d.Item >= 0;
            var junk = Junk.Of(item);
            bool both = carrying && junk.TwoHands;
            var home = Geo.Back(turn);
            var spot = home * (d.HoldSpot(junk) - d.Eye) + Lower(junk);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI);
                bool right = s == 1;
                var want = new Vector3(0.25f * side, -0.30f - 0.02f * (1f - amp), 0.44f) + new Vector3(0.02f * Mathf.Sin(phase), 0.035f * amp * Mathf.Sin(phase * 1f), 0.09f * amp * Mathf.Cos(phase));
                want.y += Mathf.Clamp01(d.Load * 0.1f) * 0.05f + 0.004f * Mathf.Sin(time * 1.7f + s);
                var palm = new Vector3(0.9f * side, 0.6f, 0f);
                var grasp = Grasp.Grip;
                float speedy = 13f;
                if (d.Tossed || d.Down > 0f || d.Stumble > 0.1f) { want = new Vector3(0.34f * side, -0.12f + 0.10f * Mathf.Sin(time * 11f + s * 2.2f), 0.50f); palm = up; grasp = Grasp.Open; }
                if (both) { want = spot + new Vector3(junk.Size * 0.84f * side, -0.02f, -0.10f); palm = new Vector3(side, 0.35f, 0f); grasp = Grasp.Open; speedy = 30f; }
                else if (right && carrying) { want = spot + new Vector3(0.02f, -0.035f, -0.12f); palm = new Vector3(0.8f, 0.7f, 0f); speedy = 30f; }
                else if (right && d.Holding)
                {
                    var to = home * (foe.At + up * 1.28f - eye);
                    want = Vector3.Lerp(new Vector3(0.16f, -0.16f, 0.6f), to.normalized * Mathf.Clamp(to.magnitude - 0.2f, 0.45f, 0.85f), 0.75f);
                    want += new Vector3(0.012f * Mathf.Sin(time * 31f), 0.012f * Mathf.Sin(time * 27f), 0f) * (1.3f - d.FoeGrip);
                    palm = new Vector3(0.3f, 1f, 0f); speedy = 24f;
                }
                else if (right && d.SinceReach < 0.32f) { want = new Vector3(0.10f, -0.13f, 0.78f); palm = new Vector3(0.2f, 1f, 0f); grasp = Grasp.Open; speedy = 24f; }
                if (right && swing > 0f && !carrying) { want = Vector3.Lerp(want, new Vector3(0.02f, -0.06f, 0.80f), swing); palm = up; grasp = Grasp.Open; speedy = 45f; }
                if (right != d.PunchLeft && jab > 0f) { want = Vector3.Lerp(want, new Vector3(0.05f * side, -0.07f, 0.86f), jab); palm = new Vector3(0.35f * side, 1f, 0f); grasp = Grasp.Fist; speedy = 70f; }
                hand[s] = begun ? Vector3.Lerp(hand[s], want, Quick(speedy, dt)) : want;

                // The shoulder comes along if the hand goes farther than an arm is long: nobody sees it.
                Vector3 wrist = hand[s], shoulder = new Vector3(0.24f * side, -0.30f, -0.05f);
                var arm = wrist - shoulder;
                if (arm.magnitude > (Upper + Fore) * 0.96f) shoulder = wrist - arm.normalized * ((Upper + Fore) * 0.96f);
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, new Vector3(0.75f * side, -1f, -0.2f), out var outer);
                Put(right ? Bone.UpperArmR : Bone.UpperArmL, eye + turn * shoulder, turn * Aim(elbow - shoulder, outer));
                Put(right ? Bone.ForearmR : Bone.ForearmL, eye + turn * elbow, turn * Aim(wrist - elbow, outer));
                var fingers = (wrist - elbow).normalized + Vector3.forward * (both ? 1.2f : 0.7f) + (both ? new Vector3(-0.25f * side, 0f, 0f) : Vector3.zero);
                Put(right ? Bone.HandR : Bone.HandL, eye + turn * wrist, turn * Aim(fingers, palm));
                Hands[s] = grasp;
            }
            begun = true;
        }
    }

    /// <summary>One player's eyes: where the camera is, with the bobbing, the knocks and the falling over.</summary>
    public sealed class DumpEye
    {
        public const float Fov = 72f;
        public Vector3 At;
        public Quaternion Turn;
        public float Zoom = Fov;
        /// <summary>Degrees the view has been knocked by: up, and to the side. They wear off.</summary>
        public float Kick, Roll;
        float fall, amp, load, wind;

        public void Update(DumpState s, int who, float dt)
        {
            var d = s.Divers[who];
            var foe = s.Divers[1 - who];
            float quick(float k) => dt <= 0f ? 1f : 1f - Mathf.Exp(-k * dt);
            float want = d.Down > 0.5f ? 1f : d.Down > 0f ? d.Down * 1.8f : 0f;
            fall = dt <= 0f ? want : Mathf.MoveTowards(fall, want, dt * (want > fall ? 5f : 3.2f));
            amp = Mathf.Lerp(amp, d.Grounded && d.Down <= 0f ? Mathf.Clamp01(Geo.Flat(d.Going).magnitude / Rules.Walk) : 0f, quick(9f));
            load = Mathf.Lerp(load, Mathf.Clamp01(d.Load * 0.08f), quick(6f));
            wind = Mathf.Lerp(wind, d.Wind, quick(14f));
            Kick = Mathf.Lerp(Kick, 0f, dt <= 0f ? 0f : quick(7f));
            Roll = Mathf.Lerp(Roll, 0f, dt <= 0f ? 0f : quick(5.5f));

            float beat = d.Stride * Mathf.PI / 0.80f, down = Mathf.SmoothStep(0f, 1f, fall), stumble = Mathf.Clamp01(d.Stumble * 2.5f);
            At = d.At + Vector3.up * Mathf.Lerp(Rules.Eye, 0.42f, down);
            At += Vector3.up * (amp * (0.022f + 0.03f * load) * Mathf.Cos(beat * 2f) - 0.12f * stumble) + Geo.Right(d.Yaw) * (amp * (0.014f + 0.03f * load) * Mathf.Sin(beat));
            float pitch = d.Pitch - Kick - 9f * stumble + 30f * down, roll = Roll + 24f * down + 1.6f * amp * load * Mathf.Sin(beat) + 5f * stumble * Mathf.Sin(s.Time * 9f);
            if (foe.Holding) { roll += 1.6f * Mathf.Sin(s.Time * 13f); pitch += Mathf.Sin(s.Time * 17f); }
            if (d.Tossed && d.Going != Vector3.zero) { roll += 9f * Mathf.Sin(s.Time * 4f); pitch += 5f * Mathf.Sin(s.Time * 3f); }
            Turn = Geo.Facing(d.Yaw, Mathf.Clamp(pitch, -88f, 88f)) * Geo.Spin(Vector3.forward, roll);
            Zoom = Mathf.Lerp(Zoom, Fov - 5f * wind + (d.Tossed && d.Going != Vector3.zero ? 9f : 0f), quick(8f));
        }

        /// <summary>It's over: out of their head and slowly round whoever won, for `after` seconds.</summary>
        public void Leave(Pit pit, Vector3 star, float after)
        {
            float k = Mathf.SmoothStep(0f, 1f, after / 1.4f), way = 200f + after * 9f;
            var mid = star + Vector3.up * 1.2f;
            var out_ = mid + Geo.Way(way, 0f) * 4.6f + Vector3.up * 1.7f;
            float inside = Pit.Inside(out_.x, out_.z, out var away);
            if (inside < 1f) out_ += away * (1f - inside);
            out_.z = Mathf.Min(out_.z, 12.8f);
            out_.y = Mathf.Max(out_.y, pit.Ground(out_) + 0.9f);
            At = Vector3.Lerp(At, out_, k);
            Turn = Geo.Mix(Turn, DumpPose.Aim(mid - At, Vector3.up), k);
            Zoom = Mathf.Lerp(Zoom, 58f, k);
        }
    }
}
