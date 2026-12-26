using UnityEngine;

namespace TrafficStop.Sim
{
    public sealed class Driver
    {
        /// <summary>Where they look: 0 is straight ahead.</summary>
        public float Yaw, Pitch;
        /// <summary>What they look at: a spot, StopSim.BagAim, or -1.</summary>
        public int Aim = -1;
        public Job Doing;
        public int Which = -1;
        public float Progress;
        /// <summary>A package is in their hand; how far down in their lap it is.</summary>
        public bool Holding;
        public float Low;
        public int Bag = Rules.Packages, LooksLeft = Rules.LookTheres;
        public float LookWait, Startled;
        /// <summary>The search: how far through a heartbeat, how long one is, how calm they are, and how long everybody can see that they aren't.</summary>
        public float Beat, BeatLasts = Rules.BeatSlow, Nerve = 1f, Flinching;
        public bool Covered => Low > 0.6f;
    }

    public sealed class Officer
    {
        public Vector2 At = Car.OfficerStart, Going, Lean;
        public float Yaw, Pitch, Low;
        public bool HatOff;
        public float SlapWait, SlapAgo = 9f;
        /// <summary>Seconds of "Look over there!" left, and which way they look for it.</summary>
        public float LookAway, AwayYaw;
        /// <summary>How far they are with whatever they hold the button for, and the spot they look at or into.</summary>
        public float Progress;
        public int Aim = -1;
        public float EyeHigh => Mathf.Lerp(Rules.EyeHigh, Rules.EyeLow, Low);
        public Vector3 Eye => new Vector3(At.x + Lean.x, EyeHigh, At.y + Lean.y);
    }

    /// <summary>What the officer could do where they stand, and in the search how a spot would be opened.</summary>
    public enum Reach : byte { None, Ask, Papers, Switch, Hat, Search, Spot, TooDear }

    /// <summary>
    /// The whole game without a single scene object: call Step 60 times a second with what both players press, and read the rest.
    /// Player 0 here is always the driver and player 1 the officer; who that is, is up to ProbableCause.
    /// </summary>
    public sealed class StopSim
    {
        public const int BagAim = 100;

        public readonly Driver Driver = new Driver();
        public readonly Officer Officer = new Officer { Yaw = 0f };

        public Phase Phase;
        public float Time, Clock = Rules.RigSeconds, Since;
        public int Outcome;
        public Ending Ending;

        // Before the stop.
        public readonly bool[] Rigged = new bool[Car.Spots.Length], Crooked = new bool[Car.Spots.Length], Opened = new bool[Car.Spots.Length];
        public readonly int[] Inside = new int[Car.Spots.Length];
        public bool DriverReady, OfficerReady;
        public Tool Tool = Tool.Crowbar;
        /// <summary>Which answer is true, for every topic.</summary>
        public readonly int[] Story = new int[Talk.Topics.Length];

        // The talk.
        public Step Step;
        public int Answered;
        public readonly int[] Order = new int[Talk.Topics.Length], Options = new int[3];
        public float Speaking, AnswerLeft, Writing, Papers;
        public bool Stalled, PapersDone;
        public int Said = -1;
        public float SaidAgo = 9f;
        public int Topic => Order[Mathf.Min(Answered, Rules.Questions - 1)];

        // What goes wrong.
        public Nuisance Trouble;
        public float TroubleFor;
        public readonly int[] Code = new int[Rules.CallLength];
        public int CodeAt, CodeLong;
        public Vector2 HatAt;
        bool hopped;
        float troubleIn = Rules.FirstTrouble;
        Nuisance lastTrouble;

        // What the officer thinks.
        public float Suspicion = Rules.StartSuspicion, Sure, Watching;
        public int Budget;
        public bool Sniffed;
        public int SniffSaid = -1;

        public const int Kept = 24;
        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random dice;
        Pad was0, was1;
        bool hit, leans;
        float walked;

        public StopSim(int seed)
        {
            dice = new System.Random(seed);
            for (int i = 0; i < Story.Length; i++) { Story[i] = dice.Next(Talk.Topics[i].Answers.Length); Order[i] = i; }
            Shuffle(Order);
        }

        void Shuffle(int[] all)
        {
            for (int i = all.Length - 1; i > 0; i--) { int k = dice.Next(i + 1), t = all[i]; all[i] = all[k]; all[k] = t; }
        }
        float Roll() => (float)dice.NextDouble();
        float Roll(float a, float b) => a + (b - a) * Roll();

