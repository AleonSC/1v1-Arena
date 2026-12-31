using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using UnityEngine;

/// <summary>
/// Writes down what see.js draws: ZombieIntro things <folder> [seed], ZombieIntro frames <folder> <fps> <first> <end> [seed],
/// ZombieIntro at <folder> <seconds,seconds...> [seed], ZombieIntro sound <file.wav>.
/// </summary>
static class Program
{
    /// <summary>The camera's shutter is open for this long. Whatever moves meanwhile is smeared.</summary>
    const float Shutter = 0.5f / 24f;

    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int Seed(int i) => a.Length > i ? int.Parse(a[i]) : 3;
        switch (a[0])
        {
            case "sound": Sound.Write(a[1]); break;
            case "things": Things(a[1], Ready(Seed(2))); break;
            case "frames": { var film = Ready(Seed(5)); int fps = int.Parse(a[2]); for (int i = int.Parse(a[3]); i < int.Parse(a[4]); i++) Frame(Path.Combine(a[1], $"{i:00000}.frame"), film, i / (float)fps); break; }
            case "at": { var film = Ready(Seed(3)); foreach (var t in a[2].Split(',')) Frame(Path.Combine(a[1], $"at{t}.frame"), film, float.Parse(t)); break; }
        }
    }

    /// <summary>The film, once every mesh it ever uses has its number: always the same one.</summary>
    static Film Ready(int seed) { var film = new Film(seed); foreach (var shot in film.Shots) for (float t = shot.From; t < shot.To; t += 0.25f) film.At(shot, t); return film; }

    static byte[] Bytes(float[] f) => MemoryMarshal.AsBytes(f.AsSpan()).ToArray();

    /// <summary>Every mesh there is, and the noise that Grit weathers things with.</summary>
    static void Things(string folder, Film film)
    {
        Directory.CreateDirectory(folder);
        using var w = new BinaryWriter(File.Create(Path.Combine(folder, "meshes.bin")));
        var table = new List<object>();
        foreach (var m in Stage.Meshes)
        {
            long at = w.BaseStream.Position; int n = m.vertices.Length;
            for (int i = 0; i < n; i++)
            {
                var p = m.vertices[i]; var q = m.normals[i]; Color32 c = m.colors[i]; var k = m.uv[i];
                w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); w.Write(k.x); w.Write(k.y);
            }
            foreach (int i in m.triangles) w.Write(i);
            m.RecalculateBounds();
            table.Add(new { name = m.name, at, corners = n, count = m.triangles.Length, middle = V(m.bounds.center), size = m.bounds.size.magnitude * 0.5f });
        }
        ModelShop.MaterialFor(Shape.Wall); // makes the noise
        File.WriteAllBytes(Path.Combine(folder, "grit.bin"), Shader.Noise.Pixels.SelectMany(c => new[] { c.r, c.g, c.b, c.a }).ToArray());
        File.WriteAllText(Path.Combine(folder, "table.json"), JsonSerializer.Serialize(new { meshes = table, zombie = Film.Zombie, survival = Film.Survival, end = Film.End, shots = film.Shots.Select(s => new { name = s.Name, from = s.From, to = s.To, what = s.What }) }));
        Console.WriteLine($"{Stage.Meshes.Count} meshes, {Stage.Meshes.Sum(m => m.triangles.Length / 3)} triangles");
    }

    static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
    static float[] C(Color c) => new[] { c.r, c.g, c.b };

    /// <summary>One picture: how long what follows is, its camera and lamps as JSON, and then 32 numbers for everything there is to see.</summary>
    static void Frame(string file, Film film, float t)
    {
        var shot = film.Shots.LastOrDefault(s => t >= s.From - 0.0005f) ?? film.Shots[0];
        var (v0, before) = film.At(shot, t - Shutter); Vector3 r0 = film.right, u0 = film.up, a0 = film.ahead;
        var (v, now) = film.At(shot, t);
        bool same = before.Things.Count == now.Things.Count;
        var order = Enumerable.Range(0, now.Things.Count).OrderBy(i => now.Things[i].Mesh).ToArray();
        var numbers = new float[order.Length * 32]; int at = 0;
        void M(Matrix4x4 m) { numbers[at++] = m.m00; numbers[at++] = m.m01; numbers[at++] = m.m02; numbers[at++] = m.m03; numbers[at++] = m.m10; numbers[at++] = m.m11; numbers[at++] = m.m12; numbers[at++] = m.m13; numbers[at++] = m.m20; numbers[at++] = m.m21; numbers[at++] = m.m22; numbers[at++] = m.m23; }
        void F(Vector4 q) { numbers[at++] = q.x; numbers[at++] = q.y; numbers[at++] = q.z; numbers[at++] = q.w; }
        foreach (int i in order) { var n = now.Things[i]; M(n.At); M(same && before.Things[i].Mesh == n.Mesh ? before.Things[i].At : n.At); F(new Vector4(n.Tint.r, n.Tint.g, n.Tint.b, n.Tint.a)); F(n.Fx); }
        var head = JsonSerializer.SerializeToUtf8Bytes(new
        {
            t, shot = shot.Name, meshes = order.Select(i => now.Things[i].Mesh).ToArray(),
            eye = V(v.Eye), right = V(film.right), up = V(film.up), ahead = V(film.ahead), fov = v.Fov, before = new { eye = V(v0.Eye), right = V(r0), up = V(u0), ahead = V(a0), fov = v0.Fov },
            fog = C(v.Fog), thick = v.Thick, sky = C(v.Sky), below = C(v.Below), moon = C(v.Moon), bright = v.Bright, black = v.Black, focus = v.Focus, blur = v.Blur, air = v.Air, night = v.Night,
            lamps = now.Lamps.Select(l => new { at = V(l.At), way = V(l.Way), colour = C(l.Colour), power = l.Power, reach = l.Reach, wide = l.Wide, core = l.Core, air = l.Air, shadow = l.Shadow, near = l.Near }),
            cards = now.Cards.Select(c => new { mode = c.Mode, at = V(c.At), wide = c.Wide, high = c.High, seed = c.Seed, soft = c.Soft, colour = new[] { c.Colour.r, c.Colour.g, c.Colour.b, c.Colour.a } }),
        });
        using var w = new BinaryWriter(File.Create(file));
        int pad = (4 - (head.Length + 4) % 4) % 4; w.Write(head.Length + pad); w.Write(head); for (int i = 0; i < pad; i++) w.Write((byte)' ');
        w.Write(Bytes(numbers));
    }
}
