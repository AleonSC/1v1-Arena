using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace Belt.Sim
{
    /// <summary>One of the people who can stand at a belt, as Art/MixedSignals/people.py writes them: corners that hang on up to four bones each.</summary>
    public sealed class Person
    {
        /// <summary>Where each bone is when nothing is turned, in the order of Worker.cs.</summary>
        public Vector3[] Rest;
        public Vector3[] At, Way;
        public Vector2[] Uv;
        public Vector4[] Bones, Much;
        /// <summary>How much of each corner is hand: that's where the gloves go.</summary>
        public float[] Glove;
        public int[] Body, Head;

        /// <summary>Everybody in Resources/MixedSignals/People.bytes.</summary>
        public static Person[] Read(byte[] file)
        {
            using (var plain = new MemoryStream())
            {
                using (var packed = new GZipStream(new MemoryStream(file), CompressionMode.Decompress)) packed.CopyTo(plain);
                plain.Position = 0;
                var r = new BinaryReader(plain);
                var all = new Person[r.ReadInt32()];
                int bones = r.ReadInt32();
                if (bones != Worker.Bones) throw new InvalidDataException("MixedSignals/People has " + bones + " bones, not " + Worker.Bones);
                for (int i = 0; i < all.Length; i++) all[i] = One(r, bones);
                return all;
            }
        }

        static Vector3 V3(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        static Person One(BinaryReader r, int bones)
        {
            var p = new Person { Rest = new Vector3[bones] };
            for (int i = 0; i < bones; i++) p.Rest[i] = V3(r);
            int n = r.ReadInt32();
            p.Body = new int[r.ReadInt32()]; p.Head = new int[r.ReadInt32()];
            p.At = new Vector3[n]; p.Way = new Vector3[n]; p.Uv = new Vector2[n]; p.Bones = new Vector4[n]; p.Much = new Vector4[n]; p.Glove = new float[n];
            for (int i = 0; i < n; i++) p.At[i] = V3(r);
            for (int i = 0; i < n; i++) p.Way[i] = V3(r);
            for (int i = 0; i < n; i++) p.Uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n; i++) p.Bones[i] = new Vector4(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
            for (int i = 0; i < n; i++) p.Much[i] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < n; i++) p.Glove[i] = r.ReadSingle();
            for (int i = 0; i < p.Body.Length; i++) p.Body[i] = r.ReadInt32();
            for (int i = 0; i < p.Head.Length; i++) p.Head[i] = r.ReadInt32();
            return p;
        }

        /// <summary>Which two of so many meet this time: never the same one twice.</summary>
        public static int Pick(int seed, int player, int many)
        {
            int a = (int)((uint)seed * 2654435761u >> 8) % many, b = (a + 1 + (int)((uint)seed * 3266489917u >> 8) % (many - 1)) % many;
            return player == 0 ? a : b;
        }

        /// <summary>Three rows for each bone, for the shader: where a corner that hangs on it goes, on its own station.</summary>
        public static void Rows(Worker w, Vector3[] rest, Vector4[] rows)
        {
            for (int i = 0; i < Worker.Bones; i++)
            {
                var q = w.Turn[i];
                Vector3 x = q * Vector3.right, y = q * Vector3.up, z = q * Vector3.forward, at = w.At[i] - q * rest[i];
                rows[i * 3] = new Vector4(x.x, y.x, z.x, at.x); rows[i * 3 + 1] = new Vector4(x.y, y.y, z.y, at.y); rows[i * 3 + 2] = new Vector4(x.z, y.z, z.z, at.z);
            }
        }
    }
}
