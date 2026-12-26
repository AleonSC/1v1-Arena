using System.Collections.Generic;
using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>
    /// The bot. It knows the ways through the house as lists of things to get to, one after the other, and works out each jump
    /// as it comes: where the next thing will be, whether it can be reached, and what is hot at the moment. skill (0 to 1)
    /// sets how brisk it is, how well it judges an edge, and how brave the way it takes.
    /// </summary>
    public sealed class Brain
    {
        /// <summary>The ways through each part of the house, the steady one first. Solids, grips and rails, by name.</summary>
        public static readonly string[][][] Ways =
        {
            new[]
            {
                new[] { "DeskChair", "Desk", "Drawers", "Block1", "Block2", "Block3", "Dresser", "Toybox", "Sill1" },
                new[] { "Chest", "BeanBag", "Train", "Pouf", "Toybox", "Sill1" },
                new[] { "Bed", "Wardrobe", "Plane", "Teddy", "Toybox", "Sill1" },
            },
            new[]
            {
                new[] { "Bench1", "Drawers2", "Sideboard", "Crate1", "Sill2" },
                new[] { "Bench1", "Box1", "Box2", "Box3", "Sill2" },
                new[] { "Bench1", "Lamp1", "Lamp2", "Sill2" },
            },
            new[] { new[] { "Bench2", "RailL", "Laundry" }, new[] { "Bench2", "RailR", "Laundry" } },
            new[]
            {
                new[] { "Chair2", "Table", "RoundTable", "Stool", "Sill3" },
                new[] { "Chair2", "Table", "Lamp3", "RoundTable", "Stool", "Sill3" },
                new[] { "Sink", "Counter", "Toaster", "Fridge", "Sill3" },
            },
            new[]
            {
                new[] { "TealChair", "Crate2", "Pool", "Ottoman", "Armchair", "GlassTable" },
                new[] { "Lounge", "Pouf2", "Piano", "Shelf", "Chest3", "RedSofa", "GlassTable" },
                new[] { "Lounge", "Roller", "Fan", "Raft1", "GlassTable" },
            },
            new[] { new[] { "Vacuum", "Couch" }, new[] { "Raft2", "Raft3", "Couch" }, new[] { "Chandelier", "Couch" } },
        };

        readonly LavaSim sim;
        readonly House house;
        readonly Kid me, other;
        readonly float skill;
        readonly System.Random random;
        readonly List<string> plan = new List<string>();
        int next;
        string on = "";
        float idle, waited, error, act = 2f, hung;
        bool back, backed;

        /// <summary>ways: which way to take through each part, for tests. Otherwise it makes up its mind.</summary>
        public Brain(LavaSim sim, int who, float skill, int seed, int[] ways = null)
        {
            this.sim = sim; this.skill = Mathf.Clamp01(skill);
            house = sim.House; me = sim.Kids[who]; other = sim.Kids[1 - who];
            random = new System.Random(seed);
            for (int i = 0; i < Ways.Length; i++) plan.AddRange(Ways[i][ways != null ? Mathf.Min(ways[i], Ways[i].Length - 1) : Pick(Ways[i].Length)]);
            Roll();
        }

        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        float Any() => (float)random.NextDouble();
        int Pick(int of) => Mathf.Min(of - 1, (int)(Mathf.Pow(Any(), By(2.2f, 0.75f)) * of));
        void Roll() { idle = Any() * Mathf.Lerp(0.4f, 2.8f, (1f - skill) * (1f - skill * 0.3f)); error = (Any() - 0.35f) * By(0.75f, 0f); waited = 0f; back = backed = false; }

        public Pad Think(float dt)
        {
            var pad = new Pad { Hold = true };
            Vector3 go = Vector3.zero;
            switch (me.Doing)
            {
                case Doing.Ground: go = Walk(dt, ref pad); break;
                case Doing.Air: go = Fly(); pad.Hold = me.Vel.y > 0f; break; // and no bouncing on by accident
                case Doing.Mantle: go = Flat(To(0f) - me.At); break;
                case Doing.Hang: go = Swing(dt, ref pad); break;
                case Doing.Rail: if (on != house.Rails[me.Rail].Name) Arrive(house.Rails[me.Rail].Name); break;
            }
            if (go.sqrMagnitude > 1f) go.Normalize();
            pad.Move = new Vector2(Vector3.Dot(go, Kid.Dir(me.Yaw + 90f)), Vector3.Dot(go, Kid.Dir(me.Yaw)));
            Hands(dt, ref pad);
            return pad;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        string Next => next < plan.Count ? plan[next] : "Couch";
        /// <summary>What it wants to get to next.</summary>
        public string Going => Next;

        /// <summary>Looks up where in the plan it has got to. Somewhere that isn't in it: on from there the way that does have it.</summary>
        void Arrive(string name)
        {
            on = name;
            Roll();
            int at = plan.IndexOf(name);
            if (at >= 0) { next = at + 1; return; }
            foreach (var part in Ways)
                foreach (var way in part)
                {
                    int i = System.Array.IndexOf(way, name);
                    if (i < 0) continue;
                    // Swap this part of the plan for the way it's on.
                    int from = plan.Count, to = -1;
                    foreach (var w in part) foreach (string n in w) { int k = plan.IndexOf(n); if (k >= 0) { from = Mathf.Min(from, k); to = Mathf.Max(to, k); } }
                    if (to < 0) continue;
                    plan.RemoveRange(from, to - from + 1);
                    plan.InsertRange(from, way);
                    next = from + i + 1;
                    return;
                }
        }

        // ---------------------------------------------------------------- where things will be

        Vector3 Then(Solid s, float t)
        {
            switch (s.Way)
            {
                case Way.Wagon: return House.OnTrack(House.CarAlong(s.Index, sim.Time + t), out _) + Vector3.up * 0.33f;
                case Way.Vacuum: return new Vector3(House.VacuumAt(sim.Time + t, out _), s.At.y, s.At.z);
                case Way.Roller: return new Vector3(Mathf.Clamp(s.At.x + s.Vel.x * t, House.RollTo, House.RollFrom), s.At.y, s.At.z);
                default: return s.At;
            }
        }

        /// <summary>The middle of where to come down on it, seen from here, `t` seconds from now.</summary>
        Vector3 Spot(Solid s, float t)
        {
            Vector3 moved = Then(s, t) - s.At;
            return s.Over(me.At - moved, 0.3f) + moved;
        }

        Solid Target(string name, float t)
        {
            if (name != "Train") return house.Named(name);
            Solid best = null;
            float near = float.MaxValue;
            foreach (var w in house.Wagons)
            {
                Vector3 d = Flat(Then(w, t) - me.At);
                float far = d.magnitude + (Then(w, t + 0.5f).z < Then(w, t).z ? 3f : 0f);
                if (far < near) { near = far; best = w; }
            }
            return best;
        }

        Grip Handle(string name, float t)
        {
            Grip best = null;
            float near = float.MaxValue;
            foreach (var g in house.Grips)
            {
                if (g.Name != name || g.By >= 0) continue;
                float far = Flat(Where(g, t) - me.At).magnitude;
                if (far < near) { near = far; best = g; }
            }
            return best;
        }

        Vector3 Where(Grip g, float t) => g.Blade >= 0 ? House.BladeAt(g.Blade, sim.Time + t) : g.At;

        /// <summary>Where the soles want to be next, `t` seconds from now.</summary>
        Vector3 To(float t)
        {
            var g = Handle(Next, t);
            if (g != null) return Where(g, t) - Vector3.up * (Rules.Hang - 0.05f);
            foreach (var r in house.Rails) if (r.Name == Next) return r.A + r.Way * 0.5f;
            var s = Target(Next, t);
            return s != null ? Spot(s, t) : House.Path[House.Path.Length - 1];
        }

        /// <summary>Seconds until the soles are at height y again on the way down, from here at this speed up. Less than 0: never that high.</summary>
        static float Lands(float from, float up, float y)
        {
            float q = up * up - 2f * Rules.Gravity * (y - from);
            return q < 0f ? -1f : (up + Mathf.Sqrt(q)) / Rules.Gravity;
        }

        // ---------------------------------------------------------------- on something

        Vector3 Walk(float dt, ref Pad pad)
        {
            Solid g = me.Ground;
            string here = g == null ? "" : g.Name;
            if (here != on && here != "") Arrive(here);
            waited += dt;

            // How long the next jump takes, and so where to jump to.
            float up = Mathf.Max(Rules.Jump, g != null ? g.Bounce : 0f), t = 0.6f;
            Vector3 to = To(t);
            for (int i = 0; i < 3; i++) { float l = Lands(me.At.y, up, to.y); t = l > 0f ? l : 0.62f; to = To(t); }
            Vector3 d = Flat(to - me.At);
            float far = d.magnitude;
            if (far < 0.05f) return Vector3.zero;
            Vector3 way = d / far;
            float pace = By(0.7f, 1f);

            if (g == null)
            {
                pad.Jump = far < 1.25f + error && to.y > me.At.y + 0.2f;
                return way * pace;
            }
            if (here == "Piano" && Next == "Shelf" && !house.Fallen) return house.Toppled > 0f ? Vector3.zero : new Vector3(-1f, 0f, Mathf.Clamp((house.Shelf.Home.z - me.At.z) * 2f, -0.4f, 0.4f));

            float speed = Vector3.Dot(Flat(me.Vel - g.VelAt(me.At)), way), room = Room(g, way);
            // Things that carry it there by themselves.
            if (g == house.Roller) { bool there = me.At.x < House.RollTo + 0.9f || me.At.x < 3f && Mathf.Abs(g.Vel.x) < 0.3f; if (!there) return new Vector3(-1f, 0f, 0f); }
            bool rides = g.Way == Way.Wagon || g.Way == Way.Vacuum || g == house.Roller;
            if (rides)
            {
                pad.Jump = Reaches(far, t, 3f + Mathf.Max(0f, Vector3.Dot(g.Vel, way))) && Clear(to, t) && room < 0.75f;
                return Reaches(far, t, 3.6f) ? way : (Flat(g.At - me.At) * 3f + Flat(way) * 0.35f);
            }

            // Next door: just walk.
            bool level = to.y - me.At.y < 0.25f && to.y - me.At.y > -0.45f && far - room < 0.62f;
            float hurry = g.Way == Way.Float || g.Way == Way.Cushion || g.Way == Way.Burner ? 0f : idle;
            if (waited < hurry) return Vector3.zero;
            if (level && Clear(to, 0.2f)) return way * pace;

            // Off from whatever part of it is nearest to where it's going.
            Vector3 exit = g.Over(to, 0.14f), run = Flat(exit - me.At);
            float gap = Flat(to - exit).magnitude, left = run.magnitude;
            bool can = Reaches(gap, t, Rules.Run * me.Hurry * 0.95f), clear = Clear(to, t);
            if (!clear || !can)
            {
                // Not yet: somewhere near the edge, ready to go.
                if (waited > 6f) { pad.Jump = left < 0.2f; return left > 0.2f ? run : way; }
                float hold = Mathf.Min(0.5f, Mathf.Min(g.Half.x, g.Half.z));
                return left > hold + 0.12f ? run * 0.8f : left < hold - 0.12f ? way * -0.45f : Vector3.zero;
            }
            float need = Mathf.Min(Rules.Run, gap / t);
            pace = Mathf.Max(pace, Mathf.Min(1f, need * 1.15f / Rules.Run)); // a long one needs all it has
            Vector3 off = left > 0.3f ? run / left : way;
            if (left < 0.1f + Mathf.Clamp(error, -0.05f, Mathf.Clamp(Rules.Run * 0.92f * t - gap, 0f, 0.35f)) || room < 0.08f && left < 0.4f)
            {
                // Too slow for it: a step back first.
                if (speed < need - 2.6f && Room(g, way * -1f) > 0.45f && !backed) back = backed = true;
                if (!back) pad.Jump = true;
            }
            if (back) { if (Room(g, way * -1f) < 0.2f || left > 0.85f) back = false; else return way * -1f; }
            // Close by and higher up: from right in front of it.
            if (to.y > me.At.y + 0.25f && far < 1f) pad.Jump = true;
            return off * pace;
        }

        static bool Reaches(float far, float t, float speed) => far < speed * t + 0.1f;

        /// <summary>How far it is to the edge of what it stands on, that way.</summary>
        float Room(Solid g, Vector3 way)
        {
            for (float s = 0f; s < 3f; s += 0.06f)
            {
                Vector3 p = me.At + way * s;
                if (Flat(g.Over(p, 0f) - p).sqrMagnitude > 0.0001f && !Beside(g, p)) return s;
            }
            return 3f;
        }

        /// <summary>Another part of the same thing carries on there (a sofa's cushions, the piano).</summary>
        bool Beside(Solid g, Vector3 p)
        {
            foreach (var s in house.Solids) if (s != g && s.Name == g.Name && !s.Off && Mathf.Abs(s.Top - me.At.y) < 0.3f && Flat(s.Over(p, 0f) - p).sqrMagnitude < 0.0001f) return true;
            return false;
        }

        /// <summary>Whether nothing's in the way for the time it takes: spouts, burners, somebody on that lamp.</summary>
        bool Clear(Vector3 to, float t)
        {
            float late = By(0.35f, 0.08f) * Mathf.Max(0f, error * 4f);
            foreach (var g in house.Geysers)
            {
                Vector3 a = Flat(me.At), b = Flat(to), d = b - a;
                float k = Mathf.Clamp01(Vector3.Dot(Flat(g.At) - a, d) / Mathf.Max(0.01f, d.sqrMagnitude));
                if ((a + d * k - Flat(g.At)).magnitude > 0.9f || Mathf.Abs(g.At.y - me.At.y) > 3f) continue;
                for (float s = 0f; s < t + 0.35f; s += 0.08f) if (g.State(sim.Time + s + late) >= 1f) return false;
            }
            var next = house.Named(Next);
            if (next != null && next.Way == Way.Burner)
                for (float s = t * 0.5f; s < t + 0.45f; s += 0.06f) if (House.Burning(next.Index, sim.Time + s) >= 2f) return false;
            foreach (var g in house.Grips) if (g.Name == Next && g.Blade < 0 && g.By >= 0) return false;
            return true;
        }

        // ---------------------------------------------------------------- off the ground

        Vector3 Fly()
        {
            if (me.Ground != null && me.Ground.Name != on) Arrive(me.Ground.Name); // bounced off it
            Vector3 to = To(0f);
            float t = 0.3f;
            for (int i = 0; i < 3; i++) { float l = Lands(me.At.y, me.Vel.y, to.y); t = Mathf.Max(0.08f, l > 0f ? l : 0.25f); to = To(t); }
            Vector3 need = Flat(to - me.At) / t;
            Vector3 v = Flat(me.Vel);
            // What the air lets it change until then.
            return (need + (need - v) * 0.5f) / Rules.Run;
        }

        Vector3 Swing(float dt, ref Pad pad)
        {
            var g = me.Grip;
            if (on != g.Name) { Arrive(g.Name); hung = 0f; }
            hung += dt;
            Vector3 way = Flat(To(0.7f) - me.At);
            float far = way.magnitude;
            way = far > 0.01f ? way / far : Vector3.forward;
            Vector3 v = Flat(g.Vel) * 1.12f + way * (g.Blade >= 0 ? 2.8f : 1.9f);
            float t = Lands(me.At.y, Mathf.Max(0f, g.Vel.y) * 0.5f + 4.9f, To(0.7f).y), along = Vector3.Dot(v, way);
            bool good = t > 0f && far < along * t + 0.5f * 6f * t * t * 0.4f && along > 1.5f && (v - way * along).magnitude < 2.4f;
            pad.Jump = me.DoingFor > By(0.35f, 0.15f) && (good || hung > 7f);
            // With the swing, not against it.
            Vector3 swing = Flat(g.Vel);
            float with = Vector3.Dot(swing, way);
            return pad.Jump || g.Blade >= 0 ? way : with > 0.05f ? way : with < -0.05f ? way * -1f : way;
        }

        // ---------------------------------------------------------------- the other one

        void Hands(float dt, ref Pad pad)
        {
            act -= dt;
            if (act > 0f || !me.Free_ || other.Ghost > 0f || other.Doing == Doing.Burn || other.Doing == Doing.Safe) return;
            Vector3 d = Flat(other.At - me.At);
            float far = d.magnitude;
            if (me.Holds < 0)
            {
                if (far > 1.15f || Mathf.Abs(other.At.y - me.At.y) > 0.9f) return;
                pad.Act = true; act = By(2.5f, 0.9f);
                return;
            }
            if (far > 11f || far < 0.3f) return;
            // A look round first: it throws where it looks.
            float turn = Mathf.DeltaAngle(me.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(turn) > 100f && far > 3f) return;
            pad.Look.x = Mathf.Clamp(turn, -300f * dt, 300f * dt);
            if (!LavaSim.Aims(me.At, me.Yaw, other.At, true)) return;
            pad.Act = true; act = By(5f, 1.6f);
        }
    }
}
