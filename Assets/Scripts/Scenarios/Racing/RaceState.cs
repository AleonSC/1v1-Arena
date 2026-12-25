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
    /// How a player's race is going, plus running counts of what has happened to them. Counts survive a
    /// missed update, where a flag that was only up for a moment would be lost.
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
    }

    /// <summary>
    /// One moment of the race: all the views need, and all that is sent to an online joiner. The simulation
    /// fills it on the host; the joiner blends it from the last two that arrived.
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

        const int MaxBoxes = 48, BoxesPerNumber = 24; // a float holds that many bits exactly
        const int CarSize = 22, PlayerSize = 22, SlotSize = 2, MineSize = 3, SeekerSize = 4, PortalSize = 4, EventSize = 4;
        const int Size = 3 + Race.CarCount * CarSize + Race.Players * (PlayerSize + Items.Slots * SlotSize) + MaxBoxes / BoxesPerNumber
            + Items.MaxMines * MineSize + Items.MaxSeekers * SeekerSize + Race.Players * 2 * PortalSize + Items.Kept * EventSize;

        // For counting what happens to a player: whether they were boosting, and the time since each kind of knock.
        readonly bool[] wasBoosting = new bool[Race.Players];
        readonly float[] quiet = new float[Race.Players * 3];

        public bool BoxThere(int i) => boxes[i];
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

        /// <summary>Counts what the latest simulation step did to a player, for the effects. Call after every step.</summary>
        public void Note(int player, Car car)
        {
            ref PlayerState p = ref players[player];
            Count(car.wallHit, 5f, ref p.walls, ref p.wall, ref quiet[player * 3]);
            Count(car.bump, 1.5f, ref p.bumps, ref p.bump, ref quiet[player * 3 + 1]);
            Count(car.landing, 4f, ref p.landings, ref p.landing, ref quiet[player * 3 + 2]);
            if (car.slingshot > 0)
            {
                p.slings++;
                p.sling = car.slingshot;
            }
            if (car.IsBoosting && !wasBoosting[player] || car.padHit) p.boosts++;
            wasBoosting[player] = car.IsBoosting;
        }

        static void Count(float hit, float least, ref float count, ref float size, ref float since)
        {
            since += Race.Dt;
            if (hit < least || since < 0.12f && hit < size * 1.5f) return; // one knock can touch for several steps
            since = 0;
            count++;
            size = hit;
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

        // Read and Write walk the same fields in the same order; a float array is what the network carries.
        float[] data;
        int at;
        bool writing;

        public float[] Write(float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            Walk(into, true);
            return into;
        }

        public bool Read(float[] from)
        {
            if (from == null || from.Length != Size) return false;
            Walk(from, false);
            return true;
        }

        void Walk(float[] array, bool write)
        {
            data = array;
            at = 0;
            writing = write;
            Pass(ref time); Pass(ref pace); Pass(ref eventCount);
            for (int i = 0; i < cars.Length; i++)
            {
                ref CarState c = ref cars[i];
                Pass(ref c.pose.progress); Pass(ref c.pose.x); Pass(ref c.pose.y); Pass(ref c.pose.yaw);
                Pass(ref c.pose.wheel); Pass(ref c.pose.roll); Pass(ref c.pose.pitch);
                Pass(ref c.along); Pass(ref c.side); Pass(ref c.lift); Pass(ref c.throttle); Pass(ref c.meter); Pass(ref c.charge);
                Pass(ref c.frontSlide); Pass(ref c.rearSlide); Pass(ref c.shield); Pass(ref c.stall); Pass(ref c.tumble); Pass(ref c.phase); Pass(ref c.wormhole);
                float flags = (c.boosting ? 1 : 0) + (c.drifting ? 2 : 0) + (c.airborne ? 4 : 0) + (c.scraping ? 8 : 0) + (c.drafting ? 16 : 0) + (c.turbo ? 32 : 0);
                Pass(ref flags);
                int f = (int)flags;
                c.boosting = (f & 1) != 0; c.drifting = (f & 2) != 0; c.airborne = (f & 4) != 0; c.scraping = (f & 8) != 0; c.drafting = (f & 16) != 0; c.turbo = (f & 32) != 0;
                Pass(ref c.pose.lane);
            }
            for (int i = 0; i < players.Length; i++)
            {
                ref PlayerState p = ref players[i];
                Pass(ref p.place); Pass(ref p.laps); Pass(ref p.lapStart); Pass(ref p.lastLap); Pass(ref p.bestLap); Pass(ref p.finish);
                Pass(ref p.walls); Pass(ref p.wall); Pass(ref p.bumps); Pass(ref p.bump); Pass(ref p.landings); Pass(ref p.landing);
                Pass(ref p.boosts); Pass(ref p.slings); Pass(ref p.sling);
                Pass(ref p.chosen); Pass(ref p.threat); Pass(ref p.boxes); Pass(ref p.uses); Pass(ref p.lastUsed); Pass(ref p.hits); Pass(ref p.recharge);
            }
            for (int i = 0; i < slots.Length; i++)
            {
                ref Slot s = ref slots[i];
                int item = (int)s.item;
                Pass(ref item);
                s.item = (Item)item;
                Pass(ref s.roulette);
            }
            for (int i = 0; i < MaxBoxes; i += BoxesPerNumber)
            {
                int bits = 0;
                for (int k = 0; k < BoxesPerNumber; k++) if (boxes[i + k]) bits |= 1 << k;
                Pass(ref bits);
                for (int k = 0; k < BoxesPerNumber; k++) boxes[i + k] = (bits & 1 << k) != 0;
            }
            for (int i = 0; i < mines.Length; i++)
            {
                ref Mine m = ref mines[i];
                Pass(ref m.live, ref m.owner, ref m.lane);
                Pass(ref m.s); Pass(ref m.x);
            }
            for (int i = 0; i < seekers.Length; i++)
            {
                ref Seeker r = ref seekers[i];
                Pass(ref r.live, ref r.owner, ref r.lane);
                Pass(ref r.s); Pass(ref r.x); Pass(ref r.speed);
            }
            for (int i = 0; i < portals.Length; i++)
            {
                ref Portal p = ref portals[i];
                Pass(ref p.lane); Pass(ref p.s); Pass(ref p.x); Pass(ref p.open);
            }
            for (int i = 0; i < events.Length; i++)
            {
                ref Moment e = ref events[i];
                int what = (int)e.what * 8 + e.lane;
                Pass(ref what);
                e.what = (Happening)(what / 8);
                e.lane = what % 8;
                Pass(ref e.s); Pass(ref e.x); Pass(ref e.y);
            }
        }

        void Pass(ref bool live, ref int owner, ref int lane)
        {
            int all = (live ? 1 : 0) + owner * 2 + lane * 4;
            Pass(ref all);
            live = all % 2 == 1;
            owner = all / 2 % 2;
            lane = all / 4;
        }

        void Pass(ref int value)
        {
            float f = value;
            Pass(ref f);
            value = (int)f;
        }

        void Pass(ref float value)
        {
            if (writing) data[at++] = value;
            else value = data[at++];
        }
    }

    /// <summary>
    /// Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to
    /// glide between. At 400 km/h anything else looks like stuttering.
    /// </summary>
    public sealed class RaceStream
    {
        const float Delay = 0.06f, Lost = 0.3f;
        readonly Track track;
        readonly RaceState[] ring = new RaceState[8];
        int count; // updates received; the newest is ring[(count - 1) % length]
        float clock, sinceNewest;

        public RaceStream(Track track)
        {
            this.track = track;
            for (int i = 0; i < ring.Length; i++) ring[i] = new RaceState();
        }

        RaceState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data)) return;
            count++;
            // A new race: forget the old one.
            if (count > 1 && next.time < Back(1).time - 0.01f)
            {
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
                clock = next.time;
            }
            sinceNewest = 0;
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
