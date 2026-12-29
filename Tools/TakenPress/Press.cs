// Plays Taken with two bots and writes down what there is to see at certain moments, for press.py to turn into pictures.
//     TakenPress <models> <out> <seed> <skill> <who> <lines> <width / height> <linear> <moment> [<moment> ...]
// who: 0 or 1 for one of the two (0 is always the alien here), or -1 for both on one screen. A moment is a second, or something that happened, which one of its kind, and how long
// after it: ripped1+0.3 landed+1 shot+0.05. With `=alien` or `=farmer` behind it only that one's view is written: ripped1+0.3=farmer
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Abduction;
using Abduction.Sim;
using UnityEngine;
using UnityEngine.Rendering;

public static class Press
{
    const float Dt = 1f / 60f, Before = 4f;
    static string folder;
    static readonly HashSet<int> written = new HashSet<int>();

    static TakenSim sim;
    static Brain alien, farmer;

    static void Begin(int seed, float skill)
    {
        sim = new TakenSim(seed);
        alien = new AlienBrain(sim, skill, seed + 1); farmer = new FarmerBrain(sim, skill, seed + 2);
    }
    static void Step() { if (sim.Outcome == 0) sim.Step(farmer.Think(Dt), alien.Think(Dt), Dt); }

    public static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Resources.Folder = a[0]; folder = a[1];
        foreach (string line in File.ReadAllLines(Path.Combine(a[0], "widths.txt"))) { var q = line.Split(' '); UI.Widths[q[0]] = q.Skip(1).Select(float.Parse).ToArray(); }
        int seed = int.Parse(a[2]), who = int.Parse(a[4]); float skill = float.Parse(a[3]);
        Screen.height = int.Parse(a[5]); Screen.width = Mathf.RoundToInt(Screen.height * float.Parse(a[6]));
        QualitySettings.activeColorSpace = a[7] == "1" ? ColorSpace.Linear : ColorSpace.Gamma;

        // Once through, to know when things happen
        var times = new Dictionary<string, float>(); var many = new Dictionary<string, int>();
        Begin(seed, skill);
        int seen = 0; float ended = -1f;
        for (int n = 0; n < 60 * 190 && sim.Outcome == 0; n++)
        {
            Step();
            for (; seen < sim.MomentCount; seen++)
            {
                string k = sim.Moments[seen % TakenSim.Kept].Kind.ToString().ToLowerInvariant();
                many[k] = many.TryGetValue(k, out int c) ? c + 1 : 1; times[k + many[k]] = n * Dt;
            }
            if (sim.Outcome != 0) { ended = n * Dt; times["end1"] = ended; }
        }
        Console.WriteLine($"{sim.Time:0.0} s, outcome {sim.Outcome}: " + string.Join(" ", many.Select(q => q.Key + " " + q.Value)));
        if (a.Length > 8 && a[8] == "list") { Console.WriteLine(string.Join("\n", times.OrderBy(q => q.Value).Where(q => !q.Key.Contains("step")).Select(q => $"{q.Value,7:0.00} {q.Key}"))); return; }

        var wanted = new List<(string name, float at, int only)>();
        foreach (string x in a.Skip(8))
        {
            string w = x; int only = -1;
            if (w.EndsWith("=alien")) { only = 0; w = w[..^6]; } else if (w.EndsWith("=farmer")) { only = 1; w = w[..^7]; }
            if (float.TryParse(w, out float t)) { wanted.Add((x, t, only)); continue; }
            var q = w.Split('+'); string key = q[0]; if (!char.IsDigit(key[^1])) key += "1";
            if (times.TryGetValue(key, out t)) wanted.Add((x, t + (q.Length > 1 ? float.Parse(q[1]) : 0f), only)); else Console.WriteLine("never happened: " + x);
        }
        if (wanted.Count == 0) return;
        wanted = wanted.OrderBy(w => w.at).ToList();

