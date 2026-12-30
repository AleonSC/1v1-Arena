using System;
using System.Collections.Generic;

namespace Flesh.Sim
{
    public enum Happening { Wound, Tap, Clash, Snap, Swap, Down }

    /// <summary>Something that happened. On: whose body or sword it happened to.</summary>
    public struct Moment
    {
        public Happening Kind;
        public int On;
        public double X, Y;
        /// <summary>Clash and tap: how fast. Snap: newton-metres.</summary>
        public double Force;
        /// <summary>Clash: how far up the blade that was hit, 0 to 1.</summary>
        public double At;
        /// <summary>Clash: against a shield. Wound: a new one.</summary>
        public bool Flag;
        /// <summary>Wound: its number in Fighter.Wounds. Snap: the joint's number in Bones.Bends. Tap: the part.</summary>
        public int What;
    }

    /// <summary>One fight to the ground: what the two do to each other.</summary>
    public sealed class Duel
    {
        public readonly Fighter[] Fighters = { new Fighter(0, -1.25, 1), new Fighter(1, 1.25, -1) };
        public readonly List<Moment> Moments = new List<Moment>();
        public double Time;
        public bool Over;
        /// <summary>Once it's over: 0 or 1, or -1 if both fell.</summary>
        public int Winner = -1;
        double clash, fell = -1;

        /// <summary>Moves everything on by one small step.</summary>
        public void Step(double dt = Rules.Step)
        {
            Fighter a = Fighters[0], b = Fighters[1];
            Time += dt; clash -= dt;
            a.Walk(dt); b.Walk(dt);
            double gap = Rules.Apart - (b.X - a.X) * a.Face;
            if (gap > 0 && !a.Down && !b.Down) { a.X -= a.Face * gap / 2; b.X += a.Face * gap / 2; }
            a.Swing(dt); b.Swing(dt);
            Settle(a, b);
            a.Limbs(dt); b.Limbs(dt);
            foreach (var f in Fighters) { f.Held = f.Stuck; f.Stuck = null; f.StuckHold = 0; }
            Strike(a, b, dt); Strike(b, a, dt);
            // Bodies have pushed the swords about: once more, so that they still aren't through each other, the floor or the arm.
            Settle(a, b);
            foreach (var f in Fighters) { Crack(f, dt); Suffer(f, dt); }
            if (Over || !a.Down && !b.Down) return;
            // Whoever is bleeding out in the next second or two falls as well: both can lose.
            if (fell < 0) fell = Time;
            if ((a.Down && b.Down) || Time - fell > 1.6) { Over = true; Winner = a.Down && b.Down ? -1 : a.Down ? 1 : 0; }
        }

        void Settle(Fighter a, Fighter b)
        {
            for (int i = 0; i < 3; i++)
            {
                bool met = !a.Down && !b.Down && Steel(a, b);
                a.Hold(); b.Hold(); a.Ground(); b.Ground();
                if (!met) break;
            }
        }

        // ---------------------------------------------------------------- sword against sword

        /// <summary>The two swords can't pass through each other. Whoever has more blade behind the contact gives way more.</summary>
        bool Steel(Fighter a, Fighter b)
        {
            bool met = Part(a, a.BladeLine, false, b, b.BladeLine, false) || Part(a, a.BladeLine, false, b, b.GuardLine, true) || Part(b, b.BladeLine, false, a, a.GuardLine, true);
            if (b.Raised > 0.6) met |= Part(a, a.BladeLine, false, b.Shield, b.ShieldLine, true);
            if (a.Raised > 0.6) met |= Part(b, b.BladeLine, false, a.Shield, a.ShieldLine, true);
            return met;
        }

