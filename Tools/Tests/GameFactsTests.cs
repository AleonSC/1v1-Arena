using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Den.Sim;
using NUnit.Framework;

/// <summary>Every game in GameManager.ScenarioTypes has a genre and a complexity for the menu on the TV.</summary>
public class GameFactsCoverTests
{
    static string[] Games([CallerFilePath] string here = "")
    {
        string code = File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Assets", "Scripts", "Core", "GameManager.cs"));
        string list = Regex.Match(code, @"ScenarioTypes =\s*\{(.*?)\};", RegexOptions.Singleline).Groups[1].Value;
        return Regex.Matches(list, @"typeof\((\w+)\)").Select(m => m.Groups[1].Value).ToArray();
    }

    [Test]
    public void EveryGameIsInTheList()
    {
        var games = Games();
        Assert.Greater(games.Length, 80);
        CollectionAssert.IsEmpty(games.Where(g => !GameFacts.Knows(g)), "add them to GameFacts.cs");
        CollectionAssert.IsEmpty(games.Where(g => GameFacts.GenreOf(g) == Genre.Any));
    }

    [Test]
    public void EveryGenreAndTierHasGames()
    {
        var games = Games();
        for (int i = 1; i < GameFacts.Genres.Length; i++) Assert.IsTrue(games.Any(g => GameFacts.GenreOf(g) == (Genre)i), GameFacts.Genres[i]);
        for (int i = 0; i < GameFacts.Tiers.Length; i++) Assert.IsTrue(games.Any(g => GameFacts.TierOf(g) == i), GameFacts.Tiers[i]);
    }
}
