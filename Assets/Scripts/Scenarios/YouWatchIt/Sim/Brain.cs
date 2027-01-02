using Foresight;
using UnityEngine;

namespace Watch.Sim
{
    /// <summary>
    /// Somebody who plays by themselves. They only know what you could know in their place: what they see while they look up, and the footsteps
    /// while they don't. Skill 0 to 1: how quick they are, and how well they can tell from the sound how near it is.
    /// </summary>
    public sealed class Brain
    {
        readonly Dice dice;
        readonly float slow, ears;
        int read, heard = 0;
        /// <summary>How far off they think it is.</summary>
        float away = Rules.Start;
        /// <summary>How near they let it come before they look up, how much of a pin they'd still finish first, and how far they're out with what they hear.</summary>
        float near, last, ear;
        bool down, want;
        float when;
        readonly float start;

        public Brain(float skill, int seed)
        {
            dice = new Dice(seed);
            slow = Mathf.Lerp(0.5f, 0.05f, skill); ears = Mathf.Lerp(2.6f, 0.9f, skill);
            start = In(0.4f, 1.6f);
            Plan();
        }

        float In(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());

        void Plan()
        {
            near = dice.NextDouble() < 0.25 ? In(12f, 20f) : In(4f, 10f);
            last = dice.NextDouble() < 0.7 ? Rules.Pin : In(0f, 1.5f);
            ear = In(-ears, ears);
        }

        public Stick Think(Match g, int i)
        {
            var me = g.P[i];
            float now = g.Tick * Rules.Frame;
            bool w = want;
            read = Mathf.Clamp(read, g.Moments.Count - g.Moments.Kept, g.Moments.Count);
            for (read = Mathf.Max(0, read); read < g.Moments.Count; read++)
            {
                var e = g.Moments[read];
                if (e.Kind == Ev.Step) { heard = e.Who == i ? heard + 1 : 0; away += e.Who == i ? -1f : 1f; }
                if (e.Kind == Ev.Turn) { heard = 0; if (e.N == 1 && e.Who != i) Plan(); }
            }
            if (now < start) return default;
            if (me.Head >= 0.5f)
            {
                float d = away + ear;
                bool finish = (1f - me.Pin) * Rules.Pin < Mathf.Min(last, (d - 1.5f) * Rules.Step);
                if (heard > 0 && d <= near && !finish) w = false;
            }
            else
            {
                if (g.Sees(i)) away = g.Away(i);
                w = g.After != i;
            }
            if (w != want) { want = w; when = now + In(0.22f, 0.5f) + slow; }
            if (down != want && now >= when) down = want;
            return new Stick { Down = down };
        }
    }
}
