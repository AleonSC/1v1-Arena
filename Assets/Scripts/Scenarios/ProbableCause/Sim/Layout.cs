using System.Globalization;
using System.Text;
using UnityEngine;

namespace TrafficStop.Sim
{
    /// <summary>Writes the car out for Blender (Art/ProbableCause/car.json), so that the models are built where the game thinks they are.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($" \"half\": [{N(Car.HalfWide)}, {N(Car.HalfLong)}],\n \"cruiser\": [{N(Car.Cruiser.x)}, {N(Car.Cruiser.y)}],\n \"door\": [{N(Car.CruiserDoor.x)}, {N(Car.CruiserDoor.y)}],\n");
            s.Append($" \"bag\": {P(Car.Bag)},\n \"held\": {P(Car.Held)},\n \"lap\": {P(Car.Lap)},\n \"eye\": {P(Car.Eye)},\n \"window\": {P(Car.Window)},\n \"out\": {P(Car.FarWindow)},\n \"river\": {P(Car.River)},\n \"walk\": [[{N(Car.Low.x)}, {N(Car.Low.y)}], [{N(Car.High.x)}, {N(Car.High.y)}]],\n \"loose\": [{string.Join(", ", System.Array.ConvertAll(Car.Loose, P))}],\n \"spots\": [\n");
            for (int i = 0; i < Car.Spots.Length; i++)
                s.Append($"  {{\"name\": \"{Car.Spots[i].Name}\", \"at\": {P(Car.Spots[i].At)}, \"size\": {N(Car.Spots[i].Size)}}}{(i < Car.Spots.Length - 1 ? "," : "")}\n");
            s.Append(" ],\n \"blocks\": [\n");
            for (int i = 0; i < Car.Blocks.Length; i++)
                s.Append($"  [{P(Car.Blocks[i].Low)}, {P(Car.Blocks[i].High)}]{(i < Car.Blocks.Length - 1 ? "," : "")}\n");
            return s.Append(" ]\n}\n").ToString();
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector3 v) => $"[{N(v.x)}, {N(v.y)}, {N(v.z)}]";
    }
}
