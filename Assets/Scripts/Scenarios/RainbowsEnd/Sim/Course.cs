using System.Collections.Generic;
using UnityEngine;

namespace Rainbow.Sim
{
    public enum Shape { Box, Drum, Ball }

    /// <summary>What a piece of the course does by itself. Tip is the only one that depends on who stands on it.</summary>
    public enum Way { Still, Bob, Roll, Swing, Wheel, Drop, Tip }

    /// <summary>Something to stand on, or to be hit by.</summary>
    public sealed class Solid
    {
        /// <summary>Kind_Number: what it looks like (see RainbowView) and which one it is.</summary>
        public string Name;
        public Shape Shape;
        public Way Way;
        public Vector3 Home;
        public Quaternion HomeTurn = Quaternion.identity;
        /// <summary>Box: half its size. Drum: radius, -, half its length (it lies along its own z). Ball: radius.</summary>
        public Vector3 Half;
        /// <summary>For Way: how far, how long one round takes, and where in the round it starts (0 to 1).</summary>
        public float Far, Period = 1f, Start;
        /// <summary>1: firm ground. Less: you slide.</summary>
        public float Grip = 1f;
        /// <summary>More than 0: throws you up this fast.</summary>
        public float Bounce;
        /// <summary>It knocks people over.</summary>
        public bool Knocks;

        // Now.
        public Vector3 At, Vel, Spin;
        public Quaternion Turn = Quaternion.identity;
        /// <summary>Tip: how far it leans and how fast, in radians; more than 0 = the far end is down.</summary>
        public float Lean, LeanSpeed;
        /// <summary>Drop: whether it's there at all.</summary>
        public bool There = true;
        /// <summary>The stretch of the course it can ever be in.</summary>
        public float From, To;

        const float Two = Mathf.PI * 2f;

        /// <summary>Where it is at a time, and how it moves. dt: for what depends on who stands on it.</summary>
        public void Place(float time)
        {
            float turn = (time / Period + Start) * Two;
            switch (Way)
            {
                case Way.Still: At = Home; Turn = HomeTurn; break;
                case Way.Bob:
                    At = Home + new Vector3(0f, Far * Mathf.Sin(turn), 0f);
                    Vel = new Vector3(0f, Far * Mathf.Cos(turn) * Two / Period, 0f);
                    Turn = HomeTurn;
                    break;
                case Way.Roll: // back and forth round its own length. Far: radians a second at the most
                    At = Home;
                    Turn = Spun.Round(Vector3.forward, -Far * Period / Two * Mathf.Cos(turn));
                    Spin = new Vector3(0f, 0f, Far * Mathf.Sin(turn));
                    break;
                case Way.Swing: // Home is what it hangs from, Half.y how long the arm is, Far how high it swings (radians)
                {
                    float a = Far * Mathf.Sin(turn), speed = Far * Mathf.Cos(turn) * Two / Period;
                    Vector3 arm = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f) * Half.y;
                    At = Home + arm;
                    Vel = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (Half.y * speed);
                    Turn = Spun.Round(Vector3.forward, a);
                    Spin = new Vector3(0f, 0f, speed);
                    break;
                }
                case Way.Wheel: // Home is the hub, Far the radius. The near side goes up; the seats stay level
                {
                    float speed = Two / Period;
                    At = Home + new Vector3(0f, -Mathf.Sin(turn), Mathf.Cos(turn)) * Far;
                    Vel = new Vector3(0f, -Mathf.Cos(turn), -Mathf.Sin(turn)) * (Far * speed);
                    Turn = HomeTurn;
                    break;
                }
                case Way.Drop: // Home is where it lets go, Far how far it falls; it falls for the first part of each round
                {
                    float t = Mathf.Repeat(time / Period + Start, 1f) * Period - Course.DropWarning;
                    float speed = Course.DropSpeed;
                    There = t > -Course.DropWarning * 0.999f && t * speed < Far;
                    At = Home - new Vector3(0f, Mathf.Max(0f, t) * speed, 0f);
                    Vel = new Vector3(0f, t > 0f ? -speed : 0f, 0f);
                    Turn = Spun.Round(new Vector3(0.6f, 0f, 0.8f), Mathf.Max(0f, t) * 5f);
                    break;
                }
                case Way.Tip:
                    At = Home;
                    Turn = Spun.Round(Vector3.right, Lean);
                    Spin = new Vector3(LeanSpeed, 0f, 0f);
                    break;
            }
        }

