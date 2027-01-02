using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Spy.Sim
{
    /// <summary>A shape made of flat triangles: three corners each, in a row.</summary>
    public sealed class Solid
    {
        public string Name;
        public Vector3[] At, Facing;
        /// <summary>The colour of every triangle, as a place in Isle.Inks.</summary>
        public byte[] Slot;
        /// <summary>The ball it fits into.</summary>
        public Vector3 Middle;
        public float Reach, Height;
    }

    /// <summary>Something on the island that is always there.</summary>
    public struct Prop { public Solid What; public Vector3 At; public float Yaw, Size; }

    /// <summary>Something to find.</summary>
    public sealed class Thing { public string Name; public Solid Shape; }

    /// <summary>Somewhere to hide one. Sides: a bit for each of 24 directions from which it shows, 0 is +z and they go round towards +x.</summary>
    public struct Spot
    {
        public Vector3 At; public uint Sides;
        public int Shown { get { int n = 0; for (uint s = Sides; s != 0; s &= s - 1) n++; return n; } }
    }

    /// <summary>
    /// The island as Art/EyeSpy/build.py made it (Resources/EyeSpy/World.bytes): what stands on it, what there is to find and where to hide it.
    /// That file counts x the other way, as the models do. It is turned round here, or every sign would read backwards.
    /// </summary>
    public sealed class Isle
    {
        public const int Sides = 24;
        public readonly byte[] Inks = new byte[1024]; // yellow, pink, blue and dark for each of 256 colours
        public readonly Prop[] Props;
        public readonly Thing[] Things;
        public readonly Spot[] Spots;

        public Isle(byte[] d)
        {
            if (d == null || d.Length < 1030 || d[0] != 'S' || d[1] != 'P' || d[2] != 'Y' || d[3] != '1') throw new ArgumentException("Not an island. Run Art/EyeSpy/build.py.");
            int o = 4;
            Buffer.BlockCopy(d, o, Inks, 0, 1024); o += 1024;
            int U16() { o += 2; return d[o - 2] | d[o - 1] << 8; }
            float F() { o += 4; return BitConverter.ToSingle(d, o - 4); }

            var solids = new Solid[U16()];
            for (int m = 0; m < solids.Length; m++)
            {
                int n = BitConverter.ToInt32(d, o); o += 4;
                float k = F();
                var s = solids[m] = new Solid { At = new Vector3[n * 3], Facing = new Vector3[n], Slot = new byte[n] };
                Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < 3; j++, o += 6)
                    {
                        // The other way round as well, so that the outside stays the outside
                        var v = new Vector3(-(short)(d[o] | d[o + 1] << 8) * k, (short)(d[o + 2] | d[o + 3] << 8) * k, (short)(d[o + 4] | d[o + 5] << 8) * k);
                        s.At[i * 3 + 2 - j] = v;
                        lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v);
                    }
                    Vector3 a = s.At[i * 3];
                    s.Facing[i] = (Vector3.Cross(s.At[i * 3 + 1] - a, s.At[i * 3 + 2] - a) * 1000f).normalized;
                }
                Buffer.BlockCopy(d, o, s.Slot, 0, n); o += n;
                s.Middle = (lo + hi) * 0.5f; s.Height = hi.y;
                foreach (var v in s.At) s.Reach = Mathf.Max(s.Reach, (v - s.Middle).magnitude);
            }
            Props = new Prop[U16()];
            for (int i = 0; i < Props.Length; i++) { int m = U16(); Props[i] = new Prop { What = solids[m], At = new Vector3(-F(), F(), F()), Yaw = -F(), Size = F() }; }
            Things = new Thing[U16()];
            for (int i = 0; i < Things.Length; i++) { int n = d[o++]; string name = Encoding.UTF8.GetString(d, o, n); o += n; Things[i] = new Thing { Name = name, Shape = solids[U16()] }; Things[i].Shape.Name = name; }
            Spots = new Spot[U16()];
            for (int i = 0; i < Spots.Length; i++)
            {
                var at = new Vector3(-F(), F(), F());
                uint sides = BitConverter.ToUInt32(d, o), round = 0; o += 4;
                for (int s = 0; s < Sides; s++) if ((sides >> s & 1) != 0) round |= 1u << (Sides - s) % Sides;
                Spots[i] = new Spot { At = at, Sides = round };
            }
        }

        /// <summary>Turned so far round, clockwise from above.</summary>
        public static Vector3 Turned(Vector3 v, float sin, float cos) => new Vector3(v.x * cos + v.z * sin, v.y, v.z * cos - v.x * sin);
    }
}
