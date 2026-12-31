using System.Collections.Generic;
using System.IO;
using Den;
using NUnit.Framework;
using UnityEngine;

/// <summary>Several downloads of the game on one computer: what a player has goes along from one to the next.</summary>
[Parallelizable(ParallelScope.None)]
public class KeeperTests
{
    string at;

    [SetUp]
    public void NewComputer()
    {
        at = Path.Combine(Path.GetTempPath(), "keep-" + System.Guid.NewGuid().ToString("N"));
        Application.persistentDataPath = Path.Combine(at, "unity");
        Keeper.Folder = Path.Combine(at, "kept");
        PlayerPrefs.All = new Dictionary<string, object>();
    }

    [TearDown]
    public void Away() { if (Directory.Exists(at)) Directory.Delete(at, true); }

    static Dictionary<string, object> Start(Dictionary<string, object> prefs = null)
    {
        PlayerPrefs.All = prefs ?? new Dictionary<string, object>();
        Keeper.Open();
        return PlayerPrefs.All;
    }

    static void Furnish(string room) { PlayerPrefs.SetString("denBedroom", room); Keeper.Save(); }
    static string Room => PlayerPrefs.GetString("denBedroom", "none");
    string File_ => Path.Combine(at, "kept", "Save.txt");

    [Test]
    public void ANewDownloadHasItAll()
    {
        Start();
        Assert.IsFalse(File.Exists(File_), "there's nothing to keep yet");
        PlayerPrefs.SetFloat("volume", 0.3f); PlayerPrefs.SetInt("arcadeHi", 1234); PlayerPrefs.SetFloat("denLampKitchen", 0.7f);
        Furnish("bed");
        Start();
        Assert.AreEqual("bed", Room); Assert.AreEqual(0.3f, PlayerPrefs.GetFloat("volume")); Assert.AreEqual(1234, PlayerPrefs.GetInt("arcadeHi")); Assert.AreEqual(0.7f, PlayerPrefs.GetFloat("denLampKitchen"));
    }

    [Test]
    public void WhoeverHasPlayedBeforeThereWereCopiesHasOneRightAway()
    {
        Start(new Dictionary<string, object> { ["denBedroom"] = "old" });
        Assert.AreEqual("old", Room);
        Start();
        Assert.AreEqual("old", Room);
    }

    [Test]
    public void AnOlderFolderCatchesUp()
    {
        var first = Start(); Furnish("one");
        Start(); Furnish("two");
        Start(first);
        Assert.AreEqual("two", Room);
        Furnish("three");
        Start();
        Assert.AreEqual("three", Room);
    }

    [Test]
    public void WhatWasNeverCopiedIsNotReplacedAndTheOtherOneIsPutBy()
    {
        Start(); Furnish("one");
        Start(new Dictionary<string, object> { ["denBedroom"] = "another" });
        Assert.AreEqual("another", Room);
        var before = Directory.GetFiles(Path.Combine(at, "kept", "Before"));
        Assert.AreEqual(1, before.Length);
        StringAssert.Contains("denBedroom=one\n", File.ReadAllText(before[0]));
    }

    [Test]
    public void ABrokenCopyIsPutByAndWrittenAgain()
    {
        var mine = Start(); Furnish("one");
        File.WriteAllText(File_, "half of i");
        Start(mine);
        Assert.AreEqual("one", Room);
        Start();
        Assert.AreEqual("one", Room);
    }

    [Test]
    public void WhatANewerVersionHasSavedStaysInIt()
    {
        var mine = Start(); Furnish("one");
        File.WriteAllText(File_, File.ReadAllText(File_).Replace("\nend\n", "\ndenTreehouse=big\nend\n"));
        Start(mine); Furnish("two");
        StringAssert.Contains("\ndenTreehouse=big\n", File.ReadAllText(File_));
    }

    [Test]
    public void ThereAreNeverTooManyCopies()
    {
        var mine = Start();
        for (int i = 0; i < 30; i++) { Furnish("room " + i); System.Threading.Thread.Sleep(2); Start(mine); }
        Assert.AreEqual(20, Directory.GetFiles(Path.Combine(at, "kept", "Before")).Length);
        Assert.AreEqual("room 29", Room);
    }

    [Test]
    public void PicturesComeAlongOnce()
    {
        string old = Path.Combine(Application.persistentDataPath, "Polaroids");
        Directory.CreateDirectory(old);
        File.WriteAllText(Path.Combine(old, "album.txt"), "a");
        string now = Keeper.Home("Polaroids");
        Assert.AreEqual("a", File.ReadAllText(Path.Combine(now, "album.txt")));
        Assert.IsTrue(File.Exists(Path.Combine(old, "album.txt")), "the old ones stay where they are");
        File.WriteAllText(Path.Combine(now, "album.txt"), "b");
        Application.persistentDataPath = Path.Combine(at, "another");
        Assert.AreEqual("b", File.ReadAllText(Path.Combine(Keeper.Home("Polaroids"), "album.txt")));
    }
}
