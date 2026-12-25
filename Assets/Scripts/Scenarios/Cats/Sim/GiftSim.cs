using System;
using UnityEngine;

namespace Cats.Sim
{
    /// <summary>
    /// The whole game, without a picture: two cats, everything small that lives in the garden, and the owner. Step it 60 times a second.
    /// What the prey does is in Wild.cs, the owner in People.cs.
    /// </summary>
    public sealed partial class GiftSim
    {
        public const int Kept = 20, GiftsKept = 28;

        public readonly Cat[] Cats = { new Cat(), new Cat() };
        public readonly Prey[] Prey;
        public readonly Owner Owner = new Owner();
        /// <summary>The latest gifts: number n is at [n % GiftsKept].</summary>
        public readonly Gift[] Gifts = new Gift[GiftsKept];
        public int GiftCount;

        public float Time, Clock = Rules.Seconds;
        public bool Rush, Overtime, Over;
        /// <summary>Who won, once it's Over. -1: nobody.</summary>
        public int Winner = -1;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random luck;
        float Roll() => (float)luck.NextDouble();
        float Roll(float a, float b) => a + (b - a) * Roll();
        int Pick(int n) => luck.Next(n);

        public GiftSim(int seed)
        {
            luck = new System.Random(seed);
            for (int i = 0; i < 2; i++)
            {
                var c = Cats[i];
                c.At = Garden.Starts[i];
                c.Yaw = c.View = 180f; c.Pitch = -12f;
            }
            int n = Rules.RushMice;
            foreach (int m in Rules.Many) n += m;
            Prey = new Prey[n];
            for (int k = 0, at = 0; k <= (int)Kind.Count; k++)
                for (int i = k < (int)Kind.Count ? Rules.Many[k] : Rules.RushMice; i > 0; i--)
                    Prey[at++] = new Prey { Kind = k < (int)Kind.Count ? (Kind)k : Kind.Mouse, Extra = k == (int)Kind.Count, Timer = 9999f };
            WakeTheGarden();
            StartOwner();
        }

        internal void Tell(Happening kind, Vector2 at, float high = 0f, int who = -1, float what = 0f) =>
            Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, High = high, Who = who, What = what };

        public void Step(float dt, Pad one, Pad two)
        {
            if (Over) { Linger(dt); return; }
            Time += dt; Clock -= dt;
            // Neither cat is always first.
            bool swap = (int)(Time * 60f + 0.5f) % 2 == 1;
            StepCat(swap ? 1 : 0, swap ? two : one, dt);
            StepCat(swap ? 0 : 1, swap ? one : two, dt);
            Apart();
            for (int i = 0; i < 2; i++) Paws(swap ? 1 - i : i, dt);
            foreach (var p in Prey) StepPrey(p, dt);
            StepOwner(dt);
            for (int i = 0; i < 2; i++) Hand(swap ? 1 - i : i);
            for (int i = 0; i < 2; i++) TakeAim(i);

            if (!Rush && !Overtime && Clock <= Rules.RushAt) StartRush();
            if (Over || Clock > 0f) return;
            if (!Overtime && Cats[0].Gifts == Cats[1].Gifts) { Overtime = true; Clock = Rules.OvertimeSeconds; Tell(Happening.Overtime, Vector2.zero); }
            else End(Cats[0].Gifts == Cats[1].Gifts ? -1 : Cats[0].Gifts > Cats[1].Gifts ? 0 : 1);
        }

        void End(int winner)
        {
            Over = true; Winner = winner; Clock = Mathf.Max(0f, Clock);
            Tell(Happening.Over, Vector2.zero, 0f, winner);
            foreach (var c in Cats) { c.Aim = -1; if (c.Doing == Doing.Wind) Do(c, Doing.Free); }
            // She goes to see the better of the two, or whoever is nearer.
            caller = winner >= 0 ? winner : (Cats[0].At - Owner.At).sqrMagnitude < (Cats[1].At - Owner.At).sqrMagnitude ? 0 : 1;
            Owner.Cat = caller; Owner.Left = 999f; Owner.Measured = 0f;
            if (Owner.Mood != Mood.Listen) Feel(Mood.Called);
        }

