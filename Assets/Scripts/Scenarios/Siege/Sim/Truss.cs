using System.Collections.Generic;
using UnityEngine;

namespace Siege.Sim
{
    /// <summary>Where walls meet.</summary>
    public sealed class Node
    {
        public int Column, Row;
        public Vector2 At, Speed;
        /// <summary>How far the joint has turned, in radians. Walls resist being bent away from it.</summary>
        public float Turn, Spin;
        /// <summary>Set in the ground.</summary>
        public bool Fixed;
        /// <summary>Connected to the ground through other walls.</summary>
        public bool Held;
        /// <summary>Weight of what stands on it, besides the walls.</summary>
        public float Load;
        public readonly List<Beam> Beams = new List<Beam>();
        internal float mass, torque;
        internal Vector2 force;
        /// <summary>How hard it last hit the ground, for whoever wants to know.</summary>
        internal float thud;
    }

    /// <summary>A wall, floor or brace between two joints.</summary>
    public sealed class Beam
    {
        public int Id;
        public Stuff Stuff;
        public Node A, B;
        public float Health, Full;
        /// <summary>0 to 1 while it is going up.</summary>
        public float Built;
        /// <summary>0 to 1.</summary>
        public float Fire;
        /// <summary>How close to breaking it is under its load: above 1 it cracks.</summary>
        public float Strain;
        /// <summary>Seconds of repairs still to come.</summary>
        public float Mending;
        public bool Gone;
        internal float rest, slope, lastBend, now, spread, loose;
        /// <summary>The strain this very moment. It jumps around, so Strain follows it more calmly.</summary>
        public float Now => now;
        /// <summary>Still part of the castle.</summary>
        public bool Held => A.Held;

        public Vector2 Middle => (A.At + B.At) / 2f;
        /// <summary>In radians, from the left end to the right end.</summary>
        public float Tilt { get { var d = B.At - A.At; return d.x < 0f ? Mathf.Atan2(-d.y, -d.x) : Mathf.Atan2(d.y, d.x); } }
        public float Length => (B.At - A.At).magnitude;
        public bool Level => A.Row == B.Row;
        public bool Upright => A.Column == B.Column;
        public bool Slanted => !Level && !Upright;
        public Node Other(Node n) => n == A ? B : A;
        /// <summary>A damaged wall carries less.</summary>
        internal float Sound => 0.45f + 0.55f * Mathf.Max(Health / Full, Built < 1f ? 0.7f : 0f);
    }

    /// <summary>
    /// A castle as an engineer sees it: joints with weight, and walls that act as stiff springs between them, both along
    /// their length and against bending. Nothing is told to stand or fall. Whether it does follows from the forces.
    /// </summary>
    public sealed class Truss
    {
        /// <summary>One small step. The springs are too stiff for a whole frame at once.</summary>
        public const float Dt = 1f / 240f;

        public readonly List<Node> Nodes = new List<Node>();
        public readonly List<Beam> Beams = new List<Beam>();
        /// <summary>How fast a standing castle stops swaying, per second. High finds out quickly where things come to rest.</summary>
        public float Drag = 2.5f;
        /// <summary>Which battlefield it stands on.</summary>
        public readonly int Map;
        bool stale;

        public Truss(int map) { Map = map; }

        public Node Find(int column, int row)
        {
            foreach (var n in Nodes) if (n.Column == column && n.Row == row && n.Held) return n;
            return null;
        }

        public Node Add(int column, int row, Vector2 at)
        {
            var n = new Node { Column = column, Row = row, At = at, Fixed = row == 0, Held = true };
            Nodes.Add(n);
            stale = true;
            return n;
        }

        public Beam Join(Node a, Node b, Stuff stuff, int id)
        {
            var m = Rules.Of(stuff);
            var d = b.At - a.At;
            var beam = new Beam { Id = id, Stuff = stuff, A = a, B = b, Full = m.Health * d.magnitude / Field.Cell, rest = d.magnitude, slope = Mathf.Atan2(d.y, d.x) };
            beam.lastBend = (a.Turn + b.Turn) / 2f; // joints that have already turned a little don't strain a new wall
            beam.slope -= beam.lastBend;
            beam.Health = beam.Full * 0.3f;
            a.Beams.Add(beam); b.Beams.Add(beam);
            Beams.Add(beam);
            stale = true;
            return beam;
        }

