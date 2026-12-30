using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Bull.Sim
{
    /// <summary>What has just happened to whoever rides (Who).</summary>
    public enum Ev
    {
        /// <summary>They get on. N: which try.</summary>
        Mount,
        /// <summary>Off it goes.</summary>
        Go,
        /// <summary>A new call. N: its Kind, and 8 more if there are two at once.</summary>
        Call,
        Good, Perfect, Miss,
        /// <summary>A wrong arrow.</summary>
        Slip,
        /// <summary>The bull goes over to pace N.</summary>
        Pace,
        /// <summary>With this ride they have more seconds than the other one.</summary>
        Lead,
        /// <summary>They are off. At: after how many seconds.</summary>
        Thrown,
        /// <summary>The bull has given up.</summary>
        Tamed,
        /// <summary>All six rides are over. Who: has won.</summary>
        Home,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public float At;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who << 4 | N << 5;
            t.Do(ref all);
            Kind = (Ev)Mathf.Clamp(all & 15, 0, (int)Ev.Home); Who = all >> 4 & 1; N = all >> 5 & 15;
            t.Do(ref At);
        }
    }

    public enum Phase { Mount, Ride, Down, Over }

    /// <summary>
    /// Two riders, one tin bull, three tries each, one after the other. In steps of a sixtieth of a second; nothing here knows about the
    /// screen. In the same try both get the same kinds of calls in the same order, but other keys and arrows: whoever watched has not
    /// seen it all.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        public readonly List<Event> Events = new List<Event>();
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public Phase Phase { get; private set; } = Phase.Mount;
        /// <summary>For how long.</summary>
        public float PhaseT { get; private set; }
        /// <summary>Who rides, or rode last, and which try that is, 0 to 2.</summary>
        public int Rider { get; private set; }
        public int Try { get; private set; }
        /// <summary>Whoever began.</summary>
        public int First { get; private set; }
        /// <summary>How long they have been on it, and what is left of their grip.</summary>
        public float Ride { get; private set; }
        public float Grip { get; private set; } = 1f;
        /// <summary>What the bull asks now, if anything (Call.On), and how long until the next.</summary>
        public Call Call;
        public float Wait { get; private set; }
        /// <summary>How many there have been in this ride.</summary>
        public int Calls { get; private set; }
        public bool Tamed { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        public bool Over => Phase == Phase.Over;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. How the other one does, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        readonly float[] rides = new float[2 * Rules.Tries];
        Stick now, was;
        readonly int seed;
        Dice dice;
        int last = -1, seen, asked;
        bool ahead;

        public Match(int seed)
        {
            this.seed = seed;
            Rider = First = new Dice(seed).Next(2);
            Throw();
            Tell(Ev.Mount, Rider, 0);
        }

        public int Pace => Phase == Phase.Mount ? 0 : Rules.Pace(Ride);
        /// <summary>How long a ride lasted, or lasts so far. -1: it hasn't been yet.</summary>
        public float Seconds(int who, int n) => who == Rider && n == Try && Phase == Phase.Ride ? Rules.Tenths(Ride) : n < Try || n == Try && (Over || who == Rider && Phase == Phase.Down || who == First && Rider != First) ? rides[who * Rules.Tries + n] : -1f;
        public float Total(int who) { float s = 0f; for (int n = 0; n < Rules.Tries; n++) s += Mathf.Max(0f, Seconds(who, n)); return Mathf.Round(s * 10f) / 10f; }
        /// <summary>What the rider holds.</summary>
        public Stick Held => now;

        void Tell(Ev kind, int who, int n = 0, float at = 0f)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        /// <summary>The dice of a ride. What kind of call comes, they don't say: see Ask.</summary>
        void Throw() => dice = new Dice(seed * 57 + Try * 13 + Rider + 11);

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            PhaseT += Rules.Frame;
            was = now; now = Rider == 0 ? a : b;
            switch (Phase)
            {
                case Phase.Mount: if (PhaseT >= Rules.Mount) { To(Phase.Ride); Wait = Rules.First; Tell(Ev.Go, Rider); } break;
                case Phase.Ride: Ridden(Led < 0 || Led == Rider); break;
                case Phase.Down: if (PhaseT >= Rules.Down) Next(); break;
            }
        }

        void To(Phase p) { Phase = p; PhaseT = 0f; }

        /// <summary>sure: this machine knows what the rider does. Otherwise a call stays as it is until the host says how it ended.</summary>
        void Ridden(bool sure)
        {
            const float dt = Rules.Frame;
            int pace = Rules.Pace(Ride);
            Ride += dt;
            float hard = Rules.Hard(Ride);
            if (Rules.Pace(Ride) != pace) Tell(Ev.Pace, Rider, Rules.Pace(Ride));
            pace = Rules.Pace(Ride);
            if (Ride > Rules.TiredFrom) Grip -= Rules.Tired * (1f + 2f * hard) * dt;
            if (!Call.On) { if ((Wait -= dt) <= 0f) Ask(pace, hard); }
            else
            {
                var c = Call;
                int how = c.Play(now, was, out bool slipped);
                if (how == Call.Going) Call = c;
                else if (sure)
                {
                    Tell(how == Call.Missed ? Ev.Miss : how == Call.Perfect ? Ev.Perfect : Ev.Good, Rider, (int)c.Kind);
                    if (how == Call.Missed) Grip -= Rules.Miss[pace]; else if (how == Call.Perfect) Grip += Rules.Perfect;
                    Call = default;
                    Wait = Mathf.Lerp(Rules.GapEasy, Rules.GapHard, hard);
                }
                if (slipped && sure) { Tell(Ev.Slip, Rider); Grip -= Rules.Slip; }
            }
            Grip = Mathf.Clamp01(Grip);
            if (!sure) { Grip = Mathf.Max(Grip, 0.001f); return; }
            if (Try == Rules.Tries - 1 && Rider != First && !ahead && Total(Rider) > Total(1 - Rider)) { ahead = true; Tell(Ev.Lead, Rider); }
            if (Grip > 0f && Ride < Rules.Longest) return;
            Tamed = Grip > 0f;
            float time = Tamed ? Rules.Longest : Rules.Tenths(Ride);
            rides[Rider * Rules.Tries + Try] = time;
            Call = default;
            To(Phase.Down);
            Tell(Tamed ? Ev.Tamed : Ev.Thrown, Rider, Try, time);
        }

        void Ask(int pace, float hard)
        {
            // Whatever is new in this pace comes first, and more often. Never twice the same in a row. It only goes by the try, the pace and
            // how many there have been in it, so that both get the same
            int what;
            if (pace > seen) { seen = pace; asked = 0; }
            var plan = new Dice(seed * 31 + (Try * 4 + pace) * 101 + asked);
            if (asked++ == 0) what = pace * 2 + plan.Next(2);
            else do what = plan.Next(2) == 0 ? pace * 2 + plan.Next(2) : plan.Next(pace * 2 + 2); while (what == last);
            last = what;
            bool two = what == 6;
            var kind = two ? new[] { Kind.Row, Kind.Mash, Kind.Lean, Kind.Spin }[plan.Next(4)] : what == 7 ? Kind.Dont : (Kind)what;
            Call = Call.New(kind, two, hard, dice);
            Calls++;
            Tell(Ev.Call, Rider, (int)kind + (two ? 8 : 0));
        }

        void Next()
        {
            if (Rider != First && Try == Rules.Tries - 1)
            {
                if (Led >= 0) return; // the host says how it ended
                To(Phase.Over);
                float a = Total(0), b = Total(1);
                Winner = Mathf.Abs(a - b) < 0.05f ? -1 : a > b ? 0 : 1;
                Tell(Ev.Home, Mathf.Max(0, Winner));
                return;
            }
            if (Rider != First) Try++;
            Rider = 1 - Rider;
            Ride = 0f; Grip = 1f; Calls = 0; Call = default; Tamed = false; last = -1; seen = asked = 0; now = was = default;
            Throw();
            To(Phase.Mount);
            Tell(Ev.Mount, Rider, Try);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (int)Phase | Rider << 2 | First << 3 | Try << 4 | (Tamed ? 1 : 0) << 6 | (ahead ? 1 : 0) << 7 | Winner + 1 << 8 | last + 1 << 10 | seen << 14;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Phase = (Phase)(all & 3); Rider = all >> 2 & 1; First = all >> 3 & 1; Try = Mathf.Min(all >> 4 & 3, Rules.Tries - 1); Tamed = (all >> 6 & 1) != 0; ahead = (all >> 7 & 1) != 0; Winner = Mathf.Min(all >> 8 & 3, 2) - 1; last = (all >> 10 & 15) - 1; seen = all >> 14 & 3;
            float phase = PhaseT, ride = Ride, grip = Grip, wait = Wait; int calls = Calls | asked << 10;
            t.Do(ref phase); t.Do(ref ride); t.Do(ref grip); t.Do(ref wait); t.Do(ref calls);
            PhaseT = phase; Ride = ride; Grip = grip; Wait = wait; Calls = calls & 1023; asked = calls >> 10;
            Call.Sync(t);
            now.Sync(t); was.Sync(t);
            for (int i = 0; i < rides.Length; i++) t.Do(ref rides[i]);
            dice.Sync(t);
            Moments.Sync(t);
        }
    }
}
