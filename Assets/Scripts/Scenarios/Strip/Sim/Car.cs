using Hockey.Sim;
using UnityEngine;

namespace Strip.Sim
{
    /// <summary>What a driver holds down: the pedal, and which way they push the lever.</summary>
    public struct Pad
    {
        /// <summary>0 to 1.</summary>
        public float Gas;
        public bool Left, Right, Up, Down;
    }

    /// <summary>How well a gear went in.</summary>
    public enum Grade
    {
        None,
        /// <summary>In the green, a bit early, much too early, or once the engine was already on its limiter.</summary>
        Perfect, Good, Early, Late,
        /// <summary>One too high; one lower that the engine could take; and one lower that it couldn't.</summary>
        Skipped, Lower, Blown,
    }

    public enum Start { None, Perfect, Good, Bogged, Spun, Wrong }

    /// <summary>
    /// One car on its own run. Nothing in it depends on the other car, so each player's machine works out its own, on its own
    /// clock, and a slow connection can't cost anybody a tenth.
    /// </summary>
    public struct Car
    {
        /// <summary>Steps since this run began.</summary>
        public int Tick;
        /// <summary>Metres from the line to the front wheels, metres per second, and revs per minute.</summary>
        public float S, V, Revs, Gas;
        /// <summary>0 is neutral. Next: where the lever is on its way to, or 0. Shift: how long it has been.</summary>
        public int Gear, From, Next, Lane, Row;
        public float Shift, Takes;
        /// <summary>0 to 1: tyres going round for nothing, and an engine that can't get going.</summary>
        public float Spin, Bog;
        /// <summary>Seconds left: without power, with a bit more, and with the limiter holding it back.</summary>
        public float Dead, Push, Cut;
        /// <summary>How much of the engine is gone, 0 to 1.</summary>
        public float Damage;
        bool limited, up, down, left, right;
        int side, tap; // the last sideways push, and one since the lever set off

        // What the view and the time slip go by. Counts go up by one each time.
        public int Shifts, Fouls, Blown, Perfects;
        public Grade Last, Pending;
        public Start Launch;
        /// <summary>Seconds after green, or -1: gone, past the first 60 feet, over the line, and the speed there.</summary>
        public float Gone, AtSixty, Finish, Trap;

        public static Car Fresh() => new Car { S = Rules.RollFrom, Revs = Rules.Idle, Gone = -1f, AtSixty = -1f, Finish = -1f, Trap = 0f };

        /// <summary>What Finish is for a car that ran out of time.</summary>
        public const float Never = 999f;
        public bool Done => Finish >= 0f;
        public bool Made => Done && Finish < Never;
        public bool Moving => Gone >= 0f;
        public float Clock => Tick * Rules.Dt;
        /// <summary>How fast the driven wheels go round, in metres per second.</summary>
        public float Wheels => V + Spin * 17f;
        /// <summary>From leaving the line to the finish, or -1.</summary>
        public float Elapsed => Made ? Finish - Gone : -1f;
        /// <summary>The lever is out of gear, on its way.</summary>
        public bool Shifting => Next != 0;

        /// <summary>One step of Rules.Dt. green: when this run turns green, on the car's own clock.</summary>
        public void Step(Pad pad, float green)
        {
            Tick++;
            const float dt = Rules.Dt;
            float now = Clock - green; // 0 at green
            if (Done) { After(dt, now); return; }

            Gas = pad.Gas > 0.05f ? Mathf.Clamp01(pad.Gas) : 0f;
            Dead = Mathf.Max(0f, Dead - dt); Push = Mathf.Max(0f, Push - dt); Cut = Mathf.Max(0f, Cut - dt);
            if (Fouls > 0 && now < Rules.Penalty) Dead = Mathf.Max(Dead, Rules.Penalty - now);
            Lever(pad, dt, now);
            float accelerate = Engine(dt);

            if (!Moving)
            {
                // Up to the line by itself, and there it waits.
                float t = Mathf.Clamp01(Clock / Rules.RollTime);
                float to = Rules.RollFrom * (1f - t * t * (3f - 2f * t));
                V = (to - S) / dt; S = to;
                if (now > Rules.LongestRun) { Finish = Never; V = 0f; }
                return;
            }
            float before = S;
            V = Mathf.Max(0f, V + (accelerate - Rules.Drag * V * V - Rules.Roll) * dt);
            S += V * dt;
            if (AtSixty < 0f && S >= Rules.Sixty) AtSixty = now - dt * (S - Rules.Sixty) / Mathf.Max(0.001f, S - before);
            if (S >= Rules.Length)
            {
                Finish = now - dt * (S - Rules.Length) / Mathf.Max(0.001f, S - before);
                Trap = V;
            }
            else if (now > Rules.LongestRun) { Finish = Never; Trap = V; }
        }

