using System;
using UnityEngine;

namespace Spy.Sim
{
    /// <summary>
    /// The computer's player. It knows where everything is, so it only pretends to look: it takes about as long as a person would,
    /// longer when there is less left to find and for things that are hard to see, and now and then takes the wrong thing.
    /// </summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float skill;
        float wait;
        int found = -1;
        /// <summary>What it is after, for its own view to turn to.</summary>
        public int After { get; private set; } = -1;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Roll() => (float)dice.NextDouble();

        void Choose(Hunt hunt)
        {
            int n = dice.Next(hunt.Left), entry = 0;
            for (int i = 0; i < hunt.Owner.Length; i++) if (hunt.Owner[i] < 0 && n-- == 0) entry = i;
            After = entry;
            // The more there still is to find, the sooner one of them turns up
            float usual = Mathf.Lerp(17f, 7.5f, skill) * Mathf.Lerp(1.7f, 0.85f, (hunt.Left - 1f) / (Rules.List - 1f));
            float hard = Mathf.Lerp(1.35f, 0.8f, hunt.Isle.Spots[hunt.All[hunt.List[entry]].Spot].Shown / (float)Isle.Sides);
            wait = usual * hard * (0.45f + 0.55f * Roll() + 0.6f * Roll() * Roll());
            if (hunt.Quiet > Rules.Quiet) wait *= 0.6f; // it sees the ring as well
        }

        /// <summary>What it picks now: one of the things, or -2 for nothing yet.</summary>
        public int Think(Hunt hunt, float dt)
        {
            if (hunt.Over || hunt.Left == 0) return Finger.Air;
            if (found != hunt.Left || After < 0) { bool gone = After < 0 || hunt.Owner[After] >= 0; found = hunt.Left; if (gone) Choose(hunt); }
            if (hunt.Wait[1] > 0f) return Finger.Air;
            wait -= dt;
            if (wait > 0f) return Finger.Air;
            if (Roll() < Mathf.Lerp(0.30f, 0.05f, skill))
            {
                // Something else that looked like it
                int other = dice.Next(hunt.All.Length);
                wait = 1f + 3f * Roll();
                return hunt.Entry(other) < 0 ? other : Finger.Air;
            }
            int entry = After;
            After = -1;
            return hunt.List[entry];
        }
    }
}
