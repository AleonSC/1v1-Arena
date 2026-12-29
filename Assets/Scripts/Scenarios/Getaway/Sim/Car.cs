using Foresight;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>
    /// A car on its tyres. Seen from above it is a box that slides: the tyres stop it sliding sideways as hard as they can, and
    /// turn it as hard as they can. Everything else, shoves, walls, oil, only ever changes how fast it goes and turns, and the
    /// tyres have to sort it out: that is where the wiggles, the slides and the spins come from. The same idea as the cars of
    /// Apex Rush, off the track and at the speed of a city.
    /// </summary>
    public sealed class Car
    {
        /// <summary>Half of a car, across and along.</summary>
        public const float Long = 2.2f, Broad = 0.96f;
        public Vector2 Size = new Vector2(Broad, Long);
        const float Inertia = 2.4f, MaxTurn = 7f;
        const float Pull = 15.5f, NitroPull = 25f, Brakes = 30f, Coast = 3.2f, Reverse = 13f;
        const float Grip = 27f, SlideGrip = 25f, GrassGrip = 0.72f, Tightest = 6.2f, Steady = 11f, Authority = 15f;
        const float DriftAngle = 0.72f, DriftSwing = 6.5f;
        public const float Gravity = 17f;

        // Where it is. Yaw in radians, 0 = north, more = to the right.
        public Vector2 At, Going;
        public float Yaw, Turning, High, Rising;
        public bool Flying;
        /// <summary>The front wheels, and how hard it pulls, for the picture and the sound.</summary>
        public float Wheel, Throttle;
        /// <summary>How far the tyres are past holding on: 0 not at all, 1 a passenger.</summary>
        public float Slide;
        public bool Boosting, Drifting;

        // What kind of car it is, and what's wrong with it.
        public float Top = 40f, NitroTop = 54f, Mass = 1f, Force = 1f;
        public float Nitro = 0.5f, Health = 100f;
        public float Flat, Slip, Upset, Dead, Wet;
        /// <summary>The latest dry place it stood on, to be put back at after a swim.</summary>
        public Vector2 Dry;
        public float DryYaw;
        /// <summary>This step it came down this hard, or 0.</summary>
        public float Landed;

        public static Vector2 Nose(float yaw) => new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
        public static Vector2 Right(float yaw) => new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
        public Vector2 Ahead => Nose(Yaw);
        public float Speed => Going.magnitude;
        /// <summary>Speed the way the nose points.</summary>
        public float Forward => Vector2.Dot(Going, Ahead);
        public bool Working => Dead <= 0f && Wet <= 0f;
        /// <summary>From where it's going to where it points, positive with the nose to the right.</summary>
        public float SlideAngle { get { float f = Forward, s = Vector2.Dot(Going, Right(Yaw)); return Speed < 2f ? 0f : Mathf.Atan2(-s, Mathf.Abs(f)); } }

        public void Put(Vector2 at, float yaw)
        {
            At = Dry = at; Yaw = DryYaw = yaw; Going = Vector2.zero;
            Turning = High = Rising = Wheel = Upset = 0f; Flying = false;
        }

        /// <param name="player">One of the two: nobody else is put back after a swim.</param>
        public void Sync(Tape t, bool player)
        {
            t.Do(ref At); t.Do(ref Going); t.Do(ref Yaw); t.Do(ref Turning); t.Do(ref Wheel); t.Do(ref Nitro); t.Do(ref Health);
            if (player) { t.Do(ref Dry); t.Do(ref DryYaw); }
            t.Open();
            t.Rare(ref Throttle); t.Rare(ref High); t.Rare(ref Rising); t.Rare(ref Slide); t.Rare(ref Flat); t.Rare(ref Slip); t.Rare(ref Upset); t.Rare(ref Dead); t.Rare(ref Wet);
            t.Rare(ref Flying); t.Rare(ref Boosting); t.Rare(ref Drifting);
            t.Close();
        }

        public void Step(Pedals p, float dt)
        {
            Landed = 0f;
            Upset = Mathf.Max(0f, Upset - dt * 1.7f);
            Flat = Mathf.Max(0f, Flat - dt); Slip = Mathf.Max(0f, Slip - dt); Dead = Mathf.Max(0f, Dead - dt);
            if (Dead > 0f) { p.Gas = 0f; p.Nitro = false; p.Brake = Mathf.Min(p.Brake, 0.3f); }
            float steer = Mathf.Clamp(p.Steer, -1f, 1f);
            Throttle = p.Gas;

            // Nitro.
            Boosting = p.Nitro && !Flying && Nitro > (Boosting ? 0f : 0.06f) && Dead <= 0f && Slip <= 0f;
            if (Boosting) { Nitro = Mathf.Max(0f, Nitro - Rules.NitroUse * dt); Throttle = 1f; }
            else Nitro = Mathf.Min(1f, Nitro + Rules.NitroRest * dt);

            Vector2 nose = Ahead, right = Right(Yaw);
            float forward = Vector2.Dot(Going, nose), slip = Vector2.Dot(Going, right), speed = Speed;
            if (!Flying) Drive(p, steer, nose, right, forward, slip, speed, dt);
            else { Turning *= 1f - 0.8f * dt; Slide = 0f; Drifting = false; }
            Wheel = Mathf.MoveTowards(Wheel, Mathf.Clamp(steer * Mathf.Lerp(0.6f, 0.22f, speed / 40f) - SlideAngle * 0.8f, -0.62f, 0.62f), 6f * dt);

            Turning = Mathf.Clamp(Turning, -MaxTurn, MaxTurn);
            Yaw = Wrap(Yaw + Turning * dt);
            Vector2 before = At;
            At += Going * dt;
            Climb(before, dt);
        }

        void Drive(Pedals p, float steer, Vector2 nose, Vector2 right, float forward, float slip, float speed, float dt)
        {
            float grip = Flat > 0f ? Rules.FlatGrip : 1f;
            if (City.OnGrass(At)) grip *= GrassGrip;
            if (Slip > 0f) grip *= 0.10f;
            float angle = SlideAngle;
            Drifting = p.Drift && forward > 7f && Slip <= 0f;

            // Along the nose.
            float top = (Boosting ? NitroTop : Top) * (Flat > 0f ? Rules.FlatSpeed : 1f), push = 0f;
            if (Boosting) push = NitroPull * Force * (1f - Mathf.Max(0f, forward) / (top * 1.04f));
            else if (forward > -1f) push = Pull * Force * p.Gas * (1f - Mathf.Pow(Mathf.Clamp01(forward / top), 2.2f));
            else push = Brakes * p.Gas;
            if (forward > top) push = Mathf.Min(push, (top - forward) * 1.4f);
            if (p.Gas < 0.05f && !Boosting) push -= Mathf.Clamp(forward, -1f, 1f) * Coast;
            if (forward > 0.8f) push -= Brakes * p.Brake * Mathf.Clamp01(grip * 1.3f);
            else push -= Reverse * p.Brake * Mathf.Clamp01(1f + forward / 13f);
            if (Slip > 0f) push *= 0.25f;
            if (Drifting) push *= 0.86f;
            Going += nose * (push * dt);

            // Sideways the tyres hold, up to a point.
            float hold = (Drifting || Mathf.Abs(angle) > 0.35f ? SlideGrip : Grip) * grip * (1f - 0.55f * Mathf.Min(1f, Upset));
            float want = -slip / dt, held = Mathf.Clamp(want, -hold, hold);
            Going += right * (held * dt);
            // A little of what a turn costs is given back, or corners would be all braking.
            if (speed > 6f && forward > 0f && !Drifting) Going += nose * (Mathf.Min(Mathf.Abs(held), Mathf.Abs(want)) * Mathf.Abs(Mathf.Sin(angle)) * 0.55f * dt);
            Slide = Mathf.MoveTowards(Slide, Mathf.Clamp01((Mathf.Abs(slip) - 1.5f) / 7f), 8f * dt);

            // Turning. As tight as the tyres allow; with the handbrake the tail comes round, to an angle and no further.
            float roll = Mathf.Abs(forward), way = forward < -0.5f ? -1f : 1f, bend = Mathf.Min(roll / Tightest, Grip * grip * 1.02f / Mathf.Max(roll, 4f));
            float turn = steer * bend * way;
            if (Drifting)
            {
                turn = steer * hold / Mathf.Max(speed, 6f) * 1.05f + (steer * DriftAngle - angle) * DriftSwing * Mathf.Abs(steer);
                Nitro = Mathf.Min(1f, Nitro + Rules.NitroDrift * Mathf.Clamp01(Mathf.Abs(angle) * 2.2f) * Mathf.Clamp01(speed / 20f) * dt);
            }
            float strong = Authority * (1f - 0.9f * Mathf.Min(1f, Upset)) * (Slip > 0f ? 0.05f : 1f) * Mathf.Clamp01(speed / 4f);
            Turning += Mathf.Clamp((turn - Turning) * Steady, -strong, strong) * dt;
            if (speed < 1.5f) Turning *= 1f - Mathf.Min(1f, 6f * dt);
            // Flat tyres pull one way and then the other.
            if (Flat > 0f) Turning += Mathf.Sin(Flat * 7f) * 1.5f * Mathf.Clamp01(speed / 20f) * dt;
        }

        /// <summary>Up slopes, off the end of them, and down again.</summary>
        void Climb(Vector2 before, float dt)
        {
            float ground = City.Ground(At), was = City.Ground(before);
            if (!Flying)
            {
                float step = ground - High, climb = (ground - was) / dt;
                if (step < -0.25f || Rising - climb > 2.5f && Rising > 1f) // the ground is gone
                {
                    Flying = true;
                    High += Rising * dt;
                }
                else if (step > 0.55f) { At = before; Going *= -0.25f; } // the back of a ramp
                else { High = ground; Rising = Mathf.Max(climb, 0f); }
            }
            else
            {
                Rising -= Gravity * dt;
                High += Rising * dt;
                if (High <= ground)
                {
                    if (ground - High > 0.55f && ground > 0.2f) { At = before; Going *= -0.15f; High = Mathf.Max(High, City.Deep); return; } // short: into the end of the bridge
                    Landed = -Rising;
                    High = ground; Rising = 0f; Flying = false;
                }
            }
            if (!Flying && ground == 0f && Wet <= 0f && Mathf.Abs(High) < 0.01f) { Dry = At; DryYaw = Yaw; }
        }

        public static float Wrap(float a) => a > Mathf.PI ? a - Mathf.PI * 2f : a < -Mathf.PI ? a + Mathf.PI * 2f : a;

        // ---------------------------------------------------------------- hitting things

        /// <summary>How deep a box that lies any way overlaps another, and which way is out for the first. False if they don't touch.</summary>
        public static bool Overlap(Vector2 a, float yawA, Vector2 halfA, Vector2 b, float yawB, Vector2 halfB, out Vector2 way, out float deep, out Vector2 touch)
        {
            way = Vector2.zero; deep = float.MaxValue; touch = a;
            Vector2 d = a - b;
            float reach = halfA.x + halfA.y + halfB.x + halfB.y;
            if (Mathf.Abs(d.x) > reach || Mathf.Abs(d.y) > reach) return false;
            Vector2 an = Nose(yawA), ar = Right(yawA), bn = Nose(yawB), br = Right(yawB);
            for (int i = 0; i < 4; i++)
            {
                Vector2 axis = i == 0 ? an : i == 1 ? ar : i == 2 ? bn : br;
                float ra = Mathf.Abs(Vector2.Dot(an, axis)) * halfA.y + Mathf.Abs(Vector2.Dot(ar, axis)) * halfA.x;
                float rb = Mathf.Abs(Vector2.Dot(bn, axis)) * halfB.y + Mathf.Abs(Vector2.Dot(br, axis)) * halfB.x;
                float apart = Vector2.Dot(d, axis), over = ra + rb - Mathf.Abs(apart);
                if (over <= 0f) return false;
                if (over < deep) { deep = over; way = apart < 0f ? -axis : axis; }
            }
            // Where they touch: the middle of the corners that are inside the other.
            Vector2 sum = Vector2.zero;
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                Vector2 c = a + ar * (halfA.x * sx) + an * (halfA.y * sy) - b;
                if (Mathf.Abs(Vector2.Dot(c, br)) <= halfB.x + 0.05f && Mathf.Abs(Vector2.Dot(c, bn)) <= halfB.y + 0.05f) { sum += c + b; n++; }
                c = b + br * (halfB.x * sx) + bn * (halfB.y * sy) - a;
                if (Mathf.Abs(Vector2.Dot(c, ar)) <= halfA.x + 0.05f && Mathf.Abs(Vector2.Dot(c, an)) <= halfA.y + 0.05f) { sum += c + a; n++; }
            }
            touch = n > 0 ? sum / n : (a + b) / 2f;
            return true;
        }

        Vector2 Moving(Vector2 point) { Vector2 r = point - At; return Going + new Vector2(r.y, -r.x) * Turning; }
        static float Across(Vector2 r, Vector2 j) => r.y * j.x - r.x * j.y; // turning is to the right

        void Shove(Vector2 point, Vector2 push, float twist)
        {
            Going += push / Mass;
            Turning += Across(point - At, push) / (Mass * Inertia) * twist;
        }

        /// <summary>Against something that doesn't give. Returns how hard.</summary>
        public float Hit(Vector2 way, float deep, Vector2 touch)
        {
            At += way * deep;
            Vector2 v = Moving(touch), r = touch - At;
            float into = -Vector2.Dot(v, way);
            if (into <= 0f) return 0f;
            float arm = Across(r, way), k = 1f / Mass + arm * arm / (Mass * Inertia), push = into * (into > 6f ? 1.28f : 1.02f) / k;
            Shove(touch, way * push, 0.55f);
            // It scrapes along rather than sticking.
            Vector2 along = new Vector2(way.y, -way.x);
            float rub = Mathf.Clamp(-Vector2.Dot(Going, along) * 0.5f, -into * 0.16f, into * 0.16f);
            Going += along * rub;
            // A nose that only just catches the wall is turned along it.
            float side = Vector2.Dot(Ahead, along), head = -Vector2.Dot(Ahead, way);
            if (head > 0f && head < 0.75f && Forward > 3f) Turning -= Mathf.Sign(side) * head * Mathf.Min(into, 12f) * 0.22f;
            if (into > 9f) Upset = Mathf.Max(Upset, Mathf.Min(0.7f, into * 0.02f));
            return into;
        }

        /// <summary>One car against another. Returns how fast they came together.</summary>
        public static float Hit(Car a, Car b, Vector2 way, float deep, Vector2 touch)
        {
            float all = a.Mass + b.Mass;
            a.At += way * (deep * b.Mass / all); b.At -= way * (deep * a.Mass / all);
            Vector2 v = a.Moving(touch) - b.Moving(touch);
            float into = -Vector2.Dot(v, way);
            if (into <= 0f) return 0f;
            Vector2 ra = touch - a.At, rb = touch - b.At;
            float armA = Across(ra, way), armB = Across(rb, way);
            float k = 1f / a.Mass + 1f / b.Mass + armA * armA / (a.Mass * Inertia) + armB * armB / (b.Mass * Inertia);
            Vector2 push = way * (into * 1.32f / k);
            // Whoever has their nose in it stays straighter than whoever is hit in the side or the tail.
            a.Shove(touch, push, a.NoseIn(touch) ? 0.45f : 1f);
            b.Shove(touch, -push, b.NoseIn(touch) ? 0.45f : 1f);
            Vector2 along = new Vector2(way.y, -way.x);
            float rub = Mathf.Clamp(Vector2.Dot(v, along) * 0.12f, -into * 0.2f, into * 0.2f);
            a.Going -= along * (rub * b.Mass / all); b.Going += along * (rub * a.Mass / all);
            float shaken = Mathf.Min(1.1f, into * 0.075f);
            a.Upset = Mathf.Max(a.Upset, shaken * (a.NoseIn(touch) ? 0.4f : 1f));
            b.Upset = Mathf.Max(b.Upset, shaken * (b.NoseIn(touch) ? 0.4f : 1f));
            return into;
        }

        bool NoseIn(Vector2 touch) => Vector2.Dot(touch - At, Ahead) > Size.y * 0.72f;
    }
}
