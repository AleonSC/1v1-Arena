using System.Collections.Generic;
using UnityEngine;
using Pad = Fighting.Pad;

namespace Saber
{
    /// <summary>What a fighter is doing.</summary>
    public enum St
    {
        Ready, Attack, Guard,
        /// <summary>Holding off a blow that was blocked.</summary>
        Blocked,
        /// <summary>Thrown back by two blades meeting.</summary>
        Recoil,
        Hurt,
        /// <summary>Wide open: parried, guard broken or lost a blade lock.</summary>
        Stagger,
        Dodge,
        /// <summary>Hand up, about to use the Force. What for is up to the next direction: one of the four after this.</summary>
        Reach,
        Push, Pull, Lift, Slam,
        /// <summary>What becomes of the other one: flying back, dragged along, or thrown into the air to land on their back.</summary>
        Shoved, Pulled, Lofted,
        /// <summary>Swept off their feet: on their back, and up again. Nothing hits them until they stand or do something.</summary>
        Tripped,
        Lock, Down, Won,
    }

    /// <summary>Something to be seen and heard.</summary>
    public enum Ev { Swing, HeavySwing, Leap, Land, Hit, HeavyHit, Block, HeavyBlock, Parry, Break, Clash, Lock, Strain, Unlock, Push, Pushed, Wall, Dodge, Tired, Ko, Trip, Thud, Pull, Lift, Slam, Crash }

    public struct Event
    {
        public Ev Kind;
        /// <summary>Who did it. For Hit, Block, Pushed and Trip: who it was done to.</summary>
        public int Who;
    }

    public class Fighter
    {
        /// <summary>On the floor: x and z.</summary>
        public Vector2 Pos, Vel, Face, Way;
        public St St;
        /// <summary>Frames spent in this state, and how many it lasts (0 = until something happens).</summary>
        public int F, Dur;
        /// <summary>The attack being made; for whoever gets hit or blocks, the attack that did it.</summary>
        public int Cut;
        /// <summary>What this attack has met so far: 0 = nothing, 1 = flesh, 2 = the other blade.</summary>
        public int Met;
        public float Hp = Sim.Full, Guard = Sim.Full, Force = 40f;
        /// <summary>Buttons down, the last one pressed and how long ago, frames since the guard bar was used and since the guard was let down.</summary>
        public int Held, Wish, WishAge, Rest, Unguarded = 99;
        /// <summary>Frames until the next dodge, how many of the guard's first frames parry, 1 if the Force button has to be let go before it does anything more, and 1 if they are about to hit the floor hard.</summary>
        public int Cool, Window, Spent, Hard;
        /// <summary>Buttons that went down or up in this very frame.</summary>
        public int Changed;

        public Move Move => Move.All[Cut];
        public bool Holds(int bit) => (Held & bit) != 0;
        public bool Cutting => St == St.Attack && F > Move.Startup && F <= Move.Startup + Move.Active;
        /// <summary>Off the ground in the middle of a leap, where only a push gets at them.</summary>
        public bool Airborne => St == St.Attack && Cut == (int)Saber.Cut.Leap && F > Sim.LiftOff && F < Move.Startup - 5;
        public bool Untouchable => St == St.Dodge && F >= 2 && F <= 14;
        /// <summary>Using the Force: Push, Pull, Lift or Slam.</summary>
        public bool Forcing => Sim.Forces(St);
        /// <summary>How far they have been thrown into the air, in metres. Blades only reach them low down, as they fall.</summary>
        public float High => St == St.Lofted ? 4f * Sim.LoftHeight * (F / (float)Dur) * (1f - F / (float)Dur) : 0f;
        public bool Floored => St == St.Down || St == St.Tripped;
        /// <summary>This attack stays low: it goes under a guard and under other blades.</summary>
        public bool Sweeping => St == St.Attack && Cut == (int)Saber.Cut.Sweep;
        public bool Guarding => St == St.Guard || St == St.Blocked && Holds(Pad.Weave);
    }

