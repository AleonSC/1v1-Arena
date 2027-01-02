using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// A side lane: a narrower road that peels off the main one, runs beside it and joins it again.
    ///
    /// Its frames are listed by the progress of the main road next to them, so a car's progress means the same
    /// whichever road it is on. How far a metre of progress is on this road is in Frame.scale.
    /// </summary>
    public sealed class Fork
    {
        /// <summary>Frames kept either side of the lane, for cameras and drivers looking back or ahead of its ends.</summary>
        const float Spare = 90f;
        /// <summary>Length of the crash barrier in front of the wall between the two roads.</summary>
        public const float Wedge = 16f;
        public const float HalfWidth = 5f;
        const float Clear = 1.3f;

        public readonly string Name;
        public readonly int Lane;
        /// <summary>1 when it leaves to the right, -1 to the left.</summary>
        public readonly float Side;
        /// <summary>Progress where the road starts to widen, where the roads are apart, where they meet, and where it is over.</summary>
        public readonly float From, Nose, Rejoin, To;

        readonly float easing, extra, start, step;
        readonly Frame[] frames;
        readonly float[] headings;

        /// <param name="extra">How much further out than the edge of the main road it runs.</param>
        /// <param name="rise">Height gained half way along, negative to dive under.</param>
        /// <param name="jump">Height of a hump half way along.</param>
        public Fork(Track track, string name, int lane, float side, float from, float to, float easing, float extra, float rise, float jump)
        {
            Name = name;
            Lane = lane;
            Side = side;
            From = from;
            To = to;
            this.easing = easing;
            this.extra = extra;
            Nose = From;
            while (Offset(Nose) - HalfWidth < Track.HalfWidth + Clear) Nose += 0.5f;
            Rejoin = To - (Nose - From);

            step = track.Step;
            start = From - Spare;
            int n = Mathf.CeilToInt((To - From + Spare * 2) / step) + 1;
            var points = new Vector3[n + 2]; // one more at each end, for the slopes
            // Between the noses it finds its own way up and down, leaving with the slope of the main road and arriving with it.
            float length = Rejoin - Nose, h0 = Beside(track, Nose).y, h1 = Beside(track, Rejoin).y;
            float g0 = (h0 - Beside(track, Nose - 2f).y) / 2f * length, g1 = (Beside(track, Rejoin + 2f).y - h1) / 2f * length;
            for (int i = 0; i < points.Length; i++)
            {
                float s = start + (i - 1) * step;
                Vector3 p = Beside(track, s);
                float t = (s - Nose) / length;
                if (t > 0 && t < 1)
                {
                    float t2 = t * t, t3 = t2 * t;
                    p.y = (2 * t3 - 3 * t2 + 1) * h0 + (t3 - 2 * t2 + t) * g0 + (3 * t2 - 2 * t3) * h1 + (t3 - t2) * g1;
                    float bell = 16 * t2 * (1 - t) * (1 - t);
                    p.y += rise * bell;
                    float hump = (t - 0.5f) * length / 34f;
                    p.y += jump * Mathf.Exp(-hump * hump);
                }
                points[i] = p;
            }

            frames = new Frame[n];
            headings = new float[n];
            var bank = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[i], b = points[i + 1], c = points[i + 2];
                Vector3 t0 = (b - a).normalized, t1 = (c - b).normalized;
                ref Frame f = ref frames[i];
                f.pos = b;
                f.forward = (c - a).normalized;
                f.scale = (c - a).magnitude / (2 * step);
                f.curve = Vector3.Cross(t0, t1).y / (step * f.scale);
                f.crest = -(t1.y - t0.y) / (step * f.scale);
                bank[i] = f.curve;
            }
            for (int k = 0; k < 40; k++) bank = Track.Smooth(bank);
            for (int i = 0; i < n; i++)
            {
                ref Frame f = ref frames[i];
                float s = start + i * step;
                Frame main = track.At(s);
                Vector3 flat = Vector3.Cross(Vector3.up, f.forward).normalized, up = Vector3.Cross(f.forward, flat);
                float roll = Mathf.Clamp(bank[i] * 45f, -0.36f, 0.36f);
                Vector3 own = flat * Mathf.Cos(roll) - up * Mathf.Sin(roll);
                // Where the roads are one, they share a surface.
                Vector3 shared = Vector3.Cross(main.up, f.forward).normalized;
                float apart = Mathf.Min(Mathf.InverseLerp(Nose, Nose + 60f, s), Mathf.InverseLerp(Rejoin, Rejoin - 60f, s));
                f.right = Vector3.LerpUnclamped(shared, own, Ease(apart)).normalized;
                f.up = Vector3.Cross(f.forward, f.right);
                headings[i] = Mathf.Atan2(Vector3.Dot(f.forward, main.right), Vector3.Dot(f.forward, main.forward));
            }
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6 - 15) + 10); }

        /// <summary>Distance of its centre line from the main road's, always positive.</summary>
        public float Offset(float s) =>
            Track.HalfWidth - HalfWidth + extra * Ease(Mathf.Min((s - From) / easing, (To - s) / easing));

        Vector3 Beside(Track track, float s)
        {
            Frame f = track.At(s);
            return f.pos + f.right * (Offset(s) * Side);
        }

        /// <summary>Whether this part of the lap is beside the lane, or within `margin` of its ends.</summary>
        public bool Near(float s, float margin) => s > From - margin && s < To + margin;
        public bool Apart(float s) => s > Nose && s < Rejoin;

        public bool TryAt(float s, out Frame frame)
        {
            float at = (s - start) / step;
            int i = (int)at;
            frame = default;
            if (at < 0 || i + 1 >= frames.Length) return false;
            frame = Frame.Lerp(frames[i], frames[i + 1], at - i);
            return true;
        }

        /// <summary>Which way it points compared with the main road beside it, in radians, positive to the right.</summary>
        public float Heading(float s)
        {
            float at = Mathf.Clamp((s - start) / step, 0, headings.Length - 1.001f);
            int i = (int)at;
            return Mathf.LerpUnclamped(headings[i], headings[i + 1], at - i);
        }

        /// <summary>The line on the main road where cars part ways, measured towards this lane.</summary>
        public float Parting => Track.HalfWidth + Clear * 0.5f;

        /// <summary>
        /// Edges of the main road where the two are joined, for a car `x` metres out, measured towards this lane.
        /// </summary>
        public void Mouth(float s, float x, out float inner, out float outer)
        {
            inner = -Track.HalfWidth;
            outer = Track.HalfWidth;
            if (s <= From || s >= To || Apart(s)) return;
            float edge = Offset(s) + HalfWidth;
            // The barrier starts as a point and widens to the wall between the roads.
            float blunt = 1 - Mathf.Min(Mathf.Abs(s - Nose), Mathf.Abs(s - Rejoin)) / Wedge;
            if (blunt <= 0) { outer = edge; return; }
            if (x > Parting) { inner = Mathf.Lerp(Parting - Clear, Offset(s) - HalfWidth, blunt); outer = edge; }
            else outer = Mathf.Lerp(Parting + Clear, Track.HalfWidth, blunt);
        }
    }
}
