using System.Collections.Generic;
using UnityEngine;

namespace Posts.Sim
{
    /// <summary>What has just happened. Who did it, or to whom. N: which blow, and from which side (see Game.Kind, Game.Hand and Game.Num).</summary>
    public enum Ev
    {
        /// <summary>Y or A: something bigger is coming. N: 1 high, 2 low.</summary>
        Load,
        /// <summary>M: 1 if it only pretends, 2 if it came in place of another one.</summary>
        Throw,
        /// <summary>Who has been hit. M: 1 if it was a counter, 2 if it was the third jab in a row.</summary>
        Hit,
        /// <summary>Who has blocked it. M: the Went it was: Blocked, Aimed or Wrong.</summary>
        Block,
        /// <summary>Who wasn't there any more. M: 1 if it was close.</summary>
        Miss,
        Dodge, Hop,
        /// <summary>That was it for Who. N as above, or -1 if it was the time.</summary>
        Out,
        /// <summary>Into the lake.</summary>
        Splash,
        Sudden, Won,
        /// <summary>Who has been grabbed by the neck; who has got out of it (M: 1 if both of them had grabbed); and whose leg has been caught.</summary>
        Grab, Free, Catch,
    }

    public struct Event { public Ev Kind; public int Who, N, M; public Vector3 At, Way; }

    /// <summary>
    /// Two people on posts in a lake, face to face, in steps of a sixtieth of a second. Nothing here knows about the screen. The
    /// same two sticks always give the same fight.
    /// </summary>
    public sealed class Game
    {
        public readonly Fighter[] F = { new Fighter(0), new Fighter(1) };
        public readonly Pose[] Poses = { new Pose(), new Pose() };
        public readonly List<Event> Events = new List<Event>();

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        /// <summary>Seconds left on the clock.</summary>
        public float Left { get; private set; } = Rules.Seconds;
        /// <summary>Level when the time was up: the next one that lands wins.</summary>
        public bool Sudden { get; private set; }
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>For so many more steps nothing moves: that is how hard it was.</summary>
        public int Stop { get; private set; }
        /// <summary>False for whoever only plays along ahead of the host: they see things move, but nothing counts.</summary>
        public bool Judge = true;

        /// <summary>A blow and its side in one number. The first three kinds: 3 more for the right. The others: two numbers each, from 6 on.</summary>
        public static int Num(Blow kind, int hand) => kind <= Blow.Kick ? (int)kind + 3 * hand : (int)kind * 2 + hand;
        const int Most = (int)Blow.Catch * 2 + 1;
        public static Blow Kind(int n) { n = Mathf.Clamp(n, 0, Most); return (Blow)(n < 6 ? n % 3 : n / 2); }
        public static int Hand(int n) { n = Mathf.Clamp(n, 0, Most); return n < 6 ? n / 3 : n % 2; }

        public Game() { Pose(); }

        void Tell(Ev kind, int who, int n = 0, int m = 0, Vector3 at = default, Vector3 way = default) => Events.Add(new Event { Kind = kind, Who = who, N = n, M = m, At = at, Way = way });
        void Pose() { for (int i = 0; i < 2; i++) Stance.Set(F[i], Poses[i]); }

        /// <summary>Before it starts they only breathe.</summary>
        public void Wait()
        {
            for (int i = 0; i < 2; i++) Breathe(F[i], Rules.Frame);
            Pose();
        }

        static void Breathe(Fighter f, float dt) => f.Breath = Mathf.Repeat(f.Breath + dt * 0.42f, 1f);

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            // What has been pressed counts even while nothing moves
            Listen(F[0], a, Stop > 0 ? 0f : dt);
            Listen(F[1], b, Stop > 0 ? 0f : dt);
            if (Stop > 0) { Stop--; return; }
            Clock(dt);
            Move(F[0], dt);
            Move(F[1], dt);
            Loosen();
            for (int i = 0; i < 2; i++) Follow(F[i], F[1 - i], dt);
            Pose();
            if (Land()) Pose();
        }

