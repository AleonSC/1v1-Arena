using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Beach.Sim
{
    /// <summary>What has just happened. Who is one of the two; N is what it was done with (Kind).</summary>
    public enum Ev
    {
        Take, Put,
        /// <summary>It is full to the rim.</summary>
        Full,
        /// <summary>It is empty, and all that was in it is in the tank. At: litres (x).</summary>
        Pour,
        /// <summary>They have hit the other one, who holds N. At: where.</summary>
        Hit,
        /// <summary>They swung, but nobody was there.</summary>
        Miss,
        /// <summary>The pelican has seen them. N: what they had.</summary>
        Seen,
        /// <summary>There's nothing to do here.</summary>
        No,
        Hurry,
        /// <summary>Their tank is full to the brim.</summary>
        Brim,
        /// <summary>They have made a hole in N. At: where.</summary>
        Pop,
        /// <summary>They have woken the pelican, and it looks for the other one.</summary>
        Wake,
        Home,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 4 | N + 1 << 5;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.Home); Who = what >> 4 & 1; N = Mathf.Clamp((what >> 5) - 1, -1, Shore.Vessels.Length - 1);
            t.Do(ref At);
        }
    }

    /// <summary>
    /// Two people who take the sea home with them, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two
    /// sticks always give the same game: the only dice are thrown before it begins.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Swimmer[] P = { new Swimmer(0), new Swimmer(1) };
        public readonly Item[] Items = new Item[Shore.Vessels.Length];
        public readonly Pelican Pelican;
        /// <summary>Which stretch of the water the pelican looks at.</summary>
        public float Gaze;
        /// <summary>For how much longer it is cross because somebody has woken it, and who that was.</summary>
        public float Woke;
        public int Waker;
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. Who has won, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        public Game(int seed)
        {
            var dice = new Dice(seed);
            Shore.Scatter(dice, Items);
            Pelican = new Pelican(dice);
        }

        void Tell(Ev kind, int who, int n, Vector2 at)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- what can be done where

        public Vessel Holding(int p) => Shore.Vessels[P[p].Holds];
        /// <summary>How full what they hold is, 0 to 1.</summary>
        public float Fullness(int p) => P[p].Holds < 0 ? 0f : Items[P[p].Holds].Water / Holding(p).Litres;
        /// <summary>How fast they are with all that, as a part of how fast they could be.</summary>
        public float Pace(int p) => (P[p].Holds < 0 ? 1f : Holding(p).Pace * (1f - Rules.Heavy * Fullness(p))) * (Shore.Wet(P[p].Pos) ? Rules.Wade : 1f);
        public bool AtTank(int p) => (P[p].Pos - Shore.Tanks[p]).sqrMagnitude < Rules.TankNear * Rules.TankNear;
        public bool CanPour(int p) => P[p].Holds >= 0 && Items[P[p].Holds].Water > 0.01f && AtTank(p);
        public bool CanFill(int p) => P[p].Holds >= 0 && Items[P[p].Holds].Water < Holding(p).Litres && Shore.Deep(P[p].Pos);
        public bool CanHit(int p) => P[p].Act == Act.Free && P[p].Rest <= 0f && (P[p].Holds < 0 || !Holding(p).Big);
        /// <summary>The pelican is asleep.</summary>
        public bool Dozes => Woke <= 0f && Pelican.Dozes(Time);
        /// <summary>The pelican looks right at them.</summary>
        public bool Watched(int p) => !Dozes && Mathf.Abs(P[p].Pos.x - Gaze) < Rules.GazeHalf && Shore.Wet(P[p].Pos);
        /// <summary>It sleeps, and they stand right below it. Filling and pouring come first.</summary>
        public bool CanWake(int p) => !Over && P[p].Act == Act.Free && Dozes && (P[p].Pos - Shore.Tower).sqrMagnitude < Rules.WakeNear * Rules.WakeNear && !CanPour(p) && !CanFill(p);

        /// <summary>What they would make a hole in, or -1: what the other one carries, or else what lies there.</summary>
        public int Target(int p)
        {
            if (!CanHit(p) || P[p].Pokes <= 0) return -1;
            var me = P[p]; var foe = P[1 - p];
            var off = foe.Pos - me.Pos;
            if (foe.Holds >= 0 && !Items[foe.Holds].Holed && off.sqrMagnitude < Rules.SwingReach * Rules.SwingReach && Vector2.Dot(off, me.Ahead) > 0f) return foe.Holds;
            return Nearest(p, true);
        }

        /// <summary>What they would pick up, or -1. whole: only what has no hole yet.</summary>
        public int Nearest(int p, bool whole = false)
        {
            var me = P[p];
            int best = -1;
            float least = Rules.Reach;
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].By >= 0 || whole && Items[i].Holed) continue;
                var off = Items[i].Pos - me.Pos;
                float far = off.magnitude;
                if (far > Rules.Reach) continue;
                far -= Vector2.Dot(off.normalized, me.Ahead) * 0.25f; // what they look at comes first
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            if (!Over)
            {
                if (Tick == Mathf.RoundToInt((Rules.Seconds - Rules.HurryLeft) / dt)) Tell(Ev.Hurry, 0, -1, Vector2.zero);
                if (Left <= 0f && Led < 0) Finish();
            }
            Look(dt);
            Move(P[0], a, dt);
            Move(P[1], b, dt);
            Apart();
            for (int p = 0; p < 2; p++) Water(P[p], dt);
            Leak(dt);
            if (Over || Led >= 0) return;
            for (int p = 0; p < 2; p++) if (P[p].Tank >= Rules.Tank - 0.001f) { Tell(Ev.Brim, p, -1, Shore.Tanks[p]); Finish(); break; }
        }

        void Finish()
        {
            Over = true;
            // As the picture shows it: in whole litres
            int a = Mathf.RoundToInt(P[0].Tank), b = Mathf.RoundToInt(P[1].Tank);
            Winner = a == b ? -1 : a > b ? 0 : 1;
            Tell(Ev.Home, Mathf.Max(0, Winner), -1, Vector2.zero);
        }

        /// <summary>The pelican goes by its plan, unless somebody has woken it: then it follows the other one.</summary>
        void Look(float dt)
        {
            Woke = Mathf.Max(0f, Woke - dt);
            if (Woke > 0f) Gaze = Mathf.MoveTowards(Gaze, Mathf.Clamp(P[1 - Waker].Pos.x, -Pelican.Wide, Pelican.Wide), Rules.WokeSpeed * dt);
            else Gaze = Mathf.MoveTowards(Gaze, Pelican.At(Time), Rules.GazeSpeed * 1.5f * dt); // it only has to catch up after that
        }

        /// <summary>What has a hole runs dry, whoever has it, and also if nobody does.</summary>
        void Leak(float dt)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                ref var it = ref Items[i];
                if (!it.Holed || it.Water <= 0f) continue;
                if (it.By >= 0) { var by = P[it.By]; if (by.Pours || by.Held.Use && by.Act == Act.Free && Shore.Deep(by.Pos)) continue; } // held under, or nearly empty anyway
                it.Water -= it.Water * Rules.Leak * dt;
                if (it.Water < 0.05f) it.Water = 0f;
            }
        }

        static void Change(Swimmer me, Act to) { me.Act = to; me.T = 0f; me.Fills = me.Pours = false; }

        void Move(Swimmer me, Stick s, float dt)
        {
            var was = me.Held;
            me.Held = s;
            me.T += dt;
            me.Safe = Mathf.Max(0f, me.Safe - dt); me.Rest = Mathf.Max(0f, me.Rest - dt);
            me.Fills = me.Pours = false;

            var want = Vector2.zero;
            float push = Rules.Push;
            switch (me.Act)
            {
                case Act.Free:
                    if (Over) break;
                    var move = Vector2.ClampMagnitude(s.Move, 1f);
                    if (s.Use && !was.Use) Hands(me);
                    if (s.Use) { me.Pours = CanPour(me.Who); me.Fills = !me.Pours && CanFill(me.Who); }
                    want = move * ((s.Run ? Rules.Run : Rules.Walk) * Pace(me.Who));
                    if (me.Fills || me.Pours) want = Vector2.ClampMagnitude(want, Rules.Walk * Rules.Busy);
                    if (me.Pours) Turn(me, Shore.Tanks[me.Who] - me.Pos, dt);
                    else if (move.sqrMagnitude > 0.02f) Turn(me, move, dt);
                    if (s.Hit && !was.Hit) { if (CanHit(me.Who)) Swing(me); else if (me.Rest <= 0f) Tell(Ev.No, me.Who, me.Holds, me.Pos); }
                    else if (s.Poke && !was.Poke) Poke(me);
                    break;
                case Act.Swing:
                    push = 12f;
                    if (me.T >= Rules.SwingFor) Change(me, Act.Free);
                    break;
                case Act.Poke:
                    push = 20f;
                    if (me.T >= Rules.PokeFor) Change(me, Act.Free);
                    break;
                case Act.Stumble:
                    float gone = me.T / 0.45f;
                    if (gone < 1f) { want = me.Way * (Rules.StumbleSpeed * (1f - gone)); push = 200f; } else push = 20f;
                    if (me.T >= Rules.Stumble) Change(me, Act.Free);
                    break;
                case Act.Told:
                    if (me.T >= Rules.ToldFor) Change(me, Act.Free);
                    break;
            }
            me.Vel = Vector2.MoveTowards(me.Vel, want, push * dt);
            if (me.Vel.sqrMagnitude < 1e-6f) { me.Vel = Vector2.zero; return; }
            me.Pos = Shore.Clear(me.Pos + me.Vel * dt, Rules.Body);
        }

        static void Turn(Swimmer me, Vector2 way, float dt)
        {
            if (way.sqrMagnitude < 1e-6f) return;
            me.Yaw = Mathf.MoveTowardsAngle(me.Yaw, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, 800f * dt);
            me.Yaw = Mathf.Repeat(me.Yaw + 180f, 360f) - 180f;
        }

        /// <summary>They don't walk through each other.</summary>
        void Apart()
        {
            var off = P[1].Pos - P[0].Pos;
            float far = off.magnitude, least = Rules.Body * 2f;
            if (far >= least) return;
            var way = far > 0.001f ? off / far : Vector2.right;
            for (int p = 0; p < 2; p++) P[p].Pos = Shore.Clear(P[p].Pos + way * ((least - far) * 0.5f * (p == 0 ? -1f : 1f)), Rules.Body);
        }

        /// <summary>Use has just been pressed. Filling and pouring come first; then the pelican; then whatever there is to pick up, instead of what they hold; then they put it down.</summary>
        void Hands(Swimmer me)
        {
            int p = me.Who;
            if (CanPour(p)) { me.Poured = 0f; return; }
            if (CanFill(p)) return;
            if (CanWake(p))
            {
                Woke = Rules.WokeFor; Waker = p;
                Jab(me, Shore.Tower);
                Tell(Ev.Wake, p, -1, me.Pos);
                return;
            }
            int near = Nearest(p);
            if (me.Holds >= 0)
            {
                if (Shore.Wet(me.Pos)) { Tell(Ev.No, p, me.Holds, me.Pos); return; } // it would float away
                ref var put = ref Items[me.Holds];
                put.By = -1; put.Yaw = me.Yaw;
                put.Pos = Shore.Clear(me.Pos + me.Ahead * 0.55f, 0.3f);
                if (Shore.Wet(put.Pos)) put.Pos.y = Shore.Edge(put.Pos.x) - 0.1f;
                Tell(Ev.Put, p, me.Holds, put.Pos);
                me.Holds = Swimmer.Nothing;
            }
            else if (near < 0) { Tell(Ev.No, p, -1, me.Pos); return; }
            if (near < 0) return;
            Items[near].By = p; Items[near].Pos = Vector2.zero;
            me.Holds = near;
            Tell(Ev.Take, p, near, me.Pos);
        }

        void Water(Swimmer me, float dt)
        {
            int p = me.Who;
            bool watched = me.Fills && Watched(p);
            me.Seen = Mathf.Clamp01(me.Seen + (watched ? dt / Rules.Sure : -dt / Rules.Forget));
            if (me.Holds < 0) return;
            ref var it = ref Items[me.Holds];
            var what = Shore.Vessels[me.Holds];
            if (me.Fills)
            {
                it.Water = Mathf.Min(what.Litres, it.Water + what.Fill * dt);
                if (it.Water >= what.Litres) Tell(Ev.Full, p, me.Holds, me.Pos);
            }
            else if (me.Pours)
            {
                float some = Mathf.Min(it.Water, Rules.Pour * dt, Rules.Tank - me.Tank);
                it.Water -= some; me.Tank += some; me.Poured += some;
                if (it.Water <= 0.01f) { it.Water = 0f; Tell(Ev.Pour, p, me.Holds, new Vector2(me.Poured, 0f)); }
            }
            else if (it.Water > 0f && me.Act == Act.Free)
            {
                float fast = me.Vel.magnitude / Mathf.Max(0.01f, Pace(p));
                float rate = Rules.SpillWalk * Mathf.Clamp01(fast / Rules.Walk) + (Rules.SpillRun - Rules.SpillWalk) * Mathf.InverseLerp(Rules.Walk * 1.08f, Rules.Run, fast);
                it.Water = Mathf.Max(0f, it.Water - it.Water * rate * what.Slosh * dt);
            }
            if (!watched || me.Seen < 1f) return;
            Tell(Ev.Seen, p, me.Holds, me.Pos);
            it.Water = 0f;
            me.Seen = 0f; me.Safe = Rules.Safe;
            Change(me, Act.Told);
        }

        static void Jab(Swimmer me, Vector2 at)
        {
            var way = at - me.Pos;
            if (way.sqrMagnitude > 1e-4f) me.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Change(me, Act.Poke);
            me.Rest = Rules.PokeAgain;
        }

        void Poke(Swimmer me)
        {
            int what = Target(me.Who);
            if (what < 0) { if (me.Rest <= 0f) Tell(Ev.No, me.Who, me.Holds, me.Pos); return; }
            ref var it = ref Items[what];
            var at = it.By >= 0 ? P[it.By].Pos : it.Pos;
            it.Holed = true;
            me.Pokes--;
            Jab(me, at);
            Tell(Ev.Pop, me.Who, what, at);
        }

        void Swing(Swimmer me)
        {
            var foe = P[1 - me.Who];
            var off = foe.Pos - me.Pos;
            float far = off.magnitude;
            var way = far > 0.05f ? off / far : me.Ahead;
            bool hit = foe.Act != Act.Stumble && foe.Safe <= 0f && far < Rules.SwingReach && Vector2.Dot(way, me.Ahead) > 0f;
            Change(me, Act.Swing);
            me.Rest = Rules.SwingAgain;
            if (me.Holds >= 0) Items[me.Holds].Water *= 1f - Rules.KnockOwn;
            if (!hit) { Tell(Ev.Miss, me.Who, me.Holds, me.Pos); return; }
            me.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Change(foe, Act.Stumble);
            foe.Way = way; foe.Safe = Rules.Safe;
            if (foe.Holds >= 0) Items[foe.Holds].Water *= 1f - Rules.Knock;
            Tell(Ev.Hit, me.Who, foe.Holds, foe.Pos);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | Winner + 1 << 1;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Over = (all & 1) != 0; Winner = Mathf.Clamp((all >> 1) - 1, -1, 1);
            foreach (var p in P) p.Sync(t);
            int by = 0;
            for (int i = 0; i < Items.Length; i++) by |= Items[i].By + 1 << i * 2;
            t.Do(ref by);
            int holes = Waker;
            for (int i = 0; i < Items.Length; i++) if (Items[i].Holed) holes |= 2 << i;
            t.Do(ref holes);
            Waker = holes & 1;
            for (int i = 0; i < Items.Length; i++) Items[i].Holed = (holes & 2 << i) != 0;
            t.Do(ref Gaze); t.Do(ref Woke);
            for (int i = 0; i < Items.Length; i++) { ref var it = ref Items[i]; it.By = Mathf.Min(by >> i * 2 & 3, 2) - 1; t.Do(ref it.Pos); t.Do(ref it.Yaw); }
            t.Open();
            for (int i = 0; i < Items.Length; i++) t.Rare(ref Items[i].Water);
            t.Close();
            Moments.Sync(t);
        }
    }
}
