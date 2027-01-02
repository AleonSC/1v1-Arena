using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Chute.Sim
{
    public enum Phase { Ready, Fall, Open, Land, Done }

    /// <summary>What a player is doing. Only Free listens to all of the controls.</summary>
    public enum Doing { Free, Lunge, Roll, Tumble, Tug }

    public sealed class Diver
    {
        public Vector3 At, Going;
        /// <summary>Which way their camera looks, in degrees. Moves go by it.</summary>
        public float Yaw;
        /// <summary>0: spread out. 1: head first.</summary>
        public float Dive;
        public Doing Now;
        /// <summary>How long they've been at it, and how much longer it takes.</summary>
        public float Since, Left;
        public float LungeWait, RollWait;
        /// <summary>Nothing can touch them that long. And that long they can't take what they've just lost.</summary>
        public float Safe, Butter;
        /// <summary>Seconds they've had the parachute, in all.</summary>
        public float Held;
        /// <summary>Which way they lean, for the picture: x to their right, y ahead.</summary>
        public Vector2 Lean;
        /// <summary>What they held down in the last step.</summary>
        public Pad Pushed;
        public bool Able => Now == Doing.Free;

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Going); t.Do(ref Yaw); t.Do(ref Held);
            int now = (int)Now;
            t.Do(ref now);
            Now = (Doing)Mathf.Clamp(now, 0, (int)Doing.Tug);
            t.Open();
            t.Rare(ref Dive); t.Rare(ref Since); t.Rare(ref Left); t.Rare(ref LungeWait); t.Rare(ref RollWait); t.Rare(ref Safe); t.Rare(ref Butter); t.Rare(ref Lean);
            t.Rare(ref Pushed.Move); t.Rare(ref Pushed.Dive); t.Rare(ref Pushed.Grab); t.Rare(ref Pushed.InTime);
            t.Close();
        }
    }

    public sealed class Thing
    {
        public int Id;
        public Kind Kind;
        public Vector3 At, Going;
        /// <summary>Which way it faces, in degrees.</summary>
        public float Turn;
        /// <summary>Who has been hit by it or got past it: a bit each.</summary>
        public int Met;
        /// <summary>Whose way the wind blows it, as long as it's far below: 1 or 2. 0: nobody's.</summary>
        public int For;

        public void Sync(Tape t)
        {
            t.Do(ref At); t.Do(ref Going); t.Do(ref Turn);
            int all = Id | (int)Kind << 8 | Met << 12 | For << 14;
            t.Do(ref all);
            Id = all & 255; Kind = (Kind)Mathf.Min(all >> 8 & 15, (int)Kind.Count - 1); Met = all >> 12 & 3; For = all >> 14 & 3;
        }
    }

    /// <summary>
    /// Two people without a parachute, and a parachute. No scene objects, 60 steps a second. Everything really falls: what is on the
    /// ground stays there, and they come down to it at 200 km/h.
    /// </summary>
    public sealed class ChuteSim : ITold<Moment>
    {
        public const int Kept = 16;

        public readonly int Seed;
        /// <summary>The joiner's copy, that runs ahead of the host's: who gets it out of a struggle and who has won, only the host says.</summary>
        public bool Led;
        public int Tick { get; private set; }
        public float Time;
        public Phase Phase;
        /// <summary>Since the phase began.</summary>
        public float PhaseTime;
        /// <summary>0, 1, or -1: nobody had it.</summary>
        public int Winner = -1;
        public readonly Diver[] Divers = { new Diver(), new Diver() };

        // The parachute.
        public int Holder = -1;
        public Vector3 Pack, PackGoing;
        public float PackSpin;
        public int Buckles;
        /// <summary>How far the next one is, 0 to 1.</summary>
        public float Fasten;

        // Both have hold of it.
        /// <summary>Who grabbed, or -1 if there's no struggle. 1 on the scale: the one who grabbed has it. -1: the other keeps it.</summary>
        public int Grabber = -1;
        public float Tug, TugLeft, TugTurn;
        /// <summary>Neither had it before: both caught it at once.</summary>
        public bool Even;
        public readonly float[] SincePull = { 9f, 9f };
        Vector3 pair, pairGoing;

        public readonly List<Thing> Things = new List<Thing>();
        /// <summary>For tests: nothing turns up by itself.</summary>
        public bool Quiet;
        float nextThing;
        int made, layers;
        readonly List<Vector3> spots = new List<Vector3>();

        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        readonly Dice dice;
        float Any(float from, float to) => from + (to - from) * (float)dice.NextDouble();

        /// <summary>Where the two of them and the parachute wait, on the ramp of the plane. It flies towards +z, they jump out the back.</summary>
        public static readonly Vector3 PackSpot = new Vector3(0f, Rules.Top + 0.35f, -0.9f);
        public static Vector3 Spot(int who) => new Vector3(who == 0 ? 1.15f : -1.15f, Rules.Top + 0.9f, 1.2f);

        public ChuteSim(int seed)
        {
            Seed = seed;
            dice = new Dice(seed);
            for (int p = 0; p < 2; p++) { Divers[p].At = Spot(p); Divers[p].Yaw = 180f; }
            Pack = PackSpot;
            nextThing = 1.5f;
        }

        public void Tell(Happening kind, int who, Vector3 at, int what = 0) => Moments.Add(new Moment { Kind = kind, Who = who, What = what, At = at });

        public static Vector3 Way(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static float Toward(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        void Enter(Phase next) { Phase = next; PhaseTime = 0f; }

        /// <summary>Out of the plane, both at once.</summary>
        public void Jump()
        {
            Enter(Phase.Fall);
            for (int p = 0; p < 2; p++) { Divers[p].Going = new Vector3(p == 0 ? -1.2f : 1.2f, 2.5f, -9f); Divers[p].LungeWait = Rules.FirstLunge; }
            // It went first: they see it go.
            Pack = PackSpot + Rules.HeadStart;
            PackGoing = new Vector3(0f, -34f, -5f);
        }

        /// <summary>All of it, to the line or from it.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick, phase = (int)Phase;
            t.Do(ref tick); t.Do(ref phase);
            Tick = tick; Phase = (Phase)Mathf.Clamp(phase, 0, (int)Phase.Done);
            t.Do(ref Time); t.Do(ref PhaseTime); t.Do(ref Winner);
            foreach (var d in Divers) d.Sync(t);
            t.Do(ref Holder); t.Do(ref Pack); t.Do(ref PackGoing); t.Do(ref PackSpin); t.Do(ref Buckles); t.Do(ref Fasten);
            t.Do(ref Grabber); t.Do(ref Tug); t.Do(ref TugLeft); t.Do(ref TugTurn); t.Do(ref Even); t.Do(ref SincePull[0]); t.Do(ref SincePull[1]); t.Do(ref pair); t.Do(ref pairGoing);
            Winner = Mathf.Clamp(Winner, -1, 1); Holder = Mathf.Clamp(Holder, -1, 1); Grabber = Mathf.Clamp(Grabber, -1, 1);
            t.Do(ref nextThing); t.Do(ref made); t.Do(ref layers);
            dice.Sync(t);
            int things = Things.Count;
            t.Do(ref things);
            things = Mathf.Clamp(things, 0, 255);
            if (Things.Count > things) Things.RemoveRange(things, Things.Count - things);
            while (Things.Count < things) Things.Add(new Thing());
            foreach (var one in Things) one.Sync(t);
            Moments.Sync(t);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Pad a, Pad b, float dt)
        {
            Tick++;
            Divers[0].Pushed = a; Divers[1].Pushed = b;
            if (Phase == Phase.Ready) Jump();
            Time += dt; PhaseTime += dt;
            if (Phase >= Phase.Open) { After(dt); return; }

            Look(0, dt); Look(1, dt);
            Do(0, a, dt); Do(1, b, dt);
            if (Grabber >= 0) Struggle(a, b, dt); else Fly(dt);
            Drop(dt);
            if (Grabber < 0) { Lunges(); Catch(); }
            Clutter(dt);
            Buckle(dt);
            Ground();
        }

        /// <summary>What somebody keeps their eyes on: the parachute, or who is after it.</summary>
        public Vector3 Focus(int who) => Holder == who ? Divers[1 - who].At : Pack;

        void Look(int who, float dt)
        {
            var d = Divers[who];
            Vector3 to = Flat(Focus(who) - d.At);
            float far = to.magnitude;
            // Right above or below it, there is no way to look. And it comes round gently: moves go by it.
            if (far < 2.5f || d.Now == Doing.Tug) return;
            float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(d.Yaw, want);
            d.Yaw = Mathf.Repeat(d.Yaw + Mathf.Clamp(off * 3.5f, -150f, 150f) * Mathf.Clamp01((far - 2.5f) / 6f) * dt, 360f);
        }

        /// <summary>A player's own doing: where they want to go, and what the button does.</summary>
        void Do(int who, Pad pad, float dt)
        {
            var d = Divers[who];
            d.LungeWait = Mathf.Max(0f, d.LungeWait - dt); d.RollWait = Mathf.Max(0f, d.RollWait - dt);
            d.Safe = Mathf.Max(0f, d.Safe - dt); d.Butter = Mathf.Max(0f, d.Butter - dt);
            d.Since += dt;
            if (d.Now == Doing.Tug) return;
            if (d.Now != Doing.Free && (d.Left -= dt) <= 0f)
            {
                // A lunge that got nowhere leaves them hanging for a moment.
                bool missed = d.Now == Doing.Lunge;
                Set(d, missed ? Doing.Tumble : Doing.Free, missed ? Rules.Overshoot : 0f);
            }

            var move = Vector2.ClampMagnitude(pad.Move, 1f);
            if (!d.Able) move = Vector2.zero;
            Vector3 ahead = Way(d.Yaw), right = new Vector3(ahead.z, 0f, -ahead.x), wish = right * move.x + ahead * move.y;
            bool laden = Holder == who;
            if (d.Able && pad.Grab) { if (laden) Roll(who, wish); else Lunge(who, wish); }

            d.Dive = Mathf.MoveTowards(d.Dive, pad.Dive && d.Able ? 1f : 0f, dt * 4.5f);
            d.Lean = Vector2.Lerp(d.Lean, move, Toward(7f, dt));
            if (d.Now == Doing.Lunge || d.Now == Doing.Roll) return;

            float fall = laden ? Mathf.Lerp(Rules.SlowLaden, Rules.FastLaden, d.Dive) : Mathf.Lerp(Rules.Slow, Rules.Fast, d.Dive);
            if (!laden)
            {
                // Whoever is left far behind gets some help, up or down.
                float over = d.At.y - Pack.y, help = Mathf.Min(Mathf.Max(0f, Mathf.Abs(over) - Rules.CatchingFrom) * Rules.Catching, Rules.CatchingMost);
                fall += over > 0f ? help * d.Dive : -help * (1f - d.Dive);
            }
            if (d.Now == Doing.Tumble) fall = 52f;
            float glide = Mathf.Lerp(Rules.Glide, Rules.GlideDiving, d.Dive) * (laden ? Rules.Laden : 1f);
            Vector3 go = d.Going;
            float grip = d.Now == Doing.Tumble ? 0.7f : 2.3f;
            Vector3 level = Vector3.Lerp(Flat(go), wish * glide, Toward(grip, dt));
            // Straight out of the plane there's no air to lie on yet.
            float speed = Mathf.Lerp(go.y, -fall, Toward(Time < 4f ? 0.55f + 0.2f * Time : 1.9f, dt));
            d.Going = new Vector3(level.x, speed, level.z) + Wind(d.At) * dt;
        }

        /// <summary>Blows whoever strays back to where it all happens.</summary>
        static Vector3 Wind(Vector3 at)
        {
            Vector3 out_ = Flat(at);
            float far = out_.magnitude;
            return far <= Rules.Wide ? Vector3.zero : out_ / far * (-(far - Rules.Wide) * 4f);
        }

        static void Set(Diver d, Doing now, float seconds) { d.Now = now; d.Since = 0f; d.Left = seconds; }

        // ---------------------------------------------------------------- lunge and roll

        void Lunge(int who, Vector3 wish)
        {
            var d = Divers[who];
            if (d.LungeWait > 0f) return;
            var other = Divers[1 - who];
            Vector3 toPack = Pack - d.At, toThem = other.At - d.At, way;
            Vector3 with;
            if (toPack.magnitude < Rules.LungeFrom) { way = toPack; with = Holder >= 0 ? other.Going : PackGoing; }
            else if (Holder < 0 && toThem.magnitude < Rules.LungeFrom) { way = toThem; with = other.Going; }
            else { way = wish.sqrMagnitude > 0.05f ? wish : Way(d.Yaw); with = new Vector3(0f, d.Going.y, 0f); }
            if (way.sqrMagnitude < 0.01f) way = Vector3.down;
            // Along with what it's after, and at it.
            d.Going = with + way.normalized * Rules.LungeSpeed;
            d.LungeWait = Rules.LungeEvery;
            Set(d, Doing.Lunge, Rules.LungeTime);
            Tell(Happening.Lunged, who, d.At);
        }

        void Roll(int who, Vector3 wish)
        {
            var d = Divers[who];
            if (d.RollWait > 0f) return;
            if (wish.sqrMagnitude < 0.05f)
            {
                Vector3 from = Flat(d.At - Divers[1 - who].At);
                wish = from.sqrMagnitude > 0.1f ? new Vector3(from.z, 0f, -from.x).normalized : Way(d.Yaw + 90f);
            }
            d.Going = new Vector3(0f, d.Going.y, 0f) + wish.normalized * Rules.RollSpeed;
            d.RollWait = Rules.RollEvery;
            Set(d, Doing.Roll, Rules.RollTime);
            Tell(Happening.Rolled, who, d.At);
        }

        /// <summary>Whom a lunge has reached. Both are looked at before anything happens, so that it's the same for either.</summary>
        void Lunges()
        {
            Diver a = Divers[0], b = Divers[1];
            float near = (a.At - b.At).magnitude;
            bool first = a.Now == Doing.Lunge, second = b.Now == Doing.Lunge;
            if (near > Rules.LungeHit || !first && !second) return;
            if (Holder < 0)
            {
                // Neither has it: a shoulder in the ribs.
                bool hitB = first && b.Safe <= 0f, hitA = second && a.Safe <= 0f;
                Vector3 apart = near > 0.05f ? (b.At - a.At) / near : Vector3.right;
                if (hitB) Knock(1, apart, Rules.Shoved, Happening.Shoved);
                if (hitA) Knock(0, -apart, Rules.Shoved, Happening.Shoved);
                if (hitB && !hitA) Set(a, Doing.Free, 0f);
                if (hitA && !hitB) Set(b, Doing.Free, 0f);
                return;
            }
            int who = 1 - Holder;
            Diver d = Divers[who], other = Divers[Holder];
            if (d.Now != Doing.Lunge || other.Safe > 0f) return;
            if (other.Now == Doing.Roll)
            {
                Set(d, Doing.Tumble, Rules.Whiff);
                Tell(Happening.Whiffed, who, d.At);
                return;
            }
            // On the joiner's screen it's only a grab once the host says so. Until then they see it coming, as long as the host would,
            // and can still roll out of it: see Slipped.
            if (Led && who == 0) { d.Going = other.Going; return; }
            Grapple(who, false);
        }

        /// <param name="by">Whom it is told of, if it isn't them.</param>
        void Knock(int who, Vector3 way, float seconds, Happening told, int what = 0, int by = -1)
        {
            var d = Divers[who];
            d.Going = new Vector3(way.x * 11f, d.Going.y + way.y * 6f, way.z * 11f);
            Set(d, Doing.Tumble, seconds);
            d.Safe = seconds * 0.8f;
            Tell(told, by < 0 ? who : by, d.At, what);
        }

        // ---------------------------------------------------------------- the parachute

        void Drop(float dt)
        {
            if (Holder >= 0 && Grabber < 0) { var d = Divers[Holder]; Pack = d.At; PackGoing = d.Going; d.Held += dt; return; }
            if (Grabber >= 0) return;
            // It flutters down by itself, now here, now there.
            float t = Time * 0.8f + Seed % 97;
            var drift = new Vector3(Mathf.Sin(t) + 0.6f * Mathf.Sin(t * 1.7f + 1f), 0f, Mathf.Cos(t * 0.9f) + 0.6f * Mathf.Sin(t * 2.1f)) * 4f;
            Vector3 level = Vector3.Lerp(Flat(PackGoing), drift, Toward(0.9f, dt));
            PackGoing = new Vector3(level.x, Mathf.Lerp(PackGoing.y, -Rules.Loose, Toward(Time < 4f ? 0.55f + 0.2f * Time : 1.4f, dt)), level.z) + Wind(Pack) * dt;
            Pack += PackGoing * dt;
            PackSpin += dt * 260f;
        }

        bool Within(int who) { var d = Divers[who]; return (d.At - Pack).magnitude < Rules.Reach && d.Butter <= 0f && (d.Now == Doing.Free || d.Now == Doing.Lunge); }

        void Catch()
        {
            if (Holder >= 0) return;
            bool a = Within(0), b = Within(1);
            if (!a && !b) return;
            Buckles = 0; Fasten = 0f;
            if (a && b) { Holder = 1; Grapple(0, true); return; }
            Holder = a ? 0 : 1;
            var d = Divers[Holder];
            if (d.Now == Doing.Lunge) Set(d, Doing.Free, 0f);
            d.RollWait = Rules.RollSoon;
            Tell(Happening.Caught, Holder, Pack);
        }

        void Lose(Vector3 kick)
        {
            if (Holder < 0) return;
            Divers[Holder].Butter = Rules.Dropped;
            Tell(Happening.Lost, Holder, Pack);
            Holder = -1; Buckles = 0; Fasten = 0f;
            PackGoing = kick;
        }

        void Buckle(float dt)
        {
            if (Holder < 0 || Grabber >= 0 || !Divers[Holder].Able) return;
            Fasten += dt / Rules.Fasten;
            if (Fasten < 1f) return;
            if (Led && Buckles == Rules.Buckles - 1) { Fasten = 1f; return; }
            Fasten = 0f;
            Buckles++;
            Tell(Happening.Buckled, Holder, Pack, Buckles);
            if (Buckles >= Rules.Buckles) Open(Holder);
        }

        void Unbuckle()
        {
            Fasten = 0f;
            if (Buckles == 0) return;
            Buckles--;
            Tell(Happening.Unbuckled, Holder, Pack, Buckles);
        }

        // ---------------------------------------------------------------- both have hold of it

        void Grapple(int who, bool even)
        {
            Grabber = who; Even = even;
            Tug = even ? 0f : Rules.Surprise - Rules.PerBuckle * Buckles;
            TugLeft = Rules.TugTime;
            Diver d = Divers[who], other = Divers[1 - who];
            pair = even ? Pack : other.At;
            pairGoing = (d.Going + other.Going) * 0.5f;
            Vector3 from = Flat(d.At - pair);
            if (from.sqrMagnitude < 0.01f) from = -Way(d.Yaw);
            TugTurn = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
            for (int p = 0; p < 2; p++) { Set(Divers[p], Doing.Tug, 0f); SincePull[p] = 9f; Divers[p].Dive = 0f; }
            Tell(Happening.Grappled, who, pair);
        }

        void Struggle(Pad a, Pad b, float dt)
        {
            TugLeft -= dt;
            if (Slipped(a, b)) return;
            bool decided = Led && (TugLeft <= 0f || Mathf.Abs(Tug) >= 1f); // as far as the joiner can tell: the host will say
            // Both steer: into whatever is on the other one's side.
            Vector3 wish = Vector3.zero;
            for (int p = 0; p < 2; p++)
            {
                var pad = p == 0 ? a : b;
                var move = Vector2.ClampMagnitude(pad.Move, 1f);
                Vector3 ahead = Way(Divers[p].Yaw), right = new Vector3(ahead.z, 0f, -ahead.x);
                wish += (right * move.x + ahead * move.y) * 0.5f;
                SincePull[p] += dt;
                if (!pad.Grab || decided || TugLeft > Rules.TugTime - Rules.TugReady || SincePull[p] < Rules.PullEvery) continue;
                SincePull[p] = 0f;
                Tug += p == Grabber ? Rules.Pull : -Rules.Pull;
                Tell(Happening.Tugged, p, Divers[p].At);
            }
            Vector3 level = Vector3.Lerp(Flat(pairGoing), wish * Rules.TugGlide, Toward(2f, dt));
            pairGoing = new Vector3(level.x, Mathf.Lerp(pairGoing.y, -Rules.TugFall, Toward(1.5f, dt)), level.z) + Wind(pair) * dt;
            pair += pairGoing * dt;
            TugTurn = Mathf.Repeat(TugTurn + Rules.TugSpin * dt, 360f);
            Pack = pair; PackGoing = pairGoing;
            Pose();
            if (Led) { Tug = Mathf.Clamp(Tug, -1f, 1f); TugLeft = Mathf.Max(0f, TugLeft); return; }
            if (Tug >= 1f || Tug <= -1f || TugLeft <= 0f) Settle(Tug > 0.001f || Even && Mathf.Abs(Tug) <= 0.001f && dice.Next(2) == 0 ? Grabber : 1 - Grabber);
        }

        /// <summary>
        /// The joiner sees a lunge a moment after the host has made it. If they rolled before it reached them on their own screen, then
        /// that counts: they come loose again. Nothing is lost by it, tugs don't count yet.
        /// </summary>
        bool Slipped(Pad a, Pad b)
        {
            int who = 1 - Grabber;
            if (Even || !(who == 0 ? a : b).InTime || TugLeft < Rules.TugTime - Rules.RollLate) return false;
            int from = Grabber;
            Grabber = -1;
            Set(Divers[who], Doing.Free, 0f);
            Divers[who].RollWait = 0f;
            Vector2 move = Vector2.ClampMagnitude((who == 0 ? a : b).Move, 1f);
            Vector3 ahead = Way(Divers[who].Yaw);
            Roll(who, new Vector3(ahead.z, 0f, -ahead.x) * move.x + ahead * move.y);
            Set(Divers[from], Doing.Tumble, Rules.Whiff);
            Tell(Happening.Whiffed, from, Divers[from].At);
            return true;
        }

        void Pose()
        {
            Vector3 arm = Way(TugTurn) * Rules.TugArm;
            for (int p = 0; p < 2; p++) { var d = Divers[p]; d.At = pair + (p == Grabber ? arm : -arm); d.Going = pairGoing; }
        }

        /// <summary>One of them gets it, the other a boot.</summary>
        void Settle(int who, bool clean = true)
        {
            int loser = 1 - who;
            bool ripped = who == Grabber, even = Even;
            Vector3 apart = Flat(Divers[loser].At - pair).normalized;
            Grabber = -1; Even = false;
            Set(Divers[who], Doing.Free, 0f);
            Divers[who].Safe = Rules.Safe;
            if (ripped || even) { Holder = who; Buckles = 0; Fasten = 0f; } else Unbuckle();
            Divers[who].RollWait = Rules.RollSoon;
            if (clean) Knock(loser, apart + Vector3.up * 0.4f, Rules.Kicked, ripped || even ? Happening.Ripped : Happening.KickedOff, by: who);
        }

        // ---------------------------------------------------------------- what's in the way

        void Fly(float dt)
        {
            foreach (var d in Divers) d.At += d.Going * dt;
        }

        void Clutter(float dt)
        {
            nextThing -= dt;
            float low = Mathf.Min(Divers[0].At.y, Divers[1].At.y), high = Mathf.Max(Divers[0].At.y, Divers[1].At.y);
            if (nextThing <= 0f && !Quiet && low > Rules.Line + Rules.Ahead * 0.6f) { Layer(low - Rules.Ahead); nextThing = Rules.LayerEvery * Any(0.8f, 1.2f); }
            for (int i = Things.Count - 1; i >= 0; i--)
            {
                var t = Things[i];
                if (t.For > 0) Blow(t, dt);
                t.At += t.Going * dt;
                if (t.At.y > high + 60f || t.At.y < 5f) { Things.RemoveAt(i); continue; }
                for (int p = 0; p < 2; p++) Meet(t, p);
            }
        }

        /// <summary>
        /// There's always one that comes straight at somebody. It makes up its mind a second and a half before they meet: time enough
        /// to get out of its way.
        /// </summary>
        void Blow(Thing t, float dt)
        {
            var d = Divers[t.For - 1];
            float closing = t.Going.y - d.Going.y, when = (d.At.y - t.At.y) / Mathf.Max(closing, 5f);
            if (when < Rules.MadeUp) { t.For = 0; return; }
            Vector3 to = Flat(d.At + d.Going * Mathf.Min(when, 1.5f) - t.At - t.Going * when);
            t.At += Vector3.ClampMagnitude(to, Rules.Blown) * dt;
        }

        /// <summary>A layer of things at one height, with ways through. One of them is always right where somebody is headed.</summary>
        void Layer(float y)
        {
            Vector3 a = Flat(Divers[0].At + Divers[0].Going), b = Flat(Divers[1].At + Divers[1].Going);
            Vector3 middle = (a - b).magnitude < 30f ? (a + b) * 0.5f : dice.Next(2) == 0 ? a : b;
            int whose = dice.Next(2);
            Vector3 first = (whose == 0 ? a : b) + new Vector3(Any(-3f, 3f), 0f, Any(-3f, 3f));
            int theme = layers++ == 0 ? 2 : dice.Next(10), many = theme < 5 ? 4 : 7;
            spots.Clear();
            for (int i = 0; i < many && Things.Count < Rules.Most - 5; i++)
            {
                var kind = theme < 3 ? Kind.Goose : theme < 5 ? (i < 2 || dice.Next(2) == 0 ? Kind.Balloon : Kind.Goose) : theme == 5 && i == 0 ? Kind.Blimp : Kind.Cow + dice.Next(4);
                float room = kind == Kind.Goose ? 5f : kind == Kind.Blimp ? 13f : Rules.Size(kind) + 1f;
                Vector3 at = first;
                for (int tries = 0; tries < 12; tries++)
                {
                    if (i > 0) { float r = Rules.Spread * Mathf.Sqrt(Any(0f, 1f)), w = Any(0f, 360f); at = middle + Way(w) * r; }
                    bool free = true;
                    foreach (var s in spots) free &= Flat(at - s).magnitude > s.y + room + 3.5f;
                    if (free) { Put(kind, new Vector3(at.x, y, at.z), i == 0 ? whose + 1 : 0); spots.Add(new Vector3(at.x, room, at.z)); break; }
                    if (i == 0) break;
                }
            }
        }

        void Put(Kind kind, Vector3 at, int whose)
        {
            float turn = Any(0f, 360f);
            Vector3 way = Way(turn), side = new Vector3(way.z, 0f, -way.x);
            if (kind == Kind.Goose)
            {
                // A wedge of them on their way south, that crosses their path just then.
                at -= way * (Rules.GooseSpeed * Rules.Ahead / 54f);
                for (int i = -2; i <= 2; i++) Add(Kind.Goose, at - way * (Mathf.Abs(i) * 2.4f) + side * (i * 2.7f) + Vector3.up * Any(-0.4f, 0.4f), way * Rules.GooseSpeed, turn).For = whose;
            }
            else if (Rules.Soft(kind)) Add(kind, at + Vector3.up * Any(-9f, 9f), way * (kind == Kind.Blimp ? 3f : 1f), turn).For = whose;
            // It fell out of something as well, but it falls flat: they come down on it.
            else Add(kind, at + Vector3.up * Any(-8f, 8f), new Vector3(0f, -Any(7f, 13f), 0f), turn).For = whose;
        }

        public Thing Add(Kind kind, Vector3 at, Vector3 going, float turn)
        {
            var t = new Thing { Id = made++ & 255, Kind = kind, At = at, Going = going, Turn = turn };
            Things.Add(t);
            return t;
        }

        /// <summary>How far somebody is from a thing's skin. Below 0: in it.</summary>
        public static float Gap(Thing t, Vector3 at)
        {
            Vector3 to = at - t.At;
            if (t.Kind == Kind.Blimp)
            {
                Vector3 along = Way(t.Turn);
                float a = Vector3.Dot(to, along);
                to += along * (a / Rules.BlimpLong - a);
            }
            return to.magnitude - Rules.Size(t.Kind) - Rules.Body;
        }

        void Meet(Thing t, int who)
        {
            int bit = 1 << who;
            if ((t.Met & bit) != 0) return;
            var d = Divers[who];
            float gap = Gap(t, d.At);
            if (gap > 0f)
            {
                // Past it by a hair.
                if (d.At.y < t.At.y - Rules.Size(t.Kind) && gap < Rules.NearMiss + (Rules.Soft(t.Kind) ? 0f : 0.6f)) { t.Met |= bit; if (d.Now != Doing.Tumble) Tell(Happening.Close, who, t.At, (int)t.Kind); }
                return;
            }
            if (Rules.Soft(t.Kind)) { Bounce(t, who); return; }
            if (Led && Grabber >= 0) return;
            if (d.Safe > 0f) return;
            t.Met |= bit;
            Vector3 off = Flat(d.At - t.At);
            off = off.sqrMagnitude > 0.01f ? off.normalized : Way(t.Turn);
            t.Going += new Vector3(-off.x * 4f, -6f, -off.z * 4f);
            if (Grabber >= 0) Settle(1 - who, false);
            else if (Holder == who) { if (Buckles > 0) Unbuckle(); else Lose(new Vector3(-off.x * 5f, d.Going.y + 9f, -off.z * 5f)); }
            Knock(who, off, Rules.Tumble, Happening.Hit, (int)t.Kind);
        }

        void Bounce(Thing t, int who)
        {
            var d = Divers[who];
            Vector3 up = (d.At - t.At).normalized;
            up = (up + Vector3.up * 0.6f).normalized;
            var go = new Vector3(up.x * 12f, Mathf.Max(up.y, 0.35f) * Rules.Boing, up.z * 12f);
            if (Grabber >= 0) { if (pairGoing.y > 0f) return; pairGoing = go; pair += up * 0.5f; Pose(); t.Met |= 3; }
            else
            {
                if (d.Going.y > 0f) return;
                d.Going = go;
                d.At += up * 0.5f;
                if (d.Now == Doing.Lunge) Set(d, Doing.Free, 0f);
            }
            Tell(Happening.Bounced, who, d.At, (int)t.Kind);
        }

        // ---------------------------------------------------------------- the ground, and what comes of it

        void Ground()
        {
            if (Phase != Phase.Fall || Led) return;
            if (Holder >= 0 && Divers[Holder].At.y < Rules.Line)
            {
                int who = Grabber < 0 ? Holder : Tug > 0f ? Grabber : 1 - Grabber;
                if (Grabber >= 0) Settle(who);
                Open(who);
                return;
            }
            if (Divers[0].At.y < Rules.TooLow && Divers[1].At.y < Rules.TooLow) { Winner = -1; Enter(Phase.Land); Tell(Happening.Landed, 2, Flat(Divers[0].At)); }
        }

        void Open(int who)
        {
            Winner = who; Holder = who;
            Set(Divers[who], Doing.Free, 0f);
            Set(Divers[1 - who], Doing.Tumble, 99f);
            Enter(Phase.Open);
            Tell(Happening.Opened, who, Divers[who].At);
        }

        void After(float dt)
        {
            if (Phase == Phase.Open)
            {
                Diver up = Divers[Winner], down = Divers[1 - Winner];
                up.Dive = Mathf.MoveTowards(up.Dive, 0f, dt * 3f); up.Since += dt; down.Since += dt;
                up.Going = Vector3.Lerp(up.Going, new Vector3(0f, -7f, 0f), Toward(PhaseTime < 0.25f ? 0.5f : 3.2f, dt));
                down.Going = Vector3.Lerp(down.Going, new Vector3(0f, -58f, 0f), Toward(1f, dt));
                foreach (var d in Divers) d.At += d.Going * dt;
                foreach (var t in Things) t.At += t.Going * dt;
                Pack = up.At; PackGoing = up.Going;
                if (PhaseTime > Rules.OpenTime) { Enter(Phase.Land); Tell(Happening.Landed, 1 - Winner, Flat(down.At)); }
            }
            else if (Phase == Phase.Land && PhaseTime > Rules.LandTime) Enter(Phase.Done);
        }
    }
}
