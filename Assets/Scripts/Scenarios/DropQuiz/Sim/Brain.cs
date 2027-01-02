using System;

namespace Quiz.Sim
{
    /// <summary>Plays Drop Quiz. It reads as fast as the question is typed, and doesn't know everything.</summary>
    public sealed class Brain
    {
        readonly QuizSim sim;
        readonly int who;
        readonly float skill;
        readonly Random dice;
        int round = -1;
        bool knows, dares;
        float buzzAt, answerAt, guess;
        Way pick;
        Phase phase;

        float By(float easy, float hard) => easy + (hard - easy) * skill;
        float Chance => (float)dice.NextDouble();

        public Brain(QuizSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.who = who; this.skill = Math.Max(0f, Math.Min(1f, skill));
            dice = new Random(seed);
        }

        public Pad Think(float dt)
        {
            var pad = new Pad();
            var q = sim.Q;
            if (sim.Round != round) { round = sim.Round; Consider(q); phase = Phase.Ready; }
            bool fresh = sim.Phase != phase;
            phase = sim.Phase;
            switch (phase)
            {
                case Phase.Ask:
                    if (sim.Clock >= buzzAt) pad.Go = true;
                    break;
                case Phase.Answer:
                    if (sim.Turn != who) break;
                    if (fresh) answerAt = By(1.6f, 0.6f) + Chance * By(1.8f, 0.7f);
                    if (sim.Time < answerAt) break;
                    if (dares && sim.Dares[who] > 0) pad.Go = true; else pad.Pick = pick;
                    break;
                case Phase.Dared:
                case Phase.Everyone:
                    if (phase == Phase.Dared && sim.Turn != who) break;
                    if (fresh) answerAt = By(2.6f, 1.2f) + Chance * By(3f, 1.8f);
                    if (sim.Time >= answerAt) pad.Pick = pick;
                    break;
                case Phase.Dial:
                    float off = guess - sim.Dials[who];
                    if (sim.Time < By(1.4f, 0.5f)) break;
                    // Lets go a bit early, like everybody, and taps the rest.
                    if (Math.Abs(off) > 3f) pad.Turn = Math.Sign(off);
                    else if (Math.Abs(off) >= 1f && (int)(sim.Time * 6f) % 2 == 0) pad.Turn = Math.Sign(off);
                    break;
            }
            return pad;
        }

        void Consider(Question q)
        {
            int l = q.Level;
            float sure = q.Quick ? By(0.72f, 0.97f) : l == 1 ? By(0.70f, 0.98f) : l == 2 ? By(0.36f, 0.86f) : By(0.16f, 0.70f);
            knows = Chance < sure;
            pick = knows && Chance < By(0.94f, 0.99f) ? q.Right : q.Sort == Sort.Truth ? (dice.Next(2) == 0 ? Way.Left : Way.Right) : (Way)(1 + dice.Next(4));
            float read = QuizSim.Out(q);
            dares = false;
            if (knows) buzzAt = read * By(1f, 0.72f + 0.25f * Chance) + By(1.9f, 0.45f) + Chance * By(2.4f, 0.9f) + (q.Quick ? By(1.8f, 0.8f) : 0f);
            else
            {
                // It doesn't know, and may think the other doesn't either. Or it feels lucky.
                buzzAt = QuizSim.Turns(q, 3) + 1f + Chance * 4.5f;
                float roll = Chance, hand = sim.Dares[who] > 0 ? By(0.5f, 0.75f) * (l == 1 ? 0.3f : 1f) : 0f;
                if (roll < hand) { dares = true; buzzAt = read + By(1.2f, 0.4f) + Chance * By(3f, 1.4f); } // no need to see the answers for that
                else if (roll > hand + By(0.16f, 0.06f)) buzzAt = 1000f;
            }
            float width = q.High - q.Low, miss = (Chance + Chance + Chance - 1.5f) * width * By(0.42f, knows ? 0.06f : 0.22f);
            guess = Math.Max(q.Low, Math.Min(q.High, (float)Math.Round(q.Exact + miss)));
        }
    }
}
