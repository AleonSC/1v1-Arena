using System.Collections.Generic;
using UnityEngine;

namespace Fold.Sim
{
    /// <summary>What a building is made of. Only the picture cares.</summary>
    public enum Skin : byte { Glass, Stone, Brick, Concrete }

    /// <summary>One box with a roof. A tower with a step in it is two of them.</summary>
    public struct Block
    {
        public Vector3 Min, Max;
        public Skin Skin;
        /// <summary>0 to 1, to tell it from its neighbours.</summary>
        public float Look;
        /// <summary>It stands on another block, so its foot can't be seen.</summary>
        public bool OnTop;
        /// <summary>0: an ordinary roof. 1 to 3: a marked one, from the nearest to the farthest.</summary>
        public int Mark;
        /// <summary>Sun-baked: warm air goes up from this roof.</summary>
        public bool Hot;

        public Vector2 Middle => new Vector2((Min.x + Max.x) * 0.5f, (Min.z + Max.z) * 0.5f);
        public Vector2 Size => new Vector2(Max.x - Min.x, Max.z - Min.z);
        public float Top => Max.y;
        public bool Over(float x, float z, float grow = 0f) => x > Min.x - grow && x < Max.x + grow && z > Min.z - grow && z < Max.z + grow;
    }

    /// <summary>
    /// The town below the balcony: another one every round, the same on every machine. x: to the right, z: ahead, away from the
    /// tower. An avenue runs from the foot of the tower down to the harbour, and everything ahead stays low enough to glide over.
    /// </summary>
    public sealed class City
    {
        public const float Avenue = 22f, Lot = 56f, Street = 16f, Pitch = Lot + Street, FirstRow = 30f;
        public const int Rows = 6, RowsBehind = 3, Columns = 4;
        /// <summary>Where the town ends and the water begins.</summary>
        public const float Shore = FirstRow + Rows * Pitch + 8f;
        public const float Side = Avenue * 0.5f + Columns * Pitch;

        /// <summary>The first one is the tower the players stand on.</summary>
        public readonly List<Block> Blocks = new List<Block>();
        /// <summary>Which blocks are the marked roofs, from the nearest to the farthest.</summary>
        public readonly int[] Marks = new int[3];

        // Which blocks touch each square of the map, so that a plane needn't look at all of them.
        const float Cell = 16f;
        const int Wide = 40, Deep = 48;
        readonly List<int>[] map = new List<int>[Wide * Deep];
        static readonly List<int> nothing = new List<int>();

        public City(int seed)
        {
            var dice = new Dice(seed, 1);
            Blocks.Add(new Block { Min = new Vector3(-16f, 0f, -34f), Max = new Vector3(16f, Rules.Floor + 14f, 0f), Skin = Skin.Stone, Look = 0.5f });
            for (int row = -RowsBehind; row < Rows; row++)
                for (int side = -1; side <= 1; side += 2)
                    for (int col = 0; col < Columns; col++)
                    {
                        float z = FirstRow + row * Pitch, x = Avenue * 0.5f + col * Pitch, wide = Lot;
                        if (row == -1 && col == 0) { x += 18f; wide -= 18f; } // the players' tower is in between
                        Fill(ref dice, row, col, side, side > 0 ? x : -x - wide, z, wide);
                    }
            Mark(ref dice);
            for (int i = 0; i < Blocks.Count; i++)
            {
                var b = Blocks[i];
                for (int x = Across(b.Min.x - 8f); x <= Across(b.Max.x + 8f); x++)
                    for (int z = Along(b.Min.z - 8f); z <= Along(b.Max.z + 8f); z++)
                        (map[z * Wide + x] ??= new List<int>()).Add(i);
            }
        }

        static int Across(float x) => Mathf.Clamp((int)(x / Cell + Wide * 0.5f), 0, Wide - 1);
        static int Along(float z) => Mathf.Clamp((int)((z + 240f) / Cell), 0, Deep - 1);
        /// <summary>The blocks less than 8 metres from this spot, and maybe a few more.</summary>
        public List<int> Near(float x, float z) => map[Along(z) * Wide + Across(x)] ?? nothing;

        /// <summary>How high it may be built here: under the way a fair plane comes down, and higher out to the sides.</summary>
        static float Roof(ref Dice dice, int row, int col)
        {
            if (row < 0) return dice.Roll(46f, 128f) * (col == 0 && row == -1 ? 0.75f : 1f);
            float line = 78f - row * 12.5f; // what is left of the height at the front of this row
            float k = dice.Roll();
            if (col == 0) return Mathf.Max(9f, line * (0.26f + 0.46f * k));
            if (col == 1) return Mathf.Max(11f, line * (0.36f + 0.62f * k * k) + 4f);
            return Mathf.Max(14f, 34f + 74f * k * k - row * 2.5f);
        }

