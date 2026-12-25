using Fall.Sim;
using UnityEngine;

namespace Fall
{
    public enum Bone { Torso, Head, UpperArmL, UpperArmR, ForearmL, ForearmR, HandL, HandR, ThighL, ThighR, ShinL, ShinR, FootL, FootR, Count }
    /// <summary>Which of the three modelled hands to show.</summary>
    public enum Grasp { Open, Grip, Fist }

    /// <summary>
    /// How a runner runs, jumps, climbs, shoves and ducks: where every part of the body goes. Also the arms that players see of
    /// themselves. Only sums, nothing from the scene. Parts are measured in Art/Blockfall/runner.py.
    /// </summary>
    public sealed class FallPose
    {
        const float Upper = 0.28f, Fore = 0.26f, Leg = 0.42f, HipUp = 0.93f, Ankle = 0.09f;
        /// <summary>How far one step goes at full speed.</summary>
        public const float Step = 1.5f;

        public readonly Vector3[] At = new Vector3[(int)Bone.Count];
        public readonly Quaternion[] Turn = new Quaternion[(int)Bone.Count];
        public readonly Grasp[] Hands = new Grasp[2];
        /// <summary>It's over, and this one is still standing.</summary>
        public bool Won;

        readonly Vector3[] hand = new Vector3[2]; // where the hands are, seen from the hips (or the eyes), so that they never jump
        float lean, tilt, amp, air, duck;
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
        /// <summary>A shove: out in a moment, held, and back more slowly.</summary>
        public static float Thrust(float since) => since < 0.07f ? since / 0.07f : Mathf.Clamp01(1f - (since - 0.17f) / 0.26f);
        public static Vector3 Off(int wall) => wall > 0 ? Runner.Ways[wall - 1] : Vector3.zero;

        void Common(Runner r, float dt)
        {
            amp = Mathf.Lerp(amp, r.Grounded ? Mathf.Clamp01(r.Speed / Rules.Run) : r.Wall > 0 ? 1f : 0f, Quick(12f, dt));
            air = Mathf.Lerp(air, r.Grounded || r.Wall > 0 || r.Climb > 0f ? 0f : 1f, Quick(14f, dt));
            duck = Mathf.Clamp01((Rules.Tall - r.Height) / (Rules.Tall - Rules.Low));
        }

        /// <summary>Runs on along a wall as well, where the rules don't count steps.</summary>
        static float Phase(Runner r, float time) => (r.Wall > 0 ? time * Rules.WallSpeed : r.Stride) * Mathf.PI / Step;

        // ---------------------------------------------------------------- from outside

