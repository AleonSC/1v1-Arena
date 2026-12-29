using UnityEngine;

namespace Ships.Sim
{
    /// <summary>
    /// The whole fight, 60 steps a second, without a single scene object. Each ship has one sailor, who is either at the wheel,
    /// at a gun or on the deck with a bucket. Holes stay open: bailing only buys time.
    /// </summary>
    public sealed class ShipSim
    {
        public const int Kept = 16, MostBalls = 8;

        /// <summary>Counts from the start of the round's picture, so the sea also moves while people read. Clock: seconds left to play.</summary>
        public float Time { get; private set; }
        public float Clock { get; private set; } = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome { get; private set; }
        public readonly Ship[] Ships = { new Ship(), new Ship() };
        public readonly Ball[] Balls = new Ball[MostBalls];
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount { get; private set; }

        /// <summary>0 in fair weather, 1 once the squall is on top of them.</summary>
        public float Squall => SquallOf(Clock);
        public static float SquallOf(float clock) => Mathf.Clamp01((Rules.Seconds - clock - Rules.SquallAt) / Rules.SquallRise);
        public float Swell => Sea.Swell(Squall);

        readonly System.Random dice;
        int shots;
        bool squallTold;

        public ShipSim(int seed)
        {
            dice = new System.Random(seed);
            Time = (float)dice.NextDouble() * 60f;
            for (int i = 0; i < MostBalls; i++) Balls[i] = new Ball();
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Ships[i].At = new Vector2(44f * side, -48f);
                Ships[i].Yaw = -10f * side;
                Ships[i].Speed = Rules.TopSpeed * 0.4f;
            }
        }

        float Chance() => (float)dice.NextDouble();
        public Berth Lie(int who) => Ships[who].Lie(Time, Swell);

