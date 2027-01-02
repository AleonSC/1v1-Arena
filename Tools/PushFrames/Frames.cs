using System.Globalization;
using System.IO;
using Push.Sim;
using UnityEngine;

/// <summary>
/// dotnet run -c Release -- seed seconds file: ten times a second where every coin, both rams and both gates are.
/// The seconds of a match that is over sooner aren't there. Art/Pushover/look.py reads it.
/// </summary>
static class Frames
{
    static void Main(string[] args)
    {
        var game = new Game(int.Parse(args[0]));
        var red = new Brain(0.6f, 3);
        var blue = new Brain(0.6f, 5);
        int steps = (int)(float.Parse(args[1], CultureInfo.InvariantCulture) / Rules.Frame);
        using var file = new BinaryWriter(File.Create(args[2]));
        for (int n = 0; n < steps && !game.Over; n++)
        {
            game.Step(red.Think(game, 0), blue.Think(game, 1));
            game.Events.Clear();
            if (n % 6 == 0) Write(game.Pile, file);
        }
    }

    static void Write(Pile pile, BinaryWriter to)
    {
        int there = 0;
        for (int i = 0; i < pile.Count; i++) if (pile.D[i].On) there++;
        to.Write(there);
        for (int i = 0; i < pile.Count; i++)
        {
            ref var d = ref pile.D[i];
            if (!d.On) continue;
            Write(d.At, to);
            to.Write(d.Turn.x); to.Write(d.Turn.y); to.Write(d.Turn.z); to.Write(d.Turn.w);
            to.Write(d.R); to.Write(d.H); to.Write(d.Awake ? 1f : 0f);
        }
        for (int k = 0; k < 4; k++) // the rams, then the gates
        {
            var b = pile.Blocks[k];
            to.Write(b.On ? 1f : 0f);
            Write(b.Low, to); Write(b.High, to);
        }
    }

    static void Write(Vector3 v, BinaryWriter to) { to.Write(v.x); to.Write(v.y); to.Write(v.z); }
}
