using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>A driver for playing alone. It gets the same pedals as a player, and knows no more than one in its place would.</summary>
    public abstract class Brain
    {
        protected readonly ChaseSim Sim;
        protected readonly Car Me, Them;
        protected readonly Route Route = new Route();
        protected readonly System.Random Dice;
        /// <summary>0 to 1.</summary>
        protected readonly float Skill;
        protected float Near; // to the other car
        protected Vector2 Goal;
        protected int Dot = -1;
        /// <summary>Straight at Goal instead of along the streets.</summary>
        protected bool Direct;
        protected bool Stop, Hurry;
        float replan, stuck, back, backSteer, wobble, wobbling, press, side;
        int pressing;
        Pedals last;
        float hold;

        protected Brain(ChaseSim sim, int who, float skill, int seed) { Sim = sim; Me = sim.Cars[who]; Them = sim.Cars[1 - who]; Skill = Mathf.Clamp01(skill); Dice = new System.Random(seed); }

        protected float Any => (float)Dice.NextDouble();
        /// <summary>What to go for. A few times a second.</summary>
        protected abstract void Plan();
        /// <summary>Which gadget to use now, or -1. straight: how clear the road ahead is, in metres.</summary>
        protected abstract int Gadget(float straight);
        protected abstract bool Dread(Vector2 at, out float radius);

        public Pedals Think(float dt)
        {
            if (!Me.Working) return default;
            // It looks again every so often, not all the time.
            hold -= dt; replan -= dt; back -= dt; press -= dt;
            stuck = Me.Speed < 1.6f && !Stop && !Me.Flying ? stuck + dt : 0f;
            Near = (Me.At - Them.At).magnitude;
            if (stuck > 0.7f) { back = 0.7f + 0.5f * Any; stuck = 0f; backSteer = Any < 0.5f ? -1f : 1f; replan = 0f; }
            if (replan <= 0f) { replan = Mathf.Lerp(0.7f, 0.28f, Skill); Plan(); }
            if (back > 0f) return new Pedals { Brake = 1f, Steer = backSteer };
            if (hold > 0f) { last.Use = press > 0f ? pressing : 0; return last; }
            hold = Mathf.Lerp(0.16f, 0.034f, Skill);

            var p = Drive(out float straight);
            if (press <= -0.25f)
            {
                int g = Gadget(straight);
                if (g >= 0) { pressing = 1 << g; press = 0.15f; } else pressing = 0;
            }
            p.Use = press > 0f ? pressing : 0;
            return last = p;
        }

        Pedals Drive(out float straight)
        {
            var p = new Pedals();
            float speed = Me.Speed, look = 9f + speed * 0.62f, limit = 100f;
            Vector2 aim = Goal;
            if (!Direct)
            {
                // Along the way as far as it can see, cutting the corners it can.
                Vector2 at = Me.At;
                float gone = 0f;
                var way = Route.Way;
                int first = way.Count - 1;
                // Past the first dot already?
                while (first > 0 && Vector2.Dot(Streets.Dots[way[first]] - Me.At, Streets.Dots[way[first - 1]] - Streets.Dots[way[first]]) < 0f && City.Clear(Me.At, Streets.Dots[way[first - 1]], 1.2f)) first--;
                bool seen = true;
                for (int i = first; i >= -1; i--)
                {
                    Vector2 to = i >= 0 ? Streets.Dots[way[i]] : Goal;
                    if (i == -1 && way.Count > 0 && !City.Clear(at, to, 0.8f)) break;
                    float far = (to - at).magnitude;
                    if (seen)
                        for (float s = 0f; s <= far + 0.1f && gone + s <= look; s += 4f)
                        {
                            Vector2 q = far > 0.1f ? at + (to - at) * Mathf.Min(1f, s / far) : to;
                            if (City.Clear(Me.At, q, 1.25f)) aim = q; else { seen = gone + s < 4f; break; }
                        }
                    gone += far;
                    if (gone > 90f) break;
                    Vector2 next = i > 0 ? Streets.Dots[way[i - 1]] : i == 0 ? Goal : to, d = to - at, e = next - to;
                    if (d.sqrMagnitude > 1f && e.sqrMagnitude > 9f)
                    {
                        float turn = Vector2.Angle(d, e);
                        if (turn > 24f)
                        {
                            float corner = Mathf.Lerp(34f, 17.5f, Mathf.InverseLerp(24f, 90f, turn)) * Mathf.Lerp(0.7f, 1.03f, Skill);
                            if (turn > 110f) corner = 10f;
                            limit = Mathf.Min(limit, Mathf.Sqrt(corner * corner + 2f * 19f * Mathf.Max(0f, gone - 9f)));
                        }
                    }
                    at = to;
                }
            }
            if (Stop) limit = Mathf.Min(limit, Mathf.Sqrt(2f * 17f * Mathf.Max(0f, (Goal - Me.At).magnitude - 3.5f)));

            // Of a fan of ways to go, the one with the most room that's still about right.
            Vector2 want = aim - Me.At;
            float goal = Mathf.Atan2(want.x, want.y), best = float.MinValue, pick = goal;
            straight = 0f;
            for (int i = -4; i <= 4; i++)
            {
                float a = goal + i * 0.13f, room = Room(a, look + 6f);
                float score = -Mathf.Abs(i) * 0.09f - Mathf.Abs(i * 0.13f - side) * 0.12f + 1.7f * Mathf.Min(1f, room / Mathf.Min(look, Mathf.Max(6f, want.magnitude)));
                if (score > best) { best = score; pick = a; side = i * 0.13f; straight = room; }
            }
            if ((wobbling -= dt60) <= 0f) { wobbling = 0.4f + Any; wobble = (Any - 0.5f) * (1f - Skill) * 0.34f; }
            float bend = Car.Wrap(Car.Wrap(pick - Me.Yaw) + wobble);
            p.Steer = Mathf.Clamp(bend * 2.6f - Me.Turning * 0.16f, -1f, 1f);
            float off = Mathf.Abs(bend);
            if (straight < look * 0.8f) limit = Mathf.Min(limit, 8f + straight * 1.1f);
            if (off > 0.5f) limit = Mathf.Min(limit, Mathf.Lerp(24f, 11f, (off - 0.5f) / 1f));
            float now = Me.Forward;
            p.Gas = now < limit ? Mathf.Lerp(0.72f, 1f, Skill) : 0f;
            p.Brake = now > limit + 2f ? Mathf.Clamp01((now - limit) * 0.2f) : 0f;
            p.Drift = off > 0.55f && speed > 13f && off < 2f && Skill > 0.25f;
            if (off > 1.9f && speed < 9f && Room(Me.Yaw + Mathf.PI, 8f) > 6f) { p.Gas = 0f; p.Brake = 1f; p.Steer = -p.Steer; } // backing round
            p.Nitro = Hurry && Skill > 0.2f && off < 0.16f && straight > 24f && limit > 45f && Me.Nitro > 0.15f;
            if (Stop && (Goal - Me.At).magnitude < 5f) { p.Gas = 0f; p.Brake = now > 1f ? 1f : 0f; p.Nitro = false; }
            return p;
        }

        const float dt60 = 1f / 20f;

        /// <summary>How far it can go that way before something stops it.</summary>
        float Room(float yaw, float far)
        {
            Vector2 way = Car.Nose(yaw), to = Me.At + way * far;
            float room = far;
            for (int n = 0; n < City.Solids.Length; n++)
            {
                ref var s = ref City.Solids[n];
                float dx = s.Mid.x - Me.At.x, dy = s.Mid.y - Me.At.y;
                if (dx > s.Half.x + far || -dx > s.Half.x + far || dy > s.Half.y + far || -dy > s.Half.y + far || !City.Crosses(s, Me.At, to, 1.25f)) continue;
                // Halve the way until it fits.
                float a = 0f, b = room;
                for (int i = 0; i < 5; i++) { float m = (a + b) / 2f; if (City.Crosses(s, Me.At, Me.At + way * m, 1.25f)) b = m; else a = m; }
                room = Mathf.Min(room, a);
            }
            foreach (var p in City.Posts) Around(p.At, p.Radius + 1.4f, way, ref room);
            for (int i = 2; i < Sim.All.Length; i++) { var c = Sim.All[i]; Vector2 v = c.Going * Mathf.Min(1f, (c.At - Me.At).magnitude / Mathf.Max(12f, Me.Speed)); Around(c.At + v, 2.5f, way, ref room); }
            if (Sim.Block >= 0)
                for (int k = 0; k < 2; k++) { ChaseSim.BlockCar(Sim.Block, k, out Vector2 at, out _); Around(at, 3.1f, way, ref room); }
            if (!Sim.Open) foreach (var e in City.Exits) if (City.Crosses(e.Gate, Me.At, Me.At + way * room, 1f)) room = Mathf.Min(room, (e.Gate.Mid - Me.At).magnitude - 2f);
            foreach (var s in Sim.Spikes) if (s.Left > 0f && Dread(s.At, out float r)) { Vector2 across = Car.Right(s.Yaw); for (int k = -1; k <= 1; k++) Around(s.At + across * (k * 3f), r, way, ref room); }
            foreach (var o in Sim.Oil) if (o.Left > 0f && Dread(o.At, out float r)) Around(o.At, r, way, ref room);
            return Mathf.Max(0f, room);
        }

        void Around(Vector2 at, float radius, Vector2 way, ref float room)
        {
            Vector2 d = at - Me.At;
            float along = d.x * way.x + d.y * way.y;
            if (along < 0f || along > room + radius) return;
            float off = d.sqrMagnitude - along * along;
            if (off < radius * radius) room = Mathf.Min(room, Mathf.Max(0f, along - Mathf.Sqrt(radius * radius - off)));
        }

        /// <summary>By way of the streets, to a dot, and from there straight to a spot.</summary>
        protected void Go(int dot, Vector2 spot, bool jumps = true)
        {
            Route.Measure(Me.At, Me.Speed > 4f ? Me.Going.normalized : Vector2.zero, jumps);
            Dot = dot; Goal = spot; Direct = false;
            if (!Route.To(dot)) Direct = true;
        }
    }

    /// <summary>Bags first, then out, and keep away from the police.</summary>
    public sealed class RobberBrain : Brain
    {
        int target = -1;
        float shy;

        public RobberBrain(ChaseSim sim, float skill, int seed) : base(sim, Rules.Robber, skill, seed) { }

        protected override bool Dread(Vector2 at, out float radius) { radius = 1.9f; return Skill > 0.3f && (at - Me.At).sqrMagnitude < 1600f; }

        protected override void Plan()
        {
            shy = Mathf.Max(0f, shy - 0.4f);
            Vector2 cop = Them.At + Them.Going * 0.9f;
            for (int i = 0; i < Route.Fear.Length; i++)
            {
                float d = Mathf.Min((Streets.Dots[i] - cop).magnitude, (Streets.Dots[i] - Them.At).magnitude);
                Route.Fear[i] = Them.Working ? Mathf.Max(0f, 46f - d) * 1.6f : 0f;
                if (Sim.Block >= 0 && !Sim.BlockBroken && (Streets.Dots[i] - Streets.Blocks[Sim.Block].At).magnitude < 20f) Route.Fear[i] += 45f;
            }
            Route.Measure(Me.At, Me.Speed > 4f ? Me.Going.normalized : Vector2.zero, true);

            bool close = Near < 26f && Them.Working && Sim.Time > Rules.HeadStart;
            float least = float.MaxValue;
            int best = -1;
            if (!Sim.Open)
            {
                for (int i = 0; i < City.Sites.Length; i++)
                {
                    if (Sim.Emptied[i]) continue;
                    float cost = Route.Cost[Streets.SiteDots[i]] - (i == target ? 26f : 0f);
                    float theirs = (City.Sites[i].At - Them.At).magnitude;
                    cost += Mathf.Max(0f, 70f - theirs) * 0.9f;
                    // With the police on its bumper it's no good stopping.
                    if (close && Route.Cost[Streets.SiteDots[i]] < 60f) cost += 130f;
                    if (cost < least) { least = cost; best = i; }
                }
                target = best;
                Vector2 at = City.Sites[best].At;
                Stop = (at - Me.At).magnitude < 34f && !(Near < 11f && Sim.Loaded < 0.55f && Me.Speed > 7f);
                Go(Streets.SiteDots[best], at);
            }
            else
            {
                Stop = false;
                for (int i = 0; i < City.Exits.Length; i++)
                {
                    float cost = Route.Cost[Streets.ExitDots[i]] - (i == target ? 30f : 0f);
                    if (cost < least) { least = cost; best = i; }
                }
                target = best;
                Go(Streets.ExitDots[best], City.Exits[best].At + City.Exits[best].Way * 20f);
            }
            Hurry = Near < 60f && Sim.Disguise <= 0f || Sim.Open;
        }

        protected override int Gadget(float straight)
        {
            if (Any > 0.12f + 0.3f * Skill) return -1;
            Vector2 d = Them.At - Me.At;
            float behind = Vector2.Dot(d, -Me.Ahead), across = Mathf.Abs(Vector2.Dot(d, Car.Right(Me.Yaw)));
            bool chased = behind > 4f && Them.Working && Me.Speed > 9f && Vector2.Dot(Them.Going, Me.Going) > 0f;
            if (Sim.Rest[Rules.Robber, 0] <= 0f && chased && behind < 24f && across < 4f) return 0;
            if (Sim.Rest[Rules.Robber, 1] <= 0f && chased && behind < 40f && across < 12f && Sim.Seen) return 1;
            if (Sim.Rest[Rules.Robber, 2] <= 0f && Sim.HeliLeft <= 0f && (!Sim.Seen || Near > 55f) && Near < 150f && Me.Nitro < 0.8f) return 2;
            return -1;
        }
    }

    /// <summary>After the robber, or to where they were last seen, or to where they'll want to be next.</summary>
    public sealed class CopBrain : Brain
    {
        int guess = -1;
        float searched;

        public CopBrain(ChaseSim sim, float skill, int seed) : base(sim, Rules.Cop, skill, seed) { }

        protected override bool Dread(Vector2 at, out float radius)
        {
            radius = 3.6f;
            foreach (var o in Sim.Oil) if (o.At == at) return Skill > 0.35f && o.Safe < Rules.OilSafe - Mathf.Lerp(1.2f, 0.45f, Skill);
            return false; // its own spikes do nothing to it
        }

        protected override void Plan()
        {
            Stop = false;
            for (int i = 0; i < Route.Fear.Length; i++) Route.Fear[i] = 0f;
            bool sees = Sim.Seen && !Sim.Smoky(Me.At, Them.At) || Sim.Lit;
            if (sees)
            {
                guess = -1; searched = 0f;
                float ahead = Mathf.Clamp(Near / Mathf.Max(18f, Me.Speed + 6f), 0f, 1.5f) * Mathf.Lerp(0.3f, 0.9f, Skill);
                Vector2 to = Them.At + Them.Going * ahead;
                for (int i = 0; i < 6 && !City.Clear(Them.At, to, 1f); i++) to = Vector2.Lerp(to, Them.At, 0.35f);
                if (Near < 60f && City.Clear(Me.At, to, 1.3f)) { Goal = to; Direct = true; }
                else Go(Streets.Nearest(to), to);
                Hurry = Near > 13f;
                if (Near < 9f && Them.Speed < 5f && Me.Speed > 9f) { Goal = Them.At; Stop = true; }
                return;
            }
            // Where they were, and then wherever there's still something to get.
            searched += 0.4f;
            Vector2 spot = Sim.LastSeen;
            if (guess < 0 && (spot - Me.At).magnitude < 22f || guess >= 0) spot = Guess();
            else if (guess < 0) { Go(Streets.Nearest(spot), spot); Hurry = true; return; }
            Go(Streets.Nearest(spot), spot);
            Hurry = true;
        }

        Vector2 Guess()
        {
            if (guess < 0 || searched > 9f)
            {
                searched = 0f;
                float least = float.MaxValue;
                int n = Sim.Open ? City.Exits.Length : City.Sites.Length;
                for (int i = 0; i < n; i++)
                {
                    if (!Sim.Open && Sim.Emptied[i]) continue;
                    float cost = ((Sim.Open ? City.Exits[i].At : City.Sites[i].At) - Sim.LastSeen).magnitude * (0.6f + 0.8f * Any);
                    if (cost < least) { least = cost; guess = i; }
                }
            }
            if (Sim.Open) return City.Exits[Mathf.Min(guess, City.Exits.Length - 1)].At - City.Exits[Mathf.Min(guess, City.Exits.Length - 1)].Way * 30f;
            return City.Sites[guess].At;
        }

        protected override int Gadget(float straight)
        {
            if (Any > 0.10f + 0.3f * Skill || Sim.Time < Rules.HeadStart) return -1;
            Vector2 d = Them.At - Me.At;
            float ahead = Vector2.Dot(d, Me.Ahead), across = Mathf.Abs(Vector2.Dot(d, Car.Right(Me.Yaw)));
            if (Sim.Rest[Rules.Cop, 0] <= 0f && Sim.Seen && ahead > 7f && ahead < 27f && across < 5f && Them.Speed > 12f && Vector2.Angle(Me.Ahead, Them.Going) < 25f && Them.Flat <= 0f) return 0;
            if (Sim.Rest[Rules.Cop, 1] <= 0f && Sim.Seen && Them.Speed > 15f && Near > 14f) return 1;
            if (Sim.Rest[Rules.Cop, 2] <= 0f && (!Sim.Seen || Near > 60f)) return 2;
            return -1;
        }
    }
}
