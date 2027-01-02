using UnityEngine;

namespace TrafficStop.Sim
{
    public sealed class Driver
    {
        /// <summary>Where they look: 0 is straight ahead.</summary>
        public float Yaw, Pitch;
        /// <summary>What they look at: a spot, StopSim.LooseAim and up for what lies about, StopSim.OutAim for the window, or -1.</summary>
        public int Aim = -1;
        public Job Doing;
        public int Which = -1;
        public float Progress;
        /// <summary>A piece is in their hand; how far down in their lap it is.</summary>
        public bool Holding;
        public float Low;
        public int LooksLeft = Rules.LookTheres;
        public float LookWait, Startled;
        /// <summary>While the officer has a look: how far through a heartbeat, how long one is, how calm they are, and how long everybody can see that they aren't.</summary>
        public float Beat, BeatLasts = Rules.BeatSlow, Nerve = 1f, Flinching;
        public bool Covered => Low > 0.6f;
    }

    public sealed class Officer
    {
        public Vector2 At = Car.OfficerStart, Going, Lean;
        public float Yaw, Pitch, Low;
        public bool HatOff;
        public float SlapWait, SlapAgo = 9f, PressWait, PressAgo = 9f;
        /// <summary>Seconds of "Look over there!" left, and which way they look for it.</summary>
        public float LookAway, AwayYaw;
        /// <summary>How far they are with whatever they hold the button for, and the spot they look at or into.</summary>
        public float Progress;
        public int Aim = -1;
        public float EyeHigh => Mathf.Lerp(Rules.EyeHigh, Rules.EyeLow, Low);
        public Vector3 Eye => new Vector3(At.x + Lean.x, EyeHigh, At.y + Lean.y);
    }

    /// <summary>What the officer could do where they stand.</summary>
    public enum Reach : byte { None, Ask, Papers, Switch, Hat, Spot }

    /// <summary>
    /// The whole game without a single scene object: call Tick 60 times a second with what both players press, and read the rest.
    /// Player 0 here is always the driver and player 1 the officer; who that is, is up to ProbableCause.
    /// </summary>
    public sealed class StopSim
    {
        public const int LooseAim = 100, OutAim = 200;

        public readonly Driver Driver = new Driver();
        public readonly Officer Officer = new Officer { Yaw = 0f };

        public Phase Phase;
        /// <summary>Clock: what's left of this phase, but a look doesn't take anything off it. Since: how long ago the driver was pulled over, or it all began.</summary>
        public float Time, Clock = Rules.HideSeconds, Since;
        public int Outcome;
        public Ending Ending;

        // The goods.
        /// <summary>What still lies about, in the order of Car.Loose.</summary>
        public readonly bool[] Loose = new bool[Rules.Pieces];
        public readonly bool[] Crooked = new bool[Car.Spots.Length], Opened = new bool[Car.Spots.Length];
        public readonly int[] Inside = new int[Car.Spots.Length];
        /// <summary>How many are out of the window, and for each of those how long until it's in the river (less than nothing: it is).</summary>
        public int Gone;
        public readonly float[] Falls = new float[Rules.Pieces];
        /// <summary>Thrown while they were told to look elsewhere: nobody hears those land.</summary>
        readonly bool[] unheard = new bool[Rules.Pieces];

        public bool DriverReady, OfficerReady;
        public Tool Tool = Tool.Crowbar;
        /// <summary>Which answer is true, for every topic.</summary>
        public readonly int[] Story = new int[Talk.Topics.Length];

        // The talk.
        public Step Step;
        public int Answered;
        public readonly int[] Order = new int[Talk.Topics.Length], Options = new int[3];
        public float Speaking, AnswerLeft, Writing, Papers;
        public bool Stalled, PapersDone, WindowsDown;
        public int Said = -1;
        public float SaidAgo = 9f;
        public int Topic => Order[Mathf.Min(Answered, Rules.Questions - 1) % Order.Length];

        // What goes wrong.
        public Nuisance Trouble;
        public float TroubleFor;
        /// <summary>What there are signs of already, and how long until it's there.</summary>
        public Nuisance Coming;
        public float ComingIn;
        public readonly int[] Code = new int[Rules.CallLength];
        public int CodeAt, CodeLong;
        public Vector2 HatAt;
        bool hopped;
        /// <summary>Until the next thing goes wrong.</summary>
        public float TroubleIn = Rules.FirstTrouble;
        Nuisance nextTrouble, lastTrouble;