        /// <summary>The time is up, but the evening goes on: the cats come to a stop and nothing counts any more.</summary>
        void Linger(float dt)
        {
            Time += dt;
            for (int i = 0; i < 2; i++)
            {
                StepCat(i, default, dt);
                var c = Cats[i];
                var to = Owner.At - c.At;
                if (i == caller && c.Doing == Doing.Free && c.Going.sqrMagnitude < 0.04f && to.sqrMagnitude < 16f) c.Yaw = Mathf.MoveTowardsAngle(c.Yaw, Garden.Bearing(to), 150f * dt);
            }
            Apart();
            foreach (var p in Prey) StepPrey(p, dt);
            StepOwner(dt);
        }

        // ------------------------------------------------------------------ a cat

        /// <summary>How fast a cat could run right now.</summary>
        public float TopSpeed(Cat c)
        {
            float v = Rules.RunSpeed;
            if (c.Carry >= 0) v *= Rules.Burden[(int)Prey[c.Carry].Kind];
            if (c.Zoom > 0f) v *= Rules.ZoomFactor;
            if (Wading(c)) v *= Rules.WadeFactor;
            else if (c.Wet > 0f) v *= Rules.WetFactor;
            return v;
        }

        public static bool Wading(Cat c) => c.High < 0.05f && Garden.InWater(c.At);

