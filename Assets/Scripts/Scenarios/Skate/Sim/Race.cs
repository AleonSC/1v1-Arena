using System.Collections.Generic;
using Hockey.Sim;
using UnityEngine;

namespace Skate.Sim
{
    /// <summary>What a player does in a step. Left and Right: that foot pushes off now.</summary>
    public struct Pad { public float Steer; public bool Left, Right; }

    public enum Grade { None, Start, Perfect, Good, Soon, Late, Wrong }

    public enum Happening { Push, Wrong, Crack, Bump, Snow, Finish, Burst }

    /// <summary>Something that just happened, for the picture and the sound.</summary>
    public struct Moment
    {
        public Happening Kind;
        public int Who;
        /// <summary>Push: the Grade. Crack: which patch.</summary>
        public int What;
        /// <summary>How far along and across. Push: Foot is 0 for the left one.</summary>
        public Vector2 At;
        public int Foot;
    }

    public struct Skater
    {
        /// <summary>How far along the canal and how far right of its middle, how fast, and how fast sideways.</summary>
        public float S, X, V, Side;
        public float Steer;
        /// <summary>The foot that pushed last (0 left, 1 right, -1 neither: any foot may begin), how long ago, and how long to wait for the next.</summary>
        public int Foot;
        public float Since, Beat;
        /// <summary>Perfect pushes in a row, up to Rules.MostFlow; and how many pushes there have been.</summary>
        public int Flow, Pushes;
        public Grade Last;
        /// <summary>Time left before they have their feet under them again, how long that was, and before anything else can go wrong.</summary>
        public float Wobble, WobbleOf, Safe, Shoved;
        /// <summary>How well the last push holds the bend, and how sheltered it is behind the rival. 0 to 1.</summary>
        public float Hold, Shelter;
        /// <summary>A push that waits for the other foot: 1 the left one, 2 the right one, 0 none; and for how long it has. See Race.Push.</summary>
        public int Held;
        public float HeldFor;
        /// <summary>Since a burst: how much longer they sprint and then catch their breath.</summary>
        public float Burst;
        public bool InSnow;
        /// <summary>When they crossed the line, or -1.</summary>
        public float Finished;

        /// <summary>How far through the glide: 1 is right on the beat.</summary>
        public float Glide => Beat > 0f ? Since / Beat : 0f;
        public bool Done => Finished >= 0f;
        /// <summary>The streak is full: both feet at once will spend it.</summary>
        public bool Sprints => Burst > Rules.Breath;
        public bool Ready => Flow >= Rules.MostFlow && Burst <= 0f && !Done;
    }

    /// <summary>
    /// The race itself: no scene objects, 120 steps a second, and the same outcome on every machine for the same moves.
    ///
    /// Speed comes from pushing off with one foot and then the other. Every push starts a glide with a beat of its own, set by how
    /// fast you are and whether the canal bends; the nearer to it the next push comes, the more it is worth. A push is worth as
    /// much as the glide before it was long, so clicking faster gains nothing.
    ///
    /// Whoever has a full streak can spend it: both feet at once, and they sprint for a moment.
    /// </summary>
    public sealed class Race
    {
        public readonly Skater[] S = new Skater[2];
        public Course Course { get; private set; }
        public Course.Patch[] Ice;
        public readonly List<Moment> Events = new List<Moment>();
        /// <summary>A bit for each patch that has been broken.</summary>
        public int Broken;
        public int Tick, Seed;
        public int Winner = -1;

        public float Time => Tick * Rules.Dt;

        public Race(int seed)
        {
            Take(seed);
            for (int i = 0; i < 2; i++) S[i] = new Skater { X = i == 0 ? -1.3f : 1.3f, Foot = -1, Beat = Rules.SlowBeat, Finished = -1f };
        }

        void Take(int seed) { Seed = seed; Course = Course.Of(seed); Ice = Course.Lay(seed); }

        public float BeatFor(float speed, float s) =>
            Mathf.Lerp(Rules.SlowBeat, Rules.FastBeat, speed / Rules.Top) * (1f - Rules.BendBeat * Course.Bent(s));

        void Say(Happening kind, int who, int what = 0, int foot = 0) => Events.Add(new Moment { Kind = kind, Who = who, What = what, Foot = foot, At = new Vector2(S[who].S, S[who].X) });

