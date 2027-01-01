using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>
    /// The whole fight, without anything on screen: 60 steps a second, driven only by the buttons (Btn) each player holds.
    /// The same buttons always give the same fight, which is what online play leans on. The numbers are in Rules.
    /// </summary>
    public sealed partial class Duel : ITold<Event>
    {
        public const int Bolts = 16;

        public readonly Fighter[] P = { new Fighter(), new Fighter() };
        public readonly Bolt[] Bolt = new Bolt[Bolts];
        /// <summary>What has just happened, for the host. And the latest of all that ever did, which are sent.</summary>
        public readonly List<Event> Events = new List<Event>();
        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>The joiner's own copy of the fight: nobody is knocked out in it until the host has said so.</summary>
        public bool Led;
        /// <summary>Time is up: from now on nobody's buttons do anything.</summary>
        public bool Done;
        /// <summary>Where it is fought. Which one is known from the start, so it isn't sent.</summary>
        public readonly Stage Stage;
        /// <summary>No stage has more pieces that can break than this.</summary>
        public const int Breakable = 24;
        /// <summary>Which of those still stand, one bit each, and how worn each is by beams.</summary>
        public int Standing;
        public readonly int[] Worn = new int[Breakable];
        int tick;
        public int Tick => tick;
        /// <summary>Who has the stage to themselves (going up a form, or starting a finale) while everything else waits, or -1.</summary>
        public int Star = -1;
        /// <summary>Beams locked against each other: for how long, and where they meet, -1 (at Player 1) to 1.</summary>
        public bool Locked;
        public int LockT;
        public float LockV;
        /// <summary>The finales: whose (or -1), how old, and where.</summary>
        public int Zone = -1, ZoneT;
        public Vector3 ZoneAt;
        public int Winner = -1;
        public bool Over => Winner >= 0;
        /// <summary>The world holds its breath for a few frames when a blow lands.</summary>
        public int Stop;
        /// <summary>How many times running the two have slipped behind each other.</summary>
        public int Volley;

        /// <param name="stage">One of Stages, or Stages.Open: nothing but the two of them.</param>
        public Duel(int stage = Stages.Open)
        {
            Stage = Stages.Of(stage);
            Standing = Stage.All;
            for (int i = 0; i < 2; i++) P[i].Pos = Stages.Start(i);
            for (int i = 0; i < 2; i++) P[i].Face = P[i].Way = Unit(P[1 - i].Pos - P[i].Pos, Vector3.forward);
        }

        public float Gap => (P[1].Pos - P[0].Pos).magnitude;
        void Say(Ev kind, int who, Vector3 at)
        {
            var e = new Event { Kind = kind, Who = who, Step = tick, At = at };
            Events.Add(e); Moments.Add(e);
        }
        static float Hurts(int i, Fighter f) => Rules.Natures[i].Hurts * Rules.FormHurts[f.Form];
        public static float Quick(int i, Fighter f) => Rules.Natures[i].Speed * Rules.FormSpeed[f.Form];
        static Vector3 Unit(Vector3 v, Vector3 otherwise) { float m = v.magnitude; return m > 1e-4f ? v / m : otherwise; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ---------------------------------------------------------------- one step

        public void Step(in Hold a, in Hold b)
        {
            bool live = !Done && !Over;
            P[0].Stick = live ? a.Stick : Vector2.zero; P[1].Stick = live ? b.Stick : Vector2.zero;
            Step(live ? a.Buttons : 0, live ? b.Buttons : 0);
        }

        public void Step(int a, int b)
        {
            tick++;
            Read(P[0], a, Stop > 0); Read(P[1], b, Stop > 0);
            if (Stop > 0) { Stop--; return; }
            if (Star >= 0)
            {
                Shine(Star);
                return;
            }
            if (Locked) Wrestle();
            int first = tick & 1, second = 1 - first; // turn and turn about, so that neither is always the quicker
            Mind(first); Mind(second);
            Act(first); if (Star >= 0) return;
            Act(second); if (Star >= 0) return;
            Move(first); Move(second);
            Part();
            Blows(first); Blows(second);
            Fly();
            Beams();
            Finales();
            for (int i = 0; i < 2; i++) if (P[i].Hp <= 0f && !Over && !Led) Finish(i);
        }

        /// <summary>Remembers the last button pressed for a moment, so that pressing a little early counts. still: nothing moves, so it waits as well.</summary>
        static void Read(Fighter f, int held, bool still)
        {
            f.Before = f.Held; f.Held = held;
            int fresh = held & ~f.Before & ~Btn.Move;
            const int both = Btn.Strike | Btn.Dash;
            if ((fresh & both) != 0 && f.NextLeft > Rules.Early - Rules.Together) fresh |= f.Next & both;
            if (fresh != 0) { f.Next = fresh; f.NextLeft = Rules.Early; }
            else if (!still && f.NextLeft > 0 && --f.NextLeft == 0) f.Next = 0;
        }

        static bool Down(Fighter f, int button) => (f.Held & button) != 0;
        /// <summary>Any of these buttons.</summary>
        static bool Press(Fighter f, int button)
        {
            if ((f.Next & button) == 0) return false;
            f.Next = f.NextLeft = 0;
            return true;
        }

        /// <summary>Everything that ticks by itself: energy, surge, burning, and what the last forms have.</summary>
        void Mind(int i)
        {
            var f = P[i];
            f.F++;
            if (f.Safe > 0) f.Safe--;
            if (f.Fumble > 0) f.Fumble--;
            if (f.Rest > 0) f.Rest--; else f.Energy = Mathf.Min(Rules.Full, f.Energy + Rules.Regen);
            Fill(i, Rules.SurgeRegen);
            if (f.Burning > 0) { f.Burning--; if (f.Hp > 1f) f.Hp = Mathf.Max(1f, f.Hp - Rules.Burn); }
            if (!f.Helpless) { f.Chain = 0; f.Shown = Mathf.MoveTowards(f.Shown, f.Hp, 7f); }
            if (f.Form < Rules.Top) return;
            if (i == 0 && f.Shell < Rules.Shell && ++f.ShellIn >= Rules.ShellBack) { f.Shell++; f.ShellIn = 0; }
            if (f.MirrorOn > 0) f.MirrorOn--;
            if (i == 1 && f.MirrorIn > 0 && --f.MirrorIn == 0) Say(Ev.Mirror, i, f.Heart);
        }

        void Fill(int i, float by)
        {
            var f = P[i];
            bool before = f.Surge >= Rules.Full;
            f.Surge = Mathf.Min(Rules.Full, f.Surge + by);
            if (!before && f.Surge >= Rules.Full) Say(Ev.Ready, i, f.Heart);
        }

        bool Spend(int i, float cost)
        {
            var f = P[i];
            if (f.Energy < cost) { Say(Ev.Tired, i, f.Heart); return false; }
            f.Energy -= cost; f.Rest = 24;
            return true;
        }

        /// <summary>To the right and ahead: how far the stick is pushed, or else the buttons.</summary>
        static Vector2 Tilt(Fighter f) => f.Stick.sqrMagnitude > 0f ? f.Stick
            : new Vector2((Down(f, Btn.R) ? 1f : 0f) - (Down(f, Btn.L) ? 1f : 0f), (Down(f, Btn.U) ? 1f : 0f) - (Down(f, Btn.D) ? 1f : 0f));

        /// <summary>Which way they want to go, as seen from behind the fighter: straight at the other one, whatever the height, or level back, sideways, up and down.</summary>
        Vector3 Wish(int i)
        {
            var f = P[i];
            var tilt = Tilt(f);
            Vector3 right = new Vector3(f.Face.z, 0f, -f.Face.x), ahead = tilt.y > 0f ? Unit(P[1 - i].Pos - f.Pos, f.Face) : f.Face;
            float y = (Down(f, Btn.Rise) ? 1f : 0f) - (Down(f, Btn.Sink) ? 1f : 0f);
            return Vector3.ClampMagnitude(right * tilt.x + ahead * tilt.y + Vector3.up * y, 1f);
        }

        /// <summary>0 to 1: how far it makes sense to turn to someone who is over there. Straight above or below, any small step would spin it round.</summary>
        public static float Steady(Vector3 to) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Rules.Steep, Rules.Steepest, Mathf.Abs(to.y) / Mathf.Max(0.1f, Flat(to).magnitude)));

        /// <summary>At the other one, or nowhere in particular.</summary>
        static bool Ahead(Fighter f) => (f.Held & Btn.Move) == Btn.U || (f.Held & Btn.Move) == 0 && f.Stick.sqrMagnitude < 0.09f || f.Stick.y > 1.2f * Mathf.Abs(f.Stick.x) && (f.Held & (Btn.U | Btn.Rise | Btn.Sink)) == Btn.U;

        /// <summary>Whether a heavy blow goes up or down: with the buttons for that, or the stick pushed ahead or back.</summary>
        public static bool High(Fighter f) => Down(f, Btn.Rise) || Down(f, Btn.U) && !Low(f);
        public static bool Low(Fighter f) => Down(f, Btn.Sink) || Down(f, Btn.D) && !Down(f, Btn.Rise);

        /// <summary>Turned to the right by so many degrees.</summary>
        static Vector3 Turned(Vector3 v, float by)
        {
            float c = Mathf.Cos(by * Mathf.Deg2Rad), s = Mathf.Sin(by * Mathf.Deg2Rad);
            return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s);
        }

        /// <summary>Keeps its face to the other one. Whoever is going round them goes round with it, instead of drifting off outwards.</summary>
        void Look(int i, Vector3 to)
        {
            var f = P[i];
            float most = Rules.TurnMost * Steady(to);
            float by = Mathf.DeltaAngle(Mathf.Atan2(f.Face.x, f.Face.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            by = Mathf.Clamp(by * Rules.Turn, -most, most);
            f.Face = Unit(Turned(f.Face, by), f.Face);
            if (f.Free) f.Vel = Turned(f.Vel, by * Mathf.Min(1f, Mathf.Abs(Tilt(f).x)));
        }

        /// <summary>0 to 1: how far it has got its freedom back after a blow. It flies off again little by little, not all at once.</summary>
        static float Loose(Fighter f)
        {
            bool smash = f.St == St.Smash;
            int from = smash || f.Combo == Rules.Combo - 1 ? (smash ? Rules.SmashAt : Rules.StrikeAt[f.Combo]) + 9 : Rules.StrikeNext[f.Combo], to = smash ? Rules.SmashEnd : Rules.StrikeEnd[f.Combo];
            return Mathf.SmoothStep(0f, 1f, (f.F - from) / (float)(to - from));
        }

        /// <summary>Where a smash or a chase sends someone: down, up or aside if held, or else away.</summary>
        Vector3 Aimed(int i, Vector3 away)
        {
            var f = P[i];
            Vector3 flat = Unit(Flat(away), f.Face), side = new Vector3(f.Face.z, 0f, -f.Face.x);
            if (High(f)) return (Vector3.up * 1f + flat * 0.25f).normalized;
            if (Low(f)) return (Vector3.down * 1f + flat * 0.45f).normalized;
            if (Down(f, Btn.L)) return (flat * 0.5f - side + Vector3.up * 0.08f).normalized;
            if (Down(f, Btn.R)) return (flat * 0.5f + side + Vector3.up * 0.08f).normalized;
            return (flat + Vector3.up * 0.1f).normalized;
        }

        void Finish(int loser)
        {
            P[loser].Hp = 0f;
            Winner = 1 - loser;
            var f = P[loser];
            if (f.St != St.Flung) { f.Vel = Unit(f.Pos - P[Winner].Pos, -f.Face) * 26f + Vector3.up * 6f; f.Way = f.Vel.normalized; }
            f.Go(St.Ko);
            Locked = false; Zone = -1; Stop = 10;
            for (int k = 0; k < Bolts; k++) Bolt[k].Left = 0;
            if (!P[Winner].Free) P[Winner].Go(St.Fly);
            Say(Ev.Ko, loser, f.Heart);
        }

        // ---------------------------------------------------------------- what each does with its buttons

        void Act(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            Vector3 to = o.Pos - f.Pos, flat = Flat(to);
            if (!f.Helpless && !f.Hidden && f.St != St.Beam && f.St != St.Clash && flat.sqrMagnitude > 0.2f) Look(i, to);
            switch (f.St)
            {
                case St.Fly: case St.Dash: case St.Guard: case St.Gather: case St.Sense: Choose(i); break;
                case St.Rush:
                    bool fleeing = o.St == St.Flung && Vector3.Dot(o.Vel, to.normalized) > Rules.HomingSlow; // a blow would only hit thin air
                    if (to.magnitude <= Rules.Reach * 0.8f && !fleeing) { Strike(i, 0); break; }
                    if (f.F >= Rules.RushTime) { f.Go(St.Fly); break; }
                    if (Press(f, Btn.Guard)) f.Go(St.Guard);
                    break;
                case St.Strike:
                    int n = f.Combo;
                    if (f.Met && n == Rules.Combo - 1 && o.St == St.Flung) { if (After(i)) break; }
                    else if (f.Met && Press(f, Btn.Blast)) { Smash(i); break; } // straight on into a smash
                    if (f.F >= Rules.StrikeNext[n] && n + 1 < Rules.Combo && Press(f, Btn.Strike)) { Wind(i, n + 1); break; }
                    if (f.F >= Rules.StrikeNext[n] && Press(f, Btn.Dash)) { Leave(i); break; }
                    if (f.F >= Rules.StrikeEnd[n]) f.Go(St.Fly);
                    break;
                case St.Smash:
                    if (f.Dur == 0) // winding up
                    {
                        f.Charge = Mathf.Clamp01((f.F - Tap(f)) / (float)Rules.SmashHold);
                        if (Press(f, Btn.Dash)) { if (f.F > Rules.Together || !Assault(i)) Leave(i); break; }
                        if (!f.Quick && f.F < Tap(f)) { if (!Down(f, Btn.Strike)) Light(i, f.Combo, f.F); break; }
                        if (!Down(f, Btn.Strike) || f.Charge >= 1f || f.Quick) { f.Dur = 1; f.F = 0; Say(Ev.Smash, i, f.Heart); }
                        break;
                    }
                    if (f.Met && f.F <= Rules.SmashAt + Rules.ChaseWindow && o.St == St.Flung && After(i)) break;
                    if (f.F >= Rules.SmashEnd) f.Go(St.Fly);
                    break;
                case St.Step:
                    if (f.F <= Rules.Together && (f.Next & Btn.Strike) != 0 && Assault(i)) break;
                    if (f.F >= Rules.StepTime) f.Go(St.Fly);
                    break;
                case St.Aim: Aim(i); break;
                case St.Cast:
                    if (f.F >= Rules.CastNext && !Down(f, Btn.Power) && Press(f, Btn.Blast)) { Draw(i, false); break; }
                    if (f.F >= Rules.CastTime) f.Go(St.Fly);
                    break;
                case St.Beam:
                    if (f.F == Rules.BeamAt) { f.Beam = 0.1f; Say(Ev.BeamStart, i, Mouth(i)); }
                    if (f.F >= f.Dur) { f.Go(St.Fly); f.Rest = 40; Say(Ev.BeamEnd, i, f.Heart); }
                    break;
                case St.Unleash:
                    if (f.F >= f.Dur) f.Go(St.Fly);
                    break;
                case St.Chase: Hunt(i); break;
                case St.Stagger:
                    if (f.F >= 4 && f.Dur < Rules.BreakStun && Press(f, Btn.Revenge)) { if (Spend(i, Rules.RevengeCost)) { Revenge(i); break; } }
                    if (Down(f, Btn.U) && Press(f, Btn.Strike) && f.Fumble == 0) f.Fumble = Rules.SuperLock; // it counts if the next blow lands right now, see Supers
                    if (f.F >= f.Dur) f.Go(St.Fly);
                    break;
                case St.Flung:
                    if (Press(f, Btn.Guard)) // to slip away from a chase it has to be pressed at the right moment
                    {
                        if (o.St == St.Chase && o.F >= Rules.CounterFrom + Mathf.Min(5, Volley) && o.F < Rules.ChaseHit && f.Fumble == 0) { Counter(i); break; }
                        f.Fumble = Rules.Fumble;
                    }
                    if (f.F >= Rules.Recover && o.St != St.Chase && f.Energy >= Rules.RecoverCost && Press(f, Btn.Dash)) { Spend(i, Rules.RecoverCost); f.Go(St.Fly); f.Vel *= 0.2f; f.Safe = 14; Say(Ev.Recover, i, f.Heart); break; }
                    if (f.F >= Rules.FlungTime && o.St != St.Chase) { f.Go(St.Fly); f.Vel *= 0.4f; f.Safe = 10; }
                    break;
                case St.Down: if (f.F >= Rules.DownTime) { f.Go(St.Fly); f.Vel = Vector3.up * 9f; f.Safe = Rules.DownSafe; Say(Ev.Recover, i, f.Heart); } break;
            }
        }

        /// <summary>Nothing holds it back: the whole choice of moves.</summary>
        void Choose(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (Over) { f.St = St.Fly; return; }
            bool full = f.Surge >= Rules.Full, power = Down(f, Btn.Power);
            if (Press(f, Btn.Change))
            {
                if (!full || f.Form >= Rules.Top) { Say(Ev.Tired, i, f.Heart); return; }
                Star = i; f.Go(St.Ascend, f.Form + 1 == Rules.Top ? Rules.AscendLast : Rules.AscendTime); f.Vel = Vector3.zero; Say(Ev.Ascend, i, f.Heart);
                return;
            }
            // With Power held the buttons are the big moves.
            if (power && Press(f, Btn.Sense))
            {
                if (!full || Zone >= 0) { Say(Ev.Tired, i, f.Heart); return; }
                f.Surge = 0f; Star = i; f.Go(St.Unleash, i == 0 ? Rules.EruptEnd : 108); f.Vel = Vector3.zero; Say(Ev.Unleash, i, f.Heart);
                return;
            }
            if (power && Press(f, Btn.Strike | Btn.Blast)) { if (f.Energy >= Rules.BeamCost) Draw(i, true); else Say(Ev.Tired, i, f.Heart); return; }
            if ((f.Next & (Btn.Strike | Btn.Dash)) == (Btn.Strike | Btn.Dash) && Assault(i)) return;
            if (Press(f, Btn.Strike)) { Wind(i, 0); return; }
            if (Press(f, Btn.Blast)) { Draw(i, false); return; }
            if (Down(f, Btn.Guard)) { if (f.St != St.Guard) f.Go(St.Guard); return; }
            if (!power && Down(f, Btn.Sense) && f.Energy > (f.St == St.Sense ? Rules.SenseDrain : Rules.SenseFrom))
            {
                if (f.St != St.Sense) f.Go(St.Sense);
                f.Energy -= Rules.SenseDrain; f.Rest = 12;
                return;
            }
            if (Press(f, Btn.Dash))
            {
                if (f.St == St.Dash && Ahead(f)) { f.Go(St.Fly); return; } // enough of that
                if (power && f.St != St.Dash) { if (f.Energy > 1f) { f.Go(St.Dash); Say(Ev.Dash, i, f.Heart); } else Say(Ev.Tired, i, f.Heart); return; }
                if (Spend(i, Rules.StepCost)) Leave(i);
                return;
            }
            if (f.St == St.Dash) // goes on by itself until it is there, or out of energy
            {
                if (f.Energy > Rules.DashCost && !(Ahead(f) && Gap < Rules.DashThere)) { f.Energy -= Rules.DashCost; f.Rest = 12; return; }
                f.Go(St.Fly); f.Vel *= 0.4f;
            }
            if (power) { if (f.St != St.Gather) f.Go(St.Gather); Gather(i); return; }
            if (f.St != St.Fly) f.Go(St.Fly);
        }

        /// <summary>How long Strike may be down for a light blow. In the middle of a combo it takes a longer hold to mean a smash.</summary>
        public static int Tap(Fighter f) => f.Combo > 0 ? Rules.TapOn : Rules.Tap;

        /// <summary>Strike is down: a light blow if it is let go of soon, or else a smash.</summary>
        void Wind(int i, int n)
        {
            var f = P[i];
            if (!Down(f, Btn.Strike)) { Light(i, n, 0); return; }
            f.Go(St.Smash); f.Charge = 0f; f.Quick = false; f.Combo = n;
        }

        /// <summary>A light blow, or a rush at them if they are out of reach. The time the button was down for counts as drawing back.</summary>
        void Light(int i, int n, int drawn)
        {
            Fighter f = P[i], o = P[1 - i];
            if (n > 0 || (o.Pos - f.Pos).magnitude <= Rules.Reach && !o.Hidden) { Strike(i, n); f.F = Mathf.Min(drawn, Rules.StrikeAt[n] - 2); }
            else if (Spend(i, Rules.RushCost)) { f.Go(St.Rush); Say(Ev.Rush, i, f.Heart); }
            else f.Go(St.Fly);
        }

        /// <summary>Winds up a blast: a beam, or else bolts.</summary>
        void Draw(int i, bool beam)
        {
            var f = P[i];
            f.Go(St.Aim); f.Charge = 0f; f.Quick = beam;
        }

        void Gather(int i)
        {
            var f = P[i];
            if (f.F == Rules.GatherStart) Say(Ev.Gather, i, f.Heart);
            if (f.F < Rules.GatherStart) return;
            f.Energy = Mathf.Min(Rules.Full, f.Energy + Rules.Gather);
            Fill(i, Rules.SurgeGather);
        }

        /// <summary>A quick step: at them, or out of the way, where it can't be hit.</summary>
        void Leave(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            Vector3 to = Unit(o.Pos - f.Pos, f.Face);
            f.Way = Ahead(f) ? to : Unit(Wish(i), to);
            f.Go(St.Step); f.Safe = Vector3.Dot(f.Way, to) < 0.7f ? Rules.StepSafe : 0;
            f.Vel = f.Way * Rules.StepSpeed * Quick(i, f);
            Say(Ev.Step, i, f.Heart);
        }

        void Strike(int i, int n)
        {
            var f = P[i];
            f.Go(St.Strike); f.Combo = n;
            Say(Ev.Swing, i, f.Heart);
        }

        /// <summary>A smash out of a combo, without winding up.</summary>
        void Smash(int i)
        {
            var f = P[i];
            f.Go(St.Smash); f.Charge = 0f; f.Quick = true;
        }

        // ---------------------------------------------------------------- the chase

        /// <summary>They have just been sent flying, and there is a choice of ways to go after them. Whether one was taken.</summary>
        bool After(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (Press(f, Btn.Blast)) return Chase(i, Route.Ahead);
            if (Press(f, Btn.Sense)) return Chase(i, Route.Above);
            if (!Press(f, Btn.Dash)) return false;
            if (o.Chain > Rules.HomingMost) { Say(Ev.Tired, i, f.Heart); return false; }
            if (!Spend(i, Rules.HomingCost)) return false;
            f.Go(St.Rush); Say(Ev.Rush, i, f.Heart);
            return true;
        }

        bool Chase(int i, int how)
        {
            var f = P[i];
            if (!Spend(i, how == Route.Behind ? Rules.AssaultCost : Rules.ChaseCost)) return false;
            Volley = f.St == St.Chase ? Volley + 1 : 0;
            f.Go(St.Chase); f.Combo = how; f.Safe = Rules.ChaseHide + 2;
            Say(Ev.Vanish, i, f.Heart);
            return true;
        }

        /// <summary>Gone, and behind their back with a blow, whatever they were doing. Whether it could.</summary>
        bool Assault(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (Gap > Rules.AssaultReach || o.Hidden || o.St == St.Down || f.Energy < Rules.AssaultCost) return false;
            f.Next = f.NextLeft = 0;
            return Chase(i, Route.Behind);
        }

        /// <summary>Where f turns up, who goes after o: in the way, over their head or behind their back.</summary>
        public static Vector3 Ambush(Fighter f, Fighter o) => f.Combo == Route.Behind ? Back(o) : Inside(o.Pos + (f.Combo == Route.Above ? o.Vel * 0.05f + Vector3.up * 2.4f : Unit(o.Vel, -o.Face) * 2.6f));

        /// <summary>Gone, then in the way of whoever is flying (or behind whoever isn't), then a blow.</summary>
        void Hunt(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (f.F == Rules.ChaseHide)
            {
                f.Pos = Ambush(f, o); f.Leaps++;
                f.Vel = Vector3.zero;
                f.Face = Unit(Flat(o.Pos - f.Pos), f.Face);
                Say(Ev.Appear, i, f.Heart);
                if (f.Combo == Route.Behind) { Strike(i, 0); return; }
            }
            if (f.F > Rules.ChaseHide && f.F < Rules.ChaseHit) // keeps ahead of it, and slows it down
            {
                o.Vel *= 0.86f;
                f.Pos = Inside(Vector3.Lerp(f.Pos, o.Pos + Unit(f.Pos - o.Pos, f.Face) * Rules.Close, 0.3f));
            }
            if (f.F == Rules.ChaseHit)
            {
                if (o.St == St.Flung || o.St == St.Stagger)
                {
                    Hurt(1 - i, Rules.ChaseDamage * Hurts(i, f), i);
                    Fling(1 - i, f.Combo == Route.Above ? (Vector3.down + f.Face * 0.2f).normalized : Aimed(i, o.Pos - f.Pos), Rules.FlingSpeed + 8f);
                    f.Met = true; Stop = 6;
                    Say(Ev.BigHit, 1 - i, o.Heart);
                }
                else f.Go(St.Fly);
            }
            if (f.Met && f.F > Rules.ChaseHit && o.St == St.Flung && After(i)) return;
            if (f.F >= Rules.ChaseEnd) f.Go(St.Fly);
        }

        /// <summary>Slips behind the one who came after it, and is now the one who chases.</summary>
        void Counter(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (!Spend(i, Rules.CounterCost)) return;
            Volley++;
            Say(Ev.Counter, i, f.Heart);
            var way = Unit(o.Pos - f.Pos, f.Face);
            o.Vel = Unit(f.Pos - o.Pos, o.Face) * 9f;
            o.Go(St.Flung); o.Way = o.Vel.normalized; o.Fumble = 0;
            f.Go(St.Chase); f.F = Rules.ChaseHide - 3; f.Combo = Route.Ahead; f.Safe = 8;
            f.Pos = Inside(o.Pos + way * 2f); f.Leaps++;
            f.Vel = Vector3.zero;
            f.Next = 0;
        }

        static Vector3 Back(Fighter o) => Inside(o.Pos - o.Face * Rules.Close);

        /// <summary>A guard raised at the last moment: the blow goes through thin air, and whoever it was meant for is behind them.</summary>
        bool Slip(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (f.Energy < Rules.SlipCost) return false;
            Spend(i, Rules.SlipCost);
            Say(Ev.Counter, i, f.Heart);
            f.Pos = Back(o); f.Leaps++;
            f.Vel = Vector3.zero;
            f.Face = Unit(Flat(o.Pos - f.Pos), f.Face);
            f.Go(St.Fly); f.Safe = 10;
            Stun(1 - i, Rules.SlipStun, o.Vel * 0.3f);
            Stop = 5;
            return true;
        }

        /// <summary>Tears itself out of a beating, and throws back whoever is close.</summary>
        void Revenge(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            f.Go(St.Fly); f.Vel = Vector3.zero; f.Safe = 18;
            Say(Ev.Revenge, i, f.Heart);
            if (Gap > Rules.RevengeReach || Safe(1 - i)) return;
            Drop(1 - i);
            Hurt(1 - i, Rules.RevengeDamage * Hurts(i, f), i);
            Fling(1 - i, (Unit(o.Pos - f.Pos, f.Face) + Vector3.up * 0.15f).normalized, 30f);
            Stop = 9;
            Say(Ev.BigHit, 1 - i, o.Heart);
        }

        // ---------------------------------------------------------------- moving about

        public static Vector3 Inside(Vector3 p)
        {
            p.y = Mathf.Clamp(p.y, 0f, Rules.Roof);
            float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            if (r > Rules.Radius) { p.x *= Rules.Radius / r; p.z *= Rules.Radius / r; }
            return p;
        }

        void Move(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            float quick = Quick(i, f);
            Vector3 to = Unit(o.Pos - f.Pos, f.Face);
            switch (f.St)
            {
                case St.Fly:
                    var go = Wish(i);
                    var fly = go * Rules.FlySpeed * quick;
                    if (Tilt(f).y > 0f) // pulls up in front of them, and doesn't push them along
                    {
                        float into = Vector3.Dot(fly, to) - Mathf.Max(0f, (Gap - Rules.DashStop) * 11f + Vector3.Dot(o.Vel, to));
                        if (into > 0f) fly -= to * into;
                    }
                    Push(f, fly, go.sqrMagnitude > 0.01f ? Rules.FlyPush : Rules.FlyStop);
                    break;
                case St.Guard: case St.Sense: Push(f, Wish(i) * Rules.FlySpeed * 0.4f, Rules.FlyPush); break;
                case St.Dash:
                    var wish = Unit(Wish(i), to);
                    float fast = Rules.DashSpeed * quick;
                    if (Vector3.Dot(wish, to) > 0.7f) fast = Mathf.Clamp(((o.Pos - f.Pos).magnitude - Rules.DashStop) * 11f + Vector3.Dot(o.Vel, to), 0f, fast); // pulls up in front of them
                    Push(f, wish * fast, fast < f.Vel.magnitude ? Rules.DashPush * 1.8f : Rules.DashPush);
                    if (f.Vel.sqrMagnitude > 1f) f.Way = f.Vel.normalized;
                    break;
                case St.Rush:
                    f.Way = to;
                    float after = Rules.RushSpeed * quick;
                    if (o.St == St.Flung) after = Mathf.Clamp((Gap - Rules.DashStop) * 11f + Vector3.Dot(o.Vel, to), 0f, after); // stays with them until they slow down
                    Push(f, to * after, 0.3f);
                    break;
                case St.Strike: case St.Smash:
                    if (f.St == St.Smash && f.Dur == 0) { if (f.F >= Tap(f)) Push(f, Wish(i) * Rules.FlySpeed * 0.3f, 0.12f); break; }
                    float gap = (o.Pos - f.Pos).magnitude, lunge = f.St == St.Smash ? Rules.SmashLunge : 16f;
                    bool still = f.F <= (f.St == St.Smash ? Rules.SmashAt : Rules.StrikeAt[f.Combo]) && !o.Hidden && gap < (f.St == St.Smash ? 14f : 6f);
                    Push(f, still ? gap > Rules.Close ? to * Mathf.Min(lunge * quick, (gap - Rules.Close) * 24f) : Vector3.zero : Wish(i) * (Rules.FlySpeed * quick * Loose(f)), still ? 0.6f : 0.25f);
                    break;
                case St.Step:
                    float run = Rules.StepSpeed * quick * Mathf.SmoothStep(1f, 0.35f, (f.F - 5) / (float)(Rules.StepTime - 5)); // runs out into flying
                    if (Vector3.Dot(f.Way, to) > 0.7f) run = Mathf.Clamp((Gap - Rules.DashStop) * 11f, 0f, run);
                    Push(f, f.Way * run, 0.5f);
                    break;
                case St.Aim: case St.Cast: Push(f, Wish(i) * Rules.FlySpeed * (f.F > Rules.TapTime ? 0.3f : 0.7f), Rules.FlyPush); break;
                case St.Stagger: f.Vel *= 0.86f; break;
                case St.Flung:
                    f.Vel *= f.F < 14 ? 0.985f : 0.95f; f.Vel.y -= 0.16f;
                    if (Stage.Twist == Twist.Hole) f.Vel += Stage.Way * (Rules.HolePull * Mathf.Clamp01(1.5f * Vector3.Dot(Unit(f.Vel, Vector3.up), Stage.Way)));
                    break;
                case St.Ko: f.Vel *= 0.975f; f.Vel.y -= 0.12f; break;
                case St.Down: f.Vel = Vector3.zero; break;
                default: Push(f, Vector3.zero, 0.2f); break;
            }
            if (f.Hidden || f.St == St.Down) return;

            var was = f.Pos;
            f.Pos += f.Vel * Rules.Frame;
            for (int k = 0; k < 3 && Bump(i); k++) { }
            var kept = Inside(f.Pos);
            if (f.St == St.Ko) kept.y = Mathf.Min(kept.y, f.Pos.y); // nothing holds them up any more
            if ((kept - f.Pos).sqrMagnitude > 1e-6f)
            {
                var outward = Unit(f.Pos - kept, Vector3.up);
                float into = Vector3.Dot(f.Vel, outward);
                if (into > 0f) f.Vel -= outward * into;
                f.Pos = kept;
            }
            if (Stage.Twist == Twist.Gate) Through(i, was);
            else if (Stage.Twist == Twist.Star) Warm(i);
        }

        /// <summary>Runs into whatever stone is there, feet or head first. Whether there was any.</summary>
        bool Bump(int i)
        {
            var f = P[i];
            int c = Stage.Touch(Standing, f.Pos + Vector3.up * Rules.BodyRadius, Rules.BodyRadius, out var way, out float gap);
            int c2 = Stage.Touch(Standing, f.Pos + Vector3.up * Rules.BodyTop, Rules.BodyRadius, out var way2, out float gap2);
            if (c < 0 && c2 < 0) return false;
            if (c < 0 || c2 >= 0 && gap2 < gap) { c = c2; way = way2; gap = gap2; }
            bool thrown = f.St == St.Flung || f.St == St.Ko;
            if (thrown && c < Stage.Breaks && f.Vel.magnitude > Rules.Smashing) // straight through it
            {
                Fell(c, f.Heart);
                if (f.St == St.Flung) Hurt(i, Rules.StoneDamage, 1 - i, false);
                f.Vel *= 0.72f;
                Stop = Mathf.Max(Stop, 5);
                return true;
            }
            f.Pos += way * (Rules.BodyRadius - gap + 0.001f);
            float into = -Vector3.Dot(f.Vel, way);
            if (into <= 0f) return true;
            f.Vel += way * into;
            if (!thrown || into < Rules.Hard) return true;
            Say(Ev.Crash, i, f.Pos + way * -Rules.BodyRadius);
            Stop = Mathf.Max(Stop, 5);
            if (f.St == St.Ko) { f.Vel += way * (into * 0.25f); return true; }
            Hurt(i, Rules.GroundDamage, 1 - i, false);
            if (way.y > 0.6f) { f.Go(St.Down); f.Safe = Rules.DownTime + Rules.DownSafe; f.Vel = Vector3.zero; } // flat on top of it
            else { f.Vel += way * (into * 0.45f); f.Way = Unit(f.Vel, f.Way); } // and off it again
            return true;
        }

        /// <summary>How far below a spot the nearest stone is, or `far` if it is further than that.</summary>
        public float Under(Vector3 p, float far) => Stage.Along(Standing, p + Vector3.up * 0.3f, Vector3.down, far + 0.3f, 0f) - 0.3f;

        // ---------------------------------------------------------------- what is special about each stage

        /// <summary>Into the gate on one side, and out of thin air behind the other one.</summary>
        void Through(int i, Vector3 was)
        {
            Fighter f = P[i], o = P[1 - i];
            float a = was.z - Stage.At.z, b = f.Pos.z - Stage.At.z;
            if (a * b > 0f || a == b || f.St == St.Ko || o.Hidden) return;
            Vector3 at = Vector3.Lerp(was, f.Pos, a / (a - b)) + Vector3.up * Rules.Middle - Stage.At;
            if (at.x * at.x + at.y * at.y > Stage.Radius * Stage.Radius) return;
            Say(Ev.Gate, i, f.Heart);
            bool flung = f.St == St.Flung;
            f.Pos = Inside(o.Pos - o.Face * Rules.GateBehind); f.Leaps++;
            f.Face = Unit(Flat(o.Pos - f.Pos), f.Face);
            f.Vel = f.Face * (flung ? -0.7f * f.Vel.magnitude : Mathf.Min(f.Vel.magnitude, Rules.FlySpeed));
            f.Way = Unit(f.Vel, f.Face);
            for (int k = 0; k < 4 && Bump(i); k++) { }
            Say(Ev.Gate, i, f.Heart);
        }

        /// <summary>Near the star energy comes by itself. Nearer still it burns.</summary>
        void Warm(int i)
        {
            var f = P[i];
            float gap = (f.Heart - Stage.At).magnitude - Stage.Radius;
            if (gap > Rules.StarWarm || f.Hidden || f.St == St.Ko) return;
            f.Energy = Mathf.Min(Rules.Full, f.Energy + Rules.StarKi * (1f - gap / Rules.StarWarm));
            if (gap > Rules.StarHot) return;
            f.Burning = Mathf.Max(f.Burning, 20);
            f.Hp = Mathf.Max(1f, f.Hp - Rules.StarBurn);
        }

        static void Push(Fighter f, Vector3 to, float how) => f.Vel += (to - f.Vel) * how;

        /// <summary>They can't stand inside each other.</summary>
        void Part()
        {
            Fighter a = P[0], b = P[1];
            if (a.Hidden || b.Hidden || a.St == St.Ko || b.St == St.Ko) return;
            Vector3 d = b.Pos - a.Pos;
            float gap = d.magnitude, need = 1.15f;
            if (gap >= need) return;
            var way = Unit(d, a.Face) * ((need - gap) * 0.5f);
            a.Pos = Inside(a.Pos - way); b.Pos = Inside(b.Pos + way);
        }

        /// <summary>That piece of the stage is gone.</summary>
        void Fell(int c, Vector3 at)
        {
            if (c >= Stage.Breaks || (Standing & 1 << c) == 0) return;
            Standing &= ~(1 << c);
            Say(Ev.Column, c, at);
        }

        // ---------------------------------------------------------------- sent online

        /// <summary>Reads or writes all of it, in the same order.</summary>
        public void Sync(Tape t)
        {
            t.Do(ref tick);
            foreach (var f in P) f.Sync(t);
            for (int i = 0; i < Bolts; i++) Bolt[i].Sync(t);
            for (int i = 0; i < Stage.Breaks; i++) t.Do(ref Worn[i]);
            t.Do(ref Standing); t.Do(ref Star); t.Do(ref Locked); t.Do(ref LockT); t.Do(ref LockV);
            t.Do(ref Zone); t.Do(ref ZoneT); t.Do(ref ZoneAt); t.Do(ref Winner); t.Do(ref Done); t.Do(ref Stop); t.Do(ref Volley);
            Moments.Sync(t);
        }
    }
}
