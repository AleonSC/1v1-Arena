using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using UnityEngine;
using Wizardry;
using Event = UnityEngine.Event;

/// <summary>
/// Plays little scenes of Wizard Duel with the game's own rules and code, and writes down what there is to see for see.js.
///   python3 models.py                    once, or after changing a model
///   dotnet run [-- scene ...]            every scene below, or only some. "scene:20-60/4" films it: from step 20 to 60, every 4th
///   node see.js [width] [height]         pictures go to Art/WizardDuel/work/
/// </summary>
static class Frames
{
    /// <summary>A scene: how far apart they stand, who casts what and when (a step is 1/60 s), which step to show, and whose eyes.</summary>
    sealed class Scene
    {
        public string Name; public float Apart = 7f; public int At, Who; public (int Step, int Who, Spell What)[] Casts;
        public Action<Sim, int> Also; public float Aside;
    }
    static Scene S(string name, int at, int who, params (int, int, Spell)[] casts) => new Scene { Name = name, At = at, Who = who, Casts = casts };

    static readonly Scene[] Scenes =
    {
        S("rest", 30, 0),
        S("spark", 22, 0, (8, 0, Spell.Spark), (14, 1, Spell.Spark)),
        S("fire_charge", 25, 0, (10, 0, Spell.Fireball)),
        S("fire_fly", 46, 0, (10, 0, Spell.Fireball)),
        S("fire_come", 42, 1, (10, 0, Spell.Fireball)),
        S("fire_burst", 62, 0, (10, 0, Spell.Fireball)),
        S("frost_fly", 36, 0, (10, 0, Spell.Freeze)),
        S("frozen", 62, 0, (10, 0, Spell.Freeze)),
        S("shatter", 88, 0, (10, 0, Spell.Freeze), (55, 0, Spell.Fireball)),
        S("ward", 50, 0, (10, 0, Spell.Barrier)),
        S("ward_foe", 50, 0, (10, 1, Spell.Barrier)),
        S("ward_hit", 62, 1, (10, 0, Spell.Barrier), (22, 1, Spell.Fireball)),
        S("bolt_charge", 36, 0, (10, 0, Spell.Lightning)),
        S("bolt", 43, 0, (10, 0, Spell.Lightning)),
        S("rune_draw", 44, 0, (10, 0, Spell.Levitation)),
        S("rune", 78, 0, (10, 0, Spell.Levitation)),
        S("lift", 96, 0, (10, 0, Spell.Levitation)),
        S("orb", 56, 0, (10, 0, Spell.Vortex)),
        S("vortex", 140, 0, (10, 0, Spell.Vortex)),
        S("implode", 264, 0, (10, 0, Spell.Vortex)),
        S("lock", 110, 0, (10, 0, Spell.Lightning), (10, 1, Spell.Lightning)),
        S("blink", 16, 0, (10, 1, Spell.Blink)),
        S("won", 60, 0),
    };

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);

    static void Face(Mage m, Vector3 at)
    {
        for (int k = 0; k < 30; k++)
        {
            var to = at - Sight.Eye(m.Feet, m.Yaw, m.Pitch);
            m.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; m.Pitch = Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
        }
    }

    static void Main(string[] args)
    {
        string work = Path.Combine(Folder(), "..", "..", "Art", "WizardDuel", "work");
        Resources.Models = JsonDocument.Parse(File.ReadAllText(Path.Combine(work, "models.json")));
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
        GameObject.All.Clear();
        UnityEngine.Random.Seed(5); Time.time = Time.unscaledTime = 20f; GameManager.Who = s.Who; UI.W = 1920f;
        Event.current = new Event();
        var sim = new Sim(); var root = new GameObject("Duel").transform; var view = new View(root); var hud = new Hud(view); var look = new Vector2[2];
        view.Reset(); hud.Reset(sim);
        for (int p = 0; p < 2; p++) sim.P[p].Pos = new Vector2(p == 0 ? -0.5f : 0.6f, (p == 0 ? -0.5f : 0.5f) * s.Apart - 1f);
        for (int p = 0; p < 2; p++) Face(sim.P[p], sim.P[1 - p].Heart);
        // Whatever has to land further on than usual is aimed at the floor there.
        for (int n = 0; n <= last; n++)
        {
            var pads = new Pad[2];
            foreach (var (step, who, what) in s.Casts) if (step == n)
            {
                pads[who].Taps = 1 << (int)what; sim.P[who].Cool[(int)what] = 0;
                if (what == Spell.Levitation) Face(sim.P[who], new Vector3(sim.P[1 - who].Pos.x, 0f, sim.P[1 - who].Pos.y));
            }
            if (s.Name == "won" && n == 20) { sim.P[1].Hp = 0f; sim.Winner = 0; }
            if (s.Name == "orb" || s.Name == "vortex" || s.Name == "implode") pads[1].Move = new Vector2(0f, -0.6f);
            sim.Step(pads[0], pads[1]);
            view.Tick(sim);
            foreach (var e in sim.Events) view.Happen(sim, e);
            sim.Events.Clear();
            Time.time += 1f / 60f; Time.unscaledTime = Time.time;
            view.Draw(sim, 1f, 1f / 60f, look); hud.Tick(sim, 1f / 60f);
            if (n >= first && (n - first) % every == 0) shots.Add(Write(s, n, first != last, sim, view, hud, bin));
        }
        view.Destroy();
    }

    static float[] N(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
    static float[] N(Matrix4x4 m) => new[] { m.X.x, m.X.y, m.X.z, 0f, m.Y.x, m.Y.y, m.Y.z, 0f, m.Z.x, m.Z.y, m.Z.z, 0f, m.At.x, m.At.y, m.At.z, 1f };
    static readonly Dictionary<Transform, Matrix4x4> Stood = new Dictionary<Transform, Matrix4x4>();

    static object Write(Scene s, int step, bool film, Sim sim, View view, Hud hud, BinaryWriter bin)
    {
        UI.Told.Clear(); hud.Draw(sim, true);
        var cam = view.Camera(s.Who); var post = cam.GetComponent<PostFx>();
        var things = new List<object>();
        foreach (var go in GameObject.All)
        {
            var r = go.GetComponent<Renderer>();
            if (r is null || !go.Seen || (cam.cullingMask >> go.layer & 1) == 0) continue;
            var mesh = r is SkinnedMeshRenderer k ? k.sharedMesh : go.GetComponent<MeshFilter>().sharedMesh;
            object data; float[] bones = null;
            if (mesh.Kept != null)
            {
                data = mesh.Kept;
                if (r is SkinnedMeshRenderer)
                {
                    // The model's own parts, in the order models.py has them. They all stood upright, without a turn of their own.
                    var file = Resources.Models.RootElement.GetProperty(mesh.name.Split('/')[0]).EnumerateArray().ToArray();
                    var top = go.transform; while (top.parent != null && top.name != mesh.name.Split('/')[0]) top = top.parent;
                    var named = new Dictionary<string, Transform>(); foreach (var t in top.GetComponentsInChildren<Transform>()) named[t.name] = t;
                    bones = file.SelectMany(n =>
                    {
                        var m = n.GetProperty("m"); var at = new Vector3(m[12].GetSingle(), m[13].GetSingle(), m[14].GetSingle());
                        return N(named[n.GetProperty("name").GetString()].localToWorldMatrix * Matrix4x4.Translate(-at));
                    }).ToArray();
                }
            }
            else
            {
                long at = bin.BaseStream.Position; var wide = mesh.Wide.TryGetValue(0, out var w) ? w : mesh.uv.Select(u => new Vector4(u.x, u.y, 0f, 0f)).ToArray();
                for (int i = 0; i < mesh.vertices.Length; i++)
                {
                    var (p, n, u, c) = (mesh.vertices[i], mesh.normals.Length > 0 ? mesh.normals[i] : Vector3.up, wide[i], mesh.colors[i]);
                    foreach (float v in new[] { p.x, p.y, p.z, n.x, n.y, n.z, u.x, u.y, u.z, u.w, c.r, c.g, c.b, c.a }) bin.Write(v);
                }
                long index = bin.BaseStream.Position; foreach (int i in mesh.triangles) bin.Write((uint)i);
                data = new { made = true, points = at, count = mesh.vertices.Length, index, parts = new[] { mesh.triangles.Length } };
            }
            things.Add(new
            {
                name = mesh.name, data, turn = N(go.transform.localToWorldMatrix), bones, far = (go.transform.position - cam.transform.position).magnitude,
                skins = r.sharedMaterials.Select(m => new
                {
                    shader = m.shader.name, queue = m.renderQueue,
                    set = m.Floats.Select(f => (f.Key, new[] { f.Value })).Concat(m.Vectors.Select(v => (v.Key, N(v.Value)))).Concat(r.Block is null ? new (string, float[])[0] : r.Block.Floats.Select(f => (f.Key, new[] { f.Value })).Concat(r.Block.Vectors.Select(v => (v.Key, N(v.Value))))).GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.Last().Item2),
                    pictures = m.Pictures.ToDictionary(t => t.Key, t => t.Value.name),
                }).ToArray(), // now: the next picture changes the same materials
            });
        }
        return new
        {
            name = film ? s.Name + "_" + step.ToString("000") : s.Name, things, cam = N(Matrix4x4.TRS(cam.transform.position, cam.transform.rotation, Vector3.one)), fov = cam.fieldOfView, near = cam.nearClipPlane, far = cam.farClipPlane,
            back = N(cam.Background), known = Shader.Known.ToDictionary(k => k.Key, k => k.Value.SelectMany(N).ToArray()), shared = Shader.Shared.ToDictionary(k => k.Key, k => k.Value.name), time = Time.time,
            post = new Dictionary<string, float> { ["_Bloom"] = post.Bloom, ["_Threshold"] = post.Threshold, ["_Vignette"] = post.Vignette, ["_Saturation"] = post.Saturation, ["_Contrast"] = post.Contrast, ["_Rush"] = post.Rush, ["_Grain"] = post.Grain * 0.075f, ["_Fringe"] = post.Fringe },
            hud = UI.Told.ToArray(),
        };
    }
}
