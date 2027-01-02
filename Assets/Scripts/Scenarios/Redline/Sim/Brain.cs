using UnityEngine;

namespace Strip.Sim
{
    /// <summary>The computer's driver. It has the same pedal and lever as anyone else, and hears the same music: how well it keeps time is what makes it easy or hard.</summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly Dice dice;
        int run = -1, note, gear;
        float tapAt, pushAt;

        /// <summary>skill: 0 easy to 1 hard.</summary>
        public Brain(float skill, int seed) { this.skill = skill; dice = new Dice(seed); }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Pad Think(in Car c, Chart chart)
        {
            float now = c.Clock - chart.Green;
            var pad = new Pad();
            if (chart.Run != run) { run = chart.Run; note = gear = -1; }
            if (c.Done) return pad;
            if (c.Note != note)
            {
                note = c.Note;
                // Every now and then it lets one go by.
                bool skips = dice.Next() < By(0.20f, 0.012f);
                tapAt = note >= chart.Taps.Length || skips ? 999f : chart.Taps[note] + Mathf.Max(-0.09f, dice.Bell() * By(0.062f, 0.026f));
            }
            if (c.Gear != gear)
            {
                gear = c.Gear;
                pushAt = chart.Due(gear) + (dice.Next() < By(0.16f, 0.01f) ? dice.Range(0.18f, 0.45f) : Mathf.Max(-0.12f, dice.Bell() * By(0.075f, 0.030f)));
            }
            pad.Gas = now >= tapAt && now < tapAt + 0.05f;
            if (now >= pushAt && gear < Rules.Gears && c.Tick % 24 < 12) { if (Rules.Row(gear + 1) > 0) pad.Up = true; else pad.Down = true; }
            return pad;
        }
    }
}
