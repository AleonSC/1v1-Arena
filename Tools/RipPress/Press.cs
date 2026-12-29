// Plays Ripcord with two bots and writes down what there is to see at certain moments, for press.py to turn into pictures.
//     RipPress <models> <resources> <out> [seed=1] [place=0] [skill=0.8] [lines=1080] [wide=1.7778] [linear=0] [viewer=0] [pad=0] <moment> [...]
// A moment is a second, or something that happened, which one of its kind, and how long after it: shouted3+0.4 read1+0.3 woke1+0.8. `list`: what happens when.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Rip;
using Rip.Sim;
using UnityEngine;
using UnityEngine.Rendering;

public static class RipPress
{
    const float Dt = 1f / 60f, Before = 5f;
    public static bool Linear;
    static string folder;
    static Arena arena; static Brain[] bots;

    static void Begin(int seed, float skill)
    {
        arena = new Arena(seed); bots = new[] { new Brain(arena, 0, skill, seed + 1), new Brain(arena, 1, skill, seed + 2) };
        UnityEngine.Random.Seed(seed);
    }

    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Resources.Models = args[0]; Resources.Folder = args[1]; folder = args[2];
        var set = args.Skip(3).Where(a => a.Contains('=')).Select(a => a.Split('=', 2)).ToDictionary(q => q[0], q => q[1]);
        float Say(string k, float or) => set.TryGetValue(k, out var v) ? float.Parse(v) : or;
        int seed = (int)Say("seed", 1), viewer = (int)Say("viewer", 0); float skill = Say("skill", 0.8f);
        Screen.height = (int)Say("lines", 1080); Screen.width = Mathf.RoundToInt(Screen.height * Say("wide", 16f / 9f)); Linear = Say("linear", 0) == 1f; Controls.OnPad = Say("pad", 0) == 1f;
        for (int p = 0; p < 2; p++) if (set.TryGetValue("wears" + p, out var w)) GameManager.Worn[p] = Den.Sim.Outfit.Parse(w, GameManager.Worn[p]);
        if (set.ContainsKey("place")) while ((int)new Arena(seed).Place != (int)Say("place", 0)) seed++;

        // Once through, to know when things happen.
        var times = new Dictionary<string, float>(); var many = new Dictionary<string, int>(); var said = new List<string>();
        Begin(seed, skill);
        int seen = 0, steps = Mathf.RoundToInt(Dt / Rules.Dt); float ended = -1f, length = 0f;
        for (int n = 0; n < 60 * 240 && (ended < 0f || length < ended + Rules.OverSeconds); n++)
        {
            length = n * Dt;
            for (int k = 0; k < steps; k++) arena.Step(bots[0].Think(), bots[1].Think());
            for (; seen < arena.Moments.Count; seen++)
            {
                var m = arena.Moments[seen]; string kind = m.Kind.ToString().ToLowerInvariant();
                many[kind] = many.TryGetValue(kind, out int c) ? c + 1 : 1; times[kind + many[kind]] = length;
                if (kind != "moved" && kind != "wall") said.Add($"{length,7:0.00} {kind + many[kind],-12} who {m.Who} what {m.What:0.00}" + (m.Kind == Happening.Read ? " " + (Outcome)(int)m.What : m.Kind == Happening.Shouted ? " " + (Shout)(int)m.What : ""));
            }
            if (arena.Phase == Phase.Over && ended < 0f) ended = length;
        }
        Console.WriteLine($"seed {seed}, {arena.Place}, {arena.Of(0)} against {arena.Of(1)}, over at {ended:0.0} s, {arena.End}, winner {arena.Winner}");
        var wanted = new List<(string name, float at)>();
        foreach (string x in args.Skip(3).Where(a => !a.Contains('=')))
        {
            if (x == "list") { Console.WriteLine(string.Join("\n", said)); return; }
            if (float.TryParse(x, out float t)) { wanted.Add((x, t)); continue; }
            var q = x.Split('+'); string key = q[0]; if (!char.IsDigit(key[^1])) key += "1";
            if (times.TryGetValue(key, out t)) wanted.Add((x, t + (q.Length > 1 ? float.Parse(q[1]) : 0f))); else Console.WriteLine("never happened: " + x);
        }
        wanted = wanted.OrderBy(w => w.at).ToList();

