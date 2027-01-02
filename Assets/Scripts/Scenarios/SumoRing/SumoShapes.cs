using System;
using UnityEngine;

namespace Sumo
{
    /// <summary>
    /// Corners and triangles, as SumoSolid.shader wants them. In the colour's alpha is what it's made of; More: how open a spot is, which
    /// of the two faces it belongs to, and two numbers that depend on what it is (see Art/SumoRing).
    /// </summary>
    public sealed class Solid
    {
        public Vector3[] At, Facing;
        public Color32[] Color;
        public Vector4[] More, Bone, Much;
        public int[] Triangles;
    }

    /// <summary>What there is to see, from the files that Art/SumoRing has written.</summary>
    public static class SumoShapes
    {
        public static Solid Read(byte[] d)
        {
            int n = BitConverter.ToInt32(d, 4), t = BitConverter.ToInt32(d, 8), p = 16;
            float step = 1f / BitConverter.ToSingle(d, 12);
            var s = new Solid { At = new Vector3[n], Facing = new Vector3[n], Color = new Color32[n], More = new Vector4[n], Bone = new Vector4[n], Much = new Vector4[n], Triangles = new int[t * 3] };
            for (int i = 0; i < n; i++, p += 28)
            {
                s.At[i] = new Vector3(BitConverter.ToInt16(d, p), BitConverter.ToInt16(d, p + 2), BitConverter.ToInt16(d, p + 4)) * step;
                s.Facing[i] = new Vector3((sbyte)d[p + 8], (sbyte)d[p + 9], (sbyte)d[p + 10]).normalized;
                s.More[i] = new Vector4(d[p + 11] / 255f, d[p + 7], BitConverter.ToInt16(d, p + 24) / 1000f, BitConverter.ToInt16(d, p + 26) / 1000f);
                s.Color[i] = new Color32(d[p + 12], d[p + 13], d[p + 14], d[p + 6]);
                s.Bone[i] = new Vector4(d[p + 16], d[p + 17], d[p + 18], d[p + 19]);
                s.Much[i] = new Vector4(d[p + 20] / 255f, d[p + 21] / 255f, d[p + 22] / 255f, d[p + 23] / 255f);
            }
            for (int i = 0; i < s.Triangles.Length; i++, p += 2) s.Triangles[i] = BitConverter.ToUInt16(d, p);
            return s;
        }
    }
}
