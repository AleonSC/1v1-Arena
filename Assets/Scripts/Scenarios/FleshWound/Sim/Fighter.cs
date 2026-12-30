using System;
using System.Collections.Generic;

namespace Flesh.Sim
{
    /// <summary>What a player wants: where the point of the sword should go, which way to step (along x), how high to hold the hand.</summary>
    public sealed class Pad
    {
        public double X, Y = 1.3, Move, High;
        public bool Lunge, Shield;
        /// <summary>People aim from where they stand, so their aim walks along with them: X follows from Dx.</summary>
        public bool Carried;
        public double Dx;
        /// <summary>How fast this world runs for whoever holds the mouse, next to Rules.Pace, so that slow motion doesn't turn every move into a flick.</summary>
        public double Time = 1;
    }

    public sealed class Joint
    {
        public double X, Y, Vx, Vy, Ox, Oy;
        /// <summary>Where it's meant to be, and how that moves.</summary>
        public double ToX, ToY, ToVx, ToVy, ToAx, ToAy;
    }

    public sealed class Foot { public double X, Y = 0.035, From, T = 1; }

    /// <summary>One spot of a cut: along the part, forward of its middle, and how deep it went there.</summary>
    public struct Mark { public double U, O, Depth; public Mark(double u, double o, double depth) { U = u; O = o; Depth = depth; } }

    public sealed class Wound
    {
        public int Part;
        public bool Thrust, Broken;
        /// <summary>A thrust: where it went in, and how it runs from there, in the part's own measure.</summary>
        public Vec Hole, Way;
        public List<Mark> Trace = new List<Mark>();
        /// <summary>A bit for each organ of that part.</summary>
        public int Found;
        public double Speed, Angle, Depth, Energy, Time, Bled, Weak;
    }

    /// <summary>A blade touching one part of a body, from first contact until it's out again.</summary>
    public sealed class Touch
    {
        public int Part;
        public bool Thrust, Told, Broken, Wedged, Out, Free, Rung, HasFix;
        public double Depth, Bone, Speed, Energy, Angle, Age, Still, Now, Loose, Rest, ToldDepth;
        public Vec Hole;
        /// <summary>A cut: the way back out.</summary>
        public double Nx, Ny;
        public double FixU, FixO, FixS, FixDepth;
        public int Found;
        public readonly List<Mark> Trace = new List<Mark>();
        public Wound Wound;
    }

    /// <summary>What a blade can meet that gives way when pushed: the other sword, or a shield.</summary>
    public interface ISteel
    {
        int Who { get; }
        Fighter Board { get; }
        double Hx { get; }
        double Hy { get; }
        double Dx { get; }
        double Dy { get; }
        Vec Speed(double s);
        double GiveAt(double s, double nx, double ny);
        void Hit(double s, double nx, double ny, double j);
        void Shift(double s, double nx, double ny, double by);
    }

    /// <summary>One of the two: body, sword and shield, and how they move. What they do to each other is in Duel.</summary>
    public sealed class Fighter : ISteel
    {
        const int Hip = Bones.Hip, Neck = Bones.Neck, Head = Bones.Head, Shoulder = Bones.Shoulder;

        public readonly int Who;
        /// <summary>1: facing right, -1: facing left.</summary>
        public readonly double Face;
        public double X, V, Height, Lean = 0.08, Low, Lunge, LungeWait, LungeWay = 1;
        public double Blood = 1, Bleed, Breath = 1, Lungs = 1, Swap, Daze, Holds = 1, Build = 1, Time, Strain, Raised, ShieldTurn;
        public readonly double[] Arms = { 1, 1 }, Grip = { 1, 1 }, Legs = { 1, 1 }, Handled = new double[4];
        public int Arm, Broken;
        public bool Down, ShieldLost, Puffed;
        /// <summary>Why they fell. In CauseOrgan: part * 8 + organ, or -1.</summary>
        public string Cause = "";
        public int CauseOrgan = -1;
        public Organ Worst;
        public int WorstOrgan = -1;

        public Touch Stuck, Held; // the wound that holds our blade now, and a step ago
        public double StuckHold, StuckAt;
        public double FlickX, FlickY, Burst, BurstX, BurstY;
        public bool Leaned;

        public readonly Pad Pad = new Pad();
        public readonly Foot[] Feet = new Foot[2];
        public readonly Seg[] Parts = new Seg[16];
        public readonly List<Wound> Wounds = new List<Wound>();
        /// <summary>By part: a bit for each organ that's hit, and Part.BoneBit.</summary>
        public readonly int[] Gone = new int[16];
        /// <summary>By part of the other's body: where our blade is touching it.</summary>
        public readonly Touch[] Touching = new Touch[16];
        public readonly Joint[] Joints = new Joint[Bones.Count];
        /// <summary>The shoulder, the hand on the hilt and how it moves, which way the blade points and how fast it turns.</summary>
        public double Sx, Sy, Hx, Hy, Hvx, Hvy, A, W;

        /// <summary>A joint that has just given way, until Duel tells.</summary>
        public Bones.Bend Snapped;
        public double SnapForce;

        bool aimed;
        double lastX, lastY;
        readonly Wood wood;

        public Fighter(int who, double x, double face)
        {
            Who = who; X = x; Face = face;
            ShieldTurn = face > 0 ? 0 : Math.PI;
            Pad.X = x + face * 1.3;
            for (int i = 0; i < 2; i++) Feet[i] = new Foot { X = x + face * (i == 0 ? 0.36 : -0.34) };
            for (int j = 0; j < Joints.Length; j++) Joints[j] = new Joint();
            Sx = x + face * 0.037; Sy = 1.343;
            Hx = Sx + face * 0.3; Hy = Sy - 0.2;
            A = face > 0 ? 0.15 : Math.PI - 0.15;
            wood = new Wood(this);
            Settle();
        }

        // ---------------------------------------------------------------- the sword

