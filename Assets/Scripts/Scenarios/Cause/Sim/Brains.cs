using UnityEngine;

namespace TrafficStop.Sim
{
    /// <summary>
    /// The computer players. They press the same buttons as a person, and only act on what someone in their place could see or hear.
    /// </summary>
    public abstract class Brain
    {
        protected readonly StopSim sim;
        /// <summary>0 = easy, 1 = hard.</summary>
        protected readonly float skill;
        protected readonly System.Random luck;
        protected int heard;
        float wobble;

        protected Brain(StopSim sim, float skill, int seed) { this.sim = sim; this.skill = Mathf.Clamp01(skill); luck = new System.Random(seed); }

        public abstract Pad Think(float dt);

        protected float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        protected float Roll() => (float)luck.NextDouble();
        protected float Roll(float a, float b) => a + (b - a) * Roll();

        /// <summary>Turns a head towards something, like a person: not at once, and not exactly.</summary>
        protected void Look(ref Pad pad, Vector3 eye, float yaw, float pitch, Vector3 at, float speed, float sloppy, float dt)
        {
            wobble += dt;
            var to = at - eye;
            float flat = new Vector2(to.x, to.z).magnitude;
            float wantYaw = StopSim.Bearing(new Vector2(to.x, to.z)) + sloppy * Mathf.Sin(wobble * 1.7f), wantPitch = Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg + sloppy * 0.6f * Mathf.Sin(wobble * 2.3f + 1f);
            Turn(ref pad, yaw, pitch, wantYaw, wantPitch, speed, dt);
        }

        protected void Turn(ref Pad pad, float yaw, float pitch, float wantYaw, float wantPitch, float speed, float dt)
        {
            float k = Mathf.Min(1f, dt * 14f);
            pad.Look = new Vector2(Mathf.Clamp(Round(yaw, wantYaw) * k, -speed * dt, speed * dt), Mathf.Clamp((wantPitch - pitch) * k, -speed * dt, speed * dt));
        }

        /// <summary>How far it has to turn from one to the other.</summary>
        protected virtual float Round(float yaw, float want) => Mathf.DeltaAngle(yaw, want);
    }

    /// <summary>Plays the driver: keeps still while there's a torch in its face, and works fast when there isn't.</summary>
    public sealed class DriverBrain : Brain
    {
        float calm, danger, answerIn = -1f, press = -1f, watched, idle, rest, held;
        int target = -1, asked = -1, beat = -1;
        bool wasFire, knows, stall;

        /// <summary>Seconds more that everything takes it: no person's hands are as quick as a computer's.</summary>
        float Slow => By(0.65f, 0.6f);

        public DriverBrain(StopSim sim, float skill, int seed) : base(sim, skill, seed) { }

        // Nobody in a seat turns all the way round: from the back seat to the door it's past the windscreen.
        protected override float Round(float yaw, float want) => Mathf.Repeat(want + 188f, 360f) - 188f - yaw;

        public override Pad Think(float dt)
        {
            rest -= dt;
            held = sim.Driver.Holding ? held + dt : 0f;
            var pad = sim.Phase == Phase.Hide ? Hide(dt) : sim.Phase == Phase.Stop ? Stop(dt) : sim.Settling ? Settle(dt) : Sweat(dt);
            wasFire = pad.Fire;
            return pad;
        }

        /// <summary>Turns to what it's after and gets on with it: a fresh press for every one.</summary>
        void Work(ref Pad pad, float dt)
        {
            var d = sim.Driver;
            Look(ref pad, Car.EyeAt(d.Yaw), d.Yaw, d.Pitch, StopSim.Place(target), By(190f, 380f), By(2.5f, 0.8f), dt);
            if (d.Doing != Job.None) { pad.Fire = d.Which == target; if (d.Progress > 0.9f) rest = Roll(0.05f, By(0.45f, 0.15f)) + Slow; return; }
            pad.Fire = rest <= 0f && d.Aim == target && !wasFire;
        }

        int Nearest()
        {
            int best = -1; float least = 999f;
            for (int i = 0; i < sim.Loose.Length; i++)
            {
                if (!sim.Loose[i]) continue;
                float far = Vector3.Angle(StopSim.Way(sim.Driver.Yaw, sim.Driver.Pitch), Car.Loose[i] - Car.EyeAt(sim.Driver.Yaw));
                if (far < least) { least = far; best = StopSim.LooseAim + i; }
            }
            return best;
        }