        bool Part(ISteel a, Seg p, bool pg, ISteel b, Seg q, bool qg)
        {
            if (!Geo.Cross(p, q, out double t, out _)) return false;
            // Find the end that only just got through, and push it back out.
            double d = double.MaxValue, nx = 0, ny = 0;
            ISteel f = null, o = null;
            void Look(ISteel who, Seg seg, bool guard, ISteel other, Seg line)
            {
                double lx = line.Bx - line.Ax, ly = line.By - line.Ay, l = Geo.Hypot(lx, ly), mx = -ly / l, my = lx / l;
                for (int end = guard ? 0 : 1; end < 2; end++)
                {
                    double far = ((end == 0 ? seg.Ax : seg.Bx) - line.Ax) * mx + ((end == 0 ? seg.Ay : seg.By) - line.Ay) * my;
                    if (Math.Abs(far) >= d) continue;
                    d = Math.Abs(far); nx = far > 0 ? -mx : mx; ny = far > 0 ? -my : my; f = who; o = other;
                }
            }
            Look(a, p, pg, b, q); Look(b, q, qg, a, p);
            double x = p.Ax + (p.Bx - p.Ax) * t, y = p.Ay + (p.By - p.Ay) * t;
            double sf = Geo.Clamp((x - f.Hx) * f.Dx + (y - f.Hy) * f.Dy, 0, Rules.Blade), so = Geo.Clamp((x - o.Hx) * o.Dx + (y - o.Hy) * o.Dy, 0, Rules.Blade);
            Vec vf = f.Speed(sf), vo = o.Speed(so);
            double into = -((vf.X - vo.X) * nx + (vf.Y - vo.Y) * ny), kf = f.GiveAt(sf, nx, ny), ko = o.GiveAt(so, nx, ny), sum = kf + ko;
            if (into > 0)
            {
                double j = into * 1.25 / sum;
                f.Hit(sf, nx, ny, j); o.Hit(so, -nx, -ny, j);
                var board = f.Board ?? o.Board;
                if (board != null) board.Breath = Math.Max(0, board.Breath - into * into / (2 * sum) * Rules.ShieldBlock / Rules.Breath);
                if (into > 2.5 && clash <= 0)
                {
                    clash = 0.12;
                    var held = board != null ? (f.Board != null ? f : o) : vf.Length > vo.Length ? o : f;
                    Moments.Add(new Moment { Kind = Happening.Clash, X = x, Y = y, Force = into, On = held.Who, At = (held == f ? sf : so) / Rules.Blade, Flag = board != null });
                }
            }
            // Deep through each other they can only be if they slipped past each other's hilts: then they come apart without a jump.
            double by = d > 0.08 ? 0.002 : Math.Min(d, 0.02) + 0.0005;
            f.Shift(sf, nx, ny, by * kf / sum); o.Shift(so, -nx, -ny, by * ko / sum);
            return true;
        }

        // ---------------------------------------------------------------- sword against body

        /// <summary>Sword a against body b.</summary>
        void Strike(Fighter a, Fighter b, double dt)
        {
            const double L = Rules.Blade;
            for (int n = 0; n < Sim.Part.All.Length; n++)
            {
                var spec = Sim.Part.All[n].Of;
                var q = b.Parts[n];
                var t = a.Touching[n];
                double dx = a.Dx, dy = a.Dy;
                var c = Geo.Nearest(a.Hx + dx * 0.07, a.Hy + dy * 0.07, a.Hx + dx * L, a.Hy + dy * L, q.Ax, q.Ay, q.Bx, q.By);
                if (c.D > spec.R + (t != null ? 0.003 : 0)) { if (t != null) { Report(a, b, t); a.Touching[n] = null; } continue; }
                double s = 0.07 + c.S * (L - 0.07);
                var m = b.Moves(n, c.T);
                if (t == null)
                {
                    a.Touching[n] = t = Meet(a, b, n, spec, q, c, s, m);
                }
                if (!t.Thrust) c = Side(a, t, q, c, ref s);
                t.Age += dt; t.Still += dt;
                double was = t.Depth;
                b.Leaned = t.Wedged && a.Burst <= 0; // just leaning on a stuck sword breaks nothing. A blow or a wrench can.
                if (t.Thrust) Pierce(a, b, t, spec, q, m); else Slash(a, b, t, spec, c, s, m);
                if (t.Depth > 0.008 && !t.Out && !t.Free) Wedge(a, b, t, c, s, dt);
                b.Leaned = false;
                if (t.Depth > was + 1e-5) t.Still = 0;
                if (t.Depth > 0.003) Find(a, b, t);
                if (t.Told && t.Depth > t.ToldDepth + 0.008) t.Told = false;
                if (!t.Told && t.Age > 0.05 && t.Still > 0.05) Report(a, b, t);
                if (t.Thrust && t.Age > 0.02 && t.Out) { Report(a, b, t); a.Touching[n] = null; }
            }
        }

