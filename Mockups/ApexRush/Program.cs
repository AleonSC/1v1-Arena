using System;
using System.Linq;
using System.Threading.Tasks;
using Racing.Sim;

static class Program
{
    static void Main(string[] args)
    {
        var layouts = Layout.All.Where(l => args.Length < 2 || args[1] == l.key);
        foreach (var layout in layouts)
        {
            Layout.Now = layout;
            Theme.Now = Theme.All.First(t => t.key == layout.key);
            var track = new Track();
            if (args[0] == "check")
            {
                Console.WriteLine($"{layout.name}: {Check.Shape(track)}");
                Console.WriteLine($"   {Check.Races(track, 8)}");
            }
            else
            {
                if (layout.key == "city") System.IO.File.WriteAllBytes("noise.bin", Racing.Procedural.Pixels.Noise(256).SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
                Dump.Write(track, layout, args.Length > 2 ? args[2] : ".");
            }
        }
    }
}
