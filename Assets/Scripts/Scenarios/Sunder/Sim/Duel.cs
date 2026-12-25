using System.Collections.Generic;
using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>
    /// The whole fight, without anything on screen: 60 steps a second, driven only by the buttons (Btn) each player holds.
    /// The same buttons always give the same fight, which is what online play leans on. The numbers are in Rules.
    /// </summary>
    public sealed partial class Duel
    {
        public const int Bolts = 16;

        public readonly Fighter[] P = { new Fighter(), new Fighter() };
        public readonly Bolt[] Bolt = new Bolt[Bolts];
        public readonly List<Event> Events = new List<Event>();
        /// <summary>Which columns still stand, one bit each, and how worn each is by beams.</summary>
        public int Standing = Basin.All;
        public readonly int[] Worn = new int[Basin.Count];
        public int Tick;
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

        public Duel()
        {
            for (int i = 0; i < 2; i++)
            {
                P[i].Pos = new Vector3(i == 0 ? -9f : 9f, 7f, -4f);
                P[i].Face = P[i].Way = new Vector3(i == 0 ? 1f : -1f, 0f, 0f);
            }
        }

        public float Gap => (P[1].Pos - P[0].Pos).magnitude;
        void Say(Ev kind, int who, Vector3 at) => Events.Add(new Event { Kind = kind, Who = who, At = at });
        static float Hurts(int i, Fighter f) => Rules.Natures[i].Hurts * Rules.FormHurts[f.Form];
        public static float Quick(int i, Fighter f) => Rules.Natures[i].Speed * Rules.FormSpeed[f.Form];
        static Vector3 Unit(Vector3 v, Vector3 otherwise) { float m = v.magnitude; return m > 1e-4f ? v / m : otherwise; }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ---------------------------------------------------------------- one step

        public void Step(int a, int b)
        {
            Tick++;
            Read(P[0], a); Read(P[1], b);
            if (Stop > 0) { Stop--; return; }
            if (Star >= 0)
            {
                Shine(Star);
                return;
            }
            if (Locked) Wrestle();
            int first = Tick & 1, second = 1 - first; // turn and turn about, so that neither is always the quicker
            Mind(first); Mind(second);
            Act(first); if (Star >= 0) return;
            Act(second); if (Star >= 0) return;
            Move(first); Move(second);
            Part();
            Blows(first); Blows(second);
            Fly();
            Beams();
            Finales();
            for (int i = 0; i < 2; i++) if (P[i].Hp <= 0f && !Over) Finish(i);
        }

        /// <summary>Remembers the last button pressed for a moment, so that pressing a little early counts.</summary>
        static void Read(Fighter f, int held)
        {
            f.Before = f.Held; f.Held = held;
            int fresh = held & ~f.Before & ~Btn.Move;
            if (fresh != 0) { f.Next = fresh; f.NextLeft = 9; }
            else if (f.NextLeft > 0 && --f.NextLeft == 0) f.Next = 0;
        }

        static bool Down(Fighter f, int button) => (f.Held & button) != 0;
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

        /// <summary>Which way the buttons point, as seen from behind the fighter: at the other one, sideways, up and down.</summary>
        Vector3 Wish(int i, bool climb = true)
        {
            var f = P[i];
            Vector3 ahead = f.Face, right = new Vector3(ahead.z, 0f, -ahead.x);
            float x = (Down(f, Btn.R) ? 1f : 0f) - (Down(f, Btn.L) ? 1f : 0f), z = (Down(f, Btn.U) ? 1f : 0f) - (Down(f, Btn.D) ? 1f : 0f);
            float y = climb ? (Down(f, Btn.Rise) ? 1f : 0f) - (Down(f, Btn.Sink) ? 1f : 0f) : 0f;
            return Vector3.ClampMagnitude(right * x + ahead * z + Vector3.up * y, 1f);
        }

        /// <summary>Where a smash or a chase sends someone: down or up if held, or else away.</summary>
        Vector3 Aimed(int i, Vector3 away)
        {
            var f = P[i];
            Vector3 flat = Unit(Flat(away), f.Face), side = new Vector3(f.Face.z, 0f, -f.Face.x);
            if (Down(f, Btn.Rise)) return (Vector3.up * 1f + flat * 0.25f).normalized;
            if (Down(f, Btn.Sink)) return (Vector3.down * 1f + flat * 0.45f).normalized;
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
            if (!f.Helpless && !f.Hidden && f.St != St.Beam && f.St != St.Clash && flat.sqrMagnitude > 0.2f) f.Face = Unit(Vector3.Lerp(f.Face, flat.normalized, 0.35f), f.Face);
            switch (f.St)
            {
                case St.Fly: case St.Dash: case St.Guard: case St.Gather: Choose(i); break;
                case St.Rush:
                    if (to.magnitude <= Rules.Reach * 0.8f) { Strike(i, 0); break; }
                    if (f.F >= Rules.RushTime) { f.Go(St.Fly); break; }
                    if (Press(f, Btn.Guard)) f.Go(St.Guard);
                    break;
                case St.Strike:
                    int n = f.Combo;
                    if (f.Met && Press(f, Btn.Smash)) { Smash(i, true); break; }
                    if (f.F >= Rules.StrikeNext[n] && n + 1 < Rules.Combo && Press(f, Btn.Strike)) { Strike(i, n + 1); break; }
                    if (f.F >= Rules.StrikeNext[n] && Press(f, Btn.Dash)) { Leave(i); break; }
                    if (f.F >= Rules.StrikeEnd[n]) f.Go(St.Fly);
                    break;
                case St.Smash:
                    if (f.Dur == 0) // winding up
                    {
                        f.Charge = Mathf.Clamp01(f.F / (float)Rules.SmashHold);
                        if (Press(f, Btn.Dash)) { Leave(i); break; }
                        if (!Down(f, Btn.Smash) || f.F >= Rules.SmashHold || f.Quick) { f.Dur = 1; f.F = 0; Say(Ev.Smash, i, f.Heart); }
                        break;
                    }
                    if (f.Met && f.F <= Rules.SmashAt + Rules.ChaseWindow && o.St == St.Flung && Press(f, Btn.Dash)) { Volley = 0; Chase(i); break; }
                    if (f.F >= Rules.SmashEnd) f.Go(St.Fly);
                    break;
                case St.Step: if (f.F >= Rules.StepTime) f.Go(Down(f, Btn.Dash) && Down(f, Btn.Move) ? St.Dash : St.Fly); break;
                case St.Aim: Aim(i); break;
                case St.Cast:
                    if (f.F >= Rules.CastNext && Press(f, Btn.Blast)) { f.Go(St.Aim); break; }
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
                    if (f.F >= 4 && f.Dur < Rules.BreakStun && f.Energy >= Rules.BreakCost && Press(f, Btn.Dash)) // tears itself away
                    {
                        Spend(i, Rules.BreakCost); Leave(i); f.Safe = Rules.StepSafe + 6;
                        break;
                    }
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
            if (f.St == St.Gather)
            {
                if (f.Surge >= Rules.Full && f.Form < Rules.Top && Press(f, Btn.Smash)) { Star = i; f.Go(St.Ascend, f.Form + 1 == Rules.Top ? Rules.AscendLast : Rules.AscendTime); f.Vel = Vector3.zero; Say(Ev.Ascend, i, f.Heart); return; }
                if (f.Surge >= Rules.Full && Zone < 0 && Press(f, Btn.Blast)) { f.Surge = 0f; Star = i; f.Go(St.Unleash, i == 0 ? Rules.EruptEnd : 108); f.Vel = Vector3.zero; Say(Ev.Unleash, i, f.Heart); return; }
                if ((f.Next & (Btn.Smash | Btn.Blast)) != 0 && f.Surge < Rules.Full) { f.Next = 0; Say(Ev.Tired, i, f.Heart); }
            }
            if (f.St != St.Gather || f.F > 2)
            {
                if (Press(f, Btn.Strike)) { if ((o.Pos - f.Pos).magnitude <= Rules.Reach && !o.Hidden) Strike(i, 0); else if (Spend(i, Rules.RushCost)) { f.Go(St.Rush); Say(Ev.Rush, i, f.Heart); } return; }
                if (!Down(f, Btn.Power) && Press(f, Btn.Smash)) { Smash(i, false); return; }
                if (!Down(f, Btn.Power) && Press(f, Btn.Blast)) { f.Go(St.Aim); f.Charge = 0f; return; }
            }
            if (Down(f, Btn.Guard)) { if (f.St != St.Guard) f.Go(St.Guard); return; }
            if (Down(f, Btn.Power)) { if (f.St != St.Gather) f.Go(St.Gather); Gather(i); return; }
            if (Press(f, Btn.Dash))
            {
                bool ahead = (f.Held & Btn.Move) == Btn.U;
                if (!ahead) { if (Spend(i, Rules.StepCost)) Leave(i); return; } // aside, back, up or down: a quick step that can't be hit
                if (f.Energy > 1f) { f.Go(St.Dash); Say(Ev.Dash, i, f.Heart); return; }
            }
            if (f.St == St.Dash)
            {
                if (Down(f, Btn.Dash) && Down(f, Btn.Move) && f.Energy > Rules.DashCost) { f.Energy -= Rules.DashCost; f.Rest = 12; return; }
                f.Go(St.Fly);
            }
            else if (f.St != St.Fly) f.Go(St.Fly);
        }

        void Gather(int i)
        {
            var f = P[i];
            if (f.F == Rules.GatherStart) Say(Ev.Gather, i, f.Heart);
            if (f.F < Rules.GatherStart) return;
            f.Energy = Mathf.Min(Rules.Full, f.Energy + Rules.Gather);
            Fill(i, Rules.SurgeGather);
        }

        /// <summary>A quick step out of the way.</summary>
        void Leave(int i)
        {
            var f = P[i];
            f.Way = Unit(Wish(i), -f.Face);
            f.Go(St.Step); f.Safe = Rules.StepSafe;
            f.Vel = f.Way * Rules.StepSpeed * Quick(i, f);
            Say(Ev.Step, i, f.Heart);
        }

        void Strike(int i, int n)
        {
            var f = P[i];
            f.Go(St.Strike); f.Combo = n;
            Say(Ev.Swing, i, f.Heart);
        }

        void Smash(int i, bool quick)
        {
            var f = P[i];
            f.Go(St.Smash); f.Charge = 0f; f.Quick = quick;
        }

        // ---------------------------------------------------------------- the chase

        void Chase(int i)
        {
            var f = P[i];
            if (!Spend(i, Rules.ChaseCost)) return;
            f.Go(St.Chase); f.Safe = Rules.ChaseHide + 2;
            Say(Ev.Vanish, i, f.Heart);
        }

        /// <summary>Gone, then in the way of whoever is flying, then a blow.</summary>
        void Hunt(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (f.F == Rules.ChaseHide)
            {
                var way = Unit(o.Vel, -o.Face);
                f.Pos = Inside(o.Pos + way * 2.6f);
                f.Vel = Vector3.zero;
                f.Face = Unit(Flat(o.Pos - f.Pos), f.Face);
                Say(Ev.Appear, i, f.Heart);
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
                    Fling(1 - i, Aimed(i, o.Pos - f.Pos), Rules.FlingSpeed + 8f);
                    f.Met = true; Stop = 6;
                    Say(Ev.BigHit, 1 - i, o.Heart);
                }
                else f.Go(St.Fly);
            }
            if (f.Met && f.F > Rules.ChaseHit && o.St == St.Flung && Press(f, Btn.Dash)) { Volley++; Chase(i); return; }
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
            f.Go(St.Chase); f.F = Rules.ChaseHide - 3; f.Safe = 8;
            f.Pos = Inside(o.Pos + way * 2f);
            f.Vel = Vector3.zero;
            f.Next = 0;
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
                case St.Fly: Push(f, Wish(i) * Rules.FlySpeed * quick, Rules.FlyPush); break;
                case St.Guard: Push(f, Wish(i) * Rules.FlySpeed * 0.4f, Rules.FlyPush); break;
                case St.Dash:
                    var wish = Wish(i);
                    if ((f.Held & Btn.U) != 0) wish = Unit(wish - f.Face + to, to); // straight at the other one, whatever the height
                    if ((o.Pos - f.Pos).magnitude < 2.2f && Vector3.Dot(wish, to) > 0.7f) wish = Vector3.zero;
                    Push(f, wish.normalized * Rules.DashSpeed * quick, Rules.DashPush);
                    if (f.Vel.sqrMagnitude > 1f) f.Way = f.Vel.normalized;
                    break;
                case St.Rush: f.Way = to; Push(f, to * Rules.RushSpeed * quick, 0.3f); break;
                case St.Strike: case St.Smash:
                    if (f.St == St.Smash && f.Dur == 0) { Push(f, Wish(i) * Rules.FlySpeed * 0.3f, 0.12f); break; }
                    float gap = (o.Pos - f.Pos).magnitude, lunge = f.St == St.Smash ? Rules.SmashLunge : 16f;
                    bool still = f.F <= (f.St == St.Smash ? Rules.SmashAt : Rules.StrikeAt[f.Combo]) && !o.Hidden && gap < (f.St == St.Smash ? 14f : 6f);
                    Push(f, still && gap > Rules.Close ? to * Mathf.Min(lunge * quick, (gap - Rules.Close) * 24f) : Vector3.zero, still ? 0.6f : 0.25f);
                    break;
                case St.Step: Push(f, f.Way * Rules.StepSpeed * quick * (f.F > 10 ? 0.3f : 1f), 0.4f); break;
                case St.Aim: case St.Cast: Push(f, Wish(i) * Rules.FlySpeed * (f.F > Rules.TapTime ? 0.3f : 0.7f), Rules.FlyPush); break;
                case St.Stagger: f.Vel *= 0.86f; break;
                case St.Flung: f.Vel *= f.F < 14 ? 0.985f : 0.95f; f.Vel.y -= 0.16f; break;
                case St.Ko: f.Vel *= 0.975f; f.Vel.y -= 0.35f; break;
                case St.Down: f.Vel = Vector3.zero; break;
                default: Push(f, Vector3.zero, 0.2f); break;
            }
            if (f.Hidden || f.St == St.Down) return;

            float speed = f.Vel.magnitude;
            f.Pos += f.Vel * Rules.Frame;
            bool thrown = f.St == St.Flung || f.St == St.Ko;

            int c = Basin.At(Standing, f.Pos, Rules.BodyRadius);
            if (c >= 0)
            {
                if (thrown && speed > Rules.Smashing) // straight through it
                {
                    Fell(c, f.Heart);
                    if (f.St == St.Flung) Hurt(i, Rules.ColumnDamage, 1 - i, false);
                    f.Vel *= 0.72f;
                    Stop = Mathf.Max(Stop, 5);
                }
                else
                {
                    var col = Basin.Columns[c];
                    Vector3 axis = new Vector3(col.X, f.Pos.y, col.Z), outward = Unit(Flat(f.Pos - axis), -f.Face);
                    if (f.Pos.y > col.High - 0.6f) { f.Pos.y = col.High; f.Vel.y = Mathf.Max(0f, f.Vel.y); }
                    else
                    {
                        float y = f.Pos.y;
                        f.Pos = axis + outward * (col.Radius + Rules.BodyRadius); f.Pos.y = y;
                        float into = Vector3.Dot(f.Vel, outward);
                        if (into < 0f) f.Vel -= outward * into;
                    }
                }
            }
            if (f.Pos.y <= 0f)
            {
                bool hard = f.Vel.y < -9f;
                f.Pos.y = 0f;
                if (f.St == St.Flung && hard)
                {
                    Hurt(i, Rules.GroundDamage, 1 - i, false);
                    f.Go(St.Down); f.Safe = Rules.DownTime + Rules.DownSafe;
                    Say(Ev.Crash, i, f.Pos);
                    Stop = Mathf.Max(Stop, 5);
                }
                else if (f.St == St.Ko && hard) Say(Ev.Crash, i, f.Pos);
                f.Vel.y = f.St == St.Ko && hard ? -f.Vel.y * 0.25f : Mathf.Max(0f, f.Vel.y);
            }
            var kept = Inside(f.Pos);
            if ((kept - f.Pos).sqrMagnitude > 1e-6f)
            {
                var outward = Unit(f.Pos - kept, Vector3.up);
                float into = Vector3.Dot(f.Vel, outward);
                if (into > 0f) f.Vel -= outward * into;
                f.Pos = kept;
            }
            // Skimming the water.
            if (f.Pos.y < 1.6f && speed > 20f && Tick % 4 == 0) Say(Ev.Splash, i, new Vector3(f.Pos.x, 0f, f.Pos.z));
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

        void Fell(int c, Vector3 at)
        {
            if ((Standing & 1 << c) == 0) return;
            Standing &= ~(1 << c);
            Say(Ev.Column, c, at);
        }

        // ---------------------------------------------------------------- sent online

        public static readonly int Size = Measure();
        readonly Tape tape = new Tape();

        static int Measure() { var d = new Duel(); d.Pass(d.tape.Start(new float[4096], 0, true)); return d.tape.At; }

        public void Save(float[] to, int at) => Pass(tape.Start(to, at, true));
        public void Load(float[] from, int at) => Pass(tape.Start(from, at, false));

        void Pass(Tape t)
        {
            foreach (var f in P) f.Pass(t);
            for (int i = 0; i < Bolts; i++) { t.Do(ref Bolt[i].Pos); t.Do(ref Bolt[i].Vel); t.Do(ref Bolt[i].Owner); t.Do(ref Bolt[i].Left); t.Do(ref Bolt[i].Damage); }
            for (int i = 0; i < Worn.Length; i++) t.Do(ref Worn[i]);
            t.Do(ref Standing); t.Do(ref Tick); t.Do(ref Star); t.Do(ref Locked); t.Do(ref LockT); t.Do(ref LockV);
            t.Do(ref Zone); t.Do(ref ZoneT); t.Do(ref ZoneAt); t.Do(ref Winner); t.Do(ref Stop); t.Do(ref Volley);
        }
    }
}
