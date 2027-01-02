using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tapes.Sim
{
    /// <summary>
    /// The computer. It records one of its own lines, really running it. Copying, it plays the tape again, a little off, and falls where
    /// it gets a move wrong. How often that is, goes by how good it is and how worn the tape.
    /// </summary>
    public sealed class Brain : IPuppet
    {
        readonly System.Random dice;
        readonly float skill;
        readonly List<string> used = new List<string>();
        Driver driver;
        int turn = -1;
        float yaw, pitch;
        bool placed;

        /// <param name="skill">0 is easy, 1 is hard.</param>
        public Brain(float skill, int seed) { this.skill = skill; dice = new System.Random(seed); }

        float Any() => (float)dice.NextDouble();

        /// <summary>What it presses in the next step.</summary>
        public Stick Think(Match g, int who)
        {
            var s = new Stick();
            if (g.Phase == Phase.Record && g.Recorder == who)
            {
                if (turn != g.Turn) { turn = g.Turn; driver = new Driver(Pick(g.Turn)); }
                if (g.Running) s = driver.Think(g.Runner);
            }
            // The camera: after them, never quite there
            var to = Match.Towards(g.Man, g.Runner.At);
            if (!placed || !g.Running) { yaw = to.x; pitch = to.y; placed = true; }
            float lag = 1f - Mathf.Exp(-Mathf.Lerp(2.6f, 7f, skill) * Rules.Frame);
            yaw += Mathf.DeltaAngle(yaw, to.x) * lag; pitch += (to.y - pitch) * lag;
            s.Yaw = yaw; s.Pitch = Mathf.Clamp(pitch, -Stick.Highest, Stick.Highest);
            return s;
        }

        Line Pick(int turn)
        {
            int hard = Mathf.Clamp((turn >> 1) + (skill > 0.7f ? 1 : skill < 0.3f ? -1 : 0), 0, 2);
            var pool = new List<Line>();
            for (int want = hard; pool.Count == 0 && want >= 0; want--) foreach (var l in Line.All) if (l.Hard == want && !used.Contains(l.Name)) pool.Add(l);
            if (pool.Count == 0) { foreach (var l in Line.All) if (!used.Contains(l.Name)) pool.Add(l); }
            if (pool.Count == 0) { used.Clear(); pool.AddRange(Line.All); }
            var one = pool[dice.Next(pool.Count)];
            used.Add(one.Name);
            return one;
        }

        // ---------------------------------------------------------------- copying

        readonly Grade[] plan = new Grade[Reel.Most];
        float t, clock, sway, offX, offZ;
        bool fallen;
        int fell;
        Frame down;
        float floor;

        void IPuppet.Start(Match g)
        {
            float miss = Rules.Miss[g.Wear] * (skill < 0.5f ? Mathf.Lerp(1.6f, 1f, skill * 2f) : Mathf.Lerp(1f, 0.5f, skill * 2f - 1f));
            for (int i = 0; i < g.Reel.Count; i++)
            {
                float q = Any();
                plan[i] = q < miss * Rules.Trouble[(int)g.Reel.Moves[i].Kind] ? Grade.Missed : q < miss * 2f ? Grade.Sloppy : q < miss * 2f + 0.33f ? Grade.Good : Grade.Perfect;
            }
            t = 0f; clock = -0.35f; sway = 0f; fallen = false; offX = Any() * 9f; offZ = Any() * 9f;
        }

        Frame Show(Reel reel, float at)
        {
            var f = reel.At(Mathf.RoundToInt(Mathf.Max(0f, at) / Rules.Frame));
            sway += ((f.Mode == Mode.Run || f.Mode == Mode.Slide ? 1f : 0f) - sway) * 0.08f;
            float x = f.At.x + Mathf.Sin(t * 0.9f + offX) * 0.35f * sway, z = f.At.z + Mathf.Sin(t * 0.7f + offZ) * 0.35f * sway;
            if (Yard.Free(x, f.At.y + 0.02f, z)) { f.At.x = x; f.At.z = z; }
            if (at < 0f) { f.Mode = Mode.Run; f.Vel = Vector3.zero; }
            return f;
        }

        /// <summary>How far on the tape it is, for the ghost.</summary>
        public float Clock => clock;

        bool IPuppet.Go(Match g)
        {
            var c = g.Copy; var reel = g.Reel;
            t += Rules.Frame;
            c.Step++; c.Watched++; c.Line += 0.85f;
            c.Behind = c.Step * Rules.Frame - (clock + Rules.Lead);
            if (fallen)
            {
                down.Since += Rules.Frame; down.Vel.y -= Rules.Gravity * Rules.Frame;
                float x = down.At.x + down.Vel.x * Rules.Frame, z = down.At.z + down.Vel.z * Rules.Frame;
                if (Yard.Free(x, Mathf.Max(floor, down.At.y) + 0.02f, z, 0.6f)) { down.At.x = x; down.At.z = z; floor = Yard.Floor(x, z, Mathf.Max(floor, down.At.y)); }
                down.At.y = Mathf.Max(floor, down.At.y + down.Vel.y * Rules.Frame); down.Vel.x *= 0.94f; down.Vel.z *= 0.94f;
                if (down.Since <= Rules.BailTime) { g.Runner.Pose(down); return false; }
                var (move, step) = reel.After(fell);
                for (int i = fell + 1; i < move; i++) c.Give(i, Grade.Missed);
                clock = step * Rules.Frame; fallen = false;
                g.Say(Ev.Next, 8);
            }
            clock += Rules.Frame;
            int n = c.Next;
            if (n < reel.Count && clock >= reel.Moves[n].T)
            {
                c.Give(n, plan[n]);
                if (plan[n] == Grade.Missed)
                {
                    down = Show(reel, clock);
                    down.Mode = Mode.Bail; down.Since = 0f; down.Flip = -1f; down.Vel = new Vector3(down.Vel.x * 0.4f, Mathf.Min(down.Vel.y, 1f), down.Vel.z * 0.4f);
                    floor = Yard.Floor(down.At.x, down.At.z, down.At.y + 0.2f); fell = n; fallen = true;
                    g.Say(Ev.Bail);
                    g.Runner.Pose(down);
                    return false;
                }
                g.Say(Ev.Made, (int)reel.Moves[n].Kind);
            }
            g.Runner.Pose(Show(reel, clock));
            return clock > reel.Seconds + 0.3f;
        }
    }

    /// <summary>
    /// A way through the yard that the computer knows. A point is x, z and what to do there: j jump and hold, k jump again, h let go, s slide,
    /// r roll when landing, f, b, d front, back and side flip. A number in front waits that long first.
    /// </summary>
    public sealed class Line
    {
        public string Name;
        /// <summary>0 to 2.</summary>
        public int Hard;
        public (float X, float Z, string Do)[] Way;

        public static readonly Line[] All =
        {
            new Line { Name = "Lunch break", Hard = 0, Way = new[] { (5f, -9.6f, "j"), (5f, -4.6f, "j"), (5.6f, 0.2f, "s"), (5.8f, 7.5f, "j .1f"), (5.8f, 12.6f, "") } },
            new Line { Name = "Detention", Hard = 0, Way = new[] { (-13.4f, -11f, ""), (-13.4f, -5.4f, "j"), (-13.4f, -3.2f, "j"), (-13.4f, 1f, ""), (-13.4f, 5.5f, "j .12f .7r"), (-13f, 9f, "") } },
            new Line { Name = "Flat bar", Hard = 0, Way = new[] { (-1.5f, -11.2f, ""), (-3.2f, -9.6f, "j"), (-11.2f, -9.6f, ""), (-16f, -8.6f, ""), (-19f, -4.4f, "j"), (-19f, 0.9f, "j"), (-19f, 5f, "s"), (-19f, 8.6f, "") } },
            new Line { Name = "Art class", Hard = 1, Way = new[] { (-3.9f, -8.6f, ""), (-4.35f, -6.4f, "j"), (-4.4f, -0.6f, "k"), (-2f, 3f, ""), (-1.95f, 9.2f, "h"), (-1.9f, 10.4f, ""), (-1.9f, 12f, "j .1b"), (-1.9f, 13.6f, "") } },
            new Line { Name = "Fire drill", Hard = 1, Way = new[] { (6f, -12f, ""), (5.2f, -9.6f, "j"), (4.6f, -4.6f, "j"), (0.6f, -0.6f, ""), (-0.55f, 0.9f, "j"), (-0.6f, 7f, "k"), (2.6f, 10f, "h"), (6f, 11f, ""), (8.6f, 13.8f, "j"), (8.6f, 16.6f, "h"), (9.5f, 16.6f, "j .1f"), (15.2f, 16.4f, ""), (18f, 13f, "") } },
            new Line { Name = "Hall pass", Hard = 2, Way = new[] { (-13.4f, -11f, ""), (-13.4f, -5.4f, "j"), (-13.4f, -3.2f, "j"), (-13.4f, 5.6f, "j"), (-13.4f, 12f, "h"), (-13.4f, 15.4f, ""), (-12.4f, 17.2f, "j"), (-6f, 17.6f, "h"), (2f, 16.4f, ""), (3.7f, 16.4f, "j .1f .7r"), (9f, 12.6f, "") } },
            new Line { Name = "Skip day", Hard = 2, Way = new[] { (14f, -11f, ""), (17.4f, -10.2f, "j"), (20f, -10.2f, "h"), (20.1f, -6.8f, "j .5h"), (20.1f, -0.6f, "j"), (20.1f, 5.6f, "h"), (16.9f, 5.6f, "j"), (9f, 5.6f, "h"), (6.9f, 6.6f, ""), (6.7f, 4.9f, "s"), (6.6f, 0f, ""), (6.4f, -1.6f, "") } },
        };
    }

    /// <summary>Runs a line, pressing one step at a time.</summary>
    public sealed class Driver
    {
        readonly Line line;
        readonly List<(int Step, char Do)> queue = new List<(int, char)>();
        int at;
        bool hold, set;
        float roll, over, fromX, fromZ;
        Stick was;

        public Driver(Line line) { this.line = line; }

        public Stick Think(Runner r)
        {
            var s = new Stick();
            if (!set) { set = true; fromX = r.At.x; fromZ = r.At.z; }
            while (at < line.Way.Length)
            {
                var p = line.Way[at];
                float lx = p.X - fromX, lz = p.Z - fromZ, len = Mathf.Max(0.01f, Mathf.Sqrt(lx * lx + lz * lz));
                if (((p.X - r.At.x) * lx + (p.Z - r.At.z) * lz) / len > 0.12f) break;
                foreach (string part in p.Do.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    float wait = part.Length > 1 ? float.Parse(part.Substring(0, part.Length - 1), System.Globalization.CultureInfo.InvariantCulture) : 0f;
                    queue.Add((r.Step + Mathf.RoundToInt(wait / Rules.Frame), part[part.Length - 1]));
                }
                fromX = p.X; fromZ = p.Z; at++;
            }
            if (at < line.Way.Length)
            {
                var p = line.Way[at];
                s.Move = new Vector2(p.X - r.At.x, p.Z - r.At.z).normalized;
            }
            else over += Rules.Frame;
            bool again = false;
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].Step > r.Step) continue;
                switch (queue[i].Do)
                {
                    case 'j': case 'k': again = hold && was.Jump; hold = true; break;
                    case 'h': hold = false; break;
                    case 's': s.Slide = true; break;
                    case 'r': roll = 1.4f; break;
                    case 'f': s.Flip = true; s.Which = 1; break;
                    case 'b': s.Flip = true; s.Which = 2; break;
                    default: s.Flip = true; s.Which = 3; break;
                }
                if (again) { hold = false; s.Jump = false; queue[i] = (r.Step + 1, 'j'); break; } // let go for a step first
                queue.RemoveAt(i--);
            }
            roll -= Rules.Frame;
            if (roll > 0f && r.Mode == Mode.Air && r.Vel.y < 0f && r.At.y - Yard.Floor(r.At.x, r.At.z, r.At.y) < 1f && !was.Slide) s.Slide = true;
            s.Jump = hold;
            s.Stop = at >= line.Way.Length && over > 0.7f && !was.Stop;
            was = s;
            return s;
        }

        /// <summary>A whole tape at once, for tests and for the picture on the menu.</summary>
        public static Reel Shoot(Line line, Runner r = null)
        {
            r = r ?? new Runner();
            var d = new Driver(line); var reel = new Reel(); var was = new Stick();
            r.Reset(Yard.Start, 0f); r.Step = 0;
            for (bool stop = false; !(stop && r.Mode == Mode.Run) && reel.Seconds < Rules.Tape + 2f && !reel.Bailed;)
            {
                var s = Stick.Unpack(d.Think(r).Pack());
                r.Go(Match.Of(s, was)); reel.Add(r);
                stop |= s.Stop; was = s;
            }
            return reel;
        }
    }
}
