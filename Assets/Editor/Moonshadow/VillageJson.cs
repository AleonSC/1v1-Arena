using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Moon.Sim;
using UnityEngine;

/// <summary>A village written out for the scripts in Art/Moonshadow, which build what is seen round it.</summary>
public static class VillageJson
{
    public static string Write(Village v)
    {
        string houses = List(v.Houses, h => $"\"name\": \"{h.Name}\", \"x\": {h.X}, \"z\": {h.Z}, \"wide\": {h.Wide}, \"deep\": {h.Deep}, \"floor\": {F(h.Floor)}, \"high\": {F(h.High)}, "
            + $"\"south\": \"{h.South}\", \"north\": \"{h.North}\", \"west\": \"{h.West}\", \"east\": \"{h.East}\", "
            + $"\"inner\": [{string.Join(", ", h.Inner.Select(w => $"[{(w.AlongX ? 1 : 0)}, {w.At}, {w.From}, \"{w.Bays}\"]"))}], "
            + $"\"roof\": \"{h.Roof}\", \"eave\": {F(h.Eave)}, \"pitch\": {F(h.Pitch)}, \"lofty\": {(h.Lofty ? 1 : 0)}, \"thick\": {F(h.Thick)}, \"upper\": {(h.Upper ? 1 : 0)}, "
            + $"\"porch\": [{F(h.Porch.x)}, {F(h.Porch.y)}, {F(h.Porch.z)}, {F(h.Porch.w)}], \"inset\": {F(h.Inset)}, "
            + $"\"foot\": {F(h.Foot)}, \"shut\": {(h.Shut ? 1 : 0)}, \"hole\": [{F(h.Hole.x)}, {F(h.Hole.y)}, {F(h.Hole.z)}, {F(h.Hole.w)}]");
        return $"{{\n\"name\": \"{v.Name}\", \"size\": [{F(Village.X)}, {F(Village.Z)}], \"bank\": {F(VillageStream.Bank)}, \"bed\": {F(VillageStream.Bed)}, \"water\": {F(v.Water)},\n\"houses\": [\n{houses}],\n"
            + $"\"rooms\": [\n{List(v.Rooms, r => $"\"house\": {r.House}, \"min\": {V(r.Min)}, \"max\": {V(r.Max)}")}],\n"
            + $"\"lamps\": [\n{List(v.Lamps, l => $"\"kind\": \"{l.Kind}\", \"at\": {V(l.At)}, \"room\": {l.Room}")}],\n"
            + $"\"lines\": [\n{List(v.Lines, l => $"\"kind\": \"{l.Kind}\", \"a\": {V(l.A)}, \"b\": {V(l.B)}, \"sag\": {F(l.Sag)}")}],\n"
            + $"\"props\": [\n{List(v.Props, p => $"\"name\": \"{p.Name}\", \"at\": {V(p.At)}, \"size\": {V(p.Size)}, \"yaw\": {F(p.Yaw)}")}]\n}}\n";
    }

    /// <summary>Which file in Art/Moonshadow it goes to.</summary>
    public static string File(Village v) => v.Index == 0 ? "village.json" : $"village-{v.Name.ToLowerInvariant()}.json";

    static string List<T>(IEnumerable<T> all, System.Func<T, string> one) => string.Join(",\n", all.Select(a => "  {" + one(a) + "}"));
    static string F(float v) => ((double)Mathf.Round(v * 10000f) / 10000.0).ToString("0.####", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"[{F(v.x)}, {F(v.y)}, {F(v.z)}]";
}