        /// <summary>
        /// For a joiner, from what the host said last: what the first one has most likely done in the steps since, and what the second
        /// one does, with what they have pressed that the host doesn't know of yet. Nothing counts, and nothing is heard of it.
        /// </summary>
        public void Guess(int steps, Stick[] own, int count)
        {
            for (int k = 0; k < steps; k++) Alone(F[0], F[0].Held, k < Stop);
            for (int k = 0; k < count; k++) Alone(F[1], own[k], k < Stop);
            Stop = Mathf.Max(0, Stop - steps);
            Pose();
            Events.Clear();
        }

        void Alone(Fighter f, Stick s, bool still)
        {
            Listen(f, s, still ? 0f : Rules.Frame);
            if (still) return;
            Move(f, Rules.Frame);
            Follow(f, F[1 - f.Who], Rules.Frame);
        }

        void Clock(float dt)
        {
            if (Over || !Judge) return;
            Left = Mathf.Max(0f, Left - dt);
            if (Left > 0f) return;
            float more = F[0].Health - F[1].Health;
            if (Sudden) { Finish(-1); return; }
            // Rounded as it is on the screen: nobody loses by what can't be seen
            if (Mathf.CeilToInt(F[0].Health) != Mathf.CeilToInt(F[1].Health)) { Lose(F[more < 0f ? 0 : 1], -1, Vector3.zero); return; }
            Sudden = true;
            Left = Rules.Overtime;
            Tell(Ev.Sudden, 0);
        }

        void Finish(int winner)
        {
            if (Over) return;
            Over = true;
            Winner = winner;
            if (winner >= 0) F[winner].Won = 0f;
            Tell(Ev.Won, Mathf.Max(0, winner));
        }

        // ---------------------------------------------------------------- hands

        /// <summary>From buttons to a blow that waits for its turn.</summary>
        void Listen(Fighter f, Stick s, float dt)
        {
            bool left = s.Left && !f.Held.Left, right = s.Right && !f.Held.Right, high = s.High && !f.Held.High, low = s.Low && !f.Held.Low;
            f.Held = s;
            f.Pressed += new Vector2(dt, dt);
            float close = f.Act == Act.Held ? Rules.Struggle : Rules.Both;
            bool two = (left || right) && !s.Test && (left || f.Pressed.x <= close) && (right || f.Pressed.y <= close);
            if (left) f.Pressed.x = 0f;
            if (right) f.Pressed.y = 0f;
            if ((f.QueuedFor += dt) > Rules.Early) f.Queued = -1;
            if (f.Act == Act.Out || Over) { f.Loaded = 0; f.Queued = -1; return; }

            if (high || low)
            {
                f.Loaded = high ? 1 : 2; f.LoadLeft = Rules.Combo;
                if (f.Ready && !s.Block) Tell(Ev.Load, f.Who, f.Loaded);
            }
            else if (f.Loaded == 1 && s.High || f.Loaded == 2 && s.Low) f.LoadLeft = Rules.Combo; // for as long as it is held
            else if (f.Loaded != 0 && (f.LoadLeft -= dt) <= 0f) f.Loaded = 0;

            if (s.Fake && f.CanFake && (left || right || high || low))
            {
                // In place of the one that is coming. There is no time for two buttons: a hook or a kick alone comes from the other side
                var kind = f.Loaded == 1 ? Blow.Hook : f.Loaded == 2 ? Blow.Kick : Blow.Jab;
                int hand = left ? 0 : right ? 1 : 1 - f.Hand;
                if (kind != f.Limbs[f.Hand].Kind || hand != f.Hand) { Fake(f, kind, hand); return; }
            }
            if (!left && !right) return;
            if (two && f.Act != Act.Hop && !f.Flying) { Together(f); return; }
            if (s.Test) f.Queued = left ? 6 : 7;
            else f.Queued = (f.Loaded == 1 ? (int)Blow.Hook : f.Loaded == 2 ? (int)Blow.Kick : (int)Blow.Jab) + (left ? 0 : 3);
            f.QueuedFor = 0f;
            f.Loaded = 0;
        }