        int ISteel.Who => Who;
        Fighter ISteel.Board => null;
        double ISteel.Hx => Hx;
        double ISteel.Hy => Hy;
        public double Dx => Math.Cos(A);
        public double Dy => Math.Sin(A);
        public Vec Tip(double s = Rules.Blade) => new Vec(Hx + Dx * s, Hy + Dy * s);
        public Seg BladeLine => new Seg(Hx, Hy, Hx + Dx * Rules.Blade, Hy + Dy * Rules.Blade);
        public Seg GuardLine
        {
            get
            {
                double x = Hx + Dx * Rules.GuardAt, y = Hy + Dy * Rules.GuardAt, w = Rules.GuardSize;
                return new Seg(x - Dy * w, y + Dx * w, x + Dy * w, y - Dx * w);
            }
        }
        /// <summary>How fast the sword moves, `s` metres up the blade.</summary>
        public Vec Speed(double s) => new Vec(Hvx - Dy * s * W, Hvy + Dx * s * W);
        /// <summary>How easily a push along (nx, ny), `s` up the blade, moves it: one over the weight you'd feel there.</summary>
        public double GiveAt(double s, double nx, double ny) { double l = Lever(s, nx, ny); return 1 / Mass + l * l / Inertia; }
        public void Hit(double s, double nx, double ny, double j)
        {
            double w = Lever(s, nx, ny) * j / Inertia;
            Hvx += nx * j / Mass + Dy * Middle * w; Hvy += ny * j / Mass - Dx * Middle * w; W += w;
        }
        public void Shift(double s, double nx, double ny, double by)
        {
            double j = by / GiveAt(s, nx, ny), x = Hx + Dx * Middle + nx * j / Mass, y = Hy + Dy * Middle + ny * j / Mass;
            A += Lever(s, nx, ny) * j / Inertia;
            Hx = x - Dx * Middle; Hy = y - Dy * Middle;
        }
        /// <summary>Twists it, in newton-metre-seconds.</summary>
        public void Turn(double twist) { double w = twist / Inertia; W += w; Hvx += Dy * Middle * w; Hvy -= Dx * Middle * w; }
        // In a hand it turns round the hilt, with the weight of an arm behind it. Dropped, it turns round its own middle.
        public double Mass => Down ? Rules.SteelWeight : Rules.Weight;
        public double Inertia => Down ? Rules.SteelSwing : Rules.Swing;
        double Middle => Down ? Rules.SteelMiddle : 0;
        double Lever(double s, double nx, double ny) => (s - Middle) * (Dx * ny - Dy * nx);

        public double ArmPower(int i) => Arms[i] * Grip[i];
        public double Strength
        {
            get
            {
                if (Down) return 0;
                double tired = 0.45 + 0.55 * Math.Min(1, Breath / 0.35), pale = Geo.Clamp((Blood - 0.45) / 0.35, 0.35, 1);
                return Build * (1 - Rules.ShieldHinder * Raised) * ArmPower(Arm) * (Arm == 1 ? 0.8 : 1) * tired * pale * (Daze > 0 ? 0.35 : 1) * (Swap > 0 ? 0.12 : 1);
            }
        }
        public bool Kneeling => Math.Min(Legs[0], Legs[1]) < Rules.UselessLeg;
        public double Pace => (Math.Max(Legs[0], Legs[1]) < Rules.UselessLeg ? 0.12 : Kneeling ? 0.35 : 0.3 + 0.35 * (Legs[0] + Legs[1])) * Geo.Clamp((Blood - 0.4) / 0.35, 0.4, 1) * (Daze > 0 ? 0.5 : 1);
        public bool CanShield => !Down && !Puffed && !ShieldLost && Arm == 0 && ArmPower(1) >= Rules.UselessArm;

        // ---------------------------------------------------------------- moving

        /// <summary>Legs and body: where the player walks, and the lunge.</summary>
        public void Walk(double dt)
        {
            var i = Pad;
            double k = Face;
            Time += dt; LungeWait -= dt; Lunge -= dt; Daze -= dt; Swap -= dt;
            for (int n = 0; n < 4; n++) Handled[n] *= 1 - dt * 12;
            if (Down) { X = Joints[Hip].X; return; }
            double want = i.Move * (i.Move * k > 0 ? Rules.Walk : Rules.Back) * Pace * (1 - Rules.ShieldSlow * Raised);
            if (i.Lunge && LungeWait <= 0 && !Kneeling && Breath > 0.1)
            {
                Lunge = Rules.LungeTime; LungeWait = Rules.LungeWait; LungeWay = i.Move * k < 0 ? -k : k; Breath -= Rules.LungeCost / Rules.Breath;
            }
            i.Lunge = false;
            if (Lunge > 0) want = LungeWay * Rules.LungeSpeed * Pace;
            // With the blade stuck in somebody, stepping away only pulls as hard as feet can push.
            double quick = Stuck != null ? 5.5 : Lunge > 0 ? 40 : 14;
            V += Geo.Clamp(want - V, -dt * quick, dt * quick);
            X = Geo.Clamp(X + V * dt, -Rules.Room, Rules.Room);
            double ease = 1 - Math.Exp(-dt * 9);
            Height += (Geo.Clamp(i.High, -1, 1) - Height) * (1 - Math.Exp(-dt * 14));
            Low += ((Kneeling ? 1 : 0) - Low) * ease;
            Lean += ((Lunge > 0 && LungeWay == k ? 0.42 : 0.08 + 0.05 * V * k) - Lean) * ease;
            Holds = Math.Min(1, Holds + dt / 0.35);
            Raised = Geo.Clamp(Raised + (i.Shield && CanShield ? dt : -dt) / Rules.ShieldRaise, 0, 1);
            Puffed = Breath < (Puffed ? 0.35 : Rules.ShieldWinded);
            if (Raised > 0.5) Breath = Math.Max(0, Breath - Rules.ShieldCost * dt / Rules.Breath);
            for (int n = 0; n < 2; n++)
            {
                var f = Feet[n];
                double to = X + k * (n == 1 ? -0.34 : 0.36) + V * 0.1;
                if (f.T >= 1) { if (Math.Abs(f.X - to) > 0.14 && Feet[1 - n].T >= 0.6) { f.T = 0; f.From = f.X; } }
                else { f.T = Math.Min(1, f.T + dt / (Lunge > 0 ? 0.13 : 0.17)); f.X = Geo.Lerp(f.From, to, f.T); f.Y = 0.035 + Math.Sin(f.T * Math.PI) * 0.05; }
                if (Math.Abs(f.X - X) > 0.75) f.X = X + 0.75 * Math.Sign(f.X - X);
            }
        }

