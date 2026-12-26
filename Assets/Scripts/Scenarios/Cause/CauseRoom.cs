using TrafficStop.Sim;
using UnityEngine;

namespace TrafficStop
{
    /// <summary>
    /// How much room there is in the car, for elbows, shoulders and heads: its insides as a handful of boxes, measured from the model
    /// (Art/Cause/wagon.py). CausePose keeps the driver and the officer out of them, and out of themselves.
    /// </summary>
    public sealed class CauseRoom
    {
        struct Box
        {
            public Vector3 Mid, Half;
            /// <summary>Leans back by this much, as the seats and the steering wheel do.</summary>
            public float Sin, Cos;

            Vector3 In(Vector3 p) { p -= Mid; return new Vector3(p.x, Cos * p.y - Sin * p.z, Sin * p.y + Cos * p.z); }
            Vector3 Back(Vector3 p) => new Vector3(p.x, Cos * p.y + Sin * p.z, Cos * p.z - Sin * p.y);

            /// <summary>How deep a ball is in it; less than nothing if it isn't.</summary>
            public float Deep(Vector3 p, float r)
            {
                p = In(p);
                float x = Mathf.Abs(p.x) - Half.x, y = Mathf.Abs(p.y) - Half.y, z = Mathf.Abs(p.z) - Half.z, most = Mathf.Max(x, Mathf.Max(y, z));
                if (most >= r) return -1f;
                if (most <= 0f) return r - most;
                x = Mathf.Max(x, 0f); y = Mathf.Max(y, 0f); z = Mathf.Max(z, 0f);
                return r - Mathf.Sqrt(x * x + y * y + z * z);
            }

            /// <summary>The shortest way out of it for a ball.</summary>
            public Vector3 Out(Vector3 p, float r)
            {
                float deep = Deep(p, r);
                if (deep <= 0f) return Vector3.zero;
                p = In(p);
                float x = Mathf.Abs(p.x) - Half.x, y = Mathf.Abs(p.y) - Half.y, z = Mathf.Abs(p.z) - Half.z, most = Mathf.Max(x, Mathf.Max(y, z));
                Vector3 way = most <= 0f ? (most == x ? new Vector3(1f, 0f, 0f) : most == y ? new Vector3(0f, 1f, 0f) : new Vector3(0f, 0f, 1f)) : new Vector3(Mathf.Max(x, 0f), Mathf.Max(y, 0f), Mathf.Max(z, 0f)).normalized;
                return Back(new Vector3(way.x * Mathf.Sign(p.x), way.y * Mathf.Sign(p.y), way.z * Mathf.Sign(p.z))) * deep;
            }
        }

        readonly Box[] all;
        CauseRoom(params Box[] all) { this.all = all; }

        static Box B(float x0, float y0, float z0, float x1, float y1, float z1, float back = 0f)
        {
            float a = back * Mathf.Deg2Rad;
            return new Box { Mid = new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, Half = new Vector3(x1 - x0, y1 - y0, z1 - z0) * 0.5f, Sin = Mathf.Sin(a), Cos = Mathf.Cos(a) };
        }

