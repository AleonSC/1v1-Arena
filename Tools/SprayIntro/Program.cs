// Spray Rush's intro, picture by picture for film.js, and its sound. What of Unity it needs besides is in ../ApexPress and ../SprayPress.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using SprayFilming;
using UnityEngine;

public static partial class Make
{
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler)
    {
        var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(euler.x, euler.y, euler.z);
        return go.AddComponent<Light>();
    }
    public static Camera Cam(Transform parent, string name, Color background)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var cam = go.AddComponent<Camera>(); cam.backgroundColor = background; go.AddComponent<PostFx>();
        return cam;
    }
}

static class Program
{
    static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Resources.Folder = Path.Combine(Application.dataPath, "Resources");
        if (args[0] == "sound") { Write(args[1]); return; }
        if (args[0] == "time") { Clock(); return; }
        // <folder> <width> <height> <frames a second> <first frame> <end>, or in place of the last two: at <seconds> ...
        Screen.width = int.Parse(args[1]); Screen.height = int.Parse(args[2]);
        float fps = float.Parse(args[3]);
        var when = args[4] == "at" ? args.Skip(5).Select(float.Parse).ToList() : Enumerable.Range(int.Parse(args[4]), Math.Max(0, Math.Min(int.Parse(args[5]), Mathf.RoundToInt(SprayFilm.Seconds * fps)) - int.Parse(args[4]))).Select(i => i / fps).ToList();
        var reel = new Reel(); var film = new SprayFilm();
        Paper.Begin(args[0]);
        var stage = new Stage(new GameObject("Film").transform, reel);
        foreach (float at in when)
        {
            Time.time = at;
            Shader.SetGlobalVector("_Time", new Vector4(at / 20f, at, at * 2f, at * 3f));
            film.Show(stage, reel, at);
            Paper.Shoot(stage.Eye, Mathf.RoundToInt(at * fps).ToString("D5"), $"{at:F2} s");
        }
        Paper.End("Spray Rush");
    }

    /// <summary>How long everything takes, and the slowest pictures: twice through the film, and back into the middle of it.</summary>
    static void Clock()
    {
        Screen.width = 1920; Screen.height = 1080;
        var c = System.Diagnostics.Stopwatch.StartNew(); double Lap() { double ms = c.Elapsed.TotalMilliseconds; c.Restart(); return ms; }
        var reel = new Reel(); Console.WriteLine($"reel {Lap():F0} ms"); SprayFilmSound.Make(); Console.WriteLine($"sound {Lap():F0} ms");
        var stage = new Stage(new GameObject("Film").transform, reel); Console.WriteLine($"stage {Lap():F0} ms");
        for (int pass = 0; pass < 2; pass++)
        {
            var film = new SprayFilm(); double all = 0; var each = Enumerable.Range(0, (int)(SprayFilm.Seconds * 60)).Select(i => { Lap(); film.Show(stage, reel, i / 60f); double ms = Lap(); all += ms; return (ms, i / 60f); }).ToList();
            Console.WriteLine($"a picture takes {all / each.Count:F2} ms, but: " + string.Join(", ", each.OrderByDescending(e => e.ms).Take(6).Select(e => $"{e.ms:F1} at {e.Item2:F2} s")));
            for (int back = 0; back < 3; back++)
            {
                film.Show(stage, reel, 24f); film.Show(stage, reel, 17f + back);
                var jumped = (byte[])reel.Map.Grid.Cells.Clone(); var fresh = new SprayFilm(); fresh.Show(stage, reel, 17f + back);
                if (!jumped.SequenceEqual(reel.Map.Grid.Cells)) throw new Exception("jumping back isn't the same as getting there");
            }
        }
    }

    static void Write(string to)
    {
        var s = SprayFilmSound.Make(); int n = s.Music.Length;
        using (var w = new BinaryWriter(File.Create(to)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(SprayFilmSound.Rate); w.Write(SprayFilmSound.Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n * 2);
            for (int i = 0; i < n; i++) w.Write((short)(Mathf.Clamp(s.Music[i] + s.Sounds[i], -1f, 1f) * 32767f));
        }
        // How loud each bar is, to see that it climbs, drops and settles.
        for (int b = 0; b < 24; b++) Console.Write($"{b}:{Loud(s.Music, b):F0}/{Loud(s.Sounds, b):F0} ");
        Console.WriteLine("(music/sounds, dB)");
    }

    static double Loud(float[] of, int bar)
    {
        int a = (int)(bar * 4 * SprayFilm.Beat * SprayFilmSound.Rate) * 2, e = Math.Min(of.Length, (int)((bar + 1) * 4 * SprayFilm.Beat * SprayFilmSound.Rate) * 2); double sum = 0;
        for (int i = a; i < e; i++) sum += of[i] * of[i];
        return 20 * Math.Log10(Math.Sqrt(sum / (e - a)) + 1e-6);
    }
}
