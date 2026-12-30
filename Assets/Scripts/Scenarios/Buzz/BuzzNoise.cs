namespace Buzz
{
    /// <summary>What a race sounds like. The first three are the house's music, one on top of the other; every other map has three of its own.</summary>
    public enum BuzzNoise
    {
        Bells, Strings, Drums,
        // What can be heard everywhere
        Rotor, Rush, Wind, Hoop, Crash, Scrape, Bump, Shave, Tow, Drip, Back, Lap, Finish,
        // The house
        Train, Fire, Fan, Purr, Meow, Swat, Tick, Tock, Pop, Toot,
        // The garden
        Whistle, Strum, Shaker, Mower, Spray, Bee, Birds, Water, Sizzle, Creak, Croak, Slurp,
        // The arcade
        Chip, Synths, Beat, Cabinets, Neon, Roll, Bumper, Whack, Coins, Claw, Clamp, Air,
        // The garage
        Twang, Walk, Kit, Saw, Grind, Engine, Whir, Door, Ratchet, Boing, Hammer,
        Count
    }
}
