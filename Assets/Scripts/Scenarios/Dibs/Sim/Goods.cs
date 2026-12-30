namespace Dibs.Sim
{
    /// <summary>What there is on the shelves that is of any use. The order is that of the pictures and models, too.</summary>
    public enum Good { Melon, Milk, Drink, Umbrella, Bread, Balloons, Key, Aerial }

    public static class Goods
    {
        public const int Kinds = 8;
        public static readonly string[] Names = { "Melon", "Milk", "Energy drink", "Umbrella", "Bread", "Balloons", "Spare key", "TV aerial" };
        /// <summary>What it does, in as few words as there is time for.</summary>
        public static readonly string[] Does = { "Knocks them over", "Slippery behind you", "Run faster", "Blocks one hit", "Geese chase them", "Float over it all", "Locks them out", "Lightning hits them" };
    }

    /// <summary>One of them, and where it is.</summary>
    public struct Item
    {
        public Good Kind;
        /// <summary>Who has it, or -1: it lies there. 2: it is used up.</summary>
        public int By;
        public UnityEngine.Vector2 Pos;
        /// <summary>On the floor, because somebody has dropped it, and not on a shelf.</summary>
        public bool Floor;
    }
}
