// Writes down every mesh of Until Sunrise: a line of JSON for each (name, look, tint, where it stands), then its numbers.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Shapes
{
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var file = new BinaryWriter(File.Create(args[0]));

        // The models stand at the origin: scene.py poses them as NightActors.cs does.
        foreach (NightModels.Id id in Enum.GetValues(typeof(NightModels.Id))) Write(file, id.ToString(), NightModels.Get(id), Looks.Kind.Hide, Color.white, Matrix4x4.identity);

        var yard = new GameObject("Yard");
        yard.AddComponent<NightScenery>().Grow(args.Length > 1 ? int.Parse(args[1]) : 7);
        foreach (var go in GameObject.All.Where(g => g.Mesh != null && (g.Mesh.Tris.Count > 0 || g.Paint.kind == Looks.Kind.Glow) && g.transform.Root == yard.transform).ToList())
            Write(file, "yard " + go.name, go.Mesh, go.Paint.kind, go.Paint.color, go.transform.ToWorld);
        file.Write(0);
    }

    static void Write(BinaryWriter file, string name, Mesh m, Looks.Kind look, Color c, Matrix4x4 at)
    {
        var o = at.At;
        string F(params float[] v) => "[" + string.Join(",", v.Select(x => x.ToString("R"))) + "]";
        var head = System.Text.Encoding.UTF8.GetBytes($"{{\"name\":\"{name}\",\"look\":\"{look}\",\"tint\":{F(c.r, c.g, c.b, c.a)},\"x\":{F(at.X.x, at.X.y, at.X.z)},\"y\":{F(at.Y.x, at.Y.y, at.Y.z)},\"z\":{F(at.Z.x, at.Z.y, at.Z.z)},\"at\":{F(o.x, o.y, o.z)},\"verts\":{m.Verts.Count},\"tris\":{m.Tris.Count / 3}}}");
        file.Write(head.Length); file.Write(head);
        foreach (var v in m.Verts) { file.Write(v.x); file.Write(v.y); file.Write(v.z); }
        foreach (var v in m.Normals) { file.Write(v.x); file.Write(v.y); file.Write(v.z); }
        foreach (var v in m.Colors) { file.Write(v.r); file.Write(v.g); file.Write(v.b); file.Write(v.a); }
        foreach (int i in m.Tris) file.Write(i);
    }
}
