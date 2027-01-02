using Hockey.Sim;
using UnityEngine;

namespace Strip.Sim
{
    /// <summary>What a driver holds down: the pedal, and which way they push the lever. What counts is when that begins.</summary>
    public struct Pad { public bool Gas, Up, Down; }

    /// <summary>How well something was timed.</summary>
    public enum Grade
    {
        None, Perfect, Good,
        /// <summary>A tap that never came, and one with nothing there to hit.</summary>
        Missed, Stray,
        /// <summary>A shift long after its beat, and one long before it, which doesn't go in.</summary>
        Late, Early,
    }

    /// <summary>
    /// One car on its own run. Nothing in it depends on the other car, so each player's machine works out its own, on its own
    /// clock, and a slow connection can't cost anybody a beat.
    /// </summary>
    public struct Car
    {
        /// <summary>Steps since this run began.</summary>
        public int Tick;
        /// <summary>Metres from the line to the front wheels, metres per second, and revs per minute.</summary>
        public float S, V, Revs;
        /// <summary>0 is neutral. Since: seconds in this gear.</summary>
        public int Gear;
        public float Since;
        /// <summary>0 to 1: how well the engine is fed. See Rules.</summary>
        public float Groove;
        /// <summary>Seconds left: without power, with a bit more, and with the limiter holding it back.</summary>
        public float Dead, Push, Cut;
        /// <summary>1 when the pedal was hit, and gone a moment later.</summary>
        public float Blip;
        /// <summary>The next tap in the chart that nobody has judged yet.</summary>
        public int Note;
        bool gas, up, down;

        // What the view and the time slip go by. Counts go up by one each time.
        /// <summary>Every tap that was judged, missed ones too; gears that went in; and those that didn't.</summary>
        public int Tapped, Shifted, Ground, Fouls;
        public Grade LastTap, LastShift;
        /// <summary>How many in a row, the most in a row, how many hit in all, and out of how many.</summary>
        public int Streak, Best, Hits, Chances, Perfects;
        /// <summary>Seconds the last press was off its beat; below 0 it was early.</summary>
        public float Off;
        /// <summary>Seconds after green, or -1: gone, over the line; and the speed there.</summary>
        public float Gone, Finish, Trap;

        public static Car Fresh() => new Car { S = Rules.RollFrom, Revs = Rules.Idle, Groove = Rules.GrooveAtStart, Gone = -1f, Finish = -1f };

        /// <summary>What Finish is for a car that ran out of time.</summary>
        public const float Never = 999f;
        public bool Done => Finish >= 0f;
        public bool Made => Done && Finish < Never;
        public bool Moving => Gone >= 0f;
        public float Clock => Tick * Rules.Dt;

        /// <summary>The next gear is overdue: nothing left to pull with until it's in.</summary>
        public bool Over(Chart chart) => Moving && !Done && Clock - chart.Green > chart.Due(Gear) + Rules.ShiftGood;

        /// <summary>One step of Rules.Dt.</summary>
        public void Step(Pad pad, Chart chart)
        {
            Tick++;
            const float dt = Rules.Dt;
            float now = Clock - chart.Green; // 0 at green
            if (Done) { After(dt, now); return; }

            Dead = Mathf.Max(0f, Dead - dt); Push = Mathf.Max(0f, Push - dt); Cut = Mathf.Max(0f, Cut - dt);
            Blip *= 1f - 6f * dt; Since += dt;
            bool tap = pad.Gas && !gas, pushed = pad.Up && !up, pulled = pad.Down && !down;
            gas = pad.Gas; up = pad.Up; down = pad.Down;

            while (Note < chart.Taps.Length && now > chart.Taps[Note] + Rules.Good)
            {
                Note++;
                if (now > 0f && !Moving) continue; // still at the line: that's bad enough
                Judge(Grade.Missed);
            }
            if (tap) Tap(chart, now);
            if (Gear < Rules.Gears && (Rules.Row(Gear + 1) > 0 ? pushed : pulled)) Lever(chart, now);
            Turn(chart, now, dt);

            if (!Moving || now < 0f)
            {
                // Up to the line by itself, and there it waits.
                float t = Mathf.Clamp01(Clock / Rules.RollTime), to = Rules.RollFrom * (1f - t * t * (3f - 2f * t));
                V = (to - S) / dt; S = to;
                if (now > chart.End) { Finish = Never; V = 0f; }
                return;
            }
            float before = S;
            V = Mathf.Max(0f, V + (Engine(chart) - Rules.Drag * V * V - Rules.Roll) * dt);
            S += V * dt;
            if (S >= Rules.Length)
            {
                Finish = now - dt * (S - Rules.Length) / Mathf.Max(0.001f, S - before);
                Trap = V;
            }
            else if (now > chart.End) { Finish = Never; Trap = V; }
        }

        /// <summary>Over the line: off the gas, and the parachute does the rest.</summary>
        void After(float dt, float now)
        {
            Push = Cut = Dead = 0f; Blip *= 1f - 6f * dt; Since += dt;
            float chute = Mathf.Clamp01((now - Finish - 0.35f) / 0.5f);
            V = Mathf.Max(0f, V - (2f + Rules.Chute * chute * Mathf.Clamp01(0.25f + V / 45f)) * dt);
            S += V * dt;
            Revs += (Mathf.Lerp(Rules.Idle, Rules.Low, V / 40f) - Revs) * (1f - Mathf.Exp(-2.5f * dt));
        }

