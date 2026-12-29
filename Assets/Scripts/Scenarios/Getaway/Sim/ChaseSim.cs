using Foresight;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>A strip of spikes: in the air for a moment, then across the road.</summary>
    public struct Strip { public Vector2 From, At; public float Yaw, Flight, Left; }
    public struct Puddle { public Vector2 At; public float Left, Safe; }
    public struct Puff { public Vector2 At; public float Left; }

    /// <summary>
    /// The chase, with no scene objects: 60 steps a second, two drivers' pedals in, and out comes where everything is. Car 0 is
    /// the police car and car 1 the robber's, whichever player is in it.
    /// </summary>
    public sealed class ChaseSim : IGame
    {
        public const int Kept = 24, Strips = 3, Puddles = 3, Puffs = 48;
        const int Cop = Rules.Cop, Robber = Rules.Robber;

        /// <summary>Steps taken, those after the end too.</summary>
        public int Tick { get; private set; }
        /// <summary>
        /// On the joiner's machine, which runs ahead of the host's (see Online.cs): the car that is driven there. How it ends is for
        /// the host to say then, and what anyone else runs over too. Otherwise -1.
        /// </summary>
        public int Led = -1;

        public float Time;
        public float Clock => Mathf.Max(0f, Rules.Seconds - Time);
        public Ending Outcome;

        /// <summary>The two players' cars, and those and all the traffic.</summary>
        public readonly Car[] Cars = { new Car(), new Car() };
        public readonly Car[] All;
        public readonly Driver[] Drivers = new Driver[Rules.Traffic];

        // The job.
        public readonly bool[] Emptied = new bool[City.Sites.Length];
        public int Got;
        /// <summary>The ring the robber stands in, or -1, and how much of the bag is in the boot.</summary>
        public int Loading = -1;
        public float Loaded;
        public bool Open => Got >= Rules.Bags;
        /// <summary>How nearly the robber is under arrest, 0 to 1.</summary>
        public float Bust;

        // Who sees whom.
        public bool Seen = true;
        public float Unseen;
        public Vector2 LastSeen;
        float tip;

        // The gadgets. Rest: seconds until one is ready again.
        public readonly float[,] Rest = new float[2, 3];
        public readonly Strip[] Spikes = new Strip[Strips];
        public readonly Puddle[] Oil = new Puddle[Puddles];
        public readonly Puff[] Smoke = new Puff[Puffs];
        public int Block = -1; // which of Streets.Blocks
        public float BlockLeft, BlockWarn;
        public bool BlockBroken;
        public float HeliLeft;
        public Vector2 Heli;
        public float Smoking, Disguise;
        int nextStrip, nextPuddle, nextPuff;
        float puffing;

        public readonly bool[] Broken = new bool[City.Props.Length];
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Dice dice;
        readonly Pedals[] last = new Pedals[2];
        readonly int[] pressed = new int[2];
        readonly float[] hurtWait = new float[2];
        readonly bool[] boosted = new bool[2];
        readonly float[,] near = new float[2, Rules.Traffic];

        public ChaseSim(int seed)
        {
            dice = new Dice(seed);
            for (int g = 0; g < 3; g++) { Rest[Cop, g] = Rules.CopStart[g]; Rest[Robber, g] = Rules.RobberStart[g]; }

            // The police car is a little faster and heavier, the robber's lighter and quicker off the mark.
            Cars[Cop].Top = 42f; Cars[Cop].NitroTop = 55f; Cars[Cop].Mass = 2.4f; Cars[Cop].Force = 1.02f;
            Cars[Robber].Top = 40.5f; Cars[Robber].NitroTop = 56f; Cars[Robber].Mass = 2f; Cars[Robber].Force = 1.1f;
            Cars[Robber].Nitro = 0.7f;

            // They start on the same street, one behind the other.
            (int, int, int)[] starts = { (1, 2, 1), (4, 2, 3), (3, 1, 1), (2, 6, 1), (5, 1, 0), (1, 1, 0) };
            var (column, row, face) = starts[dice.Next(starts.Length)];
            Vector2 way = City.Ways[face], at = City.Crossing(column, row);
            Cars[Robber].Put(at + way * 14f, Mathf.Atan2(way.x, way.y));
            Cars[Cop].Put(at - way * 26f, Mathf.Atan2(way.x, way.y));
            LastSeen = Cars[Robber].At;

            All = new Car[2 + Rules.Traffic];
            Cars.CopyTo(All, 0);
            for (int i = 0; i < Drivers.Length; i++) { Drivers[i] = new Driver(i); Drivers[i].Place(dice, All, 34f); All[2 + i] = Drivers[i].Car; }
        }

        public void Say(Happening kind, Vector2 at, float what = 0f, int who = -1) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, What = what, Who = who };

        /// <summary>What a car's driver pressed in the latest step.</summary>
        public Pedals Pressed(int car) => last[car];

        public void Sync(Tape t)
        {
            int tick = Tick, outcome = (int)Outcome;
            t.Do(ref tick); t.Do(ref outcome);
            Tick = tick; Outcome = (Ending)outcome;
            t.Do(ref Time);
            foreach (var c in Cars) c.Sync(t, true);
            foreach (var d in Drivers) d.Sync(t);
            t.Do(Emptied); t.Do(ref Got); t.Do(ref Loading); t.Do(ref LastSeen);
            for (int i = 0; i < 2; i++) for (int g = 0; g < 3; g++) t.Do(ref Rest[i, g]);
            t.Open();
            t.Rare(ref Loaded); t.Rare(ref Bust); t.Rare(ref Seen); t.Rare(ref Unseen); t.Rare(ref tip); t.Rare(ref Smoking); t.Rare(ref puffing); t.Rare(ref Disguise); t.Rare(ref letGo);
            t.Rare(ref BlockLeft); t.Rare(ref BlockWarn); t.Rare(ref BlockBroken); t.Rare(ref HeliLeft); t.Rare(ref Heli);
            for (int i = 0; i < 2; i++) { t.Rare(ref hurtWait[i]); t.Rare(ref boosted[i]); }
            t.Close();
            t.Do(ref Block);
            for (int i = 0; i < Strips; i++) { ref var s = ref Spikes[i]; t.Open(); t.Rare(ref s.From); t.Rare(ref s.At); t.Rare(ref s.Yaw); t.Rare(ref s.Flight); t.Rare(ref s.Left); t.Close(); }
            for (int i = 0; i < Puddles; i++) { ref var o = ref Oil[i]; t.Open(); t.Rare(ref o.At); t.Rare(ref o.Left); t.Rare(ref o.Safe); t.Close(); }
            for (int i = 0; i < Puffs; i += 8)
            {
                t.Open();
                for (int k = i; k < i + 8; k++) { t.Rare(ref Smoke[k].At); t.Rare(ref Smoke[k].Left); }
                t.Close();
            }
            nextStrip %= Strips; nextPuddle %= Puddles; nextPuff %= Puffs;
            t.Do(ref nextStrip); t.Do(ref nextPuddle); t.Do(ref nextPuff);
            for (int i = 0; i < 2; i++)
            {
                t.Open();
                for (int k = 0; k < Rules.Traffic; k++) t.Rare(ref near[i, k]);
                t.Close();
                last[i].Sync(t);
                t.Do(ref pressed[i]);
            }
            t.Do(Broken);
            dice.Sync(t);
            t.Do(ref MomentCount);
            for (int i = 0; i < Kept; i++)
            {
                ref var m = ref Moments[i];
                int what = (int)m.Kind | m.Who + 1 << 6;
                t.Do(ref what); t.Do(ref m.At); t.Do(ref m.What);
                m.Kind = (Happening)(what & 63); m.Who = (what >> 6) - 1;
            }
        }

        public void Step(Pedals cop, Pedals robber, float dt)
        {
            Tick++;
            last[Cop] = cop; last[Robber] = robber;
            if (Outcome != Ending.None) return;
            Time += dt;
            if (Time < Rules.HeadStart) cop = default;
            for (int i = 0; i < 2; i++)
            {
                var p = i == Cop ? cop : robber;
                int fresh = p.Use & ~pressed[i];
                pressed[i] = p.Use;
                for (int g = 0; g < 3; g++)
                {
                    Rest[i, g] = Mathf.Max(0f, Rest[i, g] - dt);
                    if ((fresh >> g & 1) == 0 || i == Cop && Time < Rules.HeadStart) continue;
                    if (Rest[i, g] > 0f || !Cars[i].Working || !Use(i, g)) Say(Happening.NotReady, Cars[i].At, g, i);
                    else Rest[i, g] = i == Cop ? Rules.CopRest[g] : Rules.RobberRest[g];
                }
                hurtWait[i] = Mathf.Max(0f, hurtWait[i] - dt);
                // Whoever puts the disguise on with the nitro still pressed doesn't lose it for that; pressing it again does.
                if (i == Robber) { if (!p.Nitro) letGo = true; else if (!letGo) p.Nitro = false; }
                Swim(Cars[i], ref p, i, dt);
                bool dead = Cars[i].Dead > 0f;
                if (Cars[i].Wet <= 0f) Cars[i].Step(p, dt); else Cars[i].Landed = 0f;
                if (dead && Cars[i].Dead <= 0f) { Cars[i].Health = 100f; Say(Happening.Alive, Cars[i].At, 0f, i); }
                if (Cars[i].Boosting && !boosted[i]) Say(Happening.Nitro, Cars[i].At, 0f, i);
                boosted[i] = Cars[i].Boosting;
                if (Cars[i].Landed > 3f) { Say(Happening.Land, Cars[i].At, Cars[i].Landed, i); if (Cars[i].Landed > 14f) Hurt(i, 5f, Cars[i].At); }
            }
            foreach (var d in Drivers)
            {
                d.Car.Step(d.Think(this, dice, dt), dt);
                if (d.Car.High < -1f || d.Stuck > Rules.WreckTime + 3f && Far(d.Car.At, 60f) || d.Stuck > 25f && Far(d.Car.At, 30f)) d.Place(dice, All, 85f);
            }
            Collide();
            Gadgets(dt);
            Look(dt);
            Misses(dt);
            Job(dt);
            if (Outcome == Ending.None && Clock <= 0f) End(Ending.Sealed, Happening.Sealed);
        }

        bool Far(Vector2 at, float far) => (Cars[0].At - at).magnitude > far && (Cars[1].At - at).magnitude > far;

        void End(Ending how, Happening kind) { if (Led >= 0) return; Outcome = how; Say(kind, Cars[Robber].At, 0f, Robber); }

        /// <summary>In the canal: out of it for a while, then back where it left the road.</summary>
        void Swim(Car car, ref Pedals p, int who, float dt)
        {
            if (car.Wet > 0f)
            {
                car.Wet -= dt;
                car.High = Mathf.MoveTowards(car.High, City.Deep - 1.4f, dt * 0.9f);
                car.Going *= 1f - Mathf.Min(1f, 3f * dt); car.At += car.Going * dt;
                car.Turning = 0f;
                if (car.Wet > 0f) return;
                car.Wet = 0f;
                Vector2 back = car.Dry; float yaw = car.DryYaw;
                car.Put(back, yaw);
                Say(Happening.Back, back, 0f, who);
            }
            else if (!car.Flying && car.High < -2f)
            {
                car.Wet = Rules.SplashTime;
                car.Going *= 0.3f;
                Say(Happening.Splash, car.At, 0f, who);
                if (who == Robber) Hurt(who, Rules.SplashHurt, car.At, true);
            }
        }

        /// <summary>Takes it off the car's health. The robber's at 0 is the end; the cop only waits for a while.</summary>
        void Hurt(int who, float much, Vector2 at, bool always = false)
        {
            if (much <= 0f || !always && hurtWait[who] > 0f || Cars[who].Dead > 0f) return;
            hurtWait[who] = Rules.HurtAgain;
            Cars[who].Health = Mathf.Max(0f, Cars[who].Health - Mathf.Min(much, Rules.HurtMost));
            if (Cars[who].Health > 0f) return;
            if (who == Robber) End(Ending.Wrecked, Happening.Wrecked);
            else { Cars[who].Dead = Rules.CopDead; Say(Happening.Dead, at, 0f, who); }
        }

        // ---------------------------------------------------------------- collisions

        void Collide()
        {
            for (int i = 0; i < All.Length; i++)
            {
                var c = All[i];
                if (c.Wet > 0f) continue;
                bool player = i < 2;
                float hard = 0f, reach = c.Size.x + c.Size.y;
                Vector2 where = c.At;
                if (c.High < 3f)
                {
                    foreach (int n in City.SolidsNear(c.At))
                    {
                        ref var s = ref City.Solids[n];
                        if (Mathf.Abs(c.At.x - s.Mid.x) < s.Half.x + reach && Mathf.Abs(c.At.y - s.Mid.y) < s.Half.y + reach && c.High < s.Tall) Into(c, s.Mid, 0f, s.Half, ref hard, ref where);
                    }
                    foreach (int n in City.PostsNear(c.At))
                    {
                        var p = City.Posts[n];
                        Vector2 d = c.At - p.At;
                        if (d.sqrMagnitude > (reach + p.Radius) * (reach + p.Radius)) continue;
                        // The nearest spot on the car to the middle of the post.
                        Vector2 nose = c.Ahead, right = Car.Right(c.Yaw);
                        float u = Mathf.Clamp(Vector2.Dot(-d, right), -c.Size.x, c.Size.x), v = Mathf.Clamp(Vector2.Dot(-d, nose), -c.Size.y, c.Size.y);
                        Vector2 spot = c.At + right * u + nose * v, gap = spot - p.At;
                        float far = gap.magnitude;
                        if (far >= p.Radius) continue;
                        Vector2 way = far > 0.01f ? gap / far : d.normalized;
                        float h = c.Hit(way, p.Radius - far, spot);
                        if (h > hard) { hard = h; where = spot; }
                    }
                    if (!Open) foreach (var e in City.Exits) if ((e.Gate.Mid - c.At).sqrMagnitude < 225f) Into(c, e.Gate.Mid, 0f, e.Gate.Half, ref hard, ref where);
                    if (Block >= 0 && BlockWarn <= 0f) Blocked(c, i, ref hard, ref where);
                }
                if (hard > 3f && (player || !Far(c.At, 70f))) Say(Happening.Crash, where, hard, i);
                if (hard > Rules.WallFrom && player) Hurt(i, (hard - Rules.WallFrom) * Rules.WallHurt * (i == Cop ? Rules.CopHurt : 1f), where);
                if (hard > Rules.DisguiseBump && i == Robber) Unmask();
                if (!player && hard > 0f) Drivers[i - 2].Bumped(hard);

                if (c.High < 1f && c.Speed > 2f && (Led < 0 || Led == i)) Things(c, i);
            }

            for (int i = 0; i < All.Length; i++)
                for (int j = i + 1; j < All.Length; j++)
                {
                    Car a = All[i], b = All[j];
                    if ((a.At - b.At).sqrMagnitude > 42f || a.Wet > 0f || b.Wet > 0f || Mathf.Abs(a.High - b.High) > 1.3f) continue;
                    if (!Car.Overlap(a.At, a.Yaw, a.Size, b.At, b.Yaw, b.Size, out Vector2 way, out float deep, out Vector2 touch)) continue;
                    float hard = Car.Hit(a, b, way, deep, touch);
                    if (i < 2 && j >= 2) near[i, j - 2] = -1.5f;
                    if (hard < 1f) continue;
                    if (i == Cop && j == Robber)
                    {
                        if (hard > 2f) Say(Happening.Ram, touch, hard, Vector2.Dot(touch - a.At, a.Ahead) > Vector2.Dot(touch - b.At, b.Ahead) ? Cop : Robber);
                        float much = (hard - Rules.RamFrom) * Rules.RamHurt;
                        Hurt(Robber, much, touch);
                        if (Outcome == Ending.None) Hurt(Cop, much * Rules.CopHurt * (Vector2.Dot(touch - b.At, b.Ahead) > 1.5f ? 1.5f : 0.35f), touch);
                        if (hard > 2f) Unmask();
                        continue;
                    }
                    if (hard > 2.5f && (i < 2 || !Far(a.At, 70f))) Say(Happening.Crash, touch, hard, i);
                    for (int k = 0; k < 2; k++)
                    {
                        int n = k == 0 ? i : j;
                        if (n >= 2) { Drivers[n - 2].Bumped(hard); if (hard > 3f && i < 2) Say(Happening.Honk, touch, Drivers[n - 2].Look, n); }
                        else { Hurt(n, (hard - Rules.TrafficFrom) * Rules.TrafficHurt * (n == Cop ? Rules.CopHurt : 1f), touch); if (n == Robber && hard > Rules.DisguiseBump) Unmask(); }
                    }
                }
        }

        static void Into(Car c, Vector2 mid, float yaw, Vector2 half, ref float hard, ref Vector2 where)
        {
            if (!Car.Overlap(c.At, c.Yaw, c.Size, mid, yaw, half, out Vector2 way, out float deep, out Vector2 touch)) return;
            float h = c.Hit(way, deep, touch);
            if (h > hard) { hard = h; where = touch; }
        }

        /// <summary>The two police cars of the roadblock, left and right, and which way they stand.</summary>
        public static void BlockCar(int block, int which, out Vector2 at, out float yaw)
        {
            var (mid, north) = Streets.Blocks[block];
            Vector2 across = north ? Vector2.right : Vector2.up;
            float s = which == 0 ? -1f : 1f;
            at = mid + across * (s * 4.7f);
            yaw = (north ? Mathf.PI / 2f : 0f) + s * 0.42f;
        }

        void Blocked(Car c, int who, ref float hard, ref Vector2 where)
        {
            var (mid, north) = Streets.Blocks[Block];
            if ((c.At - mid).sqrMagnitude > 225f) return;
            for (int k = 0; k < 2; k++) { BlockCar(Block, k, out Vector2 at, out float yaw); Into(c, at, yaw, new Vector2(1f, 2.25f), ref hard, ref where); }
            if (BlockBroken) return;
            var half = north ? new Vector2(Rules.BlockGap, 0.35f) : new Vector2(0.35f, Rules.BlockGap);
            if (!Car.Overlap(c.At, c.Yaw, c.Size, mid, 0f, half, out Vector2 way, out _, out Vector2 touch)) return;
            float fast = Mathf.Abs(Vector2.Dot(c.Going, way));
            if (who >= 2 || fast < 5f) { Into(c, mid, 0f, half, ref hard, ref where); return; }
            // Through the middle: that hurts, but it's a way.
            BlockBroken = true;
            Say(Happening.BlockHit, touch, fast, who);
            if (who == Robber) { c.Going *= Rules.BlockSlow; Hurt(who, Rules.BlockHurt, touch, true); Unmask(); }
        }

        // Lamps, bins, stalls: a car goes straight through.
        static readonly float[] heft = { 0.06f, 0.05f, 0.02f, 0.04f, 0.04f, 0.004f, 0.03f, 0.02f, 0.05f, 0.05f, 0.09f, 0.06f, 0.09f, 0.02f, 0.10f, 0.05f };
        static readonly float[] wide = { 0.16f, 0.25f, 0.35f, 0.7f, 0.35f, 0.25f, 0.9f, 0.6f, 0.9f, 1.3f, 1.4f, 0.16f, 1.2f, 0.12f, 1.0f, 0.45f };
        void Things(Car c, int who)
        {
            Vector2 nose = c.Ahead, right = Car.Right(c.Yaw);
            foreach (int i in City.PropsNear(c.At))
            {
                if (Broken[i]) continue;
                Vector2 d = City.Props[i].At - c.At;
                if (Mathf.Abs(d.x) > 4.5f || Mathf.Abs(d.y) > 4.5f) continue;
                int what = (int)City.Props[i].What;
                if (Mathf.Abs(Vector2.Dot(d, right)) > c.Size.x + wide[what] || Mathf.Abs(Vector2.Dot(d, nose)) > c.Size.y + wide[what]) continue;
                Broken[i] = true;
                float slow = c.Speed > 10f ? heft[what] : heft[what] * 0.5f;
                c.Going *= 1f - slow;
                if (slow > 0.045f) c.Turning += ((float)dice.NextDouble() - 0.5f) * slow * 9f;
                Say(Happening.Smash, City.Props[i].At, i, who);
            }
        }

        void Misses(float dt)
        {
            for (int i = 0; i < 2; i++)
                for (int t = 0; t < Drivers.Length; t++)
                {
                    if (near[i, t] < 0f) { near[i, t] = Mathf.Min(0f, near[i, t] + dt); continue; }
                    Car a = Cars[i], b = Drivers[t].Car;
                    Vector2 d = a.At - b.At;
                    float gap = Mathf.Max(Mathf.Abs(Vector2.Dot(d, Car.Right(b.Yaw))) - b.Size.x - a.Size.x, Mathf.Abs(Vector2.Dot(d, b.Ahead)) - b.Size.y - a.Size.y);
                    bool close = gap < Rules.NitroMissReach && (a.Going - b.Going).magnitude > Rules.NitroMissSpeed && !a.Flying && a.Wet <= 0f;
                    if (close) near[i, t] = Mathf.Max(near[i, t], dt);
                    else if (near[i, t] > 0f && (near[i, t] += dt) > 0.25f)
                    {
                        near[i, t] = -2f;
                        a.Nitro = Mathf.Min(1f, a.Nitro + Rules.NitroMiss);
                        Say(Happening.NearMiss, b.At, 0f, i);
                    }
                }
        }

        // ---------------------------------------------------------------- the gadgets

        bool Use(int who, int which)
        {
            var c = Cars[who];
            if (who == Cop)
            {
                if (which == 0)
                {
                    Vector2 way = c.Ahead, to = c.At + way * Rules.SpikeThrow + c.Going * Rules.SpikeFlight;
                    for (int i = 0; i < 24 && !City.Clear(c.At, to, 0.6f); i++) to -= way * 2f;
                    Spikes[nextStrip++ % Strips] = new Strip { From = c.At + way * 2f, At = to, Yaw = c.Yaw, Flight = Rules.SpikeFlight, Left = Rules.SpikeTime };
                    Say(Happening.SpikesOut, to, 0f, who);
                    return true;
                }
                if (which == 1)
                {
                    Block = PickBlock(); BlockLeft = Rules.BlockTime; BlockWarn = Rules.BlockWarn; BlockBroken = false;
                    Say(Happening.BlockSet, Streets.Blocks[Block].At, Block, who);
                    return true;
                }
                HeliLeft = Rules.HeliCome + Rules.HeliTime;
                Vector2 off = Cars[Robber].At - c.At;
                Heli = Cars[Robber].At + (off.sqrMagnitude > 1f ? -off.normalized : -c.Ahead) * 95f;
                Say(Happening.HeliOut, Heli, 0f, who);
                return true;
            }
            if (which == 0)
            {
                Oil[nextPuddle++ % Puddles] = new Puddle { At = c.At - c.Ahead * 4.6f, Left = Rules.OilTime, Safe = Rules.OilSafe };
                Say(Happening.OilOut, c.At - c.Ahead * 4.6f, 0f, who);
            }
            else if (which == 1) { Smoking = Rules.SmokeTime; puffing = 0f; Say(Happening.SmokeOut, c.At, 0f, who); }
            else
            {
                if (HeliLeft > 0f && HeliLeft < Rules.HeliTime) return false; // not with a searchlight on it
                Disguise = Rules.DisguiseTime; letGo = false; Say(Happening.Disguised, c.At, 0f, who);
            }
            return true;
        }

        /// <summary>The street the robber is most likely to come down next, far enough off to see it.</summary>
        int PickBlock()
        {
            var r = Cars[Robber];
            Vector2 way = r.Speed > 5f ? r.Going.normalized : r.Ahead;
            int best = 0;
            float most = float.MinValue;
            for (int i = 0; i < Streets.Blocks.Length; i++)
            {
                var (at, north) = Streets.Blocks[i];
                Vector2 d = at - r.At;
                float far = d.magnitude;
                if (far < Rules.BlockNear) continue;
                float same = Mathf.Abs(north ? d.x : d.y) < 9f ? 1f : 0f; // on the very street it's on
                float along = Mathf.Abs(Vector2.Dot(way, north ? Vector2.up : Vector2.right));
                float score = Vector2.Dot(d / far, way) * 2f + same * along * 1.6f - Mathf.Abs(far - 66f) / 40f - (far > Rules.BlockFar ? 5f : 0f) - (Cars[Cop].At - at).magnitude * 0.001f;
                if (score > most) { most = score; best = i; }
            }
            return best;
        }

        bool letGo = true;

        void Unmask()
        {
            if (Disguise <= 0f) return;
            Disguise = 0f;
            Say(Happening.Unmasked, Cars[Robber].At, 0f, Robber);
        }

        void Gadgets(float dt)
        {
            Car robber = Cars[Robber], cop = Cars[Cop];
            for (int i = 0; i < Strips; i++)
            {
                ref var s = ref Spikes[i];
                if (s.Left <= 0f) { s = default; continue; }
                if (s.Flight > 0f) { s.Flight -= dt; if (s.Flight <= 0f) Say(Happening.SpikesDown, s.At, 0f, Cop); continue; }
                s.Left -= dt;
                Vector2 way = Car.Nose(s.Yaw), across = Car.Right(s.Yaw);
                for (int k = 1; k < All.Length; k++)
                {
                    var c = All[k];
                    if (c.Flat > Rules.FlatTime - 1.5f || c.High > 0.4f) continue;
                    Vector2 d = c.At - s.At;
                    if (d.sqrMagnitude > 64f) continue;
                    bool hit = false;
                    for (int e = -1; e <= 1 && !hit; e++)
                    {
                        Vector2 w = d + c.Ahead * (e * 1.4f);
                        hit = Mathf.Abs(Vector2.Dot(w, across)) < Rules.SpikeWide + 0.5f && Mathf.Abs(Vector2.Dot(w, way)) < Rules.SpikeDeep + c.Speed * dt;
                    }
                    if (!hit || c.Speed < 1f) continue;
                    c.Flat = Rules.FlatTime;
                    c.Turning += ((float)dice.NextDouble() < 0.5f ? -1f : 1f) * Mathf.Min(1.6f, c.Speed * 0.05f);
                    Say(Happening.Popped, c.At, 0f, k);
                }
            }
            for (int i = 0; i < Puddles; i++)
            {
                ref var o = ref Oil[i];
                if (o.Left <= 0f) { o = default; continue; }
                o.Left -= dt; o.Safe -= dt;
                foreach (var c in All)
                {
                    if (c == robber || c.Slip > 0.2f || c.High > 0.4f || c.Speed < 6f || (c.At - o.At).sqrMagnitude > Rules.OilReach * Rules.OilReach) continue;
                    c.Slip = Rules.SlipTime;
                    c.Turning += (Vector2.Dot(o.At - c.At, Car.Right(c.Yaw)) > 0f ? 1f : -1f) * (2.6f + 1.4f * (float)dice.NextDouble());
                    Say(Happening.Slipped, c.At, 0f, System.Array.IndexOf(All, c));
                }
            }
            if (Block >= 0)
            {
                BlockWarn = Mathf.Max(0f, BlockWarn - dt);
                if ((BlockLeft -= dt) <= 0f) Block = -1;
            }
            if (Smoking > 0f)
            {
                Smoking -= dt;
                for (puffing -= dt; puffing <= 0f; puffing += Rules.SmokeEvery) Smoke[nextPuff++ % Puffs] = new Puff { At = robber.At - robber.Ahead * 2.6f, Left = Rules.SmokeLast };
            }
            for (int i = 0; i < Puffs; i++) if (Smoke[i].Left > 0f && (Smoke[i].Left -= dt) <= 0f) Smoke[i] = default;
            if (Disguise > 0f)
            {
                Disguise -= dt;
                if (robber.Boosting) Unmask();
                else if (Disguise <= 0f) { Disguise = 1e-6f; Unmask(); }
            }
            if (HeliLeft > 0f)
            {
                HeliLeft -= dt;
                Vector2 d = robber.At + robber.Going * 0.25f - Heli;
                float far = d.magnitude, fast = HeliLeft > Rules.HeliTime ? 80f : Mathf.Min(47f, far * 3.2f);
                Heli = Vector2.MoveTowards(Heli, Heli + d, fast * dt);
                if (Lit) Unmask();
                if (HeliLeft <= 0f) Say(Happening.HeliOver, Heli, 0f, Cop);
            }
        }

        /// <summary>The searchlight is on the robber.</summary>
        public bool Lit => HeliLeft > 0f && HeliLeft < Rules.HeliTime + 0.5f && (Heli - Cars[Robber].At).sqrMagnitude < 110f;

        /// <summary>Is there smoke between the two?</summary>
        public bool Smoky(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float most = d.magnitude;
            if (most < 0.1f) return false;
            d /= most;
            foreach (var p in Smoke)
            {
                if (p.Left < 0.7f) continue;
                float along = Mathf.Clamp(Vector2.Dot(p.At - a, d), 0f, most), size = Rules.SmokeReach * Mathf.Clamp01((Rules.SmokeLast - p.Left) * 1.5f + 0.3f) * 0.7f;
                if ((a + d * along - p.At).sqrMagnitude < size * size) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- seeing, and the job

        void Look(float dt)
        {
            Car robber = Cars[Robber], cop = Cars[Cop];
            float far = (robber.At - cop.At).magnitude;
            bool sees = Lit || Disguise <= 0f && far < Rules.SeeFar && (far < 7f || City.Clear(cop.At, robber.At) && !Smoky(cop.At, robber.At));
            if (sees)
            {
                if (!Seen) Say(Happening.Spotted, robber.At, 0f, Cop);
                Seen = true; Unseen = 0f; tip = 0f;
                LastSeen = robber.At;
                return;
            }
            Unseen += dt;
            // For a moment longer they can guess.
            if (Unseen < Rules.LoseTime && Disguise <= 0f) { LastSeen = robber.At; return; }
            if (Seen) { Seen = false; Say(Happening.Lost, LastSeen, 0f, Cop); }
            if ((tip += dt) < Rules.TipEvery || Disguise > 0f) return;
            tip = 0f;
            LastSeen = robber.At;
            Say(Happening.TipOff, LastSeen, 0f, Cop);
        }

        void Job(float dt)
        {
            Car robber = Cars[Robber], cop = Cars[Cop];

            // The bags.
            int ring = -1;
            for (int i = 0; i < City.Sites.Length && !Open; i++) if (!Emptied[i] && (City.Sites[i].At - robber.At).sqrMagnitude < Rules.LoadReach * Rules.LoadReach && robber.Working) ring = i;
            if (ring != Loading) { Loading = ring; Loaded = 0f; }
            if (ring >= 0)
            {
                Loaded += dt / Rules.LoadTime * Mathf.InverseLerp(Rules.LoadFast, Rules.LoadSlow, robber.Speed);
                if (Loaded >= 1f)
                {
                    Emptied[ring] = true; Got++; Loading = -1; Loaded = 0f;
                    robber.Nitro = Mathf.Min(1f, robber.Nitro + 0.35f);
                    Say(Happening.Grabbed, City.Sites[ring].At, ring, Robber);
                    Unmask();
                    LastSeen = robber.At; tip = 0f; // the alarm
                    if (Open) Say(Happening.ExitsOpen, robber.At, 0f, Robber);
                }
            }

            // The way out.
            if (Open) foreach (var e in City.Exits) if (Vector2.Dot(robber.At - e.At, e.Way) > 0f && Mathf.Abs(Vector2.Dot(robber.At - e.At, new Vector2(e.Way.y, e.Way.x))) < 9.5f) { End(Ending.Escaped, Happening.Escaped); return; }

            // The arrest.
            bool pinned = robber.Speed < Rules.BustSpeed && cop.Speed < Rules.BustCopSpeed && cop.Working && robber.Wet <= 0f && Disguise <= 0f && Mathf.Abs(robber.High - cop.High) < 1.5f
                && (robber.At - cop.At).sqrMagnitude < Rules.BustReach * Rules.BustReach;
            if (pinned && Bust <= 0f) Say(Happening.Cornered, robber.At, 0f, Robber);
            Bust = pinned ? Bust + dt / Rules.BustTime : Mathf.Max(0f, Bust - dt * Rules.BustSlack);
            if (Bust >= 1f) { Bust = 1f; End(Ending.Busted, Happening.Busted); }
        }
    }
}
