using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>The house as Blender reads it: Art/TheFloorIsLava/layout.json (menu: Tools / 1v1 Arena / Write Lava Layout For Blender).</summary>
    public static class Layout
    {
        static string N(float v) => (Mathf.Round(v * 1000f) / 1000f + 0f).ToString("0.###", CultureInfo.InvariantCulture);
        static string V(Vector3 v) => $"[{N(v.x)}, {N(v.y)}, {N(v.z)}]";

        public static string Json()
        {
            var house = new House();
            var text = new StringBuilder("{\n");
            void List(string name, IEnumerable<string> lines, bool last = false) => text.Append($"\"{name}\": [\n  ").Append(string.Join(",\n  ", lines)).Append(last ? "\n]\n" : "\n],\n");
            IEnumerable<string> Each<T>(IEnumerable<T> all, System.Func<T, string> line) { foreach (var one in all) { string l = line(one); if (l != null) yield return l; } }

            text.Append($"\"upper\": {N(House.Upper)}, \"tall\": {N(House.Tall)}, \"start\": {V(House.Start)},\n");
            text.Append($"\"stairs\": {{\"from\": {N(House.StairFrom)}, \"to\": {N(House.StairTo)}, \"left\": {N(House.StairLeft)}, \"right\": {N(House.StairRight)}}},\n");
            text.Append($"\"track\": {{\"at\": {V(House.Track)}, \"half\": {N(House.TrackHalf)}, \"round\": {N(House.TrackRound)}}},\n");
            text.Append($"\"fan\": {{\"at\": {V(House.Hub)}, \"blade\": {N(House.BladeLong)}}},\n");
            List("path", Each(House.Path, V));
            List("rooms", Each(House.Rooms, r => $"{{\"name\": \"{r.Name}\", \"from\": {V(r.From)}, \"to\": {V(r.To)}}}"));
            List("walls", Each(house.Solids, s => s.Way == Way.Wall ? $"{{\"from\": {V(s.At - s.Half)}, \"to\": {V(s.At + s.Half)}}}" : null));
            List("rails", Each(house.Rails, r => $"{{\"name\": \"{r.Name}\", \"a\": {V(r.A)}, \"b\": {V(r.B)}}}"));
            List("grips", Each(house.Grips, g => g.Blade >= 0 ? null : $"{{\"name\": \"{g.Name}\", \"anchor\": {V(g.Anchor)}, \"length\": {N(g.Length)}}}"));
            List("geysers", Each(house.Geysers, g => V(g.At)));
            List("things", Each(house.Things, t => $"{{\"name\": \"{t.Name}\", \"model\": \"{t.Model}\", \"at\": {V(t.At)}, \"turn\": {N(t.Turn)}, \"size\": {N(t.Size)}, \"moves\": {(t.Moves ? "true" : "false")}}}"));
            List("solids", Each(house.Solids, s => s.Way == Way.Wall ? null : $"{{\"name\": \"{s.Name}\", \"drum\": {(s.Shape == Shape.Drum ? "true" : "false")}, \"at\": {V(s.At)}, \"half\": {V(s.Half)}, \"turn\": {N(s.Turn)}}}"), true);
            return text.Append("}\n").ToString();
        }
    }
}