        /// <summary>Both punches at once. Nobody's fingers are that exact: the first of them may be on its way already.</summary>
        void Together(Fighter f)
        {
            f.Pressed = new Vector2(9f, 9f);
            f.Loaded = 0;
            if (f.Hitting && !f.Rushed && !f.Limbs[f.Hand].Test && f.Limbs[f.Hand].Kind < Blow.Superman && f.T <= Rules.Both * Rules.Quick) { BreakOff(f); Throw(f, Blow.Grab, f.Hand, 0); return; }
            f.Queued = Fighter.Two;
            f.QueuedFor = 0f;
        }

        // ---------------------------------------------------------------- the two

        void Move(Fighter f, float dt)
        {
            var s = f.Held;
            float was = f.Fallen;
            float more = dt * (f.Pace - 1f);
            f.T += dt + more; f.Limbs[f.Hand].T += more;
            for (int k = 0; k < 4; k++) { f.Limbs[k].T += dt; f.Limbs[k].Broken += dt; }
            f.SinceHurt += dt; f.SinceBefore += dt; f.Cut += dt; f.SinceBlock += dt; f.SinceDodge += dt;
            f.Edge = Mathf.Max(0f, f.Edge - dt);
            f.Chain = f.Act == Act.Hurt ? 0f : Mathf.Max(0f, f.Chain - dt);
            f.Catch = f.Ready ? Mathf.Max(0f, f.Catch - dt) : 0f;
            f.SinceReel += dt;
            f.Wobble = Mathf.MoveTowards(f.Wobble, f.Act == Act.Reel && f.T < f.Reels - 0.15f ? 1f : 0f, dt / 0.14f);
            f.Grip = Mathf.MoveTowards(f.Grip, f.Act == Act.Held ? 1f : 0f, dt / 0.12f);
            f.Cocked = Vector2.MoveTowards(f.Cocked, f.Ready && !s.Block ? new Vector2(f.Loaded == 1 ? 1f : 0f, f.Loaded == 2 ? 1f : 0f) : Vector2.zero, dt * 9f);
            Breathe(f, dt);
            if (f.Won >= 0f) f.Won += dt;
            if (!s.Hops) f.Spent = false;

            switch (f.Act)
            {
                case Act.Stand:
                    if (s.Bends && !f.Spent && f.SinceDodge > Rules.Again && !Over) Bend(f, s);
                    break;
                case Act.Dodge:
                    f.SinceDodge = 0f;
                    if (s.Bends && !Over) Aim(f, s);
                    else if (f.T >= Rules.DodgeFor || Over) f.Change(Act.Stand);
                    break;
                case Act.Hop:
                    f.SinceDodge = 0f;
                    if (f.T <= Rules.Slack && s.Lifts && !Over)
                    {
                        // The other key came a moment later: it was meant to be one foot
                        f.Feet = Vector2.one * Mathf.Clamp01(f.Air / Stance.Step);
                        f.Change(Act.Dodge);
                        f.Way = s.Move.normalized;
                    }
                    else if (f.T >= Rules.HopFor) f.Change(Act.Stand);
                    break;
                case Act.Blow:
                    if (f.Hitting && f.Limbs[f.Hand].Test && f.T >= Rules.Pull) { BreakOff(f); f.Change(Act.Stand); break; }
                    float after = f.T - Rules.Lands[(int)f.Limbs[f.Hand].Kind] - f.Late;
                    if (after >= Rules.Free[(int)f.Limbs[f.Hand].Kind]) f.Change(Act.Stand);
                    break;
                case Act.Hurt:
                    if (f.T >= Rules.Stuns[(int)f.By]) f.Change(Act.Stand);
                    break;
                case Act.Held:
                    if (f.T >= Rules.Lands[(int)Blow.Knee] + 0.25f) f.Change(Act.Stand); // whoever it was has let go
                    break;
                case Act.Reel:
                    if (f.T >= f.Reels) f.Change(Act.Stand);
                    break;
                case Act.Out:
                    if (was < -Rules.Water && f.Fallen >= -Rules.Water) Tell(Ev.Splash, f.Who, 0, 0, new Vector3(Poses[f.Who].Heart.x, Rules.Water, Poses[f.Who].Heart.z));
                    f.T = Mathf.Min(f.T, Rules.HangOn + 1.2f); // there is a bottom to the lake
                    break;
            }

            Sway(f, dt);

            // The arms
            bool up = s.Block && f.Ready && !Over;
            f.Guard = Mathf.MoveTowards(f.Guard, up ? 1f : 0f, dt / (up ? Rules.Raise : 0.15f));
            f.Aim = Vector2.MoveTowards(f.Aim, up ? Vector2.ClampMagnitude(s.Arms, 1f) : Vector2.zero, dt / 0.09f);

            if (f.Queued < 0) return;
            if (f.Queued == Fighter.Two) { if (f.Ready && !s.Block) Throw(f, Blow.Grab, 1 - f.Hand, 0); return; }
            bool test = f.Queued > 5;
            int hand = test ? f.Queued - 6 : Hand(f.Queued);
            var kind = test ? Blow.Jab : Kind(f.Queued);
            if (kind == Blow.Jab && !test)
            {
                // What a plain punch is depends on where they are. A leg can be caught while the arms are still down there,
                // with the hand on the side it came from: their left leg with this one's right. The other hand only jabs
                if (f.Catch > 0f && hand == 1 - F[1 - f.Who].Hand) { Throw(f, Blow.Catch, hand, 0); return; }
                if (f.Act == Act.Hop && f.T <= Rules.Aloft && !s.Block) { Throw(f, Blow.Superman, hand, 0); return; }
                if (f.Act == Act.Dodge && f.Way.y < -Rules.Deep) kind = Blow.Uppercut;
            }
            if (Can(f, hand)) Throw(f, kind, hand, test ? 1 : 0);
        }

