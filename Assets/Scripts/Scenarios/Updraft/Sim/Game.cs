using System.Collections.Generic;
using UnityEngine;

namespace Fold.Sim
{
    public enum Phase : byte { Fold, Air, Tally }

    /// <summary>What one player wants in this step.</summary>
    public struct Pad
    {
        /// <summary>To another row (-1, 1), and one step less or more of what is in it.</summary>
        public int Row, Change;
        /// <summary>The mouse: a row from 1 (0: none) and, from 1, the setting it was clicked to.</summary>
        public int Point, Set;
        /// <summary>Pressed: done folding, or not done after all. Held: winding up.</summary>
        public bool Act, Hold;
        /// <summary>The way they push their aim: right and up. Or the mouse: where they aim, in degrees.</summary>
        public Vector2 Push;
        public bool Looks;
        public Vector2 Look;
        /// <summary>Pressed, once their plane flies: a gust to the right and up, as seen from behind it.</summary>
        public Vector2 Blow;
    }

    /// <summary>How a plane left the hand. It is all anyone needs to know to work out the rest of its flight.</summary>
    public struct Toss
    {
        public bool Done;
        public int Tick;
        public float Yaw, Pitch, Power;
    }

    public struct Seat
    {
        public Design Design;
        /// <summary>The row they are at in their panel.</summary>
        public int Row;
        public bool Done;
        /// <summary>Where they aim, in degrees: right and up.</summary>
        public float Yaw, Pitch;
        /// <summary>For how long they have been winding up. Fresh: they have let go of the key since the planes were folded.</summary>
        public float Held;
        public bool Winding, Fresh;
        public Toss Toss;
        /// <summary>The gusts they have blown at their plane since.</summary>
        public Breath Breath;
    }

    /// <summary>
    /// The whole game: both players fold, both throw, and then it is up to the air and a few gusts of their own. No scene objects, 240 steps a second, and the same
    /// every time from the same start, which online play counts on.
    /// </summary>
    public sealed class Game
    {
        public Phase Phase;
        public int Winner = -1, Tick;
        /// <summary>Seconds left of folding, of throwing, or of flying; and since this phase began.</summary>
        public float Clock = Rules.FoldSeconds, Age;
        public readonly Seat[] Seats = new Seat[2];
        public readonly Plane[] Planes = new Plane[2];
        public readonly Craft[] Crafts = new Craft[2];
        public readonly List<Moment> Moments = new List<Moment>();
        /// <summary>Which round this is: the city and the wind come from it.</summary>
        public int Round { get; private set; }
        public City City { get; private set; }
        public Wind Wind { get; private set; }
        /// <summary>Player 2 is somewhere else, and says themselves what they do: see Hear.</summary>
        public bool Remote;
        /// <summary>This is the joiner's copy: the host says when the next phase begins and who has won.</summary>
        public bool Led;
        /// <summary>The keys on this machine are what moves this player.</summary>
        bool Ours(int p) => p == 0 ? !Led : !Remote;
        float still; // for how long both planes have been down, or both players done
        // Where player 2's plane was after each of the last steps, for gusts that are only heard of later: see Heard.
        const int Back = 256;
        readonly Plane[] past = new Plane[Back];
        readonly int[] pastTick = new int[Back];

        public Game(int round)
        {
            Build(round);
            for (int p = 0; p < 2; p++)
            {
                Seats[p].Design = Design.First;
                Seats[p].Pitch = 4f;
                Planes[p].From = Planes[p].Body.At = Hand(p);
                Planes[p].Body.Turn = Quaternion.identity;
            }
            Fit();
        }

        void Build(int round)
        {
            Round = round;
            City = new City(round);
            Wind = new Wind(City, round);
        }

        void Fit() { for (int p = 0; p < 2; p++) if (Crafts[p] == null || !Crafts[p].Design.Same(Seats[p].Design)) Crafts[p] = new Craft(Seats[p].Design); }

