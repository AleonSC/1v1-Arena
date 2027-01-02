using System.Collections.Generic;
using Racing.Sim;
using UnityEngine;

namespace Racing.Procedural
{
    /// <summary>
    /// For ApexEmerge.cginc: when what is where in the world is built (see Intro). Everything is in metres along the road from where
    /// that begins.
    /// </summary>
    public sealed class IntroMap
    {
        /// <summary>How many pixels wide they are.</summary>
        public const int Near = 1024, Far = 192;
        /// <summary>Two numbers a pixel: how far along the nearest road it is, and how far off its edge. 999 where there is none.</summary>
        public readonly float[] Way = new float[Near * Near * 2];
        /// <summary>When the world is this far.</summary>
        public readonly float[] Reach = new float[Far * Far];
        /// <summary>A corner of what they cover, and 1 / its size.</summary>
        public readonly Vector4 WayBox, ReachBox;

        const float Step = 2f, Beside = 34f, Beyond = 1300f;
        /// <summary>How much longer the world takes for a metre away from the road than for one along it.</summary>
        const float Slower = 6f;

        struct Spot { public float x, z, s, dx, dz, half; }

        public IntroMap(Track track)
        {
            var spots = new List<Spot>();
            void Along(int lane, float from, float to)
            {
                float half = track.HalfWidthOf(lane);
                for (float s = from; s < to; s += Step)
                {
                    Frame f = track.At(lane, s);
                    float flat = Mathf.Max(new Vector2(f.forward.x, f.forward.z).magnitude, 0.01f);
                    spots.Add(new Spot { x = f.pos.x, z = f.pos.z, s = Mathf.Repeat(s - Intro.Origin, track.Length), dx = f.forward.x / flat, dz = f.forward.z / flat, half = half });
                }
            }
            Along(0, Intro.Origin, track.Length + Intro.Origin);
            foreach (var fork in track.Forks) Along(fork.Lane, fork.Nose, fork.Rejoin); // these count from the main road's metres
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var p in spots)
            {
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
            }

            float left = x0 - 60, low = z0 - 60, wide = Near / (x1 - x0 + 120), tall = Near / (z1 - z0 + 120);
            WayBox = new Vector4(left, low, wide / Near, tall / Near);
            var best = new float[Near * Near];
            for (int i = 0; i < best.Length; i++) best[i] = Way[i * 2] = Way[i * 2 + 1] = 999;
            foreach (var p in spots)
            {
                int u0 = Mathf.Max(0, (int)((p.x - Beside - left) * wide)), u1 = Mathf.Min(Near - 1, (int)((p.x + Beside - left) * wide) + 1);
                int v0 = Mathf.Max(0, (int)((p.z - Beside - low) * tall)), v1 = Mathf.Min(Near - 1, (int)((p.z + Beside - low) * tall) + 1);
                for (int v = v0; v <= v1; v++)
                    for (int u = u0, o = v * Near + u0; u <= u1; u++, o++)
                    {
                        float x = (u + 0.5f) / wide + left - p.x, z = (v + 0.5f) / tall + low - p.z, off = (float)System.Math.Sqrt(x * x + z * z) - p.half;
                        if (off >= best[o]) continue;
                        best[o] = off;
                        Way[o * 2] = Mathf.Max(0, p.s + x * p.dx + z * p.dz);
                        Way[o * 2 + 1] = Mathf.Max(0, off);
                    }
            }

            // Everywhere: the soonest that something which goes along the road, and more slowly off it, could be here.
            left = x0 - Beyond; low = z0 - Beyond; wide = (x1 - x0 + 2 * Beyond) / Far; tall = (z1 - z0 + 2 * Beyond) / Far;
            ReachBox = new Vector4(left, low, 1 / (wide * Far), 1 / (tall * Far));
            for (int i = 0; i < Reach.Length; i++) Reach[i] = track.Length + 2400f; // the far hills come with the last of it
            for (int i = 0; i < spots.Count; i += 6)
            {
                Spot p = spots[i];
                for (int v = 0, o = 0; v < Far; v++)
                {
                    float z = (v + 0.5f) * tall + low - p.z;
                    for (int u = 0; u < Far; u++, o++)
                    {
                        float x = (u + 0.5f) * wide + left - p.x, e = Reach[o] - p.s;
                        if (e > 0 && Slower * Slower * (x * x + z * z) < e * e) Reach[o] = p.s + Slower * (float)System.Math.Sqrt(x * x + z * z);
                    }
                }
            }
        }
    }
}
