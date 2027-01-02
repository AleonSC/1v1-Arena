using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wheels.Sim
{
    /// <summary>What a slope looks like from the side: rounder towards the top, until it's so steep.</summary>
    public readonly struct Curve
    {
        public readonly float High, Round, Long;
        public Curve(float high, float steep) { High = high; Round = high / (1f - Mathf.Cos(steep * Mathf.Deg2Rad)); Long = Round * Mathf.Sin(steep * Mathf.Deg2Rad); }
        public float At(float s) => s <= 0f ? 0f : s >= Long ? High : Round - Mathf.Sqrt(Mathf.Max(0f, Round * Round - s * s));
    }

    /// <summary>Something to grind along.</summary>
    public sealed class Rail
    {
        public readonly string Name;
        public readonly Vector3[] Points;
        public readonly float Long;
        /// <summary>The board lies along it, not across.</summary>
        public bool Along;
        public int Spot;

        public Rail(string name, params Vector3[] points)
        {
            Name = name; Points = points;
            for (int i = 1; i < points.Length; i++) Long += (points[i] - points[i - 1]).magnitude;
        }

        public Vector3 At(float s, out Vector3 way)
        {
            for (int i = 1; ; i++)
            {
                Vector3 d = Points[i] - Points[i - 1];
                float l = d.magnitude;
                if (s <= l || i == Points.Length - 1) { way = d / l; return Points[i - 1] + way * Mathf.Clamp(s, 0f, l); }
                s -= l;
            }
        }

        /// <summary>How far along it is the closest to a place, seen from above, and how far that is.</summary>
        public float Closest(Vector3 q, out float apart)
        {
            float best = 1e9f, at = 0f, before = 0f;
            for (int i = 1; i < Points.Length; i++)
            {
                Vector3 a = Points[i - 1], d = Points[i] - a;
                float t = Mathf.Clamp01(((q.x - a.x) * d.x + (q.z - a.z) * d.z) / Mathf.Max(1e-5f, d.x * d.x + d.z * d.z)), x = a.x + d.x * t - q.x, z = a.z + d.z * t - q.z, far = x * x + z * z, l = d.magnitude;
                if (far < best) { best = far; at = before + l * t; }
                before += l;
            }
            apart = Mathf.Sqrt(best);
            return at;
        }
    }

    /// <summary>Something that lies on a top: how much higher it makes it there.</summary>
    public sealed class Thing
    {
        public string Name;
        public Func<float, float, float> High;
        public int Spot;
    }

    /// <summary>The top of a thing to ride on.</summary>
    public sealed class Top
    {
        /// <summary>What it's called, and what its files are called.</summary>
        public string Name, Id;
        public float X0, X1, Z0, Z1, Y;
        /// <summary>For one that slopes. Otherwise it's Y high everywhere.</summary>
        public Func<float, float, float> Slope;
        public Thing[] On = new Thing[0];
        /// <summary>Where to start again, and which way. Not all of them have one.</summary>
        public bool Starts;
        public float BackX, BackZ, BackYaw;
        public int Spot, Number;

        public bool Has(float x, float z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
        public float Base(float x, float z) => Slope != null ? Slope(x, z) : Y;
        public float High(float x, float z) { float h = 0f; foreach (var t in On) h = Mathf.Max(h, t.High(x, z)); return Base(x, z) + h; }

        /// <summary>Which way is up, right to its very edge.</summary>
        public Vector3 Normal(float x, float z)
        {
            const float e = 0.05f;
            float a = Mathf.Clamp(x, X0 + e, X1 - e), b = Mathf.Clamp(z, Z0 + e, Z1 - e);
            return new Vector3(High(a - e, b) - High(a + e, b), 2f * e, High(a, b - e) - High(a, b + e)).normalized;
        }
    }

    /// <summary>
    /// The course: from the top of a bookcase over the furniture of a bedroom down to the rug. Tops of things with gaps in between, and
    /// rails. What it all looks like comes from Art/SmallWheels, which reads the same numbers in Art/SmallWheels/source/sim.js: change both.
    /// </summary>
    public static class Park
    {
        public const float FinishX = 22f;
        public static readonly Curve Kicker = new Curve(1.15f, 36f), Roll = new Curve(0.9f, 34f), Pillow = new Curve(2.1f, 46f), Dough = new Curve(1.9f, 52f), Towel = new Curve(1f, 46f), Pizza = new Curve(1.4f, 38f);
        static readonly Vector2[] towel = Line(25, i => new Vector2(-19.5f + 0.5f * Mathf.Sin(i / 24f * 2f * Mathf.PI), 2f + i * 0.5f));

        public static readonly Top[] Tops =
        {
            new Top { Id = "case", Name = "bookcase", X0 = -52f, X1 = -42f, Z0 = -38f, Z1 = -8f, Y = 24f, On = new[] { On("comic", Hump(-47f, -28f, 0.5f, 2.4f, true)), On("dictionary", Kick(-47f, -8f, 0f, 1f, 3f, Kicker)) }, Starts = true, BackX = -47f, BackZ = -35f, BackYaw = 0f },
            new Top { Id = "book1", Name = "books", X0 = -51f, X1 = -43f, Z0 = -3f, Z1 = 4f, Y = 22f, Starts = true, BackX = -47f, BackZ = -2f, BackYaw = 0f },
            new Top { Id = "book2", Name = "books", X0 = -51f, X1 = -43f, Z0 = 4f, Z1 = 10f, Y = 20.4f },
            new Top { Id = "book3", Name = "books", X0 = -51f, X1 = -43f, Z0 = 10f, Z1 = 16f, Y = 18.8f },
            new Top { Id = "dresser", Name = "dresser", X0 = -54f, X1 = -34f, Z0 = 19f, Z1 = 40f, Y = 16f, Starts = true, BackX = -46f, BackZ = 20.5f, BackYaw = 15f },
            new Top { Id = "ruler", Name = "ruler", X0 = -34f, X1 = -20f, Z0 = 28f, Z1 = 31.6f, Slope = (x, z) => Mathf.Lerp(16f, 13.4f, (x + 34f) / 14f) },
            new Top { Id = "shelf", Name = "shelf", X0 = -20f, X1 = 6f, Z0 = 25f, Z1 = 38f, Y = 13.2f, On = new[] { On("comic", Hump(-10f, 31f, 0.5f, 3f, false)), On("big atlas", Kick(6f, 31f, 1f, 0f, 3.4f, Kicker)) }, Starts = true, BackX = -18.5f, BackZ = 30f, BackYaw = 90f },
            new Top { Id = "bed", Name = "bed", X0 = 10f, X1 = 54f, Z0 = 16f, Z1 = 41f, Y = 8f, On = new[] { On("pillow", (x, z) => Pillow.At(1.4f + Pillow.Long - Mathf.Pow(Five(x - 35f) + Five(z - 30f), 0.2f))) }, Starts = true, BackX = 13f, BackZ = 30f, BackYaw = 90f },
            new Top { Id = "board", Name = "skateboard", X0 = 43f, X1 = 48f, Z0 = 8f, Z1 = 16f, Slope = (x, z) => Mathf.Lerp(7f, 8f, (z - 8f) / 8f) },
            new Top { Id = "desk", Name = "desk", X0 = 33f, X1 = 54f, Z0 = -40f, Z1 = 8f, Y = 7f, On = new[] { On("donut", (x, z) => Dough.At(0.35f + Dough.Long - Mathf.Abs(Mathf.Sqrt((x - 43.5f) * (x - 43.5f) + (z + 5f) * (z + 5f)) - 5.1f))), On("laptop", Kick(33f, -31f, -1f, 0f, 4.4f, Kicker)) }, Starts = true, BackX = 45.5f, BackZ = 7f, BackYaw = 185f },
            new Top { Id = "cereal", Name = "cereal box", X0 = 8f, X1 = 27f, Z0 = -37f, Z1 = -25f, Y = 5.5f, Starts = true, BackX = 25.5f, BackZ = -31f, BackYaw = 270f },
            new Top { Id = "track", Name = "toy track", X0 = -20f, X1 = 6f, Z0 = -33.2f, Z1 = -28.8f, Slope = (x, z) => 4.75f + (x - 6f) * 0.035f + 0.5f * Mathf.Cos((x - 6f) / 8.67f * 2f * Mathf.PI) },
            new Top { Id = "shoebox", Name = "shoebox", X0 = -38f, X1 = -23f, Z0 = -40f, Z1 = -15f, Y = 3.6f, On = new[] { On("game case", Kick(-30.5f, -15f, 0f, 1f, 3.4f, Kicker)) }, Starts = true, BackX = -24.5f, BackZ = -31f, BackYaw = 270f },
            new Top { Id = "airbed", Name = "air bed", X0 = -38f, X1 = -14f, Z0 = -11f, Z1 = 18f, Y = 2f, On = new[] { On("towel", (x, z) => x < -24f || z > 18f ? 0f : Towel.At(0.35f + Towel.Long - ToTowel(x, z))) }, Starts = true, BackX = -30.5f, BackZ = -9.5f, BackYaw = 0f },
            new Top { Id = "atlas", Name = "atlas", X0 = -14f, X1 = -4f, Z0 = 3.5f, Z1 = 13.5f, Slope = (x, z) => Mathf.Lerp(2f, 0.4f, (x + 14f) / 10f) },
            new Top { Id = "rug", Name = "rug", X0 = -4f, X1 = 31f, Z0 = -14f, Z1 = 14f, Y = 0.4f, On = new[] { On("pizza box", Kick(8f, 8.5f, 1f, 0f, 4f, Pizza)) }, Starts = true, BackX = -3f, BackZ = 8.5f, BackYaw = 90f },
        };
        public static readonly Top Rug = Tops[Tops.Length - 1];
        public const int Case = 0;

        public static readonly Rail[] Rails =
        {
            new Rail("broom", new Vector3(-38f, 16.75f, 35f), new Vector3(-34f, 16.65f, 35f), new Vector3(-18.5f, 13.95f, 35f)),
            new Rail("headphones", Array.ConvertAll(Line(15, i => new Vector2(Mathf.Sin(Mathf.PI * i / 14f), Mathf.Cos(Mathf.PI * i / 14f))), p => new Vector3(43.5f, 9f + 2.3f * p.x, -5f + 5.3f * p.y))) { Along = true },
            new Rail("toothbrush", new Vector3(23f, 6.15f, -27f), new Vector3(6f, 6.15f, -27f)),
            new Rail("recorder", new Vector3(-35f, 2.62f, -5f), new Vector3(-35f, 2.62f, 8f)),
        };

        /// <summary>Everything that can be painted, and pays: the tops, what's on them, the rails.</summary>
        public static readonly string[] Spots;

        /// <summary>The way through, for the bot and for how far along somebody is.</summary>
        public static readonly Vector3[] Way = Array.ConvertAll(new[]
        {
            new Vector2(-47f, -37f), new Vector2(-47f, 17f), new Vector2(-46f, 24f), new Vector2(-41f, 29.2f), new Vector2(-34f, 29.8f), new Vector2(-20f, 30f), new Vector2(6f, 31f), new Vector2(35f, 30f), new Vector2(43f, 26.5f),
            new Vector2(45.5f, 16f), new Vector2(45.5f, 8f), new Vector2(43.8f, 0f), new Vector2(43.5f, -20f), new Vector2(41.5f, -28f), new Vector2(36f, -31f), new Vector2(8f, -31f), new Vector2(-20f, -31f), new Vector2(-26.5f, -30f),
            new Vector2(-30.5f, -24f), new Vector2(-30.5f, 1f), new Vector2(-26.5f, 7.6f), new Vector2(-14f, 8.5f), new Vector2(24f, 8.5f),
        }, p => new Vector3(p.x, 0f, p.y));
        static readonly float[] lengths = new float[Way.Length];
        public static float Long => lengths[lengths.Length - 1];

        static Park()
        {
            var spots = new List<string>();
            for (int i = 0; i < Tops.Length; i++)
            {
                var t = Tops[i];
                t.Number = i; t.Spot = spots.Count; spots.Add(t.Name);
                foreach (var f in t.On) { f.Spot = spots.Count; spots.Add(f.Name); }
            }
            foreach (var r in Rails) { r.Spot = spots.Count; spots.Add(r.Name); }
            Spots = spots.ToArray();
            for (int i = 1; i < Way.Length; i++) lengths[i] = lengths[i - 1] + (Way[i] - Way[i - 1]).magnitude;
        }

        // ---------------------------------------------------------------- shapes

        static Thing On(string name, Func<float, float, float> high) => new Thing { Name = name, High = high };
        static Vector2[] Line(int n, Func<int, Vector2> at) { var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = at(i); return p; }
        static float Five(float v) { v = Mathf.Abs(v); return v * v * v * v * v; }

        static float ToTowel(float x, float z)
        {
            float best = 1e9f;
            for (int i = 1; i < towel.Length; i++)
            {
                Vector2 a = towel[i - 1], d = towel[i] - a;
                float t = Mathf.Clamp01(((x - a.x) * d.x + (z - a.y) * d.y) / (d.x * d.x + d.y * d.y)), u = a.x + d.x * t - x, v = a.y + d.y * t - z;
                best = Mathf.Min(best, u * u + v * v);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>An open book: up, over and down again.</summary>
        static Func<float, float, float> Hump(float x, float z, float half, float wide, bool alongZ) => (px, pz) =>
        {
            float a = Mathf.Abs(alongZ ? pz - z : px - x), b = Mathf.Abs(alongZ ? px - x : pz - z);
            return Mathf.Min(Roll.At(half + Roll.Long - a), Mathf.Max(0f, wide + Roll.High - b));
        };

        /// <summary>Goes up towards (dx, dz) and ends there.</summary>
        static Func<float, float, float> Kick(float x, float z, float dx, float dz, float wide, Curve c) => (px, pz) =>
        {
            float a = (x - px) * dx + (z - pz) * dz, b = Mathf.Abs((px - x) * dz) + Mathf.Abs((pz - z) * dx);
            return a < 0f ? 0f : Mathf.Min(c.At(c.Long - a), Mathf.Max(0f, (wide + c.High * 0.7f - b) / 0.7f));
        };

        // ---------------------------------------------------------------- asking

        /// <summary>What is under a place. Null: nothing at all but the floor.</summary>
        public static Top Under(float x, float z) { foreach (var t in Tops) if (t.Has(x, z)) return t; return null; }
        public static float Height(float x, float z) { var t = Under(x, z); return t != null ? t.High(x, z) : 0f; }

        /// <summary>Which way is up on what's there.</summary>
        public static Vector3 Normal(float x, float z)
        {
            var t = Under(x, z);
            return t != null ? t.Normal(x, z) : Vector3.up;
        }

        /// <summary>Which spot this is, or -1.</summary>
        public static int Spot(Vector3 p)
        {
            var t = Under(p.x, p.z);
            if (t == null) return -1;
            foreach (var f in t.On) if (f.High(p.x, p.z) > 0.1f) return f.Spot;
            return t.Spot;
        }

        /// <summary>How far along the way this is, not too far from where it was.</summary>
        public static float Along(Vector3 p, float was)
        {
            float best = 1e9f, at = was;
            for (int i = 1; i < Way.Length; i++)
            {
                if (lengths[i] < was - 25f || lengths[i - 1] > was + 40f) continue;
                float l = lengths[i] - lengths[i - 1];
                Vector3 a = Way[i - 1], d = (Way[i] - a) / l;
                float t = Mathf.Clamp((p.x - a.x) * d.x + (p.z - a.z) * d.z, 0f, l), x = a.x + d.x * t - p.x, z = a.z + d.z * t - p.z;
                if (x * x + z * z < best) { best = x * x + z * z; at = lengths[i - 1] + t; }
            }
            return at;
        }

        public static Vector3 On(float s)
        {
            s = Mathf.Clamp(s, 0f, Long);
            int i = 1;
            while (i < Way.Length - 1 && s > lengths[i]) i++;
            return Vector3.LerpUnclamped(Way[i - 1], Way[i], (s - lengths[i - 1]) / (lengths[i] - lengths[i - 1]));
        }

        /// <summary>Ahead for this yaw, on a slope with that way up.</summary>
        public static Vector3 Ahead(float yaw, Vector3 up)
        {
            var h = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
            return (h - up * Vector3.Dot(h, up)).normalized;
        }
        public static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
    }
}
