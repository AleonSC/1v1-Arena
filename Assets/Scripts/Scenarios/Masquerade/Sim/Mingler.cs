using UnityEngine;

namespace Masked.Sim
{
    /// <summary>
    /// Somebody at the ball with nothing to hide: strolls from place to place, lingers, bows, fidgets, and runs from pistols.
    /// It moves with the same eight directions as a player does, and makes the same small mistakes, because that is all the
    /// disguise there is. The bot (see Brain) hides behind one of these too.
    /// </summary>
    public sealed class Mingler
    {
        static readonly Vector2[] Ways = MakeWays();
        static Vector2[] MakeWays()
        {
            var ways = new Vector2[8];
            for (int i = 0; i < 8; i++) ways[i] = new Vector2(Mathf.RoundToInt(Mathf.Sin(i * Mathf.PI / 4f)), Mathf.RoundToInt(Mathf.Cos(i * Mathf.PI / 4f)));
            return ways;
        }

        readonly BallSim sim;
        readonly Guest me;
        readonly System.Random luck;

        Vector2 goal, way;
        float keep;          // how long to hold this direction
        float stay;          // how long to stand around once there
        float bowIn = 99f;   // when to do what people do here
        float fidget;        // a small step on the spot
        float stuck;
        Vector2 stuckAt;
        bool walking, fleeing;
        float shock = -1f, calm;

        /// <summary>Standing around, with nothing else planned.</summary>
        public bool Idle => !walking && !fleeing && stay <= 0f;
        public bool Fleeing => fleeing;

        public Mingler(BallSim sim, Guest me, System.Random luck)
        {
            this.sim = sim; this.me = me; this.luck = luck;
            goal = me.At;
            stay = Roll(0f, 3.2f); // not everybody sets off at once, so neither player stands out by looking for themselves
            fidget = Roll(0.2f, 2.5f);
        }

        float Roll() => (float)luck.NextDouble();
        float Roll(float a, float b) => a + (b - a) * Roll();

        /// <summary>Stroll over to a station, bow after `wait` seconds there, and linger.</summary>
        public void Visit(int place, float wait, float linger)
        {
            GoTo(Beside(place), wait + Rules.ActTime + linger);
            bowIn = wait;
        }

        public void GoTo(Vector2 where, float linger)
        {
            goal = Ballroom.Settle(where);
            stay = linger; bowIn = 99f; keep = 0f; walking = true;
        }

        /// <summary>A free spot within reach of a station.</summary>
        Vector2 Beside(int place)
        {
            var s = Ballroom.Stations[place];
            var best = s.At;
            float room = -1f;
            for (int i = 0; i < 6; i++)
            {
                float a = Roll(0f, 2f * Mathf.PI), d = Roll(s.Solid + Rules.Body, s.Reach - 0.4f);
                var p = s.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (!Ballroom.Open(p)) continue;
                float near = 9f;
                foreach (var g in sim.Guests) if (g != me && !g.Gone) near = Mathf.Min(near, (g.At - p).sqrMagnitude);
                if (near > room) { room = near; best = p; }
            }
            return room < 0f ? Ballroom.Settle(s.At + Vector2.down * (s.Reach - 0.6f)) : best;
        }

        /// <summary>Where to next: mostly the places people go, more often the ones on tonight's list.</summary>
        public void Wander()
        {
            float r = Roll();
            if (r < 0.7f)
            {
                int place = Roll() < 0.72f ? sim.List[luck.Next(sim.List.Length)] : luck.Next(Ballroom.Stations.Length);
                if (Roll() < 0.85f) Visit(place, Roll(0.1f, 2.2f), Roll(0.2f, 3.5f));
                else GoTo(Beside(place), Roll(1f, 5f));
            }
            else if (r < 0.88f) // to talk to somebody
            {
                var other = sim.Guests[luck.Next(sim.Guests.Length)];
                GoTo(other.At + Ballroom.Heading(Roll(0f, 360f)) * Roll(0.8f, 1.2f), Roll(1.5f, 5f));
            }
            else GoTo(new Vector2(Roll(-10.5f, 10.5f), Roll(-5.6f, 5f)), Roll(0.4f, 3f));
        }