        // What the officer thinks, and the look that they get after a lie.
        public float Suspicion = Rules.StartSuspicion, Sure, Watching;
        /// <summary>How long they have been at it, and how many more things they may open.</summary>
        public float LookFor;
        public int Budget;
        public int SniffSaid = -1;
        bool lied, sniffed;

        public const int Kept = 24;
        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random dice;
        Pad was0, was1;
        bool hit, leans;
        float walked, pressed = 9f;

        public StopSim(int seed)
        {
            dice = new System.Random(seed);
            for (int i = 0; i < Story.Length; i++) { Story[i] = dice.Next(Talk.Topics[i].Answers.Length); Order[i] = i; }
            Shuffle(Order);
            for (int i = 0; i < Loose.Length; i++) Loose[i] = true;
            for (int n = 0; n < Rules.Decoys;) { int i = dice.Next(Crooked.Length); if (!Crooked[i]) { Crooked[i] = true; n++; } }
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

        /// <summary>How many are out in the open or in hand; put away; and still on their way down.</summary>
        public int Left { get { int n = Driver.Holding ? 1 : 0; foreach (bool l in Loose) if (l) n++; return n; } }
        public int Hidden { get { int n = 0; foreach (int i in Inside) n += i; return n; } }
        public int Falling { get { int n = 0; for (int i = 0; i < Gone; i++) if (Falls[i] > 0f) n++; return n; } }
        /// <summary>Headlights in their eyes.</summary>
        public bool Glare => Trouble == Nuisance.Car || Trouble == Nuisance.Truck;
        /// <summary>The officer can't look at anything: on the radio, blinded, or told there's a bear.</summary>
        public bool Blind => Trouble == Nuisance.Radio || Glare || Officer.LookAway > 0f || Phase == Phase.Stop && Since < Rules.GetOut;
        /// <summary>Nobody can hold a conversation like this.</summary>
        public bool Interrupted => Trouble != Nuisance.None || Officer.LookAway > 0f;
        /// <summary>"Windows down, please": the far one stays shut until the officer has asked something. The last moment for it is when a look has only just begun.</summary>
        public bool CanThrow => WindowsDown && (Phase == Phase.Stop || Settling);
        /// <summary>The officer is about to have a look, and hands can still move.</summary>
        public bool Settling => Phase == Phase.Look && LookFor < Rules.WindowsDown;
        /// <summary>So loud that small noises are lost.</summary>
        public bool Loud => Trouble == Nuisance.Siren || Trouble == Nuisance.Truck || Trouble == Nuisance.Radio;

        public void Tick(Pad driver, Pad officer, float dt)
        {
            if (Outcome != 0) return;
            Time += dt; Since += dt; SaidAgo += dt;
            Turn(ref Driver.Yaw, ref Driver.Pitch, driver.Look, -128f, 172f, -84f, 48f);
            pressed = driver.Fire ? was0.Fire ? pressed + dt : 0f : 9f;
            Fall(dt);
            if (Outcome != 0) return;
            switch (Phase)
            {
                case Phase.Hide: Hide(driver, officer, dt); break;
                case Phase.Stop: Stop(driver, officer, dt); break;
                default: Look(driver, officer, dt); break;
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

        /// <summary>How squarely somebody looks at that: 0 is right at it, and from 1 on they don't.</summary>
        static float Miss(Vector3 eye, Vector3 way, Vector3 at, float size, float reach)
        {
            var to = at - eye;
            float far = to.magnitude;
            return far > reach ? 9f : Off(way, to) / Mathf.Clamp(Mathf.Atan2(size, far) * Mathf.Rad2Deg, 7f, 26f);
        }

        /// <summary>The spot the officer looks into, or -1.</summary>
        int Peeks()
        {
            int best = -1; float least = 1f;
            var way = Way(Officer.Yaw, Officer.Pitch);
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                float off = Miss(Officer.Eye, way, Car.Spots[i].At, Mathf.Max(0.14f, Car.Spots[i].Size) * 1.2f, Rules.SearchReach);
                if (off < least) { least = off; best = i; }
            }
            return best;
        }

        /// <summary>
        /// What the driver looks at, of what they could do something with: with empty hands whatever has a piece in it, and otherwise
        /// wherever one could go. What they're busy with they don't lose that easily.
        /// </summary>
        int Aims()
        {
            var d = Driver;
            var eye = Car.EyeAt(d.Yaw);
            var way = Way(d.Yaw, d.Pitch);
            int best = -1; float least = 1f;
            void Try(int what, Vector3 at, float size)
            {
                float off = Miss(eye, way, at, size * (d.Doing != Job.None && d.Which == what ? 1.7f : 1.15f), 9f);
                if (off < least) { least = off; best = what; }
            }
            bool full = d.Holding && d.Doing != Job.Take;
            for (int i = 0; i < Car.Spots.Length; i++) if (full || Inside[i] > 0) Try(i, Car.Spots[i].At, Car.Spots[i].Size);
            if (!full) for (int i = 0; i < Loose.Length; i++) if (Loose[i]) Try(LooseAim + i, Car.Loose[i], Car.LooseSize);
            if (full && CanThrow) Try(OutAim, Car.FarWindow, Car.FarSize);
            return best;
        }

        /// <summary>Where that is, for anything the driver can aim at.</summary>
        public static Vector3 Place(int aim) => aim == OutAim ? Car.FarWindow : aim >= LooseAim ? Car.Loose[aim - LooseAim] : aim >= 0 ? Car.Spots[aim].At : Car.Held;

        // ---------------------------------------------------------------- before it all

        void Hide(Pad d, Pad o, float dt)
        {
            Clock -= dt;
            Hands(d, dt);
            if (!DriverReady && d.Jump && !was0.Jump) { DriverReady = true; Say(Happening.Ready, Car.Eye, 0f); }
            if (!OfficerReady)
            {
                int push = Pushed(o.Move.x, was1.Move.x);
                if (push != 0) Tool = (Tool)(((int)Tool + push + 3) % 3);
                if (o.Jump && !was1.Jump || o.Fire && !was1.Fire && Time > 1f) { OfficerReady = true; Say(Happening.Ready, Car.Eye, 1f); }
            }
            if (Clock > 0f && !(DriverReady && OfficerReady)) return;

            Phase = Phase.Stop; Since = 0f; Clock = Rules.StopSeconds;
            Officer.At = Car.OfficerStart; Officer.Yaw = 0f; Officer.Pitch = -4f;
            Say(Happening.PulledOver, new Vector3(Car.Cruiser.x, 1f, Car.Cruiser.y));
        }

        // ---------------------------------------------------------------- on the bridge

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
            if (Answered >= Rules.Questions) { End(Ending.Impounded); return; }
            if ((lied || Suspicion >= 1f && Since > Rules.GetOut) && !Interrupted) { Open(lied ? 0f : 1f); return; }
            if (Clock <= 0f) End(Ending.ShiftOver);
        }

        /// <summary>What's out of the window comes down, look or no look.</summary>
        void Fall(float dt)
        {
            for (int i = 0; i < Gone; i++)
            {
                if (Falls[i] <= 0f) continue;
                Falls[i] -= dt;
                if (Falls[i] > 0f) continue;
                bool heard = Phase == Phase.Stop && !Loud && !unheard[i] && Officer.LookAway <= 0f && (Officer.At - new Vector2(Car.FarWindow.x, Car.FarWindow.z)).magnitude < 5f;
                Say(Happening.Splash, Car.River + new Vector3(0f, 0f, 0.8f * (i % 3 - 1)), heard ? 1f : 0f);
                if (heard) Suspect(Rules.SplashWorth);
            }
            if (Gone >= Rules.Pieces && Falling == 0) End(Ending.AllGone);
        }

        /// <summary>What there is to be seen of what they have in their hands, and where. 0: nothing.</summary>
        public float Exposed(out Vector3 where)
        {
            var d = Driver;
            where = Car.Held;
            float t = Mathf.Clamp01(d.Progress * 3f);
            switch (d.Doing)
            {
                case Job.Take when d.Which < LooseAim: where = Place(d.Which); return Rules.SeenStashing * t;
                case Job.Stash: where = Vector3.Lerp(Car.Held, Place(d.Which), t); return Rules.SeenStashing;
                case Job.Throw: where = Vector3.Lerp(Car.Held, Car.FarWindow, 0.3f + 0.7f * d.Progress); return Rules.SeenThrowing;
            }
            if (!d.Holding) return 0f;
            if (d.Startled > 0f) return Rules.SeenHolding;
            where = Vector3.Lerp(Car.Held, Car.Lap, d.Low);
            return Mathf.Lerp(Rules.SeenHolding, Rules.SeenCovered, d.Low);
        }

        /// <summary>How long they have to keep at it.</summary>
        static float Lasts(Job job, int which) => job == Job.Throw ? Rules.ThrowTime : job == Job.Stash ? Car.Spots[which].Takes : which >= LooseAim ? Rules.TakeTime : Car.Spots[which].Takes * Rules.OutAgain;

        void Hands(Pad p, float dt)
        {
            var d = Driver;
            d.Startled = Mathf.Max(0f, d.Startled - dt);
            d.Aim = Aims();
            bool cover = p.Crouch && d.Startled <= 0f;
            d.Low = Mathf.MoveTowards(d.Low, cover ? 1f : 0f, dt * (cover ? 7f : 5f));
            if (d.Startled > 0f || cover) { Drop(); return; }

            if (d.Doing == Job.None)
            {
                // One press for one thing, though it may come a moment too early.
                if (!p.Fire || pressed > Rules.PressLasts || d.Low > 0.5f || d.Aim < 0) return;
                if (d.Aim == OutAim) Begin(Job.Throw, OutAim);
                else if (!d.Holding) Begin(Job.Take, d.Aim);
                else if (Inside[d.Aim] < Car.Spots[d.Aim].Holds) Begin(Job.Stash, d.Aim);
                else return;
                pressed = 9f;
                if (d.Which < LooseAim) Say(Happening.Opened, Place(d.Which), d.Which);
                return;
            }
            if (!p.Fire || d.Aim != d.Which) { Drop(); return; }
            d.Progress += dt / Lasts(d.Doing, d.Which);
            if (d.Progress < 1f) return;
            int which = d.Which;
            switch (d.Doing)
            {
                case Job.Take:
                    d.Holding = true;
                    if (which >= LooseAim) Loose[which - LooseAim] = false; else { Inside[which]--; Shut(which, 0.6f); }
                    Say(Happening.Took, Place(which), which);
                    break;
                case Job.Stash:
                    d.Holding = false; Inside[which]++;
                    Say(Happening.Stashed, Place(which), which);
                    Shut(which, 1f);
                    break;
                default:
                    d.Holding = false; unheard[Gone] = Officer.LookAway > 0f; Falls[Gone++] = Rules.FallTime;
                    Say(Happening.Thrown, Car.FarWindow, Gone);
                    break;
            }
            Drop();
        }

        /// <summary>A lid goes back on, and not always quietly, or straight.</summary>
        void Shut(int which, float loud)
        {
            var spot = Car.Spots[which];
            if (Roll() < Rules.Askew) Crooked[which] = true;
            if (Phase == Phase.Hide || Loud) return;
            if (which == Car.Horn && Roll() < 0.4f) { Say(Happening.Honk, spot.At, which); Suspect(Rules.HonkWorth); }
            else if (Roll() < spot.Loud * loud && Car.Gap(Officer.At) < 3.5f) { Say(Happening.Noise, spot.At, which); Suspect(Rules.NoiseWorth); }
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
            // Out over the water, away from the car.
            o.AwayYaw = Bearing(o.At.x < 0f ? new Vector2(-1f, 0.5f) : new Vector2(1f, 0.5f));
            o.Progress = 0f;
            Suspect(Rules.LookWorth);
            Say(Happening.LookThere, Car.Eye, Rules.LookTheres - 1 - d.LooksLeft);
        }

        void Legs(Pad p, float dt)
        {
            var o = Officer;
            o.SlapWait = Mathf.Max(0f, o.SlapWait - dt); o.SlapAgo += dt; o.PressWait = Mathf.Max(0f, o.PressWait - dt); o.PressAgo += dt;
            bool open = Phase == Phase.Look, stuck = Trouble == Nuisance.Radio || Phase == Phase.Stop && Since < Rules.GetOut;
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
            bool near = open && LookFor > Rules.WindowsDown * 0.6f && Mathf.Abs(o.At.y + 0.05f) < 1.3f && Mathf.Abs(o.At.x) < Car.HalfWide + Rules.Radius + 0.3f && way.x * side < 0.4f;
            leans = near && (leans || ahead.x * side < -0.25f);
            o.Lean = Vector2.MoveTowards(o.Lean, leans ? new Vector2(-side * Rules.LeanReach * Mathf.Clamp(post / 0.16f, 0.15f, 1f), 0f) : Vector2.zero, dt * 2.4f);
            o.Low = Mathf.MoveTowards(o.Low, leans ? 0.80f : p.Crouch && !stuck ? 1f : 0f, dt * 4f);

            float speed = Mathf.Lerp(Rules.WalkSpeed, Rules.LowSpeed, o.Low) * (Glare ? 0.35f : 1f);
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
            if (Outcome != 0 || Phase == Phase.Hide) return Reach.None;
            if (Phase == Phase.Look) return LookFor < Rules.WindowsDown || o.Aim < 0 || Opened[o.Aim] || Budget <= 0 ? Reach.None : Reach.Spot;
            if (Trouble == Nuisance.Radio || Glare || o.LookAway > 0f || Since < Rules.GetOut) return Reach.None;
            if (Trouble == Nuisance.Hat) return (HatAt - o.At).magnitude < Rules.HatReach ? Reach.Hat : Reach.None;
            bool cruiser = (o.At - Car.CruiserDoor).magnitude < Rules.CruiserReach;
            if (Trouble == Nuisance.Siren) return cruiser || Tool == Tool.Headset ? Reach.Switch : Reach.None;
            if (Step == Step.Papers) return cruiser ? Reach.Papers : Reach.None;
            return Step == Step.Ask && AtWindow ? Reach.Ask : Reach.None;
        }

        bool AtWindow => (Officer.At - new Vector2(Car.Window.x, Car.Window.z)).magnitude < Rules.TalkReach;
        /// <summary>The driver is thinking about what to say, and the clock runs.</summary>
        public bool Thinking => Phase == Phase.Stop && Step == Step.Answer && Speaking <= 0f && !Interrupted;
        public bool CanPress => Thinking && AtWindow && Officer.PressWait <= 0f;
        public bool CanSlap => Phase == Phase.Stop && Officer.SlapWait <= 0f && Car.Gap(Officer.At) < Rules.SlapReach && !Blind;

        void Work(Pad p, float dt)
        {
            var o = Officer;
            if (p.Jump && !was1.Jump && CanSlap) Slap();
            if (p.Reload && !was1.Reload && CanPress) Press();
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
                Step = Step.Ask;
                Say(Happening.PapersDone, new Vector3(Car.CruiserDoor.x, 1f, Car.CruiserDoor.y));
            }
            else
            {
                if (!p.Fire) { o.Progress = 0f; return; }
                o.Progress += dt / need;
                if (o.Progress < 1f) return;
                Over();
            }
            o.Progress = 0f;
        }