        // ---------------------------------------------------------------- the rhythm

        /// <summary>A foot pushes off. ago: how long ago it really was, for one that took its time to get here (see Host).</summary>
        public void Push(int who, int foot, float ago = 0f)
        {
            ref var s = ref S[who];
            if (s.Done || s.Wobble > 0.1f) return;
            if (s.Ready)
            {
                if (s.Held == foot + 1) return; // it is waiting already
                // Both at once is a burst. The other foot may have pushed already, well enough to count, or be waiting (see below).
                float apart = s.Held != 0 ? Mathf.Abs(s.HeldFor - ago) : s.Foot >= 0 && s.Foot != foot ? Mathf.Abs(s.Since - ago) : 9f;
                if (apart <= Rules.Together) { Sprint(who, ago); return; }
                // One that would be a slip may be half of a burst: it waits for the other foot, and is judged later by when it was made.
                if (s.Held == 0 && s.Foot >= 0 && Slips(s, foot, ago)) { s.Held = foot + 1; s.HeldFor = ago; return; }
            }
            Judge(who, foot, ago);
        }

        static bool Slips(in Skater s, int foot, float ago) => foot == s.Foot || Mathf.Abs(Mathf.Max(0f, s.Since - ago) - s.Beat) > Rules.Good;

        void Sprint(int who, float ago)
        {
            ref var s = ref S[who];
            // Whichever foot was next has pushed, and the other one's turn comes a beat from now.
            if (s.Held != 0) { s.Foot = s.Foot < 0 ? s.Held - 1 : 1 - s.Foot; s.Pushes++; }
            s.Held = 0; s.HeldFor = 0f;
            s.Since = ago; s.Last = Grade.Perfect; s.Hold = 1f;
            s.Flow = 0;
            s.Burst = Rules.BurstTime + Rules.Breath;
            s.Beat = BeatFor(s.V, s.S);
            Say(Happening.Burst, who, 0, s.Foot);
        }

        /// <summary>What a push of one foot is worth.</summary>
        void Judge(int who, int foot, float ago)
        {
            ref var s = ref S[who];
            float since = Mathf.Max(0f, s.Since - ago), off = since - s.Beat, worth;
            Grade grade;
            if (s.Foot < 0 || since > s.Beat * Rules.Forget) { grade = Grade.Start; worth = Rules.StartWorth; }
            else if (foot == s.Foot)
            {
                if (since < 0.09f) return; // a worn-out button that clicks twice
                s.V *= Rules.WrongKeeps;
                s.Flow = 0; s.Foot = -1; s.Since = 0f; s.Hold = 0f; s.Burst = 0f; s.Last = Grade.Wrong;
                s.Wobble = s.WobbleOf = Rules.WrongTime;
                Say(Happening.Wrong, who, (int)Grade.Wrong, foot);
                return;
            }
            else if (Mathf.Abs(off) <= Rules.Perfect) { grade = Grade.Perfect; worth = 1f; }
            else if (Mathf.Abs(off) <= Rules.Good) { grade = Grade.Good; worth = Rules.GoodWorth; }
            else if (off < 0f) { grade = Grade.Soon; worth = Rules.SoonWorth * since / s.Beat; }
            else { grade = Grade.Late; worth = Rules.LateWorth; }

            if (grade == Grade.Perfect) { if (s.Burst <= 0f) s.Flow = Mathf.Min(s.Flow + 1, Rules.MostFlow); }
            else if (grade == Grade.Soon || grade == Grade.Late) s.Flow = Mathf.Max(0, s.Flow - Rules.SlipCosts);
            float behind = S[1 - who].S - s.S - Rules.ChaseFrom, drive = Rules.Drive * (1f + Rules.FlowWorth * s.Flow + Mathf.Clamp(behind * Rules.ChaseEach, 0f, Rules.ChaseMost));
            s.V += drive * worth * (grade == Grade.Start ? Rules.SlowBeat : Mathf.Min(since, s.Beat));
            s.Foot = foot; s.Since = ago; s.Last = grade; s.Pushes++;
            s.Hold = Mathf.Clamp01(worth);
            s.Beat = BeatFor(s.V, s.S);
            Say(Happening.Push, who, (int)grade, foot);
        }