        /// <summary>The direction to press this step. `bow`: now is the moment to do what people do here.</summary>
        public Vector2 Think(float dt, out bool bow)
        {
            bow = false;
            if (Flee(dt)) return walking ? Steer(dt) : Vector2.zero;
            if (me.Leaving)
            {
                var door = Ballroom.NearestDoor(me.At);
                if ((goal - door).sqrMagnitude > 1f) { GoTo(door, 9f); }
                return Steer(dt);
            }
            if (walking)
            {
                if ((goal - me.At).sqrMagnitude > 0.16f && stuck < 0.7f) return Steer(dt);
                walking = false; stuck = 0f; keep = 0f; way = Vector2.zero;
                fidget = Roll(0.4f, 3f);
            }
            if (me.Act > 0f) return Vector2.zero;
            stay -= dt; bowIn -= dt; fidget -= dt; keep -= dt;
            if (bowIn <= 0f)
            {
                bow = true;
                bowIn = Roll() < 0.3f ? Rules.ActTime + Roll(0.3f, 1.5f) : 99f; // some like it so much, they do it again
                if (bowIn < 9f) stay = Mathf.Max(stay, bowIn + Rules.ActTime + 0.3f);
                return Vector2.zero;
            }
            if (fidget <= 0f) { fidget = Roll(0.8f, 4.5f); keep = Roll(0.05f, 0.24f); way = Ways[luck.Next(8)]; }
            return keep > 0f ? way : Vector2.zero;
        }

        /// <summary>Somebody has a pistol: get away from it if it's near, and stare if it isn't.</summary>
        bool Flee(float dt)
        {
            int gun = sim.NearestGun(me);
            if (gun >= 0)
            {
                if (shock < 0f) shock = Roll(0.08f, 0.45f);
                calm = Roll(0.2f, 1.6f);
                if (shock > 0f) { shock = Mathf.Max(0f, shock - dt); if (shock > 0f) return fleeing; }
                var off = me.At - sim.Guests[gun].At;
                if (!fleeing || walking && (goal - me.At).sqrMagnitude < 0.2f)
                {
                    fleeing = true;
                    walking = off.magnitude < 6.5f;
                    if (walking)
                    {
                        goal = Ballroom.Settle(me.At + Ballroom.Heading(Ballroom.YawOf(off) + Roll(-45f, 45f)) * Roll(2.5f, 5f));
                        keep = 0f;
                    }
                }
                return true;
            }
            shock = -1f;
            if (!fleeing) return false;
            calm -= dt;
            if (calm > 0f) return true;
            fleeing = walking = false; stay = Roll(0f, 1.5f); bowIn = 99f;
            return false;
        }

        /// <summary>
        /// Towards the goal the way people at a keyboard do it: a while along one direction, then a while along another, with
        /// a wrong turn or a moment's thought now and then.
        /// </summary>
        Vector2 Steer(float dt)
        {
            var to = goal - me.At;
            if (fleeing && to.sqrMagnitude < 0.2f) { walking = false; return Vector2.zero; }
            stuck = (me.At - stuckAt).sqrMagnitude < 0.0004f ? stuck + dt : 0f;
            stuckAt = me.At;
            keep -= dt;
            bool wrong = way != Vector2.zero && Vector2.Dot(way, to) <= 0f;
            if (keep > 0f && !wrong) return way;
            if (!fleeing && way != Vector2.zero && !wrong && Roll() < 0.07f) { keep = Roll(0.15f, 0.6f); return way = Vector2.zero; }

            var best = Vector2.zero;
            float most = -9f, far = to.magnitude;
            foreach (var w in Ways)
            {
                var dir = w.normalized;
                float along = Vector2.Dot(dir, to) / Mathf.Max(far, 0.01f);
                float score = along + Roll(0f, 0.35f);
                if (along < 0.3f) score -= 1f;
                if (far > 1.2f && !Ballroom.Open(me.At + dir * 0.9f, Rules.Body * 0.8f)) score -= 1.2f;
                if (score > most) { most = score; best = w; }
            }
            keep = Mathf.Min(Roll(0.22f, 1.1f), Mathf.Max(0.06f, Vector2.Dot(best.normalized, to) / Rules.Walk));
            return way = best;
        }
    }
}
