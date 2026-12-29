using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>
    /// The place: a rim full of junk, a canyon, and a rim with an outhouse. Each side has a row of three rocks to build on. The
    /// left half is the right half mirrored, so nobody has the better one. Made from a number, so both machines have the same.
    /// </summary>
    public sealed class Canyon
    {
        public const int Pillars = 3;
        /// <summary>
        /// How wide the four gaps are, in some order, but never the widest first. Planks and ladders are 4.2 to 4.5 m, a boat is
        /// 3.3: the last one takes a telephone pole or something taped together.
        /// </summary>
        public static readonly float[] Gaps = { 2.95f, 3.3f, 3.7f, 4.7f };
        /// <summary>The middle of a lane, and how far the ground goes.</summary>
        public const float Lane = 4.6f, Wide = 11f, Behind = 14f, Beyond = 11f, Bottom = 34f;
        public const float StartZ = -4.5f;

        public struct Pillar
        {
            public Vector3 Top;
            /// <summary>Its outline, seen from above: x and z.</summary>
            public Vector2[] Rim;
            /// <summary>Where it begins and ends along the lane.</summary>
            public float Near, Far;
        }

        /// <summary>From one rim to the other.</summary>
        public readonly float Width;
        /// <summary>The right-hand lane's (x above 0). The left's are the same with x the other way.</summary>
        public readonly Pillar[] Right = new Pillar[Pillars];
        public readonly int Seed;
        /// <summary>The doorstep of the outhouse.</summary>
        public Vector3 Door => new Vector3(0f, 0f, Width + 4.1f);
        public static readonly Vector3 HouseHalf = new Vector3(0.62f, 1.15f, 0.62f);
        public Vector3 House => new Vector3(0f, HouseHalf.y, Width + 5.4f);

        public Canyon(int seed)
        {
            Seed = seed;
            var dice = new Dice(seed);
            var gaps = (float[])Gaps.Clone();
            for (int i = gaps.Length - 1; i > 0; i--) { int k = dice.Below(i + 1); (gaps[i], gaps[k]) = (gaps[k], gaps[i]); }
            if (gaps[0] == Gaps[Gaps.Length - 1]) { int k = 1 + dice.Below(Pillars); (gaps[0], gaps[k]) = (gaps[k], gaps[0]); }
            float z = 0f;
            for (int i = 0; i < Pillars; i++)
            {
                z += gaps[i];
                // Six corners, a bit uneven, flat where the bridges come: people need somewhere to put their feet and their planks.
                float half = dice.Range(0.95f, 1.1f), x = Lane + dice.Range(-0.35f, 0.35f), y = dice.Range(-0.22f, 0.22f);
                float a = dice.Range(0.62f, 0.8f), b = dice.Range(0.62f, 0.8f), left = dice.Range(1.0f, 1.25f), right = dice.Range(1.0f, 1.25f), mid = dice.Range(-0.3f, 0.3f);
                Right[i] = new Pillar
                {
                    Top = new Vector3(x, y, z + half), Near = z, Far = z + half * 2f,
                    Rim = new[]
                    {
                        new Vector2(x - a, z), new Vector2(x + a, z), new Vector2(x + right, z + half + mid), new Vector2(x + b, z + half * 2f),
                        new Vector2(x - b, z + half * 2f), new Vector2(x - left, z + half - mid),
                    },
                };
                z += half * 2f;
            }
            Width = z + gaps[Pillars];
        }

        public Pillar Of(int side, int i)
        {
            var p = Right[i];
            if (side > 0) return p;
            var rim = new Vector2[p.Rim.Length];
            for (int k = 0; k < rim.Length; k++) rim[k] = new Vector2(-p.Rim[rim.Length - 1 - k].x, p.Rim[rim.Length - 1 - k].y);
            p.Rim = rim;
            p.Top.x = -p.Top.x;
            return p;
        }

        /// <summary>Player 0 has the left lane, player 1 the right.</summary>
        public static int Side(int player) => player == 0 ? -1 : 1;

        public void Build(World world)
        {
            float w = Wide, t = 3f;
            world.Rock(
                Hull.Box(new Vector3(0f, -Bottom * 0.5f, -Behind * 0.5f), new Vector3(w + t, Bottom * 0.5f, Behind * 0.5f)),
                Hull.Box(new Vector3(0f, -Bottom * 0.5f, Width + Beyond * 0.5f), new Vector3(w + t, Bottom * 0.5f, Beyond * 0.5f)));
            // The cliffs all round.
            float mid = (Width + Beyond - Behind) * 0.5f, along = (Width + Beyond + Behind) * 0.5f;
            world.Rock(
                Hull.Box(new Vector3(-w - t * 0.5f, 0f, mid), new Vector3(t * 0.5f, Bottom, along + t)), Hull.Box(new Vector3(w + t * 0.5f, 0f, mid), new Vector3(t * 0.5f, Bottom, along + t)),
                Hull.Box(new Vector3(0f, 0f, -Behind - t * 0.5f), new Vector3(w, Bottom, t * 0.5f)), Hull.Box(new Vector3(0f, 0f, Width + Beyond + t * 0.5f), new Vector3(w, Bottom, t * 0.5f)));
            world.Rock(Hull.Box(House, HouseHalf));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < Pillars; i++) { var p = Of(side, i); world.Rock(Hull.Slab(p.Rim, -Bottom, p.Top.y, 1.12f)); }
        }

        /// <summary>Which pillar a spot is on, 3 on the far rim, -1 on the near one, -2 nowhere.</summary>
        public int On(Vector3 at)
        {
            if (at.z >= Width - 0.15f) return Pillars;
            if (at.z <= 0.15f) return -1;
            for (int i = 0; i < Pillars; i++) if (at.z >= Right[i].Near - 0.1f && at.z <= Right[i].Far + 0.1f && Mathf.Abs(Mathf.Abs(at.x) - Right[i].Top.x) < 1.3f) return i;
            return -2;
        }

        // The same numbers for a rock as for a rim: 0 to 2, -1 for the near rim, 3 for the far one.
        public static bool Rock(int i) => i >= 0 && i < Pillars;
        public float Top(int i) => Rock(i) ? Right[i].Top.y : 0f;
        /// <summary>Where one ends: on the far side of it (way 1), or the near one (-1).</summary>
        public float Edge(int i, int way) => i < 0 ? 0f : i >= Pillars ? Width : way > 0 ? Right[i].Far : Right[i].Near;
        /// <summary>The nearest place to x, on that edge, where a bridge can lie.</summary>
        public float Beside(int i, int side, int way, float x)
        {
            if (!Rock(i)) return Mathf.Clamp(x, 1f - Wide, Wide - 1f);
            var rim = Of(side, i).Rim;
            float z = Edge(i, way), low = float.MaxValue, high = float.MinValue;
            foreach (var c in rim) if (Mathf.Abs(c.y - z) < 0.01f) { low = Mathf.Min(low, c.x); high = Mathf.Max(high, c.x); }
            return Mathf.Clamp(x, low + 0.25f, high - 0.25f);
        }

        public struct Lying { public Kind Kind; public Vector3 At; public float Yaw; }

        /// <summary>
        /// What lies about at the start, for the right-hand side and the middle. Each side has one long thing and a lot to tape
        /// together, and there is something in between to fight over.
        /// </summary>
        public List<Lying> Strewn()
        {
            var dice = new Dice(Seed * 31 + 7);
            var all = new List<Lying>();
            var pool = new[] { Kind.Log, Kind.Lamp, Kind.Pole };

            // The middle: one long and light, one that is no use to anybody, or so it seems.
            all.Add(new Lying { Kind = pool[dice.Below(pool.Length)], At = new Vector3(0f, 0f, -5.4f), Yaw = 90f });
            all.Add(new Lying { Kind = dice.Below(2) == 0 ? Kind.Mattress : Kind.Surfboard, At = new Vector3(0f, 0f, -8.2f), Yaw = 90f });

            // The long thing lies along the cliff behind, with room for its ends.
            all.Add(new Lying { Kind = dice.Below(2) == 0 ? Kind.Plank : Kind.Ladder, At = new Vector3(dice.Range(5.5f, 7.5f), 0f, dice.Range(-12.3f, -11.6f)), Yaw = 90f + dice.Range(-4f, 4f) });

            for (int n = 0, tries = 0; n < 9 && tries < 600; tries++)
            {
                var k = Any(ref dice);
                if (all.Exists(o => o.Kind == k) || n < 6 && !Junk.Of(k).Decent) continue; // enough to make bridges of
                var at = new Vector3(dice.Range(2.6f, Wide - 1.2f), 0f, dice.Range(-Behind + 1.2f, -1.9f));
                float room = Room(k);
                if (Geo.FlatGap(at, new Vector3(Lane, 0f, StartZ)) < 1.5f + room || Mathf.Abs(at.x - Lane) < 0.7f + room && at.z > StartZ) continue;
                if (all.Exists(o => Crowded(o, at, room))) continue;
                all.Add(new Lying { Kind = k, At = at, Yaw = dice.Range(0f, 360f) });
                n++;
            }
            return all;
        }
        /// <summary>How far round its middle it needs for itself.</summary>
        static float Room(Kind k)
        {
            var j = Junk.Of(k);
            var h = j.Stands.w == 1f ? new Vector2(j.Half.x, j.Half.z) : new Vector2(j.Half.x, j.Half.y);
            return h.magnitude + 0.12f;
        }
        static bool Crowded(Lying o, Vector3 at, float room)
        {
            var j = Junk.Of(o.Kind);
            if ((int)o.Kind >= Junk.Long && o.Kind != Kind.Mattress && o.Kind != Kind.Surfboard) return Geo.FlatGap(o.At, at) < Room(o.Kind) + room;
            // Long ones: keep off the whole line.
            Vector3 along = Geo.Ahead(o.Yaw), off = at - o.At;
            float s = Mathf.Clamp(Vector3.Dot(off, along), -j.Half.z, j.Half.z);
            return (off - along * s).magnitude < Mathf.Max(j.Half.x, 0.3f) + room;
        }

        /// <summary>Something that is not long enough by itself.</summary>
        public static Kind Any(ref Dice dice)
        {
            float sum = 0f;
            for (int i = Junk.Long; i < Junk.Kinds; i++) sum += Junk.Of(i).Often;
            float v = dice.Value * sum;
            for (int i = Junk.Long; i < Junk.Kinds; i++) if ((v -= Junk.Of(i).Often) <= 0f) return (Kind)i;
            return Kind.Crate;
        }
    }
}
