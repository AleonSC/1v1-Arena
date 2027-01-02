using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Showroom.Sim
{
    /// <summary>What there is in the store. A player can be any of the first five.</summary>
    public enum Kind { Armchair, Diner, Lamp, Plant, Clock, Sofa, Bed, Wardrobe, Bookcase, Coffee, Dining, Nightstand, Count }

    /// <summary>Something that is in the way, as a box: turned round by some degrees, and from the floor up to its top.</summary>
    public struct Box
    {
        public Vector2 At, Half;
        public float High, Sin, Cos;

        public Box(Vector2 at, Vector2 half, float yaw, float high) { At = at; Half = half; High = high; Sin = Mathf.Sin(yaw * Mathf.Deg2Rad); Cos = Mathf.Cos(yaw * Mathf.Deg2Rad); }

        Vector2 In(Vector2 v) => new Vector2(v.x * Cos - v.y * Sin, v.x * Sin + v.y * Cos);
        Vector2 Out(Vector2 v) => new Vector2(v.x * Cos + v.y * Sin, v.y * Cos - v.x * Sin);

        /// <summary>How far a spot on the floor is from it. Inside it is less than 0.</summary>
        public float Off(Vector2 p)
        {
            var q = In(p - At);
            float x = Mathf.Abs(q.x) - Half.x, y = Mathf.Abs(q.y) - Half.y;
            return x > 0f && y > 0f ? Mathf.Sqrt(x * x + y * y) : Mathf.Max(x, y);
        }

        /// <summary>Whoever is this wide from the middle, moved so that they don't stand in it.</summary>
        public Vector2 Push(Vector2 p, float wide)
        {
            var q = In(p - At);
            float x = Mathf.Abs(q.x) - Half.x, y = Mathf.Abs(q.y) - Half.y;
            if (x >= wide || y >= wide) return p;
            float sx = q.x < 0f ? -1f : 1f, sy = q.y < 0f ? -1f : 1f;
            if (x > 0f && y > 0f)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d >= wide) return p;
                q += new Vector2(sx * x, sy * y) * ((wide - d) / d);
            }
            else if (x > y) q.x = sx * (Half.x + wide); else q.y = sy * (Half.y + wide);
            return At + Out(q);
        }

        /// <summary>How much of the way from one place to another there is until it: from 0 to 1, or 2 if it isn't in between.</summary>
        public float Hit(Vector3 from, Vector3 way)
        {
            Vector2 a = In(new Vector2(from.x, from.z) - At), d = In(new Vector2(way.x, way.z));
            float low = 0f, high = 1f;
            return Slab(a.x, d.x, -Half.x, Half.x, ref low, ref high) && Slab(a.y, d.y, -Half.y, Half.y, ref low, ref high) && Slab(from.y, way.y, -1f, High, ref low, ref high) ? low : 2f;
        }

        static bool Slab(float a, float d, float from, float to, ref float low, ref float high)
        {
            if (Mathf.Abs(d) < 1e-6f) return a > from && a < to;
            float p = (from - a) / d, q = (to - a) / d;
            if (p > q) { float s = p; p = q; q = s; }
            low = Mathf.Max(low, p); high = Mathf.Min(high, q);
            return low < high;
        }
    }

    public struct Piece
    {
        public Kind Kind;
        public Vector2 At;
        public float Yaw;
        public Box Box;
    }

    /// <summary>A thin wall that a room of the show stands against. Face: which way its good side looks.</summary>
    public struct Partition { public Vector2 At, Half; public Vector2 Face; }

    /// <summary>Kind 0: round, 1: square, 2: a low stage of planks. Only to look at.</summary>
    public struct Rug { public Vector2 At, Half; public int Kind; }

    /// <summary>A door to the street. In: which way the store is.</summary>
    public struct Door { public Vector2 At, In; }

    /// <summary>
    /// The showroom of one night: nine little rooms with aisles in between, in another order every time. The same number always gives the
    /// same store. One place in it is empty: whoever stood there has just come to life.
    /// </summary>
    public sealed class Store
    {
        public const float WallHigh = 2.5f;
        public readonly int Seed;
        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly List<Partition> Partitions = new List<Partition>();
        public readonly List<Rug> Rugs = new List<Rug>();
        public readonly Door[] Doors = { new Door { At = new Vector2(-3.8f, Rules.HalfDeep), In = Vector2.down }, new Door { At = new Vector2(3.8f, -Rules.HalfDeep), In = Vector2.up } };
        public static readonly Vector2[] Chargers = { new Vector2(-Rules.HalfWide + 0.35f, -3.2f), new Vector2(Rules.HalfWide - 0.35f, 3.2f) };
        /// <summary>What the player is, where they stood, and which way they looked.</summary>
        public readonly Kind Is;
        public readonly Vector2 Start;
        public readonly float StartYaw;
        /// <summary>Where the guard begins.</summary>
        public static readonly Vector2 Post = new Vector2(3.8f, 3.2f);
        /// <summary>All that is in the way. The pieces come first, in their order.</summary>
        public readonly List<Box> Boxes = new List<Box>();

        /// <summary>From the middle to the sides, and how high.</summary>
        public static Vector3 Size(Kind k)
        {
            switch (k)
            {
                case Kind.Armchair: return new Vector3(0.47f, 1.2f, 0.45f);
                case Kind.Diner: return new Vector3(0.23f, 0.92f, 0.26f);
                case Kind.Lamp: return new Vector3(0.19f, 1.72f, 0.19f);
                case Kind.Plant: return new Vector3(0.24f, 1.1f, 0.24f);
                case Kind.Clock: return new Vector3(0.26f, 2.1f, 0.19f);
                case Kind.Sofa: return new Vector3(1.17f, 0.98f, 0.5f);
                case Kind.Bed: return new Vector3(0.93f, 0.85f, 1.1f);
                case Kind.Wardrobe: return new Vector3(0.65f, 2.1f, 0.34f);
                case Kind.Bookcase: return new Vector3(0.77f, 2f, 0.18f);
                case Kind.Coffee: return new Vector3(0.5f, 0.42f, 0.28f);
                case Kind.Dining: return new Vector3(0.6f, 0.76f, 0.6f);
                default: return new Vector3(0.23f, 0.54f, 0.2f);
            }
        }

        /// <summary>How wide a player is who is this, from the middle.</summary>
        public static float Wide(Kind k) => k == Kind.Armchair ? 0.44f : k == Kind.Diner ? 0.25f : k == Kind.Lamp ? 0.2f : k == Kind.Plant ? 0.25f : 0.24f;
        /// <summary>How hard it pushes a door. What is big is seen sooner, but heavier.</summary>
        public static float Weight(Kind k) => k == Kind.Armchair ? 1.35f : k == Kind.Clock ? 1.15f : k == Kind.Plant ? 1f : 0.95f;
        public static string Name(Kind k)
        {
            switch (k) { case Kind.Armchair: return "armchair"; case Kind.Diner: return "dining chair"; case Kind.Lamp: return "floor lamp"; case Kind.Plant: return "potted plant"; case Kind.Clock: return "grandfather clock"; case Kind.Coffee: return "coffee table"; case Kind.Dining: return "dining table"; default: return k.ToString().ToLowerInvariant(); }
        }

        // ---------------------------------------------------------------- the nine rooms

        struct Spot { public Kind Kind; public float X, Z, Yaw; public Spot(Kind kind, float x, float z, float yaw) { Kind = kind; X = x; Z = z; Yaw = yaw; } }

        const Kind A = Kind.Armchair, D = Kind.Diner, L = Kind.Lamp, P = Kind.Plant, C = Kind.Clock;
        /// <summary>In metres from the middle of their room, 6.2 by 4.8. Yaw 180 looks towards whoever comes in.</summary>
        static readonly Spot[][] rooms =
        {
            // Wingbacks in two rows
            new[] { new Spot(A, -2.2f, 0.9f, 180), new Spot(A, -0.75f, 0.9f, 180), new Spot(A, 0.75f, 0.9f, 180), new Spot(A, 2.2f, 0.9f, 180), new Spot(A, -1.45f, -1f, 180), new Spot(A, 0f, -1f, 180), new Spot(A, 1.45f, -1f, 180) },
            // A living room
            new[] { new Spot(Kind.Sofa, 0f, 1.45f, 180), new Spot(Kind.Coffee, 0f, 0.05f, 5), new Spot(A, -1.9f, -0.2f, 100), new Spot(L, 1.65f, 1.7f, 0), new Spot(P, -1.85f, 1.75f, 40), new Spot(P, 2.6f, 1.4f, 200), new Spot(D, 1.9f, -0.5f, 250) },
            // A bedroom
            new[] { new Spot(Kind.Bed, 0f, 0.95f, 180), new Spot(Kind.Nightstand, -1.35f, 1.75f, 180), new Spot(Kind.Nightstand, 1.35f, 1.75f, 180), new Spot(Kind.Wardrobe, 2.45f, 1.6f, 180), new Spot(L, -2.2f, 1.75f, 0), new Spot(A, -2.2f, -0.9f, 60), new Spot(P, 1.8f, -1.3f, 0) },
            // A dining room
            new[] { new Spot(Kind.Dining, 0f, 0f, 0), new Spot(D, 0.1f, -1.05f, 0), new Spot(D, -0.05f, 1.05f, 180), new Spot(D, -1.05f, 0.05f, 90), new Spot(D, 1.05f, -0.1f, 270), new Spot(C, -2.3f, 1.75f, 180), new Spot(P, 2.4f, 1.7f, 0), new Spot(L, 2.45f, -1.4f, 0) },
            // Lamps
            new[] { new Spot(L, -2.1f, 1f, 0), new Spot(L, -0.7f, 1f, 0), new Spot(L, 0.7f, 1f, 0), new Spot(L, 2.1f, 1f, 0), new Spot(L, -1.4f, -0.4f, 0), new Spot(L, 0f, -0.4f, 0), new Spot(L, 1.4f, -0.4f, 0), new Spot(A, 0f, -1.75f, 180) },
            // A library
            new[] { new Spot(Kind.Bookcase, -1.8f, 1.8f, 180), new Spot(Kind.Bookcase, 0f, 1.8f, 180), new Spot(Kind.Bookcase, 1.8f, 1.8f, 180), new Spot(A, -1.1f, 0.1f, 130), new Spot(A, 1.1f, 0.1f, 230), new Spot(L, 0f, 0.55f, 0), new Spot(C, 2.6f, -0.2f, 270), new Spot(Kind.Coffee, 0f, -0.75f, 0) },
            // Clocks
            new[] { new Spot(C, -2.2f, 1.3f, 180), new Spot(C, -1.1f, 1.3f, 180), new Spot(C, 0f, 1.3f, 180), new Spot(C, 1.1f, 1.3f, 180), new Spot(C, 2.2f, 1.3f, 180), new Spot(D, -0.7f, -0.9f, 180), new Spot(D, 0.7f, -0.9f, 180), new Spot(P, -2.4f, -1.2f, 90) },
            // Dining chairs, two rows of them
            new[] { new Spot(D, -1.95f, 0.8f, 180), new Spot(D, -0.65f, 0.8f, 180), new Spot(D, 0.65f, 0.8f, 180), new Spot(D, 1.95f, 0.8f, 180), new Spot(D, -1.3f, -0.8f, 180), new Spot(D, 0f, -0.8f, 180), new Spot(D, 1.3f, -0.8f, 180), new Spot(C, 2.7f, -1.4f, 180), new Spot(L, -2.6f, -1.6f, 0) },
            // The winter garden
            new[] { new Spot(P, -2.2f, 1.3f, 20), new Spot(P, -0.9f, 1.5f, 130), new Spot(P, 0.5f, 1.35f, 250), new Spot(P, 2f, 1.5f, 310), new Spot(P, -2.4f, -0.6f, 80), new Spot(P, 2.4f, -0.5f, 170), new Spot(D, -0.8f, -0.3f, 70), new Spot(D, 0.8f, -0.3f, 290), new Spot(Kind.Coffee, 0f, -0.35f, 90), new Spot(C, 0f, -1.8f, 0) },
        };
        /// <summary>Which of them stand against a wall, and what lies on their floor: see Rug.</summary>
        static readonly bool[] walled = { false, true, true, false, false, true, true, false, false };
        static readonly int[] rug = { 2, 0, 1, 1, 2, 0, 2, 1, 2 };

        public Store(int seed)
        {
            Seed = seed;
            var dice = new Dice(seed);
            float Any(float most) => ((float)dice.NextDouble() * 2f - 1f) * most;
            var order = new int[9];
            for (int i = 0; i < 9; i++) order[i] = i;
            for (int i = 8; i > 0; i--) { int k = dice.Next(i + 1), s = order[i]; order[i] = order[k]; order[k] = s; }
            for (int i = 0; i < 9; i++)
            {
                var mid = new Vector2((i % 3 - 1) * 7.6f, (i / 3 - 1) * 6.4f);
                int r = order[i];
                // Either way round, and some of them seen in a mirror
                bool back = dice.Next(2) == 0, turned = dice.Next(2) == 0;
                foreach (var s in rooms[r])
                {
                    float x = turned ? -s.X : s.X, z = s.Z, yaw = turned ? -s.Yaw : s.Yaw;
                    if (back) { x = -x; z = -z; yaw += 180f; }
                    // Nobody has put them down with a ruler
                    var at = mid + new Vector2(x + Any(0.06f), z + Any(0.06f));
                    Add(s.Kind, at, Mathf.Repeat(yaw + Any(5f), 360f));
                }
                if (walled[r])
                {
                    var face = back ? Vector2.up : Vector2.down;
                    Partitions.Add(new Partition { At = mid - face * 2.2f, Half = new Vector2(2.9f, 0.07f), Face = face });
                }
                Rugs.Add(new Rug { At = mid + new Vector2(0f, back ? 0.1f : -0.1f), Half = rug[r] == 0 ? new Vector2(1.9f, 1.9f) : rug[r] == 1 ? new Vector2(2.6f, 1.7f) : new Vector2(3f, 2.1f), Kind = rug[r] });
            }

            // Who comes to life: something of which there are others, far from either door and not under the guard's nose
            Is = (Kind)dice.Next(5);
            int best = -1;
            float most = -99f;
            for (int i = 0; i < Pieces.Count; i++)
            {
                if (Pieces[i].Kind != Is) continue;
                float far = Mathf.Min((Pieces[i].At - Doors[0].At).magnitude, (Pieces[i].At - Doors[1].At).magnitude), score = Mathf.Min(far, 10.5f) + Mathf.Min((Pieces[i].At - Post).magnitude, 6f) * 0.5f + (float)dice.NextDouble() * 2f;
                if (score > most) { most = score; best = i; }
            }
            Start = Pieces[best].At; StartYaw = Pieces[best].Yaw;
            Pieces.RemoveAt(best);

            foreach (var p in Pieces) Boxes.Add(p.Box);
            foreach (var w in Partitions) Boxes.Add(new Box(w.At, w.Half, 0f, WallHigh));
            foreach (var c in Chargers) Boxes.Add(new Box(c, new Vector2(0.18f, 0.18f), 0f, 1.05f));
        }

        void Add(Kind kind, Vector2 at, float yaw)
        {
            var s = Size(kind);
            Pieces.Add(new Piece { Kind = kind, At = at, Yaw = yaw, Box = new Box(at, new Vector2(s.x, s.z), yaw, s.y) });
        }

        // ---------------------------------------------------------------- what is in the way

        /// <summary>Whoever is this wide, moved out of whatever they stand in.</summary>
        public Vector2 Out(Vector2 p, float wide)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                var was = p;
                for (int i = 0; i < Boxes.Count; i++) p = Boxes[i].Push(p, wide);
                p.x = Mathf.Clamp(p.x, wide - Rules.HalfWide, Rules.HalfWide - wide);
                p.y = Mathf.Clamp(p.y, wide - Rules.HalfDeep, Rules.HalfDeep - wide);
                if ((p - was).sqrMagnitude < 1e-10f) break;
            }
            return p;
        }

        public bool Free(Vector2 p, float wide)
        {
            if (Mathf.Abs(p.x) > Rules.HalfWide - wide || Mathf.Abs(p.y) > Rules.HalfDeep - wide) return false;
            for (int i = 0; i < Boxes.Count; i++) if (Boxes[i].Off(p) < wide) return false;
            return true;
        }

        /// <summary>What is first on the way from here to there, and how much of the way there is until it (or 2).</summary>
        public int First(Vector3 from, Vector3 to, out float part)
        {
            int who = -1;
            part = 2f;
            var way = to - from;
            for (int i = 0; i < Boxes.Count; i++)
            {
                float t = Boxes[i].Hit(from, way);
                if (t < part) { part = t; who = i; }
            }
            return who;
        }

        /// <summary>Light can go from here to there. It goes past lamps and through leaves.</summary>
        public bool Clear(Vector3 from, Vector3 to)
        {
            var way = to - from;
            for (int i = 0; i < Boxes.Count; i++)
                if ((i >= Pieces.Count || Pieces[i].Kind != Kind.Lamp && Pieces[i].Kind != Kind.Plant) && Boxes[i].Hit(from, way) < 1f) return false;
            return true;
        }
    }
}
