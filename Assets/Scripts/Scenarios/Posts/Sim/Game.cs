using System.Collections.Generic;
using UnityEngine;

namespace Posts.Sim
{
    /// <summary>What has just happened. Who did it, or to whom. N: which blow, and 3 more if it came from the right (see Game.Kind and Game.Hand).</summary>
    public enum Ev
    {
        /// <summary>Y or A: something bigger is coming. N: 1 high, 2 low.</summary>
        Load,
        /// <summary>M: 1 if it only pretends, 2 if it came in place of another one.</summary>
        Throw,
        /// <summary>Who has been hit. M: 1 if it was a counter.</summary>
        Hit,
        /// <summary>Who has blocked it. M: the Went it was: Blocked, Aimed or Wrong.</summary>
        Block,
        /// <summary>Who wasn't there any more. M: 1 if it was close.</summary>
        Miss,
        Dodge, Hop, Wobble,
        /// <summary>That was it for Who. N as above, or -1 if it was the time.</summary>
        Out,
        /// <summary>Into the lake.</summary>
        Splash,
        Sudden, Won,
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

        public static Blow Kind(int n) => (Blow)(Mathf.Clamp(n, 0, 5) % 3);
        public static int Hand(int n) => Mathf.Clamp(n, 0, 5) / 3;

        public Game() { Pose(); }

        void Tell(Ev kind, int who, int n = 0, int m = 0, Vector3 at = default, Vector3 way = default) => Events.Add(new Event { Kind = kind, Who = who, N = n, M = m, At = at, Way = way });
        void Pose() { for (int i = 0; i < 2; i++) Stance.Set(F[i], Poses[i]); }

        /// <summary>Before it starts they only breathe.</summary>
        public void Wait()
        {
            for (int i = 0; i < 2; i++) Breathe(F[i], Rules.Frame);
            Pose();
        }

        static void Breathe(Fighter f, float dt) => f.Breath = Mathf.Repeat(f.Breath + dt * (0.42f + 0.5f * f.Strain), 1f);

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
            if (s.Fake && s.Dodge) f.Queued = left ? 6 : 7;
            else f.Queued = (f.Loaded == 1 ? (int)Blow.Hook : f.Loaded == 2 ? (int)Blow.Kick : (int)Blow.Jab) + (left ? 0 : 3);
            f.QueuedFor = 0f;
            f.Loaded = 0;
        }

        // ---------------------------------------------------------------- the two

        void Move(Fighter f, float dt)
        {
            var s = f.Held;
            float was = f.Fallen;
            float more = f.Rushed && f.Hitting ? dt * (Rules.Rush - 1f) : 0f;
            f.T += dt + more; f.Limbs[f.Hand].T += more;
            for (int k = 0; k < 4; k++) { f.Limbs[k].T += dt; f.Limbs[k].Broken += dt; }
            f.SinceHurt += dt; f.SinceBefore += dt; f.Cut += dt; f.SinceBlock += dt; f.SinceDodge += dt;
            f.Edge = Mathf.Max(0f, f.Edge - dt);
            f.Cocked = Vector2.MoveTowards(f.Cocked, f.Ready && !s.Block ? new Vector2(f.Loaded == 1 ? 1f : 0f, f.Loaded == 2 ? 1f : 0f) : Vector2.zero, dt * 9f);
            Breathe(f, dt);
            if (f.Won >= 0f) f.Won += dt;
            if (!s.Dodge || s.Move.y < 0.3f) f.Sprung = false;

            switch (f.Act)
            {
                case Act.Stand:
                    if (s.Dodge && f.SinceDodge > Rules.Again && !Over) { f.Change(Act.Dodge); if (!s.Fake) Tell(Ev.Dodge, f.Who); }
                    break;
                case Act.Dodge:
                    if (!s.Dodge || Over) { f.Change(Act.Stand); f.SinceDodge = 0f; break; }
                    if (s.Move.y > 0.6f && Mathf.Abs(s.Move.x) < 0.7f && !f.Sprung)
                    {
                        f.Change(Act.Hop);
                        f.Sprung = true;
                        f.Strain = Mathf.Min(1f, f.Strain + Rules.Hopping);
                        Tell(Ev.Hop, f.Who);
                    }
                    break;
                case Act.Hop:
                    if (f.T >= Rules.HopFor) { f.Change(s.Dodge && !Over ? Act.Dodge : Act.Stand); f.SinceDodge = 0f; }
                    break;
                case Act.Blow:
                    if (f.Hitting && f.Limbs[f.Hand].Test && f.T >= Rules.Pull) { BreakOff(f); f.Change(Act.Stand); break; }
                    float after = f.T - Rules.Lands[(int)f.Limbs[f.Hand].Kind] - f.Late;
                    if (after >= Rules.Free[(int)f.Limbs[f.Hand].Kind]) f.Change(Act.Stand);
                    break;
                case Act.Hurt:
                    if (f.T >= Rules.Stuns[(int)f.By]) f.Change(Act.Stand);
                    break;
                case Act.Wobble:
                    if (f.T >= Rules.WobbleFor) { f.Change(Act.Stand); f.Strain = 0.4f; }
                    break;
                case Act.Out:
                    if (was < -Rules.Water && f.Fallen >= -Rules.Water) Tell(Ev.Splash, f.Who, 0, 0, new Vector3(Poses[f.Who].Heart.x, Rules.Water, Poses[f.Who].Heart.z));
                    f.T = Mathf.Min(f.T, Rules.HangOn + 1.2f); // there is a bottom to the lake
                    break;
            }

            Sway(f, s.Move, dt);
            if (f.Strain >= 1f && f.Ready && !Over) { f.Change(Act.Wobble); f.Loaded = 0; f.Queued = -1; Tell(Ev.Wobble, f.Who, 0, 0, Poses[f.Who].Heart); }

            // The arms
            bool up = s.Block && f.Ready && !Over;
            f.Guard = Mathf.MoveTowards(f.Guard, up ? 1f : 0f, dt / (up ? Rules.Raise : 0.15f));
            f.Aim = Vector2.MoveTowards(f.Aim, up ? Vector2.ClampMagnitude(s.Arms, 1f) : Vector2.zero, dt / 0.09f);

            if (f.Queued < 0) return;
            bool test = f.Queued > 5;
            int hand = test ? f.Queued - 6 : Hand(f.Queued);
            if (Can(f, hand)) Throw(f, test ? Blow.Jab : Kind(f.Queued), hand, test ? 1 : 0);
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
            f.Limbs[hand] = new Limb { Kind = kind, Spot = kind == Blow.Kick ? Stance.Shin(hand) : Stance.Face, Broken = 9f, Test = how == 1 };
            f.Change(Act.Blow);
            f.Hand = hand; f.Late = 0f; f.Queued = -1; f.Rushed = how == 2;
            f.Strain = Mathf.Min(1f, f.Strain + (how == 1 ? Rules.Testing : Rules.Throwing[(int)kind]));
            Tell(Ev.Throw, f.Who, (int)kind + 3 * hand, how, Poses[f.Who].At[Stance.Fist(kind, hand)]);
        }

