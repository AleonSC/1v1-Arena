// Plays Last Train's intro and writes down what there is to see in every frame. film.py prints it.
//     TrainIntro frames <resources.txt> <folder> <width> <height> <frames a second> [only every so many-th]
//     TrainIntro sound <out.wav>
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

static class Intro
{
    static string S(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);

    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (a[0] == "sound") { Sound.Write(a[1]); return; }
        Press.Read(a[1]);
        Screen.width = int.Parse(a[3]); Screen.height = int.Parse(a[4]);
        int fps = int.Parse(a[5]), every = a.Length > 6 ? int.Parse(a[6]) : 1, steps = 60 / fps, last = Mathf.RoundToInt(Film.End * fps);
        UnityEngine.Random.Dice = new System.Random(8);
        var root = new GameObject("Last Train's intro").transform;
        var film = new Film(root);
        using var list = new StreamWriter(Path.Combine(a[2], "frames.txt"));
        list.WriteLine($"times {S(Film.Whip)} {S(Film.Words)} {S(Film.Set)} {S(Film.End)}");
        for (int f = 0; f < last; f++)
        {
            float t = f / (float)fps;
            for (int k = 0; k < steps; k++) { UnityEngine.Time.unscaledTime += 1f / 60f; Graphics.Loose.Clear(); film.Update(t - (steps - 1 - k) / 60f, 1f / 60f); }
            if (f % every != 0) continue;
            void Out(string name) { using var o = new StreamWriter(Path.Combine(a[2], name)); Press.Picture(o, root); }
            Out($"{f:0000}.txt");
            list.WriteLine($"{f} {S(t)} {film.Shot} {S(film.Rush)} {S(film.EndZ)}");
            if (t >= Film.Red && t < Film.Tail + 0.25f)
            {
                // What the last carriage still hides
                Graphics.Loose.Clear(); film.Leaving(t); Out($"{f:0000}.over.txt");
                list.WriteLine($"over {f} {S(film.Rush)} {S(film.EndZ)}");
            }
        }
    }
}