        /// <summary>The arm: pulls the point of the sword to where the player aims, as hard as it can and no harder.</summary>
        public void Swing(double dt)
        {
            var i = Pad;
            double k = Face, power = Strength;
            if (i.Carried) i.X = X + i.Dx;
            Flicks(dt, power);
            if (Down) { Fall(dt); return; }
            {
                double h = Height, up = Math.Max(0, h), dn = Math.Max(0, -h);
                double ax = Sx + k * (0.28 - 0.08 * up - 0.02 * dn), ay = Sy - 0.2 + 0.48 * up - 0.22 * dn;
                double dx = i.X - ax, dy = i.Y - ay, d = Geo.Or(Geo.Hypot(dx, dy), 1e-6);
                double far = Geo.Clamp(d - Rules.Blade, -0.22, 0.5);
                double hx = ax + dx / d * far, hy = ay + dy / d * far;
                double ox = hx - Sx, oy = hy - Sy, o = Geo.Or(Geo.Hypot(ox, oy), 1e-6), oo = Geo.Clamp(o, Rules.Fold, Rules.Reach - 0.01);
                var at = Within(Sx + ox / o * oo, Sy + oy / o * oo);
                hx = at.X; hy = at.Y;
                double hurt = 1 - ArmPower(Arm), shake = (hurt * 0.1 + Math.Max(0, 0.3 - Breath) * 0.12) * Math.Sin(Time * 31 + 1.7 * Math.Sin(Time * 17));
                double aim = Geo.Hypot(i.X - hx, i.Y - hy) > 0.12 ? Math.Atan2(i.Y - hy, i.X - hx) + shake * k : A;
                // Go as fast as still allows stopping there in time.
                double acc = Rules.Push * power / Rules.Weight + 1, ex = hx - Hx, ey = hy - Hy, e = Geo.Or(Geo.Hypot(ex, ey), 1e-9);
                double v = Math.Min(e * 26, Math.Sqrt(1.5 * acc * e));
                double fx = (V + ex / e * v - Hvx) / 0.012, fy = (ey / e * v - Hvy) / 0.012;
                double f = Geo.Hypot(fx, fy), most = acc * (fx * (Hvx - V) + fy * Hvy < -0.2 * f ? Rules.Brace : 1);
                if (f > most) { fx *= most / f; fy *= most / f; }
                double spin = Rules.Twist * power / Rules.Swing + 1, ea = Round(aim) - Round(A);
                double w = Math.Sign(ea) * Math.Min(Math.Abs(ea) * 30, Math.Sqrt(1.5 * spin * Math.Abs(ea)));
                double fw = (w - W) / 0.012, can = spin * (fw * W < 0 ? Rules.Brace : 1);
                fw = Geo.Clamp(fw, -can, can);
                Hvx += fx * dt; Hvy += fy * dt; W += fw * dt;
                double work = (Math.Abs(fx * (Hvx - V) + fy * Hvy) * Rules.Weight + Math.Abs(fw * W) * Rules.Swing) * dt;
                Breath = Geo.Clamp(Breath + (Rules.BreathBack * Lungs * dt - work) / Rules.Breath, 0, 1);
            }
            Hx += Hvx * dt; Hy += Hvy * dt; A = Geo.Turn(A + W * dt);
            Hold();
        }

        /// <summary>The point can't go into the floor: it scrapes along it.</summary>
        public void Ground()
        {
            if (Down) return;
            double under = Rules.SteelLies - Tip().Y;
            if (under <= 0) return;
            Shift(Rules.Blade, 0, 1, Math.Min(under, 0.03));
            double v = Speed(Rules.Blade).Y;
            if (v < 0) Hit(Rules.Blade, 0, 1, -v / GiveAt(Rules.Blade, 0, 1));
        }

        /// <summary>A sword nobody holds: a loose thing that falls, lands on whichever end comes first and then lies down.</summary>
        void Fall(double dt)
        {
            const double c = Rules.SteelMiddle;
            Hvy -= 9.8 * dt;
            var v = Speed(c);
            double x = Hx + Dx * c + v.X * dt, y = Hy + Dy * c + v.Y * dt;
            A = Geo.Turn(A + W * dt); W *= 1 - dt * 0.5;
            Hx = x - Dx * c; Hy = y - Dy * c; Hvx = v.X + Dy * c * W; Hvy = v.Y - Dx * c * W;
            for (int n = 0; n < 4; n++)
            {
                double s = n % 2 == 0 ? 0 : Rules.Blade, under = Rules.SteelLies - Tip(s).Y;
                if (under < 0) continue;
                Shift(s, 0, 1, Math.Min(under, 0.03));
                v = Speed(s);
                if (v.Y >= 0) continue;
                double j = -v.Y * (v.Y < -1 ? 1.25 : 1) / GiveAt(s, 0, 1);
                Hit(s, 0, 1, j);
                Hit(s, 1, 0, Geo.Clamp(-Speed(s).X / GiveAt(s, 1, 0), -0.5 * j, 0.5 * j));
            }
        }

        /// <summary>Angles measured so that the join is down behind the back: the blade always comes round the front.</summary>
        double Round(double a) { double b = Geo.Turn(Face > 0 ? a : Math.PI - a); return (b < -2.3 ? b + Math.PI * 2 : b) * Face; }

