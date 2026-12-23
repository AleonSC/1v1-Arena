using System.Collections.Generic;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>A point on the track with its local axes.</summary>
    public struct Frame
    {
        public Vector3 pos, forward, right, up;
        /// <summary>Heading change per metre, positive when the road turns right.</summary>
        public float curve;
        /// <summary>How sharply the road falls away per metre, positive over a crest.</summary>
        public float crest;

        public Vector3 Point(float x, float y) => pos + right * x + up * y;
    }

    public struct BoostPad
    {
        public float s, x;
        public const float HalfWidth = 2f, Length = 14f;
    }

    /// <summary>
    /// A closed circuit. Everything on it is addressed by distance along the centre line (s)
    /// and offset to the right (x), so cars can never tunnel through or fall off the road.
    /// </summary>
    public sealed class Track
    {
        // x, height, z. Edit these to reshape the circuit.
        static readonly Vector3[] ControlPoints =
        {
            new Vector3(0, 14, 0),       new Vector3(0, 14, 260),     new Vector3(0, 15, 520),
            new Vector3(90, 20, 740),    new Vector3(320, 32, 830),   new Vector3(560, 36, 740),
            new Vector3(700, 28, 560),   new Vector3(880, 20, 440),   new Vector3(1110, 24, 440),
            new Vector3(1290, 32, 310),  new Vector3(1290, 38, 90),   new Vector3(1120, 32, -40),
            new Vector3(900, 22, -30),   new Vector3(720, 16, 80),    new Vector3(530, 16, 90),
            new Vector3(420, 22, -60),   new Vector3(440, 32, -270),  new Vector3(330, 34, -440),
            new Vector3(130, 26, -450),  new Vector3(10, 16, -270),
        };

        // Jumps: lap fraction, height, length.
        static readonly Vector3[] Crests =
        {
            new Vector3(0.055f, 5f, 44f), new Vector3(0.245f, 5f, 44f), new Vector3(0.57f, 4.5f, 44f),
        };

        public const float HalfWidth = 9.5f;

        public readonly float Length;
        public readonly float Step;
        public readonly Frame[] Frames;
        public readonly List<BoostPad> Pads = new List<BoostPad>();

        public Track()
        {
            var pts = Resample(Spline(ControlPoints, 64), 2f);
            for (int i = 0; i < 160; i++) pts = Smooth(pts);
            pts = Resample(pts, 2f);

            int n = pts.Length;
            float length = Perimeter(pts);
            for (int i = 0; i < n; i++)
                foreach (var c in Crests)
                {
                    float d = Mathf.Abs((float)i / n - c.x);
                    d = Mathf.Min(d, 1 - d) * length / c.z;
                    pts[i].y += c.y * Mathf.Exp(-d * d);
                }
            pts = Resample(pts, 2f);
            n = pts.Length;
            Length = Perimeter(pts);
            Step = Length / n;

            Frames = new Frame[n];
            var curves = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = pts[(i + n - 1) % n], b = pts[i], c = pts[(i + 1) % n];
                Vector3 t0 = (b - a).normalized, t1 = (c - b).normalized;
                curves[i] = Vector3.Cross(t0, t1).y / Step;
                Frames[i].pos = b;
                Frames[i].forward = (c - a).normalized;
                Frames[i].crest = -(t1.y - t0.y) / Step;
            }
            var bank = curves;
            for (int k = 0; k < 40; k++) bank = Smooth(bank);
            for (int i = 0; i < n; i++)
            {
                ref Frame f = ref Frames[i];
                f.curve = curves[i];
                Vector3 flat = Vector3.Cross(Vector3.up, f.forward).normalized;
                Vector3 up = Vector3.Cross(f.forward, flat);
                // Turning right (positive) drops the right-hand edge.
                float roll = Mathf.Clamp(bank[i] * 45f, -0.36f, 0.36f);
                f.right = flat * Mathf.Cos(roll) - up * Mathf.Sin(roll);
                f.up = Vector3.Cross(f.forward, f.right);
            }

            AddPad(0.035f, 0f); AddPad(0.215f, 4f); AddPad(0.36f, -4f); AddPad(0.50f, -3f);
            AddPad(0.615f, 4f); AddPad(0.735f, -4f); AddPad(0.955f, 3f);
        }

        void AddPad(float lapFraction, float x) => Pads.Add(new BoostPad { s = lapFraction * Length, x = x });

        public float Wrap(float s)
        {
            s %= Length;
            return s < 0 ? s + Length : s;
        }

        /// <summary>How far `to` is ahead of `from` by the shortest way round, whatever lap each is on.</summary>
        public float Gap(float from, float to)
        {
            float gap = Wrap(to - from);
            return gap > Length * 0.5f ? gap - Length : gap;
        }

        public Frame At(float s)
        {
            float f = Wrap(s) / Step;
            int i = (int)f;
            float t = f - i;
            int n = Frames.Length;
            ref Frame a = ref Frames[i % n];
            ref Frame b = ref Frames[(i + 1) % n];
            Frame r;
            r.pos = Vector3.LerpUnclamped(a.pos, b.pos, t);
            r.forward = Vector3.LerpUnclamped(a.forward, b.forward, t).normalized;
            r.right = Vector3.LerpUnclamped(a.right, b.right, t).normalized;
            r.up = Vector3.Cross(r.forward, r.right);
            r.curve = Mathf.LerpUnclamped(a.curve, b.curve, t);
            r.crest = Mathf.LerpUnclamped(a.crest, b.crest, t);
            return r;
        }

        static float Perimeter(Vector3[] p)
        {
            float total = 0;
            for (int i = 0; i < p.Length; i++) total += Vector3.Distance(p[i], p[(i + 1) % p.Length]);
            return total;
        }

        // Closed Catmull-Rom spline.
        static Vector3[] Spline(Vector3[] p, int perSegment)
        {
            var result = new Vector3[p.Length * perSegment];
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 a = p[(i + p.Length - 1) % p.Length], b = p[i];
                Vector3 c = p[(i + 1) % p.Length], d = p[(i + 2) % p.Length];
                for (int j = 0; j < perSegment; j++)
                {
                    float t = (float)j / perSegment, t2 = t * t, t3 = t2 * t;
                    result[i * perSegment + j] = 0.5f * (2f * b + (c - a) * t
                        + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
                }
            }
            return result;
        }

        static Vector3[] Resample(Vector3[] p, float spacing)
        {
            float total = Perimeter(p);
            int n = Mathf.RoundToInt(total / spacing), seg = 0;
            float step = total / n, walked = 0;
            var result = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float target = i * step;
                float len = Vector3.Distance(p[seg], p[(seg + 1) % p.Length]);
                while (walked + len < target && seg < p.Length - 1)
                {
                    walked += len;
                    seg++;
                    len = Vector3.Distance(p[seg], p[(seg + 1) % p.Length]);
                }
                result[i] = Vector3.LerpUnclamped(p[seg], p[(seg + 1) % p.Length], (target - walked) / len);
            }
            return result;
        }

        static Vector3[] Smooth(Vector3[] p)
        {
            int n = p.Length;
            var r = new Vector3[n];
            for (int i = 0; i < n; i++) r[i] = p[i] * 0.5f + (p[(i + n - 1) % n] + p[(i + 1) % n]) * 0.25f;
            return r;
        }

        static float[] Smooth(float[] p)
        {
            int n = p.Length;
            var r = new float[n];
            for (int i = 0; i < n; i++) r[i] = p[i] * 0.5f + (p[(i + n - 1) % n] + p[(i + 1) % n]) * 0.25f;
            return r;
        }
    }
}
