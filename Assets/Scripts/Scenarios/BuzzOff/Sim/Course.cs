using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// The way through a map: a closed line through its knots, which Art/BuzzOff/base.py reads too, so that everything is built round it.
    /// y is up, and everything is in units of ten centimetres. The knots of every map are in a file of its own: House.cs and the others.
    /// </summary>
    public sealed class Course
    {
        const float Every = 0.25f;
        const int Fine = 24; // cuts between two knots, to measure by

        readonly Vector3[] line, ways;
        readonly float[] wide;
        readonly int[] areas;
        readonly float[] starts; // of every area: asked for at every step
        readonly (int area, float into, float right, float up)[] hung;

        public readonly float Length;

        /// <param name="knots">For every one x, y, z, how far one may stray from the line there, and which place that is.</param>
        /// <param name="hung">
        /// Hoops of light with charge in them. Told by an area, how far into it, and how far to the right of the line and above it: they
        /// hang where it takes some nerve to fly. No more than 30.
        /// </param>
        public Course(float[] knots, (int area, float into, float right, float up)[] hung)
        {
            this.hung = hung;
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
            line = new Vector3[count]; ways = new Vector3[count]; wide = new float[count]; areas = new int[count];
            for (int j = 0, i = 0; j < count; j++)
            {
                float s = j * Length / count;
                while (far[i + 1] < s) i++;
                float t = (s - far[i]) / Mathf.Max(1e-6f, far[i + 1] - far[i]), along = (i + t) / Fine;
                line[j] = Vector3.Lerp(at[i], at[i + 1], t);
                int knot = Mathf.Min((int)along, n - 1);
                wide[j] = Mathf.Lerp(knots[knot * 5 + 3], knots[(knot + 1) % n * 5 + 3], along - knot);
                areas[j] = (int)knots[knot * 5 + 4];
            }
            for (int j = 0; j < count; j++) ways[j] = (line[(j + 1) % count] - line[(j + count - 1) % count]).normalized;
            int most = 0;
            foreach (int a in areas) most = Mathf.Max(most, a);
            starts = new float[most + 1];
            for (int j = count - 1; j >= 0; j--) if (areas[(j + count - 1) % count] != areas[j]) starts[areas[j]] = j * Length / count;
        }

        /// <summary>Centripetal Catmull-Rom: goes through every knot, and doesn't overshoot where they are unevenly spaced.</summary>
        static Vector3 Through(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float ab = Mathf.Sqrt((b - a).magnitude), bc = Mathf.Sqrt((c - b).magnitude), cd = Mathf.Sqrt((d - c).magnitude);
            Vector3 m = (c - b) + bc * ((b - a) / ab - (c - a) / (ab + bc)), w = (c - b) + bc * ((d - c) / cd - (d - b) / (bc + cd));
            float t2 = t * t, t3 = t2 * t;
            return b * (2f * t3 - 3f * t2 + 1f) + m * (t3 - 2f * t2 + t) + c * (3f * t2 - 2f * t3) + w * (t3 - t2);
        }

        int Cell(float s, out int next, out float t)
        {
            float k = s / Length;
            k = (k - Mathf.Floor(k)) * line.Length;
            int i = Mathf.Min((int)k, line.Length - 1);
            t = k - i;
            next = (i + 1) % line.Length;
            return i;
        }

        /// <summary>Where the line is after so many units; s goes round and round.</summary>
        public Vector3 At(float s) { int i = Cell(s, out int j, out float t); return Vector3.Lerp(line[i], line[j], t); }
        /// <summary>Which way it goes there, one long.</summary>
        public Vector3 Way(float s) { int i = Cell(s, out int j, out float t); return Vector3.Lerp(ways[i], ways[j], t).normalized; }
        public float Wide(float s) { int i = Cell(s, out int j, out float t); return Mathf.Lerp(wide[i], wide[j], t); }
        /// <summary>Which of the map's places that is.</summary>
        public int Area(float s) => areas[Cell(s, out _, out _)];

        /// <summary>The two directions across the line: to the right, and up.</summary>
        public void Across(float s, out Vector3 right, out Vector3 up) => Across(Way(s), out right, out up);
        public static void Across(Vector3 way, out Vector3 right, out Vector3 up)
        {
            right = Vector3.Cross(Vector3.up, way).normalized;
            up = Vector3.Cross(way, right);
        }

        /// <summary>How far along somebody at p is, if they were at s a moment ago: the nearest place on the line round there.</summary>
        public float Near(Vector3 p, float s, float reach = 3f)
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
        public float Start(int area) => starts[area];

        public int Hoops => hung.Length;
        public float HoopS(int i) => Start(hung[i].area) + hung[i].into;
        /// <summary>Where a hoop hangs, and which way it faces.</summary>
        public Vector3 Hoop(int i, out Vector3 way)
        {
            float s = HoopS(i);
            way = Way(s);
            Across(way, out var right, out var up);
            return At(s) + right * hung[i].right + up * hung[i].up;
        }
    }
}