        /// <summary>Once the blade is stuck, quick movements of the mouse turn into bursts of force on it.</summary>
        void Flicks(double dt, double power)
        {
            var i = Pad;
            double x = i.Carried ? i.Dx : i.X;
            FlickX += aimed ? x - lastX - (i.Carried ? 0 : V * dt) : 0; FlickY += aimed ? i.Y - lastY : 0;
            aimed = true; lastX = x; lastY = i.Y;
            double fade = Math.Exp(-dt / Rules.FlickOver);
            FlickX *= fade; FlickY *= fade;
            double far = Geo.Or(Geo.Hypot(FlickX, FlickY), 1), speed = far / Rules.FlickOver * i.Time;
            Burst = Stuck != null && Stuck.Wedged && !Down ? Geo.Clamp((speed - Rules.FlickFrom) * Rules.FlickPer, 0, Rules.FlickMost) * Math.Sqrt(power) : 0;
            if (Burst <= 0) return;
            BurstX = FlickX / far; BurstY = FlickY / far;
            Breath = Math.Max(0, Breath - Burst * dt * Rules.FlickCost / Rules.Breath);
        }

        /// <summary>The hand can't leave the arm, nor fold right back into the shoulder, nor go behind the back. And it never lets go of the hilt.</summary>
        public void Hold()
        {
            if (Down) return;
            // A sword that's stuck stays put. It's the body that's held back, as far as that helps.
            if (Stuck != null)
            {
                double most = 0.006;
                for (int n = 0; n < 4 && most > 0; n++)
                {
                    double m = Geo.Clamp(Hx - Within(Hx, Hy).X, -most, most);
                    X += m; Sx += m; most -= Math.Abs(m);
                }
            }
            var at = Within(Hx, Hy);
            double dx = at.X - Hx, dy = at.Y - Hy, l = Geo.Hypot(dx, dy);
            if (l < 1e-7) return;
            Hx = at.X; Hy = at.Y;
            // The hand and the body pull on each other.
            double nx = dx / l, ny = dy / l, v = (Hvx - V) * nx + Hvy * ny;
            if (v >= 0) return;
            double j = -v / (1 / Rules.Weight + nx * nx / Rules.Body);
            Hvx += nx * j / Rules.Weight; Hvy += ny * j / Rules.Weight; V -= nx * j / Rules.Body;
        }

        /// <summary>Fallen: which way, along x.</summary>
        public double Topple;
        double tookUpper, tookLower;
        /// <summary>The sword changes hands: the other one lets go of the shield and reaches for the hilt.</summary>
        public void SwapHands()
        {
            Arm = 1 - Arm; Swap = Rules.SwapTime; Holds = 0; ShieldLost = true; Raised = 0;
            tookUpper = Angle(6 + Arm); tookLower = Angle(2 + Arm);
        }

        // ---------------------------------------------------------------- the skeleton

        struct At4 { public double X, Y, Vx, Vy; }
        At4 Spot(int j)
        {
            if (j != Shoulder) { var p = Joints[j]; return new At4 { X = p.X, Y = p.Y, Vx = p.Vx, Vy = p.Vy }; }
            Joint a = Joints[Hip], b = Joints[Neck];
            const double u = Bones.ShoulderAt;
            return new At4 { X = Geo.Lerp(a.X, b.X, u), Y = Geo.Lerp(a.Y, b.Y, u), Vx = Geo.Lerp(a.Vx, b.Vx, u), Vy = Geo.Lerp(a.Vy, b.Vy, u) };
        }
        /// <summary>Does this joint simply go where it's put?</summary>
        bool Led(int j) => !Down && (j <= Head || j == Bones.Elbow(Arm) || j == Bones.Wrist(Arm));
        double Weigh(int j) => Bones.Weigh[j] + (j == Bones.Wrist(1) && !ShieldLost ? Rules.ShieldWeight : 0);
        /// <summary>Has this limb nothing left to pull with?</summary>
        bool Slack(int j)
        {
            if (Down) return true;
            return j < 7 ? ArmPower(j < 5 ? 0 : 1) < Rules.UselessArm : (Broken & (j < 9 ? 1 : 2)) != 0;
        }
        /// <summary>Whether that joint, a number in Bones.Bends, is broken.</summary>
        public bool IsBroken(int bend) => (Broken & 1 << bend) != 0;

        /// <summary>One step of every joint: where it's meant to be, what pulls it there, how far it may bend.</summary>
        public void Limbs(double dt)
        {
            var P = Joints;
            if (!Down) Stance(dt); else Board(dt);
            // Nobody dies standing on their feet, or neatly on their knees: until the shoulders are down, they keep toppling over.
            if (Down && P[Neck].Y > 0.35) { P[Neck].Vx += Topple * Rules.Topples * dt; P[Head].Vx += Topple * Rules.Topples * dt; }
            foreach (var p in P) { p.Ox = p.X; p.Oy = p.Y; }
            for (int n = 0; n < Bones.Bends.Length; n++) Bend(n, dt);
            for (int j = 0; j < P.Length; j++)
            {
                var p = P[j];
                if (Led(j)) { p.X = p.ToX; p.Y = p.ToY; continue; }
                if (Slack(j)) { p.Vy -= 9.8 * dt; p.Vx *= 1 - dt * 0.8; p.Vy *= 1 - dt * 0.8; }
                else
                {
                    // Muscle: goes along with the movement by itself, and holds against anything else only as hard as it can.
                    double most;
                    if (j >= 7) most = (j == Bones.Ankle(0) || j == Bones.Ankle(1) ? Rules.Ground : Rules.Legs) * (0.4 + 0.6 * Legs[j >= 9 ? 1 : 0]);
                    else if (j == Bones.Wrist(1) && Raised > 0) most = Rules.ShieldHold * Math.Sqrt(ArmPower(1)) * (0.4 + 0.6 * Math.Min(1, Breath / 0.3));
                    else most = Rules.ArmRest;
                    most /= Weigh(j);
                    // As with the sword, no faster than still allows stopping there in time.
                    double ex = p.ToX - p.X, ey = p.ToY - p.Y, e = Geo.Or(Geo.Hypot(ex, ey), 1e-9), v = Math.Min(e * 35, Math.Sqrt(1.4 * most * e));
                    double ax = (p.ToVx + ex / e * v - p.Vx) * 140, ay = (p.ToVy + ey / e * v - p.Vy) * 140, a = Geo.Hypot(ax, ay);
                    if (a > most) { ax *= most / a; ay *= most / a; }
                    p.Vx += (ax + p.ToAx) * dt; p.Vy += (ay + p.ToAy) * dt;
                }
                p.X += p.Vx * dt; p.Y += p.Vy * dt;
            }
            // Bones keep their length, and no joint goes further than it can. Whatever is moved for that pushes back on what moved it.
            for (int n = 0; n < (Down ? Rules.Rounds : Rules.Rounds / 2); n++)
            {
                for (int b = 0; b < Bones.Bends.Length; b++) Limit(b);
                if (Down) { Bone(Hip, Neck, Bones.Trunk); Bone(Neck, Head, Bones.Skull); }
                for (int i = 0; i < 2; i++)
                {
                    Bone(Hip, Bones.Knee(i), Rules.Thigh); Bone(Bones.Knee(i), Bones.Ankle(i), Rules.Shin);
                    if (Down || i != Arm) { Bone(Shoulder, Bones.Elbow(i), Rules.Upper); Bone(Bones.Elbow(i), Bones.Wrist(i), Rules.Lower); }
                }
                for (int j = 0; j < P.Length; j++)
                {
                    if (Led(j)) continue;
                    var p = P[j];
                    double low = j == Hip || j == Neck ? 0.12 : j == Head ? 0.09 : j >= 7 ? 0.075 : 0.045;
                    if (p.Y < low) { p.Y = low; p.X += (p.Ox - p.X) * (Down && j >= 7 ? 0.03 : 0.25); }
                }
            }
            foreach (var p in P) { p.Vx = Geo.Clamp((p.X - p.Ox) / dt, -14, 14); p.Vy = Geo.Clamp((p.Y - p.Oy) / dt, -14, 14); }
            Place();
        }