        void StepCat(int who, Pad pad, float dt)
        {
            var c = Cats[who];
            c.View = Mathf.Repeat(c.View + pad.Look.x, 360f);
            c.Pitch = Mathf.Clamp(c.Pitch + pad.Look.y, -50f, 32f);
            c.Since += dt;
            c.SwatWait = Mathf.Max(0f, c.SwatWait - dt); c.MeowWait = Mathf.Max(0f, c.MeowWait - dt); c.Safe = Mathf.Max(0f, c.Safe - dt);
            c.Zoom = Mathf.Max(0f, c.Zoom - dt); c.DropWait = Mathf.Max(0f, c.DropWait - dt); c.JumpAsked = Mathf.Max(0f, c.JumpAsked - dt); c.Thump = Mathf.Max(0f, c.Thump - dt * 3.5f);
            if (pad.Jump) c.JumpAsked = Rules.JumpEarly;
            bool pressed = pad.Fire && !c.Fired, swat = pad.Swat && !c.Swatted;
            c.Fired = pad.Fire; c.Swatted = pad.Swat;

            switch (c.Doing)
            {
                case Doing.Wind:
                    c.Wind = Mathf.Min(1f, c.Wind + dt / Rules.WindTime);
                    if (!pad.Fire) Pounce(who, c);
                    else if (c.JumpAsked > 0f || !c.Grounded) Do(c, Doing.Free); // thought better of it
                    break;
                case Doing.Miss: if (c.Since >= Rules.MissTime) Do(c, Doing.Free); break;
                case Doing.Stun: if (c.Since >= c.StunFor && c.Grounded) { Do(c, Doing.Free); c.Safe = Rules.SafeTime; } break;
                case Doing.Give: if (c.Since >= Rules.GiveTime) { Do(c, Doing.Free); c.Zoom = Rules.ZoomTime; } break;
            }
            // A button that's still down from before works as soon as it can.
            if (c.Doing == Doing.Free && c.Carry < 0 && c.Swat < 0f && pad.Fire && (pressed || c.Grounded))
            {
                if (c.Grounded) { Do(c, Doing.Wind); c.Wind = 0f; }
                else if (pressed) AirPounce(who, c);
            }
            if (swat && c.SwatWait <= 0f && (c.Doing == Doing.Free || c.Doing == Doing.Wind))
            {
                Do(c, Doing.Free);
                c.Swat = 0f; c.SwatDone = false; c.SwatWait = Rules.SwatWait;
                Tell(Happening.Swat, c.At, c.High, who);
            }
            if (pad.Meow && c.MeowWait <= 0f && c.Doing != Doing.Stun) { c.MeowWait = Rules.MeowWait; Tell(Happening.Meow, c.At, c.High, who, c.Carry >= 0 ? 1f : 0f); Call(who); }

            // Where to, and how fast.
            var ahead = Garden.Heading(c.View);
            var want = Vector2.ClampMagnitude(new Vector2(ahead.y, -ahead.x) * pad.Move.x + ahead * pad.Move.y, 1f);
            float top = TopSpeed(c);
            c.Sneaking = (pad.Sneak || c.Doing == Doing.Wind) && c.Grounded && c.Doing <= Doing.Wind;
            if (c.Doing == Doing.Wind) top *= Rules.SneakSpeed / Rules.RunSpeed * 0.55f;
            else if (c.Sneaking) top *= Rules.SneakSpeed / Rules.RunSpeed;
            if (c.Swat >= 0f) top *= 0.75f;
            float push = c.Grounded ? Rules.Push : Rules.AirPush;
            if (c.Doing == Doing.Miss || c.Doing == Doing.Give) { want = Vector2.zero; push = 13f; }
            else if (c.Doing == Doing.Stun) { want = Vector2.zero; push = c.Grounded ? 7f : 0f; }
            else if (c.Doing == Doing.Leap) push = 0f;
            else if (!c.Grounded && want.sqrMagnitude < 0.01f) push = 2f; // keeps going in the air
            c.Going = Vector2.MoveTowards(c.Going, want * top, push * dt);

            float face = c.Yaw, speed = c.Going.magnitude;
            if (c.Doing == Doing.Wind || c.Swat >= 0f && c.Swat < 0.2f) face = c.View;
            else if (c.Doing == Doing.Leap || c.Doing == Doing.Free && speed > 0.25f) face = Garden.Bearing(c.Going);
            c.Yaw = Mathf.MoveTowardsAngle(c.Yaw, face, Rules.TurnSpeed * (c.Doing == Doing.Leap ? 2f : speed < 1f ? 0.6f : 1f) * dt);

            Travel(who, c, pad, dt);

            if (Wading(c)) { if (c.Wet < Rules.WetTime - 0.6f) Tell(Happening.Splash, c.At, 0f, who, Mathf.Clamp01(speed / 5f)); c.Wet = Rules.WetTime; }
            else if (c.Wet > 0f)
            {
                float was = c.Wet;
                c.Wet = Mathf.Max(0f, c.Wet - dt);
                if (was > Rules.WetTime - 0.5f && c.Wet <= Rules.WetTime - 0.5f) Tell(Happening.Shake, c.At, c.High, who);
            }

            // What it can be heard by.
            bool still = speed < 0.2f;
            float loud = still ? Rules.LoudStill : c.Sneaking ? Rules.LoudSneak : Mathf.Lerp(Rules.LoudSneak, Rules.LoudRun, Mathf.InverseLerp(Rules.SneakSpeed, Rules.RunSpeed, speed));
            if (c.Doing == Doing.Leap) loud = 0.36f;
            else if (!c.Grounded) loud *= 0.6f;
            if (c.Wet > 0f && !still) loud *= 1.5f;
            if ((c.Sneaking || still) && Garden.Long(c.At) > 0.5f) loud *= Rules.GrassQuiet;
            c.Loud = Mathf.Max(loud, c.Thump);

            if (c.Grounded && speed > 0.4f)
            {
                c.StepLeft -= speed * dt;
                if (c.StepLeft <= 0f) { c.StepLeft = c.Sneaking ? 0.34f : 0.72f; Tell(Happening.Step, c.At, c.High, who, c.Loud); }
            }
        }

        static void Do(Cat c, Doing what) { c.Doing = what; c.Since = 0f; }

