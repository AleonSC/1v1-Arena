using UnityEngine;

namespace Cats.Sim
{
    // Everything small that lives in the garden, and what it does about cats.
    public sealed partial class GiftSim
    {
        static Field[] toHole, toRatSpot; // the garden never changes, so these are worked out once

        void WakeTheGarden()
        {
            if (toHole == null)
            {
                toHole = new Field[Garden.Holes.Length];
                for (int i = 0; i < toHole.Length; i++) toHole[i] = new Field(Field.Small, Garden.Holes[i].At + Garden.Heading(Garden.Holes[i].Way) * 0.15f);
                toRatSpot = new Field[Garden.RatSpots.Length];
                for (int i = 0; i < toRatSpot.Length; i++) toRatSpot[i] = new Field(Field.Small, Garden.RatSpots[i]);
            }
            int n = 0;
            foreach (var p in Prey)
            {
                if (p.Extra) continue;
                Arrive(p);
                if (p.Kind == Kind.Mouse) p.Timer = n++ < 3 ? Roll(0.2f, 2f) : Roll(3f, 7f);
                if (p.Kind == Kind.Sparrow) p.Timer = Roll(0.3f, 4f);
                if (p.Kind == Kind.Rat) p.Timer = Rules.RatFirst * Roll(0.8f, 1.3f);
            }
        }

        void StartRush()
        {
            Rush = true;
            foreach (var p in Prey)
            {
                if (p.Extra) { p.Extra = false; Arrive(p); p.Timer = Roll(0.2f, 3f); }
                else if (p.Kind == Kind.Mouse && (p.State == Life.Home || p.State == Life.Gone)) p.Timer = Mathf.Min(p.Timer, Roll(0.2f, 2f));
            }
            Tell(Happening.Rush, Vector2.zero);
        }

        /// <summary>A new one takes the place of one that was given away.</summary>
        void Arrive(Prey p)
        {
            p.By = -1; p.Alarm = 0f; p.Going = Vector2.zero; p.Rise = 0f; p.Phase = Roll(0f, 50f); p.High = 0f;
            switch (p.Kind)
            {
                case Kind.Mouse: p.Spot = Quiet(Garden.Holes.Length, i => Garden.Holes[i].At); InHole(p, Rules.MouseIn * Roll(0.4f, 1f)); break;
                case Kind.Butterfly:
                    p.Spot = Quiet(Garden.Flowers.Length, i => Garden.Flowers[i].center);
                    p.At = In(Garden.Flowers[p.Spot]); p.High = 2.6f; p.State = Life.Fly; p.Timer = 2f; Flutter(p);
                    break;
                case Kind.Sparrow: Perch(p, Pick(Garden.Perches.Length)); p.Timer = Roll(1f, 3f); break;
                case Kind.Fish: p.At = Garden.Pond; p.State = Life.Out; p.High = -Rules.FishDeep; p.Goal = Swim(); break;
                case Kind.Rat: p.Spot = Pick(2); p.At = Garden.RatSpots[p.Spot]; p.State = Life.Home; p.Timer = Roll(0.5f, 2f); break;
            }
        }

        delegate Vector2 Where(int i);
        /// <summary>One of n places, rather not next to a cat.</summary>
        int Quiet(int n, Where at, int not = -1)
        {
            int best = 0; float most = -1f;
            for (int i = 0; i < n; i++)
            {
                if (i == not) continue;
                var p = at(i);
                float near = Mathf.Min((Cats[0].At - p).magnitude, (Cats[1].At - p).magnitude), score = Mathf.Min(near, 5f) + Roll(0f, 6f);
                if (score > most) { most = score; best = i; }
            }
            return best;
        }

        Vector2 In(Rect r) => new Vector2(Roll(r.xMin, r.xMax), Roll(r.yMin, r.yMax));

        /// <summary>The nearest cat, how far it is, and how much of all the cats gets through to p: see Rules.Ears.</summary>
        float Notice(Prey p, out Cat nearest, out float gap)
        {
            float all = 0f;
            nearest = Cats[0]; gap = 99f;
            foreach (var c in Cats)
            {
                float d = (new Vector3(c.At.x, c.High, c.At.y) - new Vector3(p.At.x, p.High, p.At.y)).magnitude;
                if (d < gap) { gap = d; nearest = c; }
                float range = Mathf.Max(0.32f, Rules.Ears[(int)p.Kind] * c.Loud);
                if (d < range) all += 0.3f + 0.7f * (1f - d / range);
            }
            // The owner's big feet. Animals are used to them.
            return all;
        }

