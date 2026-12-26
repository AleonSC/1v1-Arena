using System.Globalization;
using System.Text;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>The map as text, for Blender: Art/Getaway/city.json. See Art/Getaway/README.md.</summary>
    public static class Layout
    {
        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector2 v) => $"[{N(v.x)},{N(v.y)}]";

        public static string Json()
        {
            var s = new StringBuilder("{\n");
            void List<T>(string name, T[] all, System.Func<T, string> one, bool last = false)
            {
                s.Append($"\"{name}\": [\n");
                for (int i = 0; i < all.Length; i++) s.Append("  ").Append(one(all[i])).Append(i < all.Length - 1 ? ",\n" : "\n");
                s.Append(last ? "]\n" : "],\n");
            }
            string Solid(Box b) => $"{{\"mid\": {P(b.Mid)}, \"half\": {P(b.Half)}, \"tall\": {N(b.Tall)}, \"look\": {b.Look}, \"face\": {b.Face}}}";
            s.Append($"\"pitch\": {N(City.Pitch)}, \"road\": {N(City.Road)}, \"walk\": {N(City.Walk)}, \"edge\": {N(City.Edge)}, \"water\": [{N(City.WaterLow)},{N(City.WaterHigh)}], \"deep\": {N(City.Deep)}, \"jumps\": [{City.JumpA},{City.JumpB}],\n");
            List("wards", City.Wards, w => $"\"{w}\"");
            List("buildings", City.Buildings, Solid);
            List("walls", City.Walls, Solid);
            List("posts", City.Posts, p => $"{{\"at\": {P(p.At)}, \"radius\": {N(p.Radius)}, \"look\": {p.Look}}}");
            List("props", City.Props, p => $"{{\"what\": \"{p.What}\", \"at\": {P(p.At)}, \"yaw\": {N(p.Yaw)}}}");
            List("ramps", City.Ramps, r => $"{{\"mid\": {P(r.Mid)}, \"half\": {P(r.Half)}, \"high\": {N(r.High)}, \"way\": {r.Way}, \"bridge\": {(r.Bridge ? 1 : 0)}}}");
            List("sites", City.Sites, x => $"{{\"name\": \"{x.Name}\", \"at\": {P(x.At)}, \"block\": {x.Block}}}");
            List("exits", City.Exits, e => $"{{\"name\": \"{e.Name}\", \"at\": {P(e.At)}, \"way\": {P(e.Way)}}}", true);
            return s.Append("}\n").ToString();
        }
    }
}