        /// <summary>A hand on the roof: whatever they were at is over, whatever they held is on the seat, and they had better say something.</summary>
        void Slap()
        {
            var o = Officer; var d = Driver;
            o.SlapWait = Rules.SlapWait; o.SlapAgo = 0f;
            float off = Thinking ? Mathf.Max(0f, Mathf.Min(Rules.SlapShaves, AnswerLeft - Rules.SlapLeaves)) : 0f;
            AnswerLeft -= off;
            Say(Happening.Slap, new Vector3(Mathf.Clamp(o.At.x, -0.7f, 0.7f), 1.53f, Mathf.Clamp(o.At.y, -1.9f, 0.6f)), off);
            if (d.Holding)
                for (int i = 0; i < Loose.Length; i++)
                {
                    if (Loose[i]) continue;
                    Loose[i] = true; d.Holding = false;
                    Say(Happening.Fumbled, Car.Loose[i], LooseAim + i);
                    break;
                }
            Drop();
            d.Startled = Rules.StartleTime;
        }

        /// <summary>"Let me ask that again": no answer is where it was, and there's no more stalling.</summary>
        void Press()
        {
            Officer.PressWait = Rules.PressWait; Officer.PressAgo = 0f;
            int first = Options[0];
            if (Roll() < 0.5f) { Options[0] = Options[1]; Options[1] = Options[2]; Options[2] = first; }
            else { Options[0] = Options[2]; Options[2] = Options[1]; Options[1] = first; }
            Stalled = true;
            Speaking = Rules.PressTime;
            Say(Happening.Pressed, new Vector3(Officer.At.x, 1.5f, Officer.At.y), Answered);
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
            WindowsDown = true;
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
                Step = Answered >= Rules.PapersAfter && !PapersDone ? Step.Papers : Step.Ask;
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
            lied = !right; // which gets the officer a look, and so does saying nothing
            Say(pick < 0 ? Happening.Silent : right ? Happening.Right : Happening.Wrong, Car.Eye, Answered);
            Step = Step.Write; Writing = Rules.WriteTime;
        }

