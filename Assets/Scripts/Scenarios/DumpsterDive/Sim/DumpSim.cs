using System;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>
    /// The rules of the pit, 60 steps a second. Two divers wade about in a heap of loose rubbish (see Heap), hold on to things and
    /// to each other, and feed bananas to the incinerator.
    /// </summary>
    public sealed class DumpSim
    {
        public const int Kept = 24;

        public readonly Pit Pit;
        public readonly Heap Heap;
        public readonly Diver[] Divers = { new Diver(), new Diver() };
        public readonly int Seed;

        /// <summary>Counts from before the start. Clock: seconds left.</summary>
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        /// <summary>Since the button was pressed, or 0 if nothing burns. By: who pressed it.</summary>
        public float Fire;
        public int FireBy;
        /// <summary>The bananas are things 0 to 4. Who has burnt each: 0, 1, or -1.</summary>
        public readonly int[] BurntBy = { -1, -1, -1, -1, -1 };
        /// <summary>Somebody has had it in hand, so everybody knows where it is.</summary>
        public readonly bool[] Known = new bool[Rules.Bananas];

        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        int fed;
        bool lastMinute;
        Dice dice;

        public DumpSim(Pit pit, Piles piles, int seed)
        {
            Pit = pit; Seed = seed;
            dice = new Dice(seed + 77);
            Heap = new Heap(pit);
            Heap.Fill(piles.Deal(seed));
            Heap.Knock = (i, hard) => { if (hard > 2.2f || Heap.Things[i].Kind == Kind.Duck) Tell(Happening.Landed, Mathf.Max(0, Heap.Things[i].From), (int)Heap.Things[i].Kind, Heap.Things[i].At, Vector3.down * hard); };
            for (int i = 0; i < 2; i++)
            {
                var d = Divers[i];
                d.At = Pit.Lip(i);
                d.Yaw = Geo.YawOf(Pit.Landing(i) - d.At);
                d.Pitch = -14f;
                d.Tossed = true;
            }
        }

        public Diver Foe(int who) => Divers[1 - who];
        Junk InHand(Diver d) => Junk.Of(Heap.Things[d.Item].Kind);

        void Tell(Happening kind, int who, int what, Vector3 at, Vector3 way = default) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way };

        /// <summary>Before the start: both stand on the edge, looking down.</summary>
        public void Idle(float dt) => Time += dt;

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            if (Outcome == 0) Clock -= dt;
            if (!lastMinute && Clock <= Rules.Hints) { lastMinute = true; Tell(Happening.LastMinute, 0, 0, Vector3.zero); }
            Move(0, a, dt); Move(1, b, dt);
            Apart();
            Act(0, a, dt); Act(1, b, dt);
            Clutch(0, a, b, dt); Clutch(1, b, a, dt);
            for (int i = 0; i < 2; i++) Carry(i, dt);
            Heap.Step(dt);
            Strikes();
            Furnace(dt);
            if (Outcome == 0 && Clock <= 0f) TimeUp();
        }

        void TimeUp()
        {
            Clock = 0f;
            int a = Divers[0].Score, b = Divers[1].Score;
            if (a == b) { a = HasBanana(0) ? 1 : 0; b = HasBanana(1) ? 1 : 0; }
            Outcome = a == b ? 3 : a > b ? 1 : 2;
        }

        public bool HasBanana(int who) => Divers[who].Item >= 0 && Heap.Things[Divers[who].Item].Kind == Kind.Banana;

        // ---------------------------------------------------------------- getting about

        void Move(int who, Pad pad, float dt)
        {
            var d = Divers[who];
            var foe = Foe(who);
            if (Outcome == 0)
            {
                d.Yaw = Geo.Wrap(d.Yaw + pad.Look.x);
                d.Pitch = Mathf.Clamp(d.Pitch + pad.Look.y, -Rules.LookDown, Rules.LookUp);
            }
            d.SincePunch += dt; d.SinceReach += dt; d.SinceThrow += dt;
            d.NoHold -= dt; d.PunchWait -= dt; d.Safe -= dt;
            d.Stumble = Mathf.Max(0f, d.Stumble - dt);
            d.Calm += dt;
            if (d.Calm > Rules.BalanceWait && d.Down <= 0f) d.Balance = Mathf.Min(1f, d.Balance + Rules.BalanceBack * dt);
            d.ItemGrip = Mathf.Min(1f, d.ItemGrip + Rules.GripBack * dt);
            if (d.Down > 0f && (d.Down -= dt) <= 0f)
            {
                d.Down = 0f; d.Balance = 1f; d.Safe = Rules.SafeTime;
                Tell(Happening.UpAgain, who, 0, d.At);
            }

            if (d.Tossed) { Fly(who, dt); return; }

            float ground = Pit.Ground(d.At.x, d.At.z, out var normal), top = Heap.Top(d.At, 0.16f, d.At.y + 1f);
            float stand = Mathf.Max(ground, Mathf.Min(top - Rules.Sink, ground + 1.1f));

            // Which way, and how fast.
            var want = Vector3.zero;
            if (d.Down <= 0f)
            {
                var m = Vector2.ClampMagnitude(pad.Move, 1f);
                float speed = Rules.Walk;
                if (pad.Run && m.y > 0.4f && !d.Holding && !foe.Holding && d.Wind <= 0f) speed = Rules.Run;
                if (m.y < 0f) m.y *= Rules.Back;
                want = (Geo.Right(d.Yaw) * m.x + Geo.Ahead(d.Yaw) * m.y) * speed;
                want /= 1f + d.Load * Rules.LoadSlow;
                if (d.Item >= 0) want /= 1f + InHand(d).Mass * Rules.WeightSlow;
                if (want.sqrMagnitude > 0.01f)
                {
                    float up = -(normal.x * want.x + normal.z * want.z) / (normal.y * want.magnitude);
                    want /= 1f + Rules.UphillSlow * Mathf.Max(0f, up);
                }
                if (d.Stumble > 0f) want *= Rules.StumbleSlow;
                if (d.Wind > 0f) want *= 0.8f;
                if (foe.Holding) want *= Rules.HeldSlow;
                if (d.Holding) want *= Rules.HolderSlow;
            }
            float quick = 1f - Mathf.Exp(-(d.Down > 0f ? 3f : d.Grounded ? Rules.Quickness : Rules.AirQuickness) * dt);
            d.Going.x = Mathf.Lerp(d.Going.x, want.x, quick);
            d.Going.z = Mathf.Lerp(d.Going.z, want.z, quick);

            // Ground that rises too steeply ahead stops them; they slide along it.
            for (int turn = 0; turn < 2; turn++)
            {
                var flat = Geo.Flat(d.Going);
                float fast = flat.magnitude;
                if (fast < 0.02f) break;
                var ahead = d.At + flat / fast * (Rules.Body * 0.9f) + flat * dt;
                if (Pit.Ground(ahead) < d.At.y + Rules.StepUp) break;
                Pit.Ground(ahead.x, ahead.z, out var face);
                var side = Geo.Flat(face);
                if (side.sqrMagnitude < 1e-4f) { d.Going.x = d.Going.z = 0f; break; }
                side.Normalize();
                float into = Vector3.Dot(flat, side);
                if (into < 0f) flat -= side * into; else flat = Vector3.zero;
                if (turn == 1) flat *= 0f;
                d.Going.x = flat.x; d.Going.z = flat.z;
            }

            var before = d.At;
            d.At.x += d.Going.x * dt; d.At.z += d.Going.z * dt;
            Bounds(d);

            // Up and down.
            if (d.Grounded)
            {
                d.Going.y = 0f;
                if (pad.Jump && !d.JumpWas && d.Down <= 0f && !foe.Holding && !d.Holding)
                {
                    d.Grounded = false;
                    d.Going.y = Rules.JumpSpeed / (1f + (d.Item >= 0 ? InHand(d).Mass * 0.03f : 0f));
                    Tell(Happening.Jumped, who, 0, d.At);
                }
                else if (stand < d.At.y - 0.55f) d.Grounded = false;
                else d.At.y = Mathf.Lerp(d.At.y, stand, 1f - Mathf.Exp(-(stand > d.At.y ? 9f : 13f) * dt));
                d.At.y = Mathf.Max(d.At.y, ground - 0.02f);
            }
            else
            {
                d.Going.y -= Rules.Gravity * dt;
                d.At.y += d.Going.y * dt;
                if (d.At.y <= stand && d.Going.y <= 0f)
                {
                    d.At.y = stand;
                    if (d.Going.y < -5.5f) Tell(Happening.Splashed, who, 0, d.At, d.Going);
                    d.Grounded = true; d.Going.y = 0f;
                }
            }
            d.JumpWas = pad.Jump;
            if (d.Grounded) d.Stride += Geo.FlatGap(before, d.At);
            Wade(who, dt);
        }

        void Fly(int who, float dt)
        {
            var d = Divers[who];
            if (d.Going == Vector3.zero)
            {
                // Over the edge: whatever speed ends up at the landing.
                var to = Pit.Landing(who);
                to.y = Pit.Ground(to) + 0.3f;
                const float time = 1.45f;
                d.Going = (to - d.At) / time + Vector3.up * (Rules.Gravity * time * 0.5f);
            }
            d.Going.y -= Rules.Gravity * dt;
            d.At += d.Going * dt;
            float floor = Mathf.Max(Pit.Ground(d.At), Heap.Top(d.At, 0.2f, d.At.y + 1f) - Rules.Sink);
            if (d.At.y > floor || Pit.Inside(d.At.x, d.At.z, out _) < 0.4f) return;
            d.At.y = floor;
            Tell(Happening.Splashed, who, 1, d.At, d.Going);
            Burst(d.At, 1.5f, 3.2f, -1);
            d.Tossed = false; d.Grounded = true;
            d.Going = Geo.Flat(d.Going) * 0.25f;
            d.Stumble = 0.7f;
        }

        void Bounds(Diver d)
        {
            float inside = Pit.Inside(d.At.x, d.At.z, out var away);
            if (inside < Rules.Body + 0.05f) d.At += away * (Rules.Body + 0.05f - inside);
            if (d.At.z < 12.5f) return;
            foreach (var b in Pit.Blocks)
            {
                if (b.High.y < d.At.y + 0.3f || b.Low.y > d.At.y + 1.6f) continue;
                float x = Mathf.Clamp(d.At.x, b.Low.x, b.High.x), z = Mathf.Clamp(d.At.z, b.Low.z, b.High.z), dx = d.At.x - x, dz = d.At.z - z, m = dx * dx + dz * dz;
                if (m >= Rules.Body * Rules.Body) continue;
                if (m < 1e-6f) { d.At.z = b.Low.z - Rules.Body; continue; }
                m = Mathf.Sqrt(m);
                d.At.x = x + dx / m * Rules.Body; d.At.z = z + dz / m * Rules.Body;
            }
        }

        /// <summary>Legs plough through the rubbish: it goes aside, and holds them up the more of it there is.</summary>
        void Wade(int who, float dt)
        {
            var d = Divers[who];
            float load = 0f, speed = Geo.Flat(d.Going).magnitude;
            Vector3 low = d.At + Vector3.up * 0.38f, high = d.At + Vector3.up * (d.Down > 0f ? 0.5f : 1.45f);
            var w = Heap.Near(d.At, 1.1f);
            for (int i = w.Next(); i >= 0; i = w.Next())
            {
                ref var t = ref Heap.Things[i];
                if (t.Hand >= 0 || t.Gone) continue;
                var j = Junk.Of(t.Kind);
                if (t.At.y - j.Size > high.y + 0.4f || Geo.FlatGap(t.At, d.At) > Rules.Body + j.Size) continue;
                float deepest = 0f;
                var way = Vector3.zero;
                for (int k = 0; k < j.Balls.Length; k++)
                {
                    var p = Heap.Ball(i, k);
                    var off = p - Geo.On(low, high, p);
                    float deep = Rules.Body - 0.04f + j.Balls[k].w - off.magnitude;
                    if (deep > deepest) { deepest = deep; way = off; }
                }
                if (deepest <= 0f) continue;
                load += Mathf.Min(deepest, 0.2f) * 5f * Mathf.Min(j.Mass, 9f);
                if (speed < 0.25f && deepest < 0.12f) continue; // standing still, it just leans on them
                if (d.Down <= 0f && speed > 2.6f && t.Kind == Kind.Peel && t.At.y < d.At.y + 0.4f && d.Safe <= 0f) { Slip(who); Heap.Wake(i); t.Going = Geo.Flat(d.Going) * 1.2f + Vector3.up * 2f; return; }
                way.y = Mathf.Max(way.y, 0.15f * way.magnitude);
                way = way.sqrMagnitude < 1e-6f ? Vector3.up : way.normalized;
                if (!t.Awake) { Heap.Rouse(i); Heap.Wake(i); }
                float share = 1f / (1f + j.Heft * 0.16f), push = Mathf.Min(2.4f, deepest * 9f) + Mathf.Max(0f, Vector3.Dot(Geo.Flat(d.Going), way)) * 0.9f;
                float now = Vector3.Dot(t.Going, way);
                if (now < push * share) { t.Going += way * (push * share - now); t.Still = 0f; }
            }
            d.Load = Mathf.Lerp(d.Load, load, 1f - Mathf.Exp(-9f * dt));
        }

        void Slip(int who)
        {
            var d = Divers[who];
            Tell(Happening.Slipped, who, 0, d.At, d.Going);
            Fall(who, Geo.Flat(d.Going) * 0.8f);
        }

        void Apart()
        {
            Diver a = Divers[0], b = Divers[1];
            if (a.Tossed || b.Tossed || Mathf.Abs(a.At.y - b.At.y) > 1.6f) return;
            float gap = Geo.FlatGap(a.At, b.At), least = a.Down > 0f || b.Down > 0f ? 0.45f : 0.68f;
            if (gap >= least) return;
            var way = gap < 0.01f ? Vector3.right : Geo.Flat(b.At - a.At) / gap;
            a.At -= way * ((least - gap) * 0.5f); b.At += way * ((least - gap) * 0.5f);
            Bounds(a); Bounds(b);
        }

        // ---------------------------------------------------------------- hands

        /// <summary>What a grab would take hold of right now: a number in Things, or -1. Near: how far off.</summary>
        public int Pick(int who, out float near)
        {
            var d = Divers[who];
            Vector3 eye = d.Eye, way = d.Look;
            int best = -1;
            float least = 1e9f;
            near = 0f;
            var w = Heap.Near(eye + way * (Rules.Reach * 0.5f), Rules.Reach * 0.5f + 0.35f);
            for (int i = w.Next(); i >= 0; i = w.Next())
            {
                ref var t = ref Heap.Things[i];
                if (t.Hand >= 0 || t.Gone || t.Feed > 0f) continue;
                var j = Junk.Of(t.Kind);
                float slack = t.Kind == Kind.Banana ? Rules.BananaSlack : Rules.GrabSlack;
                var to = t.At - eye;
                float ahead = Vector3.Dot(to, way);
                if (ahead < -j.Size || ahead > Rules.Reach + j.Size || (to - way * ahead).magnitude > j.Size + slack) continue;
                for (int k = 0; k < j.Balls.Length; k++)
                {
                    var c = Heap.Ball(i, k) - eye;
                    float along = Vector3.Dot(c, way);
                    if (along < 0.15f || along > Rules.Reach) continue;
                    float off = (c - way * along).magnitude - j.Balls[k].w;
                    if (off > slack) continue;
                    // The first thing the look runs into, then whatever is nearly on it.
                    float score = along + Mathf.Max(0f, off) * 7f - (t.Kind == Kind.Banana ? 0.25f : 0f);
                    if (score >= least) continue;
                    least = score; best = i; near = along;
                }
            }
            return best;
        }

        /// <summary>Which part of the rival the look is on, within reach. None if it isn't on them.</summary>
        public Limb Aim(int who, float reach, out float near)
        {
            var d = Divers[who];
            var foe = Foe(who);
            var best = Limb.None;
            float least = 1e9f;
            near = 0f;
            if (foe.Tossed || (foe.At - d.At).sqrMagnitude > 16f) return best;
            for (var l = Limb.Head; l <= Limb.RightLeg; l++)
            {
                float r = foe.Stick(l, d.At, out var a, out var b);
                float miss = Geo.Miss(d.Eye, d.Look, a, b, out float along);
                if (along > reach + r || miss > r + 0.05f) continue;
                // The arm that has hold of you comes first: that's the one to get rid of.
                float score = along + miss * 1.5f - (foe.Holding && l == Limb.RightArm ? 0.6f : 0f);
                if (score >= least) continue;
                least = score; best = l; near = along;
            }
            return best;
        }

        public bool OnButton(int who)
        {
            var d = Divers[who];
            var to = Pit.Button - d.Eye;
            float along = Vector3.Dot(to, d.Look);
            return along > 0f && along < Rules.ButtonReach && (to - d.Look * along).magnitude < 0.26f;
        }

        void Act(int who, Pad pad, float dt)
        {
            var d = Divers[who];
            var foe = Foe(who);
            bool grab = pad.Grab, hit = pad.Hit, grabbed = grab && !d.GrabWas, struck = hit && !d.HitWas, let = !hit && d.HitWas;
            d.GrabWas = grab; d.HitWas = hit;
            d.HitFor = hit ? d.HitFor + dt : 0f;
            if (d.Busy || Outcome != 0) { d.Winding = false; d.Wind = 0f; d.Feeling = 0f; return; }

            // The right button: hold on, for as long as it's down.
            if (!grab)
            {
                d.Feeling = 0f;
                // Letting go of both buttons at once is still a throw.
                if (d.Item >= 0 && !(let && d.Winding)) Drop(who, Vector3.zero);
                if (d.Holding) Free(1 - who, false);
            }
            if (grabbed && OnButton(who)) { Press(who); return; }
            if (grabbed) { d.Feeling = Rules.GrabFor; d.SinceReach = 0f; }
            if (d.Feeling > 0f && d.Item < 0 && !d.Holding)
            {
                d.Feeling -= dt;
                int item = Pick(who, out float far);
                var limb = Aim(who, Rules.FoeReach, out float near);
                if (limb != Limb.None && (item < 0 || near < far + 0.25f) && d.NoHold <= 0f && foe.Down <= 0f && foe.Safe <= 0f) Seize(who);
                else if (item >= 0) Take(who, item);
            }

            // The left one: a punch, a press or a throw.
            bool held = foe.Holding;
            if (struck && OnButton(who)) { Press(who); return; }
            if (struck && (d.Item < 0 || held)) { Punch(who); return; }
            if (held || d.Item < 0) { d.Winding = false; d.Wind = 0f; return; }
            if (struck) d.Winding = true;
            if (!d.Winding) return;
            if (let)
            {
                d.Winding = false;
                // With something in hand, a quick tap at somebody close by is a punch with the other one.
                if (Mathf.InverseLerp(0f, Rules.ChargeTime, Rules.Tap) >= d.Wind && Aim(who, Rules.PunchReach, out _) != Limb.None) { d.Wind = 0f; Punch(who); return; }
                Throw(who);
                d.Wind = 0f;
            }
            else d.Wind = Mathf.Clamp(d.HitFor / Rules.ChargeTime, 0.001f, 1f);
        }

        void Take(int who, int i)
        {
            var d = Divers[who];
            ref var t = ref Heap.Things[i];
            Heap.Rouse(i);
            Heap.Wake(i);
            t.Hand = who; t.From = -1; t.Going = t.Spin = Vector3.zero;
            d.Item = i; d.ItemGrip = 1f; d.Feeling = 0f;
            if (t.Kind == Kind.Banana && !Known[i]) { Known[i] = true; Tell(Happening.Found, who, i, t.At); }
            Tell(Happening.Grabbed, who, (int)t.Kind, t.At);
        }

        /// <summary>Lets go of what is in hand. way: how it flies off.</summary>
        void Drop(int who, Vector3 way)
        {
            var d = Divers[who];
            if (d.Item < 0) return;
            ref var t = ref Heap.Things[d.Item];
            t.Hand = -1; t.From = -1; t.Awake = true; t.Still = 0f;
            t.Going = Geo.Flat(d.Going) * 0.6f + way;
            t.Spin = way.sqrMagnitude > 0.1f ? new Vector3(way.z, 0f, -way.x) * 2f : Vector3.zero;
            Tell(Happening.LetGo, who, (int)t.Kind, t.At, way);
            d.Item = -1; d.Winding = false; d.Wind = 0f;
        }

        void Throw(int who)
        {
            var d = Divers[who];
            int i = d.Item;
            var j = InHand(d);
            ref var t = ref Heap.Things[i];
            t.At = d.ThrowFrom(j);
            t.Hand = -1; t.From = who; t.Flew = 0f; t.Awake = true; t.Still = 0f; t.Quiet = 0.1f;
            t.Going = d.ThrowSpeed(j);
            t.Spin = Geo.Right(d.Yaw) * dice.Range(5f, 11f) + Vector3.up * dice.Range(-3f, 3f);
            Heap.Settle(i);
            d.Item = -1; d.SinceThrow = 0f;
            Tell(Happening.Thrown, who, (int)t.Kind, t.At, t.Going);
        }

        /// <summary>The way a throw would go, for the line. Fills `into` and says how many spots it took; at the last one it hits something.</summary>
        public static int Arc(Pit pit, Vector3 at, Vector3 going, float r, Diver foe, Vector3 by, Vector3[] into, out bool hits)
        {
            const float dt = 1f / 30f;
            hits = false;
            int n = 0;
            into[n++] = at;
            while (n < into.Length)
            {
                for (int k = 0; k < 2; k++)
                {
                    going.y -= Rules.Gravity * dt * 0.5f;
                    at += going * (dt * 0.5f);
                    if (foe != null && Hits(foe, by, at, r + 0.02f) != Limb.None) { hits = true; into[n++] = at; return n; }
                    if (pit.Solid(at, r * 0.6f)) { into[n++] = at; return n; }
                }
                into[n++] = at;
            }
            return n;
        }

        // ---------------------------------------------------------------- punching and throwing

        static Limb Hits(Diver d, Vector3 by, Vector3 p, float r)
        {
            if (d.Tossed || (p - d.At - Vector3.up * 0.9f).sqrMagnitude > 2.6f) return Limb.None;
            var best = Limb.None;
            float deepest = 0f;
            for (var l = Limb.Head; l <= Limb.RightLeg; l++)
            {
                float thick = d.Stick(l, by, out var a, out var b), deep = r + thick - (p - Geo.On(a, b, p)).magnitude;
                if (deep > deepest) { deepest = deep; best = l; }
            }
            return best;
        }

        void Punch(int who)
        {
            var d = Divers[who];
            var foe = Foe(who);
            if (d.PunchWait > 0f) return;
            d.PunchWait = Rules.PunchEvery;
            d.SincePunch = 0f;
            d.PunchLeft = d.Item >= 0 || d.Holding || !d.PunchLeft;
            var limb = Aim(who, Rules.PunchReach, out _);
            var to = Geo.Flat(foe.At - d.At);
            // In a clinch any swing roughly their way connects somewhere.
            if (limb == Limb.None && to.magnitude < 1.45f && Mathf.Abs(Geo.Wrap(Geo.YawOf(to) - d.Yaw)) < 38f && !foe.Tossed) limb = Limb.Body;
            if (limb != Limb.None && foe.Down <= 0f)
            {
                foe.Stick(limb, d.At, out var a, out var b);
                var at = (a + b) * 0.5f;
                if (limb == Limb.LeftArm || limb == Limb.RightArm) at = Vector3.Lerp(a, b, 0.6f);
                Tell(Happening.Punched, 1 - who, (int)limb, at, d.Look);
                var push = to.sqrMagnitude > 0.01f ? to.normalized : Geo.Ahead(d.Yaw);
                switch (limb)
                {
                    case Limb.Head: Hurt(1 - who, Rules.PunchHead, push * 1.3f); break;
                    case Limb.Body: Hurt(1 - who, Rules.PunchBody, push * 1.6f); break;
                    case Limb.LeftLeg: case Limb.RightLeg: Trip(1 - who); Hurt(1 - who, Rules.PunchLeg, push * 0.9f); break;
                    default: Numb(1 - who, limb, push); Hurt(1 - who, Rules.PunchArm, push * 0.6f); break;
                }
                return;
            }
            int i = Pick(who, out float near);
            if (i >= 0 && near < Rules.PunchReach)
            {
                ref var t = ref Heap.Things[i];
                Heap.Rouse(i); Heap.Wake(i);
                t.Going += (d.Look + Vector3.up * 0.35f) * (7f / (1f + Junk.Of(t.Kind).Mass * 0.3f));
                t.From = who; t.Flew = 0f;
                Tell(Happening.Swatted, who, (int)t.Kind, t.At, d.Look);
            }
            else Tell(Happening.Whiffed, who, 0, d.Eye + d.Look, d.Look);
        }

        /// <summary>Hit on the arm: what that hand holds slips.</summary>
        void Numb(int who, Limb arm, Vector3 push)
        {
            var d = Divers[who];
            if (d.Holding)
            {
                d.FoeGrip -= Rules.GripPunched;
                if (d.FoeGrip <= 0.02f) Free(1 - who, true);
            }
            if (d.Item < 0) return;
            d.ItemGrip -= arm == Limb.RightArm || InHand(d).TwoHands ? Rules.HoldArmOther : Rules.HoldArm;
            if (d.ItemGrip > 0f) return;
            Tell(Happening.KnockedLoose, who, (int)Heap.Things[d.Item].Kind, Heap.Things[d.Item].At);
            Drop(who, push * 2.2f + Vector3.up * 2.6f);
        }

        void Trip(int who) => Divers[who].Stumble = Rules.StumbleTime;

        void Hurt(int who, float much, Vector3 push)
        {
            var d = Divers[who];
            d.Going += push;
            if (d.Down > 0f || d.Safe > 0f) return;
            d.Calm = 0f;
            d.Balance -= much;
            if (d.Balance <= 0.01f) Fall(who, push * 1.4f);
        }

        void Fall(int who, Vector3 push)
        {
            var d = Divers[who];
            if (d.Down > 0f) return;
            d.Down = Rules.FloorTime;
            d.Balance = 0f;
            d.Wind = 0f; d.Winding = false;
            d.Going += push;
            Drop(who, push * 0.7f + Vector3.up * 3f);
            if (d.Holding) Free(1 - who, true);
            if (Foe(who).Holding) Free(who, false);
            Tell(Happening.Floored, who, 0, d.At, push);
            Burst(d.At, 0.9f, 1.8f, -1);
        }

        /// <summary>Something heavy comes down in the rubbish, which jumps.</summary>
        void Burst(Vector3 at, float wide, float hard, int from)
        {
            var w = Heap.Near(at, wide);
            for (int i = w.Next(); i >= 0; i = w.Next())
            {
                ref var t = ref Heap.Things[i];
                var way = t.At - at;
                float far = way.magnitude;
                if (far > wide || t.Hand >= 0 || t.Feed > 0f) continue;
                Heap.Wake(i);
                way.y = 0.2f;
                t.Going += (way.normalized * 0.7f + Vector3.up * dice.Range(0.6f, 1.2f)) * (hard * (1f - 0.6f * far / wide) / (1f + Junk.Of(t.Kind).Heft * 0.12f));
                t.Spin += new Vector3(dice.Range(-4f, 4f), dice.Range(-4f, 4f), dice.Range(-4f, 4f));
                t.From = from;
            }
        }

        /// <summary>Whether something in the air has run into somebody.</summary>
        void Strikes()
        {
            for (int i = 0; i < Heap.Count; i++)
            {
                ref var t = ref Heap.Things[i];
                if (t.From < 0 || !t.Awake || t.Gone || t.Hand >= 0) continue;
                if (t.Flew > 0.2f && t.Going.magnitude < Rules.HarmlessBelow || t.Flew > 3f) { t.From = -1; continue; }
                int who = 1 - t.From;
                var d = Divers[who];
                var j = Junk.Of(t.Kind);
                if (d.Down > 0f || (t.At - d.At).sqrMagnitude > 7f) continue;
                var limb = Limb.None;
                // Halfway back too: a can covers more than its own size in one step.
                for (int k = 0; k < j.Balls.Length && limb == Limb.None; k++)
                    limb = Hits(d, Divers[t.From].At, Heap.Ball(i, k), j.Balls[k].w) is var l && l != Limb.None ? l : Hits(d, Divers[t.From].At, Heap.Ball(i, k) - t.Going / 120f, j.Balls[k].w);
                if (limb == Limb.None) continue;
                float hard = Mathf.Min(Rules.HitMost, Rules.HitLeast + Rules.HitPer * j.Mass * t.Going.magnitude);
                var way = t.Going;
                Tell(Happening.Struck, who, (int)limb | (int)t.Kind << 3, t.At, way);
                t.From = -1;
                var back = Geo.Flat(t.At - d.At);
                t.Going = way * -0.12f + (back.sqrMagnitude > 0.001f ? back.normalized : Vector3.zero) * 1.2f + Vector3.up * 1.2f;
                var push = Geo.Flat(way).normalized * Mathf.Min(5f, 0.6f + 7f * hard);
                if (limb == Limb.Head) hard *= Rules.HeadTimes;
                if (limb == Limb.LeftArm || limb == Limb.RightArm)
                {
                    if (hard > 0.2f && d.Item >= 0) d.ItemGrip = 0f;
                    Numb(who, limb, push * 0.4f);
                }
                if (limb == Limb.LeftLeg || limb == Limb.RightLeg) Trip(who);
                Hurt(who, hard, push);
            }
        }

        // ---------------------------------------------------------------- holding on to each other

        void Seize(int who)
        {
            var d = Divers[who];
            d.Holding = true; d.FoeGrip = 1f; d.Feeling = 0f;
            Tell(Happening.Held, 1 - who, 0, Foe(who).At + Vector3.up * 1.2f);
        }

        /// <summary>who: the one who gets away. torn: they fought their way out, rather than being let go.</summary>
        void Free(int who, bool torn)
        {
            var holder = Foe(who);
            if (!holder.Holding) return;
            holder.Holding = false; holder.FoeGrip = 0f;
            holder.NoHold = torn ? Rules.HoldAgain : 0.35f;
            if (torn) holder.Stumble = Mathf.Max(holder.Stumble, 0.35f);
            Tell(Happening.Freed, who, torn ? 1 : 0, Divers[who].At + Vector3.up * 1.2f);
        }

        void Clutch(int who, Pad pad, Pad foes, float dt)
        {
            var d = Divers[who];
            var foe = Foe(who);
            if (!d.Holding) return;
            d.FoeGrip -= (Rules.GripTires + (foes.Move.sqrMagnitude > 0.2f ? Rules.GripFights : 0f)) * dt;
            var to = Geo.Flat(foe.At - d.At);
            float gap = to.magnitude;
            if (d.FoeGrip <= 0f || gap > Rules.FoeReach + 0.7f || Mathf.Abs(foe.At.y - d.At.y) > 1.4f) { Free(1 - who, true); return; }
            if (gap <= Rules.Tether) return;
            // The rope between them: whoever pulls takes the other along a little.
            to /= gap;
            float over = gap - Rules.Tether;
            foe.At -= to * (over * 0.6f); d.At += to * (over * 0.4f);
            float apart = Vector3.Dot(foe.Going - d.Going, to);
            if (apart > 0f) { foe.Going -= to * (apart * 0.6f); d.Going += to * (apart * 0.4f); }
            Bounds(foe); Bounds(d);
        }

        void Carry(int who, float dt)
        {
            var d = Divers[who];
            if (d.Item < 0) return;
            ref var t = ref Heap.Things[d.Item];
            var j = Junk.Of(t.Kind);
            var spot = d.HoldSpot(j);
            float near = 1f - Mathf.Exp(-22f * dt);
            t.At = Vector3.Lerp(t.At + d.Going * dt, spot, near);
            var turn = d.HoldTurn(j);
            t.Turn = Geo.Mix(t.Turn, turn, near);
            t.Going = t.Spin = Vector3.zero;
            Heap.Settle(d.Item);
        }

        // ---------------------------------------------------------------- the incinerator

        void Press(int who)
        {
            var d = Divers[who];
            if (Fire > 0f || d.PunchWait > 0f) return;
            d.PunchWait = Rules.PunchEvery;
            d.SincePunch = 0f; d.PunchLeft = d.Item >= 0;
            bool any = HasBanana(who);
            for (int i = 0; i < Heap.Count && !any; i++) any = InMouth(i);
            Tell(any ? Happening.Pressed : Happening.NothingIn, who, 0, Pit.Button);
            if (!any) return;
            Fire = 0.001f; FireBy = who; fed = 0;
            // Straight from the hand will do as well.
            if (HasBanana(who)) { int i = d.Item; d.Item = -1; Feed(i, 0f); }
        }

        bool InMouth(int i) { ref var t = ref Heap.Things[i]; return !t.Gone && t.Hand < 0 && t.Feed <= 0f && Pit.InTray(t.At); }

        void Feed(int i, float late)
        {
            ref var t = ref Heap.Things[i];
            t.Hand = -1; t.From = -1; t.Moved = true;
            t.Feed = 0.001f - late; t.FeedFrom = t.At;
            Heap.Remove(i);
        }

        void Furnace(float dt)
        {
            for (int i = 0; i < Heap.Count; i++)
            {
                ref var t = ref Heap.Things[i];
                if (t.Feed == 0f || t.Feed >= 1f) continue;
                t.Feed = Mathf.Min(1f, t.Feed + dt / Rules.FeedTime);
                float k = Mathf.Clamp01(t.Feed);
                t.At = Vector3.Lerp(t.FeedFrom, Pit.Mouth, k * k) + Vector3.up * (0.5f * Mathf.Sin(k * Mathf.PI));
                if (t.Feed < 1f) continue;
                t.At = Pit.Mouth;
                fed++;
                Tell(Happening.Burnt, FireBy, (int)t.Kind, Pit.Mouth);
                if (t.Kind == Kind.Banana && i < Rules.Bananas) Eaten(i);
            }
            if (Fire <= 0f) return;
            float was = Fire;
            Fire += dt;
            if (was < Rules.SuckAt && Fire >= Rules.SuckAt)
                for (int i = 0, n = 0; i < Heap.Count; i++) if (InMouth(i)) Feed(i, Mathf.Min(0.6f, 0.08f * n++));
            if (Fire >= Rules.FireFor) Fire = 0f;
        }

        void Eaten(int i)
        {
            var d = Divers[FireBy];
            BurntBy[i] = FireBy;
            Known[i] = true;
            if (Outcome != 0) return;
            d.Score++;
            Tell(Happening.Scored, FireBy, d.Score, Pit.Mouth);
            if (d.Score >= Rules.ToWin) { Outcome = FireBy + 1; return; }
            // It spits out the peel.
            ref var t = ref Heap.Things[i];
            t.Kind = Kind.Peel;
            t.Feed = 0f; t.From = -1;
            t.At = Pit.Mouth + new Vector3(0f, 0.4f, -0.5f);
            t.Turn = Quaternion.identity;
            Heap.Return(i);
            t.Going = new Vector3(dice.Range(-3.5f, 3.5f), dice.Range(4.5f, 6f), -dice.Range(4f, 8f));
            t.Spin = new Vector3(dice.Range(-9f, 9f), dice.Range(-9f, 9f), 4f);
        }
    }
}
