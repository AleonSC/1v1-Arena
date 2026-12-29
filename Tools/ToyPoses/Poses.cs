using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Toys.Sim;

/// <summary>
/// Writes Art/FloorWar/work/poses.json: a few moments of a battle between two computer players. A second number picks the map: poses1.json
/// is the bedroom's, poses2.json the sandbox's. And Art/FloorWar/maps.json: what stands where on each of them (see Map.cs).
/// </summary>
static class Poses
{
    static string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
    static string N(UnityEngine.Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";

    static void Main(string[] args)
    {
        int seed = args.Length > 0 ? int.Parse(args[0]) : 4, map = args.Length > 1 ? int.Parse(args[1]) : 0;
        string root = Directory.GetCurrentDirectory();
        while (!Directory.Exists(Path.Combine(root, "Art"))) root = Directory.GetParent(root).FullName;
        root = Path.Combine(root, "Art", "FloorWar");
        Directory.CreateDirectory(Path.Combine(root, "work"));
        File.WriteAllText(Path.Combine(root, "maps.json"), "[\n" + string.Join(",\n", Enumerable.Range(0, Map.Count).Select(i => Layout(Map.Of(i)))) + "\n]\n");

        var war = new War(seed, Map.Of(map));
        General a = new General(war, 0, 0.8f, seed * 7 + 1), b = new General(war, 1, 0.8f, seed * 7 + 2);
        var all = new StringBuilder("{\n");
        for (int n = 1; war.Winner < 0; n++)
        {
            a.Think(War.Dt); b.Think(War.Dt); war.Step();
            if (n % 300 == 0) all.Append($"\"{n / 60}\": {Moment(war)},\n");
        }
        all.Append("\"end\": ").Append(Moment(war)).Append("\n}\n");
        File.WriteAllText(Path.Combine(root, "work", map == 0 ? "poses.json" : $"poses{map}.json"), all.ToString());
    }

    static string Layout(Map m)
    {
        string things = string.Join(",\n  ", m.Things.Select(c => $"[\"{c.What}\", {c.Look}, {N(c.At.x)}, {N(c.At.y)}, {N(c.Turn)}, {N(c.Half.x)}, {N(c.Half.y)}, {(c.Breaks ? 1 : 0)}]"));
        return $" {{\"name\": \"{m.Name}\", \"spots\": [{string.Join(", ", m.Spots.Select(N))}], \"boxes\": [{N(m.Box(0))}, {N(m.Box(1))}], \"basket\": {N(m.Basket)}, \"things\": [\n  {things}]}}";
    }

    static string Moment(War war)
    {
        string men = string.Join(", ", war.Men.Where(m => m.Here).Select(m => $"[{m.Side}, {m.Squad}, {m.N}, {N(m.At.x)}, {N(m.At.y)}, {N(m.Yaw)}, \"{m.Act}\", {N(m.Heat)}, {(war.Covered(m.At, war.Map.Gate(1 - m.Side)) >= 0 ? 1 : 0)}]"));
        string things = string.Join(", ", war.Map.Things.Select((c, i) => $"[\"{c.What}\", {N(c.At.x)}, {N(c.At.y)}, {N(c.Turn)}, {(war.Broken >> i & 1)}]"));
        return $"{{\"men\": [{men}], \"things\": [{things}], \"owner\": [{string.Join(", ", war.Owner)}], \"mom\": \"{war.Mom}\", \"beam\": {N(war.Beam)}, \"dog\": \"{war.Dog}\", \"dogAt\": [{N(war.DogAt.x)}, {N(war.DogAt.y)}, {N(war.DogYaw)}], \"vacuum\": {N(war.Vacuum)}, "
            + $"\"points\": [{N(war.Sides[0].Points)}, {N(war.Sides[1].Points)}], \"aboard\": [{string.Join(", ", war.Men.Where(m => m.Here).Select(m => m.Aboard ? 1 : 0))}], \"train\": [{N(war.TrainAt)}, {N(war.TrainWait)}], \"water\": {N(war.Water)}}}";
    }
}