        void Tell(Happening kind, int who, Vector3 at, Vector3 way = default, int what = 0) =>
            Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way };

        /// <summary>Before the start: only the sea moves.</summary>
        public void Idle(float dt) => Time += dt;

        public void Step(Pad one, Pad two, float dt)
        {
            Time += dt;
            if (Outcome == 0) Clock = Mathf.Max(0f, Clock - dt);
            if (!squallTold && Squall > 0f) { squallTold = true; Tell(Happening.Squall, 0, Vector3.zero); }

            for (int i = 0; i < 2; i++)
            {
                Sail(Ships[i], dt);
                Work(i, i == 0 ? one : two, dt);
            }
            Collide();
            foreach (var b in Balls) if (b.Flying) Fly(b, dt);
            for (int i = 0; i < 2; i++) Leak(i, dt);
            Judge();
        }

        // ---------------------------------------------------------------- the ship

        void Sail(Ship s, float dt)
        {
            s.Sail = Mathf.MoveTowards(s.Sail, s.SailWant, dt / Rules.SailTime);
            float full = Mathf.Min(1f, s.Flood), drag = (1f - Rules.FloodDrag * full) * (1f - Rules.RipDrag * s.RipCount);
            float top = s.Afloat ? Rules.TopSpeed * s.Sail * drag : 0f;
            s.Speed = Mathf.Lerp(s.Speed, top, 1f - Mathf.Exp(-dt / (s.Speed > top ? Rules.PickUp * 1.3f : Rules.PickUp)));

            float way = Mathf.Clamp01(s.Speed / Rules.TopSpeed);
            float spin = s.Rudder * Rules.TurnRate * Mathf.Lerp(Rules.TurnAtRest, 1f, Mathf.Sqrt(way)) * (1f - 0.35f * full);
            s.Spin = Mathf.Lerp(s.Spin, s.Afloat ? spin : 0f, 1f - Mathf.Exp(-Rules.TurnQuickness * dt));
            s.Yaw = Geo.Wrap(s.Yaw + s.Spin * dt);
            s.Heel = Mathf.Lerp(s.Heel, -s.Spin * way * 0.3f, 1f - Mathf.Exp(-1.6f * dt));

            s.Push *= Mathf.Exp(-0.9f * dt);
            float out_ = s.At.magnitude;
            if (out_ > Rules.Rim) s.Push -= s.At / out_ * ((out_ - Rules.Rim) * Rules.RimPull * dt);
            s.At += s.Going2 * dt;
            s.RamWait -= dt;
            foreach (var g in s.Guns) g.Kick = Mathf.MoveTowards(g.Kick, 0f, dt / 0.9f);
        }

        static readonly float[] ribs = { -5f, -1.7f, 1.6f, 4.7f };
        static readonly float[] girth = { 1.95f, 2.4f, 2.3f, 1.5f };

        /// <summary>Ships are four circles in a row to each other and to the rocks.</summary>
        void Collide()
        {
            for (int i = 0; i < 2; i++)
            {
                var s = Ships[i];
                if (!s.Afloat) continue;
                for (int k = 0; k < ribs.Length; k++)
                    foreach (var r in Sea.Rocks)
                    {
                        var rib = s.At + s.Ahead * ribs[k];
                        var off = rib - r.At;
                        float d = off.magnitude, deep = r.Radius + girth[k] - d;
                        if (deep <= 0f) continue;
                        var n = off / Mathf.Max(d, 0.01f);
                        float hard = -Vector2.Dot(s.Going2, n);
                        s.At += n * deep;
                        if (hard <= 0f) continue;
                        s.Push += n * (hard * 0.9f);
                        s.Speed *= 1f - 0.75f * Mathf.Clamp01(hard / 4f);
                        s.Yaw += Mathf.Sign(Cross(s.Ahead, n)) * Mathf.Min(hard, 5f) * 0.9f;
                        if (hard < Rules.RamSpeed || s.RamWait > 0f) continue;
                        s.RamWait = Rules.RamAgain;
                        Smash(i, new Vector2(rib.x, rib.y) - n * girth[k], Happening.Aground);
                    }
            }
            Ship a = Ships[0], b = Ships[1];
            if (!a.Afloat || !b.Afloat || (a.At - b.At).sqrMagnitude > 260f) return;
            for (int k = 0; k < ribs.Length; k++)
                for (int m = 0; m < ribs.Length; m++)
                {
                    Vector2 pa = a.At + a.Ahead * ribs[k], pb = b.At + b.Ahead * ribs[m], off = pa - pb;
                    float d = off.magnitude, deep = girth[k] + girth[m] - d;
                    if (deep <= 0f) continue;
                    var n = off / Mathf.Max(d, 0.01f);
                    float hard = -Vector2.Dot(a.Going2 - b.Going2, n);
                    a.At += n * (deep * 0.5f); b.At -= n * (deep * 0.5f);
                    if (hard <= 0f) continue;
                    a.Push += n * (hard * 0.5f); b.Push -= n * (hard * 0.5f);
                    a.Speed *= 1f - 0.5f * Mathf.Clamp01(hard / 5f); b.Speed *= 1f - 0.5f * Mathf.Clamp01(hard / 5f);
                    if (hard < Rules.RamSpeed || a.RamWait > 0f || b.RamWait > 0f) continue;
                    a.RamWait = b.RamWait = Rules.RamAgain;
                    // The bow is the strongest part: whoever is hit with it comes off worse.
                    var at = pb + n * girth[m];
                    bool bowA = k == ribs.Length - 1, bowB = m == ribs.Length - 1;
                    if (!bowA || bowB) Smash(0, at, Happening.Rammed);
                    if (!bowB || bowA) Smash(1, at, Happening.Rammed);
                }
        }

        static float Cross(Vector2 a, Vector2 b) => a.y * b.x - a.x * b.y; // positive: b is to starboard of a

        /// <summary>The side is stove in at a spot of the sea.</summary>
        void Smash(int who, Vector2 at, Happening how)
        {
            var s = Ships[who];
            var lie = Lie(who);
            var p = lie.In(new Vector3(at.x, lie.At.y, at.y));
            float z = Mathf.Clamp(p.z, Hull.Stern + 0.6f, 5.6f);
            Tell(how, who, lie.Out(new Vector3(p.x, 0.4f, z)), default);
            Holed(who, new Vector3(p.x, 0.15f + 0.3f * Chance(), z), 1f);
        }

        // ---------------------------------------------------------------- the sailor

        void Work(int who, Pad pad, float dt)
        {
            var s = Ships[who];
            if (Outcome != 0) pad = default;
            bool use = pad.Use && !s.UseWas, fire = pad.Fire && !s.FireWas, swap = pad.Swap && !s.SwapWas;
            s.UseWas = pad.Use; s.FireWas = pad.Fire; s.SwapWas = pad.Swap;
            s.Toss = Mathf.Max(0f, s.Toss - dt);

            s.LookYaw = Geo.Wrap(s.LookYaw + pad.Look.x);
            s.LookPitch = Mathf.Clamp(s.LookPitch + pad.Look.y, -Rules.LookDown, Rules.LookUp);
            if (s.Floored > 0f)
            {
                s.Floored = Mathf.Max(0f, s.Floored - dt);
                s.Going = Vector2.zero;
                return;
            }

            if (swap)
            {
                var to = s.GunsNext ? GunFor(s, Ships[1 - who]) : Post.Wheel;
                LetGo(who, s);
                s.Bound = to;
                s.Turning = true;
                s.Dip = 0f;
                Hull.Route(s.Spot, Hull.Stand(to), s.Route);
            }
            if (use)
            {
                var near = Hull.Near(s.Spot);
                if (s.Bound != Post.Deck) s.Bound = Post.Deck; // stops where they are
                else if (s.Post != Post.Deck) LetGo(who, s);
                else if (near != Post.Deck && s.Dip <= 0f) TakeHold(who, s, near);
            }

            if (s.Bound != Post.Deck) Run(who, s, dt);
            else if (s.Post == Post.Deck) OnDeck(who, s, pad, dt);
            else
            {
                s.Going = Vector2.zero;
                s.Dip = 0f;
                s.Spot = Vector2.MoveTowards(s.Spot, Hull.Stand(s.Post), 4.5f * dt);
                if (s.Post == Post.Wheel) Steer(s, pad.Move, dt);
                else AtGun(who, s, fire, dt);
            }
        }

        void LetGo(int who, Ship s)
        {
            if (s.Post == Post.Deck) return;
            s.Post = Post.Deck;
            Tell(Happening.LetGo, who, Lie(who).Out(s.Eye));
        }

        void TakeHold(int who, Ship s, Post what)
        {
            s.Post = s.Last = what;
            s.Bound = Post.Deck;
            s.Detent = s.Heaved = s.Rest = 0f;
            Tell(Happening.Took, who, Lie(who).Out(s.Eye), default, (int)what);
        }

        /// <summary>
        /// The gun to run to: on the side the other ship will be on by the time they stand there, and the one that is loaded
        /// furthest. If they're equal, the nearer one.
        /// </summary>
        public static Post GunFor(Ship me, Ship foe)
        {
            const float soon = 1.5f;
            var to = foe.At + foe.Going2 * soon - me.At - me.Going2 * soon;
            int aft = Geo.Wrap(Geo.YawOf(to) - me.Yaw - me.Spin * soon) < 0f ? 0 : 2;
            return Hull.GunPost(me.Guns[aft + 1].Load > me.Guns[aft].Load ? aft + 1 : aft);
        }

        /// <summary>From the wheel to a gun or back, all by themselves. Nobody steers, shoots or bails meanwhile.</summary>
        void Run(int who, Ship s, float dt)
        {
            const float corner = 0.35f, reach = 0.5f;
            while (s.Route.Count > 1 && (s.Route[0] - s.Spot).magnitude < corner) s.Route.RemoveAt(0);
            float wading = Mathf.Clamp01(s.Wading / Hull.FullDepth);
            Move(s, (s.Route[0] - s.Spot).normalized * (Rules.Run * (1f - Rules.WadeSlow * wading)), Rules.RunQuickness, dt);

            // They turn to the bow, or to the other ship as far as the gun can. Once they've done that, they look where they like.
            if (s.Turning)
            {
                float want = 0f;
                if (Hull.IsGun(s.Bound))
                {
                    float abeam = Hull.Abeam(s.Bound - Post.PortAft);
                    want = abeam + Mathf.Clamp(Geo.Wrap(Geo.YawOf(Ships[1 - who].At - s.At) - s.Yaw - abeam), -Rules.GunSwing, Rules.GunSwing);
                }
                float off = Geo.Wrap(want - s.LookYaw), turn = Rules.RunTurn * dt;
                s.LookYaw = Geo.Wrap(s.LookYaw + Mathf.Clamp(off, -turn, turn));
                s.Turning = Mathf.Abs(off) > turn;
            }
            if (s.Route.Count == 1 && (s.Route[0] - s.Spot).magnitude < reach) TakeHold(who, s, s.Bound);
        }

        static void Steer(Ship s, Vector2 move, float dt)
        {
            s.Detent -= dt;
            if (Mathf.Abs(move.x) > 0.25f && s.Detent <= 0f)
            {
                float was = s.Rudder;
                s.Rudder = Mathf.Clamp(was + move.x * dt / Rules.WheelTime, -1f, 1f);
                // The wheel catches for a moment when it's straight, so that going straight takes no counting.
                if (was != 0f && s.Rudder * was <= 0f) { s.Rudder = 0f; s.Detent = Rules.Detent; }
            }
            if (Mathf.Abs(move.y) > 0.25f) s.SailWant = Mathf.Clamp01(s.SailWant + Mathf.Sign(move.y) * dt / Rules.SailTime);
        }

        void AtGun(int who, Ship s, bool fire, float dt)
        {
            int n = s.Post - Post.PortAft;
            var g = s.Guns[n];
            // Whoever stands at a gun looks along it. Turning to it takes a moment; after that, it follows the eye.
            float abeam = Hull.Abeam(n), off = Geo.Wrap(s.LookYaw - abeam), held = Mathf.Clamp(off, -Rules.GunSwing, Rules.GunSwing);
            s.LookYaw = Geo.Wrap(abeam + (off == held ? held : Mathf.MoveTowards(off, held, 420f * dt)));
            s.LookPitch = Mathf.MoveTowards(s.LookPitch, Mathf.Clamp(s.LookPitch, -Rules.GunDown, Rules.GunUp), 200f * dt);
            g.Swing = Mathf.MoveTowards(g.Swing, held, 170f * dt);
            g.Up = Mathf.MoveTowards(g.Up, Mathf.Clamp(s.LookPitch, -Rules.GunDown, Rules.GunUp), 90f * dt);

            s.Rest = Mathf.Max(0f, s.Rest - dt);
            if (g.Ready)
            {
                if (fire && s.Rest <= 0f) Shoot(who, s, n, g);
                return;
            }
            // It loads by itself, and quicker for whoever keeps clicking.
            if (fire) { s.Heaved = Mathf.Min(Rules.HeaveAhead, s.Heaved + Rules.Heave); s.Rest = Rules.HeaveRest; }
            if (g.Kick <= 0f)
            {
                float more = Mathf.Min(s.Heaved, Rules.HeaveRate * dt);
                s.Heaved -= more;
                g.Load = Mathf.Min(1f, g.Load + dt / Rules.ReloadTime + more);
                if (g.Ready) Tell(Happening.Loaded, who, Lie(who).Out(Hull.Guns[n]), default, n);
            }
        }

        /// <summary>Where a gun's shot starts, and which way it goes. A gun holds its aim against the horizon while the ship rolls.</summary>
        public static void Bore(Ship s, int n, Berth lie, out Vector3 muzzle, out Vector3 way)
        {
            way = Geo.Way(s.Yaw + Hull.Abeam(n) + s.Guns[n].Swing, s.Guns[n].Up);
            muzzle = lie.Out(Hull.GunAt(n, s.Guns[n].Swing)) + way * Hull.Muzzle;
        }

        void Shoot(int who, Ship s, int n, Gun g)
        {
            Bore(s, n, Lie(who), out var from, out var way);
            Ball b = Balls[0];
            foreach (var o in Balls) if (!o.Flying) { b = o; break; }
            b.Flying = true; b.Who = who; b.At = from; b.Going = way * Rules.ShotSpeed; b.Number = ++shots;
            g.Load = 0f; g.Kick = 1f; s.Heaved = 0f;
            s.Heel += n < 2 ? 1.6f : -1.6f;
            Tell(Happening.Shot, who, from, way, n);
        }

        void OnDeck(int who, Ship s, Pad pad, float dt)
        {
            float wading = Mathf.Clamp01(s.Wading / Hull.FullDepth), pace = Rules.Walk * (1f - Rules.WadeSlow * wading);
            if (s.Dip > 0f) pace *= Rules.DipSlow;
            var ahead = Geo.Heading(s.LookYaw);
            Move(s, (new Vector2(ahead.y, -ahead.x) * pad.Move.x + ahead * pad.Move.y) * pace, Rules.Quickness, dt);

            // The bucket: hold to fill it, let go to throw.
            if (s.Toss > 0f) return;
            if (pad.Fire && s.Wading > 0.01f && s.Afloat)
            {
                if (s.Dip <= 0f) Tell(Happening.Scoop, who, Lie(who).Out(new Vector3(s.Spot.x, 0.2f, s.Spot.y)));
                s.Dip = Mathf.Min(1f, s.Dip + dt / Rules.DipTime);
            }
            else if (s.Dip > 0f && (!pad.Fire || s.Dip >= 1f))
            {
                float full = Mathf.Min(s.Dip * Rules.Bucket, s.Flood);
                s.Flood -= full;
                s.Toss = Rules.TossTime;
                Tell(Happening.Thrown, who, Lie(who).Out(s.Eye), Lie(who).OutWay(new Vector3(s.Spot.x >= 0f ? 1f : -1f, 0.4f, 0f)), Mathf.RoundToInt(s.Dip * 100f));
                s.Dip = 0f;
            }
        }

        /// <summary>Over the deck, sliding along whatever is in the way.</summary>
        static void Move(Ship s, Vector2 want, float quickness, float dt)
        {
            s.Going = Vector2.Lerp(s.Going, want, 1f - Mathf.Exp(-quickness * dt));
            var step = s.Going * dt;
            if (Hull.Room(s.Spot + step)) s.Spot += step;
            else if (Hull.Room(s.Spot + new Vector2(step.x, 0f))) { s.Spot.x += step.x; s.Going.y = 0f; }
            else if (Hull.Room(s.Spot + new Vector2(0f, step.y))) { s.Spot.y += step.y; s.Going.x = 0f; }
            else s.Going = Vector2.zero;
            s.Stride += Mathf.Min(s.Going.magnitude, Rules.Walk * 1.6f) * dt * 3.4f; // running takes longer steps
        }

        // ---------------------------------------------------------------- shots

        void Fly(Ball b, float dt)
        {
            const float bit = 0.2f;
            var going = b.Going;
            going.y -= Rules.Gravity * dt * 0.5f;
            Vector3 from = b.At, to = from + going * dt;
            b.Going.y -= Rules.Gravity * dt;
            var foe = Ships[1 - b.Who];
            bool close = (Geo.Flat(from) - foe.At).sqrMagnitude < 160f;
            var lie = close ? Lie(1 - b.Who) : default;
            int bits = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / bit));
            var last = close ? lie.In(from) : default;
            for (int i = 1; i <= bits; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)bits);
                if (close && foe.Sinking < 1.2f)
                {
                    var q = lie.In(p);
                    if (Hull.Solid(q)) { Strike(b, 1 - b.Who, lie, q); return; }
                    Rip(foe, 1 - b.Who, lie, last, q);
                    if (foe.Floored <= 0f && (q - foe.Eye - new Vector3(0f, -0.5f, 0f)).sqrMagnitude < 0.55f * 0.55f) Floor(1 - b.Who);
                    last = q;
                }
                if (Sea.InRock(p)) { b.Flying = false; Tell(Happening.OnRock, b.Who, p, b.Going.normalized); return; }
                if (p.y < Sea.Height(Geo.Flat(p), Time, Swell)) { b.Flying = false; Tell(Happening.Splash, b.Who, p, b.Going.normalized); return; }
            }
            b.At = to;
            if (to.sqrMagnitude > 400f * 400f) b.Flying = false;
        }

        void Strike(Ball b, int who, Berth lie, Vector3 q)
        {
            b.Flying = false;
            Holed(who, q, 1f);
            var foe = Ships[who];
            if (foe.Floored <= 0f && (new Vector3(foe.Spot.x, Hull.Floor(foe.Spot) + 0.8f, foe.Spot.y) - q).magnitude < Rules.FlooredBy) Floor(who);
        }

        void Floor(int who)
        {
            var s = Ships[who];
            if (!s.Afloat) return;
            s.Floored = Rules.FlooredTime;
            s.Post = s.Bound = Post.Deck;
            s.Dip = 0f;
            Tell(Happening.Floored, who, Lie(who).Out(s.Eye));
        }

        /// <summary>A ball through the sail goes on, but the ship sails slower for it.</summary>
        void Rip(Ship foe, int who, Berth lie, Vector3 a, Vector3 b)
        {
            float za = a.z - Hull.MastZ, zb = b.z - Hull.MastZ;
            if (za * zb > 0f || za == zb || foe.RipCount >= Rules.MostRips) return;
            var p = Vector3.Lerp(a, b, za / (za - zb));
            float foot = Mathf.Lerp(Hull.SailHead - 0.6f, Hull.SailFoot, foe.Sail);
            if (Mathf.Abs(p.x) > Hull.SailHalf || p.y < foot || p.y > Hull.SailHead) return;
            foe.Rips[foe.RipCount++] = new Vector2(p.x, p.y);
            Tell(Happening.Ripped, who, lie.Out(p));
        }

        /// <summary>A hole where the ship was hit. Hitting the same spot again makes it bigger.</summary>
        void Holed(int who, Vector3 q, float size)
        {
            var s = Ships[who];
            if (!s.Afloat || Outcome != 0) return;
            var h = new Hole { Z = Mathf.Clamp(q.z, Hull.Stern, 6.2f), Y = Mathf.Clamp(q.y, -0.35f, Hull.Rail(q.z) - 0.28f), Size = size };
            float half = Hull.Half(h.Z, h.Y);
            bool astern = q.z < Hull.Stern + 0.3f && Mathf.Abs(q.x) < half * 0.85f;
            h.Side = astern ? 0f : q.x >= 0f ? 1f : -1f;
            h.X = astern ? q.x : h.Side * half;
            if (astern) h.Z = Hull.Stern;

            int same = -1;
            float near = s.HoleCount >= Rules.MostHoles ? 99f : Rules.Widen;
            for (int i = 0; i < s.HoleCount; i++)
            {
                var o = s.Holes[i];
                float d = new Vector3(o.X - h.X, o.Y - h.Y, o.Z - h.Z).magnitude;
                if (d < near) { near = d; same = i; }
            }
            if (same >= 0) s.Holes[same].Size = Mathf.Min(3f, s.Holes[same].Size + size * 0.9f);
            else s.Holes[same = s.HoleCount++] = h;
            var lie = Lie(who);
            var at = s.Holes[same];
            Tell(Happening.Holed, who, lie.Out(new Vector3(at.X, at.Y, at.Z)), lie.OutWay(at.Side == 0f ? new Vector3(0f, 0f, -1f) : new Vector3(at.Side, 0f, 0f)), same);
        }

        // ---------------------------------------------------------------- water

        void Leak(int who, float dt)
        {
            var s = Ships[who];
            if (!s.Afloat) { s.Sinking += dt; return; }
            var lie = Lie(who);
            float squall = Squall, all = Rules.SquallSlop * squall;
            for (int i = 0; i < s.HoleCount; i++)
            {
                var h = s.Holes[i];
                var p = lie.Out(new Vector3(h.X, h.Y, h.Z));
                float under = Sea.Height(Geo.Flat(p), Time, Swell) - p.y;
                float wet = Mathf.Clamp(Mathf.Lerp(Rules.LeakDry, 1f, under / Rules.LeakDepth + 0.45f), Rules.LeakDry, 1f);
                s.Holes[i].Flow = Mathf.Lerp(h.Flow, wet * h.Size, 1f - Mathf.Exp(-3f * dt));
                all += Rules.Leak * wet * h.Size * (1f + Rules.SquallLeak * squall);
            }
            s.Flood = Mathf.Clamp01(s.Flood + all * dt);
        }

        void Judge()
        {
            if (Outcome != 0) return;
            bool one = Ships[0].Flood >= 1f, two = Ships[1].Flood >= 1f;
            if (one || two) Outcome = one && two ? 3 : one ? 2 : 1;
            else if (Clock <= 0f)
            {
                float d = Ships[0].Flood - Ships[1].Flood;
                Outcome = Mathf.Abs(d) < 0.005f ? 3 : d > 0f ? 2 : 1;
            }
            for (int i = 0; i < 2; i++)
            {
                if (Ships[i].Flood < 1f || !Ships[i].Afloat) continue;
                Ships[i].Sinking = 0.001f;
                Ships[i].Post = Ships[i].Bound = Post.Deck;
                Tell(Happening.Sunk, i, Lie(i).At);
            }
        }
    }
}
