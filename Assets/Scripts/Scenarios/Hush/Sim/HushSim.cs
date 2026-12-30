using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>One of the two players.</summary>
    public sealed class Seat
    {
        public Vector2 At, Vel;
        public float Yaw, Pitch;
        public float Health = 100f;
        /// <summary>How much they have been noticed: at 1 the police have them.</summary>
        public float Heat;
        /// <summary>Seconds until the next bit of attention is forgotten.</summary>
        public float Hot;

        // The platform.
        /// <summary>0 = hands empty, 1 = the pistol is up under the coat.</summary>
        public float Ready;
        /// <summary>How far a shot may stray right now, in degrees.</summary>
        public float Stray = Rules.HipStill;
        public int Ammo = Rules.Magazine;
        public float Reload, Again, SinceShot = 9f, SinceHurt = 9f;
        public bool Bleeding, Hurrying;
        /// <summary>How far along a wound has been pressed, 0 to 1.</summary>
        public float Pressed;
        /// <summary>How many eyes are on them, and what a shot would hit: 0 nothing, 1 the rival, 2 somebody else, 3 something that breaks.</summary>
        public int Watchers, On;
        /// <summary>Whether they could knife the rival from behind now: 0 no, 1 but for somebody who is looking, 2 yes.</summary>
        public int Sneak;
        /// <summary>The furthest anybody has got with reporting them, and where a guard would look.</summary>
        public Tell Tell;
        public Vector2 Spot;

        // The train.
        public Act Act;
        /// <summary>Seconds into it.</summary>
        public float T;
        public float Breath = 1f;
        /// <summary>Cuts come from the right, then from the left. And which way they slip aside.</summary>
        public bool Left;
        public Vector2 Way;
        /// <summary>How many cuts in a row this is.</summary>
        public int Flurry;

        internal bool Landed, Fired, Pushed, Fluttered;
        internal float Slow = 1f, Buffer, BreathIn, SinceGuard = 9f, SinceRun = 9f;
        public bool Free => Act == Act.None || Act == Act.Guard;
    }

    /// <summary>Where a player on the platform looks from, over their right shoulder. The picture and the shots both go by this.</summary>
    public static class Sight
    {
        public const float Shoulder = 0.46f, High = 1.56f, Back = 2.05f, BackReady = 1.45f;

        /// <summary>Beside the head. Shots only care about what is in front of this.</summary>
        public static Vector3 Pivot(Vector2 at, float yaw)
        {
            Vector3 head = Geo.Up(at, High), right = Geo.Up(Geo.RightOf(yaw), 0f);
            float room = Station.WallHit(head, right) - 0.16f;
            return head + right * Mathf.Clamp(room, 0.05f, Shoulder);
        }

        public static Vector3 Eye(Vector2 at, float yaw, float pitch, float ready)
        {
            var from = Pivot(at, yaw);
            var back = -Geo.Way(yaw, pitch);
            float far = Mathf.Lerp(Back, BackReady, ready);
            return from + back * Mathf.Max(0.1f, Mathf.Min(far, Station.WallHit(from, back) - 0.18f));
        }

        /// <summary>The muzzle, under the coat at hip height.</summary>
        public static Vector3 Muzzle(Vector2 at, float yaw) => Geo.Up(at + Geo.RightOf(yaw) * 0.2f + Geo.Heading(yaw) * 0.34f, 1.16f);
    }

    /// <summary>
    /// The game itself, without anything on screen. First a gunfight on a crowded platform, in which being noticed loses as
    /// surely as being hit, or a knife from behind (see HushSim.Quiet.cs); then both get on the train, and it's knives (see HushSim.Train.cs).
    /// </summary>
    public sealed partial class HushSim
    {
        /// <summary>How many of the latest moments are kept.</summary>
        public const int Kept = 24;

        public readonly Seat[] Seats = { new Seat(), new Seat() };
        public readonly Crowd Crowd;
        public readonly int Seed;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        public float Time, Clock = Rules.Seconds;
        public Phase Phase;
        /// <summary>0: still going. 1 or 2: that player won. 3: a draw.</summary>
        public int Outcome;
        public How How;

        /// <summary>A bit for every lamp, machine and window that is broken.</summary>
        public int Broken;

        // Trains.
        public readonly float[] Passing = new float[Rules.Trains];
        /// <summary>The next one, or the one going through: Trains is the one that stops. TrainT: seconds until it's here, below 0 since it came.</summary>
        public int NextTrain;
        public float TrainT;
        /// <summary>The track it's on: -1 or 1.</summary>
        public int TrainSide = 1;
        public bool Loud;
        public bool LastTrainIn => NextTrain >= Rules.Trains && TrainT <= 0f;
        bool announced;
        int tick;

        readonly System.Random luck;
        readonly int firstSide;
        Pad[] pads = new Pad[2];

        public HushSim(int seed)
        {
            Seed = seed;
            luck = new System.Random(seed);
            firstSide = luck.Next(2) * 2 - 1;
            for (int i = 0; i < Rules.Trains; i++) Passing[i] = Rules.FirstTrain + Rules.TrainEvery * i + Roll(-Rules.TrainJitter, Rules.TrainJitter);
            for (int i = 0; i < 2; i++)
            {
                int end = i == 0 ? -1 : 1;
                Seats[i].At = new Vector2(end * -4.6f, end * 18.5f);
                Seats[i].Yaw = end < 0 ? 0f : 180f;
            }
            Crowd = new Crowd(this, luck);
            Schedule();
        }

        float Roll(float a, float b) => a + (b - a) * (float)luck.NextDouble();

        internal void Say(Happening kind, int who, int what, Vector3 at, Vector3 way = default) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way };

        void Finish(int winner, How how)
        {
            if (Outcome != 0) return;
            Outcome = winner < 0 ? 3 : winner + 1;
            How = how;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Pad a, Pad b, float dt)
        {
            pads[0] = a; pads[1] = b;
            Time += dt;
            if (Outcome == 0) Clock = Mathf.Max(0f, Clock - dt);
            foreach (var s in Seats) { s.SinceShot += dt; s.SinceHurt += dt; s.SinceRun = s.Hurrying ? 0f : s.SinceRun + dt; }

            if (Phase == Phase.Train) { Ride(dt); return; }
            Schedule();
            Crowd.Step(dt);
            if (Phase == Phase.Boarding || Outcome != 0) { foreach (var s in Seats) Stop(s, dt); }
            if (Phase == Phase.Boarding)
            {
                if (Clock <= Rules.TrainSeconds && Outcome == 0) GetOn();
                return;
            }
            if (Outcome != 0) return;

            for (int i = 0; i < 2; i++) Walk(Seats[i], pads[i], dt);
            Apart();
            Crowd.Watch(++tick);
            for (int i = 0; i < 2; i++) { Notice(i, dt); Seats[i].On = Meets(i); Seats[i].Sneak = Behind(i); }
            int hitA = Hands(0, dt), hitB = Hands(1, dt); // both, before anybody falls
            Judge(hitA, hitB);
            if (Outcome == 0) Quiet(dt);
            if (Outcome == 0 && Clock <= Rules.TrainSeconds + Rules.BoardingSeconds)
            {
                Phase = Phase.Boarding;
                Say(Happening.Boarding, 0, 0, Vector3.zero);
            }
        }

        /// <summary>Before the start: people wander, the players wait.</summary>
        public void Idle(float dt) { Crowd.Step(dt); }

        void Stop(Seat s, float dt) { s.Vel *= Mathf.Exp(-8f * dt); s.At = Station.Settle(s.At + s.Vel * dt); s.Hurrying = false; s.Ready = Mathf.Max(0f, s.Ready - dt * 4f); s.Sneak = 0; s.Tell = Tell.None; if (s.Act == Act.Cut) { if (How == How.Quiet) s.T += dt; else s.Act = Act.None; } }

        // ---------------------------------------------------------------- trains

        void Schedule()
        {
            float now = Rules.Seconds - Clock;
            if (NextTrain < Rules.Trains && now > Passing[NextTrain] + Rules.Roar) { NextTrain++; announced = false; Say(Happening.TrainGone, 0, NextTrain - 1, Vector3.zero); }
            bool last = NextTrain >= Rules.Trains;
            TrainT = (last ? Rules.StationSeconds - Rules.LastTrain : Passing[NextTrain]) - now;
            TrainSide = NextTrain % 2 == 0 ? firstSide : -firstSide;
            bool was = Loud;
            Loud = last ? TrainT <= 0f : TrainT <= -Rules.LoudFrom && TrainT >= -Rules.LoudTo;
            if (!announced && TrainT <= Rules.Warning)
            {
                announced = true;
                Say(last ? Happening.LastTrain : Happening.TrainComing, 0, NextTrain, new Vector3(TrainSide * 8.6f, 1.5f, 0f));
            }
            if (Loud && !was) foreach (var p in Crowd.All) if (p.Mood == Mood.Curious) p.Mood = Mood.Calm;
        }

        // ---------------------------------------------------------------- moving about

        void Walk(Seat s, Pad pad, float dt)
        {
            s.Yaw = Geo.Wrap(s.Yaw + pad.Look.x);
            s.Pitch = Mathf.Clamp(s.Pitch + pad.Look.y, -Rules.LookDown, Rules.LookUp);
            var move = Vector2.ClampMagnitude(pad.Move, 1f);
            bool pressing = pad.Press && s.Bleeding && !pad.Ready && s.Reload <= 0f;
            if (pressing) move = Vector2.zero;
            bool ready = pad.Ready && !pad.Hurry && !pressing;
            s.Ready = Mathf.MoveTowards(s.Ready, ready ? 1f : 0f, dt * 5f);
            float speed = pad.Hurry && move.y > -0.3f ? Rules.Hurry : ready ? Rules.ReadyWalk : Rules.Stroll;
            var want = (Geo.RightOf(s.Yaw) * move.x + Geo.Heading(s.Yaw) * move.y) * speed;
            if (s.Act == Act.Cut) want = Lunge(s, dt);
            s.Vel = Vector2.Lerp(s.Vel, want, 1f - Mathf.Exp(-Rules.Quickness * dt));
            s.At = Station.Settle(s.At + s.Vel * dt);
            s.Hurrying = s.Vel.magnitude > Rules.Stroll + 0.7f;

            // The faster they go, the wilder they shoot.
            float still = Mathf.Clamp01(1f - s.Vel.magnitude / 0.9f);
            float calm = Mathf.Lerp(Mathf.Lerp(Rules.HipStroll, Rules.HipStill, still), Mathf.Lerp(Rules.ReadyStroll, Rules.ReadyStill, still), s.Ready);
            if (s.Hurrying) calm = Rules.HurryStray;
            s.Stray = Mathf.MoveTowards(s.Stray, calm, (calm > s.Stray ? Rules.Loosen : Rules.Settle) * dt);

            s.Pressed = pressing ? s.Pressed + dt / Rules.PressTime : Mathf.Max(0f, s.Pressed - dt * 2f);
            if (s.Pressed >= 1f) { s.Pressed = 0f; s.Bleeding = false; s.Health = Mathf.Min(100f, s.Health + Rules.Mend); Say(Happening.Bandaged, Of(s), 0, Geo.Up(s.At, 1.2f)); }
        }

        int Of(Seat s) => s == Seats[0] ? 0 : 1;

        void Apart()
        {
            var d = Seats[1].At - Seats[0].At;
            float far = d.magnitude, least = Rules.Body * 2f;
            if (far >= least) return;
            var push = (far > 1e-4f ? d / far : new Vector2(0f, 1f)) * ((least - far) * 0.5f);
            Seats[0].At = Station.Settle(Seats[0].At - push); Seats[1].At = Station.Settle(Seats[1].At + push);
        }

        // ---------------------------------------------------------------- being noticed

        /// <summary>Adds to a player's attention. During a train nobody pays any.</summary>
        void Attract(int i, float much, bool even = false)
        {
            if (Loud && !even || much <= 0f || Outcome != 0) return;
            var s = Seats[i];
            float was = s.Heat;
            s.Heat = Mathf.Min(1f, s.Heat + much);
            s.Hot = Rules.ForgetWait;
            if (was < Rules.Warn && s.Heat >= Rules.Warn)
            {
                Say(Happening.Warned, i, 0, Geo.Up(s.At, 1.7f));
                foreach (var p in Crowd.All) if (p.Police && !p.Away) Crowd.Send(p, s.At);
            }
        }

        internal void Bumped(int seat, int person) { Say(Happening.Bump, seat, person, Geo.Up(Crowd.All[person].At, 1.3f)); Attract(seat, Rules.BumpCost); }

        static float Count(Person p) => p.Police ? Rules.PoliceCount : 1f;

        void Notice(int i, float dt)
        {
            var s = Seats[i];
            s.Watchers = 0;
            float much = 0f;
            foreach (var p in Crowd.All)
            {
                if (!p.Sighted(i)) continue;
                s.Watchers++;
                float d = (p.At - s.At).magnitude, k = Count(p) * (1f + Rules.Keener * p.Noticed[i]);
                if (s.Hurrying) much += Rules.SeenHurry * k;
                if (s.Bleeding && d < Rules.BloodFar) much += Rules.SeenBlood * k;
                if (s.Ready > 0.5f && d < Rules.ReadyFar && Mathf.Abs(Geo.Wrap(Geo.YawOf(p.At - s.At) - s.Yaw)) < 80f) much += Rules.SeenReady * k;
            }
            if (much > 0f) Attract(i, much * dt);
            if (Crowd.Finds(i)) Attract(i, Rules.Found * dt, true);
            s.Hot = Mathf.Max(0f, s.Hot - dt);
            if (s.Hot <= 0f && s.Heat > 0f) s.Heat = Mathf.Max(0f, s.Heat - Rules.Forget * (s.Watchers == 0 ? 2f : 1f) * dt);
        }

        // ---------------------------------------------------------------- shooting

        /// <summary>What is under the mark in the middle of a player's view, and where: see Seat.On. which: the person or the fixture.</summary>
        public int Under(int i, out Vector3 at, out int which)
        {
            var s = Seats[i];
            var way = Geo.Way(s.Yaw, s.Pitch);
            var eye = Sight.Eye(s.At, s.Yaw, s.Pitch, s.Ready);
            float skip = Mathf.Max(0f, Vector3.Dot(Sight.Pivot(s.At, s.Yaw) - eye, way)) + 0.25f;
            var from = eye + way * skip;
            float t = Cast(i, from, way, out int on, out which);
            at = from + way * Mathf.Max(t, 0.8f);
            return on;
        }

        /// <summary>From the middle of the body, so that nobody shoots through a pillar they lean on, to what is under the mark.</summary>
        Vector3 Line(int i, out Vector3 from)
        {
            var s = Seats[i];
            Under(i, out var aim, out _);
            from = Geo.Up(s.At, MuzzleHigh);
            var way = aim - from; var ahead = Geo.Way(s.Yaw, s.Pitch);
            return way.magnitude < 0.5f || Vector3.Dot(way.normalized, ahead) < 0.5f ? ahead : way.normalized;
        }
        const float MuzzleHigh = 1.16f;

        /// <summary>What a shot that doesn't stray would hit.</summary>
        int Meets(int i)
        {
            var way = Line(i, out var from);
            Cast(i, from, way, out int on, out _);
            return on;
        }

        /// <summary>What a shot by player i meets first. 0: a wall, 1: the rival, 2: somebody, 3: a fixture.</summary>
        float Cast(int i, Vector3 from, Vector3 way, out int on, out int which)
        {
            float t = Station.WallHit(from, way);
            on = 0; which = -1;
            for (int f = 0; f < Station.Fixtures.Length; f++)
            {
                if ((Broken >> f & 1) != 0) continue;
                float q = Station.FixtureHit(f, from, way);
                if (q < t + 0.05f) { t = q; on = 3; which = f; }
            }
            for (int k = 0; k < Crowd.All.Length; k++)
            {
                var p = Crowd.All[k];
                if (p.Away) continue;
                float q = Station.PersonHit(p.At, 0.21f, p.Sits ? 1.3f : Rules.Tall, from, way);
                if (q < t) { t = q; on = 2; which = k; }
            }
            float r = Station.PersonHit(Seats[1 - i].At, Rules.Body, Rules.Tall, from, way);
            if (r < t) { t = r; on = 1; which = 1 - i; }
            return t;
        }

        /// <summary>What the hands do. 1 if the rival was hit.</summary>
        int Hands(int i, float dt)
        {
            var s = Seats[i]; var pad = pads[i];
            bool pull = pad.Fire && !s.Fired;
            s.Fired = pad.Fire;
            s.Again = Mathf.Max(0f, s.Again - dt);
            if (s.Act == Act.Cut) return 0;
            if (pull && s.Sneak == 2 && s.Again <= 0f) { Draw(i); return 0; }
            if (s.Reload > 0f)
            {
                s.Reload -= dt;
                if (s.Reload <= 0f) { s.Reload = 0f; s.Ammo = Rules.Magazine; Say(Happening.Reloaded, i, 0, Geo.Up(s.At, 1.1f)); }
                return 0;
            }
            if (s.Ammo <= 0) { s.Reload = Rules.ReloadTime; Say(Happening.Reload, i, 0, Geo.Up(s.At, 1.1f)); return 0; }
            // A press just before the gun is ready again still counts.
            s.Buffer = pull ? 0.18f : Mathf.Max(0f, s.Buffer - dt);
            if (s.Buffer <= 0f || s.Again > 0f || s.Pressed > 0f && pad.Press) return 0;
            s.Buffer = 0f;
            return Shoot(i);
        }

        int Shoot(int i)
        {
            var s = Seats[i];
            var way = Line(i, out var from);
            // Somewhere in a cone.
            float off = s.Stray * Mathf.Sqrt((float)luck.NextDouble()) * Mathf.Deg2Rad, round = Roll(0f, 2f * Mathf.PI);
            var side = Vector3.Cross(Vector3.up, way).normalized; var up = Vector3.Cross(way, side);
            way = (way + (side * Mathf.Cos(round) + up * Mathf.Sin(round)) * Mathf.Tan(off)).normalized;
            s.Ammo--; s.Again = Rules.Again; s.SinceShot = 0f;
            s.Stray = Mathf.Min(Rules.MostStray, s.Stray + Rules.Kick);
            float t = Cast(i, from, way, out int on, out int which);
            var hit = from + way * t;
            Say(Happening.Shot, i, on, Sight.Muzzle(s.At, s.Yaw), hit);
            if (!Loud) Crowd.Hear(i);

            if (on == 0) { Say(Happening.HitWall, i, 0, hit, way); return 0; }
            if (on == 3) { Smash(i, which); return 0; }
            if (on == 2)
            {
                Say(Happening.HitInnocent, i, which, hit, way);
                Crowd.Wound(which, s.At);
                Attract(i, Loud ? Rules.InnocentHit * 0.6f : Rules.InnocentHit, true);
                return 0;
            }
            bool counts = Seats[1 - i].SinceHurt > Rules.Lining;
            Say(Happening.HitRival, 1 - i, counts ? 1 : 0, hit, way);
            return counts ? 1 : 0;
        }

        /// <summary>Glass breaks, everybody looks that way, and whoever stands there is stared at.</summary>
        void Smash(int i, int which)
        {
            Broken |= 1 << which;
            var at = Station.Fixtures[which];
            Say(Happening.Smash, i, which, at);
            if (Loud) return;
            Crowd.Startle(Geo.Flat(at), Rules.TurnReach, Rules.CuriousTime);
            for (int k = 0; k < 2; k++) if ((Seats[k].At - Geo.Flat(at)).magnitude < Rules.SmashReach) Attract(k, Rules.SmashNear);
        }

        void Judge(int hitA, int hitB)
        {
            for (int i = 0; i < 2; i++)
            {
                if ((i == 0 ? hitB : hitA) == 0) continue;
                var s = Seats[i];
                s.Health = Mathf.Max(0f, s.Health - Rules.Bullet); s.SinceHurt = 0f; s.Bleeding = true; s.Pressed = 0f;
                s.Stray = Mathf.Min(Rules.MostStray, s.Stray + 3f);
                if (s.Act == Act.Cut) { s.Act = Act.None; s.Again = Rules.SneakRest; }
                if (s.Health < 1f) s.Health = 0f;
            }
            bool a = Seats[0].Health <= 0f, b = Seats[1].Health <= 0f;
            if (a || b)
            {
                for (int i = 0; i < 2; i++) if (Seats[i].Health <= 0f) { Seats[i].Act = Act.Down; Say(Happening.Down, i, 0, Geo.Up(Seats[i].At, 1f)); }
                Finish(a && b ? -1 : a ? 1 : 0, How.Shot);
                return;
            }
            a = Seats[0].Heat >= 1f; b = Seats[1].Heat >= 1f;
            if (!a && !b) return;
            for (int i = 0; i < 2; i++) if (i == 0 ? a : b) Say(Happening.Caught, i, 0, Geo.Up(Seats[i].At, 1.4f));
            Finish(a && b ? -1 : a ? 1 : 0, How.Caught);
        }
    }
}
