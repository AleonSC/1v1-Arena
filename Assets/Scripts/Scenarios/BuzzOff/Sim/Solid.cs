using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// How far it is to the nearest thing that stands still, anywhere near the course. Worked out in Blender from the very meshes that
    /// are drawn (Art/BuzzOff/solid.py), so whatever looks solid is, down to the handle of a teapot. Kept in blocks of 8 x 8 x 8 numbers,
    /// and only where something is near.
    /// </summary>
    public sealed class Solid
    {
        public const int Block = 8;
        /// <summary>Further away than this isn't told apart.</summary>
        public const float Far = 0.8f;

        readonly Vector3 from;
        readonly float cell;
        readonly int nx, ny, nz;
        readonly ushort[] blocks; // 0: nothing near; otherwise which block, counted from 1
        readonly byte[] far;

        /// <summary>data: as it is in the file, packed.</summary>
        public Solid(byte[] data)
        {
            using var packed = new DeflateStream(new MemoryStream(data), CompressionMode.Decompress);
            using var r = new BinaryReader(packed);
            from = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            cell = r.ReadSingle();
            nx = r.ReadInt32(); ny = r.ReadInt32(); nz = r.ReadInt32();
            int count = r.ReadInt32();
            blocks = new ushort[nx * ny * nz];
            for (int i = 0; i < blocks.Length; i++) blocks[i] = r.ReadUInt16();
            far = r.ReadBytes(count * Block * Block * Block);
        }

        /// <summary>A house with nothing in it, for tests.</summary>
        public Solid() { cell = 1f; nx = ny = nz = 0; blocks = new ushort[0]; far = new byte[0]; }

        float Corner(int x, int y, int z)
        {
            int bx = x >> 3, by = y >> 3, bz = z >> 3;
            if (x < 0 || y < 0 || z < 0 || bx >= nx || by >= ny || bz >= nz) return Far;
            int b = blocks[(bz * ny + by) * nx + bx];
            return b == 0 ? Far : far[(b - 1 << 9) + ((z & 7) << 6) + ((y & 7) << 3) + (x & 7)] * (Far / 255f);
        }

        /// <summary>How far p is from the nearest thing, no more than Far.</summary>
        public float At(Vector3 p) => At(p, out _);

        /// <summary>And the way out: straight away from it, one long (or nothing at all, where nothing is near).</summary>
        public float At(Vector3 p, out Vector3 away)
        {
            float x = (p.x - from.x) / cell, y = (p.y - from.y) / cell, z = (p.z - from.z) / cell;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z);
            x -= i; y -= j; z -= k;
            float a = Corner(i, j, k), b = Corner(i + 1, j, k), c = Corner(i, j + 1, k), d = Corner(i + 1, j + 1, k),
                e = Corner(i, j, k + 1), f = Corner(i + 1, j, k + 1), g = Corner(i, j + 1, k + 1), h = Corner(i + 1, j + 1, k + 1);
            float ab = a + (b - a) * x, cd = c + (d - c) * x, ef = e + (f - e) * x, gh = g + (h - g) * x;
            float low = ab + (cd - ab) * y, high = ef + (gh - ef) * y;
            float dx = ((b - a) * (1 - y) + (d - c) * y) * (1 - z) + ((f - e) * (1 - y) + (h - g) * y) * z;
            away = new Vector3(dx, (cd - ab) * (1 - z) + (gh - ef) * z, high - low);
            float m = away.magnitude;
            away = m > 1e-5f ? away / m : Vector3.zero;
            return low + (high - low) * z;
        }
    }
}