        /// <summary>Over the line: off the gas, and the parachute does the rest.</summary>
        void After(float dt, float now)
        {
            Gas = 0f; Spin = Mathf.Max(0f, Spin - dt * 3f); Push = Cut = 0f;
            float chute = Mathf.Clamp01((now - Finish - 0.35f) / 0.5f);
            V = Mathf.Max(0f, V - (2f + Rules.Chute * chute * Mathf.Clamp01(0.25f + V / 45f)) * dt);
            S += V * dt;
            if (Next != 0) { Gear = Next; Next = 0; }
            float want = Gear > 0 ? Mathf.Max(Rules.Idle, V / Rules.Top[Gear - 1] * Rules.Limit) : Rules.Idle;
            if (Gear > 1 && want < 3200f) Gear--; // down through the box, now that it doesn't matter
            Revs += (want - Revs) * (1f - Mathf.Exp(-9f * dt));
        }

        // ---- The lever

        void Lever(Pad pad, float dt, float now)
        {
            bool pushed = pad.Up && !up, pulled = pad.Down && !down;
            if (pad.Left && !left) side = tap = -1;
            if (pad.Right && !right) side = tap = 1;
            up = pad.Up; down = pad.Down; left = pad.Left; right = pad.Right;
            int held = left && right ? side : left ? -1 : right ? 1 : 0;

            bool off = Fouls > 0 && !Moving && Dead > 0f;
            // Leaning on the gear it's already in does nothing.
            if ((pushed || pulled) && !off && !(Next == 0 && Gear > 0 && Rules.GearAt(held, pushed ? 1 : -1) == Gear))
            {
                if (Next == 0)
                {
                    From = Gear;
                    Pending = Leaving();
                    Lane = Rules.Lane(Gear);
                }
                Row = pushed ? 1 : -1; Shift = 0f; Gear = 0; tap = 0;
                Next = -1; // it will know at the gate
                Takes = Rules.Throw;
            }
            if (Next == 0) return;

            Shift += dt;
            if (Next < 0 && Shift >= Rules.Gate)
            {
                // Left or right counts if it's held now, or was tapped on the way.
                int lane = held != 0 ? held : tap;
                Next = Rules.GearAt(lane, Row);
                Takes = From == 0 ? Rules.Gate + 0.03f : Rules.Throw + Rules.Across * Mathf.Abs(lane - Lane) - (Pending == Grade.Perfect ? Rules.Quick : 0f);
                Lane = lane;
            }
            if (Next > 0 && Shift >= Takes) Engage(now);
        }

        /// <summary>What the revs say about leaving this gear now.</summary>
        Grade Leaving()
        {
            if (Gear == 0) return Grade.None;
            if (limited) return Grade.Late;
            float green = Rules.Green[Gear - 1];
            return Revs >= green ? Grade.Perfect : Revs >= green - Rules.Nearly ? Grade.Good : Grade.Early;
        }

        void Engage(float now)
        {
            int to = Next;
            Next = 0;
            if (!Moving)
            {
                if (now < 0f)
                {
                    // Red light.
                    Fouls++; Gear = 0; Dead = Rules.Penalty - now;
                    return;
                }
                Gone = now; Gear = to; V = 0.6f; S = 0f; limited = false;
                Launch = to > 1 ? Start.Wrong : Revs < Rules.LaunchLow ? Start.Bogged : Revs > Rules.LaunchHigh ? Start.Spun : Revs >= Rules.BestLow && Revs <= Rules.BestHigh ? Start.Perfect : Start.Good;
                Bog = to > 1 ? 1f : Mathf.Clamp01(0.35f + 0.65f * (Rules.LaunchLow - Revs) / 2600f) * (Launch == Start.Bogged ? 1f : 0f);
                Spin = Launch == Start.Spun ? Mathf.Clamp01(0.35f + 0.65f * (Revs - Rules.LaunchHigh) / 1700f) : 0f;
                if (Launch == Start.Perfect) Push = Rules.BoostTime;
                return;
            }

            float revs = V / Rules.Top[to - 1] * Rules.Limit;
            if (revs > Rules.Limit * Rules.TooFast)
            {
                // A gear far too low: it bangs, and jumps out again.
                Blown++; Gear = 0; V *= Rules.Bite; Dead = Rules.Dead; Push = 0f; Revs = Rules.Limit * 1.12f;
                Damage = Mathf.Min(0.4f, Damage + Rules.Hurt);
                Say(Grade.Blown);
                return;
            }
            Gear = to; limited = false;
            if (From == 0) return; // back in after that, or a second try at the gate
            Spin *= 0.55f;
            if (to < From) Say(Grade.Lower);
            else if (to > From + 1) Say(Grade.Skipped);
            else if (to > From)
            {
                if (Pending == Grade.Perfect) { Perfects++; Push = Rules.BoostTime; }
                Say(Pending);
            }
        }