        public static Vector3 Hand(int p) => new Vector3(p == 0 ? -Rules.Stand : Rules.Stand, Rules.Floor + Rules.Hand, Rules.StandOut + 0.7f);
        /// <summary>Seconds in the planes' own time: what the gusts go by.</summary>
        public float WindTime => TimeAt(Tick);
        static float TimeAt(int tick) => tick * (Rules.Dt * Rules.Pace);
        public Score Score(int p) => Sim.Score.Of(Planes[p], City);
        public bool Thrown(int p) => Seats[p].Toss.Done;
        /// <summary>Lines of the score read out by now: 0 to Score.Rows, and one more for the winner.</summary>
        public int Counted => Phase != Phase.Tally ? 0 : Mathf.Clamp((int)((Age - Rules.CountFrom) / Rules.CountEach + 1f), 0, Sim.Score.Rows + 1);

        void Say(Happening kind, int who, float what = 0f) => Moments.Add(new Moment { Kind = kind, Who = who, At = who < 0 ? default : Planes[who].Body.At, What = what });

        public void Step(in Pad one, in Pad two)
        {
            Tick++;
            Age += Rules.Dt;
            if (Phase == Phase.Fold)
            {
                Clock -= Rules.Dt;
                if (Ours(0)) Folds(0, one);
                if (Ours(1)) Folds(1, two);
                Fit();
                still = Seats[0].Done && Seats[1].Done ? still + Rules.Dt : 0f;
                if (!Led && (still > Rules.FoldPause || Clock <= 0f)) Open();
                return;
            }
            if (Phase == Phase.Tally)
            {
                int before = Counted, now = Mathf.Clamp((int)((Age + Rules.Dt - Rules.CountFrom) / Rules.CountEach + 1f), 0, Sim.Score.Rows + 1);
                if (now > before) Say(now > Sim.Score.Rows ? Happening.Won : Happening.Counted, now > Sim.Score.Rows ? Winner : -1, now - 1);
                return;
            }

            Clock -= Rules.Dt;
            Aims(0, one);
            Aims(1, two);
            Blows(0, one);
            Blows(1, two);
            for (int p = 0; p < 2; p++) Fly(p);
            if (Thrown(0) && Thrown(1))
            {
                // The rest of the clock is for flying.
                int last = Mathf.Max(Seats[0].Toss.Tick, Seats[1].Toss.Tick);
                Clock = Rules.FlySeconds - (Tick - last) * Rules.Dt;
                still = Planes[0].State == State.Down && Planes[1].State == State.Down ? still + Rules.Dt : 0f;
                if (!Led && (still > Rules.RestSeconds || Clock <= 0f)) Tally();
            }
            else if (!Led)
                for (int p = 0; p < 2; p++)
                    if (!Thrown(p) && Clock < (Remote && p == 1 ? -Rules.Patience : 0f)) Late(p);
        }

        // ---------------------------------------------------------------- folding

        void Folds(int p, in Pad pad)
        {
            ref var s = ref Seats[p];
            if (pad.Act)
            {
                s.Done = !s.Done;
                Say(s.Done ? Happening.Done : Happening.Undone, p);
                return;
            }
            if (s.Done) return;
            int row = pad.Point > 0 ? pad.Point - 1 : Mathf.Clamp(s.Row + pad.Row, 0, Design.Knobs - 1);
            if (row != s.Row) { s.Row = row; Say(Happening.Moved, p, row); }
            int to = pad.Set > 0 ? pad.Set - 1 : s.Design[s.Row] + pad.Change;
            to = Mathf.Clamp(to, 0, Design.Steps(s.Row) - 1);
            if (to == s.Design[s.Row]) return;
            s.Design[s.Row] = to;
            Say(Happening.Changed, p, s.Row);
        }

        void Open()
        {
            Phase = Phase.Air;
            Age = still = 0f;
            Clock = Rules.ThrowSeconds;
            Fit();
            for (int p = 0; p < 2; p++) { Seats[p].Done = true; Seats[p].Fresh = false; Seats[p].Winding = false; Seats[p].Held = 0f; }
            Say(Happening.Opened, -1, (int)Phase);
        }

        // ---------------------------------------------------------------- throwing

