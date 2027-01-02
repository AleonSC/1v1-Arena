using UnityEngine;

namespace Cosplay.Sim
{
    /// <summary>Who has to be drawn for a picture taken from the balcony, and how carefully.</summary>
    public sealed class Crowd
    {
        /// <summary>Taller than this in the picture, in pixels: drawn with everything on, with most of it, or with little.</summary>
        const float Near = 300f, Middle = 70f, Small = 24f;

        /// <summary>For each look at each level the first person that's drawn, and for each person the next. -1: none.</summary>
        public readonly int[] First, Next;
        readonly int looks;

        public Crowd(Venue venue) { looks = venue.Looks; First = new int[looks * Venue.Levels]; Next = new int[venue.Spots.Length]; }

        /// <summary>What their coats and legs are dyed: red, green, blue.</summary>
        public static readonly byte[][] Coats =
        {
            C(0x26, 0x26, 0x2c), C(0x3a, 0x3b, 0x44), C(0x1c, 0x1c, 0x22), C(0x3d, 0x46, 0x54), C(0x6d, 0x6f, 0x75), C(0x24, 0x32, 0x4f), C(0x8c, 0x1f, 0x2a), C(0xc2, 0x3a, 0x2e),
            C(0xd7, 0x7f, 0x2a), C(0xe0, 0xb8, 0x3c), C(0x3b, 0x7a, 0x4a), C(0x2d, 0x7f, 0x8a), C(0x3b, 0x62, 0xb8), C(0x6b, 0x3f, 0x9a), C(0xc8, 0x5a, 0x94), C(0xe8, 0xe4, 0xda),
            C(0x9a, 0x9a, 0x9a), C(0x5c, 0x46, 0x32), C(0x35, 0xa5, 0x6a), C(0x3a, 0xa0, 0xd8), C(0xf0, 0x7a, 0xb8), C(0xf0, 0xf0, 0xea), C(0x2b, 0x2f, 0x3a), C(0xe2, 0x3a, 0x3a),
        };
        public static readonly byte[][] Trousers = { C(0x1f, 0x21, 0x2a), C(0x24, 0x30, 0x4a), C(0x34, 0x46, 0x6b), C(0x4c, 0x4c, 0x52), C(0x6a, 0x5a, 0x44), C(0x1a, 0x1a, 0x1e), C(0x8a, 0x82, 0x72), C(0x2b, 0x3a, 0x5c) };
        static byte[] C(byte r, byte g, byte b) => new[] { r, g, b };

        /// <summary>Goes through everybody. tall: degrees from the top of the picture to the bottom, pixels: how many that is.</summary>
        public void Look(Shoot shoot, float yaw, float pitch, float tall, float aspect, float pixels)
        {
            for (int i = 0; i < First.Length; i++) First[i] = -1;
            var people = shoot.People;
            Vector3 eye = shoot.Venue.Eye;
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad), cos = Mathf.Cos(yaw * Mathf.Deg2Rad), tan = Mathf.Tan(tall * 0.5f * Mathf.Deg2Rad), up = Mathf.Cos(pitch * Mathf.Deg2Rad), lean = Mathf.Sin(pitch * Mathf.Deg2Rad);
            for (int i = 0; i < people.Length; i++)
            {
                Vector2 p = people[i].At;
                float flat = p.x * sin + p.y * cos, y = 1.2f - eye.y;
                float z = flat * up + y * lean;
                if (z < 1f) continue;
                float room = z * tan, x = p.x * cos - p.y * sin, h = y * up - flat * lean;
                if (Mathf.Abs(x) > room * aspect + 2f || Mathf.Abs(h) > room + 2f) continue;
                float high = 1.8f / (2f * room) * pixels;
                int k = people[i].Look * Venue.Levels + (high > Near ? 0 : high > Middle ? 1 : high > Small ? 2 : 3);
                Next[i] = First[k]; First[k] = i;
            }
        }

        /// <summary>How much higher they are than when they stand: most with one leg straight below them.</summary>
        public static float Bob(Person p) => 0.03f * p.Going * Mathf.Abs(Mathf.Cos(p.Step));

        /// <summary>What stands for somebody's place in the hall.</summary>
        public static Matrix4x4 Place(Person p, float hop = 0f)
        {
            float a = (p.Yaw + 180f) * Mathf.Deg2Rad, s = Mathf.Sin(a) * p.Size, c = Mathf.Cos(a) * p.Size; // as they were made they look back at the balcony
            var m = Matrix4x4.identity;
            m.m00 = c; m.m02 = s; m.m11 = p.Size; m.m20 = -s; m.m22 = c;
            m.m03 = p.At.x; m.m13 = hop; m.m23 = p.At.y;
            return m;
        }
    }
}