        // ---- What the driver does

        void Tap(Chart chart, float now)
        {
            float off = Note < chart.Taps.Length ? now - chart.Taps[Note] : -99f;
            Blip = 1f;
            if (off < -Rules.Good)
            {
                // Nothing there to hit. Before the lights start anyone may play with the pedal.
                if (now < chart.Taps[0] - Rules.Good) return;
                Blip = 0.5f;
                Judge(Grade.Stray);
                return;
            }
            Note++; Off = off;
            Judge(Mathf.Abs(off) <= Rules.Perfect ? Grade.Perfect : Grade.Good);
        }

        void Judge(Grade g)
        {
            Tapped++; LastTap = g;
            if (g != Grade.Stray) Chances++;
            Feel(g == Grade.Perfect ? Rules.TapPerfect : g == Grade.Good ? Rules.TapGood : g == Grade.Missed ? -Rules.TapMissed : -Rules.TapStray, g == Grade.Perfect || g == Grade.Good);
        }

        void Feel(float much, bool hit)
        {
            Groove = Mathf.Clamp01(Groove + much);
            if (hit) { Hits++; Streak++; Best = Mathf.Max(Best, Streak); } else Streak = 0;
        }

        void Lever(Chart chart, float now)
        {
            float off = now - chart.Due(Gear);
            if (Dead > 0f && !Moving || Gear == 0 && Clock < Rules.RollTime) return;
            if (off < -Rules.ShiftGood)
            {
                if (Gear == 0)
                {
                    // Red light.
                    Fouls++; Dead = Rules.Penalty * chart.Beat - now;
                    Feel(-Rules.GearEarly, false);
                    return;
                }
                // Its teeth don't meet yet.
                Ground++; LastShift = Grade.Early;
                Feel(-Rules.GearEarly, false);
                return;
            }
            var g = Mathf.Abs(off) <= Rules.ShiftPerfect ? Grade.Perfect : off <= Rules.ShiftGood ? Grade.Good : Grade.Late;
            if (Gear == 0) Gone = Mathf.Max(0f, now);
            Gear++; Shifted++; Since = 0f; Off = off; LastShift = g; Chances++;
            Feel(g == Grade.Perfect ? Rules.GearPerfect : g == Grade.Good ? Rules.GearGood : -Rules.GearLate, g != Grade.Late);
            if (g == Grade.Perfect) { Perfects++; Push = Rules.BoostTime; } else Dead = Rules.Throw;
        }

        // ---- The engine

        /// <summary>The revs follow the music: slowly at first, then up and up until the beat to change gear on.</summary>
        void Turn(Chart chart, float now, float dt)
        {
            float to;
            if (Gear == 0 || now < 0f) to = Dead > 0f && Fouls > 0 ? 0f : Mathf.Lerp(Rules.Idle, 6200f, Blip);
            else
            {
                float low = Gear == 1 ? Rules.First : Rules.Low, due = chart.Due(Gear);
                if (Gear >= Rules.Gears) to = Mathf.Lerp(low, Rules.Change - 300f, 1f - Mathf.Exp(-Since / 5f)); // nothing left to change into
                else to = now < due ? Rules.Change - (Rules.Change - low) * (1f - Mathf.Exp((now - due) / Rules.Climb)) : Rules.Change + (now - due) * (Rules.Change - Rules.Low) / Rules.Climb;
                to += Blip * 160f;
                if (to >= Rules.Limit) { if (Cut <= 0f && Revs >= Rules.Limit - 40f) Cut = Rules.Cut; to = Rules.Limit; }
                if (Cut > 0f) to = Rules.Limit - 500f;
            }
            Revs += (to - Revs) * (1f - Mathf.Exp(-(to > Revs ? 40f : 24f) * dt));
        }

        /// <summary>How hard it pushes the car.</summary>
        float Engine(Chart chart)
        {
            if (Dead > 0f) return 0f;
            if (Over(chart)) return -Rules.Braking;
            return Rules.Pull[Gear - 1] * Mathf.Lerp(Rules.Flat, 1f, Groove) * (Push > 0f ? 1f + Rules.Boost : 1f);
        }

        /// <summary>Everything in it, in or out.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref Tick); t.Do(ref S); t.Do(ref V); t.Do(ref Revs); t.Do(ref Gear); t.Do(ref Since); t.Do(ref Groove);
            t.Do(ref Dead); t.Do(ref Push); t.Do(ref Cut); t.Do(ref Blip); t.Do(ref Note); t.Do(ref gas); t.Do(ref up); t.Do(ref down);
            t.Do(ref Tapped); t.Do(ref Shifted); t.Do(ref Ground); t.Do(ref Fouls); t.Do(ref LastTap); t.Do(ref LastShift);
            t.Do(ref Streak); t.Do(ref Best); t.Do(ref Hits); t.Do(ref Chances); t.Do(ref Perfects);
            t.Do(ref Off); t.Do(ref Gone); t.Do(ref Finish); t.Do(ref Trap);
        }
        /// <summary>How many numbers that is.</summary>
        public const int Size = 30;
    }
}
