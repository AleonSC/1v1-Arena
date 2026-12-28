using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Belt.Sim;
using UnityEngine;

/// <summary>
/// dotnet run -c Release -- seed heights file [every]: a whole match between two bots, and where every model is, twice a second (or so often).
/// heights: a line for every model, its name and how high it is, as Art/Belt/look.py writes it. look.py also reads the outcome.
/// </summary>
static class Frames
{
    static void Main(string[] args)
    {
        var high = new Dictionary<string, float>();
        foreach (var line in File.ReadAllLines(args[1])) { var w = line.Split(' '); high[w[0]] = float.Parse(w[1], CultureInfo.InvariantCulture); }
        float every = args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 0.5f;
        var game = new Sorting(int.Parse(args[0]));
        Brain red = new Brain(0.7f, 3), blue = new Brain(0.4f, 5);
        var stage = new Stage { HighOf = m => high.TryGetValue(m, out float h) ? h : 0.25f };
        using var file = new BinaryWriter(File.Create(args[2]));
        int step = Mathf.Max(1, Mathf.RoundToInt(every / Rules.Frame));
        for (int n = 0; !game.Done; n++)
        {
            if (n % step == 0)
            {
                stage.Set(game, new[] { game.S[0].Hand, game.S[1].Hand }, 0f);
                file.Write(game.Time); file.Write(game.Over ? game.Box : -2); file.Write(stage.All.Count);
                foreach (var p in stage.All)
                {
                    file.Write(p.Model);
                    foreach (float v in new[] { p.At.x, p.At.y, p.At.z, p.Turn.x, p.Turn.y, p.Turn.z, p.Turn.w, p.Size.x, p.Kind, p.Of, p.Run, p.Glow }) file.Write(v);
                }
            }
            game.Step(red.Think(game, 0), blue.Think(game, 1));
            game.Events.Clear();
        }
        System.Console.WriteLine($"{game.S[0].Score} : {game.S[1].Score}, wrong {game.S[0].Off} : {game.S[1].Off}, missed {game.S[0].Missed} : {game.S[1].Missed}, came {game.S[0].Came}");
    }
}
