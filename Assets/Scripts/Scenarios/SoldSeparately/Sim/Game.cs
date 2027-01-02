using System.Collections.Generic;
using Den.Sim;
using Foresight;
using UnityEngine;

namespace Foam.Sim
{
    /// <summary>What has just happened. Who is whoever it happened to or who did it.</summary>
    public enum Ev
    {
        /// <summary>A dart has left. At is the muzzle, Way where it goes, N how many are left in the drum.</summary>
        Shot,
        /// <summary>Who was hit, and N is the limb.</summary>
        Hit,
        /// <summary>It is in the grass or against the fence. Way is how it came.</summary>
        Land,
        /// <summary>One is about to go right past them, and has.</summary>
        Coming, Close,
        /// <summary>The trigger, with nothing in the drum.</summary>
        Click,
        /// <summary>N is which: see Den.Sim.Dodge.</summary>
        Dodge, Duck,
        /// <summary>The blaster goes over to Who, and is there.</summary>
        Toss, Catch,
        /// <summary>N darts are in.</summary>
        Load,
        /// <summary>The turn begins, and it is over: N hits.</summary>
        Go, Done,
        /// <summary>Time ran out with N darts left.</summary>
        Slow,
        /// <summary>Level after all their turns: one more each.</summary>
        Tie, Won,
        /// <summary>A toy comes up out of the grass, and Who has shot it: N is which, see Prize.</summary>
        Rise, Prize,
        /// <summary>A trash can lid took it for Who.</summary>
        Block,
        /// <summary>The hit just before this one counted double, for Who.</summary>
        Double,
    }

    /// <summary>What a toy is good for. All but the lid are for whoever shot it, in this same turn; that one is for when the other one shoots.</summary>
    public enum Prize { None, Triple, Ammo, Double, Sprinkler, Lid }

    public struct Event { public Ev Kind; public int Who, N; public Vector3 At, Way; }

    /// <summary>The blaster goes over and is loaded; ten darts or as long as a turn lasts; the last ones land; it's all over.</summary>
    public enum Phase { Hand, Fire, Settle, Over }

    /// <summary>
    /// Two kids in a yard, one foam blaster and ten darts at a time, in steps of a sixtieth of a second. Nothing here knows about the
    /// screen. The same two sticks always give the same game.
    /// </summary>
    public sealed class Game : IGame
    {
        public const int MostDarts = 16, All = Rules.Turns + Rules.TieTurns;

        public readonly Runner[] R = { new Runner(0), new Runner(1) };
        /// <summary>How both stand, their own way round: see Out and In.</summary>
        public readonly Stance[] Poses = { new Stance(), new Stance() };
        public readonly Dart[] Darts = new Dart[MostDarts];
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The latest of all that has ever happened, for the line: number n is at [n % Kept].</summary>
        public const int Kept = 24;
        public readonly Event[] Moments = new Event[Kept];
        public int MomentCount;

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public Phase Phase { get; private set; }
        /// <summary>Since this phase began.</summary>
        public float T { get; private set; }
        /// <summary>How many turns there have been, both players' together.</summary>
        public int Turn { get; private set; }
        /// <summary>Who began.</summary>
        public int First { get; private set; }
        public int Shooter => (Turn + First) & 1;
        /// <summary>Darts left in the drum, and seconds left to shoot them.</summary>
        public int Drum { get; private set; }
        public float Left { get; private set; } = Rules.TurnFor;
        public readonly int[] Hits = new int[2];
        /// <summary>Hits in each turn of each player, the tie-breaks last.</summary>
        public readonly int[,] Got = new int[2, All];
        public bool Over => Phase == Phase.Over;
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>False for whoever only watches: they see things move, but nothing counts.</summary>
        public bool Judge = true;
        /// <summary>
        /// On the joiner's machine, which runs ahead of the host's (see Online.cs): whoever sits there. Whether they have hit the other
        /// one is for the host to say then, and how it all ends. Otherwise -1.
        /// </summary>
        public int Led = -1;

        /// <summary>The toy that stands there now, which of the spots it is on, and for how long it has been.</summary>
        public Prize Toy { get; private set; }
        public int ToySpot { get; private set; }
        public float ToyT { get; private set; }
        /// <summary>The middle of it.</summary>
        public Vector3 ToyAt => R[Shooter].Turn * Rules.ToySpots[ToySpot];
        /// <summary>Clicks that still shoot three at once; the next hit counts double; darts on top of a full drum in this turn.</summary>
        public int Fans { get; private set; }
        public bool Twice { get; private set; }
        public int Extra { get; private set; }
        public int Full => PerTurn + Extra;
        /// <summary>False: a yard without toys.</summary>
        readonly bool toys;
        readonly int seed;
        readonly List<Prize> bag = new List<Prize>();
        readonly List<int> places = new List<int>();
        int toysOut, dealt = -1;
        float toyIn = Rules.ToyAfter;

