using System;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// A few numbers that change over time, written down for certain moments. In between they flow from one to the next, never with a
    /// jolt, and never past either of the two they're between: a foot that's in the same place twice in a row stays there.
    /// </summary>
    public sealed class Track
    {
        readonly int wide, count;
        readonly float[] times, values, slopes;

        /// <summary>rows: a moment and then `wide` numbers, again and again, in order.</summary>
        public Track(int wide, params float[] rows)
        {
            this.wide = wide;
            count = rows.Length / (wide + 1);
            if (count < 1 || rows.Length != count * (wide + 1)) throw new ArgumentException("half a row in a track");
            times = new float[count]; values = new float[count * wide]; slopes = new float[count * wide];
            for (int k = 0; k < count; k++)
            {
                times[k] = rows[k * (wide + 1)];
                if (k > 0 && times[k] <= times[k - 1]) throw new ArgumentException("a track goes back in time at " + times[k]);
                for (int i = 0; i < wide; i++) values[k * wide + i] = rows[k * (wide + 1) + 1 + i];
            }
            for (int k = 1; k < count - 1; k++)
                for (int i = 0; i < wide; i++)
                {
                    float before = times[k] - times[k - 1], after = times[k + 1] - times[k];
                    float a = (values[k * wide + i] - values[(k - 1) * wide + i]) / before, b = (values[(k + 1) * wide + i] - values[k * wide + i]) / after;
                    if (a * b <= 0f) continue; // it turns round here, or rests
                    float one = 2f * after + before, two = after + 2f * before;
                    slopes[k * wide + i] = (one + two) / (one / a + two / b);
                }
        }

        public float End => times[count - 1];

        /// <summary>One of the numbers at a moment.</summary>
        public float At(float t, int i = 0)
        {
            if (t <= times[0]) return values[i];
            if (t >= times[count - 1]) return values[(count - 1) * wide + i];
            int k = 0;
            while (t >= times[k + 1]) k++;
            float long_ = times[k + 1] - times[k], u = (t - times[k]) / long_, v = 1f - u;
            int a = k * wide + i, b = a + wide;
            return values[a] * v * v * (1f + 2f * u) + values[b] * u * u * (3f - 2f * u) + long_ * (slopes[a] * v * v * u - slopes[b] * u * u * v);
        }

        public Vector3 Spot(float t, int from = 0) => new Vector3(At(t, from), At(t, from + 1), At(t, from + 2));
    }

    /// <summary>The same for a whole body: what it aims for at certain moments, and everything in between.</summary>
    public sealed class Reel
    {
        const int Wide = 62; // ten places, eight turns
        readonly Track track;

        public Reel(params (float t, Aim aim)[] keys)
        {
            var rows = new float[keys.Length * (Wide + 1)];
            var last = new float[Wide];
            var now = new float[Wide];
            for (int k = 0; k < keys.Length; k++)
            {
                Take(keys[k].aim, now);
                // A turn can be written in two ways: take the one that's next to the last.
                for (int q = 30; q < Wide; q += 4)
                    if (k > 0 && now[q] * last[q] + now[q + 1] * last[q + 1] + now[q + 2] * last[q + 2] + now[q + 3] * last[q + 3] < 0f)
                        for (int i = q; i < q + 4; i++) now[i] = -now[i];
                rows[k * (Wide + 1)] = keys[k].t;
                Array.Copy(now, 0, rows, k * (Wide + 1) + 1, Wide);
                Array.Copy(now, last, Wide);
            }
            track = new Track(Wide, rows);
        }

        public Aim At(float t)
        {
            Vector3 P(int i) => track.Spot(t, i * 3);
            Quaternion T(int i)
            {
                float x = track.At(t, 30 + i * 4), y = track.At(t, 31 + i * 4), z = track.At(t, 32 + i * 4), w = track.At(t, 33 + i * 4), n = 1f / Mathf.Sqrt(Mathf.Max(1e-8f, x * x + y * y + z * z + w * w));
                return new Quaternion(x * n, y * n, z * n, w * n);
            }
            return new Aim
            {
                Hips = P(0), HandL = P(1), HandR = P(2), FootL = P(3), FootR = P(4), ElbowL = P(5), ElbowR = P(6), KneeL = P(7), KneeR = P(8), Pad = P(9),
                HipsTurn = T(0), ChestTurn = T(1), HeadTurn = T(2), HandTurnL = T(3), HandTurnR = T(4), FootTurnL = T(5), FootTurnR = T(6), PadTurn = T(7),
            };
        }

        static void Take(in Aim a, float[] to)
        {
            int n = 0;
            void P(Vector3 v) { to[n++] = v.x; to[n++] = v.y; to[n++] = v.z; }
            void T(Quaternion q) { to[n++] = q.x; to[n++] = q.y; to[n++] = q.z; to[n++] = q.w; }
            P(a.Hips); P(a.HandL); P(a.HandR); P(a.FootL); P(a.FootR); P(a.ElbowL); P(a.ElbowR); P(a.KneeL); P(a.KneeR); P(a.Pad);
            T(a.HipsTurn); T(a.ChestTurn); T(a.HeadTurn); T(a.HandTurnL); T(a.HandTurnR); T(a.FootTurnL); T(a.FootTurnR); T(a.PadTurn);
        }
    }
}
