using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Toys.Sim;

/// <summary>Writes Art/FloorWar/work/poses.json: a few moments of a battle between two computer players.</summary>
static class Poses
{
    static string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    static void Main(string[] args)
    {
        int seed = args.Length > 0 ? int.Parse(args[0]) : 4;
        var war = new War(seed);
        General a = new General(war, 0, 0.8f, seed * 7 + 1), b = new General(war, 1, 0.8f, seed * 7 + 2);
        var all = new StringBuilder("{\n");
        for (int n = 1; war.Winner < 0; n++)
        {
            a.Think(War.Dt); b.Think(War.Dt); war.Step();
            if (n % 300 == 0) all.Append($"\"{n / 60}\": {Moment(war)},\n");
        }
        all.Append("\"end\": ").Append(Moment(war)).Append("\n}\n");
        string root = Directory.GetCurrentDirectory();
        while (!Directory.Exists(Path.Combine(root, "Art"))) root = Directory.GetParent(root).FullName;
        Directory.CreateDirectory(Path.Combine(root, "Art", "FloorWar", "work"));
        File.WriteAllText(Path.Combine(root, "Art", "FloorWar", "work", "poses.json"), all.ToString());
    }

    static string Moment(War war)
    {
        string men = string.Join(", ", war.Men.Where(m => m.Here).Select(m => $"[{m.Side}, {m.Squad}, {m.N}, {N(m.At.x)}, {N(m.At.y)}, {N(m.Yaw)}, \"{m.Act}\", {N(m.Heat)}, {(war.Covered(m.At, Field.Gate(1 - m.Side)) >= 0 ? 1 : 0)}]"));
        string things = string.Join(", ", Field.Things.Select((c, i) => $"[\"{c.What}\", {N(c.At.x)}, {N(c.At.y)}, {N(c.Turn)}, {(war.Broken >> i & 1)}]"));
        return $"{{\"men\": [{men}], \"things\": [{things}], \"owner\": [{string.Join(", ", war.Owner)}], \"mom\": \"{war.Mom}\", \"beam\": [{N(war.Beam.x)}, {N(war.Beam.y)}], \"dog\": \"{war.Dog}\", \"dogAt\": [{N(war.DogAt.x)}, {N(war.DogAt.y)}, {N(war.DogYaw)}], \"vacuum\": {N(war.Vacuum)}, \"points\": [{N(war.Sides[0].Points)}, {N(war.Sides[1].Points)}]}}";
    }
}