        void Say(Grade grade) { Shifts++; Last = grade; }

        // ---- The engine

        /// <summary>Works out the revs, and returns how hard it pushes the car.</summary>
        float Engine(float dt)
        {
            float gas = Dead > 0f ? 0f : Gas;
            if (Gear == 0)
            {
                if (Next != 0 && From > 0) Revs = Mathf.Max(Rules.Idle, Revs - Rules.ShiftFall * dt); // the ignition cuts out while the lever moves
                else if (gas > 0f && Cut <= 0f)
                {
                    float to = Mathf.Lerp(Rules.Idle, Rules.Limit * 1.06f, gas);
                    Revs = Revs < to ? Mathf.Min(to, Revs + Rules.Climb * dt * Mathf.Clamp01(0.25f + (to - Revs) / 3000f)) : Mathf.Max(to, Revs - Rules.Fall * dt);
                    if (Revs > Rules.Limit) { Cut = Rules.Cut; Revs = Rules.Limit; }
                }
                else Revs = Mathf.Max(Dead > 0f && Fouls > 0 && !Moving ? 0f : Rules.Idle, Revs - Rules.Fall * dt * Mathf.Clamp01(0.35f + (Revs - Rules.Idle) / 4000f));
                if (!Moving && Dead <= 0f && Revs < Rules.Idle) Revs = Mathf.Min(Rules.Idle, Revs + 4000f * dt);
                return Moving && V > 0f ? -0.4f : 0f;
            }

            if (Spin > 0f) Spin = Mathf.Max(0f, Spin - (gas > 0.3f ? Rules.SpinEnds : Rules.SpinStops) * dt);
            if (Bog > 0f && gas > 0.3f) Bog = Mathf.Max(0f, Bog - Rules.BogEnds * (Gear == 1 ? 1f : 0.45f) * dt);

            float wheels = Wheels / Rules.Top[Gear - 1] * Rules.Limit;
            float floor = gas > 0.05f ? Rules.Clutch * (1f - 0.55f * Bog) : Rules.Idle;
            float want = Mathf.Max(wheels, floor);
            Revs += (want - Revs) * (1f - Mathf.Exp(-(want > Revs ? 34f : 15f) * dt));
            if (Revs < Rules.Limit - 600f) limited = false;
            if (Revs >= Rules.Limit) { limited = true; Cut = Rules.Cut; Revs = Rules.Limit; }

            if (Cut > 0f || gas <= 0f) return Dead > 0f || gas <= 0f || Cut > 0f ? -Rules.Braking * Mathf.Clamp01(V / 8f) * (30f / (15f + Rules.Top[Gear - 1])) : 0f;
            float pull = Rules.Pull / Rules.Top[Gear - 1] * Rules.Torque(Revs) * gas * (1f - 0.72f * Bog) * (1f - Damage) * (Push > 0f ? 1f + Rules.Boost : 1f);
            return Mathf.Min(pull, Rules.Grip * (Push > 0f ? 1.08f : 1f)) * (1f - 0.64f * Spin);
        }

        /// <summary>Everything in it, in or out.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref Tick); t.Do(ref S); t.Do(ref V); t.Do(ref Revs); t.Do(ref Gas);
            t.Do(ref Gear); t.Do(ref From); t.Do(ref Next); t.Do(ref Lane); t.Do(ref Row); t.Do(ref Shift); t.Do(ref Takes);
            t.Do(ref Spin); t.Do(ref Bog); t.Do(ref Dead); t.Do(ref Push); t.Do(ref Cut); t.Do(ref Damage);
            t.Do(ref limited); t.Do(ref up); t.Do(ref down); t.Do(ref left); t.Do(ref right); t.Do(ref side); t.Do(ref tap);
            t.Do(ref Shifts); t.Do(ref Fouls); t.Do(ref Blown); t.Do(ref Perfects); t.Do(ref Last); t.Do(ref Pending); t.Do(ref Launch);
            t.Do(ref Gone); t.Do(ref AtSixty); t.Do(ref Finish); t.Do(ref Trap);
        }
        /// <summary>How many numbers that is.</summary>
        public const int Size = 36;
    }
}
