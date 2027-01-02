namespace Mart.Sim
{
    /// <summary>Everything the shop sells: twelve departments of four. Art/ExpressLane/goods.py makes them in the same order.</summary>
    public static class Goods
    {
        public const int Each = 4, Departments = 12, Count = Departments * Each;
        /// <summary>The first ones have a wall of their own (see Shop); the rest are stacked somewhere else every time.</summary>
        public const int OnWalls = 4;

        public static readonly string[] Department =
        {
            "Fruit", "Drinks", "Dairy", "Frozen",
            "Breakfast", "Snacks", "Tins", "Pasta", "Bakery", "Household", "Toys", "Pets",
        };

        public static readonly string[] Name =
        {
            "Bananas", "Apples", "Pineapple", "Watermelon",
            "Cola", "Orange juice", "Water", "Lemonade",
            "Milk", "Cheese", "Yoghurt", "Eggs",
            "Ice cream", "Pizza", "Fish fingers", "Peas",
            "Cereal", "Coffee", "Jam", "Pancake mix",
            "Crisps", "Popcorn", "Cookies", "Gummy bears",
            "Tomato soup", "Beans", "Tuna", "Sweetcorn",
            "Spaghetti", "Ketchup", "Hot sauce", "Rice",
            "Bread", "Donuts", "Croissants", "Birthday cake",
            "Toilet paper", "Detergent", "Washing-up liquid", "Light bulbs",
            "Teddy bear", "Rubber duck", "Football", "Robot",
            "Dog food", "Cat food", "Goldfish", "Dog bone",
        };

        public static int Of(int product) => product / Each;
    }
}
