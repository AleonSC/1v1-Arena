using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>
    /// What the weapons do. A spinning one has a weight and a speed of its own: when a tooth gets hold of something, what the two
    /// exchange follows from how heavy both are at that very spot, and how fast that is; the energy that is lost goes into the metal.
    /// Whoever hits hard is thrown back as hard.
    /// </summary>
    public sealed partial class Box
    {
        /// <summary>Where an arm points at the angle it has, from its hub, in the robot's space.</summary>
        public static Vector3 Arm(Robot r, float angle)
        {
            var s = r.Spec;
            switch (r.Build.Weapon)
            {
                case Weapon.Hammer: float a = 0.22f + angle; return new Vector3(0f, Mathf.Sin(a), -Mathf.Cos(a)) * s.Radius;
                case Weapon.Flipper: float f = FlipperRest(s) + angle; return new Vector3(0f, Mathf.Sin(f), Mathf.Cos(f)) * s.Radius;
                case Weapon.Crusher: float c = 0.95f - 1.35f * angle; return new Vector3(0f, Mathf.Sin(c), Mathf.Cos(c)) * s.Radius;
                case Weapon.Saw: float w = 0.75f - 1.0f * angle; return new Vector3(0f, Mathf.Sin(w), Mathf.Cos(w)) * 0.24f;
                default: return Vector3.zero;
            }
        }
        /// <summary>Its plate lies from the hinge on top down to just above the floor.</summary>
        static float FlipperRest(Spec s) => -Mathf.Asin(Mathf.Clamp01((s.Hub.y - s.Middle.y + s.Half(1) + Spec.Clearance - 0.02f) / s.Radius));
        public const float FlipperMost = 1.35f, HammerMost = 3.75f;
        static Vector3 Jaws(Robot r) => r.Spec.Middle + new Vector3(0f, 0.02f, r.Spec.Half(2) + 0.16f);

        /// <summary>Once a frame: what the driver wants of it.</summary>
        void Use(int p, in Pad pad)
        {
            var r = Robots[p];
            bool fire = pad.Fire && !r.WasFire, alt = pad.Alt && !r.WasAlt;
            r.WasFire = pad.Fire; r.WasAlt = pad.Alt;
            r.Wait = Mathf.Max(0f, r.Wait - Rules.Frame);
            r.Hush = Mathf.Max(0f, r.Hush - Rules.Frame);
            r.Held = pad.Fire && r.WeaponWorks;
            if (!r.WeaponWorks) r.On = false;
            var kind = r.Build.Weapon;
            if (alt && r.Build.Extra == Extra.Righter && r.Powered && r.Ay.y < 0.45f && r.Wait <= 0f && r.At.y < 0.9f)
            {
                // An arm on its roof kicks the floor, a little off the middle: up it goes, and round.
                r.Wait = 1.6f;
                Vector3 foot = r.At + r.Ax * 0.13f;
                r.Push(Vector3.up * (r.Spec.Mass * 3.9f), new Vector3(foot.x, r.At.y, foot.z));
                Tell(Happening.Righted, p, 0, r.At);
                return;
            }
            if (!r.WeaponWorks) return;
            if (r.Spec.Weapon.Spins)
            {
                if (fire) r.On = !r.On;
                if (alt) r.Reverse = !r.Reverse;
            }
            else if (fire && r.Wait <= 0f && r.Shot <= 0f)
            {
                if (kind == Weapon.Flipper && r.Gas > 0.07f) { r.Shot = 0.22f; r.Wait = Rules.FlipWait; Tell(Happening.Flip, p, 0, r.World(r.Spec.Hub), Vector3.up, r.Gas); }
                if (kind == Weapon.Hammer) { r.Shot = 0.42f; r.Wait = r.Ay.y > 0.3f ? Rules.SwingWait : 1f; Tell(Happening.Swing, p, 0, r.World(r.Spec.Hub)); }
            }
        }

        /// <summary>How fast a spot on the weapon goes.</summary>
        static Vector3 ToolVel(Robot r, Vector3 at) => r.VelAt(at) + Vector3.Cross(WeaponAxis(r) * r.Rate, at - r.World(r.Spec.Hub));

        /// <summary>A push on the weapon: what would turn it, turns it, and the rest goes through its hub into the robot.</summary>
        static void PushTool(Robot r, Vector3 impulse, Vector3 at)
        {
            Vector3 hub = r.World(r.Spec.Hub), axis = WeaponAxis(r), twist = Vector3.Cross(at - hub, impulse);
            float round = Vector3.Dot(twist, axis);
            r.Vel += impulse * r.InvMass;
            r.Spin += r.Twist(Vector3.Cross(hub - r.At, impulse) + twist - axis * round);
            r.Rate += round / r.Spec.WeaponInertia;
        }

        static float GiveTool(Robot r, Vector3 at, Vector3 way)
        {
            Vector3 hub = r.World(r.Spec.Hub), axis = WeaponAxis(r), twist = Vector3.Cross(at - hub, way);
            float round = Vector3.Dot(twist, axis);
            Vector3 spin = r.Twist(Vector3.Cross(hub - r.At, way) + twist - axis * round);
            return r.InvMass + Vector3.Dot(Vector3.Cross(spin, at - r.At), way) + round * round / r.Spec.WeaponInertia;
        }

        /// <summary>The motor's twist on the weapon, and the weapon's on the robot.</summary>
        static void Motor(Robot r, float change, float share = 1f)
        {
            r.Rate += change;
            r.Spin -= r.Twist(WeaponAxis(r) * (change * r.Spec.WeaponInertia * share));
        }

        void Work(int p, float h)
        {
            var r = Robots[p];
            var s = r.Spec;
            switch (r.Build.Weapon)
            {
                case Weapon.Disc: case Weapon.Drum: case Weapon.Bar: case Weapon.Shell: Spinner(p, r, s, h); break;
                case Weapon.Flipper: Flipper(p, r, s, h); break;
                case Weapon.Hammer: Hammer(p, r, s, h); break;
                case Weapon.Crusher: Crusher(p, r, s, h); break;
                case Weapon.Saw: Saw(p, r, s, h); break;
                case Weapon.Flame: Flame(p, r, s, h); break;
            }
        }

        // ---------------------------------------------------------------- what spins

        /// <summary>What a spot in the world is inside of, of one robot. what: as in Happening.Strike. index: the plate or the wheel.</summary>
        float Probe(Robot o, Vector3 at, out int what, out int index)
        {
            what = 0; index = 0;
            var s = o.Spec;
            Vector3 q = o.Local(at);
            if (q.sqrMagnitude > s.Reach * s.Reach) return 0f;
            if (s.Weapon.Spins && o.Armed)
            {
                Vector3 d = q - s.Hub;
                float along = s.Axis.y > 0.5f ? d.y : d.x, far = s.Axis.y > 0.5f ? new Vector2(d.x, d.z).magnitude : new Vector2(d.y, d.z).magnitude;
                if (Mathf.Abs(along) < s.HalfWidth + 0.022f && far < s.Radius) { what = 2; return s.Radius - far; }
            }
            for (int i = 0; i < s.Drive.Feet; i++)
            {
                if (o.Feet[i] <= 0f) continue;
                Vector3 d = q - s.Feet[i];
                float r = Mathf.Max(0.075f, s.Drive.Radius);
                if (Mathf.Abs(d.x) > 0.05f || d.y * d.y + d.z * d.z > r * r) continue;
                what = 1; index = i;
                return r - Mathf.Sqrt(d.y * d.y + d.z * d.z);
            }
            float deep = s.Depth(q, out index);
            return Mathf.Max(0f, deep);
        }

        void Spinner(int p, Robot r, Spec s, float h)
        {
            if (!r.Armed) { r.Rate = 0f; return; }
            // Discs and drums come up at the front.
            float way = (s.Axis.x > 0.5f ? -1f : 1f) * (r.Reverse ? -1f : 1f), want = r.On ? s.Weapon.Rate * way * r.Juice : 0f;
            if (r.On)
            {
                float most = s.Power * Rules.WindUp * r.Juice / (s.WeaponInertia * Mathf.Max(Mathf.Abs(r.Rate), s.Weapon.Rate * 0.22f)) * h;
                Motor(r, Mathf.Clamp(want - r.Rate, -most, most));
            }
            else Motor(r, -r.Rate * 0.35f * h);
            float from = r.Angle, sweep = r.Rate * h;
            r.Angle = Mathf.Repeat(from + sweep, 2f * Mathf.PI);
            float tip = Mathf.Abs(r.Rate) * s.Radius;
            if (tip < 7f) return;

            Robot o = Robots[1 - p];
            Vector3 hub = r.World(s.Hub), axis = WeaponAxis(r), e1 = r.Az, e2 = Vector3.Cross(axis, e1);
            float near = o.Spec.Reach + s.Radius + 0.05f;
            bool close = r.Wait <= 0f && (o.At - hub).sqrMagnitude < near * near, edge = Mathf.Abs(hub.x) > Rules.Half - s.Radius || Mathf.Abs(hub.z) > Rules.Half - s.Radius || hub.y < s.Radius + s.HalfWidth;
            if (!close && !edge) return;

            // All round its rim: where is it deepest in something, of the spots that a tooth goes through in this step?
            int round = r.Build.Weapon == Weapon.Drum ? 16 : 28, wide = r.Build.Weapon == Weapon.Drum ? 5 : 2;
            float gap = 2f * Mathf.PI / s.Weapon.Teeth, best = 0f;
            int what = 0, index = 0;
            Vector3 spot = default;
            for (int i = 0; i < round; i++)
            {
                float angle = i * 2f * Mathf.PI / round, on = Mathf.Repeat((angle - from) * Mathf.Sign(sweep), gap);
                if (on >= Mathf.Abs(sweep) + 2f * Mathf.PI / round) continue;
                Vector3 rim = hub + (e1 * Mathf.Cos(angle) + e2 * Mathf.Sin(angle)) * s.Radius;
                for (int k = 0; k < wide; k++)
                {
                    Vector3 at = rim + axis * (s.HalfWidth * (k * 2f / (wide - 1) - 1f));
                    float deep = 0f;
                    int w = 3, x = 0;
                    if (close) deep = Probe(o, at, out w, out x);
                    if (deep <= 0f && edge)
                    {
                        w = 3; x = 0;
                        deep = Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) - Rules.Half;
                        if (deep > 0f) x = Mathf.Abs(at.x) > Mathf.Abs(at.z) ? 1 : 2;
                        else if (at.y < -0.012f && !(PitOpen && Mathf.Abs(at.x) < Rules.PitHalf && Mathf.Abs(at.z) < Rules.PitHalf)) deep = -0.012f - at.y;
                    }
                    if (deep > best) { best = deep; what = w; index = x; spot = at; }
                }
            }
            if (best < 0.0015f) return;

            // Wound up, a whole tooth gets hold: that's a blow, and the spin is gone with it. If not, it only scrapes along.
            bool blow = what < 3 && !o.Dead && Mathf.Abs(r.Rate) > s.Weapon.Rate * Rules.BlowAt;
            float bite = blow ? 1f : Mathf.Clamp01(best / 0.022f) * (what < 3 ? 0.05f : 0.5f);
            Vector3 speed = ToolVel(r, spot), out_ = (spot - hub).normalized, along = Vector3.Cross(axis * Mathf.Sign(r.Rate), out_);
            Vector3 dir = (along * 0.92f + out_ * 0.39f).normalized;
            if (what == 3)
            {
                // The box doesn't give way, so all of it comes back.
                Vector3 n = index == 0 ? Vector3.up : index == 1 ? new Vector3(-Mathf.Sign(spot.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(spot.z));
                dir = (along * 0.6f - n * 0.8f).normalized;
                bite *= 0.05f;
            }
            float v = Vector3.Dot(speed, dir) - (what == 3 ? 0f : what == 2 ? Vector3.Dot(ToolVel(o, spot), dir) : Vector3.Dot(o.VelAt(spot), dir));
            if (v < 3f) return;
            float give = GiveTool(r, spot, dir) + (what == 3 ? 0f : what == 2 ? GiveTool(o, spot, dir) : o.Give(spot, dir));
            float push = v / give * bite * (what == 1 ? 0.6f : 1f), energy = 0.5f * v * v / give * bite;
            PushTool(r, -dir * push, spot);
            if (what == 2) PushTool(o, dir * push, spot); else if (what < 2) o.Push(dir * push, spot);
            int since = Moments.Count;
            float before = o.Frame, loss = blow ? Loss(1 - p, spot, energy) * (what == 0 ? 1f : 0.65f) : 0f;
            if (energy > 700f || r.Hush <= 0f) { Tell(Happening.Strike, p, what, spot, dir, energy); r.Hush = 0.12f; }
            Wear(p, energy * (what == 2 ? 0.5f : what == 3 ? 0.25f : Rules.Recoil));
            switch (what)
            {
                case 0: Hurt(1 - p, o.Local(spot), o.In(dir), energy, 0f); break;
                case 1: Foot(1 - p, index, energy); Shake(1 - p, energy * 0.4f); break;
                case 2: Wear(1 - p, energy * 0.5f); Shake(1 - p, energy * 0.25f); Shake(p, energy * 0.25f); break;
            }
            if (!blow) return;
            r.Wait = Rules.BlowWait;
            Blow(1 - p, spot, dir, loss, since, before);
        }

        // ---------------------------------------------------------------- what swings

        /// <summary>The end of an arm on the floor: it pushes the robot that swings it away. That's how one gets back on its feet.</summary>
        bool Lever(Robot r, Vector3 at)
        {
            if (at.y > 0f || PitOpen && Mathf.Abs(at.x) < Rules.PitHalf && Mathf.Abs(at.z) < Rules.PitHalf) return false;
            float into = -ToolVel(r, at).y;
            if (into > 0f) PushTool(r, Vector3.up * ((into + Mathf.Min(1f, -at.y * 20f)) / GiveTool(r, at, Vector3.up)), at);
            return true;
        }

        void Flipper(int p, Robot r, Spec s, float h)
        {
            if (!r.Armed) return;
            if (r.Shot > 0f)
            {
                r.Shot -= h;
                if (r.Rate <= 0f) r.Grip = 0f; // the start of a shot: nobody thrown yet
                // Gas that gets less with every shot, and less as the ram goes out.
                Motor(r, s.Power * (0.4f + 0.6f * r.Gas) * (1f - 0.45f * r.Angle / FlipperMost) / s.WeaponInertia * h);
                if (r.Shot <= 0f) r.Gas = Mathf.Max(0f, r.Gas - 0.065f);
            }
            else Motor(r, Mathf.Clamp(-3.2f - r.Rate, -90f * h, 90f * h));
            r.Angle += r.Rate * h;
            if (r.Angle >= FlipperMost || r.Angle <= 0f)
            {
                // At the end of its travel it takes the robot along.
                r.Angle = Mathf.Clamp(r.Angle, 0f, FlipperMost);
                if (r.Angle > 0f == r.Rate > 0f) Motor(r, -r.Rate);
                if (r.Angle > 0f) r.Shot = Mathf.Min(r.Shot, h);
            }
            if (r.Rate <= 0f && r.Angle <= 0f) return;
            Vector3 arm = Arm(r, r.Angle), tip = r.World(s.Hub + arm);
            Lever(r, tip);

            // What of the other one lies on it?
            Robot o = Robots[1 - p];
            if ((o.At - tip).sqrMagnitude > 4f) return;
            Vector3 along = arm.normalized, n = Vector3.Cross(along, Vector3.right).normalized; // up, in the robot's space
            if (n.y < 0f && r.Angle < 1f) n = -n;
            float low = 0.02f;
            Vector3 sum = default;
            int many = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < o.Spec.Points.Length; i++)
                {
                    Vector3 q = r.Local(o.World(o.Spec.Points[i])) - s.Hub;
                    float far = Vector3.Dot(q, along), up = Vector3.Dot(q, n);
                    if (Mathf.Abs(q.x) > s.HalfWidth + 0.06f || far < s.Radius * 0.2f || far > s.Radius + 0.05f || up < -0.2f || up > 0.02f) continue;
                    if (pass == 0) low = Mathf.Min(low, up);
                    else if (up < low + 0.02f) { sum += q; many++; }
                }
            if (many == 0) return;
            Vector3 at = r.World(s.Hub + sum / many), lift = r.Out(n);
            float v = Vector3.Dot(ToolVel(r, at) - o.VelAt(at), lift);
            if (v <= 0f) return;
            float push = v / (GiveTool(r, at, lift) + o.Give(at, lift));
            PushTool(r, -lift * push, at);
            o.Push(lift * push, at);
            r.Grip += push * o.InvMass;
            if (r.Grip > 2f && r.Grip - push * o.InvMass <= 2f) { o.Thrown = true; Blow(1 - p, at, lift, Rules.BlowToss, Moments.Count, o.Frame); }
        }

        void Hammer(int p, Robot r, Spec s, float h)
        {
            if (!r.Armed) return;
            // On its feet it braces itself: all of the recoil would tip it over backwards, and the head would come down on nothing.
            float share = r.Ay.y > 0.3f ? 0.12f : 1f;
            if (r.Shot > 0f)
            {
                r.Shot -= h;
                Motor(r, s.Power / s.WeaponInertia * h, share);
            }
            else Motor(r, Mathf.Clamp(-5.5f - r.Rate, -120f * h, 120f * h), share);
            r.Angle += r.Rate * h;
            if (r.Angle > HammerMost || r.Angle < 0f)
            {
                r.Angle = Mathf.Clamp(r.Angle, 0f, HammerMost);
                if (r.Angle > 0f == r.Rate > 0f) Motor(r, -r.Rate, share);
                if (r.Angle > 0f) r.Shot = 0f;
            }
            Vector3 arm = Arm(r, r.Angle), head = r.World(s.Hub + arm);
            if (r.Angle > 0.05f && Lever(r, head) && r.Ay.y > 0.3f) { if (r.Shot > 0f) Tell(Happening.Strike, p, 3, head, Vector3.up, 900f); r.Shot = 0f; }
            if (r.Shot <= 0f || r.Rate < 4f) return;
            Robot o = Robots[1 - p];
            // Its head is as wide as a hand, and the end of the arm counts too: what looks like a hit is one.
            float deep = 0f;
            int what = 0, index = 0;
            Vector3 end = head;
            for (int k = 0; k < 9 && deep <= 0f; k++)
            {
                head = end + r.Ax * (k % 3 == 0 ? 0f : k % 3 == 1 ? 0.13f : -0.13f) - (end - r.World(s.Hub)) * (0.18f * (k / 3));
                deep = Probe(o, head, out what, out index);
            }
            if (deep <= 0f) return;
            Vector3 speed = ToolVel(r, head) - o.VelAt(head);
            float v = speed.magnitude;
            Vector3 dir = speed / Mathf.Max(v, 0.01f);
            float give = GiveTool(r, head, dir) + o.Give(head, dir), push = v / give, energy = 0.5f * v * v / give;
            PushTool(r, -dir * push * 0.35f, head); // braced, as above: it doesn't throw itself over
            r.Rate = Mathf.Min(r.Rate, -3f);
            o.Push(dir * push * 1.1f, head);
            r.Shot = 0f;
            int since = Moments.Count;
            float before = o.Frame, loss = Loss(1 - p, head, energy * 2.4f) * Rules.BlowHammer * (what == 0 ? 1f : 0.65f);
            Tell(Happening.Strike, p, what, head, dir, energy * 2.4f);
            Wear(p, energy * 0.3f);
            // All of it goes through a spot as big as a coin.
            if (what == 1) Foot(1 - p, index, energy * 2.4f);
            else if (what == 2) Wear(1 - p, energy * 2f);
            else Hurt(1 - p, o.Local(head), o.In(dir), energy * 1.7f, 0.45f);
            Blow(1 - p, head, dir, loss, since, before);
        }

        // ---------------------------------------------------------------- what holds on

        void Crusher(int p, Robot r, Spec s, float h)
        {
            Robot o = Robots[1 - p];
            bool shut = r.Held && r.Wait <= 0f;
            if (!r.Biting)
            {
                r.Angle = Mathf.MoveTowards(r.Angle, shut ? 1f : 0f, h * (shut ? 4.5f : 2f));
                r.Grip = 0f;
                if (!shut || r.Angle < 0.5f || r.Angle > 0.95f || o.Dead) return;
                Vector3 jaws = r.World(Jaws(r));
                if (o.Spec.Depth(o.Local(jaws), out _) < -0.03f) return;
                r.Biting = true;
                r.Bite = o.Local(jaws);
                Tell(Happening.Bite, p, 0, jaws);
            }
            r.Grip += h;
            Vector3 spot = o.World(r.Bite), mouth = r.World(Jaws(r));
            if (!shut || r.Grip > 4.4f || (spot - mouth).sqrMagnitude > 0.09f || o.Dead)
            {
                r.Biting = false;
                r.Wait = Rules.JawsWait;
                Tell(Happening.Loose, p, 0, spot);
                return;
            }
            // The claw comes down on them, in the nearest plate that looks its way.
            r.Angle = Mathf.MoveTowards(r.Angle, 0.68f + 0.04f * r.Grip, h * 3f);
            Vector3 down = o.In(-r.Ay);
            int face = 0;
            for (int f = 1; f < 6; f++) if (Vector3.Dot(o.Spec.Normals[f], down) < Vector3.Dot(o.Spec.Normals[face], down)) face = f;
            Vector3 on = r.Bite - o.Spec.Normals[face] * (Vector3.Dot(o.Spec.Normals[face], r.Bite) - o.Spec.Offsets[face]);
            Hurt(1 - p, on, down, s.Power * r.Juice * Mathf.Clamp01(r.Grip * 1.5f) * h, 0.35f, false, true);
            if (Now(0.25f, h, r.Grip)) Tell(Happening.Cut, p, 2, o.World(on), r.Ay, s.Power * 0.25f);
            if (Now(Rules.JawsEvery, h, r.Grip) && r.Grip > h * 2f) Blow(1 - p, o.World(on), -r.Ay, Rules.BlowJaws, Moments.Count, o.Frame); // crunch
        }

        /// <summary>Every so many seconds, by a clock.</summary>
        static bool Now(float every, float h, float clock) => Mathf.Repeat(clock, every) < h;

        void Saw(int p, Robot r, Spec s, float h)
        {
            if (!r.Armed) return;
            r.Angle = Mathf.MoveTowards(r.Angle, r.Held ? 1f : 0f, h * 4f);
            r.Rate = Mathf.MoveTowards(r.Rate, r.Held ? s.Weapon.Rate : 0f, h * (r.Held ? 700f : 260f)); // too light to push anything about
            if (!r.Held || r.Rate < s.Weapon.Rate * 0.5f) { r.Grip = 0f; return; }
            Robot o = Robots[1 - p];
            Vector3 middle = r.World(s.Hub + Arm(r, r.Angle));
            if ((o.At - middle).sqrMagnitude > 4f) return;
            float best = 0f;
            int what = 0, index = 0;
            Vector3 spot = default;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Vector3 at = middle + (r.Az * Mathf.Cos(a) - r.Ay * Mathf.Sin(a)) * s.Radius;
                float deep = Probe(o, at, out int w, out int x);
                if (deep > best) { best = deep; what = w; index = x; spot = at; }
            }
            if (best <= 0f) { r.Grip = Mathf.Max(0f, r.Grip - h); return; }
            r.Grip += h;
            float e = s.Power * r.Juice * Mathf.Clamp01(best / 0.02f) * h;
            Vector3 drag = (r.Ay * -0.5f + r.Az * 0.8f) * (170f * h);
            o.Push(drag, spot); r.Push(-drag, spot);
            if (what == 0) Hurt(1 - p, o.Local(spot), o.In(r.Az), e * o.Spec.Metal.Cut, 0.1f, false, true);
            else if (what == 1) Foot(1 - p, index, e * 1.3f);
            else Wear(1 - p, e * 0.6f);
            Wear(p, e * 0.05f);
            if (r.Grip > Rules.SawBites) { r.Grip = 0f; Blow(1 - p, spot, r.Az, Rules.BlowSaw, Moments.Count, o.Frame); }
            if (Now(0.1f, h, r.Grip)) Tell(Happening.Cut, p, 0, spot, (r.Ay + r.Az * 0.4f).normalized, s.Power * 0.1f);
        }

        void Flame(int p, Robot r, Spec s, float h)
        {
            if (!r.Held || r.Gas <= 0f) { r.Rate = Mathf.MoveTowards(r.Rate, 0f, h * 6f); return; }
            r.Rate = Mathf.MoveTowards(r.Rate, 1f, h * 6f);
            r.Gas = Mathf.Max(0f, r.Gas - h / 17f);
            Robot o = Robots[1 - p];
            Vector3 from = r.World(s.Hub);
            if ((o.At - from).sqrMagnitude > 9f) return;
            for (float far = 0.08f; far < s.Radius; far += 0.08f)
            {
                Vector3 at = from + r.Az * far + Vector3.up * (far * far * 0.06f);
                Vector3 q = o.Local(at);
                if (o.Spec.Depth(q, out _) < -0.05f * far - 0.01f) continue;
                float e = s.Power * r.Juice * r.Rate * (1f - 0.45f * far / s.Radius) * h;
                Hurt(1 - p, q, o.In(r.Az), e * o.Spec.Metal.Burn, 0f, false, true);
                o.Heat = Mathf.Min(1.6f, o.Heat + e / 26000f);
                r.Grip += h;
                if (r.Grip > Rules.FlameBites) { r.Grip = 0f; Blow(1 - p, at, r.Az, Rules.BlowFlame, Moments.Count, o.Frame); } // melted through
                if (Now(0.12f, h, r.Gas * 17f)) Tell(Happening.Cut, p, 1, at, r.Az, s.Power * 0.12f);
                return;
            }
        }
    }
}
