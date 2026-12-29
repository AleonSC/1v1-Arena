using Foresight;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>
    /// Everybody else on the road. They drive on the right, take turns at random, stop behind each other and pull over for a
    /// siren. They are cars like the players', so they can be shoved, spun and wrecked like them.
    /// </summary>
    public sealed class Driver
    {
        const float Lane = 3.4f, Corner = 9.5f;

        public readonly Car Car = new Car { Top = 16f, Force = 0.75f };
        /// <summary>What it looks like: 0 to 2 are taxis.</summary>
        public int Look;
        int a, b, c; // from this crossing to that one, and on to the next
        float waited, bold, side;
        public float Stunned, Stuck;
        public bool Pulled;

        public Driver(int number)
        {
            Look = number < 5 ? 0 : 1 + (number - 5) % 6;
            if (Look == 6) { Car.Mass = 1.5f; Car.Size = new Vector2(1.02f, 2.45f); }
        }

        public void Sync(Tape t)
        {
            Car.Sync(t, false);
            int way = a | b << 7 | c << 14;
            t.Do(ref way);
            a = way & 127; b = way >> 7 & 127; c = way >> 14 & 127;
            t.Open();
            t.Rare(ref waited); t.Rare(ref bold); t.Rare(ref side); t.Rare(ref Stunned); t.Rare(ref Stuck); t.Rare(ref Pulled);
            t.Close();
        }

        static bool Joined(int x, int y)
        {
            foreach (var l in Streets.Links[x])
                if (l.Street && !l.Jump) foreach (var m in Streets.Links[l.To]) if (m.To == y && m.Street) return true;
            return false;
        }

        static int Beyond(int from, int at, Dice dice)
        {
            int column = at % City.Lines, row = at / City.Lines, found = -1, n = 0;
            for (int w = 0; w < 4; w++)
            {
                int x = column + (int)City.Ways[w].x, y = row + (int)City.Ways[w].y;
                if (x < 0 || y < 0 || x >= City.Lines || y >= City.Lines) continue;
                int to = Streets.Crossing(x, y);
                if (to == from || !Joined(at, to)) continue;
                // Straight on more often than not.
                int weight = (x - column, y - row) == (column - from % City.Lines, row - from / City.Lines) ? 3 : 2;
                n += weight;
                if (dice.Next(n) < weight) found = to;
            }
            return found >= 0 ? found : from;
        }

        /// <summary>Somewhere on a street, well away from everyone who matters.</summary>
        public void Place(Dice dice, Car[] away, float far)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                a = dice.Next(Streets.Crossings); b = Beyond(-1, a, dice);
                Vector2 way = (Streets.Dots[b] - Streets.Dots[a]).normalized, at = Vector2.Lerp(Streets.Dots[a], Streets.Dots[b], 0.2f + 0.55f * (float)dice.NextDouble()) + new Vector2(way.y, -way.x) * Lane;
                bool free = true;
                foreach (var o in away) if (o != null && o != Car && (o.At - at).sqrMagnitude < (o.Mass > 1.9f ? far * far : 100f)) free = false;
                if (!free && tries < 59) continue;
                c = Beyond(a, b, dice);
                Car.Put(at, Mathf.Atan2(way.x, way.y));
                Car.Going = way * Rules.TrafficSpeed * 0.8f;
                Car.Health = 100f; Car.Flat = Car.Slip = Car.Dead = Car.Wet = 0f;
                Stunned = Stuck = waited = 0f; side = 0f;
                return;
            }
        }

        /// <summary>Knocked about: it takes them a while to get over it. Really hard, and that's it for the car.</summary>
        public void Bumped(float hard) { if (hard > 5f) Stunned = Mathf.Max(Stunned, hard > 13f ? Rules.WreckTime : 1.2f + hard * 0.12f); }

        public Pedals Think(ChaseSim sim, Dice dice, float dt)
        {
            var p = new Pedals();
            Stuck = Car.Speed < 1f ? Stuck + dt : 0f;
            if (Stunned > 0f) { Stunned -= dt; p.Brake = Car.Forward > 0.5f ? 0.5f : 0f; return p; }

            Vector2 from = Streets.Dots[a], to = Streets.Dots[b], way = (to - from).normalized, right = new Vector2(way.y, -way.x);
            Vector2 next = (Streets.Dots[c] - to).normalized, nextRight = new Vector2(next.y, -next.x);
            float left = Vector2.Dot(to - Car.At, way);
            bool turns = Vector2.Dot(way, next) < 0.9f;

            // For the siren everyone goes to the side.
            var cop = sim.Cars[Rules.Cop];
            Vector2 off = Car.At - cop.At;
            Pulled = cop.Working && sim.Time > Rules.HeadStart && off.sqrMagnitude < Rules.PullOver * Rules.PullOver && Vector2.Dot(off, cop.Going) > 0f && left > Corner;
            side = Mathf.MoveTowards(side, Pulled ? 2.3f : 0f, dt * 2.6f);

            Vector2 goal;
            if (left > Corner + 1f) goal = to - way * Mathf.Max(Corner - 2f, left - 8f) + right * (Lane + side);
            else
            {
                goal = to + next * Corner + nextRight * Lane;
                if ((goal - Car.At).sqrMagnitude < 30f || Vector2.Dot(goal - Car.At, next) < 1f) { a = b; b = c; c = Beyond(a, b, dice); }
            }
            Vector2 aim = goal - Car.At;
            float bend = Mathf.Repeat(Mathf.Atan2(aim.x, aim.y) - Car.Yaw + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            p.Steer = Mathf.Clamp(bend * 2.2f, -1f, 1f);

            float speed = Rules.TrafficSpeed * (0.9f + 0.05f * (Look % 4));
            if (turns && left < 24f) speed = Mathf.Lerp(6.5f, speed, (left - 8f) / 16f);
            if (Pulled) speed = 2.5f;
            if (Mathf.Abs(bend) > 0.9f) speed = Mathf.Min(speed, 5f);

            // Somebody in the way?
            bold = Mathf.Max(0f, bold - dt);
            if (bold <= 0f)
                foreach (var o in sim.All)
                {
                    if (o == Car) continue;
                    Vector2 d = o.At - Car.At;
                    float ahead = Vector2.Dot(d, Car.Ahead), across = Mathf.Abs(Vector2.Dot(d, Car.Right(Car.Yaw)));
                    if (ahead > 0f && ahead < 7f + Car.Speed * 0.8f && across < 2.1f + ahead * 0.06f) speed = Mathf.Min(speed, Mathf.Max(0f, (ahead - 6f) * 1.2f));
                }
            waited = speed < 1f && !Pulled ? waited + dt : 0f;
            if (waited > 2.5f + Look * 0.3f) { bold = 2.5f; waited = 0f; }

            float now = Car.Forward;
            p.Gas = Mathf.Clamp01((speed - now) * 0.5f); p.Brake = Mathf.Clamp01((now - speed - 0.5f) * 0.25f);
            if (now < 0.6f && speed < 0.5f) p.Brake = 0f;
            return p;
        }
    }
}
