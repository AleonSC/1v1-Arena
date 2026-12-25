using System.Collections.Generic;
using UnityEngine;

namespace Cats.Sim
{
    /// <summary>Something in the way, or to stand on: a box or a drum, from Low to Top.</summary>
    public struct Block
    {
        public Vector2 At, Half;
        public float Turn, Low, Top;
        public bool Round;

        /// <summary>From the garden's directions into the box's own.</summary>
        public Vector2 In(Vector2 p)
        {
            p -= At;
            if (Turn == 0f) return p;
            float a = Turn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }
        public Vector2 Out(Vector2 q)
        {
            float a = Turn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(q.x * c + q.y * s, -q.x * s + q.y * c);
        }
        public bool Under(Vector2 p, float grow)
        {
            var q = In(p);
            if (Round) return q.sqrMagnitude < (Half.x + grow) * (Half.x + grow);
            return Mathf.Abs(q.x) < Half.x + grow && Mathf.Abs(q.y) < Half.y + grow;
        }
    }

    /// <summary>A model that stands in the garden. The names are those of Art/Cats/garden.py.</summary>
    public struct Prop { public string What; public Vector2 At; public float Turn, Size, High; }

    /// <summary>
    /// The garden's plan: x runs east, z north, to the house. Everything a cat can bump into or stand on is a Block; the models are put
    /// in the same places by the picture (Props). Changing something here means looking at both.
    /// </summary>
    public static class Garden
    {
        public const float X = 14f, Z = 11f, FenceHigh = 1.45f;
        public const float DeckHigh = 0.30f, DeckX0 = -6f, DeckX1 = 3f, DeckZ = 8.2f;
        public static readonly Vector2 Pond = new Vector2(-9f, -5.6f), PondHalf = new Vector2(1.95f, 1.45f);
        /// <summary>How far down a cat stands in the pond, and where the water is.</summary>
        public const float PondDeep = -0.13f, WaterHigh = -0.02f;
        public static readonly Vector2 Shed = new Vector2(10.9f, 8.0f), Greenhouse = new Vector2(10.6f, -7.2f), Tree = new Vector2(-9.3f, 4.6f), Tree2 = new Vector2(12.0f, -1.6f);
        public static readonly Vector2 Table = new Vector2(4.6f, 1.6f), Bath = new Vector2(0.2f, 4.6f), Lounger = new Vector2(-3.4f, 1.7f), Log = new Vector2(-5.2f, -2.6f), Stump = new Vector2(1.0f, -2.6f);
        public static readonly Vector2 Line0 = new Vector2(-6.3f, -9.0f), Line1 = new Vector2(-1.0f, -9.0f);
        public const float LineHigh = 2.1f;

        /// <summary>Middle, half its size.</summary>
        public static readonly Rect[] Beds =
        {
            new Rect(1.6f, -6.5f, 4.8f, 0.9f), new Rect(1.6f, -8.0f, 4.8f, 0.9f), new Rect(1.6f, -9.5f, 4.8f, 0.9f),
        };
        /// <summary>Where flowers grow, and butterflies like to be.</summary>
        public static readonly Rect[] Flowers =
        {
            new Rect(-13.8f, -2.2f, 1.3f, 5.2f), new Rect(3.6f, 9.5f, 4.4f, 1.3f), new Rect(12.5f, 1.4f, 1.3f, 3.6f), new Rect(-12.2f, 9.6f, 5.4f, 1.2f),
        };
        /// <summary>Long grass: xy the middle, zw how wide and deep.</summary>
        public static readonly Vector4[] Tall =
        {
            new Vector4(-4.6f, -5.9f, 2.0f, 1.3f), new Vector4(7.6f, -2.4f, 1.9f, 1.5f), new Vector4(-11.6f, -9.3f, 2.0f, 1.2f), new Vector4(6.6f, 5.8f, 1.3f, 1.4f), new Vector4(-6.6f, 5.4f, 1.0f, 1.1f), new Vector4(-0.7f, -0.6f, 1.0f, 0.8f),
        };