        /// <summary>Everything as thick as it is: for arms, which may well reach over or behind it.</summary>
        public static readonly CauseRoom Cabin = new CauseRoom(
            B(-0.91f, 0.30f, -1.24f, -0.826f, 1.045f, 1.18f), B(0.826f, 0.30f, -1.24f, 0.91f, 1.045f, 1.18f),           // doors
            B(-0.86f, 0.66f, 0.18f, -0.805f, 0.94f, 0.66f), B(0.805f, 0.66f, 0.18f, 0.86f, 0.94f, 0.66f),               // what's on their insides
            B(-0.84f, 1.02f, -0.35f, -0.69f, 1.47f, -0.21f), B(0.69f, 1.02f, -0.35f, 0.84f, 1.47f, -0.21f),             // the posts between them
            B(-0.84f, 1.02f, -1.42f, -0.69f, 1.47f, -1.20f), B(0.69f, 1.02f, -1.42f, 0.84f, 1.47f, -1.20f),
            B(-0.755f, 1.462f, -2.0f, 0.755f, 1.54f, 0.66f),                                                             // the roof
            B(-0.84f, 0.74f, 0.80f, 0.84f, 1.12f, 1.24f),                                                                // the dashboard
            B(-0.107f, 0.30f, -0.12f, 0.107f, 0.710f, 0.85f), B(-0.107f, 0.60f, -0.140f, 0.107f, 0.756f, 0.182f),       // between the seats, and the armrest
            B(-0.045f, 0.70f, 0.375f, 0.045f, 0.97f, 0.465f), B(-0.03f, 0.70f, 0.60f, 0.03f, 0.92f, 0.68f),             // soda, and the gear stick
            B(-0.645f, 0.35f, -0.15f, -0.12f, 0.573f, 0.47f), B(0.12f, 0.35f, -0.15f, 0.645f, 0.573f, 0.47f),           // the front seats
            B(-0.635f, 0.55f, -0.235f, -0.125f, 1.215f, -0.095f, 6f), B(0.125f, 0.55f, -0.235f, 0.635f, 1.215f, -0.095f, 6f),
            B(-0.515f, 1.21f, -0.188f, -0.245f, 1.39f, -0.092f), B(0.245f, 1.21f, -0.188f, 0.515f, 1.39f, -0.092f),     // their headrests
            B(-0.58f, 0.815f, 0.555f, -0.18f, 1.225f, 0.605f, -20f), B(-0.43f, 0.84f, 0.62f, -0.33f, 0.99f, 0.84f),       // the wheel, and what it's on
            B(-0.68f, 0.35f, -1.24f, 0.68f, 0.72f, -0.60f), B(-0.68f, 0.35f, -1.24f, 0.68f, 1.17f, -1.04f),             // the back seat
            B(-0.135f, 1.30f, 0.485f, 0.135f, 1.39f, 0.53f), B(-0.055f, 1.15f, 0.49f, 0.055f, 1.31f, 0.55f),            // the mirror, and what dangles from it
            B(0.17f, 0.57f, 0.03f, 0.59f, 0.79f, 0.29f));                                                                // the bag

        /// <summary>What swings open in there, and then is in the way too. Which spots: see Lid.</summary>
        static readonly Box[] lids =
        {
            B(-0.10f, 0.72f, -0.16f, 0.10f, 1.02f, -0.08f), B(0.25f, 0.70f, 0.65f, 0.59f, 0.76f, 0.81f), B(-0.10f, 0.84f, 0.62f, 0.10f, 0.95f, 0.80f),
            B(-0.72f, 0.76f, 0.20f, -0.67f, 0.90f, 0.64f), B(0.67f, 0.76f, 0.20f, 0.72f, 0.90f, 0.64f), B(0.23f, 0.80f, -0.96f, 0.69f, 1.03f, -0.86f),
        };
        static int Lid(int spot)
        {
            switch (spot)
            {
                case Car.Armrest: return 0;
                case Car.Glovebox: return 1;
                case Car.Radio: return 2;
                case Car.Door: return 3;
                case Car.OtherDoor: return 4;
                case Car.CoolBox: return 5;
                default: return -1;
            }
        }

        /// <summary>For the driver's body, which stays on this side of everything: that goes on for ever behind.</summary>
        public static readonly CauseRoom Seat = new CauseRoom(
            B(-1.4f, 0.30f, -1.24f, -0.826f, 1.045f, 1.18f), B(-1.2f, 1.02f, -0.35f, -0.69f, 1.47f, -0.21f),
            B(-0.755f, 1.462f, -2.0f, 0.755f, 2.0f, 0.66f), B(-0.84f, 0.74f, 0.80f, 0.84f, 1.12f, 1.6f),
            B(-0.107f, 0.10f, -0.12f, 0.107f, 0.710f, 0.85f), B(-0.107f, 0.10f, -0.140f, 0.107f, 0.756f, 0.182f), B(-0.045f, 0.50f, 0.375f, 0.045f, 0.97f, 0.465f),
            B(-0.635f, 0.55f, -0.70f, -0.125f, 1.215f, -0.095f, 6f), B(0.125f, 0.55f, -0.70f, 0.635f, 1.215f, -0.095f, 6f), B(-0.515f, 1.21f, -0.60f, -0.245f, 1.39f, -0.092f), B(0.245f, 1.21f, -0.60f, 0.515f, 1.39f, -0.092f),
            B(-0.58f, 0.815f, 0.555f, -0.18f, 1.225f, 0.80f, -20f), B(-0.135f, 1.30f, 0.485f, 0.135f, 1.39f, 0.80f), B(-0.055f, 1.15f, 0.49f, 0.055f, 1.31f, 0.80f));

