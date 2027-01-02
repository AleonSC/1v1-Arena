using Foresight;
using UnityEngine;

namespace Lunar.Sim
{
    /// <summary>What there is to dig up.</summary>
    public enum Kind { Dust, Rock, Soil, Crystal, Cheese, Fuel }

    public readonly struct Stuff
    {
        public readonly string Name;
        public readonly int Points, Kilos;
        public Stuff(string name, int points, int kilos) { Name = name; Points = points; Kilos = kilos; }
    }

    /// <summary>One of the samples.</summary>
    public struct Sample
    {
        public Kind Kind;
        public Vector2 Pos;
        /// <summary>Who has it, or -1: it lies there.</summary>
        public int By;
        /// <summary>Which one of theirs it is: the latest has the highest number.</summary>
        public int Nth;
        /// <summary>It is in their lander, not in the bag any more. A fuel can is empty then.</summary>
        public bool Stowed;
        /// <summary>It isn't where it was at the start.</summary>
        public bool Moved;
    }

    /// <summary>
    /// The moon: a bedsheet over whatever lay about. The same every time, and the same from either side: turned half round it is itself
    /// again. Only the samples and the hoops are somewhere else each time. x is east, y north; heights are extra.
    /// </summary>
    public static class Luna
    {
        /// <summary>By Kind. The lighter it is, the more it is worth for its weight; but then there is less of it to a trip.</summary>
        public static readonly Stuff[] Stuffs =
        {
            new Stuff("Moon dust", 10, 1), new Stuff("Gold rock", 20, 2), new Stuff("Orange soil", 35, 4), new Stuff("Pink crystal", 45, 6), new Stuff("Moon cheese", 60, 5),
            // Worth nothing by itself: it goes into the tank. See Rules.Can
            new Stuff("Fuel can", 0, 6),
        };

        /// <summary>How far out they can go, and how far the sheet reaches.</summary>
        public const float Edge = 38f, Far = 60f;
        /// <summary>Where the rings are.</summary>
        public static readonly Vector2[] Pads = { new Vector2(-16f, -3f), new Vector2(16f, 3f) };
        /// <summary>Which way each lander's ladder is: 0 is east. Towards the middle.</summary>
        public static readonly float[] Fronts = { 0f, 180f };
        /// <summary>Where a flag belongs.</summary>
        public static readonly Vector2 Hill = Vector2.zero;

        /// <summary>Of one half: where, and how wide. The other half has the same.</summary>
        static readonly Vector3[] craters =
        {
            new Vector3(-6f, 12f, 4.6f), new Vector3(-26f, 11f, 5.5f), new Vector3(-31f, -12f, 4.2f), new Vector3(-9f, -17f, 5.2f), new Vector3(-19f, -27f, 6f), new Vector3(3f, 27f, 5.4f),
            new Vector3(-15f, 24f, 3f), new Vector3(-5f, -8.5f, 2.2f), new Vector3(-27f, 0.5f, 1.8f), new Vector3(-1f, 16f, 1.8f), new Vector3(-22f, -13f, 2f), new Vector3(-36f, 3f, 3f), new Vector3(-10f, 33f, 4f), new Vector3(-30f, 26f, 3.6f),
        };

        // ---------------------------------------------------------------- the ground

        /// <summary>One square of the net it is kept in, and how many there are to a side.</summary>
        public const float Cell = 0.5f;
        public const int Side = 241;
        static float[] net;