        bool Fits(int spot) => spot >= 0 && spot < Car.Spots.Length && sim.Inside[spot] < Car.Spots[spot].Holds;
        bool Has(int aim) => aim >= StopSim.LooseAim ? aim < StopSim.OutAim && sim.Loose[aim - StopSim.LooseAim] : aim >= 0 && sim.Inside[aim] > 0;

        Pad Hide(float dt)
        {
            var pad = new Pad();
            var d = sim.Driver;
            if (sim.Left == 0) { pad.Jump = sim.Clock < Rules.HideSeconds - 3f && !sim.DriverReady; return pad; }
            if (d.Holding ? !Fits(target) : target < StopSim.LooseAim || !Has(target)) { target = d.Holding ? Where(sim.Clock < 6f) : Nearest(); rest = Mathf.Max(rest, Roll(0f, By(0.7f, 0.2f))); }
            Work(ref pad, dt);
            return pad;
        }

        /// <summary>Whether the officer could be looking at that, as far as one can tell from here.</summary>
        bool Risky(Vector3 at, float margin)
        {
            if (sim.Blind) return false;
            var o = sim.Officer;
            var to = at - o.Eye;
            if (to.magnitude > Rules.SightRange + 0.7f) return false;
            return Vector3.Angle(StopSim.Way(o.Yaw, o.Pitch), to) < Rules.Cone + margin && Car.Clear(o.Eye, at);
        }

        Pad Stop(float dt)
        {
            var pad = new Pad();
            var d = sim.Driver;
            Answers(ref pad, dt);
            bool more = sim.Left + sim.Hidden > 0;
            if (d.Holding)
            {
                // Out with it, unless somebody has been looking for so long that it had better go away again.
                bool waits = danger > By(2.5f, 1.8f) && held > 1f;
                if (target != StopSim.OutAim && !(waits && Fits(target))) target = StopSim.OutAim;
            }
            else if (!Has(target)) target = sim.Left > 0 ? Nearest() : Which();
            bool risky = more && target >= 0 && (Risky(StopSim.Place(target), By(-2f, 10f)) || Risky(Car.Held, By(-2f, 8f)));
            // What lies about is a risk by itself.
            bool open = !d.Holding && target >= StopSim.LooseAim;
            calm = risky ? 0f : calm + dt;
            danger = risky ? danger + dt : 0f;
            watched = sim.Watching > 0.4f ? watched + dt : 0f;

            bool hide = danger > By(0.55f, 0.16f) + Slow * 0.5f, start = calm > (sim.Blind ? By(0.45f, 0.10f) : By(0.8f, 0.30f)) + Slow;
            // Nothing new when they're about to look up again.
            if (sim.Trouble == Nuisance.Car && !d.Holding && d.Doing == Job.None && sim.TroubleFor > By(0.9f, 0.5f)) start = false;
            if (more && target >= 0 && (!hide && (start || d.Doing != Job.None) || open && danger > 0.9f && danger < 2f)) Work(ref pad, dt);
            else
            {
                if (d.Holding) pad.Crouch = true;
                if (more && target >= 0 && sim.Coming != Nuisance.None && sim.ComingIn < By(0.2f, 0.9f)) Look(ref pad, Car.EyeAt(d.Yaw), d.Yaw, d.Pitch, StopSim.Place(target), By(190f, 380f), 1f, dt);
                else
                {
                    // Eyes on the road, or on the mirror.
                    idle += dt;
                    Turn(ref pad, d.Yaw, d.Pitch, Mathf.Sin(idle * 0.6f) > 0.2f ? 32f : -20f, 2f, 160f, dt);
                }
            }
            // Stared at for too long with work to do.
            pad.Jump = more && watched > By(6f, 3f) && sim.Coming == Nuisance.None && d.LooksLeft > 0 && d.LookWait <= 0f && Roll() < dt * 1.5f;
            if (pad.Jump) watched = 0f;
            return pad;
        }

        /// <summary>They're going to have a look: out with it or away with it.</summary>
        Pad Settle(float dt)
        {
            var pad = new Pad();
            if (sim.Left == 0) return pad;
            if (sim.Driver.Holding ? target != StopSim.OutAim && !Fits(target) : !Has(target)) target = sim.Driver.Holding ? StopSim.OutAim : Nearest();
            Work(ref pad, dt);
            return pad;
        }

        /// <summary>Where the next one goes. hurry: there's no time for anything built in.</summary>
        int Where(bool hurry)
        {
            int best = -1; float most = -9f;
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                if (!Fits(i)) continue;
                float worth = Roll() - Car.Spots[i].Takes * (hurry ? 1f : By(0.25f, 0.45f)) + (sim.Inside[i] > 0 ? By(0f, 0.35f) : 0f) - Car.Spots[i].Loud * By(0f, 0.6f);
                if (worth > most) { most = worth; best = i; }
            }
            return best;
        }

