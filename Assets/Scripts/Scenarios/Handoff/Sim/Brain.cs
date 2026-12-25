using System;

namespace Bridge.Sim
{
    /// <summary>What the bot remembers of whoever it plays, for as long as it's around.</summary>
    public sealed class Memory
    {
        /// <summary>How often they've met, and how it was treated the last time.</summary>
        public int Met;
        public bool SoldOut, Lied;

        /// <summary>After the cases are open. me: the bot.</summary>
        public void Learn(Deal deal, int me)
        {
            var them = deal.Sides[1 - me];
            Met++;
            SoldOut = !them.Full;
            Lied = SoldOut && Lines.IsPromise(them.Line);
        }
    }

    /// <summary>
    /// The computer's player. It treats you as you treated it, more or less, and the better it plays, the greedier it is. An easy
    /// one is a bad liar: if it goes quiet or starts to doubt you, look out. A hard one promises you a full case either way.
    /// </summary>
    public sealed class Brain
    {
        readonly Deal deal;
        readonly int me;
        readonly float skill; // 0 easy, 1 hard
        readonly Random dice;
        readonly bool full, late; // what it'll hand over; and whether it makes up its mind at the very end
        float pick, talk, ready;
        int heard, says;

        /// <summary>How likely it is to hand over a full case.</summary>
        public static float Trust(float skill, Memory memory)
        {
            float t = 0.74f - 0.34f * skill;
            if (memory.Met > 0) t += memory.Lied ? -0.5f : memory.SoldOut ? -0.38f : 0.2f;
            return Math.Max(0.05f, Math.Min(0.95f, t));
        }

        /// <summary>How likely it is that what it says is a promise.</summary>
        public static float Promises(float skill, bool full) => full ? 0.88f : 0.30f + 0.58f * skill;

        public Brain(Deal deal, int me, float skill, Memory memory, int seed)
        {
            this.deal = deal; this.me = me; this.skill = Math.Max(0f, Math.Min(1f, skill));
            dice = new Random(seed);
            full = Roll() < Trust(this.skill, memory);
            late = Roll() < 0.3f;
            pick = 1f + 4f * Roll();
            talk = 0.8f + 1.8f * Roll() + (full ? 0f : 2.5f * (1f - this.skill));
            ready = 7f + 7f * Roll();
        }

        float Roll() => (float)dice.NextDouble();

        public Press Think(float dt)
        {
            if (deal.Stage != Stage.Talk) return Press.None;
            var mine = deal.Sides[me];
            var theirs = deal.Sides[1 - me];
            pick -= dt; talk -= dt; ready -= dt;

            // Answers when spoken to. After a while it has said it all.
            if (theirs.Said != heard) { heard = theirs.Said; if (says < 7) talk = Math.Min(talk, 0.9f + 0.9f * Roll()); }
            // By the last call the case has to be right.
            if (pick <= 0f || deal.Left < 0.6f && mine.Full != full)
            {
                bool now = deal.Left < 0.6f || !late ? full : Roll() < 0.5f;
                pick = 3f + 6f * Roll();
                if (now != mine.Full || Roll() < 0.5f) return now ? Press.Full : Press.Empty;
            }
            if (talk <= 0f && says < 7)
            {
                says++;
                talk = 3.2f + 3.5f * Roll();
                return Roll() < Promises(skill, full) ? Press.Promise : Press.Doubt;
            }
            if (!mine.Ready && !deal.LastCall && (ready <= 0f || theirs.Ready && ready < 5f)) { ready = 99f; return Press.Ready; }
            return Press.None;
        }
    }
}