        // ---------------------------------------------------------------- what the officer has to deal with

        void Troubles(Pad p, float dt)
        {
            if (Trouble == Nuisance.None)
            {
                if (Since < Rules.GetOut) return;
                TroubleIn -= dt;
                if (nextTrouble == Nuisance.None && TroubleIn < 4.6f) nextTrouble = Pick();
                if (Coming == Nuisance.None && nextTrouble != Nuisance.None && TroubleIn <= Rules.Warning(nextTrouble))
                {
                    Coming = nextTrouble;
                    Say(Happening.Warning, Coming == Nuisance.Siren ? new Vector3(Car.Cruiser.x, 1.6f, Car.Cruiser.y) : Officer.Eye, (int)Coming);
                }
                ComingIn = Mathf.Max(0f, TroubleIn);
                if (TroubleIn <= 0f) Start(Coming);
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
                case Nuisance.Car: case Nuisance.Truck:
                    if (TroubleFor > Rules.PassesAt && TroubleFor - dt <= Rules.PassesAt) Say(Happening.CarPasses, new Vector3(-7.7f, 1.5f, 0f), (int)Trouble);
                    if (TroubleFor > (Trouble == Nuisance.Car ? Rules.CarBlinds : Rules.TruckBlinds)) Over();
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
                var n = (Nuisance)(1 + dice.Next(5));
                if (n == lastTrouble || n == Nuisance.Siren && (Officer.At - Car.CruiserDoor).magnitude < 5f) continue;
                return n;
            }
            return Nuisance.Truck;
        }