        // How the angle of a joint changes with where each of the bones' ends is: gathered here, by joint.
        readonly double[] pullX = new double[Bones.Count], pullY = new double[Bones.Count];

        void Pull(int j, double x, double y)
        {
            if (j != Shoulder) { pullX[j] += x; pullY[j] += y; return; }
            const double u = Bones.ShoulderAt;
            pullX[Hip] += x * (1 - u); pullY[Hip] += y * (1 - u); pullX[Neck] += x * u; pullY[Neck] += y * u;
        }

        /// <summary>Works out what to push where to turn a joint, the same twist on both bones and the opposite way round, so that a body can't set itself spinning. Gives back how easily it turns.</summary>
        double Turns(Bones.Bend b, out double speed)
        {
            At4 a1 = Spot(b.FromA), a2 = Spot(b.FromB), c1 = Spot(b.ToA), c2 = Spot(b.ToB);
            double ax = a2.X - a1.X, ay = a2.Y - a1.Y, cx = c2.X - c1.X, cy = c2.Y - c1.Y, k = b.Way * Face;
            double la = Math.Max(ax * ax + ay * ay, 1e-4) * k, lc = Math.Max(cx * cx + cy * cy, 1e-4) * k;
            Array.Clear(pullX, 0, pullX.Length); Array.Clear(pullY, 0, pullY.Length);
            Pull(b.ToB, -cy / lc, cx / lc); Pull(b.ToA, cy / lc, -cx / lc);
            Pull(b.FromB, ay / la, -ax / la); Pull(b.FromA, -ay / la, ax / la);
            double ease = speed = 0;
            for (int j = 0; j < pullX.Length; j++)
            {
                speed += pullX[j] * Joints[j].Vx + pullY[j] * Joints[j].Vy;
                if (!Led(j)) ease += (pullX[j] * pullX[j] + pullY[j] * pullY[j]) / Weigh(j);
            }
            return ease;
        }

        /// <summary>Brings a joint that's past its end back to it.</summary>
        void Limit(int n)
        {
            var b = Bones.Bends[n];
            if (Led(b.ToB)) return;
            double angle = Angle(n), past = Geo.Clamp(angle, (IsBroken(n) ? Bones.Broken : b.Least) - Bones.Give, b.Most + Bones.Give) - angle;
            if (past == 0) return;
            double ease = Turns(b, out _);
            if (ease < 1e-9) return;
            double by = Geo.Clamp(past, -0.2, 0.2) / ease;
            for (int j = 0; j < pullX.Length; j++)
            {
                if (Led(j)) continue;
                Joints[j].X += pullX[j] * by / Weigh(j); Joints[j].Y += pullY[j] * by / Weigh(j);
            }
        }

        /// <summary>Where a hand can really be: no further than the arm, no nearer than it folds, and not behind the back.</summary>
        Vec Within(double x, double y)
        {
            var S = Bones.Bends[6];
            double dx = x - Sx, dy = y - Sy, d = Geo.Or(Geo.Hypot(dx, dy), 1e-6), to = Geo.Clamp(d, Rules.Fold, Rules.Reach), k = Face;
            // From straight down along the body, forwards. The upper arm lies `fold` behind the hand.
            double at = Math.Atan2(dx * k, -dy) + Lean, fold = Math.Acos(Geo.Clamp((Rules.Upper * Rules.Upper + to * to - Rules.Lower * Rules.Lower) / (2 * Rules.Upper * to), -1, 1));
            double low = S.Least + fold + 0.02, high = S.Most + fold - 0.02, mid = (low + high) / 2, a = Geo.Clamp(mid + Geo.Turn(at - mid), low, high) - Lean;
            return new Vec(Sx + Math.Sin(a) * k * to, Sy - Math.Cos(a) * to);
        }

        void Bone(int i, int j, double length)
        {
            At4 a = Spot(i), b = Spot(j);
            double dx = b.X - a.X, dy = b.Y - a.Y, d = Geo.Or(Geo.Hypot(dx, dy), 1e-9);
            const double u = Bones.ShoulderAt;
            double wa = i == Shoulder ? (Down ? (1 - u) * (1 - u) / Weigh(Hip) + u * u / Weigh(Neck) : 0) : Led(i) ? 0 : 1 / Weigh(i), wb = Led(j) ? 0 : 1 / Weigh(j), w = wa + wb;
            if (w == 0) return;
            double m = (d - length) / d / w, mx = dx * m, my = dy * m;
            if (wa != 0)
            {
                if (i != Shoulder) { Joints[i].X += mx * wa; Joints[i].Y += my * wa; }
                else
                {
                    Joints[Hip].X += mx * (1 - u) / Weigh(Hip); Joints[Hip].Y += my * (1 - u) / Weigh(Hip);
                    Joints[Neck].X += mx * u / Weigh(Neck); Joints[Neck].Y += my * u / Weigh(Neck);
                }
            }
            Joints[j].X -= mx * wb; Joints[j].Y -= my * wb;
        }