    /// <summary>
    /// The rules of the saber duel, 60 frames a second. Nothing in here is drawn. The whole state fits in a row of
    /// numbers (Save and Load), so the online joiner can be put right 30 times a second and play on by itself in between.
    ///
    /// Slashes are quick and beat sidesteps. Heavy blows, lunges and the Force beat a raised guard but can be stepped round.
    /// A sweep goes under a guard, but it's slow, and a leap goes over it.
    /// A guard raised at the last moment parries anything, and leaves the attacker open.
    /// </summary>
    public class Sim
    {
        public const float Full = 100f, Ring = 4.4f, PushCost = 50f, DodgeCost = 15f;
        public const int LiftOff = 9, LockTime = 110, DodgeTime = 25, PushAt = 15, PushTotal = 38, ThudAt = 15, Rise = 12, Settled = 12, LoftTime = 64, DownTime = 62;
        public const float LoftHeight = 2.2f;
        const float Dt = 1f / 60f, Near = 0.85f, LungeFrom = 2.3f, LungeTo = 3.9f, LeapFrom = 2.35f, PushReach = 5.5f, PullTo = 1.3f, BladesUpTo = 1.25f;
        const int WishTime = 11, SlideTime = 16;

        public readonly Fighter[] P = { new Fighter(), new Fighter() };
        public int Tick, Stop, Winner = -1;
        /// <summary>Blade lock: frames it has run, who is winning (1 = Player 1 has it, -1 = Player 2), and frames since blades last met.</summary>
        public int LockT, SinceClash = 999;
        public float LockV;
        /// <summary>Unit vector to the right of the screen. Player 1 is kept on the left, so it follows the two of them round.</summary>
        public Vector2 Axis = Vector2.right;
        /// <summary>What happened since whoever draws this last emptied it.</summary>
        public readonly List<Event> Events = new List<Event>();

        public bool Over => Winner >= 0;
        public bool Locked => P[0].St == St.Lock;
        public float Gap => (P[1].Pos - P[0].Pos).magnitude;
        /// <summary>Away from the camera.</summary>
        public Vector2 Deep => new Vector2(-Axis.y, Axis.x);

