using System.Globalization;
using System.Text;
using UnityEngine;

namespace Derelict.Sim
{
    /// <summary>The ship's plan as JSON, for the Blender scripts in Art/DeadAir to build from.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($"\"wall\": {N(Ship.WallHalf)}, \"tall\": {N(Ship.WallTall)}, \"door\": {N(Ship.DoorTall)}, \"vent\": [{N(Ship.VentReach)}, {N(Ship.VentTall)}, {N(Ship.VentRoof)}], ");
            s.Append($"\"hatch\": [{N(Ship.HatchHalf)}, {N(Ship.HatchTall)}], \"airlock\": [{N(Ship.AirlockHalf)}, {N(Ship.AirlockTall)}],\n");
            List(s, "rooms", Ship.Rooms, i => { var r = Ship.AllRooms[i]; return $"{{\"name\": \"{r.Name}\", \"low\": {Pair(r.Low)}, \"high\": {Pair(r.High)}, \"trap\": {Pair(r.Trap)}, \"airlock\": {Yes(r.Airlock)}, \"spur\": {N(r.Spur)}}}"; });
            List(s, "gaps", Ship.Gaps, i => { var g = Ship.AllGaps[i]; return $"{{\"at\": {Pair(g.At)}, \"across\": {Yes(g.Across)}, \"vent\": {Yes(g.Vent)}, \"half\": {N(g.Half)}, \"rooms\": [{g.A}, {g.B}]}}"; });
            List(s, "booths", Ship.Booths, i => { var b = Ship.AllBooths[i]; return $"{{\"hatch\": {Pair(b.Hatch)}, \"low\": {Pair(b.Low)}, \"high\": {Pair(b.High)}, \"way\": {b.Way}, \"room\": {b.Room}}}"; });
            List(s, "walls", Ship.Walls.Count, i => { var w = Ship.Walls[i]; return $"{{\"at\": {Pair(w.At)}, \"half\": {Pair(w.Half)}, \"low\": {N(w.Low)}, \"high\": {N(w.High)}}}"; });
            List(s, "furniture", Ship.Furniture.Count, i => Put(Ship.Furniture[i]));
            List(s, "lockers", Ship.Lockers, i => Put(Ship.AllLockers[i]));
            s.Length -= 2; // the last comma
            return s.Append("\n}\n").ToString();
        }

        static string Put(Placed f) => $"{{\"what\": \"{f.What}\", \"at\": {Pair(f.At)}, \"turn\": {N(f.Turn)}}}";

        static void List(StringBuilder s, string name, int count, System.Func<int, string> item)
        {
            s.Append($"\"{name}\": [\n");
            for (int i = 0; i < count; i++) s.Append("  ").Append(item(i)).Append(i < count - 1 ? ",\n" : "\n");
            s.Append("],\n");
        }

        static string Yes(bool b) => b ? "true" : "false";
        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string Pair(Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";
    }
}