        /// <summary>How far a joint is bent, the natural way being positive.</summary>
        public double Angle(Bones.Bend b) => Angle(Array.IndexOf(Bones.Bends, b));
        double Angle(int n)
        {
            var b = Bones.Bends[n];
            At4 a1 = Spot(b.FromA), a2 = Spot(b.FromB), c1 = Spot(b.ToA), c2 = Spot(b.ToB);
            double mid = ((IsBroken(n) ? Bones.Broken : b.Least) + b.Most) / 2;
            return mid + Geo.Turn(b.Way * Face * (Math.Atan2(c2.Y - c1.Y, c2.X - c1.X) - Math.Atan2(a2.Y - a1.Y, a2.X - a1.X)) - mid);
        }

        /// <summary>A joint near its end pushes back, and breaks if that's too much for it. In a limp body every joint also drags a little.</summary>
        void Bend(int n, double dt)
        {
            var b = Bones.Bends[n];
            if (Led(b.ToB)) return;
            bool broken = IsBroken(n);
            double angle = Angle(n), least = broken ? Bones.Broken : b.Least, past = angle < least ? least - angle : angle > b.Most ? b.Most - angle : 0;
            if (past == 0 && !Down) return;
            double ease = Turns(b, out double turning), twist = 0;
            if (ease < 1e-9) return;
            if (past != 0)
            {
                if (b.Bears > 0 && !broken && past > 0 && past * b.Stiff > b.Bears && Handled[(b.Knee ? 2 : 0) + b.Limb] > Rules.Felt) { Snap(n, past * b.Stiff); return; }
                twist = (b.Stiff * past - 0.02 * b.Stiff * turning) * dt;
                if (twist * past < 0) twist = 0;
            }
            if (Down) twist -= turning * (1 - Math.Exp(-dt * Rules.Limp)) / ease;
            for (int j = 0; j < pullX.Length; j++)
            {
                if (Led(j)) continue;
                Joints[j].Vx += pullX[j] * twist / Weigh(j); Joints[j].Vy += pullY[j] * twist / Weigh(j);
            }
        }

        public void Snap(int n, double force)
        {
            var b = Bones.Bends[n];
            Broken |= 1 << n; Snapped = b; SnapForce = force;
            if (b.Knee) Legs[b.Limb] *= 0.05; else Arms[b.Limb] *= 0.05;
        }

        void Aim(int j, double x, double y, double dt)
        {
            var t = Joints[j];
            double vx = dt > 0 ? Geo.Clamp((x - t.ToX) / dt, -14, 14) : 0, vy = dt > 0 ? Geo.Clamp((y - t.ToY) / dt, -14, 14) : 0;
            t.ToAx = dt > 0 ? Geo.Clamp((vx - t.ToVx) / dt, -900, 900) : 0; t.ToAy = dt > 0 ? Geo.Clamp((vy - t.ToVy) / dt, -900, 900) : 0;
            t.ToVx = vx; t.ToVy = vy; t.ToX = x; t.ToY = y;
        }

        /// <summary>Where every joint should be, standing.</summary>
        void Stance(double dt)
        {
            double k = Face, ux = Math.Sin(Lean) * k, uy = Math.Cos(Lean), hx = X, hy = 0.885 - 0.345 * Low - Math.Max(0, Lean - 0.1) * 0.2;
            Aim(Hip, hx, hy, dt); Aim(Neck, hx + ux * Bones.Trunk, hy + uy * Bones.Trunk, dt); Aim(Head, hx + ux * (Bones.Trunk + Bones.Skull), hy + uy * (Bones.Trunk + Bones.Skull), dt);
            double x = Sx = hx + ux * 0.46, y = Sy = hy + uy * 0.46;
            for (int i = 0; i < 2; i++)
            {
                var f = Feet[i];
                double far = Geo.Hypot(f.X - hx, f.Y + 0.06 - hy), u = Geo.Clamp(far, 0.3, 0.8655) / far, ax = Geo.Lerp(hx, f.X, u), ay = Geo.Lerp(hy, f.Y + 0.06, u);
                var knee = Geo.Bend(hx, hy, ax, ay, Rules.Thigh, Rules.Shin, k);
                Aim(Bones.Knee(i), knee.X, knee.Y, dt); Aim(Bones.Ankle(i), ax, ay, dt);
                Vec e, w;
                if (i == Arm)
                {
                    Reach(Hx - Dx * 0.02, Hy - Dy * 0.02, out e, out w);
                    // Taking the sword over: from where that arm was to where the hilt needs it.
                    if (Holds < 1) { Bent(e, w, out double upper, out double lower); Between(tookUpper, tookLower, upper, lower, Holds * Holds * (3 - 2 * Holds), out e, out w); }
                }
                else
                {
                    // The shield hangs at the back leg, or comes up between its bearer and the point they aim at.
                    double at = Math.Atan2(Pad.Y - y, Pad.X - x), a = Geo.Clamp(Geo.Turn(k > 0 ? at : Math.PI - at), -1.05, 1.25), r = Raised * Raised * (3 - 2 * Raised), to = k > 0 ? a : Math.PI - a;
                    // It goes round the front, however fast the aim does.
                    if (i == 1) { ShieldTurn = Geo.Turn(ShieldTurn + Geo.Clamp(Geo.Turn((Raised > 0 ? to : k > 0 ? 0 : Math.PI) - ShieldTurn) * 22, -12, 12) * dt); a = Geo.Turn(k > 0 ? ShieldTurn : Math.PI - ShieldTurn); }
                    Reach(x - k * 0.13, y - 0.47, out e, out w);
                    if (r > 0)
                    {
                        // Joint by joint: the straight way there would be through the shoulder.
                        Bent(e, w, out double upper, out double lower);
                        Reach(x + k * Rules.ShieldOut * Math.Cos(a), y + Rules.ShieldOut * Math.Sin(a), out e, out w);
                        Bent(e, w, out double upper2, out double lower2);
                        Between(upper, lower, upper2, lower2, r, out e, out w);
                    }
                }
                Aim(Bones.Elbow(i), e.X, e.Y, dt); Aim(Bones.Wrist(i), w.X, w.Y, dt);
            }
        }

