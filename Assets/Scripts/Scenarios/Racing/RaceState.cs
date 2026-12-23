using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>What it takes to draw and hear one car.</summary>
    public struct CarState
    {
        public CarPose pose;
        public float along, side, lift, throttle, meter;
        /// <summary>How far each axle has lost its grip, 0 to 1.</summary>
        public float frontSlide, rearSlide;
        public bool boosting, drifting, airborne, scraping, drafting;

        public float Speed => Mathf.Sqrt(along * along + side * side);
        public float Forward => along * Mathf.Cos(pose.yaw) + side * Mathf.Sin(pose.yaw);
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
        public float boosts, slings;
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

        const int CarSize = 15, PlayerSize = 14, Size = 2 + Race.CarCount * CarSize + Race.Players * PlayerSize;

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
                    along = car.along, side = car.side, lift = car.verticalSpeed, throttle = car.throttle, meter = car.meter,
                    frontSlide = car.frontSlide, rearSlide = car.rearSlide,
                    boosting = car.IsBoosting, drifting = car.drifting, airborne = car.airborne, scraping = car.scraping, drafting = car.draft > 0.2f,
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
            }
        }

        /// <summary>The moment `t` of the way from a to b. Everything that isn't a movement comes from b.</summary>
        public void Blend(RaceState a, RaceState b, float t)
        {
            time = Mathf.Lerp(a.time, b.time, t);
            pace = b.pace;
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i] = b.cars[i];
                cars[i].pose = CarPose.Lerp(a.cars[i].pose, b.cars[i].pose, t);
            }
            b.players.CopyTo(players, 0);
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
            Pass(ref time); Pass(ref pace);
            for (int i = 0; i < cars.Length; i++)
            {
                ref CarState c = ref cars[i];
                Pass(ref c.pose.progress); Pass(ref c.pose.x); Pass(ref c.pose.y); Pass(ref c.pose.yaw);
                Pass(ref c.pose.wheel); Pass(ref c.pose.roll); Pass(ref c.pose.pitch);
                Pass(ref c.along); Pass(ref c.side); Pass(ref c.lift); Pass(ref c.throttle); Pass(ref c.meter);
                Pass(ref c.frontSlide); Pass(ref c.rearSlide);
                float flags = (c.boosting ? 1 : 0) + (c.drifting ? 2 : 0) + (c.airborne ? 4 : 0) + (c.scraping ? 8 : 0) + (c.drafting ? 16 : 0);
                Pass(ref flags);
                int f = (int)flags;
                c.boosting = (f & 1) != 0; c.drifting = (f & 2) != 0; c.airborne = (f & 4) != 0; c.scraping = (f & 8) != 0; c.drafting = (f & 16) != 0;
            }
            for (int i = 0; i < players.Length; i++)
            {
                ref PlayerState p = ref players[i];
                Pass(ref p.place); Pass(ref p.laps); Pass(ref p.lapStart); Pass(ref p.lastLap); Pass(ref p.bestLap); Pass(ref p.finish);
                Pass(ref p.walls); Pass(ref p.wall); Pass(ref p.bumps); Pass(ref p.bump); Pass(ref p.landings); Pass(ref p.landing);
                Pass(ref p.boosts); Pass(ref p.slings);
            }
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
        readonly RaceState[] ring = new RaceState[8];
        int count; // updates received; the newest is ring[(count - 1) % length]
        float clock, sinceNewest;

        public RaceStream()
        {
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
            if (most == 0) { into.Blend(newest, newest, 1); return true; }
            RaceState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, Mathf.Clamp01(Mathf.InverseLerp(a.time, b.time, clock)));
            return true;
        }
    }
}
