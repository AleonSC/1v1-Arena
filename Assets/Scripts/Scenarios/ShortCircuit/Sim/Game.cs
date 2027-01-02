using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Rc.Sim
{
    /// <summary>What has just happened. Who is one of the two.</summary>
    public enum Ev
    {
        /// <summary>They look at another car (N), or have settled on it.</summary>
        Look, Ready,
        /// <summary>N: 3, 2, 1, and 0 for green.</summary>
        Light,
        /// <summary>N: which battery.</summary>
        Battery,
        /// <summary>The boost comes on.</summary>
        Boost,
        Jump,
        /// <summary>N: 1 if it cost them speed.</summary>
        Land,
        /// <summary>Two cars touch. At: where. N: how hard, 0 to 3. Who: the one that did it.</summary>
        Bump,
        /// <summary>Against something that doesn't give way.</summary>
        Thud,
        Cat,
        /// <summary>Against the ball.</summary>
        Kick,
        Splash,
        /// <summary>Somebody has to put the car back.</summary>
        Lost,
        /// <summary>Over the line. N: how many laps are done.</summary>
        Lap,
        /// <summary>This one has won, or -1.</summary>
        Finish,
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
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.Finish); Who = what >> 4 & 1; N = Mathf.Clamp((what >> 5) - 1, -1, 99);
            t.Do(ref At);
        }
    }

    public enum Phase { Pick, Count, Race, Over }

    /// <summary>
    /// Two remote control cars and the track they race on, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two
    /// remotes always give the same race: the only dice are thrown before it begins, for the cat.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Track Track;
        public readonly Car[] Cars = { new Car(0), new Car(1) };
        public readonly Cat Cat;
        /// <summary>For each battery, how long until it is back.</summary>
        public readonly float[] Gone;
        public Vector2 Ball, BallVel;
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public Phase Phase { get; private set; }
        /// <summary>For how many steps this phase has been going on.</summary>
        public int Since { get; private set; }
        public float Age => Since * Rules.Frame;
        /// <summary>Seconds since green, and until time is up.</summary>
        public float Time => Phase == Phase.Race ? Age : Phase == Phase.Over ? ended : 0f;
        public float Left => Mathf.Max(0f, Rules.RaceFor - Time);
        public bool Over => Phase == Phase.Over;
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        float ended;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. Who has won, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        public Game(int seed, int place)
        {
            Track = Track.Of(Mathf.Clamp(place, 0, Track.Count - 1));
            var dice = new Dice(seed);
            Cat = new Cat(dice, Track);
            Gone = new float[Track.Batteries.Length];
            Ball = Track.BallAt;
            bool swap = dice.Next(2) == 1; // who starts on which side
            for (int p = 0; p < 2; p++)
            {
                var c = Cars[p];
                c.Model = p == 0 ? Model.Buggy : Model.Rally;
                c.Boost = Rules.BoostStart;
                c.Far = -1.3f; // behind the line, and out from under the backyard's banner
                Set(c, c.Far, p == 0 != swap ? 0.45f : -0.45f);
            }
        }

        void Tell(Ev kind, int who, int n, Vector2 at)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        /// <summary>Stands it on the track.</summary>
        void Set(Car c, float along, float left)
        {
            Track.At(along, left, out c.Pos, out var way);
            c.At = Track.Index(along);
            c.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            c.Vel = Vector2.zero; c.Spin = c.High = c.Up = c.Wheel = 0f;
            c.Fast = c.Slides = c.Flies = false;
        }

        // ---------------------------------------------------------------- what there is to know

        /// <summary>Who is ahead, or -1.</summary>
        public int First => Mathf.Abs(Cars[0].Far - Cars[1].Far) < 0.02f ? -1 : Cars[0].Far > Cars[1].Far ? 0 : 1;
        /// <summary>Which lap they are in, from 1 on.</summary>
        public int LapOf(int p) => Mathf.Clamp(Cars[p].Laps + 1, 1, Rules.Laps);
        public bool OnTrack(Car c) => Mathf.Abs(Track.Aside(c.Pos, c.At)) < Track.Wide * 0.5f + 0.08f;

        // ---------------------------------------------------------------- one step

        void Turn(Phase to) { if (Phase == Phase.Race) ended = Age; Phase = to; Since = 0; }

        public void Step(Stick a, Stick b)
        {
            Tick++; Since++;
            const float dt = Rules.Frame;
            switch (Phase)
            {
                case Phase.Pick:
                    Pick(Cars[0], a); Pick(Cars[1], b);
                    if (Cars[0].Ready && Cars[1].Ready || Age >= Rules.PickFor) { Cars[0].Ready = Cars[1].Ready = true; Turn(Phase.Count); }
                    return;
                case Phase.Count:
                    Cars[0].Held = a; Cars[1].Held = b;
                    for (int p = 0; p < 2; p++) Cars[p].Wheel = Mathf.MoveTowards(Cars[p].Wheel, -Cars[p].Held.Steer, 8f * dt);
                    for (int n = 3; n >= 0; n--) if (Since == Mathf.RoundToInt((Rules.CountFor - n * 0.9f) / dt)) Tell(Ev.Light, 0, n, Vector2.zero);
                    if (Age >= Rules.CountFor) Turn(Phase.Race);
                    return;
            }
            for (int i = 0; i < Gone.Length; i++) Gone[i] = Mathf.Max(0f, Gone[i] - dt);
            Move(Cars[0], a, dt);
            Move(Cars[1], b, dt);
            Meet();
            Roll(dt);
            for (int p = 0; p < 2; p++) Around(Cars[p]);
            if (Over || Led >= 0) return;
            bool one = Cars[0].Laps >= Rules.Laps, two = Cars[1].Laps >= Rules.Laps;
            if (!one && !two && Age < Rules.RaceFor) return;
            Winner = one != two ? (one ? 0 : 1) : First;
            Turn(Phase.Over);
            Tell(Ev.Finish, Mathf.Max(0, Winner), Winner < 0 ? 0 : 1, Vector2.zero);
        }

        void Pick(Car c, Stick s)
        {
            var was = c.Held;
            c.Held = s;
            if (c.Ready) return;
            int by = (s.Right && !was.Right ? 1 : 0) - (s.Left && !was.Left ? 1 : 0);
            if (by != 0) { c.Model = (Model)(((int)c.Model + by + 3) % 3); Tell(Ev.Look, c.Who, (int)c.Model, Vector2.zero); }
            if (s.Ok && !was.Ok) { c.Ready = true; Tell(Ev.Ready, c.Who, (int)c.Model, Vector2.zero); }
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        void Move(Car c, Stick s, float dt)
        {
            c.Held = s;
            c.T += dt; c.Safe = Mathf.Max(0f, c.Safe - dt);
            if (Over) { s = default; s.Brake = c.Pace > 0.3f ? 0.35f : 0f; }
            var kit = c.Kit;
            if (c.Act == Act.Fetched)
            {
                c.Fast = c.Slides = false;
                if (c.T >= Rules.FetchFor) { c.Act = Act.Drive; c.Safe = 0.6f; }
                return;
            }
            if (c.Act == Act.Dizzy)
            {
                s = default;
                if (c.T >= Rules.DizzyFor) c.Act = Act.Drive;
            }

            var ahead = c.Ahead;
            var left = Track.Left(ahead);
            float on = Vector2.Dot(c.Vel, ahead), across = Vector2.Dot(c.Vel, left);
            bool off = !OnTrack(c), mud = !c.Flies && Track.InMud(c.Pos), bumps = !c.Flies && Track.OnBumps(c.At);

            float top = kit.Top, pull = kit.Pull, hold = kit.Hold * Track.Hold;
            if (off) { top *= kit.Rough; hold *= 0.8f; }
            if (mud) { top *= kit.Mud; hold *= 0.55f; }
            if (bumps) top *= kit.Bumps;

            // Boost
            bool fast = s.Boost && c.Boost > (c.Fast ? 0f : 0.05f) && c.Act == Act.Drive;
            if (fast && !c.Fast) Tell(Ev.Boost, c.Who, 0, c.Pos);
            c.Fast = fast;
            if (fast) { c.Boost = Mathf.Max(0f, c.Boost - dt / Rules.BoostFor); top *= Rules.BoostTop; pull *= Rules.BoostPull; }

            c.Wheel = Mathf.MoveTowards(c.Wheel, -s.Steer, 9f * dt);
            if (c.Flies)
            {
                c.Slides = false;
                c.Boost = Mathf.Min(1f, c.Boost + Rules.BoostAir * dt);
                c.Spin = Mathf.MoveTowards(c.Spin, c.Wheel * 40f, 300f * dt);
            }
            else if (c.Act == Act.Dizzy)
            {
                c.Slides = true;
                on = Mathf.MoveTowards(on, 0f, 6f * dt); across = Mathf.MoveTowards(across, 0f, 6f * dt);
            }
            else
            {
                // Pedals
                if (fast) s.Gas = 1f;
                if (s.Brake > 0.05f && s.Gas < 0.5f) on = on > 0.1f ? Mathf.Max(0f, on - Rules.Brake * s.Brake * dt) : Mathf.MoveTowards(on, -Rules.Back * s.Brake, 6f * dt);
                else if (s.Gas > 0.05f) { if (on < top) on = Mathf.Min(top, on + pull * s.Gas * Mathf.Clamp(1.25f - on / top, 0.12f, 1f) * dt); }
                else on = Mathf.MoveTowards(on, 0f, Rules.Roll * dt);
                if (on > top) on = Mathf.Max(top, on - (on - top) * 3f * dt - 1.2f * dt);

                // Steering. A slide turns it in sharper, and holds less
                float fastness = Mathf.Abs(on);
                c.Slides = s.Drift && on > Rules.DriftFrom && Mathf.Abs(c.Wheel) > 0.15f;
                float turn = c.Wheel * kit.Turn * Mathf.Min(1f, fastness / 1.5f) * Mathf.Lerp(1f, 0.80f, fastness / 6f) * (on < 0f ? -1f : 1f);
                if (c.Slides) { turn *= Rules.DriftTurn; hold *= Rules.DriftHold; if (Mathf.Abs(across) > 0.7f) c.Boost = Mathf.Min(1f, c.Boost + Rules.BoostDrift * dt); }
                c.Spin = Mathf.MoveTowards(c.Spin, turn, 1700f * dt);
                across = Mathf.MoveTowards(across, 0f, (hold + Mathf.Abs(across) * 2f) * dt);
            }
            c.Vel = ahead * on + left * across;
            c.Yaw = Mathf.Repeat(c.Yaw + c.Spin * dt + 180f, 360f) - 180f;
            if (c.Vel.sqrMagnitude < 1e-6f) c.Vel = Vector2.zero;

            Go(c, mud, dt);
        }

        /// <summary>To where it is going, up and down, and into whatever stands there.</summary>
        void Go(Car c, bool wasMud, float dt)
        {
            float was = Track.Height(c.Pos, c.Vel, out _);
            var to = c.Pos + c.Vel * dt;
            float ground = Track.Height(to, c.Vel, out float slope);
            if (ground > c.High + 0.10f && ground > was + 0.05f)
            {
                // The side of a ramp, or its end
                if (c.Vel.sqrMagnitude > 1f) Tell(Ev.Thud, c.Who, 0, c.Pos);
                c.Vel *= -Rules.Wall; to = c.Pos + c.Vel * dt; ground = Track.Height(to, c.Vel, out slope);
            }
            c.Pos = to;
            if (!c.Flies)
            {
                if (ground < c.High - 0.06f)
                {
                    c.Flies = true;
                    if (c.Up > 0.4f || c.High > 0.25f) Tell(Ev.Jump, c.Who, 0, c.Pos);
                }
                else { c.High = ground; c.Up = Mathf.Max(0f, slope); }
            }
            if (c.Flies)
            {
                c.Up -= Rules.Gravity * dt;
                c.High += c.Up * dt;
                if (c.High <= ground)
                {
                    float hard = -c.Up;
                    c.High = ground; c.Up = 0f; c.Flies = false;
                    if (hard > 2.2f) { bool costs = c.Kit.Lands < 1f; if (costs) c.Vel *= c.Kit.Lands; Tell(Ev.Land, c.Who, costs ? 1 : 0, c.Pos); }
                }
            }
            if (!wasMud && !c.Flies && c.Vel.sqrMagnitude > 1f && Track.InMud(c.Pos)) Tell(Ev.Splash, c.Who, 0, c.Pos);

            // How far along the track that is
            int before = c.At;
            c.At = Track.Near(c.Pos, before);
            int by = c.At - before;
            if (by > Track.Points / 2) by -= Track.Points; else if (by < -Track.Points / 2) by += Track.Points;
            c.Far += by * Track.Step;
            // Far is in whole points; the line is between two of them
            if (!Over && c.Far >= (c.Laps + 1) * Track.Long - 0.001f) { c.Laps++; Tell(Ev.Lap, c.Who, c.Laps, c.Pos); }
            if (Mathf.Abs(Track.Aside(c.Pos, c.At)) < Track.Wide * 0.5f + Rules.Far && (c.Pos - Track.P[c.At]).sqrMagnitude < 9f) return;
            Tell(Ev.Lost, c.Who, 0, c.Pos);
            float far = c.Far;
            Set(c, c.At * Track.Step, 0f);
            c.Far = far; c.Act = Act.Fetched; c.T = 0f;
        }

        // ---------------------------------------------------------------- into each other

        /// <summary>Two cars are four circles.</summary>
        void Meet()
        {
            Car a = Cars[0], b = Cars[1];
            if (a.Act == Act.Fetched || b.Act == Act.Fetched || Mathf.Abs(a.High - b.High) > Rules.High * 0.8f) return;
            if ((a.Pos - b.Pos).sqrMagnitude > 1f) return;
            float deep = 0f; Vector2 way = default, spot = default;
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector2 p = a.Pos + a.Ahead * (Rules.Half * i), q = b.Pos + b.Ahead * (Rules.Half * k), off = q - p;
                    float d = off.magnitude, into = Rules.Body * 2f - d;
                    if (into <= deep) continue;
                    deep = into; way = d > 1e-4f ? off / d : Vector2.right; spot = (p + q) * 0.5f;
                }
            if (deep <= 0f) return;
            float ma = a.Kit.Mass, mb = b.Kit.Mass, all = ma + mb;
            a.Pos -= way * (deep * mb / all); b.Pos += way * (deep * ma / all);
            float fast = Vector2.Dot(a.Vel - b.Vel, way);
            if (fast <= 0f) return;
            float push = (1f + Rules.Bounce) * fast * ma * mb / all;
            bool byA = Vector2.Dot(a.Vel, way) > Vector2.Dot(b.Vel, -way);
            a.Vel -= way * (push / ma); b.Vel += way * (push / mb);
            // Off the middle, it turns them
            a.Spin += Cross(spot - a.Pos, -way) * push / ma * 220f; b.Spin += Cross(spot - b.Pos, way) * push / mb * 220f;
            if (fast > 0.8f) Tell(Ev.Bump, byA ? 0 : 1, Mathf.Clamp((int)(fast / 1.6f), 0, 3), spot);
        }

        /// <summary>Everything else a car can run into, or pick up.</summary>
        void Around(Car c)
        {
            if (c.Act == Act.Fetched) return;
            foreach (var b in Track.Blocks) if (c.High < 0.45f && Against(c, new Vector2(b.x, b.y), b.z, out float fast) && fast > 0.8f) Tell(Ev.Thud, c.Who, 0, c.Pos);
            if (Track.HasCat)
            {
                Cat.At(Time, out var at, out var way, out _);
                bool hit = false; float hard = 0f;
                for (int i = -1; i <= 1; i += 2) if (Against(c, at + way * (Rules.CatHalf * i), Rules.CatWide, out float fast)) { hit = true; hard = Mathf.Max(hard, fast); }
                if (hit && c.Safe <= 0f && hard > 0.9f && !Over)
                {
                    c.Act = Act.Dizzy; c.T = 0f; c.Safe = Rules.SafeFor;
                    c.Spin = (Cross(c.Ahead, at - c.Pos) > 0f ? -1f : 1f) * 620f;
                    Tell(Ev.Cat, c.Who, 0, at);
                }
            }
            if (Over) return;
            for (int i = 0; i < Gone.Length; i++)
            {
                if (Gone[i] > 0f || c.High > 0.5f) continue;
                var at = Track.At(Track.Batteries[i].x, Track.Batteries[i].y);
                if ((at - c.Pos).sqrMagnitude > Rules.BatteryNear * Rules.BatteryNear) continue;
                Gone[i] = Rules.BatteryBack;
                c.Boost = Mathf.Min(1f, c.Boost + Rules.BoostBattery);
                Tell(Ev.Battery, c.Who, i, at);
            }
        }

        /// <summary>Keeps it out of a circle, and says how fast it went in.</summary>
        static bool Against(Car c, Vector2 at, float wide, out float fast)
        {
            fast = 0f; bool hit = false;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 p = c.Pos + c.Ahead * (Rules.Half * i), off = p - at;
                float d = off.magnitude, into = Rules.Body + wide - d;
                if (into <= 0f) continue;
                hit = true;
                var way = d > 1e-4f ? off / d : Vector2.right;
                c.Pos += way * into;
                float to = -Vector2.Dot(c.Vel, way);
                if (to <= 0f) continue;
                fast = Mathf.Max(fast, to);
                c.Vel += way * (to * (1f + Rules.Wall));
                c.Spin += Cross(p - c.Pos, way) * to * 160f;
            }
            return hit;
        }

        /// <summary>The ball, which rolls wherever it is pushed.</summary>
        void Roll(float dt)
        {
            if (!Track.HasBall) return;
            foreach (var c in Cars)
            {
                if (c.Act == Act.Fetched || c.High > 0.6f) continue;
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 off = Ball - c.Pos - c.Ahead * (Rules.Half * i);
                    float d = off.magnitude, into = Rules.Body + Rules.BallWide - d;
                    if (into <= 0f) continue;
                    var way = d > 1e-4f ? off / d : Vector2.up;
                    Ball += way * into;
                    float fast = Vector2.Dot(c.Vel - BallVel, way);
                    if (fast <= 0f) continue;
                    float m = c.Kit.Mass, all = m + Rules.BallMass;
                    BallVel += way * (1.7f * fast * m / all); c.Vel -= way * (1.7f * fast * Rules.BallMass / all);
                    if (fast > 0.8f) Tell(Ev.Kick, c.Who, 0, Ball);
                }
            }
            if (BallVel == Vector2.zero) return;
            Ball += BallVel * dt;
            BallVel *= 1f - Rules.BallRoll * dt;
            BallVel = Vector2.MoveTowards(BallVel, Vector2.zero, 0.25f * dt);
            foreach (var b in Track.Blocks) Off(new Vector2(b.x, b.y), b.z);
            // It stays where one can see it: not under the remote either
            if (Ball.x < -8.4f && BallVel.x < 0f || Ball.x > 8.4f && BallVel.x > 0f) BallVel.x *= -0.6f;
            if (Ball.y < -4.5f && BallVel.y < 0f || Ball.y > 4.6f && BallVel.y > 0f) BallVel.y *= -0.6f;
            Off(new Vector2(7.2f, -5.2f), 2.6f);
        }

        void Off(Vector2 at, float wide)
        {
            var off = Ball - at;
            float d = off.magnitude, into = Rules.BallWide + wide - d;
            if (into <= 0f) return;
            var way = d > 1e-4f ? off / d : Vector2.up;
            Ball += way * into;
            float to = -Vector2.Dot(BallVel, way);
            if (to > 0f) BallVel += way * (1.6f * to);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, since = Since, all = (int)Phase | Winner + 1 << 2;
            t.Do(ref tick); t.Do(ref since); t.Do(ref all); t.Do(ref ended);
            Tick = tick; Since = since; Phase = (Phase)(all & 3); Winner = Mathf.Clamp((all >> 2) - 1, -1, 1);
            foreach (var c in Cars) c.Sync(t);
            t.Open();
            for (int i = 0; i < Gone.Length; i++) t.Rare(ref Gone[i]);
            if (Track.HasBall) { t.Rare(ref Ball); t.Rare(ref BallVel); }
            t.Close();
            Moments.Sync(t);
        }
    }
}