        /// <summary>Elbow and wrist of an arm with its hand there, or as near as it gets.</summary>
        void Reach(double x, double y, out Vec e, out Vec w) { w = Within(x, y); e = Geo.Bend(Sx, Sy, w.X, w.Y, Rules.Upper, Rules.Lower, -Face); }
        /// <summary>How far that bends the shoulder and the elbow, as Angle measures it.</summary>
        void Bent(Vec e, Vec w, out double upper, out double lower)
        {
            double up = Math.Atan2(e.Y - Sy, e.X - Sx), lo = Math.Atan2(w.Y - e.Y, w.X - e.X);
            upper = 1 + Geo.Turn(Face * (up - Hang) - 1); lower = 1.25 + Geo.Turn(Face * (lo - up) - 1.25);
        }
        /// <summary>The arm `u` of the way from one bend to another.</summary>
        void Between(double upper, double lower, double upper2, double lower2, double u, out Vec e, out Vec w)
        {
            double up = Hang + Face * Geo.Lerp(upper, upper2, u), lo = up + Face * Geo.Lerp(lower, lower2, u);
            e = new Vec(Sx + Math.Cos(up) * Rules.Upper, Sy + Math.Sin(up) * Rules.Upper);
            w = new Vec(e.X + Math.Cos(lo) * Rules.Lower, e.Y + Math.Sin(lo) * Rules.Lower);
        }
        /// <summary>Which way an arm hangs along the body.</summary>
        double Hang => Math.Atan2(-Math.Cos(Lean), -Math.Sin(Lean) * Face);

        /// <summary>A fallen body's shield goes along with the forearm it's strapped to, and lies down flat when it meets the floor.</summary>
        void Board(double dt)
        {
            Joint e = Joints[Bones.Elbow(1)], w = Joints[Bones.Wrist(1)];
            ShieldTurn += Geo.Turn(Math.Atan2(w.Y - e.Y, w.X - e.X) + Face * Math.PI / 2 - ShieldTurn) * (1 - Math.Exp(-dt * 14));
            double x = Math.Cos(ShieldTurn), y = Math.Sin(ShieldTurn), most = Geo.Clamp((w.Y + y * 0.05) / Rules.ShieldHalf, 0, 1);
            if (Math.Abs(x) > most) ShieldTurn = Math.Atan2(y < 0 ? -Math.Sqrt(1 - most * most) : Math.Sqrt(1 - most * most), x < 0 ? -most : most);
            ShieldTurn = Geo.Turn(ShieldTurn);
        }

        /// <summary>Puts the body where its joints are.</summary>
        void Place()
        {
            double k = Face;
            var P = Joints;
            Vec On(Bones.Spot s) => new Vec(Geo.Lerp(P[s.A].X, P[s.B].X, s.U), Geo.Lerp(P[s.A].Y, P[s.B].Y, s.U));
            for (int n = 0; n < Parts.Length; n++) { Vec a = On(Bones.Ends[n, 0]), b = On(Bones.Ends[n, 1]); Parts[n] = new Seg(a.X, a.Y, b.X, b.Y); }
            for (int i = 0; i < 2; i++)
            {
                Joint w = P[Bones.Wrist(i)], e = P[Bones.Elbow(i)];
                double dx = w.X - e.X, dy = w.Y - e.Y, l = Geo.Or(Geo.Hypot(dx, dy), 1e-9);
                dx /= l; dy /= l;
                if (!Down && i == Arm && Holds >= 1) { dx = Dx; dy = Dy; }
                else if (i == 1 && Raised > 0.5) { dx = -Math.Sin(ShieldTurn) * k; dy = Math.Cos(ShieldTurn) * k; } // a fist round the shield's grip
                Parts[6 + i * 3].Bx = w.X + dx * 0.055; Parts[6 + i * 3].By = Math.Max(0.04, w.Y + dy * 0.055);
                // A foot on the floor lies flat. Off it, it hangs from the shin.
                Joint a = P[Bones.Ankle(i)], n = P[Bones.Knee(i)];
                double off = Down ? 1 : Geo.Clamp(Geo.Hypot(a.X - a.ToX, a.Y - a.ToY) / 0.12 - 0.3, 0, 1);
                double sx = (a.X - n.X) / Rules.Shin * off, sy = (a.Y - n.Y) / Rules.Shin * off - (1 - off), s = Geo.Or(Geo.Hypot(sx, sy), 1e-9);
                sx /= s; sy /= s;
                double hx = a.X + sx * 0.06, hy = a.Y + sy * 0.06;
                Parts[12 + i * 3] = new Seg(hx + k * sy * 0.03, Math.Max(0.034, hy - k * sx * 0.03), hx - k * sy * 0.15, Math.Max(0.034, hy + k * sx * 0.15));
            }
        }

        /// <summary>Puts everything where it's meant to be, at once.</summary>
        public void Settle()
        {
            Stance(0);
            foreach (var p in Joints) { p.X = p.ToX; p.Y = p.ToY; p.Vx = p.Vy = 0; }
            Place();
        }

        // ---------------------------------------------------------------- being touched

