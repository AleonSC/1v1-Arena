using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fall.Sim
{
    /// <summary>A full row that is about to go. Along: 0 along x, 1 along z. At: which one of those.</summary>
    public struct Row { public int Along, Y, At; public float Left; }

    /// <summary>A block somebody has kicked.</summary>
    public struct Crack { public int Cell, Kicks; public float Left; }

    /// <summary>
    /// Blockfall: two people at the bottom of a pit into which blocks fall, faster and faster. Whoever is still standing wins.
    /// Nothing in here knows about scenes, cameras or the network.
    /// </summary>
    public sealed class FallSim
    {
        public const int Kept = 24;
        const float Fine = 1f / 120f;

        public readonly Pit Pit = new Pit();
        public readonly Runner[] Runners = { new Runner(), new Runner() };
        /// <summary>What is on its way down, lowest first.</summary>
        public readonly List<Body> Bodies = new List<Body>();
        public readonly List<Row> Rows = new List<Row>();
        public readonly List<Crack> Cracks = new List<Crack>();

        public float Time;
        public int Level = 1, Lines;
        /// <summary>How far through the current beat, 0 to 1.</summary>
        public float Beat;
        /// <summary>0: still going, 1 or 2: that player has won, 3: neither.</summary>
        public int Outcome;

        public bool HasGold;
        public Vector3 Gold;
        float goldWait = Rules.GoldFirst;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random dice;
        readonly List<int> bag = new List<int>(), shapes = new List<int>();
        readonly int[] tops = new int[Pit.Wide * Pit.Wide], plan = new int[Pit.Wide * Pit.Wide];
        readonly float[] crushed = { -1f, -1f };
        readonly bool[] aimHeld = new bool[2], shoveHeld = new bool[2];
        readonly List<Body> landed = new List<Body>();
        int nextId;
        float wait = 0.6f;
        double beats, fallen; // whole beats so far, and how many blocks everything has come down

        public FallSim(int seed)
        {
            dice = new System.Random(seed);
            for (int i = 0; i < 2; i++)
            {
                Runners[i].At = new Vector3(i == 0 ? -5f : 5f, 0f, i == 0 ? -1f : 1f);
                Runners[i].Yaw = i == 0 ? 90f : -90f;
                Runners[i].Grounded = true;
            }
            Lay();
            for (int i = 0; i < 6; i++) Send(-1, 5 + i * 2);
            Pit.Foresee(Bodies, tops);
        }

        /// <summary>Seconds until a body is `room` blocks above the top of the column its block i is over. It says nothing about loose blocks that wait for others.</summary>
        public static float Until(Body m, int i, int top, float room, float beat, float through)
        {
            float far = Mathf.Max(0f, m.Y + m.Ys[i] - top - room);
            if (m.Loose) return Mathf.Sqrt(m.Speed * m.Speed + 2f * far * Rules.LooseFall / Rules.Cell) / (Rules.LooseFall / Rules.Cell) - m.Speed / (Rules.LooseFall / Rules.Cell);
            return m.Slam ? m.Wait + far * Rules.Cell / Rules.SlamSpeed : Clock.Until(far, through, beat);
        }

        /// <summary>The height every column will have once all that is in the air has landed.</summary>
        public int[] Tops => tops;

        float Chance => (float)dice.NextDouble();

        void Say(Happening kind, int who, Vector3 at, Vector3 way = default, int what = 0) =>
            Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way };

        // ---------------------------------------------------------------- the start

        /// <summary>A few pieces lie there already: something to climb on. Both halves of the pit are the same, turned round.</summary>
        void Lay()
        {
            for (int n = 0, tries = 0; n < 4 && tries < 200; tries++)
            {
                int shape = Shape();
                var ways = Shapes.All[shape];
                var p = ways[dice.Next(ways.Length)];
                int x = dice.Next(Pit.Wide - p.Wide + 1), z = dice.Next(Pit.Wide / 2 - Math.Min(p.Deep, 4) + 1);
                if (p.High > 3) continue;
                bool fits = true;
                for (int i = 0; i < 4; i++)
                {
                    int a = x + p.X[i], c = z + p.Z[i];
                    fits &= c < Pit.Wide / 2 && Pit.Top[c * Pit.Wide + a] == 0 && !(a <= 2 && c >= 2);
                    if (p.Y[i] > 0) { bool held = false; for (int k = 0; k < 4; k++) held |= p.X[k] == p.X[i] && p.Z[k] == p.Z[i] && p.Y[k] == p.Y[i] - 1; fits &= held; }
                }
                if (!fits) continue;
                n++;
                for (int i = 0; i < 4; i++)
                {
                    int a = x + p.X[i], c = z + p.Z[i], v = Pit.Rubble;
                    Pit.Put(a, p.Y[i], c, v);
                    Pit.Put(Pit.Wide - 1 - a, p.Y[i], Pit.Wide - 1 - c, v);
                }
            }
        }

        /// <summary>The next shape: all seven come up before any of them comes again.</summary>
        int Shape()
        {
            if (shapes.Count == 0) for (int i = 0; i < Shapes.Count; i++) shapes.Insert(dice.Next(shapes.Count + 1), i);
            int s = shapes[shapes.Count - 1];
            shapes.RemoveAt(shapes.Count - 1);
            return s;
        }

        // ---------------------------------------------------------------- one step

        /// <summary>Before the start nothing moves.</summary>
        public void Idle(float dt) => Time = 0f;

        public void Step(Pad a, Pad b, float dt)
        {
            int parts = Mathf.Max(1, Mathf.RoundToInt(dt / Fine));
            for (int i = 0; i < parts; i++)
            {
                Tick(a, b, dt / parts);
                a.Jump = b.Jump = false;
                a.Look = b.Look = Vector2.zero;
            }
        }

        void Tick(Pad a, Pad b, float dt)
        {
            Time += dt;
            bool over = Outcome != 0;
            if (over) { a = b = default; }
            for (int i = 0; i < 2; i++)
            {
                var r = Runners[i];
                if (r.Dead) continue;
                var look = i == 0 ? a.Look : b.Look;
                r.Yaw = Geo.Wrap(r.Yaw + look.x);
                r.Pitch = Mathf.Clamp(r.Pitch + look.y, -Rules.LookDown, Rules.LookUp);
            }
            if (!over)
            {
                int level = Rules.LevelAt(Time);
                if (level > Level) { Level = level; Say(Happening.Level, 2, Vector3.zero, default, Level); }
                Descend(dt);
            }
            else foreach (var m in Bodies) m.Moved = 0f; // it all hangs still
            for (int i = 0; i < 2; i++)
            {
                var r = Runners[i];
                if (r.Dead) continue;
                Tell(i, r.Settle(Pit, Bodies, dt, over));
                if (!r.Dead) continue;
                crushed[i] = Time;
                Say(Happening.Crushed, i, r.At);
            }
            Settle();
            Flash(dt);
            for (int i = 0; i < 2; i++)
            {
                var r = Runners[i];
                if (r.Dead) continue;
                var pad = i == 0 ? a : b;
                Tell(i, r.Step(Pit, Bodies, pad, dt));
                if (over) continue;
                Hands(i, pad);
                Roof(i, dt);
            }
            Apart();
            for (int i = Cracks.Count - 1; i >= 0; i--)
            {
                var c = Cracks[i];
                c.Left -= dt;
                if (c.Left <= 0f || Pit.Cells[c.Cell] == 0) Cracks.RemoveAt(i); else Cracks[i] = c;
            }
            if (over) return;
            Pit.Foresee(Bodies, tops);
            Shine(dt);
            if ((wait -= dt) <= 0f) { wait += Rules.Between(Level); Next(); }
            Judge();
        }

        void Tell(int who, Runner.Did did)
        {
            if (did == Runner.Did.Nothing) return;
            var r = Runners[who];
            if ((did & Runner.Did.Jump) != 0) Say(Happening.Jumped, who, r.At);
            if ((did & Runner.Did.Kick) != 0) Say(Happening.Kicked, who, r.At + Vector3.up * 0.5f);
            if ((did & Runner.Did.Climb) != 0) Say(Happening.Climbed, who, r.At + Vector3.up);
            if ((did & Runner.Did.Dash) != 0) Say(Happening.Dashed, who, r.At, r.Going);
            if ((did & Runner.Did.Touch) != 0 && r.Impact > 4f) Say(Happening.Touched, who, r.At, new Vector3(0f, -r.Impact, 0f));
            if ((did & Runner.Did.Close) != 0 && Time - close[who] > 0.5f) { close[who] = Time; Say(Happening.Close, who, r.At); }
        }
        readonly float[] close = { -9f, -9f };

        void Judge()
        {
            bool a = crushed[0] >= 0f, b = crushed[1] >= 0f;
            if (!a && !b) return;
            if (a && b) Outcome = 3;
            else if (Time - Mathf.Max(crushed[0], crushed[1]) > Rules.Together) Outcome = a ? 2 : 1;
        }

        // ---------------------------------------------------------------- falling

        /// <summary>Everything in the air moves, lowest first, and stops on what is underneath.</summary>
        void Descend(float dt)
        {
            float beat = Rules.Beat(Level);
            Beat += dt / beat;
            bool struck = false;
            while (Beat >= 1f) { Beat -= 1f; beats++; struck = true; }
            // Measured from the start, so that all of them stay in step even when the beat gets quicker half way through one.
            float moved = Mathf.Max(0f, (float)(beats + Rules.Ease(Beat, beat) - fallen));
            fallen += moved;
            if (struck) Steer();

            Bodies.Sort((p, q) => p.Y != q.Y ? p.Y.CompareTo(q.Y) : p.Id.CompareTo(q.Id));
            for (int n = 0; n < Bodies.Count; n++)
            {
                var m = Lowest(n);
                m.Moved = 0f;
                if (m.Wait > 0f) { m.Wait -= dt; if (m.Wait <= 0f) { m.Wait = 0f; Lift(m); } continue; }
                float want;
                if (m.Loose) { m.Speed = Mathf.Min(m.Speed + Rules.LooseFall / Rules.Cell * dt, Rules.LooseMost / Rules.Cell); want = m.Speed * dt; }
                else want = m.Slam ? Rules.SlamSpeed / Rules.Cell * dt : moved;

                float gap = 1e9f;
                Body under = null;
                for (int i = 0; i < m.Count; i++) gap = Mathf.Min(gap, m.Y + m.Ys[i] - Pit.Under((m.Z + m.Zs[i]) * Pit.Wide + m.X + m.Xs[i], m.Y + m.Ys[i]));
                for (int k = 0; k < n; k++)
                {
                    var o = Bodies[k];
                    if (o.Wait > 0f) continue;
                    float g = Gap(m, o);
                    if (g < gap) { gap = g; under = o; }
                }
                gap = Mathf.Max(0f, gap);
                if (gap <= want + 1e-3f)
                {
                    m.Moved = -gap;
                    if (under == null || under.Down) { m.Down = true; m.Y = Mathf.Round(m.Y - gap); m.Speed = want / dt; continue; }
                    // A called piece takes along whatever is in its way.
                    if (m.Slam && !under.Loose) { under.Slam = true; if (under.Owner < 0) under.Owner = m.Owner; }
                    m.Speed = under.Speed;
                }
                else m.Moved = -want;
                m.Y += m.Moved;
            }
        }

        /// <summary>
        /// The next one to move, from number n on, and puts it there. It's the lowest, unless pieces are hooked into each other so
        /// that part of a higher one is right underneath it: then that one goes first.
        /// </summary>
        Body Lowest(int n)
        {
            for (int j = n; j < Bodies.Count; j++)
            {
                var m = Bodies[j];
                bool free = true;
                if (!m.Loose) for (int i = n; i < Bodies.Count && free && Bodies[i].Y < m.Y + 3f; i++) free = i == j || Gap(m, Bodies[i]) >= 1f;
                if (!free) continue;
                if (j > n) { Bodies.RemoveAt(j); Bodies.Insert(n, m); }
                return m;
            }
            return Bodies[n];
        }

        /// <summary>How far up something is above something else, or a lot if it isn't above it at all.</summary>
        static float Gap(Body up, Body low)
        {
            float gap = 1e9f;
            if (up.X > low.X + 3 || low.X > up.X + 3 || up.Z > low.Z + 3 || low.Z > up.Z + 3) return gap;
            for (int i = 0; i < up.Count; i++)
                for (int k = 0; k < low.Count; k++)
                {
                    if (up.X + up.Xs[i] != low.X + low.Xs[k] || up.Z + up.Zs[i] != low.Z + low.Zs[k]) continue;
                    float g = up.Y + up.Ys[i] - (low.Y + low.Ys[k] + 1);
                    if (g > -0.6f) gap = Mathf.Min(gap, g);
                }
            return gap;
        }

        /// <summary>On the beat, pieces that are still high up move one block sideways, towards wherever they mean to go.</summary>
        void Steer()
        {
            float beat = Rules.Beat(Level);
            foreach (var m in Bodies)
            {
                if (m.Loose || m.Set || m.Wait > 0f) continue;
                if (m.Slam || (m.Y - m.Land) * beat < Rules.Commit) { m.Set = true; continue; }
                if (m.Hunts >= 0) Chase(m);
                int dx = Math.Sign(m.GoalX - m.X), dz = Math.Sign(m.GoalZ - m.Z);
                if (dx == 0 && dz == 0) continue;
                if (dx != 0 && dz != 0) { if (Math.Abs(m.GoalX - m.X) >= Math.Abs(m.GoalZ - m.Z)) dz = 0; else dx = 0; }
                if (Free(m, m.X + dx, m.Z + dz)) { m.X += dx; m.Z += dz; }
            }
        }

        void Chase(Body m)
        {
            var r = Runners[m.Hunts];
            var at = r.At + Geo.Flat(r.Going) * 0.25f;
            var p = m.Pose;
            int x = Mathf.Clamp(Pit.Column(at.x) - p.X[1], 0, Pit.Wide - p.Wide), z = Mathf.Clamp(Pit.Column(at.z) - p.Z[1], 0, Pit.Wide - p.Deep);
            // Not onto a tower: that only makes it higher.
            if (Pit.Rest(p.X, p.Y, p.Z, 4, x, z, Pit.Top) > Mean + 3f) { if (m.GoalX < 0) Fit(m); return; }
            m.GoalX = x; m.GoalZ = z;
        }

        /// <summary>How high the pile is on average, in blocks.</summary>
        float Mean { get { int sum = 0; foreach (int t in Pit.Top) sum += t; return (float)sum / Pit.Top.Length; } }

        /// <summary>Is there room for a piece one over, with nobody standing on it or right there?</summary>
        bool Free(Body m, int x, int z)
        {
            var p = m.Pose;
            if (x < 0 || z < 0 || x + p.Wide > Pit.Wide || z + p.Deep > Pit.Wide) return false;
            for (int i = 0; i < 4; i++)
            {
                float y = m.Y + p.Y[i];
                int a = x + p.X[i], c = z + p.Z[i];
                if (y < Pit.Top[c * Pit.Wide + a]) return false;
                foreach (var o in Bodies)
                {
                    if (o == m || o.Wait > 0f) continue;
                    for (int k = 0; k < o.Count; k++) if (o.X + o.Xs[k] == a && o.Z + o.Zs[k] == c && Mathf.Abs(o.Y + o.Ys[k] - y) < 0.999f) return false;
                }
                foreach (var r in Runners)
                    if (Mathf.Abs(r.At.x - Pit.Middle(a)) < 2.5f && Mathf.Abs(r.At.z - Pit.Middle(c)) < 2.5f && r.At.y > (y - 1f) * Rules.Cell && r.At.y < (y + 1.5f) * Rules.Cell) return false;
            }
            return true;
        }

        /// <summary>What has come to rest becomes part of the pile.</summary>
        void Settle()
        {
            landed.Clear();
            for (int n = Bodies.Count - 1; n >= 0; n--) if (Bodies[n].Down) { landed.Add(Bodies[n]); Bodies.RemoveAt(n); }
            for (int n = landed.Count - 1; n >= 0; n--)
            {
                var m = landed[n];
                int y = Mathf.RoundToInt(m.Y);
                var mid = Vector3.zero;
                for (int i = 0; i < m.Count; i++)
                {
                    int x = m.X + m.Xs[i], z = m.Z + m.Zs[i];
                    Pit.Put(x, y + m.Ys[i], z, m.Loose ? m.Value : Pit.Value(m.Shape, m.Pose, i));
                    mid += new Vector3(Pit.Middle(x), y * Rules.Cell, Pit.Middle(z)) / m.Count;
                }
                Say(m.Loose ? Happening.Dropped : Happening.Landed, m.Owner >= 0 ? m.Owner : 2, mid, new Vector3(0f, -m.Speed * Rules.Cell, 0f), m.Color);
            }
            if (landed.Count > 0) Look();
        }

        // ---------------------------------------------------------------- full rows

        void Look()
        {
            int filled = 0;
            for (int y = 0; y < Pit.High; y++)
            {
                bool any = false;
                for (int i = 0; i < Pit.Wide && !any; i++) any = Pit.Cells[Pit.At(i, y, 0)] != 0 || Pit.Cells[Pit.At(0, y, i)] != 0;
                if (!any) continue;
                for (int along = 0; along < 2; along++)
                    for (int at = 0; at < Pit.Wide; at++)
                    {
                        if (!Pit.Full(along, y, at) || Rows.Exists(r => r.Along == along && r.Y == y && r.At == at)) continue;
                        Rows.Add(new Row { Along = along, Y = y, At = at, Left = Rules.FlashTime });
                        filled++;
                    }
            }
            if (filled > 0) Say(Happening.Filled, 2, RowMiddle(Rows[Rows.Count - 1]), default, filled);
        }

        static Vector3 RowMiddle(Row r) => new Vector3(r.Along == 0 ? 0f : Pit.Middle(r.At), (r.Y + 0.5f) * Rules.Cell, r.Along == 0 ? Pit.Middle(r.At) : 0f);

        void Flash(float dt)
        {
            int gone = 0;
            var at = Vector3.zero;
            for (int n = 0; n < Rows.Count; n++)
            {
                var r = Rows[n];
                r.Left -= dt;
                Rows[n] = r;
                // Kicked out or fallen apart in the meantime?
                if (!Pit.Full(r.Along, r.Y, r.At)) { Rows.RemoveAt(n--); continue; }
                if (r.Left <= 0f) { gone++; at = RowMiddle(r); }
            }
            if (gone == 0) return;
            // Everything whose time has come goes at once: rows can cross.
            for (int c = 0; c < plan.Length; c++) plan[c] = -1;
            foreach (var r in Rows)
            {
                if (r.Left > 0f) continue;
                for (int i = 0; i < Pit.Wide; i++)
                {
                    int x = r.Along == 0 ? i : r.At, z = r.Along == 0 ? r.At : i, c = z * Pit.Wide + x;
                    if (Pit.Cells[Pit.At(x, r.Y, z)] != 0) Pit.Take(x, r.Y, z);
                    if (plan[c] < 0 || plan[c] > r.Y) plan[c] = r.Y;
                }
            }
            Rows.RemoveAll(r => r.Left <= 0f);
            for (int c = 0; c < plan.Length; c++) if (plan[c] >= 0) Loosen(c % Pit.Wide, plan[c], c / Pit.Wide);
            Lines += gone;
            Say(Happening.Cleared, 2, at, default, gone);
        }

        /// <summary>Everything in a column from some height up starts to fall.</summary>
        void Loosen(int x, int from, int z)
        {
            for (int y = from; y < Pit.High; y++)
            {
                if (Pit.Cells[Pit.At(x, y, z)] == 0) continue;
                int color = Pit.Take(x, y, z);
                Bodies.Add(new Body { Id = nextId++, X = x, Y = y, Z = z, Value = (ushort)color, Set = true });
            }
        }

        // ---------------------------------------------------------------- new pieces

        void Next()
        {
            if (bag.Count == 0)
            {
                for (int i = 0; i < Rules.Hunters; i++) { bag.Insert(dice.Next(bag.Count + 1), 0); bag.Insert(dice.Next(bag.Count + 1), 1); }
                for (int i = 0; i < Rules.Builders; i++) bag.Insert(dice.Next(bag.Count + 1), -1);
            }
            int who = bag[bag.Count - 1];
            bag.RemoveAt(bag.Count - 1);
            Send(who, 0);
        }

        /// <summary>A piece turns up. hunts: whom it is after, or -1 for one that wants to fill rows. at: how high, or 0 for as high as usual.</summary>
        void Send(int hunts, int at)
        {
            var m = new Body { Id = nextId++, Shape = Shape(), Hunts = hunts, GoalX = -1 };
            var ways = Shapes.All[m.Shape];
            if (hunts >= 0)
            {
                // Lying flat it covers the most ground.
                m.Way = dice.Next(ways.Length);
                if (!ways[m.Way].Flat && Chance < 0.6f) m.Way = dice.Next(ways.Length);
                Chase(m);
            }
            else Fit(m);
            var p = m.Pose;
            // It starts a little to the side if there's time to get there.
            int off = at == 0 && Level < 6 ? 2 : at == 0 && Level < 9 ? 1 : 0;
            m.X = Mathf.Clamp(m.GoalX + dice.Next(-off, off + 1), 0, Pit.Wide - p.Wide);
            m.Z = Mathf.Clamp(m.GoalZ + dice.Next(-off, off + 1), 0, Pit.Wide - p.Deep);
            m.Y = at > 0 ? at : Mathf.Max(Rules.From, Pit.Highest + Rules.Clear);
            foreach (var o in Bodies)
                for (int i = 0; i < 4; i++)
                    for (int k = 0; k < o.Count; k++)
                        if (o.X + o.Xs[k] == m.X + p.X[i] && o.Z + o.Zs[k] == m.Z + p.Z[i]) m.Y = Mathf.Max(m.Y, Mathf.Ceil(o.Y + o.Ys[k] + 1 - p.Y[i]));
            // In step with the beat, like all the others.
            m.Y = Mathf.Ceil(m.Y) + (float)(1.0 - fallen % 1.0) % 1f;
            Bodies.Add(m);
            Pit.Foresee(Bodies, tops);
        }

        /// <summary>Finds the place where a piece fills rows best and leaves the fewest holes: what a decent player of the old game would do.</summary>
        void Fit(Body m)
        {
            float best = float.MaxValue;
            var ways = Shapes.All[m.Shape];
            float sum = 0f;
            foreach (int t in tops) sum += t;
            sum /= tops.Length;
            for (int w = 0; w < ways.Length; w++)
            {
                var p = ways[w];
                for (int z = 0; z + p.Deep <= Pit.Wide; z++)
                    for (int x = 0; x + p.Wide <= Pit.Wide; x++)
                    {
                        int y = Pit.Rest(p.X, p.Y, p.Z, 4, x, z, tops);
                        float cost = Chance * 1.2f;
                        for (int i = 0; i < 4; i++)
                        {
                            int a = x + p.X[i], c = z + p.Z[i], h = y + p.Y[i];
                            float over = Mathf.Max(0f, h - sum);
                            cost += over * over * 0.9f + h * 0.5f;
                            bool under = false;
                            for (int k = 0; k < 4; k++) under |= p.X[k] == p.X[i] && p.Z[k] == p.Z[i] && p.Y[k] < p.Y[i];
                            if (!under) cost += (h - tops[c * Pit.Wide + a]) * 3.5f;
                            // Rows it helps along: the fuller, the better.
                            int along = 0, across = 0;
                            for (int q = 0; q < Pit.Wide; q++) { if (Pit.Solid(q, h, c)) along++; if (Pit.Solid(a, h, q)) across++; }
                            cost -= (along * along + across * across) * 0.075f;
                        }
                        if (cost >= best) continue;
                        best = cost;
                        m.Way = w; m.GoalX = x; m.GoalZ = z;
                    }
            }
        }

        // ---------------------------------------------------------------- the gold block

        void Shine(float dt)
        {
            if (!HasGold)
            {
                if ((goldWait -= dt) > 0f) return;
                // Somewhere free, as far from the one as from the other.
                float best = float.MaxValue;
                int column = -1;
                for (int c = 0; c < tops.Length; c++)
                {
                    if (tops[c] != Pit.Top[c]) continue; // something is coming down there
                    var p = new Vector3(Pit.Middle(c % Pit.Wide), Pit.Top[c] * Rules.Cell, Pit.Middle(c / Pit.Wide));
                    float a = (p - Runners[0].At).magnitude, b = (p - Runners[1].At).magnitude, cost = Mathf.Abs(a - b) + Chance * 2f + Mathf.Max(0f, 5f - Mathf.Min(a, b)) * 2f;
                    if (cost < best) { best = cost; column = c; }
                }
                if (column < 0) return;
                HasGold = true;
                Gold = new Vector3(Pit.Middle(column % Pit.Wide), Pit.Top[column] * Rules.Cell, Pit.Middle(column / Pit.Wide));
                Say(Happening.Gold, 2, Gold);
                return;
            }
            int x = Pit.Column(Gold.x), z = Pit.Column(Gold.z);
            float ground = Pit.Top[z * Pit.Wide + x] * Rules.Cell;
            bool squashed = ground > Gold.y + 0.1f;
            foreach (var m in Bodies)
                for (int i = 0; i < m.Count && !squashed; i++) squashed = m.Wait <= 0f && m.X + m.Xs[i] == x && m.Z + m.Zs[i] == z && (m.Y + m.Ys[i]) * Rules.Cell < Gold.y + 0.7f && (m.Y + m.Ys[i] + 1) * Rules.Cell > Gold.y;
            if (squashed) { HasGold = false; goldWait = Rules.GoldEvery * 0.6f; Say(Happening.Squashed, 2, Gold); return; }
            Gold.y = Mathf.MoveTowards(Gold.y, ground, 14f * dt);
            int first = dice.Next(2); // both at once: one of them, by chance
            for (int k = 0; k < 2; k++)
            {
                int i = k ^ first;
                var r = Runners[i];
                if (r.Dead || r.Holds >= 0 || (r.At + Vector3.up * 0.6f - (Gold + Vector3.up * 0.6f)).magnitude > Rules.GoldReach) continue;
                HasGold = false; goldWait = Rules.GoldEvery;
                r.Holds = dice.Next(Shapes.Count);
                Say(Happening.Taken, i, Gold, default, r.Holds + 1);
                return;
            }
        }

        // ---------------------------------------------------------------- what the players do

        void Hands(int who, Pad pad)
        {
            Runner r = Runners[who], foe = Runners[1 - who];
            bool pressed = pad.Shove && !shoveHeld[who];
            shoveHeld[who] = pad.Shove;

            // Aiming a piece, and letting go.
            bool aiming = pad.Aim && r.Holds >= 0;
            if (aiming) Aim(r);
            else if (r.Aiming && aimHeld[who] && r.Holds >= 0) Call(who);
            r.Aiming = aiming;
            aimHeld[who] = pad.Aim;

            if (!pressed || r.ShoveWait > 0f || r.Climb > 0f) return;
            r.ShoveWait = Rules.ShoveEvery; r.SinceShove = 0f;
            var to = foe.Chest - r.Chest;
            float far = to.magnitude;
            var level = Geo.Flat(to);
            level = level.sqrMagnitude < 1e-4f ? Geo.Ahead(r.Yaw) : level.normalized;
            bool clear = !Pit.Look(r.Chest, to / Mathf.Max(far, 1e-3f), Mathf.Max(0f, far - 0.3f), out _, out _);
            if (!foe.Dead && far < Rules.ShoveReach && Mathf.Abs(to.y) < 1.5f && Vector3.Dot(level, Geo.Ahead(r.Yaw)) > Rules.ShoveWide && clear)
            {
                foe.Going = level * (Rules.ShoveOut + (r.DashLeft > 0f ? 4f : 0f)) + Vector3.up * Rules.ShoveUp;
                foe.Grounded = false; foe.Stagger = Rules.Stagger; foe.SinceShoved = 0f; foe.DashLeft = 0f;
                Say(Happening.Shoved, 1 - who, foe.Chest, foe.Going);
                return;
            }
            if (Pit.Look(r.Eye, r.Look, Rules.KickReach + 0.3f, out var hit, out var at) && hit.y < Pit.High) Kick(who, hit, at);
            else Say(Happening.Whiffed, who, r.Chest + r.Look * 0.8f);
        }

        void Kick(int who, Vector3Int hit, Vector3 at)
        {
            int cell = Pit.At(hit.x, hit.y, hit.z), n = Cracks.FindIndex(c => c.Cell == cell), kicks = n < 0 ? 1 : Cracks[n].Kicks + 1;
            if (kicks < Rules.Kicks)
            {
                var c = new Crack { Cell = cell, Kicks = kicks, Left = 7f };
                if (n >= 0) Cracks[n] = c; else Cracks.Add(c);
                Say(Happening.Cracked, who, at, Runners[who].Look, kicks);
                return;
            }
            if (n >= 0) Cracks.RemoveAt(n);
            int color = Pit.Take(hit.x, hit.y, hit.z);
            Loosen(hit.x, hit.y + 1, hit.z);
            Say(Happening.Broke, who, new Vector3(Pit.Middle(hit.x), (hit.y + 0.5f) * Rules.Cell, Pit.Middle(hit.z)), Runners[who].Look, color);
        }

        /// <summary>The way each shape lies when it is called: flat, the long side across.</summary>
        static int FlatWay(int shape, float yaw)
        {
            int turn = Mathf.RoundToInt(Mathf.Repeat(yaw, 360f) / 90f), n = 0, flats = 0;
            var ways = Shapes.All[shape];
            foreach (var p in ways) if (p.Flat) flats++;
            for (int i = 0; i < ways.Length; i++) if (ways[i].Flat && n++ == turn % flats) return i;
            return 0;
        }

        /// <summary>Where on the pile they are looking.</summary>
        void Aim(Runner r)
        {
            Pit.Look(r.Eye, r.Look, Rules.AimFar, out _, out var end);
            if (Pit.Look(end, Vector3.down, 0.2f, out _, out _) == false && Pit.Look(r.Eye, r.Look, Rules.AimFar, out var hit, out _))
            {
                // The side of a block: the piece goes on top of it.
                end = new Vector3(Pit.Middle(hit.x), 0f, Pit.Middle(hit.z));
            }
            r.AimWay = FlatWay(r.Holds, r.Yaw);
            var p = Shapes.All[r.Holds][r.AimWay];
            r.AimX = Mathf.Clamp(Mathf.FloorToInt((end.x + Rules.Half) / Rules.Cell - (p.Wide - 1) * 0.5f), 0, Pit.Wide - p.Wide);
            r.AimZ = Mathf.Clamp(Mathf.FloorToInt((end.z + Rules.Half) / Rules.Cell - (p.Deep - 1) * 0.5f), 0, Pit.Wide - p.Deep);
        }

        void Call(int who)
        {
            var r = Runners[who];
            var m = new Body { Id = nextId++, Shape = r.Holds, Way = r.AimWay, X = r.AimX, Z = r.AimZ, GoalX = r.AimX, GoalZ = r.AimZ, Owner = who, Slam = true, Set = true, Wait = Rules.SlamWait };
            var p = m.Pose;
            Lift(m);
            Bodies.Add(m);
            r.Holds = -1;
            Say(Happening.Called, who, new Vector3(Pit.Side(m.X) + p.Wide, tops[m.Z * Pit.Wide + m.X] * Rules.Cell, Pit.Side(m.Z) + p.Deep), default, m.Shape + 1);
        }

        /// <summary>Puts a called piece above whatever else is falling there: once when it's called, and again when it starts.</summary>
        void Lift(Body m)
        {
            var p = m.Pose;
            m.Y = Mathf.Max(Rules.From, Pit.Highest + Rules.Clear);
            foreach (var o in Bodies)
                for (int i = 0; i < 4 && o != m; i++)
                    for (int k = 0; k < o.Count; k++)
                        if (o.X + o.Xs[k] == m.X + p.X[i] && o.Z + o.Zs[k] == m.Z + p.Z[i]) m.Y = Mathf.Max(m.Y, o.Y + o.Ys[k] + 1 - p.Y[i]);
        }

        /// <summary>Nobody gets to sit this out: a roof over somebody's head doesn't hold for long.</summary>
        void Roof(int who, float dt)
        {
            var r = Runners[who];
            int x = Pit.Column(r.At.x), z = Pit.Column(r.At.z), y = Mathf.FloorToInt((r.At.y + 0.1f) / Rules.Cell), roof = -1;
            for (int h = y + 1; h < Pit.Top[z * Pit.Wide + x] && roof < 0; h++) if (Pit.Cells[Pit.At(x, h, z)] != 0) roof = h;
            r.Sealed = roof >= 0 && !Open(x, y, z);
            r.Roof = roof < 0 ? Mathf.Max(0f, r.Roof - 2.5f * dt) : r.Roof + dt;
            if (roof < 0 || r.Roof < Rules.Hide) return;
            r.Roof = 0f;
            Say(Happening.Roof, who, new Vector3(Pit.Middle(x), roof * Rules.Cell, Pit.Middle(z)));
            Loosen(x, roof, z);
        }

        readonly bool[] seen = new bool[Pit.Size];
        readonly Queue<int> next = new Queue<int>();
        /// <summary>Is there a way from here to somewhere under the open sky, without going up more than two blocks at once?</summary>
        bool Open(int x, int y, int z)
        {
            Array.Clear(seen, 0, seen.Length);
            next.Clear();
            next.Enqueue(Pit.At(x, y, z));
            seen[Pit.At(x, y, z)] = true;
            while (next.Count > 0)
            {
                int n = next.Dequeue(), a = n % Pit.Wide, c = n / Pit.Wide % Pit.Wide, h = n / (Pit.Wide * Pit.Wide);
                if (Pit.Top[c * Pit.Wide + a] <= h) return true;
                for (int i = 0; i < 4; i++)
                {
                    int p = a + (int)Runner.Ways[i].x, q = c + (int)Runner.Ways[i].z, to = h;
                    if (!Pit.Inside(p, q)) continue;
                    while (Pit.Solid(p, to, q) && to <= h + 2 && !Pit.Solid(a, to + 1, c)) to++;
                    if (Pit.Solid(p, to, q)) continue;
                    while (to > 0 && !Pit.Solid(p, to - 1, q)) to--;
                    if (to > h + 2 || seen[Pit.At(p, to, q)]) continue;
                    seen[Pit.At(p, to, q)] = true;
                    next.Enqueue(Pit.At(p, to, q));
                }
            }
            return false;
        }

        /// <summary>They can't walk through each other.</summary>
        void Apart()
        {
            Runner a = Runners[0], b = Runners[1];
            if (a.Dead || b.Dead || Mathf.Abs(a.At.y - b.At.y) > 1.5f) return;
            var d = Geo.Flat(b.At - a.At);
            float far = Mathf.Sqrt(Vector3.Dot(d, d)), need = Rules.Slim * 2.1f;
            if (far >= need) return;
            d = far < 1e-3f ? Vector3.right : d / far;
            a.Push(Pit, Bodies, d * (-(need - far) * 0.5f)); b.Push(Pit, Bodies, d * ((need - far) * 0.5f));
        }
    }
}
