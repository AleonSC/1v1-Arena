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
        /// <summary>Throwing the blade, and waiting for it to come back.</summary>
        Toss,
        /// <summary>What becomes of the other one: flying back, dragged along, or thrown into the air to land on their back.</summary>
        Shoved, Pulled, Lofted,
        /// <summary>Swept off their feet: on their back, and up again. Nothing hits them until they stand or do something.</summary>
        Tripped,
        /// <summary>The special move. Unleash: gathering it while the other one can't move, then a dash with the blade out. If that lands,
        /// the rest plays by itself: Finish for whoever does it, Caught for the other one, both on the same clock.</summary>
        Unleash, Finish, Caught,
        Lock, Down, Won,
    }

    /// <summary>Something to be seen and heard.</summary>
    public enum Ev { Swing, HeavySwing, Leap, Land, Hit, HeavyHit, Block, HeavyBlock, Parry, Break, Clash, Lock, Strain, Unlock, Push, Pushed, Wall, Dodge, Tired, Ko, Trip, Thud, Pull, Lift, Slam, Crash, Charged, Unleash, Rush, Toss, Catch, Sever }

    public struct Event
    {
        public Ev Kind;
        /// <summary>Who did it. For Hit, Block, Pushed, Trip and Sever: who it was done to.</summary>
        public int Who;
    }

    /// <summary>What a blade can take off somebody in hard mode, a bit each. They hold the saber in the right hand.</summary>
    public static class Part
    {
        public const int LeftArm = 1, RightArm = 2, LeftLeg = 4, RightLeg = 8, Head = 16, Arms = LeftArm | RightArm, Legs = LeftLeg | RightLeg;
        /// <summary>How many different ones there are: bits 0 to 4.</summary>
        public const int Count = 5;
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
        /// <summary>Fills up with damage dealt and taken. Full, it's good for one special move.</summary>
        public float Meter;
        /// <summary>Buttons down, the last one pressed and how long ago, frames since the guard bar was used and since the guard was let down.</summary>
        public int Held, Wish, WishAge, Rest, Unguarded = 99;
        /// <summary>Frames until the next dodge, how many of the guard's first frames parry, what has to be let go before the Force does anything more (1 = its button, 2 = the right stick), and 1 if they are about to hit the floor hard.</summary>
        public int Cool, Window, Spent, Hard;
        /// <summary>Frames since slash or heavy last went down: both at nearly the same time is the special move.</summary>
        public int Near = 99;
        /// <summary>Buttons that went down or up in this very frame.</summary>
        public int Changed;
        /// <summary>Where their blade is: 0 = in their hands, 1 = thrown and on its way out, 2 = coming back. For how long it has been, its middle over the floor, and which way it was thrown.</summary>
        public int Aloft, Flown;
        public Vector2 Blade, Line;
        /// <summary>Hard mode: what they have lost (see Part), frames they go on bleeding, and where a one-armed swing is between two frames: every fifth is skipped.</summary>
        public int Lost, Bleed, Slow;

        public Move Move => Move.All[Cut];
        public bool Holds(int bit) => (Held & bit) != 0;
        public bool Cutting => St == St.Attack && F > Move.Startup && F <= Move.Startup + Move.Active;
        /// <summary>Off the ground in the middle of a leap, where only a push gets at them.</summary>
        public bool Airborne => St == St.Attack && Cut == (int)Saber.Cut.Leap && F > Sim.LiftOff && F < Move.Startup - 5;
        public bool Untouchable => St == St.Dodge && F >= 2 && F <= 14 || St == St.Unleash && F <= Sim.RushTo;
        /// <summary>Using the Force: Push, Pull, Lift or Slam.</summary>
        public bool Forcing => Sim.Forces(St);
        /// <summary>How far they have been thrown into the air, in metres. Blades only reach them low down, as they fall.</summary>
        public float High => St == St.Lofted ? 4f * Sim.LoftHeight * (F / (float)Dur) * (1f - F / (float)Dur) : 0f;
        public bool Floored => St == St.Down || St == St.Tripped;
        /// <summary>This attack stays low: it goes under other blades, and under any guard but a low one.</summary>
        public bool Sweeping => St == St.Attack && Cut == (int)Saber.Cut.Sweep;
        /// <summary>A leg short: down on one knee.</summary>
        public bool Lame => (Lost & Part.Legs) != 0;
        /// <summary>Without the off arm there is no hand left for the Force, and only one on the hilt to guard with. Without the sword arm the saber is in the other hand: slower and weaker.</summary>
        public bool NoOffArm => (Lost & Part.LeftArm) != 0;
        public bool NoSwordArm => (Lost & Part.RightArm) != 0;
        public bool Guarding => St == St.Guard || St == St.Blocked && Holds(Pad.Weave);
        /// <summary>How high they hold their guard, for as long as up or down is held: 1 = high, 0 = mid, -1 = low.</summary>
        public int Level => (Holds(Pad.U) ? 1 : 0) - (Holds(Pad.D) ? 1 : 0);
    }

    /// <summary>
    /// The rules of the saber duel, 60 frames a second. Nothing in here is drawn. The whole state fits in a row of
    /// numbers (Save and Load), so the online joiner can be put right 30 times a second and play on by itself in between.
    ///
    /// Slashes are quick and beat sidesteps. Heavy blows, lunges and the Force beat a raised guard but can be stepped round.
    /// A sweep goes under a guard, unless that is held low, but it's slow, and a leap goes over it.
    /// A guard is high, mid or low. High takes the weight out of blows from above, which come down over a low one. Everything else
    /// wears down a guard that isn't mid faster.
    /// A thrown blade can be blocked, parried or dodged. Whoever threw it can do nothing at all until it is back.
    /// A guard raised at the last moment parries anything, and leaves the attacker open.
    /// The special move can be dodged, parried or, by a guard that is nearly full, blocked. After a cut that landed there's no time for any of that.
    /// Hard mode adds one thing: a cut that lands on someone who is wide open, and hurt already, takes off a limb (see Severs).
    /// </summary>
    public class Sim
    {
        public const float Full = 100f, Ring = 4.4f, PushCost = 50f, DodgeCost = 15f;
        public const int LiftOff = 9, LockTime = 190, LockReady = 45, DodgeTime = 25, PushAt = 15, PushTotal = 38, ThudAt = 15, Rise = 12, Settled = 12, LoftTime = 64, DownTime = 62, TossAt = 16, TossTime = 33, CatchTime = 8;
        public const float LoftHeight = 2.2f;
        const float Dt = 1f / 60f, Near = 0.85f, LungeFrom = 2.3f, LungeTo = 3.9f, LeapFrom = 2.35f, PushReach = 5.5f, PullTo = 1.3f, BladesUpTo = 1.25f, TossWide = 0.5f;
        /// <summary>How far ahead of its middle a thrown blade cuts: it spins like a wheel.</summary>
        public const float TossReach = 0.9f;
        const int WishTime = 11, SlideTime = 16;
        const float WellMet = 0.5f, IllMet = 1.5f;

        /// <summary>Hard mode: how low their health has to be for a cut to take the first limb, and the ones after it.</summary>
        public const float FirstLimb = 60f, NextLimb = 30f;
        /// <summary>What a stump bleeds, in health a second, and for how many frames. It never kills by itself.</summary>
        public const float BleedRate = 1f;
        public const int BleedTime = 360;
        /// <summary>One hand on the hilt: what a guard wears more. The wrong hand: what is left of the damage. On one knee: of walking, and of the step in an attack.</summary>
        const float LooseGuard = 1.5f, WrongHand = 0.75f, Hobble = 0.4f, Lurch = 0.3f;
        /// <summary>How long the picture freezes when something comes off.</summary>
        const int SeverStop = 18;

        /// <summary>The special move: how long the other one is frozen, when the dash is over, and all of it if it doesn't land.</summary>
        public const int FlashTime = 36, RushTo = 58, UnleashTime = 96;
        /// <summary>If it lands: when the other one is lifted, the leap after them, hitting the floor, coming down, and the end.</summary>
        public const int HoistAt = 90, UpAt = 119, CrashAt = 174, DownAt = 182, FinishTime = 222;
        const float StormWear = 60f, CrashDamage = 8f;
        /// <summary>Its blows: the frame, which cut it is, damage, and how long the picture freezes.</summary>
        public static readonly (int At, Cut Cut, float Damage, int Stop)[] Blows =
        {
            (0, Cut.Lunge, 4f, 12), (19, Cut.Slash, 3f, 5), (37, Cut.Backhand, 3f, 5), (62, Cut.Spin, 5f, 10),
            (136, Cut.Slash, 4f, 7), (148, Cut.Backhand, 4f, 7), (166, Cut.Chop, 5f, 13),
        };
        /// <summary>How far apart they are during it.</summary>
        static readonly (int At, float Gap)[] spacing = { (0, 1.5f), (19, 1.45f), (56, 1.45f), (62, 1.5f), (78, 2.3f), (UpAt, 2.3f), (134, 1.3f), (166, 1.25f), (DownAt, 1.75f) };

        public readonly Fighter[] P = { new Fighter(), new Fighter() };
        /// <summary>Hard mode.</summary>
        public bool Maims;
        public int Tick, Stop, Winner = -1;
        /// <summary>The Winner when both go down in the same frame.</summary>
        public const int Draw = 2;
        /// <summary>Blade lock: frames it has run, who is winning (1 = Player 1 has it, -1 = Player 2), and frames since blades last met.</summary>
        public int LockT, SinceClash = 999;
        public float LockV;
        /// <summary>Unit vector to the right of the screen. Player 1 is kept on the left, so it follows the two of them round.</summary>
        public Vector2 Axis = Vector2.right;
        /// <summary>What happened since whoever draws this last emptied it.</summary>
        public readonly List<Event> Events = new List<Event>();

        public bool Over => Winner >= 0;
        public bool Locked => P[0].St == St.Lock;
        /// <summary>Whoever is gathering a special move while everything else stands still, or -1.</summary>
        public int Star => P[0].St == St.Unleash && P[0].F < FlashTime ? 0 : P[1].St == St.Unleash && P[1].F < FlashTime ? 1 : -1;
        /// <summary>Whoever has landed one, for as long as it plays, or -1.</summary>
        public int Finisher => P[0].St == St.Finish ? 0 : P[1].St == St.Finish ? 1 : -1;
        /// <summary>This one doesn't move right now.</summary>
        public bool Still(int i) => Stop > 0 || Star == 1 - i;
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

        /// <summary>Buttons are Fighting.Pad bits: directions, Light = slash, Heavy, Throw = sweep, Weave = guard (with up or down: high or low), Dash = dodge, Aim = use the Force that way,
        /// Special = raise a hand for it (with the guard up: throw the blade).</summary>
        public void Step(int buttons0, int buttons1)
        {
            Tick++;
            for (int i = 0; i < 2; i++) Listen(P[i], Over ? 0 : i == 0 ? buttons0 : buttons1);
            if (Stop > 0) { Stop--; return; }
            SinceClash++;

            int star = Star;
            if (star >= 0) { Act(star); if (P[star].F == FlashTime) Thaw(1 - star); }
            else if (Finisher >= 0) { Perform(Finisher); for (int i = 0; i < 2; i++) Fly(i); } // home, if it was still out
            else if (Locked) Wrestle();
            else
            {
                for (int i = 0; i < 2; i++) Act(i);
                for (int i = 0; i < 2; i++) Fly(i);
                if (!Over) Meet();
            }
            bool alone = star >= 0 || Finisher >= 0;
            for (int i = 0; i < 2; i++) if (!alone) Slide(i);
            if (!alone) KeepApart();
            for (int i = 0; i < 2; i++)
            {
                Fence(i);
                if (star != 1 - i) Turn(i);
                if (!alone) Recover(P[i]);
            }

            var across = P[1].Pos - P[0].Pos;
            if (across.sqrMagnitude > 0.01f) Axis = Rotate(Axis, Mathf.Clamp(Vector2.SignedAngle(Axis, across) * 0.07f, -3.2f, 3.2f));
        }

        void Listen(Fighter f, int buttons)
        {
            int press = buttons & ~f.Held & (Pad.Light | Pad.Heavy | Pad.Throw | Pad.Dash);
            f.Changed = buttons ^ f.Held;
            f.Held = buttons;
            if (!f.Holds(f.Spent == 2 ? Pad.Aim : Pad.Special)) f.Spent = 0;
            f.Near++;
            if ((press & (Pad.Light | Pad.Heavy)) != 0)
            {
                if (f.Near <= 7 && f.Meter >= Full && f.Holds(Pad.Light) && f.Holds(Pad.Heavy)) press |= Pad.Light | Pad.Heavy;
                f.Near = 0;
                if ((press & Pad.Light) != 0 && (press & Pad.Heavy) != 0 && f.Meter < Full) press = Pad.Heavy;
            }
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

        /// <summary>Is a guard at this level in the way of a cut at all?</summary>
        public static bool Covers(int level, int cut) => cut == (int)Cut.Sweep ? level < 0 : level >= 0 || !Move.All[cut].Heavy;
        /// <summary>How much more, or less, a cut wears down a guard at this level.</summary>
        static float Strain(int level, int cut) => level == 0 || cut == (int)Cut.Sweep ? 1f : Move.All[cut].Heavy ? WellMet : IllMet;

        Vector2 Stick(Fighter f)
        {
            float x = (f.Holds(Pad.R) ? 1f : 0f) - (f.Holds(Pad.L) ? 1f : 0f), y = (f.Holds(Pad.U) ? 1f : 0f) - (f.Holds(Pad.D) ? 1f : 0f);
            return (Axis * x + Deep * y).normalized;
        }

        // ---------------------------------------------------------------- what each of them does

        void Act(int i)
        {
            var f = P[i];
            if (f.St == St.Attack && f.NoSwordArm && ++f.Slow >= 5) { f.Slow = 0; return; }
            f.F++;
            switch (f.St)
            {
                case St.Ready:
                    if (Over) { if (Winner == i && f.F > 24) Enter(f, St.Won); break; }
                    if (Begin(i) || Reach(i)) break;
                    if (f.Holds(Pad.Weave) && f.Aloft == 0) RaiseGuard(f); else Walk(i, 1f);
                    break;
                case St.Guard:
                    if (Over || !f.Holds(Pad.Weave) && f.F > 6) { Enter(f, St.Ready); break; }
                    if (!Begin(i) && !Reach(i)) Walk(i, 0.45f);
                    break;
                case St.Reach:
                    if (Over || !f.Holds(Pad.Special | Pad.Aim)) { Enter(f, St.Ready); break; }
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
                case St.Toss:
                    if (f.F == TossAt) Release(i);
                    if (f.F < TossAt || f.Aloft != 0) break;
                    if (f.Dur == 0) f.Dur = f.F + CatchTime;
                    if (f.F >= f.Dur) Rearm(f);
                    break;
                case St.Lofted:
                    if (f.F < f.Dur) break;
                    Say(Ev.Crash, i);
                    Stop = 4;
                    Hurt(i, 8f);
                    if (Over) f.F = 31; // already lying down
                    else { Enter(f, St.Tripped, DownTime); f.F = ThudAt; }
                    break;
                case St.Unleash:
                    if (f.F == FlashTime) Say(Ev.Rush, i);
                    if (f.F >= FlashTime && f.F <= RushTo && f.Met == 0) f.Vel = Gap > 1.55f ? f.Face * 13f : Vector2.zero;
                    if (f.F >= UnleashTime) Enter(f, St.Ready);
                    break;
                case St.Down: case St.Won: break;
                default: // Blocked, Recoil, Hurt, Stagger, Shoved, Pulled, Tripped
                    if (f.St == St.Tripped && f.F == ThudAt) { Say(f.Hard != 0 ? Ev.Crash : Ev.Thud, i); f.Hard = 0; }
                    if (f.St == St.Tripped && f.F >= f.Dur - Rise && Begin(i)) break; // straight into something, so sweeps can't be strung together
                    if (f.F >= f.Dur) Rearm(f);
                    break;
            }
        }

        /// <summary>Done with something. Behind the guard, if they are holding it.</summary>
        void Rearm(Fighter f)
        {
            if (f.Holds(Pad.Weave) && f.Aloft == 0 && !Over) { Enter(f, St.Guard); f.F = 20; } // too late to count as a parry
            else Enter(f, St.Ready);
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
            if (wish == 0 || Over || f.Aloft != 0) return false;
            float gap = Gap;
            if ((wish & Pad.Dash) != 0)
            {
                if (f.Cool > 0) return false;
                f.Wish = 0;
                if (f.Guard < DodgeCost || f.Lame) { Say(Ev.Tired, i); return false; }
                f.Guard -= DodgeCost; f.Rest = 0;
                var way = Stick(f);
                f.Way = way == Vector2.zero ? -ToRival(i) : way;
                Enter(f, St.Dodge);
                Say(Ev.Dodge, i);
                return true;
            }
            if (Storm(i)) return true;
            f.Wish = 0;
            if ((wish & Pad.Throw) != 0) Attack(i, Cut.Sweep);
            else Attack(i, (wish & Pad.Heavy) != 0 ? gap > LeapFrom && !f.Lame ? Cut.Leap : Cut.Chop : gap > LungeFrom && gap < LungeTo && !f.Lame ? Cut.Lunge : Cut.Slash);
            return true;
        }

        /// <summary>The Force button is held: hand up, if there is enough Force left. With the guard button held as well, the blade is thrown.
        /// The right stick needs no button, and works from behind a guard.</summary>
        bool Reach(int i)
        {
            var f = P[i];
            if (!f.Holds(Pad.Special | Pad.Aim) || f.Spent != 0 || Over || f.Aloft != 0) return false;
            if (f.Force < PushCost || f.NoOffArm) { Spend(f); Say(Ev.Tired, i); return false; }
            if (f.Holds(Pad.Weave) && f.Holds(Pad.Special))
            {
                f.Force -= PushCost;
                Spend(f);
                f.Wish = 0;
                f.Cut = (int)Cut.Throw;
                Enter(f, St.Toss);
                return true;
            }
            Enter(f, St.Reach);
            Choose(i);
            return true;
        }

        static void Spend(Fighter f) => f.Spent = f.Holds(Pad.Special) ? 1 : 2;

        /// <summary>Towards the other one pushes, away pulls, up lifts, down slams. The newest direction counts. With the button and the
        /// keys, one they were already walking in only does after a moment.</summary>
        void Choose(int i)
        {
            const int sides = Pad.L | Pad.R;
            var f = P[i];
            int changed = f.Changed >> Pad.AimBy & Pad.Ways, held = f.Held >> Pad.AimBy & Pad.Ways;
            if ((f.Changed & Pad.Special) != 0) changed &= f.Changed; // the button only just went down: it turned walking into aiming
            if (changed == 0 && f.Holds(Pad.Special) && f.F < Settled) return;
            int fresh = changed & held, way = fresh != 0 ? fresh : held;
            if ((way & sides) != 0) way &= sides;
            if (way == 0 || (way & (way - 1)) != 0) return; // none, or two that cancel out
            bool right = Vector2.Dot(Axis, ToRival(i)) > 0f;
            f.Force -= PushCost;
            Spend(f);
            Enter(f, way == Pad.U ? St.Lift : way == Pad.D ? St.Slam : way == Pad.R == right ? St.Push : St.Pull);
        }

        void Attack(int i, Cut cut)
        {
            var f = P[i];
            Enter(f, St.Attack);
            f.Cut = (int)cut;
            f.Met = 0;
            f.Wish = 0;
            f.Slow = 0;
            if (cut == Cut.Leap) f.Way = ToRival(i) * Mathf.Clamp(Gap - 1.45f, 0f, 3.2f) / ((f.Move.Startup - LiftOff) * Dt);
        }

        void Swing(int i)
        {
            var f = P[i];
            var m = f.Move;
            bool leap = f.Cut == (int)Cut.Leap;
            if ((f.Met == 1 || f.Met == 0 && f.F <= 8) && Storm(i)) return; // out of a cut that landed, or one that has only just begun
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
                if (f.F > from && f.F <= m.Startup + 1) f.Vel = Gap > 1.15f ? f.Face * (m.Step * (f.Lame ? Lurch : 1f) / (frames * Dt)) : Vector2.zero;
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
            if (f.St == St.Guard) way = Axis * Mathf.Round(Vector2.Dot(Axis, way)); // up and down are for the guard itself
            if (f.Lame) speed *= Hobble;
            float ahead = Vector2.Dot(way, ToRival(i));
            f.Vel = Vector2.MoveTowards(f.Vel, way * speed * (ahead > 0f ? Mathf.Lerp(2.9f, 3.4f, ahead) : Mathf.Lerp(2.9f, 2.4f, -ahead)), 0.55f);
        }

        // ---------------------------------------------------------------- throwing the blade

        /// <summary>How fast it goes on its way out (m/s), so many frames after it was let go.</summary>
        public static float TossSpeed(int flown) => Mathf.Lerp(12.5f, 5.5f, flown / (float)TossTime);

        void Release(int i)
        {
            var f = P[i];
            f.Aloft = 1; f.Flown = 0;
            f.Line = f.Face;
            f.Blade = f.Pos + f.Face * 0.7f;
            Say(Ev.Toss, i);
        }

        /// <summary>From here on it comes back.</summary>
        static void Recall(Fighter f) { f.Aloft = 2; f.Flown = 0; }

        void Fly(int i)
        {
            Fighter f = P[i], o = Other(i);
            if (f.Aloft == 0) return;
            f.Flown++;
            if (f.Aloft == 1)
            {
                if (f.St != St.Toss) { Recall(f); return; } // they were hit, and lost hold of it
                var to = o.Pos - f.Blade;
                if (Vector2.Dot(to, f.Line) > 0f && !o.Untouchable) f.Line = Rotate(f.Line, Mathf.Clamp(Vector2.SignedAngle(f.Line, to), -0.8f, 0.8f)); // the Force steers it a little
                f.Blade += f.Line * (TossSpeed(f.Flown) * Dt);
                if (f.Flown >= TossTime || f.Blade.magnitude > Ring) Recall(f);
                return;
            }
            var home = f.Pos - f.Blade;
            float step = (f.St == St.Toss ? Mathf.Min(18f, 5f + 0.7f * f.Flown) : 18f) * Dt;
            if (home.magnitude > 0.5f + step) { f.Blade += home.normalized * step; return; }
            f.Aloft = 0; f.Flown = 0;
            Say(Ev.Catch, i);
        }

        /// <summary>It only cuts on its way out, and goes back over their head.</summary>
        bool Cuts(int i)
        {
            Fighter f = P[i], o = Other(i);
            if (f.Aloft != 1 || o.Untouchable || o.Airborne || o.Floored || o.High > BladesUpTo) return false;
            var to = o.Pos - f.Blade;
            float ahead = Vector2.Dot(to, f.Line), aside = f.Line.x * to.y - f.Line.y * to.x;
            return ahead > -0.4f && ahead <= TossReach && Mathf.Abs(aside) <= TossWide;
        }

        // ---------------------------------------------------------------- blades meeting

        /// <summary>Is the other one within this many degrees and metres of where they're facing?</summary>
        bool Reaches(int i, float reach, float arc) => Gap <= reach && Vector2.Angle(P[i].Face, ToRival(i)) <= arc;

        void Meet()
        {
            Fighter a = P[0], b = P[1];
            if (Crossing(a, b) && Reaches(0, 2.3f, 60f) && Reaches(1, 2.3f, 60f)) { Clash(); return; }
            for (int i = 0; i < 2; i++) if (Charges(i)) { Charge(i); if (Finisher >= 0 || Locked) return; }
            if (a.Aloft == 1 && b.Aloft == 1 && (a.Blade - b.Blade).magnitude < 0.8f) // both thrown: they knock each other out of the air
            {
                Recall(a); Recall(b);
                Stop = 6;
                Say(Ev.Clash, 0);
                return;
            }
            // Both looked at before either is dealt with, so nobody has the edge for being first: they can even kill each other.
            bool hit0 = Lands(0) || Cuts(0), hit1 = Lands(1) || Cuts(1);
            Hit one = Swung(a), two = Swung(b);
            if (hit0) Strike(0, one);
            if (hit1) Strike(1, two);
        }

        /// <summary>What somebody is hitting with. Taken down beforehand: being hit themselves makes them drop it.</summary>
        struct Hit
        {
            public int Cut;
            public bool Thrown, Sweep;
            public float Weight;
        }

        static Hit Swung(Fighter f)
        {
            bool thrown = f.Aloft == 1;
            return new Hit { Cut = thrown ? (int)Cut.Throw : f.Cut, Thrown = thrown, Sweep = f.Sweeping, Weight = f.NoSwordArm ? WrongHand : 1f };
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

        void Strike(int i, Hit with)
        {
            Fighter f = P[i], o = Other(i);
            bool thrown = with.Thrown, sweep = with.Sweep;
            int cut = with.Cut;
            var m = Move.All[cut];
            var away = thrown ? f.Line : ToRival(i);
            if (thrown) Recall(f);
            bool parried = o.St == St.Guard && o.F <= o.Window;
            if (o.Guarding && (parried || Covers(o.Level, cut)) && Vector2.Angle(o.Face, -away) < 85f)
            {
                f.Met = 2;
                if (parried)
                {
                    o.Cut = cut;
                    o.Guard = Mathf.Min(Full, o.Guard + 20f);
                    o.Force = Mathf.Min(Full, o.Force + 15f);
                    Gain(1 - i, 12f);
                    Enter(f, St.Stagger, 38);
                    if (!thrown) f.Vel = -away * 2.2f;
                    Stop = 12;
                    Say(Ev.Parry, 1 - i);
                    return;
                }
                o.Cut = cut;
                o.Guard -= m.Wear * Strain(o.Level, cut) * (o.NoOffArm ? LooseGuard : 1f);
                o.Rest = 0;
                o.Force = Mathf.Min(Full, o.Force + 3f);
                o.Vel = away * m.Knock * 0.7f;
                if (!thrown) f.Vel = -away * 1.2f;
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
            bool open = o.St == St.Attack || o.St == St.Stagger;
            float damage = m.Damage * (caught ? 1.2f : 1f) * with.Weight;
            int off = Maims ? Severs(o, (Cut)cut, open, o.Hp - damage) : 0;
            Hurt(1 - i, damage);
            o.Cut = cut;
            o.Vel = away * m.Knock;
            Stop = m.Stop;
            Say(sweep ? Ev.Trip : m.Damage > 10f ? Ev.HeavyHit : Ev.Hit, 1 - i);
            if (off != 0) Sever(1 - i, off);
            if (o.Hp <= 0f) return;
            if (falling) Drop(o); else Enter(o, sweep ? St.Tripped : St.Hurt, m.Stun);
        }

        /// <summary>
        /// Hard mode: what this cut takes off them, or 0. left: the health they will have after it. The move picks the limb. The head only
        /// goes with the last blow, and only to a blade that comes from the side.
        /// </summary>
        static int Severs(Fighter o, Cut cut, bool open, float left)
        {
            if (left <= 0f && (cut == Cut.Slash || cut == Cut.Backhand || cut == Cut.Spin || cut == Cut.Throw)) return Part.Head;
            if (cut == Cut.Lunge) return 0; // goes in and out again
            if (left > 0f && (!open || left >= (o.Lost == 0 ? FirstLimb : NextLimb))) return 0;
            int first = cut == Cut.Sweep ? Part.RightLeg : cut == Cut.Slash || cut == Cut.Throw ? Part.LeftArm : Part.RightArm; // their left is where a slash comes from
            int other = (cut == Cut.Sweep ? Part.Legs : Part.Arms) ^ first;
            return (o.Lost & first) == 0 ? first : (o.Lost & other) == 0 ? other : 0;
        }

        /// <summary>Off it comes. Without any arms there is nothing left to fight with.</summary>
        void Sever(int i, int part)
        {
            var f = P[i];
            f.Lost |= part;
            f.Bleed = BleedTime;
            Stop = SeverStop;
            Say(Ev.Sever, i);
            if (f.Hp > 0f && (f.Lost & Part.Arms) == Part.Arms) Hurt(i, f.Hp);
        }

        void Hurt(int i, float damage)
        {
            var f = P[i];
            Gain(i, Mathf.Min(damage, f.Hp) * 0.7f);
            Gain(1 - i, Mathf.Min(damage, f.Hp));
            f.Hp = Mathf.Max(0f, f.Hp - damage);
            f.Wish = 0;
            if (f.Hp > 0f) return;
            Winner = Over ? Draw : 1 - i;
            Enter(f, St.Down);
            Say(Ev.Ko, i);
        }

        void Gain(int i, float much)
        {
            var f = P[i];
            if (Finisher >= 0 || f.Meter >= Full) return;
            f.Meter = Mathf.Min(Full, f.Meter + much);
            if (f.Meter >= Full) Say(Ev.Charged, i);
        }

        // ---------------------------------------------------------------- the special move

        /// <summary>Slash and heavy together with a full meter.</summary>
        bool Storm(int i)
        {
            var f = P[i];
            const int both = Pad.Light | Pad.Heavy;
            if ((f.Wish & both) != both || f.Meter < Full || f.Airborne || Over) return false;
            f.Wish = 0; f.Met = 0;
            f.Meter = 0f;
            f.Vel = Vector2.zero;
            Enter(f, St.Unleash);
            Say(Ev.Unleash, i);
            return true;
        }

        /// <summary>The other one can move again. Buttons hammered in the meantime don't count, but a guard may be up already.</summary>
        void Thaw(int i)
        {
            var f = P[i];
            f.Wish = 0;
            if (f.Holds(Pad.Weave) && f.Aloft == 0 && (f.St == St.Ready || f.St == St.Guard)) { Enter(f, St.Guard); f.F = 20; f.Unguarded = 0; } // no parry for that
        }

        bool Charges(int i)
        {
            Fighter f = P[i], o = Other(i);
            return f.St == St.Unleash && f.F > FlashTime + 4 && f.F <= RushTo && f.Met == 0 && Gap <= 1.9f && !o.Airborne && !o.Floored && o.High <= BladesUpTo;
        }

        /// <summary>The dash gets there.</summary>
        void Charge(int i)
        {
            Fighter f = P[i], o = Other(i);
            var away = ToRival(i);
            f.Met = 2;
            f.Vel = Vector2.zero;
            if (o.St == St.Unleash) { SinceClash = 0; Clash(); return; } // two of them: blades lock
            if (o.Untouchable || Vector2.Angle(f.Face, away) > 45f) { f.Vel = f.Face * 6f; return; }
            if (o.Guarding && Vector2.Angle(o.Face, -away) < 85f)
            {
                o.Cut = (int)Cut.Lunge;
                o.Rest = 0;
                if (o.St == St.Guard && o.F <= o.Window)
                {
                    Gain(1 - i, 12f);
                    Enter(f, St.Stagger, 50);
                    f.Vel = -away * 2.2f;
                    Stop = 14;
                    Say(Ev.Parry, 1 - i);
                    return;
                }
                if (o.Guard > StormWear)
                {
                    o.Guard -= StormWear;
                    o.Vel = away * 6f;
                    Stop = 9;
                    Enter(o, St.Blocked, 26);
                    Say(Ev.HeavyBlock, 1 - i);
                    return;
                }
                o.Guard = 40f; // not enough left to hold it
                Say(Ev.Break, 1 - i);
            }
            Enter(f, St.Finish);
            Enter(o, St.Caught);
            f.Wish = 0;
            Blow(i, 0);
        }

        void Blow(int i, int n)
        {
            var b = Blows[n];
            var o = Other(i);
            P[i].Cut = o.Cut = (int)b.Cut;
            o.Hp = Mathf.Max(1f, o.Hp - b.Damage); // the last word is for the floor
            Stop = b.Stop;
            Say(b.Stop > 9 ? Ev.HeavyHit : Ev.Hit, 1 - i);
        }

        /// <summary>One frame of the part that plays by itself.</summary>
        void Perform(int i)
        {
            Fighter f = P[i], o = Other(i);
            int t = ++f.F;
            if (Over) o.F++; else o.F = t;
            f.Wish = o.Wish = 0;

            // Side by side at the distance the moves were made for, and in from the edge.
            var ahead = ToRival(i);
            var mid = (f.Pos + o.Pos) * 0.5f;
            float far = mid.magnitude, gap = Mathf.Lerp(Gap, Spacing(t), 0.22f);
            if (far > 2f) mid -= mid * (Mathf.Min(0.03f, far - 2f) / far);
            Vector2 a = mid - ahead * (gap * 0.5f), b = mid + ahead * (gap * 0.5f);
            f.Vel = (a - f.Pos) * 60f; o.Vel = (b - o.Pos) * 60f;
            f.Pos = a; o.Pos = b;

            for (int n = 1; n < Blows.Length; n++) if (Blows[n].At == t) Blow(i, n);
            foreach (var b2 in Blows) if (b2.At - 6 == t) Say(b2.Stop > 9 ? Ev.HeavySwing : Ev.Swing, i);
            if (t == HoistAt) Say(Ev.Lift, i);
            else if (t == UpAt) Say(Ev.Leap, i);
            else if (t == DownAt) Say(Ev.Land, i);
            else if (t == CrashAt)
            {
                Say(Ev.Crash, 1 - i);
                Stop = 6;
                Hurt(1 - i, CrashDamage);
                if (Over) o.F = 31; // already lying down
            }
            if (t < FinishTime) return;
            f.Vel = o.Vel = Vector2.zero;
            Enter(f, St.Ready);
            if (!Over) { Enter(o, St.Tripped, DownTime); o.F = 24; }
        }

        static float Spacing(int t)
        {
            for (int n = 1; n < spacing.Length; n++)
                if (t < spacing[n].At) return Mathf.Lerp(spacing[n - 1].Gap, spacing[n].Gap, Mathf.SmoothStep(0f, 1f, (t - spacing[n - 1].At) / (float)(spacing[n].At - spacing[n - 1].At)));
            return spacing[spacing.Length - 1].Gap;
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

        const float LockPush = 0.08f;

        /// <summary>Blades locked: whoever hammers slash fastest shoves the other off. Not before LockReady, so that both see what's going on.</summary>
        void Wrestle()
        {
            LockT++;
            for (int i = 0; i < 2; i++)
            {
                var f = P[i];
                f.F++;
                if (LockT > LockReady && (f.Wish & (Pad.Light | Pad.Heavy)) != 0) { LockV += i == 0 ? LockPush : -LockPush; Say(Ev.Strain, i); }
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
                if (won) Gain(i, 10f);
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
                case St.Toss: most = f.F < TossAt - 2 ? 7f : 2f; break;
                case St.Stagger: most = 3f; break;
                case St.Unleash: most = f.F <= FlashTime ? 11f : f.F <= RushTo && f.Met == 0 ? 2f : 0f; break;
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
            if (f.Bleed <= 0 || Over) return;
            f.Bleed--;
            f.Hp = Mathf.Max(Mathf.Min(f.Hp, 1f), f.Hp - BleedRate * Dt);
        }

        /// <summary>Anticlockwise seen from above, in degrees.</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c).normalized;
        }

        // ---------------------------------------------------------------- as numbers

        /// <summary>How many numbers Save writes.</summary>
        public const int Size = 9 + 2 * 36;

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
            int maims = Maims ? 1 : 0;
            row.Do(ref maims);
            Maims = maims != 0;
            row.Do(ref Tick); row.Do(ref Stop); row.Do(ref Winner); row.Do(ref LockT); row.Do(ref SinceClash); row.Do(ref LockV); row.Do(ref Axis);
            foreach (var f in P)
            {
                int st = (int)f.St;
                row.Do(ref f.Pos); row.Do(ref f.Vel); row.Do(ref f.Face); row.Do(ref f.Way);
                row.Do(ref st); row.Do(ref f.F); row.Do(ref f.Dur); row.Do(ref f.Cut); row.Do(ref f.Met);
                row.Do(ref f.Hp); row.Do(ref f.Guard); row.Do(ref f.Force);
                row.Do(ref f.Held); row.Do(ref f.Wish); row.Do(ref f.WishAge); row.Do(ref f.Rest); row.Do(ref f.Cool); row.Do(ref f.Unguarded); row.Do(ref f.Window); row.Do(ref f.Spent); row.Do(ref f.Hard); row.Do(ref f.Near); row.Do(ref f.Meter);
                row.Do(ref f.Aloft); row.Do(ref f.Flown); row.Do(ref f.Blade); row.Do(ref f.Line);
                row.Do(ref f.Lost); row.Do(ref f.Bleed); row.Do(ref f.Slow);
                f.St = (St)st;
            }
        }
    }
}