        public Sim()
        {
            for (int i = 0; i < 2; i++)
            {
                P[i].Pos = new Vector2(i == 0 ? -1.9f : 1.9f, 0f);
                P[i].Face = new Vector2(i == 0 ? 1f : -1f, 0f);
            }
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>Buttons are Fighting.Pad bits: directions, Light = slash, Heavy, Special = the Force (hold, then a direction), Throw = sweep, Weave = guard, Dash = dodge.</summary>
        public void Step(int buttons0, int buttons1)
        {
            Tick++;
            for (int i = 0; i < 2; i++) Listen(P[i], Over ? 0 : i == 0 ? buttons0 : buttons1);
            if (Stop > 0) { Stop--; return; }
            SinceClash++;

            if (Locked) Wrestle();
            else
            {
                for (int i = 0; i < 2; i++) Act(i);
                if (!Over) Meet();
            }
            for (int i = 0; i < 2; i++) Slide(i);
            KeepApart();
            for (int i = 0; i < 2; i++) { Fence(i); Turn(i); Recover(P[i]); }

            var across = P[1].Pos - P[0].Pos;
            if (across.sqrMagnitude > 0.01f) Axis = Rotate(Axis, Mathf.Clamp(Vector2.SignedAngle(Axis, across) * 0.07f, -3.2f, 3.2f));
        }

        void Listen(Fighter f, int buttons)
        {
            int press = buttons & ~f.Held & (Pad.Light | Pad.Heavy | Pad.Throw | Pad.Dash);
            f.Changed = buttons ^ f.Held;
            f.Held = buttons;
            if (!f.Holds(Pad.Special)) f.Spent = 0;
            if (press != 0) { f.Wish = press; f.WishAge = 0; }
            else if (f.Wish != 0 && Stop == 0 && ++f.WishAge > WishTime) f.Wish = 0;
            if (!f.Holds(Pad.Weave)) f.Unguarded++;
        }

        static void Enter(Fighter f, St st, int dur = 0) { f.St = st; f.F = 0; f.Dur = dur; }
        /// <summary>Straight down onto their back.</summary>
        static void Drop(Fighter f) { Enter(f, St.Tripped, DownTime); f.F = 7; f.Hard = 1; }
        public static bool Forces(St s) => s >= St.Push && s <= St.Slam;
        void Say(Ev kind, int who) => Events.Add(new Event { Kind = kind, Who = who });
        Fighter Other(int i) => P[1 - i];
        Vector2 ToRival(int i) => (P[1 - i].Pos - P[i].Pos).normalized;

        Vector2 Stick(Fighter f)
        {
            float x = (f.Holds(Pad.R) ? 1f : 0f) - (f.Holds(Pad.L) ? 1f : 0f), y = (f.Holds(Pad.U) ? 1f : 0f) - (f.Holds(Pad.D) ? 1f : 0f);
            return (Axis * x + Deep * y).normalized;
        }

        // ---------------------------------------------------------------- what each of them does

        void Act(int i)
        {
            var f = P[i];
            f.F++;
            switch (f.St)
            {
                case St.Ready:
                    if (Over) { if (Winner == i && f.F > 24) Enter(f, St.Won); break; }
                    if (Begin(i) || Reach(i)) break;
                    if (f.Holds(Pad.Weave)) RaiseGuard(f); else Walk(i, 1f);
                    break;
                case St.Guard:
                    if (Over || !f.Holds(Pad.Weave) && f.F > 6) { Enter(f, St.Ready); break; }
                    if (!Begin(i) && !Reach(i)) Walk(i, 0.45f);
                    break;
                case St.Reach:
                    if (Over || !f.Holds(Pad.Special)) { Enter(f, St.Ready); break; }
                    if ((f.Changed & Pad.Weave) != 0 && f.Holds(Pad.Weave)) { f.Spent = 1; RaiseGuard(f); break; }
                    if (!Begin(i)) Choose(i);
                    break;
                case St.Attack: Swing(i); break;
                case St.Dodge:
                    if (f.F <= SlideTime) f.Vel = f.Way * Mathf.Lerp(9.6f, 4.5f, f.F / (float)SlideTime);
                    if (f.F >= DodgeTime || f.F > SlideTime && f.Wish != 0 && f.Wish != Pad.Dash) { f.Cool = 14; Enter(f, St.Ready); Begin(i); }
                    break;
                case St.Push: case St.Pull: case St.Lift: case St.Slam:
                    if (f.F == PushAt) Shove(i);
                    if (f.F >= PushTotal) Enter(f, St.Ready);
                    break;
                case St.Lofted:
                    if (f.F < f.Dur) break;
                    Say(Ev.Crash, i);
                    Stop = 4;
                    Hurt(i, 8f);
                    if (Over) f.F = 31; // already lying down
                    else { Enter(f, St.Tripped, DownTime); f.F = ThudAt; }
                    break;
                case St.Down: case St.Won: break;
                default: // Blocked, Recoil, Hurt, Stagger, Shoved, Pulled, Tripped
                    if (f.St == St.Tripped && f.F == ThudAt) { Say(f.Hard != 0 ? Ev.Crash : Ev.Thud, i); f.Hard = 0; }
                    if (f.St == St.Tripped && f.F >= f.Dur - Rise && Begin(i)) break; // straight into something, so sweeps can't be strung together
                    if (f.F < f.Dur) break;
                    if (f.Holds(Pad.Weave) && !Over) { Enter(f, St.Guard); f.F = 20; } // too late to count as a parry
                    else Enter(f, St.Ready);
                    break;
            }
        }

        void RaiseGuard(Fighter f)
        {
            Enter(f, St.Guard);
            f.Window = f.Unguarded > 24 ? 9 : 4; // hammering the button doesn't parry
            f.Unguarded = 0;
        }

        /// <summary>Start whatever was asked for in the last moments.</summary>
        bool Begin(int i)
        {
            var f = P[i];
            int wish = f.Wish;
            if (wish == 0 || Over) return false;
            float gap = Gap;
            if ((wish & Pad.Dash) != 0)
            {
                if (f.Cool > 0) return false;
                f.Wish = 0;
                if (f.Guard < DodgeCost) { Say(Ev.Tired, i); return false; }
                f.Guard -= DodgeCost; f.Rest = 0;
                var way = Stick(f);
                f.Way = way == Vector2.zero ? -ToRival(i) : way;
                Enter(f, St.Dodge);
                Say(Ev.Dodge, i);
                return true;
            }
            f.Wish = 0;
            if ((wish & Pad.Throw) != 0) Attack(i, Cut.Sweep);
            else Attack(i, (wish & Pad.Heavy) != 0 ? gap > LeapFrom ? Cut.Leap : Cut.Chop : gap > LungeFrom && gap < LungeTo ? Cut.Lunge : Cut.Slash);
            return true;
        }

        /// <summary>The Force button is held: hand up, if there is enough Force left.</summary>
        bool Reach(int i)
        {
            var f = P[i];
            if (!f.Holds(Pad.Special) || f.Spent != 0 || Over) return false;
            if (f.Force < PushCost) { f.Spent = 1; Say(Ev.Tired, i); return false; }
            Enter(f, St.Reach);
            Choose(i);
            return true;
        }

        /// <summary>Towards the other one pushes, away pulls, up lifts, down slams. The newest direction counts. One they were already
        /// walking in only does after a moment.</summary>
        void Choose(int i)
        {
            const int sides = Pad.L | Pad.R, all = sides | Pad.U | Pad.D;
            var f = P[i];
            if ((f.Changed & all) == 0 && f.F < Settled) return;
            int fresh = f.Changed & f.Held & all, way = fresh != 0 ? fresh : f.Held & all;
            if ((way & sides) != 0) way &= sides;
            if (way == 0 || (way & (way - 1)) != 0) return; // none, or two that cancel out
            bool right = Vector2.Dot(Axis, ToRival(i)) > 0f;
            f.Force -= PushCost;
            f.Spent = 1;
            Enter(f, way == Pad.U ? St.Lift : way == Pad.D ? St.Slam : way == Pad.R == right ? St.Push : St.Pull);
        }

        void Attack(int i, Cut cut)
        {
            var f = P[i];
            Enter(f, St.Attack);
            f.Cut = (int)cut;
            f.Met = 0;
            f.Wish = 0;
            if (cut == Cut.Leap) f.Way = ToRival(i) * Mathf.Clamp(Gap - 1.45f, 0f, 3.2f) / ((f.Move.Startup - LiftOff) * Dt);
        }

        void Swing(int i)
        {
            var f = P[i];
            var m = f.Move;
            bool leap = f.Cut == (int)Cut.Leap;
            if (f.F == m.Startup - 5) Say(m.Heavy || f.Cut == (int)Cut.Spin || f.Sweeping ? Ev.HeavySwing : Ev.Swing, i);
            if (leap)
            {
                if (f.F == LiftOff) Say(Ev.Leap, i);
                if (f.F == m.Startup) Say(Ev.Land, i);
                f.Vel = f.F > LiftOff && f.F <= m.Startup ? f.Way : f.Vel * 0.7f;
                if (Gap < 1.2f) f.Vel = Vector2.zero;
            }
            else
            {
                int from = m.Startup / 3, frames = m.Startup + 1 - from;
                if (f.F > from && f.F <= m.Startup + 1) f.Vel = Gap > 1.15f ? f.Face * (m.Step / (frames * Dt)) : Vector2.zero;
            }
            if (Over && f.F > m.Startup + m.Active + 6) { Enter(f, St.Ready); return; }

            // Tapping on carries the cuts from one into the next, or into a chop or a sweep after the second.
            if (f.F > m.Startup + m.Active + 1 && f.Wish != 0)
            {
                if ((f.Wish & Pad.Light) != 0 && m.Next >= 0) { Attack(i, (Cut)m.Next); return; }
                if ((f.Wish & Pad.Heavy) != 0 && f.Cut == (int)Cut.Backhand) { Attack(i, Cut.Chop); return; }
                if ((f.Wish & Pad.Throw) != 0 && f.Cut == (int)Cut.Backhand) { Attack(i, Cut.Sweep); return; }
            }
            if (f.F >= m.Total) Enter(f, St.Ready);
        }

        void Walk(int i, float speed)
        {
            var f = P[i];
            var way = Stick(f);
            float ahead = Vector2.Dot(way, ToRival(i));
            f.Vel = Vector2.MoveTowards(f.Vel, way * speed * (ahead > 0f ? Mathf.Lerp(2.9f, 3.4f, ahead) : Mathf.Lerp(2.9f, 2.4f, -ahead)), 0.55f);
        }

        // ---------------------------------------------------------------- blades meeting

        /// <summary>Is the other one within this many degrees and metres of where they're facing?</summary>
        bool Reaches(int i, float reach, float arc) => Gap <= reach && Vector2.Angle(P[i].Face, ToRival(i)) <= arc;

        void Meet()
        {
            Fighter a = P[0], b = P[1];
            if (Crossing(a, b) && Reaches(0, 2.3f, 60f) && Reaches(1, 2.3f, 60f)) { Clash(); return; }
            // Both looked at before either is dealt with, so nobody has the edge for being first.
            bool hit0 = Lands(0), hit1 = Lands(1);
            if (hit0) Strike(0);
            if (hit1 && !Over) Strike(1);
        }

        static bool Crossing(Fighter a, Fighter b)
        {
            bool Close(Fighter f) => f.St == St.Attack && !f.Sweeping && f.Met == 0 && f.F > f.Move.Startup - 6 && f.F <= f.Move.Startup + f.Move.Active;
            return Close(a) && Close(b) && (a.Cutting || b.Cutting);
        }

        bool Lands(int i)
        {
            Fighter f = P[i], o = Other(i);
            return f.Cutting && f.Met == 0 && !o.Untouchable && !o.Airborne && !o.Floored && o.High <= BladesUpTo && Reaches(i, f.Move.Reach, f.Move.Arc);
        }

        void Strike(int i)
        {
            Fighter f = P[i], o = Other(i);
            var m = f.Move;
            var away = ToRival(i);
            bool sweep = f.Sweeping, parried = o.St == St.Guard && o.F <= o.Window;
            if (o.Guarding && (parried || !sweep) && Vector2.Angle(o.Face, -away) < 85f)
            {
                f.Met = 2;
                if (parried)
                {
                    o.Cut = f.Cut;
                    o.Guard = Mathf.Min(Full, o.Guard + 20f);
                    o.Force = Mathf.Min(Full, o.Force + 15f);
                    Enter(f, St.Stagger, 38);
                    f.Vel = -away * 2.2f;
                    Stop = 12;
                    Say(Ev.Parry, 1 - i);
                    return;
                }
                o.Cut = f.Cut;
                o.Guard -= m.Wear;
                o.Rest = 0;
                o.Force = Mathf.Min(Full, o.Force + 3f);
                o.Vel = away * m.Knock * 0.7f;
                f.Vel = -away * 1.2f;
                Stop = m.Stop / 2 + 1;
                if (o.Guard <= 0f)
                {
                    o.Guard = 40f;
                    Enter(o, St.Stagger, 54);
                    Say(Ev.Break, 1 - i);
                }
                else
                {
                    Enter(o, St.Blocked, m.BlockStun);
                    Say(m.Heavy ? Ev.HeavyBlock : Ev.Block, 1 - i);
                }
                return;
            }
            f.Met = 1;
            f.Force = Mathf.Min(Full, f.Force + 8f);
            bool caught = o.St == St.Attack && o.F <= o.Move.Startup, falling = o.St == St.Lofted; // caught winding up, or out of the air
            Hurt(1 - i, m.Damage * (caught ? 1.2f : 1f));
            o.Cut = f.Cut;
            o.Vel = away * m.Knock;
            Stop = m.Stop;
            Say(sweep ? Ev.Trip : m.Damage > 10f ? Ev.HeavyHit : Ev.Hit, 1 - i);
            if (Over) return;
            if (falling) Drop(o); else Enter(o, sweep ? St.Tripped : St.Hurt, m.Stun);
        }

        void Hurt(int i, float damage)
        {
            var f = P[i];
            f.Hp = Mathf.Max(0f, f.Hp - damage);
            f.Wish = 0;
            if (f.Hp > 0f) return;
            Winner = 1 - i;
            Enter(f, St.Down);
            Say(Ev.Ko, i);
        }

        void Clash()
        {
            bool again = SinceClash < 110 || P[0].Move.Heavy && P[1].Move.Heavy;
            SinceClash = 0;
            Stop = 7;
            for (int i = 0; i < 2; i++)
            {
                P[i].Met = 2;
                P[i].Wish = 0;
                P[i].Vel = again ? Vector2.zero : -ToRival(i) * 3.4f;
                Enter(P[i], again ? St.Lock : St.Recoil, again ? 0 : 17);
            }
            LockT = 0; LockV = 0f;
            Say(again ? Ev.Lock : Ev.Clash, 0);
        }

        /// <summary>Blades locked: whoever hammers slash fastest shoves the other off.</summary>
        void Wrestle()
        {
            LockT++;
            for (int i = 0; i < 2; i++)
            {
                var f = P[i];
                f.F++;
                if ((f.Wish & (Pad.Light | Pad.Heavy)) != 0) { LockV += i == 0 ? 0.12f : -0.12f; Say(Ev.Strain, i); }
                f.Wish = 0;
                // Drawn together, and leaning towards whoever is losing.
                f.Vel = ToRival(i) * ((Gap - 1.3f) * 4f) + (P[1].Pos - P[0].Pos).normalized * LockV * 0.8f;
            }
            if (Mathf.Abs(LockV) < 1f && LockT < LockTime) return;
            Say(Ev.Unlock, LockV >= 0f ? 0 : 1);
            bool even = Mathf.Abs(LockV) < 0.1f;
            for (int i = 0; i < 2; i++)
            {
                bool won = !even && LockV > 0f == (i == 0);
                P[i].Vel = -ToRival(i) * (won ? 0.5f : 5.5f);
                Enter(P[i], won ? St.Ready : even ? St.Recoil : St.Stagger, won ? 0 : even ? 20 : 46);
            }
            Stop = 5;
        }

        /// <summary>The push, pull, lift or slam itself.</summary>
        void Shove(int i)
        {
            Fighter f = P[i], o = Other(i);
            var how = f.St;
            Say(how == St.Pull ? Ev.Pull : how == St.Lift ? Ev.Lift : how == St.Slam ? Ev.Slam : Ev.Push, i);
            if (Gap > PushReach || Vector2.Angle(f.Face, ToRival(i)) > 30f || o.Untouchable || o.Floored || how == St.Lift && o.St == St.Lofted) return;
            var away = ToRival(i);
            if (o.Forcing && Mathf.Abs(o.F - PushAt) < 6) // against each other
            {
                for (int k = 0; k < 2; k++) { Enter(P[k], St.Recoil, 22); P[k].Vel = -ToRival(k) * 5f; }
                Say(Ev.Pushed, 1 - i);
                return;
            }
            if (o.St == St.Guard && o.F <= o.Window) { o.Force = Mathf.Min(Full, o.Force + 25f); Say(Ev.Parry, 1 - i); return; } // held off
            var drag = -away * (Mathf.Max(0f, Gap - PullTo) * 7.2f); // comes to rest right in front of whoever pulls
            if (o.Guarding)
            {
                o.Guard = Mathf.Max(1f, o.Guard - 30f);
                o.Rest = 0;
                o.Vel = how == St.Pull ? drag * 0.6f : away * (how == St.Push ? 6f : 1.5f);
                Enter(o, St.Blocked, 24);
            }
            else
            {
                bool flying = o.Airborne || o.St == St.Lofted;
                switch (how)
                {
                    case St.Push:
                        Hurt(1 - i, flying ? 12f : 5f);
                        o.Vel = away * (flying ? 13f : 11.5f);
                        if (!Over) Enter(o, St.Shoved, flying ? 44 : 34);
                        break;
                    case St.Pull: // no harm in it, but it leaves time for a slash
                        Hurt(1 - i, flying ? 12f : 0f);
                        o.Vel = drag;
                        if (!Over) Enter(o, St.Pulled, flying ? 48 : 40);
                        break;
                    case St.Lift: // the fall is what hurts
                        o.Wish = 0;
                        o.Vel = away * 2f;
                        Enter(o, St.Lofted, LoftTime);
                        break;
                    default:
                        Hurt(1 - i, flying ? 16f : 8f);
                        o.Vel = Vector2.zero;
                        if (!Over) Drop(o);
                        break;
                }
            }
            Stop = 3;
            Say(Ev.Pushed, 1 - i);
        }

        // ---------------------------------------------------------------- moving about

        void Slide(int i)
        {
            var f = P[i];
            f.Pos += f.Vel * Dt;
            bool drives = f.St == St.Ready || f.St == St.Guard || f.St == St.Lock || f.St == St.Dodge && f.F <= SlideTime;
            if (!drives) f.Vel *= f.St == St.Shoved ? 0.93f : 0.88f;
        }

        void KeepApart()
        {
            if (P[0].Airborne || P[1].Airborne) return;
            var d = P[1].Pos - P[0].Pos;
            float gap = d.magnitude;
            bool legs = P[0].St == St.Tripped || P[1].St == St.Tripped; // on the floor between them: don't stand on those
            float near = legs ? 1.4f : Near;
            if (gap >= near || Over) return;
            var n = gap > 0.001f ? d / gap : Axis;
            float apart = legs ? Mathf.Min(0.05f, near - gap) : near - gap;
            P[0].Pos -= n * apart * 0.5f;
            P[1].Pos += n * apart * 0.5f;
        }

        void Fence(int i)
        {
            var f = P[i];
            if (f.St == St.Tripped || f.St == St.Lofted) // they lie with their head away from the other one: not across the kerb
            {
                var head = f.Pos - f.Face * (f.St == St.Tripped ? 1.2f : 1.75f);
                f.Pos -= head.normalized * (Mathf.Max(0f, head.magnitude - Ring) * 0.16f);
            }
            float out_ = f.Pos.magnitude;
            if (out_ <= Ring) return;
            var n = f.Pos / out_;
            float into = Vector2.Dot(f.Vel, n);
            f.Pos = n * Ring;
            if (into > 0f) f.Vel -= n * into;
            if (f.St != St.Shoved || into < 2.5f) return;
            f.Vel = -n * 2.4f;
            Hurt(i, 8f);
            Stop = 6;
            Say(Ev.Wall, i);
            if (!Over) Enter(f, St.Stagger, 36);
        }

        void Turn(int i)
        {
            var f = P[i];
            float most;
            switch (f.St)
            {
                case St.Attack: most = f.F <= f.Move.Track ? 7f : f.F > f.Move.Startup + f.Move.Active ? 1.5f : 0f; break;
                case St.Push: case St.Pull: case St.Lift: case St.Slam: most = f.F < PushAt - 4 ? 6f : 0f; break;
                case St.Stagger: most = 3f; break;
                case St.Down: case St.Won: case St.Lofted: return;
                case St.Tripped: if (f.F < f.Dur - 16) return; most = 7f; break;
                default: most = 11f; break;
            }
            f.Face = Rotate(f.Face, Mathf.Clamp(Vector2.SignedAngle(f.Face, ToRival(i)), -most, most));
        }

        void Recover(Fighter f)
        {
            if (f.Cool > 0) f.Cool--;
            if (++f.Rest > 45 && f.St != St.Blocked) f.Guard = Mathf.Min(Full, f.Guard + (f.St == St.Guard ? 0.2f : 0.55f));
            f.Force = Mathf.Min(Full, f.Force + 0.09f);
        }

        /// <summary>Anticlockwise seen from above, in degrees.</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c).normalized;
        }