        /// <summary>How fast the spot p of it moves.</summary>
        public Vector3 VelAt(Vector3 p) => Vel + Vector3.Cross(Spin, p - At);

        /// <summary>How far p is outside it (less than 0: inside), and which way is out.</summary>
        public float Distance(Vector3 p, out Vector3 normal)
        {
            if (Shape == Shape.Ball)
            {
                Vector3 d = p - At;
                float far = d.magnitude;
                normal = far > 1e-5f ? d / far : Vector3.up;
                return far - Half.x;
            }
            Quaternion back = Spun.Back(Turn);
            Vector3 q = back * (p - At);
            float dist;
            Vector3 n;
            if (Shape == Shape.Drum)
            {
                float r = Mathf.Sqrt(q.x * q.x + q.y * q.y);
                Vector3 side = r > 1e-5f ? new Vector3(q.x / r, q.y / r, 0f) : Vector3.up;
                float a = r - Half.x, b = Mathf.Abs(q.z) - Half.z, end = q.z < 0f ? -1f : 1f;
                if (a <= 0f && b <= 0f) { dist = Mathf.Max(a, b); n = a > b ? side : new Vector3(0f, 0f, end); }
                else
                {
                    float oa = Mathf.Max(a, 0f), ob = Mathf.Max(b, 0f);
                    dist = Mathf.Sqrt(oa * oa + ob * ob);
                    n = (side * oa + new Vector3(0f, 0f, end * ob)) / dist;
                }
            }
            else
            {
                var over = new Vector3(Mathf.Abs(q.x) - Half.x, Mathf.Abs(q.y) - Half.y, Mathf.Abs(q.z) - Half.z);
                var sign = new Vector3(q.x < 0f ? -1f : 1f, q.y < 0f ? -1f : 1f, q.z < 0f ? -1f : 1f);
                if (over.x <= 0f && over.y <= 0f && over.z <= 0f)
                {
                    if (over.y >= over.x && over.y >= over.z) { dist = over.y; n = new Vector3(0f, sign.y, 0f); }
                    else if (over.x >= over.z) { dist = over.x; n = new Vector3(sign.x, 0f, 0f); }
                    else { dist = over.z; n = new Vector3(0f, 0f, sign.z); }
                }
                else
                {
                    var o = new Vector3(Mathf.Max(over.x, 0f) * sign.x, Mathf.Max(over.y, 0f) * sign.y, Mathf.Max(over.z, 0f) * sign.z);
                    dist = o.magnitude;
                    n = o / dist;
                }
            }
            normal = Turn * n;
            return dist;
        }
    }

    /// <summary>Turning, worked out without Unity's engine, so the rules also run outside it.</summary>
    public static class Spun
    {
        public static Quaternion Round(Vector3 axis, float radians)
        {
            float s = Mathf.Sin(radians * 0.5f);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(radians * 0.5f));
        }
        public static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
    }

    /// <summary>A wall to climb. It faces the start, so whoever is on it is seen from behind.</summary>
    public sealed class Climb
    {
        public string Name;
        public float Left, Right, Bottom, Top, Z;
        /// <summary>How far its top sways to either side, and how long that takes.</summary>
        public float Sway, Period = 1f;
        /// <summary>Bare rock: nothing to hold on to. x, y = the corner at the bottom left.</summary>
        public Rect[] Bare = new Rect[0];

        public float SwayAt(float y, float time)
        {
            float up = Mathf.Clamp01((y - Bottom) / (Top - Bottom));
            return Sway * up * up * Mathf.Sin(time * Mathf.PI * 2f / Period);
        }

        /// <summary>Whether there's something to hold on to around a spot. x: without the sway.</summary>
        public bool Holds(float x, float y)
        {
            foreach (var b in Bare) if (x > b.x && x < b.xMax && y > b.y && y < b.yMax) return false;
            return x >= Left && x <= Right;
        }
    }

    /// <summary>
    /// The way from the start to the pot, the same for both players. x is to the right, y up and z along the way, with the start at 0.
    /// Art/RainbowsEnd/course.json is written from this (see its README): what is seen is built round these numbers.
    /// </summary>
    public sealed class Course
    {
        public const float DropWarning = 0.7f, DropSpeed = 7f;

        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Climb> Climbs = new List<Climb>();
        /// <summary>Flags: whoever falls comes back at the last one they passed.</summary>
        public readonly List<Vector3> Flags = new List<Vector3>();
        /// <summary>The middle of the pot, at the height of the grass.</summary>
        public Vector3 Pot;
        public const float PotRadius = 1.35f, PotHigh = 1.05f;
        /// <summary>The ridge where the wind blows: from, to. And the rainbow.</summary>
        public float WindFrom, WindTo, BowFrom, BowTo;
        /// <summary>Where the top of the rainbow is, along the way.</summary>
        public float BowTop;

        readonly Solid[][] near;
        const float Cell = 3f, Before = 20f;

        // ---------------------------------------------------------------- the way

        public Course()
        {
            // The start, and stones that float up and down.
            Island("Start", 0f, 2f, 0f, 6.4f, 14f);
            Flags.Add(new Vector3(0f, 0f, 0f));
            Stone(0f, 0.3f, 12.3f, 0f, 0f);
            Stone(-1.2f, 0.7f, 16.6f, 0.28f, 0f);
            Stone(1.1f, 0.9f, 20.9f, 0.28f, 0.45f);
            Island("Islet", 0f, 26f, 1f, 5f, 4.4f);

            // A log that rolls one way and then the other.
            Add(new Solid { Name = "Log", Shape = Shape.Drum, Way = Way.Roll, Home = new Vector3(0f, 0.2f, 35.5f), Half = new Vector3(0.8f, 0f, 7.1f), Far = 0.9f, Period = 5.6f });
            Island("Islet", 0f, 45.2f, 1f, 5.4f, 5f);
            Flags.Add(new Vector3(0f, 1f, 45f));

            // A bridge with three hammers swinging across it.
            Box("Bridge", new Vector3(0f, 0.8f, 55.7f), new Vector3(1.9f, 0.2f, 8f));
            for (int i = 0; i < 3; i++)
                Add(new Solid { Name = "Hammer", Shape = Shape.Ball, Way = Way.Swing, Home = new Vector3(0f, 8.3f, 51.4f + 4.3f * i), Half = new Vector3(0.85f, 6.2f, 0f), Far = 0.92f, Period = 3.8f, Start = 0.33f * i, Knocks = true });
            Island("Islet", 0f, 66.85f, 1f, 6.4f, 6.3f);
            Flags.Add(new Vector3(0f, 1f, 65.5f));

            // The cliff. Ivy with two bare places in it, and acorns that come down where the ivy is.
            Island("Cliff", 0f, 77f, 10f, 6.4f, 14f, 6f);
            Climbs.Add(new Climb
            {
                Name = "Ivy", Left = -2.5f, Right = 2.5f, Bottom = 1f, Top = 10f, Z = 70f,
                Bare = new[] { new Rect(-3f, 3.5f, 3.8f, 1.3f), new Rect(-0.8f, 6.4f, 3.8f, 1.3f) },
            });
            Add(new Solid { Name = "Acorn", Shape = Shape.Ball, Way = Way.Drop, Home = new Vector3(1.65f, 11.6f, 69.35f), Half = new Vector3(0.45f, 0f, 0f), Far = 11f, Period = 3.6f, Start = 0f, Knocks = true });
            Add(new Solid { Name = "Acorn", Shape = Shape.Ball, Way = Way.Drop, Home = new Vector3(-1.65f, 11.6f, 69.35f), Half = new Vector3(0.45f, 0f, 0f), Far = 11f, Period = 3.6f, Start = 0.5f, Knocks = true });
            Flags.Add(new Vector3(0f, 10f, 74f));

            // A mill wheel, which lifts whoever steps on over to the other side.
            for (int i = 0; i < 6; i++)
                Add(new Solid { Name = "Seat", Shape = Shape.Box, Way = Way.Wheel, Home = new Vector3(0f, 12.2f, 91.2f), Half = new Vector3(1.5f, 0.12f, 1.25f), Far = 5.2f, Period = 12.6f, Start = i / 6f });
            Island("Islet", 0f, 100.9f, 13f, 5.4f, 5.6f);
            Flags.Add(new Vector3(0f, 13f, 100.5f));

            // Two seesaws.
            for (int i = 0; i < 2; i++)
                Add(new Solid { Name = "Seesaw", Shape = Shape.Box, Way = Way.Tip, Home = new Vector3(0f, 13f, 107.9f + 8.3f * i), Half = new Vector3(1.05f, 0.1f, 3.6f), Far = 0.27f, Lean = -0.27f });
            Island("Islet", 0f, 123.3f, 12.4f, 5.4f, 5.4f);
            Flags.Add(new Vector3(0f, 12.4f, 122.4f));

            // Mushrooms.
            Mushroom(0f, 12.9f, 128.6f, 12.2f);
            Mushroom(-1.0f, 14.8f, 133.5f, 12.2f);
            Mushroom(0.9f, 16.7f, 138.4f, 12.4f);
            Island("Islet", 0f, 144.7f, 19f, 5.4f, 6f);
            Flags.Add(new Vector3(0f, 19f, 143.6f));

            // A narrow ridge in a gusty wind.
            Box("Ridge", new Vector3(0f, 18.7f, 154.7f), new Vector3(0.95f, 0.3f, 7f));
            WindFrom = 148f; WindTo = 161.5f;
            Island("Islet", 0f, 164.7f, 19f, 6f, 6f);
            Flags.Add(new Vector3(0f, 19f, 164f));

            // The beanstalk, up to a cloud.
            Climbs.Add(new Climb { Name = "Beanstalk", Left = -0.95f, Right = 0.95f, Bottom = 19f, Top = 31f, Z = 167.6f, Sway = 1.1f, Period = 4.4f });
            Box("Cloud", new Vector3(0f, 30.2f, 173.1f), new Vector3(3.2f, 0.8f, 5f));
            Flags.Add(new Vector3(0f, 31f, 171f));

            // Up the rainbow and down the other side.
            float z = 178f, y = 31f;
            const float step = 1.5f;
            BowFrom = z;
            const int links = 40;
            for (int i = 0; i < links; i++)
            {
                float s = (i + 0.5f) / links, slope;
                if (s < 0.42f) slope = Mathf.Lerp(24f, -35f, s / 0.42f);
                else if (s < 0.78f) slope = -35f;
                else slope = Mathf.Lerp(-35f, -3f, (s - 0.78f) / 0.22f);
                float a = slope * Mathf.Deg2Rad, dz = Mathf.Cos(a) * step, dy = Mathf.Sin(a) * step;
                if (slope > 0f) BowTop = z + dz;
                var turn = Spun.Round(Vector3.right, -a);
                Vector3 mid = new Vector3(0f, y + dy / 2f, z + dz / 2f) - turn * new Vector3(0f, 0.15f, 0f);
                Add(new Solid { Name = "Bow", Shape = Shape.Box, Home = mid, HomeTurn = turn, Half = new Vector3(2.3f, 0.15f, step / 2f + 0.02f), Grip = slope > -6f && s < 0.5f ? 1f : 0.2f });
                z += dz; y += dy;
            }
            BowTo = z;
            // Puffs of cloud to steer round on the way down.
            Puff(-1.1f, 0.44f); Puff(1.2f, 0.58f); Puff(-0.3f, 0.71f);

            Island("End", 0f, z + 6.9f, y, 7f, 14f);
            Pot = new Vector3(0f, y, z + 9f);

            near = Sort();
        }

        void Add(Solid s) => Solids.Add(s);
        void Box(string name, Vector3 at, Vector3 half) => Add(new Solid { Name = name, Shape = Shape.Box, Home = at, Half = half });
        /// <summary>top: the height of the grass. wide, deep: its size along x and z.</summary>
        void Island(string name, float x, float z, float top, float wide, float deep, float thick = 0.6f) =>
            Box(name, new Vector3(x, top - thick / 2f, z), new Vector3(wide / 2f, thick / 2f, deep / 2f));
        void Stone(float x, float top, float z, float bob, float start) => Add(new Solid
        { Name = "Stone", Shape = Shape.Box, Way = bob > 0f ? Way.Bob : Way.Still, Home = new Vector3(x, top - 0.25f, z), Half = new Vector3(1.15f, 0.25f, 1.15f), Far = bob, Period = 4.2f, Start = start });
        void Mushroom(float x, float top, float z, float up) => Add(new Solid
        { Name = "Mushroom", Shape = Shape.Drum, Home = new Vector3(x, top - 0.25f, z), HomeTurn = Spun.Round(Vector3.right, Mathf.PI / 2f), Half = new Vector3(1.55f, 0f, 0.25f), Bounce = up });

        void Puff(float x, float along)
        {
            int n = 0;
            foreach (var s in Solids)
                if (s.Name == "Bow" && n++ == (int)(along * 40f))
                { Add(new Solid { Name = "Puff", Shape = Shape.Ball, Home = s.Home + s.HomeTurn * new Vector3(x, 0.45f, 0f), Half = new Vector3(0.62f, 0f, 0f) }); return; }
        }

        // ---------------------------------------------------------------- finding things

        Solid[][] Sort()
        {
            foreach (var s in Solids)
            {
                float reach = s.Shape == Shape.Ball ? s.Half.x : s.Half.magnitude;
                if (s.Way == Way.Wheel) reach += s.Far;
                s.From = s.Home.z - reach - 0.6f; s.To = s.Home.z + reach + 0.6f;
                s.Place(0f);
            }
            int cells = (int)((Pot.z + 20f + Before) / Cell) + 1;
            var all = new Solid[cells][];
            for (int i = 0; i < cells; i++) all[i] = Solids.FindAll(s => s.To > i * Cell - Before && s.From < (i + 1) * Cell - Before).ToArray();
            return all;
        }

        static readonly Solid[] nothing = new Solid[0];

        /// <summary>Everything that may be near that stretch of the way.</summary>
        public Solid[] Near(float z)
        {
            int i = Mathf.FloorToInt((z + Before) / Cell);
            return i >= 0 && i < near.Length ? near[i] : nothing;
        }

        /// <summary>The middle of the way at some point: x and the height of the ground there.</summary>
        public Vector3 On(int flag) => Flags[Mathf.Clamp(flag, 0, Flags.Count - 1)];

        /// <summary>How far along the way a spot is, from 0 to 1.</summary>
        public float Along(Vector3 p) => Mathf.Clamp01(Measure(p) / Measure(Pot - new Vector3(0f, 0f, 2.2f)));
        static float Measure(Vector3 p) => p.z + 0.6f * p.y;

        /// <summary>The wind on the ridge at a time: less than 0 blows to the left. It rises, holds and dies down, one way and then the other.</summary>
        public static float Wind(float time)
        {
            float t = Mathf.Repeat(time, 5.2f), k = Mathf.Repeat(t, 2.6f);
            float force = Mathf.Clamp01((k - 0.7f) / 0.45f) * Mathf.Clamp01((2.6f - k) / 0.4f);
            return t < 2.6f ? force : -force;
        }

        /// <summary>Moves everything on. rider, on: who stands where, for the seesaws.</summary>
        public void Step(float time, float dt, Solid on, Vector3 rider)
        {
            foreach (var s in Solids)
            {
                if (s.Way == Way.Still) continue;
                if (s.Way == Way.Tip)
                {
                    float push = on == s ? 3.1f * (rider.z - s.Home.z) : -0.9f;
                    s.LeanSpeed += (push - 1.5f * s.LeanSpeed) * dt;
                    s.Lean += s.LeanSpeed * dt;
                    if (Mathf.Abs(s.Lean) > s.Far) { s.Lean = Mathf.Sign(s.Lean) * s.Far; s.LeanSpeed *= -0.12f; }
                }
                s.Place(time);
            }
        }
    }
}
