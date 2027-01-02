using System.Collections.Generic;

namespace Ends.Sim
{
    /// <summary>What a thing is, for those who look at it. The order is that of the models in Art/LooseEnds/props.py.</summary>
    public enum Shape { Pouch, Can, Mug, Jar, Wrench, Laptop, Sample, Box, Bag, Plug }

    /// <summary>
    /// The words on things and on where they go. They come in pairs that are easily mixed up, and that is the game. Art/LooseEnds/labels.py
    /// paints them, in this order.
    /// </summary>
    public static class Labels
    {
        public static readonly string[] Word =
        {
            "SOUP", "SOAP", "BEANS", "BEAMS", "BOB", "ROB", "HAM", "JAM",          // galley
            "6", "9", "LAUNCH", "LUNCH", "MOLD", "GOLD", "MICE", "DICE",           // lab
            "TRASH", "STASH", "PARTS", "PARTY", "SOCKS", "ROCKS", "WATER", "WAFER", // cargo
            "B8", "8B", "88", "BB", "M1", "1M", "W1", "1W", "S5", "5S", "55", "SS", "E3", "3E", "33", "EE", // cables
        };
        static readonly Shape[] shapes = { Shape.Pouch, Shape.Can, Shape.Mug, Shape.Jar, Shape.Wrench, Shape.Laptop, Shape.Sample, Shape.Box };

        public const int FirstLab = 8, FirstCargo = 16, FirstCable = 24;

        public static Shape Of(int label) => label < FirstCargo ? shapes[label / 2] : label < FirstCable ? Shape.Bag : Shape.Plug;
        /// <summary>The one it's easily taken for.</summary>
        public static int Twin(int label) => label ^ 1;

        /// <summary>
        /// Deals out the labels for a round. slots: what is written at every slot. things: the same for every thing. The thing with a
        /// slot's label is the one that belongs there. Two ports stay without a cable.
        /// </summary>
        public static void Deal(int seed, int[] slots, int[] things)
        {
            var dice = new Dice(seed);
            var pairs = new List<int>();
            void Pick(int first, int of, int want, List<int> into)
            {
                var all = new List<int>();
                for (int i = 0; i < of; i++) all.Add(first + 2 * i);
                dice.Mix(all);
                for (int i = 0; i < want; i++) { into.Add(all[i]); into.Add(all[i] + 1); }
            }
            int thing = 0, slot = 0;
            for (int room = 0; room < 2; room++)
            {
                pairs.Clear();
                Pick(room * FirstLab, 4, 3, pairs);
                foreach (int label in pairs) things[thing++] = label;
                dice.Mix(pairs);
                foreach (int label in pairs) slots[slot++] = label;
            }
            var sets = new List<int> { 0, 1, 2, 3 };
            dice.Mix(sets);
            for (int panel = 0; panel < 2; panel++)
            {
                var four = new List<int>();
                for (int i = 0; i < 4; i++) four.Add(FirstCable + sets[panel] * 4 + i);
                dice.Mix(four);
                foreach (int label in four) slots[slot++] = label;
                dice.Mix(four);
                for (int i = 0; i < 3; i++) things[thing++] = four[i];
            }
            pairs.Clear();
            Pick(FirstCargo, 4, 3, pairs);
            foreach (int label in pairs) things[thing++] = label;
            dice.Mix(pairs);
            foreach (int label in pairs) slots[slot++] = label;
        }
    }

    /// <summary>Luck that comes out the same everywhere: the joiner of an online game rolls the same as the host.</summary>
    public struct Dice
    {
        uint state;
        public Dice(int seed) { state = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (state == 0) state = 1; for (int i = 0; i < 3; i++) Next(); }
        uint Next() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state; }
        /// <summary>0 up to, but not including, n.</summary>
        public int Below(int n) => (int)(Next() >> 8) % n;
        public float Any(float from, float to) => from + (to - from) * ((Next() >> 8) / 16777216f);
        public void Mix(List<int> all) { for (int i = all.Count - 1; i > 0; i--) { int k = Below(i + 1); int was = all[i]; all[i] = all[k]; all[k] = was; } }
    }
}
