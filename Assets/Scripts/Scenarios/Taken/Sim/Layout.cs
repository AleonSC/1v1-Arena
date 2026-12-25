using System.Globalization;
using System.Text;
using UnityEngine;

namespace Abduction.Sim
{
    /// <summary>Writes the farm out for Blender (Art/Taken/farm.json), so that the models are built where the game thinks they are.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($" \"east\": {N(Farm.East)}, \"north\": {N(Farm.North)}, \"wall\": {N(Farm.WallHalf)},\n \"corn\": [{P(Farm.CornLow)}, {P(Farm.CornHigh)}, {N(Farm.CornTall)}],\n \"houses\": [\n");
            for (int i = 0; i < Farm.Houses.Length; i++)
            {
                var h = Farm.Houses[i];
                s.Append($"  {{\"name\": \"{h.Name}\", \"low\": {P(h.Low)}, \"high\": {P(h.High)}, \"tall\": {N(h.Tall)}, \"ridge\": {N(h.Ridge)}, \"wide\": {h.Wide}, \"deep\": {h.Deep}, \"doors\": [");
                for (int d = 0; d < h.Doors.Length; d++) s.Append($"{(d > 0 ? ", " : "")}{{\"at\": {P(h.Doors[d].At)}, \"half\": {N(h.Doors[d].Half)}, \"across\": {(h.Doors[d].Across ? "true" : "false")}}}");
                s.Append("]}").Append(i < Farm.Houses.Length - 1 ? ",\n" : "\n ],\n");
            }
            s.Append(" \"inside\": [");
            for (int i = 0; i < Farm.InsideCount; i++) { var (a, b, high) = Farm.Inside(i); s.Append($"{(i > 0 ? ", " : "")}[{P(a)}, {P(b)}, {N(high)}]"); }
            s.Append("],\n \"fences\": [");
            for (int i = 0; i < Farm.Fences.GetLength(0); i++) s.Append($"{(i > 0 ? ", " : "")}[{P(Farm.Fences[i, 0])}, {P(Farm.Fences[i, 1])}]");
            s.Append("],\n \"hideouts\": [\n");
            for (int i = 0; i < Farm.Hideouts.Length; i++)
            {
                var h = Farm.Hideouts[i];
                s.Append($"  {{\"what\": \"{h.What}\", \"at\": {P(h.At)}, \"half\": {P(h.Half)}, \"high\": {N(h.High)}, \"turn\": {N(h.Turn)}}}{(i < Farm.Hideouts.Length - 1 ? "," : "")}\n");
            }
            s.Append(" ],\n \"things\": [\n");
            for (int i = 0; i < Farm.Things.Length; i++) s.Append($"  {{\"what\": \"{Farm.Things[i].What}\", \"at\": {P(Farm.Things[i].At)}, \"turn\": {N(Farm.Things[i].Turn)}}}{(i < Farm.Things.Length - 1 ? "," : "")}\n");
            s.Append(" ],\n \"guns\": [");
            for (int i = 0; i < Farm.GunSpots.Length; i++) s.Append($"{(i > 0 ? ", " : "")}{P(Farm.GunSpots[i])}");
            s.Append("],\n \"tracks\": [\n");
            for (int i = 0; i < Farm.Tracks.Length; i++)
            {
                s.Append("  [[");
                for (int k = 0; k < Farm.Tracks[i].Length; k++) s.Append($"{(k > 0 ? ", " : "")}{P(Farm.Tracks[i][k])}");
                s.Append($"], {N(Farm.TrackWide[i])}]{(i < Farm.Tracks.Length - 1 ? "," : "")}\n");
            }
            return s.Append(" ]\n}\n").ToString();
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";
    }
}
