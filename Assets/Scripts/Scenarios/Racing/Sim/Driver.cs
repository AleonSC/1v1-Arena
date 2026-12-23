using UnityEngine;

namespace Racing.Sim
{
    /// <summary>Computer driver: picks a racing line, avoids traffic, brakes only when it must, and fights slides.</summary>
    public sealed class Driver
    {
        public readonly float Skill;
        readonly float lane, phase;
        float line, stuck, backing;
        bool boosting;

        public Driver(int index, float skill)
        {
            Skill = skill;
            lane = ((index * 37) % 7 - 3) * 0.9f;
            phase = index * 1.7f;
        }

        public CarInput Drive(Race race, Car me, float dt)
        {
            Track track = race.Track;
            float s = me.pose.progress, v = Mathf.Max(me.along, 15f);

            // Racing line: hug the inside of what is coming, otherwise drift around a home lane.
            float near = 0, sharpest = 0;
            for (int i = 0; i < 6; i++)
            {
                near += track.At(s + v * (0.10f + i * 0.09f)).curve / 6f;
                sharpest = Mathf.Max(sharpest, Mathf.Abs(track.At(s + v * (0.3f + i * 0.25f)).curve));
            }
            float want = Mathf.Clamp(near * 900f, -5.5f, 5.5f) + lane + Mathf.Sin(race.Time * 0.4f + phase);

            foreach (var pad in track.Pads)
                if (track.Wrap(pad.s - s) < v * 1.3f && Mathf.Abs(pad.x - me.pose.x) < 5f) want = pad.x;

            // Go round anyone ahead.
            foreach (var other in race.Cars)
            {
                float gap = track.Gap(s, other.pose.progress);
                if (other == me || gap < -5f || gap > 10f + v * 0.35f) continue;
                if (Mathf.Abs(other.pose.x - want) < 3f)
                    want = other.pose.x + (me.pose.x >= other.pose.x ? 3.2f : -3.2f);
            }
            float edge = Track.HalfWidth - 2.6f;
            line = Mathf.Lerp(line, Mathf.Clamp(want, -edge, edge), 1 - Mathf.Exp(-2.5f * dt));

            // Knocked round: point back down the road, reversing off the wall if that is what it takes.
            stuck = me.Speed < 3f && race.Time > 2f ? stuck + dt : 0;
            if (stuck > 0.4f) { stuck = 0; backing = 0.9f; }
            if (Mathf.Abs(me.pose.yaw) > 1.2f || backing > 0) return Recover(me, dt);

            // Aim for the line, feeding forward the turn the road needs.
            float aim = Mathf.Clamp((line - me.pose.x) / (v * 0.55f), -0.35f, 0.35f);
            float turn = track.At(s + v * 0.06f).curve * v * 0.55f + (aim - me.pose.yaw) * 5f - (me.yawRate - track.At(s).curve * v) * 0.25f;
            float safe = 1.2f / Mathf.Max(0.0001f, sharpest);
            boosting = sharpest < 0.0045f && me.Slide < 0.2f && me.meter > (boosting ? 0.05f : 0.55f);

            return new CarInput
            {
                steer = Mathf.Clamp(turn * v / Car.Grip(v), -1, 1),
                throttle = v > safe ? 0.2f : 1 - 0.6f * me.rearSlide,
                brake = v > safe * 1.12f ? 0.6f : 0f,
                boost = boosting,
            };
        }

        CarInput Recover(Car me, float dt)
        {
            boosting = false;
            float yaw = me.pose.yaw, round = -Mathf.Sign(yaw);
            // Facing back up the road, turn away from the nearer wall, whichever way round that is.
            if (Mathf.Abs(yaw) > 2.5f && Mathf.Abs(me.pose.x) > 1.5f) round = Mathf.Sign(me.pose.x);
            // Still sliding: opposite lock, and let the tyres scrub the speed off.
            if (me.Speed > 22f) return new CarInput { steer = round, throttle = 0.3f };

            // Turning in the road: forwards until the nose is near a wall, then back until the tail is.
            float across = Mathf.Sin(yaw), reach = Car.HalfLength + 0.6f;
            float ahead = Track.HalfWidth - me.pose.x * Mathf.Sign(across) - Mathf.Abs(across) * reach;
            float behind = Track.HalfWidth + me.pose.x * Mathf.Sign(across) - Mathf.Abs(across) * reach;
            backing = backing > 0 ? backing - dt : ahead < 1.2f && Mathf.Abs(across) > 0.3f ? 1.2f : 0;
            if (backing > 0 && behind < 0.4f) backing = 0;
            if (backing > 0) return new CarInput { steer = -round, brake = 1 };
            return new CarInput { steer = round, throttle = me.Speed > 9f ? 0.1f : 0.6f };
        }
    }
}
