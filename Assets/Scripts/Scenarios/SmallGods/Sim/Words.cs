namespace Gods.Sim
{
    /// <summary>What the tiny people come up with.</summary>
    public static class Words
    {
        /// <summary>Bad ideas. The picture and the sound don't care which; the people do.</summary>
        public static readonly string[] Ideas =
        {
            "THE PLANET IS FLAT", "EVERYONE IS A KING", "WORSHIP THE GOOSE", "NO MORE TUESDAYS", "MONEY IS SOUP", "WALK BACKWARDS ONLY", "BAN THE LETTER E", "THE SEA OWES US",
            "SHOES ARE A LIE", "LET'S ALL DIG", "THE MOON IS LISTENING", "STAND VERY STILL", "SLEEP IS THEFT", "TEETH ARE OPTIONAL", "WE ARE THE WEATHER", "HATS FOR THE HILLS",
        };

        static readonly string[] first = { "Little", "Lower", "New", "Old", "Sweet", "Damp", "Holy", "Second", "Distant", "Upper", "Plain", "Quiet" };
        static readonly string[] last = { "Doris", "Pickle", "Gravy", "Morris", "Pudding", "Agnes", "Button", "Norwich", "Biscuit", "Trevor", "Turnip", "Mildred" };

        /// <summary>What their people call it.</summary>
        public static string Planet(int seed, int who)
        {
            var dice = new Dice(seed ^ 0x3a17);
            int a = dice.Below(first.Length), b = dice.Below(last.Length), c = 1 + dice.Below(first.Length - 1), d = 1 + dice.Below(last.Length - 1);
            return who == 0 ? first[a] + " " + last[b] : first[(a + c) % first.Length] + " " + last[(b + d) % last.Length];
        }
    }
}