        // ---------------------------------------------------------------- as numbers

        /// <summary>How many numbers Save writes.</summary>
        public const int Size = 8 + 2 * 25;

        class Row
        {
            public float[] D; public int At; public bool Loading;
            public void Do(ref float v) { if (Loading) v = D[At]; else D[At] = v; At++; }
            public void Do(ref int v) { if (Loading) v = (int)D[At]; else D[At] = v; At++; }
            public void Do(ref Vector2 v) { Do(ref v.x); Do(ref v.y); }
        }

        readonly Row row = new Row();

        public void Save(float[] into, int at) => Go(into, at, false);
        public void Load(float[] from, int at) => Go(from, at, true);

        void Go(float[] d, int at, bool loading)
        {
            row.D = d; row.At = at; row.Loading = loading;
            row.Do(ref Tick); row.Do(ref Stop); row.Do(ref Winner); row.Do(ref LockT); row.Do(ref SinceClash); row.Do(ref LockV); row.Do(ref Axis);
            foreach (var f in P)
            {
                int st = (int)f.St;
                row.Do(ref f.Pos); row.Do(ref f.Vel); row.Do(ref f.Face); row.Do(ref f.Way);
                row.Do(ref st); row.Do(ref f.F); row.Do(ref f.Dur); row.Do(ref f.Cut); row.Do(ref f.Met);
                row.Do(ref f.Hp); row.Do(ref f.Guard); row.Do(ref f.Force);
                row.Do(ref f.Held); row.Do(ref f.Wish); row.Do(ref f.WishAge); row.Do(ref f.Rest); row.Do(ref f.Cool); row.Do(ref f.Unguarded); row.Do(ref f.Window); row.Do(ref f.Spent); row.Do(ref f.Hard);
                f.St = (St)st;
            }
        }
    }
}
