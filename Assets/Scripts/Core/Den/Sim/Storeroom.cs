using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>Something that's kept in the basement, in the box it came in. At: on the plan (Floor.Under). Up: what it stands on, from the ground up in here.</summary>
    public struct Kept
    {
        public int Piece;
        public Vector2 At;
        public float Up, Turn;
        /// <summary>Half of how wide and how deep it is, and how high.</summary>
        public Vector2 Half;
        public float High;
        /// <summary>A rug or a poster, rolled up: it leans against the wall by this many degrees. 0: a box.</summary>
        public float Lean;
        /// <summary>It's on the floor or on something that is, and not on a shelf.</summary>
        public bool Low;

        public string Name => Furniture.All[Piece].Name;
    }

    /// <summary>
    /// Whatever they've bought for the bedroom and don't use is in the basement: in boxes on the shelves, and in piles on the floor around them.
    /// Everything always has the same place, so there's a gap where something's in use. Only what's on top of something else comes down when that goes.
    /// </summary>
    public static class Storeroom
    {
        /// <summary>How deep the boxes are: on the shelves, and in the piles.</summary>
        const float OnShelf = 0.46f, InPile = 0.48f;
        const float Long = 2.18f;

        struct Box { public string Name; public float Wide, High; }
        static Box B(string name, float wide, float high) => new Box { Name = name, Wide = wide, High = high };

        /// <summary>Boxes on top of each other, from the bottom up. At: the middle of the back of it.</summary>
        sealed class Stack
        {
            public Vector2 At;
            public float Turn, Up, Deep, Lean;
            public bool Low;
            public Box[] Boxes;
        }

        static readonly List<Stack> stacks = Places();

        static List<Stack> Places()
        {
            var all = new List<Stack>();
            // A shelf in one of the racks, from the ground up. Each of its places is one box, or a few that lie on top of each other.
            void Shelf(float x, float z, float turn, float up, params Box[][] row)
            {
                float room = Long - 0.04f;
                foreach (var s in row) room -= Widest(s);
                float gap = room / (row.Length + 1), at = -Long / 2f + 0.02f;
                foreach (var s in row)
                {
                    at += gap + Widest(s) / 2f;
                    all.Add(new Stack { At = new Vector2(x, z) + Floor.Turned(new Vector2(at, 0.05f), turn), Turn = turn, Up = up, Deep = OnShelf, Boxes = s });
                    at += Widest(s) / 2f;
                }
            }
            void Pile(float x, float z, float turn, params Box[] boxes) => all.Add(new Stack { At = new Vector2(x, z), Turn = turn, Deep = InPile, Low = true, Boxes = boxes });
            void Roll(string name, float x, float z, float round, float high, float lean) => all.Add(new Stack { At = new Vector2(x - round, z), Turn = 90f, Deep = round * 2f, Low = true, Lean = lean, Boxes = new[] { B(name, round * 2f, high) } });
            Box[] One(string name, float wide, float high) => new[] { B(name, wide, high) };

            float fx = -7.72f, fz = 2.66f - Floor.Under;
            Shelf(fx, fz, 180f, 0.14f, One("Chest of Drawers", 0.80f, 0.46f), One("Cabin Bed", 1.10f, 0.36f));
            Shelf(fx, fz, 180f, 0.74f, One("Stereo Tower", 0.78f, 0.47f), One("Home Computer", 0.56f, 0.45f), One("Swivel Chair", 0.50f, 0.46f));
            Shelf(fx, fz, 180f, 1.30f, One("Desk Lamp", 0.32f, 0.40f), One("Neon Sign", 0.80f, 0.38f), One("Mega Lava Lamp", 0.27f, 0.45f), One("Mini Hoop", 0.48f, 0.40f));
            Shelf(fx, fz, 180f, 1.84f, One("Pocket Pet", 0.26f, 0.26f), One("Wall Shelf", 0.80f, 0.22f), One("Space Egg", 0.26f, 0.26f));
            float rx = -5.34f, rz = 1.24f - Floor.Under;
            Shelf(rx, rz, 270f, 0.14f, One("Race Car Bed", 1.20f, 0.42f), One("Guitar and Amp", 0.62f, 0.48f));
            Shelf(rx, rz, 270f, 0.74f, One("Round Window", 0.76f, 0.46f), One("Telescope", 0.86f, 0.32f));
            Shelf(rx, rz, 270f, 1.30f, new[] { B("Dog Bone 500", 0.90f, 0.17f), B("Thunder Oval", 0.80f, 0.17f) }, One("Grand Prix Set", 0.96f, 0.22f));
            Shelf(rx, rz, 270f, 1.84f, One("Crazy Eight", 0.88f, 0.20f));

            Pile(-6.24f, 2.64f - Floor.Under, 180f, B("Giant Teddy", 0.60f, 0.88f), B("String Lights", 0.44f, 0.26f));
            Pile(-5.36f, -0.50f - Floor.Under, 270f, B("Drum Kit", 0.92f, 0.70f), B("Bean Bag Chair", 0.74f, 0.50f));
            Pile(-5.38f, -1.52f - Floor.Under, 270f, B("Toy Chest", 0.84f, 0.46f), B("Nightstand", 0.56f, 0.44f));
            Pile(-10.32f, 0.86f - Floor.Under, 90f, B("Window Nook", 1.24f, 0.40f), B("Reading Nook", 1.14f, 0.38f), B("Homework Desk", 1.06f, 0.24f), B("Bookcase", 0.92f, 0.28f));
            all.Add(new Stack { At = new Vector2(-10.30f, -1.72f - Floor.Under), Turn = 90f, Deep = 0.92f, Low = true, Boxes = One("Vector Sector Cabinet", 0.98f, 1.68f) });
            Roll("Shag Rug", -10.21f, -0.92f - Floor.Under, 0.135f, 1.62f, 4f);
            Roll("Checkerboard Rug", -10.23f, -0.62f - Floor.Under, 0.095f, 1.34f, 5f);
            Roll("Monster Poster", -10.29f, -0.38f - Floor.Under, 0.042f, 0.92f, 4f);
            return all;
        }

        static float Widest(Box[] s) { float w = 0f; foreach (var b in s) w = Mathf.Max(w, b.Wide); return w; }

        /// <summary>A bit for each piece that's theirs and isn't in the room. What's done to the room itself can't be put away, and neither can the closet.</summary>
        public static ulong Of(Nest nest, Func<int, bool> owns)
        {
            ulong kept = 0;
            for (int i = 0; i < Furniture.All.Length; i++) if (i != Furniture.Closet && Furniture.All[i].Goes != Goes.Work && owns(i) && nest.Where(i) < 0) kept |= 1ul << i;
            return kept;
        }

        /// <summary>Where all of it is.</summary>
        public static List<Kept> Lay(ulong kept)
        {
            var list = new List<Kept>();
            foreach (var s in stacks)
            {
                float up = s.Up;
                foreach (var b in s.Boxes)
                {
                    int piece = Furniture.Find(b.Name);
                    if (piece < 0 || (kept >> piece & 1) == 0) continue;
                    // Nobody puts a box down quite straight.
                    float a = Mathf.Sin(piece * 12.9f), c = Mathf.Sin(piece * 7.3f), askew = s.Lean > 0f || b.High > 1.5f ? 0f : s.Low ? (a < 0f ? -1f : 1f) * (3f + 5f * Mathf.Abs(c)) : 2.2f * a;
                    float side = s.Low && up > s.Up ? 0.05f * c : s.Low ? 0f : 0.01f * c;
                    list.Add(new Kept { Piece = piece, At = s.At + Floor.Turned(new Vector2(side, s.Deep / 2f), s.Turn), Up = up, Turn = s.Turn + askew, Half = new Vector2(b.Wide, s.Deep) / 2f, High = b.High, Lean = s.Lean, Low = s.Low });
                    up += b.High + 0.002f;
                }
            }
            return list;
        }

        /// <summary>What there is to walk round: whatever stands on the floor. The shelves are always there, see Floor.CellarThings.</summary>
        public static Placed[] Piles(ulong kept)
        {
            var list = new List<Placed>();
            foreach (var k in Lay(kept)) if (k.Low && k.Up < 0.9f) list.Add(new Placed { Name = k.Name, At = k.At, Half = k.Half, Turn = k.Turn, High = k.High, Round = k.Lean > 0f });
            return list.ToArray();
        }

        /// <summary>For Art/Den/basement.py, which makes the boxes: how wide, how high and how deep each of them is, how far it leans if it's a roll, and where it is with everything there.</summary>
        public static string Json()
        {
            string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            return "{" + string.Join(",", Lay(~0ul).ConvertAll(k => $"\n  \"{k.Name}\": [{N(k.Half.x * 2f)}, {N(k.High)}, {N(k.Half.y * 2f)}, {N(k.Lean)}, {N(k.At.x)}, {N(k.At.y + Floor.Under)}, {N(k.Up)}, {N(k.Turn)}]")) + "\n }";
        }
    }
}
