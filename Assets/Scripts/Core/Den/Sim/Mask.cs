using System.Collections.Generic;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// A head to wear over their own. While it's on, nothing of theirs is drawn from the neck up: see DenKid.Dress. This is how much
    /// room it takes up, roughly, in the head's own space, so that hands stay out of it: see Stance.Mask.cs. The models are in Art/Den/masks.py.
    /// </summary>
    public sealed class Mask
    {
        enum Sort { Egg, Rod, Box, Drum }

        /// <summary>An egg: its middle and its half axes. A rod: both ends, and how thick it is there. A box or a drum: its middle, half its size, and how round its edges are.</summary>
        readonly struct Part
        {
            public readonly Sort Sort;
            public readonly Vector3 A, B;
            public readonly float R, S;
            public Part(Sort sort, Vector3 a, Vector3 b, float r = 0f, float s = 0f) { Sort = sort; A = a; B = b; R = r; S = s; }
        }

        /// <summary>What it's called in the wardrobe's models.</summary>
        public readonly string Model;
        /// <summary>How far up it has its mouth and its nose, or where you'd expect them.</summary>
        public readonly float Mouth, Nose;
        /// <summary>No spot of it is further than this from Middle.</summary>
        public readonly float Far;
        /// <summary>How high it is in the middle, and with whatever stands up on it. And how far it sticks out to the side and ahead.</summary>
        public readonly float Top, Tip, Side, Ahead;
        readonly Part[] parts;
        readonly Vector3 snout; // it goes from Middle to here, inside

        public static readonly Vector3 Middle = new Vector3(0f, 0.19f, 0f);
        /// <summary>How far ahead their own face is, and how wide and how high their own head.</summary>
        public const float Face = 0.145f, Wide = 0.158f, High = 0.348f;

        Mask(string model, float mouth, float nose, params Part[] parts)
        {
            Model = "Mask" + model; Mouth = mouth; Nose = nose; this.parts = parts;
            foreach (var p in parts) Tip = Mathf.Max(Tip, p.Sort == Sort.Rod ? Mathf.Max(p.A.y + p.R, p.B.y + p.S) : p.A.y + p.B.y);
            foreach (var p in parts)
                foreach (Vector3 c in new[] { p.A, p.Sort == Sort.Rod ? p.B : p.A })
                    Far = Mathf.Max(Far, (c - Middle).magnitude + (p.Sort == Sort.Rod ? Mathf.Max(p.R, p.S) : p.Sort == Sort.Egg ? Mathf.Max(p.B.x, Mathf.Max(p.B.y, p.B.z)) : p.B.magnitude));
            Top = Out(Middle, Vector3.up) + Middle.y;
            for (float y = 0.05f; y < Top; y += 0.01f)
            {
                Side = Mathf.Max(Side, Out(V(0f, y, 0f), Vector3.right));
                float ahead = Out(V(0f, y, 0f), Vector3.forward);
                if (ahead > Ahead) { Ahead = ahead; snout = V(0f, y, Mathf.Max(0.02f, ahead - 0.11f)); }
            }
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Part Egg(float x, float y, float z, float rx, float ry, float rz) => new Part(Sort.Egg, V(x, y, z), V(rx, ry, rz));
        static Part Rod(Vector3 a, Vector3 b, float r, float s) => new Part(Sort.Rod, a, b, r, s);
        static Part Box(float x, float y, float z, float w, float h, float d, float round) => new Part(Sort.Box, V(x, y, z), V(w, h, d), round);
        static Part Drum(float y, float wide, float high, float round) => new Part(Sort.Drum, V(0f, y, 0f), V(wide, high, wide), round);

        // Left and right are alike: what's on the side is there once, on the right. y is up, z ahead.
        static readonly Mask[] all =
        {
            new Mask("Pumpkin", 0.110f, 0.180f, Egg(0f, 0.190f, 0f, 0.194f, 0.160f, 0.184f), Rod(V(0f, 0.330f, 0f), V(0.034f, 0.388f, 0.010f), 0.026f, 0.020f)),
            new Mask("Horse", 0.100f, 0.150f, Egg(0f, 0.215f, -0.012f, 0.114f, 0.132f, 0.127f), Rod(V(0f, 0.225f, 0.040f), V(0f, 0.150f, 0.215f), 0.096f, 0.062f), Egg(0f, 0.142f, 0.232f, 0.068f, 0.052f, 0.054f),
                Rod(V(0f, 0.130f, 0.040f), V(0f, 0.060f, 0.186f), 0.068f, 0.040f), Egg(0f, 0.252f, 0.068f, 0.124f, 0.032f, 0.036f), Rod(V(0.066f, 0.330f, -0.010f), V(0.082f, 0.415f, -0.010f), 0.028f, 0.018f),
                Egg(0f, 0.225f, -0.050f, 0.046f, 0.142f, 0.140f), Rod(V(0f, 0.240f, -0.135f), V(0f, 0.080f, -0.145f), 0.052f, 0.045f)),
            new Mask("Shark", 0.100f, 0.226f, Egg(0f, 0.185f, -0.020f, 0.166f, 0.158f, 0.168f), Egg(0f, 0.226f, 0.095f, 0.130f, 0.080f, 0.202f), Egg(0f, 0.080f, 0.075f, 0.124f, 0.056f, 0.114f),
                Egg(0f, 0.375f, -0.076f, 0.020f, 0.070f, 0.064f), Egg(0.175f, 0.145f, -0.065f, 0.050f, 0.030f, 0.045f)),
            new Mask("Bag", 0.115f, 0.190f, Box(0f, 0.215f, 0f, 0.158f, 0.181f, 0.130f, 0.006f)),
            new Mask("Telly", 0.158f, 0.200f, Box(0f, 0.202f, -0.002f, 0.187f, 0.151f, 0.126f, 0.018f), Box(0f, 0.205f, -0.130f, 0.136f, 0.108f, 0.031f, 0.020f), Box(0f, 0.206f, 0.100f, 0.160f, 0.110f, 0.050f, 0.030f),
                Egg(0f, 0.355f, -0.010f, 0.036f, 0.022f, 0.036f), Rod(V(0.008f, 0.362f, -0.010f), V(0.119f, 0.494f, -0.012f), 0.007f, 0.010f)),
            new Mask("Gorilla", 0.098f, 0.163f, Egg(0f, 0.205f, -0.020f, 0.168f, 0.170f, 0.160f), Egg(0f, 0.310f, -0.045f, 0.084f, 0.086f, 0.104f), Rod(V(0f, 0.232f, 0.108f), V(0.070f, 0.232f, 0.108f), 0.037f, 0.036f),
                Egg(0f, 0.118f, 0.118f, 0.110f, 0.080f, 0.090f), Egg(0f, 0.168f, 0.110f, 0.102f, 0.050f, 0.084f), Egg(0f, 0.163f, 0.172f, 0.048f, 0.024f, 0.028f), Egg(0.162f, 0.195f, -0.010f, 0.022f, 0.038f, 0.032f)),
            new Mask("Frog", 0.128f, 0.190f, Egg(0f, 0.165f, 0.012f, 0.189f, 0.127f, 0.171f), Egg(0f, 0.100f, -0.020f, 0.134f, 0.088f, 0.124f), Egg(0.093f, 0.271f, 0.058f, 0.062f, 0.058f, 0.062f), Egg(0f, 0.255f, 0f, 0.120f, 0.052f, 0.110f)),
            new Mask("Duck", 0.134f, 0.172f, Egg(0f, 0.190f, -0.004f, 0.168f, 0.163f, 0.162f), Egg(0f, 0.095f, -0.010f, 0.124f, 0.079f, 0.118f), Egg(0f, 0.146f, 0.150f, 0.078f, 0.036f, 0.100f), Egg(0f, 0.114f, 0.140f, 0.060f, 0.022f, 0.078f),
                Egg(0f, 0.355f, -0.052f, 0.025f, 0.034f, 0.038f)),
            new Mask("Luchador", 0.091f, 0.146f, Egg(0f, 0.188f, -0.004f, 0.165f, 0.167f, 0.155f), Egg(0f, 0.112f, 0.014f, 0.141f, 0.099f, 0.131f), Egg(0f, 0.146f, 0.146f, 0.026f, 0.021f, 0.024f), Rod(V(0f, 0.080f, -0.128f), V(0f, 0.290f, -0.128f), 0.030f, 0.030f)),
            new Mask("Disco", 0.150f, 0.190f, Egg(0f, 0.196f, 0f, 0.175f, 0.175f, 0.175f), Egg(0f, 0.375f, 0f, 0.032f, 0.045f, 0.032f), Egg(0f, 0.218f, 0.040f, 0.160f, 0.042f, 0.146f)),
            new Mask("Alien", 0.093f, 0.136f, Egg(0f, 0.248f, -0.020f, 0.178f, 0.144f, 0.172f), Egg(0f, 0.170f, 0.025f, 0.138f, 0.116f, 0.124f), Egg(0f, 0.110f, 0.010f, 0.106f, 0.080f, 0.108f), Egg(0f, 0.068f, 0.112f, 0.036f, 0.027f, 0.028f), Egg(0.065f, 0.196f, 0.110f, 0.050f, 0.050f, 0.050f)),
            new Mask("Burger", 0.150f, 0.210f, Drum(0.110f, 0.200f, 0.092f, 0.024f), Drum(0.180f, 0.212f, 0.020f, 0.012f), Egg(0f, 0.196f, 0f, 0.188f, 0.162f, 0.188f), Egg(0.056f, 0.262f, 0.142f, 0.038f, 0.038f, 0.038f)),
        };

        public static IReadOnlyList<Mask> All => all;

        /// <summary>The one with this model, or null if that's a hat like any other.</summary>
        public static Mask Of(string model) => model != null && model.StartsWith("Mask", System.StringComparison.Ordinal) ? System.Array.Find(all, m => m.Model == model) : null;

        /// <summary>How far a spot is from it, below 0 inside.</summary>
        public float Off(Vector3 p)
        {
            float best = float.MaxValue;
            p.x = Mathf.Abs(p.x);
            foreach (var s in parts) best = Mathf.Min(best, Off(s, p));
            return best;
        }

        static float Off(in Part s, Vector3 p)
        {
            Vector3 q = p - s.A;
            switch (s.Sort)
            {
                case Sort.Egg:
                {
                    var one = V(q.x / s.B.x, q.y / s.B.y, q.z / s.B.z);
                    float k = one.magnitude, slope = V(one.x / s.B.x, one.y / s.B.y, one.z / s.B.z).magnitude;
                    return slope < 1e-4f ? -Mathf.Min(s.B.x, Mathf.Min(s.B.y, s.B.z)) : k * (k - 1f) / slope;
                }
                case Sort.Rod:
                {
                    Vector3 way = s.B - s.A;
                    float t = Mathf.Clamp01(Vector3.Dot(q, way) / way.sqrMagnitude);
                    return (q - way * t).magnitude - Mathf.Lerp(s.R, s.S, t);
                }
                case Sort.Box: return Edge(Mathf.Abs(q.x) - s.B.x + s.R, Mathf.Abs(q.y) - s.B.y + s.R, Mathf.Abs(q.z) - s.B.z + s.R) - s.R;
                default: return Edge(Mathf.Sqrt(q.x * q.x + q.z * q.z) - s.B.x + s.R, Mathf.Abs(q.y) - s.B.y + s.R, -1f) - s.R;
            }
        }

        static float Edge(float x, float y, float z) => V(Mathf.Max(x, 0f), Mathf.Max(y, 0f), Mathf.Max(z, 0f)).magnitude + Mathf.Min(0f, Mathf.Max(x, Mathf.Max(y, z)));

        /// <summary>The spot of its middle that's next to this one: straight away from there is a way out, and one that doesn't change all of a sudden.</summary>
        public Vector3 Core(Vector3 p)
        {
            Vector3 way = snout - Middle;
            return Middle + way * Mathf.Clamp01(Vector3.Dot(p - Middle, way) / way.sqrMagnitude);
        }

        /// <summary>
        /// Something with a band round the head and another one over it, from side to side, made for a head of their own: how much larger it has to be to go round this,
        /// and how much further ahead. From the middle of the band. band: its height. half: how wide, high and deep it is from there.
        /// </summary>
        public void Strap(float band, Vector3 half, out Vector3 larger, out float ahead)
        {
            const float Loose = 0.016f, Below = 0.05f, Above = 0.035f;
            // Round it: an egg that everything at about that height fits in.
            float front = 0f, back = 0f, side = 0f, round = 1f;
            var all = new List<Vector2>();
            for (float y = band - Below; y <= band + Above; y += 0.005f)
                for (int a = 0; a <= 180; a += 5)
                {
                    float r = a * Mathf.Deg2Rad;
                    var way = V(Mathf.Sin(r), 0f, Mathf.Cos(r));
                    Vector3 p = way * Out(V(0f, y, 0f), way);
                    all.Add(new Vector2(p.x, p.z));
                    front = Mathf.Max(front, p.z); back = Mathf.Min(back, p.z); side = Mathf.Max(side, p.x);
                }
            ahead = (front + back) * 0.5f;
            float deep = (front - back) * 0.5f;
            foreach (var p in all) round = Mathf.Max(round, new Vector2(p.x / side, (p.y - ahead) / deep).magnitude);
            larger = V(Mathf.Max(1f, (side * round + Loose) / half.x), 1f, Mathf.Max(1f, (deep * round + Loose) / half.z));
            // And over it, as wide as that.
            float wide = half.x * larger.x;
            for (int a = 0; a < 90; a += 3)
                for (float z = ahead - 0.04f; z < ahead + 0.02f; z += 0.01f)
                {
                    var way = V(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad), 0f);
                    Vector3 p = way * (Out(V(0f, band, z), way) + Loose);
                    larger.y = Mathf.Max(larger.y, p.y / (half.y * Mathf.Sqrt(Mathf.Max(0.05f, 1f - p.x * p.x / (wide * wide)))));
                }
        }

        /// <summary>From a spot, how far away the last of it is in a direction. 0 if there's none.</summary>
        public float Out(Vector3 from, Vector3 way)
        {
            float t = Far * 2f; // from outside, back to it
            for (int i = 0; i < 48 && t > 0f; i++)
            {
                float d = Off(from + way * t);
                if (d < 0.0005f) return t;
                t -= Mathf.Max(d * 0.8f, 0.0004f);
            }
            return 0f;
        }
    }
}
