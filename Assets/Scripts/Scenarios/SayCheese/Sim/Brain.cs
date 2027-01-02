using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>
    /// The computer's player. It knows where everybody is, so it only pretends to look: it takes about as long as a person would,
    /// longer when fewer are left and for those far away, and now and then photographs the wrong person.
    /// </summary>
    public sealed class Brain
    {
        readonly System.Random dice;
        readonly float skill;
        float wait;
        /// <summary>Who it is after, as a place on the list.</summary>
        public int After { get; private set; } = -1;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Roll() => (float)dice.NextDouble();

        void Choose(Shoot shoot)
        {
            int n = dice.Next(shoot.Left);
            for (int i = 0; i < shoot.Owner.Length; i++) if (shoot.Owner[i] < 0 && n-- == 0) After = i;
            float usual = Mathf.Lerp(40f, 15f, skill) * Mathf.Lerp(1.45f, 0.85f, (shoot.Left - 1f) / (Rules.List - 1f));
            float hard = Mathf.Lerp(0.75f, 1.3f, Mathf.InverseLerp(Rules.Nearest, Rules.Furthest, shoot.People[shoot.List[After]].At.magnitude));
            wait = usual * hard * (0.5f + 0.5f * Roll() + 0.55f * Roll() * Roll());
        }

        /// <summary>Who it photographs now, or -1 for nobody yet.</summary>
        public int Think(Shoot shoot, float dt)
        {
            if (shoot.Over || shoot.Left == 0) return -1;
            if (After < 0 || shoot.Owner[After] >= 0) Choose(shoot);
            if (shoot.Wait[1] > 0f) return -1;
            // It hears the loudspeakers as well, and sees the spotlight close in
            wait -= shoot.Called == After ? dt * 1.8f : dt;
            if (wait > 0f) return -1;
            if (Roll() < Mathf.Lerp(0.38f, 0.10f, skill))
            {
                wait = Rules.Wait + Mathf.Lerp(6f, 2.5f, skill) * (0.6f + Roll());
                for (int i = 0; i < 60; i++) { int who = dice.Next(shoot.People.Length); if (shoot.People[who].Look < shoot.Venue.Costumes && shoot.Entry(who) < 0) return who; }
            }
            wait = 3f;
            return shoot.List[After];
        }
    }
}
