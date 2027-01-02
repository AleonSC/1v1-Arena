using Foresight;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>A hole in the air over the road: a way into a wormhole, or out of one.</summary>
    public struct Portal
    {
        public int lane;
        public float s, x;
        /// <summary>How wide it stands, from 0 (not there) to 1.</summary>
        public float open;
        /// <summary>How fast it is moving along the road.</summary>
        public float speed;
    }

    /// <summary>
    /// The wormhole power-up. A portal opens in front of the player, who drives into it and down a straight tunnel
    /// that is nowhere near the track. Another portal opens just ahead of whoever was in front of them, moves along
    /// with that car, and lets them out there.
    ///
    /// While a car is inside, its pose has another meaning: x is how far round the tunnel's wall it has steered, and
    /// progress glides from the way in to the way out, so the map, the places and the laps all still make sense.
    /// </summary>
    public sealed class Wormholes
    {
        /// <summary>Seconds from the press to going in, from going in to coming out, and that a portal takes to open and to close.</summary>
        public const float WayInTime = 0.55f, InsideTime = 2.2f, OpenTime = 0.3f, CloseTime = 0.4f;
        /// <summary>How fast it is in there, in metres per second.</summary>
        public const float Speed = 330f;
        /// <summary>How far ahead of the car in front it comes out, and how long before that the way out appears.</summary>
        const float Ahead = 14f, WayOutTime = 0.55f;
        /// <summary>Speed on coming out: at least this, and this much more than the car behind.</summary>
        const float LeaveSpeed = 112f, Faster = 10f;
        /// <summary>With nobody ahead it is only a short cut, of this many metres.</summary>
        const float ShortCut = 60f;
        /// <summary>The finishing line has to be driven over: nothing comes out closer to it, or can be opened closer to it, than this.</summary>
        const float Home = 30f, TooLate = 120f;
        /// <summary>Where to try to come out: how far to the side of the car in front, and how much clear road to ask for, first and if there is nowhere like that.</summary>
        static readonly float[] Beside = { 3.4f, -3.4f, 5.1f, -5.1f, 6.8f, -6.8f, 0 }, RoomAhead = { 30f, 7f };

        /// <summary>Each player's way in, followed by each player's way out.</summary>
        public readonly Portal[] Portals = new Portal[Race.Players * 2];

        sealed class Trip
        {
            /// <summary>Seconds until it goes in, 0 when it isn't about to.</summary>
            public float wait;
            /// <summary>Where it went in, and how long it has been inside.</summary>
            public float from, time;
            /// <summary>Whoever it is to come out in front of, or null.</summary>
            public Car mark;
            /// <summary>The way out is there, this much further on than it might have been because something was in the way.</summary>
            public bool ending;
            public float extra;
        }

        readonly Race race;
        readonly Track track;
        readonly Items items;
        readonly Trip[] trips = new Trip[Race.Players];

        public Wormholes(Race race, Items items)
        {
            this.race = race;
            this.items = items;
            track = race.Track;
            for (int i = 0; i < trips.Length; i++) trips[i] = new Trip();
        }

        static float Finish(Track track) => Race.LapCount * track.Length;

        /// <summary>Opens the way in. Returns false when it is too late in the race for that, or when there is one already.</summary>
        public bool Open(int player)
        {
            if (trips[player].wait > 0 || Finish(track) - race.Cars[player].pose.progress < TooLate) return false;
            trips[player].wait = WayInTime;
            Portals[player] = default;
            WayIn(player);
            items.Happen(Happening.Portal, Portals[player]);
            return true;
        }

        public void Step(float dt)
        {
            for (int i = 0; i < Race.Players; i++)
            {
                Car car = race.Cars[i];
                Trip trip = trips[i];
                bool waiting = trip.wait > 0 && car.finishTime < 0;
                Swing(ref Portals[i], waiting, dt);
                Swing(ref Portals[Race.Players + i], car.Inside && trip.ending, dt);
                if (car.Inside) Inside(i, car, trip, dt);
                else if (waiting)
                {
                    trip.wait -= dt;
                    if (trip.wait > 0) WayIn(i);
                    else Enter(i, car, trip);
                }
                else trip.wait = 0;
            }
        }

        static void Swing(ref Portal portal, bool open, float dt)
        {
            portal.open = Mathf.MoveTowards(portal.open, open ? 1 : 0, dt / (open ? OpenTime : CloseTime));
            portal.speed = 0;
        }

        /// <summary>
        /// The way in is wherever the car will be when the wait is over. For a car that keeps going as it is, that is
        /// always the same place. For one that has stopped, the portal comes to it.
        /// </summary>
        void WayIn(int player)
        {
            Car car = race.Cars[player];
            float scale = track.At(car.pose.lane, car.pose.progress).scale, wait = trips[player].wait;
            Put(ref Portals[player], car.pose.lane, car.pose.progress + Mathf.Max(car.along, 40f) * wait / scale, car.pose.x + car.side * wait);
        }

        /// <summary>Stands a portal on the road here, or as near as the walls allow.</summary>
        void Put(ref Portal portal, int lane, float s, float x)
        {
            var pose = new CarPose { lane = lane, progress = s, x = x };
            track.Shift(ref pose, track.LaneFor(lane, s, x));
            track.Walls(pose.lane, pose.progress, pose.x, out float left, out float right, out _, out _);
            const float room = Car.HalfWidth + 0.5f;
            portal.speed = lane == pose.lane && portal.open > 0 ? (pose.progress - portal.s) / Race.Dt : 0;
            portal.lane = pose.lane;
            portal.s = pose.progress;
            portal.x = Mathf.Clamp(pose.x, left + room, right - room);
        }

        void Enter(int player, Car car, Trip trip)
        {
            items.Happen(Happening.WarpIn, car);
            trip.wait = 0;
            trip.from = car.pose.progress;
            trip.time = 0;
            trip.mark = InFront(player);
            trip.ending = false;
            car.Enter(InsideTime);
        }

        /// <summary>The rival if they are ahead, otherwise the next car up the road.</summary>
        Car InFront(int player)
        {
            Car me = race.Cars[player], rival = race.Cars[1 - player], next = null;
            // Nobody who is in a wormhole themselves, or two could chase each other round for ever.
            if (rival.pose.progress > me.pose.progress && rival.finishTime < 0 && !rival.Inside) return rival;
            foreach (Car car in race.Cars)
                if (car.pose.progress > me.pose.progress && car.finishTime < 0 && !car.Inside && (next == null || car.pose.progress < next.pose.progress)) next = car;
            return next;
        }

        /// <summary>Where it would come out, this many seconds from now.</summary>
        float Goal(Trip trip, float later)
        {
            float driven = trip.from + (trip.time + later) * Car.TopSpeed; // never worse than staying on the road
            return trip.mark == null ? driven + ShortCut : Mathf.Max(driven, trip.mark.pose.progress + trip.mark.along * later + Ahead);
        }

        void Inside(int player, Car car, Trip trip, float dt)
        {
            float last = Finish(track) - Home;
            // Too close to the end for the whole trip: come out as soon as there can be a portal to come out of.
            if (Goal(trip, car.wormhole) >= last) car.wormhole = Mathf.Min(car.wormhole, WayOutTime);
            trip.time += dt;

            float left = car.wormhole = car.wormhole - dt;
            float goal = Mathf.Max(trip.from, Mathf.Min(Goal(trip, 0), last));
            ref Portal way = ref Portals[Race.Players + player];
            if (left <= WayOutTime)
            {
                if (!trip.ending)
                {
                    trip.ending = true;
                    way = default;
                    CarPose near = trip.mark != null ? trip.mark.pose : default;
                    trip.extra = Clear(car, near.lane, goal, near.x, ref way);
                    items.Happen(Happening.Portal, way);
                }
                else Put(ref way, way.lane, Mathf.Max(way.s, goal + trip.extra), way.x);
            }
            if (left <= 0)
            {
                Leave(car, trip, ref way);
                return;
            }
            float k = 1 - left / InsideTime;
            car.pose.progress = Mathf.Max(car.pose.progress, Mathf.Lerp(trip.from, goal, k * k * (3 - 2 * k)));
        }

        void Leave(Car car, Trip trip, ref Portal way)
        {
            trip.ending = false;
            // Something may have got in the way since.
            for (int i = 0; i < 20 && way.s < Finish(track) - 10f && !Free(car, way.lane, way.s, way.x, 6f); i++) Put(ref way, way.lane, way.s + 3f, way.x);
            float speed = trip.mark != null ? Mathf.Max(LeaveSpeed, trip.mark.along + Faster) : LeaveSpeed;
            car.Leave(track, way.lane, way.s, way.x, Mathf.Min(speed, Car.BoostSpeed));
            items.Happen(Happening.WarpOut, car);
        }

        /// <summary>
        /// Looks for a clear piece of road from s on: beside the line the car in front is on, away from everyone
        /// else, from mines, and from the ends of walls. Returns how far past s it had to go.
        /// </summary>
        float Clear(Car me, int lane, float s, float x, ref Portal way)
        {
            float side = x > 0 ? -1 : 1; // the one with more room
            foreach (float ahead in RoomAhead)
                for (int row = 0; row < 8 && s + row * 5f < Finish(track) - 10f; row++)
                    foreach (float across in Beside)
                    {
                        var pose = new CarPose { lane = lane, progress = s + row * 5f, x = x + across * side };
                        track.Shift(ref pose, track.LaneFor(lane, pose.progress, pose.x));
                        if (!Open(pose) || !Free(me, pose.lane, pose.progress, pose.x, ahead)) continue;
                        way.lane = pose.lane;
                        way.s = pose.progress;
                        way.x = pose.x;
                        return pose.progress - s;
                    }
            Put(ref way, lane, s, x);
            return 0;
        }

        /// <summary>Whether there is road here, for as far as the portal still moves (some 50 m), and for a while after that.</summary>
        bool Open(in CarPose pose)
        {
            for (float on = 0; on <= 90f; on += 5f)
            {
                // Where a side lane joins, the end of the wall between the two is only there for the main road.
                CarPose there = pose;
                there.progress += on;
                track.Shift(ref there, track.LaneFor(pose.lane, there.progress, pose.x));
                track.Walls(there.lane, there.progress, there.x, out float left, out float right, out _, out _);
                if (there.x < left + 1.6f || there.x > right - 1.6f) return false;
            }
            return true;
        }

        public void Sync(Tape t)
        {
            for (int i = 0; i < Portals.Length; i++)
            {
                ref Portal p = ref Portals[i];
                t.Do(ref p.lane); t.Do(ref p.s); t.Do(ref p.x); t.Do(ref p.open); t.Do(ref p.speed);
            }
            foreach (Trip trip in trips)
            {
                t.Do(ref trip.wait); t.Do(ref trip.from); t.Do(ref trip.time); t.Do(ref trip.ending); t.Do(ref trip.extra);
                int mark = System.Array.IndexOf(race.Cars, trip.mark);
                t.Do(ref mark);
                trip.mark = mark < 0 ? null : race.Cars[mark];
            }
        }

        /// <summary>Whether there is nobody on this line, up to so far ahead, and no mine.</summary>
        bool Free(Car me, int lane, float s, float x, float ahead)
        {
            foreach (Car car in race.Cars)
            {
                float gap = track.Gap(s, car.pose.progress);
                if (car != me && !car.Inside && car.pose.lane == lane && Mathf.Abs(car.pose.x - x) < 2.8f && gap > -6f && gap < ahead) return false;
            }
            foreach (Mine mine in items.Mines)
            {
                float gap = track.Gap(s, mine.s);
                if (mine.live && mine.lane == lane && Mathf.Abs(mine.x - x) < 2.8f && gap > -4f && gap < 45f) return false;
            }
            return true;
        }
    }

    public sealed partial class Car
    {
        /// <summary>Seconds left inside a wormhole.</summary>
        public float wormhole;
        public bool Inside => wormhole > 0;
        /// <summary>Not on the road as far as anything there is concerned: nothing can touch it.</summary>
        public bool Gone => Phased || Inside;

        /// <summary>Into a wormhole, leaving whatever was going on behind.</summary>
        public void Enter(float seconds)
        {
            wormhole = seconds;
            Settled(new CarPose { progress = pose.progress }, Mathf.Max(along, TopSpeed));
        }

        /// <summary>Back on the road, going straight along it.</summary>
        public void Leave(Track track, int lane, float s, float x, float speed)
        {
            wormhole = 0;
            float way = track.Leads(lane, s, x); // where a side lane joins, the road runs at an angle
            Settled(new CarPose { lane = lane, progress = s, x = x, yaw = way }, speed * Mathf.Cos(way));
            side = speed * Mathf.Sin(way);
            yawRate = track.At(lane, s).curve * speed; // already turning with the road
            padTimer = 0.4f;
        }

        void Settled(CarPose at, float speed)
        {
            pose = previous = at; // it was never in between
            along = speed;
            side = verticalSpeed = yawRate = steer = rollRate = pitchRate = 0;
            frontSlide = rearSlide = frontUpset = rearUpset = 0;
            turbo = padTimer = stall = tumble = phase = draft = threat = 0;
            charge = straighten = against = 0;
            drifting = airborne = boosting = false;
        }

        /// <summary>A step inside a wormhole. There is no road to hold or to hit: it only flies, and steering takes it round the tunnel's wall. Wormholes sees to its progress.</summary>
        void Fly(CarInput input, float dt)
        {
            const float round = 25f; // metres per second
            float target = Mathf.Clamp(input.steer, -1, 1);
            steer = Mathf.MoveTowards(steer, target, (Mathf.Abs(target) < Mathf.Abs(steer) ? SteerRelease : SteerAttack) * dt);
            along = Mathf.MoveTowards(along, Wormholes.Speed, 700f * dt);
            side += (steer * round - side) * Mathf.Min(1, 7f * dt);
            throttle = 1;
            pose.x += side * dt;
            pose.yaw = side * 0.012f;
            pose.wheel = steer * 0.25f;
            pose.roll = -side * 0.006f;
            meter = Mathf.Min(1, meter + IdleCharge * dt);
        }
    }
}
