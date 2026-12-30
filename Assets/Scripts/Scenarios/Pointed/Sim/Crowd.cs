using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Pointed.Sim
{
    /// <summary>One visitor. Where they are at any time follows from this alone.</summary>
    public sealed class Visitor
    {
        /// <summary>Where they stand, in centimetres, or where their stroll begins.</summary>
        public int X, Z;
        /// <summary>Which way they look, in radians: 0 is along z, and more is to the right.</summary>
        public float Face;
        public Look Look;
        /// <summary>How tall, next to a figure of two metres. Where in their step or their sway they are, how fast they stroll, and whether they have an arm up.</summary>
        public float Size, Mood, Pace;
        public bool Waves;
        /// <summary>The corners of the round they walk, over and over, and how far it is to each. Null: they stand.</summary>
        public Vector2[] Way;
        public float[] Far;
        public float Long;

        /// <summary>Somewhere along their round.</summary>
        Vector2 Along(float s)
        {
            s = Mathf.Repeat(s, Long);
            int i = Far.Length - 1;
            while (i > 0 && Far[i] > s) i--;
            Vector2 a = Way[i], b = Way[(i + 1) % Way.Length];
            float long_ = (i + 1 < Far.Length ? Far[i + 1] : Long) - Far[i];
            return a + (b - a) * ((s - Far[i]) / long_);
        }

        /// <summary>Where they are after so many seconds, which way they look, and how far they have walked.</summary>
        public Vector2 At(float time, out float face, out float walked)
        {
            if (Way == null)
            {
                face = Face + Mathf.Sin(time * 0.4f + Mood) * 0.25f;
                walked = 0f;
                return new Vector2(X * 0.01f, Z * 0.01f);
            }
            const float round = 0.6f; // that's how they go round their corners
            walked = Rules.Stroll * Pace * time;
            float s = Mood + walked;
            Vector2 a = Along(s - round), b = Along(s + round);
            face = Mathf.Atan2(b.x - a.x, b.y - a.y);
            return (a + b) * 0.5f;
        }

        public Vector2 At(float time) => At(time, out _, out _);
    }

    /// <summary>
    /// Everybody in the hall, and where the tickets hang. All of it follows from one number, so only that goes over the line. It is
    /// worked out in whole centimetres: two different computers must not disagree about a single visitor.
    /// </summary>
    public sealed class Crowd
    {
        public readonly int Seed;
        public readonly List<Visitor> All = new List<Visitor>();
        public readonly Vector2[] Tickets = new Vector2[Rules.Tickets];
        public readonly Look Wanted;
        public readonly Vector2 Start;
        /// <summary>Those who look nearly like the one who is looked for.</summary>
        public readonly int[] Lookalikes = new int[Rules.Lookalikes];

        const int Cell = 100, Cells = 90;
        readonly List<int>[] cells = new List<int>[Cells * Cells];

        static Crowd last;
        /// <summary>The crowd with this number. The latest is kept: a follower needs it twice.</summary>
        public static Crowd Of(int seed) { var c = last; return c != null && c.Seed == seed ? c : last = new Crowd(seed); }

        Crowd(int seed)
        {
            Seed = seed;
            var dice = new Dice(seed);
            const int reach = (int)(Rules.Crowd * 100f), apart = (int)(Rules.Apart * 100f);
            void Place(int slack, out int x, out int z)
            {
                do { x = dice.Next(reach * 2 + 1) - reach; z = dice.Next(reach * 2 + 1) - reach; } while (!Hall.Inside(x, z) || !Hall.Free(x, z, slack));
            }
            float Part() => dice.Next(10000) * 0.0001f;

            Wanted = Look.Wanted[dice.Next(Look.Wanted.Length)];
            for (int i = 0; i < 9000 && All.Count < Rules.Visitors; i++)
            {
                Place(40, out int x, out int z);
                if (Hall.OnAisle(x, z) && dice.Next(100) < 72 || Crowded(x, z, apart)) continue;
                var p = new Visitor { X = x, Z = z, Face = Part() * 2f * Mathf.PI, Size = 0.84f + Part() * 0.14f, Mood = Part() * 9f, Pace = 0.8f + Part() * 0.5f };
                p.Waves = dice.Next(100) < 6;
                foreach (var s in Hall.Sights)
                    if (Mathf.Abs(x - s.X) < s.Wide && Mathf.Abs(z - s.Z) < s.Deep)
                    {
                        if (dice.Next(4) > 0) p.Face = Mathf.Atan2(s.X - x, s.Z - z) + (Part() - 0.5f) * 0.8f;
                        break;
                    }
                if (dice.Next(Rules.Strollers) == 0) Round(p, dice);
                do p.Look = Look.Any(dice); while (p.Look.Same(Wanted));
                int cell = At(x) + At(z) * Cells;
                (cells[cell] ??= new List<int>()).Add(All.Count);
                All.Add(p);
            }
            var nearly = Wanted.Nearly();
            for (int i = 0; i < Lookalikes.Length; i++) All[Lookalikes[i] = i * (All.Count / Lookalikes.Length) + dice.Next(All.Count / Lookalikes.Length)].Look = nearly[i % nearly.Length];

            for (int n = 0, tries = 0; n < Tickets.Length;)
            {
                Place(100, out int x, out int z);
                var at = new Vector2(x * 0.01f, z * 0.01f);
                long gap = tries++ < 2000 ? 900 : 300;
                bool alone = true;
                for (int i = 0; i < n; i++) { long dx = Mathf.RoundToInt(Tickets[i].x * 100f) - x, dz = Mathf.RoundToInt(Tickets[i].y * 100f) - z; if (dx * dx + dz * dz < gap * gap) alone = false; }
                if (alone) Tickets[n++] = at;
            }
            Place(100, out int hx, out int hz);
            Start = new Vector2(hx * 0.01f, hz * 0.01f);
        }

        static int At(int cm) => Mathf.Clamp((cm + Cells * Cell / 2) / Cell, 0, Cells - 1);

        bool Crowded(int x, int z, int apart)
        {
            for (int v = Mathf.Max(0, At(z) - 1); v <= Mathf.Min(Cells - 1, At(z) + 1); v++)
                for (int u = Mathf.Max(0, At(x) - 1); u <= Mathf.Min(Cells - 1, At(x) + 1); u++)
                {
                    var here = cells[u + v * Cells];
                    if (here == null) continue;
                    foreach (int i in here) { long dx = All[i].X - x, dz = All[i].Z - z; if (dx * dx + dz * dz < apart * apart) return true; }
                }
            return false;
        }

        /// <summary>Four corners to walk round, with nothing in between.</summary>
        static void Round(Visitor p, Dice dice)
        {
            const int slack = 90, corners = 4;
            var way = new int[corners * 2];
            way[0] = p.X; way[1] = p.Z;
            if (!Hall.Free(p.X, p.Z, slack)) return;
            int n = 1;
            for (int tries = 0; n < corners && tries < 60; tries++)
            {
                int x = way[n * 2 - 2] + dice.Next(1801) - 900, z = way[n * 2 - 1] + dice.Next(1801) - 900;
                long dx = x - way[n * 2 - 2], dz = z - way[n * 2 - 1], ex = x - way[0], ez = z - way[1];
                if (dx * dx + dz * dz < 300 * 300 || ex * ex + ez * ez < 300 * 300 || !Hall.Inside(x, z) || !Hall.Clear(way[n * 2 - 2], way[n * 2 - 1], x, z, slack)) continue;
                if (n == corners - 1 && !Hall.Clear(x, z, way[0], way[1], slack)) continue;
                way[n * 2] = x; way[n * 2 + 1] = z; n++;
            }
            if (n < corners) return; // then they stand
            p.Way = new Vector2[corners]; p.Far = new float[corners];
            for (int i = 0; i < corners; i++) p.Way[i] = new Vector2(way[i * 2] * 0.01f, way[i * 2 + 1] * 0.01f);
            for (int i = 0; i < corners; i++) { p.Far[i] = p.Long; p.Long += (p.Way[(i + 1) % corners] - p.Way[i]).magnitude; }
            p.Mood = 0f; // at first they are where they were put
            p.Waves = false;
        }
    }
}
