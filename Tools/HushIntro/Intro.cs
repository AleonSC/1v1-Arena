using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Hushed;
using Hushed.Sim;
using UnityEngine;

/// <summary>
/// Films the game's own intro (HushFilm) without Unity: where the camera is, who is where and where the trains are, frame by frame,
/// into frames.json for see.js; and the sound (HushFilmSound), into sound.wav.
/// </summary>
static class Intro
{
    const int Fps = 30;

    static string N(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static string P(Vector3 q) => $"{N(q.x)},{N(q.y)},{N(q.z)}";
    static string Q(Quaternion q) => $"{N(q.x)},{N(q.y)},{N(q.z)},{N(q.w)}";

    static string Write(HushFilm.Actor a)
    {
        var r = Bend.Euler(0f, a.Yaw, 0f);
        var bones = string.Join(",", Enumerable.Range(0, 17).Select(i => P(a.At + r * a.Pose.Joint[i]) + "," + Q(r * a.Pose.Turn[i])));
        string tints = "[" + string.Join(",", a.Colours.Select(h => "\"" + h + "\"")) + "]";
        string all = $"{{\"model\":\"{a.Model}\",\"layer\":{(a.Near ? 1 : 0)},\"tints\":{tints},\"bones\":[{bones}]}}";
        bool gun = a.Armed;
        if (a.Mood != Mood.Phone && !gun) return all;
        const int hand = HushPose.HandR;
        var turn = gun ? Bend.Frame(HushPose.Fingers(1f), Vector3.forward) : Bend.Frame(HushPose.Fingers(1f), HushPose.Palm(1f));
        return all + $",{{\"model\":\"{(gun ? "Gun" : "Phone")}\",\"layer\":{(a.Near ? 1 : 0)},\"at\":[{P(a.At + r * (a.Pose.Joint[hand] + a.Pose.Turn[hand] * (a.Pose.Grip(hand) - a.Pose.Rest[hand])))},{Q(r * a.Pose.Turn[hand] * turn)}]}}";
    }

    static string Trains(HushFilm.Frame f)
    {
        var all = new[] { f.TrainA, f.TrainB }.Where(t => t.x != 0f).ToArray();
        if (all.Length == 0) return ",\"train\":[1,0]";
        return $",\"apart\":true,\"speed\":{N(f.TrainSpeed)},\"trains\":[{string.Join(",", all.Select(t => $"[{N(t.x)},{N(t.y)}]"))}],\"train\":[{N(all[0].x)},0],\"lit\":[{N(all[0].y)},1.3]";
    }

    static void Film(HushFilm film, string work)
    {
        var made = new List<string>(); var cuts = new List<string>();
        int frames = Mathf.RoundToInt(HushFilm.Seconds * Fps);
        string last = null;
        for (int n = 0; n < frames; n++)
        {
            var f = film.At(n / (float)Fps, 1f / Fps);
            if (f.Shot != last) { cuts.Add($"{f.Shot} {n}"); last = f.Shot; }
            var forward = (f.To - f.Eye).normalized;
            var turn = Bend.Frame(forward, f.Up);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up;
            float tall = Mathf.Tan(f.Fov * Mathf.Deg2Rad * 0.5f), wide = tall * 16f / 9f;
            var seen = film.People[f.Place].Where(a => { var d = a.At + Vector3.up - f.Eye; float z = Vector3.Dot(d, forward); return z > -1.2f && Mathf.Abs(Vector3.Dot(d, right)) < z * wide + 1.4f && Mathf.Abs(Vector3.Dot(d, up)) < z * tall + 2f; });
            string key = f.Key == Vector3.zero ? "" : $",\"key\":[{P(f.KeyAt)},{P(f.Key)}]";
            made.Add($"{{\"shot\":\"{f.Shot}\",\"t\":{N(f.T)},\"who\":{f.Whose - 1},\"both\":{(f.Both ? 1 : 0)},\"eye\":[{P(f.Eye)},{Q(turn)},{N(f.Fov)}],\"ride\":false,\"dark\":0,\"time\":{N(n / (float)Fps)},\"near\":{N(f.Near)},\"cut\":{N(f.Cut)},\"closer\":{N(f.Closer)},\"calm\":{N(f.Calm)},\"matte\":{N(f.Matte)},\"lamps\":{(f.Lamps ? "true" : "false")},\"layers\":{(f.Soft > 0f ? "true" : "false")}{key}{Trains(f)},\"bodies\":[{string.Join(",", seen.Select(Write))}]}}");
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[" + string.Join(",\n", made) + "]");
        File.WriteAllText(Path.Combine(work, "cuts.txt"), string.Join("\n", cuts) + "\n");
        Console.WriteLine($"{made.Count} frames: " + string.Join(", ", cuts));
    }

    static void Wave(HushFilmSound sound, string to)
    {
        int length = sound.Music.Length;
        using var w = new BinaryWriter(File.Create(to));
        w.Write("RIFF".ToCharArray()); w.Write(36 + length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(HushFilmSound.Rate); w.Write(HushFilmSound.Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(length * 2);
        for (int i = 0; i < length; i++) w.Write((short)((sound.Music[i] + sound.Sounds[i]) * 32767));
        Console.WriteLine($"{length / 2f / HushFilmSound.Rate:0.0} s of sound");
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);

    static void Main(string[] args)
    {
        string root = Path.Combine(Folder(), "..", "..");
        string work = args.Length > 0 ? args[0] : Path.Combine(root, "Art", "Hush", "work", "intro");
        Directory.CreateDirectory(work);
        var rest = JsonSerializer.Deserialize<Dictionary<string, float[][]>>(File.ReadAllText(Path.Combine(root, "Art", "Hush", "work", "frames", "rest.json"))).ToDictionary(k => k.Key, k => k.Value.Select(v => new Vector3(v[0], v[1], v[2])).ToArray());
        Film(new HushFilm(name => rest[name]), work);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var sound = HushFilmSound.Make();
        Console.WriteLine($"mixed in {clock.Elapsed.TotalSeconds:0.00} s");
        Wave(sound, Path.Combine(work, "sound.wav"));
    }
}
