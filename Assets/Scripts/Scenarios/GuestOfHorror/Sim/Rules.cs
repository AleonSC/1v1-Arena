namespace Manor.Sim
{
    /// <summary>What the house can play, in the order of its hand.</summary>
    public enum Card { Butler, Hound, Cook, Snare, Gift, Lock, Dark, Angle }

    /// <summary>What a card needs: a place on the floor for a monster or a trap, a door, or nothing.</summary>
    public enum Aim { Foe, Trap, Door, Now }

    public sealed class Deal
    {
        public readonly string Name, Says;
        /// <summary>In dread, and seconds until this one is back.</summary>
        public readonly int Cost;
        public readonly float Back;
        public readonly Aim Aim;
        public Deal(string name, int cost, float back, Aim aim, string says) { Name = name; Cost = cost; Back = back; Aim = aim; Says = says; }
    }

    public sealed class Breed
    {
        public readonly float Hp, Speed, Hurts, Reach, Windup, Rest, Rise;
        public Breed(float hp, float speed, float hurts, float reach, float windup, float rest, float rise) { Hp = hp; Speed = speed; Hurts = hurts; Reach = reach; Windup = windup; Rest = rest; Rise = rise; }
    }

    /// <summary>The numbers of Guest of Horror. Metres, seconds, and a guest is well at 100.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;
        /// <summary>How long a guest has until midnight, and how long the two look at the end of the first visit before they swap.</summary>
        public const float Seconds = 270f, Between = 6f;

        // ---- the guest
        public const int Keys = 3, Ammo = 8, Box = 4, Boxes = 4, Tonics = 2;
        public const float Hp = 100f, Tonic = 45f;
        public const float Walk = 1.7f, Run = 3.1f, Back = 1.05f;
        /// <summary>How long it takes to search something, to go through a door, until the next shot, to unlock the front door, to undo a snare.</summary>
        public const float Search = 1.7f, Door = 1.5f, Shot = 0.62f, Exit = 2.6f, Disarm = 1.1f, Drink = 0.9f;
        /// <summary>A snare holds this long, and every tug takes this much off.</summary>
        public const float Snare = 2.6f, Tug = 0.32f;
        public const float SnareHurts = 10f, GiftHurts = 22f;
        /// <summary>The candle in the sewing room: as long as it burns nothing gets in, and it heals up to half.</summary>
        public const float Candle = 30f, Heals = 2.5f, HealsTo = 50f;

        /// <summary>A clock strikes this long after they came in or found a key, and says which room the next one is in.</summary>
        public const float Chime = 8f;

        // ---- the house
        /// <summary>Dread to start with, the most there can be, seconds for each, and how much faster it comes with every key that is gone.</summary>
        public const float Dread = 4f, Most = 10f, Every = 3.6f, PerKey = 0.14f;
        public const int PerRoom = 3, Foes = 16, Traps = 12;
        /// <summary>How long a bolt holds, the lights are out, the guest sees what the house sees, and it takes to get to another room.</summary>
        public const float Lock = 12f, Dark = 16f, Angle = 7f, Hop = 0.45f;

        public static readonly Deal[] Deck =
        {
            new Deal("Butler", 2, 7f, Aim.Foe, "Slow. Grabs."),
            new Deal("Hound", 3, 12f, Aim.Foe, "Fast, frail. Lunges."),
            new Deal("Cook", 7, 45f, Aim.Foe, "Follows through doors."),
            new Deal("Snare", 2, 9f, Aim.Trap, "Holds them in place."),
            new Deal("Gift", 2, 15f, Aim.Trap, "Glints like a key. Bites."),
            new Deal("Lock", 2, 13f, Aim.Door, "Bolts a door, 12 s."),
            new Deal("Lights out", 3, 24f, Aim.Now, "This room, 16 s."),
            new Deal("New angle", 1, 9f, Aim.Now, "They see your shot, 7 s."),
        };

        /// <summary>The butler, the hound and the cook.</summary>
        public static readonly Breed[] Breeds =
        {
            new Breed(3f, 1.15f, 20f, 1f, 0.55f, 1.5f, 1.7f),
            new Breed(2f, 3.5f, 16f, 1.5f, 0.42f, 1.7f, 1.5f),
            new Breed(10f, 1.45f, 34f, 1.35f, 0.8f, 2f, 2.8f),
        };
    }
}