        // And again, with the picture, whenever something wanted isn't far off
        Begin(seed, skill);
        var root = new GameObject("Taken").transform;
        GameManager.Who = -1; // both of them look, whoever's picture is wanted
        var view = new TakenView(root, 0);
        var now = new TakenState();
        float after = 0f;
        for (int n = 0; wanted.Count > 0; n++)
        {
            float t = n * Dt;
            Time.time = Time.unscaledTime = t; Time.frameCount = n; Time.deltaTime = Time.unscaledDeltaTime = Dt;
            bool show = wanted.Any(w => t > w.at - Before);
            if (show)
            {
                now.Take(sim, 0, 1f);
                if (sim.Outcome != 0) now.Time = sim.Time + (after += Dt);
                view.Update(now, n == 0 ? 0f : Dt);
                UI.Out = TextWriter.Null; view.DrawHud(now);
            }
            while (wanted.Count > 0 && t >= wanted[0].at)
            {
                var w = wanted[0]; wanted.RemoveAt(0);
                foreach (int p in w.only >= 0 ? new[] { w.only } : who >= 0 ? new[] { who } : new[] { -1 })
                {
                    GameManager.Who = p;
                    using var o = new StreamWriter(Path.Combine(folder, w.name + ".txt"));
                    o.WriteLine($"screen {Screen.width} {Screen.height}");
                    foreach (var v in root.GetComponentsInChildren<PlayerView>()) v.Place();
                    foreach (var cam in root.GetComponentsInChildren<Camera>()) if (cam.enabled) Write(o, cam);
                    o.WriteLine("hud"); UI.Out = o; view.DrawHud(now); UI.Out = TextWriter.Null;
                }
                GameManager.Who = -1;
                foreach (var v in root.GetComponentsInChildren<PlayerView>()) v.Place();
            }
            Step();
        }
    }

    static void Write(TextWriter o, Camera cam)
    {
        foreach (var c in cam.gameObject.Parts) c.GetType().GetMethod("OnPreCull", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(c, null);
        Vector3 at = cam.transform.position, r = cam.transform.right, u = cam.transform.up, f = cam.transform.forward;
        o.WriteLine("camera " + Written.All(new[] { cam.rect.x, cam.rect.y, cam.rect.width, cam.rect.height, cam.fieldOfView, cam.nearClipPlane, cam.farClipPlane, at.x, at.y, at.z, r.x, r.y, r.z, u.x, u.y, u.z, f.x, f.y, f.z }));
        o.WriteLine("globals " + Written.All(Shader.Globals));
        foreach (var t in Shader.GlobalTextures)
        {
            var px = (Texture2D)t.Value;
            o.WriteLine($"texture {t.Key} {px.width} {px.height} {Convert.ToBase64String(px.Pixels)}");
        }
        foreach (var l in GameObject.All.SelectMany(g => g.Parts.OfType<Light>()).Where(l => l.enabled && l.gameObject.activeInHierarchy))
        {
            Vector3 p = l.transform.position, x = l.transform.right, y = l.transform.up, z = l.transform.forward;
            o.WriteLine("light " + l.type + " " + Written.All(new[] { l.color.r, l.color.g, l.color.b, l.intensity, l.range, l.spotAngle, l.shadowNearPlane, p.x, p.y, p.z, x.x, x.y, x.z, y.x, y.y, y.z, z.x, z.y, z.z }));
        }
        foreach (var g in GameObject.All)
        {
            var q = g.GetComponent<MeshRenderer>(); var m = g.GetComponent<MeshFilter>()?.sharedMesh;
            if (q == null || m == null || !q.enabled || !g.activeInHierarchy || m.triangles.Length == 0) continue;
            string mesh = m.Source?.Replace(' ', '_') ?? "made/" + m.Number;
            if (m.Source == null && m.Changed)
            {
                m.Changed = false;
                using var b = new BinaryWriter(File.Create(Path.Combine(folder, "made" + m.Number + "." + Time.frameCount + ".mesh")));
                b.Write(m.vertices.Length); b.Write(m.triangles.Length);
                for (int i = 0; i < m.vertices.Length; i++)
                {
                    var v = m.vertices[i]; var n = i < m.normals.Length ? m.normals[i] : Vector3.zero; var uv = i < m.uv.Length ? m.uv[i] : Vector2.zero; var u2 = i < m.uv2.Length ? m.uv2[i] : Vector2.zero; var c = i < m.colors32.Length ? m.colors32[i] : new Color32(255, 255, 255, 255); var e = i < m.tangents.Length ? m.tangents[i] : Vector4.zero;
                    foreach (float k in new[] { v.x, v.y, v.z, n.x, n.y, n.z, uv.x, uv.y, u2.x, u2.y, c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f, e.x, e.y, e.z, e.w }) b.Write(k);
                }
                foreach (int i in m.triangles) b.Write(i);
                m.name = m.Number + "." + Time.frameCount;
            }
            if (m.Source == null) mesh = "made" + m.name;
            o.WriteLine($"draw {mesh} {q.sharedMaterial.shader.name} {q.sharedMaterial.renderQueue} {(int)q.shadowCastingMode} {(q.receiveShadows ? 1 : 0)} {Written.M(g.transform.localToWorldMatrix)} {Written.All(q.sharedMaterial.Values)} {Written.All(q.Own)}");
        }
        Graphics.Out = o;
        var from = new RenderTexture { width = cam.pixelWidth, height = cam.pixelHeight, Name = "source", filterMode = FilterMode.Bilinear };
        foreach (var c in cam.gameObject.Parts) c.GetType().GetMethod("OnRenderImage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(c, new object[] { from, null });
        Graphics.Out = TextWriter.Null;
        o.WriteLine("done");
    }
}
