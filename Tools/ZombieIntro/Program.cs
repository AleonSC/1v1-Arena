using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using UnityEngine;
using ZombieFilming;

/// <summary>
/// Has the game draw its intro, and writes down what it draws for see.js: ZombieIntro things <folder> [seed], ZombieIntro frames <folder> <fps> <first> <end> [seed],
/// ZombieIntro at <folder> <seconds,seconds...> [seed], ZombieIntro sound <file.wav>, ZombieIntro time [seed]: how long it takes to work out,
/// ZombieIntro check: whether it hangs together. WIDE and HIGH: how big.
/// </summary>
static class Program
{
    const float Shutter = 0.5f / 24f; // as in ZombieFilmView
    static readonly int wide = int.Parse(Environment.GetEnvironmentVariable("WIDE") ?? "1280"), high = int.Parse(Environment.GetEnvironmentVariable("HIGH") ?? "720");
    static Painter painter; static Film film; static readonly Stage now = new Stage(), before = new Stage();

    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int Seed(int i) => a.Length > i ? int.Parse(a[i]) : 3;
        switch (a[0])
        {
            case "sound": Save(a[1], ZombieFilmSound.Make()); break;
            case "check": return Check();
            case "things": Ready(Seed(2)); Things(a[1]); break;
            case "frames": { Ready(Seed(5)); int fps = int.Parse(a[2]); for (int i = int.Parse(a[3]); i < int.Parse(a[4]); i++) Frame(Path.Combine(a[1], $"{i:00000}.frame"), i / (float)fps); break; }
            case "at": Ready(Seed(3)); foreach (var t in a[2].Split(',')) Frame(Path.Combine(a[1], $"at{t}.frame"), float.Parse(t)); break;
            case "time":
            {
                var w = System.Diagnostics.Stopwatch.StartNew(); long T() { long t = w.ElapsedMilliseconds; w.Restart(); return t; }
                film = new Film(Seed(1)).Rehearsed(); Console.WriteLine($"thought up in {T()} ms"); var title = new Title(); Console.WriteLine($"title in {T()} ms"); while (!Stage.Make(1f)) { } Console.WriteLine($"{Stage.Models} meshes in {T()} ms");
                foreach (var s in film.Shots) { long from = GC.GetAllocatedBytesForCurrentThread(); w.Restart(); for (int i = 0; i < 60; i++) { float t = Mathf.Lerp(s.From, s.To - 0.01f, i / 59f); film.At(s, t - Shutter, before); film.At(s, t, now); } Console.WriteLine($"{s.Name}: {w.Elapsed.TotalMilliseconds / 60:0.00} ms, {(GC.GetAllocatedBytesForCurrentThread() - from) / 60 / 1024} kB, {now.Things.Count} things, {now.Lamps.Count} lamps, {now.Cards.Count} cards"); }
                break;
            }
        }
        return 0;
    }

    static int Check()
    {
        int wrong = 0; void Is(bool so, string what) { Console.WriteLine((so ? "ok     " : "WRONG  ") + what); if (!so) wrong++; }
        Ready(3); var shots = film.Shots;
        Is(shots[0].From == 0f && shots.Last().To >= Film.End && Enumerable.Range(1, shots.Count - 1).All(i => shots[i].From == shots[i - 1].To), "one shot follows another, from beginning to end");
        int models = Stage.Models; bool numbers = true, same = true; Stage a = new Stage(), b = new Stage();
        for (float t = 0f; t < Film.Dark; t += 1f / 60f) film.At(film.During(t), t, a);
        Is(Stage.Models == models, "every model was ready before the film began");
        var other = new Film(3); // it numbers its models anew
        for (float t = 0f; t < Film.Dark; t += 0.05f)
        {
            film.At(film.During(t), t, a); other.At(other.During(t), t, b);
            same &= a.Things.Count == b.Things.Count && Enumerable.Range(0, a.Things.Count).All(i => Drawn.M(a.Things[i].At).SequenceEqual(Drawn.M(b.Things[i].At)));
            numbers &= a.Things.All(x => Drawn.M(x.At).All(float.IsFinite)) && a.Lamps.All(l => float.IsFinite(l.Power) && l.Power >= 0f) && a.Cards.All(c => float.IsFinite(c.At.x + c.At.y + c.At.z));
        }
        Is(numbers, "everything is somewhere"); Is(same, "filmed twice, it's the same, whichever way it got there");
        var heard = ZombieFilmSound.Make(); float Loud(float from, float to) { float most = 0f; for (int i = (int)(from * ZombieFilmSound.Rate) * 2; i < (int)(to * ZombieFilmSound.Rate) * 2; i++) most = Mathf.Max(most, Mathf.Abs(heard[i])); return most; }
        Is(heard.Length / 2 == (int)(Film.End * ZombieFilmSound.Rate), "the sound is as long as the film"); Is(heard.All(v => v >= -1f && v <= 1f), "it isn't too loud");
        Is(Enumerable.Range(70, 40).Select(i => i / 10f).Any(t => Loud(t, t + 0.9f) < 0.02f), "there is a silence before the horde"); Is(Loud(Film.Zombie, Film.Zombie + 0.3f) > 0.5f, "ZOMBIE lands with a bang");
        return wrong;
    }

    static void Ready(int seed) { film = new Film(seed).Rehearsed(); while (!Stage.Make(1f)) { } for (int i = 0; i < Stage.Models; i++) Drawn.Of(Stage.Mesh(i)); painter = new Painter(new Title()); }

    /// <summary>Every mesh there is, and every picture that stays the same.</summary>
    static void Things(string folder)
    {
        Directory.CreateDirectory(folder); Frame(Path.Combine(folder, "none"), 0f); File.Delete(Path.Combine(folder, "none")); // all of the painter's own things are known once it has drawn something
        using var w = new BinaryWriter(File.Create(Path.Combine(folder, "meshes.bin")));
        var table = new List<object>();
        foreach (var m in Drawn.Meshes)
        {
            long at = w.BaseStream.Position; int n = m.vertices.Length;
            for (int i = 0; i < n; i++)
            {
                var p = m.vertices[i]; Vector3 q = m.normals?[i] ?? Vector3.up; Color32 c = m.colors?[i] ?? Color.white; var k = m.uv?[i] ?? Vector2.zero;
                w.Write(p.x); w.Write(p.y); w.Write(p.z); w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); w.Write(k.x); w.Write(k.y);
            }
            foreach (int i in m.triangles) w.Write(i);
            table.Add(new { name = m.name, at, corners = n, count = m.triangles.Length });
        }
        foreach (var t in Texture2D.Known.Where(t => t.Pixels != null)) File.WriteAllBytes(Path.Combine(folder, $"{t.Id}.picture"), MemoryMarshal.AsBytes(t.Pixels.AsSpan()).ToArray());
        File.WriteAllText(Path.Combine(folder, "table.json"), JsonSerializer.Serialize(new { meshes = table, noise = Shader.Noise.Id, pictures = Texture2D.Known.Where(t => t.Pixels != null).Select(t => new { id = t.Id, w = t.width, h = t.height, repeat = t.wrapMode == TextureWrapMode.Repeat }) }));
        Console.WriteLine($"{Stage.Models} meshes, {Drawn.Meshes.Sum(m => m.triangles.Length / 3)} triangles");
    }

    /// <summary>One picture: how long what follows is, what was drawn, in order, and then the lists it was drawn from.</summary>
    static void Frame(string file, float t)
    {
        Drawn.All.Clear(); var screen = new RenderTexture { width = wide, height = high };
        painter.Show(film, t, Shutter, now, before, screen, null, high);
        var lists = Texture2D.Known.Where(l => l.Numbers != null).ToArray(); int at = 0;
        var head = JsonSerializer.SerializeToUtf8Bytes(new
        {
            orders = Drawn.All.Select(o => o[0] as string == "sheet" ? o.Take(7).Append(((RenderTexture)o[7]).filterMode == FilterMode.Point ? "point" : "smooth").ToArray() : o),
            lists = lists.Select(l => { int from = at; at += l.Numbers.Length; return new { id = l.Id, w = l.width, h = l.height, from, each = l.Numbers.Length / l.width / l.height }; }).ToArray(),
        });
        using var w = new BinaryWriter(File.Create(file));
        int pad = (4 - (head.Length + 4) % 4) % 4; w.Write(head.Length + pad); w.Write(head); for (int i = 0; i < pad; i++) w.Write((byte)' ');
        foreach (var l in lists) w.Write(MemoryMarshal.AsBytes(l.Numbers.AsSpan()));
    }

    static void Save(string file, float[] both)
    {
        using var w = new BinaryWriter(File.Create(file)); int bytes = both.Length * 2;
        w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(ZombieFilmSound.Rate); w.Write(ZombieFilmSound.Rate * 4); w.Write((short)4); w.Write((short)16); w.Write(0x61746164); w.Write(bytes);
        foreach (float v in both) w.Write((short)(v * 32767f));
    }
}