        /// <summary>Is that hand free? Nobody hits while they block.</summary>
        static bool Can(Fighter f, int hand)
        {
            if (f.Ready) return !f.Held.Block;
            if (f.Act != Act.Blow || hand == f.Hand || f.Held.Block) return false;
            int k = (int)f.Limbs[f.Hand].Kind;
            return f.T >= Rules.Lands[k] + Rules.Next[k] + f.Late;
        }

        /// <summary>That one never gets there.</summary>
        static void BreakOff(Fighter f) { f.Limbs[f.Hand].Went = Went.Stopped; f.Limbs[f.Hand].Broken = 0f; }

        /// <summary>Not that one: this one.</summary>
        void Fake(Fighter f, Blow kind, int hand)
        {
            BreakOff(f);
            f.Trick = 0f; f.Loaded = 0;
            Throw(f, kind, hand, 2);
        }

        /// <summary>how: 1 if it only pretends, 2 if it comes in place of another one.</summary>
        void Throw(Fighter f, Blow kind, int hand, int how)
        {
            f.Limbs[2 + hand] = f.Limbs[hand];
            if (f.Limbs[hand].Broken > 1f) f.Limbs[2 + hand].Broken = 0f;
            f.Limbs[hand] = new Limb { Kind = kind, Spot = kind == Blow.Kick ? Stance.Shin(hand) : kind == Blow.Catch ? Stance.Shin(hand) : kind == Blow.Grab ? Stance.Nape : Stance.Face, Broken = 9f, Test = how == 1 };
            f.Leap = kind == Blow.Superman ? Mathf.Clamp01(f.T / Rules.HopFor) : 0f;
            f.Change(Act.Blow);
            f.Hand = hand; f.Late = 0f; f.Queued = -1; f.Rushed = how == 2;
            f.Jabs = kind != Blow.Jab ? 0 : f.Chain > 0f && how != 2 ? f.Jabs + 1 : 1; // one that only pretends is as quick as a real one
            f.Chain = f.Catch = 0f;
            Tell(Ev.Throw, f.Who, Num(kind, hand), how, Poses[f.Who].At[Stance.Fist(kind, hand)]);
        }