        /// <summary>First contact: does the point go in, or the edge across?</summary>
        static Touch Meet(Fighter a, Fighter b, int n, Tissue spec, Seg q, Near c, double s, Vec m)
        {
            const double L = Rules.Blade;
            double dx = a.Dx, dy = a.Dy, nx = c.X, ny = c.Y;
            if (c.D < 1e-6) { nx = -dx; ny = -dy; }
            double l = Geo.Hypot(nx, ny);
            nx /= l; ny /= l;
            var v = a.Speed(s);
            double rx = v.X - m.X, ry = v.Y - m.Y, along = rx * dx + ry * dy, across = Math.Abs(rx * dy - ry * dx), square = -(dx * nx + dy * ny);
            bool point = s > L - 0.035 && along > 0.3 && along > across * 0.5 && square > 0.35;
            double speed = Geo.Hypot(rx, ry), into = -(rx * nx + ry * ny);
            var t = new Touch { Part = n, Nx = nx, Ny = ny, Free = Inside(a, n, s), Thrust = point, Speed = speed, Angle = Math.Asin(Geo.Clamp(into / Geo.Or(speed, 1), 0, 1)) * 180 / Math.PI };
            if (!point || t.Free) { t.Thrust = false; return t; }
            // Where the point went in: back along the blade to the skin.
            double back = 0, tx = a.Hx + dx * L, ty = a.Hy + dy * L;
            while (back < 0.12 && Deep(spec, q, tx - dx * back, ty - dy * back) > 0) back += 0.002;
            t.Hole = b.Local(n, tx - dx * back, ty - dy * back);
            return t;
        }

        /// <summary>Is this just more of the body around a blade that was run through the part next to it? The wound that's there holds it already.</summary>
        static bool Inside(Fighter a, int n, double s)
        {
            foreach (var t in a.Touching) if (t != null && t.Thrust && Next(t.Part, n) && s > Rules.Blade - t.Now - 0.02) return true;
            return false;
        }
        /// <summary>Do these two parts meet at a joint?</summary>
        static bool Next(int a, int b)
        {
            if (a > b) { int c = a; a = b; b = c; }
            return b <= 3 || a >= 4 && (a - 4) % 3 != 2 ? b == a + 1 : a == 3 ? b == 10 || b == 13 : a == 2 && (b == 4 || b == 7);
        }

        /// <summary>
        /// Which side of a part an edge is on. One that has cut past the middle is still on its way in, not suddenly on the other side:
        /// then D is less than nothing, by how far past it is.
        /// </summary>
        static Near Side(Fighter a, Touch t, Seg q, Near c, ref double s)
        {
            const double L = Rules.Blade;
            if (c.D > 1e-6)
            {
                double x = c.X / c.D, y = c.Y / c.D;
                if (x * t.Nx + y * t.Ny < -0.2) { c.X = -c.X; c.Y = -c.Y; c.D = -c.D; } else { t.Nx = x; t.Ny = y; }
                return c;
            }
            // They cross. The shortest way back out: the point of the blade over the part's middle line, or an end of that line over the blade.
            double least = double.MaxValue, lx = q.Bx - q.Ax, ly = q.By - q.Ay, l = Geo.Or(Geo.Hypot(lx, ly), 1e-9), px = 0, py = 0, at = s;
            void Look(double nx, double ny, double far, double where)
            {
                if (nx * t.Nx + ny * t.Ny < 0) { nx = -nx; ny = -ny; }
                if (Math.Abs(far) < least) { least = Math.Abs(far); px = nx; py = ny; at = where; }
            }
            var tip = a.Tip();
            Look(-ly / l, lx / l, ((tip.X - q.Ax) * -ly + (tip.Y - q.Ay) * lx) / l, L);
            for (int end = 0; end < 2; end++)
            {
                double ex = (end == 0 ? q.Ax : q.Bx) - a.Hx, ey = (end == 0 ? q.Ay : q.By) - a.Hy;
                Look(-a.Dy, a.Dx, -ex * a.Dy + ey * a.Dx, Geo.Clamp(ex * a.Dx + ey * a.Dy, 0.07, L));
            }
            s = at; t.Nx = px; t.Ny = py;
            c.D = -Math.Max(least, 1e-6); c.X = px * c.D; c.Y = py * c.D;
            return c;
        }