        void Aims(int p, in Pad pad)
        {
            ref var s = ref Seats[p];
            if (s.Toss.Done || Age < Rules.ThrowDeaf) return;
            if (!Ours(p)) { if (s.Winding) s.Held += Rules.Dt; return; }
            if (pad.Looks)
            {
                float k = 1f - Mathf.Exp(-Rules.Dt * 14f);
                s.Yaw += (Mathf.Clamp(pad.Look.x, -Rules.AimWide, Rules.AimWide) - s.Yaw) * k;
                s.Pitch += (Mathf.Clamp(pad.Look.y, -Rules.AimDown, Rules.AimUp) - s.Pitch) * k;
            }
            else
            {
                s.Yaw = Mathf.Clamp(s.Yaw + pad.Push.x * Rules.AimTurn * Rules.Dt, -Rules.AimWide, Rules.AimWide);
                s.Pitch = Mathf.Clamp(s.Pitch + pad.Push.y * Rules.AimTilt * Rules.Dt, -Rules.AimDown, Rules.AimUp);
            }
            if (!pad.Hold)
            {
                if (s.Winding)
                {
                    Vector2 aim = Aim(s);
                    s.Toss = new Toss { Done = true, Tick = Tick, Yaw = aim.x, Pitch = aim.y, Power = Power(s.Held) };
                    s.Winding = false;
                }
                s.Fresh = true;
                return;
            }
            if (!s.Fresh) return;
            if (!s.Winding) { s.Winding = true; s.Held = 0f; Say(Happening.Winding, p); }
            s.Held += Rules.Dt;
        }

        /// <summary>0 to 1, after winding up for this long.</summary>
        public static float Power(float held) { float k = Mathf.Clamp01(held / Rules.WindUp); return k * (2f - k); }

        /// <summary>Where the hand really points, in degrees: it begins to shake if a player holds on for too long.</summary>
        public static Vector2 Aim(in Seat s)
        {
            float tired = s.Winding ? Mathf.Clamp01((s.Held - Rules.Steady) / 1.4f) * Rules.Shaky : 0f;
            return new Vector2(s.Yaw + tired * Mathf.Sin(s.Held * 11f), s.Pitch + tired * Mathf.Sin(s.Held * 8.3f + 1f));
        }

        void Late(int p)
        {
            ref var s = ref Seats[p];
            Vector2 aim = Aim(s);
            s.Toss = new Toss { Done = true, Tick = Tick, Yaw = aim.x, Pitch = aim.y, Power = s.Winding ? Mathf.Max(Rules.LatePower, Power(s.Held)) : Rules.LatePower };
            s.Winding = false;
            Fly(p);
        }

        // ---------------------------------------------------------------- flying

        void Fly(int p)
        {
            ref var plane = ref Planes[p];
            var toss = Seats[p].Toss;
            if (!toss.Done || plane.State == State.Down || toss.Tick > Tick) return;
            int from = Tick - 1;
            if (plane.State == State.Hand)
            {
                // Thrown on the other machine a moment ago: it has some way to catch up.
                plane = Flier.Throw(Hand(p), toss.Yaw, toss.Pitch, toss.Power);
                Say(Happening.Thrown, p, toss.Power);
                from = toss.Tick - 1;
            }
            Fly(p, from, Moments);
        }

        /// <summary>All the steps from this one to where the game is.</summary>
        void Fly(int p, int from, List<Moment> moments)
        {
            ref var plane = ref Planes[p];
            for (int t = from; t < Tick; t++)
            {
                Flier.Step(ref plane, Crafts[p], City, Wind, TimeAt(t), Rules.Dt, true, p, moments, Seats[p].Breath.At(t));
                if (p == 0 || !Remote) continue;
                past[(t + 1) % Back] = plane;
                pastTick[(t + 1) % Back] = t + 1;
            }
        }

        // ---------------------------------------------------------------- blowing

        /// <summary>Whether a gust would do anything to it: it has left the hand, and hasn't touched down.</summary>
        public static bool Blowable(in Plane plane) => plane.State == State.Fly && plane.Time > Rules.GustDeaf;