        /// <summary>For tests and tricks: something goes wrong right now.</summary>
        public void Start(Nuisance what)
        {
            Trouble = lastTrouble = what;
            Coming = nextTrouble = Nuisance.None;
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
            TroubleIn = Roll(Rules.TroubleLeast, Rules.TroubleMost);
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

            // Whatever shows most of all.
            float hand = Exposed(out var where);
            float most = 0f, before = Sure;
            bool lies = false;
            Vector3 seen = default;
            void Try(Vector3 at, float shows, bool loose)
            {
                if (shows <= 0f) return;
                var to = at - eye;
                float off = Off(way, to), far = to.magnitude;
                if (off >= Rules.Cone || far >= Rules.SightRange || !Car.Clear(eye, at)) return;
                shows *= Mathf.Lerp(1f, 0.35f, off / Rules.Cone) * Mathf.Lerp(1f, 0.4f, Mathf.InverseLerp(1.7f, Rules.SightRange, far));
                if (shows > most) { most = shows; seen = at; lies = loose; }
            }
            if (!Blind)
            {
                Try(where, hand, false);
                for (int i = 0; i < Loose.Length; i++) if (Loose[i]) Try(Car.Loose[i], Rules.SeenLoose, true);
            }
            if (most <= 0f)
            {
                Sure = Mathf.Max(0f, Sure - Rules.SureFades * dt);
                if (Sure <= 0f && Suspicion < 1f) Suspect(-Rules.SuspicionCools * dt); // a full one waits for its look
                return;
            }
            float rate = most / Rules.SureTime * dt;
            Sure += rate;
            Suspect(rate * Rules.GlimpseWorth);
            if (Sure > 0.3f && before <= 0.3f) Say(Happening.Spotted, seen);
            if (Sure >= 1f) End(lies ? Ending.PlainSight : Ending.RedHanded);
        }

