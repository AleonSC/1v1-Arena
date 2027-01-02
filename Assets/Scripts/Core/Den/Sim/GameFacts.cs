using System;
using System.Collections.Generic;

namespace Den.Sim
{
    /// <summary>What the list of games on the TV can be narrowed down to. Any: all of them. Stealth has hide and seek in it too.</summary>
    public enum Genre { Any, Fighting, Shooter, Racing, Platformer, Sports, Party, Puzzle, Strategy, Stealth, Horror }

    /// <summary>
    /// What kind of game each one is, and how much there is to it, by the name of its class. The menu shows the second as one, two or
    /// three bars.
    /// </summary>
    public static class GameFacts
    {
        /// <summary>What it says on the button for each genre.</summary>
        public static readonly string[] Genres = { "ALL GENRES", "FIGHTING", "SHOOTERS", "RACING", "PLATFORMERS", "SPORTS", "PARTY", "PUZZLES", "STRATEGY", "HIDE & SNEAK", "HORROR" };
        public static readonly string[] Tiers = { "SIMPLE", "BUSY", "PACKED" };
        /// <summary>With this many points a game is busy, and packed.</summary>
        const int Busy = 8, Packed = 13;

        /// <summary>
        /// Points: one for each thing you can do, and one for each thing you have to watch. Walking and looking around are free. Kinds of items count
        /// half: six power-ups are three points. Where players swap roles, both roles count. It says how much there is, not how hard it is to win.
        /// </summary>
        static readonly Dictionary<string, (Genre genre, int points)> all = new Dictionary<string, (Genre, int)>
        {
            { "ZombieSurvival", (Genre.Shooter, 6) },
            { "CrownClimb", (Genre.Platformer, 9) },
            { "SumoRing", (Genre.Fighting, 5) },
            { "SniperShowdown", (Genre.Shooter, 10) },
            { "SprayRush", (Genre.Platformer, 8) },
            { "ArcheryDuel", (Genre.Shooter, 9) },
            { "ApexRush", (Genre.Racing, 13) },
            { "SquareUp", (Genre.Fighting, 14) },
            { "SaberDuel", (Genre.Fighting, 15) },
            { "WizardDuel", (Genre.Fighting, 13) },
            { "UntilSunrise", (Genre.Horror, 10) },
            { "Heist", (Genre.Stealth, 16) },
            { "TheCurse", (Genre.Horror, 7) },
            { "AirHockey", (Genre.Sports, 9) },
            { "CastleSiege", (Genre.Strategy, 15) },
            { "CrashTest", (Genre.Fighting, 12) },
            { "Skysunder", (Genre.Fighting, 19) },
            { "Masquerade", (Genre.Stealth, 7) },
            { "Ripcord", (Genre.Fighting, 12) },
            { "CubeRage", (Genre.Puzzle, 8) },
            { "GoldenParachute", (Genre.Party, 8) },
            { "DropQuiz", (Genre.Party, 6) },
            { "RainbowsEnd", (Genre.Platformer, 11) },
            { "Tightrope", (Genre.Party, 7) },
            { "Broadside", (Genre.Shooter, 12) },
            { "ThinIce", (Genre.Racing, 7) },
            { "AceHigh", (Genre.Shooter, 12) },
            { "DumpsterDive", (Genre.Party, 9) },
            { "DeadAir", (Genre.Horror, 14) },
            { "Blockfall", (Genre.Platformer, 12) },
            { "Monologue", (Genre.Platformer, 11) },
            { "LastTrain", (Genre.Shooter, 7) },
            { "Taken", (Genre.Stealth, 18) },
            { "SmallTown", (Genre.Stealth, 13) },
            { "Hush", (Genre.Stealth, 17) },
            { "Moonshadow", (Genre.Stealth, 25) },
            { "FleshWound", (Genre.Fighting, 10) },
            { "Redline", (Genre.Racing, 5) },
            { "YoureWelcome", (Genre.Party, 11) },
            { "Updraft", (Genre.Sports, 11) },
            { "BuzzOff", (Genre.Racing, 10) },
            { "Stopgap", (Genre.Party, 11) },
            { "FloorWar", (Genre.Strategy, 14) },
            { "TheFloorIsLava", (Genre.Platformer, 9) },
            { "Getaway", (Genre.Racing, 14) },
            { "ClaimJumpers", (Genre.Party, 12) },
            { "ExpressLane", (Genre.Racing, 7) },
            { "ProbableCause", (Genre.Party, 19) },
            { "LooseEnds", (Genre.Puzzle, 11) },
            { "Ricochet", (Genre.Sports, 9) },
            { "SmallGods", (Genre.Strategy, 12) },
            { "EyeSpy", (Genre.Puzzle, 5) },
            { "SoldSeparately", (Genre.Shooter, 11) },
            { "Pushover", (Genre.Party, 11) },
            { "Again", (Genre.Puzzle, 10) },
            { "PostHaste", (Genre.Fighting, 17) },
            { "PopEm", (Genre.Shooter, 11) },
            { "MixedSignals", (Genre.Puzzle, 9) },
            { "KickTheCan", (Genre.Party, 9) },
            { "BigAir", (Genre.Sports, 14) },
            { "DrawTheLine", (Genre.Party, 7) },
            { "SpareParts", (Genre.Fighting, 25) },
            { "RabbitHole", (Genre.Party, 6) },
            { "RobbersAndRobbers", (Genre.Stealth, 15) },
            { "LaserTag", (Genre.Shooter, 6) },
            { "RunItBack", (Genre.Platformer, 13) },
            { "WishYouWereHere", (Genre.Party, 7) },
            { "SayCheese", (Genre.Puzzle, 7) },
            { "MoonRace", (Genre.Party, 15) },
            { "SplashPage", (Genre.Fighting, 12) },
            { "PointedOut", (Genre.Stealth, 11) },
            { "TinBull", (Genre.Party, 10) },
            { "Shotgun", (Genre.Racing, 10) },
            { "LooseBall", (Genre.Party, 4) },
            { "ShortCircuit", (Genre.Racing, 8) },
            { "HangTime", (Genre.Fighting, 8) },
            { "QuietPlease", (Genre.Horror, 11) },
            { "YouWatchIt", (Genre.Horror, 6) },
            { "GuestOfHorror", (Genre.Horror, 22) },
            { "SmallWheels", (Genre.Sports, 13) },
            { "LastTwoStanding", (Genre.Shooter, 15) },
            { "DoubleTime", (Genre.Shooter, 7) },
            { "FloorModel", (Genre.Stealth, 9) },
            { "DressCode", (Genre.Fighting, 15) },
            { "HalfLight", (Genre.Racing, 6) },
            { "HardShoulder", (Genre.Shooter, 17) },
            { "BigCrunch", (Genre.Sports, 13) },
            { "SplitTheParty", (Genre.Strategy, 21) },
            { "NoPicnic", (Genre.Strategy, 16) },
        };

