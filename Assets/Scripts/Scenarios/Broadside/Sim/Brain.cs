using UnityEngine;

namespace Ships.Sim
{
    /// <summary>
    /// The bot. It has the same one pair of hands and the same buttons: it runs between the wheel and the guns, walks to the water,
    /// and has to decide which of them can wait. It only uses what a player could see from its deck.
    /// </summary>
    public sealed class Brain
    {
        enum Job { Steer, Shoot, Bail }

        readonly ShipSim sim;
        readonly int me;
        readonly float skill;
        readonly System.Random dice;

        Job job = Job.Steer;
        Post gun = Post.StarboardAft;
        float since, think, aimOff, liftOff, wait, bailUntil, side = 1f, course, idle, unseen, round = 1f, heave;
        bool pressed, scooping, steady;
        Pad pad;

        public Brain(ShipSim sim, int me, float skill, int seed)
        {
            this.sim = sim; this.me = me; this.skill = skill;
            dice = new System.Random(seed);
            Wobble();
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Dice(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        Ship Mine => sim.Ships[me];
        Ship Foe => sim.Ships[1 - me];

        void Wobble()
        {
            // How far off the next shot is, in metres at the target.
            aimOff = Dice(-1f, 1f) * By(8.5f, 2.6f);
            liftOff = Dice(-1f, 1f) * By(3f, 0.85f);
        }

        public Pad Think(float dt)
        {
            pad = default;
            if (sim.Outcome != 0 || Mine.Floored > 0f) { pressed = false; return pad; }
            since += dt;
            wait -= dt;
            if ((think -= dt) <= 0f) { think = By(0.45f, 0.18f); Decide(); }
            switch (job)
            {
                case Job.Steer: Steer(dt); break;
                case Job.Shoot: Shoot(dt); break;
                case Job.Bail: Bail(dt); break;
            }
            return pad;
        }

        // ---------------------------------------------------------------- what now?

        void Go(Job next) { if (job == next) return; job = next; since = idle = 0f; }

        void Decide()
        {
            var s = Mine;
            float inflow = 0f;
            for (int i = 0; i < s.HoleCount; i++) inflow += s.Holes[i].Flow;
            float left = inflow < 0.01f ? 999f : (1f - s.Flood) / (Rules.Leak * inflow); // seconds until it sinks
            float mine = s.Flood + inflow * 0.03f, theirs = Foe.Flood + Foe.HoleCount * 0.03f;

            bool danger = Danger(By(3.5f, 6f));
            int best = BestGun(out float fits);

            if (job == Job.Bail)
            {
                // Enough for now, something worse, or a shot too good to miss.
                if (danger && s.Flood < 0.85f && left > 9f) Go(Job.Steer);
                else if (s.Flood <= bailUntil || s.Flood < 0.03f) Go(fits > 0.45f ? Job.Shoot : Job.Steer);
                else if (fits > 0.6f && s.Dip <= 0f && s.Guns[best].Ready && (s.Flood < By(0.5f, 0.62f) || Foe.Flood > 0.8f) && left > 13f) { gun = Hull.GunPost(best); Go(Job.Shoot); }
                return;
            }
            if (danger && job != Job.Steer && left > 7f) { Go(Job.Steer); return; }
            if (job == Job.Steer) Plot();
            float limit = By(0.72f, 0.5f);
            if (s.Flood > limit || left < By(8f, 16f) && s.Flood > 0.25f)
            {
                bailUntil = Mathf.Max(0.05f, s.Flood - Dice(0.2f, 0.38f));
                Go(Job.Bail);
                return;
            }
            if (job == Job.Steer)
            {
                if (!danger && since > By(2f, 0.8f) && fits > 0.4f && (steady || since > 7f)) { gun = Hull.GunPost(best); Go(Job.Shoot); }
                // Nothing to shoot at and nothing to run from: get some of the water out.
                else if (!danger && since > 3.5f && s.Flood > 0.18f && mine > theirs && fits < 0.05f && s.Post == Post.Wheel && Mathf.Abs(s.Spin) < 4f && !Danger(8f))
                {
                    bailUntil = Mathf.Max(0.04f, s.Flood - 0.16f);
                    Go(Job.Bail);
                }
            }
            else
            {
                float now = Fit(gun - Post.PortAft);
                if (fits >= 0.1f) idle = 0f;
                if (fits < 0.1f) { if ((idle += By(0.45f, 0.18f)) > By(1.8f, 1.4f)) Go(Job.Steer); }
                else if (fits > now + 0.25f || fits > 0.45f && s.Guns[best].Ready && !s.Guns[gun - Post.PortAft].Ready && best != gun - Post.PortAft && s.Guns[gun - Post.PortAft].Load < 0.55f) gun = Hull.GunPost(best);
            }
        }

        /// <summary>How well a gun bears on the other ship: 0 not at all, 1 dead on.</summary>
        float Fit(int n)
        {
            float soon = job == Job.Shoot ? 0.8f : 2.2f; // by the time it stands there
            Vector2 to = Foe.At + Foe.Going2 * soon - Mine.At - Mine.Going2 * soon;
            float far = to.magnitude;
            if (far > By(66f, 82f) || Sea.Blocked(Mine.At, Foe.At)) return 0f;
            float off = Mathf.Abs(Geo.Wrap(Geo.YawOf(to) - Mine.Yaw - Mine.Spin * soon - Hull.Abeam(n)));
            return Mathf.Clamp01((Rules.GunSwing + 8f - off) / 26f) * Mathf.InverseLerp(110f, 50f, far);
        }

        int BestGun(out float fits)
        {
            int best = 0;
            fits = -1f;
            float good = -9f;
            for (int i = 0; i < 4; i++)
            {
                float f = Fit(i), score = f + (Mine.Guns[i].Load - 1f) * 0.25f - (Hull.Stand(Hull.GunPost(i)) - Mine.Spot).magnitude * 0.02f;
                if (f <= 0f) score = -1f;
                if (score > good) { good = score; best = i; fits = f; }
            }
            return best;
        }

        /// <summary>Whether something hard is in the way if nobody touches the wheel for this long.</summary>
        bool Danger(float seconds)
        {
            var s = Mine;
            var at = s.At;
            float yaw = s.Yaw;
            for (float t = 0f; t < seconds; t += 0.4f)
            {
                yaw += s.Spin * 0.4f;
                at += (Geo.Heading(yaw) * s.Speed + s.Push) * 0.4f;
                foreach (var r in Sea.Rocks) if ((at - r.At).magnitude < r.Radius + 4.5f) return true;
                float gap = (at - Foe.At - Foe.Going2 * (t + 0.4f)).magnitude;
                if (gap < 14f && gap < (s.At - Foe.At).magnitude && t < 4f) return true;
                if (at.magnitude > Rules.Rim + 4f && at.magnitude > s.At.magnitude) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- getting about the deck

        void Press(Post want)
        {
            // Let go of whatever it holds, or take hold: one press at a time.
            if (Mine.Post == want) { pressed = false; return; }
            pad.Use = !pressed && wait <= 0f;
            pressed = pad.Use;
            if (pad.Use) wait = By(0.3f, 0.12f);
        }

        /// <summary>Runs to the wheel or to the guns: whichever of the two the button doesn't mean now takes a second press.</summary>
        void Swap(bool guns)
        {
            var to = Mine.Bound != Post.Deck ? Mine.Bound : Mine.Post;
            if (to != Post.Deck && Hull.IsGun(to) == guns) { pressed = false; return; }
            pad.Swap = !pressed && wait <= 0f;
            pressed = pad.Swap;
            if (pad.Swap) wait = By(0.3f, 0.12f);
        }

        /// <summary>Walks to a spot on deck. True once it's there.</summary>
        bool WalkTo(Vector2 goal, float close, float dt)
        {
            var s = Mine;
            if (s.Post != Post.Deck) { Press(Post.Deck); return false; }
            if ((goal - s.Spot).magnitude < close) return true;
            var next = goal;
            bool up = s.Spot.y < Hull.StairTop - 0.2f, goalUp = goal.y < Hull.StairTop;
            if (up && !goalUp)
            {
                // Round the wheel, then down the stairs.
                if (s.Spot.y < Hull.WheelZ - 0.1f) next = Mathf.Abs(s.Spot.x) < 0.85f ? new Vector2(s.Spot.x >= 0f ? 1f : -1f, -4.75f) : new Vector2(Mathf.Sign(s.Spot.x) * 0.95f, -3.85f);
                else next = Mathf.Abs(s.Spot.x) > 0.45f ? new Vector2(0f, -3.82f) : new Vector2(0f, -2.2f);
            }
            else if (!up && goalUp)
            {
                if (s.Spot.y > Hull.StairFoot + 0.1f && Mathf.Abs(s.Spot.x) > 0.4f) next = new Vector2(0.2f * Mathf.Sign(s.Spot.x), Hull.StairFoot + 0.35f);
                else next = new Vector2(0f, -3.8f);
            }
            else if (up) { if (s.Spot.y > Hull.WheelZ - 0.4f && goal.y < Hull.WheelZ - 0.4f) next = Mathf.Abs(s.Spot.x) < 0.85f ? new Vector2(s.Spot.x >= 0f ? 1f : -1f, -3.8f) : new Vector2(Mathf.Sign(s.Spot.x) * 0.95f, -4.95f); }
            else if ((s.Spot.y - Hull.MastZ) * (goal.y - Hull.MastZ) < 0f || Mathf.Abs(s.Spot.y - Hull.MastZ) < 0.5f)
            {
                // Past the mast on whichever side it is on already.
                float lane = 0.56f * (Mathf.Abs(goal.x) > 0.1f ? Mathf.Sign(goal.x) : s.Spot.x >= 0f ? 1f : -1f);
                if (s.Spot.x * lane < 0f && Mathf.Abs(s.Spot.y - Hull.MastZ) < 0.6f) lane = -lane;
                next = Mathf.Abs(s.Spot.x - lane) > 0.1f ? new Vector2(lane, s.Spot.y) : new Vector2(lane, goal.y);
            }
            var way = next - s.Spot;
            // It turns to where it's going, as people do.
            Turn(Geo.YawOf(way), -12f, By(260f, 420f), dt);
            float off = Geo.Wrap(Geo.YawOf(way) - s.LookYaw - pad.Look.x) * Mathf.Deg2Rad;
            pad.Move = new Vector2(Mathf.Sin(off), Mathf.Cos(off)) * Mathf.Clamp01(way.magnitude / 0.15f + 0.25f);
            return false;
        }

        void Turn(float yaw, float pitch, float speed, float dt)
        {
            float a = Geo.Wrap(yaw - Mine.LookYaw), b = pitch - Mine.LookPitch;
            pad.Look = new Vector2(Mathf.Clamp(a, -speed * dt, speed * dt), Mathf.Clamp(b, -speed * dt, speed * dt));
        }

        // ---------------------------------------------------------------- the three jobs

        void Steer(float dt)
        {
            var s = Mine;
            if (s.Post != Post.Wheel) { Swap(false); return; }

            float yaw = course, far = (Foe.At - s.At).magnitude, off = Geo.Wrap(Geo.YawOf(Foe.At - s.At) - s.Yaw);
            float turn = Geo.Wrap(yaw - s.Yaw), rudder = Mathf.Clamp((turn - s.Spin * 0.9f) / 26f, -1f, 1f);
            // Once they are abeam, turn as fast as they pass, so that they stay there while nobody is at the wheel.
            bool abeam = far < 78f && unseen <= 0f && Mathf.Abs(Mathf.Abs(off) - 90f) < 36f && Mathf.Abs(turn) < 75f;
            if (abeam)
            {
                Vector2 to = Foe.At - s.At, going = Foe.Going2 - s.Going2;
                float passing = (to.y * going.x - to.x * going.y) / Mathf.Max(to.sqrMagnitude, 1f) * Mathf.Rad2Deg;
                float turns = Rules.TurnRate * Mathf.Lerp(Rules.TurnAtRest, 1f, Mathf.Sqrt(Mathf.Clamp01(s.Speed / Rules.TopSpeed))) * (1f - 0.35f * s.Flood);
                rudder = Mathf.Clamp((passing * By(0.5f, 0.95f) + Geo.Wrap(off - 90f * Mathf.Sign(off)) / 9f) / turns, -0.75f, 0.75f);
            }
            if (Mathf.Abs(rudder) < 0.1f) rudder = 0f;
            steady = abeam && Mathf.Abs(rudder - s.Rudder) < 0.12f && Mathf.Abs(s.Spin - s.Rudder * 16f) < 7f;
            if (Mathf.Abs(rudder - s.Rudder) > 0.07f) pad.Move.x = Mathf.Sign(rudder - s.Rudder);
            float sail = far > 70f ? 1f : Mathf.Abs(turn) > 70f || far < 22f ? 0.8f : By(0.5f, 0.42f);
            if (Mathf.Abs(sail - s.SailWant) > 0.08f) pad.Move.y = Mathf.Sign(sail - s.SailWant);
            Turn(Mathf.Clamp(off, -100f, 100f), 0f, 120f, dt);
        }

        /// <summary>Where to steer: come up to them, then lie side on at a distance the guns reach. Keeps to the side that is nearer already.</summary>
        void Plot()
        {
            var s = Mine;
            Vector2 to = Foe.At + Foe.Going2 * 1.5f - s.At;
            float far = to.magnitude, there = Geo.YawOf(to), off = Geo.Wrap(there - s.Yaw);
            if (Mathf.Abs(off) > 20f && Mathf.Abs(off) < 160f) side = Mathf.Sign(off);
            bool hidden = Sea.Blocked(s.At, Foe.At);
            // A rock in between: round it one way or the other, and think again now and then, or both would circle it for ever.
            if (!hidden) unseen = 0f;
            else
            {
                if (unseen <= 0f) { round = dice.Next(2) * 2 - 1; unseen = Dice(5f, 9f); }
                unseen -= By(0.45f, 0.18f);
                course = Clear(there + round * 52f, far);
                return;
            }
            float want = far > 80f ? 25f : far > 52f ? Mathf.Lerp(82f, 45f, Mathf.InverseLerp(52f, 80f, far)) : far > 34f ? Mathf.Lerp(98f, 82f, Mathf.InverseLerp(34f, 52f, far)) : Mathf.Lerp(140f, 98f, Mathf.InverseLerp(15f, 34f, far));
            course = Clear(there - want * side, far);
        }

        /// <summary>The heading nearest to the one it wants that keeps clear of rocks, the rim and the other ship: tries each in its head first.</summary>
        float Clear(float want, float far)
        {
            float best = want, least = 1e9f;
            for (int i = -10; i <= 10; i++)
            {
                float yaw = want + i * 17f, cost = Mathf.Abs(i) * 17f + Mathf.Abs(Geo.Wrap(yaw - Mine.Yaw)) * 0.35f + Trouble(yaw, far);
                if (cost >= least) continue;
                least = cost; best = yaw;
            }
            return best;
        }

        /// <summary>How badly it would go to turn to a heading now and stay on it for a while.</summary>
        float Trouble(float yaw, float far)
        {
            const float step = 0.5f;
            var s = Mine;
            var at = s.At;
            float now = s.Yaw, spin = s.Spin, bad = 0f, speed = Mathf.Max(s.Speed, 3f), turns = Rules.TurnRate * Mathf.Lerp(Rules.TurnAtRest, 1f, Mathf.Sqrt(speed / Rules.TopSpeed)) * (1f - 0.35f * s.Flood);
            for (float t = 0f; t < 8f; t += step)
            {
                spin = Mathf.Lerp(spin, Mathf.Clamp(Geo.Wrap(yaw - now) / 26f, -1f, 1f) * turns, 0.5f);
                now += spin * step;
                at += Geo.Heading(now) * (speed * step);
                float near = 1f - t / 10f;
                foreach (var r in Sea.Rocks)
                {
                    float gap = (at - r.At).magnitude - r.Radius - 3.5f;
                    if (gap < 4.5f) bad += (4.5f - gap) * 26f * near;
                }
                float edge = at.magnitude - (Rules.Rim - 6f);
                if (edge > 0f) bad += edge * 3f * near;
                if (far > 70f || t > 5f) continue;
                float room = (at - Foe.At - Foe.Going2 * (t + step)).magnitude - 13f;
                if (room < 5f) bad += (5f - room) * 16f * near;
            }
            return bad;
        }

        void Shoot(float dt)
        {
            var s = Mine;
            if (Hull.IsGun(s.Bound)) gun = s.Bound;
            if (s.Post != gun)
            {
                if (Hull.IsGun(s.Post)) Press(Post.Deck); // the wrong one: from the deck, the button goes to the best
                else Swap(true);
                return;
            }
            pressed = false;
            int n = gun - Post.PortAft;
            var lie = sim.Lie(me);
            var from = lie.Out(Hull.GunAt(n, s.Guns[n].Swing));
            // Where they'll be when the ball gets there.
            Vector2 flat = Geo.Flat(from), aim = Foe.At;
            float t = 1f;
            for (int i = 0; i < 3; i++)
            {
                aim = Foe.At + Foe.Going2 * t * By(0.75f, 1f) + Foe.Ahead * aimOff;
                t = (aim - flat).magnitude / (Rules.ShotSpeed * 0.985f);
            }
            float far = (aim - flat).magnitude, drop = 0.35f + liftOff - from.y - Foe.Flood * 0.6f;
            float v2 = Rules.ShotSpeed * Rules.ShotSpeed, g = Rules.Gravity, under = v2 * v2 - g * (g * far * far + 2f * drop * v2);
            if (under < 0f) return;
            float up = Mathf.Atan2(v2 - Mathf.Sqrt(under), g * far) * Mathf.Rad2Deg, yaw = Geo.YawOf(aim - flat) - s.Yaw;
            Turn(yaw, up, By(45f, 95f), dt);
            var gunNow = s.Guns[n];
            bool on = Mathf.Abs(Geo.Wrap(yaw - Hull.Abeam(n) - gunNow.Swing)) < 1.1f && Mathf.Abs(up - gunNow.Up) < 0.7f;
            if (!gunNow.Ready)
            {
                // It clicks along while it loads, as people do.
                if ((heave -= dt) <= 0f) { pad.Fire = true; heave = 1f / By(1.5f, 7f); }
                return;
            }
            if (s.Rest <= 0f && on && wait <= 0f && !Sea.Blocked(flat, aim, -1f)) { pad.Fire = true; Wobble(); wait = By(1.1f, 0.35f); }
        }

        void Bail(float dt)
        {
            var s = Mine;
            // Amidships, out of the way of the stairs.
            if (s.Spot.y < -2.2f || s.Post != Post.Deck) { WalkTo(new Vector2(s.Spot.x > 0f ? 0.4f : -0.4f, -1.7f), 0.2f, dt); scooping = false; return; }
            Turn(s.Spot.x > 0f ? 70f : -70f, scooping ? -42f : -10f, 240f, dt);
            if (s.Toss > 0f || wait > 0f) { scooping = false; return; }
            scooping = s.Dip < 0.98f;
            pad.Fire = scooping;
            if (!scooping) wait = By(0.55f, 0.08f);
        }
    }
}
