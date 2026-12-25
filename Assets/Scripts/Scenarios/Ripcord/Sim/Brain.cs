using UnityEngine;

namespace Rip.Sim
{
    /// <summary>The bot: takes a card after a moment's thought, then watches the needle about as well as its skill allows.</summary>
    public sealed class Brain
    {
        readonly Arena arena;
        readonly int me;
        readonly float skill;
        readonly System.Random random;
        float think;
        int row = -1, want, swing = -1;
        float pullAt = -1f;

        public Brain(Arena arena, int me, float skill, int seed)
        {
            this.arena = arena; this.me = me; this.skill = Mathf.Clamp01(skill);
            random = new System.Random(seed);
        }

        float Range(float from, float to) => from + (to - from) * (float)random.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        /// <summary>Mostly near 0, seldom further off than twice `wide`.</summary>
        float Off(float wide) => wide * Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-4f, (float)random.NextDouble()))) * Mathf.Cos(Range(0f, 6.2832f));

        public Pad Think()
        {
            var pad = new Pad();
            ref var s = ref arena.Seats[me];
            if (arena.Phase == Phase.Pick && !arena.Done(me))
            {
                if (row != s.Row) { row = s.Row; want = random.Next(Arena.Cards(row)); think = Range(0.7f, 1.6f); }
                think -= Rules.Dt;
                if (think > 0f) return pad;
                if (s.Card == want) { pad.Act = true; return pad; }
                pad.Move = 1;
                think = Range(0.16f, 0.32f);
            }
            else if (arena.Phase == Phase.Pull && !s.Pulled)
            {
                if (pullAt < 0f) Plan();
                pad.Act = arena.Age >= pullAt;
            }
            return pad;
        }

        /// <summary>Which swing to go for, and how far off the middle of it.</summary>
        void Plan()
        {
            swing = Mathf.Clamp(Mathf.RoundToInt(By(0.6f, 3.2f) + Off(0.7f)), 0, Rules.Swings.Length - 2);
            float t = Rules.PullLead;
            for (int i = 0; i < swing; i++) t += Rules.Swings[i];
            pullAt = Mathf.Max(Rules.PullLead + 0.05f, t + Rules.Swings[swing] * 0.5f + Off(By(0.13f, 0.03f)));
        }
    }
}
