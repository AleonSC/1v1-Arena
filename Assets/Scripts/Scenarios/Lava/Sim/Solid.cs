using UnityEngine;

namespace FloorIsLava.Sim
{
    public enum Shape : byte { Box, Drum }

    /// <summary>What a thing does: stand there, or one of the house's tricks.</summary>
    public enum Way : byte { Still, Wall, Wagon, Float, Roller, Tipper, Vacuum, Burner, Popper, Keys, Couch, Cushion }

    /// <summary>
    /// Something to stand on or bump into: a box or a standing drum. Half is half its size (a drum's x is its radius), At its
    /// middle. It is turned by Turn degrees round the upright, and by Lean radians over its own far bottom edge (the bookcase).
    /// </summary>
    public sealed class Solid
    {
        public string Name;
        public Shape Shape;
        public Way Way;
        public Vector3 At, Half, Home;
        public float Turn, Lean;
        /// <summary>How fast it throws up whoever lands on it. 0: hard.</summary>
        public float Bounce;
        public bool Soft;
        /// <summary>Not there for now (a cushion that lies on a shelf).</summary>
        public bool Off;
        public bool Hot;
        public Vector3 Vel;
        public float Spin; // radians a second round the upright, for whoever stands on it
        /// <summary>Which of its kind.</summary>
        public int Index;
        /// <summary>0: floats as it should. 1: under.</summary>
        public float Sunk, Rest;

        // Its own axes. Nearly nothing here ever leans, so they're only worked out when something moves.
        Vector3 x = Vector3.right, y = Vector3.up, z = Vector3.forward;

        public float Top => At.y + Half.y;

        public void Settle()
        {
            float a = Turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            x = new Vector3(c, 0f, -s); z = new Vector3(s, 0f, c); y = Vector3.up;
            if (Lean == 0f) { At = Way == Way.Tipper ? Home : At; return; }
            // Over the bottom edge it faces.
            Vector3 edge = Home - Vector3.up * Half.y + z * Half.z, flat = z;
            float ls = Mathf.Sin(Lean), lc = Mathf.Cos(Lean);
            y = Vector3.up * lc + flat * ls;
            z = flat * lc - Vector3.up * ls;
            At = edge + y * Half.y - z * Half.z;
        }

        public Vector3 In(Vector3 p) { p -= At; return new Vector3(Vector3.Dot(p, x), Vector3.Dot(p, y), Vector3.Dot(p, z)); }
        public Vector3 Out(Vector3 p) => At + x * p.x + y * p.y + z * p.z;
        Vector3 Way_(Vector3 v) => x * v.x + y * v.y + z * v.z;

        /// <summary>From a point to its surface: less than 0 inside. n: the way out.</summary>
        public float Distance(Vector3 p, out Vector3 n)
        {
            Vector3 q = In(p);
            if (Shape == Shape.Drum)
            {
                float r = Mathf.Sqrt(q.x * q.x + q.z * q.z), side = r - Half.x, up = Mathf.Abs(q.y) - Half.y;
                Vector3 round = r > 1e-4f ? new Vector3(q.x / r, 0f, q.z / r) : Vector3.right, over = new Vector3(0f, q.y < 0f ? -1f : 1f, 0f);
                if (side <= 0f && up <= 0f) { bool top = up > side; n = Way_(top ? over : round); return top ? up : side; }
                Vector3 d = round * Mathf.Max(0f, side) + over * Mathf.Max(0f, up);
                float far = d.magnitude;
                n = Way_(d / far);
                return far;
            }
            Vector3 e = new Vector3(Mathf.Abs(q.x) - Half.x, Mathf.Abs(q.y) - Half.y, Mathf.Abs(q.z) - Half.z);
            if (e.x <= 0f && e.y <= 0f && e.z <= 0f)
            {
                if (e.y >= e.x && e.y >= e.z) { n = Way_(new Vector3(0f, q.y < 0f ? -1f : 1f, 0f)); return e.y; }
                if (e.x >= e.z) { n = Way_(new Vector3(q.x < 0f ? -1f : 1f, 0f, 0f)); return e.x; }
                n = Way_(new Vector3(0f, 0f, q.z < 0f ? -1f : 1f)); return e.z;
            }
            Vector3 o = new Vector3(Mathf.Max(e.x, 0f) * (q.x < 0f ? -1f : 1f), Mathf.Max(e.y, 0f) * (q.y < 0f ? -1f : 1f), Mathf.Max(e.z, 0f) * (q.z < 0f ? -1f : 1f));
            float m = o.magnitude;
            n = Way_(o / m);
            return m;
        }

        /// <summary>The nearest spot over its top that is at least `in_` from its edges, and how far that is, sideways.</summary>
        public Vector3 Over(Vector3 p, float in_)
        {
            Vector3 q = In(p);
            if (Shape == Shape.Drum)
            {
                float r = Mathf.Sqrt(q.x * q.x + q.z * q.z), most = Mathf.Max(0.02f, Half.x - in_);
                if (r > most) { q.x *= most / r; q.z *= most / r; }
            }
            else
            {
                float mx = Mathf.Max(0f, Half.x - in_), mz = Mathf.Max(0f, Half.z - in_);
                q.x = Mathf.Clamp(q.x, -mx, mx); q.z = Mathf.Clamp(q.z, -mz, mz);
            }
            q.y = Half.y;
            return Out(q);
        }

        /// <summary>How fast the part of it at p moves.</summary>
        public Vector3 VelAt(Vector3 p) => Vel + new Vector3((p.z - At.z) * Spin, 0f, -(p.x - At.x) * Spin);
    }
}
