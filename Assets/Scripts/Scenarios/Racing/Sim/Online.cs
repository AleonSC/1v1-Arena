using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>What is pressed, in one number for the line.</summary>
    public static class Presses
    {
        /// <summary>What counts even if it was only pressed for a moment: items, phasing and the scroll wheel.</summary>
        public const int Taps = 0x3C << 18;

        public static int Pack(in CarInput input)
        {
            int steer = Mathf.RoundToInt(Mathf.Clamp(input.steer, -1f, 1f) * 127f) + 127;
            int gas = Mathf.RoundToInt(Mathf.Clamp01(input.throttle) * 31f), brake = Mathf.RoundToInt(Mathf.Clamp01(input.brake) * 31f);
            int buttons = (input.drift ? 1 : 0) + (input.boost ? 2 : 0) + (input.use ? 4 : 0) + (input.phase ? 8 : 0) + (input.scroll > 0 ? 16 : input.scroll < 0 ? 32 : 0);
            return steer | gas << 8 | brake << 13 | buttons << 18;
        }

        public static CarInput Unpack(int bits)
        {
            int buttons = bits >> 18;
            return new CarInput
            {
                steer = Mathf.Clamp(((bits & 255) - 127) / 127f, -1f, 1f), throttle = (bits >> 8 & 31) / 31f, brake = (bits >> 13 & 31) / 31f,
                drift = (buttons & 1) != 0, boost = (buttons & 2) != 0, use = (buttons & 4) != 0, phase = (buttons & 8) != 0,
                scroll = (buttons & 16) != 0 ? 1 : (buttons & 32) != 0 ? -1 : 0,
            };
        }

        public static void Do(this Tape t, ref Item v) { int i = (int)v; t.Do(ref i); v = (Item)i; }
    }

    /// <summary>
    /// The race on the joiner's machine, a little ahead of the host's: see Foresight. Their own car does the same on both. What the
    /// rival does and what comes out of a box can't be foreseen: that is put right when the host's word comes.
    /// </summary>
    public sealed class RaceFollower : Follower<Moment>
    {
        public readonly Race Race;

        readonly CarInput[] inputs = new CarInput[Race.Players];
        readonly CarPose[] before = new CarPose[Race.CarCount], slip = new CarPose[Race.CarCount];
        readonly bool[] inside = new bool[Race.CarCount];

        public RaceFollower(Track track) : base(Race.Dt, Presses.Taps, Items.Kept) { Race = new Race(track); }

        protected override IGame Game => Race;
        protected override int Count => Race.Items.EventCount;
        protected override Moment Happened(int n) => Race.Items.Events[n % Items.Kept];
        protected override bool Same(in Moment a, in Moment b) => a.what == b.what && Mathf.Abs(Race.Track.Gap(a.s, b.s)) <= 40f;

        protected override void Step(long mine)
        {
            inputs[0] = Race.Pressed(0); // as far as anyone knows
            inputs[1] = Presses.Unpack((int)mine);
            Race.Step(inputs);
        }

        protected override void Fade(float left)
        {
            for (int i = 0; i < slip.Length; i++) { slip[i].progress *= left; slip[i].x *= left; slip[i].y *= left; slip[i].yaw *= left; }
        }

        protected override void Mark()
        {
            for (int i = 0; i < before.Length; i++)
            {
                Car car = Race.Cars[i];
                before[i] = Shown(i, CarPose.Lerp(car.previous, car.pose, Blend));
                inside[i] = car.Inside;
            }
        }

        protected override void Settle(bool another)
        {
            for (int i = 0; i < before.Length; i++)
            {
                Car car = Race.Cars[i];
                slip[i] = default;
                if (another || inside[i] != car.Inside) continue;
                CarPose now = CarPose.Lerp(car.previous, car.pose, Blend), old = before[i];
                Race.Track.Shift(ref old, now.lane);
                float on = old.progress - now.progress, across = old.x - now.x;
                if (Mathf.Abs(on) > 12f || Mathf.Abs(across) > 4f) continue;
                slip[i] = new CarPose { progress = on, x = across, y = old.y - now.y, yaw = Mathf.Repeat(old.yaw - now.yaw + Mathf.PI, Mathf.PI * 2) - Mathf.PI };
            }
        }

        /// <summary>Where to draw a car.</summary>
        public CarPose Shown(int i, CarPose pose)
        {
            pose.progress += slip[i].progress;
            pose.x += slip[i].x;
            pose.y = Mathf.Max(0, pose.y + slip[i].y);
            pose.yaw += slip[i].yaw;
            return pose;
        }
    }
}