        void StepPrey(Prey p, float dt)
        {
            if (p.State == Life.Carried) return;
            if (p.State == Life.Gone) { p.Timer -= dt; if (p.Timer <= 0f && !p.Extra) Arrive(p); return; }
            if (p.State == Life.Dazed) { Lie(p, dt); return; }

            float notice = Notice(p, out var cat, out float gap), was = p.Alarm;
            p.Alarm = notice > 0f ? Mathf.Min(1.3f, p.Alarm + notice * Rules.Nerves[(int)p.Kind] * dt) : Mathf.Max(0f, p.Alarm - dt * 0.45f);
            if (was < Uneasy && p.Alarm >= Uneasy && p.State == Life.Out) Tell(Happening.Alarm, p.At, p.High, -1, (int)p.Kind);
            switch (p.Kind)
            {
                case Kind.Mouse: Mouse(p, cat, dt); break;
                case Kind.Butterfly: Butterfly(p, dt); break;
                case Kind.Sparrow: Sparrow(p, dt); break;
                case Kind.Fish: Fish(p, cat, gap, dt); break;
                case Kind.Rat: Rat(p, cat, gap, dt); break;
            }
        }
        const float Uneasy = Sim.Prey.Uneasy;

        /// <summary>Dropped, and too dizzy to run just yet.</summary>
        void Lie(Prey p, float dt)
        {
            var to = p.At + p.Going * dt;
            Garden.Settle(ref to, 0.08f, p.High + 0.05f, p.High + 0.15f);
            p.At = to;
            p.Rise -= Rules.Gravity * dt; p.High += p.Rise * dt;
            float ground = Garden.InWater(p.At) ? Garden.WaterHigh : Garden.Ground(p.At, p.High, 0.1f);
            if (p.High <= ground) { p.High = ground; p.Rise = p.Rise < -1.2f ? -p.Rise * 0.3f : 0f; p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 14f * dt); }
            p.Timer -= dt;
            if (p.Kind == Kind.Fish && Garden.InWater(p.At) && p.High <= Garden.WaterHigh + 0.02f) { p.State = Life.Flee; p.Timer = 1f; p.Goal = Swim(); Tell(Happening.Dive, p.At); return; }
            if (p.Timer > 0f) return;
            Tell(Happening.Recovered, p.At, p.High, -1, (int)p.Kind);
            p.Alarm = 1.2f;
            switch (p.Kind)
            {
                case Kind.Mouse: Bolt(p); break;
                case Kind.Butterfly: p.State = Life.Flee; p.Timer = 3f; break;
                case Kind.Sparrow: TakeOff(p); break;
                case Kind.Fish: p.State = Life.Gone; p.Timer = Rules.Back[(int)Kind.Fish]; break; // flops off home
                case Kind.Rat: RunOff(p); break;
            }
        }

        /// <summary>On foot, towards somewhere. True if it's there; stuck counts as there.</summary>
        bool Go(Prey p, Vector2 way, float speed, float dt)
        {
            p.Going = Vector2.MoveTowards(p.Going, way * speed, 22f * dt);
            var to = p.At + p.Going * dt;
            bool hit = Garden.Settle(ref to, 0.05f, p.High + 0.16f, p.High + 0.24f);
            if (Garden.Pool(to) < 1.06f) { var q = to - Garden.Pond; to = Garden.Pond + q * (1.06f / Mathf.Max(0.1f, Garden.Pool(to))); hit = true; }
            float went = (to - p.At).magnitude;
            p.At = to;
            p.High = Garden.Ground(p.At, p.High, 0.16f);
            if (p.Going.sqrMagnitude > 0.01f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(p.Going), 900f * dt);
            return hit && went < speed * dt * 0.35f;
        }

        // ------------------------------------------------------------------ mice

        void InHole(Prey p, float time)
        {
            p.State = Life.Home; p.Timer = time; p.Going = Vector2.zero; p.Alarm = 0f;
            p.At = Garden.Holes[p.Spot].At; p.Yaw = Garden.Holes[p.Spot].Way; p.High = Garden.Ground(p.At, 0f, 0.05f);
        }