        /// <summary>How far under the skin a point is. Less than nothing: outside.</summary>
        static double Deep(Tissue spec, Seg q, double x, double y)
        {
            double lx = q.Bx - q.Ax, ly = q.By - q.Ay, u = Geo.Clamp(((x - q.Ax) * lx + (y - q.Ay) * ly) / Geo.Or(lx * lx + ly * ly, 1e-9), 0, 1);
            return spec.R - Geo.Hypot(x - q.Ax - lx * u, y - q.Ay - ly * u);
        }

        /// <summary>What's in the way at some depth: newtons, and whether it's bone.</summary>
        delegate double Layer(double depth, out bool bone);

        /// <summary>Spends energy to go from t.Depth towards `want`. Gives back what's left.</summary>
        static double Dig(Touch t, double want, double energy, double ease, Layer layer)
        {
            while (t.Depth < want)
            {
                double d = Math.Min(0.001, want - t.Depth), force = layer(t.Depth, out bool bone), need = force * d / (bone ? 1 : ease);
                if (need > energy) { t.Depth += force != 0 ? energy / need * d : 0; if (bone) t.Bone += energy; t.Energy += energy; return 0; }
                energy -= need; t.Energy += need; if (bone) t.Bone += need; t.Depth += d;
            }
            return energy;
        }

        static double Apart(Vec a, Mark b) => Geo.Hypot(a.X - b.U, a.Y - b.O);

        void Slash(Fighter a, Fighter b, Touch t, Tissue spec, Near c, double s, Vec m)
        {
            if (t.Free) return;
            double nx = t.Nx, ny = t.Ny, depth = spec.R - c.D;
            t.Now = Math.Max(0, depth);
            var p = a.Tip(s);
            var here = b.Local(t.Part, p.X + nx * depth, p.Y + ny * depth);
            bool any = t.Trace.Count > 0;
            var last = any ? t.Trace[t.Trace.Count - 1] : default;
            if (depth <= t.Depth) { if (any && Apart(here, last) > 0.012 && depth > 0.001 && t.Trace.Count < 40) t.Trace.Add(new Mark(here.X, here.Y, depth)); return; }
            var v = a.Speed(s);
            double rx = v.X - m.X, ry = v.Y - m.Y, into = -(rx * nx + ry * ny), k = a.GiveAt(s, nx, ny) + b.Heft(t.Part, c.T), left = 0;
            if (into > (t.Wedged && a.Burst > 0 ? 0.2 : Rules.CutSlowest))
            {
                Vec q0 = b.World(t.Part, 0, 0), q1 = b.World(t.Part, 0, 1);
                double front = nx * (q1.X - q0.X) + ny * (q1.Y - q0.Y), boneAt = spec.Bone ? spec.R - spec.BoneO * front - spec.BoneR : 9;
                double ease = 1 + Rules.Slice * Math.Min(1, Math.Abs(rx * a.Dx + ry * a.Dy) / (into + 1));
                left = Dig(t, depth, into * into / (2 * k), ease, (double d, out bool bone) =>
                {
                    bone = false;
                    if (d < Rules.Skin) return Rules.CutSkin;
                    if (d > boneAt && d < boneAt + spec.BoneR * 2) { bone = true; return Rules.CutBone; }
                    if (spec.Shell && d > spec.ShellFrom && d < spec.ShellTo) { bone = true; return spec.ShellForce; }
                    return Rules.CutFlesh;
                });
            }
            double after = left > 0 ? Math.Sqrt(2 * left * k) : 0;
            if (into > after) { double j = (into - after) / k; a.Hit(s, nx, ny, j); b.Shove(t.Part, c.T, -nx * j, -ny * j); }
            if (depth > t.Depth)
            {
                // Out of each other again: a loose limb gives way as much as the blade does.
                double by = Math.Min(0.03, depth - t.Depth) / k, mine = by * a.GiveAt(s, nx, ny);
                a.Shift(s, nx, ny, mine); b.Nudge(t.Part, c.T, -nx * by, -ny * by);
            }
            if (t.Depth > 0.001 && (!any || Apart(here, last) > 0.012) && t.Trace.Count < 40) t.Trace.Add(new Mark(here.X, here.Y, t.Depth));
            else if (any) { last.Depth = Math.Max(last.Depth, t.Depth); t.Trace[t.Trace.Count - 1] = last; }
            if (spec.Kind == Kind.Head && !t.Rung && into > 3 && into * into / (2 * k) > 9) { t.Rung = true; b.Daze = Math.Max(b.Daze, 0.9); }
        }

