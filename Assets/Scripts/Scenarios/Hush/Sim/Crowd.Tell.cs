using System.Collections.Generic;
using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// What people make of shots. A silenced one is only noticed right beside it: once makes them curious, twice suspicious, and
    /// after the third they fetch a guard and show them where it was. Whoever isn't there any more isn't found.
    /// </summary>
    public sealed partial class Crowd
    {
        /// <summary>Somebody on their way to a guard, or back with one.</summary>
        sealed class Case
        {
            public Person Witness, Guard;
            public int Who;
            public Vector2 Spot;
            public Tell Tell;
            /// <summary>Seconds until they have told it, or give up looking; and until they think again about where to walk.</summary>
            public float Left, Think;
            /// <summary>Seconds since the guard knows.</summary>
            public float Knows;
            public bool Talking;
        }

        readonly List<Case> cases = new List<Case>();

        Mind Of(Person p) => minds[System.Array.IndexOf(All, p)];

        /// <summary>Whether somebody would notice a shot by that player from where both of them are.</summary>
        public bool Would(Person p, int who)
        {
            var at = sim.Seats[who].At;
            float d = (p.At - at).magnitude; int k = p.Suspicion;
            if (p.Away || p.Mood >= Mood.Telling || d > (p.Sighted(who) ? Rules.ShotSeen + Rules.MoreSeen * k : Rules.ShotNear + Rules.MoreNear * k)) return false;
            return Station.Sight(p.At, at);
        }

        /// <summary>A shot by that player: those right beside them notice.</summary>
        public void Hear(int who)
        {
            var at = sim.Seats[who].At;
            int most = 0;
            Person teller = null;
            for (int i = 0; i < All.Length; i++)
            {
                var p = All[i];
                if (!Would(p, who)) continue;
                var m = minds[i];
                int n = p.Noticed[who] = Mathf.Min(Rules.Enough, p.Noticed[who] + 1);
                most = Mathf.Max(most, n);
                p.Mood = Mood.Curious;
                m.Spot = at; m.MoodLeft = (0.8f + 0.9f * n) * Roll(0.8f, 1.2f); m.Calm = Rules.CalmTime; m.Glance = 0f;
                // One goes. A guard who has seen enough needs nobody, and anybody would rather go than get up from a bench.
                if (n >= Rules.Enough && (teller == null || Rank(p) > Rank(teller))) teller = p;
            }
            if (most > 0) sim.Say(Happening.Noticed, who, most, Geo.Up(at, 1.8f));
            if (teller != null) Tells(teller, who, at);
        }

        static int Rank(Person p) => p.Police ? 2 : p.Sits ? 0 : 1;

        void Tells(Person p, int who, Vector2 spot)
        {
            foreach (var o in cases) if (o.Who == who && (o.Spot - spot).magnitude < Rules.Area) { o.Spot = spot; return; } // somebody is on it already: they'll hear where
            var c = new Case { Witness = p, Guard = p.Police ? p : Nearest(p.At), Who = who, Spot = spot, Tell = p.Police ? Tell.Bringing : Tell.Fetching };
            if (c.Guard == null) { p.Noticed[who] = Rules.Enough - 1; return; } // all of them are busy
            cases.Add(c);
            p.Sits = false;
            Set(p, spot);
            sim.Say(Happening.Telling, who, (int)c.Tell, Geo.Up(p.At, 1.8f));
        }

        void Set(Person p, Vector2 spot)
        {
            var m = Of(p);
            p.Mood = Mood.Telling; m.Spot = spot; m.Leaving = false; m.Way.Clear();
        }

        Person Nearest(Vector2 at)
        {
            Person best = null;
            foreach (var p in All) if (p.Police && !p.Away && p.Mood < Mood.Telling && (best == null || (p.At - at).sqrMagnitude < (best.At - at).sqrMagnitude)) best = p;
            return best;
        }

        /// <summary>One step of everybody who is telling on somebody.</summary>
        void Report(float dt)
        {
            for (int i = cases.Count - 1; i >= 0; i--)
            {
                var c = cases[i];
                bool there = !c.Witness.Away && c.Witness.Mood == Mood.Telling;
                if (c.Tell == Tell.Fetching && !there) { End(c); continue; } // shot, or scared off: nobody hears of it
                if (c.Tell > Tell.Fetching && (c.Guard.Away || c.Guard.Mood != Mood.Telling)) { End(c); continue; }
                c.Think -= dt;
                if (c.Tell >= Tell.Bringing) c.Knows += dt;
                switch (c.Tell)
                {
                    case Tell.Fetching:
                        float far = (c.Guard.At - c.Witness.At).magnitude;
                        if (c.Talking)
                        {
                            c.Left -= dt;
                            if (c.Left > 0f) break;
                            c.Tell = Tell.Bringing; c.Think = 0f;
                            Of(c.Guard).Spot = Of(c.Witness).Spot = c.Spot;
                            c.Guard.Noticed[c.Who] = Rules.Enough;
                            sim.Say(Happening.Telling, c.Who, (int)c.Tell, Geo.Up(c.Guard.At, 1.8f));
                        }
                        else if (far < 1.3f && Station.Sight(c.Witness.At, c.Guard.At) && c.Guard.Mood < Mood.Telling)
                        {
                            c.Talking = true; c.Left = Rules.TellTime;
                            Set(c.Guard, c.Witness.At); Set(c.Witness, c.Guard.At);
                        }
                        else if (c.Think <= 0f)
                        {
                            c.Think = 0.5f;
                            if (c.Guard.Away || c.Guard.Mood >= Mood.Telling) { var other = Nearest(c.Witness.At); if (other == null) break; c.Guard = other; } // somebody else got to them first
                            Station.Path(c.Witness.At, c.Guard.At, Of(c.Witness).Way);
                        }
                        break;
                    case Tell.Bringing:
                        if ((c.Guard.At - c.Spot).magnitude < 1.6f)
                        {
                            c.Tell = Tell.Searching; c.Left = Rules.SearchTime; c.Think = 0.8f;
                            Of(c.Guard).Way.Clear(); if (there) Of(c.Witness).Way.Clear();
                            sim.Say(Happening.Telling, c.Who, (int)c.Tell, Geo.Up(c.Guard.At, 1.8f));
                        }
                        else if (c.Think <= 0f)
                        {
                            c.Think = 1f;
                            Of(c.Guard).Spot = c.Spot; Station.Path(c.Guard.At, c.Spot, Of(c.Guard).Way);
                            if (there && c.Witness != c.Guard) { Of(c.Witness).Spot = c.Spot; Station.Path(c.Witness.At, c.Spot + Geo.RightOf(Geo.YawOf(c.Spot - c.Guard.At)) * 0.9f, Of(c.Witness).Way); }
                        }
                        break;
                    case Tell.Searching:
                        c.Left -= dt;
                        if (c.Left <= 0f) { sim.Say(Happening.GivenUp, c.Who, 0, Geo.Up(c.Guard.At, 1.8f)); End(c); break; }
                        if (c.Think > 0f) break;
                        c.Think = Roll(1f, 1.6f);
                        var by = Station.Settle(c.Spot + Geo.Heading(Roll(0f, 360f)) * Roll(1f, 2.6f));
                        Of(c.Guard).Spot = by + (by - c.Guard.At); // on past it
                        Station.Path(c.Guard.At, by, Of(c.Guard).Way);
                        break;
                }
            }
            for (int k = 0; k < 2; k++)
            {
                var s = sim.Seats[k];
                s.Tell = Tell.None;
                foreach (var c in cases) if (c.Who == k && c.Tell > s.Tell) { s.Tell = c.Tell; s.Spot = c.Spot; }
            }
        }

        /// <summary>It's over: everybody who had enough goes back to being a little curious.</summary>
        void End(Case c)
        {
            cases.Remove(c);
            foreach (var p in new[] { c.Witness, c.Guard })
            {
                if (p.Mood != Mood.Telling || p == c.Guard && c.Tell == Tell.Fetching && !c.Talking) continue;
                p.Mood = Mood.Calm;
                Of(p).Stay = Roll(0.5f, 2f); Of(p).Way.Clear();
            }
            foreach (var p in All) if (p.Noticed[c.Who] > 1 && (p == c.Witness || p == c.Guard || (p.At - c.Spot).magnitude < Rules.Area)) p.Noticed[c.Who] = 1;
        }

        /// <summary>Whether a guard who has been told about that player is near where it was, and sees them there.</summary>
        public bool Finds(int who)
        {
            var at = sim.Seats[who].At;
            foreach (var c in cases)
                if (c.Who == who && c.Knows > Rules.GuardWait && (at - c.Spot).magnitude < Rules.Area && (c.Guard.At - c.Spot).magnitude < Rules.Area && (at - c.Guard.At).magnitude < Rules.GuardFar && Station.Sight(c.Guard.At, at)) return true;
            return false;
        }
    }
}
