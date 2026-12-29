using UnityEngine;

namespace Rip.Sim
{
    /// <summary>
    /// The bot: takes a card after a moment's thought, then watches the needle about as well as its skill allows. In the fight it
    /// hears what the other one shouts a moment later than it is said, and mostly knows what is good against that.
    /// </summary>
    public sealed class Brain
    {
        readonly Arena arena;
        readonly int me;
        readonly float skill;
        readonly System.Random random;
        float think, notice, idea, hold;
        int row = -1, want, swing = -1;
        float pullAt = -1f;
        bool heard, braced;
        Shout answer;

        public Brain(Arena arena, int me, float skill, int seed)
        {
            this.arena = arena; this.me = me; this.skill = Mathf.Clamp01(skill);
            random = new System.Random(seed);
            idea = Range(1f, 2.5f);
        }

        float Range(float from, float to) => from + (to - from) * (float)random.NextDouble();
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        bool Chance(float of) => random.NextDouble() < of;
        /// <summary>Mostly near 0, seldom further off than twice `wide`.</summary>
        float Off(float wide) => wide * Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(1e-4f, (float)random.NextDouble()))) * Mathf.Cos(Range(0f, 6.2832f));

        public Pad Think()
        {
            ref var s = ref arena.Seats[me];
            if (arena.Phase == Phase.Pick && !arena.Done(me))
            {
                if (row != s.Row) { row = s.Row; want = random.Next(Arena.Cards(row)); think = Range(0.7f, 1.6f); }
                think -= Rules.Dt;
                if (think > 0f) return default;
                think = Range(0.16f, 0.32f);
                return new Pad(s.Card == want ? Pad.Act : Pad.Right);
            }
            if (arena.Phase == Phase.Pull && !s.Pulled)
            {
                if (pullAt < 0f) Plan();
                return new Pad(arena.Age >= pullAt && s.Held == 0 ? Pad.Act : 0);
            }
            return arena.Phase == Phase.Fight ? Fight() : default;
        }

        /// <summary>Which swing to go for, and how far off the middle of it.</summary>
        void Plan()
        {
            swing = Mathf.Clamp(Mathf.RoundToInt(By(0.6f, 3.2f) + Off(0.7f)), 0, Rules.Swings.Length - 2);
            float t = Rules.PullLead;
            for (int i = 0; i < swing; i++) t += Rules.Swings[i];
            pullAt = Mathf.Max(Rules.PullLead + 0.05f, t + Rules.Swings[swing] * 0.5f + Off(By(0.13f, 0.03f)));
        }

        // ---------------------------------------------------------------- shouting

        /// <summary>What beats that.</summary>
        public static Shout Against(Shout s) => s switch { Shout.Attack => Shout.Counter, Shout.Counter => Shout.Defend, Shout.Defend => Shout.Flee, Shout.Flee => Shout.Attack, _ => Shout.None };

        Pad Fight()
        {
            int rival = 1 - me;
            ref var o = ref arena.Tops[rival];

            // They have shouted: what now?
            bool busy = o.Shout != Shout.None && !o.Spent && o.Said < Rules.Wind + Rules.Told;
            if (!busy) { heard = false; answer = Shout.None; }
            else if (!heard)
            {
                heard = true;
                notice = Range(0.24f, 0.4f) + By(0.4f, 0f);
                bool knows = Chance(By(0.3f, 0.78f));
                answer = knows ? Against(o.Shout) : Chance(By(0.45f, 0.2f)) ? (Shout)random.Next(1, 5) : Shout.None;
            }
            // Their beast has been called: only digging in helps.
            if (!arena.Called(rival)) braced = false;
            else if (!braced) { braced = true; heard = true; answer = Chance(By(0.25f, 0.8f)) ? Shout.Defend : Shout.None; notice = Range(0.3f, 0.6f) + By(0.4f, 0f); }

            bool open = !arena.CanShout(rival) && o.Said < Rules.Breath - 1f;
            if (arena.CanShout(me))
            {
                if (answer != Shout.None)
                {
                    if ((notice -= Rules.Dt) <= 0f) { var say = answer; answer = Shout.None; idea = Range(1f, 3f); return new Pad(Pad.Of(say)); }
                }
                // Whoever is out of breath can't answer, and whoever isn't had better be left to say something first.
                else if (!busy && (idea -= Rules.Dt * (open ? By(0.7f, 2.5f) : By(0.8f, 0.3f))) <= 0f)
                {
                    idea = Range(0.5f, 3f);
                    float roll = Range(0f, 1f);
                    var say = open || Chance(By(0.55f, 0.06f)) ? roll < 0.8f ? Shout.Attack : roll < 0.92f ? Shout.Flee : Shout.Counter
                        : roll < 0.16f ? Shout.Attack : roll < 0.5f ? Shout.Counter : roll < 0.92f ? Shout.Flee : Shout.Defend;
                    return new Pad(Pad.Of(say));
                }
            }

            if (!arena.CanCall(me)) { hold = Range(0.4f, 1.2f); return default; }
            // Better while they can't dig in, but not for ever.
            hold -= Rules.Dt * (arena.CanShout(rival) ? 0.6f : 1f);
            return hold <= 0f && arena.Doing(rival) != Shout.Defend ? new Pad(Pad.Act) : default;
        }
    }
}
