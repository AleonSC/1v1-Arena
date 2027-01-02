using Foresight;
using Lair.Sim;
using UnityEngine;

namespace Lair
{
    /// <summary>Everything it takes to draw and hear the lair at one moment, copied out of a LairSim or somewhere in between two of them.</summary>
    public sealed class LairState
    {
        /// <summary>Seconds played, and how fast they go by (0 while nothing moves).</summary>
        public float Time, Pace;
        public float Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 for the hero, 2 for the villain; Late: help arrived.</summary>
        public int Outcome;
        public bool Late;
        /// <summary>Which player is the hero.</summary>
        public int HeroIs;
        /// <summary>Seconds since it was decided.</summary>
        public float Over;
        public readonly Hero Hero = new Hero();
        public readonly Villain Villain = new Villain();
        public readonly TrapState[] Traps = new TrapState[Plan.Traps];
        public readonly Goon[] Goons = new Goon[Rules.Goons];

        /// <summary>The latest things that happened: number n is at [n % LairSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[LairSim.Kept];
        public int MomentCount;

        /// <summary>How high the hero is over the dock.</summary>
        public float Height => HeightOf(Hero);
        static float HeightOf(Hero h) => h.Floor * Plan.Pitch + h.Y;
        public float Charge => LairSim.ChargeOf(Villain);
        public Speech.Sentence Line => Speech.All[Villain.Speech][Mathf.Min(Villain.Sentence, Speech.All[Villain.Speech].Length - 1)];

        static readonly Tape tape = new Tape();

        /// <summary>How it is in this game. What has happened isn't in it: see Hear.</summary>
        public void Take(LairSim s, int heroIs, float pace)
        {
            Time = s.Time; Pace = pace; Clock = s.Clock; Outcome = s.Outcome; Late = s.Late; HeroIs = heroIs; Over = s.Over;
            tape.Start(true); s.Hero.Sync(tape); s.Villain.Sync(tape);
            tape.Start(false); Hero.Sync(tape); Villain.Sync(tape);
            s.Traps.CopyTo(Traps, 0);
            s.Goons.CopyTo(Goons, 0);
        }

        /// <summary>What has happened up to now.</summary>
        public void Hear(LairSim s)
        {
            MomentCount = s.Moments.Count;
            for (int n = Mathf.Max(0, MomentCount - Moments.Length); n < MomentCount; n++) Moments[n % Moments.Length] = s.Moments[n];
        }
        public void Hear(LairFollower f)
        {
            MomentCount = f.EventCount;
            f.Events.CopyTo(Moments, 0);
        }

        /// <summary>The moment `t` of the way from a to b, a step later. What doesn't move comes from b.</summary>
        public void Between(LairSim a, LairSim b, float t, int heroIs, float pace)
        {
            Take(b, heroIs, pace);
            if (t >= 1f || a.Tick >= b.Tick) return;
            Time = Mathf.Lerp(a.Time, b.Time, t);
            Clock = Mathf.Lerp(a.Clock, b.Clock, t);
            Over = Mathf.Lerp(a.Over, b.Over, t);
            Hero h = Hero, p = a.Hero, q = b.Hero;
            if (Mathf.Abs(p.X - q.X) < 1f && (p.Floor == q.Floor || p.Doing == Doing.Falling))
            {
                h.X = Mathf.Lerp(p.X, q.X, t);
                h.Y = Mathf.Lerp(HeightOf(p), HeightOf(q), t) - h.Floor * Plan.Pitch; // a fall goes on through the floor
            }
            h.Speed = Mathf.Lerp(p.Speed, q.Speed, t); h.Rise = Mathf.Lerp(p.Rise, q.Rise, t);
            if (p.Doing == q.Doing) h.Since = Watch(p.Since, q.Since, t);
            Villain v = Villain, y = a.Villain, z = b.Villain;
            if (y.Sentence == z.Sentence) v.Into = Watch(y.Into, z.Into, t);
            v.Talk = Watch(y.Talk, z.Talk, t);
            for (int i = 0; i < Traps.Length; i++) if (a.Traps[i].Phase == b.Traps[i].Phase) Traps[i].Since = Watch(a.Traps[i].Since, b.Traps[i].Since, t);
            for (int i = 0; i < Goons.Length; i++)
            {
                if (Mathf.Abs(a.Goons[i].X - b.Goons[i].X) < 1f) Goons[i].X = Mathf.Lerp(a.Goons[i].X, b.Goons[i].X, t);
                if (a.Goons[i].Doing == b.Goons[i].Doing) Goons[i].Since = Watch(a.Goons[i].Since, b.Goons[i].Since, t);
            }
        }

        /// <summary>In between two readings of a stopwatch, unless it was started again.</summary>
        static float Watch(float a, float b, float t) => b < a ? b : Mathf.Lerp(a, b, t);
    }

    /// <summary>Joiner: when the host's word puts somebody elsewhere, they glide there.</summary>
    public sealed class LairSlips : IPicture<LairSim>
    {
        /// <summary>From this far on it was a fall, a shark or another henchman.</summary>
        const float Far = 2f;
        readonly LairState at = new LairState();
        readonly Slip[] goons = new Slip[Rules.Goons];
        Slip hero;

        Vector3 Hero => new Vector3(at.Hero.X, at.Height, 0f);
        Vector3 Goon(int i) => new Vector3(at.Goons[i].X, at.Goons[i].Floor * Plan.Pitch, 0f);

        public void Mark(LairSim before, LairSim now, float blend)
        {
            at.Between(before, now, blend, 0, 1f);
            hero.Mark(Hero);
            for (int i = 0; i < goons.Length; i++) goons[i].Mark(Goon(i));
        }

        public void Settle(LairSim before, LairSim now, float blend)
        {
            at.Between(before, now, blend, 0, 1f);
            hero.Settle(Hero, Far);
            for (int i = 0; i < goons.Length; i++) goons[i].Settle(Goon(i), Far);
        }

        public void Fade(float left)
        {
            hero.Fade(left);
            for (int i = 0; i < goons.Length; i++) goons[i].Fade(left);
        }

        public void Move(LairState s)
        {
            s.Hero.X += hero.By.x;
            if (s.Hero.Doing != Doing.Falling) s.Hero.Y = Mathf.Max(0f, s.Hero.Y + hero.By.y); // nobody sinks into the floor
            for (int i = 0; i < goons.Length; i++) s.Goons[i].X += goons[i].By.x;
        }
    }
}
