using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Foam;
using UnityEngine;

/// <summary>
/// The game's film before the first turn (Scenarios/SoldSeparately/FoamFilm.cs), written down without Unity: frames.json for models.py and
/// see.js, and FoamFilmSound's sound.wav. dotnet run -- [folder] [who begins: 0 red, 1 blue]
/// </summary>
public static class Intro
{
    const int Fps = 30;

    public static void Main(string[] args)
    {
        string work = args.Length > 0 ? args[0] : "work";
        Directory.CreateDirectory(work);
        var film = new FoamFilm(args.Length > 1 ? int.Parse(args[1]) : 0);
        var frames = new List<string>();
        int count = (int)(FoamFilm.Seconds * Fps);
        for (int n = 0; n < count; n++)
        {
            film.At(n / (float)Fps);
            frames.Add($"{{\"t\":{F(n / (float)Fps)},\"shot\":\"{film.Shot}\",\"since\":{F(n / (float)Fps - FoamFilm.Title)},\"eye\":{N(film.Eye)},\"target\":{N(film.Target)},\"up\":{N(film.Up)},\"fov\":{F(film.Fov)},"
                + $"\"sharp\":{F(film.Sharp)},\"soft\":{F(film.Soft)},\"darts\":{film.Darts},\"drum\":{F(film.Drum)},\"slide\":{F(film.Slid)},\"kids\":[{One(film.Kids[0], film.Shooter == 0)},{One(film.Kids[1], film.Shooter == 1)}]}}");
        }
        File.WriteAllText(Path.Combine(work, "frames.json"), "[\n" + string.Join(",\n", frames) + "\n]\n");
        Write(Path.Combine(work, "sound.wav"), FoamFilmSound.Make());
        Console.WriteLine($"{frames.Count} pictures, {FoamFilm.Seconds:0.0} s");
    }

    static string N(params float[] v) => "[" + string.Join(",", v.Select(F)) + "]";
    static string N(Vector3 p) => N(p.x, p.y, p.z);
    static string F(float f) => Math.Round(f, 4).ToString(CultureInfo.InvariantCulture);

    static string One(FoamFilm.Kid k, bool holds)
    {
        var limbs = string.Join(",", Enumerable.Range(0, Den.Sim.Frame.Limbs).Select(i => { Vector3 p = k.Stance.At[i]; Quaternion q = k.Stance.Turn[i]; return N(p.x, p.y, p.z, q.x, q.y, q.z, q.w); }));
        string gun = "null";
        if (holds)
        {
            Vector3 p = k.Root + k.Turn * k.Stance.Gun; Quaternion q = k.Turn * k.Stance.GunTurn;
            gun = N(p.x, p.y, p.z, q.x, q.y, q.z, q.w);
        }
        return $"{{\"root\":{N(k.Root)},\"yaw\":{F(k.Yaw)},\"open\":{F(k.Stance.Eyes)},\"mouth\":\"{k.Stance.Mouth}\",\"angry\":{(k.Stance.Angry ? "true" : "false")},\"limbs\":[{limbs}],\"gun\":{gun}}}";
    }

    /// <summary>Both halves of the sound, as one.</summary>
    static void Write(string path, FoamFilmSound sound)
    {
        int n = sound.Music.Length, rate = FoamFilmSound.Rate;
        using var file = new BinaryWriter(File.Create(path));
        file.Write("RIFF".ToCharArray()); file.Write(36 + n * 2); file.Write("WAVEfmt ".ToCharArray());
        file.Write(16); file.Write((short)1); file.Write((short)1); file.Write(rate); file.Write(rate * 2); file.Write((short)2); file.Write((short)16);
        file.Write("data".ToCharArray()); file.Write(n * 2);
        for (int i = 0; i < n; i++) file.Write((short)(Mathf.Clamp(sound.Music[i] + sound.Sounds[i], -1f, 1f) * 32767f));
    }
}
