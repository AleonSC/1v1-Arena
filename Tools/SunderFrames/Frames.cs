using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using UnityEngine;
using Sunder;
using Sunder.Sim;

/// <summary>
/// Plays little scenes of Skysunder with the game's own rules and code, and writes down what there is to see for see.js.
///   python3 models.py                    once, or after changing a model
///   dotnet run [-- scene ...]            every scene below, or only some. "scene:20-60/4" films it: from step 20 to 60, every 4th
///   node see.js [width] [height]         pictures go to Art/Sunder/work/
/// WHO=1 looks through the other one's eyes; PART=half gives them half of the screen, as with two players at one computer.
/// </summary>
static class Frames
{
    /// <summary>A scene: how far apart they start, how it is set up, what both hold in each step (1/60 s), and which step to show.</summary>
    sealed class Scene { public string Name; public float Gap; public int At, Who; public Action<Duel> Set; public Func<Duel, int, (int A, int B)> Do; public string When; }
    static Scene S(string name, float gap, int at, Func<Duel, int, (int, int)> act, Action<Duel> set = null, int who = 0) => new Scene { Name = name, Gap = gap, At = at, Do = act, Set = set, Who = who };
    /// <summary>The same, but shown so many steps after the first such event.</summary>
    static Scene After(string name, float gap, Ev what, int more, Func<Duel, int, (int, int)> act, Action<Duel> set = null, int who = 0) { var s = S(name, gap, more, act, set, who); s.When = what.ToString(); return s; }
    static Action<Duel> Ki(float a, float b = 50f, int form = 0) => d => { d.P[0].Energy = a; d.P[1].Energy = b; d.P[0].Form = d.P[1].Form = form; };
    static Action<Duel> Surge(int form) => d => { for (int i = 0; i < 2; i++) { d.P[i].Surge = Rules.Full; d.P[i].Form = form; d.P[i].Energy = 100f; } };
    const int Beam = Btn.Power | Btn.Blast;

