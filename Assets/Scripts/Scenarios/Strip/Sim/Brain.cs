using UnityEngine;

namespace Strip.Sim
{
    /// <summary>The computer's driver. It has the same pedal and lever as anyone else, and the same trouble with them: how much is what makes it easy or hard.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly Dice dice;
        int planned = -1, run = -1, wrongLane;
        float shiftAt, launchAt, revs, late, hold;
        bool easing;

        /// <summary>skill: 0 easy to 1 hard.</summary>
        public Brain(float skill, int seed) { this.skill = skill; dice = new Dice(seed); }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        /// <summary>number: which run this is.</summary>
        public Pad Think(in Car c, float green, int number)
        {
            float now = c.Clock - green;
            if (number != run)
            {
                run = number; planned = -1; late = -1f;
                // It goes by the ambers, like everybody: a good one is hardly ever early.
                launchAt = By(0.42f, 0.05f) + dice.Bell() * By(0.10f, 0.030f);
                if (dice.Next() < By(0.05f, 0.02f)) launchAt = -0.16f;
                launchAt = Mathf.Max(launchAt, launchAt < -0.1f ? -0.16f : -0.06f); // the lever takes about a tenth to go in
                revs = 5750f + dice.Bell() * By(620f, 170f);
            }
            var pad = new Pad();
            if (c.Done) return pad;
            if (!c.Moving)
            {
                // On and off the pedal, to keep the needle where it wants it.
                if (c.Clock > 1f) { easing = easing ? c.Revs > revs - 170f : c.Revs > revs + 130f; pad.Gas = easing ? 0f : 1f; }
                float go = c.Fouls > 0 ? Rules.Penalty + By(0.75f, 0.55f) : launchAt;
                if (now > go) { pad.Left = true; pad.Up = !c.Shifting && c.Tick % 24 < 12 || c.Shifting; }
                return pad;
            }

            // Spinning wheels want less gas, not more. Not everyone knows.
            pad.Gas = c.Spin > By(0.5f, 0.12f) && c.Tick % 50 < By(8f, 30f) ? 0f : 1f;
            if (c.Shifting)
            {
                if (c.Row > 0) pad.Up = true; else pad.Down = true;
                Side(ref pad, Aim(c.From) + wrongLane);
                return pad;
            }
            if (c.Gear == 0)
            {
                // It jumped out: find the best gear there is for this speed.
                if (c.Dead > 0.1f) return pad;
                int gear = 1;
                while (gear < 6 && c.V / Rules.Top[gear - 1] > 0.88f) gear++;
                Reach(ref pad, gear, c.Tick);
                return pad;
            }
            if (planned != c.Gear * 100 + c.Shifts)
            {
                planned = c.Gear * 100 + c.Shifts;
                float zone = Rules.Green[Mathf.Min(c.Gear, 5) - 1];
                shiftAt = Mathf.Max(zone - By(1500f, 500f), zone + By(0f, 250f) + dice.Bell() * By(800f, 260f));
                late = dice.Range(0.02f, By(0.30f, 0.08f)); // if it was waiting for the limiter
                hold = 0f;
                wrongLane = dice.Next() < By(0.05f, 0.004f) && Rules.Lane(c.Gear) != Rules.Lane(c.Gear + 1) ? -1 : 0;
            }
            if (c.Gear >= 6) return pad;
            if (c.Revs >= Rules.Limit - 60f) hold += Rules.Dt;
            if (c.Revs < shiftAt && hold < late) return pad;
            int next = c.Gear + 1;
            if (Rules.Row(next) > 0) pad.Up = true; else pad.Down = true;
            Side(ref pad, Rules.Lane(next) + wrongLane);
            return pad;
        }

        static int Aim(int from) => Rules.Lane(from >= 6 ? 6 : from + 1);

        static void Side(ref Pad pad, int lane) { pad.Left = lane < 0; pad.Right = lane > 0; }

        void Reach(ref Pad pad, int gear, int tick)
        {
            Side(ref pad, Rules.Lane(gear));
            bool push = tick % 24 < 12;
            if (Rules.Row(gear) > 0) pad.Up = push; else pad.Down = push;
        }
    }
}