        // And again with the picture, whenever something wanted isn't far off.
        Begin(seed, skill);
        var root = new GameObject("Game").transform;
        var view = new RipView(root, arena.Place); var hud = new RipHud(viewer);
        seen = 0;
        for (int n = 0; wanted.Count > 0; n++)
        {
            float t = n * Dt;
            Time.time = Time.unscaledTime = t; Time.frameCount = n; Time.deltaTime = Time.unscaledDeltaTime = Dt;
            for (int k = 0; k < steps; k++) arena.Step(bots[0].Think(), bots[1].Think());
            for (; seen < arena.Moments.Count; seen++) { view.React(arena, arena.Moments[seen]); hud.React(arena, arena.Moments[seen]); }
            view.Keys = hud.Keys(arena); view.Update(arena, 1f, n > 30, Mathf.Repeat(t * 2.2f, 1f), Dt); hud.Update(arena, Dt); UI.Begin(); hud.Draw(arena, view);
            for (; wanted.Count > 0 && t >= wanted[0].at - 0.001f; wanted.RemoveAt(0)) Write(wanted[0].name, root, view, hud);
        }
    }

    static void Write(string name, Transform root, RipView view, RipHud hud)
    {
        var shaders = new HashSet<string>(); var cameras = new List<object>(); var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        foreach (var cam in root.GetComponentsInChildren<Camera>().Where(c => c.enabled).OrderBy(c => c.depth))
        {
            var things = new List<object>(); Transform c = cam.transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || (cam.cullingMask & 1 << r.gameObject.layer) == 0) continue;
                var skin = r as SkinnedMeshRenderer; var mesh = skin != null ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null || mesh.triangles.Length == 0) continue;
                var m = r.sharedMaterial;
                things.Add(new { thing = r.name, mesh = skin != null ? Bent(skin, name + "." + things.Count + "." + cameras.Count) : Kept(mesh), shader = m.shader.File ?? "none", queue = m.renderQueue, casts = r.shadowCastingMode != ShadowCastingMode.Off, gets = r.receiveShadows, at = Written.Of(skin != null ? Matrix4x4.identity : r.transform.localToWorldMatrix), values = m.All.Where(q => !r.Own.Values.ContainsKey(q.Key)).Concat(r.Own.Values).ToDictionary(q => q.Key, q => q.Value), textures = m.Textures.Where(q => q.Value != null).ToDictionary(q => q.Key, q => Written.Name(q.Value)) });
            }
            Graphics.Done.Clear();
            var from = new RenderTexture(cam.pixelWidth, cam.pixelHeight, 24, RenderTextureFormat.ARGB32, cam.targetTexture != null ? cam.targetTexture.Way : RenderTextureReadWrite.sRGB);
            foreach (var part in cam.gameObject.Parts.ToArray()) part.GetType().GetMethod("OnRenderImage", flags)?.Invoke(part, new object[] { from, cam.targetTexture });
            cameras.Add(new { name = cam.name, w = cam.pixelWidth, h = cam.pixelHeight, fov = cam.fieldOfView, near = cam.nearClipPlane, far = cam.farClipPlane, back = Written.Of(Linear ? cam.backgroundColor.linear : cam.backgroundColor), seen = cam.targetTexture == null, at = Written.Of(c.position), right = Written.Of(c.right), up = Written.Of(c.up), ahead = Written.Of(c.forward), source = from.Name, things, blits = Graphics.Done.ToArray() });
        }
        GUI.Done.Clear(); UI.Begin(); hud.Draw(arena, view);
        var sun = root.GetComponentsInChildren<Light>().First(l => l.type == LightType.Directional); Transform s = sun.transform;
        var pictures = Texture2D.Made.Where(t => !File.Exists(Path.Combine(folder, "made" + t.Number + ".rgba"))).ToArray();
        foreach (var t in pictures) File.WriteAllBytes(Path.Combine(folder, "made" + t.Number + ".rgba"), BitConverter.GetBytes(t.width).Concat(BitConverter.GetBytes(t.height)).Concat(t.Pixels.SelectMany(q => { Color32 b = new Color32(q); return new[] { b.r, b.g, b.b, b.a }; })).ToArray());
        var page = new { screen = new[] { Screen.width, Screen.height }, linear = Linear, time = Time.time, phase = arena.Phase.ToString(), globals = Shader.Globals, globalTextures = Shader.GlobalTextures.Where(q => q.Value != null).ToDictionary(q => q.Key, q => Written.Name(q.Value)), sun = new { right = Written.Of(s.right), up = Written.Of(s.up), ahead = Written.Of(s.forward), color = Written.Of(sun.color * sun.intensity), strength = sun.shadowStrength, bias = sun.shadowBias, off = sun.shadowNormalBias }, cameras, hud = GUI.Done.ToArray() };
        File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(page));
    }

    struct Color32 { public byte r, g, b, a; public Color32(Color c) { byte B(float v) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(v)); r = B(c.r); g = B(c.g); b = B(c.b); a = B(c.a); } }

    /// <summary>A mesh goes into a file of its own, once for every time it has changed.</summary>
    static string Kept(Mesh m)
    {
        string file = "mesh" + m.Number + "." + m.Turns;
        if (m.Written != m.Turns) { m.Written = m.Turns; Save(file, m, m.vertices, m.normals); }
        return file;
    }

    /// <summary>What bends, as it lies in the world just now.</summary>
    static string Bent(SkinnedMeshRenderer r, string file)
    {
        var m = r.sharedMesh; var bones = r.bones.Select((b, i) => b.localToWorldMatrix * m.bindposes[i]).ToArray();
        var v = new Vector3[m.vertices.Length]; var n = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var w = m.boneWeights[i]; Vector3 p = m.vertices[i], q = m.normals[i];
            void Add(int bone, float share) { if (share <= 0f) return; v[i] += bones[bone].MultiplyPoint3x4(p) * share; n[i] += bones[bone].MultiplyVector(q) * share; }
            Add(w.boneIndex0, w.weight0); Add(w.boneIndex1, w.weight1); Add(w.boneIndex2, w.weight2); Add(w.boneIndex3, w.weight3);
            n[i] = n[i].normalized;
        }
        Save(file, m, v, n);
        return file;
    }

    /// <summary>Of every corner: where, which way it looks, its colour, three times four and three times two more numbers.</summary>
    static void Save(string file, Mesh m, Vector3[] v, Vector3[] n)
    {
        const int Wide = 28; var all = new float[v.Length * Wide];
        for (int i = 0; i < v.Length; i++)
        {
            int a = i * Wide; void Put(int k, float x) => all[a + k] = x;
            Put(0, v[i].x); Put(1, v[i].y); Put(2, v[i].z);
            if (i < n.Length) { Put(3, n[i].x); Put(4, n[i].y); Put(5, n[i].z); }
            var c = i < m.colors.Length ? m.colors[i] : Color.white; Put(6, c.r); Put(7, c.g); Put(8, c.b); Put(9, c.a);
            for (int k = 0; k < 6; k++) { if (m.Uv[k] == null) continue; var u = m.Uv[k][i]; int to = k < 3 ? 10 + k * 4 : 22 + (k - 3) * 2; Put(to, u.x); Put(to + 1, u.y); if (k < 3) { Put(to + 2, u.z); Put(to + 3, u.w); } }
        }
        using var o = new BinaryWriter(File.Create(Path.Combine(folder, file + ".mesh")));
        o.Write(v.Length); o.Write(m.triangles.Length);
        var bytes = new byte[all.Length * 4]; Buffer.BlockCopy(all, 0, bytes, 0, bytes.Length); o.Write(bytes);
        bytes = new byte[m.triangles.Length * 4]; Buffer.BlockCopy(m.triangles, 0, bytes, 0, bytes.Length); o.Write(bytes);
    }
}