        void Travel(int who, Cat c, Pad pad, float dt)
        {
            c.OffGround = c.Grounded ? 0f : c.OffGround + dt;
            if (c.JumpAsked > 0f && c.Doing == Doing.Free && (c.Grounded || c.OffGround < Rules.JumpLate && c.Rise <= 0f))
            {
                c.JumpAsked = 0f; c.Grounded = false; c.OffGround = 1f;
                c.Rise = Rules.JumpSpeed * (c.Carry >= 0 ? 0.5f + 0.5f * Rules.Burden[(int)Prey[c.Carry].Kind] : 1f) * (Wading(c) ? 0.8f : 1f);
                Tell(Happening.Jump, c.At, c.High, who);
            }
            var to = c.At + c.Going * dt;
            float step = c.Grounded ? Rules.StepUp : Rules.AirStep;
            if (Garden.Settle(ref to, Rules.Radius, c.High + step, c.High + Rules.Tall) && dt > 0f)
            {
                // What the wall took away is gone, so it doesn't push against it for ever.
                var real = (to - c.At) / dt;
                if (real.sqrMagnitude < c.Going.sqrMagnitude) c.Going = Vector2.Lerp(c.Going, real, 0.5f);
            }
            c.At = to;
            float ground = Garden.Ground(c.At, c.High, step);
            if (c.Grounded)
            {
                if (ground < c.High - Rules.StepUp) { c.Grounded = false; c.Rise = 0f; }
                else { c.High = ground; c.Rise = 0f; }
                return;
            }
            float g = c.Doing == Doing.Leap ? Rules.PounceGravity : c.Rise > 0f && pad.JumpHeld && c.Doing == Doing.Free ? Rules.HeldGravity : Rules.Gravity;
            c.Rise -= g * dt;
            float over = Overhead(c.At, c.High);
            c.High += c.Rise * dt;
            if (c.High + Rules.Tall > over) { c.High = over - Rules.Tall; c.Rise = Mathf.Min(0f, c.Rise); }
            if (c.Rise > 0f || c.High > ground) return;
            float hit = -c.Rise;
            c.High = ground; c.Rise = 0f; c.Grounded = true;
            if (c.Doing == Doing.Leap)
            {
                Do(c, Doing.Miss);
                Tell(Happening.Miss, c.At, c.High, who);
                c.Thump = Mathf.Max(c.Thump, 1f);
            }
            else if (hit > 2f) { Tell(Happening.Land, c.At, c.High, who, Mathf.InverseLerp(2f, 7f, hit)); c.Thump = Mathf.Max(c.Thump, Rules.LoudLand * Mathf.InverseLerp(1f, 6f, hit)); }
        }

        static float Overhead(Vector2 p, float feet)
        {
            float least = 99f;
            foreach (var b in Garden.Blocks) if (b.Low > feet + 0.05f && b.Low < least && b.Under(p, 0.05f)) least = b.Low;
            return least;
        }

        /// <summary>Two cats and the owner don't stand in one another.</summary>
        void Apart()
        {
            Cat a = Cats[0], b = Cats[1];
            var gap = b.At - a.At;
            float d = gap.magnitude;
            if (d < Rules.Radius * 2f && Mathf.Abs(a.High - b.High) < Rules.Tall)
            {
                var push = (d < 1e-3f ? Vector2.right : gap / d) * (Rules.Radius * 2f - d) * 0.5f;
                a.At -= push; b.At += push;
                Garden.Settle(ref a.At, Rules.Radius, a.High + Rules.StepUp, a.High + Rules.Tall); Garden.Settle(ref b.At, Rules.Radius, b.High + Rules.StepUp, b.High + Rules.Tall);
            }
            foreach (var c in Cats)
            {
                gap = c.At - Owner.At; d = gap.magnitude;
                float r = 0.2f + Rules.Radius;
                if (d >= r || d < 1e-3f || c.High > Owner.High + 1.6f) continue;
                c.At = Owner.At + gap * (r / d);
                Garden.Settle(ref c.At, Rules.Radius, c.High + Rules.StepUp, c.High + Rules.Tall);
            }
        }

        // ------------------------------------------------------------------ the pounce

        /// <summary>How long a pounce lasts on level ground.</summary>
        static float Airtime(float up) => 2f * up / Rules.PounceGravity;

