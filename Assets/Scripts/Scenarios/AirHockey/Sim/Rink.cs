using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hockey.Sim
{
    public struct Puck
    {
        public bool On;
        public Vector2 At, Vel;
        /// <summary>Who hit it last, or -1.</summary>
        public int Last;
        /// <summary>Seconds left: burning, inside the black hole, and safe from portals and the hole.</summary>
        public float Fire, Held, Safe;
        /// <summary>How long it has been on one side of the middle: below 0 on Player 1's, above 0 on Player 2's.</summary>
        public float Side;
    }

    public struct Mallet
    {
        public Vector2 At, Vel;
        public float Radius;
        public Power Hold;
        /// <summary>Seconds left of each.</summary>
        public float Fire, Giant, Frozen, Stun, Shield;
        /// <summary>The button was down last step.</summary>
        public bool Down;
    }

    public struct Token { public Power Kind; public Vector2 At; public float Life; }

    /// <summary>
    /// A game of air hockey: everything that decides who wins, and nothing about how it looks. It always moves in steps of
    /// Rules.Dt, and everything that could make two runs differ is written to the Tape, so the online joiner can run it ahead.
    /// </summary>
    public sealed class Rink
    {
        public const int Pucks = 3, Tokens = 2;

        public int Tick;
        public Phase Phase = Phase.Drop;
        public float PhaseTime = Rules.DropSeconds, Clock = Rules.MatchSeconds;
        public bool Golden;
        public int Winner = -1;
        public readonly int[] Score = new int[2];
        public readonly Puck[] Puck = new Puck[Pucks];
        public readonly Mallet[] Mallet = new Mallet[2];
        public readonly Token[] Token = new Token[Tokens];

        /// <summary>The twist that is on, and the one that's been announced.</summary>
        public Twist Now, Next;
        Twist before;
        /// <summary>Seconds until the next change of the above; how far the twist's parts are up, 0..1; which of the layouts it uses.</summary>
        public float TwistLeft = Rules.FirstTwist, Rise;
        public int Layout;
        public float MillAngle, Slide;
        /// <summary>Seconds left in which the pucks can hardly be seen, and of three pucks.</summary>
        public float Ghost, Split;
        /// <summary>Each goal's middle and half its width.</summary>
        public readonly float[] Mid = new float[2];
        public float Gap = Rules.GoalHalf;
        float tokenWait = Rules.FirstToken, goldenFor;
        /// <summary>Who let the last goal in, and gets the puck.</summary>
        int conceded;
        uint seed;

        /// <summary>What happened in the last Step.</summary>
        public readonly List<Moment> Events = new List<Moment>();

        public Rink(int seed)
        {
            this.seed = (uint)seed * 2654435761u + 77u;
            for (int p = 0; p < 2; p++) { Mallet[p].At = Home(p); Mallet[p].Radius = Rules.MalletRadius; }
            Drop(-1);
        }

        public static Vector2 Home(int player) => new Vector2(0f, (player == 0 ? -0.68f : 0.68f) * Rules.HalfLength);
        public static int Rival(int player) => 1 - player;

        public void Sync(Tape t)
        {
            t.Do(ref Tick); t.Do(ref Phase); t.Do(ref PhaseTime); t.Do(ref Clock); t.Do(ref Golden); t.Do(ref Winner);
            t.Do(ref Score[0]); t.Do(ref Score[1]);
            for (int i = 0; i < Pucks; i++)
            {
                ref var p = ref Puck[i];
                t.Do(ref p.On); t.Do(ref p.At); t.Do(ref p.Vel); t.Do(ref p.Last); t.Do(ref p.Fire); t.Do(ref p.Held); t.Do(ref p.Safe); t.Do(ref p.Side);
            }
            for (int i = 0; i < 2; i++)
            {
                ref var m = ref Mallet[i];
                t.Do(ref m.At); t.Do(ref m.Vel); t.Do(ref m.Radius); t.Do(ref m.Hold); t.Do(ref m.Fire); t.Do(ref m.Giant); t.Do(ref m.Frozen);
                t.Do(ref m.Stun); t.Do(ref m.Shield); t.Do(ref m.Down);
                t.Do(ref Mid[i]);
            }
            for (int i = 0; i < Tokens; i++) { ref var k = ref Token[i]; t.Do(ref k.Kind); t.Do(ref k.At); t.Do(ref k.Life); }
            t.Do(ref Now); t.Do(ref Next); t.Do(ref before); t.Do(ref TwistLeft); t.Do(ref Rise); t.Do(ref Layout); t.Do(ref MillAngle); t.Do(ref Slide);
            t.Do(ref Ghost); t.Do(ref Split); t.Do(ref Gap); t.Do(ref tokenWait); t.Do(ref goldenFor); t.Do(ref conceded); t.Do(ref seed);
        }

        /// <summary>How many floats Sync takes.</summary>
        public static readonly int Size = Measure();

        static int Measure()
        {
            var t = new Tape(new float[256]).Start(true);
            new Rink(1).Sync(t);
            return t.At;
        }

        float Random01()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xffffff) / 16777216f;
        }

        float Between(float a, float b) => a + (b - a) * Random01();
        void Say(Happening kind, Vector2 at, int who = -1, float what = 0f) => Events.Add(new Moment { Kind = kind, At = at, Who = who, What = what });

        /// <summary>Puts one puck out: in front of that player, or for -1 in the very middle.</summary>
        void Drop(int player)
        {
            for (int i = 0; i < Pucks; i++) Puck[i] = new Puck { Last = -1 };
            Puck[0] = new Puck { On = true, Last = -1, At = player < 0 ? Vector2.zero : new Vector2(0f, (player == 0 ? -0.32f : 0.32f) * Rules.HalfLength) };
            Split = 0f; Ghost = 0f;
            // The middle may be taken.
            if (player < 0 && Rise > 0f && (Now == Twist.Hole || Now == Twist.Mill || Now == Twist.Bumpers)) Puck[0].At = new Vector2(0.5f, 0f);
        }

        public int PucksOn { get { int n = 0; for (int i = 0; i < Pucks; i++) if (Puck[i].On) n++; return n; } }

        // ------------------------------------------------------------------ one step

        public void Step(Pad one, Pad two)
        {
            Events.Clear();
            Tick++;
            const float dt = Rules.Dt;
            Move(0, one); Move(1, two);
            Gates(dt);
            if (Phase == Phase.Over) return;

            PhaseTime -= dt;
            if (Phase == Phase.Drop && PhaseTime <= 0f) { Phase = Phase.Play; Say(Happening.Dropped, Puck[0].At); }
            if (Phase == Phase.Goal && PhaseTime <= 0f) { Phase = Phase.Drop; PhaseTime = Rules.DropSeconds; Drop(conceded); }
            if (Phase != Phase.Play) return;

            RunClock(dt);
            if (Phase != Phase.Play) return;
            RunTwists(dt);
            RunTokens(dt);
            Use(0, one); Use(1, two);
            Ghost = Mathf.Max(0f, Ghost - dt);
            if (Split > 0f) { Split -= dt; if (Split <= 0f) Gather(); }
            for (int i = 0; i < Pucks; i++) if (Puck[i].On) Fly(i, dt);
        }

        void RunClock(float dt)
        {
            if (Golden) return;
            Clock -= dt;
            if (Clock > 0f) return;
            Clock = 0f;
            if (Score[0] != Score[1]) { Win(Score[0] > Score[1] ? 0 : 1); return; }
            Golden = true;
            Say(Happening.Golden, Vector2.zero);
        }

        void Win(int player)
        {
            Winner = player; Phase = Phase.Over; PhaseTime = 0f;
            Say(Happening.Won, Vector2.zero, player);
        }

        // ------------------------------------------------------------------ mallets

        void Move(int player, Pad pad)
        {
            const float dt = Rules.Dt;
            ref var m = ref Mallet[player];
            float wide = m.Giant > 0f ? Rules.GiantRadius : Rules.MalletRadius;
            m.Radius = Mathf.MoveTowards(m.Radius, wide, 0.3f * dt);
            m.Giant = Mathf.Max(0f, m.Giant - dt); m.Fire = Mathf.Max(0f, m.Fire - dt); m.Shield = Mathf.Max(0f, m.Shield - dt);
            if (m.Frozen > 0f)
            {
                m.Frozen -= dt; m.Vel = Vector2.zero;
                if (m.Frozen <= 0f) { m.Frozen = 0f; Say(Happening.Thawed, m.At, player); }
                return;
            }
            Vector2 want;
            float grip;
            if (m.Stun > 0f) { m.Stun = Mathf.Max(0f, m.Stun - dt); want = Vector2.zero; grip = 7f; }
            else if (pad.Direct) { want = Vector2.ClampMagnitude((pad.Aim - m.At) * Rules.MalletGrip, Rules.MalletTop); grip = 90f; }
            else { want = Vector2.ClampMagnitude(pad.Aim, 1f) * Rules.KeySpeed; grip = Rules.KeyGrip; }
            m.Vel = Vector2.Lerp(m.Vel, want, 1f - Mathf.Exp(-grip * dt));
            var from = m.At;
            m.At = Allowed(player, m.At + m.Vel * dt, m.Radius);
            m.Vel = (m.At - from) / dt; // what it really did, so leaning on the rail doesn't wind it up
        }

        /// <summary>The nearest spot to this one where that player's mallet may be: their own half, clear of anything standing on it.</summary>
        public Vector2 Allowed(int player, Vector2 at, float radius)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                if (Rise > 0.3f)
                {
                    if (Now == Twist.Mill) at = Clear(at, Vector2.zero, Rules.MillReach + 0.02f + radius, player);
                    else if (Now == Twist.Hole) at = Clear(at, Vector2.zero, Rules.HoleRadius, player);
                    else if (Now == Twist.Bumpers) foreach (var b in Rules.BumperSpots[Layout]) at = Clear(at, b, Rules.BumperRadius + radius, player);
                }
                float side = player == 0 ? -1f : 1f;
                if (at.y * side < radius) at.y = radius * side;
                Inside(ref at, radius, out _);
            }
            return at;
        }

        static Vector2 Clear(Vector2 at, Vector2 from, float reach, int player)
        {
            var d = at - from;
            float far = d.magnitude;
            if (far >= reach) return at;
            return from + (far < 0.0001f ? new Vector2(0f, player == 0 ? -1f : 1f) : d / far) * reach;
        }

        /// <summary>Keeps a disc inside the rails, goals or not. Returns whether it had to be moved, and which way.</summary>
        static bool Inside(ref Vector2 at, float radius, out Vector2 normal)
        {
            const float innerX = Rules.HalfWidth - Rules.Corner, innerY = Rules.HalfLength - Rules.Corner;
            float sx = at.x < 0f ? -1f : 1f, sy = at.y < 0f ? -1f : 1f;
            float x = at.x * sx - innerX, y = at.y * sy - innerY, room = Rules.Corner - radius;
            normal = Vector2.zero;
            if (x > 0f && y > 0f)
            {
                float far = Mathf.Sqrt(x * x + y * y);
                if (far <= room) return false;
                normal = new Vector2(-x / far * sx, -y / far * sy);
                at = new Vector2((innerX + x / far * room) * sx, (innerY + y / far * room) * sy);
                return true;
            }
            if (x > room) { at.x = (innerX + room) * sx; normal = new Vector2(-sx, 0f); return true; }
            if (y > room) { at.y = (innerY + room) * sy; normal = new Vector2(0f, -sy); return true; }
            return false;
        }

        // ------------------------------------------------------------------ power-ups

        void RunTokens(float dt)
        {
            int free = -1;
            for (int i = 0; i < Tokens; i++)
            {
                ref var k = ref Token[i];
                if (k.Kind == Power.None) { free = i; continue; }
                k.Life -= dt;
                if (k.Life <= 0f) { Say(Happening.TokenGone, k.At, -1, (int)k.Kind); k = default; }
            }
            tokenWait -= dt;
            if (tokenWait > 0f || free < 0) return;
            tokenWait = Rules.TokenWait + Random01() * Rules.TokenWaitMore;
            var kind = Rules.Powers[Mathf.Min(Rules.Powers.Length - 1, (int)(Random01() * Rules.Powers.Length))];
            var other = Token[1 - free];
            if (other.Kind == kind) kind = Rules.Powers[((int)kind - 1 + 2) % Rules.Powers.Length];
            // On the middle line, or a pair of throws near it: as good for one as for the other.
            var at = new Vector2(Between(-0.55f, 0.55f), Between(-0.14f, 0.14f));
            if (other.Kind != Power.None && Mathf.Abs(at.x - other.At.x) < 0.25f) at.x = other.At.x > 0f ? at.x * 0.3f - 0.35f : at.x * 0.3f + 0.35f;
            if (Now == Twist.Mill || Now == Twist.Hole || Next == Twist.Mill || Next == Twist.Hole) at.x = at.x < 0f ? -0.6f : 0.6f;
            Token[free] = new Token { Kind = kind, At = at, Life = Rules.TokenLife };
            Say(Happening.TokenOut, at, -1, (int)kind);
        }

        void Use(int player, Pad pad)
        {
            ref var m = ref Mallet[player];
            bool pressed = pad.Use && !m.Down;
            m.Down = pad.Use;
            if (!pressed || m.Hold == Power.None || m.Frozen > 0f) return;
            var kind = m.Hold;
            ref var rival = ref Mallet[Rival(player)];
            m.Hold = Power.None;
            switch (kind)
            {
                case Power.Fire: m.Fire = Rules.FireReady; break;
                case Power.Ghost: Ghost = Rules.GhostTime; break;
                case Power.Shield: m.Shield = Rules.ShieldTime; break;
                case Power.Giant: m.Giant = Rules.GiantTime; break;
                case Power.Freeze: rival.Frozen = Rules.FreezeTime; rival.Vel = Vector2.zero; break;
                case Power.Split: Multiply(player); break;
            }
            Say(Happening.Used, kind == Power.Freeze ? rival.At : m.At, player, (int)kind);
        }

        void Multiply(int player)
        {
            int from = -1;
            for (int i = 0; i < Pucks; i++) if (Puck[i].On && Puck[i].Held <= 0f) { from = i; break; }
            Split = Rules.SplitTime;
            if (from < 0) return;
            var p = Puck[from];
            var way = p.Vel.magnitude > 0.8f ? p.Vel : new Vector2(0f, player == 0 ? 1.6f : -1.6f);
            float turn = Rules.SplitAngle * Mathf.Deg2Rad;
            for (int i = 0; i < Pucks; i++)
            {
                if (Puck[i].On) continue;
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                Puck[i] = p;
                Puck[i].Vel = new Vector2(way.x * c - way.y * s, way.x * s + way.y * c);
                Puck[i].At = p.At + new Vector2(-way.y, way.x).normalized * (Mathf.Sign(turn) * Rules.PuckRadius * 2.05f);
                Puck[i].Fire = 0f; Puck[i].Side = 0f;
                turn = -turn;
            }
        }

        /// <summary>Three pucks are over: the one nearest a goal stays.</summary>
        void Gather()
        {
            int stay = -1;
            for (int i = 0; i < Pucks; i++) if (Puck[i].On && (stay < 0 || Mathf.Abs(Puck[i].At.y) > Mathf.Abs(Puck[stay].At.y))) stay = i;
            for (int i = 0; i < Pucks; i++) if (i != stay && Puck[i].On) { Puck[i].On = false; Say(Happening.TokenGone, Puck[i].At); }
        }

        // ------------------------------------------------------------------ twists

        void RunTwists(float dt)
        {
            TwistLeft -= dt;
            if (Now != Twist.None) Rise = Mathf.Clamp01(Mathf.Min((Rules.TwistTime - TwistLeft) / Rules.RiseTime, TwistLeft / Rules.RiseTime));
            if (Now == Twist.Mill) MillAngle = Mathf.Repeat(MillAngle + Rules.MillRate * Rise * dt, Mathf.PI * 2f);
            if (TwistLeft > 0f) return;
            if (Now != Twist.None)
            {
                Say(Happening.TwistOff, Vector2.zero, -1, (int)Now);
                before = Now; Now = Twist.None; Rise = 0f; TwistLeft = Rules.CalmTime;
            }
            else if (Next == Twist.None)
            {
                do Next = Rules.Twists[Mathf.Min(Rules.Twists.Length - 1, (int)(Random01() * Rules.Twists.Length))]; while (Next == before);
                Layout = Mathf.Min(Rules.Layouts - 1, (int)(Random01() * Rules.Layouts));
                TwistLeft = Rules.WarnTime;
                Say(Happening.Warn, Vector2.zero, -1, (int)Next);
            }
            else
            {
                Now = Next; Next = Twist.None; Rise = 0f; Slide = 0f; TwistLeft = Rules.TwistTime;
                Say(Happening.TwistOn, Vector2.zero, -1, (int)Now);
            }
        }

        void Gates(float dt)
        {
            float gap = Rules.GoalHalf + (Now == Twist.Wide ? (Rules.WideGoalHalf - Rules.GoalHalf) * Rise : 0f), mid = 0f;
            if (Golden && Phase == Phase.Play) goldenFor += dt;
            gap = Mathf.Min(Rules.GateReach - 0.03f, gap + goldenFor * Rules.GoldenGrowth);
            Gap = Mathf.MoveTowards(Gap, gap, Rules.GateSpeed * dt);
            if (Now == Twist.Slide) { if (Phase == Phase.Play) Slide += Rules.SlideRate * dt; mid = Mathf.Sin(Slide) * (Rules.GateReach - Gap) * Rise; }
            for (int p = 0; p < 2; p++)
            {
                float most = Rules.GateReach - Gap;
                Mid[p] = Mathf.Clamp(Mathf.MoveTowards(Mid[p], p == 0 ? mid : -mid, Rules.GateSpeed * dt), -most, most);
            }
        }

        // ------------------------------------------------------------------ the puck

        void Fly(int i, float dt)
        {
            ref var p = ref Puck[i];
            p.Safe = Mathf.Max(0f, p.Safe - dt);
            if (p.Fire > 0f) p.Fire = Mathf.Max(0f, p.Fire - dt); else p.Vel *= 1f - Rules.PuckDrag * dt;
            if (p.Held > 0f)
            {
                p.Held -= dt; p.At = Vector2.zero; p.Vel = Vector2.zero;
                if (p.Held > 0f && Now == Twist.Hole) return;
                // Out again, towards either end but never straight at a goal.
                float a = Between(0.35f, 1.0f) * (Random01() < 0.5f ? 1f : -1f), way = Random01() < 0.5f ? 1f : -1f;
                p.Held = 0f; p.Safe = 0.9f; p.Vel = new Vector2(Mathf.Sin(a), Mathf.Cos(a) * way) * Rules.HoleSpit;
                Say(Happening.HoleOut, p.At, p.Last);
            }
            if (Now == Twist.Hole && p.Safe <= 0f)
            {
                float far = p.At.magnitude;
                if (far < Rules.HoleReach) p.Vel -= p.At / Mathf.Max(0.02f, far) * (Rules.HolePull * Rise * (1f - far / Rules.HoleReach) * (p.Fire > 0f ? 0.3f : 1f) * dt);
            }

            Delay(ref p, dt);
            float fastest = p.Vel.magnitude + Mathf.Max(Mallet[0].Vel.magnitude, Mallet[1].Vel.magnitude);
            int parts = Mathf.Clamp(Mathf.CeilToInt(fastest * dt / 0.012f), 1, 12);
            float bit = dt / parts;
            for (int s = 1; s <= parts && p.On; s++)
            {
                p.At += p.Vel * bit;
                float left = dt - bit * s; // the mallets have already made their whole step
                if (Rise > 0.3f) Obstacles(ref p);
                for (int m = 0; m < 2; m++) Hit(ref p, m, left);
                Walls(ref p, i);
                if (!p.On || p.Held > 0f) break;
                for (int m = 0; m < 2; m++) Squeeze(ref p, m, left);
                float top = p.Fire > 0f ? Rules.FireSpeed : Rules.PuckTop, v = p.Vel.magnitude;
                if (v > top) p.Vel *= top / v;
            }
            if (!p.On) return;
            for (int j = 0; j < i; j++) if (Puck[j].On && Puck[j].Held <= 0f && p.Held <= 0f) Knock(ref p, ref Puck[j]);
            // Whatever shoved it last, it's never inside a rail.
            for (int j = 0; j <= i; j++) if (Puck[j].On && !InMouth(Puck[j].At)) Inside(ref Puck[j].At, Rules.PuckRadius, out _);
            Collect(ref p);
        }

        bool InMouth(Vector2 at) => Mathf.Abs(at.y) > Rules.HalfLength - Rules.PuckRadius && Mathf.Abs(at.x - Mid[at.y < 0f ? 0 : 1]) < Gap;

        void Delay(ref Puck p, float dt)
        {
            float side = p.At.y < 0f ? -1f : 1f;
            p.Side = p.Side * side < 0f ? side * dt : p.Side + side * dt;
            if (Mathf.Abs(p.Side) < Rules.SevenSeconds) return;
            // Straight over the middle, however it was moving.
            p.Side = 0f;
            p.Vel = new Vector2(-p.At.x * 0.6f, -side).normalized * Rules.BlowSpeed * Mathf.Lerp(1f, 1.5f, Mathf.Abs(p.At.y) / Rules.HalfLength);
            Say(Happening.Blown, p.At, side < 0f ? 0 : 1);
        }

        void Obstacles(ref Puck p)
        {
            switch (Now)
            {
                case Twist.Bumpers:
                    foreach (var b in Rules.BumperSpots[Layout])
                    {
                        var d = p.At - b;
                        float far = d.magnitude, reach = Rules.BumperRadius + Rules.PuckRadius;
                        if (far >= reach) continue;
                        var n = far < 0.0001f ? Vector2.right : d / far;
                        p.At = b + n * reach;
                        float into = Vector2.Dot(p.Vel, n);
                        if (into < 0f) p.Vel -= n * (2f * into);
                        p.Vel += new Vector2(-n.y, n.x) * Between(-0.5f, 0.5f); // or it could go to and fro between two for ever
                        float outwards = Vector2.Dot(p.Vel, n);
                        if (outwards < Rules.BumperKick) p.Vel += n * (Rules.BumperKick - outwards);
                        Say(Happening.Bumper, b, p.Last, 1f);
                    }
                    break;
                case Twist.Portals:
                    if (p.Safe > 0f) break;
                    for (int e = 0; e < 2; e++)
                    {
                        var from = PortalAt(e);
                        if ((p.At - from).sqrMagnitude > Rules.PortalCatch * Rules.PortalCatch) continue;
                        Say(Happening.PortalIn, from, p.Last, e);
                        p.At = PortalAt(1 - e);
                        p.Safe = 0.45f;
                        if (p.Vel.magnitude < 1.4f) p.Vel = (p.Vel.sqrMagnitude < 0.01f ? new Vector2(0f, p.At.y < 0f ? 1f : -1f) : p.Vel.normalized) * 1.4f;
                        Say(Happening.PortalOut, p.At, p.Last, 1 - e);
                        break;
                    }
                    break;
                case Twist.Hole:
                    if (p.Safe > 0f || p.At.sqrMagnitude > Rules.HoleCatch * Rules.HoleCatch) break;
                    p.At = Vector2.zero; p.Vel = Vector2.zero; p.Held = Rules.HoleHold;
                    Say(Happening.HoleIn, Vector2.zero, p.Last);
                    break;
                case Twist.Mill:
                    var arm = new Vector2(Mathf.Cos(MillAngle), Mathf.Sin(MillAngle));
                    float along = Mathf.Clamp(Vector2.Dot(p.At, arm), -Rules.MillReach + Rules.MillThick, Rules.MillReach - Rules.MillThick);
                    var near = arm * along;
                    var off = p.At - near;
                    float gap = off.magnitude, wide = Mathf.Abs(along) < 0.05f ? 0.05f : Rules.MillThick;
                    if (gap >= wide + Rules.PuckRadius) break;
                    var up = gap < 0.0001f ? new Vector2(-arm.y, arm.x) : off / gap;
                    p.At = near + up * (wide + Rules.PuckRadius);
                    var sweep = new Vector2(-near.y, near.x) * (Rules.MillRate * Rise);
                    float speed = Vector2.Dot(p.Vel - sweep, up);
                    if (speed < 0f) { p.Vel -= up * (1.95f * speed); if (speed < -0.25f) Say(Happening.Mill, p.At, p.Last, Mathf.Clamp01(-speed / 4f)); }
                    break;
            }
        }

        /// <summary>The two portals: 0 on Player 1's half, 1 on Player 2's.</summary>
        public Vector2 PortalAt(int which) => which == 1 ? Rules.PortalSpots[Layout] : -Rules.PortalSpots[Layout];

        void Hit(ref Puck p, int player, float left)
        {
            ref var m = ref Mallet[player];
            var at = m.At - m.Vel * left;
            var d = p.At - at;
            float far = d.magnitude, reach = m.Radius + Rules.PuckRadius;
            if (far >= reach) return;
            var n = far < 0.0001f ? new Vector2(0f, player == 0 ? 1f : -1f) : d / far;
            p.At = at + n * reach;
            float into = Vector2.Dot(p.Vel - m.Vel, n);
            if (into >= 0f) return;
            bool burning = p.Fire > 0f && p.Last != player;
            if (burning)
            {
                // A fireball goes into the mallet like a train.
                m.Vel = p.Vel.normalized * Rules.KnockSpeed; m.Stun = Rules.StunTime; p.Fire = 0f;
                p.Vel = (p.Vel - n * (1.4f * Vector2.Dot(p.Vel, n))) * 0.45f;
                p.Last = player; p.Side = 0f;
                Say(Happening.FireStop, p.At, player, 1f);
                return;
            }
            p.Vel -= n * ((1f + Rules.MalletBounce) * into);
            float v = p.Vel.magnitude;
            p.Last = player;
            if (m.Fire > 0f)
            {
                // Only a hit that sends it away counts; a graze backwards would burn your own goal.
                var away = p.Vel.normalized;
                if (away.y * (player == 0 ? 1f : -1f) > 0.15f)
                {
                    m.Fire = 0f; p.Fire = Rules.FireTime; p.Vel = away * Rules.FireSpeed;
                    Say(Happening.FireShot, p.At, player, 1f);
                    return;
                }
            }
            if (-into > 0.12f) Say(Happening.Strike, p.At, player, Mathf.Clamp01(Mathf.Max(-into, v * 0.7f) / 6f));
        }

        /// <summary>A puck caught between a mallet and a rail can't give way, so the mallet does.</summary>
        void Squeeze(ref Puck p, int player, float left)
        {
            ref var m = ref Mallet[player];
            var d = m.At - m.Vel * left - p.At;
            float far = d.magnitude, reach = m.Radius + Rules.PuckRadius;
            if (far >= reach - 0.0005f || far < 0.0001f) return;
            m.At = Allowed(player, m.At + d / far * (reach - far), m.Radius);
        }

        void Walls(ref Puck p, int index)
        {
            const float r = Rules.PuckRadius;
            float sy = p.At.y < 0f ? -1f : 1f;
            int end = sy < 0f ? 0 : 1;
            float x = p.At.x - Mid[end], deep = p.At.y * sy - Rules.HalfLength;
            if (deep > -r && Mathf.Abs(x) < Gap)
            {
                if (Mallet[end].Shield > 0f && deep < r)
                {
                    p.At.y = (Rules.HalfLength - r) * sy;
                    if (p.Vel.y * sy > 0f) p.Vel.y = -p.Vel.y;
                    p.Vel *= 0.9f; p.Fire = 0f; p.Last = end; p.Side = 0f;
                    Mallet[end].Shield = 0f;
                    Say(Happening.Blocked, p.At, end, 1f);
                    return;
                }
                if (deep > 0f)
                {
                    float room = Mathf.Max(0f, Gap - r);
                    if (Mathf.Abs(x) > room) { p.At.x = Mid[end] + Mathf.Sign(x) * room; if (p.Vel.x * x > 0f) p.Vel.x *= -0.5f; }
                    if (p.Vel.y * sy < 0.6f) p.Vel.y = 0.6f * sy; // over the edge: it's going in
                    if (deep > r * 0.6f) Goal(index, end);
                    return;
                }
                // The corner of whichever post is nearer.
                var post = new Vector2(Mid[end] + (x < 0f ? -Gap : Gap), Rules.HalfLength * sy);
                var d = p.At - post;
                float far = d.magnitude;
                if (far >= r || far < 0.0001f) return;
                Bounce(ref p, post + d / far * r, d / far, Happening.Post);
                return;
            }
            var at = p.At;
            if (Inside(ref at, r, out var normal)) Bounce(ref p, at, normal, Happening.Rail);
        }

        void Bounce(ref Puck p, Vector2 to, Vector2 normal, Happening kind)
        {
            p.At = to;
            float into = Vector2.Dot(p.Vel, normal);
            if (into >= 0f) return;
            p.Vel -= normal * ((1f + (p.Fire > 0f ? 1f : Rules.RailBounce)) * into);
            if (into < -0.15f) Say(kind, p.At - normal * Rules.PuckRadius, p.Last, Mathf.Clamp01(-into / 5f));
        }

        static void Knock(ref Puck a, ref Puck b)
        {
            var d = a.At - b.At;
            float far = d.magnitude, reach = Rules.PuckRadius * 2f;
            if (far >= reach || far < 0.0001f) return;
            var n = d / far;
            a.At += n * ((reach - far) * 0.5f); b.At -= n * ((reach - far) * 0.5f);
            float into = Vector2.Dot(a.Vel - b.Vel, n);
            if (into >= 0f) return;
            a.Vel -= n * into; b.Vel += n * into;
        }

        void Collect(ref Puck p)
        {
            if (p.Last < 0) return;
            for (int i = 0; i < Tokens; i++)
            {
                ref var k = ref Token[i];
                const float reach = Rules.TokenRadius + Rules.PuckRadius;
                if (k.Kind == Power.None || (p.At - k.At).sqrMagnitude > reach * reach) continue;
                Mallet[p.Last].Hold = k.Kind;
                Say(Happening.Taken, k.At, p.Last, (int)k.Kind);
                k = default;
            }
        }

        void Goal(int index, int end)
        {
            int scorer = Rival(end);
            Puck[index].On = false;
            Score[scorer]++;
            Say(Happening.Goal, new Vector2(Puck[index].At.x, Rules.HalfLength * (end == 0 ? -1f : 1f)), scorer, Puck[index].Vel.magnitude);
            if (Golden || Score[scorer] >= Rules.GoalsToWin) { Win(scorer); return; }
            if (PucksOn > 0) return; // others still out: play on
            conceded = end;
            Phase = Phase.Goal; PhaseTime = Rules.GoalSeconds;
            Split = 0f; Ghost = 0f;
        }
    }
}
