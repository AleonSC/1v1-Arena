using System.Collections.Generic;
using UnityEngine;

namespace Pointed.Sim
{
    /// <summary>
    /// What is in the way in the hall: round things and square ones. What they look like is in PointedOut/HallShape.cs, which has them in the
    /// same places. In centimetres, so that both machines put exactly the same crowd between them.
    /// </summary>
    public static class Hall
    {
        public struct Block
        {
            /// <summary>The middle. Round: how far it goes from there. Otherwise half as wide, and half as deep.</summary>
            public int X, Z, Round, Wide, Deep;

            public bool Hits(int x, int z, int slack)
            {
                long dx = x - X, dz = z - Z;
                if (Round > 0) return dx * dx + dz * dz < (long)(Round + slack) * (Round + slack);
                return dx < Wide + slack && -dx < Wide + slack && dz < Deep + slack && -dz < Deep + slack;
            }
        }

        public static readonly Block[] Blocks = All();
        /// <summary>The carpets, which people keep half free: across or along, where, and half as wide.</summary>
        public static readonly (bool Along, int At, int Half)[] Aisles = { (true, 1750, 260), (false, -1550, 260), (true, -2400, 220), (false, 2200, 220) };
        /// <summary>What most people nearby look at: x, z, and how far away they still do, across and along.</summary>
        public static readonly (int X, int Z, int Wide, int Deep)[] Sights = { (-300, 300, 1900, 1700), (2700, -2400, 1500, 1500), (-800, -2400, 1200, 1200), (2500, 300, 1300, 1300), (-3100, 2100, 1400, 1400) };

        static Block[] All()
        {
            var all = new List<Block>();
            void Square(int x, int z, int wide, int deep) => all.Add(new Block { X = x, Z = z, Wide = wide / 2, Deep = deep / 2 });
            void Round(int x, int z, int round) => all.Add(new Block { X = x, Z = z, Round = round });
            // The stage and its torches
            Square(-300, 300, 2480, 2080);
            Round(920, -720, 90); Round(920, 300, 90); Round(-300, -720, 90); Round(-1500, -720, 90); Round(920, 1300, 90);
            // The duck, the robot, the merry-go-round, the ice cream van
            Round(-920, -2400, 260); Round(-660, -2400, 260);
            Square(2500, 300, 260, 660);
            Round(2700, -2400, 550);
            Square(730, -2500, 700, 340);
            // Stalls
            foreach (int x in new[] { -500, 0, 500, 1000 }) Square(x, 2900, 490, 290);
            foreach (int z in new[] { 700, 200, -300 }) Square(-3100, z, 290, 490);
            foreach (int x in new[] { 2200, 2700, 3200 }) Square(x, 1600, 490, 290);
            // Curtains
            Square(-1900, -1100, 900, 90); Square(1260, 2000, 90, 900); Square(1300, -2400, 90, 1070); Square(2950, -1050, 1240, 90);
            Square(300, -3200, 1240, 90); Square(-2900, -2500, 90, 900); Square(-1200, 3300, 1070, 90);
            // Tables
            Round(-1850, -2700, 140); Round(-2200, -3100, 140); Round(-1700, -3300, 140); Round(-2050, -2250, 140); Round(3600, -300, 140); Round(3300, -600, 140); Round(3700, 600, 140);
            // The legs of the flying saucer, the arcade, the signs
            Round(-2880, 2100, 50); Round(-3210, 1909, 50); Round(-3210, 2290, 50);
            Square(3220, 2470, 190, 1100);
            Round(1400, -1060, 60); Round(2140, -1200, 60); Round(-1300, -1940, 60); Round(2100, 900, 60); Round(-2060, 900, 60);
            return all.ToArray();
        }

        /// <summary>Is there room there? slack: how far from everything.</summary>
        public static bool Free(int x, int z, int slack)
        {
            foreach (var b in Blocks) if (b.Hits(x, z, slack)) return false;
            return true;
        }

        /// <summary>Inside the edge of the crowd: a square with round corners.</summary>
        public static bool Inside(int x, int z)
        {
            const long c = (long)(Rules.Crowd * 100f);
            long a = Mathf.Abs(x), b = Mathf.Abs(z);
            return a * a * a + b * b * b < c * c * c;
        }

        public static bool OnAisle(int x, int z)
        {
            foreach (var a in Aisles) if (Mathf.Abs((a.Along ? x : z) - a.At) < a.Half) return true;
            return false;
        }

        /// <summary>Straight from one place to the other without bumping into anything.</summary>
        public static bool Clear(int x, int z, int u, int v, int slack)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(u - x), Mathf.Abs(v - z)) / 30);
            for (int i = 0; i <= steps; i++) if (!Free(x + (u - x) * i / steps, z + (v - z) * i / steps, slack)) return false;
            return true;
        }

        /// <summary>Whoever is inside something is put beside it. In metres.</summary>
        public static Vector2 Out(Vector2 at, float slack)
        {
            foreach (var b in Blocks)
            {
                float dx = at.x - b.X * 0.01f, dz = at.y - b.Z * 0.01f;
                if (b.Round > 0)
                {
                    float far = Mathf.Sqrt(dx * dx + dz * dz), into = b.Round * 0.01f + slack - far;
                    if (into <= 0f) continue;
                    if (far < 0.001f) { at.x += into; continue; }
                    at.x += dx / far * into; at.y += dz / far * into;
                }
                else
                {
                    float ox = b.Wide * 0.01f + slack - Mathf.Abs(dx), oz = b.Deep * 0.01f + slack - Mathf.Abs(dz);
                    if (ox <= 0f || oz <= 0f) continue;
                    if (ox < oz) at.x += dx < 0f ? -ox : ox; else at.y += dz < 0f ? -oz : oz;
                }
            }
            return at;
        }
    }
}
