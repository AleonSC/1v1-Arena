using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// Drifting. Holding the button in a turn throws the tail out, and from then on the car is balanced for the
    /// driver: it keeps its angle and follows the road by itself. Steering moves the line: into the bend for a
    /// tighter one with more angle, away from it for a wider one. Time spent sliding round a bend builds up a
    /// charge, and letting go turns that into a slingshot of one of three sizes.
    ///
    /// The balance has its limits. Arrive too fast and the car runs wide, hit a wall and the charge is gone, and
    /// a hard enough shove breaks it and leaves the car to its tyres.
    /// </summary>
    public sealed partial class Car
    {
        public const int ChargeLevels = 3;
        /// <summary>Seconds of drifting round a bend that each size of slingshot takes.</summary>
        static readonly float[] ChargeAt = { 0.45f, 1f, 1.9f };
        /// <summary>How long each lasts, and the speed it gives at once.</summary>
        static readonly float[] SlingTime = { 0.35f, 0.85f, 1.5f }, SlingKick = { 2f, 6f, 10f };

        /// <summary>Angle between the nose and the way the car is going, in radians: with the steering straight, and how much steering changes it.</summary>
        const float DriftAngle = 0.45f, AngleByHand = 0.2f;
        /// <summary>How fast steering moves the car across the road, into the bend and away from it, and how soon.</summary>
        const float MoveIn = 9f, MoveOut = 11f, MoveRate = 5f;
        /// <summary>Share of a gripping car's cornering that a drifting one has.</summary>
        const float DriftGrip = 0.88f;
        /// <summary>How quickly the angle is taken up, and the most the car can be twisted to do it.</summary>
        const float SwingRate = 7.5f, SwingForce = 38f;
        /// <summary>Speed lost to a drift, growing with the angle.</summary>
        const float DriftDrag = 16f;
        const float DriftFrom = 30f, DriftDownTo = 22f, LostAngle = 1.25f, LostFooting = 0.6f, StraightenTime = 0.45f;

        /// <summary>The drift button has the tail out.</summary>
        public bool drifting;
        /// <summary>Seconds of drift saved up for the slingshot.</summary>
        public float charge;
        /// <summary>Which way it is turning: 1 for right, -1 for left.</summary>
        public int driftSide = 1;
        /// <summary>Size of the slingshot let go in the latest step, 1 to 3, or 0.</summary>
        public int slingshot;
        float straighten, against;

        /// <summary>Which slingshot this much charge gives: 0 for none yet, up to ChargeLevels.</summary>
        public static int LevelOf(float charge)
        {
            int level = 0;
            while (level < ChargeLevels && charge >= ChargeAt[level]) level++;
            return level;
        }

        /// <summary>How far along the way to the given level (0 is the first) this charge is, 0 to 1.</summary>
        public static float Filled(float charge, int level)
        {
            float from = level == 0 ? 0 : ChargeAt[level - 1];
            return Mathf.Clamp01((charge - from) / (ChargeAt[level] - from));
        }

        /// <summary>The drift, or the moment of straightening up after it, has the car. Otherwise the tyres do.</summary>
        bool Balanced => !airborne && (drifting || straighten > 0);

        // Starting, charging and letting go.
        void Drift(CarInput input, float bend, float dt)
        {
            float speed = Speed, angle = SlideAngle;
            bool steady = frontUpset < LostFooting && rearUpset < LostFooting && stall <= 0 && tumble <= 0;
            if (!drifting)
            {
                if (!airborne) straighten = steady ? Mathf.Max(0, straighten - dt) : 0;
                // Caught early enough, this also saves a car that was knocked sideways.
                if (!input.drift || airborne || !steady || speed < DriftFrom || Mathf.Abs(steer) < 0.35f || Mathf.Abs(angle) > LostAngle * 0.7f) return;
                drifting = true;
                driftSide = steer > 0 ? 1 : -1;
                charge = against = 0;
                rollRate -= driftSide * 0.8f;
                return;
            }
            if (!steady || speed < DriftDownTo || Mathf.Abs(angle) > LostAngle)
            {
                drifting = false;
                charge = straighten = 0;
                return;
            }
            if (!input.drift)
            {
                drifting = false;
                straighten = StraightenTime;
                slingshot = LevelOf(charge);
                charge = 0;
                if (slingshot == 0) return;
                padTimer = Mathf.Max(padTimer, SlingTime[slingshot - 1]);
                float kick = 1 + SlingKick[slingshot - 1] / speed;
                along *= kick;
                side *= kick;
                return;
            }

            // Steering the other way as the road turns the other way swings the tail across, and keeps the charge.
            against = steer * driftSide < -0.6f && bend * driftSide < -0.0015f ? against + dt : 0;
            if (against > 0.1f)
            {
                driftSide = -driftSide;
                against = 0;
                rollRate -= driftSide * 1.2f;
            }
            if (airborne) return;
            // Little comes of weaving down a straight.
            float worth = Mathf.Clamp01(angle * driftSide / 0.3f) * Mathf.Lerp(0.2f, 1f, bend * driftSide / 0.004f);
            charge += worth * dt;
            meter += DriftCharge * worth * dt;
        }

        // Where a side lane is about to part, keeps to one side or the other of the barrier between the roads.
        float Part(Track track, float reach, float across)
        {
            Fork fork = pose.lane == 0 ? track.ForkAt(pose.progress) : null;
            float left = fork == null ? 0 : (fork.Nose - track.Wrap(pose.progress)) / Mathf.Max(along, 1f); // seconds
            if (left <= 0 || left > 0.7f) return across;
            float x = pose.x * fork.Side, way = across * fork.Side;
            bool taking = x + side * fork.Side * left > fork.Parting;
            left = Mathf.Max(left * 0.65f, 0.05f); // with time to spare
            if (taking) way = Mathf.Max(way, (fork.Offset(fork.Nose) - Fork.HalfWidth + reach - x) / left);
            else way = Mathf.Min(way, (Track.HalfWidth - reach - x) / left);
            return way * fork.Side;
        }

        // Stands in for the tyres. push: acceleration from the engine, which goes the way the car is going, not the way it points.
        float Balance(Track track, float bend, float push, ref float forward, ref float slip, float speed, float dt)
        {
            float angle = Mathf.Atan2(-slip, forward), into = steer * driftSide;
            float aim = drifting ? driftSide * (DriftAngle + AngleByHand * into) : 0;
            frontUpset = Mathf.Max(0, frontUpset - frontUpset * Settle * dt);
            rearUpset = Mathf.Max(0, rearUpset - rearUpset * Settle * dt);

            // Where to go across the road, easing off as the car's corners near a wall.
            float across = steer * (drifting && into > 0 ? MoveIn : MoveOut);
            float reach = HalfLength * Mathf.Abs(Mathf.Sin(pose.yaw)) + HalfWidth * Mathf.Abs(Mathf.Cos(pose.yaw)) + 0.35f;
            track.Walls(pose.lane, pose.progress, pose.x, out float left, out float right, out float leftSlope, out float rightSlope);
            across = Mathf.Min(across, rightSlope * along + (right - reach - pose.x) * 2.5f);
            across = Mathf.Max(across, leftSlope * along + (left + reach - pose.x) * 2.5f);
            across = Part(track, reach, across);

            float most = Grip(speed) * DriftGrip * (1 - Mathf.Clamp01(pose.y / 0.12f));
            float turn = Mathf.Clamp(bend * along * along + (across - side) * MoveRate, -most, most);
            yawRate = Mathf.MoveTowards(yawRate, turn / speed + (aim - angle) * SwingRate, SwingForce * dt);
            if (drifting) push -= DriftDrag * Mathf.Abs(angle);

            float f = forward / speed, s = slip / speed;
            forward += (push * f - turn * s) * dt;
            slip += (push * s + turn * f) * dt;

            // The front wheels point where the car is going.
            pose.wheel = Mathf.MoveTowards(pose.wheel, Mathf.Clamp(steer * 0.12f - angle, -WheelLock, WheelLock), WheelRate * dt);
            frontSlide = 0;
            rearSlide = Mathf.Clamp01(Mathf.Abs(angle) * 1.6f);
            return turn;
        }
    }
}