    static readonly Scene[] Scenes =
    {
        S("rest", 9f, 90, (d, n) => (0, 0), Ki(10f, 60f)),
        S("rest_half", 9f, 90, (d, n) => (0, 0), Ki(50f, 50f)),
        S("rest_full", 9f, 90, (d, n) => (0, 0), Ki(100f, 100f)),
        S("rest_form", 9f, 90, (d, n) => (0, 0), Ki(100f, 100f, 3)),
        S("fly", 20f, 40, (d, n) => (Btn.R, 0), Ki(70f)),
        S("dash", 40f, 26, (d, n) => (n < 3 ? Btn.Power | Btn.Dash : Btn.Dash, 0), Ki(80f)),
        S("guard", 6f, 40, (d, n) => (Btn.Guard, 0), Ki(60f)),
        S("guard_foe", 6f, 40, (d, n) => (Btn.Guard, 0), Ki(60f), 1),
        After("guard_hit", 2f, Ev.Block, 4, (d, n) => (Btn.Guard, n > 15 && n < 18 ? Btn.Strike : 0), Ki(60f)),
        S("sense", 6f, 40, (d, n) => (Btn.Sense, 0), Ki(60f)),
        S("gather", 12f, 70, (d, n) => (Btn.Power, 0), Ki(20f)),
        S("gather_foe", 12f, 70, (d, n) => (Btn.Power, 0), Ki(20f), 1),
        S("bolts", 16f, 22, (d, n) => (n % 8 < 3 ? Btn.Blast : 0, 0), Ki(90f)),
        S("bolts_foe", 16f, 22, (d, n) => (n % 8 < 3 ? Btn.Blast : 0, 0), Ki(90f), 1),
        S("heavy", 16f, 24, (d, n) => (Btn.Blast, 0), Ki(90f)),
        S("aim", 16f, 34, (d, n) => (Beam, 0), Ki(100f)),
        After("beam", 22f, Ev.BeamStart, 24, (d, n) => (n < 40 ? Beam : 0, 0), Ki(100f)),
        After("beam_foe", 22f, Ev.BeamStart, 9, (d, n) => (n < 40 ? Beam : 0, 0), Ki(100f), 1),
        After("clash", 22f, Ev.Clash, 50, (d, n) => (n < 40 ? Beam : n % 4 < 2 ? Btn.Strike : 0, n < 40 ? Beam : n % 5 < 2 ? Btn.Strike : 0), Ki(100f, 100f)),
        After("hit", 2f, Ev.Hit, 3, (d, n) => (n % 15 < 3 ? Btn.Strike : 0, 0), Ki(70f)),
        S("combo", 2f, 42, (d, n) => (n % 15 < 3 ? Btn.Strike : 0, 0), Ki(70f)),
        After("wind", 3f, Ev.BigHit, -6, (d, n) => (Btn.Strike, 0), Ki(70f)),
        After("big", 2f, Ev.BigHit, 4, (d, n) => (Btn.Strike, 0), Ki(70f)),
        After("flung", 2f, Ev.BigHit, 26, (d, n) => (Btn.Strike, 0), Ki(70f)),
        After("flung_foe", 2f, Ev.BigHit, 22, (d, n) => (Btn.Strike, 0), Ki(70f), 1),
        After("ascend", 10f, Ev.Ascend, 40, (d, n) => (Btn.Change, 0), Surge(1)),
        After("ascended", 10f, Ev.Ascended, 12, (d, n) => (Btn.Change, 0), Surge(1)),
        After("unleash", 8f, Ev.Unleash, 30, (d, n) => (n < 3 ? Btn.Power : Btn.Power | Btn.Sense, 0), Surge(2)),
        After("erupt", 8f, Ev.Erupt, 30, (d, n) => (n < 3 ? Btn.Power : Btn.Power | Btn.Sense, 0), Surge(2)),
        After("swirl", 8f, Ev.Swirl, 60, (d, n) => (0, n < 3 ? Btn.Power : Btn.Power | Btn.Sense), Surge(2), 1),
        S("surge", 9f, 90, (d, n) => (0, 0), Surge(1)),
        After("tired", 9f, Ev.Tired, 12, (d, n) => (n > 5 ? Beam : 0, 0), Ki(4f)),
        After("ko", 2f, Ev.Ko, 14, (d, n) => (Btn.Strike, 0), d => { Ki(70f)(d); d.P[1].Hp = 20f; }),
        After("won", 2f, Ev.Ko, 130, (d, n) => (Btn.Strike, 0), d => { Ki(70f)(d); d.P[1].Hp = 20f; }),
    };

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);

    static void Main(string[] args)
    {
        string work = Path.Combine(Folder(), "..", "..", "Art", "Sunder", "work"), widths = Path.Combine(work, "widths.json");
        Resources.Models = JsonDocument.Parse(File.ReadAllText(Path.Combine(work, "models.json")));
        if (File.Exists(widths)) UI.Know(JsonDocument.Parse(File.ReadAllText(widths)).RootElement);
        var shots = new List<object>();
        using var bin = new BinaryWriter(File.Create(Path.Combine(work, "made.bin")));
        foreach (var s in Scenes)
        {
            string asked = args.FirstOrDefault(a => a.Split(':')[0] == s.Name);
            if (args.Length > 0 && asked == null) continue;
            int first = s.At, last = s.At, every = 1;
            if (asked != null && asked.Contains(':'))
            {
                var part = asked.Split(':')[1].Split('-', '/').Select(int.Parse).ToArray();
                first = part[0]; last = part.Length > 1 ? part[1] : first; every = part.Length > 2 ? part[2] : 4;
            }
            Play(s, first, last, every, shots, bin);
        }
        File.WriteAllText(Path.Combine(work, "shots.json"), JsonSerializer.Serialize(shots));
        Console.WriteLine(shots.Count + " pictures written down");
    }

    static void Play(Scene s, int first, int last, int every, List<object> shots, BinaryWriter bin)
    {
        int from = 0;
        if (s.When != null) // once without looking, to know when it happens
        {
            var d = New(s); from = -1;
            for (int n = 0; n < 1500 && from < 0; n++) { var (a, b) = s.Do(d, n); d.Step(a, b); if (d.Events.Any(e => e.Kind.ToString() == s.When)) from = n; d.Events.Clear(); }
            if (from < 0) { Console.WriteLine(s.Name + ": " + s.When + " never happens"); return; }
        }
        GameObject.All.Clear();
        UnityEngine.Random.Seed(5); Time.time = Time.unscaledTime = 20f;
        GameManager.Who = int.TryParse(Environment.GetEnvironmentVariable("WHO"), out int w) ? w : s.Who;
        if (Environment.GetEnvironmentVariable("PART") == "half") GameManager.Part = new Rect(GameManager.Who * 0.5f, 0f, 0.5f, 1f);
        var sim = New(s); var view = new SunderView(new GameObject("Duel").transform); var hud = new SunderHud();
        for (int p = 0; p < 2; p++) view.Eye(p).aspect = 16f / 9f * GameManager.Part.width;
        view.Reset(); view.Tick(sim); view.Draw(sim, 1f, 0f); hud.Reset();
        for (int n = 0; n <= from + last; n++)
        {
            var (a, b) = s.Do(sim, n); sim.Step(a, b);
            view.Tick(sim);
            foreach (var e in sim.Events) view.Happen(sim, e);
            sim.Events.Clear();
            Time.time += 1f / 60f; Time.unscaledTime = Time.time;
            view.Draw(sim, 1f, 1f / 60f); hud.Tick(sim, 1f / 60f);
            if (n >= from + first && (n - from - first) % every == 0) shots.Add(Write(s, n - from, first != last, sim, view, hud, bin));
        }
        view.Destroy();
    }

    static Duel New(Scene s)
    {
        var d = new Duel();
        for (int i = 0; i < 2; i++) d.P[i].Pos = new Vector3((i * 2 - 1) * s.Gap / 2f, 12f, 0f);
        s.Set?.Invoke(d);
        return d;
    }

    static float[] N(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
    static float[] N(Matrix4x4 m) => new[] { m.X.x, m.X.y, m.X.z, 0f, m.Y.x, m.Y.y, m.Y.z, 0f, m.Z.x, m.Z.y, m.Z.z, 0f, m.At.x, m.At.y, m.At.z, 1f };

    static object Write(Scene s, int step, bool film, Duel sim, SunderView view, SunderHud hud, BinaryWriter bin)
    {
        UI.Told.Clear(); hud.Draw(sim, view, true);
        var cam = view.Eye(GameManager.Who); var post = cam.GetComponent<PostFx>();
        var things = new List<object>();
        foreach (var go in GameObject.All)
        {
            var r = go.GetComponent<Renderer>();
            if (r is null || !r.enabled || !go.Seen || (cam.cullingMask >> go.layer & 1) == 0) continue;
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            object data; var wide = new Vector4[5][];
            if (mesh.Kept != null) data = mesh.Kept;
            else
            {
                if (mesh.triangles.Length == 0) continue;
                long at = bin.BaseStream.Position;
                for (int k = 0; k < 5; k++) mesh.Wide.TryGetValue(k, out wide[k]);
                for (int i = 0; i < mesh.vertices.Length; i++)
                {
                    var p = mesh.vertices[i]; var c = mesh.colors.Length > 0 ? mesh.colors[i] : Color.white;
                    foreach (float v in new[] { p.x, p.y, p.z, c.r, c.g, c.b, c.a }) bin.Write(v);
                    for (int k = 0; k < 5; k++) { var u = wide[k] is null ? default : wide[k][i]; bin.Write(u.x); bin.Write(u.y); bin.Write(u.z); bin.Write(u.w); }
                }
                long index = bin.BaseStream.Position; foreach (int i in mesh.triangles) bin.Write((uint)i);
                data = new { made = true, points = at, count = mesh.vertices.Length, index, parts = new[] { mesh.triangles.Length } };
            }
            things.Add(new
            {
                name = mesh.name, data, turn = N(go.transform.localToWorldMatrix), far = (go.transform.position - cam.transform.position).magnitude,
                skins = r.sharedMaterials.Select(m => new
                {
                    shader = m.shader.name.Split('/').Last(), queue = m.renderQueue,
                    set = m.Floats.Select(f => (f.Key, new[] { f.Value })).Concat(m.Vectors.Select(v => (v.Key, N(v.Value)))).Concat(r.Block is null ? new (string, float[])[0] : r.Block.Floats.Select(f => (f.Key, new[] { f.Value })).Concat(r.Block.Vectors.Select(v => (v.Key, N(v.Value))))).GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Last().Item2),
                    pictures = m.Pictures.ToDictionary(t => t.Key, t => t.Value.name),
                }).ToArray(), // now: the next picture changes the same materials
            });
        }
        return new
        {
            name = film ? s.Name + "_" + Math.Max(0, step).ToString("000") : s.Name, things, cam = N(Matrix4x4.TRS(cam.transform.position, cam.transform.rotation, Vector3.one)), fov = cam.fieldOfView, near = cam.nearClipPlane, far = cam.farClipPlane,
            back = N(cam.Background), known = Shader.Known.ToDictionary(k => k.Key, k => k.Value.SelectMany(N).ToArray()), shared = Shader.Shared.ToDictionary(k => k.Key, k => k.Value.name), time = Time.time,
            post = new Dictionary<string, float> { ["_Bloom"] = post.Bloom, ["_Threshold"] = post.Threshold, ["_Vignette"] = post.Vignette, ["_Saturation"] = post.Saturation, ["_Contrast"] = post.Contrast, ["_Rush"] = post.Rush, ["_Grain"] = post.Grain * 0.075f, ["_Fringe"] = post.Fringe },
            part = new[] { GameManager.Part.x, GameManager.Part.width }, drawn = post.Before is object, hud = UI.Told.ToArray(),
        };
    }
}