        /// <summary>What a pounce of this strength, that way, would go for: the thing nearest to where it leads. Null: nothing.</summary>
        int Tempting(int who, float yaw, float wind, out Vector2 at, out float high)
        {
            var c = Cats[who];
            float up = Mathf.Lerp(Rules.UpLow, Rules.UpFar, wind), time = Airtime(up), far = time * Mathf.Lerp(Rules.PounceLow, Rules.PounceFar, wind), best = 1f;
            int which = -1;
            at = Vector2.zero; high = 0f;
            for (int i = -1; i < Prey.Length; i++)
            {
                Vector2 p, going; float h;
                if (i < 0)
                {
                    var o = Cats[1 - who];
                    if (o.Safe > 0f || o.Doing == Doing.Stun) continue;
                    p = o.At; going = o.Going; h = o.High;
                }
                else
                {
                    var q = Prey[i];
                    if (!q.Loose || q.State == Life.Fly && q.High > 1.3f) continue;
                    p = q.At; going = q.Going; h = q.High;
                }
                var to = p - c.At;
                float d = to.magnitude;
                if (d > far + 0.8f || h - c.High > 1.25f || h - c.High < -1.5f) continue;
                to = p + going * Mathf.Min(0.35f, time * 0.75f * Mathf.Clamp01(d / far)) - c.At;
                d = to.magnitude;
                float off = Mathf.Abs(Mathf.DeltaAngle(yaw, Garden.Bearing(to))), wide = Mathf.Max(Rules.Assist, Mathf.Atan2(0.28f, d) * Mathf.Rad2Deg);
                if (off > wide) continue;
                float cost = off / wide * 0.55f + Mathf.Abs(d - far * 0.9f) / (far + 0.8f) * 0.5f + (i < 0 ? 0.15f : 0f);
                if (cost >= best) continue;
                best = cost; which = i < 0 ? Cat.Rival : i; at = c.At + to; high = h;
            }
            return which;
        }

        void TakeAim(int who)
        {
            var c = Cats[who];
            c.Aim = -1;
            if (c.Doing != Doing.Wind) { if (c.Doing != Doing.Leap) c.LandAt = c.At; return; }
            Leap(who, c.View, c.Wind, out var going, out float up, out c.Aim);
            c.LandAt = c.At + going * Airtime(up);
        }

        /// <summary>Works out the leap: it bends a little towards what's there, and falls a little shorter or longer for it.</summary>
        void Leap(int who, float yaw, float wind, out Vector2 going, out float up, out int which)
        {
            var c = Cats[who];
            float fast = Mathf.Lerp(Rules.PounceLow, Rules.PounceFar, wind) * (c.Wet > 0f ? 0.88f : 1f);
            up = Mathf.Lerp(Rules.UpLow, Rules.UpFar, wind);
            which = Tempting(who, yaw, wind, out var at, out float high);
            var way = Garden.Heading(yaw);
            if (which >= 0)
            {
                var to = at - c.At;
                float d = to.magnitude;
                if (d > 0.05f) way = to / d;
                float need = high - c.High - 0.12f; // the paws reach a bit above the feet
                if (need > 0.15f) up = Mathf.Clamp(Mathf.Sqrt(2f * Rules.PounceGravity * need), up, 4.9f);
                // For something in the air it should be there at the top of the leap, not at its end.
                float time = need > 0.15f ? up / Rules.PounceGravity : Airtime(up) * 0.92f;
                fast = Mathf.Clamp(d / time, need > 0.15f ? 0.8f : fast * 0.72f, fast * 1.12f);
            }
            going = way * fast;
        }

        void Pounce(int who, Cat c)
        {
            Leap(who, c.View, c.Wind, out var going, out float up, out _);
            Go(who, c, going, up);
        }

        /// <summary>In the middle of a jump: a snatch at whatever is there.</summary>
        void AirPounce(int who, Cat c)
        {
            int which = Tempting(who, c.View, 0.35f, out var at, out float high);
            var way = Garden.Heading(c.View);
            float up = Mathf.Max(c.Rise, 0.9f);
            if (which >= 0) { way = (at - c.At).normalized; if (high > c.High + 0.3f) up = Mathf.Max(up, 1.8f); }
            Go(who, c, way * Mathf.Max(3.6f, Vector2.Dot(c.Going, way)), up);
        }

        void Go(int who, Cat c, Vector2 going, float up)
        {
            Do(c, Doing.Leap);
            c.Going = going; c.Rise = up; c.Grounded = false; c.OffGround = 1f; c.LeapFrom = c.At;
            c.Yaw = Garden.Bearing(going);
            Tell(Happening.Pounce, c.At, c.High, who, c.Wind);
        }

