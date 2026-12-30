using System;
using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Eight-ball: how balls roll, slide, spin and bounce, the rules, and somebody to play against. Metres and seconds: x along the
    /// table, y across it, seen from above. Where that is in the garage: see On and Way. The table's numbers are those of Art/Den/pooltable.py.
    /// </summary>
    public sealed class Pool
    {
        /// <summary>Half of the cloth between the cushions, how big a ball is, and how far the cushions stay clear of the corners and of the middle pockets.</summary>
        public const float HalfLong = 0.99f, HalfWide = 0.495f, Ball = 0.0286f;
        const float Cut = 0.085f, Side = 0.066f, Deep = 0.052f, Gravity = 9.81f;
        /// <summary>How high the cloth is.</summary>
        public const float High = 0.74f;
        /// <summary>The line behind which it's broken from, and the spot for the eight.</summary>
        public const float Head = -HalfLong / 2f, Foot = HalfLong / 2f;
        public const int Balls = 16, Eight = 8;

        public struct Hole { public float X, Y, R; }
        public static readonly Hole[] Holes = MakeHoles();
        static readonly Vector4[] edges = MakeEdges();

        const double Slide = 0.2, Roll = 0.011, Twist = 0.044, Bounce = 0.95, Rubber = 0.76, Grip = 0.14, R = Ball;

        static Hole[] MakeHoles()
        {
            var all = new List<Hole>();
            foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) all.Add(new Hole { X = a * (HalfLong + 0.022f), Y = b * (HalfWide + 0.022f), R = 0.062f });
            foreach (int b in new[] { -1, 1 }) all.Add(new Hole { X = 0f, Y = b * (HalfWide + 0.043f), R = 0.057f });
            return all.ToArray();
        }

        /// <summary>The cushions' noses, and how they bend away into the pockets.</summary>
        static Vector4[] MakeEdges()
        {
            var all = new List<Vector4>();
            float a = Deep / Mathf.Tan(52f * Mathf.Deg2Rad), b = Deep / Mathf.Tan(76f * Mathf.Deg2Rad);
            void Chain(params Vector2[] q) { for (int i = 0; i < 3; i++) all.Add(new Vector4(q[i].x, q[i].y, q[i + 1].x, q[i + 1].y)); }
            foreach (int s in new[] { -1, 1 })
            {
                foreach (int t in new[] { -1, 1 })
                    Chain(new Vector2(s * (HalfLong - Cut + a), t * (HalfWide + Deep)), new Vector2(s * (HalfLong - Cut), t * HalfWide), new Vector2(s * Side, t * HalfWide), new Vector2(s * (Side - b), t * (HalfWide + Deep)));
                Chain(new Vector2(s * (HalfLong + Deep), HalfWide - Cut + a), new Vector2(s * HalfLong, HalfWide - Cut), new Vector2(s * HalfLong, -HalfWide + Cut), new Vector2(s * (HalfLong + Deep), -HalfWide + Cut - a));
            }
            return all.ToArray();
        }

        /// <summary>Where a ball is, how fast it goes, and how it spins. Off: how far off from there it's shown, for whoever only hears about it: see PoolTable.</summary>
        public struct Body
        {
            public double X, Y, Vx, Vy, Wx, Wy, Wz;
            public bool Gone;
            public bool Moves => Vx != 0 || Vy != 0 || Wx != 0 || Wy != 0 || Wz != 0;
        }

        public enum Noise : byte { Ball, Rail, Pot, Still }
        public struct Heard { public Noise What; public float Hard; public int Ball, Hole; }

        /// <summary>What there's to say about the last shot.</summary>
        public enum Word : byte { None, CueIn, NothingHit, WrongBall, EightBack, EightDown, EightFoul, EightEarly, Solids, Stripes }

        public readonly Body[] At = new Body[Balls];
        /// <summary>Whose turn it is, and who has won, or -1.</summary>
        public int Turn, Winner = -1;
        /// <summary>What each of the two has to pot: 0 solids, 1 stripes, -1 that isn't settled yet.</summary>
        public readonly int[] Group = { -1, -1 };
        /// <summary>The cue ball may be put down somewhere else. And: it hasn't been broken yet.</summary>
        public bool Hand, Opening;
        /// <summary>The balls roll.</summary>
        public bool Moving;

        /// <summary>How the last shot ended: who shot, what there's to say, whether it was a foul, and whether they go on.</summary>
        public int By;
        public Word Said;
        public bool Foul, Again;

        int hit;        // the first ball that the cue ball met, or -1
        uint potted;    // a bit for each, in this shot
        int firstPot;   // the first of them that somebody could want, or -1
        double left;    // time that hasn't been worked out yet

        System.Random dice;

        public Pool(int? seed = null) { dice = seed.HasValue ? new System.Random(seed.Value) : new System.Random(); Rack(0); }

        /// <summary>0 solids, 1 stripes, 2 the eight, -1 the cue ball.</summary>
        public static int Kind(int n) => n == 0 ? -1 : n == Eight ? 2 : n > Eight ? 1 : 0;

        double Roll01() => dice.NextDouble();

        void Shuffle(List<int> all) { for (int i = all.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); (all[i], all[j]) = (all[j], all[i]); } }

        /// <summary>All of them back on the table. first: who breaks.</summary>
        public void Rack(int first)
        {
            void Put(int n, double x, double y) => At[n] = new Body { X = x, Y = y };
            Put(0, Head, 0);
            var solids = new List<int> { 1, 2, 3, 4, 5, 6, 7 }; var stripes = new List<int> { 9, 10, 11, 12, 13, 14, 15 };
            Shuffle(solids); Shuffle(stripes);
            int Take(List<int> from) { int n = from[from.Count - 1]; from.RemoveAt(from.Count - 1); return n; }
            // The eight in the middle, and one of each in the corners.
            int one = Take(solids), two = Take(stripes);
            if (dice.Next(2) == 0) (one, two) = (two, one);
            solids.AddRange(stripes); Shuffle(solids);
            for (int i = 0, k = 0; i < 5; i++)
                for (int j = 0; j <= i; j++, k++)
                    Put(k == 4 ? Eight : k == 10 ? one : k == 14 ? two : Take(solids), Foot + i * R * 1.742, (j - i / 2.0) * R * 2.012 + (Roll01() - 0.5) * 2e-4);
            Turn = first; Winner = -1; Group[0] = Group[1] = -1; Hand = Opening = true; Moving = false; Foul = Again = false; Said = Word.None; By = first; left = 0;
        }

        /// <summary>The same table, to try something on.</summary>
        void Copy(Pool to)
        {
            Array.Copy(At, to.At, Balls);
            to.Turn = Turn; to.Winner = Winner; to.Group[0] = Group[0]; to.Group[1] = Group[1]; to.Hand = Hand; to.Opening = Opening; to.Moving = false; to.left = 0;
        }

        /// <summary>How many of theirs are still there.</summary>
        public int Left(int who)
        {
            if (Group[who] < 0) return 7;
            int n = 0;
            for (int i = 1; i < Balls; i++) if (!At[i].Gone && Kind(i) == Group[who]) n++;
            return n;
        }

        /// <summary>What whoever's turn it is may hit first.</summary>
        public bool Legal(int n)
        {
            if (n == 0) return false;
            if (Opening) return true;
            int own = Group[Turn];
            return own < 0 ? n != Eight : Left(Turn) > 0 ? Kind(n) == own : n == Eight;
        }

        /// <summary>way: which way, in radians. power: 0 to 1. sx, sy: where the tip meets the ball, -1 to 1, to the right and up.</summary>
        public void Strike(float way, float power, float sx = 0f, float sy = 0f)
        {
            double v = 0.3 + 6.6 * Math.Pow(Mathf.Clamp01(power), 1.5), dx = Math.Cos(way), dy = Math.Sin(way), spin = 2.5 * v / R * 0.45;
            ref var c = ref At[0];
            c.Vx = dx * v; c.Vy = dy * v; c.Wx = -dy * spin * sy; c.Wy = dx * spin * sy; c.Wz = spin * sx;
            hit = firstPot = -1; potted = 0; Moving = true; Hand = false; left = 0;
        }

        /// <summary>Goes on by so much time. heard: what there was to hear goes in there. judge: once everything lies still, it's worked out whose turn it is. h: the smallest step.</summary>
        public void Run(double dt, List<Heard> heard = null, bool judge = true, double h = 1.0 / 800)
        {
            left += dt;
            while (left >= h && Moving)
            {
                left -= h;
                if (Step(h, heard)) continue;
                if (judge) Settle(); else { left = 0; return; }
                heard?.Add(new Heard { What = Noise.Still });
            }
        }

        readonly int[] on = new int[Balls];

        bool Step(double h, List<Heard> heard)
        {
            bool any = false;
            int count = 0;
            for (int n = 0; n < Balls; n++) if (!At[n].Gone) on[count++] = n;
            for (int i = 0; i < count; i++)
            {
                ref var b = ref At[on[i]];
                if (!b.Moves) continue;
                // Where it touches the cloth it slides until it rolls.
                double ux = b.Vx - R * b.Wy, uy = b.Vy + R * b.Wx, u = Math.Sqrt(ux * ux + uy * uy), most = 3.5 * Slide * Gravity * h;
                if (u > 1e-3) { double k = Math.Min(1, most / u) / 3.5, ax = -ux * k, ay = -uy * k; b.Vx += ax; b.Vy += ay; b.Wx += 2.5 / R * ay; b.Wy -= 2.5 / R * ax; }
                if (u <= most) { double v = Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy), k = v > Roll * Gravity * h ? 1 - Roll * Gravity * h / v : 0; b.Vx *= k; b.Vy *= k; b.Wx = -b.Vy / R; b.Wy = b.Vx / R; }
                double t = 2.5 * Twist * Gravity / R * h;
                b.Wz = Math.Abs(b.Wz) > t ? b.Wz - Math.Sign(b.Wz) * t : 0;
                b.X += b.Vx * h; b.Y += b.Vy * h;
                any |= b.Vx != 0 || b.Vy != 0 || b.Wx != 0 || b.Wy != 0;
            }
            if (!any) { for (int i = 0; i < count; i++) At[on[i]].Wz = 0; return false; }

            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    ref var a = ref At[on[i]]; ref var b = ref At[on[j]];
                    double dx = b.X - a.X;
                    if (dx > 2 * R || dx < -2 * R) continue;
                    double dy = b.Y - a.Y, far = dx * dx + dy * dy;
                    if (far >= 4 * R * R || far < 1e-12) continue;
                    double d = Math.Sqrt(far), nx = dx / d, ny = dy / d, v = (a.Vx - b.Vx) * nx + (a.Vy - b.Vy) * ny, over = (2 * R - d) / 2;
                    a.X -= nx * over; a.Y -= ny * over; b.X += nx * over; b.Y += ny * over;
                    if (v <= 0) continue;
                    double k = v * (1 + Bounce) / 2;
                    a.Vx -= k * nx; a.Vy -= k * ny; b.Vx += k * nx; b.Vy += k * ny;
                    if (on[i] == 0 && hit < 0) hit = on[j];
                    if (v > 0.02) heard?.Add(new Heard { What = Noise.Ball, Hard = (float)v, Ball = on[j] });
                }

            for (int i = 0; i < count; i++)
            {
                int n = on[i];
                ref var b = ref At[n];
                if (b.Vx == 0 && b.Vy == 0 || Math.Abs(b.X) <= HalfLong - R - 0.001 && Math.Abs(b.Y) <= HalfWide - R - 0.001) continue;
                int hole = Fallen(b.X, b.Y);
                if (hole >= 0)
                {
                    heard?.Add(new Heard { What = Noise.Pot, Hard = (float)Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy), Ball = n, Hole = hole });
                    b.Gone = true; b.Vx = b.Vy = b.Wx = b.Wy = b.Wz = 0;
                    potted |= 1u << n;
                    if (firstPot < 0 && n != 0 && n != Eight) firstPot = n;
                    continue;
                }
                foreach (var e in edges)
                {
                    double ex = e.z - e.x, ey = e.w - e.y, t = Math.Min(1, Math.Max(0, ((b.X - e.x) * ex + (b.Y - e.y) * ey) / (ex * ex + ey * ey))), dx = b.X - e.x - ex * t, dy = b.Y - e.y - ey * t, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d >= R || d < 1e-9) continue;
                    double nx = dx / d, ny = dy / d, v = b.Vx * nx + b.Vy * ny;
                    b.X += nx * (R - d); b.Y += ny * (R - d);
                    if (v >= 0) continue;
                    double slip = -b.Vx * ny + b.Vy * nx - R * b.Wz, most = Grip * (1 + Rubber) * -v, j = Math.Max(-most, Math.Min(most, -slip * 2 / 7));
                    b.Vx -= (1 + Rubber) * v * nx + j * ny; b.Vy -= (1 + Rubber) * v * ny - j * nx;
                    b.Wz -= 2.5 * j / R; b.Wx *= 0.35; b.Wy *= 0.35;
                    if (v < -0.05) heard?.Add(new Heard { What = Noise.Rail, Hard = (float)-v, Ball = n });
                }
            }
            return true;
        }

        /// <summary>The pocket that a ball over there falls into, or -1. One that has hopped over a cushion counts as in, too.</summary>
        static int Fallen(double x, double y)
        {
            int nearest = 0;
            double least = 9;
            for (int i = 0; i < Holes.Length; i++)
            {
                double dx = x - Holes[i].X, dy = y - Holes[i].Y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < Holes[i].R) return i;
                if (d < least) { least = d; nearest = i; }
            }
            return Math.Abs(x) > HalfLong + 0.1 || Math.Abs(y) > HalfWide + 0.12 ? nearest : -1;
        }

        bool Potted(int n) => (potted >> n & 1) != 0;

        /// <summary>Everything lies still: whose turn is it now, and what's been won?</summary>
        void Settle()
        {
            int me = Turn, own = Group[me], theirs = 0;
            for (int n = 1; n < Balls; n++) if (Potted(n) && Kind(n) == own) theirs++;
            bool cue = Potted(0), eight = Potted(Eight), done = own >= 0 && Left(me) + theirs == 0, opening = Opening;
            Moving = Opening = false;
            By = me; Again = false; Said = Word.None;
            bool right = hit >= 0 && (opening || (own < 0 ? hit != Eight : done ? hit == Eight : Kind(hit) == own));
            Foul = cue || !right;
            if (Foul) Said = cue ? Word.CueIn : hit < 0 ? Word.NothingHit : Word.WrongBall;
            if (cue) Free(0, Head, 0f);
            if (eight)
            {
                if (opening) { Free(Eight, Foot, 0f); if (!Foul) Said = Word.EightBack; }
                else { Winner = done && !Foul ? me : 1 - me; Said = done && !Foul ? Word.EightDown : done ? Word.EightFoul : Word.EightEarly; return; }
            }
            if (!Foul && !opening && own < 0 && firstPot >= 0)
            {
                int kind = Kind(firstPot);
                Group[me] = kind; Group[1 - me] = 1 - kind;
                Said = kind == 1 ? Word.Stripes : Word.Solids;
            }
            if (!Foul)
            {
                if (Group[me] < 0) Again = firstPot >= 0;
                else for (int n = 1; n < Balls; n++) Again |= Potted(n) && Kind(n) == Group[me];
            }
            if (!Again) Turn = 1 - me;
            Hand = Foul;
        }

        /// <summary>There's room for the cue ball, or for that one. Before the break it stays behind the line.</summary>
        public bool Fits(float x, float y, int but = 0) => (!Opening || but != 0 || x <= Head + 1e-4f) && Clears(x, y, but);

        bool Clears(double x, double y, int but)
        {
            if (Math.Abs(x) > HalfLong - R + 1e-6 || Math.Abs(y) > HalfWide - R + 1e-6) return false;
            const double need = 2 * R + 5e-4;
            for (int n = 0; n < Balls; n++) if (n != but && !At[n].Gone && (At[n].X - x) * (At[n].X - x) + (At[n].Y - y) * (At[n].Y - y) <= need * need) return false;
            return true;
        }

        /// <summary>Back onto the table, as near to there as there's room.</summary>
        void Free(int n, float x, float y)
        {
            for (int k = 0; k < 400; k++)
            {
                double r = k * 0.003, a = k * 2.4, u = x + r * Math.Cos(a), v = y + r * Math.Sin(a);
                if (!Clears(u, v, n)) continue;
                At[n] = new Body { X = u, Y = v };
                return;
            }
            At[n] = new Body { X = x, Y = y };
        }

        /// <summary>Puts the cue ball there, if it's in hand and there's room.</summary>
        public bool Place(float x, float y)
        {
            x = Mathf.Clamp(x, Ball - HalfLong, Opening ? Head : HalfLong - Ball); y = Mathf.Clamp(y, Ball - HalfWide, HalfWide - Ball);
            if (!Hand || !Fits(x, y)) return false;
            At[0].X = x; At[0].Y = y;
            return true;
        }

        /// <summary>Where the cue ball gets to, and how far that is. Hit: the first ball it meets, or -1 for the cushion. That one goes off along Goes, with Full of the speed, and the cue ball along Turns, with Side of it.</summary>
        public struct Line { public Vector2 At, Goes, Turns; public float Far, Full, Side; public int Hit; }

        public Line Ahead(float way)
        {
            float dx = Mathf.Cos(way), dy = Mathf.Sin(way), cx = (float)At[0].X, cy = (float)At[0].Y;
            var line = new Line { Far = 9f, Hit = -1 };
            for (int n = 1; n < Balls; n++)
            {
                if (At[n].Gone) continue;
                float px = (float)At[n].X - cx, py = (float)At[n].Y - cy, t = px * dx + py * dy, off = px * px + py * py - t * t;
                if (t <= 0f || off >= 4f * Ball * Ball) continue;
                float q = t - Mathf.Sqrt(4f * Ball * Ball - off);
                if (q < line.Far) { line.Far = Mathf.Max(0f, q); line.Hit = n; }
            }
            float wall = Mathf.Min(Mathf.Abs(dx) > 1e-6f ? (Mathf.Sign(dx) * (HalfLong - Ball) - cx) / dx : 9f, Mathf.Abs(dy) > 1e-6f ? (Mathf.Sign(dy) * (HalfWide - Ball) - cy) / dy : 9f);
            if (wall < line.Far) { line.Far = Mathf.Max(0f, wall); line.Hit = -1; }
            line.At = new Vector2(cx + dx * line.Far, cy + dy * line.Far);
            if (line.Hit < 0) return line;
            line.Goes = new Vector2((float)At[line.Hit].X - line.At.x, (float)At[line.Hit].Y - line.At.y) / (2f * Ball);
            line.Full = dx * line.Goes.x + dy * line.Goes.y;
            Vector2 rest = new Vector2(dx, dy) - line.Goes * line.Full;
            line.Side = rest.magnitude;
            line.Turns = line.Side > 0.02f ? rest / line.Side : Vector2.zero;
            return line;
        }

        /// <summary>The nearest ball they may hit, as an angle: where the cue points when it's their turn.</summary>
        public float Toward(float now)
        {
            int best = -1;
            double least = 99;
            for (int n = 1; n < Balls; n++)
            {
                if (At[n].Gone || !Legal(n)) continue;
                double dx = At[n].X - At[0].X, dy = At[n].Y - At[0].Y, d = dx * dx + dy * dy;
                if (d < least) { least = d; best = n; }
            }
            return best < 0 ? now : (float)Math.Atan2(At[best].Y - At[0].Y, At[best].X - At[0].X);
        }

        // ------------------------------------------------------------------ in the garage

        /// <summary>A place on the table in the room, that high above the cloth. The table's x goes to the left there, and its y towards the camera.</summary>
        public static Vector3 On(double x, double y, float up = 0f) => new Vector3(Floor.PoolX - (float)x, High + up, Floor.PoolZ - (float)y);
        /// <summary>A way on the table, as a way in the room.</summary>
        public static Vector3 Way(float way) => new Vector3(-Mathf.Cos(way), 0f, -Mathf.Sin(way));
        /// <summary>A spot on the floor plan, by the table's own numbers.</summary>
        public static Vector2 Off(Vector3 p) => new Vector2(Floor.PoolX - p.x, Floor.PoolZ - p.z);
        /// <summary>Where a ball is in the room: its middle.</summary>
        public Vector3 Where(int n) => On(At[n].X, At[n].Y, Ball);

        // ------------------------------------------------------------------ somebody to play against

        public struct Shot { public float X, Y, Way, Power, Up, Ease, Worth; }

        /// <summary>
        /// What somebody with that much skill, 0 to 1, would do. Every shot that could work is tried out first, on a table of their own,
        /// one or two a frame (Step), or the picture would stand still for it.
        /// </summary>
        public sealed class Thinker
        {
            readonly Pool on, trial = new Pool(0);
            readonly float skill;
            readonly List<Shot> tries = new List<Shot>();
            readonly List<int> own = new List<int>();
            int next, wild;
            Shot best;
            bool any;
            public bool Done { get; private set; }
            /// <summary>What it has come up with. X, Y: where they put the cue ball, if it's in hand.</summary>
            public Shot Best => best;

            public Thinker(Pool on, float skill)
            {
                this.on = on; this.skill = skill;
                for (int n = 1; n < Balls; n++) if (!on.At[n].Gone && on.Legal(n)) own.Add(n);
                if (on.Opening) Break(); else Look();
            }

            float Roll(float a, float b) => a + (b - a) * (float)on.Roll01();
            float Shake() => (float)(on.Roll01() + on.Roll01() + on.Roll01() - 1.5) * (0.006f + 0.04f * (1f - skill) * (1f - skill));

            void Break()
            {
                float y = Roll(-0.15f, 0.15f);
                int front = 1;
                for (int n = 2; n < Balls; n++) if (on.At[n].X < on.At[front].X) front = n;
                best = new Shot { X = Head, Y = y, Way = Mathf.Atan2((float)on.At[front].Y - y, (float)on.At[front].X - Head) + Shake() * 0.4f, Power = 0.93f };
                Done = true;
            }

            bool Clear(float x0, float y0, float x1, float y1, int but)
            {
                float ex = x1 - x0, ey = y1 - y0, long_ = Mathf.Max(1e-9f, ex * ex + ey * ey);
                for (int n = 1; n < Balls; n++)
                {
                    if (n == but || on.At[n].Gone) continue;
                    float bx = (float)on.At[n].X - x0, by = (float)on.At[n].Y - y0, t = Mathf.Clamp01((bx * ex + by * ey) / long_);
                    bx -= ex * t; by -= ey * t;
                    if (bx * bx + by * by <= 4f * Ball * Ball * 0.96f) return false;
                }
                return true;
            }

            void Look()
            {
                var spots = new List<Vector2> { new Vector2((float)on.At[0].X, (float)on.At[0].Y) };
                for (int k = 0; on.Hand && k < 14; k++) { float x = Roll(-0.9f, 0.9f), y = Roll(-0.425f, 0.425f); if (on.Fits(x, y)) spots.Add(new Vector2(x, y)); }
                var all = new List<Shot>();
                foreach (var c in spots)
                    foreach (int n in own)
                        foreach (var q in Holes)
                        {
                            bool middle = q.X == 0f;
                            float bx = (float)on.At[n].X, by = (float)on.At[n].Y, hx = q.X * 0.985f, hy = q.Y * (middle ? 0.93f : 0.97f), d = Mathf.Sqrt((hx - bx) * (hx - bx) + (hy - by) * (hy - by)), nx = (hx - bx) / d, ny = (hy - by) / d;
                            float gx = bx - nx * 2f * Ball, gy = by - ny * 2f * Ball, far = Mathf.Max(1e-6f, Mathf.Sqrt((gx - c.x) * (gx - c.x) + (gy - c.y) * (gy - c.y))), full = ((gx - c.x) * nx + (gy - c.y) * ny) / far;
                            if (full < 0.28f || middle && Mathf.Abs(ny) < 0.5f || Mathf.Abs(gx) > HalfLong - Ball || Mathf.Abs(gy) > HalfWide - Ball || !Clear(c.x, c.y, gx, gy, n) || !Clear(bx, by, hx, hy, n)) continue;
                            all.Add(new Shot { X = c.x, Y = c.y, Way = Mathf.Atan2(gy - c.y, gx - c.x), Power = Mathf.Min(0.8f, 0.24f + 0.13f * far + 0.16f * d / full), Ease = full * full / (0.35f + d) / (0.5f + far) });
                        }
                all.Sort((a, b) => b.Ease.CompareTo(a.Ease));
                for (int i = 0; i < all.Count && i < 7; i++) foreach (float up in new[] { 0f, -0.6f, 0.6f }) { var s = all[i]; s.Up = up; tries.Add(s); }
            }

            /// <summary>Tries one of them out. True once it knows what to do.</summary>
            public bool Step()
            {
                if (Done) return true;
                if (next < tries.Count) { var s = tries[next++]; Take(s, Worth(s) + s.Ease * 0.5f); return false; }
                if (own.Count > 0 && (!any || best.Worth < 2f) && wild < 40 && !(wild > 12 && any && best.Worth > -0.5f))
                {
                    // Nothing goes in: at least hit the right one.
                    int n = own[wild % own.Count];
                    var s = new Shot { X = (float)on.At[0].X, Y = (float)on.At[0].Y, Power = Roll(0.25f, 0.65f) };
                    s.Way = wild < 2 * own.Count ? Mathf.Atan2((float)on.At[n].Y - s.Y, (float)on.At[n].X - s.X) + Roll(-0.025f, 0.025f) : Roll(0f, 7f);
                    wild++;
                    Take(s, Worth(s));
                    return false;
                }
                if (!any) best = new Shot { X = (float)on.At[0].X, Y = (float)on.At[0].Y, Power = 0.4f };
                best.Way += Shake();
                return Done = true;
            }

            void Take(Shot s, float worth) { if (any && worth <= best.Worth) return; any = true; best = s; best.Worth = worth; }

            float Worth(Shot s)
            {
                on.Copy(trial);
                if (trial.Hand) trial.Place(s.X, s.Y);
                trial.Strike(s.Way, s.Power, 0f, s.Up);
                trial.Run(14, null, true, 1.0 / 400);
                if (trial.Moving) return -1f;
                if (trial.Winner >= 0) return trial.Winner == on.Turn ? 99f : -99f;
                float edge = Mathf.Max(Mathf.Abs((float)trial.At[0].X) / HalfLong, Mathf.Abs((float)trial.At[0].Y) / HalfWide);
                return (trial.Foul ? -8f : 0f) + (trial.Again ? 5f : 0f) - 0.3f * Mathf.Min(1f, edge * edge * edge * edge);
            }
        }
    }
}