        /// <summary>A place on the body, `t` along part n, is carried by up to four joints: which ones, and how much of it each has.</summary>
        static void Carried(int n, double t, int[] who, double[] share)
        {
            Bones.Spot a = Bones.Ends[n, 0], b = Bones.Ends[n, 1];
            who[0] = a.A; share[0] = (1 - t) * (1 - a.U);
            who[1] = a.U != 0 ? a.B : -1; share[1] = (1 - t) * a.U;
            who[2] = b.A; share[2] = t * (1 - b.U);
            who[3] = b.U != 0 ? b.B : -1; share[3] = t * b.U;
        }
        readonly int[] who4 = new int[4];
        readonly double[] share4 = new double[4];

        /// <summary>How fast that place moves.</summary>
        public Vec Moves(int n, double t)
        {
            double x = 0, y = 0;
            Carried(n, t, who4, share4);
            for (int i = 0; i < 4; i++) if (who4[i] >= 0) { x += Joints[who4[i]].Vx * share4[i]; y += Joints[who4[i]].Vy * share4[i]; }
            return new Vec(x, y);
        }
        double Yields(int j) => !Led(j) ? 1 / Weigh(j) : j <= Head ? 1 / Rules.Body : j == Bones.Wrist(Arm) ? 1 / Rules.Weight : 0.24;
        /// <summary>How easily it's pushed.</summary>
        public double Heft(int n, double t)
        {
            double k = 0;
            Carried(n, t, who4, share4);
            for (int i = 0; i < 4; i++) if (who4[i] >= 0) k += share4[i] * share4[i] * Yields(who4[i]);
            return k;
        }
        /// <summary>Pushes it, in newton-seconds.</summary>
        public void Shove(int n, double t, double jx, double jy)
        {
            if (n >= 4 && !Leaned) Handled[(n - 4) / 3] += Geo.Hypot(jx, jy);
            Carried(n, t, who4, share4);
            for (int i = 0; i < 4; i++)
            {
                int j = who4[i];
                if (j < 0) continue;
                double x = jx * share4[i], y = jy * share4[i], m = Yields(j);
                Joints[j].Vx += x * m; Joints[j].Vy += y * m;
                if (!Led(j)) continue;
                if (j <= Head) V += x / Rules.Body;
                else if (j == Bones.Wrist(Arm)) { Hvx += x / Rules.Weight; Hvy += y / Rules.Weight; }
                else
                {
                    V += x / 2 / Rules.Body; Hvx += x / 2 / Rules.Weight; Hvy += y / 2 / Rules.Weight;
                    // The sword arm, stretched out: is this pushing its elbow the wrong way?
                    double dx = Hx - Sx, dy = Hy - Sy, d = Geo.Hypot(dx, dy);
                    if (d > 0.52) Strain += Math.Max(0, (dx * y - dy * x) / d * Face) * 0.142 / 0.01;
                }
            }
        }

        /// <summary>Moves it, as far as its joints are free to go: what Shove does for speed.</summary>
        public void Nudge(int n, double t, double x, double y)
        {
            Carried(n, t, who4, share4);
            for (int i = 0; i < 4; i++)
            {
                int j = who4[i];
                if (j < 0 || Led(j)) continue;
                double m = share4[i] / Weigh(j);
                Joints[j].X += x * m; Joints[j].Y += y * m;
            }
        }

        /// <summary>From a part's own measure (metres along it, metres forward of its middle) to the world, and back.</summary>
        public Vec World(int n, double along, double forward)
        {
            var q = Parts[n];
            double l = Geo.Or(Geo.Hypot(q.Bx - q.Ax, q.By - q.Ay), 1e-9), x = (q.Bx - q.Ax) / l, y = (q.By - q.Ay) / l, s = Part.All[n].Of.Side * Face;
            return new Vec(q.Ax + x * along + y * s * forward, q.Ay + y * along - x * s * forward);
        }
        public Vec Local(int n, double wx, double wy)
        {
            var q = Parts[n];
            double l = Geo.Or(Geo.Hypot(q.Bx - q.Ax, q.By - q.Ay), 1e-9), x = (q.Bx - q.Ax) / l, y = (q.By - q.Ay) / l, s = Part.All[n].Of.Side * Face;
            return new Vec((wx - q.Ax) * x + (wy - q.Ay) * y, ((wx - q.Ax) * y - (wy - q.Ay) * x) * s);
        }
        public double Length(int n) => Geo.Hypot(Parts[n].Bx - Parts[n].Ax, Parts[n].By - Parts[n].Ay);

        // ---------------------------------------------------------------- the shield

        /// <summary>The shield seen edge on, from its lower to its upper rim.</summary>
        public Seg ShieldLine
        {
            get
            {
                var w = Joints[Bones.Wrist(1)];
                double x = Math.Cos(ShieldTurn), y = Math.Sin(ShieldTurn), h = Rules.ShieldHalf, k = Face, cx = w.X + x * 0.05, cy = w.Y + y * 0.05;
                return new Seg(cx + y * h * k, cy - x * h * k, cx - y * h * k, cy + x * h * k);
            }
        }
        /// <summary>The shield, for the same sums as a sword.</summary>
        public ISteel Shield { get { wood.Take(); return wood; } }

        sealed class Wood : ISteel
        {
            readonly Fighter f;
            Seg line;
            double long_;
            public Wood(Fighter f) => this.f = f;
            public void Take() { line = f.ShieldLine; long_ = Geo.Hypot(line.Bx - line.Ax, line.By - line.Ay); }
            Joint Wrist => f.Joints[Bones.Wrist(1)];
            double Weight => f.Weigh(Bones.Wrist(1));
            public int Who => f.Who;
            public Fighter Board => f;
            public double Hx => line.Ax;
            public double Hy => line.Ay;
            public double Dx => (line.Bx - line.Ax) / long_;
            public double Dy => (line.By - line.Ay) / long_;
            public Vec Speed(double s) => new Vec(Wrist.Vx, Wrist.Vy);
            public double GiveAt(double s, double nx, double ny) => 1 / Weight;
            public void Hit(double s, double nx, double ny, double j) { Wrist.Vx += nx * j / Weight; Wrist.Vy += ny * j / Weight; f.Handled[1] += j; }
            public void Shift(double s, double nx, double ny, double by) { Wrist.X += nx * by; Wrist.Y += ny * by; }
        }
    }
}