        /// <summary>For the officer's, who can only get in where the windows are.</summary>
        public static readonly CauseRoom Hull = new CauseRoom(
            B(-0.905f, 0.18f, -2.47f, 0.905f, 0.96f, 2.47f), B(-0.875f, 0.18f, -2.47f, 0.875f, 1.055f, 1.20f), B(-0.76f, 1.462f, -2.0f, 0.76f, 1.53f, 0.66f),
            B(-0.84f, 1.02f, -0.35f, -0.60f, 1.47f, -0.21f), B(0.60f, 1.02f, -0.35f, 0.84f, 1.47f, -0.21f), B(-0.84f, 1.02f, -1.42f, -0.60f, 1.47f, -1.20f), B(0.60f, 1.02f, -1.42f, 0.84f, 1.47f, -1.20f));

        /// <summary>The shortest way out for a ball that is in something.</summary>
        public Vector3 Out(Vector3 p, float r)
        {
            var from = p;
            for (int i = 0; i < all.Length; i++) p += all[i].Out(p, r);
            return p - from;
        }

        // ---------------------------------------------------------------- what's near one arm

        /// <summary>A part of a body: from a to b, and how thick at both ends.</summary>
        struct Part { public Vector3 A, B; public float Ra, Rb; }

        /// <summary>One body's own parts, and what of the car is anywhere near the arm that's being moved.</summary>
        public sealed class Around
        {
            readonly Part[] parts = new Part[16];
            readonly Box[] near = new Box[40];
            Part sight;
            int count, close;
            bool looks;

            public void Clear() { count = 0; close = 0; looks = false; }
            /// <summary>They'd rather not have their own elbows in front of their eyes.</summary>
            public void Look(Vector3 eye, Vector3 way) { looks = true; sight = new Part { A = eye, B = eye + way * 0.55f, Ra = 0.09f, Rb = 0.15f }; }
            public void Add(Vector3 a, Vector3 b, float ra, float rb) { if (count < parts.Length) parts[count++] = new Part { A = a, B = b, Ra = ra, Rb = rb }; }

            /// <summary>Only what's within reach. car: whether that's where it was. open: the hiding spot whose lid is.</summary>
            public void Near(Vector3 mid, float reach, bool car, int open)
            {
                close = 0;
                if (!car) return;
                foreach (var b in Cabin.all) if (close < near.Length && b.Deep(mid, reach) > 0f) near[close++] = b;
                int lid = Lid(open);
                if (lid >= 0 && close < near.Length) near[close++] = lids[lid];
            }

            static float Deep(in Part q, Vector3 p, float r, out Vector3 from)
            {
                var ab = q.B - q.A;
                float t = Mathf.Clamp01(Vector3.Dot(p - q.A, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                from = p - (q.A + ab * t);
                return Mathf.Lerp(q.Ra, q.Rb, t) + r - from.magnitude;
            }

            /// <summary>How deep a ball is in all of it together.</summary>
            public float Deep(Vector3 p, float r)
            {
                float sum = 0f;
                for (int i = 0; i < close; i++) sum += Mathf.Max(0f, near[i].Deep(p, r));
                for (int i = 0; i < count; i++) sum += Mathf.Max(0f, Deep(parts[i], p, r, out _) - 0.012f); // cloth gives a little
                if (looks) sum += Mathf.Max(0f, Deep(sight, p, r, out _)) * 0.5f;
                return sum;
            }

            /// <summary>Out of their own body: hands lie on it, not in it.</summary>
            public Vector3 Off(Vector3 p, float r)
            {
                for (int i = 0; i < count; i++)
                {
                    float deep = Deep(parts[i], p, r, out var from);
                    if (deep > 0f && from.sqrMagnitude > 1e-8f) p += from.normalized * deep;
                }
                return p;
            }
        }
    }
}