        /// <summary>Which of the hidden ones comes out next: the quick ones, if there isn't much time.</summary>
        int Which()
        {
            int best = -1; float most = -9f;
            bool brief = !sim.Blind || sim.Glare;
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                if (sim.Inside[i] == 0) continue;
                float worth = Roll() * 0.6f - Car.Spots[i].Takes * (brief ? By(0.3f, 1f) : -0.2f);
                if (worth > most) { most = worth; best = i; }
            }
            return best;
        }

        void Answers(ref Pad pad, float dt)
        {
            if (sim.Step != Step.Answer || sim.Speaking > 0f) return;
            if (asked != sim.Answered)
            {
                asked = sim.Answered;
                knows = Roll() < By(0.72f, 0.96f);
                bool busy = sim.Left + sim.Hidden > 0;
                answerIn = busy ? Roll(1.2f, By(2.4f, 0.7f) + 1.4f) : Rules.AnswerTime - Roll(1f, 4.5f); // seconds that are left when it speaks up
                stall = busy && Roll() < By(0.45f, 0.95f);
            }
            if (!sim.Thinking || sim.AnswerLeft > answerIn) return;
            // It takes a moment to see that the answers have moved.
            if (sim.Officer.PressAgo < By(1.2f, 0.7f) && sim.AnswerLeft > 0.4f) return;
            if (stall && !sim.Stalled) { pad.Move.y = -1f; return; }
            int say = luck.Next(3);
            if (knows) for (int i = 0; i < 3; i++) if (sim.Options[i] == sim.Story[sim.Topic]) say = i;
            pad.Move = say == 0 ? Vector2.left : say == 1 ? Vector2.up : Vector2.right;
        }

        Pad Sweat(float dt)
        {
            var pad = new Pad();
            var d = sim.Driver;
            Turn(ref pad, d.Yaw, d.Pitch, 0f, -2f, 90f, dt);
            // Once for every beat, more or less on it.
            int now = Mathf.FloorToInt(d.Beat * 1.0001f);
            if (d.Beat < 0.2f && beat != 0) { beat = 0; press = 0.5f + (Roll() + Roll() - 1f) * By(0.42f, 0.16f) / Mathf.Max(0.4f, d.BeatLasts); }
            if (beat == 0 && d.Beat >= press && d.Beat > 0.2f + now) { beat = 1; pad.Fire = !wasFire && d.Flinching <= 0f; }
            return pad;
        }
    }

    /// <summary>Plays the officer: asks, watches, deals with whatever comes up, and remembers what it saw and heard for when it gets to look.</summary>
    public sealed class OfficerBrain : Brain
    {
        readonly float[] belief = new float[Car.Spots.Length];
        float ready, focus, react, glance, tap, listen, slap, doubt, saw, push;
        bool stare = true, wasFire, wasJump, wasPress, low;
        int aim = -1, pushed = -1;
        Vector3 where, noise;

        public OfficerBrain(StopSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            ready = Roll(3f, 8f);
            sim.Tool = (Tool)luck.Next(3);
            for (int i = 0; i < belief.Length; i++) belief[i] = 1f + 0.25f * Roll();
        }

        public override Pad Think(float dt)
        {
            Listen(dt);
            var pad = new Pad();
            switch (sim.Phase)
            {
                case Phase.Hide: ready -= dt; pad.Jump = ready < 0f && !wasJump; break;
                case Phase.Stop: Stop(ref pad, dt); break;
                default: Peek(ref pad, dt); break;
            }
            wasFire = pad.Fire; wasJump = pad.Jump; wasPress = pad.Reload;
            return pad;
        }

        void Listen(float dt)
        {
            listen = Mathf.Max(0f, listen - dt); slap -= dt;
            for (heard = Mathf.Max(heard, sim.MomentCount - StopSim.Kept); heard < sim.MomentCount; heard++)
            {
                var m = sim.Moments[heard % StopSim.Kept];
                switch (m.Kind)
                {
                    case Happening.Noise: case Happening.Honk:
                        // Somewhere over there, more or less.
                        noise = m.At + new Vector3(Roll(-1f, 1f), Roll(-0.5f, 0.5f), Roll(-1f, 1f)) * By(0.8f, 0.5f);
                        listen = Roll(1.2f, 2.6f);
                        Near(noise, By(0.7f, 1.4f), 0.5f);
                        if (Roll() < 0.6f) slap = Roll(0.2f, 0.7f);
                        break;
                    case Happening.Splash:
                        if (m.What > 0.5f) { noise = Car.Held; listen = Roll(0.8f, 1.6f); }
                        break;
                    case Happening.Flinch:
                        if (aim >= 0) belief[aim] *= By(1.3f, 1.9f);
                        break;
                    case Happening.Empty:
                        belief[Mathf.RoundToInt(m.What)] = 0.4f;
                        break;
                    case Happening.Sniff:
                        for (int i = 0; i < belief.Length; i++) belief[i] *= Car.Spots[i].Zone == Mathf.RoundToInt(m.What) ? 1.8f : 0.5f;
                        aim = -1;
                        break;
                    case Happening.LookBegins:
                        aim = -1;
                        for (int i = 0; i < belief.Length; i++) belief[i] = Mathf.Lerp(1f, belief[i], 0.7f) * (sim.Crooked[i] ? By(1.1f, 1.5f) : 1f);
                        break;
                }
            }
            // Hands going somewhere they shouldn't.
            var d = sim.Driver;
            if (d.Doing == Job.None || d.Doing == Job.Throw || d.Which >= StopSim.LooseAim) saw = 0f;
            else if (Sees(Car.Spots[d.Which].At, 0f))
            {
                float before = saw, enough = By(0.5f, 0.25f);
                saw += dt;
                if (saw > enough && before <= enough) Near(Car.Spots[d.Which].At + new Vector3(Roll(-1f, 1f), Roll(-0.5f, 0.5f), Roll(-1f, 1f)) * 0.3f, By(1.5f, 2.5f), 0.4f);
            }
        }

        void Near(Vector3 at, float much, float wide)
        {
            for (int i = 0; i < belief.Length; i++) { float far = (Car.Spots[i].At - at).magnitude; belief[i] += much * Mathf.Exp(-far * far / (wide * wide)); }
        }

        bool Sees(Vector3 at, float margin)
        {
            if (sim.Blind) return false;
            var o = sim.Officer;
            var to = at - o.Eye;
            return to.magnitude < Rules.SightRange && Vector3.Angle(StopSim.Way(o.Yaw, o.Pitch), to) < Rules.Cone + margin && Car.Clear(o.Eye, at);
        }

        /// <summary>Round the cars to a place. True when it's there.</summary>
        bool Walk(ref Pad pad, Vector2 to, float close)
        {
            var o = sim.Officer;
            var step = Ways.Next(o.At, to, out float far);
            if (far < close) return true;
            var way = (step - o.At).normalized;
            Vector2 ahead = StopSim.Heading(o.Yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
            pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
            return false;
        }

        void LookAt(ref Pad pad, Vector3 at, float dt, float speed = 260f) => Look(ref pad, sim.Officer.Eye, sim.Officer.Yaw, sim.Officer.Pitch, at, speed, By(4f, 1.5f), dt);

        static Vector3 V(Vector2 p, float high) => new Vector3(p.x, high, p.y);

        /// <summary>What it can see of the goods from here, if anything.</summary>
        bool Goods(out Vector3 at)
        {
            if (sim.Exposed(out at) > 0f && Sees(at, 0f)) return true;
            for (int i = 0; i < sim.Loose.Length; i++) if (sim.Loose[i] && Sees(Car.Loose[i], 0f)) { at = Car.Loose[i]; return true; }
            return false;
        }

        void Stop(ref Pad pad, float dt)
        {
            var o = sim.Officer;
            var reach = sim.InReach();
            bool ahead = !wasFire;
            if (sim.Trouble == Nuisance.Radio)
            {
                tap -= dt;
                if (tap > 0f) return;
                tap = Roll(0.7f, 1.3f) * By(0.75f, 0.42f);
                int key = Roll() < By(0.10f, 0.03f) ? luck.Next(4) : sim.Code[Mathf.Min(sim.CodeAt, sim.CodeLong - 1)];
                pad.Move = key == 0 ? Vector2.up : key == 1 ? Vector2.right : key == 2 ? Vector2.down : Vector2.left;
                return;
            }
            tap = Roll(0.9f, 1.5f);
            if (sim.Trouble == Nuisance.Siren && sim.Tool == Tool.Headset) { pad.Fire = true; return; }
            if (sim.Trouble == Nuisance.Hat || sim.Trouble == Nuisance.Siren)
            {
                bool hat = sim.Trouble == Nuisance.Hat;
                var to = hat ? sim.HatAt : Car.CruiserDoor;
                LookAt(ref pad, V(Ways.Next(o.At, to, out float far), hat && far < 2f ? 0.1f : 1.2f), dt);
                Walk(ref pad, to, hat ? 0.6f : 0.5f);
                pad.Fire = reach == Reach.Hat ? ahead : reach == Reach.Switch;
                return;
            }
            if (sim.Step == Step.Papers)
            {
                bool there = reach == Reach.Papers;
                if (!there) { LookAt(ref pad, V(Ways.Next(o.At, Car.CruiserDoor, out _), 1.4f), dt); Walk(ref pad, Car.CruiserDoor, 0.5f); }
                pad.Fire = there;
                return;
            }

            // At the window, looking at them or writing, or having heard something.
            var stand = new Vector2(Car.Window.x + 0.02f, Car.Window.z + 0.16f);
            bool at = (o.At - stand).magnitude < 0.45f || Walk(ref pad, stand, 0.25f);
            bool shows = Goods(out var seen);
            react = shows ? react + dt : 0f;
            if (react > By(0.45f, 0.18f)) { focus = Roll(1.6f, 2.8f); stare = true; doubt = 1.5f; }
            doubt -= dt; focus -= dt;
            if (focus <= 0f)
            {
                stare = !stare || Roll() < By(0.05f, 0.25f);
                focus = stare ? Roll(1.6f, By(3.2f, 5.5f)) : Roll(0.7f, By(2.2f, 1.3f));
                glance = Roll();
                low = Roll() < 0.35f;
            }
            if (!at) where = V(o.At + new Vector2(0.55f, 2f), 1.2f); // walking up along the car
            else if (doubt > 0f && shows) where = seen;
            else if (listen > 0f) where = noise;
            else if (stare) where = Car.Held;
            else where = glance < 0.4f ? V(o.At + new Vector2(0.5f, 0.45f), 1.0f) : glance < 0.7f ? new Vector3(-3f, 1.2f, -14f) : new Vector3(-0.6f, 1.1f, -1.6f);
            LookAt(ref pad, where, dt, By(150f, 260f));
            pad.Crouch = at && low;
            // Somebody who takes their time over an answer gets a hand on the roof, or the question once more.
            if (sim.Thinking && pushed != sim.Answered) { pushed = sim.Answered; push = Roll(1.5f, By(9f, 5f)); }
            if (sim.Thinking && (push -= dt) < 0f)
            {
                if (sim.CanSlap && sim.AnswerLeft > 3f) slap = -0.1f;
                else if (sim.CanPress && sim.AnswerLeft > 1f && Roll() < dt * By(0.4f, 1.2f)) pad.Reload = !wasPress;
            }
            if (slap < 0f && slap > -1f && sim.CanSlap) { pad.Jump = !wasJump; slap = -2f; }
            if (reach == Reach.Ask) pad.Fire = ahead && Roll() < dt * By(1.2f, 4f);
        }

        void Peek(ref Pad pad, float dt)
        {
            var o = sim.Officer;
            if (aim < 0 || sim.Opened[aim])
            {
                aim = -1; float best = -1f;
                for (int i = 0; i < belief.Length; i++)
                {
                    if (sim.Opened[i]) continue;
                    // On the other side of the car, or built in, there's hardly time for it.
                    float far = Car.Spots[i].At.x > 0.1f == o.At.x > 0f ? 0f : 0.25f;
                    float worth = belief[i] * (Car.Spots[i].Holds > 2 ? By(1f, 1.15f) : 1f) * (1f - (Car.Spots[i].Hard ? 0.2f : 0f) - far) * Roll(By(0.55f, 0.85f), 1f);
                    if (worth > best) { best = worth; aim = i; }
                }
                if (aim < 0) return;
            }
            var spot = Car.Spots[aim].At;
            float side = spot.x > 0.1f ? 1f : -1f;
            var stand = new Vector2(side * (Car.HalfWide + Rules.Radius + 0.02f), Mathf.Clamp(spot.z * 0.8f + (spot.z > 0f && spot.z < 0.3f ? 0.2f : 0f), -0.9f, 0.9f));
            var step = Ways.Next(o.At, stand, out float walk);
            LookAt(ref pad, walk < 0.8f ? spot : V(step, 1.2f), dt);
            Walk(ref pad, stand, 0.12f);
            pad.Fire = sim.InReach() == Reach.Spot && o.Aim == aim;
        }
    }
}