        // ---------------------------------------------------------------- a step

        public void Step(Pad one, Pad two)
        {
            Events.Clear();
            Tick++;
            Move(0, one);
            Move(1, two);
            Meet();
            for (int i = 0; i < 2; i++) { Tread(i); Line(i); }
        }

        void Move(int who, Pad pad)
        {
            ref var s = ref S[who];
            s.Since += Rules.Dt;
            s.Wobble = Mathf.Max(0f, s.Wobble - Rules.Dt);
            s.Safe = Mathf.Max(0f, s.Safe - Rules.Dt);
            s.Shoved = Mathf.Max(0f, s.Shoved - Rules.Dt);
            s.Burst = Mathf.Max(0f, s.Burst - Rules.Dt);
            if (s.Held != 0) s.HeldFor += Rules.Dt;
            if (pad.Left) Push(who, 0);
            if (pad.Right) Push(who, 1);
            if (s.Held != 0 && s.HeldFor > Rules.Together)
            {
                // The other foot didn't come: it was a slip after all.
                int foot = s.Held - 1;
                float ago = s.HeldFor;
                s.Held = 0; s.HeldFor = 0f;
                if (!s.Done && s.Wobble <= 0.1f) Judge(who, foot, ago);
            }
            s.Steer = s.Done ? 0f : Mathf.Clamp(pad.Steer, -1f, 1f);

            // Behind the rival.
            ref var o = ref S[1 - who];
            float gap = o.S - s.S, aside = Mathf.Abs(o.X - s.X);
            float calm = gap > 0.6f && !o.Done ? Mathf.Clamp01((Rules.ShelterFar - gap) / 3f) * Mathf.Clamp01((Rules.ShelterWide - aside) / 0.3f) : 0f;
            s.Shelter = Mathf.MoveTowards(s.Shelter, calm, Rules.Dt * 3f);

            float wind = Rules.Wind * (1f - Rules.Shelter * s.Shelter);
            s.V -= (Rules.Scrape + wind * s.V * s.V) * Rules.Dt;
            if (s.Sprints && !s.Done && s.Wobble <= 0f) s.V += Rules.BurstDrive * Rules.Dt;
            if (s.Done) s.V -= (1.2f + Mathf.Max(0f, s.S - Course.Length - Course.RunOut * 0.5f) * 0.3f) * Rules.Dt;

            // Across the ice. A bend throws you out, unless your last push holds it.
            float bend = Course.Bend(s.S), able = s.Wobble > 0f ? 0.35f : 1f;
            float want = s.Steer * Mathf.Lerp(Rules.SteerSlow, Rules.SteerFast, s.V / 12f) * Mathf.Clamp01(s.V / 2f) * able - bend * s.V * s.V * Rules.Throw * (1f - (s.Sprints ? Rules.BurstHeld : Rules.Held) * s.Hold);
            s.Hold = Mathf.MoveTowards(s.Hold, 0f, Rules.Dt * 1.1f);
            s.Side += (want - s.Side) * (1f - Mathf.Exp(-Rules.SteerGrip * (s.Shoved > 0f ? 0.35f : 1f) * Rules.Dt));
            s.X += s.Side * Rules.Dt;

            const float edge = Rules.Half - Rules.Body;
            bool snow = Mathf.Abs(s.X) > edge;
            if (snow)
            {
                s.X = Mathf.Sign(s.X) * edge;
                if (s.Side * s.X > 0f) s.Side = 0f;
                if (s.V > 5f) s.V = Mathf.Max(5f, s.V - Rules.Snow * Rules.Dt);
                if (!s.InSnow && s.V > 3f) Say(Happening.Snow, who);
            }
            else snow = s.InSnow && Mathf.Abs(s.X) > edge - 0.12f;
            s.InSnow = snow;
            s.V = Mathf.Max(0f, s.V);
            s.S = Mathf.Min(s.S + s.V / (1f - bend * s.X) * Rules.Dt, Course.Length + Course.RunOut - 6f);
        }