        void Pierce(Fighter a, Fighter b, Touch t, Tissue spec, Seg q, Vec m)
        {
            const double L = Rules.Blade;
            var e = b.World(t.Part, t.Hole.X, t.Hole.Y);
            double along = (e.X - a.Hx) * a.Dx + (e.Y - a.Hy) * a.Dy, depth = L - along;
            if (depth < -0.002) { t.Out = true; return; }
            // The blade stays in the hole it made.
            t.Now = Math.Max(0, depth);
            double u0 = Geo.Clamp(t.Hole.X / b.Length(t.Part), 0, 1), off = -(e.X - a.Hx) * a.Dy + (e.Y - a.Hy) * a.Dx, px = -a.Dy, py = a.Dx, s = Geo.Clamp(along, 0.05, L);
            if (Math.Abs(off) > 0.006)
            {
                var w = a.Speed(s);
                double slip = (w.X - m.X) * px + (w.Y - m.Y) * py, give = a.GiveAt(s, px, py) + b.Heft(t.Part, u0);
                if (slip * off < 0) { a.Hit(s, px, py, -slip / give); b.Shove(t.Part, u0, px * slip / give, py * slip / give); }
                a.Shift(s, px, py, Geo.Clamp(off, -0.02, 0.02) * 0.6);
            }
            if (depth <= t.Depth) return;
            var v = a.Speed(L);
            double dx = a.Dx, dy = a.Dy, into = (v.X - m.X) * dx + (v.Y - m.Y) * dy, k = 1 / a.Mass + b.Heft(t.Part, u0), left = 0;
            if (into > (t.Wedged && a.Burst > 0 ? 0.1 : Rules.ThrustSlowest))
                left = Dig(t, depth, into * into / (2 * k), 1, (double d, out bool bone) =>
                {
                    double x = e.X + dx * d, y = e.Y + dy * d, u = Deep(spec, q, x, y);
                    bone = false;
                    if (u < 0) return d < 0.02 ? Rules.ThrustSkin : 20;
                    if (u < Rules.Skin) return Rules.ThrustSkin;
                    if (spec.Bone && Math.Abs(b.Local(t.Part, x, y).Y - spec.BoneO) < spec.BoneR) { bone = true; return Rules.ThrustBone; }
                    if (spec.Shell && u > spec.ShellFrom && u < spec.ShellTo) { bone = true; return spec.ShellForce; }
                    return Rules.ThrustFlesh;
                });
            double after = left > 0 ? Math.Sqrt(2 * left * k) : 0;
            if (into > after) { double j = (into - after) / k; a.Hvx -= dx * j / a.Mass; a.Hvy -= dy * j / a.Mass; b.Shove(t.Part, u0, dx * j, dy * j); }
            if (depth > t.Depth) { double by = Math.Min(0.03, depth - t.Depth); a.Hx -= dx * by; a.Hy -= dy * by; }
        }