        public static bool Knows(string game) => all.ContainsKey(game);

        /// <summary>Any, for a game that isn't in the list.</summary>
        public static Genre GenreOf(string game) => all.TryGetValue(game, out var f) ? f.genre : Genre.Any;

        /// <summary>How complex it is: 0 to 2, as in Tiers, or -1 for a game that isn't in the list.</summary>
        public static int TierOf(string game) => !all.TryGetValue(game, out var f) ? -1 : f.points < Busy ? 0 : f.points < Packed ? 1 : 2;

        /// <summary>The next genre, or the one before it with -1. It goes round.</summary>
        public static Genre Step(Genre from, int by) => (Genre)(((int)from + by + Genres.Length) % Genres.Length);
    }

    /// <summary>The games somebody likes best, by the names of their classes. One that this version doesn't have stays in it.</summary>
    public sealed class Favorites
    {
        readonly List<string> games = new List<string>(); // in the order they were marked

        public int Count => games.Count;
        public bool Has(string game) => games.Contains(game);
        public void Flip(string game) { if (!games.Remove(game)) games.Add(game); }

        public string Save() => string.Join(",", games);
        public static Favorites Load(string saved)
        {
            var f = new Favorites();
            foreach (string game in (saved ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) if (!f.Has(game)) f.games.Add(game);
            return f;
        }
    }
}
