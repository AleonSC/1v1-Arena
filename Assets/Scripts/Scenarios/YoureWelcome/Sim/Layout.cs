using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Cats.Sim
{
    /// <summary>Writes the garden out for Blender (Art/YoureWelcome/garden.json), so that the models are built where the game thinks they are.</summary>
    public static class Layout
    {
        public static string Json()
        {
            var s = new StringBuilder("{\n");
            s.Append($" \"x\": {N(Garden.X)}, \"z\": {N(Garden.Z)}, \"fence\": {N(Garden.FenceHigh)}, \"water\": {N(Garden.WaterHigh)}, \"line_high\": {N(Garden.LineHigh)},\n");
            s.Append($" \"deck\": [{N(Garden.DeckX0)}, {N(Garden.DeckX1)}, {N(Garden.DeckZ)}, {N(Garden.DeckHigh)}],\n \"pond\": [{P(Garden.Pond)}, {P(Garden.PondHalf)}],\n \"line\": [{P(Garden.Line0)}, {P(Garden.Line1)}],\n");
            List(s, "beds", Garden.Beds.Length, i => R(Garden.Beds[i]));
            List(s, "flowers", Garden.Flowers.Length, i => R(Garden.Flowers[i]));
            List(s, "tall", Garden.Tall.Length, i => $"[{N(Garden.Tall[i].x)}, {N(Garden.Tall[i].y)}, {N(Garden.Tall[i].z)}, {N(Garden.Tall[i].w)}]");
            List(s, "holes", Garden.Holes.Length, i => $"[{P(Garden.Holes[i].At)}, {N(Garden.Holes[i].Way)}]");
            List(s, "crumbs", Garden.Crumbs.Length, i => V(Garden.Crumbs[i]));
            List(s, "perches", Garden.Perches.Length, i => V(Garden.Perches[i]));
            List(s, "chores", Garden.Chores.Length, i => $"[{P(Garden.Chores[i].At)}, {N(Garden.Chores[i].Way)}, \"{Garden.Chores[i].What}\"]");
            List(s, "props", Garden.Props.Length, i => { var p = Garden.Props[i]; return $"{{\"what\": \"{p.What}\", \"at\": {P(p.At)}, \"turn\": {N(p.Turn)}, \"size\": {N(p.Size)}, \"high\": {N(p.High)}}}"; });
            List(s, "blocks", Garden.Blocks.Count, i => { var b = Garden.Blocks[i]; return $"[{P(b.At)}, {P(b.Half)}, {N(b.Turn)}, {N(b.Low)}, {N(b.Top)}, {(b.Round ? 1 : 0)}]"; });
            s.Length -= 2; // the last comma
            return s.Append("\n}\n").ToString();
        }

        static void List(StringBuilder s, string name, int n, Func<int, string> one)
        {
            s.Append($" \"{name}\": [\n");
            for (int i = 0; i < n; i++) s.Append("  ").Append(one(i)).Append(i < n - 1 ? ",\n" : "\n");
            s.Append(" ],\n");
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string P(Vector2 v) => $"[{N(v.x)}, {N(v.y)}]";
        static string V(Vector3 v) => $"[{N(v.x)}, {N(v.y)}, {N(v.z)}]";
        static string R(Rect r) => $"[{N(r.xMin)}, {N(r.yMin)}, {N(r.xMax)}, {N(r.yMax)}]";
    }
}
