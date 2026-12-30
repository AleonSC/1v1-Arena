using UnityEngine;

namespace Shoulder.Sim
{
    /// <summary>
    /// The truck as something to climb on, shoot at and hide behind. Where somebody is on it takes two numbers: Z along it, and S round it,
    /// in metres from the middle of the roof, to the right. Past the edge of the roof S goes on down the side.
    /// </summary>
    public static class Truck
    {
        public const float Back = -13.6f, Trailer = -1.5f, CabBack = -0.62f, CabFront = 1.6f, Nose = 3.95f;
        public const float Half = 1.3f, High = 4.0f, CabHalf = 1.1f, CabHigh = 3.27f, Deep = 1.18f;
        /// <summary>How far along the truck they can get, and how far down its sides.</summary>
        public const float Tail = -13.1f, Front = 1.35f, Down = 2.1f, CabDown = 1.15f;
        public const float Sill = 2.13f, Lintel = 3.02f, WindowBack = -0.06f, WindowFront = 1.52f;
        /// <summary>The hatch in the roof of the cab.</summary>
        public const float HatchZ = 0.28f, HatchHalf = 0.42f;
        /// <summary>Where the driver's eyes are, and their hips.</summary>
        public static readonly Vector3 Seat = new Vector3(-0.55f, 2.56f, 0.28f), Hips = new Vector3(-0.55f, 1.78f, 0.12f);

        /// <summary>Windows: left, right, windshield, hatch.</summary>
        public const int Left = 0, Right = 1, Shield = 2, Hatch = 3;

        static float Blend(float z) => Mathf.Clamp01((z - Trailer) / (CabBack - Trailer));
        public static float Wide(float z) => Mathf.Lerp(Half, CabHalf + 0.03f, Blend(z));
        public static float Tall(float z) => Mathf.Lerp(High, CabHigh, Blend(z));
        /// <summary>How far round they can go here.</summary>
        public static float Most(float z) => Wide(z) + Mathf.Lerp(Down, CabDown, Blend(z));

        /// <summary>A spot on the outside, and which way is out there.</summary>
        public static Vector3 Spot(float z, float s, out Vector3 way)
        {
            float w = Wide(z), h = Tall(z), over = Mathf.Abs(s) - w, side = Mathf.Sign(s);
            // The edge is a bend of a hand's breadth, so that nobody jumps round it
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.22f, 0.22f, over)) * Mathf.PI * 0.5f;
            way = new Vector3(Mathf.Sin(turn) * side, Mathf.Cos(turn), 0f);
            return over <= 0f ? new Vector3(s, h, z) : new Vector3(side * w, h - over, z);
        }

        /// <summary>Through how much of a box a ray goes: false if it misses.</summary>
        public static bool Box(Vector3 low, Vector3 high, Vector3 from, Vector3 way, out float into, out float out_)
        {
            into = float.NegativeInfinity; out_ = float.PositiveInfinity;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(way[i]) < 1e-6f) { if (from[i] < low[i] || from[i] > high[i]) return false; continue; }
                float a = (low[i] - from[i]) / way[i], b = (high[i] - from[i]) / way[i];
                into = Mathf.Max(into, Mathf.Min(a, b)); out_ = Mathf.Min(out_, Mathf.Max(a, b));
            }
            return into < out_ && out_ > 0f;
        }

        public static readonly Vector3 CabLow = new Vector3(-CabHalf, 1.2f, CabBack), CabTop = new Vector3(CabHalf, 3.2f, CabFront);
        static readonly Vector3[,] solids =
        {
            { new Vector3(-Half, Deep, Back), new Vector3(Half, High, Trailer) },
            { new Vector3(-0.74f, 0.4f, CabFront), new Vector3(0.74f, 2.1f, 3.6f) },
            { new Vector3(-1.2f, 0f, 2.1f), new Vector3(1.2f, 1.05f, Nose) }, // wheels and bumper
            { new Vector3(-1.2f, 0f, -3.8f), new Vector3(1.2f, 1.05f, -1.5f) },
            { new Vector3(-1.2f, 0f, -13.2f), new Vector3(1.2f, 1.05f, -10.8f) },
            { new Vector3(-1.1f, 0.4f, -1.5f), new Vector3(1.1f, 1.2f, 2.1f) },
        };

        /// <summary>How far a ray gets before the truck's metal stops it, apart from the cab.</summary>
        public static float Metal(Vector3 from, Vector3 way, float far)
        {
            for (int i = 0; i < solids.GetLength(0); i++) if (Box(solids[i, 0], solids[i, 1], from, way, out float a, out _) && a > 0f && a < far) far = a;
            return far;
        }

        /// <summary>Which window a spot on the cab's shell is in, or -1.</summary>
        public static int Window(Vector3 p)
        {
            if (p.y > 3.19f) return Mathf.Abs(p.x) < HatchHalf && Mathf.Abs(p.z - HatchZ) < HatchHalf ? Hatch : -1;
            if (p.y < Sill || p.y > Lintel + 0.04f) return -1;
            if (p.z > CabFront - 0.01f) return Mathf.Abs(p.x) < 1.05f ? Shield : -1;
            if (Mathf.Abs(p.x) > CabHalf - 0.01f && p.z > WindowBack && p.z < WindowFront) return p.x < 0f ? Left : Right;
            return -1;
        }
    }
}