        void Say(Happening kind, Vector3 at, float what = 0f) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, What = what };

        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        public static Vector3 Way(float yaw, float pitch)
        {
            float c = Mathf.Cos(pitch * Mathf.Deg2Rad);
            return new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad) * c, Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad) * c);
        }
        static float Off(Vector3 way, Vector3 to) => to.sqrMagnitude < 1e-6f ? 0f : Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, to) / to.magnitude, -1f, 1f)) * Mathf.Rad2Deg;

        public int Left => Driver.Bag + (Driver.Holding ? 1 : 0);
        public int Hidden { get { int n = 0; foreach (int i in Inside) n += i; return n; } }
        /// <summary>The officer can't look at anything: on the radio, blinded, or told there's a bear.</summary>
        public bool Blind => Trouble == Nuisance.Radio || Trouble == Nuisance.Truck && TroubleFor > Rules.HornTime || Officer.LookAway > 0f || Phase == Phase.Stop && Since < Rules.GetOut;
        /// <summary>Nobody can hold a conversation like this.</summary>
        public bool Interrupted => Trouble != Nuisance.None && !(Trouble == Nuisance.Truck && TroubleFor <= Rules.HornTime) || Officer.LookAway > 0f;
        /// <summary>So loud that small noises are lost.</summary>
        public bool Loud => Trouble == Nuisance.Siren || Trouble == Nuisance.Truck || Trouble == Nuisance.Radio;
        public static int Cost(int spot) => Car.Spots[spot].Hard ? 2 : 1;
        public int RiggedCount { get { int n = 0; foreach (bool r in Rigged) if (r) n++; return n; } }

        public void Tick(Pad driver, Pad officer, float dt)
        {
            if (Outcome != 0) return;
            Time += dt; Since += dt; SaidAgo += dt;
            Turn(ref Driver.Yaw, ref Driver.Pitch, driver.Look, -128f, 172f, -84f, 48f);
            switch (Phase)
            {
                case Phase.Rig: RigUp(driver, officer, dt); break;
                case Phase.Stop: Stop(driver, officer, dt); break;
                default: Search(driver, officer, dt); break;
            }
            was0 = driver; was1 = officer;
        }

        static void Turn(ref float yaw, ref float pitch, Vector2 look, float left, float right, float down, float up)
        {
            yaw = left < -179f ? Mathf.Repeat(yaw + look.x + 180f, 360f) - 180f : Mathf.Clamp(yaw + look.x, left, right);
            pitch = Mathf.Clamp(pitch + look.y, down, up);
        }

        // -1, 0 or 1, once for every push of the stick or key.
        static int Pushed(float now, float before) => now > 0.55f && before <= 0.55f ? 1 : now < -0.55f && before >= -0.55f ? -1 : 0;

        /// <summary>The spot (or the bag) somebody looks at most squarely from there, or -1.</summary>
        int LookedAt(Vector3 eye, Vector3 way, bool bag, float reach, float slack, float room = 0f)
        {
            int best = -1; float least = 1f;
            for (int i = bag ? -1 : 0; i < Car.Spots.Length; i++)
            {
                var at = i < 0 ? Car.Bag : Car.Spots[i].At;
                float size = i < 0 ? Car.BagSize : Mathf.Max(room, Car.Spots[i].Size);
                var to = at - eye;
                float far = to.magnitude;
                if (far > reach) continue;
                float off = Off(way, to) / Mathf.Clamp(Mathf.Atan2(size * slack, far) * Mathf.Rad2Deg, 7f, 26f);
                if (off < least) { least = off; best = i < 0 ? BagAim : i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- before it all

        void RigUp(Pad d, Pad o, float dt)
        {
            Clock -= dt;
            Driver.Aim = LookedAt(Car.EyeAt(Driver.Yaw), Way(Driver.Yaw, Driver.Pitch), false, 9f, 1.15f);
            if (!DriverReady && d.Fire && !was0.Fire && Driver.Aim >= 0)
            {
                int i = Driver.Aim;
                if (Rigged[i]) { Rigged[i] = false; Say(Happening.Unrigged, Car.Spots[i].At, i); }
                else if (RiggedCount < Rules.Rigs) { Rigged[i] = true; Say(Happening.Rigged, Car.Spots[i].At, i); }
            }
            if (!DriverReady && d.Jump && !was0.Jump) { DriverReady = true; Say(Happening.Ready, Car.Eye, 0f); }
            if (!OfficerReady)
            {
                int push = Pushed(o.Move.x, was1.Move.x);
                if (push != 0) Tool = (Tool)(((int)Tool + push + 3) % 3);
                if (o.Jump && !was1.Jump || o.Fire && !was1.Fire && Time > 1f) { OfficerReady = true; Say(Happening.Ready, Car.Eye, 1f); }
            }
            if (Clock > 0f && !(DriverReady && OfficerReady)) return;

            // Whatever wasn't chosen is chosen for them.
            while (RiggedCount < Rules.Rigs) Rigged[dice.Next(Rigged.Length)] = true;
            // What has been taken apart seldom goes back quite straight. But then the car is old.
            for (int i = 0; i < Crooked.Length; i++) Crooked[i] = Rigged[i] && Roll() < 0.7f;
            for (int n = 0; n < Rules.Decoys;) { int i = dice.Next(Crooked.Length); if (!Rigged[i] && !Crooked[i]) { Crooked[i] = true; n++; } }
            Phase = Phase.Stop; Since = 0f; Clock = Rules.StopSeconds;
            Driver.Yaw = 0f; Driver.Pitch = -4f;
            Officer.At = Car.OfficerStart; Officer.Yaw = 0f; Officer.Pitch = -4f;
            Say(Happening.PulledOver, new Vector3(Car.Cruiser.x, 1f, Car.Cruiser.y));
        }

        // ---------------------------------------------------------------- at the side of the road

        void Stop(Pad d, Pad o, float dt)
        {
            Clock -= dt;
            Hands(d, dt);
            Tricks(d, dt);
            Legs(o, dt);
            Work(o, dt);
            Talking(d, dt);
            Troubles(o, dt);
            Eyes(dt);
            if (Outcome != 0) return;
            if (Suspicion >= 1f) { Open(1f); return; }
            if (Clock <= 0f) End(Ending.ShiftOver);
        }

        /// <summary>What there is to be seen of it, and where. 0: nothing.</summary>
        public float Exposed(out Vector3 where)
        {
            var d = Driver;
            where = Car.Held;
            switch (d.Doing)
            {
                case Job.Take: case Job.Back: where = Car.Bag + new Vector3(-0.06f, 0.10f, 0f); return Rules.SeenTaking;
                case Job.Stash: where = Vector3.Lerp(Car.Held, Car.Spots[d.Which].At, Mathf.Clamp01(d.Progress * 3f)); return Rules.SeenStashing;
            }
            if (!d.Holding) return 0f;
            if (d.Startled > 0f) return Rules.SeenHolding;
            where = Vector3.Lerp(Car.Held, Car.Lap, d.Low);
            return Mathf.Lerp(Rules.SeenHolding, Rules.SeenCovered, d.Low);
        }

        void Hands(Pad p, float dt)
        {
            var d = Driver;
            d.Startled = Mathf.Max(0f, d.Startled - dt);
            d.Aim = LookedAt(Car.EyeAt(d.Yaw), Way(d.Yaw, d.Pitch), true, 9f, d.Doing == Job.None ? 1.15f : 1.7f);
            bool cover = p.Crouch && d.Startled <= 0f;
            d.Low = Mathf.MoveTowards(d.Low, cover ? 1f : 0f, dt * (cover ? 7f : 5f));
            if (d.Startled > 0f || cover) { Drop(); return; }

            if (d.Doing == Job.None)
            {
                if (!p.Fire || d.Low > 0.5f) return;
                if (d.Aim == BagAim)
                {
                    if (!d.Holding && d.Bag > 0) Begin(Job.Take, -1);
                    else if (d.Holding && !was0.Fire) Begin(Job.Back, -1);
                }
                else if (d.Aim >= 0 && d.Holding && Rigged[d.Aim] && Inside[d.Aim] < Car.Spots[d.Aim].Holds)
                {
                    Begin(Job.Stash, d.Aim);
                    Say(Happening.Opened, Car.Spots[d.Aim].At, d.Aim);
                }
                return;
            }
            if (!p.Fire || d.Aim != (d.Doing == Job.Stash ? d.Which : BagAim)) { Drop(); return; }
            d.Progress += dt / (d.Doing == Job.Take ? Rules.TakeTime : d.Doing == Job.Back ? Rules.BackTime : Car.Spots[d.Which].Takes);
            if (d.Progress < 1f) return;
            switch (d.Doing)
            {
                case Job.Take: d.Bag--; d.Holding = true; Say(Happening.Took, Car.Bag); break;
                case Job.Back: d.Bag++; d.Holding = false; Say(Happening.PutBack, Car.Bag); break;
                default:
                    var spot = Car.Spots[d.Which];
                    Inside[d.Which]++; d.Holding = false;
                    Say(Happening.Stashed, spot.At, d.Which);
                    if (d.Which == Car.Horn && Roll() < 0.4f)
                    {
                        Say(Happening.Honk, spot.At, d.Which);
                        Suspect(Rules.HonkWorth);
                    }
                    else if (Roll() < spot.Loud && !Loud && Car.Gap(Officer.At) < 3.5f)
                    {
                        Say(Happening.Noise, spot.At, d.Which);
                        Suspect(Rules.NoiseWorth);
                    }
                    break;
            }
            Drop();
        }

        void Begin(Job job, int which) { Driver.Doing = job; Driver.Which = which; Driver.Progress = 0f; }
        void Drop() { Driver.Doing = Job.None; Driver.Which = -1; Driver.Progress = 0f; }
        void Suspect(float much) => Suspicion = Mathf.Clamp01(Suspicion + much);

        void Tricks(Pad p, float dt)
        {
            var d = Driver;
            var o = Officer;
            d.LookWait = Mathf.Max(0f, d.LookWait - dt);
            o.LookAway = Mathf.Max(0f, o.LookAway - dt);
            if (!p.Jump || was0.Jump || d.LooksLeft <= 0 || d.LookWait > 0f || Since < Rules.GetOut + 1f || Blind) return;
            d.LooksLeft--; d.LookWait = Rules.LookWait;
            o.LookAway = Rules.LookAwayTime;
            // Out over the fields, away from the car.
            o.AwayYaw = Bearing(o.At.x < 0f ? new Vector2(-1f, 0.5f) : new Vector2(1f, 0.5f));
            o.Progress = 0f;
            Suspect(Rules.LookWorth);
            Say(Happening.LookThere, Car.Eye, Rules.LookTheres - 1 - d.LooksLeft);
        }

        void Legs(Pad p, float dt)
        {
            var o = Officer;
            o.SlapWait = Mathf.Max(0f, o.SlapWait - dt); o.SlapAgo += dt;
            bool open = Phase == Phase.Search, stuck = Trouble == Nuisance.Radio || Phase == Phase.Stop && Since < Rules.GetOut;
            if (o.LookAway > 0f)
            {
                o.Yaw = Mathf.MoveTowardsAngle(o.Yaw, o.AwayYaw, 620f * dt);
                o.Pitch = Mathf.MoveTowards(o.Pitch, 14f, 160f * dt);
            }
            else if (Trouble == Nuisance.Radio)
            {
                // Down at the thing on their shoulder, with their back to the car.
                var off = o.At - new Vector2(Mathf.Clamp(o.At.x, -Car.HalfWide, Car.HalfWide), Mathf.Clamp(o.At.y, -Car.HalfLong, Car.HalfLong));
                o.Yaw = Mathf.MoveTowardsAngle(o.Yaw, Bearing(off) + 20f, 420f * dt);
                o.Pitch = Mathf.MoveTowards(o.Pitch, -24f, 150f * dt);
            }
            else if (!stuck) Turn(ref o.Yaw, ref o.Pitch, p.Look, -180f, 180f, -80f, 70f);

            var move = stuck || o.LookAway > 0f ? Vector2.zero : p.Move;
            if (move.sqrMagnitude > 1f) move = move.normalized;
            Vector2 ahead = Heading(o.Yaw), right = new Vector2(ahead.y, -ahead.x), way = ahead * move.y + right * move.x;

            // Up against a window they lean in, and stay there whichever way they look, until they step back.
            float side = Mathf.Sign(o.At.x), post = Mathf.Min(Mathf.Abs(o.At.y), Mathf.Abs(o.At.y + 1.33f));
            bool near = open && Since > Rules.WindowsDown * 0.6f && Mathf.Abs(o.At.y + 0.05f) < 1.3f && Mathf.Abs(o.At.x) < Car.HalfWide + Rules.Radius + 0.3f && way.x * side < 0.4f;
            leans = near && (leans || ahead.x * side < -0.25f);
            o.Lean = Vector2.MoveTowards(o.Lean, leans ? new Vector2(-side * Rules.LeanReach * Mathf.Clamp(post / 0.16f, 0.15f, 1f), 0f) : Vector2.zero, dt * 2.4f);
            o.Low = Mathf.MoveTowards(o.Low, leans ? 0.80f : p.Crouch && !stuck ? 1f : 0f, dt * 4f);

            float speed = Mathf.Lerp(Rules.WalkSpeed, Rules.LowSpeed, o.Low) * (Trouble == Nuisance.Truck && TroubleFor > Rules.HornTime ? 0.35f : 1f);
            var going = way * speed;
            o.Going = Vector2.Lerp(o.Going, going, 1f - Mathf.Exp(-12f * dt));
            var to = Car.Settle(o.At + o.Going * dt);
            walked += (to - o.At).magnitude;
            o.At = to;
            if (walked > 0.72f) { walked = 0f; Say(Happening.Step, new Vector3(to.x, 0f, to.y)); }
        }

        /// <summary>What the officer can do from here. How far they are with it is in Officer.Progress.</summary>
        public Reach InReach()
        {
            var o = Officer;
            if (Outcome != 0 || Phase == Phase.Rig) return Reach.None;
            if (Phase == Phase.Search)
                return Since < Rules.WindowsDown || o.Aim < 0 || Opened[o.Aim] ? Reach.None : Cost(o.Aim) > Budget ? Reach.TooDear : Reach.Spot;
            if (Trouble == Nuisance.Radio || o.LookAway > 0f || Since < Rules.GetOut) return Reach.None;
            if (Trouble == Nuisance.Hat) return (HatAt - o.At).magnitude < Rules.HatReach ? Reach.Hat : Reach.None;
            bool cruiser = (o.At - Car.CruiserDoor).magnitude < Rules.CruiserReach;
            if (Trouble == Nuisance.Siren) return cruiser || Tool == Tool.Headset ? Reach.Switch : Reach.None;
            if (Trouble == Nuisance.Truck && TroubleFor > Rules.HornTime) return Reach.None;
            if (Step == Step.Papers) return cruiser ? Reach.Papers : Reach.None;
            if (Step == Step.Ask) return (o.At - new Vector2(Car.Window.x, Car.Window.z)).magnitude < Rules.TalkReach ? Reach.Ask : Reach.None;
            return Step == Step.Done && Car.Gap(o.At) < 0.75f ? Reach.Search : Reach.None;
        }

        void Work(Pad p, float dt)
        {
            var o = Officer;
            if (p.Jump && !was1.Jump && o.SlapWait <= 0f && Car.Gap(o.At) < Rules.SlapReach && !Blind)
            {
                o.SlapWait = Rules.SlapWait; o.SlapAgo = 0f;
                Say(Happening.Slap, new Vector3(Mathf.Clamp(o.At.x, -0.7f, 0.7f), 1.53f, Mathf.Clamp(o.At.y, -1.9f, 0.6f)));
                if (Driver.Doing != Job.None || Driver.Holding) Say(Happening.Fumbled, Car.Lap);
                Drop();
                Driver.Startled = Rules.StartleTime;
            }
            bool press = p.Fire && !was1.Fire;
            float need = 0f;
            switch (InReach())
            {
                case Reach.Hat:
                    if (press) { o.HatOff = false; Over(); }
                    break;
                case Reach.Ask:
                    if (press) Ask();
                    break;
                case Reach.Switch: need = Rules.SwitchTime; break;
                case Reach.Papers: need = Rules.PapersTime; break;
                case Reach.Search: need = 0.6f; break;
            }
            if (need <= 0f) { o.Progress = 0f; return; }
            if (Step == Step.Papers && Trouble == Nuisance.None)
            {
                // What has been typed in stays.
                if (p.Fire)
                {
                    Papers += dt / need;
                    // Nobody can type and watch somebody else at the same time.
                    o.Pitch = Mathf.MoveTowards(o.Pitch, -18f, 140f * dt);
                    o.Yaw = Mathf.MoveTowardsAngle(o.Yaw, Bearing(Car.Computer - o.At), 260f * dt);
                }
                o.Progress = Papers;
                if (Papers < 1f) return;
                PapersDone = true;
                Step = Answered >= Rules.Questions ? Step.Done : Step.Ask;
                Say(Happening.PapersDone, new Vector3(Car.CruiserDoor.x, 1f, Car.CruiserDoor.y));
            }
            else
            {
                if (!p.Fire) { o.Progress = 0f; return; }
                o.Progress += dt / need;
                if (o.Progress < 1f) return;
                if (Trouble == Nuisance.Siren) Over(); else Open(0f);
            }
            o.Progress = 0f;
        }

        // ---------------------------------------------------------------- the talk

        void Ask()
        {
            var topic = Talk.Topics[Topic];
            int right = Story[Topic], n = topic.Answers.Length;
            Options[0] = right;
            do Options[1] = dice.Next(n); while (Options[1] == right);
            do Options[2] = dice.Next(n); while (Options[2] == right || Options[2] == Options[1]);
            Shuffle(Options);
            Step = Step.Answer; Speaking = Rules.AskTime; AnswerLeft = Rules.AnswerTime; Stalled = false; Said = -1;
            Say(Happening.Asked, new Vector3(Officer.At.x, 1.5f, Officer.At.y), Answered);
        }

        void Talking(Pad p, float dt)
        {
            if (Step == Step.Write)
            {
                Writing -= Interrupted ? 0f : dt;
                if (Writing > 0f) return;
                Answered++;
                Step = Answered >= Rules.PapersAfter && !PapersDone ? Step.Papers : Answered >= Rules.Questions ? Step.Done : Step.Ask;
                Say(Happening.WroteDown, new Vector3(Officer.At.x, 1.3f, Officer.At.y), Answered);
                return;
            }
            if (Step != Step.Answer) return;
            if (Speaking > 0f) { Speaking -= dt; return; }
            if (Interrupted) return; // nobody is listening
            AnswerLeft -= dt;
            int side = Pushed(p.Move.x, was0.Move.x), way = Pushed(p.Move.y, was0.Move.y);
            int pick = side < 0 ? 0 : side > 0 ? 2 : way > 0 ? 1 : -1;
            if (way < 0 && !Stalled)
            {
                Stalled = true; AnswerLeft += Rules.StallTime; Speaking = 0.6f;
                Suspect(Rules.StallWorth);
                Say(Happening.Stalled, Car.Eye, dice.Next(Talk.Stalls.Length));
                return;
            }
            if (pick < 0 && AnswerLeft > 0f) return;
            Said = pick; SaidAgo = 0f;
            bool right = pick >= 0 && Options[pick] == Story[Topic];
            if (!right) Suspect(pick < 0 ? Rules.SilentWorth : Rules.WrongWorth);
            Say(pick < 0 ? Happening.Silent : right ? Happening.Right : Happening.Wrong, Car.Eye, Answered);
            Step = Step.Write; Writing = Rules.WriteTime;
        }

        // ---------------------------------------------------------------- what the officer has to deal with

        void Troubles(Pad p, float dt)
        {
            if (Trouble == Nuisance.None)
            {
                if (Since < Rules.GetOut) return;
                troubleIn -= dt;
                if (troubleIn <= 0f) Start(Pick());
                return;
            }
            TroubleFor += dt;
            var o = Officer;
            switch (Trouble)
            {
                case Nuisance.Radio:
                    int x = Pushed(p.Move.x, was1.Move.x), y = Pushed(p.Move.y, was1.Move.y);
                    int key = y > 0 ? 0 : x > 0 ? 1 : y < 0 ? 2 : x < 0 ? 3 : -1;
                    if (key >= 0)
                    {
                        if (key == Code[CodeAt]) { CodeAt++; Say(Happening.CodeRight, o.Eye, CodeAt); }
                        else { CodeAt = 0; Say(Happening.CodeWrong, o.Eye); }
                    }
                    if (CodeAt >= CodeLong || TroubleFor > Rules.CallGivesUp) Over();
                    break;
                case Nuisance.Truck:
                    if (TroubleFor > Rules.HornTime && TroubleFor - dt <= Rules.HornTime) Say(Happening.TruckPasses, new Vector3(-4.4f, 1.5f, 0f));
                    if (TroubleFor > Rules.HornTime + Rules.BlindTime) Over();
                    break;
                case Nuisance.Hat:
                    // Just out of reach the first time.
                    if (!hopped && (HatAt - o.At).magnitude < 1.25f) { hopped = true; HatAt = Blown(HatAt, 1.6f, 3.2f); Say(Happening.HatHop, new Vector3(HatAt.x, 0.1f, HatAt.y)); }
                    break;
            }
        }

        Nuisance Pick()
        {
            for (int k = 0; k < 20; k++)
            {
                var n = (Nuisance)(1 + dice.Next(4));
                if (n == lastTrouble || n == Nuisance.Siren && (Officer.At - Car.CruiserDoor).magnitude < 5f) continue;
                return n;
            }
            return Nuisance.Truck;
        }

        /// <summary>For tests and tricks: something goes wrong right now.</summary>
        public void Start(Nuisance what)
        {
            Trouble = lastTrouble = what;
            TroubleFor = 0f;
            var o = Officer;
            o.Progress = 0f;
            var at = new Vector3(o.At.x, 1.4f, o.At.y);
            switch (what)
            {
                case Nuisance.Radio:
                    CodeAt = 0; CodeLong = Tool == Tool.Headset ? Rules.CallLengthHeadset : Rules.CallLength;
                    for (int i = 0; i < Code.Length; i++) Code[i] = dice.Next(4);
                    break;
                case Nuisance.Hat: o.HatOff = true; hopped = false; HatAt = Blown(o.At, 4.2f, 6.5f); break;
                case Nuisance.Siren: at = new Vector3(Car.Cruiser.x, 1.6f, Car.Cruiser.y); break;
            }
            Say(Happening.Trouble, at, (int)what);
        }

        void Over()
        {
            Say(Happening.TroubleOver, Officer.Eye, (int)Trouble);
            Trouble = Nuisance.None;
            troubleIn = Roll(Rules.TroubleLeast, Rules.TroubleMost);
        }

        /// <summary>Somewhere the hat could land, so far from there: never on a car, never in the road.</summary>
        Vector2 Blown(Vector2 from, float least, float most)
        {
            var best = from; float good = -99f;
            for (int k = 0; k < 24; k++)
            {
                var at = from + Heading(Roll(0f, 360f)) * Roll(least, most);
                var free = Car.Settle(at);
                bool ok = (free - at).sqrMagnitude < 0.0001f && at.x > Car.Low.x + 0.2f && Car.Gap(at) > 0.4f;
                // Rather away from the car than along it.
                float score = (ok ? 10f : 0f) + Car.Gap(free) * 0.7f + Roll() * 2f;
                if (score > good) { good = score; best = free; }
            }
            return best;
        }

        void Eyes(float dt)
        {
            var eye = Officer.Eye;
            var way = Way(Officer.Yaw, Officer.Pitch);
            // Whether the driver should feel watched, busy or not.
            float look = 0f;
            if (!Blind)
            {
                var to = Car.Held - eye;
                float off = Off(way, to);
                if (off < Rules.Cone + 8f && to.magnitude < Rules.SightRange + 1.5f && Car.Clear(eye, Car.Held)) look = off < Rules.Cone ? 1f : 0.5f;
            }
            Watching = Mathf.MoveTowards(Watching, look, dt * 8f);

            float shows = Exposed(out var where), before = Sure;
            if (shows > 0f && !Blind)
            {
                var to = where - eye;
                float off = Off(way, to), far = to.magnitude;
                if (off < Rules.Cone && far < Rules.SightRange && Car.Clear(eye, where))
                {
                    float rate = shows * Mathf.Lerp(1f, 0.35f, off / Rules.Cone) * Mathf.Lerp(1f, 0.4f, Mathf.InverseLerp(1.7f, Rules.SightRange, far)) / Rules.SureTime * dt;
                    Sure += rate;
                    Suspect(rate * Rules.GlimpseWorth);
                    if (Sure > 0.3f && before <= 0.3f) Say(Happening.Spotted, where);
                    if (Sure >= 1f) End(Ending.RedHanded);
                    return;
                }
            }
            Sure = Mathf.Max(0f, Sure - Rules.SureFades * dt);
        }

        // ---------------------------------------------------------------- the search

        /// <summary>Step out of... no, stay in the car, sir. by: 1 if it was suspicion that did it.</summary>
        public void Open(float by)
        {
            Phase = Phase.Search; Since = 0f; Clock = Rules.SearchSeconds;
            Trouble = Nuisance.None;
            Officer.HatOff = false; Officer.LookAway = 0f; Officer.Progress = 0f;
            Drop();
            Budget = Rules.BudgetFor(Suspicion) + (Tool == Tool.Crowbar ? 1 : 0);
            Sure = 0f;
            Say(Happening.SearchBegins, new Vector3(0f, 1f, 0f), by);
        }

        void Search(Pad d, Pad o, float dt)
        {
            Legs(o, dt);
            Driver.Low = Mathf.MoveTowards(Driver.Low, 1f, dt * 4f);
            Watching = 1f;
            if (Since < Rules.WindowsDown) return;
            if (Left > 0) { Say(Happening.Found, Driver.Holding ? Car.Lap : Car.Bag, -1); End(Ending.PlainSight); return; }
            Clock -= dt;
            Heart(d, dt);

            var me = Officer;
            var way = Way(me.Yaw, me.Pitch);
            int aim = LookedAt(me.Eye, way, false, Rules.SearchReach, 1.2f, 0.14f);
            if (aim != me.Aim) { me.Aim = aim; me.Progress = 0f; }
            if (Tool == Tool.Dog && !Sniffed && o.Reload && !was1.Reload)
            {
                Sniffed = true;
                var smells = new int[3];
                for (int i = 0; i < Inside.Length; i++) smells[Car.Spots[i].Zone] += Inside[i];
                SniffSaid = smells[1] > smells[0] ? 1 : 0;
                if (smells[2] > smells[SniffSaid]) SniffSaid = 2;
                Say(Happening.Sniff, new Vector3(Car.Cruiser.x + 0.8f, 1.1f, Car.Cruiser.y + 0.5f), SniffSaid);
            }
            if (InReach() == Reach.Spot && o.Fire)
            {
                if (me.Progress <= 0f) Say(Happening.Searching, Car.Spots[aim].At, aim);
                me.Progress += dt / (Car.Spots[aim].Hard ? Rules.SearchHard : Rules.SearchEasy);
                if (me.Progress >= 1f)
                {
                    me.Progress = 0f;
                    Budget -= Cost(aim);
                    Opened[aim] = true;
                    if (Inside[aim] > 0) { Say(Happening.Found, Car.Spots[aim].At, aim); End(Ending.Found); return; }
                    Say(Happening.Empty, Car.Spots[aim].At, aim);
                    bool any = false;
                    for (int i = 0; i < Opened.Length; i++) any |= !Opened[i] && Cost(i) <= Budget;
                    if (!any) { End(Ending.NothingFound); return; }
                }
            }
            else me.Progress = 0f;
            if (Clock <= 0f) End(Ending.TooSlow);
        }

        /// <summary>How near the officer is to something that shouldn't be there, 0 to 1. It's what makes the driver's heart race.</summary>
        public float Warm()
        {
            float most = 0f;
            var o = Officer;
            for (int i = 0; i < Inside.Length; i++)
            {
                if (Inside[i] == 0 || Opened[i]) continue;
                if (o.Aim == i) return 1f;
                most = Mathf.Max(most, 0.75f * (1f - Mathf.InverseLerp(0.5f, 2.2f, (Car.Spots[i].At - o.Eye).magnitude)));
            }
            return most;
        }

        void Heart(Pad p, float dt)
        {
            var d = Driver;
            d.Flinching = Mathf.Max(0f, d.Flinching - dt);
            d.BeatLasts = Mathf.MoveTowards(d.BeatLasts, Mathf.Lerp(Rules.BeatSlow, Rules.BeatFast, Warm()), dt * 0.9f);
            float before = d.Beat;
            d.Beat += dt / d.BeatLasts;
            if (d.Flinching > 0f) { d.Beat = Mathf.Repeat(d.Beat, 1f); hit = true; return; }
            // The beat itself is in the middle.
            if (before < 0.5f && d.Beat >= 0.5f) Say(Happening.Beat, Car.Eye);
            if (p.Fire && !was0.Fire)
            {
                if (!hit && Mathf.Abs(d.Beat - 0.5f) * d.BeatLasts < Rules.BeatWindow) { hit = true; d.Nerve = Mathf.Min(1f, d.Nerve + Rules.NerveHit); }
                else Lose();
            }
            if (d.Beat < 1f) return;
            d.Beat -= 1f;
            if (!hit) Lose();
            hit = false;
        }

        void Lose()
        {
            var d = Driver;
            d.Nerve -= Rules.NerveMiss;
            Say(Happening.Missed, Car.Eye);
            if (d.Nerve > 0f) return;
            d.Nerve = 1f; d.Flinching = Rules.FlinchTime;
            Say(Happening.Flinch, Car.Eye);
        }

        void End(Ending how)
        {
            Ending = how;
            Outcome = how == Ending.RedHanded || how == Ending.PlainSight || how == Ending.Found ? 1 : 2;
            Say(Happening.Over, Car.Eye, Outcome);
        }
    }
}
