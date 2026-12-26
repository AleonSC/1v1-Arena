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
            pad.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(yaw, wantYaw) * k, -speed * dt, speed * dt), Mathf.Clamp((wantPitch - pitch) * k, -speed * dt, speed * dt));
        }
    }

    /// <summary>Plays the driver: keeps still while there's a torch in its face, and works fast when there isn't.</summary>
    public sealed class DriverBrain : Brain
    {
        float calm, danger, pick, answerIn = -1f, press = -1f, watched, idle;
        int target = -1, asked = -1, beat = -1;
        bool wasFire, knows, stall;

        public DriverBrain(StopSim sim, float skill, int seed) : base(sim, skill, seed) { }

        public override Pad Think(float dt)
        {
            var pad = sim.Phase == Phase.Rig ? Rig(dt) : sim.Phase == Phase.Stop ? Stop(dt) : Sweat(dt);
            wasFire = pad.Fire;
            return pad;
        }

        Pad Rig(float dt)
        {
            var pad = new Pad();
            pick -= dt;
            if (sim.RiggedCount >= Rules.Rigs) { pad.Jump = pick < 0f && !sim.DriverReady; return pad; }
            if (target < 0 || sim.Rigged[target])
            {
                // Two that hold more, and otherwise a good mix.
                float best = -1f;
                for (int i = 0; i < Car.Spots.Length; i++)
                {
                    if (sim.Rigged[i]) continue;
                    float worth = Roll() + (Car.Spots[i].Holds > 1 ? 0.25f : 0f) + (Car.Spots[i].Hard ? By(0.1f, 0.6f) : 0f);
                    if (worth > best) { best = worth; target = i; }
                }
                pick = Roll(0.6f, 1.6f);
            }
            Look(ref pad, Car.EyeAt(sim.Driver.Yaw), sim.Driver.Yaw, sim.Driver.Pitch, Car.Spots[target].At, 200f, 0f, dt);
            pad.Fire = pick < 0f && sim.Driver.Aim == target && !wasFire;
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
            bool more = sim.Left > 0;
            if (d.Holding && (target < 0 || !sim.Rigged[target] || sim.Inside[target] >= Car.Spots[target].Holds)) target = Where();
            var next = d.Holding && target >= 0 ? Car.Spots[target].At : Car.Bag;
            bool risky = more && (Risky(next, By(-2f, 10f)) || Risky(Car.Held, By(-2f, 8f)));
            calm = risky ? 0f : calm + dt;
            danger = risky ? danger + dt : 0f;
            watched = sim.Watching > 0.4f ? watched + dt : 0f;

            bool hide = danger > By(0.55f, 0.16f);
            if (more && !hide && calm > (sim.Blind ? By(0.5f, 0.12f) : By(0.9f, 0.35f)) || d.Doing != Job.None && !hide)
            {
                Look(ref pad, Car.EyeAt(d.Yaw), d.Yaw, d.Pitch, next, By(190f, 380f), By(2.5f, 0.8f), dt);
                pad.Fire = d.Aim == (d.Holding ? target : StopSim.BagAim) && !(d.Aim == StopSim.BagAim && d.Holding);
            }
            else
            {
                if (d.Holding) pad.Crouch = true;
                // Eyes on the road, or on the mirror.
                idle += dt;
                Turn(ref pad, d.Yaw, d.Pitch, Mathf.Sin(idle * 0.6f) > 0.2f ? 32f : -20f, 2f, 160f, dt);
            }
            // Stared at for too long with work to do.
            pad.Jump = more && watched > By(6f, 3f) && d.LooksLeft > 0 && d.LookWait <= 0f && Roll() < dt * 1.5f;
            if (pad.Jump) watched = 0f;
            return pad;
        }

        int Where()
        {
            int best = -1; float most = -1f;
            for (int i = 0; i < Car.Spots.Length; i++)
            {
                if (!sim.Rigged[i] || sim.Inside[i] >= Car.Spots[i].Holds) continue;
                float worth = Roll() + (Car.Spots[i].Hard ? By(0.1f, 0.6f) : 0f) + (sim.Inside[i] > 0 ? By(0f, 0.5f) : 0f) - Car.Spots[i].Loud * By(0f, 0.4f) - (sim.Clock < 40f ? Car.Spots[i].Takes * 0.3f : 0f);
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
                knows = Roll() < By(0.66f, 0.97f);
                bool busy = sim.Left > 0;
                answerIn = busy ? Roll(1.2f, By(2.4f, 0.7f) + 1.4f) : Rules.AnswerTime - Roll(1f, 4.5f); // seconds that are left when it speaks up
                stall = busy && Roll() < By(0.45f, 0.95f);
            }
            if (sim.Interrupted || sim.AnswerLeft > answerIn) return;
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

    /// <summary>Plays the officer: asks, watches, deals with whatever comes up, and remembers what it saw and heard for the search.</summary>
    public sealed class OfficerBrain : Brain
    {
        readonly float[] belief = new float[Car.Spots.Length];
        float ready, focus, react, glance, tap, listen, slap, doubt, saw;
        bool stare = true, wasFire, wasJump, low;
        int aim = -1;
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
                case Phase.Rig: ready -= dt; pad.Jump = ready < 0f && !wasJump; break;
                case Phase.Stop: Stop(ref pad, dt); break;
                default: Search(ref pad, dt); break;
            }
            wasFire = pad.Fire; wasJump = pad.Jump;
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
                    case Happening.Flinch:
                        if (aim >= 0) belief[aim] *= By(1.3f, 1.9f);
                        break;
                    case Happening.Sniff:
                        for (int i = 0; i < belief.Length; i++) belief[i] *= Car.Spots[i].Zone == Mathf.RoundToInt(m.What) ? 1.8f : 0.5f;
                        aim = -1;
                        break;
                    case Happening.SearchBegins:
                        for (int i = 0; i < belief.Length; i++) if (sim.Crooked[i]) belief[i] *= By(1.1f, 1.75f);
                        break;
                }
            }
            // Hands going somewhere they shouldn't.
            if (sim.Driver.Doing != Job.Stash) saw = 0f;
            else if (Sees(Car.Spots[sim.Driver.Which].At, 0f))
            {
                float before = saw, enough = By(0.5f, 0.25f);
                saw += dt;
                if (saw > enough && before <= enough) Near(Car.Spots[sim.Driver.Which].At + new Vector3(Roll(-1f, 1f), Roll(-0.5f, 0.5f), Roll(-1f, 1f)) * 0.3f, By(1.5f, 2.5f), 0.4f);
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
            float shows = sim.Exposed(out var seen);
            react = shows > 0f && Sees(seen, 0f) ? react + dt : 0f;
            if (react > By(0.45f, 0.18f)) { focus = Roll(1.6f, 2.8f); stare = true; doubt = 1.5f; }
            doubt -= dt; focus -= dt;
            if (focus <= 0f)
            {
                stare = !stare || Roll() < By(0.05f, 0.25f);
                focus = stare ? Roll(1.3f, By(2.4f, 3.6f)) : Roll(1.0f, By(2.8f, 1.7f));
                glance = Roll();
                low = Roll() < 0.35f;
            }
            if (!at) where = V(o.At + new Vector2(0.55f, 2f), 1.2f); // walking up along the car
            else if (doubt > 0f && shows > 0f) where = seen;
            else if (listen > 0f) where = noise;
            else if (stare) where = Car.Held;
            else where = glance < 0.4f ? V(o.At + new Vector2(0.5f, 0.45f), 1.0f) : glance < 0.7f ? new Vector3(-3f, 1.2f, -14f) : new Vector3(-0.6f, 1.1f, -1.6f);
            LookAt(ref pad, where, dt, By(150f, 260f));
            pad.Crouch = at && low;
            if (slap < 0f && slap > -1f && Car.Gap(o.At) < Rules.SlapReach) { pad.Jump = o.SlapWait <= 0f && !wasJump; slap = -2f; }
            if (reach == Reach.Ask) pad.Fire = ahead && Roll() < dt * By(1.2f, 4f);
            if (reach == Reach.Search) pad.Fire = true;
        }

        void Search(ref Pad pad, float dt)
        {
            var o = sim.Officer;
            if (sim.Tool == Tool.Dog && !sim.Sniffed && sim.Since > Rules.WindowsDown + 0.5f) pad.Reload = !wasFire;
            if (aim < 0 || sim.Opened[aim] || StopSim.Cost(aim) > sim.Budget)
            {
                aim = -1; float best = -1f;
                for (int i = 0; i < belief.Length; i++)
                {
                    if (sim.Opened[i] || StopSim.Cost(i) > sim.Budget) continue;
                    float worth = belief[i] * (Car.Spots[i].Holds > 1 ? By(1f, 1.15f) : 1f) / Mathf.Pow(StopSim.Cost(i), 0.8f) * Roll(By(0.55f, 0.85f), 1f);
                    if (worth > best) { best = worth; aim = i; }
                }
                if (aim < 0) return;
            }
            var spot = Car.Spots[aim].At;
            float side = spot.x > 0.1f ? 1f : -1f;
            var stand = new Vector2(side * (Car.HalfWide + Rules.Radius + 0.02f), Mathf.Clamp(spot.z * 0.8f + (spot.z > 0f && spot.z < 0.3f ? 0.2f : 0f), -0.9f, 0.9f));
            var step = Ways.Next(o.At, stand, out float far);
            LookAt(ref pad, far < 0.8f ? spot : V(step, 1.2f), dt);
            Walk(ref pad, stand, 0.12f);
            pad.Fire = sim.InReach() == Reach.Spot && o.Aim == aim;
        }
    }
}
