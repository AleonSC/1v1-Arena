namespace Split.Sim
{
    public enum Kind : byte { Fighter, Rogue, Wizard, Cleric, Ranger, Goblin, Skeleton, Archer, Mimic, Cube, Dragon }

    /// <summary>Everything somebody can do. What each of them is: Deeds.</summary>
    public enum Act : byte
    {
        None, Sword, Swing, Wind, Dagger, Pocket, Slip, Bolt, Fireball, Blink, Mace, Command, Word, Bow, Snare, Fetch, Shove, Jump, Dash,
        Chop, Rusty, BoneBow, Bite, Engulf, Maw, Breath, Fist,
        /// <summary>These two aren't on the bar: a click on a chest, or on a friend who is down.</summary>
        Open, Help
    }
    public enum Aim : byte { Foe, Rival, Friend, Loot, Point, Self }
    public enum Skill : byte { None, Brawn, Wits, Locks }
    public enum Sort : byte { Coins, Goblet, Gem, Hoard, Crown, Chest }

    /// <summary>So many dice with so many sides, and something on top.</summary>
    public readonly struct Dice
    {
        public readonly int Many, Sides, Plus;
        public Dice(int many, int sides, int plus = 0) { Many = many; Sides = sides; Plus = plus; }
        public bool Any => Many > 0;
        public double Mean => Many * (Sides + 1) / 2.0 + Plus;
        public int Least => Many + Plus;
        public int Most => Many * Sides + Plus;
    }

    /// <summary>The numbers that hold for everybody. Metres and turns.</summary>
    public static class Rules
    {
        /// <summary>How near a blade has to be, and a hand.</summary>
        public const double Reach = 1.9, Near = 1.95;
        /// <summary>On the die, for shooting down from a ledge. Shooting up at one costs as much.</summary>
        public const int High = 2;
        public const double Shove = 3.5, ShoveMore = 1, Slip = 4;
        /// <summary>Health of a hero who was helped up, and the part of it that comes back between two rooms.</summary>
        public const int Help = 6;
        public const double Rest = 0.5;
        /// <summary>How far a barrel goes off.</summary>
        public const double Boom = 3;
        /// <summary>The dragon wakes on this or less. That grows by Dozier with everything that is taken, and a noise adds Noise once.</summary>
        public const int Doze = 1, Dozier = 2, Noise = 4;
        public const int LockNeeds = 12, PocketNeeds = 13, DodgeNeeds = 13;
        /// <summary>A room is 22 by 14 metres. Ways are found on a grid of half a metre.</summary>
        public const int W = 22, H = 14, NX = 44, NY = 28;
        public const double C = 0.5;
        public const int Party = 3, Heroes = 5;
        /// <summary>Seconds: for a turn, and for picking heroes.</summary>
        public const float Turn = 45f, Pick = 60f;
        /// <summary>For how long it's shown who got what out, at the end.</summary>
        public const float Sheet = 9f;
    }

    /// <summary>What a hero or a monster is made of.</summary>
    public sealed class Breed
    {
        public string Name, Job = "", Line = "";
        public int Hp, Ac, Hit, Brawn, Nimble, Wits, Locks, Purse;
        public double Speed = 9, R = 0.42;
        public Act[] Kit;
        public bool Hero => Job.Length > 0;

        static readonly Breed[] all =
        {
            new Breed { Name = "Hilda", Job = "Fighter", Line = "Hits things. Then hits the thing next to it.", Hp = 30, Ac = 16, Hit = 6, Brawn = 5, Nimble = 0, Wits = 0, Locks = 1, Kit = new[] { Act.Sword, Act.Swing, Act.Wind } },
            new Breed { Name = "Pim", Job = "Rogue", Line = "Your loot is their loot. They just haven’t told you yet.", Hp = 21, Ac = 15, Speed = 10.5, Hit = 6, Brawn = 0, Nimble = 5, Wits = 1, Locks = 8, Kit = new[] { Act.Dagger, Act.Pocket, Act.Slip } },
            new Breed { Name = "Quill", Job = "Wizard", Line = "Read about fire once. Never got over it.", Hp = 18, Ac = 13, Hit = 6, Brawn = -1, Nimble = 2, Wits = 4, Locks = 3, Kit = new[] { Act.Bolt, Act.Fireball, Act.Blink } },
            new Breed { Name = "Odile", Job = "Cleric", Line = "Puts you back on your feet and takes what the others are carrying off theirs.", Hp = 25, Ac = 16, Hit = 5, Brawn = 2, Nimble = 0, Wits = 5, Locks = 0, Kit = new[] { Act.Mace, Act.Command, Act.Word } },
            new Breed { Name = "Fenn", Job = "Ranger", Line = "Shoots from the ledge. The ferret does the rest.", Hp = 21, Ac = 14, Hit = 6, Brawn = 1, Nimble = 3, Wits = 2, Locks = 3, Kit = new[] { Act.Bow, Act.Snare, Act.Fetch } },
            new Breed { Name = "Goblin", Hp = 9, Ac = 13, Hit = 4, Brawn = 0, Nimble = 2, Wits = -1, Kit = new[] { Act.Chop }, Purse = 10 },
            new Breed { Name = "Skeleton", Hp = 14, Ac = 13, Hit = 4, Brawn = 1, Nimble = 1, Wits = 0, Kit = new[] { Act.Rusty }, Purse = 14 },
            new Breed { Name = "Bone Archer", Hp = 11, Ac = 12, Speed = 7.5, Hit = 4, Brawn = 0, Nimble = 2, Wits = 0, Kit = new[] { Act.BoneBow }, Purse = 16 },
            new Breed { Name = "Not a Chest", Hp = 22, Ac = 12, Speed = 6, Hit = 5, Brawn = 4, Nimble = 0, Wits = 0, Kit = new[] { Act.Bite }, Purse = 50, R = 0.55 },
            new Breed { Name = "Gelatinous Cube", Hp = 32, Ac = 7, Speed = 4.5, Hit = 5, Brawn = 30, Nimble = -3, Wits = -5, Kit = new[] { Act.Engulf }, Purse = 70, R = 1.05 },
            new Breed { Name = "Dragon", Hp = 60, Ac = 16, Speed = 7.5, Hit = 7, Brawn = 30, Nimble = 0, Wits = 5, Kit = new[] { Act.Maw, Act.Breath }, Purse = 150, R = 1.9 },
        };
        public static Breed Of(Kind k) => all[(int)k];
    }

    /// <summary>What one thing that can be done does.</summary>
    public sealed class Deed
    {
        public string Name = "", Text = "";
        /// <summary>It costs the bonus action, and not the action.</summary>
        public bool Bonus;
        public Aim At;
        /// <summary>How far away, how wide where it lands, and half the angle of a cone.</summary>
        public double Range, Area, Cone;
        /// <summary>Shot: height counts, and somebody in your face.</summary>
        public bool Far;
        public bool Fire;
        /// <summary>Whoever it hits can't move on their next turn.</summary>
        public bool Hold;
        public Dice Dice, Sneak, Heal;
        public Skill Skill;
        /// <summary>What a skill needs, and what it takes to dodge half of it.</summary>
        public int Needs, Dodge;
        /// <summary>How often in one room, or 0 for as often as they like.</summary>
        public int Uses;

        static readonly Deed[] all = new Deed[32];
        public static Deed Of(Act a) => all[(int)a];
        /// <summary>What everybody can do besides their own three.</summary>
        public static readonly Act[] Extra = { Act.Shove, Act.Jump, Act.Dash };

        static Deed()
        {
            void Is(Act a, Deed d) => all[(int)a] = d;
            Is(Act.Sword, new Deed { Name = "Greatsword", At = Aim.Foe, Range = 1.9, Dice = new Dice(2, 6, 3), Text = "2d6+3" });
            Is(Act.Swing, new Deed { Name = "Big Swing", At = Aim.Self, Range = 2.7, Dice = new Dice(2, 6, 2), Uses = 1, Text = "2d6+2 to everyone around you, friends included" });
            Is(Act.Wind, new Deed { Name = "Second Wind", Bonus = true, At = Aim.Self, Uses = 1, Heal = new Dice(1, 10, 5), Text = "Get back 1d10+5" });
            Is(Act.Dagger, new Deed { Name = "Daggers", At = Aim.Foe, Range = 1.9, Dice = new Dice(1, 6, 4), Sneak = new Dice(2, 6), Text = "1d6+4, and 2d6 more with a friend next to them or an advantage" });
            Is(Act.Pocket, new Deed { Name = "Pickpocket", At = Aim.Rival, Range = 1.9, Skill = Skill.Locks, Needs = Rules.PocketNeeds, Text = "Half of what a rival carries" });
            Is(Act.Slip, new Deed { Name = "Slip Away", Bonus = true, At = Aim.Self, Text = "4 m more, and nobody gets to hit you for leaving" });
            Is(Act.Bolt, new Deed { Name = "Fire Bolt", At = Aim.Foe, Range = 18, Far = true, Fire = true, Dice = new Dice(1, 10, 2), Text = "1d10+2. Lights barrels" });
            Is(Act.Fireball, new Deed { Name = "Fireball", At = Aim.Point, Range = 15, Area = 3, Fire = true, Dice = new Dice(4, 6), Dodge = 14, Uses = 1, Text = "4d6 to everyone in it, half if they dodge" });
            Is(Act.Blink, new Deed { Name = "Misty Step", Bonus = true, At = Aim.Point, Range = 9, Uses = 1, Text = "Be somewhere else, up to 9 m away" });
            Is(Act.Mace, new Deed { Name = "Mace", At = Aim.Foe, Range = 1.9, Dice = new Dice(1, 8, 3), Text = "1d8+3" });
            Is(Act.Command, new Deed { Name = "Command: Drop!", At = Aim.Rival, Range = 12, Skill = Skill.Wits, Needs = 12, Uses = 1, Text = "A rival puts down everything they carry" });
            Is(Act.Word, new Deed { Name = "Healing Word", Bonus = true, At = Aim.Friend, Range = 12, Uses = 2, Heal = new Dice(1, 8, 4), Text = "1d8+4, and the fallen get up" });
            Is(Act.Bow, new Deed { Name = "Longbow", At = Aim.Foe, Range = 18, Far = true, Dice = new Dice(1, 8, 4), Text = "1d8+4" });
            Is(Act.Snare, new Deed { Name = "Snare Shot", At = Aim.Foe, Range = 18, Far = true, Dice = new Dice(1, 6, 3), Hold = true, Uses = 1, Text = "1d6+3, and they can’t move on their next turn" });
            Is(Act.Fetch, new Deed { Name = "Fetch!", Bonus = true, At = Aim.Loot, Range = 9, Uses = 2, Text = "The ferret brings you something that’s lying around" });
            Is(Act.Shove, new Deed { Name = "Shove", Bonus = true, At = Aim.Foe, Range = 1.9, Skill = Skill.Brawn, Text = "Push them 3.5 m. Holes and ledges welcome" });
            Is(Act.Jump, new Deed { Name = "Jump", Bonus = true, At = Aim.Point, Range = 4.5, Text = "Over holes, onto ledges, away from trouble" });
            Is(Act.Dash, new Deed { Name = "Dash", At = Aim.Self, Text = "Move as far again" });
            Is(Act.Chop, new Deed { Name = "Cleaver", At = Aim.Foe, Range = 1.9, Dice = new Dice(1, 6, 2) });
            Is(Act.Rusty, new Deed { Name = "Rusty Sword", At = Aim.Foe, Range = 1.9, Dice = new Dice(1, 8, 2) });
            Is(Act.BoneBow, new Deed { Name = "Bone Bow", At = Aim.Foe, Range = 14, Far = true, Dice = new Dice(1, 6, 2) });
            Is(Act.Bite, new Deed { Name = "Bite", At = Aim.Foe, Range = 2.1, Dice = new Dice(2, 6, 3) });
            Is(Act.Engulf, new Deed { Name = "Engulf", At = Aim.Foe, Range = 2.2, Dice = new Dice(1, 8, 2), Hold = true });
            Is(Act.Maw, new Deed { Name = "Bite", At = Aim.Foe, Range = 3.6, Dice = new Dice(2, 8, 3) });
            Is(Act.Breath, new Deed { Name = "Fire Breath", At = Aim.Point, Range = 9, Cone = 0.62, Fire = true, Dice = new Dice(4, 6), Dodge = 14 });
            Is(Act.Fist, new Deed { Name = "Elbow", At = Aim.Foe, Range = 1.9, Dice = new Dice(1, 4, 1) });
            Is(Act.Open, new Deed { Name = "Lock", At = Aim.Loot, Range = 1.8, Skill = Skill.Locks, Needs = Rules.LockNeeds });
            Is(Act.Help, new Deed { Name = "Help", At = Aim.Friend, Range = 1.8 });
        }
    }

    /// <summary>What things are called. The game only knows their numbers, which is what goes over the network.</summary>
    public static class Names
    {
        static readonly string[] all =
        {
            "Loose change", "Coins, some of them chocolate", "A tip jar", // 0
            "A goblet, unwashed", "A goblet with somebody’s name on it", // 3
            "A ruby, possibly glass", "A very red stone", // 5
            "An armful of dragon money", "Gold, still warm", // 7
            "The crown it was sleeping next to", // 9
            "A silver ladle", "The deed to a swamp", "Gilded false teeth", "A crown for a small dog", "A portrait of a rich potato", "Eleven left earrings", "A solid gold sock", "The good cutlery", "A map to this chest", "A tiny, expensive horse", // 10
            "A goblin’s savings", "A skeleton’s savings", "A bone archer’s savings", "What the chest was pretending to hold", "What the cube had for lunch", "A dragon’s tooth, gold-capped", // 20
            "A goblin’s savings, caught on the edge", "A skeleton’s savings, caught on the edge", "A bone archer’s savings, caught on the edge", "The chest’s savings, caught on the edge", // 26
        };
        public static string Of(int n) => n >= 0 && n < all.Length ? all[n] : "Something shiny";
        public const int Treasure = 10, Treasures = 10;
        public static int Purse(Kind k) => 20 + (int)k - (int)Kind.Goblin;
        public static int Edge(Kind k) => 26 + (int)k - (int)Kind.Goblin;
        public static (int first, int many, int value) Of(Sort s) => s switch { Sort.Coins => (0, 3, 8), Sort.Goblet => (3, 2, 20), Sort.Gem => (5, 2, 25), Sort.Hoard => (7, 2, 35), _ => (9, 1, 90) };
    }
}