        /// <summary>The two of them, when they come too close.</summary>
        void Meet()
        {
            float along = S[1].S - S[0].S, across = S[1].X - S[0].X;
            float far = Mathf.Abs(along), aside = Mathf.Abs(across);
            if (far < Rules.TouchLong && aside < Rules.TouchWide)
            {
                float way = across >= 0f ? 1f : -1f, room = (Rules.TouchWide - aside) / 2f;
                S[0].X -= way * room; S[1].X += way * room;
                float push0 = S[0].Side * way, push1 = -S[1].Side * way; // how hard each comes at the other
                if (push0 + push1 > 0.4f && S[0].Shoved <= 0f && S[1].Shoved <= 0f)
                {
                    int by = push0 >= push1 ? 0 : 1;
                    float into = by == 0 ? way : -way;
                    ref var a = ref S[by];
                    ref var b = ref S[1 - by];
                    b.Side = into * Rules.Shove; a.Side = -into * Rules.Shove * 0.25f;
                    b.V *= 0.97f;
                    b.Flow = Mathf.Max(0, b.Flow - 2);
                    a.Shoved = b.Shoved = Rules.ShoveAgain;
                    Say(Happening.Bump, by);
                }
                else if (push0 + push1 > 0f) { float both = (S[0].Side + S[1].Side) / 2f; S[0].Side = S[1].Side = both; }
            }
            else if (far < Rules.QueueLong && aside < Rules.QueueWide)
            {
                // Right behind: no faster than whoever is in front.
                int back = along > 0f ? 0 : 1;
                if (S[back].V > S[1 - back].V) S[back].V = Mathf.Lerp(S[back].V, S[1 - back].V, 1f - Mathf.Exp(-10f * Rules.Dt));
            }
        }

        void Tread(int who)
        {
            ref var s = ref S[who];
            if (s.Safe > 0f || s.Done) return;
            for (int i = 0; i < Ice.Length; i++)
            {
                if (!Course.On(Ice[i], s.S, s.X)) continue;
                Broken |= 1 << i;
                s.V *= Rules.CrackKeeps;
                s.Flow = 0; s.Foot = -1; s.Since = 0f; s.Hold = 0f; s.Burst = 0f; s.Held = 0; s.HeldFor = 0f;
                s.Wobble = s.WobbleOf = Rules.CrackTime;
                s.Safe = Rules.SafeTime;
                Say(Happening.Crack, who, i);
                return;
            }
        }

        void Line(int who)
        {
            ref var s = ref S[who];
            if (s.Done || s.S < Course.Length) return;
            // To a fraction of a step, so that a blade's length decides.
            s.Finished = Time - (s.S - Course.Length) / Mathf.Max(s.V, 0.1f);
            Say(Happening.Finish, who);
            if (Winner < 0 || s.Finished < S[Winner].Finished && Time - S[Winner].Finished < Rules.Dt * 1.5f) Winner = who;
        }

        /// <summary>Who is in front, or -1.</summary>
        public int Leader => S[0].S == S[1].S ? -1 : S[0].S > S[1].S ? 0 : 1;

        // ---------------------------------------------------------------- as numbers

        const int Each = 23;
        public const int Size = 4 + Each * 2;

        /// <summary>Writes all of it to a tape, or reads it back.</summary>
        public void Sync(Tape t)
        {
            int seed = Seed;
            t.Do(ref Tick); t.Do(ref seed); t.Do(ref Broken); t.Do(ref Winner);
            if (seed != Seed) Take(seed);
            for (int i = 0; i < 2; i++)
            {
                ref var s = ref S[i];
                t.Do(ref s.S); t.Do(ref s.X); t.Do(ref s.V); t.Do(ref s.Side); t.Do(ref s.Steer);
                t.Do(ref s.Foot); t.Do(ref s.Since); t.Do(ref s.Beat); t.Do(ref s.Flow); t.Do(ref s.Pushes); t.Do(ref s.Last);
                t.Do(ref s.Wobble); t.Do(ref s.WobbleOf); t.Do(ref s.Safe); t.Do(ref s.Shoved); t.Do(ref s.Hold); t.Do(ref s.Shelter); t.Do(ref s.InSnow); t.Do(ref s.Finished);
                t.Do(ref s.Held); t.Do(ref s.HeldFor); t.Do(ref s.Burst);
                t.At++;
            }
        }
    }
}