        /// <summary>
        /// A blade in a wound is held there: by the flesh round it, and hard by a bone it has bitten into. Pulling steadily isn't always
        /// enough. Only what the limb resists works the blade loose: a limb that gives way goes along with it, however far that bends it.
        /// </summary>
        void Wedge(Fighter a, Fighter b, Touch t, Near c, double s, double dt)
        {
            int n = t.Part;
            double u = t.Thrust ? Geo.Clamp(t.Hole.X / b.Length(n), 0, 1) : c.T;
            if (t.Thrust) s = Geo.Clamp(Rules.Blade - t.Now, 0.05, Rules.Blade);
            double hold = ((t.Thrust ? Rules.GripThrust : Rules.GripCut) * Math.Min(t.Now, 0.16) + Rules.GripBone * Math.Min(1, t.Bone / Rules.GripBite) * Math.Min(1, t.Now / t.Depth)) / (1 + t.Loose);
            // The wrench, by the hand on the hilt. It tears the wound and works the blade loose, along it most of all.
            if (a.Burst > 0 && a.Held == t)
            {
                double pull = a.Burst * dt;
                a.Hvx += a.BurstX * pull / a.Mass; a.Hvy += a.BurstY * pull / a.Mass;
                t.Loose += pull / Rules.FlickLoosen * Geo.Lerp(0.2, 1, Math.Abs(a.BurstX * a.Dx + a.BurstY * a.Dy)) * Geo.Clamp(1 - b.Moves(n, u).Length / 1.5, 0, 1);
                b.Bleed += pull * Rules.FlickTear * Math.Min(1, t.Now / 0.05);
            }
            // Until something beats the hold, the blade stays exactly where it is in the wound. After that it slides, and is held again where it stops.
            bool fixedHere = t.HasFix && t.Depth <= t.FixDepth + 1e-4;
            if (!t.Thrust && fixedHere) s = t.FixS;
            Vec v = a.Speed(s), w = b.Moves(n, u);
            double rx = v.X - w.X, ry = v.Y - w.Y;
            if (t.Thrust) { double along = rx * a.Dx + ry * a.Dy; rx = a.Dx * along; ry = a.Dy * along; }
            else { double ox = t.Nx, oy = t.Ny, back = rx * ox + ry * oy; if (back < 0) { rx -= ox * back; ry -= oy * back; } }
            double slip = Geo.Hypot(rx, ry), nx = slip != 0 ? rx / slip : 0, ny = slip != 0 ? ry / slip : 0;
            double k = (t.Thrust ? 1 / a.Mass : a.GiveAt(s, nx, ny)) + b.Heft(n, u), j = Math.Min(slip / k, hold * dt);
            bool held = slip / k < hold * dt;
            if (t.Thrust) { a.Hvx -= nx * j / a.Mass; a.Hvy -= ny * j / a.Mass; } else a.Hit(s, -nx, -ny, j);
            b.Shove(n, u, nx * j, ny * j);
            if (t.Thrust)
            {
                if (held && t.HasFix && t.FixDepth > t.Now) { double m = Math.Min(0.02, t.FixDepth - t.Now); a.Hx += a.Dx * m; a.Hy += a.Dy * m; t.Now += m; }
                else { t.HasFix = true; t.FixDepth = t.Now; }
            }
            else
            {
                var at = a.Tip(s);
                if (held && fixedHere)
                {
                    var to = b.World(n, t.FixU, t.FixO);
                    double x = to.X - at.X, y = to.Y - at.Y, l = Geo.Hypot(x, y);
                    if (l > 1e-6) a.Shift(s, x / l, y / l, Math.Min(0.02, l));
                }
                else { var f = b.Local(n, at.X, at.Y); t.HasFix = true; t.FixU = f.X; t.FixO = f.Y; t.FixS = s; t.FixDepth = t.Depth; }
            }
            // The sword is a long lever, and a held blade turns the limb with it.
            var q = b.Parts[n];
            double lx = q.Bx - q.Ax, ly = q.By - q.Ay, len = Geo.Or(Geo.Hypot(lx, ly), 1e-6);
            Vec p0 = b.Moves(n, 0), p1 = b.Moves(n, 1);
            double spin = a.W - (lx * (p1.Y - p0.Y) - ly * (p1.X - p0.X)) / (len * len), ease = 1 / a.Inertia + (b.Heft(n, 0) + b.Heft(n, 1)) / (len * len);
            double twist = Geo.Clamp(spin / ease, -hold * Rules.GripPry * dt, hold * Rules.GripPry * dt);
            a.Turn(-twist);
            b.Shove(n, 1, -ly / len * twist / len, lx / len * twist / len); b.Shove(n, 0, ly / len * twist / len, -lx / len * twist / len);
            t.Rest = slip < 0.8 ? t.Rest + dt : 0;
            if (t.Rest > 0.05) t.Wedged = true;
            if (hold > Rules.GripStuck && (a.Stuck == null || hold > a.StuckHold)) { a.Stuck = t; a.StuckHold = hold; a.StuckAt = s; }
        }