        /// <summary>The body goes where the stick is, on a spring, for as long as it can keep its balance.</summary>
        static void Sway(Fighter f, Vector2 move, float dt)
        {
            var to = f.Act == Act.Dodge ? Vector2.ClampMagnitude(new Vector2(move.x, Mathf.Min(0f, move.y)), 1f) : Vector2.zero;
            const float w = Rules.LeanSpring;
            f.LeanVel += ((to - f.Lean) * (w * w) - f.LeanVel * (1.7f * w)) * dt; // a little past it, and back
            f.Lean += f.LeanVel * dt;
            float much = f.Lean.magnitude;
            if (f.Act == Act.Dodge && much > 0.35f) f.Strain += dt / Mathf.Lerp(Rules.Leaning, Rules.Ducking, f.Low);
            else if (f.Ready) f.Strain -= dt * Rules.Steady;
            f.Strain = Mathf.Clamp01(f.Strain);
            f.Away = f.Clear(Blow.Jab) || f.Clear(Blow.Kick) ? f.Away + dt : 0f;
        }

        /// <summary>A fist goes where the head is. If that isn't there any more, it goes where the head was.</summary>
        void Follow(Fighter f, Fighter rival, float dt)
        {
            if (!f.Hitting) return;
            ref var l = ref f.Limbs[f.Hand];
            if (l.Kind == Blow.Kick) return;
            var to = Stance.Face;
            if (!rival.Clear(l.Kind))
            {
                to = f.Mine(Poses[rival.Who].Face);
                float wide = l.Kind == Blow.Jab ? 0.12f : 0.42f; // a hook gets whoever only sways
                to = new Vector3(Mathf.Clamp(to.x, -wide, wide), Mathf.Clamp(to.y, 1.35f, 1.95f), Mathf.Clamp(to.z, 0.75f, 1.05f));
            }
            l.Spot = Vector3.MoveTowards(l.Spot, to, dt * 3.2f);
        }

        // ---------------------------------------------------------------- blows

        /// <summary>What becomes of a blow that lands now.</summary>
        public static Went Meets(Fighter it, Blow kind, int hand)
        {
            if (it.Act == Act.Out || it.Clear(kind)) return Went.Air;
            if (!it.Blocking) return Went.Hit;
            var aim = it.Aim;
            if (aim.magnitude < Rules.Push || aim.y > Mathf.Abs(aim.x) * 1.1f) return Went.Blocked; // up: both arms in front of the face
            // Their left hand comes from this one's right
            float side = hand == Fighter.Left ? aim.x : -aim.x;
            bool fits = kind == Blow.Kick ? -aim.y >= Rules.Push && -aim.y >= Mathf.Abs(aim.x) : side >= Rules.Push && side >= Mathf.Abs(aim.y) * 0.9f;
            return fits ? Went.Aimed : Went.Wrong;
        }