        public void Body(Runner r, float time, float dt)
        {
            Common(r, dt);
            Vector3 f = Geo.Ahead(r.Yaw), right = Geo.Right(r.Yaw), look = r.Look, wall = Off(r.Wall);
            float beat = Phase(r, time), speed = r.Speed, thrust = Thrust(r.SinceShove), hurt = r.SinceShoved < 0.7f ? Mathf.Clamp01(1.4f - r.SinceShoved * 2f) : 0f;
            var going = speed > 0.3f ? Geo.Flat(r.Going) / speed : f;
            float ahead = Vector3.Dot(going, f), side = Vector3.Dot(going, right);
            bool climbing = r.Climb > 0f, dashing = r.DashLeft > 0f;

            // Hips and back.
            float bow = 4f + 15f * amp * ahead + (dashing ? 24f * ahead : 0f) + 16f * thrust - 34f * hurt + (climbing ? 10f : 0f) + 14f * air * Mathf.Clamp(-r.Going.y / 14f, -0.4f, 1f) + 22f * duck;
            if (Won) bow = -6f;
            lean = Mathf.Lerp(lean, Mathf.Clamp(bow, -40f, 60f), Quick(13f, dt));
            tilt = Mathf.Lerp(tilt, Vector3.Dot(wall, right) * -24f - side * 9f * amp, Quick(12f, dt));
            float twist = 8f * amp * Mathf.Cos(beat);
            var hips = r.At + up * (Mathf.Lerp(HipUp - 0.05f - 0.03f * amp + 0.035f * amp * Mathf.Cos(beat * 2f), 0.40f, duck) + 0.06f * air) - f * (0.16f * duck);
            if (r.Wall > 0) hips += wall * 0.20f;
            if (Won) hips += up * (0.03f + 0.12f * Mathf.Abs(Mathf.Sin(time * 6.5f)));
            var back = Geo.Facing(r.Yaw + twist, -lean) * Geo.Spin(Vector3.forward, tilt);
            Put(Bone.Torso, hips, back);
            var neck = hips + back * new Vector3(0f, 0.555f, 0f);
            Put(Bone.Head, neck, Geo.Facing(r.Yaw, Won ? 14f : Mathf.Clamp(r.Pitch, -55f, 60f) * 0.85f) * Geo.Spin(Vector3.forward, tilt * 0.4f));

            // Legs.
            for (int s = 0; s < 2; s++)
            {
                float way = s == 0 ? -1f : 1f, phase = beat + (s == 0 ? 0f : Mathf.PI), lift = Mathf.Max(0f, Mathf.Sin(phase));
                var hip = hips + back * new Vector3(0.095f * way, -0.02f, 0f);
                var foot = r.At + right * (0.10f * way) + up * (Ankle + 0.36f * amp * lift) - going * (0.46f * amp * Mathf.Cos(phase) + 0.10f * amp);
                float toe = -50f * amp * Mathf.Max(0f, Mathf.Sin(phase - 0.5f)) * Mathf.Max(0f, ahead);
                if (r.Wall > 0) { foot -= wall * 0.17f; foot += up * 0.12f; }
                if (air > 0.01f)
                {
                    // Going up, one knee leads; coming down, both feet look for the ground.
                    float rise = Mathf.Clamp(r.Going.y / 7f, -1f, 1f);
                    var hang = r.At + right * (0.12f * way) + up * (0.16f + 0.16f * Mathf.Max(0f, rise) + (s == 0 ? 0.20f : 0f) * (0.4f + 0.6f * Mathf.Max(0f, rise))) + going * ((s == 0 ? 0.26f : -0.30f) * (0.5f + 0.5f * Mathf.Clamp01(speed / 5f)));
                    foot = Vector3.Lerp(foot, hang, air); toe = Mathf.Lerp(toe, -24f, air);
                }
                if (climbing) { foot = hips - up * (0.52f - 0.26f * s) + f * (0.12f + 0.14f * s) + right * (0.12f * way); toe = -35f; }
                foot = Vector3.Lerp(foot, r.At + right * (0.17f * way) + up * Ankle + f * (0.10f - 0.24f * s), duck);
                var knee = Bend(hip, ref foot, Leg, Leg, f + right * ((0.10f + 0.5f * duck) * way), out var front);
                Put(s == 0 ? Bone.ThighL : Bone.ThighR, hip, Aim(knee - hip, front));
                Put(s == 0 ? Bone.ShinL : Bone.ShinR, knee, Aim(foot - knee, front));
                Put(s == 0 ? Bone.FootL : Bone.FootR, foot, Geo.Facing(r.Yaw + 6f * way, toe));
            }

            // Arms. First where each hand wants to be, seen from the hips.
            for (int s = 0; s < 2; s++)
            {
                float way = s == 0 ? -1f : 1f, pump = Mathf.Cos(beat + (s == 0 ? Mathf.PI : 0f));
                var shoulder = hips + back * new Vector3(0.215f * way, 0.43f, 0f);
                var want = hips + right * ((0.30f - 0.07f * amp) * way) + up * (0.06f + 0.20f * amp + 0.13f * amp * pump) + f * (0.10f + 0.27f * amp * pump);
                var bend = -f + right * (0.6f * way) - up * 0.5f;
                var top = right * way; // the back of the hand
                var fingers = Vector3.zero;
                var grasp = amp > 0.6f ? Grasp.Fist : Grasp.Grip;
                float speedy = 20f;
                if (air > 0.5f)
                {
                    want = shoulder + right * (0.36f * way) + up * (0.05f + 0.16f * Mathf.Clamp(-r.Going.y / 9f, -0.6f, 1f)) + f * (0.10f + (s == 0 ? 0.10f : 0f));
                    top = up; grasp = Grasp.Open; speedy = 12f;
                }
                if (r.Wall > 0 && Vector3.Dot(wall, right) * way < 0f) { want = shoulder - wall * 0.40f - up * 0.10f + f * 0.10f; top = wall; fingers = up; grasp = Grasp.Open; }
                if (dashing) { want = shoulder - going * 0.36f + right * (0.16f * way) - up * 0.16f; top = up; grasp = Grasp.Open; speedy = 30f; }
                if (hurt > 0f) { want = shoulder + right * (0.34f * way) + f * 0.34f + up * (0.10f + 0.08f * Mathf.Sin(time * 22f + s * 2f)); top = up; grasp = Grasp.Open; speedy = 30f; }
                if (climbing)
                {
                    want = r.At + up * ((r.Climb - 0.01f) * Rules.Reach + 0.03f) + Geo.Flat(r.Going).normalized * 0.36f + right * (0.20f * way);
                    bend = right * way - up; top = up; fingers = f; grasp = Grasp.Grip; speedy = 45f;
                }
                if (r.Aiming && s == 1) { want = shoulder + look * 0.52f + up * 0.02f; top = up; fingers = look; grasp = Grasp.Open; speedy = 18f; }
                if (thrust > 0f) { want = Vector3.Lerp(want, shoulder + Geo.Flat(look).normalized * 0.56f - right * (0.10f * way) - up * 0.04f, thrust); top = -f; fingers = up; grasp = Grasp.Open; speedy = 60f; }
                if (duck > 0.15f) { want = Vector3.Lerp(want, shoulder + right * (0.12f * way) + f * 0.16f + up * 0.20f, duck); top = up; fingers = f + up * 0.2f; grasp = Grasp.Open; }
                if (Won) { want = shoulder + right * (0.22f * way) + up * (0.40f + 0.09f * Mathf.Sin(time * 13f + s * 1.3f)) + f * 0.06f; bend = right * way - f * 0.3f; top = f; fingers = Vector3.zero; grasp = Grasp.Fist; speedy = 12f; }
                var from = want - hips;
                hand[s] = begun ? Vector3.Lerp(hand[s], from, Quick(speedy, dt)) : from;
                var wrist = hips + hand[s];
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, bend, out var outer);
                Put(s == 1 ? Bone.UpperArmR : Bone.UpperArmL, shoulder, Aim(elbow - shoulder, outer));
                Put(s == 1 ? Bone.ForearmR : Bone.ForearmL, elbow, Aim(wrist - elbow, outer));
                Put(s == 1 ? Bone.HandR : Bone.HandL, wrist, Aim((wrist - elbow).normalized * 0.6f + fingers, top));
                Hands[s] = grasp;
            }
            begun = true;
        }

