using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Crunch.Sim
{
    /// <summary>What a planet does: goes round a hole, flies, waits in a god's grip to be thrown, or is gone, inside a hole.</summary>
    public enum Mode : byte { Orbit, Fly, Held, Gone }

    public struct Planet
    {
        /// <summary>x and z are where it is in the plane that everything happens in, y how far above that.</summary>
        public float X, Y, Z, VX, VY, VZ;
        /// <summary>How far out it goes round (0 to 10, whatever the size of its galaxy), and how far above the disc.</summary>
        public float Round, High;
        /// <summary>Seconds that it has been flying or held.</summary>
        public float Age;
        public float Size;
        public Mode Mode;
        /// <summary>Whose it is, who threw it (-1: nobody), and whether it is falling in.</summary>
        public sbyte Own, By;
        public bool Falls;
    }

    /// <summary>
    /// Every single planet, in the same steps as the Heavens. All of them are real: they go round a black hole, are pulled over by a stronger
    /// one that comes close, fly where they're thrown, and only go away inside a hole. Thirty-six thousand would be too many for one
    /// core, so a step is done in parts side by side. A part only touches its own planets and adds up its own numbers, so that the same
    /// always comes out.
    /// </summary>
    public sealed class Swarm
    {
        const int N = Rules.Planets, Parts = 8, Part = N / Parts;
        public readonly Planet[] All = new Planet[N];

        /// <summary>What has come out of the latest step, for each galaxy: how much its hole has eaten, how that felt, how many planets it has now, how many were thrown into its hole, how many it took from others, how many bounced off its halo. And of what the other god threw: how much heavier that made it, and how many it caught.</summary>
        public readonly float[] Ate = new float[Rules.Galaxies], Felt = new float[Rules.Galaxies], Struck = new float[Rules.Galaxies];
        public readonly int[] Count = new int[Rules.Galaxies], Hits = new int[Rules.Galaxies], Took = new int[Rules.Galaxies], Bounced = new int[Rules.Galaxies], Caught = new int[Rules.Galaxies];

        sealed class Tally
        {
            public readonly float[] Ate = new float[Rules.Galaxies], Felt = new float[Rules.Galaxies], Struck = new float[Rules.Galaxies];
            public readonly int[] Count = new int[Rules.Galaxies], Hits = new int[Rules.Galaxies], Took = new int[Rules.Galaxies], Bounced = new int[Rules.Galaxies], Caught = new int[Rules.Galaxies];
            public void Clear() { foreach (var a in new Array[] { Ate, Felt, Struck, Count, Hits, Took, Bounced, Caught }) Array.Clear(a, 0, a.Length); }
        }
        readonly Tally[] tallies = new Tally[Parts];

        /// <summary>A galaxy for the length of one step, with all that every planet asks for.</summary>
        struct Hole
        {
            public bool Alive, God, Halo;
            public float X, Z, VX, VZ, R, Out, Scale, Grip, Pull, Spin, Speed, AimX, AimZ, Wind;
            public int Into;
        }
        readonly Hole[] holes = new Hole[Rules.Galaxies];
        readonly float[] falls = new float[Rules.Galaxies], sine = new float[1024];
        readonly int[] held = new int[Rules.Gods];
        readonly Action<int> part;
        uint luck;
        int tick;
        float time;
        // The one that swallows everything
        bool ending; float endX, endZ, endR, endPull;

        public Swarm(int seed)
        {
            luck = (uint)seed * 2654435761u + 12345u;
            for (int i = 0; i < sine.Length; i++) sine[i] = (float)Math.Sin(i / 1024.0 * 2 * Math.PI);
            for (int i = 0; i < Parts; i++) tallies[i] = new Tally();
            part = Step;
            var h = new Heavens();
            Look(h);
            // Mixed, so that each part has some of all
            var whose = new sbyte[N];
            int n = 0;
            foreach (var g in h.G) for (int i = 0; i < g.Count; i++) whose[n++] = (sbyte)g.Id;
            for (int i = N - 1; i > 0; i--) { int k = (int)(Luck() * (i + 1)); (whose[i], whose[k]) = (whose[k], whose[i]); }
            for (int i = 0; i < N; i++)
            {
                ref Planet p = ref All[i];
                float u = Luck();
                p.Size = 0.075f + 0.09f * u * u + (Luck() < 0.02f ? 0.16f + 0.16f * Luck() : 0f);
                float round = (float)Math.Pow(Luck(), 0.72) * 10f;
                p.High = (Luck() + Luck() + Luck() - 1.5f) * (1.5f * (float)Math.Exp(-round / 4f) + 0.5f);
                Born(ref p, whose[i], round);
                Count[p.Own]++;
            }
            for (int i = 0; i < 40; i++) Step(h); // until the arms are there
        }

        /// <summary>From 0 to just under 1.</summary>
        float Luck() { luck ^= luck << 13; luck ^= luck >> 17; luck ^= luck << 5; return (luck >> 8) / 16777216f; }

        void Born(ref Planet p, int own, float round)
        {
            ref Hole g = ref holes[own];
            float a = Luck() * 6.2831853f, d = g.R + 0.7f + round * g.Scale, c = (float)Math.Cos(a), s = (float)Math.Sin(a), v = g.Spin * g.Speed / (float)Math.Sqrt(d + 1.6f);
            p.Own = (sbyte)own; p.By = -1; p.Mode = Mode.Orbit; p.Round = round; p.Falls = false; p.Age = 0f;
            p.X = g.X + c * d; p.Y = p.High; p.Z = g.Z + s * d;
            p.VX = g.VX - s * v; p.VY = 0f; p.VZ = g.VZ + c * v;
        }

        void Look(Heavens h)
        {
            for (int i = 0; i < holes.Length; i++)
            {
                var g = h.G[i];
                holes[i] = new Hole
                {
                    Alive = g.Alive, God = g.God, Halo = g.Has(Power.Halo), X = g.At.x, Z = g.At.y, VX = g.V.x, VZ = g.V.y, R = g.R, Out = g.Out, Scale = g.Scale, Grip = g.Grip, Pull = g.Pull,
                    Spin = g.Spin, Speed = 13.5f * (g.Has(Power.Swift) ? Rules.SwiftSpin : 1f), AimX = g.Aim.x, AimZ = g.Aim.y, Wind = g.Wind, Into = g.Into,
                };
            }
            time = h.Time;
            var end = h.Crunch;
            ending = end != null;
            if (ending) { endX = end.At.x; endZ = end.At.y; endR = end.R; endPull = 30f + h.Since * 60f; }
        }

        /// <summary>
        /// Planets leave a god's hands, or their power goes to work on the planets. h: right after the step it happened in. late: how many
        /// seconds ago that was, on the joiner's machine; what was thrown is that much further already.
        /// </summary>
        public void Happen(Heavens h, in Moment m, float late = 0f)
        {
            if (m.Kind == Ev.Throw) Throw(h.G[m.Who], m.N / 100f, late);
            else if (m.Kind == Ev.Cast && m.N == (int)Power.White) White(h.G[m.Who]);
            else if (m.Kind == Ev.Cast && m.N == (int)Power.Quake) Quake(h.G[1 - m.Who]);
        }

        void Throw(Galaxy g, float wind, float late)
        {
            float fast = (Rules.Throw + Rules.ThrowMore * wind) * (g.Has(Power.Swift) ? Rules.SwiftThrow : 1f);
            late = Mathf.Clamp(late, 0f, 0.25f);
            for (int i = 0; i < N; i++)
            {
                ref Planet p = ref All[i];
                if (p.Mode != Mode.Held || p.Own != g.Id) continue;
                float a = (Luck() - 0.5f) * 2f * Rules.Spread, c = (float)Math.Cos(a), s = (float)Math.Sin(a), v = fast * (0.86f + 0.22f * Luck());
                Fling(ref p, g.Id, (g.Aim.x * c - g.Aim.y * s) * v, (Luck() - 0.4f) * 1.4f, (g.Aim.x * s + g.Aim.y * c) * v);
                p.X += p.VX * late; p.Z += p.VZ * late; p.Age = late;
            }
            held[g.Id] = 0;
        }

        /// <summary>
        /// Where what a god holds would fly if they let go now, in steps of this many seconds: the way of its middle, with the same pull and
        /// brakes as every planet's in Step. It ends in a hole. Returns how many points there are, and which galaxy's hole it ends in, or -1.
        /// </summary>
        public static int Foresee(Heavens h, int who, Vector2[] into, float each, out int ends)
        {
            const float dt = 1f / 120f;
            var g = h.G[who];
            Vector2 p = g.At + g.Aim * (g.Out + 2.4f), v = g.Aim * (g.Speed * 0.97f);
            ends = -1;
            float age = 0f;
            for (int n = 0; n < into.Length; n++)
            {
                into[n] = p;
                for (float left = each; left > 0.0001f; left -= dt)
                {
                    age += dt;
                    foreach (var o in h.G)
                    {
                        bool mine = o == g;
                        if (!o.Alive || mine && age < 0.5f) continue;
                        var to = p - o.At;
                        float d = to.magnitude + 1e-4f;
                        if (d < (mine ? o.R : o.R * Rules.HitWide + Rules.HitMore)) { ends = o.Id; into[n] = o.At; return n + 1; }
                        v -= to * (o.Pull / (d * d + 6f) * dt / d);
                        if (d >= o.Out + 1.2f) continue;
                        if (o.Has(Power.Halo) && !mine) { float toward = Vector2.Dot(v, to) / d; if (toward < 0f) v -= to * (1.9f * toward / d); }
                        else v *= 1f - dt * Rules.Brake;
                    }
                    p += v * dt;
                }
            }
            return into.Length;
        }

        static void Fling(ref Planet p, int by, float x, float y, float z) { p.Mode = Mode.Fly; p.By = (sbyte)by; p.Age = 0f; p.Falls = false; p.VX = x; p.VY = y; p.VZ = z; }

        void White(Galaxy g)
        {
            int made = 0;
            for (int i = 0; i < N && made < Rules.WhiteSpits; i++)
            {
                ref Planet p = ref All[i];
                if (p.Mode != Mode.Gone) continue;
                float a = Luck() * 6.2831853f, v = 13f + 9f * Luck(), c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                made++;
                Fling(ref p, g.Id, c * v, 5f * Luck(), s * v);
                p.Own = (sbyte)g.Id;
                p.X = g.At.x + c * g.R * 1.4f; p.Y = 0f; p.Z = g.At.y + s * g.R * 1.4f;
            }
        }

        void Quake(Galaxy g)
        {
            for (int i = 0; i < N; i++)
            {
                ref Planet p = ref All[i];
                if (p.Own != g.Id || p.Mode != Mode.Orbit || Luck() >= Rules.Shakes) continue;
                float x = p.X - g.At.x, z = p.Z - g.At.y, v = (9f + 8f * Luck()) / ((float)Math.Sqrt(x * x + z * z) + 0.01f);
                Fling(ref p, -1, p.VX + x * v, 3f * Luck(), p.VZ + z * v);
            }
        }

        /// <summary>Planets gather in front of a god who winds up. If that came to nothing, they go back.</summary>
        void Gather(Galaxy g)
        {
            if (g.Wind > 0f)
                for (int c = 0, want = Mathf.Min(g.Wants, held[g.Id] + 120); c < 2400 && held[g.Id] < want; c++)
                {
                    ref Planet p = ref All[(int)(Luck() * N)];
                    if (p.Own != g.Id || p.Mode != Mode.Orbit) continue;
                    if ((p.X - g.At.x) * g.Aim.x + (p.Z - g.At.y) * g.Aim.y < 0f && Luck() < 0.7f) continue;
                    p.Mode = Mode.Held; p.Age = 0f; p.Falls = false; held[g.Id]++;
                }
            else if (held[g.Id] > 0)
            {
                held[g.Id] = 0;
                for (int i = 0; i < N; i++) if (All[i].Mode == Mode.Held && All[i].Own == g.Id) { All[i].Mode = Mode.Orbit; All[i].Round = 10f; }
            }
        }

        /// <summary>Some planets don't hold on and fall in, more of them the heavier the hole is.</summary>
        void Drop(Galaxy g)
        {
            falls[g.Id] += Count[g.Id] * (Rules.Falls + g.Mass * Rules.FallsMore + (g.Has(Power.Famine) ? Rules.FallsFamine : 0f)) * Rules.Dt * (g.God ? 1f : Rules.StrayFalls);
            for (int c = 0; c < 400 && falls[g.Id] >= 1f; c++)
            {
                ref Planet p = ref All[(int)(Luck() * N)];
                if (p.Own != g.Id || p.Mode != Mode.Orbit || p.Falls || p.Round >= 1f + 9f * Luck()) continue;
                p.Falls = true; falls[g.Id]--;
            }
        }

        /// <summary>One step, right after that of the galaxies.</summary>
        public void Step(Heavens h)
        {
            tick++;
            Look(h);
            if (!h.Over) foreach (var g in h.G) if (g.Alive) { if (g.God) Gather(g); Drop(g); }
            Parallel.For(0, Parts, part);
            for (int k = 0; k < Rules.Galaxies; k++)
            {
                Ate[k] = Felt[k] = Struck[k] = 0f; Count[k] = Hits[k] = Took[k] = Bounced[k] = Caught[k] = 0;
                foreach (var t in tallies) { Ate[k] += t.Ate[k]; Felt[k] += t.Felt[k]; Struck[k] += t.Struck[k]; Count[k] += t.Count[k]; Hits[k] += t.Hits[k]; Took[k] += t.Took[k]; Bounced[k] += t.Bounced[k]; Caught[k] += t.Caught[k]; }
            }
        }

        /// <summary>For the host: what all this means for the galaxies.</summary>
        public void Tell(Heavens h) { for (int k = 0; k < Rules.Galaxies; k++) h.Feed(k, Ate[k], Felt[k], Count[k]); }

        static void Eat(ref Planet p, Tally t, int by, bool hot)
        {
            p.Mode = Mode.Gone; p.Y = -999f;
            t.Ate[by] += p.Size * Rules.Feeds * (hot ? Rules.Hot : 1f);
            t.Felt[by] += hot ? 0.02f : 0.003f;
            if (hot) t.Hits[by]++;
        }

        void Join(ref Planet p, int own, float d) { p.Mode = Mode.Orbit; p.Own = (sbyte)own; p.Falls = false; p.Round = Math.Min(10.5f, Math.Max(0f, (d - holes[own].R - 0.7f) / holes[own].Scale)); }

        void Step(int which)
        {
            const float dt = Rules.Dt;
            var tally = tallies[which];
            tally.Clear();
            float k4 = 1f - (float)Math.Exp(-dt * 4f), k9 = 1f - (float)Math.Exp(-dt * 9f);
            var hs = holes;
            for (int i = which * Part, last = i + Part; i < last; i++)
            {
                ref Planet p = ref All[i];
                if (p.Mode == Mode.Gone) continue;
                float x = p.X, z = p.Z;
                if (p.Mode == Mode.Orbit)
                {
                    if (!hs[p.Own].Alive) { p.Own = (sbyte)hs[p.Own].Into; if (!hs[p.Own].Alive) p.Own = (sbyte)Math.Max(0, hs[p.Own].Into); p.Round = 10f; }
                    int own = p.Own;
                    float dx = x - hs[own].X, dz = z - hs[own].Z, r = (float)Math.Sqrt(dx * dx + dz * dz) + 1e-4f;
                    if (r < hs[own].R * 0.92f && !ending) { Eat(ref p, tally, own, false); continue; }
                    if ((i + tick & 3) == 0) // whoever pulls harder gets it
                    {
                        float mine = hs[own].Alive ? hs[own].Grip / (r * r) : 0f;
                        for (int o = 0; o < hs.Length; o++)
                        {
                            if (o == own || !hs[o].Alive || !hs[o].God && hs[own].God) continue; // the small ones never take from a god
                            float ex = x - hs[o].X, ez = z - hs[o].Z, d2 = ex * ex + ez * ez, reach = hs[o].Out + 1.5f;
                            if (d2 >= reach * reach || hs[o].Grip <= mine * 1.12f * d2) continue;
                            r = (float)Math.Sqrt(d2) + 1e-4f;
                            Join(ref p, o, r);
                            tally.Took[o]++;
                            own = o; dx = ex; dz = ez;
                            break;
                        }
                    }
                    ref Hole g = ref hs[own];
                    tally.Count[own]++;
                    if (p.Falls) p.Round -= dt * 3f; else if (p.Round > 10f) p.Round -= dt * 0.5f;
                    float want = g.R + 0.7f + p.Round * g.Scale, ux = dx / r, uz = dz / r;
                    // Two arms: they bunch up there because they are slower in them
                    int q = (int)Math.Floor((r / (g.Scale + 0.15f) * 0.55f - time * 0.7f) * 162.97466f) & 1023;
                    float arm = (ux * ux - uz * uz) * sine[q + 256 & 1023] - 2f * ux * uz * g.Spin * sine[q];
                    float v = g.Spin * g.Speed / (float)Math.Sqrt(r + 1.6f) * (1f - 0.42f * arm), back = (want - r) * 2.4f, k = p.Falls ? k9 : r > want + 3f ? k4 * 0.5f : k4;
                    p.VX += (g.VX - uz * v + ux * back - p.VX) * k; p.VZ += (g.VZ + ux * v + uz * back - p.VZ) * k;
                    p.VY += ((p.High * (0.4f + 0.6f * g.Scale) - p.Y) * 14f - p.VY * 5f) * dt;
                }
                else if (p.Mode == Mode.Held)
                {
                    ref Hole g = ref hs[p.Own];
                    tally.Count[p.Own]++;
                    p.Age += dt;
                    double w = i * 2.399 + time * (5 + i % 7);
                    float e = i * 0.618f, far = 0.5f + 1.5f * (e - (float)Math.Floor(e)) * (0.6f + g.Wind), at = g.Out + 2.4f;
                    float tx = g.X + g.AimX * at + (float)Math.Cos(w) * far, ty = 1.5f + (float)Math.Sin(w * 0.7 + i) * far * 0.8f, tz = g.Z + g.AimZ * at + (float)Math.Sin(w) * far;
                    p.VX += ((tx - x) * 7f + g.VX - p.VX) * k9; p.VY += ((ty - p.Y) * 7f - p.VY) * k9; p.VZ += ((tz - z) * 7f + g.VZ - p.VZ) * k9;
                }
                else
                {
                    p.Age += dt;
                    bool there = false;
                    for (int o = 0; o < hs.Length; o++)
                    {
                        ref Hole g = ref hs[o];
                        bool mine = p.By == o;
                        if (!g.Alive || mine && p.Age < 0.5f) continue;
                        float dx = x - g.X, dz = z - g.Z, d2 = dx * dx + dz * dz, d = (float)Math.Sqrt(d2) + 1e-4f;
                        if (d < (mine ? g.R : g.R * Rules.HitWide + Rules.HitMore) && !ending) { if (p.By == 1 - o) tally.Struck[o] += p.Size * Rules.Feeds * Rules.Hot; Eat(ref p, tally, o, !mine); break; }
                        float f = g.Pull / (d2 + 6f) * dt / d;
                        p.VX -= dx * f; p.VZ -= dz * f;
                        if (d >= g.Out + 1.2f) continue;
                        if (g.Halo && !mine)
                        {
                            float into = (p.VX * dx + p.VZ * dz) / d;
                            if (into < 0f) { p.VX -= 1.9f * into * dx / d; p.VZ -= 1.9f * into * dz / d; p.By = (sbyte)o; p.Age = 0f; tally.Bounced[o]++; }
                            continue;
                        }
                        float s = 1f - dt * Rules.Brake;
                        p.VX *= s; p.VZ *= s;
                        float rx = p.VX - g.VX, rz = p.VZ - g.VZ;
                        if (rx * rx + rz * rz >= Rules.Catch * Rules.Catch && p.Age <= 5f) continue;
                        Join(ref p, o, d);
                        if (!mine) tally.Took[o]++;
                        if (p.By == 1 - o) tally.Caught[o]++;
                        tally.Count[o]++;
                        there = true;
                        break;
                    }
                    if (p.Mode == Mode.Gone) continue;
                    if (!there)
                    {
                        if (Math.Abs(x) > Rules.W + 2f) p.VX -= Math.Sign(x) * 60f * dt;
                        if (Math.Abs(z) > Rules.H + 3f) p.VZ -= Math.Sign(z) * 60f * dt;
                        float s = 1f - dt * (p.Age > 1.6f ? 0.7f : 0.05f);
                        p.VX *= s; p.VZ *= s;
                        p.VY += (-p.Y * 5f - p.VY * 1.5f) * dt;
                    }
                }
                if (ending)
                {
                    float dx = endX - x, dz = endZ - z, d = (float)Math.Sqrt(dx * dx + dz * dz) + 0.1f;
                    if (d < endR) { p.Mode = Mode.Gone; p.Y = -999f; continue; }
                    float f = endPull * dt / d;
                    p.VX += (dx - dz * 0.5f) * f; p.VZ += (dz + dx * 0.5f) * f;
                }
                p.X = x + p.VX * dt; p.Y += p.VY * dt; p.Z = z + p.VZ * dt;
            }
        }

        /// <summary>
        /// For the joiner, whose planets go their own ways after a while: where a galaxy has more than the host says, some that are close to
        /// the hole go in, and where it has fewer, some that are gone come back at the rim. A few in each step, so that nobody sees it.
        /// </summary>
        public void Match(Heavens h)
        {
            if (h.Over) return;
            for (int k = 0; k < Rules.Galaxies; k++)
            {
                var g = h.G[k];
                if (!g.Alive) continue;
                int off = g.Count - Count[k], slack = 12 + g.Count / 200;
                if (Math.Abs(off) <= slack) continue;
                int left = Math.Min(60, 1 + Math.Abs(off) / 12);
                for (int c = 0; c < 1500 && left > 0; c++)
                {
                    ref Planet p = ref All[(int)(Luck() * N)];
                    if (off < 0) { if (p.Own != k || p.Mode != Mode.Orbit || p.Round > 3f && c < 1000) continue; p.Mode = Mode.Gone; p.Y = -999f; Count[k]--; left--; }
                    else { if (p.Mode != Mode.Gone) continue; Born(ref p, k, 9f + 1.5f * Luck()); Count[k]++; left--; }
                }
            }
        }
    }
}
