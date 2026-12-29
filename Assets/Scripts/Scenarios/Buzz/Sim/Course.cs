using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>What the course goes through, in this order.</summary>
    public enum Area { Presents, Tunnel, Rug, Couch, Clock, Heights, Mantel, Dollhouse, Crossing, Wall, Cupboard, Climb, Counter, Table, Gingerbread, Vent, Duct, Tree }

    /// <summary>
    /// The way through the house: a closed line through the knots below, which Art/Buzz/base.py reads too, so that the house is built
    /// round it. x goes from the living room (0 to 50) to the kitchen (54 to 90), z from the couch to the windows (0 to 40), y is up.
    /// Everything is in units of ten centimetres.
    /// </summary>
    public static class Course
    {
        /// <summary>x, y, z, how far one may stray from the line there, and where that is.</summary>
        static readonly float[] knots =
        {
            // Along the toy railway, between the presents, and through its mountain
            35.0f, 2.00f, 20.0f, 5, 0,   30.0f, 1.90f, 20.0f, 5, 0,   25.4f, 1.90f, 20.0f, 4, 1,   21.0f, 1.90f, 20.0f, 3, 1,   17.0f, 1.80f, 19.8f, 5, 2,
            // Over the rug and in under the couch
            13.2f, 1.40f, 18.4f, 6, 2,   10.9f, 1.00f, 15.4f, 5, 2,   10.9f, 0.84f, 11.6f, 4, 3,   13.4f, 0.82f, 8.0f, 4, 3,   18.0f, 0.82f, 6.9f, 4, 3,   23.0f, 0.84f, 7.3f, 4, 3,   27.4f, 1.00f, 8.6f, 5, 3,
            // Round the pendulum, up through the works and out through the clock's face
            31.4f, 1.60f, 10.6f, 6, 4,   35.0f, 2.70f, 10.2f, 5, 4,   37.0f, 4.30f, 7.4f, 4, 4,   37.45f, 6.90f, 4.5f, 3, 4,   36.9f, 9.70f, 2.2f, 3, 4,   35.3f, 12.30f, 2.1f, 3, 4,   34.95f, 15.00f, 3.1f, 3, 4,
            35.9f, 17.85f, 4.7f, 3, 4,   36.0f, 18.80f, 7.2f, 4, 5,
            // High over the couch to the mantelpiece
            34.9f, 20.40f, 9.8f, 8, 5,   31.0f, 20.20f, 13.2f, 9, 5,   24.6f, 19.00f, 14.4f, 9, 5,   16.0f, 16.80f, 12.8f, 9, 5,   8.6f, 14.90f, 10.9f, 8, 5,   3.9f, 13.80f, 12.6f, 6, 6,   2.2f, 13.40f, 17.0f, 4, 6,
            2.05f, 13.35f, 22.4f, 4, 6,   2.7f, 13.10f, 27.6f, 6, 6,
            // In through the dollhouse's gable window, down its stairs and out of the front door
            5.2f, 12.20f, 32.4f, 6, 7,   9.4f, 10.90f, 35.3f, 4, 7,   13.0f, 10.30f, 35.5f, 3, 7,   16.6f, 8.40f, 35.4f, 3, 7,   20.4f, 7.60f, 35.2f, 4, 7,
            // Across the room, to the hole the plumber left
            24.6f, 7.80f, 32.6f, 8, 8,   27.4f, 8.00f, 26.6f, 9, 8,   31.0f, 7.80f, 19.0f, 9, 8,   36.0f, 6.90f, 11.4f, 8, 8,   42.0f, 5.60f, 7.0f, 8, 8,   47.4f, 4.80f, 7.8f, 6, 8,
            // Inside the wall
            50.8f, 4.50f, 11.2f, 4, 9,   52.0f, 4.90f, 15.6f, 3, 9,   52.0f, 6.80f, 21.4f, 3, 9,   52.0f, 5.30f, 26.8f, 3, 9,   52.2f, 3.90f, 31.2f, 3, 9,
            // Out under the kitchen sink
            54.1f, 3.60f, 35.0f, 4, 10,   57.8f, 3.70f, 37.2f, 4, 10,   61.6f, 4.00f, 36.4f, 4, 10,   64.0f, 4.70f, 33.2f, 5, 10,
            // Up, and along the worktop
            67.0f, 6.60f, 30.2f, 8, 11,   71.0f, 9.00f, 30.2f, 8, 11,   74.8f, 11.30f, 33.2f, 7, 11,   78.6f, 11.95f, 36.2f, 5, 12,   83.2f, 11.75f, 36.3f, 5, 12,   86.7f, 11.00f, 33.0f, 5, 12,   87.2f, 10.40f, 27.6f, 5, 12,
            87.2f, 10.50f, 21.4f, 5, 12,   85.6f, 10.60f, 15.6f, 6, 12,
            // Down to the table, and in at the gingerbread house's front door
            81.8f, 9.90f, 11.2f, 7, 13,   77.4f, 9.15f, 9.6f, 5, 14,   73.0f, 9.10f, 9.5f, 3, 14,   68.8f, 9.60f, 9.6f, 4, 14,
            // Up into the ceiling
            64.6f, 12.20f, 10.0f, 8, 15,   61.4f, 16.40f, 11.8f, 8, 15,   60.4f, 20.80f, 15.0f, 7, 15,   60.4f, 24.60f, 18.6f, 4, 15,
            60.4f, 26.75f, 23.0f, 3, 16,   58.6f, 27.00f, 27.6f, 3, 16,   54.4f, 27.00f, 30.6f, 3, 16,   49.0f, 26.25f, 31.2f, 3, 16,   43.0f, 27.00f, 31.2f, 3, 16,   38.0f, 26.70f, 31.0f, 3, 16,
            // And round the tree, all the way down
            34.9f, 25.10f, 31.2f, 5, 17,   33.2f, 22.30f, 32.3f, 5, 17,   34.3f, 18.90f, 34.1f, 4, 17,   37.4f, 15.70f, 34.6f, 4, 17,   40.4f, 12.70f, 32.9f, 4, 17,   42.4f, 9.80f, 29.6f, 5, 17,   43.6f, 6.80f, 26.0f, 6, 17,
            42.8f, 4.00f, 22.4f, 6, 17,   39.4f, 2.30f, 20.2f, 6, 17,
        };

        const float Every = 0.25f;
        const int Fine = 24; // cuts between two knots, to measure by

        static readonly Vector3[] line, ways;
        static readonly float[] wide;
        static readonly Area[] areas;
        static readonly float[] starts; // of every area: asked for at every step

        public static readonly float Length;

        static Course()
        {
            int n = knots.Length / 5;
            Vector3 P(int i) { i = (i % n + n) % n * 5; return new Vector3(knots[i], knots[i + 1], knots[i + 2]); }
            // First finely, then in even steps.
            var at = new Vector3[n * Fine + 1];
            var far = new float[at.Length];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < Fine; k++) at[i * Fine + k] = Through(P(i - 1), P(i), P(i + 1), P(i + 2), k / (float)Fine);
            at[n * Fine] = P(0);
            for (int i = 1; i < at.Length; i++) far[i] = far[i - 1] + (at[i] - at[i - 1]).magnitude;
            Length = far[far.Length - 1];
            int count = Mathf.RoundToInt(Length / Every);
            line = new Vector3[count]; ways = new Vector3[count]; wide = new float[count]; areas = new Area[count];
            for (int j = 0, i = 0; j < count; j++)
            {
                float s = j * Length / count;
                while (far[i + 1] < s) i++;
                float t = (s - far[i]) / Mathf.Max(1e-6f, far[i + 1] - far[i]), along = (i + t) / Fine;
                line[j] = Vector3.Lerp(at[i], at[i + 1], t);
                int knot = Mathf.Min((int)along, n - 1);
                wide[j] = Mathf.Lerp(knots[knot * 5 + 3], knots[(knot + 1) % n * 5 + 3], along - knot);
                areas[j] = (Area)(int)knots[knot * 5 + 4];
            }
            for (int j = 0; j < count; j++) ways[j] = (line[(j + 1) % count] - line[(j + count - 1) % count]).normalized;
            starts = new float[System.Enum.GetValues(typeof(Area)).Length];
            for (int j = count - 1; j >= 0; j--) if (areas[(j + count - 1) % count] != areas[j]) starts[(int)areas[j]] = j * Length / count;
        }

        /// <summary>Centripetal Catmull-Rom: goes through every knot, and doesn't overshoot where they are unevenly spaced.</summary>
        static Vector3 Through(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float ab = Mathf.Sqrt((b - a).magnitude), bc = Mathf.Sqrt((c - b).magnitude), cd = Mathf.Sqrt((d - c).magnitude);
            Vector3 m = (c - b) + bc * ((b - a) / ab - (c - a) / (ab + bc)), w = (c - b) + bc * ((d - c) / cd - (d - b) / (bc + cd));
            float t2 = t * t, t3 = t2 * t;
            return b * (2f * t3 - 3f * t2 + 1f) + m * (t3 - 2f * t2 + t) + c * (3f * t2 - 2f * t3) + w * (t3 - t2);
        }

        static int Cell(float s, out int next, out float t)
        {
            float k = s / Length;
            k = (k - Mathf.Floor(k)) * line.Length;
            int i = Mathf.Min((int)k, line.Length - 1);
            t = k - i;
            next = (i + 1) % line.Length;
            return i;
        }

        /// <summary>Where the line is after so many units; s goes round and round.</summary>
        public static Vector3 At(float s) { int i = Cell(s, out int j, out float t); return Vector3.Lerp(line[i], line[j], t); }
        /// <summary>Which way it goes there, one long.</summary>
        public static Vector3 Way(float s) { int i = Cell(s, out int j, out float t); return Vector3.Lerp(ways[i], ways[j], t).normalized; }
        public static float Wide(float s) { int i = Cell(s, out int j, out float t); return Mathf.Lerp(wide[i], wide[j], t); }
        public static Area Area(float s) => areas[Cell(s, out _, out _)];

        /// <summary>The two directions across the line: to the right, and up.</summary>
        public static void Across(float s, out Vector3 right, out Vector3 up) => Across(Way(s), out right, out up);
        public static void Across(Vector3 way, out Vector3 right, out Vector3 up)
        {
            right = Vector3.Cross(Vector3.up, way).normalized;
            up = Vector3.Cross(way, right);
        }

        /// <summary>How far along somebody at p is, if they were at s a moment ago: the nearest place on the line round there.</summary>
        public static float Near(Vector3 p, float s, float reach = 3f)
        {
            float best = float.MaxValue, at = s;
            for (float d = -reach; d <= reach; d += 0.5f)
            {
                float m = (At(s + d) - p).sqrMagnitude;
                if (m < best) { best = m; at = s + d; }
            }
            // Finer: how far past that spot they are.
            for (int i = 0; i < 2; i++) at += Mathf.Clamp(Vector3.Dot(p - At(at), Way(at)), -0.5f, 0.5f);
            return at;
        }

        /// <summary>The first place on the line that belongs to an area.</summary>
        public static float Start(Area area) => starts[(int)area];

        /// <summary>
        /// Hoops of light with charge in them. Told by an area, how far into it, and how far to the right of the line and above it:
        /// they hang where it takes some nerve to fly.
        /// </summary>
        static readonly (Area area, float into, float right, float up)[] hung =
        {
            (Sim.Area.Tunnel, 4.5f, 0f, 0.35f), (Sim.Area.Couch, 9f, 0.5f, -0.1f), (Sim.Area.Clock, 15.5f, 0.1f, 0f), (Sim.Area.Heights, 26f, 0f, -1.4f), (Sim.Area.Mantel, 11.5f, -0.35f, -0.35f),
            (Sim.Area.Dollhouse, 10.6f, 0f, 0.1f), (Sim.Area.Crossing, 24f, 0f, 1.5f), (Sim.Area.Wall, 11f, 0f, 0f), (Sim.Area.Cupboard, 6.2f, 0f, 0f), (Sim.Area.Counter, 14f, 0f, 0f), (Sim.Area.Gingerbread, 4.4f, 0f, 0f),
            (Sim.Area.Vent, 12f, 1.4f, 0f), (Sim.Area.Duct, 20f, 0f, 0f), (Sim.Area.Tree, 13f, 0.7f, 0f), (Sim.Area.Tree, 26f, 0.6f, 0f),
        };
        public static int Hoops => hung.Length;
        public static float HoopS(int i) => Start(hung[i].area) + hung[i].into;
        /// <summary>Where a hoop hangs, and which way it faces.</summary>
        public static Vector3 Hoop(int i, out Vector3 way)
        {
            float s = HoopS(i);
            way = Way(s);
            Across(way, out var right, out var up);
            return At(s) + right * hung[i].right + up * hung[i].up;
        }
    }
}
