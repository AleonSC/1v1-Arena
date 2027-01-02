using System.Collections.Generic;
using UnityEngine;

namespace Rainbow.Sim
{
    /// <summary>
    /// The bot. It knows the course by heart: what comes next is a list, and each kind of obstacle has its own way of being
    /// crossed. skill (0 to 1) sets how fast it goes, how often it remembers to hold the sack tight, and how well it times things.
    /// </summary>
    public sealed class Brain
    {
        readonly RainbowSim sim;
        readonly Runner me;
        readonly float skill;
        readonly System.Random random;
        /// <summary>What there is to stand on, in order, and the same course again, to look ahead in.</summary>
        readonly List<Solid> way = new List<Solid>(), hammers = new List<Solid>(), acorns = new List<Solid>(), puffs = new List<Solid>(), seats = new List<Solid>();
        readonly Course ahead = new Course();

        int on;               // which of `way` it stood on last
        Solid aim;            // what it is jumping to
        float hug, picking, looked, jitter, sloppy;
        bool hugNext, wary;

        public Brain(RainbowSim sim, int who, float skill, int seed)
        {
            this.sim = sim; this.skill = Mathf.Clamp01(skill);
            me = sim.Runners[who];
            random = new System.Random(seed);
            foreach (var s in me.Course.Solids)
                switch (s.Name)
                {
                    case "Hammer": hammers.Add(s); break;
                    case "Acorn": acorns.Add(s); break;
                    case "Puff": puffs.Add(s); break;
                    case "Seat": seats.Add(s); break;
                    default: way.Add(s); break;
                }
            Roll();
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Any() => (float)random.NextDouble();
        void Roll() { hugNext = Any() < By(0.2f, 0.95f); jitter = (Any() - 0.5f) * By(0.7f, 0.15f); sloppy = Any() * By(0.45f, 0f); }

        /// <summary>The same thing in the course used for looking ahead, as it will be in a while.</summary>
        Solid Later(Solid s, float seconds)
        {
            var twin = ahead.Solids[me.Course.Solids.IndexOf(s)];
            twin.Lean = s.Lean;
            twin.Place(sim.Time + seconds);
            return twin;
        }

        static Vector2 Go(float x, float z)
        {
            var v = new Vector2(x, z);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        public Pad Think(float dt)
        {
            hug = Mathf.Max(0f, hug - dt); looked += dt;
            wary |= me.Stunned > 0f; // once bitten
            Pad pad;
            switch (me.Doing)
            {
                case Doing.Ground: pad = Walk(dt); break;
                case Doing.Air: pad = Fly(); break;
                case Doing.Climb: pad = Climb(); break;
                default: pad = default; break;
            }
            // Turn the way it wants to go into what a stick would say with the view where it is.
            float a = -me.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            if (me.Doing != Doing.Climb) pad.Move = new Vector2(pad.Move.x * c + pad.Move.y * s, pad.Move.y * c - pad.Move.x * s);
            pad.Hug |= hug > 0f;
            if (pad.Jump && me.Hug > 0.4f && me.Doing == Doing.Ground) { pad.Jump = false; hug = 0f; pad.Hug = false; }
            // A look across now and then.
            if (looked > 9f + 5f * jitter) looked = 0f;
            pad.Glance = looked < 1.1f && me.Doing == Doing.Climb;
            return pad;
        }

        // ---------------------------------------------------------------- on the ground

        Pad Walk(float dt)
        {
            var g = me.Ground;
            if (g == null) return new Pad { Move = Vector2.up };
            int now = way.IndexOf(g);
            if (now >= 0 && now != on) { on = now; picking = 0f; Roll(); }
            if (me.Hug > 0.5f && hug > 0f) return new Pad { Move = Go(0f, 0.6f), Hug = true };

            float z = me.At.z, x = me.At.x, pace = By(0.8f, 1f);
            if (Pick(g, dt, out Pad back)) return back;
            if (g.Name == "Seat") return Ride(g);
            if (g.Name == "Bow") return Bow(z, x);
            if (g.Name == "End") { float far = me.Course.Pot.z - z; return new Pad { Move = Go(-x * 0.5f, far > 6f ? pace : 0.6f) }; }
            if (g.Name == "Cloud") return new Pad { Move = Go(-x * 0.5f, By(0.8f, 0.65f)) }; // the sack has only just come off the back
            if (g.Name == "Log")
            {
                // Lean against the way it rolls.
                float roll = Later(g, 0.15f).Spin.z * g.Half.x, to = Mathf.Clamp(-x * By(1.4f, 2.6f) + roll * By(0.15f, 0.22f) - me.Vel.x * 0.2f, -0.9f, 0.9f);
                bool end = z > g.At.z + g.Half.z - 0.3f;
                return new Pad { Move = Go(to, pace), Jump = end };
            }
            if (g.Name == "Bridge") return Hammers(z, x, pace);
            if (g.Name == "Seesaw") return Tip(g, z, x, pace);
            if (g.Name == "Ridge")
            {
                float gust = Course.Wind(sim.Time + 0.1f);
                return new Pad { Move = Go(-x * By(1.2f, 2.4f) - gust * By(0.22f, 0.36f), pace * (Mathf.Abs(x) > 0.45f ? 0.5f : 1f)) };
            }
            if (g.Name == "Cliff" && z > g.At.z) return Board(g, z, x);

            // Straight on, and over the edge to whatever is next.
            var next = on + 1 < way.Count ? way[on + 1] : null;
            foreach (var c in me.Course.Climbs)
                if (c.Z > z && c.Z - z < g.Half.z * 2f + 1f && c.Bottom < me.At.y + 0.5f)
                    return new Pad { Move = Go(((c.Name == "Ivy" ? 1.6f : 0f) + jitter * 0.4f - x) * 0.9f, c.Z - z > 1.2f ? pace : 0.6f) };
            if (next == null) return new Pad { Move = Vector2.up * pace };
            float edge = g.At.z + g.Half.z, gap = next.From + 0.6f - edge;
            var goal = Later(next, 0.6f);
            float side = Mathf.Clamp(goal.At.x + jitter * 0.4f, -g.Half.x + 0.4f, g.Half.x - 0.4f);
            var go = Go((side - x) * 1.1f, pace);
            float near = goal.At.z - goal.Half.z;
            bool leap = z > edge - 0.32f - 0.25f * sloppy && (near - edge > 0.35f || goal.At.y + goal.Half.y > me.At.y + 0.25f);
            if (leap) aim = next;
            return new Pad { Move = go, Jump = leap };
        }

        /// <summary>Goes back for coins that lie about, if it isn't far.</summary>
        bool Pick(Solid g, float dt, out Pad pad)
        {
            pad = default;
            if (g.Way != Way.Still || g.Grip < 0.5f || picking > By(2.5f, 4f) || sim.First >= 0 || g.Name == "Bridge" || g.Name == "Ridge") return false;
            int best = -1; float near = 3.2f;
            var sack = me.Sack;
            for (int i = 0; i < sack.X.Length; i++)
            {
                if (sack.State[i] != Sack.Is.Lying) continue;
                Vector3 d = sack.X[i] - me.At;
                if (Mathf.Abs(d.y) > 0.6f || Mathf.Abs(sack.X[i].z - g.At.z) > g.Half.z - 0.3f || Mathf.Abs(sack.X[i].x) > g.Half.x - 0.3f) continue;
                d.y = 0f;
                if (d.magnitude < near) { near = d.magnitude; best = i; }
            }
            if (best < 0) return false;
            picking += dt;
            Vector3 to = sack.X[best] - me.At;
            pad.Move = Go(to.x, to.z) * 0.6f;
            if (pad.Move.sqrMagnitude < 0.09f) pad.Move = pad.Move.normalized * 0.3f;
            return true;
        }

        Pad Hammers(float z, float x, float pace)
        {
            foreach (var h in hammers)
            {
                float to = h.Home.z - z;
                if (to < -0.2f) continue;
                if (to > 2.6f) break;
                // Is it out of the way for as long as it takes to get past?
                float speed = Mathf.Max(2.5f, me.Vel.z), t0 = Mathf.Max(0f, (to - 1.25f) / speed), t1 = (to + 1.25f) / (Rules.Run * 0.85f);
                bool clear = true;
                for (float t = t0; t <= t1 + By(-0.1f, 0.05f); t += 0.05f)
                {
                    var l = Later(h, t + jitter * 0.2f);
                    if (Mathf.Abs(l.At.x - x) < 1.35f && l.At.y < 3.6f) { clear = false; break; }
                }
                if (clear || to < 1.1f) break;
                return new Pad { Move = Go(-x * 0.5f, Mathf.Clamp((to - 1.75f) * 0.8f, -0.4f, 0.8f)) };
            }
            return new Pad { Move = Go(-x * 0.6f, pace) };
        }

        Pad Tip(Solid g, float z, float x, float pace)
        {
            float past = z - g.Home.z, edge = g.Half.z * Mathf.Cos(g.Lean);
            if (past > edge - 0.4f) { aim = way[on + 1]; return new Pad { Move = Go(-x, pace), Jump = true }; }
            // Gently over the middle: it comes down as softly as whoever stands on it lets it.
            if (past > -0.3f && g.Lean < 0.2f && skill > 0.3f) return new Pad { Move = Go(-x * 0.8f, past < 0.7f ? 0.45f : past < 1.1f ? 0.1f : -0.1f) };
            return new Pad { Move = Go(-x * 0.8f, Mathf.Min(pace * 0.8f, 0.72f)) };
        }

        // ---------------------------------------------------------------- the wheel

        Pad Board(Solid g, float z, float x)
        {
            float edge = g.At.z + g.Half.z;
            if (z > edge - 1f)
                foreach (var s in seats)
                {
                    var l = Later(s, 0.62f);
                    if (l.At.z > 91f || l.Vel.y < 0f) continue;
                    if (l.At.y > 9.5f && l.At.y < 10.2f && z > edge - 0.75f) { aim = s; return new Pad { Move = Go(-x, 1f), Jump = true }; }
                }
            return new Pad { Move = Go(-x * 0.6f, Mathf.Clamp((edge - 0.42f - z) * 0.9f, -0.5f, 0.9f)) };
        }

        Pad Ride(Solid s)
        {
            bool over = s.At.z > 95.2f && s.Vel.y < 0f;
            if (over && me.At.y < 15.6f)
            {
                aim = way.Find(w => w.Name == "Islet" && w.At.z > 98f);
                return new Pad { Move = Vector2.up, Jump = me.At.z > s.At.z + s.Half.z - 0.45f };
            }
            float ahead = over ? 0.5f : 0f;
            float want = (s.At.z + ahead - me.At.z) * 1.2f, go = (me.Vel.z - s.Vel.z) / Rules.Run;
            if (want * go < 0f && Mathf.Abs(go) > 0.15f) want = 0f; // stop first, then turn
            return new Pad { Move = Go(-me.At.x * 0.5f, Mathf.Clamp(want, -0.6f, 0.6f)) };
        }

        // ---------------------------------------------------------------- down the rainbow

        Pad Bow(float z, float x)
        {
            float to = Mathf.Clamp(x, -1.2f, 1.2f) * 0.6f;
            foreach (var p in puffs)
            {
                float far = p.Home.z - z;
                if (far < -0.8f || far > 11f) continue;
                to = p.Home.x + (p.Home.x > 0f ? -1f : 1f) * By(1.25f, 1.7f);
                break;
            }
            float left = me.Course.BowTo - z;
            bool slow = left < By(7f, 13f) && me.Vel.magnitude > 4f;
            // Holding tight brakes as well, and keeps the gold in.
            return new Pad { Move = new Vector2(Mathf.Clamp((to - x) * 1.4f, -1f, 1f), !me.Sliding ? 0.8f : slow && !hugNext ? -1f : 0f), Hug = slow && hugNext && me.Sliding };
        }

        // ---------------------------------------------------------------- in the air

        Pad Fly()
        {
            // The nearest thing ahead to come down on, unless it knows already.
            var g = me.Ground;
            Solid to = aim;
            if (g != null && g.Name != "Seat" && (to == null || to.Home.z < me.At.z - 2f))
            {
                to = null;
                foreach (var s in way) if (s.At.y + s.Half.y < me.At.y + 1.5f && s.To - 0.6f > me.At.z + 0.4f && (to == null || s.From < to.From)) to = s;
            }
            // Off a mushroom: on to the one after it.
            if (g != null && g.Bounce > 0f && way.IndexOf(g) + 1 < way.Count) to = way[way.IndexOf(g) + 1];
            foreach (var s in way) if (s.Bounce > 0f && s.At.z < me.At.z + 1.6f && s.At.z > me.At.z - 2.4f && me.Vel.y > 6f && way.IndexOf(s) + 1 < way.Count) aim = to = way[way.IndexOf(s) + 1]; // and stays with it on the way down
            if (to == null) return new Pad { Move = Vector2.up };

            float fall = 0f;
            Vector3 spot = to.At;
            for (int i = 0; i < 3; i++)
            {
                float h = me.At.y - Top(to) + to.At.y - spot.y, v = me.Vel.y;
                fall = (v + Mathf.Sqrt(Mathf.Max(0f, v * v + 2f * Rules.Gravity * h))) / Rules.Gravity;
                spot = Later(to, fall).At;
            }
            float inset = Mathf.Min(0.8f, Half(to));
            // On to the near part of something long, on to the middle of something short.
            float z = Mathf.Max(spot.z - Half(to) + inset, Mathf.Min(me.At.z + me.Vel.z * fall, spot.z + Half(to) - inset));
            if (to.Bounce > 0f) z = Mathf.Max(z, spot.z);
            fall = Mathf.Max(fall, 0.1f);
            var want = new Vector2(Mathf.Clamp(me.At.x, spot.x - 0.3f, spot.x + 0.3f) - me.At.x, z - me.At.z) / fall / Rules.Run;
            bool soon = me.Vel.y < -3.5f && fall < 0.17f && hugNext;
            if (soon) hug = 0.22f;
            return new Pad { Move = want.sqrMagnitude > 1f ? want.normalized : want, Hug = soon };
        }

        static float Top(Solid s) => s.Shape == Shape.Drum && s.Bounce <= 0f ? s.At.y + s.Half.x : s.At.y + (s.Shape == Shape.Drum ? s.Half.z : s.Half.y);
        static float Half(Solid s) => s.Shape == Shape.Drum && s.Bounce > 0f ? s.Half.x : s.Half.z;

        // ---------------------------------------------------------------- up a wall

        Pad Climb()
        {
            float x = me.At.x, y = me.At.y + 0.7f; // where the hands are
            var c = me.Course.Climbs.Find(w => Mathf.Abs(w.Z - me.At.z) < 1.5f);
            if (c == null) return new Pad { Move = Vector2.up };
            // An acorn on its way down: hold on tight, or stay out from under it.
            foreach (var a in acorns)
            {
                if (!a.There || Mathf.Abs(a.At.x - x) > 0.95f) continue;
                float over = a.At.y - me.At.y;
                if (over > 0.4f && over < (hugNext || wary ? 3.4f : 1.2f + sloppy)) return new Pad { Hug = true };
            }
            float to = c.SwayAt(me.At.y, sim.Time) + jitter * 0.3f;
            bool stay = false;
            foreach (var b in c.Bare)
            {
                if (y > b.yMax + 0.05f) continue;
                to = b.x < c.Left ? Mathf.Max(b.xMax + 0.45f, c.Left) : b.x - 0.45f; // round the end where there is ivy
                stay = y > b.y - 0.35f && Mathf.Abs(to - x) > 0.4f;
                break;
            }
            return new Pad { Move = new Vector2(Mathf.Clamp((to - x) * 1.6f, -1f, 1f), stay ? 0f : By(0.8f, 1f)) };
        }
    }
}