        /// <summary>Mouse holes, and which way is out.</summary>
        public static readonly (Vector2 At, float Way)[] Holes =
        {
            (new Vector2(2.2f, 8.16f), 180f), (new Vector2(8.70f, 9.4f), 270f), (new Vector2(8.95f, -8.6f), 270f), (new Vector2(-1.8f, -10.93f), 0f), (new Vector2(-13.93f, -0.4f), 90f),
            (new Vector2(13.93f, 3.2f), 270f), (new Vector2(-5.85f, -3.0f), 200f), (new Vector2(-8.85f, 4.25f), 130f), (new Vector2(7.7f, -10.93f), 0f), (new Vector2(1.32f, -2.95f), 145f),
        };

        /// <summary>Where sparrows come down to eat, with how high it is there.</summary>
        public static readonly Vector3[] Crumbs =
        {
            new Vector3(0.7f, 0f, 3.6f), new Vector3(-0.8f, 0f, 5.4f), new Vector3(-6.4f, 0f, 2.6f), new Vector3(5.6f, 0f, -3.6f), new Vector3(-2.0f, 0f, -4.4f), new Vector3(-11.0f, 0f, -1.6f),
            new Vector3(4.6f, 0.76f, 1.6f), new Vector3(0.2f, 0.72f, 4.6f), new Vector3(8.6f, 0f, 3.2f), new Vector3(3.4f, 0.12f, -7.6f), new Vector3(-8.0f, 0f, 7.6f), new Vector3(1.4f, 0.30f, 9.3f),
        };
        /// <summary>And where they sit out of reach.</summary>
        public static readonly Vector3[] Perches =
        {
            new Vector3(-9.3f, 3.9f, 3.6f), new Vector3(-10.2f, 3.6f, 5.2f), new Vector3(10.9f, 2.62f, 5.9f), new Vector3(2.0f, 2.75f, 10.7f), new Vector3(-3.6f, 2.12f, -9.0f), new Vector3(10.6f, 2.78f, -7.2f), new Vector3(12.0f, 3.4f, -1.2f),
        };

        /// <summary>What the rat goes between. The first two are home.</summary>
        public static readonly Vector2[] RatSpots = { new Vector2(11.9f, 9.4f), new Vector2(10.0f, 9.2f), new Vector2(10.9f, 4.6f), new Vector2(7.2f, 7.3f), new Vector2(7.3f, -7.3f), new Vector2(11.2f, -3.6f), new Vector2(5.2f, 4.0f) };

        public enum Chore { Rock, Water, Wash, Weed, Feed, Tea }
        /// <summary>What the owner does all day: where they stand for it, and which way they look.</summary>
        public static readonly (Vector2 At, float Way, Chore What)[] Chores =
        {
            (new Vector2(-1.4f, 9.4f), 180f, Chore.Tea), (new Vector2(-12.0f, 1.0f), 270f, Chore.Water), (new Vector2(-3.4f, -8.3f), 180f, Chore.Wash),
            (new Vector2(4.0f, -5.2f), 180f, Chore.Weed), (new Vector2(-9.0f, -3.55f), 180f, Chore.Feed), (new Vector2(11.9f, 2.9f), 90f, Chore.Water), (new Vector2(0.2f, 5.5f), 180f, Chore.Feed),
        };

        public static readonly Vector2[] Starts = { new Vector2(-2.6f, 6.6f), new Vector2(-0.4f, 6.6f) };