        public void Remove(Beam b)
        {
            if (b.Gone) return;
            b.Gone = true;
            b.A.Beams.Remove(b); b.B.Beams.Remove(b);
            Beams.Remove(b);
            if (b.A.Beams.Count == 0) Nodes.Remove(b.A);
            if (b.B.Beams.Count == 0) Nodes.Remove(b.B);
            stale = true;
        }

        /// <summary>Something was put on or taken off.</summary>
        public void Changed() => stale = true;

        readonly Stack<Node> open = new Stack<Node>();

        /// <summary>What everything weighs, and what still hangs together with the ground.</summary>
        public void Survey()
        {
            if (!stale) return;
            stale = false;
            foreach (var n in Nodes) { n.mass = 0.3f + n.Load; n.Held = n.Fixed; if (n.Fixed) open.Push(n); }
            foreach (var b in Beams)
            {
                float half = Rules.Of(b.Stuff).Mass * b.rest / 2f * (0.3f + 0.7f * b.Built);
                b.A.mass += half; b.B.mass += half;
            }
            while (open.Count > 0)
                foreach (var b in open.Pop().Beams)
                {
                    if (!b.A.Held) { b.A.Held = true; open.Push(b.A); }
                    if (!b.B.Held) { b.B.Held = true; open.Push(b.B); }
                }
        }

        public void Step()
        {
            Survey();
            foreach (var n in Nodes) { n.force = new Vector2(0f, -Rules.Gravity * n.mass); n.torque = 0f; }
            foreach (var b in Beams)
            {
                var m = b.Stuff == Stuff.Stone ? Rules.Stone : Rules.Timber;
                Node p = b.A, q = b.B;
                float dx = q.At.x - p.At.x, dy = q.At.y - p.At.y, length = Mathf.Sqrt(dx * dx + dy * dy);
                if (length < 0.01f) continue;
                dx /= length; dy /= length;
                float vx = q.Speed.x - p.Speed.x, vy = q.Speed.y - p.Speed.y, apart = vx * dx + vy * dy, round = (vy * dx - vx * dy) / length;

                // Along the wall: above 0 it is being pulled.
                float pull = m.Stiff * (length - b.rest), all = pull + m.Stiff * 0.004f * apart;
                // Across it: each end wants to keep its angle to the joint.
                float bend = Wrap(Mathf.Atan2(dy, dx) - b.slope, b.lastBend);
                b.lastBend = bend;
                float ma = m.Bend * (bend - p.Turn), mb = m.Bend * (bend - q.Turn);
                float da = ma + m.Bend * 0.02f * (round - p.Spin), db = mb + m.Bend * 0.02f * (round - q.Spin), side = (da + db) / length;

                p.force.x += dx * all - dy * side; p.force.y += dy * all + dx * side;
                q.force.x -= dx * all - dy * side; q.force.y -= dy * all + dx * side;
                p.torque += da; q.torque += db;

                float take = b.Sound;
                b.now = (pull > 0f ? pull / m.MaxPull : -pull / m.MaxPush) / take + Mathf.Max(Mathf.Abs(ma), Mathf.Abs(mb)) / (m.MaxBend * take);
            }
            float standing = Mathf.Exp(-Drag * Dt), falling = Mathf.Exp(-0.1f * Dt);
            foreach (var n in Nodes)
            {
                if (n.Fixed) continue;
                float keep = n.Held ? standing : falling;
                float k = Dt / n.mass;
                n.Speed.x = (n.Speed.x + n.force.x * k) * keep;
                n.Speed.y = (n.Speed.y + n.force.y * k) * keep;
                n.Spin = (n.Spin + n.torque * k * 2f) * keep;
                n.At.x += n.Speed.x * Dt; n.At.y += n.Speed.y * Dt;
                n.Turn += n.Spin * Dt;
                float ground = Field.Ground(Map, n.At.x);
                if (n.At.y >= ground) continue;
                n.At.y = ground;
                if (n.Speed.y >= 0f) continue;
                n.thud = Mathf.Max(n.thud, -n.Speed.y);
                n.Speed.y *= -0.12f;
                n.Speed.x *= 0.9f;
            }
        }

        /// <summary>The angle, kept going past half a turn for pieces that tumble.</summary>
        static float Wrap(float angle, float last)
        {
            while (angle - last > Mathf.PI) angle -= 2f * Mathf.PI;
            while (angle - last < -Mathf.PI) angle += 2f * Mathf.PI;
            return angle;
        }
    }
}
