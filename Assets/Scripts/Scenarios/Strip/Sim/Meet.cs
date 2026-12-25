using System.Collections.Generic;
using Hockey.Sim;
using UnityEngine;

namespace Strip.Sim
{
    public enum Happening
    {
        /// <summary>A new run: both cars are back behind the line.</summary>
        Run,
        /// <summary>What: how many ambers are lit.</summary>
        Amber, Green,
        /// <summary>By Who: left the line (What: a Start), a red light, changed gear (What: a Grade), over the line.</summary>
        Launch, Foul, Shift, Finish,
        /// <summary>Who has won this run (Meet.Nobody: a dead heat), and the last one of the match.</summary>
        Won, Match,
    }

    public struct Moment
    {
        public Happening Kind;
        public int Who, What;
    }

    /// <summary>What is left of a run once it's over: a line on the time slip.</summary>
    public struct Slip
    {
        /// <summary>Seconds and metres per second. Elapsed is 0 for whoever didn't make it to the end.</summary>
        public float Reaction, Sixty, Elapsed, Trap;
        public int Shifts, Perfects, Fouls, Blown;
        /// <summary>Seconds from green to the finish. This is what decides the run.</summary>
        public float Total => Reaction + Elapsed;

        public static Slip Of(in Car c) => new Slip
        {
            Reaction = Mathf.Max(0f, c.Gone), Sixty = c.AtSixty >= 0f ? c.AtSixty - c.Gone : 0f, Elapsed = c.Made ? c.Elapsed : 0f, Trap = c.Trap,
            Shifts = c.Shifts, Perfects = c.Perfects, Fouls = c.Fouls, Blown = c.Blown,
        };

        public void Sync(Tape t)
        {
            t.Do(ref Reaction); t.Do(ref Sixty); t.Do(ref Elapsed); t.Do(ref Trap);
            t.Do(ref Shifts); t.Do(ref Perfects); t.Do(ref Fouls); t.Do(ref Blown);
        }
        public const int Size = 8;
    }

    /// <summary>
    /// Two cars, and as many runs as it takes. The host's copy decides who has won each: whoever is over the line first, counted
    /// from green on their own clock. It never goes by when word of it arrived.
    /// </summary>
    public sealed class Meet
    {
        public int Seed, Run;
        /// <summary>Steps since this run began, by the host's clock.</summary>
        public int Tick;
        public readonly Car[] Cars = { Car.Fresh(), Car.Fresh() };
        public readonly int[] Wins = new int[2];
        public readonly Slip[] Slips = new Slip[2];
        /// <summary>Who has won this run, Nobody, or -1: still going. And seconds since that was known, and since the slip came out (-1: not yet).</summary>
        public int Winner = -1;
        public float Since, Shown = -1f;
        /// <summary>Who has won it all, Nobody, or -1: still going.</summary>
        public int Champion = -1;

        public const int Nobody = 2;

        public Meet(int seed) { Seed = seed; }

        /// <summary>Seconds from the start of this run until it's green.</summary>
        public float Green => Rules.GreenAt(Seed, Run);
        public float Clock => Tick * Rules.Dt;

        /// <summary>One step of the match itself, once the cars have made theirs. online: Player 2's car is as old as their last message. Returns true when a new run begins.</summary>
        public bool Judge(bool online)
        {
            Tick++;
            const float dt = Rules.Dt;
            if (Winner < 0)
            {
                Winner = Decide(online);
                if (Winner < 0) return false;
                Since = 0f;
                if (Winner != Nobody) Wins[Winner]++;
                if (Winner != Nobody && Wins[Winner] >= Rules.ToWin) Champion = Winner;
                else if (Run >= Rules.MostRuns - 1) Champion = Wins[0] > Wins[1] ? 0 : Wins[1] > Wins[0] ? 1 : Nobody;
            }
            Since += dt;
            if (Shown < 0f)
            {
                if (Cars[0].Done && Cars[1].Done || Since > Rules.Coast) Shown = 0f;
                else return false;
            }
            // The slower car may still roll over the line: its time belongs on the slip.
            for (int i = 0; i < 2; i++) Slips[i] = Slip.Of(Cars[i]);
            Shown += dt;
            if (Shown < Rules.SlipTime || Champion >= 0) return false;
            Run++; Tick = 0; Winner = -1; Since = 0f; Shown = -1f;
            Cars[0] = Car.Fresh(); Cars[1] = Car.Fresh();
            return true;
        }

        int Decide(bool online)
        {
            ref var a = ref Cars[0]; ref var b = ref Cars[1];
            if (!a.Done && !b.Done) return -1;
            if (a.Done && b.Done) return a.Finish < b.Finish ? 0 : a.Finish > b.Finish ? 1 : Nobody;
            int first = a.Done ? 0 : 1;
            // The other one may have been faster: here we only know where it was a moment ago.
            float other = Cars[1 - first].Clock - Green;
            if (other >= Cars[first].Finish) return first;
            return online && Clock - Green > Cars[first].Finish + Rules.Patience ? first : -1;
        }

        /// <summary>Everything but the cars.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref Seed); t.Do(ref Run); t.Do(ref Tick);
            t.Do(ref Wins[0]); t.Do(ref Wins[1]); t.Do(ref Winner); t.Do(ref Since); t.Do(ref Shown); t.Do(ref Champion);
            Slips[0].Sync(t); Slips[1].Sync(t);
        }
        public const int Size = 9 + 2 * Slip.Size;
    }

    /// <summary>Works out what happened by comparing a car with how it was: so it's the same for a car here and one that came over the network.</summary>
    public sealed class Watcher
    {
        readonly Car[] was = { Car.Fresh(), Car.Fresh() };
        int run = -1, winner = -1, lights;

        public void Look(Meet m, int who, List<Moment> into)
        {
            ref var c = ref m.Cars[who]; ref var w = ref was[who];
            if (c.Moving && !w.Moving) into.Add(new Moment { Kind = Happening.Launch, Who = who, What = (int)c.Launch });
            if (c.Fouls > w.Fouls) into.Add(new Moment { Kind = Happening.Foul, Who = who });
            if (c.Shifts > w.Shifts) into.Add(new Moment { Kind = Happening.Shift, Who = who, What = (int)c.Last });
            if (c.Done && !w.Done) into.Add(new Moment { Kind = Happening.Finish, Who = who, What = c.Made ? 1 : 0 });
            w = c;
        }

        /// <summary>clock: seconds into the run, for the lights.</summary>
        public void Look(Meet m, float clock, List<Moment> into)
        {
            if (m.Run != run)
            {
                run = m.Run; winner = -1; lights = clock < m.Green ? 0 : Rules.Ambers + 1;
                was[0] = m.Cars[0]; was[1] = m.Cars[1];
                into.Add(new Moment { Kind = Happening.Run, What = run });
            }
            int lit = Lights(m, clock);
            while (lights < lit) { lights++; into.Add(new Moment { Kind = lights > Rules.Ambers ? Happening.Green : Happening.Amber, What = lights }); }
            if (m.Winner != winner)
            {
                winner = m.Winner;
                if (winner >= 0) into.Add(new Moment { Kind = m.Champion >= 0 ? Happening.Match : Happening.Won, Who = winner });
            }
        }

        /// <summary>0: none yet. 1 to 3: ambers. 4: green.</summary>
        public static int Lights(Meet m, float clock) => Mathf.Clamp(Mathf.FloorToInt((clock - m.Green) / Rules.AmberGap + Rules.Ambers + 1), 0, Rules.Ambers + 1);
    }
}