        // ------------------------------------------------------------------ paws and teeth

        /// <summary>What a cat's paws and teeth get hold of.</summary>
        void Paws(int who, float dt)
        {
            Cat c = Cats[who], o = Cats[1 - who];
            if (c.Swat >= 0f)
            {
                c.Swat += dt;
                if (c.Doing == Doing.Stun || c.Swat >= Rules.SwatTime) c.Swat = -1f;
                else if (!c.SwatDone && c.Swat >= Rules.SwatWind) { c.SwatDone = true; Slap(who, c, o); }
            }
            bool out_ = c.Doing == Doing.Leap || c.Doing == Doing.Miss && c.Since < Rules.PawsAfter;
            if (out_)
            {
                var gap = o.At - c.At;
                if (gap.sqrMagnitude < Rules.TackleReach * Rules.TackleReach && Mathf.Abs(o.High - c.High) < 0.4f && Knock(1 - who, c.Going * 0.55f, 2.2f, Rules.TackleStun))
                {
                    Tell(Happening.Tackle, o.At, o.High, who);
                    c.Swats++;
                    c.Going *= -0.25f; c.Rise = 1.6f; c.Grounded = false;
                    Do(c, Doing.Free);
                    return;
                }
            }
            if (c.Carry >= 0) { Hold(c); return; }
            if (out_) for (int i = 0; i < Prey.Length; i++)
            {
                var p = Prey[i];
                if (!p.Loose || !Near(c, p, Rules.Grab[(int)p.Kind])) continue;
                if (p.Kind == Kind.Rat && p.State != Life.Dazed && Bites(c, p)) { Bite(who, c, p); return; }
                Catch(who, c, i);
                return;
            }
            // Something that lies there only has to be picked up.
            if (c.Doing == Doing.Free && c.DropWait <= 0f) for (int i = 0; i < Prey.Length; i++)
                if (Prey[i].State == Life.Dazed && Prey[i].Timer < Rules.Dazed - 0.12f && Near(c, Prey[i], Rules.PickUp)) { Catch(who, c, i); return; }
        }

        static bool Near(Cat c, Prey p, float reach)
        {
            // The paws are a bit in front of the middle.
            var gap = p.At - (c.At + Garden.Heading(c.Yaw) * 0.12f);
            float up = p.High - (c.High + 0.12f);
            return gap.sqrMagnitude + up * up * 0.8f < reach * reach;
        }

        /// <summary>Whether a cat comes at the end with the teeth.</summary>
        static bool Bites(Cat c, Prey p)
        {
            var from = c.Doing == Doing.Leap ? c.LeapFrom : c.At;
            return Mathf.Abs(Mathf.DeltaAngle(p.Yaw, Garden.Bearing(from - p.At))) < Rules.RatFront;
        }

        void Bite(int who, Cat c, Prey p)
        {
            Tell(Happening.Bitten, p.At, p.High, who);
            var away = c.At - p.At;
            Knock(who, (away.sqrMagnitude < 1e-4f ? Vector2.up : away.normalized) * 2.4f, 2.4f, Rules.BiteStun, true);
            p.State = Life.Out; p.Alarm = 1.2f; p.Pause = 0f;
        }

        void Catch(int who, Cat c, int i)
        {
            var p = Prey[i];
            bool stolen = p.State == Life.Dazed && p.By >= 0 && p.By != who;
            bool wasFish = p.Kind == Kind.Fish && p.State != Life.Dazed;
            p.State = Life.Carried; p.By = who; p.Alarm = 1f;
            c.Carry = i;
            if (stolen) c.Stolen++;
            if (c.Doing == Doing.Miss) Do(c, Doing.Free);
            if (wasFish) Tell(Happening.Splash, p.At, 0f, who, 0.5f);
            Tell(stolen ? Happening.Snatched : Happening.Caught, p.At, p.High, who, (int)p.Kind);
            Hold(c);
        }

        void Hold(Cat c)
        {
            var p = Prey[c.Carry];
            p.At = c.At + Garden.Heading(c.Yaw) * 0.26f; p.High = c.High + 0.16f; p.Yaw = c.Yaw + 90f; p.Going = c.Going;
        }