        void Mouse(Prey p, Cat cat, float dt)
        {
            var hole = Garden.Holes[p.Spot];
            switch (p.State)
            {
                case Life.Home:
                    p.Timer -= dt;
                    if (p.Timer > 0f) return;
                    if (p.Alarm > 0.1f) { p.Timer = 0.6f; if (Roll() < 0.25f) p.Spot = Quiet(Garden.Holes.Length, i => Garden.Holes[i].At, p.Spot); InHole(p, p.Timer); return; }
                    p.State = Life.Peep; p.Timer = Rush ? 0.4f : Roll(0.7f, 1.3f);
                    Tell(Happening.Peep, p.At, p.High);
                    break;
                case Life.Peep:
                    if (p.Alarm > Sim.Prey.Uneasy) { InHole(p, Roll(1.2f, 2.5f)); return; }
                    p.Timer -= dt;
                    if (p.Timer > 0f) return;
                    p.State = Life.Out; p.Stay = Rush ? 30f : Roll(11f, 20f);
                    p.At += Garden.Heading(hole.Way) * 0.12f;
                    Wander(p, hole.At + Garden.Heading(hole.Way) * 2.6f, 1.8f);
                    break;
                case Life.Out:
                    p.Stay -= dt;
                    if (p.Alarm >= 1f) { Bolt(p); return; }
                    if (p.Alarm > Sim.Prey.Uneasy) { Freeze(p, cat, dt); return; }
                    if (p.Stay <= 0f)
                    {
                        // Home again, at a trot.
                        int near = p.Spot; float least = 999f;
                        for (int i = 0; i < toHole.Length; i++) { float d = toHole[i].From(p.At); if (d < least) { least = d; near = i; } }
                        p.Spot = near;
                        if (least < 0.3f) { Tell(Happening.Hid, p.At, p.High); InHole(p, Roll(Rules.MouseIn, Rules.MouseIn + Rules.MouseInMore)); return; }
                        Go(p, toHole[near].Way(p.At), Rules.MouseWalk * 1.5f, dt);
                        return;
                    }
                    if (p.Pause > 0f) { p.Pause -= dt; p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 20f * dt); if (p.Pause <= 0f) Wander(p, p.At, 2.4f); return; }
                    var to = p.Goal - p.At;
                    if (to.sqrMagnitude < 0.02f || Go(p, to.normalized, Rules.MouseWalk, dt)) p.Pause = Roll(0.8f, 2.6f);
                    break;
                case Life.Flee:
                    p.Timer += dt;
                    float left = toHole[p.Spot].From(p.At);
                    if (left < 0.3f || p.Timer > 9f) { Tell(Happening.Hid, p.At, p.High); InHole(p, Roll(Rules.MouseIn, Rules.MouseIn + Rules.MouseInMore) * (Rush ? 0.4f : 1f)); return; }
                    var way = toHole[p.Spot].Way(p.At, 4);
                    // Round the cat, not through it.
                    var off = p.At - cat.At; float near2 = off.magnitude;
                    if (near2 < 1.6f && near2 > 0.01f && cat.High < 0.6f) way = (way + off / near2 * (1.6f - near2) * 0.75f + new Vector2(off.y, -off.x) * Mathf.Sin(p.Timer * 11f + p.Phase) * 0.25f).normalized;
                    Go(p, way, Rules.MouseRun, dt);
                    p.Pause -= dt;
                    if (p.Pause <= 0f) { p.Pause = 0.7f; p.Spot = Refuge(p); } // think again: the way there may be shut by now
                    break;
            }
        }

        void Wander(Prey p, Vector2 round, float far)
        {
            for (int i = 0; i < 12; i++)
            {
                p.Goal = round + Garden.Heading(Roll(0f, 360f)) * Roll(0.4f, far);
                var q = p.Goal;
                if (Mathf.Abs(q.x) < Garden.X - 0.3f && Mathf.Abs(q.y) < Garden.Z - 0.4f && Garden.Pool(q) > 1.15f && !Garden.Settle(ref q, 0.1f, 0.05f, 0.2f)
                    && Garden.Ray(new Vector3(p.At.x, 0.1f, p.At.y), new Vector3(p.Goal.x, 0.1f, p.Goal.y), 0.06f) >= 1f) return;
            }
            p.Goal = p.At;
        }

        /// <summary>Stock still, looking at the cat.</summary>
        void Freeze(Prey p, Cat cat, float dt)
        {
            p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 25f * dt);
            p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(cat.At - p.At), 260f * dt);
        }

        void Bolt(Prey p)
        {
            p.State = Life.Flee; p.Timer = 0f; p.Pause = 0.7f;
            p.Spot = Refuge(p);
            Tell(Happening.Flee, p.At, p.High, -1, (int)p.Kind);
        }

        /// <summary>The hole that's quickest to reach without running into a cat.</summary>
        int Refuge(Prey p)
        {
            int best = p.Spot; float least = 9999f;
            for (int i = 0; i < toHole.Length; i++)
            {
                float d = toHole[i].From(p.At), cost = d;
                var way = toHole[i].Way(p.At, 4);
                foreach (var c in Cats)
                {
                    var to = c.At - p.At; float g = to.magnitude;
                    if (g < 5f && g > 0.01f) cost += Mathf.Max(0f, Vector2.Dot(to / g, way)) * (5f - g) * 2.2f;
                    cost += Mathf.Max(0f, 2.2f - (c.At - Garden.Holes[i].At).magnitude) * 4f;
                }
                if (cost < least) { least = cost; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ butterflies

        void Flutter(Prey p)
        {
            p.Goal = In(Garden.Flowers[p.Spot]);
            p.GoalHigh = Roll(Rules.FlutterLow, Rules.FlutterHigh);
        }

        void Butterfly(Prey p, float dt)
        {
            p.Phase += dt;
            if (p.State == Life.Out && p.Alarm >= 1f)
            {
                p.State = Life.Flee; p.Timer = Roll(2.2f, 3.4f);
                p.Spot = Quiet(Garden.Flowers.Length, i => Garden.Flowers[i].center, p.Spot);
                Flutter(p);
                Tell(Happening.Flee, p.At, p.High, -1, (int)p.Kind);
            }
            float speed = Rules.FlutterSpeed, high = p.GoalHigh;
            if (p.State != Life.Out)
            {
                speed = Rules.FlutterFlee; high = p.State == Life.Fly ? p.GoalHigh : 1.9f;
                p.Timer -= dt;
                if (p.Timer <= 0f && p.State == Life.Flee) { p.State = Life.Fly; p.Alarm = 0f; }
                if (p.State == Life.Fly && (p.Goal - p.At).magnitude < 1.4f) p.State = Life.Out;
            }
            var to = p.Goal - p.At;
            float d = to.magnitude;
            if (d < 0.12f && p.State == Life.Out)
            {
                // Sits on a flower for a while.
                if (p.Pause <= 0f) p.Pause = Roll(1.2f, 3.2f);
                p.Pause -= dt;
                p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 6f * dt);
                p.High = Mathf.MoveTowards(p.High, p.GoalHigh, 0.8f * dt);
                if (p.Pause <= 0f || p.Alarm > Sim.Prey.Uneasy) { p.Pause = 0f; Flutter(p); }
            }
            else
            {
                var way = to / Mathf.Max(d, 0.01f);
                // Never quite straight.
                way += new Vector2(way.y, -way.x) * (Mathf.Sin(p.Phase * 3.1f) * 0.8f * Mathf.Clamp01(d));
                p.Going = Vector2.MoveTowards(p.Going, way.normalized * (speed * Mathf.Clamp01(d * 3f + 0.2f)), 4f * dt);
                p.High = Mathf.MoveTowards(p.High, high + Mathf.Sin(p.Phase * 5.3f) * 0.10f, 1.3f * dt);
            }
            var at = p.At + p.Going * dt;
            if (p.High < 2f) Garden.Settle(ref at, 0.08f, p.High, p.High + 0.1f);
            p.At = at;
            if (p.Going.sqrMagnitude > 0.02f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(p.Going), 400f * dt);
        }

        // ------------------------------------------------------------------ sparrows

        void Perch(Prey p, int which)
        {
            var q = Garden.Perches[which];
            p.State = Life.Home; p.At = new Vector2(q.x, q.z); p.High = q.y; p.Going = Vector2.zero; p.Alarm = 0f; p.Spot = which;
        }

        void TakeOff(Prey p)
        {
            p.State = Life.Fly; p.Pause = 0f; p.Rise = Rules.BirdUp; p.Stay = 0f; p.Alarm = 1f;
            // To a perch that isn't over the cat's head.
            int best = 0; float most = -99f;
            Notice(p, out var cat, out _);
            var away = (p.At - cat.At).normalized;
            for (int i = 0; i < Garden.Perches.Length; i++)
            {
                var q = Garden.Perches[i];
                var to = new Vector2(q.x, q.z) - p.At;
                float score = Vector2.Dot(to.normalized, away) * 6f - to.magnitude * 0.3f + Roll(0f, 3f);
                if (score > most) { most = score; best = i; }
            }
            p.Spot = best;
            p.Goal = new Vector2(Garden.Perches[best].x, Garden.Perches[best].z); p.GoalHigh = Garden.Perches[best].y;
            Tell(Happening.TakeOff, p.At, p.High, -1, (int)p.Kind);
        }

        void Sparrow(Prey p, float dt)
        {
            switch (p.State)
            {
                case Life.Home:
                    p.Alarm = 0f; p.Timer -= dt;
                    if (p.Timer > 0f) return;
                    int where = Quiet(Garden.Crumbs.Length, i => new Vector2(Garden.Crumbs[i].x, Garden.Crumbs[i].z));
                    var crumb = Garden.Crumbs[where];
                    p.Goal = new Vector2(crumb.x, crumb.z) + Garden.Heading(Roll(0f, 360f)) * 0.2f; p.GoalHigh = crumb.y;
                    p.Spot = -1; p.State = Life.Fly; p.Pause = 0f; p.Rise = 0.5f; p.Stay = 0f; // Spot -1: coming down, not going up
                    break;
                case Life.Fly:
                    p.Pause += dt; p.Alarm = 0f;
                    var to = p.Goal - p.At;
                    float d = to.magnitude;
                    // Out of the first moments' hover it goes ever faster, over whatever is in between, and down at the end.
                    float speed = Mathf.Lerp(1.4f, Rules.BirdFly, Mathf.Clamp01(p.Pause / 0.8f)) * Mathf.Clamp(d / 1.6f, 0.25f, 1f);
                    p.Going = Vector2.MoveTowards(p.Going, to / Mathf.Max(d, 0.01f) * speed, 18f * dt);
                    p.At += p.Going * dt;
                    float over = Mathf.Max(p.GoalHigh, d > 1.5f ? 2.9f : p.GoalHigh + d * 0.7f);
                    p.High = Mathf.MoveTowards(p.High, over, Mathf.Lerp(Rules.BirdUp, 3.6f, Mathf.Clamp01(p.Pause)) * dt);
                    if (p.Going.sqrMagnitude > 0.1f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(p.Going), 720f * dt);
                    if (d > 0.12f || Mathf.Abs(p.High - p.GoalHigh) > 0.1f) return;
                    p.High = p.GoalHigh;
                    if (p.Spot >= 0) { Perch(p, p.Spot); p.Timer = Rules.BirdAway * Roll(0.7f, 1.5f); }
                    else { p.State = Life.Out; p.Stay = Rules.BirdStays * Roll(0.7f, 1.4f); p.Pause = Roll(0.3f, 1f); p.Going = Vector2.zero; p.Timer = 0f; p.Goal = p.At; }
                    break;
                case Life.Out:
                    p.Stay -= dt;
                    if (p.Alarm >= 1f || p.Stay <= 0f) { TakeOff(p); return; }
                    if (p.Alarm > Sim.Prey.Uneasy) { p.Going = Vector2.zero; return; }
                    // Peck, hop, peck. Going isn't nothing only during a hop.
                    p.Pause -= dt;
                    if (p.Timer > 0f)
                    {
                        p.Timer -= dt;
                        var at = p.At + p.Going * dt;
                        if (!Garden.Settle(ref at, 0.05f, p.High + 0.02f, p.High + 0.1f) && Mathf.Abs(Garden.Ground(at, p.High, 0.02f) - p.High) < 0.02f && Garden.Pool(at) > 1.1f) p.At = at;
                        if (p.Timer <= 0f) p.Going = Vector2.zero;
                    }
                    else if (p.Pause <= 0f)
                    {
                        p.Pause = Roll(0.5f, 1.5f); p.Timer = 0.22f;
                        var back = p.Goal - p.At;
                        p.Yaw = Mathf.Repeat(back.magnitude > 0.7f ? Garden.Bearing(back) : p.Yaw + Roll(-110f, 110f), 360f);
                        p.Going = Garden.Heading(p.Yaw) * Rules.BirdHop;
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ fish

        Vector2 Swim()
        {
            float a = Roll(0f, 360f), r = Roll(0.45f, 0.86f);
            return Garden.Pond + Vector2.Scale(Garden.Heading(a), Garden.PondHalf) * r;
        }

        void Fish(Prey p, Cat cat, float gap, float dt)
        {
            float speed = Rules.FishSwim;
            if (p.State == Life.Out && p.Alarm >= 1f)
            {
                p.State = Life.Flee; p.Timer = Roll(0.9f, 1.5f);
                var off = (Garden.Pond - cat.At).normalized;
                p.Goal = Garden.Pond + Vector2.Scale(off, Garden.PondHalf) * 0.7f + new Vector2(off.y, -off.x) * Roll(-0.7f, 0.7f);
                Tell(Happening.Dive, p.At);
            }
            if (p.State == Life.Flee) { speed = Rules.FishDart; p.Timer -= dt; if (p.Timer <= 0f) { p.State = Life.Out; p.Alarm = 0.2f; } }
            var to = p.Goal - p.At;
            if (to.sqrMagnitude < 0.03f) { p.Goal = Swim(); to = p.Goal - p.At; }
            var way = to.normalized;
            // Turns in a bow, like fish do.
            p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(way), (p.State == Life.Flee ? 720f : 130f) * dt);
            p.Going = Garden.Heading(p.Yaw) * speed * (to.magnitude < 0.5f ? 0.7f : 1f);
            p.At += p.Going * dt;
            float r = Garden.Pool(p.At);
            if (r > 0.92f) { p.At = Garden.Pond + (p.At - Garden.Pond) * (0.92f / r); if (p.State == Life.Out && Roll() < 2f * dt) p.Goal = Swim(); }
            p.High = Mathf.MoveTowards(p.High, -Rules.FishDeep, 0.6f * dt);
        }

        // ------------------------------------------------------------------ the rat

        void RunOff(Prey p)
        {
            int best = p.Spot; float most = -999f;
            Notice(p, out var cat, out _);
            for (int i = 0; i < toRatSpot.Length; i++)
            {
                var way = toRatSpot[i].Way(p.At, 4);
                float d = toRatSpot[i].From(p.At);
                if (d < 1f || d >= Field.Far) continue;
                float score = Mathf.Min(6f, (Garden.RatSpots[i] - cat.At).magnitude) - Vector2.Dot((cat.At - p.At).normalized, way) * 5f + (i < 2 ? 2f : 0f) + Roll(0f, 2f);
                if (score > most) { most = score; best = i; }
            }
            p.Spot = best; p.State = Life.Flee; p.Timer = 0f; p.Pause = Roll(0.9f, 1.8f);
            Tell(Happening.Flee, p.At, p.High, -1, (int)p.Kind);
        }

        void Rat(Prey p, Cat cat, float gap, float dt)
        {
            switch (p.State)
            {
                case Life.Home:
                    p.Timer -= dt;
                    if (p.Timer > 0f) return;
                    p.State = Life.Out; p.Spot = 2 + Pick(toRatSpot.Length - 2); p.Pause = 0.3f;
                    break;
                case Life.Out:
                    if (p.Alarm >= 1f) { RunOff(p); return; }
                    if (p.Alarm > Sim.Prey.Uneasy) { Freeze(p, cat, dt); return; }
                    if (p.Pause > 0f) { p.Pause -= dt; p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 12f * dt); return; }
                    if (toRatSpot[p.Spot].From(p.At) < 0.4f) { p.Spot = Pick(toRatSpot.Length); p.Pause = Roll(1.5f, 4f); return; }
                    Go(p, toRatSpot[p.Spot].Way(p.At), Rules.RatWalk, dt);
                    if (Roll() < 0.12f * dt * 4f) p.Pause = Roll(0.6f, 1.6f); // stops to sniff
                    break;
                case Life.Flee:
                    p.Timer += dt; p.Pause -= dt;
                    float left = toRatSpot[p.Spot].From(p.At);
                    if (p.Pause <= 0f && gap < 2.4f) { p.State = Life.Stand; p.Timer = Roll(0.8f, 1.3f); return; } // enough running
                    if (left < 0.4f || p.Timer > 5f) { if (gap < 3.5f) RunOff(p); else { p.State = Life.Out; p.Alarm = 0.3f; p.Pause = 1f; } return; }
                    Go(p, toRatSpot[p.Spot].Way(p.At, 4), Rules.RatRun, dt);
                    break;
                case Life.Stand:
                    p.Timer -= dt;
                    p.Going = Vector2.MoveTowards(p.Going, Vector2.zero, 25f * dt);
                    p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Garden.Bearing(cat.At - p.At), 330f * dt);
                    if (p.Timer <= 0f || gap > 3.5f) RunOff(p);
                    break;
            }
        }
    }
}
