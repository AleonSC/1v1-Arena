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
        /// <summary>Metres of this road per metre of progress. 1 on the main road.</summary>
        public float scale;

        public Vector3 Point(float x, float y) => pos + right * x + up * y;

        public static Frame Lerp(in Frame a, in Frame b, float t)
        {
            Frame r;
            r.pos = Vector3.LerpUnclamped(a.pos, b.pos, t);
            r.forward = Vector3.LerpUnclamped(a.forward, b.forward, t).normalized;
            r.right = Vector3.LerpUnclamped(a.right, b.right, t).normalized;
            r.up = Vector3.Cross(r.forward, r.right);
            r.curve = Mathf.LerpUnclamped(a.curve, b.curve, t);
            r.crest = Mathf.LerpUnclamped(a.crest, b.crest, t);
            r.scale = Mathf.LerpUnclamped(a.scale, b.scale, t);
            return r;
        }
    }

    public struct BoostPad
    {
        /// <summary>0 on the main road, otherwise the side lane's number.</summary>
        public int lane;
        public float s, x;
        public const float HalfWidth = 2f, Length = 14f;
    }

    /// <summary>
    /// A closed circuit. Everything on it is addressed by distance along the centre line (s)
    /// and offset to the right (x), so cars can never tunnel through or fall off the road.
    /// Side lanes (Fork) have a centre line of their own; what is on one also has the lane's number.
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
        /// <summary>The side lanes. Lane number = place in this list + 1.</summary>
        public readonly List<Fork> Forks = new List<Fork>();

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
                Frames[i].scale = 1;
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

            AddPad(0.035f, 0f); AddPad(0.215f, 4f); AddPad(0.36f, -4f); AddPad(0.447f, -3f);
            AddPad(0.615f, 4f); AddPad(0.735f, -4f); AddPad(0.955f, 3f);

            // The shorter way round is the harder one to drive; the longer way pays in boost.
            AddFork("UNDERPASS", 1, 0.180f, 0.281f, 185f, 27f, -7f, 0f);
            AddFork("SKYWAY", -1, 0.455f, 0.557f, 190f, 25f, 7f, 2.2f);
            AddFork("ALLEY", 1, 0.774f, 0.880f, 190f, 27f, 0f, 0f);
            AddPad(0.213f, 0f, 1); AddPad(0.481f, -1.5f, 2); AddPad(0.497f, 1.5f, 2); AddPad(0.524f, 0f, 2);
        }

        void AddPad(float lapFraction, float x, int lane = 0) => Pads.Add(new BoostPad { s = lapFraction * Length, x = x, lane = lane });

        void AddFork(string name, float side, float from, float to, float easing, float extra, float rise, float jump) =>
            Forks.Add(new Fork(this, name, Forks.Count + 1, side, from * Length, to * Length, easing, extra, rise, jump));

        public float HalfWidthOf(int lane) => lane == 0 ? HalfWidth : Fork.HalfWidth;

        /// <summary>The road's axes on the main road (lane 0) or a side lane.</summary>
        public Frame At(int lane, float s)
        {
            if (lane == 0) return At(s);
            Fork fork = Forks[lane - 1];
            if (fork.TryAt(Wrap(s), out Frame f)) return f;
            f = At(s); // far off its ends: keep to the side of the main road it is on
            f.pos += f.right * (fork.Offset(Wrap(s)) * fork.Side);
            return f;
        }

        /// <summary>The side lane that is joined to the main road here, or null. `margin` looks that far past its ends.</summary>
        public Fork ForkAt(float s, float margin = 0)
        {
            s = Wrap(s);
            foreach (var fork in Forks)
                if (fork.Near(s, margin)) return fork;
            return null;
        }

        /// <summary>Moves a pose from the lane it is on to another one beside it. Returns how far the road's direction turned.</summary>
        public float Shift(ref CarPose pose, int to)
        {
            if (pose.lane == to) return 0;
            float turned = 0;
            if (pose.lane != 0)
            {
                Fork fork = Forks[pose.lane - 1];
                float s = Wrap(pose.progress), h = fork.Heading(s);
                pose.progress -= pose.x * Mathf.Sin(h);
                pose.x = fork.Offset(s) * fork.Side + pose.x * Mathf.Cos(h);
                turned -= h;
            }
            if (to != 0)
            {
                Fork fork = Forks[to - 1];
                float s = Wrap(pose.progress), h = fork.Heading(s), d = pose.x - fork.Offset(s) * fork.Side;
                pose.progress += d * Mathf.Sin(h) / (fork.TryAt(s, out Frame f) ? f.scale : 1);
                pose.x = d * Mathf.Cos(h);
                turned += h;
            }
            pose.yaw -= turned;
            pose.lane = to;
            return turned;
        }

        /// <summary>The lane something at (progress, x) on `lane` belongs to: it changes as it passes the wall between two roads.</summary>
        public int LaneFor(int lane, float progress, float x)
        {
            float s = Wrap(progress);
            if (lane != 0)
            {
                Fork on = Forks[lane - 1];
                return s > on.Nose - 3f && s < on.Rejoin + 3f ? lane : 0;
            }
            Fork fork = ForkAt(s);
            return fork != null && fork.Apart(s) && x * fork.Side > fork.Parting ? fork.Lane : 0;
        }

        /// <summary>Where the walls are for something at (s, x), and how much further right each one gets per metre.</summary>
        public void Walls(int lane, float progress, float x, out float left, out float right, out float leftSlope, out float rightSlope)
        {
            float half = HalfWidthOf(lane);
            left = -half;
            right = half;
            leftSlope = rightSlope = 0;
            if (lane != 0) return;
            float s = Wrap(progress);
            Fork fork = ForkAt(s);
            if (fork == null || fork.Apart(s)) return;
            // Compare with a metre further from the split, or nearer to it just where the barrier starts.
            float way = s < fork.Nose ? -1f : 1f, gap = s < fork.Nose ? fork.Nose - s : s - fork.Rejoin;
            if (gap < Fork.Wedge && gap + 1f >= Fork.Wedge) way = -way;
            fork.Mouth(s, x * fork.Side, out float inner, out float outer);
            fork.Mouth(s + way, x * fork.Side, out float inner2, out float outer2);
            if (fork.Side > 0) { left = inner; right = outer; leftSlope = (inner2 - inner) * way; rightSlope = (outer2 - outer) * way; }
            else { left = -outer; right = -inner; leftSlope = (outer - outer2) * way; rightSlope = (inner - inner2) * way; }
        }

        /// <summary>Which way the road leads at a point: straight on, except where the way into a side lane has begun.</summary>
        public float Leads(int lane, float progress, float x)
        {
            if (lane != 0) return 0;
            float s = Wrap(progress);
            Fork fork = ForkAt(s);
            return fork != null && !fork.Apart(s) && x * fork.Side > Mathf.Min(fork.Offset(s) - 2f, fork.Parting) ? fork.Heading(s) : 0;
        }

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
            return Frame.Lerp(a, b, t);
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

        internal static float[] Smooth(float[] p)
        {
            int n = p.Length;
            var r = new float[n];
            for (int i = 0; i < n; i++) r[i] = p[i] * 0.5f + (p[(i + n - 1) % n] + p[(i + 1) % n]) * 0.25f;
            return r;
        }
    }
}