        void Slap(int who, Cat c, Cat o)
        {
            var ahead = Garden.Heading(c.View);
            var gap = o.At - c.At;
            float d = gap.magnitude;
            if (d < Rules.SwatReach && Mathf.Abs(o.High - c.High) < 0.55f && (d < 0.25f || Vector2.Angle(ahead, gap) < Rules.SwatAngle)
                && Garden.Ray(new Vector3(c.At.x, c.High + 0.25f, c.At.y), new Vector3(o.At.x, o.High + 0.25f, o.At.y)) >= 1f
                && Knock(1 - who, (d < 1e-3f ? ahead : gap / d) * Rules.SwatPush, 1.7f, Rules.SwatStun))
            {
                c.Swats++;
                Tell(Happening.SwatHit, o.At, o.High, who);
                return;
            }
            // Fishing: whatever swims just under the edge.
            if (c.Carry >= 0) return;
            var paw = c.At + ahead * 0.35f;
            for (int i = 0; i < Prey.Length; i++)
            {
                var p = Prey[i];
                if (p.Kind != Kind.Fish || p.State != Life.Out && p.State != Life.Flee || c.High > 0.2f || (p.At - paw).sqrMagnitude > Rules.HookReach * Rules.HookReach) continue;
                Catch(who, c, i);
                return;
            }
            if (Garden.InWater(paw)) Tell(Happening.Splash, paw, 0f, who, 0.15f);
        }

        /// <summary>Bowls a cat over. It loses what it carries. False if it can't be.</summary>
        bool Knock(int who, Vector2 push, float up, float time, bool always = false)
        {
            var c = Cats[who];
            if (!always && (c.Safe > 0f || c.Doing == Doing.Stun)) return false;
            if (c.Carry >= 0) Drop(who, push * 0.8f);
            Do(c, Doing.Stun);
            c.StunFor = time; c.Going = push; c.Rise = up; c.Grounded = false; c.OffGround = 1f; c.Swat = -1f; c.Zoom = 0f;
            return true;
        }

        void Drop(int who, Vector2 push)
        {
            var c = Cats[who];
            var p = Prey[c.Carry];
            c.Carry = -1; c.DropWait = Rules.DropWait;
            p.State = Life.Dazed; p.Timer = Rules.Dazed; p.Rise = 2.2f; p.Going = push; p.By = who;
            p.At = c.At; p.High = c.High + 0.15f;
            Tell(Happening.Dropped, p.At, p.High, who, (int)p.Kind);
        }

        /// <summary>A cat with something in its mouth has got to the owner.</summary>
        void Hand(int who)
        {
            var c = Cats[who];
            if (c.Carry < 0 || Over || c.Doing == Doing.Stun || c.Doing == Doing.Leap || Mathf.Abs(c.High - Owner.High) > 0.7f || (Owner.At - c.At).sqrMagnitude > Rules.GiveReach * Rules.GiveReach) return;
            var p = Prey[c.Carry];
            c.Carry = -1;
            c.Gifts += Rules.Worth[(int)p.Kind]; c.Given[(int)p.Kind]++;
            // It's put down at their feet, a little to the side of the ones before.
            var side = c.At - Owner.At;
            float a = Garden.Bearing(side) + Roll(-32f, 32f);
            var at = Owner.At + Garden.Heading(a) * Roll(0.42f, 0.66f);
            Garden.Settle(ref at, 0.05f, Owner.High + 0.17f, Owner.High + 0.3f);
            Gifts[GiftCount++ % GiftsKept] = new Gift { Kind = p.Kind, Who = who, At = at, High = Mathf.Max(0f, Garden.Ground(at, Owner.High, 0.05f)) };
            p.State = Life.Gone; p.Timer = Rules.Back[(int)p.Kind] * Roll(0.8f, 1.4f); p.Alarm = 0f;
            if (c.Grounded) Do(c, Doing.Give);
            c.Safe = Mathf.Max(c.Safe, 0.8f);
            Tell(Happening.Given, at, Owner.High, who, (int)p.Kind);
            Thank(who, p.Kind);
            if (Overtime) End(who);
        }
    }
}