        void Blows(int p, in Pad pad)
        {
            if (pad.Blow == Vector2.zero || !Ours(p) || !Blowable(Planes[p])) return;
            ref var breath = ref Seats[p].Breath;
            if (breath.Blow(Tick, Puff.Seen(pad.Blow, Planes[p].Body))) Say(Happening.Blown, p, breath.Blown);
            else if (!breath.Waits(Tick)) Say(Happening.Breathless, p);
        }

        /// <summary>
        /// Player 2 blew a moment ago, on their own screen. Their plane goes back to where it was then, and flies on from there with
        /// the gust. False if they can't have.
        /// </summary>
        public bool Heard(in Puff puff)
        {
            ref var plane = ref Planes[1];
            if (puff.Tick > Tick) return puff.Tick <= Tick + 120 && Blowable(plane) && Seats[1].Breath.Blow(puff.Tick, puff.Way);
            int before = puff.Tick - 1;
            if (before <= Tick - Back || before < 0 || pastTick[before % Back] != before || !Blowable(past[before % Back])) return false;
            if (!Seats[1].Breath.Blow(puff.Tick, puff.Way)) return false;
            Again(1, past[before % Back], before);
            return true;
        }

        /// <summary>This plane was here at that step. Everything after that is worked out anew, without a sound.</summary>
        public void Again(int p, in Plane was, int tick)
        {
            Planes[p] = was;
            Fly(p, tick, null);
        }

        void Tally()
        {
            Phase = Phase.Tally;
            Age = still = 0f;
            Clock = Rules.TallySeconds;
            int a = Score(0).Total, b = Score(1).Total;
            // The same score to the point: the one that flew farther.
            Winner = a != b ? (a > b ? 0 : 1) : Planes[0].Distance >= Planes[1].Distance ? 0 : 1;
            Say(Happening.Opened, -1, (int)Phase);
        }

        // ---------------------------------------------------------------- online

        /// <summary>
        /// Everything that changes, to or from the tape. Crafts, city and wind are worked out again: they follow from the rest.
        /// </summary>
        public void Sync(Tape t)
        {
            int round = Round;
            t.Do(ref round); t.Do(ref Tick); t.Do(ref Phase); t.Do(ref Winner); t.Do(ref Clock); t.Do(ref Age); t.Do(ref still);
            if (round != Round) Build(round);
            for (int p = 0; p < 2; p++)
            {
                ref var s = ref Seats[p];
                t.Do(ref s.Design.Paper); t.Do(ref s.Design.Wings); t.Do(ref s.Design.Nose); t.Do(ref s.Design.Flaps); t.Do(ref s.Design.Tilt); t.Do(ref s.Design.Fins);
                t.Do(ref s.Row); t.Do(ref s.Done); t.Do(ref s.Yaw); t.Do(ref s.Pitch); t.Do(ref s.Held); t.Do(ref s.Winding); t.Do(ref s.Fresh);
                t.Do(ref s.Toss.Done); t.Do(ref s.Toss.Tick); t.Do(ref s.Toss.Yaw); t.Do(ref s.Toss.Pitch); t.Do(ref s.Toss.Power);
                s.Breath.Sync(t);
                ref var a = ref Planes[p];
                t.Do(ref a.State); t.Do(ref a.Body.At); t.Do(ref a.Body.Vel); t.Do(ref a.Body.Turn); t.Do(ref a.Body.Spin); t.Do(ref a.Body.Bent); t.Do(ref a.From);
                t.Do(ref a.Time); t.Do(ref a.Rest); t.Do(ref a.Ground); t.Do(ref a.On); t.Do(ref a.Loops); t.Do(ref a.Rolls); t.Do(ref a.Shaves); t.Do(ref a.Bumps); t.Do(ref a.Climbed);
                t.Do(ref a.LoopTurn); t.Do(ref a.RollTurn); t.Do(ref a.Low); t.Do(ref a.Hurt); t.Do(ref a.Over); t.Do(ref a.Beside); t.Do(ref a.Shaved);
            }
            Fit();
        }
    }
}