        // ---------------------------------------------------------------- a look, after a lie

        /// <summary>Hands on the wheel, please. by: 1 if it was suspicion that did it, 0 if it was a lie.</summary>
        public void Open(float by)
        {
            Phase = Phase.Look; LookFor = 0f; lied = sniffed = false;
            Officer.Progress = 0f;
            // Whatever was coming goes by without them.
            Coming = nextTrouble = Nuisance.None;
            TroubleIn = Mathf.Max(TroubleIn, Rules.Warning(Nuisance.Car) + 0.5f);
            Budget = Rules.LooksWith(Tool);
            SniffSaid = -1;
            Driver.Nerve = 1f; Driver.Beat = 0f; Driver.Flinching = 0f; hit = true;
            Say(Happening.LookBegins, new Vector3(0f, 1f, 0f), by);
        }

        void Close()
        {
            Phase = Phase.Stop;
            Suspicion = Mathf.Min(Suspicion, Rules.AfterLook);
            Sure = 0f; Budget = 0;
            Officer.Aim = -1; Officer.Progress = 0f;
            for (int i = 0; i < Opened.Length; i++) { Crooked[i] |= Opened[i]; Opened[i] = false; }
            Say(Happening.LookOver, Officer.Eye);
        }

        void Look(Pad d, Pad o, float dt)
        {
            LookFor += dt;
            Legs(o, dt);
            Watching = 1f;
            // The last chance to get rid of anything.
            if (LookFor < Rules.WindowsDown) { Hands(d, dt); Eyes(dt); return; }
            if (Driver.Doing != Job.None) Drop();
            Driver.Low = Mathf.MoveTowards(Driver.Low, 1f, dt * 4f);
            if (Left > 0)
            {
                var at = Driver.Holding ? Car.Lap : Car.Loose[System.Array.IndexOf(Loose, true)];
                Say(Happening.Found, at, -1); End(Ending.PlainSight);
                return;
            }
            Heart(d, dt);
            if (Tool == Tool.Dog && !sniffed)
            {
                sniffed = true;
                var smells = new int[3];
                for (int i = 0; i < Inside.Length; i++) smells[Car.Spots[i].Zone] += Inside[i];
                SniffSaid = smells[1] > smells[0] ? 1 : 0;
                if (smells[2] > smells[SniffSaid]) SniffSaid = 2;
                if (smells[SniffSaid] == 0) SniffSaid = 3; // the river, probably
                Say(Happening.Sniff, new Vector3(Car.Cruiser.x + 0.8f, 1.1f, Car.Cruiser.y + 0.5f), SniffSaid);
            }

            var me = Officer;
            int aim = Peeks();
            if (aim != me.Aim) { me.Aim = aim; me.Progress = 0f; }
            if (InReach() == Reach.Spot && o.Fire)
            {
                if (me.Progress <= 0f) Say(Happening.Searching, Car.Spots[aim].At, aim);
                me.Progress += dt / (Car.Spots[aim].Hard ? Rules.SearchHard : Rules.SearchEasy);
                if (me.Progress >= 1f)
                {
                    me.Progress = 0f;
                    Budget--;
                    Opened[aim] = true;
                    if (Inside[aim] > 0) { Say(Happening.Found, Car.Spots[aim].At, aim); End(Ending.Found); return; }
                    Say(Happening.Empty, Car.Spots[aim].At, aim);
                    // Long enough to see that there's nothing in there.
                    if (Budget <= 0) LookFor = Mathf.Max(LookFor, Rules.LookSeconds - 0.8f);
                }
            }
            else me.Progress = 0f;
            if (LookFor >= Rules.LookSeconds) Close();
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
            Outcome = how <= Ending.Impounded ? 1 : 2;
            Say(Happening.Over, Car.Eye, Outcome);
        }
    }
}