        /// <summary>One lot between the streets: a single big building, two, or four.</summary>
        void Fill(ref Dice dice, int row, int col, int side, float x, float z, float wide)
        {
            float k = dice.Roll();
            int across = wide < Lot ? 1 : k < 0.24f ? 1 : 2, along = k < 0.24f ? 1 : k < 0.56f ? 1 : 2;
            if (across == 2 && along == 1 && dice.Roll() < 0.5f && wide == Lot) { across = 1; along = 2; }
            float gap = 2.5f, w = (wide - gap * (across - 1)) / across, d = (Lot - gap * (along - 1)) / along;
            for (int i = 0; i < across; i++)
                for (int j = 0; j < along; j++)
                {
                    float high = Roof(ref dice, row, col), in1 = dice.Roll(0f, 2.5f), in2 = dice.Roll(0f, 2.5f);
                    var min = new Vector3(x + i * (w + gap) + in1, 0f, z + j * (d + gap) + in2);
                    var max = new Vector3(x + i * (w + gap) + w - in2, high, z + j * (d + gap) + d - in1);
                    Raise(ref dice, min, max, row);
                }
        }

        void Raise(ref Dice dice, Vector3 min, Vector3 max, int row)
        {
            float high = max.y;
            var skin = high > 62f ? (dice.Roll() < 0.62f ? Skin.Glass : Skin.Concrete) : (Skin)dice.Pick(4);
            float look = dice.Roll();
            // Some of the tall ones have a step.
            if (high > 38f && dice.Roll() < 0.42f)
            {
                float step = high * dice.Roll(0.45f, 0.72f), cut = dice.Roll(4f, 7f);
                Blocks.Add(new Block { Min = min, Max = new Vector3(max.x, step, max.z), Skin = skin, Look = look });
                Blocks.Add(new Block { Min = new Vector3(min.x + cut, step, min.z + cut), Max = new Vector3(max.x - cut, high, max.z - cut), Skin = skin, Look = look, OnTop = true });
            }
            else Blocks.Add(new Block { Min = min, Max = max, Skin = skin, Look = look });
        }

        /// <summary>One marked roof in each third of the way, and a few roofs that the sun has warmed.</summary>
        void Mark(ref Dice dice)
        {
            float[] from = { 100f, 205f, 300f }, to = { 190f, 290f, 400f };
            int last = 0;
            for (int m = 0; m < 3; m++)
            {
                int best = -1;
                float most = -1f;
                for (int i = 1; i < Blocks.Count; i++)
                {
                    var b = Blocks[i];
                    var at = b.Middle;
                    if (at.y < from[m] || at.y > to[m] || Mathf.Abs(at.x) > 95f || Mathf.Min(b.Size.x, b.Size.y) < 21f || Stepped(i)) continue;
                    // Not all three on the same side, not in the shadow of a taller neighbour, and otherwise by chance.
                    float likes = dice.Roll() - (Mathf.Sign(at.x) == last ? 0.45f : 0f) - Mathf.Max(0f, Before(b) - b.Top) * 0.03f;
                    if (best < 0 || likes > most) { best = i; most = likes; }
                }
                if (best < 0) best = 1 + m;
                var pick = Blocks[best];
                pick.Mark = m + 1;
                Blocks[best] = pick;
                Marks[m] = best;
                last = (int)Mathf.Sign(pick.Middle.x);
            }
            for (int n = 0, tries = 0; n < 6 && tries < 600; tries++)
            {
                int i = 1 + dice.Pick(Blocks.Count - 1);
                var b = Blocks[i];
                if (b.Hot || b.Mark > 0 || b.Middle.y < 40f + 55f * n || b.Middle.y > 110f + 55f * n || Mathf.Abs(b.Middle.x) > 78f || b.Size.x * b.Size.y < 560f || Stepped(i)) continue;
                b.Hot = true;
                Blocks[i] = b;
                n++;
            }
        }

        /// <summary>Another block stands on this one.</summary>
        public bool Stepped(int i) => i + 1 < Blocks.Count && Blocks[i + 1].OnTop;

        /// <summary>How high the tallest one is on the way here from the balcony.</summary>
        float Before(in Block b)
        {
            float most = 0f;
            var to = b.Middle;
            float far = b.Min.z - 6f;
            foreach (var o in Blocks)
                for (float z = Mathf.Max(o.Min.z, FirstRow); z < o.Max.z && z < far; z += 8f)
                    if (far - z < 40f && o.Over(to.x * z / to.y, z)) most = Mathf.Max(most, o.Top - (far - z) * 0.22f);
            return most;
        }
    }
}
