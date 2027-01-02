using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Dibs.Sim
{
    /// <summary>What has just happened. Who is one of the two; N is what it was done with (Good), or one of the things below.</summary>
    public enum Ev
    {
        Take, Put,
        /// <summary>There's nothing to do here, or no room for it.</summary>
        No,
        Hurry,
        /// <summary>Mom has paid, and the doors open.</summary>
        Paid,
        Jump, Land,
        Shove, Miss,
        /// <summary>Uses N.</summary>
        Use,
        /// <summary>Something that was thrown comes down. N: what.</summary>
        Splat,
        /// <summary>Who has been hit. N: by what (Hit).</summary>
        Hurt,
        /// <summary>The umbrella has taken it.</summary>
        Block,
        /// <summary>The ground begins to glow: lightning is coming.</summary>
        Warn, Bolt,
        /// <summary>A car on its way down, and there.</summary>
        Falls, Crash,
        /// <summary>They pull at a locked door.</summary>
        Rattle,
        Home,
    }

    /// <summary>What can hit somebody.</summary>
    public enum Hit { Shove, Melon, Milk, Bolt, Car, Carts, Wreck, Hurdle, Geese }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N + 1 << 6;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.Home); Who = what >> 5 & 1; N = Mathf.Clamp((what >> 6) - 1, -1, 8);
            t.Do(ref At);
        }
    }

    /// <summary>Something that flies, or has landed. Kind: a Good, or -1 for none.</summary>
    public struct Shot
    {
        public int Kind, By;
        public Vector2 From, To;
        public float T, For;
        public Vector2 At => Vector2.Lerp(From, To, For > 0f ? T / For : 1f);
    }

    /// <summary>A spot that will be struck. T: seconds left; below 0 there is none.</summary>
    public struct Bolt { public Vector2 At; public float T; }

    /// <summary>
    /// Two kids: first in the shop, until Mom has paid, then across the parking lot, in steps of a sixtieth of a second. Nothing here knows about the
    /// screen. The same two sticks always give the same game: all dice are thrown before it begins, or fall by what time it is.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Runner[] P = { new Runner(0), new Runner(1) };
        public readonly Item[] Items = new Item[Place.Things];
        public readonly Shot[] Shots = new Shot[4];
        /// <summary>Milk on the ground. x, y; and whether it's there.</summary>
        public readonly Vector3[] Milk = new Vector3[6];
        public readonly Bolt[] Bolts = { new Bolt { T = -1f }, new Bolt { T = -1f }, new Bolt { T = -1f } };
        /// <summary>The car from the sky: where it comes down, and in how long. Below 0: it's there. Zero, and it hasn't been seen yet.</summary>
        public Vector2 Wreck;
        public float WreckIn;
        public readonly int Seed;

        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        /// <summary>Until Mom has paid.</summary>
        public float Shopping => Mathf.Max(0f, Rules.Shop - Time);
        /// <summary>The doors are open.</summary>
        public bool Open => Tick >= Mathf.RoundToInt(Rules.Shop / Rules.Frame);
        /// <summary>How long they have been. Below 0 before that.</summary>
        public float Since => Time - Rules.Shop;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. Who has won, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        public Game(int seed)
        {
            Seed = seed;
            Place.Stock(new Dice(seed), Items);
            for (int i = 0; i < Shots.Length; i++) Shots[i].Kind = -1;
        }

        void Tell(Ev kind, int who, int n, Vector2 at)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- what can be done where

        public Mover Mover(int n) => Place.Move(Seed, n, Since);
        public float Wind => Place.Wind(Seed, Since);
        /// <summary>How far from the seat.</summary>
        public float Away(int p) => (P[p].Pos - Place.Seat).magnitude;
        public bool AtSeat(int p) => Open && P[p].High < 0.6f && Away(p) < Rules.SeatNear;
        Vector2 Fallen => WreckIn < 0f ? Wreck : Vector2.zero;

        /// <summary>Which thing they would pick up, or -1.</summary>
        public int Nearest(int p)
        {
            var me = P[p];
            int best = -1;
            float least = Rules.Reach;
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].By >= 0) continue;
                var off = Items[i].Pos - me.Pos;
                float far = off.magnitude;
                if (far > Rules.Reach) continue;
                far -= Vector2.Dot(off.normalized, me.Ahead) * 0.3f; // what they look at comes first
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        public bool CanShove(int p)
        {
            var foe = P[1 - p]; var off = foe.Pos - P[p].Pos;
            return P[p].Act == Act.Free && P[p].Rest <= 0f && foe.Act != Act.In && foe.Safe <= 0f && off.magnitude < Rules.ShoveReach && Mathf.Abs(foe.High - P[p].High) < 1f;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            if (!Over)
            {
                if (Tick == Mathf.RoundToInt((Rules.Shop - Rules.HurryLeft) / dt)) Tell(Ev.Hurry, 0, -1, Vector2.zero);
                if (Tick == Mathf.RoundToInt(Rules.Shop / dt)) Tell(Ev.Paid, 0, -1, Vector2.zero);
                if (Left <= 0f && Led < 0) { float x = Away(0), y = Away(1); Finish(Mathf.Abs(x - y) < 0.05f ? -1 : x < y ? 0 : 1); }
            }
            Move(P[0], a, dt);
            Move(P[1], b, dt);
            Apart();
            Fly(dt);
            if (Open) Weather(dt);
            for (int p = 0; p < 2; p++) if (Open) Around(P[p]);
            for (int p = 0; p < 2; p++) Climb(P[p], dt);
        }

        void Finish(int who)
        {
            Over = true;
            Winner = who;
            Tell(Ev.Home, Mathf.Max(0, who), -1, Place.Seat);
        }

        static void Change(Runner me, Act to) { me.Act = to; me.T = 0f; }
        static float Less(float v, float dt) => Mathf.Max(0f, v - dt);

        void Move(Runner me, Stick s, float dt)
        {
            var was = me.Held;
            me.Held = s;
            me.T += dt;
            me.Safe = Less(me.Safe, dt); me.Rest = Less(me.Rest, dt); me.Fast = Less(me.Fast, dt); me.Shield = Less(me.Shield, dt); me.Geese = Less(me.Geese, dt); me.Locked = Less(me.Locked, dt);
            me.Float = Less(me.Float, dt);
            if (me.Act == Act.In) { me.Vel = Vector2.zero; me.High = me.Up = 0f; return; }

            Hear(me, s, was, dt);
            var want = Vector2.zero;
            float push = Rules.Push;
            switch (me.Act)
            {
                case Act.Free:
                case Act.Shove:
                    if (me.Act == Act.Shove && me.T >= Rules.ShoveFor) Change(me, Act.Free);
                    if (Over) break;
                    var move = Vector2.ClampMagnitude(s.Move, 1f);
                    want = move * (Open ? Rules.Run : Rules.InShop);
                    if (me.Fast > 0f) want *= Rules.DrinkMore;
                    if (me.Float > 0f) want *= Rules.FloatMore;
                    if (me.Pecked) want *= Rules.GeeseSlow;
                    if (me.High > 0.02f && me.Float <= 0f) push = Rules.Air;
                    else if (want.sqrMagnitude < 0.01f || Vector2.Dot(want, me.Vel) < 0f) push = Rules.Brake;
                    if (move.sqrMagnitude > 0.02f && me.Act == Act.Free) Turn(me, move, dt);
                    if (me.DoIn > 0f && (Open ? Hop(me) : Pick(me))) me.DoIn = 0f;
                    if (me.UseIn > 0f && (Open ? Use(me, me.UseWhat) : PutBack(me, me.UseWhat))) me.UseIn = 0f;
                    if (me.ShoveIn > 0f && me.Rest <= 0f && me.Act == Act.Free) { me.ShoveIn = 0f; Shove(me); }
                    break;
                case Act.Trip:
                    want = me.Ahead * (2.6f * (1f - me.T / Rules.Trip)); push = 14f;
                    if (me.T >= Rules.Trip) Change(me, Act.Free);
                    break;
                case Act.Down:
                    push = me.High > 0.05f ? 1f : 9f;
                    if (me.T >= Rules.Down) Change(me, Act.Free);
                    break;
                case Act.Slip:
                    push = 2.5f;
                    if (me.T >= Rules.Slide) Change(me, Act.Free);
                    break;
            }
            me.Vel = Vector2.MoveTowards(me.Vel, want, push * dt);

            // Up and down
            if (me.Float > 0f && !me.Lying) { me.Up = 0f; me.High = Mathf.MoveTowards(me.High, Rules.FloatHigh, dt * 4f); }
            else if (me.High > 0f || me.Up > 0f)
            {
                me.Up -= Rules.Fall * dt;
                me.High += me.Up * dt;
                if (me.High <= 0f) { me.High = me.Up = 0f; if (me.Act == Act.Free) Tell(Ev.Land, me.Who, -1, me.Pos); }
            }
            // The wind takes hold of whoever has no umbrella, and more so with balloons
            var by = me.Vel;
            if (Open && me.Pos.y > 1f && me.Shield <= 0f && !Over) by.x += Wind * Rules.Gust * (me.Float > 0f ? 1.6f : 1f);
            if (by.sqrMagnitude < 1e-6f) { me.Vel = Vector2.zero; return; }
            me.Pos = Place.Clear(me.Pos + by * dt, Rules.Body, me.High, Open, Fallen);
        }

        /// <summary>What has just been pressed. It is done as soon as it can be, if that is soon enough.</summary>
        void Hear(Runner me, Stick s, Stick was, float dt)
        {
            // Whoever has nothing in reach is only told so once they have had their chance
            if (me.DoIn > 0f && (me.DoIn = Less(me.DoIn, dt)) <= 0f && !Open && me.Act == Act.Free) Tell(Ev.No, me.Who, -1, me.Pos);
            me.ShoveIn = Less(me.ShoveIn, dt); me.UseIn = Less(me.UseIn, dt);
            if (Over || Tick == Mathf.RoundToInt(Rules.Shop / Rules.Frame)) me.DoIn = me.ShoveIn = me.UseIn = 0f; // what was meant for the shop stays there
            if (Over) return;
            if (s.Do && !was.Do) me.DoIn = Rules.Early;
            if (s.Shove && !was.Shove) me.ShoveIn = Rules.Early;
            for (int k = 0; k < Rules.Slots; k++) if (s.Slot(k) && !was.Slot(k)) { me.UseWhat = k; me.UseIn = Rules.Early; }
        }

        static void Turn(Runner me, Vector2 way, float dt)
        {
            me.Yaw = Mathf.MoveTowardsAngle(me.Yaw, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, Rules.Round * dt);
            me.Yaw = Mathf.Repeat(me.Yaw + 180f, 360f) - 180f;
        }

        /// <summary>They don't run through each other.</summary>
        void Apart()
        {
            if (P[0].Act == Act.In || P[1].Act == Act.In || Mathf.Abs(P[0].High - P[1].High) > 1f) return;
            var off = P[1].Pos - P[0].Pos;
            float far = off.magnitude, least = Rules.Body * 2f;
            if (far >= least) return;
            var way = far > 0.001f ? off / far : Vector2.right;
            for (int p = 0; p < 2; p++) P[p].Pos = Place.Clear(P[p].Pos + way * ((least - far) * 0.5f * (p == 0 ? -1f : 1f)), Rules.Body, P[p].High, Open, Fallen);
        }

        // ---------------------------------------------------------------- hands

        // These say whether that is done with. If not, it is tried again in the next step
        bool Pick(Runner me)
        {
            int n = Nearest(me.Who), at = me.Free;
            if (n < 0) return false;
            if (at < 0) { Tell(Ev.No, me.Who, (int)Items[n].Kind, me.Pos); return true; }
            Items[n].By = me.Who; Items[n].Pos = Vector2.zero; Items[n].Floor = false;
            me.Bag[at] = (int)Items[n].Kind;
            Tell(Ev.Take, me.Who, me.Bag[at], me.Pos);
            return true;
        }

        /// <summary>Out of the bag, and onto the floor.</summary>
        void Lose(Runner me, int slot, Vector2 where)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].By != me.Who || (int)Items[i].Kind != me.Bag[slot]) continue;
                Items[i].By = -1; Items[i].Floor = true;
                Items[i].Pos = Place.Clear(where, 0.3f, 0f, false);
                break;
            }
            me.Bag[slot] = -1;
        }

        bool PutBack(Runner me, int slot)
        {
            int what = me.Bag[slot];
            if (what < 0) { Tell(Ev.No, me.Who, -1, me.Pos); return true; }
            Lose(me, slot, me.Pos + me.Ahead * 0.7f);
            Tell(Ev.Put, me.Who, what, me.Pos);
            return true;
        }

        bool Hop(Runner me)
        {
            if (me.High > 0f || me.Float > 0f) return false;
            me.Up = Rules.Jump; me.High = 0.001f;
            Tell(Ev.Jump, me.Who, -1, me.Pos);
            return true;
        }

        void Shove(Runner me)
        {
            var foe = P[1 - me.Who];
            bool hit = CanShove(me.Who);
            var way = (foe.Pos - me.Pos).normalized;
            Change(me, Act.Shove);
            me.Rest = Rules.ShoveAgain;
            if (!hit) { Tell(Ev.Miss, me.Who, -1, me.Pos); return; }
            me.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Tell(Ev.Shove, me.Who, -1, foe.Pos);
            if (!Hurt(foe, Hit.Shove, way * Rules.ShoveSpeed) || Open) return;
            // In the shop something falls out of the bag
            for (int k = Rules.Slots - 1; k >= 0; k--) if (foe.Bag[k] >= 0) { Lose(foe, k, foe.Pos + way * 1.2f); break; }
        }

        bool Use(Runner me, int slot)
        {
            int what = me.Bag[slot];
            if (what < 0) { Tell(Ev.No, me.Who, -1, me.Pos); return true; }
            if (me.Act != Act.Free) return false; // both hands are on somebody
            var foe = P[1 - me.Who];
            me.Bag[slot] = -1;
            Tell(Ev.Use, me.Who, what, me.Pos);
            switch ((Good)what)
            {
                case Good.Melon: Throw(me, foe, what); break;
                case Good.Milk:
                    int old = 0;
                    for (int i = 0; i < Milk.Length; i++) if (Milk[i].z <= 0f) { old = i; break; }
                    var at = me.Pos - me.Ahead * (Rules.Milk + 0.5f);
                    at.x = Mathf.Clamp(at.x, -Place.Side + 1f, Place.Side - 1f);
                    Milk[old] = new Vector3(at.x, at.y, 1f);
                    Tell(Ev.Splat, me.Who, what, at);
                    break;
                case Good.Drink: me.Fast = Rules.DrinkFor; break;
                case Good.Umbrella: me.Shield = Rules.ShieldFor; break;
                case Good.Bread: Throw(me, foe, what); break;
                case Good.Balloons: me.Float = Rules.FloatFor; break;
                case Good.Key: foe.Locked = Rules.LockFor; foe.Seat = 0f; break;
                case Good.Aerial: Throw(me, foe, what); break;
            }
            return true;
        }

        /// <summary>At the other one, if they are near enough, and otherwise straight on. Bread and aerial find them, a melon has to hit.</summary>
        void Throw(Runner me, Runner foe, int what)
        {
            var to = foe.Pos;
            float far = (to - me.Pos).magnitude, t = Mathf.Clamp(far / Rules.ThrowSpeed, 0.25f, 1.3f);
            if (what == (int)Good.Melon)
            {
                if (far > Rules.Throw) { to = me.Pos + me.Ahead * Rules.Throw; t = Rules.Throw / Rules.ThrowSpeed; }
                else to += foe.Vel * (t * Rules.Lead);
            }
            for (int i = 0; i < Shots.Length; i++)
            {
                if (Shots[i].Kind >= 0) continue;
                Shots[i] = new Shot { Kind = what, By = me.Who, From = me.Pos, To = to, For = t };
                return;
            }
        }

        // ---------------------------------------------------------------- what comes of it

        /// <summary>Somebody is hit. Says whether that did anything.</summary>
        bool Hurt(Runner me, Hit by, Vector2 way)
        {
            if (me.Act == Act.In || me.Safe > 0f || Over) return false;
            if (me.Shield > 0f && by != Hit.Hurdle && by != Hit.Milk && by != Hit.Car && by != Hit.Wreck)
            {
                me.Shield = 0f; me.Safe = 0.6f;
                Tell(Ev.Block, me.Who, (int)by, me.Pos);
                return false;
            }
            me.Seat = 0f;
            Tell(Ev.Hurt, me.Who, (int)by, me.Pos);
            if (by == Hit.Geese) return true;
            me.Float = 0f;
            switch (by)
            {
                case Hit.Shove: Change(me, Act.Trip); me.Vel = way; break;
                case Hit.Hurdle: Change(me, Act.Trip); me.Vel *= 0.6f; break;
                case Hit.Milk: Change(me, Act.Slip); me.Vel = me.Vel.normalized * Mathf.Max(me.Vel.magnitude, 4f); break;
                default: Change(me, Act.Down); me.Vel = way; me.High = Mathf.Max(me.High, 0.01f); me.Up = by == Hit.Car || by == Hit.Wreck ? 4.2f : 3f; break;
            }
            me.Safe = (me.Act == Act.Down ? Rules.Down : me.Act == Act.Slip ? Rules.Slide : Rules.Trip) + Rules.Safe * (by == Hit.Hurdle ? 0.4f : 0.7f);
            return true;
        }

        void Fly(float dt)
        {
            for (int i = 0; i < Shots.Length; i++)
            {
                ref var s = ref Shots[i];
                if (s.Kind < 0) continue;
                var foe = P[1 - s.By];
                if (s.Kind != (int)Good.Melon) s.To = foe.Pos;
                s.T += dt;
                if (s.T < s.For) continue;
                Tell(Ev.Splat, s.By, s.Kind, s.To);
                switch ((Good)s.Kind)
                {
                    case Good.Melon: if ((foe.Pos - s.To).magnitude < Rules.Splat && foe.High < 1.2f) Hurt(foe, Hit.Melon, (s.To - s.From).normalized * 3.5f); break;
                    case Good.Bread: foe.Geese = Rules.GeeseFor + Rules.GeeseIn; break;
                    case Good.Aerial: foe.Aerial = Rules.AerialIn; break;
                }
                s = new Shot { Kind = -1 };
            }
            for (int p = 0; p < 2; p++)
            {
                var me = P[p];
                // The geese are there: an umbrella scares them away
                if (me.Geese > 0f && me.Pecked && me.Shield > 0f) { me.Geese = 0f; Hurt(me, Hit.Geese, Vector2.zero); }
                if (me.Aerial <= 0f) continue;
                me.Aerial -= dt;
                if (me.Aerial > 0f) continue;
                me.Aerial = 0f;
                Strike(me.Pos, Rules.AerialWide, p);
            }
        }

        void Strike(Vector2 at, float wide, int who)
        {
            Tell(Ev.Bolt, who, -1, at);
            for (int p = 0; p < 2; p++)
            {
                var off = P[p].Pos - at;
                if (off.magnitude < wide) Hurt(P[p], Hit.Bolt, off.sqrMagnitude > 0.01f ? off.normalized * 3f : P[p].Ahead * 2f);
            }
        }

        void Weather(float dt)
        {
            // Lightning goes for one after the other, a little ahead of where they are
            int n = Mathf.RoundToInt((Since - Rules.BoltFirst) / dt), each = Mathf.RoundToInt(Rules.BoltEach / dt);
            if (n >= 0 && n % each == 0 && !Over)
            {
                int k = n / each, who = (k + (Seed & 1)) & 1;
                var me = P[who];
                var at = me.Pos + me.Vel * (Rules.BoltWarn * Place.Luck(Seed, 100 + k, 0.7f, 1.1f)) + new Vector2(Place.Luck(Seed, 200 + k, -1.2f, 1.2f), Place.Luck(Seed, 300 + k, -0.8f, 1.6f));
                at.x = Mathf.Clamp(at.x, -Place.Lane, Place.Lane);
                if (at.y > 3f && (at - Place.Seat).magnitude > Rules.Calm)
                {
                    Bolts[k % Bolts.Length] = new Bolt { At = at, T = Rules.BoltWarn };
                    Tell(Ev.Warn, who, -1, at);
                }
            }
            for (int i = 0; i < Bolts.Length; i++)
            {
                if (Bolts[i].T <= 0f) continue;
                Bolts[i].T -= dt;
                if (Bolts[i].T <= 0f) { Bolts[i].T = -1f; Strike(Bolts[i].At, Rules.BoltWide, 0); }
            }

            // And then there is the car
            if (Wreck == Vector2.zero)
            {
                if (Since < Rules.WreckAt || Over) return;
                float y = Mathf.Max(P[0].Pos.y, P[1].Pos.y) + Rules.WreckAhead;
                if (y > Place.RoadFrom - 3f && y < Place.RoadTo + 3f) y = Place.RoadFrom - 3f;
                if (y > 50f) y = Mathf.Min(y, 68f);
                Wreck = new Vector2(Place.Luck(Seed, 400, -2.2f, 2.2f), y);
                WreckIn = Rules.WreckWarn;
                Tell(Ev.Falls, 0, -1, Wreck);
            }
            else if (WreckIn > 0f)
            {
                WreckIn -= dt;
                if (WreckIn > 0f) return;
                WreckIn = -1f;
                Tell(Ev.Crash, 0, -1, Wreck);
                for (int p = 0; p < 2; p++)
                {
                    var off = P[p].Pos - Wreck;
                    if (off.magnitude < Rules.WreckWide) Hurt(P[p], Hit.Wreck, (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down) * 5f);
                }
            }
        }

        /// <summary>What they run into.</summary>
        void Around(Runner me)
        {
            if (me.Act == Act.In) return;
            const float body = Rules.Body;
            for (int n = 0; n < Place.Moving; n++)
            {
                var m = Mover(n);
                if (!m.On || me.High > m.High) continue;
                var off = me.Pos - m.At;
                float x = m.Half.x + body - Mathf.Abs(off.x), y = m.Half.y + body - Mathf.Abs(off.y);
                if (x <= 0f || y <= 0f) continue;
                bool fast = m.Vel.magnitude > 1.6f, low = m.What == Sim.Mover.Sort.Carts || m.What == Sim.Mover.Sort.Loose;
                if (low) Hurt(me, Hit.Carts, m.Vel.normalized * 3f);
                else if (fast) Hurt(me, Hit.Car, m.Vel.normalized * Mathf.Min(7f, m.Vel.magnitude * 0.7f) + new Vector2(0f, off.y > 0f ? 1.5f : -1.5f));
                var at = me.Pos;
                if (x < y) at.x += off.x > 0f ? x : -x; else at.y += off.y > 0f ? y : -y;
                me.Pos = Place.Clear(at, body, me.High, true, Fallen);
            }
            if (me.High > Rules.Over || me.Lying || me.Act == Act.Trip) return;
            foreach (var h in Place.Hurdles) if (Mathf.Abs(me.Pos.x - h.At.x) < h.Half.x + 0.12f && Mathf.Abs(me.Pos.y - h.At.y) < h.Half.y + 0.12f && me.Vel.magnitude > 2.4f) { Hurt(me, Hit.Hurdle, Vector2.zero); return; }
            foreach (var m in Milk) if (m.z > 0f && (me.Pos - new Vector2(m.x, m.y)).magnitude < Rules.Milk && me.Vel.magnitude > 1.5f) { Hurt(me, Hit.Milk, Vector2.zero); return; }
        }

        void Climb(Runner me, float dt)
        {
            if (me.Act != Act.Free || Over || !AtSeat(me.Who) || P[1 - me.Who].Act == Act.In) { if (me.Act != Act.In) me.Seat = Mathf.Max(0f, me.Seat - dt * 3f); return; }
            if (me.Locked > 0f) { if (Tick % 24 == 0) Tell(Ev.Rattle, me.Who, -1, me.Pos); return; }
            me.Seat = Mathf.Min(1f, me.Seat + dt / Rules.Board);
            if (me.Seat < 1f || Led >= 0) return;
            Change(me, Act.In);
            me.Vel = Vector2.zero; me.Pos = Place.Seat;
            Finish(me.Who);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | Winner + 1 << 1;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Over = (all & 1) != 0; Winner = Mathf.Clamp((all >> 1) - 1, -1, 1);
            foreach (var p in P) p.Sync(t);
            // Kinds and places of what is on the shelves follow from the seed: only what has moved is sent. Two numbers hold who has what
            for (int half = 0; half < 2; half++)
            {
                int by = 0;
                for (int i = 0; i < 9; i++) { ref var it = ref Items[half * 9 + i]; by |= it.By + 1 << i * 2; }
                t.Do(ref by);
                for (int i = 0; i < 9; i++) Items[half * 9 + i].By = (by >> i * 2 & 3) - 1;
            }
            for (int half = 0; half < 2; half++)
            {
                t.Open();
                for (int i = 0; i < 9; i++) { ref var it = ref Items[half * 9 + i]; t.Rare(ref it.Pos); }
                t.Close();
            }
            t.Open();
            for (int i = 0; i < Items.Length; i++) t.Rare(ref Items[i].Floor);
            t.Close();
            for (int i = 0; i < Shots.Length; i++)
            {
                ref var s = ref Shots[i];
                int what = s.Kind < 0 ? 0 : s.Kind + 1 | s.By << 4;
                t.Do(ref what);
                s.Kind = Mathf.Min(what & 15, Goods.Kinds) - 1; s.By = what >> 4 & 1;
                t.Open(); t.Rare(ref s.From); t.Rare(ref s.To); t.Rare(ref s.T); t.Rare(ref s.For); t.Close();
            }
            t.Open();
            for (int i = 0; i < Milk.Length; i++) t.Rare(ref Milk[i]);
            t.Close();
            t.Open();
            for (int i = 0; i < Bolts.Length; i++) { t.Rare(ref Bolts[i].At); t.Rare(ref Bolts[i].T); }
            t.Rare(ref Wreck); t.Rare(ref WreckIn);
            t.Close();
            Moments.Sync(t);
        }
    }
}
