using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    public struct CarInput
    {
        public float steer, throttle, brake;
        public bool drift, boost;
        /// <summary>Held to use the item, or to phase out. Only the press counts.</summary>
        public bool use, phase;
        /// <summary>Held to get to the next item slot (1) or the one before (-1). Only the press counts.</summary>
        public int scroll;

        public void Sync(Tape t)
        {
            t.Do(ref steer); t.Do(ref throttle); t.Do(ref brake);
            t.Do(ref drift); t.Do(ref boost); t.Do(ref use); t.Do(ref phase); t.Do(ref scroll);
        }
    }

    /// <summary>
    /// Running counts of what has happened to a player, for the effects. Counts survive a missed update, where a flag that was
    /// only up for a moment would be lost.
    /// </summary>
    public struct Tally
    {
        /// <summary>Number of wall hits, bumps and heavy landings so far, and how hard the latest was.</summary>
        public int walls, bumps, landings;
        public float wall, bump, landing;
        /// <summary>Boosts and slingshots so far, and the size of the latest slingshot.</summary>
        public int boosts, slings, sling;
        // The time since each kind of knock, and whether they were boosting.
        float sinceWall, sinceBump, sinceLanding;
        bool boosting;

        /// <summary>Counts what the latest step did.</summary>
        public void Count(Car car, float dt)
        {
            Count(car.wallHit, 5f, dt, ref walls, ref wall, ref sinceWall);
            Count(car.bump, 1.5f, dt, ref bumps, ref bump, ref sinceBump);
            Count(car.landing, 4f, dt, ref landings, ref landing, ref sinceLanding);
            if (car.slingshot > 0)
            {
                slings++;
                sling = car.slingshot;
            }
            if (car.IsBoosting && !boosting || car.padHit) boosts++;
            boosting = car.IsBoosting;
        }

        static void Count(float hit, float least, float dt, ref int count, ref float size, ref float since)
        {
            since += dt;
            if (hit < least || since < 0.12f && hit < size * 1.5f) return; // one knock can touch for several steps
            since = 0;
            count++;
            size = hit;
        }

        public void Sync(Tape t)
        {
            t.Do(ref walls); t.Do(ref bumps); t.Do(ref landings); t.Do(ref wall); t.Do(ref bump); t.Do(ref landing);
            t.Do(ref boosts); t.Do(ref slings); t.Do(ref sling);
            t.Do(ref sinceWall); t.Do(ref sinceBump); t.Do(ref sinceLanding); t.Do(ref boosting);
        }
    }

    /// <summary>The part of a car that is interpolated between simulation steps for drawing.</summary>
    public struct CarPose
    {
        /// <summary>Total distance driven from the start line. Negative on the grid.</summary>
        public float progress;
        /// <summary>The road it is on: 0 for the main one, otherwise a side lane. x and yaw are measured from that road.</summary>
        public int lane;
        public float x, y, yaw;
        /// <summary>Angle of the front wheels, in radians.</summary>
        public float wheel;
        /// <summary>Body movement on the suspension, in radians.</summary>
        public float roll, pitch;

        public static CarPose Lerp(in CarPose a, in CarPose b, float t) => new CarPose
        {
            lane = b.lane,
            progress = Mathf.LerpUnclamped(a.progress, b.progress, t),
            x = Mathf.LerpUnclamped(a.x, b.x, t),
            y = Mathf.LerpUnclamped(a.y, b.y, t),
            yaw = a.yaw + Mathf.Repeat(b.yaw - a.yaw + Mathf.PI, Mathf.PI * 2) * t - Mathf.PI * t, // the short way round
            wheel = Mathf.LerpUnclamped(a.wheel, b.wheel, t),
            roll = Mathf.LerpUnclamped(a.roll, b.roll, t),
            pitch = Mathf.LerpUnclamped(a.pitch, b.pitch, t),
        };

        public void Sync(Tape t)
        {
            t.Do(ref progress); t.Do(ref lane); t.Do(ref x); t.Do(ref y); t.Do(ref yaw); t.Do(ref wheel); t.Do(ref roll); t.Do(ref pitch);
        }
    }

    /// <summary>
    /// Arcade speeds, real tyres. Velocity is stored relative to the track direction (along, side);
    /// yaw is the angle between the car's nose and the track.
    ///
    /// Nothing here decides that a car "spins out". Each axle pushes back against being dragged sideways, up
    /// to a limit; past that limit it slides and pushes back far less. Every shove, wall scrape, landing and
    /// steering input just changes the car's velocity and rotation, and the tyres sort out what happens next:
    /// a wiggle, a long slide you can catch with opposite lock, or a full spin.
    /// </summary>
    public sealed partial class Car
    {
        // Tuning. Speeds are metres per second (x3.6 for km/h), forces are per unit of mass (m/s²).
        public const float TopSpeed = 97f;
        public const float BoostSpeed = 130f;
        const float Accel = 36f, BoostAccel = 62f, BrakeDecel = 58f, CoastDecel = 7f;
        const float ReverseSpeed = 14f, ReverseAccel = 20f;
        const float SteerAttack = 6.5f, SteerRelease = 10f;
        const float CurveAssist = 0.45f, SelfAlign = 1.6f;
        const float Gravity = 27f, AirDrift = 0.25f, AirDamping = 3f;
        const float BoostDrain = 0.30f, DriftCharge = 0.16f, DraftCharge = 0.14f, IdleCharge = 0.015f;

        // Tyres. Grip is the most sideways force both axles can make together.
        const float TyreGrip = 34f;
        /// <summary>Extra grip per m/s from downforce. It needs clean air over the nose, so it fades as the car turns side-on.</summary>
        const float Downforce = 0.7f, DownforceAngle = 0.6f;
        /// <summary>Slip angle (radians) where a tyre grips hardest. Beyond it the tyre lets go, down to SlideGrip of its best.</summary>
        const float PeakSlip = 0.1f, SlideGrip = 0.68f, LetGo = 0.5f;
        /// <summary>The rear holds a little better than the front, which keeps an undisturbed car stable.</summary>
        const float RearGrip = 1.18f;
        const float FrontAxle = 1.38f, RearAxle = 1.38f;
        const float WheelLock = 0.61f, WheelRate = 7f;
        /// <summary>How far the front wheels swing by themselves to follow a slide. The rest is up to the driver.</summary>
        const float Caster = 0.94f;
        /// <summary>How much the wheels steer against a car swinging back out of a slide, so catching one doesn't start the next.</summary>
        const float SwingAssist = 0.35f, SteadyAssist = 0.25f;
        /// <summary>Share of the speed lost to cornering that is given back while the tyres hold.</summary>
        const float Carry = 0.8f;

        // Contact. Inertia is per unit of mass; bigger makes cars harder to knock round.
        const float Inertia = 2.6f, MaxYawRate = 9f;
        /// <summary>A shove unsettles the axle it lands on: grip lost per m/s of shove, and how fast it comes back.</summary>
        const float Unsettle = 0.15f, MostUnsettled = 0.75f, Settle = 3f;
        /// <summary>The nose shrugs shoves off better than the tail, so whoever has their nose on a rival's tail has the upper hand.</summary>
        const float FrontPlanted = 0.15f;
        /// <summary>Share of the twist a car takes from running its nose into the back of another, so the one hit goes round, not the one hitting.</summary>
        const float RamTwist = 0.12f;
        const float WallBounce = 0.3f, WallTwist = 0.45f;

        const float SpringStiffness = 130f, SpringDamping = 11f;
        const float TurboSpeed = 1.07f, StallPower = 0.12f, StallDrag = 24f;
        const float PadTime = 1.1f;
        public const float HalfLength = 2.3f, HalfWidth = 1.05f;

        public CarPose pose, previous;
        public float along, side, verticalSpeed;
        /// <summary>Boost meter, 0 to 1.</summary>
        public float meter = 0.35f;
        public float padTimer, draft;
        public bool boosting, airborne;
        public float finishTime = -1;
        public float lapStart, lastLap, bestLap;
        public int lapsDone, place;
        // Power-ups (see Items).
        public readonly Slot[] slots = new Slot[Items.Slots];
        /// <summary>The slot that is used next.</summary>
        public int chosen;
        public Item lastUsed;
        /// <summary>What is in the chosen slot.</summary>
        public Item Held
        {
            get => slots[chosen].item;
            set => slots[chosen] = new Slot { item = value };
        }
        /// <summary>Where the next item goes: the first empty slot from the chosen one on, or -1 when they are all full.</summary>
        public int FreeSlot
        {
            get
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    int slot = (chosen + i) % slots.Length;
                    if (slots[slot].item == Item.None) return slot;
                }
                return -1;
            }
        }
        /// <summary>Seconds left of each: item boost, shield, dead engine, being blown head over heels.</summary>
        public float turbo, shield, stall, tumble;
        /// <summary>How close a rocket is to hitting it: 0 when there is none, 1 when it is about to.</summary>
        public float threat;
        /// <summary>Seconds left of being phased out, and until it can be done again.</summary>
        public float phase, recharge;
        /// <summary>Glitched out of existence: it still drives, but touches nothing on the road and nothing touches it.</summary>
        public bool Phased => phase > 0;
        public int boxes, uses, hits;
        /// <summary>Only kept for the players.</summary>
        public Tally tally;

        /// <summary>Rate of rotation in radians per second, positive to the right.</summary>
        public float yawRate;
        /// <summary>How far each axle is past its limit: 0 while the tyres hold, 1 when they are fully sliding.</summary>
        public float frontSlide, rearSlide;
        /// <summary>Accelerator, 0 to 1. Only the sound uses it from here.</summary>
        public float throttle;
        float steer, frontUpset, rearUpset, rollRate, pitchRate;
        bool padArmed = true;

        // Events from the latest step, read by effects and audio.
        public float wallHit, landing, bump;
        public bool padHit, scraping;

        public float Speed => Mathf.Sqrt(along * along + side * side);
        public bool IsBoosting => boosting || padTimer > 0 || turbo > 0;
        /// <summary>Speed the way the nose points. Negative when rolling backwards.</summary>
        public float Forward => along * Mathf.Cos(pose.yaw) + side * Mathf.Sin(pose.yaw);
        /// <summary>Angle from where the car is going to where it points, positive with the nose to the right.</summary>
        public float SlideAngle => Mathf.Atan2(along * Mathf.Sin(pose.yaw) - side * Mathf.Cos(pose.yaw), Forward);
        /// <summary>0 = the tyres have the car, 1 = it is a passenger.</summary>
        public float Slide => airborne ? 0 : Mathf.Max(frontSlide, rearSlide) * Mathf.Clamp01(Speed / 12f);

        /// <summary>Most sideways force a car pointing where it is going can make.</summary>
        public static float Grip(float speed) => TyreGrip + Downforce * speed;

        public void Step(Track track, CarInput input, float dt, float power = 1f)
        {
            previous = pose;
            wallHit = landing = 0;
            slingshot = 0;
            padHit = scraping = false;
            throttle = input.throttle;
            if (Inside) { Fly(input, dt); return; }

            // Eased steering: quick to respond, quicker to straighten, never a hard snap.
            float target = Mathf.Clamp(input.steer, -1, 1);
            bool releasing = Mathf.Abs(target) < Mathf.Abs(steer) || target * steer < 0;
            steer = Mathf.MoveTowards(steer, target, (releasing ? SteerRelease : SteerAttack) * dt);

            Frame road = track.At(pose.lane, pose.progress);
            float leads = track.Leads(pose.lane, pose.progress, pose.x);
            Drift(input, road.curve, dt);
            float sin = Mathf.Sin(pose.yaw), cos = Mathf.Cos(pose.yaw);
            float forward = along * cos + side * sin;
            float slip = side * cos - along * sin;
            float speed = Speed, startForward = forward;

            Boosts(input, dt);
            float engine = airborne ? 0 : Engine(input, forward, power), cornering = 0;
            if (Balanced) cornering = Balance(track, road.curve, engine, ref forward, ref slip, speed, dt);
            else
            {
                if (!airborne) cornering = Tyres(input, road.curve, leads, ref forward, ref slip, speed, dt);
                forward += engine * dt;
            }
            // Nothing to push against in the air, but the airflow slowly stops the car turning.
            if (airborne) yawRate *= 1 - (drifting ? AirDamping * 3 : AirDamping) * dt;

            along = forward * cos - slip * sin;
            side = forward * sin + slip * cos;

            // Advance. The inside of a bend is shorter than the outside.
            float ds = along * dt / Mathf.Max(0.3f, 1 - road.curve * pose.x);
            pose.progress += ds / road.scale;
            pose.x += side * dt;

            // The track direction rotates beneath the car, which is what makes bends push you wide.
            // In the air most of that is cancelled, so jumps land on the road instead of in a wall.
            float turn = road.curve * ds * (airborne ? AirDrift : 1f);
            float ct = Mathf.Cos(turn), st = Mathf.Sin(turn);
            float turned = along * ct + side * st;
            side = side * ct - along * st;
            along = turned;
            pose.yaw += yawRate * dt - (airborne ? 0 : turn);
            // Keep the angle within half a turn either way, however many times the car has gone round.
            if (Mathf.Abs(pose.yaw) > Mathf.PI) pose.yaw -= Mathf.PI * 2 * Mathf.Sign(pose.yaw);

            Suspension(cornering, (forward - startForward) / dt, dt);

            // Vertical: crests throw the car into the air.
            verticalSpeed += (road.crest * along * along - Gravity) * dt;
            pose.y += verticalSpeed * dt;
            if (pose.y <= 0)
            {
                if (airborne)
                {
                    landing = -verticalSpeed;
                    pitchRate += Mathf.Min(landing, 12f) * 0.10f;
                }
                pose.y = 0;
                verticalSpeed = 0;
                airborne = false;
            }
            else if (pose.y > 0.12f) airborne = true;

            MoveTo(track, track.LaneFor(pose.lane, pose.progress, pose.x));
            HitWalls(track, dt);
            if (wallHit > 6f) charge = 0;
            Pads(track);
        }

        /// <summary>Carries on along another road. Nothing moves, it is only measured differently.</summary>
        public void MoveTo(Track track, int lane)
        {
            if (lane == pose.lane) return;
            float turned = track.Shift(ref pose, lane), c = Mathf.Cos(turned), s = Mathf.Sin(turned), was = along;
            track.Shift(ref previous, lane);
            along = was * c + side * s;
            side = side * c - was * s;
        }

        // The boost meter, and what is left of anything that pushes.
        void Boosts(CarInput input, float dt)
        {
            meter += (IdleCharge + DraftCharge * draft) * dt;
            stall = Mathf.Max(0, stall - dt);
            turbo = Mathf.Max(0, turbo - dt);
            boosting = input.boost && stall <= 0 && meter > (boosting ? 0.005f : 0.04f);
            if (boosting) meter -= BoostDrain * dt;
            meter = Mathf.Clamp01(meter);
            padTimer = Mathf.Max(0, padTimer - dt);
        }

        // Acceleration along the nose from the engine and brakes.
        float Engine(CarInput input, float forward, float power)
        {
            if (stall > 0) power *= StallPower;
            float top = (turbo > 0 ? BoostSpeed * TurboSpeed : IsBoosting ? BoostSpeed : TopSpeed * (1 + 0.05f * draft)) * (stall > 0 ? 1 : power);
            if (Balanced) forward = Speed; // it is driven the way it is going
            float ahead = Mathf.Max(0, forward);
            float a = IsBoosting
                ? BoostAccel * (1 - ahead / top) + 8f
                : Accel * input.throttle * (1 - (ahead / top) * (ahead / top)) * power;
            if (forward > top) a = Mathf.Max(-14f, (top - forward) * 1.2f);
            // Sliding wheels spin instead of driving the car on.
            float spinning = Balanced ? 0 : rearSlide;
            a *= 1 - 0.6f * spinning;
            if (input.throttle < 0.05f && !IsBoosting) a -= Mathf.Clamp(forward, -1, 1) * (CoastDecel + ahead * 0.03f);
            if (stall > 0) a -= Mathf.Clamp(forward, -1, 1) * StallDrag;
            // The brake becomes reverse once the car has stopped.
            if (forward > 1f) a -= BrakeDecel * input.brake * (1 - 0.5f * spinning);
            else if (forward > -ReverseSpeed) a -= ReverseAccel * input.brake;
            return a;
        }

        // Sideways forces at each axle. They turn the velocity and the car, and are all that keeps it straight.
        float Tyres(CarInput input, float curve, float leads, ref float forward, ref float slip, float speed, float dt)
        {
            float slideAngle = Mathf.Atan2(-slip, forward);
            float sideOn = Mathf.Abs(slideAngle) / DownforceAngle;
            float clean = forward > 0 ? 1 / (1 + sideOn * sideOn * sideOn) : 0;
            // Tyres go light as the car leaves the ground.
            float load = 1 - Mathf.Clamp01(pose.y / 0.12f);
            float grip = (TyreGrip + Downforce * speed * clean) * load;

            frontUpset = Mathf.Max(0, frontUpset - frontUpset * Settle * dt);
            rearUpset = Mathf.Max(0, rearUpset - rearUpset * Settle * dt);
            float front = grip * 0.5f * (1 - Mathf.Min(frontUpset, MostUnsettled));
            float rear = grip * 0.5f * RearGrip * (1 - Mathf.Min(rearUpset, MostUnsettled)) * (1 - 0.18f * input.brake);
            // Rolling backwards on the throttle just spins the rear wheels, so the nose comes back round.
            if (forward < 0) rear *= 1 - 0.6f * input.throttle * Mathf.Clamp01(-forward / 10f);

            // Steering asks for a share of the front tyres' grip, with a little help following the road.
            float ask = steer, best = Mathf.Max(grip, 1f);
            if (ask * slideAngle > 0) ask *= 1 - 0.75f * Mathf.Clamp01(Mathf.Abs(slideAngle) / 0.7f) * Mathf.Clamp01(speed / 30f - 0.3f);
            // Steady the nose: always a little while the tyres hold, and firmly when it swings back out of a slide.
            float swing = yawRate - curve * along;
            if (swing * slideAngle < 0) ask -= Mathf.Clamp(swing * SwingAssist, -1, 1) * Mathf.Clamp01(Mathf.Abs(slideAngle) * 8f);
            else ask += Mathf.Clamp(steer * grip / Mathf.Max(speed, 15f) - swing, -1, 1) * SteadyAssist * (1 - rearSlide);
            float handsOff = 1 - Mathf.Clamp01(Mathf.Abs(steer) * 2.5f);
            float help = CurveAssist * curve * along * along;
            help -= SelfAlign * handsOff * Mathf.Clamp(pose.yaw - leads, -0.6f, 0.6f) * speed;
            ask = Mathf.Clamp(ask + help * clean / best, -1, 1);

            // The front wheels trail towards the way the car is moving, plus whatever the steering asks for.
            float frontSlip = slip + yawRate * FrontAxle, rearSlip = slip - yawRate * RearAxle;
            float rolling = Mathf.Max(Mathf.Abs(forward), 4f) * (forward < 0 ? -1 : 1);
            float want = Caster * Mathf.Atan(frontSlip / rolling) + Mathf.Sign(ask) * PeakSlip * (1 - Mathf.Sqrt(1 - Mathf.Abs(ask)));
            pose.wheel = Mathf.MoveTowards(pose.wheel, Mathf.Clamp(want, -WheelLock, WheelLock), WheelRate * dt);

            float ws = Mathf.Sin(pose.wheel), wc = Mathf.Cos(pose.wheel);
            float f = Axle(frontSlip * wc - forward * ws, forward * wc + frontSlip * ws, front, FrontAxle, dt, out frontSlide, out float frontHeld);
            float r = Axle(rearSlip, forward, rear, RearAxle, dt, out rearSlide, out float rearHeld);

            float kept = (frontHeld + rearHeld) * Carry;
            forward -= f * ws * dt;
            slip += (f * wc + r) * dt;
            yawRate += (f * wc * FrontAxle - r * RearAxle) / Inertia * dt;
            if (speed > 5f) forward += kept / speed * dt * Mathf.Sign(forward);
            return f * wc + r;
        }

        /// <summary>
        /// Sideways force from one axle whose contact patch moves at (across, rolling). It climbs to `most` at the
        /// peak slip angle, then falls away as the tyre starts to slide.
        /// </summary>
        static float Axle(float across, float rolling, float most, float arm, float dt, out float slide, out float held)
        {
            float angle = Mathf.Atan2(Mathf.Abs(across), Mathf.Max(Mathf.Abs(rolling), 4f)) / PeakSlip;
            float share = angle < 1 ? angle * (2 - angle) : SlideGrip + (1 - SlideGrip) * Mathf.Exp(-(angle - 1) * LetGo);
            slide = angle < 1 ? 0 : 1 - Mathf.Exp(-(angle - 1) * LetGo);
            // Never push harder than it takes to stop the sideways movement.
            float force = Mathf.Min(most * share, Mathf.Abs(across) / (dt * (1 + arm * arm / Inertia)));
            held = force * Mathf.Abs(across) * (1 - slide);
            return -Mathf.Sign(across) * force;
        }

        void Pads(Track track)
        {
            bool onPad = false;
            if (!airborne)
                foreach (var pad in track.Pads)
                    if (pad.lane == pose.lane && track.Wrap(pose.progress - pad.s) < BoostPad.Length
                        && Mathf.Abs(pose.x - pad.x) < BoostPad.HalfWidth + 0.7f) onPad = true;
            if (onPad && padArmed)
            {
                padHit = true;
                padTimer = PadTime;
                along += 10f;
            }
            padArmed = !onPad;
        }

        /// <summary>
        /// Applies a shove (change in velocity) at a point relative to the car's centre. Called every step two
        /// cars are touching, so leaning on someone is a stream of small shoves.
        /// </summary>
        public void Knock(float dAlong, float dSide, float atAlong, float atSide, float twist = 1f)
        {
            along += dAlong;
            side += dSide;
            yawRate = Mathf.Clamp(yawRate + (atAlong * dSide - atSide * dAlong) / Inertia * twist, -MaxYawRate, MaxYawRate);

            float sin = Mathf.Sin(pose.yaw), cos = Mathf.Cos(pose.yaw);
            float across = dSide * cos - dAlong * sin, lengthways = dAlong * cos + dSide * sin;

            // The end of the car that was hit loses its footing.
            float end = End(atAlong, atSide);
            float upset = Mathf.Abs(across) * Unsettle;
            frontUpset = Mathf.Min(1, frontUpset + upset * (0.5f + 0.5f * end) * FrontPlanted);
            rearUpset = Mathf.Min(1, rearUpset + upset * (0.5f - 0.5f * end));

            // Rock the body and, for a big hit, hop the car off the ground.
            rollRate = Mathf.Clamp(rollRate + across * 0.16f, -3f, 3f);
            pitchRate = Mathf.Clamp(pitchRate + lengthways * 0.06f, -2f, 2f);
            float size = Mathf.Sqrt(dAlong * dAlong + dSide * dSide);
            if (size > 7f && !airborne) verticalSpeed = Mathf.Max(verticalSpeed, Mathf.Min(size * 0.22f, 4.5f));
        }

        /// <summary>Resistance to a push along (nAlong, nSide) at a contact point, for impulse calculations.</summary>
        public static float Yield(float nAlong, float nSide, float atAlong, float atSide)
        {
            float arm = atAlong * nSide - atSide * nAlong;
            return 1 + arm * arm / Inertia;
        }

        /// <summary>How far towards the nose a point relative to the car's centre is: 1 at the nose, -1 at the tail.</summary>
        public float End(float atAlong, float atSide) =>
            Mathf.Clamp((atAlong * Mathf.Cos(pose.yaw) + atSide * Mathf.Sin(pose.yaw)) / HalfLength, -1, 1);

        /// <summary>How much of a hit's twist to take, given where it landed on this car and on the other (see End).</summary>
        public static float TwistFrom(float mine, float theirs) =>
            Mathf.Lerp(1, RamTwist, Mathf.Clamp01(mine * 2) * Mathf.Clamp01(-theirs * 2));

        /// <summary>One of the four corners, relative to the car's centre.</summary>
        public void Corner(int i, out float s, out float x)
        {
            float a = i < 2 ? HalfLength : -HalfLength, b = i % 2 == 0 ? HalfWidth : -HalfWidth;
            float sin = Mathf.Sin(pose.yaw), cos = Mathf.Cos(pose.yaw);
            s = a * cos - b * sin;
            x = a * sin + b * cos;
        }

        void HitWalls(Track track, float dt)
        {
            track.Walls(pose.lane, pose.progress, pose.x, out float left, out float right, out float leftSlope, out float rightSlope);
            HitWall(1, right, rightSlope, dt);
            HitWall(-1, left, leftSlope, dt);
        }

        // dir: 1 for the wall on the right, -1 for the one on the left. slope: how much further right it gets per metre.
        void HitWall(float dir, float wall, float slope, float dt)
        {
            float reach = float.MinValue, atAlong = 0, weight = 0;
            for (int i = 0; i < 4; i++)
            {
                Corner(i, out float s, out float x);
                reach = Mathf.Max(reach, (x - slope * s) * dir);
            }
            float limit = wall * dir - 0.15f - reach;
            if (pose.x * dir <= limit) return;

            // Contact point: one corner, or the whole flank when nearly parallel to the wall.
            for (int i = 0; i < 4; i++)
            {
                Corner(i, out float s, out float x);
                float w = Mathf.Max(0, (x - slope * s) * dir - reach + 0.15f);
                atAlong += s * w;
                weight += w;
            }
            atAlong /= weight;

            pose.x = dir * limit;
            scraping = true;
            along -= along * 0.10f * dt;
            // Which way the wall pushes.
            float size = Mathf.Sqrt(1 + slope * slope), nAlong = dir * slope / size, nSide = -dir / size;
            float into = -(along * nAlong + (side + yawRate * atAlong) * nSide);
            if (into <= 0) return;
            wallHit = Mathf.Max(wallHit, into);
            along *= 1 - 0.4f * Mathf.Clamp01(into / 45f);
            float push = (1 + WallBounce) * into / Yield(nAlong, nSide, atAlong, 0);
            Knock(nAlong * push, nSide * push, atAlong, 0, WallTwist);
            // Whatever the twist did, never keep driving into the wall.
            float still = along * nAlong + side * nSide;
            if (still < 0) { along -= nAlong * still; side -= nSide * still; }
        }

        // The body leans and dives on springs, driven by cornering and braking forces.
        void Suspension(float cornering, float accel, float dt)
        {
            float roll = Mathf.Clamp(-cornering * 0.0011f, -0.10f, 0.10f);
            float pitch = airborne ? 0.04f : Mathf.Clamp(-accel * 0.0007f, -0.045f, 0.045f);
            rollRate += ((roll - pose.roll) * SpringStiffness - rollRate * SpringDamping) * dt;
            pitchRate += ((pitch - pose.pitch) * SpringStiffness - pitchRate * SpringDamping) * dt;
            pose.roll = Mathf.Clamp(pose.roll + rollRate * dt, -0.22f, 0.22f);
            pose.pitch = Mathf.Clamp(pose.pitch + pitchRate * dt, -0.12f, 0.12f);
        }

        /// <summary>
        /// Everything the next step goes by, and everything there is to see: what is missing here goes wrong online. Not the
        /// events of the latest step, and not where it was before that.
        /// </summary>
        public void Sync(Tape t, bool player)
        {
            pose.Sync(t);
            if (!t.Writing) previous = pose;
            t.Do(ref along); t.Do(ref side); t.Do(ref verticalSpeed); t.Do(ref yawRate); t.Do(ref steer); t.Do(ref rollRate); t.Do(ref pitchRate);
            t.Do(ref frontSlide); t.Do(ref rearSlide); t.Do(ref frontUpset); t.Do(ref rearUpset);
            t.Do(ref throttle); t.Do(ref meter); t.Do(ref draft); t.Do(ref threat);
            t.Do(ref padTimer); t.Do(ref turbo); t.Do(ref shield); t.Do(ref stall); t.Do(ref tumble); t.Do(ref phase); t.Do(ref recharge); t.Do(ref wormhole);
            t.Do(ref charge); t.Do(ref straighten); t.Do(ref against); t.Do(ref driftSide);
            int flags = (boosting ? 1 : 0) + (drifting ? 2 : 0) + (airborne ? 4 : 0) + (scraping ? 8 : 0) + (padArmed ? 16 : 0);
            t.Do(ref flags);
            boosting = (flags & 1) != 0; drifting = (flags & 2) != 0; airborne = (flags & 4) != 0; scraping = (flags & 8) != 0; padArmed = (flags & 16) != 0;
            t.Do(ref finishTime); t.Do(ref lapStart); t.Do(ref lastLap); t.Do(ref bestLap); t.Do(ref lapsDone); t.Do(ref place); t.Do(ref hits);
            if (!player) return;
            for (int i = 0; i < slots.Length; i++) { t.Do(ref slots[i].item); t.Do(ref slots[i].roulette); }
            t.Do(ref chosen); t.Do(ref lastUsed); t.Do(ref boxes); t.Do(ref uses);
            tally.Sync(t);
        }
    }
}