        public static readonly Prop[] Props =
        {
            new Prop { What = "Shed", At = Shed, Turn = 0f, Size = 1f },
            new Prop { What = "Greenhouse", At = Greenhouse, Turn = 90f, Size = 1f },
            new Prop { What = "Pond", At = Pond, Turn = 0f, Size = 1f },
            new Prop { What = "Tree", At = Tree, Turn = 20f, Size = 1f },
            new Prop { What = "Tree", At = Tree2, Turn = 200f, Size = 0.82f },
            new Prop { What = "Table", At = Table, Turn = 0f, Size = 1f },
            new Prop { What = "Bath", At = Bath, Turn = 0f, Size = 1f },
            new Prop { What = "Lounger", At = Lounger, Turn = 24f, Size = 1f },
            new Prop { What = "Log", At = Log, Turn = -22f, Size = 1f },
            new Prop { What = "Stump", At = Stump, Turn = 40f, Size = 1f },
            new Prop { What = "Barrel", At = new Vector2(8.35f, 6.9f), Turn = 0f, Size = 1f },
            new Prop { What = "Barrel", At = new Vector2(-7.6f, 10.2f), Turn = 70f, Size = 0.9f },
            new Prop { What = "Crate", At = new Vector2(8.15f, 7.75f), Turn = 8f, Size = 0.72f },
            new Prop { What = "Crate", At = new Vector2(13.3f, 6.1f), Turn = -14f, Size = 0.8f },
            new Prop { What = "Crate", At = new Vector2(-13.3f, 4.0f), Turn = 11f, Size = 0.85f },
            new Prop { What = "Crate", At = new Vector2(6.9f, -10.3f), Turn = -6f, Size = 0.8f },
            new Prop { What = "Cart", At = new Vector2(8.2f, 0.9f), Turn = 118f, Size = 1f },
            new Prop { What = "Line", At = (Line0 + Line1) / 2f, Turn = 0f, Size = 1f },
            new Prop { What = "Rocks", At = new Vector2(-12.4f, -6.9f), Turn = 60f, Size = 0.8f },
            new Prop { What = "Swing", At = new Vector2(-10.9f, 8.0f), Turn = 0f, Size = 0f },
            new Prop { What = "Chair", At = new Vector2(-4.6f, 9.9f), Turn = 160f, Size = 1f, High = DeckHigh },
            new Prop { What = "Tea", At = new Vector2(-3.5f, 10.15f), Turn = 0f, Size = 1f, High = DeckHigh },
            new Prop { What = "Pot", At = new Vector2(-5.6f, 8.6f), Turn = 0f, Size = 0.72f, High = DeckHigh },
            new Prop { What = "Pot", At = new Vector2(2.6f, 8.6f), Turn = 80f, Size = 0.72f, High = DeckHigh },
            new Prop { What = "Pot", At = new Vector2(2.5f, 10.5f), Turn = 200f, Size = 0.85f, High = DeckHigh },
            new Prop { What = "Fern", At = new Vector2(0.6f, 10.55f), Turn = 30f, Size = 0.8f, High = DeckHigh },
            new Prop { What = "Bush", At = new Vector2(-12.9f, 7.6f), Turn = 0f, Size = 1.1f },
            new Prop { What = "Bush", At = new Vector2(13.0f, -10.0f), Turn = 140f, Size = 1.0f },
            new Prop { What = "Bush", At = new Vector2(-7.9f, -10.1f), Turn = 200f, Size = 0.95f },
            new Prop { What = "Bush", At = new Vector2(13.0f, 0.2f), Turn = 90f, Size = 0.8f },
        };

        static readonly List<Block> blocks = new List<Block>();
        public static IReadOnlyList<Block> Blocks => blocks;

        static void Box(float x, float z, float halfX, float halfZ, float top, float low = 0f, float turn = 0f) =>
            blocks.Add(new Block { At = new Vector2(x, z), Half = new Vector2(halfX, halfZ), Low = low, Top = top, Turn = turn });
        static void Drum(float x, float z, float r, float top, float low = 0f) =>
            blocks.Add(new Block { At = new Vector2(x, z), Half = new Vector2(r, r), Low = low, Top = top, Round = true });