        // ---------------------------------------------------------------- what it does

        /// <summary>Joints bent the wrong way, too hard.</summary>
        void Crack(Fighter f, double dt)
        {
            if (f.Strain > Rules.Elbow && !f.Down && !f.IsBroken(2 + f.Arm)) f.Snap(2 + f.Arm, f.Strain);
            f.Strain *= Math.Exp(-dt / 0.01);
            if (f.Snapped == null) return;
            var p = f.Joints[f.Snapped.ToA];
            Moments.Add(new Moment { Kind = Happening.Snap, On = f.Who, X = p.X, Y = p.Y, Force = f.SnapForce, What = Array.IndexOf(Bones.Bends, f.Snapped) });
            f.Snapped = null;
        }

        /// <summary>Which nerves, tendons and vessels the steel is touching now.</summary>
        public void Find(Fighter a, Fighter b, Touch t)
        {
            var part = Sim.Part.All[t.Part];
            var spec = part.Of;
            var tip = a.Tip();
            double back = t.Thrust ? t.Depth : Rules.Blade - 0.07, len = b.Length(t.Part);
            for (int k = 0; k < spec.Inside.Length; k++)
            {
                if ((t.Found & 1 << k) != 0) continue;
                var i = spec.Inside[k];
                var at = b.World(t.Part, i.T * len, i.O);
                if (Geo.Apart(tip.X, tip.Y, tip.X - a.Dx * back, tip.Y - a.Dy * back, at.X, at.Y) > i.R + 0.001) continue;
                t.Found |= 1 << k;
                if ((b.Gone[t.Part] & 1 << k) != 0) continue;
                b.Gone[t.Part] |= 1 << k;
                int l = part.Limb;
                b.Arms[l] *= 1 - i.Arm; b.Grip[l] *= 1 - i.Grip; b.Legs[l] *= 1 - i.Leg; b.Lungs *= 1 - i.Breath;
                if (i.Bleed > 0) { b.Bleed += i.Bleed; if (b.Worst == null || i.Bleed > b.Worst.Bleed) { b.Worst = i; b.WorstOrgan = t.Part * 8 + k; } }
                if (i.Dead) Drop(b, i.Say, t.Part * 8 + k);
                t.Told = false;
            }
            if (spec.Breaks <= 0 || t.Bone <= spec.Breaks || (b.Gone[t.Part] & Sim.Part.BoneBit) != 0) return;
            b.Gone[t.Part] |= Sim.Part.BoneBit; t.Broken = true; t.Told = false;
            if (spec.IsArm) b.Arms[part.Limb] *= 0.1; else b.Legs[part.Limb] *= 0.1;
        }

