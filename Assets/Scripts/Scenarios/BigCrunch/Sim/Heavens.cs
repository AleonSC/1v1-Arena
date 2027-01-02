using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Crunch.Sim
{
    /// <summary>What can happen: planets are thrown, a god uses a power, two black holes become one, somebody has lost.</summary>
    public enum Ev { Throw, Cast, Merge, Over }

    /// <summary>Something that has happened. N: how far it was wound up (0 to 100), which power, which galaxy went in, how it ended.</summary>
    public struct Moment : IMoment
    {
        public Ev Kind;
        public int Who, N, Tick;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who << 2 | N << 5;
            t.Do(ref all); t.Do(ref Tick);
            Kind = (Ev)(all & 3); Who = Mathf.Clamp(all >> 2 & 7, 0, Rules.Galaxies - 1); N = Mathf.Clamp(all >> 5, 0, 255);
        }
    }

    public enum Fate { None, Crunch, Rogue }

    /// <summary>
    /// The galaxies, in steps of a sixtieth of a second: where they are, what their black holes weigh and what their gods do. This much goes
    /// over the line, and the joiner's machine runs its own a little ahead of the host's. The thousands of planets are in the Swarm, which
    /// each machine has its own of: only the host's says how many a galaxy has and what its hole has eaten (Feed).
    /// </summary>
    public sealed class Heavens : ITold<Moment>
    {
        public const int Kept = 10;
        /// <summary>The first two are the players', the rest belong to nobody.</summary>
        public readonly Galaxy[] G = new Galaxy[Rules.Galaxies];
        public readonly List<Moment> Events = new List<Moment>();
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Dt;
        public Fate Fate { get; private set; }
        public bool Over => Fate != Fate.None;
        public int Loser { get; private set; }
        /// <summary>The step it ended in.</summary>
        int ended;
        public float Since => Over ? (Tick - ended) * Rules.Dt : 0f;
        /// <summary>The hole that swallows the universe, or null.</summary>
        public Galaxy Crunch => Fate == Fate.Crunch ? G[Loser] : null;
        /// <summary>This isn't the host's: who has lost, only the host says.</summary>
        public bool Led;

        public Heavens() { for (int i = 0; i < G.Length; i++) G[i] = new Galaxy(i); }

        void Tell(Ev kind, int who, int n)
        {
            var m = new Moment { Kind = kind, Who = who, N = n, Tick = Tick };
            Events.Add(m);
            Moments.Add(m);
        }

        /// <summary>Whose black hole is smaller, for when time is up. -1: neither's.</summary>
        public int Lighter => Mathf.Abs(G[0].Mass - G[1].Mass) < 0.05f ? -1 : G[0].Mass < G[1].Mass ? 0 : 1;

        /// <summary>From the swarm, after every step of the host's.</summary>
        public void Feed(int who, float mass, float pulse, int count)
        {
            var g = G[who];
            g.Count = count;
            if (!g.Alive || Fate == Fate.Crunch) return;
            g.Mass = Mathf.Max(Rules.Least, g.God ? g.Mass + mass : Mathf.Min(Rules.StrayFull, g.Mass + mass));
            g.Pulse = Mathf.Min(1f, g.Pulse + pulse);
        }

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Dt;
            Tick++;
            G[0].Held = a; G[1].Held = b;
            foreach (var g in G)
            {
                if (g.God) Will(g, dt);
                Move(g, dt);
                g.Pulse = g.Pulse < 0.002f ? 0f : g.Pulse * 0.96f;
                if (Fate == Fate.Crunch) continue;
                if (g.Alive) g.Mass = Mathf.Max(Rules.Least, g.Mass - (g.God ? (Rules.Leak + g.Mass * Rules.LeakMore) * Mathf.Clamp01(1f - Time / Rules.LeakUntil) : Rules.StrayLeak) * dt);
                g.Shape();
            }
            if (!Over && !Led)
                for (int p = 0; p < 2 && !Over; p++)
                {
                    if (G[p].Mass >= Rules.Full) Fate = Fate.Crunch; else if (G[p].Count < Rules.Fewest) Fate = Fate.Rogue; else continue;
                    Loser = p; ended = Tick;
                    Tell(Ev.Over, p, (int)Fate);
                }
            if (Fate == Fate.Crunch) Swallow(dt);
        }

        /// <summary>What a god does with their hands.</summary>
        void Will(Galaxy g, float dt)
        {
            for (int k = 0; k < Rules.Powers; k++) { g.Wait[k] = Mathf.Max(0f, g.Wait[k] - dt); g.On[k] = Mathf.Max(0f, g.On[k] - dt); }
            g.Cast = Mathf.Max(0f, g.Cast - dt * 1.3f); g.Threw = Mathf.Max(0f, g.Threw - dt * 2.2f);
            g.Aim = new Vector2(Mathf.Cos(g.Held.Aim * Mathf.Deg2Rad), Mathf.Sin(g.Held.Aim * Mathf.Deg2Rad));
            if (Over) { g.Wind = 0f; return; }
            for (int k = 0; k < Rules.Powers; k++)
            {
                if (!g.Held.Casts(k) || g.Wait[k] > 0f) continue;
                g.Wait[k] = Rules.Waits[k]; g.Cast = 1f;
                (Rules.Good(k) ? g : G[1 - g.Id]).On[k] = Rules.Lasts[k];
                if (k == (int)Power.White) g.Mass -= Mathf.Max(0f, Mathf.Min(Rules.Whiter, g.Mass - Rules.WhiteLeast));
                Tell(Ev.Cast, g.Id, k);
            }
            if (g.Held.Hold) g.Wind = Mathf.Min(1f, g.Wind + dt * Rules.Wind * (g.Has(Power.Swift) ? Rules.SwiftWind : 1f));
            else if (g.Wind > 0f) { Tell(Ev.Throw, g.Id, Mathf.RoundToInt(g.Wind * 100f)); g.Wind = 0f; g.Threw = 1f; }
        }

        void Move(Galaxy g, float dt)
        {
            if (!g.Alive) return;
            Vector2 way = default;
            float top = 5f, push = 6f;
            if (g.God && !Over)
            {
                float lead = g.Has(Power.Lead) ? Rules.LeadTop : 1f;
                top = (Rules.Top - g.Mass * Rules.TopLess) * lead; push = Rules.Push * lead;
                way = Vector2.ClampMagnitude(g.Held.Move, 1f);
            }
            else if (!g.God) { float a = g.Id * 1.7f + Time * 0.13f; way = Vector2.ClampMagnitude(new Vector2(Mathf.Cos(a), -Mathf.Sin(a * 1.3f)) * 0.32f + (Rules.Starts[g.Id] - g.At) * Rules.Home, 1f); }
            g.V += (way * top - g.V) * (1f - Mathf.Exp(-dt * push / top));
            foreach (var o in G) // the holes keep a distance: into a small one you have to steer, and two gods' galaxies hardly touch
            {
                if (o == g || !o.Alive) continue;
                var by = g.At - o.At;
                float d = by.magnitude + 0.01f, near = g.God && o.God && !Over ? g.Out + o.Out : g.R + o.R + (g.God && o.God ? 5f : 2.5f);
                if (d < near) g.V += by * ((near - d) * (g.God && o.God ? Over ? 36f : Rules.Apart : g.God == o.God ? 56f : 9f) * dt / d);
                if (Fate == Fate.Crunch || !g.God || o.God || d >= g.R + o.R + 0.2f) continue;
                o.Into = g.Id;
                g.Mass += o.Mass; g.Pulse = 1f;
                Tell(Ev.Merge, g.Id, o.Id);
            }
            g.At += g.V * dt;
            const float bx = Rules.W - 6f, by2 = Rules.H - 4f;
            if (Mathf.Abs(g.At.x) > bx) { g.At.x = Mathf.Sign(g.At.x) * bx; g.V.x *= -0.3f; }
            if (Mathf.Abs(g.At.y) > by2) { g.At.y = Mathf.Sign(g.At.y) * by2; g.V.y *= -0.3f; }
        }

        /// <summary>The chain: hole after hole goes in.</summary>
        void Swallow(float dt)
        {
            var g = G[Loser];
            float t = Since;
            g.R += dt * (1.2f + t * t * 1.6f); g.Pulse = 1f; g.V *= 0.95f;
            foreach (var o in G)
            {
                if (o == g || !o.Alive) continue;
                var to = g.At - o.At;
                float d = to.magnitude + 0.01f;
                o.At += to * ((o.God ? 3f : 9f) * t * dt / d);
                if (d >= g.R + o.R) continue;
                o.Into = g.Id; g.R += 1.5f;
                Tell(Ev.Merge, g.Id, o.Id);
            }
        }

        public void Sync(Tape t)
        {
            int tick = Tick, all = (int)Fate | Loser << 2, end = ended;
            t.Do(ref tick); t.Do(ref all); t.Do(ref end);
            Tick = tick; Fate = (Fate)Mathf.Clamp(all & 3, 0, 2); Loser = all >> 2 & 1; ended = end;
            foreach (var g in G) g.Sync(t);
            Moments.Sync(t);
        }
    }
}
