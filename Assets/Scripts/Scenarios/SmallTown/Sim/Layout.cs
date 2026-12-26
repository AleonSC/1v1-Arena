using System.Globalization;
using System.Text;
using UnityEngine;

namespace Tiny.Sim
{
    /// <summary>Writes the town out for Blender (Art/SmallTown/town.json), so that the models are built where the game thinks they are.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($" \"east\": {N(Town.East)}, \"north\": {N(Town.North)}, \"rim\": {N(Town.Rim)}, \"wall\": {N(Town.WallHalf)}, \"crack\": [{N(Rules.CrackHalf)}, {N(Rules.CrackDeep)}],\n");
            s.Append($" \"rail\": [{N(Town.RailX)}, {N(Town.RailY)}, {N(Town.RailBend)}], \"wagon\": [{N(Rules.WagonWide)}, {N(Rules.WagonLong)}, {N(Rules.WagonGap)}], \"fountain\": [{P(Town.Fountain)}, {N(Town.FountainWide)}],\n \"houses\": [\n");
            for (int i = 0; i < Town.Houses.Length; i++)
            {
                var h = Town.Houses[i];
                s.Append($"  {{\"name\": \"{h.Name}\", \"low\": {P(h.Low)}, \"high\": {P(h.High)}, \"tall\": {N(h.Tall)}, \"ridge\": {N(h.Ridge)}, \"along\": {B(h.Along)}, \"fixed\": {B(h.Fixed)}, \"gaps\": [");
                for (int d = 0; d < h.Gaps.Length; d++) s.Append($"{(d > 0 ? ", " : "")}{{\"at\": {P(h.Gaps[d].At)}, \"half\": {N(h.Gaps[d].Half)}, \"across\": {B(h.Gaps[d].Across)}, \"hole\": {B(h.Gaps[d].Hole)}}}");
                s.Append("]}").Append(i < Town.Houses.Length - 1 ? ",\n" : "\n ],\n");
            }
            s.Append(" \"cracks\": [\n");
            for (int i = 0; i < Town.Cracks.Length; i++)
            {
                s.Append("  [");
                for (int k = 0; k < Town.Cracks[i].Length; k++) s.Append($"{(k > 0 ? ", " : "")}{P(Town.Cracks[i][k])}");
                s.Append(i < Town.Cracks.Length - 1 ? "],\n" : "]\n ],\n");
            }
            s.Append(" \"paving\": [\n");
            for (int i = 0; i < Town.Patches.Length; i++) s.Append($"  [\"{Town.Patches[i].What}\", {P(Town.Patches[i].Low)}, {P(Town.Patches[i].High)}]{(i < Town.Patches.Length - 1 ? "," : "\n ],")}\n");
            s.Append(" \"kinds\": {\n");
            var kinds = System.Enum.GetNames(typeof(Kind));
            for (int i = 0; i < kinds.Length; i++) { var n = Town.Of((Kind)i); s.Append($"  \"{kinds[i]}\": {{\"half\": {P(n.Half)}, \"high\": {N(n.High)}, \"trunk\": {N(n.Trunk)}, \"foot\": {N(n.Foot)}}}{(i < kinds.Length - 1 ? "," : "")}\n"); }
            s.Append(" },\n \"things\": [\n");
            for (int i = 0; i < Town.Things.Length; i++) s.Append($"  {{\"what\": \"{Town.Things[i].What}\", \"at\": {P(Town.Things[i].At)}, \"turn\": {N(Town.Things[i].Turn)}, \"in\": {Town.Things[i].In}}}{(i < Town.Things.Length - 1 ? "," : "")}\n");
            s.Append(" ],\n \"fittings\": [\n");
            for (int i = 0; i < Town.Fittings.Length; i++) s.Append($"  {{\"low\": {P(Town.Fittings[i].Low)}, \"high\": {P(Town.Fittings[i].High)}, \"top\": {N(Town.Fittings[i].Top)}, \"in\": {Town.Fittings[i].In}}}{(i < Town.Fittings.Length - 1 ? "," : "")}\n");
            s.Append(" ],\n \"gems\": [");
            for (int i = 0; i < Town.GemSpots.Length; i++) s.Append($"{(i > 0 ? ", " : "")}{P(Town.GemSpots[i].At)}");
            return s.Append("]\n}\n").ToString();
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";
        static string B(bool v) => v ? "true" : "false";
    }
}