        void Bend(Fighter f, Stick s)
        {
            f.Change(Act.Dodge);
            Aim(f, s);
            if (f.Act == Act.Dodge) Tell(Ev.Dodge, f.Who);
        }

        /// <summary>Up is a hop, up and to a side one foot, anywhere else a lean, and always all the way.</summary>
        void Aim(Fighter f, Stick s)
        {
            f.Way = s.Move.normalized;
            if (!s.Hops || f.Spent || Mathf.Max(f.Feet.x, f.Feet.y) > Rules.Down) return; // who lets go of two keys doesn't mean a hop
            f.Change(Act.Hop);
            f.Spent = true;
            Tell(Ev.Hop, f.Who);
        }

        /// <summary>The body goes to where the dodge is, and back again after it, on a spring.</summary>
        static void Sway(Fighter f, float dt)
        {
            int foot = f.Foot;
            var to = f.Act == Act.Dodge && foot < 0 ? Vector2.ClampMagnitude(new Vector2(f.Way.x, Mathf.Min(0f, f.Way.y)), 1f) : Vector2.zero;
            const float w = Rules.LeanSpring;
            f.LeanVel += ((to - f.Lean) * (w * w) - f.LeanVel * (1.7f * w)) * dt; // a little past it, and back
            f.Lean += f.LeanVel * dt;
            f.Feet.x = Mathf.MoveTowards(f.Feet.x, foot == Fighter.Left ? 1f : 0f, dt / (foot == Fighter.Left ? Rules.Lift : Rules.Lower));
            f.Feet.y = Mathf.MoveTowards(f.Feet.y, foot == Fighter.Right ? 1f : 0f, dt / (foot == Fighter.Right ? Rules.Lift : Rules.Lower));
            f.Away = f.Clear(Blow.Jab, 0) || f.Clear(Blow.Kick, 0) || f.Clear(Blow.Kick, 1) ? f.Away + dt : 0f;
        }

        /// <summary>A fist goes where the head is. If that isn't there any more, it goes where the head was.</summary>
        void Follow(Fighter f, Fighter rival, float dt)
        {
            if (f.Act != Act.Blow) return;
            ref var l = ref f.Limbs[f.Hand];
            // Hands that hold on to something go wherever that goes
            if (l.Kind == Blow.Knee) { l.Spot = Vector3.MoveTowards(l.Spot, f.Mine(Poses[rival.Who].At[Stance.Neck]), dt * 7f); return; }
            if (l.Kind == Blow.Catch) { l.Spot = Vector3.MoveTowards(l.Spot, f.Mine(Poses[rival.Who].At[rival.Hand == Fighter.Left ? Stance.FootL : Stance.FootR]), dt * 9f); return; }
            if (!f.Hitting || l.Kind == Blow.Kick) return;
            var to = l.Kind == Blow.Grab ? Stance.Nape : Stance.Face;
            if (!rival.Clear(l.Kind, f.Hand))
            {
                bool grab = l.Kind == Blow.Grab;
                to = f.Mine(grab ? Poses[rival.Who].At[Stance.Neck] : Poses[rival.Who].Face);
                float wide = l.Kind == Blow.Jab || l.Kind == Blow.Uppercut && rival.Low <= Rules.Under ? 0.12f : 0.42f; // a hook gets whoever only sways, and an uppercut whoever is down there to a side
                if (grab || l.Kind == Blow.Uppercut) to = new Vector3(Mathf.Clamp(to.x, -wide, wide), Mathf.Clamp(to.y, 1.05f, 1.75f), Mathf.Clamp(to.z, 0.55f, 1.05f));
                else to = new Vector3(Mathf.Clamp(to.x, -wide, wide), Mathf.Clamp(to.y, 1.35f, 1.95f), Mathf.Clamp(to.z, 0.75f, 1.05f));
            }
            l.Spot = Vector3.MoveTowards(l.Spot, to, dt * 3.2f);
        }

