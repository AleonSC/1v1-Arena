using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Neon.Sim
{
    /// <summary>What has just happened. N is which ball it was, unless it says otherwise.</summary>
    public enum Ev
    {
        /// <summary>A ball left a hand. Way is where it goes.</summary>
        Throw,
        /// <summary>Off a wall. Way is where the wall looks.</summary>
        Bounce,
        /// <summary>It has had its walls, and goes out.</summary>
        Fizz,
        Pick,
        /// <summary>Their own ball came back to them.</summary>
        Back,
        /// <summary>Caught out of the air: whoever threw it loses a light.</summary>
        Catch,
        /// <summary>Knocked back with the ball in their hand.</summary>
        Bat,
        Hit,
        /// <summary>That was the last light.</summary>
        Out,
        /// <summary>N is the Act.</summary>
        Dodge, Plant,
        /// <summary>One is about to go right past them.</summary>
        Coming,
        /// <summary>And it has.</summary>
        Close,
        /// <summary>Kept too long: the ball goes over to the other side.</summary>
        Lost, Drop,
        Rush, Sudden, Won,
        /// <summary>Pressed throw without a ball.</summary>
        Empty,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At, Way;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N << 6;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.Empty); Who = what >> 5 & 1; N = what >> 6 & 15;
            t.Open(); t.Rare(ref At); t.Rare(ref Way); t.Close();
        }
    }

    /// <summary>
    /// Dodgeball in a glass box, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two sticks
    /// always give the same game.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Runner[] R = { new Runner(0), new Runner(1) };
        public readonly Pose[] Poses = { new Pose(), new Pose() };
        public readonly Ball[] Balls = new Ball[Rules.MostBalls];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 20;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        /// <summary>Seconds left on the clock.</summary>
        public float Left { get; private set; } = Rules.Seconds;
        public bool Rushed { get; private set; }
        /// <summary>Level when time was up: the next one wins.</summary>
        public bool Sudden { get; private set; }
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. What comes to them can be foreseen. Whether the
        /// other one is hit or catches it can't, so a ball that gets to them waits there for the host's word; and so does the end.
        /// -1: this is the host's.
        /// </summary>
        public int Led = -1;

        uint dice;
        readonly float[] sinceSlow = { 9f, 9f };
        readonly bool[] outNow = new bool[2];

        public Game(int seed)
        {
            dice = (uint)seed * 2654435761u + 1u;
            for (int i = 0; i < 2; i++)
            {
                R[i].Pos = new Vector2(0f, -5.4f * R[i].Face);
                R[i].Stride = i * 0.4f;
            }
            for (int k = 0; k < Balls.Length; k++)
            {
                Balls[k].Who = -1;
                Balls[k].State = k < Rules.Balls ? Is.Loose : Is.Away;
                Balls[k].Stay = k < Rules.Balls ? 0f : 1e6f; // not before the rush
                Balls[k].Pos = new Vector3((k - 1) * 2.4f, Court.Low.y, 0f);
            }
            for (int i = 0; i < 2; i++) Stance.Set(R[i], Poses[i]);
        }

        float Roll() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 16777216f; }
        void Tell(Ev kind, int who, int n, Vector3 at, Vector3 way = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, Way = way };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            Clock(dt);
            Move(R[0], a, dt);
            Move(R[1], b, dt);
            for (int i = 0; i < 2; i++) Stance.Set(R[i], Poses[i]);
            for (int k = 0; k < Balls.Length; k++)
                switch (Balls[k].State)
                {
                    case Is.Live: if (!Balls[k].Waits) Fly(k, dt); break;
                    case Is.Loose: Lie(k, dt); break;
                    case Is.Away: Return(k, dt); break;
                }
            for (int i = 0; i < 2; i++) Hands(R[i], dt);
            for (int k = 0; k < Balls.Length; k++) if (Balls[k].State == Is.Held) Carry(k, dt);
            if (outNow[0] || outNow[1]) Finish(outNow[0] ? outNow[1] ? -1 : 1 : 0);
        }

        void Clock(float dt)
        {
            for (int i = 0; i < 2; i++) sinceSlow[i] += dt;
            if (Over) return;
            Left = Mathf.Max(0f, Left - dt);
            if (!Rushed && Left <= Rules.RushLeft)
            {
                Rushed = true;
                for (int k = Rules.Balls; k < Balls.Length; k++) { Balls[k].Side = k % 2; Balls[k].Stay = 0.3f * (k - Rules.Balls); }
                Tell(Ev.Rush, 0, 0, Vector3.zero);
            }
            if (Left > 0f || Led >= 0) return;
            if (R[0].Lights != R[1].Lights) { int loser = R[0].Lights < R[1].Lights ? 0 : 1; Lose(R[loser], R[loser].Lights, new Vector2(0f, -1f)); return; }
            if (Sudden) { Finish(-1); return; }
            Sudden = true;
            Left = Rules.Overtime;
            R[0].Lights = R[1].Lights = 1;
            Tell(Ev.Sudden, 0, 0, Vector3.zero);
        }

        void Finish(int winner)
        {
            if (Over || Led >= 0) return;
            Over = true;
            Winner = winner;
            foreach (var r in R) { r.Winding = false; r.Swing = 0f; }
            Tell(Ev.Won, Mathf.Max(0, winner), 0, Vector3.zero);
        }

        // ---------------------------------------------------------------- the two

        void Move(Runner r, Stick s, float dt)
        {
            bool pressed = s.Dodge && !r.Held.Dodge, asked = s.Throw && !r.Held.Throw;
            r.Held = s;
            r.T += dt;
            r.SincePress += dt; r.SinceThrow += dt; r.SinceCatch += dt; r.SinceDodge += dt; r.SinceHit += dt;
            r.Safe = Mathf.Max(0f, r.Safe - dt); r.Rest = Mathf.Max(0f, r.Rest - dt); r.Hot = Mathf.Max(0f, r.Hot - dt);
            r.Yaw = Mathf.Clamp(s.Yaw, -Rules.WidestYaw, Rules.WidestYaw); r.Pitch = Mathf.Clamp(s.Pitch, Rules.Lowest, Rules.Highest);
            if (asked && r.Ball < 0 && r.Standing && r.SinceThrow > 0.3f) Tell(Ev.Empty, r.Who, 0, r.Root);

            // The moment the button goes down the hands are out; too early, and they have to come back first
            if (r.Ready && r.SincePress > Rules.Catch) { r.Ready = false; r.Rest = Rules.Rest; }
            if (pressed && r.Standing && r.Rest <= 0f && !r.Ready) { r.Ready = true; r.SincePress = 0f; }

            var move = Vector2.ClampMagnitude(s.Move, 1f);
            Vector2 want = Vector2.zero;
            float push = Rules.Push;
            switch (r.Act)
            {
                case Act.Stand:
                    if (pressed && r.SinceDodge > Rules.Again)
                    {
                        if (move.sqrMagnitude > 0.09f) { Dodge(r, Mathf.Abs(move.x) >= Mathf.Abs(move.y) ? Act.Dive : move.y > 0f ? Act.Slide : Act.Flip, move.normalized); break; }
                        Plant(r);
                    }
                    want = r.Mine(move) * Rules.Run * (r.Winding || r.Swing > 0f ? Rules.Drawn : 1f) * (move.y < -0.3f ? 0.88f : 1f);
                    break;
                case Act.Plant:
                    push = Rules.Push * 2f;
                    if (!s.Dodge) { Change(r, Act.Stand); r.Lean = r.LeanVel = Vector2.zero; break; }
                    if (move.y < 0.3f) r.Sprung = false;
                    if (move.y > 0.6f && Mathf.Abs(move.x) < 0.6f && !r.Sprung && r.T > 0.05f) { r.Sprung = true; Dodge(r, Act.Hop, Vector2.zero); }
                    break;
                case Act.Dive: case Act.Slide: case Act.Flip: case Act.Hop:
                    float lasts = Runner.Lasts(r.Act), u = r.T / lasts, far = r.Act == Act.Dive ? Rules.DiveFar : r.Act == Act.Slide ? Rules.SlideFar : r.Act == Act.Flip ? Rules.FlipFar : 0f;
                    want = r.Mine(r.Way) * (far / lasts * 1.8f * Mathf.Pow(Mathf.Max(0f, 1f - u), 0.8f));
                    push = 400f;
                    if (r.T >= lasts) { r.SinceDodge = 0f; if (s.Dodge) Plant(r); else Change(r, Act.Stand); }
                    break;
                case Act.Down: case Act.Out:
                    want = r.Mine(r.Way) * (Rules.Knock / 0.45f * 1.6f * Mathf.Max(0f, 1f - r.T / 0.5f));
                    push = 400f;
                    if (r.Act == Act.Down && r.T >= Rules.DownFor) Change(r, Act.Stand);
                    break;
            }
            Sway(r, move, dt);
            r.Vel = Vector2.MoveTowards(r.Vel, want, push * dt);
            r.Pos += r.Vel * dt;
            const float wide = Rules.HalfWide - 0.42f, near = Rules.Line, long_ = Rules.HalfLong - 0.45f;
            r.Pos = new Vector2(Mathf.Clamp(r.Pos.x, -wide, wide), r.Who == 0 ? Mathf.Clamp(r.Pos.y, -long_, -near) : Mathf.Clamp(r.Pos.y, near, long_));

            // What the legs do
            var flow = r.Act == Act.Stand ? r.Mine(r.Vel) / Rules.Run : Vector2.zero;
            r.Flow = Vector2.Lerp(r.Flow, flow, 1f - Mathf.Exp(-dt * 16f));
            float fast = Mathf.Clamp01(r.Flow.magnitude);
            r.Stride = Mathf.Repeat(r.Stride + dt * Mathf.Lerp(0.28f, 2.6f, Mathf.Min(1f, fast * 3f)) , 1f);

            // And the arm
            if (r.Ball >= 0 && r.Standing && r.Swing <= 0f && !Over)
            {
                if (s.Throw) { r.Winding = true; r.Charge = r.Hot > 0f ? 1f : Mathf.Min(1f, r.Charge + dt / Rules.WindUp); }
                else if (r.Winding) { r.Winding = false; r.Swing = Rules.Release; }
            }
            r.Arm = Mathf.MoveTowards(r.Arm, r.Winding || r.Swing > 0f ? 1f : 0f, dt * 9f);
        }

        static void Change(Runner r, Act to) { r.Act = to; r.T = 0f; }

        void Plant(Runner r)
        {
            Change(r, Act.Plant);
            r.Lean = r.LeanVel = Vector2.zero;
            r.Sprung = r.Held.Move.y > 0.3f;
            Tell(Ev.Plant, r.Who, 0, r.Root);
        }

        void Dodge(Runner r, Act how, Vector2 way)
        {
            Change(r, how);
            r.Way = way;
            r.Lean = r.LeanVel = Vector2.zero;
            Tell(Ev.Dodge, r.Who, (int)how, r.Root, r.Turn * new Vector3(way.x, 0f, way.y));
        }

        /// <summary>The body goes where the stick is, on a spring, for as long as it can keep its balance.</summary>
        static void Sway(Runner r, Vector2 move, float dt)
        {
            if (r.Act != Act.Plant) { r.Strain = Mathf.Max(0f, r.Strain - dt * 0.9f); if (r.Strain < 0.35f) r.Wobbly = false; return; }
            var to = new Vector2(move.x, Mathf.Min(0f, move.y));
            if (r.Wobbly) to *= 0.15f;
            const float w = Rules.LeanSpring;
            r.LeanVel += ((to - r.Lean) * (w * w) - r.LeanVel * (1.7f * w)) * dt; // a little past it, and back
            r.Lean += r.LeanVel * dt;
            float much = r.Lean.magnitude;
            r.Strain = Mathf.Clamp01(r.Strain + (much > 0.35f ? dt / Rules.Balance : -dt * 0.9f));
            if (r.Strain >= 1f) r.Wobbly = true; else if (r.Strain < 0.35f) r.Wobbly = false;
        }

        /// <summary>Where a ball leaves the hand.</summary>
        public Vector3 Muzzle(int who)
        {
            var r = R[who];
            var from = r.Act == Act.Stand ? r.Root + r.Turn * (Quaternion.Euler(0f, r.Yaw * 0.6f, 0f) * new Vector3(0.18f, 0f, 0.2f)) + Vector3.up * 1.5f : Poses[who].Heart;
            return Court.Inside(from + r.Aim * 0.45f);
        }

        /// <summary>A throw that nearly hits is bent a little, so that it does: straight or off a wall, whichever it is nearest to.</summary>
        public Vector3 Helped(int who, Vector3 from, Vector3 way)
        {
            var other = Poses[1 - who];
            if (!R[1 - who].Standing) return way;
            Vector3 spot = Vector3.Lerp(other.At[Stance.Hips], other.Heart, 0.6f);
            if (Court.Near(from, way, 2, spot, out _, out _) > Rules.HelpNear) return way;
            float best = float.MaxValue;
            var found = way;
            Vector3 right = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, right);
            const int n = 4;
            for (int x = -n; x <= n; x++)
                for (int y = -n; y <= n; y++)
                {
                    float a = x * Rules.Help / n, b = y * Rules.Help / n;
                    if (a * a + b * b > Rules.Help * Rules.Help * 1.01f) continue;
                    var w = (way + right * Mathf.Tan(a * Mathf.Deg2Rad) + up * Mathf.Tan(b * Mathf.Deg2Rad)).normalized;
                    float off = Court.Near(from, w, 2, spot, out _, out _) + (Mathf.Abs(a) + Mathf.Abs(b)) * 0.004f;
                    if (off < best) { best = off; found = w; }
                }
            return found;
        }

        public float Speed(float charge) => Mathf.Lerp(Rules.Slow, Rules.Fast, charge) * (Rushed ? Rules.RushSpeed : 1f);
        public static int Walls(float charge) => Mathf.RoundToInt(Mathf.Lerp(Rules.Bounces, Rules.MoreBounces, charge));

        void Hands(Runner r, float dt)
        {
            if (r.Swing <= 0f) return;
            r.Swing -= dt;
            if (r.Swing > 0f || r.Ball < 0) return;
            r.Swing = 0f;
            ref var b = ref Balls[r.Ball];
            Vector3 from = Muzzle(r.Who), way = Helped(r.Who, from, r.Aim);
            b.State = Is.Live; b.Pos = from; b.Vel = way * Speed(r.Charge); b.Who = r.Who; b.Left = Walls(r.Charge); b.Hits = 0; b.Age = 0f; b.Stay = 0f; b.Power = r.Charge;
            Tell(Ev.Throw, r.Who, r.Ball, from, b.Vel);
            r.Ball = -1; r.Charge = 0f; r.SinceThrow = 0f; r.Hot = 0f; r.Arm = 0f;
        }

        // ---------------------------------------------------------------- balls

        void Fly(int k, float dt)
        {
            ref var b = ref Balls[k];
            b.Age += dt;
            int parts = Mathf.Max(1, Mathf.CeilToInt(b.Vel.magnitude * dt / 0.12f));
            for (int n = 0; n < parts; n++)
            {
                int met = Court.Fly(ref b.Pos, ref b.Vel, dt / parts, out var at, out var normal);
                if (met > 0)
                {
                    b.Hits += met; b.Left -= met;
                    if (b.Left < 0)
                    {
                        b.State = Is.Loose; b.Vel *= 0.3f; b.Stay = 0f;
                        Tell(Ev.Fizz, Mathf.Max(0, b.Who), k, at, normal);
                        return;
                    }
                    b.Vel *= Mathf.Min(Rules.Livelier, Rules.Fastest / b.Vel.magnitude);
                    Tell(Ev.Bounce, Mathf.Max(0, b.Who), k, at, normal);
                }
                if (Over) continue;
                Mind(k);
                if (Balls[k].State != Is.Live || Balls[k].Waits) return;
            }
        }

        /// <summary>A ball in the air, and whoever is near it.</summary>
        void Mind(int k)
        {
            ref var b = ref Balls[k];
            int thrower = Mathf.Max(0, b.Who);
            var own = R[thrower];
            // It has been all the way round: whoever threw it takes it back
            if (b.Hits > 0 && b.Age > 0.3f && own.Ball < 0 && own.Standing && (b.Pos - Poses[thrower].Heart).magnitude < 0.75f)
            {
                Take(own, k);
                own.SinceCatch = 0f; own.Grab = b.Pos;
                Tell(Ev.Back, thrower, k, b.Pos);
                return;
            }
            var r = R[1 - thrower];
            var pose = Poses[r.Who];
            if (!r.Standing) return;
            Vector3 to = pose.Heart - b.Pos;
            float far = to.magnitude;
            if (far > 3f) return;
            if (r.Ready && r.SincePress <= Rules.Catch && (far < Rules.Reach || Stance.Reach(pose, b.Pos, out _) < Rules.Radius + 0.12f))
            {
                if (Led >= 0 && Led != r.Who) b.Waits = true; else if (r.Ball < 0) Catch(r, k); else Bat(r, k);
                return;
            }
            if (r.Safe > 0f) return;
            float off = Stance.Reach(pose, b.Pos, out _) - Rules.Radius;
            if (off < -0.01f) { if (Led >= 0 && Led != r.Who) b.Waits = true; else Hit(r, k); return; }
            if (!r.Dodging && !r.Leaning) return;
            bool nearing = Vector3.Dot(to, b.Vel) > 0f;
            if (nearing && far < 2.3f && sinceSlow[r.Who] > 2.4f && Court.Distance(pose.Heart, b.Pos, b.Pos + b.Vel.normalized * 3f) < 0.8f) { sinceSlow[r.Who] = 0f; Tell(Ev.Coming, r.Who, k, b.Pos, b.Vel); }
            if (!nearing && off < Rules.Close && b.Age > 0.05f && r.SinceClose(k, Tick)) Tell(Ev.Close, r.Who, k, b.Pos, b.Vel);
        }

        void Take(Runner r, int k)
        {
            ref var b = ref Balls[k];
            b.State = Is.Held; b.Who = r.Who; b.Stay = 0f; b.Side = r.Who; b.Vel = Vector3.zero;
            r.Ball = k; r.Charge = 0f; r.Winding = false; r.Swing = 0f;
        }

        void Catch(Runner r, int k)
        {
            var thrower = R[1 - r.Who];
            var at = Balls[k].Pos;
            Take(r, k);
            r.SinceCatch = 0f; r.Grab = at; r.Ready = false; r.Rest = 0.15f; r.Hot = Rules.Hot;
            Tell(Ev.Catch, r.Who, k, at);
            if (thrower.Act != Act.Out) Lose(thrower, 1, new Vector2(0f, -1f), true);
        }

        void Bat(Runner r, int k)
        {
            ref var b = ref Balls[k];
            float speed = Mathf.Min(Rules.Fastest, Mathf.Max(Rules.Fast, b.Vel.magnitude * 1.08f));
            Vector3 to = Poses[1 - r.Who].Heart - b.Pos;
            b.Vel = to.normalized * speed; b.Who = r.Who; b.Left = Rules.Bounces; b.Hits = 0; b.Age = 0f; b.Power = 1f;
            r.Ready = false; r.Rest = 0.15f; r.SinceThrow = 0f;
            Tell(Ev.Bat, r.Who, k, b.Pos, b.Vel);
        }

        void Hit(Runner r, int k)
        {
            ref var b = ref Balls[k];
            Vector3 vel = b.Vel, at = b.Pos;
            b.State = Is.Loose; b.Stay = 0f;
            b.Vel = new Vector3(vel.x * -0.12f, 3.6f, vel.z * -0.16f);
            Tell(Ev.Hit, r.Who, k, at, vel);
            var way = r.Mine(new Vector2(vel.x, vel.z));
            Lose(r, 1, way.sqrMagnitude > 0.01f ? way.normalized : Vector2.down);
        }

        /// <summary>So many lights fewer. on their feet: they were caught out, not hit.</summary>
        void Lose(Runner r, int many, Vector2 way, bool standing = false)
        {
            r.Lights = Mathf.Max(0, r.Lights - Mathf.Max(1, many));
            r.SinceHit = 0f;
            if (r.Lights > 0 && standing) return;
            Change(r, r.Lights > 0 ? Act.Down : Act.Out);
            r.Way = way;
            r.Safe = Rules.DownFor + Rules.SafeFor;
            r.Ready = r.Winding = false; r.Swing = r.Charge = r.Arm = 0f; r.Lean = r.LeanVel = Vector2.zero;
            if (r.Ball >= 0)
            {
                ref var b = ref Balls[r.Ball];
                b.State = Is.Loose; b.Pos = Court.Inside(Poses[r.Who].Ball); b.Stay = 0f;
                var side = r.Mine(new Vector2(-way.y, way.x)) * 1.6f;
                b.Vel = new Vector3(side.x, 3f, side.y);
                r.Ball = -1;
            }
            if (r.Lights > 0) return;
            outNow[r.Who] = true;
            Tell(Ev.Out, r.Who, 0, Poses[r.Who].Heart, r.Turn * new Vector3(way.x, 0f, way.y));
        }

        /// <summary>One that has gone out: it falls, rolls, and is there for the taking.</summary>
        void Lie(int k, float dt)
        {
            ref var b = ref Balls[k];
            b.Vel.y -= Rules.Gravity * dt;
            b.Pos += b.Vel * dt;
            for (int c = 0; c < 3; c++)
            {
                float low = Court.Low[c], high = Court.High[c];
                if (b.Pos[c] >= low && b.Pos[c] <= high) continue;
                b.Pos[c] = Mathf.Clamp(b.Pos[c], low, high);
                b.Vel[c] *= c == 1 ? -0.6f : -0.7f;
                if (c == 1 && Mathf.Abs(b.Vel.y) < 0.9f) b.Vel.y = 0f;
            }
            if (b.Pos.y <= Court.Low.y + 0.01f) { float slow = Mathf.Exp(-dt * 1.3f); b.Vel.x *= slow; b.Vel.z *= slow; }
            if (Over) return;

            // Whoever is nearest picks it up
            int who = -1;
            float best = Rules.PickUp;
            for (int i = 0; i < 2; i++)
            {
                var r = R[(i + Tick) % 2]; // both just as near: now the one, now the other
                if (r.Ball >= 0 || !r.Standing || r.SinceThrow < 0.25f || b.Pos.y > 1.6f) continue;
                float far = (new Vector2(b.Pos.x, b.Pos.z) - r.Pos).magnitude;
                if (far < best) { best = far; who = r.Who; }
            }
            if (who >= 0) { Take(R[who], k); Tell(Ev.Pick, who, k, b.Pos); return; }

            int side = b.Pos.z < 0f ? 0 : 1;
            if (Mathf.Abs(b.Pos.z) < 0.4f) b.Stay = 0f;
            else if (side != b.Side) { b.Side = side; b.Stay = 0f; }
            else if ((b.Stay += dt) > Rules.Lie) Leave(k);
        }

        void Carry(int k, float dt)
        {
            ref var b = ref Balls[k];
            b.Pos = Poses[Mathf.Max(0, b.Who)].Ball;
            if (!Over && (b.Stay += dt) > Rules.Keep) Leave(k);
        }

        void Leave(int k)
        {
            ref var b = ref Balls[k];
            if (b.State == Is.Held) { var r = R[b.Who]; r.Ball = -1; r.Winding = false; r.Swing = r.Charge = 0f; }
            Tell(Ev.Lost, b.Side, k, b.Pos);
            b.State = Is.Away; b.Side = 1 - b.Side; b.Stay = Rules.Away; b.Vel = Vector3.zero;
        }

        void Return(int k, float dt)
        {
            ref var b = ref Balls[k];
            if ((b.Stay -= dt) > 0f || b.Stay < -1f) return;
            float x = (Roll() * 2f - 1f) * 2.6f, z = 2.2f + Roll() * 2.8f;
            b.State = Is.Loose; b.Who = -1; b.Stay = 0f; b.Hits = 0;
            b.Pos = new Vector3(x, Rules.High - 0.6f, b.Side == 0 ? -z : z);
            b.Vel = Vector3.zero;
            Tell(Ev.Drop, b.Side, k, b.Pos);
        }

        // ---------------------------------------------------------------- over the network

        public void Sync(Tape t)
        {
            int tick = Tick, bits = (Rushed ? 1 : 0) | (Sudden ? 2 : 0) | (Over ? 4 : 0), winner = Winner, low = (int)(dice & 0xFFFF), high = (int)(dice >> 16);
            float left = Left;
            t.Do(ref tick); t.Do(ref left); t.Do(ref bits); t.Do(ref winner); t.Do(ref low); t.Do(ref high); t.Do(ref sinceSlow[0]); t.Do(ref sinceSlow[1]);
            Tick = tick; Left = left; Rushed = (bits & 1) != 0; Sudden = (bits & 2) != 0; Over = (bits & 4) != 0; Winner = Mathf.Clamp(winner, -1, 1); dice = (uint)high << 16 | (uint)low;
            foreach (var r in R) r.Sync(t);
            for (int k = 0; k < Balls.Length; k++) Balls[k].Sync(t);
            Moments.Sync(t);
            if (!t.Writing) for (int i = 0; i < 2; i++) Stance.Set(R[i], Poses[i]);
        }
    }
}
