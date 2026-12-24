using System.Globalization;
using System.Text;
using UnityEngine;

namespace Robbery.Sim
{
    /// <summary>The museum's floor plan as JSON, for the Blender scripts in Art/Heist to build from.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($"\"size\": {Pair(new Vector2(Museum.East, Museum.North))}, \"inner\": {N(Museum.Inner)}, \"wall\": {N(Museum.WallHalf)}, \"door\": [{N(Museum.DoorHalf)}, {N(Museum.DoorTall)}], \"tall\": {N(Museum.WallTall)}, \"watcherTall\": {N(Museum.WatcherTall)}, \"star\": {Museum.Star},\n");
            List(s, "rooms", Museum.Rooms, i => $"\"{Museum.RoomNames[i]}\"");
            List(s, "cases", Museum.Cases.Length, i => Pair(Museum.Cases[i]));
            List(s, "doors", Museum.Doors, i => { var d = Museum.AllDoors[i]; return $"{{\"at\": {Pair(d.At)}, \"across\": {(d.Across ? "true" : "false")}, \"rooms\": [{d.A}, {d.B}]}}"; });
            List(s, "watchers", Museum.Watchers.Length, i => { var w = Museum.Watchers[i]; return $"{{\"at\": {Pair(w.At)}, \"turn\": {N(w.Turn)}, \"room\": {w.Room}}}"; });
            List(s, "exits", Museum.Exits.Length, i => { var e = Museum.Exits[i]; return $"{{\"at\": {Pair(e.At)}, \"in\": {N(e.In)}, \"name\": \"{e.Name}\"}}"; });
            List(s, "furniture", Museum.Furniture.Count, i => { var f = Museum.Furniture[i]; return $"{{\"what\": \"{f.What}\", \"at\": {Pair(f.At)}, \"turn\": {N(f.Turn)}}}"; });
            s.Length -= 2; // the last comma
            return s.Append("\n}\n").ToString();
        }

        static void List(StringBuilder s, string name, int count, System.Func<int, string> item)
        {
            s.Append($"\"{name}\": [\n");
            for (int i = 0; i < count; i++) s.Append("  ").Append(item(i)).Append(i < count - 1 ? ",\n" : "\n");
            s.Append("],\n");
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string Pair(Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";
    }
}