        // ---------------------------------------------------------------- blows

        /// <summary>What becomes of a blow that lands now.</summary>
        public static Went Meets(Fighter it, Blow kind, int hand)
        {
            if (it.Act == Act.Out || it.Clear(kind, hand)) return Went.Air;
            if (!it.Blocking || kind >= Blow.Grab) return Went.Hit; // arms are no help against hands
            var aim = it.Aim;
            if (aim.magnitude < Rules.Push || aim.y > Mathf.Abs(aim.x) * 1.1f) return kind == Blow.Uppercut ? Went.Hit : Went.Blocked; // up: both arms in front of the face, and that one comes between them
            // Their left hand comes from this one's right
            float side = hand == Fighter.Left ? aim.x : -aim.x;
            bool low = -aim.y >= Mathf.Abs(aim.x) * 0.99f; // down and to a side at once is only down, and never both. Two keys are exactly in between
            bool fits = kind == Blow.Kick || kind == Blow.Uppercut ? low && -aim.y >= Rules.Push : !low && side >= Rules.Push && side >= aim.y * 0.9f;
            return fits ? Went.Aimed : Went.Wrong;
        }

        /// <summary>Has anything landed, or gone past?</summary>
        bool Land()
        {
            if (!Judge || Over) return false;
            // First what becomes of both, then what comes of it: neither of them is quicker because of the order here
            Went one = Now(0), two = Now(1);
            if (one == Went.Coming && two == Went.Coming) return false;
            bool a = one == Went.Hit && F[0].Limbs[F[0].Hand].Kind == Blow.Grab, b = two == Went.Hit && F[1].Limbs[F[1].Hand].Kind == Blow.Grab;
            if (a && b) { Apart(0, 1); return true; }
            // A fist that lands at the same moment is worth more than two hands that want to hold on
            if (a && two == Went.Hit) { BreakOff(F[0]); one = Went.Coming; }
            if (b && one == Went.Hit) { BreakOff(F[1]); two = Went.Coming; }
            bool first = F[0].Edge > 0f, second = F[1].Edge > 0f;
            if (one != Went.Coming) Settle(F[0], F[1], one, first);
            if (two != Went.Coming) Settle(F[1], F[0], two, second);
            bool out0 = F[0].Health <= 0f, out1 = F[1].Health <= 0f;
            if (!out0 && !out1) return true;
            for (int i = 0; i < 2; i++) if (F[i].Health <= 0f) Drop(F[i], Num(F[1 - i].Limbs[F[1 - i].Hand].Kind, F[1 - i].Hand), F[1 - i].Turn * Vector3.forward);
            Finish(out0 ? out1 ? -1 : 1 : 0);
            return true;
        }

        Went Now(int i)
        {
            var f = F[i];
            return f.Hitting && f.T >= Rules.Lands[(int)f.Limbs[f.Hand].Kind] ? Meets(F[1 - i], f.Limbs[f.Hand].Kind, f.Hand) : Went.Coming;
        }

