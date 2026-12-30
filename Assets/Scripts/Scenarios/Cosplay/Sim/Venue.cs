using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>A shape as the graphics card wants it. Kind: 0 as it is, 1 a coat and 2 legs to be dyed, 3 shines, 4 a lamp in the ceiling, 5 hair.</summary>
    public sealed class Mould
    {
        public Vector3[] At, Facing;
        /// <summary>A place in Venue.Colours, what kind of thing it is, and how much light falls on it: on a person, how much of what there is where they stand.</summary>
        public byte[] Colour, Kind, Light;
        public int[] Corners;
    }

    /// <summary>Half of a costume: a head, or a body with a place for one. Levels: from near to far away. Closed: a head no hair comes out of.</summary>
    public sealed class Half { public string Name; public bool Closed; public Mould[] Levels; public Matrix4x4 Neck; }

    /// <summary>A sign, seen from the balcony: four corners from the bottom left, and which part of Signs.png it shows.</summary>
    public struct Sign { public Vector3 A, B, C, D; public Rect Part; public float Glow, Light; }

    /// <summary>Somewhere to stand. Shows: how much of 18 the hall leaves to be seen from the balcony. Lamp: where most of the light comes from there, and how much there is (w, 0 to 1).</summary>
    public struct Spot { public Vector2 At; public byte Shows; public bool Carpet; public Vector4 Lamp; }

    public struct Landmark { public string Name; public Vector2 At; }

    /// <summary>
    /// The convention hall as Art/Cosplay/build.py made it (Resources/Cosplay/World.bytes): only what can be seen from the balcony, who
    /// can be there, and where they can stand. The balcony is at x = z = 0, and the hall is ahead.
    /// </summary>
    public sealed class Venue
    {
        public const int Levels = 4;
        /// <summary>Red, green and blue of 256 colours.</summary>
        public readonly byte[] Colours;
        public readonly Half[] Heads, Bodies;
        /// <summary>Everybody else, by level.</summary>
        public readonly Mould[][] Visitors;
        public readonly Mould Hall;
        public readonly Sign[] Signs;
        public readonly Spot[] Spots;
        public readonly Landmark[] Landmarks;
        public readonly Vector3 Eye;

        /// <summary>One for each head on each body.</summary>
        public int Costumes => Heads.Length * Bodies.Length;
        public int Looks => Costumes + Visitors.Length;
        public string Name(int costume) => Heads[costume / Bodies.Length].Name + " " + Bodies[costume % Bodies.Length].Name;

        readonly ushort[] far;
        readonly int across, up;
        readonly float wide, low, step;

        public Venue(byte[] packed)
        {
            byte[] d;
            using (var from = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress))
            using (var to = new MemoryStream(packed.Length * 3)) { from.CopyTo(to); d = to.ToArray(); }
            if (d.Length < 800 || d[0] != 'C' || d[1] != 'O' || d[2] != 'N' || d[3] != '3') throw new ArgumentException("Not a convention. Run Art/Cosplay/build.py.");
            int o = 4;
            int U16() { o += 2; return d[o - 2] | d[o - 1] << 8; }
            int I32() { o += 4; return BitConverter.ToInt32(d, o - 4); }
            float F() { o += 4; return BitConverter.ToSingle(d, o - 4); }
            string Text() { int n = d[o++]; o += n; return Encoding.UTF8.GetString(d, o - n, n); }
            byte[] Bytes(int n) { var b = new byte[n]; Buffer.BlockCopy(d, o, b, 0, n); o += n; return b; }
            Vector4 Lamp() { o += 4; return new Vector4((sbyte)d[o - 3] / 127f, (sbyte)d[o - 2] / 127f, (sbyte)d[o - 1] / 127f, d[o - 4] / 255f); }
            Vector3 V() => new Vector3(F(), F(), F());

            Mould Read()
            {
                int n = I32(), corners = I32();
                float k = F();
                var s = new Mould { At = new Vector3[n], Facing = new Vector3[n], Corners = new int[corners] };
                for (int i = 0; i < n; i++, o += 6) s.At[i] = new Vector3((short)(d[o] | d[o + 1] << 8) * k, (short)(d[o + 2] | d[o + 3] << 8) * k, (short)(d[o + 4] | d[o + 5] << 8) * k);
                for (int i = 0; i < n; i++, o += 3) s.Facing[i] = new Vector3((sbyte)d[o], (sbyte)d[o + 1], (sbyte)d[o + 2]) / 127f;
                s.Colour = Bytes(n); s.Kind = Bytes(n); s.Light = Bytes(n);
                if (n < 65536) for (int i = 0; i < corners; i++) s.Corners[i] = U16();
                else for (int i = 0; i < corners; i++) s.Corners[i] = I32();
                return s;
            }
            Mould[] Person() { var l = new Mould[Levels]; for (int i = 0; i < Levels; i++) l[i] = Read(); return l; }

            Colours = Bytes(768);
            Heads = new Half[d[o++]];
            for (int i = 0; i < Heads.Length; i++) Heads[i] = new Half { Name = Text(), Closed = d[o++] != 0, Levels = Person(), Neck = Matrix4x4.identity };
            Bodies = new Half[d[o++]];
            for (int i = 0; i < Bodies.Length; i++)
            {
                var b = Bodies[i] = new Half { Name = Text(), Levels = Person() };
                var m = Matrix4x4.identity;
                m.m00 = F(); m.m01 = F(); m.m02 = F(); m.m03 = F(); m.m10 = F(); m.m11 = F(); m.m12 = F(); m.m13 = F(); m.m20 = F(); m.m21 = F(); m.m22 = F(); m.m23 = F();
                b.Neck = m;
            }
            Visitors = new Mould[U16()][];
            for (int i = 0; i < Visitors.Length; i++) Visitors[i] = Person();
            Hall = Read();
            Signs = new Sign[U16()];
            for (int i = 0; i < Signs.Length; i++) Signs[i] = new Sign { A = V(), B = V(), C = V(), D = V(), Part = new Rect(F(), F(), F(), F()), Glow = F(), Light = F() };
            Spots = new Spot[U16()];
            for (int i = 0; i < Spots.Length; i++) Spots[i] = new Spot { At = new Vector2(F(), F()), Shows = d[o++], Carpet = d[o++] != 0, Lamp = Lamp() };
            Landmarks = new Landmark[d[o++]];
            for (int i = 0; i < Landmarks.Length; i++) Landmarks[i] = new Landmark { Name = Text(), At = new Vector2(F(), F()) };
            across = U16(); up = U16(); wide = F(); low = F(); step = F(); Eye = new Vector3(0f, F(), 0f);
            far = new ushort[across * up];
            Buffer.BlockCopy(d, o, far, 0, far.Length * 2);
        }

        /// <summary>How far one can see that way from the balcony before the hall is in the way: not the people.</summary>
        public float Far(Vector3 way)
        {
            way = way.normalized;
            int x = (int)((Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + wide) / step), y = (int)((Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) * Mathf.Rad2Deg - low) / step);
            return x < 0 || y < 0 || x >= across || y >= up ? 1000f : far[y * across + x] * 0.01f;
        }

        /// <summary>The place with a name that's nearest.</summary>
        public string Near(Vector2 at)
        {
            string name = "";
            float best = float.MaxValue;
            foreach (var l in Landmarks) { float d = (l.At - at).sqrMagnitude; if (d < best) { best = d; name = l.Name; } }
            return name;
        }
    }
}