        // ---------------------------------------------------------------- from inside

        /// <summary>The arms as their owner sees them. eye, turn: the camera.</summary>
        public void Arms(Runner r, Vector3 eye, Quaternion turn, float time, float dt)
        {
            Common(r, dt);
            float beat = Phase(r, time), thrust = Thrust(r.SinceShove), hurt = r.SinceShoved < 0.7f ? Mathf.Clamp01(1.4f - r.SinceShoved * 2f) : 0f;
            var home = Geo.Back(turn);
            var wall = home * Off(r.Wall);
            for (int s = 0; s < 2; s++)
            {
                float way = s == 0 ? -1f : 1f, pump = Mathf.Cos(beat + (s == 0 ? Mathf.PI : 0f));
                var want = new Vector3(0.27f * way, -0.36f + 0.05f * amp, 0.40f) + new Vector3(-0.05f * amp * Mathf.Max(0f, pump) * way, 0.085f * amp * pump, 0.13f * amp * pump);
                want.y += 0.004f * Mathf.Sin(time * 1.7f + s);
                var top = new Vector3(0.9f * way, 0.6f, 0f);
                var fingers = Vector3.forward * 0.7f + up * 0.35f * amp;
                var grasp = amp > 0.6f ? Grasp.Fist : Grasp.Grip;
                float speedy = 20f;
                if (air > 0.5f) { want = new Vector3(0.36f * way, -0.27f + 0.012f * Mathf.Clamp(-r.Going.y, -4f, 12f), 0.46f); top = up; grasp = Grasp.Open; speedy = 10f; }
                if (r.Wall > 0 && wall.x * way < 0f) { want = new Vector3(0.40f * way, -0.10f, 0.52f); top = wall; fingers = up + Vector3.forward * 0.6f; grasp = Grasp.Open; speedy = 18f; }
                if (r.DashLeft > 0f) { want = new Vector3(0.44f * way, -0.32f, 0.26f); top = up; grasp = Grasp.Open; speedy = 30f; }
                if (hurt > 0f) { want = new Vector3(0.30f * way, -0.10f + 0.07f * Mathf.Sin(time * 22f + s * 2f), 0.52f); top = up; grasp = Grasp.Open; speedy = 26f; }
                if (r.Climb > 0f)
                {
                    // Hands on the edge, wherever that is in view.
                    var edge = r.At + up * ((r.Climb - 0.01f) * Rules.Reach + 0.04f) + Geo.Flat(r.Going).normalized * 0.42f;
                    want = home * (edge - eye) + new Vector3(0.21f * way, 0f, 0f);
                    want.z = Mathf.Max(want.z, 0.30f); want.y = Mathf.Max(want.y, -0.52f);
                    top = home * up; fingers = home * Geo.Ahead(r.Yaw) * 1.5f; grasp = Grasp.Grip; speedy = 45f;
                }
                if (r.Aiming && s == 1) { want = new Vector3(0.17f, -0.17f, 0.62f); top = up; fingers = Vector3.forward * 1.4f + up * 0.3f; grasp = Grasp.Open; speedy = 16f; }
                if (duck > 0.15f) { want = Vector3.Lerp(want, new Vector3(0.24f * way, 0.13f, 0.38f), Mathf.Clamp01(duck * 1.6f)); top = up; fingers = Vector3.forward * 1.4f + up * 0.4f; grasp = Grasp.Open; }
                if (thrust > 0f) { want = Vector3.Lerp(want, new Vector3(0.13f * way, -0.10f, 0.66f), thrust); top = new Vector3(0f, 0.25f, -1f); fingers = up * 1.8f + new Vector3(-0.2f * way, 0f, 0f); grasp = Grasp.Open; speedy = 60f; }
                hand[s] = begun ? Vector3.Lerp(hand[s], want, Quick(speedy, dt)) : want;

                // The shoulder comes along if the hand goes farther than an arm is long: nobody sees it.
                Vector3 wrist = hand[s], shoulder = new Vector3(0.25f * way, -0.34f, -0.08f);
                var arm = wrist - shoulder;
                if (arm.magnitude > (Upper + Fore) * 0.96f) shoulder = wrist - arm.normalized * ((Upper + Fore) * 0.96f);
                var elbow = Bend(shoulder, ref wrist, Upper, Fore, new Vector3(0.75f * way, -1f, -0.2f), out var outer);
                Put(s == 1 ? Bone.UpperArmR : Bone.UpperArmL, eye + turn * shoulder, turn * Aim(elbow - shoulder, outer));
                Put(s == 1 ? Bone.ForearmR : Bone.ForearmL, eye + turn * elbow, turn * Aim(wrist - elbow, outer));
                Put(s == 1 ? Bone.HandR : Bone.HandL, eye + turn * wrist, turn * Aim((wrist - elbow).normalized * 0.6f + fingers, top));
                Hands[s] = grasp;
            }
            begun = true;
        }
    }

    /// <summary>One player's eyes: where the camera is, with the bobbing, the knocks and the leaning.</summary>
    public sealed class FallEye
    {
        public const float Fov = 78f;
        public Vector3 At;
        public Quaternion Turn;
        public float Zoom = Fov;
        /// <summary>Degrees the view has been knocked by: up, and to the side. They wear off.</summary>
        public float Kick, Roll;
        float amp, tilt, dip, sink, lag;
        Vector3 was;
        bool begun;

        /// <summary>Coming down hard: the knees give.</summary>
        public void Land(float speed) => sink -= Mathf.Min(speed, 24f) * 0.11f;

        public void Update(FallState s, int who, float dt)
        {
            var r = s.Runners[who];
            float quick(float k) => dt <= 0f ? 1f : 1f - Mathf.Exp(-k * dt);
            amp = Mathf.Lerp(amp, r.Grounded ? Mathf.Clamp01(r.Speed / Rules.Run) : 0f, quick(9f));
            Kick = Mathf.Lerp(Kick, 0f, dt <= 0f ? 0f : quick(7f));
            Roll = Mathf.Lerp(Roll, 0f, dt <= 0f ? 0f : quick(5.5f));
            var right = Geo.Right(r.Yaw);
            float side = Vector3.Dot(Geo.Flat(r.Going), right) / Rules.Run;
            tilt = Mathf.Lerp(tilt, r.Wall > 0 ? Vector3.Dot(FallPose.Off(r.Wall), right) * -11f : -1.6f * Mathf.Clamp(side, -1f, 1f), quick(9f));
            // A spring, for landings.
            if (dt > 0f) for (int i = 0; i < 4; i++) { sink += (-dip * 190f - sink * 19f) * dt / 4f; dip += sink * dt / 4f; }

            // Whatever moves somebody faster than they were going (a block that settles, an edge) shows a little later.
            var eye = r.Eye;
            if (begun && dt > 0f)
            {
                float jump = eye.y - was.y - r.Going.y * dt;
                if (Mathf.Abs(jump) > 0.012f && Mathf.Abs(jump) < 1.4f) lag = Mathf.Clamp(lag - jump, -0.5f, 0.5f);
            }
            lag = Mathf.Lerp(lag, 0f, quick(13f));
            was = eye; begun = true;

            float beat = r.Stride * Mathf.PI / FallPose.Step, climb = r.Climb > 0f ? 1f : 0f;
            At = eye + Vector3.up * (lag + Mathf.Clamp(dip, -0.4f, 0.12f) + amp * 0.045f * Mathf.Cos(beat * 2f)) + right * (amp * 0.028f * Mathf.Sin(beat));
            float shake = Mathf.Clamp01((r.Roof - (Rules.Hide - Rules.Warn)) / Rules.Warn);
            float pitch = r.Pitch - Kick - 5f * climb + shake * 0.5f * Mathf.Sin(s.Time * 47f), roll = Roll + tilt + 0.5f * amp * Mathf.Sin(beat) + shake * 0.6f * Mathf.Sin(s.Time * 39f);
            Turn = Geo.Facing(r.Yaw, Mathf.Clamp(pitch, -88f, 88f)) * Geo.Spin(Vector3.forward, roll);
            Zoom = Mathf.Lerp(Zoom, Fov + (r.DashLeft > 0f ? 11f : 0f) + 5f * Mathf.Clamp01((r.Speed - Rules.Run) / 6f) + 7f * Mathf.Clamp01((-r.Going.y - 10f) / 14f) - (r.Aiming ? 5f : 0f), quick(9f));
        }

        float side; // where the last view is from, in degrees
        bool chosen;

        /// <summary>It's over: out of their head and slowly round whoever is left, for `after` seconds, from where there is room.</summary>
        public void Leave(Pit pit, Vector3 star, float after)
        {
            var mid = star + Vector3.up * 1.15f;
            if (!chosen)
            {
                float best = -1f;
                for (int i = 0; i < 24; i++)
                {
                    // The least room anywhere along the way round.
                    float room = 9f;
                    for (int k = 0; k < 4; k++) room = Mathf.Min(room, Room(pit, mid, i * 15f + k * 12f));
                    if (room > best) { best = room; side = i * 15f; }
                }
                chosen = true;
            }
            float way = side + Mathf.Min(after * 9f, 36f), far = Mathf.Min(4.6f, Room(pit, mid, way) - 0.35f), k2 = Mathf.SmoothStep(0f, 1f, after / 1.3f);
            At = Vector3.Lerp(At, mid + Geo.Way(way, High) * Mathf.Max(far, 0.6f), k2);
            Turn = Geo.Mix(Turn, FallPose.Aim(mid - At, Vector3.up), k2);
            Zoom = Mathf.Lerp(Zoom, 62f, k2);
        }

        const float High = 20f;
        static float Room(Pit pit, Vector3 mid, float way) => Mathf.Min((Seen(pit, mid, Geo.Way(way, High)) - mid).magnitude, 6f);
        static Vector3 Seen(Pit pit, Vector3 mid, Vector3 way) { pit.Look(mid, way, 6f, out _, out var end); return end; }
    }
}