        void Settle(Fighter by, Fighter it, Went went, bool counter)
        {
            ref var l = ref by.Limbs[by.Hand];
            int k = (int)l.Kind, n = Num(l.Kind, by.Hand);
            Vector3 at = Poses[by.Who].At[Stance.Fist(l.Kind, by.Hand)], way = Way(by, l.Kind);
            l.Went = went;
            bool third = by.Jabs == Rules.Jabs;
            by.Late = third ? Rules.Winded : 0f;
            if (went == Went.Air)
            {
                by.Late = Mathf.Max(by.Late, Rules.Whiff[k]);
                it.Edge = Rules.Edge;
                Gain(it, Rules.Dodged);
                Tell(Ev.Miss, it.Who, n, it.Away < Rules.Close ? 1 : 0, at, way);
                return;
            }
            float hurts = Rules.Hurts[k];
            if (went != Went.Hit)
            {
                if (went == Went.Aimed) { by.Late = Mathf.Max(by.Late, Rules.Parried); it.Edge = Rules.Edge; }
                it.Health = Mathf.Max(0f, it.Health - hurts * (went == Went.Aimed ? Rules.Aimed : went == Went.Blocked ? Rules.Block : Rules.Wrong));
                if (went != Went.Wrong) Gain(it, went == Went.Aimed ? Rules.Parry : Rules.Covered);
                if (went == Went.Aimed && l.Kind == Blow.Kick) it.Catch = Rules.CatchFor;
                it.SinceBlock = 0f;
                Stop = Mathf.Max(Stop, went == Went.Aimed ? 4 : 2);
                Tell(Ev.Block, it.Who, n, (int)went, at, way);
                return;
            }
            by.Edge = 0f;
            if (l.Kind == Blow.Jab && !third) by.Chain = Rules.Chain;
            Gain(by, Rules.Landed[k]);
            if (l.Kind == Blow.Grab) { Seize(by, it, n, at, way); return; }
            if (l.Kind == Blow.Catch) { Trip(it, n, at, way); return; }
            if (counter) hurts *= Rules.Counter;
            if ((l.Kind == Blow.Kick || l.Kind == Blow.Uppercut) && it.Low > 0.5f) hurts *= Rules.Crouched;
            it.Health = Sudden ? 0f : Mathf.Max(0f, it.Health - hurts);
            Halt(it);
            it.Change(Act.Hurt);
            Struck(it, n);
            Stop = Mathf.Max(Stop, Rules.Stops[k] + (counter ? 3 : 0));
            Tell(Ev.Hit, it.Who, n, counter ? 1 : third ? 2 : 0, at, way);
        }

        /// <summary>Whatever they were about to do, they aren't any more.</summary>
        static void Halt(Fighter f)
        {
            f.Knocked = f.Act == Act.Hop ? Mathf.Clamp01(f.T / Rules.HopFor) : f.Flying && f.Air > 0f ? 1f + f.Air : 0f;
            if (f.Act == Act.Blow && f.Limbs[f.Hand].Went == Went.Coming && f.T < Rules.Lands[(int)f.Limbs[f.Hand].Kind]) BreakOff(f);
            f.Edge = 0f; f.Loaded = 0; f.Queued = -1;
        }

        // ---------------------------------------------------------------- close up

        /// <summary>By the neck, and down. The knee is on its way at once.</summary>
        void Seize(Fighter by, Fighter it, int n, Vector3 at, Vector3 way)
        {
            var spot = by.Limbs[by.Hand].Spot;
            bool quick = it.Queued == Fighter.Two && it.QueuedFor <= Rules.Struggle; // just as they wanted to grab as well
            Halt(it);
            if (quick) it.Queued = Fighter.Two;
            it.Change(Act.Held);
            Struck(it, n);
            Stop = Mathf.Max(Stop, Rules.Stops[(int)Blow.Grab]);
            Tell(Ev.Grab, it.Who, n, 0, at, way);
            Throw(by, Blow.Knee, Fighter.Right, 0);
            by.Limbs[by.Hand].Spot = spot;
        }

        /// <summary>Whoever is held gets out of it with both punches, as long as the knee isn't too near.</summary>
        void Loosen()
        {
            if (!Judge || Over) return;
            for (int i = 0; i < 2; i++)
            {
                var f = F[i];
                if (f.Act != Act.Held) continue;
                if (!F[1 - i].Holding) f.Change(Act.Stand);
                else if (f.Queued == Fighter.Two && f.T <= Rules.Break) Apart(i, 0);
            }
        }

