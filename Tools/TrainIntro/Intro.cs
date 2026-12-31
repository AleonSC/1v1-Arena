// Plays Last Train's intro as the game does and writes down what there is to see in every frame. film.py prints it.
//     TrainIntro frames <resources.txt> <folder> <width> <height> <frames a second> [only every so many-th]
//     TrainIntro sound <out.wav>
using System;
using System.Globalization;
using System.IO;
using Train;
using Train.Sim;
using UnityEngine;

static class Intro
{
    static string S(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);

    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (a[0] == "sound") { Sound(a[1]); return; }
        Press.Read(a[1]);
        Screen.width = int.Parse(a[3]); Screen.height = int.Parse(a[4]);
        int fps = int.Parse(a[5]), every = a.Length > 6 ? int.Parse(a[6]) : 1, steps = 60 / fps, last = Mathf.RoundToInt(TrainIntro.End * fps);
        UnityEngine.Random.Dice = new System.Random(8);
        var root = new GameObject("Last Train").transform;
        var state = new TrainState(); state.Take(new TrainSim(1), 0f);
        var view = new TrainView(root);
        view.Update(state, 0f);
        using var list = new StreamWriter(Path.Combine(a[2], "frames.txt"));
        for (int f = 0; f < last; f++)
        {
            for (int k = steps - 1; k >= 0; k--)
            {
                UnityEngine.Time.unscaledTime += 1f / 60f; Graphics.Loose.Clear();
                view.IntroAt = Mathf.Max(0f, f / (float)fps - k / 60f);
                view.Update(state, 1f / 60f);
            }
            if (f % every != 0) continue;
            using (var o = new StreamWriter(Path.Combine(a[2], $"{f:0000}.txt"))) Press.Picture(o, root);
            list.WriteLine($"{f} {S(TrainIntro.Dark(f / (float)fps))} {(f / (float)fps < TrainIntro.Red ? "track" : "roof")}");
        }
        // And back to the game: see that everything is where it belongs
        Graphics.Loose.Clear(); view.IntroAt = 1e9f; view.Update(state, 1f / 60f);
        using (var o = new StreamWriter(Path.Combine(a[2], "after.txt"))) Press.Picture(o, root);
    }

    static void Sound(string to)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var made = TrainIntroSound.Make();
        double took = watch.Elapsed.TotalSeconds, sum = 0; float peak = 0; int n = made.Music.Length;
        using var w = new BinaryWriter(File.Create(to));
        w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(TrainIntroSound.Rate); w.Write(TrainIntroSound.Rate * 4); w.Write((short)4); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n * 2);
        for (int i = 0; i < n; i++) { float v = made.Music[i] + made.Sounds[i]; peak = Math.Max(peak, Math.Abs(v)); sum += v * v; w.Write((short)(Math.Clamp(v, -1f, 1f) * 32767)); }
        Console.WriteLine($"{n / 2f / TrainIntroSound.Rate:0.0} s of sound in {took:0.0} s, peak {peak:0.00}, rms {Math.Sqrt(sum / n):0.000}");
    }
}
