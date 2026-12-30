using Foresight;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>What it takes to draw and hear one car.</summary>
    public struct CarState
    {
        public CarPose pose;
        public float along, side, lift, throttle, meter;
        /// <summary>What a drift has saved up (see Car.LevelOf).</summary>
        public float charge;
        /// <summary>How far each axle has lost its grip, 0 to 1.</summary>
        public float frontSlide, rearSlide;
        /// <summary>Seconds left of each (see Car).</summary>
        public float shield, stall, tumble, phase, wormhole;
        public bool boosting, drifting, airborne, scraping, drafting, turbo;

        /// <summary>In a wormhole. The pose means something else there (see Wormholes), and Tunnel says where that is.</summary>
        public bool Inside => wormhole > 0;
        public float Speed => Mathf.Sqrt(along * along + side * side);
        public float Forward => along * Mathf.Cos(pose.yaw) + side * Mathf.Sin(pose.yaw);
        /// <summary>Angle from where it is going to where it points, positive with the nose to the right.</summary>
        public float SlideAngle => Mathf.Atan2(along * Mathf.Sin(pose.yaw) - side * Mathf.Cos(pose.yaw), Forward);
        public float Slide => airborne ? 0 : Mathf.Max(frontSlide, rearSlide) * Mathf.Clamp01(Speed / 12f);
    }

    /// <summary>
    /// How a player's race is going, plus running counts of what has happened to them (see Tally).
    /// </summary>
    public struct PlayerState
    {
        public float place, laps, lapStart, lastLap, bestLap, finish;
        /// <summary>Number of wall hits, bumps and heavy landings so far, and how hard the latest was.</summary>
        public float walls, wall, bumps, bump, landings, landing;
        /// <summary>Boosts and slingshots so far, and the size of the latest slingshot.</summary>
        public float boosts, slings, sling;
        /// <summary>The item slot they are on (see RaceState.SlotOf), and how close a rocket is.</summary>
        public float chosen, threat;
        /// <summary>Boxes driven through, items used, what the latest one was, and hits taken from the rival's.</summary>
        public float boxes, uses, lastUsed, hits;
        /// <summary>Seconds until they can phase out again.</summary>
        public float recharge;

        /// <summary>Everything that is counted here, added up.</summary>
        public float Counts => laps + walls + bumps + landings + boosts + slings + boxes + uses + hits;

        /// <summary>How it is now, but no count lower than it was.</summary>
        public static PlayerState Most(in PlayerState was, PlayerState now)
        {
            now.laps = Mathf.Max(now.laps, was.laps);
            now.walls = Mathf.Max(now.walls, was.walls); now.bumps = Mathf.Max(now.bumps, was.bumps); now.landings = Mathf.Max(now.landings, was.landings);
            now.boosts = Mathf.Max(now.boosts, was.boosts); now.slings = Mathf.Max(now.slings, was.slings);
            now.boxes = Mathf.Max(now.boxes, was.boxes); now.uses = Mathf.Max(now.uses, was.uses); now.hits = Mathf.Max(now.hits, was.hits);
            return now;
        }
    }

    /// <summary>
    /// One moment of the race: all that the views need. It comes from the simulation on this machine, or for someone who
    /// only watches, from between the last two that the host has sent.
    /// </summary>
    public sealed class RaceState
    {
        public float time;
        /// <summary>How fast the host's clock is running: 1 normally, 0 on the grid, less in slow motion.</summary>
        public float pace;
        public readonly CarState[] cars = new CarState[Race.CarCount];
        public readonly PlayerState[] players = new PlayerState[Race.Players];
        /// <summary>The first player's item slots, then the second's.</summary>
        readonly Slot[] slots = new Slot[Race.Players * Items.Slots];

        /// <summary>Which item boxes are there to be taken.</summary>
        readonly bool[] boxes = new bool[MaxBoxes];
        public readonly Mine[] mines = new Mine[Items.MaxMines];
        public readonly Seeker[] seekers = new Seeker[Items.MaxSeekers];
        public readonly Portal[] portals = new Portal[Race.Players * 2];
        /// <summary>The latest things that happened: number n is at [n % Items.Kept].</summary>
        public readonly Moment[] events = new Moment[Items.Kept];
        public float eventCount;

        const int MaxBoxes = 48;

        public bool BoxThere(int i) => boxes[i];
        /// <summary>For the intro: there are none yet.</summary>
        public void NoBoxes() => System.Array.Clear(boxes, 0, boxes.Length);
        public Slot SlotOf(int player, int i) => slots[player * Items.Slots + i];

        /// <summary>Copies the simulation, drawn `blend` of the way from the previous step to the latest.</summary>
        public void Take(Race race, float blend, float pace)
        {
            time = race.Time - (1 - blend) * Race.Dt;
            this.pace = pace;
            for (int i = 0; i < cars.Length; i++)
            {
                Car car = race.Cars[i];
                cars[i] = new CarState
                {
                    pose = CarPose.Lerp(car.previous, car.pose, blend),
                    along = car.along, side = car.side, lift = car.verticalSpeed, throttle = car.throttle, meter = car.meter, charge = car.charge,
                    frontSlide = car.frontSlide, rearSlide = car.rearSlide,
                    shield = car.shield, stall = car.stall, tumble = car.tumble, phase = car.phase, wormhole = car.Inside ? car.wormhole + (1 - blend) * Race.Dt : 0,
                    boosting = car.IsBoosting || car.Inside, drifting = car.drifting, airborne = car.airborne, scraping = car.scraping, drafting = car.draft > 0.2f,
                    turbo = car.turbo > 0,
                };
            }
            for (int i = 0; i < players.Length; i++)
            {
                Car car = race.Cars[i];
                ref PlayerState p = ref players[i];
                p.place = car.place;
                p.laps = car.lapsDone;
                p.lapStart = car.lapStart;
                p.lastLap = car.lastLap;
                p.bestLap = car.bestLap;
                p.finish = car.finishTime;
                Tally t = car.tally;
                p.walls = t.walls; p.wall = t.wall; p.bumps = t.bumps; p.bump = t.bump; p.landings = t.landings; p.landing = t.landing;
                p.boosts = t.boosts; p.slings = t.slings; p.sling = t.sling;
                p.chosen = car.chosen;
                car.slots.CopyTo(slots, i * Items.Slots);
                p.threat = car.threat;
                p.boxes = car.boxes;
                p.uses = car.uses;
                p.lastUsed = (int)car.lastUsed;
                p.hits = car.hits;
                p.recharge = car.recharge;
            }
            Items items = race.Items;
            for (int i = 0; i < items.Boxes.Length; i++) boxes[i] = items.Boxes[i].away <= 0;
            items.Mines.CopyTo(mines, 0);
            items.Seekers.CopyTo(seekers, 0);
            for (int i = 0; i < seekers.Length; i++) seekers[i].s -= seekers[i].speed * Race.Dt * (1 - blend);
            items.Wormholes.Portals.CopyTo(portals, 0);
            for (int i = 0; i < portals.Length; i++) portals[i].s -= portals[i].speed * Race.Dt * (1 - blend);
            items.Events.CopyTo(events, 0);
            eventCount = items.EventCount;
        }

        /// <summary>The joiner's own race, which runs ahead of the host's.</summary>
        public void Take(RaceFollower follower)
        {
            Take(follower.Race, follower.Blend, follower.Pace);
            for (int i = 0; i < cars.Length; i++) cars[i].pose = follower.Shown(i, cars[i].pose);
            follower.Events.CopyTo(events, 0);
            eventCount = follower.EventCount;
        }

        /// <summary>The moment `t` of the way from a to b. Everything that isn't a movement comes from b.</summary>
        public void Blend(Track track, RaceState a, RaceState b, float t)
        {
            time = Mathf.Lerp(a.time, b.time, t);
            pace = b.pace;
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i] = b.cars[i];
                if (a.cars[i].Inside != cars[i].Inside) continue; // there is nothing between the road and a wormhole
                cars[i].wormhole = Mathf.Lerp(a.cars[i].wormhole, cars[i].wormhole, t);
                CarPose from = a.cars[i].pose;
                track.Shift(ref from, b.cars[i].pose.lane); // it may have changed roads in between
                cars[i].pose = CarPose.Lerp(from, b.cars[i].pose, t);
            }
            b.players.CopyTo(players, 0);
            b.slots.CopyTo(slots, 0);
            b.boxes.CopyTo(boxes, 0);
            b.mines.CopyTo(mines, 0);
            for (int i = 0; i < seekers.Length; i++)
            {
                Seeker was = a.seekers[i];
                seekers[i] = b.seekers[i];
                if (!was.live || !seekers[i].live || was.owner != seekers[i].owner || was.s > seekers[i].s) continue;
                var from = new CarPose { lane = was.lane, progress = was.s, x = was.x };
                track.Shift(ref from, seekers[i].lane);
                seekers[i].s = Mathf.Lerp(from.progress, seekers[i].s, t);
                seekers[i].x = Mathf.Lerp(from.x, seekers[i].x, t);
            }
            for (int i = 0; i < portals.Length; i++)
            {
                Portal was = a.portals[i];
                portals[i] = b.portals[i];
                if (was.open <= 0 || portals[i].open <= 0) continue;
                portals[i].open = Mathf.Lerp(was.open, portals[i].open, t);
                var from = new CarPose { lane = was.lane, progress = was.s, x = was.x };
                track.Shift(ref from, portals[i].lane);
                portals[i].s = Mathf.Lerp(from.progress, portals[i].s, t);
                portals[i].x = Mathf.Lerp(from.x, portals[i].x, t);
            }
            b.events.CopyTo(events, 0);
            eventCount = b.eventCount;
        }
    }

    /// <summary>
    /// Someone who only watches: plays the host's updates back a moment late, so there is nearly always one on either side to
    /// glide between. At 400 km/h anything else looks like stuttering. Whoever plays has a RaceFollower.
    /// </summary>
    public sealed class RaceStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly Track track;
        readonly Race race; // what the host's updates are read into
        readonly Tape tape = new Tape();
        readonly RaceState[] ring = new RaceState[8];
        int count; // updates received; the newest is ring[(count - 1) % length]
        float clock, sinceNewest;

        public RaceStream(Track track)
        {
            this.track = track;
            race = new Race(track);
            for (int i = 0; i < ring.Length; i++) ring[i] = new RaceState();
        }

        RaceState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (data == null || data.Length < 100) return;
            tape.Data = data;
            tape.Start(false);
            var word = new Word();
            word.Sync(tape);
            race.Sync(tape);
            next.Take(race, 1, word.Pace);
            count++;
            // A new race: forget the old one.
            if (count > 1 && next.time < Back(1).time - 0.01f)
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.time;
            }
            sinceNewest = word.Over;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(RaceState into, float dt)
        {
            if (count == 0) return false;
            RaceState newest = Back(0);
            sinceNewest += dt;
            float target = newest.time + (sinceNewest - Delay) * newest.pace;
            clock += dt * newest.pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1 - Mathf.Exp(-4f * dt)), newest.time);

            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).time > clock) older++;
            if (most == 0) { into.Blend(track, newest, newest, 1); return true; }
            RaceState a = Back(older), b = Back(older - 1);
            into.Blend(track, a, b, Mathf.Clamp01(Mathf.InverseLerp(a.time, b.time, clock)));
            return true;
        }
    }
}