        /// <summary>They push each other away. who: who wanted to; both: 1 if both of them had grabbed.</summary>
        void Apart(int who, int both)
        {
            Tell(Ev.Free, who, 0, both, (Poses[0].Heart + Poses[1].Heart) * 0.5f, F[1 - who].Turn * Vector3.back);
            foreach (var f in F)
            {
                if (f.Hitting) BreakOff(f);
                Halt(f);
                Struck(f, Num(Blow.Jab, 1 - f.Hand));
                Unsteady(f, Rules.Shoved);
            }
            Stop = Mathf.Max(Stop, 3);
        }

        /// <summary>Their foot is in the other one's hands, and goes up.</summary>
        void Trip(Fighter it, int n, Vector3 at, Vector3 way)
        {
            Halt(it);
            Struck(it, Num(Blow.Catch, it.Hand)); // the leg it was
            Unsteady(it, Rules.Reels);
            Stop = Mathf.Max(Stop, Rules.Stops[(int)Blow.Catch]);
            Tell(Ev.Catch, it.Who, n, 0, at, way);
        }

        static void Unsteady(Fighter f, float seconds) { f.Change(Act.Reel); f.Reels = seconds; f.SinceReel = 0f; }

        static void Gain(Fighter f, float much) => f.Trick = Mathf.Min(1f, f.Trick + much);

        static void Struck(Fighter f, int n)
        {
            f.Before = f.By; f.BeforeHand = f.ByHand; f.SinceBefore = f.SinceHurt; f.Cut = 0f;
            f.By = Kind(n); f.ByHand = Hand(n); f.SinceHurt = 0f;
        }

        /// <summary>Which way a blow goes when it lands, in the world.</summary>
        static Vector3 Way(Fighter by, Blow kind) => by.Turn * (kind == Blow.Uppercut || kind == Blow.Knee || kind == Blow.Catch ? new Vector3(0f, 0.85f, 0.45f) : kind == Blow.Hook ? new Vector3(by.Hand == Fighter.Left ? 0.95f : -0.95f, 0f, 0.3f) : kind == Blow.Kick ? new Vector3(by.Hand == Fighter.Left ? 0.35f : -0.35f, -0.1f, 0.93f) : Vector3.forward);

        /// <summary>The time is up, and this one has less left.</summary>
        void Lose(Fighter f, int n, Vector3 way) { f.Health = 0f; Drop(f, n, way); Finish(1 - f.Who); }

        void Drop(Fighter f, int n, Vector3 way)
        {
            f.Change(Act.Out);
            if (f.SinceHurt > 0f) Struck(f, n);
            f.Loaded = 0; f.Queued = -1;
            Tell(Ev.Out, f.Who, n, 0, Poses[f.Who].Face, way);
        }

        // ---------------------------------------------------------------- over the network

        public const int Size = 7 + 2 * Fighter.Size;

        public void Save(float[] d, int at)
        {
            d[at] = Tick; d[at + 1] = Left; d[at + 2] = Sudden ? 1f : 0f; d[at + 3] = Over ? 1f : 0f; d[at + 4] = Winner; d[at + 5] = Stop; d[at + 6] = 0f;
            for (int i = 0; i < 2; i++) F[i].Save(d, at + 7 + i * Fighter.Size);
        }

        /// <summary>False: that isn't anything a game could be in, and nothing has changed.</summary>
        public bool Load(float[] d, int at)
        {
            if (d.Length < at + Size) return false;
            for (int k = at; k < at + Size; k++) if (float.IsNaN(d[k]) || float.IsInfinity(d[k])) return false;
            Tick = (int)d[at]; Left = d[at + 1]; Sudden = d[at + 2] != 0f; Over = d[at + 3] != 0f; Winner = Mathf.Clamp((int)d[at + 4], -1, 1); Stop = Mathf.Clamp((int)d[at + 5], 0, 30);
            for (int i = 0; i < 2; i++) F[i].Load(d, at + 7 + i * Fighter.Size);
            Pose();
            return true;
        }
    }
}