        uint dice;
        float sinceSlow = 9f;

        public Game(int seed, bool toys = true)
        {
            this.seed = seed; this.toys = toys;
            dice = (uint)seed * 2654435761u + 1u;
            First = Roll() < 0.5f ? 0 : 1;
            for (int i = 0; i < 2; i++) Pose(i);
        }

        float Roll() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 16777216f; }
        void Tell(Ev kind, int who, int n, Vector3 at = default, Vector3 way = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, Way = way };
            Events.Add(e);
            Moments[MomentCount++ % Kept] = e;
        }

        /// <summary>Which turn this is of whoever has it, from 0.</summary>
        public int Round => Turn / 2;
        public bool Tied => Round >= Rules.Turns;
        public int PerTurn => Tied ? Rules.TieDarts : Rules.Darts;
        /// <summary>Whoever begins needn't wait for the blaster.</summary>
        bool Fresh => Turn == 0;
        float LoadAt => Fresh ? Rules.FirstLoadAt : Rules.LoadAt;
        float HandFor => Fresh ? Rules.FirstHandFor : Rules.HandFor;
        /// <summary>Seconds until they may shoot.</summary>
        public float Wait => Phase == Phase.Hand ? HandFor - T : 0f;

        // ---------------------------------------------------------------- where things are

        /// <summary>From somebody's own way round to the yard's, and back.</summary>
        public Vector3 Out(int who, Vector3 p) => R[who].Root + R[who].Turn * p;
        public Vector3 In(int who, Vector3 p) => R[who].Turn * (p - R[who].Root);

        /// <summary>The way the next dart goes, kicks and all.</summary>
        public Vector3 Aim(int who) { var r = R[who]; return Way(who, r.Yaw + r.Shake.x, r.Pitch + r.Shake.y); }
        public Vector3 Way(int who, float yaw, float pitch) => R[who].Turn * (Q.Euler(-pitch, yaw, 0f) * Vector3.forward);
        /// <summary>Where it comes out, pointed that way.</summary>
        public Vector3 Muzzle(int who, float yaw, float pitch) => Out(who, Poses[who].Gun + Q.Euler(-pitch, yaw, 0f) * (Stance.GunMuzzle * Stance.GunSize));

        /// <summary>How far to the right and up the blaster has to point for that spot.</summary>
        public Vector2 Toward(int who, Vector3 spot)
        {
            // The muzzle swings round with it: twice is near enough
            Vector2 at = Vector2.zero;
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = R[who].Turn * (spot - Muzzle(who, at.x, at.y));
                at = new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            }
            return at;
        }

        /// <summary>The middle of somebody: what you aim at if you don't think.</summary>
        public Vector3 Heart(int who) => Out(who, (Poses[who].At[(int)Limb.Hips] + Poses[who].At[(int)Limb.Head]) * 0.5f);

        /// <summary>Where the blaster is, on its way over or in somebody's hands.</summary>
        public void Blaster(out Vector3 at, out Quaternion turn)
        {
            if (Phase == Phase.Over)
            {
                // Nobody needs it any more: out of their hands, onto its side, and once more up a little
                const float falls = 0.40f, hops = 0.24f;
                float down = Mathf.Clamp01(T / falls), hop = Mathf.Clamp01((T - falls) / hops), gone = Mathf.Clamp01(T / (falls + hops)), off = 1f - (1f - gone) * (1f - gone);
                var had = Stance.GunCarried;
                at = Out(Shooter, new Vector3(Mathf.Lerp(had.x, 0.44f, off), Mathf.Lerp(had.y, 0.055f, down) + 0.80f * down * (1f - down) + 0.20f * hop * (1f - hop), Mathf.Lerp(had.z, 0.36f, off)));
                turn = R[Shooter].Turn * Q.Mix(Stance.CarriedTurn, Q.Euler(-13f * 4f * hop * (1f - hop), 38f, 90f), Mathf.Pow(down, 1.3f));
                return;
            }
            float u = (T - Rules.TossAt) / Rules.TossFor;
            if (Phase != Phase.Hand || Fresh || u >= 1f || u <= 0f)
            {
                int who = Phase == Phase.Hand && !Fresh && u <= 0f ? 1 - Shooter : Shooter;
                at = Out(who, Poses[who].Gun); turn = R[who].Turn * Poses[who].GunTurn;
                return;
            }
            // Over in a bow, once round on the way
            Vector3 from = Out(1 - Shooter, Stance.GunThrown), to = Out(Shooter, Stance.GunCaught);
            at = Vector3.Lerp(from, to, u) + Vector3.up * (4f * u * (1f - u) * 0.95f);
            turn = R[1 - Shooter].Turn * Q.Axis(180f * Q.Ease(u), 0f, 1f, 0f) * Q.Axis(-40f - 360f * u, 1f, 0f, 0f);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            sinceSlow += dt;
            Clock(dt);
            Toys(dt);
            for (int i = 0; i < 2; i++)
            {
                var r = R[i]; var s = i == 0 ? a : b;
                bool pressed = s.Dodge && !r.Held.Dodge, fired = s.Fire && !r.Held.Fire, ducked = s.Duck && !r.Held.Duck;
                r.Held = s;
                r.T += dt; r.SinceShot += dt; r.SinceDodge += dt; r.SinceHit += dt;
                r.Wet = Mathf.Max(0f, r.Wet - dt);
                if (i == Shooter && Phase != Phase.Over) Shoot(r, s, fired, dt); else Evade(r, s, pressed, ducked, dt);
                Walk(r, dt);
            }
            for (int i = 0; i < 2; i++) Pose(i);
            for (int k = 0; k < Darts.Length; k++) if (Darts[k].On) Fly(k, dt);
        }

        void Clock(float dt)
        {
            float was = T;
            T += dt;
            if (Phase == Phase.Hand)
            {
                bool At(float t) => was < t && T >= t;
                if (!Fresh)
                {
                    if (At(Rules.TossAt)) Tell(Ev.Toss, Shooter, 0, Out(1 - Shooter, new Vector3(0f, 1f, 0.3f)));
                    if (At(Rules.TossAt + Rules.TossFor)) Tell(Ev.Catch, Shooter, 0, Out(Shooter, new Vector3(0f, 0.9f, 0.3f)));
                }
                for (int n = 0; n < PerTurn; n++) if (At(LoadAt + n * Rules.LoadEach)) { Drum = n + 1; Tell(Ev.Load, Shooter, n + 1, Out(Shooter, new Vector3(0f, 0.8f, 0.3f))); }
                if (T < HandFor || !Judge) return;
                Drum = PerTurn;
                Left = Rules.TurnFor;
                Change(Phase.Fire);
                toysOut = 0; toyIn = Rules.ToyAfter;
                Tell(Ev.Go, Shooter, Turn);
                return;
            }
            if (!Judge) return;
            if (Phase == Phase.Fire)
            {
                Left = Mathf.Max(0f, Left - dt);
                if (Drum > 0 && Left > 0f) return;
                if (Drum > 0) Tell(Ev.Slow, Shooter, Drum);
                R[Shooter].Trigger = 0f; R[Shooter].Queued = false;
                Change(Phase.Settle);
            }
            if (Phase == Phase.Settle)
            {
                foreach (var d in Darts) if (d.On) { T = 0f; return; }
                if (T < Rules.Settle) return;
                Next();
            }
        }

        void Change(Phase to) { Phase = to; T = 0f; }

        void Next()
        {
            if (Led >= 0 && (Turn & 1) == 1 && Round + 1 >= Rules.Turns && (Hits[0] != Hits[1] || Round + 1 >= All)) return; // the end
            Tell(Ev.Done, Shooter, Got[Shooter, Round]);
            Turn++;
            Drum = 0;
            Toy = Prize.None; Fans = Extra = 0; Twice = false;
            foreach (var r in R) r.Wet = 0f;
            bool even = (Turn & 1) == 0;
            if (even && Round >= Rules.Turns && (Hits[0] != Hits[1] || Round >= All))
            {
                Winner = Hits[0] == Hits[1] ? -1 : Hits[0] > Hits[1] ? 0 : 1;
                Turn--; // whoever had it last keeps the blaster
                Change(Phase.Over);
                Tell(Ev.Won, Mathf.Max(0, Winner), 0);
                return;
            }
            if (even && Round >= Rules.Turns) Tell(Ev.Tie, 0, Round - Rules.Turns);
            foreach (var r in R) { r.Trigger = 0f; r.Queued = false; r.Bead = 0f; }
            Change(Phase.Hand);
        }

        // ---------------------------------------------------------------- toys

        /// <summary>What comes up in this turn, and where. Both get the same in the same round, so that nobody is luckier.</summary>
        void Shuffle()
        {
            dealt = Round;
            var luck = new System.Random(seed * 397 + Round);
            bag.Clear(); places.Clear();
            // Nobody is sure to need a lid any more after the last round
            for (var k = Prize.Triple; k <= Prize.Lid; k++) if (k != Prize.Lid || Round < Rules.Turns - 1) bag.Insert(luck.Next(bag.Count + 1), k);
            for (int k = 0; k < Rules.ToySpots.Length; k++) places.Insert(luck.Next(places.Count + 1), k);
        }

        void Toys(float dt)
        {
            if (Toy != Prize.None) { ToyT += dt; return; }
            if (!Judge || !toys || Tied || Phase != Phase.Fire || (toyIn -= dt) > 0f) return;
            if (dealt != Round) Shuffle();
            Toy = bag[toysOut % bag.Count]; ToySpot = places[toysOut % places.Count]; ToyT = 0f;
            toysOut++;
            Tell(Ev.Rise, Shooter, (int)Toy, ToyAt);
        }

        void Win(int k)
        {
            ref var d = ref Darts[k];
            d.On = false;
            var what = Toy;
            Tell(Ev.Prize, Shooter, (int)what, ToyAt, d.Vel);
            Toy = Prize.None; toyIn = Rules.ToyAgain;
            switch (what)
            {
                case Prize.Triple: Fans += Rules.FanShots; break;
                case Prize.Double: Twice = true; break;
                case Prize.Sprinkler: R[1 - Shooter].Wet = Rules.WetFor; break;
                case Prize.Lid: R[Shooter].Lids = Mathf.Min(Rules.MostLids, R[Shooter].Lids + 1); break;
                case Prize.Ammo:
                    Drum += Rules.MoreDarts; Extra += Rules.MoreDarts; Left += Rules.MoreTime;
                    if (Phase == Phase.Settle) Change(Phase.Fire); // it was the last one: on they go
                    break;
            }
        }

        // ---------------------------------------------------------------- the one with the blaster

        void Shoot(Runner r, Stick s, bool fired, float dt)
        {
            // It follows the hands, as fast as a large toy goes
            float k = 1f - Mathf.Exp(-22f * dt), most = Rules.Swing * dt;
            r.Yaw += Mathf.Clamp((Mathf.Clamp(s.Yaw, -Rules.WidestYaw, Rules.WidestYaw) - r.Yaw) * k, -most, most);
            r.Pitch += Mathf.Clamp((Mathf.Clamp(s.Pitch, Rules.Lowest, Rules.Highest) - r.Pitch) * k, -most, most);
            r.Shake *= Mathf.Exp(-Rules.KickBack * dt);

            // Back to the middle of the mat, and up from whatever they were doing
            r.Low = Mathf.MoveTowards(r.Low, 0f, dt / Rules.UpFor);
            if (r.Now == Dodge.Plant || r.Now != Dodge.None && r.T >= Runner.Lasts(r.Now)) { if (r.Dodging) r.SinceDodge = 0f; r.Now = Dodge.None; r.T = 0f; }
            r.Asked = 0f;
            Spring(r, Vector2.zero, dt);
            if (r.Now == Dodge.None)
            {
                Vector2 home = r.Home - r.Pos;
                r.Vel = Vector2.MoveTowards(r.Vel, home.magnitude < 0.02f ? Vector2.zero : home.normalized * Mathf.Min(Rules.Run, home.magnitude * 9f), Rules.Push * 1.6f * dt);
            }

            bool on = Phase == Phase.Fire && Body.Passing(Poses[1 - r.Who], In(1 - r.Who, Muzzle(r.Who, r.Yaw, r.Pitch)), R[1 - r.Who].Turn * Way(r.Who, r.Yaw, r.Pitch), out _, out _) < Rules.Bead;
            r.Bead = Mathf.MoveTowards(r.Bead, on ? 1f : 0f, dt * (on ? 5f : 7f));

            if (Phase != Phase.Fire || Drum <= 0)
            {
                if (fired && Phase == Phase.Settle && Judge) Tell(Ev.Click, r.Who, 0, Out(r.Who, Poses[r.Who].Gun));
                return;
            }
            if (fired) { if (r.Trigger <= 0f && r.SinceShot >= Rules.Gap - Rules.Quick) r.Trigger = r.SinceShot > Rules.Rest ? Rules.Squeeze : Rules.Quick; else r.Queued = true; }
            else if (r.Queued && r.Trigger <= 0f && r.SinceShot >= Rules.Gap - Rules.Quick) { r.Queued = false; r.Trigger = Rules.Quick; }
            if (r.Trigger <= 0f || !Judge) return;
            r.Trigger -= dt;
            if (r.Trigger > 0.001f) return;
            r.Trigger = 0f;
            for (int n = 0; n < Darts.Length; n++)
            {
                if (Darts[n].On) continue;
                Vector3 from = Muzzle(r.Who, r.Yaw + r.Shake.x, r.Pitch + r.Shake.y), way = Aim(r.Who);
                Darts[n] = new Dart { On = true, Pos = from, Vel = way * Rules.Speed, Near = 9f };
                if (Fans > 0) { Fans--; Beside(r, from, -Rules.FanWide); Beside(r, from, Rules.FanWide); }
                Drum--;
                r.SinceShot = 0f;
                Tell(Ev.Shot, r.Who, Drum, from, way);
                r.Shake += new Vector2((Roll() * 2f - 1f) * Rules.KickAside, Rules.KickUp * (0.7f + 0.6f * Roll()));
                break;
            }
        }

        /// <summary>One more dart along with that one, so many degrees to the right of it.</summary>
        void Beside(Runner r, Vector3 from, float aside)
        {
            for (int n = 0; n < Darts.Length; n++)
            {
                if (Darts[n].On) continue;
                Darts[n] = new Dart { On = true, Pos = from, Vel = Way(r.Who, r.Yaw + r.Shake.x + aside, r.Pitch + r.Shake.y) * Rules.Speed, Near = 9f };
                return;
            }
        }

        // ---------------------------------------------------------------- the one without

        void Evade(Runner r, Stick s, bool pressed, bool ducked, float dt)
        {
            var move = Vector2.ClampMagnitude(s.Move, 1f);
            // First they let go of the blaster
            bool busy = Phase == Phase.Hand && !Fresh && T < Rules.TossAt + 0.25f || Phase == Phase.Over;
            if (busy) { move = Vector2.zero; pressed = ducked = s.Dodge = s.Duck = s.Lean = false; r.Asked = 0f; }
            r.Yaw = Mathf.MoveTowards(r.Yaw, 0f, dt * 60f); r.Pitch = Mathf.MoveTowards(r.Pitch, 0f, dt * 60f); r.Shake = Vector2.zero;
            r.Bead = 0f;

            bool can = r.Now == Dodge.None || r.Now == Dodge.Plant;
            // Down on the move to one side: they slide along on that. Out of it they stay down for as long as they hold it
            if (ducked && r.Now == Dodge.None && !s.Lean && !pressed && Mathf.Abs(move.x) >= 0.5f && Mathf.Abs(move.x) >= Mathf.Abs(move.y) && r.SinceDodge > Rules.Again && r.Room(move.x, Rules.SkidRoom)) { Off(r, Dodge.Skid, move.normalized); can = false; }
            else if (ducked && can) Tell(Ev.Duck, r.Who, 0, r.Root);
            bool low = s.Duck && (can || r.Now == Dodge.Skid && r.T > Rules.SkidFor - Rules.DownFor);
            r.Low = Mathf.MoveTowards(r.Low, low ? 1f : 0f, low ? dt / Rules.DownFor : dt / Rules.UpFor);

            // Asked for a little too early, it waits until it can
            r.Asked = Mathf.Max(0f, r.Asked - dt);
            if (pressed) { r.Asked = Rules.Early; r.AskedWay = move; }
            if (r.Asked > 0f && !r.Dodging && r.SinceDodge > Rules.Again)
            {
                var to = move.sqrMagnitude > 0.09f ? move : r.AskedWay;
                var how = to.sqrMagnitude <= 0.09f ? Dodge.Hop : Mathf.Abs(to.x) >= Mathf.Abs(to.y) ? Dodge.Dive : to.y > 0f ? Dodge.Slide : Dodge.Flip;
                r.Asked = 0f;
                if (how == Dodge.Hop) Off(r, how, Vector2.zero);
                else if (how != Dodge.Dive || r.Room(to.x)) Off(r, how, to.normalized);
            }
            if (s.Lean && r.Now == Dodge.None) Plant(r);

            Vector2 want = Vector2.zero;
            // On a wet mat their feet hardly hold: they start late and slide on
            bool wet = r.Wet > 0f;
            float push = wet ? Rules.WetPush : Rules.Push;
            switch (r.Now)
            {
                case Dodge.None:
                    want = r.Mine(move) * (Rules.Run * Mathf.Lerp(1f, Rules.Waddle, r.Low) * (move.y < -0.3f ? 0.88f : 1f) * (wet ? Rules.WetRun : 1f));
                    break;
                case Dodge.Plant:
                    if (!wet) push = Rules.Push * 2f;
                    if (!s.Lean) { r.Now = Dodge.None; r.T = 0f; break; }
                    if (move.y < 0.3f) r.Sprung = false;
                    if (move.y > 0.6f && Mathf.Abs(move.x) < 0.6f && !r.Sprung && r.T > 0.05f) { r.Sprung = true; Off(r, Dodge.Hop, Vector2.zero); }
                    break;
                default:
                    float lasts = Runner.Lasts(r.Now), far = Runner.Far(r.Now);
                    want = r.Mine(r.Way) * (far / lasts * 1.8f * Mathf.Pow(Mathf.Max(0f, 1f - r.T / lasts), 0.8f));
                    push = 400f;
                    if (r.T >= lasts) { r.SinceDodge = 0f; if (s.Lean && r.Asked <= 0f) Plant(r); else { r.Now = Dodge.None; r.T = 0f; } }
                    break;
            }
            Sway(r, move, dt);
            r.Vel = Vector2.MoveTowards(r.Vel, want, push * dt);
        }

        void Plant(Runner r)
        {
            r.Now = Dodge.Plant; r.T = 0f;
            r.Sprung = r.Held.Move.y > 0.3f;
            Tell(Ev.Dodge, r.Who, (int)Dodge.Plant, r.Root);
        }

        void Off(Runner r, Dodge how, Vector2 way)
        {
            r.Now = how; r.T = 0f; r.Way = way; r.Skidded = how == Dodge.Skid;
            Tell(Ev.Dodge, r.Who, (int)how, r.Root, r.Turn * new Vector3(way.x, 0f, way.y));
        }

        /// <summary>A little past it, and back.</summary>
        static void Spring(Runner r, Vector2 to, float dt)
        {
            const float w = Rules.LeanSpring;
            r.LeanVel += ((to - r.Lean) * (w * w) - r.LeanVel * (1.7f * w)) * dt;
            r.Lean += r.LeanVel * dt;
        }

        /// <summary>The body goes where the stick is, on a spring, for as long as they are planted. After that it comes up again, and not all at once: a dart hits what you see.</summary>
        static void Sway(Runner r, Vector2 move, float dt) => Spring(r, r.Now == Dodge.Plant ? new Vector2(move.x, Mathf.Min(0f, move.y)) : Vector2.zero, dt);

        void Walk(Runner r, float dt)
        {
            r.Pos += r.Vel * dt;
            Vector2 mat = r.Mine(r.Pos - r.Home);
            r.Pos = r.Home + r.Mine(new Vector2(Mathf.Clamp(mat.x, -Rules.HalfWide, Rules.HalfWide), Mathf.Clamp(mat.y, -Rules.HalfDeep, Rules.HalfDeep)));
            // Against the edge they don't run on the spot
            Vector2 went = r.Vel;
            if (Mathf.Abs(mat.x) > Rules.HalfWide) went.x = 0f;
            if (Mathf.Abs(mat.y) > Rules.HalfDeep) went.y = 0f;
            r.Vel = went;
            r.Flow = Vector2.Lerp(r.Flow, r.Now == Dodge.None ? r.Mine(went) * (1f / Rules.Run) : Vector2.zero, 1f - Mathf.Exp(-dt * 16f));
            r.Stride = Mathf.Repeat(r.Stride + dt * Runner.Strides(r.Flow.magnitude), 1f);
        }

        // ---------------------------------------------------------------- how they stand

        /// <summary>0 to 1: how far the arms are into something that begins at `from`, and out of it again after `until`.</summary>
        static float Swing(float t, float from, float until, float rise, float fall) => t <= from ? 0f : t < until ? Mathf.Clamp01((t - from) / rise) : Mathf.Clamp01(1f - (t - until) / fall);

        public Dodger Look(int who)
        {
            var r = R[who];
            bool has = who == Shooter, hand = Phase == Phase.Hand;
            var d = new Dodger
            {
                T = Time + who * 1.7f, Now = r.Now, For = r.T, Lasts = Runner.Lasts(r.Now), Way = r.Way, Lean = r.Lean, Low = Q.Ease(r.Low), Flow = r.Flow, Stride = r.Stride, Reach = Runner.Reach(r.Flow.magnitude),
                Skidded = r.Skidded, Landed = r.Dodging ? 0f : Mathf.Clamp01(1f - r.SinceDodge / Stance.LandFor),
                Yaw = r.Yaw + r.Shake.x, Pitch = r.Pitch + r.Shake.y, Sting = Mathf.Clamp01(1f - r.SinceHit / Rules.Sting), Side = r.Side,
                Kick = Mathf.Pow(Mathf.Clamp01(1f - r.SinceShot / 0.16f), 2f), Rock = Mathf.Clamp01(r.Shake.y / 2.4f), Squeeze = r.Trigger > 0f ? Mathf.Clamp01(1f - r.Trigger / Rules.Squeeze) : Mathf.Clamp01(1f - r.SinceShot / 0.25f),
                Eyes = r.Turn * (R[1 - who].Root + Vector3.up * 0.95f - r.Root),
            };
            if (Phase == Phase.Over)
            {
                d.Holds = 0f;
                float k = Q.Ease(T / 0.5f);
                if (Winner == who) d.Cheer = k; else if (Winner >= 0) d.Sulk = k;
                return d;
            }
            if (!hand) { d.Holds = has ? 1f : 0f; d.Aiming = !has ? 0f : Phase == Phase.Settle ? 1f - Mathf.Clamp01((T - 0.35f) / 0.4f) : 1f; return d; }
            float there = Rules.TossAt + Rules.TossFor;
            if (!Fresh)
            {
                // Both of them look after it while it's in the air
                Blaster(out var gun, out _);
                d.Eyes = Vector3.Lerp(d.Eyes, r.Turn * (gun - r.Root), Q.Ease(Rules.TossAt - 0.10f, Rules.TossAt + 0.08f, T) * (1f - Q.Ease(there - 0.10f, there + 0.15f, T)));
            }
            if (has)
            {
                d.Holds = Fresh || T >= there ? 1f : 0f;
                d.Aiming = Mathf.Clamp01(1f - (HandFor - T - 0.05f) / 0.35f);
                if (!Fresh && T < there) d.Catch = Mathf.Clamp01((T - there + 0.45f) / 0.45f);
                if (!Fresh && T >= there) d.Caught = Mathf.Clamp01(1f - (T - there) / Rules.CaughtFor);
                float since = Drum > 0 ? (T - LoadAt) - (Drum - 1) * Rules.LoadEach : 9f;
                d.Load = T > LoadAt ? Mathf.Clamp01(1f - since / Rules.LoadEach) : 0f;
                d.Fill = Q.Ease(Swing(T, LoadAt - 0.13f, LoadAt + PerTurn * Rules.LoadEach - 0.06f, 0.13f, 0.17f));
            }
            else if (!Fresh)
            {
                d.Holds = T < Rules.TossAt ? 1f : 0f;
                if (T < Rules.TossAt) d.Toss = Mathf.Clamp01(T / Rules.TossAt); else d.Flung = Mathf.Clamp01(1f - (T - Rules.TossAt) / Rules.FlungFor);
            }
            return d;
        }

        void Pose(int who) => Poses[who].Take(Look(who));

        // ---------------------------------------------------------------- darts

        void Fly(int k, float dt)
        {
            ref var d = ref Darts[k];
            if (d.Waits) return;
            int who = 1 - Shooter;
            var r = R[who];
            d.Age += dt;
            if (d.Age > Rules.Straight) d.Vel.y -= Rules.Gravity * dt;
            const int parts = 5;
            for (int n = 0; n < parts; n++)
            {
                d.Pos += d.Vel * (dt / parts);
                if (d.Pos.y < 0.02f || Mathf.Abs(d.Pos.x) > Rules.FenceX || Mathf.Abs(d.Pos.z) > Rules.FenceZ)
                {
                    if (!Judge) { d.Waits = true; return; }
                    d.On = false;
                    Tell(Ev.Land, Shooter, k, new Vector3(Mathf.Clamp(d.Pos.x, -Rules.FenceX, Rules.FenceX), Mathf.Max(0.02f, d.Pos.y), Mathf.Clamp(d.Pos.z, -Rules.FenceZ, Rules.FenceZ)), d.Vel);
                    return;
                }
                if (!Judge) continue;
                if (Toy != Prize.None && (d.Pos - ToyAt).sqrMagnitude < Rules.ToySize * Rules.ToySize) { Win(k); return; }
                Vector3 p = In(who, d.Pos), v = r.Turn * d.Vel;
                if (Mathf.Abs(p.z) > 1.6f) continue;
                float off = Body.Reach(Poses[who], p, out var limb) - Rules.Radius;
                if (off < 0f) { if (Led >= 0 && Led != who) d.Waits = true; else Hit(r, k, limb, v); return; }
                bool nearing = p.z * v.z < 0f;
                if (nearing && sinceSlow > Rules.SlowEvery && (r.Leaning || r.Dodging || r.Low > 0.7f))
                {
                    float near = Body.Passing(Poses[who], p, v, out _, out _) - Rules.Radius;
                    if (near > 0f && near < Rules.Close * 1.4f) { sinceSlow = 0f; Tell(Ev.Coming, who, k, d.Pos, d.Vel); }
                }
                if (d.Told) continue;
                d.Near = Mathf.Min(d.Near, off);
                if (!nearing && Mathf.Abs(p.z) > 0.3f && d.Near < Rules.Close) { d.Told = true; Tell(Ev.Close, who, k, d.Pos, d.Vel); }
            }
        }

        void Hit(Runner r, int k, Limb limb, Vector3 v)
        {
            ref var d = ref Darts[k];
            d.On = false;
            if (r.Lids > 0) { r.Lids--; Tell(Ev.Block, r.Who, (int)limb, d.Pos, d.Vel); return; }
            bool twice = Twice;
            int counts = twice ? Rules.DoubleHit : 1;
            Twice = false;
            Hits[Shooter] += counts; Got[Shooter, Round] += counts;
            r.SinceHit = 0f;
            float side = Poses[r.Who].At[(int)limb].x - Poses[r.Who].At[(int)Limb.Hips].x;
            r.Side = side >= 0f ? 1f : -1f;
            Tell(Ev.Hit, r.Who, (int)limb, d.Pos, d.Vel);
            if (twice) Tell(Ev.Double, Shooter, counts, d.Pos, d.Vel);
        }

        // ---------------------------------------------------------------- over the network

        /// <summary>All of it but what comes from the seed: which toys there are and where.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick, phase = (int)Phase, turn = Turn, first = First, drum = Drum, winner = Winner, toy = (int)Toy, spot = ToySpot, fans = Fans, extra = Extra, low = (int)(dice & 0xFFFF), high = (int)(dice >> 16);
            float time = T, left = Left, since = ToyT;
            bool twice = Twice;
            t.Do(ref tick); t.Do(ref phase); t.Do(ref time); t.Do(ref turn); t.Do(ref first); t.Do(ref drum); t.Do(ref left); t.Do(ref winner); t.Do(ref toy); t.Do(ref spot); t.Do(ref since); t.Do(ref fans); t.Do(ref extra); t.Do(ref twice);
            t.Do(ref low); t.Do(ref high); t.Do(ref sinceSlow); t.Do(ref toyIn); t.Do(ref toysOut); t.Do(ref Hits[0]); t.Do(ref Hits[1]);
            Tick = tick; Phase = (Phase)Mathf.Clamp(phase, 0, (int)Phase.Over); T = time; Turn = Mathf.Clamp(turn, 0, 2 * All - 1); First = first & 1; Drum = Mathf.Max(0, drum); Left = left; Winner = Mathf.Clamp(winner, -1, 1);
            Toy = (Prize)Mathf.Clamp(toy, 0, (int)Prize.Lid); ToySpot = Mathf.Clamp(spot, 0, Rules.ToySpots.Length - 1); ToyT = since; Fans = Mathf.Max(0, fans); Extra = Mathf.Max(0, extra); Twice = twice;
            dice = (uint)high << 16 | (uint)low; toysOut = Mathf.Max(0, toysOut);
            for (int i = 0; i < 2 * All; i++) t.Do(ref Got[i / All, i % All]);
            foreach (var r in R) r.Sync(t);
            for (int k = 0; k < Darts.Length; k++) Darts[k].Sync(t);
            t.Do(ref MomentCount);
            for (int i = 0; i < Kept; i++)
            {
                ref var m = ref Moments[i];
                int what = (int)m.Kind | m.Who << 5 | m.N << 6;
                t.Do(ref what);
                t.Open(); t.Rare(ref m.At.x); t.Rare(ref m.At.y); t.Rare(ref m.At.z); t.Rare(ref m.Way.x); t.Rare(ref m.Way.y); t.Rare(ref m.Way.z); t.Close();
                m.Kind = (Ev)(what & 31); m.Who = what >> 5 & 1; m.N = what >> 6;
            }
            if (!t.Writing) for (int i = 0; i < 2; i++) Pose(i);
        }
    }
}