        static Garden()
        {
            // The deck, its step, and the wall of the house behind it.
            Box((DeckX0 + DeckX1) / 2f, (DeckZ + Z) / 2f + 0.2f, (DeckX1 - DeckX0) / 2f, (Z - DeckZ) / 2f + 0.2f, DeckHigh);
            Box(-1.5f, DeckZ - 0.2f, 1.5f, 0.2f, DeckHigh / 2f);
            Box(0f, Z + 0.3f, X + 1f, 0.25f, 5f);
            // The fence. Its top can be walked along.
            Box(-X - 0.05f, 0f, 0.06f, Z + 0.1f, FenceHigh); Box(X + 0.05f, 0f, 0.06f, Z + 0.1f, FenceHigh); Box(0f, -Z - 0.05f, X + 0.1f, 0.06f, FenceHigh);
            // The shed: a doorway to the south, and dark inside.
            float x = Shed.x, z = Shed.y;
            Box(x - 2.03f, z, 0.08f, 2.15f, 2.2f); Box(x + 2.03f, z, 0.08f, 2.15f, 2.2f); Box(x, z + 2.13f, 2.1f, 0.08f, 2.2f);
            Box(x - 1.68f, z - 2.13f, 0.42f, 0.08f, 2.2f); Box(x + 1.68f, z - 2.13f, 0.42f, 0.08f, 2.2f);
            Box(x, z, 2.42f, 2.45f, 3.0f, 2.2f);
            Box(x, z + 1.79f, 1.26f, 0.25f, 0.71f, 0.64f); // a workbench, with room underneath
            Drum(x - 1.47f, z + 1.31f, 0.29f, 0.60f); // old tyres
            Box(x + 1.55f, z - 0.35f, 0.34f, 0.62f, 0.52f); // a trunk
            // The greenhouse: its door is to the west.
            x = Greenhouse.x; z = Greenhouse.y;
            Box(x, z + 1.56f, 2.4f, 0.05f, 2.2f); Box(x, z - 1.56f, 2.4f, 0.05f, 2.2f); Box(x + 2.36f, z, 0.05f, 1.6f, 2.2f);
            Box(x - 2.36f, z + 1.11f, 0.05f, 0.48f, 2.2f); Box(x - 2.36f, z - 1.11f, 0.05f, 0.48f, 2.2f);
            Box(x, z, 2.45f, 1.65f, 2.75f, 1.85f);
            Box(x + 0.32f, z + 1.04f, 1.84f, 0.36f, 0.55f); Box(x + 0.32f, z - 1.04f, 1.84f, 0.36f, 0.55f); // planters
            // What stands about.
            Drum(Tree.x, Tree.y, 0.36f, 4f); Drum(Tree2.x, Tree2.y, 0.30f, 4f);
            Box(Table.x, Table.y, 0.93f, 0.38f, 0.76f, 0.68f); Box(Table.x, Table.y + 0.70f, 0.93f, 0.13f, 0.44f, 0.38f); Box(Table.x, Table.y - 0.70f, 0.93f, 0.13f, 0.44f, 0.38f);
            Box(Table.x - 0.62f, Table.y, 0.05f, 0.5f, 0.68f); Box(Table.x + 0.62f, Table.y, 0.05f, 0.5f, 0.68f);
            Drum(Bath.x, Bath.y, 0.13f, 0.60f); Drum(Bath.x, Bath.y, 0.33f, 0.72f, 0.58f);
            Box(Lounger.x, Lounger.y, 0.33f, 0.90f, 0.34f, 0f, 24f);
            Box(Log.x, Log.y, 1.05f, 0.22f, 0.40f, 0f, -22f);
            Drum(Stump.x, Stump.y, 0.42f, 0.46f);
            foreach (var p in Props)
            {
                float s = p.Size, h = p.High;
                switch (p.What)
                {
                    case "Barrel": Drum(p.At.x, p.At.y, 0.31f * s, 0.98f * s); break;
                    case "Crate": Box(p.At.x, p.At.y, 0.45f * s, 0.45f * s, 0.90f * s, 0f, p.Turn); break;
                    case "Cart": Box(p.At.x, p.At.y, 0.62f, 0.85f, 0.92f, 0.42f, p.Turn); Box(p.At.x, p.At.y, 0.55f, 0.30f, 0.42f, 0f, p.Turn); break;
                    case "Pot": Drum(p.At.x, p.At.y, 0.25f * s, h + 0.42f * s, h); break;
                    case "Chair": Box(p.At.x, p.At.y, 0.27f, 0.30f, h + 0.44f, h, p.Turn); break;
                    case "Tea": Drum(p.At.x, p.At.y, 0.24f, h + 0.52f, h); break;
                    case "Rocks": Drum(p.At.x, p.At.y, 0.62f * s, 0.55f * s); break;
                    case "Bush": Drum(p.At.x, p.At.y, 0.48f * s, 0.62f * s); break;
                }
            }
            Drum(Line0.x, Line0.y, 0.05f, LineHigh); Drum(Line1.x, Line1.y, 0.05f, LineHigh);
            foreach (var b in Beds) Box(b.center.x, b.center.y, b.width / 2f, b.height / 2f, 0.12f);
        }

        public static bool InWater(Vector2 p) => Pool(p) < 1f;
        /// <summary>0 in the middle of the pond, 1 at its edge.</summary>
        public static float Pool(Vector2 p) { var q = p - Pond; return Mathf.Sqrt(q.x * q.x / (PondHalf.x * PondHalf.x) + q.y * q.y / (PondHalf.y * PondHalf.y)); }

