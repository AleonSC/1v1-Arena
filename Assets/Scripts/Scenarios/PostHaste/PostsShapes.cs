using System;
using System.Collections.Generic;
using Posts.Sim;
using UnityEngine;

namespace Posts
{
    /// <summary>Corners and triangles, as PostsBody.shader wants them. In the colour's alpha is what it's made of; More: how open a spot is, which of the two faces it belongs to, and for wood the way to the middle.</summary>
    public sealed class Solid
    {
        public Vector3[] At, Facing;
        public Color32[] Color;
        public Vector4[] More, Bone, Much;
        public int[] Triangles;
    }

    /// <summary>What there is to see: the two masters, from Art/PostHaste, and the posts and the lake, from here.</summary>
    public static class PostsShapes
    {
        public const byte Wood = 9, Water = 10;

        /// <summary>The posts: where (x, z), how far up, how thick. First two for each master, left and right, and then those that nobody stands on.</summary>
        public static readonly Vector4[] Stakes = Stand();

        static Vector4[] Stand()
        {
            var all = new List<Vector4>();
            for (int who = 0; who < 2; who++)
                foreach (var foot in new[] { Stance.StandL, Stance.StandR })
                {
                    float s = who == 0 ? 1f : -1f;
                    all.Add(new Vector4(foot.x * s, (foot.z + 0.03f) * s - 0.5f * Rules.Gap * s, 0f, 0.118f));
                }
            foreach (var p in new[] { new Vector4(-2.2f, 4.1f, -1.2f, 0.12f), new Vector4(-2.7f, 4.7f, -1.6f, 0.11f), new Vector4(2.3f, 5.6f, -1.5f, 0.12f), new Vector4(-5.2f, -1.9f, -1.3f, 0.12f), new Vector4(2.4f, -4.4f, -1.4f, 0.12f), new Vector4(-2.6f, -5.4f, -1.7f, 0.11f) }) all.Add(p);
            return all.ToArray();
        }

        /// <summary>All the posts in one. Hand-cut: none is quite round, or quite straight.</summary>
        public static Solid Posts()
        {
            const int around = 20, rows = 14;
            var at = new List<Vector3>(); var facing = new List<Vector3>(); var color = new List<Color32>(); var more = new List<Vector4>(); var tris = new List<int>();
            var wood = new Color32(58, 54, 50, Wood);
            for (int n = 0; n < Stakes.Length; n++)
            {
                var s = Stakes[n];
                float bottom = Rules.Water - 0.6f, tiltX = Mathf.Sin(n * 2.4f) * 0.025f, tiltZ = Mathf.Sin(n * 5.1f + 1f) * 0.025f;
                Vector3 Spot(float y, float a, float r)
                {
                    float w = 1f + 0.06f * Mathf.Sin(a * 3f + y * 2f + n) + 0.03f * Mathf.Sin(y * 9f + a + n);
                    float down = s.z - y;
                    return new Vector3(s.x + tiltX * down + Mathf.Sin(a) * r * w, y, s.y + tiltZ * down + Mathf.Cos(a) * r * w);
                }
                int first = at.Count;
                for (int j = 0; j <= rows; j++)
                    for (int i = 0; i <= around; i++)
                    {
                        // Right at the top it is rounded off a little
                        float y = Mathf.Lerp(s.z - 0.012f, bottom, (float)j / rows), a = i * Mathf.PI * 2f / around;
                        at.Add(Spot(y, a, s.w));
                        facing.Add(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
                        color.Add(wood);
                        more.Add(new Vector4(1f, 0f, n * 3.7f, 0f));
                        if (j == rows || i == around) continue;
                        int k = first + j * (around + 1) + i;
                        tris.AddRange(new[] { k, k + 1, k + around + 1, k + 1, k + around + 2, k + around + 1 });
                    }
                int middle = at.Count;
                for (int ring = 0; ring < 2; ring++)
                    for (int i = 0; i <= around; i++)
                    {
                        float a = i * Mathf.PI * 2f / around, r = ring == 0 ? 0f : s.w - 0.006f;
                        at.Add(Spot(s.z, a, r));
                        facing.Add(Vector3.up);
                        color.Add(wood);
                        more.Add(new Vector4(1f, 0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r));
                        if (ring == 1 || i == around) continue;
                        tris.AddRange(new[] { middle + i, middle + around + 1 + i, middle + around + 2 + i });
                    }
            }
            return new Solid { At = at.ToArray(), Facing = facing.ToArray(), Color = color.ToArray(), More = more.ToArray(), Triangles = tris.ToArray() };
        }

        public static Solid Lake()
        {
            const float far = 80f;
            var at = new[] { new Vector3(-far, Rules.Water, -far), new Vector3(-far, Rules.Water, far), new Vector3(far, Rules.Water, far), new Vector3(far, Rules.Water, -far) };
            var c = new Color32(255, 255, 255, Water);
            return new Solid { At = at, Facing = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, Color = new[] { c, c, c, c }, More = new Vector4[4], Triangles = new[] { 0, 1, 2, 0, 2, 3 } };
        }

        /// <summary>One of the masters, as Art/PostHaste/sdf.py has written it.</summary>
        public static Solid Master(byte[] d)
        {
            int n = BitConverter.ToInt32(d, 4), t = BitConverter.ToInt32(d, 8), p = 12;
            var s = new Solid { At = new Vector3[n], Facing = new Vector3[n], Color = new Color32[n], More = new Vector4[n], Bone = new Vector4[n], Much = new Vector4[n], Triangles = new int[t * 3] };
            for (int i = 0; i < n; i++, p += 24)
            {
                s.At[i] = new Vector3(BitConverter.ToInt16(d, p), BitConverter.ToInt16(d, p + 2), BitConverter.ToInt16(d, p + 4)) / 10000f;
                s.Facing[i] = new Vector3((sbyte)d[p + 8], (sbyte)d[p + 9], (sbyte)d[p + 10]).normalized;
                s.More[i] = new Vector4(d[p + 11] / 255f, d[p + 7], 0f, 0f);
                s.Color[i] = new Color32(d[p + 12], d[p + 13], d[p + 14], d[p + 6]);
                s.Bone[i] = new Vector4(d[p + 16], d[p + 17], d[p + 18], d[p + 19]);
                s.Much[i] = new Vector4(d[p + 20] / 255f, d[p + 21] / 255f, d[p + 22] / 255f, d[p + 23] / 255f);
            }
            for (int i = 0; i < s.Triangles.Length; i++, p += 2) s.Triangles[i] = BitConverter.ToUInt16(d, p);
            return s;
        }
    }
}
