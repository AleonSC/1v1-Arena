using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Belt.Sim;
using UnityEngine;

/// <summary>
/// dotnet run -c Release -- seed heights file [every]: a whole match between two bots, and where every model is, twice a second (or so often).
/// heights: a line for every model, its name and how high it is, as Art/MixedSignals/look.py writes it, with the people next to it. look.py also reads the outcome.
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
        var people = Person.Read(File.ReadAllBytes(args[1].Replace("heights.txt", "People.bytes")));
        var who = new[] { people[Person.Pick(game.Seed, 0, people.Length)], people[Person.Pick(game.Seed, 1, people.Length)] };
        stage.People(who[0].Rest, who[1].Rest);
        var rows = new Vector4[Worker.Bones * 3];
        using var file = new BinaryWriter(File.Create(args[2]));
        int step = Mathf.Max(1, Mathf.RoundToInt(every / Rules.Frame));
        for (int n = 0; !game.Done; n++)
        {
            stage.Set(game, new[] { game.S[0].Hand, game.S[1].Hand }, 0f, Rules.Frame);
            if (n % step == 0)
            {
                file.Write(game.Time); file.Write(game.Over ? game.Box : -2); file.Write(stage.All.Count);
                foreach (var p in stage.All)
                {
                    file.Write(p.Model);
                    foreach (float v in new[] { p.At.x, p.At.y, p.At.z, p.Turn.x, p.Turn.y, p.Turn.z, p.Turn.w, p.Size.x, p.Kind, p.Of, p.Run, p.Glow }) file.Write(v);
                }
                for (int p = 0; p < 2; p++)
                {
                    file.Write(Person.Pick(game.Seed, p, people.Length)); file.Write(game.S[p].Hand.X);
                    Person.Rows(stage.Workers[p], who[p].Rest, rows);
                    foreach (var v in rows) { file.Write(v.x); file.Write(v.y); file.Write(v.z); file.Write(v.w); }
                }
            }
            game.Step(red.Think(game, 0), blue.Think(game, 1));
            game.Events.Clear();
        }
        System.Console.WriteLine($"{game.S[0].Score} : {game.S[1].Score}, wrong {game.S[0].Off} : {game.S[1].Off}, missed {game.S[0].Missed} : {game.S[1].Missed}, came {game.S[0].Came}");
    }
}