        /// <summary>How deep in long grass somewhere is, 0 to 1.</summary>
        public static float Long(Vector2 p)
        {
            float most = 0f;
            foreach (var t in Tall)
            {
                float dx = (p.x - t.x) / t.z, dz = (p.y - t.y) / t.w;
                most = Mathf.Max(most, Mathf.Clamp01((1.08f - Mathf.Sqrt(dx * dx + dz * dz)) * 4f));
            }
            return most;
        }

        /// <summary>The highest thing under p that somebody whose feet are at `feet` could stand on, if they can step up so far.</summary>
        public static float Ground(Vector2 p, float feet, float step)
        {
            float g = InWater(p) ? PondDeep : 0f;
            for (int i = 0; i < blocks.Count; i++) if (blocks[i].Top > g && blocks[i].Top <= feet + step && blocks[i].Under(p, 0.04f)) g = blocks[i].Top;
            return g;
        }

        /// <summary>Moves p out of whatever is between `low` and `high`, and back into the garden. True if anything was in the way.</summary>
        public static bool Settle(ref Vector2 p, float radius, float low, float high)
        {
            bool hit = false;
            for (int again = 0; again < 2; again++)
            {
                for (int i = 0; i < blocks.Count; i++)
                {
                    var b = blocks[i];
                    if (b.Top <= low || b.Low >= high) continue;
                    var q = b.In(p);
                    if (b.Round)
                    {
                        float r = b.Half.x + radius, d = q.magnitude;
                        if (d >= r) continue;
                        q = d < 1e-4f ? new Vector2(r, 0f) : q * (r / d);
                    }
                    else
                    {
                        var near = new Vector2(Mathf.Clamp(q.x, -b.Half.x, b.Half.x), Mathf.Clamp(q.y, -b.Half.y, b.Half.y));
                        var off = q - near;
                        float d = off.magnitude;
                        if (d >= radius) continue;
                        if (d > 1e-4f) q = near + off * (radius / d);
                        else if (b.Half.x - Mathf.Abs(q.x) < b.Half.y - Mathf.Abs(q.y)) q.x = (q.x < 0f ? -1f : 1f) * (b.Half.x + radius);
                        else q.y = (q.y < 0f ? -1f : 1f) * (b.Half.y + radius);
                    }
                    p = b.At + b.Out(q);
                    hit = true;
                }
            }
            p.x = Mathf.Clamp(p.x, -X - 0.05f, X + 0.05f); p.y = Mathf.Clamp(p.y, -Z - 0.05f, Z - 0.12f);
            return hit;
        }

        /// <summary>How far one can go from a towards b before something is in the way, 0 to 1. Fatter with `grow`.</summary>
        public static float Ray(Vector3 a, Vector3 b, float grow = 0f)
        {
            float best = 1f;
            var way = b - a;
            for (int i = 0; i < blocks.Count; i++)
            {
                var k = blocks[i];
                Vector2 p = k.In(new Vector2(a.x, a.z)), q = k.In(new Vector2(b.x, b.z)) - p;
                float t0 = 0f, t1 = best;
                if (!Slab(a.y, way.y, k.Low - grow, k.Top + grow, ref t0, ref t1)) continue;
                if (k.Round)
                {
                    float r = k.Half.x + grow, A = q.sqrMagnitude, B = Vector2.Dot(p, q), C = p.sqrMagnitude - r * r, D = B * B - A * C;
                    if (A < 1e-9f) { if (C > 0f) continue; }
                    else { if (D <= 0f) continue; D = Mathf.Sqrt(D); t0 = Mathf.Max(t0, (-B - D) / A); t1 = Mathf.Min(t1, (-B + D) / A); }
                }
                else if (!Slab(p.x, q.x, -k.Half.x - grow, k.Half.x + grow, ref t0, ref t1) || !Slab(p.y, q.y, -k.Half.y - grow, k.Half.y + grow, ref t0, ref t1)) continue;
                if (t0 < t1 && t0 < best) best = t0;
            }
            return best;
        }

        static bool Slab(float a, float way, float low, float high, ref float t0, ref float t1)
        {
            if (Mathf.Abs(way) < 1e-7f) return a > low && a < high;
            float p = (low - a) / way, q = (high - a) / way;
            if (p > q) { float s = p; p = q; q = s; }
            t0 = Mathf.Max(t0, p); t1 = Mathf.Min(t1, q);
            return t0 < t1;
        }

        /// <summary>Which way something lies, in degrees: 0 north, 90 east.</summary>
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
    }
}
