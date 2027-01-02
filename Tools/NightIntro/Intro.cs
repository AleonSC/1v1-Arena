using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

/// <summary>
/// The film before a round of Until Sunrise, as the game plays it, without Unity.
/// dotnet run [-- [seed=N] [turn=degrees] [monster=0|1] seconds ...] writes every frame (or only those at the given moments) into
/// Art/UntilSunrise/work/intro for Tools/NightFrames/see.js to draw, and sound.wav next to them.
/// </summary>
static class Intro
{
    const int Fps = 24;
    const float Dt = 1f / Fps;

    static void Main(string[] args)
    {
        int Told(string what, int otherwise) => args.Where(a => a.StartsWith(what + "=")).Select(a => int.Parse(a.Substring(what.Length + 1), CultureInfo.InvariantCulture)).DefaultIfEmpty(otherwise).First();
        int seed = Told("seed", 5), turn = Told("turn", 0), monster = Told("monster", 1);
        var moments = args.Where(a => !a.Contains('=')).Select(a => float.Parse(a, CultureInfo.InvariantCulture)).ToArray();
        Frames.work = Path.Combine(Folder(), "..", "..", "Art", "UntilSunrise", "work", "intro");
        if (Directory.Exists(Frames.work)) Directory.Delete(Frames.work, true);
        Directory.CreateDirectory(Frames.work);

        UnityEngine.Random.Seed(seed);
        GameManager.Who = 0;
        Time.time = Time.unscaledTime = 40f;
        Time.deltaTime = Time.unscaledDeltaTime = Dt;
        typeof(UntilSunrise).GetField("lastMonster", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 1 - monster); // the roles swap
        var game = new GameObject("Until Sunrise").AddComponent<UntilSunrise>();
        game.BuildWorld();
        Physics.SyncTransforms();
        var yard = (Graveyard)Frames.Get(game, "yard");
        Frames.Set(yard, "Turned", (float)turn); // in place of the game's own luck
        GameObject.All.First(g => g.name == "Yard").transform.localRotation = Quaternion.Euler(0f, turn, 0f);

        var scene = new Frames.Scene { Name = "intro" };
        using var to = new BinaryWriter(File.Create(Path.Combine(Frames.work, "intro.scene.bin")));
        int frames = Mathf.RoundToInt(game.IntroSeconds * Fps), written = 0;
        for (int n = 0; n < frames; n++)
        {
            Time.time += Dt; Time.unscaledTime += Dt; Time.frameCount++;
            game.IntroAt = n * Dt; // as GameManager does
            GameObject.Everybody();
            UI.Begin();
            GUI.Inked.Clear(); GUI.Shown.Clear();
            game.DrawOpening();

            if (moments.Length > 0 && !moments.Any(m => Mathf.RoundToInt(m * Fps) == n)) continue;
            Time.frameCount++;
            Frames.filming = (Camera)Frames.Get(Frames.Get(game, "film"), "cam");
            Frames.Write(scene, to, $"intro-{n:0000}");
            written++;
        }

        using (var pictures = new BinaryWriter(File.Create(Path.Combine(Frames.work, "pictures.bin"))))
            foreach (var t in GUI.Pictures.Prepend((Texture2D)Shader.Pictures["_NightNoise"])) { pictures.Write(t.width); pictures.Write(t.height); foreach (var c in t.Pixels) { pictures.Write(c.r); pictures.Write(c.g); pictures.Write(c.b); pictures.Write(c.a); } }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Wav(Path.Combine(Frames.work, "sound.wav"), UntilSunriseFilmSound.Make());
        Console.WriteLine($"{written} frames, sound made in {clock.ElapsedMilliseconds} ms");
    }

    /// <summary>Music and sounds together, both all the way up.</summary>
    static void Wav(string file, UntilSunriseFilmSound sound)
    {
        int bytes = sound.Music.Length * 2, rate = UntilSunriseFilmSound.Rate;
        using var to = new BinaryWriter(File.Create(file));
        to.Write("RIFF".ToCharArray()); to.Write(36 + bytes); to.Write("WAVEfmt ".ToCharArray());
        to.Write(16); to.Write((short)1); to.Write((short)2); to.Write(rate); to.Write(rate * 4); to.Write((short)4); to.Write((short)16);
        to.Write("data".ToCharArray()); to.Write(bytes);
        for (int i = 0; i < sound.Music.Length; i++) to.Write((short)Mathf.RoundToInt(32767f * Mathf.Clamp(sound.Music[i] + sound.Sounds[i], -1f, 1f)));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