        static float Noise(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Any(i, j, seed), Any(i + 1, j, seed), u), Mathf.Lerp(Any(i, j + 1, seed), Any(i + 1, j + 1, seed), u), v) - 0.5f;
        }

        static float Any(int x, int y, int seed)
        {
            uint n = unchecked((uint)(x * 374761393 + y * 668265263 + seed * 974711));
            n = unchecked((n ^ n >> 13) * 1274126177u);
            return ((n ^ n >> 16) & 0xffff) / 65535f;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Half of it. The other half is the same, turned round.</summary>
        static float Half(Vector2 p)
        {
            float h = 0.95f * Noise(p.x / 17f + 5.3f, p.y / 17f + 1.7f, 3) + 0.30f * Noise(p.x / 6.1f, p.y / 6.1f, 8) + 0.05f * Noise(p.x / 1.7f, p.y / 1.7f, 11);
            foreach (var c in craters)
            {
                float d = (p - new Vector2(c.x, c.y)).magnitude / c.z;
                if (d > 2.6f) continue;
                h += c.z * (d < 1f ? 0.26f * (d * d - 1f) + 0.085f : 0.085f * Mathf.Exp((1f - d) * 2.6f)) * Mathf.Clamp01((2.6f - d) * 2f);
            }
            return h;
        }

        static float Raw(Vector2 p)
        {
            float h = Half(p) + Half(-p), r = p.magnitude;
            // Flat where they land
            foreach (var pad in Pads) h = Mathf.Lerp(0f, h, Smooth(((p - pad).magnitude - 6f) / 6f));
            // The hill in the middle, and a rim all the way round
            h = Mathf.Lerp(1.5f - 0.06f * r * r, h, Smooth((r - 1.2f) / 5f));
            return h + 2.2f * Smooth((r - Edge) / 14f);
        }

        static void Knit()
        {
            var all = new float[Side * Side];
            for (int j = 0; j < Side; j++) for (int i = 0; i < Side; i++) all[j * Side + i] = Raw(new Vector2(i * Cell - Far, j * Cell - Far));
            net = all;
        }

        /// <summary>How high the ground is there.</summary>
        public static float At(Vector2 p)
        {
            if (net == null) Knit();
            float x = Mathf.Clamp((p.x + Far) / Cell, 0f, Side - 1.001f), y = Mathf.Clamp((p.y + Far) / Cell, 0f, Side - 1.001f);
            int i = (int)x, j = (int)y, n = j * Side + i;
            x -= i; y -= j;
            return (net[n] * (1f - x) + net[n + 1] * x) * (1f - y) + (net[n + Side] * (1f - x) + net[n + Side + 1] * x) * y;
        }

        public static float At(Vector3 p) => At(new Vector2(p.x, p.z));

        /// <summary>Which way is up there. wide: over how much of the ground.</summary>
        public static Vector3 Up(Vector2 p, float wide = 1f)
            => new Vector3(At(p - new Vector2(wide, 0f)) - At(p + new Vector2(wide, 0f)), 2f * wide, At(p - new Vector2(0f, wide)) - At(p + new Vector2(0f, wide))).normalized;

        /// <summary>Not off the sheet.</summary>
        public static Vector2 Inside(Vector2 p) => Vector2.ClampMagnitude(p, Edge);

        // ---------------------------------------------------------------- where things are this time

        /// <summary>Of each kind on one half. The other half gets as many.</summary>
        static readonly int[] Many = { 3, 3, 3, 2, 1, 1 };
        public const int Samples = 26;

        public static void Scatter(Dice dice, Sample[] into, Vector3[] hoops, Vector2[] starts)
        {
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            int n = 0;
            for (int kind = 0; kind < Many.Length; kind++)
                for (int k = 0; k < Many[kind]; k++)
                {
                    var at = Vector2.zero;
                    for (int tries = 0; tries < 200; tries++)
                    {
                        // Cheese lies far out, dust and rocks rather far, heavy things nearer, and fuel where both of them can get at it
                        float r = kind == (int)Kind.Cheese ? Any(30f, 36f) : kind == (int)Kind.Fuel ? Any(9f, 22f) : kind <= (int)Kind.Rock ? Any(14f, 36f) : Any(7f, 28f), a = Any(0f, Mathf.PI * 2f);
                        at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        float least = 9f;
                        for (int i = 0; i < n; i++) least = Mathf.Min(least, (into[i].Pos - at).magnitude);
                        foreach (var pad in Pads) least = Mathf.Min(least, (pad - at).magnitude - 6.5f);
                        if (least > 5.2f - tries * 0.02f) break;
                    }
                    into[n++] = new Sample { Kind = (Kind)kind, Pos = at, By = -1 };
                    into[n++] = new Sample { Kind = (Kind)kind, Pos = -at, By = -1 };
                }
            // The hoops: towards the outside, so that they aren't in each other's way. They come in from the other side
            float turn = Any(110f, 250f) * Mathf.Deg2Rad, from = Any(100f, 260f) * Mathf.Deg2Rad;
            var off = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * Rules.HoopOff;
            var start = new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * Rules.StartOff;
            for (int p = 0; p < 2; p++)
            {
                var hoop = Pads[p] + (p == 0 ? off : -off);
                hoops[p] = new Vector3(hoop.x, Rules.HoopHigh, hoop.y);
                starts[p] = Pads[p] + (p == 0 ? start : -start);
            }
        }
    }
}