        /// <summary>Has anything landed, or gone past?</summary>
        bool Land()
        {
            if (!Judge || Over) return false;
            // First what becomes of both, then what comes of it: neither of them is quicker because of the order here
            Went one = Now(0), two = Now(1);
            if (one == Went.Coming && two == Went.Coming) return false;
            bool first = F[0].Edge > 0f, second = F[1].Edge > 0f;
            if (one != Went.Coming) Settle(F[0], F[1], one, first);
            if (two != Went.Coming) Settle(F[1], F[0], two, second);
            bool out0 = F[0].Health <= 0f, out1 = F[1].Health <= 0f;
            if (!out0 && !out1) return true;
            for (int i = 0; i < 2; i++) if (F[i].Health <= 0f) Drop(F[i], (int)F[1 - i].Limbs[F[1 - i].Hand].Kind + 3 * F[1 - i].Hand, F[1 - i].Turn * Vector3.forward);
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
            int k = (int)l.Kind, n = k + 3 * by.Hand;
            Vector3 at = Poses[by.Who].At[Stance.Fist(l.Kind, by.Hand)], way = Way(by, l.Kind);
            l.Went = went;
            if (went == Went.Air)
            {
                by.Late = Rules.Whiff[k];
                by.Strain = Mathf.Min(1f, by.Strain + Rules.Missing[k]);
                it.Edge = Rules.Edge;
                Gain(it, Rules.Dodged);
                Tell(Ev.Miss, it.Who, n, it.Away < Rules.Close ? 1 : 0, at, way);
                return;
            }
            float hurts = Rules.Hurts[k];
            if (went != Went.Hit)
            {
                if (went == Went.Aimed) { by.Late = Rules.Parried; by.Strain = Mathf.Min(1f, by.Strain + Rules.Missing[k]); it.Edge = Rules.Edge; }
                it.Health = Mathf.Max(0f, it.Health - hurts * (went == Went.Aimed ? Rules.Aimed : went == Went.Blocked ? Rules.Block : Rules.Wrong));
                if (went != Went.Aimed) it.Strain = Mathf.Min(1f, it.Strain + Rules.Shaken[k] * Rules.Pushed);
                if (went != Went.Wrong) Gain(it, went == Went.Aimed ? Rules.Parry : Rules.Covered);
                it.SinceBlock = 0f;
                Stop = Mathf.Max(Stop, went == Went.Aimed ? 4 : 2);
                Tell(Ev.Block, it.Who, n, (int)went, at, way);
                return;
            }
            bool swaying = it.Act == Act.Wobble;
            by.Edge = 0f;
            Gain(by, Rules.Landed[k]);
            if (counter) hurts *= Rules.Counter;
            if (swaying) hurts *= Rules.Exposed;
            if (l.Kind == Blow.Kick && it.Low > 0.5f) hurts *= Rules.Crouched;
            it.Health = Sudden ? 0f : Mathf.Max(0f, it.Health - hurts);
            it.Strain = swaying ? 0.35f : Mathf.Min(1f, it.Strain + Rules.Shaken[k] + (it.Act == Act.Hop ? Rules.Midair : 0f));
            // Whatever they were about to do, they aren't any more
            if (it.Act == Act.Blow && it.Limbs[it.Hand].Went == Went.Coming && it.T < Rules.Lands[(int)it.Limbs[it.Hand].Kind]) BreakOff(it);
            it.Knocked = it.Act == Act.Hop ? Mathf.Clamp01(it.T / Rules.HopFor) : 0f;
            it.Change(Act.Hurt);
            Struck(it, n);
            it.Edge = 0f; it.Loaded = 0; it.Queued = -1;
            Stop = Mathf.Max(Stop, Rules.Stops[k] + (counter ? 3 : 0));
            Tell(Ev.Hit, it.Who, n, counter ? 1 : 0, at, way);
        }

        static void Gain(Fighter f, float much) => f.Trick = Mathf.Min(1f, f.Trick + much);

        static void Struck(Fighter f, int n)
        {
            f.Before = f.By; f.BeforeHand = f.ByHand; f.SinceBefore = f.SinceHurt; f.Cut = 0f;
            f.By = Kind(n); f.ByHand = Hand(n); f.SinceHurt = 0f;
        }

        /// <summary>Which way a blow goes when it lands, in the world.</summary>
        static Vector3 Way(Fighter by, Blow kind) => by.Turn * (kind == Blow.Hook ? new Vector3(by.Hand == Fighter.Left ? 0.95f : -0.95f, 0f, 0.3f) : kind == Blow.Kick ? new Vector3(by.Hand == Fighter.Left ? 0.35f : -0.35f, -0.1f, 0.93f) : Vector3.forward);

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