        /// <summary>Writes the wound down, once the blade has stopped going deeper. It can be added to while the blade is still in.</summary>
        void Report(Fighter a, Fighter b, Touch t)
        {
            if (t.Told && t.Depth <= t.ToldDepth + 0.004) return;
            var part = Sim.Part.All[t.Part];
            double cm = t.Depth * 100;
            bool first = t.Wound == null;
            if (t.Depth < 0.0015)
            {
                if (first && t.Speed > 2.5 && !t.Told) { var p = b.World(t.Part, b.Length(t.Part) / 2, 0); Moments.Add(new Moment { Kind = Happening.Tap, On = b.Who, What = t.Part, Force = t.Speed, X = p.X, Y = p.Y }); }
                t.Told = true; t.ToldDepth = t.Depth;
                return;
            }
            var w = t.Wound ?? (t.Wound = new Wound { Part = t.Part, Thrust = t.Thrust, Hole = t.Hole, Trace = t.Trace, Speed = t.Speed, Angle = t.Angle, Time = Time });
            w.Depth = t.Depth; w.Energy = t.Energy; w.Broken = t.Broken; w.Found = t.Found;
            if (t.Thrust) { var tip = a.Tip(); var p = b.Local(t.Part, tip.X, tip.Y); w.Way = new Vec(p.X - t.Hole.X, p.Y - t.Hole.Y); }
            // Any cut bleeds and weakens a little, more the deeper it is.
            double bled = 0.0012 * Math.Pow(cm, 1.3) * (t.Thrust ? 0.35 : 1), weak = Math.Min(0.5, 0.045 * cm * (t.Thrust ? 0.4 : 1));
            b.Bleed += Math.Max(0, bled - w.Bled); w.Bled = Math.Max(bled, w.Bled);
            double more = (1 - weak) / (1 - w.Weak);
            if (part.Of.IsArm) b.Arms[part.Limb] *= more; else if (part.Of.IsLeg) b.Legs[part.Limb] *= more;
            w.Weak = weak; t.Told = true; t.ToldDepth = t.Depth;
            if (first) b.Wounds.Add(w);
            var at = Where(b, w);
            Moments.Add(new Moment { Kind = Happening.Wound, On = b.Who, What = b.Wounds.IndexOf(w), Flag = first, X = at.X, Y = at.Y });
        }

        /// <summary>Where a wound is now.</summary>
        public static Vec Where(Fighter f, Wound w)
        {
            if (w.Thrust) return f.World(w.Part, w.Hole.X, w.Hole.Y);
            if (w.Trace.Count == 0) return f.World(w.Part, f.Length(w.Part) / 2, 0);
            var m = w.Trace[w.Trace.Count >> 1];
            return f.World(w.Part, m.U, m.O);
        }

        /// <summary>Bleeding, changing hands, falling over.</summary>
        void Suffer(Fighter f, double dt)
        {
            if (f.Down) return;
            f.Blood = Math.Max(0, f.Blood - f.Bleed * dt);
            if (f.Blood <= Rules.Faint) { Drop(f, f.Worst != null ? f.Worst.Say.Split(',')[0] : BledOut, f.WorstOrgan); return; }
            if (f.ArmPower(f.Arm) >= Rules.UselessArm) return;
            int other = 1 - f.Arm;
            if (f.ArmPower(other) < Rules.UselessArm) { Drop(f, NoArms, -2); return; }
            f.SwapHands();
            Moments.Add(new Moment { Kind = Happening.Swap, On = f.Who, X = f.Hx, Y = f.Hy });
        }
        public const string BledOut = "bled out", NoArms = "can't hold a sword any more";

        void Drop(Fighter f, string cause, int organ)
        {
            if (f.Down) return;
            f.Down = true; f.Raised = 0; f.Cause = cause; f.CauseOrgan = organ;
            // Falls the way it was going, or else backwards.
            int way = f.V * f.Face > 0.9 ? 1 : -1;
            f.Topple = way * f.Face;
            f.Joints[Bones.Neck].Vx += way * f.Face * 1.1; f.Joints[Bones.Head].Vx += way * f.Face * 1.5;
            Moments.Add(new Moment { Kind = Happening.Down, On = f.Who, What = organ, X = f.Joints[Bones.Hip].X, Y = f.Joints[Bones.Hip].Y });
        }
    }
}
